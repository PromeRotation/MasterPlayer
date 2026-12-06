using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ThaleiaPolygonHelpers
{
    internal static Vector2[] RectVertices(Vector2 center, float halfWidth, float halfHeight, float rotation = 0f)
    {
        var (s, c) = MathF.SinCos(rotation);
        // Forward = (s, c), Left = OrthoL(Forward) = (c, -s)
        var fx = s * halfHeight;
        var fz = c * halfHeight;
        var lx = c * halfWidth;
        var lz = -s * halfWidth;
        return
        [
            new(center.X + fx + lx, center.Y + fz + lz),
            new(center.X + fx - lx, center.Y + fz - lz),
            new(center.X - fx - lx, center.Y - fz - lz),
            new(center.X - fx + lx, center.Y - fz + lz),
        ];
    }

    internal static Vector2[] RectSeVertices(Vector2 start, Vector2 end, float halfWidth)
    {
        var dx = end.X - start.X;
        var dz = end.Y - start.Y;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        var center = new Vector2((start.X + end.X) * .5f, (start.Y + end.Y) * .5f);
        var rot = len > 0f ? MathF.Atan2(dx, dz) : 0f;
        return RectVertices(center, halfWidth, len * .5f, rot);
    }

    internal static ClipperPolygon BuildCustomBounds(
        IEnumerable<IReadOnlyList<Vector2>> unions,
        IEnumerable<IReadOnlyList<Vector2>>? differences,
        float offset,
        out Vector3 center,
        out float halfWidth,
        out float halfHeight,
        out float radius)
    {
        var poly = ClipperPolygon.Difference(unions, differences ?? [], out center, out halfWidth, out halfHeight, out radius);
        if (offset != 0f && !poly.IsEmpty)
        {
            poly = poly.Offset(offset);
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var part in poly.Parts)
                foreach (var v in part.Exterior)
                {
                    if (v.X < minX) minX = v.X;
                    if (v.X > maxX) maxX = v.X;
                    if (v.Y < minZ) minZ = v.Y;
                    if (v.Y > maxZ) maxZ = v.Y;
                }
            if (minX <= maxX)
            {
                var cx = (minX + maxX) * 0.5f;
                var cz = (minZ + maxZ) * 0.5f;
                center = new(center.X + cx, center.Y, center.Z + cz);
                halfWidth = (maxX - minX) * 0.5f;
                halfHeight = (maxZ - minZ) * 0.5f;
                radius = MathF.Max(halfWidth, halfHeight);
            }
        }
        return poly;
    }

    internal static ClipperPolygon IntersectRelative(
        Vector3 origin,
        IEnumerable<IReadOnlyList<Vector2>> groupA,
        IEnumerable<IReadOnlyList<Vector2>> groupB)
    {
        var shift = new Vector2(origin.X, origin.Z);
        var pathsA = new Paths64();
        foreach (var r in groupA)
            pathsA.AddRange(ClipperPolygon.Simplify([r.Select(v => v - shift).ToArray()]));
        var cA = new Clipper64 { PreserveCollinear = false };
        cA.AddSubject(pathsA);
        var unionA = new Paths64();
        cA.Execute(ClipType.Union, FillRule.NonZero, unionA);

        var pathsB = new Paths64();
        foreach (var r in groupB)
            pathsB.AddRange(ClipperPolygon.Simplify([r.Select(v => v - shift).ToArray()]));
        var cB = new Clipper64 { PreserveCollinear = false };
        cB.AddSubject(pathsB);
        var unionB = new Paths64();
        cB.Execute(ClipType.Union, FillRule.NonZero, unionB);

        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject(unionA);
        clipper.AddClip(unionB);
        var tree = new PolyTree64();
        clipper.Execute(ClipType.Intersection, FillRule.NonZero, tree);

        var parts = new List<ClipperPolygon.Part>();
        Collect(tree, parts);
        return new([.. parts]);

        static void Collect(PolyPath64 parent, List<ClipperPolygon.Part> parts)
        {
            for (var i = 0; i < parent.Count; ++i)
            {
                var ext = parent[i];
                if (ext.Polygon == null || ext.Polygon.Count == 0) continue;
                var extPts = new Vector2[ext.Polygon.Count];
                for (var j = 0; j < ext.Polygon.Count; ++j)
                    extPts[j] = new(ext.Polygon[j].X * ClipperPolygon.InvScale, ext.Polygon[j].Y * ClipperPolygon.InvScale);
                var holes = new List<Vector2[]>();
                for (var j = 0; j < ext.Count; ++j)
                {
                    var hole = ext[j];
                    if (hole.Polygon == null || hole.Polygon.Count == 0) continue;
                    var holePts = new Vector2[hole.Polygon.Count];
                    for (var k = 0; k < hole.Polygon.Count; ++k)
                        holePts[k] = new(hole.Polygon[k].X * ClipperPolygon.InvScale, hole.Polygon[k].Y * ClipperPolygon.InvScale);
                    holes.Add(holePts);
                    Collect(hole, parts);
                }
                parts.Add(new(extPts, [.. holes]));
            }
        }
    }
}
