using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SuperiorFlightBaitTemplate : GeometryTemplate
{
    private static readonly IGeometryShape inset = SuperiorFlightArena.BaitInset(0);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal static float Distance(float x, float z) => inset.Contains(new(x, 0, z), 0) ? 0 : 1;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => ((AllianceArenaGeometry)inset).AtHeight(position.Y);
}
