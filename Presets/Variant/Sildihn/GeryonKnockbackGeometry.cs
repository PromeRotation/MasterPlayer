using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Keep the source predicate even when almost the entire arena is forbidden.
// Display contours are sampled; point/segment queries retain analytic boundaries.
internal sealed class GeryonKnockbackGeometry(BozjaZone zone, Vector3 center, float radius) : GeometryShape(center)
{
    private readonly CircleGeometry exterior = new(center, MathF.Sqrt(2) * radius + 1);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => exterior.Contains(point, epsilon) && zone.Distance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 1e-5f)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var cuts = new List<double> { 0, 1 };
        Circle(Position, exterior.Radius + epsilon, 0);
        if (zone.Shape is MerchantSwordInvertedTemplate { Shape: CircleTemplate circle })
            Circle(zone.Origin, circle.Radius, 0);
        if (zone.Shape is GeryonKnockbackTemplate kb)
        {
            if (kb.Component == "Shockwave")
            {
                Linear(start.X - kb.Center.X, dx);
                foreach (var shift in new[] { -15f, 15f })
                {
                    foreach (var side in new[] { -19f, 19f })
                    {
                        Linear(start.X + shift - kb.Center.X - side, dx);
                        Linear(start.Z - kb.Center.Z - side, dz);
                    }
                    foreach (var p in kb.Targets) Circle(p, 10, shift);
                }
            }
            else if (kb.Component == "Intake")
            {
                foreach (var strip in kb.Strips)
                {
                    var (sin, cos) = Math.SinCos(strip.Rotation);
                    var sx = (float)sin;
                    var cz = (float)cos;
                    var x = (double)start.X - strip.Origin.X;
                    var z = (double)start.Z - strip.Origin.Z;
                    Linear(x * sx + z * cz, dx * sx + dz * cz);
                    Linear(x * sx + z * cz - 40, dx * sx + dz * cz);
                    Linear(x * cz - z * sx - 5, dx * cz - dz * sx);
                    Linear(x * cz - z * sx + 5, dx * cz - dz * sx);
                    foreach (var target in kb.Targets) ProjectedCircle(strip.Origin, target, -25, 6);
                }
            }
            else ProjectedCircle(kb.Origin, kb.Targets[0], 18, 7);
        }
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5)) return true;
        return false;

        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
        void Linear(double a, double b)
        {
            if (b == 0) return;
            var t = -a / b;
            if (t is > 0 and < 1) cuts.Add(t);
        }
        void Circle(Vector3 p, double r, double shift)
        {
            var x = (double)start.X + shift - p.X;
            var z = (double)start.Z - p.Z;
            cuts.AddRange(Roots([x * x + z * z - r * r, 2 * (x * dx + z * dz), dx * dx + dz * dz]));
        }
        void ProjectedCircle(Vector3 origin, Vector3 target, double distance, double r)
        {
            var ox = (double)start.X - origin.X;
            var oz = (double)start.Z - origin.Z;
            var qx = (double)start.X - target.X;
            var qz = (double)start.Z - target.Z;
            double[] radial = [ox * ox + oz * oz, 2 * (ox * dx + oz * dz), dx * dx + dz * dz];
            double[] q = [qx * qx + qz * qz + distance * distance - r * r, 2 * (qx * dx + qz * dz), radial[2]];
            double[] dot = [qx * ox + qz * oz, qx * dx + qz * dz + ox * dx + oz * dz, radial[2]];
            var equation = Multiply(Multiply(q, q), radial);
            var square = Multiply(dot, dot);
            for (var i = 0; i < square.Length; ++i) equation[i] -= 4 * distance * distance * square[i];
            cuts.AddRange(Roots(equation));
            cuts.AddRange(Roots(radial));
        }
    }

    private static double[] Multiply(double[] a, double[] b)
    {
        var result = new double[a.Length + b.Length - 1];
        for (var i = 0; i < a.Length; ++i)
            for (var j = 0; j < b.Length; ++j) result[i + j] += a[i] * b[j];
        return result;
    }

    private static IEnumerable<double> Roots(double[] coefficients)
    {
        var degree = coefficients.Length - 1;
        while (degree > 0 && coefficients[degree] == 0) --degree;
        if (degree == 0) yield break;
        var derivative = new double[degree];
        for (var i = 1; i <= degree; ++i) derivative[i - 1] = i * coefficients[i];
        var bounds = new List<double> { 0 };
        bounds.AddRange(Roots(derivative)); bounds.Add(1);
        for (var i = 1; i < bounds.Count; ++i)
        {
            var lo = bounds[i - 1]; var hi = bounds[i];
            var left = Value(lo); var right = Value(hi);
            if (left == 0 && lo > 0) yield return lo;
            if (right == 0 && hi < 1) yield return hi;
            if ((left < 0) == (right < 0)) continue;
            for (var j = 0; j < 64; ++j)
            {
                var mid = (lo + hi) * .5;
                if (mid == lo || mid == hi) break;
                if ((Value(mid) < 0) == (left < 0)) lo = mid; else hi = mid;
            }
            var root = (lo + hi) * .5;
            if (root is > 0 and < 1) yield return root;
        }
        double Value(double t)
        {
            var result = coefficients[degree];
            for (var i = degree - 1; i >= 0; --i) result = result * t + coefficients[i];
            return result;
        }
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => contours ??= BuildContours();

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours()
    {
        const float STEP = .25f;
        var half = (int)MathF.Ceiling(exterior.Radius / STEP);
        var width = 2 * half + 1;
        var safe = new bool[width * width];
        for (var z = 0; z < width; ++z)
            for (var x = 0; x < width; ++x)
                safe[z * width + x] = zone.Distance(Position.X + (x - half) * STEP, Position.Z + (z - half) * STEP) > 0;
        var holes = GeometryGridSampler.Trace(safe, width, int.MaxValue, 1,
            (x, z) => new(Position.X + (x - half - .5f) * STEP, Position.Y, Position.Z + (z - half - .5f) * STEP));
        const double SCALE = 1048576;
        Path64 Path(IEnumerable<Vector3> points) => new(points.Select(p => new Point64((p.X - Position.X) * SCALE, (p.Z - Position.Z) * SCALE)));
        var clipper = new Clipper64();
        clipper.AddSubject([Path(exterior.GetContours().Single())]);
        clipper.AddClip(new Paths64(holes.SelectMany(h => h.GetContours()).Select(Path)));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Geryon knockback complement contours failed.");
        return result.Select(p => (IReadOnlyList<Vector3>)p.Select(v =>
            new Vector3(Position.X + (float)(v.X / SCALE), Position.Y, Position.Z + (float)(v.Y / SCALE))).ToArray()).ToArray();
    }
}
