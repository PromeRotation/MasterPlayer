using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDtAllianceA35A22A23(Action<string, Action> run)
    {
        run("ShinryuParadox source standard parameters ExtraCastTime and FloorAOE", ShinryuStandardAndFloor);
        run("ShinryuParadox source AtomicTailArena StarflareTimeGroups AtomicRay and targets", ShinryuArenaStarflareAtomicRay);
        run("ShinryuParadox source Burst CosmicFlame DarkNova SuperNova Trail and completion", ShinryuBurstFlameNovaTrail);
        run("UltimaOmega source standard parameters simple AOEs and Omega enemy order", UltimaStandardAndSimpleAoes);
        run("UltimaOmega source CitadelSiege arena switch OmegaBlaster and EnergyRay", UltimaSiegeBlasterAndEnergyRay);
        run("UltimaOmega source TractorBeam SurfaceMissile and TrajectoryProjection", UltimaTractorSurfaceAndTrajectory);
        run("Kamlanaut source standard parameters ExtraCastTime and simple AOEs", KamlanautStandardAndSimpleAoes);
        run("Kamlanaut source ArenaChanges LightBlade SublimeEstoc and TranscendentUnion", KamlanautArenaAndLightBladeEstoc);
        run("Kamlanaut source ShieldBash PrincelyBlow and PrincelyBlowKB", KamlanautShieldBashAndPrincelyBlow);
    }

    private static CastrumFixture ShinryuFixture(bool combat = true)
        => new(combat, alliance: ShinryuParadoxCatalog.Definition) { ContentFinderOverride = 1117 };

    private static CastrumFixture UltimaOmegaFixture(bool combat = true)
        => new(combat, alliance: UltimaOmegaCatalog.Definition) { ContentFinderOverride = 1058 };

    private static CastrumFixture KamlanautFixture(bool combat = true)
        => new(combat, alliance: KamlanautCatalog.Definition) { ContentFinderOverride = 1058 };

    private static void AssertZonesParity(CastrumFixture f, string label, Func<Vector3, bool> inScan,
        float minX, float maxX, float minZ, float maxZ, float stepX = 2.3f, float stepZ = 2.7f)
    {
        var sourceAi = new AIHints();
        foreach (var c in f.Source!.Components)
            c.AddAIHints(0, f.Viewer, default, sourceAi);
        var nativeZones = f.Native.NavigationForHost(f.NativeViewer)
            .SelectMany(z => f.Native.ConvertNavigation(z, f.Native.Center, f.Native.SampleRadius))
            .ToArray();
        for (var x = minX; x <= maxX; x += stepX)
            for (var z = minZ; z <= maxZ; z += stepZ)
            {
                var p = new Vector3(x, 0f, z);
                if (!inScan(p))
                    continue;
                var srcForbidden = sourceAi.ForbiddenZones.Any(fz => fz.shapeDistance.Contains(new(x, z)));
                var natForbidden = nativeZones.Any(nz => nz.Contains(p));
                Check(srcForbidden == natForbidden, $"{label} zone parity {x:R},{z:R} (src={srcForbidden}, nat={natForbidden})");
            }
    }

    private static void ShinryuStandardAndFloor()
    {
        foreach (var rule in ShinryuParadoxCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Kind != BozjaRuleKind.Tower && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = ShinryuFixture(!cold);
                    BomberStart(f, 0, action, point: f.Center + new Vector3(3, 0, -4), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = f.Center + new Vector3(-4, 0, 2), Rotation = 1.1f });
                    f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        foreach (var extraAid in new uint[] { 49105, 49106, 49108, 49109, 49128, 49129, 49151, 49152, 49157, 49158 })
        {
            using var f = ShinryuFixture();
            BomberStart(f, 1, extraAid, total: 5f);
            f.Frame(15);
            BomberFinish(f, 16);
        }

        using var f2 = ShinryuFixture();
        f2.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f2.Center));
        f2.Frame(0);

        // CosmicBreath (danger=1), CosmicTail (danger=0), TwilightNebula (5352/5353)
        f2.Change(100, a => a with { Position = new(820, -900, -820) });
        BomberStart(f2, 1, 49107, actor: 21);
        f2.Change(100, a => a with { Position = new(820, 0, -820) }); f2.Frame(1.1);
        f2.Effect(2, 49107, source: 21); f2.Frame(2.1);

        BomberStart(f2, 3, 49110, actor: 21);
        f2.Change(100, a => a with { Position = new(820, -900, -820) }); f2.Frame(3.1);
        f2.Effect(4, 49110, source: 21); f2.Frame(4.1);

        SetActorStatus(f2, 5, 100, 5352, duration: 15, gain: true);
        BomberStart(f2, 5.2, 49113, actor: 1);
        f2.Effect(6, 49115, source: 21); f2.Frame(6.2);
        SetActorStatus(f2, 6.5, 100, 5353, duration: 15, gain: true);
        BomberStart(f2, 7, 49113, actor: 1);
        f2.Change(100, a => a with { Position = new(820, 0, -820) }); f2.Frame(7.2);
        f2.Effect(8, 49115, source: 21);
    }

    private static void ShinryuArenaStarflareAtomicRay()
    {
        using var f = ShinryuFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(25, 0x4D97, new(799, 0, -840)));
        f.Actors.Add(Cll1Fixture.Actor(26, 0x4DCD, new(850, 0, -820)));
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4D93, new(820, -900, -820)));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4D96, new(820, 0, -820)));
        f.Frame(0);

        void CompareArena(string label)
        {
            Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, $"{label} center");
            for (var x = 788f; x <= 852f; x += 2.3f)
                for (var z = -842f; z <= -798f; z += 2.7f)
                    Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                        $"{label} bounds {x:R},{z:R}");
        }

        CompareArena("Shinryu initial");
        f.Frame(1, packet: new MechanicEventMapEffect(0x00, 0x00200010u), native: () => f.Region.MapEffect(0x00, 0x00200010u));
        CompareArena("Shinryu hole");
        f.Frame(2, packet: new MechanicEventMapEffect(0x00, 0x02000100u), native: () => f.Region.MapEffect(0x00, 0x02000100u));
        CompareArena("Shinryu restored");

        // StarflareTimeGroups: fast vs slow > 1s apart
        StartRotated(f, 3, 49126, 21, 5f, new(820, 0, -820), rotation: 0f);
        StartRotated(f, 3.1, 49127, 25, 7f, new(820, 0, -810), rotation: MathF.PI * .5f);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "StarflareTimeGroups") == 1,
            "StarflareTimeGroups filters >1s window");
        f.Change(21, a => a with { Cast = null }); f.Change(25, a => a with { Cast = null }); f.Frame(4);

        // AtomicRay LastFrameMovement prediction (Upstream ActiveAOEs omits _aoes.Clear(), so compare distinct AOEs)
        f.Change(25, a => a with { Position = new(800, 0, -840), Rotation = MathF.PI * .5f });
        f.Frame(5.1, compare: false, packet: new MechanicEventIcon(720, 25, 25), native: () => f.Region.Icon(25, 720, 25));
        f.Change(26, a => a with { Position = new(850, 0, -820.5f), Rotation = MathF.PI });
        f.Frame(5.3, compare: false, packet: new MechanicEventIcon(720, 26, 26), native: () => f.Region.Icon(26, 720, 26));
        var atomicComp = f.Source!.Components.Single(c => c.GetType().Name == "AtomicRay");
        var srcRays = ((BossMod.Components.GenericAOEs)atomicComp).ActiveAOEs(0, f.Viewer).ToArray()
            .Select(a => a.Origin.ToVec3()).Distinct().OrderBy(p => p.X).ToArray();
        var natRays = f.Native.Visible(f.NativeViewer).Where(a => a.Cast.Rule.Component == "AtomicRay")
            .Select(a => a.Cast.Origin).OrderBy(p => p.X).ToArray();
        Check(srcRays.Length == 2 && natRays.Length == 2
            && srcRays[0] == natRays[0] && srcRays[1] == natRays[1],
            $"AtomicRay predicts both orbs distinctly (src={srcRays.Length}, nat={natRays.Length})");
        f.Change(25, a => a with { Cast = f.Spell(49165, 6, 1.5f, new(842.5f, 0, -840), 100) with { Rotation = MathF.PI * .5f } });
        f.Frame(6, compare: false);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "AtomicRay") == 1,
            "AtomicRay clears caster prediction on 49165 start");
        f.Change(26, a => a with { Cast = f.Spell(49165, 6.2, 1.5f, new(850, 0, -834), 100) with { Rotation = MathF.PI } });
        f.Frame(6.2);
        f.Change(25, a => a with { Cast = null }); f.Change(26, a => a with { Cast = null }); f.Frame(6.3);

        // Dual floor target priority & HollowKing draw
        Check(f.Native.ShinryuDrawEnemies().Select(e => e.Actor.Id).SequenceEqual([1UL, 31UL]), "Shinryu DrawEnemies order");
        Check(f.Native.ShinryuTargetPriority(f.NativeViewer, f.Native.Actors[1].Actor) == 0
            && f.Native.ShinryuTargetPriority(f.NativeViewer, f.Native.Actors[30].Actor) == -2,
            "Shinryu floor 1 priorities");
        f.Change(100, a => a with { Position = new(820, -900, -820) }); f.Frame(7);
        Check(f.Native.ShinryuTargetPriority(f.NativeViewer, f.Native.Actors[1].Actor) == -2
            && f.Native.ShinryuTargetPriority(f.NativeViewer, f.Native.Actors[30].Actor) == 0,
            "Shinryu floor 0 priorities");
    }

    private static void ShinryuBurstFlameNovaTrail()
    {
        using var f = ShinryuFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4D96, f.Center));
        f.Frame(0);

        // Burst concentric 49171 -> 49172 -> 49173
        BomberStart(f, 1, 49171, actor: 21, point: f.Center);
        f.Effect(2, 49171, source: 21); f.Frame(2.1);
        f.Effect(3, 49172, source: 21); f.Frame(3.1);
        f.Effect(4, 49173, source: 21); f.Frame(4.1);

        // CosmicFlame exaflare 49168 -> 49169
        StartRotated(f, 5, 49168, 21, 5f, f.Center, rotation: 0f);
        f.Effect(6, 49168, source: 21); f.Frame(6.1);
        f.Change(21, a => a with { Position = f.Center + new Vector3(0, 0, 8) }); f.Frame(6.2);
        f.Effect(7, 49169, source: 21); f.Frame(7.2);

        // GyreCharge delay & StayMove
        BomberStart(f, 8, 49128, actor: 1);
        f.Frame(8.2, packet: new MechanicEventIcon(682, 100, 100), native: () => f.Region.Icon(100, 682, 100));
        Check(f.Native.GlobalHints().Contains("Raidwide")
            && f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stop everything!")
            && f.Native.ShinryuSpecialMode(f.NativeViewer)?.Mode == "Pyretic",
            "GyreCharge and VortexStayMove hints/special mode");
        f.Effect(9, 49133, source: 21);
        f.Effect(9.1, 49121, source: 1); f.Frame(9.2);

        // DarkNova bait + SuperNova 3-hit stack + CelestialTrail forbidden
        f.Frame(10, packet: new MechanicEventIcon(344, 101, 101), native: () => f.Region.Icon(101, 344, 101));
        AssertZonesParity(f, "DarkNova", _ => true, 795, 845, -840, -800);
        f.Effect(11, 49136, source: 21); f.Frame(11.1);

        f.Frame(12, packet: new MechanicEventIcon(305, 101, 101), native: () => f.Region.Icon(101, 305, 101));
        for (var hit = 1; hit <= 3; ++hit)
        {
            f.Effect(12 + hit * .3, 49183, source: 21); f.Frame(12.1 + hit * .3);
        }
        Check(!f.Native.NavigationForHost(f.NativeViewer).Any(z => z.Component == "SuperNova"), "SuperNova cleared on 3rd hit");

        SetActorStatus(f, 14, 100, 2852, duration: 20, gain: true);
        BomberStart(f, 14.5, 49140, actor: 21, point: f.Center);
        Check(!f.Native.ShinryuCanSoak(f.Native.Towers.Single(), f.NativeViewer), "CelestialTrail respects HPRecoveryDown forbidden mask");

        // Completion requires Primary AND HollowKing dead
        f.Change(1, a => a with { Dead = true }); f.Frame(16);
        Check(!f.Native.Completed, "Shinryu not complete while HollowKing alive");
        f.Change(31, a => a with { Dead = true }); f.Frame(17);
        Check(f.Native.Completed, "Shinryu completes when Primary and HollowKing dead");
    }

    private static void UltimaStandardAndSimpleAoes()
    {
        foreach (var rule in UltimaOmegaCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
            {
                using var f = UltimaOmegaFixture();
                BomberStart(f, 1, action, point: f.Center + new Vector3(2, 0, -2), target: 100);
                f.Frame(10);
                BomberFinish(f, 11);
            }

        using var f2 = UltimaOmegaFixture();
        f2.Actors.Add(Cll1Fixture.Actor(2, 0x4918, f2.Center + new Vector3(4, 0, 0)));
        f2.Frame(0);
        Check(f2.Native.UltimaEnemies().Select(e => e.Actor.Id).SequenceEqual([1UL, 2UL]), "UltimaOmega enemy order");
    }

    private static void UltimaSiegeBlasterAndEnergyRay()
    {
        using var f = UltimaOmegaFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(25, 0x491A, new(755, 0, 816)));
        f.Actors.Add(Cll1Fixture.Actor(26, 0x1EBE8B, new(725, 0, 816)));
        f.Actors.Add(Cll1Fixture.Actor(27, 0x1EBE8C, new(725, 0, 784)));
        f.Frame(0);

        void CompareArena(string label, float xMin, float xMax)
        {
            for (var x = xMin; x <= xMax; x += 2.3f)
                for (var z = 774f; z <= 826f; z += 2.7f)
                    Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                        $"{label} bounds {x:R},{z:R}");
        }

        CompareArena("Ultima initial", 778, 822);
        f.Frame(1, packet: new MechanicEventMapEffect(0x19, 0x00020001u), native: () => f.Region.MapEffect(0x19, 0x00020001u));
        var siegeSourceAi = new AIHints();
        f.Source!.Components.Single(c => c.GetType().Name == "CitadelSiegeHint").AddAIHints(0, f.Viewer, default, siegeSourceAi);
        var siegeGoal = f.Native.NavigationForHost(f.NativeViewer).Single(z => z.Goal && z.Component == "CitadelSiegeHint")
            .Convert(f.Native.Center, f.Native.SampleRadius).Single();
        Check(siegeSourceAi.GoalZones.Count == 1, "CitadelSiegeHint GoalZones count");
        for (var x = 779f; x <= 785f; x += 1f)
            for (var z = 776f; z <= 824f; z += 4f)
                Check((siegeSourceAi.GoalZones[0](new(x, z)) > 0f) == siegeGoal.Contains(new(x, 0f, z)),
                    $"CitadelSiegeHint goal parity {x},{z}");
        BomberStart(f, 2, 44312, actor: 21, point: new(815, 0, 800));
        f.Frame(2.5, packet: new MechanicEventMapEffect(0x18, 0x00020001u), native: () => f.Region.MapEffect(0x18, 0x00020001u));
        CompareArena("Ultima stage 1", 778, 822);
        var siegeComp = f.Source!.Components.Single(c => c.GetType().Name == "CitadelSiege");
        f.Change(100, a => a with { Position = new(735, 0, 800) }); f.Frame(3);
        siegeComp.DrawArenaBackground(0, f.Viewer);
        f.Native.UpdateUltimaArenaForViewer(f.NativeViewer);
        CompareArena("Ultima switched arena 2", 713, 757);
        f.Change(100, a => a with { Position = new(800, 0, 800) }); f.Frame(3.2);
        siegeComp.DrawArenaBackground(0, f.Viewer);
        f.Native.UpdateUltimaArenaForViewer(f.NativeViewer);
        f.Frame(4, packet: new MechanicEventMapEffect(0x19, 0x00080004u), native: () => f.Region.MapEffect(0x19, 0x00080004u));

        // OmegaBlaster overlap + shift
        StartRotated(f, 5, 44329, 21, 6.5f, f.Center, rotation: 0f);
        StartRotated(f, 5.1, 44330, 21, 8.8f, f.Center, rotation: MathF.PI);
        f.Frame(5.5);
        BomberFinish(f, 6, actor: 21);

        // EnergyRay multi-reflect + Effect FIFO
        StartRotated(f, 7, 44338, 25, 5f, new(755, 0, 816), rotation: -MathF.PI * .5f);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "EnergyRay") == 3,
            "EnergyRay predicts 2 screen reflections");
        f.Effect(8, 44338, source: 25);
        f.Effect(8.7, 44300, source: 21);
        f.Effect(9.2, 44298, source: 21);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "EnergyRay") == 0,
            "EnergyRay pops FIFO on Effects");
    }

    private static void UltimaTractorSurfaceAndTrajectory()
    {
        using var f = UltimaOmegaFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233C, new(800, 0, 815)) with { Rotation = .5f });
        f.Frame(0);

        StartRotated(f, 1, 45190, 21, 10.5f, f.Center, rotation: MathF.PI * .5f);
        AssertZonesParity(f, "TractorBeam", _ => true, 778, 822, 775, 825);
        SetActorStatus(f, 1.5, 100, 1209, duration: 12, gain: true);
        Check(!f.Native.UltimaMovements(f.NativeViewer, f.Native.ActiveRules.Single(r => r.Component == "TractorBeam")).Any(),
            "TractorBeam respects immunity");
        SetActorStatus(f, 2, 100, 1209, gain: false);
        BomberFinish(f, 2.5, actor: 21);

        for (var i = 0; i < 5; ++i)
            f.Frame(3 + i * .1, packet: new MechanicEventIcon(616, 22, 22), native: () => f.Region.Icon(22, 616, 22));
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "SurfaceMissile") == 4,
            "SurfaceMissile caps display at 4");
        BomberStart(f, 4, 45174, actor: 21);
        BomberFinish(f, 4.5, actor: 21);

        BomberStart(f, 5, 44323, actor: 1);
        f.Frame(5.2, packet: new MechanicEventIcon(617, 100, 100), native: () => f.Region.Icon(100, 617, 100));
        f.Frame(5.3, packet: new MechanicEventIcon(618, 101, 101), native: () => f.Region.Icon(101, 618, 101));
        AssertZonesParity(f, "TrajectoryProjection", _ => true, 778, 822, 775, 825);
        BomberStart(f, 6, 44324, actor: 21);
        Check(!f.Native.UltimaTrajectoryOutlines(f.Native.ActiveRules.Single(r => r.Component == "TrajectoryProjection")).Any(),
            "TrajectoryProjection clears on 44324 start");
    }

    private static void KamlanautStandardAndSimpleAoes()
    {
        foreach (var rule in KamlanautCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
            {
                using var f = KamlanautFixture();
                BomberStart(f, 1, action, point: f.Center + new Vector3(3, 0, 3), target: 100);
                f.Frame(12);
                BomberFinish(f, 13);
            }

        foreach (var extraAid in new uint[] { 44219, 44907, 45066 })
        {
            using var f = KamlanautFixture();
            BomberStart(f, 1, extraAid, total: 5f);
            f.Frame(12);
            BomberFinish(f, 13);
        }
    }

    private static void KamlanautArenaAndLightBladeEstoc()
    {
        using var f = KamlanautFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(25, 0x48FA, f.Center + new Vector3(0, 0, -25)) with { Rotation = 0f });
        f.Frame(0);

        void CompareArena(string label)
        {
            for (var x = -242f; x <= -158f; x += 2.3f)
                for (var z = 108f; z <= 192f; z += 2.7f)
                    Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                        $"{label} bounds {x:R},{z:R}");
        }

        CompareArena("Kamlanaut P1");
        BomberStart(f, 1, 45065, actor: 1, point: f.Center);
        f.Actors.Add(Cll1Fixture.Actor(26, 0x1EBEEF, f.Center) with { RenderFlags = 0 });
        f.Frame(2);
        CompareArena("Kamlanaut P1 donut");
        f.Change(26, a => a with { RenderFlags = 256 }); f.Frame(3);
        CompareArena("Kamlanaut P1 donut cleared");

        f.Frame(4, packet: new MechanicEventMapEffect(0x00, 0x00020001u), native: () => f.Region.MapEffect(0x00, 0x00020001u));
        AssertZonesParity(f, "Kamlanaut P1P2Transition", _ => true, -242, -158, 108, 192);
        f.Frame(5, packet: new MechanicEventMapEffect(0x00, 0x00200010u), native: () => f.Region.MapEffect(0x00, 0x00200010u));
        CompareArena("Kamlanaut P2Bridges");
        f.Frame(6, packet: new MechanicEventMapEffect(0x63, 0x00020001u), native: () => f.Region.MapEffect(0x63, 0x00020001u));
        CompareArena("Kamlanaut P2");
        f.Frame(7, packet: new MechanicEventMapEffect(0x63, 0x00080004u), native: () => f.Region.MapEffect(0x63, 0x00080004u));
        CompareArena("Kamlanaut P2Bridges restored");

        StartRotated(f, 8, 44218, 21, 8f, f.Center, rotation: 0f);
        Check(!f.Native.Visible(f.NativeViewer).Single(a => a.Cast.Rule.Component == "LightBladeIllumedEstoc").Risky,
            "Single LightBlade starts non-risky >3.5s");
        StartRotated(f, 8.1, 44203, 1, 8f, f.Center + new Vector3(10, 0, 0), rotation: 0f);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "LightBladeIllumedEstoc") == 2,
            "2 LightBlades visible");

        f.Frame(9, packet: new MechanicEventPlayActionTimeline(25, 0x2488), native: () => f.Region.PlayActionTimeline(25, 0x2488));
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "SublimeEstoc"), "SublimeEstoc Timeline 0x2488 active");
        BomberStart(f, 9.5, 44204, actor: 25);
        BomberFinish(f, 10, actor: 25);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "SublimeEstoc"), "SublimeEstoc cleared on finish");

        BomberStart(f, 11, 44212, actor: 1);
        Check(f.Native.GlobalHints().Contains("Raidwide x7"), "TranscendentUnion hint");
        f.Effect(12, 44213, source: 21);
        Check(!f.Native.GlobalHints().Contains("Raidwide x7"), "TranscendentUnion cleared");
    }

    private static void KamlanautShieldBashAndPrincelyBlow()
    {
        using var f = KamlanautFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Frame(0);
        f.Frame(1, packet: new MechanicEventMapEffect(0x00, 0x00200010u), native: () => f.Region.MapEffect(0x00, 0x00200010u));

        BomberStart(f, 2, 44222, actor: 1, point: f.Center);
        AssertZonesParity(f, "ShieldBash", p => (p - f.Center).LengthSquared() > 1f, -242, -158, 108, 192);
        SetActorStatus(f, 2.5, 100, 1209, duration: 5, gain: true);
        Check(!f.Native.KamlanautMovements(f.NativeViewer, f.Native.ActiveRules.Single(r => r.Component == "ShieldBash")).Any(),
            "ShieldBash respects immunity");
        SetActorStatus(f, 3, 100, 1209, gain: false);
        BomberFinish(f, 3.5, actor: 1);

        f.Change(101, a => a with { Position = f.Center + new Vector3(10, 0, 0) });
        f.Frame(4, packet: new MechanicEventIcon(613, 101, 1), native: () => f.Region.Icon(1, 613, 101));
        Check(f.Native.GlobalHints().Contains("Tankbuster cleave"), "PrincelyBlow Tankbuster cleave global hint");
        AssertZonesParity(f, "PrincelyBlow", p => (p - f.Center).LengthSquared() > 1f, -242, -158, 108, 192);
        f.Effect(5, 44220, source: 21); f.Frame(5.2);
        Check(!f.Native.GlobalHints().Contains("Tankbuster cleave"), "PrincelyBlow clears on Effect 44220");
    }
}
