using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsC02AmrShishio => C02AmrCatalog.IsShishioKey(Definition);
    internal bool IsC02AmrGorai => C02AmrCatalog.IsGoraiKey(Definition);
    internal bool IsC02AmrMoko => C02AmrCatalog.IsMokoKey(Definition);
    internal bool IsC02Amr => IsC02AmrShishio || IsC02AmrGorai || IsC02AmrMoko;
    internal bool IsC02AmrSavage => C02AmrCatalog.IsSavage(Definition);
    internal bool HasC02AmrDrawing => IsC02Amr && !Completed && Primary != null;

    internal BozjaDelubrumTimeline? C02AmrTimeline { get; private set; }

    private float c02AmrSampleRadius = 24.5f;
    private readonly List<BozjaRule> c02AmrActiveRules = [];
    private readonly Dictionary<string, int> c02AmrCounts = [];

    internal static string C02AmrCanonical(string component) => component switch
    {
        "NSplittingCry" or "SSplittingCry" => "SplittingCry",
        "NThunderVortex" or "SThunderVortex" => "ThunderVortex",
        "NLightningBolt" or "SLightningBolt" => "LightningBolt",
        "NHauntingCryVermilionAura" or "SHauntingCryVermilionAura" => "HauntingCryVermilionAura",
        "NHauntingCryStygianAura" or "SHauntingCryStygianAura" => "HauntingCryStygianAura",
        "NUnenlightenment" or "SUnenlightenment" => "Unenlightenment",
        "NImpurePurgationAOE" or "SImpurePurgationAOE" => "ImpurePurgationAOE",
        "NRousingReincarnation" or "SRousingReincarnation" => "RousingReincarnation",
        "NFightingSpirits" or "SFightingSpirits" => "FightingSpirits",
        "NMalformedReincarnation" or "SMalformedReincarnation" => "MalformedReincarnation",
        "NFlickeringFlame" or "SFlickeringFlame" => "FlickeringFlame",
        "NLateralSlice" or "SLateralSlice" => "LateralSlice",
        "NScarletAuspice" or "SScarletAuspice" => "ScarletAuspice",
        "NBoundlessScarletFirst" or "SBoundlessScarletFirst" => "BoundlessScarletFirst",
        "NBoundlessScarletRest" or "SBoundlessScarletRest" => "BoundlessScarletRest",
        "NAzureAuspice" or "SAzureAuspice" => "AzureAuspice",
        "NBoundlessAzure" or "SBoundlessAzure" => "BoundlessAzure",
        _ => component,
    };

    private BozjaRule C02AmrRule(string component)
    {
        var key = C02AmrCanonical(component);
        return Definition.Rules.FirstOrDefault(r => r.Component == component)
            ?? Definition.Rules.Single(r => C02AmrCanonical(r.Component) == key);
    }

    internal bool C02AmrHas(string component)
    {
        var key = C02AmrCanonical(component);
        return c02AmrActiveRules.Any(r => r.Component == component || C02AmrCanonical(r.Component) == key);
    }

    internal int C02AmrCount(string component) => c02AmrCounts.GetValueOrDefault(C02AmrCanonical(component), 0);

    internal int C02AmrCasters(string component)
        => (Definition.Rules.FirstOrDefault(r => r.Component == component)
            ?? Definition.Rules.FirstOrDefault(r => C02AmrCanonical(r.Component) == C02AmrCanonical(component))) is { Kind: BozjaRuleKind.Aoe } rule
            ? Casts.Count(c => c.Rule == rule)
            : 0;

    private IEnumerable<BozjaActor> C02AmrLivingParty()
        => Party.Where(p => p.Slot is >= 0 and < 64)
            .OrderBy(p => p.Slot)
            .Select(p => Actors.GetValueOrDefault(p.EntityId))
            .Where(a => a is { Actor.Dead: false })
            .Cast<BozjaActor>();

    internal void ActivateC02AmrRule(string component)
    {
        var key = C02AmrCanonical(component);
        var rule = Definition.Rules.FirstOrDefault(r => r.Component == component)
            ?? Definition.Rules.FirstOrDefault(r => C02AmrCanonical(r.Component) == key);
        if (rule == null || c02AmrActiveRules.Contains(rule))
            return;
        c02AmrActiveRules.Add(rule);
        c02AmrCounts.Remove(key);

        ResetC02AmrRuleStateOnEnter(key);

        foreach (var actor in Actors.Values.OrderBy(a => a.BirthOrder))
        {
            if (actor.NativeNpc && !actor.Destroyed)
            {
                C02AmrCreated(actor, rule);
                if (actor.Cast != null)
                    StartC02Amr(actor, rule);
            }
            if (actor.ObservedTether.Id != 0)
                C02AmrTether(actor, actor.ObservedTether, false, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                C02AmrStatus(actor, status, true, rule);
        }
    }

    internal void DeactivateC02AmrRule(string component)
    {
        var key = C02AmrCanonical(component);
        var rule = Definition.Rules.FirstOrDefault(r => r.Component == component)
            ?? Definition.Rules.FirstOrDefault(r => C02AmrCanonical(r.Component) == key);
        if (rule == null)
            return;
        c02AmrActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ClearC02AmrRuleStateOnExit(key);
    }

    private void BeginC02Amr()
    {
        if (!IsC02Amr)
            return;
        c02AmrSampleRadius = Definition.SampleRadius;
        c02AmrActiveRules.Clear();
        c02AmrCounts.Clear();
        ResetC021ShishioState();
        ResetC022GoraiState();
        ResetC023MokoState();
        foreach (var actor in Actors.Values)
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ImmuneStatus(actor, status, true);
        ActivateC02AmrRule("ArenaChange");
        C02AmrTimeline = new(this);
        C02AmrTimeline.Begin();
    }

    private void ClearC02Amr()
    {
        if (!IsC02Amr)
            return;
        C02AmrTimeline?.Stop();
        C02AmrTimeline = null;
        c02AmrSampleRadius = Definition.SampleRadius;
        c02AmrActiveRules.Clear();
        c02AmrCounts.Clear();
        ResetC021ShishioState();
        ResetC022GoraiState();
        ResetC023MokoState();
    }

    private void ResetC02AmrRuleStateOnEnter(string component)
    {
        if (IsC02AmrShishio) OnEnterC021ShishioRule(component);
        else if (IsC02AmrGorai) OnEnterC022GoraiRule(component);
        else if (IsC02AmrMoko) OnEnterC023MokoRule(component);
    }

    private void ClearC02AmrRuleStateOnExit(string component)
    {
        if (IsC02AmrShishio) OnExitC021ShishioRule(component);
        else if (IsC02AmrGorai) OnExitC022GoraiRule(component);
        else if (IsC02AmrMoko) OnExitC023MokoRule(component);
    }

    private void C02AmrCreated(BozjaActor actor, BozjaRule? singleRule = null)
    {
        if (!IsC02Amr || !Active)
            return;
        if (IsC02AmrShishio) C021ShishioCreated(actor, singleRule);
        else if (IsC02AmrGorai) C022GoraiCreated(actor, singleRule);
    }

    private void C02AmrDestroyed(BozjaActor actor)
    {
        // All active enemies/objects in C02AMR clean up via events or OnExitRule
    }

    private void C02AmrStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule = null)
    {
        if (!IsC02Amr || !Active)
            return;
        if (IsC02AmrShishio) C021ShishioStatus(actor, status, gain, singleRule);
        else if (IsC02AmrGorai) C022GoraiStatus(actor, status, gain, singleRule);
        else if (IsC02AmrMoko) C023MokoStatus(actor, status, gain, singleRule);
    }

    private void C02AmrTether(BozjaActor source, (uint Id, ulong Target) tether, bool untether, BozjaRule? singleRule = null)
    {
        if (!IsC02Amr || !Active)
            return;
        if (IsC02AmrShishio) C021ShishioTether(source, tether, untether, singleRule);
        else if (IsC02AmrGorai) C022GoraiTether(source, tether, untether, singleRule);
        else if (IsC02AmrMoko) C023MokoTether(source, tether, untether, singleRule);
    }

    private void C02AmrIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsC02Amr || !Active)
            return;
        if (IsC02AmrGorai) C022GoraiIcon(actor, icon, target);
    }

    private void C02AmrPlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (!IsC02Amr || !Active)
            return;
        if (IsC02AmrMoko) C023MokoPlayActionTimeline(actor, id);
    }

    private void C02AmrMapEffect(byte index, uint state)
    {
        if (!IsC02Amr || !Active)
            return;
        if (IsC02AmrShishio) C021ShishioMapEffect(index, state);
        else if (IsC02AmrGorai) C022GoraiMapEffect(index, state);
        else if (IsC02AmrMoko) C023MokoMapEffect(index, state);
    }

    private bool StartC02Amr(BozjaActor actor, BozjaRule rule)
    {
        if (!IsC02Amr)
            return false;
        if (!rule.Actions.Contains(actor.Cast!.ActionId))
            return rule.Kind == BozjaRuleKind.Artillery;
        if (IsC02AmrShishio && StartC021Shishio(actor, rule)) return true;
        if (IsC02AmrGorai && StartC022Gorai(actor, rule)) return true;
        if (IsC02AmrMoko && StartC023Moko(actor, rule)) return true;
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

    private bool FinishC02Amr(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsC02Amr)
            return false;
        if (IsC02AmrShishio && FinishC021Shishio(actor, rule, spell)) return true;
        if (IsC02AmrGorai && FinishC022Gorai(actor, rule, spell)) return true;
        if (IsC02AmrMoko && FinishC023Moko(actor, rule, spell)) return true;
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

    private void C02AmrEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (!IsC02Amr || !Active)
            return;
        foreach (var rule in c02AmrActiveRules)
            if (rule.Kind == BozjaRuleKind.Aoe && rule.Actions.Contains(action))
            {
                var key = C02AmrCanonical(rule.Component);
                c02AmrCounts[key] = c02AmrCounts.GetValueOrDefault(key, 0) + 1;
            }
        if (IsC02AmrShishio) C021ShishioEffect(caster, action, mainTarget, targets);
        else if (IsC02AmrGorai) C022GoraiEffect(caster, action, mainTarget, targets);
        else if (IsC02AmrMoko) C023MokoEffect(caster, action, mainTarget, targets);
    }

    private void UpdateC02Amr()
    {
        if (!IsC02Amr || !Active)
            return;
        if (IsC02AmrShishio) UpdateC021Shishio();
        else if (IsC02AmrGorai) UpdateC022Gorai();
        else if (IsC02AmrMoko) UpdateC023Moko();
    }

    private IEnumerable<BozjaAoe> C02AmrVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsC02Amr || !Active)
            yield break;
        if (IsC02AmrShishio)
            foreach (var a in C021ShishioVisible(viewer, rule)) yield return a;
        else if (IsC02AmrGorai)
            foreach (var a in C022GoraiVisible(viewer, rule)) yield return a;
        else if (IsC02AmrMoko)
            foreach (var a in C023MokoVisible(viewer, rule)) yield return a;
    }

    private IEnumerable<BozjaHint> C02AmrHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC02Amr || !Active)
            yield break;
        if (IsC02AmrShishio)
            foreach (var h in C021ShishioHints(viewer, rule)) yield return h;
        else if (IsC02AmrGorai)
            foreach (var h in C022GoraiHints(viewer, rule)) yield return h;
        else if (IsC02AmrMoko)
            foreach (var h in C023MokoHints(viewer, rule)) yield return h;
    }

    private IEnumerable<string> C02AmrGlobalHints(BozjaRule rule)
    {
        if (!IsC02Amr || !Active)
            yield break;
        if (IsC02AmrShishio)
            foreach (var h in C021ShishioGlobalHints(rule)) yield return h;
        else if (IsC02AmrGorai)
            foreach (var h in C022GoraiGlobalHints(rule)) yield return h;
        else if (IsC02AmrMoko)
            foreach (var h in C023MokoGlobalHints(rule)) yield return h;
    }

    private IEnumerable<BozjaZone> C02AmrNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC02Amr || !Active)
            yield break;
        if (IsC02AmrShishio)
            foreach (var z in C021ShishioNavigation(viewer, rule)) yield return z;
        else if (IsC02AmrGorai)
            foreach (var z in C022GoraiNavigation(viewer, rule)) yield return z;
        else if (IsC02AmrMoko)
            foreach (var z in C023MokoNavigation(viewer, rule)) yield return z;
    }

    internal IEnumerable<BozjaDamage> C02AmrDamage(BozjaRule rule)
    {
        if (!IsC02Amr || !Active)
            yield break;
        if (IsC02AmrShishio)
            foreach (var d in C021ShishioDamage(rule)) yield return d;
        else if (IsC02AmrGorai)
            foreach (var d in C022GoraiDamage(rule)) yield return d;
        else if (IsC02AmrMoko)
            foreach (var d in C023MokoDamage(rule)) yield return d;
    }

    // Shared BossMod Components.UniformStackSpread helper supporting exact MaxStackSize
    private IEnumerable<BozjaHint> C02AmrStackSpreadHints(BozjaActor viewer,
        IReadOnlyList<BozjaActor> spreads, float spreadRadius,
        IReadOnlyList<BozjaActor> stacks, float stackRadius, int minStackSize, int maxStackSize)
    {
        var members = C02AmrLivingParty().ToArray();
        var spreadSq = spreadRadius * spreadRadius;
        foreach (var sp in spreads)
        {
            if (ReferenceEquals(sp, viewer))
            {
                var danger = members.Any(m => !ReferenceEquals(m, viewer)
                    && DistanceSquared(m.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position)) <= spreadSq);
                yield return new("Spread!", danger);
                break;
            }
        }
        if (stacks.Count > 0)
        {
            var stackSq = stackRadius * stackRadius;
            var viewerStack = stacks.FirstOrDefault(st => ReferenceEquals(st, viewer));
            if (viewerStack != null)
            {
                var tPos = DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position);
                var numStacked = 1;
                var overlap = false;
                foreach (var m in members)
                {
                    if (ReferenceEquals(m, viewer)) continue;
                    if (DistanceSquared(m.Actor.Position, tPos) <= stackSq)
                    {
                        ++numStacked;
                        if (stacks.Any(s => ReferenceEquals(s, m)))
                            overlap = true;
                    }
                }
                yield return new("Stack!", overlap || numStacked < minStackSize || numStacked > maxStackSize);
            }
            else
            {
                var participating = 0;
                var unsatisfied = 0;
                foreach (var st in stacks)
                {
                    var tPos = DungeonEncounter.QuantizedDungeonPosition(st.Actor.Position);
                    if (DistanceSquared(viewer.Actor.Position, tPos) <= stackSq)
                    {
                        ++participating;
                        continue;
                    }
                    var inside = 1 + members.Count(m => !ReferenceEquals(m, st)
                        && DistanceSquared(m.Actor.Position, tPos) <= stackSq);
                    if (inside < minStackSize)
                        ++unsatisfied;
                }
                if (participating > 1)
                    yield return new("Stack!", true);
                else if (participating == 1)
                    yield return new("Stack!", false);
                else if (unsatisfied > 0)
                    yield return new("Stack!", true);
            }
        }
        foreach (var sp in spreads)
        {
            if (!ReferenceEquals(sp, viewer)
                && DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(sp.Actor.Position)) <= spreadSq)
            {
                yield return new("GTFO from spreads!");
                yield break;
            }
        }
    }

    private IEnumerable<BozjaZone> C02AmrStackSpreadNavigation(BozjaActor viewer, string prefix, BozjaRule rule,
        IReadOnlyList<BozjaActor> spreads, float spreadRadius, DateTime spreadActivation,
        IReadOnlyList<BozjaActor> stacks, float stackRadius, int minStackSize, int maxStackSize, DateTime stackActivation)
    {
        var members = C02AmrLivingParty().ToArray();
        if (members.Length < 2)
            yield break;
        var spreadZone = new CircleTemplate(spreadRadius + 1f);
        foreach (var sp in spreads)
        {
            if (!ReferenceEquals(sp, viewer))
            {
                yield return new($"{prefix}/spread/{sp.BirthOrder}", rule.Component, spreadActivation,
                    spreadZone, DungeonEncounter.QuantizedDungeonPosition(sp.Actor.Position), 0f);
            }
            else
            {
                foreach (var m in members)
                {
                    if (spreads.Any(s => ReferenceEquals(s, m))) continue;
                    yield return new($"{prefix}/spread/own/{m.BirthOrder}", rule.Component, spreadActivation,
                        spreadZone, DungeonEncounter.QuantizedDungeonPosition(m.Actor.Position), 0f);
                }
            }
        }

        if (stacks.Count == 0)
            yield break;
        var isSpreadTarget = spreads.Any(s => ReferenceEquals(s, viewer));
        var isStackTarget = stacks.Any(s => ReferenceEquals(s, viewer));
        if (isStackTarget)
        {
            var buddies = members.Where(m => !ReferenceEquals(m, viewer)
                    && !spreads.Any(s => ReferenceEquals(s, m))
                    && !stacks.Any(s => ReferenceEquals(s, m)))
                .Select(m => m.Actor.Position).ToArray();
            if (buddies.Length > 0)
                yield return new($"{prefix}/stack/own", rule.Component, stackActivation,
                    null, default, 0f, buddies, JoinRadius: stackRadius * 0.5f);
        }
        var join = new List<Vector3>();
        foreach (var st in stacks)
        {
            if (ReferenceEquals(st, viewer))
                continue;
            var tPos = DungeonEncounter.QuantizedDungeonPosition(st.Actor.Position);
            var inside = DistanceSquared(viewer.Actor.Position, tPos) <= stackRadius * stackRadius;
            var totalInside = 1 + members.Count(m => !ReferenceEquals(m, st) && DistanceSquared(m.Actor.Position, tPos) <= stackRadius * stackRadius);
            if (!isSpreadTarget && (!inside && totalInside < maxStackSize || inside && totalInside <= maxStackSize))
            {
                join.Add(tPos);
                continue;
            }
            yield return new($"{prefix}/stack/avoid/{st.BirthOrder}", rule.Component, stackActivation,
                new CircleTemplate(isStackTarget ? stackRadius * 2f : stackRadius), tPos, 0f);
        }
        if (join.Count > 0)
            yield return new($"{prefix}/stack/join", rule.Component, stackActivation,
                null, default, 0f, [.. join], JoinRadius: stackRadius, Goal: join.Count > 1);
    }
}
