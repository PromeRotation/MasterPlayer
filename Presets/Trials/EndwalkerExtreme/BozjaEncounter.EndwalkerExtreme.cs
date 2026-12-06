using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsEx1Zodiark => Definition == EndwalkerExtremeCatalog.Ex1Zodiark;
    internal bool IsEx2Hydaelyn => Definition == EndwalkerExtremeCatalog.Ex2Hydaelyn;
    internal bool IsEx3Endsinger => Definition == EndwalkerExtremeCatalog.Ex3Endsinger;
    internal bool IsEx4Barbariccia => Definition == EndwalkerExtremeCatalog.Ex4Barbariccia;
    internal bool IsEx5Rubicante => Definition == EndwalkerExtremeCatalog.Ex5Rubicante;
    internal bool IsEx6Golbez => Definition == EndwalkerExtremeCatalog.Ex6Golbez;
    internal bool IsEx7Zeromus => Definition == EndwalkerExtremeCatalog.Ex7Zeromus;
    internal bool IsEndwalkerExtreme =>
        IsEx1Zodiark || IsEx2Hydaelyn || IsEx3Endsinger ||
        IsEx4Barbariccia || IsEx5Rubicante || IsEx6Golbez || IsEx7Zeromus ||
        IsDawntrailExtreme || IsEndwalkerUnreal;
    internal bool HasEndwalkerExtremeDrawing => IsEndwalkerExtreme && !Completed && Primary != null;

    internal BozjaDelubrumTimeline? EndwalkerExtremeTimeline { get; private set; }
    private readonly List<BozjaRule> ewExActiveRules = [];
    private readonly Dictionary<string, int> ewExCounts = [];
    internal int EndwalkerExtremePhase { get; private set; }

    internal BozjaRule? EwExRule(string name) => Definition.Rules.FirstOrDefault(r => r.Component == name);
    internal bool EwExHas(string name) => ewExActiveRules.Any(r => r.Component == name);
    internal int EwExCount(string name) => ewExCounts.GetValueOrDefault(name, 0);
    private void IncEwExCount(string name) => ewExCounts[name] = ewExCounts.GetValueOrDefault(name, 0) + 1;

    private void TransitionEwExPhase(int nextPhase)
    {
        EndwalkerExtremeTimeline?.Stop();
        if (IsEx3QueenEternal)
            ewExActiveRules.RemoveAll(r => r.Component != "ArenaChanges");
        else if (IsEx5Necron)
            ewExActiveRules.RemoveAll(r => r.Component is not ("Wipe" or "Prisons" or "PrisonAdds"
                or "SpreadingFearEnrage" or "SpreadingFearInterrupt" or "ChokingGraspTB"
                or "ChokingGraspHealer" or "ChillingFingers" or "ChokingGrasp3" or "Slow"));
        else if (IsUn4Zurvan)
            ewExActiveRules.RemoveAll(r => r.Component != "P2Eidos");
        else
            ewExActiveRules.Clear();
        ewExCounts.Clear();
        Casts.Clear();
        ResetAllStacks();
        ClearEx1();
        ClearEx2();
        ClearEx3();
        ClearEwEx4();
        ClearEwEx5();
        ClearEwEx6();
        ClearEwEx7();
        ClearDawntrailExtreme(phaseTransition: true);
        ClearEndwalkerUnreal(phaseTransition: true);
        EndwalkerExtremePhase = nextPhase;
        EndwalkerExtremeTimeline = new(this);
        EndwalkerExtremeTimeline.Begin();
    }

    private void BeginEndwalkerExtreme()
    {
        ClearEwExStateOnly();
        EndwalkerExtremeTimeline = new(this);
        EndwalkerExtremeTimeline.Begin();
    }

    internal void ActivateEwExRule(string name)
    {
        DeactivateEwExRule(name);
        var rule = EwExRule(name);
        if (rule == null)
            return;
        ClearEwExComponent(name);
        ewExActiveRules.Add(rule);
        ReplayEwExRule(rule);
    }

    internal void DeactivateEwExRule(string name)
    {
        var rule = ewExActiveRules.FirstOrDefault(r => r.Component == name);
        if (rule == null)
            return;
        ewExActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ResetStacks(rule);
        ewExCounts.Remove(name);
        ClearEwExComponent(name);
    }

    private void ClearEwExComponent(string name)
    {
        if (IsEx1Zodiark) ClearEx1Rule(name);
        else if (IsEx2Hydaelyn) ClearEx2Rule(name);
        else if (IsEx3Endsinger) ClearEx3Rule(name);
        else if (IsEx4Barbariccia) ClearEwEx4Rule(name);
        else if (IsEx5Rubicante) ClearEwEx5Rule(name);
        else if (IsEx6Golbez) ClearEwEx6Rule(name);
        else if (IsEx7Zeromus) ClearEwEx7Rule(name);
        else if (IsDawntrailExtreme) ClearDtExComponent(name);
        else if (IsEndwalkerUnreal) ClearEwUnComponent(name);
    }

    private void ReplayEwExRule(BozjaRule rule)
    {
        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null && rule.Actions.Contains(actor.Cast.ActionId))
                Start(actor, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ObserveEndwalkerExtremeStatus(actor, status, true, rule);
            if (actor.ObservedTether.Target != 0)
                ObserveEndwalkerExtremeTether(actor, actor.ObservedTether, false, rule);
        }
        if (IsEx2Hydaelyn) ReplayEx2Rule(rule);
        else if (IsEx4Barbariccia) ReplayEwEx4Rule(rule);
        else if (IsEx5Rubicante) ReplayEwEx5Rule(rule);
        else if (IsEx6Golbez) ReplayEwEx6Rule(rule);
        else if (IsEx7Zeromus) ReplayEwEx7Rule(rule);
        else if (IsDawntrailExtreme) ReplayDtExRule(rule);
        else if (IsEndwalkerUnreal) ReplayEwUnRule(rule);
    }

    private void ClearEndwalkerExtreme()
    {
        EndwalkerExtremeTimeline?.Stop();
        EndwalkerExtremeTimeline = null;
        ClearEwExStateOnly();
    }

    private void ClearEwExStateOnly()
    {
        ewExActiveRules.Clear();
        ewExCounts.Clear();
        EndwalkerExtremePhase = 0;
        Arena = Definition.Arena;
        Center = Definition.Center;
        Casts.Clear();
        ResetAllStacks();
        ClearEx1();
        ClearEx2();
        ClearEx3();
        ClearEwEx4();
        ClearEwEx5();
        ClearEwEx6();
        ClearEwEx7();
        ClearDawntrailExtreme(phaseTransition: false);
        ClearEndwalkerUnreal(phaseTransition: false);
    }

    private void UpdateEndwalkerExtreme()
    {
        if (!IsEndwalkerExtreme)
            return;
        var primaryDead = Primary == null || Primary.Destroyed || Primary.Actor.Dead;
        var dtEx3Ended = IsEx3QueenEternal && (Primary == null || ((Primary.Destroyed || Primary.Actor.Dead) && (dtEx3BossP2 == null || dtEx3BossP2.Destroyed || dtEx3BossP2.Actor.Dead)));
        var un2Ended = IsUn2Sephirot && (Primary == null || ((Primary.Destroyed || Primary.Actor.Dead) && (un2BossP3 == null || un2BossP3.Destroyed || un2BossP3.Actor.Dead)));
        var un4Ended = IsUn4Zurvan && (Primary == null || ((Primary.Destroyed || Primary.Actor.Dead) && (un4BossP2 == null || un4BossP2.Destroyed || un4BossP2.Actor.Dead)));
        if (IsEx3QueenEternal ? dtEx3Ended : IsUn2Sephirot ? un2Ended : IsUn4Zurvan ? un4Ended : primaryDead)
        {
            Active = false;
            Completed = true;
            ClearEndwalkerExtreme();
            return;
        }
        if (IsEx1Zodiark) UpdateEx1();
        else if (IsEx2Hydaelyn) UpdateEx2();
        else if (IsEx3Endsinger) UpdateEx3();
        else if (IsEx4Barbariccia) UpdateEwEx4();
        else if (IsEx5Rubicante) UpdateEwEx5();
        else if (IsEx6Golbez) UpdateEwEx6();
        else if (IsEx7Zeromus) UpdateEwEx7();
        else if (IsDawntrailExtreme) UpdateDawntrailExtreme();
        else if (IsEndwalkerUnreal) UpdateEndwalkerUnreal();
        if (Active)
            EndwalkerExtremeTimeline?.Update();
    }

    private void EndwalkerExtremeActorCreated(BozjaActor actor)
    {
        if (!Active || !IsEndwalkerExtreme)
            return;
        if (IsEx2Hydaelyn) Ex2ActorCreated(actor);
        else if (IsEx4Barbariccia) EwEx4ActorCreated(actor);
        else if (IsEx5Rubicante) EwEx5ActorCreated(actor);
        else if (IsEx6Golbez) EwEx6ActorCreated(actor);
        else if (IsEx7Zeromus) EwEx7ActorCreated(actor);
        else if (IsDawntrailExtreme) DtExActorCreated(actor);
        else if (IsEndwalkerUnreal) EwUnActorCreated(actor);
    }

    private void EndwalkerExtremeActorDeath(BozjaActor actor)
    {
        if (!Active || !IsEndwalkerExtreme)
            return;
        if (IsDawntrailExtreme) DtExActorDeath(actor);
    }

    private void EndwalkerExtremeActorDestroyed(BozjaActor actor)
    {
        if (!Active || !IsEndwalkerExtreme)
            return;
        if (IsDawntrailExtreme) DtExActorDestroyed(actor);
    }

    internal IEnumerable<BozjaActor> EndwalkerExtremeInterruptTargets()
    {
        if (!Active || !IsEndwalkerExtreme)
            return [];
        if (IsEx5Necron) return DtEx5InterruptTargets();
        if (IsEx8Enuo) return DtEx8InterruptTargets();
        return [];
    }

    private void EndwalkerExtremeMapEffect(byte index, uint state)
    {
        if (!Active || !IsEndwalkerExtreme)
            return;
        if (IsEx1Zodiark) Ex1MapEffect(index, state);
        else if (IsEx5Rubicante) EwEx5MapEffect(index, state);
        else if (IsDawntrailExtreme) DtExMapEffect(index, state);
    }

    private void EndwalkerExtremeAnimation(ulong source, uint state)
    {
        if (!Active || !IsEndwalkerExtreme)
            return;
        if (IsEx7Zeromus) EwEx7Animation(source, state);
        else if (IsEndwalkerUnreal) EwUnAnimation(source, state);
    }

    private void EndwalkerExtremePlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (!Active || !IsEndwalkerExtreme)
            return;
        if (IsEx5Rubicante) EwEx5PlayActionTimeline(actor, id);
        else if (IsDawntrailExtreme) DtExPlayActionTimeline(actor, id);
    }

    private void EndwalkerExtremeDirector(uint command, uint param1, uint param2 = 0)
    {
        if (!Active || !IsEndwalkerExtreme)
            return;
        if (IsDawntrailExtreme) DtExDirector(command, param1, param2);
    }

    private void ObserveEndwalkerExtremeStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!Active || !IsEndwalkerExtreme)
            return;
        if (IsEx2Hydaelyn) Ex2Status(actor, status, gain, onlyRule);
        else if (IsEx3Endsinger) Ex3Status(actor, status, gain, onlyRule);
        else if (IsEx5Rubicante) EwEx5Status(actor, status, gain, onlyRule);
        else if (IsEx6Golbez) EwEx6Status(actor, status, gain, onlyRule);
        else if (IsEx7Zeromus) EwEx7Status(actor, status, gain, onlyRule);
        else if (IsDawntrailExtreme) DtExStatus(actor, status, gain, onlyRule);
        else if (IsEndwalkerUnreal) EwUnStatus(actor, status, gain, onlyRule);
    }

    private void ObserveEndwalkerExtremeTether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (!Active || !IsEndwalkerExtreme)
            return;
        if (IsEx1Zodiark) Ex1Tether(source, tether, lost, onlyRule);
        else if (IsEx3Endsinger) Ex3Tether(source, tether, lost, onlyRule);
        else if (IsEx4Barbariccia) EwEx4Tether(source, tether, lost, onlyRule);
        else if (IsEx5Rubicante) EwEx5Tether(source, tether, lost, onlyRule);
        else if (IsEx6Golbez) EwEx6Tether(source, tether, lost, onlyRule);
        else if (IsEx7Zeromus) EwEx7Tether(source, tether, lost, onlyRule);
        else if (IsDawntrailExtreme) DtExTether(source, tether, lost, onlyRule);
        else if (IsEndwalkerUnreal) EwUnTether(source, tether, lost, onlyRule);
    }

    private void EndwalkerExtremeIcon(BozjaActor actor, uint icon, ulong target = 0)
    {
        if (!Active || !IsEndwalkerExtreme)
            return;
        if (IsEx1Zodiark) Ex1Icon(actor, icon);
        else if (IsEx2Hydaelyn) Ex2Icon(actor, icon);
        else if (IsEx4Barbariccia) EwEx4Icon(actor, icon);
        else if (IsEx5Rubicante) EwEx5Icon(actor, icon);
        else if (IsEx6Golbez) EwEx6Icon(actor, icon);
        else if (IsEx7Zeromus) EwEx7Icon(actor, icon);
        else if (IsDawntrailExtreme) DtExIcon(actor, icon, target);
        else if (IsEndwalkerUnreal) EwUnIcon(actor, icon);
    }

    private bool EndwalkerExtremeStartCast(BozjaActor actor, BozjaRule rule)
    {
        if (!IsEndwalkerExtreme)
            return false;
        var handled = IsEx1Zodiark ? StartEx1Rule(actor, rule)
            : IsEx2Hydaelyn ? StartEx2Rule(actor, rule)
            : IsEx3Endsinger ? StartEx3Rule(actor, rule)
            : IsEx4Barbariccia ? StartEwEx4Rule(actor, rule)
            : IsEx5Rubicante ? StartEwEx5Rule(actor, rule)
            : IsEx6Golbez ? StartEwEx6Rule(actor, rule)
            : IsDawntrailExtreme ? StartDtExRule(actor, rule)
            : IsEndwalkerUnreal ? StartEwUnRule(actor, rule)
            : StartEwEx7Rule(actor, rule);
        return handled || (rule.Kind == BozjaRuleKind.Artillery && rule.Actions.Contains(actor.Cast!.ActionId));
    }

    private bool EndwalkerExtremeFinishCast(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsEndwalkerExtreme)
            return false;
        if (!rule.Actions.Contains(spell.ActionId))
            return false;
        var handled = IsEx1Zodiark ? FinishEx1Rule(actor, rule, spell)
            : IsEx2Hydaelyn ? FinishEx2Rule(actor, rule, spell)
            : IsEx3Endsinger ? FinishEx3Rule(actor, rule, spell)
            : IsEx4Barbariccia ? FinishEwEx4Rule(actor, rule, spell)
            : IsEx5Rubicante ? FinishEwEx5Rule(actor, rule, spell)
            : IsEx6Golbez ? FinishEwEx6Rule(actor, rule, spell)
            : IsDawntrailExtreme ? FinishDtExRule(actor, rule, spell)
            : IsEndwalkerUnreal ? FinishEwUnRule(actor, rule, spell)
            : FinishEwEx7Rule(actor, rule, spell);
        if ((IsEx4Barbariccia || IsEx5Rubicante || IsEx6Golbez || IsEx7Zeromus) && rule.Kind == BozjaRuleKind.Artillery)
            Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
        return handled || rule.Kind == BozjaRuleKind.Artillery;
    }

    private void EndwalkerExtremeEffect(BozjaActor caster, uint action, ulong target = 0, Vector3? position = null, IReadOnlyList<ulong>? targets = null, ushort? rotationInt = null)
    {
        if (!Active || !IsEndwalkerExtreme)
            return;
        if (IsEx1Zodiark) Ex1Effect(action);
        else if (IsEx2Hydaelyn) Ex2Effect(caster, action);
        else if (IsEx3Endsinger) Ex3Effect(caster, action);
        else if (IsEx4Barbariccia) EwEx4Effect(caster, action, target);
        else if (IsEx5Rubicante) EwEx5Effect(caster, action, target);
        else if (IsEx6Golbez) EwEx6Effect(caster, action, target);
        else if (IsEx7Zeromus) EwEx7Effect(caster, action, target, position);
        else if (IsDawntrailExtreme) DtExEffect(caster, action, target, targets, position, rotationInt);
        else if (IsEndwalkerUnreal) EwUnEffect(caster, action, target, position);
    }

    private IEnumerable<BozjaAoe> EndwalkerExtremeVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerExtreme)
            yield break;
        if (IsEx1Zodiark) { foreach (var a in Ex1Visible(viewer, rule)) yield return a; yield break; }
        if (IsEx2Hydaelyn) { foreach (var a in Ex2Visible(viewer, rule)) yield return a; yield break; }
        if (IsEx3Endsinger) { foreach (var a in Ex3Visible(viewer, rule)) yield return a; yield break; }
        if (IsEx1Valigarmanda) { foreach (var a in DtEx1Visible(viewer, rule)) yield return a; yield break; }
        if (IsEx2ZoraalJa) { foreach (var a in DtEx2Visible(viewer, rule)) yield return a; yield break; }
        if (IsEx3QueenEternal) { foreach (var a in DtEx3Visible(viewer, rule)) yield return a; yield break; }
        if (IsEx4Zelenia) { foreach (var a in DtEx4Visible(viewer, rule)) yield return a; yield break; }
        if (IsEx5Necron) { foreach (var a in DtEx5Visible(viewer, rule)) yield return a; yield break; }
        if (IsEx6GuardianArkveld) { foreach (var a in DtEx6Visible(viewer, rule)) yield return a; yield break; }
        if (IsEx7Doomtrain) { foreach (var a in DtEx7Visible(viewer, rule)) yield return a; yield break; }
        if (IsEx8Enuo) { foreach (var a in DtEx8Visible(viewer, rule)) yield return a; yield break; }
        if (IsEndwalkerUnreal) { foreach (var a in EwUnVisible(viewer, rule)) yield return a; yield break; }
        var p2 = IsEx4Barbariccia ? EwEx4Visible(viewer, rule)
            : IsEx5Rubicante ? EwEx5Visible(viewer, rule)
            : IsEx6Golbez ? EwEx6Visible(viewer, rule)
            : EwEx7Visible(viewer, rule);
        foreach (var a in p2) yield return a;
        if (rule.Kind == BozjaRuleKind.Artillery && rule.Component != "ImpactKnockback")
            foreach (var c in Casts)
                if (c.Rule == rule)
                    yield return new(c, false, true);
    }

    private IEnumerable<BozjaHint> EndwalkerExtremeHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerExtreme)
            return [];
        if (IsEx1Zodiark) return Ex1Hints(viewer, rule);
        if (IsEx2Hydaelyn) return Ex2Hints(viewer, rule);
        if (IsEx3Endsinger) return Ex3Hints(viewer, rule);
        if (IsEx4Barbariccia) return EwEx4Hints(viewer, rule);
        if (IsEx5Rubicante) return EwEx5Hints(viewer, rule);
        if (IsEx6Golbez) return EwEx6Hints(viewer, rule);
        if (IsEx1Valigarmanda) return DtEx1Hints(viewer, rule);
        if (IsEx2ZoraalJa) return DtEx2Hints(viewer, rule);
        if (IsEx3QueenEternal) return DtEx3Hints(viewer, rule);
        if (IsEx4Zelenia) return DtEx4Hints(viewer, rule);
        if (IsEx5Necron) return DtEx5Hints(viewer, rule);
        if (IsEx6GuardianArkveld) return DtEx6Hints(viewer, rule);
        if (IsEx7Doomtrain) return DtEx7Hints(viewer, rule);
        if (IsEx8Enuo) return DtEx8Hints(viewer, rule);
        if (IsEndwalkerUnreal) return EwUnHints(viewer, rule);
        return EwEx7Hints(viewer, rule);
    }

    private IEnumerable<string> EndwalkerExtremeGlobalHints(BozjaRule rule)
    {
        if (!Active || !IsEndwalkerExtreme)
            return [];
        if (IsEx2Hydaelyn) return Ex2GlobalHints(rule);
        if (IsEx4Barbariccia) return EwEx4GlobalHints(rule);
        if (IsEx5Rubicante) return EwEx5GlobalHints(rule);
        if (IsEx6Golbez) return EwEx6GlobalHints(rule);
        if (IsEx7Zeromus) return EwEx7GlobalHints(rule);
        if (IsEx1Valigarmanda) return DtEx1GlobalHints(rule);
        if (IsEx2ZoraalJa) return DtEx2GlobalHints(rule);
        if (IsEx3QueenEternal) return DtEx3GlobalHints(rule);
        if (IsEx4Zelenia) return DtEx4GlobalHints(rule);
        if (IsEx5Necron) return DtEx5GlobalHints(rule);
        if (IsEx6GuardianArkveld) return DtEx6GlobalHints(rule);
        if (IsEx7Doomtrain) return DtEx7GlobalHints(rule);
        if (IsEx8Enuo) return DtEx8GlobalHints(rule);
        if (IsEndwalkerUnreal) return EwUnGlobalHints(rule);
        return [];
    }

    private IEnumerable<BozjaZone> EndwalkerExtremeNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerExtreme)
            yield break;
        if (IsEx1Zodiark) { foreach (var z in Ex1Navigation(viewer, rule)) yield return z; yield break; }
        if (IsEx2Hydaelyn) { foreach (var z in Ex2Navigation(viewer, rule)) yield return z; yield break; }
        if (IsEx3Endsinger) yield break;
        if (IsEx1Valigarmanda) { foreach (var z in DtEx1Navigation(viewer, rule)) yield return z; yield break; }
        if (IsEx2ZoraalJa) { foreach (var z in DtEx2Navigation(viewer, rule)) yield return z; yield break; }
        if (IsEx3QueenEternal) { foreach (var z in DtEx3Navigation(viewer, rule)) yield return z; yield break; }
        if (IsEx4Zelenia) { foreach (var z in DtEx4Navigation(viewer, rule)) yield return z; yield break; }
        if (IsEx5Necron) { foreach (var z in DtEx5Navigation(viewer, rule)) yield return z; yield break; }
        if (IsEx6GuardianArkveld) { foreach (var z in DtEx6Navigation(viewer, rule)) yield return z; yield break; }
        if (IsEx7Doomtrain) { foreach (var z in DtEx7Navigation(viewer, rule)) yield return z; yield break; }
        if (IsEx8Enuo) { foreach (var z in DtEx8Navigation(viewer, rule)) yield return z; yield break; }
        if (IsEndwalkerUnreal) { foreach (var z in EwUnNavigation(viewer, rule)) yield return z; yield break; }
        var p2 = IsEx4Barbariccia ? EwEx4Navigation(viewer, rule)
            : IsEx5Rubicante ? EwEx5Navigation(viewer, rule)
            : IsEx6Golbez ? EwEx6Navigation(viewer, rule)
            : EwEx7Navigation(viewer, rule);
        foreach (var z in p2) yield return z;
        if (rule.Kind == BozjaRuleKind.Artillery && rule.Component != "ImpactKnockback")
            foreach (var c in Casts)
                if (c.Rule == rule)
                    yield return new($"ewex/cast/{rule.Component}/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
    }

    private IEnumerable<BozjaDamage> EndwalkerExtremeDamage(BozjaRule rule)
    {
        if (!Active || !IsEndwalkerExtreme)
            return [];
        if (IsEx2Hydaelyn) return Ex2Damage(rule);
        if (IsEx4Barbariccia) return EwEx4Damage(rule);
        if (IsEx5Rubicante) return EwEx5Damage(rule);
        if (IsEx6Golbez) return EwEx6Damage(rule);
        if (IsEx7Zeromus) return EwEx7Damage(rule);
        if (IsEx1Valigarmanda) return DtEx1Damage(rule);
        if (IsEx2ZoraalJa) return DtEx2Damage(rule);
        if (IsEx3QueenEternal) return DtEx3Damage(rule);
        if (IsEx4Zelenia) return DtEx4Damage(rule);
        if (IsEx5Necron) return DtEx5Damage(rule);
        if (IsEx6GuardianArkveld) return DtEx6Damage(rule);
        if (IsEx7Doomtrain) return DtEx7Damage(rule);
        if (IsEx8Enuo) return DtEx8Damage(rule);
        if (IsEndwalkerUnreal) return EwUnDamage(rule);
        return [];
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> EndwalkerExtremeMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerExtreme)
            return [];
        if (IsEx3Endsinger) return Ex3Movements(viewer, rule);
        if (IsEx4Barbariccia) return EwEx4Movements(viewer, rule);
        if (IsEx6Golbez) return EwEx6Movements(viewer, rule);
        if (IsEx1Valigarmanda) return DtEx1Movements(viewer, rule);
        if (IsEx2ZoraalJa) return DtEx2Movements(viewer, rule);
        if (IsEx3QueenEternal) return DtEx3Movements(viewer, rule);
        if (IsEx7Doomtrain) return DtEx7Movements(viewer, rule);
        if (IsEx8Enuo) return DtEx8Movements(viewer, rule);
        if (IsEndwalkerUnreal) return EwUnMovements(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> EndwalkerExtremeForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerExtreme)
            return [];
        if (IsEx1Zodiark) return Ex1ForegroundOutlines(viewer, rule);
        if (IsEx2Hydaelyn) return Ex2ForegroundOutlines(viewer, rule);
        if (IsEx4Barbariccia) return EwEx4ForegroundOutlines(viewer, rule);
        if (IsEx5Rubicante) return EwEx5ForegroundOutlines(viewer, rule);
        if (IsEx6Golbez) return EwEx6ForegroundOutlines(viewer, rule);
        if (IsEx7Zeromus) return EwEx7ForegroundOutlines(viewer, rule);
        if (IsEx1Valigarmanda) return DtEx1ForegroundOutlines(viewer, rule);
        if (IsEx2ZoraalJa) return DtEx2ForegroundOutlines(viewer, rule);
        if (IsEx3QueenEternal) return DtEx3ForegroundOutlines(viewer, rule);
        if (IsEx4Zelenia) return DtEx4ForegroundOutlines(viewer, rule);
        if (IsEx5Necron) return DtEx5ForegroundOutlines(viewer, rule);
        if (IsEx6GuardianArkveld) return DtEx6ForegroundOutlines(viewer, rule);
        if (IsEx7Doomtrain) return DtEx7ForegroundOutlines(viewer, rule);
        if (IsEx8Enuo) return DtEx8ForegroundOutlines(viewer, rule);
        if (IsEndwalkerUnreal) return EwUnForegroundOutlines(viewer, rule);
        return [];
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe)> EndwalkerExtremeForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerExtreme)
            return [];
        if (IsEx1Zodiark) return Ex1ForegroundLines(viewer, rule);
        if (IsEx2Hydaelyn) return Ex2ForegroundLines(rule);
        if (IsEx5Rubicante) return EwEx5ForegroundLines(viewer, rule);
        if (IsEx6Golbez) return EwEx6ForegroundLines(viewer, rule);
        if (IsEx7Zeromus) return EwEx7ForegroundLines(viewer, rule);
        if (IsEx2ZoraalJa) return DtEx2ForegroundLines(viewer, rule);
        if (IsEx3QueenEternal) return DtEx3ForegroundLines(viewer, rule);
        if (IsEx4Zelenia) return DtEx4ForegroundLines(viewer, rule);
        if (IsEx8Enuo) return DtEx8ForegroundLines(viewer, rule);
        if (IsEndwalkerUnreal) return EwUnForegroundLines(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> EndwalkerExtremeImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerExtreme)
            return [];
        if (IsEx1Zodiark) return Ex1ImportantPlayers(viewer, rule);
        if (IsEx2Hydaelyn) return Ex2ImportantPlayers(viewer, rule);
        if (IsEx4Barbariccia) return EwEx4ImportantPlayers(viewer, rule);
        if (IsEx5Rubicante) return EwEx5ImportantPlayers(viewer, rule);
        if (IsEx6Golbez) return EwEx6ImportantPlayers(viewer, rule);
        if (IsEx7Zeromus) return EwEx7ImportantPlayers(viewer, rule);
        if (IsEx1Valigarmanda) return DtEx1ImportantPlayers(viewer, rule);
        if (IsEx2ZoraalJa) return DtEx2ImportantPlayers(viewer, rule);
        if (IsEx3QueenEternal) return DtEx3ImportantPlayers(viewer, rule);
        if (IsEx4Zelenia) return DtEx4ImportantPlayers(viewer, rule);
        if (IsEx5Necron) return DtEx5ImportantPlayers(viewer, rule);
        if (IsEx6GuardianArkveld) return DtEx6ImportantPlayers(viewer, rule);
        if (IsEx7Doomtrain) return DtEx7ImportantPlayers(viewer, rule);
        if (IsEx8Enuo) return DtEx8ImportantPlayers(viewer, rule);
        if (IsEndwalkerUnreal) return EwUnImportantPlayers(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> EndwalkerExtremeDrawEnemies()
    {
        if (!Active || !IsEndwalkerExtreme)
            return [];
        if (IsEx2Hydaelyn) return Ex2DrawEnemies();
        if (IsEx1Valigarmanda) return DtEx1DrawEnemies();
        if (IsEx3QueenEternal) return DtEx3DrawEnemies();
        if (IsEx4Zelenia) return DtEx4DrawEnemies();
        if (IsEx5Necron) return DtEx5DrawEnemies();
        if (IsEx8Enuo) return DtEx8DrawEnemies();
        if (IsEndwalkerUnreal) return EwUnDrawEnemies();
        return [];
    }

    // ---- Shared UniformStack helpers (Styx, Echoes, ShiningSaber) ----
    private IEnumerable<BozjaHint> EwExUniformStackHints(BozjaActor viewer, List<(BozjaActor Target, DateTime Activation)> stacks, float radius, int minSize = 8, int maxSize = 8)
    {
        if (stacks.Count == 0) yield break;
        foreach (var s in stacks)
            if (ReferenceEquals(s.Target, viewer))
            {
                var qPos = SbExQuantized(s.Target.Actor.Position);
                var numStacked = 1;
                var badOverlap = false;
                foreach (var (_, a) in SbExLivingParty(true))
                {
                    if (ReferenceEquals(a, viewer)) continue;
                    if (SbExInCircle(a.Actor.Position, qPos, radius))
                    {
                        ++numStacked;
                        if (stacks.Any(x => ReferenceEquals(x.Target, a))) badOverlap = true;
                    }
                }
                yield return new("Stack!", badOverlap || numStacked < minSize || numStacked > maxSize);
                yield break;
            }
        var numParticipating = 0;
        var numUnsatisfied = 0;
        var living = SbExLivingParty(true).ToArray();
        foreach (var s in stacks)
        {
            var qPos = SbExQuantized(s.Target.Actor.Position);
            if (SbExInCircle(viewer.Actor.Position, qPos, radius)) { ++numParticipating; continue; }
            var inside = 1;
            foreach (var (_, p) in living)
                if (!ReferenceEquals(p, s.Target) && SbExInCircle(p.Actor.Position, qPos, radius))
                    ++inside;
            if (inside < minSize) ++numUnsatisfied;
        }
        if (numParticipating > 1) yield return new("Stack!", true);
        else if (numParticipating == 1) yield return new("Stack!", false);
        else if (numUnsatisfied > 0) yield return new("Stack!", true);
    }

    private IEnumerable<BozjaZone> EwExUniformStackNavigation(BozjaActor viewer, BozjaRule rule, List<(BozjaActor Target, DateTime Activation)> stacks, float radius, int maxSize = 8)
    {
        if (stacks.Count == 0) yield break;
        var isStackTarget = stacks.Any(s => ReferenceEquals(s.Target, viewer));
        if (isStackTarget)
        {
            foreach (var s in stacks)
            {
                if (!ReferenceEquals(s.Target, viewer)) continue;
                var candidates = new List<ISbExDistanceTemplate>();
                foreach (var (_, a) in SbExLivingParty())
                {
                    if (ReferenceEquals(a, viewer) || stacks.Any(x => ReferenceEquals(x.Target, a))) continue;
                    candidates.Add(new SbExInvertedCircleSdfTemplate(a.Actor.Position with { Y = 0f }, radius * 0.5f));
                }
                if (candidates.Count != 0)
                    yield return new($"ewex/{rule.Component}/stackself/{s.Target.BirthOrder}", rule.Component, s.Activation,
                        new SbExIntersectionSdfTemplate([.. candidates]), viewer.Actor.Position with { Y = 0f }, 0f);
            }
        }
        var joinTemplates = new List<ISbExDistanceTemplate>();
        foreach (var s in stacks)
        {
            if (ReferenceEquals(s.Target, viewer)) continue;
            var qPos = SbExQuantized(s.Target.Actor.Position);
            var numInside = SbExLivingParty().Count(p => SbExInCircle(p.Actor.Actor.Position, qPos, radius));
            var isInside = SbExInCircle(viewer.Actor.Position, qPos, radius);
            if ((!isInside && numInside < maxSize) || (isInside && numInside <= maxSize))
            {
                joinTemplates.Add(new SbExInvertedCircleSdfTemplate(qPos, radius));
                continue;
            }
            yield return new($"ewex/{rule.Component}/avoid/{s.Target.BirthOrder}", rule.Component, s.Activation,
                new CircleTemplate(isStackTarget ? 2f * radius : radius), qPos, 0f);
        }
        if (joinTemplates.Count != 0)
        {
            yield return new($"ewex/{rule.Component}/join", rule.Component, stacks[0].Activation,
                joinTemplates.Count == 1 ? (GeometryTemplate)joinTemplates[0] : new SbExUnionSdfTemplate([.. joinTemplates]),
                SbExQuantized(stacks[0].Target.Actor.Position), 0f);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> EwExUniformStackOutlines(BozjaActor viewer, BozjaRule rule, List<(BozjaActor Target, DateTime Activation)> stacks, float radius, int maxSize = 8)
    {
        var isTarget = stacks.Any(s => ReferenceEquals(s.Target, viewer));
        foreach (var s in stacks)
        {
            var qPos = SbExQuantized(s.Target.Actor.Position);
            bool danger;
            if (ReferenceEquals(s.Target, viewer)) danger = false;
            else
            {
                var numInside = SbExLivingParty(true).Count(p => SbExInCircle(p.Actor.Actor.Position, qPos, radius));
                var isInside = SbExInCircle(viewer.Actor.Position, qPos, radius);
                danger = (!isInside && numInside >= maxSize) || (isInside && numInside > maxSize) || isTarget;
            }
            yield return (EwExMakeCast(rule, s.Target, new CircleTemplate(radius), qPos, 0f, s.Activation), !danger);
        }
    }

    internal static bool EwExTank(BozjaActor actor) => JobRoleHelper.IsTank(actor.Actor.ClassJob);
    internal static bool EwExHealer(BozjaActor actor) => JobRoleHelper.IsHealer(actor.Actor.ClassJob);
    internal static bool EwExSupport(BozjaActor actor) => EwExTank(actor) || EwExHealer(actor);

    private BozjaCast EwExMakeCast(BozjaRule rule, BozjaActor caster, GeometryTemplate shape, Vector3 origin, float rotation, DateTime activation)
        => SbExMakeCast(rule, caster, shape, origin, rotation, activation);

    internal static (float Sin, float Cos) EwExDir(float angleRad) => ((float, float))Math.SinCos(angleRad);

    private bool EwExIsKnockbackImmune(BozjaActor viewer, DateTime activation = default)
    {
        var slot = SbExSlot(viewer);
        if (slot is < 0 or >= 64) return false;
        var exp = activation == default ? Now : activation;
        return immunity[slot, 0] > exp || immunity[slot, 1] > exp || immunity[slot, 2] > exp;
    }

    // ---- Shared UniformStackSpread helpers ----
    internal sealed record EwExStackEntry(BozjaActor Target, float Radius, DateTime Activation, int MinSize, int MaxSize, ulong ForbiddenMask);
    internal sealed record EwExSpreadEntry(BozjaActor Target, float Radius, DateTime Activation);

    private IEnumerable<BozjaHint> EwExUniformStackSpreadHints(
        BozjaActor viewer,
        IReadOnlyList<EwExStackEntry> stacks,
        IReadOnlyList<EwExSpreadEntry> spreads,
        string stackHint = "Stack!")
    {
        var slot = SbExSlot(viewer);
        var activeStacks = stacks.Where(s => !s.Target.Destroyed && !s.Target.Actor.Dead).ToArray();
        var activeSpreads = spreads.Where(s => !s.Target.Destroyed && !s.Target.Actor.Dead).ToArray();
        var partyLiving = SbExLivingParty(true).ToArray();
        var vPos = viewer.Actor.Position;

        var hitSpreadCheck = false;
        foreach (var s in activeSpreads)
        {
            if (ReferenceEquals(s.Target, viewer))
            {
                var qPos = SbExQuantized(s.Target.Actor.Position);
                var inDanger = partyLiving.Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, qPos, s.Radius));
                yield return new("Spread!", inDanger);
                hitSpreadCheck = true;
                break;
            }
        }
        if (!hitSpreadCheck)
        {
            var isStackSelf = false;
            foreach (var s in activeStacks)
            {
                if (!ReferenceEquals(s.Target, viewer)) continue;
                isStackSelf = true;
                var qPos = SbExQuantized(s.Target.Actor.Position);
                var numStacked = 1;
                var badOverlap = false;
                foreach (var (ps, p) in partyLiving)
                {
                    if (ReferenceEquals(p, viewer)) continue;
                    if (SbExInCircle(p.Actor.Position, qPos, s.Radius))
                    {
                        ++numStacked;
                        if ((s.ForbiddenMask & (1UL << ps)) != 0 || activeStacks.Any(x => ReferenceEquals(x.Target, p)))
                            badOverlap = true;
                    }
                }
                yield return new(stackHint, badOverlap || numStacked < s.MinSize || numStacked > s.MaxSize);
                break;
            }
            if (!isStackSelf)
            {
                var numParticipating = 0;
                var numUnsatisfied = 0;
                foreach (var s in activeStacks)
                {
                    if (slot >= 0 && (s.ForbiddenMask & (1UL << slot)) != 0)
                        continue;
                    var qPos = SbExQuantized(s.Target.Actor.Position);
                    if (SbExInCircle(vPos, qPos, s.Radius))
                    {
                        ++numParticipating;
                        continue;
                    }
                    var numInside = 1;
                    foreach (var (_, p) in partyLiving)
                        if (!ReferenceEquals(p, s.Target) && SbExInCircle(p.Actor.Position, qPos, s.Radius))
                            ++numInside;
                    if (numInside < s.MinSize)
                        ++numUnsatisfied;
                }
                if (numParticipating > 1 || numUnsatisfied > 0) yield return new(stackHint, true);
                else if (numParticipating == 1) yield return new(stackHint, false);
            }
        }

        foreach (var s in activeSpreads)
        {
            if (!ReferenceEquals(s.Target, viewer) && SbExInCircle(vPos, SbExQuantized(s.Target.Actor.Position), s.Radius))
            {
                yield return new("GTFO from spreads!", true);
                yield break;
            }
        }
        if (slot >= 0)
        {
            foreach (var s in activeStacks)
            {
                if (!ReferenceEquals(s.Target, viewer) && (s.ForbiddenMask & (1UL << slot)) != 0
                    && SbExInCircle(vPos, SbExQuantized(s.Target.Actor.Position), s.Radius))
                {
                    yield return new("GTFO from forbidden stacks!", true);
                    yield break;
                }
            }
        }
    }

    private IEnumerable<BozjaZone> EwExUniformStackSpreadNavigation(
        BozjaActor viewer,
        BozjaRule rule,
        IReadOnlyList<EwExStackEntry> stacks,
        IReadOnlyList<EwExSpreadEntry> spreads,
        float extraAiSpreadThreshold = 1f)
    {
        var activeStacks = stacks.Where(s => !s.Target.Destroyed && !s.Target.Actor.Dead).ToArray();
        var activeSpreads = spreads.Where(s => !s.Target.Destroyed && !s.Target.Actor.Dead).ToArray();
        if (activeStacks.Length == 0 && activeSpreads.Length == 0)
            yield break;
        var slot = SbExSlot(viewer);
        var living = SbExLivingParty().ToArray();
        if (living.Length < 2)
            yield break;

        var isSpreadTarget = activeSpreads.Any(s => ReferenceEquals(s.Target, viewer));
        var isStackTarget = activeStacks.Any(s => ReferenceEquals(s.Target, viewer));

        for (var i = 0; i < activeSpreads.Length; ++i)
        {
            var s = activeSpreads[i];
            if (!ReferenceEquals(s.Target, viewer))
            {
                yield return new($"ewex/{rule.Component}/spread/other/{i}", rule.Component, s.Activation,
                    new CircleTemplate(s.Radius + extraAiSpreadThreshold), SbExQuantized(s.Target.Actor.Position), 0f);
            }
            else
            {
                for (var j = 0; j < living.Length; ++j)
                {
                    var other = living[j].Actor;
                    if (!activeSpreads.Any(x => ReferenceEquals(x.Target, other)))
                        yield return new($"ewex/{rule.Component}/spread/self/{j}", rule.Component, s.Activation,
                            new CircleTemplate(s.Radius + extraAiSpreadThreshold), SbExQuantized(other.Actor.Position), 0f);
                }
            }
        }

        if (isStackTarget)
        {
            for (var i = 0; i < activeStacks.Length; ++i)
            {
                var s = activeStacks[i];
                if (!ReferenceEquals(s.Target, viewer)) continue;
                var candidates = new List<ISbExDistanceTemplate>();
                foreach (var (ps, a) in living)
                {
                    if (ReferenceEquals(a, viewer) || (s.ForbiddenMask & (1UL << ps)) != 0)
                        continue;
                    if (activeSpreads.Any(x => ReferenceEquals(x.Target, a)) || activeStacks.Any(x => ReferenceEquals(x.Target, a)))
                        continue;
                    candidates.Add(new SbExInvertedCircleSdfTemplate(a.Actor.Position with { Y = 0f }, s.Radius * 0.5f));
                }
                if (candidates.Count > 0)
                    yield return new($"ewex/{rule.Component}/stack/self/{i}", rule.Component, s.Activation,
                        new SbExIntersectionSdfTemplate([.. candidates]), viewer.Actor.Position with { Y = 0f }, 0f);
            }
        }

        var stacksIfz = new List<ISbExDistanceTemplate>();
        for (var i = 0; i < activeStacks.Length; ++i)
        {
            var s = activeStacks[i];
            var qPos = SbExQuantized(s.Target.Actor.Position);
            if (!ReferenceEquals(s.Target, viewer))
            {
                var forbidden = slot >= 0 && (s.ForbiddenMask & (1UL << slot)) != 0;
                if (!forbidden && !isSpreadTarget)
                {
                    var numInside = living.Count(p => (p.Slot < 0 || p.Slot >= 64 || (s.ForbiddenMask & (1UL << p.Slot)) == 0)
                        && SbExInCircle(p.Actor.Actor.Position, qPos, s.Radius));
                    var isInside = SbExInCircle(viewer.Actor.Position, qPos, s.Radius);
                    if ((!isInside && numInside < s.MaxSize) || (isInside && numInside <= s.MaxSize))
                    {
                        stacksIfz.Add(new SbExInvertedCircleSdfTemplate(qPos, s.Radius));
                        continue;
                    }
                }
                yield return new($"ewex/{rule.Component}/stack/avoid/{i}", rule.Component, s.Activation,
                    new CircleTemplate(!isStackTarget ? s.Radius : 2f * s.Radius), qPos, 0f);
            }
        }
        if (stacksIfz.Count == 1)
        {
            yield return new($"ewex/{rule.Component}/stack/join", rule.Component, activeStacks[0].Activation,
                (GeometryTemplate)stacksIfz[0], SbExQuantized(activeStacks[0].Target.Actor.Position), 0f);
        }
        else if (stacksIfz.Count > 1)
        {
            yield return new($"ewex/{rule.Component}/stack/join", rule.Component, activeStacks[0].Activation,
                new EwExOutsideOfUnionSdfTemplate([.. stacksIfz]), SbExQuantized(activeStacks[0].Target.Actor.Position), 0f);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> EwExUniformStackSpreadOutlines(
        BozjaActor viewer, BozjaRule rule,
        IReadOnlyList<EwExStackEntry> stacks,
        IReadOnlyList<EwExSpreadEntry> spreads,
        bool includeDeadTargets = false)
    {
        var slot = SbExSlot(viewer);
        var activeStacks = stacks.Where(s => includeDeadTargets || (!s.Target.Destroyed && !s.Target.Actor.Dead)).ToArray();
        var activeSpreads = spreads.Where(s => includeDeadTargets || (!s.Target.Destroyed && !s.Target.Actor.Dead)).ToArray();
        var isSpreadTarget = activeSpreads.Any(s => ReferenceEquals(s.Target, viewer));
        var isStackTarget = activeStacks.Any(s => ReferenceEquals(s.Target, viewer));

        foreach (var s in activeStacks)
        {
            var qPos = SbExQuantized(s.Target.Actor.Position);
            bool danger;
            if (ReferenceEquals(s.Target, viewer)) danger = false;
            else if ((slot >= 0 && (s.ForbiddenMask & (1UL << slot)) != 0) || isSpreadTarget || isStackTarget) danger = true;
            else
            {
                var numInside = SbExLivingParty(true).Count(p => SbExInCircle(p.Actor.Actor.Position, qPos, s.Radius));
                var isInside = SbExInCircle(viewer.Actor.Position, qPos, s.Radius);
                danger = (!isInside && numInside >= s.MaxSize) || (isInside && numInside > s.MaxSize);
            }
            yield return (EwExMakeCast(rule, s.Target, new CircleTemplate(s.Radius), qPos, 0f, s.Activation), !danger);
        }
        foreach (var s in activeSpreads)
            yield return (EwExMakeCast(rule, s.Target, new CircleTemplate(s.Radius), SbExQuantized(s.Target.Actor.Position), 0f, s.Activation), false);
    }

    private IEnumerable<BozjaDamage> EwExUniformStackSpreadDamage(
        IReadOnlyList<EwExStackEntry> stacks,
        IReadOnlyList<EwExSpreadEntry> spreads,
        bool raidwideOnResolve = true)
    {
        if (!raidwideOnResolve) yield break;
        var activeStacks = stacks.Where(s => !s.Target.Destroyed && !s.Target.Actor.Dead).ToArray();
        var activeSpreads = spreads.Where(s => !s.Target.Destroyed && !s.Target.Actor.Dead).ToArray();
        if (activeSpreads.Length != 0)
        {
            ulong spreadMask = 0;
            var firstAct = DateTime.MaxValue;
            foreach (var s in activeSpreads)
            {
                var slot = SbExSlot(s.Target);
                if (slot >= 0) spreadMask |= 1UL << slot;
                if (s.Activation < firstAct) firstAct = s.Activation;
            }
            if (spreadMask != 0) yield return new(spreadMask, firstAct, "Raidwide");
        }
        if (activeStacks.Length != 0)
        {
            ulong stackMask = 0;
            const ulong full = 0xFFFFFFFFFFFFFFFFUL;
            var firstAct = DateTime.MaxValue;
            foreach (var s in activeStacks)
            {
                stackMask |= full & ~s.ForbiddenMask;
                if (s.Activation < firstAct) firstAct = s.Activation;
            }
            if (stackMask != full) yield return new(stackMask, firstAct, "Shared");
        }
    }

    // ---- Shared GenericBaitAway helpers ----
    internal sealed record EwExBait(
        BozjaActor Source,
        BozjaActor Target,
        GeometryTemplate Shape,
        DateTime Activation,
        ulong ForbiddenMask = 0,
        float? CustomRotation = null,
        Vector3 Offset = default);

    private static float EwExBaitRotation(in EwExBait bait)
        => bait.CustomRotation ?? (!ReferenceEquals(bait.Source, bait.Target)
            ? SbExAngleFromDirection(bait.Target.Actor.Position.X - bait.Source.Actor.Position.X, bait.Target.Actor.Position.Z - bait.Source.Actor.Position.Z)
            : bait.Source.Actor.Rotation);

    private static Vector3 EwExBaitOrigin(in EwExBait bait, bool centerAtTarget)
        => ((centerAtTarget ? bait.Target.Actor.Position : bait.Source.Actor.Position) + bait.Offset) with { Y = 0f };

    private bool EwExBaitContains(in EwExBait bait, Vector3 pos, bool centerAtTarget)
    {
        var origin = EwExBaitOrigin(bait, centerAtTarget);
        var rot = EwExBaitRotation(bait);
        if (bait.Shape is CircleTemplate circle) return SbExInCircle(pos, origin, circle.Radius);
        if (bait.Shape is DonutTemplate donut)
        {
            var dSq = DistanceSquared(pos, origin);
            return dSq >= donut.InnerRadius * donut.InnerRadius && dSq <= donut.OuterRadius * donut.OuterRadius;
        }
        if (bait.Shape is FanTemplate fan) return SbExConeCheck(pos, origin, fan.Radius, rot, fan.AngleRadians * 0.5f);
        if (bait.Shape is RayRectangleTemplate ray)
        {
            var (sin, cos) = EwExDir(rot);
            return SbExRectCheck(pos, origin, sin, cos, ray.Length, 0f, (ray.MaxLocalX - ray.MinLocalX) * 0.5f);
        }
        if (bait.Shape is RectangleTemplate rect)
        {
            var (sin, cos) = EwExDir(rot);
            return SbExRectCheck(pos, origin, sin, cos, rect.Length * 0.5f, rect.Length * 0.5f, rect.Width * 0.5f);
        }
        return false;
    }

    private IEnumerable<BozjaAoe> EwExBaitVisible(
        BozjaActor? viewer, BozjaRule rule, IEnumerable<EwExBait> baits, bool centerAtTarget,
        bool alwaysDrawOtherBaits = true, bool onlyShowOutlines = false, bool ignoreOtherBaits = false)
    {
        if (viewer == null || onlyShowOutlines || ignoreOtherBaits) yield break;
        foreach (var b in baits)
        {
            if (b.Source.Actor.Dead || ReferenceEquals(b.Target, viewer)) continue;
            if (!alwaysDrawOtherBaits && !EwExBaitContains(b, viewer.Actor.Position, centerAtTarget)) continue;
            var origin = EwExBaitOrigin(b, centerAtTarget);
            yield return new(EwExMakeCast(rule, b.Source, b.Shape, origin, EwExBaitRotation(b), b.Activation), false);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> EwExBaitOutlines(
        BozjaActor viewer, BozjaRule rule, IEnumerable<EwExBait> baits, bool centerAtTarget, bool onlyShowOutlines = false)
    {
        foreach (var b in baits)
        {
            if (b.Source.Actor.Dead) continue;
            if (!onlyShowOutlines && !ReferenceEquals(b.Target, viewer)) continue;
            yield return (EwExMakeCast(rule, b.Source, b.Shape, EwExBaitOrigin(b, centerAtTarget), EwExBaitRotation(b), b.Activation), false);
        }
    }

    private IEnumerable<BozjaHint> EwExBaitHints(
        BozjaActor viewer, IEnumerable<EwExBait> baits, bool centerAtTarget, ulong forbiddenPlayers,
        string baitAwayHint = "Bait away from raid!", bool ignoreOtherBaits = false)
    {
        var slot = SbExSlot(viewer);
        var active = baits.Where(b => !b.Source.Actor.Dead).ToArray();
        if (slot >= 0 && (forbiddenPlayers & (1UL << slot)) != 0)
        {
            if (active.Any(b => ReferenceEquals(b.Target, viewer)))
                yield return new("Avoid baiting!", true);
        }
        else
        {
            foreach (var b in active)
            {
                if (!ReferenceEquals(b.Target, viewer)) continue;
                var clipped = SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && EwExBaitContains(b, p.Actor.Actor.Position, centerAtTarget));
                if (clipped)
                {
                    yield return new(baitAwayHint, true);
                    break;
                }
            }
        }
        if (!ignoreOtherBaits)
        {
            foreach (var b in active)
            {
                if (!ReferenceEquals(b.Target, viewer) && EwExBaitContains(b, viewer.Actor.Position, centerAtTarget))
                {
                    yield return new("GTFO from baited aoe!", true);
                    yield break;
                }
            }
        }
    }

    private IEnumerable<BozjaZone> EwExBaitNavigation(
        BozjaActor viewer, BozjaRule rule, IEnumerable<EwExBait> baits, bool centerAtTarget)
    {
        var living = SbExLivingParty().ToArray();
        var i = 0;
        foreach (var b in baits)
        {
            if (b.Source.Actor.Dead) continue;
            var origin = EwExBaitOrigin(b, centerAtTarget);
            var rot = EwExBaitRotation(b);
            if (!ReferenceEquals(b.Target, viewer))
            {
                yield return new($"ewex/{rule.Component}/bait/{i}", rule.Component, b.Activation, b.Shape, origin, rot);
            }
            else if (!ReferenceEquals(b.Source, b.Target))
            {
                foreach (var (_, a) in living)
                {
                    if (ReferenceEquals(a, viewer)) continue;
                    var dx = a.Actor.Position.X - b.Source.Actor.Position.X;
                    var dz = a.Actor.Position.Z - b.Source.Actor.Position.Z;
                    var ang = SbExAngleFromDirection(dx, dz);
                    var sPos = b.Source.Actor.Position with { Y = 0f };
                    if (b.Shape is CircleTemplate or DonutTemplate)
                        yield return new($"ewex/{rule.Component}/self/{i}/{a.BirthOrder}", rule.Component, b.Activation, b.Shape, a.Actor.Position - b.Offset, 0f);
                    else if (b.Shape is FanTemplate fan)
                        yield return new($"ewex/{rule.Component}/self/{i}/{a.BirthOrder}", rule.Component, b.Activation,
                            new SbExConeSdfTemplate(sPos, 100f, ang, fan.AngleRadians * 0.5f), sPos, 0f);
                    else if (b.Shape is RayRectangleTemplate ray)
                    {
                        var hw = (ray.MaxLocalX - ray.MinLocalX) * 0.5f;
                        var dist = MathF.Sqrt(dx * dx + dz * dz);
                        var halfAngle = dist > hw ? (float)Math.Asin(hw / dist) : MathF.PI * 0.5f;
                        yield return new($"ewex/{rule.Component}/self/{i}/{a.BirthOrder}", rule.Component, b.Activation,
                            new SbExConeSdfTemplate(sPos, 100f, ang, halfAngle), sPos, 0f);
                    }
                }
            }
            ++i;
        }
    }

    private IEnumerable<BozjaDamage> EwExBaitDamage(IReadOnlyList<EwExBait> rawBaits, bool allowDeadTargets, string? damageType)
    {
        if (string.IsNullOrEmpty(damageType) || rawBaits.Count == 0) yield break;
        ulong mask = 0;
        var any = false;
        foreach (var b in rawBaits)
        {
            if (b.Source.Actor.Dead || (!allowDeadTargets && b.Target.Actor.Dead)) continue;
            var slot = SbExSlot(b.Target);
            if (slot >= 0) { mask |= 1UL << slot; any = true; }
        }
        if (mask != 0 && any)
            yield return new(mask, rawBaits[0].Activation, damageType);
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> EwExBaitImportantPlayers(IEnumerable<EwExBait> baits, bool allowDeadTargets = true)
    {
        foreach (var b in baits)
        {
            if (b.Source.Actor.Dead || (!allowDeadTargets && b.Target.Actor.Dead)) continue;
            yield return (b.Target, false, null);
        }
    }
}
