namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsThunderGod => Definition.Key == "A33ThunderGod";
    internal bool HasThunderGodDrawing => IsThunderGod && Primary != null && !Completed;

    private void ClearThunderGod()
    {
        if (!IsThunderGod) return;
        ridoranaEnemies.Clear();
        ClearCrystals();
    }

    internal IEnumerable<BozjaActor> ThunderGodDrawEnemies()
    {
        if (!HasThunderGodDrawing) yield break;
        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } primary)
            yield return primary;
        // Share the established lazy OID list's Created/Destroyed maintenance.
        // Query here, including empty precombat queries, exactly when DrawEnemies runs.
        const uint KNIGHT = 0x25D8;
        if (!ridoranaEnemies.TryGetValue(KNIGHT, out var enemies))
            ridoranaEnemies.Add(KNIGHT, enemies = Actors.Values.Where(a => a.Actor.Oid == KNIGHT).ToList());
        foreach (var actor in enemies.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable))
            yield return actor;
    }
}
