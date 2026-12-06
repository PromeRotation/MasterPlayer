using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentTinyHolyGoalGeometry(Vector3 center, Vector3 origin)
    : GeometryShape(center), IGoalPriorityGeometry
{
    private readonly CircleGeometry arena = new(center, 20);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => arena.GetBounds();
    public float PriorityAt(Vector3 point)
    {
        var dx = point.X - origin.X;
        var dz = point.Z - origin.Z;
        var length = MathF.Sqrt(dx * dx + dz * dz);
        var inverse = length > 0 ? 1f / length : 0;
        var x = point.X + 15f * (dx * inverse) - Position.X;
        var z = point.Z + 15f * (dz * inverse) - Position.Z;
        var distance = MathF.Sqrt(x * x + z * z);
        return distance < 19 ? 10f - distance * .5f : 0;
    }
    public override bool Contains(Vector3 point, float epsilon = 0) => arena.Contains(point, epsilon) && PriorityAt(point) > 0;
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => arena.GetContours(segments);
}
