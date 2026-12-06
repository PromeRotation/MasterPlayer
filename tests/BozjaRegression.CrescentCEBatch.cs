using System.Numerics;
using System.Text.Json;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

internal static partial class BozjaRegression
{
    private static readonly string[] CrescentCEBatchKeys =
    [
        "CE101BlackRegiment", "CE102FromTimesBygone", "CE103WithExtremePrejudice",
        "CE106TrialByClaw", "CE108CalamityBound",
    ];

    private static void RunCrescentCEBatch(Action<string, Action> run)
    {
        RunCrescentOverrides(run);
        RunCrescentProjections(run);
        RunCrescentNextBatch(run);
        RunCrescentDisplacements(run);
        RunCrescentHydra(run);
        RunCrescentMage(run);
        RunCrescentMouths(run);
        RunCrescentDashing(run);
        RunCrescentHair(run);
        RunCrescentCursed(run);
        RunCrescentWeb(run);
        RunCrescentFolios(run);
        RunCrescentAppalling(run);
        RunCrescentTiny(run);
        run("Crescent CE batch source five arenas and activated component inventory", CrescentCEBatchArenas);
        run("Crescent CE batch source Mirror strict prefix and cross-action caster consumption", CrescentCEMirror);
        run("Crescent CE batch source tether locked queue sticky first and no untether removal", CrescentCETetherQueue);
        run("Crescent CE batch source ArcaneOrb empty Effects cursor slice and exact 48 reset", CrescentCEOrbs);
        run("Crescent CE batch source BlackStar cold cache phase order and missed Effect clocks", CrescentCEColdAndCache);
        run("Crescent CE batch source lazy enemy Created append order and default target priorities", CrescentCEEnemyOrder);
        foreach (var definition in CrescentCECatalog.Definitions)
            run($"Crescent CE batch source {definition.Key} all ordinary instances and custom event stream",
                () => CrescentCEBatchStream(definition));
    }

    private static void CrescentCEColdAndCache()
    {
        var definition = CrescentCECatalog.Definitions[0];
        using (var f = CrescentCEFixture(definition, false))
        {
            f.Frame(0);
            Check(f.Native.CrescentBlackStar == null, "BlackStar is not cached before active UpdateModule");
            f.Actors.RemoveAll(a => a.Id == 31);
            f.Frame(.1);
            f.Actors.Add(Cll1Fixture.Actor(32, 0x46A5, f.Center));
            f.Frame(.2);
            f.Change(1, a => a with { InCombat = true }); f.Frame(.3);
            Check(f.Native.CrescentBlackStar?.Actor.Id == 32, "BlackStar active update caches current original generation");
            f.Actors.RemoveAll(a => a.Id == 30); f.Frame(.4);
            Check(f.Native.Active, "Destroyed prewar star cannot prematurely complete against current live star");
            f.Change(32, a => a with { Dead = true }); f.Frame(.5);
            Check(f.Native.Completed, "BlackStar source completion before next module cache update");
        }
        using (var f = CrescentCEFixture(definition))
        {
            f.Actors.RemoveAll(a => a.Id == 30);
            f.Frame(0);
            Check(f.Native.Completed, "No chocobo and null source cache completes before first active module update");
        }
        using (var f = CrescentCEFixture(definition))
        {
            f.Frame(0);
            f.Change(20, a => a with { Cast = f.Spell(41151, .1) }); f.Frame(.1);
            var initial = f.Native.Visible().Where(a => a.Cast.Rule.Component == "ChocoSlaughter")
                .Select(a => (a.Cast.Generation, a.Cast.Activation)).ToArray();
            f.Frame(7);
            f.Frame(8);
            Check(initial.SequenceEqual(f.Native.Visible().Where(a => a.Cast.Rule.Component == "ChocoSlaughter")
                .Select(a => (a.Cast.Generation, a.Cast.Activation))), "Missing exaflare Effect cannot drift published clocks or identities");
            f.Effect(8.1, 41151);
        }
    }

