using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record EwExCapsuleSdfTemplate(Vector3 Origin, float DirX, float DirZ, float Length, float Radius) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var t = (x - Origin.X) * DirX + (z - Origin.Z) * DirZ;
        t = t < 0f ? 0f : (t > Length ? Length : t);
        var px = Origin.X + t * DirX;
        var pz = Origin.Z + t * DirZ;
        var dx = x - px;
        var dz = z - pz;
        return MathF.Sqrt(dx * dx + dz * dz) - Radius;
    }
}
