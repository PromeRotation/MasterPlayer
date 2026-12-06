using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Dawntrail.Savage.M08SHowlingBlade;
using BossMod.Dawntrail.Savage.M09SVampFatale;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDawntrailSavageP4(Action<string, Action> run)
    {
        run("DawntrailSavageP4 Lumina CFC BNpcName Action ExtraCastTime and Arena Bounds parity", DawntrailSavageP4Client);
        run("DawntrailSavageP4 M08S HowlingBlade P1 Transition P2 Teleporters Priority and Mechanics parity", M08SHowlingBladeFullTest);
        run("DawntrailSavageP4 M09S VampFatale BlastBeat ArenaChanges Electrocution SanguineScratch Priority parity", M09SVampFataleFullTest);
    }

    private static void DawntrailSavageP4Client()
    {
        Initialize();

        var cfc1026 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1026);
        Check(cfc1026.HasValue && cfc1026.Value.TerritoryType.RowId == 1263, "Lumina CFC 1026 -> T1263 (M08SHowlingBlade)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13843) is { } n8 && !string.IsNullOrEmpty(n8.Singular.ToString()), "Lumina BNpcName 13843 M08SHowlingBlade");

        var cfc1069 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1069);
        Check(cfc1069.HasValue && cfc1069.Value.TerritoryType.RowId == 1321, "Lumina CFC 1069 -> T1321 (M09SVampFatale)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(14300) is { } n9 && !string.IsNullOrEmpty(n9.Singular.ToString()), "Lumina BNpcName 14300 M09SVampFatale");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            // M08S
            [41880u] = 5, [41881u] = 5, [41882u] = 5, [42927u] = 5,
            [42103u] = 7, [42104u] = 7,
            [42079u] = 10, [42081u] = 10, [42085u] = 10, [42828u] = 10, [42132u] = 10, [43522u] = 10,
            [41927u] = 24, [41946u] = 24,
            // M09S
            [46853u] = 5,
            [45967u] = 7, [45988u] = 7,
            [45898u] = 9,
            [45917u] = 12, [45973u] = 12, [45984u] = 12,
            [45914u] = 20,
            [45892u] = 22,
            [45886u] = 49,
        };

        foreach (var def in new[] { DawntrailSavageCatalog.M08SHowlingBlade, DawntrailSavageCatalog.M09SVampFatale })
        {
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue, $"{def.Key} Lumina Action {aid} exists");
                var exp = expectedExtra.GetValueOrDefault(aid, (sbyte)0);
                Check(row!.Value.ExtraCastTime100ms == exp, $"{def.Key} Action {aid} ExtraCastTime100ms == {exp} (got {row.Value.ExtraCastTime100ms})");
            }
        }
        foreach (var (aid, extra) in expectedExtra)
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue && row!.Value.ExtraCastTime100ms == extra, $"Lumina ExtraCastTime {aid} == {extra}");
            Check(MathF.Abs(DawntrailSavageCatalog.ExtraCastTime(aid) * 10f - extra) < 0.01f, $"Catalog ExtraCastTime {aid} == {extra * 0.1f}");
        }

        // M08S all arena bounds parity
        using (var f8 = DtSavFixture(DawntrailSavageCatalog.M08SHowlingBlade))
        {
            f8.Frame(0);
            for (var x = 86f; x <= 114f; x += 1.7f)
                for (var z = 86f; z <= 114f; z += 1.7f)
                    Check(f8.Source!.Arena.InBounds(new(x, z)) == f8.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M08S StartingArena InBounds mismatch at ({x:F1},{z:F1})");

            f8.Source!.Arena.Bounds = M08SHowlingBlade.DonutArena;
            f8.Native.M04SSetArena(DawntrailSavageCatalog.M08SDonutArena, DawntrailSavageCatalog.Center, 12f);
            for (var x = 86f; x <= 114f; x += 1.7f)
                for (var z = 86f; z <= 114f; z += 1.7f)
                    Check(f8.Source.Arena.InBounds(new(x, z)) == f8.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M08S DonutArena InBounds mismatch at ({x:F1},{z:F1})");

            var endPlatformsField = typeof(M08SHowlingBlade).Assembly
                .GetType("BossMod.Dawntrail.Savage.M08SHowlingBlade.ArenaChanges", throwOnError: true)!
                .GetField("EndArenaPlatforms", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
            var srcPlatforms = (Polygon[])endPlatformsField.GetValue(null)!;
            var all5 = new ArenaBoundsCustom([.. srcPlatforms]);
            var nat5 = DawntrailSavageCatalog.M08SBuildEndPlatformsArena(0b11111);
            Check(MathF.Abs(all5.Center.X - nat5.Center.X) < 0.01f && MathF.Abs(all5.Center.Z - nat5.Center.Z) < 0.01f,
                "M08S EndPlatforms 5 Center parity");
            f8.Source.Arena.Center = all5.Center;
            f8.Source.Arena.Bounds = all5;
            f8.Native.M04SSetArena(nat5.Shape, nat5.Center, nat5.Radius);
            for (var x = 74f; x <= 126f; x += 2.3f)
                for (var z = 76f; z <= 127f; z += 2.3f)
                    Check(f8.Source.Arena.InBounds(new(x, z)) == f8.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M08S EndPlatforms 5 InBounds mismatch at ({x:F1},{z:F1})");

            var sub4 = new ArenaBoundsCustom([srcPlatforms[0], srcPlatforms[2], srcPlatforms[3], srcPlatforms[4]]);
            var nat4 = DawntrailSavageCatalog.M08SBuildEndPlatformsArena(0b11101);
            f8.Source.Arena.Center = sub4.Center;
            f8.Source.Arena.Bounds = sub4;
            f8.Native.M04SSetArena(nat4.Shape, nat4.Center, nat4.Radius);
            for (var x = 74f; x <= 126f; x += 2.3f)
                for (var z = 76f; z <= 127f; z += 2.3f)
                    Check(f8.Source.Arena.InBounds(new(x, z)) == f8.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M08S EndPlatforms 4 InBounds mismatch at ({x:F1},{z:F1})");
        }

        // M09S all arena bounds parity
        using (var f9 = DtSavFixture(DawntrailSavageCatalog.M09SVampFatale))
        {
            f9.Frame(0);
            var checks = new (ArenaBounds Bounds, WPos Center, MasterPlayer.Spatial.Geometry.IGeometryShape NativeShape, Vector3 NativeCenter, float Radius, string Name)[]
            {
                (M09SVampFatale.ArenaBounds, M09SVampFatale.ArenaCenter, DawntrailSavageCatalog.M09SDefaultArena, DawntrailSavageCatalog.Center, 20f, "Default"),
                (new ArenaBoundsRect(10f, 20f), M09SVampFatale.ArenaCenter, DawntrailSavageCatalog.M09SNarrowArena, DawntrailSavageCatalog.Center, 20f, "Narrow"),
                (new ArenaBoundsCircle(20f), M09SVampFatale.ArenaCenter, DawntrailSavageCatalog.M09SCircleArena, DawntrailSavageCatalog.Center, 20f, "Circle"),
                (new ArenaBoundsRect(10f, 15f), new(100f, 105f), DawntrailSavageCatalog.M09SShiftedArena1, DawntrailSavageCatalog.M09SShiftedCenter1, 15f, "Shifted1"),
                (new ArenaBoundsRect(10f, 10f), new(100f, 110f), DawntrailSavageCatalog.M09SShiftedArena2, DawntrailSavageCatalog.M09SShiftedCenter2, 10f, "Shifted2"),
                (new ArenaBoundsRect(10f, 5f), new(100f, 115f), DawntrailSavageCatalog.M09SShiftedArena3, DawntrailSavageCatalog.M09SShiftedCenter3, 10f, "Shifted3"),
            };
            foreach (var (b, c, ns, nc, r, name) in checks)
            {
                f9.Source!.Arena.Center = c;
                f9.Source.Arena.Bounds = b;
                f9.Native.M04SSetArena(ns, nc, r);
                for (var x = 78f; x <= 122f; x += 2.3f)
                    for (var z = 78f; z <= 122f; z += 2.3f)
                        Check(f9.Source.Arena.InBounds(new(x, z)) == f9.Native.Arena.Contains(new(x, 0f, z), 0f),
                            $"M09S {name} InBounds mismatch at ({x:F1},{z:F1})");
            }
        }
    }

    private static void M08SHowlingBladeFullTest()
    {
        using var f = DtSavFixture(DawntrailSavageCatalog.M08SHowlingBlade);
        f.Change(100, a => a with { Position = new Vector3(100f, 0f, 108f), ClassJob = 19u }); // Viewer Tank
        f.Change(101, a => a with { Position = new Vector3(95f, 0f, 104f), ClassJob = 24u });  // Healer
        f.Change(102, a => a with { Position = new Vector3(105f, 0f, 104f), ClassJob = 21u }); // OT
        f.Change(103, a => a with { Position = new Vector3(100f, 0f, 92f), ClassJob = 31u });  // Ranged
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center)); // Helper 1
        f.Actors.Add(Cll1Fixture.Actor(202, 0x233Cu, f.Center)); // Helper 2
        f.Actors.Add(Cll1Fixture.Actor(210, 0x472Au, new(90f, 0f, 100f))); // WolfOfWind1
        f.Actors.Add(Cll1Fixture.Actor(211, 0x472Bu, new(94f, 0f, 100f))); // WolfOfWind2
        f.Actors.Add(Cll1Fixture.Actor(212, 0x4731u, new(106f, 0f, 100f))); // WolfOfStone2
        f.Actors.Add(Cll1Fixture.Actor(213, 0x4755u, new(92f, 0f, 92f))); // FontOfWindAether
        f.Actors.Add(Cll1Fixture.Actor(214, 0x4756u, new(108f, 0f, 92f))); // FontOfEarthAether
        f.Actors.Add(Cll1Fixture.Actor(215, 0x472Du, new(100f, 0f, 93f))); // GleamingFang1
        f.Actors.Add(Cll1Fixture.Actor(216, 0x472Cu, new(93f, 0f, 100f))); // GleamingFang2
        f.Actors.Add(Cll1Fixture.Actor(217, 0x4728u, new(100f, 0f, 90f))); // HowlingBladeShadow
        f.Actors.Add(Cll1Fixture.Actor(218, 0x485Fu, new(96f, 0f, 100f))); // WolfOfWind4
        f.Actors.Add(Cll1Fixture.Actor(219, 0x484Bu, new(104f, 0f, 100f))); // WolfOfStone3
        f.Actors.Add(Cll1Fixture.Actor(220, 0x4729u, new(92f, 0f, 100f)) with { Rotation = MathF.PI / 2f }); // MoonlitShadow
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M08S P1 active");

        void Eff(double at, uint aid, ulong caster, ulong target = 100, params ulong[] targets)
            => f.EffectAt(at, aid, caster, target, default, targets.Length == 0 ? [target] : targets);
        void Icon(double at, ulong actorId, uint icon, ulong target = 0)
            => f.Frame(at, packet: new MechanicEventIcon(icon, actorId, target == 0 ? actorId : target), native: () => f.Region.Icon(actorId, icon, target == 0 ? actorId : target));
        void Tether(double at, ulong src, ulong target, uint tid)
            => f.Frame(at, packet: new MechanicEventTether(src, tid, target), native: () => f.Region.Tether(src, tid, target));
        void Map(double at, byte index, uint state)
            => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));
        void Timeline(double at, ulong actorId, ushort tid)
            => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actorId, tid), native: () => f.Region.PlayActionTimeline(actorId, tid));
        void ModelState(double at, ulong actorId, byte ms)
        {
            f.Change(actorId, a => a with { ModelState = ms });
            f.Frame(at);
        }

        // 1. ExtraplanarPursuit (t=10.3)
        f.Frame(10.5);
        FbStart(f, 10.6, 1, 41946u, 1.6);
        FbFinish(f, 12.2, 1);
        f.Frame(13.0, compare: true);
        Eff(14.6, 42831u, 201);

        // 2. WindfangStonefang1
        f.Frame(23.8);
        FbStart(f, 24.0, 1, 41890u, 6.0);
        FbStart(f, 24.0, 201, 41904u, 6.0);
        f.Frame(25.0, compare: true);
        FbFinish(f, 30.0, 1);
        FbFinish(f, 30.0, 201);

        // 3. WolvesReign
        f.Frame(35.3);
        FbStart(f, 35.5, 1, 43281u, 5.1);
        FbStart(f, 35.6, 201, 43312u, 7.0, new(100f, 0f, 88f));
        f.Frame(38.0, compare: true);
        FbFinish(f, 40.6, 1);
        FbFinish(f, 42.6, 201, 43312u);
        FbStart(f, 42.6, 202, 43308u, 6.7);
        FbFinish(f, 42.6, 202, 43308u);
        FbStart(f, 42.6, 202, 43309u, 6.8);
        FbFinish(f, 42.6, 202, 43309u);
        FbStart(f, 42.6, 202, 43310u, 6.9);
        FbFinish(f, 42.6, 202, 43310u);
        FbStart(f, 43.0, 1, 41880u, 1.5, new(100f, 0f, 110f));
        FbStart(f, 43.0, 201, 43369u, 2.5);
        f.Frame(44.0, compare: true);
        FbFinish(f, 44.5, 1);
        FbFinish(f, 45.5, 201);
        FbStart(f, 46.0, 201, 42929u, 1.5);
        FbFinish(f, 47.5, 201);

        // 4. ExtraplanarPursuit 2
        f.Frame(49.8);
        FbStart(f, 50.0, 1, 41946u, 1.6);
        FbFinish(f, 51.6, 1);
        Eff(54.0, 42831u, 201);

        // 5. MillennialDecay + WindsOfDecayTether + WindsOfDecayBait
        f.Frame(62.6);
        FbStart(f, 62.7, 1, 41906u, 5.0);
        FbFinish(f, 67.7, 1);
        FbStart(f, 70.0, 201, 41912u, 5.0, new(100f, 0f, 100f));
        FbStart(f, 70.0, 210, 41908u, 8.0, new(90f, 0f, 100f));
        Icon(71.0, 100, 376u);
        f.Frame(72.0, compare: true);
        FbFinish(f, 75.0, 201);
        Eff(75.0, 41912u, 201);
        for (var k = 0; k < 5; ++k)
        {
            var tB = 76.0 + k * 1.5;
            if (k > 0) FbStart(f, tB - 1.0, 210, 41908u, 1.0);
            if (k == 2) Eff(tB, 41907u, 201, 100);
            FbFinish(f, tB, 210, 41908u);
        }
        Eff(84.0, 41907u, 201, 101);
        FbStart(f, 85.0, 201, 41912u, 5.2, new(100f, 0f, 100f));
        FbStart(f, 85.1, 202, 41910u, 7.1, new(95f, 0f, 105f));
        Tether(85.3, 210, 100, 57u);
        Tether(85.3, 210, 102, 1u);
        Tether(85.3, 210, 103, 57u);
        Tether(85.3, 210, 101, 1u);
        f.Frame(87.0, compare: true);
        FbFinish(f, 90.2, 201);
        Eff(90.2, 41912u, 201);
        FbFinish(f, 92.2, 202, 41910u);
        Eff(92.4, 41909u, 210, 100);

        // 6. TrackingTremors + ExtraplanarPursuit + GreatDivide
        f.Frame(99.2);
        Icon(99.4, 100, 316u);
        f.Frame(101.0, compare: true);
        for (var k = 0; k < 8; ++k) Eff(105.0 + k * 1.0, 41915u, 201, 100);
        f.Frame(114.0);
        FbStart(f, 114.2, 1, 41946u, 1.6);
        FbFinish(f, 115.8, 1);
        Eff(118.2, 42831u, 201);
        f.Frame(122.1);
        FbStart(f, 122.2, 1, 41944u, 5.0, target: 100);
        f.Frame(124.0, compare: true);
        FbFinish(f, 127.2, 1);

        // 7. TerrestrialTitans (Pillars ArenaChanges)
        f.Frame(142.1);
        FbStart(f, 142.2, 201, 41925u, 4.0, new(100f, 0f, 93f));
        FbFinish(f, 146.2, 201);
        Eff(146.2, 41925u, 201);
        Map(146.5, 0x10, 0x00020001u);
        Map(146.5, 0x11, 0x00800040u);
        f.Frame(147.0, compare: true);
        FbStart(f, 148.0, 201, 42833u, 4.0);
        Timeline(148.5, 215, 0x11D1);
        f.Frame(150.0, compare: true);
        FbFinish(f, 152.0, 201);
        Eff(152.0, 42833u, 201);
        FbStart(f, 152.5, 202, 41926u, 3.0);
        FbFinish(f, 155.5, 202);
        Map(155.6, 0x10, 0x04000004u);
        FbStart(f, 156.0, 215, 41943u, 4.0);
        FbFinish(f, 160.0, 215);

        // 8. WolvesReign 2 (fast forward)
        f.Frame(160.6);
        FbStart(f, 160.7, 1, 43281u, 5.1);
        FbStart(f, 160.8, 201, 43312u, 7.0);
        FbFinish(f, 165.8, 1);
        FbFinish(f, 167.8, 201, 43312u);
        for (var c = 0; c < 3; ++c) { FbStart(f, 167.8 + c * 0.2, 202, 43308u, 0.1); FbFinish(f, 167.9 + c * 0.2, 202, 43308u); }
        FbStart(f, 168.5, 1, 42927u, 1.5);
        FbStart(f, 168.5, 201, 43369u, 2.5);
        FbFinish(f, 170.0, 1);
        FbFinish(f, 171.0, 201);
        FbStart(f, 171.5, 201, 42930u, 1.5);
        FbFinish(f, 173.0, 201);

        // 9. TacticalPack (DonutArena + Windpack/Stonepack TargetPriority + EarthWindborneEnd + Stalking/Alpha)
        f.Frame(182.3);
        FbStart(f, 182.5, 1, 41928u, 3.0);
        FbFinish(f, 185.5, 1);
        f.Change(1, a => a with { Targetable = false });
        f.Frame(187.5);
        FbStart(f, 190.0, 201, 41949u, 5.0);
        FbFinish(f, 195.0, 201);
        Eff(195.0, 41949u, 201);
        Tether(195.1, 100, 211, 336u);
        f.Frame(195.2, compare: true);
        Map(195.3, 0x01, 0x00200010u);
        f.Frame(195.4, compare: true);
        Map(195.5, 0x01, 0x00020001u);
        f.Change(100, a => a with
        {
            Statuses =
            [
                new(4389u, 0, 1, f.Native.Now.AddSeconds(30)) { SlotIndex = 0 },
                new(4392u, 0, 1, f.Native.Now.AddSeconds(18)) { SlotIndex = 1 },
            ],
        });
        f.Change(102, a => a with { Statuses = [new(4390u, 0, 1, f.Native.Now.AddSeconds(30)) { SlotIndex = 0 }] });
        f.Frame(196.0, compare: true);
        Check(f.Native.M08STargetPriority(f.NativeViewer, f.Native.Actors[212].Actor) == 1
            && f.Native.M08STargetPriority(f.NativeViewer, f.Native.Actors[211].Actor) == -100,
            "M08S Windpack priority targets WolfOfStone2 (1) and rejects WolfOfWind2 (-100)");
        for (var w = 0; w < 3; ++w)
        {
            Icon(198.0 + w * 14.0, 101, 23u);
            f.Frame(199.0 + w * 14.0, compare: true);
            Eff(203.2 + w * 14.0, 41935u, 211, 101);
            Eff(203.2 + w * 14.0, 41956u, 212, 101);
            Eff(203.2 + w * 14.0, 41933u, 211, 100);
            Eff(203.2 + w * 14.0, 41954u, 212, 102);
        }
        Map(250.0, 0x01, 0x00080004u);
        for (var r = 0; r < 5; ++r) Eff(252.0 + r * 0.8, 42825u, 201);
        f.Change(100, a => a with { Statuses = [] });
        f.Change(102, a => a with { Statuses = [] });
        f.Change(1, a => a with { Targetable = true });

        // 10. TerrestrialRage + WolvesReign3
        f.Frame(270.0);
        FbStart(f, 270.2, 1, 41918u, 3.0);
        FbFinish(f, 273.2, 1);
        Timeline(274.0, 216, 0x11D2);
        Icon(275.0, 101, 139u, 101);
        Icon(275.0, 100, 93u);
        f.Frame(276.0, compare: true);
        FbStart(f, 277.0, 216, 41942u, 3.0);
        FbFinish(f, 280.0, 216);
        Eff(281.0, 41919u, 201, 101); Eff(281.0, 41919u, 201, 101); Eff(281.0, 41919u, 201, 101); Eff(281.0, 41919u, 201, 101);
        Eff(281.1, 41920u, 201, 100);
        Timeline(282.0, 217, 0x11D1);
        Timeline(282.0, 218, 0x11D2);
        f.Frame(283.0, compare: true);
        FbStart(f, 283.5, 216, 41942u, 1.0);
        FbFinish(f, 284.5, 216);
        Eff(286.0, 41919u, 201, 101); Eff(286.0, 41919u, 201, 101); Eff(286.0, 41919u, 201, 101); Eff(286.0, 41919u, 201, 101);
        Eff(286.1, 41920u, 201, 100);
        FbStart(f, 286.5, 217, 41917u, 2.0);
        FbFinish(f, 288.5, 217);
        FbStart(f, 290.0, 1, 43281u, 1.0);
        FbStart(f, 290.2, 218, 42890u, 2.5);
        FbFinish(f, 291.0, 1);
        FbFinish(f, 292.7, 218);
        FbStart(f, 294.0, 201, 43312u, 5.0);
        FbFinish(f, 299.0, 201, 43312u);
        for (var c = 0; c < 3; ++c) { FbStart(f, 299.0 + c * 0.2, 202, 43308u, 0.1); FbFinish(f, 299.1 + c * 0.2, 202, 43308u); }
        FbStart(f, 300.0, 1, 41880u, 1.0);
        FbStart(f, 300.0, 201, 43369u, 2.0);
        FbFinish(f, 301.0, 1);
        FbFinish(f, 302.0, 201);
        Timeline(302.5, 219, 0x11D2);
        FbStart(f, 303.0, 201, 42929u, 1.5);
        FbFinish(f, 304.5, 201);
        FbStart(f, 305.0, 219, 42894u, 2.5);
        FbFinish(f, 307.5, 219);

        // 11. BeckonMoonlight (MoonbeamsBite ModelState + PrevPosition) -> WindfangStonefang2 -> Transition (HP <= 1)
        f.Frame(319.0);
        FbStart(f, 319.2, 1, 41921u, 3.0);
        FbFinish(f, 322.2, 1);
        ModelState(324.0, 220, 7);
        f.Frame(324.5, compare: true);
        FbStart(f, 325.0, 220, 41922u, 9.0);
        f.Frame(326.0, compare: true);
        Icon(330.0, 101, 139u, 101);
        Eff(335.0, 41919u, 201, 101); Eff(335.0, 41919u, 201, 101); Eff(335.0, 41919u, 201, 101); Eff(335.0, 41919u, 201, 101);
        FbFinish(f, 336.0, 220);
        FbStart(f, 337.0, 220, 41922u, 1.0); FbFinish(f, 338.0, 220);
        FbStart(f, 339.0, 220, 41922u, 1.0); FbFinish(f, 340.0, 220);
        FbStart(f, 341.0, 220, 41922u, 1.0); FbFinish(f, 342.0, 220);
        Eff(343.5, 41919u, 201, 101); Eff(343.5, 41919u, 201, 101); Eff(343.5, 41919u, 201, 101); Eff(343.5, 41919u, 201, 101);

        // Transition to Phase 2!
        f.Change(1, a => a with { Hp = 1u, Dead = false, Targetable = false });
        f.Frame(345.0, compare: true);
        Check(f.Native.DawntrailSavagePhase == 1 && f.Source.StateMachine.ActivePhaseIndex == 1, "M08S transitioned to Phase 2 on HP <= 1");

        // Phase 2: Spawn BossP2 (0x472E) + EndPlatforms + Teleporters + Mechanics
        f.Actors.Add(Cll1Fixture.Actor(250, 0x472Eu, new(100f, 0f, 100f)) with { Targetable = true });
        for (byte p = 0x16; p <= 0x1A; ++p) Map(346.0, p, 0x00020001u);
        for (byte tp = 0x02; tp <= 0x0B; ++tp) Map(346.1, tp, 0x00020001u);
        f.Frame(347.0, compare: true);
        Check(f.Native.NativeTeleporters(f.NativeViewer).Length == 10, "M08S all 5 bidirectional teleporter pairs active (10 entries matching BossMod Teleporters)");

        // Teleporter ImmobileSuit block check while standing on teleporter 0
        f.Change(100, a => a with
        {
            Position = DawntrailSavageCatalog.M08STeleporterPositions[0],
            Statuses = [new(2578u, 0, 1, f.Native.Now.AddSeconds(3)) { SlotIndex = 0 }],
        });
        f.Frame(347.5, compare: true);
        f.Change(100, a => a with { Position = new(100f, 0f, 117.5f), Statuses = [] });

        // QuakeIII + UltraviolentRay + Twinbite + HerosBlow + Mooncleaver1
        Icon(358.0, 101, 93u);
        f.Frame(358.5, compare: true);
        Eff(362.0, 42075u, 201);
        Icon(370.0, 100, 14u);
        Icon(370.0, 101, 14u);
        f.Frame(371.0, compare: true);
        for (var g = 0; g < 5; ++g)
        {
            var gp = 260UL + (ulong)g;
            f.Actors.Add(Cll1Fixture.Actor(gp, 0x472Fu, DawntrailSavageCatalog.M08SEndPlatformCenters[g]));
            Timeline(371.5, gp, 0x11D3);
        }
        for (var g = 0; g < 5; ++g) FbStart(f, 372.0, 260UL + (ulong)g, 42078u, 4.0);
        for (var g = 0; g < 5; ++g) FbFinish(f, 376.0, 260UL + (ulong)g);
        FbStart(f, 384.0, 250, 42189u, 7.0);
        f.Frame(386.0, compare: true);
        FbFinish(f, 391.0, 250);
        Eff(391.1, 42190u, 201, 100);
        FbStart(f, 400.0, 201, 42082u, 7.0);
        FbStart(f, 400.0, 202, 42084u, 7.0);
        f.Frame(402.0, compare: true);
        FbFinish(f, 407.0, 201);
        FbFinish(f, 407.0, 202);
        Icon(416.0, 100, 14u);
        for (var g = 0; g < 5; ++g) FbStart(f, 417.0, 260UL + (ulong)g, 42078u, 2.0);
        for (var g = 0; g < 5; ++g) FbFinish(f, 419.0, 260UL + (ulong)g);
        Icon(427.0, 101, 93u); Eff(431.0, 42075u, 201);
        FbStart(f, 441.0, 201, 42086u, 5.0, DawntrailSavageCatalog.M08SEndPlatformCenters[1]);
        FbFinish(f, 446.0, 201, 42086u);
        Map(446.5, 0x17, 0x00080004u); // Break SW platform

        // ElementalPurge -> ProwlingGaleP2 -> TwofoldTempest -> ChampionsCircuit -> RiseOfTheHuntersBlade -> HowlingEight
        Icon(452.0, 100, 23u);
        Icon(452.0, 101, 23u);
        f.Change(100, a => a with { Statuses = [new(2518u, 0, 1, f.Native.Now.AddSeconds(5)) { SlotIndex = 0 }] });
        f.Frame(453.0, compare: true);
        f.Change(100, a => a with { Statuses = [] });
        Eff(458.2, 42089u, 201, 100);
        FbStart(f, 470.0, 201, 42095u, 8.0, DawntrailSavageCatalog.M08SEndPlatformCenters[0]);
        FbFinish(f, 478.0, 201, 42095u);
        Tether(485.0, 250, 100, 84u);
        FbStart(f, 486.0, 250, 42097u, 7.0);
        f.Actors.Add(Cll1Fixture.Actor(270, 0x1EBD8Fu, new(100f, 0f, 117.5f)));
        f.Frame(488.0, compare: true);
        FbFinish(f, 493.0, 250);
        for (var t = 0; t < 4; ++t) Eff(493.1 + t * 7.1, 42099u, 201);
        Map(518.0, 0x17, 0x00020001u); // Repair SW platform!
        Check(f.Native.m08sRepaired, "M08S platform repair synchronized");
        f.Actors.Add(Cll1Fixture.Actor(203, 0x233Cu, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(204, 0x233Cu, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(205, 0x233Cu, f.Center));
        FbStart(f, 526.0, 250, 42103u, 7.3);
        FbStart(f, 526.0, 201, 42106u, 8.0, DawntrailSavageCatalog.M08SEndPlatformCenters[0]);
        FbStart(f, 526.0, 202, 42108u, 8.0);
        FbStart(f, 526.0, 203, 42105u, 8.0);
        FbStart(f, 526.0, 204, 42107u, 8.0);
        FbStart(f, 526.0, 205, 42109u, 8.0);
        f.Frame(529.0, compare: true);
        FbFinish(f, 533.3, 250);
        FbFinish(f, 534.0, 201);
        FbFinish(f, 534.0, 202);
        FbFinish(f, 534.0, 203);
        FbFinish(f, 534.0, 204);
        FbFinish(f, 534.0, 205);
        for (var rot = 0; rot < 4; ++rot)
        {
            FbStart(f, 538.0 + rot * 4.4, 201, 42111u, 0.7);
            FbFinish(f, 538.7 + rot * 4.4, 201);
        }
        Icon(560.0, 101, 93u); Eff(564.0, 42075u, 201);
        Icon(576.0, 100, 14u);
        for (var g = 0; g < 5; ++g) FbStart(f, 577.0, 260UL + (ulong)g, 42078u, 2.0);
        for (var g = 0; g < 5; ++g) FbFinish(f, 579.0, 260UL + (ulong)g);
        FbStart(f, 588.0, 250, 42189u, 7.0); FbFinish(f, 595.0, 250); Eff(595.1, 42190u, 201, 100);
        FbStart(f, 603.0, 250, 43052u, 7.0); FbFinish(f, 610.0, 250);
        FbStart(f, 612.2, 250, 42115u, 3.0); FbFinish(f, 615.2, 250);
        Tether(616.0, 100, 101, 317u); f.Change(100, a => a with { Tethers = [new(317, 101)] });
        Tether(616.0, 102, 103, 318u); f.Change(102, a => a with { Tethers = [new(318, 103)] });
        Tether(616.0, 104, 105, 317u); f.Change(104, a => a with { Tethers = [new(317, 105)] });
        Tether(616.0, 106, 107, 318u); f.Change(106, a => a with { Tethers = [new(318, 107)] });
        f.Frame(616.5, compare: true);
        FbStart(f, 626.0, 201, 42119u, 8.0, DawntrailSavageCatalog.M08SEndPlatformCenters[0]);
        FbStart(f, 626.0, 202, 42120u, 8.0, DawntrailSavageCatalog.M08SEndPlatformCenters[3]);
        f.Frame(628.0, compare: true);
        FbFinish(f, 634.0, 201, 42118u);
        FbFinish(f, 634.0, 202, 42120u);
        FbStart(f, 642.0, 201, 42082u, 7.0); FbFinish(f, 649.0, 201);
        Icon(659.0, 100, 14u);
        for (var g = 0; g < 5; ++g) FbStart(f, 660.0, 260UL + (ulong)g, 42078u, 2.0);
        for (var g = 0; g < 5; ++g) FbFinish(f, 662.0, 260UL + (ulong)g);
        FbStart(f, 675.0, 201, 43523u, 9.1, DawntrailSavageCatalog.M08SEndPlatformCenters[0]);
        f.Frame(677.0, compare: true);
        FbFinish(f, 684.1, 201);
    }

    private static void M09SVampFataleFullTest()
    {
        using var f = DtSavFixture(DawntrailSavageCatalog.M09SVampFatale);
        f.Change(100, a => a with { Position = new(100f, 0f, 108f), ClassJob = 19u }); // Tank viewer
        f.Change(101, a => a with { Position = new(96f, 0f, 104f), ClassJob = 24u });  // Healer
        f.Change(102, a => a with { Position = new(104f, 0f, 104f), ClassJob = 20u }); // Melee
        f.Change(103, a => a with { Position = new(100f, 0f, 95f), ClassJob = 31u });  // Ranged
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(202, 0x233Cu, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(203, 0x233Cu, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(210, 0x4C2Fu, new(112f, 0f, 100f)) with { Rotation = MathF.PI }); // VampetteFatale
        f.Actors.Add(Cll1Fixture.Actor(211, 0x4AE0u, new(100f, 0f, 82f)) with { Targetable = true }); // Coffinmaker
        f.Actors.Add(Cll1Fixture.Actor(212, 0x4AE2u, new(96f, 0f, 92f)) with { Targetable = true }); // DeadlyDoornail
        f.Actors.Add(Cll1Fixture.Actor(213, 0x4AE1u, new(104f, 0f, 92f)) with { Targetable = true }); // FatalFlail
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M09S active");

        void Eff(double at, uint aid, ulong caster, ulong target = 100, params ulong[] targets)
            => f.EffectAt(at, aid, caster, target, default, targets.Length == 0 ? [target] : targets);
        void Icon(double at, ulong actorId, uint icon)
            => f.Frame(at, packet: new MechanicEventIcon(icon, actorId, actorId), native: () => f.Region.Icon(actorId, icon, actorId));
        void Tether(double at, ulong src, ulong target, uint tid)
            => f.Frame(at, packet: new MechanicEventTether(src, tid, target), native: () => f.Region.Tether(src, tid, target));
        void Map(double at, byte index, uint state)
            => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));
        void Timeline(double at, ulong actorId, ushort tid)
            => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actorId, tid), native: () => f.Region.PlayActionTimeline(actorId, tid));
        void EAnim(double at, ulong actorId, uint state)
            => f.Frame(at, packet: new MechanicEventEObjAnimation(actorId, (ushort)(state >> 16), (ushort)state), native: () => f.Region.EAnim(actorId, state));

        // 1. KillerVoice + Hardcore
        f.Frame(5.4);
        FbStart(f, 5.5, 1, 45956u, 5.0);
        FbFinish(f, 10.5, 1);
        Eff(10.5, 45956u, 1);
        f.Frame(15.5);
        FbStart(f, 15.6, 1, 45914u, 3.0);
        FbStart(f, 15.6, 201, 45951u, 5.0, target: 100);
        f.Frame(17.0, compare: true);
        FbFinish(f, 18.6, 1);
        FbFinish(f, 20.6, 201);

        // 2. CurseOfTheBombpyre (VampStomp + BlastBeat + BombpyreRing + BrutalRain)
        f.Frame(25.5);
        FbStart(f, 25.6, 1, 45940u, 5.0);
        FbStart(f, 25.6, 201, 45940u, 5.0);
        f.Frame(27.0, compare: true);
        for (var b = 0; b < 10; ++b) Timeline(27.5 + b * 0.01, 210, 0x11D1);
        f.Change(210, a => a with { Statuses = [new(1957u, 0x25, 0, f.Native.Now.AddSeconds(5)) { SlotIndex = 0 }] });
        f.Change(100, a => a with { Statuses = [new(4729u, 0, 1, f.Native.Now.AddSeconds(12)) { SlotIndex = 0 }] });
        FbFinish(f, 30.6, 1);
        FbFinish(f, 30.6, 201, 45940u);
        Eff(30.6, 45940u, 201); // starts BombpyreRing
        f.Frame(32.5, compare: true);
        for (var b = 0; b < 10; ++b) Eff(33.5 + b * 0.5, 45941u, 210);
        Icon(39.0, 101, 305u);
        f.Change(210, a => a with { Statuses = [] });
        f.Change(100, a => a with { Statuses = [] });
        f.Frame(43.0, compare: true);
        for (var r = 0; r < 3; ++r) Eff(47.1 + r * 1.0, 45955u, 201, 101);

        // 3. PreArena1 + Arena1 (Narrow Arena + HalfMoon Risky melee gating + Coffinmaker/Coffinfiller)
        f.Frame(55.0);
        FbStart(f, 55.2, 1, 45875u, 5.0);
        Map(56.0, 0x0F, 0x00020001u);
        f.Frame(57.0, compare: true);
        FbFinish(f, 60.2, 1);
        Eff(60.2, 45875u, 1);
        Map(60.3, 0x00, 0x00020001u);
        FbStart(f, 65.0, 201, 45943u, 5.0, new(100f, 0f, 100f), MathF.PI / 2f);
        f.Frame(66.0, compare: true); // Activation > Now + 2.5s -> Risky = false for Tank viewer!
        f.Frame(68.0, compare: true); // Activation <= Now + 2.5s -> Risky = true!
        FbFinish(f, 70.0, 201, 45943u);
        for (var h = 1; h < 8; ++h)
        {
            FbStart(f, 75.0 + h * 4.0, 201, 45943u, 2.0);
            FbFinish(f, 77.0 + h * 4.0, 201, 45943u);
        }
        FbStart(f, 112.0, 1, 45875u, 5.0);
        FbFinish(f, 117.0, 1);
        Eff(117.0, 45875u, 1);
        Map(117.1, 0x00, 0x00080004u);

        // 4. CrowdKill + FinaleFatale + Aetherletting + HalfMoon
        f.Frame(125.0);
        FbStart(f, 125.2, 1, 45886u, 0.5);
        f.Frame(125.4, compare: true);
        FbFinish(f, 125.7, 1);
        Eff(130.0, 45933u, 1);
        FbStart(f, 142.0, 1, 45888u, 5.0);
        FbFinish(f, 147.0, 1);
        Eff(147.5, 45935u, 1);
        FbStart(f, 153.5, 1, 45967u, 12.3);
        FbStart(f, 156.0, 201, 45969u, 9.0);
        FbStart(f, 156.5, 202, 45970u, 5.0, target: 100);
        FbStart(f, 157.0, 203, 45971u, 14.0);
        f.Frame(158.0, compare: true);
        FbFinish(f, 161.5, 202, 45970u);
        for (var p = 0; p < 7; ++p)
        {
            FbStart(f, 162.0 + p * 0.5, 202, 45970u, 0.4, target: 100);
            FbFinish(f, 162.4 + p * 0.5, 202, 45970u);
        }
        for (var c = 0; c < 8; ++c)
        {
            if (c > 0) FbStart(f, 165.0 + c * 1.0, 201, 45969u, 0.5);
            FbFinish(f, 165.5 + c * 1.0, 201, 45969u);
        }
        FbFinish(f, 172.6, 203, 45971u);
        for (var x = 1; x < 8; ++x)
        {
            FbStart(f, 173.0 + x * 1.0, 203, 45971u, 0.5);
            FbFinish(f, 173.5 + x * 1.0, 203, 45971u);
        }
        FbStart(f, 184.0, 201, 45943u, 3.0); FbFinish(f, 187.0, 201, 45943u);
        FbStart(f, 187.5, 201, 45947u, 2.5); FbFinish(f, 190.0, 201, 45947u);
        Icon(192.0, 101, 305u);
        for (var r = 0; r < 3; ++r) Eff(197.1 + r * 1.0, 45955u, 201, 101);

        // 5. Hardcore + Bombpyre + HalfMoon + Arena2 (DeadlyDoornail/FatalFlail Priority + ElectrocutionVoidzone)
        f.Frame(202.0);
        FbStart(f, 202.1, 1, 45914u, 3.0); FbStart(f, 202.1, 201, 45951u, 5.0, target: 100);
        FbFinish(f, 205.1, 1); FbFinish(f, 207.1, 201);
        FbStart(f, 212.0, 1, 45940u, 5.0);
        FbStart(f, 212.0, 201, 45940u, 5.0);
        for (var b = 0; b < 10; ++b) Timeline(212.5 + b * 0.01, 210, 0x11D1);
        FbFinish(f, 217.0, 1);
        FbFinish(f, 217.0, 201, 45940u);
        for (var b = 0; b < 10; ++b) Eff(218.0 + b * 0.4, 45941u, 210);
        FbStart(f, 224.0, 201, 45943u, 3.0); FbFinish(f, 227.0, 201, 45943u);
        FbStart(f, 227.5, 201, 45947u, 2.5); FbFinish(f, 230.0, 201, 45947u);
        Icon(231.0, 101, 305u);
        for (var r = 0; r < 3; ++r) Eff(232.0 + r * 0.5, 45955u, 201, 101);

        FbStart(f, 235.0, 1, 45892u, 2.8);
        FbFinish(f, 237.8, 1);
        Eff(240.0, 45938u, 1);
        FbStart(f, 245.0, 1, 45875u, 5.0);
        f.Frame(245.1);
        f.Actors.Add(Cll1Fixture.Actor(214, 0x4AF6u, new(95f, 0f, 90f))); // CoffinmakerSmall
        f.Actors.Add(Cll1Fixture.Actor(215, 0x4AF5u, new(105f, 0f, 90f))); // Neckbiter
        f.Frame(245.2);
        FbFinish(f, 250.0, 1);
        Eff(250.0, 45875u, 1);
        Map(250.1, 0x00, 0x00020001u);
        f.Frame(251.0, compare: true);
        Check(f.Native.M09STargetPriority(f.Native.Actors[212].Actor) == 3
            && f.Native.M09STargetPriority(f.Native.Actors[213].Actor) == 2,
            "M09S Adds target priority: DeadlyDoornail=3 FatalFlail=2");
        FbStart(f, 254.0, 201, 46857u, 7.0, new(96f, 0f, 92f));
        FbStart(f, 254.0, 202, 45963u, 7.0, new(104f, 0f, 92f));
        f.Frame(256.0, compare: true);
        FbFinish(f, 261.0, 201);
        FbFinish(f, 261.0, 202, 45963u);
        Map(261.5, 0x13, 0x00200010u);
        EAnim(264.5, 212, 0x00100020u);
        f.Frame(267.5, compare: true); // Growing voidzone radius = 4.5f!
        Map(268.0, 0x13, 0x00080004u);
        for (var kv = 0; kv < 2; ++kv)
        {
            FbStart(f, 270.0 + kv * 13.0, 1, 45956u, 5.0); FbFinish(f, 275.0 + kv * 13.0, 1);
            FbStart(f, 278.0 + kv * 13.0, 202, 45963u, 5.0);
            FbStart(f, 278.0 + kv * 13.0, 203, 45963u, 5.0);
            FbFinish(f, 283.0 + kv * 13.0, 202, 45963u);
            FbFinish(f, 283.0 + kv * 13.0, 203, 45963u);
        }
        FbStart(f, 297.0, 1, 45875u, 5.0); FbFinish(f, 302.0, 1); Eff(302.0, 45875u, 1);
        Map(302.1, 0x00, 0x00080004u);

        // 6. HellInACell + Ultrasonic + UndeadDeathmatch (Shifted arenas) + SanguineScratch + BreakdownWing
        FbStart(f, 310.0, 1, 45886u, 0.5); FbFinish(f, 310.5, 1); Eff(314.0, 45933u, 1);
        FbStart(f, 326.0, 1, 45888u, 5.0); FbFinish(f, 331.0, 1); Eff(331.5, 45935u, 1);
        FbStart(f, 336.0, 201, 45974u, 5.0, new(100f, 0f, 92f));
        FbStart(f, 336.0, 202, 45974u, 5.0, new(108f, 0f, 100f));
        f.Frame(338.0, compare: true);
        FbFinish(f, 341.0, 201, 45974u);
        FbFinish(f, 341.0, 202, 45974u);
        FbStart(f, 342.0, 1, 45980u, 5.0);
        FbStart(f, 342.0, 201, 45981u, 5.0);
        f.Frame(344.0, compare: true);
        Eff(347.0, 47235u, 1, 100);
        Eff(347.0, 45982u, 1, 101);
        Eff(347.0, 45983u, 201, 100);
        for (var f2 = 0; f2 < 5; ++f2) { FbStart(f, 355.0 + f2 * 2.0, 201, 45974u, 1.0); FbFinish(f, 356.0 + f2 * 2.0, 201, 45974u); }
        for (var pp = 0; pp < 11; ++pp) Eff(366.0 + pp * 0.5, 45939u, 201);
        FbStart(f, 372.0, 201, 45985u, 5.0, new(100f, 0f, 94f));
        FbFinish(f, 377.0, 201, 45985u);

        // SanguineScratch + BreakdownWing
        Map(378.0, 0x10, 0x00020001u);
        f.Change(210, a => a with { Statuses = [new(1957u, 0x4B, 0, f.Native.Now.AddSeconds(20)) { SlotIndex = 0 }] });
        Tether(378.1, 100, 210, 353u);
        FbStart(f, 378.5, 201, 45989u, 3.0);
        f.Frame(380.0, compare: true);
        f.Change(210, a => a with { Statuses = [new(2056u, 0x426, 0, f.Native.Now.AddSeconds(5)) { SlotIndex = 1 }] });
        f.Frame(380.5, compare: true); // BreakdownWing skipped for nav while SanguineScratch is active!
        for (var s = 0; s < 40; ++s) Eff(381.5 + s * 0.1, 45991u, 201);
        f.Frame(386.0, compare: true); // SanguineScratch done -> BreakdownWing active!
        FbStart(f, 386.5, 210, 45992u, 1.0);
        FbFinish(f, 387.5, 210);
        FbStart(f, 390.0, 210, 45994u, 1.0);
        FbFinish(f, 391.0, 210);
        Map(392.0, 0x11, 0x00020001u);
        Map(393.0, 0x11, 0x00200010u);
        Map(394.0, 0x11, 0x00800040u);
        f.Frame(395.0, compare: true);
    }
}
