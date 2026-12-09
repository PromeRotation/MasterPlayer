using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record QuestBossWave2AKickdownSdfTemplate(
    Vector3 Center,
    Vector3 Origin,
    float DistanceVal,
    float Radius,
    (GeometryTemplate Shape, Vector3 Origin, float Rotation)[] Aoes) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        var nx = len > 0f ? dx / len : 0f;
        var nz = len > 0f ? dz / len : 0f;
        var px = x + DistanceVal * nx;
        var pz = z + DistanceVal * nz;
        var rx = px - Center.X;
        var rz = pz - Center.Z;
        if (rx * rx + rz * rz > Radius * Radius)
        {
            return 0f;
        }

        var projected = new Vector3(px, 0f, pz);
        for (var i = 0; i < Aoes.Length; ++i)
        {
            var aoe = Aoes[i];
            if (DungeonSourceGeometry.Contains(aoe.Shape, aoe.Origin, aoe.Rotation, projected))
            {
                return 0f;
            }
        }
        return 1f;
    }
}
