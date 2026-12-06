using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NaldthalFarFlungFire
{
    internal bool Real { get; private set; }
    internal BozjaActor? Source { get; private set; }
    internal ulong TargetId { get; private set; }
    internal NaldthalChargeRole[] Roles { get; } = new NaldthalChargeRole[64];
    internal int NumCasts { get; private set; }

    internal void Start(uint action, IReadOnlyList<(int Slot, BozjaActor Actor)> members)
    {
        if (action is not (29611 or 29643 or 29723)) return;
        Real = true;
        Initialize(members);
    }

    internal void Effect(BozjaActor source, uint action, ulong mainTarget, IReadOnlyList<(int Slot, BozjaActor Actor)> members)
    {
        if (action == 29612)
        {
            Source = source;
            TargetId = mainTarget;
            Initialize(members);
        }
        else if (action == 29613)
        {
            ++NumCasts;
            Real = false;
            Source = null;
        }
    }

    private void Initialize(IReadOnlyList<(int Slot, BozjaActor Actor)> members)
    {
        if (!Real || TargetId == 0) return;
        // Raid.WithSlot(true, false, true): current alliance slots, including
        // dead players. Absent slots keep their earlier role until ResetComp.
        foreach (var (slot, actor) in members)
            if (slot is >= 0 and < 24)
                Roles[slot] = actor.Actor.Id == TargetId ? NaldthalChargeRole.Target : NaldthalChargeRole.Share;
    }

    private IEnumerable<(int Slot, BozjaActor Actor)> Alive(IReadOnlyList<(int Slot, BozjaActor Actor)> members)
        => members.Where(p => p.Slot is >= 0 and < 64 && !p.Actor.Actor.Dead);

    private NaldthalChargeLine Line(BozjaActor target, float halfWidth)
    {
        var origin = Source!.Actor.Position with { Y = 0 };
        var delta = (target.Actor.Position with { Y = 0 }) - origin;
        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        // Preserve the zero normalized vector; converting it to angle zero
        // would invent a south-facing charge and change the source predicate.
        // WDir division multiplies both coordinates by a single reciprocal.
        // Vector3 division can round differently at the raw AI boundary.
        var inverse = 1f / length;
        var direction = length > 0f ? new Vector3(delta.X * inverse, 0, delta.Z * inverse) : Vector3.Zero;
        return new(origin, direction, halfWidth);
    }

    internal IEnumerable<NaldthalChargeLine> Lines(IReadOnlyList<(int Slot, BozjaActor Actor)> members)
    {
        if (Source == null) yield break;
        foreach (var (slot, actor) in Alive(members))
            if (Roles[slot] == NaldthalChargeRole.Target) yield return Line(actor, 3);
    }

    internal IEnumerable<NaldthalChargeLine> Visible(int slot, IReadOnlyList<(int Slot, BozjaActor Actor)> members)
        => slot is >= 0 and < 64 && Roles[slot] != NaldthalChargeRole.Ignore ? Lines(members) : [];

    internal IEnumerable<BozjaHint> Hints(int slot, BozjaActor viewer, IReadOnlyList<(int Slot, BozjaActor Actor)> members)
    {
        if (Source == null || slot is < 0 or >= 64 || Roles[slot] != NaldthalChargeRole.Share) yield break;
        var count = Lines(members).Count(l => l.Contains(viewer.Actor.Position));
        if (count == 0) yield return new("Stay inside charge!");
        else if (count > 1) yield return new("Stay in single charge!");
    }

    internal IReadOnlyList<NaldthalChargeLine> Navigation(int slot, BozjaActor viewer, IReadOnlyList<(int Slot, BozjaActor Actor)> members)
    {
        if (Source == null || slot is < 0 or >= 64) return [];
        if (Roles[slot] == NaldthalChargeRole.Share) return Lines(members).ToArray();
        if (Roles[slot] != NaldthalChargeRole.Target) return [];
        BozjaActor? closest = null;
        var closestDistance = float.MaxValue;
        foreach (var (otherSlot, actor) in Alive(members))
        {
            if (Roles[otherSlot] != NaldthalChargeRole.Share) continue;
            var delta = actor.Actor.Position - viewer.Actor.Position;
            var distance = delta.X * delta.X + delta.Z * delta.Z;
            if (distance < closestDistance)
            {
                closest = actor;
                closestDistance = distance;
            }
        }
        return closest == null ? [] : [Line(closest, 1.5f)];
    }

    internal float? NavigationDistance(int slot, BozjaActor viewer, IReadOnlyList<(int Slot, BozjaActor Actor)> members, Vector3 point)
    {
        var lines = Navigation(slot, viewer, members);
        if (lines.Count == 0) return null;
        var inside = 0;
        var minimum = float.MaxValue;
        foreach (var line in lines)
        {
            var distance = line.InvertedDistance(point);
            if (distance >= 0) ++inside;
            var magnitude = Math.Abs(distance);
            if (magnitude < minimum) minimum = magnitude;
        }
        return inside == 1 ? minimum : -minimum;
    }

    internal IEnumerable<BozjaDamage> Damage(IReadOnlyList<(int Slot, BozjaActor Actor)> members)
    {
        foreach (var line in Lines(members))
        {
            ulong mask = 0;
            foreach (var (slot, actor) in Alive(members))
                if (line.Contains(actor.Actor.Position)) mask |= 1UL << slot;
            yield return new(mask, default, "Raidwide");
        }
    }

    internal void Clear()
    {
        Real = false;
        Source = null;
        TargetId = 0;
        NumCasts = 0;
        Array.Clear(Roles);
    }
}
