using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCriterionAloaloFront => IsCriterionMonk || CriterionAloaloFrontCatalog.Definitions.Any(d => d.Key == Definition.Key);
    internal int CriterionLeadCount { get; private set; }
    internal bool CriterionFrontClaims(uint action)
        => IsCriterionAloaloFront && action is 35939 or 35784 or 35776 or 35791
            || IsCriterionMonk && action is 35771 or 35919;
    internal IEnumerable<BozjaActor> CriterionTwisters
        => IsCriterionAloaloFront && Active ? Actors.Values.Where(a => a.Actor.Oid == 0x40CE && !a.Destroyed) : [];

    private IEnumerable<BozjaActor> CriterionFrontEnemies()
    {
        if (!IsCriterionAloaloFront) yield break;
        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } primary) yield return primary;
        var oid = Definition.Key.EndsWith("Snipper") ? 0x40CAu : Definition.Key.EndsWith("Ray") ? 0x40CDu : 0u;
        if (oid == 0) yield break;
        if (Definition.Territory == 1180) oid += 10;
        foreach (var actor in Actors.Values.Where(a => a.Actor.Oid == oid && !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable))
            yield return actor;
    }

    private bool StartCriterionFront(BozjaActor actor, BozjaRule rule)
    {
        if (!IsCriterionAloaloFront) return false;
        if (rule.Component == "Hydroshot")
        {
            if (rule.Actions.Contains(actor.Cast!.ActionId)) criterionHydroshotCaster = actor;
            return true;
        }
        if (rule.Component is "Twister" or "LeadHook") return true;
        if (rule.Component != "BubbleShowerCrabDribble") return false;
        var spell = actor.Cast!;
        if (spell.ActionId is not (35769 or 35786)) return true;
        Casts.RemoveAll(c => c.Rule == rule);
        Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? 0, Activation(actor)));
        Casts.Add(new(++serial, rule, actor, spell.Location,
            (spell.Rotation ?? 0) + 180f * (MathF.PI / 180f), Activation(actor, 3.6f))
        {
            ShapeOverride = new FanTemplate(6, 2 * (60f * (MathF.PI / 180f))),
        });
        return true;
    }

    private bool FinishCriterionFront(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (IsCriterionMonk && rule.Component == "Hydroshot")
        {
            if (actor.NativeNpc && ReferenceEquals(criterionHydroshotCaster, actor)) criterionHydroshotCaster = null;
            return true;
        }
        if (!IsCriterionAloaloFront || rule.Component is not ("BubbleShowerCrabDribble" or "Twister" or "LeadHook")) return false;
        if (actor.NativeNpc && rule.Component == "BubbleShowerCrabDribble" && rule.Actions.Contains(spell.ActionId))
        {
            var index = Casts.FindIndex(c => c.Rule == rule);
            if (index >= 0) Casts.RemoveAt(index);
        }
        return true;
    }

    private void CriterionFrontEffect(uint action)
    {
        if (IsCriterionAloaloFront && criterionAloaloRules.Any(r => r.Component == "LeadHook")
            && action is 35950 or 35938 or 35923 or 35783 or 35782 or 35924)
            ++CriterionLeadCount;
    }

    private IEnumerable<BozjaAoe> CriterionFrontVisible(BozjaRule rule)
    {
        if (IsCriterionAloaloFront && rule.Component == "BubbleShowerCrabDribble")
            foreach (var cast in Casts.Where(c => c.Rule == rule).Take(1)) yield return new(cast, false, true);
    }
}
