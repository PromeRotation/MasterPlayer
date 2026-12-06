using System.Numerics;
using BossMod;
using BossMod.Shadowbringers.Ultimate.TEA;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunShadowbringersUltimateTEA(Action<string, Action> run)
    {
        run("ShadowbringersUltimateTEA Lumina CFC BNpcName Action ExtraCastTime and arena grid parity", TeaClientAndGridTest);
        run("ShadowbringersUltimateTEA P1 Living Liquid and P2 Intermission BJ+CC differential parity", TeaP1P2Test);
        run("ShadowbringersUltimateTEA P3 Alex Prime and P4 Perfect Alex TemporalPrison differential parity", TeaP3P4Test);
        run("ShadowbringersUltimateTEA cold activation wipe reset and phase transitions", TeaColdAndResetTest);
    }

    private static CastrumFixture TeaFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: ShadowbringersUltimateCatalog.TEA)
        {
            ContentFinderOverride = 694,
        };
        f.Change(1, a => a with { Position = ShadowbringersUltimateCatalog.TEACenter, HitboxRadius = 3.5f });
        f.Actors.Add(Cll1Fixture.Actor(2, (uint)OID.LiquidHand, new(100f, 0f, 95f)) with { Targetable = true, TargetId = 101, HitboxRadius = 1.6f });
        f.Actors.Add(Cll1Fixture.Actor(10, (uint)OID.BruteJustice, new(90f, 0f, 90f)) with { Targetable = false, HitboxRadius = 5.4f });
        f.Actors.Add(Cll1Fixture.Actor(11, (uint)OID.CruiseChaser, new(110f, 0f, 90f)) with { Targetable = false, HitboxRadius = 4.998f });
        f.Actors.Add(Cll1Fixture.Actor(12, (uint)OID.AlexanderPrime, new(100f, 0f, 82f)) with { Targetable = false, HitboxRadius = 7.2f });
        f.Actors.Add(Cll1Fixture.Actor(13, (uint)OID.PerfectAlexander, new(100f, 0f, 85f)) with { Targetable = false, HitboxRadius = 10.8f });
        f.Actors.Add(Cll1Fixture.Actor(90, (uint)OID.ArenaFeatures, ShadowbringersUltimateCatalog.TEACenter) with { Targetable = false, HitboxRadius = 2.0f, LayoutId = 0x7C86C6u });
        uint[] jobs = [19u, 21u, 24u, 28u, 20u, 22u, 23u, 25u];
        for (var i = 0; i < 8; ++i)
        {
            var id = (ulong)(100 + i);
            var angle = i * (2f * MathF.PI / 8f);
            var pos = ShadowbringersUltimateCatalog.TEACenter + new Vector3(12f * MathF.Sin(angle), 0f, 12f * MathF.Cos(angle));
            f.Change(id, a => a with { Position = pos, HitboxRadius = 0.5f, ClassJob = jobs[i] });
        }
        return f;
    }

    private static ReplayCast TeaSpell(uint action, double at, float total, Vector3? origin = null, float rot = 0f, ulong target = 0, bool isSpell = true)
        => new(action, target, origin ?? ShadowbringersUltimateCatalog.TEACenter, rot,
            START.AddSeconds(at), START.AddSeconds(at + total), false, false)
        {
            IsSpell = isSpell,
            TotalTime = total,
        };

    private static void TeaIcon(CastrumFixture f, double at, ulong actorId, IconID icon)
        => f.Frame(at, packet: new MechanicEventIcon((uint)icon, actorId, actorId),
            native: () => f.Region.Icon(actorId, (uint)icon, actorId));

    private static void TeaTether(CastrumFixture f, double at, ulong src, TetherID tether, ulong tgt, bool lost = false)
    {
        f.Change(src, a => a with { Tethers = lost ? [] : [new ReplayTether((ushort)tether, tgt)] });
        f.Frame(at);
    }

    private static void TeaEffectSync(CastrumFixture f, double at, uint aid, ulong source, ulong target, Vector3 pos, params ulong[] targets)
    {
        if (targets.Length > 0)
            f.EffectAt(at, aid, source, target, pos, targets);
        else
        {
            f.Frame(at, compare: false,
                packet: new MechanicEventActionEffect(source, 1, aid, target, (uint)at, pos, 0, 0, 0, []),
                native: () => f.Region.Effect(source, aid, target, pos, (uint)at));
            f.Frame(at + 0.01);
        }
    }

    private static void TeaClientAndGridTest()
    {
        Initialize();

        var cfc694 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(694);
        Check(cfc694.HasValue && cfc694.Value.TerritoryType.RowId == 887u && cfc694.Value.Name.ToString() == "亚历山大绝境战",
            $"Lumina CFC 694 -> T{cfc694?.TerritoryType.RowId} Name='{cfc694?.Name}'");
        Check(Service.LuminaSheet<Lumina.Excel.Sheets.BNpcName>()!.Any(r => r.Singular.ToString() == ShadowbringersUltimateCatalog.TEA.Name),
            $"Lumina BNpcName contains {ShadowbringersUltimateCatalog.TEA.Name}");

        var extraMismatches = new List<string>();
        foreach (var aid in Enum.GetValues<AID>().Select(a => (uint)a)
            .Concat(ShadowbringersUltimateCatalog.TEA.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"TEA Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (extra != 0 || MathF.Abs(ShadowbringersUltimateCatalog.TeaExtraCastTime(aid) * 10f - extra) >= 0.01f)
                extraMismatches.Add($"{aid}:{extra}");
        }
        Check(extraMismatches.Count == 0, $"TEA ExtraCastTime mismatches: {string.Join(",", extraMismatches)}");

        using var f = TeaFixture();
        f.Frame(0.0);
        for (var x = 75f; x <= 125f; x += 0.5f)
            for (var z = 75f; z <= 125f; z += 0.5f)
            {
                var p = new Vector3(x, 0f, z);
                Check(f.Source!.Arena.InBounds(new(x, z)) == ShadowbringersUltimateCatalog.TEAArenaCircle20.Contains(p, 0f),
                    $"TEA 48-gon R20 grid mismatch at {x},{z}");
            }
    }

    private static void TeaP1P2Test()
    {
        using var f = TeaFixture();
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(0.1);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 0, "TEA starts in Phase 0 P1 Living Liquid");

        // P1FluidSwing (time 10.2)
        f.Frame(10.0);
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "P1FluidSwing"),
            "TEA P1FluidSwing emits cleave AOE before cast");
        TeaEffectSync(f, 10.2, (uint)AID.FluidSwing, 1, 100, new(100f, 0f, 112f), 100);

        // P1Cascade -> spawns LiquidRage voidzones & Embolus
        f.Change(1, a => a with { Cast = TeaSpell((uint)AID.Cascade, 14.3, 4.0f) });
        f.Frame(14.3);
        f.Change(1, a => a with { Cast = null });
        f.Actors.Add(Cll1Fixture.Actor(201, (uint)OID.LiquidRage, new(88f, 0f, 100f)) with { Targetable = false, HitboxRadius = 4f });
        f.Actors.Add(Cll1Fixture.Actor(202, (uint)OID.LiquidRage, new(112f, 0f, 100f)) with { Targetable = false, HitboxRadius = 4f });
        f.Actors.Add(Cll1Fixture.Actor(203, (uint)OID.LiquidRage, new(100f, 0f, 112f)) with { Targetable = false, HitboxRadius = 4f });
        f.Actors.Add(Cll1Fixture.Actor(30, (uint)OID.VoidzoneLiquidRage, new(88f, 0f, 100f)) with { EventState = 0 });
        f.Actors.Add(Cll1Fixture.Actor(31, (uint)OID.Embolus, new(94f, 0f, 100f)) with { Targetable = false, Dead = false });
        f.Frame(18.5);
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "P1Cascade")
            && f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "P1Embolus"),
            "TEA P1Cascade & P1Embolus voidzones active");

        // Hand ModelState + Tornado VisBait/VisCast + JagdDolls + HandOfPartingPrayer
        f.Change(2, a => a with { ModelState = 19 });
        f.Frame(29.6);
        f.Actors.Add(Cll1Fixture.Actor(40, (uint)OID.Helper, new(88f, 0f, 100f)) with { Rotation = 0f, Cast = TeaSpell((uint)AID.ProteanWaveTornadoVis, 32.7, 3.0f, new(88f, 0f, 100f), 0f) });
        f.Frame(32.7);
        f.Actors.Add(Cll1Fixture.Actor(50, (uint)OID.JagdDoll, new(90f, 0f, 90f)) with { Targetable = true });
        f.Actors.Add(Cll1Fixture.Actor(51, (uint)OID.JagdDoll, new(110f, 0f, 90f)) with { Targetable = true });
        f.Actors.Add(Cll1Fixture.Actor(52, (uint)OID.JagdDoll, new(110f, 0f, 110f)) with { Targetable = true });
        f.Actors.Add(Cll1Fixture.Actor(53, (uint)OID.JagdDoll, new(90f, 0f, 110f)) with { Targetable = true });
        f.Frame(33.7);
        Check(f.Native.TeaJagdDollsActive, "TEA P1JagdDolls active on 4 targetable dolls");
        TeaEffectSync(f, 34.7, (uint)AID.HandOfParting, 2, 0, f.Center);
        f.Change(40, a => a with { Cast = null });
        f.Frame(35.7);
        TeaEffectSync(f, 36.8, (uint)AID.FluidSwing, 1, 100, f.Center, 100);
        TeaEffectSync(f, 37.8, (uint)AID.ProteanWaveTornadoInvis, 40, 0, f.Center);
        TeaEffectSync(f, 38.8, (uint)AID.Exhaust, 50, 0, f.Center);
        TeaEffectSync(f, 41.9, (uint)AID.HandOfPain, 2, 0, f.Center);
        TeaEffectSync(f, 49.4, (uint)AID.Exhaust, 50, 0, f.Center);
        TeaEffectSync(f, 55.8, (uint)AID.FluidSwing, 1, 100, f.Center, 100);

        // P1ProteansBoss + P1HandOfPain(2) -> InvisFixed/InvisBaited + Sluice
        f.Change(1, a => a with { Cast = TeaSpell((uint)AID.ProteanWaveLiquidVisBoss, 66.0, 3.0f) });
        f.Frame(66.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(69.0);
        TeaEffectSync(f, 69.2, (uint)AID.HandOfPain, 2, 0, f.Center);
        f.Actors.Add(Cll1Fixture.Actor(41, (uint)OID.Helper, f.Center) with { Cast = TeaSpell((uint)AID.Sluice, 69.5, 3.0f, new(112f, 0f, 100f)) });
        f.Frame(69.6);
        f.Change(41, a => a with { Cast = null });
        TeaEffectSync(f, 71.1, (uint)AID.ProteanWaveLiquidInvisBoss, 1, 0, f.Center);
        TeaEffectSync(f, 74.1, (uint)AID.ProteanWaveLiquidInvisBoss, 1, 0, f.Center);

        // P1Splash(x6) + Drainage tether + Cascade + Throttle + P1ProteansBoth + PainSplashCleaves -> kill BossP1 for P2
        for (var sp = 0; sp < 6; ++sp) TeaEffectSync(f, 80.2 + sp * 1.1, (uint)AID.Splash, 1, 0, f.Center);
        f.Change(1, a => a with { Cast = TeaSpell((uint)AID.Cascade, 86.8, 4.0f) });
        f.Frame(86.8);
        TeaEffectSync(f, 88.1, (uint)AID.HandOfPain, 2, 0, f.Center);
        f.Change(1, a => a with { Cast = null });
        f.Frame(90.8);
        f.Change(102, a => a with { Statuses = [new((uint)SID.Throttle, 0, 1, START.AddSeconds(100.0))] });
        f.Frame(95.4);
        f.Change(1, a => a with { Cast = null, Dead = true, Targetable = false, Hp = 0 });
        f.Frame(96.0);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 1, "TEA transitions Phase 0 -> Phase 1 (P2: BJ+CC) on BossP1 death");

        // P2 Intermission: LimitCut + HawkBlaster + JKick
        TeaIcon(f, 97.0, 100, IconID.Icon1);
        TeaIcon(f, 97.1, 101, IconID.Icon2);
        TeaIcon(f, 97.2, 102, IconID.Icon3);
        TeaEffectSync(f, 101.2, (uint)AID.HawkBlasterIntermission, 40, 0, new(100f, 0f, 86f));
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "P2IntermissionHawkBlaster" && a.Danger),
            "TEA P2IntermissionHawkBlaster renders danger circles");
        f.Change(11, a => a with { Position = new(115f, 0f, 100f) });
        f.Frame(103.0);
        TeaEffectSync(f, 108.6, (uint)AID.AlphaSwordP2, 11, 0, f.Center);
        TeaEffectSync(f, 110.1, (uint)AID.SuperBlasstyChargeP2, 11, 0, f.Center);
        f.Change(11, a => a with { Position = new(85f, 0f, 100f) });
        f.Frame(111.5);
        TeaEffectSync(f, 113.2, (uint)AID.AlphaSwordP2, 11, 0, f.Center);
        TeaEffectSync(f, 114.7, (uint)AID.SuperBlasstyChargeP2, 11, 0, f.Center);
        TeaEffectSync(f, 117.8, (uint)AID.AlphaSwordP2, 11, 0, f.Center);
        TeaEffectSync(f, 119.3, (uint)AID.SuperBlasstyChargeP2, 11, 0, f.Center);
        TeaEffectSync(f, 122.4, (uint)AID.AlphaSwordP2, 11, 0, f.Center);
        TeaEffectSync(f, 123.9, (uint)AID.SuperBlasstyChargeP2, 11, 0, f.Center);
        TeaEffectSync(f, 127.0, (uint)AID.JKick, 10, 0, f.Center);
        f.Change(10, a => a with { Targetable = true, TargetId = 100, Hp = 1000000, MaxHp = 1000000 });
        f.Change(11, a => a with { Targetable = true, TargetId = 101, Hp = 1000000, MaxHp = 1000000 });
        f.Frame(130.0);

        // Whirlwind + Nisi + LinkUp + Chakrams + OpticalSight + SpinCrusher + Water/Lightning
        f.Change(11, a => a with { Cast = TeaSpell((uint)AID.Whirlwind, 135.2, 4.0f) });
        f.Frame(135.2);
        f.Change(10, a => a with { Cast = TeaSpell((uint)AID.JudgmentNisi, 138.2, 4.0f) });
        f.Frame(138.2);
        f.Change(11, a => a with { Cast = null });
        f.Frame(139.2);
        f.Change(10, a => a with { Cast = null });
        f.Change(100, a => a with { Statuses = [new((uint)SID.FinalDecreeNisiAlpha, 0, 10, START.AddSeconds(170.0))] });
        f.Change(101, a => a with { Statuses = [new((uint)SID.FinalDecreeNisiBeta, 0, 10, START.AddSeconds(170.0))] });
        f.Change(102, a => a with { Statuses = [new((uint)SID.FinalDecreeNisiGamma, 0, 10, START.AddSeconds(170.0))] });
        f.Change(103, a => a with { Statuses = [new((uint)SID.FinalDecreeNisiDelta, 0, 10, START.AddSeconds(170.0))] });
        f.Frame(142.2);
        f.Change(10, a => a with { Cast = TeaSpell((uint)AID.LinkUp, 145.4, 3.0f) });
        f.Frame(145.4);
        f.Change(10, a => a with { Cast = null });
        f.Change(104, a => a with { Statuses = [new((uint)SID.CompressedWater, 0, 10, START.AddSeconds(165.0))] });
        f.Change(105, a => a with { Statuses = [new((uint)SID.CompressedLightning, 0, 10, START.AddSeconds(165.0))] });
        f.Frame(148.4);

        f.Actors.Add(Cll1Fixture.Actor(60, (uint)OID.SteamChakram, new(100f, 0f, 80f)) with { Rotation = 0f });
        f.Change(11, a => a with { Cast = TeaSpell((uint)AID.OpticalSight, 154.4, 2.0f) });
        f.Frame(154.4);
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "P2EyeOfTheChakram"),
            "TEA P2EyeOfTheChakram activates from SteamChakram spawn");
        f.Change(11, a => a with { Cast = null });
        f.Frame(156.4);
        TeaEffectSync(f, 157.3, (uint)AID.EyeOfTheChakram, 60, 0, new(100f, 0f, 80f));
        f.Change(11, a => a with { Cast = TeaSpell((uint)AID.Photon, 160.6, 3.0f) });
        f.Frame(160.6);
        TeaEffectSync(f, 161.7, (uint)AID.HawkBlasterP2, 40, 0, f.Center);
        f.Change(11, a => a with { Cast = null });
        f.Frame(163.6);
        TeaEffectSync(f, 163.9, (uint)AID.PhotonAOE, 40, 100, f.Center);

        f.Change(11, a => a with { Cast = TeaSpell((uint)AID.SpinCrusher, 170.8, 3.0f) });
        f.Frame(170.8);
        f.Change(11, a => a with { Cast = null });
        f.Frame(173.8);
        TeaEffectSync(f, 178.4, (uint)AID.CrashingWave, 40, 104, f.Center);

        // PropellerWind (GelidGaol LoS) + DoubleRocketPunch + SuperJump + ApocalypticRay
        f.Change(10, a => a with { Cast = TeaSpell((uint)AID.MissileCommand, 182.7, 3.0f) });
        f.Frame(182.7);
        f.Change(10, a => a with { Cast = null });
        f.Change(40, a => a with { Cast = TeaSpell((uint)AID.EarthMissileBaited, 186.9, 3.0f) });
        f.Frame(186.9);
        TeaIcon(f, 188.8, 104, IconID.Enumeration);
        TeaIcon(f, 188.85, 105, IconID.EarthMissileIce);
        f.Change(41, a => a with { Cast = TeaSpell((uint)AID.HiddenMinefield, 189.0, 3.0f) });
        f.Frame(189.0);
        f.Change(40, a => a with { Cast = null });
        f.Frame(190.0);
        f.Change(41, a => a with { Cast = null });
        f.Frame(192.0);
        TeaEffectSync(f, 194.1, (uint)AID.Enumeration, 40, 104, f.Center);
        TeaEffectSync(f, 194.15, (uint)AID.EarthMissileIce, 40, 105, f.Center);
        f.Actors.Add(Cll1Fixture.Actor(61, (uint)OID.VoidzoneEarthMissileIceSmall, f.Actors.Single(x => x.Id == 105).Position));
        f.Frame(194.9);
        f.Change(61, a => a with { EventState = 7 });
        f.Frame(204.7);

        // Jump ahead through Verdict -> Gavel -> PropellerWind LoS
        f.Change(10, a => a with { Cast = TeaSpell((uint)AID.Verdict, 206.1, 4.0f) });
        f.Frame(206.1);
        TeaEffectSync(f, 208.3, (uint)AID.CrashingWave, 40, 104, f.Center);
        f.Change(10, a => a with { Cast = null });
        f.Frame(210.1);
        f.Change(11, a => a with { Cast = TeaSpell((uint)AID.LimitCutP2, 213.3, 2.0f) });
        f.Change(10, a => a with { Cast = TeaSpell((uint)AID.FlarethrowerP2, 213.3, 3.9f, target: 100) });
        f.Frame(213.3);
        f.Change(11, a => a with { Cast = null });
        f.Frame(215.3);
        f.Change(10, a => a with { Cast = null });
        f.Actors.Add(Cll1Fixture.Actor(62, (uint)OID.PlasmaShield, new(110f, 0f, 92f)) with { Targetable = true, HitboxRadius = 2.55f });
        f.Frame(217.2);
        TeaEffectSync(f, 217.5, (uint)AID.FlarethrowerP2AOE, 10, 0, f.Center);
        f.Change(11, a => a with { Cast = TeaSpell((uint)AID.Whirlwind, 225.5, 4.0f) });
        f.Frame(225.5);
        f.Change(11, a => a with { Cast = null });
        f.Frame(229.5);
        TeaEffectSync(f, 238.2, (uint)AID.CrashingWave, 40, 104, f.Center);

        f.Actors.Add(Cll1Fixture.Actor(63, (uint)OID.GelidGaol, new(100f, 0f, 95f)) with { HitboxRadius = 2.88f });
        f.Change(11, a => a with { Cast = TeaSpell((uint)AID.PropellerWind, 250.7, 6.0f, new(110f, 0f, 90f)) });
        f.Frame(250.7);
        f.Change(10, a => a with { Cast = TeaSpell((uint)AID.Gavel, 253.7, 5.0f) });
        f.Frame(253.7);
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "P2PropellerWind" && a.SafeColor),
            "TEA P2PropellerWind computes LoS safezone behind GelidGaol");
        f.Change(11, a => a with { Cast = null });
        f.Frame(256.7);
        f.Change(10, a => a with { Cast = null });
        f.Frame(258.7);
        f.Change(100, a => a with { Statuses = [] });
        f.Change(101, a => a with { Statuses = [] });
        f.Change(102, a => a with { Statuses = [] });
        f.Change(103, a => a with { Statuses = [] });
        f.Frame(260.7);

        // Both BJ & CC defeated -> Phase 2 (P3: Alex Prime)
        f.Change(10, a => a with { Targetable = false, Hp = 50000 });
        f.Change(11, a => a with { Targetable = false, Hp = 50000 });
        f.Frame(262.0);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 2, "TEA transitions Phase 1 -> Phase 2 (P3: Alex Prime)");
    }

    private static void TeaP3P4Test()
    {
        using var f = TeaFixture();
        f.Frame(0.0);
        f.Change(10, a => a with { Targetable = true, Hp = 1000000, MaxHp = 1000000 });
        f.Change(11, a => a with { Targetable = true, Hp = 1000000, MaxHp = 1000000 });
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Frame(0.2);
        f.Change(10, a => a with { Targetable = false, Hp = 1 });
        f.Change(11, a => a with { Targetable = false, Hp = 1 });
        f.Frame(0.4);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 2, "TEA cold P3 Alex Prime phase");

        // P3TemporalStasis
        f.Change(12, a => a with { Targetable = false, Cast = TeaSpell((uint)AID.TemporalStasis, 7.9, 8.0f) });
        f.Frame(7.9);
        f.Change(100, a => a with { Statuses = [new((uint)SID.AggravatedAssault, 0, 12, START.AddSeconds(20.0)), new((uint)SID.TemporalDisplacement, 0, 12, START.AddSeconds(20.0))] });
        f.Change(101, a => a with { Statuses = [new((uint)SID.HouseArrest, 0, 12, START.AddSeconds(20.0))] });
        f.Change(102, a => a with { Statuses = [new((uint)SID.HouseArrest, 0, 12, START.AddSeconds(20.0))] });
        f.Change(103, a => a with { Statuses = [new((uint)SID.RestrainingOrder, 0, 12, START.AddSeconds(20.0))] });
        f.Change(104, a => a with { Statuses = [new((uint)SID.RestrainingOrder, 0, 12, START.AddSeconds(20.0))] });
        f.Change(12, a => a with { Cast = null });
        f.Frame(17.1);
        TeaEffectSync(f, 20.0, (uint)AID.FlarethrowerP3, 10, 101, f.Center);
        TeaEffectSync(f, 23.5, (uint)AID.FlarethrowerP3, 10, 102, f.Center);
        f.Change(12, a => a with { Targetable = true, TargetId = 100, Hp = 1000000, MaxHp = 1000000 });
        f.Frame(27.2);

        // P3ChasteningHeat(false) -> DivineSpear(x3)
        f.Change(12, a => a with { Cast = TeaSpell((uint)AID.ChasteningHeat, 32.3, 5.0f, target: 100) });
        f.Frame(32.3);
        f.Change(12, a => a with { Cast = null });
        f.Frame(37.3);
        TeaEffectSync(f, 40.5, (uint)AID.DivineSpear, 12, 0, f.Center);
        TeaEffectSync(f, 42.6, (uint)AID.DivineSpear, 12, 0, f.Center);
        TeaEffectSync(f, 44.7, (uint)AID.DivineSpear, 12, 0, f.Center);

        // P3InceptionFormation -> Spheres + JudgmentCrystal + TrueHeart motion -> Sacrament
        f.Change(12, a => a with { Cast = TeaSpell((uint)AID.InceptionFormation, 50.0, 4.0f) });
        f.Frame(50.0);
        f.Change(12, a => a with { Cast = null });
        f.Frame(54.0);
        f.Change(12, a => a with { Targetable = false });
        f.Frame(57.1);
        for (var i = 0; i < 4; ++i)
        {
            var pid = (ulong)(70 + i);
            var px = i < 2 ? 90f : 110f;
            var pz = (i & 1) == 0 ? 90f : 110f;
            f.Actors.Add(Cll1Fixture.Actor(pid, (uint)OID.Plasmasphere, new(px, 0f, pz)));
            TeaTether(f, 61.3 + i * 0.05, pid, TetherID.Plasmasphere, (ulong)(100 + i));
        }
        f.Change(12, a => a with { Cast = TeaSpell((uint)AID.JudgmentCrystal, 65.5, 3.0f) });
        f.Frame(65.5);
        f.Change(12, a => a with { Cast = null });
        f.Frame(68.5);
        TeaEffectSync(f, 74.3, (uint)AID.JudgmentCrystalAOE, 40, 0, f.Center);
        f.Actors.Add(Cll1Fixture.Actor(75, (uint)OID.TrueHeart, new(100f, 0f, 82f)) with { Targetable = true, Statuses = [new((uint)SID.EnigmaCodexHeart, 0x171, 75, START.AddSeconds(120.0))] });
        f.Frame(75.0);
        TeaEffectSync(f, 85.6, (uint)AID.FlarethrowerP3, 10, 100, f.Center, 100);
        TeaEffectSync(f, 87.8, (uint)AID.FlarethrowerP3, 10, 101, f.Center, 101);
        TeaEffectSync(f, 90.0, (uint)AID.FlarethrowerP3, 10, 102, f.Center, 102);

        f.Change(12, a => a with { Cast = TeaSpell((uint)AID.Inception, 92.2, 5.0f) });
        f.Frame(92.2);
        f.Change(75, a => a with { Position = new(100f, 0f, 86f) });
        f.Frame(92.5);
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "P3Inception3Sacrament"),
            "TEA P3Inception3Sacrament predicts cross AOE from TrueHeart movement");
        f.Change(12, a => a with { Cast = null });
        f.Change(75, a => a with { Dead = true, Targetable = false });
        f.Frame(97.2);
        TeaEffectSync(f, 101.5, (uint)AID.SacramentInception, 12, 0, new(100f, 0f, 121.5f));
        f.Change(10, a => a with { Cast = TeaSpell((uint)AID.SuperJump, 106.6, 3.9f) });
        f.Frame(106.6);
        TeaEffectSync(f, 107.5, (uint)AID.AlphaSwordP3, 11, 0, f.Center);
        TeaEffectSync(f, 108.6, (uint)AID.AlphaSwordP3, 11, 0, f.Center);
        TeaEffectSync(f, 109.7, (uint)AID.AlphaSwordP3, 11, 0, f.Center);
        f.Change(10, a => a with { Cast = null });
        f.Frame(110.5);
        TeaEffectSync(f, 110.8, (uint)AID.SuperJumpAOE, 10, 0, f.Center);
        f.Change(12, a => a with { Targetable = true });
        f.Frame(112.9);

        // P3ChasteningHeat(true) + Wormhole + MegaHoly x2 + Alex Prime -> 1 HP => P4 Perfect Alex
        f.Change(12, a => a with { Cast = TeaSpell((uint)AID.ChasteningHeat, 118.0, 5.0f, target: 100) });
        f.Frame(118.0);
        f.Change(12, a => a with { Cast = null });
        f.Frame(123.0);
        for (var d = 0; d < 3; ++d) TeaEffectSync(f, 128.2 + d * 2.1, (uint)AID.DivineSpear, 12, 0, f.Center);
        f.Change(12, a => a with { Cast = TeaSpell((uint)AID.WormholeFormation, 133.4, 4.0f) });
        f.Frame(133.4);
        f.Change(12, a => a with { Cast = null, Targetable = false });
        f.Frame(140.5);
        f.Change(12, a => a with { Cast = TeaSpell((uint)AID.VoidOfRepentance, 148.9, 3.0f) });
        f.Frame(148.9);
        TeaIcon(f, 149.6, 100, IconID.Icon1);
        f.Actors.Add(Cll1Fixture.Actor(76, (uint)OID.Wormhole1, new(110f, 0f, 100f)));
        f.Actors.Add(Cll1Fixture.Actor(77, (uint)OID.SteamChakram, new(80f, 0f, 100f)) with { Rotation = MathF.PI * 0.5f });
        f.Change(12, a => a with { Cast = null });
        f.Frame(151.9);
        f.Change(10, a => a with { Cast = TeaSpell((uint)AID.SuperJump, 155.1, 3.9f) });
        f.Frame(155.1);
        TeaEffectSync(f, 157.8, (uint)AID.EyeOfTheChakram, 77, 0, f.Center);
        f.Change(10, a => a with { Cast = null });
        f.Frame(159.0);
        TeaEffectSync(f, 159.3, (uint)AID.SuperJumpAOE, 10, 0, f.Center);
        f.Change(12, a => a with { Cast = TeaSpell((uint)AID.SacramentWormhole, 160.1, 6.0f) });
        f.Frame(160.1);
        TeaEffectSync(f, 161.7, (uint)AID.ApocalypticRay, 10, 0, f.Center);
        TeaEffectSync(f, 163.8, (uint)AID.Repentance1, 40, 0, f.Center);
        f.Change(12, a => a with { Cast = null });
        f.Frame(166.1);
        for (var a = 0; a < 5; ++a) TeaEffectSync(f, 166.6 + a * 0.2, (uint)AID.ApocalypticRayAOE, 10, 0, f.Center);
        TeaEffectSync(f, 168.1, (uint)AID.Repentance2, 40, 0, f.Center);
        TeaEffectSync(f, 172.3, (uint)AID.Repentance3, 40, 0, f.Center);
        f.Change(12, a => a with { Cast = TeaSpell((uint)AID.IncineratingHeat, 173.3, 5.0f, target: 100) });
        f.Frame(173.3);
        for (var c = 0; c < 8; ++c) TeaEffectSync(f, 173.4 + c * 0.05, c % 2 == 0 ? (uint)AID.AlphaSwordP2 : (uint)AID.SuperBlasstyChargeP3, 11, 0, f.Center);
        TeaIcon(f, 177.9, 101, IconID.Enumeration);
        f.Change(12, a => a with { Cast = null });
        f.Frame(178.3);
        TeaEffectSync(f, 178.5, (uint)AID.IncineratingHeat, 12, 100, f.Center);
        f.Change(12, a => a with { Targetable = true });
        f.Frame(182.5);
        TeaEffectSync(f, 183.0, (uint)AID.Enumeration, 40, 101, f.Center);

        f.Change(12, a => a with { Cast = TeaSpell((uint)AID.MegaHoly, 187.3, 4.0f) });
        f.Frame(187.3);
        f.Change(12, a => a with { Cast = null });
        f.Frame(191.3);
        f.Change(12, a => a with { Cast = TeaSpell((uint)AID.MegaHoly, 194.5, 4.0f) });
        f.Frame(194.5);
        f.Change(12, a => a with { Cast = null });
        f.Frame(198.5);
        f.Change(12, a => a with { Cast = TeaSpell((uint)AID.SummonAlexander, 204.9, 3.0f) });
        f.Frame(204.9);
        f.Change(12, a => a with { Cast = null, Targetable = false, Hp = 1 });
        f.Frame(214.1);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 3, "TEA transitions Phase 2 -> Phase 3 (P4: Perfect Alex)");

        // P4: Intermission -> Tank LB -> FinalWord -> OpticalSight -> AlmightyJudgment + IrresistibleGrace -> TemporalPrison (LayoutId!)
        TeaEffectSync(f, 229.7, (uint)AID.DivineJudgmentRaidwide, 40, 0, f.Center);
        f.Change(13, a => a with { Targetable = true, TargetId = 100 });
        f.Frame(287.5);
        f.Change(13, a => a with { Cast = TeaSpell((uint)AID.FinalWord, 297.6, 4.0f) });
        f.Frame(297.6);
        f.Change(13, a => a with { Cast = null });
        f.Change(100, a => a with { Statuses = [new((uint)SID.FinalWordContactRegulation, 0, 13, START.AddSeconds(315.0))] });
        f.Change(101, a => a with { Statuses = [new((uint)SID.FinalWordContactProhibition, 0, 13, START.AddSeconds(315.0))] });
        f.Change(102, a => a with { Statuses = [new((uint)SID.FinalWordEscapeDetection, 0, 13, START.AddSeconds(315.0))] });
        f.Change(103, a => a with { Statuses = [new((uint)SID.FinalWordEscapeProhibition, 0, 13, START.AddSeconds(315.0))] });
        f.Frame(301.6);
        f.Change(13, a => a with { Cast = TeaSpell((uint)AID.OrdainedMotion, 304.7, 4.0f) });
        f.Frame(304.7);
        f.Change(13, a => a with { Cast = null });
        f.Change(100, a => a with { Statuses = [new((uint)SID.ContactRegulationOrdained, 0, 13, START.AddSeconds(315.0))] });
        f.Frame(308.7);
        f.Change(13, a => a with { Cast = TeaSpell((uint)AID.OrdainedStillness, 312.3, 4.0f) });
        f.Frame(312.3);
        f.Change(13, a => a with { Cast = null });
        f.Frame(316.3);

        // Optical Sight x2
        TeaIcon(f, 323.0, 100, IconID.OpticalSightSpread);
        f.Change(13, a => a with { Cast = TeaSpell((uint)AID.OpticalSightSpread, 323.5, 3.0f) });
        f.Frame(323.5);
        f.Change(13, a => a with { Cast = null });
        f.Frame(326.5);
        TeaEffectSync(f, 328.6, (uint)AID.IndividualReprobation, 40, 100, f.Center);

        TeaIcon(f, 329.5, 101, IconID.OpticalSightStack);
        f.Change(13, a => a with { Cast = TeaSpell((uint)AID.OpticalSightStack, 329.7, 3.0f) });
        f.Frame(329.7);
        f.Change(13, a => a with { Cast = null });
        f.Frame(332.7);
        TeaEffectSync(f, 334.8, (uint)AID.CollectiveReprobation, 40, 101, f.Center);

        // Skip quickly to Temporal Interference -> TemporalPrison (LayoutId 0x7C86C6 => 1 + 0x7C86CE safe pop)
        f.Change(13, a => a with { Cast = TeaSpell((uint)AID.FateProjectionAlpha, 342.7, 5.0f) });
        f.Frame(342.7);
        TeaTether(f, 347.7, 100, TetherID.FateProjection, 801);
        f.Change(13, a => a with { Cast = null });
        f.Frame(348.5);
        f.Change(13, a => a with { Cast = TeaSpell((uint)AID.FateCalibrationAlpha, 351.7, 22.0f) });
        f.Frame(351.7);
        f.Change(13, a => a with { Cast = null, Targetable = false });
        f.Frame(373.7);
        TeaEffectSync(f, 377.8, (uint)AID.FateCalibrationAlphaResolveOrdainedMotion, 13, 0, f.Center);
        TeaEffectSync(f, 381.9, (uint)AID.FateCalibrationAlphaResolveOrdainedStillness, 13, 0, f.Center);
        for (var s = 0; s < 3; ++s) TeaEffectSync(f, 382.2 + s * 0.25, (uint)AID.FateCalibrationAlphaResolveSacrament, 13, 0, f.Center);
        f.Change(13, a => a with { Targetable = true });
        f.Frame(387.8);

        // Punishment 1 -> Beta -> Punishment 2 -> Almighty 1 -> Punishment 3 -> Almighty 2 -> TemporalInterference -> TemporalPrison
        for (var cycle = 0; cycle < 3; ++cycle)
        {
            var baseT = 392.9 + cycle * 60.0;
            f.Change(13, a => a with { Cast = TeaSpell((uint)AID.OrdainedCapitalPunishment, baseT, 3.0f, target: 100) });
            f.Frame(baseT);
            f.Change(13, a => a with { Cast = null });
            f.Frame(baseT + 3.0);
            TeaEffectSync(f, baseT + 6.1, (uint)AID.OrdainedCapitalPunishmentAOE, 40, 100, f.Center);
            f.Change(13, a => a with { Cast = TeaSpell((uint)AID.OrdainedPunishment, baseT + 7.2, 5.0f, target: 100) });
            f.Frame(baseT + 7.2);
            TeaEffectSync(f, baseT + 8.0, (uint)AID.OrdainedCapitalPunishmentAOE, 40, 100, f.Center);
            TeaEffectSync(f, baseT + 8.2, (uint)AID.OrdainedCapitalPunishmentAOE, 40, 100, f.Center);
            f.Change(13, a => a with { Cast = null });
            f.Frame(baseT + 12.2);

            if (cycle == 0)
            {
                f.Change(13, a => a with { Cast = TeaSpell((uint)AID.FateProjectionBeta, baseT + 22.3, 5.0f) });
                f.Frame(baseT + 22.3);
                f.Change(13, a => a with { Cast = null });
                f.Frame(baseT + 27.3);
                f.Change(13, a => a with { Cast = TeaSpell((uint)AID.FateCalibrationBeta, baseT + 30.5, 35.0f) });
                f.Frame(baseT + 30.5);
                f.Change(13, a => a with { Cast = null, Targetable = false });
                f.Frame(baseT + 65.5);
                f.Change(100, a => a with { Statuses = [new((uint)SID.ContactRegulationOrdained, 0, 13, START.AddSeconds(baseT + 75.0))] });
                f.Frame(baseT + 67.5);
                TeaEffectSync(f, baseT + 75.6, (uint)AID.FateCalibrationBetaJJump, 13, 0, f.Center);
                TeaEffectSync(f, baseT + 81.6, (uint)AID.IndividualReprobation, 40, 100, f.Center);
                TeaEffectSync(f, baseT + 86.6, (uint)AID.FateCalibrationBetaRadiantSacrament, 13, 0, f.Center);
                f.Change(13, a => a with { Targetable = true });
                f.Frame(baseT + 91.8);
                // offset cycle 1/2 accordingly is simpler if we adjust baseT; break out cleanly!
            }
            if (cycle == 0)
            {
                // Run OrdainedPunishment 2 -> AlmightyJudgment 1 -> OrdainedPunishment 3 -> AlmightyJudgment 2 after Beta
                void RunPunish(double t)
                {
                    f.Change(13, a => a with { Cast = TeaSpell((uint)AID.OrdainedCapitalPunishment, t, 3.0f, target: 100) });
                    f.Frame(t);
                    f.Change(13, a => a with { Cast = null });
                    f.Frame(t + 3.0);
                    TeaEffectSync(f, t + 6.1, (uint)AID.OrdainedCapitalPunishmentAOE, 40, 100, f.Center);
                    f.Change(13, a => a with { Cast = TeaSpell((uint)AID.OrdainedPunishment, t + 7.2, 5.0f, target: 100) });
                    f.Frame(t + 7.2);
                    TeaEffectSync(f, t + 8.0, (uint)AID.OrdainedCapitalPunishmentAOE, 40, 100, f.Center);
                    TeaEffectSync(f, t + 8.2, (uint)AID.OrdainedCapitalPunishmentAOE, 40, 100, f.Center);
                    f.Change(13, a => a with { Cast = null });
                    f.Frame(t + 12.2);
                }
                void RunAlmighty(double t)
                {
                    f.Change(13, a => a with { Cast = TeaSpell((uint)AID.AlmightyJudgment, t, 3.0f) });
                    f.Frame(t);
                    f.Change(13, a => a with { Cast = null });
                    f.Frame(t + 3.0);
                    for (var i = 0; i < 8; ++i)
                        f.Actors.Add(Cll1Fixture.Actor((ulong)(810 + i), (uint)OID.Helper, new(88f + i * 3f, 0f, 100f)) with { Cast = TeaSpell((uint)AID.AlmightyJudgmentVisual, t + 4.0, 1.5f, new(88f + i * 3f, 0f, 100f)) });
                    f.Change(13, a => a with { Cast = TeaSpell((uint)AID.IrresistibleGrace, t + 14.1, 5.0f, target: 100) });
                    f.Frame(t + 14.1);
                    for (var i = 0; i < 8; ++i) f.Change((ulong)(810 + i), a => a with { Cast = null });
                    f.Frame(t + 14.5);
                    for (var i = 0; i < 8; ++i)
                    {
                        TeaEffectSync(f, t + 14.8 + i * 0.1, (uint)AID.AlmightyJudgmentAOE, (ulong)(810 + i), 0, new(88f + i * 3f, 0f, 100f));
                        f.Actors.RemoveAll(x => x.Id == (ulong)(810 + i));
                    }
                    f.Change(13, a => a with { Cast = null });
                    f.Frame(t + 19.1);
                }

                RunPunish(baseT + 97.0);
                RunAlmighty(baseT + 116.3);
                RunPunish(baseT + 142.5);
                RunAlmighty(baseT + 161.6);

                var tInt = baseT + 190.7;
                f.Change(13, a => a with { Cast = TeaSpell((uint)AID.TemporalInterference, tInt, 5.0f) });
                f.Frame(tInt);
                f.Change(13, a => a with { Cast = null });
                f.Frame(tInt + 5.0);
                f.Change(13, a => a with { Cast = TeaSpell((uint)AID.TemporalPrison, tInt + 8.2, 42.0f) });
                f.Frame(tInt + 8.2);
                f.Frame(tInt + 9.0, compare: true,
                    packet: new MechanicEventEObjAnimation(90, 0x0400, 0x0840),
                    native: () => f.Region.EAnim(90, 0x04000840u));
                Check(f.Native.Visible(f.NativeViewer) != null && f.Native.TeaNumPrisons == 0,
                    "TEA P4TemporalPrison places tower for LayoutId 0x7C86C6u on 0x04000840u");
                f.Frame(tInt + 18.2, compare: true,
                    packet: new MechanicEventEObjAnimation(90, 0x1000, 0x2000),
                    native: () => f.Region.EAnim(90, 0x10002000u));
                Check(f.Native.TeaNumPrisons == 1, "TEA P4TemporalPrison consumes tower on 0x10002000u");
                break;
            }
        }
    }

    private static void TeaColdAndResetTest()
    {
        using var f = TeaFixture(combat: false);
        f.Change(1, a => a with { InCombat = true, Cast = TeaSpell((uint)AID.Cascade, 0.0, 4.0f) });
        f.Frame(1.0);
        Check(f.Native.Active && f.Native.ActiveRules.Any(r => r.Component == "P1HandOfPain"),
            "TEA cold activation enters Phase 0 P1HandOfPain");

        f.Frame(2.0, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u, 0));
        Check(!f.Native.Active && !f.Native.Completed, "TEA Director 0x40000005u resets encounter");

        f.Frame(2.2, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u, 0));
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Actors.Add(Cll1Fixture.Actor(60, (uint)OID.BossP1, ShadowbringersUltimateCatalog.TEACenter) with { InCombat = true, Targetable = true, HitboxRadius = 3.5f });
        f.Frame(2.5);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 0 && !f.Native.Completed, "TEA re-pulls cleanly after Director reset");

        // Kill BossP1 -> P2 -> P3 -> P4 -> PerfectAlex dies => Completed
        f.Change(60, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Frame(2.8);
        f.Change(10, a => a with { Targetable = true, Hp = 1000000, MaxHp = 1000000 });
        f.Change(11, a => a with { Targetable = true, Hp = 1000000, MaxHp = 1000000 });
        f.Frame(3.0);
        f.Change(10, a => a with { Targetable = false, Hp = 1 });
        f.Change(11, a => a with { Targetable = false, Hp = 1 });
        f.Frame(3.2);
        f.Change(12, a => a with { Hp = 1, Cast = null });
        f.Frame(3.4);
        f.Change(13, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Frame(3.6);
        Check(!f.Native.Active && f.Native.Completed, "TEA completes cleanly when PerfectAlexander dies");
    }
}
