using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal static class SildihnGeryonArena
{
    private const float SCALE = 1048576f;

    internal static (IGeometryShape Shape, float Radius) Cut(Vector3 center, IReadOnlyList<Vector3> holes)
    {
        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject([Square(center, 19.5f)]);
        clipper.AddClip(new Paths64(holes.Select(p => Square(p, 10))));
        var difference = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, difference))
            throw new InvalidOperationException("Geryon arena subtraction failed.");
        var world = difference.Select(p => p.Select(v => new Vector2(v.X / SCALE, v.Y / SCALE)).ToArray()).ToArray();
        var vertices = world.SelectMany(p => p).ToArray();
        if (vertices.Length == 0)
            return (new PolygonRegionGeometry(default, [], [], []), float.MaxValue);
        // ArenaBoundsCustom computes the center and radius from the surviving world polygon.
        var minX = vertices.Min(p => p.X);
        var maxX = vertices.Max(p => p.X);
        var minZ = vertices.Min(p => p.Y);
        var maxZ = vertices.Max(p => p.Y);
        var midpoint = new Vector2((minX + maxX) * .5f, (minZ + maxZ) * .5f);
        var local = world.Select(p => p.Select(v => v - midpoint).ToArray()).ToArray();
        return (new AllianceArenaGeometry(new(midpoint.X, 0, midpoint.Y), local, DungeonPolygonFill.Create(local)),
            Math.Max((maxX - minX) * .5f, (maxZ - minZ) * .5f));
    }

    private static Path64 Square(Vector3 center, float halfWidth)
        => new(new Vector2[]
        {
            new(center.X + halfWidth, center.Z + halfWidth), new(center.X - halfWidth, center.Z + halfWidth),
            new(center.X - halfWidth, center.Z - halfWidth), new(center.X + halfWidth, center.Z - halfWidth),
        }.Select(p => new Point64(p.X * SCALE, p.Y * SCALE)));
}
