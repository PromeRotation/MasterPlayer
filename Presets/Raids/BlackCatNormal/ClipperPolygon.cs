using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ClipperPolygon
{
    internal const float Scale = 1048576f;
    internal const float InvScale = 1f / Scale;

    internal sealed record Part(Vector2[] Exterior, Vector2[][] Holes);

    internal readonly Part[] Parts;
    internal readonly Vector2 Min;
    internal readonly Vector2 Max;

    internal bool IsEmpty => Parts.Length == 0;

    internal ClipperPolygon(Part[] parts)
    {
        Parts = parts;
        var minX = float.MaxValue;
        var maxX = float.MinValue;
        var minZ = float.MaxValue;
        var maxZ = float.MinValue;
        for (var i = 0; i < parts.Length; ++i)
        {
            var ext = parts[i].Exterior;
            for (var j = 0; j < ext.Length; ++j)
            {
                var p = ext[j];
                if (p.X < minX) minX = p.X;
                if (p.X > maxX) maxX = p.X;
                if (p.Y < minZ) minZ = p.Y;
                if (p.Y > maxZ) maxZ = p.Y;
            }
        }
        Min = new(minX, minZ);
        Max = new(maxX, maxZ);
    }

    internal static ClipperPolygon Empty { get; } = new([]);

    internal static Path64 ToPath64(IReadOnlyList<Vector2> contour)
    {
        var path = new Path64(contour.Count);
        for (var i = 0; i < contour.Count; ++i)
            path.Add(new Point64((double)contour[i].X * Scale, (double)contour[i].Y * Scale));
        return path;
    }

    internal static Paths64 Simplify(IEnumerable<IReadOnlyList<Vector2>> contours)
    {
        var clipper = new Clipper64 { PreserveCollinear = false };
        foreach (var contour in contours)
            clipper.AddSubject([ToPath64(contour)]);
        var solution = new Paths64();
        clipper.Execute(ClipType.Union, FillRule.NonZero, solution);
        return solution;
    }

    internal static ClipperPolygon Difference(IEnumerable<IReadOnlyList<Vector2>> unions,
        IEnumerable<IReadOnlyList<Vector2>> differences, out Vector3 center, out float halfWidth, out float halfHeight, out float radius)
    {
        var unionPaths = new Paths64();
        foreach (var u in unions)
        {
            var s = Simplify([u]);
            unionPaths.AddRange(s);
        }
        var diffPaths = new Paths64();
        foreach (var d in differences)
        {
            var s = Simplify([d]);
            diffPaths.AddRange(s);
        }
        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject(unionPaths);
        clipper.AddClip(diffPaths);
        var tree = new PolyTree64();
        clipper.Execute(ClipType.Difference, FillRule.NonZero, tree);
        var raw = FromPolyTree(tree);
        if (raw.Parts.Length == 0)
        {
            center = new(100, 0, 100);
            halfWidth = halfHeight = radius = 0;
            return raw;
        }
        var cx = (raw.Min.X + raw.Max.X) * .5f;
        var cz = (raw.Min.Y + raw.Max.Y) * .5f;
        center = new(cx, 0, cz);
        halfWidth = (raw.Max.X - raw.Min.X) * .5f;
        halfHeight = (raw.Max.Y - raw.Min.Y) * .5f;
        var maxDistX = MathF.Max(MathF.Abs(raw.Max.X - cx), MathF.Abs(raw.Min.X - cx));
        var maxDistZ = MathF.Max(MathF.Abs(raw.Max.Y - cz), MathF.Abs(raw.Min.Y - cz));
        radius = MathF.Max(maxDistX, maxDistZ);
        var shift = new Vector2(cx, cz);
        var shifted = new Part[raw.Parts.Length];
        for (var i = 0; i < raw.Parts.Length; ++i)
        {
            var part = raw.Parts[i];
            shifted[i] = new(
                part.Exterior.Select(v => v - shift).ToArray(),
                part.Holes.Select(h => h.Select(v => v - shift).ToArray()).ToArray());
        }
        return new(shifted);
    }

    internal ClipperPolygon Offset(float offset, JoinType joinType = JoinType.Miter)
    {
        var clipperOffset = new ClipperOffset { ArcTolerance = 10000d };
        var allPaths = new Paths64();
        for (var i = 0; i < Parts.Length; ++i)
        {
            allPaths.Add(ToPath64(Parts[i].Exterior));
            for (var j = 0; j < Parts[i].Holes.Length; ++j)
                allPaths.Add(ToPath64(Parts[i].Holes[j]));
        }
        var solution = new Paths64();
        clipperOffset.AddPaths(allPaths, joinType, EndType.Polygon);
        clipperOffset.Execute(offset * Scale, solution);

        var c = new Clipper64();
        c.AddSubject(solution);
        var tree = new PolyTree64();
        c.Execute(ClipType.Union, FillRule.NonZero, tree);
        return FromPolyTree(tree);
    }

    private static ClipperPolygon FromPolyTree(PolyTree64 root)
    {
        var parts = new List<Part>();
        Collect(root, parts);
        return new([.. parts]);

        static void Collect(PolyPath64 parent, List<Part> parts)
        {
            for (var i = 0; i < parent.Count; ++i)
            {
                var exterior = parent[i];
                if (exterior.Polygon == null || exterior.Polygon.Count == 0) continue;
                var extPts = new Vector2[exterior.Polygon.Count];
                for (var j = 0; j < exterior.Polygon.Count; ++j)
                    extPts[j] = new(exterior.Polygon[j].X * InvScale, exterior.Polygon[j].Y * InvScale);
                var holes = new List<Vector2[]>();
                for (var j = 0; j < exterior.Count; ++j)
                {
                    var interior = exterior[j];
                    if (interior.Polygon == null || interior.Polygon.Count == 0) continue;
                    var holePts = new Vector2[interior.Polygon.Count];
                    for (var k = 0; k < interior.Polygon.Count; ++k)
                        holePts[k] = new(interior.Polygon[k].X * InvScale, interior.Polygon[k].Y * InvScale);
                    holes.Add(holePts);
                    Collect(interior, parts);
                }
                parts.Add(new(extPts, [.. holes]));
            }
        }
    }

    internal bool Contains(float ox, float oz)
    {
        const float eps = 1e-5f;
        for (var i = 0; i < Parts.Length; ++i)
        {
            var part = Parts[i];
            if (OnEdge(part.Exterior, ox, oz, eps)) return true;
            for (var j = 0; j < part.Holes.Length; ++j)
                if (OnEdge(part.Holes[j], ox, oz, eps)) return true;
        }
        for (var i = 0; i < Parts.Length; ++i)
        {
            var part = Parts[i];
            if (!InRing(part.Exterior, ox, oz)) continue;
            var inHole = false;
            for (var j = 0; j < part.Holes.Length; ++j)
                if (InRing(part.Holes[j], ox, oz))
                {
                    inHole = true;
                    break;
                }
            if (!inHole) return true;
        }
        return false;

        static bool OnEdge(Vector2[] ring, float x, float z, float eps)
        {
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
            {
                var a = ring[j];
                var b = ring[i];
                var abx = b.X - a.X;
                var abz = b.Y - a.Y;
                if (MathF.Abs(abz) <= eps)
                {
                    if (MathF.Abs(z - a.Y) <= eps && x >= MathF.Min(a.X, b.X) - eps && x <= MathF.Max(a.X, b.X) + eps)
                        return true;
                    continue;
                }
                if (z >= MathF.Min(a.Y, b.Y) - eps && z <= MathF.Max(a.Y, b.Y) + eps)
                {
                    var ex = a.X + abx * ((z - a.Y) / abz);
                    if (MathF.Abs(x - ex) <= eps && x >= MathF.Min(a.X, b.X) - eps && x <= MathF.Max(a.X, b.X) + eps)
                        return true;
                }
            }
            return false;
        }

        static bool InRing(Vector2[] ring, float x, float z)
        {
            var inside = false;
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
            {
                var a = ring[j];
                var b = ring[i];
                if ((a.Y > z) != (b.Y > z) && x < (b.X - a.X) * (z - a.Y) / (b.Y - a.Y) + a.X)
                    inside = !inside;
            }
            return inside;
        }
    }

    internal float Raycast(float ox, float oz, float dx, float dz)
    {
        var best = float.MaxValue;
        for (var i = 0; i < Parts.Length; ++i)
        {
            TestRing(Parts[i].Exterior, ox, oz, dx, dz, ref best);
            for (var j = 0; j < Parts[i].Holes.Length; ++j)
                TestRing(Parts[i].Holes[j], ox, oz, dx, dz, ref best);
        }
        return best;

        static void TestRing(Vector2[] ring, float ox, float oz, float dx, float dz, ref float best)
        {
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
            {
                var a = ring[j];
                var b = ring[i];
                var sx = b.X - a.X;
                var sz = b.Y - a.Y;
                var denom = dx * sz - dz * sx;
                if (MathF.Abs(denom) <= 1e-12f) continue;
                var qx = a.X - ox;
                var qz = a.Y - oz;
                var t = (qx * sz - qz * sx) / denom;
                var u = (qx * dz - qz * dx) / denom;
                if (t >= 0f && u is >= 0f and <= 1f && t < best)
                    best = t;
            }
        }
    }

    internal AllianceArenaGeometry ToArenaGeometry(Vector3 center)
    {
        var allContours = new List<Vector2[]>();
        foreach (var part in Parts)
        {
            allContours.Add(part.Exterior);
            foreach (var hole in part.Holes)
                allContours.Add(hole);
        }
        var contours = allContours.ToArray();
        return new(center, contours, DungeonPolygonFill.Create(contours));
    }
}
