namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCriterionRokkonFirst => Definition.Key is "C020NTrash1" or "C020STrash1";
    internal bool CriterionRokkonSavage => Definition.Territory == 1156;
    internal int CriterionRokkonPhase { get; private set; }
    internal BozjaDelubrumTimeline? CriterionRokkonTimeline { get; private set; }
    internal BozjaActor? CriterionRokkonRaiko { get; private set; }
    internal BozjaActor? CriterionRokkonFuko { get; private set; }

    private void BeginCriterionRokkon()
    {
        if (!IsCriterionRokkonFirst) return;
        CriterionRokkonPhase = 0;
        CriterionRokkonTimeline = new(this);
        CriterionRokkonTimeline.Begin();
    }

    private void UpdateCriterionRokkon()
    {
        if (!IsCriterionRokkonFirst || !Active) return;
        if (CriterionRokkonPhase == 0 && (CriterionRokkonRaiko == null
            || CriterionRokkonRaiko.Destroyed || CriterionRokkonRaiko.Actor.Dead
            || Primary is { Destroyed: true } or { Actor.Dead: true }))
        {
            // KeepOnPhaseChange retains all eleven original component states.
            CriterionRokkonTimeline?.Stop();
            CriterionRokkonPhase = 1;
            CriterionRokkonTimeline = new(this);
            CriterionRokkonTimeline.Begin();
        }
        CriterionRokkonTimeline?.Update();
    }

    private void UpdateCriterionRokkonActors()
    {
        if (!IsCriterionRokkonFirst) return;
        CriterionRokkonRaiko ??= Actors.Values.FirstOrDefault(a => a.Actor.Oid == (CriterionRokkonSavage ? 0x3F9Au : 0x3F94u));
        CriterionRokkonFuko ??= Actors.Values.FirstOrDefault(a => a.Actor.Oid == (CriterionRokkonSavage ? 0x3F9Cu : 0x3F96u));
    }

    private void ClearCriterionRokkon()
    {
        CriterionRokkonTimeline?.Stop();
        CriterionRokkonTimeline = null;
        CriterionRokkonPhase = 0;
    }
}
