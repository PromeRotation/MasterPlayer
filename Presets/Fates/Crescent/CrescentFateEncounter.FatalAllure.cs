using MasterPlayer.Mechanics.Hunts;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Fates;

internal sealed partial class CrescentFateEncounter
{
    private readonly HuntAglaopePendingStatuses fatalAllurePending = new();
    private bool fatalAllureDarkMistDone;

    internal bool HasFatalAllurePendingSeduced(ulong actorId) => fatalAllurePending.HasSeduced(actorId);

    private void ObserveFatalAllureStatuses(ReplayActorState[] observations, DateTime time)
    {
        if (Definition.Name != "FatalAllure") return;
        fatalAllurePending.Observe(observations, time);
    }

    private void FatalAllurePreEffect(ulong sourceId, uint action, uint globalSequence,
        IReadOnlyList<ulong>? targets, ulong[][]? rawEffects)
    {
        _ = action;
        if (Definition.Name != "FatalAllure" || targets == null || rawEffects == null) return;
        fatalAllurePending.Effect(sourceId, globalSequence, targets, rawEffects,
            Actors.ToDictionary(p => p.Key, p => p.Value.Actor), now);
    }

    private void StartFatalAllure(CrescentFateActor source, CrescentFateRule rule)
    {
        if (source.Cast is not { ActionId: 43048 } cast) return;
        Casts.Add(new(++nextId, source, rule, cast.ActionId, cast.Location, 0, Activation(source), cast.StartedAt));
    }

    private void EffectFatalAllure(CrescentFateRule rule, uint action)
    {
        if (rule.Kind == CrescentFateRuleKind.DarkMistVoidFireIII && action == 43049)
            fatalAllureDarkMistDone = true;
    }

    private void UpdateFatalAllure()
    {
        if (Definition.Name != "FatalAllure" || !fatalAllureDarkMistDone) return;
        if (fatalAllurePending.HasSeduced(previousSourcePlayerId)) return;
        Casts.RemoveAll(c => c.Rule.Kind == CrescentFateRuleKind.DarkMistVoidFireIII);
        fatalAllureDarkMistDone = false;
    }

    private int? FatalAllureTargetPriority(ReplayActorState actor) => actor.Oid switch
    {
        0x47E0 => 2,
        0x47DF => 1,
        _ when actor.InCombat => 0,
        _ => -3,
    };
}
