using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record BruteNormalKnockbackTemplate(Vector3 Center, Vector3 Origin) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new BruteNormalKnockbackGeometry(this, position);

    internal float Distance(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var length = MathF.Sqrt(dx * dx + dz * dz);
        var inverse = length > 0 ? 1f / length : 0;
        var nx = dx * inverse;
        var nz = dz * inverse;
        // Match the source's subtraction before projection, including its rounding.
        var relativeX = x - Center.X + 58 * nx;
        var relativeZ = z - Center.Z + 58 * nz;
        return BruteNormalArena.KnockbackInsetRelative.Contains(new(relativeX, 0, relativeZ), 0) ? 1 : 0;
    }
}
