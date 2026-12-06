using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentChainSchedule
{
    private sealed record Keeper(Vector3 Position, uint Kind = 0, int Order = -1);
    private readonly Dictionary<ulong, Keeper> keepers = [];
    private readonly List<ulong> order = [];
    internal bool Reverse { get; private set; }
    internal bool SwapDone { get; private set; }
    internal bool Ready => Reverse ? SwapDone : keepers.Values.Any(k => k.Kind != 0);

    internal void Start(uint action)
    {
        if (action is not (0xC26D or 0xC26E)) return;
        keepers.Clear();
        order.Clear();
        SwapDone = false;
        Reverse = action == 0xC26E;
    }

    internal uint KindOf(ulong id) => keepers.GetValueOrDefault(id)?.Kind ?? 0;
    internal Vector3? PositionOf(ulong id) => keepers.GetValueOrDefault(id)?.Position;
    internal (uint Kind, Vector3 Position)? Entry(int index)
    {
        if (index < 0 || index >= order.Count) return null;
        var keeper = keepers[order[index]];
        return keeper.Kind == 0 ? null : (keeper.Kind, keeper.Position);
    }

    internal void Tether(BozjaActor source, uint tether, ulong target, IReadOnlyDictionary<ulong, BozjaActor> actors)
    {
        if (source.Actor.Oid != 0x4D90) return;
        var id = source.Actor.Id;
        if (tether == 0xE)
        {
            keepers[id] = keepers.TryGetValue(id, out var previous)
                ? previous with { Position = source.Actor.Position, Order = order.Count }
                : new(source.Actor.Position, Order: order.Count);
            order.Add(id);
        }
        else if (tether == 0xCF)
        {
            if (actors.ContainsKey(target) && keepers.TryGetValue(id, out var a) && keepers.TryGetValue(target, out var b))
            {
                keepers[id] = a with { Position = b.Position };
                keepers[target] = b with { Position = a.Position };
            }
            SwapDone = true;
        }
    }

    internal void Animation(BozjaActor actor, uint state)
    {
        if (actor.Actor.Oid != 0x1EC02A) return;
        uint kind = (state & 0xFFFF) switch
        {
            0x20 or 0x40 => 0xC273,
            0x02 or 0x08 => 0xC271,
            _ => 0,
        };
        if (kind == 0) return;
        var id = actor.Actor.Id + 4;
        keepers[id] = keepers.TryGetValue(id, out var previous)
            ? previous with { Kind = kind } : new(actor.Actor.Position, kind);
    }
}
