using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class BrotherhoodRoaringStar
{
    private static readonly RayRectangleTemplate shape = RayRectangleTemplate.Symmetric(10, 50);
    internal List<SuperiorFlightAoe> Aoes { get; } = [];

    internal void Timeline(ushort id, Vector3 position, float rotation, DateTime now)
    {
        if (id == 0x1E46)
            Aoes.Add(new(shape, DungeonEncounter.QuantizedDungeonPosition(position) with { Y = 0 }, rotation, now.AddSeconds(8.5d)));
    }

    internal void Effect(uint action)
    {
        if (action == 39302) Aoes.Clear();
    }
}
