using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private readonly Dictionary<BozjaRule, int> finishedStacks = [];

    internal int FinishedStacks(BozjaRule rule) => finishedStacks.GetValueOrDefault(rule);

    private int StackMaximum(BozjaRule rule)
        => IsAegis ? 8 : IsCompound ? 24 : rule.MaxStackSize;

    internal void ResetStacks(BozjaRule rule)
    {
        Casts.RemoveAll(c => c.Rule == rule);
        finishedStacks.Remove(rule);
    }

    internal BozjaActor? Hand(BozjaActor viewer)
        => Active && Definition.Rules.Any(r => r.Component == "GraspingRancor")
            ? hands?.FirstOrDefault(a => a.Tether?.TargetId == viewer.Actor.Id) : null;

    private BozjaActor[] Members()
        => Party.Where(p => p.Slot is >= 0 and < 64).Select(p => Actors.GetValueOrDefault(p.EntityId))
            .OfType<BozjaActor>().Where(a => !a.Actor.Dead).ToArray();

    internal BozjaCast[] Stacks(BozjaRule rule)
        => Active ? Casts.Where(c => c.Rule == rule && c.Target is { Actor.Dead: false }).ToArray() : [];

    internal static Vector3 StackCenter(BozjaCast stack) => DungeonEncounter.QuantizedDungeonPosition(stack.Target!.Actor.Position);

    internal IEnumerable<BozjaHint> StackHints(BozjaActor viewer, BozjaRule rule)
    {
        var stacks = Stacks(rule);
        var members = Members();
        var radius = ((CircleTemplate)rule.Shape!).Radius;
        var radiusSquared = radius * radius;
        if (stacks.FirstOrDefault(s => ReferenceEquals(s.Target, viewer)) is { } own)
        {
            var center = StackCenter(own);
            var count = 1 + members.Count(a => !ReferenceEquals(a, viewer)
                && DistanceSquared(a.Actor.Position, center) <= radiusSquared);
            var overlaps = members.Any(a => !ReferenceEquals(a, viewer)
                && Casts.Any(s => s.Rule == rule && ReferenceEquals(s.Target, a))
                && DistanceSquared(a.Actor.Position, center) <= radiusSquared);
            yield return new("Stack!", count < rule.MinStackSize || count > StackMaximum(rule) || overlaps);
        }
        else
        {
            var participating = stacks.Count(s => DistanceSquared(viewer.Actor.Position, StackCenter(s)) <= radiusSquared);
            var unsatisfied = stacks.Any(s => 1 + members.Count(a => !ReferenceEquals(a, s.Target)
                && DistanceSquared(a.Actor.Position, StackCenter(s)) <= radiusSquared) < rule.MinStackSize);
            if (participating > 1 || participating == 0 && unsatisfied) yield return new("Stack!");
            else if (participating == 1) yield return new("Stack!", false);
        }
    }

    internal bool StackSafe(BozjaCast stack, BozjaActor viewer)
        => StackMaximum(stack.Rule) != int.MaxValue ? AegisStackSafe(stack, viewer, StackMaximum(stack.Rule))
            : ReferenceEquals(stack.Target, viewer) || !Casts.Any(s => s.Rule == stack.Rule && ReferenceEquals(s.Target, viewer));

    private IEnumerable<BozjaZone> StackNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (StackMaximum(rule) != int.MaxValue)
        {
            foreach (var zone in AegisStackNavigation(viewer, rule, StackMaximum(rule))) yield return zone;
            yield break;
        }
        var stacks = Stacks(rule);
        var members = Members();
        var radius = ((CircleTemplate)rule.Shape!).Radius;
        if (stacks.Length == 0 || members.Length < 2) yield break;
        foreach (var own in stacks.Where(s => ReferenceEquals(s.Target, viewer)))
        {
            var buddies = members.Where(a => !ReferenceEquals(a, viewer)
                && !stacks.Any(s => ReferenceEquals(s.Target, a))).Select(a => a.Actor.Position).ToArray();
            if (buddies.Length > 0)
                yield return new($"stack/{own.Generation}/buddy", rule.Component, own.Activation,
                    null, default, 0, buddies, JoinRadius: radius * .5f);
        }
        var join = stacks.Where(s => !ReferenceEquals(s.Target, viewer)).Select(StackCenter).ToArray();
        // With unbounded capacity and no forbidden players these are always
        // join candidates. The old bridge turns SDOutsideOfUnion into a goal
        // union; the raw per-stack clocks intentionally collapse to the first.
        if (join.Length > 0)
            yield return new($"stack/{rule.Component}/join", rule.Component, stacks[0].Activation,
                null, default, 0, join, JoinRadius: radius, Goal: true);
    }

    private IEnumerable<BozjaHint> UniformSpreadHints(BozjaActor viewer, IReadOnlyList<BozjaCast> spreads, float radius)
    {
        var rSq = radius * radius;
        foreach (var s in spreads)
        {
            if (!ReferenceEquals(s.Target, viewer)) continue;
            var pos = LindwurmQuantized(viewer.Actor.Position);
            var inDanger = Members().Any(m => !ReferenceEquals(m, viewer)
                && DistanceSquared(m.Actor.Position, pos) <= rSq);
            yield return new("Spread!", inDanger);
            break;
        }
        foreach (var s in spreads)
        {
            if (!ReferenceEquals(s.Target, viewer)
                && DistanceSquared(viewer.Actor.Position, LindwurmQuantized(s.Target!.Actor.Position)) <= rSq)
            {
                yield return new("GTFO from spreads!");
                yield break;
            }
        }
    }

    private IEnumerable<BozjaZone> UniformSpreadNavigation(BozjaActor viewer, string prefix, BozjaRule rule,
        IReadOnlyList<BozjaCast> spreads, float radius)
    {
        var members = Members();
        if (members.Length < 2) yield break;
        var zoneShape = new CircleTemplate(radius + 1f);
        foreach (var s in spreads)
        {
            if (!ReferenceEquals(s.Target, viewer))
            {
                yield return new($"{prefix}/{s.Generation}", rule.Component, s.Activation,
                    zoneShape, LindwurmQuantized(s.Target!.Actor.Position), 0);
            }
            else
            {
                foreach (var m in members)
                {
                    if (spreads.Any(sp => ReferenceEquals(sp.Target, m))) continue;
                    yield return new($"{prefix}/own/{s.Generation}/{m.BirthOrder}", rule.Component, s.Activation,
                        zoneShape, LindwurmQuantized(m.Actor.Position), 0);
                }
            }
        }
    }

    private IEnumerable<BozjaHint> UniformStackHints(BozjaActor viewer, IReadOnlyList<BozjaCast> stacks, float radius, int minSize = 2)
    {
        if (stacks.Count == 0) yield break;
        var rSq = radius * radius;
        var members = Members();
        foreach (var s in stacks)
        {
            if (!ReferenceEquals(s.Target, viewer)) continue;
            var targetPos = LindwurmQuantized(viewer.Actor.Position);
            var numStacked = 1;
            var overlap = false;
            foreach (var m in members)
            {
                if (ReferenceEquals(m, viewer)) continue;
                if (DistanceSquared(m.Actor.Position, targetPos) <= rSq)
                {
                    ++numStacked;
                    if (stacks.Any(o => ReferenceEquals(o.Target, m))) overlap = true;
                }
            }
            yield return new("Stack!", overlap || numStacked < minSize);
            yield break;
        }
        int participating = 0, unsatisfied = 0;
        foreach (var s in stacks)
        {
            var targetPos = LindwurmQuantized(s.Target!.Actor.Position);
            if (DistanceSquared(viewer.Actor.Position, targetPos) <= rSq)
            {
                ++participating;
                continue;
            }
            var inside = 1 + members.Count(p => !ReferenceEquals(p, s.Target)
                && DistanceSquared(p.Actor.Position, targetPos) <= rSq);
            if (inside < minSize) ++unsatisfied;
        }
        if (participating > 1 || participating == 1) yield return new("Stack!", participating > 1);
        else if (unsatisfied > 0) yield return new("Stack!", true);
    }

    private IEnumerable<BozjaZone> UniformStackNavigation(BozjaActor viewer, string prefix, BozjaRule rule,
        IReadOnlyList<BozjaCast> stacks, float radius)
    {
        if (stacks.Count == 0) yield break;
        var members = Members();
        if (members.Length < 2) yield break;
        foreach (var own in stacks.Where(s => ReferenceEquals(s.Target, viewer)))
        {
            var buddies = members.Where(m => !ReferenceEquals(m, viewer)
                && !stacks.Any(s => ReferenceEquals(s.Target, m))).Select(m => m.Actor.Position).ToArray();
            if (buddies.Length != 0)
                yield return new($"{prefix}/own/{own.Generation}", rule.Component, own.Activation,
                    null, default, 0, buddies, JoinRadius: radius * .5f);
        }
        var join = stacks.Where(s => !ReferenceEquals(s.Target, viewer))
            .Select(s => LindwurmQuantized(s.Target!.Actor.Position)).ToArray();
        if (join.Length != 0)
            yield return new($"{prefix}/join", rule.Component, stacks[0].Activation,
                null, default, 0, join, JoinRadius: radius, Goal: join.Length > 1);
    }
}
