using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsArkAngels => Definition == ArkAngelsCatalog.Definition;
    internal bool HasArkAngelsDrawing => IsArkAngels && !Completed && Primary != null;

    internal static readonly uint[] ArkAngelsBossOids = [0x4681u, 0x4682u, 0x4683u, 0x4684u, 0x4685u];

    private static readonly Vector3 ArkAngelsCenter = new(865f, 0f, -820f);
    internal static readonly IGeometryShape ArkAngelsStartArena = new CircleGeometry(ArkAngelsCenter, 34.5f);
    private static readonly IGeometryShape ArkAngelsDefaultArena = new CircleGeometry(ArkAngelsCenter, 25f);

    private static readonly GeometryTemplate ArkAngelsArenaDonut = new DonutTemplate(25f, 35f);
    private static readonly GeometryTemplate ArkAngelsCircle6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate ArkAngelsCone20 = new FanTemplate(40f, 40f * (MathF.PI / 180f));
    private static readonly GeometryTemplate ArkAngelsLightsDonut = new DonutTemplate(4f, 40f);
    private static readonly GeometryTemplate ArkAngelsCrossShape = new DungeonCrossTemplate(50f, 6f);
    private static readonly GeometryTemplate ArkAngelsHavokCone = new FanTemplate(30f, 30f * (MathF.PI / 180f));
    private static readonly GeometryTemplate ArkAngelsGuillotineCone = new FanTemplate(40f, 240f * (MathF.PI / 180f));
    private static readonly GeometryTemplate ArkAngelsRampageLastCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate ArkAngelsUtsusemiCircle = new CircleTemplate(10f);

    private sealed class ArkHavokSequence(Vector3 origin, float rotation, float increment, DateTime activation, int left, int maxShown)
    {
        internal Vector3 Origin = origin;
        internal float Rotation = rotation;
        internal float Increment = increment;
        internal DateTime Activation = activation;
        internal int Left = left;
        internal readonly int MaxShown = maxShown;
    }

    private sealed class ArkRampageAoe(GeometryTemplate shape, Vector3 origin, float rotation, DateTime activation, long generation)
    {
        internal readonly GeometryTemplate Shape = shape;
        internal readonly Vector3 Origin = origin;
        internal readonly float Rotation = rotation;
        internal readonly DateTime Activation = activation;
        internal readonly long Generation = generation;
        internal bool Danger;
    }

    private sealed class ArkDragonStack(BozjaActor target, DateTime activation, long generation)
    {
        internal readonly BozjaActor Target = target;
        internal readonly DateTime Activation = activation;
        internal readonly long Generation = generation;
        internal ulong ForbiddenMask;
    }

    private float arkSampleRadius = 34.5f;
    private BozjaActor? arkBossHM;
    private BozjaActor? arkBossEV;
    private BozjaActor? arkBossMR;
    private BozjaActor? arkBossTT;
    private BozjaActor? arkShield;
    private readonly BozjaActor?[] arkAssignedBoss = new BozjaActor?[24];

    private BozjaCast? arkArenaAoe;
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation, long Generation)> arkCloudsplitters = [];
    private readonly List<BozjaCast> arkConcerteds = [];
    private readonly List<BozjaCast> arkLightsChains = [];
    private readonly List<BozjaCast> arkCrossReavers = [];
    private readonly List<(BozjaActor Clone, BozjaActor Player, DateTime Activation)> arkUtsusemis = [];

    private float arkHavokIncrement;
    private DateTime arkHavokActivation;
    private readonly List<float> arkHavokRotations = [];
    private readonly List<ArkHavokSequence> arkHavokSequences = [];
    private readonly List<BozjaAoe> arkHavokPublished = [];
    private int arkHavokVersion, arkHavokLastVersion, arkHavokLastCount;

    private (Vector3 Origin, DateTime Activation, long Generation)? arkSpiralKb;
    private readonly List<ArkDragonStack> arkDragonStacks = [];
    private BozjaCast? arkGuillotine;
    private readonly List<(Vector3 Origin, DateTime Activation, long Generation)> arkDominionOrbs = [];
    private readonly List<ArkRampageAoe> arkRampageAoes = [];
    private readonly List<(BozjaActor Target, DateTime Activation, long Generation)> arkArroganceStacks = [];
    private int arkArroganceCasts;

    private BozjaRule ArkRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private static float WrapAnglePi(float a)
    {
        a = MathF.IEEERemainder(a, 2f * MathF.PI);
        return a <= -MathF.PI ? a + 2f * MathF.PI : a;
    }

    private static float ArkAngelsExtraCastTime(uint actionId) => actionId switch
    {
        41067u or 41068u => 0.5f,
        _ => 0f,
    };

    private void ClearArkAngels()
    {
        arkSampleRadius = 34.5f;
        if (IsArkAngels)
        {
            Arena = ArkAngelsStartArena;
            Center = ArkAngelsCenter;
        }
        arkBossHM = null;
        arkBossEV = null;
        arkBossMR = null;
        arkBossTT = null;
        arkShield = null;
        Array.Clear(arkAssignedBoss);
        arkArenaAoe = null;
        arkCloudsplitters.Clear();
        arkConcerteds.Clear();
        arkLightsChains.Clear();
        arkCrossReavers.Clear();
        arkUtsusemis.Clear();
        arkHavokIncrement = 0f;
        arkHavokActivation = default;
        arkHavokRotations.Clear();
        arkHavokSequences.Clear();
        arkHavokPublished.Clear();
        arkHavokVersion = arkHavokLastVersion = arkHavokLastCount = 0;
        arkSpiralKb = null;
        arkDragonStacks.Clear();
        arkGuillotine = null;
        arkDominionOrbs.Clear();
        arkRampageAoes.Clear();
        arkArroganceStacks.Clear();
        arkArroganceCasts = 0;
    }

    private bool ArkAngelsCompleted()
        => !Actors.Values.Any(a => Array.IndexOf(ArkAngelsBossOids, a.Actor.Oid) >= 0 && !a.Destroyed && !a.Actor.Dead)
            && Primary is { };

    private void UpdateArkAngels()
    {
        if (!IsArkAngels)
            return;
        arkBossHM ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4681u);
        arkBossEV ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4682u);
        arkBossMR ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4683u);
        arkBossTT ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4684u);
        arkShield ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4754u);

        if (arkRampageAoes.Count > 1)
            arkRampageAoes[0].Danger = true;

        if (arkHavokLastCount != arkHavokSequences.Count || arkHavokLastVersion != arkHavokVersion)
        {
            arkHavokLastCount = arkHavokSequences.Count;
            arkHavokLastVersion = arkHavokVersion;
            arkHavokPublished.Clear();
            var rule = ArkRule("HavokSpiral");
            var cur = Now;
            for (var j = 0; j < arkHavokSequences.Count; ++j)
            {
                var s = arkHavokSequences[j];
                var rem = s.Left;
                var num = Math.Min(rem, s.MaxShown);
                var rot = s.Rotation;
                var nextAct = s.Activation;
                var time = nextAct > cur ? nextAct : cur;
                if (num > 0)
                {
                    for (var i = 1; i < num; ++i)
                    {
                        rot += s.Increment;
                        time = time.AddSeconds(1.2d);
                        arkHavokPublished.Add(new(new(++serial, rule, Primary!, s.Origin, rot, time)
                        {
                            ShapeOverride = ArkAngelsHavokCone,
                        }, Danger: false, Risky: true));
                    }
                }
                if (rem != 0)
                {
                    arkHavokPublished.Add(new(new(++serial, rule, Primary!, s.Origin, s.Rotation, nextAct)
                    {
                        ShapeOverride = ArkAngelsHavokCone,
                    }, Danger: rem > 1, Risky: true));
                }
            }
        }
    }

    internal int ArkAngelsTargetPriority(BozjaActor enemy, BozjaActor? viewer)
    {
        var slot = viewer == null ? -1 : ViewerSlot(viewer);
        if (slot is >= 0 and < 24 && arkAssignedBoss[slot] is { } assigned && !ReferenceEquals(enemy, assigned))
            return -2;
        if (enemy.Actor.Oid == 0x4681u && arkShield is { Actor.Dead: false })
            return -2;
        return 0;
    }

    internal IEnumerable<BozjaActor> ArkAngelsDrawEnemies(BozjaActor? viewer)
    {
        var slot = viewer == null ? -1 : ViewerSlot(viewer);
        if (slot is >= 0 and < 24 && arkAssignedBoss[slot] is { } assigned)
        {
            yield return assigned;
            yield break;
        }
        if (arkShield is { Actor.Dead: false })
        {
            yield return arkShield;
            yield break;
        }
        foreach (var b in new[] { arkBossHM, arkBossEV, arkBossMR, arkBossTT, Primary })
            if (b != null)
                yield return b;
    }

    private void ArkAngelsMap(byte index, uint state)
    {
        if (!IsArkAngels || !Active)
            return;
        if (index == 0x00 && state == 0x00020001u)
        {
            Arena = ArkAngelsDefaultArena;
            arkSampleRadius = 25f;
            arkArenaAoe = null;
        }
    }

    private void ArkAngelsAnimation(ulong source, uint state)
    {
        if (!IsArkAngels || !Active)
            return;
        if (state == 0x00010002u && Actors.GetValueOrDefault(source) is { Actor.Oid: 0x1EBCC7u } actor)
            arkDominionOrbs.Add((actor.Actor.Position with { Y = 0 }, Now.AddSeconds(6.5d), ++serial));
    }

    private void ArkAngelsIcon(BozjaActor target, uint iconId)
    {
        if (!IsArkAngels || !Active)
            return;
        if (iconId is 167u or 168u)
        {
            arkHavokIncrement = iconId == 167u ? -30f * MathConstants.DegToRad : 30f * MathConstants.DegToRad;
            arkHavokActivation = Now.AddSeconds(5.5d);
            InitArkHavokIfReady();
        }
        else
        {
            if (arkHavokIncrement != 0f)
            {
                arkHavokIncrement = 0f;
                arkHavokActivation = Now.AddSeconds(5.5d);
            }
            if (iconId == 305u)
                arkArroganceStacks.Add((target, Now.AddSeconds(5.8f), ++serial));
        }
    }

    private void InitArkHavokIfReady()
    {
        if (arkHavokRotations.Count == 3 && arkHavokIncrement != 0f)
        {
            var center = DungeonEncounter.QuantizedDungeonPosition(Center);
            for (var i = 0; i < 3; ++i)
                arkHavokSequences.Add(new(center, arkHavokRotations[i], arkHavokIncrement, arkHavokActivation, 8, 2));
            arkHavokRotations.Clear();
            arkHavokIncrement = 0f;
        }
    }

    private void ArkAngelsTether(BozjaActor source, (uint Id, ulong Target) tether, bool remove)
    {
        if (!IsArkAngels || !Active)
            return;
        var (tetherId, targetId) = tether;
        var active = !remove;
        if (tetherId == 299u && active)
        {
            var slot = ViewerSlot(source);
            if (slot is >= 0 and < 24 && Actors.GetValueOrDefault(targetId) is { } boss)
                arkAssignedBoss[slot] = boss;
            return;
        }
        if (tetherId == 249u && active)
        {
            arkDragonStacks.Add((new(source, Now.AddSeconds(9.5d), ++serial)));
            return;
        }
        if (tetherId == 293u)
        {
            var target = Actors.GetValueOrDefault(targetId);
            if (target == null)
                return;
            var (player, enemy) = Party.Any(p => p.EntityId == source.Actor.Id) ? (source, target) : (target, source);
            if (active)
                arkUtsusemis.Add((enemy, player, Now));
            else
                arkUtsusemis.RemoveAll(t => ReferenceEquals(t.Clone, enemy) && ReferenceEquals(t.Player, player));
        }
    }

    private void ArkAngelsStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsArkAngels || !Active)
            return;
        if (!gain && status.Id == 4193u)
        {
            Array.Clear(arkAssignedBoss);
            return;
        }
        if (!gain)
            return;
        var boss = status.Id switch
        {
            4192u => arkBossMR,
            4196u => arkBossTT,
            4194u => Primary,
            _ => null,
        };
        if (boss != null)
        {
            var slot = ViewerSlot(actor);
            if (slot is >= 0 and < 24)
                arkAssignedBoss[slot] = boss;
        }
    }

    private void ArkAngelsEffect(BozjaActor? caster, uint action, ulong mainTargetId, ulong[]? targets, ushort? rotationInt = null)
    {
        if (!IsArkAngels || !Active)
            return;
        switch (action)
        {
            case 41070u or 41071u when caster != null:
            {
                var pos = caster.Actor.Position;
                var rot = rotationInt is { } r ? r * (2f * MathF.PI / 65535f) - MathF.PI : caster.Cast?.Rotation ?? caster.Actor.Rotation;
                for (var i = 0; i < arkHavokSequences.Count; ++i)
                {
                    var s = arkHavokSequences[i];
                    if (MathF.Abs(s.Origin.X - pos.X) <= 1f && MathF.Abs(s.Origin.Z - pos.Z) <= 1f
                        && MathF.Abs(WrapAnglePi(s.Rotation - rot)) <= 0.05f)
                    {
                        if (--s.Left <= 0)
                            arkHavokSequences.RemoveAt(i);
                        else
                        {
                            s.Rotation += s.Increment;
                            s.Activation = Now.AddSeconds(1.2d);
                        }
                        ++arkHavokVersion;
                        return;
                    }
                }
                break;
            }
            case 41065u:
                arkGuillotine = null;
                break;
            case 41094u or 40628u when caster != null:
            {
                var pos = caster.Actor.Position with { Y = 0 };
                arkDominionOrbs.RemoveAll(a => a.Origin.X == pos.X && a.Origin.Z == pos.Z);
                break;
            }
            case 41075u or 41077u:
                if (arkRampageAoes.Count != 0)
                    arkRampageAoes.RemoveAt(0);
                break;
            case 41087u:
            {
                arkDragonStacks.RemoveAll(s => s.Target.Actor.Id == mainTargetId);
                ulong forbidden = 0;
                if (targets != null)
                {
                    for (var i = 0; i < targets.Length; ++i)
                    {
                        var p = Party.FirstOrDefault(m => m.EntityId == targets[i]);
                        if (p != null && p.Slot is >= 0 and < 64)
                            forbidden |= 1UL << p.Slot;
                    }
                }
                if (forbidden != 0)
                    foreach (var s in arkDragonStacks)
                        s.ForbiddenMask |= forbidden;
                break;
            }
            case 41096u:
                if (++arkArroganceCasts >= 5)
                    arkArroganceStacks.Clear();
                break;
        }
    }

    private bool StartArkAngels(BozjaActor actor, BozjaRule rule)
    {
        if (!IsArkAngels || actor.Cast == null)
            return false;
        var aid = actor.Cast.ActionId;
        switch (rule.Component)
        {
            case "DecisiveBattle":
                return true;
            case "ArenaChange":
                if (aid == 41078u)
                    arkArenaAoe = new(++serial, rule, actor, Center, 0f, Activation(actor, 1.5d))
                    {
                        ShapeOverride = ArkAngelsArenaDonut,
                    };
                return true;
            case "Cloudsplitter":
                if (aid == 41079u && Actors.GetValueOrDefault(actor.Cast.TargetId) is { } target)
                    arkCloudsplitters.Add((actor, target, Activation(actor), ++serial));
                return true;
            case "ConcertedDissolution":
                if (aid == 41084u)
                    arkConcerteds.Add(new(++serial, rule, actor, actor.Cast.Location with { Y = 0 },
                        actor.Cast.Rotation ?? actor.Actor.Rotation, Activation(actor))
                    {
                        ShapeOverride = ArkAngelsCone20,
                    });
                return true;
            case "LightsChain":
                if (aid == 41085u)
                    arkLightsChains.Add(new(++serial, rule, actor, actor.Cast.Location with { Y = 0 },
                        actor.Cast.Rotation ?? actor.Actor.Rotation, Activation(actor))
                    {
                        ShapeOverride = ArkAngelsLightsDonut,
                    });
                return true;
            case "Utsusemi":
                return true;
            case "HavokSpiral":
                if (aid == 41070u)
                {
                    arkHavokRotations.Add(actor.Cast.Rotation ?? actor.Actor.Rotation);
                    InitArkHavokIfReady();
                }
                return true;
            case "SpiralFinish":
                if (aid == 41069u)
                    arkSpiralKb = (actor.Cast.Location with { Y = 0 }, Activation(actor), ++serial);
                return true;
            case "Dragonfall":
                return true;
            case "Guillotine":
                if (aid == 41063u)
                    arkGuillotine = new(++serial, rule, actor, actor.Cast.Location with { Y = 0 },
                        actor.Cast.Rotation ?? actor.Actor.Rotation, Activation(actor, 0.6f))
                    {
                        ShapeOverride = ArkAngelsGuillotineCone,
                    };
                return true;
            case "DominionSlash":
                return true;
            case "CrossReaver":
                if (aid == 41092u)
                    arkCrossReavers.Add(new(++serial, rule, actor, actor.Cast.Location with { Y = 0 },
                        actor.Cast.Rotation ?? actor.Actor.Rotation, Activation(actor))
                    {
                        ShapeOverride = ArkAngelsCrossShape,
                    });
                return true;
            case "Rampage":
                if (aid == 41073u)
                {
                    var from = actor.Actor.Position with { Y = 0 };
                    var to = actor.Cast.Location with { Y = 0 };
                    var dx = to.X - from.X;
                    var dz = to.Z - from.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    var rot = MathF.Atan2(dx, dz);
                    arkRampageAoes.Add(new(RayRectangleTemplate.Symmetric(10f, len), from, rot,
                        Activation(actor, 5.1d + 0.2d * arkRampageAoes.Count), ++serial));
                }
                else if (aid == 41074u)
                {
                    arkRampageAoes.Add(new(ArkAngelsRampageLastCircle, actor.Cast.Location with { Y = 0 }, 0f,
                        Activation(actor, 6.3d), ++serial));
                }
                return true;
            case "ArroganceIncarnate":
                if (aid == 41095u)
                    arkArroganceCasts = 0;
                return true;
        }
        return false;
    }

    private bool FinishArkAngels(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsArkAngels)
            return false;
        switch (rule.Component)
        {
            case "DecisiveBattle":
            case "ArenaChange":
            case "Utsusemi":
            case "HavokSpiral":
            case "Dragonfall":
            case "Guillotine":
            case "DominionSlash":
            case "Rampage":
            case "ArroganceIncarnate":
                return true;
            case "Cloudsplitter":
                if (spell.ActionId == 41079u)
                    for (var i = 0; i < arkCloudsplitters.Count; ++i)
                        if (ReferenceEquals(arkCloudsplitters[i].Source, actor))
                        {
                            arkCloudsplitters.RemoveAt(i);
                            break;
                        }
                return true;
            case "ConcertedDissolution":
                if (spell.ActionId == 41084u)
                    arkConcerteds.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "LightsChain":
                if (spell.ActionId == 41085u)
                    arkLightsChains.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "CrossReaver":
                if (spell.ActionId == 41092u)
                    arkCrossReavers.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "SpiralFinish":
                if (spell.ActionId == 41069u)
                    arkSpiralKb = null;
                return true;
        }
        return false;
    }

    private IEnumerable<BozjaAoe> ArkAngelsVisible(BozjaRule rule)
    {
        if (!IsArkAngels)
            yield break;
        switch (rule.Component)
        {
            case "ArenaChange" when arkArenaAoe != null:
                yield return new(arkArenaAoe, false);
                break;
            case "ConcertedDissolution":
            {
                var danger = arkLightsChains.Count != 0;
                foreach (var c in arkConcerteds)
                    yield return new(c, danger);
                break;
            }
            case "LightsChain" when arkLightsChains.Count != 0:
            {
                var danger = arkCrossReavers.Count != 0;
                var risky = arkConcerteds.Count == 0;
                for (var i = 0; i < arkLightsChains.Count; ++i)
                    yield return new(arkLightsChains[i], i == 0 && danger, i != 0 || risky);
                break;
            }
            case "CrossReaver" when arkCrossReavers.Count != 0:
            {
                var risky = arkLightsChains.Count == 0;
                for (var i = 0; i < arkCrossReavers.Count; ++i)
                    yield return new(arkCrossReavers[i], false, i != 0 || risky);
                break;
            }
            case "HavokSpiral":
                foreach (var a in arkHavokPublished)
                    yield return a;
                break;
            case "Guillotine" when arkGuillotine != null:
                yield return new(arkGuillotine, false);
                break;
            case "DominionSlash":
                foreach (var (origin, act, gen) in arkDominionOrbs)
                    yield return new(new(gen, rule, Primary!, origin, 0f, act) { ShapeOverride = ArkAngelsCircle6 }, false);
                break;
            case "Rampage":
                foreach (var a in arkRampageAoes)
                    yield return new(new(a.Generation, rule, Primary!, a.Origin, a.Rotation, a.Activation) { ShapeOverride = a.Shape }, a.Danger);
                break;
        }
    }

    internal IEnumerable<(BozjaActor Source, BozjaActor Target)> ArkAngelsUtsusemiTethers(BozjaActor viewer)
    {
        if (!IsArkAngels || !Active)
            yield break;
        foreach (var (clone, player, _) in arkUtsusemis)
            if (ReferenceEquals(player, viewer) && !clone.Actor.Dead)
                yield return (clone, player);
    }

    internal IEnumerable<(Vector3 Origin, float Radius, bool Outlined)> ArkAngelsBaitOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsArkAngels || !Active)
            yield break;
        if (rule.Component == "Cloudsplitter")
        {
            foreach (var (s, t, _, _) in arkCloudsplitters)
                if (!s.Actor.Dead && (ReferenceEquals(t, viewer) || DistanceSquared(viewer.Actor.Position, t.Actor.Position) <= 36f))
                    yield return (t.Actor.Position, 6f, true);
        }
        else if (rule.Component == "Dragonfall")
        {
            foreach (var s in arkDragonStacks)
                if (!s.Target.Actor.Dead)
                    yield return (s.Target.Actor.Position, 6f, false);
        }
        else if (rule.Component == "ArroganceIncarnate")
        {
            foreach (var (t, _, _) in arkArroganceStacks)
                if (!t.Actor.Dead)
                    yield return (t.Actor.Position, 6f, false);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> ArkAngelsMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsArkAngels || rule.Component != "SpiralFinish" || arkSpiralKb is not { } kb)
            yield break;
        if (WindImmune(viewer, kb.Activation))
            yield break;
        var pos = viewer.Actor.Position;
        var dx = pos.X - kb.Origin.X;
        var dz = pos.Z - kb.Origin.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        if (len <= 0f)
            yield break;
        var dir = new Vector3(dx / len, 0f, dz / len);
        var ray = WindurstArenaHelper.IntersectCircleBounds(pos - Center, dir, arkSampleRadius);
        var dist = Math.Min(16f, ray + 0.001f);
        if (dist <= 0f)
            yield break;
        yield return (pos, pos + dist * dir);
    }

    private IEnumerable<BozjaHint> ArkAngelsHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsArkAngels)
            yield break;
        var slot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "DecisiveBattle" when slot is >= 0 and < 24 && arkAssignedBoss[slot] is { } assigned:
                if (Actors.GetValueOrDefault(viewer.Actor.TargetId) is { } targeted && !ReferenceEquals(targeted, assigned)
                    && targeted.Actor.Oid is 0x4683u or 0x4684u or 0x4685u)
                    yield return new($"Target {assigned.Actor.Name}!");
                break;
            case "Cloudsplitter" when arkCloudsplitters.Count != 0:
            {
                var clipped = false;
                var baiting = false;
                var members = Members();
                foreach (var (s, t, _, _) in arkCloudsplitters)
                {
                    if (s.Actor.Dead || t.Actor.Dead) continue;
                    var tPos = t.Actor.Position;
                    if (ReferenceEquals(t, viewer))
                    {
                        if (members.Any(m => !ReferenceEquals(m, viewer) && DistanceSquared(m.Actor.Position, tPos) <= 36f))
                            baiting = true;
                    }
                    else if (DistanceSquared(viewer.Actor.Position, tPos) <= 36f)
                    {
                        clipped = true;
                    }
                }
                if (baiting) yield return new("Bait away from raid!");
                if (clipped) yield return new("GTFO from baited aoe!");
                break;
            }
            case "Utsusemi":
                if (arkUtsusemis.Any(t => !t.Clone.Actor.Dead && ReferenceEquals(t.Player, viewer)))
                    yield return new("Kite the add!");
                break;
            case "SpiralFinish" when arkSpiralKb != null:
                if (ArkAngelsMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
            case "Dragonfall" when arkDragonStacks.Count != 0:
            {
                var active = arkDragonStacks.Where(s => !s.Target.Actor.Dead).ToList();
                if (active.Count == 0) yield break;
                var viewerPos = viewer.Actor.Position;
                if (active.Any(s => ReferenceEquals(s.Target, viewer)))
                {
                    var overlap = false;
                    var numStacked = 1;
                    foreach (var m in Members())
                    {
                        if (ReferenceEquals(m, viewer)) continue;
                        if (DistanceSquared(m.Actor.Position, viewerPos) <= 36f)
                        {
                            ++numStacked;
                            if (active.Any(o => ReferenceEquals(o.Target, m))) overlap = true;
                        }
                    }
                    yield return new("Stack!", overlap || numStacked < 8);
                    break;
                }
                int participating = 0, unsatisfied = 0;
                var members = Members();
                foreach (var s in active)
                {
                    if (slot is >= 0 and < 64 && (s.ForbiddenMask & (1UL << slot)) != 0) continue;
                    var tPos = s.Target.Actor.Position;
                    if (DistanceSquared(viewerPos, tPos) <= 36f)
                    {
                        ++participating;
                        continue;
                    }
                    var numInside = 1 + members.Count(p => !ReferenceEquals(p, s.Target) && DistanceSquared(p.Actor.Position, tPos) <= 36f);
                    if (numInside < 8) ++unsatisfied;
                }
                if (participating > 1) yield return new("Stack!");
                else if (participating == 1) yield return new("Stack!", false);
                else if (unsatisfied > 0) yield return new("Stack!");
                foreach (var s in active)
                    if (!ReferenceEquals(s.Target, viewer) && slot is >= 0 and < 64 && (s.ForbiddenMask & (1UL << slot)) != 0
                        && DistanceSquared(viewerPos, LindwurmQuantized(s.Target.Actor.Position)) <= 36f)
                    {
                        yield return new("GTFO from forbidden stacks!");
                        break;
                    }
                break;
            }
            case "ArroganceIncarnate" when arkArroganceStacks.Count != 0:
            {
                var active = arkArroganceStacks.Where(s => !s.Target.Actor.Dead).Select(s =>
                    new BozjaCast(s.Generation, rule, Primary!, s.Target.Actor.Position, 0f, s.Activation) { Target = s.Target }).ToArray();
                foreach (var h in UniformStackHints(viewer, active, 6f, minSize: 24))
                    yield return h;
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> ArkAngelsNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsArkAngels)
            yield break;
        var slot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "ArenaChange" when arkArenaAoe != null:
                yield return new("ark/arena", rule.Component, arkArenaAoe.Activation, arkArenaAoe.Shape, arkArenaAoe.Origin, 0f);
                break;
            case "Cloudsplitter":
                foreach (var (s, t, act, gen) in arkCloudsplitters)
                {
                    if (s.Actor.Dead || t.Actor.Dead) continue;
                    if (!ReferenceEquals(t, viewer))
                    {
                        yield return new($"ark/cloud/{gen}", rule.Component, act, ArkAngelsCircle6, t.Actor.Position with { Y = 0 }, 0f);
                    }
                    else
                    {
                        foreach (var m in Members())
                            if (!ReferenceEquals(m, viewer))
                                yield return new($"ark/cloud/avoid/{gen}/{m.BirthOrder}", rule.Component, act,
                                    ArkAngelsCircle6, m.Actor.Position with { Y = 0 }, 0f);
                    }
                }
                break;
            case "ConcertedDissolution":
            case "LightsChain":
            case "CrossReaver":
            case "HavokSpiral":
            case "Guillotine":
            case "DominionSlash":
            case "Rampage":
                foreach (var v in ArkAngelsVisible(rule))
                    if (v.Risky)
                        yield return new($"ark/{rule.Component}/{v.Cast.Generation}", rule.Component, v.Cast.Activation,
                            v.Cast.Shape, v.Cast.Origin, v.Cast.Rotation);
                break;
            case "Utsusemi":
                for (var i = 0; i < arkUtsusemis.Count; ++i)
                {
                    var (clone, player, act) = arkUtsusemis[i];
                    if (!clone.Actor.Dead && ReferenceEquals(player, viewer))
                        yield return new($"ark/utsusemi/{i}", rule.Component, act, ArkAngelsUtsusemiCircle,
                            clone.Actor.Position with { Y = 0 }, 0f);
                }
                break;
            case "SpiralFinish" when arkSpiralKb is { } kb:
                yield return new("ark/spiral-kb", rule.Component, kb.Activation,
                    new SanDoriaInvertedCircleTemplate(kb.Origin, 9f), kb.Origin, 0f);
                break;
            case "Dragonfall" when arkDragonStacks.Count != 0:
            {
                var active = arkDragonStacks.Where(s => !s.Target.Actor.Dead).ToList();
                var members = Members();
                if (active.Count == 0 || members.Length < 2) yield break;
                var isStackTarget = active.Any(s => ReferenceEquals(s.Target, viewer));
                if (isStackTarget)
                {
                    var own = active.First(s => ReferenceEquals(s.Target, viewer));
                    var buddies = AlthykMembers().Where(x => !ReferenceEquals(x.Actor, viewer)
                        && (own.ForbiddenMask & (1UL << x.Slot)) == 0
                        && !active.Any(s => ReferenceEquals(s.Target, x.Actor))).Select(x => x.Actor.Actor.Position with { Y = 0 }).ToArray();
                    if (buddies.Length != 0)
                        yield return new($"ark/dragonfall/own/{own.Generation}", rule.Component, own.Activation,
                            null, default, 0f, buddies, JoinRadius: 3f);
                }
                var join = new List<Vector3>();
                foreach (var s in active)
                {
                    if (ReferenceEquals(s.Target, viewer)) continue;
                    var pos = LindwurmQuantized(s.Target.Actor.Position);
                    var forbidden = slot is >= 0 and < 64 && (s.ForbiddenMask & (1UL << slot)) != 0;
                    var numInside = members.Count(m => DistanceSquared(m.Actor.Position, pos) <= 36f);
                    var isInside = DistanceSquared(viewer.Actor.Position, pos) <= 36f;
                    if (!forbidden && (!isInside && numInside < 8 || isInside && numInside <= 8))
                    {
                        join.Add(pos);
                    }
                    else
                    {
                        yield return new($"ark/dragonfall/avoid/{s.Generation}", rule.Component, s.Activation,
                            new CircleTemplate(!isStackTarget ? 6f : 12f), pos, 0f);
                    }
                }
                if (join.Count == 1)
                    yield return new("ark/dragonfall/join", rule.Component, active[0].Activation,
                        new SanDoriaInvertedCircleTemplate(join[0], 6f), join[0], 0f);
                else if (join.Count > 1)
                    yield return new("ark/dragonfall/join", rule.Component, active[0].Activation,
                        null, default, 0f, [.. join], JoinRadius: 6f, Goal: true);
                break;
            }
            case "ArroganceIncarnate" when arkArroganceStacks.Count != 0:
            {
                var active = arkArroganceStacks.Where(s => !s.Target.Actor.Dead).Select(s =>
                    new BozjaCast(s.Generation, rule, Primary!, s.Target.Actor.Position with { Y = 0 }, 0f, s.Activation) { Target = s.Target }).ToArray();
                foreach (var z in UniformStackNavigation(viewer, "ark/arrogance", rule, active, 6f))
                    yield return z;
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> ArkAngelsDamage(BozjaRule rule)
    {
        if (!IsArkAngels)
            yield break;
        switch (rule.Component)
        {
            case "Cloudsplitter" when arkCloudsplitters.Count != 0:
            {
                ulong mask = 0;
                DateTime act = default;
                foreach (var (s, t, a, _) in arkCloudsplitters)
                {
                    if (s.Actor.Dead || t.Actor.Dead) continue;
                    if (act == default) act = a;
                    var sl = ViewerSlot(t);
                    if (sl is >= 0 and < 64) mask |= 1UL << sl;
                }
                if (mask != 0)
                    yield return new(mask, act, "Tankbuster");
                break;
            }
            case "Dragonfall" when arkDragonStacks.Count != 0:
            {
                var active = arkDragonStacks.Where(s => !s.Target.Actor.Dead).ToList();
                if (active.Count == 0) yield break;
                ulong stackMask = 0;
                var first = DateTime.MaxValue;
                foreach (var s in active)
                {
                    stackMask |= ulong.MaxValue & ~s.ForbiddenMask;
                    if (s.Activation < first) first = s.Activation;
                }
                if (stackMask != ulong.MaxValue)
                    yield return new(stackMask, first, "Share");
                break;
            }
        }
    }
}
