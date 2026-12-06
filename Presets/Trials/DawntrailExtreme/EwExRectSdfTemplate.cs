using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record EwExRectSdfTemplate(Vector3 Origin, float DirX, float DirZ, float LenFront, float LenBack, float HalfWidth) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var distP = dx * DirX + dz * DirZ;
        var distO = dx * DirZ - dz * DirX;
        var distFront = distP - LenFront;
        var distBack = -distP - LenBack;
        var distLeft = distO - HalfWidth;
        var distRight = -distO - HalfWidth;
        var maxP = distFront > distBack ? distFront : distBack;
        var maxO = distLeft > distRight ? distLeft : distRight;
        return maxP > maxO ? maxP : maxO;
    }
}
