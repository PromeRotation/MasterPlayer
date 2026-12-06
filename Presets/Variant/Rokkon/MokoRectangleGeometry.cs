using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

// Keep the asymmetric rear edge and source half-plane predicate, including
// the sub-cell back lengths of the spear waves.
internal sealed class MokoRectangleGeometry(MokoSpearTemplate template, Vector3 origin, float rotation) : GeometryShape(origin, rotation)
{
    private readonly IGeometryShape display = template.Display(origin, rotation);
    public override GeometryKind Kind => GeometryKind.Rectangle;
    public override GeometryBounds GetBounds() => display.GetBounds();
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => display.GetContours(segments);
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => template.Distance(Position, Rotation, point.X, point.Z) <= epsilon;
    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 1e-5f)
        => Contains(start, epsilon) || Contains(end, epsilon) || display.IntersectsSegment(start, end, epsilon);
}
