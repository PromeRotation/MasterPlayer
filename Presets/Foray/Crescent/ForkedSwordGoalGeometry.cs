using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ForkedSwordGoalGeometry(ForkedSwordGoalTemplate goal)
    : GeometryShape(goal.Center), IGoalPriorityGeometry
{
    private static readonly GeometryTemplate FIRST_SHAPE = new RectangleTemplate(24, 60);
    private static readonly GeometryTemplate GUIDE_SHAPE = new FanTemplate(6, 30 * (MathF.PI / 180));
    private readonly CircleGeometry arena = new(goal.Center, 23.7f);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => arena.GetBounds();
    public float PriorityAt(Vector3 point)
    {
        var x = point.X - goal.Center.X;
        var z = point.Z - goal.Center.Z;
        var score = x * x + z * z <= 225 ? .1f : 0;
        if (goal.FirstActive && DungeonSourceGeometry.Contains(FIRST_SHAPE, goal.Center, MathF.PI, point))
            score += 1;
        if (goal.Guide is { } guide
            && DungeonSourceGeometry.Contains(GUIDE_SHAPE, guide.Center, guide.Rotation, point))
            score += 1;
        return score;
    }
    public override bool Contains(Vector3 point, float epsilon = 0) => arena.Contains(point, epsilon) && PriorityAt(point) > 0;
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => arena.GetContours(segments);
}
