using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record FruHalfPlaneSdf(Vector3 Origin, float NormalX, float NormalZ) : SbExSdfTemplate
{
    public override float Distance(float x, float z) => (x - Origin.X) * NormalX + (z - Origin.Z) * NormalZ;
}
