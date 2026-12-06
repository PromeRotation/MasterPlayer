using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunBruteNormal(Action<string, Action> run)
    {
        run("BruteNormal source standard parameters cold finish and max visibility", BruteStandard);
        run("BruteNormal source separated arena bounds center restore and inset vertices", BruteArena);
        run("BruteNormal source knockback landing primary origin zero vector immunity and finish", BruteKnockback);
        run("BruteNormal source dynamic sight original dead blockers stale safezones and finish", BruteSight);
        run("BruteNormal source icons actor target strict stack shared tank and bait FIFO", BruteIcons);
        run("BruteNormal source knockback exact predicate separated platforms no flight collision", BruteProjection);
        run("BruteNormal source all potential target priorities original enemy list and interrupt intent", BruteTargets);
        run("BruteNormal source same ID rebuilt bait target keeps mixed identity contracts", BruteAliases);
        run("BruteNormal production knockback near full forbidden geometry remains published", BrutePublishedKnockback);
    }

    private static CastrumFixture BruteFixture(bool combat = true)
        => new(combat, alliance: BruteNormalCatalog.Definition) { ContentFinderOverride = 1023 };

    private static void BruteStandard()
    {
        foreach (var rule in BruteNormalCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = BruteFixture(!cold);
                    BomberStart(f, 0, action, point: new(103, 0, 96));
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = new(95, 0, 103), Rotation = -1 }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }
        foreach (var action in new uint[] { 42309, 42286 })
        {
            using var f = BruteFixture(); f.Frame(0);
            for (var i = 0; i < 13; ++i)
            {
                var id = (ulong)(30 + i);
                f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, f.Center));
                BomberStart(f, 1 + i, action, id, total: 30 - i);
            }
            for (var i = 0; i < 13; ++i) BomberFinish(f, 20 + i, (ulong)(30 + i));
        }
    }

    private static void BruteArena()
    {
        using var f = BruteFixture(); f.Frame(0);
        void Compare()
        {
            Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, "Brute source arena Center");
            for (var x = 77f; x < 123; x += .71f)
                for (var z = -23f; z < 123; z += .73f)
                    Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                        $"Brute separated bounds {x:R},{z:R}");
            foreach (var point in f.Native.Arena.GetContours().SelectMany(p => p))
                Check(f.Source.Arena.InBounds(new(point.X, point.Z)) == f.Native.Arena.Contains(point, 0),
                    $"Brute exact arena vertex {point}");
        }
        void Map(double at, byte index)
        {
            f.Frame(at, compare: false, packet: new MechanicEventMapEffect(index, 0x20001),
                native: () => f.Region.MapEffect(index, 0x20001));
            Compare();
        }
        Compare();
        f.Change(20, a => a with { Cast = f.Spell(42287, 1) });
        f.Frame(1, compare: false);
        Compare();
        Map(2, 1); // Bounds only: retain the union's Center.
        Map(3, 0);
        Map(4, 1); // Bounds only: retain FinalCenter.
        var source = BossMod.Dawntrail.Raid.BruteAmbombinatorSharedBounds.BruteAmbombinatorSharedBounds.KnockbackArena;
        var inset = source.Polygon.Offset(-1);
        foreach (var point in BruteNormalArena.KnockbackInset.GetContours().SelectMany(p => p))
            foreach (var delta in new Vector3[] { default, new(.00001f, 0, 0), new(-.00001f, 0, 0),
                new(0, 0, .00001f), new(0, 0, -.00001f) })
            {
                var p = point + delta;
                Check(inset.Contains(new(p.X - source.Center.X, p.Z - source.Center.Z))
                    == BruteNormalArena.KnockbackInset.Contains(p, 0), $"Brute exact inset vertex {p}");
            }
    }

    private static void BruteKnockback()
    {
        using var f = BruteFixture(); f.Frame(0);
        BomberStart(f, 1, 42287);
        f.Change(1, a => a with { Position = new(102, 0, 101) }); f.Frame(2);
        f.Change(100, a => a with { Position = new(102, 0, 101) }); f.Frame(3);
        f.Change(100, a => a with { Position = new(100, 0, 90),
            Statuses = [new(160, 0, 100, START.AddSeconds(100)) { SlotIndex = 2 }] }); f.Frame(4);
        f.Frame(20); BomberFinish(f, 21);
    }

    private static void BruteSight()
    {
        using var f = BruteFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4782, new(100, 0, 106)) with { HitboxRadius = 3.4f, Dead = true });
        BomberStart(f, 1, 42285, point: new(100, 0, 100));
        f.Change(30, a => a with { Position = new(106, 0, 100) }); f.Frame(2);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(3);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4782, new(94, 0, 100)) with { HitboxRadius = 3.4f });
        f.Frame(4);
        BomberFinish(f, 5);
    }

    private static void BruteIcons()
    {
        void Icon(CastrumFixture f, double at, ulong actor, uint icon, ulong target = 0)
            => f.Frame(at, packet: new MechanicEventIcon(icon, target, actor),
                native: () => f.Region.Icon(actor, icon, target));
        using var f = BruteFixture(); f.Frame(0);
        Icon(f, 1, 100, 600, 101); f.Frame(2);
        f.Effect(3, 42272);
        Icon(f, 4, 101, 600); f.Change(101, a => a with { Position = new(105, 0, 99) }); f.Frame(5);
        f.Effect(6, 42273);
        Icon(f, 7, 100, 161); Icon(f, 8, 101, 161);
        f.Effect(9, 42278); f.Effect(10, 42278);
        f.Effect(11, 42278); // Empty queue still advances CastCounter.
        Icon(f, 12, 100, 161); f.Effect(13, 42278);
        Icon(f, 14, 100, 327, 101); Icon(f, 15, 101, 327, 100);
        f.Frame(30); f.Effect(31, 43154);
        f.Change(100, a => a with { Dead = true, Hp = 0 }); f.Frame(32);
    }

    private static void BruteProjection()
    {
        var source = BossMod.Dawntrail.Raid.BruteAmbombinatorSharedBounds.BruteAmbombinatorSharedBounds.KnockbackArena;
        var polygon = source.Polygon.Offset(-1);
        foreach (var origin in new Vector3[] { new(100, 0, 100), new(103, 0, 91), new(100, 0, 50) })
        {
            var expected = new SDKnockbackInComplexPolygonAwayFromOrigin(source.Center, new(origin.X, origin.Z), 58, polygon);
            var actual = new BruteNormalKnockbackTemplate(source.Center.ToVec3(), origin);
            for (var x = 77f; x < 123; x += .19f)
                for (var z = -23f; z < 123; z += .23f)
                    Check(expected.Distance(new(x, z)) == actual.Distance(x, z), $"Brute projected predicate {x:R},{z:R}");
            Check(expected.Distance(new(origin.X, origin.Z)) == actual.Distance(origin.X, origin.Z), "Brute zero direction predicate");
        }
        using var f = BruteFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(42287, 1) }); f.Frame(1, compare: false);
        foreach (var from in new Vector3[] { new(100, 0, 110), new(90, 0, 90), new(100, 0, 5), new(100, 0, 50) })
            for (var degrees = 0; degrees < 360; degrees += 15)
            {
                var direction = new WDir(MathF.Sin(degrees * (MathF.PI / 180)), MathF.Cos(degrees * (MathF.PI / 180)));
                var to = from + 80 * direction.ToVec3();
                var delta = new WDir(to.X - from.X, to.Z - from.Z);
                var length = delta.Length();
                var normalized = delta.Normalized();
                var hit = f.Source!.Arena.IntersectRayBounds(new(from.X, from.Z), normalized);
                Vector3? expected = f.Source.Arena.InBounds(new(to.X, to.Z)) ? to
                    : hit <= length ? from + (hit * normalized).ToVec3() : null;
                var actual = f.Native.BruteProjectedMarker(from, to);
                Check(expected.HasValue == actual.HasValue
                    && (!expected.HasValue || Vector3.DistanceSquared(expected.Value, actual!.Value) < .000001f),
                    $"Brute source projected marker {from}/{to}: {expected}/{actual}");
            }
        Check(f.Native.BruteProjectedMarker(new(100, 0, 110), new(100, 0, 168)) == new Vector3(100, 0, 120),
            "Brute upper separated platform marker uses actual polygon edge");
    }

    private static void BruteAliases()
    {
        using var f = BruteFixture(); f.Frame(0);
        f.Frame(1, packet: new MechanicEventIcon(327, 100, 101), native: () => f.Region.Icon(101, 327, 100));
        var old = f.Actors.Single(a => a.Id == 100);
        f.Actors.RemoveAll(a => a.Id == 100); f.Frame(2, compare: false);
        f.Actors.Add(old with { Position = new(115, 0, 115) }); f.Frame(3);
        f.Effect(4, 43154);
    }

    private static void BrutePublishedKnockback()
    {
        var shape = new BruteNormalKnockbackTemplate(BruteNormalArena.KnockbackCenter, BruteNormalArena.FirstCenter);
        var zone = new BozjaZone("brute/knockback", "NeoBombarianSpecialKB", START,
            shape, BruteNormalArena.KnockbackCenter, 0);
        var converted = zone.Convert(BruteNormalArena.KnockbackCenter, 70).ToArray();
        Check(converted.Length == 1 && converted[0].GetContours().Count != 0,
            "Brute near full dangerous complement must not disappear in grid sampler");
        Check(converted[0].Contains(new(100, 0, 90), 0) && !converted[0].Contains(new(100, 0, 86), 0),
            "Brute production exact landing predicate retains narrow safe landing region");
    }

    private static void BruteTargets()
    {
        using var f = BruteFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4782, f.Center));
        // ReplayFeedAdapter supplies sequential spawn indices; real characters
        // occupy even indices, required by AIHints.Enemies lookup.
        f.Actors.Add(Cll1Fixture.Actor(29, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4782, f.Center));
        f.Frame(1);
        var ai = new AIHints();
        foreach (var actor in f.Session.World.Actors) ai.PotentialTargets.Add(new(actor, -3, false));
        f.Source!.GetType().GetMethod("CalculateModuleAIHints",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(f.Source, [0, f.Viewer, default(PartyRolesConfig.Assignment), ai]);
        foreach (var enemy in ai.PotentialTargets)
            Check(enemy.Priority == f.Native.TargetPriority(f.Native.Actors[enemy.Actor.InstanceID].Actor),
                "Brute all PotentialTargets assigned source priority");
        f.Native.BruteEnemies().ToArray(); // Preserve the shared list through removal and insertion.
        f.Actors.RemoveAll(a => a.Id == 30);
        f.Actors.Add(Cll1Fixture.Actor(32, 0x4782, f.Center)); f.Frame(2);
        Check(f.Source.Enemies(0x4782).Select(a => a.InstanceID).SequenceEqual(
            f.Native.BruteEnemies().Skip(1).Select(a => a.Actor.Id)), "Brute original enemy cache order");
        BomberStart(f, 3, 43276, 31);
        var hints = new AIHints();
        var caster = f.Session.World.Actors.Find(31)!;
        var target = new AIHints.Enemy(caster, 0, false);
        hints.PotentialTargets.Add(target); hints.Enemies[caster.CharacterSpawnIndex] = target;
        f.Source.Components.Single(c => c.GetType().Name == "CrossingCrosswindsHint").AddAIHints(0, f.Viewer, default, hints);
        Check(target.ShouldBeInterrupted && !target.ShouldBeStunned
            && f.Native.BruteInterruptTargets.Single().Actor.Id == 31, "Brute interrupt caster diagnostic intent");
    }
}
