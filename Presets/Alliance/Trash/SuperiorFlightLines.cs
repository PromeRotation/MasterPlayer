using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Marker Effects retain both original actors. Resolve uses current target ID;
// the sole-line retarget fallback is distinct from a multi-line FIFO.
internal sealed class SuperiorFlightLines(BozjaRule rule)
{
    internal List<BozjaCast> Lines { get; } = [];
    internal int NumCasts { get; private set; }
    private long serial;

    internal void Effect(uint action, BozjaActor source, ulong targetId, BozjaActor? target, DateTime now)
    {
        if (action == 20406)
        {
            if (target != null)
                Lines.Add(new(++serial, rule, source, default, 0, now.AddSeconds(5.3d)) { Target = target });
            return;
        }
        if (action != 20405) return;
        if (Lines.Count == 1 && Lines[0].Target!.Actor.Id != targetId && target != null) Lines[0].Target = target;
        var index = Lines.FindIndex(b => b.Target!.Actor.Id == targetId);
        if (index < 0) return;
        Lines.RemoveAt(index);
        ++NumCasts;
    }

    internal BozjaCast[] Active() => Lines.Where(b => !b.Source.Actor.Dead).ToArray();

    internal static BozjaCast View(BozjaCast bait, bool navigation = false)
    {
        var delta = bait.Target!.Actor.Position - bait.Source.Actor.Position;
        var rotation = !navigation && ReferenceEquals(bait.Source, bait.Target)
            ? bait.Source.Actor.Rotation : MathF.Atan2(delta.X, delta.Z);
        return bait with { Origin = bait.Source.Actor.Position, Rotation = rotation };
    }

    internal IEnumerable<BozjaHint> Hints(BozjaActor viewer)
    {
        var active = Active();
        if (active.Length == 0) yield break;
        var id = viewer.Actor.Id;
        // Text and background compare IDs; navigation compares original refs.
        var own = active.Any(b => b.Target!.Actor.Id == id);
        var insideOther = active.Any(b => b.Target!.Actor.Id != id && View(b).Contains(viewer.Actor.Position));
        yield return new("Stack!", !own && !insideOther);
        if (own && insideOther) yield return new("GTFO from other stacks!", true);
    }

    internal bool SafeBackground(BozjaCast line, BozjaActor viewer)
    {
        var id = viewer.Actor.Id;
        var own = Active().Any(b => b.Target!.Actor.Id == id);
        return own ? line.Target!.Actor.Id == id : line.Target!.Actor.Id != id;
    }

    internal IEnumerable<BozjaZone> Navigation(BozjaActor viewer, IEnumerable<BozjaActor> members)
    {
        var active = Active();
        var own = active.Any(b => ReferenceEquals(b.Target, viewer));
        var join = new List<BozjaCast>();
        foreach (var bait in active)
        {
            var view = View(bait, navigation: true);
            if (!ReferenceEquals(bait.Target, viewer))
            {
                if (own)
                    yield return new($"superior/line/{bait.Generation}/avoid", rule.Component, bait.Activation,
                        RayRectangleTemplate.Symmetric(28, 80), view.Origin, view.Rotation);
                else join.Add(view);
            }
            else
            {
                var buddies = members.Where(a => !a.Actor.Dead && !ReferenceEquals(a, viewer)
                    && !Lines.Any(b => ReferenceEquals(b.Target, a))).Select(a => a.Actor.Position).ToArray();
                if (buddies.Length > 0)
                    yield return new($"superior/line/{bait.Generation}/buddy", rule.Component, bait.Activation,
                        null, default, 0, buddies, JoinRadius: 2);
            }
        }
        if (join.Count > 0)
            yield return new("superior/line/join", rule.Component, active[0].Activation,
                new BozjaSeekerStackTemplate(join.ToArray()), default, 0);
    }

    internal BozjaDamage? Damage()
    {
        var active = Active();
        return active.Length == 0 ? null : new(ulong.MaxValue, active.Min(b => b.Activation), "Shared");
    }

    internal void Clear()
    {
        Lines.Clear();
        NumCasts = 0;
        serial = 0;
    }
}
