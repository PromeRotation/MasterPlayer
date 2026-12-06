using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsRhalgrDestroyer => Definition.Key == "A12Rhalgr";
    internal RhalgrDestroyerHand DestroyerHand { get; private set; } = new();
    internal RhalgrDestroyerShards DestroyerShards { get; private set; } = new();
    internal RhalgrDestroyerShock DestroyerShock { get; private set; } = new();
    internal RhalgrDestroyerBeacon? DestroyerBeacon { get; private set; }
    internal BozjaDelubrumTimeline? DestroyerTimeline { get; private set; }
    private readonly List<BozjaRule> destroyerRules = [];
    private readonly Dictionary<string, int> destroyerCounts = [];
    private readonly Dictionary<(BozjaRule Rule, int Index), BozjaCast> destroyerViews = [];
    private List<BozjaActor>? destroyerOrbs;
    private IReadOnlyList<BozjaActor> DestroyerOrbs
        => destroyerOrbs ??= Actors.Values.Where(a => a.Actor.Oid == 0x38D9).ToList();

    private void BeginDestroyer()
    {
        destroyerRules.AddRange(Definition.Rules);
        DestroyerTimeline = new(this);
        DestroyerTimeline.Begin();
    }

    private void ClearDestroyer()
    {
        DestroyerTimeline?.Stop();
        DestroyerTimeline = null;
        destroyerRules.Clear();
        destroyerCounts.Clear();
        destroyerViews.Clear();
        destroyerOrbs = null;
        DestroyerHand.Clear();
        DestroyerShards.Clear();
        DestroyerShock.Clear();
        DestroyerBeacon = null;
    }

    private void BeginDestroyerRule(BozjaRule rule, BozjaActor actor)
    {
        if (!actor.NativeNpc) return;
        if (rule.Component == "RhalgrBeaconShock")
            DestroyerShock.Created(actor.Actor.Id, actor.Actor.Oid, actor.Actor.Position, Now);
        if (actor.Cast != null) Start(actor, rule);
    }

    internal int DestroyerCount(string component) => component switch
    {
        "HandOfTheDestroyer" => DestroyerHand.NumCasts,
        "BrokenShards" => DestroyerShards.NumCasts,
        "RhalgrBeaconShock" => DestroyerShock.NumCasts,
        _ => destroyerCounts.GetValueOrDefault(component),
    };

    internal int DestroyerCasters(string component) => Casts.Count(c => c.Rule.Component == component);

    internal void ResetDestroyer(string component)
    {
        var rule = destroyerRules.Single(r => r.Component == component);
        destroyerRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        destroyerCounts.Remove(component);
        destroyerViews.Clear();
        switch (component)
        {
            case "HandOfTheDestroyer": DestroyerHand = new(); break;
            case "BrokenShards": DestroyerShards = new(); break;
            case "RhalgrBeaconShock": DestroyerShock = new(); break;
            case "RhalgrBeaconKnockback": DestroyerBeacon = null; break;
        }
        destroyerRules.Add(rule);
        foreach (var actor in Actors.Values) BeginDestroyerRule(rule, actor);
    }

    private void DestroyerCreated(BozjaActor actor)
    {
        if (!IsRhalgrDestroyer) return;
        if (actor.Actor.Oid == 0x38D9) destroyerOrbs?.Add(actor);
        if (Active && actor.NativeNpc)
            DestroyerShock.Created(actor.Actor.Id, actor.Actor.Oid, actor.Actor.Position, Now);
    }

    private void DestroyerDestroyed(BozjaActor actor)
    {
        if (!IsRhalgrDestroyer) return;
        destroyerOrbs?.Remove(actor);
        if (Active && actor.NativeNpc) DestroyerShock.Destroyed(actor.Actor.Oid);
    }

    private bool StartDestroyer(BozjaActor actor, BozjaRule rule)
    {
        if (!IsRhalgrDestroyer || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "HandOfTheDestroyer": DestroyerHand.Start(spell.ActionId, spell.Location, spell.Rotation ?? 0, Activation(actor)); break;
            case "BrokenShards": DestroyerShards.Start(spell.ActionId, Activation(actor)); break;
            case "RhalgrBeaconKnockback": DestroyerBeacon = new(spell.Location, Activation(actor)); break;
        }
        return true;
    }

    private bool FinishDestroyer(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsRhalgrDestroyer) return false;
        if (rule.Kind == BozjaRuleKind.Spread)
        {
            if (rule.Actions.Contains(spell.ActionId))
            {
                var index = Casts.FindIndex(c => c.Rule == rule && c.Target?.Actor.Id == spell.TargetId);
                if (index >= 0)
                {
                    Casts.RemoveAt(index);
                    destroyerCounts[rule.Component] = DestroyerCount(rule.Component) + 1;
                }
            }
            return true;
        }
        if (rule.Kind != BozjaRuleKind.Artillery) return false;
        if (actor.NativeNpc)
            switch (rule.Component)
            {
                case "HandOfTheDestroyer": DestroyerHand.Finish(spell.ActionId); break;
                case "RhalgrBeaconShock": DestroyerShock.Finish(actor.Actor.Id, spell.ActionId); break;
            }
        return true;
    }

    private void DestroyerEffect(BozjaActor actor, uint action)
    {
        if (!IsRhalgrDestroyer) return;
        foreach (var rule in destroyerRules)
        {
            if (rule.Kind != BozjaRuleKind.Spread && rule.Actions.Contains(action))
                destroyerCounts[rule.Component] = destroyerCounts.GetValueOrDefault(rule.Component) + 1;
            if (rule.Component == "BrokenShards") DestroyerShards.Effect(action, actor.Actor.Position);
            if (rule.Component == "RhalgrBeaconShock") DestroyerShock.Effect(action);
        }
    }

    private void UpdateDestroyer()
    {
        if (!IsRhalgrDestroyer || !Active) return;
        if (Primary == null || PrimaryPhaseComplete(Primary))
        {
            Active = false;
            Completed = true;
            ClearDestroyer();
            Casts.Clear();
            return;
        }
        DestroyerTimeline?.Update();
    }

    private IEnumerable<BozjaAoe> DestroyerVisible(BozjaRule rule)
    {
        if (!IsRhalgrDestroyer) yield break;
        IEnumerable<SuperiorFlightAoe> list = rule.Component switch
        {
            "HandOfTheDestroyer" => DestroyerHand.Aoes,
            "BrokenShards" => DestroyerShards.Aoes,
            "RhalgrBeaconShock" => DestroyerShock.Entries.Select(e => e.Aoe),
            _ => [],
        };
        var index = 0;
        foreach (var aoe in list)
        {
            var key = (rule, index++);
            if (!destroyerViews.TryGetValue(key, out var view) || view.Origin != aoe.Origin
                || view.Rotation != aoe.Rotation || view.Activation != aoe.Activation || view.Shape != aoe.Shape)
                destroyerViews[key] = view = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                    { ShapeOverride = aoe.Shape };
            yield return new(view, aoe.Danger, aoe.Risky);
        }
    }

    private IEnumerable<BozjaZone> DestroyerNavigation(BozjaRule rule)
    {
        if (!IsRhalgrDestroyer) yield break;
        foreach (var aoe in DestroyerVisible(rule))
            yield return new($"destroyer/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Component == "RhalgrBeaconKnockback" && DestroyerBeacon is { } kb)
            yield return new("destroyer/beacon", rule.Component, DateTime.MaxValue,
                kb.Navigation(DestroyerOrbs.Select(a => a.Actor.Position).ToArray()), Center, 0);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> DestroyerMovements(BozjaActor viewer)
    {
        if (!IsRhalgrDestroyer || !Active || DestroyerBeacon == null) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        if (DestroyerBeacon.Landing(from, viewer.Actor.HitboxRadius, ((AllianceArenaGeometry)Arena).Raycast) is { } to)
            yield return (from, to);
    }

    internal IEnumerable<(int Slot, Vector3 Point, bool Danger)> DestroyerPriorityPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsRhalgrDestroyer || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            var spread = ActiveRules.FirstOrDefault(r => r.Kind == BozjaRuleKind.Spread
                && Spreads(r).Any(c => ReferenceEquals(c.Target, actor)));
            var bait = ActiveRules.FirstOrDefault(r => r.Kind == BozjaRuleKind.CircleBait
                && CircleBaits(r).Any(c => ReferenceEquals(c.Target, actor)));
            // BossModule merges by highest priority independently of the
            // component order, which Reset changes during the encounter.
            if (ReferenceEquals(rule, spread ?? bait))
                yield return (member.Slot, ((AllianceArenaGeometry)Arena).MarkerPoint(actor.Actor.Position), spread != null);
        }
    }
}
