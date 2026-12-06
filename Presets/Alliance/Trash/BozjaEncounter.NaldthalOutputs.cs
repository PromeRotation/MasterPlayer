using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private readonly Dictionary<(BozjaRule Rule, int Index), BozjaCast> naldthalViews = [];

    private IEnumerable<BozjaAoe> NaldthalVisible(BozjaRule rule)
    {
        if (!IsNaldthal) yield break;
        if (rule.Component == "OnceAboveEverBelow")
        {
            foreach (var aoe in NaldthalExaflares.Aoes) yield return aoe;
            yield break;
        }
        IEnumerable<SuperiorFlightAoe> list = rule.Component switch
        {
            "HeatAboveFlamesBelow" => NaldthalHeat.Aoes,
            "DeepestPit" => NaldthalPit.Entries.Select(e => e.Aoe),
            "FortuneFluxAOE" => NaldthalFluxAoes.Visible(),
            "TippedScales" => NaldthalScales.Visible(Center) is { } scales ? [scales.Aoe] : [],
            _ => [],
        };
        var index = 0;
        foreach (var aoe in list)
        {
            var key = (rule, index++);
            if (!naldthalViews.TryGetValue(key, out var cast) || cast.Origin != aoe.Origin
                || cast.Rotation != aoe.Rotation || cast.Activation != aoe.Activation || cast.Shape != aoe.Shape)
                naldthalViews[key] = cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                    { ShapeOverride = aoe.Shape };
            yield return new(cast, aoe.Danger, aoe.Risky, rule.Component == "TippedScales");
        }
    }

    private IEnumerable<BozjaHint> NaldthalHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsNaldthal) yield break;
        IEnumerable<BozjaHint> hints = rule.Component switch
        {
            "HeavensTrialCone" => NaldthalCones.Hints(viewer, NaldthalMembers()),
            "GoldenTenet" => NaldthalGolden.Hints(viewer, NaldthalMembers()),
            "FarFlungFire" => NaldthalFire.Hints(ViewerSlot(viewer), viewer, NaldthalMembers()),
            _ => [],
        };
        foreach (var hint in hints) yield return hint;
        if (rule.Component == "FortuneFluxKnockback"
            && NaldthalMovements(viewer).Any(m => !Arena.Contains(m.To, 0)))
            yield return new("About to be knocked into danger!");
    }

    private IEnumerable<BozjaZone> NaldthalNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsNaldthal) yield break;
        foreach (var aoe in NaldthalVisible(rule).Where(a => a.Risky))
            yield return new($"naldthal/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Component == "HeavensTrialCone")
            foreach (var zone in NaldthalCones.Navigation(viewer, NaldthalMembers())) yield return zone;
        if (rule.Component == "GoldenTenet")
            foreach (var zone in NaldthalGolden.Navigation(viewer, NaldthalMembers())) yield return zone;
        if (rule.Component == "FarFlungFire")
        {
            var lines = NaldthalFire.Navigation(ViewerSlot(viewer), viewer, NaldthalMembers()).ToArray();
            if (lines.Length > 0)
                yield return new("naldthal/charge/join", rule.Component, default,
                    new NaldthalChargeNavigationTemplate(lines), Center, 0);
        }
        if (rule.Component == "FortuneFluxKnockback")
            foreach (var zone in NaldthalFluxKb.Navigation(at => WindImmune(viewer, at))) yield return zone;
        if (rule.Component == "TippedScales" && NaldthalScales.Visible(Center) != null)
        {
            var (west, east) = NaldthalScales.Total(Center);
            var direction = west > east ? Vector3.UnitX : -Vector3.UnitX;
            yield return new("naldthal/scales/join", rule.Component, NaldthalScales.Activation,
                new NaldthalChargeNavigationTemplate([new(Center + direction, direction, 30, 30)]), Center, 0);
        }
    }

    private IEnumerable<BozjaDamage> NaldthalDamage(BozjaRule rule)
    {
        if (!IsNaldthal) yield break;
        if (rule.Component == "GoldenTenet")
            foreach (var damage in NaldthalGolden.Damage(NaldthalMembers())) yield return damage;
        if (rule.Component == "FarFlungFire")
            foreach (var damage in NaldthalFire.Damage(NaldthalMembers())) yield return damage;
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> NaldthalMovements(BozjaActor viewer)
        => IsNaldthal && Active && NaldthalHas("FortuneFluxKnockback")
            ? NaldthalFluxKb.Movements(viewer.Actor.Position, at => WindImmune(viewer, at)) : [];

    internal IEnumerable<(BozjaCast Cast, bool Outline, bool Safe, bool SafeColor)> NaldthalBaitViews(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsNaldthal || !Active) yield break;
        if (rule.Component == "HeavensTrialCone")
            foreach (var (cast, outline) in NaldthalCones.Visible(viewer)) yield return (cast, outline, false, false);
        if (rule.Component == "GoldenTenet" && NaldthalGolden.Source != null && NaldthalGolden.Target is { } target)
        {
            var tank = JobRoleHelper.IsTank(viewer.Actor.ClassJob);
            yield return (new(0, rule, NaldthalGolden.Source, target.Actor.Position, target.Actor.Rotation, NaldthalGolden.Activation)
                { ShapeOverride = new CircleTemplate(6) }, tank, tank && !ReferenceEquals(viewer, target), false);
        }
        if (rule.Component == "FarFlungFire")
        {
            var index = 0;
            foreach (var line in NaldthalFire.Visible(ViewerSlot(viewer), NaldthalMembers()))
                yield return (new(index++, rule, NaldthalFire.Source!, line.Origin, 0, default)
                    { ShapeOverride = new NaldthalChargeTemplate(line) }, false, false, true);
        }
        if (rule.Component == "DeepestPit" && NaldthalPit.Real)
        {
            var index = 0;
            foreach (var pitTarget in NaldthalPit.Targets)
                yield return (new(index++, rule, pitTarget, pitTarget.Actor.Position, 0, default)
                    { ShapeOverride = new CircleTemplate(6) }, true, false, false);
        }
    }

    internal IEnumerable<(int Slot, Vector3 Point, bool Danger)> NaldthalPriorityPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsNaldthal || !Active || rule.Component != "HeavensTrialCone") yield break;
        foreach (var (slot, actor) in NaldthalMembers())
        {
            if (actor.Destroyed || actor.Actor.Dead || !actor.Actor.Targetable || ReferenceEquals(actor, viewer)) continue;
            // Player priority is the maximum across active components; a
            // later Interesting component must not overwrite a Danger point.
            var danger = NaldthalHas("DeepestPit") && NaldthalPit.IsDanger(actor);
            var interesting = NaldthalCones.Interesting(actor) || ReferenceEquals(NaldthalGolden.Target, actor)
                || Casts.Any(c => ReferenceEquals(c.Target, actor) && (c.Rule.Kind == BozjaRuleKind.Stack
                    || c.Rule.Kind == BozjaRuleKind.CircleBait && !c.Source.Actor.Dead));
            if (danger || interesting)
                yield return (slot, ((AllianceArenaGeometry)Arena).MarkerPoint(actor.Actor.Position), danger);
        }
    }

    internal IEnumerable<BozjaActor> NaldthalDrawEnemies()
    {
        if (!IsNaldthal || !Active) yield break;
        if (NaldthalHas("SoulVessel"))
            foreach (var actor in NaldthalActiveVessels)
                if (!actor.Destroyed) yield return actor;
        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true }) yield return Primary;
    }
}
