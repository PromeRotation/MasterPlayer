using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record CrescentProximityTemplate(Vector3 Center, float Radius, float Weight) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.Circle;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new CrescentProximityGeometry(Center with { Y = position.Y }, Radius, Weight);
}
