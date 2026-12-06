using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class HaloneThousandfoldThrust
{
    private static readonly FanTemplate cone = new(30, 2 * (90f * (MathF.PI / 180f)));
    internal SuperiorFlightAoe[] Aoes { get; private set; } = [];
    internal int NumCasts { get; private set; }

    internal void Start(uint action, Vector3 location, float rotation, DateTime activation)
    {
        if (action == 32087) Aoes = [new(cone, location with { Y = 0 }, rotation, activation)];
    }

    internal void Effect(uint action)
    {
        if (action is 32087 or 32088) ++NumCasts;
    }

    // Ordinary Finish and every Effect leave the locked AOE intact.
    // Only component retirement/reconstruction clears this display.
    internal void Clear()
    {
        Aoes = [];
        NumCasts = 0;
    }
}
