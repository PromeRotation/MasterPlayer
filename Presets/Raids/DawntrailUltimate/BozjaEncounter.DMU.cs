using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsDMU => Definition == DmuCatalog.DMU;

    private BozjaActor? dmuBossP2;
    private BozjaActor? dmuBossP3;
    private BozjaActor? dmuChaosP3;
    private BozjaActor? dmuExdeathP3;
    private BozjaActor? dmuKefkaP4;
    private BozjaActor? dmuNeoExdeath;
    private BozjaActor? dmuChaosP4;
    private BozjaActor? dmuKefkaP5;

    internal BozjaActor? DmuBossP1() => Primary is { Destroyed: false } p ? p : null;
    internal BozjaActor? DmuBossP2() => dmuBossP2;
    internal BozjaActor? DmuBossP3() => dmuBossP3;
    internal BozjaActor? DmuChaosP3() => dmuChaosP3;
    internal BozjaActor? DmuExdeathP3() => dmuExdeathP3;
    internal BozjaActor? DmuKefkaP4() => dmuKefkaP4;
    internal BozjaActor? DmuNeoExdeath() => dmuNeoExdeath;
    internal BozjaActor? DmuChaosP4() => dmuChaosP4;
    internal BozjaActor? DmuKefkaP5() => dmuKefkaP5;

    // P3-P5 timeline condition properties (implemented in Stage 2)
    internal int DmuP3CrystalActiveCasts { get; private set; }
    internal int DmuP3ThunderTbCasts { get; private set; }
    internal int DmuP3ImplosionCasts { get; private set; }
    internal int DmuP3UltimaBlasterCasts { get; private set; }
    internal int DmuP3UmbraSmashCasts { get; private set; }
    internal int DmuP3HeadTailWindCasts { get; private set; }
    internal int DmuP3CycloneCasts { get; private set; }
    internal int DmuP3LimitCutCasts { get; private set; }
    internal int DmuP3EarthquakeCasts { get; private set; }
    internal int DmuP3SlapHappyCasts { get; private set; }
    internal int DmuP3BlackHoleCasts { get; private set; }
    internal int DmuP3DamningEdictCasts { get; private set; }
    internal int DmuP3LookUponCasts { get; private set; }
    internal int DmuP3WhiteHoleCasts { get; private set; }
    internal int DmuP3BlizzardCasts { get; private set; }
    internal int DmuP3BlizzardBaitCasts { get; private set; }
    internal int DmuP3StompCasts { get; private set; }
    internal bool DmuP3KnockDownActive { get; private set; }
    internal int DmuP3BlizzardMoveCasts { get; private set; }
    internal int DmuP3BigBangCasts { get; private set; }
    internal bool DmuP3EnrageActive { get; private set; }

    internal int DmuP4GrandCrossCurrent { get; private set; }
    internal int DmuP4TsunamiInfernoCurrent { get; private set; }
    internal int DmuP4AntiLightCasts { get; private set; }
    internal int DmuP4AccelCasts { get; private set; }
    internal int DmuP4ForkedWaterCasts { get; private set; }
    internal bool DmuP4ForkedWaterActive { get; set; }
    internal int DmuP4CursedShriekCasts { get; private set; }
    internal bool DmuP4InfernoActive { get; private set; }
    internal int DmuP4UltimaUpsurgeCasts { get; private set; }
    internal int DmuP4InfernoBaitsCasts { get; private set; }
    internal int DmuP4TsunamiBaitsCasts { get; private set; }
    internal int DmuP4LightningCasts { get; private set; }

    internal bool DmuP5FellForcesActive { get; set; }
    internal int DmuP5FellForcesExpected { get; set; } = 9;
    internal int DmuP5FellForcesCasts { get; private set; }
    internal int DmuP5ChaoticFloodStackCasts { get; private set; }
    internal int DmuP5ChaoticFloodCasts { get; private set; }
    internal int DmuP5MaddeningCasts { get; private set; }
    internal bool DmuP5ChaoticFlareTbActive { get; set; }
    internal int DmuP5DiffusionCasts { get; private set; }
    internal int DmuP5CelestriadCasts { get; private set; }
    internal int DmuP5CatastrophicCasts { get; private set; }
    internal int DmuP5StrayApocCasts { get; private set; }
    internal bool DmuP5StrayEntropyActive { get; private set; }

    private void ClearDmuState()
    {
        ClearDmuP1State();
        ClearDmuP2State();
        ClearDmuP3State();
        ClearDmuP4State();
        ClearDmuP5State();
        dmuBossP2 = null;
        dmuBossP3 = null;
        dmuChaosP3 = null;
        dmuExdeathP3 = null;
        dmuKefkaP4 = null;
        dmuNeoExdeath = null;
        dmuChaosP4 = null;
        dmuKefkaP5 = null;
    }

    private void ClearDmuComponent(string name)
    {
        if (ClearDmuP1Component(name)) return;
        if (ClearDmuP2Component(name)) return;
        if (ClearDmuP3Component(name)) return;
        if (ClearDmuP4Component(name)) return;
        ClearDmuP5Component(name);
    }

    private void ActivateDmuRule(BozjaRule rule, string name)
    {
        if (ActivateDmuP1Rule(rule, name)) return;
        ActivateDmuP2Rule(rule, name);
    }

    private void UpdateDMU()
    {
        if (StormbloodUltimateTimeline == null)
        {
            StormbloodUltimatePhase = 0;
            StormbloodUltimateTimeline = new(this);
            StormbloodUltimateTimeline.Begin();
        }

        void CachePhaseActors()
        {
            switch (StormbloodUltimatePhase)
            {
                case 1:
                    dmuBossP2 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4C32u);
                    break;
                case 2:
                    dmuBossP3 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4C30u);
                    dmuChaosP3 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4C34u);
                    dmuExdeathP3 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4C35u);
                    break;
                case 3:
                    dmuKefkaP4 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x482Bu);
                    dmuChaosP4 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4C33u);
                    dmuNeoExdeath ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4C36u);
                    break;
                case 4:
                    dmuKefkaP5 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4C37u);
                    break;
            }
        }

        CachePhaseActors();

        while (true)
        {
            var transition = StormbloodUltimatePhase switch
            {
                0 => Primary == null || Primary.Destroyed || !Primary.Actor.Targetable,
                1 => dmuBossP2 is { Destroyed: false } p2 && !p2.Actor.Targetable
                    && p2.Actor.MaxHp > 0 && (float)p2.Actor.Hp / p2.Actor.MaxHp < 1f,
                2 => dmuChaosP3 != null && (dmuChaosP3.Destroyed || dmuChaosP3.Actor.Dead)
                    && dmuExdeathP3 != null && (dmuExdeathP3.Destroyed || dmuExdeathP3.Actor.Dead),
                3 => dmuKefkaP4 != null && (dmuKefkaP4.Destroyed || dmuKefkaP4.Actor.Dead),
                4 => dmuKefkaP5 != null && (dmuKefkaP5.Destroyed || dmuKefkaP5.Actor.Dead),
                _ => false,
            };
            if (!transition) break;
            var oldPhase = StormbloodUltimatePhase;
            StormbloodUltimateTimeline?.Stop();
            foreach (var r in sbUltActiveRules.ToArray())
                DeactivateStormbloodUltimateRule(r.Component);
            if (oldPhase == 4)
            {
                Active = false;
                Completed = dmuKefkaP5?.Actor.Dead == true;
                return;
            }
            StormbloodUltimatePhase = oldPhase + 1;
            CachePhaseActors();
            StormbloodUltimateTimeline = new(this);
            StormbloodUltimateTimeline.Begin();
        }

        StormbloodUltimateTimeline?.Update();
        if (!Active) return;

        UpdateDmuP1();
        UpdateDmuP2();
        UpdateDmuP5();
    }

    private List<BozjaActor> DmuRaidByEnmity(BozjaActor source)
    {
        var guessed = new List<(int Key, int Slot, BozjaActor Actor)>();
        foreach (var (slot, p) in SbExLivingParty(false))
        {
            var key = source.Actor.TargetId == p.Actor.Id ? 0
                : AlthykTank(p) ? 1
                : FruIsDD(p) ? 2
                : EwExHealer(p) ? 3
                : 4;
            guessed.Add((key, slot, p));
        }
        guessed.Sort(static (a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Slot.CompareTo(b.Slot));
        var result = new List<BozjaActor>(guessed.Count);
        for (var i = 0; i < guessed.Count; ++i)
            result.Add(guessed[i].Actor);
        return result;
    }

    private void ObserveDmuInitialTether(BozjaActor actor, string? onlyRule = null)
        => ObserveDmuTether(actor, (actor.ObservedTether.Id, actor.ObservedTether.Target), false, onlyRule);

    private void ObserveDmuActorCreated(BozjaActor actor)
    {
        ObserveDmuP1ActorCreated(actor);
        ObserveDmuP2ActorCreated(actor);
        ObserveDmuP3ActorCreated(actor);
        ObserveDmuP5ActorCreated(actor);
    }

    private void ObserveDmuActorDestroyed(BozjaActor actor)
    {
        ObserveDmuP3ActorDestroyed(actor);
    }

    private void ObserveDmuEAnim(ulong source, uint state)
    {
        ObserveDmuP1EAnim(source, state);
        ObserveDmuP2EAnim(source, state);
        ObserveDmuP5EAnim(source, state);
    }

    private void ObserveDmuTether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, string? onlyRule = null)
    {
        ObserveDmuP1Tether(source, tether, lost, onlyRule);
        ObserveDmuP3Tether(source, tether, lost);
    }

    private void ObserveDmuMapEffect(byte index, uint state)
    {
        ObserveDmuP2MapEffect(index, state);
    }

    private void ObserveDmuStatus(BozjaActor actor, ReplayStatus status, bool gain, string? onlyRule = null)
    {
        ObserveDmuP1Status(actor, status, gain, onlyRule);
        ObserveDmuP3Status(actor, status, gain);
        ObserveDmuP4Status(actor, status, gain);
        ObserveDmuP5Status(actor, status, gain);
    }

    private void ObserveDmuIcon(BozjaActor actor, uint icon, ulong target)
    {
        ObserveDmuP1Icon(actor, icon, target);
        ObserveDmuP2Icon(actor, icon, target);
        ObserveDmuP3Icon(actor, icon, target);
        ObserveDmuP4Icon(actor, icon);
        ObserveDmuP5Icon(target, icon);
    }

    private bool StartDMU(BozjaActor actor, BozjaRule rule)
    {
        if (StartDmuP1(actor, rule)) return true;
        if (StartDmuP2(actor, rule)) return true;
        if (StartDmuP3(actor, rule)) return true;
        if (StartDmuP4(actor, rule)) return true;
        return StartDmuP5(actor, rule);
    }

    private bool FinishDMU(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (FinishDmuP1(actor, rule, spell)) return true;
        if (FinishDmuP2(actor, rule, spell)) return true;
        if (FinishDmuP3(actor, rule, spell)) return true;
        if (FinishDmuP4(actor, rule, spell)) return true;
        return FinishDmuP5(actor, rule, spell);
    }

    private void ObserveDmuEffect(BozjaActor caster, uint action, ulong target, Vector3 position, ulong[]? targets = null, ushort? rotationInt = null)
    {
        ObserveDmuP1Effect(caster, action, target, position, targets, rotationInt);
        ObserveDmuP2Effect(caster, action, target, position, targets, rotationInt);
        ObserveDmuP3Effect(caster, action, target, position);
        ObserveDmuP4Effect(caster, action);
        ObserveDmuP5Effect(caster, action, position);
    }

    private IEnumerable<BozjaAoe> DmuVisible(BozjaActor viewer, BozjaRule rule)
    {
        foreach (var a in DmuP1Visible(viewer, rule)) yield return a;
        foreach (var a in DmuP2Visible(viewer, rule)) yield return a;
        foreach (var a in DmuP3Visible(viewer, rule)) yield return a;
        foreach (var a in DmuP4Visible(viewer, rule)) yield return a;
        foreach (var a in DmuP5Visible(viewer, rule)) yield return a;
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> DmuForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        foreach (var o in DmuP1ForegroundOutlines(viewer, rule)) yield return o;
        foreach (var o in DmuP2ForegroundOutlines(viewer, rule)) yield return o;
        foreach (var o in DmuP3ForegroundOutlines(viewer, rule)) yield return o;
        foreach (var o in DmuP4ForegroundOutlines(viewer, rule)) yield return o;
        foreach (var o in DmuP5ForegroundOutlines(viewer, rule)) yield return o;
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool NoColor)> DmuForegroundLines(BozjaRule rule)
    {
        var viewerId = UsesManagerParty0 ? Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? 0 : SourcePlayerId;
        if (Actors.GetValueOrDefault(viewerId) is not { } viewer) yield break;
        foreach (var l in DmuP3ForegroundLines(viewer, rule)) yield return l;
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> DmuMovements(BozjaActor viewer, BozjaRule rule)
    {
        foreach (var m in DmuP1Movements(viewer, rule)) yield return m;
        foreach (var m in DmuP3Movements(viewer, rule)) yield return m;
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool ObjectColor, bool CyanColor)> DmuImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        yield break;
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool IsDanger)> DmuDrawActors()
    {
        switch (StormbloodUltimatePhase)
        {
            case 0:
                if (DmuBossP1() is { } p1) yield return (p1, false, false);
                break;
            case 1:
                if (DmuBossP2() is { } p2) yield return (p2, false, false);
                break;
            case 2:
                if (DmuChaosP3() is { } cp3) yield return (cp3, false, false);
                if (DmuExdeathP3() is { } ep3) yield return (ep3, false, false);
                if (DmuBossP3() is { } bp3) yield return (bp3, false, false);
                break;
            case 3:
                if (DmuKefkaP4() is { } kp4) yield return (kp4, false, false);
                break;
            case 4:
                if (DmuKefkaP5() is { } kp5) yield return (kp5, false, false);
                break;
        }
    }

    private IEnumerable<BozjaHint> DmuHints(BozjaActor viewer, BozjaRule rule)
    {
        foreach (var h in DmuP1Hints(viewer, rule)) yield return h;
        foreach (var h in DmuP2Hints(viewer, rule)) yield return h;
        foreach (var h in DmuP3Hints(viewer, rule)) yield return h;
        foreach (var h in DmuP4Hints(viewer, rule)) yield return h;
        foreach (var h in DmuP5Hints(viewer, rule)) yield return h;
    }

    private IEnumerable<string> DmuGlobalHints(BozjaRule rule)
    {
        foreach (var g in DmuP1GlobalHints(rule)) yield return g;
        foreach (var g in DmuP2GlobalHints(rule)) yield return g;
        foreach (var g in DmuP3GlobalHints(rule)) yield return g;
        foreach (var g in DmuP4GlobalHints(rule)) yield return g;
        foreach (var g in DmuP5GlobalHints(rule)) yield return g;
    }

    private IEnumerable<BozjaZone> DmuNavigation(BozjaActor viewer, BozjaRule rule)
    {
        foreach (var z in DmuP1Navigation(viewer, rule)) yield return z;
        foreach (var z in DmuP2Navigation(viewer, rule)) yield return z;
        foreach (var z in DmuP3Navigation(viewer, rule)) yield return z;
        foreach (var z in DmuP4Navigation(viewer, rule)) yield return z;
        foreach (var z in DmuP5Navigation(viewer, rule)) yield return z;
    }

    private IEnumerable<BozjaDamage> DmuDamage(BozjaRule rule)
    {
        foreach (var d in DmuP1Damage(rule)) yield return d;
        foreach (var d in DmuP2Damage(rule)) yield return d;
        foreach (var d in DmuP3Damage(rule)) yield return d;
        foreach (var d in DmuP4Damage(rule)) yield return d;
        foreach (var d in DmuP5Damage(rule)) yield return d;
    }

    internal IEnumerable<(float Center, float HalfWidth, DateTime Activation)> DmuDirections(ReplayActorState viewer)
    {
        foreach (var d in DmuP1Directions(viewer)) yield return d;
        foreach (var d in DmuP3Directions(viewer)) yield return d;
        foreach (var d in DmuP4Directions(viewer)) yield return d;
    }

    private (string Mode, DateTime Activation)? DmuSpecialMode(BozjaActor? viewer)
        => viewer == null ? null : DmuP3SpecialMode(viewer) ?? DmuP4SpecialMode(viewer);
}
