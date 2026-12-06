using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class HaloneOctagons
{
    private static readonly ByregotWarningTemplate warning = new((AllianceArenaGeometry)HaloneArenas.Warning(0));
    internal int Remaining { get; private set; } = 7;
    internal IGeometryShape? Arena { get; private set; }
    internal SuperiorFlightAoe[] Aoes { get; private set; } = [];

    internal void Map(byte index, uint state, DateTime now)
    {
        if (index == 7 && state == 0x00100008)
            Aoes = [new(warning, new Vector3(-700, 0, 600), 0, now.AddSeconds(9d))];
        else if (index == 7 && state == 0x00020001)
        {
            Aoes = [];
            Arena = Layout(Remaining);
        }
        else if (state == 0x00200004)
        {
            Remaining &= index switch { 6 => ~1, 7 => ~2, 5 => ~4, _ => ~0 };
            Arena = Layout(Remaining);
        }
    }

    internal static IGeometryShape Layout(int mask) => mask switch
    {
        0 => HaloneArenas.Layout0(0), 1 => HaloneArenas.Layout1(0),
        2 => HaloneArenas.Layout2(0), 3 => HaloneArenas.Layout3(0),
        4 => HaloneArenas.Layout4(0), 5 => HaloneArenas.Layout5(0),
        6 => HaloneArenas.Layout6(0), 7 => HaloneArenas.Layout7(0),
        _ => throw new ArgumentOutOfRangeException(nameof(mask)),
    };
}
