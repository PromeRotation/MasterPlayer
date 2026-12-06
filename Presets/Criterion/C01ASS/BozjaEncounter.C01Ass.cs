using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsC01AssSilkie => C01AssCatalog.IsSilkieKey(Definition);
    internal bool IsC01AssGladiator => C01AssCatalog.IsGladiatorKey(Definition);
    internal bool IsC01AssShadowcaster => C01AssCatalog.IsShadowcasterKey(Definition);
    internal bool IsC01Ass => IsC01AssSilkie || IsC01AssGladiator || IsC01AssShadowcaster;
    internal bool IsC01AssSavage => C01AssCatalog.IsSavage(Definition);
    internal bool HasC01AssDrawing => IsC01Ass && !Completed && Primary != null;

    internal BozjaDelubrumTimeline? C01AssTimeline { get; private set; }

    private float c01AssSampleRadius = 29.5f;
    private readonly List<BozjaRule> c01AssActiveRules = [];
    private readonly Dictionary<string, int> c01AssCounts = [];

    internal static string C01AssCanonical(string component) => component switch
    {
        "NFizzlingDuster" or "SFizzlingDuster" => "FizzlingDuster",
        "NDustBluster" or "SDustBluster" => "DustBluster",
        "NSqueakyCleanE" or "SSqueakyCleanE" => "SqueakyCleanE",
        "NSqueakyCleanW" or "SSqueakyCleanW" => "SqueakyCleanW",
        "NChillingDusterPuff" or "SChillingDusterPuff" => "ChillingDusterPuff",
        "NBracingDusterPuff" or "SBracingDusterPuff" => "BracingDusterPuff",
        "NFizzlingDusterPuff" or "SFizzlingDusterPuff" => "FizzlingDusterPuff",
        "NRushOfMightFront" or "SRushOfMightFront" => "RushOfMightFront",
        "NRushOfMightBack" or "SRushOfMightBack" => "RushOfMightBack",
        "NSculptorsPassion" or "SSculptorsPassion" => "SculptorsPassion",
        "NRingOfMight1Out" or "SRingOfMight1Out" => "RingOfMight1Out",
        "NRingOfMight2Out" or "SRingOfMight2Out" => "RingOfMight2Out",
        "NRingOfMight3Out" or "SRingOfMight3Out" => "RingOfMight3Out",
        "NRingOfMight1In" or "SRingOfMight1In" => "RingOfMight1In",
        "NRingOfMight2In" or "SRingOfMight2In" => "RingOfMight2In",
        "NRingOfMight3In" or "SRingOfMight3In" => "RingOfMight3In",
        "NRackAndRuin" or "SRackAndRuin" => "RackAndRuin",
        "NNothingBesideRemains" or "SNothingBesideRemains" => "NothingBesideRemains",
        "NSunderedRemains" or "SSunderedRemains" => "SunderedRemains",
        "NFiresteelFracture" or "SFiresteelFracture" => "FiresteelFracture",
        "NPortalsBurn" or "SPortalsBurn" => "PortalsBurn",
        "NPortalsMirror" or "SPortalsMirror" => "PortalsMirror",
        "NBlazingBenifice" or "SBlazingBenifice" => "BlazingBenifice",
        "NInfernWave1" or "SInfernWave1" => "InfernWave1",
        "NInfernWave2" or "SInfernWave2" => "InfernWave2",
        "NPureFire" or "SPureFire" => "PureFire",
        _ => component,
    };

    private BozjaRule C01AssRule(string component)
    {
        var key = C01AssCanonical(component);
        return Definition.Rules.FirstOrDefault(r => r.Component == component)
            ?? Definition.Rules.Single(r => C01AssCanonical(r.Component) == key);
    }

    internal bool C01AssHas(string component)
    {
        var key = C01AssCanonical(component);
        return c01AssActiveRules.Any(r => r.Component == component || C01AssCanonical(r.Component) == key);
    }

    internal int C01AssCount(string component) => c01AssCounts.GetValueOrDefault(C01AssCanonical(component), 0);

    internal int C01AssCasters(string component)
        => (Definition.Rules.FirstOrDefault(r => r.Component == component)
            ?? Definition.Rules.FirstOrDefault(r => C01AssCanonical(r.Component) == C01AssCanonical(component))) is { Kind: BozjaRuleKind.Aoe } rule
            ? Casts.Count(c => c.Rule == rule)
            : 0;

    private IEnumerable<BozjaActor> C01AssLivingParty()
        => Party.Where(p => p.Slot is >= 0 and < 64)
            .OrderBy(p => p.Slot)
            .Select(p => Actors.GetValueOrDefault(p.EntityId))
            .Where(a => a is { Actor.Dead: false })
            .Cast<BozjaActor>();

    internal void ActivateC01AssRule(string component)
    {
        var key = C01AssCanonical(component);
        var rule = Definition.Rules.FirstOrDefault(r => r.Component == component)
            ?? Definition.Rules.FirstOrDefault(r => C01AssCanonical(r.Component) == key);
        if (rule == null || c01AssActiveRules.Contains(rule))
            return;
        c01AssActiveRules.Add(rule);
        if (rule.Kind == BozjaRuleKind.Aoe || IsC01AssShadowcaster && key is "FiresteelFracture" or "PureFire")
            c01AssCounts.Remove(key);
        if (IsC01AssGladiator && key is "RushOfMightFront" or "RushOfMightBack"
            or "RingOfMight1Out" or "RingOfMight2Out" or "RingOfMight3Out"
            or "RingOfMight1In" or "RingOfMight2In" or "RingOfMight3In"
            or "RackAndRuin" or "SunderedRemains")
            c01AssCounts.Remove(key);

        ResetC01AssRuleStateOnEnter(key);

        // Mirror BossMod's ActivateComponent<T> replay semantics for existing actors
        foreach (var actor in Actors.Values.OrderBy(a => a.BirthOrder))
        {
            if (actor.NativeNpc && !actor.Destroyed)
            {
                C01AssCreated(actor, rule);
                if (actor.Cast != null)
                    StartC01Ass(actor, rule);
            }
            if (actor.ObservedTether.Id != 0)
                C01AssTether(actor, actor.ObservedTether, false, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                C01AssStatus(actor, status, true, rule);
        }
    }

    internal void DeactivateC01AssRule(string component)
    {
        var key = C01AssCanonical(component);
        var rule = Definition.Rules.FirstOrDefault(r => r.Component == component)
            ?? Definition.Rules.FirstOrDefault(r => C01AssCanonical(r.Component) == key);
        if (rule == null)
            return;
        c01AssActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ClearC01AssRuleStateOnExit(key);
    }

    private void BeginC01Ass()
    {
        if (!IsC01Ass)
            return;
        c01AssSampleRadius = IsC01AssGladiator ? 19.5f : 29.5f;
        c01AssActiveRules.Clear();
        c01AssCounts.Clear();
        ResetC011SilkieState();
        ResetC012GladiatorState();
        ResetC013ShadowcasterState();
        foreach (var actor in Actors.Values)
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ImmuneStatus(actor, status, true);
        if (IsC01AssSilkie)
        {
            ActivateC01AssRule("ArenaChange");
            ActivateC01AssRule("PuffTracker");
        }
        else if (IsC01AssShadowcaster)
        {
            ActivateC01AssRule("ArenaChange");
        }
        C01AssTimeline = new(this);
        C01AssTimeline.Begin();
    }

    private void ClearC01Ass()
    {
        if (!IsC01Ass)
            return;
        C01AssTimeline?.Stop();
        C01AssTimeline = null;
        c01AssSampleRadius = IsC01AssGladiator ? 19.5f : 29.5f;
        c01AssActiveRules.Clear();
        c01AssCounts.Clear();
        ResetC011SilkieState();
        ResetC012GladiatorState();
        ResetC013ShadowcasterState();
    }

    private void ResetC01AssRuleStateOnEnter(string component)
    {
        if (IsC01AssSilkie) OnEnterSilkieRule(component);
        else if (IsC01AssGladiator) OnEnterGladiatorRule(component);
        else if (IsC01AssShadowcaster) OnEnterShadowcasterRule(component);
    }

    private void ClearC01AssRuleStateOnExit(string component)
    {
        if (IsC01AssSilkie) OnExitSilkieRule(component);
        else if (IsC01AssGladiator) OnExitGladiatorRule(component);
        else if (IsC01AssShadowcaster) OnExitShadowcasterRule(component);
    }

    private void C01AssCreated(BozjaActor actor, BozjaRule? singleRule = null)
    {
        if (!IsC01Ass || !Active)
            return;
        if (IsC01AssSilkie && (singleRule == null || singleRule.Component == "PuffTracker"))
            C011SilkieCreated(actor);
        if (IsC01AssShadowcaster)
            C013ShadowcasterCreated(actor, singleRule);
    }

    private void C01AssDestroyed(BozjaActor actor)
    {
        if (!IsC01Ass || !Active)
            return;
        if (IsC01AssShadowcaster)
            C013ShadowcasterDestroyed(actor);
    }

    private void C01AssStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule = null)
    {
        if (!IsC01Ass || !Active)
            return;
        if (IsC01AssSilkie) C011SilkieStatus(actor, status, gain, singleRule);
        else if (IsC01AssGladiator) C012GladiatorStatus(actor, status, gain, singleRule);
        else if (IsC01AssShadowcaster) C013ShadowcasterStatus(actor, status, gain, singleRule);
    }

    private void C01AssTether(BozjaActor source, (uint Id, ulong Target) tether, bool untether, BozjaRule? singleRule = null)
    {
        // C01ASS boss modules have no active tether BossComponents (PuffTethers polls actor.ObservedTether; CurseOfTheMonument has no source tether component)
    }

    private void C01AssAnimation(BozjaActor actor, uint state)
    {
        if (!IsC01Ass || !Active)
            return;
        if (IsC01AssShadowcaster)
            C013ShadowcasterAnimation(actor, state);
    }

    private void C01AssMapEffect(byte index, uint state)
    {
        if (!IsC01Ass || !Active)
            return;
        if (IsC01AssSilkie && index == 0x01 && state == 0x00020001u)
        {
            Arena = C01AssCatalog.SilkieDefaultArena;
            c01AssSampleRadius = 20f;
            silkieAssBorder = null;
        }
        else if (IsC01AssShadowcaster && index == 0x02 && state == 0x00080004u)
        {
            Arena = C01AssCatalog.ShadowcasterDefaultArena;
            c01AssSampleRadius = 20f;
            shadowBorder = null;
        }
    }

    private bool StartC01Ass(BozjaActor actor, BozjaRule rule)
    {
        if (!IsC01Ass)
            return false;
        if (!rule.Actions.Contains(actor.Cast!.ActionId))
            return rule.Kind == BozjaRuleKind.Artillery;
        if (IsC01AssSilkie && StartC011Silkie(actor, rule)) return true;
        if (IsC01AssGladiator && StartC012Gladiator(actor, rule)) return true;
        if (IsC01AssShadowcaster && StartC013Shadowcaster(actor, rule)) return true;
        if (rule.Kind == BozjaRuleKind.Artillery)
            return true;
        if (rule.Kind == BozjaRuleKind.Aoe)
        {
            var cast = actor.Cast!;
            Casts.Add(new(++serial, rule, actor, cast.Location,
                cast.Rotation ?? 0f, Activation(actor)) { Action = cast.ActionId });
            return true;
        }
        if (rule.Kind == BozjaRuleKind.Spread)
        {
            var cast = actor.Cast!;
            var target = Actors.GetValueOrDefault(cast.TargetId);
            if (target != null)
                Casts.Add(new(++serial, rule, actor, cast.Location, cast.Rotation ?? 0f, Activation(actor))
                { Target = target, Action = cast.ActionId });
            return true;
        }
        return false;
    }

    private bool FinishC01Ass(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsC01Ass)
            return false;
        if (IsC01AssSilkie && FinishC011Silkie(actor, rule, spell)) return true;
        if (IsC01AssGladiator && FinishC012Gladiator(actor, rule, spell)) return true;
        if (IsC01AssShadowcaster && FinishC013Shadowcaster(actor, rule, spell)) return true;
        if (rule.Kind == BozjaRuleKind.Artillery)
            return true;
        if (rule.Kind == BozjaRuleKind.Aoe && rule.Actions.Contains(spell.ActionId))
        {
            var idx = Casts.FindIndex(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
            if (idx >= 0)
                Casts.RemoveAt(idx);
            return true;
        }
        if (rule.Kind == BozjaRuleKind.Spread && rule.Actions.Contains(spell.ActionId))
        {
            var idx = Casts.FindIndex(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
            if (idx >= 0) Casts.RemoveAt(idx);
            return true;
        }
        return false;
    }

    private void C01AssEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (!IsC01Ass || !Active)
            return;
        foreach (var rule in c01AssActiveRules)
            if (rule.Kind == BozjaRuleKind.Aoe && rule.Actions.Contains(action))
            {
                var key = C01AssCanonical(rule.Component);
                c01AssCounts[key] = c01AssCounts.GetValueOrDefault(key, 0) + 1;
            }
        if (IsC01AssSilkie) C011SilkieEffect(caster, action, mainTarget);
        else if (IsC01AssGladiator) C012GladiatorEffect(caster, action, mainTarget);
        else if (IsC01AssShadowcaster) C013ShadowcasterEffect(caster, action, mainTarget, targets);
    }

    private void UpdateC01Ass()
    {
        if (!IsC01Ass || !Active)
            return;
        if (IsC01AssSilkie) UpdateC011Silkie();
        else if (IsC01AssGladiator) UpdateC012Gladiator();
        else if (IsC01AssShadowcaster) UpdateC013Shadowcaster();
    }

    private IEnumerable<BozjaAoe> C01AssVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsC01Ass || !Active)
            yield break;
        if (IsC01AssSilkie)
            foreach (var a in C011SilkieVisible(viewer, rule)) yield return a;
        else if (IsC01AssGladiator)
            foreach (var a in C012GladiatorVisible(viewer, rule)) yield return a;
        else if (IsC01AssShadowcaster)
            foreach (var a in C013ShadowcasterVisible(viewer, rule)) yield return a;
    }

    private IEnumerable<BozjaHint> C01AssHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01Ass || !Active)
            yield break;
        if (IsC01AssSilkie)
            foreach (var h in C011SilkieHints(viewer, rule)) yield return h;
        else if (IsC01AssGladiator)
            foreach (var h in C012GladiatorHints(viewer, rule)) yield return h;
        else if (IsC01AssShadowcaster)
            foreach (var h in C013ShadowcasterHints(viewer, rule)) yield return h;
    }

    private IEnumerable<BozjaZone> C01AssNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01Ass || !Active)
            yield break;
        if (IsC01AssSilkie)
            foreach (var z in C011SilkieNavigation(viewer, rule)) yield return z;
        else if (IsC01AssGladiator)
            foreach (var z in C012GladiatorNavigation(viewer, rule)) yield return z;
        else if (IsC01AssShadowcaster)
            foreach (var z in C013ShadowcasterNavigation(viewer, rule)) yield return z;
    }

    internal IEnumerable<BozjaDamage> C01AssDamage(BozjaRule rule)
    {
        if (!IsC01Ass || !Active)
            yield break;
        if (IsC01AssSilkie)
            foreach (var d in C011SilkieDamage(rule)) yield return d;
        else if (IsC01AssGladiator)
            foreach (var d in C012GladiatorDamage(rule)) yield return d;
        else if (IsC01AssShadowcaster)
            foreach (var d in C013ShadowcasterDamage(rule)) yield return d;
    }
}
