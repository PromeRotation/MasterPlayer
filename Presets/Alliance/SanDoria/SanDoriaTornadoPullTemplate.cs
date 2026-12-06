using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SanDoriaTornadoPullTemplate(
    Vector3 Center,
    float DistanceValue,
    Vector3[] Aoes,
    float Radius,
    Vector3 CenterTile,
    float TileHalfWidth) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new SanDoriaTornadoPullGeometry(this, position.Y);

    internal bool Contains(float x, float z)
    {
        var ox = x - Center.X;
        var oz = z - Center.Z;
        var length = MathF.Sqrt(ox * ox + oz * oz);
        var lengthAdj = length > DistanceValue ? DistanceValue : length;
        var dirX = length > 0f ? -ox / length : 0f;
        var dirZ = length > 0f ? -oz / length : 0f;
        var projX = lengthAdj * dirX;
        var projZ = lengthAdj * dirZ;
        var rSq = Radius * Radius;
        for (var i = 0; i < Aoes.Length; ++i)
        {
            var dx = x + projX - Aoes[i].X;
            var dz = z + projZ - Aoes[i].Z;
            if (dx * dx + dz * dz <= rSq)
                return true;
        }
        return RayAABB(CenterTile.X - Center.X, CenterTile.Z - Center.Z, dirX, dirZ, TileHalfWidth, TileHalfWidth) <= lengthAdj;
    }

    internal float Distance(float x, float z) => Contains(x, z) ? 0f : 1f;

    internal static float RayAABB(float offX, float offZ, float dirX, float dirZ, float halfWidth, float halfHeight)
    {
        var invX = 1f / dirX;
        var invZ = 1f / dirZ;
        var tmin = -float.Epsilon;
        var tmax = float.MaxValue;
        var tx1 = (-halfWidth - offX) * invX;
        var tx2 = (+halfWidth - offX) * invX;
        var tz1 = (-halfHeight - offZ) * invZ;
        var tz2 = (+halfHeight - offZ) * invZ;
        static float min(float a, float b) => a < b ? a : b;
        static float max(float a, float b) => a > b ? a : b;
        tmin = min(max(tx1, tmin), max(tx2, tmin));
        tmax = max(min(tx1, tmax), min(tx2, tmax));
        tmin = min(max(tz1, tmin), max(tz2, tmin));
        tmax = max(min(tz1, tmax), min(tz2, tmax));
        return tmin > tmax ? float.MaxValue : tmin >= 0f ? tmin : tmax >= 0f ? tmax : float.MaxValue;
    }
}
