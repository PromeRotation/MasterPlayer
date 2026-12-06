using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentKnockbackGeometry(CrescentKnockbackTemplate template, float y)
    : GeometryShape(template.Center with { Y = y })
{
    private readonly CircleGeometry exterior = new(template.Center with { Y = y }, 32);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
        => exterior.Contains(point, epsilon) && template.SourceDistance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var ox = (double)start.X - template.Origin.X;
        var oz = (double)start.Z - template.Origin.Z;
        var qx = (double)start.X - template.Center.X;
        var qz = (double)start.Z - template.Center.Z;
        double[] radial = [ox * ox + oz * oz, 2 * (ox * dx + oz * dz), dx * dx + dz * dz];
        double[] q = [qx * qx + qz * qz + (double)template.Distance * template.Distance - (double)template.Radius * template.Radius,
            2 * (qx * dx + qz * dz), radial[2]];
        double[] dot = [qx * ox + qz * oz, qx * dx + qz * dz + ox * dx + oz * dz, radial[2]];
        var equation = Multiply(Multiply(q, q), radial);
        var sub = Multiply(dot, dot);
        for (var i = 0; i < sub.Length; ++i) equation[i] -= 4d * template.Distance * template.Distance * sub[i];
        var cuts = new List<double> { 0, 1 };
        cuts.AddRange(Roots(equation));
        cuts.AddRange(Roots(radial));
        foreach (var center in template.Circles ?? [])
        {
            var cx = (double)start.X - center.X;
            var cz = (double)start.Z - center.Z;
            double[] circle = [cx * cx + cz * cz + (double)template.Distance * template.Distance
                - (double)template.CircleRadius * template.CircleRadius, 2 * (cx * dx + cz * dz), radial[2]];
            double[] projection = [cx * ox + cz * oz, cx * dx + cz * dz + ox * dx + oz * dz, radial[2]];
            var boundary = Multiply(Multiply(circle, circle), radial);
            var projectionSquared = Multiply(projection, projection);
            for (var i = 0; i < projectionSquared.Length; ++i)
                boundary[i] -= 4d * template.Distance * template.Distance * projectionSquared[i];
            cuts.AddRange(Roots(boundary));
        }
        foreach (var rect in template.Rects)
        {
            var (sin, cos) = Math.SinCos(rect.Rotation);
            var rx = (double)start.X - rect.Origin.X;
            var rz = (double)start.Z - rect.Origin.Z;
            AddProjection(rx * (float)sin + rz * (float)cos, dx * (float)sin + dz * (float)cos,
                ox * (float)sin + oz * (float)cos, 0);
            AddProjection(rx * (float)sin + rz * (float)cos, dx * (float)sin + dz * (float)cos,
                ox * (float)sin + oz * (float)cos, 60);
            AddProjection(rx * (float)cos + rz * -(float)sin, dx * (float)cos + dz * -(float)sin,
                ox * (float)cos + oz * -(float)sin, -4);
            AddProjection(rx * (float)cos + rz * -(float)sin, dx * (float)cos + dz * -(float)sin,
                ox * (float)cos + oz * -(float)sin, 4);
        }
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5)) return true;
        return false;

        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
        void AddProjection(double a, double v, double r, double wall)
        {
            double[] line = [a - wall, v];
            var coefficients = Multiply(Multiply(line, line), radial);
            var square = Multiply([r, v], [r, v]);
            for (var i = 0; i < square.Length; ++i) coefficients[i] -= (double)template.Distance * template.Distance * square[i];
            cuts.AddRange(Roots(coefficients));
        }
    }

    private static double[] Multiply(double[] a, double[] b)
    {
        var values = new double[a.Length + b.Length - 1];
        for (var i = 0; i < a.Length; ++i)
            for (var j = 0; j < b.Length; ++j) values[i + j] += a[i] * b[j];
        return values;
    }

    private static IEnumerable<double> Roots(double[] coefficients)
    {
        var degree = coefficients.Length - 1;
        while (degree > 0 && coefficients[degree] == 0) --degree;
        if (degree == 0) yield break;
        var derivative = new double[degree];
        for (var i = 1; i <= degree; ++i) derivative[i - 1] = i * coefficients[i];
        var bounds = new List<double> { 0 };
        bounds.AddRange(Roots(derivative));
        bounds.Add(1);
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
            if (root > 0 && root < 1) yield return root;
        }
        double Value(double t)
        {
            var result = coefficients[degree];
            for (var i = degree - 1; i >= 0; --i) result = result * t + coefficients[i];
            return result;
        }
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= BuildContours();

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours()
    {
        const int WIDTH = 257;
        const float STEP = .25f;
        var safe = new bool[WIDTH * WIDTH];
        for (var z = 0; z < WIDTH; ++z)
            for (var x = 0; x < WIDTH; ++x)
                safe[z * WIDTH + x] = template.SourceDistance(Position.X + (x - 128) * STEP, Position.Z + (z - 128) * STEP) > 0;
        var holes = GeometryGridSampler.Trace(safe, WIDTH, int.MaxValue, 1,
            (x, z) => new(Position.X + (x - 128 - .5f) * STEP, Position.Y, Position.Z + (z - 128 - .5f) * STEP));
        const double scale = 1048576;
        Path64 Path(IEnumerable<Vector3> points) => new(points.Select(p => new Point64((p.X - Position.X) * scale, (p.Z - Position.Z) * scale)));
        var clipper = new Clipper64();
        clipper.AddSubject([Path(exterior.GetContours().Single())]);
        clipper.AddClip(new Paths64(holes.SelectMany(h => h.GetContours()).Select(Path)));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Crescent knockback contours failed");
        return result.Select(path => (IReadOnlyList<Vector3>)path.Select(p =>
            new Vector3(Position.X + (float)(p.X / scale), Position.Y, Position.Z + (float)(p.Y / scale))).ToArray()).ToArray();
    }
}
