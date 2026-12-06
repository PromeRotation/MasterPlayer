using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsM01SBlackCat => Definition == DawntrailSavageCatalog.M01SBlackCat;
    internal bool IsM02SHoneyBLovely => Definition == DawntrailSavageCatalog.M02SHoneyBLovely;
    internal bool IsM03SBruteBomber => Definition == DawntrailSavageCatalog.M03SBruteBomber;
    internal bool IsM04SWickedThunder => Definition == DawntrailSavageCatalog.M04SWickedThunder;
    internal bool IsM05SDancingGreen => Definition == DawntrailSavageCatalog.M05SDancingGreen;
    internal bool IsM06SSugarRiot => Definition == DawntrailSavageCatalog.M06SSugarRiot;
    internal bool IsM07SBruteAbombinator => Definition == DawntrailSavageCatalog.M07SBruteAbombinator;
    internal bool IsM08SHowlingBlade => Definition == DawntrailSavageCatalog.M08SHowlingBlade;
    internal bool IsM09SVampFatale => Definition == DawntrailSavageCatalog.M09SVampFatale;
    internal bool IsM10STheXtremes => Definition == DawntrailSavageCatalog.M10STheXtremes;
    internal bool IsM11STheTyrant => Definition == DawntrailSavageCatalog.M11STheTyrant;
    internal bool IsM12SLindwurm => Definition == DawntrailSavageCatalog.M12SLindwurm;
    internal bool IsM12S2TheLindwurm => Definition == DawntrailSavageCatalog.M12S2TheLindwurm;
    internal bool IsDawntrailSavage => IsM01SBlackCat || IsM02SHoneyBLovely || IsM03SBruteBomber || IsM04SWickedThunder || IsM05SDancingGreen || IsM06SSugarRiot || IsM07SBruteAbombinator || IsM08SHowlingBlade || IsM09SVampFatale || IsM10STheXtremes || IsM11STheTyrant || IsM12SLindwurm || IsM12S2TheLindwurm;
    internal bool HasDawntrailSavageDrawing => IsDawntrailSavage && !Completed && (Primary != null || (IsM04SWickedThunder && m04sBossP2 != null) || (IsM08SHowlingBlade && m08sBossP2 != null));
    internal int DawntrailSavagePhase { get; private set; }

    internal BozjaDelubrumTimeline? DawntrailSavageTimeline { get; private set; }
    private readonly List<BozjaRule> dtSavActiveRules = [];
    private float dtSavSampleRadius;

    private bool DtSavHas(string name) => dtSavActiveRules.Any(r => r.Component == name);
    private BozjaRule? DtSavRule(string name) => Definition.Rules.FirstOrDefault(r => r.Component == name);
    private DateTime DtSavCastFinish(BozjaActor actor, double extraDelay = 0d) => Activation(actor, extraDelay);

    private void BeginDawntrailSavage()
    {
        ClearDawntrailSavageStateOnly();
        DawntrailSavageTimeline = new(this);
        DawntrailSavageTimeline.Begin();
    }

    private void ClearDawntrailSavage()
    {
        DawntrailSavageTimeline?.Stop();
        DawntrailSavageTimeline = null;
        ClearDawntrailSavageStateOnly();
    }

    private void ClearDawntrailSavageStateOnly()
    {
        dtSavActiveRules.Clear();
        DawntrailSavagePhase = 0;
        Arena = Definition.Arena;
        Center = Definition.Center;
        dtSavSampleRadius = Definition.SampleRadius;
        Casts.Clear();
        ResetAllStacks();
        ClearM01S();
        ClearM02S();
        ClearM03S();
        ClearM04S();
        ClearM05S();
        ClearM06S();
        ClearM07S();
        ClearM08S();
        ClearM09S();
        ClearM10S();
        ClearM11S();
        ClearM12SP1();
        ClearM12S2();
    }

    internal void ActivateDawntrailSavageRuleIfInactive(string name)
    {
        if (!DtSavHas(name)) ActivateDawntrailSavageRule(name);
    }

    internal void DawntrailSavageDirector(uint command, uint param1, uint param2)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM11STheTyrant) M11SDirector(command, param1);
    }

    internal void ActivateDawntrailSavageRule(string name)
    {
        DeactivateDawntrailSavageRule(name);
        var rule = DtSavRule(name);
        if (rule == null) return;
        ClearDawntrailSavageComponent(name);
        dtSavActiveRules.Add(rule);
        ReplayDawntrailSavageRule(rule);
    }

    internal void DeactivateDawntrailSavageRule(string name)
    {
        var rule = dtSavActiveRules.FirstOrDefault(r => r.Component == name);
        if (rule == null) return;
        dtSavActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ResetStacks(rule);
        ClearDawntrailSavageComponent(name);
    }

    private void ClearDawntrailSavageComponent(string name)
    {
        if (IsM01SBlackCat) ClearM01SRule(name);
        else if (IsM02SHoneyBLovely) ClearM02SRule(name);
        else if (IsM03SBruteBomber) ClearM03SRule(name);
        else if (IsM04SWickedThunder) ClearM04SRule(name);
        else if (IsM05SDancingGreen) ClearM05SRule(name);
        else if (IsM06SSugarRiot) ClearM06SRule(name);
        else if (IsM07SBruteAbombinator) ClearM07SRule(name);
        else if (IsM08SHowlingBlade) ClearM08SRule(name);
        else if (IsM09SVampFatale) ClearM09SRule(name);
        else if (IsM10STheXtremes) ClearM10SRule(name);
        else if (IsM11STheTyrant) ClearM11SRule(name);
        else if (IsM12SLindwurm) ClearM12SP1Rule(name);
        else if (IsM12S2TheLindwurm) ClearM12S2Rule(name);
    }

    private void ReplayDawntrailSavageRule(BozjaRule rule)
    {
        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null && rule.Actions.Contains(actor.Cast.ActionId))
                Start(actor, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ObserveDawntrailSavageStatus(actor, status, true, rule);
            if (actor.ObservedTether.Target != 0)
                ObserveDawntrailSavageTether(actor, actor.ObservedTether, false, rule);
        }
        if (IsM01SBlackCat) ReplayM01SRule(rule);
        else if (IsM02SHoneyBLovely) ReplayM02SRule(rule);
        else if (IsM03SBruteBomber) ReplayM03SRule(rule);
        else if (IsM04SWickedThunder) ReplayM04SRule(rule);
        else if (IsM05SDancingGreen) ReplayM05SRule(rule);
        else if (IsM06SSugarRiot) ReplayM06SRule(rule);
        else if (IsM07SBruteAbombinator) ReplayM07SRule(rule);
        else if (IsM08SHowlingBlade) ReplayM08SRule(rule);
        else if (IsM09SVampFatale) ReplayM09SRule(rule);
        else if (IsM10STheXtremes) ReplayM10SRule(rule);
        else if (IsM12SLindwurm) ReplayM12SP1Rule(rule);
        else if (IsM12S2TheLindwurm) ReplayM12S2Rule(rule);
    }

    private void UpdateDawntrailSavage()
    {
        if (!IsDawntrailSavage) return;
        if (IsM04SWickedThunder)
            m04sBossP2 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x43AEu);
        if (IsM08SHowlingBlade)
        {
            if (DawntrailSavagePhase == 0 && (Primary == null || Primary.Destroyed || Primary.Actor.Hp <= 1u))
            {
                DawntrailSavageTimeline?.Stop();
                dtSavActiveRules.Clear();
                Casts.Clear();
                ClearM08S(phaseTransition: true);
                DawntrailSavagePhase = 1;
                DawntrailSavageTimeline = new(this);
                DawntrailSavageTimeline.Begin();
            }
        }
        var ended = IsM04SWickedThunder
            ? (Primary == null || Primary.Destroyed || Primary.Actor.Dead) && (m04sBossP2 == null || m04sBossP2.Destroyed || m04sBossP2.Actor.Dead)
            : IsM08SHowlingBlade
                ? DawntrailSavagePhase == 1 && (Primary == null || Primary.Destroyed || Primary.Actor.Dead) && (m08sBossP2 == null || m08sBossP2.Destroyed || m08sBossP2.Actor.Dead)
                : Primary == null || Primary.Destroyed || Primary.Actor.Dead;
        if (ended)
        {
            DawntrailSavageTimeline?.Stop();
            Active = false;
            Completed = true;
            return;
        }
        DawntrailSavageTimeline?.Update();
        if (IsM01SBlackCat) UpdateM01S();
        else if (IsM02SHoneyBLovely) UpdateM02S();
        else if (IsM03SBruteBomber) UpdateM03S();
        else if (IsM04SWickedThunder) UpdateM04S();
        else if (IsM05SDancingGreen) UpdateM05S();
        else if (IsM06SSugarRiot) UpdateM06S();
        else if (IsM07SBruteAbombinator) UpdateM07S();
        else if (IsM08SHowlingBlade) UpdateM08S();
        else if (IsM09SVampFatale) UpdateM09S();
        else if (IsM10STheXtremes) UpdateM10S();
        else if (IsM11STheTyrant) UpdateM11S();
        else if (IsM12SLindwurm) UpdateM12SP1();
        else if (IsM12S2TheLindwurm) UpdateM12S2();
    }

    private void ObserveDawntrailSavageModelState(BozjaActor actor, byte modelState, byte animState1, byte animState2)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM05SDancingGreen) M05SModelState(actor, modelState);
        else if (IsM08SHowlingBlade) M08SModelState(actor, modelState);
    }

    internal IEnumerable<BozjaActor> DawntrailSavageInterruptTargets()
        => Active && IsM07SBruteAbombinator ? M07SInterruptTargets() : [];

    internal IEnumerable<(BozjaActor Actor, bool Primary)> DawntrailSavageDrawEnemies()
    {
        if (!HasDawntrailSavageDrawing) yield break;
        if (Primary != null) yield return (Primary, true);
        if (IsM04SWickedThunder && m04sBossP2 is { Destroyed: false })
            yield return (m04sBossP2, false);
        else if (IsM08SHowlingBlade)
        {
            if (m08sBossP2 is { Destroyed: false })
                yield return (m08sBossP2, false);
            foreach (var add in M08SDrawAdds())
                yield return (add, false);
        }
        else if (IsM06SSugarRiot)
            foreach (var add in M06SDrawAdds())
                yield return (add, false);
        else if (IsM07SBruteAbombinator)
            foreach (var add in M07SDrawAdds())
                yield return (add, false);
        else if (IsM09SVampFatale)
            foreach (var add in M09SDrawAdds())
                yield return (add, false);
        else if (IsM10STheXtremes)
            foreach (var add in M10SDrawAdds())
                yield return (add, false);
        else if (IsM11STheTyrant)
            foreach (var add in M11SDrawAdds())
                yield return (add, false);
    }

    private void ObserveDawntrailSavageActorCreated(BozjaActor actor)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM01SBlackCat) M01SActorCreated(actor);
        else if (IsM02SHoneyBLovely) M02SActorCreated(actor);
        else if (IsM04SWickedThunder) M04SActorCreated(actor);
        else if (IsM06SSugarRiot) M06SActorCreated(actor);
        else if (IsM08SHowlingBlade) M08SActorCreated(actor);
        else if (IsM09SVampFatale) M09SActorCreated(actor);
        else if (IsM10STheXtremes) M10SActorCreated(actor);
        else if (IsM12SLindwurm) M12SP1ActorCreated(actor);
    }

    private void ObserveDawntrailSavageActorDestroyed(BozjaActor actor)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM02SHoneyBLovely) M02SActorDestroyed(actor);
    }

    private void ObserveDawntrailSavageActionTimeline(BozjaActor actor, ushort id)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM02SHoneyBLovely) M02SActionTimeline(actor, id);
        else if (IsM04SWickedThunder) M04SActionTimeline(actor, id);
        else if (IsM05SDancingGreen) M05SActionTimeline(actor, id);
        else if (IsM06SSugarRiot) M06SActionTimeline(actor, id);
        else if (IsM08SHowlingBlade) M08SActionTimeline(actor, id);
        else if (IsM09SVampFatale) M09SActionTimeline(actor, id);
        else if (IsM10STheXtremes) M10SActionTimeline(actor, id);
        else if (IsM11STheTyrant) M11SActionTimeline(actor, id);
        else if (IsM12S2TheLindwurm) M12S2ActionTimeline(actor, id);
    }

    private void ObserveDawntrailSavageActionTimelineSync(BozjaActor actor, IReadOnlyList<(ulong InstanceId, ushort Id)> events)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM12S2TheLindwurm) M12S2ActionTimelineSync(actor, events);
    }

    internal (string Mode, DateTime Activation)? DawntrailSavageSpecialMode(BozjaActor viewer)
    {
        if (!Active || !IsDawntrailSavage) return null;
        if (IsM12S2TheLindwurm) return M12S2SpecialMode(viewer);
        return null;
    }

    private IEnumerable<(float Center, float HalfWidth, DateTime Activation)> DawntrailSavageDirections(BozjaActor viewer)
    {
        if (!Active || !IsDawntrailSavage) return [];
        if (IsM12S2TheLindwurm) return M12S2Directions(viewer);
        return [];
    }

    private void ObserveDawntrailSavageEAnim(ulong source, uint state)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM09SVampFatale) M09SEAnim(source, state);
        else if (IsM12SLindwurm) M12SP1EAnim(source, state);
        else if (IsM12S2TheLindwurm) M12S2EAnim(source, state);
    }

    internal void ObserveDawntrailSavageEState(ulong source, ushort state)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM08SHowlingBlade) M08SEState(state);
    }

    private void ObserveDawntrailSavageMapEffect(byte index, uint state)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM01SBlackCat) M01SMapEffect(index, state);
        else if (IsM03SBruteBomber) M03SMapEffect(index, state);
        else if (IsM04SWickedThunder) M04SMapEffect(index, state);
        else if (IsM05SDancingGreen) M05SMapEffect(index, state);
        else if (IsM06SSugarRiot) M06SMapEffect(index, state);
        else if (IsM07SBruteAbombinator) M07SMapEffect(index, state);
        else if (IsM08SHowlingBlade) M08SMapEffect(index, state);
        else if (IsM09SVampFatale) M09SMapEffect(index, state);
        else if (IsM10STheXtremes) M10SMapEffect(index, state);
        else if (IsM11STheTyrant) M11SMapEffect(index, state);
        else if (IsM12SLindwurm) M12SP1MapEffect(index, state);
        else if (IsM12S2TheLindwurm) M12S2MapEffect(index, state);
    }

    private void ObserveDawntrailSavageStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM02SHoneyBLovely) M02SStatus(actor, status, gain, onlyRule);
        else if (IsM03SBruteBomber) M03SStatus(actor, status, gain, onlyRule);
        else if (IsM04SWickedThunder) M04SStatus(actor, status, gain, onlyRule);
        else if (IsM05SDancingGreen) M05SStatus(actor, status, gain, onlyRule);
        else if (IsM06SSugarRiot) M06SStatus(actor, status, gain, onlyRule);
        else if (IsM07SBruteAbombinator && gain) M07SStatusGain(actor, status, onlyRule);
        else if (IsM08SHowlingBlade) M08SStatus(actor, status, gain, onlyRule);
        else if (IsM09SVampFatale) M09SStatus(actor, status, gain, onlyRule);
        else if (IsM10STheXtremes) M10SStatus(actor, status, gain, onlyRule);
        else if (IsM12SLindwurm) M12SP1Status(actor, status, gain, onlyRule);
        else if (IsM12S2TheLindwurm) M12S2Status(actor, status, gain, onlyRule);
    }

    private void ObserveDawntrailSavageIcon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM01SBlackCat) M01SIcon(actor, icon);
        else if (IsM02SHoneyBLovely) M02SIcon(actor, icon);
        else if (IsM04SWickedThunder) M04SIcon(actor, icon);
        else if (IsM05SDancingGreen) M05SIcon(actor, icon);
        else if (IsM06SSugarRiot) M06SIcon(actor, icon, targetId);
        else if (IsM07SBruteAbombinator) M07SIcon(actor, icon, targetId);
        else if (IsM08SHowlingBlade) M08SIcon(actor, icon, targetId);
        else if (IsM09SVampFatale) M09SIcon(actor, icon);
        else if (IsM10STheXtremes) M10SIcon(actor, icon, targetId);
        else if (IsM11STheTyrant) M11SIcon(actor, icon, targetId);
        else if (IsM12SLindwurm) M12SP1Icon(actor, icon);
        else if (IsM12S2TheLindwurm) M12S2Icon(actor, icon);
    }

    private void ObserveDawntrailSavageTether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule = null)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM01SBlackCat) M01STether(source, tether, cancel, onlyRule);
        else if (!cancel && IsM03SBruteBomber) M03STether(source, tether, onlyRule);
        else if (IsM04SWickedThunder) M04STether(source, tether, cancel, onlyRule);
        else if (IsM06SSugarRiot) M06STether(source, tether, cancel, onlyRule);
        else if (IsM07SBruteAbombinator) M07STether(source, tether, cancel, onlyRule);
        else if (IsM08SHowlingBlade) M08STether(source, tether, cancel, onlyRule);
        else if (!cancel && IsM09SVampFatale) M09STether(source, tether, onlyRule);
        else if (IsM11STheTyrant) M11STether(source, tether, cancel, onlyRule);
        else if (!cancel && IsM12S2TheLindwurm) M12S2Tether(source, tether, onlyRule);
    }

    private bool StartDawntrailSavage(BozjaActor actor, BozjaRule rule)
    {
        if (!IsDawntrailSavage || actor.Cast is not { } spell || !dtSavActiveRules.Contains(rule))
            return IsDawntrailSavage;
        if (rule.Kind == BozjaRuleKind.Aoe)
            return false;
        if (IsM01SBlackCat) return StartM01S(actor, rule, spell);
        if (IsM02SHoneyBLovely) return StartM02S(actor, rule, spell);
        if (IsM03SBruteBomber) return StartM03S(actor, rule, spell);
        if (IsM04SWickedThunder) return StartM04S(actor, rule, spell);
        if (IsM05SDancingGreen) return StartM05S(actor, rule, spell);
        if (IsM06SSugarRiot) return StartM06S(actor, rule, spell);
        if (IsM07SBruteAbombinator) return StartM07S(actor, rule, spell);
        if (IsM08SHowlingBlade) return StartM08S(actor, rule, spell);
        if (IsM09SVampFatale) return StartM09S(actor, rule, spell);
        if (IsM10STheXtremes) return StartM10S(actor, rule, spell);
        if (IsM11STheTyrant) return StartM11S(actor, rule, spell);
        if (IsM12SLindwurm) return StartM12SP1(actor, rule, spell);
        return StartM12S2(actor, rule, spell);
    }

    private bool FinishDawntrailSavage(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsDawntrailSavage || !dtSavActiveRules.Contains(rule))
            return IsDawntrailSavage;
        if (rule.Kind == BozjaRuleKind.Aoe)
            return false;
        if (IsM01SBlackCat) return FinishM01S(actor, rule, spell);
        if (IsM02SHoneyBLovely) return FinishM02S(actor, rule, spell);
        if (IsM03SBruteBomber) return FinishM03S(actor, rule, spell);
        if (IsM04SWickedThunder) return FinishM04S(actor, rule, spell);
        if (IsM05SDancingGreen) return FinishM05S(actor, rule, spell);
        if (IsM06SSugarRiot) return FinishM06S(actor, rule, spell);
        if (IsM07SBruteAbombinator) return FinishM07S(actor, rule, spell);
        if (IsM08SHowlingBlade) return FinishM08S(actor, rule, spell);
        if (IsM09SVampFatale) return FinishM09S(actor, rule, spell);
        if (IsM10STheXtremes) return FinishM10S(actor, rule, spell);
        if (IsM11STheTyrant) return FinishM11S(actor, rule, spell);
        if (IsM12SLindwurm) return FinishM12SP1(actor, rule, spell);
        return FinishM12S2(actor, rule, spell);
    }

    private void ObserveDawntrailSavageEffect(BozjaActor caster, uint action, ulong target, Vector3? point, ulong[] targets, ushort? rotationInt = null)
    {
        if (!IsDawntrailSavage || !Active) return;
        if (IsM01SBlackCat) M01SEffect(caster, action, targets);
        else if (IsM02SHoneyBLovely) M02SEffect(caster, action, target);
        else if (IsM03SBruteBomber) M03SEffect(caster, action);
        else if (IsM04SWickedThunder) M04SEffect(caster, action, target, targets);
        else if (IsM05SDancingGreen) M05SEffect(caster, action, targets, rotationInt);
        else if (IsM06SSugarRiot) M06SEffect(caster, action, target, point);
        else if (IsM07SBruteAbombinator) M07SEffect(caster, action, target);
        else if (IsM08SHowlingBlade) M08SEffect(caster, action, target);
        else if (IsM09SVampFatale) M09SEffect(caster, action);
        else if (IsM10STheXtremes) M10SEffect(caster, action, target, rotationInt);
        else if (IsM11STheTyrant) M11SEffect(caster, action, target, point);
        else if (IsM12SLindwurm) M12SP1Effect(caster, action, target);
        else if (IsM12S2TheLindwurm) M12S2Effect(caster, action, target, point, rotationInt);
    }

    private IEnumerable<BozjaAoe> DawntrailSavageVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsDawntrailSavage || viewer == null || !dtSavActiveRules.Contains(rule))
            return [];
        if (IsM01SBlackCat) return M01SVisible(viewer, rule);
        if (IsM02SHoneyBLovely) return M02SVisible(viewer, rule);
        if (IsM03SBruteBomber) return M03SVisible(viewer, rule);
        if (IsM04SWickedThunder) return M04SVisible(viewer, rule);
        if (IsM05SDancingGreen) return M05SVisible(viewer, rule);
        if (IsM06SSugarRiot) return M06SVisible(viewer, rule);
        if (IsM07SBruteAbombinator) return M07SVisible(viewer, rule);
        if (IsM08SHowlingBlade) return M08SVisible(viewer, rule);
        if (IsM09SVampFatale) return M09SVisible(viewer, rule);
        if (IsM10STheXtremes) return M10SVisible(viewer, rule);
        if (IsM11STheTyrant) return M11SVisible(viewer, rule);
        if (IsM12SLindwurm) return M12SP1Visible(viewer, rule);
        return M12S2Visible(viewer, rule);
    }

    private IEnumerable<BozjaHint> DawntrailSavageHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailSavage || !dtSavActiveRules.Contains(rule))
            return [];
        if (IsM01SBlackCat) return M01SHints(viewer, rule);
        if (IsM02SHoneyBLovely) return M02SHints(viewer, rule);
        if (IsM03SBruteBomber) return M03SHints(viewer, rule);
        if (IsM04SWickedThunder) return M04SHints(viewer, rule);
        if (IsM05SDancingGreen) return M05SHints(viewer, rule);
        if (IsM06SSugarRiot) return M06SHints(viewer, rule);
        if (IsM07SBruteAbombinator) return M07SHints(viewer, rule);
        if (IsM08SHowlingBlade) return M08SHints(viewer, rule);
        if (IsM09SVampFatale) return M09SHints(viewer, rule);
        if (IsM10STheXtremes) return M10SHints(viewer, rule);
        if (IsM11STheTyrant) return M11SHints(viewer, rule);
        if (IsM12SLindwurm) return M12SP1Hints(viewer, rule);
        return M12S2Hints(viewer, rule);
    }

    private IEnumerable<string> DawntrailSavageGlobalHints(BozjaRule rule)
    {
        if (!Active || !IsDawntrailSavage || !dtSavActiveRules.Contains(rule))
            return [];
        if (IsM02SHoneyBLovely) return M02SGlobalHints(rule);
        if (IsM03SBruteBomber) return M03SGlobalHints(rule);
        if (IsM04SWickedThunder) return M04SGlobalHints(rule);
        if (IsM05SDancingGreen) return M05SGlobalHints(rule);
        if (IsM06SSugarRiot) return M06SGlobalHints(rule);
        if (IsM07SBruteAbombinator) return M07SGlobalHints(rule);
        if (IsM08SHowlingBlade) return M08SGlobalHints(rule);
        if (IsM09SVampFatale) return M09SGlobalHints(rule);
        if (IsM10STheXtremes) return M10SGlobalHints(rule);
        if (IsM11STheTyrant) return M11SGlobalHints(rule);
        if (IsM12SLindwurm) return M12SP1GlobalHints(rule);
        if (IsM12S2TheLindwurm) return M12S2GlobalHints(rule);
        return [];
    }

    private IEnumerable<BozjaZone> DawntrailSavageNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailSavage || !dtSavActiveRules.Contains(rule))
            return [];
        if (IsM01SBlackCat) return M01SNavigation(viewer, rule);
        if (IsM02SHoneyBLovely) return M02SNavigation(viewer, rule);
        if (IsM03SBruteBomber) return M03SNavigation(viewer, rule);
        if (IsM04SWickedThunder) return M04SNavigation(viewer, rule);
        if (IsM05SDancingGreen) return M05SNavigation(viewer, rule);
        if (IsM06SSugarRiot) return M06SNavigation(viewer, rule);
        if (IsM07SBruteAbombinator) return M07SNavigation(viewer, rule);
        if (IsM08SHowlingBlade) return M08SNavigation(viewer, rule);
        if (IsM09SVampFatale) return M09SNavigation(viewer, rule);
        if (IsM10STheXtremes) return M10SNavigation(viewer, rule);
        if (IsM11STheTyrant) return M11SNavigation(viewer, rule);
        if (IsM12SLindwurm) return M12SP1Navigation(viewer, rule);
        return M12S2Navigation(viewer, rule);
    }

    private IEnumerable<BozjaDamage> DawntrailSavageDamage(BozjaRule rule)
    {
        if (!Active || !IsDawntrailSavage || !dtSavActiveRules.Contains(rule))
            return [];
        if (IsM01SBlackCat) return M01SDamage(rule);
        if (IsM02SHoneyBLovely) return M02SDamage(rule);
        if (IsM03SBruteBomber) return M03SDamage(rule);
        if (IsM04SWickedThunder) return M04SDamage(rule);
        if (IsM05SDancingGreen) return M05SDamage(rule);
        if (IsM06SSugarRiot) return M06SDamage(rule);
        if (IsM07SBruteAbombinator) return M07SDamage(rule);
        if (IsM08SHowlingBlade) return M08SDamage(rule);
        if (IsM09SVampFatale) return M09SDamage(rule);
        if (IsM10STheXtremes) return M10SDamage(rule);
        if (IsM11STheTyrant) return M11SDamage(rule);
        if (IsM12SLindwurm) return M12SP1Damage(rule);
        return M12S2Damage(rule);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> DawntrailSavageMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailSavage || !dtSavActiveRules.Contains(rule))
            return [];
        if (IsM01SBlackCat) return M01SMovements(viewer, rule);
        if (IsM03SBruteBomber) return M03SMovements(viewer, rule);
        if (IsM04SWickedThunder) return M04SMovements(viewer, rule);
        if (IsM06SSugarRiot) return M06SMovements(viewer, rule);
        if (IsM07SBruteAbombinator) return M07SMovements(viewer, rule);
        if (IsM08SHowlingBlade) return M08SMovements(viewer, rule);
        if (IsM10STheXtremes) return M10SMovements(viewer, rule);
        if (IsM11STheTyrant) return M11SMovements(viewer, rule);
        if (IsM12SLindwurm) return M12SP1Movements(viewer, rule);
        if (IsM12S2TheLindwurm) return M12S2Movements(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> DawntrailSavageForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailSavage || !dtSavActiveRules.Contains(rule))
            return [];
        if (IsM01SBlackCat) return M01SForegroundOutlines(viewer, rule);
        if (IsM02SHoneyBLovely) return M02SForegroundOutlines(viewer, rule);
        if (IsM03SBruteBomber) return M03SForegroundOutlines(viewer, rule);
        if (IsM04SWickedThunder) return M04SForegroundOutlines(viewer, rule);
        if (IsM05SDancingGreen) return M05SForegroundOutlines(viewer, rule);
        if (IsM06SSugarRiot) return M06SForegroundOutlines(viewer, rule);
        if (IsM07SBruteAbombinator) return M07SForegroundOutlines(viewer, rule);
        if (IsM08SHowlingBlade) return M08SForegroundOutlines(viewer, rule);
        if (IsM09SVampFatale) return M09SForegroundOutlines(viewer, rule);
        if (IsM10STheXtremes) return M10SForegroundOutlines(viewer, rule);
        if (IsM11STheTyrant) return M11SForegroundOutlines(viewer, rule);
        if (IsM12SLindwurm) return M12SP1ForegroundOutlines(viewer, rule);
        return M12S2ForegroundOutlines(viewer, rule);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe)> DawntrailSavageForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailSavage || !dtSavActiveRules.Contains(rule))
            return [];
        if (IsM01SBlackCat) return M01SForegroundLines(rule);
        if (IsM02SHoneyBLovely) return M02SForegroundLines(viewer, rule);
        if (IsM03SBruteBomber) return M03SForegroundLines(viewer, rule);
        if (IsM04SWickedThunder) return M04SForegroundLines(rule);
        if (IsM07SBruteAbombinator) return M07SForegroundLines(rule);
        if (IsM08SHowlingBlade) return M08SForegroundLines(viewer, rule);
        if (IsM09SVampFatale) return M09SForegroundLines(viewer, rule);
        if (IsM11STheTyrant) return M11SForegroundLines(viewer, rule);
        if (IsM12SLindwurm) return M12SP1ForegroundLines(viewer, rule);
        if (IsM12S2TheLindwurm) return M12S2ForegroundLines(viewer, rule);
        return [];
    }

    internal IEnumerable<(Vector3 Position, float Rotation, bool Safe, bool IsObject)> DawntrailSavageForegroundObjects(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailSavage || !dtSavActiveRules.Contains(rule))
            return [];
        if (IsM01SBlackCat) return M01SForegroundObjects(rule);
        if (IsM03SBruteBomber) return M03SForegroundObjects(viewer, rule);
        if (IsM04SWickedThunder) return M04SForegroundObjects(rule);
        if (IsM12S2TheLindwurm) return M12S2ForegroundObjects(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DawntrailSavageImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailSavage || !dtSavActiveRules.Contains(rule))
            return [];
        if (IsM01SBlackCat) return M01SImportantPlayers(viewer, rule);
        if (IsM02SHoneyBLovely) return M02SImportantPlayers(viewer, rule);
        if (IsM03SBruteBomber) return M03SImportantPlayers(viewer, rule);
        if (IsM04SWickedThunder) return M04SImportantPlayers(viewer, rule);
        if (IsM05SDancingGreen) return M05SImportantPlayers(viewer, rule);
        if (IsM06SSugarRiot) return M06SImportantPlayers(viewer, rule);
        if (IsM07SBruteAbombinator) return M07SImportantPlayers(viewer, rule);
        if (IsM08SHowlingBlade) return M08SImportantPlayers(viewer, rule);
        if (IsM09SVampFatale) return M09SImportantPlayers(viewer, rule);
        if (IsM10STheXtremes) return M10SImportantPlayers(viewer, rule);
        if (IsM11STheTyrant) return M11SImportantPlayers(viewer, rule);
        if (IsM12SLindwurm) return M12SP1ImportantPlayers(viewer, rule);
        return M12S2ImportantPlayers(viewer, rule);
    }

    private static float DtSavAngleFromDir(float dx, float dz) => MathF.Atan2(dx, dz);

    // Mirrors GenericSharedTankbuster with CircleShape (originAtTarget: true)
    internal sealed class DtSavSharedTbState
    {
        internal BozjaActor? Source;
        internal BozjaActor? Target;
        internal DateTime Activation;
        internal int NumCasts;

        internal void Clear()
        {
            Source = null;
            Target = null;
            Activation = default;
            NumCasts = 0;
        }
    }

    private IEnumerable<BozjaAoe> DtSavSharedTbVisible(BozjaActor viewer, BozjaRule rule, DtSavSharedTbState s, float radius)
    {
        if (s.Source != null && s.Target != null && !EwExTank(viewer))
            yield return new(SbExMakeCast(rule, s.Source, new CircleTemplate(radius), s.Target.Actor.Position, 0f, s.Activation), false);
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> DtSavSharedTbOutlines(BozjaActor viewer, BozjaRule rule, DtSavSharedTbState s, float radius)
    {
        if (s.Source != null && s.Target != null && EwExTank(viewer))
            yield return (SbExMakeCast(rule, s.Source, new CircleTemplate(radius), s.Target.Actor.Position, 0f, s.Activation), !ReferenceEquals(s.Target, viewer));
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DtSavSharedTbImportantPlayers(DtSavSharedTbState s)
    {
        if (s.Target != null)
            yield return (s.Target, false, true);
    }

    private IEnumerable<BozjaHint> DtSavSharedTbHints(BozjaActor viewer, DtSavSharedTbState s, float radius)
    {
        if (s.Target == null || s.Source == null) yield break;
        if (ReferenceEquals(s.Target, viewer))
        {
            var otherTank = false;
            foreach (var (_, a) in SbExLivingParty())
                if (!ReferenceEquals(a, viewer) && EwExTank(a) && SbExInCircle(a.Actor.Position, s.Target.Actor.Position, radius))
                {
                    otherTank = true;
                    break;
                }
            yield return new("Stack with other tanks or press invuln!", !otherTank);
        }
        else if (EwExTank(viewer))
            yield return new("Stack with tank!", !SbExInCircle(viewer.Actor.Position, s.Target.Actor.Position, radius));
        else if (SbExInCircle(viewer.Actor.Position, s.Target.Actor.Position, radius))
            yield return new("GTFO from tank!", true);
    }

    private IEnumerable<BozjaZone> DtSavSharedTbNavigation(BozjaActor viewer, BozjaRule rule, DtSavSharedTbState s, float radius, string keyPrefix)
    {
        if (s.Source == null || s.Target == null) yield break;
        if (!ReferenceEquals(s.Target, viewer))
        {
            yield return new(keyPrefix, rule.Component, s.Activation,
                EwExTank(viewer) ? new SbExInvertedCircleSdfTemplate(s.Target.Actor.Position, radius) : new CircleTemplate(radius),
                s.Target.Actor.Position, 0f);
        }
        else
        {
            var shape = new CircleTemplate(radius);
            var idx = 0;
            foreach (var (_, p) in SbExLivingParty())
                if (!EwExTank(p) && !ReferenceEquals(p, s.Target))
                    yield return new($"{keyPrefix}/{idx++}", rule.Component, s.Activation, shape, p.Actor.Position, 0f);
        }
    }

    private IEnumerable<BozjaDamage> DtSavSharedTbDamage(DtSavSharedTbState s)
    {
        if (s.Source == null) yield break;
        ulong mask = 0;
        foreach (var (slot, p) in SbExLivingParty())
            if (slot < 64 && EwExTank(p))
                mask |= 1UL << slot;
        if (mask != 0)
            yield return new(mask, s.Activation, "Tankbuster");
    }

    // Mirrors GenericTowers (8-man Party slot forbidden mask)
    internal sealed record DtSavTower(
        Vector3 Position,
        float Radius,
        int MinSoakers,
        int MaxSoakers,
        ulong ForbiddenMask,
        DateTime Activation,
        ulong ActorId = 0);

    private int DtSavTowerNumInside(DtSavTower tower)
    {
        var count = 0;
        foreach (var (slot, a) in SbExLivingParty())
            if (slot is >= 0 and < 64 && (tower.ForbiddenMask & (1UL << slot)) == 0 && SbExInCircle(a.Actor.Position, tower.Position, tower.Radius))
                ++count;
        return count;
    }

    private bool DtSavTowerAllowed(DtSavTower tower, BozjaActor viewer)
    {
        var slot = ViewerSlot(viewer);
        return slot >= 0 && slot < 64 && (tower.ForbiddenMask & (1UL << slot)) == 0;
    }

    private IEnumerable<BozjaAoe> DtSavTowerVisible(BozjaActor viewer, BozjaRule rule, IReadOnlyList<DtSavTower> towers)
    {
        for (var i = 0; i < towers.Count; ++i)
        {
            var t = towers[i];
            var allowed = DtSavTowerAllowed(t, viewer);
            var inside = SbExInCircle(viewer.Actor.Position, t.Position, t.Radius);
            var numInside = DtSavTowerNumInside(t);
            if (!allowed || (!inside && numInside >= t.MaxSoakers))
                yield return new(SbExMakeCast(rule, Primary!, new CircleTemplate(t.Radius), t.Position, 0f, t.Activation), false);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> DtSavTowerOutlines(BozjaActor viewer, BozjaRule rule, IReadOnlyList<DtSavTower> towers)
    {
        for (var i = 0; i < towers.Count; ++i)
        {
            var t = towers[i];
            if (!DtSavTowerAllowed(t, viewer)) continue;
            var inside = SbExInCircle(viewer.Actor.Position, t.Position, t.Radius);
            var numInside = DtSavTowerNumInside(t);
            var safe = numInside < t.MaxSoakers || (inside && numInside <= t.MaxSoakers);
            if (safe || (inside && numInside > t.MaxSoakers))
                yield return (SbExMakeCast(rule, Primary!, new CircleTemplate(t.Radius), t.Position, 0f, t.Activation), safe);
        }
    }

    private IEnumerable<BozjaHint> DtSavTowerHints(BozjaActor viewer, IReadOnlyList<DtSavTower> towers)
    {
        if (towers.Count == 0) yield break;
        var gtfo = false;
        var soakedIdx = -1;
        for (var i = 0; i < towers.Count; ++i)
        {
            var t = towers[i];
            if (!DtSavTowerAllowed(t, viewer) && SbExInCircle(viewer.Actor.Position, t.Position, t.Radius))
            {
                gtfo = true;
                break;
            }
        }
        if (gtfo)
        {
            yield return new("GTFO from tower!", true);
            yield break;
        }
        for (var i = 0; i < towers.Count; ++i)
        {
            var t = towers[i];
            if (DtSavTowerAllowed(t, viewer) && SbExInCircle(viewer.Actor.Position, t.Position, t.Radius))
            {
                soakedIdx = i;
                break;
            }
        }
        if (soakedIdx >= 0)
        {
            var t = towers[soakedIdx];
            var count = DtSavTowerNumInside(t);
            if (count < t.MinSoakers) yield return new("Too few soakers in the tower!", true);
            else if (count > t.MaxSoakers) yield return new("Too many soakers in the tower!", true);
            else yield return new("Soak the tower!", false);
        }
        else
        {
            for (var i = 0; i < towers.Count; ++i)
            {
                var t = towers[i];
                if (DtSavTowerAllowed(t, viewer) && DtSavTowerNumInside(t) < t.MinSoakers)
                {
                    yield return new("Soak the tower!", true);
                    yield break;
                }
            }
        }
    }

    private IEnumerable<BozjaZone> DtSavTowerNavigation(BozjaActor viewer, BozjaRule rule, IReadOnlyList<DtSavTower> towers, string keyPrefix)
    {
        if (towers.Count == 0) yield break;
        var vPos = viewer.Actor.Position;
        var vSlot = ViewerSlot(viewer);
        var inTower = false;
        for (var i = 0; i < towers.Count; ++i)
        {
            var t = towers[i];
            var numInside = DtSavTowerNumInside(t);
            if (SbExInCircle(vPos, t.Position, t.Radius) && numInside >= t.MinSoakers && numInside <= t.MaxSoakers)
            {
                inTower = true;
                break;
            }
        }
        var missingSoakers = !inTower;
        if (!missingSoakers)
        {
            for (var i = 0; i < towers.Count; ++i)
                if (DtSavTowerNumInside(towers[i]) < towers[i].MinSoakers)
                {
                    missingSoakers = true;
                    break;
                }
        }
        var forbiddenInverted = new List<ISbExDistanceTemplate>(towers.Count);
        var forbidden = new List<(Vector3 Pos, float Radius)>(towers.Count);
        for (var i = 0; i < towers.Count; ++i)
        {
            var t = towers[i];
            var inside = SbExInCircle(vPos, t.Position, t.Radius);
            var numInside = DtSavTowerNumInside(t);
            var correctAmount = numInside >= t.MinSoakers && numInside <= t.MaxSoakers;
            var forbiddenSlot = vSlot < 0 || vSlot >= 64 || (t.ForbiddenMask & (1UL << vSlot)) != 0;
            if (!forbiddenSlot && (numInside < t.MaxSoakers || (inside && correctAmount)))
                forbiddenInverted.Add(new SbExInvertedCircleSdfTemplate(t.Position, t.Radius));
            else if (forbiddenSlot || numInside > t.MaxSoakers || (!inside && correctAmount))
                forbidden.Add((t.Position, t.Radius));
        }
        if ((forbidden.Count == 0 || inTower || missingSoakers) && forbiddenInverted.Count != 0)
            yield return new($"{keyPrefix}/join", rule.Component, towers[0].Activation, new FtbIntersectionSdfTemplate([.. forbiddenInverted]), towers[0].Position, 0f);
        else if (forbidden.Count != 0 && !inTower)
            for (var i = 0; i < forbidden.Count; ++i)
                yield return new($"{keyPrefix}/avoid/{i}", rule.Component, towers[0].Activation, new CircleTemplate(forbidden[i].Radius), forbidden[i].Pos, 0f);
    }

    private IEnumerable<BozjaDamage> DtSavTowerDamage(IReadOnlyList<DtSavTower> towers)
    {
        if (towers.Count == 0) yield break;
        ulong mask = 0;
        foreach (var (slot, a) in SbExLivingParty())
        {
            if (slot >= 64) continue;
            for (var i = 0; i < towers.Count; ++i)
            {
                var t = towers[i];
                if ((t.ForbiddenMask & (1UL << slot)) == 0 && SbExInCircle(a.Actor.Position, t.Position, t.Radius))
                    mask |= 1UL << slot;
            }
        }
        yield return new(mask, towers[0].Activation, "Raidwide");
    }

    private static float DtSavRaycastSquare(float ox, float oz, float dx, float dz, float halfSize)
    {
        var invX = 1f / dx;
        var invZ = 1f / dz;
        var tx1 = (-halfSize - ox) * invX;
        var tx2 = (halfSize - ox) * invX;
        var tz1 = (-halfSize - oz) * invZ;
        var tz2 = (halfSize - oz) * invZ;
        static float Min(float a, float b) => a < b ? a : b;
        static float Max(float a, float b) => a > b ? a : b;
        var tmin = Max(Max(-float.Epsilon, Min(tx1, tx2)), Min(tz1, tz2));
        var tmax = Min(Max(tx1, tx2), Max(tz1, tz2));
        return tmax < 0f || tmin > tmax ? float.MaxValue : tmax;
    }

    internal static float DtSavClipperDistance(ClipperPolygon poly, Vector3 origin, float x, float z)
        => new JeunoClipperPolygonTemplate(poly, origin).Distance(x, z);

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DtSavUniformStackSpreadImportantPlayers(
        BozjaActor viewer, IReadOnlyList<EwExStackEntry> stacks, IReadOnlyList<EwExSpreadEntry> spreads)
    {
        var vSlot = SbExSlot(viewer);
        var isViewerTarget = false;
        for (var i = 0; i < stacks.Count; ++i)
            if (ReferenceEquals(stacks[i].Target, viewer)) { isViewerTarget = true; break; }
        if (!isViewerTarget)
            for (var i = 0; i < spreads.Count; ++i)
                if (ReferenceEquals(spreads[i].Target, viewer)) { isViewerTarget = true; break; }

        for (var i = 0; i < spreads.Count; ++i)
        {
            var t = spreads[i].Target;
            if (!ReferenceEquals(t, viewer) && !t.Destroyed && !t.Actor.Dead)
                yield return (t, true, null);
        }
        for (var i = 0; i < stacks.Count; ++i)
        {
            var s = stacks[i];
            var t = s.Target;
            if (ReferenceEquals(t, viewer) || t.Destroyed || t.Actor.Dead) continue;
            var forbidden = (vSlot >= 0 && vSlot < 64 && (s.ForbiddenMask & (1UL << vSlot)) != 0) || isViewerTarget;
            yield return (t, forbidden, forbidden ? null : true);
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DtSavLineStackImportantPlayers(
        BozjaActor viewer, FtbLineStackState state)
    {
        if (state.Baits.Count == 0) yield break;
        foreach (var (b, _) in state.Baits)
        {
            if (ReferenceEquals(b.Target, viewer) || b.Target.Destroyed || b.Target.Actor.Dead) continue;
            var otherIsTarget = state.Baits.Any(x => ReferenceEquals(x.Bait.Target, viewer));
            yield return (b.Target, otherIsTarget, otherIsTarget ? null : true);
        }
    }

    private IEnumerable<BozjaAoe> DtSavBaitStackVisible(
        BozjaActor? viewer, BozjaRule rule, IReadOnlyList<EwExBait> baits, bool onlyShowOutlines = false)
    {
        if (viewer == null || onlyShowOutlines || baits.Count == 0) yield break;
        var vSlot = SbExSlot(viewer);
        var isBaitTarget = false;
        for (var i = 0; i < baits.Count; ++i)
            if (!baits[i].Source.Actor.Dead && ReferenceEquals(baits[i].Target, viewer))
            {
                isBaitTarget = true;
                break;
            }
        for (var i = 0; i < baits.Count; ++i)
        {
            var b = baits[i];
            if (b.Source.Actor.Dead) continue;
            var origin = EwExBaitOrigin(b, false);
            var rot = EwExBaitRotation(b);
            var forbidden = vSlot is >= 0 and < 64 && (b.ForbiddenMask & (1UL << vSlot)) != 0;
            var safe = !forbidden && (isBaitTarget ? ReferenceEquals(b.Target, viewer) : !ReferenceEquals(b.Target, viewer));
            yield return new(EwExMakeCast(rule, b.Source, b.Shape, origin, rot, b.Activation), false, SafeColor: safe);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> DtSavBaitStackOutlines(
        BozjaActor viewer, BozjaRule rule, IReadOnlyList<EwExBait> baits, bool onlyShowOutlines = false)
    {
        if (!onlyShowOutlines || baits.Count == 0) yield break;
        var vSlot = SbExSlot(viewer);
        var isBaitTarget = false;
        for (var i = 0; i < baits.Count; ++i)
            if (!baits[i].Source.Actor.Dead && ReferenceEquals(baits[i].Target, viewer))
            {
                isBaitTarget = true;
                break;
            }
        for (var i = 0; i < baits.Count; ++i)
        {
            var b = baits[i];
            if (b.Source.Actor.Dead) continue;
            var origin = EwExBaitOrigin(b, false);
            var rot = EwExBaitRotation(b);
            var forbidden = vSlot is >= 0 and < 64 && (b.ForbiddenMask & (1UL << vSlot)) != 0;
            var safe = !forbidden && (isBaitTarget ? ReferenceEquals(b.Target, viewer) : !ReferenceEquals(b.Target, viewer));
            yield return (EwExMakeCast(rule, b.Source, b.Shape, origin, rot, b.Activation), safe);
        }
    }

    private IEnumerable<BozjaHint> DtSavBaitStackHints(BozjaActor viewer, IReadOnlyList<EwExBait> baits)
    {
        if (baits.Count == 0) yield break;
        var vSlot = SbExSlot(viewer);
        var isBaitTarget = false;
        var isInBaitShape = false;
        var isInWrongBait = false;
        var allForbidden = true;
        var hasActive = false;
        for (var i = 0; i < baits.Count; ++i)
        {
            var b = baits[i];
            if (b.Source.Actor.Dead) continue;
            hasActive = true;
            var forbidden = vSlot is >= 0 and < 64 && (b.ForbiddenMask & (1UL << vSlot)) != 0;
            if (!forbidden) allForbidden = false;
            if (ReferenceEquals(b.Target, viewer))
            {
                isBaitTarget = true;
                continue;
            }
            if (EwExBaitContains(b, viewer.Actor.Position, false))
            {
                isInBaitShape = true;
                if (forbidden) isInWrongBait = true;
            }
        }
        if (!hasActive) yield break;
        var isInExtraStack = false;
        if (isBaitTarget)
        {
            for (var i = 0; i < baits.Count; ++i)
            {
                var b = baits[i];
                if (b.Source.Actor.Dead || ReferenceEquals(b.Target, viewer)) continue;
                if (EwExBaitContains(b, viewer.Actor.Position, false))
                {
                    isInExtraStack = true;
                    break;
                }
            }
        }
        if (isInWrongBait || allForbidden)
        {
            yield return new("GTFO from stack!", isInWrongBait);
            yield break;
        }
        if (!isBaitTarget && !isInBaitShape)
            yield return new("Stack!", true);
        else
            yield return new("Stack!", false);
        if (isBaitTarget && isInExtraStack)
            yield return new("GTFO from other stacks!", true);
    }

    private IEnumerable<BozjaZone> DtSavBaitStackNavigation(
        BozjaActor viewer, BozjaRule rule, IReadOnlyList<EwExBait> baits)
    {
        if (baits.Count == 0) yield break;
        var isBaitTarget = false;
        var hasActive = false;
        var firstAct = default(DateTime);
        for (var i = 0; i < baits.Count; ++i)
        {
            var b = baits[i];
            if (b.Source.Actor.Dead) continue;
            if (!hasActive)
            {
                hasActive = true;
                firstAct = b.Activation;
            }
            if (ReferenceEquals(b.Target, viewer))
            {
                isBaitTarget = true;
                break;
            }
        }
        if (!hasActive) yield break;
        var vSlot = SbExSlot(viewer);
        var forbiddenInverted = new List<ISbExDistanceTemplate>();
        var living = isBaitTarget ? SbExLivingParty().ToArray() : null;
        for (var i = 0; i < baits.Count; ++i)
        {
            var b = baits[i];
            if (b.Source.Actor.Dead) continue;
            var origin = EwExBaitOrigin(b, false);
            var rot = EwExBaitRotation(b);
            if (!ReferenceEquals(b.Target, viewer) && !isBaitTarget)
            {
                var forbidden = vSlot is >= 0 and < 64 && (b.ForbiddenMask & (1UL << vSlot)) != 0;
                if (!forbidden)
                {
                    if (b.Shape is FanTemplate fan)
                        forbiddenInverted.Add(new DtSavInvertedConeSdfTemplate(origin, fan.Radius, rot, fan.AngleRadians * 0.5f));
                    else if (b.Shape is RayRectangleTemplate ray)
                    {
                        var (sin, cos) = EwExDir(rot);
                        forbiddenInverted.Add(new SbExInvertedRectSdfTemplate(origin, sin, cos, ray.Length, 0f, (ray.MaxLocalX - ray.MinLocalX) * 0.5f));
                    }
                    else if (b.Shape is CircleTemplate circle)
                        forbiddenInverted.Add(new SbExInvertedCircleSdfTemplate(origin, circle.Radius));
                }
                else
                    yield return new($"dtsav/{rule.Component}/forb/{i}", rule.Component, b.Activation, b.Shape, origin, rot);
            }
            else if (!ReferenceEquals(b.Target, viewer) && isBaitTarget)
            {
                if (b.Shape is FanTemplate fan)
                    yield return new($"dtsav/{rule.Component}/overlap/{i}", rule.Component, b.Activation, new FanTemplate(fan.Radius, fan.AngleRadians * 2f), origin, rot);
                else if (b.Shape is RayRectangleTemplate ray)
                    yield return new($"dtsav/{rule.Component}/overlap/{i}", rule.Component, b.Activation, RayRectangleTemplate.Symmetric((ray.MaxLocalX - ray.MinLocalX) * 2f, ray.Length), origin, rot);
                else if (b.Shape is CircleTemplate circle)
                    forbiddenInverted.Add(new SbExCircleSdfTemplate(origin, circle.Radius * 2f));
            }
            else if (ReferenceEquals(b.Target, viewer) && living != null)
            {
                var buddies = new List<ISbExDistanceTemplate>();
                for (var k = 0; k < living.Length; ++k)
                {
                    var (pSlot, p) = living[k];
                    if (ReferenceEquals(p, viewer)) continue;
                    if (pSlot is >= 0 and < 64 && (b.ForbiddenMask & (1UL << pSlot)) != 0) continue;
                    var alsoTarget = false;
                    for (var l = 0; l < baits.Count; ++l)
                    {
                        if (!baits[l].Source.Actor.Dead && ReferenceEquals(baits[l].Target, p))
                        {
                            alsoTarget = true;
                            break;
                        }
                    }
                    if (!alsoTarget)
                        buddies.Add(new SbExInvertedCircleSdfTemplate(p.Actor.Position, 2f));
                }
                if (buddies.Count != 0)
                    yield return new($"dtsav/{rule.Component}/buddy/{i}", rule.Component, b.Activation, new FtbIntersectionSdfTemplate([.. buddies]), Center, 0f);
            }
        }
        if (forbiddenInverted.Count > 1)
            yield return new($"dtsav/{rule.Component}/join", rule.Component, firstAct, new EwExOutsideOfUnionSdfTemplate([.. forbiddenInverted]), Center, 0f);
        else if (forbiddenInverted.Count == 1)
            yield return new($"dtsav/{rule.Component}/join", rule.Component, firstAct, (GeometryTemplate)forbiddenInverted[0], Center, 0f);
    }

    private IEnumerable<BozjaDamage> DtSavBaitStackDamage(IReadOnlyList<EwExBait> baits)
    {
        if (baits.Count == 0) yield break;
        var first = DateTime.MaxValue;
        ulong mask = 0;
        var any = false;
        for (var i = 0; i < baits.Count; ++i)
        {
            var b = baits[i];
            if (b.Source.Actor.Dead) continue;
            any = true;
            mask |= ~b.ForbiddenMask;
            if (b.Activation < first) first = b.Activation;
        }
        if (any && mask != 0)
            yield return new(mask, first, "Shared");
    }

    private IEnumerable<BozjaZone> DtSavBaitNavigation(
        BozjaActor viewer, BozjaRule rule, IReadOnlyList<EwExBait> baits, bool centerAtTarget, bool virtualSourceOffset = false)
    {
        var living = SbExLivingParty().ToArray();
        for (var i = 0; i < baits.Count; ++i)
        {
            var b = baits[i];
            if (b.Source.Actor.Dead) continue;
            var origin = EwExBaitOrigin(b, centerAtTarget);
            var rot = EwExBaitRotation(b);
            if (!ReferenceEquals(b.Target, viewer))
                yield return new($"dtsav/{rule.Component}/bait/{i}", rule.Component, b.Activation, b.Shape, origin, rot);
            else if (!ReferenceEquals(b.Source, b.Target))
            {
                var sPos = EwExBaitOrigin(b, false);
                for (var k = 0; k < living.Length; ++k)
                {
                    var (_, a) = living[k];
                    if (ReferenceEquals(a, viewer)) continue;
                    var dx = a.Actor.Position.X - sPos.X;
                    var dz = a.Actor.Position.Z - sPos.Z;
                    var ang = SbExAngleFromDirection(dx, dz);
                    if (b.Shape is CircleTemplate or DonutTemplate)
                        yield return new($"dtsav/{rule.Component}/self/{i}/{a.BirthOrder}", rule.Component, b.Activation, b.Shape, virtualSourceOffset ? a.Actor.Position : a.Actor.Position - b.Offset, 0f);
                    else if (b.Shape is FanTemplate fan)
                        yield return new($"dtsav/{rule.Component}/self/{i}/{a.BirthOrder}", rule.Component, b.Activation,
                            new SbExConeSdfTemplate(sPos, 100f, ang, fan.AngleRadians * 0.5f), sPos, 0f);
                    else if (b.Shape is RayRectangleTemplate ray)
                    {
                        var hw = (ray.MaxLocalX - ray.MinLocalX) * 0.5f;
                        var dist = MathF.Sqrt(dx * dx + dz * dz);
                        var halfAngle = dist > hw ? (float)Math.Asin(hw / dist) : MathF.PI * 0.5f;
                        yield return new($"dtsav/{rule.Component}/self/{i}/{a.BirthOrder}", rule.Component, b.Activation,
                            new SbExConeSdfTemplate(sPos, 100f, ang, halfAngle), sPos, 0f);
                    }
                }
            }
        }
    }

    internal sealed record DtSavClipperSdfTemplate(ClipperPolygon Poly, Vector3 Origin, bool Inverted)
        : SbExSdfTemplate
    {
        private readonly JeunoClipperPolygonTemplate template = new(Poly, Origin);

        public override float Distance(float x, float z)
            => Inverted ? template.InvertedDistance(x, z) : template.Distance(x, z);
    }

    internal sealed record DtSavInvertedConeSdfTemplate(Vector3 Origin, float Radius, float CenterDirRad, float HalfAngleRad)
        : SbExSdfTemplate
    {
        private readonly float originX = Origin.X;
        private readonly float originZ = Origin.Z;
        private readonly float radius = Radius;
        private readonly float coneFactor = HalfAngleRad > MathF.PI * 0.5f ? -1f : 1f;
        private readonly float nlX = ComputeNlX(CenterDirRad, HalfAngleRad);
        private readonly float nlZ = ComputeNlZ(CenterDirRad, HalfAngleRad);
        private readonly float nrX = ComputeNrX(CenterDirRad, HalfAngleRad);
        private readonly float nrZ = ComputeNrZ(CenterDirRad, HalfAngleRad);

        private static float ComputeNlX(float centerDir, float halfAngle)
        {
            var cf = halfAngle > MathF.PI * 0.5f ? -1f : 1f;
            return cf * MathF.Cos(centerDir + halfAngle);
        }

        private static float ComputeNlZ(float centerDir, float halfAngle)
        {
            var cf = halfAngle > MathF.PI * 0.5f ? -1f : 1f;
            return -cf * MathF.Sin(centerDir + halfAngle);
        }

        private static float ComputeNrX(float centerDir, float halfAngle)
        {
            var cf = halfAngle > MathF.PI * 0.5f ? -1f : 1f;
            return -cf * MathF.Cos(centerDir - halfAngle);
        }

        private static float ComputeNrZ(float centerDir, float halfAngle)
        {
            var cf = halfAngle > MathF.PI * 0.5f ? -1f : 1f;
            return cf * MathF.Sin(centerDir - halfAngle);
        }

        public override float Distance(float x, float z)
        {
            var px = x - originX;
            var pz = z - originZ;
            var distOuter = MathF.Sqrt(px * px + pz * pz) - radius;
            var distLeft = px * nlX + pz * nlZ;
            var distRight = px * nrX + pz * nrZ;
            var maxSide = distLeft > distRight ? distLeft : distRight;
            var conef = coneFactor * maxSide;
            return distOuter > conef ? -distOuter : -conef;
        }
    }

    internal sealed record DtSavKnockbackInPolygonSdfTemplate(ClipperPolygon InsetPoly, Vector3 Center, Vector3 Origin, float DistanceVal)
        : SbExSdfTemplate
    {
        public override float Distance(float x, float z)
        {
            var dx = x - Origin.X;
            var dz = z - Origin.Z;
            var lenSq = dx * dx + dz * dz;
            var inv = lenSq > 0f ? DistanceVal / MathF.Sqrt(lenSq) : 0f;
            var rx = x - Center.X + dx * inv;
            var rz = z - Center.Z + dz * inv;
            return !InsetPoly.Contains(rx, rz) ? 0f : 1f;
        }
    }
}
