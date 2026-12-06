using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SbExConeSdfTemplate(Vector3 Origin, float Radius, float CenterDirRad, float HalfAngleRad)
    : SbExSdfTemplate
{
    private readonly float coneFactor = HalfAngleRad > MathF.PI * 0.5f ? -1f : 1f;

    public override float Distance(float x, float z)
    {
        var (ls, lc) = Math.SinCos(CenterDirRad + HalfAngleRad);
        var (rs, rc) = Math.SinCos(CenterDirRad - HalfAngleRad);
        // OrthoL of (s,c) is (c,-s); OrthoR of (s,c) is (-c,s)
        var nlX = coneFactor * (float)lc;
        var nlZ = coneFactor * -(float)ls;
        var nrX = coneFactor * -(float)rc;
        var nrZ = coneFactor * (float)rs;
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var distOuter = MathF.Sqrt(dx * dx + dz * dz) - Radius;
        var distLeft = dx * nlX + dz * nlZ;
        var distRight = dx * nrX + dz * nrZ;
        var maxSide = distLeft > distRight ? distLeft : distRight;
        var conef = coneFactor * maxSide;
        return distOuter > conef ? distOuter : conef;
    }
}
