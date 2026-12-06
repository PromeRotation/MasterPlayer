using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record CrescentGustTemplate(Vector3 Center, Vector3 Displacement) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float SourceDistance(float x, float z)
    {
        var dx = x + Displacement.X - Center.X;
        var dz = z + Displacement.Z - Center.Z;
        return dx * dx + dz * dz <= 484 ? 1 : 0;
    }
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new CrescentGustGeometry(this, position.Y);
}
