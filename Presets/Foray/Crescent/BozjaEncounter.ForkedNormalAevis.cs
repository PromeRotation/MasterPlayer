using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsForkedNormalAevis => Definition.Key == "FTMN1TwoHeadedAevis";
    internal bool HasForkedNormalAevisDrawing => IsForkedNormalAevis && Primary != null;
    internal bool HasForkedNormalStorm => forkedNormalStorms.Count != 0;
    private CrescentValidatedAoes forkedNormalAevisAoes = new();
    private readonly Dictionary<ulong, (uint Oid, Vector3 Position)> forkedNormalBalls = [];
    private readonly List<SuperiorFlightAoe> forkedNormalOrbs = [];
    private readonly List<(ulong Actor, DateTime Activation)> forkedNormalStorms = [];
    private readonly List<(ulong Actor, Vector3 Origin, DateTime Activation, float Rotation)> forkedNormalCurses = [];
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> forkedNormalAevisViews = [];

    private bool ForkedNormalAevisPull => Primary is { Actor.Targetable: true, Actor.InCombat: true }
        || CrescentEnemies(0x4C12).Any(a => a.Actor.Targetable && a.Actor.InCombat)
        || CrescentEnemies(0x4C13).Any(a => a.Actor.Targetable && a.Actor.InCombat);

    private void ClearForkedNormalAevis()
    {
        forkedNormalAevisAoes = new();
        forkedNormalBalls.Clear();
        forkedNormalOrbs.Clear();
        forkedNormalStorms.Clear();
        forkedNormalCurses.Clear();
        forkedNormalAevisViews.Clear();
    }

    private void ForkedNormalAevisCreated(BozjaActor actor)
    {
        if (IsForkedNormalAevis && actor.Actor.Oid is 0x4C16 or 0x4C17)
            forkedNormalBalls[actor.Actor.Id] = (actor.Actor.Oid, actor.Actor.Position with { Y = 0 });
    }

    private void ForkedNormalAevisDeath(ulong id)
    {
        if (!IsForkedNormalAevis) return;
        forkedNormalAevisAoes.RemoveActor(id);
        forkedNormalBalls.Remove(id);
    }

    private void BeginForkedNormalAevisRule(BozjaActor actor, BozjaRule rule)
    {
        if (rule.Component == "OrbExplosions") ForkedNormalAevisCreated(actor);
        if (actor.Cast != null) Start(actor, rule);
        if (actor.Actor.Dead && rule.Component is "TwoHeadedAevisAOEs" or "OrbExplosions")
            ForkedNormalAevisDeath(actor.Actor.Id);
        foreach (var status in actor.Statuses.OfType<ReplayStatus>())
        {
            if (rule.Component == "StormsBreathKnockback") ImmuneStatus(actor, status, true);
            if (rule.Component == "TimedCurseKnockback") ForkedNormalAevisStatus(actor, status, true);
        }
    }

    private bool StartForkedNormalAevis(BozjaActor actor, BozjaRule rule)
    {
        if (!IsForkedNormalAevis) return false;
        var cast = actor.Cast!;
        if (rule.Component == "TwoHeadedAevisAOEs" && ForkedNormalAevisCatalog.Shape(cast.ActionId) is { } shape)
            forkedNormalAevisAoes.Start(cast.ActionId, actor.Actor.Id, shape,
                ForkedNormalAevisCatalog.LocationTargeted(cast.ActionId) ? cast.Location : actor.Actor.Position,
                cast.Rotation ?? 0, Activation(actor), cast.EffectSeen, Now);
        if (cast.EffectSeen) return true;
        if (rule.Component == "StormsBreathKnockback")
        {
            forkedNormalStorms.Clear();
            forkedNormalStorms.Add((actor.Actor.Id, Activation(actor)));
        }
        if (rule.Component != "OrbExplosions") return true;
        var wanted = cast.ActionId switch { 50697 => 0x4C16u, 50698 => 0x4C17u, 47735 => 0u, _ => uint.MaxValue };
        if (wanted == uint.MaxValue) return true;
        forkedNormalOrbs.RemoveAll(a => Now > a.Activation);
        var activation = Activation(actor, 2);
        foreach (var (id, ball) in forkedNormalBalls.ToArray())
        {
            if (wanted != 0 && (ball.Oid != wanted || DistanceSquared(ball.Position, cast.Location) > 225)) continue;
            forkedNormalOrbs.Add(new(new CircleTemplate(15), ball.Position, 0, activation));
            forkedNormalBalls.Remove(id);
        }
        return true;
    }

    private bool FinishForkedNormalAevis(BozjaActor actor, BozjaRule rule, uint action)
    {
        if (!IsForkedNormalAevis) return false;
        if (rule.Component == "TwoHeadedAevisAOEs" && rule.Actions.Contains(action))
            forkedNormalAevisAoes.Finish(action, actor.Actor.Id, Activation(actor), actor.Cast!.EffectSeen, Now);
        if (rule.Component == "OrbExplosions" && rule.Actions.Contains(action))
            forkedNormalOrbs.RemoveAll(a => Now >= a.Activation);
        if (rule.Component == "StormsBreathKnockback" && action == 48243)
            forkedNormalStorms.RemoveAll(a => a.Actor == actor.Actor.Id);
        return true;
    }

    private void ForkedNormalAevisEffect(BozjaActor actor, uint action, uint sequence)
    {
        if (IsForkedNormalAevis && ForkedNormalAevisCatalog.Shape(action) != null)
            forkedNormalAevisAoes.Effect(action, actor.Actor.Id, sequence, Now);
    }

    private void ForkedNormalAevisStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsForkedNormalAevis || status.Id is not (5403 or 5404)) return;
        forkedNormalCurses.RemoveAll(a => a.Actor == actor.Actor.Id);
        if (gain)
            forkedNormalCurses.Add((actor.Actor.Id, actor.Actor.Position with { Y = 0 },
                status.ExpiresAt > Now ? status.ExpiresAt : Now.AddSeconds(13),
                status.Id == 5403 ? -MathF.PI / 2 : MathF.PI / 2));
    }

    private void UpdateForkedNormalAevis()
    {
        if (!IsForkedNormalAevis) return;
        forkedNormalAevisAoes.Prune(Now);
        forkedNormalOrbs.RemoveAll(a => Now > a.Activation.AddSeconds(1));
        forkedNormalCurses.RemoveAll(a => Now > a.Activation.AddSeconds(1));
    }

    private IEnumerable<BozjaAoe> ForkedNormalAevisVisible(BozjaRule rule)
    {
        if (!IsForkedNormalAevis) yield break;
        IEnumerable<SuperiorFlightAoe> aoes = rule.Component switch
        {
            "TwoHeadedAevisAOEs" => forkedNormalAevisAoes.Visible(Now, double.PositiveInfinity),
            "OrbExplosions" => forkedNormalOrbs,
            _ => [],
        };
        foreach (var aoe in aoes)
        {
            if (!forkedNormalAevisViews.TryGetValue(aoe, out var cast))
                forkedNormalAevisViews.Add(aoe, cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                    { ShapeOverride = aoe.Shape });
            yield return new(cast, false, true);
        }
    }

    private SuperiorFlightAoe[] ForkedNormalLandingAoes(DateTime activation)
        => forkedNormalAevisAoes.Visible(Now, double.PositiveInfinity).Concat(forkedNormalOrbs)
            .Where(a => Math.Abs((a.Activation - activation).TotalSeconds) <= 3).ToArray();

    private IEnumerable<BozjaZone> ForkedNormalAevisNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsForkedNormalAevis) yield break;
        if (rule.Component == "StormsBreathKnockback" && forkedNormalStorms.FirstOrDefault() is var storm
            && forkedNormalStorms.Count != 0 && !WindImmune(viewer, storm.Activation))
            yield return new("forkednormal/storm", rule.Component, storm.Activation,
                new CompoundKnockbackTemplate(Center, Center, 14, 20), Center, 0);
        if (rule.Component == "TimedCurseKnockback")
        {
            var curse = forkedNormalCurses.FirstOrDefault(a => a.Actor == viewer.Actor.Id);
            // The source override does not forward status events to GenericKnockback,
            // so this component never registers role/job/duty immunity.
            if (curse.Actor == 0) yield break;
            var (sin, cos) = Math.SinCos(curse.Rotation);
            var displacement = 20 * new Vector3((float)sin, 0, (float)cos);
            yield return new("forkednormal/curse", rule.Component, curse.Activation,
                new ForkedCurseLandingTemplate(Center, displacement, ForkedNormalLandingAoes(curse.Activation)), Center, 0);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> ForkedNormalAevisMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsForkedNormalAevis) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        if (rule.Component == "StormsBreathKnockback")
            foreach (var source in forkedNormalStorms)
            {
                if (WindImmune(viewer, source.Activation)) continue;
                var delta = from - Center;
                var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                if (length != 0) yield return (from, from + 14 * (delta * (1 / length)));
            }
        if (rule.Component == "TimedCurseKnockback")
            foreach (var source in forkedNormalCurses.Where(a => a.Actor == viewer.Actor.Id))
            {
                var (sin, cos) = Math.SinCos(source.Rotation);
                yield return (from, from + 20 * new Vector3((float)sin, 0, (float)cos));
            }
    }

    private IEnumerable<BozjaHint> ForkedNormalAevisHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsForkedNormalAevis) yield break;
        foreach (var movement in ForkedNormalAevisMovements(viewer, rule))
        {
            var unsafeLanding = !Arena.Contains(movement.To, 0);
            if (rule.Component == "TimedCurseKnockback")
            {
                var activation = forkedNormalCurses.First(a => a.Actor == viewer.Actor.Id).Activation;
                unsafeLanding |= ForkedNormalLandingAoes(activation).Any(a =>
                    DungeonSourceGeometry.Contains(a.Shape, a.Origin, a.Rotation, movement.To));
            }
            if (unsafeLanding)
            {
                yield return new("About to be knocked into danger!", true);
                yield break;
            }
        }
    }

    internal IEnumerable<BozjaActor> ForkedNormalAevisEnemies()
        => !HasForkedNormalAevisDrawing ? [] : CrescentEnemies(0x4C12).Concat(CrescentEnemies(0x4C13))
            .Where(a => !a.Destroyed);

    internal Vector3? ForkedNormalAevisProjectedMarker(Vector3 from, Vector3 to, float halfSize = 20)
    {
        if (Arena.Contains(to, 0)) return to;
        var direction = to - from;
        var length = MathF.Sqrt(direction.X * direction.X + direction.Z * direction.Z);
        if (length == 0) return null;
        direction /= length;
        var offset = from - Center;
        var inverseX = 1f / direction.X;
        var inverseZ = 1f / direction.Z;
        var tx1 = (-halfSize - offset.X) * inverseX;
        var tx2 = (halfSize - offset.X) * inverseX;
        var tz1 = (-halfSize - offset.Z) * inverseZ;
        var tz2 = (halfSize - offset.Z) * inverseZ;
        // Keep the source's ordered comparisons: MathF.Min/Max have different
        // NaN behavior when an axis-parallel ray starts exactly on a wall.
        static float Min(float x, float z) => x < z ? x : z;
        static float Max(float x, float z) => x > z ? x : z;
        var low = Min(Max(tx1, -float.Epsilon), Max(tx2, -float.Epsilon));
        var high = Max(Min(tx1, float.MaxValue), Min(tx2, float.MaxValue));
        low = Min(Max(tz1, low), Max(tz2, low));
        high = Max(Min(tz1, high), Min(tz2, high));
        var hit = float.MaxValue;
        if (low <= high)
        {
            if (low >= 0) hit = low;
            else if (high >= 0) hit = high;
        }
        return hit <= length ? from + hit * direction : null;
    }
}
