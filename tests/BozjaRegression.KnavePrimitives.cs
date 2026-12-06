using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Dungeons;
using KnaveSource = BossMod.Shadowbringers.Alliance.A31KnaveofHearts.A31KnaveofHearts;

internal static partial class BozjaRegression
{
    private static void RunKnavePrimitives(Action<string, Action> run)
    {
        run("Knave source primitives dynamic square subtraction round inset exact source bounds", KnaveArenaOracle);
        run("Knave source primitives strict reset animation preserves square history", KnaveArenaReset);
        run("Knave source primitives safety wall direction truncation rounding and snapshot clear", KnaveWallSnapshots);
        run("Knave source primitives first AI wall versus nearest movement and exact sixty boundary", KnaveWallSemantics);
        run("Knave source primitives raw ray collinear signed zero endpoints and randomized", KnaveRayOracle);
    }

    private sealed class KnaveOracle : IDisposable
    {
        internal readonly CastrumFixture Fixture = AegisOracleFixture();
        internal readonly KnaveSource Source;
        internal readonly BossComponent ArenaComponent;
        internal readonly GenericAOEs Impact;
        internal readonly GenericKnockback Lunge;
        internal readonly KnaveArena NativeArena = new();
        internal readonly List<Square> SourceSquares;
        internal KnaveLunge? NativeLunge;
        internal Actor Caster => Fixture.Session.World.Actors.Find(20)!;
        internal Actor Feature => Fixture.Session.World.Actors.Find(40)!;

        internal KnaveOracle()
        {
            Fixture.Actors.Add(Cll1Fixture.Actor(40, 0x1EA1A1, KnaveArena.Center));
            Fixture.Change(100, a => a with { Position = KnaveArena.Center, HitboxRadius = .5f });
            Fixture.Frame(0, compare: false);
            Source = new(Fixture.Session.World, Fixture.Session.World.Actors.Find(1)!);
            BossComponent Component(string name)
            {
                var component = (BossComponent)Activator.CreateInstance(typeof(KnaveSource).Assembly.GetType(typeof(KnaveSource).Namespace + "." + name, true)!,
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, [Source], null)!;
                Source.Components.Add(component);
                return component;
            }
            ArenaComponent = Component("ArenaChanges");
            Impact = (GenericAOEs)Component("ColossalImpact");
            Lunge = (GenericKnockback)Component("Lunge");
            SourceSquares = (List<Square>)ArenaComponent.GetType().GetField("Squares")!.GetValue(ArenaComponent)!;
        }

        internal void Box(Vector3 position)
        {
            Fixture.Change(20, a => a with { Position = position });
            Fixture.Frame((Fixture.Native.Now - START).TotalSeconds, compare: false);
            ArenaComponent.OnCastStarted(Caster, new ActorCastInfo { Action = new(ActionType.Spell, 24240) });
            NativeArena.Squares.Add(position with { Y = 0 });
        }

        internal void Animation(uint state, double at)
        {
            Fixture.Frame(at, compare: false);
            ArenaComponent.OnActorEAnim(Feature, state);
            NativeArena.Animation(Feature.OID, state, Fixture.Native.Now);
        }

        internal void Start(float rotation)
        {
            var cast = new ActorCastInfo { Action = new(ActionType.Spell, 24241), Rotation = new(rotation),
                Location = new(-801.137f, 0, -723.271f), TotalTime = 8 };
            Lunge.OnCastStarted(Caster, cast);
            var source = Lunge.ActiveKnockbacks(0, Fixture.Viewer)[0];
            NativeLunge = new(cast.LocXZ.ToVec3(), rotation, source.Activation, NativeArena.Squares, KnaveArena.Center);
            NativeArena.Squares.Clear();
            Check(SourceSquares.Count == 0 && NativeArena.Squares.Count == 0, "Knave Lunge consumes Squares only");
            Check(source.Origin.ToVec3() == NativeLunge.Origin && source.Direction.Rad == NativeLunge.Rotation,
                "Knave raw Lunge origin and direction");
            Check(source.SafeWalls.Select(w => (w.Vertex1.ToVec3(), w.Vertex2.ToVec3())).SequenceEqual(NativeLunge.Walls),
                "Knave exact truncation versus Round90 safe wall vertices");
        }

