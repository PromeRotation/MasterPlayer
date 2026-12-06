using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsFtb1DemonTablet => Definition == ForkedBloodCatalog.Ftb1DemonTablet;
    internal bool IsFtb2DeadStars => Definition == ForkedBloodCatalog.Ftb2DeadStars;
    internal bool IsFtb3MarbleDragon => Definition == ForkedBloodCatalog.Ftb3MarbleDragon;
    internal bool IsFtb4Magitaur => Definition == ForkedBloodCatalog.Ftb4Magitaur;
    internal bool IsBa4ProtoOzma => Definition == ForkedBloodCatalog.Ba4ProtoOzma;
    internal bool IsForkedBlood => IsFtb1DemonTablet || IsFtb2DeadStars || IsFtb3MarbleDragon || IsFtb4Magitaur || IsBa4ProtoOzma;
    internal bool HasForkedBloodDrawing => IsForkedBlood && !Completed && Primary != null;

    internal BozjaDelubrumTimeline? ForkedBloodTimeline { get; private set; }
    private readonly List<BozjaRule> fbActiveRules = [];
    private readonly Dictionary<string, int> fbCounts = [];
    internal int ForkedBloodPhase { get; private set; }
    private float fbSampleRadius;

    private bool FbHas(string name) => fbActiveRules.Any(r => r.Component == name);
    private BozjaRule? FbRule(string name) => Definition.Rules.FirstOrDefault(r => r.Component == name);
    internal int FbCount(string name) => fbCounts.GetValueOrDefault(name, 0);
    private void IncFbCount(string name) => fbCounts[name] = fbCounts.GetValueOrDefault(name, 0) + 1;

    private DateTime FbCastFinish(BozjaActor actor, double extraDelay = 0d)
        => Activation(actor, extraDelay);

    private void BeginForkedBlood()
    {
        ClearForkedBloodStateOnly();
        ForkedBloodTimeline = new(this);
        ForkedBloodTimeline.Begin();
    }

    private void ClearForkedBlood()
    {
        ForkedBloodTimeline?.Stop();
        ForkedBloodTimeline = null;
        ClearForkedBloodStateOnly();
    }

    private void ClearForkedBloodStateOnly()
    {
        fbActiveRules.Clear();
        fbCounts.Clear();
        ForkedBloodPhase = 0;
        Arena = Definition.Arena;
        Center = Definition.Center;
        fbSampleRadius = Definition.SampleRadius;
        Casts.Clear();
        ResetAllStacks();
        ClearFtb1();
        ClearFtb2();
        ClearFtb3();
        ClearFtb4();
        ClearBa4();
    }

    private void TransitionForkedBloodPhase(int nextPhase)
    {
        ForkedBloodTimeline?.Stop();
        fbActiveRules.Clear();
        fbCounts.Clear();
        Casts.Clear();
        ResetAllStacks();
        ClearFtb1();
        ClearFtb2(phaseTransition: true);
        ClearFtb3();
        ClearFtb4();
        ClearBa4();
        if (nextPhase == 2 && IsFtb2DeadStars)
        {
            Arena = ForkedBloodCatalog.Ftb2DefaultArena;
            Center = ForkedBloodCatalog.Ftb2QuantizedCenter;
            fbSampleRadius = 30f;
        }
        ForkedBloodPhase = nextPhase;
        ForkedBloodTimeline = new(this);
        ForkedBloodTimeline.Begin();
    }

    internal void ActivateForkedBloodRule(string name)
    {
        DeactivateForkedBloodRule(name);
        var rule = FbRule(name);
        if (rule == null)
            return;
        ClearForkedBloodComponent(name);
        fbActiveRules.Add(rule);
        ReplayForkedBloodRule(rule);
    }

    internal void DeactivateForkedBloodRule(string name)
    {
        var rule = fbActiveRules.FirstOrDefault(r => r.Component == name);
        if (rule == null)
            return;
        fbActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ResetStacks(rule);
        fbCounts.Remove(name);
        ClearForkedBloodComponent(name);
    }

    private void ClearForkedBloodComponent(string name)
    {
        if (IsFtb1DemonTablet) ClearFtb1Rule(name);
        else if (IsFtb2DeadStars) ClearFtb2Rule(name);
        else if (IsFtb3MarbleDragon) ClearFtb3Rule(name);
        else if (IsFtb4Magitaur) ClearFtb4Rule(name);
        else if (IsBa4ProtoOzma) ClearBa4Rule(name);
    }

    private void ReplayForkedBloodRule(BozjaRule rule)
    {
        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null && rule.Actions.Contains(actor.Cast.ActionId))
                Start(actor, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ObserveForkedBloodStatus(actor, status, true, rule);
            if (actor.ObservedTether.Target != 0)
                ObserveForkedBloodTether(actor, actor.ObservedTether, false, rule);
        }
        if (IsFtb1DemonTablet) ReplayFtb1Rule(rule);
        else if (IsFtb2DeadStars) ReplayFtb2Rule(rule);
        else if (IsFtb3MarbleDragon) ReplayFtb3Rule(rule);
        else if (IsFtb4Magitaur) ReplayFtb4Rule(rule);
        else if (IsBa4ProtoOzma) ReplayBa4Rule(rule);
    }

    private void UpdateForkedBlood()
    {
        if (!IsForkedBlood)
            return;
        if (IsFtb2DeadStars)
        {
            UpdateFtb2();
            if (ForkedBloodPhase == 2 && (ftb2DeathWall == null || ftb2DeathWall.Destroyed))
            {
                Active = false;
                Completed = true;
                ClearForkedBlood();
                return;
            }
        }
        else
        {
            if (Primary == null || Primary.Destroyed || Primary.Actor.Dead)
            {
                Active = false;
                Completed = true;
                ClearForkedBlood();
                return;
            }
            if (IsFtb1DemonTablet) UpdateFtb1();
            else if (IsFtb3MarbleDragon) UpdateFtb3();
            else if (IsFtb4Magitaur) UpdateFtb4();
            else if (IsBa4ProtoOzma) UpdateBa4();
        }
        if (Active)
            ForkedBloodTimeline?.Update();
    }

    private void ForkedBloodActorCreated(BozjaActor actor)
    {
        if (!Active || !IsForkedBlood)
            return;
        if (IsFtb1DemonTablet) Ftb1ActorCreated(actor);
        else if (IsFtb2DeadStars) Ftb2ActorCreated(actor);
        else if (IsFtb3MarbleDragon) Ftb3ActorCreated(actor);
        else if (IsFtb4Magitaur) Ftb4ActorCreated(actor);
    }

    private void ForkedBloodActorDeath(BozjaActor actor)
    {
        if (!Active || !IsForkedBlood)
            return;
        if (IsFtb2DeadStars) Ftb2ActorDeath(actor);
    }

    private void ForkedBloodActorDestroyed(BozjaActor actor)
    {
        if (!Active || !IsForkedBlood)
            return;
        if (IsFtb1DemonTablet) Ftb1ActorDestroyed(actor);
        else if (IsFtb2DeadStars) Ftb2ActorDestroyed(actor);
        else if (IsFtb3MarbleDragon) Ftb3ActorDestroyed(actor);
        else if (IsFtb4Magitaur) Ftb4ActorDestroyed(actor);
    }

    private void ForkedBloodPlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (!Active || !IsForkedBlood)
            return;
        if (IsFtb4Magitaur) Ftb4PlayActionTimeline(actor, id);
    }

    private void ForkedBloodMapEffect(byte index, uint state)
    {
        if (!Active || !IsForkedBlood)
            return;
        if (IsFtb1DemonTablet) Ftb1MapEffect(index, state);
    }

    internal void ForkedBloodNpcYell(ulong source, ushort id)
    {
        if (!Active || !IsForkedBlood)
            return;
        if (IsFtb2DeadStars) Ftb2NpcYell(source, id);
    }

    private void ObserveForkedBloodStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!Active || !IsForkedBlood)
            return;
        if (IsFtb1DemonTablet) Ftb1Status(actor, status, gain, onlyRule);
        else if (IsFtb2DeadStars) Ftb2Status(actor, status, gain, onlyRule);
        else if (IsFtb3MarbleDragon) Ftb3Status(actor, status, gain, onlyRule);
        else if (IsFtb4Magitaur) Ftb4Status(actor, status, gain, onlyRule);
        else if (IsBa4ProtoOzma) Ba4Status(actor, status, gain, onlyRule);
    }

    private void ObserveForkedBloodTether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule = null)
    {
        if (!Active || !IsForkedBlood)
            return;
        if (IsFtb2DeadStars) Ftb2Tether(source, tether, cancel, onlyRule);
    }

    private void ForkedBloodIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!Active || !IsForkedBlood)
            return;
        if (IsFtb2DeadStars) Ftb2Icon(actor, icon);
        else if (IsBa4ProtoOzma) Ba4Icon(actor, icon);
    }

    private bool ForkedBloodStartCast(BozjaActor actor, BozjaRule rule)
    {
        if (!IsForkedBlood || !fbActiveRules.Contains(rule))
            return IsForkedBlood;
        var spell = actor.Cast!;
        if (rule.Kind == BozjaRuleKind.Aoe && !(IsFtb2DeadStars && rule.Component == "SixHandedFistfightArenaChange")
            && !(IsFtb3MarbleDragon && rule.Component is "ImitationIcicle" or "FrigidDive"))
            return false;
        if (rule.Kind is BozjaRuleKind.CastCounter or BozjaRuleKind.Tankbuster or BozjaRuleKind.CastHint)
            return false;
        if (IsFtb1DemonTablet) return StartFtb1(actor, rule, spell);
        if (IsFtb2DeadStars) return StartFtb2(actor, rule, spell);
        if (IsFtb3MarbleDragon) return StartFtb3(actor, rule, spell);
        if (IsFtb4Magitaur) return StartFtb4(actor, rule, spell);
        if (IsBa4ProtoOzma) return StartBa4(actor, rule, spell);
        return true;
    }

    private bool ForkedBloodFinishCast(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsForkedBlood || !fbActiveRules.Contains(rule))
            return IsForkedBlood;
        if (rule.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.CastCounter or BozjaRuleKind.Tankbuster or BozjaRuleKind.CastHint)
        {
            if (IsFtb2DeadStars && rule.Component == "SixHandedFistfightArenaChange")
                return FinishFtb2(actor, rule, spell);
            if (IsFtb3MarbleDragon && rule.Component == "FrigidDive")
                return FinishFtb3(actor, rule, spell);
            return false;
        }
        if (IsFtb1DemonTablet) return FinishFtb1(actor, rule, spell);
        if (IsFtb2DeadStars) return FinishFtb2(actor, rule, spell);
        if (IsFtb3MarbleDragon) return FinishFtb3(actor, rule, spell);
        if (IsFtb4Magitaur) return FinishFtb4(actor, rule, spell);
        if (IsBa4ProtoOzma) return FinishBa4(actor, rule, spell);
        return true;
    }

    private bool ForkedBloodEffect(BozjaActor caster, uint action, ulong target, Vector3 position, ReadOnlySpan<ulong> targets)
    {
        if (!Active || !IsForkedBlood)
            return false;
        foreach (var r in ActiveRules)
            if (r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.CastCounter or BozjaRuleKind.Tankbuster or BozjaRuleKind.CastHint
                && fbActiveRules.Contains(r) && r.Actions.Contains(action))
                IncFbCount(r.Component);
        if (IsFtb1DemonTablet) Ftb1Effect(caster, action, target, position, targets);
        else if (IsFtb2DeadStars) Ftb2Effect(caster, action, target, position, targets);
        else if (IsFtb3MarbleDragon) Ftb3Effect(caster, action, target, position, targets);
        else if (IsFtb4Magitaur) Ftb4Effect(caster, action);
        else if (IsBa4ProtoOzma) Ba4Effect(caster, action, target);
        return false;
    }

    private IEnumerable<BozjaAoe> ForkedBloodVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!Active || !IsForkedBlood || !fbActiveRules.Contains(rule) || viewer == null)
            yield break;
        var p2 = IsFtb1DemonTablet ? Ftb1Visible(viewer, rule)
            : IsFtb2DeadStars ? Ftb2Visible(viewer, rule)
            : IsFtb3MarbleDragon ? Ftb3Visible(viewer, rule)
            : IsFtb4Magitaur ? Ftb4Visible(viewer, rule)
            : Ba4Visible(viewer, rule);
        foreach (var a in p2) yield return a;
    }

    private IEnumerable<BozjaHint> ForkedBloodHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsForkedBlood || !fbActiveRules.Contains(rule))
            return [];
        if (IsFtb1DemonTablet) return Ftb1Hints(viewer, rule);
        if (IsFtb2DeadStars) return Ftb2Hints(viewer, rule);
        if (IsFtb3MarbleDragon) return Ftb3Hints(viewer, rule);
        if (IsFtb4Magitaur) return Ftb4Hints(viewer, rule);
        return Ba4Hints(viewer, rule);
    }

    private IEnumerable<string> ForkedBloodGlobalHints(BozjaRule rule)
    {
        if (!Active || !IsForkedBlood || !fbActiveRules.Contains(rule))
            return [];
        if (IsFtb1DemonTablet) return Ftb1GlobalHints(rule);
        if (IsFtb2DeadStars) return Ftb2GlobalHints(rule);
        if (IsFtb3MarbleDragon) return Ftb3GlobalHints(rule);
        if (IsFtb4Magitaur) return Ftb4GlobalHints(rule);
        return [];
    }

    private IEnumerable<BozjaZone> ForkedBloodNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsForkedBlood || !fbActiveRules.Contains(rule))
            yield break;
        var p2 = IsFtb1DemonTablet ? Ftb1Navigation(viewer, rule)
            : IsFtb2DeadStars ? Ftb2Navigation(viewer, rule)
            : IsFtb3MarbleDragon ? Ftb3Navigation(viewer, rule)
            : IsFtb4Magitaur ? Ftb4Navigation(viewer, rule)
            : Ba4Navigation(viewer, rule);
        foreach (var z in p2) yield return z;
    }

    private IEnumerable<BozjaDamage> ForkedBloodDamage(BozjaRule rule)
    {
        if (!Active || !IsForkedBlood || !fbActiveRules.Contains(rule))
            return [];
        if (IsFtb1DemonTablet) return Ftb1Damage(rule);
        if (IsFtb2DeadStars) return Ftb2Damage(rule);
        if (IsFtb3MarbleDragon) return Ftb3Damage(rule);
        if (IsFtb4Magitaur) return Ftb4Damage(rule);
        return Ba4Damage(rule);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> ForkedBloodMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsForkedBlood || !fbActiveRules.Contains(rule))
            return [];
        if (IsFtb1DemonTablet) return Ftb1Movements(viewer, rule);
        if (IsFtb2DeadStars) return Ftb2Movements(viewer, rule);
        if (IsBa4ProtoOzma) return Ba4Movements(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> ForkedBloodForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsForkedBlood || !fbActiveRules.Contains(rule))
            return [];
        if (IsFtb1DemonTablet) return Ftb1ForegroundOutlines(viewer, rule);
        if (IsFtb2DeadStars) return Ftb2ForegroundOutlines(viewer, rule);
        if (IsFtb3MarbleDragon) return Ftb3ForegroundOutlines(viewer, rule);
        if (IsFtb4Magitaur) return Ftb4ForegroundOutlines(viewer, rule);
        return Ba4ForegroundOutlines(viewer, rule);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe)> ForkedBloodForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsForkedBlood || !fbActiveRules.Contains(rule))
            return [];
        if (IsFtb2DeadStars) return Ftb2ForegroundLines(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> ForkedBloodImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsForkedBlood || !fbActiveRules.Contains(rule))
            return [];
        if (IsFtb2DeadStars) return Ftb2ImportantPlayers(viewer, rule);
        if (IsFtb3MarbleDragon) return Ftb3ImportantPlayers(viewer, rule);
        if (IsFtb4Magitaur) return Ftb4ImportantPlayers(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> ForkedBloodDrawEnemies()
    {
        if (!Active || !IsForkedBlood)
            return [];
        if (IsFtb1DemonTablet) return Ftb1DrawEnemies();
        if (IsFtb2DeadStars) return Ftb2DrawEnemies();
        if (IsFtb3MarbleDragon) return Ftb3DrawEnemies();
        if (IsFtb4Magitaur) return Ftb4DrawEnemies();
        return Ba4DrawEnemies();
    }

    internal int? ForkedBloodTargetPriority(BozjaActor viewer, ReplayActorState actor)
    {
        if (!Active || !IsForkedBlood)
            return null;
        if (IsFtb1DemonTablet) return Ftb1TargetPriority(actor);
        if (IsFtb2DeadStars) return Ftb2TargetPriority(viewer, actor);
        if (IsFtb3MarbleDragon) return Ftb3TargetPriority(actor);
        if (IsFtb4Magitaur) return Ftb4TargetPriority(actor);
        return Ba4TargetPriority(actor);
    }

    internal IEnumerable<BozjaActor> ForkedBloodDispelTargets()
    {
        if (!Active || !IsForkedBlood)
            return [];
        if (IsFtb1DemonTablet && FbHas("DarkDefenses"))
            return ftb1DispelTargets.Where(t => !t.Destroyed && !t.Actor.Dead);
        if (IsFtb3MarbleDragon && FbHas("VulnerabilityDown"))
            return ftb3DispelTargets.Where(t => !t.Destroyed && !t.Actor.Dead);
        return [];
    }

    // ---- Shared Forked Blood Helpers (OpenWorldTowers, LineStack, RaidwideDelay, Dispel) ----

    internal sealed record FtbOpenWorldTower(
        Vector3 Position,
        float Radius,
        int MinSoakers,
        int MaxSoakers,
        HashSet<ulong>? AllowedSoakerIds,
        DateTime Activation);

    private HashSet<ulong> FtbAllOpenWorldSoakerIds()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0u).Select(a => a.Actor.Id).ToHashSet();

    private HashSet<ulong> FtbTankOpenWorldSoakerIds()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0u && EwExTank(a)).Select(a => a.Actor.Id).ToHashSet();

    private static bool FtbTowerAllows(FtbOpenWorldTower tower, BozjaActor actor)
        => tower.AllowedSoakerIds == null || tower.AllowedSoakerIds.Contains(actor.Actor.Id);

    private int FtbTowerNumInside(FtbOpenWorldTower tower)
    {
        var count = 0;
        foreach (var a in Actors.Values)
            if (!a.Destroyed && a.Actor.Oid == 0u && !a.Actor.Dead && FtbTowerAllows(tower, a)
                && SbExInCircle(a.Actor.Position, tower.Position, tower.Radius))
                ++count;
        return count;
    }

    private (bool Insufficient, bool TooMany) FtbTowerSoakState(FtbOpenWorldTower tower)
    {
        var inside = FtbTowerNumInside(tower);
        return (inside < tower.MinSoakers, inside > tower.MaxSoakers);
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> FtbOpenWorldTowerOutlines(
        BozjaActor viewer, BozjaRule rule, IEnumerable<FtbOpenWorldTower> towers)
    {
        var template = new CircleTemplate(4f);
        foreach (var t in towers)
        {
            var shape = MathF.Abs(t.Radius - 4f) < 0.01f ? template : new CircleTemplate(t.Radius);
            var safe = FtbTowerAllows(t, viewer) && !FtbTowerSoakState(t).TooMany;
            yield return (SbExMakeCast(rule, Primary!, shape, t.Position, 0f, t.Activation), safe);
        }
    }

    private IEnumerable<BozjaHint> FtbOpenWorldTowerHints(BozjaActor viewer, IEnumerable<FtbOpenWorldTower> towers)
    {
        var gtfo = false;
        var soak = false;
        foreach (var t in towers)
        {
            var inside = SbExInCircle(viewer.Actor.Position, t.Position, t.Radius);
            var (insufficient, tooMany) = FtbTowerSoakState(t);
            if (inside && (!FtbTowerAllows(t, viewer) || tooMany)) gtfo = true;
            else if (!inside && FtbTowerAllows(t, viewer) && insufficient) soak = true;
        }
        if (gtfo) yield return new("GTFO from tower!", true);
        else if (soak) yield return new("Soak the tower!", true);
    }

    private IEnumerable<BozjaZone> FtbOpenWorldTowerNavigation(
        BozjaActor viewer, BozjaRule rule, IEnumerable<FtbOpenWorldTower> towers, string keyPrefix, bool prioritizeInsufficient = false)
    {
        var list = towers.ToArray();
        if (list.Length == 0) yield break;
        var isInsideValid = false;
        for (var i = 0; i < list.Length; ++i)
        {
            var t = list[i];
            if (!FtbTowerAllows(t, viewer) || FtbTowerSoakState(t).TooMany)
            {
                yield return new($"{keyPrefix}/avoid/{i}", rule.Component, t.Activation,
                    new CircleTemplate(t.Radius), t.Position, 0f);
                continue;
            }
            if (SbExInCircle(viewer.Actor.Position, t.Position, t.Radius))
            {
                isInsideValid = true;
                break;
            }
        }
        var candidates = new List<ISbExDistanceTemplate>();
        var anyInsufficient = false;
        for (var i = 0; i < list.Length; ++i)
        {
            var t = list[i];
            var allowed = FtbTowerAllows(t, viewer);
            var (insufficient, tooMany) = FtbTowerSoakState(t);
            if (!allowed || tooMany || (isInsideValid && !SbExInCircle(viewer.Actor.Position, t.Position, t.Radius)))
                continue;
            if (!insufficient && (!prioritizeInsufficient || anyInsufficient))
                continue;
            if (insufficient && prioritizeInsufficient)
            {
                if (!anyInsufficient) candidates.Clear();
                anyInsufficient = true;
            }
            candidates.Add(new SbExInvertedCircleSdfTemplate(t.Position, t.Radius));
        }
        if (candidates.Count > 0)
            yield return new($"{keyPrefix}/join", rule.Component, list[0].Activation,
                candidates.Count == 1 ? (GeometryTemplate)candidates[0] : new EwExOutsideOfUnionSdfTemplate([.. candidates]),
                list[0].Position, 0f);
    }

    private IEnumerable<BozjaDamage> FtbOpenWorldTowerDamage(IReadOnlyList<FtbOpenWorldTower> towers)
    {
        if (towers.Count == 0) yield break;
        ulong mask = 0;
        var viewerId = UsesManagerParty0 ? Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? 0 : SourcePlayerId;
        var viewer = Actors.GetValueOrDefault(viewerId);
        foreach (var (slot, a) in SbExLivingParty())
        {
            if (slot >= 64) continue;
            for (var i = 0; i < towers.Count; ++i)
            {
                var t = towers[i];
                if ((viewer == null || FtbTowerAllows(t, viewer)) && SbExInCircle(a.Actor.Position, t.Position, t.Radius))
                {
                    mask |= 1UL << slot;
                    break;
                }
            }
        }
        yield return new(mask, towers[0].Activation, "Raidwide");
    }

    internal sealed class FtbLineStackState(uint markerId, uint stackActionId, double delay, float length, float halfWidth, int minSize, int maxSize, int maxCasts, bool markerIsFinalTarget = true, bool enableHints = true)
    {
        internal readonly uint MarkerId = markerId;
        internal readonly uint StackActionId = stackActionId;
        internal readonly double Delay = delay;
        internal readonly float Length = length;
        internal readonly float HalfWidth = halfWidth;
        internal readonly int MinSize = minSize;
        internal readonly int MaxSize = maxSize;
        internal readonly int MaxCasts = maxCasts;
        internal readonly bool MarkerIsFinalTarget = markerIsFinalTarget;
        internal readonly bool EnableHints = enableHints;
        internal readonly List<(EwExBait Bait, int Remaining)> Baits = [];
        internal int CastCounter;
        internal int NumCasts;
        internal void Clear() { Baits.Clear(); CastCounter = 0; NumCasts = 0; }
    }

    private void FtbLineStackEffect(BozjaActor caster, uint action, ulong mainTarget, FtbLineStackState state)
    {
        if (action == state.MarkerId && Actors.GetValueOrDefault(mainTarget) is { } target)
        {
            state.Baits.Add((new(caster, target, RayRectangleTemplate.Symmetric(state.HalfWidth * 2f, state.Length),
                Now.AddSeconds(state.Delay)), state.MaxCasts));
        }
        else if (action == state.StackActionId)
        {
            if (state.MarkerIsFinalTarget)
            {
                if (state.Baits.Count == 1 && state.Baits[0].Bait.Target.Actor.Id != mainTarget
                    && Actors.GetValueOrDefault(mainTarget) is { } alt)
                {
                    state.Baits[0] = (state.Baits[0].Bait with { Target = alt }, state.Baits[0].Remaining);
                }
                for (var i = 0; i < state.Baits.Count; ++i)
                {
                    var (b, rem) = state.Baits[i];
                    if (b.Target.Actor.Id == mainTarget)
                    {
                        if (--rem == 0)
                        {
                            state.Baits.RemoveAt(i);
                            ++state.NumCasts;
                        }
                        else
                        {
                            state.Baits[i] = (b, rem);
                        }
                        return;
                    }
                }
            }
            else if (++state.CastCounter >= state.MaxCasts && state.Baits.Count != 0)
            {
                state.Baits.RemoveAt(0);
                state.CastCounter -= state.MaxCasts;
                ++state.NumCasts;
            }
        }
    }

    private static float FtbLineStackAngle(EwExBait b)
        => SbExAngleFromDirection(b.Target.Actor.Position.X - b.Source.Actor.Position.X, b.Target.Actor.Position.Z - b.Source.Actor.Position.Z);

    private IEnumerable<BozjaAoe> FtbLineStackVisible(BozjaActor? viewer, BozjaRule rule, FtbLineStackState state)
    {
        if (viewer == null || state.Baits.Count == 0) yield break;
        var isTarget = state.Baits.Any(x => ReferenceEquals(x.Bait.Target, viewer));
        foreach (var (b, _) in state.Baits)
        {
            if (b.Source.Actor.Dead) continue;
            var ang = FtbLineStackAngle(b);
            var origin = b.Source.Actor.Position with { Y = 0f };
            var safe = isTarget ? ReferenceEquals(b.Target, viewer) : !ReferenceEquals(b.Target, viewer);
            yield return new(SbExMakeCast(rule, b.Source, b.Shape, origin, ang, b.Activation), false, SafeColor: safe);
        }
    }

    private IEnumerable<BozjaHint> FtbLineStackHints(BozjaActor viewer, FtbLineStackState state)
    {
        if (!state.EnableHints || state.Baits.Count == 0) yield break;
        var isTarget = false;
        var isInShape = false;
        var isInExtraWhileTarget = false;
        foreach (var (b, _) in state.Baits)
        {
            if (ReferenceEquals(b.Target, viewer)) { isTarget = true; continue; }
            var ang = FtbLineStackAngle(b);
            var (sin, cos) = EwExDir(ang);
            if (SbExRectCheck(viewer.Actor.Position, b.Source.Actor.Position, sin, cos, state.Length, 0f, state.HalfWidth))
                isInShape = true;
        }
        if (isTarget)
        {
            foreach (var (b, _) in state.Baits)
            {
                if (ReferenceEquals(b.Target, viewer)) continue;
                var ang = FtbLineStackAngle(b);
                var (sin, cos) = EwExDir(ang);
                if (SbExRectCheck(viewer.Actor.Position, b.Source.Actor.Position, sin, cos, state.Length, 0f, state.HalfWidth))
                {
                    isInExtraWhileTarget = true;
                    break;
                }
            }
        }
        if (!isTarget && !isInShape) yield return new("Stack!", true);
        else yield return new("Stack!", false);
        if (isTarget && isInExtraWhileTarget) yield return new("GTFO from other stacks!", true);
    }

    private IEnumerable<BozjaZone> FtbLineStackNavigation(BozjaActor viewer, BozjaRule rule, FtbLineStackState state)
    {
        if (state.Baits.Count == 0) yield break;
        var isTarget = state.Baits.Any(x => ReferenceEquals(x.Bait.Target, viewer));
        var join = new List<ISbExDistanceTemplate>();
        for (var i = 0; i < state.Baits.Count; ++i)
        {
            var b = state.Baits[i].Bait;
            var origin = b.Source.Actor.Position with { Y = 0f };
            var ang = FtbLineStackAngle(b);
            var (sin, cos) = EwExDir(ang);
            if (isTarget)
            {
                if (!ReferenceEquals(b.Target, viewer))
                {
                    yield return new($"fb/{rule.Component}/avoid/{i}", rule.Component, b.Activation,
                        RayRectangleTemplate.Symmetric(state.HalfWidth * 4f, state.Length), origin, ang);
                }
                else
                {
                    var buddies = new List<ISbExDistanceTemplate>();
                    foreach (var (_, p) in SbExLivingParty())
                    {
                        if (ReferenceEquals(p, b.Target)) continue;
                        var hasBait = false;
                        for (var l = 0; l < state.Baits.Count; ++l)
                        {
                            if (ReferenceEquals(state.Baits[l].Bait.Target, p))
                            {
                                hasBait = true;
                                break;
                            }
                        }
                        if (!hasBait)
                            buddies.Add(new SbExInvertedCircleSdfTemplate(p.Actor.Position, 2f));
                    }
                    if (buddies.Count != 0)
                        yield return new($"fb/{rule.Component}/buddy/{i}", rule.Component, b.Activation,
                            new FtbIntersectionSdfTemplate([.. buddies]), Center, 0f);
                }
            }
            else
            {
                join.Add(new SbExInvertedRectSdfTemplate(origin, sin, cos, state.Length, 0f, state.HalfWidth));
            }
        }
        if (join.Count == 1)
            yield return new($"fb/{rule.Component}/join", rule.Component, state.Baits[0].Bait.Activation, (GeometryTemplate)join[0], state.Baits[0].Bait.Source.Actor.Position with { Y = 0f }, 0f);
        else if (join.Count > 1)
            yield return new($"fb/{rule.Component}/join", rule.Component, state.Baits[0].Bait.Activation, new EwExOutsideOfUnionSdfTemplate([.. join]), state.Baits[0].Bait.Source.Actor.Position with { Y = 0f }, 0f);
    }

    private IEnumerable<BozjaDamage> FtbLineStackDamage(FtbLineStackState state)
    {
        if (state.Baits.Count == 0) yield break;
        var first = DateTime.MaxValue;
        foreach (var (b, _) in state.Baits)
            if (b.Activation < first) first = b.Activation;
        yield return new(0xFFFFFFFFFFFFFFFFUL, first, "Shared");
    }

    private void FtbRaidwideEffect(ref DateTime activation, ref int numCasts, uint aid, uint targetAid)
    {
        if (aid == targetAid)
        {
            ++numCasts;
            activation = default;
        }
    }
}
