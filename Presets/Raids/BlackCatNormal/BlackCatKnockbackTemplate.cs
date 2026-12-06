using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record BlackCatKnockbackTemplate(
    Vector3 Center,
    Vector3 Origin,
    float DistanceValue,
    ClipperPolygon Polygon,
    BlackCatKnockbackMode Mode,
    Vector3[] Squares,
    float HalfWidth) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new BlackCatKnockbackGeometry(this, position.Y);

    internal float Distance(float x, float z) => Contains(x, z) ? 0f : 1f;

    internal bool Contains(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var lenSq = dx * dx + dz * dz;
        float dirX = 0f, dirZ = 0f;
        if (lenSq > 0f)
        {
            var inv = 1f / MathF.Sqrt(lenSq);
            dirX = dx * inv;
            dirZ = dz * inv;
        }

        if (Mode == BlackCatKnockbackMode.Squares)
        {
            var kx = DistanceValue * dirX;
            var kz = DistanceValue * dirZ;
            var px = x - Center.X + kx;
            var pz = z - Center.Z + kz;
            if (!Polygon.Contains(px, pz))
                return true;
            var worldX = x + kx;
            var worldZ = z + kz;
            for (var i = 0; i < Squares.Length; ++i)
            {
                if (MathF.Abs(worldX - Squares[i].X) <= HalfWidth && MathF.Abs(worldZ - Squares[i].Z) <= HalfWidth)
                    return true;
            }
            return false;
        }

        var ox = x - Center.X;
        var oz = z - Center.Z;
        return !Polygon.Contains(ox + DistanceValue * dirX, oz + DistanceValue * dirZ)
            || Polygon.Raycast(ox, oz, dirX, dirZ) < DistanceValue;
    }
}
