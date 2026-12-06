using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class AzeymaArena
{
    internal static readonly Vector3 NormalCenter = new(-750, 0, -750);
    internal IGeometryShape Geometry { get; private set; } = AzeymaArenas.Normal(0);
    internal Vector3 Center => Geometry.Position;
    internal float Radius { get; private set; } = AzeymaArenas.NormalRadius;
    internal IReadOnlyList<SuperiorFlightAoe> Aoes { get; private set; } = [];

    internal void Map(byte index, uint state, DateTime now)
    {
        if (index != 0x1C) return;
        switch (state)
        {
            case 0x00020001:
                // Reuse the resolved-polygon raw distance adapter. Unlike
                // Byregot this source warning always uses the same world center.
                Aoes = [new(new ByregotWarningTemplate((AllianceArenaGeometry)AzeymaArenas.Warning(0)),
                    NormalCenter, 0, now.AddSeconds(5.7d))];
                break;
            case 0x00200010:
                Aoes = [];
                Geometry = AzeymaArenas.Triangle(0);
                Radius = AzeymaArenas.TriangleRadius;
                break;
            case 0x00080004:
                Geometry = AzeymaArenas.Normal(0);
                Radius = AzeymaArenas.NormalRadius;
                break;
        }
    }

    internal void Clear()
    {
        Geometry = AzeymaArenas.Normal(0);
        Radius = AzeymaArenas.NormalRadius;
        Aoes = [];
    }
}
