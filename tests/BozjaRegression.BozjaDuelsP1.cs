using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunBozjaDuelsP1(Action<string, Action> run)
    {
        run("Bozja native Duel2Lyon standard rules TasteOfBlood KingsNotice TwinAgonies SpitefulRect Enrage and ArenaChange", Duel2LyonArenaAndStandard);
        run("Bozja native Duel2Lyon Enaero Concentric RavenousGale WindsPeakKB Misdirection NaturesBlood SpitefulVoid DynasticFlame", Duel2LyonComplexMechanics);
        run("Bozja native Duel3Sartauvoir square arena Flashover FlamingRain TimeEruption ThermalGust Pyrolatry PillarOfFlame", Duel3SartauvoirArenaAndStandard);
        run("Bozja native Duel3Sartauvoir Backdraft SDF Flamedive Meltdown SearingWind ThermalWave BioIV hints", Duel3SartauvoirComplexMechanics);
        run("Bozja native Duel6Lyon circle arena WildfiresFury CagedHeart FlamesMeet WindsPeak MoveMountains Enrage", Duel6LyonArenaAndStandard);
        run("Bozja native Duel6Lyon OnFire HeavenAndEarth Concentric TasteDuelOrDie WindsPeakKB Misdirection NaturesBlood", Duel6LyonComplexMechanics);
    }

    private static CastrumFixture DuelFixture(BozjaDefinition def, bool combat = true)
        => new(combat, alliance: def) { ContentFinderOverride = def.Territory == 975 ? (ushort)778 : (ushort)735 };

    private static void Duel2LyonArenaAndStandard()
    {
        foreach (var rule in Duel2LyonCatalog.Definition.Rules.Where(r =>
            r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.CastGaze or BozjaRuleKind.Tankbuster or BozjaRuleKind.TimedCastHint && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = DuelFixture(Duel2LyonCatalog.Definition, !cold);
                    BomberStart(f, 0, action, actor: 1, point: f.Center + new Vector3(3, 0, -4), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(1, a => a with { Position = f.Center + new Vector3(-2, 0, 3), Rotation = 0.8f }); f.Frame(2);
                    f.Effect(3, action, source: 1); f.Frame(20); BomberFinish(f, 21, actor: 1);
                }

        using var f2 = DuelFixture(Duel2LyonCatalog.Definition);
        f2.Frame(0);
        void CompareArena(string label)
        {
            Check(f2.Source!.Arena.Center.ToVec3() == f2.Native.Center, $"{label} center");
            for (var x = 184f; x <= 238f; x += 2.7f)
                for (var z = 353f; z <= 407f; z += 2.9f)
                {
                    var src = f2.Source.Arena.InBounds(new(x, z));
                    var nat = f2.Native.Arena.Contains(new(x, 0, z), 0);
                    Check(src == nat, $"{label} bounds {x:R},{z:R} (src={src}, nat={nat})");
                }
        }

        CompareArena("Duel2Lyon StartArena");
        BomberStart(f2, 1, 20800u, actor: 1, total: 5f, point: f2.Center);
        f2.Frame(2);
        AssertZonesParity(f2, "Duel2Lyon Enaero pre-finish", _ => true, 185, 237, 354, 406);
        f2.Effect(5, 20800u, source: 1);
        BomberFinish(f2, 5.1, actor: 1);
        AssertZonesParity(f2, "Duel2Lyon ArenaChange donut", _ => true, 185, 237, 354, 406);
        f2.Actors.Add(Cll1Fixture.Actor(25, 0x1EB02Fu, f2.Center));
        f2.Frame(6);
        CompareArena("Duel2Lyon ShrunkArena");
        AssertZonesParity(f2, "Duel2Lyon ArenaChange cleared", _ => true, 185, 237, 354, 406);
    }

    private static void Duel2LyonComplexMechanics()
    {
        using var f = DuelFixture(Duel2LyonCatalog.Definition);
        f.Change(100, a => a with { Position = f.Center + new Vector3(0, 0, 8) });
        f.Frame(0);

        // Enaero cast + SID 206 gain/lose
        BomberStart(f, 1, 20800u, actor: 1, total: 4f, point: f.Center);
        Check(f.Native.GlobalHints().Contains("Prepare to dispel!"), "Duel2 Enaero global hint");
        SetActorStatus(f, 2, 1, 206u, duration: 30, gain: true);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text.StartsWith("Dispel ") && h.Text.EndsWith('!')), "Duel2 Enaero dispel hint");
        BomberFinish(f, 4.1, actor: 1);
        SetActorStatus(f, 5, 1, 206u, gain: false);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text.StartsWith("Dispel ")), "Duel2 Enaero cleared on status lose");

        // HeartOfNature concentric 20797 -> 20798 -> 20799
        BomberStart(f, 6, 20797u, actor: 1, total: 3f, point: f.Center);
        AssertZonesParity(f, "Duel2 HeartOfNature start", _ => true, 190, 232, 359, 401);
        f.Effect(9, 20797u, source: 1); BomberFinish(f, 9.1, actor: 1);
        AssertZonesParity(f, "Duel2 HeartOfNature step 1", _ => true, 190, 232, 359, 401);
        BomberStart(f, 9.5, 20798u, actor: 1, total: 1.5f, point: f.Center);
        f.Effect(11, 20798u, source: 1); BomberFinish(f, 11.1, actor: 1);
        AssertZonesParity(f, "Duel2 HeartOfNature step 2", _ => true, 190, 232, 359, 401);
        BomberStart(f, 11.5, 20799u, actor: 1, total: 1.5f, point: f.Center);
        f.Effect(13, 20799u, source: 1); BomberFinish(f, 13.1, actor: 1);
        AssertZonesParity(f, "Duel2 HeartOfNature finished", _ => true, 190, 232, 359, 401);

        // RavenousGale 20802 + 0x1E8910 spawn & destroy
        BomberStart(f, 14, 20802u, actor: 1, total: 4f, point: f.Center);
        Check(f.Native.GlobalHints().Contains("Move a little to avoid voidzone spawning under you"), "Duel2 RavenousGale global hint");
        AssertZonesParity(f, "Duel2 RavenousGale casting", _ => true, 190, 232, 359, 401);
        f.Effect(18, 20802u, source: 1); BomberFinish(f, 18.1, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(26, 0x1E8910u, f.Center + new Vector3(4, 0, 0)));
        f.Frame(18.5);
        AssertZonesParity(f, "Duel2 RavenousGale voidzone active", _ => true, 190, 232, 359, 401);
        f.Actors.RemoveAll(a => a.Id == 26);
        f.Frame(19);
        AssertZonesParity(f, "Duel2 RavenousGale voidzone cleared", _ => true, 190, 232, 359, 401);

        // WindsPeakKB 20811 + Surecast 160 + Arm's Length 1209
        BomberStart(f, 20, 20811u, actor: 1, total: 5f, point: f.Center);
        AssertZonesParity(f, "Duel2 WindsPeakKB unimmune", p => (p - f.Center).LengthSquared() > 1f, 190, 232, 359, 401);
        SetActorStatus(f, 21, 100, 160u, duration: 6, gain: true);
        AssertZonesParity(f, "Duel2 WindsPeakKB Surecast immune", _ => true, 190, 232, 359, 401);
        SetActorStatus(f, 22, 100, 160u, gain: false);
        SetActorStatus(f, 22.5, 100, 1209u, duration: 6, gain: true);
        AssertZonesParity(f, "Duel2 WindsPeakKB ArmsLength immune", _ => true, 190, 232, 359, 401);
        SetActorStatus(f, 23, 100, 1209u, gain: false);
        f.Effect(25, 20811u, source: 1); BomberFinish(f, 25.1, actor: 1);

        // SplittingRage 20814 + Misdirection SID 1422
        BomberStart(f, 26, 20814u, actor: 1, total: 4f, point: f.Center);
        Check(f.Native.GlobalHints().Contains("Applies temporary misdirection"), "Duel2 SplittingRage global hint");
        f.Effect(30, 20814u, source: 1); BomberFinish(f, 30.1, actor: 1);
        SetActorStatus(f, 30.2, 100, 1422u, duration: 8, gain: true);
        SetActorStatus(f, 32, 100, 1422u, gain: false);

        // NaturesBlood 20795 exaflare (20795/20796 Effects)
        f.Actors.Add(Cll1Fixture.Actor(27, 0x2E8Eu, f.Center + new Vector3(0, 0, -10)) with { Rotation = 0f });
        f.Frame(33);
        f.Change(27, a => a with { Cast = f.Spell(20795u, 33.1, 4f, f.Center + new Vector3(0, 0, -10)) with { Rotation = 0f } });
        f.Frame(33.1);
        AssertZonesParity(f, "Duel2 NaturesBlood initial", _ => true, 190, 232, 359, 401);
        f.Effect(37.1, 20795u, source: 27); BomberFinish(f, 37.2, actor: 27);
        AssertZonesParity(f, "Duel2 NaturesBlood after 1st blast", _ => true, 190, 232, 359, 401);
        for (var tick = 1; tick < 7; ++tick)
        {
            f.Change(27, a => a with { Position = f.Center + new Vector3(0, 0, -10f + tick * 6f) });
            f.Effect(37.1 + tick * 1.1, 20796u, source: 27);
        }
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "NaturesBlood"), "Duel2 NaturesBlood cleared after 7");

        // DynasticFlame tether 5 + 4 orbs 0x2E8F -> clears tether + 12x 20808 clears voidzones
        f.Frame(46, packet: new MechanicEventTether(1, 5u, 100), native: () => f.Region.Tether(1, 5u, 100));
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Go to the edge and run until 4 orbs are spawned"), "Duel2 DynasticFlame hint");
        AssertZonesParity(f, "Duel2 DynasticFlame tether forbidden", _ => true, 190, 232, 359, 401);
        for (var i = 0; i < 4; ++i)
        {
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x2E8Fu, f.Center + new Vector3(i * 4 - 6, 0, 12)));
            f.Frame(47 + i * 0.5);
        }
        AssertZonesParity(f, "Duel2 DynasticFlame after 4 orbs", _ => true, 190, 232, 359, 401);
        for (var i = 0; i < 12; ++i)
            f.Effect(50 + i * 0.2, 20808u, source: (ulong)(30 + (i % 4)));
        AssertZonesParity(f, "Duel2 SpitefulFlame orbs cleared", _ => true, 190, 232, 359, 401);

        // Cold status 206 snapshot test
        using var fcold = DuelFixture(Duel2LyonCatalog.Definition, combat: false);
        fcold.Actors[0] = fcold.Actors[0] with { Statuses = [new(206u, 0, fcold.Actors[0].Id, START.AddSeconds(20))] };
        fcold.Change(1, a => a with { InCombat = true });
        fcold.Frame(1);
        Check(fcold.Native.Hints(fcold.NativeViewer).Any(h => h.Text.StartsWith("Dispel ")), "Duel2 cold Enaero status hint");
    }

    private static void Duel3SartauvoirArenaAndStandard()
    {
        foreach (var rule in Duel3SartauvoirCatalog.Definition.Rules.Where(r =>
            r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = DuelFixture(Duel3SartauvoirCatalog.Definition, !cold);
                    BomberStart(f, 0, action, actor: 1, point: f.Center + new Vector3(3, 0, -4), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(1, a => a with { Position = f.Center + new Vector3(-2, 0, 3), Rotation = 0.8f }); f.Frame(2);
                    f.Effect(3, action, source: 1); f.Frame(20); BomberFinish(f, 21, actor: 1);
                }

        using var f2 = DuelFixture(Duel3SartauvoirCatalog.Definition);
        f2.Frame(0);
        Check(f2.Source!.Arena.Center.ToVec3() == f2.Native.Center, "Duel3 center");
        for (var x = -35f; x <= 5f; x += 2.7f)
            for (var z = 125f; z <= 165f; z += 2.9f)
                Check(f2.Source.Arena.InBounds(new(x, z)) == f2.Native.Arena.Contains(new(x, 0, z), 0),
                    $"Duel3 square bounds {x:R},{z:R}");

        // TimeEruption grouped casts 20642 + 20636 (MaxCasts = 2)
        f2.Actors.Add(Cll1Fixture.Actor(21, 0x2E71u, f2.Center + new Vector3(-8, 0, -8)));
        f2.Actors.Add(Cll1Fixture.Actor(22, 0x2E71u, f2.Center + new Vector3(8, 0, 8)));
        f2.Frame(1);
        BomberStart(f2, 2, 20642u, actor: 21, total: 4f, point: f2.Center + new Vector3(-8, 0, -8));
        BomberStart(f2, 2.1, 20636u, actor: 22, total: 6f, point: f2.Center + new Vector3(8, 0, 8));
        AssertZonesParity(f2, "Duel3 TimeEruption staggered", _ => true, -34, 4, 126, 164);
        f2.Effect(6, 20642u, source: 21); BomberFinish(f2, 6.1, actor: 21);
        f2.Effect(8, 20636u, source: 22); BomberFinish(f2, 8.1, actor: 22);
    }

    private static void Duel3SartauvoirComplexMechanics()
    {
        using var f = DuelFixture(Duel3SartauvoirCatalog.Definition);
        f.Change(100, a => a with { Position = f.Center + new Vector3(4, 0, 4) });
        f.Frame(0);

        // Backdraft 20635 (ignoreImmunes: true + SDF inverted cone intersection!)
        BomberStart(f, 1, 20635u, actor: 1, total: 5f, point: f.Center);
        AssertZonesParity(f, "Duel3 Backdraft unimmune SDF", p => (p - f.Center).LengthSquared() > 1f, -34, 4, 126, 164);
        SetActorStatus(f, 2, 100, 160u, duration: 6, gain: true);
        AssertZonesParity(f, "Duel3 Backdraft ignores Surecast", p => (p - f.Center).LengthSquared() > 1f, -34, 4, 126, 164);
        SetActorStatus(f, 3, 100, 160u, gain: false);
        f.Effect(6, 20635u, source: 1); BomberFinish(f, 6.1, actor: 1);

        // Flamedive 0x2E70 Created -> 20638 Finish
        f.Actors.Add(Cll1Fixture.Actor(25, 0x2E70u, f.Center + new Vector3(-6, 0, -18)) with { Rotation = 0f });
        f.Frame(7);
        AssertZonesParity(f, "Duel3 Flamedive spawn", _ => true, -34, 4, 126, 164);
        BomberStart(f, 8, 20638u, actor: 25, total: 2f, point: f.Center + new Vector3(-6, 0, -18));
        f.Effect(10, 20638u, source: 25); BomberFinish(f, 10.1, actor: 25);
        AssertZonesParity(f, "Duel3 Flamedive cleared", _ => true, -34, 4, 126, 164);

        // Meltdown 20653 Effect -> 8x 20654 Effects
        f.Actors.Add(Cll1Fixture.Actor(26, 0x2E72u, f.Center + new Vector3(5, 0, 5)));
        f.Frame(11);
        f.Effect(12, 20653u, source: 26);
        AssertZonesParity(f, "Duel3 Meltdown spawned", _ => true, -34, 4, 126, 164);
        for (var i = 0; i < 8; ++i)
            f.Effect(13 + i * 0.5, 20654u, source: 26);
        AssertZonesParity(f, "Duel3 Meltdown cleared after 8", _ => true, -34, 4, 126, 164);

        // SearingWind 0x2E6F pre-pull + during active (Obstacle ONLY, no ForbiddenZones!)
        using (var fpre = DuelFixture(Duel3SartauvoirCatalog.Definition, combat: false))
        {
            fpre.Actors.Add(Cll1Fixture.Actor(28, 0x2E6Fu, fpre.Center + new Vector3(2, 0, 2)));
            fpre.Frame(0);
            fpre.Change(1, a => a with { InCombat = true });
            fpre.Change(100, a => a with { Position = fpre.Center + new Vector3(2, 0, 2) });
            fpre.Frame(1);
            Check(fpre.Native.Hints(fpre.NativeViewer).Any(h => h.Text == "GTFO from voidzone!"), "Duel3 pre-pull SearingWind GTFO");
            var aiPre = new AIHints();
            foreach (var c in fpre.Source!.Components) c.AddAIHints(0, fpre.Viewer, default, aiPre);
            var obsZones = fpre.Native.NavigationForHost(fpre.NativeViewer).Where(z => z.Obstacle && z.Component == "SearingWind")
                .SelectMany(z => fpre.Native.ConvertNavigation(z, fpre.Native.Center, fpre.Native.SampleRadius)).ToArray();
            Check(aiPre.ForbiddenZones.Count == 0 && !fpre.Native.NavigationForHost(fpre.NativeViewer).Any(z => !z.Obstacle && !z.Goal), "Duel3 SearingWind no forbidden zone");
            Check(obsZones.Length == 1 && aiPre.TemporaryObstacles.Count == 1, "Duel3 SearingWind emits obstacle");
            for (var x = -34f; x <= 4f; x += 2.3f)
                for (var z = 126f; z <= 164f; z += 2.7f)
                    Check(aiPre.TemporaryObstacles[0].Contains(new WPos(x, z)) == obsZones[0].Contains(new(x, 0, z)),
                        $"Duel3 SearingWind obstacle parity {x:R},{z:R}");
            fpre.Actors.RemoveAll(a => a.Id == 28);
            fpre.Frame(2);
            Check(!fpre.Native.NavigationForHost(fpre.NativeViewer).Any(z => z.Obstacle), "Duel3 SearingWind obstacle cleared");
        }

        // ThermalWave 20652 -> 20651 Effect removal
        BomberStart(f, 20, 20652u, actor: 1, total: 4f, point: f.Center);
        AssertZonesParity(f, "Duel3 ThermalWave cast", _ => true, -34, 4, 126, 164);
        f.Effect(24, 20652u, source: 1); BomberFinish(f, 24.1, actor: 1);
        AssertZonesParity(f, "Duel3 ThermalWave retained post-finish", _ => true, -34, 4, 126, 164);
        f.Effect(25, 20651u, source: 1);
        AssertZonesParity(f, "Duel3 ThermalWave cleared on 20651", _ => true, -34, 4, 126, 164);

        // BioIV poison status 18 hint-only
        SetActorStatus(f, 26, 100, 18u, duration: 15, gain: true);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Cleanse yourself fast (poison)."), "Duel3 BioIV poison hint");
        SetActorStatus(f, 27, 100, 18u, gain: false);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Cleanse yourself fast (poison)."), "Duel3 BioIV cleared");
    }

    private static void Duel6LyonArenaAndStandard()
    {
        foreach (var rule in Duel6LyonCatalog.Definition.Rules.Where(r =>
            r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide or BozjaRuleKind.TimedCastHint && r.Actions.Length != 0 && r.Component != "WildfireCrucible"))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = DuelFixture(Duel6LyonCatalog.Definition, !cold);
                    BomberStart(f, 0, action, actor: 1, point: f.Center + new Vector3(3, 0, -4), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(1, a => a with { Position = f.Center + new Vector3(-2, 0, 3), Rotation = 0.8f }); f.Frame(2);
                    f.Effect(3, action, source: 1); f.Frame(20); BomberFinish(f, 21, actor: 1);
                }

        using var f2 = DuelFixture(Duel6LyonCatalog.Definition);
        f2.Frame(0);
        Check(f2.Source!.Arena.Center.ToVec3() == f2.Native.Center, "Duel6 center");
        for (var x = 28f; x <= 72f; x += 2.7f)
            for (var z = -432f; z <= -388f; z += 2.9f)
                Check(f2.Source.Arena.InBounds(new(x, z)) == f2.Native.Arena.Contains(new(x, 0, z), 0),
                    $"Duel6 circle bounds {x:R},{z:R}");

        // FlamesMeet MaxDangerColor=1 MaxCasts=2
        f2.Actors.Add(Cll1Fixture.Actor(21, 0x31C2u, f2.Center + new Vector3(-6, 0, -6)));
        f2.Actors.Add(Cll1Fixture.Actor(22, 0x31C2u, f2.Center + new Vector3(6, 0, 6)));
        f2.Frame(1);
        BomberStart(f2, 2, 23854u, actor: 21, total: 4f, point: f2.Center + new Vector3(-6, 0, -6));
        BomberStart(f2, 2.2, 23854u, actor: 22, total: 6f, point: f2.Center + new Vector3(6, 0, 6));
        AssertZonesParity(f2, "Duel6 FlamesMeet staggered", _ => true, 29, 71, -431, -389);
        f2.Effect(6, 23854u, source: 21); BomberFinish(f2, 6.1, actor: 21);
        f2.Effect(8, 23854u, source: 22); BomberFinish(f2, 8.1, actor: 22);
    }

    private static void Duel6LyonComplexMechanics()
    {
        using var f = DuelFixture(Duel6LyonCatalog.Definition);
        f.Change(100, a => a with { Position = f.Center + new Vector3(0, 0, 8) });
        f.Frame(0);

        // OnFire 23864 Start/Finish + SID 2547 gain/lose (hint only)
        BomberStart(f, 1, 23864u, actor: 1, total: 3f, point: f.Center);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Applies On Fire to Lyon. Use Dispell to remove it"), "Duel6 OnFire cast hint");
        f.Effect(4, 23864u, source: 1); BomberFinish(f, 4.1, actor: 1);
        SetActorStatus(f, 4.2, 1, 2547u, duration: 20, gain: true);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Lyon has 'On Fire'. Use Dispell to remove it!"), "Duel6 OnFire buff hint");
        SetActorStatus(f, 6, 1, 2547u, gain: false);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text.Contains("On Fire")), "Duel6 OnFire cleared");

        // HeavenAndEarth rotating AOEs: 23855 (-30 deg) + 23857 x2 -> 4x 23858 ticks -> 24554 (+30 deg)
        f.Actors.Add(Cll1Fixture.Actor(21, 0x31C3u, f.Center));
        f.Frame(7);
        BomberStart(f, 7.1, 23855u, actor: 1, total: 4f, point: f.Center);
        BomberStart(f, 7.2, 23857u, actor: 1, total: 4f, point: f.Center);
        BomberStart(f, 7.2, 23857u, actor: 21, total: 4f, point: f.Center);
        AssertZonesParity(f, "Duel6 HeavenAndEarth initial", _ => true, 29, 71, -431, -389);
        f.Effect(11.1, 23855u, source: 1); BomberFinish(f, 11.2, actor: 1);
        f.Effect(11.2, 23857u, source: 21); BomberFinish(f, 11.3, actor: 21);
        for (var tick = 0; tick < 3; ++tick)
        {
            f.Effect(12.4 + tick * 1.2, 23858u, source: 1);
            f.Effect(12.4 + tick * 1.2, 23858u, source: 21);
            AssertZonesParity(f, $"Duel6 HeavenAndEarth tick {tick}", _ => true, 29, 71, -431, -389);
        }
        f.Effect(16.0, 23858u, source: 1);
        f.Effect(16.0, 23858u, source: 21);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "HeavenAndEarth"), "Duel6 HeavenAndEarth cleared after 4");

        // HeartOfNatureConcentric 23845 -> 23846 -> 23847
        BomberStart(f, 17, 23845u, actor: 1, total: 3f, point: f.Center);
        AssertZonesParity(f, "Duel6 Concentric start", _ => true, 29, 71, -431, -389);
        f.Effect(20, 23845u, source: 1); BomberFinish(f, 20.1, actor: 1);
        BomberStart(f, 20.5, 23846u, actor: 1, total: 1.5f, point: f.Center);
        f.Effect(22, 23846u, source: 1); BomberFinish(f, 22.1, actor: 1);
        BomberStart(f, 22.5, 23847u, actor: 1, total: 1.5f, point: f.Center);
        f.Effect(24, 23847u, source: 1); BomberFinish(f, 24.1, actor: 1);
        AssertZonesParity(f, "Duel6 Concentric finished", _ => true, 29, 71, -431, -389);

        // TasteOfBloodAndDuelOrDie (23836 + 23843 shared 23836 with WildfireCrucible Enrage)
        BomberStart(f, 25, 23836u, actor: 1, total: 6f, point: f.Center);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Get hit by 1 Duel or Die Taste Of Blood"), "Duel6 DuelOrDie hint");
        Check(f.Native.Casts.Any(c => c.Rule.Component == "WildfireCrucible" && c.Rule.Hint == "Enrage!"), "Duel6 WildfireCrucible active simultaneously");
        AssertZonesParity(f, "Duel6 TasteOfBlood DuelOrDie flipped", _ => true, 29, 71, -431, -389);
        BomberFinish(f, 27, actor: 1);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Get hit by 1 Duel or Die Taste Of Blood"), "Duel6 DuelOrDie survives 23836 Finish");
        BomberStart(f, 28, 23843u, actor: 1, total: 2f, point: f.Center);
        f.Effect(30, 23843u, source: 1); BomberFinish(f, 30.1, actor: 1);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text.Contains("Duel or Die")), "Duel6 DuelOrDie cleared on 23843 Finish");

        // WindsPeakKB 23850 + Surecast 160 + SplittingRage 23863 + SID 2936
        BomberStart(f, 31, 23850u, actor: 1, total: 5f, point: f.Center);
        AssertZonesParity(f, "Duel6 WindsPeakKB unimmune", p => (p - f.Center).LengthSquared() > 1f, 29, 71, -431, -389);
        SetActorStatus(f, 32, 100, 160u, duration: 6, gain: true);
        AssertZonesParity(f, "Duel6 WindsPeakKB immune", _ => true, 29, 71, -431, -389);
        SetActorStatus(f, 33, 100, 160u, gain: false);
        f.Effect(36, 23850u, source: 1); BomberFinish(f, 36.1, actor: 1);

        BomberStart(f, 37, 23863u, actor: 1, total: 4f, point: f.Center);
        Check(f.Native.GlobalHints().Contains("Applies temporary misdirection"), "Duel6 SplittingRage global hint");
        f.Effect(41, 23863u, source: 1); BomberFinish(f, 41.1, actor: 1);
        SetActorStatus(f, 41.2, 100, 2936u, duration: 8, gain: true);
        SetActorStatus(f, 43, 100, 2936u, gain: false);

        // NaturesBlood 23848 exaflare
        f.Actors.Add(Cll1Fixture.Actor(27, 0x31C4u, f.Center + new Vector3(0, 0, -10)) with { Rotation = 0f });
        f.Frame(44);
        f.Change(27, a => a with { Cast = f.Spell(23848u, 44.1, 4f, f.Center + new Vector3(0, 0, -10)) with { Rotation = 0f } });
        f.Frame(44.1);
        AssertZonesParity(f, "Duel6 NaturesBlood initial", _ => true, 29, 71, -431, -389);
        f.Effect(48.1, 23848u, source: 27); BomberFinish(f, 48.2, actor: 27);
        for (var tick = 1; tick < 7; ++tick)
        {
            f.Change(27, a => a with { Position = f.Center + new Vector3(0, 0, -10f + tick * 6f) });
            f.Effect(48.1 + tick * 1.1, 23849u, source: 27);
        }
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "NaturesBlood"), "Duel6 NaturesBlood cleared after 7");
    }
}
