namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsLakshmiExtreme => Definition == LakshmiExtremeCatalog.Definition;
    internal bool HasLakshmiExtremeDrawing => IsLakshmiExtreme && !Completed && Primary != null;
    private List<BozjaActor>? lakshmiDreamers;
    private void ClearLakshmiExtreme() => lakshmiDreamers = null;
    private void InitializeLakshmiExtreme()
    {
        if (IsLakshmiExtreme)
            lakshmiDreamers = Actors.Values.Where(a => a.Actor.Oid == 0x1C90).ToList();
    }
    internal IEnumerable<BozjaActor> LakshmiExtremeEnemies()
    {
        if (!HasLakshmiExtremeDrawing) yield break;
        if (Primary is { } primary) yield return primary;
        foreach (var actor in lakshmiDreamers ?? []) yield return actor;
    }
}
