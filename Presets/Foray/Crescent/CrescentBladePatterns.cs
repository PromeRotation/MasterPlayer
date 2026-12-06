using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentBladePatterns
{
    internal List<(uint Action, ulong Actor, SuperiorFlightAoe Aoe)> Pending { get; } = [];
    private readonly List<(uint Action, ulong Actor, DateTime Activation, DateTime Expires)> resolved = [];
    private readonly HashSet<uint> seenSequences = [];
    private readonly Dictionary<SuperiorFlightAoe, SuperiorFlightAoe> display = [];
    internal int NumCasts { get; private set; }
    internal static GeometryTemplate? ShapeFor(uint action) => action switch
    {
        47534 or 47537 => circle,
        47535 => cross8,
        47538 => cross10,
        47540 => aero,
        47543 => impact,
        _ => null,
    };
    private static readonly GeometryTemplate circle = new CircleTemplate(12);
    private static readonly GeometryTemplate cross8 = new DungeonCrossTemplate(60, 4);
    private static readonly GeometryTemplate cross10 = new DungeonCrossTemplate(60, 5);
    private static readonly GeometryTemplate aero = RayRectangleTemplate.Symmetric(6, 70);
    private static readonly GeometryTemplate impact = new CircleTemplate(25);

    internal void Start(BozjaActor actor, DateTime activation, DateTime now)
    {
        var cast = actor.Cast!;
        var shape = ShapeFor(cast.ActionId);
        if (shape == null) return;
        Prune(now);
        if (cast.EffectSeen || activation <= now || resolved.Any(r => r.Actor == actor.Actor.Id && r.Action == cast.ActionId
            && Math.Abs((r.Activation - activation).TotalSeconds) <= 1d)) return;
        Pending.RemoveAll(p => p.Actor == actor.Actor.Id && p.Action == cast.ActionId);
        Pending.Add((cast.ActionId, actor.Actor.Id, new(shape, cast.Location with { Y = 0 }, cast.Rotation ?? 0, activation)));
        Pending.Sort((a, b) => a.Aoe.Activation.CompareTo(b.Aoe.Activation));
    }

    internal void Finish(uint action, ulong actor, DateTime activation, bool effectSeen, DateTime now)
    {
        Pending.RemoveAll(p => p.Actor == actor && p.Action == action);
        if (effectSeen || activation <= now.AddSeconds(.5d)) Remember(action, actor, activation, now);
    }

    internal void Effect(uint action, ulong actor, uint sequence, DateTime now)
    {
        if (sequence != 0 && !seenSequences.Add(sequence)) return;
        ++NumCasts;
        DateTime? activation = null;
        for (var i = Pending.Count - 1; i >= 0; --i)
        {
            var p = Pending[i];
            if (p.Action != action || p.Actor != actor || p.Aoe.Activation > now.AddSeconds(.5d)) continue;
            if (activation == null || p.Aoe.Activation < activation) activation = p.Aoe.Activation;
            Pending.RemoveAt(i);
        }
        Remember(action, actor, activation ?? now, now);
    }

    private void Remember(uint action, ulong actor, DateTime activation, DateTime now)
    {
        resolved.RemoveAll(p => p.Actor == actor && p.Action == action);
        resolved.Add((action, actor, activation, now.AddSeconds(1d)));
    }

    internal void Prune(DateTime now)
    {
        Pending.RemoveAll(p => now > p.Aoe.Activation.AddSeconds(2d));
        resolved.RemoveAll(p => now > p.Expires);
    }

    internal void RemoveActor(ulong actor)
    {
        Pending.RemoveAll(p => p.Actor == actor);
        resolved.RemoveAll(p => p.Actor == actor);
    }

    internal IEnumerable<SuperiorFlightAoe> Visible(DateTime now)
    {
        Prune(now);
        if (Pending.Count == 0) yield break;
        var first = Pending[0];
        var isImpact = first.Action == 47543;
        var deadline = first.Aoe.Activation.AddSeconds(isImpact ? 8d : first.Action == 47540 ? 2.5d : .5d);
        var count = 0;
        foreach (var p in Pending)
        {
            if (isImpact && (p.Action != 47543 || p.Aoe.Activation > deadline || count == 4)) continue;
            if (!isImpact && p.Aoe.Activation > deadline) break;
            if (!display.TryGetValue(p.Aoe, out var view))
                display.Add(p.Aoe, view = new(p.Aoe.Shape, p.Aoe.Origin, p.Aoe.Rotation, p.Aoe.Activation));
            view.Risky = !isImpact || count < 2;
            view.Danger = view.Risky;
            ++count;
            yield return view;
        }
        foreach (var old in display.Keys.Where(a => !Pending.Any(p => ReferenceEquals(p.Aoe, a))).ToArray()) display.Remove(old);
    }
}
