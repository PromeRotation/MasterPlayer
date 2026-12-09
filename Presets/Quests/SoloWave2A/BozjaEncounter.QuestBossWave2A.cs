using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly string[] GrynewahtP0Rules =
    [
        "AugmentedUprising", "AugmentedSuffering", "Overpower", "Heartstopper",
        "GrandSword", "MagitekRay", "GrandStrike", "ShrapnelShell",
        "Firebomb", "MagitekMissiles", "Bounds",
    ];

    private static readonly string[] GrynewahtP1Rules =
    [
        "AugmentedUprising", "AugmentedSuffering", "Overpower", "Heartstopper",
        "GrandSword", "MagitekRay", "GrandStrike", "ShrapnelShell",
        "Firebomb", "MagitekMissiles", "ReaperAI",
    ];

    private static readonly string[] SaduP0Rules =
    [
        "P1Hints", "DispellingWind", "Epigraph", "Whisper",
        "Blizzard", "Tornado", "Epigraph1",
    ];

    private static readonly string[] SaduP1Rules =
    [
        "P2Hints", "YshtolaAI", "Scales", "FlatlandFury",
        "FlatlandFuryEnrage", "ViolentEarth", "WindChisel",
    ];

    private static readonly uint[] GrynewahtAddOids =
    [
        0x1960u, 0x1961u, 0x1962u, 0x1963u, 0x1964u, 0x1965u, 0x1966u,
    ];

    private static readonly uint[] FurcasTrashOids =
    [
        0x3EA7u, 0x3D75u, 0x3D72u, 0x3D74u, 0x3EA2u, 0x3EA3u,
    ];

    private static readonly uint[] TakingAStandEnemyOids =
    [
        0x4211u, 0x4219u, 0x421Au, 0x421Bu, 0x4216u, 0x4217u, 0x4218u,
    ];

    private sealed record Wave2AGravCast(BozjaActor Source, DateTime Activation, long Gen);
    private sealed record Wave2AGravEvent(Vector3 Pos, DateTime Activation, long Gen);
    private sealed record Wave2ALineStack(BozjaActor Source, BozjaActor Target, DateTime Activation, int Remaining, long Gen);
    private sealed record Wave2AKnockbackCast(BozjaActor Source, Vector3 Origin, float Rotation, DateTime Activation);
    private sealed record Wave2AQueuedAoe(BozjaRule Rule, GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation, long Gen);

    internal bool IsFF15Garuda => Definition.Key == "FF15Garuda";
    internal bool IsGrynewaht => Definition.Key == "Grynewaht";
    internal bool IsHostileSkyArmor => Definition.Key == "HostileSkyArmor";
    internal bool IsSaduHeavensflame => Definition.Key == "SaduHeavensflame";
    internal bool IsFurcas => Definition.Key == "Furcas";
    internal bool IsTakingAStand => Definition.Key == "TakingAStand";

    internal bool IsQuestBossWave2A => IsFF15Garuda || IsGrynewaht || IsHostileSkyArmor
        || IsSaduHeavensflame || IsFurcas || IsTakingAStand;

    internal bool IsQuestBossWave2ACustomExit => IsGrynewaht || IsHostileSkyArmor
        || IsSaduHeavensflame || IsTakingAStand;

    internal bool HasQuestBossWave2ADrawing => IsQuestBossWave2A && Active && Primary != null && !Completed;
    internal int QuestBossWave2APhase => wave2APhase;
    internal float QuestBossWave2ASampleRadius => wave2ASampleRadius;

    internal IEnumerable<BozjaRule> QuestBossWave2ARules
    {
        get
        {
            if (IsGrynewaht)
            {
                var names = wave2APhase == 0 ? GrynewahtP0Rules : GrynewahtP1Rules;
                return names.Select(n => Definition.Rules.Single(r => r.Component == n));
            }
            if (IsSaduHeavensflame)
            {
                var names = wave2APhase == 0 ? SaduP0Rules : SaduP1Rules;
                return names.Select(n => Definition.Rules.Single(r => r.Component == n));
            }
            return Definition.Rules;
        }
    }

    private int wave2APhase;
    private float wave2ASampleRadius;

    // FF15Garuda state
    private readonly List<BozjaActor> wave2AGustStacks = [];
    private readonly List<Wave2AGravCast> wave2AGravByCast = [];
    private readonly List<Wave2AGravEvent> wave2AGravByEvent = [];
    private readonly List<Wave2ALineStack> wave2ALineStacks = [];
    private readonly List<Wave2AKnockbackCast> wave2AMiniSupercellKbs = [];

    // Grynewaht state
    private BozjaActor? wave2AGrynewahtP2;

    // TakingAStand state
    private Wave2AQueuedAoe? wave2ARoarArenaAoe;
    private readonly List<Wave2AQueuedAoe> wave2AMagickedStandards = [];
    private DateTime wave2AKickdownActivation;
    private DateTime wave2AGreatLeapActivation;
    private BozjaActor? wave2AGreatLeapSource;
    private readonly List<Wave2AQueuedAoe> wave2ASelfSacrifices = [];

    internal bool QuestBossWave2ACheckPull(BozjaActor primary, BozjaActor viewer)
        => (primary.Actor.Targetable || Definition.PullWhileUntargetable) && primary.Actor.InCombat;

    internal bool QuestBossWave2ARuleActive(BozjaRule rule)
    {
        if (IsGrynewaht)
        {
            return (wave2APhase == 0 ? GrynewahtP0Rules : GrynewahtP1Rules).Contains(rule.Component);
        }
        if (IsSaduHeavensflame)
        {
            return (wave2APhase == 0 ? SaduP0Rules : SaduP1Rules).Contains(rule.Component);
        }
        return IsQuestBossWave2A;
    }

    private void ClearQuestBossWave2A()
    {
        if (!IsQuestBossWave2A)
        {
            return;
        }
        wave2APhase = 0;
        wave2ASampleRadius = Definition.SampleRadius;
        Arena = Definition.Arena;
        Center = Definition.Center;
        wave2AGustStacks.Clear();
        wave2AGravByCast.Clear();
        wave2AGravByEvent.Clear();
        wave2ALineStacks.Clear();
        wave2AMiniSupercellKbs.Clear();
        wave2AGrynewahtP2 = null;
        wave2ARoarArenaAoe = null;
        wave2AMagickedStandards.Clear();
        wave2AKickdownActivation = default;
        wave2AGreatLeapActivation = default;
        wave2AGreatLeapSource = null;
        wave2ASelfSacrifices.Clear();
    }

    private void BeginQuestBossWave2A()
    {
        ClearQuestBossWave2A();
        if (IsTakingAStand)
        {
            foreach (var actor in Actors.Values.OrderBy(a => a.BirthOrder))
            {
                QuestBossWave2AActorCreated(actor);
            }
        }
        foreach (var actor in Actors.Values)
        {
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
            {
                QuestBossWave2AStatus(actor, status, true);
            }
        }
        ReplayWave2ARules(QuestBossWave2ARules);
    }

    private void ReplayWave2ARules(IEnumerable<BozjaRule> rules)
    {
        var active = rules.ToArray();
        foreach (var rule in active)
        {
            foreach (var actor in Actors.Values)
            {
                if (actor.Cast != null)
                {
                    StartQuestBossWave2ARule(actor, rule);
                }
            }
        }
    }

    private void QuestBossWave2AActorCreated(BozjaActor actor)
    {
        if (!Active || !IsTakingAStand)
        {
            return;
        }
        if (actor.Actor.Oid == 0x1EBA1Fu)
        {
            wave2ARoarArenaAoe = null;
            Arena = QuestBossWave2ACatalog.TakingAStandDefaultArena;
            wave2ASampleRadius = QuestBossWave2ACatalog.TakingAStandDefaultRadius;
            return;
        }
        GeometryTemplate? shape = actor.Actor.Oid switch
        {
            0x4213u => new DonutTemplate(3f, 10f),
            0x4212u => new CircleTemplate(10f),
            _ => null,
        };
        if (shape != null)
        {
            var rule = Definition.Rules.Single(r => r.Component == "MagickedStandard");
            wave2AMagickedStandards.Add(new(rule, shape,
                DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), 0f, Now.AddSeconds(12.6d), ++serial));
        }
    }

    private void QuestBossWave2ADirector(uint command, uint param1 = 0, uint param2 = 0)
    {
        if (!Active || !IsGrynewaht || wave2APhase != 0 || command != 0x10000002u)
        {
            return;
        }
        Arena = QuestBossWave2ACatalog.GrynewahtCircleArena;
        Center = QuestBossWave2ACatalog.GrynewahtCircleCenter;
        wave2ASampleRadius = QuestBossWave2ACatalog.GrynewahtCircleRadius;
    }

    private void QuestBossWave2AStart(BozjaActor actor)
    {
        foreach (var rule in QuestBossWave2ARules)
        {
            StartQuestBossWave2ARule(actor, rule);
        }
    }

    private bool StartQuestBossWave2ARule(BozjaActor actor, BozjaRule rule)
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

        if (IsFF15Garuda)
        {
            if (rule.Component == "GravitationalForce" && aid == 14615u)
            {
                wave2AGravByCast.Add(new(actor, Activation(actor), ++serial));
                return true;
            }
            if (rule.Component == "MiniSupercellKB" && aid == 14612u)
            {
                wave2AMiniSupercellKbs.Add(new(actor, cast.Location with { Y = 0 }, cast.Rotation ?? 0f, Activation(actor)));
                return true;
            }
            if (rule.Component is "GustFront" or "MiniSupercell")
            {
                return true;
            }
        }
        else if (IsTakingAStand)
        {
            if (rule.Component == "RoarArenaChange" && aid == 37090u)
            {
                wave2ARoarArenaAoe = new(rule, new DonutTemplate(20f, 25f), Center, 0f, Activation(actor, 0.9d), ++serial);
                return true;
            }
            if (rule.Component == "Kickdown" && aid == 37101u)
            {
                wave2AKickdownActivation = Activation(actor);
                return true;
            }
            if (rule.Component == "GreatLeap")
            {
                if (aid == 37093u)
                {
                    wave2AGreatLeapActivation = Activation(actor, 0.2d);
                }
                return true;
            }
            if (rule.Component == "SelfSacrifice")
            {
                if (aid == 37104u)
                {
                    wave2ASelfSacrifices.Add(new(rule, new CircleTemplate(10f), cast.Location with { Y = 0 }, 0f, Activation(actor, 0.2d), ++serial));
                }
                return true;
            }
            if (rule.Component == "MagickedStandard")
            {
                return true;
            }
        }

        var origin = cast.Location with { Y = 0 };
        Casts.Add(new(++serial, rule, actor, origin, cast.Rotation ?? 0f, Activation(actor)) { Action = aid });
        return true;
    }

    private void QuestBossWave2AFinish(BozjaActor actor, ReplayCast spell)
    {
        if (!actor.NativeNpc)
        {
            return;
        }
        var aid = spell.ActionId;
        if (IsFF15Garuda)
        {
            if (aid == 14615u)
            {
                var idx = wave2AGravByCast.FindIndex(p => p.Source.Actor.Id == actor.Actor.Id);
                if (idx >= 0)
                {
                    wave2AGravByCast.RemoveAt(idx);
                }
            }
            else if (aid == 14612u)
            {
                var idx = wave2AMiniSupercellKbs.FindIndex(k => k.Source.Actor.Id == actor.Actor.Id);
                if (idx >= 0)
                {
                    wave2AMiniSupercellKbs.RemoveAt(idx);
                }
            }
        }
        else if (IsTakingAStand)
        {
            if (aid is 37099u or 37100u)
            {
                wave2AMagickedStandards.Clear();
            }
            else if (aid == 37101u)
            {
                wave2AKickdownActivation = default;
            }
        }

        for (var i = Casts.Count - 1; i >= 0; --i)
        {
            var c = Casts[i];
            if (ReferenceEquals(c.Source, actor) && QuestBossWave2ARuleActive(c.Rule) && c.Rule.Actions.Contains(aid))
            {
                Casts.RemoveAt(i);
            }
        }
    }

    private void QuestBossWave2AEffect(BozjaActor caster, uint action, ulong target, Vector3? pos)
    {
        if (!Active || !IsQuestBossWave2A || !caster.NativeNpc)
        {
            return;
        }
        if (IsFF15Garuda)
        {
            if (action == 14617u)
            {
                var noctis = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2651u).OrderBy(a => a.BirthOrder).FirstOrDefault();
                if (noctis != null)
                {
                    wave2AGustStacks.Add(noctis);
                }
            }
            else if (action == 14618u)
            {
                wave2AGustStacks.Clear();
            }
            else if (action == 14615u)
            {
                var p = Actors.GetValueOrDefault(target)?.Actor.Position ?? pos ?? default;
                wave2AGravByEvent.Add(new(p with { Y = 0 }, Now, ++serial));
            }
            else if (action == 14588u)
            {
                if (Actors.GetValueOrDefault(target) is { } targetActor)
                {
                    wave2ALineStacks.Add(new(caster, targetActor, Now.AddSeconds(5d), 1, ++serial));
                }
            }
            else if (action == 14612u)
            {
                if (wave2ALineStacks.Count == 1 && wave2ALineStacks[0].Target.Actor.Id != target
                    && Actors.GetValueOrDefault(target) is { } alt)
                {
                    wave2ALineStacks[0] = wave2ALineStacks[0] with { Target = alt };
                }
                for (var i = 0; i < wave2ALineStacks.Count; ++i)
                {
                    var b = wave2ALineStacks[i];
                    if (b.Target.Actor.Id == target)
                    {
                        var rem = b.Remaining - 1;
                        if (rem == 0)
                        {
                            wave2ALineStacks.RemoveAt(i);
                        }
                        else
                        {
                            wave2ALineStacks[i] = b with { Remaining = rem };
                        }
                        break;
                    }
                }
            }
        }
        else if (IsTakingAStand)
        {
            if (action == 37094u)
            {
                wave2AGreatLeapActivation = default;
                wave2AGreatLeapSource = null;
            }
            else if (action == 37105u)
            {
                wave2ASelfSacrifices.Clear();
            }
        }
    }

    private void QuestBossWave2AIcon(BozjaActor actor, uint icon, ulong target)
    {
    }

    private void QuestBossWave2AStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!Active || (!IsFF15Garuda && !IsTakingAStand))
        {
            return;
        }
        var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
        if (slot is < 0 or >= 64)
        {
            return;
        }
        var kind = status.Id switch
        {
            3054u or 160u or 1209u => 0,
            1722u or 2663u => 1,
            2345u => 2,
            _ => -1,
        };
        if (kind >= 0)
        {
            immunity[slot, kind] = gain ? status.ExpiresAt : default;
        }
    }

    private void QuestBossWave2ATether(BozjaActor source, (uint Id, ulong Target) tether, bool remove)
    {
    }

    private void UpdateQuestBossWave2A()
    {
        if (!Active || !IsQuestBossWave2A)
        {
            return;
        }
        if (IsFF15Garuda)
        {
            if (wave2AGravByEvent.Count != 0)
            {
                foreach (var s in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E91C1u).OrderBy(a => a.BirthOrder))
                {
                    for (var i = 0; i < wave2AGravByEvent.Count; ++i)
                    {
                        if (DistanceSquared(wave2AGravByEvent[i].Pos, s.Actor.Position) <= 4f)
                        {
                            wave2AGravByEvent.RemoveAt(i);
                            break;
                        }
                    }
                }
            }
            return;
        }
        if (IsGrynewaht)
        {
            wave2AGrynewahtP2 ??= Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x195Fu).OrderBy(a => a.BirthOrder).FirstOrDefault();
            if (wave2APhase == 0)
            {
                if (Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x195Fu))
                {
                    wave2APhase = 1;
                    Casts.Clear();
                    ReplayWave2ARules(QuestBossWave2ARules);
                }
            }
            else if (wave2AGrynewahtP2 != null && (wave2AGrynewahtP2.Destroyed || wave2AGrynewahtP2.Actor.Dead))
            {
                CompleteQuestBossWave2A();
            }
            return;
        }
        if (IsHostileSkyArmor)
        {
            if (ContentFinderId != 582)
            {
                CompleteQuestBossWave2A();
            }
            return;
        }
        if (IsSaduHeavensflame)
        {
            if (wave2APhase == 0)
            {
                if (Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x24A1u))
                {
                    wave2APhase = 1;
                    Center = QuestBossWave2ACatalog.SaduP2Center;
                    Arena = QuestBossWave2ACatalog.SaduP2Arena;
                    Casts.Clear();
                    ReplayWave2ARules(QuestBossWave2ARules);
                }
            }
            else
            {
                var viewerId = Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? SourcePlayerId;
                var viewer = Actors.GetValueOrDefault(viewerId);
                if (viewer == null || viewer.Destroyed || viewer.Actor.Dead)
                {
                    CompleteQuestBossWave2A();
                }
            }
            return;
        }
        if (IsTakingAStand)
        {
            if (Primary == null || Primary.Destroyed || Primary.Actor.Hp == 1)
            {
                CompleteQuestBossWave2A();
            }
        }
    }

    private void CompleteQuestBossWave2A()
    {
        Active = false;
        Completed = true;
        Casts.Clear();
        ClearQuestBossWave2A();
    }

    private bool IsWave2ATowerRule(BozjaRule rule)
        => (IsFurcas && rule.Component == "Explosion")
            || (IsTakingAStand && rule.Component == "RiotousRampage");

    private IEnumerable<BozjaAoe> QuestBossWave2AVisible(BozjaActor? viewer)
    {
        if (!Active)
        {
            yield break;
        }
        foreach (var rule in QuestBossWave2ARules)
        {
            if (IsFF15Garuda && rule.Component == "GravitationalForce")
            {
                foreach (var aoe in Wave2AGravitationalForceAoes(rule))
                {
                    yield return aoe;
                }
                continue;
            }
            if (IsFF15Garuda && rule.Component == "MiniSupercell")
            {
                foreach (var b in wave2ALineStacks)
                {
                    if (b.Source.Actor.Dead)
                    {
                        continue;
                    }
                    var origin = b.Source.Actor.Position with { Y = 0 };
                    var delta = (b.Target.Actor.Position with { Y = 0 }) - origin;
                    var rot = MathF.Atan2(delta.X, delta.Z);
                    yield return new(new(b.Gen, rule, b.Source, origin, rot, b.Activation)
                    {
                        ShapeOverride = RayRectangleTemplate.Symmetric(6f, 45f),
                    }, false, Risky: false, SafeColor: true);
                }
                continue;
            }
            if (IsGrynewaht && rule.Component == "Firebomb")
            {
                foreach (var p in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E86DFu && a.Actor.EventState != 7).OrderBy(a => a.BirthOrder))
                {
                    yield return new(new(-470000L - p.BirthOrder, rule, p, p.Actor.Position with { Y = 0 }, p.Actor.Rotation, default)
                    {
                        ShapeOverride = new CircleTemplate(4f),
                    }, false);
                }
                continue;
            }
            if (IsWave2ATowerRule(rule))
            {
                if (viewer != null)
                {
                    foreach (var t in Casts.Where(c => c.Rule == rule))
                    {
                        var radius = ((CircleTemplate)rule.Shape!).Radius;
                        var isInside = DistanceSquared(viewer.Actor.Position, t.Origin) <= radius * radius;
                        var numInside = Wave2ATowerNumInside(t.Origin, radius);
                        if (!isInside && numInside >= 1)
                        {
                            yield return new(t, false);
                        }
                    }
                }
                continue;
            }
            if (IsTakingAStand && rule.Component == "RoarArenaChange")
            {
                if (wave2ARoarArenaAoe is { } roar)
                {
                    yield return new(new(roar.Gen, rule, Primary!, roar.Origin, roar.Rotation, roar.Activation)
                    {
                        ShapeOverride = roar.Shape,
                    }, false);
                }
                continue;
            }
            if (IsTakingAStand && rule.Component == "MagickedStandard")
            {
                foreach (var m in wave2AMagickedStandards)
                {
                    yield return new(new(m.Gen, rule, Primary!, m.Origin, m.Rotation, m.Activation)
                    {
                        ShapeOverride = m.Shape,
                    }, false);
                }
                continue;
            }
            if (IsTakingAStand && rule.Component == "GreatLeap")
            {
                if (wave2AGreatLeapActivation != default)
                {
                    wave2AGreatLeapSource ??= Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x421Du).OrderBy(a => a.BirthOrder).FirstOrDefault();
                    if (wave2AGreatLeapSource != null)
                    {
                        yield return new(new(-471000L - wave2AGreatLeapSource.BirthOrder, rule, wave2AGreatLeapSource,
                            wave2AGreatLeapSource.Actor.Position with { Y = 0 }, 0f, wave2AGreatLeapActivation)
                        {
                            ShapeOverride = new CircleTemplate(18f),
                        }, false);
                    }
                }
                continue;
            }
            if (IsTakingAStand && rule.Component == "SelfSacrifice")
            {
                foreach (var s in wave2ASelfSacrifices)
                {
                    yield return new(new(s.Gen, rule, Primary!, s.Origin, s.Rotation, s.Activation)
                    {
                        ShapeOverride = s.Shape,
                    }, false);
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

    private IEnumerable<BozjaAoe> Wave2AGravitationalForceAoes(BozjaRule rule)
    {
        var shape = new CircleTemplate(5f);
        foreach (var p in wave2AGravByCast)
        {
            if (p.Source.Cast is not { } cast)
            {
                continue;
            }
            var origin = (Actors.GetValueOrDefault(cast.TargetId)?.Actor.Position ?? cast.Location) with { Y = 0 };
            yield return new(new(p.Gen, rule, p.Source, origin, 0f, p.Activation) { ShapeOverride = shape }, false);
        }
        foreach (var p in wave2AGravByEvent)
        {
            yield return new(new(p.Gen, rule, Primary!, p.Pos, 0f, p.Activation) { ShapeOverride = shape }, false);
        }
        foreach (var z in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E91C1u).OrderBy(a => a.BirthOrder))
        {
            yield return new(new(-472000L - z.BirthOrder, rule, z,
                DungeonEncounter.QuantizedDungeonPosition(z.Actor.Position), 0f, default)
            {
                ShapeOverride = shape,
            }, false);
        }
    }

    private IEnumerable<BozjaHint> QuestBossWave2AHints(BozjaActor viewer)
    {
        if (!Active)
        {
            yield break;
        }
        var visible = QuestBossWave2AVisible(viewer).ToArray();
        foreach (var rule in QuestBossWave2ARules)
        {
            if (IsFF15Garuda && rule.Component == "GustFront")
            {
                foreach (var hint in Wave2AGustFrontHints(viewer))
                {
                    yield return hint;
                }
                continue;
            }
            if (IsFF15Garuda && rule.Component == "GravitationalForce")
            {
                if (visible.Any(a => a.Cast.Rule == rule && a.Risky
                    && DungeonSourceGeometry.Contains(a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation, viewer.Actor.Position)))
                {
                    yield return new("GTFO from voidzone!");
                }
                continue;
            }
            if (IsFF15Garuda && rule.Component == "MiniSupercell")
            {
                foreach (var hint in Wave2ALineStackHints(viewer))
                {
                    yield return hint;
                }
                continue;
            }
            if (IsFF15Garuda && rule.Component == "MiniSupercellKB")
            {
                continue;
            }
            if (IsGrynewaht && rule.Component == "Firebomb")
            {
                if (Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x1E86DFu && a.Actor.EventState != 7
                    && DistanceSquared(viewer.Actor.Position, a.Actor.Position) <= 16f))
                {
                    yield return new("GTFO from voidzone!");
                }
                continue;
            }
            if (IsTakingAStand && rule.Component == "Kickdown")
            {
                if (QuestBossWave2AMovements(viewer, rule).Any(m => m.Unsafe))
                {
                    yield return new("About to be knocked into danger!");
                }
                continue;
            }
            if (IsWave2ATowerRule(rule))
            {
                foreach (var hint in Wave2ATowerHints(viewer, rule))
                {
                    yield return hint;
                }
                continue;
            }
            if (rule.Kind is BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster)
            {
                continue;
            }
            if (visible.Any(a => a.Cast.Rule == rule && a.Risky
                && DungeonSourceGeometry.Contains(a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation, viewer.Actor.Position)))
            {
                yield return new("GTFO from aoe!");
            }
        }
    }

    private IEnumerable<string> QuestBossWave2AGlobalHints()
    {
        if (!Active)
        {
            yield break;
        }
        foreach (var rule in QuestBossWave2ARules)
        {
            if (IsFF15Garuda && rule.Component == "MistralShriek")
            {
                if (Casts.Any(c => c.Rule == rule))
                {
                    var name = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2654u).OrderBy(a => a.BirthOrder).FirstOrDefault()?.Actor.Name ?? "";
                    yield return $"Use duty action to teleport to the {name} at the opposite side of Garuda!";
                }
                continue;
            }
            if (IsFF15Garuda && rule.Component == "Microburst")
            {
                if (Casts.Any(c => c.Rule == rule))
                {
                    var name = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2654u).OrderBy(a => a.BirthOrder).FirstOrDefault()?.Actor.Name ?? "";
                    yield return $"Keep using duty action on the {name}s to stay out of the AOE!";
                }
                continue;
            }
            if (IsFurcas && rule.Component == "Blackout2")
            {
                var first = Casts.FirstOrDefault(c => c.Rule == rule);
                if (first != null)
                {
                    var rem = first.Source.Cast != null ? Total(first.Source.Cast) + 0.3f - first.Source.Elapsed : 0f;
                    yield return $"{rule.Hint} {rem:f1}s left";
                }
                continue;
            }
            if (rule.GlobalHint && Casts.Any(c => c.Rule == rule))
            {
                yield return rule.Hint ?? "Raidwide";
            }
        }
    }

    private IEnumerable<BozjaZone> QuestBossWave2ANavigation(BozjaActor viewer)
    {
        if (!Active)
        {
            yield break;
        }
        var visible = QuestBossWave2AVisible(viewer).ToArray();
        var party = Wave2AActiveParty();
        foreach (var rule in QuestBossWave2ARules)
        {
            if (IsFF15Garuda && rule.Component == "GustFront")
            {
                foreach (var zone in Wave2AGustFrontNavigation(viewer, rule, party))
                {
                    yield return zone;
                }
                continue;
            }
            if (IsFF15Garuda && rule.Component == "MiniSupercell")
            {
                foreach (var zone in Wave2ALineStackNavigation(viewer, rule, party))
                {
                    yield return zone;
                }
                continue;
            }
            if (IsFF15Garuda && rule.Component == "MiniSupercellKB")
            {
                continue;
            }
            if (IsFF15Garuda && rule.Component == "MistralGaol")
            {
                continue;
            }
            if (IsGrynewaht && rule.Component == "Firebomb")
            {
                foreach (var p in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E86DFu && a.Actor.EventState != 7).OrderBy(a => a.BirthOrder))
                {
                    yield return new($"wave2a/firebomb/{p.BirthOrder}", rule.Component, default,
                        new CircleTemplate(4f), p.Actor.Position with { Y = 0 }, 0f, Obstacle: true);
                }
                continue;
            }
            if (IsSaduHeavensflame && rule.Component is "FlatlandFury" or "FlatlandFuryEnrage")
            {
                var count = Casts.Count(c => c.Rule == rule);
                if (rule.Component == "FlatlandFury" && count == 9)
                {
                    continue;
                }
                if (rule.Component == "FlatlandFuryEnrage" && count >= 9)
                {
                    continue;
                }
            }
            if (IsTakingAStand && rule.Component == "Kickdown")
            {
                if (wave2AKickdownActivation != default && Primary != null && !WindImmune(viewer, wave2AKickdownActivation))
                {
                    var mixed = wave2AMagickedStandards.Select(m => (m.Shape, m.Origin, m.Rotation)).ToArray();
                    yield return new("wave2a/kickdown", rule.Component, wave2AKickdownActivation,
                        new QuestBossWave2AKickdownSdfTemplate(Center, Primary.Actor.Position with { Y = 0 }, 18f, 20f, mixed),
                        Center, 0f);
                }
                continue;
            }
            if (IsWave2ATowerRule(rule))
            {
                foreach (var zone in Wave2ATowerNavigation(viewer, rule))
                {
                    yield return zone;
                }
                continue;
            }
            if (rule.Kind is BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster)
            {
                continue;
            }
            foreach (var aoe in visible.Where(a => a.Cast.Rule == rule && a.Risky))
            {
                yield return new($"wave2a/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                    aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            }
        }
    }

    private IEnumerable<BozjaDamage> QuestBossWave2ADamage()
    {
        if (!Active)
        {
            yield break;
        }
        foreach (var rule in QuestBossWave2ARules)
        {
            if (IsFF15Garuda && rule.Component == "MiniSupercell")
            {
                var active = wave2ALineStacks.Where(b => !b.Source.Actor.Dead).ToArray();
                if (active.Length != 0)
                {
                    yield return new(ulong.MaxValue, active.Min(b => b.Activation), "Shared");
                }
                continue;
            }
            if (IsWave2ATowerRule(rule))
            {
                var towers = Casts.Where(c => c.Rule == rule).ToArray();
                if (towers.Length != 0)
                {
                    var radius = ((CircleTemplate)rule.Shape!).Radius;
                    var radiusSq = radius * radius;
                    ulong mask = 0;
                    foreach (var p in Party)
                    {
                        if (p.Slot is < 0 or >= 64)
                        {
                            continue;
                        }
                        if (Actors.GetValueOrDefault(p.EntityId) is not { Destroyed: false, Actor.Dead: false } a)
                        {
                            continue;
                        }
                        if (towers.Any(t => DistanceSquared(a.Actor.Position, t.Origin) <= radiusSq))
                        {
                            mask |= 1UL << p.Slot;
                        }
                    }
                    yield return new(mask, towers[0].Activation, "Raidwide");
                }
                continue;
            }
            if (rule.Kind == BozjaRuleKind.Tankbuster)
            {
                foreach (var c in Casts.Where(c => c.Rule == rule))
                {
                    if (c.Source.Cast is not { } cast)
                    {
                        continue;
                    }
                    var targetId = cast.TargetId != c.Source.Actor.Id ? cast.TargetId : c.Source.Actor.TargetId;
                    var slot = Party.FirstOrDefault(p => p.EntityId == targetId)?.Slot ?? -1;
                    var mask = slot is >= 0 and < 64 ? 1UL << slot : 0UL;
                    yield return new(mask, Activation(c.Source), "Tankbuster");
                }
                continue;
            }
            if (rule.Kind == BozjaRuleKind.Raidwide)
            {
                foreach (var c in Casts.Where(c => c.Rule == rule))
                {
                    yield return new(PartyMask(_ => true), Activation(c.Source), "Raidwide");
                }
            }
        }
    }

    internal IEnumerable<(BozjaActor Actor, int ColorKind)> QuestBossWave2ADrawEnemies()
    {
        if (!HasQuestBossWave2ADrawing)
        {
            yield break;
        }
        if (IsFF15Garuda)
        {
            if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
            {
                yield return (Primary, 0);
            }
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid == 0x2651u))
            {
                yield return (a, 1);
            }
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid == 0x2654u))
            {
                yield return (a, 2);
            }
            yield break;
        }
        if (IsGrynewaht)
        {
            if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
            {
                yield return (Primary, 0);
            }
            foreach (var oid in GrynewahtAddOids)
            {
                foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid == oid))
                {
                    yield return (a, 0);
                }
            }
            yield break;
        }
        if (IsHostileSkyArmor || IsSaduHeavensflame)
        {
            foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable
                && a.Actor.Kind == 2 && (a.Actor.IsEnemy ?? a.Actor.Hostile)))
            {
                yield return (a, 0);
            }
            yield break;
        }
        if (IsFurcas)
        {
            if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
            {
                yield return (Primary, 0);
            }
            foreach (var oid in FurcasTrashOids)
            {
                foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid == oid))
                {
                    yield return (a, 0);
                }
            }
            yield break;
        }
        if (IsTakingAStand)
        {
            foreach (var oid in TakingAStandEnemyOids)
            {
                foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid == oid))
                {
                    yield return (a, 0);
                }
            }
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> QuestBossWave2AForegroundOutlines(BozjaActor viewer)
    {
        if (!Active || !HasQuestBossWave2ADrawing)
        {
            yield break;
        }
        if (IsFF15Garuda)
        {
            var rule = Definition.Rules.Single(r => r.Component == "GustFront");
            foreach (var t in wave2AGustStacks.Where(a => !a.Destroyed && !a.Actor.Dead))
            {
                yield return (new(-473000L - t.BirthOrder, rule, t,
                    DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position), 0f, default)
                {
                    ShapeOverride = new CircleTemplate(1.2f),
                }, true);
            }
        }
        foreach (var rule in QuestBossWave2ARules.Where(IsWave2ATowerRule))
        {
            var radius = ((CircleTemplate)rule.Shape!).Radius;
            foreach (var t in Casts.Where(c => c.Rule == rule))
            {
                var isInside = DistanceSquared(viewer.Actor.Position, t.Origin) <= radius * radius;
                var numInside = Wave2ATowerNumInside(t.Origin, radius);
                var safe = numInside < 1 || (isInside && numInside <= 1);
                if (safe)
                {
                    yield return (t, true);
                }
                else if (isInside && numInside > 1)
                {
                    yield return (t, false);
                }
            }
        }
    }

    internal IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> QuestBossWave2AImportantPlayers(BozjaActor viewer)
    {
        if (!Active || !HasQuestBossWave2ADrawing)
        {
            yield break;
        }
        if (IsFF15Garuda)
        {
            foreach (var member in Party)
            {
                if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false } actor
                    || ReferenceEquals(actor, viewer))
                {
                    continue;
                }
                var interesting = wave2AGustStacks.Any(t => !t.Destroyed && !t.Actor.Dead && ReferenceEquals(t, actor))
                    || wave2ALineStacks.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor));
                if (interesting)
                {
                    yield return (actor, false, null);
                }
            }
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> QuestBossWave2AForegroundLines()
    {
        yield break;
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Unsafe)> QuestBossWave2AMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsQuestBossWave2A)
        {
            yield break;
        }
        if (IsFF15Garuda && rule.Component == "MiniSupercellKB")
        {
            var from = viewer.Actor.Position with { Y = 0 };
            var rect = RayRectangleTemplate.Symmetric(6f, 45f);
            const float approxHitBoxRadius = 0.499f;
            const float maxIntersectionError = 0.5f - approxHitBoxRadius;
            foreach (var kb in wave2AMiniSupercellKbs)
            {
                if (WindImmune(viewer, kb.Activation))
                {
                    continue;
                }
                if (!DungeonSourceGeometry.Contains(rect, kb.Origin, kb.Rotation, from))
                {
                    continue;
                }
                var dx = from.X - kb.Origin.X;
                var dz = from.Z - kb.Origin.Z;
                var len = MathF.Sqrt(dx * dx + dz * dz);
                if (len == 0f)
                {
                    continue;
                }
                var dirX = dx / len;
                var dirZ = dz / len;
                var hit = Wave2AIntersectRayCircle(from.X - Center.X, from.Z - Center.Z, dirX, dirZ, 22f);
                var hr = viewer.Actor.HitboxRadius;
                var dist = MathF.Min(50f, hit - Math.Clamp(hr - approxHitBoxRadius, maxIntersectionError, hr - approxHitBoxRadius));
                if (dist <= 0f)
                {
                    continue;
                }
                var to = new Vector3(from.X + dist * dirX, 0f, from.Z + dist * dirZ);
                yield return (from, to, false);
                from = to;
            }
            yield break;
        }
        if (IsTakingAStand && rule.Component == "Kickdown")
        {
            if (wave2AKickdownActivation == default || Primary == null || WindImmune(viewer, wave2AKickdownActivation))
            {
                yield break;
            }
            var from = viewer.Actor.Position with { Y = 0 };
            var origin = Primary.Actor.Position with { Y = 0 };
            var dx = from.X - origin.X;
            var dz = from.Z - origin.Z;
            var len = MathF.Sqrt(dx * dx + dz * dz);
            if (len == 0f)
            {
                yield break;
            }
            var to = new Vector3(from.X + 18f * (dx / len), 0f, from.Z + 18f * (dz / len));
            var isUnsafe = !Arena.Contains(to, 0f)
                || wave2AMagickedStandards.Any(m => DungeonSourceGeometry.Contains(m.Shape, m.Origin, m.Rotation, to));
            yield return (from, to, isUnsafe);
        }
    }

    internal int? QuestBossWave2ATargetPriority(BozjaActor viewer, ReplayActorState actor)
    {
        if (!Active || !IsQuestBossWave2A)
        {
            return null;
        }
        if (IsGrynewaht && wave2APhase == 1)
        {
            return actor.Oid == 0x1966u ? 5 : actor.TargetId == viewer.Actor.Id ? 1 : 0;
        }
        if (IsSaduHeavensflame)
        {
            if (wave2APhase == 0)
            {
                int? priority = null;
                if (actor.Statuses.Any(s => s.Id == 775u))
                {
                    priority = -3;
                }
                if (actor.Oid == 0x252Fu)
                {
                    priority = -1;
                }
                return priority;
            }
            return actor.Oid == 0x24A1u ? 1 : 0;
        }
        if (IsFurcas)
        {
            return actor.Cast?.ActionId == 31798u ? 5 : null;
        }
        if (IsTakingAStand)
        {
            return actor.Oid == 0x4215u ? -3 : 0;
        }
        return null;
    }

    internal ulong QuestBossWave2AForcedTarget(BozjaActor viewer)
    {
        if (!Active || !IsSaduHeavensflame || wave2APhase != 1)
        {
            return 0;
        }
        var rule = Definition.Rules.Single(r => r.Component == "FlatlandFury");
        if (Casts.Count(c => c.Rule == rule) != 9)
        {
            return 0;
        }
        BozjaActor? nearest = null;
        var bestDist = float.MaxValue;
        foreach (var scale in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2532u).OrderBy(a => a.BirthOrder))
        {
            var d = MathF.Sqrt(DistanceSquared(viewer.Actor.Position, scale.Actor.Position))
                - viewer.Actor.HitboxRadius - scale.Actor.HitboxRadius;
            if (d < bestDist)
            {
                bestDist = d;
                nearest = scale;
            }
        }
        return nearest?.Actor.Id ?? 0;
    }

    private List<BozjaActor> Wave2AActiveParty()
        => Party.Select(p => Actors.GetValueOrDefault(p.EntityId))
            .Where(a => a is { Destroyed: false, Actor.Dead: false }).Select(a => a!).ToList();

    private int Wave2ATowerNumInside(Vector3 origin, float radius)
    {
        var radiusSq = radius * radius;
        var count = 0;
        foreach (var p in Party)
        {
            if (p.Slot is < 0 or >= 64)
            {
                continue;
            }
            if (Actors.GetValueOrDefault(p.EntityId) is { Destroyed: false, Actor.Dead: false } a
                && DistanceSquared(a.Actor.Position, origin) <= radiusSq)
            {
                ++count;
            }
        }
        return count;
    }

    private IEnumerable<BozjaHint> Wave2ATowerHints(BozjaActor viewer, BozjaRule rule)
    {
        var towers = Casts.Where(c => c.Rule == rule).ToArray();
        if (towers.Length == 0)
        {
            yield break;
        }
        var radius = ((CircleTemplate)rule.Shape!).Radius;
        var radiusSq = radius * radius;
        BozjaCast? soaked = null;
        foreach (var t in towers)
        {
            if (DistanceSquared(viewer.Actor.Position, t.Origin) <= radiusSq)
            {
                soaked = t;
                break;
            }
        }
        if (soaked != null)
        {
            var count = Wave2ATowerNumInside(soaked.Origin, radius);
            if (count < 1)
            {
                yield return new("Too few soakers in the tower!");
            }
            else if (count > 1)
            {
                yield return new("Too many soakers in the tower!");
            }
            else
            {
                yield return new("Soak the tower!", false);
            }
        }
        else if (towers.Any(t => Wave2ATowerNumInside(t.Origin, radius) < 1))
        {
            yield return new("Soak the tower!");
        }
    }

    private IEnumerable<BozjaZone> Wave2ATowerNavigation(BozjaActor viewer, BozjaRule rule)
    {
        var towers = Casts.Where(c => c.Rule == rule).ToArray();
        if (towers.Length == 0)
        {
            yield break;
        }
        var radius = ((CircleTemplate)rule.Shape!).Radius;
        var radiusSq = radius * radius;
        var inTower = false;
        foreach (var t in towers)
        {
            if (DistanceSquared(viewer.Actor.Position, t.Origin) <= radiusSq && Wave2ATowerNumInside(t.Origin, radius) == 1)
            {
                inTower = true;
                break;
            }
        }
        var missingSoakers = !inTower;
        var forbiddenInverted = new List<ISbExDistanceTemplate>(towers.Length);
        var forbidden = new List<BozjaCast>(towers.Length);
        foreach (var t in towers)
        {
            var isInside = DistanceSquared(viewer.Actor.Position, t.Origin) <= radiusSq;
            var numInside = Wave2ATowerNumInside(t.Origin, radius);
            var correctAmount = numInside == 1;
            if (numInside < 1 || (isInside && correctAmount))
            {
                forbiddenInverted.Add(new SbExInvertedCircleSdfTemplate(t.Origin, radius));
            }
            else if (numInside > 1 || (!isInside && correctAmount))
            {
                forbidden.Add(t);
            }
        }
        if ((forbidden.Count == 0 || inTower || missingSoakers) && forbiddenInverted.Count != 0)
        {
            yield return new($"wave2a/tower/{rule.Component}", rule.Component, towers[0].Activation,
                new SbExIntersectionSdfTemplate([.. forbiddenInverted]), Center, 0f);
        }
        else if (forbidden.Count != 0 && !inTower)
        {
            for (var i = 0; i < forbidden.Count; ++i)
            {
                var f = forbidden[i];
                yield return new($"wave2a/tower-avoid/{rule.Component}/{i}", rule.Component, towers[0].Activation,
                    new CircleTemplate(radius), f.Origin, 0f);
            }
        }
    }

    private IEnumerable<BozjaHint> Wave2AGustFrontHints(BozjaActor viewer)
    {
        var stacks = wave2AGustStacks.Where(a => !a.Destroyed && !a.Actor.Dead).ToArray();
        if (stacks.Length == 0)
        {
            yield break;
        }
        var party = Wave2AActiveParty();
        const float radiusSq = 1.2f * 1.2f;
        foreach (var t in stacks)
        {
            if (ReferenceEquals(t, viewer))
            {
                var tpos = DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position);
                var numStacked = 1 + party.Count(a => !ReferenceEquals(a, viewer) && DistanceSquared(a.Actor.Position, tpos) <= radiusSq);
                var overlap = party.Any(a => !ReferenceEquals(a, viewer) && DistanceSquared(a.Actor.Position, tpos) <= radiusSq
                    && stacks.Any(o => ReferenceEquals(o, a)));
                yield return new("Stack!", overlap || numStacked < 2);
                yield break;
            }
        }
        var participating = 0;
        var unsatisfied = 0;
        foreach (var t in stacks)
        {
            var tpos = DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position);
            if (DistanceSquared(viewer.Actor.Position, tpos) <= radiusSq)
            {
                ++participating;
                continue;
            }
            var numInside = 1 + party.Count(p => !ReferenceEquals(p, t) && DistanceSquared(p.Actor.Position, tpos) <= radiusSq);
            if (numInside < 2)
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

    private IEnumerable<BozjaZone> Wave2AGustFrontNavigation(BozjaActor viewer, BozjaRule rule, List<BozjaActor> party)
    {
        if (party.Count < 2)
        {
            yield break;
        }
        var stacks = wave2AGustStacks.Where(a => !a.Destroyed && !a.Actor.Dead).ToArray();
        if (stacks.Length == 0)
        {
            yield break;
        }
        foreach (var t in stacks)
        {
            if (ReferenceEquals(t, viewer))
            {
                var candidates = party.Where(p => !ReferenceEquals(p, viewer) && !stacks.Any(o => ReferenceEquals(o, p)))
                    .Select(p => (ISbExDistanceTemplate)new SbExInvertedCircleSdfTemplate(p.Actor.Position with { Y = 0 }, 0.6f)).ToArray();
                if (candidates.Length != 0)
                {
                    yield return new("wave2a/gust-target", rule.Component, default,
                        new SbExIntersectionSdfTemplate(candidates), Center, 0f);
                }
            }
        }
        var joinShapes = new List<ISbExDistanceTemplate>();
        foreach (var t in stacks)
        {
            if (!ReferenceEquals(t, viewer))
            {
                joinShapes.Add(new SbExInvertedCircleSdfTemplate(DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position), 1.2f));
            }
        }
        if (joinShapes.Count == 1)
        {
            yield return new("wave2a/gust-join", rule.Component, default, (GeometryTemplate)joinShapes[0], Center, 0f);
        }
        else if (joinShapes.Count > 1)
        {
            yield return new("wave2a/gust-join-union", rule.Component, default,
                new EwExOutsideOfUnionSdfTemplate([.. joinShapes]), Center, 0f);
        }
    }

    private IEnumerable<BozjaHint> Wave2ALineStackHints(BozjaActor viewer)
    {
        var active = wave2ALineStacks.Where(b => !b.Source.Actor.Dead).ToArray();
        if (active.Length == 0)
        {
            yield break;
        }
        var rect = RayRectangleTemplate.Symmetric(6f, 45f);
        var isBaitTarget = false;
        var isInBaitShape = false;
        foreach (var b in active)
        {
            if (b.Target.Actor.Id == viewer.Actor.Id)
            {
                isBaitTarget = true;
                continue;
            }
            var origin = b.Source.Actor.Position with { Y = 0 };
            var delta = (b.Target.Actor.Position with { Y = 0 }) - origin;
            var rot = MathF.Atan2(delta.X, delta.Z);
            if (DungeonSourceGeometry.Contains(rect, origin, rot, viewer.Actor.Position))
            {
                isInBaitShape = true;
            }
        }
        var inExtra = false;
        if (isBaitTarget)
        {
            foreach (var b in active)
            {
                if (b.Target.Actor.Id == viewer.Actor.Id)
                {
                    continue;
                }
                var origin = b.Source.Actor.Position with { Y = 0 };
                var delta = (b.Target.Actor.Position with { Y = 0 }) - origin;
                var rot = MathF.Atan2(delta.X, delta.Z);
                if (DungeonSourceGeometry.Contains(rect, origin, rot, viewer.Actor.Position))
                {
                    inExtra = true;
                    break;
                }
            }
        }
        if (!isBaitTarget && !isInBaitShape)
        {
            yield return new("Stack!");
        }
        else
        {
            yield return new("Stack!", false);
        }
        if (isBaitTarget && inExtra)
        {
            yield return new("GTFO from other stacks!");
        }
    }

    private IEnumerable<BozjaZone> Wave2ALineStackNavigation(BozjaActor viewer, BozjaRule rule, List<BozjaActor> party)
    {
        var active = wave2ALineStacks.Where(b => !b.Source.Actor.Dead).ToArray();
        if (active.Length == 0)
        {
            yield break;
        }
        var isBaitTarget = active.Any(b => ReferenceEquals(b.Target, viewer));
        var forbiddenInverted = new List<ISbExDistanceTemplate>();
        foreach (var b in active)
        {
            var origin = b.Source.Actor.Position with { Y = 0 };
            var delta = (b.Target.Actor.Position with { Y = 0 }) - origin;
            var rot = MathF.Atan2(delta.X, delta.Z);
            var (sin, cos) = ((float, float))Math.SinCos(rot);
            if (!ReferenceEquals(b.Target, viewer) && !isBaitTarget)
            {
                forbiddenInverted.Add(new SbExInvertedRectSdfTemplate(origin, sin, cos, 45f, 0f, 3f));
            }
            else if (!ReferenceEquals(b.Target, viewer) && isBaitTarget)
            {
                yield return new($"wave2a/linestack-avoid/{b.Gen}", rule.Component, b.Activation,
                    RayRectangleTemplate.Symmetric(12f, 45f), origin, rot);
            }
            else if (ReferenceEquals(b.Target, viewer))
            {
                var candidates = party.Where(p => !ReferenceEquals(p, viewer) && !active.Any(o => ReferenceEquals(o.Target, p)))
                    .Select(p => (ISbExDistanceTemplate)new SbExInvertedCircleSdfTemplate(p.Actor.Position with { Y = 0 }, 2f)).ToArray();
                if (candidates.Length != 0)
                {
                    yield return new($"wave2a/linestack-target/{b.Gen}", rule.Component, b.Activation,
                        new SbExIntersectionSdfTemplate(candidates), Center, 0f);
                }
            }
        }
        if (forbiddenInverted.Count == 1)
        {
            yield return new("wave2a/linestack-join", rule.Component, active[0].Activation,
                (GeometryTemplate)forbiddenInverted[0], Center, 0f);
        }
        else if (forbiddenInverted.Count > 1)
        {
            yield return new("wave2a/linestack-join-union", rule.Component, active[0].Activation,
                new EwExOutsideOfUnionSdfTemplate([.. forbiddenInverted]), Center, 0f);
        }
    }

    private static float Wave2AIntersectRayCircle(float ox, float oz, float dx, float dz, float radius)
    {
        var halfB = ox * dx + oz * dz;
        var halfDSq = halfB * halfB - (ox * ox + oz * oz) + radius * radius;
        if (halfDSq < 0f)
        {
            return float.MaxValue;
        }
        var t = -halfB + MathF.Sqrt(halfDSq);
        return t >= 0f ? t : float.MaxValue;
    }
}
