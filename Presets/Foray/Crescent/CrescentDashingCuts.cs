using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentDashingCuts
{
    internal List<(uint Action, ulong Actor, SuperiorFlightAoe Aoe)> Pending { get; } = [];
    private readonly List<(uint Action, ulong Actor, DateTime Activation, DateTime Expires)> resolved = [];
    private readonly Dictionary<(uint Sequence, uint Action, ulong Actor), DateTime> seen = [];
    private DateTime? firstActivation;
    private int markers;
    internal int NumCasts { get; private set; }

    private static bool Watched(uint action) => action is 0xBF9C or 0xBF9D;

    internal void Start(BozjaActor actor, DateTime activation, DateTime now)
    {
        var cast = actor.Cast!;
        if (!Watched(cast.ActionId)) return;
        Prune(now);
        if (cast.EffectSeen || activation <= now || resolved.Any(r => r.Action == cast.ActionId
            && r.Actor == actor.Actor.Id && Math.Abs((r.Activation - activation).TotalSeconds) <= 1d)) return;
        var delta = cast.Location - actor.Actor.Position;
        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        if (length <= .1f) return;
        var rotation = MathF.Atan2(delta.X, delta.Z);
        if (cast.ActionId == 0xBF9C && (firstActivation == null
            || Math.Abs((firstActivation.Value - activation).TotalSeconds) > .75d))
        {
            Pending.Clear();
            firstActivation = activation;
            markers = 0;
        }
        var index = cast.ActionId == 0xBF9D
            ? Pending.FindIndex(p => p.Action == cast.ActionId && p.Actor == 0
                && AlmostEqual(p.Aoe.Origin, actor.Actor.Position, .2f)
                && Math.Abs(Normalized(p.Aoe.Rotation - rotation)) < 1f * (MathF.PI / 180f)
                && Math.Abs((p.Aoe.Activation - activation).TotalSeconds) <= .75d)
            : -1;
        if (index < 0)
            index = Pending.FindIndex(p => p.Action == cast.ActionId && p.Actor == actor.Actor.Id
                && Math.Abs((p.Aoe.Activation - activation).TotalSeconds) <= .75d);
        var aoe = new SuperiorFlightAoe(RayRectangleTemplate.Symmetric(10, length),
            actor.Actor.Position with { Y = 0 }, rotation, activation);
        if (index >= 0) Pending[index] = (cast.ActionId, actor.Actor.Id, aoe);
        else Pending.Add((cast.ActionId, actor.Actor.Id, aoe));
        Pending.Sort((a, b) => a.Aoe.Activation.CompareTo(b.Aoe.Activation));
    }

    internal void Finish(uint action, ulong actor, DateTime activation, bool effectSeen, DateTime now)
    {
        if (!Watched(action)) return;
        var best = double.MaxValue;
        var index = -1;
        for (var i = 0; i < Pending.Count; ++i)
        {
            var p = Pending[i];
            var delta = Math.Abs((p.Aoe.Activation - activation).TotalSeconds);
            if (p.Action != action || p.Actor != actor || delta > .75d || delta >= best) continue;
            index = i;
            best = delta;
        }
        if (index >= 0) Pending.RemoveAt(index);
        if (effectSeen || activation <= now.AddSeconds(.5d)) Remember(action, actor, activation, now);
        ResetRoute();
    }

    internal void Effect(BozjaActor actor, uint action, Vector3 target, uint sequence, DateTime now)
    {
        if (action == 0xB7DA)
        {
            Prune(now);
            if (firstActivation == null || markers >= 2 || Duplicate(sequence, action, actor.Actor.Id, now)) return;
            var delta = target - actor.Actor.Position;
            var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            if (length <= .1f) return;
            Pending.Add((0xBF9D, 0, new(RayRectangleTemplate.Symmetric(10, length),
                actor.Actor.Position with { Y = 0 }, MathF.Atan2(delta.X, delta.Z),
                firstActivation.Value.AddSeconds(7d * (markers + 1)))));
            ++markers;
            Pending.Sort((a, b) => a.Aoe.Activation.CompareTo(b.Aoe.Activation));
            return;
        }
        if (!Watched(action)) return;
        Prune(now);
        if (Duplicate(sequence, action, actor.Actor.Id, now)) return;
        ++NumCasts;
        var index = Pending.FindIndex(p => p.Action == action && p.Actor == actor.Actor.Id
            && p.Aoe.Activation <= now.AddSeconds(.5d));
        var activation = index < 0 ? now : Pending[index].Aoe.Activation;
        if (index >= 0) Pending.RemoveAt(index);
        Remember(action, actor.Actor.Id, activation, now);
        ResetRoute();
    }

    private bool Duplicate(uint sequence, uint action, ulong actor, DateTime now)
    {
        if (sequence == 0) return false;
        var key = (sequence, action, actor);
        if (seen.TryGetValue(key, out var expiry) && now <= expiry) return true;
        seen[key] = now.AddSeconds(2d);
        return false;
    }

    private void Remember(uint action, ulong actor, DateTime activation, DateTime now)
    {
        resolved.RemoveAll(r => r.Action == action && r.Actor == actor
            && Math.Abs((r.Activation - activation).TotalSeconds) <= .75d);
        resolved.Add((action, actor, activation, now.AddSeconds(1d)));
    }

    private void ResetRoute()
    {
        if (Pending.Count != 0) return;
        firstActivation = null;
        markers = 0;
    }

    internal void Prune(DateTime now)
    {
        Pending.RemoveAll(p => now > p.Aoe.Activation.AddSeconds(2d));
        resolved.RemoveAll(r => now > r.Expires);
        foreach (var key in seen.Where(p => now > p.Value).Select(p => p.Key).ToArray()) seen.Remove(key);
        if (firstActivation is { } first && now > first.AddSeconds(16d))
        {
            firstActivation = null;
            markers = 0;
        }
    }

    internal void RemoveActor(ulong actor)
    {
        Pending.RemoveAll(p => p.Actor == actor);
        resolved.RemoveAll(p => p.Actor == actor);
        foreach (var key in seen.Keys.Where(k => k.Actor == actor).ToArray()) seen.Remove(key);
    }

    private static bool AlmostEqual(Vector3 a, Vector3 b, float epsilon)
        => Math.Abs(a.X - b.X) <= epsilon && Math.Abs(a.Z - b.Z) <= epsilon;

    private static float Normalized(float angle)
    {
        while (angle < -MathF.PI) angle += 2 * MathF.PI;
        while (angle > MathF.PI) angle -= 2 * MathF.PI;
        return angle;
    }
}
