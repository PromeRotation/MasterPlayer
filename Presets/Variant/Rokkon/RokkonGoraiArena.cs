using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal static class RokkonGoraiArena
{
    private const float SCALE = 1048576f;

    internal static IGeometryShape Build(Vector3 center, IReadOnlyList<Vector3> octagons)
    {
        if (octagons.Count == 0) return new RectangleGeometry(center, 0, 40, 40);
        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject([new Path64(new Vector2[]
        {
            new(center.X + 20, center.Z - 20), new(center.X - 20, center.Z - 20),
            new(center.X - 20, center.Z + 20), new(center.X + 20, center.Z + 20),
        }.Select(p => new Point64(p.X * SCALE, p.Y * SCALE)))]);
        clipper.AddClip(new Paths64(octagons.Select(p => Octagon(p, 9.698552f))));
        var difference = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, difference))
            throw new InvalidOperationException("Gorai arena subtraction failed.");
        clipper.Clear();
        clipper.AddSubject(difference);
        clipper.AddClip(new Paths64(octagons.Select(p => Octagon(p, 7.2858f))));
        var union = new Paths64();
        if (!clipper.Execute(ClipType.Union, FillRule.NonZero, union))
            throw new InvalidOperationException("Gorai arena union failed.");
        var world = union.Select(p => p.Select(v => new Vector2(v.X * (1f / SCALE), v.Y * (1f / SCALE))).ToArray()).ToArray();
        var points = world.SelectMany(p => p).ToArray();
        var autoCenter = new Vector2((points.Min(p => p.X) + points.Max(p => p.X)) * .5f,
            (points.Min(p => p.Y) + points.Max(p => p.Y)) * .5f);
        var local = world.Select(p => p.Select(v => v - autoCenter).ToArray()).ToArray();
        return new AllianceArenaGeometry(new(autoCenter.X, 0, autoCenter.Y), local, DungeonPolygonFill.Create(local));
    }

    private static Path64 Octagon(Vector3 center, float radius)
    {
        var path = new Path64();
        var increment = MathF.Tau / 8;
        var rotation = 22.5f * (MathF.PI / 180);
        for (var i = 0; i < 8; ++i)
        {
            var (sin, cos) = Math.SinCos(i * increment + rotation);
            path.Add(new Point64((radius * (float)sin + center.X) * SCALE, (radius * (float)cos + center.Z) * SCALE));
        }
        return path;
    }
}
