using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.Shared;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsTerminusIdolizer => Definition.Key == "TerminusIdolizer";
    internal bool IsTerminusLacerator => Definition.Key == "TerminusLacerator";
    internal bool IsTelotekGamma => Definition.Key == "TelotekGamma";
    internal bool IsLunarOdin => Definition.Key == "LunarOdin";
    internal bool IsLunarRavana => Definition.Key == "LunarRavana";
    internal bool IsGuidanceSystem => Definition.Key == "GuidanceSystem";
    internal bool IsTheSapphireWeapon => Definition.Key == "TheSapphireWeapon";

    internal bool IsQuestBossWave2B => IsTerminusIdolizer || IsTerminusLacerator
        || IsTelotekGamma || IsLunarOdin || IsLunarRavana
        || IsGuidanceSystem || IsTheSapphireWeapon;

    internal bool HasQuestBossWave2BDrawing => IsQuestBossWave2B && Active && Primary != null && !Completed;

    private sealed record Wave2BIconBait(BozjaRule Rule, BozjaActor Source, BozjaActor Target, float Radius, DateTime Activation, long Gen);
    private sealed record Wave2BStackEntry(BozjaRule Rule, BozjaActor Target, float Radius, int MinSize, int MaxSize, DateTime Activation, long Gen);

    private readonly List<Wave2BStackEntry> wave2BSelfDestructStacks = [];
    private int wave2BSelfDestructCasts;

    private readonly List<(BozjaActor Actor, DateTime Activation)> wave2BMeteorCasters = [];
    private readonly List<BozjaActor> wave2BMeteors = [];
    private BozjaCast? wave2BMeteorSafezone;
    private BozjaMeteorGeometry? wave2BMeteorGeometry;
    private Vector3 wave2BMeteorOrigin;

    private readonly List<Wave2BIconBait> wave2BIconBaits = [];
    private readonly Dictionary<ulong, int> wave2BParries = [];

    private static bool IsWave2BCleaveRule(BozjaRule rule) => rule.Component == "TheBlackDeath";
    private static bool IsWave2BTowerRule(BozjaRule rule) => rule.Component == "Burst";
    private static bool IsWave2BSpreadRule(BozjaRule rule) => rule.Component == "AntiPersonnelMissile";
    private static bool IsWave2BCastStackRule(BozjaRule rule) => rule.Component is "LunarGungnir1" or "LunarGungnir2";

    internal bool QuestBossWave2BCheckPull(BozjaActor primary, BozjaActor viewer)
    {
        if (IsLunarOdin || IsLunarRavana) return viewer.Actor.InCombat;
        return (primary.Actor.Targetable || Definition.PullWhileUntargetable) && primary.Actor.InCombat;
    }

    private void ClearQuestBossWave2B()
    {
        if (!IsQuestBossWave2B) return;
        wave2BSelfDestructStacks.Clear();
        wave2BSelfDestructCasts = 0;
        wave2BMeteorCasters.Clear();
        wave2BMeteors.Clear();
        wave2BMeteorSafezone = null;
        wave2BMeteorGeometry = null;
        wave2BMeteorOrigin = default;
        wave2BIconBaits.Clear();
        wave2BParries.Clear();
        Eyes.RemoveAll(e => e.Rule != null && Definition.Rules.Contains(e.Rule));
    }

    private void BeginQuestBossWave2B()
    {
        ClearQuestBossWave2B();
        foreach (var actor in Actors.Values.OrderBy(a => a.BirthOrder))
        {
            if (IsTerminusLacerator && actor.NativeNpc)
                Wave2BTrackMeteorActor(actor);
            if (actor.Cast != null)
                QuestBossWave2BStart(actor);
            if (IsTerminusIdolizer && actor.ObservedTether.Id == 17u)
                QuestBossWave2BTether(actor, actor.ObservedTether, false);
            if (IsLunarRavana)
                foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                    QuestBossWave2BStatus(actor, status, true);
        }
    }

    private void QuestBossWave2BCreated(BozjaActor actor)
    {
        if (!Active || !IsTerminusLacerator || !actor.NativeNpc) return;
        Wave2BTrackMeteorActor(actor);
    }

    private void Wave2BTrackMeteorActor(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x1EB291u)
        {
            wave2BMeteorCasters.Add((actor, Now.AddSeconds(11.7d)));
            RefreshWave2BMeteor();
        }
        else if (actor.Actor.Oid == 0x35EDu)
        {
            wave2BMeteors.Add(actor);
        }
    }

    private void RefreshWave2BMeteor()
    {
        if (wave2BMeteorCasters.Count == 0 || wave2BMeteors.Count == 0)
        {
            if (wave2BMeteorCasters.Count == 0)
            {
                wave2BMeteorSafezone = null;
                wave2BMeteorGeometry = null;
            }
            return;
        }
        var rule = Definition.Rules.Single(r => r.Component == "Meteor");
        var first = wave2BMeteorCasters[0];
        var origin = first.Actor.Actor.Position with { Y = 0 };
        wave2BMeteorOrigin = origin;
        wave2BMeteorGeometry = new BozjaMeteorGeometry(Center, origin, wave2BMeteors, 40f, excludeHitboxes: true, sourceIndexedDistance: true);
        wave2BMeteorSafezone = new(++serial, rule, first.Actor, Center, 0f, first.Activation)
        {
            ShapeOverride = new BozjaMeteorTemplate(wave2BMeteorGeometry),
        };
    }

    private void QuestBossWave2BStart(BozjaActor actor)
    {
        if (!actor.NativeNpc || actor.Cast is not { } cast) return;
        var aid = cast.ActionId;
        foreach (var rule in Definition.Rules)
        {
            if (!rule.Actions.Contains(aid)) continue;

            if (rule.Kind == BozjaRuleKind.CastGaze)
            {
                Eyes.Add(new(++serial, cast.Location with { Y = 0 }, Activation(actor), false, actor.Actor.Id,
                    Precise: true, Range: rule.GazeRange, Rule: rule));
                continue;
            }

            if (rule.Kind == BozjaRuleKind.Charge)
            {
                var delta = (cast.Location with { Y = 0 }) - (actor.Actor.Position with { Y = 0 });
                var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                var halfWidth = rule.Shape is RayRectangleTemplate ray ? ray.MaxLocalX : 5f;
                Casts.Add(new(++serial, rule, actor, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
                    MathF.Atan2(delta.X, delta.Z), Activation(actor))
                {
                    ShapeOverride = RayRectangleTemplate.Symmetric(halfWidth * 2f, len),
                    Action = aid,
                });
                continue;
            }

            if (IsWave2BCastStackRule(rule) || IsWave2BSpreadRule(rule))
            {
                var targetActor = Actors.GetValueOrDefault(cast.TargetId);
                if (targetActor == null) continue;
                Casts.Add(new(++serial, rule, actor, cast.Location with { Y = 0 }, cast.Rotation ?? 0f, Activation(actor))
                {
                    Target = targetActor,
                    Action = aid,
                });
                continue;
            }

            if (IsWave2BTowerRule(rule))
            {
                Casts.Add(new(++serial, rule, actor, cast.Location with { Y = 0 }, 0f, Activation(actor))
                {
                    Action = aid,
                });
                continue;
            }

            if (rule.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster or BozjaRuleKind.TimedCastHint)
            {
                Casts.Add(new(++serial, rule, actor, cast.Location with { Y = 0 }, cast.Rotation ?? 0f, Activation(actor))
                {
                    Action = aid,
                });
                if (rule.GroupedFinish && rule.ExpectedNumCasters < 99)
                {
                    var matching = Casts.Where(c => c.Rule == rule).ToArray();
                    if (matching.Length >= rule.ExpectedNumCasters)
                    {
                        SortActivations(matching, 0, matching.Length - 1, c => c.Activation);
                        var idx = 0;
                        for (var i = 0; i < Casts.Count; ++i)
                            if (Casts[i].Rule == rule)
                                Casts[i] = matching[idx++];
                    }
                }
            }
        }
    }

    private void QuestBossWave2BFinish(BozjaActor actor, ReplayCast spell)
    {
        if (!actor.NativeNpc) return;
        var aid = spell.ActionId;
        foreach (var rule in Definition.Rules)
        {
            if (rule.Kind == BozjaRuleKind.CastGaze && rule.Actions.Contains(aid))
            {
                var idx = Eyes.FindIndex(e => e.Rule == rule && e.SourceId == actor.Actor.Id);
                if (idx >= 0) Eyes.RemoveAt(idx);
                continue;
            }

            if ((IsWave2BCastStackRule(rule) || IsWave2BSpreadRule(rule)) && rule.Actions.Contains(aid))
            {
                var idx = Casts.FindIndex(c => c.Rule == rule && c.Target?.Actor.Id == spell.TargetId);
                if (idx >= 0) Casts.RemoveAt(idx);
                continue;
            }

            if (IsWave2BTowerRule(rule) && rule.Actions.Contains(aid))
            {
                var idx = Casts.FindIndex(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                if (idx >= 0) Casts.RemoveAt(idx);
                continue;
            }

            if (rule.GroupedFinish && rule.Actions.Contains(aid))
            {
                var idx = Casts.FindIndex(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                if (idx >= 0) Casts.RemoveAt(idx);
                continue;
            }

            if (rule.Actions.Contains(aid))
            {
                var idx = Casts.FindIndex(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                if (idx >= 0) Casts.RemoveAt(idx);
            }
        }
    }

    private void QuestBossWave2BEffect(BozjaActor caster, uint action, ulong target, Vector3? pos)
    {
        if (!Active || !IsQuestBossWave2B || !caster.NativeNpc) return;
        if (IsTerminusIdolizer && action == 26991u)
        {
            if (++wave2BSelfDestructCasts == 6)
                wave2BSelfDestructStacks.Clear();
        }
        else if (IsTerminusLacerator && action == 27027u && wave2BMeteorCasters.Count != 0)
        {
            var cp = caster.Actor.Position;
            for (var i = 0; i < wave2BMeteors.Count; ++i)
            {
                var mp = wave2BMeteors[i].Actor.Position;
                if (MathF.Abs(mp.X - cp.X) <= 10f && MathF.Abs(mp.Z - cp.Z) <= 10f)
                {
                    wave2BMeteors.RemoveAt(i);
                    break;
                }
            }
            wave2BMeteorCasters.RemoveAt(0);
            RefreshWave2BMeteor();
        }
        else if (IsLunarOdin && action == 24029u && wave2BIconBaits.Count != 0)
        {
            wave2BIconBaits.RemoveAt(0);
        }
    }

    private void QuestBossWave2BIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!Active || !IsLunarOdin || Primary == null || icon != 189u) return;
        var rule = Definition.Rules.Single(r => r.Component == "GungnirSpread");
        var resolved = Actors.GetValueOrDefault(target) ?? actor;
        wave2BIconBaits.Add(new(rule, Primary, resolved, 10f, Now.AddSeconds(5.3f), ++serial));
    }

    private void QuestBossWave2BStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!Active || !IsLunarRavana || status.Id != 680u) return;
        if (gain)
        {
            wave2BParries[actor.Actor.Id] = status.Param & 15;
        }
        else
        {
            var state = wave2BParries.GetValueOrDefault(actor.Actor.Id) & ~15;
            if (state == 0) wave2BParries.Remove(actor.Actor.Id);
            else wave2BParries[actor.Actor.Id] = state;
        }
    }

    private void QuestBossWave2BTether(BozjaActor source, (uint Id, ulong Target) tether, bool remove)
    {
        if (!Active || !IsTerminusIdolizer || remove || tether.Id != 17u) return;
        if (wave2BSelfDestructStacks.Count != 0) return;
        if (Actors.GetValueOrDefault(tether.Target) is not { } target) return;
        var rule = Definition.Rules.Single(r => r.Component == "SelfDestruct");
        wave2BSelfDestructStacks.Add(new(rule, target, 3f, 2, 2, Now.AddSeconds(9.1d), ++serial));
    }

    private void UpdateQuestBossWave2B()
    {
        if (!Active || !IsQuestBossWave2B) return;
        wave2BIconBaits.RemoveAll(b => b.Target.Destroyed || b.Target.Actor.Dead);
    }

    private IEnumerable<BozjaAoe> QuestBossWave2BVisible(BozjaActor? viewer)
    {
        if (!Active) yield break;
        foreach (var rule in Definition.Rules)
        {
            if (IsTheSapphireWeapon && rule.Component == "TailSwing")
            {
                if (Casts.Any(c => c.Rule.Component == "MagitekSpread")) continue;
                var first = Casts.FirstOrDefault(c => c.Rule == rule && c.Drawable);
                if (first != null) yield return new(first, false, true);
                continue;
            }
            if (IsLunarOdin && rule.Component == "GungnirSpread")
            {
                foreach (var b in wave2BIconBaits)
                {
                    if (b.Source.Actor.Dead || ReferenceEquals(b.Target, viewer)) continue;
                    yield return new(new(b.Gen, rule, b.Target, b.Target.Actor.Position with { Y = 0 }, 0f, b.Activation)
                    {
                        ShapeOverride = new CircleTemplate(b.Radius),
                    }, false);
                }
                continue;
            }
            if (IsLunarOdin && rule.Component == "GunmetalSoul")
            {
                foreach (var e in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EB1D5u && a.Actor.EventState != 7)
                    .OrderBy(a => a.BirthOrder))
                    yield return new(new(-470000L - e.BirthOrder, rule, e, e.Actor.Position with { Y = 0 }, 0f, default)
                    {
                        ShapeOverride = new DonutTemplate(4f, 100f),
                    }, false);
                continue;
            }
            if (IsTerminusLacerator && rule.Component == "Meteor")
            {
                if (wave2BMeteorSafezone != null)
                    yield return new(wave2BMeteorSafezone, false, true, SafeColor: true);
                continue;
            }
            if (IsWave2BTowerRule(rule))
            {
                if (viewer == null) continue;
                foreach (var t in Casts.Where(c => c.Rule == rule))
                    if (!Wave2BInsideTower(t, viewer) && Wave2BTowerNumInside(t) >= rule.TowerMaxSoakers)
                        yield return new(t, false, false);
                continue;
            }
            if (rule.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Charge)
            {
                var all = Casts.Where(c => c.Rule == rule && c.Drawable).ToArray();
                var max = Math.Min(all.Length, rule.MaxCasts);
                var hasDanger = rule.MaxDangerColor is { } maxD && all.Length > maxD;
                for (var i = 0; i < max; ++i)
                {
                    var danger = hasDanger && i < rule.MaxDangerColor!.Value;
                    var risky = rule.MaxRisky == null || i < rule.MaxRisky.Value;
                    yield return new(all[i], danger, risky);
                }
            }
        }
    }

    private IEnumerable<BozjaHint> QuestBossWave2BHints(BozjaActor viewer)
    {
        if (!Active) yield break;
        var visible = QuestBossWave2BVisible(viewer).ToArray();
        foreach (var rule in Definition.Rules)
        {
            if (IsTerminusIdolizer && rule.Component == "SelfDestruct")
            {
                foreach (var hint in Wave2BGenericStackHints(viewer, wave2BSelfDestructStacks.Where(s => !s.Target.Actor.Dead).ToArray()))
                    yield return hint;
                continue;
            }
            if (rule.Kind == BozjaRuleKind.CastGaze)
            {
                if (Eyes.Any(e => e.Rule == rule
                    && DistanceSquared(e.Position, viewer.Actor.Position) <= e.Range * e.Range
                    && EyeDanger(e, viewer.Actor)))
                    yield return new("Turn away from gaze!");
                continue;
            }
            if (IsWave2BCleaveRule(rule))
            {
                foreach (var cleave in Wave2BCleaves(rule))
                    if (!ReferenceEquals(cleave.Target, viewer)
                        && DungeonSourceGeometry.Contains(cleave.Shape!, cleave.Origin, cleave.Rotation,
                            DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position)))
                    {
                        yield return new("GTFO from cleave!");
                        break;
                    }
                continue;
            }
            if (IsWave2BTowerRule(rule))
            {
                foreach (var hint in Wave2BTowerHints(viewer, rule)) yield return hint;
                continue;
            }
            if (IsTerminusLacerator && rule.Component == "Meteor")
            {
                if (wave2BMeteorSafezone != null && wave2BMeteorGeometry != null
                    && !wave2BMeteorGeometry.Contains(viewer.Actor.Position)
                    && DistanceSquared(wave2BMeteorOrigin, viewer.Actor.Position) < 1600f)
                    yield return new("Hide behind obstacle!");
                continue;
            }
            if (IsWave2BSpreadRule(rule))
            {
                foreach (var hint in Wave2BSpreadHints(viewer, rule)) yield return hint;
                continue;
            }
            if (IsWave2BCastStackRule(rule))
            {
                var stacks = Casts.Where(c => c.Rule == rule && c.Target != null && !c.Target.Actor.Dead)
                    .Select(c => new Wave2BStackEntry(rule, c.Target!, ((CircleTemplate)rule.Shape!).Radius,
                        rule.MinStackSize, rule.MaxStackSize, c.Activation, c.Generation))
                    .ToArray();
                foreach (var hint in Wave2BGenericStackHints(viewer, stacks)) yield return hint;
                continue;
            }
            if (IsLunarOdin && rule.Component == "GungnirSpread")
            {
                var baits = wave2BIconBaits.Where(b => !b.Source.Actor.Dead).ToArray();
                if (baits.Length == 0) continue;
                var party = Wave2BActiveParty();
                foreach (var b in baits.Where(x => ReferenceEquals(x.Target, viewer)))
                {
                    if (party.Any(other => !ReferenceEquals(other, viewer)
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
            if (rule.Kind == BozjaRuleKind.GuardParry)
            {
                var target = Actors.Values.FirstOrDefault(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable
                    && a.Actor.Oid == rule.EnemyOid && a.Actor.Id == viewer.Actor.TargetId);
                if (target != null && wave2BParries.TryGetValue(target.Actor.Id, out var state)
                    && ((state & 15 | state >> 4 & 15) & GuardAttackSide(viewer, target)) != 0)
                    yield return new("Attack target from unshielded side!");
                continue;
            }
            if (rule.Kind is BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster or BozjaRuleKind.TimedCastHint or BozjaRuleKind.Adds)
                continue;
            if (visible.Any(a => a.Cast.Rule == rule && a.Risky
                && DungeonSourceGeometry.Contains(a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation, viewer.Actor.Position)))
                yield return new("GTFO from aoe!");
        }
    }

    private IEnumerable<string> QuestBossWave2BGlobalHints()
    {
        if (!Active) yield break;
        foreach (var rule in Definition.Rules)
        {
            if (rule.Kind == BozjaRuleKind.TimedCastHint)
            {
                if (Casts.FirstOrDefault(c => c.Rule == rule) is { } timed)
                {
                    var remaining = timed.Source.Cast is { } cast ? Total(cast) + .3f - timed.Source.Elapsed : 0f;
                    yield return $"{rule.Hint} {remaining:f1}s left";
                }
                continue;
            }
            if (rule.GlobalHint && Casts.Any(c => c.Rule == rule))
                yield return rule.Hint ?? (rule.Kind == BozjaRuleKind.Tankbuster ? "Tankbuster" : "Raidwide");
        }
    }

    private IEnumerable<BozjaZone> QuestBossWave2BNavigation(BozjaActor viewer)
    {
        if (!Active) yield break;
        var visible = QuestBossWave2BVisible(viewer).ToArray();
        var party = Wave2BActiveParty();
        foreach (var rule in Definition.Rules)
        {
            if (IsTerminusIdolizer && rule.Component == "TentacleWhip")
            {
                foreach (var aoe in visible.Where(a => a.Cast.Rule == rule && a.Risky))
                    yield return new($"wave2b/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                        aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                var whipCasts = Casts.Where(c => c.Rule == rule && c.Drawable).ToArray();
                if (whipCasts.Length == 2 && Primary != null)
                {
                    var first = whipCasts[0];
                    var (sin, cos) = Math.SinCos(first.Rotation);
                    var origin = Primary.Actor.Position with { Y = 0 };
                    yield return new($"wave2b/whip-close/{first.Generation}", rule.Component, first.Activation,
                        new SbExInvertedRectSdfTemplate(origin, (float)sin, (float)cos, 2f, 2f, 20f), origin, first.Rotation);
                }
                continue;
            }
            if (IsTerminusIdolizer && rule.Component == "SelfDestruct")
            {
                foreach (var zone in Wave2BGenericStackNavigation(viewer, rule,
                    wave2BSelfDestructStacks.Where(s => !s.Target.Actor.Dead).ToArray(), party))
                    yield return zone;
                continue;
            }
            if (IsWave2BCleaveRule(rule))
            {
                foreach (var cleave in Wave2BCleaves(rule))
                {
                    var origin = DungeonEncounter.QuantizedDungeonPosition(cleave.Origin);
                    if (!ReferenceEquals(cleave.Target, viewer))
                        yield return new($"wave2b/cleave/{cleave.Generation}/avoid", rule.Component, default,
                            cleave.Shape, origin, cleave.Rotation);
                    else
                        foreach (var other in party.Where(p => !ReferenceEquals(p, viewer)))
                        {
                            var delta = other.Actor.Position - cleave.Origin;
                            yield return new($"wave2b/cleave/{cleave.Generation}/{other.Actor.Id}", rule.Component, default,
                                new FanTemplate(100f, ((FanTemplate)cleave.Shape!).AngleRadians), origin, MathF.Atan2(delta.X, delta.Z));
                        }
                }
                continue;
            }
            if (IsWave2BTowerRule(rule))
            {
                foreach (var zone in Wave2BTowerNavigation(viewer, rule)) yield return zone;
                continue;
            }
            if (IsTerminusLacerator && rule.Component == "Meteor")
            {
                if (wave2BMeteorSafezone != null)
                    yield return new($"wave2b/meteor/{wave2BMeteorSafezone.Generation}", rule.Component,
                        wave2BMeteorSafezone.Activation, wave2BMeteorSafezone.Shape, Center, 0f);
                continue;
            }
            if (IsWave2BSpreadRule(rule))
            {
                foreach (var zone in Wave2BSpreadNavigation(viewer, rule, party)) yield return zone;
                continue;
            }
            if (IsWave2BCastStackRule(rule))
            {
                var stacks = Casts.Where(c => c.Rule == rule && c.Target != null && !c.Target.Actor.Dead)
                    .Select(c => new Wave2BStackEntry(rule, c.Target!, ((CircleTemplate)rule.Shape!).Radius,
                        rule.MinStackSize, rule.MaxStackSize, c.Activation, c.Generation))
                    .ToArray();
                foreach (var zone in Wave2BGenericStackNavigation(viewer, rule, stacks, party)) yield return zone;
                continue;
            }
            if (IsLunarOdin && rule.Component == "GungnirSpread")
            {
                foreach (var b in wave2BIconBaits.Where(x => !x.Source.Actor.Dead))
                {
                    if (!ReferenceEquals(b.Target, viewer))
                        yield return new($"wave2b/bait/{b.Gen}", rule.Component, b.Activation,
                            new CircleTemplate(b.Radius), b.Target.Actor.Position with { Y = 0 }, 0f);
                    else
                        foreach (var other in party.Where(p => !ReferenceEquals(p, viewer)))
                            yield return new($"wave2b/bait/{b.Gen}/{other.Actor.Id}", rule.Component, b.Activation,
                                new CircleTemplate(b.Radius), other.Actor.Position with { Y = 0 }, 0f);
                }
                continue;
            }
            if (rule.Kind == BozjaRuleKind.GuardParry)
            {
                foreach (var (id, state) in wave2BParries)
                {
                    if (Actors.GetValueOrDefault(id) is not { Destroyed: false } target) continue;
                    var forbidden = state & 15 | state >> 4 & 15;
                    if ((forbidden & GuardAttackSide(viewer, target)) == 0 || viewer.Actor.TargetId != id) continue;
                    foreach (var (bit, degrees) in new (int, float)[] { (1, 0f), (4, 90f), (2, 180f), (8, 270f) })
                        if ((forbidden & bit) != 0)
                            yield return new($"wave2b/parry/{id}/{bit}", rule.Component, DateTime.MaxValue,
                                new FanTemplate(100f, 2f * (45f * MathConstants.DegToRad)),
                                target.Actor.Position with { Y = 0 }, target.Actor.Rotation + degrees * MathConstants.DegToRad);
                }
                continue;
            }
            if (rule.Kind is BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster or BozjaRuleKind.TimedCastHint or BozjaRuleKind.CastGaze or BozjaRuleKind.Adds)
                continue;
            foreach (var aoe in visible.Where(a => a.Cast.Rule == rule && a.Risky))
                yield return new($"wave2b/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                    aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        }
    }

    private IEnumerable<BozjaDamage> QuestBossWave2BDamage()
    {
        if (!Active) yield break;
        foreach (var rule in Definition.Rules)
        {
            if (rule.Kind == BozjaRuleKind.Raidwide)
            {
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    yield return new(PartyMask(_ => true), Activation(c.Source), "Raidwide");
                continue;
            }
            if (rule.Kind == BozjaRuleKind.Tankbuster)
            {
                foreach (var c in Casts.Where(c => c.Rule == rule))
                {
                    var spell = c.Source.Cast;
                    if (spell == null) continue;
                    var target = spell.TargetId == c.Source.Actor.Id ? c.Source.Actor.TargetId : spell.TargetId;
                    var slot = Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot)
                        .FirstOrDefault(p => p.EntityId == target)?.Slot;
                    yield return new(slot is { } idx ? 1UL << idx : 0UL, Activation(c.Source), "Tankbuster");
                }
                continue;
            }
            if (IsWave2BTowerRule(rule))
            {
                var towers = Casts.Where(c => c.Rule == rule).ToArray();
                if (towers.Length != 0)
                    yield return new(PartyMask(a => towers.Any(t => Wave2BInsideTower(t, a))), towers[0].Activation, "Raidwide");
                continue;
            }
            if (IsLunarOdin && rule.Component == "GungnirSpread")
            {
                var baits = wave2BIconBaits.Where(b => !b.Source.Actor.Dead).ToArray();
                if (baits.Length != 0)
                {
                    var mask = PartyMask(p => baits.Any(b => ReferenceEquals(b.Target, p)));
                    if (mask != 0) yield return new(mask, baits[0].Activation, "Raidwide");
                }
            }
        }
    }

    internal IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> QuestBossWave2BImportantPlayers(BozjaActor viewer)
    {
        if (!Active || !HasQuestBossWave2BDrawing) yield break;
        foreach (var member in Party)
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false } actor
                || ReferenceEquals(actor, viewer)) continue;
            var danger = Casts.Any(c => IsWave2BSpreadRule(c.Rule) && ReferenceEquals(c.Target, actor));
            var interesting = !danger && (wave2BSelfDestructStacks.Any(s => !s.Target.Actor.Dead && ReferenceEquals(s.Target, actor))
                || wave2BIconBaits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor))
                || Casts.Any(c => IsWave2BCastStackRule(c.Rule) && ReferenceEquals(c.Target, actor)));
            if (danger || interesting) yield return (actor, danger, null);
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> QuestBossWave2BForegroundOutlines(BozjaActor viewer)
    {
        if (!Active || !HasQuestBossWave2BDrawing) yield break;
        foreach (var rule in Definition.Rules)
        {
            if (IsTerminusIdolizer && rule.Component == "SelfDestruct")
            {
                foreach (var s in wave2BSelfDestructStacks.Where(x => !x.Target.Actor.Dead))
                    yield return Wave2BStackOutline(viewer, s);
                continue;
            }
            if (IsWave2BCleaveRule(rule))
            {
                foreach (var cleave in Wave2BCleaves(rule))
                    yield return (cleave with { Origin = DungeonEncounter.QuantizedDungeonPosition(cleave.Origin) }, false);
                continue;
            }
            if (IsWave2BTowerRule(rule))
            {
                foreach (var t in Casts.Where(c => c.Rule == rule))
                {
                    var inside = Wave2BInsideTower(t, viewer);
                    var numInside = Wave2BTowerNumInside(t);
                    var safe = numInside < rule.TowerMaxSoakers || inside && numInside <= rule.TowerMaxSoakers;
                    if (safe) yield return (t, true);
                    else if (inside && numInside > rule.TowerMaxSoakers) yield return (t, false);
                }
                continue;
            }
            if (IsWave2BSpreadRule(rule))
            {
                foreach (var s in Casts.Where(c => c.Rule == rule && c.Target != null && !c.Target.Actor.Dead))
                    yield return (new(s.Generation, rule, s.Source, DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position), 0f, s.Activation)
                    {
                        ShapeOverride = s.Shape,
                    }, false);
                continue;
            }
            if (IsWave2BCastStackRule(rule))
            {
                foreach (var s in Casts.Where(c => c.Rule == rule && c.Target != null && !c.Target.Actor.Dead))
                    yield return Wave2BStackOutline(viewer, new(rule, s.Target!, ((CircleTemplate)rule.Shape!).Radius,
                        rule.MinStackSize, rule.MaxStackSize, s.Activation, s.Generation));
                continue;
            }
            if (IsLunarOdin && rule.Component == "GungnirSpread")
            {
                foreach (var b in wave2BIconBaits.Where(x => !x.Source.Actor.Dead && ReferenceEquals(x.Target, viewer)))
                    yield return (new(b.Gen, rule, b.Target, b.Target.Actor.Position with { Y = 0 }, 0f, b.Activation)
                    {
                        ShapeOverride = new CircleTemplate(b.Radius),
                    }, false);
            }
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> QuestBossWave2BForegroundLines()
    {
        yield break;
    }

    internal IEnumerable<(string Key, Vector3[] Points, bool Active)> QuestBossWave2BArcs()
    {
        if (!Active || !IsLunarRavana) yield break;
        foreach (var actor in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid == 0x3201u))
        {
            if (!wave2BParries.TryGetValue(actor.Actor.Id, out var state)) continue;
            foreach (var (bit, degrees) in new (int, float)[] { (1, 0f), (2, 180f), (4, 90f), (8, 270f) })
            {
                if (((state & 15 | state >> 4 & 15) & bit) == 0) continue;
                var direction = actor.Actor.Rotation + degrees * MathConstants.DegToRad;
                var min = direction - 45f * MathConstants.DegToRad;
                var max = direction + 45f * MathConstants.DegToRad;
                var segments = Math.Clamp((int)MathF.Ceiling(MathF.Abs(max - min) * 24f / MathF.PI), 2, 64);
                var points = new Vector3[segments + 1];
                for (var i = 0; i <= segments; ++i)
                {
                    var (sin, cos) = Math.SinCos(min + (max - min) * i / segments);
                    points[i] = actor.Actor.Position + new Vector3(1.5f * (float)sin, 0f, 1.5f * (float)cos);
                }
                yield return ($"wave2b/parry/{actor.BirthOrder}/{bit}", points, (state & bit) != 0);
            }
        }
    }

    internal IEnumerable<(BozjaActor Actor, int ColorKind)> QuestBossWave2BDrawEnemies()
    {
        if (!HasQuestBossWave2BDrawing) yield break;
        if (IsTelotekGamma || IsLunarRavana)
        {
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable
                && a.Actor.Kind == 2 && (a.Actor.IsEnemy ?? a.Actor.Hostile)))
                yield return (a, 0);
            yield break;
        }
        if (IsLunarOdin)
        {
            if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
                yield return (Primary, 0);
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid == 0x3218u))
                yield return (a, 0);
            yield break;
        }
        if (IsTheSapphireWeapon)
        {
            if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
                yield return (Primary, 0);
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable
                && a.Actor.Oid is 0x2DFCu or 0x2DFDu))
                yield return (a, 0);
            yield break;
        }
        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
            yield return (Primary, 0);
    }

    internal int? QuestBossWave2BTargetPriority(BozjaActor viewer, ReplayActorState actor)
    {
        if (!Active || !IsQuestBossWave2B) return null;
        if (IsLunarOdin)
            return actor.Oid == 0x3218u ? 0 : null;
        if (IsLunarRavana)
        {
            if (wave2BParries.TryGetValue(actor.Id, out var state) && (state & 15) != 0
                && Actors.GetValueOrDefault(actor.Id) is { Destroyed: false } target
                && ((state & 15 | state >> 4 & 15) & GuardAttackSide(viewer, target)) != 0)
                return -2;
            return actor.Statuses.Any(s => s.Id == 325u) ? -3 : null;
        }
        if (IsTheSapphireWeapon)
            return actor.Statuses.Any(s => s.Id == 775u) ? -3 : 1;
        return null;
    }

    private List<BozjaActor> Wave2BActiveParty()
        => Party.Select(p => Actors.GetValueOrDefault(p.EntityId))
            .Where(a => a is { Destroyed: false, Actor.Dead: false }).Select(a => a!).ToList();

    private IEnumerable<BozjaCast> Wave2BCleaves(BozjaRule rule)
    {
        foreach (var enemy in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable
            && a.Actor.Oid == rule.EnemyOid && a.Cast == null))
        {
            if (Actors.GetValueOrDefault(enemy.Actor.TargetId) is not { } target) continue;
            var delta = target.Actor.Position - enemy.Actor.Position;
            yield return new(-enemy.BirthOrder, rule, enemy, enemy.Actor.Position with { Y = 0 },
                MathF.Atan2(delta.X, delta.Z), default) { Target = target };
        }
    }

    private static bool Wave2BInsideTower(BozjaCast tower, BozjaActor actor)
    {
        var r = ((CircleTemplate)tower.Shape!).Radius;
        return DistanceSquared(actor.Actor.Position, tower.Origin) <= r * r;
    }

    private int Wave2BTowerNumInside(BozjaCast tower)
    {
        var count = 0;
        foreach (var member in Party)
            if (member.Slot is >= 0 and < 64
                && Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false, Actor.Dead: false } actor
                && Wave2BInsideTower(tower, actor))
                ++count;
        return count;
    }

    private IEnumerable<BozjaHint> Wave2BTowerHints(BozjaActor viewer, BozjaRule rule)
    {
        var towers = Casts.Where(c => c.Rule == rule).ToArray();
        if (towers.Length == 0) yield break;
        foreach (var t in towers)
        {
            if (!Wave2BInsideTower(t, viewer)) continue;
            var count = Wave2BTowerNumInside(t);
            if (count < rule.TowerMinSoakers) yield return new("Too few soakers in the tower!");
            else if (count > rule.TowerMaxSoakers) yield return new("Too many soakers in the tower!");
            else yield return new("Soak the tower!", false);
            yield break;
        }
        if (towers.Any(t => Wave2BTowerNumInside(t) < rule.TowerMaxSoakers))
            yield return new("Soak the tower!");
    }

    private IEnumerable<BozjaZone> Wave2BTowerNavigation(BozjaActor viewer, BozjaRule rule)
    {
        var towers = Casts.Where(c => c.Rule == rule).ToArray();
        if (towers.Length == 0) yield break;
        var radius = ((CircleTemplate)rule.Shape!).Radius;
        var inTower = towers.Any(t => Wave2BInsideTower(t, viewer)
            && Wave2BTowerNumInside(t) is var c && c >= rule.TowerMinSoakers && c <= rule.TowerMaxSoakers);
        var join = new List<Vector3>();
        var forbidden = new List<BozjaCast>();
        foreach (var t in towers)
        {
            var inside = Wave2BInsideTower(t, viewer);
            var count = Wave2BTowerNumInside(t);
            var correct = count >= rule.TowerMinSoakers && count <= rule.TowerMaxSoakers;
            if (count < rule.TowerMaxSoakers || inside && correct) join.Add(t.Origin);
            else if (count > rule.TowerMaxSoakers || !inside && correct) forbidden.Add(t);
        }
        if (join.Count > 0)
            yield return new($"wave2b/tower/{towers[0].Generation}/join", rule.Component, towers[0].Activation,
                null, default, 0f, join.ToArray(), JoinRadius: radius);
        else if (!inTower)
            foreach (var t in forbidden)
                yield return new($"wave2b/tower/{t.Generation}/avoid", rule.Component, towers[0].Activation,
                    t.Shape, t.Origin, 0f);
    }

    private IEnumerable<BozjaHint> Wave2BSpreadHints(BozjaActor viewer, BozjaRule rule)
    {
        var spreads = Casts.Where(c => c.Rule == rule && c.Target != null && !c.Target.Actor.Dead).ToArray();
        if (spreads.Length == 0) yield break;
        var radius = ((CircleTemplate)rule.Shape!).Radius;
        var radiusSq = radius * radius;
        var party = Wave2BActiveParty();
        foreach (var s in spreads)
        {
            if (!ReferenceEquals(s.Target, viewer)) continue;
            var tpos = DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position);
            var inDanger = party.Any(p => !ReferenceEquals(p, viewer) && DistanceSquared(p.Actor.Position, tpos) <= radiusSq);
            yield return new("Spread!", inDanger);
            break;
        }
        if (spreads.Any(s => !ReferenceEquals(s.Target, viewer)
            && DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position)) <= radiusSq))
            yield return new("GTFO from spreads!");
    }

    private IEnumerable<BozjaZone> Wave2BSpreadNavigation(BozjaActor viewer, BozjaRule rule, List<BozjaActor> party)
    {
        if (party.Count < 2) yield break;
        var spreads = Casts.Where(c => c.Rule == rule && c.Target != null && !c.Target.Actor.Dead).ToArray();
        if (spreads.Length == 0) yield break;
        var radius = ((CircleTemplate)rule.Shape!).Radius;
        var aiRadius = radius + 1f;
        foreach (var s in spreads)
        {
            if (!ReferenceEquals(s.Target, viewer))
            {
                yield return new($"wave2b/spread/{s.Generation}", rule.Component, s.Activation,
                    new CircleTemplate(aiRadius), DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position), 0f);
            }
            else
            {
                foreach (var p in party)
                {
                    if (spreads.Any(other => ReferenceEquals(other.Target, p))) continue;
                    yield return new($"wave2b/spread/{s.Generation}/{p.Actor.Id}", rule.Component, s.Activation,
                        new CircleTemplate(aiRadius), DungeonEncounter.QuantizedDungeonPosition(p.Actor.Position), 0f);
                }
            }
        }
    }

    private IEnumerable<BozjaHint> Wave2BGenericStackHints(BozjaActor viewer, Wave2BStackEntry[] stacks)
    {
        if (stacks.Length == 0) yield break;
        var party = Wave2BActiveParty();
        foreach (var s in stacks)
        {
            if (!ReferenceEquals(s.Target, viewer)) continue;
            var tpos = DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position);
            var rSq = s.Radius * s.Radius;
            var numStacked = 1 + party.Count(a => !ReferenceEquals(a, viewer) && DistanceSquared(a.Actor.Position, tpos) <= rSq);
            var overlap = party.Any(a => !ReferenceEquals(a, viewer) && DistanceSquared(a.Actor.Position, tpos) <= rSq
                && stacks.Any(other => ReferenceEquals(other.Target, a)));
            yield return new("Stack!", overlap || numStacked < s.MinSize || numStacked > s.MaxSize);
            yield break;
        }
        var participating = 0;
        var unsatisfied = 0;
        foreach (var s in stacks)
        {
            var tpos = DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position);
            var rSq = s.Radius * s.Radius;
            if (DistanceSquared(viewer.Actor.Position, tpos) <= rSq) { ++participating; continue; }
            var numInside = 1 + party.Count(p => !ReferenceEquals(p, s.Target) && DistanceSquared(p.Actor.Position, tpos) <= rSq);
            if (numInside < s.MinSize) ++unsatisfied;
        }
        if (participating > 1 || (participating == 0 && unsatisfied > 0)) yield return new("Stack!");
        else if (participating == 1) yield return new("Stack!", false);
    }

    private IEnumerable<BozjaZone> Wave2BGenericStackNavigation(BozjaActor viewer, BozjaRule rule, Wave2BStackEntry[] stacks, List<BozjaActor> party)
    {
        if (party.Count < 2 || stacks.Length == 0) yield break;
        var isStackTarget = stacks.Any(x => ReferenceEquals(x.Target, viewer));
        foreach (var s in stacks)
        {
            if (!ReferenceEquals(s.Target, viewer)) continue;
            var candidates = party.Where(p => !ReferenceEquals(p, viewer) && !stacks.Any(o => ReferenceEquals(o.Target, p)))
                .Select(p => (ISbExDistanceTemplate)new SbExInvertedCircleSdfTemplate(p.Actor.Position with { Y = 0 }, s.Radius * 0.5f))
                .ToArray();
            if (candidates.Length != 0)
                yield return new($"wave2b/stack-target/{s.Gen}", rule.Component, s.Activation,
                    new SbExIntersectionSdfTemplate(candidates), Center, 0f);
        }
        var joinPoints = new List<Vector3>();
        var joinRadius = stacks[0].Radius;
        foreach (var s in stacks.Where(x => !ReferenceEquals(x.Target, viewer)))
        {
            var tpos = DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position);
            var rSq = s.Radius * s.Radius;
            var numInside = party.Count(p => DistanceSquared(p.Actor.Position, tpos) <= rSq);
            var isInside = DistanceSquared(viewer.Actor.Position, tpos) <= rSq;
            if (!isStackTarget && ((!isInside && numInside < s.MaxSize) || (isInside && numInside <= s.MaxSize)))
            {
                joinPoints.Add(tpos);
                joinRadius = s.Radius;
            }
            else
            {
                yield return new($"wave2b/stack-avoid/{s.Gen}", rule.Component, s.Activation,
                    new CircleTemplate(!isStackTarget ? s.Radius : 2f * s.Radius), tpos, 0f);
            }
        }
        if (joinPoints.Count == 1)
        {
            yield return new($"wave2b/stack-join/{stacks[0].Gen}", rule.Component, stacks[0].Activation,
                new SbExInvertedCircleSdfTemplate(joinPoints[0], joinRadius), joinPoints[0], 0f);
        }
        else if (joinPoints.Count > 1)
        {
            yield return new($"wave2b/stack-join-union/{stacks[0].Gen}", rule.Component, stacks[0].Activation,
                null, Center, 0f, joinPoints.ToArray(), JoinRadius: joinRadius, ExclusiveJoin: true);
        }
    }

    private (BozjaCast Cast, bool Safe) Wave2BStackOutline(BozjaActor viewer, Wave2BStackEntry entry)
    {
        var tpos = DungeonEncounter.QuantizedDungeonPosition(entry.Target.Actor.Position);
        var danger = false;
        if (!ReferenceEquals(entry.Target, viewer))
        {
            var rSq = entry.Radius * entry.Radius;
            var party = Wave2BActiveParty();
            var numInside = party.Count(p => DistanceSquared(p.Actor.Position, tpos) <= rSq);
            var isInside = DistanceSquared(viewer.Actor.Position, tpos) <= rSq;
            danger = (!isInside && numInside >= entry.MaxSize) || (isInside && numInside > entry.MaxSize);
        }
        return (new(entry.Gen, entry.Rule, entry.Target, tpos, 0f, entry.Activation)
        {
            ShapeOverride = new CircleTemplate(entry.Radius),
        }, !danger);
    }
}
