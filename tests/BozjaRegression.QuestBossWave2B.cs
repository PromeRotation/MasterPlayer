using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunQuestBossWave2B(Action<string, Action> run)
    {
        run("QuestBossWave2B Lumina client Quest CFC BNpcName ExtraCastTime and all 7 arena bounds parity", QuestBossWave2BClient);
        run("QuestBossWave2B TerminusIdolizer DeadlyCharge TentacleWhip SelfDestruct Petrifaction and TBs parity", QuestBossWave2BIdolizerTest);
        run("QuestBossWave2B TerminusLacerator TheBlackDeath Burst Meteor LOS and AOEs parity", QuestBossWave2BLaceratorTest);
        run("QuestBossWave2B TelotekGamma AntiPersonnelMissile spread and MRVMissile parity", QuestBossWave2BTelotekGammaTest);
        run("QuestBossWave2B LunarOdin Fetters GunmetalSoul GungnirSpread stacks and Zantetsuken parity", QuestBossWave2BLunarOdinTest);
        run("QuestBossWave2B LunarRavana DirectionalParry arcs Invincibility and Explosion cross parity", QuestBossWave2BLunarRavanaTest);
        run("QuestBossWave2B GuidanceSystem CFC 740 T925 AerialBombardment parity", QuestBossWave2BGuidanceSystemTest);
        run("QuestBossWave2B TheSapphireWeapon CFC 741 T926 TailSwing gating TimedCastHints and priority parity", QuestBossWave2BSapphireWeaponTest);
    }

    private static ReplayCast W2BSpell(CastrumFixture f, uint action, double at, float total, float? rot = null, Vector3? point = null, ulong target = 100)
        => f.Spell(action, at, total, point, target) with { Rotation = rot ?? .35f };

    private static void W2BIcon(CastrumFixture f, double at, uint icon, ulong sourceId, ulong targetId)
        => W2BFrame(f, at, packet: new MechanicEventIcon(icon, targetId, sourceId), native: () => f.Region.Icon(sourceId, icon, targetId));

    private static void W2BTether(CastrumFixture f, double at, ulong sourceId, uint tetherId, ulong targetId)
        => W2BFrame(f, at, packet: new MechanicEventTether(sourceId, tetherId, targetId), native: () => f.Region.Tether(sourceId, tetherId, targetId));

    private static void W2BEffectAt(CastrumFixture f, double at, uint action, ulong source, ulong target, Vector3 point)
        => W2BFrame(f, at,
            packet: new MechanicEventActionEffect(source, 1, action, target, (uint)Math.Max(1, at * 100), point, 0, 0, 0, []),
            native: () => f.Region.Effect(source, action, target, point, (uint)Math.Max(1, at * 100)));

    private static void W2BStatus(CastrumFixture f, double at, ulong actorId, uint statusId, ushort param, double seconds, bool gain)
    {
        var exp = START.AddSeconds(at + seconds);
        f.Change(actorId, a => a with { Statuses = gain ? [new(statusId, param, 0, exp) { SlotIndex = 0 }] : [] });
        W2BFrame(f, at);
    }

    private static CastrumFixture W2BFixture(BozjaDefinition def, ushort cfc, bool combat = true, float primaryHitbox = 1f)
    {
        var f = new CastrumFixture(combat, alliance: def) { ContentFinderOverride = cfc };
        BossModuleManager.Config.MinMaturity = BossModuleInfo.Maturity.WIP;
        f.Change(1u, a => a with { HitboxRadius = primaryHitbox });
        for (ulong id = 100u; id < 108u; ++id)
            f.Change(id, a => a with { HitboxRadius = 0.5f, Position = f.Center + new Vector3((id - 100u) + 2f, 0f, 3f) });
        return f;
    }

    private static bool IsWave2BRotationModule(BossComponent component)
    {
        for (var t = component.GetType(); t != null; t = t.BaseType)
            if (t.IsGenericType && t.GetGenericTypeDefinition().Name.StartsWith("RotationModule", StringComparison.Ordinal))
                return true;
        return false;
    }

    private static void W2BFrame(CastrumFixture f, double at, MechanicFeedEvent? packet = null, Action? native = null)
    {
        f.Frame(at, compare: false, packet: packet, native: native);
        CompareWave2B(f);
    }

    private static void CompareWave2B(CastrumFixture f)
    {
        var source = f.Source;
        var native = f.Native;
        Check(native.Active == (source?.StateMachine.ActiveState != null),
            $"{native.Definition.Key} active parity t={(native.Now - START).TotalSeconds}: src={source?.StateMachine.ActiveState != null} nat={native.Active}");
        if (source == null) return;
        Check(source.Arena.Center.ToVec3() == native.Center && MathF.Abs(source.Arena.Bounds.Radius - native.SampleRadius) < 1e-4f,
            $"{native.Definition.Key} center/radius parity: src=({source.Arena.Center},{source.Arena.Bounds.Radius:R}) nat=({native.Center},{native.SampleRadius:R})");
        if (!native.Active) return;

        var nonRot = source.Components.Where(c => !IsWave2BRotationModule(c)).ToArray();
        var srcNames = nonRot.Select(c => c.GetType().Name).ToArray();
        var natNames = native.ActiveRules.Select(r => r.Component).ToArray();
        Check(srcNames.SequenceEqual(natNames),
            $"{native.Definition.Key} non-rotation components parity src=[{string.Join(",", srcNames)}] nat=[{string.Join(",", natNames)}]");

        var viewerSlot = source.Raid.FindSlot(100);
        var ai = new AIHints();
        var hints = new BossComponent.TextHints();
        var globals = new BossComponent.GlobalHints();
        var gridHalf = native.SampleRadius > 30f ? 62f : 35f;
        var gridStepX = native.SampleRadius > 30f ? 5.371f : 3.371f;
        var gridStepZ = native.SampleRadius > 30f ? 5.713f : 3.713f;

        foreach (var component in nonRot)
        {
            if (component is GenericAOEs aoes)
            {
                var expected = aoes.ActiveAOEs(viewerSlot, f.Viewer).ToArray();
                var actual = native.Visible(f.NativeViewer).Where(a => a.Cast.Rule.Component == component.GetType().Name).ToArray();
                Check(expected.Length == actual.Length,
                    $"{native.Definition.Key} AOE count {component.GetType().Name}: src={expected.Length} nat={actual.Length}");
                for (var i = 0; i < actual.Length; ++i)
                {
                    var e = expected[i];
                    var a = actual[i];
                    var expectedColor = a.Danger ? Colors.Danger : a.SafeColor ? Colors.SafeFromAOE : 0u;
                    Check(e.Origin.ToVec3() == a.Cast.Origin && e.Rotation.Rad == a.Cast.Rotation
                        && e.Activation == a.Cast.Activation && e.Risky == a.Risky && e.Color == expectedColor,
                        $"{native.Definition.Key} AOE {component.GetType().Name}/{i} mismatch: origin={e.Origin.ToVec3()}/{a.Cast.Origin} rot={e.Rotation.Rad:R}/{a.Cast.Rotation:R} act={e.Activation:O}/{a.Cast.Activation:O} risky={e.Risky}/{a.Risky} color={e.Color:X}/{expectedColor:X}");
                    for (var x = native.Center.X - gridHalf; x < native.Center.X + gridHalf; x += gridStepX)
                        for (var z = native.Center.Z - gridHalf; z < native.Center.Z + gridHalf; z += gridStepZ)
                            Check(e.Check(new(x, z)) == a.Cast.Contains(new(x, 0f, z)),
                                $"{native.Definition.Key} AOE grid {component.GetType().Name} at ({x:R},{z:R})");
                }
            }
            component.AddAIHints(viewerSlot, f.Viewer, default, ai);
            component.AddHints(viewerSlot, f.Viewer, hints);
            component.AddGlobalHints(globals);
        }
        ai.Normalize();

        Check(ai.ForbiddenDirections.Select(d => (d.center.Rad, d.halfWidth.Rad, d.activation))
            .OrderBy(d => d.activation).ThenBy(d => d.Item1)
            .SequenceEqual(native.GazeDirections(f.NativeViewer.Actor).OrderBy(d => d.Activation).ThenBy(d => d.Center)),
            $"{native.Definition.Key} gaze directions parity");

        var nav = native.NavigationForHost(f.NativeViewer).Where(z => !z.Obstacle && !z.Goal).ToArray();
        Check(ai.ForbiddenZones.Count == nav.Length,
            $"{native.Definition.Key} nav count t={(native.Now - START).TotalSeconds}: src={ai.ForbiddenZones.Count} nat={nav.Length} [{string.Join(",", nav.Select(z => z.Component))}]");
        for (var i = 0; i < nav.Length; ++i)
        {
            Check(ai.ForbiddenZones[i].Item2 == nav[i].Activation,
                $"{native.Definition.Key} nav clock {i}/{nav[i].Component}: src={ai.ForbiddenZones[i].Item2:O} nat={nav[i].Activation:O}");
            for (var x = native.Center.X - gridHalf; x < native.Center.X + gridHalf; x += gridStepX)
                for (var z = native.Center.Z - gridHalf; z < native.Center.Z + gridHalf; z += gridStepZ)
                {
                    var expected = ai.ForbiddenZones[i].Item1.Distance(new(x, z));
                    var actual = nav[i].Distance(x, z);
                    Check(expected == actual || float.IsNaN(expected) && float.IsNaN(actual),
                        $"{native.Definition.Key} raw SDF {i}/{nav[i].Component} ({x:R},{z:R}): src={expected:R} nat={actual:R}");
                }
        }

        var damage = native.DamageForHost(f.NativeViewer);
        Check(ai.PredictedDamage.Count == damage.Length,
            $"{native.Definition.Key} damage count: src={ai.PredictedDamage.Count} nat={damage.Length}");
        for (var i = 0; i < damage.Length; ++i)
            Check(ai.PredictedDamage[i].Players.Raw == damage[i].Mask && ai.PredictedDamage[i].Activation == damage[i].Activation,
                $"{native.Definition.Key} damage/{i}: src=({ai.PredictedDamage[i].Players.Raw:X},{ai.PredictedDamage[i].Activation:O}) nat=({damage[i].Mask:X},{damage[i].Activation:O})");

        var nativeHints = native.Hints(f.NativeViewer).ToArray();
        Check(hints.Select(h => (h.Item1, h.Item2)).SequenceEqual(nativeHints.Select(h => (h.Text, h.Risky))),
            $"{native.Definition.Key} hints parity src=[{string.Join("|", hints.Select(h => $"{h.Item1}:{h.Item2}"))}] nat=[{string.Join("|", nativeHints.Select(h => $"{h.Text}:{h.Risky}"))}]");

        var nativeGlobals = native.GlobalHints().ToArray();
        Check(globals.SequenceEqual(nativeGlobals),
            $"{native.Definition.Key} global hints parity src=[{string.Join("|", globals)}] nat=[{string.Join("|", nativeGlobals)}]");
    }

    private static void QuestBossWave2BClient()
    {
        Initialize();

        (uint qid, string qName, uint cfc, uint territory, uint nameId, string bnpcName)[] rows =
        [
            (69975u, "扩散的末日", 804u, 1012u, 10932u, "终末的爱慕"),
            (69975u, "扩散的末日", 804u, 1012u, 10933u, "终末的撕裂"),
            (69602u, "死斗至黎明", 780u, 977u, 10189u, "终末伽马"),
            (69602u, "死斗至黎明", 780u, 977u, 10034u, "真月奥丁"),
            (69602u, "死斗至黎明", 780u, 977u, 10037u, "真月罗波那"),
            (69431u, "飞翔吧，前往维尔利特！", 740u, 925u, 9461u, "目标系统"),
            (69431u, "飞翔吧，前往维尔利特！", 741u, 926u, 9458u, "蓝宝石神兵"),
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

        foreach (var def in QuestBossWave2BCatalog.Definitions)
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue && row.Value.ExtraCastTime100ms == 0,
                    $"{def.Key} Action {aid} exists with ExtraCastTime100ms == 0");
            }

        ushort[] cfcs = [804, 804, 780, 780, 780, 740, 741];
        for (var i = 0; i < QuestBossWave2BCatalog.Definitions.Length; ++i)
        {
            var def = QuestBossWave2BCatalog.Definitions[i];
            using var f = W2BFixture(def, cfcs[i]);
            f.Frame(0, compare: false);
            Check(f.Source != null, $"{def.Key} source module loaded");
            Check(MathF.Abs(f.Source!.Arena.Bounds.Radius - f.Native.SampleRadius) < 1e-4f,
                $"{def.Key} radius parity: src={f.Source.Arena.Bounds.Radius:R} nat={f.Native.SampleRadius:R}");
            var r = def.SampleRadius + 3f;
            var stepX = def.SampleRadius > 30f ? 3.43f : 1.43f;
            var stepZ = def.SampleRadius > 30f ? 3.51f : 1.51f;
            for (var x = def.Center.X - r; x <= def.Center.X + r; x += stepX)
                for (var z = def.Center.Z - r; z <= def.Center.Z + r; z += stepZ)
                    Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"{def.Key} arena grid mismatch at ({x:R},{z:R})");
        }
    }

    private static void QuestBossWave2BIdolizerTest()
    {
        using var f = W2BFixture(QuestBossWave2BCatalog.TerminusIdolizer, 804, combat: false, primaryHitbox: 4.95f);
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x35E5u, f.Center + new Vector3(8f, 0f, 0f))); // TerminusDetonator
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x233Cu, f.Center)); // Helper 2
        W2BFrame(f, 0);
        Check(!f.Native.Active, "TerminusIdolizer pre-combat inactive");

        f.Change(1u, a => a with { InCombat = true });
        W2BFrame(f, 0.2);
        Check(f.Native.Active, "TerminusIdolizer pulls on primary combat");

        // DeadlyCharge + GriefOfParting
        f.Change(1u, a => a with { Cast = W2BSpell(f, 26995u, 0.3, 5.0f, point: f.Center + new Vector3(0f, 0f, 12f)) });
        f.Change(20u, a => a with { Cast = W2BSpell(f, 26996u, 0.3, 5.0f) });
        W2BFrame(f, 0.4);
        Check(f.Native.GlobalHints().Contains("Raidwide"), "TerminusIdolizer GriefOfParting global hint");

        f.Change(1u, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = null });
        W2BFrame(f, 0.5);

        // TentacleWhip: second (7.0s) starts before first (5.0s) -> sort puts 5.0s first (Danger+Risky) + SDInvertedRect
        f.Change(20u, a => a with { Cast = W2BSpell(f, 27006u, 0.6, 7.0f, rot: MathF.PI, point: f.Center) });
        f.Change(1u, a => a with { Cast = W2BSpell(f, 27004u, 0.6, 5.0f, rot: 0f, point: f.Center) });
        W2BFrame(f, 0.7);
        var whips = f.Native.Visible(f.NativeViewer).Where(a => a.Cast.Rule.Component == "TentacleWhip").ToArray();
        Check(whips.Length == 2 && whips[0].Danger && whips[0].Risky && !whips[1].Danger && !whips[1].Risky,
            "TerminusIdolizer TentacleWhip sorted 2 casters with MaxDangerColor=1 MaxRisky=1");

        // Finish 1st whip -> 2nd becomes Risky without Danger
        f.Change(1u, a => a with { Cast = null });
        W2BFrame(f, 0.8);
        whips = f.Native.Visible(f.NativeViewer).Where(a => a.Cast.Rule.Component == "TentacleWhip").ToArray();
        Check(whips.Length == 1 && !whips[0].Danger && whips[0].Risky, "TerminusIdolizer TentacleWhip 2nd promoted");
        f.Change(20u, a => a with { Cast = null });
        W2BFrame(f, 0.9);

        // DeadlyTentaclesTB + Whack + Petrifaction (CastGaze)
        f.Change(1u, a => a with { Cast = W2BSpell(f, 26997u, 1.0, 5.0f, target: 100u) });
        f.Change(20u, a => a with { Cast = W2BSpell(f, 27007u, 1.0, 5.0f, target: 101u) });
        f.Change(22u, a => a with { Cast = W2BSpell(f, 26999u, 1.0, 4.0f, point: f.Center) });
        f.Change(100u, a => a with { Position = f.Center + new Vector3(0f, 0f, 6f), Rotation = MathF.PI }); // facing boss
        W2BFrame(f, 1.1);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Turn away from gaze!"), "TerminusIdolizer Petrifaction gaze hint");
        f.Change(1u, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.Change(22u, a => a with { Cast = null });
        W2BFrame(f, 1.2);

        // SelfDestruct tether 17 -> stack 2/2 R3, clears on 6th 26991 effect
        W2BTether(f, 1.3, 21u, 17u, 101u);
        Check(f.Native.QuestBossWave2BForegroundOutlines(f.NativeViewer).Any(o => o.Cast.Rule.Component == "SelfDestruct"),
            "TerminusIdolizer SelfDestruct stack outline");
        for (var i = 0; i < 6; ++i)
            W2BEffectAt(f, 1.4 + i * 0.1, 26991u, 21u, 0u, f.Center);
        Check(!f.Native.QuestBossWave2BForegroundOutlines(f.NativeViewer).Any(o => o.Cast.Rule.Component == "SelfDestruct"),
            "TerminusIdolizer SelfDestruct clears on 6th cast");

        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        W2BFrame(f, 2.2);
        Check(!f.Native.Active && f.Native.Completed, "TerminusIdolizer completes cleanly");
    }

    private static void QuestBossWave2BLaceratorTest()
    {
        using var f = W2BFixture(QuestBossWave2BCatalog.TerminusLacerator, 804, primaryHitbox: 6f);
        f.Change(1u, a => a with { TargetId = 101u });
        f.Change(100u, a => a with { Position = f.Center + new Vector3(0f, 0f, 8f) });
        f.Change(101u, a => a with { Position = f.Center + new Vector3(0f, 0f, 10f) });
        W2BFrame(f, 0);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from cleave!"),
            "TerminusLacerator TheBlackDeath cleave active when not casting");
        Check(f.Native.QuestBossWave2BForegroundOutlines(f.NativeViewer).Any(o => o.Cast.Rule.Component == "TheBlackDeath"),
            "TerminusLacerator TheBlackDeath foreground outline");

        // Boss casts BlackStar -> activeWhileCasting: false hides cleave!
        f.Change(1u, a => a with { Cast = W2BSpell(f, 27012u, 0.2, 6.0f) });
        W2BFrame(f, 0.3);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from cleave!"),
            "TerminusLacerator TheBlackDeath suppressed while Boss is casting");
        f.Change(1u, a => a with { Cast = null });
        W2BFrame(f, 0.4);

        // Burst (CastTowers R5 1/1) + DeadlyImpact1 (R8) + DeadlyImpact2 (R10) + Explosion (R6)
        f.Change(20u, a => a with { Cast = W2BSpell(f, 27021u, 0.5, 7.5f, point: f.Center + new Vector3(-8f, 0f, 0f)) });
        W2BFrame(f, 0.6);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Soak the tower!" && h.Risky), "TerminusLacerator Burst empty tower");
        f.Change(100u, a => a with { Position = f.Center + new Vector3(-8f, 0f, 0f) });
        W2BFrame(f, 0.7);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Soak the tower!" && !h.Risky), "TerminusLacerator Burst soaked by viewer");
        f.Change(101u, a => a with { Position = f.Center + new Vector3(-8f, 0f, 0f) });
        W2BFrame(f, 0.8);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Too many soakers in the tower!"), "TerminusLacerator Burst over-soaked");
        f.Change(20u, a => a with { Cast = null });
        f.Change(101u, a => a with { Position = f.Center + new Vector3(0f, 0f, 10f) });
        W2BFrame(f, 0.9);

        // DeadlyImpact1 (R8) + DeadlyImpact2 (R10) + Explosion (R6)
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x35EDu, f.Center + new Vector3(6f, 0f, 0f)) with { HitboxRadius = 2.4f }); // Meteorite
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x233Cu, f.Center + new Vector3(-6f, 0f, 0f)));
        f.Change(21u, a => a with { Cast = W2BSpell(f, 27025u, 1.0, 5.0f, point: f.Center + new Vector3(6f, 0f, 0f)) });
        f.Change(22u, a => a with { Cast = W2BSpell(f, 27024u, 1.0, 6.0f, point: f.Center + new Vector3(-6f, 0f, 0f)) });
        W2BFrame(f, 1.1);
        f.Change(21u, a => a with { Cast = W2BSpell(f, 27026u, 1.2, 3.0f, point: f.Center + new Vector3(6f, 0f, 0f)) });
        f.Change(22u, a => a with { Cast = null });
        W2BFrame(f, 1.3);
        f.Change(21u, a => a with { Cast = null });
        W2BFrame(f, 1.4);

        // Meteor LOS: spawn MeteoriteHelper (0x1EB291) after Meteorite (0x35ED)
        f.Actors.Add(Cll1Fixture.Actor(25u, 0x1EB291u, f.Center));
        f.Change(100u, a => a with { Position = f.Center + new Vector3(-4f, 0f, 0f) }); // exposed to meteor
        W2BFrame(f, 1.5);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Hide behind obstacle!"), "TerminusLacerator Meteor exposed hint");
        f.Change(100u, a => a with { Position = f.Center + new Vector3(12f, 0f, 0f) }); // behind Meteorite at +6
        W2BFrame(f, 1.6);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Hide behind obstacle!"), "TerminusLacerator Meteor safe behind boulder");
        W2BEffectAt(f, 1.7, 27027u, 25u, 0u, f.Center + new Vector3(6f, 0f, 0f)); // CosmicKiss clears meteor
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "Meteor"), "TerminusLacerator Meteor clears on CosmicKiss");

        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        W2BFrame(f, 1.9);
        Check(!f.Native.Active && f.Native.Completed, "TerminusLacerator completes cleanly");
    }

    private static void QuestBossWave2BTelotekGammaTest()
    {
        using var f = W2BFixture(QuestBossWave2BCatalog.TelotekGamma, 780);
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x233Cu, f.Center + new Vector3(-5f, 0f, 0f)));
        f.Change(100u, a => a with { Position = f.Center + new Vector3(0f, 0f, 3f) });
        f.Change(101u, a => a with { Position = f.Center + new Vector3(2f, 0f, 3f) }); // within R6 of 100
        W2BFrame(f, 0);

        // AntiPersonnelMissile spread on 100 & 101 + MRVMissile
        f.Change(20u, a => a with { Cast = W2BSpell(f, 24845u, 0.2, 5.0f, target: 100u) });
        f.Change(21u, a => a with { Cast = W2BSpell(f, 24845u, 0.2, 5.0f, target: 101u) });
        f.Change(1u, a => a with { Cast = W2BSpell(f, 24843u, 0.2, 8.0f, point: f.Center + new Vector3(-10f, 0f, 0f)) });
        W2BFrame(f, 0.3);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Spread!" && h.Risky)
            && f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from spreads!"),
            "TelotekGamma AntiPersonnelMissile overlap hints");
        Check(f.Native.QuestBossWave2BImportantPlayers(f.NativeViewer).Any(p => p.Actor.Actor.Id == 101u && p.Danger),
            "TelotekGamma spread marks other target as Danger");

        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        W2BFrame(f, 0.6);
        Check(!f.Native.Active && f.Native.Completed, "TelotekGamma completes cleanly");
    }

    private static void QuestBossWave2BLunarOdinTest()
    {
        using var f = W2BFixture(QuestBossWave2BCatalog.LunarOdin, 780, combat: true);
        f.Change(100u, a => a with { InCombat = false });
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x3218u, f.Center + new Vector3(4f, 0f, 0f))); // Fetters
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x1EB1D5u, f.Center + new Vector3(-6f, 0f, 0f)) with { EventState = 0 }); // GunmetalSoul active
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x1EB1D5u, f.Center + new Vector3(6f, 0f, 0f)) with { EventState = 7 }); // GunmetalSoul inactive
        W2BFrame(f, 0);
        Check(!f.Native.Active, "LunarOdin inactive until player enters combat");

        f.Change(100u, a => a with { InCombat = true });
        W2BFrame(f, 0.2);
        Check(f.Native.Active, "LunarOdin pulls on player InCombat");
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "GunmetalSoul") == 1,
            "LunarOdin GunmetalSoul excludes EventState=7");
        Check(f.Native.QuestBossWave2BTargetPriority(f.NativeViewer, f.Native.Actors[21u].Actor) == 0,
            "LunarOdin Fetters priority 0");

        // Gungnir + Gagnrath + LunarGungnir1 stack + Zantetsuken + GungnirSpread icon 189
        f.Change(20u, a => a with { Cast = W2BSpell(f, 24698u, 0.3, 10.0f, point: f.Center) });
        f.Change(1u, a => a with { Cast = W2BSpell(f, 24025u, 0.3, 12.0f, target: 101u) });
        W2BIcon(f, 0.4, 189u, 1u, 102u);
        f.Change(100u, a => a with { Position = f.Native.Actors[102u].Actor.Position }); // clipped by icon bait
        W2BFrame(f, 0.5);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from baited aoe!"), "LunarOdin GungnirSpread clipped");
        W2BEffectAt(f, 0.6, 24029u, 1u, 102u, f.Native.Actors[102u].Actor.Position);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from baited aoe!"), "LunarOdin GungnirSpread clears on 24029");

        f.Change(1u, a => a with { Cast = W2BSpell(f, 24034u, 0.7, 4.0f, rot: 0f, point: f.Center) });
        f.Change(20u, a => a with { Cast = W2BSpell(f, 24030u, 0.7, 3.0f, rot: 1.0f, point: f.Center) });
        W2BFrame(f, 0.8);

        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        W2BFrame(f, 1.0);
        Check(!f.Native.Active && f.Native.Completed, "LunarOdin completes cleanly");
    }

    private static void QuestBossWave2BLunarRavanaTest()
    {
        using var f = W2BFixture(QuestBossWave2BCatalog.LunarRavana, 780, combat: true);
        f.Change(100u, a => a with { InCombat = false, TargetId = 1u, Position = f.Center + new Vector3(0f, 0f, 5f) }); // in front of Boss (rot=0)
        f.Change(1u, a => a with { Rotation = 0f });
        W2BFrame(f, 0);
        Check(!f.Native.Active, "LunarRavana inactive until player InCombat");

        f.Change(100u, a => a with { InCombat = true });
        // Upstream P3LunarRavana.GrahaAI(BossModule, WorldState) mismatches RotationModule<R>'s 1-arg WorldState ctor,
        // causing BMM to abort LunarRavana activation; verify MP behavior natively after t=0.
        f.Frame(0.2, compare: false);
        Check(f.Native.Active, "LunarRavana pulls on player InCombat");

        // DirectionalParry front (bit 1) + Explosion cross (max 2)
        f.Change(1u, a => a with { Statuses = [new(680u, 1, 0, START.AddSeconds(10.3)) { SlotIndex = 0 }] });
        f.Frame(0.3, compare: false);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Attack target from unshielded side!"),
            "LunarRavana DirectionalParry front hint");
        Check(f.Native.QuestBossWave2BArcs().Count() == 1, "LunarRavana DirectionalParry draws 1 arc");
        Check(f.Native.QuestBossWave2BTargetPriority(f.NativeViewer, f.Native.Actors[1u].Actor) == -2,
            "LunarRavana DirectionalParry forbids attacking shielded side");

        // Move to back -> unshielded
        f.Change(100u, a => a with { Position = f.Center + new Vector3(0f, 0f, -5f) });
        f.Frame(0.4, compare: false);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Attack target from unshielded side!"),
            "LunarRavana unshielded side clears hint");
        f.Change(1u, a => a with { Statuses = [] });
        f.Frame(0.5, compare: false);
        Check(!f.Native.QuestBossWave2BArcs().Any(), "LunarRavana DirectionalParry clears on status lose");

        // Invincibility SID 325 -> -3 priority + Explosion cross
        f.Change(1u, a => a with { Statuses = [new(325u, 0, 0, START.AddSeconds(10.6)) { SlotIndex = 0 }] });
        f.Frame(0.6, compare: false);
        Check(f.Native.QuestBossWave2BTargetPriority(f.NativeViewer, f.Native.Actors[1u].Actor) == -3,
            "LunarRavana SID 325 priority invincible -3");
        f.Change(20u, a => a with { Cast = W2BSpell(f, 24046u, 0.7, 5.0f, rot: 0f, point: f.Center) });
        f.Frame(0.8, compare: false);

        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        f.Frame(1.0, compare: false);
        Check(!f.Native.Active && f.Native.Completed, "LunarRavana completes cleanly");
    }

    private static void QuestBossWave2BGuidanceSystemTest()
    {
        using var f = W2BFixture(QuestBossWave2BCatalog.GuidanceSystem, 740, primaryHitbox: 4.025f);
        W2BFrame(f, 0);
        f.Change(20u, a => a with { Cast = W2BSpell(f, 21492u, 0.2, 2.5f, point: f.Center + new Vector3(5f, 0f, 5f)) });
        W2BFrame(f, 0.3);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "AerialBombardment") == 1,
            "GuidanceSystem AerialBombardment active");
        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        W2BFrame(f, 0.5);
        Check(!f.Native.Active && f.Native.Completed, "GuidanceSystem completes cleanly");
    }

    private static void QuestBossWave2BSapphireWeaponTest()
    {
        using var f = W2BFixture(QuestBossWave2BCatalog.TheSapphireWeapon, 741, primaryHitbox: 19.4f);
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x2DFBu, f.Center + new Vector3(10f, 0f, 0f))); // RegulasImage
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x2DFCu, f.Center + new Vector3(-15f, 0f, 0f))); // MagitekTurret
        f.Actors.Add(Cll1Fixture.Actor(23u, 0x2DFDu, f.Center + new Vector3(0f, 0f, 15f))); // CeruleumServant
        W2BFrame(f, 0);
        Check(f.Native.QuestBossWave2BTargetPriority(f.NativeViewer, f.Native.Actors[1u].Actor) == 1,
            "TheSapphireWeapon default target priority 1");
        Check(f.Native.QuestBossWave2BDrawEnemies().Count() == 3,
            "TheSapphireWeapon draws Primary + MagitekTurret + CeruleumServant");

        // Invincibility SID 775 -> -3
        W2BStatus(f, 0.1, 1u, 775u, 0, 10d, true);
        Check(f.Native.QuestBossWave2BTargetPriority(f.NativeViewer, f.Native.Actors[1u].Actor) == -3,
            "TheSapphireWeapon SID 775 priority -3");
        W2BStatus(f, 0.2, 1u, 775u, 0, 0d, false);

        // TailSwing gated by MagitekSpread
        f.Change(21u, a => a with { Cast = W2BSpell(f, 20336u, 0.3, 5.0f, rot: 0f, point: f.Center + new Vector3(10f, 0f, 0f)) });
        f.Change(1u, a => a with { Cast = W2BSpell(f, 20326u, 0.3, 4.0f, point: f.Center) });
        W2BFrame(f, 0.4);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "TailSwing"),
            "TheSapphireWeapon TailSwing hidden while MagitekSpread active");
        f.Change(21u, a => a with { Cast = null });
        W2BFrame(f, 0.5);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "TailSwing") == 1,
            "TheSapphireWeapon TailSwing shown after MagitekSpread finishes");

        // TimedCastHints (FloodRay + SelfDestruct) + OptimizedUltima + PlasmaShot
        f.Change(1u, a => a with { Cast = W2BSpell(f, 20338u, 0.6, 115.0f) });
        f.Change(22u, a => a with { Cast = W2BSpell(f, 21489u, 0.6, 30.0f) });
        f.Change(20u, a => a with { Cast = W2BSpell(f, 20342u, 0.6, 6.0f) });
        f.Change(23u, a => a with { Cast = W2BSpell(f, 20340u, 0.6, 6.0f, target: 100u) });
        W2BFrame(f, 0.8);
        var globals = f.Native.GlobalHints().ToArray();
        Check(globals.Any(g => g.StartsWith("Enrage ", StringComparison.Ordinal))
            && globals.Any(g => g.StartsWith("Turrets are enraging! ", StringComparison.Ordinal))
            && globals.Contains("Raidwide") && globals.Contains("Tankbuster"),
            "TheSapphireWeapon TimedCastHints + Raidwide + Tankbuster global hints");

        // Donut + Siderays + SapphireRay + PlasmaCannon
        f.Change(1u, a => a with { Cast = W2BSpell(f, 20325u, 1.0, 4.0f, point: f.Center) });
        f.Change(20u, a => a with { Cast = W2BSpell(f, 21021u, 1.0, 8.0f, rot: 0f, point: f.Center) });
        f.Change(22u, a => a with { Cast = W2BSpell(f, 20332u, 1.0, 3.0f, rot: 0.5f, point: f.Center + new Vector3(-15f, 0f, 0f)) });
        f.Change(23u, a => a with { Cast = W2BSpell(f, 20339u, 1.0, 2.5f, rot: 1.0f, point: f.Center + new Vector3(0f, 0f, 15f)) });
        W2BFrame(f, 1.1);

        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0, Cast = null });
        W2BFrame(f, 1.3);
        Check(!f.Native.Active && f.Native.Completed, "TheSapphireWeapon completes cleanly");
    }
}
