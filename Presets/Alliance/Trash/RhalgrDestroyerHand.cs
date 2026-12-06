using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class RhalgrDestroyerHand
{
    internal IReadOnlyList<SuperiorFlightAoe> Aoes { get; private set; } = [];
    internal int NumCasts { get; private set; }
    private static readonly RayRectangleTemplate shape = RayRectangleTemplate.Symmetric(40, 90);

    internal void Start(uint action, Vector3 location, float rotation, DateTime finish)
    {
        if (action is 28847 or 28848) Aoes = [new(shape, location with { Y = 0 }, rotation, finish)];
    }

    internal void Finish(uint action)
    {
        if (action is not (28847 or 28848)) return;
        Aoes = [];
        ++NumCasts;
    }

    internal void Clear()
    {
        Aoes = [];
        NumCasts = 0;
    }
}
