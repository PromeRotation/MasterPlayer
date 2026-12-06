using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private const int DRAKE_UNDESIRABLE_PRIORITY = -3;
    internal bool IsVariantDrakes => Definition.Key == "V10Drakes";
    internal BozjaActor? DrakeMother { get; private set; }
    internal BozjaActor? DrakeBrother { get; private set; }
    internal BozjaActor? DrakeSister { get; private set; }
    internal BozjaActor? Drakeling { get; private set; }

    private void ClearVariantDrakes()
    {
        DrakeMother = DrakeBrother = DrakeSister = Drakeling = null;
    }

    private void UpdateVariantDrakes()
    {
        if (!IsVariantDrakes || !Active || Primary == null) return;
        // StateMachine.Update precedes UpdateModule: missing cached relatives
        // satisfy completion before this frame can discover their actors.
        if (DrakeDead(Primary) && DrakeDead(DrakeMother) && DrakeDead(DrakeBrother)
            && DrakeDead(DrakeSister) && DrakeDead(Drakeling))
        {
            Active = false;
            Completed = true;
            Casts.Clear();
            return;
        }
        DrakeMother ??= DrakeFirst(0x3CD9);
        DrakeBrother ??= DrakeFirst(0x3CDA);
        DrakeSister ??= DrakeFirst(0x3CDB);
        Drakeling ??= DrakeFirst(0x3CDC);
    }

    private static bool DrakeDead(BozjaActor? actor) => actor == null || actor.Destroyed || actor.Actor.Dead;
    private BozjaActor? DrakeFirst(uint oid) => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == oid);

    internal IEnumerable<BozjaActor> VariantDrakesEnemies()
    {
        if (Primary != null) yield return Primary;
        if (DrakeMother != null) yield return DrakeMother;
        if (DrakeBrother != null) yield return DrakeBrother;
        if (DrakeSister != null) yield return DrakeSister;
        if (Drakeling != null) yield return Drakeling;
    }

    private int? VariantDrakesPriority(ReplayActorState actor)
    {
        if (ReferenceEquals(Primary?.Actor, actor)) return 1;
        if (ReferenceEquals(DrakeMother?.Actor, actor)) return DrakeDead(Primary) ? 1 : DRAKE_UNDESIRABLE_PRIORITY;
        if (ReferenceEquals(DrakeBrother?.Actor, actor)) return DrakeDead(DrakeMother) ? 1 : DRAKE_UNDESIRABLE_PRIORITY;
        if (ReferenceEquals(DrakeSister?.Actor, actor)) return DrakeDead(DrakeBrother) ? 1 : DRAKE_UNDESIRABLE_PRIORITY;
        if (ReferenceEquals(Drakeling?.Actor, actor)) return DrakeDead(DrakeSister) ? 1 : DRAKE_UNDESIRABLE_PRIORITY;
        return null;
    }
}
