using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentProximityGeometry(Vector3 center, float radius, float weight)
    : GeometryShape(center), IGoalPriorityGeometry
{
    private readonly CircleGeometry circle = new(center, radius);
    public override GeometryKind Kind => GeometryKind.Circle;
    public override GeometryBounds GetBounds() => circle.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 0) => circle.Contains(point, epsilon);
    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 0)
        => circle.IntersectsSegment(start, end, epsilon);
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => circle.GetContours(segments);
    public float PriorityAt(Vector3 position)
    {
        var x = position.X - Position.X;
        var z = position.Z - Position.Z;
        var distance = MathF.Sqrt(x * x + z * z);
        return weight * (1f - Math.Clamp((1f / radius) * distance, 0f, 1f));
    }
}
