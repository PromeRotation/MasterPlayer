using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

// The only safe set is a convex 2x3 rectangle. Keep the raw half-plane
// predicate; a near-complete forbidden region must not pass through the sampler.
internal sealed class AzeymaWardGeometry(AzeymaWardTemplate ward, Vector3 center) : GeometryShape(center)
{
    private readonly RectangleGeometry exterior = new(center, 0, 100, 100);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
        => exterior.Contains(point, epsilon) && ward.Distance(point.X, point.Z) <= epsilon;
    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        if (!exterior.Contains(start, 0) || !exterior.Contains(end, 0))
            return base.IntersectsSegment(start, end, epsilon);
        return Contains(start, epsilon) || Contains(end, epsilon);
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
    {
        var (sin, cos) = Math.SinCos(ward.Direction);
        var direction = new Vector3((float)sin, 0, (float)cos);
        var normal = new Vector3((float)cos, 0, -(float)sin);
        var origin = ward.Origin with { Y = Position.Y };
        return [exterior.GetContours()[0],
            new[] { origin - direction - normal, origin + 2 * direction - normal,
                origin + 2 * direction + normal, origin - direction + normal }];
    }
}
