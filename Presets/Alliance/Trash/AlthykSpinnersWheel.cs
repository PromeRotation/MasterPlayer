using System.Numerics;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class AlthykSpinnersWheel
{
    private readonly BozjaActor? source;
    private readonly uint gazeStatus;
    private readonly bool inverted;
    private ulong affected;
    private DateTime gazeActivation;
    private readonly (int Requirement, DateTime Activation)[] states = new (int, DateTime)[64];
    internal int SelectedBranch { get; private set; }
    internal int ActiveDebuffs { get; private set; }

    internal AlthykSpinnersWheel(BozjaActor? source = null, uint gazeStatus = 0, bool inverted = false)
    {
        this.source = source;
        this.gazeStatus = gazeStatus;
        this.inverted = inverted;
    }

    internal void Status(int slot, ReplayStatus status, bool gain)
    {
        if (gain)
        {
            if (status.Id is 3385 or 3386) SelectedBranch = 1;
            else if (status.Id is 3387 or 3388) SelectedBranch = 2;
            if (gazeStatus != 0 && status.Id == gazeStatus)
            {
                gazeActivation = status.ExpiresAt;
                if (slot is >= 0 and < 64) affected |= 1ul << slot;
            }
            if (status.Id is 3387 or 3388 && slot is >= 0 and < 64)
                states[slot] = (status.Id == 3388 ? 3 : 1, status.ExpiresAt);
            if (status.Id is 3522 or 3523) ++ActiveDebuffs;
        }
        else if (status.Id is 3522 or 3523)
        {
            --ActiveDebuffs;
            if (slot is >= 0 and < 64) states[slot] = default;
        }
    }

    internal BozjaEye? Eye(int slot)
        => source != null && slot is >= 0 and < 64 && (affected & (1ul << slot)) != 0
            ? new(gazeStatus, source.Actor.Position, gazeActivation, inverted, source.Actor.Id, Precise: true) : null;

    internal BozjaHint? Hint(int slot, ReplayActorState actor, Vector3 previous, DateTime now)
    {
        if (slot is < 0 or >= 64) return null;
        var state = states[slot];
        BozjaHint? hint = null;
        if (state.Requirement != 0 && state.Activation <= now.AddSeconds(1e3d))
        {
            // Preserve the source PrevPosition self-comparison, including NaN.
            var invalidPrevious = float.IsNaN(previous.X) || float.IsNaN(previous.Z);
            hint = state.Requirement == 3 ? new("Move!", !invalidPrevious && actor.Position.Y == previous.Y)
                : new("Stop everything!", invalidPrevious || actor.Cast != null || actor.TargetId != 0);
        }
        if (actor.Dead) states[slot] = default;
        return hint;
    }

    internal (string Mode, DateTime Activation)? SpecialMode(int slot)
    {
        if (slot is < 0 or >= 64 || states[slot].Activation == default) return null;
        return (states[slot].Requirement == 3 ? "Freezing" : "Pyretic", states[slot].Activation);
    }
}
