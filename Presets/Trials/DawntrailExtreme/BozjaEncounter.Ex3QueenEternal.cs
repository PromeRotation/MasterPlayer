using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate DtEx3AetherCone = new FanTemplate(100f, 70f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx3DivideRect = RayRectangleTemplate.Symmetric(5f, 60f);
    private static readonly GeometryTemplate DtEx3LegitimateRect = RayRectangleTemplate.Symmetric(80f, 20f);
    private static readonly GeometryTemplate DtEx3TwisterCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate DtEx3AeroCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate DtEx3GravityRayCone = new FanTemplate(50f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx3CoronationRect = RayRectangleTemplate.Symmetric(12f, 100f);
    private static readonly GeometryTemplate DtEx3AtomicCircle = new CircleTemplate(16f);
    private static readonly GeometryTemplate DtEx3HeelCircle = new CircleTemplate(1.5f);
    private static readonly GeometryTemplate DtEx3BridgeRect = new RectangleTemplate(6f, 4f);
    private static readonly GeometryTemplate DtEx3RushRect = RayRectangleTemplate.Symmetric(4f, 80f);
    private static readonly GeometryTemplate DtEx3RushCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate DtEx3RushSafeCircle = new CircleTemplate(1f);
    private static readonly GeometryTemplate DtEx3IceDartCircle = new CircleTemplate(16f);
    private static readonly GeometryTemplate DtEx3RadicalCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate DtEx3DistortionCircle = new CircleTemplate(6f);

    private static Vector2[] DtEx3RectContour(float cx, float cz, float halfW, float halfH, float rotRad = 0f)
    {
        var (sin, cos) = MathF.SinCos(rotRad);
        var fx = sin * halfH;
        var fz = cos * halfH;
        var rx = -cos * halfW;
        var rz = sin * halfW;
        return
        [
            new(cx - rx - fx, cz - rz - fz),
            new(cx + rx - fx, cz + rz - fz),
            new(cx + rx + fx, cz + rz + fz),
            new(cx - rx + fx, cz - rz + fz),
        ];
    }

    private static (IGeometryShape Shape, Vector3 Center, float SampleRadius, ClipperPolygon Poly) DtEx3BuildBounds(
        IEnumerable<IReadOnlyList<Vector2>> unions,
        IEnumerable<IReadOnlyList<Vector2>>? diffs = null)
    {
        var poly = ClipperPolygon.Difference(unions, diffs ?? [], out var center, out _, out _, out var radius);
        return (poly.ToArenaGeometry(center), center, radius, poly);
    }

    private static readonly IGeometryShape DtEx3NormalArena = new RectangleGeometry(DawntrailExtremeCatalog.DtExCenter, 0f, 40f, 40f);
    private static readonly IGeometryShape DtEx3HalfArena = new RectangleGeometry(new(100f, 0f, 110f), 0f, 40f, 20f);
    private static readonly Vector3 DtEx3HalfCenter = new(100f, 0f, 110f);
    private static readonly Vector3 DtEx3EarthMidpoint = new(100f, 0f, 94f);

    private static readonly Vector2[][] DtEx3WindUnions =
    [
        DtEx3RectContour(100f, 82.5f, 12.5f, 2.5f),
        DtEx3RectContour(100f, 102.5f, 12.5f, 2.5f),
        DtEx3RectContour(100f, 92.5f, 2.5f, 15f, 45f * MathConstants.DegToRad),
        DtEx3RectContour(100f, 92.5f, 2.5f, 15f, 135f * MathConstants.DegToRad),
    ];

    private static readonly Vector2[][] DtEx3EarthUnions =
    [
        DtEx3RectContour(108f, 94f, 4f, 8f),
        DtEx3RectContour(92f, 94f, 4f, 8f),
    ];

    private static readonly Vector2[][] DtEx3IceBaseUnions =
    [
        DtEx3RectContour(112f, 95f, 4f, 15f),
        DtEx3RectContour(88f, 95f, 4f, 15f),
        DtEx3RectContour(100f, 100f, 2f, 10f),
    ];

    private static readonly Vector2[][] DtEx3IceAllUnions =
    [
        DtEx3RectContour(112f, 95f, 4f, 15f),
        DtEx3RectContour(88f, 95f, 4f, 15f),
        DtEx3RectContour(100f, 100f, 2f, 10f),
        DtEx3RectContour(100f, 96f, 8f, 2f),
        DtEx3RectContour(100f, 104f, 8f, 2f),
    ];

    private static readonly Vector2[][] DtEx3DefaultSquare = [DtEx3RectContour(100f, 100f, 20f, 20f)];

    private static readonly (IGeometryShape Shape, Vector3 Center, float SampleRadius, ClipperPolygon Poly) DtEx3WindBounds =
        DtEx3BuildBounds(DtEx3WindUnions);

    private static readonly (IGeometryShape Shape, Vector3 Center, float SampleRadius, ClipperPolygon Poly) DtEx3EarthBounds =
        DtEx3BuildBounds(DtEx3EarthUnions);

    private static readonly (IGeometryShape Shape, Vector3 Center, float SampleRadius, ClipperPolygon Poly) DtEx3InitialIceBounds =
        DtEx3BuildBounds(DtEx3IceAllUnions,
        [
            DtEx3RectContour(95f, 96f, 3f, 2f),
            DtEx3RectContour(95f, 104f, 3f, 2f),
            DtEx3RectContour(105f, 96f, 3f, 2f),
            DtEx3RectContour(95f, 104f, 3f, 2f),
        ]);

    private static Vector2[] DtEx3RelCrossContour(Vector3 center, Vector3 origin, float length, float halfWidth, float rotRad)
    {
        var (s, c) = ((float, float))Math.SinCos(rotRad);
        var dx = new Vector2(s, c);
        var dy = new Vector2(c, -s);
        var dx1 = dx * length;
        var dx2 = dx * halfWidth;
        var dy1 = dy * length;
        var dy2 = dy * halfWidth;
        var off = new Vector2(center.X - origin.X, center.Z - origin.Z);
        return
        [
            dx1 + dy2 + off, dx2 + dy2 + off, dx2 + dy1 + off, -dx2 + dy1 + off,
            -dx2 + dy2 + off, -dx1 + dy2 + off, -dx1 - dy2 + off, -dx2 - dy2 + off,
            -dx2 - dy1 + off, dx2 - dy1 + off, dx2 - dy2 + off, dx1 - dy2 + off,
        ];
    }

    private static (GeometryTemplate Template, Vector3 Center) BuildDtEx3RadicalAoe(Vector2[][] relPlatforms)
    {
        var c = DawntrailExtremeCatalog.DtExCenter;
        Vector2[][] relSquare = [JeunoClipperHelper.RelRotatedSquareContour(c, c, 20f, 0f)];
        var poly = JeunoClipperHelper.BuildFromRelative(relSquare, relPlatforms);
        return (new JeunoClipperPolygonTemplate(poly, c), c);
    }

    private static readonly (GeometryTemplate Template, Vector3 Center) DtEx3RadicalWindAoe = BuildDtEx3RadicalAoe(
    [
        JeunoClipperHelper.RelRotatedRectContour(new(100f, 0f, 82.5f), DawntrailExtremeCatalog.DtExCenter, 12.5f, 2.5f, 0f),
        JeunoClipperHelper.RelRotatedRectContour(new(100f, 0f, 102.5f), DawntrailExtremeCatalog.DtExCenter, 12.5f, 2.5f, 0f),
        DtEx3RelCrossContour(new(100f, 0f, 92.5f), DawntrailExtremeCatalog.DtExCenter, 15f, 2.5f, 45f * MathConstants.DegToRad),
    ]);

    private static readonly (GeometryTemplate Template, Vector3 Center) DtEx3RadicalEarthAoe = BuildDtEx3RadicalAoe(
    [
        JeunoClipperHelper.RelRotatedRectContour(new(108f, 0f, 94f), DawntrailExtremeCatalog.DtExCenter, 4f, 8f, 0f),
        JeunoClipperHelper.RelRotatedRectContour(new(92f, 0f, 94f), DawntrailExtremeCatalog.DtExCenter, 4f, 8f, 0f),
    ]);

    private static readonly (GeometryTemplate Template, Vector3 Center) DtEx3RadicalIceAoe = BuildDtEx3RadicalAoe(
    [
        JeunoClipperHelper.RelRotatedRectContour(new(112f, 0f, 95f), DawntrailExtremeCatalog.DtExCenter, 4f, 15f, 0f),
        JeunoClipperHelper.RelRotatedRectContour(new(88f, 0f, 95f), DawntrailExtremeCatalog.DtExCenter, 4f, 15f, 0f),
        JeunoClipperHelper.RelRotatedRectContour(DawntrailExtremeCatalog.DtExCenter, DawntrailExtremeCatalog.DtExCenter, 2f, 10f, 0f),
        JeunoClipperHelper.RelRotatedRectContour(new(100f, 0f, 96f), DawntrailExtremeCatalog.DtExCenter, 8f, 2f, 0f),
        JeunoClipperHelper.RelRotatedRectContour(new(100f, 0f, 104f), DawntrailExtremeCatalog.DtExCenter, 8f, 2f, 0f),
    ]);

    private float dtEx3SampleRadius;
    private bool dtEx3FirstEarthArena = true;
    private BozjaActor? dtEx3BossP2;
    private readonly List<(float Cx, float Cz)> dtEx3DestroyedBridges = [];

    private (Vector3 Origin, float Rotation, DateTime Activation)? dtEx3AetherAoe;
    private int dtEx3AetherCasts;
    private BozjaActor? dtEx3RetributeSource;
    private readonly int[] dtEx3RetributeRoles = new int[64];
    private int dtEx3RetributeCasts;

    private BozjaActor? dtEx3PowSource;
    private ulong dtEx3PowPrevTarget;
    private int dtEx3PowCasts;

    private readonly List<EwExBait> dtEx3DivideBaits = [];
    private int dtEx3DivideBaitCasts;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> dtEx3DivideAoes = [];
    private int dtEx3DivideAoeCasts;

    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, bool Danger)> dtEx3LegitimateAoes = [];
    private int dtEx3LegitimateCasts;

    private readonly List<EwExStackEntry> dtEx3AeroStacks = [];
    private int dtEx3AeroFinishedStacks;
    private readonly BozjaActor?[] dtEx3LinkPartners = new BozjaActor?[64];
    private readonly float[] dtEx3WindKbDirections = new float[64];
    private DateTime dtEx3WindKbActivation;
    private int dtEx3WindKbCasts;

    private ulong dtEx3EarthFlying;
    private readonly List<SbExTower> dtEx3EarthTowers = [];
    private int dtEx3EarthTowerCasts;
    private readonly List<EwExBait> dtEx3GravityPillarBaits = [];
    private int dtEx3GravityPillarCasts;
    private readonly List<EwExBait> dtEx3GravityRayBaits = [];
    private int dtEx3GravityRayCasts;

    private ulong dtEx3MeteorActive;
    private ulong dtEx3MeteorAbove;
    private int dtEx3MeteorPlaced;
    private int dtEx3MeteorCasts;

    private bool dtEx3WeightyActive;
    private readonly List<BozjaActor> dtEx3WeightyBoulders = [];
    private int dtEx3WeightyCasts;

    private readonly List<(BozjaActor Source, BozjaActor? Left, BozjaActor? Right)> dtEx3CoronationGroups = [];
    private DateTime dtEx3CoronationActivation;
    private int dtEx3CoronationCasts;
    private readonly List<EwExSpreadEntry> dtEx3AtomicSpreads = [];
    private int dtEx3AtomicFinishedSpreads;

    private readonly List<EwExStackEntry> dtEx3AbsStacks = [];
    private readonly List<EwExSpreadEntry> dtEx3AbsSpreads = [];
    private int dtEx3AbsCasts;
    private bool dtEx3HeelActive;
    private DateTime dtEx3HeelActivation;
    private int dtEx3HeelCasts;
    private readonly List<(ulong ActorId, Vector3 Origin, float Rotation, DateTime Activation)> dtEx3AbsKbs = [];
    private int dtEx3AbsKbCasts;

    private readonly List<(Vector3 Origin, DateTime Activation)> dtEx3UnsafeBridges = [];
    private readonly DateTime[] dtEx3LawsOfIceActivation = new DateTime[64];
    private int dtEx3LawsOfIceCasts;
    private readonly List<EwExBait> dtEx3RushBaits = [];
    private ulong dtEx3RushUnstretched;
    private DateTime dtEx3RushActivation;
    private int dtEx3RushCasts;
    private readonly List<EwExBait> dtEx3IceDartBaits = [];
    private ulong dtEx3IceDartForbidden;
    private int dtEx3IceDartCasts;
    private BozjaActor? dtEx3TributeSource;
    private readonly int[] dtEx3TributeRoles = new int[64];
    private int dtEx3TributeCasts;

    private int dtEx3RadicalLeft; // 0=None,1=Wind,2=Earth,3=Ice
    private int dtEx3RadicalRight;
    private int dtEx3RadicalNextRot; // 0=None,1=Left,2=Right
    private (GeometryTemplate Shape, Vector3 Origin, DateTime Activation)? dtEx3RadicalAoe;
    private readonly List<EwExSpreadEntry> dtEx3RadicalSpreads = [];
    private int dtEx3RadicalFinishedSpreads;

    private readonly List<(Vector3 Next, Vector3 Advance, DateTime NextTime, double TimeToNext, int ExplosionsLeft, int MaxShown)> dtEx3Distortions = [];
    private int dtEx3DistortionCasts;

    private readonly List<SbExTower> dtEx3TyrannyTowers = [];
    private readonly List<ulong> dtEx3TyrannyTowerActors = [];
    private int dtEx3TyrannyTowerCasts;

    private BozjaActor? dtEx3BanishmentSource;
    private readonly int[] dtEx3BanishmentRoles = new int[64];
    private int dtEx3BanishmentCasts;

    // Mirrors upstream VirtualShiftIce._destroyedBridges, which lists (95, 104) twice and has no (105, 104).
    private static readonly (float Cx, float Cz)[] DtEx3InitialDestroyedBridges = [(95f, 96f), (95f, 104f), (105f, 96f), (95f, 104f)];

    private void DtEx3ResetArenaPersistent()
    {
        dtEx3SampleRadius = 0f;
        dtEx3FirstEarthArena = true;
        dtEx3BossP2 = null;
        dtEx3DestroyedBridges.Clear();
        dtEx3DestroyedBridges.AddRange(DtEx3InitialDestroyedBridges);
        dtEx3UnsafeBridges.Clear();
    }

    private void ClearDtEx3(bool phaseTransition)
    {
        if (!phaseTransition)
            DtEx3ResetArenaPersistent();
        dtEx3AetherAoe = null;
        dtEx3AetherCasts = 0;
        dtEx3RetributeSource = null;
        Array.Clear(dtEx3RetributeRoles);
        dtEx3RetributeCasts = 0;
        dtEx3PowSource = null;
        dtEx3PowPrevTarget = 0;
        dtEx3PowCasts = 0;
        dtEx3DivideBaits.Clear();
        dtEx3DivideBaitCasts = 0;
        dtEx3DivideAoes.Clear();
        dtEx3DivideAoeCasts = 0;
        dtEx3LegitimateAoes.Clear();
        dtEx3LegitimateCasts = 0;
        dtEx3AeroStacks.Clear();
        dtEx3AeroFinishedStacks = 0;
        Array.Clear(dtEx3LinkPartners);
        Array.Clear(dtEx3WindKbDirections);
        dtEx3WindKbActivation = default;
        dtEx3WindKbCasts = 0;
        dtEx3EarthFlying = 0;
        dtEx3EarthTowers.Clear();
        dtEx3EarthTowerCasts = 0;
        dtEx3GravityPillarBaits.Clear();
        dtEx3GravityPillarCasts = 0;
        dtEx3GravityRayBaits.Clear();
        dtEx3GravityRayCasts = 0;
        dtEx3MeteorActive = 0;
        dtEx3MeteorAbove = 0;
        dtEx3MeteorPlaced = 0;
        dtEx3MeteorCasts = 0;
        dtEx3WeightyActive = false;
        dtEx3WeightyBoulders.Clear();
        dtEx3WeightyCasts = 0;
        dtEx3CoronationGroups.Clear();
        dtEx3CoronationActivation = default;
        dtEx3CoronationCasts = 0;
        dtEx3AtomicSpreads.Clear();
        dtEx3AtomicFinishedSpreads = 0;
        dtEx3AbsStacks.Clear();
        dtEx3AbsSpreads.Clear();
        dtEx3AbsCasts = 0;
        dtEx3HeelActive = false;
        dtEx3HeelActivation = default;
        dtEx3HeelCasts = 0;
        dtEx3AbsKbs.Clear();
        dtEx3AbsKbCasts = 0;
        Array.Clear(dtEx3LawsOfIceActivation);
        dtEx3LawsOfIceCasts = 0;
        dtEx3RushBaits.Clear();
        dtEx3RushUnstretched = 0;
        dtEx3RushActivation = default;
        dtEx3RushCasts = 0;
        dtEx3IceDartBaits.Clear();
        dtEx3IceDartForbidden = 0;
        dtEx3IceDartCasts = 0;
        dtEx3TributeSource = null;
        Array.Clear(dtEx3TributeRoles);
        dtEx3TributeCasts = 0;
        dtEx3RadicalLeft = 0;
        dtEx3RadicalRight = 0;
        dtEx3RadicalNextRot = 0;
        dtEx3RadicalAoe = null;
        dtEx3RadicalSpreads.Clear();
        dtEx3RadicalFinishedSpreads = 0;
        dtEx3Distortions.Clear();
        dtEx3DistortionCasts = 0;
        dtEx3TyrannyTowers.Clear();
        dtEx3TyrannyTowerActors.Clear();
        dtEx3TyrannyTowerCasts = 0;
        dtEx3BanishmentSource = null;
        Array.Clear(dtEx3BanishmentRoles);
        dtEx3BanishmentCasts = 0;
    }

    private void ClearDtEx3Rule(string name)
    {
        switch (name)
        {
            case "ArenaChanges":
                dtEx3DestroyedBridges.Clear();
                dtEx3DestroyedBridges.AddRange(DtEx3InitialDestroyedBridges);
                break;
            case "Aethertithe": dtEx3AetherAoe = null; dtEx3AetherCasts = 0; break;
            case "Retribute": dtEx3RetributeSource = null; Array.Clear(dtEx3RetributeRoles); dtEx3RetributeCasts = 0; break;
            case "ProsecutionOfWar": dtEx3PowSource = null; dtEx3PowPrevTarget = 0; dtEx3PowCasts = 0; break;
            case "DivideAndConquerBait": dtEx3DivideBaits.Clear(); dtEx3DivideBaitCasts = 0; break;
            case "DivideAndConquerAOE": dtEx3DivideAoes.Clear(); dtEx3DivideAoeCasts = 0; break;
            case "LegitimateForce": dtEx3LegitimateAoes.Clear(); dtEx3LegitimateCasts = 0; break;
            case "Aeroquell": dtEx3AeroStacks.Clear(); dtEx3AeroFinishedStacks = 0; break;
            case "MissingLink": Array.Clear(dtEx3LinkPartners); break;
            case "WindOfChange": Array.Clear(dtEx3WindKbDirections); dtEx3WindKbActivation = default; dtEx3WindKbCasts = 0; break;
            case "VirtualShiftEarth": dtEx3EarthFlying = 0; break;
            case "LawsOfEarthBurst1":
            case "LawsOfEarthBurst2":
                dtEx3EarthTowers.Clear();
                dtEx3EarthTowerCasts = 0;
                break;
            case "GravityPillar": dtEx3GravityPillarBaits.Clear(); dtEx3GravityPillarCasts = 0; break;
            case "GravityRay": dtEx3GravityRayBaits.Clear(); dtEx3GravityRayCasts = 0; break;
            case "MeteorImpact": dtEx3MeteorActive = 0; dtEx3MeteorAbove = 0; dtEx3MeteorCasts = 0; break;
            case "WeightyBlow": dtEx3WeightyActive = false; dtEx3WeightyBoulders.Clear(); dtEx3WeightyCasts = 0; break;
            case "Coronation": dtEx3CoronationGroups.Clear(); dtEx3CoronationActivation = default; dtEx3CoronationCasts = 0; break;
            case "AtomicRay": dtEx3AtomicSpreads.Clear(); dtEx3AtomicFinishedSpreads = 0; break;
            case "AbsoluteAuthorityExpansionBoot": dtEx3AbsStacks.Clear(); dtEx3AbsSpreads.Clear(); dtEx3AbsCasts = 0; break;
            case "AbsoluteAuthorityHeel": dtEx3HeelActive = false; dtEx3HeelActivation = default; dtEx3HeelCasts = 0; break;
            case "AbsoluteAuthorityKnockback": dtEx3AbsKbs.Clear(); dtEx3AbsKbCasts = 0; break;
            case "VirtualShiftIce": dtEx3UnsafeBridges.Clear(); break;
            case "LawsOfIce": Array.Clear(dtEx3LawsOfIceActivation); dtEx3LawsOfIceCasts = 0; break;
            case "Rush": dtEx3RushBaits.Clear(); dtEx3RushUnstretched = 0; dtEx3RushActivation = default; dtEx3RushCasts = 0; break;
            case "IceDart": dtEx3IceDartBaits.Clear(); dtEx3IceDartForbidden = 0; dtEx3IceDartCasts = 0; break;
            case "RaisedTribute": dtEx3TributeSource = null; Array.Clear(dtEx3TributeRoles); dtEx3TributeCasts = 0; break;
            case "RadicalShift": dtEx3RadicalLeft = 0; dtEx3RadicalRight = 0; dtEx3RadicalNextRot = 0; dtEx3RadicalAoe = null; break;
            case "RadicalShiftAOE": dtEx3RadicalSpreads.Clear(); dtEx3RadicalFinishedSpreads = 0; break;
            case "DimensionalDistortion": dtEx3Distortions.Clear(); dtEx3DistortionCasts = 0; break;
            case "TyrannysGraspTowers": dtEx3TyrannyTowers.Clear(); dtEx3TyrannyTowerActors.Clear(); dtEx3TyrannyTowerCasts = 0; break;
            case "RoyalBanishment": dtEx3BanishmentSource = null; Array.Clear(dtEx3BanishmentRoles); dtEx3BanishmentCasts = 0; break;
        }
    }

    private void ReplayDtEx3Rule(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Retribute":
                dtEx3RetributeSource = Primary;
                Array.Clear(dtEx3RetributeRoles);
                foreach (var (slot, p) in EwExAllSlots())
                    dtEx3RetributeRoles[slot] = EwExHealer(p) ? 1 : 3;
                break;
            case "LawsOfEarthBurst1":
                DtEx3AddEarthTowers(Now.AddSeconds(5d), 100f, 94f, [(8f, 0f), (0f, 6f), (2f, 0f)]);
                break;
            case "LawsOfEarthBurst2":
                DtEx3AddEarthTowers(Now.AddSeconds(8.8d), 100f, 94f, [(8f, 0f), (0f, 5f)]);
                foreach (var actor in Actors.Values)
                {
                    if (!actor.Destroyed && actor.NativeNpc && actor.Cast is { ActionId: 41004u } cast)
                        DtEx3ForbidEarthTowers(cast.TargetId);
                    if (!actor.Destroyed && actor.ObservedTether.Id == 17u)
                        DtEx3ForbidEarthTowers(actor.Actor.Id);
                }
                break;
        }
    }

    private void DtEx3AddEarthTowers(DateTime activation, float cx, float cz, ReadOnlySpan<(float X, float Z)> offsets)
    {
        if (offsets.Length == 0)
        {
            dtEx3EarthTowers.Add(new(new Vector3(cx, 0f, cz), 2f, 1, 1, 0UL, activation));
            return;
        }
        var (ox, oz) = offsets[0];
        var rest = offsets[1..];
        DtEx3AddEarthTowers(activation, cx + ox, cz + oz, rest);
        DtEx3AddEarthTowers(activation, cx - ox, cz - oz, rest);
    }

    private void DtEx3ForbidEarthTowers(ulong playerId)
    {
        if (!Actors.TryGetValue(playerId, out var target)) return;
        var slot = SbExSlot(target);
        if (slot < 0) return;
        for (var i = 0; i < dtEx3EarthTowers.Count; ++i)
            dtEx3EarthTowers[i] = dtEx3EarthTowers[i] with { ForbiddenMask = dtEx3EarthTowers[i].ForbiddenMask | (1UL << slot) };
    }

    private void UpdateDtEx3()
    {
        if (dtEx3BossP2 == null || dtEx3BossP2.Destroyed)
            dtEx3BossP2 = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4678u);

        if (EndwalkerExtremePhase == 0 && Primary != null && (Primary.Destroyed || Primary.Actor.Dead || (Primary.Actor.Hp == 1 && Primary.Cast?.ActionId == 41034u)))
        {
            TransitionEwExPhase(1);
            return;
        }

        if (EwExHas("ProsecutionOfWar") && dtEx3PowSource != null)
            dtEx3PowSource = Primary;

        if (EwExHas("MeteorImpact"))
        {
            dtEx3MeteorAbove = 0;
            foreach (var (slot, p) in SbExLivingParty())
                if ((dtEx3MeteorActive & (1UL << slot)) != 0 && DtEx3OnEarthPlatform(p.Actor.Position))
                    dtEx3MeteorAbove |= 1UL << slot;
        }
    }

    private void DtEx3ActorCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x4678u)
            dtEx3BossP2 = actor;
    }

    private static bool DtEx3OnEarthPlatform(Vector3 p)
    {
        var ox = MathF.Abs(MathF.Abs(p.X - 100f) - 8f);
        var oz = MathF.Abs(p.Z - 94f);
        return ox <= 4f && oz <= 8f;
    }

    private void DtEx3ApplyArena((IGeometryShape Shape, Vector3 Center, float SampleRadius, ClipperPolygon Poly) bounds)
    {
        Arena = bounds.Shape;
        Center = bounds.Center;
        dtEx3SampleRadius = bounds.SampleRadius;
    }

    private void DtEx3RebuildIceArena()
    {
        var diffs = new IReadOnlyList<Vector2>[dtEx3DestroyedBridges.Count];
        for (var i = 0; i < dtEx3DestroyedBridges.Count; ++i)
            diffs[i] = DtEx3RectContour(dtEx3DestroyedBridges[i].Cx, dtEx3DestroyedBridges[i].Cz, 3f, 2f);
        DtEx3ApplyArena(DtEx3BuildBounds(DtEx3IceAllUnions, diffs));
    }

    private void DtEx3Director(uint command, uint param1)
    {
        if (!EwExHas("ArenaChanges") && !EwExHas("RadicalShift"))
            return;
        if (command == 0x8000000Du && param1 <= 8u)
        {
            if (EwExHas("RadicalShift") && dtEx3RadicalAoe != null && param1 is 0x02u or 0x04u or 0x08u)
                dtEx3RadicalAoe = null;
            if (EwExHas("ArenaChanges"))
            {
                switch (param1)
                {
                    case 0x01u:
                        Arena = DtEx3NormalArena;
                        Center = DawntrailExtremeCatalog.DtExCenter;
                        dtEx3SampleRadius = 20f;
                        break;
                    case 0x02u:
                        DtEx3ApplyArena(DtEx3WindBounds);
                        break;
                    case 0x04u:
                        if (dtEx3FirstEarthArena)
                            dtEx3FirstEarthArena = false;
                        else
                            DtEx3ApplyArena(DtEx3EarthBounds);
                        break;
                    case 0x08u:
                        DtEx3RebuildIceArena();
                        break;
                }
            }
        }
    }

    private void DtEx3MapEffect(byte index, uint state)
    {
        if (EwExHas("ArenaChanges") && index == 0x08)
        {
            if (state == 0x01000080u)
            {
                Arena = DtEx3HalfArena;
                Center = DtEx3HalfCenter;
                dtEx3SampleRadius = 20f;
            }
            else if (state == 0x02000001u)
            {
                Arena = DtEx3NormalArena;
                Center = DawntrailExtremeCatalog.DtExCenter;
                dtEx3SampleRadius = 20f;
            }
        }

        if (EwExHas("Aethertithe") && index == 0x00 && Primary != null)
        {
            float? dir = state switch
            {
                0x04000100u => -55f * MathConstants.DegToRad,
                0x08000100u => 0f,
                0x10000100u => 55f * MathConstants.DegToRad,
                _ => null
            };
            if (dir.HasValue)
                dtEx3AetherAoe = (Primary.Actor.Position, dir.Value, Now.AddSeconds(5.1d));
        }

        if (EwExHas("VirtualShiftIce") && index is >= 0x04 and <= 0x07)
        {
            var (ox, oz) = index switch
            {
                0x04 => (-5f, -4f),
                0x05 => (-5f, +4f),
                0x06 => (+5f, -4f),
                _ => (+5f, +4f),
            };
            var cx = 100f + ox;
            var cz = 100f + oz;
            var origin = new Vector3(cx, 0f, cz);
            switch (state)
            {
                case 0x00020001u:
                    dtEx3DestroyedBridges.RemoveAll(b => MathF.Abs(b.Cx - cx) < 0.01f && MathF.Abs(b.Cz - cz) < 0.01f);
                    DtEx3RebuildIceArena();
                    break;
                case 0x00200010u:
                    dtEx3UnsafeBridges.Add((origin, default));
                    break;
                case 0x00400001u:
                case 0x00080004u:
                    dtEx3UnsafeBridges.RemoveAll(b => b.Origin == origin);
                    break;
                case 0x00800004u:
                    dtEx3UnsafeBridges.RemoveAll(b => b.Origin == origin);
                    dtEx3DestroyedBridges.Add((cx, cz));
                    DtEx3RebuildIceArena();
                    break;
            }
        }

        if (EwExHas("RadicalShift"))
        {
            if (index == 0x0C)
            {
                var rot = state switch
                {
                    0x01000080u => 1,
                    0x08000400u => 2,
                    _ => 0,
                };
                if (rot != 0)
                {
                    dtEx3RadicalNextRot = rot;
                    DtEx3UpdateRadicalAoe();
                }
            }
            else if (state is 0x00020001u or 0x00200010u)
            {
                var platform = index switch
                {
                    0x09 => 1,
                    0x0A => 2,
                    0x0B => 3,
                    _ => 0,
                };
                if (platform != 0)
                {
                    if (state == 0x00020001u) dtEx3RadicalRight = platform;
                    else dtEx3RadicalLeft = platform;
                    DtEx3UpdateRadicalAoe();
                }
            }
        }
    }

    private void DtEx3UpdateRadicalAoe()
    {
        var platform = dtEx3RadicalNextRot switch
        {
            1 => dtEx3RadicalLeft,
            2 => dtEx3RadicalRight,
            _ => 0,
        };
        var aoe = platform switch
        {
            1 => DtEx3RadicalWindAoe,
            2 => DtEx3RadicalEarthAoe,
            3 => DtEx3RadicalIceAoe,
            _ => default,
        };
        if (aoe.Template != null)
            dtEx3RadicalAoe = (aoe.Template, aoe.Center, Now.AddSeconds(6d));
    }

    private void DtEx3Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Handle(string name) => onlyRule == null ? EwExHas(name) : onlyRule.Component == name;
        var slot = SbExSlot(actor);

        if (Handle("WindOfChange") && gain && status.Id is 4189u or 4190u && slot is >= 0 and < 64)
        {
            dtEx3WindKbDirections[slot] = status.Id == 4190u ? 90f * MathConstants.DegToRad : -90f * MathConstants.DegToRad;
            dtEx3WindKbActivation = status.ExpiresAt;
        }

        if (Handle("VirtualShiftEarth") && status.Id == 3770u && slot is >= 0 and < 64)
        {
            if (gain) dtEx3EarthFlying |= 1UL << slot;
            else dtEx3EarthFlying &= ~(1UL << slot);
        }

        if (Handle("AbsoluteAuthorityExpansionBoot") && gain && status.Id == 4187u)
            dtEx3AbsStacks.Add(new(actor, 6f, status.ExpiresAt, 4, int.MaxValue, 0UL));

        if (Handle("LawsOfIce") && !gain && status.Id == 2540u && slot is >= 0 and < 64)
            dtEx3LawsOfIceActivation[slot] = default;
    }

    private void DtEx3Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule)
    {
        bool Handle(string name) => onlyRule == null ? EwExHas(name) : onlyRule.Component == name;
        var sSlot = SbExSlot(source);

        if (Handle("MissingLink") && tether.Id == 163u)
        {
            if (Actors.GetValueOrDefault(tether.Target) is { } target)
            {
                if (lost)
                {
                    if (sSlot is >= 0 and < 64) dtEx3LinkPartners[sSlot] = null;
                    var tSlot = SbExSlot(target);
                    if (tSlot is >= 0 and < 64) dtEx3LinkPartners[tSlot] = null;
                }
                else
                {
                    if (sSlot is >= 0 and < 64) dtEx3LinkPartners[sSlot] = target;
                    var tSlot = SbExSlot(target);
                    if (tSlot is >= 0 and < 64) dtEx3LinkPartners[tSlot] = source;
                }
            }
            else if (lost && sSlot is >= 0 and < 64)
            {
                dtEx3LinkPartners[sSlot] = null;
            }
        }

        if (Handle("LawsOfEarthBurst2") && !lost && tether.Id == 17u)
            DtEx3ForbidEarthTowers(source.Actor.Id);

        if (Handle("GravityRay") && tether.Id == 17u && Primary != null)
        {
            if (!lost)
                dtEx3GravityRayBaits.Add(new(Primary, source, DtEx3GravityRayCone, default));
            else
                dtEx3GravityRayBaits.RemoveAll(b => ReferenceEquals(b.Target, source));
        }

        if (Handle("Coronation") && !lost && tether.Id is 270u or 271u)
        {
            dtEx3CoronationActivation = Now.AddSeconds(10.1d);
            var idx = dtEx3CoronationGroups.FindIndex(g => g.Source.Actor.Id == tether.Target);
            if (idx < 0 && Actors.GetValueOrDefault(tether.Target) is { } target)
            {
                idx = dtEx3CoronationGroups.Count;
                dtEx3CoronationGroups.Add((target, null, null));
            }
            if (idx >= 0)
            {
                var g = dtEx3CoronationGroups[idx];
                dtEx3CoronationGroups[idx] = tether.Id == 271u ? (g.Source, source, g.Right) : (g.Source, g.Left, source);
            }
        }

        if (Handle("Rush") && tether.Id is 57u or 1u)
        {
            var tSlot = Actors.TryGetValue(tether.Target, out var targ) ? SbExSlot(targ) : -1;
            if (!lost && targ != null)
            {
                dtEx3RushBaits.RemoveAll(b => ReferenceEquals(b.Source, source));
                dtEx3RushBaits.Add(new(source, targ, DtEx3RushRect, dtEx3RushActivation));
                if (tSlot is >= 0 and < 64)
                {
                    if (tether.Id == 57u) dtEx3RushUnstretched |= 1UL << tSlot;
                    else dtEx3RushUnstretched &= ~(1UL << tSlot);
                }
            }
            else if (lost)
            {
                dtEx3RushBaits.RemoveAll(b => ReferenceEquals(b.Source, source));
                dtEx3RushBaits.Add(new(source, source, DtEx3RushCircle, dtEx3RushActivation));
                if (tSlot is >= 0 and < 64)
                    dtEx3RushUnstretched &= ~(1UL << tSlot);
            }
        }

        if (Handle("IceDart") && tether.Id == 89u)
        {
            if (!lost)
            {
                if (Actors.GetValueOrDefault(tether.Target) is { } enemy)
                    dtEx3IceDartBaits.Add(new(enemy, source, DtEx3IceDartCircle, Now));
            }
            else
            {
                dtEx3IceDartBaits.RemoveAll(b => ReferenceEquals(b.Target, source));
            }
        }

        if (Handle("RaisedTribute") && tether.Id == 89u && sSlot is >= 0 and < 64 && dtEx3TributeRoles[sSlot] != 1)
            dtEx3TributeRoles[sSlot] = lost ? 3 : 5;
    }

    private void DtEx3Icon(BozjaActor actor, uint icon, ulong targetId)
    {
        var resolvedTarget = targetId != 0 ? Actors.GetValueOrDefault(targetId) : null;
        var slot = SbExSlot(actor);

        if (EwExHas("DivideAndConquerBait") && icon == 521u && resolvedTarget != null)
            dtEx3DivideBaits.Add(new(actor, resolvedTarget, DtEx3DivideRect, Now.AddSeconds(3.1d)));

        if (EwExHas("MeteorImpact") && icon == 559u && slot is >= 0 and < 64)
        {
            dtEx3MeteorActive |= 1UL << slot;
            dtEx3MeteorCasts = 0;
        }

        if (EwExHas("AbsoluteAuthorityHeel") && icon == 55u && !dtEx3HeelActive)
        {
            dtEx3HeelActive = true;
            dtEx3HeelActivation = Now.AddSeconds(5.1d);
        }

        if (EwExHas("LawsOfIce") && icon == 554u && slot is >= 0 and < 64)
            dtEx3LawsOfIceActivation[slot] = Now.AddSeconds(4.2d);

        if (EwExHas("RaisedTribute") && icon == 524u)
        {
            dtEx3TributeSource = actor;
            Array.Clear(dtEx3TributeRoles);
            foreach (var (ps, member) in EwExAllSlots())
                dtEx3TributeRoles[ps] = member.Actor.Id == (resolvedTarget?.Actor.Id ?? targetId) ? 1
                    : member.ObservedTether.Id != 0 ? 5 : 3;
        }

        if (EwExHas("RoyalBanishment") && icon == 572u)
        {
            dtEx3BanishmentSource = dtEx3BossP2 ?? Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4678u);
            Array.Clear(dtEx3BanishmentRoles);
            var tid = resolvedTarget?.Actor.Id ?? targetId;
            foreach (var (ps, member) in EwExAllSlots())
                dtEx3BanishmentRoles[ps] = member.Actor.Id == tid ? 1 : 3;
        }
    }

    private bool StartDtEx3Rule(BozjaActor actor, BozjaRule rule)
    {
        var aid = actor.Cast!.ActionId;
        switch (rule.Component)
        {
            case "ProsecutionOfWar" when aid == 40970u:
                dtEx3PowSource = actor;
                return true;
            case "LegitimateForce" when aid is 40990u or 40992u:
            {
                var firstOff = (aid == 40990u ? -90f : 90f) * MathConstants.DegToRad;
                var secondOff = (aid == 40990u ? 90f : -90f) * MathConstants.DegToRad;
                var pos = actor.Actor.Position;
                var baseRot = actor.Cast.Rotation ?? actor.Actor.Rotation;
                dtEx3LegitimateAoes.Add((pos, baseRot + firstOff, AllianceRaidwideActivation(actor), true));
                dtEx3LegitimateAoes.Add((pos, baseRot + secondOff, AllianceRaidwideActivation(actor, 3.1f), false));
                return true;
            }
            case "Aeroquell" when aid == 40997u:
                if (Actors.GetValueOrDefault(actor.Cast.TargetId) is { } aeroTarget)
                    dtEx3AeroStacks.Add(new(aeroTarget, 5f, AllianceRaidwideActivation(actor), 4, int.MaxValue, 0UL));
                return true;
            case "LawsOfEarthBurst2" when aid == 41004u:
                DtEx3ForbidEarthTowers(actor.Cast.TargetId);
                return true;
            case "GravityPillar" when aid == 41004u:
                if (Actors.GetValueOrDefault(actor.Cast.TargetId) is { } pillarTarget)
                    dtEx3GravityPillarBaits.Add(new(actor, pillarTarget, new CircleTemplate(10f), AllianceRaidwideActivation(actor)));
                return true;
            case "WeightyBlow" when aid == 41011u:
                dtEx3WeightyActive = true;
                return true;
            case "AtomicRay" when aid == 40982u:
                if (Actors.GetValueOrDefault(actor.Cast.TargetId) is { } atomicTarget)
                    dtEx3AtomicSpreads.Add(new(atomicTarget, 16f, AllianceRaidwideActivation(actor)));
                return true;
            case "AbsoluteAuthorityKnockback" when aid == 41029u:
                dtEx3AbsKbs.Add((actor.Actor.Id, actor.Cast.Location, actor.Cast.Rotation ?? actor.Actor.Rotation, AllianceRaidwideActivation(actor)));
                return true;
            case "Rush" when aid is 41015u or 41016u:
                dtEx3RushActivation = AllianceRaidwideActivation(actor, 0.2f);
                if (!dtEx3RushBaits.Any(b => ReferenceEquals(b.Source, actor)))
                    dtEx3RushBaits.Add(new(actor, actor, DtEx3RushCircle, dtEx3RushActivation));
                return true;
            case "RadicalShiftAOE" when aid == 41040u:
                if (Actors.GetValueOrDefault(actor.Cast.TargetId) is { } radTarget)
                    dtEx3RadicalSpreads.Add(new(radTarget, 5f, AllianceRaidwideActivation(actor)));
                return true;
            case "DimensionalDistortion" when aid == 41043u:
            {
                var (sin, cos) = EwExDir(actor.Cast.Rotation ?? actor.Actor.Rotation);
                dtEx3Distortions.Add((actor.Actor.Position, new Vector3(8.5f * sin, 0f, 8.5f * cos), AllianceRaidwideActivation(actor), 1.1d, 5, 2));
                return true;
            }
            case "TyrannysGraspTowers" when aid is 41047u or 30418u:
            {
                ulong nonTanks = 0;
                foreach (var (s, p) in EwExAllSlots())
                    if (!EwExTank(p))
                        nonTanks |= 1UL << s;
                dtEx3TyrannyTowers.Add(new(actor.Cast.Location, 4f, 1, 1, nonTanks, AllianceRaidwideActivation(actor)));
                dtEx3TyrannyTowerActors.Add(actor.Actor.Id);
                return true;
            }
        }
        return true;
    }

    private bool FinishDtEx3Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "DivideAndConquerAOE" when aid == 30505u:
                ++dtEx3DivideAoeCasts;
                dtEx3DivideAoes.Clear();
                return true;
            case "Aeroquell" when aid == 40997u:
            {
                var idx = dtEx3AeroStacks.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                if (idx >= 0)
                {
                    ++dtEx3AeroFinishedStacks;
                    dtEx3AeroStacks.RemoveAt(idx);
                }
                return true;
            }
            case "AtomicRay" when aid == 40982u:
            {
                var idx = dtEx3AtomicSpreads.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                if (idx >= 0)
                {
                    ++dtEx3AtomicFinishedSpreads;
                    dtEx3AtomicSpreads.RemoveAt(idx);
                }
                return true;
            }
            case "RadicalShiftAOE" when aid == 41040u:
            {
                var idx = dtEx3RadicalSpreads.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                if (idx >= 0)
                {
                    ++dtEx3RadicalFinishedSpreads;
                    dtEx3RadicalSpreads.RemoveAt(idx);
                }
                return true;
            }
            case "RadicalShift" when aid == 41039u:
                dtEx3RadicalLeft = 0;
                dtEx3RadicalRight = 0;
                dtEx3RadicalNextRot = 0;
                return true;
            case "GravityPillar" when aid == 41004u:
            {
                var idx = dtEx3GravityPillarBaits.FindIndex(b => ReferenceEquals(b.Source, actor));
                if (idx >= 0)
                    dtEx3GravityPillarBaits.RemoveAt(idx);
                return true;
            }
            case "AbsoluteAuthorityKnockback" when aid == 41029u:
            {
                var idx = dtEx3AbsKbs.FindIndex(k => k.ActorId == actor.Actor.Id);
                if (idx >= 0)
                    dtEx3AbsKbs.RemoveAt(idx);
                return true;
            }
        }
        return true;
    }

    private void DtEx3Effect(BozjaActor caster, uint action, ulong target, IReadOnlyList<ulong>? targets)
    {
        if (EwExHas("Aethertithe") && action is 40974u or 40975u or 40976u)
        {
            dtEx3AetherAoe = null;
            ++dtEx3AetherCasts;
        }

        if (EwExHas("Retribute") && action == 40978u)
            ++dtEx3RetributeCasts;

        if (EwExHas("ProsecutionOfWar") && action is 40970u or 40971u)
        {
            ++dtEx3PowCasts;
            dtEx3PowPrevTarget = target == caster.Actor.Id && targets is { Count: > 0 } ? targets[0] : target;
        }

        if (action == 40984u)
        {
            if (EwExHas("DivideAndConquerBait"))
            {
                ++dtEx3DivideBaitCasts;
                if (dtEx3DivideBaits.Count != 0)
                    dtEx3DivideBaits.RemoveAt(0);
            }
            if (EwExHas("DivideAndConquerAOE"))
                dtEx3DivideAoes.Add((caster.Actor.Position, caster.Actor.Rotation, Now.AddSeconds(11d - dtEx3DivideAoes.Count)));
        }

        if (EwExHas("LegitimateForce") && action is 40990u or 40992u or 40993u or 40994u)
        {
            ++dtEx3LegitimateCasts;
            if (dtEx3LegitimateAoes.Count != 0)
                dtEx3LegitimateAoes.RemoveAt(0);
        }

        if (EwExHas("WindOfChange") && action == 40996u)
        {
            ++dtEx3WindKbCasts;
            if (Actors.TryGetValue(target, out var targ) && SbExSlot(targ) is var s and >= 0 and < 64)
                dtEx3WindKbDirections[s] = 0f;
        }

        if (action == 41001u && (EwExHas("LawsOfEarthBurst1") || EwExHas("LawsOfEarthBurst2")))
            ++dtEx3EarthTowerCasts;

        if (EwExHas("GravityPillar") && action == 41004u)
            ++dtEx3GravityPillarCasts;

        if (EwExHas("GravityRay") && action == 41005u)
            ++dtEx3GravityRayCasts;

        if (EwExHas("MeteorImpact") && action is 41007u or 41008u)
        {
            dtEx3MeteorActive = 0;
            ++dtEx3MeteorCasts;
            if (action == 41007u)
                ++dtEx3MeteorPlaced;
        }

        if (EwExHas("WeightyBlow"))
        {
            switch (action)
            {
                case 41007u:
                    dtEx3WeightyBoulders.Add(caster);
                    break;
                case 41010u:
                    dtEx3WeightyBoulders.Remove(caster);
                    break;
                case 41012u:
                    ++dtEx3WeightyCasts;
                    break;
            }
        }

        if (EwExHas("Coronation") && action == 40980u)
            ++dtEx3CoronationCasts;

        if (EwExHas("AbsoluteAuthorityExpansionBoot") && action is 41030u or 41031u)
        {
            ++dtEx3AbsCasts;
            dtEx3AbsSpreads.Clear();
            dtEx3AbsStacks.Clear();
        }

        if (EwExHas("AbsoluteAuthorityHeel") && action is 41032u or 41033u)
        {
            dtEx3HeelActive = false;
            ++dtEx3HeelCasts;
        }

        if (EwExHas("AbsoluteAuthorityKnockback") && action == 41029u)
            ++dtEx3AbsKbCasts;

        if (EwExHas("LawsOfIce") && action == 41014u)
            ++dtEx3LawsOfIceCasts;

        if (EwExHas("Rush") && action is 41017u or 41018u or 41019u or 41020u)
            ++dtEx3RushCasts;

        if (EwExHas("IceDart") && action == 41023u)
        {
            ++dtEx3IceDartCasts;
            if (Actors.TryGetValue(target, out var targ) && SbExSlot(targ) is var s and >= 0 and < 64)
                dtEx3IceDartForbidden |= 1UL << s;
        }

        if (EwExHas("RaisedTribute") && action == 41024u)
        {
            ++dtEx3TributeCasts;
            dtEx3TributeSource = null;
        }

        if (EwExHas("DimensionalDistortion") && action is 41043u or 41044u)
        {
            ++dtEx3DistortionCasts;
            var pos = caster.Actor.Position;
            for (var i = 0; i < dtEx3Distortions.Count; ++i)
            {
                var line = dtEx3Distortions[i];
                if (DistanceSquared(line.Next, pos) <= 1f)
                {
                    var left = line.ExplosionsLeft - 1;
                    if (left <= 0)
                        dtEx3Distortions.RemoveAt(i);
                    else
                        dtEx3Distortions[i] = (pos + line.Advance, line.Advance, Now.AddSeconds(line.TimeToNext), line.TimeToNext, left, line.MaxShown);
                    break;
                }
            }
        }

        if (EwExHas("TyrannysGraspTowers") && action is 41047u or 30418u)
        {
            ++dtEx3TyrannyTowerCasts;
            var remIdx = dtEx3TyrannyTowerActors.IndexOf(caster.Actor.Id);
            if (remIdx >= 0)
            {
                dtEx3TyrannyTowerActors.RemoveAt(remIdx);
                dtEx3TyrannyTowers.RemoveAt(remIdx);
            }
            ulong forbidden = 0;
            if (targets is { Count: > 0 })
            {
                foreach (var tid in targets)
                    if (Actors.TryGetValue(tid, out var tp) && SbExSlot(tp) is var ps and >= 0 and < 64)
                        forbidden |= 1UL << ps;
            }
            for (var i = 0; i < dtEx3TyrannyTowers.Count; ++i)
                dtEx3TyrannyTowers[i] = dtEx3TyrannyTowers[i] with { ForbiddenMask = dtEx3TyrannyTowers[i].ForbiddenMask | forbidden };
        }

        if (EwExHas("DyingMemory") && action == 41049u)
            IncEwExCount("DyingMemory");

        if (EwExHas("DyingMemoryLast") && action == 20042u)
            IncEwExCount("DyingMemoryLast");

        if (EwExHas("RoyalBanishment") && action is 41051u or 41052u)
            ++dtEx3BanishmentCasts;
    }

    private (string Mode, DateTime Activation)? DtEx3SpecialMode(BozjaActor viewer)
    {
        if (!EwExHas("LawsOfIce")) return null;
        var slot = SbExSlot(viewer);
        if (slot is >= 0 and < 64 && dtEx3LawsOfIceActivation[slot] != default)
            return ("Freezing", dtEx3LawsOfIceActivation[slot]);
        return null;
    }

    private List<EwExStackEntry> DtEx3HeelList(BozjaActor viewer)
    {
        if (!dtEx3HeelActive) return [];
        BozjaActor? closest = null;
        var bestSq = float.MaxValue;
        foreach (var (_, p) in SbExLivingParty())
        {
            if (ReferenceEquals(p, viewer)) continue;
            var dSq = DistanceSquared(viewer.Actor.Position, p.Actor.Position);
            if (dSq < bestSq) { bestSq = dSq; closest = p; }
        }
        return [new(closest ?? viewer, 1.5f, dtEx3HeelActivation, 8, 8, 0UL)];
    }

    private Vector3 DtEx3WeightyBaitSource(BozjaActor viewer)
        => new(viewer.Actor.Position.X < 100f ? 92f : 108f, 0f, 79.5f);

    private static Vector3 DtEx3RushSafeSpot(BozjaActor source)
    {
        var pos = source.Actor.Position;
        var safeSide = pos.X > 100f ? -1f : 1f;
        var offX = MathF.Abs(pos.X - 100f);
        return pos.Z > 110f
            ? new(100f + safeSide * (offX < 6f ? 15f : 10f), 0f, 81f)
            : new(100f + safeSide * 15f, 0f, pos.Z < 96f ? 98f : 109f);
    }

    private IEnumerable<BozjaAoe> DtEx3Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (Primary == null) yield break;
        switch (rule.Component)
        {
            case "Aethertithe":
                if (dtEx3AetherAoe is { } aether)
                    yield return new(EwExMakeCast(rule, Primary, DtEx3AetherCone, aether.Origin, aether.Rotation, aether.Activation), false);
                yield break;
            case "Retribute":
                foreach (var item in EwExWildChargeVisible(viewer, rule, dtEx3RetributeSource, dtEx3RetributeRoles, 4f, 60f)) yield return item;
                yield break;
            case "DivideAndConquerBait":
                foreach (var item in EwExBaitVisible(viewer, rule, dtEx3DivideBaits, false)) yield return item;
                yield break;
            case "DivideAndConquerAOE":
                foreach (var item in dtEx3DivideAoes)
                    yield return new(EwExMakeCast(rule, Primary, DtEx3DivideRect, item.Origin, item.Rotation, item.Activation), false);
                yield break;
            case "LegitimateForce":
                for (var i = 0; i < dtEx3LegitimateAoes.Count; ++i)
                {
                    var item = dtEx3LegitimateAoes[i];
                    yield return new(EwExMakeCast(rule, Primary, DtEx3LegitimateRect, item.Origin, item.Rotation, item.Activation), item.Danger, i == 0);
                }
                yield break;
            case "AeroquellTwister":
                foreach (var actor in Actors.Values)
                    if (!actor.Destroyed && actor.Actor.Oid == 0x467Cu)
                        yield return new(EwExMakeCast(rule, actor, DtEx3TwisterCircle, actor.Actor.Position, 0f, default), false);
                yield break;
            case "LawsOfEarthBurst1":
            case "LawsOfEarthBurst2":
                foreach (var item in EwExTowersVisible(viewer, rule, dtEx3EarthTowers)) yield return item;
                yield break;
            case "GravityPillar":
                foreach (var item in EwExBaitVisible(viewer, rule, dtEx3GravityPillarBaits, true)) yield return item;
                yield break;
            case "GravityRay":
                foreach (var item in EwExBaitVisible(viewer, rule, dtEx3GravityRayBaits, false)) yield return item;
                yield break;
            case "Coronation":
                foreach (var g in dtEx3CoronationGroups)
                    yield return new(EwExMakeCast(rule, g.Source, DtEx3CoronationRect, g.Source.Actor.Position, g.Source.Actor.Rotation, dtEx3CoronationActivation), false);
                yield break;
            case "AtomicRay":
                foreach (var s in dtEx3AtomicSpreads)
                    if (!ReferenceEquals(s.Target, viewer))
                        yield return new(EwExMakeCast(rule, s.Target, DtEx3AtomicCircle, SbExQuantized(s.Target.Actor.Position), 0f, s.Activation), false);
                yield break;
            case "AbsoluteAuthorityPuddles":
                foreach (var c in Casts)
                    if (c.Rule == rule)
                        yield return new(c, false, true);
                yield break;
            case "VirtualShiftIce":
                foreach (var b in dtEx3UnsafeBridges)
                    yield return new(EwExMakeCast(rule, Primary, DtEx3BridgeRect, b.Origin, 0f, b.Activation), false);
                yield break;
            case "Rush":
                foreach (var item in EwExBaitVisible(viewer, rule, dtEx3RushBaits, false)) yield return item;
                yield break;
            case "IceDart":
                foreach (var item in EwExBaitVisible(viewer, rule, dtEx3IceDartBaits, true)) yield return item;
                yield break;
            case "RaisedTribute":
                foreach (var item in EwExWildChargeVisible(viewer, rule, dtEx3TributeSource, dtEx3TributeRoles, 4f, 80f)) yield return item;
                yield break;
            case "RadicalShift":
                if (dtEx3RadicalAoe is { } rad)
                    yield return new(EwExMakeCast(rule, Primary, rad.Shape, rad.Origin, 0f, rad.Activation), false);
                yield break;
            case "RadicalShiftAOE":
                foreach (var s in dtEx3RadicalSpreads)
                    if (!ReferenceEquals(s.Target, viewer))
                        yield return new(EwExMakeCast(rule, s.Target, DtEx3RadicalCircle, SbExQuantized(s.Target.Actor.Position), 0f, s.Activation), false);
                yield break;
            case "DimensionalDistortion":
                foreach (var line in dtEx3Distortions)
                {
                    var lim = Math.Min(line.ExplosionsLeft, line.MaxShown);
                    var pos = line.Next;
                    var time = line.NextTime > Now ? line.NextTime : Now;
                    for (var step = 1; step < lim; ++step)
                    {
                        pos += line.Advance;
                        time = time.AddSeconds(line.TimeToNext);
                        yield return new(EwExMakeCast(rule, Primary, DtEx3DistortionCircle, SbExQuantized(pos), 0f, time), false, true);
                    }
                }
                foreach (var line in dtEx3Distortions)
                {
                    if (line.ExplosionsLeft != 0)
                        yield return new(EwExMakeCast(rule, Primary, DtEx3DistortionCircle, SbExQuantized(line.Next), 0f, line.NextTime), true, true);
                }
                yield break;
            case "TyrannysGraspAOE":
                foreach (var c in Casts)
                    if (c.Rule == rule)
                        yield return new(c, false, true);
                yield break;
            case "TyrannysGraspTowers":
                foreach (var item in EwExTowersVisible(viewer, rule, dtEx3TyrannyTowers)) yield return item;
                yield break;
            case "RoyalBanishment":
                foreach (var item in EwExWildChargeVisible(viewer, rule, dtEx3BanishmentSource, dtEx3BanishmentRoles, 5f, 60f)) yield return item;
                yield break;
        }
    }

    private IEnumerable<BozjaHint> DtEx3Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "Retribute":
                foreach (var h in EwExWildChargeHints(viewer, dtEx3RetributeSource, dtEx3RetributeRoles, 4f, 60f)) yield return h;
                yield break;
            case "ProsecutionOfWar":
                if (dtEx3PowSource != null && dtEx3PowSource.Actor.TargetId == dtEx3PowPrevTarget && EwExTank(viewer))
                    yield return new(dtEx3PowPrevTarget != viewer.Actor.Id ? "Provoke!" : "Pass aggro!", true);
                yield break;
            case "DivideAndConquerBait":
                foreach (var h in EwExBaitHints(viewer, dtEx3DivideBaits, false, 0UL)) yield return h;
                yield break;
            case "Aeroquell":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx3AeroStacks, [])) yield return h;
                yield break;
            case "MissingLink":
                if (slot is >= 0 and < 64 && dtEx3LinkPartners[slot] != null)
                    yield return new("Break the chains!", true);
                yield break;
            case "WindOfChange":
                foreach (var (_, to) in DtEx3Movements(viewer, rule))
                    if (!Arena.Contains(to, 0f))
                    {
                        yield return new("About to be knocked into danger!", true);
                        yield break;
                    }
                yield break;
            case "LawsOfEarthBurst1":
            case "LawsOfEarthBurst2":
                if (slot is >= 0 and < 64 && (dtEx3EarthFlying & (1UL << slot)) != 0
                    && dtEx3EarthTowers.Any(t => (t.ForbiddenMask & (1UL << slot)) == 0))
                    yield return new("Go to ground!", true);
                foreach (var h in EwExTowersHints(viewer, dtEx3EarthTowers)) yield return h;
                yield break;
            case "GravityPillar":
                foreach (var h in EwExBaitHints(viewer, dtEx3GravityPillarBaits, true, 0UL)) yield return h;
                yield break;
            case "GravityRay":
                foreach (var h in EwExBaitHints(viewer, dtEx3GravityRayBaits, false, 0UL)) yield return h;
                yield break;
            case "MeteorImpact":
            {
                if (slot is < 0 or >= 64 || (dtEx3MeteorActive & (1UL << slot)) == 0) yield break;
                var shouldAbove = dtEx3MeteorPlaced < 8;
                var isAbove = (dtEx3MeteorAbove & (1UL << slot)) != 0;
                if (isAbove != shouldAbove)
                    yield return new(shouldAbove ? "Fly above platform!" : "GTFO from platform!", true);
                var origin = viewer.Actor.Position;
                var spread = false;
                if (isAbove)
                {
                    foreach (var (_, p) in SbExLivingParty())
                        if (!ReferenceEquals(p, viewer) && SbExInCircle(p.Actor.Position, origin, 4f))
                        { spread = true; break; }
                }
                else
                {
                    foreach (var (ps, p) in SbExLivingParty())
                        if ((dtEx3MeteorAbove & (1UL << ps)) != 0 && SbExInCircle(p.Actor.Position, origin, 4f))
                        { spread = true; break; }
                }
                if (spread)
                    yield return new("Spread!", true);
                yield break;
            }
            case "WeightyBlow":
            {
                if (!dtEx3WeightyActive) yield break;
                if (slot is >= 0 and < 64 && (dtEx3EarthFlying & (1UL << slot)) != 0)
                    yield return new("Go to ground!", true);
                var origin = DtEx3WeightyBaitSource(viewer);
                var dx = viewer.Actor.Position.X - origin.X;
                var dz = viewer.Actor.Position.Z - origin.Z;
                var len = MathF.Sqrt(dx * dx + dz * dz);
                var (sin, cos) = len > 0f ? (dx / len, dz / len) : (0f, 1f);
                var hidden = false;
                for (var i = 0; i < dtEx3WeightyBoulders.Count; ++i)
                    if (SbExRectCheck(dtEx3WeightyBoulders[i].Actor.Position, origin, sin, cos, len, 0f, 1.5f))
                    { hidden = true; break; }
                if (!hidden)
                    yield return new("Hide behind boulder!", true);
                yield break;
            }
            case "AtomicRay":
                foreach (var s in dtEx3AtomicSpreads)
                    if (!ReferenceEquals(s.Target, viewer) && SbExInCircle(viewer.Actor.Position, SbExQuantized(s.Target.Actor.Position), 16f))
                    {
                        yield return new("GTFO from spreads!", true);
                        yield break;
                    }
                yield break;
            case "AbsoluteAuthorityExpansionBoot":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx3AbsStacks, dtEx3AbsSpreads)) yield return h;
                yield break;
            case "AbsoluteAuthorityHeel":
                foreach (var h in EwExUniformStackSpreadHints(viewer, DtEx3HeelList(viewer), [])) yield return h;
                yield break;
            case "AbsoluteAuthorityKnockback":
                foreach (var (_, to) in DtEx3Movements(viewer, rule))
                    if (!Arena.Contains(to, 0f))
                    {
                        yield return new("About to be knocked into danger!", true);
                        yield break;
                    }
                yield break;
            case "LawsOfIce":
                if (slot is >= 0 and < 64 && dtEx3LawsOfIceActivation[slot] != default)
                    yield return new("Move!", true);
                yield break;
            case "Rush":
                if (slot is >= 0 and < 64 && (dtEx3RushUnstretched & (1UL << slot)) != 0)
                    yield return new("Stretch tether!", true);
                foreach (var h in EwExBaitHints(viewer, dtEx3RushBaits, false, 0UL)) yield return h;
                yield break;
            case "IceDart":
                foreach (var h in EwExBaitHints(viewer, dtEx3IceDartBaits, true, dtEx3IceDartForbidden)) yield return h;
                yield break;
            case "RaisedTribute":
                foreach (var h in EwExWildChargeHints(viewer, dtEx3TributeSource, dtEx3TributeRoles, 4f, 80f)) yield return h;
                yield break;
            case "RadicalShiftAOE":
                foreach (var s in dtEx3RadicalSpreads)
                    if (!ReferenceEquals(s.Target, viewer) && SbExInCircle(viewer.Actor.Position, SbExQuantized(s.Target.Actor.Position), 5f))
                    {
                        yield return new("GTFO from spreads!", true);
                        yield break;
                    }
                yield break;
            case "TyrannysGraspTowers":
                foreach (var h in EwExTowersHints(viewer, dtEx3TyrannyTowers)) yield return h;
                yield break;
            case "RoyalBanishment":
                foreach (var h in EwExWildChargeHints(viewer, dtEx3BanishmentSource, dtEx3BanishmentRoles, 5f, 60f)) yield return h;
                yield break;
        }
    }

    private IEnumerable<string> DtEx3GlobalHints(BozjaRule rule) => [];

    private IEnumerable<BozjaZone> DtEx3Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Aethertithe":
                if (dtEx3AetherAoe is { } a)
                    yield return new("dtex3/aether", rule.Component, a.Activation, DtEx3AetherCone, a.Origin, a.Rotation);
                yield break;
            case "Retribute":
                foreach (var z in EwExWildChargeNavigation(viewer, rule, dtEx3RetributeSource, dtEx3RetributeRoles, 4f, 60f, default)) yield return z;
                yield break;
            case "DivideAndConquerBait":
                foreach (var z in EwExBaitNavigation(viewer, rule, dtEx3DivideBaits, false)) yield return z;
                yield break;
            case "DivideAndConquerAOE":
                for (var i = 0; i < dtEx3DivideAoes.Count; ++i)
                    yield return new($"dtex3/divide/{i}", rule.Component, dtEx3DivideAoes[i].Activation, DtEx3DivideRect, dtEx3DivideAoes[i].Origin, dtEx3DivideAoes[i].Rotation);
                yield break;
            case "LegitimateForce":
                if (dtEx3LegitimateAoes.Count > 0)
                    yield return new("dtex3/legit/0", rule.Component, dtEx3LegitimateAoes[0].Activation, DtEx3LegitimateRect, dtEx3LegitimateAoes[0].Origin, dtEx3LegitimateAoes[0].Rotation);
                yield break;
            case "Aeroquell":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dtEx3AeroStacks, [])) yield return z;
                yield break;
            case "AeroquellTwister":
            {
                var i = 0;
                foreach (var actor in Actors.Values)
                    if (!actor.Destroyed && actor.Actor.Oid == 0x467Cu)
                        yield return new($"dtex3/twister/{i++}", rule.Component, default, DtEx3TwisterCircle, actor.Actor.Position, 0f, Obstacle: true);
                yield break;
            }
            case "MissingLink":
            {
                var slot = SbExSlot(viewer);
                if (slot is >= 0 and < 64 && dtEx3LinkPartners[slot] is { } partner)
                {
                    var dist = MathF.Sqrt(DistanceSquared(partner.Actor.Position, viewer.Actor.Position));
                    yield return new("dtex3/missinglink", rule.Component, Now.AddSeconds(10d),
                        new SbExCircleSdfTemplate(partner.Actor.Position with { Y = 0f }, dist + 1f), partner.Actor.Position, 0f);
                }
                yield break;
            }
            case "LawsOfEarthBurst1":
            case "LawsOfEarthBurst2":
                foreach (var z in EwExTowersNavigation(viewer, rule, dtEx3EarthTowers, "dtex3/earthtower")) yield return z;
                yield break;
            case "GravityPillar":
                foreach (var z in EwExBaitNavigation(viewer, rule, dtEx3GravityPillarBaits, true)) yield return z;
                yield break;
            case "GravityRay":
                foreach (var z in EwExBaitNavigation(viewer, rule, dtEx3GravityRayBaits, false)) yield return z;
                yield break;
            case "Coronation":
                for (var i = 0; i < dtEx3CoronationGroups.Count; ++i)
                    yield return new($"dtex3/coronation/{i}", rule.Component, dtEx3CoronationActivation, DtEx3CoronationRect, dtEx3CoronationGroups[i].Source.Actor.Position, dtEx3CoronationGroups[i].Source.Actor.Rotation);
                yield break;
            case "AtomicRay":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dtEx3AtomicSpreads)) yield return z;
                yield break;
            case "AbsoluteAuthorityPuddles":
                foreach (var c in Casts)
                    if (c.Rule == rule)
                        yield return new($"dtex3/abspuddle/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                yield break;
            case "AbsoluteAuthorityExpansionBoot":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dtEx3AbsStacks, dtEx3AbsSpreads)) yield return z;
                yield break;
            case "AbsoluteAuthorityHeel":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, DtEx3HeelList(viewer), [])) yield return z;
                yield break;
            case "VirtualShiftIce":
                for (var i = 0; i < dtEx3UnsafeBridges.Count; ++i)
                    yield return new($"dtex3/bridge/{i}", rule.Component, dtEx3UnsafeBridges[i].Activation, DtEx3BridgeRect, dtEx3UnsafeBridges[i].Origin, 0f);
                yield break;
            case "Rush":
                foreach (var z in EwExBaitNavigation(viewer, rule, dtEx3RushBaits, false)) yield return z;
                yield break;
            case "IceDart":
                foreach (var z in EwExBaitNavigation(viewer, rule, dtEx3IceDartBaits, true)) yield return z;
                yield break;
            case "RaisedTribute":
                foreach (var z in EwExWildChargeNavigation(viewer, rule, dtEx3TributeSource, dtEx3TributeRoles, 4f, 80f, default)) yield return z;
                yield break;
            case "RadicalShift":
                if (dtEx3RadicalAoe is { } r)
                    yield return new("dtex3/radical", rule.Component, r.Activation, r.Shape, r.Origin, 0f);
                yield break;
            case "RadicalShiftAOE":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dtEx3RadicalSpreads)) yield return z;
                yield break;
            case "DimensionalDistortion":
                for (var i = 0; i < dtEx3Distortions.Count; ++i)
                {
                    var line = dtEx3Distortions[i];
                    var lim = Math.Min(line.ExplosionsLeft, line.MaxShown);
                    var pos = line.Next;
                    var time = line.NextTime > Now ? line.NextTime : Now;
                    for (var step = 1; step < lim; ++step)
                    {
                        pos += line.Advance;
                        time = time.AddSeconds(line.TimeToNext);
                        yield return new($"dtex3/dist/{i}/f/{step}", rule.Component, time, DtEx3DistortionCircle, SbExQuantized(pos), 0f);
                    }
                }
                for (var i = 0; i < dtEx3Distortions.Count; ++i)
                {
                    var line = dtEx3Distortions[i];
                    if (line.ExplosionsLeft != 0)
                        yield return new($"dtex3/dist/{i}/0", rule.Component, line.NextTime, DtEx3DistortionCircle, SbExQuantized(line.Next), 0f);
                }
                yield break;
            case "TyrannysGraspAOE":
                foreach (var c in Casts)
                    if (c.Rule == rule)
                        yield return new($"dtex3/tyranny/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                yield break;
            case "TyrannysGraspTowers":
                foreach (var z in EwExTowersNavigation(viewer, rule, dtEx3TyrannyTowers, "dtex3/tyrannytower")) yield return z;
                yield break;
            case "RoyalBanishment":
                foreach (var z in EwExWildChargeNavigation(viewer, rule, dtEx3BanishmentSource, dtEx3BanishmentRoles, 5f, 60f, default)) yield return z;
                yield break;
        }
    }

    private IEnumerable<BozjaDamage> DtEx3Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Retribute":
                foreach (var d in EwExWildChargeDamage(dtEx3RetributeSource, dtEx3RetributeRoles, 4f, 60f, default)) yield return d;
                yield break;
            case "DivideAndConquerBait":
                foreach (var d in EwExBaitDamage(dtEx3DivideBaits, true, null)) yield return d;
                yield break;
            case "Aeroquell":
                foreach (var d in EwExUniformStackSpreadDamage(dtEx3AeroStacks, [], false)) yield return d;
                yield break;
            case "LawsOfEarthBurst1":
            case "LawsOfEarthBurst2":
                foreach (var d in EwExTowersDamage(dtEx3EarthTowers)) yield return d;
                yield break;
            case "GravityPillar":
                foreach (var d in EwExBaitDamage(dtEx3GravityPillarBaits, true, "Raidwide")) yield return d;
                yield break;
            case "GravityRay":
                foreach (var d in EwExBaitDamage(dtEx3GravityRayBaits, true, "Tankbuster")) yield return d;
                yield break;
            case "AtomicRay":
                foreach (var d in EwExUniformStackSpreadDamage([], dtEx3AtomicSpreads, false)) yield return d;
                yield break;
            case "IceDart":
                foreach (var d in EwExBaitDamage(dtEx3IceDartBaits, true, "Tankbuster")) yield return d;
                yield break;
            case "AbsoluteAuthorityExpansionBoot":
                foreach (var d in EwExUniformStackSpreadDamage(dtEx3AbsStacks, dtEx3AbsSpreads)) yield return d;
                yield break;
            case "AbsoluteAuthorityHeel":
                // GenericStackSpread skips AddPredictedDamage when ForbiddenPlayers == 0 (stackMask == ~0UL).
                yield break;
            case "RaisedTribute":
                foreach (var d in EwExWildChargeDamage(dtEx3TributeSource, dtEx3TributeRoles, 4f, 80f, default)) yield return d;
                yield break;
            case "RadicalShiftAOE":
                foreach (var d in EwExUniformStackSpreadDamage([], dtEx3RadicalSpreads, false)) yield return d;
                yield break;
            case "TyrannysGraspTowers":
                foreach (var d in EwExTowersDamage(dtEx3TyrannyTowers)) yield return d;
                yield break;
            case "RoyalBanishment":
                foreach (var d in EwExWildChargeDamage(dtEx3BanishmentSource, dtEx3BanishmentRoles, 5f, 60f, default)) yield return d;
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> DtEx3Movements(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        if (rule.Component == "WindOfChange" && slot is >= 0 and < 64 && dtEx3WindKbDirections[slot] != 0f)
        {
            var (sin, cos) = EwExDir(dtEx3WindKbDirections[slot]);
            yield return (viewer.Actor.Position, viewer.Actor.Position + new Vector3(20f * sin, 0f, 20f * cos));
            yield break;
        }
        if (rule.Component == "AbsoluteAuthorityKnockback")
        {
            var from = viewer.Actor.Position;
            foreach (var kb in dtEx3AbsKbs)
            {
                if (EwExIsKnockbackImmune(viewer, kb.Activation)) continue;
                var (sin, cos) = EwExDir(kb.Rotation);
                var to = from + new Vector3(30f * sin, 0f, 30f * cos);
                yield return (from, to);
                from = to;
            }
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> DtEx3ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (Primary == null) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "DivideAndConquerBait":
                foreach (var o in EwExBaitOutlines(viewer, rule, dtEx3DivideBaits, false)) yield return o;
                yield break;
            case "Aeroquell":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dtEx3AeroStacks, [])) yield return o;
                yield break;
            case "VirtualShiftEarth":
                yield return (EwExMakeCast(rule, Primary, new RectangleTemplate(8f, 16f), new Vector3(108f, 0f, 94f), 0f, default), false);
                yield return (EwExMakeCast(rule, Primary, new RectangleTemplate(8f, 16f), new Vector3(92f, 0f, 94f), 0f, default), false);
                yield break;
            case "LawsOfEarthBurst1":
            case "LawsOfEarthBurst2":
                foreach (var o in EwExTowersOutlines(viewer, rule, dtEx3EarthTowers)) yield return o;
                yield break;
            case "GravityPillar":
                foreach (var o in EwExBaitOutlines(viewer, rule, dtEx3GravityPillarBaits, true)) yield return o;
                yield break;
            case "GravityRay":
                foreach (var o in EwExBaitOutlines(viewer, rule, dtEx3GravityRayBaits, false)) yield return o;
                yield break;
            case "MeteorImpact":
                foreach (var (ps, p) in SbExLivingParty(true))
                    if ((dtEx3MeteorAbove & (1UL << ps)) != 0)
                        yield return (EwExMakeCast(rule, p, new CircleTemplate(4f), p.Actor.Position, 0f, default), false);
                yield break;
            case "WeightyBlow":
                if (dtEx3WeightyActive)
                {
                    var origin = DtEx3WeightyBaitSource(viewer);
                    var dx = viewer.Actor.Position.X - origin.X;
                    var dz = viewer.Actor.Position.Z - origin.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    var rot = SbExAngleFromDirection(dx, dz);
                    yield return (EwExMakeCast(rule, Primary, RayRectangleTemplate.Symmetric(3f, len), origin, rot, default), true);
                }
                yield break;
            case "AtomicRay":
                foreach (var s in dtEx3AtomicSpreads)
                    if (ReferenceEquals(s.Target, viewer))
                        yield return (EwExMakeCast(rule, s.Target, DtEx3AtomicCircle, SbExQuantized(s.Target.Actor.Position), 0f, s.Activation), false);
                yield break;
            case "AbsoluteAuthorityExpansionBoot":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dtEx3AbsStacks, dtEx3AbsSpreads)) yield return o;
                yield break;
            case "AbsoluteAuthorityHeel":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, DtEx3HeelList(viewer), [])) yield return o;
                yield break;
            case "Rush":
                foreach (var o in EwExBaitOutlines(viewer, rule, dtEx3RushBaits, false)) yield return o;
                foreach (var b in dtEx3RushBaits)
                    if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer))
                        yield return (EwExMakeCast(rule, b.Source, DtEx3RushSafeCircle, DtEx3RushSafeSpot(b.Source), 0f, b.Activation), true);
                yield break;
            case "IceDart":
                foreach (var o in EwExBaitOutlines(viewer, rule, dtEx3IceDartBaits, true)) yield return o;
                yield break;
            case "RadicalShiftAOE":
                foreach (var s in dtEx3RadicalSpreads)
                    if (ReferenceEquals(s.Target, viewer))
                        yield return (EwExMakeCast(rule, s.Target, DtEx3RadicalCircle, SbExQuantized(s.Target.Actor.Position), 0f, s.Activation), false);
                yield break;
            case "TyrannysGraspTowers":
                foreach (var o in EwExTowersOutlines(viewer, rule, dtEx3TyrannyTowers)) yield return o;
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> DtEx3ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "MissingLink":
                if (slot is >= 0 and < 64 && dtEx3LinkPartners[slot] is { } pLink)
                    yield return (viewer.Actor.Position, pLink.Actor.Position, false);
                yield break;
            case "Coronation":
                foreach (var g in dtEx3CoronationGroups)
                {
                    if (!ReferenceEquals(g.Left, viewer) && !ReferenceEquals(g.Right, viewer)) continue;
                    if (g.Left != null) yield return (g.Left.Actor.Position, g.Source.Actor.Position, false);
                    if (g.Right != null) yield return (g.Right.Actor.Position, g.Source.Actor.Position, false);
                }
                yield break;
            case "Rush":
                foreach (var b in dtEx3RushBaits)
                    if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer))
                    {
                        var unstretched = slot is >= 0 and < 64 && (dtEx3RushUnstretched & (1UL << slot)) != 0;
                        yield return (b.Source.Actor.Position, b.Target.Actor.Position, !unstretched);
                    }
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DtEx3ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Retribute":
                foreach (var (s, p) in EwExAllSlots())
                    if (dtEx3RetributeRoles[s] == 1)
                        yield return (p, false, null);
                yield break;
            case "DivideAndConquerBait":
                foreach (var p in EwExBaitImportantPlayers(dtEx3DivideBaits)) yield return p;
                yield break;
            case "Aeroquell":
                foreach (var s in dtEx3AeroStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead)
                        yield return (s.Target, false, null);
                yield break;
            case "GravityPillar":
                foreach (var p in EwExBaitImportantPlayers(dtEx3GravityPillarBaits)) yield return p;
                yield break;
            case "GravityRay":
                foreach (var p in EwExBaitImportantPlayers(dtEx3GravityRayBaits)) yield return p;
                yield break;
            case "MeteorImpact":
                foreach (var (ps, p) in EwExAllSlots())
                    if ((dtEx3MeteorActive & (1UL << ps)) != 0)
                        yield return (p, false, null);
                yield break;
            case "Coronation":
                foreach (var g in dtEx3CoronationGroups)
                    if (ReferenceEquals(g.Left, viewer) || ReferenceEquals(g.Right, viewer))
                    {
                        if (g.Left != null) yield return (g.Left, false, null);
                        if (g.Right != null) yield return (g.Right, false, null);
                    }
                yield break;
            case "AtomicRay":
                foreach (var s in dtEx3AtomicSpreads)
                    yield return (s.Target, true, null);
                yield break;
            case "AbsoluteAuthorityExpansionBoot":
                foreach (var s in dtEx3AbsStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead)
                        yield return (s.Target, false, null);
                foreach (var s in dtEx3AbsSpreads)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead)
                        yield return (s.Target, true, null);
                yield break;
            case "AbsoluteAuthorityHeel":
                foreach (var s in DtEx3HeelList(viewer))
                    yield return (s.Target, false, null);
                yield break;
            case "IceDart":
                foreach (var p in EwExBaitImportantPlayers(dtEx3IceDartBaits)) yield return p;
                yield break;
            case "RaisedTribute":
                foreach (var (ps, p) in EwExAllSlots())
                    if (dtEx3TributeRoles[ps] == 1)
                        yield return (p, false, null);
                yield break;
            case "RadicalShiftAOE":
                foreach (var s in dtEx3RadicalSpreads)
                    yield return (s.Target, true, null);
                yield break;
            case "RoyalBanishment":
                foreach (var (ps, p) in EwExAllSlots())
                    if (dtEx3BanishmentRoles[ps] == 1)
                        yield return (p, false, null);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> DtEx3DrawEnemies()
    {
        if (Primary != null) yield return (Primary, false, true);
        if (dtEx3BossP2 != null && !dtEx3BossP2.Destroyed) yield return (dtEx3BossP2, false, true);
        if (EwExHas("WeightyBlow"))
            foreach (var b in dtEx3WeightyBoulders)
                if (!b.Destroyed)
                    yield return (b, true, false);
        if (EwExHas("Coronation"))
            foreach (var g in dtEx3CoronationGroups)
                if (!g.Source.Destroyed)
                    yield return (g.Source, true, false);
        if (EwExHas("Rush"))
            foreach (var b in dtEx3RushBaits)
                if (!b.Source.Destroyed && !b.Source.Actor.Dead)
                    yield return (b.Source, true, false);
    }

    internal bool DtEx3HasActiveCasts(string component) => Casts.Any(c => c.Rule.Component == component);
    internal bool DtEx3HasAetherAoe => dtEx3AetherAoe != null;
    internal int DtEx3AetherCasts => dtEx3AetherCasts;
    internal int DtEx3RetributeCasts => dtEx3RetributeCasts;
    internal int DtEx3PowCasts => dtEx3PowCasts;
    internal int DtEx3DivideBaitCasts => dtEx3DivideBaitCasts;
    internal int DtEx3DivideAoeCasts => dtEx3DivideAoeCasts;
    internal int DtEx3LegitimateCasts => dtEx3LegitimateCasts;
    internal int DtEx3CoronationGroupCount => dtEx3CoronationGroups.Count;
    internal int DtEx3AtomicSpreadsCount => dtEx3AtomicSpreads.Count;
    internal int DtEx3CoronationCasts => dtEx3CoronationCasts;
    internal int DtEx3AtomicFinishedSpreads => dtEx3AtomicFinishedSpreads;
    internal int DtEx3AbsCasts => dtEx3AbsCasts;
    internal int DtEx3HeelCasts => dtEx3HeelCasts;
    internal int DtEx3AbsKbCasts => dtEx3AbsKbCasts;
    internal int DtEx3AeroStacksCount => dtEx3AeroStacks.Count;
    internal bool DtEx3HasLinkPartners => dtEx3LinkPartners.Any(p => p != null);
    internal int DtEx3WindKbCasts => dtEx3WindKbCasts;
    internal bool DtEx3HasTwister => Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x467Cu);
    internal int DtEx3EarthTowerCasts => dtEx3EarthTowerCasts;
    internal int DtEx3GravityRayCasts => dtEx3GravityRayCasts;
    internal bool DtEx3MeteorActive => dtEx3MeteorActive != 0;
    internal int DtEx3MeteorCasts => dtEx3MeteorCasts;
    internal int DtEx3WeightyCasts => dtEx3WeightyCasts;
    internal int DtEx3LawsOfIceCasts => dtEx3LawsOfIceCasts;
    internal bool DtEx3HasRushActivation => dtEx3RushActivation != default;
    internal int DtEx3RushCasts => dtEx3RushCasts;
    internal int DtEx3IceDartCasts => dtEx3IceDartCasts;
    internal int DtEx3RadicalFinishedSpreads => dtEx3RadicalFinishedSpreads;
    internal int DtEx3DistortionCasts => dtEx3DistortionCasts;
    internal int DtEx3TyrannyTowerCasts => dtEx3TyrannyTowerCasts;
    internal int DtEx3BanishmentCasts => dtEx3BanishmentCasts;
}
