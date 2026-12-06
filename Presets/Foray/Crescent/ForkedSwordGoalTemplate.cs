using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record ForkedSwordGoalTemplate(Vector3 Center, bool FirstActive,
    (Vector3 Center, float Rotation)? Guide) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? height = null)
        => new ForkedSwordGoalGeometry(this);
}
