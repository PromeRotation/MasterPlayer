using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

// One source complement must remain one persistent solver area: splitting it
// would turn internal seams into exit-only boundaries.
internal sealed class EngelsTransitionGeometry(Vector3 center, float radius) : GeometryShape(center)
{
    private readonly RectangleGeometry exterior = new(center, 0, 2 * (radius + 1), 2 * (radius + 1));
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
        => exterior.Contains(point, epsilon) && EngelsTransitionTemplate.Distance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        // Clip to the finite exterior. Its safe hole is convex, so a clipped
        // segment touches the complement iff at least one endpoint does.
        double lo = 0, hi = 1;
        var extent = radius + 1 + epsilon;
        if (!Clip(start.X, (double)end.X - start.X, Position.X - extent, Position.X + extent)
            || !Clip(start.Z, (double)end.Z - start.Z, Position.Z - extent, Position.Z + extent)) return false;
        return At(lo) || At(hi);

        bool At(double t) => EngelsTransitionTemplate.Distance(
            (float)(start.X + ((double)end.X - start.X) * t),
            (float)(start.Z + ((double)end.Z - start.Z) * t)) <= epsilon;
        bool Clip(double origin, double delta, double min, double max)
        {
            if (delta == 0) return origin >= min && origin <= max;
            var a = (min - origin) / delta;
            var b = (max - origin) / delta;
            if (a > b) (a, b) = (b, a);
            lo = Math.Max(lo, a); hi = Math.Min(hi, b);
            return lo <= hi;
        }
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= BuildContours();

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours()
    {
        const double scale = 1048576;
        var clipper = new Clipper64();
        clipper.AddSubject([Path(exterior)]);
        clipper.AddClip([Path(new RectangleGeometry(EngelsCatalog.TransitionSpot, 0, 10, 10))]);
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Engels transition complement contours failed.");
        return result.Select(path => (IReadOnlyList<Vector3>)path.Select(p =>
            new Vector3(Position.X + (float)(p.X / scale), Position.Y, Position.Z + (float)(p.Y / scale))).ToArray()).ToArray();

        Path64 Path(RectangleGeometry rect) => new(rect.GetContours().Single().Select(p =>
            new Point64((p.X - Position.X) * scale, (p.Z - Position.Z) * scale)));
    }
}
