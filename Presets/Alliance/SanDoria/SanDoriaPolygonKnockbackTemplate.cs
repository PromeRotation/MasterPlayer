using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SanDoriaPolygonKnockbackTemplate(
    Vector3 Center,
    Vector3 Origin,
    float DistanceValue,
    ClipperPolygon Polygon,
    float SampleRadius) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new SanDoriaPolygonKnockbackGeometry(this, position.Y);

    internal bool Contains(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var lenSq = dx * dx + dz * dz;
        var destX = x;
        var destZ = z;
        if (lenSq > 0f)
        {
            var inv = DistanceValue / MathF.Sqrt(lenSq);
            destX += dx * inv;
            destZ += dz * inv;
        }
        return !Polygon.Contains(destX - Center.X, destZ - Center.Z);
    }

    internal float Distance(float x, float z) => Contains(x, z) ? 0f : 1f;
}
