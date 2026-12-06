using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NophicaFloralHaze
{
    internal Dictionary<ulong, BozjaMarchState> State { get; } = [];
    internal int NumActiveForcedMarches { get; private set; }

    internal void Status(ulong actor, uint status, bool gain, DateTime expires)
    {
        var kind = status switch
        {
            3538 => 0,
            3540 => 1,
            3539 => 2,
            3541 => 3,
            1257 or 3629 => 4,
            _ => -1,
        };
        if (kind < 0) return;
        if (!State.TryGetValue(actor, out var state)) State.Add(actor, state = new());
        if (kind == 4) NumActiveForcedMarches += gain ? 1 : -1;
        state.Apply(kind, gain, expires, 2f);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Direction)> Movements(
        ulong actor, Vector3 position, float rotation, DateTime now)
        => State.TryGetValue(actor, out var state)
            ? state.Movements(position with { Y = 0 }, rotation, now, activationLimit: now.AddSeconds(8f))
            : [];

    internal static (Vector3 Position, float Direction, bool Inside)? Project(
        (Vector3 From, Vector3 To, float Direction) movement, Vector3 center, float radius)
    {
        var offset = movement.To - center;
        if (offset.X * offset.X + offset.Z * offset.Z <= radius * radius)
            return (movement.To, movement.Direction, true);
        var direction = movement.To - movement.From;
        var length = MathF.Sqrt(direction.X * direction.X + direction.Z * direction.Z);
        if (length == 0) return null;
        direction /= length;
        offset = movement.From - center;
        var halfB = offset.X * direction.X + offset.Z * direction.Z;
        var halfDSq = halfB * halfB - (offset.X * offset.X + offset.Z * offset.Z) + radius * radius;
        if (halfDSq < 0) return null;
        var distance = -halfB + MathF.Sqrt(halfDSq);
        return distance >= 0 && distance <= length
            ? (movement.From + distance * direction, movement.Direction, false) : null;
    }
}
