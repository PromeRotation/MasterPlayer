using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal partial record SugarRiverTemplate
{
    internal IEnumerable<IGeometryShape> Convert(float y) => new SugarRiverGeometry(this, y).ConvertParts();
}
