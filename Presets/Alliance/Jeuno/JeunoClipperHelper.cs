using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class JeunoClipperHelper
{
    private const float ScreenError = 0.05f;

    internal static Vector2[] SquareContour(Vector3 center, float halfWidth)
        => BlackCatNormalArena.RectangleContour(center, halfWidth, halfWidth);

    internal static Vector2[] RectContour(Vector3 center, float halfWidth, float halfHeight)
        => BlackCatNormalArena.RectangleContour(center, halfWidth, halfHeight);

    internal static Vector2[] RelRotatedRectContour(Vector3 center, Vector3 origin, float halfWidth, float halfHeight, float rotRad)
    {
        var (s, c) = rotRad != 0f ? ((float, float))Math.SinCos(rotRad) : (0f, 1f);
        var dxx = c * halfWidth;
        var dxz = -s * halfWidth;
        var dzx = s * halfHeight;
        var dzz = c * halfHeight;
        var ox = center.X - origin.X;
        var oz = center.Z - origin.Z;
        return
        [
            new(dxx - dzx + ox, dxz - dzz + oz),
            new(-dxx - dzx + ox, -dxz - dzz + oz),
            new(-dxx + dzx + ox, -dxz + dzz + oz),
            new(dxx + dzx + ox, dxz + dzz + oz),
        ];
    }

    internal static Vector2[] RelRotatedSquareContour(Vector3 center, Vector3 origin, float halfSize, float rotRad)
        => RelRotatedRectContour(center, origin, halfSize, halfSize, rotRad);

    internal static Vector2[] RelRectSEContour(Vector3 start, Vector3 end, Vector3 origin, float halfWidth)
    {
        var cx = (start.X + end.X) * 0.5f;
        var cz = (start.Z + end.Z) * 0.5f;
        var dx = end.X - start.X;
        var dz = end.Z - start.Z;
        var halfHeight = MathF.Sqrt(dx * dx + dz * dz) * 0.5f;
        var rotRad = MathF.Atan2(dx, dz);
        return RelRotatedRectContour(new(cx, 0f, cz), origin, halfWidth, halfHeight, rotRad);
    }

    internal static Vector2[] RelPolygonContour(Vector3 center, Vector3 origin, float radius, int edges, float rotRad = 0f)
    {
        var angleIncrement = MathF.Tau / edges;
        var ox = center.X - origin.X;
        var oz = center.Z - origin.Z;
        var pts = new Vector2[edges];
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = ((float, float))Math.SinCos(i * angleIncrement + rotRad);
            pts[i] = new(radius * sin + ox, radius * cos + oz);
        }
        return pts;
    }

    internal static Vector2[] RotatedRectContour(Vector3 center, float halfWidth, float halfHeight, float rotRad)
        => RelRotatedRectContour(center, Vector3.Zero, halfWidth, halfHeight, rotRad);

    internal static Vector2[] RotatedSquareContour(Vector3 center, float halfSize, float rotRad)
        => RotatedRectContour(center, halfSize, halfSize, rotRad);

    internal static Vector2[] RectSEContour(Vector3 start, Vector3 end, float halfWidth)
    {
        var cx = (start.X + end.X) * 0.5f;
        var cz = (start.Z + end.Z) * 0.5f;
        var dx = end.X - start.X;
        var dz = end.Z - start.Z;
        var halfHeight = MathF.Sqrt(dx * dx + dz * dz) * 0.5f;
        var rotRad = MathF.Atan2(dx, dz);
        return RotatedRectContour(new(cx, 0f, cz), halfWidth, halfHeight, rotRad);
    }

    internal static Vector2[] PolygonContour(Vector3 center, float radius, int edges, float rotRad = 0f)
    {
        var angleIncrement = 2.0 * Math.PI / edges;
        var initialRotation = (double)rotRad;
        var pts = new Vector2[edges];
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = ((float, float))Math.SinCos(i * angleIncrement + initialRotation);
            pts[i] = new(center.X + radius * sin, center.Z + radius * cos);
        }
        return pts;
    }

    internal static int CircleSegments(float radius, float angularLengthRad, float maxError = ScreenError)
    {
        var tessAngle = 2f * MathF.Acos(1f - MathF.Min(maxError / radius, 1f));
        var segs = (int)MathF.Ceiling(angularLengthRad / tessAngle);
        segs = (segs + 1) & ~1;
        return Math.Clamp(segs, 4, 512);
    }

    internal static Vector2[] CircleContour(Vector3 center, float radius, float maxError = ScreenError)
    {
        var n = CircleSegments(radius, MathF.Tau, maxError);
        var inc = MathF.Tau / n;
        var pts = new Vector2[n];
        for (var i = 0; i < n; ++i)
        {
            var (s, c) = ((float, float))Math.SinCos(i * inc);
            pts[i] = new(center.X + radius * s, center.Z + radius * c);
        }
        return pts;
    }

    internal static Vector2[] CircleSectorContour(Vector3 center, float radius, float startRad, float endRad, float maxError = ScreenError)
    {
        var len = endRad - startRad;
        var n = CircleSegments(radius, MathF.Abs(len), maxError);
        var inc = len / n;
        var pts = new Vector2[n + 2];
        pts[0] = new(center.X, center.Z);
        for (var i = 0; i <= n; ++i)
        {
            var (s, c) = ((float, float))Math.SinCos(startRad + i * inc);
            pts[i + 1] = new(center.X + radius * s, center.Z + radius * c);
        }
        return pts;
    }

    internal static Vector2[] ConeVContour(Vector3 center, float radius, float centerDirDeg, float halfAngleDeg, int edges)
    {
        var halfRad = halfAngleDeg * MathConstants.DegToRad;
        var start = centerDirDeg * MathConstants.DegToRad - halfRad;
        var inc = 2f * halfRad / edges;
        var pts = new Vector2[edges + 2];
        for (var i = 0; i <= edges; ++i)
        {
            var (s, c) = ((float, float))Math.SinCos(start + i * inc);
            pts[i] = new(center.X + radius * s, center.Z + radius * c);
        }
        pts[edges + 1] = new(center.X, center.Z);
        return pts;
    }

    internal static Vector2[] DonutSegmentVContour(Vector3 center, float innerRadius, float outerRadius, float centerDirDeg, float halfAngleDeg, int edges)
    {
        var halfRad = halfAngleDeg * MathConstants.DegToRad;
        var start = centerDirDeg * MathConstants.DegToRad - halfRad;
        var inc = 2f * halfRad / edges;
        var pts = new Vector2[2 * edges + 2];
        var innerIdx = 2 * edges + 1;
        for (var i = 0; i <= edges; ++i)
        {
            var (s, c) = ((float, float))Math.SinCos(start + i * inc);
            pts[i] = new(center.X + outerRadius * s, center.Z + outerRadius * c);
            pts[innerIdx - i] = new(center.X + innerRadius * s, center.Z + innerRadius * c);
        }
        return pts;
    }

    internal static ClipperPolygon BuildFromRelative(IEnumerable<IReadOnlyList<Vector2>> relUnions,
        IEnumerable<IReadOnlyList<Vector2>>? relDifferences = null)
    {
        static Path64 ToPath(IReadOnlyList<Vector2> pts)
        {
            var p = new Path64(pts.Count);
            for (var i = 0; i < pts.Count; ++i)
                p.Add(new Point64(pts[i].X * ClipperPolygon.Scale, pts[i].Y * ClipperPolygon.Scale));
            return p;
        }
        var clipper = new Clipper64 { PreserveCollinear = false };
        var unionPaths = new Paths64();
        foreach (var u in relUnions)
            unionPaths.Add(ToPath(u));
        clipper.AddSubject(unionPaths);
        if (relDifferences != null)
        {
            var diffPaths = new Paths64();
            foreach (var d in relDifferences)
                diffPaths.Add(ToPath(d));
            if (diffPaths.Count > 0)
                clipper.AddClip(diffPaths);
        }
        var tree = new PolyTree64();
        clipper.Execute(relDifferences != null ? ClipType.Difference : ClipType.Union, FillRule.NonZero, tree);
        return CollectTree(tree);
    }

    internal static ClipperPolygon BuildRelative(Vector3 origin, IEnumerable<IReadOnlyList<Vector2>> unions,
        IEnumerable<IReadOnlyList<Vector2>>? differences = null)
    {
        var shift = new Vector2(origin.X, origin.Z);
        var unionPaths = new Paths64();
        foreach (var u in unions)
            unionPaths.AddRange(ClipperPolygon.Simplify([u.Select(v => v - shift).ToArray()]));
        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject(unionPaths);
        if (differences != null)
        {
            var diffPaths = new Paths64();
            foreach (var d in differences)
                diffPaths.AddRange(ClipperPolygon.Simplify([d.Select(v => v - shift).ToArray()]));
            if (diffPaths.Count > 0)
                clipper.AddClip(diffPaths);
        }
        var tree = new PolyTree64();
        clipper.Execute(differences != null ? ClipType.Difference : ClipType.Union, FillRule.NonZero, tree);
        return CollectTree(tree);
    }

    private static ClipperPolygon CollectTree(PolyTree64 root)
    {
        var parts = new List<ClipperPolygon.Part>();
        Walk(root, parts);
        return new([.. parts]);

        static void Walk(PolyPath64 parent, List<ClipperPolygon.Part> parts)
        {
            for (var i = 0; i < parent.Count; ++i)
            {
                var exterior = parent[i];
                if (exterior.Polygon == null || exterior.Polygon.Count == 0) continue;
                var extPts = new Vector2[exterior.Polygon.Count];
                for (var j = 0; j < exterior.Polygon.Count; ++j)
                    extPts[j] = new(exterior.Polygon[j].X * ClipperPolygon.InvScale, exterior.Polygon[j].Y * ClipperPolygon.InvScale);
                var holes = new List<Vector2[]>();
                for (var j = 0; j < exterior.Count; ++j)
                {
                    var interior = exterior[j];
                    if (interior.Polygon == null || interior.Polygon.Count == 0) continue;
                    var holePts = new Vector2[interior.Polygon.Count];
                    for (var k = 0; k < interior.Polygon.Count; ++k)
                        holePts[k] = new(interior.Polygon[k].X * ClipperPolygon.InvScale, interior.Polygon[k].Y * ClipperPolygon.InvScale);
                    holes.Add(holePts);
                    Walk(interior, parts);
                }
                parts.Add(new(extPts, [.. holes]));
            }
        }
    }
}
