using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCrescentAppalling => Definition.Key == "CE203AppallingBehavior";
    internal CrescentChainSchedule CrescentChain { get; private set; } = new();
    internal CrescentChainGuide CrescentChainGuide { get; private set; } = new();
    internal CrescentAppallingAoes CrescentAppalling { get; private set; } = new();
    internal CrescentRouletteGrid CrescentRoulette { get; private set; } = new();
    private readonly Dictionary<(string Component, int Key), BozjaCast> crescentAppallingViews = [];

    private void ClearCrescentAppalling()
    {
        CrescentChain = new();
        CrescentChainGuide = new();
        CrescentAppalling = new();
        CrescentRoulette = new();
        crescentAppallingViews.Clear();
    }

    private void StartCrescentAppalling(BozjaActor actor, BozjaRule rule)
    {
        if (!IsCrescentAppalling) return;
        var activation = Activation(actor);
        if (rule.Component == "AppallingAOEs")
        {
            CrescentChain.Start(actor.Cast!.ActionId);
            CrescentChainGuide.Start(actor.Cast.ActionId);
            var action = actor.Cast.ActionId;
            if (action == 0xC26D) activation = Activation(actor, 6.3d);
            else if (action == 0xC26E) activation = Activation(actor, 12.7d);
            CrescentAppalling.Start(actor, activation, Now);
        }
        if (rule.Component == "DeathRouletteGrid")
            CrescentRoulette.Start(actor, Activation(actor, 14.38f), Primary!.Actor.Id, Actors);
    }

    private void BeginCrescentAppallingRule(BozjaRule rule, BozjaActor actor)
    {
        var cast = actor.Cast;
        var tether = actor.ObservedTether;
        switch (rule.Component)
        {
            case "ChainSchedule":
                if (cast != null) CrescentChain.Start(cast.ActionId);
                if (tether.Id != 0) CrescentChain.Tether(actor, tether.Id, tether.Target, Actors);
                break;
            case "ChainSafeGuide":
                if (cast != null) CrescentChainGuide.Start(cast.ActionId);
                if (tether.Id != 0) CrescentChainGuide.Tether(tether.Id);
                break;
            case "AppallingAOEs":
                if (cast != null)
                {
                    var activation = Activation(actor);
                    if (cast.ActionId == 0xC26D) activation = Activation(actor, 6.3d);
                    else if (cast.ActionId == 0xC26E) activation = Activation(actor, 12.7d);
                    CrescentAppalling.Start(actor, activation, Now);
                }
                if (tether.Id != 0) CrescentAppalling.Tether(actor, tether.Id);
                break;
            case "DeathRouletteGrid":
                if (cast != null) CrescentRoulette.Start(actor, Activation(actor, 14.38f), Primary!.Actor.Id, Actors);
                break;
            default:
                if (cast != null) Start(actor, rule);
                break;
        }
    }

    private void FinishCrescentAppalling(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (IsCrescentAppalling && rule.Component == "AppallingAOEs")
            CrescentAppalling.Finish(actor.Actor.Id, cast);
    }

    private void CrescentAppallingEffect(BozjaActor actor, uint action, uint sequence, ushort? rotation)
    {
        if (!IsCrescentAppalling) return;
        // Source components receive events in activation order: guide observes
        // the old schedule before the AOE component consumes its instruction.
        CrescentChainGuide.Effect(action, sequence, CrescentChain, Center, Now);
        var angle = (rotation ?? 0) * (float)(1d / 65535 * 2 * Math.PI) - MathF.PI;
        CrescentAppalling.Effect(actor, action, sequence, angle);
        CrescentRoulette.Effect(action, sequence, Now, Primary!.Actor.Id, Actors);
    }

    private void CrescentAppallingTether(BozjaActor actor, (uint Id, ulong Target) tether)
    {
        if (!Active || !IsCrescentAppalling) return;
        CrescentChain.Tether(actor, tether.Id, tether.Target, Actors);
        CrescentChainGuide.Tether(tether.Id);
        CrescentAppalling.Tether(actor, tether.Id);
    }

    private void CrescentAppallingAnimation(ulong id, uint state)
    {
        if (!Active || !IsCrescentAppalling || !Actors.TryGetValue(id, out var actor)) return;
        CrescentChain.Animation(actor, state);
        CrescentRoulette.Animation(actor, state);
    }

    private void UpdateCrescentAppalling()
    {
        if (!IsCrescentAppalling) return;
        CrescentAppalling.Update(CrescentChain, Center, Now);
        CrescentRoulette.Update(Now);
    }

    private BozjaCast AppallingView(BozjaRule rule, int key, GeometryTemplate shape, Vector3 origin, float rotation, DateTime activation)
    {
        var id = (rule.Component, key);
        if (!crescentAppallingViews.TryGetValue(id, out var cast))
            cast = new(++serial, rule, Primary!, origin, rotation, activation) { ShapeOverride = shape };
        else if (cast.Origin != origin || cast.Rotation != rotation || cast.Activation != activation || !Equals(cast.Shape, shape))
            cast = cast with { Origin = origin, Rotation = rotation, Activation = activation, ShapeOverride = shape };
        crescentAppallingViews[id] = cast;
        return cast;
    }

    private IEnumerable<BozjaAoe> CrescentAppallingLiveViews(BozjaRule rule)
    {
        if (!IsCrescentAppalling) yield break;
        if (rule.Component == "ElectricBoundary")
            yield return new(AppallingView(rule, 0, new DonutTemplate(19.5f, 25), Center, 0, default), false, true);
        if (rule.Component == "AppallingAOEs")
            foreach (var view in CrescentAppalling.Views(CrescentChain, Actors, Now, false))
                yield return new(AppallingView(rule, view.Key, view.Shape, view.Origin, view.Rotation, view.Activation), view.Danger, view.Risky);
        if (rule.Component == "DeathRouletteGrid")
            foreach (var view in CrescentRoulette.Views(Now, Primary!.Actor.Id, Actors))
                yield return new(AppallingView(rule, view.Key, view.Shape, Center, view.Rotation, view.Activation), true, true);
    }

    private IEnumerable<BozjaZone> CrescentAppallingNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsCrescentAppalling) yield break;
        if (rule.Component == "AppallingAOEs")
            foreach (var view in CrescentAppalling.Views(CrescentChain, Actors, Now, true))
                yield return new("crescent/appalling/" + view.Key, rule.Component, view.Activation,
                    view.Shape, view.Origin, view.Rotation);
        if (rule.Component != "ChainSafeGuide") yield break;
        if (CrescentChainGuide.Kick(viewer, Now) is { } kick)
            yield return new("crescent/chain/kick", rule.Component, Now, new CircleTemplate(1.5f), kick, 0);
        if (CrescentChainGuide.Preparing)
            yield return new("crescent/chain/prep", rule.Component, default, new CircleTemplate(4), Center, 0, Goal: true, GoalPriority: 20);
        if (CrescentChainGuide.Target(CrescentChain, Center) is not { } target) yield break;
        yield return new("crescent/chain/guide", rule.Component, default, new CircleTemplate(1), target, 0, Goal: true, GoalPriority: 30);
        if (CrescentChain.Entry(CrescentChainGuide.Resolved) is { Kind: 0xC273 } entry)
            yield return new("crescent/chain/circle", rule.Component,
                CrescentAppalling.InstructionActivation(CrescentChainGuide.Resolved) ?? Now,
                new CircleTemplate(30), entry.Position, 0);
    }

    private IEnumerable<string> CrescentAppallingHints(BozjaRule rule)
    {
        if (IsCrescentAppalling && rule.Component == "DeathRouletteGrid" && CrescentRoulette.Armed)
            yield return "Death roulette: watch the polar grid";
    }

    internal IEnumerable<(string Key, Vector3 Point, float Radius)> CrescentAppallingGuides()
    {
        if (!Active || !IsCrescentAppalling) yield break;
        if (CrescentChainGuide.Preparing) yield return ("prep", Center, 4);
        if (CrescentChainGuide.Target(CrescentChain, Center) is { } target) yield return ("target", target, 1);
    }
}
