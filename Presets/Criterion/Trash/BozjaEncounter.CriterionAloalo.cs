namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCriterionAloalo => CriterionAloaloCatalog.Definitions.Any(d => d.Key == Definition.Key);
    internal bool IsCriterionIslekeeper => IsCriterionAloalo && Definition.Key.EndsWith("Islekeeper");
    internal bool CriterionAloaloSavage => Definition.Territory == 1180;
    internal BozjaDelubrumTimeline? CriterionAloaloTimeline { get; private set; }
    private readonly List<BozjaRule> criterionAloaloRules = [];

    internal bool CriterionAloaloClaims(uint action)
        => IsCriterionAloalo && action is 35918 or 35897 or 35887 or 35914 or 35916 or 35794;

    internal void ActivateCriterionAloalo(int index)
    {
        var rule = Definition.Rules[index];
        if (criterionAloaloRules.Contains(rule)) return;
        criterionAloaloRules.Add(rule);
        if (rule.Component == "LeadHook") CriterionLeadCount = 0;
        foreach (var actor in Actors.Values)
            if (actor.Cast != null) Start(actor, rule);
    }

    internal void DeactivateCriterionAloalo(int index)
    {
        var rule = Definition.Rules[index];
        criterionAloaloRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
    }

    private void BeginCriterionAloalo()
    {
        if (!IsCriterionAloalo && !IsCriterionAloaloFront) return;
        if (IsCriterionAloaloFront) criterionAloaloRules.AddRange(Definition.Rules.Take(4));
        CriterionAloaloTimeline = new(this);
        CriterionAloaloTimeline.Begin();
    }

    private void ClearCriterionAloalo()
    {
        CriterionAloaloTimeline?.Stop();
        CriterionAloaloTimeline = null;
        criterionAloaloRules.Clear();
        CriterionLeadCount = 0;
        criterionHydroshotCaster = null;
    }
}
