using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCrescentMage => Definition.Key == "CE210AcceptNoImitators";
    internal CrescentMadeMagic CrescentMadeMagic { get; private set; } = new();
    internal CrescentHellwardBound CrescentHellward { get; private set; } = new();
    private CrescentValidatedAoes crescentMageAoes = new();
    private SuperiorFlightAoe? crescentMageBoundary;

    private void ClearCrescentMage()
    {
        CrescentMadeMagic = new();
        CrescentHellward = new();
        crescentMageAoes = new();
        crescentMageBoundary = null;
    }

    private void BeginCrescentMageRule(BozjaRule rule, BozjaActor actor)
    {
        if (!IsCrescentMage) return;
        if (rule.Component == "LethalBoundary")
            crescentMageBoundary ??= new(new DonutTemplate(24.5f, 30), Center, 0, default);
        if (rule.Component == "MadeMagic")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                CrescentMadeMagic.Status(actor, status, true, Center, Now);
    }

    private void StartCrescentMage(BozjaActor actor, BozjaRule rule)
    {
        if (!IsCrescentMage) return;
        var cast = actor.Cast!;
        if (rule.Component == "MorphingMageAOEs" && CrescentMageCatalog.ShapeFor(cast.ActionId) is { } shape)
            crescentMageAoes.Start(cast.ActionId, actor.Actor.Id, shape,
                cast.ActionId == 0xBCD9 ? cast.Location : actor.Actor.Position,
                cast.Rotation ?? 0, Activation(actor), cast.EffectSeen, Now);
        if (rule.Component == "HellwardBound") CrescentHellward.Start(actor, Primary, Center, Activation(actor));
    }

    private void FinishCrescentMage(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (IsCrescentMage && rule.Component == "MorphingMageAOEs")
            crescentMageAoes.Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
    }

    private void CrescentMageEffect(BozjaActor actor, uint action, uint sequence)
    {
        if (!IsCrescentMage) return;
        if (CrescentMageCatalog.ShapeFor(action) != null) crescentMageAoes.Effect(action, actor.Actor.Id, sequence, Now);
        CrescentMadeMagic.Effect(actor.Actor.Id, action, sequence, Now);
        CrescentHellward.Effect(actor, Primary, action, sequence, Now);
    }

    private void UpdateCrescentMage()
    {
        if (!IsCrescentMage) return;
        crescentMageAoes.Prune(Now);
        CrescentMadeMagic.Update(CrescentEnemies(0x233C), Now);
    }

    private void CrescentMageDeath(ulong id)
    {
        if (!IsCrescentMage) return;
        crescentMageAoes.RemoveActor(id);
        CrescentMadeMagic.Remove(id);
    }

    private IEnumerable<SuperiorFlightAoe> CrescentMageVisible(BozjaRule rule)
        => !IsCrescentMage ? [] : rule.Component switch
        {
            "LethalBoundary" => crescentMageBoundary is { } boundary ? [boundary] : [],
            "MorphingMageAOEs" => crescentMageAoes.Visible(Now, .5d),
            "MadeMagic" => CrescentMadeMagic.Visible,
            "HellwardBound" => CrescentHellward.Visible(Now),
            _ => [],
        };

    private IEnumerable<BozjaZone> CrescentMageNavigation(BozjaRule rule)
    {
        if (!IsCrescentMage) yield break;
        if (rule.Component == "LethalBoundary")
            yield return new("crescent/mage-boundary", rule.Component, default, new DonutTemplate(24.5f, 30), Center, 0);
        if (rule.Component == "MadeMagic")
        {
            var index = 0;
            foreach (var aoe in CrescentMadeMagic.Visible)
                yield return new("crescent/made-magic/" + index++, rule.Component, default,
                    new CircleTemplate(17.5f), aoe.Origin, 0);
        }
        if (rule.Component == "HellwardBound" && CrescentHellward.Active(Now))
            yield return new("crescent/hellward/goal", rule.Component, default,
                new CrescentProximityTemplate(Center, 20, 5),
                Center, 0, Goal: true, GoalPriority: 5);
    }
}
