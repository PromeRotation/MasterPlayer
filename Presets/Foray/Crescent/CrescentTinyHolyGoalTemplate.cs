using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record CrescentTinyHolyGoalTemplate(Vector3 Center, Vector3 Origin) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new CrescentTinyHolyGoalGeometry(Center with { Y = position.Y }, Origin with { Y = position.Y });
}