    private static void CrescentCEEnemyOrder()
    {
        foreach (var definition in CrescentCECatalog.Definitions)
        {
            using var f = CrescentCEFixture(definition);
            var oid = definition.Key switch { "CE101BlackRegiment" => 0x46A6u,
                "CE103WithExtremePrejudice" => 0x46E2u, "CE108CalamityBound" => 0x46CBu,
                "CE204AlabasterGuardian" => 0x4BBFu, _ => 0u };
            if (oid != 0)
            {
                f.Actors.Add(Cll1Fixture.Actor(40, oid, f.Center));
                f.Actors.Add(Cll1Fixture.Actor(41, oid, f.Center));
            }
            f.Frame(0);
            if (oid == 0)
            {
                Check(f.Native.TargetPriority(f.Actors[0]) == null, "CE default target priority retains base normalization");
                continue;
            }
            _ = f.Source!.Enemies(oid);
            _ = f.Native.CrescentCEDrawEnemies().ToArray();
            f.Actors.RemoveAll(a => a.Id == 40); f.Frame(.1);
            f.Actors.Add(Cll1Fixture.Actor(42, oid, f.Center)); f.Frame(.2);
            Check(f.Source.Enemies(oid).Select(a => a.InstanceID)
                .SequenceEqual(f.Native.CrescentCEDrawEnemies().Where(a => a.Actor.Oid == oid).Select(a => a.Actor.Id)),
                definition.Key + " enemy list retains Created append after Dictionary slot reuse");
        }
    }

