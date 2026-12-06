using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDtAllianceWindurst(Action<string, Action> run)
    {
        run("Shantoto source standard parameters cold finish and ExtraCastTime", ShantotoStandard);
        run("Shantoto source SuperiorStoneIIArena Doorway and Artillery AOEs", ShantotoArenaDoorwayAndAoes);
        run("Shantoto source Vidohunir shared tankbuster and AeroDynamics safewalls", ShantotoTankAndAero);
        run("AlexanderA32 source standard parameters ExtraCastTime and simple AOEs", AlexanderStandardAndAoes);
        run("AlexanderA32 source DivineArrowCone DivineArrowCircles and RadiantSacrament", AlexanderConeCirclesAndTiles);
        run("AlexanderA32 source MegaHoly PerfectDefense Electrify and DivineBolt", AlexanderStacksDefenseAndBolt);
        run("Promathia source standard parameters ExtraCastTime adds and simple AOEs", PromathiaStandardAndAdds);
        run("Promathia source Wheel Bastion FalseGenesis and ArenaChanges", PromathiaWheelAndArenaChanges);
        run("Promathia source Comet Meteor WindsOfPromyvion RenderFlags and EmptySeed", PromathiaSpreadsWindsAndSeed);
    }

    private static CastrumFixture ShantotoFixture(bool combat = true)
        => new(combat, alliance: ShantotoCatalog.Definition) { ContentFinderOverride = 1117 };

    private static CastrumFixture AlexanderA32Fixture(bool combat = true)
        => new(combat, alliance: AlexanderA32Catalog.Definition) { ContentFinderOverride = 1117 };

    private static CastrumFixture PromathiaFixture(bool combat = true)
        => new(combat, alliance: PromathiaCatalog.Definition) { ContentFinderOverride = 1117 };

    private static void ShantotoStandard()
    {
        foreach (var rule in ShantotoCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = ShantotoFixture(!cold);
                    BomberStart(f, 0, action, point: new(3, 0, -718), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = new(-4, 0, -722), Rotation = 1.2f }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        foreach (var extraAid in new uint[] { 50210, 50213 })
        {
            using var f = ShantotoFixture();
            BomberStart(f, 1, extraAid, total: 4.2f);
            f.Frame(20);
            BomberFinish(f, 21);
        }
    }

    private static void ShantotoArenaDoorwayAndAoes()
    {
        using var f = ShantotoFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233C, f.Center + new Vector3(12, 0, -8)));
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4DDD, f.Center + new Vector3(-10, 0, -10)));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4DDD, f.Center + new Vector3(10, 0, -10)));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x4DDD, f.Center + new Vector3(10, 0, 10)));
        f.Frame(0);

        void CompareArena(string label)
        {
            Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, $"{label} center");
            Check(MathF.Abs(f.Source.Arena.Bounds.Radius - f.Native.SampleRadius) < 1e-4f,
                $"{label} radius {f.Source.Arena.Bounds.Radius:R}/{f.Native.SampleRadius:R}");
            for (var x = -26f; x <= 26f; x += 2.3f)
                for (var z = -752f; z <= -688f; z += 2.7f)
                    Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                        $"{label} bounds {x:R},{z:R}");
        }

        CompareArena("Shantoto initial");
        StartRotated(f, 1, 50194, 21, 4.8f, new(-12, 0, -725), rotation: MathF.PI * .5f);
        StartRotated(f, 1.1, 50194, 22, 4.8f, new(12, 0, -715), rotation: -MathF.PI * .5f);
        f.Change(21, a => a with { Cast = null });
        f.Change(22, a => a with { Cast = null });
        BomberStart(f, 1.5, 50193, actor: 1, point: f.Center);
        BomberFinish(f, 2, actor: 1);
        CompareArena("Shantoto shrunk");

        BomberStart(f, 3, 50196, actor: 21, point: new(0, 0, -720));
        BomberFinish(f, 4, actor: 21);
        CompareArena("Shantoto restored");

        SetActorTether(f, 5, 30, 384, 31);
        SetActorTether(f, 5.1, 31, 383, 32);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "DiagrammaticDoorway") == 1,
            "Doorway shows only first AOE");
        f.Effect(6, 50201, source: 30);
        f.Effect(7, 50202, source: 31);
        f.Effect(8, 50202, source: 32);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "DiagrammaticDoorway") == 0,
            "Doorway cleared after all casts");

        var shantotoT = 10.0;
        foreach (var (action, point) in new (uint, Vector3)[]
        {
            (50208, f.Center),
            (50203, f.Center + new Vector3(5, 0, -5)),
            (50184, f.Center + new Vector3(-6, 0, 4)),
            (50186, f.Center + new Vector3(4, 0, 8)),
            (50191, f.Center + new Vector3(-8, 0, -6)),
            (50189, f.Center + new Vector3(8, 0, -6)),
            (50188, f.Center + new Vector3(-8, 0, 8)),
            (50190, f.Center + new Vector3(8, 0, 8)),
        })
        {
            StartRotated(f, shantotoT, action, 21, 4.5f, point, rotation: .4f);
            f.Change(21, a => a with { Cast = null });
            f.Frame(shantotoT + 1);
            shantotoT += 2.0;
        }
    }

    private static void ShantotoTankAndAero()
    {
        using var f = ShantotoFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Change(101, a => a with { ClassJob = 19, Position = f.Center + new Vector3(2, 0, 0) });
        f.Frame(0);

        BomberStart(f, 1, 50214, actor: 21, target: 101);
        Check(f.Native.ShantotoTankArea(f.Native.ActiveRules.Single(r => r.Component == "Vidohunir")) != null,
            "Vidohunir tank area active");
        var tankTargetViewer = f.Native.Actors[101];
        var nonTankViewer = f.NativeViewer;
        Check(f.Native.Hints(tankTargetViewer).Any(h => h.Text == "Stack with other tanks or press invuln!"),
            "Vidohunir hint for target tank");
        Check(f.Native.Hints(nonTankViewer).Any(h => h.Text == "GTFO from tank!"),
            "Vidohunir hint for nearby non-tank");
        Check(f.Native.DamageForHost(nonTankViewer).Any(d => d.Type == "Tankbuster" && d.Mask == (1UL << 1)),
            "Vidohunir tankbuster damage mask");
        BomberFinish(f, 2, actor: 21);
        Check(f.Native.ShantotoTankArea(f.Native.ActiveRules.Single(r => r.Component == "Vidohunir")) == null,
            "Vidohunir cleared on finish");

        StartRotated(f, 3, 50194, 21, 4.8f, new(0, 0, -720), rotation: 0f);
        f.Change(21, a => a with { Cast = null });
        f.Frame(3.5);
        SetActorStatus(f, 4, 100, 5399, duration: 8, gain: true);
        f.Change(100, a => a with { Position = new(-4, 0, -715) });
        f.Frame(4.1);

        var sourceAi = new AIHints();
        var aero = f.Source!.Components.Single(c => c.GetType().Name == "AeroDynamics");
        aero.AddAIHints(0, f.Viewer, default, sourceAi);
        var nativeZones = f.Native.NavigationForHost(f.NativeViewer)
            .SelectMany(z => z.Convert(f.Native.Center, f.Native.SampleRadius))
            .ToArray();
        Check(sourceAi.ForbiddenZones.Count == 1 && nativeZones.Length == 1, "AeroDynamics 1 safewall forbidden zone");
        for (var x = -22f; x <= 22f; x += 2.3f)
            for (var z = -745f; z <= -695f; z += 2.9f)
                Check(sourceAi.ForbiddenZones[0].shapeDistance.Contains(new(x, z))
                    == nativeZones[0].Contains(new(x, 0, z)),
                    $"AeroDynamics safewall parity {x:R},{z:R}");

        SetActorStatus(f, 5, 100, 1209, duration: 5, gain: true);
        Check(!f.Native.ShantotoMovements(f.NativeViewer,
            f.Native.ActiveRules.Single(r => r.Component == "AeroDynamics")).Any(),
            "AeroDynamics immunity suppresses movement");
        SetActorStatus(f, 6, 100, 5399, gain: false);
        BomberStart(f, 7, 50195, actor: 1);
        BomberFinish(f, 8, actor: 1);
    }

    private static void AlexanderStandardAndAoes()
    {
        foreach (var rule in AlexanderA32Catalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
            {
                using var f = AlexanderA32Fixture();
                BomberStart(f, 1, action, point: f.Center + new Vector3(2, 0, 2), target: 100);
                f.Frame(10);
                BomberFinish(f, 11);
            }

        foreach (var extraAid in new uint[] { 50142, 50144, 50145, 50148, 50154, 50157 })
        {
            using var f = AlexanderA32Fixture();
            BomberStart(f, 1, extraAid, total: 4f);
            f.Frame(15);
            BomberFinish(f, 16);
        }

        using var f2 = AlexanderA32Fixture();
        f2.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f2.Center));
        f2.Actors.Add(Cll1Fixture.Actor(22, 0x233C, f2.Center));
        f2.Frame(0);
        var alexT = 1.0;
        foreach (var (action, point) in new (uint, Vector3)[]
        {
            (50137, f2.Center),
            (50165, f2.Center + new Vector3(4, 0, 4)),
            (50146, f2.Center),
            (50143, f2.Center),
            (50219, f2.Center + new Vector3(-5, 0, 0)),
            (50150, f2.Center + new Vector3(5, 0, 0)),
            (50152, f2.Center),
            (50169, f2.Center),
        })
        {
            StartRotated(f2, alexT, action, 21, 5f, point, rotation: .6f);
            f2.Change(21, a => a with { Cast = null });
            f2.Frame(alexT + 1);
            alexT += 2.0;
        }
        StartRotated(f2, alexT, 50146, 21, 5f, f2.Center, rotation: 0f);
        StartRotated(f2, alexT + .1, 50147, 22, 8f, f2.Center, rotation: MathF.PI);
        f2.Change(21, a => a with { Cast = null });
        f2.Change(22, a => a with { Cast = null });
        f2.Frame(alexT + 1);
    }

    private static void AlexanderConeCirclesAndTiles()
    {
        using var f = AlexanderA32Fixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233C, f.Center));
        f.Frame(0);

        f.Frame(1, packet: new MechanicEventIcon(691, 0, 1), native: () => f.Region.Icon(1, 691, 0));
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "DivineArrowCone") == 8,
            "DivineArrowCone shows max 8");
        f.Effect(2, 50130, 21);
        for (var i = 0; i < 17; ++i)
            f.Effect(3 + i * .5, 50478, 21);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "DivineArrowCone") == 0,
            "DivineArrowCone clears after 18 casts");

        StartRotated(f, 15, 50135, 22, 11.5f, f.Center);
        StartRotated(f, 15.1, 50134, 21, 13.5f, f.Center);
        f.Change(22, a => a with { Cast = null });
        f.Change(21, a => a with { Cast = null });
        f.Frame(16);

        f.Frame(17, packet: new MechanicEventMapEffect(0x14, 0x00020001u), native: () => f.Region.MapEffect(0x14, 0x00020001u));
        f.Frame(17.1, packet: new MechanicEventMapEffect(0x2C, 0x00020001u), native: () => f.Region.MapEffect(0x2C, 0x00020001u));
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "RadiantSacrament") == 2,
            "RadiantSacrament adds 2 tiles");
        f.Effect(18, 50141, source: 21);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "RadiantSacrament") == 1,
            "RadiantSacrament pops first tile");
    }

    private static void AlexanderStacksDefenseAndBolt()
    {
        using var f = AlexanderA32Fixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x4D5D, f.Center + new Vector3(10, 0, 0)));
        f.Change(101, a => a with { Position = f.Center + new Vector3(2, 0, 0) });
        f.Frame(0);

        f.Frame(1, packet: new MechanicEventIcon(590, 0, 100), native: () => f.Region.Icon(100, 590, 0));
        f.Frame(1.1, packet: new MechanicEventIcon(590, 0, 101), native: () => f.Region.Icon(101, 590, 0));
        f.EffectAt(2, 50158, 21, 100, f.Center);
        f.EffectAt(2.1, 50159, 21, 999, f.Center);

        SetActorStatus(f, 3, 21, 5377, gain: true);
        Check(f.Native.TargetPriority(f.Native.Actors[21].Actor) == -2, "PerfectDefense sets PriorityInvincible -2");
        Check(f.Native.TargetPriority(f.Native.Actors[1].Actor) == null, "PerfectDefense preserves primary priority");
        f.Change(100, a => a with { TargetId = 21 }); f.Frame(3.1);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Attacking invincible target!"),
            "PerfectDefense warns when targeting invincible actor");
        SetActorStatus(f, 4, 21, 5377, gain: false);

        SetActorTether(f, 5, 21, 428, 1);
        f.Effect(6, 50156, 21);

        f.Frame(7, packet: new MechanicEventIcon(471, 0, 101), native: () => f.Region.Icon(101, 471, 0));
        f.Change(101, a => a with { Position = f.Center + new Vector3(8, 0, 2) });
        f.Frame(7.2);
        var boltRule = f.Native.ActiveRules.Single(r => r.Component == "DivineBolt");
        Check(f.Native.AlexanderBoltViews(boltRule).Count() == 1, "DivineBolt bait active");
        Check(f.Native.Hints(f.Native.Actors[101]).Any(h => h.Text == "Bait away from raid!")
            || f.Native.Hints(f.NativeViewer).All(h => h.Text != "Bait away from raid!"),
            "DivineBolt bait hint polarity");
        f.EffectAt(8, 50849, 21, 101, f.Center);
        Check(!f.Native.AlexanderBoltViews(boltRule).Any(), "DivineBolt clears on Effect 50849");
    }

    private static void PromathiaStandardAndAdds()
    {
        foreach (var rule in PromathiaCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
            {
                using var f = PromathiaFixture();
                BomberStart(f, 1, action, point: f.Center + new Vector3(3, 0, 3), target: 100);
                f.Frame(15);
                BomberFinish(f, 16);
            }

        foreach (var extraAid in new uint[] { 50318, 50319, 50321, 50322, 50326, 50327, 50330, 50333, 50334, 50337, 50339, 50343, 50352, 50694 })
        {
            using var f = PromathiaFixture();
            BomberStart(f, 1, extraAid, total: 4f);
            f.Frame(15);
            BomberFinish(f, 16);
        }

        using var f2 = PromathiaFixture();
        f2.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f2.Center));
        f2.Actors.Add(Cll1Fixture.Actor(30, 0x4DF0, f2.Center + new Vector3(-8, 0, 5)));
        f2.Frame(0);
        Check(f2.Native.TargetPriority(f2.Native.Actors[30].Actor) == 0
            && f2.Native.TargetPriority(f2.Native.Actors[1].Actor) == 0,
            "Promathia adds and primary share priority 0");
        Check(f2.Native.PromathiaDrawEnemies().Count() == 2, "Promathia draws primary + MemoryReceptacle");
        var promT = 1.0;
        foreach (var (action, point) in new (uint, Vector3)[]
        {
            (50320, f2.Center),
            (50331, f2.Center + new Vector3(0, 0, -25)),
            (50351, f2.Center + new Vector3(5, 0, 5)),
            (50355, f2.Center + new Vector3(-5, 0, 0)),
            (50328, f2.Center),
            (50329, f2.Center + new Vector3(0, 0, -25)),
            (50332, f2.Center + new Vector3(-25, 0, 0)),
            (50565, f2.Center + new Vector3(3, 0, -3)),
        })
        {
            StartRotated(f2, promT, action, 21, 5f, point, rotation: .4f);
            f2.Change(21, a => a with { Cast = null });
            f2.Frame(promT + 1);
            promT += 2.0;
        }
    }

    private static void PromathiaWheelAndArenaChanges()
    {
        using var f = PromathiaFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Frame(0);

        BomberStart(f, 1, 50321, actor: 1);
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "WheelofImpregnability"),
            "WheelofImpregnability visible");
        f.Effect(2, 50323, source: 21);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "WheelofImpregnability"),
            "WheelofImpregnability cleared");

        BomberStart(f, 3, 50322, actor: 1);
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "BastionOfTwilight"),
            "BastionOfTwilight visible");
        f.Effect(4, 50324, source: 21);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "BastionOfTwilight"),
            "BastionOfTwilight cleared");

        BomberStart(f, 5, 50343, actor: 1, total: 9.5f);
        f.Change(100, a => a with { Position = new(-820, 0, -807) }); f.Frame(5.1);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Move to platform spawn!"),
            "FalseGenesis north platform safe");
        f.Change(100, a => a with { Position = new(-808.724f, 0, -826.5f) }); f.Frame(5.2);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Move to platform spawn!"),
            "FalseGenesis preserves upstream || condition on SE platform");
        BomberFinish(f, 6, actor: 1);

        Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, "Promathia custom center matches");
        for (var x = -842f; x <= -798f; x += 2.3f)
            for (var z = -842f; z <= -798f; z += 2.7f)
                Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                    $"Promathia platform bounds {x:R},{z:R}");

        f.Frame(7, packet: new MechanicEventMapEffect(0x0C, 0x00080004u), native: () => f.Region.MapEffect(0x0C, 0x00080004u));
        Check(f.Native.Center == new Vector3(-820, 0, -820) && f.Native.SampleRadius == 25,
            "Promathia restored circle arena");
    }

    private static void PromathiaSpreadsWindsAndSeed()
    {
        using var f = PromathiaFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(25, 0x4DF3, new(-820, 0, -807)) with { RenderFlags = 0 });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4DF0, new(-820, 0, -807)));
        f.Frame(0);

        f.Frame(1, packet: new MechanicEventIcon(344, 0, 100), native: () => f.Region.Icon(100, 344, 0));
        f.EffectAt(2, 50338, 21, 100, f.Center);
        f.Frame(2.2, packet: new MechanicEventIcon(344, 0, 100), native: () => f.Region.Icon(100, 344, 0));
        BomberStart(f, 2.3, 50340, actor: 21);
        BomberFinish(f, 2.4, actor: 21);
        f.Frame(3, packet: new MechanicEventIcon(466, 0, 100), native: () => f.Region.Icon(100, 466, 0));
        f.EffectAt(4, 50341, 21, 100, f.Center);

        f.Frame(5, packet: new MechanicEventIcon(690, 0, 25), native: () => f.Region.Icon(25, 690, 0));
        f.Effect(5.5, 50353, source: 21);
        f.Change(25, a => a with { RenderFlags = 16384 }); f.Frame(6);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "WindsOfPromyvion") == 0,
            "WindsOfPromyvion clears on RenderFlags 16384");

        BomberStart(f, 7, 50343, actor: 1); BomberFinish(f, 7.1, actor: 1);
        f.Change(100, a => a with { Position = new(-820, 0, -805) });
        BomberStart(f, 7.2, 50349, actor: 30, point: new(-820, 0, -807));

        var sourceAi = new AIHints();
        var emptySeed = f.Source!.Components.Single(c => c.GetType().Name == "EmptySeed");
        emptySeed.AddAIHints(0, f.Viewer, default, sourceAi);
        var nativeZones = f.Native.NavigationForHost(f.NativeViewer)
            .SelectMany(z => z.Convert(f.Native.Center, f.Native.SampleRadius))
            .ToArray();
        Check(sourceAi.ForbiddenZones.Count == 1 && nativeZones.Length == 1, "EmptySeed inverted cone AI hint");
        for (var x = -830f; x <= -810f; x += 1.7f)
            for (var z = -818f; z <= -796f; z += 1.9f)
                Check((sourceAi.ForbiddenZones[0].shapeDistance.Distance(new(x, z)) <= 1e-5f)
                    == nativeZones[0].Contains(new(x, 0, z)),
                    $"EmptySeed SDInvertedCone parity {x:R},{z:R}");

        SetActorStatus(f, 8, 100, 1209, duration: 5, gain: true);
        Check(!f.Native.PromathiaMovements(f.NativeViewer,
            f.Native.ActiveRules.Single(r => r.Component == "EmptySeed")).Any(),
            "EmptySeed immunity suppresses movement");
        BomberFinish(f, 9, actor: 30);
    }
}
