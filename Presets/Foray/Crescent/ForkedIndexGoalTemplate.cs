using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record ForkedIndexGoalTemplate(
    Vector3 Center,
    bool NearGoalActive,
    bool ElementWaitActive,
    Vector3[] WaitSpots,
    IGeometryShape ArenaBounds) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? height = null)
        => new ForkedIndexGoalGeometry(this);
}
