using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record EwExOutsideOfUnionSdfTemplate(ISbExDistanceTemplate[] Shapes) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var insideCount = 0;
        var minAbs = float.MaxValue;
        for (var i = 0; i < Shapes.Length; ++i)
        {
            var d = Shapes[i].Distance(x, z);
            if (d >= 0f) ++insideCount;
            var ad = MathF.Abs(d);
            if (ad < minAbs) minAbs = ad;
        }
        return insideCount == 1 ? minAbs : -minAbs;
    }
}
