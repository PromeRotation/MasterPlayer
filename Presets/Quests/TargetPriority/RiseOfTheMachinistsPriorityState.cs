using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Quests;

internal sealed class RiseOfTheMachinistsPriorityState
{
    private const uint TedalOid = 0x1158u;
    private ulong tedalId;
    private DateTime lastObservedTime;

    internal ulong TedalId => tedalId;

    internal void Reset()
    {
        tedalId = 0;
        lastObservedTime = default;
    }

    internal void Observe(IReadOnlyList<ReplayActorState> actors, DateTime now)
    {
        if (lastObservedTime != default && now < lastObservedTime)
        {
            tedalId = 0;
        }

        lastObservedTime = now;
        if (tedalId != 0)
        {
            return;
        }

        foreach (var actor in actors)
        {
            if (actor.Oid == TedalOid && actor.Id is not (0 or 0xE0000000))
            {
                tedalId = actor.Id;
                return;
            }
        }
    }

    internal int? PriorityFor(ReplayActorState actor)
        => tedalId != 0 && actor.TargetId == tedalId ? 5 : null;
}
