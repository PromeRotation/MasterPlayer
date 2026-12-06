using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class BomberLariatGeometry(BomberLariatTemplate template, Vector3 origin, float rotation) : GeometryShape(origin, rotation)
{
    private readonly IGeometryShape display = template.Rectangle.Resolve(origin, rotation + template.Offset, null);
    public override GeometryKind Kind => GeometryKind.Rectangle;
    public override GeometryBounds GetBounds() => display.GetBounds();
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => display.GetContours(segments);
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => template.Rectangle.Distance(Position, Rotation, point.X, point.Z) <= epsilon;
    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 1e-5f)
        => template.Rectangle.Resolve(Position, Rotation, null).IntersectsSegment(start, end, epsilon);
}
