using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ByregotStrikeCones
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int NumCasts { get; private set; }
    private static readonly FanTemplate shape = new(90, 2 * (22.5f * (MathF.PI / 180f)));

    internal void Start(uint action, bool primaryGlow, Vector3 location, float rotation, DateTime activation)
    {
        if (action != 29029 || !primaryGlow) return;
        var a90 = 90f * (MathF.PI / 180f);
        for (var i = 0; i < 4; ++i)
            Aoes.Add(new(shape, location with { Y = 0 }, rotation + i * a90, activation));
    }

    internal void Effect(uint action)
    {
        if (action != 29032) return;
        Aoes.Clear();
        ++NumCasts;
    }

    internal void Clear()
    {
        Aoes.Clear();
        NumCasts = 0;
    }
}
