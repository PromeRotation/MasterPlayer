using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class MenphinaMidnightFrost
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int NumCasts { get; private set; }
    private static readonly FanTemplate shape = new(60, 2 * (90f * (MathF.PI / 180f)));

    private static bool Matches(uint action)
        => action is 31693 or 31694 or 31697 or 31698 or 31709 or 31710 or 31722 or 31723 or 31712 or 31713;

    internal void Start(uint action, Vector3 location, float rotation, DateTime activation)
    {
        if (Matches(action)) Aoes.Add(new(shape, location with { Y = 0 }, rotation, activation));
    }

    internal void Finish(uint action)
    {
        if (!Matches(action)) return;
        ++NumCasts;
        Aoes.Clear();
    }

    internal void Clear()
    {
        Aoes.Clear();
        NumCasts = 0;
    }
}
