using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

// The safe quarter-disc is convex. Endpoints within it imply the entire
// segment is safe; use the raw cone predicate without rasterizing the hole.
internal sealed class NaldthalFluxShelterGeometry(NaldthalFluxShelterTemplate shelter, Vector3 center) : GeometryShape(center)
{
    private readonly RectangleGeometry exterior = new(center, 0, 200, 200);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
        => exterior.Contains(point, epsilon) && shelter.Distance(point.X, point.Z) <= epsilon;
    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        var enter = 0d;
        var exit = 1d;
        var extent = 100f + epsilon;
        if (extent < 0 || !Clip(start.X - (double)Position.X, (double)end.X - start.X)
            || !Clip(start.Z - (double)Position.Z, (double)end.Z - start.Z)) return false;
        return Dangerous(enter) || Dangerous(exit);

        bool Clip(double origin, double delta)
        {
            if (delta == 0) return Math.Abs(origin) <= extent;
            var a = (-extent - origin) / delta;
            var b = (extent - origin) / delta;
            enter = Math.Max(enter, Math.Min(a, b));
            exit = Math.Min(exit, Math.Max(a, b));
            return enter <= exit;
        }
        bool Dangerous(double t) => shelter.Distance(
            (float)(start.X + ((double)end.X - start.X) * t),
            (float)(start.Z + ((double)end.Z - start.Z) * t)) <= epsilon;
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => [exterior.GetContours()[0], .. shelter.Safe(Position.Y).GetContours(segments)];
}
