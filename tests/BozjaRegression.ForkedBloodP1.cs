using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunForkedBloodP1(Action<string, Action> run)
    {
        run("ForkedBloodP1 Lumina CFC BNpcName Action CastTime and Arena parity", ForkedBloodP1ClientAndArenas);
        run("ForkedBloodP1 FTB1 DemonTablet full mechanics towers knockbacks dispel parity", Ftb1DemonTabletFullTest);
        run("ForkedBloodP1 FTB2 DeadStars 3-phase NpcYell decisive chaos snowboulder spread parity", Ftb2DeadStarsFullTest);
        run("ForkedBloodP1 FTB3 MarbleDragon blizzard icewind towers legacy dispel parity", Ftb3MarbleDragonFullTest);
    }

    private static CastrumFixture FbFixture(BozjaDefinition def, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: def);
        f.Change(100, a => a with { ClassJob = 21, Hp = 100000, MaxHp = 100000 });
        f.Change(101, a => a with { Position = f.Center + new Vector3(2, 0, 2), ClassJob = 19, Hp = 100000, MaxHp = 100000 });
        f.Change(102, a => a with { Position = f.Center + new Vector3(-2, 0, 2), ClassJob = 24, Hp = 100000, MaxHp = 100000 });
        f.Change(103, a => a with { Position = f.Center + new Vector3(0, 0, -2), ClassJob = 31, Hp = 100000, MaxHp = 100000 });
        return f;
    }

    private static void FbStart(CastrumFixture f, double at, ulong actorId, uint aid, double total, Vector3 point = default, float rot = 0f, ulong target = 0)
    {
        var cast = new ReplayCast(aid, target, point == default ? f.Center : point, rot,
            START.AddSeconds(at), START.AddSeconds(at + total + .3f), false, false)
        {
            IsSpell = true,
            TotalTime = (float)total,
        };
        f.Change(actorId, a => a with { Rotation = rot, Cast = cast });
        f.Frame(at, compare: true);
    }

    private static void FbFinish(CastrumFixture f, double at, ulong actorId, uint aid = 0, ulong target = 0, Vector3 point = default, params ulong[] targets)
    {
        f.Change(actorId, a => a with { Cast = null });
        if (aid != 0)
            f.EffectAt(at, aid, actorId, target, point, targets.Length == 0 ? [100] : targets);
        else
            f.Frame(at, compare: true);
    }

    private static void FbNpcYell(CastrumFixture f, double at, ulong actorId, ushort yellId)
        => f.Frame(at, packet: new MechanicEventNpcYell(actorId, yellId), native: () => f.Region.NpcYell(actorId, yellId));

    private static void ForkedBloodP1ClientAndArenas()
    {
        Initialize();
        var cfc1018 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1018);
        Check(cfc1018.HasValue && cfc1018.Value.TerritoryType.RowId == 1252, "Lumina CFC 1018 -> Territory 1252");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13760) is { } n1 && !string.IsNullOrEmpty(n1.Singular.ToString()), "Lumina BNpcName 13760 FTB1");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13737) is { } n2 && !string.IsNullOrEmpty(n2.Singular.ToString()), "Lumina BNpcName 13737 FTB2");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13838) is { } n3 && !string.IsNullOrEmpty(n3.Singular.ToString()), "Lumina BNpcName 13838 FTB3");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            [42421u] = 7, [42471u] = 6,
            [30705u] = 16, [30657u] = 8, [30696u] = 20, [30614u] = 8, [30616u] = 16, [30061u] = 16,
            [41543u] = 11, [41547u] = 14, [41562u] = 10, [41563u] = 10, [41568u] = 3, [41572u] = 8, [41573u] = 5, [41575u] = 8,
        };
        foreach (var def in ForkedBloodCatalog.Definitions)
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
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid) is { } r && r.ExtraCastTime100ms == extra, $"Lumina ExtraCastTime {aid} == {extra}");

        // FTB1 arena parity
        using (var f1 = FbFixture(ForkedBloodCatalog.Ftb1DemonTablet))
        {
            f1.Frame(0);
            void CheckFtb1Bounds(string tag)
            {
                for (var x = 682f; x <= 718f; x += 2.3f)
                    for (var z = 344f; z <= 414f; z += 2.7f)
                        Check(f1.Source!.Arena.InBounds(new(x, z)) == f1.Native.Arena.Contains(new(x, 0f, z), 0f),
                            $"FTB1 {tag} InBounds at {x:F1},{z:F1}");
            }
            CheckFtb1Bounds("Default");
            f1.Frame(0.5, packet: new MechanicEventMapEffect(0x01, 0x00020001u), native: () => f1.Region.MapEffect(0x01, 0x00020001u));
            CheckFtb1Bounds("Rotation");
            f1.Frame(1.0, packet: new MechanicEventMapEffect(0x00, 0x00080004u), native: () => f1.Region.MapEffect(0x00, 0x00080004u));
            CheckFtb1Bounds("Complete");
        }

        // FTB2 arena parity
        using (var f2 = FbFixture(ForkedBloodCatalog.Ftb2DeadStars))
        {
            f2.Frame(0);
            for (var x = -842f; x <= -758f; x += 3.1f)
                for (var z = 317f; z <= 403f; z += 3.1f)
                    Check(f2.Source!.Arena.InBounds(new(x, z)) == f2.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"FTB2 Starting InBounds at {x:F1},{z:F1}");
        }

        // FTB3 arena parity
        using (var f3 = FbFixture(ForkedBloodCatalog.Ftb3MarbleDragon))
        {
            f3.Frame(0);
            for (var x = -378f; x <= -296f; x += 3.1f)
                for (var z = 115f; z <= 200f; z += 3.1f)
                    Check(f3.Source!.Arena.InBounds(new(x, z)) == f3.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"FTB3 Starting InBounds at {x:F1},{z:F1}");
        }
    }

    private static void Ftb1DemonTabletFullTest()
    {
        using var f = FbFixture(ForkedBloodCatalog.Ftb1DemonTablet);
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, new(700f, 0f, 360f)));
        f.Actors.Add(Cll1Fixture.Actor(202, 0x233Cu, new(700f, 0f, 398f)));
        f.Actors.Add(Cll1Fixture.Actor(203, 0x233Cu, new(700f, 0f, 379f)));
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "FTB1 active");

        // State 0x00000: DemonicDarkII
        FbStart(f, 1, 1, 41734, 5);
        FbFinish(f, 6, 1, 41903);

        // State 0x10000: RayOfIgnorance + LandingKnockback (North half)
        var t1 = f.Native.ForkedBloodTimeline!.StateId;
        Check(t1 == 0x10000u, $"FTB1 state 0x10000 actual={t1:X}");
        FbStart(f, 6.5, 201, 41717, 10.5, new(700f, 0f, 379f), MathF.PI); // Ray South
        FbStart(f, 6.5, 202, 43794, 10.5, new(700f, 0f, 379f), 0f); // KB North
        f.Change(100, a => a with { Position = new(700f, 0f, 390f) });
        f.Frame(7.0, compare: true);
        FbFinish(f, 17.0, 201, 41717);
        FbFinish(f, 17.0, 202, 43794);

        // State 0x20000: skip quickly -> 0x30000 OccultChisel
        FbStart(f, 17.5, 201, 41717, 10.5, new(700f, 0f, 379f), 0f);
        FbFinish(f, 28.0, 201, 41717);
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x30000u, "FTB1 state 0x30000");
        FbStart(f, 28.5, 201, 41736, 8.5, target: 101);
        FbFinish(f, 37.0, 201, 41736, target: 101, targets: [101]);

        // State 0x40000: DemonographTowers (prioritizeInsufficient)
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x40000u, "FTB1 state 0x40000");
        FbStart(f, 37.5, 201, 41720, 15.0, new(692f, 0f, 360f));
        FbStart(f, 37.5, 202, 41720, 15.0, new(708f, 0f, 398f));
        FbStart(f, 38.0, 203, 41812, 10.5, new(700f, 0f, 379f));
        FbFinish(f, 48.5, 203, 41812);
        FbFinish(f, 52.5, 201, 41720);
        FbFinish(f, 52.5, 202, 41720);

        // State 0x50000: Rotation + LacunateStream
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x50000u, "FTB1 state 0x50000");
        FbStart(f, 53.0, 1, 41729, 8.0, new(700f, 0f, 379f), 0f); // RotateRight 1
        FbStart(f, 53.5, 201, 41731, 8.8, new(700f, 0f, 379f), 0f);
        FbFinish(f, 62.3, 201, 41731); // NumCasts = 1
        FbFinish(f, 62.3, 1, 41729);
        FbStart(f, 63.0, 1, 41730, 8.0, new(700f, 0f, 379f), 0f); // RotateLeft 2 -> activates LacunateStream!
        for (var i = 0; i < 3; ++i)
        {
            var id = (ulong)(210 + i);
            f.Actors.Add(Cll1Fixture.Actor(id, 0x233Cu, new(700f, 0f, 379f)));
            FbStart(f, 63.2, id, 41731, 8.8, new(700f, 0f, 379f), 0f);
        }
        f.Frame(63.5, compare: true);
        for (var i = 0; i < 3; ++i) FbFinish(f, 72.0, (ulong)(210 + i), 41731);
        FbFinish(f, 72.0, 1, 41730);
        for (var i = 0; i < 5; ++i)
            f.EffectAt(75.0 + i * 1.0, 41726, 201, 100, new(700f, 0f, 379f));

        // State 0x60000: Cometeor
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x60000u, "FTB1 state 0x60000");
        f.Actors.Add(Cll1Fixture.Actor(250, 0x1EBD76u, new(705f, 0f, 360f)));
        f.Change(100, a => a with { Statuses = [new(4354u, 0, 1, f.Native.Now.AddSeconds(12))] });
        f.Frame(81.0, compare: true);
        FbStart(f, 82.0, 201, 41812, 10.5, new(700f, 0f, 379f));
        FbStart(f, 82.0, 202, 41703, 13.0, target: 100);
        FbFinish(f, 92.5, 201, 41812);
        FbStart(f, 93.0, 201, 41702, 10.5, new(705f, 0f, 360f)); // Clears bait
        FbFinish(f, 95.0, 202, 41703, target: 100); // Stack 1..4
        for (var s = 0; s < 3; ++s)
        {
            FbStart(f, 95.2 + s * 0.6, 202, 41704, 1.0, target: 101);
            FbFinish(f, 95.6 + s * 0.6, 202, 41704, target: 101, targets: [101]);
        }
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x60040u, "FTB1 state 0x60040");
        FbFinish(f, 103.5, 201, 41702);

        // State 0x70000 Rotation -> 0x80000 Summon + DarkDefenses Dispel
        for (var r = 0; r < 4; ++r) { FbStart(f, 104.0 + r * 0.3, 201, 41731, 1.0, new(700f, 0f, 379f)); FbFinish(f, 104.2 + r * 0.3, 201, 41731); }
        for (var l = 0; l < 5; ++l) f.EffectAt(107.0 + l * 0.2, 41726, 201, 100, new(700f, 0f, 379f));
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x80000u, "FTB1 state 0x80000");
        FbStart(f, 109.0, 1, 41741, 10.0, new(700f, 0f, 379f));
        FbFinish(f, 119.0, 1, 41741);
        f.Actors.Add(Cll1Fixture.Actor(260, 0x470Cu, new(695f, 0f, 365f)) with
        {
            Targetable = true,
            InCombat = true,
            Statuses = [new(4355u, 0, 1, f.Native.Now.AddSeconds(30))],
        });
        f.Frame(120.0, compare: true);
        Check(f.Native.ForkedBloodDispelTargets().Any(d => d.Actor.Id == 260), "FTB1 DarkDefenses dispel diagnostic present");
        f.Change(260, a => a with { Dead = true, Targetable = false });
        f.Frame(122.0, compare: true);

        // State 0x90000 GravityTowers + EraseGravity
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x90000u, "FTB1 state 0x90000");
        f.Actors.Add(Cll1Fixture.Actor(204, 0x233Cu, new(695f, 0f, 390f)));
        FbStart(f, 123.0, 201, 41711, 21.0, new(700f, 0f, 360f));
        FbStart(f, 123.0, 202, 41713, 21.0, new(700f, 0f, 398f));
        FbStart(f, 123.5, 203, 41812, 10.5, new(700f, 0f, 379f));
        FbStart(f, 124.0, 204, 41707, 14.0, new(695f, 0f, 390f));
        FbFinish(f, 134.0, 203, 41812);
        f.EffectAt(138.0, 41707, 204, 100, new(695f, 0f, 390f), 100);
        FbFinish(f, 138.0, 204);
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x90030u, "FTB1 state 0x90030");
    }

    private static void Ftb2DeadStarsFullTest()
    {
        using var f = FbFixture(ForkedBloodCatalog.Ftb2DeadStars);
        f.Actors.Add(Cll1Fixture.Actor(2, 0x4788u, new(-790f, 0f, 360f)) with { Targetable = true, InCombat = true }); // Phobos
        f.Actors.Add(Cll1Fixture.Actor(3, 0x4787u, new(-810f, 0f, 360f)) with { Targetable = true, InCombat = true }); // Nereid
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, new(-800f, 0f, 360f)));
        f.Actors.Add(Cll1Fixture.Actor(202, 0x233Cu, new(-800f, 0f, 360f)));
        f.Frame(0);
        Check(f.Native.Active && f.Native.ForkedBloodPhase == 0, "FTB2 active in P0");

        // DecisiveBattle + ArenaChange
        FbStart(f, 1.0, 1, 42490, 6.0, new(-800f, 0f, 345f));
        FbStart(f, 1.0, 2, 42492, 6.0, new(-785f, 0f, 370f));
        FbStart(f, 1.0, 3, 42491, 6.0, new(-815f, 0f, 370f));
        f.Frame(2.0, compare: true);
        FbFinish(f, 7.0, 1, 42490); FbFinish(f, 7.0, 2, 42492); FbFinish(f, 7.0, 3, 42491);
        f.Actors.Add(Cll1Fixture.Actor(300, 0x1EBDACu, new(-800f, 0f, 360f))); // Deathwall
        f.Change(100, a => a with { Tethers = [new ReplayTether(249, 2)] }); // Tethered to Phobos
        f.Frame(7.9, compare: true);
        Check(f.Native.ForkedBloodTargetPriority(f.NativeViewer, f.Actors.First(a => a.Id == 2)) == null
            && f.Native.ForkedBloodTargetPriority(f.NativeViewer, f.Actors.First(a => a.Id == 1)) == -2
            && f.Native.ForkedBloodTargetPriority(f.NativeViewer, f.Actors.First(a => a.Id == 3)) == -2,
            "FTB2 DecisiveBattle per-viewer target priority");

        // SliceNDice
        FbStart(f, 8.5, 201, 42498, 5.0, target: 101);
        FbFinish(f, 13.5, 201, 42498, target: 101, targets: [101]);

        // ThreeBodyProblem1: Circle + PrimordialChaos
        FbStart(f, 14.0, 201, 42551, 7.0, new(-800f, 0f, 360f));
        FbFinish(f, 21.0, 201, 42551);
        FbStart(f, 22.0, 2, 42457, 5.0);
        f.EffectAt(27.0, 42460, 201, 100, default);
        FbFinish(f, 27.0, 2);
        f.Change(100, a => a with { Statuses = [new(4441u, 1, 1, f.Native.Now.AddSeconds(20))] }); // NovaOoze (+1)
        f.Frame(28.0, compare: true);
        FbStart(f, 28.5, 201, 42464, 2.5, new(-790f, 0f, 360f)); // Blue
        FbStart(f, 28.5, 202, 42463, 2.5, new(-810f, 0f, 360f)); // Red
        f.Frame(29.0, compare: true);

        // Finish PrimordialChaos (4 telegraphs, 16 effects) + NoxiousNova (42470)
        FbFinish(f, 30.5, 201, 42464);
        FbFinish(f, 30.5, 202, 42463);
        for (var i = 0; i < 3; ++i)
        {
            var t = 30.7 + i * 0.4;
            FbStart(f, t, 201, 42464, 0.2, new(-790f, 0f, 360f));
            FbStart(f, t, 202, 42463, 0.2, new(-810f, 0f, 360f));
            FbFinish(f, t + 0.2, 201, 42464);
            FbFinish(f, t + 0.2, 202, 42463);
        }
        for (var i = 0; i < 16; ++i)
            f.EffectAt(32.0 + i * 0.05, (i & 1) == 0 ? 42468u : 42467u, 201, 100, default, [100, 101]);
        f.EffectAt(33.0, 42470, 201, 100, default);

        // Vengeful + DecisiveBattleStatus + DeltaAttack + FireStrike1
        FbStart(f, 33.5, 1, 42431, 0.5, new(-800f, 0f, 360f), 0f);
        FbFinish(f, 34.0, 1, 42431);
        f.Change(100, a => a with { Tethers = [new ReplayTether(249, 2)] });
        f.Frame(34.5, compare: true);
        for (var i = 0; i < 6; ++i) f.EffectAt(35.0 + i * 0.1, 42558, 201, 100, default);
        foreach (var tid in new[] { 100ul, 101ul, 102ul }) f.EffectAt(36.0, 42500, 201, tid, default, tid);
        for (var i = 0; i < 3; ++i) f.EffectAt(36.2 + i * 0.1, 42502, 201, 100ul + (ulong)i, default, [100, 101, 102, 103]);

        // ThreeBodyProblem2: Circle + Snowboulder + Avalaunch + ChillingCollision + Snowball enrage
        FbStart(f, 39.0, 201, 42551, 0.5, new(-800f, 0f, 360f));
        FbFinish(f, 39.5, 201, 42551);
        f.Change(100, a => a with { Tethers = [] });
        for (var round = 0; round < 3; ++round)
        {
            var bt = 40.0 + round * 1.0;
            FbStart(f, bt, 201, 42447, 0.6, new(-780f, 0f, 360f));
            FbStart(f, bt, 202, 42447, 0.6, new(-820f, 0f, 360f));
            if (round == 2)
            {
                AfIcon(f, bt + 0.1, 100u, 100ul);
                AfIcon(f, bt + 0.2, 100u, 101ul);
            }
            FbFinish(f, bt + 0.6, 201, 42448, targets: [100]);
            FbFinish(f, bt + 0.7, 202, 42448, targets: [101]);
        }
        f.EffectAt(43.2, 42452, 201, 100, default);
        f.EffectAt(43.5, 42450, 201, 100, default, [100, 101, 102, 103]);
        FbStart(f, 44.0, 3, 42453, 1.0, new(-810f, 0f, 360f));
        FbFinish(f, 44.5, 3);

        // Vengeful -> DecisiveBattleStatus -> DeltaAttack -> FireStrike2 -> ThreeBodyProblem3 (PhaseChange active) -> NpcYell 18519 -> Phase 1
        FbStart(f, 45.0, 1, 42431, 0.5, new(-800f, 0f, 360f), 0f);
        FbFinish(f, 45.5, 1, 42431);
        f.Change(100, a => a with { Tethers = [new ReplayTether(249, 2)] });
        f.Frame(46.0, compare: true);
        for (var i = 0; i < 6; ++i) f.EffectAt(46.2 + i * 0.05, 42558, 201, 100, default);
        foreach (var tid in new[] { 100ul, 101ul, 102ul }) f.EffectAt(47.0, 42503, 201, tid, default, tid);
        FbStart(f, 47.2, 201, 42498, 0.5, target: 101);
        FbFinish(f, 47.7, 201, 42498, target: 101, targets: [101]);
        for (var i = 0; i < 3; ++i) f.EffectAt(48.0 + i * 0.05, 42502, 201, 100ul + (ulong)i, default, [100, 101, 102, 103]);
        f.Actors.Add(Cll1Fixture.Actor(400, 0x478Du, new(-800f, 0f, 360f)) with { Targetable = true, InCombat = true, Hp = 100000, MaxHp = 100000 });
        f.Frame(48.5, compare: true);
        FbNpcYell(f, 49.0, 400, 18519);
        Check(f.Native.ForkedBloodPhase == 1 && f.Source!.StateMachine.ActivePhaseIndex == 1, "FTB2 transitioned to Phase 1 via NpcYell 18519");

        // Phase 1 Vengeful -> SixHandedFistfight -> Donut arena -> CollateralDamage
        FbStart(f, 49.4, 1, 42431, 0.3, new(-800f, 0f, 360f), 0f);
        FbFinish(f, 49.7, 1, 42431);
        FbStart(f, 50.0, 201, 42472, 2.0, new(-800f, 0f, 360f));
        FbFinish(f, 52.0, 201, 42472);
        f.EffectAt(52.2, 42473, 201, 100, new(-800f, 0f, 360f));
        FbStart(f, 53.0, 400, 42477, 5.0);
        FbStart(f, 53.0, 201, 42478, 5.0, new(-800f, 0f, 360f), 0f);
        f.Frame(53.5, compare: true);
        FbFinish(f, 58.0, 201, 42478);
        FbFinish(f, 58.0, 400, 42477);

        // BossDeadStars HP <= 1 -> Phase 2 (DefaultArena), Deathwall destroyed -> Complete
        f.Change(400, a => a with { Hp = 1 });
        f.Frame(59.0, compare: true);
        Check(f.Native.ForkedBloodPhase == 2 && f.Source!.StateMachine.ActivePhaseIndex == 2, "FTB2 transitioned to Phase 2 (Wait)");
        f.Actors.RemoveAll(a => a.Id == 300);
        f.Frame(60.0, compare: true);
        Check(!f.Native.Active && f.Native.Completed, "FTB2 completed when Deathwall destroyed in Wait phase");
    }

    private static void Ftb3MarbleDragonFullTest()
    {
        using var f = FbFixture(ForkedBloodCatalog.Ftb3MarbleDragon);
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, new(-337f, 0f, 157f)));
        f.Actors.Add(Cll1Fixture.Actor(202, 0x233Cu, new(-337f, 0f, 157f)));
        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "FTB3 active");

        // ImitationStar (+1.6s Lumina extra cast) + Deathwall ArenaChange
        FbStart(f, 1.0, 1, 30705, 5.0);
        f.EffectAt(7.9, 40652, 201, 100, default);
        FbFinish(f, 7.9, 1);
        f.Actors.Add(Cll1Fixture.Actor(300, 0x1EBD51u, new(-337f, 0f, 157f)));
        f.Frame(8.0, compare: true);

        // DraconiformMotion + Bait
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x10000u, "FTB3 state 0x10000");
        f.Change(100, a => a with { Position = new(-337f, 0f, 170f) });
        f.Frame(8.5, compare: true);
        FbStart(f, 9.0, 1, 30657, 4.0);
        FbStart(f, 9.2, 201, 30694, 4.8, new(-337f, 0f, 157f), 0f);
        FbStart(f, 9.2, 202, 30693, 4.8, new(-337f, 0f, 157f), MathF.PI);
        FbFinish(f, 14.0, 201, 30694); FbFinish(f, 14.0, 202, 30693);
        FbFinish(f, 14.0, 1, 30657);

        // ImitationRain1 -> ImitationIcicle (pos.Z == 161) -> ImitationBlizzard
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x20000u, "FTB3 state 0x20000");
        f.EffectAt(19.0, 30615, 201, 100, default);
        f.Actors.Add(Cll1Fixture.Actor(401, 0x3976u, new(-325f, 0f, 157f))); // Icewind
        f.Actors.Add(Cll1Fixture.Actor(402, 0x1EBD53u, new(-321f, 0f, 141f))); // WaterPuddleCross (isPattern1=true)
        f.Actors.Add(Cll1Fixture.Actor(403, 0x1EBD54u, new(-325f, 0f, 145f))); // WaterPuddleTower
        FbStart(f, 20.0, 201, 30180, 7.0, new(-319f, 0f, 161f));
        FbStart(f, 20.0, 202, 30180, 7.0, new(-319f, 0f, 141f));
        FbFinish(f, 27.0, 201, 30180); FbFinish(f, 27.0, 202, 30180);
        FbStart(f, 27.1, 201, 30694, 4.8, new(-337f, 0f, 157f), 0f);
        FbStart(f, 27.1, 202, 30693, 4.8, new(-337f, 0f, 157f), MathF.PI);
        f.Change(401, a => a with { Position = new(-325f, 0f, 156f), Rotation = 0f }); // Moves -> triggers ImitationBlizzard
        f.Frame(27.5, compare: true);
        FbFinish(f, 31.9, 201, 30694); FbFinish(f, 31.9, 202, 30693);
        for (var i = 0; i < 8; ++i)
        {
            FbStart(f, 32.0 + i * 0.1, 201, 30210, 0.05, new(-353f, 0f, 173f));
            FbFinish(f, 32.05 + i * 0.1, 201, 30210);
        }

        // DreadDeluge -> ImitationRain2 (FrigidTwister moving) -> DreadDeluge (unloads Icewind)
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x30000u, "FTB3 state 0x30000");
        FbStart(f, 33.0, 1, 30704, 0.5, target: 100);
        FbFinish(f, 33.5, 1, 30704, target: 100, targets: [100]);
        f.EffectAt(34.0, 30615, 201, 100, default);
        f.Change(401, a => a with { Position = new(-325f, 0f, 155f), Rotation = 0f });
        f.Frame(34.5, compare: true);
        FbStart(f, 35.0, 201, 30694, 0.4, new(-337f, 0f, 157f), 0f);
        FbStart(f, 35.0, 202, 30693, 0.4, new(-337f, 0f, 157f), MathF.PI);
        FbFinish(f, 35.4, 201, 30694); FbFinish(f, 35.4, 202, 30693);
        for (var i = 0; i < 7; ++i)
        {
            FbStart(f, 35.6 + i * 0.1, 201, 30210, 0.05, new(-353f, 0f, 173f));
            FbFinish(f, 35.65 + i * 0.1, 201, 30210);
        }
        FbStart(f, 36.5, 1, 30704, 0.5, target: 100);
        FbFinish(f, 37.0, 1, 30704, target: 100, targets: [100]);

        // IceGolems + VulnerabilityDown (2198u -> Dispel hint & diagnostic only, zero auto-Dispel)
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x60000u, "FTB3 state 0x60000");
        f.Actors.Add(Cll1Fixture.Actor(410, 0x398Au, new(-330f, 0f, 157f)) with
        {
            Targetable = true,
            InCombat = true,
            Hp = 100000,
            MaxHp = 100000,
            Statuses = [new(2198u, 0, 1, f.Native.Now.AddSeconds(30))],
        });
        f.Frame(37.5, compare: true);
        Check(f.Native.ForkedBloodDispelTargets().Any(d => d.Actor.Id == 410), "FTB3 VulnerabilityDown dispel diagnostic present");

        // ImitationRain3a (WitheringEternity -> FrigidDive + ImitationBlizzardTowers) -> ImitationRain3b -> LifelessLegacy
        FbStart(f, 38.0, 1, 30419, 1.0);
        f.EffectAt(39.0, 30615, 201, 100, default);
        FbFinish(f, 39.0, 1);
        FbStart(f, 39.5, 1, 37819, 1.0, new(-325f, 0f, 157f), 0f);
        f.Frame(40.0, compare: true);
        FbFinish(f, 40.5, 1, 37819);
        for (var i = 0; i < 6; ++i)
        {
            FbStart(f, 40.6 + i * 0.05, 201, 30229, 0.03, new(-325f, 0f, 145f));
            FbFinish(f, 40.63 + i * 0.05, 201, 30229);
        }
        f.EffectAt(41.2, 30615, 201, 100, default);
        FbStart(f, 41.5, 1, 37819, 0.5, new(-325f, 0f, 157f), 0f);
        FbFinish(f, 42.0, 1, 37819);
        for (var i = 0; i < 6; ++i)
        {
            FbStart(f, 42.1 + i * 0.05, 201, 30229, 0.03, new(-325f, 0f, 145f));
            FbFinish(f, 42.13 + i * 0.05, 201, 30229);
        }

        // LifelessLegacy (IceSprite targetable -> 30616 cast -> 37818 raidwide)
        Check(f.Native.ForkedBloodTimeline!.StateId == 0x90000u, "FTB3 state 0x90000");
        f.Actors.Add(Cll1Fixture.Actor(411, 0x39C2u, new(-345f, 0f, 157f)) with { Targetable = true, InCombat = true, Hp = 50000, MaxHp = 50000 });
        f.Frame(42.6, compare: true);
        FbStart(f, 43.0, 1, 30616, 2.0);
        f.Frame(43.5, compare: true);
        f.EffectAt(45.0, 37818, 201, 100, default);
        FbFinish(f, 45.0, 1);
    }
}
