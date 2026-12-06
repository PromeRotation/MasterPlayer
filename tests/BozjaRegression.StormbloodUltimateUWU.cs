using System.Numerics;
using BossMod;
using BossMod.Stormblood.Ultimate.UWU;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunStormbloodUltimateUWU(Action<string, Action> run)
    {
        run("StormbloodUltimateUWU Lumina CFC BNpcName Action ExtraCastTime and arena grid parity", UwuClientAndGridTest);
        run("StormbloodUltimateUWU P1 Garuda to P2 Ifrit to P3 Titan differential parity", UwuP1ToP3Test);
        run("StormbloodUltimateUWU P4 Lahabrea Ultima Predation Annihilation P5 Suppression and 3 Roulette forks parity", UwuP4P5ForksTest);
        run("StormbloodUltimateUWU cold activation wipe reset and Ultima death completion", UwuColdAndResetTest);
    }

    private static CastrumFixture UwuFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: StormbloodUltimateCatalog.UWU)
        {
            ContentFinderOverride = 539,
        };
        f.Change(1, a => a with { Position = f.Center, HitboxRadius = 1.7f });
        uint[] jobs = [19u, 21u, 24u, 28u, 20u, 22u, 23u, 25u];
        for (var i = 0; i < 8; ++i)
        {
            var id = (ulong)(100 + i);
            var angle = i * (2f * MathF.PI / 8f);
            var pos = f.Center + new Vector3(10f * MathF.Sin(angle), 0f, 10f * MathF.Cos(angle));
            f.Change(id, a => a with { Position = pos, HitboxRadius = 0.5f, ClassJob = jobs[i] });
        }
        return f;
    }

    private static ReplayCast UwuSpell(uint action, double at, float total, Vector3? origin = null, float rot = 0f, ulong target = 0, bool isSpell = true)
        => new(action, target, origin ?? StormbloodUltimateCatalog.UWUCenter, rot,
            START.AddSeconds(at), START.AddSeconds(at + total), false, false)
        {
            IsSpell = isSpell,
            TotalTime = total,
        };

    private static void UwuIcon(CastrumFixture f, double at, ulong actorId, IconID icon)
        => f.Frame(at, packet: new MechanicEventIcon((uint)icon, actorId, actorId),
            native: () => f.Region.Icon(actorId, (uint)icon, actorId));

    private static void UwuPate(CastrumFixture f, double at, ulong actorId, ushort pate)
        => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actorId, pate),
            native: () => f.Region.PlayActionTimeline(actorId, pate));

    private static void UwuTether(CastrumFixture f, double at, ulong src, TetherID tether, ulong tgt)
        => f.Frame(at, packet: new MechanicEventTether(src, (uint)tether, tgt),
            native: () => f.Region.Tether(src, (uint)tether, tgt));

    private static void UwuEffectSync(CastrumFixture f, double at, uint aid, ulong source, ulong target, Vector3 pos)
    {
        f.Frame(at, compare: false,
            packet: new MechanicEventActionEffect(source, 1, aid, target, (uint)at, pos, 0, 0, 0, []),
            native: () => f.Region.Effect(source, aid, target, pos, (uint)at));
        f.Frame(at + 0.05);
    }

    private static void UwuClientAndGridTest()
    {
        Initialize();

        var cfc539 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(539);
        Check(cfc539.HasValue && cfc539.Value.TerritoryType.RowId == 777u,
            $"Lumina CFC 539 -> T{cfc539?.TerritoryType.RowId} (expected 777)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(1644)?.Singular.ToString() == "迦楼罗", "BNpcName 1644 = 迦楼罗");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(1185)?.Singular.ToString() == "伊弗利特", "BNpcName 1185 = 伊弗利特");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(1801)?.Singular.ToString() == "泰坦", "BNpcName 1801 = 泰坦");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(2143)?.Singular.ToString() == "拉哈布雷亚", "BNpcName 2143 = 拉哈布雷亚");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(2137)?.Singular.ToString() == "究极神兵", "BNpcName 2137 = 究极神兵");

        var extraMismatches = new List<string>();
        foreach (var aid in Enum.GetValues<AID>().Select(a => (uint)a)
            .Concat(StormbloodUltimateCatalog.UWU.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"UWU Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (MathF.Abs(StormbloodUltimateCatalog.ExtraCastTime(aid) * 10f - extra) >= 0.01f)
                extraMismatches.Add($"{aid}:{extra}");
        }
        Check(extraMismatches.Count == 0, $"UWU ExtraCastTime mismatches: {string.Join(",", extraMismatches)}");

        using var f = UwuFixture();
        f.Frame(0);
        CheckGrid("Polygon20");

        // Advance to Titan Geocrush2 shrink R=16 -> R=12
        f.Change(1, a => a with { Hp = 1, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(2, 0x221Au, f.Center) with { Targetable = true, HitboxRadius = 5f });
        f.Frame(1);
        f.Change(2, a => a with { Hp = 1, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(3, 0x2217u, f.Center) with { Targetable = true, HitboxRadius = 4.55f });
        f.Frame(2);

        f.Change(3, a => a with { Cast = UwuSpell((uint)AID.Geocrush2, 3.0, 3.0f, new(100, 0, 86)) });
        f.Frame(3.0);
        CheckGrid("Circle16");
        f.Change(3, a => a with { Cast = null });
        UwuEffectSync(f, 6.0, (uint)AID.Geocrush2, 3, 0, new(100, 0, 86));

        f.Change(3, a => a with { Cast = UwuSpell((uint)AID.Geocrush2, 7.0, 3.0f, new(100, 0, 114)) });
        f.Frame(7.0);
        CheckGrid("Circle12");

        void CheckGrid(string label)
        {
            for (var x = 78f; x <= 122f; x += 1.37f)
                for (var z = 78f; z <= 122f; z += 1.41f)
                    Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"UWU {label} InBounds mismatch at ({x:F2},{z:F2})");
        }
    }

    private static void UwuP1ToP3Test()
    {
        using var f = UwuFixture();
        f.Frame(0);

        // P1: Slipstream + MistralSongBoss (Icon 16)
        UwuIcon(f, 4.0, 104, IconID.MistralSong);
        f.Change(1, a => a with { Cast = UwuSpell((uint)AID.Slipstream, 5.2, 2.5f) });
        f.Frame(5.2);
        f.Change(1, a => a with { Cast = null });
        f.Frame(7.7);
        UwuEffectSync(f, 10.4, (uint)AID.MistralSongBoss, 1, 104, f.Center);

        // P1Adds1: Plumes + Shield + Downburst
        f.Actors.Add(Cll1Fixture.Actor(10, (uint)OID.SpinyPlume, new(92, 0, 100)) with { Targetable = true });
        f.Actors.Add(Cll1Fixture.Actor(11, (uint)OID.SpinyShield, new(92, 0, 100)) with { Targetable = false });
        f.Frame(18.9);
        f.Change(1, a => a with { Cast = UwuSpell((uint)AID.Slipstream, 20.7, 2.5f) });
        f.Frame(20.7);
        f.Change(1, a => a with { Cast = null });
        f.Frame(23.2);
        UwuEffectSync(f, 26.7, (uint)AID.Downburst, 1, 100, f.Center);

        // FeatherRain PATE 0x1E3A + Cast 11085 + AerialBlast
        f.Change(1, a => a with { Targetable = false });
        f.Frame(34.0);
        UwuPate(f, 35.6, 1, 0x1E3A);
        f.Actors.Add(Cll1Fixture.Actor(22, (uint)OID.Helper, new(100, 0, 90)) with { Cast = UwuSpell((uint)AID.FeatherRain, 36.6, 1.0f, new(100, 0, 90)) });
        f.Frame(36.6);
        f.Change(22, a => a with { Cast = null });
        UwuEffectSync(f, 37.6, (uint)AID.FeatherRain, 22, 0, new(100, 0, 90));
        f.Change(1, a => a with { Targetable = true });
        f.Frame(39.3);

        // MistralSongAdds + EyeOfTheStorm + WickedWheel (Awakened Tornado check via P1Awakened)
        f.Actors.Add(Cll1Fixture.Actor(12, (uint)OID.GarudaSister, new(100, 0, 82)) with { Targetable = true });
        f.Actors.Add(Cll1Fixture.Actor(13, (uint)OID.GarudaSister, new(100, 0, 118)) with { Targetable = true });
        UwuIcon(f, 40.5, 105, IconID.MistralSong);
        UwuIcon(f, 40.6, 106, IconID.MistralSong);
        f.Change(1, a => a with { Statuses = [new ReplayStatus((uint)SID.Woken, 0, 0, START.AddSeconds(120))], Cast = UwuSpell((uint)AID.WickedWheel, 41.0, 3.0f) });
        f.Frame(41.0);
        f.Change(1, a => a with { Cast = null });
        UwuEffectSync(f, 44.0, (uint)AID.WickedWheel, 1, 0, f.Center);
        f.Frame(45.0);
        UwuEffectSync(f, 46.1, (uint)AID.WickedTornado, 1, 0, f.Center);

        // Mesohigh tether on sister 12 -> player 101
        UwuTether(f, 48.0, 12, TetherID.Mesohigh, 101);
        f.Frame(49.0);

        // Transition P1 -> P2 (Garuda HP=1, !Targetable)
        f.Change(1, a => a with { Hp = 1, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(2, (uint)OID.Ifrit, new(100, 0, 80)) with { Targetable = false, HitboxRadius = 5f, Rotation = 0f });
        f.Frame(52.0);
        UwuPate(f, 56.2, 2, 0x1E43);
        f.Change(2, a => a with { Targetable = true, Statuses = [new ReplayStatus((uint)SID.Woken, 0, 0, START.AddSeconds(120))] });
        f.Frame(56.5);
        f.Change(2, a => a with { Cast = UwuSpell((uint)AID.CrimsonCyclone, 57.0, 3.0f, new(100, 0, 80), 0f) });
        f.Frame(57.0);
        f.Change(2, a => a with { Cast = null });
        f.Frame(60.0); // spawns Awakened cross predicted rects
        UwuEffectSync(f, 60.1, (uint)AID.CrimsonCyclone, 2, 0, new(100, 0, 80));
        UwuEffectSync(f, 62.2, (uint)AID.CrimsonCycloneCross, 2, 0, f.Center);

        // Nails + InfernalFetters + SearingWind (including dead target retention) + Eruption + FlamingCrush
        f.Actors.Add(Cll1Fixture.Actor(30, (uint)OID.InfernalNail, new(95, 0, 95)) with { Targetable = true });
        f.Change(102, a => a with { Statuses = [new ReplayStatus((uint)SID.InfernalFetters, 2, 2, START.AddSeconds(90))] });
        f.Change(105, a => a with { Statuses = [new ReplayStatus((uint)SID.InfernalFetters, 2, 2, START.AddSeconds(90))] });
        f.Change(2, a => a with { Cast = UwuSpell((uint)AID.InfernoHowl, 64.0, 2.0f, target: 102) });
        f.Frame(64.0);
        f.Change(2, a => a with { Statuses = a.Statuses, Cast = null });
        f.Change(102, a => a with { Dead = true, Statuses = [new ReplayStatus((uint)SID.SearingWind, 0, 2, START.AddSeconds(90))] });
        f.Frame(66.5); // SearingWind with includeDeadTargets = true!

        f.Change(2, a => a with { Cast = UwuSpell((uint)AID.Eruption, 68.0, 2.5f) });
        f.Frame(68.0);
        f.Actors.Add(Cll1Fixture.Actor(21, (uint)OID.Helper, new(100, 0, 110)) with { Cast = UwuSpell((uint)AID.EruptionAOE, 68.5, 3.0f, new(100, 0, 110)) });
        f.Frame(68.5);
        UwuIcon(f, 70.0, 103, IconID.FlamingCrush);
        UwuEffectSync(f, 71.0, (uint)AID.FlamingCrush, 2, 103, f.Center);

        // Transition P2 -> P3 Titan (Ifrit HP=1, !Targetable)
        f.Change(2, a => a with { Hp = 1, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(3, (uint)OID.Titan, f.Center) with { Targetable = true, HitboxRadius = 4.55f });
        f.Frame(75.0);

        // Geocrush1 -> Upheaval (ignoreImmunes: true!) -> Burst bombs -> Gaols -> Landslide Awakened
        f.Change(100, a => a with { Statuses = [new ReplayStatus(160u, 0, 0, START.AddSeconds(120))] }); // Surecast does NOT block Upheaval!
        f.Change(3, a => a with { Cast = UwuSpell((uint)AID.Upheaval, 76.0, 4.0f) });
        f.Actors.Add(Cll1Fixture.Actor(40, (uint)OID.BombBoulder, new(95, 0, 95)) with { Targetable = false });
        f.Frame(76.0);
        f.Frame(78.0);
        f.Change(3, a => a with { Cast = null });
        UwuEffectSync(f, 80.1, (uint)AID.RockThrowBoss, 3, 104, f.Center);
        f.Change(104, a => a with { Statuses = [new ReplayStatus((uint)SID.Fetters, 0, 3, START.AddSeconds(100))] });
        f.Frame(82.0);
        UwuEffectSync(f, 83.0, (uint)AID.FreefireGaol, 3, 0, new(100, 0, 100));

        f.Change(3, a => a with { Cast = UwuSpell((uint)AID.LandslideBossAwakened, 85.0, 2.2f, rot: 0.5f) });
        f.Frame(85.0);
        f.Change(3, a => a with { Cast = null });
        f.Frame(87.2);
    }

    private static void UwuP4P5ForksTest()
    {
        foreach (var (forkAid, branchName) in new[]
        {
            (AID.PrepareGaruda, "Garuda"),
            (AID.PrepareIfrit, "Ifrit"),
            (AID.PrepareTitan, "Titan"),
        })
        {
            using var f = UwuFixture();
            f.Frame(0);

            // Fast-forward P1->P2->P3->P4 (Lahabrea + Ultima)
            f.Change(1, a => a with { Hp = 1, Targetable = false });
            f.Actors.Add(Cll1Fixture.Actor(2, (uint)OID.Ifrit, new(100, 0, 118)) with { Targetable = true, Rotation = 0f, HitboxRadius = 5f });
            f.Frame(1.0);
            f.Change(2, a => a with { Hp = 1, Targetable = false });
            f.Actors.Add(Cll1Fixture.Actor(3, (uint)OID.Titan, new(86, 0, 86)) with { Targetable = true, Rotation = 0.8f, HitboxRadius = 4.55f });
            f.Frame(2.0);
            f.Change(3, a => a with { Hp = 1, Targetable = false });
            f.Actors.Add(Cll1Fixture.Actor(4, (uint)OID.Lahabrea, new(100, 0, 90)) with { Targetable = false, HitboxRadius = 0.5f });
            f.Actors.Add(Cll1Fixture.Actor(5, (uint)OID.UltimaWeapon, new(112, 0, 100)) with { Targetable = false, HitboxRadius = 6f });
            f.Actors.Add(Cll1Fixture.Actor(22, (uint)OID.Helper, new(100, 0, 100)) with { HitboxRadius = 0.5f });
            f.Frame(3.0);

            // P4Lahabrea: Freefire PATE 0x0449 -> MagitekBits -> Blight -> Ultima LB
            UwuPate(f, 12.1, 22, 0x0449);
            UwuEffectSync(f, 13.0, (uint)AID.FreefireIntermission, 22, 0, f.Center);
            f.Actors.Add(Cll1Fixture.Actor(50, (uint)OID.MagitekBit, new(90, 0, 90)) with { Targetable = true });
            f.Frame(15.2);
            UwuEffectSync(f, 26.7, (uint)AID.Blight, 4, 0, f.Center);
            f.Change(4, a => a with { Targetable = true });
            f.Frame(35.8);
            f.Change(5, a => a with { Targetable = true, Cast = UwuSpell((uint)AID.Ultima, 53.8, 5.0f) });
            f.Frame(53.8);
            f.Change(5, a => a with { Cast = null });
            f.Frame(58.8);

            // P4BeforePredation: ViscousAetheroplasm Apply/Resolve + HomingLasers
            UwuEffectSync(f, 65.0, (uint)AID.ViscousAetheroplasmApply, 5, 100, f.Center);
            f.Change(5, a => a with { Cast = UwuSpell((uint)AID.HomingLasers, 66.0, 3.0f, target: 101) });
            f.Frame(66.0);
            f.Change(5, a => a with { Cast = null });
            UwuEffectSync(f, 69.0, (uint)AID.HomingLasers, 5, 101, f.Center);
            UwuEffectSync(f, 70.0, (uint)AID.ViscousAetheroplasmResolve, 22, 0, f.Center);

            // P4Predation: ArcList 2-step solver + CeruleumVent + P4Landslide + P4WickedWheel + P4CrimsonCyclone
            f.Change(5, a => a with { Cast = UwuSpell((uint)AID.UltimatePredation, 74.0, 3.0f) });
            f.Frame(74.0);
            f.Change(5, a => a with { Targetable = false, Cast = null });
            f.Change(1, a => a with { Position = new(86, 0, 114) });
            f.Frame(81.4);
            UwuPate(f, 83.6, 5, 0x1E43);
            UwuPate(f, 83.7, 3, 0x1E43);
            UwuPate(f, 83.8, 2, 0x1E43);
            UwuPate(f, 83.9, 1, 0x1E43);
            f.Change(2, a => a with { Cast = UwuSpell((uint)AID.CrimsonCyclone, 91.5, 0.2f, new(100, 0, 118)) });
            f.Frame(91.5);
            f.Change(2, a => a with { Cast = null });
            UwuEffectSync(f, 91.7, (uint)AID.CrimsonCyclone, 2, 0, f.Center);
            UwuEffectSync(f, 93.8, (uint)AID.CrimsonCycloneCross, 2, 0, f.Center);

            // Transition P4 -> P5 via Ultima casting UltimateSuppression (11597)
            f.Change(5, a => a with { Targetable = true, Cast = UwuSpell((uint)AID.UltimateSuppression, 98.0, 3.0f) });
            f.Frame(98.0);
            f.Change(5, a => a with { Cast = null });
            f.Frame(101.0);
            f.Change(5, a => a with { Cast = UwuSpell((uint)AID.AethericBoom, 110.0, 4.0f) });
            f.Frame(110.0);
            f.Change(5, a => a with { Cast = null });
            f.Frame(114.0);

            // Triple Aetheroplasm + Primal Roulette fork
            f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.ViscousAetheroplasm, 0, 5, START.AddSeconds(145))] });
            f.Change(101, a => a with { Statuses = [new ReplayStatus((uint)SID.ViscousAetheroplasm, 0, 5, START.AddSeconds(152))] });
            f.Change(5, a => a with { Cast = UwuSpell((uint)forkAid, 137.3, 2.0f) });
            f.Frame(137.3);
            f.Change(5, a => a with { Cast = null });
            UwuEffectSync(f, 138.0, (uint)AID.ViscousAetheroplasmResolve, 22, 100, f.Center);
            f.Frame(140.0);

            Check(f.Native.StormbloodUltimatePhase == 4 && f.Native.StormbloodUltimateTimeline?.Running == true,
                $"UWU fork {branchName} must stay active in Phase 4");
        }
    }

    private static void UwuColdAndResetTest()
    {
        using var f = UwuFixture(combat: false);
        f.Change(1, a => a with { InCombat = true, Cast = UwuSpell((uint)AID.Slipstream, 0.0, 2.5f) });
        f.Frame(1.0);
        Check(f.Native.Active && f.Native.Visible(f.NativeViewer).Any(), "UWU cold activation mid-Slipstream shows AOE");

        f.Frame(2.0, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u, 0));
        Check(!f.Native.Active && !f.Native.Completed, "UWU Director 0x40000005u resets encounter");

        // Recommence (0x40000011u) + fresh Garuda pull -> P4 -> P5 Ultima death completes encounter
        f.Frame(2.2, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u, 0));
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Actors.Add(Cll1Fixture.Actor(60, (uint)OID.Garuda, f.Center) with { InCombat = true, Hp = 1, Targetable = true, HitboxRadius = 1.7f });
        f.Frame(2.5);
        f.Change(60, a => a with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(2, (uint)OID.Ifrit, f.Center) with { Targetable = true, Hp = 1 });
        f.Frame(3.0);
        f.Change(2, a => a with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(3, (uint)OID.Titan, f.Center) with { Targetable = true, Hp = 1 });
        f.Frame(4.0);
        f.Change(3, a => a with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(5, (uint)OID.UltimaWeapon, f.Center) with { Targetable = true, Cast = UwuSpell((uint)AID.UltimateSuppression, 5.0, 3.0f) });
        f.Frame(5.0);
        f.Change(5, a => a with { Dead = true, Targetable = false, Cast = null });
        f.Frame(6.0);
        Check(!f.Native.Active && f.Native.Completed, "UWU completed cleanly on P5 Ultima death");
    }
}
