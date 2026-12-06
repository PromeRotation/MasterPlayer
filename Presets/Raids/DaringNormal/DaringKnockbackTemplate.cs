using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record DaringKnockbackTemplate(Vector3 Center, Vector3 Displacement, float HalfWidth, Vector3[] Origins, float DangerRadius) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new DaringKnockbackGeometry(this, position.Y);

    internal float Distance(float x, float z)
    {
        var px = x + Displacement.X;
        var pz = z + Displacement.Z;
        if (MathF.Abs(px - Center.X) > HalfWidth || MathF.Abs(pz - Center.Z) > HalfWidth)
            return 0f;
        var rSq = DangerRadius * DangerRadius;
        for (var i = 0; i < Origins.Length; ++i)
        {
            var dx = px - Origins[i].X;
            var dz = pz - Origins[i].Z;
            if (dx * dx + dz * dz <= rSq)
                return 0f;
        }
        return 1f;
    }
}
