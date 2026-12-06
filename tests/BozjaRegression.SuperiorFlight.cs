using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunSuperiorFlight(Action<string, Action> run)
    {
        run("SuperiorFlight integrated fifteen components arena three original bosses no HP0 completion", SuperiorFlightLifecycle);
        foreach (var rule in SuperiorFlightCatalog.Definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Spread or BozjaRuleKind.CircleBait))
            foreach (var action in rule.Actions)
                run($"SuperiorFlight integrated {rule.Component} {action} cold raw clock watched Finish", () => SuperiorFlightStandard(action));
        run("SuperiorFlight integrated independent Cross Sharp Swipe queues center strip real Effects", SuperiorFlightIntegratedQueues);
        run("SuperiorFlight integrated cold Shield tether sixty status slots beta cache order", SuperiorFlightColdShield);
        run("SuperiorFlight integrated event Bombing line Command first Effect clears single raidwide clock", SuperiorFlightIntegratedEvents);
        run("SuperiorFlight integrated voidzone error withdraw hints navigation damage retain other drawing recover", SuperiorFlightOutputFailure);
        run("SuperiorFlight integrated complete Clear releases all original refs queues counters and diagnostics", SuperiorFlightClear);
    }

    private static CastrumFixture SuperiorFixture(bool combat = true, bool others = true)
    {
        var f = new CastrumFixture(combat, alliance: SuperiorFlightCatalog.Definition);
        if (others)
        {
            f.Actors.Add(Cll1Fixture.Actor(30, 0x2E11, f.Center));
            f.Actors.Add(Cll1Fixture.Actor(31, 0x2E12, f.Center));
        }
        return f;
    }

    private static void SuperiorFlightLifecycle()
    {
        using var f = SuperiorFixture(); f.Frame(0);
        Check(f.Source!.Components.Count == 15, "SuperiorFlight all15 actually activated");
        for (var x = f.Center.X - 45; x <= f.Center.X + 45; x += .371f)
            for (var z = f.Center.Z - 45; z <= f.Center.Z + 45; z += .417f)
                Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0), "SuperiorFlight source resolved arena exact");
        f.Change(1, a => a with { Hp = 0 }); f.Frame(1);
        Check(f.Native.Active, "SuperiorFlight HP0 does not imply dead flag");
        f.Change(1, a => a with { Dead = true }); f.Frame(2);
        Check(f.Native.Active, "SuperiorFlight primary dead but both original other bosses alive");
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(3);
        var cached = f.Native.SuperiorBeta;
        f.Actors.Add(Cll1Fixture.Actor(30, 0x2E11, f.Center)); f.Frame(4);
        Check(cached!.Destroyed && ReferenceEquals(cached, f.Native.SuperiorBeta), "SuperiorFlight cached Beta never replaced by same ID generation");
        f.Change(31, a => a with { Dead = true }); f.Frame(5);
        Check(!f.Native.Active, "SuperiorFlight completed using original destroyed beta even replacement alive");
    }

    private static void SuperiorFlightStandard(uint action)
    {
        using var f = SuperiorFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(action, total: 5.2f) }); f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.7);
        f.Frame(100);
        f.Change(20, a => a with { Cast = null }); f.Frame(101);
    }

    private static void SuperiorFlightIntegratedQueues()
    {
        using var f = SuperiorFixture(); f.Frame(0);
        var at = 1d;
        foreach (var action in new[] { 20416u, 20393u, 20396u, 21774u, 21775u })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at);
            f.Change(20, a => a with { Cast = null }); f.Frame(at + .1); at += 1;
        }
        Check(f.Native.SuperiorAoes.Crosses.Count == 2 && f.Native.SuperiorAoes.Turns.Count == 1 && f.Native.SuperiorAoes.Swipes.Count == 3,
            "SuperiorFlight queues survive watched Finish");
        f.Frame(1000);
        f.Effect(1001, 20417); f.Effect(1002, 20590); f.Effect(1003, 20592);
        Check(f.Native.SuperiorAoes.Crosses.Count == 1 && f.Native.SuperiorAoes.Turns.Count == 0 && f.Native.SuperiorAoes.Swipes.Count == 2,
            "SuperiorFlight real cross pop sharp clear swipe pop");
    }

    private static void SuperiorFlightColdShield()
    {
        using var f = SuperiorFixture(false);
        f.Change(100, a => a with { Tethers = [new ReplayTether(7, 1)], Statuses = [new ReplayStatus(2289, 0, 1, START.AddSeconds(30)) { SlotIndex = 59 }] });
        f.Frame(0); f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(ReferenceEquals(f.Native.SuperiorShield.AssignedBoss[0], f.Native.Primary), "SuperiorFlight cold Beta status before cache leaves tether primary");
        f.Frame(2);
        Check(ReferenceEquals(f.Native.SuperiorShield.AssignedBoss[0], f.Native.Primary), "SuperiorFlight caching does not invent status replay");
        f.Change(100, a => a with { Statuses = [new ReplayStatus(2289, 1, 1, START.AddSeconds(30)) { SlotIndex = 59 }] }); f.Frame(3);
        Check(ReferenceEquals(f.Native.SuperiorShield.AssignedBoss[0], f.Native.SuperiorBeta), "SuperiorFlight real changed state gains cached Beta");
        f.Party[0] = new(0, "", 101); f.Party[1] = new(1, "", 100); f.Frame(4);
        Check(ReferenceEquals(f.Native.SuperiorShield.AssignedBoss[0], f.Native.SuperiorBeta), "SuperiorFlight assignments belong old slots");
    }

    private static void SuperiorFlightIntegratedEvents()
    {
        using var f = SuperiorFixture(); f.Frame(0);
        AegisIcon(f, 1, 23, 100);
        Check(f.Native.SuperiorBait.Baits.Count == 1, "SuperiorFlight integrated actual Icon path");
        void Effect(double at, uint action, ulong target)
            => f.Frame(at, packet: new MechanicEventActionEffect(20, 1, action, target, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(20, action, target));
        Effect(2, 20406, 100); Effect(3, 20406, 101); Effect(4, 20405, 101);
        f.Change(20, a => a with { Cast = f.Spell(20413, 5) }); f.Frame(5);
        f.Change(20, a => a with { Cast = null }); f.Frame(6);
        Check(f.Native.SuperiorRaidwideActivation != default && f.Native.GlobalHints().Contains("Raidwide x3"), "SuperiorFlight one delayed raidwide survives ordinary Finish");
        Effect(7, 20414, 0); Effect(8, 20414, 0);
        Check(f.Native.SuperiorRaidwideActivation == default && f.Native.SuperiorRaidwideCasts == 2, "SuperiorFlight first Effect clears clock later only count");
    }

    private static void SuperiorFlightOutputFailure()
    {
        using var f = SuperiorFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(20409, 1) }); f.Frame(1);
        f.Native.SuperiorBombing.Start(20409, f.Native.Actors[20], START.AddSeconds(6));
        f.Change(20, a => a with { Cast = null }); f.Frame(2, compare: false);
        f.Native.SuperiorAoes.Start(20393, f.Center, 0, START, 5);
        f.Native.PrepareSuperiorOutputs(f.NativeViewer);
        Check(f.Native.SuperiorOutputError != null && !f.Native.Hints(f.NativeViewer).Any() && !f.Native.Navigation(f.NativeViewer).Any()
            && !f.Native.Damage(f.NativeViewer).Any(), "SuperiorFlight invalid original caster withdraws complete hint nav damage channels");
        Check(f.Native.Visible().Any(a => a.Cast.Rule.Component == "SharpTurn"), "SuperiorFlight unrelated background drawing retained during voidzone failure");
        f.Change(20, a => a with { Cast = f.Spell(999, 3) with { IsSpell = false } }); f.Frame(3, compare: false);
        f.Native.PrepareSuperiorOutputs(f.NativeViewer);
        Check(f.Native.SuperiorOutputError == null && f.Native.Navigation(f.NativeViewer).Any(), "SuperiorFlight current original nonSpell cast recovers retained prediction");
    }

    private static void SuperiorFlightClear()
    {
        using var f = SuperiorFixture(); f.Frame(0);
        f.Native.SuperiorBait.Icon(23, f.Native.Primary!, f.NativeViewer, START);
        f.Native.SuperiorShield.Tether(0, 7, f.Native.Primary);
        f.Native.SuperiorLines.Effect(20406, f.Native.Actors[20], 100, f.NativeViewer, START);
        f.Native.SuperiorAoes.Start(20393, f.Center, 0, START, 5);
        f.Native.Clear();
        Check(f.Native.SuperiorBeta == null && f.Native.SuperiorChi == null
            && f.Native.SuperiorShield.AssignedBoss.All(a => a == null) && f.Native.SuperiorBait.Baits.Count == 0
            && f.Native.SuperiorLines.Lines.Count == 0 && f.Native.SuperiorAoes.Turns.Count == 0
            && f.Native.SuperiorBombing.CastCount + f.Native.SuperiorBarrage.EventCount == 0
            && f.Native.SuperiorOutputError == null && f.Native.SuperiorInputError == null,
            "SuperiorFlight region teardown releases every mechanism original reference and output error");
    }
}
