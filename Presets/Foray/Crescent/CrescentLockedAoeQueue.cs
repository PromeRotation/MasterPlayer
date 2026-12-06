using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Mirror and RockSlide both retain insertion order, expose a strict prefix,
// and consume the first caster ID across their watched actions.
internal sealed class CrescentLockedAoeQueue(double window, bool highlightFirst = false)
{
    private readonly List<(ulong ActorId, SuperiorFlightAoe Aoe)> pending = [];
    internal IReadOnlyList<(ulong ActorId, SuperiorFlightAoe Aoe)> Pending => pending;
    internal IEnumerable<SuperiorFlightAoe> Visible
    {
        get
        {
            if (pending.Count == 0) return [];
            if (double.IsPositiveInfinity(window)) return pending.Select(p => p.Aoe);
            var first = pending[0].Aoe;
            var deadline = first.Activation.AddSeconds(window);
            var count = 0;
            while (count < pending.Count && pending[count].Aoe.Activation < deadline) ++count;
            if (highlightFirst && count > 1 && pending[count - 1].Aoe.Activation > first.Activation.AddSeconds(1d))
                first.Danger = true;
            return pending.Take(count).Select(p => p.Aoe);
        }
    }

    internal void Add(ulong actorId, GeometryTemplate shape, Vector3 origin, float rotation, DateTime activation)
        => pending.Add((actorId, new(shape, origin with { Y = 0 }, rotation, activation)));

    internal void SortByActivation()
    {
        var values = pending.ToArray();
        BozjaEncounter.SortActivations(values, 0, values.Length - 1, p => p.Aoe.Activation);
        pending.Clear();
        pending.AddRange(values);
    }

    internal void Finish(ulong actorId)
    {
        var index = pending.FindIndex(p => p.ActorId == actorId);
        if (index >= 0) pending.RemoveAt(index);
    }
}