    private static CastrumFixture CrescentCEFixture(BozjaDefinition definition, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: definition) { ContentFinderOverride = definition.Territory == 1346 ? (ushort)1093 : (ushort)1018 };
        if (definition.Key == "CE101BlackRegiment")
        {
            f.Actors.Add(Cll1Fixture.Actor(30, 0x46A8, f.Center));
            f.Actors.Add(Cll1Fixture.Actor(31, 0x46A5, f.Center));
        }
        return f;
    }

    private static void CrescentCEBatchStream(BozjaDefinition definition)
    {
        using var f = CrescentCEFixture(definition);
        f.Frame(0);
        var time = .1;
        foreach (var rule in definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Spread
            or BozjaRuleKind.CircleBait or BozjaRuleKind.Raidwide or BozjaRuleKind.TimedCastHint))
            foreach (var action in rule.Actions)
            {
                f.Change(20, a => a with { Cast = f.Spell(action, time, total: 7, target: 101) });
                f.Frame(time);
                if (rule.RiskyWithSecondsLeft is { } left)
                {
                    var clock = f.Native.Casts.Single(c => c.Rule == rule).Activation;
                    var before = (clock - START).TotalSeconds - left - .01d;
                    f.Frame(before);
                    Check(!f.Native.Visible().Single(a => a.Cast.Rule == rule).Risky, definition.Key + "/" + rule.Component + " preview before risk");
                    f.Frame(before + .02d);
                    Check(f.Native.Visible().Single(a => a.Cast.Rule == rule).Risky, definition.Key + "/" + rule.Component + " risk threshold");
                    time = before + .1d;
                }
                f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
                time += .1d;
            }
        switch (definition.Key)
        {
            case "CE101BlackRegiment":
                f.Frame(time, packet: new MasterPlayer.MechanicRuntime.MechanicEventPlayActionTimeline(30, 0x11D1),
                    native: () => f.Region.PlayActionTimeline(30, 0x11D1));
                f.Change(30, a => a with { Position = f.Center + Vector3.UnitX * 8,
                    Cast = f.Spell(41163, time) }); f.Frame(time += .1d);
                f.Change(30, a => a with { Cast = null }); f.Frame(time += .1d);
                f.Change(20, a => a with { Position = f.Center, Rotation = .731f, Cast = f.Spell(41151, time) });
                f.Frame(time);
                f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
                for (var i = 0; i < 5; ++i)
                {
                    var point = f.Native.CrescentExaflares.Single().Cast.Origin;
                    f.Change(20, a => a with { Position = point }); f.Effect(time += .2d, i == 0 ? 41151u : 41152u);
                }
                f.Change(30, a => a with { Dead = true }); f.Change(31, a => a with { Dead = true });
                f.Frame(time += .1d);
                Check(f.Native.Active, "Black Regiment dead chocobo does not satisfy Destroyed completion");
                f.Actors.RemoveAll(a => a.Id == 30); f.Frame(time += .1d);
                Check(f.Native.Completed, "Black Regiment requires destroyed chocobo and dead cached star");
                break;
            case "CE102FromTimesBygone":
                foreach (var action in new[] { 41130u, 41133u, 41132u, 41131u, 41134u, 41135u })
                {
                    f.Change(20, a => a with { Cast = f.Spell(action, time) }); f.Frame(time);
                    f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d); time += .1d;
                }
                for (var i = 0; i < 48; ++i) f.Effect(time += .01d, 41136);
                f.Change(20, a => a with { Cast = f.Spell(41141, time) }); f.Frame(time);
                f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
                f.Effect(time += .1d, 41142);
                foreach (var action in new[] { 41140u, 41139u })
                {
                    f.Change(20, a => a with { Cast = f.Spell(action, time, target: 101) }); f.Frame(time);
                    var old = f.Native.Actors[101];
                    var snapshot = f.Actors.Single(a => a.Id == 101);
                    f.Actors.Remove(snapshot); f.Frame(time += .1d);
                    f.Actors.Add(snapshot with { Position = f.Center - Vector3.UnitX * 3 }); f.Frame(time += .1d);
                    Check(!ReferenceEquals(old, f.Native.Casts.Single(c => c.Rule.Actions.Contains(action)).Target),
                        "Times Bygone explicitly rebinds current same-ID target generation");
                    foreach (var member in f.Party.Where(p => p.EntityId != 100))
                    {
                        var actor = f.Session.World.Actors.Find(member.EntityId)!;
                        uint color = 0;
                        var priority = f.Source!.Components.Select(c => c.CalcPriority(0, f.Viewer, member.Slot, actor, ref color)).Max();
                        var markers = f.Native.CrescentCEPriorityPlayers(f.NativeViewer).Where(p => p.Slot == member.Slot).ToArray();
                        Check(markers.Length == (priority is BossComponent.PlayerPriority.Danger or BossComponent.PlayerPriority.Interesting ? 1 : 0)
                            && (markers.Length == 0 || markers[0].Danger == (priority == BossComponent.PlayerPriority.Danger)),
                            "Times Bygone source player priority after actor generation rebind");
                    }
                    f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
                }
                break;
            case "CE103WithExtremePrejudice":
                f.Actors.Add(Cll1Fixture.Actor(30, 0x4739, f.Center));
                f.Actors.Add(Cll1Fixture.Actor(31, 0x46E2, f.Center + Vector3.UnitZ * 4));
                f.Frame(time);
                foreach (var tether in new[] { 303u, 304u, 306u })
                {
                    f.Frame(time += 1.2d, packet: new MasterPlayer.MechanicRuntime.MechanicEventTether(30, (ushort)tether, 31),
                        native: () => f.Region.Tether(30, tether, 31));
                    f.Change(30, a => a with { Tethers = [new((ushort)tether, 31)] });
                }
                f.Frame(time += .1d, packet: new MasterPlayer.MechanicRuntime.MechanicEventTether(30, 0, 0),
                    native: () => f.Region.Tether(30, 0, 0));
                f.Change(30, a => a with { Tethers = [] });
                foreach (var (actor, action) in new[] { (31UL, 41420u), (31UL, 39471u), (30UL, 39470u) })
                {
                    f.Change(actor, a => a with { Cast = f.Spell(action, time) }); f.Frame(time);
                    f.Change(actor, a => a with { Cast = null }); f.Frame(time += .1d);
                }
                break;
            case "CE108CalamityBound":
                foreach (var (actor, action) in new[] { (20UL, 41336u), (21UL, 41361u) })
                {
                    if (actor == 21) f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
                    f.Change(actor, a => a with { Cast = f.Spell(action, time) }); f.Frame(time);
                    f.Change(actor, a => a with { Cast = null }); f.Frame(time += .1d);
                }
                Check(f.Native.CrescentRaidwides.Count == 2, "Calamity independent delayed clocks survive Finish");
                f.Effect(time += .1d, 41337);
                Check(f.Native.CrescentRaidwides.Count == 1, "Calamity one Effect leaves other delayed clock");
                f.Effect(time += .1d, 41362);
                var origin = f.Center + new Vector3(.137f, 0, -.193f);
                f.Actors.Add(Cll1Fixture.Actor(30, 0x1EBCFC, origin));
                f.Frame(time += .1d);
                Check(f.Native.Towers.Single().Origin == origin && f.Native.Towers.Single().Activation == DateTime.MaxValue,
                    "Calamity Created tower raw position and MaxValue clock");
                f.Change(101, a => a with { Dead = true });
                f.Actors.Add(Cll1Fixture.Actor(300, 0, origin) with { Kind = 1, SubKind = 4 });
                f.Frame(time += .1d);
                Check(!f.Native.Soakers(f.Native.Towers.Single()).Any(a => a.Actor.Id == 300)
                    && f.Native.Soakers(f.Native.Towers.Single()).Any(a => a.Actor.Id == 101),
                    "Calamity lazy allowed original actors includes dead and excludes later created");
                f.Frame(time += .1d, packet: new MasterPlayer.MechanicRuntime.MechanicEventEObjAnimation(30, 4, 8),
                    native: () => f.Region.EAnim(30, 0x00040008));
                break;
        }
    }

    private static BossModule CrescentCESource(CastrumFixture f, string key)
    {
        var type = typeof(BossModule).Assembly.GetType($"BossMod.Dawntrail.Foray.CriticalEngagement.{key}.{key}", true)!;
        return (BossModule)Activator.CreateInstance(type, [f.Session.World, f.Viewer])!;
    }

    private static GenericAOEs CrescentCEComponent(BossModule module, string name)
        => (GenericAOEs)Activator.CreateInstance(module.GetType().Assembly.GetType(module.GetType().Namespace + "." + name, true)!,
            BYREGOT_FLAGS, null, [module], null)!;

    private static void CrescentCEBatchArenas()
    {
        using var f = AegisOracleFixture();
        f.Frame(0);
        foreach (var key in CrescentCEBatchKeys)
        {
            using var module = CrescentCESource(f, key);
            var bounds = module.Arena.Bounds;
            var native = CrescentCECatalog.Definitions.Single(d => d.Key == key);
            for (var x = native.Center.X - 32; x <= native.Center.X + 32; x += .713f)
                for (var z = native.Center.Z - 32; z <= native.Center.Z + 32; z += .791f)
                    Check(module.Arena.InBounds(new(x, z)) == native.Arena.Contains(new(x, 0, z), 0),
                        key + " actual source polygon predicate");
            var parts = bounds is ArenaBoundsCustom custom
                ? custom.Polygon.Parts.Select(p => p.Vertices.Select(v => new[] { v.X, v.Z }).ToArray()).ToArray()
                : new[] { new[] { new[] { -20f, -20f }, new[] { 20f, -20f },
                    new[] { 20f, 20f }, new[] { -20f, 20f } } };
            if (Environment.GetEnvironmentVariable("CRESCENT_CE_ARENA_EXPORT") is { } output)
            {
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, key + ".json"), JsonSerializer.Serialize(new
                    { Center = new[] { module.Arena.Center.X, module.Arena.Center.Z }, bounds.Radius, Parts = parts }));
            }
            Check(parts.Length > 0 && native.DynamicEventId is 34 or 39 or 43 or 38 or 37,
                key + " source finite arena and DynamicEvent metadata");
        }
    }

    private static void CrescentCEMirror()
    {
        using var f = AegisOracleFixture();
        f.Frame(0);
        using var module = CrescentCESource(f, "CE102FromTimesBygone");
        var source = CrescentCEComponent(module, "MythicMirror");
        var native = new CrescentLockedAoeQueue(5d);
        foreach (var (action, total, shape) in new (uint, float, GeometryTemplate)[]
        {
            (41130, 5, new CircleTemplate(26)), (41133, 10, new FanTemplate(60, MathF.PI * .5f)),
            (41132, 4, new DungeonCrossTemplate(100, 5)), (41131, 2, new DungeonCrossTemplate(100, 5)),
        })
        {
            var cast = new ActorCastInfo { Action = new(ActionType.Spell, action), TotalTime = total,
                Location = new(1.173f, 777, -239.193f), Rotation = new(.713f) };
            source.OnCastStarted(f.Viewer, cast);
            native.Add(f.Viewer.InstanceID, shape, cast.LocXZ.ToVec3(), cast.Rotation.Rad, START.AddSeconds(total + .3f));
            CompareHeavyFlightAoes(source, native.Visible.ToArray(), f);
        }
        foreach (var action in new[] { 41131u, 41133u, 41132u, 41130u, 41130u })
        {
            source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, action) });
            native.Finish(f.Viewer.InstanceID);
            CompareHeavyFlightAoes(source, native.Visible.ToArray(), f);
        }
    }

    private static void CrescentCETetherQueue()
    {
        using var f = AegisOracleFixture();
        f.Frame(0);
        using var module = CrescentCESource(f, "CE103WithExtremePrejudice");
        var source = CrescentCEComponent(module, "RockSlideStoneSwell");
        var native = new CrescentLockedAoeQueue(4.8d, true);
        foreach (var (at, tether) in new[] { (0d, 303u), (1.2d, 304u), (5d, 306u), (5.1d, 303u) })
        {
            f.Frame(at, compare: false);
            source.OnTethered(f.Viewer, new(tether, f.Viewer.InstanceID));
            native.Add(f.Viewer.InstanceID, tether == 304 ? new DungeonCrossTemplate(40, 5) : new CircleTemplate(16),
                DungeonEncounter.QuantizedDungeonPosition(f.Viewer.Position.ToVec3()),
                tether == 306 ? 0 : f.Viewer.Rotation.Rad, START.AddSeconds(at).AddSeconds(6.1d));
            CompareHeavyFlightAoes(source, native.Visible.ToArray(), f);
        }
        source.OnUntethered(f.Viewer, new(303, f.Viewer.InstanceID));
        CompareHeavyFlightAoes(source, native.Visible.ToArray(), f);
        foreach (var action in new[] { 41421u, 39470u, 41420u, 39471u, 41420u })
        {
            source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, action) });
            native.Finish(f.Viewer.InstanceID);
            CompareHeavyFlightAoes(source, native.Visible.ToArray(), f);
        }
    }

    private static void CrescentCEOrbs()
    {
        using var f = AegisOracleFixture();
        f.Frame(0);
        using var module = CrescentCESource(f, "CE102FromTimesBygone");
        var source = CrescentCEComponent(module, "ArcaneOrb");
        var native = new CrescentArcaneOrbs();
        void Compare()
        {
            CompareHeavyFlightAoes(source, native.Visible.ToArray(), f);
            Check(source.NumCasts == native.NumCasts, "Crescent orb exact cursor even with empty list");
        }
        void Effect()
        {
            source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 41136), 0, 0, 0, default, 0, 0, default));
            native.Effect();
            Compare();
        }
        for (var i = 0; i < 3; ++i) Effect();
        for (var i = 0; i < 40; ++i)
        {
            var location = new Vector3(i + .137f, 777, i * .31f);
            source.OnCastStarted(f.Viewer, new() { Action = new(ActionType.Spell, 41135), Location = location });
            native.Add(location, START);
        }
        Compare();
        for (var i = 0; i < 45; ++i) Effect();
        Check(native.Count == 0 && native.NumCasts == 0, "Crescent 48th Effect clears original list");
        source.OnCastStarted(f.Viewer, new() { Action = new(ActionType.Spell, 41134) });
        native.Reset();
        Compare();
    }
}
