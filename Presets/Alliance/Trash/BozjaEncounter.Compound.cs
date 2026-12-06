using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCompound => Definition.Key == "A24TheCompound2P";
    internal bool HasCompoundDrawing => IsCompound && Primary != null && !Completed;
    internal BozjaActor? CompoundBoss { get; private set; }
    internal CompoundTransfers CompoundTransfers { get; } = new();
    internal CompoundDisdain CompoundDisdain { get; } = new();
    internal CompoundKnockback? CompoundPhaseKnockback { get; private set; }
    private List<BozjaActor>? compoundPuppets;
    private List<BozjaActor>? compoundBosses;
    private readonly Dictionary<CompoundTransferAoe, BozjaCast> compoundViews = new(ReferenceEqualityComparer.Instance);
    private IEnumerable<BozjaRule> CompoundRules => AlliancePhase == 0 ? Definition.Rules.Take(7) : Definition.Rules.Skip(7);

    private void ClearCompound()
    {
        CompoundBoss = null;
        compoundPuppets = null;
        compoundBosses = null;
        ClearCompoundComponents();
    }

    private void ClearCompoundComponents()
    {
        CompoundTransfers.Clear();
        CompoundDisdain.Clear();
        CompoundPhaseKnockback = null;
        compoundViews.Clear();
        if (IsCompound)
        {
            Casts.Clear();
            SeekerBaits.Clear();
        }
    }

    private void CompoundCreated(BozjaActor actor, BozjaRule? onlyRule = null)
    {
        if (!IsCompound || !Active || !actor.NativeNpc) return;
        if (AlliancePhase == 0 && actor.Actor.Oid == 0x2EC6
            && (onlyRule == null || onlyRule.Component == "MechanicalLacerationPhaseChange"))
            CompoundPhaseKnockback = new(DungeonEncounter.QuantizedDungeonPosition(Center), 10, Now.AddSeconds(3.8d));
        if (AlliancePhase == 1 && (onlyRule == null || onlyRule.Component == "EnergyCompression"))
            CompoundTransfers.Created(actor, Now);
    }

    private void CompoundTether(BozjaActor actor, (uint Id, ulong Target) tether, bool remove, BozjaRule? onlyRule = null)
    {
        if (!IsCompound || !Active || AlliancePhase != 1 || remove) return;
        var target = Actors.GetValueOrDefault(tether.Target);
        // Cold activation replays each component independently, so it must not
        // fan the same tether into all three lists once per component.
        if (onlyRule != null)
        {
            if (onlyRule.Component == "RelentlessSpiralTransfer" && tether.Id == 117)
                CompoundTransfers.Spirals.Add(new(new CircleTemplate(8), DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), 0, Now.AddSeconds(8.6d)));
            if (tether.Id != 116 || target == null) return;
            if (onlyRule.Component == "PrimeBladeTransfer") CompoundTransfers.BladeTethers.Add((actor.Actor.Position, target));
            if (onlyRule.Component == "R011Laser") CompoundTransfers.LaserTethers.Add((actor.Actor.Position, actor.Actor.Rotation, target));
            if (onlyRule.Component == "EnergyCompression") CompoundTransfers.TowerTethers.Add((actor.Actor.Position, target));
            return;
        }
        CompoundTransfers.Tether(actor, tether.Id, target, Now);
    }

    private void BeginCompoundRule(BozjaRule rule, BozjaActor actor)
    {
        CompoundCreated(actor, rule);
        if (actor.Cast != null) Start(actor, rule);
        if (actor.ObservedTether.Id != 0) CompoundTether(actor, actor.ObservedTether, false, rule);
    }

    private bool UpdateCompoundPhase()
    {
        if (Primary == null) return false;
        if (AlliancePhase == 0 && (Primary.Destroyed || CompoundBoss?.Actor.Targetable == true))
        {
            ClearCompoundComponents();
            AlliancePhase = 1;
            foreach (var rule in CompoundRules)
                foreach (var actor in Actors.Values) BeginCompoundRule(rule, actor);
        }
        if (AlliancePhase == 1 && Primary.Destroyed && (CompoundBoss == null || CompoundBoss.Destroyed || CompoundBoss.Actor.Dead))
        {
            ClearCompoundComponents();
            Active = false;
            Completed = true;
            return true;
        }
        // Source UpdateModule runs after the phase check and retains the first
        // original BossP2 even after destruction or same-ID replacement.
        if (CompoundBoss == null)
        {
            // Even an empty Enemies query is cached. Later Created callbacks
            // append in event order rather than a dictionary's reused slots.
            compoundBosses ??= Actors.Values.Where(a => a.Actor.Oid == 0x2EC6).ToList();
            CompoundBoss = compoundBosses.FirstOrDefault();
        }
        CompoundTransfers.Update(CompoundBoss, CompoundPuppets, Now);
        CompoundDisdain.Update();
        if (Casts.FirstOrDefault(c => c.Rule.Component == "ThreePartsDisdainStack")?.Target?.Actor.Dead == true)
            Casts.RemoveAll(c => c.Rule.Component == "ThreePartsDisdainStack");
        Casts.RemoveAll(c => c.Rule.Component == "FourPartsResolveCircle" && c.Target!.Actor.Dead);
        SeekerBaits.RemoveAll(b => b.Rule.Component == "FourPartsResolveRect" && b.Target.Actor.Dead);
        SyncCompoundTowers();
        return false;
    }

    private IReadOnlyList<BozjaActor> CompoundPuppets()
        // Called only after exact target matching and the BossP2 position test.
        => compoundPuppets ??= Actors.Values.Where(a => a.Actor.Oid == 0x2EC7).ToList();

    private bool StartCompound(BozjaActor actor, BozjaRule rule)
    {
        if (!IsCompound) return false;
        var cast = actor.Cast!;
        if (rule.Kind == BozjaRuleKind.CompoundTransfer)
        {
            // Separate offsets are added to the raw NPC remaining time before
            // DateTime conversion, preserving the source's single AddSeconds.
            CompoundTransfers.Start(cast.ActionId, actor.Actor.Position, cast.Location, cast.Rotation ?? 0,
                Activation(actor), Activation(actor, .6d));
            return true;
        }
        if (rule.Kind == BozjaRuleKind.CompoundKnockback)
        {
            if (rule.Component == "ThreePartsDisdainKnockback")
                CompoundDisdain.Start(cast.ActionId, Actors.GetValueOrDefault(cast.TargetId), Activation(actor));
            return true;
        }
        if (rule.Component == "ThreePartsDisdainStack")
        {
            if (Actors.GetValueOrDefault(cast.TargetId) is { } target)
                Casts.Add(new(++serial, rule, actor, default, 0, Activation(actor)) { Target = target });
            return true;
        }
        return rule.Component is "EnergyCompression" or "FourPartsResolveCircle" or "FourPartsResolveRect";
    }

    private bool FinishCompound(BozjaRule rule, ReplayCast cast)
        => IsCompound && (rule.Kind is BozjaRuleKind.CompoundTransfer or BozjaRuleKind.CompoundKnockback
            || rule.Component is "EnergyCompression" or "ThreePartsDisdainStack" or "FourPartsResolveCircle" or "FourPartsResolveRect");

    private void CompoundFinish(ReplayCast cast)
    {
        if (IsCompound && Active && AlliancePhase == 1) CompoundTransfers.Finish(cast.ActionId);
    }

    private void CompoundEffect(uint action)
    {
        if (!IsCompound) return;
        if (AlliancePhase == 0)
        {
            if (action == 21461) CompoundPhaseKnockback = null;
            return;
        }
        CompoundTransfers.Effect(action);
        CompoundDisdain.Effect(action);
        if (action == 20893) Casts.RemoveAll(c => c.Rule.Component == "ThreePartsDisdainStack");
        if (action == 20895)
        {
            var first = Casts.FindIndex(c => c.Rule.Component == "FourPartsResolveCircle");
            if (first >= 0) Casts.RemoveAt(first);
        }
        if (action == 20896)
        {
            var first = SeekerBaits.FindIndex(c => c.Rule.Component == "FourPartsResolveRect");
            if (first >= 0) SeekerBaits.RemoveAt(first);
        }
        SyncCompoundTowers();
    }

    private void CompoundIcon(BozjaActor actor, uint icon)
    {
        if (!IsCompound || !Active || AlliancePhase != 1 || icon is < 79 or > 82) return;
        if (CompoundBoss == null) throw new NullReferenceException("FourPartsResolve requires the original Compound2P actor");
        var delay = icon switch { 79 => 7.5d, 80 => 8.8d, 81 => 12.2d, _ => 13.6d };
        var circle = icon is 79 or 81;
        var rule = Definition.Rules.Single(r => r.Component == (circle ? "FourPartsResolveCircle" : "FourPartsResolveRect"));
        if (circle)
            Casts.Add(new(++serial, rule, CompoundBoss, default, 0, Now.AddSeconds(delay)) { Target = actor });
        else SeekerBaits.Add(new(++serial, rule, CompoundBoss, actor, 0, Now.AddSeconds(delay)));
    }

    private BozjaCast CompoundView(CompoundTransferAoe aoe, BozjaRule rule)
    {
        if (!compoundViews.TryGetValue(aoe, out var view))
            compoundViews.Add(aoe, view = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation) { ShapeOverride = aoe.Shape });
        return view with { Origin = aoe.Origin, Rotation = aoe.Rotation, Activation = aoe.Activation };
    }

    private IEnumerable<BozjaAoe> CompoundVisible(BozjaRule rule)
    {
        if (!IsCompound || rule.Kind != BozjaRuleKind.CompoundTransfer) yield break;
        var list = rule.Component switch
        {
            "PrimeBladeTransfer" => CompoundTransfers.Blades,
            "RelentlessSpiralTransfer" => CompoundTransfers.Spirals,
            _ => CompoundTransfers.MovedLasers != 0 ? CompoundTransfers.Lasers : [],
        };
        foreach (var aoe in list) yield return new(CompoundView(aoe, rule), false, true);
    }

    private void SyncCompoundTowers()
    {
        if (!IsCompound || AlliancePhase != 1) return;
        var rule = Definition.Rules.Single(r => r.Component == "EnergyCompression");
        Casts.RemoveAll(c => c.Rule == rule);
        foreach (var tower in CompoundTransfers.Towers) Casts.Add(CompoundView(tower, rule));
    }

    private Vector3 TowerNavigationOrigin(BozjaCast tower)
        => IsCompound && CompoundTransfers.Towers.FirstOrDefault(t => compoundViews.GetValueOrDefault(t)?.Generation == tower.Generation) is { } original
            ? original.InitialOrigin : tower.Origin;

    internal IEnumerable<(int Slot, BozjaActor Actor, bool Danger)> CompoundPriorityPlayers(BozjaActor viewer)
    {
        if (!IsCompound || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            var danger = ActiveRules.Where(r => r.Kind == BozjaRuleKind.Spread).Any(r => Spreads(r).Any(c => ReferenceEquals(c.Target, actor)));
            if (danger || Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Stack && ReferenceEquals(c.Target, actor))
                || ActiveRules.Where(r => r.Kind == BozjaRuleKind.CircleBait).Any(r => CircleBaits(r).Any(c => ReferenceEquals(c.Target, actor)))
                || SeekerBaits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor)))
                yield return (member.Slot, actor, danger);
        }
    }

    internal BozjaActor? CompoundDrawEnemy()
        => HasCompoundDrawing && (AlliancePhase == 1 ? CompoundBoss : Primary) is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
            ? actor : null;

    internal Vector3 CompoundMarkerPoint(Vector3 position)
        => new(Math.Clamp(position.X, Center.X - 30, Center.X + 30), 0, Math.Clamp(position.Z, Center.Z - 30, Center.Z + 30));

    internal IEnumerable<(CompoundKnockback Knockback, Vector3 From, Vector3 To)> CompoundMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsCompound || !Active || rule.Kind != BozjaRuleKind.CompoundKnockback) yield break;
        var knocks = rule.Component == "MechanicalLacerationPhaseChange"
            ? CompoundPhaseKnockback is { } phase ? new[] { phase } : []
            : CompoundDisdain.Knockbacks(viewer, CompoundBoss);
        var from = viewer.Actor.Position with { Y = 0 };
        foreach (var knockback in knocks)
        {
            Vector3 direction;
            if (knockback.Direction is { } rotation)
            {
                var (sin, cos) = Math.SinCos(rotation);
                direction = new((float)sin, 0, (float)cos);
            }
            else
            {
                var delta = from - knockback.Origin;
                var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                if (length == 0) continue;
                var inverse = 1f / length;
                direction = new(delta.X * inverse, 0, delta.Z * inverse);
            }
            var to = from + knockback.Distance * direction;
            yield return (knockback, from, to);
            from = to;
        }
    }

    private IEnumerable<BozjaZone> CompoundNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsCompound) yield break;
        foreach (var aoe in CompoundVisible(rule))
            yield return new($"compound/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Kind != BozjaRuleKind.CompoundKnockback) yield break;
        if (rule.Component == "MechanicalLacerationPhaseChange")
        {
            if (CompoundPhaseKnockback is { } kb)
                yield return new("compound/phase/knockback", rule.Component, kb.Activation,
                    new CompoundKnockbackTemplate(Center, kb.Origin, 10, 28), Center, 0);
            yield break;
        }
        var knocks = CompoundDisdain.Knockbacks(viewer, CompoundBoss);
        if (knocks.Length == 0) yield break;
        var first = knocks[0];
        var distance = CompoundDisdain.NumCasts < 2 ? 8f : 12f;
        var (sin, cos) = Math.SinCos(first.Direction!.Value);
        var displacement = distance * new Vector3((float)sin, 0, (float)cos);
        var shape = ReferenceEquals(CompoundDisdain.Target, viewer)
            ? new CompoundKnockbackTemplate(Center, first.Origin, 28 - CompoundDisdain.NumCasts * 8, 29)
            : new CompoundKnockbackTemplate(Center, first.Origin, 0, 0, displacement, first.Origin + displacement);
        yield return new("compound/disdain/knockback", rule.Component, first.Activation.AddSeconds(1d), shape, Center, 0);
    }
}
