using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class HanselExplosions
{
    internal List<(ulong Source, SuperiorFlightAoe Aoe)> Items { get; } = [];

    internal void Created(ulong source, uint oid, Vector3 position, float rotation, DateTime now)
    {
        if (oid != 0x31A7) return;
        var direction = KnaveLunge.ToDirection(rotation);
        var origin = DungeonEncounter.QuantizedDungeonPosition(position - 2f * direction);
        Items.Add((source, new(RayRectangleTemplate.Symmetric(50, 4), origin, rotation, now.AddSeconds(9.8d))));
    }

    internal void Finish(ulong source, uint action)
    {
        if (action != 23655) return;
        var index = Items.FindIndex(a => a.Source == source);
        if (index >= 0) Items.RemoveAt(index);
    }

    internal void Clear() => Items.Clear();
}
