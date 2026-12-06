using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsC01AmtDarya => Definition.Key == "C011DaryaTheSeaMaid";
    internal bool IsC01AmtPari => Definition.Key == "C013PariOfPlenty";
    internal bool IsC01Amt => IsC01AmtDarya || IsC01AmtPari;
    internal bool HasC01AmtDrawing => IsC01Amt && !Completed && Primary != null;

    internal BozjaDelubrumTimeline? C01AmtTimeline { get; private set; }

    private readonly List<BozjaRule> c01AmtActiveRules = [];
    private readonly Dictionary<string, int> c01AmtCounts = [];

    internal bool C01AmtHas(string component) => c01AmtActiveRules.Any(r => r.Component == component);
    internal int C01AmtCount(string component) => c01AmtCounts.GetValueOrDefault(component, 0);

    internal int C01AmtCasters(string component)
        => Definition.Rules.FirstOrDefault(r => r.Component == component) is { } rule
            ? (IsC01AmtDarya && component == "AquaBall" ? daryaAquaBallCasts.Count : Casts.Count(c => c.Rule == rule))
            : 0;

    internal static int C01AmtRole(uint classJob) => classJob switch
    {
        1 or 3 or 19 or 21 or 32 or 37 => 1, // Tank
        6 or 24 or 28 or 33 or 40 => 2, // Healer
        2 or 4 or 20 or 22 or 29 or 30 or 34 or 39 or 41 or 43 => 3, // Melee (+BST)
        5 or 7 or 23 or 25 or 26 or 27 or 31 or 35 or 36 or 38 or 42 => 4, // Ranged (+BLU)
        _ => 0, // None
    };

    internal static bool C01AmtIsSupport(uint classJob) => C01AmtRole(classJob) is 1 or 2;

    internal void ActivateC01AmtRule(string component)
    {
        var rule = Definition.Rules.FirstOrDefault(r => r.Component == component);
        if (rule == null || c01AmtActiveRules.Contains(rule))
            return;
        c01AmtActiveRules.Add(rule);
        c01AmtCounts.Remove(component);

        ResetC01AmtRuleOnEnter(component);

        foreach (var actor in Actors.Values.OrderBy(a => a.BirthOrder))
        {
            if (actor.NativeNpc && !actor.Destroyed)
            {
                C01AmtCreated(actor, rule);
                if (actor.Cast != null)
                    StartC01Amt(actor, rule);
            }
            if (actor.ObservedTether.Id != 0)
                C01AmtTether(actor, actor.ObservedTether, false, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                C01AmtStatus(actor, status, true, rule);
        }
    }

    internal void DeactivateC01AmtRule(string component)
    {
        var rule = Definition.Rules.FirstOrDefault(r => r.Component == component);
        if (rule == null)
            return;
        c01AmtActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ClearC01AmtRuleOnExit(component);
    }

    private void BeginC01Amt()
    {
        if (!IsC01Amt)
            return;
        c01AmtActiveRules.Clear();
        c01AmtCounts.Clear();
        ResetC011DaryaState();
        ResetC013PariState();
        foreach (var actor in Actors.Values)
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ImmuneStatus(actor, status, true);
        C01AmtTimeline = new(this);
        C01AmtTimeline.Begin();
    }

    private void ClearC01Amt()
    {
        if (!IsC01Amt)
            return;
        C01AmtTimeline?.Stop();
        C01AmtTimeline = null;
        c01AmtActiveRules.Clear();
        c01AmtCounts.Clear();
        ResetC011DaryaState();
        ResetC013PariState();
    }

    private void ResetC01AmtRuleOnEnter(string component)
    {
        if (IsC01AmtDarya) OnEnterC011DaryaRule(component);
        else if (IsC01AmtPari) OnEnterC013PariRule(component);
    }

    private void ClearC01AmtRuleOnExit(string component)
    {
        if (IsC01AmtDarya) OnExitC011DaryaRule(component);
        else if (IsC01AmtPari) OnExitC013PariRule(component);
    }

    private void C01AmtCreated(BozjaActor actor, BozjaRule? singleRule = null)
    {
        if (!IsC01Amt || !Active)
            return;
        if (IsC01AmtDarya) C011DaryaCreated(actor, singleRule);
    }

    private void C01AmtStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule = null)
    {
        if (!IsC01Amt || !Active)
            return;
        if (IsC01AmtDarya) C011DaryaStatus(actor, status, gain, singleRule);
        else if (IsC01AmtPari) C013PariStatus(actor, status, gain, singleRule);
    }

    private void C01AmtTether(BozjaActor source, (uint Id, ulong Target) tether, bool untether, BozjaRule? singleRule = null)
    {
        if (!IsC01Amt || !Active)
            return;
        if (IsC01AmtDarya) C011DaryaTether(source, tether, untether, singleRule);
        else if (IsC01AmtPari) C013PariTether(source, tether, untether, singleRule);
    }

    private void C01AmtIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsC01Amt || !Active)
            return;
        if (IsC01AmtDarya) C011DaryaIcon(actor, icon, target);
        else if (IsC01AmtPari) C013PariIcon(actor, icon, target);
    }

    private void C01AmtEAnim(ulong source, uint state)
    {
        if (IsC01AmtDarya && Active)
            C011DaryaEAnim(source, state);
    }

    internal void C01AmtTargetVfx(ulong source, uint vfxId)
    {
        if (IsC01AmtDarya && Active)
            C011DaryaVfx(source, vfxId);
    }

    private bool StartC01Amt(BozjaActor actor, BozjaRule rule)
    {
        if (!IsC01Amt)
            return false;
        if (IsC01AmtDarya && StartC011Darya(actor, rule)) return true;
        if (IsC01AmtPari && StartC013Pari(actor, rule)) return true;
        if (!rule.Actions.Contains(actor.Cast!.ActionId))
            return rule.Kind == BozjaRuleKind.Artillery;
        if (rule.Kind == BozjaRuleKind.Artillery)
            return true;
        if (rule.Kind == BozjaRuleKind.Aoe)
        {
            var cast = actor.Cast!;
            Casts.Add(new(++serial, rule, actor, cast.Location,
                cast.Rotation ?? 0f, Activation(actor)) { Action = cast.ActionId });
            return true;
        }
        return false;
    }

    private bool FinishC01Amt(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsC01Amt)
            return false;
        if (IsC01AmtDarya && FinishC011Darya(actor, rule, spell)) return true;
        if (IsC01AmtPari && FinishC013Pari(actor, rule, spell)) return true;
        if (rule.Kind == BozjaRuleKind.Artillery)
            return true;
        if (rule.Kind == BozjaRuleKind.Aoe && rule.Actions.Contains(spell.ActionId))
        {
            var idx = Casts.FindIndex(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
            if (idx >= 0)
                Casts.RemoveAt(idx);
            return true;
        }
        return false;
    }

    private void C01AmtEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (!IsC01Amt || !Active)
            return;
        if (IsC01AmtDarya) C011DaryaEffect(caster, action, mainTarget, targets);
        else if (IsC01AmtPari) C013PariEffect(caster, action, mainTarget, targets);
    }

    private void UpdateC01Amt()
    {
        if (!IsC01Amt || !Active)
            return;
        if (IsC01AmtDarya) UpdateC011Darya();
        else if (IsC01AmtPari) UpdateC013Pari();
    }

    private IEnumerable<BozjaAoe> C01AmtVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsC01Amt || !Active)
            yield break;
        if (IsC01AmtDarya)
            foreach (var a in C011DaryaVisible(viewer, rule)) yield return a;
        else if (IsC01AmtPari)
            foreach (var a in C013PariVisible(viewer, rule)) yield return a;
    }

    private IEnumerable<BozjaHint> C01AmtHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01Amt || !Active)
            yield break;
        if (IsC01AmtDarya)
            foreach (var h in C011DaryaHints(viewer, rule)) yield return h;
        else if (IsC01AmtPari)
            foreach (var h in C013PariHints(viewer, rule)) yield return h;
    }

    private IEnumerable<string> C01AmtGlobalHints(BozjaRule rule)
    {
        if (!IsC01Amt || !Active)
            yield break;
        if (IsC01AmtDarya)
            foreach (var h in C011DaryaGlobalHints(rule)) yield return h;
        else if (IsC01AmtPari)
            foreach (var h in C013PariGlobalHints(rule)) yield return h;
    }

    private IEnumerable<BozjaZone> C01AmtNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01Amt || !Active)
            yield break;
        if (IsC01AmtDarya)
            foreach (var z in C011DaryaNavigation(viewer, rule)) yield return z;
        else if (IsC01AmtPari)
            foreach (var z in C013PariNavigation(viewer, rule)) yield return z;
    }

    internal IEnumerable<BozjaDamage> C01AmtDamage(BozjaRule rule)
    {
        if (!IsC01Amt || !Active)
            yield break;
        if (IsC01AmtDarya)
            foreach (var d in C011DaryaDamage(rule)) yield return d;
        else if (IsC01AmtPari)
            foreach (var d in C013PariDamage(rule)) yield return d;
    }
}
