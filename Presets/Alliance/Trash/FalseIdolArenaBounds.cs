using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class FalseIdolArenaBounds
{
    private const float SCALE = 1048576f;
    private readonly Vector2[][]? contours;
    private readonly Vector2[][]? triangles;
    internal Vector3 AutoCenter { get; }
    internal float Radius { get; }

    internal FalseIdolArenaBounds(float half)
    {
        AutoCenter = new(-700, 0, -700);
        Radius = half;
    }

    internal FalseIdolArenaBounds(IEnumerable<Vector3[]> holes)
    {
        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject([Path(Rectangle(new(-700, 0, -700), 25, 25))]);
        clipper.AddClip(new Paths64(holes.Select(Path)));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("FalseIdol arena subtraction failed.");
        var world = result.Select(p => p.Select(v => new Vector2(v.X * (1f / SCALE), v.Y * (1f / SCALE))).ToArray()).ToArray();
        var vertices = world.SelectMany(p => p).ToArray();
        var min = new Vector2(vertices.Min(p => p.X), vertices.Min(p => p.Y));
        var max = new Vector2(vertices.Max(p => p.X), vertices.Max(p => p.Y));
        var center = (min + max) * .5f;
        AutoCenter = new(center.X, 0, center.Y);
        Radius = Math.Max(Math.Max(Math.Abs(max.X - center.X), Math.Abs(min.X - center.X)),
            Math.Max(Math.Abs(max.Y - center.Y), Math.Abs(min.Y - center.Y)));
        contours = world.Select(p => p.Select(v => v - center).ToArray()).ToArray();
        triangles = DungeonPolygonFill.Create(contours);
    }

    internal IGeometryShape Resolve(Vector3 center)
        => contours == null ? new RectangleGeometry(center, 0, 2 * Radius, 2 * Radius)
            : new AllianceArenaGeometry(center, contours, triangles);

    internal static Vector3[] Polygon(Vector3 position, float radius, Vector3 center)
    {
        var offset = position - center;
        var result = new Vector3[20];
        var increment = MathF.Tau / 20;
        for (var i = 0; i < result.Length; ++i)
        {
            var (sin, cos) = Math.SinCos(i * increment);
            result[i] = new(radius * (float)sin + offset.X, 0, radius * (float)cos + offset.Z);
        }
        return result;
    }

    internal static Vector3[] Rectangle(Vector3 center, float x, float z)
        => [center + new Vector3(x, 0, -z), center + new Vector3(-x, 0, -z),
            center + new Vector3(-x, 0, z), center + new Vector3(x, 0, z)];

    private static Path64 Path(Vector3[] points)
        => new(points.Select(p => new Point64(p.X * SCALE, p.Z * SCALE)));
}
