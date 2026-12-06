using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record RedGirlSquareFixedDirKnockbackTemplate(
    Vector3 Center,
    Vector3 Direction,
    float HalfWidth,
    Vector3[] Aoes,
    float AoeRadius) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new RedGirlSquareFixedDirKnockbackGeometry(this, position.Y);

    internal bool Contains(float x, float z)
    {
        var px = x + Direction.X;
        var pz = z + Direction.Z;
        if (MathF.Abs(px - Center.X) > HalfWidth || MathF.Abs(pz - Center.Z) > HalfWidth)
            return true;
        var rSq = AoeRadius * AoeRadius;
        for (var i = 0; i < Aoes.Length; ++i)
        {
            var ax = px - Aoes[i].X;
            var az = pz - Aoes[i].Z;
            if (ax * ax + az * az <= rSq)
                return true;
        }
        return false;
    }

    internal float Distance(float x, float z) => Contains(x, z) ? 0f : 1f;
}
