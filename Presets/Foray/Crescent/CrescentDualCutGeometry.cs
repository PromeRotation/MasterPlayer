using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentDualCutGeometry : GeometryShape, IGoalPriorityGeometry
{
    private readonly Vector3 origin;
    private readonly Vector3 direction;
    private readonly RectangleGeometry band;

    internal CrescentDualCutGeometry(Vector3 origin, float rotation) : base(origin)
    {
        this.origin = origin;
        var (sin, cos) = Math.SinCos(rotation);
        direction = new((float)sin, 0, (float)cos);
        band = new(origin - 2 * direction, rotation, 200, 2);
    }

    public override GeometryKind Kind => GeometryKind.Rectangle;
    public override GeometryBounds GetBounds() => band.GetBounds();
    public float PriorityAt(Vector3 point)
    {
        var delta = point - origin;
        var forward = delta.X * direction.X + delta.Z * direction.Z;
        return forward is >= -3f and <= -1f ? .75f : 0;
    }
    public override bool Contains(Vector3 point, float epsilon = 0)
        => PriorityAt(point) > 0 && band.Contains(point, epsilon);
    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 0)
        => band.IntersectsSegment(start, end, epsilon);
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => band.GetContours(segments);
}
