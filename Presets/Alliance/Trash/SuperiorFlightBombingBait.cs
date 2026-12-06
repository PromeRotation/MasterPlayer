using MasterPlayer.Mechanics.Dungeons;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class SuperiorFlightBombingBait(BozjaRule rule)
{
    internal List<BozjaCast> Baits { get; } = [];
    private long serial;

    internal void Icon(uint icon, BozjaActor primary, BozjaActor actor, DateTime now)
    {
        if (icon == 23)
            Baits.Add(new(++serial, rule, primary, default, 0, now.AddSeconds(6.1d)) { Target = actor });
    }

    internal void Start(uint action)
    {
        if (action == 20409) Baits.Clear();
    }

    internal IEnumerable<BozjaCast> Active() => Baits.Where(b => !b.Source.Actor.Dead);
    internal bool IsTarget(BozjaActor actor) => Active().Any(b => ReferenceEquals(b.Target, actor));
    internal IEnumerable<BozjaHint> Hints(BozjaActor viewer, IEnumerable<BozjaActor> members)
    {
        if (Active().Any(b => b.Target!.Actor.Id == viewer.Actor.Id && members.Any(a =>
            a.Actor.Id != b.Target.Actor.Id && BozjaEncounter.DistanceSquared(a.Actor.Position, b.Target.Actor.Position) <= 64)))
            yield return new("Bait away from raid!");
    }

    internal BozjaZone? Navigation(BozjaActor viewer)
        // This component replaces GenericBaitAway AI entirely. There is no
        // bait-circle navigation or damage prediction for other players.
        => IsTarget(viewer) ? new("superior/bombing/bait", rule.Component, Baits[0].Activation,
            new SuperiorFlightBaitTemplate(), default, 0) : null;

    internal void Clear()
    {
        Baits.Clear();
        serial = 0;
    }
}
