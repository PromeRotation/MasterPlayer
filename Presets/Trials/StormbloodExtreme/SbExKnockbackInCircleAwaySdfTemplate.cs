using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SbExKnockbackInCircleAwaySdfTemplate(Vector3 Center, Vector3 Origin, float DistanceVal, float Radius)
    : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        var nx = len > 0f ? dx / len : 0f;
        var nz = len > 0f ? dz / len : 0f;
        var px = x + DistanceVal * nx - Center.X;
        var pz = z + DistanceVal * nz - Center.Z;
        return px * px + pz * pz <= Radius * Radius ? 1f : 0f;
    }
}
