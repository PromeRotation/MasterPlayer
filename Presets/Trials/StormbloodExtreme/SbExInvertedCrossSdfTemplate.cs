using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SbExInvertedCrossSdfTemplate(Vector3 Origin, float Rotation, float Length, float HalfWidth)
    : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var (sin, cos) = Math.SinCos(Rotation);
        var dirX = (float)sin;
        var dirZ = (float)cos;
        var normX = dirZ;
        var normZ = -dirX;
        var ox = x - Origin.X;
        var oz = z - Origin.Z;
        var distParr = ox * dirX + oz * dirZ;
        var distOrtho = ox * normX + oz * normZ;
        var distPFront = distParr - Length;
        var distPBack = -distParr - Length;
        var distPLeft = distOrtho - HalfWidth;
        var distPRight = -distOrtho - HalfWidth;
        var distOFront = distOrtho - Length;
        var distOBack = -distOrtho - Length;
        var distOLeft = distParr - HalfWidth;
        var distORight = -distParr - HalfWidth;
        var distPMax1 = distPFront > distPBack ? distPFront : distPBack;
        var distPMax2 = distPLeft > distPRight ? distPLeft : distPRight;
        var distP = distPMax1 > distPMax2 ? distPMax1 : distPMax2;
        var distOMax1 = distOFront > distOBack ? distOFront : distOBack;
        var distOMax2 = distOLeft > distORight ? distOLeft : distORight;
        var distO = distOMax1 > distOMax2 ? distOMax1 : distOMax2;
        return distP < distO ? -distP : -distO;
    }
}
