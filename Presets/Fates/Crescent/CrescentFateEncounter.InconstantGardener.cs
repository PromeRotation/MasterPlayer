using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Fates;

internal sealed partial class CrescentFateEncounter
{
    private sealed class GardenerMarchState
    {
        internal readonly List<(float Dir, float Duration, DateTime Activation)> PendingMoves = [];
        internal DateTime ForcedEnd;
    }

    internal readonly record struct GardenerMoveSegment(Vector3 From, Vector3 To, float Direction);

    private const float GardenerMarchSpeed = 6.6f;
    private const float GardenerMarchDuration = 2.0f;
    private const float GardenerFiveDegRad = 5f * (MathF.PI / 180f);
    private static readonly CircleTemplate GardenerForbiddenCircle = new(1.5f);

    private readonly List<CrescentFateActor> gardenerSeeds = [];
    private readonly List<CrescentFateCast> gardenerBursts = [];
    private readonly HashSet<uint> gardenerBurstSequences = [];
    private readonly Dictionary<ulong, GardenerMarchState> gardenerMarchStates = [];

    private void ClearInconstantGardener()
    {
        gardenerSeeds.Clear();
        gardenerBursts.Clear();
        gardenerBurstSequences.Clear();
        gardenerMarchStates.Clear();
    }

    private void GardenerActorCreated(CrescentFateActor actor, CrescentFateRule? only = null)
    {
        if (Definition.Name != "InconstantGardener") return;
        if (only != null && only.Kind != CrescentFateRuleKind.GardenerBurst) return;
        if (actor.Actor.Oid == 0x4C43u)
            gardenerSeeds.Add(actor);
    }

    private void GardenerActorRemoved(CrescentFateActor actor)
    {
        if (Definition.Name != "InconstantGardener" || actor.Actor.Oid != 0x4C43u) return;
        gardenerSeeds.Remove(actor);
        gardenerBursts.RemoveAll(a => a.Source.Actor.Id == actor.Actor.Id);
    }

    private void GardenerActorDeath(ulong actorId)
    {
        if (Definition.Name != "InconstantGardener") return;
        gardenerBursts.RemoveAll(a => a.Source.Actor.Id == actorId);
    }

    private void StartGardenerBurst(CrescentFateActor source, CrescentFateRule rule)
    {
        if (source.Cast is not { } cast || source.EventHappened) return;
        if (cast.ActionId == 48032u)
        {
            var activation = Activation(source, 3.5d);
            foreach (var seed in gardenerSeeds)
                if (GardenerDistSqXZ(source.Actor.Position, seed.Actor.Position) <= 0.25f)
                {
                    gardenerBursts.RemoveAll(a => a.Source.Actor.Id == seed.Actor.Id);
                    gardenerBursts.Add(new(++nextId, seed, rule, 48033u, seed.Actor.Position, 0f, activation, cast.StartedAt));
                }
        }
        else if (cast.ActionId == 48033u)
        {
            var activation = Activation(source);
            gardenerBursts.RemoveAll(a => a.Source.Actor.Id == source.Actor.Id || GardenerDistSqXZ(a.Origin, source.Actor.Position) <= 0.25f);
            gardenerBursts.Add(new(++nextId, source, rule, 48033u, source.Actor.Position, 0f, activation, cast.StartedAt));
        }
        gardenerBursts.Sort(static (l, r) => l.Activation.CompareTo(r.Activation));
    }

    private void EffectGardenerBurst(uint action, ulong sourceId, Vector3 sourcePos, uint globalSequence)
    {
        if (action != 48033u || (globalSequence != 0 && !gardenerBurstSequences.Add(globalSequence)))
            return;
        gardenerBursts.RemoveAll(a => a.Source.Actor.Id == sourceId || GardenerDistSqXZ(a.Origin, sourcePos) <= 0.25f);
    }

    private void GardenerStatus(CrescentFateActor actor, ReplayStatus status, bool gain, CrescentFateRule? only = null)
    {
        if (Definition.Name != "InconstantGardener") return;
        if (only != null && only.Kind != CrescentFateRuleKind.GardenerMarch) return;
        var kind = status.Id switch
        {
            5142u => 0, // Forward
            5143u => 2, // AboutFace
            1257u => 4, // ForcedMarch
            3629u => 5, // ForcedNPCs
            _ => -1,
        };
        if (kind < 0) return;
        if (!gardenerMarchStates.TryGetValue(actor.Actor.Id, out var st))
        {
            st = new();
            gardenerMarchStates[actor.Actor.Id] = st;
        }
        if (kind >= 4)
        {
            st.ForcedEnd = gain ? status.ExpireOrFallback(now) : default;
            return;
        }
        var dir = kind * (MathF.PI * 0.5f);
        if (gain)
        {
            st.PendingMoves.Add((dir, GardenerMarchDuration, status.ExpireOrFallback(now)));
            st.PendingMoves.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
        }
        else
        {
            for (var i = 0; i < st.PendingMoves.Count; ++i)
                if (MathF.Abs(st.PendingMoves[i].Dir - dir) < 1e-4f)
                {
                    st.PendingMoves.RemoveAt(i);
                    break;
                }
        }
    }

