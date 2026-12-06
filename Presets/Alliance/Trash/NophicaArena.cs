using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NophicaArena(Vector3 center)
{
    private static readonly DonutTemplate warning = new(28, 34);
    internal IGeometryShape Bounds { get; private set; } = new CircleGeometry(center, 34);
    internal SuperiorFlightAoe[] Aoes { get; private set; } = [];

    internal void Map(byte index, uint state, Vector3 currentCenter, DateTime now)
    {
        if (index != 0x39) return;
        switch (state)
        {
            case 0x02000200:
                Aoes = [new(warning, currentCenter, 0, now.AddSeconds(5.8d))];
                break;
            case 0x00200010:
            case 0x00020001:
                Bounds = new CircleGeometry(currentCenter, 28);
                Aoes = [];
                break;
            case 0x00080004:
            case 0x00400004:
                Bounds = new CircleGeometry(currentCenter, 34);
                break;
        }
    }
}
