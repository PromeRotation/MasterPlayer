using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunGeryon(Action<string, Action> run)
    {
        run("Geryon ordinary casts cold activation three arenas charge and damage", GeryonOrdinary);
        run("Geryon arena hole accumulation repeat reset old center and border", GeryonArena);
        run("Geryon kegs hidden raw list reveal displacement swap and flags", GeryonKegs);
        run("Geryon rotation and boulder count version cached forecasts", GeryonSequences);
        run("Geryon sewage FIFO paired effects and inverted middle", GeryonSewage);
        run("Geryon Intake strips raw count hidden targets immunity and walls", GeryonIntake);
        run("Geryon Shockwave original ground order snapshots and movements", GeryonShockwave);
        run("Geryon Runoff first donut fallback and zero direction", GeryonRunoff);
        run("Geryon analytic host geometry retains large forbidden complements", GeryonGeometry);
        run("Geryon duplicate caster Finish first and completely removed arena", GeryonBoundaries);
    }

    private static CastrumFixture GeryonFixture(bool combat = true, Vector3 center = default)
    {
        var f = new CastrumFixture(combat, alliance: SildihnGeryonCatalog.Definition) { ContentFinderOverride = 868 };
        foreach (var actor in f.Actors.ToArray())
            f.Change(actor.Id, a => a with { Position = a.Position + center, HitboxRadius = a.Id >= 100 ? .5f : a.HitboxRadius });
        return f;
    }

    private static void GeryonMap(CastrumFixture f, double at, byte index, uint state)
        => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Native.MapEffect(index, state));

    private static void GeryonAddKeg(CastrumFixture f, ulong id, bool blue, Vector3 position)
        => f.Actors.Add(Cll1Fixture.Actor(id, blue ? 0x39C9u : 0x398Cu, position));

    private static void GeryonOrdinary()
    {
        foreach (var center in new[] { Vector3.Zero, new Vector3(-213, 0, 101), new Vector3(183, 0, 177) })
        {
            using var f = GeryonFixture(false, center);
            f.Change(20, a => a with { Cast = f.Spell(29905, point: center) });
            f.Frame(0); f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
            f.Change(20, a => a with { Cast = null }); f.Frame(.2);
            var at = 1d;
            foreach (var action in new uint[] { 29896, 29906, 29903, 29900, 29901, 29904, 29905 })
            {
                f.Change(20, a => a with { Cast = f.Spell(action, at, point: center + new Vector3(12, 0, -7)) });
                f.Frame(at++);
                f.Change(20, a => a with { Cast = null }); f.Frame(at++);
            }
        }
    }

    private static void GeryonArena()
    {
        using (var f = GeryonFixture(center: new(-213, 0, 101)))
        {
            f.Frame(0);
            f.Change(20, a => a with { Cast = f.Spell(29903, 1) }); f.Frame(1);
            f.Change(20, a => a with { Cast = null }); f.Frame(2);
            GeryonMap(f, 3, 0x13, 0x80004);
        }
        using (var f = GeryonFixture(center: new(183, 0, 177)))
        {
            f.Frame(0);
            GeryonMap(f, 1, 5, 0x800040);
            GeryonMap(f, 2, 5, 0x800040);
            GeryonMap(f, 3, 7, 0x800040);
            GeryonMap(f, 4, 6, 0x80004); // reset must preserve pending holes and previews
            GeryonMap(f, 5, 8, 0x8000400);
            GeryonArenaPoints(f);
            GeryonMap(f, 6, 6, 0x800040);
            GeryonMap(f, 7, 5, 0x8000400); // subtract from previous auto center
            GeryonArenaPoints(f);
            GeryonMap(f, 8, 5, 0x80004);
        }
    }

    private static void GeryonArenaPoints(CastrumFixture f)
    {
        for (var x = 160f; x < 207; x += .713f)
            for (var z = 155f; z < 201; z += .617f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0), "Geryon cut world polygon");
    }

    private static void GeryonKegs()
    {
        using var f = GeryonFixture(); f.Frame(0);
        var at = 1d;
        foreach (var state in new uint[] { 0x200010, 0x20001 })
        {
            GeryonMap(f, at++, 9, state);
            GeryonMap(f, at++, 10, 0x2000100);
            for (var i = 0; i < 5; ++i) GeryonAddKeg(f, (ulong)(30 + i), i % 2 == 0, new(i - 2, 0, 10));
            f.Frame(at++);
            f.Change(20, a => a with { Cast = f.Spell(29904, at) }); f.Frame(at++);
            f.Change(20, a => a with { Cast = null }); f.Frame(at++);
            f.Change(30, a => a with { Cast = f.Spell(29908, at) }); f.Frame(at++);
            f.Change(30, a => a with { Cast = null }); f.Frame(at++);
            f.Actors.RemoveAll(a => a.Id is >= 30 and < 40); f.Frame(at++);
            foreach (var action in new uint[] { 29900, 29901, 29896, 29897, 29905, 29911 })
            {
                GeryonAddKeg(f, 30, false, new(0, 0, 10));
                GeryonAddKeg(f, 31, true, new(1, 0, 15));
                f.Frame(at++);
                Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "Explosion"), "Geryon new hidden kegs");
                f.Change(20, a => a with { Rotation = .1f, Cast = f.Spell(action, at) }); f.Frame(at++);
                f.Change(30, a => a with { Position = new(50, 0, 50), Dead = true }); f.Frame(at++);
                f.Change(20, a => a with { Cast = null }); f.Frame(at++);
                f.Change(31, a => a with { Cast = f.Spell(29909, at) }); f.Frame(at++);
                f.Change(31, a => a with { Cast = null }); f.Frame(at++);
                f.Actors.RemoveAll(a => a.Id is 30 or 31); f.Frame(at++);
            }
        }
    }

    private static void GeryonSequences()
    {
        using var f = GeryonFixture(); f.Frame(0);
        f.Effect(.1, 29899);
        var at = 1d;
        foreach (var action in new uint[] { 29898, 29897 })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, at, point: new(3, 0, -2)) with { Rotation = .3f } });
            f.Frame(at++); f.Change(20, a => a with { Cast = null }); f.Frame(at++);
            f.Frame(at += 20); // unchanged cache must retain its old forecast
            for (var i = 0; i < 6; ++i) f.Effect(at++, i == 0 ? action : 29899);
        }
        foreach (var state in new uint[] { 0x20001, 0x200010, 0x2000100, 0x800040 })
        {
            GeryonMap(f, at++, 10, state);
            f.Frame(at += 20);
            var lines = ((Exaflare)f.Source!.Components.Single(c => c.GetType().Name == "RollingBoulder")).Lines;
            while (lines.Count != 0)
            {
                var p = lines[0].Next.ToVec3() + Vector3.UnitZ * 5;
                f.Change(20, a => a with { Position = p }); f.Frame(at++);
                f.Effect(at++, 29914);
            }
        }
    }

    private static void GeryonSewage()
    {
        using var f = GeryonFixture(center: new(183, 0, 177)); f.Frame(0);
        for (byte i = 5; i <= 8; ++i) GeryonMap(f, i - 4, i, 0x20001);
        for (var i = 0; i < 4; ++i) f.Effect(5 + i, 29912);
        GeryonMap(f, 9, 5, 0x20001); GeryonMap(f, 10, 6, 0x20001);
        f.Effect(11, 29912); f.Effect(12, 29912);
    }

    private static void GeryonIntake()
    {
        foreach (var state in new uint[] { 0x200010, 0x20001 })
        {
            using var f = GeryonFixture(); f.Frame(0);
            GeryonMap(f, 1, 9, state);
            for (var i = 0; i < 4; ++i) GeryonAddKeg(f, (ulong)(30 + i), i is 0 or 2, new(i - 2, 0, 4 - i * 5));
            f.Frame(2);
            foreach (var p in new[] { new Vector3(0, 0, 15), new(0, 0, 5), new(0, 0, -5), new(0, 0, -15), new(19, 0, 15) })
            {
                f.Change(100, a => a with { Position = p, HitboxRadius = .5f }); f.Frame(3);
                GeryonCompareMovement(f, "Intake");
            }
            f.Change(100, a => a with { Statuses = [new ReplayStatus(1209, 0, 100, START.AddSeconds(50))] }); f.Frame(4);
            GeryonCompareMovement(f, "Intake");
            f.Change(100, a => a with { Statuses = [] }); f.Frame(5);
            f.Effect(6, 29913);
            GeryonCompareMovement(f, "Intake");
            // No donuts: the source still publishes with two default targets.
            f.Actors.RemoveAll(a => a.Id is >= 30 and < 40); f.Frame(7);
            GeryonMap(f, 8, 9, state);
            for (var i = 0; i < 4; ++i) GeryonAddKeg(f, (ulong)(40 + i), false, new(i, 0, 3));
            f.Frame(9);
        }
    }

    private static void GeryonShockwave()
    {
        using var f = GeryonFixture();
        for (var i = 0; i < 4; ++i) f.Actors.Add(Cll1Fixture.Actor((ulong)(40 + i), 0x1EB7F0, new(10 + i, 0, 8 - i * 5)) with { EventState = (byte)(i == 0 ? 7 : 0) });
        f.Frame(0);
        f.Actors.RemoveAll(a => a.Id == 40);
        f.Actors.Add(Cll1Fixture.Actor(44, 0x1EB7F0, new(-12, 0, 8)) with { EventState = 7 });
        f.Frame(.5); // source Enemies cache appends after the three original survivors
        f.Change(20, a => a with { Cast = f.Spell(29910, 1) }); f.Frame(1);
        f.Change(20, a => a with { Cast = null }); f.Frame(2);
        f.Effect(2.1, 29910);
        f.Change(1, a => a with { Cast = f.Spell(29902, 3) }); f.Frame(3);
        f.Change(41, a => a with { Position = new(-17, 0, 17) }); f.Frame(4);
        foreach (var x in new[] { -18f, -1f, 0f, 1f, 18f })
        {
            f.Change(100, a => a with { Position = new(x, 0, 3) }); f.Frame(5);
            GeryonCompareMovement(f, "Shockwave");
        }
        f.Change(100, a => a with { Statuses = [new ReplayStatus(1209, 0, 100, START.AddSeconds(40))] }); f.Frame(6);
        f.Change(1, a => a with { Cast = null }); f.Frame(7);
    }

    private static void GeryonRunoff()
    {
        foreach (var donut in new[] { false, true })
        {
            using var f = GeryonFixture(); f.Frame(0);
            if (donut) { GeryonAddKeg(f, 30, true, new(0, 0, 10)); f.Frame(.5); }
            f.Change(20, a => a with { Cast = f.Spell(29911, 1) }); f.Frame(1);
            foreach (var p in new[] { Vector3.Zero, new(0, 0, -10), new(5, 0, 7), new(15, 0, 5) })
            {
                f.Change(100, a => a with { Position = p }); f.Frame(2);
                GeryonCompareMovement(f, "RunawayRunoff");
            }
            f.Change(100, a => a with { Statuses = [new ReplayStatus(1209, 0, 100, START.AddSeconds(50))] }); f.Frame(3);
            f.Change(20, a => a with { Cast = null }); f.Frame(4);
        }
    }

    private static void GeryonCompareMovement(CastrumFixture f, string component)
    {
        var source = ((GenericKnockback)f.Source!.Components.Single(c => c.GetType().Name == component)).CalculateMovements(0, f.Viewer);
        var native = f.Native.GeryonMovements(f.NativeViewer, f.Native.ActiveRules.Single(r => r.Component == component)).ToArray();
        Check(source.Count == native.Length, "Geryon movement count " + component);
        for (var i = 0; i < native.Length; ++i)
            Check(source[i].from.ToVec3() == native[i].From && source[i].to.ToVec3() == native[i].To,
                $"Geryon exact movement {component}/{i}: {source[i].to}/{native[i].To}");
    }

    private static void GeryonGeometry()
    {
        using var f = GeryonFixture(); f.Frame(0);
        GeryonMap(f, 1, 9, 0x200010);
        for (var i = 0; i < 4; ++i) GeryonAddKeg(f, (ulong)(30 + i), i < 2, new(0, 0, i * 5));
        f.Frame(2);
        f.Change(20, a => a with { Cast = f.Spell(29911, 3) }); f.Frame(3);
        foreach (var zone in f.Native.Navigation(f.NativeViewer).Where(z => z.Shape is GeryonKnockbackTemplate))
        {
            var geometry = f.Native.ConvertNavigation(zone, f.Native.Center, f.Native.SampleRadius).Single();
            var template = (GeryonKnockbackTemplate)zone.Shape!;
            ShapeDistance oracle = template.Component == "Intake"
                ? new SDKnockbackWithWallsAwayFromOriginMultiAimIntoDonuts(template.Strips.Select(c =>
                    (new WPos(c.Origin.X, c.Origin.Z), new Angle(c.Rotation).ToDirection())).ToArray(), 4, 40, 5, 25,
                    template.Targets.Select(p => new WPos(p.X, p.Z)).ToArray(), 6, 2)
                : new SDKnockbackInCircleAwayFromOrigin(new(template.Targets[0].X, template.Targets[0].Z), new(template.Origin.X, template.Origin.Z), 18, 7);
            foreach (var x in new[] { -19f, 0f, 19f, float.NaN, float.PositiveInfinity })
                foreach (var z in new[] { -19f, 0f, 19f })
                    Check(oracle.Distance(new(x, z)) == zone.Distance(x, z), "Geryon source zero/nonfinite predicate");
            for (var x = -19f; x <= 19; x += 1.371f)
                for (var z = -19f; z <= 19; z += 1.713f)
                    Check(geometry.Contains(new(x, 0, z), 0) == oracle.Contains(new(x, z)), "Geryon host point complement");
            Check(geometry.GetContours().Count != 0, "Geryon complement must not disappear");
            for (var i = 0; i < 20; ++i)
            {
                var start = new Vector3(-18, 0, i - 10);
                var end = new Vector3(18, 0, 10 - i);
                var sampled = Enumerable.Range(0, 1001).Any(j => oracle.Contains(new(start.X + (end.X - start.X) * j / 1000,
                    start.Z + (end.Z - start.Z) * j / 1000)));
                Check(geometry.IntersectsSegment(start, end, 0) == sampled, "Geryon analytic segment");
            }
        }
    }

    private static void GeryonBoundaries()
    {
        using (var f = GeryonFixture())
        {
            f.Frame(0);
            f.Change(20, a => a with { Cast = f.Spell(29904, 1) }); f.Frame(1);
            var caster = f.Session.World.Actors.Find(20)!;
            f.Source!.Components.Single(c => c.GetType().Name == "ColossalSlam").OnCastStarted(caster, caster.CastInfo!);
            f.Native.Start(f.Native.Actors[20]);
            f.Compare();
            f.Change(20, a => a with { Cast = null }); f.Frame(2);
            Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "ColossalSlam") == 1,
                "Geryon duplicate same caster removes only first");
        }
        using (var f = GeryonFixture(center: new(183, 0, 177)))
        {
            f.Frame(0);
            for (byte i = 5; i <= 8; ++i) GeryonMap(f, i - 4, i, 0x800040);
            GeryonMap(f, 5, 5, 0x8000400);
            Check(f.Native.Center == default && f.Native.SampleRadius == float.MaxValue
                && !f.Native.Arena.Contains(default, 0), "Geryon empty source polygon callback commits");
            GeryonMap(f, 6, 6, 0x80004);
        }
        using (var f = GeryonFixture())
        {
            for (var i = 0; i < 4; ++i) f.Actors.Add(Cll1Fixture.Actor((ulong)(40 + i), 0x1EB7F0, new(i, 0, 8)));
            f.Frame(0);
            f.Change(20, a => a with { Cast = f.Spell(29902, 1) }); f.Frame(1);
            f.Actors.RemoveAll(a => a.Oid == 0x1EB7F0); f.Frame(2);
            var caster = f.Session.World.Actors.Find(20)!;
            Exception? sourceError = null, nativeError = null;
            try { f.Source!.Components.Single(c => c.GetType().Name == "Shockwave").OnCastStarted(caster, caster.CastInfo!); }
            catch (ArgumentOutOfRangeException e) { sourceError = e; }
            try { f.Native.Start(f.Native.Actors[20]); }
            catch (ArgumentOutOfRangeException e) { nativeError = e; }
            Check(sourceError != null && nativeError != null, "Geryon insufficient sludge preserves source callback failure");
            f.Compare(); // both retain the two appended knockbacks and the old snapshots
            f.Change(20, a => a with { Cast = null }); f.Frame(3);
        }
    }
}
