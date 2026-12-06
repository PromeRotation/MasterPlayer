using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentMovingBlades
{
    private readonly HashSet<ulong> resolved = [];
    private readonly Dictionary<ulong, DateTime> helpers = [];
    private readonly Dictionary<BozjaActor, Vector3> previous = [];
    internal void Reset()
    {
        resolved.Clear();
        helpers.Clear();
    }
    internal void BeginFrame(IEnumerable<BozjaActor> actors)
    {
        previous.Clear();
        foreach (var actor in actors) previous[actor] = actor.Actor.Position;
    }

    internal Vector3 Movement(BozjaActor actor) => previous.TryGetValue(actor, out var point)
        ? (actor.Actor.Position - point) with { Y = 0 } : default;

    internal void Effect(BozjaActor actor, uint action, DateTime now)
    {
        if (actor.Actor.Oid == 0x4BDA && action is 47531 or 47534 or 47535 or 47537 or 47538 or 47539 or 47540)
        {
            resolved.Add(actor.Actor.Id);
            return;
        }
        if (actor.Actor.Oid == 0x233C && action is 47531 or 47539) helpers[actor.Actor.Id] = now;
    }

    internal void RemoveActor(ulong actor)
    {
        resolved.Remove(actor);
        helpers.Remove(actor);
    }

    internal BozjaActor[] Live(IReadOnlyList<BozjaActor> blades, IReadOnlyDictionary<ulong, BozjaActor> actors, DateTime now)
    {
        foreach (var id in helpers.Where(p => (now - p.Value).TotalSeconds > 2d).Select(p => p.Key).ToArray()) helpers.Remove(id);
        var seen = new HashSet<ulong>();
        var result = new List<BozjaActor>();
        foreach (var blade in blades)
            if (!blade.Destroyed && !blade.Actor.Dead && !resolved.Contains(blade.Actor.Id) && seen.Add(blade.Actor.Id))
                result.Add(blade);
        foreach (var id in helpers.Keys)
            if (actors.GetValueOrDefault(id) is { Destroyed: false, Actor.Dead: false } helper && seen.Add(id))
                result.Add(helper);
        return result.ToArray();
    }
}
