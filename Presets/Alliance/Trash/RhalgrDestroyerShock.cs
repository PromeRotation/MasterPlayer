using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class RhalgrDestroyerShock
{
    internal List<(ulong ActorId, SuperiorFlightAoe Aoe)> Entries { get; } = [];
    internal int NumCasts { get; private set; }
    private static readonly CircleTemplate shape = new(8);

    internal void Created(ulong actorId, uint oid, Vector3 position, DateTime now)
    {
        if (oid == 0x38D9 && NumCasts != 7)
            Entries.Add((actorId, new(shape, DungeonEncounter.QuantizedDungeonPosition(position with { Y = 0 }), 0, now.AddSeconds(12.7d))));
    }

    internal void Destroyed(uint oid)
    {
        if (oid == 0x38D9) NumCasts = 0;
    }

    internal void Finish(ulong actorId, uint action)
    {
        if (action != 28851) return;
        var index = Entries.FindIndex(e => e.ActorId == actorId);
        if (index >= 0) Entries.RemoveAt(index);
    }

    internal void Effect(uint action)
    {
        if (action == 28851) ++NumCasts;
    }

    internal void Clear()
    {
        Entries.Clear();
        NumCasts = 0;
    }
}
