using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsMateus => Definition.Key == "A11Mateus";
    internal bool HasMateusDrawing => IsMateus && Primary != null && !Completed;
    internal MateusIceSpiral MateusSpiral { get; } = new();
    internal MateusTowers MateusTowerState { get; } = new();
    internal MateusFroth MateusAir { get; } = new();
    internal MateusSphere MateusKite { get; } = new();
    private bool mateusFlashActive = true;
    private readonly Dictionary<uint, List<BozjaActor>> mateusEnemies = [];
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> mateusSpiralViews = new(ReferenceEqualityComparer.Instance);

    internal List<BozjaActor> MateusEnemies(uint oid)
    {
        if (!mateusEnemies.TryGetValue(oid, out var list))
            mateusEnemies.Add(oid, list = Actors.Values.Where(a => a.Actor.Oid == oid).ToList());
        return list;
    }

    private void ClearMateus()
    {
        if (IsMateus) Rushes.Clear();
        MateusSpiral.Clear();
        MateusTowerState.Clear();
        MateusAir.Clear();
        MateusKite.Clear();
        mateusEnemies.Clear();
        mateusSpiralViews.Clear();
        mateusFlashActive = true;
    }

    private void BeginMateusRule(BozjaRule rule, BozjaActor actor)
    {
        if (actor.NativeNpc)
        {
            MateusCreatedForRule(actor, rule);
            if (actor.Cast != null) Start(actor, rule);
        }
        if (rule.Component == "BlizzardSphere" && actor.ObservedTether.Id != 0)
            MateusTether(actor, actor.ObservedTether, false);
    }

    private void MateusCreated(BozjaActor actor)
    {
        if (!IsMateus) return;
        mateusEnemies.GetValueOrDefault(actor.Actor.Oid)?.Add(actor);
        if (!Active || !actor.NativeNpc) return;
        foreach (var rule in ActiveRules) MateusCreatedForRule(actor, rule);
    }

    private void MateusCreatedForRule(BozjaActor actor, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "IceSpiral": MateusSpiral.Created(actor.Actor.Oid, Now); break;
            case MateusTowers.COMPONENT: MateusTowerState.Created(actor.Actor.Oid, actor.Actor.Position with { Y = 0 }, Now); break;
            case "Froth": MateusAir.Created(actor.Actor.Oid, actor.Actor.Position with { Y = 0 }); break;
            case "FlashFreeze" when actor.Actor.Oid == 0x1F9D: mateusFlashActive = true; break;
        }
    }

    private void MateusDestroyed(BozjaActor actor)
    {
        if (!IsMateus) return;
        mateusEnemies.GetValueOrDefault(actor.Actor.Oid)?.Remove(actor);
        if (!Active || !actor.NativeNpc) return;
        MateusTowerState.Destroyed(actor.Actor.Oid, actor.Actor.Position);
        MateusAir.Destroyed(actor.Actor.Oid, actor.Actor.Position);
        if (actor.Actor.Oid == 0x1F9D) mateusFlashActive = false;
    }

    private void MateusEffect(BozjaActor actor, uint action)
    {
        if (!IsMateus) return;
        MateusSpiral.Effect(action);
        MateusTowerState.Effect(action, actor.Actor.Position);
    }

    private void MateusAnimation(ulong source, uint state)
    {
        if (!IsMateus || !Active || Actors.GetValueOrDefault(source) is not { } actor) return;
        MateusTowerState.Animation(actor.Actor.Oid, state, actor.Actor.Position with { Y = 0 }, Now);
    }

    private void MateusTether(BozjaActor source, (uint Id, ulong Target) tether, bool remove)
    {
        if (!IsMateus || !Active) return;
        var sourceInParty = Party.Any(p => p.Slot is >= 0 and < 64
            && Actors.GetValueOrDefault(p.EntityId) is { Actor.Dead: false } member && ReferenceEquals(member, source));
        MateusKite.Tether(source, tether.Id, Actors.GetValueOrDefault(tether.Target), sourceInParty, Now, remove);
    }

    internal (int Slot, Vector3 Position)[] MateusParty()
        => Party.Where(p => p.Slot is >= 0 and < 64)
            .Where(p => Actors.GetValueOrDefault(p.EntityId) is { Actor.Dead: false })
            .Select(p => (p.Slot, Actors[p.EntityId].Actor.Position)).ToArray();

    internal IEnumerable<BozjaCast> MateusCleaves(BozjaRule rule)
    {
        if (!IsMateus || !Active || rule.Kind != BozjaRuleKind.Cleave
            || rule.Component == "FlashFreeze" && !mateusFlashActive) yield break;
        foreach (var actor in MateusEnemies(rule.EnemyOid == 0 ? Definition.PrimaryOid : rule.EnemyOid))
        {
            if (actor.Actor.Dead || !actor.Actor.Targetable
                || rule.Component == "FlashFreeze" && actor.RawCast != null
                || Actors.GetValueOrDefault(actor.Actor.TargetId) is not { } target) continue;
            var delta = target.Actor.Position - actor.Actor.Position;
            yield return new(-actor.BirthOrder, rule, actor, actor.Actor.Position, MathF.Atan2(delta.X, delta.Z), default) { Target = target };
        }
    }

    private IEnumerable<BozjaAoe> MateusVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsMateus) yield break;
        if (rule.Component == "IceSpiral")
            foreach (var aoe in MateusSpiral.Visible())
            {
                if (!mateusSpiralViews.TryGetValue(aoe, out var view))
                    mateusSpiralViews.Add(aoe, view = new(++serial, rule, Primary!, aoe.Origin, 0, aoe.Activation) { ShapeOverride = aoe.Shape });
                yield return new(view, aoe.Danger, aoe.Risky);
            }
        if (rule.Component == "Froth" && viewer != null && MateusAir.Visible(viewer))
            for (var i = 0; i < MateusAir.Positions.Count; ++i)
                yield return new(new(-1L - i, rule, Primary!, MateusAir.Positions[i], 0, default), false, false, true);
    }

    private IEnumerable<BozjaHint> MateusHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsMateus) yield break;
        if (rule.Component == MateusTowers.COMPONENT)
            foreach (var hint in MateusTowerState.Hints(viewer.Actor.Position, MateusParty().Select(p => p.Position).ToArray())) yield return hint;
        if (rule.Component == "Froth" && MateusAir.Visible(viewer)) yield return new("Stand in an air bubble!");
        if (rule.Component == "BlizzardSphere" && MateusKite.Kite(viewer)) yield return new("Kite the add!");
        if (rule.Kind == BozjaRuleKind.Cleave && MateusCleaves(rule).Any(c => !ReferenceEquals(c.Target, viewer)
            && c.Contains(DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position))))
            yield return new("GTFO from cleave!");
    }

    private IEnumerable<BozjaZone> MateusNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsMateus) yield break;
        if (rule.Component == "IceSpiral")
            foreach (var aoe in MateusVisible(viewer, rule))
                yield return new($"mateus/spiral/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, 0);
        if (rule.Component == MateusTowers.COMPONENT)
            foreach (var zone in MateusTowerState.Navigation(viewer.Actor.Position, MateusParty().Select(p => p.Position).ToArray())) yield return zone;
        if (rule.Component == "Froth" && MateusAir.Navigation(viewer, Now) is { } air) yield return air;
        if (rule.Component == "BlizzardSphere")
            foreach (var zone in MateusKite.Navigation(viewer)) yield return zone;
        if (rule.Kind == BozjaRuleKind.Cleave)
            foreach (var cast in MateusCleaves(rule))
            {
                var origin = DungeonEncounter.QuantizedDungeonPosition(cast.Origin);
                if (!ReferenceEquals(cast.Target, viewer))
                    yield return new($"mateus/{rule.Component}/{cast.Generation}", rule.Component, default, cast.Shape, origin, cast.Rotation);
                else
                    foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64))
                    {
                        if (Actors.GetValueOrDefault(member.EntityId) is not { Actor.Dead: false } other || ReferenceEquals(other, viewer)) continue;
                        var delta = other.Actor.Position - cast.Origin;
                        yield return new($"mateus/{rule.Component}/{cast.Generation}/{member.Slot}", rule.Component, default,
                            new FanTemplate(100, 120f * (MathF.PI / 180f)), origin, MathF.Atan2(delta.X, delta.Z));
                    }
            }
        if (rule.Component != "Snowpierce" || Rushes.FirstOrDefault(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer)) is not { } bait) yield break;
        var cones = new List<BozjaZone>();
        foreach (var froth in MateusEnemies(0x1FA3))
        {
            var delta = froth.Actor.Position - bait.Source.Actor.Position;
            cones.Add(new("", rule.Component, bait.Activation,
                new FanTemplate(100, 2 * (float)Math.Asin(2.9f / MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z))),
                bait.Source.Actor.Position, MathF.Atan2(delta.X, delta.Z)));
        }
        if (cones.Count != 0)
            yield return new("mateus/snowpierce/froth", rule.Component, bait.Activation, new MateusSnowConesTemplate(cones.ToArray()), default, 0);
    }

    internal IEnumerable<BozjaActor> MateusDrawEnemies()
    {
        if (!HasMateusDrawing) yield break;
        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } primary) yield return primary;
        foreach (var oid in new uint[] { 0x1F9C, 0x2062, 0x1FA1, 0x1F9F, 0x1FA5, 0x1FA0 })
            foreach (var actor in MateusEnemies(oid))
                if (!actor.Destroyed && !actor.Actor.Dead && actor.Actor.Targetable) yield return actor;
    }

    internal IEnumerable<(int Slot, BozjaActor Actor, bool Danger)> MateusPriorityPlayers(BozjaActor viewer)
    {
        if (!IsMateus || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64))
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            var danger = Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Spread && ReferenceEquals(c.Target, actor));
            if (danger || Rushes.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor))
                || MateusKite.Active.Any(b => ReferenceEquals(b.Target, actor)))
                yield return (member.Slot, actor, danger);
        }
    }
}
