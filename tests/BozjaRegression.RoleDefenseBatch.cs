using System.Numerics;
using System.Text.Json;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunRoleDefenseBatch(Action<string, Action> run)
    {
        run("Role defense batch raw source arena export and sticky Needle queue", RoleDefenseRawContracts);
        run("Role defense batch published annular complement float tangent", () =>
        {
            var interior = new BozjaZone("tangent", "Fractures", default,
                new MasterPlayer.Mechanics.PilgrimsTraverse.PtDonutSectorTemplate(
                    4.86f, 20f, 2f * (20f * (MathF.PI / 180f))), Vector3.Zero, 0);
            var geometry = new RoleDefenseShelterTemplate(interior, Vector3.Zero, 30).Convert(0).Single();
            var start = new Vector3(.06813831627368927f, 0, 5.363297462463379f);
            var end = new Vector3(.9670135378837585f, 0, 5.3183159828186035f);
            var tangent = new Vector3(.26788970828056335f, 0, 5.353301525115967f);
            Check(!geometry.Contains(start, .5f) && !geometry.Contains(end, .5f)
                && !geometry.Contains((start + end) * .5f, .5f) && geometry.Contains(tangent, .5f),
                "Role defense finite float tangent is dangerous between safe endpoints and midpoint");
            Check(geometry.IntersectsSegment(start, end, .5f),
                "Role defense published segment retains float tangent despite negative double discriminant");
        });
        foreach (var definition in RoleDefenseCatalog.Definitions)
        {
            run($"Role defense batch source {definition.Key} ordinary instances and full custom stream",
                () => RoleDefenseStream(definition));
            run($"Role defense batch source {definition.Key} viewer pull cold activation and phase completion",
                () => RoleDefenseCold(definition));
        }
    }

    private static CastrumFixture RoleDefenseFixture(BozjaDefinition definition, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: definition)
            { ContentFinderOverride = definition.Territory == 1214 ? (ushort)1003 : (ushort)999 };
        f.Change(100, a => a with { InCombat = combat });
        foreach (var member in f.Party)
            f.Change(member.EntityId, a => a with { HitboxRadius = .5f });
        if (definition.Territory == 1214)
            f.Actors.Add(Cll1Fixture.Actor(30, 0x447D, f.Center + Vector3.UnitZ * 5) with { HitboxRadius = .5f });
        return f;
    }

    private static void RoleDefenseStream(BozjaDefinition definition)
    {
        using var f = RoleDefenseFixture(definition);
        f.Frame(0);
        var time = .1;
        foreach (var rule in definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Stack
            or BozjaRuleKind.Spread or BozjaRuleKind.Raidwide or BozjaRuleKind.Tower
            or BozjaRuleKind.DelayedTankbuster or BozjaRuleKind.Interrupt))
            foreach (var action in rule.Actions)
            {
                f.Change(20, a => a with { Cast = f.Spell(action, time, target: 101) });
                f.Frame(time);
                time += .1;
                f.Change(20, a => a with { Cast = null }); f.Frame(time);
                time += .1;
                f.Frame(time, packet: new MasterPlayer.MechanicRuntime.MechanicEventActionEffect(20, 1, action, 101, 0, default, 0, 0, 0, []),
                    native: () => f.Region.Effect(20, action, 101));
                time += .1;
            }
        if (f.Native.IsDreams)
        {
            // This list is deliberately not monotonic: the later early cast
            // must remain hidden behind the first one-second-window failure.
            foreach (var (id, total) in new[] { (20UL, 5f), (21UL, 8f), (22UL, 4f) })
            {
                if (id != 20) f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, f.Center));
                f.Change(id, a => a with { Cast = f.Spell(39035, time) with { TotalTime = total } });
                f.Frame(time);
            }
            Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "KeenTempest") == 1, "Dreams strict prefix time window");
            foreach (var id in new[] { 20UL, 21UL, 22UL }) f.Change(id, a => a with { Cast = null });
            f.Frame(time += .1);
            f.Change(20, a => a with { Cast = f.Spell(39047, time) }); f.Frame(time);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1);
            Check(f.Native.ControlRaidwide != default, "Dreams visual Finish retains delay");
            f.Effect(time += .1, 39049);
            f.Actors.Add(Cll1Fixture.Actor(300, 0x777, f.Center));
            f.Party.Add(new(63, "", 300));
            f.Change(20, a => a with { Cast = f.Spell(39037, time) }); f.Frame(time);
            Check(f.Native.NumInside(f.Native.Towers.Single()) == 1, "Dreams tower counts current high-slot friendly NPC");
            f.Change(21, a => a with { Cast = f.Spell(39041, time, target: 101) }); f.Frame(time += .1);
            Check(f.Native.DefenseTowerSoakers == 0, "Dreams existing stack sets towers to zero");
            f.Change(101, a => a with { Dead = true }); f.Frame(time += .1);
            Check(f.Native.DefenseTowerSoakers == 1, "Dreams dead stack target restores tower requirement");
            f.Change(101, a => a with { Dead = false });
            f.Change(20, a => a with { Cast = null }); f.Change(21, a => a with { Cast = null }); f.Frame(time += .1);
            f.Effect(time += .1, 38329, source: 30);
            Check(f.Native.ControlShield != null, "Dreams real Effect locks shelter");
            RoleDefenseConvertedShelter(f, "CradleOfTheSleepless");
            f.Change(30, a => a with { Position = f.Center + Vector3.UnitZ * 7, Rotation = 1 }); f.Frame(time += .1);
            f.Effect(time += .1, 39050);
            f.Change(20, a => a with { Cast = f.Spell(39052, time) }); f.Frame(time);
            f.Frame(time += .1, packet: new MasterPlayer.MechanicRuntime.MechanicEventTether(30, 84, 101),
                native: () => f.Region.Tether(30, 84, 101));
            f.Change(30, a => a with { Tethers = [new(84, 101)] });
            Check(f.Native.DefenseTethers.Count == 1, "Dreams actual InterceptTether input");
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1);
            f.Change(1, a => a with { Position = f.Center + Vector3.UnitZ * .2f });
            f.Change(30, a => a with { Position = f.Center });
            f.Frame(time += .1);
            var interceptZone = f.Native.Navigation(f.NativeViewer).Single(z => z.Component == "Daggerflight");
            var goal = f.Native.ConvertNavigation(interceptZone, f.Center, f.Native.SampleRadius).Single();
            Check(goal.Contains(f.Center + Vector3.UnitZ * .4f, 0)
                && !goal.Contains(f.Center + Vector3.UnitZ, 0), "Dreams final endpoints reverse a short offset intercept goal");
            f.Frame(time += .1, packet: new MasterPlayer.MechanicRuntime.MechanicEventTether(30, 0, 0),
                native: () => f.Region.Tether(30, 0, 0));
        }
        else
        {
            f.Actors.Add(Cll1Fixture.Actor(30, 0x43E1, f.Center + Vector3.UnitZ * 3) with
                { Statuses = [new(4036, 0, 0, START.AddSeconds(100))], HitboxRadius = 2 });
            f.Actors.Add(Cll1Fixture.Actor(31, 0x43E4, f.Center - Vector3.UnitZ * 4) with
                { Statuses = [new(4037, 0, 0, START.AddSeconds(100))], HitboxRadius = 4.86f });
            f.Change(100, a => a with { TargetId = 30 }); f.Frame(time += .1);
            RoleDefenseConvertedShelter(f, "Fractures");
            f.Change(30, a => a with { Statuses = [] }); f.Frame(time += .1);
            Check(f.Native.DefenseFractures.Keys.Single() == 31, "Fracture Lose removes only matching entry and promotes dictionary head");
            f.Change(31, a => a with { Statuses = [] }); f.Frame(time += .1);
            foreach (var (id, action) in new[] { (20UL, 38619u), (21UL, 38618u), (22UL, 38712u) })
            {
                if (id != 20) f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, f.Center));
                f.Change(id, a => a with { Cast = f.Spell(action, time) }); f.Frame(time);
            }
            foreach (var id in new[] { 21UL, 20UL, 22UL })
            {
                f.Change(id, a => a with { Cast = null }); f.Frame(time += .1);
            }
            f.Actors.Add(Cll1Fixture.Actor(32, 0x43C8, f.Center + Vector3.UnitX * 6) with { Rotation = .731f });
            f.Frame(time += .1);
            Check(f.Native.Navigation(f.NativeViewer).Count(z => z.Component == "MagitekMissile") == 5,
                "Missile four moving predictions plus independent obstacle");
            f.Change(32, a => a with { Position = f.Center - Vector3.UnitX * 7, Rotation = -1.12f, Targetable = false });
            f.Frame(time += .1);
            f.Change(32, a => a with { Dead = true }); f.Frame(time += .1);
            f.Change(20, a => a with { Cast = f.Spell(38622, time, target: 101) }); f.Frame(time);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1);
            Check(f.Native.SeekerBaits.Count == 1, "Homing ordinary Finish retains original bait");
            f.Effect(time += .1, 38624);
            Check(f.Native.SeekerBaits.Count == 0, "Homing real Effect clears all baits");
        }
    }

    private static void RoleDefenseConvertedShelter(CastrumFixture f, string component)
    {
        var zone = f.Native.Navigation(f.NativeViewer).Single(z => z.Component == component);
        var geometry = f.Native.ConvertNavigation(zone, f.Center, f.Native.SampleRadius).Single();
        foreach (var epsilon in new[] { 0f, .5f })
            for (var x = -22; x <= 22; x += 2)
                for (var z = -22; z <= 22; z += 2)
                {
                    var point = f.Center + new Vector3(x, 0, z);
                    if (Vector3.Distance(point, f.Center) > f.Native.SampleRadius) continue;
                    Check(geometry.Contains(point, epsilon) == (zone.Distance(point.X, point.Z) <= epsilon),
                        $"Role defense {component} published complement retains raw predicate and solver margin");
                }
        if (component != "Fractures") return;
        var interior = ((MasterPlayer.Mechanics.Bozja.RoleDefenseShelterTemplate)zone.Shape!).Interior;
        var sector = (MasterPlayer.Mechanics.PilgrimsTraverse.PtDonutSectorTemplate)interior.Shape!;
        Vector3 Point(float angle) => interior.Origin + new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle)) * (sector.Inner * 1.02f);
        var left = Point(interior.Rotation - 17f * MathF.PI / 180);
        var right = Point(interior.Rotation + 17f * MathF.PI / 180);
        Check(!geometry.Contains(left, 0) && !geometry.Contains(right, 0)
            && geometry.IntersectsSegment(left, right, 0),
            "Role defense annular shelter rejects a chord through the unsafe inner hole");
    }

    private static void RoleDefenseCold(BozjaDefinition definition)
    {
        using var f = RoleDefenseFixture(definition, false);
        if (f.Native.IsMightiest)
            f.Actors.Add(Cll1Fixture.Actor(30, 0x43E1, f.Center) with
                { Statuses = [new(4039, 0, 0, START.AddSeconds(100))], HitboxRadius = 2 });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true });
        f.Frame(.1);
        Check(!f.Native.Active, "Role defense primary combat alone never starts module");
        f.Change(20, a => a with { Cast = f.Spell(definition.Territory == 1214 ? 39032u : 38622u, .1, target: 101) });
        f.Change(100, a => a with { InCombat = true }); f.Frame(.2);
        Check(f.Native.Active, "Role defense Party zero combat cold starts current components");
        Check(f.Native.IsDreams ? f.Native.DelayedHits.Count == 1 : f.Native.SeekerBaits.Count == 1,
            "Role defense cold activation holds the original unresolved target before completion");
        f.Change(1, a => a with { Hp = 0 }); f.Frame(.3);
        Check(f.Native.Completed, "Role defense own primary HP0 completes independent module");
        Check(f.Native.SeekerBaits.Count == 0 && f.Native.DelayedHits.Count == 0,
            "Role defense completed components release original caster and target references");
    }

    private static void RoleDefenseState(CastrumFixture f)
    {
        if (f.Native.IsMightiest)
        {
            var source = f.Source!.Components.OfType<DirectionalParry>().Single();
            Check(source.ActorStates.SequenceEqual(f.Native.DefenseFractures), "Role defense exact fracture ordered dictionary");
        }
        else
        {
            var tower = f.Source!.Components.OfType<CastTowers>().Single();
            Check(tower.Towers.All(t => t.MinSoakers == f.Native.DefenseTowerSoakers && t.MaxSoakers == f.Native.DefenseTowerSoakers),
                "Dreams source mutable tower count contract");
            var source = f.Source.Components.OfType<InterceptTether>().Single();
            var tethers = (List<(Actor Player, Actor Enemy)>)typeof(InterceptTether).GetField("_tethers", BYREGOT_FLAGS)!.GetValue(source)!;
            Check(tethers.Select(t => (t.Player.InstanceID, t.Enemy.InstanceID))
                .SequenceEqual(f.Native.DefenseTethers.Select(t => (t.Player.Actor.Id, t.Enemy.Actor.Id))),
                "Dreams ordered original InterceptTether sides");
            var mask = (BitMask)typeof(InterceptTether).GetField("_tetheredPlayers", BYREGOT_FLAGS)!.GetValue(source)!;
            Check(mask.Raw == f.Native.DefenseTetheredSlots, "Dreams exact slot mask under original tether side mapping");
        }
    }

    private static void RoleDefenseRawContracts()
    {
        using var f = AegisOracleFixture();
        f.Frame(0);
        var assembly = typeof(BossModule).Assembly;
        foreach (var key in new[] { "DreamsOfANewDayP1", "DreamsOfANewDayP2", "TheMightiestShield" })
        {
            var ns = key.StartsWith("Dreams") ? "DreamsOfANewDay" : key;
            var type = assembly.GetType($"BossMod.Dawntrail.Quest.Role.{ns}.{key}", true)!;
            using var module = (BossModule)Activator.CreateInstance(type, [f.Session.World, f.Viewer])!;
            var bounds = (ArenaBoundsCustom)module.Arena.Bounds;
            if (Environment.GetEnvironmentVariable("ROLE_DEFENSE_ARENA_EXPORT") is { } output)
            {
                Directory.CreateDirectory(output);
                var parts = bounds.Polygon.Parts.Select(p => p.Vertices.Select(v => new[] { v.X, v.Z }).ToArray()).ToArray();
                File.WriteAllText(Path.Combine(output, key + ".json"), JsonSerializer.Serialize(new
                    { Center = new[] { bounds.Center.X, bounds.Center.Z }, bounds.Radius, Parts = parts }));
            }
            if (key != "TheMightiestShield") continue;
            var source = (GenericAOEs)Activator.CreateInstance(assembly.GetType(type.Namespace + ".NeedleGunOilShower", true)!,
                BYREGOT_FLAGS, null, [module], null)!;
            var native = new MightiestNeedleGun();
            var cases = new[] { (38619u, 8f), (38618u, 5f), (38712u, 2f), (38711u, 1f) };
            foreach (var (action, total) in cases)
            {
                var cast = new ActorCastInfo { Action = new(ActionType.Spell, action), TotalTime = total,
                    Location = new(1.137f + total, 777, -239.271f), Rotation = new(.713f) };
                source.OnCastStarted(f.Viewer, cast);
                native.Start(action, cast.Location, cast.Rotation.Rad, START.AddSeconds(total + .3f));
                CompareHeavyFlightAoes(source, native.Visible, f);
            }
            foreach (var action in new[] { 0u, 38618u, 38711u, 38619u, 38712u, 38712u })
            {
                source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, action) });
                native.Finish(action);
                CompareHeavyFlightAoes(source, native.Visible, f);
            }
        }
    }
}
