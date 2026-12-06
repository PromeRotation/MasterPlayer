using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDtNormalRaids(Action<string, Action> run)
    {
        run("VampNormal source standard parameters cold finish grouped casts and towers", VampStandard);
        run("VampNormal source arena changes SadisticScreech DeadWake shorten cap and MapEffects", VampArena);
        run("VampNormal source BrutalRain icon zero delay FIFO empty queue and voidzones", VampIconsAndVoidzones);
        run("SugarNormal source standard parameters WarmBomb CoolBomb and PuddingParty", SugarStandardAndBaits);
        run("SugarNormal source RiverArena RiverAOE normal inverted MapEffect and WantJump", SugarArenaAndRiver);
        run("SugarNormal source SingleDoubleStyle tethers Quicksand and Highlightning branches", SugarTethersAndCloud);
        run("DaringNormal source standard parameters dual boss completion and enemy order", DaringStandardAndDualBoss);
        run("DaringNormal source HotImpact DeepImpact CutbackBlaze Inferno Maelstrom Pyrotation", DaringBaitsAndPuddles);
        run("DaringNormal source HotAerial InsaneAirSnaps XtremeSpectacular and SickSwellKB complement", DaringAerialSnapsAndKnockback);
    }

    private static CastrumFixture VampFixture(bool combat = true)
        => new(combat, alliance: VampNormalCatalog.Definition) { ContentFinderOverride = 1068 };

    private static CastrumFixture SugarFixture(bool combat = true)
        => new(combat, alliance: SugarNormalCatalog.Definition) { ContentFinderOverride = 1021 };

    private static CastrumFixture DaringFixture(bool combat = true)
        => new(combat, alliance: DaringNormalCatalog.Definition) { ContentFinderOverride = 1070 };

    private static void VampStandard()
    {
        foreach (var rule in VampNormalCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = VampFixture(!cold);
                    BomberStart(f, 0, action, point: new(104, 0, 96));
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = new(95, 0, 103), Rotation = -1 }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        // HalfMoon ExpectedNumCasters=2 & MaxCasts=1, CoffinFiller MaxCasts=2
        using (var f = VampFixture())
        {
            f.Frame(0);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
            BomberStart(f, 1, 45911, 20, total: 8.5f);
            BomberStart(f, 2, 45910, 30, total: 5.0f);
            BomberFinish(f, 6, 30);
            BomberFinish(f, 9, 20);
        }
        using (var f = VampFixture())
        {
            f.Frame(0);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
            f.Actors.Add(Cll1Fixture.Actor(31, 0x233C, f.Center));
            BomberStart(f, 1, 45878, 20);
            BomberStart(f, 2, 45879, 30);
            BomberStart(f, 3, 45880, 31);
            BomberFinish(f, 4, 20);
            BomberFinish(f, 5, 30);
            BomberFinish(f, 6, 31);
        }
    }

    private static void VampArena()
    {
        using var f = VampFixture(); f.Frame(0);
        void CompareArena()
        {
            Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, "Vamp source arena center");
            Check(f.Source.Arena.Bounds.Radius == f.Native.SampleRadius, "Vamp source arena radius");
            for (var x = 78f; x < 122; x += .91f)
                for (var z = 78f; z < 122; z += .93f)
                    Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                        $"Vamp bounds {x:R},{z:R}");
        }
        void Map(double at, byte index, uint state)
        {
            f.Frame(at, packet: new MechanicEventMapEffect(index, state),
                native: () => f.Region.MapEffect(index, state));
            CompareArena();
        }
        CompareArena();
        Map(1, 0x00, 0x00020001u);
        BomberStart(f, 2, 45875, 1);
        BomberFinish(f, 3, 1);
        for (var i = 0; i < 4; ++i)
        {
            BomberStart(f, 4 + i * 2, 45877, 20, point: new(100, 0, 85 + i * 5));
            BomberFinish(f, 5 + i * 2, 20);
            CompareArena();
        }
        Map(14, 0x10, 0x00020001u); // Circle(20), retains SadisticScreech state if active
        Map(15, 0x10, 0x00080004u); // Square(20)
        BomberStart(f, 16, 45875, 1);
        Map(17, 0x00, 0x00020001u); // Clears _aoe and resets wake variables
    }

    private static void VampIconsAndVoidzones()
    {
        using (var f = VampFixture())
        {
            f.Frame(0);
            f.Frame(1, packet: new MechanicEventIcon(305, 0, 100), native: () => f.Region.Icon(100, 305, 0));
            f.Effect(2, 45917, 1);
            f.Effect(3, 45917, 1); // Empty queue increments CastCounter
            f.Frame(4, packet: new MechanicEventIcon(305, 0, 100), native: () => f.Region.Icon(100, 305, 0));
            f.Effect(5, 45917, 1);
            f.Actors.Add(Cll1Fixture.Actor(40, 0x4AE5, new(101, 0, 101)) with { Rotation = .5f });
            f.Actors.Add(Cll1Fixture.Actor(41, 0x4AE6, new(98, 0, 99)) with { Rotation = -.7f });
            f.Frame(6);
            f.Change(40, a => a with { Position = new(105, 0, 105) }); f.Frame(7);
            f.Actors.RemoveAll(a => a.Id is 40 or 41); f.Frame(8);
        }
        // Native-only safe EventState == 7 filtering (upstream M09NVampFatale allocates fixed array without trimming)
        var region = new BozjaRegion(1320, "VampNormal");
        var boss = Cll1Fixture.Actor(1, 0x4ADC, new(100, 0, 100)) with { InCombat = true };
        var p0 = Cll1Fixture.Actor(100, 0, new(100, 0, 100));
        var nb = Cll1Fixture.Actor(40, 0x4AE5, new(100, 0, 100)) with { EventState = 7 };
        var cm = Cll1Fixture.Actor(41, 0x4AE6, new(100, 0, 100)) with { EventState = 7 };
        region.Synchronize([boss, p0, nb, cm], [new(0, "", 100)], 100, START, true, cfc: 1068);
        var native = region.Selected!;
        var viewer = native.Actors[100];
        Check(!native.Visible(viewer).Any(a => a.Cast.Rule.Component is "NeckBiter" or "CoffinMaker")
            && !native.Hints(viewer).Any(), "VampNormal native safely skips EventState==7 voidzones");
    }

    private static void SugarStandardAndBaits()
    {
        foreach (var rule in SugarNormalCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = SugarFixture(!cold);
                    BomberStart(f, 0, action, point: new(104, 0, 96));
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = new(95, 0, 103), Rotation = -1 }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        using (var f = SugarFixture())
        {
            f.Frame(0);
            f.Change(100, a => a with { Position = new(100, 0, 100) });
            f.Change(101, a => a with { Position = new(101, 0, 100) });
            BomberStart(f, 1, 42609, 20, target: 100);
            BomberStart(f, 2, 42610, 20, target: 101);
            BomberFinish(f, 3, 20);
            BomberFinish(f, 4, 20);

            // PuddingParty: first=true clears at 5 hits, subsequent clears at 6 hits
            f.Frame(5, packet: new MechanicEventIcon(305, 0, 100), native: () => f.Region.Icon(100, 305, 0));
            for (var i = 0; i < 5; ++i) f.Effect(6 + i, 42606);
            f.Frame(11, packet: new MechanicEventIcon(305, 0, 101), native: () => f.Region.Icon(101, 305, 0));
            for (var i = 0; i < 6; ++i) f.Effect(12 + i, 42606);
        }
    }

    private static void SugarArenaAndRiver()
    {
        // Static RiverArena and RiverAOE geometry parity
        var srcBounds = BossMod.Dawntrail.Raid.SugarRiotSharedBounds.SugarRiotSharedBounds.RiverArena;
        var srcRiver = BossMod.Dawntrail.Raid.SugarRiotSharedBounds.SugarRiotSharedBounds.RiverAOE;
        Check(srcBounds.Center.ToVec3() == SugarNormalArena.RiverCenter, "Sugar river center");
        Check(srcBounds.Radius == SugarNormalArena.RiverRadius, "Sugar river radius");
        var riverTmpl = new SugarRiverTemplate(SugarNormalArena.DefaultCenter, false);
        var riverInvTmpl = new SugarRiverTemplate(SugarNormalArena.DefaultCenter, true);
        for (var x = 79f; x < 121; x += .83f)
            for (var z = 79f; z < 121; z += .87f)
            {
                Check(srcBounds.Contains(new WDir(x, z) - srcBounds.Center) == SugarNormalArena.River.Contains(new(x, 0, z), 0),
                    $"Sugar RiverArena {x:R},{z:R}");
                var defaultCenter = BossMod.Dawntrail.Raid.SugarRiotSharedBounds.SugarRiotSharedBounds.ArenaCenter;
                var inRiver = srcRiver.Check(new(x, z), defaultCenter, default);
                Check(inRiver == riverTmpl.ContainsPoint(x, z), $"Sugar RiverAOE {x:R},{z:R}");
                Check(srcRiver.Distance(defaultCenter, default).Distance(new(x, z)) == riverTmpl.Distance(x, z), $"Sugar RiverAOE SDF {x:R},{z:R}");
                Check(srcRiver.InvertedDistance(defaultCenter, default).Distance(new(x, z)) == riverInvTmpl.Distance(x, z), $"Sugar RiverAOE Inv SDF {x:R},{z:R}");
            }

        using var f = SugarFixture(); f.Frame(0);
        void Map(double at, uint state) => f.Frame(at, packet: new MechanicEventMapEffect(0x04, state),
            native: () => f.Region.MapEffect(0x04, state));

        // Reset static InvertForbiddenZone on upstream RiverAOE cleanly on exit
        try
        {
            Map(1, 0x00020001u); // active = true
            f.Change(100, a => a with { Position = new(100, 0, 92.5f) }); f.Frame(1.5);
            f.Change(100, a => a with { Position = new(100, 0, 94.0f) }); f.Frame(2.0); // crosses jump edge
            BomberStart(f, 3, 42588, 20, target: 100); // TasteOfFire (inverted river)
            BomberStart(f, 4, 42590, 20, target: 100); // Ignored while _aoe non-empty
            BomberFinish(f, 5, 20);
            Map(6, 0x00800040u); // Normal river warning
            Map(7, 0x00200010u); // Switch to RiverArena
            Map(8, 0x08000004u); // Restore DefaultArena
        }
        finally
        {
            BossMod.Dawntrail.Raid.SugarRiotSharedBounds.SugarRiotSharedBounds.RiverAOE.InvertForbiddenZone = false;
        }
    }

    private static void SugarTethersAndCloud()
    {
        using var f = SugarFixture(); f.Frame(0);
        // SingleDoubleStyle: tethers 324, 319 (with ThrowUpTarget overwriting existing SweetShot), 320
        var paint = Cll1Fixture.Actor(40, 0x479A, new(90, 0, 90));
        var heaven = Cll1Fixture.Actor(41, 0x479B, new(110, 0, 90)) with { Rotation = 1.1f };
        var sweet = Cll1Fixture.Actor(42, 0x479D, new(90, 0, 110)) with { Rotation = .4f };
        var targetObj = Cll1Fixture.Actor(43, 0x479C, new(100, 0, 100));
        f.Actors.AddRange([paint, heaven, sweet, targetObj]);
        f.Frame(1);
        f.Frame(2, packet: new MechanicEventTether(40, 324, 1), native: () => f.Region.Tether(40, 324, 1));
        f.Frame(3, packet: new MechanicEventTether(41, 324, 1), native: () => f.Region.Tether(41, 324, 1));
        f.Frame(4, packet: new MechanicEventTether(42, 324, 1), native: () => f.Region.Tether(42, 324, 1));
        f.Frame(5, packet: new MechanicEventTether(43, 324, 1), native: () => f.Region.Tether(43, 324, 1));
        BomberStart(f, 6, 42581, 40); BomberFinish(f, 7, 40);

        // DoubleStyle1: SweetShot via DoubleStyle2 then ThrowUpTarget via DoubleStyle1 overwrites
        f.Frame(8, packet: new MechanicEventTether(42, 320, 1), native: () => f.Region.Tether(42, 320, 1));
        f.Frame(9, packet: new MechanicEventTether(43, 319, 1), native: () => f.Region.Tether(43, 319, 1));
        BomberStart(f, 10, 42585, 42); BomberFinish(f, 11, 42);

        // Quicksand MapEffect 0x1F..0x23
        foreach (byte idx in new byte[] { 0x1F, 0x20, 0x21, 0x22, 0x23 })
        {
            f.Frame(12 + idx, packet: new MechanicEventMapEffect(idx, 0x00020001u),
                native: () => f.Region.MapEffect(idx, 0x00020001u));
            f.Frame(12.5 + idx, packet: new MechanicEventMapEffect(idx, 0x00080004u),
                native: () => f.Region.MapEffect(idx, 0x00080004u));
        }

        // Highlightning 3-cast cycle with movement angle branches
        f.Actors.Add(Cll1Fixture.Actor(50, 0x479E, new(100, 0, 90))); f.Frame(60);
        BomberStart(f, 61, 42599, 50); BomberFinish(f, 62, 50);
        f.Change(50, a => a with { Position = new(90, 0, 90) }); f.Frame(63); // -90 deg -> (87, 92)
        BomberStart(f, 64, 42599, 50); BomberFinish(f, 65, 50);
        f.Change(50, a => a with { Position = new(100, 0, 90) }); f.Frame(66); // +90 deg -> (115, 92)
        BomberStart(f, 67, 42599, 50); BomberFinish(f, 68, 50);
    }

    private static void DaringStandardAndDualBoss()
    {
        foreach (var rule in DaringNormalCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = DaringFixture(!cold);
                    BomberStart(f, 0, action, point: new(104, 0, 96));
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = new(95, 0, 103), Rotation = -1 }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        // Dual boss completion: RedHot dies first -> stays active; DeepBlue dies -> completes
        using (var f = DaringFixture())
        {
            f.Actors.Add(Cll1Fixture.Actor(2, 0x4B54, new(103, 0, 100)) with { InCombat = true });
            f.Frame(0);
            Check(f.Source!.Enemies(0x4B54).Concat([f.Source.PrimaryActor]).Select(a => a.InstanceID)
                .SequenceEqual(f.Native.DaringEnemies().Select(a => a.Actor.Id)), "Daring dual boss draw order");
            f.Change(1, a => a with { Dead = true, Hp = 0 }); f.Frame(1);
            Check(f.Native.Active, "Daring stays active while DeepBlue alive");
            f.Change(2, a => a with { Dead = true, Hp = 0 }); f.Frame(2);
            Check(!f.Native.Active && f.Native.Completed, "Daring completes when both RedHot and DeepBlue dead");
        }
    }

    private static void DaringBaitsAndPuddles()
    {
        using var f = DaringFixture();
        f.Change(100, a => a with { ClassJob = 19, Position = new(100, 0, 100) });
        f.Change(101, a => a with { ClassJob = 21, Position = new(101, 0, 100) });
        f.Frame(0);

        // HotImpact shared TB + DeepImpact BaitAwayCast (endsOnCastEvent)
        BomberStart(f, 1, 46464, 1, target: 100);
        BomberStart(f, 2, 46465, 20, target: 101);
        BomberFinish(f, 3, 20); // DeepImpact stays active on CastFinish
        f.Effect(4, 46465, 20); // Cleared on ActionEffect
        BomberFinish(f, 5, 1);

        // CutbackBlazeBait icon 664 + CutbackBlazePersistent 46479
        f.Frame(6, packet: new MechanicEventIcon(664, 101, 1), native: () => f.Region.Icon(1, 664, 101));
        f.Effect(7, 46479, 20);

        // AlleyOopInfernoPuddles multi-target 46471
        f.EffectAt(8, 46471, 20, 100, new(100, 0, 100), 100, 101);

        // Pyrotation icon 659 -> Stack + Puddles 46473
        f.Frame(9, packet: new MechanicEventIcon(659, 0, 100), native: () => f.Region.Icon(100, 659, 0));
        f.Effect(10, 46473, 20);

        // AlleyOopMaelstromSequential 30deg priority over 15deg
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, new(100, 0, 100)) with { Rotation = 0.5f });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x233C, new(100, 0, 100)) with { Rotation = 1.5f });
        BomberStart(f, 11, 46496, 30);
        BomberStart(f, 12, 46495, 31);
        BomberFinish(f, 13, 31);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(14); // Destroy removes remaining 15deg

        // DiversDare clears persistent puddles
        f.Effect(15, 46466, 1);
    }

    private static void DaringAerialSnapsAndKnockback()
    {
        using var f = DaringFixture();
        f.Frame(0);
        // HotAerialFirePuddles (1.5s activation delay gate)
        f.EffectAt(1, 46475, 1, 0, new(105, 0, 105));
        f.Frame(2.0); // Not visible yet (< 2.5s)
        f.Frame(3.0); // Visible now

        // Pyrotation & Inferno puddles combined with SickSwellKB
        f.Frame(3.2, packet: new MechanicEventIcon(659, 0, 100), native: () => f.Region.Icon(100, 659, 0));
        f.Effect(3.3, 46473, 20);
        BomberStart(f, 4, 46481, 20);
        f.Change(100, a => a with { Statuses = [new(160, 0, 100, START.AddSeconds(10)) { SlotIndex = 0 }] });
        f.Frame(4.5); // Immune
        f.Change(100, a => a with { Statuses = [] }); f.Frame(5);
        BomberFinish(f, 6, 20);

        // XtremeSpectacularRaidwide: Start -> Finish (stays active) -> EventCast clears
        BomberStart(f, 7, 46499, 20);
        BomberFinish(f, 8, 20);
        f.Effect(9, 46555, 20);

        // InsaneAirSnaps: OID 0x4AE7 + Status 4974/4975
        var surfboardBlue = Cll1Fixture.Actor(60, 0x4AE7, new(85, 0, 100));
        var surfboardRed = Cll1Fixture.Actor(61, 0x4AE7, new(115, 0, 100));
        f.Actors.AddRange([surfboardBlue, surfboardRed]);
        f.Change(100, a => a with { Statuses = [new(4975, 0, 100, START.AddSeconds(30)) { SlotIndex = 0 }] });
        f.Change(101, a => a with { Statuses = [new(4974, 0, 101, START.AddSeconds(30)) { SlotIndex = 0 }] });
        f.Frame(10);
        f.Frame(11, packet: new MechanicEventIcon(651, 100, 60), native: () => f.Region.Icon(60, 651, 100));
        f.Frame(12, packet: new MechanicEventIcon(665, 101, 61), native: () => f.Region.Icon(61, 665, 101));
        f.Effect(13, 46506, 20); // Clears blue only
        f.Effect(14, 46505, 20); // Clears red + adds BlastingSnapPersistent
        f.Effect(15, 46467, 1);  // DiversDareBlue clears

        // Geometry check for DaringKnockbackGeometry
        var tmpl = new DaringKnockbackTemplate(new(100, 0, 100), new(15, 0, 0), 20f, [new(105, 0, 105)], 9f);
        var geo = tmpl.Resolve(new(100, 0, 100), 0, null);
        Check(geo.GetContours().Count > 0, "Daring knockback geometry emits non-empty contours");
        Check(geo.Contains(new(110, 0, 100), 0) && geo.Contains(new(95, 0, 100), 0) && !geo.Contains(new(90, 0, 118), 0) && geo.Contains(new(90, 0, 105), 0),
            "Daring knockback geometry exact danger/safe predicate");
    }
}
