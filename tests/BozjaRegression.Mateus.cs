using System.Numerics;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Quests;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunMateus(Action<string, Action> run)
    {
        foreach (var component in new[] { "HypothermalCombustion", "DarkBlizzardIII", "Chill", "BlizzardIV", "Snowpierce" })
            run("Mateus source active standard cast " + component, () => MateusStandard(component));
        run("Mateus source eleven components cold Created hot EAnim and real mixed tower Effects", MateusFullTowers);
        run("Mateus source continuous FinRays FlashFreeze any raw cast and last Totema event", MateusFullCleaves);
        run("Mateus source real Froth slots Snowpierce dynamic length and bubble union cones", MateusFullAir);
        run("Mateus source real Sphere repeated tether old Party and native NPC filtering", MateusFullSphere);
        run("Mateus source hot Created dead Sphere observes old Party before OpDead", MateusCreatedDeadSphere);
        run("Mateus source retirement releases unfinished Snowpierce original references", MateusRetireRush);
        run("Mateus source default lifecycle owner cleanup and complete potential target priorities", MateusLifecycle);
    }

    private static CastrumFixture MateusFixture(bool combat = true) => new(combat, alliance: MateusCatalog.Definition);

    private static void MateusStandard(string component)
    {
        using var f = MateusFixture();
        var rule = MateusCatalog.Definition.Rules.Single(r => r.Component == component);
        f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], 1, target: 100) });
        f.Frame(1);
        f.Change(100, a => a with { Position = a.Position + new Vector3(.37f, 0, 2.17f) }); f.Frame(2);
        f.Change(20, a => a with { Cast = null }); f.Frame(3);
        Check(!f.Native.Casts.Any(c => c.Rule == rule) && !f.Native.Rushes.Any(), "Mateus ordinary Finish consumes actual component");
    }

    private static void MateusFullTowers()
    {
        using var f = MateusFixture(false);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1F9E, f.Center + Vector3.UnitX * 4));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x1EA1A1, f.Center + Vector3.UnitX * -4));
        f.Frame(0);
        Check(f.Native.MateusTowerState.Items.Count == 0, "Mateus preactivation Created waits for cold replay");
        f.Change(1, a => a with { InCombat = true }); f.Frame(5);
        Check(f.Native.MateusSpiral.Aoes.Count == 228 && f.Native.MateusTowerState.Items.Single().Activation == START.AddSeconds(15),
            "Mateus cold Created uses activation now not actor birth");
        f.Frame(6, packet: new MechanicEventEObjAnimation(32, 4, 8), native: () => f.Region.EAnim(32, 0x00040008));
        f.Party.Add(new(63, "", 100)); f.Frame(6.5);
        f.Effect(7, 9780);
        f.Effect(8, 10046, 31);
        f.Change(32, a => a with { Position = a.Position + Vector3.UnitZ });
        f.Frame(9, packet: new MechanicEventEObjAnimation(32, 1, 2), native: () => f.Region.EAnim(32, 0x00010002));
        Check(f.Native.MateusTowerState.Items.Count == 1, "Mateus moved EAnim preserves old tower");
        f.Actors.RemoveAll(a => a.Id == 31); f.Frame(100);
        Check(f.Native.MateusSpiral.Aoes.Count == 228 && f.Native.MateusSpiral.Casts == 1, "Mateus spiral neither destroy nor TTL consumes");
    }

    private static void MateusFullCleaves()
    {
        using var f = MateusFixture();
        f.Change(1, a => a with { TargetId = 101 });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1FA5, f.Center + Vector3.UnitZ * 3) with { TargetId = 100 });
        f.Actors.Add(Cll1Fixture.Actor(32, 0x1F9D, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(33, 0x1F9D, f.Center));
        f.Frame(0);
        f.Change(1, a => a with { Cast = f.Spell(999, 1) with { IsSpell = false } }); f.Frame(1);
        Check(!f.Native.MateusCleaves(MateusCatalog.Definition.Rules.Single(r => r.Component == "FlashFreeze")).Any(), "Mateus any raw cast hides FlashFreeze");
        f.Change(1, a => a with { Cast = null }); f.Frame(2);
        f.Actors.RemoveAll(a => a.Id == 32); f.Frame(3);
        Check(!f.Native.MateusCleaves(MateusCatalog.Definition.Rules.Single(r => r.Component == "FlashFreeze")).Any(),
            "Mateus one Totema destruction disables despite another remaining");
        f.Actors.Add(Cll1Fixture.Actor(34, 0x1F9D, f.Center)); f.Frame(4);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitZ * -5 }); f.Frame(5);
        f.Change(31, a => a with { Dead = true }); f.Frame(6);
        f.Change(1, a => a with { Targetable = false }); f.Frame(7);
    }

    private static void MateusFullAir()
    {
        using var f = MateusFixture();
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1FA3, f.Center + Vector3.UnitX * 3));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x1FA3, f.Center + Vector3.UnitZ * -5));
        f.Change(100, a => a with { Statuses = [new ReplayStatus(1429, 5, 1, START.AddSeconds(-1)) { SlotIndex = 59 }] });
        f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(9792, 1) }); f.Frame(1);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitZ * 8 }); f.Frame(2);
        f.Change(31, a => a with { Position = f.Center + Vector3.UnitX }); f.Frame(3);
        f.Change(100, a => a with { Statuses = [
            new ReplayStatus(1429, 4, 1, START) { SlotIndex = 0 }, new ReplayStatus(1429, 9, 1, START) { SlotIndex = 59 }] }); f.Frame(4);
        f.Actors.RemoveAll(a => a.Id == 31); f.Frame(5);
        Check(f.Native.MateusAir.Positions.Count == 2, "Mateus moved Froth retains locked old circle independently of Snowpierce live enemies");
        f.Change(20, a => a with { Cast = null }); f.Frame(6);
    }

    private static void MateusFullSphere()
    {
        using var f = MateusFixture(false);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1FA6, f.Center) with { Tethers = [new(8, 100)] });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(f.Native.MateusKite.Baits.Count == 1, "Mateus cold tether exact activation");
        f.Frame(1.5, packet: new MechanicEventTether(31, 8, 100), native: () => f.Region.Tether(31, 8, 100));
        Check(f.Native.MateusKite.Baits.Count == 1, "Mateus real repeated OpTether first unbinds unlike direct callback");
        f.Change(31, a => a with { Dead = true }); f.Frame(2);
        f.Change(100, a => a with { Dead = true }); f.Frame(3);
        f.Change(31, a => a with { Dead = false }); f.Frame(4);
        f.Actors.RemoveAll(a => a.Id == 31); f.Frame(5);
        Check(f.Native.MateusKite.Baits.Count == 0, "Mateus real Destroy untethers before removal");
    }

    private static void MateusLifecycle()
    {
        using var f = MateusFixture();
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1F9E, f.Center));
        f.Frame(0);
        Check(f.Native.TargetPriority(Cll1Fixture.Actor(50, 123, f.Center)) == 1
            && f.Native.TargetPriority(f.Actors.Single(a => a.Id == 1)) == 0, "Mateus all potential targets priority independent of draw group");
        var boss = f.Actors.Single(a => a.Id == 1) with { IsEnemy = true, ObjectIndex = 2 };
        var add = Cll1Fixture.Actor(50, 0x1FA0, f.Center) with { IsEnemy = true, ObjectIndex = 4, InCombat = true };
        Check(QuestTargetPriority.Select(734, [boss, add], 1, f.Center, assignedPriority: f.Native.TargetPriority) == 50,
            "Mateus actual T734 native target adapter selects add above Boss priority");
        f.Frame(1, packet: new MechanicEventDirectorUpdate(0, 0x40000005, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005));
        Check(f.Native.MateusSpiral.Aoes.Count == 0 && f.Native.MateusTowerState.Items.Count == 0 && f.Native.MateusKite.Delays.Count == 0,
            "Mateus Director releases model output and original references");
        f.Region.Clear();
        Check(f.Native.MateusAir.Positions.Count == 0, "Mateus owner clear");
    }

    private static void MateusCreatedDeadSphere()
    {
        using var f = MateusFixture();
        f.Party.Add(new(24, "", 31));
        f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1FA6, f.Center) with { Dead = true, Tethers = [new(8, 100)] });
        f.Frame(1);
        var source = f.Source!.Components.OfType<StretchTetherSingle>().Single();
        CompareMateusSphere(source, f.Native.MateusKite, f);
        var bait = f.Native.MateusKite.Baits.Single();
        Check(ReferenceEquals(bait.Source, f.NativeViewer) && ReferenceEquals(bait.Target, f.Native.Actors[31])
            && bait.Target.Actor.Dead, "Mateus hot Create alive tether classification then final Dead snapshot");
    }

    private static void MateusRetireRush()
    {
        using var f = MateusFixture();
        f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(9792, 1) }); f.Frame(1);
        Check(f.Native.Rushes.Count == 1, "Mateus unfinished Snowpierce holds actual source and target");
        f.Change(1, a => a with { Dead = true, Hp = 0 }); f.Frame(2);
        f.Frame(3);
        Check(!f.Native.Active && f.Native.Rushes.Count == 0,
            "Mateus retired phase releases unfinished Rush original references without Finish");
    }
}
