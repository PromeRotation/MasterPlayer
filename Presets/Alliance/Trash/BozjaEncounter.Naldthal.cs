using System.Numerics;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsNaldthal => Definition.Key == "A14Naldthal";
    internal NaldthalTrialCones NaldthalCones { get; private set; } = new();
    internal NaldthalHeat NaldthalHeat { get; private set; } = new();
    internal NaldthalDeepestPit NaldthalPit { get; private set; } = new();
    internal NaldthalGoldenTenet NaldthalGolden { get; private set; } = new();
    internal NaldthalFarFlungFire NaldthalFire { get; private set; } = new();
    internal NaldthalExaflares NaldthalExaflares { get; private set; } = new();
    internal NaldthalFortuneFlux NaldthalOrder { get; private set; } = new();
    internal NaldthalFluxAoes NaldthalFluxAoes { get; private set; } = new(null);
    internal NaldthalFluxKnockback NaldthalFluxKb { get; private set; } = new(null);
    internal NaldthalScales NaldthalScales { get; private set; } = new();
    internal BozjaDelubrumTimeline? NaldthalTimeline { get; private set; }
    private readonly List<BozjaRule> naldthalRules = [];
    private readonly Dictionary<string, int> naldthalCounts = [];
    private List<BozjaActor>? naldthalVessels;

    internal IReadOnlyList<BozjaActor> NaldthalVessels => naldthalVessels ??= Actors.Values.Where(a => a.Actor.Oid == 0x38A1).ToList();
    internal IEnumerable<BozjaActor> NaldthalActiveVessels => NaldthalVessels.Where(a => a.Actor.Targetable && !a.Actor.Dead);
    internal int NaldthalCount(string component) => naldthalCounts.GetValueOrDefault(component);
    internal int NaldthalCasters(string component) => Casts.Count(c => c.Rule.Component == component);
    private bool NaldthalHas(string component) => naldthalRules.Any(r => r.Component == component);

    internal (int Slot, BozjaActor Actor)[] NaldthalMembers()
        => Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot)
            .Select(p => (p.Slot, Actor: Actors.GetValueOrDefault(p.EntityId)))
            .Where(p => p.Actor != null).Select(p => (p.Slot, p.Actor!)).ToArray();

    private void BeginNaldthal()
    {
        naldthalRules.AddRange(Definition.Rules);
        // Adds captures the module cache before its cold callbacks. Component
        // Reset keeps this list, including its original creation order.
        _ = NaldthalVessels;
        NaldthalFluxAoes = new(NaldthalOrder);
        NaldthalFluxKb = new(NaldthalOrder);
        NaldthalTimeline = new(this);
        NaldthalTimeline.Begin();
    }

    private void ClearNaldthal()
    {
        NaldthalTimeline?.Stop();
        NaldthalTimeline = null;
        naldthalRules.Clear();
        naldthalCounts.Clear();
        naldthalViews.Clear();
        naldthalVessels = null;
        NaldthalCones.Clear();
        NaldthalHeat.Clear();
        NaldthalPit.Clear();
        NaldthalGolden.Clear();
        NaldthalFire.Clear();
        NaldthalExaflares.Clear();
        NaldthalOrder.Clear();
        NaldthalScales.Clear();
    }

    internal void ResetNaldthal(string component)
    {
        var rule = naldthalRules.Single(r => r.Component == component);
        naldthalRules.Remove(rule);
        ResetStacks(rule);
        naldthalCounts.Remove(component);
        foreach (var key in naldthalViews.Keys.Where(k => k.Rule == rule).ToArray()) naldthalViews.Remove(key);
        switch (component)
        {
            case "HeavensTrialCone": NaldthalCones = new(); break;
            case "GoldenTenet": NaldthalGolden = new(); break;
            case "HeatAboveFlamesBelow": NaldthalHeat = new(); break;
            case "FarFlungFire": NaldthalFire = new(); break;
            case "DeepestPit": NaldthalPit = new(); break;
            case "OnceAboveEverBelow": NaldthalExaflares = new(); break;
            case "FortuneFluxOrder": NaldthalOrder = new(); break;
            case "FortuneFluxAOE": NaldthalFluxAoes = new(NaldthalOrder); break;
            case "FortuneFluxKnockback": NaldthalFluxKb = new(NaldthalOrder); Array.Clear(immunity); break;
            case "TippedScales": NaldthalScales = new(); break;
        }
        naldthalRules.Add(rule);
        foreach (var actor in Actors.Values) BeginNaldthalRule(rule, actor);
    }

    private void BeginNaldthalRule(BozjaRule rule, BozjaActor actor)
    {
        if (actor.NativeNpc && actor.Cast != null) Start(actor, rule);
        if (rule.Component == "FortuneFluxOrder" && actor.Tether is { Id: not 0 } tether)
            NaldthalOrder.Tether(actor, tether.Id, Now);
        if (rule.Component == "FortuneFluxKnockback")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
        if (rule.Component == "TippedScales")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) NaldthalScales.Gain(actor, status.Id, status.Param);
    }

    private bool StartNaldthal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsNaldthal) return false;
        if (rule.Component == "HeavensTrialCone") return true;
        if (rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "GoldenTenet": NaldthalGolden.Start(actor, spell.ActionId, Actors.GetValueOrDefault(spell.TargetId), Activation(actor)); break;
            case "HeatAboveFlamesBelow": NaldthalHeat.Start(spell.ActionId, spell.Location, spell.Rotation ?? 0, Activation(actor)); break;
            case "FarFlungFire": NaldthalFire.Start(spell.ActionId, NaldthalMembers()); break;
            case "DeepestPit": NaldthalPit.Start(actor.Actor.Id, spell.ActionId, spell.Location, Activation(actor)); break;
            case "OnceAboveEverBelow":
                NaldthalExaflares.Start(new BozjaCast(++serial, rule, actor, spell.Location, spell.Rotation ?? 0, Activation(actor))
                    { Action = spell.ActionId }, actor.Actor.Position, Center, ref serial);
                break;
            case "FortuneFluxOrder": NaldthalOrder.Start(spell.ActionId, spell.Location, Activation(actor), Now); break;
            case "TippedScales": NaldthalScales.Start(spell.ActionId, Activation(actor)); break;
        }
        return true;
    }

    private bool FinishNaldthal(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsNaldthal) return false;
        if (rule.Component == "HeavensTrialCone") return true; // Effect-only component.
        if (rule.Kind != BozjaRuleKind.Artillery) return false;
        if (!actor.NativeNpc) return true;
        switch (rule.Component)
        {
            case "GoldenTenet": NaldthalGolden.Finish(actor); break;
            case "HeatAboveFlamesBelow": NaldthalHeat.Finish(spell.ActionId); break;
            case "DeepestPit": NaldthalPit.Finish(actor.Actor.Id, spell.ActionId); break;
            case "FortuneFluxOrder": NaldthalOrder.Finish(spell.ActionId); break;
        }
        return true;
    }

    private void NaldthalEffect(BozjaActor actor, uint action, ulong target)
    {
        if (!IsNaldthal) return;
        foreach (var rule in naldthalRules)
        {
            if (rule.Actions.Contains(action)) naldthalCounts[rule.Component] = NaldthalCount(rule.Component) + 1;
            switch (rule.Component)
            {
                case "HeavensTrialCone": NaldthalCones.Effect(actor, action, Actors.GetValueOrDefault(target), ref serial); break;
                case "GoldenTenet": NaldthalGolden.Effect(action); break;
                case "HeatAboveFlamesBelow": NaldthalHeat.Effect(action); break;
                case "FarFlungFire": NaldthalFire.Effect(actor, action, target, NaldthalMembers()); break;
                case "OnceAboveEverBelow": NaldthalExaflares.Effect(action, actor.Actor.Position, actor.Actor.Rotation, Now); break;
                case "TippedScales": NaldthalScales.Effect(action); break;
            }
        }
    }

    private void NaldthalStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (IsNaldthal && NaldthalHas("TippedScales") && gain) NaldthalScales.Gain(actor, status.Id, status.Param);
    }

    private void NaldthalTether(BozjaActor actor, uint id)
    {
        if (IsNaldthal && Active && NaldthalHas("FortuneFluxOrder")) NaldthalOrder.Tether(actor, id, Now);
    }

    private void UpdateNaldthal()
    {
        if (!IsNaldthal || !Active) return;
        if (Primary == null || PrimaryPhaseComplete(Primary))
        {
            Active = false;
            Completed = true;
            ClearNaldthal();
            Casts.Clear();
            return;
        }
        NaldthalTimeline?.Update();
        NaldthalExaflares.Update(Now, ref serial);
    }
}
