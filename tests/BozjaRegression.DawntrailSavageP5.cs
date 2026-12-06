using System.Numerics;
using BossMod;
using BossMod.Dawntrail.Savage.M10STheXtremes;
using BossMod.Dawntrail.Savage.M11STheTyrant;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDawntrailSavageP5(Action<string, Action> run)
    {
        run("DawntrailSavageP5 Lumina CFC BNpcName Action ExtraCastTime and Arena Bounds parity", DawntrailSavageP5Client);
        run("DawntrailSavageP5 M10S TheXtremes FlameFloater InsaneAir Snaking DeepAerial SplitArena parity", M10STheXtremesFullTest);
        run("DawntrailSavageP5 M11S TheTyrant AssaultEvolved Comets LoS SplitArena Meteorain Ecliptic parity", M11STheTyrantFullTest);
    }

    private static void DawntrailSavageP5Client()
    {
        Initialize();

        var cfc1071 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1071);
        Check(cfc1071.HasValue && cfc1071.Value.TerritoryType.RowId == 1323, "Lumina CFC 1071 -> T1323 (M10STheXtremes)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(14370) is { } n10 && !string.IsNullOrEmpty(n10.Singular.ToString()), "Lumina BNpcName 14370 M10STheXtremes");

        var cfc1073 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1073);
        Check(cfc1073.HasValue && cfc1073.Value.TerritoryType.RowId == 1325, "Lumina CFC 1073 -> T1325 (M11STheTyrant)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(14305) is { } n11 && !string.IsNullOrEmpty(n11.Singular.ToString()), "Lumina BNpcName 14305 M11STheTyrant");

        var extraMismatches = new List<string>();
        foreach (var aid in Enum.GetValues<BossMod.Dawntrail.Savage.M10STheXtremes.AID>().Select(a => (uint)a)
            .Concat(DawntrailSavageCatalog.M10STheXtremes.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"M10S Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (MathF.Abs(DawntrailSavageCatalog.ExtraCastTime(aid) * 10f - extra) >= 0.01f)
            {
                Console.WriteLine($"EXTRA M10S [{aid}] = {extra}");
                extraMismatches.Add($"M10S:{aid}={extra}");
            }
        }
        foreach (var aid in Enum.GetValues<BossMod.Dawntrail.Savage.M11STheTyrant.AID>().Select(a => (uint)a)
            .Concat(DawntrailSavageCatalog.M11STheTyrant.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"M11S Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (MathF.Abs(DawntrailSavageCatalog.ExtraCastTime(aid) * 10f - extra) >= 0.01f)
            {
                Console.WriteLine($"EXTRA M11S [{aid}] = {extra}");
                extraMismatches.Add($"M11S:{aid}={extra}");
            }
        }
        Check(extraMismatches.Count == 0, $"ExtraCastTime mismatches: {string.Join(", ", extraMismatches)}");

        // M10S arena bounds parity
        using (var f10 = DtSavFixture(DawntrailSavageCatalog.M10STheXtremes))
        {
            f10.Frame(0);
            for (var x = 78f; x <= 122f; x += 2.3f)
                for (var z = 78f; z <= 122f; z += 2.3f)
                    Check(f10.Source!.Arena.InBounds(new(x, z)) == f10.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M10S Square InBounds mismatch at ({x:F1},{z:F1})");

            f10.Source!.Arena.Bounds = new ArenaBoundsCircle(20f);
            f10.Native.M04SSetArena(DawntrailSavageCatalog.M10SCircleArena, DawntrailSavageCatalog.Center, 20f);
            for (var x = 78f; x <= 122f; x += 2.3f)
                for (var z = 78f; z <= 122f; z += 2.3f)
                    Check(f10.Source.Arena.InBounds(new(x, z)) == f10.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M10S Circle InBounds mismatch at ({x:F1},{z:F1})");
        }

        // M11S arena bounds parity
        using (var f11 = DtSavFixture(DawntrailSavageCatalog.M11STheTyrant))
        {
            f11.Frame(0);
            var acType = typeof(M11STheTyrant).Assembly.GetType("BossMod.Dawntrail.Savage.M11STheTyrant.ArenaChanges", throwOnError: true)!;
            T Field<T>(string n) => (T)acType.GetField(n, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)!.GetValue(null)!;
            var splitArena = Field<ArenaBounds>("SplitArena");
            var eastOnly = Field<ArenaBounds>("EastOnly");
            var westOnly = Field<ArenaBounds>("WestOnly");
            var initBounds = Field<ArenaBounds>("InitialBounds");
            var arenaCenter = Field<WPos>("ArenaCenter");
            var eastCenter = Field<WPos>("EastArenaCenter");
            var westCenter = Field<WPos>("WestArenaCenter");
            Check(MathF.Abs(splitArena.Radius - DawntrailSavageCatalog.M11SSplitRadius) < 0.01f,
                $"M11S SplitRadius src={splitArena.Radius:R} nat={DawntrailSavageCatalog.M11SSplitRadius:R}");
            var checks = new (ArenaBounds Bounds, WPos Center, MasterPlayer.Spatial.Geometry.IGeometryShape NativeShape, Vector3 NativeCenter, float Radius, string Name)[]
            {
                (initBounds, arenaCenter, DawntrailSavageCatalog.M11SDefaultArena, DawntrailSavageCatalog.Center, 20f, "Initial"),
                (splitArena, arenaCenter, DawntrailSavageCatalog.M11SSplitArena, DawntrailSavageCatalog.Center, DawntrailSavageCatalog.M11SSplitRadius, "SplitArena"),
                (eastOnly, eastCenter, DawntrailSavageCatalog.M11SEastArena, DawntrailSavageCatalog.M11SEastCenter, 20f, "EastOnly"),
                (westOnly, westCenter, DawntrailSavageCatalog.M11SWestArena, DawntrailSavageCatalog.M11SWestCenter, 20f, "WestOnly"),
            };
            foreach (var (bounds, sc, ns, nc, r, name) in checks)
            {
                f11.Source!.Arena.Bounds = bounds;
                f11.Source.Arena.Center = sc;
                f11.Native.M04SSetArena(ns, nc, r);
                Check(f11.Source.Arena.Bounds.Radius == f11.Native.SampleRadius,
                    $"M11S {name} Radius src={f11.Source.Arena.Bounds.Radius:R} nat={f11.Native.SampleRadius:R}");
                for (var x = 73f; x <= 127f; x += 2.3f)
                    for (var z = 78f; z <= 122f; z += 2.3f)
                        Check(f11.Source.Arena.InBounds(new(x, z)) == f11.Native.Arena.Contains(new(x, 0f, z), 0f),
                            $"M11S {name} InBounds mismatch at ({x:F1},{z:F1})");
            }
        }
    }

    private static void M10STheXtremesFullTest()
    {
        using var f = DtSavFixture(DawntrailSavageCatalog.M10STheXtremes);
        f.Change(100, a => a with { Position = new Vector3(95f, 0f, 108f), ClassJob = 19u }); // Viewer Tank
        f.Change(101, a => a with { Position = new Vector3(90f, 0f, 104f), ClassJob = 24u }); // Healer 1
        f.Change(102, a => a with { Position = new Vector3(110f, 0f, 104f), ClassJob = 21u }); // Tank 2
        f.Change(103, a => a with { Position = new Vector3(105f, 0f, 92f), ClassJob = 28u }); // Healer 2
        f.Change(104, a => a with { Position = new Vector3(100f, 0f, 88f), ClassJob = 31u }); // DPS
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center)); // Helper
        f.Actors.Add(Cll1Fixture.Actor(202, 0x4B58u, new(112f, 0f, 100f)) with { Targetable = false }); // DeepBlue
        f.Actors.Add(Cll1Fixture.Actor(203, 0x4BDFu, f.Center)); // TheXtremes
        f.Actors.Add(Cll1Fixture.Actor(204, 0x4B5Au, f.Center)); // SickSwell
        f.Actors.Add(Cll1Fixture.Actor(205, 0x4B59u, new(92f, 0f, 92f))); // XtremeAether
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M10S active");

        void Eff(double at, uint aid, ulong caster, ulong target = 100, params ulong[] targets)
            => f.EffectAt(at, aid, caster, target, default, targets.Length == 0 ? [target] : targets);
        void Status(double at, ulong actorId, uint sid, bool gain, ushort extra = 0, double dur = 20.0)
        {
            var s = new ReplayStatus(sid, extra, 1, START.AddSeconds(at + dur));
            f.Change(actorId, a => gain
                ? a with { Statuses = [.. a.Statuses, s] }
                : a with { Statuses = [.. a.Statuses.Where(x => x.Id != sid)] });
            f.Frame(at);
        }
        void Icon(double at, ulong actorId, uint icon, ulong target = 0)
            => f.Frame(at, packet: new MechanicEventIcon(icon, actorId, target == 0 ? actorId : target),
                native: () => f.Region.Icon(actorId, icon, target == 0 ? actorId : target));
        void Map(double at, byte index, uint state)
            => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));
        void Timeline(double at, ulong actorId, ushort tid)
            => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actorId, tid), native: () => f.Region.PlayActionTimeline(actorId, tid));

        // 1. RedHot: HotImpact -> FlameFloater -> AlleyOopInferno -> CutbackBlaze -> Pyrorotation -> DiversDareRed
        FbStart(f, 9.3, 1, 46518u, 5.0, target: 100);
        f.Frame(11.0, compare: true);
        FbFinish(f, 14.3, 1, 46518u);

        // FlameFloater statuses & casts + voidzones
        Status(19.0, 100, 3004u, true);
        Status(19.0, 101, 3005u, true);
        Status(19.0, 102, 3006u, true);
        Status(19.0, 103, 3451u, true);
        f.Frame(22.7, compare: true);
        Eff(30.0, 46523u, 1, 100);
        f.Actors.Add(Cll1Fixture.Actor(220, 0x1EBF30u, new(96f, 0f, 104f)) with { EventState = 0 });
        f.Frame(31.0, compare: true);
        Eff(33.0, 46524u, 1, 101);
        f.Actors.Add(Cll1Fixture.Actor(221, 0x1EBF30u, new(92f, 0f, 104f)) with { EventState = 0 });
        Eff(36.0, 46525u, 1, 102);
        f.Actors.Add(Cll1Fixture.Actor(222, 0x1EBF30u, new(108f, 0f, 104f)) with { EventState = 0 });
        Eff(39.7, 46526u, 1, 103);
        f.Frame(40.0, compare: true);

        // AlleyOopInferno
        FbStart(f, 47.9, 201, 46529u, 5.0, target: 100);
        f.Frame(49.0, compare: true);
        FbFinish(f, 52.9, 201, 46529u);

        // CutbackBlaze
        FbStart(f, 57.4, 1, 46537u, 5.0);
        f.Frame(58.0, compare: true);
        Eff(62.6, 46538u, 1);

        // Pyrorotation
        Icon(63.7, 101, 666u);
        f.Frame(65.0, compare: true);
        Eff(69.0, 46531u, 201, 101);
        Eff(71.0, 46531u, 201, 101);
        Eff(73.0, 46531u, 201, 101);

        // DiversDareRed + Red untargetable
        FbStart(f, 77.2, 1, 46520u, 5.0);
        f.Frame(79.0, compare: true);
        FbFinish(f, 82.3, 1, 46520u);
        f.Change(1, a => a with { Targetable = false });
        f.Frame(88.7, compare: true);

        // 2. DeepBlue
        f.Change(202, a => a with { Targetable = true });
        f.Frame(90.6, compare: true);
        Status(95.0, 202, 2056u, true, extra: 0x3ED);
        f.Frame(96.0, compare: true);
        f.Change(202, a => a with { Targetable = false });
        FbStart(f, 106.0, 201, 46542u, 7.0);
        FbStart(f, 106.0, 201, 46540u, 7.0);
        f.Frame(108.0, compare: true);
        FbFinish(f, 113.0, 201, 46542u);
        FbFinish(f, 113.0, 201, 46540u);
        Eff(117.6, 46544u, 201, 101);

        // AlleyOopWater + After
        FbStart(f, 121.0, 202, 46557u, 5.0);
        f.Frame(123.0, compare: true);
        DtSavP2EffectRot(f, 126.0, 46558u, 201, 16384, 100, 100);
        f.Frame(127.0, compare: true);
        Eff(128.5, 46559u, 201, 100);

        // DeepImpact + KB + DiversDareBlue
        FbStart(f, 131.5, 202, 46519u, 4.9);
        f.Frame(133.0, compare: true);
        FbFinish(f, 136.4, 202, 46519u);
        Eff(136.7, 44486u, 202, 102);
        FbStart(f, 138.6, 202, 46521u, 5.0);
        f.Frame(140.0, compare: true);
        FbFinish(f, 143.6, 202, 46521u);

        // 3. XtremeSpectacular
        f.Change(1, a => a with { Targetable = true });
        f.Frame(151.8, compare: true);
        f.Change(1, a => a with { Targetable = false });
        FbStart(f, 162.0, 203, 46500u, 7.4);
        f.Frame(164.0, compare: true);
        FbFinish(f, 169.4, 203, 46500u);
        Eff(169.5, 46500u, 203);
        Eff(173.7, 47050u, 203);

        // 4. InsaneAir1
        f.Change(1, a => a with { Targetable = true });
        f.Change(202, a => a with { Targetable = true });
        f.Frame(177.6, compare: true);
        FbStart(f, 188.9, 1, 47255u, 5.9);
        f.Frame(190.0, compare: true);
        Map(194.8, 0x0E, 0x00020001u); // Spread at (87, 87)
        Map(194.8, 0x12, 0x00200010u); // Stack at (100, 100)
        f.Frame(196.0, compare: true);
        Eff(205.0, 46577u, 201); // at (100,100) Wait: caster pos at ability pos
        f.Change(201, a => a with { Position = new(87f, 0f, 87f) });
        Eff(206.0, 46577u, 201);
        f.Change(201, a => a with { Position = f.Center });
        Eff(219.9, 46581u, 201);
        FbFinish(f, 220.0, 1, 47255u);
        FbStart(f, 224.6, 1, 46520u, 5.1);
        f.Frame(226.0, compare: true);
        FbFinish(f, 229.7, 1, 46520u);

        // 5. Snaking
        FbStart(f, 240.4, 1, 45953u, 5.0);
        f.Frame(242.0, compare: true);
        FbFinish(f, 245.5, 1, 45953u);
        Status(246.0, 100, 4974u, true); // Firesnaking
        Status(246.0, 101, 4975u, true); // Watersnaking
        Status(246.0, 103, 4975u, true); // Watersnaking
        FbStart(f, 253.0, 202, 46560u, 5.0);
        f.Frame(254.0, compare: true);
        DtSavP2EffectRot(f, 258.5, 46561u, 201, 49152, 101, 101);
        f.Frame(259.5, compare: true);
        Eff(261.2, 46562u, 201, 101);

        // DeepVarial prepared via SickSwell timeline -> HotImpact2 -> DeepVarial -> Inferno
        Timeline(262.0, 204, 0x2487);
        FbStart(f, 264.4, 1, 46464u, 5.0, target: 102);
        f.Frame(266.0, compare: true);
        FbFinish(f, 269.4, 1, 46464u);
        Map(270.0, 0x02, 0x00800040u); // AwesomeSplashSlabAerial stack
        FbStart(f, 270.5, 202, 46547u, 6.8);
        FbStart(f, 271.0, 205, 46587u, 3.0);
        f.Frame(273.0, compare: true);
        FbFinish(f, 274.0, 205, 46587u);
        FbFinish(f, 277.3, 202, 46547u);
        FbStart(f, 278.0, 201, 46529u, 2.6, target: 100);
        f.Frame(279.0, compare: true);
        FbFinish(f, 280.6, 201, 46529u);
        Eff(280.7, 46551u, 201, 101);

        // HotAerial + SickSwell1 + AwesomeSplashSlab + CutbackBlaze + DeepImpact + DiversDareRed
        FbStart(f, 284.4, 1, 46532u, 5.0);
        Status(288.0, 202, 2056u, true, extra: 0x3F0);
        f.Frame(289.0, compare: true);
        FbStart(f, 293.0, 201, 46540u, 7.0);
        FbFinish(f, 295.0, 1, 46532u);
        Eff(299.0, 47393u, 201, 100);
        Eff(300.0, 46540u, 201);
        FbFinish(f, 300.1, 201, 46540u);
        Eff(304.7, 46551u, 201, 101);
        Eff(308.3, 46538u, 201);
        FbStart(f, 309.0, 202, 46519u, 4.9);
        f.Frame(310.0, compare: true);
        FbFinish(f, 313.9, 202, 46519u);
        Eff(314.0, 44486u, 202, 100);
        FbStart(f, 316.6, 1, 46520u, 5.0);
        f.Frame(318.0, compare: true);
        FbFinish(f, 321.7, 1, 46520u);

        // 6. DeepAerial (ArenaChange donut + circle + WateryGrave + Red/BlueTether)
        Map(324.0, 0x01, 0x00200010u);
        FbStart(f, 324.5, 201, 46564u, 6.0, point: new(92f, 0f, 100f));
        f.Frame(326.0, compare: true);
        Map(330.0, 0x01, 0x00800040u);
        FbFinish(f, 330.5, 201, 46564u);
        Eff(330.5, 46564u, 201);
        f.Actors.Add(Cll1Fixture.Actor(230, 0x4B5Cu, f.Center) with { Targetable = false }); // WateryGrave orb spawns untargetable
        f.Frame(331.0);
        f.Change(230, a => a with { Targetable = true });
        f.Frame(339.3, compare: true);
        FbStart(f, 342.3, 1, 46533u, 4.9);
        Icon(342.5, 100, 636u);
        Icon(342.5, 102, 635u);
        f.Frame(344.0, compare: true);
        FbFinish(f, 347.2, 1, 46533u);
        for (var k = 0; k < 6; ++k)
        {
            Eff(347.3 + k * 5.0, 46545u, 1, 100);
            Eff(347.3 + k * 5.0, 46546u, 202, 102);
        }
        FbStart(f, 395.5, 1, 46520u, 5.0);
        f.Frame(397.0, compare: true);
        FbFinish(f, 400.5, 1, 46520u);

        // 7. SplitArena -> InsaneAir2 -> AlleyOopPyro
        FbStart(f, 411.2, 1, 46548u, 5.0);
        f.Frame(413.0, compare: true);
        FbFinish(f, 416.2, 1, 46548u);
        Eff(416.4, 46527u, 1);
        FbStart(f, 420.4, 1, 46528u, 5.1);
        FbFinish(f, 425.5, 1, 46528u);
        DtSavP2EffectRot(f, 431.1, 46558u, 201, 32768, 101, 101);
        Icon(433.4, 100, 659u);
        Eff(433.7, 46559u, 201, 101);
        f.Frame(434.0, compare: true);
        Eff(438.7, 46487u, 201, 100);
        Eff(446.7, 46540u, 201);
        Eff(449.2, 46552u, 201, 101);
        FbStart(f, 449.5, 1, 46520u, 4.7);
        f.Frame(451.0, compare: true);
        FbFinish(f, 454.2, 1, 46520u);
        Eff(454.2, 46520u, 1);

        Check(!f.Native.Completed, "M10S replay stayed active");
    }

    private static void M11STheTyrantFullTest()
    {
        using var f = DtSavFixture(DawntrailSavageCatalog.M11STheTyrant);
        f.Change(100, a => a with { Position = new Vector3(100f, 0f, 108f), ClassJob = 19u }); // Viewer Tank
        f.Change(101, a => a with { Position = new Vector3(95f, 0f, 104f), ClassJob = 24u });  // Healer 1
        f.Change(102, a => a with { Position = new Vector3(105f, 0f, 104f), ClassJob = 21u }); // Tank 2
        f.Change(103, a => a with { Position = new Vector3(100f, 0f, 92f), ClassJob = 31u });  // Ranged
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center)); // Helper 1
        f.Actors.Add(Cll1Fixture.Actor(202, 0x233Cu, f.Center)); // Helper 2
        f.Actors.Add(Cll1Fixture.Actor(210, 0x4AF2u, new(90f, 0f, 90f)) with { Rotation = 0f }); // Sword
        f.Actors.Add(Cll1Fixture.Actor(211, 0x4AF0u, new(110f, 0f, 90f)) with { Rotation = -MathF.PI * 0.5f }); // Axe
        f.Actors.Add(Cll1Fixture.Actor(212, 0x4AF1u, new(100f, 0f, 112f)) with { Rotation = MathF.PI }); // Scythe
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M11S active");

        void Eff(double at, uint aid, ulong caster, ulong target = 100, Vector3 point = default, params ulong[] targets)
            => f.EffectAt(at, aid, caster, target, point, targets.Length == 0 ? [target] : targets);
        void Icon(double at, ulong actorId, uint icon, ulong target = 0)
            => f.Frame(at, packet: new MechanicEventIcon(icon, actorId, target == 0 ? actorId : target),
                native: () => f.Region.Icon(actorId, icon, target == 0 ? actorId : target));
        void Tether(double at, ulong src, ulong target, uint tid, bool cancel = false)
            => f.Frame(at, packet: cancel ? new MechanicEventTetherCancel(src) : new MechanicEventTether(src, tid, target),
                native: cancel ? () => f.Region.Tether(src, 0u, 0) : () => f.Region.Tether(src, tid, target));
        void Map(double at, byte index, uint state)
            => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));
        void Timeline(double at, ulong actorId, ushort tid)
            => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actorId, tid), native: () => f.Region.PlayActionTimeline(actorId, tid));
        void Director(double at, uint cmd, uint p1)
            => f.Frame(at, packet: new MechanicEventDirectorUpdate(0, cmd, p1, 0, 0, 0), native: () => f.Region.Director(cmd, p1));

        // 1. CrownOfArcadia -> activates P1 components
        FbStart(f, 0.2, 1, 46086u, 5.0);
        f.Frame(1.0, compare: true);
        FbFinish(f, 5.2, 1, 46086u);
        f.Frame(6.0, compare: true);

        // 2. RawSteelTrophyAxe + RawSteelTrophyScythe
        FbStart(f, 10.0, 1, 46114u, 6.0);
        f.Frame(12.0, compare: true);
        FbFinish(f, 16.0, 1, 46114u);
        Eff(16.1, 46091u, 1, 100);

        FbStart(f, 18.0, 1, 46115u, 6.0);
        f.Frame(19.5, compare: true);
        FbFinish(f, 24.0, 1, 46115u);
        Eff(24.1, 46095u, 201);

        // 3. AssaultEvolved rotation order
        FbStart(f, 28.0, 1, 46102u, 3.0);
        FbFinish(f, 31.0, 1, 46102u);
        Timeline(31.5, 210, 0x11D1); // Sword
        Timeline(31.6, 211, 0x11D2); // Axe
        Timeline(31.7, 212, 0x11D3); // Scythe
        FbStart(f, 33.0, 1, 46103u, 6.0);
        f.Frame(35.0, compare: true);
        FbFinish(f, 39.0, 1, 46103u);

        FbStart(f, 40.0, 201, 46106u, 2.0, point: new(90f, 0f, 90f));
        Eff(40.1, 46405u, 1, point: new(90f, 0f, 90f));
        f.Frame(41.0, compare: true);
        FbFinish(f, 42.0, 201, 46106u);

        // 4. Comets + CometTethers + TripleTyrannhilation LoS
        f.Actors.Add(Cll1Fixture.Actor(220, 0x4AEDu, new(92f, 0f, 100f)) with { HitboxRadius = 2.16f }); // Comet
        f.Actors.Add(Cll1Fixture.Actor(221, 0x4AEDu, new(108f, 0f, 100f)) with { HitboxRadius = 2.16f }); // Comet
        Tether(45.0, 1, 102, 356u);
        f.Frame(46.0, compare: true);
        Tether(48.0, 1, 102, 356u, cancel: true);
        Eff(48.1, 46134u, 1, 102);

        FbStart(f, 50.0, 1, 46140u, 8.0, point: f.Center);
        f.Frame(52.0, compare: true);
        FbFinish(f, 58.0, 1, 46140u);
        f.Frame(58.5, compare: true);
        Eff(59.0, 46141u, 201); // Shockwave
        Eff(60.0, 46176u, 1);

        // 5. Flatliner + KB -> MajesticMeteor transition to SplitArena
        FbStart(f, 65.0, 1, 46143u, 6.0, point: f.Center);
        FbStart(f, 65.0, 201, 47760u, 6.0, point: f.Center);
        f.Frame(67.0, compare: true);
        FbFinish(f, 71.0, 1, 46143u);
        FbFinish(f, 71.0, 201, 47760u);
        Director(71.5, 0x8000000Du, 0x02u); // SplitArena

        FbStart(f, 75.0, 1, 46144u, 5.0);
        f.Frame(76.0, compare: true); // SplitArena transitions on exit/enter -> wait: on MajesticMeteor cast start!
        FbFinish(f, 80.0, 1, 46144u);

        // 6. SplitArena: ExplosionTowers + KB + Portals + FireBreath + Tethers + AvalancheSmash
        Map(82.0, 0x16, 0x00200010u);
        Map(82.0, 0x18, 0x00200010u);
        Tether(83.0, 201, 100, 57u);
        Icon(83.5, 103, 244u);
        FbStart(f, 84.0, 1, 46150u, 9.0);
        FbStart(f, 84.0, 202, 46148u, 10.0, point: new(85f, 0f, 88f));
        FbStart(f, 84.5, 202, 46155u, 15.5, point: new(115f, 0f, 100f));
        f.Frame(86.0, compare: true);
        Eff(93.0, 46146u, 201);
        Eff(93.1, 46151u, 201);
        Tether(93.2, 201, 100, 57u, cancel: true);
        FbFinish(f, 93.5, 1, 46150u);
        FbFinish(f, 94.0, 202, 46148u);
        f.Frame(96.0, compare: true); // AvalancheSmash within 5s window!
        FbFinish(f, 100.0, 202, 46155u);

        // 7. Ecliptic Stampede -> Final Phase (EastOnly -> WestOnly, Mammoth, Atomic, Towers, TwoWayFireball)
        FbStart(f, 105.0, 1, 46162u, 5.0);
        f.Frame(106.0, compare: true);
        FbFinish(f, 110.0, 1, 46162u);

        Director(111.0, 0x8000000Du, 0x08u); // EastOnly
        FbStart(f, 112.0, 201, 46163u, 6.0, point: new(80f, 0f, 80f));
        FbStart(f, 112.0, 202, 46163u, 6.0, point: new(120f, 0f, 120f));
        Icon(112.5, 100, 30u);
        f.Frame(114.0, compare: true);
        Eff(115.0, 46164u, 201, 100);
        f.Actors.Add(Cll1Fixture.Actor(230, 0x1EBF24u, new(110f, 0f, 90f)) with { EventState = 0 });
        FbFinish(f, 118.0, 201, 46163u);
        FbFinish(f, 118.0, 202, 46163u);

        FbStart(f, 120.0, 201, 46166u, 5.0, point: new(112f, 0f, 96f));
        FbStart(f, 120.0, 202, 46167u, 5.0, point: new(118f, 0f, 96f));
        FbStart(f, 121.0, 1, 47037u, 7.0);
        f.Frame(122.0, compare: true);
        FbFinish(f, 125.0, 201, 46166u);
        FbFinish(f, 125.0, 202, 46167u);
        Eff(128.0, 47037u, 1);
        FbFinish(f, 128.1, 1, 47037u);

        Check(!f.Native.Completed, "M11S replay stayed active");
    }
}
