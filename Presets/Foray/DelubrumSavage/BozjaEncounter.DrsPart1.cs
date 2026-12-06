using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsDrs1 => Definition == DrsPart1Catalog.Drs1;
    internal bool IsDrs2 => Definition == DrsPart1Catalog.Drs2;
    internal bool IsDrs7 => Definition == DrsPart1Catalog.Drs7;
    internal bool IsDrsPart1 => IsDrs1 || IsDrs2 || IsDrs7;
    internal bool HasDrsPart1Drawing => IsDrsPart1 && !Completed && Primary != null;

    internal BozjaDelubrumTimeline? DrsPart1Timeline { get; private set; }
    private readonly List<BozjaRule> drsPart1ActiveRules = [];
    private readonly Dictionary<string, int> drsPart1Counts = [];
    internal int DrsPart1Phase { get; private set; }
    private float drsPart1SampleRadius;

    private bool DrsPart1IsActive(string name) => drsPart1ActiveRules.Any(r => r.Component == name);
    internal bool DrsPart1Has(string name) => DrsPart1IsActive(name);
    internal int DrsPart1Count(string name) => drsPart1Counts.GetValueOrDefault(name, 0);
    private void IncDrsPart1Count(string name) => drsPart1Counts[name] = drsPart1Counts.GetValueOrDefault(name, 0) + 1;

    private void BeginDrsPart1()
    {
        ClearDrsPart1StateOnly();
        DrsPart1Timeline = new(this);
        DrsPart1Timeline.Begin();
    }

    internal void ActivateDrsPart1Rule(string name)
    {
        DeactivateDrsPart1Rule(name);
        var rule = Definition.Rules.FirstOrDefault(r => r.Component == name);
        if (rule == null)
            return;
        ClearDrsPart1Component(name);
        drsPart1ActiveRules.Add(rule);
        ReplayDrsPart1Rule(rule);
    }

    internal void DeactivateDrsPart1Rule(string name)
    {
        var rule = drsPart1ActiveRules.FirstOrDefault(r => r.Component == name);
        if (rule == null)
            return;
        drsPart1ActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ResetStacks(rule);
        drsPart1Counts.Remove(name);
        ClearDrsPart1Component(name);
    }

    private void ClearDrsPart1Component(string name)
    {
        if (IsDrs1) ClearDrs1Rule(name);
        else if (IsDrs2) ClearDrs2Rule(name);
        else if (IsDrs7) ClearDrs7Rule(name);
    }

    private void ReplayDrsPart1Rule(BozjaRule rule)
    {
        if (IsDrs1 && rule.Component == "ActOfMercy")
        {
            drs1ActOfMercyActive = true;
            drs1ActOfMercyAct = Now.AddSeconds(7.6d);
        }
        if (IsDrs1 && rule.Component == "BalefulSwathe")
        {
            drs1BalefulSwatheActive = true;
            drs1BalefulSwatheAct = Now.AddSeconds(7.6d);
        }
        if (IsDrs2 && rule.Component is "EntrapmentNormal" or "EntrapmentInescapable")
            InitDrs2Traps(rule.Component == "EntrapmentNormal");
        if (IsDrs7 && rule.Component == "ViciousSwipe")
            BeginDrs7ViciousSwipe(rule);

        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null && rule.Actions.Contains(actor.Cast.ActionId))
                Start(actor, rule);
            if (IsDrs1 && rule.Component == "MercifulMoon" && !actor.Destroyed && actor.Actor.Oid == 0x3137u)
                drs1MercifulMoonEye ??= (actor.Actor.Position, Now.AddSeconds(5.8d));
            if (IsDrs2 && rule.Component is "EntrapmentNormal" or "EntrapmentInescapable" && !actor.Destroyed)
                Drs2TrapCreated(actor, rule.Component);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ObserveDrsPart1Status(actor, status, true, rule);
            if (actor.ObservedTether.Target != 0)
                ObserveDrsPart1Tether(actor, actor.ObservedTether, false, rule);
        }
    }

    private void ClearDrsPart1()
    {
        DrsPart1Timeline?.Stop();
        DrsPart1Timeline = null;
        ClearDrsPart1StateOnly();
    }

    private void ClearDrsPart1StateOnly()
    {
        drsPart1ActiveRules.Clear();
        drsPart1Counts.Clear();
        Casts.Clear();
        ResetAllStacks();
        DrsPart1Phase = 0;
        drsPart1SampleRadius = 0f;
        Arena = Definition.Arena;
        Center = Definition.Center;
        ClearDrs1();
        ClearDrs2();
        ClearDrs7();
    }

    private void UpdateDrsPart1()
    {
        if (!IsDrsPart1 || !Active)
            return;
        if (IsDrs1) UpdateDrs1();
        else if (IsDrs2) UpdateDrs2();
        else if (IsDrs7) UpdateDrs7();

        if (!Active)
            return;

        if (!IsDrs1 && (Primary == null || Primary.Destroyed || Primary.Actor.Dead || Primary.Actor.Hp <= 1))
        {
            Active = false;
            Completed = true;
            DrsPart1Timeline?.Stop();
            Casts.Clear();
            return;
        }
        DrsPart1Timeline?.Update();
    }

    internal void ObserveDrsPart1Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!IsDrsPart1 || !Active)
            return;
        if (IsDrs1) Drs1Status(actor, status, gain, onlyRule);
        else if (IsDrs2) Drs2Status(actor, status, gain, onlyRule);
        else if (IsDrs7) Drs7Status(actor, status, gain, onlyRule);
    }

    internal void ObserveDrsPart1Tether(BozjaActor actor, (uint Id, ulong Target) tether, bool remove, BozjaRule? onlyRule = null)
    {
        if (!IsDrsPart1 || !Active)
            return;
        if (IsDrs1) Drs1Tether(actor, tether, remove, onlyRule);
        else if (IsDrs2) Drs2Tether(actor, tether, remove, onlyRule);
    }

    internal void DrsPart1Icon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (!IsDrsPart1 || !Active)
            return;
        if (IsDrs1) Drs1Icon(actor, icon, targetId);
        else if (IsDrs7) Drs7Icon(actor, icon, targetId);
    }

    internal void DrsPart1MapEffect(byte index, uint state)
    {
        if (!IsDrsPart1 || !Active)
            return;
        if (IsDrs1) Drs1MapEffect(index, state);
    }

    internal void DrsPart1ActorCreated(BozjaActor actor)
    {
        if (!IsDrsPart1 || !Active)
            return;
        if (IsDrs1) Drs1ActorCreated(actor);
        else if (IsDrs2) Drs2ActorCreated(actor);
    }

    internal void DrsPart1ActorDeath(BozjaActor actor)
    {
        if (!IsDrsPart1 || !Active)
            return;
        if (IsDrs1) Drs1ActorDeath();
    }

    private bool StartDrsPart1(BozjaActor actor, BozjaRule rule)
    {
        if (!IsDrsPart1)
            return false;
        if (IsDrs1) return StartDrs1Rule(actor, rule);
        if (IsDrs2) return StartDrs2Rule(actor, rule);
        return StartDrs7Rule(actor, rule);
    }

    private bool FinishDrsPart1(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsDrsPart1)
            return false;
        if (IsDrs1) return FinishDrs1Rule(actor, rule, spell);
        if (IsDrs2) return FinishDrs2Rule(actor, rule, spell);
        return FinishDrs7Rule(actor, rule, spell);
    }

    private void DrsPart1Effect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        if (!IsDrsPart1 || !Active)
            return;
        if (IsDrs1) Drs1Effect(caster, action, target);
        else if (IsDrs2) Drs2Effect(caster, action, position);
        else if (IsDrs7) Drs7Effect(caster, action, target, position);
    }

    private IEnumerable<BozjaAoe> DrsPart1Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsDrsPart1) return [];
        if (IsDrs1) return Drs1Visible(viewer, rule);
        if (IsDrs2) return Drs2Visible(viewer, rule);
        return Drs7Visible(viewer, rule);
    }

    private IEnumerable<BozjaHint> DrsPart1Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDrsPart1) return [];
        if (IsDrs1) return Drs1Hints(viewer, rule);
        if (IsDrs2) return Drs2Hints(viewer, rule);
        return Drs7Hints(viewer, rule);
    }

    private IEnumerable<string> DrsPart1GlobalHints(BozjaRule rule)
    {
        if (!IsDrsPart1) return [];
        if (IsDrs2) return Drs2GlobalHints(rule);
        return [];
    }

    private IEnumerable<BozjaZone> DrsPart1Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDrsPart1) return [];
        if (IsDrs1) return Drs1Navigation(viewer, rule);
        if (IsDrs2) return Drs2Navigation(viewer, rule);
        return Drs7Navigation(viewer, rule);
    }

    private IEnumerable<BozjaDamage> DrsPart1Damage(BozjaRule rule)
    {
        if (!IsDrsPart1) return [];
        if (IsDrs1) return Drs1Damage(rule);
        if (IsDrs2) return Drs2Damage(rule);
        return Drs7Damage(rule);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Direction)> DrsPart1Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDrsPart1 || !Active || !DrsPart1Has(rule.Component))
            return [];
        if (IsDrs2) return Drs2Movements(viewer, rule);
        if (IsDrs7) return Drs7Movements(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaActor Actor, bool IsObject)> DrsPart1DrawEnemies()
    {
        if (!HasDrsPart1Drawing)
            yield break;
        if (Primary != null && !Primary.Destroyed)
            yield return (Primary, false);
        if (IsDrs7)
        {
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x30B3u))
                yield return (a, false);
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x30B6u))
                yield return (a, true);
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x30B4u))
                yield return (a, true);
        }
    }

    internal IEnumerable<BozjaActor> DrsPart1ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDrs1 || !Active || rule.Component != "DeadIron")
            yield break;
        foreach (var b in drs1DeadIronBaits)
            if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer))
                yield break;
        foreach (var b in drs1DeadIronBaits)
            if (!b.Source.Actor.Dead)
                yield return b.Target;
    }

    internal Vector3 DrsPart1MarkerPoint(Vector3 point)
    {
        var dx = point.X - Center.X;
        var dz = point.Z - Center.Z;
        var r = SampleRadius;
        if (dx * dx + dz * dz <= r * r)
            return point;
        var inv = r / MathF.Sqrt(dx * dx + dz * dz);
        return new(Center.X + dx * inv, point.Y, Center.Z + dz * inv);
    }

    internal BozjaActor? DrsPart1PlayerActor()
    {
        var id = UsesManagerParty0 ? Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? 0ul : SourcePlayerId;
        return id != 0 ? Actors.GetValueOrDefault(id) : null;
    }

    private static float WrapAngleDrs(float rad)
    {
        while (rad <= -MathF.PI) rad += MathF.Tau;
        while (rad > MathF.PI) rad -= MathF.Tau;
        return rad;
    }
}
