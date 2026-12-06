using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentOppositeSlashes
{
    private sealed class Sequence(uint action, uint secondAction, ulong actor, SuperiorFlightAoe first, SuperiorFlightAoe second)
    {
        internal readonly uint Action = action;
        internal readonly uint SecondAction = secondAction;
        internal readonly ulong Actor = actor;
        internal readonly SuperiorFlightAoe First = first;
        internal readonly SuperiorFlightAoe Second = second;
        internal bool FirstResolved;
    }

    private readonly List<Sequence> sequences = [];
    private readonly Dictionary<(uint Sequence, uint Action, ulong Actor), DateTime> seen = [];
    internal int NumCasts { get; private set; }

    internal void Start(BozjaActor actor, DateTime activation, DateTime now,
        uint secondAction, GeometryTemplate firstShape, GeometryTemplate secondShape, double delay)
    {
        var cast = actor.Cast!;
        if (cast.EffectSeen || activation <= now || sequences.Any(s => s.Actor == actor.Actor.Id
            && s.Action == cast.ActionId && Math.Abs((s.First.Activation - activation).TotalSeconds) <= .75d)) return;
        var rotation = cast.Rotation ?? 0;
        sequences.Add(new(cast.ActionId, secondAction, actor.Actor.Id,
            new(firstShape, actor.Actor.Position with { Y = 0 }, rotation, activation),
            new(secondShape, actor.Actor.Position with { Y = 0 }, rotation + 180f * (MathF.PI / 180f), activation.AddSeconds(delay))));
    }

    internal void Effect(uint action, ulong actor, uint globalSequence, DateTime now)
    {
        Prune(now);
        var key = (globalSequence, action, actor);
        if (globalSequence != 0)
        {
            if (seen.TryGetValue(key, out var until) && now <= until) return;
            seen[key] = now.AddSeconds(2d);
        }
        var first = sequences.FindIndex(s => s.Actor == actor && s.Action == action && !s.FirstResolved
            && s.First.Activation <= now.AddSeconds(.5d));
        var second = sequences.FindIndex(s => s.Actor == actor && s.SecondAction == action
            && s.Second.Activation <= now.AddSeconds(.5d));
        if (first >= 0) sequences[first].FirstResolved = true;
        else if (second >= 0) sequences.RemoveAt(second);
        else return;
        ++NumCasts;
    }

    internal void Prune(DateTime now)
    {
        foreach (var s in sequences)
            if (!s.FirstResolved && now > s.First.Activation.AddSeconds(.5d)) s.FirstResolved = true;
        sequences.RemoveAll(s => now > s.Second.Activation.AddSeconds(2d));
        foreach (var key in seen.Where(p => now > p.Value).Select(p => p.Key).ToArray()) seen.Remove(key);
    }

    internal void RemoveActor(ulong actor)
    {
        sequences.RemoveAll(s => s.Actor == actor);
        foreach (var key in seen.Keys.Where(p => p.Actor == actor).ToArray()) seen.Remove(key);
    }

    internal IEnumerable<SuperiorFlightAoe> Visible(DateTime now)
    {
        Prune(now);
        var s = sequences.OrderBy(s => s.FirstResolved ? s.Second.Activation : s.First.Activation).FirstOrDefault();
        return s == null ? [] : [s.FirstResolved ? s.Second : s.First];
    }
}
