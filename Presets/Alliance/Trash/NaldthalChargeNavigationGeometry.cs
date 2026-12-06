using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

// Exactly one rectangle is safe. Retain overlapping/repeated target danger
// and finite zero-direction predicates without sampling away a narrow lane.
internal sealed class NaldthalChargeNavigationGeometry(NaldthalChargeNavigationTemplate template, Vector3 center) : GeometryShape(center)
{
    private const double SCALE = 1048576;
    private readonly RectangleGeometry exterior = new(center, 0, 200, 200);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
        => exterior.Contains(point, epsilon) && template.Distance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var cuts = new List<double> { 0, 1 };
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        Cut(start.X - (double)Position.X, dx, -100 - epsilon);
        Cut(start.X - (double)Position.X, dx, 100 + epsilon);
        Cut(start.Z - (double)Position.Z, dz, -100 - epsilon);
        Cut(start.Z - (double)Position.Z, dz, 100 + epsilon);
        foreach (var line in template.Lines)
        {
            var x = (double)start.X - line.Origin.X;
            var z = (double)start.Z - line.Origin.Z;
            var along = x * line.Direction.X + z * line.Direction.Z;
            var alongDelta = dx * line.Direction.X + dz * line.Direction.Z;
            var side = x * line.Direction.Z - z * line.Direction.X;
            var sideDelta = dx * line.Direction.Z - dz * line.Direction.X;
            foreach (var e in new[] { -(double)epsilon, 0d, epsilon })
            {
                Cut(along, alongDelta, e);
                Cut(along, alongDelta, line.Length + e);
                Cut(side, sideDelta, -line.HalfWidth + e);
                Cut(side, sideDelta, line.HalfWidth + e);
            }
        }
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5)) return true;
        return false;

        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
        void Cut(double origin, double delta, double value)
        {
            if (delta == 0) return;
            var t = (value - origin) / delta;
            if (t > 0 && t < 1) cuts.Add(t);
        }
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= BuildContours();

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours()
    {
        var outer = Path(exterior.GetContours()[0]);
        // A zero axis has signed-zero SDF at every finite point. No positive
        // safe interior exists, even if another ordinary line is present.
        if (template.Lines.Any(l => l.Direction.X == 0 && l.Direction.Z == 0))
            return exterior.GetContours();
        var rectangles = new Paths64(template.Lines.Select(l => Path(l.Contour(Position.Y))));
        var safe = new Paths64();
        for (var i = 0; i < rectangles.Count; ++i)
        {
            var unique = new Clipper64();
            unique.AddSubject([rectangles[i]]);
            unique.AddClip(new Paths64(rectangles.Where((_, j) => j != i)));
            var paths = new Paths64();
            if (!unique.Execute(ClipType.Difference, FillRule.NonZero, paths))
                throw new InvalidOperationException("Naldthal unique charge contour failed.");
            safe.AddRange(paths);
        }
        var complement = new Clipper64();
        complement.AddSubject([outer]);
        complement.AddClip(safe);
        var result = new Paths64();
        if (!complement.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Naldthal charge complement contour failed.");
        return result.Select(path => (IReadOnlyList<Vector3>)path.Select(p =>
            new Vector3(Position.X + (float)(p.X / SCALE), Position.Y, Position.Z + (float)(p.Y / SCALE))).ToArray()).ToArray();

        Path64 Path(IReadOnlyList<Vector3> points) => new(points.Select(p =>
            new Point64((p.X - Position.X) * SCALE, (p.Z - Position.Z) * SCALE)));
    }
}
