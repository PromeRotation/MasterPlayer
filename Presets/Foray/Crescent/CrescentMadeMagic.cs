using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentMadeMagic
{
    private readonly Dictionary<ulong, SuperiorFlightAoe> pending = [];
    private readonly Dictionary<ulong, int> extras = [];
    private readonly HashSet<uint> sequences = [];
    private DateTime? maximumAt;
    private bool finished;
    internal IEnumerable<SuperiorFlightAoe> Visible => pending.Values;

    internal void Status(BozjaActor actor, ReplayStatus status, bool gain, System.Numerics.Vector3 center, DateTime now)
    {
        if (status.Id != 1909) return;
        if (!gain)
        {
            Remove(actor.Actor.Id);
            finished = false;
            maximumAt = null;
            return;
        }
        var delta = actor.Actor.Position - center;
        if (actor.Actor.Oid != 0x233C || delta.X * delta.X + delta.Z * delta.Z > 900
            || status.Param is < 1 or > 7 || finished
            || extras.TryGetValue(actor.Actor.Id, out var known) && known == status.Param) return;
        Set(actor, status.Param, now);
        if (status.Param == 7) maximumAt = now;
    }

    internal void Update(IEnumerable<BozjaActor> actors, DateTime now)
    {
        var helpers = actors.Where(a => !a.Destroyed && !a.Actor.Dead).ToArray();
        if (!finished)
            foreach (var actor in helpers)
            {
                var status = actor.Statuses.OfType<ReplayStatus>().FirstOrDefault(s => s.Id == 1909);
                if (status != null && status.Param is >= 1 and <= 7
                    && (!extras.TryGetValue(actor.Actor.Id, out var known) || known != status.Param))
                {
                    Set(actor, status.Param, now);
                    if (status.Param == 7) maximumAt = now;
                }
            }
        var live = helpers.ToDictionary(a => a.Actor.Id);
        foreach (var id in pending.Keys.ToArray())
            if (!live.TryGetValue(id, out var actor) || !actor.Statuses.OfType<ReplayStatus>().Any(s => s.Id == 1909))
                Remove(id);
        if (!finished && maximumAt is { } at && now > at.AddSeconds(2d) && pending.Count != 0)
        {
            pending.Clear();
            extras.Clear();
            finished = true;
            maximumAt = null;
        }
    }

    private void Set(BozjaActor actor, int extra, DateTime now)
    {
        pending[actor.Actor.Id] = new(new CircleTemplate(extra * 2.5f), actor.Actor.Position with { Y = 0 },
            0, now.AddSeconds(.3f), false) { Danger = true };
        extras[actor.Actor.Id] = extra;
    }

    internal void Effect(ulong actor, uint action, uint sequence, DateTime now)
    {
        if (action != 0xBCEC || sequence != 0 && !sequences.Add(sequence)
            || !pending.TryGetValue(actor, out var current) || finished) return;
        pending[actor] = new(current.Shape, current.Origin, current.Rotation, now.AddSeconds(.58d), false) { Danger = true };
    }

    internal void Remove(ulong actor)
    {
        pending.Remove(actor);
        extras.Remove(actor);
    }
}
