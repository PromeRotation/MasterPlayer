using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentChainGuide
{
    private readonly HashSet<uint> seen = [];
    private Vector3? kickSpot;
    private DateTime kickUntil;
    private bool kickHadCast;
    internal bool Preparing { get; private set; }
    internal int Resolved { get; private set; }

    internal void Start(uint action)
    {
        if (action is not (0xC26D or 0xC26E)) return;
        Preparing = action == 0xC26E;
        Resolved = 0;
        seen.Clear();
        // The source intentionally carries an outstanding kick across rounds.
    }

    internal void Tether(uint tether)
    {
        if (tether == 0xCF) Preparing = false;
    }

    internal void Effect(uint action, uint sequence, CrescentChainSchedule schedule, Vector3 center, DateTime now)
    {
        if (action is not (0xC271 or 0xC273) || sequence != 0 && !seen.Add(sequence)) return;
        if (Resolved < 3 && SafeSpot(schedule, center, Resolved) is { } point)
        {
            kickSpot = point;
            kickUntil = now.AddSeconds(.5d);
        }
        ++Resolved;
    }

    internal Vector3? Kick(BozjaActor viewer, DateTime now)
    {
        if (kickSpot is not { } point)
        {
            kickHadCast = false;
            return null;
        }
        var casting = viewer.Actor.Cast != null;
        var delta = viewer.Actor.Position - point;
        if (kickHadCast && !casting || delta.X * delta.X + delta.Z * delta.Z > 4f)
            kickUntil = now;
        kickHadCast = casting;
        return now < kickUntil ? point : null;
    }

    internal Vector3? Target(CrescentChainSchedule schedule, Vector3 center)
        => Resolved < 3 ? SafeSpot(schedule, center, Resolved) : null;

    private static Vector3? SafeSpot(CrescentChainSchedule schedule, Vector3 center, int index)
    {
        if (!schedule.Ready || schedule.Entry(index) is not { } entry) return null;
        var direction = MathF.Atan2(entry.Position.X - center.X, entry.Position.Z - center.Z);
        var angle = entry.Kind == 0xC273 ? 115f : 45f;
        var a = direction + angle * (MathF.PI / 180f);
        var b = direction - angle * (MathF.PI / 180f);
        var p1 = center + new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * 18;
        var p2 = center + new Vector3(MathF.Sin(b), 0, MathF.Cos(b)) * 18;
        var safe1 = SpotSafe(schedule, center, p1, index);
        var safe2 = SpotSafe(schedule, center, p2, index);
        if (safe1 && !safe2) return p1;
        if (safe2 && !safe1) return p2;
        if (!safe1 && !safe2 || schedule.Entry(index + 1) is not { } next) return null;
        var nextDirection = MathF.Atan2(next.Position.X - center.X, next.Position.Z - center.Z);
        return MathF.Abs(MathF.IEEERemainder(a - nextDirection, MathF.Tau))
            <= MathF.Abs(MathF.IEEERemainder(b - nextDirection, MathF.Tau)) ? p1 : p2;
    }

    private static bool SpotSafe(CrescentChainSchedule schedule, Vector3 center, Vector3 point, int index)
    {
        for (var i = index; i <= index + 1; ++i)
        {
            if (schedule.Entry(i) is not { } entry) continue;
            var delta = point - entry.Position;
            if (entry.Kind == 0xC273)
            {
                if (delta.X * delta.X + delta.Z * delta.Z <= 31f * 31f) return false;
            }
            else
            {
                var direction = MathF.Atan2(delta.X, delta.Z);
                var facing = MathF.Atan2(center.X - entry.Position.X, center.Z - entry.Position.Z);
                if (MathF.Abs(MathF.IEEERemainder(direction - facing, MathF.Tau)) <= 50f * MathF.PI / 180f) return false;
            }
        }
        return true;
    }
}
