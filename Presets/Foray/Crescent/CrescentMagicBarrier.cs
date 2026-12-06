using System.Numerics;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentMagicBarrier
{
    internal Dictionary<ulong, int> States { get; } = [];
    private readonly Dictionary<ulong, DateTime> started = [];
    private readonly Dictionary<ulong, HashSet<(ulong Source, uint Sequence)>> sequences = [];
    private readonly Dictionary<ulong, int> immuneSides = [];
    private readonly HashSet<ulong> locked = [];

    internal void Status(BozjaActor actor, ReplayStatus status, bool gain, DateTime now)
    {
        var id = actor.Actor.Id;
        if (actor.Actor.Oid == 0x4C48 && status.Id == 1125)
        {
            if (gain)
            {
                States[id] = 15;
                started[id] = now;
                sequences[id] = [];
                immuneSides.Remove(id);
                locked.Remove(id);
            }
            else
            {
                Set(id, States.GetValueOrDefault(id) & ~15);
                started.Remove(id);
                sequences.Remove(id);
                immuneSides.Remove(id);
                locked.Remove(id);
            }
        }
        else if (status.Id == 680)
        {
            if (gain) States[id] = status.Param & 15;
            else Set(id, States.GetValueOrDefault(id) & ~15);
        }
    }

    internal void Reset(ulong id)
    {
        States.Remove(id);
        started.Remove(id);
        sequences.Remove(id);
        immuneSides.Remove(id);
        locked.Remove(id);
    }

    internal void Effect(BozjaActor source, byte? actionType, uint sequence, ulong[] targets,
        ulong[][]? effects, IReadOnlyDictionary<ulong, BozjaActor> actors, DateTime now)
    {
        if (actionType != 1 || !(source.Actor.Kind == 1 && source.Actor.SubKind == 4
            || source.Actor.Kind == 2 && source.Actor.SubKind is 2 or 3 or 9)
            || effects == null || effects.Length != targets.Length) return;
        for (var i = 0; i < targets.Length; ++i)
        {
            var id = targets[i];
            if (effects[i] is not { Length: 8 } || !started.TryGetValue(id, out var at) || locked.Contains(id) || now <= at
                || sequence != 0 && !sequences[id].Add((source.Actor.Id, sequence))) continue;
            if (actors.GetValueOrDefault(id) is not { Destroyed: false, Actor.Dead: false } barrier) continue;
            var damage = false;
            var invulnerable = false;
            // Each target owns eight raw action-effect slots, in packet order.
            foreach (var raw in effects[i])
            {
                var type = (byte)raw;
                var param4 = (byte)(raw >> 40);
                var value = (int)(raw >> 48) + ((param4 & 0x40) != 0 ? (byte)(raw >> 32) * 0x10000 : 0);
                damage |= type is 3 or 5 or 6 && (param4 & 0x90) == 0 && value > 0;
                invulnerable |= type is 7 or 75;
            }
            if (!damage && !invulnerable) continue;
            var side = SideAt(source.Actor.Position, barrier.Actor);
            if (side == 0) continue;
            immuneSides[id] = immuneSides.GetValueOrDefault(id) | (damage ? 0 : side);
            var safe = damage ? side : 15 & ~immuneSides[id];
            if (!Single(safe)) continue;
            locked.Add(id);
            Set(id, 15 & ~safe);
        }
    }

    internal static int SideAt(Vector3 position, ReplayActorState barrier)
    {
        var offset = new Vector2(position.X - barrier.Position.X, position.Z - barrier.Position.Z);
        if (offset.LengthSquared() < .01f) return 0;
        var direction = Vector2.Normalize(offset);
        var facing = Direction(barrier.Rotation);
        var forward = Vector2.Dot(direction, facing);
        return forward > .7071067f ? 1 : forward < -.7071067f ? 2
            : Vector2.Dot(direction, new(facing.Y, -facing.X)) > 0 ? 4 : 8;
    }

    internal static Vector2 Direction(float rotation) => new(MathF.Sin(rotation), MathF.Cos(rotation));
    internal static bool Single(int bits) => bits != 0 && (bits & (bits - 1)) == 0;
    private void Set(ulong id, int value)
    {
        if (value == 0) States.Remove(id);
        else States[id] = value;
    }
}
