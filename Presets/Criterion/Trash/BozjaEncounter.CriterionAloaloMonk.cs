using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCriterionMonk => CriterionAloaloMonkCatalog.Definitions.Any(d => d.Key == Definition.Key);
    private BozjaActor? criterionHydroshotCaster;

    private IEnumerable<CrescentDisplacement> CriterionHydroshotSources(BozjaActor viewer, BozjaRule rule)
    {
        if (IsCriterionMonk && rule.Component == "Hydroshot"
            && criterionHydroshotCaster is { Cast: { } cast } caster && cast.TargetId == viewer.Actor.Id)
            yield return new(caster.Actor.Position with { Y = 0 }, 10,
                Activation(caster),
                new CircleTemplate(float.PositiveInfinity), 0, caster.Actor.Id);
    }
}
