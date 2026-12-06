using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentTinyPairs
{
    internal sealed class Entry((ulong First, ulong Second) key, bool holy, Vector3 origin, float distance, DateTime activation)
    {
        internal readonly (ulong First, ulong Second) Key = key;
        internal readonly bool Holy = holy;
        internal readonly Vector3 Origin = origin;
        internal readonly float Distance = distance;
        internal DateTime Activation = activation;
        internal ulong ActorId;
        internal DateTime ClearAt;
    }

    private readonly List<Entry> entries = [];
    private readonly List<Entry> pending = [];
    private readonly HashSet<(ulong First, ulong Second)> pairs = [];
    private readonly HashSet<uint> seen = [];
    internal IEnumerable<Entry> Upcoming(DateTime now, int count)
    {
        Prune(now);
        return entries.Where(e => e.ClearAt == default).OrderBy(e => e.Activation)
            .ThenBy(e => e.Distance).ThenBy(e => e.Key.First).Take(count).ToArray();
    }

    internal IEnumerable<Entry> Retained(DateTime now)
    {
        Prune(now);
        return entries.Where(e => !e.Holy && e.ClearAt != default).ToArray();
    }

    internal Entry? Holy(DateTime now)
    {
        var values = Upcoming(now, 4).Where(e => e.Holy).ToArray();
        return values.FirstOrDefault(e => e.Activation > now.AddSeconds(-.5d)) ?? values.FirstOrDefault();
    }

    internal void Tether(BozjaActor source, uint tether, ulong targetId, IReadOnlyDictionary<ulong, BozjaActor> actors)
    {
        if (tether != 415 || !actors.TryGetValue(targetId, out var target)) return;
        var oid = source.Actor.Oid;
        if (oid != target.Actor.Oid || oid is not (0x4C70 or 0x4C72)) return;
        var id = source.Actor.Id;
        var key = id < targetId ? (id, targetId) : (targetId, id);
        if (!pairs.Add(key)) return;
        var from = source.Actor.Position with { Y = 0 };
        var to = target.Actor.Position with { Y = 0 };
        pending.Add(new(key, oid == 0x4C72, from + .5f * (to - from), Vector3.Distance(from, to), default));
    }

    internal void Start(BozjaActor caster, DateTime activation)
    {
        var action = caster.Cast!.ActionId;
        if (action == 50762)
        {
            entries.Clear(); pending.Clear(); pairs.Clear(); seen.Clear();
            return;
        }
        if (action is not (48311 or 48312)) return;
        var holy = action == 48312;
        Entry? nearest = null;
        var best = float.MaxValue;
        foreach (var entry in entries)
        {
            if (entry.Holy != holy || entry.ClearAt != default
                || !Near(entry.Origin, caster.Actor.Position)) continue;
            var d = HorizontalDistanceSquared(entry.Origin, caster.Actor.Position);
            if (d < best) { best = d; nearest = entry; }
        }
        if (nearest == null) return;
        nearest.Activation = activation;
        nearest.ActorId = caster.Actor.Id;
    }

    internal void Effect(BozjaActor caster, uint action, uint sequence, DateTime now)
    {
        if (action is not (48311 or 48312) || sequence != 0 && !seen.Add(sequence)) return;
        var holy = action == 48312;
        for (var i = entries.Count - 1; i >= 0; --i)
        {
            var e = entries[i];
            if (e.Holy != holy || e.ClearAt != default || e.ActorId != caster.Actor.Id
                && !Near(e.Origin, caster.Actor.Position)) continue;
            if (!holy) e.ClearAt = now.AddSeconds(.9d);
            else { pairs.Remove(e.Key); entries.RemoveAt(i); }
        }
    }

    internal void Removed(ulong id)
    {
        for (var i = entries.Count - 1; i >= 0; --i)
        {
            var e = entries[i];
            if (e.Key.First != id && e.Key.Second != id || !e.Holy && e.ClearAt != default) continue;
            pairs.Remove(e.Key);
            entries.RemoveAt(i);
        }
        // Source deliberately leaves not-yet-built pending pairs untouched.
    }

    internal void Update(DateTime now)
    {
        Prune(now);
        pending.Sort((a, b) =>
        {
            var c = a.Distance.CompareTo(b.Distance);
            return c != 0 ? c : a.Key.First.CompareTo(b.Key.First);
        });
        var order = entries.Count;
        foreach (var entry in pending)
        {
            entry.Activation = now.AddSeconds(10d + 3d * order++);
            entries.Add(entry);
        }
        pending.Clear();
    }

    private void Prune(DateTime now)
    {
        for (var i = entries.Count - 1; i >= 0; --i)
        {
            var e = entries[i];
            if (e.ClearAt != default ? now >= e.ClearAt : now > e.Activation.AddSeconds(10d))
            {
                pairs.Remove(e.Key);
                entries.RemoveAt(i);
            }
        }
    }

    private static float HorizontalDistanceSquared(Vector3 a, Vector3 b)
        => (a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z);
    private static bool Near(Vector3 a, Vector3 b)
        => MathF.Abs(a.X - b.X) <= 1.5f && MathF.Abs(a.Z - b.Z) <= 1.5f;
}
