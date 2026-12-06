namespace MasterPlayer.Mechanics.Bozja;

// Assignment belongs to the event's current alliance slot, and keeps the
// original boss reference across roster changes and actor replacement.
internal sealed class SuperiorFlightShield
{
    internal BozjaActor?[] AssignedBoss { get; } = new BozjaActor?[24];

    internal bool Tether(int slot, uint tether, BozjaActor? target)
    {
        if (slot is < 0 or >= 24 || tether != 7) return false;
        AssignedBoss[slot] = target;
        return true;
    }

    internal bool Status(int slot, uint status, bool gained, BozjaActor primary, BozjaActor? beta, BozjaActor? chi)
    {
        if (slot is < 0 or >= 24 || status is not (2288 or 2289 or 2290)) return false;
        if (!gained)
        {
            AssignedBoss[slot] = null;
            return true;
        }
        var boss = status switch { 2288 => primary, 2289 => beta, _ => chi };
        if (boss != null) AssignedBoss[slot] = boss;
        return true;
    }

    internal bool WrongBoss(int slot, BozjaActor? target)
        => slot is >= 0 and < 24 && AssignedBoss[slot] is { } assigned && target != null
            && !ReferenceEquals(target, assigned) && target.Actor.Oid is 0x2E10 or 0x2E11 or 0x2E12;

    // Null preserves the caller's incoming priority, including the assigned
    // boss. Invincible is a selection priority, never a forbidden attack.
    internal int? Priority(int slot, BozjaActor target)
        => slot is >= 0 and < 24 && AssignedBoss[slot] is { } assigned && !ReferenceEquals(target, assigned) ? -2 : null;

    internal void Clear() => Array.Clear(AssignedBoss);
}
