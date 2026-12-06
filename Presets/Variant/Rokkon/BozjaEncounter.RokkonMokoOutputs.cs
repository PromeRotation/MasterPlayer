using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private IEnumerable<BozjaAoe> MokoVisible(BozjaRule rule)
    {
        if (!IsRokkonMoko) yield break;
        if (rule.Component == "ArenaChange" && mokoBorder is { } border) yield return new(border, false);
        if (rule.Component == "Giri" && mokoGiri.FirstOrDefault() is { } giri) yield return new(giri, false);
        if (rule.Component is "Explosion" or "UpwellFirst")
        {
            var casts = mokoSnapshots.Where(c => c.Rule == rule).ToArray();
            var different = casts.Length > 1 && casts[0].Rotation != casts[1].Rotation;
            for (var i = 0; i < Math.Min(casts.Length, rule.Component == "Explosion" ? 2 : int.MaxValue); ++i)
                yield return new(casts[i], rule.Component == "UpwellFirst" || i == 0,
                    rule.Component != "Explosion" || i == 0 || different);
        }
        if (rule.Component == "Spiritflames")
            foreach (var flame in mokoFlames)
                yield return new(new(flame.BirthOrder, rule, flame, flame.Actor.Position with { Y = 0 },
                    flame.Actor.Rotation, default) { ShapeOverride = new BozjaCapsuleTemplate(2.4f, 6) }, false);
        foreach (var aoe in mokoPublished.GetValueOrDefault(rule.Component) ?? []) yield return aoe;
    }

    private IEnumerable<BozjaZone> MokoNavigation(BozjaRule rule)
    {
        if (!IsRokkonMoko) yield break;
        if (rule.Component == "YamaKagura")
        {
            var casts = mokoSnapshots.Where(c => c.Rule == rule).ToArray();
            if (casts.Length != 0)
                yield return new("moko/yama", rule.Component, casts[0].Activation,
                    new MokoUnionTemplate(casts.Select(c => new BozjaZone("", "", default,
                        new MokoSpearTemplate(40, -7, 2.5f), c.Origin, c.Rotation)).ToArray()), default, 0);
            yield break;
        }
        if (rule.Component == "Spiritflames")
        {
            if (mokoFlames.Count == 0) yield break;
            var positions = mokoFlames.Select(a => a.Actor.Position with { Y = 0 }).ToArray();
            // Preserve the source's two whole-list unions and their order.
            yield return new("moko/flames/future", rule.Component, Now.AddSeconds(1.5d),
                new MokoUnionTemplate(mokoFlames.Select(a => new BozjaZone("", "", default,
                    new BozjaCapsuleTemplate(2.4f, 6), a.Actor.Position with { Y = 0 }, a.Actor.Rotation)).ToArray()), default, 0);
            yield return new("moko/flames/imminent", rule.Component, default, new CircleTemplate(2.4f), default, 0, Union: positions);
            yield break;
        }
        foreach (var aoe in MokoVisible(rule).Where(a => a.Risky))
            yield return new($"moko/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> MokoMovements(BozjaActor viewer)
    {
        if (!IsRokkonMoko || !Active) yield break;
        var from = viewer.Actor.Position;
        foreach (var cast in mokoSnapshots.Where(c => c.Rule.Component == "YamaKagura"))
        {
            if (WindImmune(viewer, cast.Activation)) continue;
            if (!cast.Contains(from)) continue;
            var (sin, cos) = Math.SinCos(cast.Rotation);
            var to = from + new Vector3((float)sin, 0, (float)cos) * 33;
            yield return (from, to);
            from = to;
        }
    }

    private IEnumerable<BozjaHint> MokoHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsRokkonMoko || rule.Component != "YamaKagura") yield break;
        if (MokoMovements(viewer).Any(m => !Arena.Contains(m.To, 0)
            || Casts.Any(c => c.Rule.Component == "GhastlyGrasp" && c.Contains(m.To))))
            yield return new("About to be knocked into danger!");
    }
}
