using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsForkedMagicExtreme => IsForkedAevis || Definition.Key is "FTME2SwordDancer" or "FTME3Necrophobia" or "FTME4Index";
    internal bool HasForkedMagicExtremeDrawing => IsForkedMagicExtreme && Primary != null;
    private CrescentValidatedAoes forkedMagicAoes = new();
    private readonly List<(ulong Actor, SuperiorFlightAoe Aoe)> forkedSwordTelegraphs = [];
    private readonly List<SuperiorFlightAoe> forkedDarkTreads = [];
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> forkedMagicViews = [];

    private void ClearForkedMagicExtreme()
    {
        ClearForkedAevis();
        forkedMagicAoes = new();
        forkedSwordTelegraphs.Clear();
        forkedDarkTreads.Clear();
        forkedMagicViews.Clear();
    }

    private bool StartForkedMagicExtreme(BozjaActor actor, BozjaRule rule)
    {
        if (!IsForkedMagicExtreme) return false;
        StartForkedAevis(actor, rule);
        var cast = actor.Cast!;
        if (rule.Component.EndsWith("AOEs", StringComparison.Ordinal)
            && ForkedMagicExtremeCatalog.Shape(Definition.Key, cast.ActionId) is { } shape)
            forkedMagicAoes.Start(cast.ActionId, actor.Actor.Id, shape, IsForkedAevis && ForkedAevisCatalog.LocationTargeted(cast.ActionId) ? cast.Location : actor.Actor.Position,
                cast.Rotation ?? 0, Activation(actor), cast.EffectSeen, Now);
        if (rule.Component == "DarkSurgeTreads" && cast.ActionId == 47500 && !cast.EffectSeen)
        {
            forkedDarkTreads.Clear();
            var rotation = cast.Rotation ?? 0;
            var (sin, cos) = Math.SinCos(rotation + MathF.PI / 2);
            var side = new Vector3((float)sin, 0, (float)cos);
            for (var i = 0; i < 2; ++i)
                foreach (var sign in new[] { 1f, -1f })
                    forkedDarkTreads.Add(new(ForkedMagicExtremeCatalog.DarkSurge,
                        (cast.Location with { Y = 0 }) + side * (10f * (i + 1) * sign),
                        rotation, Now.AddSeconds(4d + i * 2d), i == 0));
        }
        return true;
    }

    private bool FinishForkedMagicExtreme(BozjaActor actor, BozjaRule rule, uint action)
    {
        if (!IsForkedMagicExtreme) return false;
        if (rule.Component.EndsWith("AOEs", StringComparison.Ordinal)
            && rule.Actions.Contains(action))
            forkedMagicAoes.Finish(action, actor.Actor.Id, Activation(actor), actor.Cast!.EffectSeen, Now);
        if (IsForkedAevis && rule.Component == "IceFlameCross" && action == 47685) forkedAevisCross.Clear();
        if (rule.Component == "DarkSurgeTreads" && action == 47500) forkedDarkTreads.Clear();
        return true;
    }

    private void ForkedMagicExtremeEffect(BozjaActor caster, uint action, uint sequence)
    {
        if (IsForkedMagicExtreme && ForkedMagicExtremeCatalog.Shape(Definition.Key, action) != null)
            forkedMagicAoes.Effect(action, caster.Actor.Id, sequence, Now);
    }

    private void ForkedMagicExtremeDeath(ulong id)
    {
        if (IsForkedMagicExtreme) forkedMagicAoes.RemoveActor(id);
    }

    private void ForkedMagicExtremeTimeline(BozjaActor actor, ushort id)
    {
        if (!Active || Definition.Key != "FTME2SwordDancer" || id != 9710
            || actor.Actor.Oid is not (0x4D7F or 0x4D82 or 0x4D83 or 0x4D84 or 0x4D86)) return;
        GeometryTemplate? shape = actor.Actor.ModelState switch
        {
            0 => new DonutTemplate(10, 40),
            4 => new DonutTemplate(15, 40),
            5 => new DonutTemplate(20, 40),
            6 => new CircleTemplate(10),
            7 => new CircleTemplate(15),
            31 => new CircleTemplate(20),
            _ => null,
        };
        if (shape == null) return;
        forkedSwordTelegraphs.RemoveAll(p => p.Actor == actor.Actor.Id);
        forkedSwordTelegraphs.Add((actor.Actor.Id, new(shape, actor.Actor.Position with { Y = 0 }, 0, Now.AddSeconds(9d))));
    }

    private void UpdateForkedMagicExtreme()
    {
        if (!IsForkedMagicExtreme) return;
        UpdateForkedAevis();
        forkedMagicAoes.Prune(Now);
        forkedSwordTelegraphs.RemoveAll(p => Now > p.Aoe.Activation.AddSeconds(1d));
    }

    private IEnumerable<BozjaAoe> ForkedMagicExtremeVisible(BozjaRule rule)
    {
        if (!IsForkedMagicExtreme) yield break;
        IEnumerable<SuperiorFlightAoe> aoes = rule.Component switch
        {
            "TwoHeadedAevisAOEs" or "SwordDancerAOEs" or "NecrophobiaAOEs" or "IndexAOEs" => forkedMagicAoes.Visible(Now, double.PositiveInfinity),
            "IceFlameCross" => forkedAevisCross,
            "MahjongMechanics" => forkedMahjong,
            "DarkSurgeTreads" => forkedDarkTreads,
            "DancingSwordTelegraph" => forkedSwordTelegraphs.Select(p => p.Aoe),
            _ => [],
        };
        foreach (var aoe in aoes)
        {
            if (!forkedMagicViews.TryGetValue(aoe, out var cast))
                forkedMagicViews.Add(aoe, cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                    { ShapeOverride = aoe.Shape });
            yield return new(cast, aoe.Danger, aoe.Risky);
        }
    }

}
