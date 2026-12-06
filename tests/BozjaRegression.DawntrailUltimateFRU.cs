using System.Numerics;
using BossMod;
using BossMod.Dawntrail.Ultimate.FRU;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDawntrailUltimateFRU(Action<string, Action> run)
    {
        run("DawntrailUltimateFRU Lumina CFC BNpcName Action ExtraCastTime and circle/hole arena parity", FruClientAndGridTest);
        run("DawntrailUltimateFRU P1 Fatebreaker and P2 Usurper/Intermission differential parity", FruP1P2Test);
        run("DawntrailUltimateFRU P3 Oracle P4 Both and P5 Pandora differential parity", FruP3P4P5Test);
        run("DawntrailUltimateFRU cold activation wipe reset and P2Intermission KeepOnPhaseChange", FruColdAndResetTest);
    }

    private static CastrumFixture FruFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: DawntrailUltimateCatalog.FRU)
        {
            ContentFinderOverride = 1006,
        };
        f.Actors.RemoveAll(a => a.Id == 20);
        f.Change(1, a => a with { Position = DawntrailUltimateCatalog.FRUCenter, HitboxRadius = 5.004f });
        f.Actors.Add(Cll1Fixture.Actor(10, (uint)OID.BossP2, DawntrailUltimateCatalog.FRUCenter) with { Targetable = false, HitboxRadius = 6.125f });
        f.Actors.Add(Cll1Fixture.Actor(11, (uint)OID.IceVeil, DawntrailUltimateCatalog.FRUCenter) with { Targetable = false, HitboxRadius = 5.0f });
        f.Actors.Add(Cll1Fixture.Actor(12, (uint)OID.BossP3, DawntrailUltimateCatalog.FRUCenter) with { Targetable = false, HitboxRadius = 7.04f });
        f.Actors.Add(Cll1Fixture.Actor(13, (uint)OID.UsurperOfFrostP4, new(100f, 0f, 92f)) with { Targetable = false, HitboxRadius = 6.125f });
        f.Actors.Add(Cll1Fixture.Actor(14, (uint)OID.OracleOfDarknessP4, new(100f, 0f, 108f)) with { Targetable = false, HitboxRadius = 7.04f });
        f.Actors.Add(Cll1Fixture.Actor(15, (uint)OID.BossP5, DawntrailUltimateCatalog.FRUCenter) with { Targetable = false, HitboxRadius = 7.0f });
        uint[] jobs = [19u, 21u, 24u, 28u, 20u, 22u, 23u, 25u];
        for (var i = 0; i < 8; ++i)
        {
            var id = (ulong)(100 + i);
            var angle = i * (2f * MathF.PI / 8f);
            var pos = DawntrailUltimateCatalog.FRUCenter + new Vector3(12f * MathF.Sin(angle), 0f, 12f * MathF.Cos(angle));
            f.Change(id, a => a with { Position = pos, HitboxRadius = 0.5f, ClassJob = jobs[i] });
        }
        return f;
    }

    private static ReplayCast FruSpell(uint action, double at, float total, Vector3? origin = null, float rot = 0f, ulong target = 0, bool isSpell = true)
        => new(action, target, origin ?? DawntrailUltimateCatalog.FRUCenter, rot,
            START.AddSeconds(at), START.AddSeconds(at + total), false, false)
        {
            IsSpell = isSpell,
            TotalTime = total,
        };

    private static void FruIcon(CastrumFixture f, double at, ulong actorId, IconID icon, ulong targetId = 0)
        => f.Frame(at, packet: new MechanicEventIcon((uint)icon, actorId, targetId == 0 ? actorId : targetId),
            native: () => f.Region.Icon(actorId, (uint)icon, targetId == 0 ? actorId : targetId));

    private static void FruTether(CastrumFixture f, double at, ulong src, TetherID tether, ulong tgt, bool lost = false)
    {
        f.Change(src, a => a with { Tethers = lost ? [] : [new ReplayTether((ushort)tether, tgt)] });
        f.Frame(at);
    }

    private static void FruEffectSync(CastrumFixture f, double at, uint aid, ulong source, ulong target, Vector3 pos, params ulong[] targets)
    {
        if (targets.Length > 0)
            f.EffectAt(at, aid, source, target, pos, targets);
        else
        {
            f.Frame(at, compare: false,
                packet: new MechanicEventActionEffect(source, 1, aid, target, (uint)at, pos, 0, 0, 0, []),
                native: () => f.Region.Effect(source, aid, target, pos, (uint)at, rotationInt: 0));
            f.Frame(at + 0.01);
        }
    }

    private static void FruClientAndGridTest()
    {
        Initialize();

        var cfc = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1006);
        Check(cfc.HasValue && cfc.Value.TerritoryType.RowId == 1238u && cfc.Value.Name.ToString() == "光暗未来绝境战",
            $"Lumina CFC 1006 -> T{cfc?.TerritoryType.RowId} Name='{cfc?.Name}'");
        var bnpc = Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(9707);
        Check(bnpc.HasValue && bnpc.Value.Singular.ToString() == "绝命战士",
            $"Lumina BNpcName 9707 -> '{bnpc?.Singular}'");

        var extraMismatches = new List<string>();
        foreach (var aid in Enum.GetValues<AID>().Select(a => (uint)a)
            .Concat(DawntrailUltimateCatalog.FRU.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"FRU Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (MathF.Abs(DawntrailUltimateCatalog.FruExtraCastTime(aid) * 10f - extra) >= 0.01f)
                extraMismatches.Add($"{aid}:cn={extra} catalog={DawntrailUltimateCatalog.FruExtraCastTime(aid)}");
        }
        Check(extraMismatches.Count == 0, $"FRU ExtraCastTime100ms mismatches: {string.Join(",", extraMismatches)}");

        void CompareGrid(CastrumFixture fx, string label)
        {
            for (var x = 75f; x <= 125f; x += 0.5f)
                for (var z = 75f; z <= 125f; z += 0.5f)
                {
                    var p = new Vector3(x, 0f, z);
                    Check(fx.Source!.Arena.InBounds(new(x, z)) == fx.Native.Arena.Contains(p, 0f),
                        $"FRU {label} grid mismatch at ({x},{z}) src={fx.Source!.Arena.InBounds(new(x, z))} nat={fx.Native.Arena.Contains(p, 0f)}");
                }
        }

        using var f = FruFixture();
        f.Frame(0.0);
        CompareGrid(f, "Circle20");

        // Advance to P2 Intermission & trigger MapEffect(0x18, 0x00020001u) center crystal hole
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Change(10, a => a with { Targetable = true });
        f.Frame(5.0);
        // Fast-forward P2 until Intermission Crystals appear
        f.Actors.Add(Cll1Fixture.Actor(25, (uint)OID.CrystalOfLight, new(100f, 0f, 85f)) with { Targetable = true });
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.QuadrupleSlapFirst, 11.0, 5f) });
        f.Frame(11.1);
        f.Change(10, a => a with { Cast = null });
        f.Frame(16.1);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.QuadrupleSlapSecond, 17.8, 2.5f) });
        f.Frame(17.9);
        f.Change(10, a => a with { Cast = null });
        f.Frame(20.4);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.MirrorImage, 26.8, 3f) });
        f.Frame(26.9);
        f.Change(10, a => a with { Cast = null });
        f.Frame(29.9);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.DiamondDust, 32.0, 5f) });
        f.Frame(32.1);
        f.Change(10, a => a with { Cast = null, Targetable = false });
        f.Frame(37.2);
        // Quick skip DD -> HallowedRay -> MirrorMirror -> LightRampant -> AbsoluteZero via Casts/Effects
        var helper = Cll1Fixture.Actor(90, (uint)OID.Helper, f.Center);
        f.Actors.Add(helper);
        f.Actors.Add(Cll1Fixture.Actor(91, (uint)OID.Helper, f.Center));
        f.Change(90, a => a with { Cast = FruSpell((uint)AID.AxeKick, 40.5, 6f) });
        f.Change(91, a => a with { Cast = FruSpell((uint)AID.IcicleImpact, 40.5, 8.9f) });
        f.Frame(46.6);
        f.Change(90, a => a with { Cast = null });
        FruEffectSync(f, 47.4, (uint)AID.HouseOfLight, 90, 0, f.Center);
        FruEffectSync(f, 49.0, (uint)AID.FrigidStone, 90, 0, f.Center);
        f.Change(91, a => a with { Cast = null });
        FruEffectSync(f, 49.4, (uint)AID.IcicleImpact, 91, 0, f.Center);
        FruEffectSync(f, 53.3, (uint)AID.HeavenlyStrike, 10, 0, f.Center);
        FruEffectSync(f, 56.1, (uint)AID.FrigidNeedleCross, 90, 0, f.Center);
        for (var i = 0; i < 4; ++i) FruEffectSync(f, 57.5 + i * 1.1, (uint)AID.SinboundHolyAOE, 90, 0, f.Center);
        FruEffectSync(f, 65.8, (uint)AID.ShiningArmor, 90, 0, f.Center);
        FruEffectSync(f, 70.0, (uint)AID.TwinStillnessFirst, 90, 0, f.Center);
        FruEffectSync(f, 72.1, (uint)AID.TwinStillnessSecond, 90, 0, f.Center);
        f.Change(10, a => a with { Targetable = true });
        f.Frame(76.0);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.HallowedRay, 78.1, 5f) });
        f.Frame(78.2);
        f.Change(10, a => a with { Cast = null });
        f.Frame(83.2);
        FruEffectSync(f, 83.8, (uint)AID.HallowedRayAOE, 10, 0, f.Center);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.MirrorMirror, 89.9, 3f) });
        f.Frame(90.0);
        f.Change(10, a => a with { Cast = null });
        f.Frame(93.0);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.ScytheKick, 101.2, 6f) });
        f.Frame(101.3);
        f.Change(10, a => a with { Cast = null });
        f.Frame(107.3);
        for (var i = 0; i < 9; ++i) FruEffectSync(f, 108.0 + i * 0.2, (uint)AID.HouseOfLight, 90, 0, f.Center);
        FruEffectSync(f, 117.3, (uint)AID.ReflectedScytheKickRed, 90, 0, f.Center);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.BanishSpread, 120.0, 5f) });
        f.Frame(120.1);
        f.Change(10, a => a with { Cast = null });
        f.Frame(125.1);
        FruEffectSync(f, 125.2, (uint)AID.BanishSpreadAOE, 90, 0, f.Center);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.LightRampant, 129.6, 5f) });
        f.Frame(129.7);
        f.Change(10, a => a with { Cast = null });
        f.Frame(134.7);
        f.Change(10, a => a with { Targetable = false });
        f.Frame(137.9);
        FruEffectSync(f, 142.7, (uint)AID.LuminousHammer, 90, 100, f.Center);
        FruEffectSync(f, 146.0, (uint)AID.BrightHunger, 90, 0, f.Center);
        f.Change(90, a => a with { Cast = FruSpell((uint)AID.HolyLightBurst, 149.2, 5f) });
        f.Frame(149.3);
        FruEffectSync(f, 151.7, (uint)AID.PowerfulLight, 90, 0, f.Center);
        for (var i = 0; i < 4; ++i) FruEffectSync(f, 154.1 + i * 0.2, (uint)AID.HolyLightBurst, 90, 0, f.Center);
        f.Change(90, a => a with { Cast = null });
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.BanishSpread, 158.8, 5f) });
        f.Frame(160.7, compare: false); // BrightHunger 2 condition checks active HolyLightBurst finished
        FruEffectSync(f, 161.0, (uint)AID.BrightHunger, 90, 0, f.Center);
        f.Change(10, a => a with { Cast = null });
        f.Frame(163.8);
        FruEffectSync(f, 163.9, (uint)AID.BanishSpreadAOE, 90, 0, f.Center);
        f.Change(10, a => a with { Targetable = true });
        f.Frame(167.0);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.HouseOfLightBoss, 167.1, 5f) });
        f.Frame(167.2);
        f.Change(10, a => a with { Cast = null });
        f.Frame(172.2);
        FruEffectSync(f, 173.1, (uint)AID.HouseOfLightBossAOE, 10, 0, f.Center);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.AbsoluteZero, 181.5, 10f) });
        f.Frame(181.6);
        f.Change(10, a => a with { Cast = null });
        f.Frame(191.6);
        FruEffectSync(f, 192.5, (uint)AID.AbsoluteZeroAOE, 90, 0, f.Center);
        FruEffectSync(f, 194.8, (uint)AID.SwellingFrost, 10, 0, f.Center);
        f.Frame(214.0);
        f.Frame(214.2, packet: new MechanicEventMapEffect(0x18, 0x00020001u), native: () => f.Region.MapEffect(0x18, 0x00020001u));
        CompareGrid(f, "IntermissionHole");
        f.Frame(215.0, packet: new MechanicEventMapEffect(0x18, 0x00080004u), native: () => f.Region.MapEffect(0x18, 0x00080004u));
        CompareGrid(f, "RestoredCircle20");
    }

    private static void FruP1P2Test()
    {
        Initialize();
        using var f = FruFixture();
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(0.1);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 0, "FRU starts in Phase 0 P1 Fatebreaker");

        // P1CyclonicBreak + PowderMarkTrail
        f.Actors.Add(Cll1Fixture.Actor(90, (uint)OID.Helper, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(91, (uint)OID.Helper, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(92, (uint)OID.Helper, f.Center));
        f.Change(1, a => a with { Cast = FruSpell((uint)AID.CyclonicBreakBossStack, 7.2, 6.5f) });
        f.Frame(8.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(13.8);
        FruEffectSync(f, 14.3, (uint)AID.CyclonicBreakAOEFirst, 1, 0, f.Center);
        FruEffectSync(f, 16.4, (uint)AID.CyclonicBreakAOERest, 1, 0, f.Center);
        FruEffectSync(f, 16.5, (uint)AID.CyclonicBreakSinsmoke, 90, 0, f.Center);
        FruEffectSync(f, 18.6, (uint)AID.CyclonicBreakAOERest, 1, 0, f.Center);
        f.Change(1, a => a with { Cast = FruSpell((uint)AID.PowderMarkTrail, 19.4, 5.0f) });
        f.Frame(20.5);
        FruEffectSync(f, 20.8, (uint)AID.CyclonicBreakAOERest, 1, 0, f.Center);
        f.Change(1, a => a with { Cast = null });
        f.Frame(24.5);

        // P1UtopianSky (Spread + ModelState 4 BlastingZone + PowderMarkTrail status)
        f.Change(1, a => a with { Cast = FruSpell((uint)AID.UtopianSkySpread, 31.2, 4.0f) });
        f.Frame(31.5);
        f.Change(1, a => a with { Cast = null });
        f.Frame(35.3);
        f.Change(1, a => a with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(20, (uint)OID.FatebreakersImage, new(100f, 0f, 80f)) with { Rotation = 0f, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(21, (uint)OID.FatebreakersImage, new(80f, 0f, 100f)) with { Rotation = MathF.PI * 0.5f, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(22, (uint)OID.FatebreakersImage, new(100f, 0f, 120f)) with { Rotation = MathF.PI, Targetable = false });
        f.Change(20, a => a with { ModelState = 4 });
        f.Change(21, a => a with { ModelState = 4 });
        f.Change(22, a => a with { ModelState = 4 });
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)FRUEnumsStatusProxy.PowderMarkTrail, 1, 0, START.AddSeconds(42.0))] });
        f.Frame(40.4);
        Check(f.Native.FruBlastingZoneActive, "FRU P1UtopianSkyBlastingZone active from ModelState=4");
        FruEffectSync(f, 40.6, (uint)AID.BurnMark, 90, 0, f.Center);
        f.Change(100, a => a with { Statuses = [] });
        FruEffectSync(f, 49.5, (uint)AID.BlastingZoneAOE, 20, 0, f.Center);
        FruEffectSync(f, 50.3, (uint)AID.SinboundThunder, 90, 0, f.Center);

        // P1CyclonicBreakImage -> P1TurnOfTheHeavens + BoundOfFaith -> BurnishedGlory -> FallOfFaith -> Explosions
        FruEffectSync(f, 56.6, (uint)AID.CyclonicBreakAOEFirst, 20, 0, f.Center);
        FruEffectSync(f, 58.7, (uint)AID.CyclonicBreakAOERest, 20, 0, f.Center);
        FruEffectSync(f, 60.8, (uint)AID.CyclonicBreakAOERest, 20, 0, f.Center);
        FruEffectSync(f, 62.9, (uint)AID.CyclonicBreakAOERest, 20, 0, f.Center);

        f.Actors.Add(Cll1Fixture.Actor(23, (uint)OID.HaloOfLevin, new(112f, 0f, 100f)) with { Targetable = false });
        FruEffectSync(f, 65.1, (uint)AID.TurnOfHeavensBurntStrikeLightning, 20, 0, f.Center);
        FruEffectSync(f, 66.8, (uint)AID.TurnOfHeavensBurnout, 90, 0, f.Center);
        f.Change(91, a => a with { Oid = (uint)OID.HaloOfFlame, Position = new(88f, 0f, 100f), Cast = FruSpell((uint)AID.BrightfireSmall, 67.2, 8f, new(88f, 0f, 100f)) });
        f.Change(20, a => a with { Cast = FruSpell((uint)AID.TurnOfHeavensFire, 67.2, 7f) });
        FruTether(f, 67.3, 20, TetherID.Fire, 102);
        FruTether(f, 67.4, 21, TetherID.Fire, 103);
        f.Change(92, a => a with { Oid = (uint)OID.Helper, Position = f.Center, Cast = FruSpell((uint)AID.TurnOfHeavensBlastburn, 68.0, 10f) });
        f.Frame(68.2);
        f.Change(20, a => a with { Cast = null });
        FruEffectSync(f, 71.1, (uint)AID.TurnOfHeavensBurntStrikeFire, 20, 0, f.Center);
        f.Change(92, a => a with { Cast = null });
        f.Frame(73.1);
        f.Change(91, a => a with { Cast = null });
        FruEffectSync(f, 75.2, (uint)AID.BrightfireSmall, 91, 0, f.Center);
        FruEffectSync(f, 76.0, (uint)AID.FloatingFetters, 20, 0, f.Center);
        FruEffectSync(f, 79.2, (uint)AID.BoundOfFaithSinsmoke, 90, 0, f.Center);
        FruTether(f, 79.3, 20, TetherID.Fire, 102, lost: true);
        FruTether(f, 79.4, 21, TetherID.Fire, 103, lost: true);
        f.Change(1, a => a with { Targetable = true });
        f.Frame(80.6);

        // BurnishedGlory + FallOfFaith
        f.Change(1, a => a with { Cast = FruSpell((uint)AID.BurnishedGlory, 81.7, 5f) });
        f.Frame(82.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(86.8);
        f.Change(1, a => a with { Cast = FruSpell((uint)AID.FallOfFaithFire, 93.4, 9f) });
        f.Frame(93.6);
        FruTether(f, 94.0, 1, TetherID.Fire, 104);
        FruTether(f, 94.1, 20, TetherID.Lightning, 105);
        FruTether(f, 94.2, 21, TetherID.Fire, 106);
        FruTether(f, 94.3, 22, TetherID.Lightning, 107);
        f.Change(1, a => a with { Cast = null });
        f.Frame(102.5);
        for (var i = 0; i < 4; ++i) FruEffectSync(f, 106.5 + i * 2.5, (uint)AID.FallOfFaithSinblaze, 90, 0, f.Center);

        // BurnishedGlory + P1Explosions + kill BossP1 for P2 verification
        f.Change(1, a => a with { Cast = FruSpell((uint)AID.BurnishedGlory, 118.0, 5f) });
        f.Frame(118.2);
        f.Change(1, a => a with { Cast = null });
        f.Frame(123.1);
        f.Change(1, a => a with { Cast = FruSpell((uint)AID.PowderMarkTrail, 126.6, 5f) });
        f.Frame(126.8);
        f.Change(1, a => a with { Cast = null });
        f.Frame(131.7);
        f.Change(90, a => a with { Cast = FruSpell((uint)AID.Explosion11, 136.8, 10.5f, new(92f, 0f, 92f)) });
        f.Change(91, a => a with { Oid = (uint)OID.Helper, Cast = FruSpell((uint)AID.Explosion21, 136.8, 10.5f, new(92f, 0f, 100f)) });
        f.Change(92, a => a with { Oid = (uint)OID.Helper, Cast = FruSpell((uint)AID.Explosion31, 136.8, 10.5f, new(92f, 0f, 108f)) });
        f.Frame(137.0);
        FruEffectSync(f, 143.3, (uint)AID.ExplosionBurntStrikeFire, 1, 0, f.Center);
        FruEffectSync(f, 145.3, (uint)AID.ExplosionBlastburn, 90, 0, f.Center);
        f.Change(90, a => a with { Cast = null }); f.Change(91, a => a with { Cast = null }); f.Change(92, a => a with { Cast = null });
        f.Frame(147.4);
        FruEffectSync(f, 148.0, (uint)AID.BurnMark, 90, 0, f.Center);

        // Transition P1 -> P2
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Change(10, a => a with { Targetable = true, TargetId = 100 });
        f.Frame(153.0);
        Check(f.Native.StormbloodUltimatePhase == 1, "FRU transitioned to Phase 1 (P2)");

        // P2DiamondDust ShiningArmor PlayActionTimeline 0x1E43 + ThinIce + TwinStillness
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.QuadrupleSlapFirst, 160.0, 5f, target: 100) });
        f.Frame(160.2);
        f.Change(10, a => a with { Cast = null });
        f.Frame(165.1);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.QuadrupleSlapSecond, 166.8, 2.5f, target: 100) });
        f.Frame(167.0);
        f.Change(10, a => a with { Cast = null });
        f.Frame(169.4);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.MirrorImage, 175.9, 3f) });
        f.Frame(176.1);
        f.Change(10, a => a with { Cast = null });
        f.Frame(179.0);
        f.Change(10, a => a with { Cast = FruSpell((uint)AID.DiamondDust, 181.1, 5f) });
        f.Frame(181.3);
        f.Change(10, a => a with { Cast = null });
        f.Frame(186.2);
        f.Change(10, a => a with { Targetable = false });
        f.Frame(189.4);
        FruIcon(f, 189.6, 104, IconID.FrigidStone);
        f.Change(90, a => a with { Cast = FruSpell((uint)AID.AxeKick, 190.0, 6f) });
        f.Change(91, a => a with { Position = f.Center, Oid = (uint)OID.Helper, Cast = FruSpell((uint)AID.IcicleImpact, 190.0, 8f) });
        f.Frame(195.2);
        f.Change(90, a => a with { Cast = null });
        FruEffectSync(f, 195.9, (uint)AID.AxeKick, 90, 0, f.Center);
        FruEffectSync(f, 196.0, (uint)AID.HouseOfLight, 90, 0, f.Center);
        FruEffectSync(f, 197.6, (uint)AID.FrigidStone, 90, 0, f.Center);
        f.Change(91, a => a with { Cast = null });
        FruEffectSync(f, 198.0, (uint)AID.IcicleImpact, 91, 0, f.Center);
        FruEffectSync(f, 201.9, (uint)AID.HeavenlyStrike, 10, 0, f.Center);
        FruEffectSync(f, 204.7, (uint)AID.FrigidNeedleCross, 90, 0, f.Center);
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.ThinIce, 0x140, 0, START.AddSeconds(220.0))] });
        for (var i = 0; i < 4; ++i) FruEffectSync(f, 206.0 + i * 1.1, (uint)AID.SinboundHolyAOE, 90, 0, f.Center);
        f.Frame(211.0, packet: new MechanicEventPlayActionTimeline(10, 0x1E43), native: () => f.Region.PlayActionTimeline(10, 0x1E43));
        f.Frame(212.0);
        Check(f.Native.FruDirections(f.NativeViewer.Actor).Any(), "FRU P2ShiningArmor gaze direction emitted after 0x1E43");
    }

    private static void FruP3P4P5Test()
    {
        Initialize();
        using var f = FruFixture();
        f.Frame(0.02);
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Actors.Add(Cll1Fixture.Actor(90, (uint)OID.Helper, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(91, (uint)OID.Helper, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(92, (uint)OID.Helper, f.Center));
        f.Frame(0.05);
        f.Change(11, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Frame(0.1);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 2, "FRU cold/direct Phase 2 (P3/4)");
        f.Actors.RemoveAll(a => a.Id == 10);
        f.Frame(0.2);

        // P3Junction -> BossP3 targetable -> HellsJudgment -> UltimateRelativity
        FruEffectSync(f, 13.3, (uint)AID.Junction, 90, 0, f.Center);
        f.Change(12, a => a with { Targetable = true, TargetId = 100 });
        f.Frame(27.6);
        f.Change(12, a => a with { Cast = FruSpell((uint)AID.HellsJudgment, 27.7, 4f) });
        f.Frame(27.8);
        f.Change(12, a => a with { Cast = null });
        f.Frame(31.8);
        f.Change(12, a => a with { Cast = FruSpell((uint)AID.UltimateRelativity, 36.1, 10f) });
        f.Frame(36.2);
        f.Change(12, a => a with { Cast = null });
        f.Frame(46.2);
        f.Actors.Add(Cll1Fixture.Actor(30, (uint)OID.DelightsHourglass, new(100f, 0f, 90.5f)) with { Statuses = [new ReplayStatus((uint)SID.DelightsHourglassRotation, 0x10D, 0, START.AddSeconds(70))] });
        f.Actors.Add(Cll1Fixture.Actor(31, (uint)OID.DelightsHourglass, new(90.5f, 0f, 100f)));
        f.Actors.Add(Cll1Fixture.Actor(32, (uint)OID.DelightsHourglass, new(109.5f, 0f, 100f)));
        FruTether(f, 47.0, 30, TetherID.UltimateRelativityQuicken, 12);
        FruTether(f, 47.1, 31, TetherID.UltimateRelativityQuicken, 12);
        FruTether(f, 47.2, 32, TetherID.UltimateRelativityQuicken, 12);
        f.Change(100, a => a with
        {
            Statuses =
            [
                new ReplayStatus((uint)SID.SpellInWaitingDarkFire, 0, 0, START.AddSeconds(58)),
                new ReplayStatus((uint)SID.SpellInWaitingReturn, 0, 0, START.AddSeconds(75)),
            ]
        });
        f.Change(12, a => a with { Cast = FruSpell((uint)AID.UltimateRelativitySpeed, 50.3, 5.5f) });
        f.Frame(50.4);
        f.Change(12, a => a with { Cast = null });
        f.Frame(55.9);
        for (var i = 0; i < 6; ++i) FruEffectSync(f, 58.2 + i * 5.0, i % 2 == 0 ? (uint)AID.UltimateRelativityUnholyDarkness : (uint)AID.UltimateRelativitySinboundMeltdownAOEFirst, 30, 0, f.Center);
        f.Change(101, a => a with { Statuses = [new ReplayStatus((uint)SID.Return, 0, 0, START.AddSeconds(95)), new ReplayStatus((uint)SID.SpellInWaitingShadoweye, 0, 0, START.AddSeconds(95)), new ReplayStatus((uint)SID.Stun, 0, 0, START.AddSeconds(92))] });
        f.Frame(85.5);
        Check(f.Native.FruDirections(f.NativeViewer.Actor).Any(), "FRU P3UltimateRelativityShadoweye emits gaze directions");

        // ShellCrusher + BlackHalo + Transition to P4
        f.Change(12, a => a with { Cast = FruSpell((uint)AID.ShellCrusher, 89.4, 3f, target: 100) });
        f.Frame(89.5);
        f.Change(12, a => a with { Cast = null });
        f.Frame(92.6);
        FruEffectSync(f, 92.8, (uint)AID.ShellCrusherAOE, 90, 0, f.Center);
        f.Change(12, a => a with { Cast = FruSpell((uint)AID.ShockwavePulsar, 96.3, 5f) });
        f.Frame(96.4);
        f.Change(12, a => a with { Cast = null });
        f.Frame(101.4);
        f.Change(12, a => a with { Cast = FruSpell((uint)AID.BlackHalo, 104.6, 5f, target: 100) });
        f.Frame(104.7);
        f.Change(12, a => a with { Cast = null });
        f.Frame(109.8);
        FruEffectSync(f, 109.9, (uint)AID.BlackHalo, 12, 100, f.Center);

        // Jump straight to P4 Usurper/Oracle & P5 Pandora verification: kill BossP3 + lower P4 HP -> 1
        f.Actors.RemoveAll(a => a.Id == 12);
        f.Change(13, a => a with { Targetable = true, Hp = 1, MaxHp = 100 });
        f.Change(14, a => a with { Targetable = true, Hp = 1, MaxHp = 100 });
        f.Frame(120.0);
        Check(f.Native.StormbloodUltimatePhase == 3, "FRU transitioned to Phase 3 (P5 Pandora) when P3/P4 <= 1HP");

        // P5 FulgentBlade + AkhMorn + ParadiseRegained + PolarizingStrikes
        f.Change(15, a => a with { Targetable = true, TargetId = 100 });
        f.Frame(197.0);
        f.Change(15, a => a with { Cast = FruSpell((uint)AID.FulgentBlade, 202.3, 6f) });
        f.Frame(208.4);
        for (var i = 0; i < 6; ++i)
        {
            var angle = i * MathF.PI / 3f;
            var pos = f.Center + new Vector3(20f * MathF.Sin(angle), 0f, 20f * MathF.Cos(angle));
            f.Actors.Add(Cll1Fixture.Actor((ulong)(500 + i), (uint)OID.FulgentBladeLine, pos) with { Rotation = angle + MathF.PI });
        }
        f.Frame(212.5);
        f.Actors.Add(Cll1Fixture.Actor(600, (uint)OID.Helper, f.Actors.First(a => a.Id == 500).Position) with { Rotation = MathF.PI, Cast = FruSpell((uint)AID.PathOfLightFirst, 213.0, 7f, f.Actors.First(a => a.Id == 500).Position, MathF.PI) });
        f.Frame(213.2);
        Check(f.Native.FruFulgentActive, "FRU P5FulgentBlade exaflare active");
        f.Change(600, a => a with { Cast = null });
        for (var i = 0; i < 6; ++i) FruEffectSync(f, 219.5 + i * 2.0, (uint)AID.PathOfLightRest, 600, 0, f.Center);
        f.Change(15, a => a with { Cast = FruSpell((uint)AID.AkhMornPandora, 232.0, 8f) });
        f.Frame(232.2);
        f.Change(15, a => a with { Cast = null });
        FruEffectSync(f, 240.1, (uint)AID.AkhMornPandoraAOE1, 90, 0, f.Center);

        f.Change(15, a => a with { Cast = FruSpell((uint)AID.ParadiseRegained, 244.3, 4f) });
        f.Frame(248.4);
        f.Frame(249.3, packet: new MechanicEventMapEffect(51, 0x00020001u), native: () => f.Region.MapEffect(51, 0x00020001u));
        f.Change(15, a => a with { Cast = FruSpell((uint)AID.WingsDarkAndLightDL, 251.5, 6.9f, target: 100) });
        f.Frame(252.0);
        f.Change(15, a => a with { Cast = null });
        FruEffectSync(f, 258.7, (uint)AID.WingsDarkAndLightCleaveLight, 15, 0, f.Center);
        FruEffectSync(f, 262.4, (uint)AID.WingsDarkAndLightCleaveDark, 15, 0, f.Center);
        for (var i = 0; i < 3; ++i) FruEffectSync(f, 263.0 + i * 0.5, (uint)AID.WingsDarkAndLightExplosion, 90, 0, new Vector3(100f + 7f * MathF.Sin(-120f * MathF.PI / 180f), 0f, 100f + 7f * MathF.Cos(-120f * MathF.PI / 180f)));

        f.Change(15, a => a with { Cast = FruSpell((uint)AID.PolarizingStrikes, 270.0, 6.5f) });
        f.Frame(277.0);
    }

    private static void FruColdAndResetTest()
    {
        Initialize();
        using var f = FruFixture();
        f.Frame(0.2);
        // Verify P2Intermission KeepOnPhaseChange survives P2->P34 until P3Junction exits
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Change(10, a => a with { Targetable = true });
        f.Frame(1.0);
        f.Native.ActivateStormbloodUltimateRule("P2Intermission");
        f.Frame(1.1, compare: false, packet: new MechanicEventMapEffect(0x18, 0x00020001u), native: () => f.Region.MapEffect(0x18, 0x00020001u));
        Check(ReferenceEquals(f.Native.Arena, DawntrailUltimateCatalog.FRUIntermissionArena), "Intermission arena set on 0x18 0x00020001");
        f.Change(11, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Frame(2.0, compare: false);
        Check(f.Native.StormbloodUltimatePhase == 2 && ReferenceEquals(f.Native.Arena, DawntrailUltimateCatalog.FRUIntermissionArena),
            "P2Intermission survives P2->P34 phase transition");
        f.Native.DeactivateStormbloodUltimateRule("P2Intermission");
        Check(ReferenceEquals(f.Native.Arena, DawntrailUltimateCatalog.FRUArenaCircle20), "Deactivating P2Intermission restores R20 arena");

        // Full reset via Director 0x40000005u
        f.Frame(2.2, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u, 0));
        Check(!f.Native.Active && !f.Native.Completed && f.Native.StormbloodUltimatePhase == 0 && ReferenceEquals(f.Native.Arena, DawntrailUltimateCatalog.FRUArenaCircle20),
            "FRU reset clears phase, active state, and restores arena");
    }

    private static class FRUEnumsStatusProxy
    {
        internal const uint PowderMarkTrail = (uint)SID.PowderMarkTrail;
    }
}
