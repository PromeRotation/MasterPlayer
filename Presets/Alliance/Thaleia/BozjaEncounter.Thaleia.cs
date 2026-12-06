using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsLlymlaen => Definition == ThaleiaCatalog.Llymlaen;
    internal bool IsOschon => Definition == ThaleiaCatalog.Oschon;
    internal bool IsEulogia => Definition == ThaleiaCatalog.Eulogia;
    internal bool IsRedGirl => Definition == RedGirlCatalog.Definition;
    internal bool IsAllianceFinish => IsLlymlaen || IsOschon || IsEulogia || IsRedGirl;
    internal bool HasAllianceFinishDrawing => IsAllianceFinish && !Completed && Primary != null;

    internal BozjaDelubrumTimeline? AllianceFinishTimeline { get; private set; }
    private readonly List<BozjaRule> allianceFinishActiveRules = [];
    private readonly Dictionary<string, int> allianceFinishCounts = [];
    internal int AllianceFinishPhase { get; private set; }
    private IGeometryShape? allianceFinishArenaShape;
    private ClipperPolygon? allianceFinishArenaPoly;
    private Vector3 allianceFinishArenaPolyCenter;
    private float allianceFinishSampleRadius;

    private bool AllianceFinishIsActive(string name) => allianceFinishActiveRules.Any(r => r.Component == name);
    internal bool AllianceFinishHas(string name) => AllianceFinishIsActive(name);
    internal int AllianceFinishCount(string name) => allianceFinishCounts.GetValueOrDefault(name, 0);
    private void IncAllianceFinishCount(string name) => allianceFinishCounts[name] = allianceFinishCounts.GetValueOrDefault(name, 0) + 1;
    private void ResetAllStacks() => finishedStacks.Clear();

    private void BeginAllianceFinish()
    {
        ClearAllianceFinishStateOnly();
        AllianceFinishTimeline = new(this);
        if (IsEulogia)
            ActivateAllianceFinishRule("ArenaChanges");
        AllianceFinishTimeline.Begin();
    }

    internal void ActivateAllianceFinishRule(string name)
    {
        DeactivateAllianceFinishRule(name);
        var rule = Definition.Rules.FirstOrDefault(r => r.Component == name);
        if (rule == null)
            return;
        ClearAllianceFinishComponent(name);
        allianceFinishActiveRules.Add(rule);
        ReplayAllianceFinishRule(rule);
    }

    internal void DeactivateAllianceFinishRule(string name)
    {
        var rule = allianceFinishActiveRules.FirstOrDefault(r => r.Component == name);
        if (rule == null)
            return;
        allianceFinishActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ResetStacks(rule);
        allianceFinishCounts.Remove(name);
        ClearAllianceFinishComponent(name);
    }

    private void ClearAllianceFinishComponent(string name)
    {
        if (IsLlymlaen) ClearLlymlaenRule(name);
        else if (IsOschon) ClearOschonRule(name);
        else if (IsEulogia) ClearEulogiaRule(name);
        else if (IsRedGirl) ClearRedGirlRule(name);
    }

    private void ReplayAllianceFinishRule(BozjaRule rule)
    {
        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null && rule.Actions.Contains(actor.Cast.ActionId))
                Start(actor, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ObserveAllianceFinishStatus(actor, status, true, rule);
            if (actor.ObservedTether.Target != 0)
                ObserveAllianceFinishTether(actor, actor.ObservedTether, false, rule);
        }
        if (IsRedGirl && rule.Component == "IntermissionArena")
            RebuildRedGirlIntermissionWallsFromActors();
    }

    private void ClearAllianceFinish()
    {
        AllianceFinishTimeline?.Stop();
        AllianceFinishTimeline = null;
        ClearAllianceFinishStateOnly();
    }

    private void ClearAllianceFinishStateOnly()
    {
        allianceFinishActiveRules.Clear();
        allianceFinishCounts.Clear();
        Casts.Clear();
        ResetAllStacks();
        AllianceFinishPhase = 0;
        allianceFinishArenaShape = null;
        allianceFinishArenaPoly = null;
        allianceFinishArenaPolyCenter = default;
        allianceFinishSampleRadius = 0f;
        Arena = Definition.Arena;
        Center = Definition.Center;
        ClearLlymlaen();
        ClearOschon();
        ClearEulogia();
        ClearRedGirl();
    }

    private void UpdateAllianceFinish()
    {
        if (!IsAllianceFinish || !Active)
            return;
        if (IsLlymlaen)
        {
            UpdateLlymlaen();
            if (!wipeInProgress && Primary is { } p && PrimaryPhaseComplete(p))
            {
                Active = false;
                Completed = true;
                AllianceFinishTimeline?.Stop();
                Casts.Clear();
            }
        }
        else if (IsOschon) UpdateOschon();
        else if (IsEulogia)
        {
            UpdateEulogia();
            if (!wipeInProgress && Primary is { } p && PrimaryPhaseComplete(p))
            {
                Active = false;
                Completed = true;
                AllianceFinishTimeline?.Stop();
                Casts.Clear();
            }
        }
        else if (IsRedGirl) UpdateRedGirl();
        AllianceFinishTimeline?.Update();
    }

    private static bool TryKnockbackAway(Vector3 from, Vector3 origin, float distance, out Vector3 to)
    {
        var dx = from.X - origin.X;
        var dz = from.Z - origin.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        if (len > 0f)
        {
            var inv = 1f / len;
            to = new(from.X + distance * (dx * inv), from.Y, from.Z + distance * (dz * inv));
            return true;
        }
        to = default;
        return false;
    }

    private void ObserveAllianceFinishStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!IsAllianceFinish || !Active)
            return;
        if (IsLlymlaen) LlymlaenStatus(actor, status, gain, onlyRule);
        else if (IsOschon) OschonStatus(actor, status, gain, onlyRule);
        else if (IsEulogia) EulogiaStatus(actor, status, gain, onlyRule);
        else if (IsRedGirl) RedGirlStatus(actor, status, gain, onlyRule);
    }

    private void ObserveAllianceFinishTether(BozjaActor actor, (uint Id, ulong TargetId) tether, bool untether, BozjaRule? onlyRule = null)
    {
        if (!IsAllianceFinish || !Active)
            return;
        if (IsEulogia) EulogiaTether(actor, tether, untether, onlyRule);
        else if (IsRedGirl) RedGirlTether(actor, tether, untether, onlyRule);
    }

    private void AllianceFinishIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsAllianceFinish || !Active)
            return;
        if (IsLlymlaen) LlymlaenIcon(actor, icon, target);
        else if (IsOschon) OschonIcon(actor, icon, target);
        else if (IsEulogia) EulogiaIcon(actor, icon, target);
        else if (IsRedGirl) RedGirlIcon(actor, icon, target);
    }

    private void AllianceFinishMapEffect(byte index, uint state)
    {
        if (!IsAllianceFinish || !Active)
            return;
        if (IsLlymlaen) LlymlaenMapEffect(index, state);
        else if (IsEulogia) EulogiaMapEffect(index, state);
        else if (IsRedGirl) RedGirlMapEffect(index, state);
    }

    private void AllianceFinishActorRenderFlags(BozjaActor actor)
    {
        if (!IsAllianceFinish || !Active)
            return;
        if (IsRedGirl) RedGirlActorRenderFlags(actor);
    }

    private void AllianceFinishActorCreated(BozjaActor actor)
    {
        if (!IsAllianceFinish || !Active)
            return;
        if (IsEulogia) EulogiaActorCreated(actor);
        else if (IsRedGirl) RedGirlActorCreated(actor);
    }

    private void AllianceFinishActorDeath(BozjaActor actor)
    {
        if (!IsAllianceFinish || !Active)
            return;
        if (IsRedGirl) RedGirlActorDeath(actor);
    }

    private bool StartAllianceFinish(BozjaActor actor, BozjaRule rule)
    {
        if (!IsAllianceFinish)
            return false;
        if (IsLlymlaen) return StartLlymlaenRule(actor, rule);
        if (IsOschon) return StartOschonRule(actor, rule);
        if (IsEulogia) return StartEulogiaRule(actor, rule);
        return StartRedGirlRule(actor, rule);
    }

    private bool FinishAllianceFinish(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsAllianceFinish)
            return false;
        if (IsLlymlaen) return FinishLlymlaenRule(actor, rule, spell);
        if (IsOschon) return FinishOschonRule(actor, rule, spell);
        if (IsEulogia) return FinishEulogiaRule(actor, rule, spell);
        return FinishRedGirlRule(actor, rule, spell);
    }

    private void AllianceFinishEffect(BozjaActor actor, uint action, ulong target)
    {
        if (!IsAllianceFinish || !Active)
            return;
        if (IsLlymlaen) LlymlaenEffect(actor, action, target);
        else if (IsOschon) OschonEffect(actor, action, target);
        else if (IsEulogia) EulogiaEffect(actor, action, target);
        else if (IsRedGirl) RedGirlEffect(actor, action, target);
    }

    private IEnumerable<BozjaAoe> AllianceFinishVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsAllianceFinish) return [];
        if (IsRedGirl) return RedGirlVisible(viewer, rule);
        if (viewer == null) return [];
        if (IsLlymlaen) return LlymlaenVisible(viewer, rule);
        if (IsOschon) return OschonVisible(viewer, rule);
        if (IsEulogia) return EulogiaVisible(viewer, rule);
        return [];
    }

    private IEnumerable<BozjaHint> AllianceFinishHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAllianceFinish) return [];
        if (IsLlymlaen) return LlymlaenHints(viewer, rule);
        if (IsOschon) return OschonHints(viewer, rule);
        if (IsEulogia) return EulogiaHints(viewer, rule);
        if (IsRedGirl) return RedGirlHints(viewer, rule);
        return [];
    }

    private IEnumerable<string> AllianceFinishGlobalHints(BozjaRule rule)
    {
        if (!IsAllianceFinish) return [];
        if (IsLlymlaen) return LlymlaenGlobalHints(rule);
        if (IsOschon) return OschonGlobalHints(rule);
        if (IsEulogia) return EulogiaGlobalHints(rule);
        if (IsRedGirl) return RedGirlGlobalHints(rule);
        return [];
    }

    private IEnumerable<BozjaZone> AllianceFinishNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAllianceFinish) return [];
        if (IsLlymlaen) return LlymlaenNavigation(viewer, rule);
        if (IsOschon) return OschonNavigation(viewer, rule);
        if (IsEulogia) return EulogiaNavigation(viewer, rule);
        return RedGirlNavigation(viewer, rule);
    }

    private IEnumerable<BozjaDamage> AllianceFinishDamage(BozjaRule rule)
    {
        if (!IsAllianceFinish) return [];
        if (IsLlymlaen) return LlymlaenDamage(rule);
        if (IsOschon) return OschonDamage(rule);
        if (IsEulogia) return EulogiaDamage(rule);
        return RedGirlDamage(rule);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> AllianceFinishMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAllianceFinish || !Active || !AllianceFinishHas(rule.Component))
            return [];
        if (IsLlymlaen) return LlymlaenMovements(viewer, rule);
        if (IsOschon) return OschonMovements(viewer, rule);
        if (IsEulogia) return EulogiaMovements(viewer, rule);
        return RedGirlMovements(viewer, rule);
    }

    internal IEnumerable<(BozjaActor Actor, bool IsWall)> AllianceFinishDrawEnemies()
    {
        if (!IsAllianceFinish || !Active)
            yield break;
        if (IsLlymlaen || IsEulogia)
        {
            if (Primary != null)
                yield return (Primary, false);
        }
        else if (IsOschon)
        {
            if (Primary != null)
                yield return (Primary, false);
            if (OschonBossP2Actor is { } p2)
                yield return (p2, false);
        }
        else if (IsRedGirl)
        {
            switch (AllianceFinishPhase)
            {
                case 0:
                    if (Primary != null)
                        yield return (Primary, false);
                    break;
                case 1:
                    if (RedGirlRedSphereActor is { } sphere)
                        yield return (sphere, false);
                    foreach (var a in Actors.Values)
                        if (a.Actor.Oid is 0x32E7u or 0x32E8u)
                            yield return (a, false);
                    foreach (var a in Actors.Values)
                        if (a.Actor.Oid is 0x32EBu or 0x32ECu)
                            yield return (a, true);
                    break;
                case 2:
                    if (RedGirlBossP2Actor is { } bossP2)
                        yield return (bossP2, false);
                    break;
            }
        }
    }
}
