using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentVenomSpread
{
    private readonly List<(ulong Actor, Vector3 Origin, DateTime Activation, int Pulse)> spreads = [];
    private readonly Dictionary<ulong, SuperiorFlightAoe> views = [];

    internal void Start(BozjaActor actor, DateTime activation)
    {
        if (actor.Cast!.ActionId != 0xB870 || actor.Cast.EffectSeen) return;
        spreads.RemoveAll(s => s.Actor == actor.Actor.Id);
        spreads.Add((actor.Actor.Id, actor.Actor.Position with { Y = 0 }, activation, 0));
    }

    internal void Effect(BozjaActor actor, uint action, DateTime now)
    {
        if (action != 0xB871) return;
        var index = spreads.FindIndex(s => s.Actor == actor.Actor.Id);
        if (index < 0)
            spreads.Add((actor.Actor.Id, actor.Actor.Position with { Y = 0 }, now.AddSeconds(1.07d), 1));
        else
        {
            var old = spreads[index];
            if (++old.Pulse >= 8) spreads.RemoveAt(index);
            else spreads[index] = old with { Activation = now.AddSeconds(1.07d) };
        }
    }

    internal void Prune(DateTime now)
    {
        spreads.RemoveAll(s => now > s.Activation.AddSeconds(2d));
        foreach (var id in views.Keys.Where(id => !spreads.Any(s => s.Actor == id)).ToArray()) views.Remove(id);
    }

    internal IEnumerable<SuperiorFlightAoe> Visible(DateTime now)
    {
        Prune(now);
        foreach (var s in spreads)
        {
            var shape = new CircleTemplate(5 + 2.5f * s.Pulse);
            if (!views.TryGetValue(s.Actor, out var view) || view.Shape != shape
                || view.Origin != s.Origin || view.Activation != s.Activation)
                views[s.Actor] = view = new(shape, s.Origin, 0, s.Activation);
            yield return view;
        }
    }

    internal IEnumerable<BozjaZone> FinalNavigation(string component)
    {
        foreach (var s in spreads)
            if (s.Pulse < 7)
                yield return new("crescent/venom-final/" + s.Actor, component,
                    s.Activation.AddSeconds((7 - s.Pulse) * 1.07d), new CircleTemplate(22.5f), s.Origin, 0);
    }
}