        public void Dispose()
        {
            Source.Dispose();
            Fixture.Dispose();
        }
    }

    private static void KnaveArenaOracle()
    {
        var center = KnaveArena.Center;
        foreach (var boxes in new Vector3[][] { [], [center], [center + Vector3.UnitX * 29],
            [center + new Vector3(10, 0, 10), center + new Vector3(-10, 0, -10)],
            [center, center, center + new Vector3(.137f, 0, .271f)] })
        {
            using var f = new KnaveOracle();
            foreach (var p in boxes) f.Box(p);
            f.Animation(0x00010002, 1);
            Check(f.Source.Arena.Bounds.Radius == f.NativeArena.Radius, "Knave exact custom bounds radius");
            var random = new Random(311);
            for (var i = 0; i < 8192; ++i)
            {
                var p = center + new Vector3((float)(random.NextDouble() * 64 - 32), 0, (float)(random.NextDouble() * 64 - 32));
                Check(f.Source.Arena.InBounds(new(p.X, p.Z)) == f.NativeArena.Geometry.Contains(p, 0),
                    $"Knave source/native dynamic arena point {p} boxes={boxes.Length}");
            }
            var bounds = (ArenaBoundsCustom)f.Source.Arena.Bounds;
            foreach (var part in bounds.Polygon.Parts)
                foreach (var vertex in part.Vertices)
                {
                    var x = center.X + vertex.X;
                    var z = center.Z + vertex.Z;
                    foreach (var xx in new[] { MathF.BitDecrement(x), x, MathF.BitIncrement(x) })
                        foreach (var zz in new[] { MathF.BitDecrement(z), z, MathF.BitIncrement(z) })
                            Check(f.Source.Arena.InBounds(new(xx, zz)) == f.NativeArena.Geometry.Contains(new(xx, 0, zz), 0),
                                "Knave dynamic polygon world vertex ULP");
                }
            Check(f.NativeArena.Geometry.GetContours().Count == bounds.Polygon.Parts.Sum(p => 1 + p.HoleStarts.Count),
                "Knave contours preserve every island and hole");
            Check(((AllianceArenaGeometry)f.NativeArena.Geometry).FillPolygons!.Count > 0, "Knave actual triangle fill exists");
        }
    }

    private static void KnaveArenaReset()
    {
        using var f = new KnaveOracle();
        f.Box(KnaveArena.Center);
        f.Animation(0x00010002, 1);
        var old = f.NativeArena.Geometry;
        f.Animation(0x00040008, 2);
        Check(ReferenceEquals(old, f.NativeArena.Geometry) && f.Source.Arena.Bounds is ArenaBoundsCustom,
            "Knave reset at exact one second does nothing");
        f.Animation(0x00040008, 2.000001);
        Check(f.Source.Arena.Bounds is ArenaBoundsSquare && f.NativeArena.Radius == 30 && f.NativeArena.Squares.Count == 1,
            "Knave strictly later reset restores arena and preserves boxes");
        f.Animation(0x00010002, 3);
        Check(!f.NativeArena.Geometry.Contains(KnaveArena.Center, 0), "Knave old square history reapplies");
    }

    private static void KnaveWallSnapshots()
    {
        foreach (var deg in new[] { -90.004f, -90f, -.003f, 0f, 89.999f, 90f, 180f, 44.9f, 45.1f, -135.005f })
        {
            using var f = new KnaveOracle();
            f.Box(KnaveArena.Center + new Vector3(10.137f, 0, -12.271f));
            f.Box(KnaveArena.Center + new Vector3(-8.137f, 0, 13.271f));
            f.Start(deg * (MathF.PI / 180f));
            var first = f.NativeLunge!;
            f.Box(KnaveArena.Center);
            Check(first.Walls.Length == 2 && f.NativeArena.Squares.Count == 1, "Knave KB walls frozen after new box");
            LungeFinish(f, 24240);
            Check(f.Lunge.ActiveKnockbacks(0, f.Fixture.Viewer).Length == 1, "Knave unrelated Finish retains knockback");
            LungeFinish(f, 24241);
            Check(f.Lunge.ActiveKnockbacks(0, f.Fixture.Viewer).Length == 0, "Knave watched Finish clears knockback");
        }
        static void LungeFinish(KnaveOracle f, uint action)
            => f.Lunge.OnCastFinished(f.Caster, new ActorCastInfo { Action = new(ActionType.Spell, action) });
    }

