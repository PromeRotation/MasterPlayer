using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private IEnumerable<BozjaAoe> GladiatorVisible(BozjaRule rule)
    {
        if (!IsGladiator) yield break;
        if (rule.Component.StartsWith("RingOfMight", StringComparison.Ordinal))
        {
            if (!Casts.Any(c => c.Rule.Component == "SunderedRemains"))
                foreach (var aoe in gladiatorRingViews[rule.Component[^1] - '1']) yield return aoe;
        }
        if (rule.Component == "RushOfMight" && gladiatorRush.Count != 0)
        {
            var max = Casts.Any(c => c.Rule.Component == "RackAndRuin") ? 1 : gladiatorRush.Count;
            var first = gladiatorRush[0];
            gladiatorRush[0] = first with { Danger = max > 1 || first.Danger, Risky = first.Cast.Activation.AddSeconds(-5d) <= Now };
            foreach (var aoe in gladiatorRush.Take(max)) yield return aoe;
        }
        if (rule.Component == "SilverFlame")
            foreach (var aoe in gladiatorSilverViews) yield return aoe;
        if (rule.Component == "ShatteringSteelMeteor" && gladiatorSight.Safezones.FirstOrDefault() is { } sight)
            yield return new(sight, false, true, true);
        if (rule.Component == "BitingWindUpdraftVoidzone" && gladiatorUpdraftActive && gladiatorUpdraft != null)
        {
            if (Now > gladiatorUpdraftActivation) gladiatorUpdraftInverted = true;
            yield return new(gladiatorUpdraft with { ShapeOverride = new GladiatorUpdraftTemplate(gladiatorUpdraftInverted) },
                false, true, gladiatorUpdraftInverted);
        }
        if (rule.Component == "BitingWindSmall" && Primary != null)
        {
            var views = GladiatorWind.Visible(Actors);
            for (var i = 0; i < views.Length; ++i)
                yield return new(new(i, rule, Primary, views[i].Origin with { Y = 0 }, 0, views[i].Activation)
                    { ShapeOverride = views[i].Shape }, false);
        }
    }

    private IEnumerable<BozjaZone> GladiatorNavigation(BozjaRule rule)
    {
        if (!IsGladiator) yield break;
        foreach (var aoe in GladiatorVisible(rule).Where(a => a.Risky))
        {
            GeometryTemplate shape = aoe.Cast.Shape;
            if (shape is GladiatorUpdraftTemplate updraft)
                shape = updraft.Inverted ? new MerchantSwordInvertedTemplate(new CircleTemplate(6), aoe.Cast.Origin, 0) : new CircleTemplate(6);
            yield return new($"gladiator/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                aoe.Cast.Activation, shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        }
        if (rule.Component.StartsWith("RingOfMight", StringComparison.Ordinal))
        {
            var ring = rule.Component[^1] - '1';
            if (gladiatorRings[ring].FirstOrDefault() is { Stage: 0, Cast: { } first })
                yield return Inverted(new CircleTemplate(10 + ring * 5), first.Origin, 0, first.Activation, "ring");
        }
        if (rule.Component == "RushOfMight" && gladiatorRush.Count == 2 && gladiatorRush[0].Risky)
        {
            var first = gladiatorRush[0].Cast;
            yield return Inverted(new RectangleTemplate(80, 4), first.Origin, first.Rotation, first.Activation.AddSeconds(2d), "rush");
        }
        if (rule.Component == "BitingWindUpdraftVoidzone" && gladiatorUpdraftActive && gladiatorUpdraft != null
            && gladiatorUpdraftActivation != DateTime.MaxValue && Now < gladiatorUpdraftActivation)
            yield return Inverted(new CircleTemplate(12), gladiatorUpdraft.Origin, 0, gladiatorUpdraftActivation, "updraft");
        BozjaZone Inverted(GeometryTemplate interior, Vector3 origin, float rotation, DateTime activation, string key)
            => new("gladiator/near/" + key, rule.Component, activation, new MerchantSwordInvertedTemplate(interior, origin, rotation), origin, rotation);
    }

    private IEnumerable<BozjaHint> GladiatorHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsGladiator) yield break;
        if (rule.Component == "ShatteringSteelMeteor" && gladiatorSight.Safezones.FirstOrDefault() is { } sight
            && !sight.Contains(viewer.Actor.Position) && gladiatorSight.Origin is { } origin && DistanceSquared(origin, viewer.Actor.Position) < 3600)
            yield return new("Hide behind obstacle!");
        if (rule.Component == "BitingWindUpdraftVoidzone" && gladiatorUpdraftActive && gladiatorUpdraftActivation != DateTime.MaxValue)
            yield return new(Now < gladiatorUpdraftActivation ? "Prepare to walk into updraft!" : "Walk into updraft!");
    }

    internal void PrepareGladiatorOutputs()
    {
        if (IsGladiator && Active) _ = GladiatorWind.Visible(Actors);
    }
}
