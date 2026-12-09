using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.Shared;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private sealed record Wave2CQueuedAoe(
        BozjaRule Rule,
        GeometryTemplate Shape,
        Vector3 Origin,
        float Rotation,
        DateTime Activation,
        long Gen);

    private sealed record Wave2CLineStackBait(
        BozjaRule Rule,
        BozjaActor Source,
        BozjaActor Target,
        DateTime Activation,
        int MaxCasts,
        long Gen);

    private sealed record Wave2CDwarfTether(BozjaActor Source, BozjaActor Target, DateTime Activation);

    private readonly List<Wave2CQueuedAoe> wave2CTerminusRects = [];
    private readonly List<Wave2CLineStackBait> wave2CLineStacks = [];
    private readonly List<BozjaActor> wave2CLosCasters = [];
    private Vector3? wave2CLosOrigin;
    private BozjaCast? wave2CLosSight;
    private Wave2CDwarfTether? wave2CDwarfTether;

    internal bool IsRanjit => Definition.Key == "Ranjit";
    internal bool IsArchUltima => Definition.Key == "ArchUltima";
    internal bool IsBovian => Definition.Key == "Bovian";
    internal bool IsTadricTheVainglorious => Definition.Key == "TadricTheVainglorious";
    internal bool IsBalamQuitz => Definition.Key == "BalamQuitz";
    internal bool IsYxtlilton => Definition.Key == "Yxtlilton";

    internal bool IsQuestBossWave2C => IsRanjit || IsArchUltima || IsBovian
        || IsTadricTheVainglorious || IsBalamQuitz || IsYxtlilton;

    internal bool HasQuestBossWave2CDrawing => IsQuestBossWave2C && Active && Primary != null && !Completed;

    internal bool QuestBossWave2CCheckPull(BozjaActor primary, BozjaActor viewer)
    {
        _ = viewer;
        return (primary.Actor.Targetable || Definition.PullWhileUntargetable) && primary.Actor.InCombat;
    }

    private void ClearQuestBossWave2C()
    {
        if (!IsQuestBossWave2C)
        {
            return;
        }

        wave2CTerminusRects.Clear();
        wave2CLineStacks.Clear();
        wave2CLosCasters.Clear();
        wave2CLosOrigin = null;
        wave2CLosSight = null;
        wave2CDwarfTether = null;
    }

    private void BeginQuestBossWave2C()
    {
        ClearQuestBossWave2C();
        ReplayWave2CRules(Definition.Rules);
    }

    private void ReplayWave2CRules(IEnumerable<BozjaRule> rules)
    {
        var active = rules.ToArray();
        foreach (var rule in active)
        {
            foreach (var actor in Actors.Values.OrderBy(a => a.BirthOrder))
            {
                if (actor.Cast != null)
                {
                    StartQuestBossWave2CRule(actor, rule);
                }

                if (IsTadricTheVainglorious && rule.Component == "TankbusterTether" && actor.ObservedTether.Id == 84u)
                {
                    QuestBossWave2CTether(actor, actor.ObservedTether, false);
                }
            }
        }
    }

    private void QuestBossWave2CStart(BozjaActor actor)
    {
        foreach (var rule in Definition.Rules)
        {
            StartQuestBossWave2CRule(actor, rule);
        }
    }

    private bool StartQuestBossWave2CRule(BozjaActor actor, BozjaRule rule)
    {
        if (!actor.NativeNpc || actor.Cast is not { } cast)
        {
            return false;
        }

        var aid = cast.ActionId;
        if (!rule.Actions.Contains(aid))
        {
            return false;
        }

        if (IsArchUltima && rule.Component == "TerminusEstRects")
        {
            if (aid == 18889u)
            {
                var act = Activation(actor);
                var origin = cast.Location with { Y = 0 };
                var rot = cast.Rotation ?? 0f;
                var qtr = 90f * MathConstants.DegToRad;
                var shape = RayRectangleTemplate.Symmetric(4f, 40f);
                wave2CTerminusRects.Add(new(rule, shape, origin, rot, act, ++serial));
                wave2CTerminusRects.Add(new(rule, shape, origin, rot - qtr, act, ++serial));
                wave2CTerminusRects.Add(new(rule, shape, origin, rot + qtr, act, ++serial));
            }

            return true;
        }

        if (IsBovian && rule.Component == "TwoThousandMinaSlash")
        {
            if (aid == 16601u)
            {
                wave2CLosCasters.Add(actor);
                RefreshWave2CLos();
            }

            return true;
        }

        if (IsBovian && rule.Component is "ZoomIn" or "PassageOfArms")
        {
            return true;
        }

        if (IsTadricTheVainglorious && rule.Component == "TankbusterTether")
        {
            return true;
        }

        if (IsTadricTheVainglorious && rule.Component == "SanctifiedFireIII")
        {
            if (Actors.GetValueOrDefault(cast.TargetId) is { Actor.Oid: 0x2915u } stackTarget)
            {
                Casts.Add(new(++serial, rule, actor, cast.Location with { Y = 0 }, cast.Rotation ?? 0f, Activation(actor))
                {
                    Target = stackTarget,
                    Action = aid,
                });
            }

            return true;
        }

        var castOrigin = cast.Location with { Y = 0 };
        var targetActor = rule.Kind is BozjaRuleKind.Stack or BozjaRuleKind.Spread
            ? Actors.GetValueOrDefault(cast.TargetId)
            : null;
        if (rule.Kind is BozjaRuleKind.Stack or BozjaRuleKind.Spread && targetActor == null)
        {
            return true;
        }

        Casts.Add(new(++serial, rule, actor, castOrigin, cast.Rotation ?? 0f, Activation(actor))
        {
            Target = targetActor,
            Action = aid,
        });
        return true;
    }

    private void QuestBossWave2CFinish(BozjaActor actor, ReplayCast spell)
    {
        if (!actor.NativeNpc)
        {
            return;
        }

        var aid = spell.ActionId;
        if (IsBovian && aid == 16601u)
        {
            wave2CLosCasters.Remove(actor);
            RefreshWave2CLos();
        }

        foreach (var rule in Definition.Rules)
        {
            if (!rule.Actions.Contains(aid))
            {
                continue;
            }

            if (rule.Kind is BozjaRuleKind.Stack or BozjaRuleKind.Spread)
            {
                for (var i = 0; i < Casts.Count; ++i)
                {
                    var c = Casts[i];
                    if (c.Rule == rule && c.Target?.Actor.Id == spell.TargetId)
                    {
                        Casts.RemoveAt(i);
                        break;
                    }
                }

                continue;
            }

            for (var i = 0; i < Casts.Count; ++i)
            {
                var c = Casts[i];
                if (c.Rule == rule && ReferenceEquals(c.Source, actor))
                {
                    Casts.RemoveAt(i);
                    break;
                }
            }
        }
    }

    private void QuestBossWave2CEffect(BozjaActor caster, uint action, ulong target, Vector3? pos)
    {
        _ = pos;
        if (!Active || !IsQuestBossWave2C || !caster.NativeNpc)
        {
            return;
        }

        if (IsArchUltima && action == 18789u)
        {
            wave2CTerminusRects.Clear();
            return;
        }

        if (IsBovian)
        {
            if (action == 16599u && Actors.GetValueOrDefault(target) is { } zoomTarget)
            {
                var rule = Definition.Rules.Single(r => r.Component == "ZoomIn");
                wave2CLineStacks.Add(new(rule, caster, zoomTarget, Now.AddSeconds(5.1d), 1, ++serial));
            }
            else if (action == 16598u)
            {
                if (wave2CLineStacks.Count == 1
                    && wave2CLineStacks[0].Target.Actor.Id != target
                    && Actors.GetValueOrDefault(target) is { } retargeted)
                {
                    wave2CLineStacks[0] = wave2CLineStacks[0] with { Target = retargeted };
                }

                for (var i = 0; i < wave2CLineStacks.Count; ++i)
                {
                    var b = wave2CLineStacks[i];
                    if (b.Target.Actor.Id == target)
                    {
                        var remaining = b.MaxCasts - 1;
                        if (remaining == 0)
                        {
                            wave2CLineStacks.RemoveAt(i);
                        }
                        else
                        {
                            wave2CLineStacks[i] = b with { MaxCasts = remaining };
                        }

                        return;
                    }
                }
            }

            return;
        }

        if (IsTadricTheVainglorious && action == 15543u)
        {
            wave2CDwarfTether = null;
        }
    }

    private void QuestBossWave2CIcon(BozjaActor actor, uint icon, ulong target)
    {
        _ = actor;
        _ = icon;
        _ = target;
    }

    private void QuestBossWave2CStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        _ = actor;
        _ = status;
        _ = gain;
    }

    private void QuestBossWave2CTether(BozjaActor source, (uint Id, ulong Target) tether, bool remove)
    {
        if (!Active || !IsTadricTheVainglorious || remove)
        {
            return;
        }

        if (tether.Id == 84u && Actors.GetValueOrDefault(tether.Target) is { } target)
        {
            wave2CDwarfTether = new(source, target, wave2CDwarfTether?.Activation ?? Now.AddSeconds(10d));
        }
    }

    private void UpdateQuestBossWave2C()
    {
        if (!Active || !IsQuestBossWave2C)
        {
            return;
        }

        if (IsRanjit)
        {
            var ranjit = Actors.Values
                .OrderBy(a => a.BirthOrder)
                .FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x295Du);
            if ((ranjit != null && ranjit.Statuses.Any(s => s?.Id == 783u)) || ContentFinderId != 680)
            {
                Active = false;
                Completed = true;
                Casts.Clear();
                ClearQuestBossWave2C();
            }
        }
    }

    private void RefreshWave2CLos()
    {
        var active = wave2CLosCasters
            .Where(c => !c.Destroyed && c.Cast != null)
            .MinBy(c => Activation(c));
        wave2CLosOrigin = active?.Cast?.Location is { } loc ? loc with { Y = 0 } : null;
        wave2CLosSight = null;
        if (wave2CLosOrigin is not { } origin || active == null)
        {
            return;
        }

        var blockers = Actors.Values
            .Where(a => !a.Destroyed && a.Actor.Oid == 0x2978u)
            .OrderBy(a => a.BirthOrder)
            .ToList();
        if (blockers.Count == 0)
        {
            return;
        }

        var rule = Definition.Rules.Single(r => r.Component == "TwoThousandMinaSlash");
        wave2CLosSight = new(++serial, rule, active, Center, 0f, Activation(active))
        {
            ShapeOverride = new BozjaMeteorTemplate(
                new(Center, origin, blockers, 40f, excludeHitboxes: false, sourceIndexedDistance: true)),
        };
    }

    private IEnumerable<BozjaAoe> QuestBossWave2CVisible(BozjaActor? viewer)
    {
        if (!Active)
        {
            yield break;
        }

        foreach (var rule in Definition.Rules)
        {
            if (IsRanjit && rule.Component == "LightningVoidzone")
            {
                foreach (var p in Wave2CLightningVoidzones())
                {
                    yield return new(
                        new(-465000L - p.BirthOrder, rule, p, p.Actor.Position with { Y = 0 }, p.Actor.Rotation, default)
                        {
                            ShapeOverride = new CircleTemplate(6f),
                        },
                        false);
                }

                continue;
            }

            if (IsArchUltima && rule.Component == "TerminusEstRects")
            {
                foreach (var r in wave2CTerminusRects)
                {
                    yield return new(
                        new(r.Gen, rule, Primary!, r.Origin, r.Rotation, r.Activation)
                        {
                            ShapeOverride = r.Shape,
                        },
                        false);
                }

                continue;
            }

            if (IsBovian && rule.Component == "ZoomIn")
            {
                var baits = Wave2CActiveLineStacks();
                var viewerId = viewer?.Actor.Id ?? 0u;
                var isBaitTarget = viewerId != 0 && baits.Any(b => b.Target.Actor.Id == viewerId);
                foreach (var b in baits)
                {
                    var safe = viewerId != 0
                        && ((isBaitTarget && b.Target.Actor.Id == viewerId)
                            || (!isBaitTarget && b.Target.Actor.Id != viewerId));
                    yield return new(
                        new(b.Gen, rule, b.Source, b.Source.Actor.Position with { Y = 0 }, Wave2CLineStackRotation(b), b.Activation)
                        {
                            ShapeOverride = RayRectangleTemplate.Symmetric(8f, 42f),
                        },
                        false,
                        true,
                        SafeColor: safe);
                }

                continue;
            }

            if (IsBovian && rule.Component == "TwoThousandMinaSlash")
            {
                if (wave2CLosSight is { } sight)
                {
                    yield return new(sight, false, true, SafeColor: true);
                }

                continue;
            }

            if (IsBovian && rule.Component == "PassageOfArms")
            {
                if (Wave2CPassageOfArms() is { } passage)
                {
                    yield return new(
                        new(-466000L - passage.Paladin.BirthOrder, rule, passage.Paladin,
                            passage.Paladin.Actor.Position with { Y = 0 }, passage.Rotation, passage.Activation)
                        {
                            ShapeOverride = new FanTemplate(8f, 2f * (60f * MathConstants.DegToRad)),
                        },
                        false,
                        true,
                        SafeColor: true);
                }

                continue;
            }

            if (IsBalamQuitz && rule.Component == "RonkanAura")
            {
                if (Wave2CRonkanAuraCenter() is { } aura)
                {
                    yield return new(
                        new(-467000L - aura.BirthOrder, rule, aura, aura.Actor.Position with { Y = 0 }, 0f, default)
                        {
                            ShapeOverride = new CircleTemplate(10f),
                        },
                        false,
                        true,
                        SafeColor: true);
                }

                continue;
            }

            if (rule.Kind == BozjaRuleKind.Aoe)
            {
                var list = Casts.Where(c => c.Rule == rule && c.Drawable).Take(rule.MaxCasts).ToArray();
                for (var i = 0; i < list.Length; ++i)
                {
                    yield return new(list[i], rule.MaxDangerColor is { } max && list.Length > max && i < max, true);
                }
            }
        }
    }

    private IEnumerable<BozjaHint> QuestBossWave2CHints(BozjaActor viewer)
    {
        if (!Active)
        {
            yield break;
        }

        var visible = QuestBossWave2CVisible(viewer).ToArray();
        foreach (var rule in Definition.Rules)
        {
            if (IsRanjit && rule.Component == "LightningVoidzone")
            {
                if (Wave2CLightningVoidzones().Any(p => DistanceSquared(viewer.Actor.Position, p.Actor.Position) <= 36f))
                {
                    yield return new("GTFO from voidzone!");
                }

                continue;
            }

            if (IsBovian && rule.Component == "ZoomIn")
            {
                foreach (var hint in Wave2CZoomInHints(viewer))
                {
                    yield return hint;
                }

                continue;
            }

            if (IsBovian && rule.Component == "TwoThousandMinaSlash")
            {
                if (wave2CLosSight is { } sight
                    && !sight.Contains(viewer.Actor.Position)
                    && wave2CLosOrigin is { } origin
                    && DistanceSquared(origin, viewer.Actor.Position) < 1600f)
                {
                    yield return new("Hide behind obstacle!");
                }

                continue;
            }

            if (IsBovian && rule.Component == "PassageOfArms")
            {
                if (Wave2CPassageOfArms() is { } passage
                    && !DungeonSourceGeometry.Contains(
                        new FanTemplate(8f, 2f * (60f * MathConstants.DegToRad)),
                        passage.Paladin.Actor.Position with { Y = 0 },
                        passage.Rotation,
                        viewer.Actor.Position))
                {
                    yield return new("Hide behind tank!");
                }

                continue;
            }

            if (IsTadricTheVainglorious && rule.Component == "TankbusterTether")
            {
                if (wave2CDwarfTether?.Target.Actor.Oid == 0x2917u)
                {
                    yield return new("Take tether!");
                }

                continue;
            }

            if (IsBalamQuitz && rule.Component == "RonkanAura")
            {
                continue;
            }

            if (rule.Kind == BozjaRuleKind.Stack)
            {
                foreach (var hint in Wave2CStackHints(viewer, rule))
                {
                    yield return hint;
                }

                continue;
            }

            if (rule.Kind == BozjaRuleKind.Spread)
            {
                foreach (var hint in Wave2CSpreadHints(viewer, rule))
                {
                    yield return hint;
                }

                continue;
            }

            if (rule.Kind == BozjaRuleKind.Raidwide)
            {
                continue;
            }

            if (rule.Kind == BozjaRuleKind.Aoe || (IsArchUltima && rule.Component == "TerminusEstRects"))
            {
                if (visible.Any(a => a.Cast.Rule == rule && a.Risky && a.Cast.Contains(viewer.Actor.Position)))
                {
                    yield return new("GTFO from aoe!");
                }
            }
        }
    }

    private IEnumerable<string> QuestBossWave2CGlobalHints()
    {
        if (!Active)
        {
            yield break;
        }

        foreach (var rule in Definition.Rules)
        {
            if (rule.GlobalHint && Casts.Any(c => c.Rule == rule))
            {
                yield return rule.Hint ?? "Raidwide";
            }
        }
    }

    private IEnumerable<BozjaZone> QuestBossWave2CNavigation(BozjaActor viewer)
    {
        if (!Active)
        {
            yield break;
        }

        var visible = QuestBossWave2CVisible(viewer).ToArray();
        var party = Wave2CActiveParty();
        foreach (var rule in Definition.Rules)
        {
            if (IsRanjit && rule.Component == "LightningVoidzone")
            {
                foreach (var p in Wave2CLightningVoidzones())
                {
                    yield return new(
                        $"wave2c/voidzone/{p.BirthOrder}",
                        rule.Component,
                        default,
                        new CircleTemplate(6f),
                        p.Actor.Position with { Y = 0 },
                        0f,
                        Obstacle: true);
                }

                continue;
            }

            if (IsBovian && rule.Component == "ZoomIn")
            {
                var baits = Wave2CActiveLineStacks();
                if (baits.Length != 0)
                {
                    yield return new(
                        $"wave2c/zoomin/{baits[0].Gen}",
                        rule.Component,
                        baits[0].Activation,
                        new SbExInvertedCircleSdfTemplate(Center, 3f),
                        Center,
                        0f);
                }

                continue;
            }

            if (IsBovian && rule.Component == "TwoThousandMinaSlash")
            {
                if (wave2CLosSight is { } sight)
                {
                    yield return new(
                        $"wave2c/los/{sight.Generation}",
                        rule.Component,
                        sight.Activation,
                        sight.Shape,
                        Center,
                        0f);
                }

                continue;
            }

            if (IsBovian && rule.Component == "PassageOfArms")
            {
                if (Wave2CPassageOfArms() is { } passage)
                {
                    var pos = passage.Paladin.Actor.Position with { Y = 0 };
                    yield return new(
                        $"wave2c/passage/{passage.Paladin.BirthOrder}",
                        rule.Component,
                        passage.Activation,
                        new WindurstInvertedConeTemplate(pos, 8f, passage.Rotation, 60f * MathConstants.DegToRad),
                        pos,
                        0f);
                }

                continue;
            }

            if (IsTadricTheVainglorious && rule.Component == "TankbusterTether")
            {
                if (wave2CDwarfTether is { } tether && tether.Target.Actor.Oid == 0x2917u)
                {
                    var from = tether.Source.Actor.Position with { Y = 0 };
                    var to = tether.Target.Actor.Position with { Y = 0 };
                    var dx = to.X - from.X;
                    var dz = to.Z - from.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    var invLen = 1f / len;
                    yield return new(
                        "wave2c/dwarf-tether",
                        rule.Component,
                        tether.Activation,
                        new SbExInvertedRectSdfTemplate(from, dx * invLen, dz * invLen, len, 0f, 1f),
                        Center,
                        0f);
                }

                continue;
            }

            if (IsBalamQuitz && rule.Component == "RonkanAura")
            {
                if (Wave2CRonkanAuraCenter() is { } aura)
                {
                    var pos = aura.Actor.Position with { Y = 0 };
                    yield return new(
                        $"wave2c/ronkan/{aura.BirthOrder}",
                        rule.Component,
                        Now.AddSeconds(5d),
                        new SbExInvertedCircleSdfTemplate(pos, 10f),
                        pos,
                        0f);
                }

                continue;
            }

            if (rule.Kind == BozjaRuleKind.Stack)
            {
                foreach (var zone in Wave2CStackNavigation(viewer, rule, party))
                {
                    yield return zone;
                }

                if (IsYxtlilton && rule.Component == "CodexOfGravity")
                {
                    var rawStacks = Casts.Where(c => c.Rule == rule && c.Target != null).ToArray();
                    if (rawStacks.Length != 0)
                    {
                        yield return new(
                            $"wave2c/gravity-center/{rawStacks[0].Generation}",
                            rule.Component,
                            rawStacks[0].Activation,
                            new SbExInvertedCircleSdfTemplate(Center, 1.5f),
                            Center,
                            0f);
                    }
                }

                continue;
            }

            if (rule.Kind == BozjaRuleKind.Spread)
            {
                foreach (var zone in Wave2CSpreadNavigation(viewer, rule, party))
                {
                    yield return zone;
                }

                continue;
            }

            if (rule.Kind == BozjaRuleKind.Raidwide)
            {
                continue;
            }

            if (rule.Kind == BozjaRuleKind.Aoe || (IsArchUltima && rule.Component == "TerminusEstRects"))
            {
                foreach (var aoe in visible.Where(a => a.Cast.Rule == rule && a.Risky))
                {
                    yield return new(
                        $"wave2c/{rule.Component}/{aoe.Cast.Generation}",
                        rule.Component,
                        aoe.Cast.Activation,
                        aoe.Cast.Shape,
                        aoe.Cast.Origin,
                        aoe.Cast.Rotation);
                }
            }
        }
    }

    private IEnumerable<BozjaDamage> QuestBossWave2CDamage()
    {
        if (!Active)
        {
            yield break;
        }

        foreach (var rule in Definition.Rules)
        {
            if (rule.Kind == BozjaRuleKind.Raidwide)
            {
                foreach (var c in Casts.Where(c => c.Rule == rule))
                {
                    yield return new(PartyMask(_ => true), Activation(c.Source), "Raidwide");
                }
            }
        }
    }

    internal IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> QuestBossWave2CImportantPlayers(BozjaActor viewer)
    {
        if (!Active || !HasQuestBossWave2CDrawing)
        {
            yield break;
        }

        var lineBaits = IsBovian ? Wave2CActiveLineStacks() : [];
        foreach (var member in Party)
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false } actor
                || ReferenceEquals(actor, viewer))
            {
                continue;
            }

            var danger = Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Spread
                && c.Target != null && !c.Target.Actor.Dead && ReferenceEquals(c.Target, actor));
            var interesting = !danger && (
                lineBaits.Any(b => ReferenceEquals(b.Target, actor))
                || Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Stack
                    && c.Target != null && !c.Target.Actor.Dead && ReferenceEquals(c.Target, actor)));
            if (danger || interesting)
            {
                yield return (actor, danger, null);
            }
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> QuestBossWave2CForegroundOutlines(BozjaActor viewer)
    {
        if (!Active || !HasQuestBossWave2CDrawing)
        {
            yield break;
        }

        var party = Wave2CActiveParty();
        foreach (var rule in Definition.Rules)
        {
            if (rule.Kind == BozjaRuleKind.Stack)
            {
                var stacks = Casts.Where(c => c.Rule == rule && c.Target != null && !c.Target.Actor.Dead).ToArray();
                if (stacks.Length == 0)
                {
                    continue;
                }

                var radius = ((CircleTemplate)rule.Shape!).Radius;
                var radiusSq = radius * radius;
                var viewerIsStack = stacks.Any(s => ReferenceEquals(s.Target, viewer));
                foreach (var s in stacks)
                {
                    var tpos = DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position);
                    var dangerColor = false;
                    if (!ReferenceEquals(s.Target, viewer))
                    {
                        var numInside = party.Count(p => DistanceSquared(p.Actor.Position, tpos) <= radiusSq);
                        var isInside = DistanceSquared(viewer.Actor.Position, tpos) <= radiusSq;
                        dangerColor = (!isInside && numInside >= rule.MaxStackSize)
                            || (isInside && numInside > rule.MaxStackSize)
                            || viewerIsStack;
                    }

                    yield return (
                        new(s.Generation, rule, s.Source, tpos, 0f, s.Activation)
                        {
                            ShapeOverride = s.Shape,
                        },
                        !dangerColor);
                }
            }
            else if (rule.Kind == BozjaRuleKind.Spread)
            {
                foreach (var s in Casts.Where(c => c.Rule == rule && c.Target != null && !c.Target.Actor.Dead))
                {
                    yield return (
                        new(s.Generation, rule, s.Source, DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position), 0f, s.Activation)
                        {
                            ShapeOverride = s.Shape,
                        },
                        false);
                }
            }
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> QuestBossWave2CForegroundLines()
    {
        if (!Active || !HasQuestBossWave2CDrawing)
        {
            yield break;
        }

        if (IsTadricTheVainglorious && wave2CDwarfTether is { } tether)
        {
            yield return (tether.Source.Actor.Position, tether.Target.Actor.Position, false, true);
        }
    }

    internal IEnumerable<(BozjaActor Actor, int ColorKind)> QuestBossWave2CDrawEnemies()
    {
        if (!HasQuestBossWave2CDrawing)
        {
            yield break;
        }

        if (IsRanjit)
        {
            foreach (var a in Actors.Values
                .Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid == 0x295Du)
                .OrderBy(a => a.BirthOrder))
            {
                yield return (a, 0);
            }

            if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
            {
                yield return (Primary, 0);
            }

            yield break;
        }

        if (IsArchUltima || IsBovian || IsTadricTheVainglorious || IsYxtlilton)
        {
            foreach (var a in Actors.Values
                .Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable
                    && a.Actor.Kind == 2 && (a.Actor.IsEnemy ?? a.Actor.Hostile))
                .OrderBy(a => a.BirthOrder))
            {
                yield return (a, 0);
            }

            yield break;
        }

        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
        {
            yield return (Primary, 0);
        }
    }

    internal int? QuestBossWave2CTargetPriority(BozjaActor viewer, ReplayActorState actor)
    {
        if (!Active || !IsQuestBossWave2C)
        {
            return null;
        }

        if (IsArchUltima)
        {
            return actor.Oid switch
            {
                0x2C9Cu => 2,
                0x2C99u => 1,
                _ => 0,
            };
        }

        if (IsTadricTheVainglorious)
        {
            return actor.Statuses.Any(s => s.Id == 775u)
                ? 0
                : actor.TargetId == viewer.Actor.Id ? 2 : 1;
        }

        return null;
    }

    private List<BozjaActor> Wave2CActiveParty()
        => Party
            .OrderBy(p => p.Slot)
            .Select(p => Actors.GetValueOrDefault(p.EntityId))
            .Where(a => a is { Destroyed: false, Actor.Dead: false })
            .Select(a => a!)
            .ToList();

    private IEnumerable<BozjaActor> Wave2CLightningVoidzones()
        => Actors.Values
            .Where(a => !a.Destroyed && a.Actor.Oid == 0x1E9685u && a.Actor.EventState != 7)
            .OrderBy(a => a.BirthOrder);

    private Wave2CLineStackBait[] Wave2CActiveLineStacks()
        => wave2CLineStacks.Where(b => !b.Source.Actor.Dead).ToArray();

    private static float Wave2CLineStackRotation(Wave2CLineStackBait bait)
    {
        if (ReferenceEquals(bait.Source, bait.Target))
        {
            return bait.Source.Actor.Rotation;
        }

        var dx = bait.Target.Actor.Position.X - bait.Source.Actor.Position.X;
        var dz = bait.Target.Actor.Position.Z - bait.Source.Actor.Position.Z;
        return MathF.Atan2(dx, dz);
    }

    private (BozjaActor Paladin, float Rotation, DateTime Activation)? Wave2CPassageOfArms()
    {
        if (Primary == null || Primary.Destroyed || Primary.Cast is not { ActionId: 16604u })
        {
            return null;
        }

        var paladin = Actors.Values
            .OrderBy(a => a.BirthOrder)
            .FirstOrDefault(a => !a.Destroyed && a.Statuses.Any(s => s?.Id == 1900u));
        if (paladin == null)
        {
            return null;
        }

        return (paladin, paladin.Actor.Rotation + 180f * MathConstants.DegToRad, Activation(Primary));
    }

    private BozjaActor? Wave2CRonkanAuraCenter()
        => Actors.Values
            .OrderBy(a => a.BirthOrder)
            .FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1EADA5u);

    private static bool Wave2CContainsRay(Vector3 origin, float rotation, float length, float halfWidth, Vector3 point)
    {
        var (sin, cos) = Math.SinCos(rotation);
        var dx = point.X - origin.X;
        var dz = point.Z - origin.Z;
        var along = dx * (float)sin + dz * (float)cos;
        var side = dx * (float)cos - dz * (float)sin;
        return along >= 0f && along <= length && side >= -halfWidth && side <= halfWidth;
    }

    private IEnumerable<BozjaHint> Wave2CZoomInHints(BozjaActor viewer)
    {
        var baits = Wave2CActiveLineStacks();
        if (baits.Length == 0)
        {
            yield break;
        }

        var viewerId = viewer.Actor.Id;
        var isBaitTarget = false;
        var isInBaitShape = false;
        foreach (var b in baits)
        {
            if (b.Target.Actor.Id == viewerId)
            {
                isBaitTarget = true;
                continue;
            }

            if (Wave2CContainsRay(b.Source.Actor.Position with { Y = 0 }, Wave2CLineStackRotation(b), 42f, 4f, viewer.Actor.Position))
            {
                isInBaitShape = true;
            }
        }

        var isBaitTargetAndInExtraStack = false;
        if (isBaitTarget)
        {
            foreach (var b in baits)
            {
                if (b.Target.Actor.Id == viewerId)
                {
                    continue;
                }

                if (Wave2CContainsRay(b.Source.Actor.Position with { Y = 0 }, Wave2CLineStackRotation(b), 42f, 4f, viewer.Actor.Position))
                {
                    isBaitTargetAndInExtraStack = true;
                    break;
                }
            }
        }

        if (!isBaitTarget && !isInBaitShape)
        {
            yield return new("Stack!", true);
        }
        else
        {
            yield return new("Stack!", false);
        }

        if (isBaitTarget && isBaitTargetAndInExtraStack)
        {
            yield return new("GTFO from other stacks!", true);
        }
    }

    private IEnumerable<BozjaHint> Wave2CStackHints(BozjaActor viewer, BozjaRule rule)
    {
        var stacks = Casts.Where(c => c.Rule == rule && c.Target != null && !c.Target.Actor.Dead).ToArray();
        if (stacks.Length == 0)
        {
            yield break;
        }

        var party = Wave2CActiveParty();
        var radius = ((CircleTemplate)rule.Shape!).Radius;
        var radiusSq = radius * radius;
        foreach (var s in stacks)
        {
            if (ReferenceEquals(s.Target, viewer))
            {
                var tpos = DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position);
                var numStacked = 1 + party.Count(a => !ReferenceEquals(a, viewer) && DistanceSquared(a.Actor.Position, tpos) <= radiusSq);
                var overlap = party.Any(a => !ReferenceEquals(a, viewer)
                    && DistanceSquared(a.Actor.Position, tpos) <= radiusSq
                    && stacks.Any(other => ReferenceEquals(other.Target, a)));
                yield return new("Stack!", overlap || numStacked < rule.MinStackSize || numStacked > rule.MaxStackSize);
                yield break;
            }
        }

        var participating = 0;
        var unsatisfied = 0;
        foreach (var s in stacks)
        {
            var tpos = DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position);
            if (DistanceSquared(viewer.Actor.Position, tpos) <= radiusSq)
            {
                ++participating;
                continue;
            }

            var numInside = 1 + party.Count(p => !ReferenceEquals(p, s.Target) && DistanceSquared(p.Actor.Position, tpos) <= radiusSq);
            if (numInside < rule.MinStackSize)
            {
                ++unsatisfied;
            }
        }

        if (participating > 1 || (participating == 0 && unsatisfied > 0))
        {
            yield return new("Stack!");
        }
        else if (participating == 1)
        {
            yield return new("Stack!", false);
        }
    }

    private IEnumerable<BozjaZone> Wave2CStackNavigation(BozjaActor viewer, BozjaRule rule, List<BozjaActor> party)
    {
        if (party.Count < 2)
        {
            yield break;
        }

        var stacks = Casts.Where(c => c.Rule == rule && c.Target != null && !c.Target.Actor.Dead).ToArray();
        if (stacks.Length == 0)
        {
            yield break;
        }

        var radius = ((CircleTemplate)rule.Shape!).Radius;
        var radiusSq = radius * radius;
        foreach (var s in stacks)
        {
            if (ReferenceEquals(s.Target, viewer))
            {
                var candidates = party
                    .Where(p => !ReferenceEquals(p, viewer) && !stacks.Any(o => ReferenceEquals(o.Target, p)))
                    .Select(p => (ISbExDistanceTemplate)new SbExInvertedCircleSdfTemplate(p.Actor.Position with { Y = 0 }, radius * 0.5f))
                    .ToArray();
                if (candidates.Length != 0)
                {
                    yield return new(
                        $"wave2c/stack-target/{s.Generation}",
                        rule.Component,
                        s.Activation,
                        new SbExIntersectionSdfTemplate(candidates),
                        Center,
                        0f);
                }
            }
        }

        var isStackTarget = stacks.Any(x => ReferenceEquals(x.Target, viewer));
        var joinPoints = new List<BozjaCast>();
        foreach (var s in stacks)
        {
            if (ReferenceEquals(s.Target, viewer))
            {
                continue;
            }

            var tpos = DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position);
            var numInside = party.Count(p => DistanceSquared(p.Actor.Position, tpos) <= radiusSq);
            var isInside = DistanceSquared(viewer.Actor.Position, tpos) <= radiusSq;
            if ((!isInside && numInside < rule.MaxStackSize) || (isInside && numInside <= rule.MaxStackSize))
            {
                joinPoints.Add(s);
            }
            else
            {
                yield return new(
                    $"wave2c/stack-avoid/{s.Generation}",
                    rule.Component,
                    s.Activation,
                    new CircleTemplate(!isStackTarget ? radius : 2f * radius),
                    tpos,
                    0f);
            }
        }

        if (joinPoints.Count == 1)
        {
            var only = joinPoints[0];
            var tpos = DungeonEncounter.QuantizedDungeonPosition(only.Target!.Actor.Position);
            yield return new(
                $"wave2c/stack-join/{only.Generation}",
                rule.Component,
                stacks[0].Activation,
                new SbExInvertedCircleSdfTemplate(tpos, radius),
                tpos,
                0f);
        }
        else if (joinPoints.Count > 1)
        {
            var shapes = joinPoints
                .Select(j => (ISbExDistanceTemplate)new SbExInvertedCircleSdfTemplate(
                    DungeonEncounter.QuantizedDungeonPosition(j.Target!.Actor.Position), radius))
                .ToArray();
            yield return new(
                "wave2c/stack-join-union",
                rule.Component,
                stacks[0].Activation,
                new SbExUnionSdfTemplate(shapes),
                Center,
                0f);
        }
    }

    private IEnumerable<BozjaHint> Wave2CSpreadHints(BozjaActor viewer, BozjaRule rule)
    {
        var spreads = Casts.Where(c => c.Rule == rule && c.Target != null && !c.Target.Actor.Dead).ToArray();
        if (spreads.Length == 0)
        {
            yield break;
        }

        var party = Wave2CActiveParty();
        var radius = ((CircleTemplate)rule.Shape!).Radius;
        var radiusSq = radius * radius;
        foreach (var s in spreads)
        {
            if (ReferenceEquals(s.Target, viewer))
            {
                var tpos = DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position);
                var inDanger = party.Any(p => !ReferenceEquals(p, viewer) && DistanceSquared(p.Actor.Position, tpos) <= radiusSq);
                yield return new("Spread!", inDanger);
                break;
            }
        }

        foreach (var s in spreads)
        {
            if (!ReferenceEquals(s.Target, viewer)
                && DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position)) <= radiusSq)
            {
                yield return new("GTFO from spreads!");
                yield break;
            }
        }
    }

    private IEnumerable<BozjaZone> Wave2CSpreadNavigation(BozjaActor viewer, BozjaRule rule, List<BozjaActor> party)
    {
        if (party.Count < 2)
        {
            yield break;
        }

        var spreads = Casts.Where(c => c.Rule == rule && c.Target != null && !c.Target.Actor.Dead).ToArray();
        if (spreads.Length == 0)
        {
            yield break;
        }

        var avoidRadius = ((CircleTemplate)rule.Shape!).Radius + 1f;
        foreach (var s in spreads)
        {
            if (!ReferenceEquals(s.Target, viewer))
            {
                yield return new(
                    $"wave2c/spread/{s.Generation}",
                    rule.Component,
                    s.Activation,
                    new CircleTemplate(avoidRadius),
                    DungeonEncounter.QuantizedDungeonPosition(s.Target!.Actor.Position),
                    0f);
            }
            else
            {
                foreach (var p in party)
                {
                    if (spreads.Any(o => ReferenceEquals(o.Target, p)))
                    {
                        continue;
                    }

                    yield return new(
                        $"wave2c/spread/{s.Generation}/{p.Actor.Id}",
                        rule.Component,
                        s.Activation,
                        new CircleTemplate(avoidRadius),
                        DungeonEncounter.QuantizedDungeonPosition(p.Actor.Position),
                        0f);
                }
            }
        }
    }
}
