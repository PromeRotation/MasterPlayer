using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCrescentMouths => Definition.Key == "CE215ManyMouthsToFeed";
    private CrescentValidatedAoes crescentMouthsAoes = new();
    internal CrescentSideLashes CrescentLashes { get; private set; } = new();
    internal CrescentVenomSpread CrescentVenom { get; private set; } = new();
    private SuperiorFlightAoe? crescentMouthsBoundary;
    private readonly Dictionary<BozjaActor, BozjaCast> crescentPuddleViews = [];

    private void ClearCrescentMouths()
    {
        crescentMouthsAoes = new();
        CrescentLashes = new();
        CrescentVenom = new();
        crescentMouthsBoundary = null;
        crescentPuddleViews.Clear();
    }

    private void StartCrescentMouths(BozjaActor actor, BozjaRule rule)
    {
        if (!IsCrescentMouths) return;
        var cast = actor.Cast!;
        if (rule.Component == "ManyMouthsAOEs" && CrescentMouthsCatalog.ShapeFor(cast.ActionId) is { } shape)
            crescentMouthsAoes.Start(cast.ActionId, actor.Actor.Id, shape, actor.Actor.Position,
                cast.Rotation ?? 0, Activation(actor), cast.EffectSeen, Now);
        if (rule.Component == "SideLashes") CrescentLashes.Start(actor, Activation(actor), Now);
        if (rule.Component == "VenomSpread") CrescentVenom.Start(actor, Activation(actor, 2.45f));
    }

    private void FinishCrescentMouths(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (IsCrescentMouths && rule.Component == "ManyMouthsAOEs")
            crescentMouthsAoes.Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
    }

    private void CrescentMouthsEffect(BozjaActor actor, uint action, uint sequence)
    {
        if (!IsCrescentMouths) return;
        if (CrescentMouthsCatalog.ShapeFor(action) != null) crescentMouthsAoes.Effect(action, actor.Actor.Id, sequence, Now);
        CrescentLashes.Effect(action, actor.Actor.Id);
        CrescentVenom.Effect(actor, action, Now);
    }

    private IEnumerable<SuperiorFlightAoe> CrescentMouthsVisible(BozjaRule rule)
    {
        if (!IsCrescentMouths) return [];
        return rule.Component switch
        {
            "VenomBoundary" => [crescentMouthsBoundary ??= new(new DonutTemplate(24.5f, 30), Center, 0, default)],
            "ManyMouthsAOEs" => crescentMouthsAoes.Visible(Now, double.PositiveInfinity),
            "SideLashes" => CrescentLashes.Visible(Now),
            "VenomSpread" => CrescentVenom.Visible(Now),
            _ => [],
        };
    }

    private IEnumerable<BozjaAoe> CrescentMouthsLiveViews(BozjaRule rule)
    {
        if (!IsCrescentMouths || rule.Component != "VenomPuddles") yield break;
        foreach (var actor in CrescentEnemies(0x4BCD).Where(a => !a.Destroyed && !a.Actor.Dead
            && System.Numerics.Vector2.DistanceSquared(new(a.Actor.Position.X, a.Actor.Position.Z),
                new(Center.X, Center.Z)) <= 900))
        {
            var origin = actor.Actor.Position with { Y = 0 };
            if (!crescentPuddleViews.TryGetValue(actor, out var cast))
                crescentPuddleViews[actor] = cast = new(++serial, rule, actor, origin, actor.Actor.Rotation, default)
                    { ShapeOverride = new CircleTemplate(2) };
            if (cast.Origin != origin || cast.Rotation != actor.Actor.Rotation)
                crescentPuddleViews[actor] = cast = cast with { Origin = origin, Rotation = actor.Actor.Rotation };
            yield return new(cast, false, true);
        }
    }

    private void CrescentMouthsDeath(ulong id)
    {
        if (IsCrescentMouths) crescentMouthsAoes.RemoveActor(id);
    }

    private void UpdateCrescentMouths()
    {
        if (!IsCrescentMouths) return;
        crescentMouthsAoes.Prune(Now);
        CrescentLashes.Prune(Now);
        CrescentVenom.Prune(Now);
    }
}