    private static void KnaveWallSemantics()
    {
        using var f = new KnaveOracle();
        var center = KnaveArena.Center;
        f.Box(center + Vector3.UnitZ * 24.5f);
        f.Box(center + Vector3.UnitZ * 14.5f);
        f.Start(0);
        var native = f.NativeLunge!;
        var source = f.Lunge.ActiveKnockbacks(0, f.Fixture.Viewer)[0];
        var direction = source.Direction.ToDirection();
        var rect = center + new Vector3(-10, 0, 15);
        var oracle = new SDKnockbackFixedDirectionAgainstSafewallsPlusRectAOE(direction, source.SafeWalls, 60, source.SafeWalls.Length,
            new(rect.X, rect.Z), new(0, 1), 61, 10);
        Check(oracle.Distance(new(center.X, center.Z)) == 0 && native.Distance(center, rect, 0) == 0,
            "Knave first farther wall blocked even when nearest is safe");
        var actual = f.Lunge.CalculateMovements(0, f.Fixture.Viewer).Single();
        var landing = native.Landing(center, .5f, (_, _) => throw new InvalidOperationException("Expected real safe wall hit"));
        Check(actual.to.ToVec3() == landing && landing.Z < center.Z + 11, "Knave movement independently picks nearer wall");
        foreach (var wall in source.SafeWalls)
        {
            var p = wall.Vertex1 - 60f * direction;
            var expected = new SDKnockbackFixedDirectionAgainstSafewalls(direction, [wall], 60, 1).Distance(p);
            // Exact boundary is compared via the real ray primitive, without
            // rewriting the source's strict-60 condition as a tolerance.
            Check(KnaveLunge.RaySegment(p.ToVec3(), direction.ToVec3(), wall.Vertex1.ToVec3(), wall.Vertex2.ToVec3())
                == Intersect.RaySegment(p, direction, wall.Vertex1, wall.Vertex2), "Knave sixty boundary raw ray");
            Check(expected == 0, "Knave AI wall exactly sixty is forbidden");
        }
        var random = new Random(312);
        for (var i = 0; i < 8192; ++i)
        {
            var p = center + new Vector3((float)(random.NextDouble() * 64 - 32), 0, (float)(random.NextDouble() * 64 - 32));
            Check(oracle.Distance(new(p.X, p.Z)) == native.Distance(p, rect, 0), "Knave first-wall plus rect exact boolean SDF");
        }
    }

    private static void KnaveRayOracle()
    {
        void Compare(Vector3 p, Vector3 d, Vector3 a, Vector3 b)
        {
            var expected = Intersect.RaySegment(new WPos(p.X, p.Z), new WDir(d.X, d.Z), new WPos(a.X, a.Z), new WPos(b.X, b.Z));
            Check(expected.Equals(KnaveLunge.RaySegment(p, d, a, b)), "Knave exact source RaySegment");
        }
        Compare(default, Vector3.UnitX, -Vector3.UnitX, Vector3.UnitX);
        Compare(default, new(1, 0, -0f), default, Vector3.UnitX);
        Compare(default, new(1, 0, 1e-8f), new(-1, 0, 1e-8f), new(1, 0, 1e-8f));
        var random = new Random(313);
        for (var i = 0; i < 16384; ++i)
        {
            Vector3 Point() => new((float)(random.NextDouble() * 100 - 50), 0, (float)(random.NextDouble() * 100 - 50));
            Compare(Point(), KnaveLunge.ToDirection((float)(random.NextDouble() * MathF.Tau)), Point(), Point());
        }
    }
}
