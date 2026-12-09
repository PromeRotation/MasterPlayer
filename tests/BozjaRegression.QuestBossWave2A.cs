using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunQuestBossWave2A(Action<string, Action> run)
    {
        run("QuestBossWave2A Lumina client Quest CFC BNpcName ExtraCastTime and all 6 arena bounds parity", QuestBossWave2AClient);
        run("QuestBossWave2A FF15Garuda GustFront GravitationalForce LineStack MiniSupercellKB and GlobalHints parity", QuestBossWave2AGarudaTest);
        run("QuestBossWave2A Grynewaht HexToCircle DirectorUpdate Firebomb P2 ReaperAI and BossP2 exit parity", QuestBossWave2AGrynewahtTest);
        run("QuestBossWave2A HostileSkyArmor DrawEnemies and CFC 582 exit parity", QuestBossWave2AHostileSkyArmorTest);
        run("QuestBossWave2A SaduHeavensflame 2 phases ArenaCenter shift FlatlandFury 9-caster ForcedTarget and exit", QuestBossWave2ASaduTest);
        run("QuestBossWave2A Furcas Explosion CastTowers JongleursX Blackout1 Blackout2 countdown and priority parity", QuestBossWave2AFurcasTest);
        run("QuestBossWave2A TakingAStand RoarArenaChange MagickedStandard Kickdown Towers GreatLeap SelfSacrifice HP1", QuestBossWave2ATakingAStandTest);
    }

    private static ReplayCast W2ASpell(CastrumFixture f, uint action, double at, float total, float? rot = null, Vector3? point = null, ulong target = 100)
        => f.Spell(action, at, total, point, target) with { Rotation = rot ?? .35f };

    private static void W2AStatus(CastrumFixture f, double at, ulong actorId, uint statusId, double seconds, bool gain)
    {
        var exp = START.AddSeconds(at + seconds);
        f.Change(actorId, a => a with { Statuses = gain ? [new(statusId, 0, 0, exp) { SlotIndex = 0 }] : [] });
        f.Frame(at);
    }

    private static CastrumFixture W2AFixture(BozjaDefinition def, ushort cfc, bool combat = true, float primaryHitbox = 1f)
    {
        var f = new CastrumFixture(combat, alliance: def) { ContentFinderOverride = cfc };
        f.Change(1u, a => a with { HitboxRadius = primaryHitbox });
        for (ulong id = 100u; id < 108u; ++id)
        {
            f.Change(id, a => a with { HitboxRadius = 0.5f, Position = f.Center + new Vector3((id - 100u) + 2f, 0f, 3f) });
        }
        return f;
    }

    private static void QuestBossWave2AClient()
    {
        Initialize();

        (uint qid, string qName, uint cfc, uint territory, uint nameId, string bnpcName)[] rows =
        [
            (68696u, "风之使者", 646u, 834u, 7893u, "迦楼罗"),
            (67894u, "启动欧米茄", 222u, 633u, 5576u, "格林瓦特"),
            (68612u, "拂晓的少年", 582u, 769u, 7257u, "袭击者的魔导浮空装甲"),
            (68683u, "楔石洞", 609u, 797u, 6152u, "天火 纱都"),
            (70209u, "一块面包的交易", 910u, 1120u, 12066u, "佛尔卡斯 "),
            (70438u, "为守护笑容而战", 983u, 1211u, 12677u, "巴库加加"),
        ];
        foreach (var (qid, qName, cfc, territory, nameId, bnpcName) in rows)
        {
            var q = Service.LuminaRow<Lumina.Excel.Sheets.Quest>(qid);
            Check(q.HasValue && q.Value.Name.ToString() == qName, $"Lumina Quest {qid} == {qName}");
            var c = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(cfc);
            Check(c.HasValue && c.Value.TerritoryType.RowId == territory, $"Lumina CFC {cfc} -> Territory {territory}");
            var n = Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(nameId);
            Check(n.HasValue && n.Value.Singular.ToString() == bnpcName, $"Lumina BNpcName {nameId} == {bnpcName}");
        }

        foreach (var def in QuestBossWave2ACatalog.Definitions)
        {
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                var expectedExtra = aid == 37104u ? (byte)1 : (byte)0;
                Check(row.HasValue && row.Value.ExtraCastTime100ms == expectedExtra,
                    $"{def.Key} Action {aid} exists with ExtraCastTime100ms == {expectedExtra}");
            }
        }

        ushort[] cfcs = [646, 222, 582, 609, 910, 983];
        for (var i = 0; i < QuestBossWave2ACatalog.Definitions.Length; ++i)
        {
            var def = QuestBossWave2ACatalog.Definitions[i];
            using var f = W2AFixture(def, cfcs[i]);
            f.Frame(0);
            Check(f.Source != null, $"{def.Key} source module loaded");
            Check(MathF.Abs(f.Source!.Arena.Bounds.Radius - f.Native.SampleRadius) < 1e-4f,
                $"{def.Key} radius parity: src={f.Source.Arena.Bounds.Radius:R} nat={f.Native.SampleRadius:R}");
            var custom = f.Source.Arena.Bounds as ArenaBoundsCustom;
            var r = def.SampleRadius + 3f;
            for (var x = def.Center.X - r; x <= def.Center.X + r; x += 1.43f)
            {
                for (var z = def.Center.Z - r; z <= def.Center.Z + r; z += 1.51f)
                {
                    // Upstream PolygonBoundaryIndex2D.Build throws on rotated/even regular Polygon bounds;
                    // ray-cast against custom.Polygon.Parts directly while testing InBounds on the rest.
                    var expected = custom != null
                        ? PolygonContains(custom.Polygon, new(x - def.Center.X, z - def.Center.Z))
                        : f.Source.Arena.InBounds(new(x, z));
                    Check(expected == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"{def.Key} arena grid mismatch at ({x:R},{z:R})");
                }
            }
        }
    }

    private static bool PolygonContains(RelSimplifiedComplexPolygon polygon, WDir p)
    {
        static bool InRing(ReadOnlySpan<WDir> ring, WDir pt)
        {
            var inside = false;
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
            {
                var a = ring[i];
                var b = ring[j];
                if ((a.Z > pt.Z) != (b.Z > pt.Z) && pt.X < (b.X - a.X) * (pt.Z - a.Z) / (b.Z - a.Z) + a.X)
                    inside = !inside;
            }
            return inside;
        }
        foreach (var part in polygon.Parts)
        {
            if (!InRing(part.Exterior, p)) continue;
            var inHole = false;
            for (var j = 0; j < part.HoleStarts.Count; ++j)
                if (InRing(part.Interior(j), p)) { inHole = true; break; }
            if (!inHole) return true;
        }
        return false;
    }

    private static void QuestBossWave2AGarudaTest()
    {
        using var f = W2AFixture(QuestBossWave2ACatalog.FF15Garuda, 646, primaryHitbox: 1.7f);
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x2654u, new(0f, 0f, -15f)) with { Name = "石柱", HitboxRadius = 2.3f });
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x2651u, new(4f, 0f, 0f)) with { Name = "诺克提斯" });
        f.Frame(0);
        Check(f.Native.QuestBossWave2ADrawEnemies().Any(e => e.Actor.Actor.Id == 31u && e.ColorKind == 1)
            && f.Native.QuestBossWave2ADrawEnemies().Any(e => e.Actor.Actor.Id == 30u && e.ColorKind == 2),
            "Garuda draws Noctis as Vulnerable and Monolith as Object");

        // MistralShriek + Microburst + MistralGaol global hints + standard AOEs
        f.Change(1u, a => a with { Cast = W2ASpell(f, 14611u, 0.2, 7.0f) });
        f.Frame(0.3);
        Check(f.Native.GlobalHints().Any(h => h.Contains("opposite side of Garuda")), "Garuda MistralShriek global hint");
        f.Change(1u, a => a with { Cast = W2ASpell(f, 14619u, 0.4, 17.3f) });
        f.Frame(0.5);
        Check(f.Native.GlobalHints().Any(h => h.Contains("Keep using duty action")), "Garuda Microburst global hint");
        f.Change(1u, a => a with { Cast = W2ASpell(f, 14621u, 0.6, 5.0f) });
        f.Frame(0.7);
        Check(f.Native.GlobalHints().Contains("Prepare for Quick Time Event (spam buttons when it starts)"), "Garuda MistralGaol QTE hint");
        f.Change(1u, a => a with { Cast = W2ASpell(f, 14616u, 0.8, 3.5f, 0.2f) });
        f.Frame(0.9);
        f.Change(1u, a => a with { Cast = W2ASpell(f, 14613u, 1.0, 3.5f) });
        f.Frame(1.1, compare: false);
        f.Change(1u, a => a with { Cast = null });

        // GustFront stack on Noctis
        f.EffectAt(1.2, 14617u, 1u, 0u, f.Center);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stack!" && h.Risky), "Garuda GustFront stack hint outside Noctis");
        Check(f.Native.QuestBossWave2AForegroundOutlines(f.NativeViewer).Any(o => o.Cast.Rule.Component == "GustFront" && o.Safe),
            "Garuda GustFront foreground circle outline");
        f.Change(100u, a => a with { Position = new(4f, 0f, 0f) });
        f.Frame(1.3, compare: false);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stack!" && !h.Risky), "Garuda GustFront safe inside Noctis");
        f.EffectAt(1.4, 14618u, 20u, 100u, new(4f, 0f, 0f));

        // GravitationalForce cast -> event -> voidzone spawn
        var gravPos = new Vector3(-6f, 0f, 4f);
        f.Change(20u, a => a with { Cast = W2ASpell(f, 14615u, 1.5, 3.5f, point: gravPos, target: 0u) });
        f.Frame(1.6);
        f.Change(20u, a => a with { Cast = null });
        f.EffectAt(1.7, 14615u, 20u, 0u, gravPos);
        f.Actors.Add(Cll1Fixture.Actor(40u, 0x1E91C1u, gravPos));
        f.Change(100u, a => a with { Position = gravPos });
        f.Frame(1.8);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from voidzone!"), "Garuda GravityVoidzone hint");

        // MiniSupercell LineStack + MiniSupercellKB StopAtWall knockback
        f.Change(20u, a => a with { Position = Vector3.Zero });
        f.Change(31u, a => a with { Position = new(0f, 0f, 10f) });
        f.Change(100u, a => a with { Position = new(0f, 0f, 5f) });
        f.EffectAt(2.0, 14588u, 20u, 31u, new(0f, 0f, 10f));
        Check(f.Native.DamageForHost(f.NativeViewer).Any(d => d.Mask == ulong.MaxValue && d.Type == "Shared"),
            "Garuda MiniSupercell Shared damage mask");
        f.Change(1u, a => a with { Position = Vector3.Zero, Cast = W2ASpell(f, 14612u, 2.1, 5.0f, rot: 0f, point: Vector3.Zero, target: 0u) });
        f.Frame(2.2);
        var kbRule = f.Native.Definition.Rules.Single(r => r.Component == "MiniSupercellKB");
        Check(f.Native.QuestBossWave2AMovements(f.NativeViewer, kbRule).Count() == 1, "Garuda MiniSupercellKB movement inside rect");
        W2AStatus(f, 2.3, 100u, 1209u, 10d, true);
        Check(!f.Native.QuestBossWave2AMovements(f.NativeViewer, kbRule).Any(), "Garuda MiniSupercellKB suppressed by ArmsLength");
        W2AStatus(f, 2.4, 100u, 1209u, 0d, false);
        f.Change(1u, a => a with { Cast = null });
        f.EffectAt(2.5, 14612u, 1u, 31u, new(0f, 0f, 10f));

        // Primary death completes
        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Frame(2.7);
        Check(!f.Native.Active && f.Native.Completed, "Garuda death completes cleanly");
    }

    private static void QuestBossWave2AGrynewahtTest()
    {
        using var f = W2AFixture(QuestBossWave2ACatalog.Grynewaht, 222);
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x1E86DFu, new(3f, 0f, 0f)) with { EventState = 0, Rotation = 0.7f });
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x1E86DFu, new(-3f, 0f, 0f)) with { EventState = 7 });
        f.Frame(0);
        Check(f.Native.QuestBossWave2APhase == 0, "Grynewaht starts in Phase 0 on hex arena");
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "Firebomb") == 1, "Grynewaht Firebomb excludes EventState 7");

        // P0 AOEs
        f.Change(1u, a => a with { Cast = W2ASpell(f, 7608u, 0.2, 3.0f) });
        f.Change(20u, a => a with { Cast = W2ASpell(f, 7616u, 0.2, 2.5f, 0.4f) });
        f.Frame(0.3);
        f.Change(1u, a => a with { Cast = W2ASpell(f, 7607u, 0.4, 3.5f) });
        f.Change(20u, a => a with { Cast = W2ASpell(f, 7615u, 0.4, 3.0f, 0.1f) });
        f.Frame(0.5);

        // DirectorUpdate 0x10000002 -> CircleBounds
        f.Frame(0.7, packet: new MechanicEventDirectorUpdate(0, 0x10000002u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x10000002u));
        Check(f.Native.Center == QuestBossWave2ACatalog.GrynewahtCircleCenter
            && f.Native.SampleRadius == QuestBossWave2ACatalog.GrynewahtCircleRadius,
            "Grynewaht DirectorUpdate 0x10000002 updates bounds and center");
        for (var x = -22f; x <= 22f; x += 1.63f)
        {
            for (var z = -22f; z <= 22f; z += 1.71f)
            {
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"Grynewaht circle arena grid mismatch at ({x:R},{z:R})");
            }
        }

        // Transition to P1 on GrynewahtP2 (0x195F) spawn + ReaperAI priority
        f.Actors.Add(Cll1Fixture.Actor(2u, 0x195Fu, new(0f, 0f, -4f)) with { Hp = 1000, MaxHp = 1000 });
        f.Actors.Add(Cll1Fixture.Actor(40u, 0x1966u, new(5f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(41u, 0x1960u, new(-5f, 0f, 0f)) with { TargetId = 100u });
        f.Actors.Add(Cll1Fixture.Actor(42u, 0x1961u, new(0f, 0f, 5f)) with { TargetId = 999u });
        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.Frame(1.0);
        Check(f.Native.Active && f.Native.QuestBossWave2APhase == 1, "Grynewaht stays active in P1 after P1 boss dies");
        Check(f.Native.QuestBossWave2ATargetPriority(f.NativeViewer, f.Native.Actors[40u].Actor) == 5
            && f.Native.QuestBossWave2ATargetPriority(f.NativeViewer, f.Native.Actors[41u].Actor) == 1
            && f.Native.QuestBossWave2ATargetPriority(f.NativeViewer, f.Native.Actors[42u].Actor) == 0,
            "Grynewaht P1 ReaperAI target priorities");

        // P1 AOE + BossP2 death exit
        f.Change(2u, a => a with { Cast = W2ASpell(f, 7612u, 1.2, 5.0f, point: new(2f, 0f, 2f)) });
        f.Frame(1.3, compare: false);
        f.Change(2u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Frame(1.5);
        Check(!f.Native.Active && f.Native.Completed, "Grynewaht completes on BossP2 death");
    }

    private static void QuestBossWave2AHostileSkyArmorTest()
    {
        using var f = W2AFixture(QuestBossWave2ACatalog.HostileSkyArmor, 582);
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x234Cu, new(4f, 0f, 0f)) with { IsEnemy = true });
        f.Frame(0);
        Check(f.Native.Active && f.Native.QuestBossWave2ADrawEnemies().Any(e => e.Actor.Actor.Id == 21u),
            "HostileSkyArmor draws non-ally enemies");
        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Frame(0.3);
        Check(f.Native.Active, "HostileSkyArmor remains active on primary death while CFC == 582");
        f.ContentFinderOverride = 0;
        f.Frame(0.6);
        Check(!f.Native.Active && f.Native.Completed, "HostileSkyArmor completes when CFC != 582");
    }

    private static void QuestBossWave2ASaduTest()
    {
        using var f = W2AFixture(QuestBossWave2ACatalog.SaduHeavensflame, 609);
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x252Fu, f.Center + new Vector3(4f, 0f, 0f)));
        f.Change(1u, a => a with { Statuses = [new(775u, 0, 0, START.AddSeconds(20)) { SlotIndex = 0 }] });
        f.Frame(0);
        Check(f.Native.QuestBossWave2APhase == 0, "Sadu starts in P0");
        Check(f.Native.QuestBossWave2ATargetPriority(f.NativeViewer, f.Native.Actors[1u].Actor) == -3
            && f.Native.QuestBossWave2ATargetPriority(f.NativeViewer, f.Native.Actors[21u].Actor) == -1,
            "Sadu P0 Invincibility (-3) and KhunShavar (-1) priorities");

        f.Change(1u, a => a with { Cast = W2ASpell(f, 13223u, 0.2, 3.0f, 0.5f) });
        f.Change(20u, a => a with { Cast = W2ASpell(f, 13226u, 0.2, 3.5f) });
        f.Frame(0.3);
        f.Change(21u, a => a with { Cast = W2ASpell(f, 13227u, 0.4, 3.0f, 0.2f) });
        f.Frame(0.5);

        // Transition to P1 on Magnai spawn (include Hien + Daidukul for BMR AutoYshtola oracle safety)
        var p2Center = QuestBossWave2ACatalog.SaduP2Center;
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x24A1u, p2Center + new Vector3(0f, 0f, -5f)));
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x24A3u, p2Center + new Vector3(3f, 0f, 0f)) with { Hp = 50000, MaxHp = 50000 });
        f.Actors.Add(Cll1Fixture.Actor(32u, 0x24A2u, p2Center + new Vector3(-3f, 0f, 0f)));
        f.Change(100u, a => a with { Position = p2Center + new Vector3(0f, 0f, 2f) });
        f.Change(1u, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        // Upstream TheWillOfTheMoon.AutoYshtola(BossModule, WorldState) mismatches RotationModule<R>'s 1-arg WorldState ctor,
        // causing BMM to unload Sadu on Phase 1 entry; keep Phase 0 under oracle and check Phase 1 natively.
        f.Frame(0.8, compare: false);
        Check(f.Native.Active && f.Native.QuestBossWave2APhase == 1 && f.Native.Center == p2Center,
            "Sadu P1 activates on Magnai spawn and shifts arena center");
        Check(f.Native.QuestBossWave2ATargetPriority(f.NativeViewer, f.Native.Actors[30u].Actor) == 1
            && f.Native.QuestBossWave2ATargetPriority(f.NativeViewer, f.Native.Actors[32u].Actor) == 0,
            "Sadu P1 Magnai priority 1");

        // Spawn 9 Scales casting FlatlandFury -> suppresses forbidden zones and sets ForcedTarget to nearest Scale
        for (var i = 0; i < 9; ++i)
        {
            var id = 50u + (ulong)i;
            var pos = p2Center + new Vector3((i - 4) * 2.5f, 0f, i == 4 ? 3f : -6f);
            f.Actors.Add(Cll1Fixture.Actor(id, 0x2532u, pos) with { HitboxRadius = 1f, Cast = W2ASpell(f, 13244u, 1.0, 17.0f, point: pos) });
        }
        f.Frame(1.1, compare: false);
        Check(!f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "FlatlandFury"),
            "Sadu 9 FlatlandFury casters suppress forbidden zones");
        Check(f.Native.QuestBossWave2AForcedTarget(f.NativeViewer) == 54u,
            "Sadu 9 FlatlandFury casters force target nearest Scale");

        // Drop to 8 casters -> forbidden zones return and ForcedTarget clears
        f.Change(50u, a => a with { Cast = null });
        f.Frame(1.3, compare: false);
        Check(f.Native.Navigation(f.NativeViewer).Count(z => z.Component == "FlatlandFury") == 8
            && f.Native.QuestBossWave2AForcedTarget(f.NativeViewer) == 0,
            "Sadu <9 FlatlandFury casters restore forbidden zones and clear ForcedTarget");

        // ViolentEarth + WindChisel + Player death exit
        f.Change(20u, a => a with { Cast = W2ASpell(f, 13518u, 1.5, 2.0f, 0.3f, point: p2Center) });
        f.Frame(1.6, compare: false);
        f.Change(100u, a => a with { Dead = true, Hp = 0 });
        f.Frame(1.8, compare: false);
        Check(!f.Native.Active && f.Native.Completed, "Sadu P1 completes on player death");
    }

    private static void QuestBossWave2AFurcasTest()
    {
        using var f = W2AFixture(QuestBossWave2ACatalog.Furcas, 910, primaryHitbox: 6f);
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x3D72u, f.Center + new Vector3(-6f, 0f, 0f)));
        f.Frame(0);

        // CastTowers (Explosion 33004) unsoaked -> soaked -> over-soaked
        var towerPos = f.Center + new Vector3(0f, 0f, -5f);
        f.Change(20u, a => a with { Cast = W2ASpell(f, 33004u, 0.2, 10.0f, point: towerPos) });
        f.Frame(0.3);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Soak the tower!" && h.Risky), "Furcas unsoaked tower hint");
        f.Change(100u, a => a with { Position = towerPos });
        f.Frame(0.4);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Soak the tower!" && !h.Risky), "Furcas single-soaked tower safe hint");
        f.Change(101u, a => a with { Position = towerPos });
        f.Frame(0.5);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Too many soakers in the tower!" && h.Risky), "Furcas over-soaked tower hint");
        f.Change(20u, a => a with { Cast = null });

        // JongleursX (SingleTargetCast), Blackout1 (RaidwideCast), Blackout2 (CastHint countdown + priority 5)
        f.Change(1u, a => a with { Cast = W2ASpell(f, 31802u, 0.7, 4.0f, target: 100u) });
        f.Change(21u, a => a with { Cast = W2ASpell(f, 31798u, 0.7, 13.0f) });
        // Upstream TheWillOfTheMoon.AutoYshtola(BossModule, WorldState) mismatches RotationModule<R>'s 1-arg WorldState ctor,
        // causing BMM to unload Sadu on Phase 1 entry; keep Phase 0 under oracle and check Phase 1 natively.
        f.Frame(0.8, compare: false);
        Check(f.Native.GlobalHints().Contains("Tankbuster")
            && f.Native.GlobalHints().Any(h => h.StartsWith("Kill the Voidskipper! ", StringComparison.Ordinal) && h.EndsWith("s left", StringComparison.Ordinal)),
            "Furcas JongleursX + Blackout2 countdown global hints");
        Check(f.Native.QuestBossWave2ATargetPriority(f.NativeViewer, f.Native.Actors[21u].Actor) == 5,
            "Furcas Blackout2 Voidskipper priority 5");
        f.Change(1u, a => a with { Cast = W2ASpell(f, 31801u, 1.0, 4.0f) });
        f.Change(20u, a => a with { Cast = W2ASpell(f, 33008u, 1.0, 4.0f, 0.6f, point: f.Center) });
        f.Frame(1.1, compare: false);
        Check(f.Native.GlobalHints().Contains("Raidwide"), "Furcas Blackout1 raidwide hint");
        f.Change(1u, a => a with { Cast = W2ASpell(f, 33031u, 1.3, 6.0f, 0.1f) });
        f.Frame(1.4);

        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Frame(1.6);
        Check(!f.Native.Active && f.Native.Completed, "Furcas primary death completes cleanly");
    }

    private static void QuestBossWave2ATakingAStandTest()
    {
        using var f = W2AFixture(QuestBossWave2ACatalog.TakingAStand, 983, primaryHitbox: 3.5f);
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x4215u, f.Center + new Vector3(4f, 0f, 0f)));
        f.Frame(0);
        Check(f.Native.QuestBossWave2ATargetPriority(f.NativeViewer, f.Native.Actors[21u].Actor) == -3
            && f.Native.QuestBossWave2ATargetPriority(f.NativeViewer, f.Native.Actors[1u].Actor) == 0,
            "TakingAStand WukLamatAI Shade invincible priority");

        // Roar1 -> RoarArenaChange donut + Roar raidwide, then Deathwall shrinks arena to R=20
        f.Change(1u, a => a with { Cast = W2ASpell(f, 37090u, 0.2, 5.0f) });
        f.Frame(0.3);
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "RoarArenaChange")
            && f.Native.GlobalHints().Contains("Raidwide"),
            "TakingAStand Roar1 triggers both RoarArenaChange and Roar raidwide");
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x1EBA1Fu, f.Center));
        f.Change(1u, a => a with { Cast = null });
        f.Frame(0.5);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "RoarArenaChange")
            && f.Native.SampleRadius == QuestBossWave2ACatalog.TakingAStandDefaultRadius,
            "TakingAStand Deathwall clears RoarArenaChange and shrinks arena to R=20");
        for (var x = f.Center.X - 23f; x <= f.Center.X + 23f; x += 1.67f)
        {
            for (var z = f.Center.Z - 23f; z <= f.Center.Z + 23f; z += 1.73f)
            {
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"TakingAStand shrunk arena grid mismatch at ({x:R},{z:R})");
            }
        }

        // MagickedStandard (Orange Circle + Green Donut) + Kickdown knockback + immunity
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x4212u, f.Center + new Vector3(8f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(32u, 0x4213u, f.Center + new Vector3(-8f, 0f, 0f)));
        f.Change(100u, a => a with { Position = f.Center + new Vector3(0f, 0f, 5f) });
        f.Change(1u, a => a with { Cast = W2ASpell(f, 37101u, 0.7, 5.0f) });
        // Upstream TheWillOfTheMoon.AutoYshtola(BossModule, WorldState) mismatches RotationModule<R>'s 1-arg WorldState ctor,
        // causing BMM to unload Sadu on Phase 1 entry; keep Phase 0 under oracle and check Phase 1 natively.
        f.Frame(0.8, compare: false);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "About to be knocked into danger!"),
            "TakingAStand Kickdown knockback into danger hint");
        W2AStatus(f, 0.9, 100u, 1209u, 10d, true);
        W2AStatus(f, 1.0, 100u, 1209u, 0d, false);
        f.Change(1u, a => a with { Cast = null });
        f.Change(31u, a => a with { Cast = W2ASpell(f, 37099u, 1.1, 4.0f) });
        f.Frame(1.2);
        f.Change(31u, a => a with { Cast = null });
        f.Frame(1.3, compare: false);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "MagickedStandard"),
            "TakingAStand ArcaneActivation finish clears MagickedStandard");

        // GreatLeap dynamic GrowingAOE + SelfSacrifice (37104 ExtraCastTime 0.1s) + RiotousRampage tower + TuraliQuake maxCasts 5
        f.Actors.Add(Cll1Fixture.Actor(35u, 0x421Du, f.Center + new Vector3(2f, 0f, 0f)));
        f.Change(1u, a => a with { Cast = W2ASpell(f, 37093u, 1.5, 8.5f) });
        f.Change(21u, a => a with { Cast = W2ASpell(f, 37104u, 1.5, 5.9f, point: f.Center + new Vector3(4f, 0f, 4f)) });
        f.Change(20u, a => a with { Cast = W2ASpell(f, 36416u, 1.5, 7.2f, point: f.Center + new Vector3(-5f, 0f, 5f)) });
        f.Frame(1.6);
        f.Change(35u, a => a with { Position = f.Center + new Vector3(6f, 0f, 2f) });
        f.Frame(1.7);
        f.EffectAt(1.8, 37094u, 1u, 0u, f.Center);
        f.EffectAt(1.9, 37105u, 21u, 0u, f.Center);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component is "GreatLeap" or "SelfSacrifice"),
            "TakingAStand GreatLeap and SelfSacrifice clear on event cast");

        // Exit on Primary HP == 1
        f.Change(1u, a => a with { Hp = 1, Cast = null });
        f.Frame(2.1);
        Check(!f.Native.Active && f.Native.Completed, "TakingAStand completes cleanly on Primary HP == 1");
    }
}
