using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsHeavyFlight => Definition.Key == "A23HeavyArtilleryUnit";
    internal bool HasHeavyFlightDrawing => IsHeavyFlight && Primary != null && !Completed;
    internal HeavyFlightAoes HeavyFlight { get; } = new();
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> heavyFlightViews = new(ReferenceEqualityComparer.Instance);

    private void ClearHeavyFlight()
    {
        HeavyFlight.Clear();
        heavyFlightViews.Clear();
    }

    private bool StartHeavyFlight(BozjaActor actor, BozjaRule rule)
    {
        if (!IsHeavyFlight) return false;
        if (rule.Component == "ManeuverImpactCrusherRevolvingLaser")
            HeavyFlight.Start(actor.Cast!.ActionId, actor.Cast.Location, Now,
                BurnRawTotal(actor.RawCast!) + .3f - actor.RawElapsed);
        return rule.Kind is BozjaRuleKind.Artillery or BozjaRuleKind.Tower;
    }

    private void HeavyFlightAnimation(ulong source, uint state)
    {
        if (!IsHeavyFlight || !Active || Actors.GetValueOrDefault(source) is not { } actor) return;
        HeavyFlight.Animation(actor.Actor.Oid, state, actor.Actor.Position, Center, Now);
        if (actor.Actor.Oid == 0x1EB055 && state == 0x00010002)
        {
            var rule = Definition.Rules.Single(r => r.Component == "ChemicalBurn");
            Casts.Add(new(++serial, rule, actor, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), 0, Now.AddSeconds(20d)));
        }
    }

    internal void PlayActionTimeline(ulong source, ushort id)
    {
        if (!Active || Actors.GetValueOrDefault(source) is not { } actor) return;
        MokoTimeline(actor, id);
        SilkieTimeline(actor, id);
        MerchantsTimeline(actor, id);
        FafnirTimeline(actor, id);
        HoneyTimeline(actor, id);
        DancingTimeline(actor, id);
        CrescentCETimeline(actor, id);
        KamlanautPlayActionTimeline(actor, id);
        C02AmrPlayActionTimeline(actor, id);
        StormbloodExtremePlayActionTimeline(actor, id);
        EndwalkerExtremePlayActionTimeline(actor, id);
        ForkedBloodPlayActionTimeline(actor, id);
        ObserveDawntrailSavageActionTimeline(actor, id);
        ObserveEndwalkerSavageActionTimeline(actor, id);
        ObserveStormbloodUltimatePlayActionTimeline(actor, id);
        if (IsBrotherhood) BrotherhoodStar.Timeline(id, actor.Actor.Position, actor.Actor.Rotation, Now);
        if (!(IsFalseIdol && AlliancePhase == 1 && actor.Actor.Oid == 0x3192 || IsHeavyFlight && actor.Actor.Oid == 0x2E6C || IsXun && actor.Actor.Oid == 0x3197)) return;
        if (id == 0x11D2) HeavyEnergy.Add(actor);
        else if (id == 0x11E7) HeavyEnergy.Remove(actor);
    }

    internal void PlayActionTimelineSync(ulong source, IReadOnlyList<(ulong InstanceId, ushort Id)> events)
    {
        if (!Active || Actors.GetValueOrDefault(source) is not { } actor) return;
        ObserveDawntrailSavageActionTimelineSync(actor, events);
    }

    private void HeavyFlightEffect(BozjaActor caster, uint action)
    {
        if (!IsHeavyFlight) return;
        HeavyFlight.Effect(action);
        if (action == 20474) HeavyEnergy.Remove(caster);
        if (action == 20468) Casts.RemoveAll(c => c.Rule.Component == "ChemicalBurn");
    }

    private IEnumerable<BozjaAoe> HeavyFlightVisible(BozjaRule rule)
    {
        if (!IsHeavyFlight || rule.Kind != BozjaRuleKind.Artillery || rule.Component == "Energy") yield break;
        var list = rule.Component switch
        {
            "LowerLaser" => HeavyFlight.Lower.ToArray(),
            "UpperLaser" => HeavyFlight.VisibleUpper(),
            _ => HeavyFlight.VisibleImpacts(),
        };
        foreach (var aoe in list)
        {
            if (!heavyFlightViews.TryGetValue(aoe, out var view))
                heavyFlightViews.Add(aoe, view = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation) { ShapeOverride = aoe.Shape });
            yield return new(view, aoe.Danger, aoe.Risky);
        }
    }

    internal IEnumerable<(int Slot, BozjaActor Actor)> HeavyFlightPriorityPlayers(BozjaActor viewer)
    {
        if (!IsHeavyFlight || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
            if (Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                && !ReferenceEquals(actor, viewer)
                && SeekerBaits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor)))
                yield return (member.Slot, actor);
    }
}
