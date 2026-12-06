using System.Numerics;
using BossMod;
using BossMod.Dawntrail.Foray.ForkedTowerBlood.FTB4Magitaur;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunForayTowersFinal(Action<string, Action> run)
    {
        run("ForayTowersFinal Lumina CFC BNpcName Action CastTime and Arena Bounds parity", ForayTowersFinalClient);
        run("ForayTowersFinal FTB4 Magitaur full mechanics conduits runeaxe holylance parity", Ftb4MagitaurFullTest);
        run("ForayTowersFinal BA4 ProtoOzma transitions blackhole orbs knockbacks stay parity", Ba4ProtoOzmaFullTest);
    }

    private static void ForayTowersFinalClient()
    {
        Initialize();
        var cfc1018 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1018);
        Check(cfc1018.HasValue && cfc1018.Value.TerritoryType.RowId == 1252, "Lumina CFC 1018 -> T1252");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13947) is { } n4 && !string.IsNullOrEmpty(n4.Singular.ToString()), "Lumina BNpcName 13947 FTB4Magitaur");

        var cfc639 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(639);
        Check(cfc639.HasValue && cfc639.Value.TerritoryType.RowId == 827, "Lumina CFC 639 -> T827");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(7981) is { } nBa4 && !string.IsNullOrEmpty(nBa4.Singular.ToString()), "Lumina BNpcName 7981 BA4ProtoOzma");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            [41543u] = 11, [41547u] = 14, [41562u] = 10, [41563u] = 10,
            [41568u] = 3, [41572u] = 8, [41573u] = 5, [41575u] = 8,
        };
        foreach (var def in new[] { ForkedBloodCatalog.Ftb4Magitaur, ForkedBloodCatalog.Ba4ProtoOzma })
        {
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue, $"{def.Key} Lumina Action {aid} exists");
                var exp = expectedExtra.GetValueOrDefault(aid, (sbyte)0);
                Check(row!.Value.ExtraCastTime100ms == exp, $"{def.Key} Action {aid} ExtraCastTime100ms == {exp}");
            }
        }
        foreach (var (aid, extra) in expectedExtra)
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue && row!.Value.ExtraCastTime100ms == extra, $"Lumina ExtraCastTime {aid} == {extra}");
            Check(MathF.Abs(ForkedBloodCatalog.ExtraCastTime(aid) * 10f - extra) < 0.01f, $"Catalog ExtraCastTime {aid} == {extra * 0.1f}");
        }

        // FTB4 Magitaur arena + custom Clipper shapes parity
        using (var f4 = FbFixture(ForkedBloodCatalog.Ftb4Magitaur))
        {
            f4.Frame(0);
            var srcArena = f4.Source!.Arena;
            for (var x = 666f; x <= 734f; x += 2.7f)
            {
                for (var z = -708f; z <= -639f; z += 2.7f)
                {
                    Check(srcArena.InBounds(new(x, z)) == f4.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"FTB4 InBounds mismatch at ({x:F1},{z:F1})");

                    static void CheckCustom(string label, AOEShapeCustom srcShape, WPos srcOrigin, JeunoClipperPolygonTemplate nativePoly, float px, float pz)
                    {
                        var sc = srcShape.Check(new(px, pz), srcOrigin, default);
                        var nc = nativePoly.Distance(px, pz) <= 0f;
                        // Boundary points within 0.03y of quantized vertices are not strict mismatches; test interior/exterior points
                        if (MathF.Abs(nativePoly.Distance(px, pz)) > 0.03f)
                            Check(sc == nc, $"FTB4 {label} contains mismatch at ({px:F2},{pz:F2}): src={sc} native={nc} dist={nativePoly.Distance(px, pz):F4}");
                    }

                    CheckCustom("CircleMinusSquares", FTB4Magitaur.CircleMinusSquares, srcArena.Center, ForkedBloodCatalog.Ftb4CircleMinusSquares, x, z);
                    CheckCustom("BigSpreadHint", FTB4Magitaur.BigSpreadHint, srcArena.Center, ForkedBloodCatalog.Ftb4BigSpreadHint, x, z);
                    CheckCustom("CircleMinusSquaresSpread", FTB4Magitaur.CircleMinusSquaresSpread, srcArena.Center, ForkedBloodCatalog.Ftb4CircleMinusSquaresSpread, x, z);
                    for (var i = 0; i < 3; ++i)
                    {
                        CheckCustom($"StackInside{i}", FTB4Magitaur.StackInsideSquare[i], srcArena.Center, ForkedBloodCatalog.Ftb4StackInsideSquare[i], x, z);
                        CheckCustom($"StackOutside{i}", FTB4Magitaur.StackOutsideSquare[i], srcArena.Center, ForkedBloodCatalog.Ftb4StackOutsideSquare[i], x, z);
                    }
                }
            }
        }

        // BA4 ProtoOzma 3-platform bounds parity
        using (var fBa4 = FbFixture(ForkedBloodCatalog.Ba4ProtoOzma))
        {
            fBa4.Frame(0);
            var srcArena = fBa4.Source!.Arena;
            for (var x = -54f; x <= 22f; x += 2.1f)
                for (var z = 2f; z <= 68f; z += 2.1f)
                    Check(srcArena.InBounds(new(x, z)) == fBa4.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"BA4 InBounds mismatch at ({x:F1},{z:F1})");
        }
    }

    private static void Ftb4MagitaurFullTest()
    {
        using var f = FbFixture(ForkedBloodCatalog.Ftb4Magitaur);
        // Position players across squares and add extra open-world player
        f.Change(100, a => a with { Position = ForkedBloodCatalog.Ftb4SquarePositions[0] + new Vector3(0f, 0f, -3f), ClassJob = 21 });
        f.Change(101, a => a with { Position = ForkedBloodCatalog.Ftb4SquarePositions[0] + new Vector3(0f, 0f, 4f), ClassJob = 19 });
        f.Change(102, a => a with { Position = ForkedBloodCatalog.Ftb4SquarePositions[1], ClassJob = 24 });
        f.Change(103, a => a with { Position = ForkedBloodCatalog.Ftb4SquarePositions[2], ClassJob = 31 });
        f.Actors.Add(Cll1Fixture.Actor(108, 0u, ForkedBloodCatalog.Ftb4SquarePositions[1] + new Vector3(2f, 0f, 0f)) with { Kind = 1, SubKind = 4 });
        f.Actors.Add(Cll1Fixture.Actor(109, 0u, ForkedBloodCatalog.Ftb4SquarePositions[2] + new Vector3(-2f, 0f, 0f)) with { Kind = 1, SubKind = 4 });
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(202, 0x233Cu, f.Center));
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "FTB4 active");

        void Eff(double at, uint aid, ulong caster, ulong target = 0) => f.EffectAt(at, aid, caster, target, default);
        // State 0x00000: UnsealedAura (39911)
        FbStart(f, 1.0, 201, 39911u, 5.0);
        f.Frame(3.0, compare: true);
        FbFinish(f, 6.0, 201, 39911u);
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x10000u, $"FTB4 -> Unseal 0x10000 actual={f.Native.ForkedBloodTimeline.StateId:X}");

        // State 0x10000: Unseal (close 41537 -> far wait)
        FbStart(f, 7.0, 1, 41537u, 5.0);
        f.Frame(9.0, compare: true);
        FbFinish(f, 12.0, 1);
        f.Frame(14.0, compare: true);
        for (var i = 0; i < 3; ++i)
        {
            var tBase = 15.0 + i * 3.0;
            for (var k = 0; k < 6; ++k)
                Eff(tBase + k * 0.1, 41540u, 201, 100);
        }
        Check(f.Native.ForkedBloodTimeline.StateId == 0x20000u, $"FTB4 -> AssassinsDagger 0x20000 actual={f.Native.ForkedBloodTimeline.StateId:X}");

        // State 0x20000: AssassinsDagger + CriticalAxeLanceBlow
        for (var d = 0; d < 3; ++d)
        {
            var did = (ulong)(300 + d);
            f.Actors.Add(Cll1Fixture.Actor(did, 0x46E6u, ForkedBloodCatalog.Ftb4SquarePositions[d]));
            FbStart(f, 25.0, did, 41569u, 5.0, f.Center + new Vector3(d * 3f, 0f, 0f));
        }
        f.Frame(27.0, compare: true);
        for (var wave = 1; wave <= 4; ++wave)
        {
            var tW = 30.0 + (wave - 1) * 2.0;
            for (var d = 0; d < 3; ++d)
                FbFinish(f, tW, (ulong)(300 + d), wave == 1 ? 41569u : 41570u);
        }
        Check(f.Native.ForkedBloodTimeline.StateId == 0x20040u, $"FTB4 Dagger wave 4 0x20040 actual={f.Native.ForkedBloodTimeline.StateId:X}");
        FbStart(f, 36.5, 1, 41547u, 5.0, f.Center); // CriticalLanceblowVisual
        for (var wave = 5; wave <= 7; ++wave)
        {
            var tW = 37.0 + (wave - 5) * 2.0;
            for (var d = 0; d < 3; ++d)
                Eff(tW, 41570u, (ulong)(300 + d), 0);
        }
        // State 0x20070: In OR Out AOEs (2 casts)
        FbFinish(f, 41.6, 1);
        Eff(41.7, 41550u, 201, 0);
        Eff(41.8, 41549u, 202, 0);
        Check(f.Native.ForkedBloodTimeline.StateId == 0x20080u, $"FTB4 Dagger wave 9 0x20080 actual={f.Native.ForkedBloodTimeline.StateId:X}");
        for (var wave = 9; wave <= 12; ++wave)
        {
            var tW = 42.5 + (wave - 9) * 2.0;
            for (var d = 0; d < 3; ++d)
                Eff(tW, wave == 12 ? 41571u : 41570u, (ulong)(300 + d), 0);
        }
        FbStart(f, 49.0, 1, 41543u, 5.0, f.Center); // CriticalAxeblowVisual
        FbFinish(f, 54.0, 1);
        Eff(54.2, 41545u, 201, 0);
        Eff(54.3, 41544u, 202, 0);
        Check(f.Native.ForkedBloodTimeline.StateId == 0x30000u, $"FTB4 -> ForkedFury 0x30000 actual={f.Native.ForkedBloodTimeline.StateId:X}");

        // State 0x30000: ForkedFury with SID 4339 (0x353) -> Unseal
        f.Change(1, a => a with { Statuses = [new(4339u, 0x353, 1, f.Native.Now.AddSeconds(30))] });
        FbStart(f, 55.0, 1, 41573u, 4.5);
        FbFinish(f, 59.6, 1);
        FbStart(f, 59.7, 201, 41574u, 0.5, target: 100);
        FbStart(f, 59.7, 202, 41574u, 0.5, target: 101);
        FbFinish(f, 60.2, 201, 41574u, target: 100);
        FbFinish(f, 60.2, 202, 41574u, target: 101);
        for (var k = 0; k < 12; ++k) Eff(63.0 + k * 0.1, 41540u, 201, 100);
        Check(f.Native.ForkedBloodTimeline.StateId == 0x40000u, $"FTB4 -> AuraBurstHoly 0x40000 actual={f.Native.ForkedBloodTimeline.StateId:X}");

        // State 0x40000: AuraBurstHoly + UniversalConduit + PhantomBerserker
        f.Actors.Add(Cll1Fixture.Actor(400, 0x46F9u, ForkedBloodCatalog.Ftb4SquarePositions[0] + new Vector3(0f, 0f, -1f)));
        f.Actors.Add(Cll1Fixture.Actor(401, 0x46EBu, ForkedBloodCatalog.Ftb4SquarePositions[1]) with { Hp = 10000, MaxHp = 10000, Name = "Lance Empowerment Conduit" });
        f.Change(100, a => a with { Statuses = [new(4359u, 0, 1, f.Native.Now.AddSeconds(60))] });
        FbStart(f, 65.0, 1, 41563u, 19.0);
        f.Frame(67.0, compare: true);
        f.Frame(81.0, compare: true); // <6s global hint check
        Eff(81.5, 41565u, 400, 101); // ArcaneReaction
        Eff(82.0, 41564u, 401, 102); // ArcaneRecoil removes 401
        f.Change(100, a => a with { Statuses = [] });
        FbFinish(f, 84.0, 1);
        Eff(84.2, 39910u, 201, 0);
        Check(f.Native.ForkedBloodTimeline.StateId == 0x50000u, $"FTB4 -> SagesStaff 0x50000 actual={f.Native.ForkedBloodTimeline.StateId:X}");

        // State 0x50000: SagesStaff (2 rounds x 3 casts)
        for (var s = 0; s < 3; ++s) f.Actors.Add(Cll1Fixture.Actor((ulong)(500 + s), 0x46E5u, ForkedBloodCatalog.Ftb4SquarePositions[s] + new Vector3(1f, 0f, 1f)));
        for (var s = 0; s < 3; ++s)
            f.Frame(86.0 + s * 0.05, packet: new MechanicEventPlayActionTimeline((ulong)(500 + s), (ushort)0x11D4), native: () => f.Region.PlayActionTimeline((ulong)(500 + s), (ushort)0x11D4));
        FbStart(f, 87.0, 1, 41547u, 5.0, f.Center);
        FbFinish(f, 92.0, 1);
        Eff(92.2, 41550u, 201, 0);
        Eff(92.3, 41549u, 202, 0);
        for (var s = 0; s < 3; ++s) Eff(94.0 + s * 0.1, 41567u, (ulong)(500 + s), 100);
        for (var s = 0; s < 3; ++s)
            f.Frame(96.0 + s * 0.05, packet: new MechanicEventPlayActionTimeline((ulong)(500 + s), (ushort)0x11D4), native: () => f.Region.PlayActionTimeline((ulong)(500 + s), (ushort)0x11D4));
        FbStart(f, 97.0, 1, 41543u, 5.0, f.Center);
        FbFinish(f, 102.0, 1);
        Eff(102.2, 41545u, 201, 0);
        Eff(102.3, 41544u, 202, 0);
        for (var s = 0; s < 3; ++s) Eff(104.0 + s * 0.1, 41567u, (ulong)(500 + s), 100);
        Check(f.Native.ForkedBloodTimeline.StateId == 0x60000u, $"FTB4 -> UnsealedAura2 0x60000 actual={f.Native.ForkedBloodTimeline.StateId:X}");

        // Fast-forward 0x60000 UnsealedAura + 0x70000 Unseal
        FbStart(f, 106.0, 201, 39911u, 5.0); FbFinish(f, 111.0, 201, 39911u);
        for (var k = 0; k < 18; ++k) Eff(113.0 + k * 0.1, 41542u, 201, 100);
        Check(f.Native.ForkedBloodTimeline.StateId == 0x80000u, $"FTB4 -> RuneAxe 0x80000 actual={f.Native.ForkedBloodTimeline.StateId:X}");

        // State 0x80000: RuneAxe (PreyGreaterAxebit 4337 + PreyLesserAxebit 4336)
        FbStart(f, 116.0, 1, 41551u, 5.0);
        f.Frame(117.0, compare: true);
        FbFinish(f, 121.0, 1);
        f.Change(100, a => a with { Statuses = [new(4337u, 0, 1, f.Native.Now.AddSeconds(8))] });
        f.Change(101, a => a with { Statuses = [new(4336u, 0, 1, f.Native.Now.AddSeconds(12))] });
        f.Change(102, a => a with { Statuses = [new(4336u, 0, 1, f.Native.Now.AddSeconds(20))] });
        f.Frame(121.5, compare: true);
        f.Change(100, a => a with { Statuses = [] });
        Eff(129.0, 41553u, 201, 100);
        f.Change(101, a => a with { Statuses = [] });
        Eff(133.0, 41552u, 201, 101);
        Eff(133.1, 41552u, 202, 101);
        Check(f.Native.ForkedBloodTimeline.StateId == 0x80030u, $"FTB4 -> RuneAxe crit 0x80030 actual={f.Native.ForkedBloodTimeline.StateId:X}");
        for (var c = 0; c < 4; ++c) Eff(135.0 + c * 0.1, 41550u, 201, 0);
        f.Change(102, a => a with { Statuses = [] });
        f.Frame(140.0, compare: true);
        Check(f.Native.ForkedBloodTimeline.StateId == 0x90000u, $"FTB4 -> ForkedFury2 0x90000 actual={f.Native.ForkedBloodTimeline.StateId:X}");

        // Fast-forward 0x90000 + 0xA0000 + 0xB0000 + 0xC0000 -> 0xD0000 HolyLance
        f.Actors.RemoveAll(a => a.Id is 400 or 401);
        FbStart(f, 142.0, 201, 41574u, 0.5, target: 100);
        FbStart(f, 142.0, 202, 41574u, 0.5, target: 101);
        FbFinish(f, 142.5, 201, 41574u, target: 100);
        FbFinish(f, 142.5, 202, 41574u, target: 101);
        for (var k = 0; k < 12; ++k) Eff(144.0 + k * 0.1, 41540u, 201, 100);
        FbStart(f, 146.0, 1, 41563u, 5.0); f.Frame(147.0, compare: false); FbFinish(f, 151.0, 1); Eff(151.1, 39910u, 201, 0);
        for (var d = 0; d < 3; ++d) FbStart(f, 151.5, (ulong)(300 + d), 41569u, 5.0, f.Center + new Vector3(d * 3f, 0f, 0f));
        for (var w = 0; w < 7; ++w) for (var d = 0; d < 3; ++d) FbFinish(f, 152.0 + w * 0.25 + d * 0.05, (ulong)(300 + d), w == 0 ? 41569u : 41570u);
        Eff(154.0, 41550u, 201, 0); Eff(154.1, 41549u, 202, 0);
        for (var w = 0; w < 5; ++w) for (var d = 0; d < 3; ++d) Eff(154.5 + w * 0.2 + d * 0.03, w == 4 ? 41571u : 41570u, (ulong)(300 + d), 0);
        Eff(156.5, 41550u, 201, 0); Eff(156.6, 41549u, 202, 0);
        for (var k = 0; k < 18; ++k) Eff(158.0 + k * 0.1, 41542u, 201, 100);
        Check(f.Native.ForkedBloodTimeline.StateId == 0xD0000u, $"FTB4 -> HolyLance 0xD0000 actual={f.Native.ForkedBloodTimeline.StateId:X}");

        // State 0xD0000: HolyLance + HolyIV + HolyIVHints
        FbStart(f, 161.0, 1, 41547u, 5.0, f.Center);
        for (var l = 0; l < 12; ++l)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(600 + l), 0x46E4u, l % 4 == 3 ? f.Center : ForkedBloodCatalog.Ftb4SquarePositions[l % 4]));
        f.Change(100, a => a with { Statuses = [new(4338u, 0, 1, f.Native.Now.AddSeconds(15))] });
        f.Change(102, a => a with { Statuses = [new(4338u, 0, 1, f.Native.Now.AddSeconds(25))] });
        f.Change(103, a => a with { Statuses = [new(4338u, 0, 1, f.Native.Now.AddSeconds(35))] });
        FbFinish(f, 166.0, 1);
        Eff(166.1, 41550u, 201, 0);
        Eff(166.2, 41549u, 202, 0);
        for (var step = 1; step <= 12; ++step)
        {
            Eff(167.0 + step * 0.5, 41558u, 600, 0);
            if (step is 1 or 5 or 9)
                f.Frame(167.1 + step * 0.5, compare: true);
            if (step is 3 or 7 or 11)
                Eff(167.2 + step * 0.5, 41559u, 201, 100);
        }
        Eff(175.0, 41550u, 201, 0);
        Eff(175.1, 41549u, 202, 0);
        Check(f.Native.ForkedBloodTimeline.StateId == 0xE0000u, $"FTB4 -> post HolyLance 0xE0000 actual={f.Native.ForkedBloodTimeline.StateId:X}");
    }

    private static void Ba4ProtoOzmaFullTest()
    {
        using var f = FbFixture(ForkedBloodCatalog.Ba4ProtoOzma);
        f.Change(1, a => a with { Position = ForkedBloodCatalog.Ba4RawCenter });
        f.Change(100, a => a with { Position = new(-17.043f, 0f, 52f), ClassJob = 21 });
        f.Change(101, a => a with { Position = new(-36f, 0f, 18f), ClassJob = 24 });
        f.Change(102, a => a with { Position = new(4f, 0f, 18f), ClassJob = 31 });
        f.Actors.Add(Cll1Fixture.Actor(201, 0x2629u, new(-17.043f, 0f, 52f))); // Helper
        f.Actors.Add(Cll1Fixture.Actor(202, 0x25E9u, new(-58f, 0f, 29.01f)));  // Shadow X = -58
        f.Actors.Add(Cll1Fixture.Actor(203, 0x25EBu, new(-15f, 0f, 50f)));    // ArsenalUrolith
        f.Actors.Add(Cll1Fixture.Actor(204, 0x1EA1A1u, new(-17.043f, 0f, 52f))); // Valid BlackHole buffer
        f.Actors.Add(Cll1Fixture.Actor(205, 0x1EA1A1u, new(-17.043f, 0f, 44.5f))); // Filtered Z==44 actor
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "BA4 active");

        void Eff(double at, uint aid, ulong caster, ulong target = 0) => f.EffectAt(at, aid, caster, target, default);
        // 1. TransitionAttacks Star + Shadow Pyramid + Cube
        Eff(1.0, 14258u, 1, 0);
        f.Frame(2.0, compare: true);
        Eff(3.0, 14261u, 201, 0);

        // Cube + AutoAttacksSphere -> AutoAttacksCube + BlackHole
        Eff(4.0, 14251u, 201, 100);
        Eff(4.1, 14251u, 201, 101);
        Eff(4.2, 14251u, 201, 102);
        Eff(5.0, 14239u, 1, 0); // TransfigurationSphere3 -> BlackHole active
        Check(f.Native.ba4BlackHoles.Count == 1, $"BlackHole should exclude Z==44 actor, got {f.Native.ba4BlackHoles.Count}");
        f.Frame(5.5, compare: true);
        f.Change(100, a => a with { Position = new(-17.043f, 0f, 52f) });
        f.Frame(6.0, compare: true); // BlackHole covered by 100
        Eff(7.0, 14237u, 1, 0); // BlackHole clear

        Eff(8.0, 14238u, 1, 0); // Cube Donut
        Eff(8.5, 14240u, 1, 0); // FlareStarVisual -> AutoAttacksCube baits
        f.Frame(9.0, compare: true);
        Eff(10.0, 14252u, 201, 100); Eff(10.0, 14252u, 201, 101); Eff(10.0, 14252u, 201, 102);
        Eff(11.0, 14241u, 201, 0); // Clear Cube Donut

        // 2. Pyramid + Shadow Pyramid -> clear -> ShootingStar KB + SDInvertedCone
        Eff(12.0, 14244u, 1, 0);
        Eff(12.1, 14244u, 202, 0);
        Eff(12.2, 14246u, 1, 0);
        f.Frame(12.3, compare: true); // Triggers AutoAttacksPyramid
        for (var r = 0; r < 4; ++r) Eff(12.4 + r * 0.05, 14247u, 201, 0);
        FbStart(f, 12.6, 201, 14264u, 5.0, new(-17.043f, 0f, 52f)); // (int)-17.043 == -17
        f.Frame(13.0, compare: true);
        FbFinish(f, 17.5, 201, 14264u);
        Eff(18.0, 14259u, 1, 0);

        // 3. Ozmaspheres (Tank SDInvertedRect vs Non-tank Capsule)
        f.Actors.Add(Cll1Fixture.Actor(206, 0x25EAu, new(-15f, 0f, 53f)) with { Rotation = 0.5f });
        f.Frame(19.0, compare: true); // Viewer is Tank (ClassJob 21)
        f.Change(100, a => a with { ClassJob = 24 });
        f.Frame(19.5, compare: true); // Viewer is DPS (ClassJob 24 -> Capsule)
        f.Change(206, a => a with { Dead = true });
        f.Frame(20.0, compare: true);

        // 4. Tornado + MeteorStack + MeteorBait + MeteorImpact + Holy KB
        FbStart(f, 21.0, 203, 14255u, 5.0, target: 101);
        f.Frame(22.0, compare: true);
        FbFinish(f, 26.0, 203, 14255u);
        f.Frame(27.0, packet: new MechanicEventIcon(62u, 101, 101), native: () => f.Region.Icon(101, 62u, 101));
        f.Frame(27.5, packet: new MechanicEventIcon(57u, 102, 102), native: () => f.Region.Icon(102, 57u, 102));
        f.Frame(28.0, compare: true);
        FbStart(f, 28.5, 203, 14256u, 4.0, new(-17.043f, 0f, 52f)); // Clears MeteorBait, activates MeteorImpact
        Eff(29.0, 14248u, 201, 0); // Clears MeteorStack
        FbFinish(f, 32.5, 203, 14256u);

        FbStart(f, 33.0, 1, 14249u, 4.0, f.Center); // Holy KB 3f + SDInvertedCircle
        f.Frame(34.0, compare: true);
        FbFinish(f, 37.0, 1, 14249u);

        // 5. AccelerationBomb StayMove + SpecialMode
        f.Change(100, a => a with { TargetId = 1, Statuses = [new(1072u, 0, 1, f.Native.Now.AddSeconds(2.5))] });
        f.Frame(38.0, compare: true);
        Check(f.Native.ForkedBloodSpecialMode(f.NativeViewer) is { Mode: "Pyretic" }, "BA4 SpecialMode == Pyretic");
        f.Change(100, a => a with { TargetId = 0, Statuses = [] });
        f.Frame(41.0, compare: true);
        Check(f.Native.ForkedBloodSpecialMode(f.NativeViewer) == null, "BA4 SpecialMode cleared");
    }
}
