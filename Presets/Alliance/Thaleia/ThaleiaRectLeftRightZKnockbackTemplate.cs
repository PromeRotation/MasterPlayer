using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record ThaleiaRectLeftRightZKnockbackTemplate(
    Vector3 Center,
    float DistanceValue,
    float HalfWidth,
    float HalfHeight,
    (Vector3 Origin, Vector2 Direction)[] Aoes,
    float LengthFront,
    float RectHalfWidth) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new ThaleiaRectLeftRightZKnockbackGeometry(this, position.Y);

    internal bool Contains(float x, float z)
    {
        var px = x;
        var pz = z + (z > Center.Z ? DistanceValue : -DistanceValue);
        if (MathF.Abs(px - Center.X) > HalfWidth || MathF.Abs(pz - Center.Z) > HalfHeight)
            return true;
        for (var i = 0; i < Aoes.Length; ++i)
        {
            var (o, d) = Aoes[i];
            var dx = px - o.X;
            var dz = pz - o.Z;
            var distAlong = dx * d.X + dz * d.Y;
            var distSide = MathF.Abs(dx * -d.Y + dz * d.X);
            if (distAlong >= 0f && distAlong <= LengthFront && distSide <= RectHalfWidth)
                return true;
        }
        return false;
    }

    internal float Distance(float x, float z) => Contains(x, z) ? 0f : 1f;
}
