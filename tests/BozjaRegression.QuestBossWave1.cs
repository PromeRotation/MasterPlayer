using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunQuestBossWave1(Action<string, Action> run)
    {
        run("QuestBossWave1 Lumina client Quest CFC BNpcName ExtraCastTime and all 8 arena bounds parity", QuestBossWave1Client);
        run("QuestBossWave1 WarriorOfDarkness 11 components Skydrive Puddle TargetPriority and cold reset", QuestBossWave1WarriorTest);
        run("QuestBossWave1 Faunehm Enervation OrnKhai GoalZone and Raidwide parity", QuestBossWave1FaunehmTest);
        run("QuestBossWave1 Ovoo proximity pull 3 phases priorities and CFC 246 exit parity", QuestBossWave1OvooTest);
        run("QuestBossWave1 Lakshmi Deflect Shield BlissfulHammer PallOfLight and Cross parity", QuestBossWave1LakshmiTest);
        run("QuestBossWave1 FordolaRemLupis Siphon TerminusEst Skullbreaker and MagitekRay parity", QuestBossWave1FordolaTest);
        run("QuestBossWave1 AethericShadow WhelmingLoss Exaflare ForebodingAura and Anguish parity", QuestBossWave1AethericShadowTest);
        run("QuestBossWave1 SecondOrderRocksplitter Breakthrough Bulldoze Uplift BombTether HP1 exit", QuestBossWave1RocksplitterTest);
        run("QuestBossWave1 Sophrosyne 2 phases Focus dynamic BaitAwayChargeCast and CFC 673 exit", QuestBossWave1SophrosyneTest);
    }

    private static ReplayCast W1Spell(CastrumFixture f, uint action, double at, float total, float? rot = null, Vector3? point = null, ulong target = 100)
        => f.Spell(action, at, total, point, target) with { Rotation = rot ?? .35f };

    private static void W1Icon(CastrumFixture f, double at, uint icon, ulong sourceId, ulong targetId)
        => f.Frame(at, packet: new MechanicEventIcon(icon, targetId, sourceId), native: () => f.Region.Icon(sourceId, icon, targetId));

    private static void W1Status(CastrumFixture f, double at, ulong actorId, uint statusId, double seconds, bool gain)
    {
        var exp = START.AddSeconds(at + seconds);
        f.Change(actorId, a => a with { Statuses = gain ? [new(statusId, 0, 0, exp) { SlotIndex = 0 }] : [] });
        f.Frame(at);
    }

    private static CastrumFixture W1Fixture(BozjaDefinition def, ushort cfc, bool combat = true, float primaryHitbox = 1f)
    {
        var f = new CastrumFixture(combat, alliance: def) { ContentFinderOverride = cfc };
        f.Change(1u, a => a with { HitboxRadius = primaryHitbox });
        for (ulong id = 100u; id < 108u; ++id)
            f.Change(id, a => a with { HitboxRadius = 0.5f, Position = f.Center + new Vector3((id - 100u) + 2f, 0f, 3f) });
        return f;
    }

    private static void QuestBossWave1Client()
    {
        Initialize();

        (uint qid, string qName, uint cfc, uint territory, uint nameId, string bnpcName)[] rows =
        [
            (67885u, "纠缠不清的宿命", 194u, 592u, 5240u, "暗之战士"),
            (68450u, "红血之龙骑士", 273u, 714u, 6347u, "法乌涅姆"),
            (68051u, "那达慕", 246u, 688u, 0u, ""),
            (68508u, "英雄归来", 282u, 403u, 6385u, "吉祥天女"),
            (68086u, "于里昂热的秘策", 269u, 684u, 6104u, "芙朵拉·雷姆·卢普斯"),
            (68790u, "最精彩的演出", 671u, 868u, 8493u, "染污意"),
            (69551u, "威尔布兰德扬帆起航", 764u, 954u, 0u, ""),
            (68808u, "光荣的被驱逐者", 673u, 870u, 8777u, "节德"),
        ];
        foreach (var (qid, qName, cfc, territory, nameId, bnpcName) in rows)
        {
            var q = Service.LuminaRow<Lumina.Excel.Sheets.Quest>(qid);
            Check(q.HasValue && q.Value.Name.ToString() == qName, $"Lumina Quest {qid} == {qName}");
            var c = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(cfc);
            Check(c.HasValue && c.Value.TerritoryType.RowId == territory, $"Lumina CFC {cfc} -> Territory {territory}");
            if (nameId != 0)
            {
                var n = Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(nameId);
                Check(n.HasValue && n.Value.Singular.ToString() == bnpcName, $"Lumina BNpcName {nameId} == {bnpcName}");
            }
        }
        var ovooObj = Service.LuminaRow<Lumina.Excel.Sheets.EObjName>(0x1EA4E1u);
        Check(ovooObj.HasValue && ovooObj.Value.Singular.ToString() == "无垢的大地", "Lumina EObjName 0x1EA4E1 == 无垢的大地");

        foreach (var def in QuestBossWave1Catalog.Definitions)
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue && row.Value.ExtraCastTime100ms == 0,
                    $"{def.Key} Action {aid} exists with ExtraCastTime100ms == 0");
            }

        ushort[] cfcs = [194, 273, 246, 282, 269, 671, 764, 673];
        for (var i = 0; i < QuestBossWave1Catalog.Definitions.Length; ++i)
        {
            var def = QuestBossWave1Catalog.Definitions[i];
            using var f = W1Fixture(def, cfcs[i]);
            f.Frame(0);
            Check(f.Source != null, $"{def.Key} source module loaded");
            Check(MathF.Abs(f.Source!.Arena.Bounds.Radius - f.Native.SampleRadius) < 1e-4f,
                $"{def.Key} radius parity: src={f.Source.Arena.Bounds.Radius:R} nat={f.Native.SampleRadius:R}");
            var r = def.SampleRadius + 3f;
            for (var x = def.Center.X - r; x <= def.Center.X + r; x += 1.43f)
                for (var z = def.Center.Z - r; z <= def.Center.Z + r; z += 1.51f)
                    Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"{def.Key} arena grid mismatch at ({x:R},{z:R})");
        }
    }

    private static void QuestBossWave1WarriorTest()
    {
        using var f = W1Fixture(QuestBossWave1Catalog.WarriorOfDarkness, 194, combat: false);
        f.Change(20u, a => a with { Position = f.Center });
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x17CEu, new(5f, 0f, 0f))); // Knight
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x1EA19Cu, new(0f, 0f, 6f)) with { EventState = 0 }); // Puddle active
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x1EA19Cu, new(0f, 0f, -6f)) with { EventState = 7 }); // Puddle inactive
        f.Frame(0);
        Check(!f.Native.Active, "Warrior pre-combat inactive");

        f.Change(1u, a => a with { InCombat = true, Statuses = [new(325u, 0, 0, START.AddSeconds(20)) { SlotIndex = 0 }] });
        f.Change(100u, a => a with { Position = new(0f, 0f, 6f) }); // inside puddle
        f.Frame(0.2);
        Check(f.Native.Active && f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "SkydrivePuddle") == 1,
            "Warrior cold puddle excludes EventState=7");
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from voidzone!"), "Warrior puddle hint");
        Check(f.Native.QuestBossWave1ForegroundLines().Count() == 1, "Warrior Knight->Covered line");
        Check(f.Native.QuestBossWave1TargetPriority(f.NativeViewer, f.Native.Actors[21u].Actor) == 2
            && f.Native.QuestBossWave1TargetPriority(f.NativeViewer, f.Native.Actors[1u].Actor) == 0,
            "Warrior Knight priority 2 > Covered 0");

        // BladeOfLight priority switch
        f.Actors.Add(Cll1Fixture.Actor(40u, 0x1EA19Eu, new(-4f, 0f, 0f)) with { Targetable = true });
        f.Change(21u, a => a with { TargetId = 100u });
        f.Frame(0.4);
        Check(f.Native.QuestBossWave1TargetPriority(f.NativeViewer, f.Native.Actors[21u].Actor) == 0
            && f.Native.QuestBossWave1TargetPriority(f.NativeViewer, f.Native.Actors[1u].Actor) == -2,
            "Warrior BladeOfLight forbids non-attackers");
        Check(f.Native.QuestBossWave1DrawEnemies().Any(e => e.Actor.Actor.Id == 40u && e.ColorKind == 1),
            "Warrior draws BladeOfLight as vulnerable");

        // Standard AOEs + Skydrive icon bait
        f.Change(1u, a => a with { Cast = W1Spell(f, 6683u, 0.5, 2.5f) });
        f.Change(20u, a => a with { Cast = W1Spell(f, 6685u, 0.5, 4.0f, point: new(8f, 0f, 0f)) });
        W1Icon(f, 0.6, 23u, 1u, 101u); // Bait on 101
        f.Change(100u, a => a with { Position = f.Native.Actors[101u].Actor.Position }); // clipped by bait
        f.Frame(0.7);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from baited aoe!"), "Warrior clipped by Skydrive");
        f.EffectAt(0.8, 6686u, 1u, 101u, f.Native.Actors[101u].Actor.Position);
        f.Frame(0.9);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from baited aoe!"), "Warrior Skydrive clears on 6686");

        f.Change(1u, a => a with { Cast = W1Spell(f, 6691u, 1.0, 3.0f) });
        f.Change(20u, a => a with { Cast = W1Spell(f, 6690u, 1.0, 3.0f) }); // UtterDestruction donut
        f.Frame(1.1);
        f.Change(1u, a => a with { Cast = W1Spell(f, 6692u, 1.2, 3.0f, 0f) });
        f.Frame(1.3);
        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Frame(1.5);
        Check(!f.Native.Active && f.Native.Completed, "Warrior death completes cleanly");
    }

    private static void QuestBossWave1FaunehmTest()
    {
        using var f = W1Fixture(QuestBossWave1Catalog.Faunehm, 273, primaryHitbox: 6.84f);
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x1CDFu, f.Center + new Vector3(10f, 0f, 0f))); // OrnKhai
        f.Frame(0);
        f.Change(1u, a => a with { Cast = W1Spell(f, 8929u, 0.2, 2.0f) });
        f.Change(20u, a => a with { Cast = W1Spell(f, 8935u, 0.2, 2.0f, point: f.Center + new Vector3(-5f, 0f, 0f)) });
        f.Frame(0.3);
        f.Change(1u, a => a with { Cast = W1Spell(f, 8931u, 0.4, 2.0f) });
        W1Status(f, 0.5, 100u, 1401u, 10d, true);
        Check(f.Native.GlobalHints().Contains("Raidwide"), "Faunehm DarkStar raidwide global hint");
        var goals = f.Native.Navigation(f.NativeViewer).Where(z => z.Goal && z.Component == "Enervation").ToArray();
        Check(goals.Length == 1 && goals[0].GoalPriority == 100, "Faunehm Enervation R3 OrnKhai goal");
        W1Status(f, 0.7, 100u, 1401u, 0d, false);
        Check(!f.Native.Navigation(f.NativeViewer).Any(z => z.Goal), "Faunehm Enervation goal clears on status lose");
    }

    private static void QuestBossWave1OvooTest()
    {
        using var f = W1Fixture(QuestBossWave1Catalog.Ovoo, 246, combat: false);
        f.Change(1u, a => a with { Targetable = false }); // Ovoo untargetable
        f.Change(100u, a => a with { Position = f.Center + new Vector3(0f, 0f, 20f) }); // >15y outside CheckPull
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x1B3Fu, f.Center + new Vector3(3f, 0f, 0f)) with { TargetId = 100u }); // attacking player
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x1B3Fu, f.Center + new Vector3(-3f, 0f, 0f)) with { TargetId = 999u }); // not attacking
        f.Frame(0);
        Check(!f.Native.Active, "Ovoo outside 15y CheckPull remains inactive");

        f.Change(100u, a => a with { Position = f.Center + new Vector3(0f, 0f, 10f) }); // within 15y -> pull!
        f.Frame(0.2);
        Check(f.Native.Active && f.Native.QuestBossWave1Phase == 0, "Ovoo proximity pulls into Phase 0");
        Check(f.Native.QuestBossWave1TargetPriority(f.NativeViewer, f.Native.Actors[22u].Actor) == -3, "Ovoo P0 forbids non-attacker");
        Check(f.Native.QuestBossWave1DrawEnemies().Any(e => ReferenceEquals(e.Actor, f.Native.Primary) && e.ColorKind == 2),
            "Ovoo DrawOvoo object drawn in P0");

        // Magnai (0x1B38) becomes targetable -> P1
        f.Actors.Add(Cll1Fixture.Actor(23u, 0x1B38u, f.Center + new Vector3(0f, 0f, -5f)) with { Targetable = true });
        f.Frame(0.4);
        Check(f.Native.Active && f.Native.QuestBossWave1Phase == 1, "Ovoo P1 starts on Magnai targetable");
        f.Change(21u, a => a with { Statuses = [new(778u, 0, 0, START.AddSeconds(20)) { SlotIndex = 0 }] });
        f.Change(20u, a => a with { Cast = W1Spell(f, 8389u, 0.5, 3.0f, point: f.Center + new Vector3(4f, 0f, 0f)) });
        f.Frame(0.6);
        Check(f.Native.QuestBossWave1TargetPriority(f.NativeViewer, f.Native.Actors[21u].Actor) == 5,
            "Ovoo P1 prioritizes EarthenAccord 5 when attacking player");
        f.Change(20u, a => a with { Cast = W1Spell(f, 8394u, 0.7, 3.0f, 0.5f) });
        f.Frame(0.8);

        // Grynewaht (0x1B3A) becomes targetable -> P2
        var sadu = Cll1Fixture.Actor(24u, 0x1B40u, f.Center + new Vector3(6f, 0f, 0f));
        f.Actors.Add(sadu);
        f.Actors.Add(Cll1Fixture.Actor(25u, 0x1B3Au, f.Center + new Vector3(-6f, 0f, 0f)) with { Targetable = true });
        f.Change(22u, a => a with { TargetId = 24u }); // targeting StellarChuluu1
        f.Frame(1.0);
        Check(f.Native.Active && f.Native.QuestBossWave1Phase == 2, "Ovoo P2 starts on Grynewaht targetable");
        Check(f.Native.QuestBossWave1TargetPriority(f.NativeViewer, f.Native.Actors[22u].Actor) == 5
            && f.Native.QuestBossWave1TargetPriority(f.NativeViewer, f.Native.Actors[25u].Actor) == 1,
            "Ovoo P2 ProtectSadu priorities");
        f.Change(25u, a => a with { Cast = W1Spell(f, 8492u, 1.1, 3.5f) });
        f.Frame(1.2);
        f.Change(25u, a => a with { Cast = W1Spell(f, 8493u, 1.3, 3.0f) });
        f.Frame(1.4);

        // Exit on CFC != 246
        f.ContentFinderOverride = 0;
        f.Frame(1.6);
        Check(!f.Native.Active && f.Native.Completed, "Ovoo exits on CFC != 246");
    }

    private static void QuestBossWave1LakshmiTest()
    {
        using var f = W1Fixture(QuestBossWave1Catalog.Lakshmi, 282);
        var shield = Cll1Fixture.Actor(30u, 0x1EA080u, f.Center + new Vector3(6f, 0f, 0f));
        var aether = Cll1Fixture.Actor(31u, 0x1FD3u, f.Center + new Vector3(0f, 0f, 8f));
        f.Actors.Add(shield);
        f.Actors.Add(aether);
        f.Native.PrimaryDutyActionId = 10006u;
        f.Frame(0);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Go to safe zone!"), "Lakshmi outside FordolaShield hint");
        f.Change(100u, a => a with { Position = shield.Position });
        f.Change(1u, a => a with { Cast = W1Spell(f, 9872u, 0.2, 11.0f, 0f) }); // BlissfulSpear cross
        f.Change(20u, a => a with { Cast = W1Spell(f, 9877u, 0.2, 5.0f, target: 101u) }); // ThePallOfLight stack
        W1Icon(f, 0.3, 109u, 1u, 102u); // BlissfulHammer bait
        f.Frame(0.4);
        Check(f.Native.Navigation(f.NativeViewer).Any(z => z.Goal && z.Component == "Deflect" && ((CrescentProximityTemplate)z.Shape!).Radius == 2f),
            "Lakshmi Deflect goal radius=2 when duty action 10006");
        f.Native.PrimaryDutyActionId = 0u;
        f.Frame(0.5);
        Check(f.Native.Navigation(f.NativeViewer).Any(z => z.Goal && z.Component == "Deflect" && ((CrescentProximityTemplate)z.Shape!).Radius == 18f),
            "Lakshmi Deflect goal radius=18 for second deflect action");
        Check(f.Native.QuestBossWave1TargetPriority(f.NativeViewer, f.Native.Actors[1u].Actor) == 1
            && f.Native.QuestBossWave1TargetPriority(f.NativeViewer, f.Native.Actors[31u].Actor) == -1,
            "Lakshmi Boss/Aether priorities");
        f.EffectAt(0.6, 9874u, 1u, 102u, f.Native.Actors[102u].Actor.Position);
        f.Change(1u, a => a with { Cast = W1Spell(f, 9875u, 0.7, 5.0f, 0.2f) });
        f.Frame(0.8);
    }

    private static void QuestBossWave1FordolaTest()
    {
        using var f = W1Fixture(QuestBossWave1Catalog.FordolaRemLupis, 269);
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x1BCAu, new(5f, 0f, 0f)) with { Rotation = 0f });
        f.Frame(0);
        W1Status(f, 0.1, 1u, 780u, 10d, true);
        Check(f.Native.QuestBossWave1TargetPriority(f.NativeViewer, f.Native.Actors[1u].Actor) == -3, "Fordola Resonant SID 780 forbidden");
        W1Status(f, 0.2, 1u, 780u, 0d, false);
        f.Change(1u, a => a with { Cast = W1Spell(f, 9106u, 0.3, 5.0f) }); // TheOrder -> TerminusEst +0.8s
        f.Change(20u, a => a with { Cast = W1Spell(f, 9112u, 0.3, 6.0f) }); // Skullbreaker R12
        f.Frame(0.4);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "TerminusEst") == 1, "Fordola TerminusEst rect active");
        f.EffectAt(0.6, 9108u, 21u, 0u, new(5f, 0f, 0f));
        f.Frame(0.7);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "TerminusEst"), "Fordola TerminusEst clears on 9108");
        f.Change(20u, a => a with { Cast = W1Spell(f, 9104u, 0.8, 2.5f) });
        f.Frame(0.9);
    }

    private static void QuestBossWave1AethericShadowTest()
    {
        using var f = W1Fixture(QuestBossWave1Catalog.AethericShadow, 671, primaryHitbox: 2.4f);
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x2AC8u, f.Center + new Vector3(4f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x2ACBu, f.Center + new Vector3(-6f, 0f, 0f)));
        f.Frame(0);
        var start = f.Center + new Vector3(0f, 0f, -10f);
        f.Change(20u, a => a with { Position = start, Rotation = 0f, Cast = W1Spell(f, 17480u, 0.2, 5.0f, 0f, start) });
        f.Frame(0.3);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "WhelmingLoss") == 3, "WhelmingLoss publishes 3 steps");
        f.EffectAt(0.5, 17480u, 20u, 0u, start);
        f.Frame(0.6);
        f.Change(20u, a => a with { Position = start + new Vector3(0f, 0f, 5f), Cast = null });
        f.EffectAt(1.5, 17481u, 20u, 0u, start + new Vector3(0f, 0f, 5f));
        f.Frame(1.6);
        f.Change(1u, a => a with { Cast = W1Spell(f, 17487u, 1.7, 5.5f, target: 101u) }); // Anguish stack
        f.Frame(1.8);
    }

    private static void QuestBossWave1RocksplitterTest()
    {
        using var f = W1Fixture(QuestBossWave1Catalog.SecondOrderRocksplitter, 764, combat: false);
        f.Actors.Add(Cll1Fixture.Actor(2u, 0x3107u, f.Center) with { Hp = 1000, MaxHp = 1000 });
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x30FEu, new(0f, 0f, 5f))); // Alphinaud
        var grenade = Cll1Fixture.Actor(31u, 0x3106u, new(-8f, 0f, 0f)); // Grenade2
        f.Actors.Add(grenade);
        f.Frame(0);
        Check(!f.Native.Active, "Rocksplitter inactive before viewer combat");

        f.Change(100u, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active, "Rocksplitter pulls on viewer InCombat");
        Check(f.Native.QuestBossWave1TargetPriority(f.NativeViewer, f.Native.Actors[31u].Actor) == -1, "Rocksplitter Grenade2 pointless -1");

        // Breakthrough + Bulldoze x2 + Uplift concentric + BombTether
        f.Change(20u, a => a with { Position = new(-6f, 0f, 0f), Cast = W1Spell(f, 22948u, 0.3, 11.0f, point: new(6f, 0f, 0f)) });
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x233Cu, new(0f, 0f, -8f)) with { Cast = W1Spell(f, 22957u, 0.3, 8.0f, point: new(0f, 0f, 8f)) });
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x233Cu, new(-8f, 0f, 4f)) with { Cast = W1Spell(f, 22957u, 0.3, 9.0f, point: new(8f, 0f, 4f)) });
        f.Actors.Add(Cll1Fixture.Actor(23u, 0x233Cu, f.Center) with { Cast = W1Spell(f, 22961u, 0.3, 6.0f, point: f.Center) });
        f.Frame(0.4, packet: new MechanicEventTether(31u, 97u, 30u), native: () => f.Region.Tether(31u, 97u, 30u));
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Share damage inside wildcharge!"), "Rocksplitter Breakthrough hint");
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Grab the tether!"), "Rocksplitter BombTether untethered hint");
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "Bulldoze" && a.Danger) == 1, "Rocksplitter Bulldoze first Danger when count > 1");

        // Advance Uplift 0 -> 1 -> 2 -> done, clear Breakthrough + Bulldoze
        f.Change(23u, a => a with { Cast = null });
        f.Frame(0.6);
        f.Change(23u, a => a with { Cast = W1Spell(f, 22962u, 0.7, 2.0f, point: f.Center) });
        f.Frame(0.8);
        f.Change(23u, a => a with { Cast = null });
        f.EffectAt(0.9, 22948u, 20u, 0u, new(6f, 0f, 0f));
        f.EffectAt(0.9, 22956u, 21u, 0u, new(0f, 0f, 8f));
        f.Frame(1.0);

        // Exit when SecondOrderRocksplitter (0x3107) Hp == 1
        f.Change(2u, a => a with { Hp = 1 });
        f.Frame(1.2);
        Check(!f.Native.Active && f.Native.Completed, "Rocksplitter exits cleanly on 0x3107 HP==1");
    }

    private static void QuestBossWave1SophrosyneTest()
    {
        using var f = W1Fixture(QuestBossWave1Catalog.Sophrosyne, 673);
        f.Actors.Add(Cll1Fixture.Actor(2u, 0x29D0u, f.Center) with { Targetable = false, Hp = 1000, MaxHp = 1000 });
        f.Frame(0);
        f.Change(20u, a => a with { Cast = W1Spell(f, 17547u, 0.2, 5.0f) });
        f.Change(1u, a => a with { Cast = W1Spell(f, 17548u, 0.2, 5.0f, target: 101u) }); // Focus bait
        f.Frame(0.3);
        Check(f.Native.GlobalHints().Contains("Raidwide") && !f.Native.GlobalHints().Contains("Tankbuster cleave")
            && f.Native.DamageForHost(f.NativeViewer).Any(d => d.Type == "Tankbuster cleave"),
            "Sophrosyne P0 HolyBlur GlobalHint + Focus predicted tankbuster damage");

        // BossP2 becomes targetable -> Phase 1
        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.Change(2u, a => a with { Targetable = true });
        f.Frame(0.5);
        Check(f.Native.Active && f.Native.QuestBossWave1Phase == 1, "Sophrosyne P1 starts on BossP2 targetable");

        f.Change(2u, a => a with { Cast = W1Spell(f, 15928u, 0.6, 6.0f, point: f.Center) });
        f.Change(20u, a => a with { Cast = W1Spell(f, 15604u, 0.6, 5.0f, point: f.Center) }); // WaterAndWine donut
        f.Frame(0.7);

        f.Change(2u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Frame(0.9);
        Check(!f.Native.Active && f.Native.Completed, "Sophrosyne completes cleanly on BossP2 death");
    }
}
