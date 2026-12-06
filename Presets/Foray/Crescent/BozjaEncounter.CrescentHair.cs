using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCrescentHair => Definition.Key == "CE211DoubledTrouble";
    private CrescentValidatedAoes crescentHairAoes = new();
    private CrescentValidatedAoes crescentDualCuts = new();
    internal CrescentDashingCuts CrescentDashes { get; private set; } = new();
    internal CrescentHairPulls CrescentHairPulls { get; private set; } = new();
    internal HashSet<ulong> CrescentGarrotes { get; } = [];

    private void ClearCrescentHair()
    {
        crescentHairAoes = new();
        crescentDualCuts = new();
        CrescentDashes = new();
        CrescentHairPulls = new();
        CrescentGarrotes.Clear();
    }

    private void BeginCrescentHairRule(BozjaRule rule, BozjaActor actor)
    {
        if (IsCrescentHair && rule.Component is "MaliciousWeavePulls" or "HairShearsPulls")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
    }

    private void StartCrescentHair(BozjaActor actor, BozjaRule rule)
    {
        if (!IsCrescentHair) return;
        var cast = actor.Cast!;
        if (rule.Component is "CalofisteriAOEs" or "DualCuts"
            && CrescentHairCatalog.ShapeFor(cast.ActionId) is { } shape)
            (rule.Component == "DualCuts" ? crescentDualCuts : crescentHairAoes).Start(cast.ActionId,
                actor.Actor.Id, shape, actor.Actor.Position, cast.Rotation ?? 0, Activation(actor), cast.EffectSeen, Now);
        if (rule.Component == "GarroteTargets" && cast.ActionId == 0xB7E1 && !cast.EffectSeen)
            CrescentGarrotes.Add(actor.Actor.Id);
        if (rule.Component == "DashingCuts") CrescentDashes.Start(actor, Activation(actor), Now);
        if (rule.Component is "MaliciousWeavePulls" or "HairShearsPulls")
            CrescentHairPulls.Start(actor, Activation(actor), Activation(actor, 1.1d));
    }

    private void FinishCrescentHair(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (!IsCrescentHair) return;
        if (rule.Component is "CalofisteriAOEs" or "DualCuts")
            (rule.Component == "DualCuts" ? crescentDualCuts : crescentHairAoes)
                .Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
        if (rule.Component == "DashingCuts")
            CrescentDashes.Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
    }

    private void FinishCrescentHairAny(BozjaActor actor, ReplayCast cast)
    {
        if (!IsCrescentHair) return;
        CrescentHairPulls.Finish(actor.Actor.Id);
        if (cast.ActionId == 0xB7E1) CrescentGarrotes.Remove(actor.Actor.Id);
    }

    private void CrescentHairEffect(BozjaActor actor, uint action, Vector3? position, uint sequence,
        ushort? rotation, int targetCount)
    {
        if (!IsCrescentHair) return;
        if (CrescentHairCatalog.ShapeFor(action) != null)
            (action is 0xC603 or 0xC604 ? crescentDualCuts : crescentHairAoes).Effect(action, actor.Actor.Id, sequence, Now);
        if (action is 0xB7E0 or 0xB7E6)
        {
            if (targetCount != 0) CrescentGarrotes.Add(actor.Actor.Id);
            else CrescentGarrotes.Remove(actor.Actor.Id);
        }
        if (action == 0xB7E2) CrescentGarrotes.Remove(actor.Actor.Id);
        CrescentDashes.Effect(actor, action, position ?? default, sequence, Now);
        CrescentHairPulls.Effect(actor, action, sequence, rotation);
    }

    private void UpdateCrescentHair()
    {
        if (!IsCrescentHair) return;
        crescentHairAoes.Prune(Now);
        crescentDualCuts.Prune(Now);
        CrescentDashes.Prune(Now);
        CrescentHairPulls.Prune(Now);
    }

    private IEnumerable<SuperiorFlightAoe> CrescentHairVisible(BozjaRule rule)
    {
        if (!IsCrescentHair) yield break;
        if (rule.Component == "CalofisteriAOEs")
            foreach (var aoe in crescentHairAoes.Visible(Now, double.PositiveInfinity)) yield return aoe;
        if (rule.Component == "DualCuts")
        {
            var index = 0;
            foreach (var aoe in crescentDualCuts.Visible(Now, double.PositiveInfinity))
            {
                aoe.Risky = index++ == 0;
                aoe.Danger = aoe.Risky;
                yield return aoe;
            }
        }
        if (rule.Component == "DashingCuts")
            foreach (var p in CrescentDashes.Pending) yield return p.Aoe;
    }

    private IEnumerable<BozjaZone> CrescentHairNavigation(BozjaRule rule)
    {
        if (!IsCrescentHair || rule.Component != "DualCuts") yield break;
        var cuts = crescentDualCuts.Pending;
        if (cuts.Count >= 2)
            yield return new("crescent/dual-cuts/stage", rule.Component, default,
                new CrescentDualCutTemplate(cuts[0].Aoe.Origin, cuts[0].Aoe.Rotation), Center, 0, Goal: true);
    }

    private void CrescentHairDeath(ulong id, bool destroyed)
    {
        if (!IsCrescentHair) return;
        crescentHairAoes.RemoveActor(id);
        crescentDualCuts.RemoveActor(id);
        CrescentDashes.RemoveActor(id);
        CrescentGarrotes.Remove(id);
        if (destroyed) CrescentHairPulls.Destroyed(id);
    }
}
