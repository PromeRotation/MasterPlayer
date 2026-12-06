using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly float DtEx2Deg45 = 45f * MathConstants.DegToRad;
    private static readonly float DtEx2Deg90 = 90f * MathConstants.DegToRad;
    private static readonly float DtEx2Deg135 = 135f * MathConstants.DegToRad;

    private static readonly GeometryTemplate DtEx2RegicidalCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate DtEx2HalfEdge = new ThaleiaBackRectTemplate(30f, 50f, 10f);
    private static readonly GeometryTemplate DtEx2HalfSide = RayRectangleTemplate.Symmetric(120f, 60f);
    private static readonly GeometryTemplate DtEx2FangSmallRect = RayRectangleTemplate.Symmetric(5f, 5f);
    private static readonly GeometryTemplate DtEx2FangLargeRect = RayRectangleTemplate.Symmetric(10f, 10f);
    private static readonly GeometryTemplate DtEx2CellRect = new RectangleTemplate(5f, 5f);
    private static readonly GeometryTemplate DtEx2ForgedNarrow = new RectangleTemplate(5f, 20f);
    private static readonly GeometryTemplate DtEx2ForgedWide = new RectangleTemplate(15f, 20f);
    private static readonly GeometryTemplate DtEx2ForgedKbShape = RayRectangleTemplate.Symmetric(20f, 20f);
    private static readonly GeometryTemplate DtEx2DrumCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate DtEx2AeroCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate DtEx2TriumphCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate DtEx2TriumphDonut = new DonutTemplate(3f, 8f);
    private static readonly GeometryTemplate DtEx2TurmoilCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate DtEx2BitterCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate DtEx2DutysEdgeRect = RayRectangleTemplate.Symmetric(8f, 100f);

    private static readonly IGeometryShape DtEx2SmallArena = new RectangleGeometry(DawntrailExtremeCatalog.DtExCenter, DtEx2Deg45, 20f, 20f);

    private static Vector2[] DtEx2RotatedSquareContour(Vector3 center, float halfWidth, float rotRad)
    {
        var (sin, cos) = MathF.SinCos(rotRad);
        var fx = sin * halfWidth;
        var fz = cos * halfWidth;
        var rx = -cos * halfWidth;
        var rz = sin * halfWidth;
        return
        [
            new(center.X - rx - fx, center.Z - rz - fz),
            new(center.X + rx - fx, center.Z + rz - fz),
            new(center.X + rx + fx, center.Z + rz + fz),
            new(center.X - rx + fx, center.Z - rz + fz),
        ];
    }

    private static readonly ClipperPolygon DtEx2TransitionPoly = ClipperPolygon.Difference(
        [DtEx2RotatedSquareContour(DawntrailExtremeCatalog.DtExCenter, 20f, DtEx2Deg45)],
        [DtEx2RotatedSquareContour(DawntrailExtremeCatalog.DtExCenter, 10f, DtEx2Deg45)],
        out _, out _, out _, out _);

    private static readonly GeometryTemplate DtEx2TransitionShape =
        new JeunoClipperPolygonTemplate(DtEx2TransitionPoly, DawntrailExtremeCatalog.DtExCenter);

    private static (IGeometryShape Shape, Vector3 ShiftedCenter, float SampleRadius) DtEx2BuildPlatformBounds(float angleRad)
    {
        var (sin, cos) = MathF.SinCos(angleRad);
        var shift = new Vector3(15f * sin, 0f, 15f * cos);
        var sq1 = DtEx2RotatedSquareContour(DawntrailExtremeCatalog.DtExCenter - shift, 10f, angleRad);
        var sq2 = DtEx2RotatedSquareContour(DawntrailExtremeCatalog.DtExCenter + shift, 10f, angleRad);
        var poly = ClipperPolygon.Difference([sq1, sq2], [], out _, out _, out _, out var rawRadius);
        var shiftedCenter = DawntrailExtremeCatalog.DtExCenter + shift;
        return (poly.ToArenaGeometry(shiftedCenter), shiftedCenter, rawRadius / 1.24f);
    }

    private static readonly (IGeometryShape Shape, Vector3 ShiftedCenter, float SampleRadius) DtEx2NwPlatform =
        DtEx2BuildPlatformBounds(DtEx2Deg135);

    private static readonly (IGeometryShape Shape, Vector3 ShiftedCenter, float SampleRadius) DtEx2NePlatform =
        DtEx2BuildPlatformBounds(-DtEx2Deg135);

    private float dtEx2SampleRadius;

    private (DateTime Activation, bool HasAoe) dtEx2DawnArenaChange;

    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> dtEx2ForwardBackwardAoes = [];
    private int dtEx2ForwardBackwardCasts;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> dtEx2HalfFullAoes = [];
    private int dtEx2HalfFullCasts;

    private readonly List<(BozjaActor Player, BozjaActor Enemy)> dtEx2RegicidalTethers = [];
    private ulong dtEx2RegicidalPlayers;
    private ulong dtEx2RegicidalInAnyAoe;
    private DateTime dtEx2RegicidalActivation;
    private int dtEx2RegicidalCasts;

    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> dtEx2ChasmSmallAoes = [];
    private int dtEx2ChasmSmallCasts;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> dtEx2ChasmLargeAoes = [];
    private int dtEx2ChasmLargeCasts;
    private bool dtEx2ChasmPlayerActive;
    private readonly List<BozjaActor> dtEx2ChasmTargets = [];
    private DateTime dtEx2ChasmActivation;
    private int dtEx2ChasmPlayerCasts;

    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> dtEx2ForgedNarrow = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> dtEx2ForgedWide = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> dtEx2ForgedKbAoes = [];
    private int dtEx2ForgedPatternN;
    private int dtEx2ForgedPatternS;
    private int dtEx2ForgedCasts;
    private int dtEx2ForgedKbCasts;

    private bool dtEx2PlatformsActive;
    private readonly List<EwExStackEntry> dtEx2DrumStacks = [];
    private int dtEx2DrumFinishedStacks;

    private readonly List<(GeometryTemplate Shape, Vector3 Direction, DateTime Activation)> dtEx2TriumphLines = [];
    private DateTime dtEx2TriumphNextActivation;
    private int dtEx2TriumphCasts;

    private ulong dtEx2TurmoilTargets;
    private int dtEx2TurmoilCasts;

    private BozjaActor? dtEx2BwSource;
    private ulong dtEx2BwPrevTarget;
    private readonly List<EwExBait> dtEx2BwBaits = [];
    private int dtEx2BwCasts;

    private readonly List<EwExBait> dtEx2DutysEdgeBaits = [];
    private int dtEx2DutysEdgeCastCounter;
    private int dtEx2DutysEdgeCasts;

    private readonly BozjaActor?[] dtEx2ChainPartners = new BozjaActor?[64];
    private int dtEx2ChainCasts;

    internal void DtEx2ResetArena(bool resetCenter)
    {
        Arena = Definition.Arena;
        dtEx2SampleRadius = 0f;
        if (resetCenter)
            Center = Definition.Center;
    }

    internal void DtEx2SetChasmPlayerActive(bool active) => dtEx2ChasmPlayerActive = active;

    internal int DtEx2ChasmSmallAoeCount => dtEx2ChasmSmallAoes.Count;
    internal int DtEx2TriumphCastCount => dtEx2TriumphCasts;
    internal bool DtEx2PlatformsActive => dtEx2PlatformsActive;
    internal int DtEx2BitingWindCount => Actors.Values.Count(a => !a.Destroyed && a.Actor.Oid == 0x42BEu);
    internal int DtEx2ForwardBackwardCasts => dtEx2ForwardBackwardCasts;
    internal int DtEx2HalfFullCasts => dtEx2HalfFullCasts;
    internal int DtEx2RegicidalCasts => dtEx2RegicidalCasts;
    internal int DtEx2ChasmSmallCasts => dtEx2ChasmSmallCasts;
    internal int DtEx2ChasmLargeCasts => dtEx2ChasmLargeCasts;
    internal int DtEx2ChasmPlayerCasts => dtEx2ChasmPlayerCasts;
    internal int DtEx2ForgedCasts => dtEx2ForgedCasts;
    internal int DtEx2DrumFinishedStacks => dtEx2DrumFinishedStacks;
    internal int DtEx2BwCasts => dtEx2BwCasts;
    internal int DtEx2DutysEdgeCasts => dtEx2DutysEdgeCasts;

    private void ClearDtEx2()
    {
        DtEx2ResetArena(true);
        dtEx2DawnArenaChange = default;
        dtEx2ForwardBackwardAoes.Clear();
        dtEx2ForwardBackwardCasts = 0;
        dtEx2HalfFullAoes.Clear();
        dtEx2HalfFullCasts = 0;
        dtEx2RegicidalTethers.Clear();
        dtEx2RegicidalPlayers = 0;
        dtEx2RegicidalInAnyAoe = 0;
        dtEx2RegicidalActivation = default;
        dtEx2RegicidalCasts = 0;
        dtEx2ChasmSmallAoes.Clear();
        dtEx2ChasmSmallCasts = 0;
        dtEx2ChasmLargeAoes.Clear();
        dtEx2ChasmLargeCasts = 0;
        dtEx2ChasmPlayerActive = false;
        dtEx2ChasmTargets.Clear();
        dtEx2ChasmActivation = default;
        dtEx2ChasmPlayerCasts = 0;
        dtEx2ForgedNarrow.Clear();
        dtEx2ForgedWide.Clear();
        dtEx2ForgedKbAoes.Clear();
        dtEx2ForgedPatternN = 0;
        dtEx2ForgedPatternS = 0;
        dtEx2ForgedCasts = 0;
        dtEx2ForgedKbCasts = 0;
        dtEx2PlatformsActive = false;
        dtEx2DrumStacks.Clear();
        dtEx2DrumFinishedStacks = 0;
        dtEx2TriumphLines.Clear();
        dtEx2TriumphNextActivation = default;
        dtEx2TriumphCasts = 0;
        dtEx2TurmoilTargets = 0;
        dtEx2TurmoilCasts = 0;
        dtEx2BwSource = null;
        dtEx2BwPrevTarget = 0;
        dtEx2BwBaits.Clear();
        dtEx2BwCasts = 0;
        dtEx2DutysEdgeBaits.Clear();
        dtEx2DutysEdgeCastCounter = 0;
        dtEx2DutysEdgeCasts = 0;
        Array.Clear(dtEx2ChainPartners);
        dtEx2ChainCasts = 0;
    }

    private void ClearDtEx2Rule(string name)
    {
        switch (name)
        {
            case "DawnOfAnAgeArenaChange": dtEx2DawnArenaChange = default; break;
            case "ForwardBackwardHalf": dtEx2ForwardBackwardAoes.Clear(); dtEx2ForwardBackwardCasts = 0; break;
            case "HalfFull": dtEx2HalfFullAoes.Clear(); dtEx2HalfFullCasts = 0; break;
            case "RegicidalRage": dtEx2RegicidalTethers.Clear(); dtEx2RegicidalPlayers = 0; dtEx2RegicidalInAnyAoe = 0; dtEx2RegicidalActivation = default; dtEx2RegicidalCasts = 0; break;
            case "ChasmOfVollokFangSmall": dtEx2ChasmSmallAoes.Clear(); dtEx2ChasmSmallCasts = 0; break;
            case "ChasmOfVollokFangLarge": dtEx2ChasmLargeAoes.Clear(); dtEx2ChasmLargeCasts = 0; break;
            case "ChasmOfVollokPlayer": dtEx2ChasmPlayerActive = false; dtEx2ChasmTargets.Clear(); dtEx2ChasmActivation = default; dtEx2ChasmPlayerCasts = 0; break;
            case "ForgedTrack": dtEx2ForgedNarrow.Clear(); dtEx2ForgedWide.Clear(); dtEx2ForgedKbAoes.Clear(); dtEx2ForgedPatternN = 0; dtEx2ForgedPatternS = 0; dtEx2ForgedCasts = 0; break;
            case "ForgedTrackKnockback": dtEx2ForgedKbCasts = 0; break;
            case "DrumOfVollokPlatforms": dtEx2PlatformsActive = false; break;
            case "DrumOfVollok": dtEx2DrumStacks.Clear(); dtEx2DrumFinishedStacks = 0; break;
            case "ProjectionOfTriumph": dtEx2TriumphLines.Clear(); dtEx2TriumphNextActivation = default; dtEx2TriumphCasts = 0; break;
            case "ProjectionOfTurmoil": dtEx2TurmoilTargets = 0; dtEx2TurmoilCasts = 0; break;
            case "BitterWhirlwind": dtEx2BwSource = null; dtEx2BwPrevTarget = 0; dtEx2BwBaits.Clear(); dtEx2BwCasts = 0; break;
            case "DutysEdge": dtEx2DutysEdgeBaits.Clear(); dtEx2DutysEdgeCastCounter = 0; dtEx2DutysEdgeCasts = 0; break;
            case "BurningChains": Array.Clear(dtEx2ChainPartners); dtEx2ChainCasts = 0; break;
        }
    }

    private void ReplayDtEx2Rule(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ProjectionOfTriumph":
                foreach (var a in Actors.Values.OrderBy(x => x.BirthOrder))
                    if (!a.Destroyed) DtEx2ActorCreated(a);
                break;
            case "ProjectionOfTurmoil":
                foreach (var (slot, a) in EwExAllSlots())
                    if (a.Actor.Statuses.Any(s => s.Id == 4047u))
                        dtEx2TurmoilTargets |= 1UL << slot;
                break;
        }
    }

    private void UpdateDtEx2()
    {
        if (EwExHas("RegicidalRage"))
        {
            dtEx2RegicidalInAnyAoe = 0;
            if (dtEx2RegicidalTethers.Count != 0)
            {
                foreach (var (slot, p) in SbExLivingParty())
                    foreach (var t in dtEx2RegicidalTethers)
                        if (!ReferenceEquals(t.Player, p) && SbExInCircle(p.Actor.Position, t.Player.Actor.Position, 8f))
                            dtEx2RegicidalInAnyAoe |= 1UL << slot;
            }
        }

        if (EwExHas("ChasmOfVollokPlayer") && dtEx2ChasmTargets.Count != 0)
            dtEx2ChasmTargets.RemoveAll(t => t.Destroyed || t.Actor.Dead);

        if (EwExHas("BitterWhirlwind") && dtEx2BwSource != null && dtEx2BwBaits.Count != 0
            && Actors.GetValueOrDefault(dtEx2BwSource.Actor.TargetId) is { } target)
        {
            if (dtEx2BwBaits.Count == 1 && dtEx2BwCasts == 1)
                dtEx2BwBaits[0] = dtEx2BwBaits[0] with { Target = target };
            else if (dtEx2BwBaits.Count == 2)
                dtEx2BwBaits[1] = dtEx2BwBaits[1] with { Target = target };
        }
    }

    private void DtEx2ActorCreated(BozjaActor actor)
    {
        if (EwExHas("ProjectionOfTriumph"))
        {
            var shape = actor.Actor.Oid switch
            {
                0x4156u => DtEx2TriumphCircle,
                0x4157u => DtEx2TriumphDonut,
                _ => null
            };
            if (shape != null)
            {
                var (sin, cos) = EwExDir(actor.Actor.Rotation);
                dtEx2TriumphLines.Add((shape, new Vector3(sin, 0f, cos), default));
                dtEx2TriumphNextActivation = Now.AddSeconds(9d);
            }
        }
    }

    private void DtEx2ActorTargetable(BozjaActor actor, bool targetable) { }

    private void DtEx2MapEffect(byte index, uint state)
    {
        if (index == 0x0B)
        {
            if (state == 0x00200010u && EwExHas("DawnOfAnAgeArenaChange"))
            {
                Arena = DtEx2SmallArena;
                dtEx2SampleRadius = 10f;
                dtEx2DawnArenaChange = default;
            }
            else if (EwExHas("DrumOfVollokPlatforms"))
            {
                if (state == 0x00800040u)
                {
                    Arena = DtEx2NwPlatform.Shape;
                    Center = DtEx2NwPlatform.ShiftedCenter;
                    dtEx2SampleRadius = DtEx2NwPlatform.SampleRadius;
                    dtEx2PlatformsActive = true;
                }
                else if (state == 0x02000100u)
                {
                    Arena = DtEx2NePlatform.Shape;
                    Center = DtEx2NePlatform.ShiftedCenter;
                    dtEx2SampleRadius = DtEx2NePlatform.SampleRadius;
                    dtEx2PlatformsActive = true;
                }
            }
        }

        if (EwExHas("ForgedTrack") && state != 0x00080004u)
        {
            switch (index)
            {
                case 2:
                    if (state is 0x00800040u or 0x02000100u) dtEx2ForgedPatternS = state == 0x00800040u ? 1 : 2;
                    break;
                case 3:
                    if (state is 0x02000100u or 0x00800040u) dtEx2ForgedPatternS = state == 0x02000100u ? 1 : 2;
                    break;
                case 5:
                    if (state is 0x00020001u or 0x00200010u) dtEx2ForgedPatternN = state == 0x00020001u ? 1 : 2;
                    break;
                case 8:
                    if (state is 0x00200010u or 0x00020001u) dtEx2ForgedPatternN = state == 0x00200010u ? 1 : 2;
                    break;
            }
        }
    }

    private void DtEx2Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (status.Id == 4047u && (onlyRule?.Component == "ProjectionOfTurmoil" || onlyRule == null && EwExHas("ProjectionOfTurmoil")))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64)
            {
                if (gain) dtEx2TurmoilTargets |= 1UL << slot;
                else dtEx2TurmoilTargets &= ~(1UL << slot);
            }
        }
    }

    private void DtEx2Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (tether.Id == 89u && (onlyRule?.Component == "RegicidalRage" || onlyRule == null && EwExHas("RegicidalRage")))
        {
            var target = Actors.GetValueOrDefault(tether.Target);
            if (target == null) return;
            var (player, enemy) = SbExSlot(source) >= 0 ? (source, target) : (target, source);
            var slot = SbExSlot(player);
            if (slot < 0) return;
            if (!lost)
            {
                dtEx2RegicidalTethers.Add((player, enemy));
                dtEx2RegicidalPlayers |= 1UL << slot;
                if (dtEx2RegicidalActivation == default)
                    dtEx2RegicidalActivation = Now;
            }
            else
            {
                dtEx2RegicidalTethers.Remove((player, enemy));
                dtEx2RegicidalPlayers &= ~(1UL << slot);
            }
        }
        else if (tether.Id == 128u && (onlyRule?.Component == "BurningChains" || onlyRule == null && EwExHas("BurningChains")))
        {
            var target = Actors.GetValueOrDefault(tether.Target);
            var sSlot = SbExSlot(source);
            var tSlot = target != null ? SbExSlot(target) : -1;
            if (!lost)
            {
                if (target != null)
                {
                    if (sSlot is >= 0 and < 64) dtEx2ChainPartners[sSlot] = target;
                    if (tSlot is >= 0 and < 64) dtEx2ChainPartners[tSlot] = source;
                }
            }
            else
            {
                if (sSlot is >= 0 and < 64) dtEx2ChainPartners[sSlot] = null;
                if (tSlot is >= 0 and < 64) dtEx2ChainPartners[tSlot] = null;
            }
        }
    }

    private void DtEx2Icon(BozjaActor actor, uint icon)
    {
        if (icon == 185u && EwExHas("ChasmOfVollokPlayer"))
        {
            dtEx2ChasmTargets.Add(actor);
            dtEx2ChasmActivation = Now.AddSeconds(6.1d);
        }
    }

    private bool StartDtEx2Rule(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        switch (rule.Component)
        {
            case "DawnOfAnAgeArenaChange":
                if (cast.ActionId == 37783u)
                    dtEx2DawnArenaChange = (AllianceRaidwideActivation(actor, 0.9d), true);
                return true;
            case "ForwardBackwardHalf":
            {
                var front = cast.ActionId is 37755u or 37756u or 39322u or 39323u;
                var left = cast.ActionId is 37756u or 37758u or 39323u or 39325u;
                if (cast.ActionId is not (37755u or 37756u or 37757u or 37758u or 39322u or 39323u or 39324u or 39325u))
                    return true;
                var cleaveDir = (cast.Rotation ?? 0f) + (front ? MathF.PI : 0f);
                var pos = SbExQuantized(actor.Actor.Position);
                var act = AllianceRaidwideActivation(actor);
                dtEx2ForwardBackwardAoes.Add((DtEx2HalfEdge, pos, cleaveDir, act));
                dtEx2ForwardBackwardAoes.Add((DtEx2HalfSide, pos, cleaveDir + (left ? DtEx2Deg90 : -DtEx2Deg90), act));
                return true;
            }
            case "HalfFull":
                if (cast.ActionId is 37736u or 37737u)
                {
                    var cleaveDir = (cast.Rotation ?? 0f) + (cast.ActionId == 37737u ? DtEx2Deg90 : -DtEx2Deg90);
                    dtEx2HalfFullAoes.Add((cast.Location with { Y = 0f }, cleaveDir, AllianceRaidwideActivation(actor)));
                }
                return true;
            case "ChasmOfVollokFangSmall":
                if (cast.ActionId == 37785u)
                {
                    const float platformOffset = 21.2132f;
                    var pos = cast.Location with { Y = 0f };
                    var dx = pos.X > Center.X ? -platformOffset : platformOffset;
                    var dz = pos.Z > Center.Z ? -platformOffset : platformOffset;
                    dtEx2ChasmSmallAoes.Add((SbExQuantized(pos + new Vector3(dx, 0f, dz)), cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                }
                return true;
            case "ChasmOfVollokFangLarge":
                if (cast.ActionId == 37779u)
                {
                    var pos = cast.Location with { Y = 0f };
                    var rot = cast.Rotation ?? 0f;
                    var act = AllianceRaidwideActivation(actor);
                    dtEx2ChasmLargeAoes.Add((pos, rot, act));
                    var mainOffset = DawntrailExtremeCatalog.DtExCenter - Center;
                    var fangOffset = pos - Center;
                    var dot = fangOffset.X * mainOffset.X + fangOffset.Z * mainOffset.Z;
                    var mirror = dot > 0f ? -2f * mainOffset : 2f * mainOffset;
                    dtEx2ChasmLargeAoes.Add((SbExQuantized(pos + mirror), rot, act));
                }
                return true;
            case "ForgedTrack":
                if (cast.ActionId == 37788u)
                {
                    var rot = cast.Rotation ?? 0f;
                    var (sin, cos) = EwExDir(rot);
                    // OrthoR of (sin, cos) is (-cos, sin).
                    var rx = -cos;
                    var rz = sin;
                    var ox = actor.Actor.Position.X - Center.X;
                    var oz = actor.Actor.Position.Z - Center.Z;
                    var laneOffset = ox * rx + oz * rz;
                    var laneRight = laneOffset > 0f;
                    var laneInner = laneOffset is > -5f and < 5f;
                    var west = ox > 0f;
                    if (oz < 0f)
                    {
                        if (dtEx2ForgedPatternN == 0) return true;
                        var rightIsWide = west == (dtEx2ForgedPatternN == 1);
                        var adj = laneOffset + (laneRight ? -5f : 5f);
                        var origin = Center + new Vector3(rx * adj, 0f, rz * adj);
                        if (rightIsWide == laneRight)
                            dtEx2ForgedWide.Add((origin, rot, AllianceRaidwideActivation(actor, 1.4f)));
                        else
                            dtEx2ForgedKbAoes.Add((origin, rot, AllianceRaidwideActivation(actor, 1.9f)));
                    }
                    else
                    {
                        if (dtEx2ForgedPatternS == 0) return true;
                        var crossInner = west == (dtEx2ForgedPatternS == 1);
                        var cross = crossInner == laneInner;
                        var adjRight = cross ^ laneRight;
                        var adj = (laneInner ? 7.5f : 2.5f) * (adjRight ? 1f : -1f);
                        dtEx2ForgedNarrow.Add((Center + new Vector3(rx * adj, 0f, rz * adj), rot, AllianceRaidwideActivation(actor, 1.3f)));
                    }
                }
                return true;
            case "DrumOfVollok":
                if (cast.ActionId == 37775u && Actors.GetValueOrDefault(cast.TargetId) is { } stackTarget)
                    dtEx2DrumStacks.Add(new(stackTarget, 4f, AllianceRaidwideActivation(actor), 2, 2, 0UL));
                return true;
            case "BitterWhirlwind":
                if (cast.ActionId == 39229u)
                {
                    dtEx2BwSource = actor;
                    if (Actors.GetValueOrDefault(actor.Actor.TargetId) is { } t)
                    {
                        var act = AllianceRaidwideActivation(actor);
                        dtEx2BwBaits.Add(new(actor, t, DtEx2BitterCircle, act));
                        dtEx2BwBaits.Add(new(actor, t, DtEx2BitterCircle, AllianceRaidwideActivation(actor, 3.1d)));
                    }
                }
                else if (cast.ActionId == 39230u)
                {
                    dtEx2BwCasts = 0;
                    dtEx2BwPrevTarget = cast.TargetId;
                }
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private bool FinishDtEx2Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (rule.Component == "DrumOfVollok" && spell.ActionId == 37775u)
        {
            for (var i = 0; i < dtEx2DrumStacks.Count; ++i)
                if (dtEx2DrumStacks[i].Target.Actor.Id == spell.TargetId)
                {
                    ++dtEx2DrumFinishedStacks;
                    dtEx2DrumStacks.RemoveAt(i);
                    break;
                }
            return true;
        }
        return rule.Kind == BozjaRuleKind.Artillery;
    }

    private void DtEx2Effect(BozjaActor caster, uint action, ulong target, IReadOnlyList<ulong>? targets)
    {
        switch (action)
        {
            case 37760u when EwExHas("ForwardBackwardHalf"):
                ++dtEx2ForwardBackwardCasts;
                break;
            case 37790u when EwExHas("HalfFull"):
                ++dtEx2HalfFullCasts;
                break;
            case 39228u when EwExHas("RegicidalRage"):
                ++dtEx2RegicidalCasts;
                dtEx2RegicidalActivation = default;
                break;
            case 37786u when EwExHas("ChasmOfVollokFangSmall"):
                ++dtEx2ChasmSmallCasts;
                break;
            case 37780u when EwExHas("ChasmOfVollokFangLarge"):
                ++dtEx2ChasmLargeCasts;
                break;
            case 37769u when EwExHas("ChasmOfVollokPlayer"):
                ++dtEx2ChasmPlayerCasts;
                break;
            case 37789u when EwExHas("ForgedTrack"):
                ++dtEx2ForgedCasts;
                dtEx2ForgedNarrow.Clear();
                break;
            case 37763u when EwExHas("ForgedTrack"):
                dtEx2ForgedWide.Clear();
                break;
            case 37766u when EwExHas("ForgedTrack"):
                dtEx2ForgedKbAoes.Clear();
                break;
            case 37767u when EwExHas("ForgedTrackKnockback"):
                ++dtEx2ForgedKbCasts;
                break;
            case 37771u or 37772u when EwExHas("ProjectionOfTriumph"):
                ++dtEx2TriumphCasts;
                dtEx2TriumphNextActivation = Now.AddSeconds(5d);
                break;
            case 37773u when EwExHas("ProjectionOfTurmoil"):
                ++dtEx2TurmoilCasts;
                break;
            case 39230u or 39232u when EwExHas("BitterWhirlwind"):
                ++dtEx2BwCasts;
                dtEx2BwPrevTarget = target == caster.Actor.Id && targets is { Count: > 0 } ? targets[0] : target;
                if (dtEx2BwBaits.Count != 0) dtEx2BwBaits.RemoveAt(0);
                break;
            case 35567u when EwExHas("DutysEdge"):
                if (Actors.GetValueOrDefault(target) is { } deTarget)
                    dtEx2DutysEdgeBaits.Add(new(caster, deTarget, DtEx2DutysEdgeRect, Now.AddSeconds(5.3d)));
                break;
            case 38055u when EwExHas("DutysEdge"):
                if (++dtEx2DutysEdgeCastCounter >= 4 && dtEx2DutysEdgeBaits.Count != 0)
                {
                    dtEx2DutysEdgeBaits.RemoveAt(0);
                    dtEx2DutysEdgeCastCounter -= 4;
                    ++dtEx2DutysEdgeCasts;
                }
                break;
            case 37782u when EwExHas("BurningChains"):
                ++dtEx2ChainCasts;
                break;
        }
    }

    private IEnumerable<(Vector3 Origin, DateTime Activation)> DtEx2ActiveChasmPlayerCells(BozjaActor? viewer)
    {
        if (!dtEx2ChasmPlayerActive) yield break;
        var platformOffset = 2f * (Center - DawntrailExtremeCatalog.DtExCenter);
        var (lx, lz) = EwExDir(-DtEx2Deg135);
        var (zx, zz) = EwExDir(DtEx2Deg135);
        foreach (var t in dtEx2ChasmTargets)
        {
            if (viewer != null && ReferenceEquals(t, viewer)) continue;
            var ox = t.Actor.Position.X - DawntrailExtremeCatalog.DtExCenter.X;
            var oz = t.Actor.Position.Z - DawntrailExtremeCatalog.DtExCenter.Z;
            var px = lx * ox + lz * oz;
            var pz = zx * ox + zz * oz;
            if (MathF.Abs(px) >= 15f || MathF.Abs(pz) >= 15f)
            {
                ox -= platformOffset.X;
                oz -= platformOffset.Z;
                px = lx * ox + lz * oz;
                pz = zx * ox + zz * oz;
            }
            var cx = -7.5f + (px < -5f ? 0 : px < 0f ? 1 : px < 5f ? 2 : 3) * 5f;
            var cz = -7.5f + (pz < -5f ? 0 : pz < 0f ? 1 : pz < 5f ? 2 : 3) * 5f;
            var cellCenter = DawntrailExtremeCatalog.DtExCenter
                + new Vector3(lx * cx, 0f, lz * cx)
                + new Vector3(zx * cz, 0f, zz * cz);
            yield return (cellCenter, dtEx2ChasmActivation);
            if (platformOffset != default)
                yield return (cellCenter + platformOffset, dtEx2ChasmActivation);
        }
    }

    private int DtEx2TriumphNextOrder() => dtEx2TriumphCasts switch
    {
        < 8 => 0,
        < 16 => 1,
        < 32 => 2,
        < 48 => 3,
        < 56 => 4,
        < 64 => 5,
        _ => 6
    };

    private IEnumerable<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation)> DtEx2ActiveTriumphAoes()
    {
        var nextOrder = DtEx2TriumphNextOrder();
        for (var i = 0; i < dtEx2TriumphLines.Count; ++i)
        {
            var order = i >= 2 ? nextOrder - 2 : nextOrder;
            if (order is >= 0 and < 4)
            {
                var line = dtEx2TriumphLines[i];
                var lc = Center + (-15f + 10f * order) * line.Direction;
                // OrthoL of (X, 0, Z) is (Z, 0, -X).
                var ortho = new Vector3(line.Direction.Z, 0f, -line.Direction.X);
                for (var j = -15; j <= 15; j += 10)
                    yield return (line.Shape, SbExQuantized(lc + j * ortho), dtEx2TriumphNextActivation);
            }
        }
    }

    private IEnumerable<BozjaActor> DtEx2BitingWinds()
    {
        foreach (var a in Actors.Values.OrderBy(x => x.BirthOrder))
            if (!a.Destroyed && a.Actor.Oid == 0x42BEu)
                yield return a;
    }

    private IEnumerable<(Vector3 Origin, float Rotation, DateTime Activation)> DtEx2ForgedKnockbackSources()
    {
        foreach (var aoe in dtEx2ForgedKbAoes)
        {
            yield return (aoe.Origin, aoe.Rotation + DtEx2Deg90, aoe.Activation);
            yield return (aoe.Origin, aoe.Rotation - DtEx2Deg90, aoe.Activation);
        }
    }

    private IEnumerable<(Vector3 Origin, DateTime Activation)> DtEx2DrumKnockbackSources(BozjaActor viewer)
    {
        foreach (var s in dtEx2DrumStacks)
            if (ReferenceEquals(s.Target, viewer))
                yield break;
        foreach (var s in dtEx2DrumStacks)
            if (SbExInCircle(viewer.Actor.Position, s.Target.Actor.Position, s.Radius))
                yield return (s.Target.Actor.Position, s.Activation);
    }

    private IEnumerable<BozjaAoe> DtEx2Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (Primary == null) yield break;
        switch (rule.Component)
        {
            case "DawnOfAnAgeArenaChange":
                if (dtEx2DawnArenaChange.HasAoe)
                    yield return new(EwExMakeCast(rule, Primary, DtEx2TransitionShape, Center, 0f, dtEx2DawnArenaChange.Activation), false);
                yield break;
            case "ForwardBackwardHalf":
                foreach (var a in dtEx2ForwardBackwardAoes)
                    yield return new(EwExMakeCast(rule, Primary, a.Shape, a.Origin, a.Rotation, a.Activation), false);
                yield break;
            case "HalfFull":
                foreach (var a in dtEx2HalfFullAoes)
                    yield return new(EwExMakeCast(rule, Primary, DtEx2HalfSide, a.Origin, a.Rotation, a.Activation), false);
                yield break;
            case "RegicidalRage":
                foreach (var t in dtEx2RegicidalTethers)
                    if (viewer == null || !ReferenceEquals(t.Player, viewer))
                        yield return new(EwExMakeCast(rule, t.Enemy, DtEx2RegicidalCircle, t.Player.Actor.Position with { Y = 0f }, 0f, dtEx2RegicidalActivation), false);
                yield break;
            case "ChasmOfVollokFangSmall":
                foreach (var a in dtEx2ChasmSmallAoes)
                    yield return new(EwExMakeCast(rule, Primary, DtEx2FangSmallRect, a.Origin, a.Rotation, a.Activation), false);
                yield break;
            case "ChasmOfVollokFangLarge":
                foreach (var a in dtEx2ChasmLargeAoes)
                    yield return new(EwExMakeCast(rule, Primary, DtEx2FangLargeRect, a.Origin, a.Rotation, a.Activation), false);
                yield break;
            case "ChasmOfVollokPlayer":
                foreach (var (cellCenter, act) in DtEx2ActiveChasmPlayerCells(viewer))
                    yield return new(EwExMakeCast(rule, Primary, DtEx2CellRect, cellCenter, DtEx2Deg45, act), false);
                yield break;
            case "ForgedTrack":
                foreach (var a in dtEx2ForgedNarrow)
                    yield return new(EwExMakeCast(rule, Primary, DtEx2ForgedNarrow, a.Origin, a.Rotation, a.Activation), false);
                foreach (var a in dtEx2ForgedWide)
                    yield return new(EwExMakeCast(rule, Primary, DtEx2ForgedWide, a.Origin, a.Rotation, a.Activation), false);
                foreach (var a in dtEx2ForgedKbAoes)
                    yield return new(EwExMakeCast(rule, Primary, DtEx2ForgedNarrow, a.Origin, a.Rotation, a.Activation), false);
                yield break;
            case "DrumOfVollok":
                foreach (var s in dtEx2DrumStacks)
                    if (viewer == null || !ReferenceEquals(s.Target, viewer))
                        yield return new(EwExMakeCast(rule, s.Target, DtEx2DrumCircle, s.Target.Actor.Position with { Y = 0f }, 0f, s.Activation), false, SafeColor: true);
                yield break;
            case "ProjectionOfTriumph":
                foreach (var a in DtEx2ActiveTriumphAoes())
                    yield return new(EwExMakeCast(rule, Primary, a.Shape, a.Origin, 0f, a.Activation), false);
                yield break;
            case "BitterWhirlwind":
                foreach (var a in EwExBaitVisible(viewer, rule, dtEx2BwBaits, true)) yield return a;
                yield break;
            case "DutysEdge":
                foreach (var b in dtEx2DutysEdgeBaits)
                {
                    if (b.Source.Actor.Dead) continue;
                    var safe = viewer != null && (b.ForbiddenMask & (1UL << SbExSlot(viewer))) == 0;
                    yield return new(EwExMakeCast(rule, b.Source, b.Shape, EwExBaitOrigin(b, false), EwExBaitRotation(b), b.Activation), false, SafeColor: safe);
                }
                yield break;
        }
    }

    private IEnumerable<BozjaHint> DtEx2Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "RegicidalRage":
                if (dtEx2RegicidalPlayers == 0) yield break;
                if (EwExTank(viewer))
                {
                    if (slot < 0 || (dtEx2RegicidalPlayers & (1UL << slot)) == 0)
                    {
                        yield return new("Grab the tether!", true);
                        yield break;
                    }
                    foreach (var (_, p) in SbExLivingParty())
                    {
                        if (ReferenceEquals(p, viewer)) continue;
                        if (dtEx2RegicidalTethers.Any(t => !ReferenceEquals(t.Player, viewer)
                            && SbExInCircle(p.Actor.Position, p.Actor.Position, 8f)))
                        {
                            yield return new("GTFO from raid!", true);
                            yield break;
                        }
                    }
                }
                else
                {
                    if (slot >= 0 && (dtEx2RegicidalPlayers & (1UL << slot)) != 0)
                        yield return new("Hit by tankbuster", true);
                    if (slot >= 0 && (dtEx2RegicidalInAnyAoe & (1UL << slot)) != 0)
                        yield return new("GTFO from tankbuster!", true);
                }
                yield break;
            case "ChasmOfVollokPlayer":
                foreach (var (cellCenter, _) in DtEx2ActiveChasmPlayerCells(viewer))
                {
                    var (sin, cos) = EwExDir(DtEx2Deg45);
                    if (SbExRectCheck(viewer.Actor.Position, cellCenter, sin, cos, 2.5f, 2.5f, 2.5f))
                    {
                        yield return new("GTFO from occupied cell!", true);
                        yield break;
                    }
                }
                yield break;
            case "ForgedTrackKnockback":
                foreach (var (_, to) in DtEx2Movements(viewer, rule))
                    if (!Arena.Contains(to, 0f))
                    {
                        yield return new("About to be knocked into danger!", true);
                        yield break;
                    }
                yield break;
            case "DrumOfVollok":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx2DrumStacks, [])) yield return h;
                yield break;
            case "DrumOfVollokKnockback":
            case "AeroIII":
                foreach (var (_, to) in DtEx2Movements(viewer, rule))
                    if (!Arena.Contains(to, 0f))
                    {
                        yield return new("About to be knocked into danger!", true);
                        yield break;
                    }
                yield break;
            case "BitterWhirlwind":
                if (dtEx2BwSource != null && dtEx2BwSource.Actor.TargetId == dtEx2BwPrevTarget && EwExTank(viewer))
                    yield return new(dtEx2BwPrevTarget != viewer.Actor.Id ? "Provoke!" : "Pass aggro!", true);
                foreach (var h in EwExBaitHints(viewer, dtEx2BwBaits, true, 0UL)) yield return h;
                yield break;
            case "DutysEdge":
            {
                var active = dtEx2DutysEdgeBaits.Where(b => !b.Source.Actor.Dead).ToArray();
                if (active.Length == 0 || slot < 0) yield break;
                var isTarget = false;
                var isInShape = false;
                var isInWrong = false;
                var allForbidden = true;
                foreach (var b in active)
                {
                    if ((b.ForbiddenMask & (1UL << slot)) == 0) allForbidden = false;
                    if (ReferenceEquals(b.Target, viewer)) { isTarget = true; continue; }
                    if (EwExBaitContains(b, viewer.Actor.Position, false))
                    {
                        isInShape = true;
                        if ((b.ForbiddenMask & (1UL << slot)) != 0) isInWrong = true;
                    }
                }
                var overlapping = isTarget && active.Any(b => !ReferenceEquals(b.Target, viewer) && EwExBaitContains(b, viewer.Actor.Position, false));
                if (isInWrong || allForbidden)
                {
                    yield return new("GTFO from stack!", isInWrong);
                    yield break;
                }
                yield return new("Stack!", !isTarget && !isInShape);
                if (overlapping)
                    yield return new("GTFO from other stacks!", true);
                yield break;
            }
            case "BurningChains":
                if (slot is >= 0 and < 64 && dtEx2ChainPartners[slot] != null)
                    yield return new("Break the chains!", true);
                yield break;
        }
    }

    private IEnumerable<string> DtEx2GlobalHints(BozjaRule rule) => [];

    private IEnumerable<BozjaZone> DtEx2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "DawnOfAnAgeArenaChange":
                if (dtEx2DawnArenaChange.HasAoe)
                    yield return new("dtex2/dawn", rule.Component, dtEx2DawnArenaChange.Activation, DtEx2TransitionShape, Center, 0f);
                yield break;
            case "ForwardBackwardHalf":
                for (var i = 0; i < dtEx2ForwardBackwardAoes.Count; ++i)
                    yield return new($"dtex2/fbhalf/{i}", rule.Component, dtEx2ForwardBackwardAoes[i].Activation, dtEx2ForwardBackwardAoes[i].Shape, dtEx2ForwardBackwardAoes[i].Origin, dtEx2ForwardBackwardAoes[i].Rotation);
                yield break;
            case "HalfFull":
                for (var i = 0; i < dtEx2HalfFullAoes.Count; ++i)
                    yield return new($"dtex2/halffull/{i}", rule.Component, dtEx2HalfFullAoes[i].Activation, DtEx2HalfSide, dtEx2HalfFullAoes[i].Origin, dtEx2HalfFullAoes[i].Rotation);
                yield break;
            case "RegicidalRage":
                if (dtEx2RegicidalPlayers == 0) yield break;
                for (var i = 0; i < dtEx2RegicidalTethers.Count; ++i)
                {
                    var t = dtEx2RegicidalTethers[i];
                    if (!ReferenceEquals(t.Player, viewer))
                        yield return new($"dtex2/regicidal/{i}", rule.Component, dtEx2RegicidalActivation, DtEx2RegicidalCircle, t.Player.Actor.Position with { Y = 0f }, 0f);
                    else if (EwExTank(t.Player))
                    {
                        foreach (var (_, p) in SbExLivingParty())
                            if (!ReferenceEquals(p, t.Player))
                                yield return new($"dtex2/regicidal/self/{p.BirthOrder}", rule.Component, dtEx2RegicidalActivation, DtEx2RegicidalCircle, p.Actor.Position with { Y = 0f }, 0f);
                    }
                }
                yield break;
            case "ChasmOfVollokFangSmall":
                for (var i = 0; i < dtEx2ChasmSmallAoes.Count; ++i)
                    yield return new($"dtex2/chasmS/{i}", rule.Component, dtEx2ChasmSmallAoes[i].Activation, DtEx2FangSmallRect, dtEx2ChasmSmallAoes[i].Origin, dtEx2ChasmSmallAoes[i].Rotation);
                yield break;
            case "ChasmOfVollokFangLarge":
                for (var i = 0; i < dtEx2ChasmLargeAoes.Count; ++i)
                    yield return new($"dtex2/chasmL/{i}", rule.Component, dtEx2ChasmLargeAoes[i].Activation, DtEx2FangLargeRect, dtEx2ChasmLargeAoes[i].Origin, dtEx2ChasmLargeAoes[i].Rotation);
                yield break;
            case "ChasmOfVollokPlayer":
            {
                var i = 0;
                foreach (var (cellCenter, act) in DtEx2ActiveChasmPlayerCells(viewer))
                    yield return new($"dtex2/chasmP/{i++}", rule.Component, act, DtEx2CellRect, cellCenter, DtEx2Deg45);
                yield break;
            }
            case "ForgedTrack":
                for (var i = 0; i < dtEx2ForgedNarrow.Count; ++i)
                    yield return new($"dtex2/forgedN/{i}", rule.Component, dtEx2ForgedNarrow[i].Activation, DtEx2ForgedNarrow, dtEx2ForgedNarrow[i].Origin, dtEx2ForgedNarrow[i].Rotation);
                for (var i = 0; i < dtEx2ForgedWide.Count; ++i)
                    yield return new($"dtex2/forgedW/{i}", rule.Component, dtEx2ForgedWide[i].Activation, DtEx2ForgedWide, dtEx2ForgedWide[i].Origin, dtEx2ForgedWide[i].Rotation);
                for (var i = 0; i < dtEx2ForgedKbAoes.Count; ++i)
                    yield return new($"dtex2/forgedK/{i}", rule.Component, dtEx2ForgedKbAoes[i].Activation, DtEx2ForgedNarrow, dtEx2ForgedKbAoes[i].Origin, dtEx2ForgedKbAoes[i].Rotation);
                yield break;
            case "DrumOfVollok":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dtEx2DrumStacks, [])) yield return z;
                yield break;
            case "ProjectionOfTriumph":
            {
                var i = 0;
                foreach (var a in DtEx2ActiveTriumphAoes())
                    yield return new($"dtex2/triumph/{i++}", rule.Component, a.Activation, a.Shape, a.Origin, 0f);
                yield break;
            }
            case "BitterWhirlwind":
                foreach (var z in EwExBaitNavigation(viewer, rule, dtEx2BwBaits, true)) yield return z;
                yield break;
            case "DutysEdge":
            {
                var active = dtEx2DutysEdgeBaits.Where(b => !b.Source.Actor.Dead).ToArray();
                if (active.Length == 0 || slot < 0) yield break;
                var isTarget = active.Any(b => ReferenceEquals(b.Target, viewer));
                var inverted = new List<ISbExDistanceTemplate>();
                for (var i = 0; i < active.Length; ++i)
                {
                    var b = active[i];
                    var origin = EwExBaitOrigin(b, false);
                    var rot = EwExBaitRotation(b);
                    if (!ReferenceEquals(b.Target, viewer) && !isTarget)
                    {
                        if ((b.ForbiddenMask & (1UL << slot)) == 0)
                        {
                            var (sin, cos) = EwExDir(rot);
                            inverted.Add(new EwExInvertedRectSdfTemplate(origin, sin, cos, 100f, 0f, 4f));
                        }
                        else
                        {
                            yield return new($"dtex2/dutys/{i}", rule.Component, b.Activation, b.Shape, origin, rot);
                        }
                    }
                    else if (!ReferenceEquals(b.Target, viewer) && isTarget)
                    {
                        yield return new($"dtex2/dutys/overlap/{i}", rule.Component, b.Activation, RayRectangleTemplate.Symmetric(16f, 100f), origin, rot);
                    }
                    else
                    {
                        var buddyShapes = new List<ISbExDistanceTemplate>();
                        foreach (var (ps, a) in SbExLivingParty())
                        {
                            if (ReferenceEquals(a, b.Target) || (b.ForbiddenMask & (1UL << ps)) != 0) continue;
                            if (active.Any(x => ReferenceEquals(x.Target, a))) continue;
                            buddyShapes.Add(new SbExInvertedCircleSdfTemplate(a.Actor.Position with { Y = 0f }, 2f));
                        }
                        if (buddyShapes.Count > 0)
                            yield return new($"dtex2/dutys/self/{i}", rule.Component, b.Activation, new EwExIntersectionSdfTemplate([.. buddyShapes]), origin, 0f);
                    }
                }
                if (inverted.Count > 1)
                    yield return new("dtex2/dutys/join", rule.Component, active[0].Activation, new EwExOutsideOfUnionSdfTemplate([.. inverted]), Center, 0f);
                else if (inverted.Count == 1)
                    yield return new("dtex2/dutys/join", rule.Component, active[0].Activation, (GeometryTemplate)inverted[0], Center, 0f);
                yield break;
            }
            case "BurningChains":
                if (slot is >= 0 and < 64 && dtEx2ChainPartners[slot] is { } partner)
                {
                    var dist = MathF.Sqrt(DistanceSquared(partner.Actor.Position, viewer.Actor.Position));
                    yield return new("dtex2/chains", rule.Component, Now.AddSeconds(10d), new CircleTemplate(dist + 1f), partner.Actor.Position with { Y = 0f }, 0f);
                }
                yield break;
        }
    }

    private IEnumerable<BozjaDamage> DtEx2Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DrumOfVollok":
                foreach (var d in EwExUniformStackSpreadDamage(dtEx2DrumStacks, [])) yield return d;
                yield break;
            case "BitterWhirlwind":
                foreach (var d in EwExBaitDamage(dtEx2BwBaits, true, "Tankbuster")) yield return d;
                yield break;
            case "DutysEdge":
            {
                var active = dtEx2DutysEdgeBaits.Where(b => !b.Source.Actor.Dead).ToArray();
                if (active.Length == 0) yield break;
                var firstAct = DateTime.MaxValue;
                ulong mask = 0;
                foreach (var b in active)
                {
                    mask |= ~b.ForbiddenMask;
                    if (b.Activation < firstAct) firstAct = b.Activation;
                }
                if (mask != 0) yield return new(mask, firstAct, "Shared");
                yield break;
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> DtEx2Movements(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ForgedTrackKnockback":
            {
                var from = viewer.Actor.Position;
                foreach (var (origin, dirRad, act) in DtEx2ForgedKnockbackSources())
                {
                    if (EwExIsKnockbackImmune(viewer, act)) continue;
                    var (sin, cos) = EwExDir(dirRad);
                    if (!SbExRectCheck(from, origin, sin, cos, 20f, 0f, 10f)) continue;
                    var to = from + new Vector3(7f * sin, 0f, 7f * cos);
                    yield return (from, to);
                    from = to;
                }
                yield break;
            }
            case "DrumOfVollokKnockback":
            {
                var from = viewer.Actor.Position;
                foreach (var (origin, _) in DtEx2DrumKnockbackSources(viewer))
                {
                    var dx = from.X - origin.X;
                    var dz = from.Z - origin.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    if (len == 0f) continue;
                    var to = from + new Vector3(25f * (dx / len), 0f, 25f * (dz / len));
                    yield return (from, to);
                    from = to;
                }
                yield break;
            }
            case "AeroIII":
            {
                var from = viewer.Actor.Position;
                foreach (var vz in DtEx2BitingWinds())
                {
                    var origin = vz.Actor.Position;
                    if (!SbExInCircle(from, origin, 4f)) continue;
                    var dx = from.X - origin.X;
                    var dz = from.Z - origin.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    if (len == 0f) continue;
                    var to = from + new Vector3(25f * (dx / len), 0f, 25f * (dz / len));
                    yield return (from, to);
                    from = to;
                }
                yield break;
            }
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> DtEx2ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (Primary == null) yield break;
        switch (rule.Component)
        {
            case "RegicidalRage":
                foreach (var t in dtEx2RegicidalTethers)
                    if (ReferenceEquals(t.Player, viewer))
                        yield return (EwExMakeCast(rule, t.Enemy, DtEx2RegicidalCircle, viewer.Actor.Position with { Y = 0f }, 0f, dtEx2RegicidalActivation), false);
                yield break;
            case "DrumOfVollok":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dtEx2DrumStacks, [])) yield return o;
                yield break;
            case "AeroIII":
                foreach (var vz in DtEx2BitingWinds())
                    yield return (EwExMakeCast(rule, vz, DtEx2AeroCircle, vz.Actor.Position with { Y = 0f }, 0f, default), false);
                yield break;
            case "ProjectionOfTurmoil":
                foreach (var (s, a) in EwExAllSlots())
                    if ((dtEx2TurmoilTargets & (1UL << s)) != 0)
                        yield return (EwExMakeCast(rule, a, DtEx2TurmoilCircle, a.Actor.Position with { Y = 0f }, 0f, default), true);
                yield break;
            case "BitterWhirlwind":
                foreach (var o in EwExBaitOutlines(viewer, rule, dtEx2BwBaits, true)) yield return o;
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> DtEx2ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "RegicidalRage":
                foreach (var t in dtEx2RegicidalTethers)
                    yield return (t.Enemy.Actor.Position, t.Player.Actor.Position, EwExTank(t.Player));
                yield break;
            case "ProjectionOfTurmoil":
                foreach (var l in Actors.Values.OrderBy(a => a.BirthOrder))
                {
                    if (l.Destroyed || l.Actor.Oid != 0x42BDu) continue;
                    var dx = 28.28427f - MathF.Abs(l.Actor.Position.Z - Center.Z);
                    var off = new Vector3(dx, 0f, 0f);
                    yield return (l.Actor.Position - off, l.Actor.Position + off, false);
                }
                yield break;
            case "BurningChains":
                if (slot is >= 0 and < 64 && dtEx2ChainPartners[slot] is { } partner)
                    yield return (viewer.Actor.Position, partner.Actor.Position, false);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DtEx2ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "RegicidalRage":
                foreach (var (ps, p) in SbExLivingParty())
                {
                    if ((dtEx2RegicidalPlayers & (1UL << ps)) != 0)
                        yield return (p, true, null);
                    else if (EwExTank(viewer) && (dtEx2RegicidalInAnyAoe & (1UL << ps)) != 0)
                        yield return (p, false, null);
                }
                yield break;
            case "DrumOfVollok":
                foreach (var s in dtEx2DrumStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead)
                        yield return (s.Target, false, null);
                yield break;
            case "ProjectionOfTurmoil":
                foreach (var (ps, p) in EwExAllSlots())
                    if ((dtEx2TurmoilTargets & (1UL << ps)) != 0)
                        yield return (p, false, null);
                yield break;
            case "BitterWhirlwind":
                foreach (var p in EwExBaitImportantPlayers(dtEx2BwBaits)) yield return p;
                yield break;
            case "BurningChains":
                if (slot is >= 0 and < 64 && dtEx2ChainPartners[slot] is { } partner)
                    yield return (partner, true, null);
                yield break;
        }
    }
}
