using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record FruInvertedCapsuleSdf(Vector3 Origin, Vector3 Dir, float Length, float Radius) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var t = Math.Clamp(dx * Dir.X + dz * Dir.Z, 0f, Length);
        var px = dx - t * Dir.X;
        var pz = dz - t * Dir.Z;
        return Radius - MathF.Sqrt(px * px + pz * pz);
    }
}
