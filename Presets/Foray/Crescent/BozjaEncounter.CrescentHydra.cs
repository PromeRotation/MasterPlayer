using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsAwakenedHydra => Definition.Key == "CE208AwakenedHydra";
    internal CrescentHydraBreaths CrescentHydraBreaths { get; private set; } = new();
    internal CrescentHydraPools CrescentHydraPools { get; private set; } = new();
    private CrescentValidatedAoes crescentHydraAoes = new();

    private void ClearCrescentHydra()
    {
        CrescentHydraBreaths = new();
        CrescentHydraPools = new();
        crescentHydraAoes = new();
    }

    private void StartCrescentHydra(BozjaActor actor, BozjaRule rule)
    {
        if (!IsAwakenedHydra) return;
        var cast = actor.Cast!;
        if (rule.Component == "HydraAOEs" && CrescentHydraCatalog.ShapeFor(cast.ActionId) is { } shape)
            crescentHydraAoes.Start(cast.ActionId, actor.Actor.Id, shape,
                CrescentHydraCatalog.LocationTargeted(cast.ActionId) ? cast.Location : actor.Actor.Position,
                cast.Rotation ?? 0, Activation(actor), cast.EffectSeen, Now);
        if (rule.Component == "MultipleBreathsSequence")
            CrescentHydraBreaths.Start(actor, Activation(actor));
    }

    private void FinishCrescentHydra(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (IsAwakenedHydra && rule.Component == "HydraAOEs")
            crescentHydraAoes.Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
    }

    private void CrescentHydraEffect(BozjaActor actor, uint action, uint sequence)
    {
        if (!IsAwakenedHydra) return;
        if (CrescentHydraCatalog.ShapeFor(action) != null)
            crescentHydraAoes.Effect(action, actor.Actor.Id, sequence, Now);
        CrescentHydraBreaths.Effect(action, Primary!.Actor.Rotation, Now);
        CrescentHydraPools.Effect(actor, action, sequence, Now, Arena);
    }

    private void UpdateCrescentHydra()
    {
        if (!IsAwakenedHydra) return;
        crescentHydraAoes.Prune(Now);
        CrescentHydraBreaths.Prune(Now);
        CrescentHydraPools.Prune(Now);
    }

    private IEnumerable<SuperiorFlightAoe> CrescentHydraVisible(BozjaRule rule)
        => !IsAwakenedHydra ? [] : rule.Component switch
        {
            "HydraAOEs" => crescentHydraAoes.Visible(Now, 1.25d),
            "MultipleBreathsSequence" => CrescentHydraBreaths.Visible(Center, Now),
            "ToxinPools" => CrescentHydraPools.Visible(Now),
            _ => [],
        };

    private void CrescentHydraDeath(ulong id)
    {
        if (IsAwakenedHydra) crescentHydraAoes.RemoveActor(id);
    }
}
