using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsForkedNormalIndex => Definition.Key == "FTMN4Index";
    internal bool HasForkedNormalIndexDrawing => IsForkedNormalIndex && !Completed && Primary != null;

    private static readonly GeometryTemplate ForkedIndexAwayCircle = new CircleTemplate(15f);
    private static readonly GeometryTemplate ForkedIndexNearCircle = new CircleTemplate(11f);
    private static readonly GeometryTemplate ForkedIndexChemRect = RayRectangleTemplate.Symmetric(15f, 15f);
    private static readonly GeometryTemplate ForkedIndexCone60 = new FanTemplate(30f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate ForkedIndexStarfallCircle = new CircleTemplate(10f);
    private static readonly GeometryTemplate ForkedIndexCleansingDonut = new DonutTemplate(5f, 15f);

    private sealed class ForkedIndexAngleAoe(
        GeometryTemplate shape,
        Vector3 origin,
        float rotation,
        DateTime activation,
        ulong actorId,
        bool danger = false,
        bool risky = false)
    {
        public readonly GeometryTemplate Shape = shape;
        public readonly Vector3 Origin = origin;
        public readonly float Rotation = rotation;
        public DateTime Activation = activation;
        public readonly ulong ActorId = actorId;
        public bool Danger = danger;
        public bool Risky = risky;
    }

    private sealed class ForkedIndexProphecyPreview(
        GeometryTemplate shape,
        Vector3 origin,
        DateTime activation,
        ulong actorId)
    {
        public readonly GeometryTemplate Shape = shape;
        public readonly Vector3 Origin = origin;
        public readonly DateTime Activation = activation;
        public readonly ulong ActorId = actorId;
    }

    private int forkedIndexPhase;
    private bool forkedIndexOrdinary;
    private bool forkedIndexGuideActive;
    private DateTime forkedIndexGuideExpire;
    private bool forkedIndexKbArrowsActive;
    private DateTime forkedIndexKbArrowsExpire;
    private bool forkedIndexExtraDangerActive;
    private float forkedIndexSampleRadius;

    private DateTime? forkedIndexFlareActivation;
    private readonly List<(ulong ActorId, Vector3 Origin, DateTime Activation)> forkedIndexAwayCasts = [];
    private readonly List<(ulong ActorId, Vector3 Origin, DateTime Activation)> forkedIndexNearCasts = [];

    private readonly List<ForkedIndexAngleAoe> forkedIndexOrbAoes = [];
    private readonly HashSet<ulong> forkedIndexOrbKnown = [];
    private readonly bool[] forkedIndexOrbAdded = new bool[3];
    private readonly ulong[] forkedIndexOrbActor = new ulong[3];
    private readonly float[] forkedIndexOrbDir = new float[3];
    private readonly float[] forkedIndexOrbAngle = new float[3];
    private int forkedIndexOrbPendingCount;
    private DateTime forkedIndexOrbLastSeen;
    private DateTime forkedIndexOrbSpawnTime;
    private int forkedIndexOrbWave;

    private readonly List<ForkedIndexAngleAoe> forkedIndexRingAoes = [];
    private readonly HashSet<ulong> forkedIndexRingKnown = [];

    private bool forkedIndexWaitActive;
    private DateTime forkedIndexWaitExpire;

    private CrescentValidatedAoes forkedIndexChemRects = new();
    private readonly List<(Vector3 Origin, DateTime Activation)> forkedIndexHolyCenters = [];
    private CrescentValidatedAoes forkedIndexSlashCombos = new();
    private readonly List<EwExSpreadEntry> forkedIndexFlames = [];

    private CrescentValidatedAoes forkedIndexProphecyCasts = new();
    private readonly List<ForkedIndexProphecyPreview> forkedIndexProphecyPreview = [];
    private readonly Dictionary<ulong, Vector3> forkedIndexProphecyTargets = [];
    private readonly Dictionary<ulong, ushort> forkedIndexProphecyTypes = [];
    private readonly HashSet<ulong> forkedIndexProphecyPreviewed = [];

    private readonly Dictionary<object, BozjaCast> forkedIndexCastViews = [];

    private IEnumerable<BozjaRule> ForkedIndexRules
        => forkedIndexOrdinary ? Definition.Rules : Definition.Rules.Take(3);

    private void BeginForkedNormalIndex()
    {
        if (!IsForkedNormalIndex)
            return;
        ClearForkedNormalIndex();
        Arena = ForkedNormalIndexCatalog.InitialBounds;
        Center = ForkedNormalIndexCatalog.ArenaCenter;
        forkedIndexSampleRadius = ForkedNormalIndexCatalog.InitialRadius;
        if (Primary?.Cast != null)
        {
            forkedIndexOrdinary = true;
            ReplayForkedIndexOrdinaryComponents();
        }
    }

    private void ClearForkedNormalIndex()
    {
        forkedIndexPhase = 0;
        forkedIndexOrdinary = false;
        forkedIndexGuideActive = false;
        forkedIndexGuideExpire = default;
        forkedIndexKbArrowsActive = false;
        forkedIndexKbArrowsExpire = default;
        forkedIndexExtraDangerActive = false;
        forkedIndexSampleRadius = 0f;
        ClearForkedIndexPhaseVolatile();
        if (IsForkedNormalIndex)
        {
            Arena = ForkedNormalIndexCatalog.InitialBounds;
            Center = ForkedNormalIndexCatalog.ArenaCenter;
            forkedIndexSampleRadius = ForkedNormalIndexCatalog.InitialRadius;
        }
    }

    private void ClearForkedIndexPhaseVolatile()
    {
        forkedIndexFlareActivation = null;
        forkedIndexAwayCasts.Clear();
        forkedIndexNearCasts.Clear();
        forkedIndexOrbAoes.Clear();
        forkedIndexOrbKnown.Clear();
        Array.Clear(forkedIndexOrbAdded);
        Array.Clear(forkedIndexOrbActor);
        Array.Clear(forkedIndexOrbDir);
        Array.Clear(forkedIndexOrbAngle);
        forkedIndexOrbPendingCount = 0;
        forkedIndexOrbLastSeen = default;
        forkedIndexOrbSpawnTime = default;
        forkedIndexOrbWave = 0;
        forkedIndexRingAoes.Clear();
        forkedIndexRingKnown.Clear();
        forkedIndexWaitActive = false;
        forkedIndexWaitExpire = default;
        forkedIndexChemRects = new();
        forkedIndexHolyCenters.Clear();
        forkedIndexSlashCombos = new();
        forkedIndexFlames.Clear();
        forkedIndexProphecyCasts = new();
        forkedIndexProphecyPreview.Clear();
        forkedIndexProphecyTargets.Clear();
        forkedIndexProphecyTypes.Clear();
        forkedIndexProphecyPreviewed.Clear();
        forkedIndexCastViews.Clear();
    }

    private void TransitionForkedIndexPhase(int nextPhase, bool ordinaryOnEntry)
    {
        ClearForkedIndexPhaseVolatile();
        forkedIndexPhase = nextPhase;
        forkedIndexOrdinary = ordinaryOnEntry;
        if (forkedIndexOrdinary)
            ReplayForkedIndexOrdinaryComponents();
    }

    private void ReplayForkedIndexOrdinaryComponents()
    {
        foreach (var actor in Actors.Values)
        {
            if (actor.Destroyed)
                continue;
            if (actor.NativeNpc)
            {
                ForkedNormalIndexActorCreated(actor);
                if (actor.Cast != null)
                    ForkedIndexStartOrdinary(actor);
            }
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ForkedIndexStatusOrdinary(actor, status, true);
            if (actor.ObservedTether.Target != 0)
                ForkedIndexTetherOrdinary(actor, actor.ObservedTether, false);
        }
    }

    private void UpdateForkedNormalIndex()
    {
        if (!IsForkedNormalIndex || !Active || Primary is not { } primary)
            return;

        if (primary.Destroyed || primary.Actor.Dead)
        {
            ClearForkedNormalIndex();
            Active = false;
            Completed = true;
            return;
        }

        // Phase transitions mirror IndexStates p0..p5, resetting the 12 phase-volatile
        // components while preserving KeepOnPhaseChange components (ArenaShapes & FlyingDecree*).
        switch (forkedIndexPhase)
        {
            case 0:
                if (primary.Cast?.ActionId != 48415u)
                    TransitionForkedIndexPhase(1, false);
                else if (!forkedIndexOrdinary)
                {
                    forkedIndexOrdinary = true;
                    ReplayForkedIndexOrdinaryComponents();
                }
                break;
            case 1:
                if (primary.Cast?.ActionId == 48394u)
                    TransitionForkedIndexPhase(2, true);
                else if (!forkedIndexOrdinary && primary.Cast != null)
                {
                    forkedIndexOrdinary = true;
                    ReplayForkedIndexOrdinaryComponents();
                }
                break;
            case 2:
                if (primary.Cast?.ActionId is 48384u or 48386u)
                    TransitionForkedIndexPhase(3, true);
                break;
            case 3:
                if (primary.Cast?.ActionId == 48394u)
                    TransitionForkedIndexPhase(4, true);
                break;
            case 4:
                if (primary.Cast?.ActionId is 48384u or 48386u)
                    TransitionForkedIndexPhase(5, true);
                break;
        }

        if (forkedIndexGuideActive && Now >= forkedIndexGuideExpire)
            forkedIndexGuideActive = false;
        if (forkedIndexKbArrowsActive && Now >= forkedIndexKbArrowsExpire)
            forkedIndexKbArrowsActive = false;
        if (forkedIndexWaitActive && Now >= forkedIndexWaitExpire)
            forkedIndexWaitActive = false;

        forkedIndexHolyCenters.RemoveAll(c => Now > c.Activation.AddSeconds(1d));
        forkedIndexChemRects.Prune(Now);
        forkedIndexSlashCombos.Prune(Now);
        forkedIndexProphecyCasts.Prune(Now);

        UpdateForkedIndexOrbs();
        UpdateForkedIndexProphecyPreview();
    }

    private float? ForkedIndexFloorDir(int prop)
    {
        var oid = prop switch
        {
            0 => 0x1EC008u, // FireSector
            1 => 0x1EC00Au, // ThunderSector
            2 => 0x1EC009u, // IceSector
            _ => 0u,
        };
        if (oid == 0u)
            return null;
        foreach (var a in Actors.Values)
            if (!a.Destroyed && !a.Actor.Dead && a.Actor.Oid == oid)
                return a.Actor.Rotation + MathF.PI;
        return null;
    }

    private static float ForkedIndexNormalizeAngle(float rad)
    {
        while (rad <= -MathF.PI) rad += MathF.Tau;
        while (rad > MathF.PI) rad -= MathF.Tau;
        return rad;
    }

    private static float ForkedIndexClockwiseDiff(float from, float to)
        => (ForkedIndexNormalizeAngle(from - to) + MathF.Tau) % MathF.Tau;

    private void UpdateForkedIndexOrbs()
    {
        foreach (var oid in new[] { 0x4B65u, 0x4B66u, 0x4B64u })
        {
            foreach (var b in Actors.Values)
            {
                if (b.Destroyed || b.Actor.Dead || b.Actor.Oid != oid || !forkedIndexOrbKnown.Add(b.Actor.Id))
                    continue;
                var prop = oid == 0x4B65u ? 0 : oid == 0x4B66u ? 1 : 2;
                if (forkedIndexOrbAdded[prop] || ForkedIndexFloorDir(prop) is not { } dir)
                    continue;
                forkedIndexOrbAdded[prop] = true;
                forkedIndexOrbActor[prop] = b.Actor.Id;
                forkedIndexOrbDir[prop] = dir;
                var toBall = SbExAngleFromDirection(b.Actor.Position.X - Center.X, b.Actor.Position.Z - Center.Z);
                var d1 = ForkedIndexClockwiseDiff(toBall, dir);
                var d2 = ForkedIndexClockwiseDiff(toBall, dir + MathF.PI);
                forkedIndexOrbAngle[prop] = MathF.Min(d1, d2);
                forkedIndexOrbLastSeen = Now;
                ++forkedIndexOrbPendingCount;
            }
        }

        if (forkedIndexOrbPendingCount > 0 && (Now - forkedIndexOrbLastSeen).TotalSeconds > 0.5d)
        {
            var order = new List<int>(forkedIndexOrbPendingCount);
            for (var i = 0; i < 3; ++i)
                if (forkedIndexOrbAdded[i])
                    order.Add(i);
            order.Sort((x, y) => forkedIndexOrbAngle[x].CompareTo(forkedIndexOrbAngle[y]));
            foreach (var prop in order)
            {
                if (forkedIndexOrbWave == 0)
                    forkedIndexOrbSpawnTime = Now;
                ++forkedIndexOrbWave;
                var activation = forkedIndexOrbSpawnTime.AddSeconds(7.3f + (forkedIndexOrbWave - 1) * 2.5f);
                var dir = forkedIndexOrbDir[prop];
                forkedIndexOrbAoes.Add(new(ForkedIndexCone60, Center, dir, activation, forkedIndexOrbActor[prop]));
                forkedIndexOrbAoes.Add(new(ForkedIndexCone60, Center, dir + MathF.PI, activation, forkedIndexOrbActor[prop]));
            }
            forkedIndexOrbPendingCount = 0;
        }
    }

    private void UpdateForkedIndexProphecyPreview()
    {
        foreach (var (id, extra) in forkedIndexProphecyTypes)
        {
            if (forkedIndexProphecyPreviewed.Add(id) && forkedIndexProphecyTargets.TryGetValue(id, out var origin))
            {
                var shape = extra == 0x44C ? ForkedIndexCleansingDonut : ForkedIndexStarfallCircle;
                forkedIndexProphecyPreview.Add(new(shape, origin, Now.AddSeconds(9.4d), id));
            }
        }
    }

    private void ForkedNormalIndexActorCreated(BozjaActor actor)
    {
        if (!IsForkedNormalIndex || !Active || !forkedIndexOrdinary)
            return;
        var prop = actor.Actor.Oid switch
        {
            0x1EC00Bu => 0,
            0x1EC00Du => 1,
            0x1EC00Cu => 2,
            _ => -1,
        };
        if (prop < 0 || !forkedIndexRingKnown.Add(actor.Actor.Id))
            return;
        if (ForkedIndexFloorDir(prop) is not { } dir)
            return;
        var activation = Now.AddSeconds(6.7d);
        forkedIndexRingAoes.Add(new(ForkedIndexCone60, Center, dir, activation, actor.Actor.Id));
        forkedIndexRingAoes.Add(new(ForkedIndexCone60, Center, dir + MathF.PI, activation, actor.Actor.Id));
    }

    private void ForkedNormalIndexActorRemoved(BozjaActor actor)
    {
        if (!IsForkedNormalIndex || !Active)
            return;
        forkedIndexChemRects.RemoveActor(actor.Actor.Id);
        forkedIndexSlashCombos.RemoveActor(actor.Actor.Id);
        forkedIndexProphecyCasts.RemoveActor(actor.Actor.Id);
        forkedIndexAwayCasts.RemoveAll(c => c.ActorId == actor.Actor.Id);
        forkedIndexNearCasts.RemoveAll(c => c.ActorId == actor.Actor.Id);
    }

    private void ForkedNormalIndexStart(BozjaActor actor)
    {
        if (!IsForkedNormalIndex || !Active || !actor.NativeNpc || actor.Cast == null)
            return;

        // KeepOnPhaseChange components first
        switch (actor.Cast.ActionId)
        {
            case 48401u: // ElementaryChemistry
                forkedIndexExtraDangerActive = true;
                break;
            case 48403u: // PropulsiveProphecy
                forkedIndexGuideActive = true;
                forkedIndexGuideExpire = Now.AddSeconds(15d);
                forkedIndexKbArrowsActive = true;
                forkedIndexKbArrowsExpire = Now.AddSeconds(15d);
                break;
        }

        ForkedIndexStartOrdinaryIfActive(actor);
    }

    private void ForkedIndexStartOrdinaryIfActive(BozjaActor actor)
    {
        if (ReferenceEquals(actor, Primary) && !forkedIndexOrdinary)
        {
            forkedIndexOrdinary = true;
            ReplayForkedIndexOrdinaryComponents();
            return;
        }
        if (forkedIndexOrdinary)
            ForkedIndexStartOrdinary(actor);
    }

    private void ForkedIndexStartOrdinary(BozjaActor actor)
    {
        if (actor.Cast is not { } cast)
            return;
        var aid = cast.ActionId;
        var pos = actor.Actor.Position with { Y = 0f };
        var rot = cast.Rotation ?? actor.Actor.Rotation;
        var act = Activation(actor);

        switch (aid)
        {
            case 48415u: // Flare
                forkedIndexFlareActivation = act;
                break;
            case 48385u: // RomeosBallad
                if (!forkedIndexAwayCasts.Any(c => c.ActorId == actor.Actor.Id))
                    forkedIndexAwayCasts.Add((actor.Actor.Id, pos, act));
                break;
            case 48387u: // Aim
                if (!forkedIndexNearCasts.Any(c => c.ActorId == actor.Actor.Id))
                    forkedIndexNearCasts.Add((actor.Actor.Id, pos, act));
                break;
            case 48394u: // OmniElements
                forkedIndexOrbAoes.Clear();
                forkedIndexOrbKnown.Clear();
                Array.Clear(forkedIndexOrbAdded);
                Array.Clear(forkedIndexOrbActor);
                forkedIndexOrbSpawnTime = default;
                forkedIndexOrbWave = 0;
                forkedIndexRingAoes.Clear();
                forkedIndexRingKnown.Clear();
                forkedIndexHolyCenters.Clear();
                forkedIndexProphecyPreview.Clear();
                forkedIndexProphecyTargets.Clear();
                forkedIndexProphecyTypes.Clear();
                forkedIndexProphecyPreviewed.Clear();
                break;
            case 48400u: // ElementaryEvocation
                forkedIndexOrbAoes.Clear();
                forkedIndexOrbKnown.Clear();
                Array.Clear(forkedIndexOrbAdded);
                Array.Clear(forkedIndexOrbActor);
                forkedIndexOrbSpawnTime = default;
                forkedIndexOrbWave = 0;
                break;
            case 48401u: // ElementaryChemistry
            case 48905u: // UnknownWeaponskill2
                forkedIndexWaitActive = false;
                if (aid == 48905u)
                    forkedIndexChemRects.Start(aid, actor.Actor.Id, ForkedIndexChemRect, pos, rot, act, cast.EffectSeen, Now);
                break;
            case 48405u: // Shockwave1
            case 48406u: // Shockwave
                if (!cast.EffectSeen
                    && !forkedIndexHolyCenters.Any(c => DistanceSquared(c.Origin, pos) < 1f && Math.Abs((c.Activation - act).TotalSeconds) < 1d))
                    forkedIndexHolyCenters.Add((pos, act));
                break;
            case 48391u: // WindSlash
            case 48389u: // Iainuki
                forkedIndexSlashCombos.Start(aid, actor.Actor.Id, ForkedIndexCone60, pos, rot, act, cast.EffectSeen, Now);
                break;
            case 48413u: // Starfall
            case 48414u: // Cleansing
            {
                forkedIndexProphecyPreview.RemoveAll(a => SbExInCircle(a.Origin, pos, 0.5f));
                var shape = aid == 48413u ? ForkedIndexStarfallCircle : ForkedIndexCleansingDonut;
                forkedIndexProphecyCasts.Start(aid, actor.Actor.Id, shape, pos, rot, act, cast.EffectSeen, Now);
                break;
            }
        }
    }

    private void ForkedNormalIndexFinish(BozjaActor actor, ReplayCast spell)
    {
        if (!IsForkedNormalIndex || !Active || !actor.NativeNpc)
            return;

        var aid = spell.ActionId;
        var pos = actor.Actor.Position with { Y = 0f };
        var act = spell.FinishAt;

        // KeepOnPhaseChange components
        if (aid == 48394u && Arena != ForkedNormalIndexCatalog.FullBounds)
        {
            Arena = ForkedNormalIndexCatalog.FullBounds;
            Center = ForkedNormalIndexCatalog.ArenaCenter;
            forkedIndexSampleRadius = ForkedNormalIndexCatalog.FullRadius;
        }
        else if (aid == 48401u)
        {
            forkedIndexExtraDangerActive = false;
            if (Arena != ForkedNormalIndexCatalog.InitialBounds)
            {
                Arena = ForkedNormalIndexCatalog.InitialBounds;
                Center = ForkedNormalIndexCatalog.ArenaCenter;
                forkedIndexSampleRadius = ForkedNormalIndexCatalog.InitialRadius;
            }
        }

        if (aid is 48405u or 48406u)
        {
            if (!spell.EffectSeen)
                forkedIndexGuideActive = false;
            forkedIndexKbArrowsActive = false;
        }

        // Ordinary components
        if (!forkedIndexOrdinary)
            return;
        switch (aid)
        {
            case 48415u: // Flare
                forkedIndexFlareActivation = null;
                break;
            case 48385u: // RomeosBallad
                forkedIndexAwayCasts.RemoveAll(c => c.ActorId == actor.Actor.Id);
                break;
            case 48387u: // Aim
                forkedIndexNearCasts.RemoveAll(c => c.ActorId == actor.Actor.Id);
                break;
            case 48394u: // OmniElements
            {
                forkedIndexWaitActive = true;
                forkedIndexWaitExpire = Now.AddSeconds(100d);
                break;
            }
            case 48905u:
                forkedIndexChemRects.Finish(aid, actor.Actor.Id, act, spell.EffectSeen, Now);
                break;
            case 48405u:
            case 48406u:
                forkedIndexHolyCenters.RemoveAll(c => SbExInCircle(c.Origin, pos, 0.5f));
                break;
            case 48391u:
            case 48389u:
                forkedIndexSlashCombos.Finish(aid, actor.Actor.Id, act, spell.EffectSeen, Now);
                break;
            case 48413u:
            case 48414u:
                forkedIndexProphecyCasts.Finish(aid, actor.Actor.Id, act, spell.EffectSeen, Now);
                break;
        }
    }

    private void ForkedNormalIndexStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsForkedNormalIndex || !Active || !forkedIndexOrdinary)
            return;
        ForkedIndexStatusOrdinary(actor, status, gain);
    }

    private void ForkedIndexStatusOrdinary(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (gain && status.Id == 2552u)
            forkedIndexProphecyTypes[actor.Actor.Id] = status.Param;
    }

    private void ForkedNormalIndexTether(BozjaActor source, (uint Id, ulong Target) tether, bool lost)
    {
        if (!IsForkedNormalIndex || !Active || !forkedIndexOrdinary)
            return;
        ForkedIndexTetherOrdinary(source, tether, lost);
    }

    private void ForkedIndexTetherOrdinary(BozjaActor source, (uint Id, ulong Target) tether, bool lost)
    {
        if (!lost)
        {
            if (source.Actor.Oid == 0x4B72u && tether.Id == 88u)
                forkedIndexProphecyTargets[tether.Target] = source.Actor.Position with { Y = 0f };
        }
        else
        {
            var prop = source.Actor.Oid switch
            {
                0x4B65u => 0,
                0x4B66u => 1,
                0x4B64u => 2,
                _ => -1,
            };
            if (prop < 0 || source.Actor.Id != forkedIndexOrbActor[prop])
                return;
            var activation = Now.AddSeconds(0.63d);
            for (var i = 0; i < forkedIndexOrbAoes.Count; ++i)
                if (forkedIndexOrbAoes[i].ActorId == source.Actor.Id)
                    forkedIndexOrbAoes[i].Activation = activation;
        }
    }

    private void ForkedNormalIndexIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsForkedNormalIndex || !Active || !forkedIndexOrdinary)
            return;
        if (icon == 466u)
        {
            var t = Actors.GetValueOrDefault(target) ?? actor;
            forkedIndexFlames.Add(new(t, 6f, Now.AddSeconds(5.1d)));
        }
    }

    private void ForkedNormalIndexEffect(BozjaActor caster, uint action, ulong target, uint sequence)
    {
        if (!IsForkedNormalIndex || !Active || !forkedIndexOrdinary)
            return;
        switch (action)
        {
            case 48396u:
            case 48397u:
            case 48398u:
            {
                var prop = action == 48396u ? 0 : action == 48398u ? 1 : 2;
                forkedIndexOrbAoes.RemoveAll(a => a.ActorId == forkedIndexOrbActor[prop] && a.Activation <= Now.AddSeconds(1d));
                forkedIndexOrbAdded[prop] = false;
                break;
            }
            case 48905u:
                forkedIndexChemRects.Effect(action, caster.Actor.Id, sequence, Now);
                break;
            case 48391u:
            case 48389u:
                forkedIndexSlashCombos.Effect(action, caster.Actor.Id, sequence, Now);
                break;
            case 48413u:
            case 48414u:
                forkedIndexProphecyCasts.Effect(action, caster.Actor.Id, sequence, Now);
                break;
            case 48420u:
            {
                var idx = forkedIndexFlames.FindIndex(f => f.Target.Actor.Id == target);
                if (idx >= 0)
                    forkedIndexFlames.RemoveAt(idx);
                break;
            }
        }
    }

    private BozjaCast ForkedIndexViewCast(object key, BozjaRule rule, GeometryTemplate shape, Vector3 origin, float rotation, DateTime activation)
    {
        if (!forkedIndexCastViews.TryGetValue(key, out var cast)
            || !ReferenceEquals(cast.Shape, shape) || cast.Origin != origin || cast.Rotation != rotation || cast.Activation != activation)
        {
            cast = new(++serial, rule, Primary!, origin, rotation, activation) { ShapeOverride = shape };
            forkedIndexCastViews[key] = cast;
        }
        return cast;
    }

    private static DateTime? ForkedIndexEarliestActivation<T>(IEnumerable<T> items, Func<T, DateTime> getAct)
    {
        DateTime? soon = null;
        foreach (var item in items)
        {
            var act = getAct(item);
            if (soon == null || act < soon.Value)
                soon = act;
        }
        return soon;
    }

    private DateTime? ForkedIndexProphecyNearestSettle()
    {
        forkedIndexProphecyPreview.RemoveAll(a => a.Activation.AddSeconds(0.5d) < Now);
        if (forkedIndexProphecyPreview.Count == 0)
            return null;
        var soon = forkedIndexProphecyPreview[0].Activation;
        for (var i = 1; i < forkedIndexProphecyPreview.Count; ++i)
            if (forkedIndexProphecyPreview[i].Activation < soon)
                soon = forkedIndexProphecyPreview[i].Activation;
        return soon;
    }

    private bool ForkedIndexShouldSuppress(DateTime mechActivation)
    {
        var settle = ForkedIndexProphecyNearestSettle();
        return settle != null && mechActivation > settle.Value.AddSeconds(1.5f);
    }

    private IEnumerable<ForkedIndexAngleAoe> ForkedIndexActiveOrbs()
    {
        forkedIndexOrbAoes.RemoveAll(a => a.Activation.AddSeconds(3d) < Now);
        return ForkedIndexGradeAngleAoes(forkedIndexOrbAoes);
    }

    private IEnumerable<ForkedIndexAngleAoe> ForkedIndexActiveRings()
    {
        forkedIndexRingAoes.RemoveAll(a => a.Activation.AddSeconds(0.5d) < Now);
        return ForkedIndexGradeAngleAoes(forkedIndexRingAoes);
    }

    private static List<ForkedIndexAngleAoe> ForkedIndexGradeAngleAoes(List<ForkedIndexAngleAoe> list)
    {
        var soon = DateTime.MaxValue;
        for (var i = 0; i < list.Count; ++i)
            if (list[i].Activation < soon)
                soon = list[i].Activation;
        for (var i = 0; i < list.Count; ++i)
        {
            var urgent = soon != DateTime.MaxValue && list[i].Activation <= soon.AddSeconds(0.5f);
            list[i].Danger = urgent;
            list[i].Risky = urgent;
        }
        return list;
    }

    private IEnumerable<BozjaAoe> ForkedNormalIndexVisible()
    {
        if (!HasForkedNormalIndexDrawing)
            yield break;

        var orbAoes = ForkedIndexActiveOrbs().ToArray();
        var ringAoes = ForkedIndexActiveRings().ToArray();
        var chemAoes = forkedIndexChemRects.Visible(Now, double.PositiveInfinity).ToArray();
        var slashAoes = forkedIndexSlashCombos.Visible(Now, 3d).ToArray();
        var prophecyCasts = forkedIndexProphecyCasts.Visible(Now, double.PositiveInfinity).ToArray();
        forkedIndexProphecyPreview.RemoveAll(a => a.Activation.AddSeconds(0.5d) < Now);

        foreach (var rule in ForkedIndexRules)
        {
            switch (rule.Component)
            {
                case "SealedImplementsAway":
                    foreach (var c in forkedIndexAwayCasts)
                        yield return new(ForkedIndexViewCast(c.ActorId, rule, ForkedIndexAwayCircle, c.Origin, 0f, c.Activation), false, true);
                    break;
                case "SealedImplementsNear":
                    foreach (var c in forkedIndexNearCasts)
                        yield return new(ForkedIndexViewCast(c.ActorId, rule, ForkedIndexNearCircle, c.Origin, 0f, c.Activation), false, true);
                    break;
                case "ElementOrbs":
                    foreach (var o in orbAoes)
                        yield return new(ForkedIndexViewCast(o, rule, o.Shape, o.Origin, o.Rotation, o.Activation), o.Danger, o.Risky);
                    break;
                case "ElementRings":
                    foreach (var r in ringAoes)
                        yield return new(ForkedIndexViewCast(r, rule, r.Shape, r.Origin, r.Rotation, r.Activation), r.Danger, r.Risky);
                    break;
                case "ElementaryChemistryRects":
                    foreach (var a in chemAoes)
                        yield return new(ForkedIndexViewCast(a, rule, a.Shape, a.Origin, a.Rotation, a.Activation), a.Danger, a.Risky);
                    break;
                case "SlashCombos":
                    foreach (var s in slashAoes)
                        yield return new(ForkedIndexViewCast(s, rule, s.Shape, s.Origin, s.Rotation, s.Activation), s.Danger, s.Risky);
                    break;
                case "ProphecyMeteors":
                    foreach (var p in prophecyCasts)
                        yield return new(ForkedIndexViewCast(p, rule, p.Shape, p.Origin, p.Rotation, p.Activation), p.Danger, p.Risky);
                    foreach (var pv in forkedIndexProphecyPreview)
                        yield return new(ForkedIndexViewCast(pv, rule, pv.Shape, pv.Origin, 0f, pv.Activation), Danger: true, Risky: true);
                    break;
                case "ArenaShapes":
                    if (forkedIndexExtraDangerActive)
                        yield return new(ForkedIndexViewCast("extra", rule, ForkedNormalIndexCatalog.ExtraShape, Center, 0f, default), Danger: true, Risky: true);
                    break;
            }
        }
    }

    private IEnumerable<BozjaHint> ForkedNormalIndexHints(BozjaActor viewer)
    {
        if (!HasForkedNormalIndexDrawing)
            yield break;

        var pos = viewer.Actor.Position;
        var aoes = ForkedNormalIndexVisible().ToArray();
        foreach (var rule in ForkedIndexRules)
        {
            if (rule.Component is "FlyingDecreeKnockbacks" or "HolyLanceShockwaves")
            {
                foreach (var (_, to) in ForkedNormalIndexMovements(viewer, rule))
                {
                    if (!Arena.Contains(to, 0f))
                    {
                        yield return new("About to be knocked into danger!", true);
                        break;
                    }
                }
                continue;
            }
            if (rule.Component == "AllConsumingFlames")
            {
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], forkedIndexFlames))
                    yield return h;
                continue;
            }
            foreach (var aoe in aoes)
            {
                if (aoe.Cast.Rule != rule || !aoe.Risky || aoe.Cast.Shape == null)
                    continue;
                var hit = aoe.Cast.Shape == ForkedNormalIndexCatalog.ExtraShape
                    ? ForkedNormalIndexCatalog.ExtraPoly.Contains(pos.X - Center.X, pos.Z - Center.Z)
                    : EwExShapeContains(aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation, pos);
                if (hit)
                {
                    yield return new("GTFO from aoe!", true);
                    break;
                }
            }
        }
    }

    private IEnumerable<string> ForkedNormalIndexGlobalHints(BozjaRule rule)
    {
        if (!HasForkedNormalIndexDrawing)
            yield break;
        if (rule.Component == "FlareCasts" && forkedIndexFlareActivation != null)
            yield return "核爆：全屏伤害";
    }

    private IEnumerable<BozjaZone> ForkedNormalIndexNavigation(BozjaActor viewer)
    {
        if (!HasForkedNormalIndexDrawing)
            yield break;

        if (forkedIndexExtraDangerActive)
            yield return new("ftmn4/arena/extra", "ArenaShapes", default, ForkedNormalIndexCatalog.ExtraShape, Center, 0f);

        if (forkedIndexGuideActive && Now < forkedIndexGuideExpire)
            yield return new("ftmn4/guide/kbdeath", "FlyingDecreeGuide", Now.AddSeconds(11d),
                new ForkedIndexKnockbackDeathTemplate(Arena), Center, 0f);

        var awayAct = ForkedIndexEarliestActivation(forkedIndexAwayCasts, c => c.Activation);
        if (awayAct == null || !ForkedIndexShouldSuppress(awayAct.Value))
        {
            for (var i = 0; i < forkedIndexAwayCasts.Count; ++i)
            {
                var c = forkedIndexAwayCasts[i];
                yield return new($"ftmn4/away/{i}", "SealedImplementsAway", c.Activation, ForkedIndexAwayCircle, c.Origin, 0f);
            }
        }

        for (var i = 0; i < forkedIndexNearCasts.Count; ++i)
        {
            var c = forkedIndexNearCasts[i];
            yield return new($"ftmn4/near/{i}", "SealedImplementsNear", c.Activation, ForkedIndexNearCircle, c.Origin, 0f);
        }

        foreach (var o in ForkedIndexActiveOrbs())
            if (o.Risky)
                yield return new($"ftmn4/orb/{o.ActorId}/{o.Rotation:F2}", "ElementOrbs", o.Activation, o.Shape, o.Origin, o.Rotation);

        foreach (var r in ForkedIndexActiveRings())
            if (r.Risky)
                yield return new($"ftmn4/ring/{r.ActorId}/{r.Rotation:F2}", "ElementRings", r.Activation, r.Shape, r.Origin, r.Rotation);

        var chemIdx = 0;
        foreach (var a in forkedIndexChemRects.Visible(Now, double.PositiveInfinity))
            if (a.Risky)
                yield return new($"ftmn4/chem/{chemIdx++}", "ElementaryChemistryRects", a.Activation, a.Shape, a.Origin, a.Rotation);

        var slashAoes = forkedIndexSlashCombos.Visible(Now, 3d).ToArray();
        var slashAct = ForkedIndexEarliestActivation(slashAoes, a => a.Activation);
        if (slashAct == null || !ForkedIndexShouldSuppress(slashAct.Value))
        {
            var slashIdx = 0;
            foreach (var s in slashAoes)
                if (s.Risky)
                    yield return new($"ftmn4/slash/{slashIdx++}", "SlashCombos", s.Activation, s.Shape, s.Origin, s.Rotation);
        }

        foreach (var z in EwExUniformStackSpreadNavigation(viewer, Definition.Rules.First(r => r.Component == "AllConsumingFlames"), [], forkedIndexFlames))
            yield return z;

        forkedIndexProphecyPreview.RemoveAll(a => a.Activation.AddSeconds(0.5d) < Now);
        var pIdx = 0;
        foreach (var p in forkedIndexProphecyCasts.Visible(Now, double.PositiveInfinity))
            if (p.Risky)
                yield return new($"ftmn4/prophecy/cast/{pIdx++}", "ProphecyMeteors", p.Activation, p.Shape, p.Origin, p.Rotation);
        foreach (var pv in forkedIndexProphecyPreview)
            yield return new($"ftmn4/prophecy/preview/{pv.ActorId}", "ProphecyMeteors", pv.Activation, pv.Shape, pv.Origin, 0f);

        var nearAct = ForkedIndexEarliestActivation(forkedIndexNearCasts, c => c.Activation);
        var nearGoalActive = nearAct != null && !ForkedIndexShouldSuppress(nearAct.Value);
        var waitActive = forkedIndexWaitActive && Now < forkedIndexWaitExpire;
        if (nearGoalActive || waitActive)
        {
            yield return new("ftmn4/goals", nearGoalActive ? "SealedImplementsNear" : "ElementWaitGuide", default,
                new ForkedIndexGoalTemplate(Center, nearGoalActive, waitActive, ForkedNormalIndexCatalog.ElementWaitSpots, Arena),
                Center, 0f, Goal: true);
        }
    }

    private IEnumerable<BozjaDamage> ForkedNormalIndexDamage(BozjaRule rule)
    {
        if (!HasForkedNormalIndexDrawing)
            return [];
        return rule.Component switch
        {
            "FlareCasts" => forkedIndexFlareActivation is { } f ? [new(PartyMask(_ => true), f, "Raidwide")] : [],
            "AllConsumingFlames" => EwExUniformStackSpreadDamage([], forkedIndexFlames),
            _ => [],
        };
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> ForkedNormalIndexForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!HasForkedNormalIndexDrawing || rule.Component != "AllConsumingFlames")
            return [];
        return EwExUniformStackSpreadOutlines(viewer, rule, [], forkedIndexFlames);
    }

    internal IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> ForkedNormalIndexImportantPlayers(BozjaRule rule)
    {
        if (!HasForkedNormalIndexDrawing || rule.Component != "AllConsumingFlames")
            return [];
        return EwExUniformStackSpreadImportantPlayers([], forkedIndexFlames);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> ForkedNormalIndexMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!HasForkedNormalIndexDrawing)
            yield break;
        var from = viewer.Actor.Position with { Y = 0f };
        if (rule.Component == "HolyLanceShockwaves")
        {
            foreach (var c in forkedIndexHolyCenters)
            {
                var dx = from.X - c.Origin.X;
                var dz = from.Z - c.Origin.Z;
                var distSq = dx * dx + dz * dz;
                if (distSq <= 15f * 15f && distSq > 1e-4f)
                {
                    var inv = 1f / MathF.Sqrt(distSq);
                    var to = new Vector3(from.X + 10f * dx * inv, 0f, from.Z + 10f * dz * inv);
                    yield return (from, to);
                    from = to;
                }
            }
        }
        else if (rule.Component == "FlyingDecreeKnockbacks" && forkedIndexKbArrowsActive && Now < forkedIndexKbArrowsExpire)
        {
            foreach (var p in ForkedNormalIndexCatalog.PhantomPositions)
            {
                var dx = from.X - p.X;
                var dz = from.Z - p.Z;
                var distSq = dx * dx + dz * dz;
                if (distSq <= 15f * 15f && distSq > 1e-4f)
                {
                    var inv = 1f / MathF.Sqrt(distSq);
                    var to = new Vector3(from.X + 9f * dx * inv, 0f, from.Z + 9f * dz * inv);
                    yield return (from, to);
                    from = to;
                }
            }
        }
    }
}
