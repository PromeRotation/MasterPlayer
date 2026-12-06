using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NaldthalDeepestPit
{
    internal bool Real { get; private set; }
    internal List<BozjaActor> Targets { get; } = [];
    internal List<(ulong Source, SuperiorFlightAoe Aoe)> Entries { get; } = [];
    internal bool Active => Entries.Count != 0;
    private static readonly CircleTemplate shape = new(6);

    internal void Icon(BozjaActor actor, uint icon)
    {
        if (icon == 340) Targets.Add(actor);
    }

    internal void Start(ulong source, uint action, Vector3 location, DateTime activation)
    {
        switch (action)
        {
            case 29610:
            case 29642:
            case 29644:
                Real = true;
                break;
            case 29639:
            case 29640:
                Entries.Add((source, new(shape, location with { Y = 0 }, 0, activation)));
                break;
        }
    }

    internal void Finish(ulong source, uint action)
    {
        if (action is not (29639 or 29640)) return;
        var index = Entries.FindIndex(e => e.Source == source);
        if (index >= 0) Entries.RemoveAt(index);
        if (Entries.Count == 0) Targets.Clear();
    }

    internal bool IsDanger(BozjaActor player) => Real && Targets.Contains(player);

    internal void Clear()
    {
        Real = false;
        Targets.Clear();
        Entries.Clear();
    }
}
