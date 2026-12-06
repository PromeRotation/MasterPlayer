using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ThaliakBorder
{
    internal static readonly Vector3 NORMAL_CENTER = new(-945, 0, 945);
    private static readonly ByregotWarningTemplate warning = new((AllianceArenaGeometry)ThaliakArenas.Warning(0));
    internal bool Active { get; private set; }
    internal IGeometryShape? Arena { get; private set; }
    internal SuperiorFlightAoe[] Aoes { get; private set; } = [];

    internal void Map(byte index, uint state, DateTime now)
    {
        if (index != 4) return;
        switch (state)
        {
            case 0x00200010:
                Aoes = [new(warning, NORMAL_CENTER, 0, now.AddSeconds(6.5d))];
                break;
            case 0x00020001:
                Aoes = [];
                Arena = ThaliakArenas.Triangle(0);
                Active = true;
                break;
            case 0x00080004:
                // Restoring the square does not clear an outstanding warning.
                Arena = new RectangleGeometry(NORMAL_CENTER, 0, 48, 48);
                Active = false;
                break;
        }
    }
}
