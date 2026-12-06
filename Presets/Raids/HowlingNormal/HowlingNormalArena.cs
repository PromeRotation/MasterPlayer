using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal static class HowlingNormalArena
{
    private const float SCALE = 1048576f;
    internal static readonly Vector3 Center = new(100, 0, 100);
    internal static readonly IGeometryShape Start = Build(17, []);
    internal static readonly IGeometryShape End = Build(12, []);
    private static readonly (Vector2 Center, float Degrees)[] pillars =
    [
        (new(100, 88.5f), 0), (new(100, 88.5f), -55), (new(100, 88.5f), -30),
        (new(109.917f, 105.619f), -175), (new(109.917f, 105.619f), -150), (new(109.917f, 105.619f), -120),
        (new(90.075f, 105.619f), 89.98f), (new(90.075f, 105.619f), 105), (new(90.075f, 105.619f), 75),
        (new(109.959f, 94.25f), -125), (new(109.959f, 94.25f), -60), (new(109.959f, 94.25f), -89.98f),
        (new(100, 111.5f), 125), (new(100, 111.5f), 0), (new(100, 111.5f), -150),
        (new(90.041f, 94.25f), 5), (new(90.041f, 94.25f), 60), (new(90.041f, 94.25f), 30),
    ];

    internal static IGeometryShape WithPillars(IReadOnlyList<int> indices) => Build(12, indices);
    internal static IGeometryShape EndAt(Vector3 center)
    {
        if (center == Center) return End;
        var local = ((AllianceArenaGeometry)End).RelativeContours.ToArray();
        return new AllianceArenaGeometry(center, local, DungeonPolygonFill.Create(local));
    }

    private static IGeometryShape Build(float radius, IReadOnlyList<int> indices)
    {
        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject([Polygon(new(100, 100), radius, 40, 0)]);
        clipper.AddClip(new Paths64(indices.Select(i => Polygon(pillars[i].Center, 3.5f, 20, pillars[i].Degrees))));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("HowlingBlade arena subtraction failed.");
        var world = result.Select(p => p.Select(v => new Vector2(v.X * (1f / SCALE), v.Y * (1f / SCALE))).ToArray()).ToArray();
        var points = world.SelectMany(p => p).ToArray();
        var center = new Vector2((points.Min(p => p.X) + points.Max(p => p.X)) * .5f,
            (points.Min(p => p.Y) + points.Max(p => p.Y)) * .5f);
        var local = world.Select(p => p.Select(v => v - center).ToArray()).ToArray();
        return new AllianceArenaGeometry(new(center.X, 0, center.Y), local, DungeonPolygonFill.Create(local));
    }

    private static Path64 Polygon(Vector2 center, float radius, int count, float degrees)
    {
        var path = new Path64();
        var increment = MathF.Tau / count;
        var rotation = degrees * (MathF.PI / 180);
        for (var i = 0; i < count; ++i)
        {
            var (sin, cos) = Math.SinCos(i * increment + rotation);
            path.Add(new Point64((radius * (float)sin + center.X) * SCALE, (radius * (float)cos + center.Y) * SCALE));
        }
        return path;
    }
}
