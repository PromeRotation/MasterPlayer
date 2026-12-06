using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Spatial.SafeZone;

internal static partial class BozjaRegression
{
    private static void RunSuperiorFlightVoidzone(Action<string, Action> run)
    {
        foreach (var p in new[] { ("IncendiaryBombing", 20409u, 0x1EAEC8u, 8f, .6d), ("IncendiaryBarrage", 20399u, 0x1EB07Bu, 27f, .9d) })
            run($"SuperiorFlight voidzone source {p.Item1} cast event ground ordering dynamic target one per Update no TTL", () =>
                SuperiorFlightVoidzoneOracle(p.Item1, p.Item2, p.Item3, p.Item4, p.Item5));
        run("SuperiorFlight voidzone source duplicate Start Finish original null diagnostics no replacement", SuperiorFlightVoidzoneResidual);
    }

    private static void SuperiorFlightVoidzoneOracle(string component, uint action, uint groundOid, float radius, double delay)
    {
        using var f = AegisOracleFixture(); f.Frame(0, compare: false);
        var source = SuperiorFlightSource(f, component);
        var native = new SuperiorFlightVoidzone(action, groundOid, radius, delay);
        var point = f.Center + new Vector3(.137f, 0, .271f);
        f.Change(20, a => a with { Cast = f.Spell(action, 1, 5.2f, point, 101) }); f.Frame(1, compare: false);
        var caster = f.Session.World.Actors.Find(20)!;
        source.OnCastStarted(caster, caster.CastInfo!);
        native.Start(action, f.Native.Actors[20], START.AddSeconds(1).AddSeconds(5.2f + .3f));
        Compare();
        f.Change(101, a => a with { Position = point + Vector3.UnitX * 3 }); f.Frame(2, compare: false);
        Compare();
        f.Change(20, a => a with { Cast = f.Spell(999, 2, 10, point + Vector3.UnitZ, 999) with { IsSpell = false } });
        f.Frame(3, compare: false);
        Compare();
        Check(native.Visible(f.Native.Actors).Single().Origin == point + Vector3.UnitZ,
            "SuperiorFlight cast output uses original caster current nonSpell Loc after missing current target");
        source.OnCastFinished(caster, new ActorCastInfo { Action = new(ActionType.Spell, action) });
        native.Finish(action, 20);
        Compare();
        f.Change(20, a => a with { Cast = null }); f.Frame(4, compare: false);
        for (var i = 0; i < 2; ++i)
        {
            source.OnEventCast(caster, new(new(ActionType.Spell, action), 101, 0, 0, point, 0, 0, default));
            native.Effect(action, f.Native.Actors[101].Actor.Position, START.AddSeconds(4));
            Compare();
        }
        var frozen = native.Visible(f.Native.Actors)[0].Origin;
        f.Change(101, a => a with { Position = point + Vector3.UnitX * 20 }); f.Frame(5, compare: false);
        Check(native.Visible(f.Native.Actors)[0].Origin == frozen, "SuperiorFlight event prediction freezes event target position");
        f.Actors.Add(Cll1Fixture.Actor(70, groundOid, frozen) with { EventState = 7 });
        f.Frame(6, compare: false); native.Created(f.Native.Actors[70]);
        source.Update(); native.Update(f.Native.Actors.Values); Compare();
        Check(native.EventCount == 2, "SuperiorFlight hidden EventState7 ground cannot consume event predictions");
        f.Change(70, a => a with { EventState = 0, Dead = true, Targetable = false }); f.Frame(7, compare: false);
        source.Update(); native.Update(f.Native.Actors.Values); Compare();
        Check(native.EventCount == 1 && native.Visible(f.Native.Actors).Length == 2,
            "SuperiorFlight ground consumes only first event even dead untargetable and publishes quantized body");
        Compare(); Compare();
        Check(native.EventCount == 1, "SuperiorFlight repeated output queries never consume residual prediction");
        source.Update(); native.Update(f.Native.Actors.Values); Compare();
        Check(native.EventCount == 0, "SuperiorFlight next Update consumes next matching event");
        f.Frame(1000, compare: false); Compare();
        var old = f.Native.Actors[70];
        f.Actors.RemoveAll(a => a.Id == 70); f.Frame(1001, compare: false); native.Destroyed(old);
        Compare();
        Check(native.Visible(f.Native.Actors).Length == 0, "SuperiorFlight original ground destruction removes cached body");
        native.Clear();
        Check(native.CastCount + native.EventCount + native.NumCasts == 0, "SuperiorFlight voidzone fresh lifecycle clears counts and caches");

        void Compare()
        {
            var expected = source.ActiveAOEs(0, f.Viewer).ToArray();
            var actual = native.Visible(f.Native.Actors);
            Check(native.Error == null && expected.Length == actual.Length && source.NumCasts == native.NumCasts,
                "SuperiorFlight voidzone three-layer count and real Effect counter");
            for (var i = 0; i < expected.Length; ++i)
                Check(expected[i].Origin.ToVec3() == actual[i].Origin && expected[i].Activation == actual[i].Activation
                    && ((AOEShapeCircle)expected[i].Shape).Radius == ((CircleTemplate)actual[i].Shape).Radius
                    && expected[i].Risky == actual[i].Risky,
                    "SuperiorFlight voidzone ordered exact shape position activation risk");
        }
    }

    private static void SuperiorFlightVoidzoneResidual()
    {
        using var f = AegisOracleFixture();
        f.Change(20, a => a with { Cast = f.Spell(20409) }); f.Frame(0, compare: false);
        var source = SuperiorFlightSource(f, "IncendiaryBombing");
        var native = new SuperiorFlightVoidzone(20409, 0x1EAEC8, 8, .6d);
        var caster = f.Session.World.Actors.Find(20)!;
        for (var i = 0; i < 2; ++i)
        {
            source.OnCastStarted(caster, caster.CastInfo!);
            native.Start(20409, f.Native.Actors[20], START.AddSeconds(5f + .3f));
        }
        source.OnCastFinished(caster, caster.CastInfo!); native.Finish(20409, 20);
        f.Change(20, a => a with { Cast = null }); f.Frame(1, compare: false);
        var threw = false;
        try { _ = source.ActiveAOEs(0, f.Viewer).Length; }
        catch (NullReferenceException) { threw = true; }
        Check(threw && native.Visible(f.Native.Actors).Length == 0 && native.Error != null && native.CastCount == 1,
            "SuperiorFlight source null residual explicitly represented by diagnostic without deleting state");
        var old = f.Native.Actors[20];
        f.Actors.RemoveAll(a => a.Id == 20); f.Frame(2, compare: false);
        f.Actors.Add(Cll1Fixture.Actor(20, 0x233C, f.Center) with { Cast = f.Spell(20409, 3) }); f.Frame(3, compare: false);
        Check(old.Destroyed && native.Visible(f.Native.Actors).Length == 0 && native.Error != null && native.CastCount == 1,
            "SuperiorFlight same ID new caster cannot heal retained original reference");
    }
}
