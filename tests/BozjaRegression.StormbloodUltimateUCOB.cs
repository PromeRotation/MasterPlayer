using System.Numerics;
using BossMod;
using BossMod.Stormblood.Ultimate.UCOB;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunStormbloodUltimateUCOB(Action<string, Action> run)
    {
        run("StormbloodUltimateUCOB Lumina CFC BNpcName Action ExtraCastTime and arena grid parity", UcobClientAndGridTest);
        run("StormbloodUltimateUCOB P1 Twintania and P2 Nael differential parity", UcobP1P2Test);
        run("StormbloodUltimateUCOB P3 Bahamut Trios P4 Adds and P5 Golden Bahamut differential parity", UcobP3ToP5Test);
        run("StormbloodUltimateUCOB cold activation wipe reset and Bahamut death completion", UcobColdAndResetTest);
    }

    private static CastrumFixture UcobFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: StormbloodUltimateCatalog.UCOB)
        {
            ContentFinderOverride = 280,
        };
        f.Change(1, a => a with { Position = new(0f, 0f, -10f), HitboxRadius = 3.96f });
        uint[] jobs = [19u, 21u, 24u, 28u, 20u, 22u, 23u, 25u];
        for (var i = 0; i < 8; ++i)
        {
            var id = (ulong)(100 + i);
            var angle = i * (2f * MathF.PI / 8f);
            var pos = StormbloodUltimateCatalog.UCOBCenter + new Vector3(12f * MathF.Sin(angle), 0f, 12f * MathF.Cos(angle));
            f.Change(id, a => a with { Position = pos, HitboxRadius = 0.5f, ClassJob = jobs[i] });
        }
        return f;
    }

    private static ReplayCast UcobSpell(uint action, double at, float total, Vector3? origin = null, float rot = 0f, ulong target = 0, bool isSpell = true)
        => new(action, target, origin ?? StormbloodUltimateCatalog.UCOBCenter, rot,
            START.AddSeconds(at), START.AddSeconds(at + total), false, false)
        {
            IsSpell = isSpell,
            TotalTime = total,
        };

    private static void UcobIcon(CastrumFixture f, double at, ulong actorId, IconID icon)
        => f.Frame(at, packet: new MechanicEventIcon((uint)icon, actorId, actorId),
            native: () => f.Region.Icon(actorId, (uint)icon, actorId));

    private static void UcobPate(CastrumFixture f, double at, ulong actorId, ushort pate)
        => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actorId, pate),
            native: () => f.Region.PlayActionTimeline(actorId, pate));

    private static void UcobTether(CastrumFixture f, double at, ulong src, TetherID tether, ulong tgt, bool lost = false)
    {
        f.Change(src, a => a with { Tethers = lost ? [] : [new ReplayTether((ushort)tether, tgt)] });
        f.Frame(at);
    }

    private static void UcobEAnim(CastrumFixture f, double at, ulong src, uint state)
        => f.Frame(at, packet: new MechanicEventEObjAnimation(src, (ushort)(state >> 16), (ushort)state),
            native: () => f.Region.EAnim(src, state));

    private static void UcobNpcYell(CastrumFixture f, double at, ulong src, ushort yell)
        => f.Frame(at, packet: new MechanicEventNpcYell(src, yell),
            native: () => f.Region.NpcYell(src, yell));

    private static void UcobEffectSync(CastrumFixture f, double at, uint aid, ulong source, ulong target, Vector3 pos, params ulong[] targets)
    {
        if (targets.Length > 0)
            f.EffectAt(at, aid, source, target, pos, targets);
        else
        {
            f.Frame(at, compare: false,
                packet: new MechanicEventActionEffect(source, 1, aid, target, (uint)at, pos, 0, 0, 0, []),
                native: () => f.Region.Effect(source, aid, target, pos, (uint)at));
            f.Frame(at + 0.05);
        }
    }

    private static void UcobClientAndGridTest()
    {
        Initialize();

        var cfc280 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(280);
        Check(cfc280.HasValue && cfc280.Value.TerritoryType.RowId == 733u,
            $"Lumina CFC 280 -> T{cfc280?.TerritoryType.RowId} (expected 733)");
        Check(Service.LuminaSheet<Lumina.Excel.Sheets.BNpcName>()!.Any(r => r.Singular.ToString() == StormbloodUltimateCatalog.UCOB.Name),
            $"Lumina BNpcName contains {StormbloodUltimateCatalog.UCOB.Name}");

        var extraMismatches = new List<string>();
        foreach (var aid in Enum.GetValues<AID>().Select(a => (uint)a)
            .Concat(StormbloodUltimateCatalog.UCOB.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"UCOB Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (MathF.Abs(StormbloodUltimateCatalog.ExtraCastTime(aid) * 10f - extra) >= 0.01f)
                extraMismatches.Add($"{aid}:{extra}");
        }
        Check(extraMismatches.Count == 0, $"UCOB ExtraCastTime mismatches: {string.Join(",", extraMismatches)}");

        using var f = UcobFixture();
        f.Frame(0);
        for (var x = -23f; x <= 23f; x += 1.37f)
            for (var z = -23f; z <= 23f; z += 1.41f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"UCOB R21 InBounds mismatch at ({x:F2},{z:F2})");
    }

    private static void UcobP1P2Test()
    {
        using var f = UcobFixture();
        f.Frame(0);

        // P1 Phase 0: Plummet + Twister (predict at finish-0.5s, clear on 0x1E8910) + Fireball + DeathSentence
        UcobEffectSync(f, 6.2, (uint)AID.Plummet, 1, 100, f.Center);
        UcobIcon(f, 10.0, 103, IconID.Fireball);
        f.Change(1, a => a with { Cast = UcobSpell((uint)AID.Twister, 10.3, 2.0f) });
        f.Frame(10.3);
        f.Frame(11.9); // >= predictStart (11.8) -> predicted twisters active
        f.Change(1, a => a with { Cast = null });
        f.Actors.Add(Cll1Fixture.Actor(201, (uint)OID.VoidzoneTwister, new(0f, 0f, 12f)) with { EventState = 0 });
        f.Frame(12.6); // voidzone spawned
        f.Change(201, a => a with { EventState = 7 });
        UcobEffectSync(f, 13.1, (uint)AID.Fireball, 1, 103, f.Center);
        f.Change(1, a => a with { TargetId = 100, Cast = UcobSpell((uint)AID.DeathSentence, 14.5, 4.0f, target: 100) });
        f.Frame(14.5);
        f.Change(1, a => a with { Cast = null });
        f.Frame(18.5);

        // Phase 0 -> 1 via PATE 0x94 (Hatch + P1Twister persist!)
        f.Actors.Add(Cll1Fixture.Actor(202, (uint)OID.Neurolink, new(0f, 0f, -8f)) with { EventState = 0 });
        UcobPate(f, 21.0, 1, 0x94);
        Check(f.Native.StormbloodUltimatePhase == 1 && f.Native.ActiveRules.Any(r => r.Component == "Hatch")
            && f.Native.ActiveRules.Any(r => r.Component == "P1Twister") && f.Native.ActiveRules.Any(r => r.Component == "P1LiquidHell"),
            "UCOB P0->P1 keeps Hatch & P1Twister and activates P1LiquidHell");

        // P1 Phase 1: LiquidHell + Generate/Hatch -> Phase 1 -> 2
        UcobEffectSync(f, 30.3, (uint)AID.LiquidHell, 1, 102, new(4f, 0f, 8f));
        UcobIcon(f, 31.5, 104, IconID.Generate);
        f.Actors.Add(Cll1Fixture.Actor(203, (uint)OID.Oviform, new(0f, 0f, -6f)) with { Targetable = false });
        f.Frame(32.0);
        f.Actors.Add(Cll1Fixture.Actor(204, (uint)OID.VoidzoneLiquidHell, new(4f, 0f, 8f)) with { EventState = 0 });
        f.Frame(33.0);
        UcobEffectSync(f, 34.0, (uint)AID.Hatch, 203, 104, new(0f, 0f, -8f), 104);
        UcobPate(f, 40.0, 1, 0x94);
        Check(f.Native.StormbloodUltimatePhase == 2 && f.Native.ActiveRules.Any(r => r.Component == "Hatch")
            && f.Native.ActiveRules.Any(r => r.Component == "P1LiquidHell"),
            "UCOB P1->P2 keeps Hatch, P1Twister & P1LiquidHell");

        // Phase 2 -> 3 Nael (Twintania untargetable, keeps Hatch/P1Twister/P1LiquidHell until Heavensfall exit!)
        f.Change(1, a => a with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(2, (uint)OID.NaelDeusDarnus, f.Center) with { Targetable = false, HitboxRadius = 2.55f });
        f.Actors.Add(Cll1Fixture.Actor(205, (uint)OID.EventHelper, new(0f, 0f, -10f)) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(206, (uint)OID.Helper, f.Center) with { Targetable = false });
        f.Frame(45.0);
        Check(f.Native.StormbloodUltimatePhase == 3, "UCOB enters P2 Nael (phase 3)");

        // P2Heavensfall KB + Pillar + Thermionic + MeteorStream + DalamudDive (Show gate!)
        f.Frame(53.4); // enters P2Heavensfall (Knockback 11 ignoreImmunes)
        Check(f.Native.StormbloodUltimateMovements(f.NativeViewer, f.Native.ActiveRules.Single(r => r.Component == "P2Heavensfall")).Count() == 1,
            "UCOB P2Heavensfall movement count");
        UcobEAnim(f, 54.0, 205, 0x00040008u);
        UcobEAnim(f, 55.0, 205, 0x40008000u);
        UcobEffectSync(f, 55.4, (uint)AID.Heavensfall, 206, 0, f.Center);

        f.Change(206, a => a with { Cast = UcobSpell((uint)AID.ThermionicBurst, 59.4, 3.0f, f.Center, 0f) });
        f.Frame(59.4); // activates P2ThermionicBurst + P2MeteorStream
        UcobEffectSync(f, 61.0, (uint)AID.MeteorStream, 206, 100, f.Center);
        f.Change(206, a => a with { Cast = null });
        UcobEffectSync(f, 62.4, (uint)AID.ThermionicBurst, 206, 0, f.Center);
        for (var k = 0; k < 4; ++k) UcobEffectSync(f, 62.8 + k * 0.1, (uint)AID.MeteorStream, 206, (ulong)(101 + k), f.Center);
        f.Change(206, a => a with { Cast = UcobSpell((uint)AID.ThermionicBurst, 63.6, 3.0f, f.Center, 0.4f) });
        f.Frame(63.6);
        f.Change(206, a => a with { Cast = null });
        for (var k = 0; k < 3; ++k) UcobEffectSync(f, 64.2 + k * 0.1, (uint)AID.MeteorStream, 206, (ulong)(105 + k), f.Center);
        for (var k = 0; k < 8; ++k) UcobEffectSync(f, 66.0 + k * 0.05, (uint)AID.ThermionicBurst, 206, 0, f.Center);
        f.Frame(67.0); // triggers Show() on P2HeavensfallDalamudDive!
        UcobEffectSync(f, 67.5, (uint)AID.DalamudDive, 2, 100, f.Center);
        f.Change(2, a => a with { Targetable = true });
        f.Frame(69.5);
        for (var k = 0; k < 5; ++k) UcobEffectSync(f, 70.0 + k * 0.3, (uint)AID.BahamutsClaw, 2, 100, f.Center);

        // BahamutsFavor + Quote + ChainLightning + Deathstorm + Salvation + Fireball
        f.Change(2, a => a with { Cast = UcobSpell((uint)AID.BahamutsFavor, 73.5, 3.0f) });
        f.Frame(73.5);
        f.Change(2, a => a with { Cast = null });
        f.Frame(76.5);
        UcobEffectSync(f, 84.0, (uint)AID.ChainLightning, 206, 101, f.Center, 101, 102);
        f.Change(101, a => a with { Statuses = [new ReplayStatus((uint)SID.Thunderstruck, 0, 0, START.AddSeconds(90))] });
        f.Change(102, a => a with { Statuses = [new ReplayStatus((uint)SID.Thunderstruck, 0, 0, START.AddSeconds(90))] });
        f.Frame(85.0);
        UcobNpcYell(f, 85.2, 2, 6497); // RavenDive > LunarDynamo
        UcobEffectSync(f, 89.5, (uint)AID.ChainLightningAOE, 206, 0, f.Center);
        UcobEffectSync(f, 90.0, (uint)AID.RavenDive, 2, 101, f.Center);
        f.Frame(91.5);
        UcobEffectSync(f, 93.0, (uint)AID.LunarDynamo, 2, 0, f.Center);
        f.Change(101, a => a with { Statuses = [new ReplayStatus((uint)SID.Firescorched, 0, 0, START.AddSeconds(110))] });
        f.Actors.Add(Cll1Fixture.Actor(209, (uint)OID.Firehorn, new(-15f, 0f, 0f)) with { Targetable = false });
        UcobTether(f, 93.2, 209, TetherID.Fireball, 103); // tethered fireball before Show()
        f.Frame(93.4);
        UcobEffectSync(f, 94.0, (uint)AID.Deathstorm, 206, 0, f.Center);
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.Doom, 0, 0, START.AddSeconds(100))] });
        f.Frame(95.0);
        UcobEffectSync(f, 96.0, (uint)AID.FireballP2, 206, 103, f.Center);
        f.Actors.Add(Cll1Fixture.Actor(207, (uint)OID.FangOfLight, new(15f, 0f, 0f)) with { Targetable = false });
        f.Change(207, a => a with { Cast = UcobSpell((uint)AID.WingsOfSalvation, 96.2, 3.0f, new(5f, 0f, 5f)) });
        f.Frame(96.2);
        f.Change(207, a => a with { Cast = null });
        f.Frame(99.2);
        f.Actors.Add(Cll1Fixture.Actor(208, (uint)OID.VoidzoneSalvation, new(5f, 0f, 5f)) with { EventState = 0 });
        UcobEffectSync(f, 99.3, (uint)AID.WingsOfSalvation, 207, 0, new(5f, 0f, 5f));

        // Cauterize + Hypernova + Ravensbeak
        var dOids = new[] { (uint)OID.Firehorn, (uint)OID.Iceclaw, (uint)OID.Thunderwing, (uint)OID.TailOfDarkness, (uint)OID.FangOfLight };
        for (var i = 0; i < 5; ++i)
        {
            var a = i * (2f * MathF.PI / 5f);
            f.Actors.Add(Cll1Fixture.Actor((ulong)(250 + i), dOids[i], new(20f * MathF.Sin(a), 0f, 20f * MathF.Cos(a))) with { HitboxRadius = 4f });
        }
        // Check foreground outlines on Doom + Salvation voidzone
        f.Frame(100.0);
        Check(f.Native.StormbloodUltimateForegroundOutlines(f.NativeViewer, f.Native.ActiveRules.Single(r => r.Component == "P2BahamutsFavorDeathstorm")).Any(),
            "UCOB Deathstorm cleanse outline active");
    }

    private static void UcobP3ToP5Test()
    {
        using var f = UcobFixture();
        f.Frame(0);

        // Fast-forward P0 -> P1 -> P2 -> P3 -> P4 (Phase34: Bahamut + Adds)
        UcobPate(f, 1.0, 1, 0x94);
        UcobPate(f, 2.0, 1, 0x94);
        f.Change(1, a => a with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(2, (uint)OID.NaelDeusDarnus, f.Center) with { Targetable = false, Hp = 1, HitboxRadius = 2.55f });
        f.Actors.Add(Cll1Fixture.Actor(3, (uint)OID.BahamutPrime, f.Center) with { Targetable = false, HitboxRadius = 4.2f });
        f.Actors.Add(Cll1Fixture.Actor(4, (uint)OID.Phoenix, f.Center) with { Targetable = false, HitboxRadius = 2.8f });
        f.Actors.Add(Cll1Fixture.Actor(206, (uint)OID.Helper, f.Center) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(202, (uint)OID.Neurolink, new(0f, 0f, -8f)) with { EventState = 0 });
        f.Frame(3.0);
        f.Frame(4.0); // Transitions P3->P4 since Nael HP=1, !Targetable, no P2BlockTransition!
        Check(f.Native.StormbloodUltimatePhase == 4 && f.Native.ActiveRules.Any(r => r.Component == "Hatch"),
            "UCOB enters P3/P4 preserving Hatch");

        // P3SeventhUmbralEra + P3CalamitousFlame + P3CalamitousBlaze + P3FlareBreath + P3Flatten
        UcobEffectSync(f, 9.3, (uint)AID.SeventhUmbralEra, 206, 0, f.Center);
        UcobEffectSync(f, 12.3, (uint)AID.CalamitousFlame, 206, 0, f.Center);
        UcobEffectSync(f, 13.3, (uint)AID.CalamitousFlame, 206, 0, f.Center);
        UcobEffectSync(f, 14.3, (uint)AID.CalamitousFlame, 206, 0, f.Center);
        UcobEffectSync(f, 17.2, (uint)AID.CalamitousBlaze, 206, 0, f.Center);
        f.Change(3, a => a with { Targetable = true });
        f.Frame(20.2);
        UcobEffectSync(f, 26.4, (uint)AID.FlareBreath, 3, 100, f.Center);
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.Flatten, 30.5, 4.0f, target: 100) });
        f.Frame(30.5);
        f.Change(3, a => a with { Cast = null });
        f.Frame(34.5);

        // QuickmarchTrio: dives + twister + MegaflareSpreadStack + EarthShaker + TempestWing
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.QuickmarchTrio, 37.7, 4.0f) });
        f.Frame(37.7);
        f.Change(3, a => a with { Cast = null, Targetable = false, Position = new(0f, 0f, -20f) });
        f.Frame(41.7);
        UcobPate(f, 45.0, 3, 0x1E43);
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.MegaflareDive, 46.1, 4.0f, new(0f, 0f, -20f), 0f) });
        f.Frame(46.1);
        f.Change(1, a => a with { Cast = UcobSpell((uint)AID.TwistingDive, 47.0, 3.0f, new(5f, 0f, -20f), 0f) });
        f.Change(2, a => a with { Cast = UcobSpell((uint)AID.LunarDive, 47.0, 3.0f, new(-5f, 0f, -20f), 0f) });
        f.Frame(47.0);
        f.Change(3, a => a with { Cast = null });
        f.Change(1, a => a with { Cast = null });
        f.Change(2, a => a with { Cast = null });
        UcobEffectSync(f, 50.1, (uint)AID.MegaflareDive, 3, 0, new(0f, 0f, -20f));
        f.Frame(51.4); // P3Twister immediate active
        UcobIcon(f, 52.0, 102, IconID.MegaflareStack);
        UcobIcon(f, 52.2, 103, IconID.Earthshaker);
        f.Change(206, a => a with { Cast = UcobSpell((uint)AID.MegaflarePuddle, 53.2, 3.0f, new(8f, 0f, 8f)) });
        f.Frame(53.2);
        UcobEffectSync(f, 54.2, (uint)AID.MegaflareSpread, 206, 100, f.Center);
        f.Change(3, a => a with { Targetable = true, Position = f.Center });
        f.Frame(55.4);
        f.Change(206, a => a with { Cast = null });
        UcobEffectSync(f, 56.2, (uint)AID.MegaflarePuddle, 206, 0, new(8f, 0f, 8f));
        UcobTether(f, 56.5, 104, TetherID.TempestWing, 3);
        UcobTether(f, 56.55, 105, TetherID.TempestWing, 3);
        f.Frame(57.0);
        Check(f.Native.StormbloodUltimateForegroundLines(f.Native.ActiveRules.Single(r => r.Component == "P3TempestWing")).Count() == 2,
            "UCOB P3TempestWing draws 2 tether lines");
        UcobEffectSync(f, 57.5, (uint)AID.MegaflareStack, 206, 102, f.Center);
        UcobEffectSync(f, 58.0, (uint)AID.EarthShaker, 3, 0, f.Center);
        UcobEffectSync(f, 59.8, (uint)AID.EarthShakerAOE, 206, 0, f.Center);
        UcobTether(f, 61.5, 104, TetherID.TempestWing, 3, lost: true);
        UcobTether(f, 61.55, 105, TetherID.TempestWing, 3, lost: true);
        UcobEffectSync(f, 61.8, (uint)AID.TempestWing, 3, 0, f.Center);

        // Phase 3.2: FlareBreath -> Flatten -> BlackfireTrio
        UcobEffectSync(f, 65.9, (uint)AID.FlareBreath, 3, 100, f.Center);
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.Flatten, 70.0, 4.0f, target: 100) });
        f.Frame(70.0);
        f.Change(3, a => a with { Cast = null });
        f.Frame(74.0);

        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.BlackfireTrio, 78.2, 4.0f) });
        f.Frame(78.2);
        f.Change(3, a => a with { Cast = null, Targetable = false, Position = new(0f, 0f, -20f) });
        f.Frame(82.2);
        f.Frame(84.3);
        UcobPate(f, 85.5, 2, 0x1E43);
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.MegaflareDive, 86.7, 4.0f, new(0f, 0f, -20f), 0f) });
        f.Frame(86.7);
        UcobEffectSync(f, 89.6, (uint)AID.ThermionicBeam, 2, 100, f.Center);
        f.Change(3, a => a with { Cast = null });
        UcobEffectSync(f, 90.7, (uint)AID.MegaflareDive, 3, 0, new(0f, 0f, -20f));
        for (var k = 0; k < 4; ++k)
        {
            var angle = k * (MathF.PI * 0.5f);
            var pos = new Vector3(12f * MathF.Sin(angle), 0f, 12f * MathF.Cos(angle));
            f.Actors.Add(Cll1Fixture.Actor((ulong)(220 + k), (uint)OID.Helper, pos) with { Cast = UcobSpell((uint)AID.MegaflareTower, 92.7, 8.0f, pos) });
        }
        f.Frame(92.7);
        UcobIcon(f, 93.6, 102, IconID.MegaflareStack);
        UcobIcon(f, 93.65, 103, IconID.MegaflareStack);
        UcobEffectSync(f, 98.7, (uint)AID.MegaflareStack, 206, 102, f.Center);
        UcobEffectSync(f, 99.5, (uint)AID.Hypernova, 2, 101, new(-6f, 0f, -6f));
        for (var k = 0; k < 4; ++k) f.Change((ulong)(220 + k), a => a with { Cast = null });
        UcobEffectSync(f, 100.7, (uint)AID.MegaflareTower, 220, 0, new(0f, 0f, 12f));
        f.Change(3, a => a with { Targetable = true, Position = f.Center });
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.Gigaflare, 101.1, 6.0f) });
        f.Frame(101.1);
        f.Change(3, a => a with { Cast = null });
        f.Frame(107.1);
        UcobEffectSync(f, 116.3, (uint)AID.FlareBreath, 3, 100, f.Center);
        UcobEffectSync(f, 118.4, (uint)AID.FlareBreath, 3, 100, f.Center);
        UcobEffectSync(f, 120.5, (uint)AID.FlareBreath, 3, 100, f.Center);

        // FellruinTrio: Quote + TempestWing + AethericProfusion
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.FellruinTrio, 124.7, 4.0f) });
        f.Frame(124.7);
        f.Change(3, a => a with { Cast = null, Targetable = false });
        f.Frame(130.8);
        UcobNpcYell(f, 133.1, 2, 6506); // LunarDynamo > RavenDive > ThermionicBeam
        UcobEffectSync(f, 138.2, (uint)AID.LunarDynamo, 2, 0, f.Center);
        UcobEffectSync(f, 141.3, (uint)AID.RavenDive, 2, 101, f.Center);
        UcobTether(f, 142.0, 104, TetherID.TempestWing, 3);
        UcobTether(f, 142.05, 105, TetherID.TempestWing, 3);
        UcobTether(f, 144.0, 104, TetherID.TempestWing, 3, lost: true);
        UcobTether(f, 144.05, 105, TetherID.TempestWing, 3, lost: true);
        UcobEffectSync(f, 144.2, (uint)AID.TempestWing, 3, 0, f.Center);
        UcobEffectSync(f, 145.1, (uint)AID.AethericProfusion, 1, 0, f.Center);
        f.Change(3, a => a with { Targetable = true, Cast = UcobSpell((uint)AID.Gigaflare, 147.4, 6.0f) });
        f.Frame(147.4);
        UcobEffectSync(f, 148.6, (uint)AID.ThermionicBeam, 2, 100, f.Center);
        f.Change(3, a => a with { Cast = null });
        f.Frame(153.4);
        UcobEffectSync(f, 158.8, (uint)AID.FlareBreath, 3, 100, f.Center);
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.Flatten, 164.0, 4.0f, target: 100) });
        f.Frame(164.0);
        f.Change(3, a => a with { Cast = null });
        f.Frame(168.0);
        UcobEffectSync(f, 173.2, (uint)AID.FlareBreath, 3, 100, f.Center);

        // HeavensfallTrio: 8 towers sorted CW from Nael + HeavensfallFireball
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.HeavensfallTrio, 177.4, 4.0f) });
        f.Frame(177.4);
        f.Change(3, a => a with { Cast = null, Targetable = false });
        f.Frame(183.5);
        UcobPate(f, 184.7, 2, 0x1E43);
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.MegaflareDive, 185.9, 4.0f, new(0f, 0f, -20f), 0f) });
        f.Frame(185.9);
        f.Change(3, a => a with { Cast = null });
        UcobEffectSync(f, 189.9, (uint)AID.MegaflareDive, 3, 0, new(0f, 0f, -20f));
        f.Frame(191.4);
        for (var k = 0; k < 8; ++k)
        {
            var angle = k * (MathF.PI * 0.25f);
            var pos = new Vector3(14f * MathF.Sin(angle), 0f, 14f * MathF.Cos(angle));
            f.Actors.Add(Cll1Fixture.Actor((ulong)(230 + k), (uint)OID.Helper, pos) with { Cast = UcobSpell((uint)AID.MegaflareTower, 191.9, 9.5f, pos) });
        }
        f.Frame(191.9);
        f.Change(206, a => a with { Cast = UcobSpell((uint)AID.MegaflarePuddle, 192.9, 3.0f, new(8f, 0f, 8f)) });
        f.Frame(192.9);
        f.Change(206, a => a with { Cast = null });
        UcobEffectSync(f, 195.9, (uint)AID.MegaflarePuddle, 206, 0, new(8f, 0f, 8f));
        UcobEffectSync(f, 197.5, (uint)AID.Heavensfall, 206, 0, f.Center);
        for (var k = 0; k < 8; ++k) f.Change((ulong)(230 + k), a => a with { Cast = null });
        UcobEffectSync(f, 201.4, (uint)AID.MegaflareTower, 230, 0, new(0f, 0f, 14f));
        f.Change(206, a => a with { Cast = UcobSpell((uint)AID.ThermionicBurst, 203.0, 3.0f) });
        f.Frame(203.0);
        UcobEffectSync(f, 204.6, (uint)AID.Hypernova, 2, 101, new(-6f, 0f, -6f));
        f.Change(206, a => a with { Cast = null });
        UcobEffectSync(f, 206.0, (uint)AID.ThermionicBurst, 206, 0, f.Center);
        UcobEffectSync(f, 206.2, (uint)AID.Hypernova, 2, 102, new(6f, 0f, -6f));
        UcobEffectSync(f, 207.8, (uint)AID.Hypernova, 2, 103, new(0f, 0f, -8f));
        f.Change(206, a => a with { Cast = UcobSpell((uint)AID.ThermionicBurst, 208.2, 3.0f) });
        f.Frame(208.2);
        UcobIcon(f, 208.7, 102, IconID.Fireball);
        f.Change(206, a => a with { Cast = null });
        UcobEffectSync(f, 211.2, (uint)AID.ThermionicBurst, 206, 0, f.Center);
        f.Change(3, a => a with { Targetable = true, Cast = UcobSpell((uint)AID.Gigaflare, 212.7, 6.0f) });
        f.Frame(212.7);
        UcobEffectSync(f, 213.9, (uint)AID.Fireball, 1, 102, f.Center);
        f.Change(3, a => a with { Cast = null });
        f.Frame(218.7);

        // TenstrikeTrio -> GrandOctet -> Phase 4 Adds dead -> Phase 5 Golden Bahamut!
        f.Change(1, a => a with { Position = new(20f, 0f, 0f) });
        f.Change(2, a => a with { Position = new(0f, 0f, 20f) });
        f.Change(3, a => a with { Position = new(0f, 0f, -20f) });
        f.Frame(219.5);
        UcobEffectSync(f, 227.9, (uint)AID.FlareBreath, 3, 100, f.Center);
        UcobEffectSync(f, 230.0, (uint)AID.FlareBreath, 3, 100, f.Center);
        UcobEffectSync(f, 232.1, (uint)AID.FlareBreath, 3, 100, f.Center);
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.TenstrikeTrio, 240.3, 4.0f) });
        f.Frame(240.3);
        f.Frame(242.0);
        f.Change(3, a => a with { Cast = null });
        f.Frame(244.3);
        f.Change(3, a => a with { Targetable = false });
        f.Frame(246.4);
        UcobIcon(f, 248.6, 100, IconID.Generate);
        UcobIcon(f, 248.62, 101, IconID.Generate);
        UcobIcon(f, 248.64, 102, IconID.Generate);
        f.Change(1, a => a with { Cast = UcobSpell((uint)AID.Generate, 248.7, 3.0f) });
        f.Frame(248.7);
        f.Change(1, a => a with { Cast = null });
        f.Frame(251.7);
        UcobIcon(f, 251.8, 103, IconID.Generate);
        for (var k = 0; k < 4; ++k) UcobEffectSync(f, 252.6 + k * 0.8, (uint)AID.MeteorStream, 206, (ulong)(100 + k), f.Center);
        f.Change(1, a => a with { Cast = UcobSpell((uint)AID.Generate, 255.9, 3.0f) });
        f.Frame(255.9);
        f.Change(1, a => a with { Cast = null });
        f.Frame(258.9);
        for (var k = 0; k < 4; ++k) UcobEffectSync(f, 259.6 + k * 0.8, (uint)AID.MeteorStream, 206, (ulong)(104 + k), f.Center);
        for (var k = 0; k < 4; ++k) UcobIcon(f, 263.5 + k * 0.02, (ulong)(100 + k), IconID.Earthshaker);
        f.Change(3, a => a with { Targetable = true, Cast = null });
        f.Frame(268.7);
        for (var k = 0; k < 4; ++k) UcobEffectSync(f, 268.8 + k * 0.06, (uint)AID.EarthShakerAOE, 206, 0, f.Center);
        for (var k = 0; k < 4; ++k) UcobEffectSync(f, 273.8 + k * 0.06, (uint)AID.EarthShakerAOE, 206, 0, f.Center);
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.Gigaflare, 275.9, 6.0f) });
        f.Frame(275.9);
        f.Frame(278.0);
        f.Change(3, a => a with { Cast = null });
        f.Frame(281.9);
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.Flatten, 289.1, 4.0f, target: 100) });
        f.Frame(289.1);
        f.Frame(291.0);
        f.Change(3, a => a with { Cast = null });
        f.Frame(293.1);
        UcobEffectSync(f, 296.3, (uint)AID.FlareBreath, 3, 100, f.Center);

        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.GrandOctet, 300.5, 4.0f) });
        f.Frame(300.5);
        f.Frame(302.0);
        f.Change(3, a => a with { Cast = null });
        f.Frame(304.5);
        f.Change(3, a => a with { Targetable = false });
        f.Frame(306.6);
        var dOids = new[] { (uint)OID.Firehorn, (uint)OID.Iceclaw, (uint)OID.Thunderwing, (uint)OID.TailOfDarkness, (uint)OID.FangOfLight };
        for (var i = 0; i < 5; ++i)
        {
            var angle = (i + 1) * (2f * MathF.PI / 8f);
            f.Actors.Add(Cll1Fixture.Actor((ulong)(260 + i), dOids[i], new(20f * MathF.Sin(angle), 0f, 20f * MathF.Cos(angle))) with { Targetable = false, HitboxRadius = 4f });
        }
        f.Frame(306.8);
        UcobPate(f, 307.8, 2, 0x1E43);
        UcobPate(f, 307.9, 1, 0x1E44);
        UcobPate(f, 308.0, 3, 0x1E43);
        Check(f.Native.GlobalHints().Contains("Move CCW"),
            $"UCOB GrandOctet global hint Move CCW (state={f.Source?.StateMachine.ActiveState?.ID:X}, globals=[{string.Join("|", f.Native.GlobalHints())}], casters={f.Native.UcobGrandOctetCastersCount}, rules=[{string.Join(",", f.Native.ActiveRules.Select(r => r.Component))}])");
        UcobIcon(f, 310.6, 100, IconID.LunarDive);
        for (var k = 0; k < 5; ++k) UcobIcon(f, 312.6 + k * 0.2, (ulong)(101 + k), IconID.Cauterize);
        UcobIcon(f, 328.6, 106, IconID.MegaflareDive);

        // Transition P4 -> P5 Golden Bahamut!
        f.Change(1, a => a with { Dead = true, Targetable = false });
        f.Change(2, a => a with { Dead = true, Targetable = false });
        f.Frame(330.0);
        Check(f.Native.StormbloodUltimatePhase == 5 && f.Native.ActiveRules.Any(r => r.Component == "P5Exaflare")
            && !f.Native.ActiveRules.Any(r => r.Component == "Hatch"),
            "UCOB P4->P5 deactivates Hatch and activates P5Exaflare");

        // P5 Teraflare + FlamesOfRebirth + MornAfah + AkhMorn + Exaflare + Enrage
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.DownForTheCount, 0xEC7, 0, START.AddSeconds(350))] });
        f.Frame(334.1);
        UcobEffectSync(f, 347.3, (uint)AID.Teraflare, 3, 0, f.Center);
        UcobEffectSync(f, 372.4, (uint)AID.FlamesOfRebirth, 4, 0, f.Center);
        f.Change(3, a => a with { Targetable = true, Position = f.Center });
        f.Frame(392.3);
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.MornAfah, 392.4, 6.0f, target: 100) });
        f.Frame(392.4);
        f.Change(3, a => a with { Cast = null });
        f.Frame(398.4);
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.AkhMorn, 400.6, 4.0f, target: 100) });
        f.Frame(400.6);
        f.Change(3, a => a with { Cast = null });
        UcobEffectSync(f, 404.6, (uint)AID.AkhMorn, 3, 100, f.Center);
        UcobEffectSync(f, 406.7, (uint)AID.AkhMornAOE, 3, 100, f.Center);
        UcobEffectSync(f, 407.8, (uint)AID.AkhMornAOE, 3, 100, f.Center);
        f.Change(3, a => a with { Cast = UcobSpell((uint)AID.Exaflare, 412.9, 4.0f) });
        f.Frame(412.9);
        f.Actors.Add(Cll1Fixture.Actor(210, (uint)OID.Helper, new(-16f, 0f, 0f)) with { Rotation = MathF.PI * 0.5f, Cast = UcobSpell((uint)AID.ExaflareFirst, 413.5, 4.0f, new(-16f, 0f, 0f), MathF.PI * 0.5f) });
        f.Actors.Add(Cll1Fixture.Actor(211, (uint)OID.Helper, new(0f, 0f, -16f)) with { Rotation = 0f, Cast = UcobSpell((uint)AID.ExaflareFirst, 413.5, 4.0f, new(0f, 0f, -16f), 0f) });
        f.Frame(413.5);
        f.Change(210, a => a with { Cast = null });
        f.Change(211, a => a with { Cast = null });
        UcobEffectSync(f, 417.5, (uint)AID.ExaflareFirst, 210, 0, new(-16f, 0f, 0f));
        UcobEffectSync(f, 417.56, (uint)AID.ExaflareFirst, 211, 0, new(0f, 0f, -16f));
        f.Frame(419.0);
    }

    private static void UcobColdAndResetTest()
    {
        using var f = UcobFixture(combat: false);
        f.Change(1, a => a with { InCombat = true, Cast = UcobSpell((uint)AID.Twister, 0.0, 2.0f) });
        f.Frame(1.8);
        Check(f.Native.Active && f.Native.Visible(f.NativeViewer).Any(), "UCOB cold activation mid-Twister shows predicted AOEs");

        f.Frame(2.0, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u, 0));
        Check(!f.Native.Active && !f.Native.Completed, "UCOB Director 0x40000005u resets encounter");

        f.Frame(2.2, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u, 0));
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Actors.Add(Cll1Fixture.Actor(60, (uint)OID.Twintania, f.Center) with { InCombat = true, Targetable = true, HitboxRadius = 3.96f });
        f.Frame(2.5);
        UcobPate(f, 3.0, 60, 0x94);
        UcobPate(f, 3.5, 60, 0x94);
        f.Actors.Add(Cll1Fixture.Actor(2, (uint)OID.NaelDeusDarnus, f.Center) with { Targetable = false, Hp = 1, HitboxRadius = 2.55f });
        f.Actors.Add(Cll1Fixture.Actor(3, (uint)OID.BahamutPrime, f.Center) with { Targetable = true, HitboxRadius = 4.2f });
        f.Frame(4.0);
        f.Change(60, a => a with { Targetable = false, Dead = true });
        f.Change(2, a => a with { Hp = 0, Dead = true });
        f.Frame(5.0);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 5 && !f.Native.Completed, "UCOB reaches P5 alive before Bahamut death");
        f.Change(3, a => a with { Dead = true });
        f.Frame(5.5);
        Check(!f.Native.Active && f.Native.Completed, "UCOB completed cleanly on P5 Bahamut death");
    }
}
