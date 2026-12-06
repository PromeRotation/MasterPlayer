using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly string[] OvooP0Rules = ["ActivateOvoo", "DrawOvoo"];
    private static readonly string[] OvooP1Rules = ["DrawOvoo", "ProtectOvoo", "ActivateOvoo", "ViolentEarth", "DispellingWind", "Epigraph"];
    private static readonly string[] OvooP2Rules = ["DrawOvoo", "DiffractiveLaser", "AugmentedSuffering", "AugmentedUprising", "ProtectSadu"];

    private static readonly string[] SophrosyneP0Rules = ["HolyBlur", "Focus", "Repose"];
    private static readonly string[] SophrosyneP1Rules = ["SanctifiedAero", "SanctifiedStone", "TemperedVirtue", "WaterAndWine", "ForceOfRestraint", "SanctifiedHoly1", "SanctifiedHoly2"];

    internal bool IsWarriorOfDarkness => Definition.Key == "WarriorOfDarkness";
    internal bool IsFaunehm => Definition.Key == "Faunehm";
    internal bool IsOvoo => Definition.Key == "Ovoo";
    internal bool IsLakshmi => Definition.Key == "Lakshmi";
    internal bool IsFordolaRemLupis => Definition.Key == "FordolaRemLupis";
    internal bool IsAethericShadow => Definition.Key == "AethericShadow";
    internal bool IsSecondOrderRocksplitter => Definition.Key == "SecondOrderRocksplitter";
    internal bool IsSophrosyne => Definition.Key == "Sophrosyne";

    internal bool IsQuestBossWave1 => IsWarriorOfDarkness || IsFaunehm || IsOvoo || IsLakshmi
        || IsFordolaRemLupis || IsAethericShadow || IsSecondOrderRocksplitter || IsSophrosyne;

    internal bool HasQuestBossWave1Drawing => IsQuestBossWave1 && Active && Primary != null && !Completed;
    internal int QuestBossWave1Phase => wave1Phase;
    internal uint PrimaryDutyActionId { get; set; }

    internal IEnumerable<BozjaRule> QuestBossWave1Rules
    {
        get
        {
            if (IsOvoo)
            {
                var names = wave1Phase switch { 0 => OvooP0Rules, 1 => OvooP1Rules, _ => OvooP2Rules };
                return names.Select(n => Definition.Rules.Single(r => r.Component == n));
            }
            if (IsSophrosyne)
            {
                var names = wave1Phase == 0 ? SophrosyneP0Rules : SophrosyneP1Rules;
                return names.Select(n => Definition.Rules.Single(r => r.Component == n));
            }
            return Definition.Rules;
        }
    }

    private sealed record Wave1IconBait(BozjaRule Rule, BozjaActor Source, BozjaActor Target, float Radius, DateTime Activation, long Gen);
    private sealed record Wave1ChargeBait(BozjaRule Rule, BozjaActor Source, BozjaActor Target, DateTime Activation, long Gen);
    private sealed record Wave1QueuedAoe(BozjaRule Rule, GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation, long Gen);

    private int wave1Phase;
    private readonly List<Wave1IconBait> wave1IconBaits = [];
    private readonly List<Wave1ChargeBait> wave1ChargeBaits = [];
    private bool wave1EnervationActive;
    private BozjaActor? wave1OrnKhai;
    private DateTime? wave1TerminusActivation;

    internal bool QuestBossWave1CheckPull(BozjaActor primary, BozjaActor viewer)
    {
        if (IsOvoo) return DistanceSquared(viewer.Actor.Position, primary.Actor.Position) <= 225f;
        if (IsSecondOrderRocksplitter) return viewer.Actor.InCombat;
        return (primary.Actor.Targetable || Definition.PullWhileUntargetable) && primary.Actor.InCombat;
    }

    internal bool QuestBossWave1RuleActive(BozjaRule rule)
    {
        if (IsOvoo) return (wave1Phase switch { 0 => OvooP0Rules, 1 => OvooP1Rules, _ => OvooP2Rules }).Contains(rule.Component);
        if (IsSophrosyne) return (wave1Phase == 0 ? SophrosyneP0Rules : SophrosyneP1Rules).Contains(rule.Component);
        return IsQuestBossWave1;
    }

    private void ClearQuestBossWave1()
    {
        if (!IsQuestBossWave1) return;
        wave1Phase = 0;
        wave1IconBaits.Clear();
        wave1ChargeBaits.Clear();
        wave1EnervationActive = false;
        wave1OrnKhai = null;
        wave1TerminusActivation = null;
        ClearQuestBossWave1Shb();
    }

    private void BeginQuestBossWave1()
    {
        ClearQuestBossWave1();
        ReplayWave1Rules(QuestBossWave1Rules);
    }

    private void ReplayWave1Rules(IEnumerable<BozjaRule> rules)
    {
        var active = rules.ToArray();
        foreach (var rule in active)
        {
            foreach (var actor in Actors.Values)
            {
                if (actor.Cast != null) StartQuestBossWave1Rule(actor, rule);
                if (IsFaunehm && rule.Component == "Enervation" && actor.Actor.Oid == 0)
                    foreach (var s in actor.Statuses.OfType<ReplayStatus>())
                        if (s.Id == 1401u) wave1EnervationActive = true;
                if (IsSecondOrderRocksplitter && rule.Component == "BombTether" && actor.ObservedTether.Id == 97u)
                    Wave1Tether(actor, actor.ObservedTether, false);
            }
        }
    }

    private void QuestBossWave1Start(BozjaActor actor)
    {
        foreach (var rule in QuestBossWave1Rules)
            StartQuestBossWave1Rule(actor, rule);
    }

    private bool StartQuestBossWave1Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!actor.NativeNpc || actor.Cast is not { } cast) return false;
        var aid = cast.ActionId;
        if (!rule.Actions.Contains(aid)) return false;

        if (IsFordolaRemLupis && rule.Component == "TerminusEst")
        {
            if (aid == 9106u) wave1TerminusActivation = Activation(actor, 0.8d);
            return true;
        }
        if (IsSophrosyne && rule.Component == "Focus")
        {
            if (aid == 17548u && Actors.GetValueOrDefault(cast.TargetId) is { } target)
                wave1ChargeBaits.Add(new(rule, actor, target, Activation(actor), ++serial));
            return true;
        }
        if (IsWarriorOfDarkness && rule.Component == "Skydrive" || IsLakshmi && rule.Component == "BlissfulHammer")
            return true;
        if (IsAethericShadow || IsSecondOrderRocksplitter)
            if (StartQuestBossWave1ShbRule(actor, rule, cast)) return true;

        var origin = cast.Location with { Y = 0 };
        var targetActor = rule.Kind == BozjaRuleKind.Stack ? Actors.GetValueOrDefault(cast.TargetId) : null;
        if (rule.Kind == BozjaRuleKind.Stack && targetActor == null) return true;
        Casts.Add(new(++serial, rule, actor, origin, cast.Rotation ?? 0f, Activation(actor)) { Target = targetActor, Action = aid });
        return true;
    }

    private void QuestBossWave1Finish(BozjaActor actor, ReplayCast spell)
    {
        if (!actor.NativeNpc) return;
        var aid = spell.ActionId;
        if (IsSecondOrderRocksplitter) FinishQuestBossWave1Shb(actor, spell);
        for (var i = Casts.Count - 1; i >= 0; --i)
        {
            var c = Casts[i];
            if (ReferenceEquals(c.Source, actor) && QuestBossWave1RuleActive(c.Rule) && c.Rule.Actions.Contains(aid))
                Casts.RemoveAt(i);
        }
        if (IsSophrosyne && wave1Phase == 0 && aid == 17548u)
            wave1ChargeBaits.RemoveAll(b => ReferenceEquals(b.Source, actor));
    }

    private void QuestBossWave1Effect(BozjaActor caster, uint action, ulong target, Vector3? pos)
    {
        if (!Active || !IsQuestBossWave1 || !caster.NativeNpc) return;
        if (IsWarriorOfDarkness && action == 6686u && wave1IconBaits.Count != 0)
            wave1IconBaits.RemoveAt(0);
        else if (IsLakshmi && action == 9874u && wave1IconBaits.Count != 0)
            wave1IconBaits.RemoveAt(0);
        else if (IsFordolaRemLupis && action == 9108u)
            wave1TerminusActivation = null;
        else if (IsAethericShadow || IsSecondOrderRocksplitter)
            QuestBossWave1ShbEffect(caster, action, pos);
    }

    private void QuestBossWave1Icon(BozjaActor actor, uint icon, ulong target)
    {
        if (!Active || !IsQuestBossWave1 || Primary == null) return;
        if (IsWarriorOfDarkness && icon == 23u)
        {
            var rule = Definition.Rules.Single(r => r.Component == "Skydrive");
            var resolved = Actors.GetValueOrDefault(target) ?? actor;
            wave1IconBaits.Add(new(rule, Primary, resolved, 5f, Now.AddSeconds(5.1d), ++serial));
        }
        else if (IsLakshmi && icon == 109u)
        {
            var rule = Definition.Rules.Single(r => r.Component == "BlissfulHammer");
            var resolved = Actors.GetValueOrDefault(target) ?? actor;
            wave1IconBaits.Add(new(rule, Primary, resolved, 7f, Now.AddSeconds(12.1f), ++serial));
        }
    }

    private void QuestBossWave1Status(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!Active || !IsFaunehm || actor.Actor.Oid != 0 || status.Id != 1401u) return;
        wave1EnervationActive = gain;
    }

    private void QuestBossWave1Tether(BozjaActor source, (uint Id, ulong Target) tether, bool remove)
    {
        if (!Active || !IsSecondOrderRocksplitter) return;
        Wave1Tether(source, tether, remove);
    }

    private void UpdateQuestBossWave1()
    {
        if (!Active || !IsQuestBossWave1) return;
        wave1IconBaits.RemoveAll(b => b.Target.Destroyed || b.Target.Actor.Dead);

        if (IsOvoo)
        {
            var dutyEnd = ContentFinderId != 246;
            if (wave1Phase == 0)
            {
                if (Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x1B38u && a.Actor.Targetable) || dutyEnd)
                {
                    wave1Phase = 1;
                    Casts.Clear();
                    ReplayWave1Rules(QuestBossWave1Rules);
                }
            }
            else if (wave1Phase == 1)
            {
                if (Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x1B3Au && a.Actor.Targetable) || dutyEnd)
                {
                    wave1Phase = 2;
                    Casts.Clear();
                    ReplayWave1Rules(QuestBossWave1Rules);
                }
            }
            else if (dutyEnd)
            {
                Active = false;
                Completed = true;
                Casts.Clear();
                ClearQuestBossWave1();
                return;
            }
        }
        else if (IsSophrosyne)
        {
            var dutyEnd = ContentFinderId != 673;
            if (wave1Phase == 0)
            {
                if (Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x29D0u && a.Actor.Targetable) || dutyEnd)
                {
                    wave1Phase = 1;
                    Casts.Clear();
                    wave1ChargeBaits.Clear();
                    ReplayWave1Rules(QuestBossWave1Rules);
                }
            }
            else
            {
                var bossP2 = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x29D0u).ToArray();
                if (bossP2.All(a => a.Actor.Dead) || dutyEnd)
                {
                    Active = false;
                    Completed = true;
                    Casts.Clear();
                    ClearQuestBossWave1();
                    return;
                }
            }
        }

        UpdateQuestBossWave1Shb();
    }

    private IEnumerable<BozjaAoe> QuestBossWave1Visible(BozjaActor? viewer)
    {
        if (!Active) yield break;
        foreach (var rule in QuestBossWave1Rules)
        {
            if (rule.Component is "Skydrive" or "BlissfulHammer")
            {
                foreach (var b in wave1IconBaits)
                {
                    if (b.Rule != rule || b.Source.Actor.Dead || ReferenceEquals(b.Target, viewer)) continue;
                    yield return new(new(b.Gen, rule, b.Target, b.Target.Actor.Position with { Y = 0 }, 0f, b.Activation)
                    {
                        ShapeOverride = new CircleTemplate(b.Radius),
                    }, false);
                }
                continue;
            }
            if (IsWarriorOfDarkness && rule.Component == "SkydrivePuddle")
            {
                foreach (var p in Wave1Voidzones(0x1EA19Cu, checkEventState: true))
                    yield return new(new(-460000L - p.BirthOrder, rule, p, p.Actor.Position with { Y = 0 }, 0f, default)
                    {
                        ShapeOverride = new CircleTemplate(5f),
                    }, false);
                continue;
            }
            if (IsLakshmi && rule.Component == "FordolaShield")
            {
                if (Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1EA080u) is { } shield)
                    yield return new(new(-461000L - shield.BirthOrder, rule, shield, shield.Actor.Position with { Y = 0 }, 0f, default)
                    {
                        ShapeOverride = new CircleTemplate(4f),
                    }, false, SafeColor: true);
                continue;
            }
            if (IsFordolaRemLupis && rule.Component == "TerminusEst")
            {
                if (wave1TerminusActivation is { } act)
                    foreach (var t in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1BCAu).OrderBy(a => a.BirthOrder))
                        if (DistanceSquared(t.Actor.Position, Center) > 0.25f)
                            yield return new(new(-462000L - t.BirthOrder, rule, t, t.Actor.Position with { Y = 0 }, t.Actor.Rotation, act)
                            {
                                ShapeOverride = RayRectangleTemplate.Symmetric(4f, 41f),
                            }, false);
                continue;
            }
            if (IsSophrosyne && rule.Component == "Focus")
            {
                foreach (var b in wave1ChargeBaits)
                {
                    if (b.Source.Actor.Dead || ReferenceEquals(b.Target, viewer)) continue;
                    var delta = b.Target.Actor.Position - b.Source.Actor.Position;
                    var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                    yield return new(new(b.Gen, rule, b.Source, b.Source.Actor.Position with { Y = 0 }, MathF.Atan2(delta.X, delta.Z), b.Activation)
                    {
                        ShapeOverride = RayRectangleTemplate.Symmetric(4f, len),
                    }, false);
                }
                continue;
            }
            if (IsAethericShadow || IsSecondOrderRocksplitter)
                if (QuestBossWave1ShbVisible(rule) is { } shbAoes)
                {
                    foreach (var aoe in shbAoes) yield return aoe;
                    continue;
                }
            if (rule.Kind == BozjaRuleKind.Aoe)
            {
                var list = Casts.Where(c => c.Rule == rule && c.Drawable).Take(rule.MaxCasts).ToArray();
                for (var i = 0; i < list.Length; ++i)
                    yield return new(list[i], rule.MaxDangerColor is { } max && list.Length > max && i < max, true);
            }
        }
    }

    private IEnumerable<BozjaHint> QuestBossWave1Hints(BozjaActor viewer)
    {
        if (!Active) yield break;
        var visible = QuestBossWave1Visible(viewer).ToArray();
        foreach (var rule in QuestBossWave1Rules)
        {
            if (rule.Component is "Skydrive" or "BlissfulHammer")
            {
                var baits = wave1IconBaits.Where(b => b.Rule == rule && !b.Source.Actor.Dead).ToArray();
                if (baits.Length == 0) continue;
                foreach (var b in baits.Where(x => ReferenceEquals(x.Target, viewer)))
                {
                    if (Party.Any(m => Actors.GetValueOrDefault(m.EntityId) is { Actor.Dead: false } other
                        && !ReferenceEquals(other, viewer)
                        && DistanceSquared(other.Actor.Position, b.Target.Actor.Position) <= b.Radius * b.Radius))
                    {
                        yield return new("Bait away from raid!");
                        break;
                    }
                }
                if (baits.Any(b => !ReferenceEquals(b.Target, viewer)
                    && DistanceSquared(viewer.Actor.Position, b.Target.Actor.Position) <= b.Radius * b.Radius))
                    yield return new("GTFO from baited aoe!");
                continue;
            }
            if (IsSophrosyne && rule.Component == "Focus")
            {
                var baits = wave1ChargeBaits.Where(b => !b.Source.Actor.Dead).ToArray();
                if (baits.Length == 0) continue;
                foreach (var b in baits.Where(x => ReferenceEquals(x.Target, viewer)))
                {
                    var delta = b.Target.Actor.Position - b.Source.Actor.Position;
                    var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                    var shape = RayRectangleTemplate.Symmetric(4f, len);
                    var rot = MathF.Atan2(delta.X, delta.Z);
                    if (Party.Any(m => Actors.GetValueOrDefault(m.EntityId) is { Actor.Dead: false } other
                        && !ReferenceEquals(other, viewer)
                        && DungeonSourceGeometry.Contains(shape, b.Source.Actor.Position, rot, other.Actor.Position)))
                    {
                        yield return new("Bait away from raid!");
                        break;
                    }
                }
                if (baits.Any(b => !ReferenceEquals(b.Target, viewer) && b.Source.Actor.Position is var orig
                    && (b.Target.Actor.Position - orig) is var d
                    && DungeonSourceGeometry.Contains(RayRectangleTemplate.Symmetric(4f, MathF.Sqrt(d.X * d.X + d.Z * d.Z)),
                        orig, MathF.Atan2(d.X, d.Z), viewer.Actor.Position)))
                    yield return new("GTFO from baited aoe!");
                continue;
            }
            if (IsWarriorOfDarkness && rule.Component == "SkydrivePuddle")
            {
                if (Wave1Voidzones(0x1EA19Cu, checkEventState: true).Any(p => DistanceSquared(viewer.Actor.Position, p.Actor.Position) <= 25f))
                    yield return new("GTFO from voidzone!");
                continue;
            }
            if (IsLakshmi && rule.Component == "FordolaShield")
            {
                if (Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1EA080u) is { } shield
                    && DistanceSquared(viewer.Actor.Position, shield.Actor.Position) > 16f)
                    yield return new("Go to safe zone!");
                continue;
            }
            if (rule.Kind == BozjaRuleKind.Stack)
            {
                foreach (var hint in Wave1StackHints(viewer, rule)) yield return hint;
                continue;
            }
            if (IsAethericShadow || IsSecondOrderRocksplitter)
                if (QuestBossWave1ShbHints(viewer, rule, visible) is { } shbHints)
                {
                    foreach (var h in shbHints) yield return h;
                    continue;
                }
            if (rule.Kind == BozjaRuleKind.Raidwide) continue;
            if (visible.Any(a => a.Cast.Rule == rule && a.Risky
                && DungeonSourceGeometry.Contains(a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation, viewer.Actor.Position)))
                yield return new("GTFO from aoe!");
        }
    }

    private IEnumerable<string> QuestBossWave1GlobalHints()
    {
        if (!Active) yield break;
        foreach (var rule in QuestBossWave1Rules)
        {
            if (rule.GlobalHint && Casts.Any(c => c.Rule == rule))
                yield return rule.Hint ?? "Raidwide";
        }
    }

    private IEnumerable<BozjaZone> QuestBossWave1Navigation(BozjaActor viewer)
    {
        if (!Active) yield break;
        var visible = QuestBossWave1Visible(viewer).ToArray();
        var party = Wave1ActiveParty();
        foreach (var rule in QuestBossWave1Rules)
        {
            if (rule.Component is "Skydrive" or "BlissfulHammer")
            {
                foreach (var b in wave1IconBaits.Where(x => x.Rule == rule && !x.Source.Actor.Dead))
                {
                    if (!ReferenceEquals(b.Target, viewer))
                        yield return new($"wave1/bait/{b.Gen}", rule.Component, b.Activation,
                            new CircleTemplate(b.Radius), b.Target.Actor.Position with { Y = 0 }, 0f);
                    else
                        foreach (var other in party.Where(p => !ReferenceEquals(p, viewer)))
                            yield return new($"wave1/bait/{b.Gen}/{other.Actor.Id}", rule.Component, b.Activation,
                                new CircleTemplate(b.Radius), other.Actor.Position with { Y = 0 }, 0f);
                }
                continue;
            }
            if (IsWarriorOfDarkness && rule.Component == "SkydrivePuddle")
            {
                foreach (var p in Wave1Voidzones(0x1EA19Cu, checkEventState: true))
                    yield return new($"wave1/puddle/{p.BirthOrder}", rule.Component, default,
                        new CircleTemplate(5f), p.Actor.Position with { Y = 0 }, 0f, Obstacle: true);
                continue;
            }
            if (IsFaunehm && rule.Component == "Enervation")
            {
                if (wave1EnervationActive)
                {
                    wave1OrnKhai ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1CDFu);
                    if (wave1OrnKhai != null)
                        yield return new("wave1/enervation", rule.Component, default,
                            new CrescentProximityTemplate(wave1OrnKhai.Actor.Position with { Y = 0 }, 3f, 100f),
                            wave1OrnKhai.Actor.Position with { Y = 0 }, 0f, Goal: true, GoalPriority: 100);
                }
                continue;
            }
            if (IsLakshmi && rule.Component == "Deflect")
            {
                var spheres = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1FD3u && !a.Actor.Dead).ToArray();
                if (spheres.Length != 0)
                {
                    var closest = spheres.MaxBy(a => a.Actor.Position.Z)!;
                    var deflectRadius = PrimaryDutyActionId == 10006u ? 4f : 20f;
                    var optimal = new Vector3(closest.Actor.Position.X, 0f, closest.Actor.Position.Z + 1f);
                    yield return new("wave1/deflect", rule.Component, default,
                        new CrescentProximityTemplate(optimal, deflectRadius - 2f, 10f),
                        optimal, 0f, Goal: true, GoalPriority: 10);
                }
                continue;
            }
            if (IsLakshmi && rule.Component == "FordolaShield")
            {
                if (Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1EA080u) is { } shield)
                    yield return new($"wave1/shield/{shield.BirthOrder}", rule.Component, Now.AddSeconds(5d),
                        new SbExInvertedCircleSdfTemplate(shield.Actor.Position with { Y = 0 }, 4f),
                        shield.Actor.Position with { Y = 0 }, 0f);
                continue;
            }
            if (IsSophrosyne && rule.Component == "Focus")
            {
                foreach (var b in wave1ChargeBaits.Where(x => !x.Source.Actor.Dead))
                {
                    var delta = b.Target.Actor.Position - b.Source.Actor.Position;
                    var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                    if (!ReferenceEquals(b.Target, viewer))
                        yield return new($"wave1/focus/{b.Gen}", rule.Component, b.Activation,
                            RayRectangleTemplate.Symmetric(4f, len), b.Source.Actor.Position with { Y = 0 }, MathF.Atan2(delta.X, delta.Z));
                    else
                        foreach (var other in party.Where(p => !ReferenceEquals(p, viewer)))
                        {
                            var od = other.Actor.Position - b.Source.Actor.Position;
                            var olen = MathF.Sqrt(od.X * od.X + od.Z * od.Z);
                            yield return new($"wave1/focus/{b.Gen}/{other.Actor.Id}", rule.Component, b.Activation,
                                new FanTemplate(100f, 2f * MathF.Asin(2f / olen)),
                                b.Source.Actor.Position with { Y = 0 }, MathF.Atan2(od.X, od.Z));
                        }
                }
                continue;
            }
            if (rule.Kind == BozjaRuleKind.Stack)
            {
                foreach (var zone in Wave1StackNavigation(viewer, rule, party)) yield return zone;
                continue;
            }
            if (IsAethericShadow || IsSecondOrderRocksplitter)
                if (QuestBossWave1ShbNavigation(viewer, rule, visible, party) is { } shbNav)
                {
                    foreach (var z in shbNav) yield return z;
                    continue;
                }
            if (rule.Kind == BozjaRuleKind.Raidwide) continue;
            foreach (var aoe in visible.Where(a => a.Cast.Rule == rule && a.Risky))
                yield return new($"wave1/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                    aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        }
    }

    private IEnumerable<BozjaDamage> QuestBossWave1Damage()
    {
        if (!Active) yield break;
        foreach (var rule in QuestBossWave1Rules)
        {
            if (rule.Kind == BozjaRuleKind.Raidwide)
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    yield return new(PartyMask(_ => true), Activation(c.Source), "Raidwide");
            if (rule.Component is "Skydrive" or "BlissfulHammer")
            {
                var baits = wave1IconBaits.Where(b => b.Rule == rule && !b.Source.Actor.Dead).ToArray();
                if (baits.Length != 0)
                {
                    var mask = PartyMask(p => baits.Any(b => ReferenceEquals(b.Target, p)));
                    if (mask != 0) yield return new(mask, baits[0].Activation, "Raidwide");
                }
            }
            if (IsSophrosyne && rule.Component == "Focus")
            {
                var baits = wave1ChargeBaits.Where(b => !b.Source.Actor.Dead).ToArray();
                if (baits.Length != 0)
                {
                    var mask = PartyMask(p => baits.Any(b => ReferenceEquals(b.Target, p)));
                    if (mask != 0) yield return new(mask, baits[0].Activation, "Tankbuster cleave");
                }
            }
        }
    }

    private List<BozjaActor> Wave1ActiveParty()
        => Party.Select(p => Actors.GetValueOrDefault(p.EntityId))
            .Where(a => a is { Destroyed: false, Actor.Dead: false }).Select(a => a!).ToList();

    private IEnumerable<BozjaActor> Wave1Voidzones(uint oid, bool checkEventState)
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == oid && (!checkEventState ? !a.Actor.Dead : a.Actor.EventState != 7))
            .OrderBy(a => a.BirthOrder);

    private IEnumerable<BozjaHint> Wave1StackHints(BozjaActor viewer, BozjaRule rule)
    {
        var stacks = Casts.Where(c => c.Rule == rule && c.Target != null).ToArray();
        if (stacks.Length == 0) yield break;
        var party = Wave1ActiveParty();
        var radiusSq = ((CircleTemplate)rule.Shape!).Radius * ((CircleTemplate)rule.Shape!).Radius;
        foreach (var s in stacks)
            if (ReferenceEquals(s.Target, viewer))
            {
                var tpos = DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position);
                var numStacked = 1 + party.Count(a => !ReferenceEquals(a, viewer) && DistanceSquared(a.Actor.Position, tpos) <= radiusSq);
                var overlap = party.Any(a => !ReferenceEquals(a, viewer) && DistanceSquared(a.Actor.Position, tpos) <= radiusSq
                    && stacks.Any(other => ReferenceEquals(other.Target, a)));
                yield return new("Stack!", overlap || numStacked < rule.MinStackSize || numStacked > rule.MaxStackSize);
                yield break;
            }
        var participating = 0;
        var unsatisfied = 0;
        foreach (var s in stacks)
        {
            var tpos = DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position);
            if (DistanceSquared(viewer.Actor.Position, tpos) <= radiusSq) { ++participating; continue; }
            var numInside = 1 + party.Count(p => !ReferenceEquals(p, s.Target) && DistanceSquared(p.Actor.Position, tpos) <= radiusSq);
            if (numInside < rule.MinStackSize) ++unsatisfied;
        }
        if (participating > 1 || (participating == 0 && unsatisfied > 0)) yield return new("Stack!");
        else if (participating == 1) yield return new("Stack!", false);
    }

    private IEnumerable<BozjaZone> Wave1StackNavigation(BozjaActor viewer, BozjaRule rule, List<BozjaActor> party)
    {
        if (party.Count < 2) yield break;
        var stacks = Casts.Where(c => c.Rule == rule && c.Target != null).ToArray();
        if (stacks.Length == 0) yield break;
        var radius = ((CircleTemplate)rule.Shape!).Radius;
        foreach (var s in stacks)
            if (ReferenceEquals(s.Target, viewer))
            {
                var candidates = party.Where(p => !ReferenceEquals(p, viewer) && !stacks.Any(o => ReferenceEquals(o.Target, p)))
                    .Select(p => (ISbExDistanceTemplate)new SbExInvertedCircleSdfTemplate(p.Actor.Position with { Y = 0 }, radius * 0.5f)).ToArray();
                if (candidates.Length != 0)
                    yield return new($"wave1/stack-target/{s.Generation}", rule.Component, s.Activation,
                        new SbExIntersectionSdfTemplate(candidates), Center, 0f);
            }
        var stackTargets = stacks.Where(s => !ReferenceEquals(s.Target, viewer)).ToArray();
        var joinPoints = new List<BozjaCast>();
        foreach (var s in stackTargets)
        {
            var tpos = DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position);
            var numInside = party.Count(p => DistanceSquared(p.Actor.Position, tpos) <= radius * radius);
            var isInside = DistanceSquared(viewer.Actor.Position, tpos) <= radius * radius;
            var isStackTarget = stacks.Any(x => ReferenceEquals(x.Target, viewer));
            if (!isStackTarget && ((!isInside && numInside < rule.MaxStackSize) || (isInside && numInside <= rule.MaxStackSize)))
                joinPoints.Add(s);
            else
                yield return new($"wave1/stack-avoid/{s.Generation}", rule.Component, s.Activation,
                    new CircleTemplate(!isStackTarget ? radius : 2f * radius), tpos, 0f);
        }
        if (joinPoints.Count == 1)
        {
            var only = joinPoints[0];
            var tpos = DungeonEncounter.QuantizedDungeonPosition(only.Target!.Actor.Position);
            yield return new($"wave1/stack-join/{only.Generation}", rule.Component, only.Activation,
                new SbExInvertedCircleSdfTemplate(tpos, radius), tpos, 0f);
        }
        else if (joinPoints.Count > 1)
        {
            var shapes = joinPoints.Select(j => (ISbExDistanceTemplate)new SbExInvertedCircleSdfTemplate(
                DungeonEncounter.QuantizedDungeonPosition(j.Target!.Actor.Position), radius)).ToArray();
            yield return new("wave1/stack-join-union", rule.Component, joinPoints[0].Activation,
                new SbExUnionSdfTemplate(shapes), Center, 0f);
        }
    }

    internal IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> QuestBossWave1ImportantPlayers(BozjaActor viewer)
    {
        if (!Active || !HasQuestBossWave1Drawing) yield break;
        foreach (var member in Party)
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false } actor
                || ReferenceEquals(actor, viewer)) continue;
            var danger = false;
            var interesting = wave1IconBaits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor))
                || wave1ChargeBaits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor))
                || Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Stack && ReferenceEquals(c.Target, actor));
            if (interesting || danger) yield return (actor, danger, null);
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> QuestBossWave1ForegroundOutlines(BozjaActor viewer)
    {
        if (!Active || !HasQuestBossWave1Drawing) yield break;
        foreach (var b in wave1IconBaits.Where(x => !x.Source.Actor.Dead && ReferenceEquals(x.Target, viewer)))
            yield return (new(b.Gen, b.Rule, b.Target, b.Target.Actor.Position with { Y = 0 }, 0f, b.Activation)
            {
                ShapeOverride = new CircleTemplate(b.Radius),
            }, false);
        foreach (var b in wave1ChargeBaits.Where(x => !x.Source.Actor.Dead && ReferenceEquals(x.Target, viewer)))
        {
            var delta = b.Target.Actor.Position - b.Source.Actor.Position;
            var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            yield return (new(b.Gen, b.Rule, b.Source, b.Source.Actor.Position with { Y = 0 }, MathF.Atan2(delta.X, delta.Z), b.Activation)
            {
                ShapeOverride = RayRectangleTemplate.Symmetric(4f, len),
            }, false);
        }
        foreach (var s in Casts.Where(c => c.Rule.Kind == BozjaRuleKind.Stack && c.Target != null))
            yield return (new(s.Generation, s.Rule, s.Source, DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position), 0f, s.Activation)
            {
                ShapeOverride = s.Shape,
            }, true);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> QuestBossWave1ForegroundLines()
    {
        if (!Active || !HasQuestBossWave1Drawing) yield break;
        if (IsWarriorOfDarkness)
        {
            var knight = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x17CEu);
            var covered = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid != 0x18D6u && a.Statuses.Any(s => s?.Id == 325u));
            if (knight != null && covered != null)
                yield return (knight.Actor.Position, covered.Actor.Position, false, true);
        }
        foreach (var line in QuestBossWave1ShbLines())
            yield return line;
    }

    internal IEnumerable<(BozjaActor Actor, int ColorKind)> QuestBossWave1DrawEnemies()
    {
        if (!HasQuestBossWave1Drawing) yield break;
        if (IsWarriorOfDarkness)
        {
            if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
                yield return (Primary, 0);
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable
                && a.Actor.Oid is 0x17CEu or 0x17CFu or 0x17D0u or 0x17D1u))
                yield return (a, 0);
            if (Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1EA19Eu && a.Actor.Targetable) is { } blade)
                yield return (blade, 1); // Vulnerable
            yield break;
        }
        if (IsOvoo || IsSophrosyne)
        {
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable
                && a.Actor.Kind == 2 && (a.Actor.IsEnemy ?? a.Actor.Hostile)))
                yield return (a, 0);
            if (IsOvoo && Primary is { Destroyed: false })
                yield return (Primary, 2); // Object
            yield break;
        }
        if (IsLakshmi)
        {
            if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
                yield return (Primary, 0);
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Oid == 0x1FD3u))
                yield return (a, 3); // Sphere
            yield break;
        }
        if (IsAethericShadow)
        {
            if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
                yield return (Primary, 0);
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid == 0x2AC8u))
                yield return (a, 0);
            yield break;
        }
        if (IsSecondOrderRocksplitter)
        {
            uint[] rockOids = [0x318Cu, 0x3106u, 0x3102u, 0x3107u, 0x3100u, 0x3101u, 0x3105u, 0x3104u, 0x3103u];
            foreach (var oid in rockOids)
                foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid == oid))
                    yield return (a, 0);
            yield break;
        }
        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
            yield return (Primary, 0);
    }

    internal int? QuestBossWave1TargetPriority(BozjaActor viewer, ReplayActorState actor)
    {
        if (!Active || !IsQuestBossWave1) return null;
        if (IsWarriorOfDarkness)
        {
            var blade = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1EA19Eu && a.Actor.Targetable);
            if (blade != null)
                return actor.TargetId == viewer.Actor.Id ? 0 : -2;
            var knight = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x17CEu);
            var covered = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid != 0x18D6u && a.Statuses.Any(s => s?.Id == 325u));
            if (knight != null && actor.Id == knight.Actor.Id) return 2;
            if (covered != null && actor.Id == covered.Actor.Id) return 0;
            return 1;
        }
        if (IsOvoo)
        {
            if (wave1Phase == 0)
                return actor.TargetId == viewer.Actor.Id ? null : -3;
            if (wave1Phase == 1)
                return actor.TargetId == viewer.Actor.Id
                    ? (actor.Statuses.Any(s => s.Id == 778u) ? 5 : actor.Oid == 0x1B3Fu ? 1 : 0)
                    : -3;
            var chuluuIds = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1B40u).Select(a => a.Actor.Id).ToHashSet();
            return chuluuIds.Contains(actor.TargetId) ? 5 : actor.Oid == 0x1B3Au ? 1 : 0;
        }
        if (IsLakshmi)
            return actor.Oid == 0x1FD2u ? 1 : actor.Oid == 0x1FD3u ? -1 : 0;
        if (IsFordolaRemLupis)
            return actor.Statuses.Any(s => s.Id == 780u) ? -3 : null;
        if (IsAethericShadow)
            return actor.Oid == 0x2AC8u ? 0 : null;
        if (IsSecondOrderRocksplitter)
            return actor.Oid == 0x3106u ? -1 : null;
        return null;
    }
}
