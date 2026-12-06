using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Dawntrail.Savage.M05SDancingGreen;
using BossMod.Dawntrail.Savage.M07SBruteAbombinator;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDawntrailSavageP2(Action<string, Action> run)
    {
        run("DawntrailSavageP2 Lumina CFC BNpcName Action ExtraCastTime and Arena Bounds parity", DawntrailSavageP2Client);
        run("DawntrailSavageP2 M05S DancingGreen full mechanics DeepCut FlipAB SnapTwist Disco12 GetDown LetsDanceRemix Waves Beats Hustle parity", M05SDancingGreenFullTest);
        run("DawntrailSavageP2 M07S BruteAbombinator full mechanics Swing Smash AddPhase QuarrySwamp Seeds Tendrils Impact NeoKB Glower Lariat Slaminator parity", M07SBruteAbombinatorFullTest);
    }

    private static void DtSavP2EffectRot(CastrumFixture f, double at, uint aid, ulong src, ushort rotInt, ulong mainTarget, params ulong[] targets)
        => f.Frame(at,
            packet: new MechanicEventActionEffect(src, 1, aid, mainTarget, 0f, default, (uint)(at * 100), 0, rotInt,
                targets.Select(id => new MechanicActionEffectTarget(id, new ulong[8])).ToArray()),
            native: () => f.Region.Effect(src, aid, mainTarget, default, (uint)(at * 100), rotInt, targets.Length, targets));

    private static void DawntrailSavageP2Client()
    {
        Initialize();

        var cfc1020 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1020);
        Check(cfc1020.HasValue && cfc1020.Value.TerritoryType.RowId == 1257, "Lumina CFC 1020 -> T1257 (M05SDancingGreen)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13778) is { } n5 && !string.IsNullOrEmpty(n5.Singular.ToString()), "Lumina BNpcName 13778 M05SDancingGreen");

        var cfc1024 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1024);
        Check(cfc1024.HasValue && cfc1024.Value.TerritoryType.RowId == 1261, "Lumina CFC 1024 -> T1261 (M07SBruteAbombinator)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13756) is { } n7 && !string.IsNullOrEmpty(n7.Singular.ToString()), "Lumina BNpcName 13756 M07SBruteAbombinator");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            // M05S
            [42834u] = 5, [42836u] = 5,
            // M07S
            [42334u] = 35, [42368u] = 35, [42333u] = 35, [42367u] = 35, [42401u] = 35, [42400u] = 35,
            [42380u] = 38, [42383u] = 38, [42385u] = 38, [42402u] = 38, [42411u] = 38, [42384u] = 38, [42412u] = 38, [42381u] = 38, [42382u] = 38,
            [42335u] = 10, [42336u] = 10, [42349u] = 10, [42413u] = 10,
            [42359u] = 20,
            [42373u] = 13, [43338u] = 13, [42377u] = 13,
            [42407u] = 5, [42409u] = 5,
        };

        foreach (var def in new[] { DawntrailSavageCatalog.M05SDancingGreen, DawntrailSavageCatalog.M07SBruteAbombinator })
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

        // M05S square arena bounds parity
        using (var f5 = DtSavFixture(DawntrailSavageCatalog.M05SDancingGreen))
        {
            f5.Frame(0);
            for (var x = 78f; x <= 122f; x += 2.3f)
                for (var z = 78f; z <= 122f; z += 2.3f)
                    Check(f5.Source!.Arena.InBounds(new(x, z)) == f5.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M05S InBounds mismatch at ({x:F1},{z:F1})");
        }

        // M07S default + knockback + rect arena bounds parity
        using (var f7 = DtSavFixture(DawntrailSavageCatalog.M07SBruteAbombinator))
        {
            f7.Frame(0);
            for (var x = 78f; x <= 122f; x += 2.3f)
                for (var z = 78f; z <= 122f; z += 2.3f)
                    Check(f7.Source!.Arena.InBounds(new(x, z)) == f7.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M07S default InBounds mismatch at ({x:F1},{z:F1})");
        }
    }

    private static void M05SDancingGreenFullTest()
    {
        using var f = DtSavFixture(DawntrailSavageCatalog.M05SDancingGreen);
        for (var i = 0; i < 8; ++i)
        {
            var slot = i;
            f.Change((ulong)(100 + i), a => a with { Name = $"P{slot}" });
        }
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center)); // Helper 1
        f.Actors.Add(Cll1Fixture.Actor(202, 0x233Cu, f.Center)); // Helper 2
        f.Actors.Add(Cll1Fixture.Actor(210, 0x47BAu, f.Center + new Vector3(10f, 0f, 0f))); // Frogtourage 1
        f.Actors.Add(Cll1Fixture.Actor(211, 0x47BAu, f.Center + new Vector3(-10f, 0f, 0f))); // Frogtourage 2
        f.Actors.Add(Cll1Fixture.Actor(212, 0x47BAu, f.Center + new Vector3(0f, 0f, 10f))); // Frogtourage 3
        f.Actors.Add(Cll1Fixture.Actor(213, 0x47BAu, f.Center + new Vector3(0f, 0f, -10f))); // Frogtourage 4
        f.Actors.Add(Cll1Fixture.Actor(220, 0x47BBu, new Vector3(102.5f, 0f, 107.5f))); // Spotlight 1
        f.Actors.Add(Cll1Fixture.Actor(221, 0x47BBu, new Vector3(115f, 0f, 115f))); // Spotlight 2
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M05S active");

        void Eff(double at, uint aid, ulong caster, ulong target = 0, params ulong[] targets)
            => f.EffectAt(at, aid, caster, target, default, targets.Length == 0 ? [100] : targets);

        void Icon(double at, ulong target, uint icon)
            => f.Frame(at, packet: new MechanicEventIcon(icon, target, target), native: () => f.Region.Icon(target, icon, target));

        void Map(double at, byte index, uint state)
            => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));

        void Timeline(double at, ulong actorId, ushort tid)
            => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actorId, tid), native: () => f.Region.PlayActionTimeline(actorId, tid));

        // 1. DeepCut 1 (t=9.1s)
        f.Frame(9.5);
        Icon(9.6, 100, 471u);
        Icon(9.7, 101, 471u);
        f.Frame(11.0, compare: true);
        Eff(15.2, 42786u, 201, 100, [100]);

        // 2. FlipToABSideSnapTwist (A side + 2-snap, then B side + 3-snap)
        f.Frame(23.5);
        FbStart(f, 24.0, 1, 42880u, 4.0); FbFinish(f, 28.0, 1); // A side (Role stack), activation = +16.2s = 44.2
        FbStart(f, 34.0, 1, 42792u, 5.0, rot: 90f * MathF.PI / 180f);
        f.Frame(36.0, compare: true);
        FbFinish(f, 39.0, 1); // cleave 1 done (NumCasts=1), activation - 39s = 5.2s
        FbStart(f, 39.5, 201, 42798u, 1.5); FbFinish(f, 41.0, 201); // 2nd snap? Wait: NumCasts=2
        f.Frame(41.2, compare: true); // Now - 44.2 < 5.1s -> FlipToABSide active (role stacks)!
        FbStart(f, 41.3, 201, 42799u, 2.5); FbFinish(f, 43.8, 201); // Half room cleave 2 (NumCasts=3)
        f.Frame(43.9, compare: true);
        Eff(45.0, 42883u, 201); // PlayASide resolves -> resets TwoThreeFour & FlipToABSide

        // Opposite stack kind (B side = Light party, 3-snap)
        FbStart(f, 48.0, 1, 42881u, 4.0); FbFinish(f, 52.0, 1); // act = 68.2s
        FbStart(f, 58.0, 1, 42800u, 5.0, rot: -90f * MathF.PI / 180f); FbFinish(f, 63.0, 1); // 1
        FbStart(f, 63.1, 201, 42806u, 1.2); FbFinish(f, 64.3, 201); // 42806 doesn't advance SnapTwist NumCasts
        FbStart(f, 64.4, 201, 42807u, 1.5); FbFinish(f, 65.9, 201); // NumCasts=2
        f.Frame(66.0, compare: true); // B side light party baits active!
        FbStart(f, 66.2, 201, 42808u, 2.0); FbFinish(f, 68.2, 201); // NumCasts=3
        Eff(69.5, 42884u, 201);

        // 3. CelebrateGoodTimes
        FbStart(f, 70.5, 1, 42787u, 5.0); FbFinish(f, 75.5, 1);

        // 4. DiscoInfernal1 (FunkyFloor + Spotlights1 + InsideOutOutsideIn + FlipToABSide + SnapTwist)
        FbStart(f, 84.0, 1, 42838u, 4.0); FbFinish(f, 88.0, 1);
        for (var i = 0; i < 8; ++i)
        {
            var slot = (ulong)(100 + i);
            var secs = i < 4 ? 22.0 : 33.6;
            f.Change(slot, a => a with { Statuses = [new(4461u, 0, 201, f.Native.Now.AddSeconds(secs)) { SlotIndex = 0 }] });
        }
        Timeline(89.0, 220, 0x11DC);
        Map(89.5, 0x03, 0x00020001u);
        f.Frame(90.0, compare: true);
        Eff(93.0, 42835u, 201); // Checkerboard 1 (InsideOutOutsideIn activates)
        FbStart(f, 94.0, 1, 42876u, 5.0); // InsideOutVisual1 -> Out, In
        Eff(97.0, 42835u, 201); // Checkerboard 2
        FbFinish(f, 99.0, 1);
        f.Frame(99.5, compare: true);
        Eff(101.0, 37826u, 201); // In/Out 1
        Eff(101.5, 42835u, 201); // Checkerboard 3
        Eff(103.5, 37827u, 201); // In/Out 2 -> InsideOutOutsideIn deactivates
        Eff(105.0, 42835u, 201); // Checkerboard 4
        FbStart(f, 106.0, 1, 42880u, 4.0); // Select stack kind, act = 136.3
        Eff(109.0, 42835u, 201); // Checkerboard 5
        FbFinish(f, 110.0, 1);
        for (var i = 0; i < 4; ++i) f.Change((ulong)(100 + i), a => a with { Statuses = [] }); // Spotlights 1 lose -> FinishedCount=4
        f.Frame(112.0, compare: true); // Spotlights 1 removed, order 2 spotlights remain
        Eff(113.0, 42835u, 201); // Checkerboard 6
        Eff(117.0, 42835u, 201); // Checkerboard 7
        for (var i = 4; i < 8; ++i) f.Change((ulong)(100 + i), a => a with { Statuses = [] }); // Spotlights 2 lose -> Spotlights1 exits
        Eff(121.0, 42835u, 201); // Checkerboard 8
        Eff(125.0, 42835u, 201); // Checkerboard 9
        FbStart(f, 126.0, 1, 42792u, 5.0); FbFinish(f, 131.0, 1); // Half room cleave 1
        Eff(132.0, 42835u, 201); // Checkerboard 10 -> FunkyFloor exits
        FbStart(f, 132.2, 201, 42798u, 1.2); FbFinish(f, 133.4, 201);
        FbStart(f, 133.5, 201, 42799u, 1.5); FbFinish(f, 135.0, 201); // Half room cleave 2
        f.Frame(135.5, compare: true);
        Eff(136.5, 42883u, 201); // Stack resolves

        // 5. CelebrateGoodTimes + DeepCut 2
        FbStart(f, 137.5, 1, 42787u, 5.0); FbFinish(f, 142.5, 1);
        Icon(145.0, 100, 471u);
        Eff(150.5, 42786u, 201);

        // 6. GetDown + LetsDance + WavelengthAlphaBeta
        FbStart(f, 159.0, 1, 39474u, 3.0); FbFinish(f, 162.0, 1);
        FbStart(f, 165.0, 201, 39908u, 5.2); FbFinish(f, 170.2, 201);
        Eff(170.3, 39908u, 201); // Circle AOE -> GetDownOutIn/Bait/Cone/LetsDance/Wavelength activate!
        // Assign Wavelength Alpha/Beta statuses (order 1..4) and remove matching GetDownBait
        for (var i = 0; i < 8; ++i)
        {
            var slot = (ulong)(100 + i);
            var orderDelay = 26.0 + (i / 2) * 5.0;
            f.Change(slot, a => a with { Statuses = [new((i & 1) == 0 ? 4462u : 4463u, 0, 201, f.Native.Now.AddSeconds(orderDelay)) { SlotIndex = 0 }] });
            f.Frame(170.5 + i * 0.1);
        }
        // Spawn 2 Frogtourage modelStates before comparing
        f.Change(210, a => a with { ModelState = 5 });
        f.Change(211, a => a with { ModelState = 7 });
        f.Frame(171.5, compare: true);
        for (var b = 1; b <= 8; ++b)
        {
            var bt = 170.0 + b * 2.4;
            FbStart(f, bt, 201, 42853u, 2.0, rot: b * 0.4f);
            if (b >= 2)
                Eff(bt + 0.1, (b & 1) == 0 ? 42851u : 42850u, 201);
            FbFinish(f, bt + 2.0, 201);
            Eff(bt + 2.05, 42853u, 201);
            Eff(bt + 2.1, 42852u, 201);
        }
        f.Frame(192.0, compare: true); // All 8 baits finished -> Wavelength active & LetsDance visible!
        // Check Wavelength CalcPriority match against ImportantPlayers directly
        var waveComp = f.Source!.Components.First(c => c.GetType().Name == "WavelengthAlphaBeta");
        var p0 = f.Native.Actors[100].Actor;
        foreach (var imp in f.Native.DawntrailSavageImportantPlayers(f.Native.Actors[100], DawntrailSavageCatalog.M05SDancingGreen.Rules.Single(r => r.Component == "WavelengthAlphaBeta")))
        {
            uint dummy = 0;
            var expectedPrio = waveComp.CalcPriority(0, f.Viewer!, f.Session.World.Party.FindSlot(imp.Actor.Actor.Id), f.Session.World.Actors.Find(imp.Actor.Actor.Id)!, ref dummy);
            Check((expectedPrio == BossComponent.PlayerPriority.Critical && !imp.Danger && imp.CustomColor == true)
                || (expectedPrio == BossComponent.PlayerPriority.Danger && imp.Danger),
                $"Wavelength ImportantPlayers parity for {imp.Actor.Actor.Id}");
        }
        for (var i = 0; i < 8; ++i)
        {
            Eff(192.5 + i * 2.4, 39901u, 201);
            f.Frame(192.6 + i * 2.4, compare: i < 2);
        }
        FbStart(f, 213.0, 1, 42863u, 5.0); FbFinish(f, 218.0, 1);

        // 7. FlipToABSideRideTheWaves + Beats
        FbStart(f, 228.0, 1, 42880u, 4.0); FbFinish(f, 232.0, 1); // act = +53.4 = 285.4
        Map(238.0, 0x04, 0x02000200u);
        f.Frame(238.5, compare: true);
        Eff(241.0, 42837u, 201); // Exaflare starts (1)
        FbStart(f, 242.0, 201, 42844u, 5.0, target: 102); // QuarterBeats stack
        f.Frame(243.0, compare: true);
        FbFinish(f, 247.0, 201, 42844u, target: 102);
        FbStart(f, 250.0, 201, 42846u, 5.0, target: 104); // EighthBeats spread
        f.Frame(251.0, compare: true);
        FbFinish(f, 255.0, 201, 42846u, target: 104); // Spreads/stacks 2 resolve -> InsideOutOutsideIn activates
        FbStart(f, 256.0, 1, 42876u, 3.0); FbFinish(f, 259.0, 1); // Out, In
        Eff(259.5, 37826u, 201); // In/Out 1
        Eff(260.0, 37827u, 201); // In/Out 2
        for (var w = 2; w <= 16; ++w)
            Eff(260.2 + w * 0.3, 42837u, 201);
        FbStart(f, 266.0, 1, 42792u, 5.0); FbFinish(f, 271.0, 1);
        FbStart(f, 271.5, 201, 42798u, 1.2); FbFinish(f, 272.7, 201);
        FbStart(f, 273.0, 201, 42799u, 1.5); FbFinish(f, 274.5, 201);
        Eff(275.0, 42883u, 201);

        // 8. DeepCut 3 + Celebrate + Frogtourage1 (Moonburn + QuarterBeats)
        Icon(276.5, 100, 471u);
        Eff(282.5, 42786u, 201);
        FbStart(f, 284.0, 1, 42787u, 5.0); FbFinish(f, 289.0, 1);
        FbStart(f, 300.0, 201, 42867u, 10.5, point: f.Center + new Vector3(0f, 0f, -15f), rot: 0f);
        f.Frame(300.5, compare: true);
        FbStart(f, 301.0, 202, 42844u, 5.0, target: 102);
        FbFinish(f, 306.0, 202, 42844u, target: 102);
        FbFinish(f, 310.5, 201);

        // 9. DiscoInfernal2 (Spotlights2 + BackUpDance + Flip + SnapTwist)
        FbStart(f, 314.0, 1, 42838u, 4.0); FbFinish(f, 318.0, 1);
        for (var i = 0; i < 8; ++i)
        {
            var slot = (ulong)(100 + i);
            var secs = i < 4 ? 9.5 : 19.5;
            f.Change(slot, a => a with { Statuses = [new(4461u, 0, 201, f.Native.Now.AddSeconds(secs)) { SlotIndex = 0 }] });
        }
        Timeline(319.0, 221, 0x11DC);
        FbStart(f, 320.0, 210, 42871u, 8.9);
        f.Frame(322.0, compare: true);
        for (var i = 0; i < 4; ++i) f.Change((ulong)(100 + i), a => a with { Statuses = [] });
        FbFinish(f, 328.9, 210);
        Eff(329.5, 42872u, 201); // Baits 1 resolve -> BackUpCasts=1
        FbStart(f, 333.0, 1, 42881u, 4.0); FbFinish(f, 337.0, 1);
        for (var i = 4; i < 8; ++i) f.Change((ulong)(100 + i), a => a with { Statuses = [] });
        for (var k = 0; k < 4; ++k) Eff(338.0 + k * 0.1, 42872u, 201); // BackUpCasts > 4
        FbStart(f, 342.0, 1, 42792u, 5.0); FbFinish(f, 347.0, 1);
        FbStart(f, 347.5, 201, 42798u, 1.2); FbFinish(f, 348.7, 201);
        FbStart(f, 349.0, 201, 42799u, 1.5); FbFinish(f, 350.5, 201);
        Eff(351.5, 42884u, 201);

        // 10. CelebrateGoodTimes + GetDownLetsDanceRemix (First=false, multi-target rotationInt tiebreak + 4-dir Remix!)
        FbStart(f, 353.0, 1, 42787u, 5.0); FbFinish(f, 358.0, 1);
        FbStart(f, 366.0, 1, 39474u, 3.0); FbFinish(f, 369.0, 1);
        FbStart(f, 372.0, 201, 39908u, 5.2); FbFinish(f, 377.2, 201);
        Eff(377.3, 39908u, 201); // LetsDanceRemix activates & GetDownBait.First=false!
        f.Change(210, a => a with { ModelState = 31 }); // East (+90°)
        f.Change(211, a => a with { ModelState = 5 });  // West (-90°, opposite East => 5f shift!)
        f.Change(212, a => a with { ModelState = 32 }); // North (180°)
        f.Change(213, a => a with { ModelState = 7 });  // South (0°)
        f.Frame(377.5, compare: true);
        // Exercise BOTH single-target AND multi-target rotationInt tiebreak in GetDownBait (First=false)!
        Eff(377.6, 42852u, 201, 100, [100]); // single-target remove 100
        Eff(377.65, 42853u, 201); // cone 1
        DtSavP2EffectRot(f, 377.8, 42852u, 201, 49152, 101, [101, 102]); // multi-target closest to ~90° removes 101 (at +2,+2) vs 102 (at -2,+2)
        Eff(377.85, 42853u, 201); // cone 2
        f.Frame(377.9, compare: true);
        for (var b = 3; b <= 8; ++b)
        {
            var bt = 372.0 + b * 2.4;
            FbStart(f, bt, 201, 42853u, 2.0, rot: b * 0.3f);
            Eff(bt + 0.1, (b & 1) == 0 ? 42851u : 42850u, 201);
            FbFinish(f, bt + 2.0, 201);
            Eff(bt + 2.05, 42853u, 201);
            Eff(bt + 2.1, 42852u, 201, 100, [100]);
        }
        f.Frame(398.0, compare: true); // LetsDanceRemix active with danger + global hints ("East -> West -> North -> South")!
        for (var c = 1; c <= 8; ++c)
            Eff(399.0 + c * 1.5, 41877u, 201);
        FbStart(f, 412.0, 1, 42864u, 5.0); FbFinish(f, 417.0, 1);

        // 11. Frogtourage2 (DoTheHustle) -> FunkyFloor2
        FbStart(f, 440.0, 210, 42869u, 5.0, rot: 0f);
        FbStart(f, 440.0, 211, 42870u, 5.0, rot: MathF.PI);
        f.Frame(442.0, compare: true);
        FbFinish(f, 445.0, 210); FbFinish(f, 445.05, 211);
        Eff(445.1, 42869u, 210); // DoTheHustle NumCasts=1
        Check(f.Native.DawntrailSavageTimeline!.StateId == 0xE0010u,
            $"Expected Frogtourage2 Cleaves 2 state 0xE0010 actual={f.Native.DawntrailSavageTimeline.StateId:X}");
    }

    private static void M07SBruteAbombinatorFullTest()
    {
        using var f = DtSavFixture(DawntrailSavageCatalog.M07SBruteAbombinator);
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center)); // Helper 1
        f.Actors.Add(Cll1Fixture.Actor(202, 0x233Cu, f.Center + new Vector3(4f, 0f, 0f))); // Helper 2
        f.Actors.Add(Cll1Fixture.Actor(210, 0x4784u, f.Center + new Vector3(0f, 0f, -8f)) with { HitboxRadius = 3.4f }); // BloomingAbomination 1
        f.Actors.Add(Cll1Fixture.Actor(211, 0x4784u, f.Center + new Vector3(8f, 0f, 0f)) with { HitboxRadius = 3.4f }); // BloomingAbomination 2
        f.Actors.Add(Cll1Fixture.Actor(220, 0x4785u, f.Center + new Vector3(-20f, 0f, 0f)) with { Rotation = 90f * MathF.PI / 180f }); // Wall
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M07S active");

        // Verify BloomingAbomination priority & DawntrailSavageDrawEnemies parity
        var aiPrio = new AIHints();
        foreach (var actor in f.Session.World.Actors) aiPrio.PotentialTargets.Add(new(actor, -3, false));
        f.Source!.GetType().GetMethod("CalculateModuleAIHints", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(f.Source, [0, f.Viewer, default(PartyRolesConfig.Assignment), aiPrio]);
        foreach (var enemy in aiPrio.PotentialTargets)
            Check(enemy.Priority == f.Native.TargetPriority(f.Native.Actors[enemy.Actor.InstanceID].Actor),
                $"M07S TargetPriority mismatch for {enemy.Actor.InstanceID}");
        Check(f.Native.DawntrailSavageDrawEnemies().Select(e => e.Actor.Actor.Id).OrderBy(x => x).SequenceEqual([1UL, 210UL, 211UL]),
            "M07S DrawEnemies includes boss + BloomingAbomination adds");

        void Eff(double at, uint aid, ulong caster, ulong target = 0, params ulong[] targets)
            => f.EffectAt(at, aid, caster, target, default, targets.Length == 0 ? [100] : targets);

        void Icon(double at, ulong target, uint icon)
            => f.Frame(at, packet: new MechanicEventIcon(icon, target, target), native: () => f.Region.Icon(target, icon, target));

        void Map(double at, byte index, uint state)
            => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));

        void Tether(double at, ulong src, uint tid, ulong tgt, bool cancel = false)
        {
            f.Change(src, a => a with { Tethers = cancel ? [] : [new ReplayTether((ushort)tid, tgt)] });
            f.Frame(at, compare: true);
        }

        // 1. BrutalImpact x6 (t=5.2s)
        FbStart(f, 5.2, 1, 42331u, 5.0); FbFinish(f, 10.2, 1);
        for (var i = 0; i < 6; ++i) Eff(11.0 + i * 0.9, 42332u, 1);

        // 2. StoneRingerBrutalSmash (Circle + SmashHere closest)
        FbStart(f, 20.0, 1, 42333u, 2.0); FbFinish(f, 22.0, 1);
        FbStart(f, 27.9, 1, 42335u, 3.0);
        FbStart(f, 27.95, 201, 42337u, 4.0);
        f.Frame(29.5, compare: true);
        FbFinish(f, 30.9, 1);
        FbFinish(f, 31.95, 201); // BrutalSwing done
        f.Frame(32.5, compare: true);
        Eff(33.1, 42342u, 1, 100, [100, 101]);

        // 3. AddPhase1: SporeSac -> Pollen -> SinisterSeeds (+TendrilsPrediction/Bait/Real + Impact) -> Roots -> Interrupt -> QuarrySwamp
        FbStart(f, 39.0, 1, 42345u, 3.0); FbFinish(f, 42.0, 1);
        FbStart(f, 43.0, 201, 42346u, 4.0);
        f.Frame(45.0, compare: true);
        FbFinish(f, 47.0, 201); Eff(47.1, 42346u, 201);
        FbStart(f, 48.0, 201, 42347u, 4.0); FbFinish(f, 52.0, 201); Eff(52.7, 42347u, 201);
        FbStart(f, 53.0, 201, 42350u, 7.0, target: 100);
        FbStart(f, 53.0, 202, 42353u, 3.0);
        f.Frame(54.0, compare: true);
        FbFinish(f, 56.0, 202); for (var i = 0; i < 13; ++i) Eff(56.1 + i * 0.05, 42353u, 202);
        FbFinish(f, 60.0, 201, 42350u, target: 100); // SinisterFinished=1 + Impact activates + TendrilsPrediction spawns!
        f.Frame(60.5, compare: true);
        FbStart(f, 61.5, 201, 42352u, 3.0, point: f.Actors[0].Position); // Tendrils real -> Prediction cleared
        f.Frame(62.5, compare: true);
        Eff(64.1, 42355u, 201); // Impact resolves
        FbFinish(f, 64.5, 201); // Tendrils resolve
        FbStart(f, 66.0, 201, 42354u, 3.0); FbFinish(f, 69.0, 201); Eff(70.0, 42354u, 201);
        // AddInterruptHint priority: CrossingCrosswinds + WindingWildwinds (donut wins!)
        FbStart(f, 70.5, 210, 43278u, 7.0);
        f.Frame(70.7, compare: true);
        Check(f.Native.DawntrailSavageInterruptTargets().Select(a => a.Actor.Id).SequenceEqual([210UL]), "Cross interrupt target 210");
        FbStart(f, 71.0, 211, 43277u, 7.0); // Donut takes interrupt priority over Cross!
        f.Frame(71.5, compare: true);
        Check(f.Native.DawntrailSavageInterruptTargets().Select(a => a.Actor.Id).SequenceEqual([211UL]), "Donut overrides cross interrupt target -> 211");
        FbFinish(f, 77.5, 210); FbFinish(f, 78.0, 211);
        FbStart(f, 88.0, 1, 42357u, 4.0);
        f.Frame(90.0, compare: true);
        FbFinish(f, 92.0, 1); Eff(92.1, 42357u, 1);

        // 4. ExplosionsStoneringer -> PulpSmash (Icon 161) + ItCameFromTheDirt + TheUnpotted
        FbStart(f, 99.0, 201, 42358u, 9.0, point: f.Center + new Vector3(-10f, 0f, 0f));
        FbStart(f, 99.0, 202, 42358u, 9.0, point: f.Center + new Vector3(10f, 0f, 0f));
        f.Frame(101.0, compare: true); // Explosion MaxDangerColor=1 test!
        FbFinish(f, 104.0, 201); Eff(104.1, 42358u, 201);
        FbStart(f, 105.0, 1, 42334u, 2.0); FbFinish(f, 105.3, 1);
        Eff(106.5, 42358u, 201); Eff(108.0, 42358u, 202); FbFinish(f, 108.1, 202);
        FbStart(f, 112.0, 1, 42336u, 3.0);
        FbStart(f, 112.1, 201, 42338u, 4.0);
        FbFinish(f, 115.0, 1); FbFinish(f, 116.1, 201);
        Eff(117.3, 42341u, 1, 104, [104, 101]);
        Icon(120.0, 102, 161u);
        f.Frame(121.0, compare: true);
        Eff(125.0, 42361u, 201, 102, [100, 101, 102, 103, 104, 105, 106, 107]);
        FbStart(f, 125.5, 201, 42362u, 2.0);
        f.Frame(126.0, compare: true);
        FbFinish(f, 127.5, 201); Eff(127.6, 42363u, 201);

        // 5. NeoBombarianSpecialKB (KnockbackArena) -> MapEffect 0x00 RectArena -> StoneRingerGlowerPower
        FbStart(f, 138.0, 1, 42364u, 8.0);
        f.Frame(140.0, compare: true);
        for (var x = 78f; x <= 122f; x += 4.3f)
            for (var z = -22f; z <= 122f; z += 7.3f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"M07S KnockbackArena InBounds mismatch at ({x:F1},{z:F1})");
        f.Change(1, a => a with { Cast = null });
        Map(146.0, 0x00, 0x00020001u); // Switch to FinalCenter RectArena!
        Eff(146.1, 42364u, 1);
        for (var x = 85f; x <= 115f; x += 2.3f)
            for (var z = -22f; z <= 32f; z += 3.3f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"M07S RectArena InBounds mismatch at ({x:F1},{z:F1})");
        // Move players into RectArena near FinalCenter
        for (var i = 0; i < 8; ++i)
        {
            var idx = i;
            f.Change((ulong)(100 + idx), a => a with { Position = BruteNormalArena.FinalCenter + new Vector3((idx - 4) * 1.5f, 0f, 0f) });
        }
        f.Change(220, a => a with { Position = BruteNormalArena.FinalCenter + new Vector3(-12.5f, 0f, 0f) });
        FbStart(f, 166.0, 1, 42368u, 2.0, point: BruteNormalArena.FinalCenter);
        FbFinish(f, 168.0, 1); // ArenaChanges exits, BrutalSwing enters
        FbStart(f, 174.0, 201, 42386u, 8.1, point: BruteNormalArena.FinalCenter, rot: 0f);
        f.Frame(178.0, compare: true);
        FbFinish(f, 182.1, 201); // GlowerPower + ElectrogeneticForce appear!
        f.Frame(183.0, compare: true);
        FbStart(f, 183.2, 201, 43358u, 2.0, point: BruteNormalArena.FinalCenter); FbFinish(f, 185.2, 201);
        Eff(186.8, 42374u, 201);
        FbStart(f, 187.8, 1, 42375u, 5.0, point: BruteNormalArena.FinalCenter); FbFinish(f, 192.8, 1);

        // 6. ThornyDeathmatch (ThornsOfDeath tethers + AbominableBlink icon 327 + Sporesplosion)
        FbStart(f, 201.0, 1, 42376u, 3.0, point: BruteNormalArena.FinalCenter); FbFinish(f, 204.0, 1);
        Tether(204.2, 220, 325u, 100);
        FbStart(f, 206.0, 1, 42367u, 2.0, point: BruteNormalArena.FinalCenter); FbFinish(f, 208.0, 1);
        Icon(208.5, 100, 327u);
        f.Frame(210.0, compare: true); // ThornsOfDeath hint + tankbuster predicted damage + AbominableBlink center forbidden rect!
        Check(f.Native.DawntrailSavageForegroundLines(f.NativeViewer, DawntrailSavageCatalog.M07SBruteAbombinator.Rules.Single(r => r.Component == "ThornsOfDeath")).Any(),
            "M07S ThornsOfDeath foreground tether line present");
        Eff(220.2, 43156u, 201);
        for (var s = 0; s < 18; ++s) Eff(230.0 + s * 0.2, 42379u, 201);
        FbStart(f, 236.0, 201, 42337u, 4.0, point: BruteNormalArena.FinalCenter); FbFinish(f, 240.0, 201);
        FbStart(f, 241.0, 201, 42403u, 6.7, point: BruteNormalArena.FinalCenter);
        FbStart(f, 244.0, 202, 43340u, 4.0, point: BruteNormalArena.FinalCenter);
        FbFinish(f, 247.7, 201);
        FbFinish(f, 248.0, 202);
        Eff(248.5, 42374u, 201);
        FbStart(f, 249.5, 1, 42375u, 5.0, point: BruteNormalArena.FinalCenter); FbFinish(f, 254.5, 1);

        // 7. DemolitionDeathmatch (StrangeSeeds + KillerSeeds + Powerslam MapEffect 0x01 back to DefaultArena!)
        FbStart(f, 260.5, 1, 42390u, 3.0, point: BruteNormalArena.FinalCenter); FbFinish(f, 263.5, 1);
        Eff(278.0, 43156u, 201);
        FbStart(f, 281.0, 1, 42391u, 4.0, point: BruteNormalArena.FinalCenter); FbFinish(f, 285.0, 1);
        FbStart(f, 286.0, 201, 42392u, 5.0, target: 100);
        FbStart(f, 286.0, 202, 42392u, 5.0, target: 101);
        FbStart(f, 290.0, 1, 42368u, 2.0, point: BruteNormalArena.FinalCenter);
        for (var k = 0; k < 4; ++k)
        {
            FbFinish(f, 291.0 + k * 5.0, 201, 42392u, target: (ulong)(100 + k * 2));
            FbFinish(f, 291.1 + k * 5.0, 202, 42392u, target: (ulong)(101 + k * 2));
            FbStart(f, 292.6 + k * 5.0, 201, 42352u, 3.0, point: BruteNormalArena.FinalCenter);
            FbFinish(f, 295.6 + k * 5.0, 201);
        }
        FbStart(f, 311.0, 201, 42395u, 5.0, target: 102);
        f.Frame(312.0, compare: true);
        FbFinish(f, 316.0, 201, 42395u, target: 102);
        FbStart(f, 317.5, 201, 42352u, 3.0, point: BruteNormalArena.FinalCenter); FbFinish(f, 320.5, 201);
        FbStart(f, 321.0, 201, 42387u, 8.1, point: BruteNormalArena.FinalCenter, rot: 0f);
        FbFinish(f, 329.1, 201);
        FbStart(f, 330.0, 201, 43340u, 4.0, point: BruteNormalArena.FinalCenter); FbFinish(f, 334.0, 201);
        Eff(334.1, 42374u, 201);
        FbStart(f, 335.0, 1, 42375u, 5.0, point: BruteNormalArena.FinalCenter); FbFinish(f, 340.0, 1);
        FbStart(f, 345.0, 1, 42398u, 6.0, point: BruteNormalArena.FinalCenter);
        Map(348.0, 0x01, 0x00020001u); // Back to DefaultArena at FinalCenter!
        FbFinish(f, 351.0, 1);

        // 8. BrutalImpact x7 + StoneRinger2GlowerPower (LashingLariat prediction + real cast + RevengeOfTheVines2!)
        FbStart(f, 375.5, 1, 42331u, 5.0); FbFinish(f, 380.5, 1);
        for (var i = 0; i < 7; ++i) Eff(381.0 + i * 0.9, 42332u, 1);
        FbStart(f, 392.0, 1, 42401u, 2.0); FbFinish(f, 394.0, 1); // LashingLariat + BrutalSwing enter!
        Tether(394.5, 220, 339u, 1);
        f.Change(1, a => a with { Statuses = [new(2056u, 0x388, 1, f.Native.Now.AddSeconds(15)) { SlotIndex = 0 }] });
        f.Frame(395.5, compare: true); // LashingLariat prediction exact polygon + SDRect parity!
        FbStart(f, 405.0, 201, 42405u, 6.7);
        FbFinish(f, 406.5, 201); Eff(407.5, 42553u, 1);
        FbStart(f, 408.0, 201, 42408u, 4.0, point: f.Actors.First(a => a.Id == 220).Position, rot: 0f);
        f.Frame(410.0, compare: true); // Exact real LashingLariat rect cast!
        FbFinish(f, 412.0, 201); // LashingLariat exits!
        FbStart(f, 414.0, 201, 42387u, 8.1); FbFinish(f, 422.1, 201);
        FbStart(f, 423.0, 201, 43340u, 4.0); FbFinish(f, 427.0, 201);
        Eff(427.5, 42374u, 201);

        // 9. Slaminator (8-man tower)
        FbStart(f, 429.0, 201, 42414u, 5.0, point: BruteNormalArena.FinalCenter);
        f.Frame(431.0, compare: true);
        FbFinish(f, 434.0, 201);
        Check(f.Native.DawntrailSavageTimeline!.StateId == 0xC0000u,
            $"Expected BrutalImpact x8 state 0xC0000 actual={f.Native.DawntrailSavageTimeline.StateId:X}");
    }
}
