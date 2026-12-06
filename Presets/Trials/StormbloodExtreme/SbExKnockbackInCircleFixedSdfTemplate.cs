using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SbExKnockbackInCircleFixedSdfTemplate(Vector3 Center, float DirX, float DirZ, float Radius)
    : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var px = x + DirX - Center.X;
        var pz = z + DirZ - Center.Z;
        return px * px + pz * pz <= Radius * Radius ? 1f : 0f;
    }
}
