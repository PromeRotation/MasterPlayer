using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsForkedAevis => Definition.Key == "FTME1TwoHeadedAevis";
    private readonly List<SuperiorFlightAoe> forkedAevisCross = [];
    private readonly List<SuperiorFlightAoe> forkedMahjong = [];
    private readonly Dictionary<ulong, bool> forkedMahjongColors = [];
    private bool ForkedAevisPull => Primary is { Actor.Targetable: true, Actor.InCombat: true }
        || CrescentEnemies(0x4C19).Any(a => a.Actor.Targetable && a.Actor.InCombat)
        || CrescentEnemies(0x4C1A).Any(a => a.Actor.Targetable && a.Actor.InCombat);

    private void ClearForkedAevis()
    {
        if (!IsForkedAevis) return;
        forkedAevisCross.Clear();
        forkedMahjong.Clear();
        forkedMahjongColors.Clear();
        crescentEnemies.Clear();
    }

    private void StartForkedAevis(BozjaActor actor, BozjaRule rule)
    {
        if (!IsForkedAevis || rule.Component != "IceFlameCross" || actor.Cast!.EffectSeen) return;
        forkedAevisCross.Clear();
        for (var i = 0; i < 4; ++i)
            forkedAevisCross.Add(new(ForkedAevisCatalog.Cross, actor.Actor.Position with { Y = 0 },
                (actor.Cast.Rotation ?? 0) + i * (90f * (MathF.PI / 180f)), Activation(actor)));
    }

    private void ForkedAevisTether(BozjaActor source, (uint Id, ulong Target) tether)
    {
        if (!IsForkedAevis || !Active || tether.Id != 0x19B) return;
        if (source.Actor.Oid == 0x4C1B) forkedMahjongColors[tether.Target] = true;
        else if (source.Actor.Oid == 0x4C1C) forkedMahjongColors[tether.Target] = false;
    }

    private void ForkedAevisIcon(BozjaActor actor, uint icon)
    {
        if (!IsForkedAevis || !Active || icon is < 0x2D2 or > 0x2D5) return;
        var index = (int)(icon - 0x2D2 + 1);
        var delay = index == 1 ? 0d : 11.5d + (4 - index) * .5d;
        var activation = Now.AddSeconds(delay);
        var point = actor.Actor.Position with { Y = 0 };
        forkedMahjong.Add(new(new CircleTemplate(15), point, 0, activation, index == 1) { Danger = true });
        var oid = forkedMahjongColors.GetValueOrDefault(actor.Actor.Id) ? 0x4C1Fu : 0x4C20u;
        foreach (var conduit in CrescentEnemies(oid))
        {
            if (conduit.Destroyed || conduit.Actor.Dead || DistanceSquared(conduit.Actor.Position, point) > 225) continue;
            forkedMahjong.Add(new(new FanTemplate(60, 60f * (MathF.PI / 180f)), conduit.Actor.Position with { Y = 0 },
                conduit.Actor.Rotation, activation));
        }
    }

    private void UpdateForkedAevis()
    {
        if (!IsForkedAevis) return;
        forkedMahjong.RemoveAll(a => Now > a.Activation.AddSeconds(1d));
        if (forkedMahjongColors.Count > 32) forkedMahjongColors.Clear();
    }

    internal IEnumerable<BozjaActor> ForkedMagicEnemies()
    {
        if (!HasForkedMagicExtremeDrawing) yield break;
        if (IsForkedAevis)
        {
            foreach (var actor in CrescentEnemies(0x4C19).Concat(CrescentEnemies(0x4C1A)).Where(a => !a.Destroyed))
                yield return actor;
        }
        else if (Primary is { Destroyed: false } primary) yield return primary;
    }
}
