using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private IEnumerable<BozjaAoe> GeryonVisible(BozjaRule rule)
    {
        if (!IsGeryon) yield break;
        IEnumerable<BozjaCast> casts = rule.Component switch
        {
            "ArenaChanges" => geryonBorder,
            "Explosion" => geryonDrawKegs ? GeryonKegs : [],
            "SuddenlySewage" => geryonSewage.Take(2),
            "ColossalSlam" => GeryonKegs.Count == 5 ? [] : geryonSlam,
            _ => [],
        };
        foreach (var cast in casts) yield return new(cast, false);
        if (rule.Component == "Gigantomill")
            foreach (var aoe in geryonRotationViews) yield return aoe;
        if (rule.Component == "RollingBoulder")
            foreach (var aoe in geryonBoulderViews) yield return aoe;
        if (rule.Component == "RunawaySludge" && Primary != null)
        {
            var views = GeryonSludge.Visible(Actors);
            for (var i = 0; i < views.Length; ++i)
                yield return new(new(i, rule, Primary, views[i].Origin with { Y = 0 }, 0, views[i].Activation)
                    { ShapeOverride = views[i].Shape }, false);
        }
    }

    private IEnumerable<BozjaZone> GeryonNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsGeryon) yield break;
        foreach (var aoe in GeryonVisible(rule).Where(a => a.Risky))
            yield return new($"geryon/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Component == "SuddenlySewage" && geryonSewage.Count == 4)
            yield return new("geryon/sewage/middle", rule.Component, geryonSewage[0].Activation.AddSeconds(2d),
                new MerchantSwordInvertedTemplate(new CircleTemplate(6), Center, 0), Center, 0);
        if (rule.Component == "Intake" && geryonIntakeActive && GeryonKegs.Count == 4
            && geryonIntake[0] is { } first && !WindImmune(viewer, first.Activation))
        {
            var targets = new Vector3[2];
            var i = 0;
            foreach (var keg in GeryonKegs.Where(c => c.Shape is DonutTemplate).Take(2)) targets[i++] = keg.Origin;
            yield return new("geryon/intake", rule.Component, first.Activation,
                new GeryonKnockbackTemplate(rule.Component, Center, default, targets, geryonIntake.OfType<BozjaCast>().ToArray()), Center, 0);
        }
        if (rule.Component == "Shockwave" && geryonShockwave.FirstOrDefault() is { } shock && !WindImmune(viewer, shock.Activation))
            yield return new("geryon/shockwave", rule.Component, shock.Activation,
                new GeryonKnockbackTemplate(rule.Component, Center, default, [.. geryonVoidzones], []), Center, 0);
        if (rule.Component == "RunawayRunoff" && geryonRunoff.FirstOrDefault() is { } runoff && !WindImmune(viewer, runoff.Activation))
            yield return new("geryon/runoff", rule.Component, runoff.Activation,
                new GeryonKnockbackTemplate(rule.Component, Center, runoff.Origin,
                    [GeryonKegs.FirstOrDefault(c => c.Shape is DonutTemplate)?.Origin ?? default], []), Center, 0);
    }

    internal void PrepareGeryonOutputs()
    {
        if (IsGeryon && Active) _ = GeryonSludge.Visible(Actors);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> GeryonMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsGeryon || !Active) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        // Cleared Intake slots remain four default Knockbacks while raw kegs exist.
        // Their Kind.None has no direction and therefore produces no movements.
        var sources = rule.Component switch
        {
            "Intake" => GeryonKegs.Count != 0 ? geryonIntake.OfType<BozjaCast>() : [],
            "Shockwave" => geryonShockwave,
            "RunawayRunoff" => geryonRunoff,
            _ => [],
        };
        foreach (var source in sources)
        {
            if (WindImmune(viewer, source.Activation)) continue;
            if (source.Shape != null && !source.Contains(from)) continue;
            var direction = rule.Component switch
            {
                "Intake" => GeryonKnockbackTemplate.Normalized(source.Origin - from),
                "Shockwave" => new((float)Math.Sin(source.Rotation), 0, (float)Math.Cos(source.Rotation)),
                _ => GeryonKnockbackTemplate.Normalized(from - source.Origin),
            };
            if (direction == default) continue;
            var distance = rule.Component == "Shockwave" ? 15f : rule.Component == "Intake"
                ? Math.Min(25, MathF.Sqrt(DistanceSquared(source.Origin, from))) : 18;
            if (distance <= 0) continue;
            if (rule.Component == "Intake")
            {
                var wall = Arena is AllianceArenaGeometry polygon ? polygon.Raycast(from, direction)
                    : AllianceRectangleRay((RectangleGeometry)Arena, from, direction);
                distance = Math.Min(distance, wall - Math.Clamp(viewer.Actor.HitboxRadius - .499f,
                    .5f - .499f, viewer.Actor.HitboxRadius - .499f));
            }
            var to = from + distance * direction;
            yield return (from, to);
            from = to;
        }
    }

    private IEnumerable<BozjaHint> GeryonHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsGeryon) yield break;
        var unsafeLanding = GeryonMovements(viewer, rule).Any(m => rule.Component == "Shockwave"
            ? !Arena.Contains(m.To, 0) || GeryonVisible(GeryonRule("RunawaySludge")).Any(a => a.Cast.Contains(m.To))
            : (rule.Component != "Intake" && !Arena.Contains(m.To, 0))
                || GeryonKegs.Any(c => c.Shape is not DonutTemplate && c.Contains(m.To)));
        if (unsafeLanding) yield return new("About to be knocked into danger!");
    }
}
