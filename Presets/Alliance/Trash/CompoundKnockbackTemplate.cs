using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record CompoundKnockbackTemplate(Vector3 Center, Vector3 Origin, float Distance, float HalfWidth,
    Vector3? Displacement = null, Vector3 CircleOrigin = default, Vector3? AllowedRectangleOrigin = null,
    Vector3 AllowedRectangleDirection = default, float AllowedRectangleLength = 0, float AllowedRectangleHalfWidth = 0) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float SourceDistance(float x, float z)
    {
        if (Displacement is { } displacement)
            return CompoundDisdain.InCircle(new(x + displacement.X, 0, z + displacement.Z), CircleOrigin, 6) ? 1 : 0;
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var length = MathF.Sqrt(dx * dx + dz * dz);
        var nx = 0f;
        var nz = 0f;
        if (length > 0)
        {
            var inverse = 1f / length;
            nx = dx * inverse;
            nz = dz * inverse;
        }
        var px = x + Distance * nx;
        var pz = z + Distance * nz;
        if (!(MathF.Abs(px - Center.X) <= HalfWidth && MathF.Abs(pz - Center.Z) <= HalfWidth)) return 0;
        if (AllowedRectangleOrigin is not { } rect) return 1;
        var rx = px - rect.X;
        var rz = pz - rect.Z;
        var forward = rx * AllowedRectangleDirection.X + rz * AllowedRectangleDirection.Z;
        var side = rx * AllowedRectangleDirection.Z + rz * -AllowedRectangleDirection.X;
        return forward >= 0 && forward <= AllowedRectangleLength && MathF.Abs(side) <= AllowedRectangleHalfWidth ? 1 : 0;
    }

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new CompoundKnockbackGeometry(this, position.Y);
}
