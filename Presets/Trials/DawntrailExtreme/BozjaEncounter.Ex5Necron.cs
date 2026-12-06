using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Spatial.SafeZoneReborn.Solver;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate DtEx5BlueShockwaveCone = new FanTemplate(100f, 100f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx5ChokingRect = RayRectangleTemplate.Symmetric(6f, 24f);
    private static readonly GeometryTemplate DtEx5FearCircle = new CircleTemplate(3f);
    private static readonly GeometryTemplate DtEx5ColdGripRect1 = RayRectangleTemplate.Symmetric(12f, 100f);
    private static readonly GeometryTemplate DtEx5ColdGripRect2 = RayRectangleTemplate.Symmetric(24f, 100f);
    private static readonly GeometryTemplate DtEx5MementoRect = RayRectangleTemplate.Symmetric(12f, 100f);
    private static readonly GeometryTemplate DtEx5AetherRect = RayRectangleTemplate.Symmetric(12f, 100f);
    private static readonly GeometryTemplate DtEx5AetherCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate DtEx5AetherDonut = new DonutTemplate(16f, 60f);
    private static readonly GeometryTemplate DtEx5ShockwaveCone = new FanTemplate(100f, 20f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx5GcDonut = new DonutTemplate(9f, 60f);
    private static readonly GeometryTemplate DtEx5GcRectPredict = new RectangleTemplate(4.5f, 100f);
    private static readonly GeometryTemplate DtEx5GcRect = RayRectangleTemplate.Symmetric(4f, 100f);
    private static readonly GeometryTemplate DtEx5GcProxRect = RayRectangleTemplate.Symmetric(10f, 100f);
    private static readonly GeometryTemplate DtEx5InvitationRect = RayRectangleTemplate.Symmetric(10f, 36f);
    private static readonly GeometryTemplate DtEx5PrisonGoalCircle = new CircleTemplate(1f);

    private static readonly IGeometryShape DtEx5DefaultArena = new RectangleGeometry(DawntrailExtremeCatalog.DtExCenter, 0f, 36f, 30f);
    private static readonly IGeometryShape DtEx5SplitArena = NecronArenas.Split(0f);
    private static readonly IGeometryShape DtEx5CircleArena = NecronArenas.Circle(0f);

    private float dtEx5SampleRadius;
    private bool dtEx5Wiped;
    private bool dtEx5IntermissionStarted;

    private BozjaActor? dtEx5BlueSource;
    private ulong dtEx5BluePrevTarget;
    private readonly List<EwExBait> dtEx5BlueBaits = [];
    private int dtEx5BlueCasts;

    private readonly List<(Vector3 Origin, DateTime Activation)> dtEx5FearAoes = [];
    private DateTime? dtEx5FearRwActivation;
    private int dtEx5FearCasts;
    private readonly List<BozjaActor> dtEx5GraspBait1Sources = [];
    private DateTime dtEx5GraspBait1Act;
    private int dtEx5GraspBait1Casts;
    private readonly List<BozjaActor> dtEx5GraspBait2Sources = [];
    private DateTime dtEx5GraspBait2Act;
    private int dtEx5GraspBait2Casts;
    private readonly List<EwExSpreadEntry> dtEx5EndsSpreads = [];
    private int dtEx5EndsFinishedSpreads;

    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> dtEx5ColdGrips = [];
    private float dtEx5ColdOffset;
    private int dtEx5ColdCasts;

    private (Vector3 Origin, float Rotation, DateTime Activation)? dtEx5MementoAoe;
    private int dtEx5MementoCasts;
    private readonly List<EwExSpreadEntry> dtEx5SmiteSpreads = [];
    private int dtEx5SmiteCasts;
    private bool dtEx5MmGraspRisky = true;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, bool Risky)> dtEx5MmGrasps = [];
    private int dtEx5MmGraspCasts;

    private readonly List<string> dtEx5AetherOrder = [];
    private sealed record DtEx5AetherAoe(string Kind, GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation);
    private readonly List<DtEx5AetherAoe> dtEx5AetherAoes = [];
    private bool dtEx5AetherShow = true;
    private bool dtEx5AetherRelentless;
    private bool dtEx5AetherRotated;
    private bool dtEx5AetherSidesRemoved;
    private int dtEx5AetherCasts;
    private readonly List<EwExBait> dtEx5ShockwaveBaits = [];
    private int dtEx5ShockwaveCasts;

    private DateTime? dtEx5GrandCrossActivation;
    private int dtEx5GcCasts;
    private DateTime? dtEx5GcArenaAoe;
    private readonly List<(bool Predict, Vector3 Origin, float Rotation, DateTime Activation)> dtEx5GcRects = [];
    private int dtEx5GcRectCasts;
    private readonly List<EwExSpreadEntry> dtEx5GcSpreads = [];
    private readonly List<SbExTower> dtEx5GcShocks = [];
    private ulong dtEx5GcShockForbidden;
    private int dtEx5GcProxCasts;
    private DateTime? dtEx5GcRwActivation;
    private DateTime? dtEx5NeutronActivation;
    private int dtEx5NeutronCasts;

    private DateTime? dtEx5DarknessActivation;
    private int dtEx5DarknessCasts;
    private readonly List<EwExBait> dtEx5MutedBaits = [];
    private ulong dtEx5DoomedMask;
    private int dtEx5NumDooms;
    private byte dtEx5ActiveTeleporters;
    private readonly List<BozjaActor> dtEx5SlowAffected = [];
    private readonly List<BozjaActor> dtEx5SlowPending = [];
    private readonly List<EwExBait> dtEx5GraspTbBaits = [];
    private readonly List<EwExBait> dtEx5GraspHealerBaits = [];
    private readonly List<EwExBait> dtEx5ChillingBaits = [];

    private bool dtEx5InvShow = true;
    private bool dtEx5InvNextDanger;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, bool Danger)> dtEx5InvAoes = [];
    private int dtEx5InvCasts;

    private readonly List<SbExTower> dtEx5MassTowers = [];
    private readonly List<ulong> dtEx5MassKeys = [];
    private ulong dtEx5MassForbidden;
    private int dtEx5MassAdded;

    internal int DtEx5BlueCasts => dtEx5BlueCasts;
    internal int DtEx5BlueBaitCount => dtEx5BlueBaits.Count;
    internal int DtEx5GcBaitCasts { get; private set; }
    internal int DtEx5CircleCasts { get; private set; }
    internal int DtEx5FearCasts => dtEx5FearCasts;
    internal int DtEx5GraspBait1Casts => dtEx5GraspBait1Casts;
    internal int DtEx5GraspBait2Count => dtEx5GraspBait2Sources.Count;
    internal int DtEx5EndsFinishedSpreads => dtEx5EndsFinishedSpreads;
    internal int DtEx5ColdCasts => dtEx5ColdCasts;
    internal int DtEx5MementoCasts => dtEx5MementoCasts;
    internal int DtEx5SmiteCasts => dtEx5SmiteCasts;
    internal int DtEx5MmGraspCasts => dtEx5MmGraspCasts;
    internal int DtEx5AetherCasts => dtEx5AetherCasts;
    internal int DtEx5AetherHintsCount => dtEx5AetherOrder.Count;
    internal int DtEx5ShockwaveCasts => dtEx5ShockwaveCasts;
    internal int DtEx5GcCasts => dtEx5GcCasts;
    internal int DtEx5GcRectCasts => dtEx5GcRectCasts;
    internal int DtEx5GcShocksCount => dtEx5GcShocks.Count;
    internal int DtEx5GcProxCasts => dtEx5GcProxCasts;
    internal int DtEx5NeutronCasts => dtEx5NeutronCasts;
    internal int DtEx5DarknessCasts => dtEx5DarknessCasts;
    internal int DtEx5NumDooms => dtEx5NumDooms;
    internal ulong DtEx5DoomedMask => dtEx5DoomedMask;
    internal int DtEx5InvCasts => dtEx5InvCasts;
    internal int DtEx5MassTowersCount => dtEx5MassTowers.Count;
    internal float DtEx5SampleRadius => dtEx5SampleRadius;
    internal bool DtEx5IsDefaultArena => dtEx5SampleRadius == 18f && !ReferenceEquals(Arena, DtEx5SplitArena);

    internal void DtEx5SetAetherShow(bool show) => dtEx5AetherShow = show;
    internal void DtEx5ResetAetherCasts() => dtEx5AetherCasts = 0;
    internal void DtEx5UpdateAetherAoes(double delay)
    {
        var act = Now.AddSeconds(delay);
        for (var i = 0; i < dtEx5AetherAoes.Count; ++i)
            dtEx5AetherAoes[i] = dtEx5AetherAoes[i] with { Activation = act };
    }
    internal void DtEx5SetMmGraspRisky(bool risky) => dtEx5MmGraspRisky = risky;
    internal void DtEx5SetInvShow(bool show) => dtEx5InvShow = show;
    internal void DtEx5SetInvNextDanger(bool danger) => dtEx5InvNextDanger = danger;
    internal void DtEx5RestoreDefaultArena()
    {
        Arena = DtEx5DefaultArena;
        Center = DawntrailExtremeCatalog.DtExCenter;
        dtEx5SampleRadius = 18f;
    }

    private void ClearDtEx5(bool phaseTransition)
    {
        dtEx5Wiped = false;
        dtEx5IntermissionStarted = false;
        dtEx5BlueSource = null;
        dtEx5BluePrevTarget = 0;
        dtEx5BlueBaits.Clear();
        dtEx5BlueCasts = 0;
        dtEx5FearAoes.Clear();
        dtEx5FearRwActivation = null;
        dtEx5FearCasts = 0;
        dtEx5GraspBait1Sources.Clear();
        dtEx5GraspBait1Act = default;
        dtEx5GraspBait1Casts = 0;
        dtEx5GraspBait2Sources.Clear();
        dtEx5GraspBait2Act = default;
        dtEx5GraspBait2Casts = 0;
        dtEx5EndsSpreads.Clear();
        dtEx5EndsFinishedSpreads = 0;
        dtEx5ColdGrips.Clear();
        dtEx5ColdOffset = 0f;
        dtEx5ColdCasts = 0;
        dtEx5MementoAoe = null;
        dtEx5MementoCasts = 0;
        dtEx5SmiteSpreads.Clear();
        dtEx5SmiteCasts = 0;
        dtEx5MmGraspRisky = true;
        dtEx5MmGrasps.Clear();
        dtEx5MmGraspCasts = 0;
        dtEx5AetherOrder.Clear();
        dtEx5AetherAoes.Clear();
        dtEx5AetherShow = true;
        dtEx5AetherRelentless = false;
        dtEx5AetherRotated = false;
        dtEx5AetherSidesRemoved = false;
        dtEx5AetherCasts = 0;
        dtEx5ShockwaveBaits.Clear();
        dtEx5ShockwaveCasts = 0;
        dtEx5GrandCrossActivation = null;
        dtEx5GcCasts = 0;
        dtEx5GcArenaAoe = null;
        dtEx5GcRects.Clear();
        dtEx5GcRectCasts = 0;
        dtEx5GcSpreads.Clear();
        dtEx5GcShocks.Clear();
        dtEx5GcShockForbidden = 0;
        dtEx5GcProxCasts = 0;
        DtEx5GcBaitCasts = 0;
        DtEx5CircleCasts = 0;
        dtEx5GcRwActivation = null;
        dtEx5NeutronActivation = null;
        dtEx5NeutronCasts = 0;
        dtEx5DarknessActivation = null;
        dtEx5DarknessCasts = 0;
        dtEx5MutedBaits.Clear();
        dtEx5InvShow = true;
        dtEx5InvNextDanger = false;
        dtEx5InvAoes.Clear();
        dtEx5InvCasts = 0;
        dtEx5MassTowers.Clear();
        dtEx5MassKeys.Clear();
        dtEx5MassForbidden = 0;
        dtEx5MassAdded = 0;
        if (!phaseTransition)
        {
            dtEx5SampleRadius = 18f;
            dtEx5DoomedMask = 0;
            dtEx5NumDooms = 0;
            dtEx5ActiveTeleporters = 0;
            dtEx5SlowAffected.Clear();
            dtEx5SlowPending.Clear();
            dtEx5GraspTbBaits.Clear();
            dtEx5GraspHealerBaits.Clear();
            dtEx5ChillingBaits.Clear();
        }
    }

    private void ClearDtEx5Rule(string name)
    {
        switch (name)
        {
            case "BlueShockwave":
                dtEx5BlueSource = null; dtEx5BluePrevTarget = 0; dtEx5BlueBaits.Clear(); dtEx5BlueCasts = 0;
                break;
            case "FearOfDeath": dtEx5FearRwActivation = null; break;
            case "FearOfDeathAOE":
                dtEx5FearAoes.Clear(); dtEx5FearCasts = 0;
                break;
            case "ChokingGraspBait1":
                dtEx5GraspBait1Sources.Clear(); dtEx5GraspBait1Act = default; dtEx5GraspBait1Casts = 0;
                break;
            case "ChokingGraspBait2":
                dtEx5GraspBait2Sources.Clear(); dtEx5GraspBait2Act = default; dtEx5GraspBait2Casts = 0;
                break;
            case "TheEndsEmbrace":
                dtEx5EndsSpreads.Clear(); dtEx5EndsFinishedSpreads = 0;
                break;
            case "ColdGripExistentialDread":
                dtEx5ColdGrips.Clear(); dtEx5ColdOffset = 0f; dtEx5ColdCasts = 0;
                break;
            case "MementoMori":
                dtEx5MementoAoe = null; dtEx5MementoCasts = 0;
                break;
            case "SmiteOfGloom":
                dtEx5SmiteSpreads.Clear(); dtEx5SmiteCasts = 0;
                break;
            case "ChokingGraspMM":
                dtEx5MmGraspRisky = true; dtEx5MmGrasps.Clear(); dtEx5MmGraspCasts = 0;
                break;
            case "Aetherblight":
                dtEx5AetherOrder.Clear(); dtEx5AetherAoes.Clear(); dtEx5AetherShow = true;
                dtEx5AetherRelentless = false; dtEx5AetherRotated = false; dtEx5AetherSidesRemoved = false; dtEx5AetherCasts = 0;
                break;
            case "Shockwave":
                dtEx5ShockwaveBaits.Clear(); dtEx5ShockwaveCasts = 0;
                break;
            case "GrandCross": dtEx5GrandCrossActivation = null; dtEx5GcCasts = 0; break;
            case "GrandCrossArenaChange": dtEx5GcArenaAoe = null; break;
            case "GrandCrossRect": dtEx5GcRects.Clear(); dtEx5GcRectCasts = 0; break;
            case "GrandCrossSpread": dtEx5GcSpreads.Clear(); break;
            case "Shock": dtEx5GcShocks.Clear(); dtEx5GcShockForbidden = 0; break;
            case "GrandCrossRW": dtEx5GcRwActivation = null; break;
            case "NeutronRing": dtEx5NeutronActivation = null; dtEx5NeutronCasts = 0; break;
            case "DarknessOfEternity": dtEx5DarknessActivation = null; dtEx5DarknessCasts = 0; break;
            case "MutedStruggle": dtEx5MutedBaits.Clear(); break;
            case "ChokingGraspTB": dtEx5GraspTbBaits.Clear(); break;
            case "ChokingGraspHealer": dtEx5GraspHealerBaits.Clear(); break;
            case "ChillingFingers": dtEx5ChillingBaits.Clear(); break;
            case "Invitation":
                dtEx5InvShow = true; dtEx5InvNextDanger = false; dtEx5InvAoes.Clear(); dtEx5InvCasts = 0;
                break;
            case "MassMacabre":
                dtEx5MassTowers.Clear(); dtEx5MassKeys.Clear(); dtEx5MassForbidden = 0; dtEx5MassAdded = 0;
                break;
        }
    }

    private void ReplayDtEx5Rule(BozjaRule rule)
    {
        foreach (var actor in Actors.Values)
        {
            if (rule.Component == "ChokingGraspBait2" && actor.NativeNpc && actor.Actor.Oid == 0x490Cu && actor.Actor.AnimationState1 == 1)
            {
                if (!dtEx5GraspBait2Sources.Contains(actor))
                {
                    dtEx5GraspBait2Sources.Add(actor);
                    dtEx5GraspBait2Act = Now.AddSeconds(2.5d);
                }
            }
            if (rule.Component == "FearOfDeathAOE" && actor.NativeNpc && actor.Actor.Oid == 0x490Cu)
                dtEx5FearAoes.Add((DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), Now.AddSeconds(7.8d)));
            if (rule.Component == "ChokingGraspBait1" && actor.NativeNpc && actor.Actor.Oid == 0x490Cu)
            {
                if (!dtEx5GraspBait1Sources.Contains(actor))
                {
                    dtEx5GraspBait1Sources.Add(actor);
                    dtEx5GraspBait1Act = Now.AddSeconds(10.5d);
                }
            }
            if (rule.Component == "ChokingGraspMM" && actor.NativeNpc && actor.Actor.Oid == 0x490Cu)
                dtEx5MmGrasps.Add((DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(11.1d), dtEx5MmGraspRisky));
        }
    }

    private void UpdateDtEx5()
    {
        if (dtEx5Wiped && EwExHas("Wipe"))
        {
            Active = false;
            wipeInProgress = true;
            ClearEndwalkerExtreme();
            return;
        }
        if (EndwalkerExtremePhase == 0 && dtEx5IntermissionStarted && EwExHas("Intermission"))
        {
            TransitionEwExPhase(1);
            return;
        }
        if (EndwalkerExtremePhase == 1 && dtEx5NumDooms > 0 && Primary?.Actor.Targetable == true && EwExHas("Prisons"))
        {
            TransitionEwExPhase(2);
            return;
        }
        if (EwExHas("Slow") && dtEx5SlowPending.Count > 0)
        {
            for (var i = dtEx5SlowPending.Count - 1; i >= 0; --i)
            {
                var pending = dtEx5SlowPending[i];
                if (!pending.Actor.Statuses.Any(s => s.Id == 3464u))
                    dtEx5SlowAffected.Remove(pending);
                dtEx5SlowPending.RemoveAt(i);
            }
        }
        if (EwExHas("BlueShockwave") && dtEx5BlueSource != null)
        {
            if (Actors.GetValueOrDefault(dtEx5BlueSource.Actor.TargetId) is { } target)
            {
                if (dtEx5BlueBaits.Count == 1 && dtEx5BlueCasts == 1)
                    dtEx5BlueBaits[0] = dtEx5BlueBaits[0] with { Target = target };
                else if (dtEx5BlueBaits.Count == 2)
                    dtEx5BlueBaits[1] = dtEx5BlueBaits[1] with { Target = target };
            }
        }
        if (EwExHas("Invitation") && dtEx5InvNextDanger && dtEx5InvAoes.Count != 0)
        {
            dtEx5InvAoes[0] = dtEx5InvAoes[0] with { Danger = true };
            dtEx5InvNextDanger = false;
        }
        var viewerId = UsesManagerParty0 ? Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? 0 : SourcePlayerId;
        if (Actors.GetValueOrDefault(viewerId) is { } viewer)
            UpdateDtEx5ArenaForViewer(viewer);
    }

    internal void UpdateDtEx5ArenaForViewer(BozjaActor? viewer)
    {
        if (!Active || !IsEx5Necron || viewer == null || !EwExHas("Prisons"))
            return;
        var playerPos = viewer.Actor.Position;
        if (playerPos.Y < -100f)
        {
            if (MathF.Abs(playerPos.X - Center.X) <= 50f && MathF.Abs(playerPos.Z - Center.Z) <= 50f)
                return;
            for (var i = 0; i < NecronArenas.PRISONS.Length; ++i)
            {
                var pos = NecronArenas.PRISONS[i];
                if (MathF.Abs(playerPos.X - pos.X) <= 50f && MathF.Abs(playerPos.Z - pos.Y) <= 50f)
                {
                    Arena = NecronArenas.Prison(i, 0f);
                    Center = new(pos.X + 6.875f, 0f, pos.Y - 8f);
                    dtEx5SampleRadius = 17.5f;
                    return;
                }
            }
        }
        else if (dtEx5SampleRadius == 17.5f)
        {
            DtEx5RestoreDefaultArena();
        }
    }

    internal SolverTeleporter[] DtEx5Teleporters(BozjaActor viewer)
    {
        if (!EwExHas("Prisons") || viewer.Actor.Position.Y >= -100f)
            return [];
        var pos = viewer.Actor.Position;
        for (var i = 0; i < NecronArenas.PRISONS.Length; ++i)
        {
            var c = NecronArenas.PRISONS[i];
            if (MathF.Abs(pos.X - c.X) <= 50f && MathF.Abs(pos.Z - c.Y) <= 50f)
            {
                if ((dtEx5ActiveTeleporters & (1 << i)) == 0)
                    return [];
                Vector3 P(float x, float z) => new(c.X + x, 0f, c.Y + z);
                return
                [
                    new(P(0f, -7.4f), P(-6f, -18f), 2f, false, 0f),
                    new(P(-2.5f, -20f), P(10f, -15f), 2f, false, 0f),
                    new(P(15f, -11.5f), P(19f, -2f), 2f, false, 0f),
                ];
            }
        }
        return [];
    }

    private void DtEx5ActorCreated(BozjaActor actor)
    {
        if (!actor.NativeNpc || actor.Actor.Oid != 0x490Cu) return;
        if (EwExHas("FearOfDeathAOE"))
            dtEx5FearAoes.Add((DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), Now.AddSeconds(7.8d)));
        if (EwExHas("ChokingGraspBait1"))
        {
            dtEx5GraspBait1Sources.Add(actor);
            dtEx5GraspBait1Act = Now.AddSeconds(10.5d);
        }
        if (EwExHas("ChokingGraspMM"))
            dtEx5MmGrasps.Add((DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(11.1d), dtEx5MmGraspRisky));
    }

    private void DtEx5ModelState(BozjaActor actor, byte modelState, byte animState1)
    {
        if (EwExHas("ChokingGraspBait2") && animState1 == 1 && actor.Actor.Oid == 0x490Cu)
        {
            dtEx5GraspBait2Sources.Add(actor);
            dtEx5GraspBait2Act = Now.AddSeconds(2.5d);
        }
        if (EwExHas("Aetherblight") && !dtEx5AetherRotated && dtEx5AetherRelentless && dtEx5AetherOrder.Count == 4)
        {
            var index = modelState switch { 21 => 0, 147 => 1, 65 => 2, 22 => 3, _ => -1 };
            if (index != -1)
            {
                if (index > 0)
                {
                    var rotated = new List<string>(4);
                    for (var i = 0; i < 4; ++i)
                        rotated.Add(dtEx5AetherOrder[(index + i) % 4]);
                    dtEx5AetherOrder.Clear();
                    dtEx5AetherOrder.AddRange(rotated);
                }
                var rot = actor.Actor.Rotation;
                var loc = actor.Actor.Position;
                for (var i = 0; i < 4; ++i)
                {
                    var act = Now.AddSeconds(12.4d + i * 2.8d);
                    switch (dtEx5AetherOrder[i])
                    {
                        case "Middle":
                            dtEx5AetherAoes.Add(new("Middle", DtEx5AetherRect, DungeonEncounter.QuantizedDungeonPosition(new(88f, 0f, 85f)), rot, act));
                            dtEx5AetherAoes.Add(new("Middle", DtEx5AetherRect, DungeonEncounter.QuantizedDungeonPosition(new(112f, 0f, 85f)), rot, act));
                            break;
                        case "Out":
                            dtEx5AetherAoes.Add(new("Out", DtEx5AetherCircle, DungeonEncounter.QuantizedDungeonPosition(loc), rot, act));
                            break;
                        case "In":
                            dtEx5AetherAoes.Add(new("In", DtEx5AetherDonut, DungeonEncounter.QuantizedDungeonPosition(loc), rot, act));
                            break;
                        case "Sides":
                            dtEx5AetherAoes.Add(new("Sides", DtEx5AetherRect, DungeonEncounter.QuantizedDungeonPosition(loc), rot, act));
                            break;
                    }
                }
                dtEx5AetherRotated = true;
            }
        }
    }

    private void DtEx5MapEffect(byte index, uint state)
    {
        if (EwExHas("MementoMori") && index == 0x18)
        {
            if (state == 0x00020001u)
            {
                Arena = DtEx5SplitArena;
                Center = DawntrailExtremeCatalog.DtExCenter;
                dtEx5SampleRadius = 18f;
                dtEx5MementoAoe = null;
            }
            else if (state == 0x00080004u)
            {
                DtEx5RestoreDefaultArena();
            }
        }
        if (EwExHas("Prisons") && index <= 0x07)
        {
            if (state == 0x00020001u) dtEx5ActiveTeleporters |= (byte)(1 << index);
            else if (state == 0x00080004u) dtEx5ActiveTeleporters &= (byte)~(1 << index);
        }
        if (EwExHas("MassMacabre"))
        {
            if (state == 0x00020001u && dtEx5MassAdded < 8)
            {
                (Vector3 Pos, int Soakers) tower = index switch
                {
                    0x1A => (new(91f, 0f, 88f), 3),
                    0x1B => (new(109f, 0f, 88f), 3),
                    0x1D => (new(85f, 0f, 97f), 2),
                    0x1E => (new(115f, 0f, 97f), 2),
                    0x1F => (new(85f, 0f, 103f), 2),
                    0x20 => (new(115f, 0f, 103f), 2),
                    0x22 => (new(91f, 0f, 112f), 3),
                    0x23 => (new(109f, 0f, 112f), 3),
                    _ => default,
                };
                if (tower.Soakers != 0)
                {
                    ++dtEx5MassAdded;
                    dtEx5MassTowers.Add(new(DungeonEncounter.QuantizedDungeonPosition(tower.Pos), 3f, tower.Soakers, tower.Soakers, dtEx5MassForbidden, Now.AddSeconds(23d)));
                    dtEx5MassKeys.Add(index);
                }
            }
            else if (state == 0x00080004u)
            {
                var idx = dtEx5MassKeys.IndexOf(index);
                if (idx >= 0) { dtEx5MassTowers.RemoveAt(idx); dtEx5MassKeys.RemoveAt(idx); }
            }
        }
    }

    private void DtEx5Director(uint command, uint param1, uint param2)
    {
        if (command == 0x80000029u && EwExHas("Wipe"))
        {
            dtEx5Wiped = true;
            Active = false;
            wipeInProgress = true;
            ClearEndwalkerExtreme();
            return;
        }
        if (command == 0x8000000Cu && param2 == 0u && EwExHas("Intermission"))
            dtEx5IntermissionStarted = true;
        if (command == 0x8000000Du && param1 == 0x2u && EwExHas("GrandCrossArenaChange"))
        {
            Arena = DtEx5CircleArena;
            Center = DawntrailExtremeCatalog.DtExCenter;
            dtEx5SampleRadius = 9f;
            dtEx5GcArenaAoe = null;
        }
    }

    private void DtEx5Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (status.Id == 4683u && (onlyRule == null || onlyRule.Component == "Prisons") && EwExHas("Prisons"))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64)
            {
                if (gain) { dtEx5DoomedMask |= 1UL << slot; ++dtEx5NumDooms; }
                else dtEx5DoomedMask &= ~(1UL << slot);
            }
        }
        if (status.Id == 3464u && (onlyRule == null || onlyRule.Component == "Slow") && EwExHas("Slow"))
        {
            if (gain)
            {
                if (!dtEx5SlowAffected.Contains(actor)) dtEx5SlowAffected.Add(actor);
            }
            else
            {
                dtEx5SlowPending.Add(actor);
            }
        }
        if (status.Id == 2941u && !gain && (onlyRule == null || onlyRule.Component == "MassMacabre") && EwExHas("MassMacabre"))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64)
            {
                dtEx5MassForbidden &= ~(1UL << slot);
                for (var i = 0; i < dtEx5MassTowers.Count; ++i)
                    dtEx5MassTowers[i] = dtEx5MassTowers[i] with { ForbiddenMask = dtEx5MassForbidden };
            }
        }
    }

    private void DtEx5Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule)
    {
        if (lost) return;
        if ((onlyRule == null || onlyRule.Component == "GrandCrossRect") && EwExHas("GrandCrossRect"))
        {
            var offset = source.Actor.Oid switch
            {
                0x4949u => 41f * MathConstants.DegToRad,
                0x4914u => -153f * MathConstants.DegToRad,
                _ => 0f,
            };
            if (offset != 0f)
            {
                var origin = Center;
                var rot = SbExAngleFromDirection(origin.X - source.Actor.Position.X, origin.Z - source.Actor.Position.Z) + offset;
                var act = Now.AddSeconds(source.Actor.Oid == 0x4949u ? 7.6d : 5.6d);
                dtEx5GcRects.Add((true, origin, rot, act));
                if (dtEx5GcRects.Count > 1 && dtEx5GcRects[0].Activation > dtEx5GcRects[1].Activation)
                    (dtEx5GcRects[0], dtEx5GcRects[1]) = (dtEx5GcRects[1], dtEx5GcRects[0]);
            }
        }
        if ((onlyRule == null || onlyRule.Component == "Invitation") && EwExHas("Invitation") && source.Actor.Oid == 0x49DDu)
            dtEx5InvAoes.Add((DungeonEncounter.QuantizedDungeonPosition(source.Actor.Position), source.Actor.Rotation, Now.AddSeconds(12.3d), false));
    }

    private void DtEx5Icon(BozjaActor actor, uint icon, ulong target)
    {
        if (icon == 614u && EwExHas("TheEndsEmbrace"))
            dtEx5EndsSpreads.Add(new(actor, 3f, Now.AddSeconds(4.1d)));
        if (icon == 611u && EwExHas("Shock"))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64)
            {
                dtEx5GcShockForbidden |= 1UL << slot;
                for (var i = 0; i < dtEx5GcShocks.Count; ++i)
                    dtEx5GcShocks[i] = dtEx5GcShocks[i] with { ForbiddenMask = dtEx5GcShockForbidden };
            }
        }
        if (EwExHas("Aetherblight") && icon is >= 604u and <= 607u)
        {
            var kind = icon switch { 604u => "Out", 605u => "In", 606u => "Middle", _ => "Sides" };
            dtEx5AetherOrder.Add(kind);
            if (!dtEx5AetherRelentless)
            {
                var shape = icon switch { 604u => DtEx5AetherCircle, 605u => DtEx5AetherDonut, _ => DtEx5AetherRect };
                var act = Now.AddSeconds(12.4d);
                if (icon != 606u)
                    dtEx5AetherAoes.Add(new(kind, shape, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, act));
                else
                {
                    dtEx5AetherAoes.Add(new(kind, shape, DungeonEncounter.QuantizedDungeonPosition(new(88f, 0f, 85f)), actor.Actor.Rotation, act));
                    dtEx5AetherAoes.Add(new(kind, shape, DungeonEncounter.QuantizedDungeonPosition(new(112f, 0f, 85f)), actor.Actor.Rotation, act));
                }
            }
        }
    }

    private bool StartDtEx5Rule(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } cast) return false;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "BlueShockwave":
                if (aid == 44592u)
                {
                    dtEx5BlueSource = actor;
                    if (Actors.GetValueOrDefault(actor.Actor.TargetId) is { } t)
                    {
                        dtEx5BlueBaits.Add(new(actor, t, DtEx5BlueShockwaveCone, AllianceRaidwideActivation(actor, 1.2d)));
                        dtEx5BlueBaits.Add(new(actor, t, DtEx5BlueShockwaveCone, AllianceRaidwideActivation(actor, 5.2d)));
                    }
                }
                else if (aid == 44593u)
                {
                    dtEx5BlueCasts = 0;
                    dtEx5BluePrevTarget = cast.TargetId;
                }
                return true;
            case "FearOfDeath":
            case "GrandCross":
            case "GrandCrossRW":
                if (rule.Component == "FearOfDeath" && aid == 44550u)
                    dtEx5FearRwActivation = AllianceRaidwideActivation(actor);
                else if (rule.Component == "GrandCross" && aid == 44568u)
                    dtEx5GrandCrossActivation = AllianceRaidwideActivation(actor);
                else if (rule.Component == "GrandCrossRW" && aid == 44570u)
                    dtEx5GcRwActivation = AllianceRaidwideActivation(actor);
                return true;
            case "DarknessOfEternity":
                if (aid == 44580u) dtEx5DarknessActivation = AllianceRaidwideActivation(actor, 6.4d);
                return true;
            case "NeutronRing":
                if (aid == 44575u) dtEx5NeutronActivation = AllianceRaidwideActivation(actor, 2.6d);
                return true;
            case "ColdGripExistentialDread":
                if (aid == 44612u)
                {
                    dtEx5ColdGrips.Add((DtEx5ColdGripRect1, cast.Location with { Y = 0f }, cast.Rotation ?? actor.Actor.Rotation, AllianceRaidwideActivation(actor)));
                    if (dtEx5ColdOffset != 0f && dtEx5ColdGrips.Count == 2)
                        dtEx5ColdGrips.Add((DtEx5ColdGripRect2, new(100f + dtEx5ColdOffset + (dtEx5ColdOffset > 0f ? 1f : -1f), 0f, 85f), cast.Rotation ?? actor.Actor.Rotation, AllianceRaidwideActivation(actor, 1.6d)));
                }
                else if (aid is 44553u or 44554u)
                {
                    dtEx5ColdOffset = aid == 44553u ? 6f : -6f;
                    if (dtEx5ColdGrips.Count == 2)
                        dtEx5ColdGrips.Add((DtEx5ColdGripRect2, new(100f + dtEx5ColdOffset + (dtEx5ColdOffset > 0f ? 1f : -1f), 0f, 85f), cast.Rotation ?? actor.Actor.Rotation, AllianceRaidwideActivation(actor, 2.6d)));
                }
                return true;
            case "MementoMori":
                if (aid is 44566u or 44565u)
                    dtEx5MementoAoe = (cast.Location with { Y = 0f }, cast.Rotation ?? actor.Actor.Rotation, AllianceRaidwideActivation(actor));
                return true;
            case "SmiteOfGloom":
                if (aid is 44566u or 44565u)
                {
                    var act = Now.AddSeconds(7.1d);
                    foreach (var (_, p) in SbExLivingParty())
                        dtEx5SmiteSpreads.Add(new(p, 10f, act));
                }
                return true;
            case "ChokingGraspMM":
                if (!dtEx5MmGraspRisky && aid == 44567u)
                {
                    for (var i = 0; i < dtEx5MmGrasps.Count; ++i)
                    {
                        var g = dtEx5MmGrasps[i];
                        if (DistanceSquared(g.Origin, actor.Actor.Position) <= 1f)
                        {
                            dtEx5MmGrasps[i] = (cast.Location with { Y = 0f }, cast.Rotation ?? actor.Actor.Rotation, AllianceRaidwideActivation(actor), true);
                            break;
                        }
                    }
                }
                return true;
            case "ChokingGraspBait2":
                if (aid == 44567u) ++dtEx5GraspBait2Casts;
                return true;
            case "Aetherblight":
                if (aid == 44564u) dtEx5AetherRelentless = true;
                return true;
            case "Shockwave":
                if (aid is 44557u or 45167u)
                {
                    var act = AllianceRaidwideActivation(actor, aid == 44557u ? 1.4d : 9.8d);
                    if (Primary != null)
                        foreach (var (_, p) in SbExLivingParty(true))
                            if (EwExTank(p))
                                dtEx5ShockwaveBaits.Add(new(Primary, p, DtEx5ShockwaveCone, act));
                }
                else if (aid is 44558u or 45168u)
                {
                    var act = AllianceRaidwideActivation(actor, aid == 44558u ? 1.4d : 9.8d);
                    if (Primary != null)
                        foreach (var (_, p) in SbExLivingParty(true))
                            if (EwExSupport(p))
                                dtEx5ShockwaveBaits.Add(new(Primary, p, DtEx5ShockwaveCone, act));
                }
                return true;
            case "GrandCrossArenaChange":
                if (aid == 44604u) dtEx5GcArenaAoe = AllianceRaidwideActivation(actor, 1.1d);
                return true;
            case "GrandCrossRect":
                if (aid == 44569u && dtEx5GcRects.Count != 0)
                    dtEx5GcRects[0] = (false, cast.Location with { Y = 0f }, cast.Rotation ?? actor.Actor.Rotation, AllianceRaidwideActivation(actor));
                return true;
            case "GrandCrossSpread":
                if (aid == 44572u && Actors.GetValueOrDefault(cast.TargetId) is { } gcTarget)
                    dtEx5GcSpreads.Add(new(gcTarget, 3f, AllianceRaidwideActivation(actor)));
                return true;
            case "Shock":
                if (aid == 44573u)
                    dtEx5GcShocks.Add(new(cast.Location with { Y = 0f }, 3f, 1, 1, dtEx5GcShockForbidden, AllianceRaidwideActivation(actor)));
                return true;
            case "MutedStruggle":
                if (aid == 44578u && Actors.GetValueOrDefault(cast.TargetId) is { } mutedTarget)
                    dtEx5MutedBaits.Add(new(actor, mutedTarget, DtEx5ChokingRect, AllianceRaidwideActivation(actor)));
                return true;
            case "ChokingGraspTB":
                if (aid == 44587u && Actors.GetValueOrDefault(cast.TargetId) is { } tbTarget)
                    dtEx5GraspTbBaits.Add(new(actor, tbTarget, DtEx5ChokingRect, AllianceRaidwideActivation(actor)));
                return true;
            case "ChokingGraspHealer":
                if (aid == 44590u && Actors.GetValueOrDefault(cast.TargetId) is { } hTarget)
                    dtEx5GraspHealerBaits.Add(new(actor, hTarget, DtEx5ChokingRect, AllianceRaidwideActivation(actor)));
                return true;
            case "ChillingFingers":
                if (aid == 44589u && Actors.GetValueOrDefault(cast.TargetId) is { } cTarget)
                    dtEx5ChillingBaits.Add(new(actor, cTarget, DtEx5ChokingRect, AllianceRaidwideActivation(actor)));
                return true;
            case "MassMacabre":
                if (aid == 44595u)
                {
                    dtEx5MassTowers.Add(new(DungeonEncounter.QuantizedDungeonPosition(new(100f, 0f, 94f)), 3f, 4, 4, dtEx5MassForbidden, Now.AddSeconds(6.1d)));
                    dtEx5MassKeys.Add(0x1Cul);
                    dtEx5MassTowers.Add(new(DungeonEncounter.QuantizedDungeonPosition(new(100f, 0f, 106f)), 3f, 4, 4, dtEx5MassForbidden, Now.AddSeconds(6.1d)));
                    dtEx5MassKeys.Add(0x21ul);
                }
                return true;
            case "SpreadingFearEnrage":
            case "SpreadingFearInterrupt":
                return true;
        }
        return false;
    }

    private bool FinishDtEx5Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "FearOfDeath":
                if (aid == 44550u) dtEx5FearRwActivation = null;
                return true;
            case "FearOfDeathAOE":
                if (aid == 44551u) ++dtEx5FearCasts;
                return true;
            case "ColdGripExistentialDread":
                if (aid is 44612u or 44555u)
                {
                    ++dtEx5ColdCasts;
                    var count = dtEx5ColdGrips.Count;
                    if (count != 0)
                    {
                        dtEx5ColdGrips.RemoveAt(0);
                        if (count == 2)
                        {
                            var last = dtEx5ColdGrips[0];
                            dtEx5ColdGrips[0] = last with { Origin = DungeonEncounter.QuantizedDungeonPosition(new(100f + dtEx5ColdOffset, 0f, 85f)) };
                        }
                    }
                }
                return true;
            case "MementoMori":
                if (aid is 44566u or 44565u) ++dtEx5MementoCasts;
                return true;
            case "ChokingGraspMM":
                if (aid == 44567u) ++dtEx5MmGraspCasts;
                return true;
            case "Aetherblight":
                if (aid is 44608u or 45185u or 45183u or 45184u)
                {
                    ++dtEx5AetherCasts;
                    if (dtEx5AetherAoes.Count != 0) dtEx5AetherAoes.RemoveAt(0);
                    var isSides = aid == 44608u;
                    if ((!dtEx5AetherSidesRemoved && isSides || !isSides) && dtEx5AetherOrder.Count != 0)
                    {
                        dtEx5AetherOrder.RemoveAt(0);
                        if (isSides) dtEx5AetherSidesRemoved = true;
                    }
                }
                return true;
            case "GrandCross":
                if (aid == 44568u) { dtEx5GrandCrossActivation = null; ++dtEx5GcCasts; }
                return true;
            case "GrandCrossBait":
                if (aid == 44571u) ++DtEx5GcBaitCasts;
                return false;
            case "CircleOfLives":
                if (aid == 44600u) ++DtEx5CircleCasts;
                return false;
            case "GrandCrossRect":
                if (aid == 44569u)
                {
                    ++dtEx5GcRectCasts;
                    if (dtEx5GcRects.Count != 0) dtEx5GcRects.RemoveAt(0);
                }
                return true;
            case "GrandCrossSpread":
                if (aid == 44572u) dtEx5GcSpreads.Clear();
                return true;
            case "Shock":
                if (aid == 44573u) { dtEx5GcShocks.Clear(); dtEx5GcShockForbidden = 0; }
                return true;
            case "GrandCrossProx":
                if (aid == 44570u) ++dtEx5GcProxCasts;
                return false;
            case "GrandCrossRW":
                if (aid == 44570u) dtEx5GcRwActivation = null;
                return true;
            case "MassMacabre":
                if (aid is 44566u or 44565u)
                {
                    var max = Math.Min(dtEx5MassTowers.Count - 1, 2);
                    for (var i = max; i >= 0; --i)
                        if (dtEx5MassKeys[i] is 0x1Cul or 0x21ul)
                        { dtEx5MassTowers.RemoveAt(i); dtEx5MassKeys.RemoveAt(i); }
                }
                return true;
            case "Invitation":
                if (aid == 44818u)
                {
                    ++dtEx5InvCasts;
                    if (dtEx5InvAoes.Count != 0) dtEx5InvAoes.RemoveAt(0);
                }
                return true;
        }
        return false;
    }

    private void DtEx5Effect(BozjaActor caster, uint action, ulong target, IReadOnlyList<ulong>? targets)
    {
        if (action == 44593u && EwExHas("BlueShockwave"))
        {
            ++dtEx5BlueCasts;
            dtEx5BluePrevTarget = target == caster.Actor.Id && targets is { Count: > 0 } ? targets[0] : target;
            if (dtEx5BlueBaits.Count != 0) dtEx5BlueBaits.RemoveAt(0);
        }
        if (action == 44552u && EwExHas("ChokingGraspBait1"))
            ++dtEx5GraspBait1Casts;
        if (action == 44598u && EwExHas("TheEndsEmbrace"))
        {
            var idx = dtEx5EndsSpreads.FindIndex(s => s.Target.Actor.Id == target);
            if (idx >= 0) { ++dtEx5EndsFinishedSpreads; dtEx5EndsSpreads.RemoveAt(idx); }
        }
        if (action == 44602u && EwExHas("SmiteOfGloom"))
            ++dtEx5SmiteCasts;
        if (action is 44559u or 44560u && EwExHas("Shockwave"))
            ++dtEx5ShockwaveCasts;
        if (action == 44576u && EwExHas("NeutronRing"))
        {
            dtEx5NeutronActivation = null;
            ++dtEx5NeutronCasts;
        }
        if (action == 44581u && EwExHas("DarknessOfEternity"))
        {
            dtEx5DarknessActivation = null;
            ++dtEx5DarknessCasts;
        }
        if (action == 44578u && EwExHas("MutedStruggle"))
            dtEx5MutedBaits.RemoveAll(b => b.Source.Actor.Id == caster.Actor.Id);
        if (action == 44587u && EwExHas("ChokingGraspTB"))
            dtEx5GraspTbBaits.RemoveAll(b => b.Source.Actor.Id == caster.Actor.Id);
        if (action == 44590u && EwExHas("ChokingGraspHealer"))
            dtEx5GraspHealerBaits.RemoveAll(b => b.Source.Actor.Id == caster.Actor.Id);
        if (action == 44589u && EwExHas("ChillingFingers"))
            dtEx5ChillingBaits.RemoveAll(b => b.Source.Actor.Id == caster.Actor.Id);
        if (action == 44819u && EwExHas("MassMacabre"))
        {
            if (targets != null)
                for (var i = 0; i < targets.Count; ++i)
                    if (Actors.GetValueOrDefault(targets[i]) is { } ta && SbExSlot(ta) is >= 0 and < 64 and var s)
                        dtEx5MassForbidden |= 1UL << s;
            for (var i = 0; i < dtEx5MassTowers.Count; ++i)
                dtEx5MassTowers[i] = dtEx5MassTowers[i] with { ForbiddenMask = dtEx5MassForbidden };
            var idx = dtEx5MassTowers.FindIndex(t => DistanceSquared(t.Position, caster.Actor.Position) <= 1f);
            if (idx >= 0) { dtEx5MassTowers.RemoveAt(idx); dtEx5MassKeys.RemoveAt(idx); }
        }
    }

    private (int Count, bool FirstDanger, bool SecondDanger) DtEx5AetherWindow()
    {
        var count = dtEx5AetherAoes.Count;
        if (!dtEx5AetherShow || count == 0) return (0, false, false);
        var aoe0 = dtEx5AetherAoes[0];
        var shape = aoe0.Kind;
        int index;
        if (count > 2)
        {
            var aoe1 = dtEx5AetherAoes[1];
            var aoe2 = dtEx5AetherAoes[2];
            if (shape is "Middle" or "Sides")
            {
                if (aoe1.Kind is "Middle" or "Sides")
                {
                    if (aoe2.Kind is "Middle" or "Sides")
                        index = aoe0.Activation == aoe1.Activation ? 2 : 1;
                    else
                        index = 3;
                }
                else index = 2;
            }
            else if ((shape is "Out" or "In") && aoe1.Kind is "Middle" or "Sides")
            {
                if (aoe2.Kind is "Middle" or "Sides")
                {
                    if (count > 3 && dtEx5AetherAoes[3].Activation == aoe2.Activation) index = 2;
                    else index = 3;
                }
                else index = 2;
            }
            else index = 1;
        }
        else if (count == 2)
        {
            var aoe1 = dtEx5AetherAoes[1];
            if (((shape is "Out" or "In") && aoe1.Kind is "Middle" or "Sides")
                || (shape is "Middle" or "Sides" && aoe1.Kind is "Middle" or "Sides" or "Out" or "In"))
                index = 2;
            else index = 1;
        }
        else index = count;

        var d0 = false;
        var d1 = false;
        if (index > 1)
        {
            var compare = dtEx5AetherAoes[0].Activation != dtEx5AetherAoes[1].Activation;
            if (compare || index > 2) d0 = true;
            if (!compare && index > 2) d1 = true;
        }
        return (index, d0, d1);
    }

    private IEnumerable<EwExBait> DtEx5GraspBaitList(List<BozjaActor> sources, DateTime activation)
    {
        if (activation == default || sources.Count == 0) yield break;
        var party = SbExLivingParty(true).Select(p => p.Actor).ToArray();
        foreach (var src in sources)
        {
            BozjaActor? closest = null;
            var bestSq = float.MaxValue;
            foreach (var p in party)
            {
                var sq = DistanceSquared(p.Actor.Position, src.Actor.Position);
                if (sq < bestSq) { bestSq = sq; closest = p; }
            }
            if (closest != null) yield return new(src, closest, DtEx5ChokingRect, activation);
        }
    }

    private IEnumerable<BozjaAoe> DtEx5Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BlueShockwave": return EwExBaitVisible(viewer, rule, dtEx5BlueBaits, false);
            case "FearOfDeathAOE": return dtEx5FearAoes.Select(a => new BozjaAoe(EwExMakeCast(rule, Primary!, DtEx5FearCircle, a.Origin, 0f, a.Activation), false));
            case "ChokingGraspBait1": return EwExBaitVisible(viewer, rule, DtEx5GraspBaitList(dtEx5GraspBait1Sources, dtEx5GraspBait1Act), false);
            case "ChokingGraspBait2": return EwExBaitVisible(viewer, rule, DtEx5GraspBaitList(dtEx5GraspBait2Sources, dtEx5GraspBait2Act), false);
            case "ColdGripExistentialDread": return dtEx5ColdGrips.Select(a => new BozjaAoe(EwExMakeCast(rule, Primary!, a.Shape, a.Origin, a.Rotation, a.Activation), false));
            case "MementoMori": return dtEx5MementoAoe is { } mm ? [new(EwExMakeCast(rule, Primary!, DtEx5MementoRect, mm.Origin, mm.Rotation, mm.Activation), false)] : [];
            case "ChokingGraspMM": return dtEx5MmGrasps.Select(a => new BozjaAoe(EwExMakeCast(rule, Primary!, DtEx5ChokingRect, a.Origin, a.Rotation, a.Activation), false, a.Risky));
            case "Aetherblight":
                {
                    var (cnt, d0, d1) = DtEx5AetherWindow();
                    var res = new List<BozjaAoe>(cnt);
                    for (var i = 0; i < cnt; ++i)
                    {
                        var a = dtEx5AetherAoes[i];
                        var danger = (i == 0 && d0) || (i == 1 && d1);
                        res.Add(new(EwExMakeCast(rule, Primary!, a.Shape, a.Origin, a.Rotation, a.Activation), danger));
                    }
                    return res;
                }
            case "Shockwave": return EwExBaitVisible(viewer, rule, dtEx5ShockwaveBaits, false);
            case "GrandCrossArenaChange": return dtEx5GcArenaAoe is { } gca ? [new(EwExMakeCast(rule, Primary!, DtEx5GcDonut, DawntrailExtremeCatalog.DtExCenter, 0f, gca), false)] : [];
            case "GrandCrossRect": return dtEx5GcRects.Select(a => new BozjaAoe(EwExMakeCast(rule, Primary!, a.Predict ? DtEx5GcRectPredict : DtEx5GcRect, a.Origin, a.Rotation, a.Activation), false));
            case "Shock": return EwExTowersVisible(viewer, rule, dtEx5GcShocks);
            case "MutedStruggle": return EwExBaitVisible(viewer, rule, dtEx5MutedBaits, false);
            case "ChokingGraspTB": return EwExBaitVisible(viewer, rule, dtEx5GraspTbBaits, false);
            case "ChokingGraspHealer": return EwExBaitVisible(viewer, rule, dtEx5GraspHealerBaits, false);
            case "ChillingFingers": return EwExBaitVisible(viewer, rule, dtEx5ChillingBaits, false);
            case "Invitation":
                {
                    if (!dtEx5InvShow || dtEx5InvAoes.Count == 0) return [];
                    var max = Math.Min(2, dtEx5InvAoes.Count);
                    var res = new List<BozjaAoe>(max);
                    for (var i = 0; i < max; ++i)
                    {
                        var a = dtEx5InvAoes[i];
                        res.Add(new(EwExMakeCast(rule, Primary!, DtEx5InvitationRect, a.Origin, a.Rotation, a.Activation), a.Danger));
                    }
                    return res;
                }
            case "MassMacabre": return EwExTowersVisible(viewer, rule, dtEx5MassTowers);
            default: return [];
        }
    }

    private IEnumerable<BozjaHint> DtEx5Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BlueShockwave":
                if (dtEx5BlueSource != null && dtEx5BlueSource.Actor.TargetId == dtEx5BluePrevTarget && EwExTank(viewer))
                    yield return new(dtEx5BluePrevTarget != viewer.Actor.Id ? "Provoke!" : "Pass aggro!", true);
                foreach (var h in EwExBaitHints(viewer, dtEx5BlueBaits, false, 0UL)) yield return h;
                yield break;
            case "ChokingGraspBait1":
                foreach (var h in EwExBaitHints(viewer, DtEx5GraspBaitList(dtEx5GraspBait1Sources, dtEx5GraspBait1Act), false, 0UL)) yield return h;
                yield break;
            case "ChokingGraspBait2":
                foreach (var h in EwExBaitHints(viewer, DtEx5GraspBaitList(dtEx5GraspBait2Sources, dtEx5GraspBait2Act), false, 0UL)) yield return h;
                yield break;
            case "TheEndsEmbrace":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dtEx5EndsSpreads)) yield return h;
                yield break;
            case "SmiteOfGloom":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dtEx5SmiteSpreads)) yield return h;
                yield break;
            case "Shockwave":
                foreach (var h in EwExBaitHints(viewer, dtEx5ShockwaveBaits, false, 0UL, "Bait away from raid!")) yield return h;
                yield break;
            case "GrandCrossSpread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dtEx5GcSpreads)) yield return h;
                yield break;
            case "Shock":
                foreach (var h in EwExTowersHints(viewer, dtEx5GcShocks)) yield return h;
                yield break;
            case "MutedStruggle":
                foreach (var h in EwExBaitHints(viewer, dtEx5MutedBaits, false, 0UL)) yield return h;
                yield break;
            case "ChokingGraspTB":
                foreach (var h in EwExBaitHints(viewer, dtEx5GraspTbBaits, false, 0UL)) yield return h;
                yield break;
            case "ChokingGraspHealer":
                foreach (var h in EwExBaitHints(viewer, dtEx5GraspHealerBaits, false, 0UL)) yield return h;
                yield break;
            case "ChillingFingers":
                foreach (var h in EwExBaitHints(viewer, dtEx5ChillingBaits, false, 0UL)) yield return h;
                yield break;
            case "Slow":
                if (dtEx5SlowAffected.Count != 0)
                {
                    if (dtEx5SlowAffected.Contains(viewer))
                        yield return new(viewer.Actor.ClassJob is 6 or 24 or 28 or 33 or 40 or 5 or 23 ? "Cleanse yourself! (Slow)." : "You were slowed! Get cleansed fast.", true);
                    else if (viewer.Actor.ClassJob is 6 or 24 or 28 or 33 or 40 or 5 or 23)
                        foreach (var a in dtEx5SlowAffected)
                            yield return new($"Cleanse {a.Actor.Name}! (Slow)", true);
                }
                yield break;
            case "MassMacabre":
                foreach (var h in EwExTowersHints(viewer, dtEx5MassTowers)) yield return h;
                yield break;
        }
    }

    private IEnumerable<string> DtEx5GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Aetherblight":
                if (dtEx5AetherOrder.Count > 0)
                    yield return "Order: " + string.Join(" -> ", dtEx5AetherOrder);
                yield break;
            case "SpreadingFearEnrage":
                {
                    var caster = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.RawCast?.ActionId == 44585u);
                    if (caster?.RawCast is { } c)
                    {
                        var rem = Math.Max(0f, BurnRawTotal(c) - caster.RawElapsed);
                        yield return $"Enrage! {rem:f1}s left";
                    }
                    yield break;
                }
            case "SpreadingFearInterrupt":
                if (DtEx5InterruptTargets().Any())
                    yield return "Interrupt!";
                yield break;
            case "FearOfDeath":
                if (dtEx5FearRwActivation != null) yield return "Raidwide";
                yield break;
            case "GrandCross":
                if (dtEx5GrandCrossActivation != null) yield return "Raidwide";
                yield break;
            case "GrandCrossRW":
                if (dtEx5GcRwActivation != null) yield return "Raidwide";
                yield break;
            case "NeutronRing":
                if (dtEx5NeutronActivation != null) yield return "Raidwide";
                yield break;
            case "DarknessOfEternity":
                if (dtEx5DarknessActivation != null) yield return "Raidwide";
                yield break;
            case "MutedStruggle":
                if (dtEx5MutedBaits.Count != 0) yield return "Tankbuster cleave";
                yield break;
            case "ChokingGraspTB":
                if (dtEx5GraspTbBaits.Count != 0) yield return "Tankbuster cleave";
                yield break;
        }
    }

    private IEnumerable<BozjaZone> DtEx5Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BlueShockwave": return EwExBaitNavigation(viewer, rule, dtEx5BlueBaits, false);
            case "FearOfDeathAOE": return dtEx5FearAoes.Select((a, i) => new BozjaZone($"dtex5/fear/{i}", rule.Component, a.Activation, DtEx5FearCircle, a.Origin, 0f));
            case "ChokingGraspBait1": return EwExBaitNavigation(viewer, rule, DtEx5GraspBaitList(dtEx5GraspBait1Sources, dtEx5GraspBait1Act), false);
            case "ChokingGraspBait2": return EwExBaitNavigation(viewer, rule, DtEx5GraspBaitList(dtEx5GraspBait2Sources, dtEx5GraspBait2Act), false);
            case "TheEndsEmbrace": return EwExUniformStackSpreadNavigation(viewer, rule, [], dtEx5EndsSpreads);
            case "ColdGripExistentialDread": return dtEx5ColdGrips.Select((a, i) => new BozjaZone($"dtex5/cold/{i}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation));
            case "MementoMori": return dtEx5MementoAoe is { } mm ? [new("dtex5/mm", rule.Component, mm.Activation, DtEx5MementoRect, mm.Origin, mm.Rotation)] : [];
            case "SmiteOfGloom": return EwExUniformStackSpreadNavigation(viewer, rule, [], dtEx5SmiteSpreads);
            case "ChokingGraspMM": return dtEx5MmGrasps.Where(a => a.Risky).Select((a, i) => new BozjaZone($"dtex5/cmm/{i}", rule.Component, a.Activation, DtEx5ChokingRect, a.Origin, a.Rotation));
            case "Aetherblight":
                {
                    var (cnt, _, _) = DtEx5AetherWindow();
                    var list = new List<BozjaZone>(cnt + 1);
                    for (var i = 0; i < cnt; ++i)
                    {
                        var a = dtEx5AetherAoes[i];
                        list.Add(new($"dtex5/aether/{i}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation));
                    }
                    if (dtEx5AetherShow && dtEx5AetherAoes.Count > 1 && dtEx5AetherAoes[1].Kind == "In")
                        list.Add(new("dtex5/aether/inv", rule.Component, dtEx5AetherAoes[0].Activation, new SbExInvertedCircleSdfTemplate(dtEx5AetherAoes[1].Origin, 21f), dtEx5AetherAoes[1].Origin, 0f));
                    return list;
                }
            case "Shockwave": return EwExBaitNavigation(viewer, rule, dtEx5ShockwaveBaits, false);
            case "GrandCrossArenaChange": return dtEx5GcArenaAoe is { } gca ? [new("dtex5/gc/arena", rule.Component, gca, DtEx5GcDonut, DawntrailExtremeCatalog.DtExCenter, 0f)] : [];
            case "GrandCrossRect": return dtEx5GcRects.Select((a, i) => new BozjaZone($"dtex5/gc/rect/{i}", rule.Component, a.Activation, a.Predict ? DtEx5GcRectPredict : DtEx5GcRect, a.Origin, a.Rotation));
            case "GrandCrossSpread": return EwExUniformStackSpreadNavigation(viewer, rule, [], dtEx5GcSpreads);
            case "Shock": return EwExTowersNavigation(viewer, rule, dtEx5GcShocks, "dtex5/gc/shock");
            case "MutedStruggle": return EwExBaitNavigation(viewer, rule, dtEx5MutedBaits, false);
            case "ChokingGraspTB": return EwExBaitNavigation(viewer, rule, dtEx5GraspTbBaits, false);
            case "ChokingGraspHealer": return EwExBaitNavigation(viewer, rule, dtEx5GraspHealerBaits, false);
            case "ChillingFingers": return EwExBaitNavigation(viewer, rule, dtEx5ChillingBaits, false);
            case "Prisons":
                {
                    if (viewer.Actor.Position.Y >= -100f) return [];
                    for (var i = 0; i < NecronArenas.PRISONS.Length; ++i)
                    {
                        var p = NecronArenas.PRISONS[i];
                        if (MathF.Abs(viewer.Actor.Position.X - p.X) <= 50f && MathF.Abs(viewer.Actor.Position.Z - p.Y) <= 50f && (dtEx5ActiveTeleporters & (1 << i)) != 0)
                            return [new("dtex5/prison/goal", rule.Component, default, DtEx5PrisonGoalCircle, new(p.X + 20f, 0f, p.Y), 0f, Goal: true, GoalPriority: 9)];
                    }
                    return [];
                }
            case "Invitation":
                {
                    if (!dtEx5InvShow || dtEx5InvAoes.Count == 0) return [];
                    var max = Math.Min(2, dtEx5InvAoes.Count);
                    var list = new List<BozjaZone>(max);
                    for (var i = 0; i < max; ++i)
                    {
                        var a = dtEx5InvAoes[i];
                        list.Add(new($"dtex5/inv/{i}", rule.Component, a.Activation, DtEx5InvitationRect, a.Origin, a.Rotation));
                    }
                    return list;
                }
            case "MassMacabre": return EwExTowersNavigation(viewer, rule, dtEx5MassTowers, "dtex5/mass");
            default: return [];
        }
    }

    private IEnumerable<BozjaDamage> DtEx5Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BlueShockwave": return EwExBaitDamage(dtEx5BlueBaits, true, "Tankbuster");
            case "FearOfDeath": return dtEx5FearRwActivation is { } frw ? [new(PartyMask(_ => true), frw, "Raidwide")] : [];
            case "ChokingGraspBait1": return EwExBaitDamage(DtEx5GraspBaitList(dtEx5GraspBait1Sources, dtEx5GraspBait1Act).ToArray(), true, "Raidwide");
            case "ChokingGraspBait2": return EwExBaitDamage(DtEx5GraspBaitList(dtEx5GraspBait2Sources, dtEx5GraspBait2Act).ToArray(), true, "Raidwide");
            case "TheEndsEmbrace": return EwExUniformStackSpreadDamage([], dtEx5EndsSpreads);
            case "SmiteOfGloom": return EwExUniformStackSpreadDamage([], dtEx5SmiteSpreads);
            case "GrandCross": return dtEx5GrandCrossActivation is { } gcr ? [new(PartyMask(_ => true), gcr, "Raidwide")] : [];
            case "GrandCrossSpread": return EwExUniformStackSpreadDamage([], dtEx5GcSpreads);
            case "Shock": return EwExTowersDamage(dtEx5GcShocks);
            case "GrandCrossRW": return dtEx5GcRwActivation is { } rw ? [new(PartyMask(_ => true), rw, "Raidwide")] : [];
            case "NeutronRing": return dtEx5NeutronActivation is { } nr ? [new(PartyMask(_ => true), nr, "Raidwide")] : [];
            case "DarknessOfEternity": return dtEx5DarknessActivation is { } de ? [new(PartyMask(_ => true), de, "Raidwide")] : [];
            case "MutedStruggle": return EwExBaitDamage(dtEx5MutedBaits, true, "Tankbuster");
            case "ChokingGraspTB": return EwExBaitDamage(dtEx5GraspTbBaits, true, "Tankbuster");
            case "ChokingGraspHealer": return EwExBaitDamage(dtEx5GraspHealerBaits, true, "Tankbuster");
            case "ChillingFingers": return EwExBaitDamage(dtEx5ChillingBaits, true, "Tankbuster");
            case "MassMacabre": return EwExTowersDamage(dtEx5MassTowers);
            default: return [];
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> DtEx5ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BlueShockwave": return EwExBaitOutlines(viewer, rule, dtEx5BlueBaits, false);
            case "ChokingGraspBait1": return EwExBaitOutlines(viewer, rule, DtEx5GraspBaitList(dtEx5GraspBait1Sources, dtEx5GraspBait1Act), false);
            case "ChokingGraspBait2": return EwExBaitOutlines(viewer, rule, DtEx5GraspBaitList(dtEx5GraspBait2Sources, dtEx5GraspBait2Act), false);
            case "TheEndsEmbrace": return EwExUniformStackSpreadOutlines(viewer, rule, [], dtEx5EndsSpreads);
            case "SmiteOfGloom": return EwExUniformStackSpreadOutlines(viewer, rule, [], dtEx5SmiteSpreads);
            case "Shockwave": return EwExBaitOutlines(viewer, rule, dtEx5ShockwaveBaits, false);
            case "GrandCrossSpread": return EwExUniformStackSpreadOutlines(viewer, rule, [], dtEx5GcSpreads);
            case "Shock": return EwExTowersOutlines(viewer, rule, dtEx5GcShocks);
            case "MutedStruggle": return EwExBaitOutlines(viewer, rule, dtEx5MutedBaits, false);
            case "ChokingGraspTB": return EwExBaitOutlines(viewer, rule, dtEx5GraspTbBaits, false);
            case "ChokingGraspHealer": return EwExBaitOutlines(viewer, rule, dtEx5GraspHealerBaits, false);
            case "ChillingFingers": return EwExBaitOutlines(viewer, rule, dtEx5ChillingBaits, false);
            case "MassMacabre": return EwExTowersOutlines(viewer, rule, dtEx5MassTowers);
            default: return [];
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DtEx5ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BlueShockwave": return EwExBaitImportantPlayers(dtEx5BlueBaits);
            case "ChokingGraspBait1": return EwExBaitImportantPlayers(DtEx5GraspBaitList(dtEx5GraspBait1Sources, dtEx5GraspBait1Act));
            case "ChokingGraspBait2": return EwExBaitImportantPlayers(DtEx5GraspBaitList(dtEx5GraspBait2Sources, dtEx5GraspBait2Act));
            case "Shockwave": return EwExBaitImportantPlayers(dtEx5ShockwaveBaits);
            case "MutedStruggle": return EwExBaitImportantPlayers(dtEx5MutedBaits);
            case "ChokingGraspTB": return EwExBaitImportantPlayers(dtEx5GraspTbBaits);
            case "ChokingGraspHealer": return EwExBaitImportantPlayers(dtEx5GraspHealerBaits);
            case "ChillingFingers": return EwExBaitImportantPlayers(dtEx5ChillingBaits);
            default: return [];
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> DtEx5DrawEnemies()
    {
        if (EwExHas("LimitBreakAdds"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid is 0x4911u or 0x4912u)
                    yield return (a, false, false);
        if (EwExHas("PrisonAdds"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid is 0x490Du or 0x490Fu or 0x490Eu)
                    yield return (a, false, false);
    }

    private IEnumerable<BozjaActor> DtEx5InterruptTargets()
        => EwExHas("SpreadingFearInterrupt")
            ? Actors.Values.Where(a => !a.Destroyed && a.Cast?.ActionId == 44586u)
            : [];

    internal int? DtEx5TargetPriority(BozjaActor viewer, ReplayActorState actor)
        => Active && EwExHas("LimitBreakAdds") && EwExTank(viewer)
            ? (actor.Oid == 0x4912u ? 1 : 0)
            : null;
}
