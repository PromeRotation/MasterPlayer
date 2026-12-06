using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsScourgeOfMind => Definition.PrimaryOid == 0x46B5;
    internal bool IsOnTheHunt => Definition.Key == "CE114OnTheHunt";
    internal bool IsFamiliarTactics => Definition.Key == "CE201FamiliarTactics";
    internal bool IsAlabasterGuardian => Definition.Key == "CE204AlabasterGuardian";
    internal bool IsWhatGoesAround => Definition.Key == "CE209WhatGoesAround";
    internal CrescentFireIceTraps CrescentTraps { get; private set; } = new();
    internal CrescentHuntPredictions CrescentHunt { get; private set; } = new();
    internal CrescentBladePatterns CrescentPatterns { get; private set; } = new();
    internal CrescentMovingBlades CrescentBlades { get; } = new();
    internal CrescentValidatedAoes CrescentValidated { get; private set; } = new();
    internal CrescentOppositeSlashes CrescentSlashes { get; private set; } = new();
    private readonly Dictionary<BozjaActor, SuperiorFlightAoe> crescentLiveViews = [];
    private static readonly GeometryTemplate crescentHalf40 = new FanTemplate(40, 2f * (90f * (MathF.PI / 180f)));

    private void ClearCrescentNext()
    {
        CrescentTraps = new();
        CrescentHunt = new();
        CrescentPatterns = new();
        CrescentBlades.Reset();
        CrescentValidated = new();
        CrescentSlashes = new();
        crescentLiveViews.Clear();
    }

    private void BeginCrescentNextRule(BozjaRule rule, BozjaActor actor)
    {
        if (rule.Component == "UnbowedSpirit") _ = CrescentEnemies(0x4BDA);
        if (rule.Component == "AlabasterAdds") _ = CrescentEnemies(0x4BBF);
        if (rule.Component is "FireIceTrap" or "BrightPulse")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                CrescentNextStatus(actor, status, true);
        if (rule.Component == "AetherialRay" && actor.ObservedTether.Target != 0)
            CrescentCETether(actor, actor.ObservedTether);
    }

    private void CrescentNextStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (IsScourgeOfMind)
            CrescentTraps.Status(actor, status, gain, ViewerSlot(actor), Now);
        if (IsOnTheHunt && gain && status.Id == 2193 && actor.Actor.Oid == 0x46DE)
            CrescentHunt.Status(actor, Now);
    }

    private void StartCrescentNext(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        if (IsScourgeOfMind && rule.Component == "FireIceTrap") CrescentTraps.Start(actor);
        if (IsOnTheHunt && rule.Component == "Shockwave" && cast.ActionId == 41412)
            CrescentRaidwides[rule] = Activation(actor, .8f);
        if (IsFamiliarTactics && rule.Component == "BladePatterns")
            CrescentPatterns.Start(actor, Activation(actor), Now);
        if (IsAlabasterGuardian && rule.Component == "AlabasterSlashes" && cast.ActionId is 0xB83E or 0xB83F)
            CrescentSlashes.Start(actor, Activation(actor), Now, cast.ActionId == 0xB83E ? 0xB841u : 0xB840u,
                crescentHalf40, crescentHalf40, 2.2d);
        if (rule.Component is "AlabasterAOEs" or "WhatGoesAroundAOEs"
            && CrescentNextCatalog.ValidatedShape(cast.ActionId) is { } shape)
            CrescentValidated.Start(cast.ActionId, actor.Actor.Id, shape,
                cast.ActionId == 0xB83D ? cast.Location : actor.Actor.Position,
                cast.Rotation ?? 0, Activation(actor), cast.EffectSeen, Now);
    }

    private void FinishCrescentNext(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (IsScourgeOfMind && rule.Component == "FireIceTrap") CrescentTraps.Finish(cast.ActionId);
        if (IsFamiliarTactics && rule.Component == "BladePatterns")
            CrescentPatterns.Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
        if (rule.Component is "AlabasterAOEs" or "WhatGoesAroundAOEs")
            CrescentValidated.Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
    }

    private void CrescentNextEffect(BozjaActor actor, uint action, uint sequence)
    {
        if (IsOnTheHunt) CrescentHunt.Effect(action);
        if (IsFamiliarTactics)
        {
            CrescentBlades.Effect(actor, action, Now);
            if (CrescentBladePatterns.ShapeFor(action) != null)
                CrescentPatterns.Effect(action, actor.Actor.Id, sequence, Now);
        }
        if ((IsAlabasterGuardian || IsWhatGoesAround)
            && Definition.Rules.Any(rule => rule.Component is "AlabasterAOEs" or "WhatGoesAroundAOEs"
                && rule.Actions.Contains(action)))
            CrescentValidated.Effect(action, actor.Actor.Id, sequence, Now);
        if (IsAlabasterGuardian && action is 0xB83E or 0xB83F or 0xB840 or 0xB841)
            CrescentSlashes.Effect(action, actor.Actor.Id, sequence, Now);
    }

    private void CrescentNextRemoved(ulong id)
    {
        if (IsFamiliarTactics)
        {
            CrescentBlades.RemoveActor(id);
            CrescentPatterns.RemoveActor(id);
        }
        if (IsAlabasterGuardian || IsWhatGoesAround)
        {
            CrescentValidated.RemoveActor(id);
            CrescentSlashes.RemoveActor(id);
        }
    }

    private void UpdateCrescentNext()
    {
        if (IsFamiliarTactics) CrescentPatterns.Prune(Now);
        if (IsAlabasterGuardian || IsWhatGoesAround) CrescentValidated.Prune(Now);
        if (IsAlabasterGuardian) CrescentSlashes.Prune(Now);
    }

    private BozjaActor[] CrescentLiveBlades()
        => CrescentBlades.Live(CrescentEnemies(0x4BDA), Actors, Now);

    private IEnumerable<SuperiorFlightAoe> CrescentNextVisible(BozjaRule rule, BozjaActor? viewer)
    {
        switch (rule.Component)
        {
            case "FireIceTrap":
                return CrescentTraps.Visible(viewer == null ? -1 : ViewerSlot(viewer));
            case "AetherialRay": return CrescentHunt.Rays;
            case "BrightPulse": return CrescentHunt.Pulses;
            case "BladePatterns": return CrescentPatterns.Visible(Now);
            case "AlabasterAOEs": return CrescentValidated.Visible(Now, .25d);
            case "WhatGoesAroundAOEs": return CrescentValidated.Visible(Now, double.PositiveInfinity);
            case "AlabasterSlashes": return CrescentSlashes.Visible(Now);
            case "UnbowedSpirit":
                var live = CrescentLiveBlades();
                foreach (var old in crescentLiveViews.Keys.Where(a => !live.Contains(a)).ToArray()) crescentLiveViews.Remove(old);
                return live.Select(actor =>
                {
                    // Moving views change position each frame; never mutate an
                    // already-published cast retained by the drawing adapter.
                    if (!crescentLiveViews.TryGetValue(actor, out var aoe) || aoe.Origin != (actor.Actor.Position with { Y = 0 }))
                        crescentLiveViews[actor] = aoe = new(new CircleTemplate(4), actor.Actor.Position with { Y = 0 }, 0, default) { Danger = true };
                    return aoe;
                });
            default: return [];
        }
    }

    private IEnumerable<BozjaZone> CrescentNextNavigation(BozjaRule rule)
    {
        if (IsFamiliarTactics && rule.Component == "UnbowedSpirit")
        {
            var live = CrescentLiveBlades();
            foreach (var blade in live)
            {
                var position = blade.Actor.Position with { Y = 0 };
                yield return new($"crescent/blade/{blade.BirthOrder}", rule.Component, default, new CircleTemplate(5.5f), position, 0);
                var movement = CrescentBlades.Movement(blade);
                var lengthSq = movement.X * movement.X + movement.Z * movement.Z;
                if (lengthSq > .0001f)
                {
                    var inverse = 1f / MathF.Sqrt(lengthSq);
                    yield return new($"crescent/blade/{blade.BirthOrder}/ahead", rule.Component, default,
                        new CrescentBladeCapsuleTemplate(position, new(movement.X * inverse, movement.Z * inverse)), position, 0);
                }
            }
            if (live.Length != 0)
                yield return Preference("blades", rule, new(Center, Definition.SampleRadius,
                    live.Select(a => a.Actor.Position with { Y = 0 }).ToArray(), [], null), 10);
        }
        if (IsFamiliarTactics && rule.Component == "BladePatterns")
        {
            var aoes = CrescentPatterns.Visible(Now).ToArray();
            var risky = aoes.Where(a => a.Risky).Select(a => new BozjaZone("", "", a.Activation, a.Shape, a.Origin, a.Rotation)).ToArray();
            if (risky.Length != 0)
                yield return Preference("patterns", rule, new(Center, Definition.SampleRadius, [], risky, null), 20);
            if (CrescentPatterns.Pending.FirstOrDefault().Action == 47543)
            {
                var stage = aoes.LastOrDefault(a => !a.Risky);
                yield return Preference("impact", rule, new(Center, Definition.SampleRadius, [], risky,
                    stage == null ? null : new("", "", stage.Activation, stage.Shape, stage.Origin, stage.Rotation),
                    RequireStage: true), 40);
            }
        }
        if (IsWhatGoesAround && rule.Component == "WhatGoesAroundAOEs"
            && CrescentValidated.Pending.Any(p => p.Action == 0xB84C))
            yield return Preference("rim", rule, new(Center, Definition.SampleRadius, [], [], null, Rim: true), 5);
    }

    private BozjaZone Preference(string key, BozjaRule rule, CrescentPreferenceTemplate shape, int priority)
        => new("crescent/preference/" + key, rule.Component, default, shape, Center, 0, Goal: true, GoalPriority: priority);

    private IEnumerable<BozjaZone> CrescentHostPreferences(BozjaZone[] raw)
    {
        var goals = raw.Where(z => z.Goal && z.Shape is CrescentPreferenceTemplate).ToArray();
        if (goals.Length <= 1)
        {
            foreach (var goal in goals) yield return goal;
            yield break;
        }
        // Source adds weights; the MP solver takes the highest priority.
        // Disjoint combinations preserve the exact sum without changing the
        // solver or giving a weak preference the force of a forbidden zone.
        var sources = goals.Select(z => (CrescentPreferenceTemplate)z.Shape!).ToArray();
        for (var mask = 1; mask < (1 << goals.Length); ++mask)
        {
            var priority = 0;
            for (var i = 0; i < goals.Length; ++i)
                if ((mask & (1 << i)) != 0) priority += goals[i].GoalPriority;
            yield return new("crescent/preference/combined/" + mask, goals[0].Component, default,
                new CrescentPreferenceTemplate(Center, Definition.SampleRadius, [], [], null, Sources: sources, Mask: mask),
                Center, 0, Goal: true, GoalPriority: priority);
        }
    }
}
