using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunDawntrailFamily(Action<string, Action> run)
    {
        RunQuestControlBatch(run);
        RunQuestActors(run);
        RunImmaculateWarrior(run);
        RunPhronesis(run);
        RunMagitekVanguard(run);
        RunVariantDrakes(run);
        RunThorneKnight(run);
        RunEnenra(run);
        RunMerchantsTale(run);
        RunMerchantPari(run);
        RunMerchantDarya(run);
        RunMerchantSword(run);
        RunYozakura(run);
        RunGorai(run);
        RunShishio(run);
        RunMoko(run);
        RunGeryon(run);
        RunSilkie(run);
        RunGladiator(run);
        RunZeless(run);
        RunSlice(run);
        RunForkedMagicExtreme(run);
        RunForkedAevis(run);
        RunForkedNormalNecrophobia(run);
        RunForkedNormalAevis(run);
        RunForkedNormalSword(run);
        RunArdbert(run);
        RunAwaern(run);
        RunAlZahbi(run);
        RunQuestZenos(run);
        RunRoleDefenseBatch(run);
        RunCrescentCEBatch(run);
        RunDawntrailQuestBatch(run);
        run("Dawntrail family source Father BurningSun all circles first nine sticky raw clock and cross caster Effect", DawntrailBurningSunEvents);
        foreach (var name in new[] { "FancyBladeworkBattleBreaker", "GloryBlaze", "CoiledStrike", "MorningStars", "TheThrill1", "TheThrill2" })
            run($"Dawntrail family source Father integrated {name} hot cold ordinary Finish damage and towers", () => FatherStandard(name));
        run("Dawntrail family source Father integrated all ten components raw queues Fire actor generations and Brawl dynamic wall immunity", FatherIntegrated);
        run("Dawntrail family source Father ordinary unmatched Finish preserves single actions and consumes grouped first caster", FatherWrongFinish);
        run("Dawntrail family source Father cone ULP boundary and Fire independent obstacle insertion order", FatherBoundaries);
        run("Dawntrail family source Father independent towers live Raid64 dead and current generation soakers", FatherTowers);
        run("Dawntrail family source Brotherhood timeline raw rotation quantized position clears all only actual Effect", BrotherhoodRoaringEvents);
        run("Dawntrail family source Brotherhood Sublime six visible raw Effect FIFO cross caster ordinary Finish", BrotherhoodSublimeEvents);
        run("Dawntrail family source Brotherhood NobleTrail locked raw line zero length primary targetability and watched Finish", BrotherhoodNobleEvents);
        foreach (var father in new[] { true, false })
            foreach (var query in new[] { true, false })
                run($"Dawntrail family source {(father ? "Father" : "Brotherhood")} cone cross FIFO sticky query={query}",
                    () => DawntrailDualStrikeEvents(father, query));
    }

    private static CastrumFixture FatherFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: AFatherFirstCatalog.Definition) { ContentFinderOverride = 828 };
        for (var i = 0; i < 8; ++i) f.Change((ulong)(100 + i), a => a with { HitboxRadius = .5f });
        return f;
    }

    private static void FatherStandard(string name)
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = FatherFixture(!cold);
            f.Frame(0);
            Check(f.Source != null, "Father actual source module loads at client CFC828/T1210");
            var rule = AFatherFirstCatalog.Definition.Rules.Single(r => r.Component == name);
            f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], .1, point: f.Center + Vector3.UnitX * 3) });
            f.Frame(.1);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.2); }
            f.Effect(.3, rule.Actions[0]);
            Check(f.Native.Casts.Any(c => c.Rule == rule), "Father Effect cannot finish standard cast");
            f.Change(20, a => a with { Cast = null }); f.Frame(.4);
            Check(!f.Native.Casts.Any(c => c.Rule == rule), "Father standard actual ordinary Finish");
            if (rule.Actions.Length > 1)
            {
                f.Change(20, a => a with { Cast = f.Spell(rule.Actions[1], .5) }); f.Frame(.5);
                f.Change(20, a => a with { Cast = null }); f.Frame(.6);
            }
        }
    }

    private static void FatherIntegrated()
    {
        using var f = FatherFixture(); f.Frame(0);
        Check(f.Source!.Components.Count() == 10, "Father ten real components, no metadata grouping substitution");
        f.Change(20, a => a with { Cast = f.Spell(36390, .1, total: 9, point: new(1.001f, 777, 49.137f)) }); f.Frame(.1);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(35421, .2, total: 2, point: f.Center) });
        f.Frame(.2);
        Check(f.Native.FatherDual.Aoes.Count == 2 && f.Native.FatherDual.Aoes[0].Risky
            && f.Native.FatherDual.Aoes[1].Risky, "Father reordered original cross retains risk from its earlier head query");
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        Check(f.Native.FatherDual.Aoes.Count == 1, "Father different caster Finish consumes queue head");
        f.Change(21, a => a with { Cast = null }); f.Frame(.4);
        for (var i = 0; i < 12; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(300 + i), 0x233C, f.Center)
                with { Cast = f.Spell(i % 2 == 0 ? 36409u : 36410u, .5, point: f.Center + Vector3.UnitX * (i + .137f)) });
        f.Frame(.5);
        Check(f.Native.FatherSun.Aoes.Count == 12 && f.Native.FatherSun.Aoes.Take(9).All(a => a.Danger),
            "Father integrated BurningSun publishes all twelve circles and first nine danger");
        f.Effect(.6, 36412);
        f.Actors.Add(Cll1Fixture.Actor(400, 0x1E8D9B, f.Center + Vector3.UnitZ * 19));
        f.Actors.Add(Cll1Fixture.Actor(401, 0x1E8D9B, f.Center - Vector3.UnitX * 5) with { EventState = 7 });
        f.Frame(.7);
        f.Change(100, a => a with { Position = f.Center, Rotation = .37f });
        f.Change(20, a => a with { Cast = f.Spell(36397, .8) }); f.Frame(.8);
        void CompareBrawl()
        {
            var source = f.Source!.Components.OfType<GenericKnockback>().Single();
            var expected = source.CalculateMovements(0, f.Viewer);
            var actual = f.Native.FatherMovements(f.NativeViewer).ToArray();
            Check(expected.Select(m => (m.from.ToVec3(), m.to.ToVec3())).SequenceEqual(actual),
                "Father Brawl exact current-player origin facing stop-wall and immunity");
            Check(source.ActiveKnockbacks(0, f.Viewer)[0].Activation == f.Native.FatherBrawlActivation,
                "Father Brawl raw NPC clock plus .9d");
            var sink = new MechanicDrawSink(new());
            using (MechanicDrawSink.Install(sink)) source.DrawArenaForeground(0, f.Viewer);
            var markers = sink.Commands.OfType<MechanicDrawActorMarker>().ToArray();
            var projected = actual.Select(m => f.Native.FatherBrawlMarker(m, f.Viewer.Rotation.Rad))
                .Where(m => m.HasValue).Select(m => m!.Value).ToArray();
            Check(markers.Length == projected.Length, "Father Brawl projected actor count");
            for (var i = 0; i < markers.Length; ++i)
                Check(markers[i].Position.ToVec3() == projected[i].Position
                    && markers[i].Rotation.Rad == projected[i].Direction && markers[i].InsideBounds == projected[i].Inside,
                    "Father Brawl exact source actor marker location facing and fill");
        }
        CompareBrawl();
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 10, Rotation = 1.7f }); f.Frame(.9); CompareBrawl();
        f.Change(100, a => a with { Statuses = [new(160, 0, 1, START.AddSeconds(30)) { SlotIndex = 59 }] }); f.Frame(1); CompareBrawl();
        f.Change(100, a => a with { Statuses = [] }); f.Frame(1.1); CompareBrawl();
        f.Effect(1.2, 36398); CompareBrawl();
        f.Change(20, a => a with { Cast = null }); f.Frame(1.3); CompareBrawl();
        f.Effect(1.4, 36397);
        Check(f.Native.FatherBrawlActivation == default && !f.Native.FatherMovements(f.NativeViewer).Any(),
            "Father only watched36397 Effect clears Brawl, neither36398 nor Finish");
        f.Actors.RemoveAll(a => a.Id == 400); f.Frame(1.5);
        f.Actors.Add(Cll1Fixture.Actor(400, 0x1E8D9B, f.Center - Vector3.UnitZ * 6)); f.Frame(1.6);
        f.Change(401, a => a with { EventState = 0, Dead = true, Targetable = false }); f.Frame(1.7);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "FireVoidzone") == 2,
            "Father Fire ignores dead/untargetable and retains source event-state-only filter after generation replacement");
        f.Change(1, a => a with { Dead = true }); f.Frame(1.8);
        Check(!f.Native.Active && f.Native.FatherSun.Aoes.Count == 0 && f.Native.FatherDual.Aoes.Count == 0,
            "Father completion releases custom queues");
    }

    private static void FatherWrongFinish()
    {
        foreach (var name in new[] { "FancyBladeworkBattleBreaker", "GloryBlaze", "CoiledStrike", "MorningStars", "TheThrill1", "TheThrill2" })
        {
            using var f = FatherFixture(); f.Frame(0);
            var rule = AFatherFirstCatalog.Definition.Rules.Single(r => r.Component == name);
            f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], .1) }); f.Frame(.1);
            var wrong = new ActorCastInfo { Action = new(ActionType.Spell, 999) };
            foreach (var component in f.Source!.Components)
                component.OnCastFinished(f.Session.World.Actors.Find(20)!, wrong);
            f.Native.Finish(f.Native.Actors[20], f.Spell(999, .1));
            Check(f.Native.Casts.Any(c => c.Rule == rule) == (name != "MorningStars"),
                $"Father {name} unmatched Finish honors actual base-class contract");
            f.Compare();
        }
    }

    private static void FatherTowers()
    {
        using var f = FatherFixture(); f.Frame(0);
        for (ulong id = 100; id < 108; ++id)
            f.Change(id, a => a with { Position = f.Center - Vector3.UnitZ * 10 });
        f.Change(20, a => a with { Cast = f.Spell(38817, .1, point: f.Center) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(36420, .1, point: f.Center + Vector3.UnitX * 8) });
        f.Actors.Add(Cll1Fixture.Actor(500, 0x1234, f.Center));
        f.Party.Add(new(63, "", 500));
        f.Frame(.1);
        Check(f.Native.Towers.Length == 2 && f.Native.NumInside(f.Native.Towers[0]) == 1
            && f.Native.NumInside(f.Native.Towers[1]) == 0, "Father both independent tower lists count slot63 allied NPC");
        f.Change(500, a => a with { Dead = true }); f.Frame(.2);
        Check(f.Native.NumInside(f.Native.Towers[0]) == 0, "Father dead original soaker removed dynamically");
        f.Change(500, a => a with { Dead = false }); f.Party.RemoveAll(p => p.Slot == 63); f.Frame(.3);
        Check(f.Native.NumInside(f.Native.Towers[0]) == 0, "Father non-Party living NPC cannot soak");
        f.Party.Add(new(23, "", 500)); f.Frame(.4);
        Check(f.Native.NumInside(f.Native.Towers[0]) == 1, "Father joining Party immediately changes tower count");
        var old = f.Native.Actors[500];
        f.Actors.RemoveAll(a => a.Id == 500); f.Frame(.5);
        f.Actors.Add(Cll1Fixture.Actor(500, 0x1234, f.Center + Vector3.UnitX * 8)); f.Frame(.6);
        Check(!ReferenceEquals(old, f.Native.Actors[500]) && f.Native.NumInside(f.Native.Towers[0]) == 0
            && f.Native.NumInside(f.Native.Towers[1]) == 1, "Father current generation changes independent tower occupancy");
        f.Change(20, a => a with { Cast = null }); f.Frame(.7);
        Check(f.Native.Towers.Length == 1 && f.Native.Towers[0].Rule.Component == "TheThrill2",
            "Father one tower watched Finish cannot consume the other component");
    }

    private static void FatherBoundaries()
    {
        using var f = FatherFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(36407, .1) with { Rotation = 0 } }); f.Frame(.1);
        var point = new Vector3(5.795554161071777f, 0, 50.552913665771484f);
        var source = f.Source!.Components.OfType<GenericAOEs>().Single(c => c.GetType().Name == "CoiledStrike");
        var expected = source.ActiveAOEs(0, f.Viewer)[0].Check(new(point.X, point.Z));
        var cast = f.Native.Casts.Single(c => c.Rule.Component == "CoiledStrike");
        Check(!expected && cast.Contains(point) == expected, "Father exact half-angle Check outside one-ULP boundary");
        f.Actors.Add(Cll1Fixture.Actor(400, 0x1E8D9B, f.Center + Vector3.UnitZ * 9) with { Rotation = .713f });
        f.Actors.Add(Cll1Fixture.Actor(401, 0x1E8D9B, f.Center - Vector3.UnitX * 5));
        f.Actors.Add(Cll1Fixture.Actor(402, 0x1E8D9B, f.Center + Vector3.UnitX * 7));
        f.Frame(.2);
        var ai = new AIHints();
        foreach (var component in f.Source.Components) component.AddAIHints(0, f.Viewer, default, ai);
        var obstacles = f.Native.NavigationForHost(f.NativeViewer).Where(z => z.Obstacle).ToArray();
        Check(ai.TemporaryObstacles.Count == 3 && obstacles.Length == 3, "Father voidzones are temporary obstacles");
        for (var i = 0; i < obstacles.Length; ++i)
            for (var x = -20f; x < 20; x += 2.713f)
                Check(ai.TemporaryObstacles[i].Distance(new(x, 49)) == obstacles[i].Distance(x, 49),
                    "Father independent original obstacle list order and exact SDF");
    }

    private static void DawntrailBurningSunEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new BossMod.Dawntrail.Quest.MSQ.AFatherFirst.AFatherFirst(
            f.Session.World, f.Session.World.Actors.Find(1)!);
        var sourceType = typeof(BossModule).Assembly.GetType(
            "BossMod.Dawntrail.Quest.MSQ.AFatherFirst.BurningSun", true)!;
        var source = (GenericAOEs)Activator.CreateInstance(sourceType, BYREGOT_FLAGS, null, [module], null)!;
        var native = new DawntrailBurningSun();
        var caster = f.Session.World.Actors.Find(20)!;
        for (var i = 0; i < 12; ++i)
        {
            var action = i % 2 == 0 ? 36409u : 36410u;
            var spell = new ActorCastInfo { Action = new(ActionType.Spell, action), TotalTime = 1.5f,
                Location = new(i + .137f, 777, -238.271f) };
            source.OnCastStarted(caster, spell);
            native.Start(action, spell.Location, START.AddSeconds(1.5f + .3f + 4d));
            CompareHeavyFlightAoes(source, native.Visible().ToArray(), f);
            Check(native.Aoes.Count == i + 1, "BurningSun must return all circles, not only nine");
        }
        for (var i = 0; i < 14; ++i)
        {
            var action = i == 0 ? 999u : i % 2 == 0 ? 36411u : 36412u;
            source.OnEventCast(f.Viewer, new(new(ActionType.Spell, action), 999, 0, 0, default, 0, 0, default));
            native.Effect(action);
            CompareHeavyFlightAoes(source, native.Visible().ToArray(), f);
        }
        Check(native.Aoes.Count == 0, "BurningSun cross caster FIFO drains without inferred timeouts");
    }

    private static GenericAOEs BrotherhoodComponent(BossModule module, string name)
    {
        var type = typeof(BossModule).Assembly.GetType("BossMod.Dawntrail.Quest.MSQ.TheFeatOfBrotherhood." + name, true)!;
        return (GenericAOEs)Activator.CreateInstance(type, BYREGOT_FLAGS, null, [module], null)!;
    }

    private static void BrotherhoodRoaringEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new BossMod.Dawntrail.Quest.MSQ.TheFeatOfBrotherhood.TheFeatOfBrotherhood(
            f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = BrotherhoodComponent(module, "RoaringStarRect");
        var native = new BrotherhoodRoaringStar();
        var caster = f.Session.World.Actors.Find(20)!;
        foreach (var id in new ushort[] { 1, 0x1E46, 0x1E46, 0x1E46 })
        {
            source.OnActorPlayActionTimelineEvent(caster, id);
            native.Timeline(id, caster.Position.ToVec3(), caster.Rotation.Rad, START);
            CompareHeavyFlightAoes(source, native.Aoes, f);
        }
        Check(native.Aoes.Count == 3, "Brotherhood timeline appends duplicates, no action or OID inference");
        source.OnCastFinished(caster, new() { Action = new(ActionType.Spell, 39302) });
        CompareHeavyFlightAoes(source, native.Aoes, f);
        foreach (var action in new[] { 999u, 39302u, 39302u })
        {
            source.OnEventCast(f.Viewer, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
            native.Effect(action); CompareHeavyFlightAoes(source, native.Aoes, f);
        }
        Check(native.Aoes.Count == 0, "Brotherhood any watched Effect clears whole timeline list");
    }

    private static void BrotherhoodSublimeEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new BossMod.Dawntrail.Quest.MSQ.TheFeatOfBrotherhood.TheFeatOfBrotherhood(
            f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = BrotherhoodComponent(module, "SublimeHeat");
        var native = new BrotherhoodSublimeHeat();
        var caster = f.Session.World.Actors.Find(20)!;
        for (var i = 0; i < 9; ++i)
        {
            source.OnEventCast(caster, new(new(ActionType.Spell, 37206), 0, 0, 0, default, 0, 0, default));
            native.Effect(37206, caster.Position.ToVec3(), START);
            CompareHeavyFlightAoes(source, native.Visible().ToArray(), f);
            Check(native.Visible().Count() == Math.Min(6, i + 1), "Brotherhood visible prefix capped at six without discarding pending");
        }
        var hidden = native.Aoes[6];
        source.OnEventCast(caster, new(new(ActionType.Spell, 37176), 0, 0, 0, default, 0, 0, default));
        native.Effect(37176, caster.Position.ToVec3(), START);
        CompareHeavyFlightAoes(source, native.Visible().ToArray(), f);
        for (var i = 0; i < 11; ++i)
        {
            var action = i == 0 ? 999u : 37176u;
            source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, action) });
            native.Finish(action); CompareHeavyFlightAoes(source, native.Visible().ToArray(), f);
            if (i == 1) Check(native.Visible().Last() == hidden, "Brotherhood hidden original AOE promoted intact");
        }
        Check(native.Aoes.Count == 0, "Brotherhood watched ordinary Finish drains and empty Finish is harmless");
    }

    private static void BrotherhoodNobleEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var primary = f.Session.World.Actors.Find(1)!;
        using var module = new BossMod.Dawntrail.Quest.MSQ.TheFeatOfBrotherhood.TheFeatOfBrotherhood(f.Session.World, primary);
        var source = BrotherhoodComponent(module, "NobleTrail");
        var native = new BrotherhoodNobleTrail();
        var caster = f.Session.World.Actors.Find(20)!;
        var at = 0d;
        foreach (var point in new[] { new WPos(1.001f, -239.137f), caster.Position })
        {
            var spell = new ActorCastInfo { Action = new(ActionType.Spell, 37218), TotalTime = 3,
                Location = new(point.X, 777, point.Z), Rotation = new(2.71f) };
            source.OnCastStarted(caster, spell);
            native.Start(37218, caster.Position.ToVec3(), spell.Location, f.Session.World.CurrentTime.AddSeconds(3f + .3f));
            CompareHeavyFlightAoes(source, native.Visible(primary.IsTargetable).ToArray(), f);
            source.OnEventCast(caster, new(new(ActionType.Spell, 37218), 0, 0, 0, default, 0, 0, default));
            CompareHeavyFlightAoes(source, native.Visible(primary.IsTargetable).ToArray(), f);
            source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, 999) });
            native.Finish(999); CompareHeavyFlightAoes(source, native.Visible(primary.IsTargetable).ToArray(), f);
            f.Change(1, a => a with { Targetable = false }); f.Frame(at += .1);
            Check(!native.Visible(false).Any() && native.Aoes.Length == 1, "Brotherhood untargetable hides rather than clears locked AOE");
            CompareHeavyFlightAoes(source, native.Visible(primary.IsTargetable).ToArray(), f);
            f.Change(1, a => a with { Targetable = true }); f.Frame(at += .1);
            CompareHeavyFlightAoes(source, native.Visible(primary.IsTargetable).ToArray(), f);
            source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, 37218) });
            native.Finish(37218); CompareHeavyFlightAoes(source, native.Visible(primary.IsTargetable).ToArray(), f);
        }
    }

    private static void DawntrailDualStrikeEvents(bool father, bool query)
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var prefix = "BossMod.Dawntrail.Quest.MSQ." + (father ? "AFatherFirst" : "TheFeatOfBrotherhood");
        var assembly = typeof(BossModule).Assembly;
        var moduleType = assembly.GetType(prefix + "." + (father ? "AFatherFirst" : "TheFeatOfBrotherhood"), true)!;
        using var module = (BossModule)Activator.CreateInstance(moduleType, [f.Session.World, f.Session.World.Actors.Find(1)!])!;
        var componentType = assembly.GetType(prefix + "." + (father ? "DualBlowsSteeledStrike" : "DualPyresSteelfoldStrike"), true)!;
        var source = (GenericAOEs)Activator.CreateInstance(componentType, BYREGOT_FLAGS, null, [module], null)!;
        uint[] cones = father ? [35421, 35422, 35423, 35424] : [37310, 37311, 37179, 37180];
        uint[] crosses = father ? [36390, 36392] : [37183];
        var native = new DawntrailDualStrike(cones, crosses);
        var caster = f.Session.World.Actors.Find(20)!;
        void Compare(bool publish)
        {
            if (publish) CompareHeavyFlightAoes(source, native.Visible().ToArray(), f);
            else CompareHeavyFlightAoes(source, native.Aoes, f, query: false);
        }
        void Start(uint action, float duration, float rotation)
        {
            var spell = new ActorCastInfo { Action = new(ActionType.Spell, action), TotalTime = duration,
                Location = new(1.001f, 777, -239.137f), Rotation = new(rotation) };
            source.OnCastStarted(caster, spell);
            // The queue accepts its caller's raw NPC activation, not a timer of its own.
            native.Start(action, spell.Location, rotation, START.AddSeconds(duration + .3f));
            Compare(query);
        }
        void Finish(uint action)
        {
            // The source consumes the head even if a different caster finished.
            source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, action) });
            native.Finish(action); Compare(query);
        }
        Start(crosses[0], 9, .713f);
        Start(cones[0], 2, -1.17f);
        Check(native.Aoes[0].Activation < native.Aoes[1].Activation, "Second cone sorts even a preceding cross");
        Start(crosses[^1], 1, 2.41f);
        Check(native.Aoes[^1].Activation < native.Aoes[0].Activation, "Cross append must not sort");
        Start(cones[^1], .5f, -.43f);
        Check(native.Aoes.Count == 4 && native.Aoes[^1].Activation < native.Aoes[0].Activation,
            "Third and later cone arrivals must not globally sort");
        var last = native.Aoes[^1];
        Start(999, 20, 0);
        Finish(999);
        Check(native.Aoes.Count == 4, "Unknown Start and Finish preserve queue");
        // Effects are deliberately not forwarded to Finish by this mechanism.
        source.OnEventCast(caster, new(new(ActionType.Spell, cones[0]), 0, 0, 0, default, 0, 0, default));
        Compare(query);
        for (var i = 0; i < 3; ++i) Finish(crosses[0]);
        Check(ReferenceEquals(last, native.Aoes.Single()), "Hidden original instance promoted intact");
        Compare(true);
        Start(cones[1], 20, 1.2f);
        Compare(true);
        Check(native.Aoes[0].Danger, "Head becomes danger after queried multi-item list");
        Finish(cones[0]);
        Finish(cones[0]);
        Finish(cones[0]);
        Check(native.Aoes.Count == 0, "FIFO drains and empty Finish stays empty");
    }
}
