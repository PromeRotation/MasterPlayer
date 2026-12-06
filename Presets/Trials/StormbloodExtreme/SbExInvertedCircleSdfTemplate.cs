using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SbExInvertedCircleSdfTemplate(Vector3 Center, float Radius) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var dx = x - Center.X;
        var dz = z - Center.Z;
        return Radius - MathF.Sqrt(dx * dx + dz * dz);
    }
}
