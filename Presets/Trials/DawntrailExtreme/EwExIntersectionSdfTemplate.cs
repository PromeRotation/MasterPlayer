using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record EwExIntersectionSdfTemplate(ISbExDistanceTemplate[] Shapes) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var max = float.MinValue;
        for (var i = 0; i < Shapes.Length; ++i)
        {
            var d = Shapes[i].Distance(x, z);
            if (d > max) max = d;
        }
        return max;
    }
}
