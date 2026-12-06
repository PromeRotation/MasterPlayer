using System.Numerics;
using BossMod;
using BossMod.Dawntrail.Savage.M01SBlackCat;
using BossMod.Dawntrail.Savage.M02SHoneyBLovely;
using BossMod.Dawntrail.Savage.M03SBruteBomber;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDawntrailSavageP1(Action<string, Action> run)
    {
        run("DawntrailSavageP1 Lumina CFC BNpcName Action CastTime and Arena Bounds parity", DawntrailSavageP1Client);
        run("DawntrailSavageP1 M01S BlackCat full mechanics both NineLives2 forks Mouser E&E RainingCats Pounce parity", M01SBlackCatFullTest);
        run("DawntrailSavageP1 M02S HoneyBLovely full mechanics Venom Beat123 AlarmPheromones Sweethearts RottenHeart parity", M02SHoneyBLovelyFullTest);
        run("DawntrailSavageP1 M03S BruteBomber full mechanics Lariat Diveboom Barrage TagTeam Fusefield Special FuseOrFoe parity", M03SBruteBomberFullTest);
    }

    private static CastrumFixture DtSavFixture(BozjaDefinition def, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: def);
        f.Change(100, a => a with { ClassJob = 21, Hp = 100000, MaxHp = 100000 }); // WAR
        f.Change(101, a => a with { Position = f.Center + new Vector3(2f, 0f, 2f), ClassJob = 19, Hp = 100000, MaxHp = 100000 }); // PLD
        f.Change(102, a => a with { Position = f.Center + new Vector3(-2f, 0f, 2f), ClassJob = 24, Hp = 100000, MaxHp = 100000 }); // WHM
        f.Change(103, a => a with { Position = f.Center + new Vector3(0f, 0f, -2f), ClassJob = 28, Hp = 100000, MaxHp = 100000 }); // SCH
        f.Change(104, a => a with { Position = f.Center + new Vector3(4f, 0f, 0f), ClassJob = 31, Hp = 100000, MaxHp = 100000 }); // MCH
        f.Change(105, a => a with { Position = f.Center + new Vector3(-4f, 0f, 0f), ClassJob = 25, Hp = 100000, MaxHp = 100000 }); // BLM
        f.Change(106, a => a with { Position = f.Center + new Vector3(2f, 0f, -4f), ClassJob = 34, Hp = 100000, MaxHp = 100000 }); // SAM
        f.Change(107, a => a with { Position = f.Center + new Vector3(-2f, 0f, -4f), ClassJob = 39, Hp = 100000, MaxHp = 100000 }); // RPR
        return f;
    }

    private static void DawntrailSavageP1Client()
    {
        Initialize();

        var cfc986 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(986);
        Check(cfc986.HasValue && cfc986.Value.TerritoryType.RowId == 1226, "Lumina CFC 986 -> T1226 (M01SBlackCat)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(12686) is { } n1 && !string.IsNullOrEmpty(n1.Singular.ToString()), "Lumina BNpcName 12686 M01SBlackCat");

        var cfc988 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(988);
        Check(cfc988.HasValue && cfc988.Value.TerritoryType.RowId == 1228, "Lumina CFC 988 -> T1228 (M02SHoneyBLovely)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(12685) is { } n2 && !string.IsNullOrEmpty(n2.Singular.ToString()), "Lumina BNpcName 12685 M02SHoneyBLovely");

        var cfc990 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(990);
        Check(cfc990.HasValue && cfc990.Value.TerritoryType.RowId == 1230, "Lumina CFC 990 -> T1230 (M03SBruteBomber)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13356) is { } n3 && !string.IsNullOrEmpty(n3.Singular.ToString()), "Lumina BNpcName 13356 M03SBruteBomber");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            // M01S
            [37981u] = 10, [37983u] = 10, [38015u] = 10, [38017u] = 10,
            [38019u] = 10, [38021u] = 10, [37963u] = 10,
            // M02S
            [37275u] = 10, [37276u] = 10, [37254u] = 7, [37255u] = 7,
            [39972u] = 63, [37292u] = 10, [37293u] = 10, [39805u] = 10,
            [37272u] = 7, [37264u] = 7, [37265u] = 7, [37268u] = 16,
            [37288u] = 10, [39973u] = 63, [39692u] = 7, [39693u] = 7,
            [39974u] = 63, [37290u] = 40,
            // M03S
            [37848u] = 8, [37849u] = 8, [37850u] = 8, [37851u] = 8,
            [37854u] = 8, [37855u] = 8, [37856u] = 8, [37857u] = 8,
            [39656u] = 12, [39657u] = 12, [39658u] = 12, [39659u] = 12,
            [39724u] = 12, [39726u] = 12, [39896u] = 12, [39898u] = 12,
            [37916u] = 5, [37917u] = 5,
        };

        foreach (var def in new[] { DawntrailSavageCatalog.M01SBlackCat, DawntrailSavageCatalog.M02SHoneyBLovely, DawntrailSavageCatalog.M03SBruteBomber })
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

        // M01S initial + dynamic broken-tile Clipper bounds parity
        using (var f1 = DtSavFixture(DawntrailSavageCatalog.M01SBlackCat))
        {
            f1.Frame(0);
            for (var x = 78f; x <= 122f; x += 2.3f)
                for (var z = 78f; z <= 122f; z += 2.3f)
                    Check(f1.Source!.Arena.InBounds(new(x, z)) == f1.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M01S default InBounds mismatch at ({x:F1},{z:F1})");

            // Break tile 0x05 (state 0x00200010) & damage tile 0x0A (state 0x00020001) -> update bounds (ArenaChanges active on state 0)
            f1.Frame(1.0, packet: new MechanicEventMapEffect(0x05, 0x00200010u), native: () => f1.Region.MapEffect(0x05, 0x00200010u));
            f1.Frame(1.5, packet: new MechanicEventMapEffect(0x0A, 0x00020001u), native: () => f1.Region.MapEffect(0x0A, 0x00020001u));
            f1.Frame(2.0, packet: new MechanicEventMapEffect(0x05, 0x00080004u), native: () => f1.Region.MapEffect(0x05, 0x00080004u));
            for (var x = 80f; x <= 120f; x += 2.3f)
                for (var z = 80f; z <= 120f; z += 2.3f)
                    Check(f1.Source!.Arena.InBounds(new(x, z)) == f1.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M01S broken-tile InBounds mismatch at ({x:F1},{z:F1})");
        }

        // M02S circle arena bounds parity
        using (var f2 = DtSavFixture(DawntrailSavageCatalog.M02SHoneyBLovely))
        {
            f2.Frame(0);
            for (var x = 78f; x <= 122f; x += 2.3f)
                for (var z = 78f; z <= 122f; z += 2.3f)
                    Check(f2.Source!.Arena.InBounds(new(x, z)) == f2.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M02S InBounds mismatch at ({x:F1},{z:F1})");
        }

        // M03S default bounds parity (FuseField custom polygon verified inside M03SBruteBomberFullTest)
        using (var f3 = DtSavFixture(DawntrailSavageCatalog.M03SBruteBomber))
        {
            f3.Frame(0);
            for (var x = 83f; x <= 117f; x += 2.1f)
                for (var z = 83f; z <= 117f; z += 2.1f)
                    Check(f3.Source!.Arena.InBounds(new(x, z)) == f3.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M03S default InBounds mismatch at ({x:F1},{z:F1})");
        }
    }

    private static void M01SBlackCatFullTest()
    {
        RunM01SForkBranch(proteansFirst: true);
        RunM01SForkBranch(proteansFirst: false);

        static void RunM01SForkBranch(bool proteansFirst)
        {
            using var f = DtSavFixture(DawntrailSavageCatalog.M01SBlackCat);
            f.Actors.Add(Cll1Fixture.Actor(201, 0x432Au, f.Center)); // CopyCat
            f.Actors.Add(Cll1Fixture.Actor(202, 0x233Cu, f.Center)); // Helper 1
            f.Actors.Add(Cll1Fixture.Actor(203, 0x233Cu, f.Center)); // Helper 2
            f.Actors.Add(Cll1Fixture.Actor(204, 0x233Cu, f.Center)); // Helper 3
            f.Actors.Add(Cll1Fixture.Actor(210, 0x432Cu, f.Center + new Vector3(12f, 0f, 0f))); // Soulshade 1
            f.Actors.Add(Cll1Fixture.Actor(211, 0x432Cu, f.Center + new Vector3(-12f, 0f, 0f))); // Soulshade 2
            f.Frame(0);
            Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M01S active");

            void Eff(double at, uint aid, ulong caster, ulong target = 0, params ulong[] targets)
                => f.EffectAt(at, aid, caster, target, default, targets.Length == 0 ? [100] : targets);

            // QuadrupleCrossing opening
            FbStart(f, 8.5, 1, 37948u, 5.0);
            f.Frame(9.5, compare: true);
            FbFinish(f, 13.5, 1);
            for (var k = 0; k < 4; ++k) Eff(14.0 + k * 0.05, 37951u, 202, 0, (ulong)(100 + k));
            f.Frame(14.3, compare: true);
            FbStart(f, 15.0, 1, 37949u, 1.0);
            FbFinish(f, 16.0, 1);
            for (var k = 0; k < 4; ++k) Eff(16.1 + k * 0.05, 37951u, 202, 0, (ulong)(104 + k));
            FbStart(f, 17.5, 1, 37949u, 1.0);
            FbFinish(f, 18.5, 1);
            for (var k = 0; k < 4; ++k) Eff(18.6 + k * 0.05, 37952u, 202, 0, (ulong)(100 + k));
            FbStart(f, 20.0, 1, 37950u, 1.0);
            FbFinish(f, 21.0, 1);
            for (var k = 0; k < 4; ++k) Eff(21.1 + k * 0.05, 37952u, 202, 0, (ulong)(104 + k));

            // BiscuitMaker
            FbStart(f, 25.0, 1, 38037u, 5.0, target: 100);
            f.Frame(27.0, compare: true);
            FbFinish(f, 30.0, 1, 38037u, target: 100, targets: [100]);
            Eff(31.5, 38038u, 1, 101, [101]);

            // NineLives1
            FbStart(f, 34.0, 1, 37985u, 3.0);
            FbFinish(f, 37.0, 1);
            f.Frame(38.0, packet: new MechanicEventTether(210, 102u, 1), native: () => f.Region.Tether(210, 102u, 1));
            FbStart(f, 39.0, 1, 37942u, 5.0, rot: 0f);
            FbStart(f, 39.2, 202, 37943u, 5.8, rot: 0f);
            FbStart(f, 39.2, 203, 37944u, 8.8, rot: MathF.PI);
            f.Frame(41.0, compare: true);
            FbFinish(f, 44.0, 1);
            FbFinish(f, 45.0, 202, 37943u);
            FbStart(f, 46.0, 1, 37986u, 3.0);
            FbFinish(f, 48.0, 203, 37944u);
            FbFinish(f, 49.0, 1);
            FbStart(f, 52.0, 1, 37985u, 3.0);
            FbStart(f, 52.5, 202, 37989u, 3.0, rot: 0f);
            FbStart(f, 52.5, 203, 37990u, 6.0, rot: MathF.PI);
            FbFinish(f, 55.0, 1);
            FbFinish(f, 55.5, 202, 37989u);
            FbStart(f, 58.0, 1, 37981u, 4.0);
            FbStart(f, 58.1, 204, 37982u, 4.9, target: 102);
            FbFinish(f, 58.5, 203, 37990u);
            FbStart(f, 58.6, 202, 37993u, 1.0, rot: 0f);
            FbFinish(f, 59.6, 202, 37993u); // Shade cleave 3
            f.Frame(60.0, compare: true);
            FbFinish(f, 62.0, 1);
            FbFinish(f, 63.0, 204, 37982u, target: 102, targets: [102, 104]);
            FbStart(f, 65.0, 1, 37986u, 3.0); FbFinish(f, 68.0, 1);

            // Shade jump + QuadrupleCrossingProtean
            f.Actors.Add(Cll1Fixture.Actor(220, 0x432Bu, f.Center + new Vector3(-10f, 0f, 0f))); // LeapTarget
            f.Frame(69.5, packet: new MechanicEventTether(1, 12u, 220), native: () => f.Region.Tether(1, 12u, 220));
            FbStart(f, 70.0, 1, 37975u, 5.0);
            f.Frame(70.5, packet: new MechanicEventTether(210, 102u, 1), native: () => f.Region.Tether(210, 102u, 1));
            FbFinish(f, 75.0, 1);
            for (var k = 0; k < 4; ++k) Eff(75.5 + k * 0.05, 37979u, 202, 0, (ulong)(100 + k));
            FbStart(f, 76.5, 1, 37977u, 1.0); FbFinish(f, 77.5, 1);
            for (var k = 0; k < 4; ++k) Eff(77.8 + k * 0.05, 37979u, 202, 0, (ulong)(104 + k));
            FbStart(f, 78.8, 1, 37977u, 1.0);
            FbStart(f, 78.9, 203, 38016u, 4.1, target: 100);
            FbFinish(f, 79.8, 1);
            for (var k = 0; k < 4; ++k) Eff(80.1 + k * 0.05, 37980u, 202, 0, (ulong)(100 + k));
            FbStart(f, 81.2, 1, 37978u, 1.0); FbFinish(f, 82.2, 1);
            for (var k = 0; k < 4; ++k) Eff(82.5 + k * 0.05, 37980u, 202, 0, (ulong)(104 + k));
            FbFinish(f, 83.0, 203, 38016u, target: 100, targets: [100, 102]);
            f.Frame(83.2, compare: true);
            Check(f.Native.DawntrailSavageTimeline!.StateId == 0x30000u, $"After NineLives1 expected 0x30000 got {f.Native.DawntrailSavageTimeline.StateId:X}");

            // BloodyScratch + Mouser1 + ElevateAndEviscerate + GrimalkinGale
            FbStart(f, 86.0, 1, 38036u, 5.0); FbFinish(f, 91.0, 1);
            FbStart(f, 96.0, 1, 37953u, 10.0);
            f.Frame(97.0, packet: new MechanicEventIcon(538u, 100, 100), native: () => f.Region.Icon(100, 538u, 100)); // Pre-icon on player 100
            for (var t = 0; t < 4; ++t)
                FbStart(f, 98.0, (ulong)(202 + (t % 3)), 37955u, 2.0, point: f.Center + new Vector3(-15f + t * 10f, 0f, -15f));
            f.Frame(99.0, compare: true);
            FbFinish(f, 106.0, 1);
            for (var m = 0; m < 28; ++m) Eff(107.0 + m * 0.1, 37956u, 202);
            FbStart(f, 111.0, 1, 37957u, 3.0); FbFinish(f, 114.0, 1);
            f.Frame(114.5, compare: true);
            Check(f.Native.DawntrailSavageTimeline!.StateId == 0x40100u, $"After Copycat expected 0x40100 got {f.Native.DawntrailSavageTimeline.StateId:X} (mouser={f.Native.m01sMouserNumCasts})");
            // Elevate 4 jumps
            for (var j = 1; j <= 4; ++j)
            {
                var jt = 116.0 + (j - 1) * 11.2;
                f.Frame(jt, packet: new MechanicEventIcon(538u, 100, 100), native: () => f.Region.Icon(100, 538u, 100));
                FbStart(f, jt + 1.0, 201, j % 2 == 1 ? 37958u : 37960u, 3.5);
                f.Frame(jt + 2.0, compare: true);
                FbFinish(f, jt + 4.5, 201);
                Eff(jt + 4.6, j % 2 == 1 ? 37959u : 37961u, 201, 100, [100]);
                Eff(jt + 6.0, 37962u, 202, 0, [100]);
                f.Frame(jt + 6.5, compare: true);
            }
            Check(f.Native.DawntrailSavageTimeline!.StateId == 0x40200u, $"After Elevate4 expected 0x40200 got {f.Native.DawntrailSavageTimeline.StateId:X} (elevate={f.Native.m01sElevateCasts})");
            FbStart(f, 162.0, 1, 38037u, 5.0, target: 100); FbFinish(f, 167.0, 1, 38037u, target: 100, targets: [100]);
            Eff(168.5, 38038u, 1, 101, [101]);

            // GrimalkinGaleShockwave (stopAfterWall KB!) + Spread
            FbStart(f, 172.0, 1, 37963u, 6.0);
            FbStart(f, 173.0, 202, 37964u, 6.0, point: f.Center + new Vector3(0f, 0f, -5f));
            FbStart(f, 176.5, 203, 39812u, 5.0, target: 100);
            f.Frame(177.0, compare: true);
            FbFinish(f, 178.0, 1);
            FbFinish(f, 179.0, 202, 37964u);
            FbFinish(f, 181.5, 203, 39812u, target: 100, targets: [100]);
            f.Frame(182.0, compare: true);
            Check(f.Native.DawntrailSavageTimeline!.StateId == 0x50000u, $"After Grimalkin expected 0x50000 got {f.Native.DawntrailSavageTimeline.StateId:X}");

            // NineLives2Prepare
            FbStart(f, 185.0, 1, 37985u, 3.0); FbFinish(f, 188.0, 1);
            FbStart(f, 190.0, 1, 37965u, 5.0, point: f.Center + new Vector3(0f, 0f, -5f));
            f.Frame(190.2, packet: new MechanicEventTether(210, 102u, 1), native: () => f.Region.Tether(210, 102u, 1));
            FbFinish(f, 195.0, 1);
            FbStart(f, 195.2, 202, 37970u, 0.8); FbFinish(f, 196.0, 202, 37970u);
            FbStart(f, 196.2, 202, 37973u, 2.0); FbFinish(f, 198.2, 202, 37973u);
            FbStart(f, 199.0, 1, 37986u, 3.0); FbFinish(f, 202.0, 1);
            FbStart(f, 204.0, 1, 37985u, 3.0); FbFinish(f, 207.0, 1);
            f.Frame(208.5, packet: new MechanicEventTether(1, 12u, 220), native: () => f.Region.Tether(1, 12u, 220));
            FbStart(f, 209.0, 1, 37975u, 5.0);
            FbFinish(f, 214.0, 1);
            for (var k = 0; k < 4; ++k) Eff(214.2 + k * 0.05, 37979u, 202, 0, (ulong)(100 + k));
            FbStart(f, 215.0, 1, 37977u, 1.0); FbFinish(f, 216.0, 1);
            for (var k = 0; k < 4; ++k) Eff(216.2 + k * 0.05, 37979u, 202, 0, (ulong)(104 + k));
            FbStart(f, 217.0, 1, 37977u, 1.0); FbFinish(f, 218.0, 1);
            for (var k = 0; k < 4; ++k) Eff(218.2 + k * 0.05, 37980u, 202, 0, (ulong)(100 + k));
            FbStart(f, 219.0, 1, 37978u, 1.0); FbFinish(f, 220.0, 1);
            for (var k = 0; k < 4; ++k) Eff(220.2 + k * 0.05, 37980u, 202, 0, (ulong)(104 + k));
            FbStart(f, 221.0, 1, 37986u, 3.0);
            f.Frame(222.0, packet: new MechanicEventTether(211, 102u, 1), native: () => f.Region.Tether(211, 102u, 1));
            FbFinish(f, 224.0, 1);

            // Fork trigger at 0x50200!
            if (proteansFirst)
            {
                f.Frame(226.0, packet: new MechanicEventTether(211, 102u, 1), native: () => f.Region.Tether(211, 102u, 1)); // Sets m01sProteanOrigin first!
                f.Frame(226.5, compare: true);
                Check(f.Native.DawntrailSavageTimeline!.StateId == 0x200010u, $"Expected 0x200010 (Proteans first), got {f.Native.DawntrailSavageTimeline.StateId:X}");
                FbStart(f, 234.0, 1, 38021u, 6.0);
                FbStart(f, 234.5, 203, 38022u, 6.0, target: 100);
                f.Frame(236.0, compare: true);
                FbFinish(f, 240.0, 1);
                for (var k = 0; k < 4; ++k) Eff(240.2 + k * 0.05, 38013u, 202, 0, (ulong)(100 + k));
                FbFinish(f, 240.5, 203, 38022u, target: 100, targets: [100]);
                FbStart(f, 241.0, 203, 38022u, 2.0, target: 101);
                for (var k = 0; k < 4; ++k) Eff(242.0 + k * 0.05, 38013u, 202, 0, (ulong)(104 + k));
                FbFinish(f, 243.0, 203, 38022u, target: 101, targets: [101]);
                for (var k = 0; k < 8; ++k) Eff(244.0 + k * 0.05, 38014u, 202, 0, (ulong)(100 + (k % 8)));

                // Now Cleaves second
                f.Frame(248.0, packet: new MechanicEventTether(210, 102u, 1), native: () => f.Region.Tether(210, 102u, 1));
                FbStart(f, 255.0, 1, 38019u, 5.0); FbFinish(f, 260.0, 1);
                FbStart(f, 260.1, 202, 38004u, 0.8); FbFinish(f, 260.9, 202, 38004u);
                FbStart(f, 261.2, 202, 38007u, 1.5); FbFinish(f, 262.7, 202, 38007u);
            }
            else
            {
                f.Frame(226.0, packet: new MechanicEventTether(210, 102u, 1), native: () => f.Region.Tether(210, 102u, 1)); // Sets m01sLeapingAoes.Count == 3 first!
                f.Frame(226.5, compare: true);
                Check(f.Native.DawntrailSavageTimeline!.StateId == 0x100000u, $"Expected 0x100000 (Cleaves first), got {f.Native.DawntrailSavageTimeline.StateId:X}");
                FbStart(f, 234.0, 1, 38019u, 5.0); FbFinish(f, 239.0, 1);
                FbStart(f, 239.1, 202, 38004u, 0.8); FbFinish(f, 239.9, 202, 38004u);
                FbStart(f, 240.2, 202, 38007u, 1.5); FbFinish(f, 241.7, 202, 38007u);

                // Now Proteans second
                f.Frame(244.0, packet: new MechanicEventTether(211, 102u, 1), native: () => f.Region.Tether(211, 102u, 1));
                FbStart(f, 250.0, 1, 38021u, 6.0);
                FbStart(f, 250.5, 203, 38022u, 6.0, target: 100);
                FbFinish(f, 256.0, 1);
                for (var k = 0; k < 4; ++k) Eff(256.2 + k * 0.05, 38013u, 202, 0, (ulong)(100 + k));
                FbFinish(f, 256.5, 203, 38022u, target: 100, targets: [100]);
                FbStart(f, 257.0, 203, 38022u, 2.0, target: 101);
                for (var k = 0; k < 4; ++k) Eff(258.0 + k * 0.05, 38013u, 202, 0, (ulong)(104 + k));
                FbFinish(f, 259.0, 203, 38022u, target: 101, targets: [101]);
                for (var k = 0; k < 8; ++k) Eff(260.0 + k * 0.05, 38014u, 202, 0, (ulong)(100 + (k % 8)));
            }

            // Merged final phase: RainingCats + PredaceousPounce (first fork pass tests full merge too!)
            if (proteansFirst)
            {
                FbStart(f, 266.0, 1, 38036u, 5.0); FbFinish(f, 271.0, 1);
                // Mouser2 + E&E + Overshadow + Grimalkin
                FbStart(f, 276.0, 1, 37953u, 10.0); FbFinish(f, 286.0, 1);
                for (var m = 0; m < 28; ++m) Eff(287.0 + m * 0.1, 37956u, 202);
                FbStart(f, 291.0, 1, 37957u, 3.0); FbFinish(f, 294.0, 1);
                for (var j = 1; j <= 4; ++j)
                {
                    var jt = 296.0 + (j - 1) * 10.0;
                    f.Frame(jt - 0.5, packet: new MechanicEventIcon(538u, 100, 100), native: () => f.Region.Icon(100, 538u, 100));
                    FbStart(f, jt, 1, 38039u, 5.0);
                    FbStart(f, jt + 0.1, 201, 37958u, 4.9);
                    Eff(jt + 1.0, 38041u, 202);
                    f.Frame(jt + 2.0, compare: true);
                    FbFinish(f, jt + 5.0, 1);
                    FbFinish(f, jt + 5.1, 201);
                    Eff(jt + 5.2, 37962u, 202, 0, [100]);
                    Eff(jt + 5.3, 38040u, 202, 100, [100, 102]);
                }
                FbStart(f, 340.0, 1, 38037u, 5.0, target: 100); FbFinish(f, 345.0, 1, 38037u, target: 100, targets: [100]);
                Eff(346.5, 38038u, 1, 101, [101]);
                FbStart(f, 350.0, 1, 37963u, 6.0);
                FbStart(f, 350.5, 202, 37964u, 5.5, point: f.Center);
                FbStart(f, 354.5, 203, 39812u, 4.5, target: 100);
                FbFinish(f, 356.0, 1);
                FbFinish(f, 356.1, 202, 37964u);
                FbFinish(f, 359.0, 203, 39812u, target: 100, targets: [100]);

                // RainingCats
                FbStart(f, 365.0, 1, 39611u, 6.0);
                f.Frame(366.0, packet: new MechanicEventTether(202, 89u, 100), native: () => f.Region.Tether(202, 89u, 100));
                f.Frame(367.0, compare: true);
                FbFinish(f, 371.0, 1);
                Eff(371.1, 38045u, 202, 100, [100]); Eff(371.2, 38047u, 202, 102, [102, 104]);
                for (var r = 1; r <= 3; ++r)
                {
                    var rt = 372.0 + (r - 1) * 5.5;
                    FbStart(f, rt, 1, r < 3 ? 39612u : 39613u, 5.0);
                    FbFinish(f, rt + 5.0, 1);
                    Eff(rt + 5.1, 38045u, 202, 100, [100]); Eff(rt + 5.2, 38047u, 202, 102, [102, 104]);
                }

                // PredaceousPounce
                FbStart(f, 390.0, 1, 37957u, 3.0); FbFinish(f, 393.0, 1);
                FbStart(f, 394.0, 202, 38026u, 3.0, point: f.Center + new Vector3(0f, 0f, -10f));
                f.Frame(395.0, compare: true);
                FbFinish(f, 397.0, 202, 38025u);
            }
        }
    }

    private static void M02SHoneyBLovelyFullTest()
    {
        using var f = DtSavFixture(DawntrailSavageCatalog.M02SHoneyBLovely);
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center)); // Helper
        f.Actors.Add(Cll1Fixture.Actor(210, 0x422Fu, f.Center + new Vector3(8f, 0f, 0f))); // Sweetheart
        f.Actors.Add(Cll1Fixture.Actor(220, 0x422Eu, f.Center + new Vector3(-12f, 0f, 0f))); // Groupbee
        f.Actors.Add(Cll1Fixture.Actor(230, 0x1EBAA1u, f.Center + new Vector3(-4f, 0f, 4f))); // PoisonVoidzone
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M02S active");

        void Eff(double at, uint aid, ulong caster, ulong target = 0, params ulong[] targets)
            => f.EffectAt(at, aid, caster, target, default, targets.Length == 0 ? [100] : targets);

        // CallMeHoney
        FbStart(f, 5.2, 1, 37251u, 5.0); FbFinish(f, 10.2, 1);

        void StageEff(double t0, bool outFirst)
        {
            Eff(t0, outFirst ? 37297u : 37300u, 201);
            for (var c = 0; c < 4; ++c) Eff(t0 + 1.0 + c * 0.2, 37299u, 201);
            Eff(t0 + 2.5, 37298u, 201);
            Eff(t0 + 5.8, outFirst ? 37300u : 37297u, 201);
        }

        // DropSplashOfVenom (pairs = 37253) + Beeline (37255)
        FbStart(f, 12.0, 1, 37253u, 5.0); FbFinish(f, 17.0, 1);
        FbStart(f, 20.0, 1, 37255u, 5.5);
        f.Frame(22.0, compare: true);
        FbFinish(f, 25.5, 1); Eff(26.2, 39625u, 201);
        for (var k = 0; k < 4; ++k) Eff(28.0 + k * 0.05, 37258u, 201, (ulong)(100 + k), [(ulong)(100 + k)]);

        // DropSplashOfVenom (spread = 37252) + Twist (37254)
        FbStart(f, 30.0, 1, 37252u, 5.0); FbFinish(f, 35.0, 1);
        FbStart(f, 37.0, 1, 37254u, 5.5);
        f.Frame(38.5, compare: true);
        FbFinish(f, 42.5, 1); Eff(43.2, 39626u, 201);
        for (var k = 0; k < 8; ++k) Eff(45.0 + k * 0.05, 37257u, 201, (ulong)(100 + k), [(ulong)(100 + k)]);

        // StingingSlash / KillerSting
        FbStart(f, 48.0, 1, 37275u, 4.0); FbFinish(f, 52.0, 1); Eff(53.0, 37277u, 201);

        // Beat1 + StageCombo + Fracture1 + Heartsick1
        FbStart(f, 56.0, 1, 39972u, 2.0);
        f.Change(100, a => a with { Statuses = [new(3923u, 0, 1, f.Native.Now.AddSeconds(40))] }); // 1 heart
        f.Change(101, a => a with { Statuses = [new(3925u, 0, 1, f.Native.Now.AddSeconds(40))] }); // 3 hearts
        f.Frame(57.0, compare: true);
        FbFinish(f, 58.0, 1);
        Eff(64.3, 39551u, 201);
        FbStart(f, 66.0, 1, 37292u, 5.0);
        f.Frame(68.0, compare: true);
        FbFinish(f, 71.0, 1); StageEff(72.2, true);
        FbStart(f, 80.0, 1, 37279u, 4.0); FbFinish(f, 84.0, 1);
        FbStart(f, 85.0, 201, 37283u, 5.0, point: f.Center + new Vector3(5f, 0f, 0f));
        f.Frame(86.0, compare: true);
        for (var m = 0; m < 11; ++m) Eff(88.0 + m * 0.5, 37283u, 201);
        FbStart(f, 94.0, 1, 39805u, 3.0); FbFinish(f, 97.0, 1); Eff(98.0, 39806u, 201);
        f.Frame(99.0, packet: new MechanicEventPlayActionTimeline(210, 0x11D3), native: () => f.Region.PlayActionTimeline(210, 0x11D3)); // Sweethearts active
        f.Frame(99.5, compare: true);
        FbStart(f, 102.0, 1, 37279u, 4.0); FbFinish(f, 106.0, 1);
        f.Frame(106.5, packet: new MechanicEventIcon(517u, 100, 100), native: () => f.Region.Icon(100, 517u, 100));
        f.Frame(107.5, compare: true);
        Eff(112.0, 37280u, 201, 100, [100, 102]);
        FbStart(f, 114.0, 1, 37293u, 5.0); FbFinish(f, 119.0, 1); StageEff(120.2, false);
        FbStart(f, 128.0, 1, 37263u, 5.0); FbFinish(f, 133.0, 1);

        // KillerSting TB
        FbStart(f, 136.0, 1, 37276u, 4.0); FbFinish(f, 140.0, 1); Eff(141.0, 37278u, 201, 100, [100, 101]);

        // AlarmPheromones1 (PlayActionTimeline 0x11D1 -> BlindingLoveBait)
        FbStart(f, 144.0, 1, 37245u, 3.0); FbFinish(f, 147.0, 1);
        f.Frame(148.0, packet: new MechanicEventPlayActionTimeline(220, 0x11D1), native: () => f.Region.PlayActionTimeline(220, 0x11D1));
        FbStart(f, 148.5, 220, 39629u, 2.5);
        f.Frame(149.0, compare: true);
        FbFinish(f, 151.0, 220, 39629u);
        for (var k = 1; k < 16; ++k) Eff(151.0 + k * 0.2, 39629u, 220);

        // Beat2 (abbreviated to Heartsick2 + Heartsore + Fracture2)
        FbStart(f, 160.0, 1, 39973u, 2.0); FbFinish(f, 162.0, 1); Eff(168.3, 39975u, 201);
        FbStart(f, 170.0, 1, 39688u, 5.0); FbFinish(f, 175.0, 1);
        FbStart(f, 178.0, 1, 37279u, 4.0); FbFinish(f, 182.0, 1);
        f.Frame(182.5, packet: new MechanicEventIcon(517u, 100, 100), native: () => f.Region.Icon(100, 517u, 100));
        f.Frame(183.0, packet: new MechanicEventIcon(515u, 104, 104), native: () => f.Region.Icon(104, 515u, 104));
        FbStart(f, 185.0, 201, 37283u, 5.0, point: f.Center + new Vector3(0f, 0f, 5f));
        f.Frame(186.0, compare: true);
        Eff(189.0, 37280u, 201, 100, [100, 102]);
        Eff(192.0, 37281u, 201, 104, [104]);
        Eff(194.0, 37283u, 201);
        FbStart(f, 196.0, 1, 39692u, 5.5); FbFinish(f, 201.5, 1); Eff(202.2, 39697u, 201);
        for (var k = 0; k < 8; ++k) Eff(204.0 + k * 0.05, 39694u, 201, (ulong)(100 + k), [(ulong)(100 + k)]);
        FbStart(f, 206.0, 1, 37263u, 5.0); FbFinish(f, 211.0, 1);

        // AlarmPheromones2 (PoisonStingBait + Voidzone + BeeSting)
        FbStart(f, 214.0, 1, 37252u, 5.0); FbFinish(f, 219.0, 1);
        FbStart(f, 221.0, 1, 37245u, 3.0); FbFinish(f, 224.0, 1);
        FbStart(f, 226.0, 1, 37268u, 4.7);
        f.Frame(227.0, packet: new MechanicEventIcon(234u, 100, 100), native: () => f.Region.Icon(100, 234u, 100));
        f.Frame(228.0, compare: true);
        FbFinish(f, 230.7, 1);
        for (var p = 0; p < 8; ++p) Eff(232.0 + p * 0.5, 37267u, 201);
        FbStart(f, 238.0, 1, 37288u, 4.0);
        FbStart(f, 238.5, 201, 37289u, 4.5, target: 100);
        FbFinish(f, 242.0, 1);
        FbFinish(f, 243.0, 201, 37289u, target: 100, targets: [100]);
        FbStart(f, 245.0, 1, 37275u, 4.0); FbFinish(f, 249.0, 1); Eff(250.0, 37277u, 201);
        FbStart(f, 253.0, 1, 37255u, 5.5); FbFinish(f, 258.5, 1); Eff(259.2, 39625u, 201);
        for (var k = 0; k < 8; ++k) Eff(261.0 + k * 0.05, 37257u, 201, (ulong)(100 + k), [(ulong)(100 + k)]);

        // Beat3 -> BigBurst
        FbStart(f, 265.0, 1, 39974u, 2.0);
        f.Change(100, a => a with { Statuses = [new(3934u, 0, 1, f.Native.Now.AddSeconds(14))] });
        f.Change(104, a => a with { Statuses = [new(3934u, 0, 1, f.Native.Now.AddSeconds(46))] });
        FbFinish(f, 267.0, 1); Eff(273.3, 39976u, 201);
        f.Frame(274.0, compare: true);
        FbStart(f, 275.0, 1, 39689u, 5.0); FbFinish(f, 280.0, 1);
        FbStart(f, 282.0, 1, 37292u, 5.0); FbFinish(f, 287.0, 1); StageEff(288.2, true);
        for (var b = 0; b < 4; ++b) Eff(295.8 + b * 0.1, 37302u, 201, (ulong)(100 + b), [(ulong)(100 + b)]);
        FbStart(f, 297.0, 201, 37283u, 4.0, point: f.Center);
        f.Frame(298.0, compare: true);
        FbStart(f, 300.0, 1, 37293u, 5.0);
        FbFinish(f, 301.0, 201, 37283u);
        FbFinish(f, 305.0, 1); StageEff(306.2, false);
        for (var b = 4; b < 8; ++b) Eff(313.8 + (b - 4) * 0.1, 37302u, 201, (ulong)(100 + b), [(ulong)(100 + b)]);
        FbStart(f, 315.0, 201, 37283u, 2.0, point: f.Center); FbFinish(f, 317.0, 201, 37283u);
        FbStart(f, 319.0, 1, 39693u, 5.5); FbFinish(f, 324.5, 1); Eff(325.2, 39696u, 201);
        for (var k = 0; k < 4; ++k) Eff(327.0 + k * 0.05, 39695u, 201, (ulong)(100 + k), [(ulong)(100 + k)]);
        FbStart(f, 329.0, 1, 37263u, 5.0); FbFinish(f, 334.0, 1);

        // TB + RottenHeart
        FbStart(f, 338.0, 1, 37275u, 4.0); FbFinish(f, 342.0, 1); Eff(343.0, 37277u, 201);
        FbStart(f, 348.0, 1, 37290u, 1.0);
        f.Change(100, a => a with { Statuses = [new(3932u, 0, 1, f.Native.Now.AddSeconds(12))] }); // BeelovedVenomA
        f.Change(101, a => a with { Statuses = [new(3933u, 0, 1, f.Native.Now.AddSeconds(12))] }); // BeelovedVenomB
        FbFinish(f, 349.0, 1); Eff(352.6, 37330u, 201);
        f.Frame(354.0, compare: true);
        FbStart(f, 360.0, 1, 37251u, 5.0); FbFinish(f, 365.0, 1); Eff(365.5, 37291u, 201);
        Check(f.Native.DawntrailSavageTimeline!.StateId == 0xB0020u || f.Native.DawntrailSavageTimeline.StateId == 0xB0010u,
            $"M02S RottenHeart progression actual={f.Native.DawntrailSavageTimeline.StateId:X}");
    }

    private static void M03SBruteBomberFullTest()
    {
        using var f = DtSavFixture(DawntrailSavageCatalog.M03SBruteBomber);
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center)); // Helper
        f.Actors.Add(Cll1Fixture.Actor(210, 0x42CBu, f.Center + new Vector3(15f, 0f, 0f))); // BruteDistortion 1
        f.Actors.Add(Cll1Fixture.Actor(211, 0x42CBu, f.Center + new Vector3(-15f, 0f, 0f))); // BruteDistortion 2
        f.Actors.Add(Cll1Fixture.Actor(220, 0x42C7u, f.Center + new Vector3(0f, 0f, 10f))); // LitFuse
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M03S active");

        void Eff(double at, uint aid, ulong caster, ulong target = 0, params ulong[] targets)
            => f.EffectAt(at, aid, caster, target, default, targets.Length == 0 ? [100] : targets);

        // BrutalImpact x4 + KnuckleSandwich x4
        FbStart(f, 6.2, 1, 37925u, 5.0); FbFinish(f, 11.2, 1);
        for (var i = 0; i < 3; ++i) Eff(12.2 + i * 1.1, 37926u, 201);
        FbStart(f, 15.0, 1, 37923u, 5.0, target: 100);
        f.Frame(17.0, compare: true);
        FbFinish(f, 20.0, 1, 37923u, target: 100);
        for (var i = 0; i < 3; ++i) Eff(21.1 + i * 1.1, 37924u, 201, 100, [100, 101]);

        // Lariat + Diveboom (prox)
        FbStart(f, 26.0, 1, 37848u, 6.2);
        f.Frame(28.0, compare: true);
        FbFinish(f, 32.2, 1); Eff(33.0, 37864u, 201);
        FbStart(f, 36.0, 1, 37854u, 7.2);
        f.Frame(38.0, compare: true);
        FbFinish(f, 43.2, 1); Eff(44.0, 37868u, 201);
        for (var k = 0; k < 8; ++k) Eff(46.0 + k * 0.05, 37859u, 201, (ulong)(100 + k), [(ulong)(100 + k)]);

        // BrutalImpact + BarbarousBarrage1 (towers + KB + Mist)
        FbStart(f, 50.0, 1, 37925u, 5.0); FbFinish(f, 55.0, 1);
        for (var i = 0; i < 3; ++i) Eff(56.0 + i * 1.1, 37926u, 201);
        FbStart(f, 62.0, 1, 37883u, 4.0); FbFinish(f, 66.0, 1);
        FbStart(f, 67.0, 201, 38542u, 4.0, point: f.Center + new Vector3(0f, 0f, -8f));
        FbStart(f, 67.0, 201, 38542u, 4.0, point: f.Center + new Vector3(0f, 0f, 8f));
        f.Frame(69.0, compare: true);
        Eff(72.0, 38542u, 201); Eff(75.0, 38542u, 201); Eff(78.0, 37884u, 201);
        FbStart(f, 79.0, 1, 37886u, 4.0, rot: 0f);
        f.Frame(80.0, compare: true);
        Eff(81.0, 38543u, 201);
        FbFinish(f, 83.0, 1, 37886u);

        // DopingLariat -> Diveboom -> BrutalImpact x6 -> KnuckleSandwich x6
        FbStart(f, 88.0, 1, 37895u, 4.0); FbFinish(f, 92.0, 1);
        FbStart(f, 115.0, 1, 37850u, 6.2); FbFinish(f, 121.2, 1); Eff(122.0, 37865u, 201);
        FbStart(f, 125.0, 1, 37857u, 7.2);
        f.Frame(127.0, compare: true);
        FbFinish(f, 132.2, 1); Eff(133.0, 37878u, 201);
        for (var k = 0; k < 4; ++k) Eff(135.0 + k * 0.05, 37858u, 201, (ulong)(100 + k), [(ulong)(100 + k)]);
        FbStart(f, 139.0, 1, 37925u, 5.0); FbFinish(f, 144.0, 1);
        for (var i = 0; i < 5; ++i) Eff(145.0 + i * 1.1, 37926u, 201);
        FbStart(f, 152.0, 1, 37923u, 5.0, target: 100); FbFinish(f, 157.0, 1, 37923u, target: 100);
        for (var i = 0; i < 5; ++i) Eff(158.1 + i * 1.1, 37924u, 201, 100, [100, 101]);

        // TagTeam (2 clone rects + tether -> Clipper safe spot union!)
        FbStart(f, 166.0, 1, 37863u, 4.0); FbFinish(f, 170.0, 1);
        FbStart(f, 172.0, 1, 37861u, 7.0);
        FbStart(f, 174.0, 210, 39732u, 6.0, point: f.Center + new Vector3(15f, 0f, 0f), rot: -90f * MathF.PI / 180f);
        FbStart(f, 174.0, 211, 39733u, 6.0, point: f.Center + new Vector3(-15f, 0f, 0f), rot: 90f * MathF.PI / 180f);
        f.Frame(175.0, compare: false, packet: new MechanicEventTether(210, 274u, 100), native: () => f.Region.Tether(210, 274u, 100));
        // Upstream TagTeam.cs:21-47 populates _safespot[slot] on 1st ActiveAOEs call while returning local null; BossMod render loop primes it before next frame.
        _ = ((BossMod.Components.GenericAOEs)f.Source!.Components.First(c => c.GetType().Name == "TagTeamLariatCombo")).ActiveAOEs(0, f.Viewer!);
        f.Frame(176.0, compare: true);
        FbFinish(f, 179.0, 1);
        FbFinish(f, 180.0, 210, 39732u);
        FbFinish(f, 180.1, 211, 39733u);
        FbStart(f, 182.0, 210, 39734u, 3.1, point: f.Center + new Vector3(-15f, 0f, 0f), rot: 90f * MathF.PI / 180f);
        FbStart(f, 182.1, 211, 39735u, 3.1, point: f.Center + new Vector3(15f, 0f, 0f), rot: -90f * MathF.PI / 180f);
        FbFinish(f, 185.1, 210, 39734u);
        FbFinish(f, 185.2, 211, 39735u);

        // Lariat + BrutalImpact x6 + FinalFusedown + Diveboom
        FbStart(f, 188.0, 1, 37848u, 6.2); FbFinish(f, 194.2, 1); Eff(195.0, 37866u, 201);
        FbStart(f, 198.0, 1, 37925u, 5.0); FbFinish(f, 203.0, 1);
        for (var i = 0; i < 5; ++i) Eff(204.0 + i * 1.1, 37926u, 201);
        FbStart(f, 212.0, 1, 37894u, 4.0);
        f.Change(100, a => a with { Statuses = [new(3999u, 0, 1, f.Native.Now.AddSeconds(12))] });
        f.Change(101, a => a with { Statuses = [new(3999u, 0, 1, f.Native.Now.AddSeconds(17))] });
        FbStart(f, 213.0, 220, 37889u, 8.0, point: f.Center + new Vector3(0f, 0f, 8f));
        FbFinish(f, 216.0, 1);
        f.Frame(218.0, compare: true);
        for (var i = 0; i < 8; ++i) Eff(224.0 + i * 0.5, i < 4 ? 37889u : 37890u, 220);
        FbStart(f, 229.0, 1, 37854u, 7.2); FbFinish(f, 236.2, 1); Eff(237.0, 37868u, 201);
        for (var k = 0; k < 8; ++k) Eff(239.0 + k * 0.05, 37859u, 201, (ulong)(100 + k), [(ulong)(100 + k)]);

        // Fusefield (MapEffect index 0x13)
        FbStart(f, 245.0, 1, 37870u, 4.0); FbFinish(f, 249.0, 1);
        f.Frame(249.5, packet: new MechanicEventMapEffect(0x13, 0x00020001u), native: () => f.Region.MapEffect(0x13, 0x00020001u));
        FbStart(f, 251.0, 1, 37871u, 3.0); FbFinish(f, 254.0, 1);
        f.Frame(254.5, packet: new MechanicEventMapEffect(0x13, 0x00200010u), native: () => f.Region.MapEffect(0x13, 0x00200010u));
        for (var x = 83f; x <= 117f; x += 2.3f)
            for (var z = 83f; z <= 117f; z += 2.3f)
            {
                var distCenter = MathF.Sqrt((x - 100f) * (x - 100f) + (z - 100f) * (z - 100f));
                if (MathF.Abs(distCenter - 5f) > 0.05f && MathF.Abs(MathF.Abs(x - 100f) - 15f) > 0.05f && MathF.Abs(MathF.Abs(z - 100f) - 15f) > 0.05f)
                    Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M03S FuseField InBounds mismatch at ({x:F2},{z:F2})");
            }
        f.Actors.Add(Cll1Fixture.Actor(250, 0x42CAu, f.Center + new Vector3(0f, 0f, 5f))); // SinisterSpark
        f.Frame(255.0, packet: new MechanicEventTether(250, 273u, 100), native: () => f.Region.Tether(250, 273u, 100));
        f.Frame(256.0, compare: true);
        f.Frame(260.0, packet: new MechanicEventMapEffect(0x13, 0x00080004u), native: () => f.Region.MapEffect(0x13, 0x00080004u));
        Check(!f.Native.m03sFusefieldActive, "Fusefield cleared on MapEffect 0x00080004");
        Check(f.Native.DawntrailSavageTimeline!.StateId == 0x1A0000u, $"Expected Knuckle 0x1A0000 actual={f.Native.DawntrailSavageTimeline.StateId:X}");
    }
}
