using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SanDoriaInvertedCircleTemplate(Vector3 Origin, float Radius) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new SanDoriaInvertedCircleGeometry(this, position.Y);

    internal float Distance(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        return Radius - MathF.Sqrt(dx * dx + dz * dz);
    }

    internal bool Contains(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        return dx * dx + dz * dz > Radius * Radius;
    }
}
