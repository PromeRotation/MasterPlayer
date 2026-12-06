using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsTyrantNormal => Definition == TyrantNormalCatalog.Definition;
    internal bool HasTyrantDrawing => IsTyrantNormal && !Completed && Primary != null;

    private static readonly GeometryTemplate TyrantCrownRect = new RectangleTemplate(12, 40);
    private static readonly GeometryTemplate TyrantMaelstromCircle = new CircleTemplate(5);
    private static readonly GeometryTemplate TyrantGustCone = new FanTemplate(60, 45f * (MathF.PI / 180f));
    private static readonly GeometryTemplate TyrantAvalancheRect = RayRectangleTemplate.Symmetric(40, 40);
    private static readonly GeometryTemplate TyrantWallOfFireRect = RayRectangleTemplate.Symmetric(6, 60);
    private static readonly GeometryTemplate TyrantCircle4 = new CircleTemplate(4);
    private static readonly GeometryTemplate TyrantCircle6 = new CircleTemplate(6);

    private float tyrantRadius = 20;
    private readonly List<BozjaCast> tyrantCrown = [];
    private readonly List<BozjaCast> tyrantVoidSpreads = [];
    private int tyrantVoidNumCasts;
    private BozjaActor? tyrantRawTankSource, tyrantRawTankTarget;
    private DateTime tyrantRawTankActivation;
    private BozjaActor? tyrantWallTankSource, tyrantWallTankTarget;
    private DateTime tyrantWallTankActivation;
    private readonly List<BozjaCast> tyrantRawSpreads = [];
    private readonly List<BozjaCast> tyrantMaelstroms = [];
    private readonly List<BozjaCast> tyrantGusts = [];
    private readonly List<BozjaCast> tyrantMassiveStacks = [];
    private readonly List<(BozjaActor Player, BozjaActor Enemy)> tyrantTethers = [];
    private DateTime tyrantTetherActivation;
    private readonly List<(BozjaCast Safezone, Vector3 Origin)> tyrantDoubleSight = [];
    private readonly List<(BozjaCast Safezone, Vector3 Origin)> tyrantHiddenSight = [];
    private readonly List<BozjaCast> tyrantFlatliner = [];
    private readonly List<BozjaCast> tyrantFlatlinerKb = [];
    private readonly List<BozjaCast> tyrantExplosionTowers = [];
    private readonly List<BozjaCast> tyrantAvalanche = [];
    private readonly List<BozjaCast> tyrantHeartbreakTowers = [];

    private BozjaRule TyrantRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private static float TyrantExtraCastTime(uint actionId) => actionId switch
    {
        46016 or 46053 or 46079 => 1.0f,
        46033 => 0.7f,
        46043 or 46056 => 2.0f,
        46065 or 46069 => 9.5f,
        _ => 0f,
    };

    private void ClearTyrantNormal()
    {
        tyrantRadius = 20;
        tyrantCrown.Clear();
        tyrantVoidSpreads.Clear();
        tyrantVoidNumCasts = 0;
        tyrantRawTankSource = tyrantRawTankTarget = null;
        tyrantRawTankActivation = default;
        tyrantWallTankSource = tyrantWallTankTarget = null;
        tyrantWallTankActivation = default;
        tyrantRawSpreads.Clear();
        tyrantMaelstroms.Clear();
        tyrantGusts.Clear();
        tyrantMassiveStacks.Clear();
        tyrantTethers.Clear();
        tyrantTetherActivation = default;
        tyrantDoubleSight.Clear();
        tyrantHiddenSight.Clear();
        tyrantFlatliner.Clear();
        tyrantFlatlinerKb.Clear();
        tyrantExplosionTowers.Clear();
        tyrantAvalanche.Clear();
        tyrantHeartbreakTowers.Clear();
    }

    private void TyrantCreated(BozjaActor actor)
    {
        if (!IsTyrantNormal || !Active || actor.Actor.Oid != 0x4AEB) return;
        tyrantMaelstroms.Add(new(++serial, TyrantRule("Maelstrom"), actor, actor.Actor.Position with { Y = 0 }, 0, default)
        {
            ShapeOverride = TyrantMaelstromCircle,
        });
    }

    private void TyrantDestroyed(BozjaActor actor)
    {
        if (!IsTyrantNormal || actor.Actor.Oid != 0x4AEB) return;
        tyrantMaelstroms.Clear();
    }

    private void TyrantIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsTyrantNormal || !Active || Primary == null) return;
        switch (icon)
        {
            case 630:
                tyrantVoidSpreads.Add(new(++serial, TyrantRule("VoidStardust"), actor, actor.Actor.Position, 0, Now.AddSeconds(4.7f))
                {
                    Target = actor,
                    ShapeOverride = TyrantCircle4,
                });
                break;
            case 600:
                tyrantRawTankSource = Primary;
                tyrantRawTankTarget = actor;
                tyrantRawTankActivation = Now.AddSeconds(5.1d);
                break;
            case 311:
                tyrantRawSpreads.Add(new(++serial, TyrantRule("RawSteelSpreads"), actor, actor.Actor.Position, 0, Now)
                {
                    Target = actor,
                    ShapeOverride = TyrantCircle6,
                });
                break;
            case 318:
                tyrantMassiveStacks.Add(new(++serial, TyrantRule("MassiveMeteor"), actor, actor.Actor.Position, 0, Now)
                {
                    Target = actor,
                    ShapeOverride = TyrantCircle6,
                });
                break;
            case 598:
                tyrantWallTankSource = Primary;
                tyrantWallTankTarget = actor;
                tyrantWallTankActivation = Now.AddSeconds(5.1d);
                break;
        }
    }

    private void TyrantTether(BozjaActor source, (uint Id, ulong Target) tether, bool untether)
    {
        if (!IsTyrantNormal || !Active || tether.Id != 356) return;
        if (Actors.GetValueOrDefault(tether.Target) is not { } targetActor) return;
        var sourceIsParty = Members().Contains(source);
        var (player, enemy) = sourceIsParty ? (source, targetActor) : (targetActor, source);
        if (untether)
        {
            tyrantTethers.Remove((player, enemy));
            return;
        }
        tyrantTethers.Add((player, enemy));
        if (tyrantTetherActivation == default)
            tyrantTetherActivation = Now;
    }

    private List<BozjaActor> TyrantLivingComets()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x4AE9 && !a.Actor.Dead).OrderBy(a => a.BirthOrder).ToList();

    private void AddTyrantSight(List<(BozjaCast Safezone, Vector3 Origin)> targetList, BozjaRule rule, BozjaActor caster)
    {
        var origin = caster.Cast!.Location with { Y = 0 };
        var blockers = TyrantLivingComets();
        if (blockers.Count == 0) return;
        var safezone = new BozjaCast(++serial, rule, caster, Center, 0, Activation(caster))
        {
            ShapeOverride = new BozjaMeteorTemplate(new(Center, origin, blockers, 60f, excludeHitboxes: false, sourceIndexedDistance: true)),
        };
        targetList.Add((safezone, origin));
    }

    private bool StartTyrantNormal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsTyrantNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "CrownOfArcadia" when spell.ActionId == 46006:
                tyrantCrown.Add(new(++serial, rule, actor, new(74, 0, 100), 0, default) { ShapeOverride = TyrantCrownRect });
                tyrantCrown.Add(new(++serial, rule, actor, new(126, 0, 100), 0, default) { ShapeOverride = TyrantCrownRect });
                break;
            case "VoidStardust" when spell.ActionId == 46024:
                tyrantVoidNumCasts = 0;
                break;
            case "PowerfulGust" when spell.ActionId == 46041:
                tyrantGusts.Add(new(++serial, rule, actor, spell.Location with { Y = 0 },
                    spell.Rotation ?? actor.Actor.Rotation, default) { ShapeOverride = TyrantGustCone });
                break;
            case "DoubleTyrannhilation" when spell.ActionId == 46053:
                AddTyrantSight(tyrantDoubleSight, rule, actor);
                break;
            case "HiddenTyrannhilation" when spell.ActionId == 46215:
                AddTyrantSight(tyrantHiddenSight, rule, actor);
                break;
            case "Flatliner" when spell.ActionId == 46056:
                tyrantFlatliner.Add(new(++serial, rule, actor, spell.Location with { Y = 0 },
                    spell.Rotation ?? actor.Actor.Rotation, default) { ShapeOverride = TyrantCrownRect });
                break;
            case "FlatlinerKnockUp" when spell.ActionId == 47759:
                tyrantFlatlinerKb.Add(new(++serial, rule, actor, spell.Location with { Y = 0 },
                    spell.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                break;
            case "ExplosionTower" when spell.ActionId == 46061:
                tyrantExplosionTowers.Add(new(++serial, rule, actor, spell.Location with { Y = 0 }, 0, default)
                {
                    ShapeOverride = TyrantCircle4,
                });
                break;
            case "ArcadionAvalanche" when spell.ActionId == 46069:
                tyrantAvalanche.Add(new(++serial, rule, actor, spell.Location with { Y = 0 },
                    spell.Rotation ?? actor.Actor.Rotation, default) { ShapeOverride = TyrantAvalancheRect });
                break;
            case "HeartbreakKick":
                if (spell.ActionId == 46079)
                    tyrantHeartbreakTowers.Add(new(++serial, rule, actor, spell.Location with { Y = 0 }, 0, Activation(actor))
                    {
                        ShapeOverride = TyrantCircle4,
                    });
                else if (spell.ActionId == 46057)
                {
                    var pos = spell.Location with { Y = 0 };
                    tyrantHeartbreakTowers.RemoveAll(t => DistanceSquared(t.Origin, pos) < 1f);
                }
                break;
        }
        return true;
    }

    private bool FinishTyrantNormal(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsTyrantNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        switch (rule.Component)
        {
            case "CrownOfArcadia" when spell.ActionId == 46006:
                tyrantCrown.Clear();
                break;
            case "DoubleTyrannhilation" when spell.ActionId == 46053:
                if (tyrantDoubleSight.Count != 0) tyrantDoubleSight.RemoveAt(0);
                break;
            case "HiddenTyrannhilation" when spell.ActionId == 46215:
                if (tyrantHiddenSight.Count != 0) tyrantHiddenSight.RemoveAt(0);
                break;
            case "FlatlinerKnockUp" when spell.ActionId == 47759:
                tyrantFlatlinerKb.RemoveAll(c => ReferenceEquals(c.Source, actor));
                break;
            case "ArcadionAvalanche" when spell.ActionId == 46006:
                tyrantAvalanche.Clear();
                break;
        }
        return true;
    }

    private void TyrantEffect(BozjaActor? caster, uint action, ulong target)
    {
        if (!IsTyrantNormal || !Active) return;
        switch (action)
        {
            case 46026 or 46027:
                ++tyrantVoidNumCasts;
                break;
            case 46017:
                tyrantRawTankSource = tyrantRawTankTarget = null;
                break;
            case 46018:
                RemoveSpreadOrStack(tyrantRawSpreads, target);
                break;
            case 46041 when tyrantGusts.Count != 0:
                tyrantGusts.RemoveAt(0);
                break;
            case 46051:
                RemoveSpreadOrStack(tyrantMassiveStacks, target);
                break;
            case 46048:
                tyrantTetherActivation = default;
                break;
            case 46056:
                tyrantRadius = 26;
                Arena = new RectangleGeometry(Center, 0, 52, 40);
                break;
            case 46006:
                tyrantRadius = 20;
                Arena = new RectangleGeometry(Center, 0, 40, 40);
                tyrantFlatliner.Clear();
                break;
            case 46061:
                tyrantExplosionTowers.Clear();
                break;
            case 46074:
                tyrantWallTankSource = tyrantWallTankTarget = null;
                break;
        }
        if (tyrantVoidNumCasts >= 16)
            tyrantVoidSpreads.RemoveAll(s => s.Target!.Actor.Id == target);

        static void RemoveSpreadOrStack(List<BozjaCast> list, ulong targetId)
        {
            var idx = list.FindIndex(s => s.Target!.Actor.Id == targetId);
            if (idx >= 0) list.RemoveAt(idx);
            else list.Clear();
        }
    }

    private void UpdateTyrantNormal()
    {
        if (!IsTyrantNormal) return;
        tyrantVoidSpreads.RemoveAll(s => s.Target!.Actor.Dead);
        tyrantRawSpreads.RemoveAll(s => s.Target!.Actor.Dead);
        tyrantMassiveStacks.RemoveAll(s => s.Target!.Actor.Dead);
    }

    private IEnumerable<BozjaAoe> TyrantVisible(BozjaRule rule)
    {
        if (!IsTyrantNormal) yield break;
        switch (rule.Component)
        {
            case "CrownOfArcadia":
                foreach (var aoe in tyrantCrown) yield return new(aoe, false, true);
                break;
            case "Maelstrom":
                foreach (var aoe in tyrantMaelstroms) yield return new(aoe, false, true);
                break;
            case "PowerfulGust":
                foreach (var aoe in tyrantGusts) yield return new(aoe, false, true);
                break;
            case "DoubleTyrannhilation":
                if (tyrantDoubleSight.Count != 0)
                    yield return new(tyrantDoubleSight[0].Safezone, false, true, true);
                break;
            case "HiddenTyrannhilation":
                if (tyrantHiddenSight.Count != 0)
                    yield return new(tyrantHiddenSight[0].Safezone, false, true, true);
                break;
            case "Flatliner":
                foreach (var aoe in tyrantFlatliner) yield return new(aoe, false, true);
                break;
            case "ArcadionAvalanche":
                foreach (var aoe in tyrantAvalanche) yield return new(aoe, false, true);
                break;
        }
    }

    internal BozjaCast? TyrantTankArea(BozjaRule rule)
    {
        if (!IsTyrantNormal || !Active) return null;
        if (rule.Component == "RawSteelTankBuster" && tyrantRawTankSource != null && tyrantRawTankTarget != null)
            return new(-1, rule, tyrantRawTankSource, tyrantRawTankTarget.Actor.Position, 0, tyrantRawTankActivation)
            {
                Target = tyrantRawTankTarget,
                ShapeOverride = TyrantCircle6,
            };
        if (rule.Component == "GreatWallOfFire" && tyrantWallTankSource != null && tyrantWallTankTarget != null)
        {
            var from = tyrantWallTankSource.Actor.Position;
            var to = tyrantWallTankTarget.Actor.Position;
            return new(-1, rule, tyrantWallTankSource, from,
                MathF.Atan2(to.X - from.X, to.Z - from.Z), tyrantWallTankActivation)
            {
                Target = tyrantWallTankTarget,
                ShapeOverride = TyrantWallOfFireRect,
            };
        }
        return null;
    }

    internal IEnumerable<(BozjaActor Enemy, BozjaActor Target, BozjaCast Area)> TyrantTetherViews(BozjaRule rule)
    {
        if (!IsTyrantNormal || !Active || rule.Component != "ForegoneFatality") yield break;
        foreach (var (player, enemy) in tyrantTethers)
            yield return (enemy, player, new(-1, rule, enemy, player.Actor.Position, 0, tyrantTetherActivation)
            {
                ShapeOverride = TyrantCircle6,
            });
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> TyrantMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsTyrantNormal || !Active) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        if (rule.Component == "FlatlinerKnockUp")
        {
            foreach (var cast in tyrantFlatlinerKb)
            {
                var dx = from.X - cast.Origin.X;
                var dz = from.Z - cast.Origin.Z;
                var lenSq = dx * dx + dz * dz;
                if (lenSq <= 0) continue;
                var inv = 15f / MathF.Sqrt(lenSq);
                yield return (from, from + new Vector3(dx * inv, 0, dz * inv));
            }
        }
        else if (rule.Component == "ExplosionKnockUp")
        {
            foreach (var tower in tyrantExplosionTowers)
            {
                if (WindImmune(viewer, tower.Activation)) continue;
                var dx = from.X - tower.Origin.X;
                var dz = from.Z - tower.Origin.Z;
                var lenSq = dx * dx + dz * dz;
                if (lenSq > 16f) continue;
                if (lenSq <= 0) continue;
                var inv = 25f / MathF.Sqrt(lenSq);
                yield return (from, from + new Vector3(dx * inv, 0, dz * inv));
            }
        }
    }

    private IEnumerable<BozjaHint> TyrantHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsTyrantNormal) yield break;
        switch (rule.Component)
        {
            case "VoidStardust":
                foreach (var h in UniformSpreadHints(viewer, tyrantVoidSpreads, 4f)) yield return h;
                break;
            case "RawSteelSpreads":
                foreach (var h in UniformSpreadHints(viewer, tyrantRawSpreads, 6f)) yield return h;
                break;
            case "MassiveMeteor":
                foreach (var h in UniformStackHints(viewer, tyrantMassiveStacks, 6f)) yield return h;
                break;
            case "RawSteelTankBuster" or "GreatWallOfFire":
                if (TyrantTankArea(rule) is { } tankArea && tankArea.Target is { } tankTarget)
                {
                    bool Inside(BozjaActor a) => tankArea.Contains(a.Actor.Position);
                    if (ReferenceEquals(viewer, tankTarget))
                        yield return new("Stack with other tanks or press invuln!", !AlthykMembers().Any(p =>
                            !p.Actor.Actor.Dead && !ReferenceEquals(p.Actor, viewer) && AlthykTank(p.Actor) && Inside(p.Actor)));
                    else if (AlthykTank(viewer)) yield return new("Stack with tank!", !Inside(viewer));
                    else yield return new("GTFO from tank!", Inside(viewer));
                }
                break;
            case "ForegoneFatality" when tyrantTethers.Count != 0:
                if (AlthykTank(viewer))
                {
                    if (!tyrantTethers.Any(t => ReferenceEquals(t.Player, viewer)))
                        yield return new("Grab the tether!");
                    else if (tyrantTethers.Any(t => !ReferenceEquals(t.Player, viewer))
                        && Members().Any(m => !ReferenceEquals(m, viewer)))
                        yield return new("GTFO from raid!");
                }
                else
                {
                    if (tyrantTethers.Any(t => ReferenceEquals(t.Player, viewer)))
                        yield return new("Hit by tankbuster");
                    if (tyrantTethers.Any(t => !ReferenceEquals(t.Player, viewer)
                        && DistanceSquared(t.Player.Actor.Position, viewer.Actor.Position) <= 36f))
                        yield return new("GTFO from tankbuster!");
                }
                break;
            case "DoubleTyrannhilation":
                if (tyrantDoubleSight.Count != 0 && !tyrantDoubleSight[0].Safezone.Contains(viewer.Actor.Position)
                    && DistanceSquared(tyrantDoubleSight[0].Origin, viewer.Actor.Position) < 3600f)
                    yield return new("Hide behind obstacle!");
                break;
            case "HiddenTyrannhilation":
                if (tyrantHiddenSight.Count != 0 && !tyrantHiddenSight[0].Safezone.Contains(viewer.Actor.Position)
                    && DistanceSquared(tyrantHiddenSight[0].Origin, viewer.Actor.Position) < 3600f)
                    yield return new("Hide behind obstacle!");
                break;
            case "ExplosionTower" when tyrantExplosionTowers.Count != 0:
                foreach (var h in TyrantGenericTowerHints(viewer, tyrantExplosionTowers, 1, 8)) yield return h;
                break;
            case "HeartbreakKick" when tyrantHeartbreakTowers.Count != 0:
                foreach (var h in TyrantGenericTowerHints(viewer, tyrantHeartbreakTowers, 1, 8)) yield return h;
                break;
            case "FlatlinerKnockUp":
                if (tyrantFlatlinerKb.Count != 0 && TyrantMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                    yield return new("About to be knocked into danger!");
                break;
            case "ExplosionKnockUp":
                if (tyrantExplosionTowers.Count != 0 && !WindImmune(viewer, tyrantExplosionTowers[0].Activation)
                    && TyrantMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                    yield return new("About to be knocked into danger!");
                break;
        }
    }

    private IEnumerable<BozjaHint> TyrantGenericTowerHints(BozjaActor viewer, List<BozjaCast> towers, int minSoakers, int maxSoakers)
    {
        var party = Party.Where(p => p.Slot is >= 0 and < 64)
            .Select(p => Actors.GetValueOrDefault(p.EntityId))
            .OfType<BozjaActor>().Where(a => !a.Destroyed && !a.Actor.Dead).ToArray();
        var numInTower = towers.Count(t => DistanceSquared(t.Origin, viewer.Actor.Position) <= 16f);
        if (numInTower > 1)
            yield return new("Multiple towers overlap!");
        else if (numInTower == 1)
        {
            var tower = towers.First(t => DistanceSquared(t.Origin, viewer.Actor.Position) <= 16f);
            var count = party.Count(a => DistanceSquared(tower.Origin, a.Actor.Position) <= 16f);
            yield return new("Soak the tower!", count > maxSoakers);
        }
        else if (towers.Any(t => party.Count(a => DistanceSquared(t.Origin, a.Actor.Position) <= 16f) < minSoakers))
        {
            var anyFree = towers.Any(t => party.Count(a => DistanceSquared(t.Origin, a.Actor.Position) <= 16f) < maxSoakers);
            yield return new("Soak the tower!", anyFree);
        }
    }

    private IEnumerable<string> TyrantGlobalHints(BozjaRule rule)
    {
        yield break;
    }

    private IEnumerable<BozjaZone> TyrantNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsTyrantNormal) yield break;
        switch (rule.Component)
        {
            case "CrownOfArcadia" or "Maelstrom" or "PowerfulGust" or "Flatliner" or "ArcadionAvalanche":
                foreach (var aoe in TyrantVisible(rule))
                    yield return new($"tyrant/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                        aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "DoubleTyrannhilation":
                if (tyrantDoubleSight.Count != 0)
                    yield return new($"tyrant/double/{tyrantDoubleSight[0].Safezone.Generation}", rule.Component,
                        tyrantDoubleSight[0].Safezone.Activation, tyrantDoubleSight[0].Safezone.Shape,
                        tyrantDoubleSight[0].Safezone.Origin, 0);
                break;
            case "HiddenTyrannhilation":
                if (tyrantHiddenSight.Count != 0)
                    yield return new($"tyrant/hidden/{tyrantHiddenSight[0].Safezone.Generation}", rule.Component,
                        tyrantHiddenSight[0].Safezone.Activation, tyrantHiddenSight[0].Safezone.Shape,
                        tyrantHiddenSight[0].Safezone.Origin, 0);
                break;
            case "VoidStardust":
                foreach (var z in UniformSpreadNavigation(viewer, "tyrant/voidspread", rule, tyrantVoidSpreads, 4f)) yield return z;
                break;
            case "RawSteelSpreads":
                foreach (var z in UniformSpreadNavigation(viewer, "tyrant/rawspread", rule, tyrantRawSpreads, 6f)) yield return z;
                break;
            case "MassiveMeteor":
                foreach (var z in UniformStackNavigation(viewer, "tyrant/massive", rule, tyrantMassiveStacks, 6f)) yield return z;
                break;
            case "RawSteelTankBuster" when TyrantTankArea(rule) is { Target: { } rawTarget }:
                if (!ReferenceEquals(viewer, rawTarget))
                {
                    if (AlthykTank(viewer))
                        yield return new("tyrant/rawtank/join", rule.Component, tyrantRawTankActivation,
                            null, default, 0, Join: [rawTarget.Actor.Position]);
                    else
                        yield return new("tyrant/rawtank/avoid", rule.Component, tyrantRawTankActivation,
                            TyrantCircle6, rawTarget.Actor.Position, 0);
                }
                else
                {
                    foreach (var member in Members().Where(m => !ReferenceEquals(m, rawTarget) && !AlthykTank(m)))
                        yield return new($"tyrant/rawtank/own/{member.BirthOrder}", rule.Component, tyrantRawTankActivation,
                            TyrantCircle6, member.Actor.Position, 0);
                }
                break;
            case "GreatWallOfFire" when TyrantTankArea(rule) is { Target: { } wallTarget } area:
                if (!ReferenceEquals(viewer, wallTarget))
                {
                    if (AlthykTank(viewer))
                        yield return new("tyrant/wall/join", rule.Component, area.Activation,
                            new MerchantSwordInvertedTemplate(area.Shape, area.Origin, area.Rotation), default, 0);
                    else
                        yield return new("tyrant/wall/avoid", rule.Component, area.Activation,
                            area.Shape, area.Origin, area.Rotation);
                }
                break;
            case "ForegoneFatality" when tyrantTethers.Count != 0:
                foreach (var (player, _) in tyrantTethers)
                {
                    if (!ReferenceEquals(player, viewer))
                        yield return new($"tyrant/tether/other/{player.BirthOrder}", rule.Component, tyrantTetherActivation,
                            TyrantCircle6, player.Actor.Position, 0);
                    else if (AlthykTank(player))
                    {
                        foreach (var member in Members().Where(m => !ReferenceEquals(m, player)))
                            yield return new($"tyrant/tether/own/{member.BirthOrder}", rule.Component, tyrantTetherActivation,
                                TyrantCircle6, member.Actor.Position, 0);
                    }
                }
                break;
            case "ExplosionTower" when tyrantExplosionTowers.Count != 0:
                foreach (var z in TyrantTowerNavigation("explosion", rule, tyrantExplosionTowers, 1, 8)) yield return z;
                break;
            case "HeartbreakKick" when tyrantHeartbreakTowers.Count != 0:
                foreach (var z in TyrantTowerNavigation("heartbreak", rule, tyrantHeartbreakTowers, 1, 8)) yield return z;
                break;
        }

        IEnumerable<BozjaZone> TyrantTowerNavigation(string prefix, BozjaRule towerRule, List<BozjaCast> towers, int minSoak, int maxSoak)
        {
            var party = Party.Where(p => p.Slot is >= 0 and < 64)
                .Select(p => Actors.GetValueOrDefault(p.EntityId))
                .OfType<BozjaActor>().Where(a => !a.Destroyed && !a.Actor.Dead).ToArray();
            var inTower = towers.Any(t => DistanceSquared(t.Origin, viewer.Actor.Position) <= 16f
                && party.Count(a => DistanceSquared(t.Origin, a.Actor.Position) <= 16f) is var c && c >= minSoak && c <= maxSoak);
            var join = new List<Vector3>();
            var avoid = new List<BozjaCast>();
            foreach (var t in towers)
            {
                var inside = DistanceSquared(t.Origin, viewer.Actor.Position) <= 16f;
                var c = party.Count(a => DistanceSquared(t.Origin, a.Actor.Position) <= 16f);
                var correct = c >= minSoak && c <= maxSoak;
                if (c < maxSoak || inside && correct) join.Add(t.Origin);
                else if (c > maxSoak || !inside && correct) avoid.Add(t);
            }
            if (join.Count > 0)
                yield return new($"tyrant/{prefix}/join", towerRule.Component, towers[0].Activation, null, default, 0,
                    join.ToArray(), JoinRadius: 4f);
            else if (!inTower)
                foreach (var t in avoid)
                    yield return new($"tyrant/{prefix}/avoid/{t.Generation}", towerRule.Component, towers[0].Activation,
                        TyrantCircle4, t.Origin, 0);
        }
    }

    private IEnumerable<BozjaDamage> TyrantDamage(BozjaRule rule)
    {
        if (!IsTyrantNormal) yield break;
        switch (rule.Component)
        {
            case "VoidStardust" when tyrantVoidSpreads.Count != 0:
                if (TyrantMask(tyrantVoidSpreads.Select(s => s.Target!)) is var voidMask && voidMask != 0)
                    yield return new(voidMask, tyrantVoidSpreads[0].Activation, "Raidwide");
                break;
            case "RawSteelSpreads" when tyrantRawSpreads.Count != 0:
                if (TyrantMask(tyrantRawSpreads.Select(s => s.Target!)) is var rawMask && rawMask != 0)
                    yield return new(rawMask, tyrantRawSpreads[0].Activation, "Raidwide");
                break;
            case "RawSteelTankBuster" when tyrantRawTankSource != null:
                if (TyrantTankMask() is var rawTankMask && rawTankMask != 0)
                    yield return new(rawTankMask, tyrantRawTankActivation, "Tankbuster");
                break;
            case "GreatWallOfFire" when tyrantWallTankSource != null:
                if (TyrantTankMask() is var wallTankMask && wallTankMask != 0)
                    yield return new(wallTankMask, tyrantWallTankActivation, "Tankbuster");
                break;
            case "ExplosionTower" when tyrantExplosionTowers.Count != 0:
                yield return new(PartyMask(a => tyrantExplosionTowers.Any(t => DistanceSquared(t.Origin, a.Actor.Position) <= 16f)),
                    tyrantExplosionTowers[0].Activation, "Raidwide");
                break;
            case "HeartbreakKick" when tyrantHeartbreakTowers.Count != 0:
                yield return new(PartyMask(a => tyrantHeartbreakTowers.Any(t => DistanceSquared(t.Origin, a.Actor.Position) <= 16f)),
                    tyrantHeartbreakTowers[0].Activation, "Raidwide");
                break;
        }

        ulong TyrantMask(IEnumerable<BozjaActor> targets)
        {
            ulong mask = 0;
            foreach (var t in targets)
                if (Party.FirstOrDefault(p => p.EntityId == t.Actor.Id)?.Slot is >= 0 and < 64 and var s)
                    mask |= 1UL << s;
            return mask;
        }

        ulong TyrantTankMask()
        {
            ulong mask = 0;
            foreach (var (slot, member) in AlthykMembers())
                if (AlthykTank(member))
                    mask |= 1UL << slot;
            return mask;
        }
    }
}
