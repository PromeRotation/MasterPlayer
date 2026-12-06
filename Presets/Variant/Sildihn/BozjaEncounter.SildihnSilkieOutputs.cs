using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private IEnumerable<BozjaAoe> SilkieVisible(BozjaRule rule)
    {
        if (!IsSilkie) yield break;
        if (rule.Component == "ArenaChange")
            foreach (var cast in silkieBorder) yield return new(cast, false);
        if (rule.Component == "SilkenPuff")
            foreach (var puff in silkiePuffs)
                yield return new(new(-puff.BirthOrder, rule, puff, puff.Actor.Position with { Y = 0 },
                    puff.Actor.Rotation, default) { ShapeOverride = new BozjaCapsuleTemplate(3, 5) }, false);
        if (rule.Component == "EasternEwers")
            foreach (var aoe in silkieEwerViews) yield return aoe;
        if (rule.Component == "PuffAndTumble")
            foreach (var aoe in silkieTumbleViews) yield return aoe;
        if (rule.Component == "SpotRemover" && Primary != null)
        {
            var views = SilkieWater.Visible(Actors);
            for (var i = 0; i < views.Length; ++i)
                yield return new(new(i, rule, Primary, views[i].Origin with { Y = 0 }, 0, views[i].Activation)
                    { ShapeOverride = views[i].Shape }, false);
        }
    }

    private IEnumerable<BozjaZone> SilkieNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsSilkie) yield break;
        if (rule.Component == "SilkenPuff")
        {
            if (silkiePuffs.Count == 0) yield break;
            foreach (var (radius, length, at, key) in new[]
            {
                (3f, 50f, DateTime.MaxValue, "far"),
                (3f, 5f, Now.AddSeconds(1.1d), "future"),
                (3f, 0f, default(DateTime), "imminent"),
            })
            {
                var parts = silkiePuffs.Select(p => new BozjaZone("", rule.Component, at,
                    length == 0 ? new CircleTemplate(radius) : new BozjaCapsuleTemplate(radius, length),
                    p.Actor.Position with { Y = 0 }, p.Actor.Rotation)).ToArray();
                yield return new("silkie/puffs/" + key, rule.Component, at, new MokoUnionTemplate(parts), default, 0);
            }
            yield break;
        }
        foreach (var aoe in SilkieVisible(rule).Where(a => a.Risky))
            yield return new($"silkie/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Component is not ("DustBluster" or "WashOut")) yield break;
        var first = (rule.Component == "DustBluster" ? silkieDust : silkieWash).FirstOrDefault();
        if (first == null || WindImmune(viewer, first.Activation)) yield break;
        if (rule.Component == "DustBluster")
        {
            var parts = new List<BozjaZone>();
            foreach (var water in silkieWaters ?? [])
            {
                var delta = water.Actor.Position - first.Origin;
                var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                parts.Add(new("", rule.Component, first.Activation, new FanTemplate(100, 2 * (float)Math.Asin(5 / length)),
                    first.Origin, MathF.Atan2(delta.X, delta.Z)));
            }
            parts.Add(new("", rule.Component, first.Activation, new CompoundKnockbackTemplate(Center, first.Origin, 16, 19), Center, 0));
            yield return new("silkie/dust", rule.Component, first.Activation, new MokoUnionTemplate([.. parts]), default, 0);
        }
        else
        {
            var (sin, cos) = Math.SinCos(first.Rotation);
            var direction = new Vector3((float)sin, 0, (float)cos);
            yield return new("silkie/wash", rule.Component, default, new SilkieWashTemplate(Center, 35 * direction), Center, 0);
            foreach (var water in silkieWaters ?? [])
                yield return new($"silkie/wash/water/{water.BirthOrder}", rule.Component, first.Activation,
                    new RectangleTemplate(10, 80), water.Actor.Position with { Y = 0 }, first.Rotation);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> SilkieMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsSilkie || !Active) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        foreach (var source in (rule.Component == "DustBluster" ? silkieDust : silkieWash).Take(rule.MaxCasts))
        {
            if (WindImmune(viewer, source.Activation)) continue;
            var direction = rule.Component == "DustBluster" ? GeryonKnockbackTemplate.Normalized(from - source.Origin)
                : new Vector3((float)Math.Sin(source.Rotation), 0, (float)Math.Cos(source.Rotation));
            if (direction == default) continue;
            var to = from + (rule.Component == "DustBluster" ? 16 : 35) * direction;
            yield return (from, to);
            from = to;
        }
    }

    private IEnumerable<BozjaHint> SilkieHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsSilkie || rule.Component is not ("DustBluster" or "WashOut")) yield break;
        if (SilkieMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
            yield return new("About to be knocked into danger!");
    }

    internal void PrepareSilkieOutputs()
    {
        if (IsSilkie && Active) _ = SilkieWater.Visible(Actors);
    }
}
