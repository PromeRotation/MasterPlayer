using System.Numerics;
using BossMod;
using BossMod.Dawntrail.Savage.M04SWickedThunder;
using BossMod.Dawntrail.Savage.M06SSugarRiot;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDawntrailSavageP3(Action<string, Action> run)
    {
        run("DawntrailSavageP3 Lumina CFC BNpcName Action ExtraCastTime and Arena Bounds parity", DawntrailSavageP3Client);
        run("DawntrailSavageP3 M04S WickedThunder full mechanics P1 IonCluster Transition P2 Sabbaths FlameSlash Sunrise SwordQuiver parity", M04SWickedThunderFullTest);
        run("DawntrailSavageP3 M06S SugarRiot full mechanics ColorRiot DoubleStyle Desert AddsPriority RiverJump Highlightning Lava parity", M06SSugarRiotFullTest);
    }

    private static void DawntrailSavageP3Client()
    {
        Initialize();

        var cfc992 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(992);
        Check(cfc992.HasValue && cfc992.Value.TerritoryType.RowId == 1232, "Lumina CFC 992 -> T1232 (M04SWickedThunder)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13057) is { } n4 && !string.IsNullOrEmpty(n4.Singular.ToString()), "Lumina BNpcName 13057 M04SWickedThunder");

        var cfc1022 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1022);
        Check(cfc1022.HasValue && cfc1022.Value.TerritoryType.RowId == 1259, "Lumina CFC 1022 -> T1259 (M06SSugarRiot)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13822) is { } n6 && !string.IsNullOrEmpty(n6.Singular.ToString()), "Lumina BNpcName 13822 M06SSugarRiot");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            // M04S
            [37570u] = 10, [36335u] = 10, [38513u] = 10, [38368u] = 10, [38369u] = 10, [38386u] = 10,
            [38416u] = 10, [38418u] = 10, [38430u] = 10, [38406u] = 10, [38407u] = 10, [38408u] = 10,
            [38409u] = 10, [38420u] = 10, [38422u] = 10, [38425u] = 10,
            [38393u] = 13, [38394u] = 13, [38395u] = 13,
            // M06S
            [42641u] = 20, [42642u] = 20,
            [42614u] = 9, [42624u] = 9, [42627u] = 9, [42631u] = 9, [42626u] = 9, [42633u] = 9,
            [37834u] = 9, [42621u] = 9, [42623u] = 9, [42622u] = 9, [42625u] = 9, [37896u] = 9,
            [39485u] = 9, [42685u] = 9,
            [42645u] = 6,
            [42600u] = 70, [42595u] = 70,
            [42602u] = 60, [42604u] = 60, [42648u] = 60, [42649u] = 60,
            [42605u] = 10, [42682u] = 10,
        };

        foreach (var def in new[] { DawntrailSavageCatalog.M04SWickedThunder, DawntrailSavageCatalog.M06SSugarRiot })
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

        // M04S all arena bounds parity
        using (var f4 = DtSavFixture(DawntrailSavageCatalog.M04SWickedThunder))
        {
            f4.Frame(0);
            for (var x = 78f; x <= 122f; x += 2.3f)
                for (var z = 78f; z <= 122f; z += 2.3f)
                    Check(f4.Source!.Arena.InBounds(new(x, z)) == f4.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M04S P1 InBounds mismatch at ({x:F1},{z:F1})");

            f4.Source!.Arena.Center = M04SWickedThunder.TransitionBounds.Center;
            f4.Source.Arena.Bounds = M04SWickedThunder.TransitionBounds;
            f4.Native.M04SSetArena(DawntrailSavageCatalog.M04STransitionArena, DawntrailSavageCatalog.M04STransitionCenter, DawntrailSavageCatalog.M04STransitionRadius);
            Check(MathF.Abs(f4.Source.Arena.Center.X - f4.Native.Center.X) < 0.01f && MathF.Abs(f4.Source.Arena.Center.Z - f4.Native.Center.Z) < 0.01f,
                "M04S TransitionBounds Center parity");
            for (var x = 78f; x <= 122f; x += 3.1f)
                for (var z = 78f; z <= 182f; z += 4.3f)
                    Check(f4.Source.Arena.InBounds(new(x, z)) == f4.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M04S TransitionBounds InBounds mismatch at ({x:F1},{z:F1})");

            f4.Source.Arena.Center = M04SWickedThunder.P2Center;
            f4.Source.Arena.Bounds = M04SWickedThunder.P2DefaultBounds;
            f4.Native.M04SSetArena(DawntrailSavageCatalog.M04SP2DefaultArena, DawntrailSavageCatalog.M04SP2Center, 20f);
            for (var x = 78f; x <= 122f; x += 2.3f)
                for (var z = 148f; z <= 182f; z += 2.3f)
                    Check(f4.Source.Arena.InBounds(new(x, z)) == f4.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M04S P2 Default InBounds mismatch at ({x:F1},{z:F1})");

            f4.Source.Arena.Bounds = M04SWickedThunder.P2CircleBounds;
            f4.Native.M04SSetArena(DawntrailSavageCatalog.M04SP2CircleArena, DawntrailSavageCatalog.M04SP2Center, 15f);
            for (var x = 83f; x <= 117f; x += 2.1f)
                for (var z = 148f; z <= 182f; z += 2.1f)
                    Check(f4.Source.Arena.InBounds(new(x, z)) == f4.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M04S P2 Circle InBounds mismatch at ({x:F1},{z:F1})");

            f4.Source.Arena.Bounds = M04SWickedThunder.P2TowersBounds;
            f4.Native.M04SSetArena(DawntrailSavageCatalog.M04SP2TowersArena, DawntrailSavageCatalog.M04SP2Center, 20f);
            for (var x = 78f; x <= 122f; x += 2.3f)
                for (var z = 148f; z <= 182f; z += 2.3f)
                    Check(f4.Source.Arena.InBounds(new(x, z)) == f4.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M04S P2 Towers InBounds mismatch at ({x:F1},{z:F1})");
        }

        // M06S default, river, lava bounds parity
        using (var f6 = DtSavFixture(DawntrailSavageCatalog.M06SSugarRiot))
        {
            f6.Frame(0);
            for (var x = 78f; x <= 122f; x += 2.3f)
                for (var z = 78f; z <= 122f; z += 2.3f)
                    Check(f6.Source!.Arena.InBounds(new(x, z)) == f6.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M06S Default InBounds mismatch at ({x:F1},{z:F1})");

            f6.Source!.Arena.Center = SugarNormalArena.River.Position with { Y = 0f } is var _ ? new WPos(SugarNormalArena.RiverCenter.X, SugarNormalArena.RiverCenter.Z) : default;
            f6.Native.M04SSetArena(SugarNormalArena.River, SugarNormalArena.RiverCenter, SugarNormalArena.RiverRadius); // verify via ArenaChanges shape below

            var srcLava = (ArenaBoundsCustom)typeof(M06SSugarRiot).Assembly
                .GetType("BossMod.Dawntrail.Savage.M06SSugarRiot.ArenaChanges", throwOnError: true)!
                .GetField("LavaArena", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)!
                .GetValue(null)!;
            Check(MathF.Abs(srcLava.Center.X - DawntrailSavageCatalog.M06SLavaCenter.X) < 0.01f
                && MathF.Abs(srcLava.Center.Z - DawntrailSavageCatalog.M06SLavaCenter.Z) < 0.01f,
                "M06S LavaArena Center parity");
            var srcArenaObj = f6.Source.Arena;
            srcArenaObj.Bounds = srcLava;
            srcArenaObj.Center = srcLava.Center;
            f6.Native.M04SSetArena(DawntrailSavageCatalog.M06SLavaArena, DawntrailSavageCatalog.M06SLavaCenter, DawntrailSavageCatalog.M06SLavaRadius);
            for (var x = 78f; x <= 122f; x += 2.1f)
                for (var z = 78f; z <= 122f; z += 2.1f)
                    Check(srcArenaObj.InBounds(new(x, z)) == f6.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M06S LavaArena InBounds mismatch at ({x:F1},{z:F1})");
        }
    }

    private static void M04SWickedThunderFullTest()
    {
        using var f = DtSavFixture(DawntrailSavageCatalog.M04SWickedThunder);
        for (var i = 0; i < 8; ++i)
        {
            var slot = i;
            f.Change((ulong)(100 + i), a => a with { Name = $"P{slot}" });
        }
        f.Change(103, a => a with { Position = f.Center + new Vector3(0f, 0f, -3f) });
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(202, 0x233Cu, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(210, 0x43ACu, new Vector3(82f, 0f, 90f)) with { Rotation = MathF.PI / 2f }); // GunBattery
        f.Actors.Add(Cll1Fixture.Actor(211, 0x43ADu, new Vector3(95f, 0f, 95f))); // Electromine
        f.Actors.Add(Cll1Fixture.Actor(212, 0x43ABu, new Vector3(100f, 0f, 80f))); // WickedReplica N
        f.Actors.Add(Cll1Fixture.Actor(213, 0x43ABu, new Vector3(80f, 0f, 165f)) with { Rotation = MathF.PI / 2f }); // P2 Replica
        f.Actors.Add(Cll1Fixture.Actor(214, 0x43AFu, new Vector3(90f, 0f, 160f))); // SerpentsTongue
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M04S active");

        void Eff(double at, uint aid, ulong caster, ulong target = 100, params ulong[] targets)
            => f.EffectAt(at, aid, caster, target, default, targets.Length == 0 ? [target] : targets);
        void Tether(double at, ulong src, ulong target, uint tid)
            => f.Frame(at, packet: new MechanicEventTether(src, tid, target), native: () => f.Region.Tether(src, tid, target));
        void Map(double at, byte index, uint state)
            => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));
        void Timeline(double at, ulong actorId, ushort tid)
            => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actorId, tid), native: () => f.Region.PlayActionTimeline(actorId, tid));

        // 1. WrathOfZeus (t=10.2)
        f.Frame(10.5);
        FbStart(f, 10.6, 1, 38383u, 5.0);
        FbFinish(f, 15.6, 1);

        // 2. BewitchingFlight (t=+16.7 -> 32.3)
        f.Frame(32.5);
        FbStart(f, 32.6, 1, 36335u, 6.0);
        FbStart(f, 35.0, 201, 38377u, 4.0);
        FbStart(f, 36.0, 210, 38379u, 2.0);
        f.Frame(36.5, compare: true);
        FbFinish(f, 38.0, 210);
        FbFinish(f, 38.6, 1);
        FbFinish(f, 39.0, 201);
        Eff(39.6, 38377u, 201);

        // 3. ElectrifyingWitchHunt (Burst -> Spread -> Burst + Resolve)
        f.Frame(44.3);
        FbStart(f, 44.5, 201, 38378u, 5.0);
        FbStart(f, 45.6, 1, 38373u, 5.0);
        f.Frame(48.0, compare: true);
        FbFinish(f, 49.5, 201);
        FbFinish(f, 50.6, 1);
        Eff(50.7, 38374u, 212);

        f.Frame(53.0);
        FbStart(f, 53.1, 201, 38378u, 5.0);
        f.Change(100, a => a with { Statuses = [new(587u, 0, 212, f.Native.Now.AddSeconds(10)) { SlotIndex = 0 }] });
        f.Change(1, a => a with { Statuses = [new(2970u, 0x2F6, 1, f.Native.Now.AddSeconds(6.5)) { SlotIndex = 0 }] });
        FbStart(f, 54.0, 1, 38366u, 5.0);
        f.Frame(56.0, compare: true);
        FbFinish(f, 58.1, 201);
        FbFinish(f, 59.0, 1);
        Eff(59.1, 38378u, 201);
        Eff(59.5, 38367u, 212);
        Eff(59.6, 38375u, 201);
        f.Change(100, a => a with { Statuses = [] });
        f.Change(1, a => a with { Statuses = [] });

        // 4. WideningNarrowingWitchHunt (out-in-out-in + bait)
        f.Frame(62.4);
        f.Change(1, a => a with { Statuses = [new(2970u, 0x2F6, 1, f.Native.Now.AddSeconds(2.0)) { SlotIndex = 0 }] });
        FbStart(f, 62.5, 1, 38368u, 14.0);
        f.Frame(66.0, compare: true);
        f.Change(1, a => a with { Statuses = [] });
        FbFinish(f, 76.5, 1);
        Eff(77.6, 19729u, 201);
        f.Frame(78.0, compare: true);
        Eff(81.2, 19730u, 201);
        Eff(84.8, 19729u, 201);
        Eff(88.4, 19730u, 201);

        // 5. WrathOfZeus + ElectropeEdge (Witchgleam + Spark1 + SidewiseSpark + Star)
        FbStart(f, 96.2, 1, 38383u, 5.0); FbFinish(f, 101.2, 1);
        FbStart(f, 109.7, 1, 38341u, 3.0); FbFinish(f, 112.7, 1);
        FbStart(f, 117.0, 1, 38342u, 3.0);
        f.Frame(118.0, compare: true);
        FbFinish(f, 120.0, 1);
        Eff(121.2, 38343u, 201); Eff(121.3, 38343u, 201);
        Eff(122.9, 38343u, 201); Eff(123.0, 38343u, 201);
        Eff(124.6, 38343u, 201); Eff(124.7, 38343u, 201);
        FbStart(f, 125.1, 1, 38344u, 3.0); FbFinish(f, 128.1, 1);
        f.Change(1, a => a with { Statuses = [new(2970u, 0x2F1, 1, f.Native.Now.AddSeconds(9.0)) { SlotIndex = 0 }] });
        FbStart(f, 131.4, 1, 38380u, 7.0);
        FbStart(f, 131.5, 211, 38345u, 7.0);
        f.Frame(134.0, compare: true);
        f.Change(1, a => a with { Statuses = [] });
        FbFinish(f, 138.4, 1);
        FbFinish(f, 138.5, 211);
        Eff(138.6, 38353u, 201);

        // 6. WickedJolt 1 (TankSwap)
        f.Change(1, a => a with { TargetId = 100 });
        FbStart(f, 141.9, 1, 38384u, 5.0, target: 100);
        f.Frame(144.0, compare: true);
        FbFinish(f, 146.9, 1);
        Eff(147.1, 38384u, 1, 100, [100]);
        f.Change(1, a => a with { TargetId = 101 });
        f.Frame(148.0, compare: true);
        Eff(150.3, 38385u, 1, 101, [101]);

        // 7. LightningCage
        FbStart(f, 158.8, 1, 38341u, 3.0); FbFinish(f, 161.8, 1);
        for (var i = 0; i < 8; ++i)
        {
            var slot = (ulong)(100 + i);
            var secs = i < 4 ? 12.0 : 40.0;
            f.Change(slot, a => a with { Statuses = [new(3999u, 0, 1, f.Native.Now.AddSeconds(secs)) { SlotIndex = 0 }] });
        }
        FbStart(f, 165.1, 1, 38789u, 3.0);
        f.Frame(166.0, compare: true);
        FbFinish(f, 168.1, 1);
        for (var w = 0; w < 4; ++w)
            for (var k = 0; k < 4; ++k)
                Eff(169.3 + w * 1.6 + k * 0.01, 38790u, 201, (ulong)(100 + k), (ulong)(100 + k));
        FbStart(f, 174.6, 1, 38350u, 3.0); FbFinish(f, 177.6, 1);
        // Pattern 0 cells: (0,1,3,4,10,18,24,26,28,33,34,35) -> row = idx >> 3, col = idx & 7 -> (84+8*col, 84+8*row)
        var p0 = new[] { 0, 1, 3, 4, 10, 18, 24, 26, 28, 33, 34, 35 };
        for (var k = 0; k < p0.Length; ++k)
        {
            var cid = (ulong)(300 + k);
            var pos = new Vector3(84f + 8f * (p0[k] & 7), 0f, 84f + 8f * (p0[k] >> 3));
            f.Actors.Add(Cll1Fixture.Actor(cid, 0x233Cu, pos));
        }
        f.Frame(178.0);
        for (var k = 0; k < p0.Length; ++k) FbStart(f, 178.6, (ulong)(300 + k), 38351u, 7.0);
        f.Frame(180.0, compare: true);
        for (var k = 0; k < 4; ++k) Eff(185.3, 38347u, 201);
        for (var k = 0; k < p0.Length; ++k) FbFinish(f, 185.6, (ulong)(300 + k));
        FbStart(f, 187.9, 1, 38381u, 7.0); FbFinish(f, 194.9, 1);
        for (var k = 0; k < p0.Length; ++k) FbStart(f, 199.1, (ulong)(300 + k), 38351u, 7.0);
        for (var k = 0; k < 4; ++k) Eff(205.5, 38348u, 201);
        for (var k = 0; k < p0.Length; ++k) FbFinish(f, 206.1, (ulong)(300 + k));
        for (var i = 0; i < 8; ++i) f.Change((ulong)(100 + i), a => a with { Statuses = [] });

        // 8. WickedBolt (5 stacks)
        FbStart(f, 208.2, 1, 37570u, 4.0);
        f.Frame(208.3, packet: new MechanicEventIcon(316u, 102, 102), native: () => f.Region.Icon(102, 316u, 102));
        f.Frame(210.0, compare: true);
        FbFinish(f, 212.2, 1);
        for (var k = 0; k < 5; ++k) Eff(213.3 + k * 1.0, 38382u, 201, 102, [102]);

        // 9. IonCluster (StampedingThunder -> SmallArena + ElectronStream 1..3 + Restore)
        FbStart(f, 221.6, 1, 38356u, 3.0); FbFinish(f, 224.6, 1);
        f.Change(1, a => a with { Position = new Vector3(105f, 0f, 100f) });
        Eff(236.3, 38354u, 1);
        f.Frame(237.0, compare: true);
        for (var k = 0; k < 5; ++k) Eff(238.7 + k * 1.1, 36151u, 201);
        Eff(245.8, 36399u, 1); // SmallArena=true, Bounds=(5,20)
        Check(MathF.Abs(f.Native.Center.X - 85f) < 0.01f, $"M04S IonCluster center shifted to X=85 (got {f.Native.Center.X})");
        f.Change(100, a => a with { Statuses = [new(4000u, 0, 1, f.Native.Now.AddSeconds(15)) { SlotIndex = 0 }, new(4002u, 0, 1, f.Native.Now.AddSeconds(11)) { SlotIndex = 1 }] });
        f.Change(101, a => a with { Statuses = [new(4001u, 0, 1, f.Native.Now.AddSeconds(15)) { SlotIndex = 0 }, new(4006u, 0, 1, f.Native.Now.AddSeconds(11)) { SlotIndex = 1 }] });
        for (var stream = 1; stream <= 3; ++stream)
        {
            var t0 = 250.0 + (stream - 1) * 14.0;
            FbStart(f, t0, 1, 38358u, 6.0);
            FbStart(f, t0 + 0.1, 201, 38360u, 6.0);
            FbStart(f, t0 + 0.2, 202, 38361u, 6.0);
            if (stream == 1) f.Frame(t0 + 2.0, compare: true);
            FbFinish(f, t0 + 6.0, 1);
            FbFinish(f, t0 + 6.1, 201);
            FbFinish(f, t0 + 6.2, 202);
            if (stream == 1) f.Frame(t0 + 8.0, compare: true);
            Eff(t0 + 11.2, 38362u, 201);
        }
        f.Change(100, a => a with { Statuses = [] });
        f.Change(101, a => a with { Statuses = [] });
        Map(294.5, 0x00, 0x00400004u); // Restore platform

        // 10. WickedJolt 2
        FbStart(f, 295.3, 1, 38384u, 5.0, target: 100);
        FbFinish(f, 300.3, 1);
        Eff(300.5, 38384u, 1, 100, [100]);
        Eff(303.7, 38385u, 1, 101, [101]);

        // 11. ElectropeTransplant (FulminousField 1..2)
        FbStart(f, 321.6, 1, 39123u, 4.0); FbFinish(f, 325.6, 1);
        for (var ff = 0; ff < 2; ++ff)
        {
            var tf = 330.0 + ff * 28.0;
            FbStart(f, tf, 201, 37118u, 3.0);
            f.Frame(tf + 1.0, compare: true);
            FbFinish(f, tf + 3.0, 201);
            for (var wave = 0; wave < 7; ++wave)
            {
                var wt = tf + 3.0 + wave * 3.0;
                for (var cone = 0; cone < 8; ++cone)
                    Eff(wt + cone * 0.01, wave == 0 && cone == 0 ? 37118u : 39117u, 201);
                if (wave == 3) Eff(tf + 14.5, 39118u, 201, 104, [104]);
                else if (wave == 4 && ff == 0) f.Frame(tf + 16.0, compare: true);
                else if (wave == 5) Eff(tf + 18.5, 39119u, 201);
            }
        }

        // 12. PhaseTransition (Raidwide 1..4 -> BossP1 Targetable=false & Dead, BossP2 spawns Targetable=true -> CrossTailSwitch)
        f.Frame(386.0);
        Eff(386.5, 20033u, 201);
        f.Frame(387.0, compare: true);
        Eff(390.4, 20034u, 201);
        Eff(393.0, 20034u, 201);
        Eff(395.6, 39120u, 201);
        f.Change(1, a => a with { Targetable = false });
        f.Frame(395.8);
        f.Actors.Add(Cll1Fixture.Actor(2, 0x43AEu, new Vector3(100f, 0f, 150f)) with { Targetable = false }); // BossP2 spawns untargetable during transition
        f.Frame(396.0);
        f.Change(1, a => a with { Dead = true, Hp = 0 }); // Verify M04S stays alive while BossP2 lives!
        f.Frame(407.0);
        f.Change(2, a => a with { Targetable = true });
        f.Change(100, a => a with { Position = new Vector3(100f, 0f, 165f) });
        f.Frame(408.0);
        Check(f.Native.Active && !f.Native.Completed, "M04S stays Active in P2 after BossP1 dies");
        FbStart(f, 415.3, 2, 38386u, 5.0); FbFinish(f, 420.3, 2);
        Eff(421.5, 38387u, 201);
        Eff(429.7, 38388u, 201);

        // 13. P2 Sabertail + WickedBlaze + WickedSpecial + MustardBomb + AetherialConversion + AzureThunder
        f.Change(201, a => a with { Position = new Vector3(81f, 0f, 155f), Rotation = MathF.PI / 2f });
        FbStart(f, 430.8, 201, 38389u, 8.0, point: new Vector3(81f, 0f, 155f), rot: MathF.PI / 2f);
        f.Frame(431.0, compare: true);
        FbStart(f, 434.0, 2, 38391u, 5.0);
        f.Frame(434.1, packet: new MechanicEventIcon(316u, 102, 102), native: () => f.Region.Icon(102, 316u, 102));
        FbFinish(f, 439.0, 2);
        for (var k = 0; k < 61; ++k) Eff(439.1 + k * 0.01, k == 0 ? 38389u : 38390u, 201);
        for (var k = 0; k < 4; ++k) Eff(440.0 + k * 0.8, 38392u, 201);

        FbStart(f, 443.1, 2, 38416u, 5.0); FbFinish(f, 448.1, 2);
        Eff(449.1, 38417u, 201);

        FbStart(f, 456.4, 2, 38430u, 8.0);
        Tether(457.0, 102, 2, 283u);
        f.Frame(458.0, compare: true);
        FbFinish(f, 464.4, 2);
        Eff(465.3, 38431u, 201, 100);
        Eff(475.0, 38433u, 201, 100);

        FbStart(f, 475.7, 2, 38402u, 7.0); FbFinish(f, 482.7, 2);
        FbStart(f, 486.0, 2, 38406u, 5.0);
        f.Frame(488.0, compare: true);
        FbFinish(f, 491.0, 2);
        Eff(492.1, 38414u, 201);
        Eff(496.2, 38414u, 201);

        // AzureThunder -> P2CircleBounds
        FbStart(f, 508.5, 2, 38447u, 5.0); FbFinish(f, 513.5, 2);
        Check(f.Native.Arena == DawntrailSavageCatalog.M04SP2CircleArena, "M04S AzureThunder switches to P2CircleArena");

        // 14. TwilightSabbath + MidnightSabbath + WickedThunder
        FbStart(f, 516.8, 2, 38435u, 3.0); FbFinish(f, 519.8, 2);
        Timeline(523.0, 213, 0x11D6);
        f.Frame(523.2);
        FbStart(f, 524.3, 2, 38448u, 4.0); FbFinish(f, 528.3, 2);
        FbStart(f, 528.4, 201, 38449u, 4.0);
        f.Frame(528.5, compare: true);
        Eff(531.5, 38441u, 213);
        FbFinish(f, 532.4, 201); Eff(532.5, 38449u, 201);
        FbStart(f, 533.7, 2, 38418u, 5.0); FbFinish(f, 538.7, 2);
        Eff(539.7, 38442u, 213); Eff(539.8, 38441u, 213);

        FbStart(f, 547.1, 2, 39609u, 3.0); FbFinish(f, 550.1, 2);
        Timeline(553.3, 213, 0x11D1);
        f.Frame(553.4);
        FbStart(f, 554.5, 2, 38443u, 7.0);
        f.Frame(555.0, compare: true);
        FbFinish(f, 561.5, 2);
        Eff(561.6, 38436u, 213);
        Eff(561.7, 38446u, 201);
        FbStart(f, 564.8, 2, 38416u, 5.0);
        for (var k = 0; k < 4; ++k) Eff(565.7 + k * 0.05, 38439u, 213);
        FbFinish(f, 569.8, 2);
        Eff(570.8, 38417u, 201);

        FbStart(f, 573.1, 2, 38043u, 5.0); FbFinish(f, 578.1, 2);
        Check(f.Native.Arena == DawntrailSavageCatalog.M04SP2DefaultArena, "M04S WickedThunder restores P2DefaultArena");

        // 15. FlameSlash -> P2TowersBounds -> RainingSwords -> ChainLightning -> Restore -> Resolve
        FbStart(f, 582.4, 2, 38403u, 7.0); FbFinish(f, 589.4, 2);
        FbStart(f, 592.6, 2, 38420u, 6.0);
        FbStart(f, 592.7, 201, 38421u, 6.0);
        FbFinish(f, 598.6, 2); FbFinish(f, 598.7, 201);
        Check(f.Native.Arena == DawntrailSavageCatalog.M04SP2TowersArena, "M04S FlameSlash switches to P2TowersArena");
        FbStart(f, 601.0, 2, 38422u, 2.0);
        FbStart(f, 601.5, 214, 38423u, 3.0);
        f.Frame(602.0, compare: true);
        FbFinish(f, 603.0, 2); FbFinish(f, 604.5, 214);
        Eff(604.6, 38423u, 214);
        FbStart(f, 608.8, 2, 38425u, 16.0);
        Tether(609.0, 214, 2, 279u);
        f.Frame(609.2, compare: true);
        for (var k = 0; k < 24; ++k) Eff(610.0 + k * 0.5, k == 0 ? 38426u : 38427u, 201);
        FbFinish(f, 624.8, 2);
        Map(625.8, 17, 0x00400001u);
        FbStart(f, 626.3, 2, 38407u, 5.0); FbFinish(f, 631.3, 2);
        Eff(632.4, 38415u, 201); Eff(636.5, 38415u, 201);

        // 16. SunriseSabbath (Aetherial + AzureThunder + IonCluster + Sunrise + Towers/Streams)
        FbStart(f, 637.3, 2, 38402u, 7.0); FbFinish(f, 644.3, 2);
        FbStart(f, 647.6, 2, 38447u, 5.0); FbFinish(f, 652.6, 2);
        FbStart(f, 655.9, 2, 38434u, 3.0);
        for (var i = 0; i < 8; ++i)
        {
            var slot = (ulong)(100 + i);
            var secs = i < 4 ? 20.0 : 40.0;
            f.Change(slot, a => a with { Statuses = [new(i % 2 == 0 ? 4000u : 4001u, 0, 2, f.Native.Now.AddSeconds(secs)) { SlotIndex = 0 }] });
        }
        FbFinish(f, 658.9, 2);
        FbStart(f, 662.2, 2, 39610u, 3.0); FbFinish(f, 665.2, 2);
        Timeline(668.4, 213, 0x11D5);
        f.Change(213, a => a with { Statuses = [new(2970u, 0x2F5, 2, f.Native.Now.AddSeconds(10.0)) { SlotIndex = 0 }] });
        f.Frame(671.6, compare: true);
        Eff(678.7, 38440u, 213);
        Eff(679.2, 38437u, 213);
        FbStart(f, 680.7, 2, 38416u, 5.0); FbFinish(f, 685.7, 2);
        Eff(685.8, 38417u, 201);
        f.Frame(687.5);
        Eff(694.6, 39259u, 213); Eff(694.7, 39259u, 213); Eff(694.8, 39259u, 213);
        for (var k = 0; k < 5; ++k) Eff(695.1 + k * 0.01, 39257u, 213);
        FbStart(f, 696.2, 2, 38406u, 5.0); FbFinish(f, 701.2, 2);
        Eff(702.3, 38414u, 201); Eff(706.4, 38414u, 201);
        f.Change(213, a => a with { Statuses = [] });
        for (var i = 0; i < 8; ++i) f.Change((ulong)(100 + i), a => a with { Statuses = [] });

        // 17. SwordQuiver (1..3)
        for (var sq = 0; sq < 3; ++sq)
        {
            var ts = 712.7 + sq * 18.0;
            FbStart(f, ts, 2, 38393u, 5.0); FbFinish(f, ts + 5.0, 2);
            Eff(ts + 6.4, 38396u, 201);
            Eff(ts + 7.4, 38397u, 201);
            Eff(ts + 8.4, 38398u, 201);
            Eff(ts + 9.6, 38399u, 201);
            f.Frame(ts + 11.0, compare: true);
            Eff(ts + 13.9, 38400u, 201);
            Eff(ts + 14.1, 38401u, 201);
        }

        // Verify BossP2 death completes encounter cleanly
        f.Change(2, a => a with { Dead = true, Hp = 0 });
        f.Frame(765.0);
        Check(!f.Native.Active && f.Native.Completed, "M04S completes after BossP2 dies");
    }

    private static void M06SSugarRiotFullTest()
    {
        using var f = DtSavFixture(DawntrailSavageCatalog.M06SSugarRiot);
        for (var i = 0; i < 8; ++i)
        {
            var slot = i;
            f.Change((ulong)(100 + i), a => a with { Name = $"P{slot}" });
        }
        f.Change(103, a => a with { Position = f.Center + new Vector3(0f, 0f, -3f) });
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(210, 0x47A0u, new Vector3(95f, 0f, 95f))); // PaintBomb
        f.Actors.Add(Cll1Fixture.Actor(211, 0x47A1u, new Vector3(105f, 0f, 105f)) with { Rotation = MathF.PI }); // HeavenBomb
        f.Actors.Add(Cll1Fixture.Actor(212, 0x47A2u, new Vector3(100f, 0f, 80f))); // SweetShot
        f.Actors.Add(Cll1Fixture.Actor(215, 0x47A7u, new Vector3(95f, 0f, 100f))); // Mu
        f.Actors.Add(Cll1Fixture.Actor(216, 0x47A8u, new Vector3(100f, 0f, 95f))); // Yan
        f.Actors.Add(Cll1Fixture.Actor(217, 0x47AAu, new Vector3(90f, 0f, 95f))); // FeatherRay NW
        f.Actors.Add(Cll1Fixture.Actor(218, 0x47ABu, new Vector3(105f, 0f, 95f))); // GimmeCat
        f.Actors.Add(Cll1Fixture.Actor(219, 0x47A9u, new Vector3(100f, 0f, 105f))); // Jabberwock
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M06S active");

        void Eff(double at, uint aid, ulong caster, ulong target = 100, params ulong[] targets)
            => f.EffectAt(at, aid, caster, target, default, targets.Length == 0 ? [target] : targets);
        void Icon(double at, ulong target, uint icon)
            => f.Frame(at, packet: new MechanicEventIcon(icon, target, target), native: () => f.Region.Icon(target, icon, target));
        void Tether(double at, ulong src, ulong target, uint tid)
            => f.Frame(at, packet: new MechanicEventTether(src, tid, target), native: () => f.Region.Tether(src, tid, target));
        void Map(double at, byte index, uint state)
            => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));
        void Timeline(double at, ulong actorId, ushort tid)
            => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actorId, tid), native: () => f.Region.PlayActionTimeline(actorId, tid));

        // 1. MousseMural + ColorRiot 1
        FbStart(f, 6.2, 1, 42684u, 5.0); FbFinish(f, 11.2, 1);
        f.Change(100, a => a with { Statuses = [new(4452u, 0, 201, f.Native.Now.AddSeconds(15)) { SlotIndex = 0 }] });
        f.Change(101, a => a with { Statuses = [new(4451u, 0, 201, f.Native.Now.AddSeconds(15)) { SlotIndex = 0 }] });
        FbStart(f, 18.0, 1, 42641u, 5.0);
        f.Frame(20.0, compare: true);
        FbFinish(f, 23.0, 1);
        Eff(24.4, 42644u, 201, 101);
        Eff(24.5, 42643u, 201, 100);
        f.Change(100, a => a with { Statuses = [] });
        f.Change(101, a => a with { Statuses = [] });

        // 2. DoubleStyle 1 (Wingmark + ColorClash + SingleDoubleStyle1)
        FbStart(f, 31.2, 1, 42614u, 4.0);
        f.Change(100, a => a with { Statuses = [new(4450u, 0, 1, f.Native.Now.AddSeconds(20)) { SlotIndex = 0 }] });
        FbFinish(f, 35.2, 1);
        FbStart(f, 38.5, 1, 42637u, 3.0); FbFinish(f, 41.5, 1);
        Tether(48.7, 210, 1, 319u);
        Tether(48.8, 211, 1, 319u);
        f.Frame(49.5, compare: true);
        f.Change(100, a => a with { Statuses = [new(4450u, 0, 1, f.Native.Now.AddSeconds(5)) { SlotIndex = 0 }, new(4163u, 0, 1, f.Native.Now.AddSeconds(3)) { SlotIndex = 1 }] });
        f.Frame(57.5, compare: true);
        f.Change(100, a => a with { Statuses = [] });
        FbStart(f, 60.5, 210, 42617u, 1.0); FbFinish(f, 61.5, 210);
        Eff(62.2, 42639u, 201, 102);

        // 3. StickyMousse 1 + ColorRiot 2
        FbStart(f, 64.5, 1, 42645u, 5.0);
        f.Frame(65.5, compare: true);
        FbFinish(f, 69.5, 1);
        Eff(70.3, 42646u, 201, 102);
        f.Frame(71.5, compare: true);
        Eff(76.3, 42647u, 201);
        Eff(83.8, 42644u, 201); Eff(83.9, 42643u, 201);

        // 4. SugarscapeDesert (Sweltering + HeatingBurningUp + SprayPain1 x6 + StickyMousse + Quicksand + PuddingGraf + Raidwide)
        FbStart(f, 90.4, 1, 42600u, 1.0); FbFinish(f, 91.4, 1);
        f.Change(100, a => a with { Statuses = [new(4449u, 0, 1, f.Native.Now.AddSeconds(50)) { SlotIndex = 0 }, new(4454u, 0, 1, f.Native.Now.AddSeconds(25)) { SlotIndex = 1 }] });
        f.Change(102, a => a with { Statuses = [new(4448u, 0, 1, f.Native.Now.AddSeconds(25)) { SlotIndex = 0 }] });
        f.Frame(98.5);
        for (var wave = 0; wave < 6; ++wave)
            for (var k = 0; k < 5; ++k)
                Eff(121.9 + wave * 3.0 + k * 0.01, 42657u, 201);
        f.Frame(140.5, compare: true); // HeatingBurningUp < 8s triggers spreads/stack
        Eff(141.5, 42658u, 201); Eff(141.6, 39469u, 201); Eff(141.7, 42658u, 201);
        FbStart(f, 144.2, 1, 42645u, 5.0); FbFinish(f, 149.2, 1);
        Eff(149.9, 42646u, 201, 102);
        Eff(155.9, 42647u, 201);
        Map(164.6, 0x1F, 0x00020001u); // Quicksand at Center
        Tether(165.0, 100, 1, 319u); // HeavenBomb player tether
        Tether(165.1, 101, 1, 320u); // PaintBomb player tether
        f.Frame(166.0, compare: true);
        Eff(172.5, 42658u, 201); Eff(172.6, 39469u, 201);
        Eff(173.2, 39468u, 201);
        Timeline(184.2, 210, 0x11D1);
        Timeline(184.3, 211, 0x11D1);
        FbStart(f, 184.4, 201, 42678u, 5.0, target: 102);
        FbFinish(f, 189.4, 201);
        f.Frame(190.2);
        FbStart(f, 194.3, 1, 42684u, 5.0); FbFinish(f, 199.3, 1);
        f.Change(100, a => a with { Statuses = [] });
        f.Change(102, a => a with { Statuses = [] });
        Eff(209.0, 42644u, 201); Eff(209.1, 42643u, 201);

        // 5. AddPhase (Priorities across waves + ICraveViolence + WaterIII + ManxomeWindersnatch + SingleStyle)
        FbStart(f, 214.2, 1, 42661u, 3.0); FbFinish(f, 217.2, 1);
        f.Change(215, a => a with { Targetable = true });
        f.Change(216, a => a with { Targetable = true });
        f.Change(217, a => a with { Targetable = true });
        f.Frame(227.5);
        f.Change(218, a => a with { Targetable = true });
        f.Change(219, a => a with { Targetable = true });
        f.Frame(229.6);
        Timeline(230.0, 215, 0x11D1);
        Timeline(230.1, 215, 0x11D1);
        Timeline(230.2, 215, 0x11D1);
        Timeline(230.3, 215, 0x11D1);
        Timeline(230.4, 217, 0x11D1);
        Timeline(230.5, 217, 0x11D1);
        Tether(254.8, 217, 102, 17u);
        Eff(255.0, 42671u, 217, 102, [102]);
        Timeline(276.8, 216, 0x11D1);
        Timeline(276.9, 216, 0x11D1);
        Timeline(277.0, 218, 0x11D1);
        Timeline(277.1, 218, 0x11D1);
        Timeline(277.2, 219, 0x11D1); // Total=11 -> Phase 3
        Icon(277.5, 100, 23u); // ManxomeWindersnatch
        // Verify TargetPriority for Phase 3 Matches BossMod AddsPriorityOrder:
        Check(f.Native.M06STargetPriority(f.Actors.First(a => a.Id == 218)) == 8, $"M06S P3 GimmeCat priority == 8 (got {f.Native.M06STargetPriority(f.Actors.First(a => a.Id == 218))})");
        Check(f.Native.M06STargetPriority(f.Actors.First(a => a.Id == 219)) == 9, $"M06S P3 Jabberwock priority == 9 (got {f.Native.M06STargetPriority(f.Actors.First(a => a.Id == 219))})");
        FbStart(f, 298.8, 1, 42666u, 7.0); FbFinish(f, 305.8, 1);
        for (var k = 0; k < 2; ++k) Timeline(315.9 + k * 0.1, 215, 0x11D1);
        for (var k = 0; k < 2; ++k) Timeline(316.1 + k * 0.1, 217, 0x11D1);
        Timeline(316.3, 216, 0x11D1);
        Timeline(316.4, 218, 0x11D1);
        Timeline(316.5, 219, 0x11D1); // Total=18 -> Phase 4
        Check(f.Native.M06STargetPriority(f.Actors.First(a => a.Id == 216)) == 15, $"M06S P4 Yan priority == 15 (got {f.Native.M06STargetPriority(f.Actors.First(a => a.Id == 216))})");
        FbStart(f, 382.6, 1, 42666u, 7.0); FbFinish(f, 389.6, 1);
        Tether(390.0, 212, 1, 319u);
        f.Frame(391.0, compare: true);
        FbStart(f, 401.9, 212, 42630u, 1.0); FbFinish(f, 402.9, 212);
        Eff(414.2, 42644u, 201); Eff(414.3, 42643u, 201);
        FbStart(f, 415.4, 1, 42684u, 5.0); FbFinish(f, 420.4, 1);

        // 6. SugarscapeRiver (DoubleStyle3 River + TasteOfThunderFire + WantJump + Highlightning + LightningStormHint + LightningBolt + PuddingParty)
        try
        {
            FbStart(f, 428.8, 1, 42595u, 1.0); FbFinish(f, 429.8, 1);
            Map(431.0, 0x04, 0x00020001u); // River jump edge active
            FbStart(f, 432.0, 1, 42631u, 6.0); // DoubleStyle3 (Be inside river!)
            f.Frame(434.0, compare: true);
            // Verify M06SWantJump parity across river bridge edge: move player across edge (97.639, 93.016)-(103.923, 93.843)
            f.Change(100, a => a with { Position = new Vector3(100f, 0f, 94.5f) });
            f.Frame(434.1);
            f.Change(100, a => a with { Position = new Vector3(100f, 0f, 93.8f) }); // moving -Z within 1m ahead of edge (~93.33)
            f.Frame(434.2);
            Check(f.Native.M06SWantJump(f.NativeViewer!), "M06SWantJump active when approaching bridge jump edge");
            FbFinish(f, 438.0, 1);
            FbStart(f, 438.2, 212, 42630u, 1.0); FbFinish(f, 439.2, 212);
            FbStart(f, 439.5, 201, 42632u, 0.5); FbFinish(f, 440.0, 201);
            Eff(440.2, 42632u, 201);
            BossMod.Dawntrail.Raid.SugarRiotSharedBounds.SugarRiotSharedBounds.RiverAOE.InvertForbiddenZone = false;
            Map(460.0, 0x04, 0x00800040u);
        }
        finally
        {
            BossMod.Dawntrail.Raid.SugarRiotSharedBounds.SugarRiotSharedBounds.RiverAOE.InvertForbiddenZone = false;
        }
        Map(462.4, 0x04, 0x00200010u); // RiverArena active
        var tempest = Cll1Fixture.Actor(220, 0x47A3u, new Vector3(87f, 0f, 92f));
        f.Actors.Add(tempest);
        f.Frame(462.5);
        Icon(463.0, 104, 602u);
        f.Frame(463.5, compare: true); // LightningStormHint + Highlightning!
        Eff(468.6, 42653u, 201);
        FbStart(f, 469.0, 220, 42651u, 1.5); FbFinish(f, 470.5, 220);
        var stormEvents = new List<(double T, uint Aid)>();
        for (var k = 0; k < 43; ++k) stormEvents.Add((475.1 + k * 0.4, 42650u));
        for (var k = 0; k < 7; ++k) stormEvents.Add((478.6 + k * 2.0, 42654u));
        for (var k = 0; k < 7; ++k) stormEvents.Add((479.3 + k * 2.0, 42655u));
        foreach (var (st, said) in stormEvents.OrderBy(e => e.T).ThenBy(e => e.Aid))
            Eff(st, said, 201);
        for (var k = 0; k < 4; ++k)
        {
            var pos = k == 0 ? new Vector3(115f, 0f, 92f) : new Vector3(100f, 0f, 115f);
            f.Change(220, a => a with { Position = pos });
            f.Frame(496.0 + k * 0.5);
            FbStart(f, 496.1 + k * 0.5, 220, 42651u, 0.2);
            FbFinish(f, 496.3 + k * 0.5, 220);
        }
        Icon(502.0, 102, 305u);
        for (var k = 0; k < 5; ++k) Eff(505.0 + k * 0.8, 42681u, 201);

        // 7. LavaArena + MousseDripTowers + Moussacre + Wingmark + LavaArenaEnd
        Map(510.0, 0x04, 0x02000100u);
        Map(523.4, 0x05, 0x00020001u); // LavaArena active
        Map(524.0, 0x45, 0x00020001u); // MousseDrip tower
        Map(524.1, 0x46, 0x00020001u);
        Icon(533.5, 102, 316u);
        FbStart(f, 534.0, 1, 42682u, 4.0);
        f.Frame(534.5, compare: true);
        FbFinish(f, 538.0, 1);
        for (var k = 0; k < 6; ++k) Eff(538.7 + k * 1.0, 42680u, 201, 102);
        Eff(544.5, 42683u, 201);
        for (var k = 6; k < 8; ++k) Eff(538.7 + k * 1.0, 42680u, 201, 102);
        Eff(550.5, 42653u, 201);
        Eff(552.3, 42659u, 201); // Towers 1 resolve
        FbStart(f, 552.6, 1, 42614u, 4.0); FbFinish(f, 556.6, 1);
        Map(559.7, 0x45, 0x00020001u);
        f.Change(100, a => a with { Statuses = [new(4163u, 0, 1, f.Native.Now.AddSeconds(3)) { SlotIndex = 0 }] });
        f.Frame(567.7);
        f.Change(100, a => a with { Statuses = [] });
        Eff(576.9, 42653u, 201);
        Eff(578.8, 42659u, 201); // Towers 2 resolve
        FbStart(f, 579.0, 1, 42684u, 5.0); FbFinish(f, 584.0, 1);
        Map(584.8, 0x05, 0x00080004u); // Arena returns to normal
        f.Frame(585.0);
        Check(f.Native.Arena == SugarNormalArena.Default, "M06S LavaArenaEnd restores DefaultArena");
    }
}
