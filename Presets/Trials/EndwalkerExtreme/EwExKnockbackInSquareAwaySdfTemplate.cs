using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record EwExKnockbackInSquareAwaySdfTemplate(Vector3 Center, Vector3 Origin, float DistanceVal, float HalfSize) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        var px = len > 0f ? x + DistanceVal * (dx / len) - Center.X : x - Center.X;
        var pz = len > 0f ? z + DistanceVal * (dz / len) - Center.Z : z - Center.Z;
        return MathF.Abs(px) <= HalfSize && MathF.Abs(pz) <= HalfSize ? 1f : 0f;
    }
}
