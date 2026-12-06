using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsDrs4 => Definition == DrsPart2Catalog.Drs4;
    internal bool IsDrs6 => Definition == DrsPart2Catalog.Drs6;
    internal bool IsDrs8 => Definition == DrsPart2Catalog.Drs8;
    internal bool IsDrsPart2 => IsDrs4 || IsDrs6 || IsDrs8;
    internal bool HasDrsPart2Drawing => IsDrsPart2 && !Completed && Primary != null;

    internal BozjaDelubrumTimeline? DrsPart2Timeline { get; private set; }
    private readonly List<BozjaRule> drsPart2ActiveRules = [];
    private readonly Dictionary<string, int> drsPart2Counts = [];
    internal int DrsPart2Phase { get; private set; }
    private float drsPart2SampleRadius;

    private bool DrsPart2IsActive(string name) => drsPart2ActiveRules.Any(r => r.Component == name);
    internal bool DrsPart2Has(string name) => DrsPart2IsActive(name);
    internal int DrsPart2Count(string name) => drsPart2Counts.GetValueOrDefault(name, 0);
    private void IncDrsPart2Count(string name) => drsPart2Counts[name] = drsPart2Counts.GetValueOrDefault(name, 0) + 1;

    private void BeginDrsPart2()
    {
        ClearDrsPart2StateOnly();
        DrsPart2Timeline = new(this);
        DrsPart2Timeline.Begin();
    }

    internal void ActivateDrsPart2Rule(string name)
    {
        DeactivateDrsPart2Rule(name);
        var rule = Definition.Rules.FirstOrDefault(r => r.Component == name);
        if (rule == null)
            return;
        ClearDrsPart2Component(name);
        drsPart2ActiveRules.Add(rule);
        ReplayDrsPart2Rule(rule);
    }

    internal void DeactivateDrsPart2Rule(string name)
    {
        var rule = drsPart2ActiveRules.FirstOrDefault(r => r.Component == name);
        if (rule == null)
            return;
        drsPart2ActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ResetStacks(rule);
        drsPart2Counts.Remove(name);
        ClearDrsPart2Component(name);
    }

    private void ClearDrsPart2Component(string name)
    {
        if (IsDrs4) ClearDrs4Rule(name);
        else if (IsDrs6) ClearDrs6Rule(name);
        else if (IsDrs8) ClearDrs8Rule(name);
    }

    private void ReplayDrsPart2Rule(BozjaRule rule)
    {
        if (IsDrs4 && rule.Component == "UnluckyLot")
            BeginDrs4UnluckyLot();
        if (IsDrs4 && rule.Component == "AboveBoard")
            drs4AboveBoardActivation = Now.AddSeconds(12d);
        if (IsDrs4 && rule.Component == "GreatBallOfFire")
            drs4FireballActivation = Now.AddSeconds(6.6d);
        if (IsDrs6 && rule.Component is "FreedomOfBozja1" or "FreedomOfBozja2")
            InitDrs6FreedomOfBozja();
        if (IsDrs8 && rule.Component == "AboveBoard")
            drs8AboveBoardActivation = Now.AddSeconds(14.4f);

        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null && rule.Actions.Contains(actor.Cast.ActionId))
                Start(actor, rule);
            if (IsDrs8 && rule.Component == "ArenaChange" && actor.Cast is { ActionId: 23415u }
                && !Casts.Any(c => c.Rule == rule) && SampleRadius > 26f)
                Start(actor, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ObserveDrsPart2Status(actor, status, true, rule);
            if (actor.ObservedTether.Target != 0)
                ObserveDrsPart2Tether(actor, actor.ObservedTether, false, rule);
        }
    }

    private void ClearDrsPart2()
    {
        DrsPart2Timeline?.Stop();
        DrsPart2Timeline = null;
        ClearDrsPart2StateOnly();
    }

    private void ClearDrsPart2StateOnly()
    {
        drsPart2ActiveRules.Clear();
        drsPart2Counts.Clear();
        DrsPart2Phase = 0;
        drsPart2SampleRadius = 0f;
        Arena = Definition.Arena;
        Center = Definition.Center;
        Casts.Clear();
        ResetAllStacks();
        ClearDrs4();
        ClearDrs6();
        ClearDrs8();
    }

    private void UpdateDrsPart2()
    {
        if (!IsDrsPart2)
            return;
        if (IsDrs4) UpdateDrs4();
        else if (IsDrs6) UpdateDrs6();
        else if (IsDrs8) UpdateDrs8();
        if (Active)
            DrsPart2Timeline?.Update();
    }

    private void DrsPart2ActorCreated(BozjaActor actor)
    {
        if (!IsDrsPart2)
            return;
        if (IsDrs4) Drs4ActorCreated(actor);
        else if (IsDrs6) Drs6ActorCreated(actor);
        else if (IsDrs8) Drs8ActorCreated(actor);
    }

    private void DrsPart2ActorDeath(BozjaActor actor) { }

    private void DrsPart2MapEffect(byte index, uint state)
    {
        if (!Active || !IsDrsPart2)
            return;
        if (IsDrs4) Drs4MapEffect(index, state);
        else if (IsDrs6) Drs6MapEffect(index, state);
        else if (IsDrs8) Drs8MapEffect(index, state);
    }

    private void ObserveDrsPart2Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!Active || !IsDrsPart2)
            return;
        if (IsDrs4) Drs4Status(actor, status, gain, onlyRule);
        else if (IsDrs6) Drs6Status(actor, status, gain, onlyRule);
        else if (IsDrs8) Drs8Status(actor, status, gain, onlyRule);
    }

    private void ObserveDrsPart2Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (!Active || !IsDrsPart2 || lost)
            return;
        if (IsDrs4) Drs4Tether(source, tether, onlyRule);
    }

    private bool DrsPart2StartCast(BozjaActor actor, BozjaRule rule)
    {
        if (!IsDrsPart2)
            return false;
        if (IsDrs4) return StartDrs4Rule(actor, rule);
        if (IsDrs6) return StartDrs6Rule(actor, rule);
        return StartDrs8Rule(actor, rule);
    }

    private bool DrsPart2FinishCast(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsDrsPart2)
            return false;
        if (!rule.Actions.Contains(spell.ActionId))
            return true;
        if (IsDrs4) return FinishDrs4Rule(actor, rule, spell);
        if (IsDrs6) return FinishDrs6Rule(actor, rule, spell);
        return FinishDrs8Rule(actor, rule, spell);
    }

    private void DrsPart2Effect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        if (!Active || !IsDrsPart2)
            return;
        if (IsDrs4) Drs4Effect(caster, action, target, position);
        else if (IsDrs6) Drs6Effect(caster, action, target, position);
        else if (IsDrs8) Drs8Effect(caster, action, target, position);
    }

    private IEnumerable<BozjaAoe> DrsPart2Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!Active || !IsDrsPart2)
            return [];
        if (IsDrs4) return Drs4Visible(viewer, rule);
        if (IsDrs6) return Drs6Visible(viewer, rule);
        return Drs8Visible(viewer, rule);
    }

    private IEnumerable<BozjaHint> DrsPart2Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDrsPart2)
            return [];
        if (IsDrs4) return Drs4Hints(viewer, rule);
        if (IsDrs6) return Drs6Hints(viewer, rule);
        return Drs8Hints(viewer, rule);
    }

    private IEnumerable<string> DrsPart2GlobalHints(BozjaRule rule)
    {
        if (!Active || !IsDrsPart2)
            return [];
        if (IsDrs4) return Drs4GlobalHints(rule);
        return [];
    }

    private IEnumerable<BozjaZone> DrsPart2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDrsPart2)
            return [];
        if (IsDrs4) return Drs4Navigation(viewer, rule);
        if (IsDrs6) return Drs6Navigation(viewer, rule);
        return Drs8Navigation(viewer, rule);
    }

    private IEnumerable<BozjaDamage> DrsPart2Damage(BozjaRule rule)
    {
        if (!Active || !IsDrsPart2)
            return [];
        if (IsDrs6) return Drs6Damage(rule);
        return [];
    }

    internal (string Mode, DateTime Activation)? DrsPart2SpecialMode(BozjaActor? viewer)
    {
        if (!Active || !IsDrsPart2 || viewer == null)
            return null;
        if (IsDrs8) return Drs8SpecialMode(viewer);
        return null;
    }

    internal IEnumerable<BozjaEye> DrsPart2Eyes(BozjaActor? viewer)
    {
        if (!Active || !IsDrsPart2 || viewer == null)
            return [];
        if (IsDrs4) return Drs4Eyes(viewer);
        if (IsDrs8) return Drs8Eyes(viewer);
        return [];
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Direction)> DrsPart2Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDrsPart2)
            return [];
        if (IsDrs4) return Drs4Movements(viewer, rule);
        if (IsDrs6) return Drs6Movements(viewer, rule);
        return Drs8Movements(viewer, rule);
    }

    internal IEnumerable<BozjaActor> DrsPart2ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDrsPart2)
            return [];
        if (IsDrs6) return Drs6ImportantPlayers(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaActor Actor, bool IsObject)> DrsPart2DrawEnemies()
    {
        if (!HasDrsPart2Drawing)
            yield break;
        if (IsDrs4)
        {
            if (Drs4Knight() is { Destroyed: false } k) yield return (k, false);
            if (Drs4Warrior() is { Destroyed: false } w) yield return (w, false);
            if (Drs4Soldier() is { Destroyed: false } s) yield return (s, false);
            if (Drs4Gunner() is { Destroyed: false } g) yield return (g, false);
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid is 0x30D1u or 0x30CAu or 0x30C6u))
                yield return (a, false);
        }
        else if (IsDrs6)
        {
            if (Primary is { Destroyed: false } p)
                yield return (p, false);
        }
        else if (IsDrs8)
        {
            if (Primary is { Destroyed: false } p)
                yield return (p, false);
            if (DrsPart2Has("MaelstromsBolt"))
                foreach (var a in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2FB0u))
                    yield return (a, false);
        }
    }
}
