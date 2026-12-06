using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class MateusSphere
{
    internal List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> Baits { get; } = [];
    internal List<(BozjaActor Actor, uint Tether)> Tethers { get; } = [];
    internal List<(BozjaActor Actor, DateTime Activation)> Delays { get; } = [];

    internal void Tether(BozjaActor source, uint id, BozjaActor? target, bool sourceInLivingParty, DateTime now, bool remove)
    {
        if (source.Actor.Oid != 0x1FA6 || id != 8 || target == null) return;
        var player = sourceInLivingParty ? source : target;
        var enemy = sourceInLivingParty ? target : source;
        if (remove)
        {
            Baits.RemoveAll(b => ReferenceEquals(b.Source, enemy) && ReferenceEquals(b.Target, player));
            Tethers.Remove((target, id));
        }
        else
        {
            var index = Delays.FindIndex(d => ReferenceEquals(d.Actor, player));
            if (index < 0)
            {
                index = Delays.Count;
                Delays.Add((player, now));
            }
            Baits.Add((enemy, player, Delays[index].Activation));
            Tethers.Add((player, id));
        }
    }

    internal void Update(DateTime now) => Delays.RemoveAll(d => d.Activation.AddSeconds(1d) <= now);

    internal IEnumerable<(BozjaActor Source, BozjaActor Target, DateTime Activation)> Active
        => Baits.Where(b => !b.Source.Actor.Dead);

    internal bool Kite(BozjaActor viewer) => Baits.Count != 0 && Tethers.Contains((viewer, 8));

    internal IEnumerable<BozjaZone> Navigation(BozjaActor viewer)
    {
        var index = 0;
        foreach (var bait in Active)
        {
            if (ReferenceEquals(bait.Target, viewer))
                yield return new($"mateus/sphere/{index}", "BlizzardSphere", bait.Activation, new CircleTemplate(10),
                    bait.Source.Actor.Position, 0);
            ++index;
        }
    }

    internal IEnumerable<(BozjaActor Source, BozjaActor Target, DateTime Activation)> Lines(BozjaActor viewer)
        => Tethers.Contains((viewer, 8)) && Active.Any(b => ReferenceEquals(b.Target, viewer))
            ? Baits.Where(b => ReferenceEquals(b.Target, viewer)) : [];

    internal BozjaActor? Highlight(BozjaActor viewer)
        => Tethers.Contains((viewer, 8)) ? Active.FirstOrDefault(b => ReferenceEquals(b.Target, viewer)).Source : null;

    internal void Clear()
    {
        Baits.Clear();
        Tethers.Clear();
        Delays.Clear();
    }
}
