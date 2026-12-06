using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

internal static partial class BozjaRegression
{
    private static void RunSuperiorFlightAoes(Action<string, Action> run)
    {
        run("SuperiorFlight queue source Cross measured cardinal offsets paired append single real Effect", () =>
            SuperiorFlightQueue("HighOrderExplosiveBlastCross", [20416, 20416], [20417, 999, 20417, 20417, 20417]));
        run("SuperiorFlight queue source SharpTurn six actions independent all clear no ordinary Finish", () =>
            SuperiorFlightQueue("SharpTurn", [20393, 20394, 21777, 21778, 21779, 21780], [20591, 999, 20589]));
        run("SuperiorFlight queue source SlidingSwipe four actions sticky risk colors hidden promotion FIFO", () =>
            SuperiorFlightQueue("SlidingSwipe", [20396, 20397, 21774, 21775], [20589, 20591, 20592, 20591]));
        run("SuperiorFlight queue source SlidingSwipe no query before Effect original hidden state", SuperiorFlightUnqueried);
    }

    // These component-level oracles use a real world feed and a loaded module
    // only to supply clock/caster state. Full A22 lifecycle is a separate gate.
    private static GenericAOEs SuperiorFlightSource(CastrumFixture f, string component)
        => (GenericAOEs)Activator.CreateInstance(typeof(BossModule).Assembly
            .GetType("BossMod.Shadowbringers.Alliance.A22SuperiorFlightUnits." + component, true)!,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [f.Source!], null)!;

    private static List<SuperiorFlightAoe> SuperiorFlightList(SuperiorFlightAoes state, string component)
        => component switch { "SharpTurn" => state.Turns, "SlidingSwipe" => state.Swipes, _ => state.Crosses };

    private static void SuperiorFlightQueue(string component, uint[] actions, uint[] effects)
    {
        using var f = AegisOracleFixture(); f.Frame(0, compare: false);
        var source = SuperiorFlightSource(f, component);
        var state = new SuperiorFlightAoes();
        var at = 0d;
        foreach (var action in actions)
            foreach (var total in new[] { .01f, 5f, 5.2f })
            {
                f.Change(20, a => a with { Cast = f.Spell(action, at, total, f.Center + new Vector3(.137f, 0, .271f)) });
                f.Frame(at, compare: false);
                var caster = f.Session.World.Actors.Find(20)!;
                source.OnCastStarted(caster, caster.CastInfo!);
                state.Start(action, f.Actors.Single(a => a.Id == 20).Cast!.Location, .47f, START.AddSeconds(at), total + .3f);
                Compare();
                at += .1;
            }
        f.Frame(1000, compare: false);
        source.OnCastFinished(f.Session.World.Actors.Find(20)!, new ActorCastInfo { Action = new(ActionType.Spell, actions[0]) });
        Compare();
        foreach (var action in effects)
        {
            source.OnEventCast(f.Session.World.Actors.Find(20)!, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
            state.Effect(action);
            Compare();
        }
        state.Clear();
        Check(state.Crosses.Count + state.Swipes.Count + state.Turns.Count == 0, "SuperiorFlight fresh lifecycle clears all independent queues");

        void Compare() => CompareSuperiorFlight(source, state, component, f);
    }

    private static void CompareSuperiorFlight(GenericAOEs source, SuperiorFlightAoes state, string component, CastrumFixture f, bool query = true)
    {
        var list = SuperiorFlightList(state, component);
        if (query)
        {
            var expected = source.ActiveAOEs(0, f.Viewer).ToArray();
            var actual = component == "SlidingSwipe" ? state.VisibleSwipes().ToArray() : list.ToArray();
            Check(expected.Length == actual.Length, "SuperiorFlight queried visible prefix count");
        }
        var raw = (List<GenericAOEs.AOEInstance>)source.GetType().GetField("_aoes", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source)!;
        Check(raw.Count == list.Count, "SuperiorFlight raw list count including hidden tail");
        for (var i = 0; i < raw.Count; ++i)
        {
            var expected = raw[i]; var actual = list[i];
            Check(expected.Origin.ToVec3() == actual.Origin && expected.Rotation.Rad == actual.Rotation
                && expected.Activation == actual.Activation && expected.Risky == actual.Risky
                && (expected.Color == Colors.Danger) == actual.Danger,
                $"SuperiorFlight {component}/{i} exact position/rotation/clock/Risky/sticky color");
            if (expected.Shape is AOEShapeCross cross)
                Check(actual.Shape is DungeonCrossTemplate shape && shape.Length == cross.Length && shape.HalfWidth == cross.HalfWidth,
                    "SuperiorFlight exact cross shape");
            else
            {
                var rect = (AOEShapeRect)expected.Shape;
                Check(actual.Shape is RayRectangleTemplate shape && shape.Length == rect.LengthFront
                    && shape.MaxLocalX == rect.HalfWidth && shape.MinLocalX == -rect.HalfWidth && rect.LengthBack == 0,
                    "SuperiorFlight exact forward rectangle");
            }
        }
    }

    private static void SuperiorFlightUnqueried()
    {
        using var f = AegisOracleFixture(); f.Frame(0, compare: false);
        var source = SuperiorFlightSource(f, "SlidingSwipe");
        var state = new SuperiorFlightAoes();
        foreach (var action in new[] { 20396u, 20397u, 21774u })
        {
            f.Change(20, a => a with { Cast = f.Spell(action) }); f.Frame(0, compare: false);
            var caster = f.Session.World.Actors.Find(20)!;
            source.OnCastStarted(caster, caster.CastInfo!);
            state.Start(action, caster.CastInfo!.LocXZ.ToVec3(), .47f, START, 5f + .3f);
        }
        CompareSuperiorFlight(source, state, "SlidingSwipe", f, query: false);
        source.OnEventCast(f.Session.World.Actors.Find(20)!, new(new(ActionType.Spell, 20591), 0, 0, 0, default, 0, 0, default));
        state.Effect(20591);
        CompareSuperiorFlight(source, state, "SlidingSwipe", f, query: false);
        CompareSuperiorFlight(source, state, "SlidingSwipe", f);
        source.OnEventCast(f.Session.World.Actors.Find(20)!, new(new(ActionType.Spell, 20592), 0, 0, 0, default, 0, 0, default));
        state.Effect(20592);
        CompareSuperiorFlight(source, state, "SlidingSwipe", f);
        Check(state.Swipes.Single() is { Risky: true, Danger: false }, "SuperiorFlight hidden original promoted only when queried");
    }
}
