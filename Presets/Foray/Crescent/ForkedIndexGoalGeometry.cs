using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ForkedIndexGoalGeometry(ForkedIndexGoalTemplate goal)
    : GeometryShape(goal.Center), IGoalPriorityGeometry
{
    private const float NearRadiusSq = 9.5f * 9.5f;
    private const float WaitAcceptRadiusSq = 2.5f * 2.5f;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => goal.ArenaBounds.GetBounds();

    public float PriorityAt(Vector3 point)
    {
        var score = 0f;
        if (goal.NearGoalActive)
        {
            var dx = point.X - goal.Center.X;
            var dz = point.Z - goal.Center.Z;
            if (dx * dx + dz * dz <= NearRadiusSq)
                score += 2f;
        }
        if (goal.ElementWaitActive)
        {
            var best = float.MaxValue;
            for (var i = 0; i < goal.WaitSpots.Length; ++i)
            {
                var s = goal.WaitSpots[i];
                var dx = point.X - s.X;
                var dz = point.Z - s.Z;
                var d = dx * dx + dz * dz;
                if (d < best)
                    best = d;
            }
            if (best <= WaitAcceptRadiusSq)
                score += 1f;
        }
        return score;
    }

    public override bool Contains(Vector3 point, float epsilon = 0)
        => goal.ArenaBounds.Contains(point, epsilon) && PriorityAt(point) > 0f;

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => goal.ArenaBounds.GetContours(segments);
}
