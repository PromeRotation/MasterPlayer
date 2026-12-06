using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunXun(Action<string, Action> run)
    {
        foreach (var rule in XunCatalog.Definition.Rules.Where(r => r.Actions.Length > 0))
            foreach (var action in rule.Actions)
                run($"Xun source standard cold hot watched Finish {rule.Component}/{action}", () => XunStandard(rule, action));
        run("Xun source exact exported arena and client manifest", XunManifest);
        run("Xun source Energy Timeline duplicates original generation no Destroy TTL", XunEnergy);
        run("Xun source laser slot59 cold Pet hot Player shared clock strict risk", XunLaser);
        run("Xun source laser original Destroy duplicate status slots and cross source effect filter", XunLaserGeneration);
        run("Xun source original MengZi cache HP0 and completion before UpdateModule", XunLifecycle);
        run("Xun source grouped 98 99 100 sorting unrelated Finish", XunGrouped);
        run("Xun source tracking refresh identity expiry cold slot order all actor types", XunRefresh);
        run("Xun source raidwide alliance slots and lazy Meng Created order", XunPartyAndMeng);
        run("Xun source precombat distance unload fresh lazy cache and explicit Clear", XunUnload);
    }

    private static CastrumFixture XunFixture(bool combat = true, bool meng = true)
    {
        var f = new CastrumFixture(combat: combat, alliance: XunCatalog.Definition);
        if (meng) f.Actors.Add(Cll1Fixture.Actor(2, 0x3196, f.Center + Vector3.UnitZ * 8));
        return f;
    }

    private static void XunManifest()
    {
        using var f = XunFixture(); f.Frame(0);
        Check(f.Source!.Components.Count() == 4 && f.Native.ActiveRules.Count() == 4, "Xun four actual components");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(9921)?.Singular.ToString() == XunCatalog.Definition.Name,
            "Xun client name");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(779)?.TerritoryType.RowId == 966, "Xun CFC");
        foreach (var id in new uint[] { 23554, 23557, 24696, 24697, 23558, 23560, 23561 })
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(id) != null
                && new ActionID(ActionType.Spell, id).CastTimeExtra() == 0, "Xun seven consumed client rows");
        for (var x = 774f; x < 826; x += .271f)
            for (var z = 774f; z < 826; z += .317f)
                Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0), "Xun actual clipped arena");
        Check(!f.Native.Arena.Contains(new(824.49f, 0, 824.49f), 0), "Xun corner cut cannot become full square");
        Check(f.Native.XunDrawEnemies().Select(a => a.Actor.Id).SequenceEqual(new ulong[] { 1, 2 }), "Xun enemy draw order");
    }

    private static void XunStandard(BozjaRule rule, uint action)
    {
        using var f = XunFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(action, .1, .01f) }); f.Frame(.1);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.2);
        f.Change(20, a => a with { Position = f.Center + new Vector3(1.37f, 0, 4.71f), Rotation = 1.1f }); f.Frame(10);
        f.Change(20, a => a with { Cast = null }); f.Frame(11);
        Check(!f.Native.Casts.Any(c => c.Rule == rule), "Xun watched Finish consumes");
        f.Change(20, a => a with { Cast = f.Spell(action, 12) }); f.Frame(12);
        f.Change(20, a => a with { Cast = null }); f.Frame(13);
    }

    private static void XunTimeline(CastrumFixture f, double at, ushort id, ulong actor = 50)
        => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actor, id),
            native: () => f.Region.PlayActionTimeline(actor, id));

    private static void XunEnergy()
    {
        using var f = XunFixture();
        f.Actors.Add(Cll1Fixture.Actor(50, 0x3197, f.Center + new Vector3(.371f, 0, .713f)) with { Kind = 1, SubKind = 4 });
        f.Frame(0);
        Check(f.Native.HeavyEnergy.Count == 0, "Xun Energy Created does not synthesize Timeline");
        XunTimeline(f, .1, 0x11D2); XunTimeline(f, .2, 0x11D2);
        var old = f.Native.HeavyEnergy[0];
        Check(f.Native.HeavyEnergy.Count == 2 && ReferenceEquals(old, f.Native.HeavyEnergy[1]), "Xun duplicate Timeline original player actor");
        f.Change(50, a => a with { Dead = true, Targetable = false, Position = f.Center + new Vector3(2.713f, 0, 4.317f), Rotation = 1.7f }); f.Frame(100);
        f.Effect(100.1, 23560, 50);
        Check(f.Native.HeavyEnergy.Count == 2, "Xun Player effect ignored by BossModule");
        XunTimeline(f, 100.2, 0x11E7);
        Check(f.Native.HeavyEnergy.Count == 1, "Xun Timeline stop removes first original");
        f.Actors.RemoveAll(a => a.Id == 50); f.Frame(101);
        Check(ReferenceEquals(old, f.Native.HeavyEnergy.Single()), "Xun Destroy retains original");
        f.Actors.Add(Cll1Fixture.Actor(50, 0x3197, f.Center)); f.Frame(102);
        XunTimeline(f, 103, 0x11D2);
        f.Effect(104, 23560, 50);
        Check(ReferenceEquals(old, f.Native.HeavyEnergy.Single()), "Xun effect only current original source generation");
        XunTimeline(f, 105, 0x11E7);
        Check(f.Native.HeavyEnergy.Count == 1, "Xun new generation timeline cannot consume old");
    }

    private static ReplayStatus XunTracking(int slot, ushort param = 0)
        => new(2056, param, 0, START.AddSeconds(100)) { SlotIndex = slot };

    private static void XunLaser()
    {
        using var f = XunFixture(false);
        f.Actors.Add(Cll1Fixture.Actor(50, 0x3199, f.Center) with { Kind = 2, SubKind = 2, Statuses = [XunTracking(59)] });
        f.Frame(0); f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(f.Native.XunLasers.Count == 1 && f.Native.XunLasers[0].IsPet, "Xun cold replay includes Pet real slot59");
        var activation = f.Native.XunLaserActivation;
        f.Frame((activation - START).TotalSeconds - 1);
        Check(!f.Native.Visible().Single().Risky && !f.Native.Navigation(f.NativeViewer).Any(), "Xun exact threshold is not risky");
        f.Frame((activation - START).TotalSeconds - 1 + .000001);
        Check(f.Native.Visible().Single().Risky && f.Native.Navigation(f.NativeViewer).Count() == 1, "Xun next microsecond risky");
        f.Change(50, a => a with { Statuses = [XunTracking(59, 1)] }); f.Frame(8);
        Check(f.Native.XunLaserActivation == activation && f.Native.XunLasers.Count == 1, "Xun hot Pet Gain excluded");
        f.Change(100, a => a with { Statuses = [XunTracking(59)] }); f.Frame(9);
        Check(f.Native.XunLasers.Count == 2 && f.Native.XunLaserActivation == START.AddSeconds(15.6d)
            && f.Native.Visible().All(a => !a.Risky), "Xun hot Player Gain resets all shared clock");
        f.Change(100, a => a with { Statuses = [] }); f.Frame(10);
        f.Frame(1000);
        Check(f.Native.XunLasers.Count == 2, "Xun Lose death elapsed do not clear");
    }

    private static void XunLaserGeneration()
    {
        using var f = XunFixture();
        f.Frame(0);
        f.Change(20, a => a with { Statuses = [XunTracking(0), XunTracking(59)], Position = f.Center + new Vector3(.371f, 0, .713f) });
        f.Frame(1);
        var old = f.Native.XunLasers[0];
        Check(f.Native.XunLasers.Count == 2 && ReferenceEquals(old, f.Native.XunLasers[1]), "Xun duplicate real slots append");
        f.Change(20, a => a with { Cast = f.Spell(23561, 2), Dead = true, Targetable = false, Position = f.Center + Vector3.UnitX * 3.713f }); f.Frame(2);
        f.Change(20, a => a with { Cast = null }); f.Frame(3);
        Check(f.Native.XunLasers.Count == 2, "Xun ordinary Finish not effect");
        f.Actors.RemoveAll(a => a.Id == 20); f.Frame(4);
        f.Actors.Add(Cll1Fixture.Actor(20, 0x233C, f.Center)); f.Frame(5);
        Check(f.Native.XunLasers.All(a => ReferenceEquals(a, old)), "Xun Destroy and recreated ID retain old reference");
        f.Effect(6, 23561, 100);
        Check(f.Native.XunLasers.Count == 2, "Xun Player effect cannot clear");
        f.Effect(7, 23561, 1);
        Check(f.Native.XunLasers.Count == 0 && f.Native.XunLaserActivation == default, "Xun cross NPC effect clears entire list");
    }

    private static void XunLifecycle()
    {
        using var f = XunFixture(false); f.Frame(0);
        var meng = f.Native.XunMengZi;
        Check(meng?.Actor.Id == 2 && f.Native.XunDrawEnemies().Count() == 2, "Xun precombat UpdateModule caches Meng");
        f.Change(1, a => a with { InCombat = true, Hp = 0 }); f.Change(2, a => a with { Hp = 0 }); f.Frame(1);
        Check(f.Native.Active, "Xun custom completion ignores both HP0");
        f.Change(1, a => a with { Dead = true }); f.Frame(2);
        Check(f.Native.Active, "Xun original live Meng prevents completion");
        f.Actors.RemoveAll(a => a.Id == 2);
        f.Actors.Add(Cll1Fixture.Actor(3, 0x3196, f.Center)); f.Frame(3);
        Check(f.Native.Completed && !f.Native.Active && f.Native.XunMengZi == null && meng!.Destroyed, "Xun old destroyed Meng completes and unload releases cache");
        using var first = XunFixture(meng: false); first.Frame(0);
        first.Actors.Add(Cll1Fixture.Actor(2, 0x3196, first.Center));
        first.Change(1, a => a with { Dead = true }); first.Frame(1);
        Check(first.Native.Completed, "Xun completion before same frame UpdateModule caches new Meng");
        using var wipe = XunFixture(); wipe.Frame(0);
        wipe.Change(20, a => a with { Statuses = [XunTracking(59)] }); wipe.Frame(1);
        wipe.Frame(2, packet: new MechanicEventDirectorUpdate(0, 0x40000005, 0, 0, 0, 0), native: () => wipe.Region.Director(0x40000005));
        Check(!wipe.Native.Active && wipe.Native.XunLasers.Count == 0 && wipe.Native.HeavyEnergy.Count == 0, "Xun wipe releases state");
        Check(wipe.Native.XunLaserActivation == default && wipe.Native.XunMengZi == null
            && typeof(BozjaEncounter).GetField("xunMengCandidates", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(wipe.Native) == null,
            "Xun wipe releases shared clock and private lazy cache");
    }

    private static void XunGrouped()
    {
        using var f = XunFixture(); f.Frame(0);
        var actor = f.Session.World.Actors.Find(20)!;
        for (var i = 0; i < 101; ++i)
        {
            var action = new uint[] { 23554, 23557, 24696, 24697 }[i % 4];
            var cast = f.Spell(action, 0, i % 7 + 1);
            actor.CastInfo = new() { Action = new(ActionType.Spell, action), TotalTime = i % 7 + 1, Rotation = new(.47f), Location = cast.Location };
            f.Native.Actors[20].Cast = cast;
            f.Source!.Components.Single(c => c.GetType().Name == "DeployArmaments").OnCastStarted(actor, actor.CastInfo);
            f.Native.Start(f.Native.Actors[20]);
            if (i >= 97) f.Compare();
        }
        f.Source!.Components.Single(c => c.GetType().Name == "DeployArmaments").OnCastFinished(actor, new() { Action = new(ActionType.Spell, 999) });
        f.Native.Finish(f.Native.Actors[20], f.Spell(999)); f.Compare();
        Check(f.Native.Casts.Count == 100, "Xun grouped unrelated Finish deletes first caster match");
    }

    private static void XunRefresh()
    {
        using var f = XunFixture(false);
        f.Change(20, a => a with { Statuses = [XunTracking(59), XunTracking(0)] });
        f.Change(100, a => a with { Statuses = [XunTracking(59) with { ZeroRemainingTime = true }] });
        f.Actors.Add(Cll1Fixture.Actor(50, 0x3199, f.Center) with { Kind = 2, SubKind = 2, Statuses = [XunTracking(59)] });
        f.Frame(0); f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(f.Native.XunLasers.Select(a => a.Actor.Id).SequenceEqual(new ulong[] { 20, 20, 100, 50 })
            && f.Native.XunLaserActivation == START.AddSeconds(7.6d), "Xun component actor then real slot order cold expiry ignored");
        var oldClock = f.Native.XunLaserActivation;
        f.Change(20, a => a with { Statuses = [XunTracking(59), XunTracking(0) with { ExpiresAt = START.AddSeconds(101) }] }); f.Frame(2);
        Check(f.Native.XunLasers.Count == 4 && f.Native.XunLaserActivation == oldClock, "Xun expiry plus exactly one no Gain");
        f.Change(20, a => a with { Statuses = [XunTracking(59), XunTracking(0) with { ExpiresAt = START.AddSeconds(103) }] }); f.Frame(3);
        Check(f.Native.XunLasers.Count == 5 && f.Native.XunLaserActivation == START.AddSeconds(9.6d), "Xun expiry plus two Gain");
        f.Change(20, a => a with { Statuses = [XunTracking(59, 1)] }); f.Frame(4);
        Check(f.Native.XunLasers.Count == 6 && f.Native.XunLaserActivation == START.AddSeconds(10.6d), "Xun param Gain and slot Lose independent");
        f.Change(20, a => a with { Statuses = [XunTracking(59, 1) with { SourceId = 1 }] }); f.Frame(5);
        Check(f.Native.XunLasers.Count == 7, "Xun source replacement Lose Gain appends");
        foreach (var (id, subKind) in new[] { (60UL, (byte)3), (61UL, (byte)9) })
            f.Actors.Add(Cll1Fixture.Actor(id, 0x3199, f.Center) with { Kind = 2, SubKind = subKind, Statuses = [XunTracking(59)] });
        f.Frame(6);
        Check(f.Native.XunLasers.Count == 9, "Xun hot Chocobo Buddy Gain allowed");
    }

    private static void XunPartyAndMeng()
    {
        using var f = XunFixture(false, false); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(50, 0x9999, f.Center)); f.Frame(.1);
        f.Actors.RemoveAll(a => a.Id == 50); f.Frame(.2);
        f.Actors.Add(Cll1Fixture.Actor(51, 0x3196, f.Center) with { Kind = 1, SubKind = 4, Dead = true, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(52, 0x3196, f.Center)); f.Frame(.3);
        Check(f.Native.XunMengZi?.Actor.Id == 51, "Xun lazy empty OID list Created order and no type dead targetable filter");
        foreach (var slot in new[] { 8, 23, 24, 63 })
        {
            var id = (ulong)(100 + slot);
            f.Actors.Add(Cll1Fixture.Actor(id, 0, f.Center) with { Kind = 1, SubKind = 4 });
            f.Party.Add(new(slot, "", id));
        }
        f.Frame(.4); f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        f.Change(20, a => a with { Cast = f.Spell(23558, 2) }); f.Frame(2);
        var mask = f.Native.DamageForHost(f.NativeViewer).Single().Mask;
        foreach (var slot in new[] { 8, 23, 24, 63 })
            Check((mask & 1UL << slot) != 0, "Xun explicit alliance damage slot " + slot);
    }

    private static void XunUnload()
    {
        using var f = XunFixture(false); f.Frame(0);
        var old = f.Native.XunMengZi;
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 600 }); f.Frame(1);
        Check(f.Native.Primary == null && f.Native.XunMengZi == null, "Xun precombat distance unload releases old original cache");
        f.Actors.RemoveAll(a => a.Id == 2);
        f.Actors.Add(Cll1Fixture.Actor(3, 0x3196, f.Center)); f.Frame(2);
        f.Change(100, a => a with { Position = f.Center }); f.Frame(3);
        Check(f.Native.Primary != null && f.Native.XunMengZi?.Actor.Id == 3 && !ReferenceEquals(old, f.Native.XunMengZi),
            "Xun distance return fresh Load queries current OID list");
        f.Region.Clear();
        Check(f.Native.XunMengZi == null && f.Native.XunLasers.Count == 0 && f.Native.XunLaserActivation == default, "Xun explicit Clear releases every new state");
    }
}
