namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal IEnumerable<(int Slot, BozjaActor Actor)> NoxInterestingPlayers(BozjaActor viewer)
    {
        if (!Active || !IsAllianceNox) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
            if (Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                && !ReferenceEquals(actor, viewer)
                && (ArtChasers.Any(c => ReferenceEquals(c.Target, actor))
                    || Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Stack && ReferenceEquals(c.Target, actor))))
                yield return (member.Slot, actor);
    }
}
