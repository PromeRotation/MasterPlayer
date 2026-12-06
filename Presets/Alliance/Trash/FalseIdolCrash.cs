using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class FalseIdolCrash
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    private static readonly GeometryTemplate shape = RayRectangleTemplate.Symmetric(10, 50);
    private bool first = true;

    internal void Map(byte index, uint state, DateTime now)
    {
        if (index is >= 0x08 and <= 0x0C && state == 0x00200010)
            Aoes.Add(new(shape, DungeonEncounter.QuantizedDungeonPosition(new Vector3(-675, 0, -720 + (index - 0x08) * 10)),
                -90.004f * (MathF.PI / 180f), now.AddSeconds(first ? 8.8d : 6.8d)));
    }

    internal void Effect(uint action)
    {
        if (action != 23525) return;
        Aoes.Clear();
        first = false;
    }

    internal void Clear()
    {
        Aoes.Clear();
        first = true;
    }
}
