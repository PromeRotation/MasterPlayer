using System.Numerics;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsRoleDefense => RoleDefenseCatalog.Definitions.Any(d => d.Key == Definition.Key);
    internal bool IsDreams => IsRoleDefense && Definition.PrimaryOid is 0x4481 or 0x44A1;
    internal bool IsMightiest => Definition.Key == "TheMightiestShield";
    internal MightiestNeedleGun DefenseNeedles { get; private set; } = new();
    internal Dictionary<ulong, int> DefenseFractures { get; } = [];
    internal List<(BozjaActor Player, BozjaActor Enemy)> DefenseTethers { get; } = [];
    internal ulong DefenseTetheredSlots { get; private set; }
    internal DateTime DefenseInterceptActivation { get; private set; }
    internal int DefenseTowerSoakers { get; private set; } = 1;

    private void ClearRoleDefense()
    {
        if (!IsRoleDefense) return;
        DefenseNeedles = new();
        DefenseFractures.Clear();
        DefenseTethers.Clear();
        DefenseTetheredSlots = 0;
        DefenseInterceptActivation = default;
        DefenseTowerSoakers = 1;
        SeekerBaits.Clear();
        DelayedHits.Clear();
    }

    private bool StartRoleDefense(BozjaActor actor, BozjaRule rule)
    {
        if (!IsRoleDefense) return false;
        var cast = actor.Cast!;
        if (IsMightiest && rule.Component == "HomingLaser")
        {
            if (cast.ActionId == 38622)
                SeekerBaits.Add(new(++serial, rule, actor,
                    Actors.GetValueOrDefault(cast.TargetId) ?? throw new InvalidOperationException("HomingLaser target unavailable."),
                    0, Now.AddSeconds(5.7d)));
            return true;
        }
        if (rule.Kind != BozjaRuleKind.Artillery) return false;
        if (rule.Component == "AethericBurst" && cast.ActionId == 39047)
            ControlRaidwide = Activation(actor, .9f);
        if (rule.Component == "Daggerflight" && cast.ActionId == 39052)
            DefenseInterceptActivation = Activation(actor, .2d);
        if (rule.Component == "NeedleGunOilShower")
            DefenseNeedles.Start(cast.ActionId, cast.Location, cast.Rotation ?? 0, Activation(actor));
        return true;
    }

    private bool FinishRoleDefense(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (!IsRoleDefense) return false;
        if (rule.Component == "HomingLaser") return true;
        if (rule.Kind != BozjaRuleKind.Artillery) return false;
        if (rule.Component == "NeedleGunOilShower") DefenseNeedles.Finish(cast.ActionId);
        return true;
    }

    private void RoleDefenseEffect(BozjaActor actor, uint action)
    {
        if (!IsRoleDefense) return;
        if (IsMightiest && action == 38624) SeekerBaits.Clear();
        if (!IsDreams) return;
        if (action == 39049) ControlRaidwide = default;
        if (action == 39050) ControlShield = null;
        if (action == 38329)
        {
            var rule = Definition.Rules.Single(r => r.Component == "CradleOfTheSleepless");
            ControlShield = new(++serial, rule, actor, actor.Actor.Position with { Y = 0 },
                actor.Actor.Rotation + 180f * (MathF.PI / 180f), default)
                { ShapeOverride = new FanTemplate(8, 2f * (60f * (MathF.PI / 180f))) };
        }
    }

    private void RoleDefenseStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsMightiest || status.Id is not (4036 or 4037 or 4039)) return;
        if (!gain) { DefenseFractures.Remove(actor.Actor.Id); return; }
        if (actor.Actor.Oid is not (0x43E1 or 0x43E4)) return;
        var sides = status.Id == 4036 ? 7 : status.Id == 4037 ? 11 : 13;
        DefenseFractures[actor.Actor.Id] = sides << 4 | DefenseFractures.GetValueOrDefault(actor.Actor.Id) & 15;
    }

    private void RoleDefenseTether(BozjaActor source, (uint Id, ulong Target) tether, bool remove)
    {
        if (!Active || !IsDreams || tether.Id is not (84 or 17)
            || !Actors.TryGetValue(tether.Target, out var target)) return;
        var sourceInParty = Party.Any(p => p.EntityId == source.Actor.Id);
        var player = sourceInParty ? source : target;
        var enemy = sourceInParty ? target : source;
        var slot = Party.OrderBy(p => p.Slot).FirstOrDefault(p => p.EntityId == player.Actor.Id)?.Slot ?? -1;
        if (remove) DefenseTethers.Remove((player, enemy));
        else DefenseTethers.Add((player, enemy));
        if (slot is >= 0 and < 64)
        {
            if (remove) DefenseTetheredSlots &= ~(1UL << slot);
            else DefenseTetheredSlots |= 1UL << slot;
        }
    }

    private void UpdateRoleDefense()
    {
        if (Active && IsDreams)
            DefenseTowerSoakers = Casts.Any(c => c.Rule.Component == "AetherialExposure" && c.Target is { Actor.Dead: false }) ? 0 : 1;
    }

    private IEnumerable<BozjaAoe> RoleDefenseVisible(BozjaRule rule)
    {
        if (!IsRoleDefense) yield break;
        if (rule.Component == "CradleOfTheSleepless" && ControlShield is { } shield)
            yield return new(shield, false, true, true);
        if (rule.Component == "NeedleGunOilShower")
            foreach (var aoe in DefenseNeedles.Visible)
            {
                if (!controlViews.TryGetValue(aoe, out var cast))
                    controlViews.Add(aoe, cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                        { ShapeOverride = aoe.Shape });
                yield return new(cast, aoe.Danger, aoe.Risky);
            }
        if (rule.Component == "MagitekMissile")
            foreach (var actor in ControlEnemies(0x43C8).Where(a => !a.Actor.Dead))
                yield return new(new(-actor.BirthOrder, rule, actor, actor.Actor.Position with { Y = 0 },
                    actor.Actor.Rotation, default) { ShapeOverride = new BozjaCapsuleTemplate(3, 5) }, false, true);
    }

    private IEnumerable<BozjaHint> RoleDefenseHints(BozjaActor viewer, BozjaRule rule)
    {
        if (IsDreams && rule.Component == "CradleOfTheSleepless" && ControlShield is { } shield)
            yield return new("Go behind shield or duty fails!", !shield.Contains(viewer.Actor.Position));
        var slot = Party.OrderBy(p => p.Slot).FirstOrDefault(p => p.EntityId == viewer.Actor.Id)?.Slot ?? -1;
        if (IsDreams && rule.Component == "Daggerflight" && DefenseTethers.Count != 0
            && (slot is < 0 or >= 64 || (DefenseTetheredSlots & 1UL << slot) == 0))
            yield return new("Grab the tether!");
        if (IsMightiest && rule.Component == "Fractures"
            && Actors.GetValueOrDefault(viewer.Actor.TargetId) is { } target
            && ControlEnemies(0x43E1).Concat(ControlEnemies(0x43E4)).Contains(target)
            && !target.Actor.Dead && target.Actor.Targetable
            && DefenseFractures.TryGetValue(target.Actor.Id, out var state))
        {
            var delta = viewer.Actor.Position - target.Actor.Position;
            var reciprocal = 1f / MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            var (sin, cos) = Math.SinCos(target.Actor.Rotation);
            var forward = delta.X * reciprocal * (float)sin + delta.Z * reciprocal * (float)cos;
            var left = delta.X * reciprocal * (float)cos - delta.Z * reciprocal * (float)sin;
            var side = forward > .7071067f ? 1 : forward < -.7071067f ? 2 : left > 0 ? 4 : 8;
            if (((state | state >> 4) & side) != 0) yield return new("Attack target from unshielded side!");
        }
    }

    private IEnumerable<BozjaZone> RoleDefenseNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (IsDreams && rule.Component == "CradleOfTheSleepless" && ControlShield is { } shield)
        {
            var interior = new BozjaZone("shield", rule.Component, default, shield.Shape, shield.Origin, shield.Rotation);
            yield return new("defense/shield", rule.Component, default, new RoleDefenseShelterTemplate(interior, Center, SampleRadius), Center, 0);
        }
        if (IsDreams && rule.Component == "Daggerflight" && DefenseTethers.Count != 0)
        {
            var target = ControlEnemies(0x447D)[0];
            var source = Primary!;
            var delta = source.Actor.Position - target.Actor.Position;
            var distance = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            var reciprocal = distance > 0 ? 1f / distance : 0;
            var from = target.Actor.Position + (target.Actor.HitboxRadius + .1f)
                * new Vector3(delta.X * reciprocal, 0, delta.Z * reciprocal);
            var length = Vector2.Distance(new(from.X, from.Z), new(source.Actor.Position.X, source.Actor.Position.Z));
            if (float.IsFinite(length) && length > 0)
            {
                var interior = new BozjaZone("intercept", rule.Component, DefenseInterceptActivation,
                    RayRectangleTemplate.Symmetric(1, length), from, MathF.Atan2(delta.X, delta.Z));
                yield return new("defense/intercept", rule.Component, DefenseInterceptActivation,
                    new RoleDefenseShelterTemplate(interior, Center, SampleRadius, source.Actor.Position), Center, 0, Goal: true);
            }
        }
        if (IsMightiest && rule.Component == "Fractures" && DefenseFractures.Count != 0)
        {
            var first = DefenseFractures.First();
            var actor = Actors[first.Key];
            var offset = first.Value == 7 << 4 ? -90f : first.Value == 11 << 4 ? 90f : 180f;
            var interior = new BozjaZone("fracture", rule.Component, default,
                new PtDonutSectorTemplate(actor.Actor.HitboxRadius, 20, 2f * (20f * (MathF.PI / 180f))),
                actor.Actor.Position, actor.Actor.Rotation + offset * (MathF.PI / 180f));
            yield return new("defense/fracture", rule.Component, default,
                new RoleDefenseShelterTemplate(interior, Center, SampleRadius), Center, 0);
        }
        if (IsMightiest && rule.Component == "MagitekMissile")
            foreach (var actor in ControlEnemies(0x43C8).Where(a => !a.Actor.Dead))
            {
                var origin = actor.Actor.Position with { Y = 0 };
                foreach (var (length, time) in new[] { (2.5f, Now.AddSeconds(1.1d)), (5f, Now.AddSeconds(3d)),
                    (10f, Now.AddSeconds(10d)), (15f, DateTime.MaxValue) })
                    yield return new($"defense/missile/{actor.BirthOrder}/{length}", rule.Component, time,
                        new BozjaCapsuleTemplate(3, length), origin, actor.Actor.Rotation);
                yield return new($"defense/missile/{actor.BirthOrder}/obstacle", rule.Component, default,
                    new CircleTemplate(3), origin, 0, Obstacle: true);
            }
    }

    internal IEnumerable<(BozjaActor Player, BozjaActor Enemy, bool Safe)> DefenseTetherLines()
        => IsDreams && Active ? DefenseTethers.Select(t => (t.Player, t.Enemy,
            Party.Any(p => Actors.GetValueOrDefault(p.EntityId) == t.Player))) : [];

    internal IEnumerable<BozjaActor> DefenseParryActors()
        => IsMightiest ? ControlEnemies(0x43E1).Concat(ControlEnemies(0x43E4))
            .Where(a => a.Actor.Targetable && !a.Actor.Dead) : [];

    internal IEnumerable<(string Key, Vector3[] Points)> DefenseParryArcs()
    {
        foreach (var actor in DefenseParryActors())
        {
            var state = DefenseFractures.GetValueOrDefault(actor.Actor.Id);
            foreach (var (side, offset) in new[] { (1, 0f), (2, 180f), (4, 90f), (8, 270f) })
                if (((state | state >> 4) & side) != 0)
                    yield return ($"defense/parry/{actor.BirthOrder}/{side}", Enumerable.Range(0, 17).Select(i =>
                        GeometryHelper.PointFromRotationDistanceXZ(actor.Actor.Position,
                            actor.Actor.Rotation + (offset - 45f + i * 90f / 16) * (MathF.PI / 180f), 1.5f)).ToArray());
        }
    }

    private int TowerMinimum(BozjaCast tower) => IsDreams ? DefenseTowerSoakers : tower.Rule.TowerMinSoakers;
    private int TowerMaximum(BozjaCast tower) => IsDreams ? DefenseTowerSoakers : tower.Rule.TowerMaxSoakers;
}
