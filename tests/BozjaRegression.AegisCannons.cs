using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Spatial.Geometry;

internal static partial class BozjaRegression
{
    private static void RunAegisCannons(Action<string, Action> run)
    {
        foreach (var (component, actions) in new (string, uint[])[] {
            ("BeamCannons", [20595]), ("ColliderCannons", [20603, 20604, 20605]), ("RefractionCannons", [20607, 20608]) })
            run($"Aegis cannon source {component} exact five angles ordered append independent clear", () => AegisFanOracle(component, actions));
        run("Aegis cannon source SurfaceLaser default clock quantization dynamic equality empty hits append reset", AegisSurfaceOracle);
    }

    private static CastrumFixture AegisOracleFixture()
        => new(false, alliance: AegisCatalog.Definition);

    private static GenericAOEs AegisSourceComponent(CastrumFixture f, string name)
        => (GenericAOEs)Activator.CreateInstance(typeof(BossModule).Assembly
            .GetType("BossMod.Shadowbringers.Alliance.A21AegisUnit." + name, true)!,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [f.Source!], null)!;

    private static void AegisFanOracle(string component, uint[] actions)
    {
        using var f = AegisOracleFixture(); f.Frame(0, compare: false);
        var source = AegisSourceComponent(f, component);
        var state = new AegisCannons();
        var list = component switch { "BeamCannons" => state.Beam, "ColliderCannons" => state.Collider, _ => state.Refraction };
        foreach (var (action, total) in actions.SelectMany(a => new[] { .01f, 5f, 5.2f }.Select(t => (a, t))))
        {
            f.Change(20, a => a with { Cast = f.Spell(action, total: total, point: f.Center + new Vector3(.137f, 0, .271f)) });
            f.Frame(0, compare: false);
            var caster = f.Session.World.Actors.Find(20)!;
            source.OnCastStarted(caster, caster.CastInfo!);
            state.Start(action, f.Actors.Single(a => a.Id == 20).Cast!.Location, .47f, START, total + .3f);
            Compare();
        }
        f.Frame(1000, compare: false);
        source.OnCastFinished(f.Session.World.Actors.Find(20)!, new ActorCastInfo { Action = new(ActionType.Spell, actions[0]) });
        Compare();
        foreach (var action in new[] { 20597u, 20598u, 999u })
        {
            source.OnEventCast(f.Session.World.Actors.Find(20)!, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
            state.Effect(action, f.Center);
            Compare();
        }
        var end = component switch { "BeamCannons" => 20596u, "ColliderCannons" => 20606u, _ => 20609u };
        source.OnEventCast(f.Session.World.Actors.Find(20)!, new(new(ActionType.Spell, end), 0, 0, 0, default, 0, 0, default));
        state.Effect(end, f.Center); Compare();
        Check(list.Count == 0, "Aegis matching real Effect clears entire own queue");

        void Compare()
        {
            var expected = source.ActiveAOEs(0, f.Viewer).ToArray();
            Check(expected.Length == list.Count, "Aegis independent native/source queue counts");
            for (var i = 0; i < expected.Length; ++i)
            {
                var aoe = expected[i]; var native = list[i];
                Check(native.Origin == aoe.Origin.ToVec3() && native.Rotation == aoe.Rotation.Rad
                    && native.Activation == aoe.Activation,
                    $"Aegis {component}/{i} origin {native.Origin}/{aoe.Origin} rotation {native.Rotation:R}/{aoe.Rotation.Rad:R} activation {native.Activation:O}/{aoe.Activation:O}");
                var cone = (AOEShapeCone)aoe.Shape;
                var shape = (MasterPlayer.Spatial.SafeZone.FanTemplate)native.Shape;
                Check(shape.Radius == cone.Radius && shape.AngleRadians == 2 * cone.HalfAngle.Rad,
                    "Aegis source cone radius and angular width");
            }
        }
    }

    private static void AegisSurfaceOracle()
    {
        using var f = AegisOracleFixture(); f.Frame(0, compare: false);
        var source = AegisSourceComponent(f, "SurfaceLaserAOE");
        var state = new AegisCannons();
        void Effect(uint action, Vector3? position = null)
        {
            f.Change(20, a => a with { Position = position ?? a.Position }); f.Frame(0, compare: false);
            var caster = f.Session.World.Actors.Find(20)!;
            source.OnEventCast(caster, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
            state.Effect(action, f.Actors.Single(a => a.Id == 20).Position);
            var expected = source.ActiveAOEs(0, f.Viewer).ToArray();
            Check(state.SurfaceCount == source.NumCasts && state.Surface.Count == expected.Length,
                "Aegis raw Surface counter and current-list equality match source after every event");
            for (var i = 0; i < expected.Length; ++i)
                Check(state.Surface[i].Origin == expected[i].Origin.ToVec3() && state.Surface[i].Activation == default
                    && ((MasterPlayer.Spatial.SafeZone.CircleTemplate)state.Surface[i].Shape).Radius == 4,
                    "Aegis source quantized frozen circle with default clock");
        }
        Effect(20626); // Hits while empty remain part of the later equality.
        Effect(20625, f.Center + new Vector3(.137f, 0, .271f));
        for (var i = 0; i < 4; ++i) Effect(20626);
        Effect(20625, f.Center + Vector3.UnitX * 10);
        for (var i = 0; i < 14; ++i) Effect(20626);
        Check(state.Surface.Count == 2 && state.SurfaceCount == 19, "Aegis nineteen hits retain two current locks");
        Effect(20626);
        Check(state.Surface.Count == 0 && state.SurfaceCount == 0, "Aegis twentieth exact total hit clears two locks");
        Effect(20625); Effect(999);
        f.Frame(1000, compare: false);
        Check(state.Surface.Count == 1, "Aegis no timeout invented for default-clock persistent lock");
        state.Clear();
        Check(state.Surface.Count == 0 && state.SurfaceCount == 0, "Aegis full lifecycle clear resets semantic state");
    }
}