    internal List<GardenerMoveSegment> GardenerForcedMovements(ReplayActorState player)
    {
        var result = new List<GardenerMoveSegment>();
        if (!Active || Definition.Name != "InconstantGardener"
            || !gardenerMarchStates.TryGetValue(player.Id, out var st))
            return result;

        var from = player.Position;
        var dir = player.Rotation;
        if (st.ForcedEnd > now)
        {
            var dist = GardenerMarchSpeed * (float)(st.ForcedEnd - now).TotalSeconds;
            var (sin, cos) = MathF.SinCos(dir);
            var to = new Vector3(from.X + dist * sin, from.Y, from.Z + dist * cos);
            result.Add(new(from, to, dir));
            from = to;
        }

        for (var i = 0; i < st.PendingMoves.Count; ++i)
        {
            var move = st.PendingMoves[i];
            dir += move.Dir;
            var dist = GardenerMarchSpeed * move.Duration;
            var (sin, cos) = MathF.SinCos(dir);
            var to = new Vector3(from.X + dist * sin, from.Y, from.Z + dist * cos);
            result.Add(new(from, to, dir));
            from = to;
        }
        return result;
    }

    internal bool GardenerDestinationUnsafe(Vector3 pos)
    {
        var dx = pos.X - Center.X;
        var dz = pos.Z - Center.Z;
        if (dx * dx + dz * dz > Radius * Radius)
            return true;
        foreach (var b in gardenerBursts)
            if (GardenerDistSqXZ(pos, b.Origin) <= 15f * 15f)
                return true;
        foreach (var c in Casts)
            if (c.Rule.Component == "OdeOfTheUnderfoot" && GardenerDistSqXZ(pos, c.Origin) <= 10f * 10f)
                return true;
        return false;
    }

    private bool GardenerTryFindSafeFacing(ReplayActorState player, GardenerMarchState st, out float safeFacing)
    {
        safeFacing = default;
        if (GardenerDestinationUnsafe(player.Position))
            return false;

        for (var i = 0; i < 72; ++i)
        {
            var candidate = player.Rotation + i * GardenerFiveDegRad;
            if (GardenerIsFacingSafe(player.Position, st, candidate))
            {
                safeFacing = candidate;
                return true;
            }
        }
        return false;
    }

    private bool GardenerIsFacingSafe(Vector3 startPos, GardenerMarchState st, float facing)
    {
        var dest = startPos;
        var dir = facing;
        for (var i = 0; i < st.PendingMoves.Count; ++i)
        {
            var move = st.PendingMoves[i];
            dir += move.Dir;
            var (sin, cos) = MathF.SinCos(dir);
            var dist = GardenerMarchSpeed * move.Duration;
            dest = new Vector3(dest.X + dist * sin, dest.Y, dest.Z + dist * cos);
        }
        return !GardenerDestinationUnsafe(dest);
    }

    internal bool GardenerCandidateMarchSafe(Vector3 playerPos, float playerRot, Vector3 position, ulong playerId)
    {
        if (!gardenerMarchStates.TryGetValue(playerId, out var st))
            return true;
        var dx = position.X - playerPos.X;
        var dz = position.Z - playerPos.Z;
        var dir = dx * dx + dz * dz > 0.01f ? MathF.Atan2(dx, dz) : playerRot;
        return GardenerIsFacingSafe(position, st, dir);
    }

    internal (float? Facing, bool CancelCast, bool MarchImminent, bool NeedGoalZone, bool PositionForbidden)
        EvaluateGardenerMarch(ReplayActorState player)
    {
        if (!Active || Definition.Name != "InconstantGardener")
            return default;
        var movements = GardenerForcedMovements(player);
        if (movements.Count == 0 || !gardenerMarchStates.TryGetValue(player.Id, out var st))
            return default;

        if (st.ForcedEnd <= now && st.PendingMoves.Count != 0)
        {
            if (GardenerTryFindSafeFacing(player, st, out var safeFacing))
            {
                var imminent = st.PendingMoves[0].Activation <= now.AddSeconds(0.5d);
                return (NormalizeAngle(safeFacing), imminent, imminent, false, false);
            }
            var unsafeDest = GardenerDestinationUnsafe(movements[^1].To);
            return (null, false, false, true, unsafeDest);
        }

        return (null, false, false, false, GardenerDestinationUnsafe(movements[^1].To));
    }

    internal CrescentFateCast[] GardenerNavigation(ReplayActorState player)
    {
        if (!Active || Definition.Name != "InconstantGardener")
            return [];
        var rule = Definition.Rules.FirstOrDefault(r => r.Kind == CrescentFateRuleKind.GardenerMarch);
        if (rule == null)
            return [];
        var eval = EvaluateGardenerMarch(player);
        var res = new List<CrescentFateCast>(2);
        if (eval.NeedGoalZone)
        {
            var template = new GardenerMarchGoalTemplate(this, Center, Radius, player.Position, player.Rotation, player.Id);
            res.Add(new(long.MinValue + 101, Primary!, rule, 0u, Center, 0f, default, default,
                ShapeOverride: template, Goal: true, GoalPriority: 20));
        }
        if (eval.PositionForbidden)
        {
            res.Add(new(long.MinValue + 102, Primary!, rule, 0u, player.Position, 0f, now.AddSeconds(10d), now,
                ShapeOverride: GardenerForbiddenCircle));
        }
        return res.ToArray();
    }

    internal string? GardenerHint(ReplayActorState player)
    {
        var movements = GardenerForcedMovements(player);
        if (movements.Count == 0)
            return null;
        var last = movements[^1];
        return last.From != last.To && GardenerDestinationUnsafe(last.To) ? "Aim for safe spot!" : null;
    }

    private static float GardenerDistSqXZ(Vector3 a, Vector3 b)
    {
        var dx = a.X - b.X;
        var dz = a.Z - b.Z;
        return dx * dx + dz * dz;
    }

    private static float NormalizeAngle(float rad)
    {
        rad %= MathF.Tau;
        if (rad > MathF.PI) rad -= MathF.Tau;
        else if (rad <= -MathF.PI) rad += MathF.Tau;
        return rad;
    }
}
