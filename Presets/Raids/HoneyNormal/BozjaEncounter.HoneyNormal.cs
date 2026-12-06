using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsHoneyNormal => Definition == HoneyNormalCatalog.Definition;
    private readonly List<BozjaActor> honeyHearts = [];
    private readonly List<BozjaCast> honeySplinters = [];
    private readonly Dictionary<long, ulong> honeyTowerMasks = [];
    internal DateTime HoneyLiveActivation { get; private set; }
    internal ulong HoneyForbiddenSoakers { get; private set; }

    private void ClearHoneyNormal()
    {
        honeyHearts.Clear();
        honeySplinters.Clear();
        honeyTowerMasks.Clear();
        HoneyLiveActivation = default;
        HoneyForbiddenSoakers = 0;
    }

    private bool StartHoneyNormal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsHoneyNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        if (rule.Component == "HoneyBLive")
            // Source uses NPCRemainingTime, not Action.CastTimeExtra.
            HoneyLiveActivation = Activation(actor, 8.3f);
        return true;
    }

    private bool FinishHoneyNormal(BozjaRule rule, ReplayCast spell)
    {
        if (!IsHoneyNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        if (rule.Component == "Splinter" && spell.ActionId == 37230) honeySplinters.Clear();
        return true;
    }

    private void HoneyTimeline(BozjaActor actor, ushort id)
    {
        if (IsHoneyNormal && actor.Actor.Oid == 0x422C && id == 0x11D3) honeyHearts.Add(actor);
    }

    private void HoneyDestroyed(BozjaActor actor)
    {
        if (IsHoneyNormal && actor.Actor.Oid == 0x422C) honeyHearts.Remove(actor);
    }

    private void HoneyEffect(BozjaActor caster, uint action, Vector3? position)
    {
        if (!IsHoneyNormal) return;
        if (action == 37244) honeyHearts.Remove(caster);
        if (action == 39550) HoneyLiveActivation = default;
        if (action == 37229 && position is { } point)
            honeySplinters.Add(new(++serial, Definition.Rules.Single(r => r.Component == "Splinter"),
                caster, point with { Y = 0 }, 0, Now.AddSeconds(5d)) { ShapeOverride = new CircleTemplate(8) });
        if (action == 37224)
        {
            var first = SeekerBaits.FindIndex(b => b.Rule.Component == "HoneyedBreeze");
            if (first >= 0) SeekerBaits.RemoveAt(first);
        }
    }

    private void HoneyIcon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (!IsHoneyNormal || !Active || icon != 230 || Primary == null) return;
        SeekerBaits.Add(new(++serial, Definition.Rules.Single(r => r.Component == "HoneyedBreeze"),
            Primary, Actors.GetValueOrDefault(targetId) ?? actor, 0, Now.AddSeconds(5d)));
    }

    private void UpdateHoneyNormal()
    {
        if (!IsHoneyNormal) return;
        SeekerBaits.RemoveAll(b => b.Target.Actor.Dead);
        if (Towers.Length == 0) return;
        // Fracture deliberately indexes the compact alive main-party array.
        // GenericTowers later reads this mask by the original party slot.
        HoneyForbiddenSoakers = 0;
        var compact = Party.Where(p => p.Slot is >= 0 and < 8).OrderBy(p => p.Slot)
            .Select(p => Actors.GetValueOrDefault(p.EntityId)).OfType<BozjaActor>()
            .Where(a => !a.Actor.Dead).ToArray();
        for (var i = 0; i < compact.Length; ++i)
            if (compact[i].Statuses.Any(s => s?.Id is 3918 or 3919))
                HoneyForbiddenSoakers |= 1UL << i;
        var towers = Towers;
        foreach (var key in honeyTowerMasks.Keys.Where(k => !towers.Any(t => t.Generation == k)).ToArray())
            honeyTowerMasks.Remove(key);
        foreach (var tower in towers) honeyTowerMasks[tower.Generation] = HoneyForbiddenSoakers;
    }

    private bool HoneyCanSoak(BozjaCast tower, BozjaActor actor)
    {
        var slot = ViewerSlot(actor);
        // A newly started tower has an empty mask until the next Update.
        return slot < 0 || (honeyTowerMasks.GetValueOrDefault(tower.Generation) & (1UL << slot)) == 0;
    }

    private IEnumerable<BozjaAoe> HoneyVisible(BozjaRule rule)
    {
        if (!IsHoneyNormal) yield break;
        if (rule.Component == "SweetheartsN")
            for (var i = 0; i < honeyHearts.Count; ++i)
            {
                var heart = honeyHearts[i];
                yield return new(new(-i - 1, rule, heart, heart.Actor.Position with { Y = 0 },
                    heart.Actor.Rotation, default) { ShapeOverride = new BozjaCapsuleTemplate(1, 3) }, false, true);
            }
        if (rule.Component == "Splinter")
            foreach (var cast in honeySplinters) yield return new(cast, false, true);
    }

    private IEnumerable<BozjaZone> HoneyNavigation(BozjaRule rule)
    {
        if (!IsHoneyNormal) yield break;
        if (rule.Component == "SweetheartsN" && honeyHearts.Count > 0)
        {
            var future = honeyHearts.Select(h => new BozjaZone("", "", default,
                new BozjaCapsuleTemplate(1, 3), h.Actor.Position with { Y = 0 }, h.Actor.Rotation)).ToArray();
            var imminent = honeyHearts.Select(h => new BozjaZone("", "", default,
                new CircleTemplate(1), h.Actor.Position with { Y = 0 }, 0)).ToList();
            imminent.Add(new("", "", default, new CircleTemplate(Primary!.Actor.HitboxRadius), Center, 0));
            yield return new("honey/hearts/future", rule.Component, Now.AddSeconds(1.5d), new MokoUnionTemplate(future), default, 0);
            yield return new("honey/hearts/imminent", rule.Component, default, new MokoUnionTemplate([.. imminent]), default, 0);
        }
        if (rule.Component == "Splinter")
            foreach (var cast in honeySplinters)
                yield return new($"honey/splinter/{cast.Generation}", rule.Component, cast.Activation, cast.Shape, cast.Origin, 0);
    }
}
