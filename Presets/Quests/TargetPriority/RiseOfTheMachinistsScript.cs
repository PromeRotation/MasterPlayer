using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Quests;

public abstract class RiseOfTheMachinistsScript() : QuestTargetScript(489)
{
    private readonly RiseOfTheMachinistsPriorityState state = new();

    protected override void ResetTargetState() => state.Reset();

    protected override Func<ReplayActorState, int?>? CreateAssignedPriority(IReadOnlyList<ReplayActorState> actors, DateTime now)
    {
        state.Observe(actors, now);
        return state.PriorityFor;
    }
}
