using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class MenphinaWinterHalo
{
    internal SuperiorFlightAoe[] Aoes { get; private set; } = [];
    internal int NumCasts { get; private set; }
    private static readonly DonutTemplate shape = new(10, 60);

    private static bool Matches(uint action) => action is 31687 or 31711 or 31724;

    internal void Start(uint action, Vector3 location, float rotation, DateTime activation)
    {
        if (Matches(action)) Aoes = [new(shape, location with { Y = 0 }, rotation, activation)];
    }

    internal void Finish(uint action)
    {
        if (!Matches(action)) return;
        ++NumCasts;
        Aoes = [];
    }

    internal void Clear()
    {
        Aoes = [];
        NumCasts = 0;
    }
}
