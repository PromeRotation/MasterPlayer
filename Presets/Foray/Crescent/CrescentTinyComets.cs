namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentTinyComets
{
    private readonly Dictionary<ulong, (BozjaActor Actor, int Tethers, ushort? Index)> comets = [];
    private readonly HashSet<(ulong First, ulong Second)> links = [];
    internal int Maximum => comets.Values.Select(c => c.Tethers).DefaultIfEmpty().Max();
    internal IEnumerable<BozjaActor> Focus => Maximum > 0
        ? comets.Values.Where(c => c.Tethers == Maximum).Select(c => c.Actor) : [];
    internal IEnumerable<BozjaActor> PotentialFocus => Maximum > 0
        ? comets.Values.Where(c => c.Tethers == Maximum && c.Index is { } index && index < 200 && (index & 1) == 0)
            .Select(c => c.Actor).Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.IsEnemy == true) : [];

    internal void Created(BozjaActor actor)
    {
        if (actor.Actor.Oid != 0x4C74) return;
        if (comets.Count == 0) links.Clear();
        comets.TryAdd(actor.Actor.Id, (actor, 0, actor.Actor.ObjectIndex));
    }

    internal void Tether(BozjaActor actor, uint tether, ulong target, bool remove)
    {
        if (tether != 422) return;
        var id = actor.Actor.Id;
        var key = id < target ? (id, target) : (target, id);
        var cometId = comets.ContainsKey(id) ? id : target;
        if (remove)
        {
            if (links.Remove(key) && comets.TryGetValue(cometId, out var old))
                comets[cometId] = (old.Actor, Math.Max(0, old.Tethers - 1), old.Index);
        }
        else if (comets.TryGetValue(cometId, out var old) && links.Add(key))
            comets[cometId] = (old.Actor, old.Tethers + 1, old.Index);
    }

    internal void Removed(ulong id)
    {
        links.RemoveWhere(link =>
        {
            if (link.First != id && link.Second != id) return false;
            var other = link.First == id ? link.Second : link.First;
            if (comets.TryGetValue(other, out var comet)) comets[other] = (comet.Actor, Math.Max(0, comet.Tethers - 1), comet.Index);
            return true;
        });
        comets.Remove(id);
        if (comets.Count == 0) links.Clear();
    }
}
