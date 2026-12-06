using System.Numerics;
using BossMod;
using BossMod.Endwalker.Ultimate.TOP;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerUltimateTOP(Action<string, Action> run)
    {
        run("EndwalkerUltimateTOP Lumina CFC BNpcName Action ExtraCastTime and arena grid parity", TopClientAndGridTest);
        run("EndwalkerUltimateTOP P1 Beetle and P2 M/F differential parity", TopP1P2Test);
        run("EndwalkerUltimateTOP P3 Final P4 Blue Screen P5 Run Mi and P6 Alpha differential parity", TopP3ToP6Test);
        run("EndwalkerUltimateTOP cold activation wipe reset and OpticalUnit completion", TopColdAndResetTest);
    }

    private static CastrumFixture TopFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: EndwalkerUltimateCatalog.TOP)
        {
            ContentFinderOverride = 908,
        };
        f.Change(1, a => a with { Position = new(100f, 0f, 88f), HitboxRadius = 12.006f });
        f.Actors.Add(Cll1Fixture.Actor(90, (uint)OID.OpticalUnit, new(100f, 0f, 80f)) with { Targetable = false, HitboxRadius = 0.5f });
        uint[] jobs = [19u, 21u, 24u, 28u, 20u, 22u, 23u, 25u];
        for (var i = 0; i < 8; ++i)
        {
            var id = (ulong)(100 + i);
            var angle = i * (2f * MathF.PI / 8f);
            var pos = EndwalkerUltimateCatalog.TOPCenter + new Vector3(12f * MathF.Sin(angle), 0f, 12f * MathF.Cos(angle));
            f.Change(id, a => a with { Position = pos, HitboxRadius = 0.5f, ClassJob = jobs[i] });
        }
        return f;
    }

    private static ReplayCast TopSpell(uint action, double at, float total, Vector3? origin = null, float rot = 0f, ulong target = 0, bool isSpell = true)
        => new(action, target, origin ?? EndwalkerUltimateCatalog.TOPCenter, rot,
            START.AddSeconds(at), START.AddSeconds(at + total), false, false)
        {
            IsSpell = isSpell,
            TotalTime = total,
        };

    private static void TopIcon(CastrumFixture f, double at, ulong actorId, IconID icon)
        => f.Frame(at, packet: new MechanicEventIcon((uint)icon, actorId, actorId),
            native: () => f.Region.Icon(actorId, (uint)icon, actorId));

    private static void TopPate(CastrumFixture f, double at, ulong actorId, ushort pate)
        => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actorId, pate),
            native: () => f.Region.PlayActionTimeline(actorId, pate));

    private static void TopTether(CastrumFixture f, double at, ulong src, TetherID tether, ulong tgt, bool lost = false)
    {
        f.Change(src, a => a with { Tethers = lost ? [] : [new ReplayTether((ushort)tether, tgt)] });
        f.Frame(at);
    }

    private static void TopEffectSync(CastrumFixture f, double at, uint aid, ulong source, ulong target, Vector3 pos, params ulong[] targets)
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

    private static void TopClientAndGridTest()
    {
        Initialize();

        var cfc908 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(908);
        Check(cfc908.HasValue && cfc908.Value.TerritoryType.RowId == 1122u && cfc908.Value.Name.ToString() == "欧米茄绝境验证战",
            $"Lumina CFC 908 -> T{cfc908?.TerritoryType.RowId} Name='{cfc908?.Name}'");
        Check(Service.LuminaSheet<Lumina.Excel.Sheets.BNpcName>()!.Any(r => r.Singular.ToString() == EndwalkerUltimateCatalog.TOP.Name),
            $"Lumina BNpcName contains {EndwalkerUltimateCatalog.TOP.Name}");

        var extraMismatches = new List<string>();
        foreach (var aid in Enum.GetValues<AID>().Select(a => (uint)a)
            .Concat(EndwalkerUltimateCatalog.TOP.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"TOP Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (MathF.Abs(EndwalkerUltimateCatalog.ExtraCastTime(aid) * 10f - extra) >= 0.01f)
                extraMismatches.Add($"{aid}:{extra}");
        }
        Check(extraMismatches.Count == 0, $"TOP ExtraCastTime mismatches: {string.Join(",", extraMismatches)}");

        using var f = TopFixture();
        f.Frame(0);
        for (var x = 77f; x <= 123f; x += 1.37f)
            for (var z = 77f; z <= 123f; z += 1.41f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"TOP R20 InBounds mismatch at ({x:F2},{z:F2})");
    }

    private static void TopP1P2Test()
    {
        using var f = TopFixture();
        f.Frame(0);

        // P1ProgramLoop: towers + blaster tethers + order buffs
        f.Change(1, a => a with { Cast = TopSpell((uint)AID.ProgramLoop, 10.2, 4.0f) });
        f.Frame(10.2);
        f.Change(1, a => a with { Cast = null });
        f.Frame(14.2);
        f.Actors.Add(Cll1Fixture.Actor(200, (uint)OID.Helper, f.Center) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(201, (uint)OID.Tower2, new(90f, 0f, 100f)) with { EventState = 0 });
        f.Actors.Add(Cll1Fixture.Actor(202, (uint)OID.Tower2, new(110f, 0f, 100f)) with { EventState = 0 });
        for (var i = 0; i < 8; ++i)
        {
            var sid = (uint)(i / 2) switch { 0 => SID.InLine1, 1 => SID.InLine2, 2 => SID.InLine3, _ => SID.InLine4 };
            f.Change((ulong)(100 + i), a => a with { Statuses = [new ReplayStatus((uint)sid, 0, 0, START.AddSeconds(50))] });
        }
        TopTether(f, 15.0, 104, TetherID.Blaster, 1);
        TopTether(f, 15.05, 105, TetherID.Blaster, 1);
        f.Frame(15.5);

        f.Change(1, a => a with { Cast = TopSpell((uint)AID.Blaster, 20.4, 7.9f) });
        f.Frame(20.4);
        f.Change(1, a => a with { Cast = null });
        for (var set = 0; set < 4; ++set)
        {
            var t = 28.5 + set * 9.0;
            TopEffectSync(f, t, (uint)AID.StorageViolation1, 200, 100, new(90f, 0f, 100f));
            TopEffectSync(f, t + 0.05, (uint)AID.StorageViolation1, 200, 101, new(110f, 0f, 100f));
            TopTether(f, t + 0.1, (ulong)(104 - (set == 0 ? 0 : set == 1 ? 0 : 4)), TetherID.Blaster, 1, lost: true);
            TopEffectSync(f, t + 0.2, (uint)AID.BlasterAOE, 200, 104, f.Center);
        }

        // P1Pantokrator + BallisticImpact + FlameThrower
        f.Change(1, a => a with { Cast = TopSpell((uint)AID.Pantokrator, 64.0, 5.0f) });
        f.Frame(64.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(69.0);
        f.Frame(75.0);
        f.Actors.Add(Cll1Fixture.Actor(203, (uint)OID.Helper, f.Center) with { Targetable = false });
        f.Change(203, a => a with { Cast = TopSpell((uint)AID.BallisticImpact, 76.0, 3.0f, new(94f, 0f, 94f)) });
        f.Change(200, a => a with { Cast = TopSpell((uint)AID.FlameThrowerFirst, 76.2, 4.0f, f.Center, 0f) });
        f.Frame(76.2);
        f.Change(203, a => a with { Cast = null });
        f.Change(200, a => a with { Cast = null });
        TopEffectSync(f, 79.0, (uint)AID.BallisticImpact, 203, 0, new(94f, 0f, 94f));
        TopEffectSync(f, 80.2, (uint)AID.FlameThrowerFirst, 200, 0, f.Center);
        for (var set = 0; set < 4; ++set)
        {
            var t = 81.2 + set * 6.0;
            TopEffectSync(f, t, (uint)AID.GuidedMissileKyrios, 200, 100, f.Center);
            TopEffectSync(f, t + 0.05, (uint)AID.GuidedMissileKyrios, 200, 101, f.Center);
            TopEffectSync(f, t + 0.1, (uint)AID.CondensedWaveCannonKyrios, 200, 104, f.Center);
        }
        f.Frame(101.5);

        // P1WaveCannons (Diffuse + WaveCannon icons)
        f.Frame(108.0);
        TopIcon(f, 109.0, 102, IconID.WaveCannonKyrios);
        TopIcon(f, 109.05, 103, IconID.WaveCannonKyrios);
        TopIcon(f, 109.1, 104, IconID.WaveCannonKyrios);
        for (var hit = 0; hit < 10; ++hit)
            TopEffectSync(f, 110.0 + hit * 0.8, (uint)AID.DiffuseWaveCannonKyrios, 200, (ulong)(106 + hit % 2), f.Center);
        TopEffectSync(f, 119.0, (uint)AID.WaveCannonKyrios, 200, 102, f.Center);

        // Transition P1 -> P2 (Boss untargetable)
        f.Change(1, a => a with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(2, (uint)OID.OmegaM, new(95f, 0f, 100f)) with { Targetable = false, HitboxRadius = 3.0f });
        f.Actors.Add(Cll1Fixture.Actor(3, (uint)OID.OmegaF, new(105f, 0f, 100f)) with { Targetable = false, HitboxRadius = 3.0f });
        f.Actors.Add(Cll1Fixture.Actor(4, (uint)OID.OmegaMHelper, new(100f, 0f, 92f)) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(5, (uint)OID.OmegaFHelper, new(100f, 0f, 108f)) with { Targetable = false });
        f.Frame(121.0);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 1, "TOP transitions P1 -> P2");

        // P2 Invincibility + PacketFilter + TargetPriority + SolarRay
        f.Change(2, a => a with { Targetable = true, Statuses = [new ReplayStatus((uint)SID.Invincibility, 0, 0, START.AddSeconds(130))] });
        f.Change(3, a => a with { Targetable = true, Statuses = [new ReplayStatus((uint)SID.OmegaM, 0, 0, START.AddSeconds(130))] });
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.PacketFilterF, 0, 0, START.AddSeconds(140))] });
        f.Change(101, a => a with { Statuses = [new ReplayStatus((uint)SID.PacketFilterM, 0, 0, START.AddSeconds(140))] });
        f.Frame(124.5);
        Check(f.Native.ActiveRules.Any(r => r.Component == "P2Invincibility")
            && f.Native.ActiveRules.Any(r => r.Component == "P2PacketFilter"),
            "TOP P2 activates P2Invincibility and P2PacketFilter");
        f.Change(2, a => a with { Statuses = [], Cast = TopSpell((uint)AID.FirewallM, 125.7, 3.0f) });
        f.Frame(125.7);
        f.Change(2, a => a with { Cast = null });
        f.Frame(129.0);
        f.Change(2, a => a with { Cast = TopSpell((uint)AID.SolarRayM, 132.0, 5.0f, target: 100) });
        f.Change(3, a => a with { Cast = TopSpell((uint)AID.SolarRayF, 132.0, 5.0f, target: 101) });
        f.Frame(132.0);
        f.Change(2, a => a with { Cast = null });
        f.Change(3, a => a with { Cast = null });
        TopEffectSync(f, 137.0, (uint)AID.SolarRayM, 2, 100, f.Center);
        TopEffectSync(f, 137.05, (uint)AID.SolarRayF, 3, 101, f.Center);

        // P2PartySynergy
        f.Change(2, a => a with { Cast = TopSpell((uint)AID.PartySynergyM, 145.0, 3.0f) });
        f.Frame(145.0);
        f.Change(2, a => a with { Cast = null });
        f.Frame(148.0);
        f.Change(2, a => a with { Targetable = false });
        f.Change(3, a => a with { Targetable = false });
        f.Frame(151.1);
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.MidGlitch, 0, 0, START.AddSeconds(170))] });
        TopIcon(f, 151.3, 100, IconID.PartySynergyCircle);
        TopIcon(f, 151.35, 104, IconID.PartySynergyCircle);
        TopTether(f, 151.4, 100, TetherID.PartySynergy, 104);
        TopPate(f, 153.3, 4, 0x1E43);
        TopPate(f, 153.4, 5, 0x1E43);
        f.Frame(154.0);
        TopEffectSync(f, 158.4, (uint)AID.BeyondStrength, 4, 0, f.Center);
        TopEffectSync(f, 158.45, (uint)AID.OptimizedBlizzard, 5, 0, f.Center);
        f.Change(90, a => a with { Cast = TopSpell((uint)AID.OpticalLaser, 163.5, 1.3f, new(100f, 0f, 80f), 0f) });
        f.Frame(163.5);
        f.Change(90, a => a with { Cast = null });
        TopEffectSync(f, 164.8, (uint)AID.OpticalLaser, 90, 0, new(100f, 0f, 80f));
        TopEffectSync(f, 164.9, (uint)AID.OptimizedFire, 200, 100, f.Center);
        TopIcon(f, 166.0, 101, IconID.Spotlight);
        TopEffectSync(f, 171.7, (uint)AID.Discharger, 2, 0, f.Center);
        TopEffectSync(f, 176.1, (uint)AID.EfficientBladework, 4, 0, f.Center);
        f.Change(2, a => a with { Targetable = true });
        f.Change(3, a => a with { Targetable = true });
        f.Frame(179.5);

        // P2LimitlessSynergy (Shield + LaserShower + Passage + Bladedance + Sagittarius + BeyondDefense + CosmoMemory)
        f.Change(3, a => a with { Cast = TopSpell((uint)AID.SyntheticShield, 188.0, 1.0f) });
        f.Frame(188.0);
        f.Change(3, a => a with { Cast = null });
        f.Frame(189.0);
        f.Change(2, a => a with { Cast = TopSpell((uint)AID.LimitlessSynergyF, 194.3, 5.0f) });
        f.Frame(194.3);
        f.Change(2, a => a with { Cast = null });
        f.Frame(199.3);
        f.Change(2, a => a with { Cast = TopSpell((uint)AID.LaserShower, 204.3, 27.0f) });
        f.Frame(204.3);
        TopEffectSync(f, 205.0, (uint)AID.OptimizedPassageOfArms, 3, 0, f.Center);
        TopTether(f, 209.0, 4, TetherID.OptimizedBladedance, 100);
        f.Change(4, a => a with { Cast = TopSpell((uint)AID.OptimizedSagittariusArrow, 209.2, 8.0f, new(100f, 0f, 92f), 0f) });
        f.Frame(209.2);
        f.Change(4, a => a with { Cast = null });
        TopEffectSync(f, 212.7, (uint)AID.OptimizedBladedanceAOE, 4, 100, f.Center);
        f.Change(4, a => a with { Cast = TopSpell((uint)AID.BeyondDefense, 213.5, 4.9f) });
        f.Frame(213.5);
        f.Change(4, a => a with { Cast = null });
        TopEffectSync(f, 218.5, (uint)AID.BeyondDefenseAOE, 4, 102, f.Center, 102);
        TopEffectSync(f, 221.6, (uint)AID.PilePitch, 4, 100, f.Center);
        TopEffectSync(f, 229.0, (uint)AID.CosmoMemoryAOE, 90, 0, f.Center);
        f.Change(2, a => a with { Cast = null, Targetable = false, Hp = 1 });
        f.Change(3, a => a with { Targetable = false, Hp = 1 });
        f.Frame(232.0);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 2, "TOP transitions P2 -> P3");
    }

    private static void TopP3ToP6Test()
    {
        using var f = TopFixture();
        f.Frame(0);

        // Fast-forward P1 -> P2 -> P3 -> P4 -> P5 -> P6 coverage
        f.Actors.Add(Cll1Fixture.Actor(2, (uint)OID.OmegaM, f.Center) with { Targetable = false, Hp = 1, HitboxRadius = 3f });
        f.Actors.Add(Cll1Fixture.Actor(3, (uint)OID.OmegaF, f.Center) with { Targetable = false, Hp = 1, HitboxRadius = 3f });
        f.Actors.Add(Cll1Fixture.Actor(10, (uint)OID.BossP3, f.Center) with { Targetable = false, HitboxRadius = 12.502f });
        f.Actors.Add(Cll1Fixture.Actor(200, (uint)OID.Helper, f.Center) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(201, (uint)OID.LeftArmUnit, new(90f, 0f, 100f)) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(202, (uint)OID.RightArmUnit, new(110f, 0f, 100f)) with { Targetable = false });
        f.Change(1, a => a with { Targetable = false });
        f.Frame(1.0);
        f.Frame(2.0);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 2, "TOP fast-forwards to P3");

        // P3Intermission: SniperCannon + WaveRepeater + ColossalBlow + Voidzone
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.SniperCannonFodder, 0, 0, START.AddSeconds(20))] });
        f.Change(104, a => a with { Statuses = [new ReplayStatus((uint)SID.HighPoweredSniperCannonFodder, 0, 0, START.AddSeconds(20))] });
        f.Frame(11.3);
        f.Change(200, a => a with { Cast = TopSpell((uint)AID.WaveRepeater1, 11.4, 5.0f, f.Center) });
        f.Frame(11.4);
        f.Change(200, a => a with { Cast = null });
        f.Change(201, a => a with { Cast = TopSpell((uint)AID.ColossalBlow, 14.0, 2.0f, new(90f, 0f, 100f)) });
        f.Frame(14.4);
        f.Change(201, a => a with { Cast = null });
        f.Actors.Add(Cll1Fixture.Actor(203, (uint)OID.Helper, new(102f, 0f, 100f)) with { Targetable = false });
        f.Change(203, a => a with { Cast = TopSpell((uint)AID.WaveRepeater1, 14.5, 5.0f, new(102f, 0f, 100f)) });
        f.Frame(14.5);
        f.Change(203, a => a with { Cast = null });
        f.Actors.Add(Cll1Fixture.Actor(205, (uint)OID.P3IntermissionVoidzone, new(95f, 0f, 100f)) with { EventState = 0 });
        TopEffectSync(f, 16.4, (uint)AID.WaveRepeater1, 200, 0, f.Center);
        TopEffectSync(f, 18.5, (uint)AID.WaveRepeater2, 200, 0, f.Center);
        TopEffectSync(f, 19.5, (uint)AID.WaveRepeater1, 203, 0, new(102f, 0f, 100f));
        TopEffectSync(f, 20.6, (uint)AID.WaveRepeater3, 200, 0, f.Center);
        TopEffectSync(f, 21.6, (uint)AID.WaveRepeater2, 203, 0, new(102f, 0f, 100f));
        TopEffectSync(f, 22.7, (uint)AID.WaveRepeater4, 200, 0, f.Center);
        TopEffectSync(f, 23.7, (uint)AID.WaveRepeater3, 203, 0, new(102f, 0f, 100f));
        for (var cb = 0; cb < 4; ++cb) TopEffectSync(f, 24.8 + cb * 0.2, (uint)AID.ColossalBlow, 201, 0, new(90f, 0f, 100f));
        TopEffectSync(f, 25.8, (uint)AID.WaveRepeater4, 203, 0, new(102f, 0f, 100f));
        f.Change(100, a => a with { Statuses = [] });
        f.Change(104, a => a with { Statuses = [] });
        f.Frame(26.5);
        f.Change(10, a => a with { Targetable = true });
        f.Frame(30.0);

        // P3HelloWorld (4 cycles) + P3OversampledWaveCannon (incl. ForbiddenDirections)
        f.Change(10, a => a with { Cast = TopSpell((uint)AID.HelloWorld, 34.2, 5.0f) });
        f.Frame(34.2);
        f.Change(10, a => a with { Cast = null });
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.HWPrepDefamation, 0, 0, START.AddSeconds(42))] });
        f.Change(101, a => a with { Statuses = [new ReplayStatus((uint)SID.HWPrepStack, 0, 0, START.AddSeconds(42))] });
        f.Change(102, a => a with { Statuses = [new ReplayStatus((uint)SID.HWPrepRemoteTether, 0, 0, START.AddSeconds(42))] });
        f.Change(103, a => a with { Statuses = [new ReplayStatus((uint)SID.HWPrepLocalTether, 0, 0, START.AddSeconds(42)),
            new ReplayStatus((uint)SID.HWPrepRedRot, 0, 0, START.AddSeconds(42))] });
        f.Change(104, a => a with { Statuses = [new ReplayStatus((uint)SID.HWPrepDefamation, 0, 0, START.AddSeconds(42))] });
        f.Change(105, a => a with { Statuses = [new ReplayStatus((uint)SID.HWPrepStack, 0, 0, START.AddSeconds(42))] });
        f.Change(106, a => a with { Statuses = [new ReplayStatus((uint)SID.HWPrepRemoteTether, 0, 0, START.AddSeconds(42))] });
        f.Change(107, a => a with { Statuses = [new ReplayStatus((uint)SID.HWPrepLocalTether, 0, 0, START.AddSeconds(42)),
            new ReplayStatus((uint)SID.HWPrepBlueRot, 0, 0, START.AddSeconds(42))] });
        f.Frame(39.5);
        for (var c = 0; c < 4; ++c)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(210 + c), (uint)OID.Helper, new(92f + c * 4f, 0f, 100f)) with { Targetable = false });
        for (var cyc = 0; cyc < 4; ++cyc)
        {
            var bt = 53.5 + cyc * 21.0;
            f.Change(10, a => a with { Cast = TopSpell((uint)AID.LatentDefect, bt, 9.0f) });
            for (var c = 0; c < 4; ++c)
                f.Change((ulong)(210 + c), a => a with { Cast = TopSpell(c < 2 ? (uint)AID.HWRedTower : (uint)AID.HWBlueTower, bt, 10.0f, new(92f + c * 4f, 0f, 100f)) });
            f.Frame(bt);
            f.Change(10, a => a with { Cast = null });
            f.Frame(bt + 9.0);
            for (var c = 0; c < 4; ++c)
                f.Change((ulong)(210 + c), a => a with { Cast = null });
            for (var c = 0; c < 4; ++c)
                TopEffectSync(f, bt + 10.0 + c * 0.05, c < 2 ? (uint)AID.HWRedTower : (uint)AID.HWBlueTower, (ulong)(210 + c), 0, new(92f + c * 4f, 0f, 100f));
            if (cyc == 0)
                TopEffectSync(f, bt + 16.0, (uint)AID.HWRedRot, 200, 103, f.Center);
        }
        f.Change(10, a => a with { Cast = TopSpell((uint)AID.CriticalError, 140.0, 8.0f) });
        f.Frame(140.0);
        f.Change(10, a => a with { Cast = null });
        f.Frame(148.0);

        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.OversampledWaveCannonLoadingR, 0, 0, START.AddSeconds(172))] });
        f.Change(101, a => a with { Statuses = [new ReplayStatus((uint)SID.OversampledWaveCannonLoadingL, 0, 0, START.AddSeconds(172))] });
        f.Change(102, a => a with { Statuses = [new ReplayStatus((uint)SID.OversampledWaveCannonLoadingR, 0, 0, START.AddSeconds(172))] });
        f.Change(10, a => a with { Cast = TopSpell((uint)AID.OversampledWaveCannonR, 159.5, 10.0f) });
        f.Frame(159.5);
        Check(f.Native.TopDirections(f.NativeViewer.Actor).Any(),
            "TOP P3OversampledWaveCannon emits ForbiddenDirections");
        f.Change(10, a => a with { Cast = null });
        TopEffectSync(f, 169.5, (uint)AID.OversampledWaveCannonAOE, 200, 100, f.Center);

        // Transition P3 -> P4 (BossP3 Hp=1, !Targetable -> P4 -> BossP3 targetable)
        f.Change(10, a => a with { Targetable = false, Hp = 1 });
        f.Actors.Add(Cll1Fixture.Actor(11, (uint)OID.BossP5, f.Center) with { Targetable = false, HitboxRadius = 5.01f });
        f.Frame(170.5);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 3, "TOP transitions P3 -> P4");
        f.Change(10, a => a with { Targetable = true, Hp = 1000 });
        f.Frame(172.5);
        f.Change(10, a => a with { Cast = TopSpell((uint)AID.P4WaveCannonVisualStart, 181.8, 5.0f) });
        f.Frame(181.8);
        f.Change(10, a => a with { Cast = null });
        // 3 waves of Protean + ProteanAOE + Stack, plus 8 WaveRepeater rings
        f.Actors.Add(Cll1Fixture.Actor(220, (uint)OID.Helper, f.Center) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(221, (uint)OID.Helper, f.Center) with { Targetable = false });
        TopEffectSync(f, 187.4, (uint)AID.P4WaveCannonProtean, 200, 100, f.Center);
        f.Change(220, a => a with { Cast = TopSpell((uint)AID.WaveRepeater1, 189.0, 3.0f, f.Center) });
        f.Change(221, a => a with { Cast = TopSpell((uint)AID.P4WaveCannonProteanAOE, 189.1, 3.0f, f.Center, 0f) });
        TopEffectSync(f, 189.2, (uint)AID.P4WaveCannonStackTarget, 200, 101, f.Center);
        f.Frame(189.5);
        f.Change(220, a => a with { Cast = null });
        f.Change(221, a => a with { Cast = null });
        TopEffectSync(f, 192.1, (uint)AID.P4WaveCannonProteanAOE, 221, 0, f.Center);
        TopEffectSync(f, 192.2, (uint)AID.WaveRepeater1, 220, 0, f.Center);
        TopEffectSync(f, 192.4, (uint)AID.P4WaveCannonStack, 200, 101, f.Center);
        // Wave 2 & 3 + rings
        TopEffectSync(f, 194.3, (uint)AID.WaveRepeater2, 220, 0, f.Center);
        TopEffectSync(f, 195.2, (uint)AID.P4WaveCannonProtean, 200, 102, f.Center);
        TopEffectSync(f, 196.4, (uint)AID.WaveRepeater3, 220, 0, f.Center);
        TopEffectSync(f, 198.5, (uint)AID.WaveRepeater4, 220, 0, f.Center);
        TopEffectSync(f, 199.8, (uint)AID.P4WaveCannonProteanAOE, 221, 0, f.Center);
        TopEffectSync(f, 200.0, (uint)AID.P4WaveCannonStack, 200, 103, f.Center);
        TopEffectSync(f, 205.2, (uint)AID.P4WaveCannonProtean, 200, 104, f.Center);
        f.Change(220, a => a with { Cast = TopSpell((uint)AID.WaveRepeater1, 207.0, 3.0f, f.Center) });
        f.Frame(207.0);
        f.Change(220, a => a with { Cast = null });
        TopEffectSync(f, 209.7, (uint)AID.WaveRepeater1, 220, 0, f.Center);
        TopEffectSync(f, 210.0, (uint)AID.P4WaveCannonProteanAOE, 221, 0, f.Center);
        TopEffectSync(f, 210.2, (uint)AID.P4WaveCannonStack, 200, 105, f.Center);
        TopEffectSync(f, 211.9, (uint)AID.WaveRepeater2, 220, 0, f.Center);
        TopEffectSync(f, 214.0, (uint)AID.WaveRepeater3, 220, 0, f.Center);
        TopEffectSync(f, 216.1, (uint)AID.WaveRepeater4, 220, 0, f.Center);

        // BlueScreen -> P5
        f.Change(10, a => a with { Cast = TopSpell((uint)AID.BlueScreen, 217.5, 8.0f) });
        f.Frame(217.5);
        f.Change(10, a => a with { Cast = null });
        f.Change(200, a => a with { Cast = TopSpell((uint)AID.BlueScreenAOE, 225.5, 1.0f) });
        f.Frame(225.5);
        f.Change(200, a => a with { Cast = null });
        TopEffectSync(f, 226.5, (uint)AID.BlueScreenAOE, 200, 0, f.Center);
        f.Frame(227.5);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 4, "TOP transitions P4 -> P5");

        // P5 SolarRay1 -> RunMiDelta -> SolarRay2 -> RunMiSigma -> SolarRay3 -> RunMiOmega -> SolarRay4 -> BlindFaith -> P6
        f.Change(11, a => a with { Targetable = true, TargetId = 100 });
        f.Frame(243.0);
        f.Change(11, a => a with { Cast = TopSpell((uint)AID.P5SolarRayM, 246.1, 5.0f, target: 100) });
        f.Frame(246.1);
        f.Change(11, a => a with { Cast = null });
        TopEffectSync(f, 251.1, (uint)AID.P5SolarRayM, 11, 100, f.Center);
        TopEffectSync(f, 254.3, (uint)AID.P5SolarRayMSecond, 11, 101, f.Center);

        // RunMiDelta
        f.Change(11, a => a with { Cast = TopSpell((uint)AID.RunMiDeltaVersion, 262.7, 5.0f) });
        f.Frame(262.7);
        f.Change(11, a => a with { Cast = null });
        f.Frame(267.7);
        f.Change(11, a => a with { Targetable = false });
        f.Frame(270.8);
        f.Actors.Add(Cll1Fixture.Actor(206, (uint)OID.BeetleHelper, new(100f, 0f, 80f)) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(207, (uint)OID.FinalHelper, new(100f, 0f, 120f)) with { Targetable = false });
        TopPate(f, 271.0, 206, 0x1E43);
        f.Frame(271.2);
        TopTether(f, 272.0, 100, TetherID.HWPrepLocalTether, 101);
        TopTether(f, 272.1, 102, TetherID.HWPrepLocalTether, 103);
        TopTether(f, 272.2, 104, TetherID.HWPrepRemoteTether, 105);
        TopTether(f, 272.3, 106, TetherID.HWPrepRemoteTether, 107);
        for (var i = 0; i < 8; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(230 + i), (uint)OID.RocketPunch1, f.Actors.First(a => a.Id == (ulong)(100 + i)).Position) with { Targetable = false });
        f.Frame(279.5);
        TopIcon(f, 285.0, 201, IconID.RotateCW);
        TopTether(f, 289.0, 100, TetherID.HWLocalTether, 101);
        TopEffectSync(f, 291.2, (uint)AID.OpticalLaser, 90, 0, new(100f, 0f, 80f));
        TopEffectSync(f, 291.3, (uint)AID.DeltaExplosion, 230, 0, f.Center);
        f.Change(11, a => a with { Cast = TopSpell((uint)AID.BeyondDefense, 291.6, 4.9f) });
        f.Frame(291.6);
        TopEffectSync(f, 294.3, (uint)AID.DeltaExplosion, 231, 0, f.Center);
        f.Change(11, a => a with { Cast = null });
        TopEffectSync(f, 296.8, (uint)AID.BeyondDefenseAOE, 11, 100, f.Center, 100);
        TopEffectSync(f, 299.5, (uint)AID.PilePitch, 11, 101, f.Center);
        TopEffectSync(f, 301.8, (uint)AID.OversampledWaveCannonAOE, 200, 100, f.Center);
        for (var i = 0; i < 36; ++i) TopEffectSync(f, 302.0 + i * 0.03, (uint)AID.DeltaHyperPulseRest, 201, 0, new(90f, 0f, 100f));
        f.Change(206, a => a with { Cast = TopSpell((uint)AID.SwivelCannonR, 304.5, 10.0f) });
        f.Frame(304.5);
        f.Change(206, a => a with { Cast = null });
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.HelloNearWorld, 0, 0, START.AddSeconds(320))] });
        f.Change(104, a => a with { Statuses = [new ReplayStatus((uint)SID.HelloDistantWorld, 0, 0, START.AddSeconds(320))] });
        f.Frame(314.5);
        TopEffectSync(f, 315.2, (uint)AID.HelloNearWorld, 200, 100, f.Center);
        TopEffectSync(f, 316.2, (uint)AID.HelloNearWorldJump, 200, 101, f.Center);
        TopEffectSync(f, 317.2, (uint)AID.HelloNearWorldJump, 200, 102, f.Center);
        f.Change(11, a => a with { Targetable = true });
        f.Frame(319.5);

        // SolarRay2 -> RunMiSigma -> SolarRay3 -> RunMiOmega -> SolarRay4 -> BlindFaith -> P6
        f.Change(11, a => a with { Cast = TopSpell((uint)AID.P5SolarRayM, 328.7, 5.0f, target: 100) });
        f.Frame(328.7);
        f.Change(11, a => a with { Cast = null });
        TopEffectSync(f, 333.7, (uint)AID.P5SolarRayM, 11, 100, f.Center);
        TopEffectSync(f, 336.9, (uint)AID.P5SolarRayMSecond, 11, 101, f.Center);
        f.Change(11, a => a with { Cast = TopSpell((uint)AID.RunMiSigmaVersion, 345.3, 5.0f) });
        f.Frame(345.3);
        f.Change(11, a => a with { Cast = null });
        f.Change(11, a => a with { Targetable = false });
        f.Frame(353.5);
        TopPate(f, 353.6, 202, 0x1E43);
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.MidGlitch, 0, 0, START.AddSeconds(375))] });
        TopTether(f, 353.7, 100, TetherID.PartySynergy, 101);
        TopTether(f, 353.8, 102, TetherID.PartySynergy, 103);
        TopTether(f, 353.9, 104, TetherID.PartySynergy, 105);
        TopTether(f, 353.95, 106, TetherID.PartySynergy, 107);
        TopIcon(f, 354.0, 100, IconID.PartySynergyCross);
        TopIcon(f, 354.05, 101, IconID.PartySynergyCross);
        TopIcon(f, 354.1, 102, IconID.PartySynergySquare);
        TopIcon(f, 354.15, 103, IconID.PartySynergySquare);
        TopIcon(f, 354.2, 104, IconID.PartySynergyCircle);
        TopIcon(f, 354.25, 105, IconID.PartySynergyCircle);
        TopIcon(f, 354.3, 106, IconID.PartySynergyTriangle);
        TopIcon(f, 354.35, 107, IconID.PartySynergyTriangle);
        uint[] sigmaWaveSlots = [100, 101, 102, 103, 104, 106];
        for (var i = 0; i < sigmaWaveSlots.Length; ++i)
            TopIcon(f, 354.4 + i * 0.05, sigmaWaveSlots[i], IconID.SigmaWaveCannon);
        f.Change(207, a => a with { Cast = TopSpell((uint)AID.SigmaWaveCannon, 363.8, 8.0f) });
        f.Frame(363.8);
        f.Change(207, a => a with { Cast = null });
        TopEffectSync(f, 372.6, (uint)AID.SigmaHyperPulse, 202, 0, new(110f, 0f, 100f));
        TopEffectSync(f, 372.8, (uint)AID.SigmaWaveCannonAOE, 200, 100, f.Center);
        for (var i = 0; i < 6; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(240 + i), i < 2 ? (uint)OID.Tower3 : (uint)OID.Tower2,
                f.Center + new Vector3((i - 2.5f) * 6f, 0f, i % 2 == 0 ? 10f : -10f)) with { Targetable = false });
        f.Frame(375.5);
        TopEffectSync(f, 381.4, (uint)AID.Discharger, 11, 0, f.Center);
        TopEffectSync(f, 385.3, (uint)AID.StorageViolation1, 200, 100, f.Center);
        f.Actors.Add(Cll1Fixture.Actor(208, (uint)OID.RearPowerUnit, new(100f, 0f, 92f)) with { Targetable = false });
        TopIcon(f, 389.6, 208, IconID.RotateCW);
        f.Frame(390.0);
        for (var r = 0; r < 14; ++r) TopEffectSync(f, 399.5 + r * 0.25, (uint)AID.RearLasersFirst, 208, 0, new(100f, 0f, 92f));
        TopEffectSync(f, 403.5, (uint)AID.BeyondStrength, 207, 0, f.Center);
        TopEffectSync(f, 408.0, (uint)AID.HelloNearWorld, 200, 100, f.Center);
        TopEffectSync(f, 409.0, (uint)AID.HelloNearWorldJump, 200, 101, f.Center);
        TopEffectSync(f, 410.0, (uint)AID.HelloNearWorldJump, 200, 102, f.Center);
        f.Change(11, a => a with { Targetable = true });
        f.Frame(413.0);

        // SolarRay3 -> RunMiOmega -> SolarRay4 -> BlindFaith
        f.Change(11, a => a with { Cast = TopSpell((uint)AID.P5SolarRayF, 417.1, 5.0f, target: 100) });
        f.Frame(417.1);
        f.Change(11, a => a with { Cast = null });
        TopEffectSync(f, 422.1, (uint)AID.P5SolarRayF, 11, 100, f.Center);
        TopEffectSync(f, 425.3, (uint)AID.P5SolarRayFSecond, 11, 101, f.Center);
        f.Change(11, a => a with { Cast = TopSpell((uint)AID.RunMiOmegaVersion, 433.8, 5.0f) });
        f.Frame(433.8);
        f.Change(11, a => a with { Cast = null });
        f.Frame(439.0);
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.HelloNearWorld, 0, 0, START.AddSeconds(472)), new ReplayStatus((uint)SID.InLine1, 0, 0, START.AddSeconds(472))] });
        f.Change(101, a => a with { Statuses = [new ReplayStatus((uint)SID.HelloDistantWorld, 0, 0, START.AddSeconds(472)), new ReplayStatus((uint)SID.InLine1, 0, 0, START.AddSeconds(472))] });
        f.Change(104, a => a with { Statuses = [new ReplayStatus((uint)SID.HelloDistantWorld, 0, 0, START.AddSeconds(485)), new ReplayStatus((uint)SID.InLine2, 0, 0, START.AddSeconds(485))] });
        f.Change(105, a => a with { Statuses = [new ReplayStatus((uint)SID.HelloNearWorld, 0, 0, START.AddSeconds(485)), new ReplayStatus((uint)SID.InLine2, 0, 0, START.AddSeconds(485))] });
        f.Actors.Add(Cll1Fixture.Actor(218, (uint)OID.OmegaMP5, new(100f, 0f, 92f)) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(219, (uint)OID.OmegaFP5, new(100f, 0f, 108f)) with { Targetable = false });
        f.Frame(442.0);
        TopPate(f, 444.1, 218, 0x1E43);
        TopPate(f, 444.2, 219, 0x1E43);
        TopPate(f, 448.1, 218, 0x1E43);
        TopPate(f, 448.2, 219, 0x1E43);
        TopEffectSync(f, 457.2, (uint)AID.BeyondStrength, 218, 0, f.Center);
        TopEffectSync(f, 457.3, (uint)AID.BeyondStrength, 219, 0, f.Center);
        TopEffectSync(f, 461.2, (uint)AID.BeyondStrength, 218, 0, f.Center);
        TopEffectSync(f, 461.3, (uint)AID.BeyondStrength, 219, 0, f.Center);
        f.Change(11, a => a with { Targetable = false });
        f.Frame(464.5);
        f.Change(207, a => a with { Cast = TopSpell((uint)AID.DeltaOversampledWaveCannonR, 464.7, 8.0f) });
        f.Frame(464.7);
        f.Change(207, a => a with { Cast = null });
        TopEffectSync(f, 474.3, (uint)AID.HelloNearWorld, 200, 100, f.Center);
        TopEffectSync(f, 475.3, (uint)AID.HelloNearWorldJump, 200, 101, f.Center);
        TopEffectSync(f, 476.3, (uint)AID.HelloNearWorldJump, 200, 102, f.Center);
        TopTether(f, 478.4, 100, TetherID.Blaster, 206);
        TopEffectSync(f, 490.6, (uint)AID.OmegaBlasterAOE, 200, 100, f.Center);
        TopEffectSync(f, 492.3, (uint)AID.HelloNearWorld, 200, 100, f.Center);
        TopEffectSync(f, 493.3, (uint)AID.HelloNearWorldJump, 200, 101, f.Center);
        TopEffectSync(f, 494.3, (uint)AID.HelloNearWorldJump, 200, 102, f.Center);
        f.Change(11, a => a with { Targetable = true });
        f.Frame(497.0);
        f.Change(11, a => a with { Cast = TopSpell((uint)AID.P5SolarRayF, 501.1, 5.0f, target: 100) });
        f.Frame(501.1);
        f.Change(11, a => a with { Cast = null });
        TopEffectSync(f, 506.1, (uint)AID.P5SolarRayF, 11, 100, f.Center);
        TopEffectSync(f, 509.3, (uint)AID.P5SolarRayFSecond, 11, 101, f.Center);
        f.Change(11, a => a with { Cast = TopSpell((uint)AID.BlindFaith, 518.2, 10.0f) });
        f.Frame(518.2);
        f.Change(11, a => a with { Cast = null });
        f.Change(200, a => a with { Cast = TopSpell((uint)AID.BlindFaithSuccess, 520.0, 1.2f) });
        f.Frame(520.0);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 5, "TOP transitions P5 -> P6 on BlindFaithSuccess cast");

        // P6 Alpha: CosmoMemory -> FlashGale -> CosmoArrow+CosmoDive -> FlashGale -> UnlimitedWaveCannon -> FlashGale -> CosmoArrowWaveCannon -> FlashGale -> UnlimitedWaveCannonCosmoDive -> FlashGale -> CosmoMeteor
        f.Actors.Add(Cll1Fixture.Actor(12, (uint)OID.BossP6, f.Center) with { Targetable = true, TargetId = 100, HitboxRadius = 13f });
        f.Frame(576.0);
        f.Change(12, a => a with { Cast = TopSpell((uint)AID.P6CosmoMemory, 583.2, 6.0f) });
        f.Frame(583.2);
        f.Change(12, a => a with { Cast = null });
        f.Frame(589.2);
        for (var fg = 0; fg < 4; ++fg) TopEffectSync(f, 594.0 + fg * 1.5, (uint)AID.FlashGale, 200, (ulong)(100 + fg % 2), f.Center);
        f.Change(12, a => a with { Cast = TopSpell((uint)AID.CosmoArrow, 600.0, 6.0f) });
        f.Frame(600.0);
        f.Change(12, a => a with { Cast = null });
        f.Frame(606.0);
        f.Actors.Add(Cll1Fixture.Actor(250, (uint)OID.Helper, new(100f, 0f, 100f)) with { Rotation = 0f, Cast = TopSpell((uint)AID.CosmoArrowFirst, 606.5, 8.0f, f.Center, 0f) });
        f.Frame(606.5);
        f.Change(250, a => a with { Cast = null });
        TopEffectSync(f, 614.0, (uint)AID.CosmoArrowFirst, 250, 0, f.Center);
        for (var k = 0; k < 40; ++k) TopEffectSync(f, 614.2 + k * 0.04, (uint)AID.CosmoArrowRest, 250, 0, new(107.5f, 0f, 100f));
        f.Change(12, a => a with { Cast = TopSpell((uint)AID.CosmoDive, 617.0, 5.6f) });
        f.Frame(617.0);
        f.Change(12, a => a with { Cast = null });
        f.Frame(622.6);
        TopEffectSync(f, 625.1, (uint)AID.CosmoDiveTankbuster, 200, 100, f.Center);
        for (var fg = 0; fg < 4; ++fg) TopEffectSync(f, 630.0 + fg * 1.5, (uint)AID.FlashGale, 200, (ulong)(100 + fg % 2), f.Center);
        f.Change(12, a => a with { Cast = TopSpell((uint)AID.UnlimitedWaveCannon, 636.0, 5.0f) });
        f.Frame(636.0);
        f.Change(12, a => a with { Cast = null });
        f.Frame(641.0);
        f.Actors.Add(Cll1Fixture.Actor(251, (uint)OID.Helper, new(84f, 0f, 100f)) with { Rotation = MathF.PI * 0.5f, Cast = TopSpell((uint)AID.P6WaveCannonExaflareFirst, 641.5, 12.0f, new(84f, 0f, 100f), MathF.PI * 0.5f) });
        f.Actors.Add(Cll1Fixture.Actor(252, (uint)OID.Helper, new(106f, 0f, 100f)) with { Cast = TopSpell((uint)AID.P6WaveCannonPuddle, 642.0, 3.0f, new(106f, 0f, 100f)) });
        f.Frame(642.0);
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "P6WaveCannonExaflare"),
            "TOP P6WaveCannonExaflare shows imminent and future AOEs");
        f.Change(251, a => a with { Cast = null });
        f.Change(252, a => a with { Cast = null });
        TopEffectSync(f, 653.0, (uint)AID.P6WaveCannonExaflareFirst, 251, 0, new(84f, 0f, 100f));
        f.Change(12, a => a with { Cast = TopSpell((uint)AID.P6WaveCannonProtean, 655.0, 10.9f) });
        f.Frame(655.0);
        for (var p = 0; p < 5; ++p) TopEffectSync(f, 658.0 + p * 0.5, (uint)AID.P6WaveCannonProteanAOE, 200, (ulong)(100 + p), f.Center, (ulong)(100 + p));
        f.Change(12, a => a with { Cast = null });
        f.Frame(665.9);
        TopEffectSync(f, 666.3, (uint)AID.P6WaveCannonWildCharge, 12, 104, f.Center);
    }

    private static void TopColdAndResetTest()
    {
        using var f = TopFixture(combat: false);
        f.Change(1, a => a with { InCombat = true, Cast = TopSpell((uint)AID.ProgramLoop, 0.0, 4.0f) });
        f.Frame(1.0);
        Check(f.Native.Active && f.Native.ActiveRules.Any(r => r.Component == "P1ProgramLoop"),
            "TOP cold activation enters P1ProgramLoop");

        f.Frame(2.0, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u, 0));
        Check(!f.Native.Active && !f.Native.Completed, "TOP Director 0x40000005u resets encounter");

        f.Frame(2.2, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u, 0));
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Actors.Add(Cll1Fixture.Actor(60, (uint)OID.Boss, new(100f, 0f, 88f)) with { InCombat = true, Targetable = true, HitboxRadius = 12.006f });
        f.Frame(2.5);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 0 && !f.Native.Completed, "TOP re-pulls cleanly after Director reset");
        f.Actors.RemoveAll(a => a.Id == 90);
        f.Change(60, a => a with { Targetable = false });
        f.Frame(3.5);
        Check(!f.Native.Active && f.Native.Completed, "TOP completes cleanly when OpticalUnit is destroyed");
    }
}
