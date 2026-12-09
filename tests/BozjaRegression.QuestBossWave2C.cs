using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunQuestBossWave2C(Action<string, Action> run)
    {
        run("QuestBossWave2C Lumina client Quest CFC BNpcName ExtraCastTime and all 6 arena bounds parity", QuestBossWave2CClient);
        run("QuestBossWave2C Ranjit 20-gon arena voidzone AOE suite and DownForTheCount or CFC 680 exit parity", QuestBossWave2CRanjitTest);
        run("QuestBossWave2C ArchUltima TerminusEst 3-rect EventCast clear SelfDetonate hint and TargetPriority parity", QuestBossWave2CArchUltimaTest);
        run("QuestBossWave2C Bovian ZoomIn LineStack TwoThousandMinaSlash LOS and PassageOfArms cone parity", QuestBossWave2CBovianTest);
        run("QuestBossWave2C TadricTheVainglorious OID-filtered stack spread TankbusterTether and TargetPriority parity", QuestBossWave2CTadricTest);
        run("QuestBossWave2C BalamQuitz cones donut stack spread and RonkanAura safezone parity", QuestBossWave2CBalamQuitzTest);
        run("QuestBossWave2C Yxtlilton CodexOfDarknessII raidwide and CodexOfGravity stack plus center circle parity", QuestBossWave2CYxtliltonTest);
    }

    private static ReplayCast W2CSpell(CastrumFixture f, uint action, double at, float total, float? rot = null, Vector3? point = null, ulong target = 100)
        => f.Spell(action, at, total, point, target) with { Rotation = rot ?? .35f };

    private static void W2CStatus(CastrumFixture f, double at, ulong actorId, uint statusId, double seconds, bool gain)
    {
        var exp = START.AddSeconds(at + seconds);
        f.Change(actorId, a => a with { Statuses = gain ? [new(statusId, 0, 0, exp) { SlotIndex = 0 }] : [] });
        f.Frame(at);
    }

    private static CastrumFixture W2CFixture(BozjaDefinition def, ushort cfc, bool combat = true, float primaryHitbox = 1f)
    {
        var f = new CastrumFixture(combat, alliance: def) { ContentFinderOverride = cfc };
        f.Change(1u, a => a with { HitboxRadius = primaryHitbox });
        for (ulong id = 100u; id < 108u; ++id)
        {
            f.Change(id, a => a with { HitboxRadius = 0.5f, Position = f.Center + new Vector3((id - 100u) + 2f, 0f, 3f) });
        }

        return f;
    }

    private static void QuestBossWave2CClient()
    {
        Initialize();

        (uint qid, string qName, uint cfc, uint territory, uint nameId, string bnpcName)[] rows =
        [
            (69155u, "废都拿巴示艾兰", 680u, 860u, 8374u, "兰吉特将军"),
            (69218u, "纯白誓约、漆黑密约", 702u, 893u, 9189u, "至高究极神兵"),
            (69162u, "奈贝尔特的后悔", 686u, 876u, 8363u, "牛头人"),
            (68783u, "摇摆的天平", 678u, 873u, 8339u, "背信弃义 塔德里克"),
            (68812u, "勇敢的猎人", 691u, 875u, 8397u, "微笑妖豹"),
            (68806u, "古代大再生魔法", 679u, 874u, 8393u, "伊斯特里尔顿"),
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

        foreach (var def in QuestBossWave2CCatalog.Definitions)
        {
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue && row.Value.ExtraCastTime100ms == 0,
                    $"{def.Key} Action {aid} exists with ExtraCastTime100ms == 0");
            }
        }

        ushort[] cfcs = [680, 702, 686, 678, 691, 679];
        for (var i = 0; i < QuestBossWave2CCatalog.Definitions.Length; ++i)
        {
            var def = QuestBossWave2CCatalog.Definitions[i];
            using var f = W2CFixture(def, cfcs[i]);
            f.Frame(0);
            Check(f.Source != null, $"{def.Key} source module loaded");
            Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center,
                $"{def.Key} center parity: src={f.Source.Arena.Center.ToVec3()} nat={f.Native.Center}");
            Check(MathF.Abs(f.Source.Arena.Bounds.Radius - f.Native.SampleRadius) < 1e-4f,
                $"{def.Key} radius parity: src={f.Source.Arena.Bounds.Radius:R} nat={f.Native.SampleRadius:R}");
            var r = def.SampleRadius + 3f;
            for (var x = def.Center.X - r; x <= def.Center.X + r; x += 1.43f)
            {
                for (var z = def.Center.Z - r; z <= def.Center.Z + r; z += 1.51f)
                {
                    Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"{def.Key} arena grid mismatch at ({x:R},{z:R})");
                }
            }
        }
    }

    private static void QuestBossWave2CRanjitTest()
    {
        using (var f = W2CFixture(QuestBossWave2CCatalog.Ranjit, 680, combat: false))
        {
            f.Actors.Add(Cll1Fixture.Actor(2u, 0x295Du, f.Center + new Vector3(4f, 0f, 0f)));
            f.Actors.Add(Cll1Fixture.Actor(30u, 0x1E9685u, f.Center + new Vector3(0f, 0f, 6f)) with { EventState = 0, Rotation = 0.42f });
            f.Actors.Add(Cll1Fixture.Actor(31u, 0x1E9685u, f.Center + new Vector3(0f, 0f, -6f)) with { EventState = 7, Rotation = 0.1f });
            f.Frame(0);
            Check(!f.Native.Active, "Ranjit pre-combat inactive");

            f.Change(1u, a => a with { InCombat = true });
            f.Change(100u, a => a with { Position = f.Center + new Vector3(0f, 0f, 6f) });
            f.Frame(0.2);
            Check(f.Native.Active && f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "LightningVoidzone") == 1,
                "Ranjit active voidzone excludes EventState=7");
            Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from voidzone!"), "Ranjit voidzone hint");
            Check(f.Native.QuestBossWave2CDrawEnemies().Any(e => e.Actor.Actor.Oid == 0x295Du)
                && f.Native.QuestBossWave2CDrawEnemies().Any(e => e.Actor.Actor.Oid == 0x295Cu),
                "Ranjit draws both 0x295D and PrimaryActor");

            f.Change(20u, a => a with { Cast = W2CSpell(f, 16430u, 0.3, 3.0f, point: f.Center + new Vector3(5f, 0f, 0f)) });
            f.Frame(0.4);
            f.Change(20u, a => a with { Cast = W2CSpell(f, 16427u, 0.5, 7.0f, rot: 0.25f, point: f.Center) });
            f.Frame(0.6);
            f.Change(20u, a => a with { Cast = W2CSpell(f, 16428u, 0.7, 7.0f, point: f.Center + new Vector3(-5f, 0f, 0f)) });
            f.Frame(0.8);
            f.Change(2u, a => a with { Cast = W2CSpell(f, 16413u, 0.9, 5.5f, point: f.Center) });
            f.Frame(1.0);
            f.Change(20u, a => a with { Cast = W2CSpell(f, 33202u, 1.1, 4.0f, rot: 0f, point: f.Center) });
            f.Frame(1.2);
            f.Change(20u, a => a with { Cast = W2CSpell(f, 16431u, 1.3, 4.0f, rot: 1.5f, point: f.Center) });
            f.Frame(1.4);
            f.Change(2u, a => a with { Cast = W2CSpell(f, 16419u, 1.5, 2.0f, rot: -0.5f, point: f.Center) });
            f.Frame(1.6);
            f.Change(2u, a => a with { Cast = W2CSpell(f, 16412u, 1.7, 3.5f, point: f.Center) });
            f.Frame(1.8);

            // Primary 0x295C death does NOT prematurely complete while 0x295D lacks DownForTheCount in CFC 680.
            f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0 });
            f.Frame(2.0);
            Check(f.Native.Active && !f.Native.Completed, "Ranjit stays active after Primary 0x295C dies");

            W2CStatus(f, 2.2, 2u, 783u, 10d, true);
            Check(!f.Native.Active && f.Native.Completed, "Ranjit completes when 0x295D gains DownForTheCount (SID 783)");
        }

        using (var f2 = W2CFixture(QuestBossWave2CCatalog.Ranjit, 680))
        {
            f2.Frame(0);
            Check(f2.Native.Active, "Ranjit active in CFC 680");
            f2.ContentFinderOverride = 0;
            f2.Frame(0.5);
            Check(!f2.Native.Active && f2.Native.Completed, "Ranjit exits when CFC != 680");
        }
    }

    private static void QuestBossWave2CArchUltimaTest()
    {
        using var f = W2CFixture(QuestBossWave2CCatalog.ArchUltima, 702, primaryHitbox: 6.0f);
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x2C9Cu, f.Center + new Vector3(8f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x2C99u, f.Center + new Vector3(-8f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(23u, 0x2C9Au, f.Center + new Vector3(0f, 0f, 8f)));
        f.Frame(0);

        Check(f.Native.QuestBossWave2CTargetPriority(f.NativeViewer, f.Native.Actors[21u].Actor) == 2
            && f.Native.QuestBossWave2CTargetPriority(f.NativeViewer, f.Native.Actors[22u].Actor) == 1
            && f.Native.QuestBossWave2CTargetPriority(f.NativeViewer, f.Native.Actors[1u].Actor) == 0,
            "ArchUltima AutoEstinien TargetPriority MagitekBit(2) > Lembus(1) > other(0)");

        f.Change(1u, a => a with { Cast = W2CSpell(f, 18783u, 0.2, 3.2f, rot: 0.2f, point: f.Center) });
        f.Change(20u, a => a with { Cast = W2CSpell(f, 18889u, 0.2, 4.0f, rot: 0.4f, point: f.Center + new Vector3(4f, 0f, 0f)) });
        f.Frame(0.3);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "TerminusEstCircle") == 1
            && f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "TerminusEstRects") == 3,
            "ArchUltima 18889 starts both TerminusEstCircle(1) and TerminusEstRects(3)");

        // Finish 18889 clears circle only; rects persist until EventCast 18789.
        f.Change(20u, a => a with { Cast = null });
        f.Frame(0.5);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "TerminusEstCircle")
            && f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "TerminusEstRects") == 3,
            "ArchUltima 18889 finish keeps TerminusEstRects until 18789");

        f.EffectAt(0.7, 18789u, 20u, 0u, f.Center + new Vector3(4f, 0f, 0f));
        f.Frame(0.8);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "TerminusEstRects"),
            "ArchUltima 18789 EventCast clears TerminusEstRects");

        f.Change(1u, a => a with { Cast = W2CSpell(f, 18787u, 0.9, 3.0f, rot: -0.3f, point: f.Center) });
        f.Change(23u, a => a with { Cast = W2CSpell(f, 18959u, 0.9, 3.0f, point: f.Center + new Vector3(3f, 0f, 3f)) });
        f.Change(22u, a => a with { Cast = W2CSpell(f, 4007u, 0.9, 3.0f, point: f.Center + new Vector3(-3f, 0f, -3f)) });
        f.Frame(1.0);

        f.Change(20u, a => a with { Cast = W2CSpell(f, 18794u, 1.1, 6.0f, rot: 0.6f, point: f.Center) });
        f.Change(21u, a => a with { Cast = W2CSpell(f, 18791u, 1.1, 6.0f, rot: 1.2f, point: f.Center + new Vector3(8f, 0f, 0f)) });
        f.Frame(1.2);

        f.Change(20u, a => a with { Cast = W2CSpell(f, 18796u, 1.3, 6.0f, point: f.Center) });
        f.Change(21u, a => a with { Cast = W2CSpell(f, 18792u, 1.3, 7.0f, point: f.Center + new Vector3(8f, 0f, 0f)) });
        f.Frame(1.4);
        Check(f.Native.GlobalHints().Contains("Enrage if bits are not killed before cast")
            && f.Native.DamageForHost(f.NativeViewer).Length == 0,
            "ArchUltima SelfDetonate global hint without predicted damage");

        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Frame(1.6);
        Check(!f.Native.Active && f.Native.Completed, "ArchUltima death completes cleanly");
    }

    private static void QuestBossWave2CBovianTest()
    {
        using var f = W2CFixture(QuestBossWave2CCatalog.Bovian, 686);
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x2978u, f.Center + new Vector3(6f, 0f, 0f)) with { HitboxRadius = 2.4f });
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x2978u, f.Center + new Vector3(-6f, 0f, 0f)) with { HitboxRadius = 2.4f });
        f.Actors.Add(Cll1Fixture.Actor(32u, 0x2974u, f.Center + new Vector3(0f, 0f, 4f)) with { Rotation = 0f, IsEnemy = false });
        f.Frame(0);

        // FallingRock + ZoomIn LineStack
        f.Change(20u, a => a with { Position = f.Center + new Vector3(0f, 0f, -12f), Cast = W2CSpell(f, 16595u, 0.2, 3.0f, point: f.Center + new Vector3(8f, 0f, 8f)) });
        f.EffectAt(0.3, 16599u, 20u, 101u, f.Native.Actors[101u].Actor.Position);
        f.Frame(0.35);
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "ZoomIn" && a.SafeColor),
            "Bovian ZoomIn draws safe line stack rect");
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stack!" && !h.Risky),
            "Bovian ZoomIn inside line stack emits non-risky Stack hint");
        f.Change(100u, a => a with { Position = f.Center + new Vector3(-12f, 0f, 0f) });
        f.Frame(0.4);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stack!" && h.Risky),
            "Bovian ZoomIn outside line stack emits risky Stack hint");
        Check(f.Native.DamageForHost(f.NativeViewer).Length == 0, "Bovian ZoomIn override omits PredictedDamage");
        f.EffectAt(0.5, 16598u, 20u, 101u, f.Native.Actors[101u].Actor.Position);
        f.Frame(0.6);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "ZoomIn"),
            "Bovian ZoomIn clears on 16598");

        // TwoThousandMinaSlash LOS with LooseBoulder blockers
        f.Change(20u, a => a with { Cast = null });
        f.Change(100u, a => a with { Position = f.Center + new Vector3(0f, 0f, 10f) });
        f.Change(1u, a => a with { Cast = W2CSpell(f, 16601u, 0.7, 5.0f, point: f.Center) });
        f.Frame(0.8);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "TwoThousandMinaSlash" && a.SafeColor) == 1,
            "Bovian TwoThousandMinaSlash publishes LOS safezone");
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Hide behind obstacle!"),
            "Bovian exposed viewer gets Hide behind obstacle hint");

        f.Change(100u, a => a with { Position = f.Center + new Vector3(12f, 0f, 0f) });
        f.Frame(0.9);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Hide behind obstacle!"),
            "Bovian sheltered viewer clears LOS hint");

        f.Change(1u, a => a with { Cast = null });
        f.Frame(1.0);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "TwoThousandMinaSlash"),
            "Bovian LOS clears on cast finish");

        // PassageOfArms: Paladin with WingedShield (SID 1900) + Primary casting 16604
        W2CStatus(f, 1.1, 32u, 1900u, 20d, true);
        f.Change(100u, a => a with { Position = f.Center + new Vector3(0f, 0f, 10f) });
        f.Change(1u, a => a with { Cast = W2CSpell(f, 16604u, 1.2, 15.0f, point: f.Center) });
        f.Frame(1.3);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Hide behind tank!"),
            "Bovian outside PassageOfArms gets Hide behind tank hint");

        f.Change(100u, a => a with { Position = f.Center });
        f.Frame(1.4);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Hide behind tank!"),
            "Bovian behind Paladin clears PassageOfArms hint");

        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Frame(1.6);
        Check(!f.Native.Active && f.Native.Completed, "Bovian death completes cleanly");
    }

    private static void QuestBossWave2CTadricTest()
    {
        using var f = W2CFixture(QuestBossWave2CCatalog.TadricTheVainglorious, 678);
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x291Du, f.Center + new Vector3(-8f, 0f, 0f)) with { TargetId = 100u });
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x291Bu, f.Center + new Vector3(8f, 0f, 0f)) with { TargetId = 101u });
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x2915u, f.Center + new Vector3(0f, 0f, -6f)) with { IsEnemy = false });
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x2917u, f.Center + new Vector3(6f, 0f, 6f)) with { IsEnemy = false });
        f.Frame(0);

        // BrandenAI TargetPriority
        Check(f.Native.QuestBossWave2CTargetPriority(f.NativeViewer, f.Native.Actors[21u].Actor) == 2
            && f.Native.QuestBossWave2CTargetPriority(f.NativeViewer, f.Native.Actors[22u].Actor) == 1,
            "Tadric BrandenAI TargetPriority targeting viewer(2) > other(1)");
        W2CStatus(f, 0.1, 21u, 775u, 10d, true);
        Check(f.Native.QuestBossWave2CTargetPriority(f.NativeViewer, f.Native.Actors[21u].Actor) == 0,
            "Tadric BrandenAI TargetPriority drops invincible SID 775 to 0");
        W2CStatus(f, 0.2, 21u, 775u, 0d, false);

        // SanctifiedFireIII ignores non-0x2915 targets, accepts 0x2915
        f.Change(20u, a => a with { Cast = W2CSpell(f, 18090u, 0.3, 8.0f, target: 101u) });
        f.Frame(0.4);
        Check(!f.Native.QuestBossWave2CForegroundOutlines(f.NativeViewer).Any(),
            "Tadric SanctifiedFireIII ignores non-0x2915 target");
        f.Change(20u, a => a with { Cast = null });
        f.Frame(0.45);
        f.Change(20u, a => a with { Cast = W2CSpell(f, 18090u, 0.5, 8.0f, target: 30u) });
        f.Frame(0.6);
        Check(f.Native.QuestBossWave2CForegroundOutlines(f.NativeViewer).Count() == 1,
            "Tadric SanctifiedFireIII tracks 0x2915 target");
        f.Change(20u, a => a with { Cast = null });
        f.Frame(0.7);

        // TwistedTalent spread + AbyssalCharge + RustingClaw
        f.Change(20u, a => a with { Cast = W2CSpell(f, 13637u, 0.8, 5.0f, target: 100u) });
        f.Change(21u, a => a with { Cast = W2CSpell(f, 15539u, 0.8, 3.0f, rot: 0.2f, point: f.Center + new Vector3(-8f, 0f, 0f)) });
        f.Change(22u, a => a with { Cast = W2CSpell(f, 15540u, 0.8, 5.0f, rot: -0.4f, point: f.Center + new Vector3(8f, 0f, 0f)) });
        f.Frame(0.9);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Spread!"), "Tadric TwistedTalent Spread hint");
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        f.Change(22u, a => a with { Cast = null });
        f.Frame(1.0);

        // TankbusterTether: tether 84 onto 0x2917 -> SDInvertedRect + Take tether! + line; retarget onto 100 -> line only; 15543 clears
        f.Frame(1.1, packet: new MechanicEventTether(21u, 84u, 31u), native: () => f.Region.Tether(21u, 84u, 31u));
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Take tether!")
            && f.Native.QuestBossWave2CForegroundLines().Count() == 1,
            "Tadric TankbusterTether active on 0x2917");
        f.Frame(1.3, packet: new MechanicEventTether(21u, 84u, 100u), native: () => f.Region.Tether(21u, 84u, 100u));
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Take tether!")
            && f.Native.QuestBossWave2CForegroundLines().Count() == 1,
            "Tadric TankbusterTether intercepted by viewer keeps line without danger hint");
        f.EffectAt(1.5, 15543u, 21u, 100u, f.NativeViewer.Actor.Position);
        f.Frame(1.6);
        Check(!f.Native.QuestBossWave2CForegroundLines().Any(), "Tadric DeadlyBite clears TankbusterTether");

        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Frame(1.8);
        Check(!f.Native.Active && f.Native.Completed, "Tadric death completes cleanly");
    }

    private static void QuestBossWave2CBalamQuitzTest()
    {
        using var f = W2CFixture(QuestBossWave2CCatalog.BalamQuitz, 691);
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x1EADA5u, f.Center + new Vector3(-5f, 0f, 5f)));
        f.Frame(0);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "RonkanAura" && a.SafeColor) == 1,
            "BalamQuitz RonkanAura safe circle active");

        f.Change(1u, a => a with { Cast = W2CSpell(f, 17137u, 0.2, 4.5f, rot: 0.3f, point: f.Center) });
        f.Change(20u, a => a with { Cast = W2CSpell(f, 17148u, 0.2, 2.5f, point: f.Center + new Vector3(4f, 0f, 0f)) });
        f.Frame(0.3);

        f.Change(1u, a => a with { Cast = W2CSpell(f, 17126u, 0.4, 3.5f, rot: -0.5f, point: f.Center) });
        f.Change(20u, a => a with { Cast = W2CSpell(f, 17147u, 0.4, 2.5f, point: f.Center + new Vector3(-4f, 0f, 0f)) });
        f.Frame(0.5);

        f.Change(1u, a => a with { Cast = W2CSpell(f, 17135u, 0.6, 4.0f, point: f.Center) });
        f.Change(20u, a => a with { Cast = W2CSpell(f, 17150u, 0.6, 4.0f, rot: 0.8f, point: f.Center) });
        f.Frame(0.7);

        f.Change(1u, a => a with { Cast = W2CSpell(f, 17134u, 0.8, 6.0f, target: 101u) });
        f.Change(20u, a => a with { Cast = W2CSpell(f, 17140u, 0.8, 6.0f, target: 102u) });
        f.Frame(0.9);
        Check(f.Native.QuestBossWave2CForegroundOutlines(f.NativeViewer).Count() == 2,
            "BalamQuitz RumblingThunder stack + Thunderbolt spread outlines");

        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Frame(1.1);
        Check(!f.Native.Active && f.Native.Completed, "BalamQuitz death completes cleanly");
    }

    private static void QuestBossWave2CYxtliltonTest()
    {
        using var f = W2CFixture(QuestBossWave2CCatalog.Yxtlilton, 679);
        f.Frame(0);

        f.Change(1u, a => a with { Cast = W2CSpell(f, 17010u, 0.2, 3.0f, point: f.Center) });
        f.Frame(0.3);
        Check(f.Native.GlobalHints().Contains("Raidwide") && f.Native.DamageForHost(f.NativeViewer).Length == 1,
            "Yxtlilton CodexOfDarknessII raidwide global hint and predicted damage");

        f.Change(1u, a => a with { Cast = W2CSpell(f, 17014u, 0.5, 4.5f, target: 101u) });
        f.Frame(0.6);
        Check(f.Native.Navigation(f.NativeViewer).Count(z => z.Component == "CodexOfGravity") == 2,
            "Yxtlilton CodexOfGravity emits stack join + center SDInvertedCircle(1.5)");

        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Frame(0.8);
        Check(!f.Native.Active && f.Native.Completed, "Yxtlilton death completes cleanly");
    }
}
