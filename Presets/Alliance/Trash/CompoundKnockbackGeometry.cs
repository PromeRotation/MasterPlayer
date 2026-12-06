using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

// The source constraint is boolean (0/1), not a signed landing distance.
// Raster contours bound the publication; point/segment classification uses
// the original projection, including the square's curved preimage sides.
internal sealed class CompoundKnockbackGeometry(CompoundKnockbackTemplate template, float y)
    : GeometryShape(template.Center with { Y = y })
{
    private readonly RectangleGeometry exterior = new(template.Center with { Y = y }, 0, 64, 64);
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
        var cuts = new List<double> { 0, 1 };
        AddLinear(start.X - Position.X, dx, 32 + epsilon);
        AddLinear(start.Z - Position.Z, dz, 32 + epsilon);
        if (template.Displacement is { } displacement)
        {
            var x = (double)start.X + displacement.X - template.CircleOrigin.X;
            var z = (double)start.Z + displacement.Z - template.CircleOrigin.Z;
            cuts.AddRange(Roots([x * x + z * z - 36, 2 * (x * dx + z * dz), dx * dx + dz * dz]));
        }
        else
        {
            var ox = (double)start.X - template.Origin.X;
            var oz = (double)start.Z - template.Origin.Z;
            var r0 = ox * ox + oz * oz;
            var r1 = 2 * (ox * dx + oz * dz);
            var r2 = dx * dx + dz * dz;
            AddProjection(start.X, dx, template.Center.X - template.HalfWidth, ox, dx);
            AddProjection(start.X, dx, template.Center.X + template.HalfWidth, ox, dx);
            AddProjection(start.Z, dz, template.Center.Z - template.HalfWidth, oz, dz);
            AddProjection(start.Z, dz, template.Center.Z + template.HalfWidth, oz, dz);
            if (template.AllowedRectangleOrigin is { } rect)
            {
                var d = template.AllowedRectangleDirection;
                var along = start.X * (double)d.X + start.Z * (double)d.Z;
                var velocity = dx * d.X + dz * d.Z;
                var rectAlong = rect.X * (double)d.X + rect.Z * (double)d.Z;
                var radialAlong = ox * d.X + oz * d.Z;
                AddProjection(along, velocity, rectAlong, radialAlong, velocity);
                AddProjection(along, velocity, rectAlong + template.AllowedRectangleLength, radialAlong, velocity);
                var across = start.X * (double)d.Z - start.Z * (double)d.X;
                var crossVelocity = dx * d.Z - dz * d.X;
                var rectAcross = rect.X * (double)d.Z - rect.Z * (double)d.X;
                var radialAcross = ox * d.Z - oz * d.X;
                AddProjection(across, crossVelocity, rectAcross - template.AllowedRectangleHalfWidth, radialAcross, crossVelocity);
                AddProjection(across, crossVelocity, rectAcross + template.AllowedRectangleHalfWidth, radialAcross, crossVelocity);
            }
            cuts.AddRange(Roots([r0, r1, r2]));

            void AddProjection(double a, double v, double wall, double q, double qv)
            {
                var u = a - wall;
                var d2 = (double)template.Distance * template.Distance;
                cuts.AddRange(Roots([
                    u * u * r0 - d2 * q * q,
                    2 * u * v * r0 + u * u * r1 - 2 * d2 * q * qv,
                    v * v * r0 + 2 * u * v * r1 + u * u * r2 - d2 * qv * qv,
                    v * v * r1 + 2 * u * v * r2,
                    v * v * r2,
                ]));
            }
        }
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5)) return true;
        return false;

        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
        void AddLinear(double a, double v, double extent)
        {
            if (v == 0) return;
            foreach (var t in new[] { (-extent - a) / v, (extent - a) / v })
                if (t > 0 && t < 1) cuts.Add(t);
        }
    }

    // Derivative roots partition a degree<=4 polynomial into monotone pieces.
    // No fixed-step scan can miss a narrow curved-side intersection.
    internal static IEnumerable<double> Roots(double[] coefficients)
    {
        var degree = coefficients.Length - 1;
        while (degree > 0 && coefficients[degree] == 0) --degree;
        if (degree == 0) yield break;
        var derivative = new double[degree];
        for (var i = 1; i <= degree; ++i) derivative[i - 1] = i * coefficients[i];
        var boundaries = new List<double> { 0 };
        boundaries.AddRange(Roots(derivative));
        boundaries.Add(1);
        for (var i = 1; i < boundaries.Count; ++i)
        {
            var lo = boundaries[i - 1]; var hi = boundaries[i];
            var left = Value(lo); var right = Value(hi);
            if (left == 0 && lo > 0) yield return lo;
            if (right == 0 && hi < 1) yield return hi;
            if ((left < 0) == (right < 0)) continue;
            for (var iteration = 0; iteration < 64; ++iteration)
            {
                var middle = (lo + hi) * .5;
                if (middle == lo || middle == hi) break;
                if ((Value(middle) < 0) == (left < 0)) lo = middle;
                else hi = middle;
            }
            var root = (lo + hi) * .5;
            if (root > 0 && root < 1) yield return root;
        }
        double Value(double x)
        {
            var value = coefficients[degree];
            for (var i = degree - 1; i >= 0; --i) value = value * x + coefficients[i];
            return value;
        }
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= BuildContours();

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours()
    {
        const int WIDTH = 129;
        const float STEP = .5f;
        var safe = new bool[WIDTH * WIDTH];
        for (var z = 0; z < WIDTH; ++z)
            for (var x = 0; x < WIDTH; ++x)
                safe[z * WIDTH + x] = template.SourceDistance(Position.X + (x - 64) * STEP, Position.Z + (z - 64) * STEP) > 0;
        var holes = GeometryGridSampler.Trace(safe, WIDTH, int.MaxValue, 1,
            (x, z) => new(Position.X + (x - 64 - .5f) * STEP, Position.Y, Position.Z + (z - 64 - .5f) * STEP));
        const double scale = 1048576;
        Path64 Path(IEnumerable<Vector3> points) => new(points.Select(p => new Point64((p.X - Position.X) * scale, (p.Z - Position.Z) * scale)));
        var clipper = new Clipper64();
        clipper.AddSubject([Path(exterior.GetContours().Single())]);
        clipper.AddClip(new Paths64(holes.SelectMany(h => h.GetContours()).Select(Path)));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Compound knockback complement contour failed");
        return result.Select(path => (IReadOnlyList<Vector3>)path.Select(p =>
            new Vector3(Position.X + (float)(p.X / scale), Position.Y, Position.Z + (float)(p.Y / scale))).ToArray()).ToArray();
    }
}
