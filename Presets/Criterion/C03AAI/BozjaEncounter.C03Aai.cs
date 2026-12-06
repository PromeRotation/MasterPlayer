using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsC03AaiKetuduke => C03AaiCatalog.IsKetudukeKey(Definition);
    internal bool IsC03AaiLala => C03AaiCatalog.IsLalaKey(Definition);
    internal bool IsC03AaiStatice => C03AaiCatalog.IsStaticeKey(Definition);
    internal bool IsC03Aai => IsC03AaiKetuduke || IsC03AaiLala || IsC03AaiStatice;
    internal bool IsC03AaiSavage => C03AaiCatalog.IsSavage(Definition);
    internal bool HasC03AaiDrawing => IsC03Aai && !Completed && Primary != null;

    internal BozjaDelubrumTimeline? C03AaiTimeline { get; private set; }

    private readonly List<BozjaRule> c03AaiActiveRules = [];
    private readonly Dictionary<string, int> c03AaiCounts = [];

    internal static string C03AaiCanonical(string component) => component switch
    {
        "NTidalRoar" or "STidalRoar" => "TidalRoar",
        "NBubbleNet1" or "SBubbleNet1" => "BubbleNet1",
        "NBubbleNet2" or "SBubbleNet2" => "BubbleNet2",
        "NHydrobomb" or "SHydrobomb" => "Hydrobomb",
        "NArcaneBlight" or "SArcaneBlight" => "ArcaneBlight",
        "NConstructiveFigure" or "SConstructiveFigure" => "ConstructiveFigure",
        "NExplosiveTheorem" or "SExplosiveTheorem" => "ExplosiveTheorem",
        "NTelluricTheorem" or "STelluricTheorem" => "TelluricTheorem",
        "NTriggerHappy" or "STriggerHappy" => "TriggerHappy",
        "NSurpriseBalloon" or "SSurpriseBalloon" => "SurpriseBalloon",
        "NFaerieRing" or "SFaerieRing" => "FaerieRing",
        _ => component,
    };

    private BozjaRule C03AaiRule(string component)
    {
        var key = C03AaiCanonical(component);
        return Definition.Rules.FirstOrDefault(r => r.Component == component)
            ?? Definition.Rules.Single(r => C03AaiCanonical(r.Component) == key);
    }

    internal bool C03AaiHas(string component)
    {
        var key = C03AaiCanonical(component);
        return c03AaiActiveRules.Any(r => r.Component == component || C03AaiCanonical(r.Component) == key);
    }

    internal int C03AaiCount(string component) => c03AaiCounts.GetValueOrDefault(C03AaiCanonical(component), 0);

    internal int C03AaiCasters(string component)
        => (Definition.Rules.FirstOrDefault(r => r.Component == component)
            ?? Definition.Rules.FirstOrDefault(r => C03AaiCanonical(r.Component) == C03AaiCanonical(component))) is { Kind: BozjaRuleKind.Aoe } rule
            ? Casts.Count(c => c.Rule == rule)
            : 0;

    private IEnumerable<BozjaActor> C03AaiLivingParty()
        => Party.Where(p => p.Slot is >= 0 and < 64)
            .OrderBy(p => p.Slot)
            .Select(p => Actors.GetValueOrDefault(p.EntityId))
            .Where(a => a is { Actor.Dead: false })!;

    internal void ActivateC03AaiRule(string component)
    {
        var key = C03AaiCanonical(component);
        var rule = Definition.Rules.FirstOrDefault(r => r.Component == component)
            ?? Definition.Rules.FirstOrDefault(r => C03AaiCanonical(r.Component) == key);
        if (rule == null || c03AaiActiveRules.Contains(rule))
            return;
        c03AaiActiveRules.Add(rule);
        c03AaiCounts.Remove(key);

        ResetC03AaiRuleStateOnEnter(key);

        foreach (var actor in Actors.Values.OrderBy(a => a.BirthOrder))
        {
            if (actor.NativeNpc && !actor.Destroyed)
            {
                C03AaiCreated(actor, rule);
                if (actor.Cast != null)
                    StartC03Aai(actor, rule);
            }
            if (actor.ObservedTether.Id != 0)
                C03AaiTether(actor, actor.ObservedTether, false, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                C03AaiStatus(actor, status, true, rule);
        }
    }

    internal void DeactivateC03AaiRule(string component)
    {
        var key = C03AaiCanonical(component);
        var rule = Definition.Rules.FirstOrDefault(r => r.Component == component)
            ?? Definition.Rules.FirstOrDefault(r => C03AaiCanonical(r.Component) == key);
        if (rule == null)
            return;
        c03AaiActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ClearC03AaiRuleStateOnExit(key);
    }

    private void BeginC03Aai()
    {
        if (!IsC03Aai)
            return;
        c03AaiActiveRules.Clear();
        c03AaiCounts.Clear();
        ResetC031KetudukeState();
        ResetC032LalaState();
        ResetC033StaticeState();
        foreach (var actor in Actors.Values)
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ImmuneStatus(actor, status, true);
        C03AaiTimeline = new(this);
        C03AaiTimeline.Begin();
    }

    private void ClearC03Aai()
    {
        if (!IsC03Aai)
            return;
        C03AaiTimeline?.Stop();
        C03AaiTimeline = null;
        c03AaiActiveRules.Clear();
        c03AaiCounts.Clear();
        ResetC031KetudukeState();
        ResetC032LalaState();
        ResetC033StaticeState();
    }

    private void ResetC03AaiRuleStateOnEnter(string component)
    {
        if (IsC03AaiKetuduke) OnEnterC031KetudukeRule(component);
        else if (IsC03AaiLala) OnEnterC032LalaRule(component);
        else if (IsC03AaiStatice) OnEnterC033StaticeRule(component);
    }

    private void ClearC03AaiRuleStateOnExit(string component)
    {
        if (IsC03AaiKetuduke) OnExitC031KetudukeRule(component);
        else if (IsC03AaiLala) OnExitC032LalaRule(component);
        else if (IsC03AaiStatice) OnExitC033StaticeRule(component);
    }

    private void C03AaiCreated(BozjaActor actor, BozjaRule? singleRule = null)
    {
        if (!IsC03Aai || !Active)
            return;
        if (IsC03AaiKetuduke) C031KetudukeCreated(actor, singleRule);
        else if (IsC03AaiLala) C032LalaCreated(actor, singleRule);
        else if (IsC03AaiStatice) C033StaticeCreated(actor, singleRule);
    }

    private void C03AaiStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule = null)
    {
        if (!IsC03Aai || !Active)
            return;
        if (IsC03AaiKetuduke) C031KetudukeStatus(actor, status, gain, singleRule);
        else if (IsC03AaiLala) C032LalaStatus(actor, status, gain, singleRule);
        else if (IsC03AaiStatice) C033StaticeStatus(actor, status, gain, singleRule);
    }

    private void C03AaiTether(BozjaActor source, (uint Id, ulong Target) tether, bool untether, BozjaRule? singleRule = null)
    {
        if (!IsC03Aai || !Active)
            return;
        if (IsC03AaiStatice) C033StaticeTether(source, tether, untether, singleRule);
    }

    private void C03AaiIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsC03Aai || !Active)
            return;
        if (IsC03AaiLala) C032LalaIcon(actor, icon, target);
        else if (IsC03AaiStatice) C033StaticeIcon(actor, icon, target);
    }

    private void C03AaiMapEffect(byte index, uint state)
    {
        if (IsC03AaiKetuduke && Active)
            C031KetudukeMapEffect(index, state);
    }

    private bool StartC03Aai(BozjaActor actor, BozjaRule rule)
    {
        if (!IsC03Aai)
            return false;
        if (!rule.Actions.Contains(actor.Cast!.ActionId))
            return rule.Kind == BozjaRuleKind.Artillery;
        if (IsC03AaiKetuduke && StartC031Ketuduke(actor, rule)) return true;
        if (IsC03AaiLala && StartC032Lala(actor, rule)) return true;
        if (IsC03AaiStatice && StartC033Statice(actor, rule)) return true;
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

    private bool FinishC03Aai(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsC03Aai)
            return false;
        if (IsC03AaiKetuduke && FinishC031Ketuduke(actor, rule, spell)) return true;
        if (IsC03AaiLala && FinishC032Lala(actor, rule, spell)) return true;
        if (IsC03AaiStatice && FinishC033Statice(actor, rule, spell)) return true;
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

    private void C03AaiEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (!IsC03Aai || !Active)
            return;
        foreach (var rule in c03AaiActiveRules)
            if (rule.Kind == BozjaRuleKind.Aoe && rule.Actions.Contains(action))
            {
                var key = C03AaiCanonical(rule.Component);
                c03AaiCounts[key] = c03AaiCounts.GetValueOrDefault(key, 0) + 1;
            }
        if (IsC03AaiKetuduke) C031KetudukeEffect(caster, action, mainTarget, targets);
        else if (IsC03AaiLala) C032LalaEffect(caster, action, mainTarget, targets);
        else if (IsC03AaiStatice) C033StaticeEffect(caster, action, mainTarget, targets);
    }

    private void UpdateC03Aai()
    {
        if (!IsC03Aai || !Active)
            return;
        if (IsC03AaiKetuduke) UpdateC031Ketuduke();
        else if (IsC03AaiStatice) UpdateC033Statice();
    }

    internal IEnumerable<BozjaEye> C03AaiEyes(BozjaActor? viewer)
    {
        if (!IsC03AaiLala || !Active || viewer == null)
            yield break;
        foreach (var e in C032LalaEyes(viewer))
            yield return e;
    }

    private IEnumerable<BozjaAoe> C03AaiVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsC03Aai || !Active)
            yield break;
        if (IsC03AaiKetuduke)
            foreach (var a in C031KetudukeVisible(viewer, rule)) yield return a;
        else if (IsC03AaiLala)
            foreach (var a in C032LalaVisible(viewer, rule)) yield return a;
        else if (IsC03AaiStatice)
            foreach (var a in C033StaticeVisible(viewer, rule)) yield return a;
    }

    private IEnumerable<BozjaHint> C03AaiHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03Aai || !Active)
            yield break;
        if (IsC03AaiKetuduke)
            foreach (var h in C031KetudukeHints(viewer, rule)) yield return h;
        else if (IsC03AaiLala)
            foreach (var h in C032LalaHints(viewer, rule)) yield return h;
        else if (IsC03AaiStatice)
            foreach (var h in C033StaticeHints(viewer, rule)) yield return h;
    }

    private IEnumerable<string> C03AaiGlobalHints(BozjaRule rule)
    {
        if (!IsC03Aai || !Active)
            yield break;
        if (IsC03AaiKetuduke)
            foreach (var h in C031KetudukeGlobalHints(rule)) yield return h;
        else if (IsC03AaiStatice)
            foreach (var h in C033StaticeGlobalHints(rule)) yield return h;
    }

    private IEnumerable<BozjaZone> C03AaiNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03Aai || !Active)
            yield break;
        if (IsC03AaiKetuduke)
            foreach (var z in C031KetudukeNavigation(viewer, rule)) yield return z;
        else if (IsC03AaiLala)
            foreach (var z in C032LalaNavigation(viewer, rule)) yield return z;
        else if (IsC03AaiStatice)
            foreach (var z in C033StaticeNavigation(viewer, rule)) yield return z;
    }

    internal IEnumerable<BozjaDamage> C03AaiDamage(BozjaRule rule)
    {
        if (!IsC03Aai || !Active)
            yield break;
        if (IsC03AaiKetuduke)
            foreach (var d in C031KetudukeDamage(rule)) yield return d;
        else if (IsC03AaiStatice)
            foreach (var d in C033StaticeDamage(rule)) yield return d;
    }
}
