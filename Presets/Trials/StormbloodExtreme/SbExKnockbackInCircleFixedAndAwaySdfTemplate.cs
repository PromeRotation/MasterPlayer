using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SbExKnockbackInCircleFixedAndAwaySdfTemplate(
    Vector3 Center, Vector3 Origin, float DirX, float DirZ, float DistanceVal, float Radius) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var fx = x + DirX - Center.X;
        var fz = z + DirZ - Center.Z;
        var rSq = Radius * Radius;
        if (fx * fx + fz * fz > rSq)
            return 0f;
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        var nx = len > 0f ? dx / len : 0f;
        var nz = len > 0f ? dz / len : 0f;
        var px = x + DistanceVal * nx - Center.X;
        var pz = z + DistanceVal * nz - Center.Z;
        return px * px + pz * pz > rSq ? 0f : 1f;
    }
}
