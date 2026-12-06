using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Scripting;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCrescentCursed => Definition.Key == "CE212CursedResurgence";
    internal CrescentMagicBarrier CrescentBarrier { get; private set; } = new();
    private CrescentValidatedAoes crescentCursedAoes = new();
    private readonly Dictionary<ulong, DateTime> crescentMovingGas = [];
    private readonly HashSet<(uint Sequence, uint Action, ulong Actor)> crescentGasEvents = [];
    private readonly HashSet<ulong> crescentCatchingResolved = [];
    private readonly Dictionary<(string Component, BozjaActor Actor), BozjaCast> crescentCursedLiveViews = [];
    private SuperiorFlightAoe[]? crescentCursedBoundary;
    private Vector3 crescentCauterizeOrigin;
    private float crescentCauterizeRotation;
    private DateTime crescentCatchingActivation;
    internal int CrescentMovingGasNumCasts { get; private set; }
    internal int CrescentCatchingNumCasts { get; private set; }

    private void ClearCrescentCursed()
    {
        CrescentBarrier = new();
        crescentCursedAoes = new();
        crescentMovingGas.Clear();
        crescentGasEvents.Clear();
        crescentCatchingResolved.Clear();
        crescentCursedLiveViews.Clear();
        crescentCursedBoundary = null;
        crescentCatchingActivation = default;
        CrescentMovingGasNumCasts = CrescentCatchingNumCasts = 0;
    }

    private void BeginCrescentCursedRule(BozjaRule rule, BozjaActor actor)
    {
        if (IsCrescentCursed && rule.Component == "MagicBarrierDirectionalParry")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                CrescentBarrier.Status(actor, status, true, Now);
    }

    private void StartCrescentCursed(BozjaActor actor, BozjaRule rule)
    {
        if (!IsCrescentCursed) return;
        var cast = actor.Cast!;
        if (rule.Component == "CursedResurgenceAOEs" && CrescentCursedCatalog.ShapeFor(cast.ActionId) is { } shape)
            crescentCursedAoes.Start(cast.ActionId, actor.Actor.Id, shape, actor.Actor.Position,
                cast.Rotation ?? 0, Activation(actor), cast.EffectSeen, Now);
        if (rule.Component == "CauterizedNecrohaze" && cast.ActionId == 0xBC89)
        {
            crescentCauterizeOrigin = actor.Actor.Position with { Y = 0 };
            crescentCauterizeRotation = cast.Rotation ?? 0;
            crescentCatchingActivation = Activation(actor, 1d);
            crescentCatchingResolved.Clear();
        }
    }

    private void FinishCrescentCursed(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (IsCrescentCursed && rule.Component == "CursedResurgenceAOEs")
            crescentCursedAoes.Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
    }

    private void CrescentCursedEffect(BozjaActor actor, uint action, uint sequence)
    {
        if (!IsCrescentCursed) return;
        if (CrescentCursedCatalog.ShapeFor(action) != null) crescentCursedAoes.Effect(action, actor.Actor.Id, sequence, Now);
        if (action == 0xBC8B)
        {
            crescentCatchingResolved.Add(actor.Actor.Id);
            ++CrescentCatchingNumCasts;
        }
        if (action == 0xBC94) crescentMovingGas.Clear();
        if (action is 0xBC8C or 0xBC8D
            && (sequence == 0 || crescentGasEvents.Add((sequence, action, actor.Actor.Id))))
        {
            crescentMovingGas[actor.Actor.Id] = Now.AddSeconds(.9d);
            ++CrescentMovingGasNumCasts;
        }
    }

    internal void CrescentCursedPlayerEffect(NativeActionEffectEvent effect)
    {
        if (Active && IsCrescentCursed && Actors.GetValueOrDefault(effect.SourceId) is { } source)
            CrescentBarrier.Effect(source, effect.ActionType, effect.GlobalSequence, effect.Targets,
                effect.RawEffects, Actors, Now);
    }

    private void UpdateCrescentCursed()
    {
        if (!IsCrescentCursed) return;
        crescentCursedAoes.Prune(Now);
        foreach (var id in crescentMovingGas.Where(p => Now > p.Value).Select(p => p.Key).ToArray())
            crescentMovingGas.Remove(id);
        if (crescentCatchingActivation != default && Now > crescentCatchingActivation.AddSeconds(1d))
        {
            crescentCatchingActivation = default;
            crescentCatchingResolved.Clear();
        }
    }

    private void CrescentCursedDeath(ulong id)
    {
        if (!IsCrescentCursed) return;
        crescentCursedAoes.RemoveActor(id);
        crescentMovingGas.Remove(id);
        CrescentBarrier.Reset(id);
    }

    private IEnumerable<SuperiorFlightAoe> CrescentCursedVisible(BozjaRule rule)
    {
        if (!IsCrescentCursed) return [];
        if (rule.Component == "CursedResurgenceAOEs") return crescentCursedAoes.Visible(Now, double.PositiveInfinity);
        if (rule.Component != "NecrohazeBoundary") return [];
        return crescentCursedBoundary ??= Enumerable.Range(0, 4).Select(i =>
        {
            var normal = CrescentMagicBarrier.Direction(i * 90f * (MathF.PI / 180f));
            var origin = Center + new Vector3(normal.X, 0, normal.Y) * 19.25f;
            return new SuperiorFlightAoe(new RectangleTemplate(1.5f, 40), origin,
                MathF.Atan2(normal.Y, -normal.X), default) { Danger = true };
        }).ToArray();
    }

    private IEnumerable<BozjaAoe> CrescentCursedLiveViews(BozjaRule rule)
    {
        if (!IsCrescentCursed) yield break;
        IEnumerable<BozjaActor> actors = rule.Component switch
        {
            "ZombieGas" => CrescentEnemies(0x4C47).Where(a => !a.Destroyed && !a.Actor.Dead),
            "CauterizedNecrohaze" when crescentCatchingActivation != default => CrescentEnemies(0x4C47)
                .Where(a => !a.Destroyed && !a.Actor.Dead && !crescentCatchingResolved.Contains(a.Actor.Id)
                    && MasterPlayer.Mechanics.Dungeons.DungeonSourceGeometry.Contains(
                        RayRectangleTemplate.Symmetric(11, 40), crescentCauterizeOrigin, crescentCauterizeRotation, a.Actor.Position)),
            "MovingNecrohaze" => crescentMovingGas.Keys.Select(id => Actors.GetValueOrDefault(id))
                .OfType<BozjaActor>().Where(a => !a.Destroyed && !a.Actor.Dead),
            _ => [],
        };
        foreach (var actor in actors)
        {
            var origin = actor.Actor.Position with { Y = 0 };
            var rotation = rule.Component == "MovingNecrohaze" ? 0 : actor.Actor.Rotation;
            var activation = rule.Component == "CauterizedNecrohaze" ? crescentCatchingActivation
                : rule.Component == "MovingNecrohaze" ? Now : default;
            var key = (rule.Component, actor);
            if (!crescentCursedLiveViews.TryGetValue(key, out var cast))
            {
                GeometryTemplate shape = rule.Component == "CauterizedNecrohaze" ? RayRectangleTemplate.Symmetric(10, 30)
                    : new CircleTemplate(rule.Component == "MovingNecrohaze" ? 5.5f : 5f);
                cast = new(++serial, rule, actor, origin, rotation, activation) { ShapeOverride = shape };
            }
            if (cast.Origin != origin || cast.Rotation != rotation || cast.Activation != activation)
                cast = cast with { Origin = origin, Rotation = rotation, Activation = activation };
            crescentCursedLiveViews[key] = cast;
            yield return new(cast, rule.Component == "CauterizedNecrohaze", true);
        }
    }

    private IEnumerable<BozjaZone> CrescentCursedNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsCrescentCursed) yield break;
        if (rule.Component == "ZombieGas")
            foreach (var aoe in CrescentCursedLiveViews(rule))
                yield return new("crescent/zombie/" + aoe.Cast.Generation, rule.Component, default,
                    aoe.Cast.Shape, aoe.Cast.Origin, 0, Obstacle: true);
        if (rule.Component != "MagicBarrierDirectionalParry") yield break;
        foreach (var barrier in CrescentEnemies(0x4C48).Where(a => !a.Destroyed && !a.Actor.Dead))
        {
            if (!CrescentBarrier.States.TryGetValue(barrier.Actor.Id, out var state)) continue;
            var forbidden = state & 15;
            if (forbidden == 15) continue;
            foreach (var (bit, degrees) in new (int, float)[] { (1, 0), (4, 90), (2, 180), (8, 270) })
                if ((forbidden & bit) != 0)
                    yield return new($"crescent/barrier/{barrier.BirthOrder}/{bit}", rule.Component, DateTime.MaxValue,
                        new FanTemplate(100, MathF.PI / 2), barrier.Actor.Position, barrier.Actor.Rotation + degrees * (MathF.PI / 180f));
            var safe = 15 & ~forbidden;
            if (!CrescentMagicBarrier.Single(safe)) continue;
            var facing = CrescentMagicBarrier.Direction(barrier.Actor.Rotation);
            var direction = safe switch { 1 => facing, 2 => -facing, 4 => new(facing.Y, -facing.X), _ => new Vector2(-facing.Y, facing.X) };
            yield return new($"crescent/barrier/goal/{barrier.BirthOrder}", rule.Component, default,
                new CircleTemplate(4), barrier.Actor.Position + new Vector3(direction.X, 0, direction.Y) * 8, 0,
                Goal: true, GoalPriority: 20);
        }
    }

    internal int? CrescentCursedTargetPriority(BozjaActor viewer, ReplayActorState actor)
    {
        if (!IsCrescentCursed) return TargetPriority(actor);
        if (actor.Oid == 0x4C46 && CrescentEnemies(0x4C48).Any(a => !a.Destroyed && !a.Actor.Dead)) return -2;
        if (actor.Oid != 0x4C48 || !CrescentBarrier.States.TryGetValue(actor.Id, out var state)) return null;
        var forbidden = state & 15;
        return forbidden == 15 || (forbidden & CrescentMagicBarrier.SideAt(viewer.Actor.Position, actor)) != 0 ? -2 : 1;
    }

    private IEnumerable<BozjaHint> CrescentCursedHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsCrescentCursed || rule.Component != "MagicBarrierDirectionalParry") yield break;
        var target = CrescentEnemies(0x4C48).FirstOrDefault(a => !a.Actor.Dead && !a.Destroyed
            && a.Actor.Targetable && a.Actor.Id == viewer.Actor.TargetId);
        if (target != null && CrescentBarrier.States.TryGetValue(target.Actor.Id, out var state)
            && ((state & 15 | state >> 4 & 15) & GuardAttackSide(viewer, target)) != 0)
            yield return new("Attack target from unshielded side!");
    }

    internal IEnumerable<(string Key, Vector3[] Points, bool Active)> CrescentCursedArcs()
    {
        if (!Active || !IsCrescentCursed) yield break;
        foreach (var actor in CrescentEnemies(0x4C48).Where(a => !a.Actor.Dead && !a.Destroyed && a.Actor.Targetable))
        {
            if (!CrescentBarrier.States.TryGetValue(actor.Actor.Id, out var state)) continue;
            foreach (var (bit, degrees) in new (int, float)[] { (1, 0), (2, 180), (4, 90), (8, 270) })
            {
                if ((state & bit) == 0) continue;
                var direction = actor.Actor.Rotation + degrees * (MathF.PI / 180f);
                var points = Enumerable.Range(0, 13).Select(i =>
                {
                    var d = CrescentMagicBarrier.Direction(direction - MathF.PI / 4 + i * (MathF.PI / 24));
                    return actor.Actor.Position + new Vector3(d.X, 0, d.Y) * 1.5f;
                }).ToArray();
                yield return ($"crescent/barrier/arc/{actor.BirthOrder}/{bit}", points, true);
            }
        }
    }
}
