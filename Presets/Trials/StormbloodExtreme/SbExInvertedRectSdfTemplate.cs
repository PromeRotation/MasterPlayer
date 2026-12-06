using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SbExInvertedRectSdfTemplate(
    Vector3 Origin, float DirX, float DirZ, float LenFront, float LenBack, float HalfWidth) : SbExSdfTemplate
{
    private readonly float normalX = DirZ;
    private readonly float normalZ = -DirX;

    public override float Distance(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var distParr = dx * DirX + dz * DirZ;
        var distOrtho = dx * normalX + dz * normalZ;
        var distFront = distParr - LenFront;
        var distBack = -distParr - LenBack;
        var distLeft = distOrtho - HalfWidth;
        var distRight = -distOrtho - HalfWidth;
        var maxParr = distFront > distBack ? distFront : distBack;
        var maxOrtho = distLeft > distRight ? distLeft : distRight;
        return -(maxParr > maxOrtho ? maxParr : maxOrtho);
    }
}
