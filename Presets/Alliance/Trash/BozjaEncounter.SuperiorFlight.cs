using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsSuperiorFlight => Definition.Key == "A22SuperiorFlightUnits";
    internal bool HasSuperiorFlightDrawing => IsSuperiorFlight && Primary != null && !Completed;
    internal SuperiorFlightShield SuperiorShield { get; } = new();
    internal SuperiorFlightAoes SuperiorAoes { get; } = new();
    internal SuperiorFlightVoidzone SuperiorBombing { get; } = new(20409, 0x1EAEC8, 8, .6d);
    internal SuperiorFlightVoidzone SuperiorBarrage { get; } = new(20399, 0x1EB07B, 27, .9d);
    private SuperiorFlightLines? superiorLines;
    private SuperiorFlightBombingBait? superiorBait;
    internal SuperiorFlightLines SuperiorLines => superiorLines ??= new(Definition.Rules.Single(r => r.Component == "ManeuverHighPoweredLaser"));
    internal SuperiorFlightBombingBait SuperiorBait => superiorBait ??= new(Definition.Rules.Single(r => r.Component == "IncendiaryBombingBait"));
    internal BozjaActor? SuperiorBeta { get; private set; }
    internal BozjaActor? SuperiorChi { get; private set; }
    internal DateTime SuperiorRaidwideActivation { get; private set; }
    internal int SuperiorRaidwideCasts { get; private set; }
    internal string? SuperiorInputError { get; private set; }
    internal string? SuperiorLoadError { get; private set; }
    internal string? SuperiorOutputError { get; private set; }
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> superiorViews = new(ReferenceEqualityComparer.Instance);

    private void ClearSuperiorFlight()
    {
        SuperiorShield.Clear();
        SuperiorAoes.Clear();
        SuperiorBombing.Clear();
        SuperiorBarrage.Clear();
        superiorLines?.Clear();
        superiorBait?.Clear();
        superiorViews.Clear();
        SuperiorBeta = SuperiorChi = null;
        SuperiorRaidwideActivation = default;
        SuperiorRaidwideCasts = 0;
        SuperiorInputError = SuperiorOutputError = null;
        SuperiorLoadError = null;
    }

    private void UpdateSuperiorFlight()
    {
        // Module references are cached after the phase completion check.
        SuperiorBeta ??= Actors.Values.FirstOrDefault(a => a.Actor.Oid == 0x2E11);
        SuperiorChi ??= Actors.Values.FirstOrDefault(a => a.Actor.Oid == 0x2E12);
        SuperiorBombing.Update(Actors.Values);
        SuperiorBarrage.Update(Actors.Values);
    }

    private bool SuperiorComplete()
        => Primary is { } primary && (primary.Destroyed || primary.Actor.Dead)
            && (SuperiorBeta == null || SuperiorBeta.Destroyed || SuperiorBeta.Actor.Dead)
            && (SuperiorChi == null || SuperiorChi.Destroyed || SuperiorChi.Actor.Dead);

    private bool StartSuperiorFlight(BozjaActor actor, BozjaRule rule)
    {
        if (!IsSuperiorFlight || rule.Kind != BozjaRuleKind.SuperiorFlight) return false;
        var cast = actor.Cast!;
        switch (rule.Component)
        {
            case "IncendiaryBombing": SuperiorBombing.Start(cast.ActionId, actor, Activation(actor)); break;
            case "IncendiaryBarrage": SuperiorBarrage.Start(cast.ActionId, actor, Activation(actor)); break;
            case "IncendiaryBombingBait": SuperiorBait.Start(cast.ActionId); break;
            case "ManeuverMissileCommand":
                if (cast.ActionId == 20413) SuperiorRaidwideActivation = Activation(actor, 2.1d);
                break;
            case "HighOrderExplosiveBlastCross":
            case "SharpTurn":
            case "SlidingSwipe":
                SuperiorAoes.Start(cast.ActionId, cast.Location, cast.Rotation ?? 0, Now,
                    BurnRawTotal(actor.RawCast!) + .3f - actor.RawElapsed);
                break;
        }
        return true;
    }

    private bool FinishSuperiorFlight(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (!IsSuperiorFlight || rule.Kind != BozjaRuleKind.SuperiorFlight) return false;
        if (rule.Component == "IncendiaryBombing") SuperiorBombing.Finish(cast.ActionId, actor.Actor.Id);
        if (rule.Component == "IncendiaryBarrage") SuperiorBarrage.Finish(cast.ActionId, actor.Actor.Id);
        return true;
    }

    private void SuperiorEffect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        if (!IsSuperiorFlight) return;
        SuperiorAoes.Effect(action);
        SuperiorLines.Effect(action, caster, target, Actors.GetValueOrDefault(target), Now);
        var location = Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? default;
        SuperiorBombing.Effect(action, location, Now);
        SuperiorBarrage.Effect(action, location, Now);
        if (action == 20414)
        {
            SuperiorRaidwideActivation = default;
            ++SuperiorRaidwideCasts;
        }
    }

    private int SuperiorSlot(BozjaActor actor)
        => Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;

    private void SuperiorTether(BozjaActor actor, (uint Id, ulong Target) tether)
    {
        if (!IsSuperiorFlight || !Active || actor.IsPet || tether.Id != 7) return;
        var slot = SuperiorSlot(actor);
        CheckSuperiorInputSlot(slot);
        SuperiorShield.Tether(slot, tether.Id, Actors.GetValueOrDefault(tether.Target));
    }

    private void SuperiorStatus(BozjaActor actor, ReplayStatus status, bool gained)
    {
        if (!IsSuperiorFlight || !Active || Primary == null || actor.IsPet || status.Id is not (2288 or 2289 or 2290)) return;
        var slot = SuperiorSlot(actor);
        // A missing cached Beta/Chi makes Gain a no-op before array access.
        if (gained && (status.Id == 2289 && SuperiorBeta == null || status.Id == 2290 && SuperiorChi == null)) return;
        CheckSuperiorInputSlot(slot);
        SuperiorShield.Status(slot, status.Id, gained, Primary, SuperiorBeta, SuperiorChi);
    }

    private void CheckSuperiorInputSlot(int slot)
    {
        if (slot < 24) return;
        SuperiorInputError = $"ShieldProtocol source alliance slot out of range: {slot}";
        throw new IndexOutOfRangeException(SuperiorInputError);
    }

    private bool BeginSuperiorShield(BozjaActor actor)
    {
        try
        {
            if (actor.ObservedTether.Target != 0) SuperiorTether(actor, actor.ObservedTether);
            if (!actor.IsPet)
                foreach (var status in actor.Statuses.OfType<ReplayStatus>()) SuperiorStatus(actor, status, true);
            return true;
        }
        catch (IndexOutOfRangeException) when (SuperiorInputError != null)
        {
            // BossModuleManager isolates an exception during phase activation:
            // retire this module, without replaying the failed cold callback.
            var error = SuperiorInputError;
            if (Primary != null)
            {
                retired.Add(Primary);
                pending.Remove(Primary);
            }
            Primary = null;
            Active = false;
            Casts.Clear();
            ClearSuperiorFlight();
            SuperiorLoadError = error;
            return false;
        }
    }

    internal void PrepareSuperiorOutputs(BozjaActor viewer)
    {
        if (!IsSuperiorFlight) return;
        _ = SuperiorBombing.Visible(Actors);
        _ = SuperiorBarrage.Visible(Actors);
        SuperiorOutputError = SuperiorBombing.Error ?? SuperiorBarrage.Error;
        if (ViewerSlot(viewer) is < 0 or >= 24)
            SuperiorOutputError ??= $"ShieldProtocol queried viewer slot out of range: {ViewerSlot(viewer)}";
    }

    private IEnumerable<BozjaAoe> SuperiorVisible(BozjaRule rule)
    {
        if (!IsSuperiorFlight || rule.Kind != BozjaRuleKind.SuperiorFlight) yield break;
        var list = rule.Component switch
        {
            "IncendiaryBombing" => SuperiorBombing.Visible(Actors).AsEnumerable(),
            "IncendiaryBarrage" => SuperiorBarrage.Visible(Actors).AsEnumerable(),
            "HighOrderExplosiveBlastCross" => SuperiorAoes.Crosses,
            "SharpTurn" => SuperiorAoes.Turns,
            "SlidingSwipe" => SuperiorAoes.VisibleSwipes(),
            _ => [],
        };
        var index = 0;
        foreach (var aoe in list)
        {
            if (rule.Component is "IncendiaryBombing" or "IncendiaryBarrage")
            {
                var generation = -100000L - Array.IndexOf(Definition.Rules, rule) * 10000L - index++;
                yield return new(new(generation, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation) { ShapeOverride = aoe.Shape }, aoe.Danger, aoe.Risky);
                continue;
            }
            if (!superiorViews.TryGetValue(aoe, out var view))
                superiorViews.Add(aoe, view = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation) { ShapeOverride = aoe.Shape });
            yield return new(view, aoe.Danger, aoe.Risky);
        }
    }

    private IEnumerable<BozjaHint> SuperiorHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsSuperiorFlight) yield break;
        if (rule.Component == "ShieldProtocol" && SuperiorShield.WrongBoss(ViewerSlot(viewer), Actors.GetValueOrDefault(viewer.Actor.TargetId)))
            yield return new($"Target {SuperiorShield.AssignedBoss[ViewerSlot(viewer)]!.Actor.Name}!");
        if (rule.Component == "IncendiaryBombingBait")
            foreach (var hint in SuperiorBait.Hints(viewer, Members())) yield return hint;
        if (rule.Component == "ManeuverHighPoweredLaser")
            foreach (var hint in SuperiorLines.Hints(viewer)) yield return hint;
    }

    private IEnumerable<BozjaZone> SuperiorNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsSuperiorFlight || rule.Kind != BozjaRuleKind.SuperiorFlight) yield break;
        foreach (var aoe in SuperiorVisible(rule).Where(a => a.Risky))
            yield return new($"superior/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Component == "SlidingSwipe" && SuperiorAoes.Swipes.Count >= 2)
            yield return new("superior/swipe/center", rule.Component, SuperiorAoes.Swipes[0].Activation,
                new SuperiorFlightCenterTemplate(Center), Center, 0);
        if (rule.Component == "IncendiaryBombingBait" && SuperiorBait.Navigation(viewer) is { } bait) yield return bait;
        if (rule.Component == "ManeuverHighPoweredLaser")
            foreach (var zone in SuperiorLines.Navigation(viewer, Members())) yield return zone;
    }

    internal IEnumerable<BozjaActor> SuperiorEnemies()
    {
        if (!HasSuperiorFlightDrawing) yield break;
        foreach (var actor in new[] { Primary, SuperiorBeta, SuperiorChi })
            if (actor is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true }) yield return actor;
    }

    internal int? SuperiorTargetPriority(BozjaActor viewer, ReplayActorState target)
        => IsSuperiorFlight && Active && Actors.GetValueOrDefault(target.Id) is { } actor
            ? SuperiorShield.Priority(ViewerSlot(viewer), actor) : null;

    internal IEnumerable<(int Slot, BozjaActor Actor, bool Danger)> SuperiorPriorityPlayers(BozjaActor viewer)
    {
        if (!IsSuperiorFlight || !Active) yield break;
        foreach (var member in Party)
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            var spread = Casts.Any(c => c.Rule.Component == "AntiPersonnelMissile" && !c.Target!.Actor.Dead && ReferenceEquals(c.Target, actor));
            var precision = Casts.Any(c => c.Rule.Component == "PrecisionGuidedMissile" && !c.Source.Actor.Dead && ReferenceEquals(c.Target, actor));
            if (spread || precision || SuperiorLines.Active().Any(b => ReferenceEquals(b.Target, actor)) || SuperiorBait.IsTarget(actor))
                yield return (member.Slot, actor, spread);
        }
    }
}
