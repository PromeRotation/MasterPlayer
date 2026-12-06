using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunDawntrailQuestBatch(Action<string, Action> run)
    {
        foreach (var definition in DawntrailQuestCatalog.Definitions)
        {
            run($"Dawntrail quest batch source {definition.Key} exact arena", () => DawntrailBatchArena(definition));
            run($"Dawntrail quest batch source {definition.Key} standard instances parameters activation and Finish",
                () => DawntrailBatchStandard(definition));
        }
        foreach (var query in new[] { true, false })
        {
            run($"Dawntrail quest batch source Gwyddrud Violet query={query} sticky promotion",
                () => DawntrailBatchVoltage(query));
            run($"Dawntrail quest batch source Tturuhhetso Flame query={query} created FIFO",
                () => DawntrailBatchFlames(query));
        }
        run("Dawntrail quest batch source Viper Swoop axis deduplication hidden prefix and cross caster Effect", DawntrailBatchSwoop);
        foreach (var outside in new[] { false, true })
            run($"Dawntrail quest batch source Viper concentric outside={outside} stage counter Update cache",
                () => DawntrailBatchConcentric(outside));
        run("Dawntrail quest batch source Viper rotating empty Effect counter future order and Update cache", DawntrailBatchRotating);
        run("Dawntrail quest batch source Brotherhood independent Lay ninth mixed Effect and Heart first caster", DawntrailBatchBrotherhood);
        run("Dawntrail quest batch source Tturuhhetso Firestorm prefix deadline sort and unmatched Finish", DawntrailBatchTimewindow);
        run("Dawntrail quest batch source Brotherhood integrated timeline Dual Sublime Noble and cleanup", DawntrailBatchBrotherhoodQueues);
        run("Dawntrail quest batch source Gwyddrud integrated Voltage and KB dynamic circles immunity", DawntrailBatchGwyddrud);
        run("Dawntrail quest batch source Tturuhhetso integrated creation line TB icon arbitrary Director and orbs", DawntrailBatchTturuhhetso);
        run("Dawntrail quest batch source Viper integrated independent concentric rotating Swoop and current clock", DawntrailBatchViper);
        run("Dawntrail quest batch source shared cold activation current casts creation callbacks and completion", DawntrailBatchCold);
        run("Dawntrail quest batch source Tturuhhetso NPC Created and unmatched line Finish counter", DawntrailBatchTturInputs);
    }

    private static void DawntrailBatchArena(BozjaDefinition definition)
    {
        using var f = DawntrailBatchFixture(definition);
        f.Frame(0, compare: false);
        var bounds = f.Source!.Arena.Bounds;
        if (bounds is ArenaBoundsCustom custom && Environment.GetEnvironmentVariable("DTQUEST_ARENA_EXPORT") is { } output)
        {
            Directory.CreateDirectory(output);
            var parts = custom.Polygon.Parts.Select(p => p.Vertices.Select(v => new[] { v.X, v.Z }).ToArray()).ToArray();
            File.WriteAllText(Path.Combine(output, definition.Key + ".json"),
                System.Text.Json.JsonSerializer.Serialize(new { Center = new[] { custom.Center.X, custom.Center.Z },
                    bounds.Radius, Parts = parts }));
        }
        Check(bounds.Radius == f.Native.SampleRadius, $"Batch radius source={bounds.Radius:R} native={f.Native.SampleRadius:R}");
        for (var x = f.Center.X - 23; x < f.Center.X + 23; x += .371f)
            for (var z = f.Center.Z - 23; z < f.Center.Z + 23; z += .417f)
                Check(bounds.Contains(new(x - f.Source.Arena.Center.X, z - f.Source.Arena.Center.Z))
                    == f.Native.Arena.Contains(new(x, 0, z), 0), $"Batch arena exact predicate {definition.Key} {x:R}/{z:R}");
    }

    private static CastrumFixture DawntrailBatchFixture(BozjaDefinition definition, bool combat = true)
    {
        var cfc = definition.Key switch
        {
            "TheFeatOfBrotherhood" => 982,
            "Gwyddrud" => 998,
            "Tturuhhetso" => 1009,
            "VengeanceOfTheViper" => 1002,
            _ => throw new InvalidOperationException(definition.Key),
        };
        var f = new CastrumFixture(combat, alliance: definition) { ContentFinderOverride = (ushort)cfc };
        for (var i = 0; i < 8; ++i) f.Change((ulong)(100 + i), a => a with { HitboxRadius = .5f });
        return f;
    }

    private static void DawntrailBatchStandard(BozjaDefinition definition)
    {
        using var f = DawntrailBatchFixture(definition);
        f.Frame(0);
        Check(f.Source != null && f.Source.Components.Count() == definition.Rules.Length, "Batch source real active component coverage");
        var time = .1;
        foreach (var rule in definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Spread
            or BozjaRuleKind.Stack or BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster))
        {
            if (rule.Component is "LayOfTheSun" or "Firestorm") continue;
            foreach (var action in rule.Actions)
            {
                f.Change(20, a => a with { Cast = f.Spell(action, time, target: 100, point: f.Center + new Vector3(2.137f, 0, 3.271f)) });
                f.Frame(time);
                time += .1;
                f.Effect(time, action);
                time += .1;
                f.Change(20, a => a with { Cast = null });
                f.Frame(time);
                time += .1;
            }
        }
    }

    private static (BossModule Module, GenericAOEs Component) DawntrailBatchComponent(CastrumFixture f, string moduleName, string component)
    {
        var ns = moduleName switch
        {
            "Gwyddrud" => "MSQ.TheProtectorAndTheDestroyer.Gwyddrud",
            "Tturuhhetso" => "MSQ.TheWarmthOfTheFamily.Tturuhhetso",
            "VengeanceOfTheViper" => "Job.Viper.VengeanceOfTheViper",
            _ => throw new InvalidOperationException(moduleName),
        };
        var prefix = "BossMod.Dawntrail.Quest." + ns;
        var assembly = typeof(BossModule).Assembly;
        var type = assembly.GetType(prefix + "." + moduleName, true)!;
        var module = (BossModule)Activator.CreateInstance(type, [f.Session.World, f.Session.World.Actors.Find(1)!])!;
        var source = (GenericAOEs)Activator.CreateInstance(assembly.GetType(prefix + "." + component, true)!,
            BYREGOT_FLAGS, null, [module], null)!;
        return (module, source);
    }

    private static void DawntrailBatchVoltage(bool query)
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = DawntrailBatchComponent(f, "Gwyddrud", "VioletVoltage");
        using (module)
        {
            var native = new GwyddrudVioletVoltage();
            var caster = f.Session.World.Actors.Find(20)!;
            foreach (var rotation in new[] { 0f, MathF.PI, MathF.PI * .5f, -.713f })
            {
                var spell = new ActorCastInfo { Action = new(ActionType.Spell, 38220), TotalTime = 3,
                    Location = new(1.137f, 777, -239.271f), Rotation = new(rotation) };
                source.OnCastStarted(caster, spell);
                native.Start(38220, spell.Location, rotation, START.AddSeconds(3f + .3f + 6d));
                CompareHeavyFlightAoes(source, query ? native.Visible().ToArray() : native.Aoes, f, query);
            }
            for (var i = 0; i < 6; ++i)
            {
                source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 38221), 0, 0, 0, default, 0, 0, default));
                native.Effect(38221);
                CompareHeavyFlightAoes(source, native.Visible().ToArray(), f);
            }
        }
    }

    private static void DawntrailBatchFlames(bool query)
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = DawntrailBatchComponent(f, "Tturuhhetso", "FlameBlast");
        using (module)
        {
            var native = new TturuhhetsoFlameBlast();
            f.Actors.Add(Cll1Fixture.Actor(30, 0x4639, new(1.137f, 0, -239.271f)));
            f.Frame(.1, compare: false);
            var ball = f.Session.World.Actors.Find(30)!;
            for (var i = 0; i < 12; ++i)
            {
                source.OnActorCreated(ball);
                native.Created(ball.OID, ball.Position.ToVec3(), ball.Rotation.Rad, f.Session.World.CurrentTime);
                CompareHeavyFlightAoes(source, query ? native.Visible().ToArray() : native.Aoes, f, query);
            }
            for (var i = 0; i < 14; ++i)
            {
                source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, 40580) });
                native.Finish(40580);
                CompareHeavyFlightAoes(source, native.Visible().ToArray(), f);
            }
        }
    }

    private static void DawntrailBatchSwoop()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = DawntrailBatchComponent(f, "VengeanceOfTheViper", "SwoopingFrenzy2");
        using (module)
        {
            var native = new ViperSwoopingFrenzy();
            foreach (var (action, x, z) in new[] { (38728u, 0f, 0f), (38728u, 0f, 0f),
                (38730u, 1f, 1f), (38730u, 1.001f, 1f), (38730u, 7f, 9f), (38728u, 0f, 0f) })
            {
                var spell = new ActorCastInfo { Action = new(ActionType.Spell, action), TotalTime = 3,
                    Location = new(x, 0, z) };
                source.OnCastStarted(f.Viewer, spell);
                native.Start(action, spell.Location, START.AddSeconds(3f + .3f + 1.5d));
                CompareHeavyFlightAoes(source, native.Visible().ToArray(), f);
            }
            for (var i = 0; i < 7; ++i)
            {
                var action = i % 2 == 0 ? 38728u : 38729u;
                source.OnEventCast(f.Viewer, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
                native.Effect(action); CompareHeavyFlightAoes(source, native.Visible().ToArray(), f);
            }
        }
    }

    private static void DawntrailBatchConcentric(bool outside)
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, raw) = DawntrailBatchComponent(f, "VengeanceOfTheViper", outside ? "StormkissedFlames" : "FirestormCycle");
        using (module)
        {
            var source = (ConcentricAOEs)raw;
            var native = new ViperConcentric(outside);
            var first = outside ? 38795u : 38794u;
            var second = outside ? 38719u : 38720u;
            var point = new Vector3(1.137f, 0, -239.271f);
            void Compare()
            {
                CompareHeavyFlightAoes(source, native.Aoes, f);
                Check(source.NumCasts == native.NumCasts, "Concentric independent raw counter");
            }
            void Finish(uint action, Vector3 location)
            {
                source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, action), Location = location });
                native.Finish(action, location, f.Session.World.CurrentTime);
            }
            Finish(first, point); Compare();
            var spell = new ActorCastInfo { Action = new(ActionType.Spell, first), TotalTime = 3, Location = point };
            source.OnCastStarted(f.Viewer, spell); native.Start(first, point, START.AddSeconds(3f + .3f));
            Compare(); // Update owns cache publication.
            source.Update(); native.Update(); Compare();
            f.Frame(40, compare: false); source.Update(); native.Update(); Compare();
            Finish(first, point + Vector3.UnitX * 3); source.Update(); native.Update(); Compare();
            Finish(first, point + new Vector3(1, 0, 1)); Compare();
            source.Update(); native.Update(); Compare();
            Finish(first, point); source.Update(); native.Update(); Compare();
            Finish(999, point); Compare();
            Finish(second, point); source.Update(); native.Update(); Compare();
        }
    }

    private static void DawntrailBatchRotating()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, raw) = DawntrailBatchComponent(f, "VengeanceOfTheViper", "FervidPulse");
        using (module)
        {
            var source = (GenericRotatingAOE)raw;
            var native = new ViperFervidPulse();
            void Compare()
            {
                CompareHeavyFlightAoes(source, native.Aoes, f);
                Check(source.NumCasts == native.NumCasts, "Rotating empty Effect increments independent raw counter");
            }
            void Effect()
            {
                source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 38726), 0, 0, 0, default, 0, 0, default));
                native.Effect(38726, f.Session.World.CurrentTime);
            }
            Effect(); source.Update(); native.Update(START); Compare();
            foreach (var action in new[] { 38723u, 38725u, 38724u })
            {
                var spell = new ActorCastInfo { Action = new(ActionType.Spell, action), TotalTime = 3,
                    Location = new(1.137f, 777, -239.271f), Rotation = new(.713f) };
                source.OnCastStarted(f.Viewer, spell);
                native.Start(action, spell.Location, spell.Rotation.Rad, START.AddSeconds(3f + .3f));
                Compare();
                source.Update(); native.Update(START); Compare();
            }
            f.Frame(40, compare: false); source.Update(); native.Update(f.Session.World.CurrentTime); Compare();
            for (var i = 0; i < 17; ++i)
            {
                Effect(); Compare();
                source.Update(); native.Update(f.Session.World.CurrentTime); Compare();
            }
        }
    }

    private static void DawntrailBatchBrotherhood()
    {
        using var f = DawntrailBatchFixture(DawntrailQuestCatalog.Definitions[0]); f.Frame(0);
        for (var i = 0; i < 8; ++i) f.Effect(.1 + i * .01, i % 2 == 0 ? 37215u : 40073u);
        f.Change(20, a => a with { Cast = f.Spell(37207, .2, target: 100) }); f.Frame(.2);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(40065, .3, target: 101) });
        f.Frame(.3);
        Check(f.Native.BrotherhoodLayCasts == 8 && f.Native.Casts.Count(c => c.Rule.Component == "LayOfTheSun") == 2,
            "Lay duplicate Start preserves shared counter");
        f.Effect(.4, 37208);
        Check(f.Native.BrotherhoodLayCasts == 0 && !f.Native.Casts.Any(c => c.Rule.Component == "LayOfTheSun"),
            "Ninth mixed Effect clears all stacks");
        f.Change(20, a => a with { Cast = null }); f.Change(21, a => a with { Cast = null }); f.Frame(.5);
        f.Change(20, a => a with { Cast = f.Spell(37195, .6) }); f.Frame(.6);
        f.Change(21, a => a with { Cast = f.Spell(37195, .7) with { Rotation = MathF.PI } }); f.Frame(.7);
        f.Change(20, a => a with { Cast = null }); f.Frame(.8);
        f.Change(21, a => a with { Cast = null }); f.Frame(.9);
    }

    private static void DawntrailBatchTimewindow()
    {
        using var f = DawntrailBatchFixture(DawntrailQuestCatalog.Definitions[2]); f.Frame(0);
        for (var i = 0; i < 11; ++i)
        {
            var total = i switch { 0 => 10f, 1 => 12f, 2 => 10.5f, 3 => 11f, _ => 10.25f };
            f.Actors.Add(Cll1Fixture.Actor((ulong)(300 + i), 0x233C, f.Center)
                with { Cast = f.Spell(40576, .1, total: total) });
            f.Frame(.1);
        }
        foreach (var id in new ulong[] { 301, 300, 302, 309 })
        {
            var wrong = f.Spell(999, .1);
            foreach (var c in f.Source!.Components) c.OnCastFinished(f.Session.World.Actors.Find(id)!, new() { Action = new(ActionType.Spell, 999) });
            f.Native.Finish(f.Native.Actors[id], wrong);
            f.Compare();
        }
    }

    private static void DawntrailBatchBrotherhoodQueues()
    {
        using var f = DawntrailBatchFixture(DawntrailQuestCatalog.Definitions[0]); f.Frame(0);
        var caster = f.Session.World.Actors.Find(20)!;
        foreach (var component in f.Source!.Components) component.OnActorPlayActionTimelineEvent(caster, 0x1E46);
        f.Native.PlayActionTimeline(20, 0x1E46); f.Compare();
        f.Change(20, a => a with { Cast = f.Spell(37183, .1) }); f.Frame(.1);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(37310, .2, total: 1) });
        f.Frame(.2);
        f.Effect(.3, 37206);
        f.Change(20, a => a with { Cast = null }); f.Frame(.4);
        f.Change(21, a => a with { Cast = null }); f.Frame(.5);
        f.Change(20, a => a with { Cast = f.Spell(37218, .6, point: f.Center + new Vector3(7.137f, 0, 9.271f)) }); f.Frame(.6);
        f.Change(1, a => a with { Targetable = false }); f.Frame(.7);
        f.Change(1, a => a with { Targetable = true }); f.Frame(.8);
        f.Change(20, a => a with { Cast = null }); f.Frame(.9);
        f.Change(20, a => a with { Cast = f.Spell(37176, 1) }); f.Frame(1);
        f.Change(20, a => a with { Cast = null }); f.Frame(1.1);
        f.Effect(1.2, 39302);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "Brotherhood all custom queues consumed by actual independent callbacks");
    }

    private static void DawntrailBatchGwyddrud()
    {
        using var f = DawntrailBatchFixture(DawntrailQuestCatalog.Definitions[1]); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(38220, .1) }); f.Frame(.1);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(38220, .2) with { Rotation = .47f + MathF.PI } });
        f.Frame(.2);
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        f.Effect(.4, 38221);
        f.Change(21, a => a with { Cast = null }); f.Frame(.5);
        f.Effect(.6, 38221);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 8 });
        f.Change(20, a => a with { Cast = f.Spell(38230, .7) }); f.Frame(.7);
        f.Change(21, a => a with { Cast = f.Spell(38231, .8, point: f.Center + Vector3.UnitX * 18) }); f.Frame(.8);
        f.Change(100, a => a with { Statuses = [new(160, 0, 1, START.AddSeconds(30)) { SlotIndex = 59 }] }); f.Frame(.9);
        f.Change(21, a => a with { Position = f.Center - Vector3.UnitX * 10 }); f.Frame(1);
        f.Change(20, a => a with { Cast = null }); f.Frame(1.1);
        f.Change(21, a => a with { Cast = null }); f.Frame(1.2);
    }

    private static void DawntrailBatchTturuhhetso()
    {
        using var f = DawntrailBatchFixture(DawntrailQuestCatalog.Definitions[2]); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4639, f.Center + new Vector3(3.137f, 0, 4.271f)));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4630, f.Center + Vector3.UnitX * 7));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x4631, f.Center - Vector3.UnitX * 7));
        f.Frame(.1);
        f.Change(20, a => a with { Cast = f.Spell(40572, .2) }); f.Frame(.2);
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        f.Change(20, a => a with { Cast = f.Spell(40571, .4) }); f.Frame(.4);
        f.Change(20, a => a with { Cast = null }); f.Frame(.5);
        foreach (var c in f.Source!.Components) c.OnEventIcon(f.Viewer, 140, 777);
        f.Native.Icon(100, 140, 777); f.Compare();
        foreach (var c in f.Source.Components) c.OnEventIcon(f.Session.World.Actors.Find(101)!, 140, 777);
        f.Native.Icon(101, 140, 777); f.Compare();
        foreach (var c in f.Source.Components)
            c.OnEventCast(f.Session.World.Actors.Find(20)!, new(new(ActionType.Spell, 40574), 101, 0, 0, default, 0, 0, default));
        f.Native.Effect(20, 40574, 101); f.Compare();
        Check(f.Native.Casts.Single(c => c.Rule.Component == "TriceraSnare").Target!.Actor.Id == 100,
            "Icon Effect consumes only matching target and leaves other target");
        f.Change(100, a => a with { Dead = true }); f.Frame(.51);
        f.Change(100, a => a with { Dead = false }); f.Frame(.52);
        Check(!f.Native.Casts.Any(c => c.Rule.Component == "TriceraSnare"), "Icon Update removes dead target permanently");
        foreach (var c in f.Source.Components) c.OnEventIcon(f.Viewer, 140, 777);
        f.Native.Icon(100, 140, 777); f.Compare();
        foreach (var c in f.Source.Components) c.OnEventDirectorUpdate(7, 1, 2, 3, 4);
        f.Native.Director(7); f.Compare();
        f.Change(20, a => a with { Cast = f.Spell(40580, .6) }); f.Frame(.6);
        f.Change(20, a => a with { Cast = null }); f.Frame(.7);
        f.Actors.Add(Cll1Fixture.Actor(33, 0x463A, f.Center + Vector3.UnitZ * 7)
            with { Tethers = [new(1, 100)] });
        f.Frame(.8);
        f.Change(33, a => a with { Dead = true, Targetable = false }); f.Frame(.9);
        Check(f.Native.TturuhhetsoOrbs.Count() == 1, "Orbs retain dead/untargetable and filter only tether ID");
        f.Actors.RemoveAll(a => a.Id == 33); f.Frame(1);
    }

    private static void DawntrailBatchCold()
    {
        var actions = new uint[] { 37310, 38220, 40576, 38725 };
        for (var i = 0; i < DawntrailQuestCatalog.Definitions.Length; ++i)
        {
            using var f = DawntrailBatchFixture(DawntrailQuestCatalog.Definitions[i], false);
            f.Change(20, a => a with { Cast = f.Spell(actions[i]) });
            if (i == 2) f.Actors.Add(Cll1Fixture.Actor(30, 0x4639, f.Center + Vector3.UnitX * 3));
            f.Frame(0);
            Check(!f.Native.Active && !f.Native.Visible(f.NativeViewer).Any(), "Cold batch component state has no speculative output");
            f.Change(1, a => a with { InCombat = true }); f.Frame(1);
            Check(f.Native.Active && f.Native.Visible(f.NativeViewer).Any(), "Cold current callbacks activate in source component order");
            f.Change(20, a => a with { Cast = null }); f.Frame(2);
            f.Change(1, a => a with { Dead = true }); f.Frame(3);
            Check(!f.Native.Active && f.Native.Completed && !f.Native.Visible(f.NativeViewer).Any()
                && !f.Native.Navigation(f.NativeViewer).Any(), "Batch completion releases custom queue outputs");
        }
    }

    private static void DawntrailBatchViper()
    {
        using var f = DawntrailBatchFixture(DawntrailQuestCatalog.Definitions[3]); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(38794, .1) }); f.Frame(.1);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(38795, .2) });
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233C, f.Center) with { Cast = f.Spell(38725, .2) });
        f.Frame(.2);
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        f.Change(21, a => a with { Cast = null }); f.Frame(.4);
        f.Change(20, a => a with { Cast = f.Spell(38720, .5) }); f.Frame(.5);
        f.Change(20, a => a with { Cast = null }); f.Frame(.6);
        f.Change(21, a => a with { Cast = f.Spell(38719, .7) }); f.Frame(.7);
        f.Change(21, a => a with { Cast = null }); f.Frame(.8);
        f.Change(20, a => a with { Cast = f.Spell(38728, .9) }); f.Frame(.9);
        f.Change(20, a => a with { Cast = null }); f.Frame(1);
        f.Effect(1.1, 38729);
        for (var i = 0; i < 6; ++i) f.Effect(2 + i, 38726);
        f.Change(22, a => a with { Cast = null }); f.Frame(9);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "Viper independent sequence stores drain without timeout");
    }

    private static void DawntrailBatchTturInputs()
    {
        using var f = DawntrailBatchFixture(DawntrailQuestCatalog.Definitions[2], false);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4639, f.Center) with { Kind = 2, SubKind = 2 });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
        Check(f.Native.TturuhhetsoFlames.Aoes.Count == 0, "Cold Pet Created is not a module NPC callback");
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4639, f.Center) with { Kind = 2, SubKind = 9 });
        f.Frame(.2);
        Check(f.Native.TturuhhetsoFlames.Aoes.Count == 0, "Hot Buddy Created is not a module NPC callback");
        f.Change(20, a => a with { Cast = f.Spell(40572, .3, target: 100) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(40572, .3, target: 101) });
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233C, f.Center) with { Cast = f.Spell(40572, .3, target: 777) });
        f.Frame(.3);
        f.Change(22, a => a with { Cast = null }); f.Frame(.4);
        Check(f.Native.TturuhhetsoLineCastCounter == 1 && f.Native.SeekerLines.Count == 2,
            "Unresolved target Finish increments counter without resetting");
        f.Change(20, a => a with { Cast = null }); f.Frame(.5);
        Check(f.Native.TturuhhetsoLineCastCounter == 2 && f.Native.SeekerLines.Count == 2,
            "Later matching target cannot consume after equality counter passed MaxCasts");
        var template = new TturuhhetsoOrbTemplate([f.Center]);
        var geometry = new TturuhhetsoOrbGeometry(template, f.Center);
        Check(geometry.IntersectsSegment(f.Center + new Vector3(80, 0, 120), f.Center + new Vector3(130, 0, 60), 0),
            "Orb complement segment clips exterior bounds as well as small holes");
    }
}
