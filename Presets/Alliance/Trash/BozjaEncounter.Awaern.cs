namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsAwaern => Definition.Key == "A33Awaern";
    internal bool HasAwaernDrawing => IsAwaern && Primary != null && !Completed;

    internal IEnumerable<(int Slot, BozjaActor Actor)> AwaernPriorityPlayers(BozjaActor viewer)
    {
        if (!IsAwaern || !Active) yield break;
        foreach (var member in Party)
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            if (Casts.Any(c => c.Rule.Component == "AuroralWind" && ReferenceEquals(c.Target, actor)))
                yield return (member.Slot, actor);
        }
    }

    internal IEnumerable<BozjaActor> AwaernDrawEnemies()
    {
        if (!IsAwaern || Primary == null || Completed) yield break;
        // The active Adds foreground pass precedes the module's DrawEnemies.
        // Both use the current Enemies list, including new actor generations.
        if (Active)
            foreach (var actor in Actors.Values.Where(a => a.Actor.Oid == 0x4DB7))
                if (!actor.Destroyed && !actor.Actor.Dead && actor.Actor.Targetable)
                    yield return actor;
        foreach (var oid in new uint[] { 0x4DB6, 0x4DB7 })
            foreach (var actor in Actors.Values.Where(a => a.Actor.Oid == oid))
                if (!actor.Destroyed && !actor.Actor.Dead && actor.Actor.Targetable)
                    yield return actor;
    }
}
