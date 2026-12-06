using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal static class LindwurmNormalArena
{
    internal static readonly Vector3 DefaultCenter = new(100, 0, 100);
    internal static readonly IGeometryShape DefaultShape = new RectangleGeometry(DefaultCenter, 0, 40, 30);

    internal static ClipperPolygon DefaultPolygon()
    {
        var poly = ClipperPolygon.Difference([BlackCatNormalArena.RectangleContour(DefaultCenter, 20f, 15f)], [],
            out _, out _, out _, out _);
        return poly;
    }

    internal static (IGeometryShape Shape, Vector3 Center, float Radius, ClipperPolygon Polygon) BuildRects(
        IReadOnlyList<(Vector3 Center, float HalfWidth, float HalfHeight)> rects)
    {
        var unions = new Vector2[rects.Count][];
        for (var i = 0; i < rects.Count; ++i)
            unions[i] = BlackCatNormalArena.RectangleContour(rects[i].Center, rects[i].HalfWidth, rects[i].HalfHeight);
        var poly = ClipperPolygon.Difference(unions, [], out var center, out _, out _, out var radius);
        return (poly.ToArenaGeometry(center), center, radius, poly);
    }

    internal static (IGeometryShape Shape, Vector3 Center, float Radius, ClipperPolygon Polygon) BuildPolygons(
        IEnumerable<Vector3> centers, float polyRadius, int edges)
    {
        var clips = centers.Select(c => PolygonContour(c, polyRadius, edges)).ToArray();
        var poly = ClipperPolygon.Difference([BlackCatNormalArena.RectangleContour(DefaultCenter, 20f, 15f)], clips,
            out var center, out _, out _, out var radius);
        return (poly.ToArenaGeometry(center), center, radius, poly);
    }

    internal static (IGeometryShape Shape, Vector3 Center, float Radius, ClipperPolygon Polygon) BuildCruelCoil(
        Vector3 center, int state)
    {
        var centerDir = (state == 0 ? 0f : (state - 0x02) * -45f) * (MathF.PI / 180f);
        var halfAngle = (state == 0 ? 180f : 160f) * (MathF.PI / 180f);
        var hole = DonutSegmentContour(center, 9.5f, 13.5f, centerDir, halfAngle, 128);
        var poly = ClipperPolygon.Difference([BlackCatNormalArena.RectangleContour(center, 20f, 15f)], [hole],
            out var outCenter, out _, out _, out var radius);
        return (poly.ToArenaGeometry(outCenter), outCenter, radius, poly);
    }

    internal static Vector2[] PolygonContour(Vector3 center, float radius, int edges)
    {
        var angleIncrement = (MathF.PI * 2f) / edges;
        var vertices = new Vector2[edges];
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = Math.SinCos(i * angleIncrement);
            vertices[i] = new(radius * (float)sin + center.X, radius * (float)cos + center.Z);
        }
        return vertices;
    }

    internal static Vector2[] DonutSegmentContour(Vector3 center, float innerRadius, float outerRadius,
        float centerDir, float halfAngle, int edges)
    {
        var angleIncrement = 2f * halfAngle / edges;
        var startAngle = centerDir - halfAngle;
        var n = edges + 1;
        var vertices = new Vector2[2 * edges + 2];
        var indexInner = 2 * edges + 1;
        for (var i = 0; i < n; ++i)
        {
            var (sin, cos) = Math.SinCos(startAngle + i * angleIncrement);
            var fSin = (float)sin;
            var fCos = (float)cos;
            vertices[i] = new(outerRadius * fSin + center.X, outerRadius * fCos + center.Z);
            vertices[indexInner - i] = new(innerRadius * fSin + center.X, innerRadius * fCos + center.Z);
        }
        return vertices;
    }

    internal static IEnumerable<(float Center, float HalfWidth, DateTime Activation)> ForbiddenDirections(
        ClipperPolygon polygon, Vector2 centerOffset, float angleOffset, DateTime activation,
        float forbiddenDist, float safetyMargin = 1f)
    {
        const double eps = 1e-7f;
        const double originTolerance = 1e-5d;
        const double angularTolerance = 1e-12d;
        const double mergeTolerance = 1e-7d;
        var radius = (double)forbiddenDist + safetyMargin + eps;
        var blocked = new List<(double Start, double End)>(Math.Max(8, polygon.Parts.Length * 4));
        var fullCircle = false;

        for (var i = 0; !fullCircle && i < polygon.Parts.Length; ++i)
        {
            var part = polygon.Parts[i];
            Collect(part.Exterior);
            for (var h = 0; !fullCircle && h < part.Holes.Length; ++h)
                Collect(part.Holes[h]);
        }

        if (fullCircle || blocked.Count == 0)
            yield break;

        MergeAngleIntervals(blocked, mergeTolerance);
        if (blocked.Count >= 2)
        {
            var first = blocked[0];
            var last = blocked[^1];
            if (first.Start <= mergeTolerance && last.End >= Math.Tau - mergeTolerance)
            {
                blocked[0] = (last.Start, first.End + Math.Tau);
                blocked.RemoveAt(blocked.Count - 1);
            }
        }

        for (var i = 0; i < blocked.Count; ++i)
        {
            var interval = blocked[i];
            var width = interval.End - interval.Start;
            if (width <= 1e-9d) continue;
            var centerMath = interval.Start + 0.5d * width;
            var (sin, cos) = Math.SinCos(centerMath);
            var centerDirAngle = MathF.Atan2((float)cos, (float)sin) + angleOffset;
            var halfWidth = 0.5f * (float)Math.Min(width, Math.Tau);
            yield return (centerDirAngle, halfWidth, activation);
        }

        void Collect(Vector2[] contour)
        {
            if (contour.Length < 2) return;
            var prev = contour[^1] - centerOffset;
            for (var i = 0; i < contour.Length; ++i)
            {
                var cur = contour[i] - centerOffset;
                if (CollectSegment(prev.X, prev.Y, cur.X, cur.Y))
                {
                    fullCircle = true;
                    return;
                }
                prev = cur;
            }
        }

        bool CollectSegment(double ax, double ay, double bx, double by)
        {
            var sdx = bx - ax;
            var sdy = by - ay;
            var segmentLenSq = sdx * sdx + sdy * sdy;
            double distSq;
            if (segmentLenSq <= 1e-24d)
                distSq = ax * ax + ay * ay;
            else
            {
                var t = Math.Clamp(-(ax * sdx + ay * sdy) / segmentLenSq, 0d, 1d);
                var cx = ax + t * sdx;
                var cy = ay + t * sdy;
                distSq = cx * cx + cy * cy;
            }
            if (distSq <= originTolerance * originTolerance)
                return true;

            if (!ClipSegment(ax, ay, bx, by, radius, out var x0, out var y0, out var x1, out var y1))
                return false;

            var a0 = NormalizeAngle(Math.Atan2(y0, x0));
            var a1 = NormalizeAngle(Math.Atan2(y1, x1));
            var ccw = a1 - a0;
            if (ccw < 0d) ccw += Math.Tau;
            if (ccw <= angularTolerance || Math.Tau - ccw <= angularTolerance)
                return false;

            var q0x = 0.75d * x0 + 0.25d * x1;
            var q0y = 0.75d * y0 + 0.25d * y1;
            var q1x = 0.25d * x0 + 0.75d * x1;
            var q1y = 0.25d * y0 + 0.75d * y1;
            var sampleAngle = NormalizeAngle(q0x * q0x + q0y * q0y >= q1x * q1x + q1y * q1y
                ? Math.Atan2(q0y, q0x) : Math.Atan2(q1y, q1x));
            var sampleFromA0 = sampleAngle - a0;
            if (sampleFromA0 < 0d) sampleFromA0 += Math.Tau;
            if (sampleFromA0 <= ccw + angularTolerance)
                AddInterval(blocked, a0, ccw);
            else
                AddInterval(blocked, a1, Math.Tau - ccw);
            return false;
        }

        static bool ClipSegment(double ax, double ay, double bx, double by, double r,
            out double x0, out double y0, out double x1, out double y1)
        {
            var dx = bx - ax;
            var dy = by - ay;
            var qa = dx * dx + dy * dy;
            var rSq = r * r;
            if (qa <= 1e-24d)
            {
                if (ax * ax + ay * ay > rSq) { x0 = y0 = x1 = y1 = 0d; return false; }
                x0 = x1 = ax; y0 = y1 = ay; return true;
            }
            var qb = 2d * (ax * dx + ay * dy);
            var qc = ax * ax + ay * ay - rSq;
            var disc = qb * qb - 4d * qa * qc;
            if (disc < 0d) { x0 = y0 = x1 = y1 = 0d; return false; }
            var sqrtD = Math.Sqrt(Math.Max(0d, disc));
            var inv2A = 0.5d / qa;
            var r0 = (-qb - sqrtD) * inv2A;
            var r1 = (-qb + sqrtD) * inv2A;
            var t0 = Math.Max(0d, Math.Min(r0, r1));
            var t1 = Math.Min(1d, Math.Max(r0, r1));
            if (t1 < t0) { x0 = y0 = x1 = y1 = 0d; return false; }
            x0 = ax + t0 * dx; y0 = ay + t0 * dy;
            x1 = ax + t1 * dx; y1 = ay + t1 * dy;
            return true;
        }

        static void AddInterval(List<(double Start, double End)> intervals, double start, double width)
        {
            if (width <= 1e-12d) return;
            if (width >= Math.Tau - 1e-12d)
            {
                intervals.Clear();
                intervals.Add((0d, Math.Tau));
                return;
            }
            start = NormalizeAngle(start);
            var end = start + width;
            if (end <= Math.Tau) intervals.Add((start, end));
            else { intervals.Add((start, Math.Tau)); intervals.Add((0d, end - Math.Tau)); }
        }

        static void MergeAngleIntervals(List<(double Start, double End)> intervals, double tol)
        {
            if (intervals.Count <= 1) return;
            intervals.Sort(static (x, y) => x.Start.CompareTo(y.Start));
            var write = 0;
            var cur = intervals[0];
            for (var i = 1; i < intervals.Count; ++i)
            {
                var next = intervals[i];
                if (next.Start <= cur.End + tol)
                {
                    if (next.End > cur.End) cur.End = next.End;
                }
                else { intervals[write++] = cur; cur = next; }
            }
            intervals[write++] = cur;
            if (write < intervals.Count) intervals.RemoveRange(write, intervals.Count - write);
        }

        static double NormalizeAngle(double a)
        {
            if (a is >= Math.Tau or < 0d)
            {
                a %= Math.Tau;
                if (a < 0d) a += Math.Tau;
            }
            return a;
        }
    }
}
