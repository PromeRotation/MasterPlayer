using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SbExUnionSdfTemplate(ISbExDistanceTemplate[] Shapes) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var minDist = float.MaxValue;
        for (var i = 0; i < Shapes.Length; ++i)
        {
            var d = Shapes[i].Distance(x, z);
            if (d < minDist) minDist = d;
        }
        return minDist;
    }
}
