using System.Numerics;
using BossMod;
using BossMod.Dawntrail.Chaotic.Ch01CloudOfDarkness;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunChaoticCloudOfDarkness(Action<string, Action> run)
    {
        run("ChaoticCloudOfDarkness Lumina CFC BNpcName Action ExtraCastTime and arena grid parity", ChaoticCloudOfDarknessClient);
        run("ChaoticCloudOfDarkness Ch01 Fork1 Subphase2 36 components full parity", ChaoticCloudOfDarknessFork1FullTest);
        run("ChaoticCloudOfDarkness Ch01 Fork2 RapidSequence 24-slot wild charge parity", ChaoticCloudOfDarknessFork2WildChargeTest);
        run("ChaoticCloudOfDarkness Ch01 cold activation wipe reset and death completion", ChaoticCloudOfDarknessColdAndResetTest);
    }

    private static CastrumFixture Ch01Fixture(bool combat = true, int count = 24)
    {
        var f = new CastrumFixture(combat, alliance: DawntrailChaoticCatalog.Ch01CloudOfDarkness)
        {
            ContentFinderOverride = 1010,
        };
        f.Change(1, a => a with { HitboxRadius = 23f });

        // Replace default 8-man party with 24-man alliance across 3 alliances (0..7, 8..15, 16..23)
        f.Actors.RemoveAll(a => a.Id >= 100 && a.Id < 200);
        f.Party.Clear();
        for (var i = 0; i < count; ++i)
        {
            var id = (ulong)(100 + i);
            uint job = (i % 8) switch
            {
                0 => 19u, // PLD (Tank)
                1 => 24u, // WHM (Healer)
                2 => 20u, // MNK (Melee)
                3 => 41u, // VPR (Melee)
                4 => 23u, // BRD (Ranged)
                5 => 42u, // PCT (Ranged)
                6 => 25u, // BLM (Ranged)
                _ => 36u, // BLU (Ranged/Limited)
            };
            var angle = i * (2f * MathF.PI / count);
            var pos = f.Center + new Vector3(12f * MathF.Sin(angle), 0f, 12f * MathF.Cos(angle));
            var actor = Cll1Fixture.Actor(id, 0, pos) with
            {
                Kind = 1,
                SubKind = 4,
                HitboxRadius = 0.5f,
                ClassJob = job,
            };
            f.Actors.Add(actor);
            f.Party.Add(new(i, $"P{i}", id));
        }
        return f;
    }

    private static ReplayCast Ch01Spell(uint action, double at, float total, Vector3? origin = null, float rot = 0f, ulong target = 0)
        => new(action, target, origin ?? DawntrailChaoticCatalog.DefaultCenter, rot,
            START.AddSeconds(at), START.AddSeconds(at + total), false, false)
        {
            IsSpell = true,
            TotalTime = total,
        };

    private static ReplayCast Ch01RawSpell(uint action, double at, float total, Vector3? origin = null, float rot = 0f, ulong target = 0)
        => new(action, target, origin ?? DawntrailChaoticCatalog.DefaultCenter, rot,
            START.AddSeconds(at), START.AddSeconds(at + total), false, false)
        {
            IsSpell = false,
            TotalTime = total,
        };

    private static void Ch01Icon(CastrumFixture f, double at, ulong actorId, IconID icon)
        => f.Frame(at, packet: new MechanicEventIcon((uint)icon, actorId, actorId),
            native: () => f.Region.Icon(actorId, (uint)icon, actorId));

    private static void Ch01Map(CastrumFixture f, double at, byte index, uint state)
        => f.Frame(at, packet: new MechanicEventMapEffect(index, state),
            native: () => f.Region.MapEffect(index, state));

    private static void Ch01Director(CastrumFixture f, double at, uint command, uint param1 = 0, bool compare = true)
        => f.Frame(at, compare: compare, packet: new MechanicEventDirectorUpdate(0, command, param1, 0, 0, 0),
            native: () => f.Region.Director(command, param1));

    private static void Ch01EffectSync(CastrumFixture f, double at, uint aid, ulong source, ulong target, Vector3 pos)
    {
        f.Frame(at, compare: false,
            packet: new MechanicEventActionEffect(source, 1, aid, target, (uint)at, pos, 0, 0, 0, []),
            native: () => f.Region.Effect(source, aid, target, pos, (uint)at));
        f.Frame(at + 0.05);
    }

    private static void ChaoticCloudOfDarknessClient()
    {
        Initialize();

        var cfc1010 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1010);
        Check(cfc1010.HasValue && cfc1010.Value.TerritoryType.RowId == 1241u,
            $"Lumina CFC 1010 -> T{cfc1010?.TerritoryType.RowId} (expected 1241)");
        var bnpc = Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13624);
        Check(bnpc.HasValue && bnpc.Value.Singular.ToString() == "暗黑之云",
            $"Lumina BNpcName 13624 = '{bnpc?.Singular}'");

        var extraMismatches = new List<string>();
        foreach (var aid in Enum.GetValues<AID>().Select(a => (uint)a)
            .Concat(DawntrailChaoticCatalog.Ch01CloudOfDarkness.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"Ch01 Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (MathF.Abs(DawntrailChaoticCatalog.ExtraCastTime(aid) * 10f - extra) >= 0.01f)
                extraMismatches.Add($"{aid}:{extra}");
        }
        Check(extraMismatches.Count == 0, $"Ch01 ExtraCastTime mismatches: {string.Join(",", extraMismatches)}");

        using var f = Ch01Fixture();
        f.Frame(0);
        CheckBoundsGrid("Default");

        Ch01Map(f, 1, 0x00, 0x00200010u);
        Ch01Director(f, 2, 0x8000000Du, 0x40000000u);
        CheckBoundsGrid("Phase1Diamond");

        Ch01Director(f, 3, 0x8000000Du, 0x10000000u);
        CheckBoundsGrid("DefaultReturn");

        Ch01Map(f, 4, 0x00, 0x00020001u);
        Ch01Director(f, 5, 0x8000000Du, 0x20000000u);
        CheckBoundsGrid("Phase2WD");

        Ch01Map(f, 6, 0x02, 0x00020001u);
        CheckBoundsGrid("Phase2ND");

        Ch01Map(f, 7, 0x02, 0x00080004u);
        CheckBoundsGrid("Phase2WDRestore");

        void CheckBoundsGrid(string label)
        {
            for (var x = 60f; x <= 140f; x += 2.13f)
                for (var z = 58f; z <= 142f; z += 2.17f)
                    Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"Ch01 {label} InBounds mismatch at ({x:F2},{z:F2})");
        }
    }

    private static void ChaoticCloudOfDarknessFork1FullTest()
    {
        using var f = Ch01Fixture();
        f.Frame(0);

        // Two opening Blade of Darkness (L donut sector, C center cone)
        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.BladeOfDarknessL, 6.2, 7.0f) });
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.BladeOfDarknessLAOE, 6.2, 7.7f, new(100, 0, 65), 0f) });
        f.Frame(6.2);
        f.Frame(10.0);
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(13.9);

        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.BladeOfDarknessC, 18.3, 7.0f) });
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.BladeOfDarknessCAOE, 18.3, 7.7f, new(100, 0, 65), 0f) });
        f.Frame(18.3);
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(26.0);

        // Deluge of Darkness 1 + P1 arena transition
        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.DelugeOfDarkness1, 30.5, 8.0f) });
        f.Frame(30.5);
        Ch01Map(f, 32.0, 0x00, 0x00200010u);
        f.Change(1, a => a with { Cast = null });
        f.Frame(38.5);
        Ch01Director(f, 39.0, 0x8000000Du, 0x40000000u);

        // Put viewer inside diamond safely
        f.Change(100, a => a with { Position = new(96f, 0f, 80f), Rotation = 0.2f });

        // GrimEmbrace Forward + Backward (2 waves) + DeadlyEmbrace status
        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.GrimEmbraceForward, 47.7, 5.0f) });
        f.Change(100, a => a with { Tethers = [new((ushort)(uint)TetherID.GrimEmbraceForward, 1)], Statuses = [new((uint)SID.DeadlyEmbrace, 0, 1, START.AddSeconds(56)) { SlotIndex = 0 }] });
        f.Change(101, a => a with { Tethers = [new((ushort)(uint)TetherID.GrimEmbraceBackward, 1)], Statuses = [new((uint)SID.DeadlyEmbrace, 0, 1, START.AddSeconds(55)) { SlotIndex = 0 }] });
        f.Frame(47.7);
        f.Frame(50.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(52.7);
        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.GrimEmbraceBackward, 55.8, 5.0f) });
        f.Frame(55.8);
        f.Change(1, a => a with { Cast = null });
        f.Change(100, a => a with { Tethers = [], Statuses = [] });
        f.Change(101, a => a with { Tethers = [], Statuses = [] });
        f.Frame(60.8);

        // GrimEmbraceAOE helper + RazingVolleyParticleBeam start
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.GrimEmbraceAOE, 61.5, 1.0f, new(98f, 0f, 82f), 0f) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x4623, new(75, 0, 80)) with { Cast = Ch01Spell((uint)AID.RazingVolleyParticleBeam, 64.8, 8.0f, new(75, 0, 80), 1.57f) });
        f.Frame(64.8);
        f.Change(20, a => a with { Cast = null });
        f.Frame(66.0);

        // ConditionFork -> True -> Fork1 via AID.Flare (40536) + RazingVolley waves 1..4
        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.Flare, 70.0, 4.0f) });
        f.Frame(70.0);
        f.EffectAt(72.8, (uint)AID.RazingVolleyParticleBeam, 21, 0, new(75, 0, 80));
        f.EffectAt(73.9, (uint)AID.RazingVolleyParticleBeam, 21, 0, new(75, 0, 80));
        f.Change(1, a => a with { Cast = null });
        f.Frame(74.0);

        // Flare icons -> spreads -> RazingVolley waves 3..4 -> UnholyDarkness stacks
        Ch01Icon(f, 75.0, 100, IconID.Flare);
        Ch01Icon(f, 75.1, 108, IconID.Flare);
        f.EffectAt(75.9, (uint)AID.RazingVolleyParticleBeam, 21, 0, new(75, 0, 80));
        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.UnholyDarkness, 76.2, 5.0f) });
        f.Frame(76.2);
        f.EffectAt(77.5, (uint)AID.RazingVolleyParticleBeam, 21, 0, new(75, 0, 80));
        f.Change(21, a => a with { Cast = null });
        f.Change(1, a => a with { Cast = null });
        f.Frame(81.2);
        Ch01Icon(f, 81.9, 101, IconID.UnholyDarkness);
        f.Frame(83.1, compare: false,
            packet: new MechanicEventActionEffect(20, 1, (uint)AID.FlareAOE, 100, 83u, new(96, 0, 80), 0, 0, 0, []),
            native: () => f.Region.Effect(20, (uint)AID.FlareAOE, 100, new(96, 0, 80), 83u));
        f.Frame(83.15);
        f.EffectAt(83.2, (uint)AID.UnholyDarknessAOE, 20, 101, new(112, 0, 100));

        // BladeOfDarkness -> Endeath -> Break -> BladeOfDarkness resolve
        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.BladeOfDarknessR, 88.0, 7.0f) });
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.BladeOfDarknessRAOE, 88.0, 7.7f, new(100, 0, 65), 0f) });
        f.Frame(88.0);
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(95.7);

        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.Endeath, 97.1, 5.0f) });
        f.Frame(97.1);
        f.Change(1, a => a with { Cast = null });
        f.Frame(102.1);

        // BreakBoss + BreakEye
        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.BreakBoss, 115.3, 5.0f, new(100, 0, 65)) });
        f.Actors.Add(Cll1Fixture.Actor(22, (uint)OID.SinisterEye, new(115, 0, 80)) with { Cast = Ch01RawSpell((uint)AID.BreakEye, 116.0, 3.0f, new(115, 0, 80)) });
        f.Change(100, a => a with { Rotation = 0f });
        f.Frame(116.0);
        f.Change(1, a => a with { Cast = null });
        f.Change(22, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.BreakBossAOE, 120.3, 6.0f, new(100, 0, 65)) });
        f.Actors.Add(Cll1Fixture.Actor(23, 0x233C, new(115, 0, 80)) with { Cast = Ch01Spell((uint)AID.BreakEyeAOE, 120.3, 4.0f, new(115, 0, 80)) });
        f.Frame(120.4);
        f.Change(20, a => a with { Cast = null });
        f.Change(23, a => a with { Cast = null });
        f.Frame(121.4);

        // BladeOfDarkness -> triggers delayed Endeath attract & EndeathAOE
        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.BladeOfDarknessC, 125.4, 7.0f) });
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.BladeOfDarknessCAOE, 125.4, 7.7f, new(100, 0, 65)) });
        f.Frame(125.4);
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(133.1);
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.EndeathVortex, 133.2, 1.0f, DawntrailChaoticCatalog.Phase1BoundsCenter) });
        f.Actors.Add(Cll1Fixture.Actor(24, 0x233C, DawntrailChaoticCatalog.Phase1BoundsCenter) with { Cast = Ch01Spell((uint)AID.EndeathAOE1, 133.2, 3.0f, DawntrailChaoticCatalog.Phase1BoundsCenter) });
        f.Frame(133.5);
        f.Change(20, a => a with { Cast = null });
        f.Frame(135.3);
        f.Change(24, a => a with { Cast = null });
        f.Actors.Add(Cll1Fixture.Actor(25, (uint)OID.BallOfNaught, DawntrailChaoticCatalog.Phase1BoundsCenter) with { Cast = Ch01Spell((uint)AID.EndeathAOE2, 136.2, 5.0f, DawntrailChaoticCatalog.Phase1BoundsCenter) });
        f.Frame(136.2);
        f.Change(25, a => a with { Cast = null });
        f.Frame(138.0);

        // RazingVolley -> Aero -> FloodOfDarkness1
        f.Change(21, a => a with { Cast = Ch01Spell((uint)AID.RazingVolleyParticleBeam, 142.2, 8.0f, new(75, 0, 80), 1.57f) });
        f.Frame(142.2);
        f.EffectAt(150.2, (uint)AID.RazingVolleyParticleBeam, 21, 0, new(75, 0, 80));
        f.Change(21, a => a with { Cast = null });
        f.Frame(150.5);

        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.Aero, 162.5, 5.6f) });
        f.Frame(162.5);
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.AeroKnockback, 168.1, 2.0f) });
        f.Frame(168.1);
        f.Change(20, a => a with { Cast = null });
        f.Frame(169.0);

        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.FloodOfDarkness1, 177.0, 7.0f) });
        f.Frame(177.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(184.0);
        Ch01Director(f, 184.5, 0x8000000Du, 0x10000000u);

        // Deluge of Darkness 2 -> Phase 2 platform & adds
        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.DelugeOfDarkness2, 190.1, 8.0f) });
        f.Frame(190.1);
        Ch01Map(f, 192.0, 0x00, 0x00020001u);
        f.Change(1, a => a with { Cast = null });
        f.Frame(198.1);
        Ch01Director(f, 199.0, 0x8000000Du, 0x20000000u);

        var shadowW = Cll1Fixture.Actor(30, (uint)OID.StygianShadow, new(68f, 0f, 100f));
        var shadowE = Cll1Fixture.Actor(31, (uint)OID.StygianShadow, new(132f, 0f, 100f));
        var atomosW = Cll1Fixture.Actor(32, (uint)OID.Atomos, new(64f, 0f, 100f));
        f.Actors.AddRange([shadowW, shadowE, atomosW]);
        f.Change(100, a => a with { Position = new(73f, 0f, 100f), Statuses = [new((uint)SID.OuterDarkness, 0, 1, START.AddSeconds(300)) { SlotIndex = 0 }] });
        f.Change(108, a => a with { Position = new(85f, 0f, 85f), Statuses = [new((uint)SID.InnerDarkness, 0, 1, START.AddSeconds(300)) { SlotIndex = 0 }] });
        f.Frame(202.3);

        var innerViewer = f.Native.Actors[108];
        var rangedViewer = f.Native.Actors[104];
        Check(f.Native.Ch01TargetPriority(f.NativeViewer, atomosW) == null, "Outer Melee/Tank Atomos prio == null");
        Check(f.Native.Ch01TargetPriority(rangedViewer, atomosW) == 5, "Outer Ranged Atomos prio == 5");
        Check(f.Native.Ch01TargetPriority(f.NativeViewer, f.Actors[0]) == -100, "Outer player Boss invincible == -100");
        Check(f.Native.Ch01TargetPriority(innerViewer, shadowW) == -100 && f.Native.Ch01TargetPriority(innerViewer, atomosW) == -100, "Inner player adds invincible == -100");

        Ch01Map(f, 203.0, 0x03, 0x00800040u);
        f.Change(100, a => a with { Position = new(79f, 0f, 85f) });
        f.Frame(203.1);

        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.DarkDominion, 211.6, 5.0f) });
        f.Frame(211.6);
        f.Change(1, a => a with { Cast = null });
        f.Frame(216.6);
        Ch01Map(f, 217.6, 0x02, 0x00020001u);

        // ThirdArtOfDarkness + ParticleConcentration
        Ch01Icon(f, 220.6, 30, IconID.ThirdArtOfDarknessLeft);
        Ch01Icon(f, 220.65, 30, IconID.ThirdArtOfDarknessSpread);
        Ch01Icon(f, 220.68, 30, IconID.ThirdArtOfDarknessRight);
        Ch01Icon(f, 220.7, 31, IconID.ThirdArtOfDarknessStack);
        Ch01Icon(f, 220.73, 31, IconID.ThirdArtOfDarknessLeft);
        Ch01Icon(f, 220.76, 31, IconID.ThirdArtOfDarknessRight);
        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.ParticleConcentration, 222.7, 6.0f) });
        f.Frame(222.7);
        f.Change(1, a => a with { Cast = null });
        f.Frame(228.7);
        Ch01Map(f, 229.0, 0x1F, 0x00020001u);
        Ch01Map(f, 229.1, 0x3F, 0x00020001u);
        f.EffectAt(230.2, (uint)AID.ArtOfDarknessAOEL, 30, 0, shadowW.Position);
        f.EffectAt(230.25, (uint)AID.MultiProngedParticleBeamAOE, 31, 0, shadowE.Position);
        f.EffectAt(233.2, (uint)AID.HyperFocusedParticleBeamAOE, 30, 0, shadowW.Position);
        f.EffectAt(233.25, (uint)AID.ArtOfDarknessAOEL, 31, 0, shadowE.Position);
        f.Frame(236.2, compare: false,
            packet: new MechanicEventActionEffect(30, 1, (uint)AID.ArtOfDarknessAOER, 0, 236u, shadowW.Position, 0, 0, 0, []),
            native: () => f.Region.Effect(30, (uint)AID.ArtOfDarknessAOER, 0, shadowW.Position, 236u));
        f.EffectAt(236.25, (uint)AID.ArtOfDarknessAOER, 31, 0, shadowE.Position);
        f.Frame(236.5);
        f.EffectAt(239.0, (uint)AID.ParticleBeam1, 20, 0, new(91, 0, 85));
        f.Frame(239.1, compare: false,
            packet: new MechanicEventActionEffect(20, 1, (uint)AID.ParticleBeam3, 0, 239u, new(73.5f, 0, 95.5f), 0, 0, 0, []),
            native: () => f.Region.Effect(20, (uint)AID.ParticleBeam3, 0, new(73.5f, 0, 95.5f), 239u));
        f.Frame(239.15);

        // GhastlyGloomCross -> CurseOfDarkness -> EvilSeed -> ThornyVine -> FloodAdd -> ChaosCondensed
        Ch01Map(f, 240.0, 0x02, 0x00080004u);
        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.GhastlyGloomCross, 251.4, 7.8f) });
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.GhastlyGloomCrossAOE, 251.4, 8.5f) });
        f.Frame(251.4);
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(259.9);
        f.Frame(259.95, compare: false,
            packet: new MechanicEventActionEffect(20, 1, (uint)AID.GhastlyGloomCrossAOE, 0, 259u, f.Center, 0, 0, 0, []),
            native: () => f.Region.Effect(20, (uint)AID.GhastlyGloomCrossAOE, 0, f.Center, 259u));
        f.Frame(260.0);

        f.Frame(268.2, compare: false,
            packet: new MechanicEventActionEffect(20, 1, (uint)AID.CurseOfDarknessAOE, 0, 268u, f.Center, 0, 0, 0, []),
            native: () => f.Region.Effect(20, (uint)AID.CurseOfDarknessAOE, 0, f.Center, 268u));
        f.Change(100, a => a with { Statuses = [new((uint)SID.CurseOfDarkness, 0, 1, START.AddSeconds(274)) { SlotIndex = 1 }] });
        f.Frame(268.5);
        f.Change(100, a => a with { Statuses = [] });

        f.Frame(278.5, compare: false,
            packet: new MechanicEventIcon((uint)IconID.EvilSeed, 100, 100),
            native: () => f.Region.Icon(100, (uint)IconID.EvilSeed, 100));
        f.Frame(278.55);
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.EvilSeedAOE, 286.6, 5.0f, new(85, 0, 85)) });
        f.Actors.Add(Cll1Fixture.Actor(35, (uint)OID.EvilSeed, new(85, 0, 85)));
        f.Frame(286.6);
        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.GhastlyGloomDonut, 289.4, 7.8f) });
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.GhastlyGloomDonutAOE, 289.4, 8.5f) });
        f.Frame(289.4);
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(297.9);
        f.Frame(297.95, compare: false,
            packet: new MechanicEventActionEffect(20, 1, (uint)AID.GhastlyGloomDonutAOE, 0, 297u, f.Center, 0, 0, 0, []),
            native: () => f.Region.Effect(20, (uint)AID.GhastlyGloomDonutAOE, 0, f.Center, 297u));
        f.Frame(298.0);

        Ch01Icon(f, 311.9, 100, IconID.ThornyVineBait);
        f.Change(100, a => a with { Tethers = [new((ushort)(uint)TetherID.ThornyVine, 101)] });
        f.Frame(314.9);
        f.Change(30, a => a with { Cast = Ch01Spell((uint)AID.FloodOfDarknessAdd, 317.1, 6.0f) });
        f.Frame(317.1);
        Check(f.Native.InterruptTargets.Any(x => x.Actor.Id == 30), "FloodOfDarknessAdd InterruptTargets includes StygianShadow 30");
        f.Change(30, a => a with { Cast = null });
        f.Frame(323.1);

        f.Change(100, a => a with { Tethers = [] });
        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.ChaosCondensedParticleBeam, 331.2, 8.0f) });
        f.Frame(331.2);
        f.Change(1, a => a with { Cast = null });
        f.Frame(339.2);
        Ch01EffectSync(f, 340.0, (uint)AID.ChaosCondensedParticleBeamAOE1, 20, 0, f.Center);

        // ActivePivot + Phaser -> Excruciate -> LoomingChaos -> Curse -> Concentration/Phaser -> DarkDominion -> Feint/ThirdArt -> Ghastly -> Diffusive -> FloodAdd -> Flood2 -> Kill
        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.ActivePivotParticleBeamCW, 344.5, 14.0f, f.Center, 0f) });
        f.Change(30, a => a with { Cast = Ch01Spell((uint)AID.Phaser, 345.3, 8.0f, shadowW.Position) });
        f.Frame(345.3);
        f.Change(30, a => a with { Cast = null });
        f.Frame(353.3);
        f.EffectAt(353.35, (uint)AID.Phaser, 30, 0, shadowW.Position);
        for (var p = 0; p < 5; ++p)
        {
            f.Change(30, a => a with { Cast = Ch01Spell((uint)AID.Phaser, 353.5 + p * 0.1, 0.05f, shadowW.Position) });
            f.Frame(353.5 + p * 0.1);
            f.Change(30, a => a with { Cast = null });
            if (p == 4)
                Ch01EffectSync(f, 353.56 + p * 0.1, (uint)AID.Phaser, 30, 0, shadowW.Position);
            else
                f.EffectAt(353.56 + p * 0.1, (uint)AID.Phaser, 30, 0, shadowW.Position);
        }
        f.Change(1, a => a with { Cast = null });
        f.Frame(358.5);
        for (var rotStep = 0; rotStep < 5; ++rotStep)
        {
            if (rotStep == 4)
                Ch01EffectSync(f, 359.1 + rotStep * 1.6, (uint)AID.ActivePivotParticleBeamAOE, 20, 0, f.Center);
            else
                f.EffectAt(359.1 + rotStep * 1.6, (uint)AID.ActivePivotParticleBeamAOE, 20, 0, f.Center);
        }

        f.Change(30, a => a with { Cast = Ch01Spell((uint)AID.Excruciate, 366.2, 5.0f, shadowW.Position, 0f, 100) });
        f.Frame(366.2);
        f.Change(30, a => a with { Cast = null });
        f.Frame(371.2);
        Ch01EffectSync(f, 371.25, (uint)AID.Excruciate, 30, 100, shadowW.Position);

        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.LoomingChaosBoss, 377.4, 7.0f) });
        f.Frame(377.4);
        f.Change(1, a => a with { Cast = null });
        f.Frame(384.4);
        Ch01EffectSync(f, 385.1, (uint)AID.LoomingChaosAOE, 20, 0, f.Center);

        Ch01EffectSync(f, 397.0, (uint)AID.CurseOfDarknessAOE, 20, 0, f.Center);
        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.ParticleConcentration, 401.2, 6.0f) });
        f.Change(30, a => a with { Cast = Ch01Spell((uint)AID.Phaser, 402.2, 8.0f, shadowW.Position) });
        f.Frame(402.2);
        f.Change(1, a => a with { Cast = null });
        f.Change(30, a => a with { Cast = null });
        f.Frame(408.2);
        f.EffectAt(408.25, (uint)AID.Phaser, 30, 0, shadowW.Position);
        for (var p = 0; p < 5; ++p)
        {
            f.Change(30, a => a with { Cast = Ch01Spell((uint)AID.Phaser, 408.4 + p * 0.1, 0.05f, shadowW.Position) });
            f.Frame(408.4 + p * 0.1);
            f.Change(30, a => a with { Cast = null });
            if (p == 4)
                Ch01EffectSync(f, 408.46 + p * 0.1, (uint)AID.Phaser, 30, 0, shadowW.Position);
            else
                f.EffectAt(408.46 + p * 0.1, (uint)AID.Phaser, 30, 0, shadowW.Position);
        }
        Ch01Map(f, 409.5, 0x1F, 0x00020001u);
        Ch01EffectSync(f, 416.0, (uint)AID.ParticleBeam1, 20, 0, new(91, 0, 85));

        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.DarkDominion, 417.0, 5.0f) });
        f.Frame(417.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(422.0);

        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.FeintParticleBeam, 425.1, 6.0f) });
        f.Frame(425.1);
        Ch01Icon(f, 429.0, 100, IconID.FeintParticleBeam);
        Ch01Icon(f, 430.0, 30, IconID.ThirdArtOfDarknessRight);
        Ch01Icon(f, 430.1, 31, IconID.ThirdArtOfDarknessLeft);
        f.Change(1, a => a with { Cast = null });
        f.Frame(431.1);
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.FeintParticleBeamAOEFirst, 432.2, 4.0f, new(81, 0, 85)) });
        f.Frame(432.2);
        f.Change(20, a => a with { Cast = null });
        f.EffectAt(436.2, (uint)AID.FeintParticleBeamAOEFirst, 20, 100, new(81, 0, 85));
        f.EffectAt(436.6, (uint)AID.FeintParticleBeamAOERest, 20, 100, new(80, 0, 85));
        f.EffectAt(439.2, (uint)AID.ArtOfDarknessAOER, 30, 0, shadowW.Position);
        f.EffectAt(439.25, (uint)AID.ArtOfDarknessAOEL, 31, 0, shadowE.Position);
        f.Frame(439.3);
        Ch01Icon(f, 439.4, 30, IconID.ThirdArtOfDarknessLeft);
        Ch01Icon(f, 439.45, 31, IconID.ThirdArtOfDarknessRight);
        Ch01EffectSync(f, 442.2, (uint)AID.ArtOfDarknessAOEL, 30, 0, shadowW.Position);
        f.EffectAt(442.26, (uint)AID.ArtOfDarknessAOER, 31, 0, shadowE.Position);
        f.Frame(442.35);
        Ch01Icon(f, 442.4, 30, IconID.ThirdArtOfDarknessLeft);
        Ch01Icon(f, 442.45, 31, IconID.ThirdArtOfDarknessRight);
        Ch01EffectSync(f, 445.2, (uint)AID.ArtOfDarknessAOEL, 30, 0, shadowW.Position);
        f.EffectAt(445.26, (uint)AID.ArtOfDarknessAOER, 31, 0, shadowE.Position);

        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.GhastlyGloomDonut, 456.6, 7.8f) });
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.GhastlyGloomDonutAOE, 456.6, 8.5f) });
        f.Frame(456.6);
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(465.1);
        Ch01EffectSync(f, 465.15, (uint)AID.GhastlyGloomDonutAOE, 20, 0, f.Center);

        f.Change(30, a => a with { Cast = Ch01Spell((uint)AID.Phaser, 468.4, 8.0f, shadowW.Position) });
        f.Frame(468.4);
        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.DiffusiveForceParticleBeam, 475.9, 8.0f) });
        f.Frame(475.9);
        f.Change(30, a => a with { Cast = null });
        f.Frame(476.5);
        f.EffectAt(476.55, (uint)AID.Phaser, 30, 0, shadowW.Position);
        for (var p = 0; p < 5; ++p)
        {
            f.Change(30, a => a with { Cast = Ch01Spell((uint)AID.Phaser, 476.7 + p * 0.1, 0.05f, shadowW.Position) });
            f.Frame(476.7 + p * 0.1);
            f.Change(30, a => a with { Cast = null });
            if (p == 4)
                Ch01EffectSync(f, 476.76 + p * 0.1, (uint)AID.Phaser, 30, 0, shadowW.Position);
            else
                f.EffectAt(476.76 + p * 0.1, (uint)AID.Phaser, 30, 0, shadowW.Position);
        }
        f.Change(1, a => a with { Cast = null });
        f.Frame(483.9);
        Ch01EffectSync(f, 484.7, (uint)AID.DiffusiveForceParticleBeamAOE1, 20, 100, f.Actors.First(a => a.Id == 100).Position);

        f.Change(30, a => a with { Cast = Ch01Spell((uint)AID.FloodOfDarknessAdd, 487.6, 6.0f) });
        f.Frame(487.6);
        f.Change(30, a => a with { Cast = null });
        f.Frame(493.6);

        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.FloodOfDarkness2, 502.2, 7.0f) });
        f.Frame(502.2);
        f.Change(1, a => a with { Cast = null });
        f.Frame(509.2);
        Ch01Director(f, 509.5, 0x8000000Du, 0x10000000u);

        f.Change(1, a => a with { Dead = true, Targetable = false });
        f.Frame(511.0);
        Check(!f.Native.Active && f.Native.Completed, "Ch01 Fork1 completed cleanly on Primary death");
    }

    private static void ChaoticCloudOfDarknessFork2WildChargeTest()
    {
        using var f = Ch01Fixture();
        f.Frame(0);

        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.BladeOfDarknessL, 6.2, 7.0f) });
        f.Frame(6.2);
        f.Change(1, a => a with { Cast = null });
        f.Frame(13.9);

        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.BladeOfDarknessC, 18.3, 7.0f) });
        f.Frame(18.3);
        f.Change(1, a => a with { Cast = null });
        f.Frame(26.0);

        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.DelugeOfDarkness1, 30.5, 8.0f) });
        f.Frame(30.5);
        f.Change(1, a => a with { Cast = null });
        f.Frame(38.5);

        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.GrimEmbraceForward, 47.7, 5.0f) });
        f.Frame(47.7);
        f.Change(1, a => a with { Cast = null });
        f.Frame(52.7);
        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.GrimEmbraceBackward, 55.8, 5.0f) });
        f.Frame(55.8);
        f.Change(1, a => a with { Cast = null });
        f.Frame(60.8);

        f.Actors.Add(Cll1Fixture.Actor(21, 0x4623, new(75, 0, 80)) with { Cast = Ch01Spell((uint)AID.RazingVolleyParticleBeam, 64.8, 8.0f, new(75, 0, 80), 1.57f) });
        f.Frame(64.8);
        f.Frame(66.0);

        // Non-Flare cast at Fork triggers Fork2!
        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.Death, 70.0, 5.6f) });
        f.Frame(70.0);
        f.EffectAt(71.0, (uint)AID.RazingVolleyParticleBeam, 21, 0, new(75, 0, 80));
        f.Change(21, a => a with { Cast = null });
        f.Change(1, a => a with { Cast = null });
        f.Frame(75.6);
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.DeathVortex, 76.0, 2.0f, DawntrailChaoticCatalog.Phase1BoundsCenter) });
        f.Frame(76.0);
        f.Change(20, a => a with { Cast = null });
        f.Frame(78.0);

        f.Change(1, a => a with { Cast = Ch01Spell((uint)AID.Endeath, 84.0, 5.0f) });
        f.Frame(84.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(89.0);

        f.Change(1, a => a with { Cast = Ch01RawSpell((uint)AID.RapidSequenceParticleBeam, 93.1, 7.0f) });
        f.Frame(93.1);
        f.Change(100, a => a with { Position = new(106f, 0f, 100f) });
        f.Change(101, a => a with { Position = new(112f, 0f, 100f) });
        f.Frame(95.0);
        f.Change(1, a => a with { Cast = null });
        for (var hit = 0; hit < 12; ++hit)
        {
            if (hit == 9)
                Ch01EffectSync(f, 100.8 + hit * 0.5, (uint)AID.RapidSequenceParticleBeamAOE, 20, 0, f.Center);
            else
                f.EffectAt(100.8 + hit * 0.5, (uint)AID.RapidSequenceParticleBeamAOE, 20, 0, f.Center);
        }
        f.Frame(107.0);
    }

    private static void ChaoticCloudOfDarknessColdAndResetTest()
    {
        using var f = Ch01Fixture(combat: false);
        f.Change(1, a => a with { InCombat = true, Cast = Ch01RawSpell((uint)AID.BladeOfDarknessL, 0.0, 7.0f) });
        f.Change(20, a => a with { Cast = Ch01Spell((uint)AID.BladeOfDarknessLAOE, 0.0, 7.7f, new(100, 0, 65), 0f) });
        f.Frame(1.0);
        Check(f.Native.Active && f.Native.Visible(f.NativeViewer).Any(), "Ch01 cold activation mid-cast shows active AOEs");

        Ch01Director(f, 2.0, 0x40000005u, compare: false);
        Check(!f.Native.Active && !f.Native.Completed, "Ch01 Director 0x40000005u wipe resets encounter");
    }
}
