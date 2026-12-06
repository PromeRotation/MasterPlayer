using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record FruInvertedUnionSdf(ISbExDistanceTemplate[] Shapes) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var minD = float.MaxValue;
        for (var i = 0; i < Shapes.Length; ++i)
        {
            var d = Shapes[i].Distance(x, z);
            if (d < minD) minD = d;
        }
        return -minD;
    }
}
