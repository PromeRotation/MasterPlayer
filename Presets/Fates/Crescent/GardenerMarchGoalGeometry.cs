using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Fates;

internal sealed class GardenerMarchGoalGeometry(GardenerMarchGoalTemplate goal, Vector3 center) : GeometryShape(center)
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => GeometryBounds.FromCenterRadius(Position, goal.Radius);
    public override bool Contains(Vector3 point, float epsilon = 0) => goal.Check(point);
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => GeometryGridSampler.Sample(Position, goal.Radius,
            (x, z) => goal.Check(new(x, Position.Y, z)) ? -1 : 1)
            .SelectMany(g => g.GetContours(segments)).ToArray();
}
