using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record KnaveLungeTemplate(KnaveLunge Knockback, Vector3 Center, Vector3? ImpactOrigin, float ImpactRotation)
    : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float Distance(float x, float z) => Knockback.Distance(new(x, 0, z), ImpactOrigin, ImpactRotation);
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new KnaveLungeGeometry(this, position.Y);
}
