using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record DtExInvertedPolySdfAdapter(JeunoInvertedPolygonTemplate Inner) : SbExSdfTemplate
{
    public override float Distance(float x, float z) => Inner.Distance(x, z);
}
