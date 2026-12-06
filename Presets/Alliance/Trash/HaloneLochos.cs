using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class HaloneLochos(double activationDelay)
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int NumCasts { get; private set; }
    private static readonly RayRectangleTemplate shape = RayRectangleTemplate.Symmetric(30, 60);

    internal void Map(byte index, uint state, Vector3 center, DateTime now)
    {
        if (state != 0x00200010) return;
        var offset = index switch
        {
            8 => new Vector3(15, 0, -30),
            9 => new Vector3(-30, 0, -15),
            10 => new Vector3(30, 0, 15),
            11 => new Vector3(-15, 0, 30),
            _ => Vector3.Zero,
        };
        if (offset == Vector3.Zero) return;
        var degrees = index switch { 9 => 90f, 10 => -90f, 11 => 180f, _ => 0f };
        Aoes.Add(new(shape, DungeonEncounter.QuantizedDungeonPosition((center + offset) with { Y = 0 }),
            degrees * (MathF.PI / 180f), now.AddSeconds(activationDelay)));
    }

    internal void Effect(uint action)
    {
        if (action is 32091 or 32092) ++NumCasts;
    }

    internal void Clear()
    {
        Aoes.Clear();
        NumCasts = 0;
    }
}
