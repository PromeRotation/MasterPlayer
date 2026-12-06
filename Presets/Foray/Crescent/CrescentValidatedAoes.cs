using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// CE204 and CE209 share this exact source contract. Familiar's unconditional
// replacement and permanent sequence deduplication deliberately stay separate.
internal sealed class CrescentValidatedAoes
{
    internal List<(uint Action, ulong Actor, SuperiorFlightAoe Aoe)> Pending { get; } = [];
    private readonly List<(uint Action, ulong Actor, DateTime Activation, DateTime Expires)> resolved = [];
    private readonly Dictionary<(uint Sequence, uint Action, ulong Actor), DateTime> seen = [];
    private readonly Dictionary<SuperiorFlightAoe, SuperiorFlightAoe> display = [];
    internal int NumCasts { get; private set; }

    internal void Start(uint action, ulong actor, GeometryTemplate shape, Vector3 origin, float rotation,
        DateTime activation, bool effectSeen, DateTime now)
    {
        Prune(now);
        if (effectSeen || activation <= now || resolved.Any(r => r.Action == action && r.Actor == actor
            && Math.Abs((r.Activation - activation).TotalSeconds) <= 1d)) return;
        var aoe = new SuperiorFlightAoe(shape, origin with { Y = 0 }, rotation, activation);
        var index = Pending.FindIndex(p => p.Action == action && p.Actor == actor
            && Math.Abs((p.Aoe.Activation - activation).TotalSeconds) <= .75d);
        if (index >= 0) Pending[index] = (action, actor, aoe);
        else Pending.Add((action, actor, aoe));
        Pending.Sort((a, b) => a.Aoe.Activation.CompareTo(b.Aoe.Activation));
    }

    internal void Finish(uint action, ulong actor, DateTime activation, bool effectSeen, DateTime now)
    {
        var best = double.MaxValue;
        var index = -1;
        for (var i = 0; i < Pending.Count; ++i)
        {
            var p = Pending[i];
            var delta = Math.Abs((p.Aoe.Activation - activation).TotalSeconds);
            if (p.Action == action && p.Actor == actor && delta <= .75d && delta < best)
            {
                best = delta;
                index = i;
            }
        }
        if (index >= 0) Pending.RemoveAt(index);
        if (effectSeen || activation <= now.AddSeconds(.5d)) Remember(action, actor, activation, now);
    }

    internal void Effect(uint action, ulong actor, uint sequence, DateTime now)
    {
        Prune(now);
        var key = (sequence, action, actor);
        if (sequence != 0)
        {
            if (seen.TryGetValue(key, out var until) && now <= until) return;
            seen[key] = now.AddSeconds(2d);
        }
        ++NumCasts;
        var index = Pending.FindIndex(p => p.Action == action && p.Actor == actor
            && p.Aoe.Activation <= now.AddSeconds(.5d));
        var activation = index < 0 ? now : Pending[index].Aoe.Activation;
        if (index >= 0) Pending.RemoveAt(index);
        Remember(action, actor, activation, now);
    }

    private void Remember(uint action, ulong actor, DateTime activation, DateTime now)
    {
        resolved.RemoveAll(r => r.Action == action && r.Actor == actor
            && Math.Abs((r.Activation - activation).TotalSeconds) <= .75d);
        resolved.Add((action, actor, activation, now.AddSeconds(1d)));
    }

    internal void Prune(DateTime now)
    {
        Pending.RemoveAll(p => now > p.Aoe.Activation.AddSeconds(2d));
        resolved.RemoveAll(r => now > r.Expires);
        foreach (var key in seen.Where(p => now > p.Value).Select(p => p.Key).ToArray()) seen.Remove(key);
    }

    internal void RemoveActor(ulong actor)
    {
        Pending.RemoveAll(p => p.Actor == actor);
        resolved.RemoveAll(p => p.Actor == actor);
        foreach (var key in seen.Keys.Where(p => p.Actor == actor).ToArray()) seen.Remove(key);
    }

    internal IEnumerable<SuperiorFlightAoe> Visible(DateTime now, double riskWindow)
    {
        Prune(now);
        var deadline = Pending.Count != 0 && !double.IsPositiveInfinity(riskWindow)
            ? Pending[0].Aoe.Activation.AddSeconds(riskWindow) : DateTime.MaxValue;
        foreach (var p in Pending)
        {
            if (!display.TryGetValue(p.Aoe, out var view))
                display.Add(p.Aoe, view = new(p.Aoe.Shape, p.Aoe.Origin, p.Aoe.Rotation, p.Aoe.Activation));
            view.Risky = p.Aoe.Activation <= deadline;
            view.Danger = !double.IsPositiveInfinity(riskWindow) && view.Risky;
            yield return view;
        }
        foreach (var old in display.Keys.Where(a => !Pending.Any(p => ReferenceEquals(p.Aoe, a))).ToArray()) display.Remove(old);
    }
}
