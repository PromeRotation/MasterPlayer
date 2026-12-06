using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate[] DtEx1SpikesicleShapes =
    [
        new DonutTemplate(20f, 25f),
        new DonutTemplate(25f, 30f),
        new DonutTemplate(30f, 35f),
        new DonutTemplate(35f, 40f),
        RayRectangleTemplate.Symmetric(5f, 40f),
    ];

    private static readonly GeometryTemplate DtEx1SphereCircle = new CircleTemplate(13f);
    private static readonly GeometryTemplate DtEx1StanceCone = new FanTemplate(50f, 80f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx1StanceOut = new FanTemplate(24f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx1StanceIn = new DonutTemplate(8f, 30f);
    private static readonly GeometryTemplate DtEx1ChillingCross = new DungeonCrossTemplate(40f, 2.5f);
    private static readonly GeometryTemplate DtEx1NorthernCrossRect = RayRectangleTemplate.Symmetric(25f, 60f);
    private static readonly GeometryTemplate DtEx1VolcanicCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate DtEx1MountainFireCone = new FanTemplate(40f, 330f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx1VoidzoneCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate DtEx1PlatformCell = new RectangleTemplate(10f, 10f);
    private static readonly GeometryTemplate DtEx1HailCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate DtEx1BlightedCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate DtEx1ArcaneRect = RayRectangleTemplate.Symmetric(5f, 50f);
    private static readonly GeometryTemplate DtEx1IceTalonCircle = new CircleTemplate(6f);

    private readonly Dictionary<BozjaActor, Vector3> dtEx1PreviousPositions = [];

    private readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation, bool Danger)> dtEx1Spikesicles = [];
    private int dtEx1SpikesicleCasts;
    private readonly List<(Vector3 Origin, DateTime Activation, bool Danger)> dtEx1SphereShatters = [];
    private int dtEx1SphereShatterCasts;

    private (GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)? dtEx1StanceAoe;
    private int dtEx1StanceCasts;
    private readonly List<EwExStackEntry> dtEx1CharringStacks = [];

    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> dtEx1ChillingAoes = [];
    private int dtEx1ChillingCasts;
    private (Vector3 Origin, float Rotation, DateTime Activation)? dtEx1NorthernCrossAoe;
    private int dtEx1NorthernCrossCasts;

    private (Vector3 Origin, DateTime Activation)? dtEx1VolcanicAoe;
    private int dtEx1VolcanicCasts;

    private readonly List<SbExTower> dtEx1MountainFireTowers = [];
    private ulong dtEx1MountainFireNonTanks;
    private ulong dtEx1MountainFireLastSoakers;
    private int dtEx1MountainFireCasts;
    private (Vector3 Origin, float Rotation, DateTime Activation)? dtEx1MountainFireCone;
    private int dtEx1MountainFireConeCasts;

    private readonly List<EwExStackEntry> dtEx1FireScourgeStacks = [];
    private readonly List<int> dtEx1FireScourgeRemaining = [];
    private readonly List<(ulong CasterId, DateTime Activation)> dtEx1VoidzoneByCast = [];
    private readonly List<(Vector3 Origin, DateTime Activation)> dtEx1VoidzoneByEvent = [];
    private int dtEx1VoidzoneCasts;

    private readonly DateTime[] dtEx1StayMoveActivation = new DateTime[64];
    private int dtEx1FireScourgeIceImminent;
    private int dtEx1NumActiveFreezes;

    private readonly List<EwExStackEntry> dtEx1IceScourgeStacks = [];
    private readonly List<EwExSpreadEntry> dtEx1IceScourgeSpreads = [];
    private int dtEx1IceScourgeFinishedStacks;
    private int dtEx1IceScourgeFinishedSpreads;
    private readonly List<EwExSpreadEntry> dtEx1FireIceSpreads = [];
    private int dtEx1FireIceFinishedSpreads;
    private readonly List<EwExStackEntry> dtEx1ThunderFireStacks = [];
    private int dtEx1ThunderFireFinishedStacks;
    private readonly List<EwExSpreadEntry> dtEx1ThunderIceSpreads = [];
    private int dtEx1ThunderIceCasts;

    private ulong dtEx1PlatformRequireHint;
    private ulong dtEx1PlatformRequireLevitate;
    private ulong dtEx1Levitating;

    private readonly List<(ulong CasterId, Vector3 Origin, float Rotation, DateTime Activation)> dtEx1HailCasters = [];
    private int dtEx1HailCasts;
    private readonly List<BozjaActor> dtEx1BlightedTargets = [];
    private DateTime dtEx1BlightedActivation;
    private int dtEx1BlightedCasts;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> dtEx1ArcaneAoes = [];
    private int dtEx1ArcaneCasts;

    private readonly List<EwExBait> dtEx1IceTalonBaits = [];
    private int dtEx1IceTalonCasts;

    private readonly List<SbExTower> dtEx1RuinfallTowers = [];
    private int dtEx1RuinfallTowerCasts;
    private readonly List<(ulong CasterId, Vector3 Origin, float Rotation, DateTime Activation)> dtEx1RuinfallKbs = [];
    private int dtEx1RuinfallKbCasts;

    private readonly List<BozjaActor> dtEx1Beacons = [];
    private BozjaActor? dtEx1CrySource;
    private readonly int[] dtEx1CryRoles = new int[64];
    private int dtEx1CryCasts;

    internal void BeginDtEx1Frame()
    {
        if (!IsEx1Valigarmanda) return;
        dtEx1PreviousPositions.Clear();
        foreach (var actor in Actors.Values)
            dtEx1PreviousPositions.Add(actor, actor.Actor.Position);
    }

    private void ClearDtEx1()
    {
        dtEx1PreviousPositions.Clear();
        dtEx1Spikesicles.Clear();
        dtEx1SpikesicleCasts = 0;
        dtEx1SphereShatters.Clear();
        dtEx1SphereShatterCasts = 0;
        dtEx1StanceAoe = null;
        dtEx1StanceCasts = 0;
        dtEx1CharringStacks.Clear();
        dtEx1ChillingAoes.Clear();
        dtEx1ChillingCasts = 0;
        dtEx1NorthernCrossAoe = null;
        dtEx1NorthernCrossCasts = 0;
        dtEx1VolcanicAoe = null;
        dtEx1VolcanicCasts = 0;
        dtEx1MountainFireTowers.Clear();
        dtEx1MountainFireNonTanks = 0;
        dtEx1MountainFireLastSoakers = 0;
        dtEx1MountainFireCasts = 0;
        dtEx1MountainFireCone = null;
        dtEx1MountainFireConeCasts = 0;
        dtEx1FireScourgeStacks.Clear();
        dtEx1FireScourgeRemaining.Clear();
        dtEx1VoidzoneByCast.Clear();
        dtEx1VoidzoneByEvent.Clear();
        dtEx1VoidzoneCasts = 0;
        Array.Clear(dtEx1StayMoveActivation);
        dtEx1FireScourgeIceImminent = 0;
        dtEx1NumActiveFreezes = 0;
        dtEx1IceScourgeStacks.Clear();
        dtEx1IceScourgeSpreads.Clear();
        dtEx1IceScourgeFinishedStacks = 0;
        dtEx1IceScourgeFinishedSpreads = 0;
        dtEx1FireIceSpreads.Clear();
        dtEx1FireIceFinishedSpreads = 0;
        dtEx1ThunderFireStacks.Clear();
        dtEx1ThunderFireFinishedStacks = 0;
        dtEx1ThunderIceSpreads.Clear();
        dtEx1ThunderIceCasts = 0;
        dtEx1PlatformRequireHint = 0;
        dtEx1PlatformRequireLevitate = 0;
        dtEx1Levitating = 0;
        dtEx1HailCasters.Clear();
        dtEx1HailCasts = 0;
        dtEx1BlightedTargets.Clear();
        dtEx1BlightedActivation = default;
        dtEx1BlightedCasts = 0;
        dtEx1ArcaneAoes.Clear();
        dtEx1ArcaneCasts = 0;
        dtEx1IceTalonBaits.Clear();
        dtEx1IceTalonCasts = 0;
        dtEx1RuinfallTowers.Clear();
        dtEx1RuinfallTowerCasts = 0;
        dtEx1RuinfallKbs.Clear();
        dtEx1RuinfallKbCasts = 0;
        dtEx1Beacons.Clear();
        dtEx1CrySource = null;
        Array.Clear(dtEx1CryRoles);
        dtEx1CryCasts = 0;
    }

    private void ClearDtEx1Rule(string name)
    {
        switch (name)
        {
            case "Spikesicle": dtEx1Spikesicles.Clear(); dtEx1SpikesicleCasts = 0; break;
            case "SphereShatter": dtEx1SphereShatters.Clear(); dtEx1SphereShatterCasts = 0; break;
            case "Stance": dtEx1StanceAoe = null; dtEx1StanceCasts = 0; break;
            case "CharringCataclysm": dtEx1CharringStacks.Clear(); break;
            case "ChillingCataclysm": dtEx1ChillingAoes.Clear(); dtEx1ChillingCasts = 0; break;
            case "NorthernCross": dtEx1NorthernCrossAoe = null; dtEx1NorthernCrossCasts = 0; break;
            case "VolcanicDrop": dtEx1VolcanicAoe = null; dtEx1VolcanicCasts = 0; break;
            case "MountainFire": dtEx1MountainFireTowers.Clear(); dtEx1MountainFireNonTanks = 0; dtEx1MountainFireLastSoakers = 0; dtEx1MountainFireCasts = 0; break;
            case "MountainFireCone": dtEx1MountainFireCone = null; dtEx1MountainFireConeCasts = 0; break;
            case "FireScourgeOfFire": dtEx1FireScourgeStacks.Clear(); dtEx1FireScourgeRemaining.Clear(); break;
            case "FireScourgeOfFireVoidzone": dtEx1VoidzoneByCast.Clear(); dtEx1VoidzoneByEvent.Clear(); dtEx1VoidzoneCasts = 0; break;
            case "FireScourgeOfIce": Array.Clear(dtEx1StayMoveActivation); dtEx1FireScourgeIceImminent = 0; dtEx1NumActiveFreezes = 0; break;
            case "FreezingDust": Array.Clear(dtEx1StayMoveActivation); dtEx1NumActiveFreezes = 0; break;
            case "IceScourgeOfFireIce": dtEx1IceScourgeStacks.Clear(); dtEx1IceScourgeSpreads.Clear(); dtEx1IceScourgeFinishedStacks = 0; dtEx1IceScourgeFinishedSpreads = 0; break;
            case "FireIceScourgeOfThunder": dtEx1FireIceSpreads.Clear(); dtEx1FireIceFinishedSpreads = 0; break;
            case "ThunderScourgeOfFire": dtEx1ThunderFireStacks.Clear(); dtEx1ThunderFireFinishedStacks = 0; break;
            case "ThunderScourgeOfIceThunder": dtEx1ThunderIceSpreads.Clear(); dtEx1ThunderIceCasts = 0; break;
            case "ThunderPlatform": dtEx1PlatformRequireHint = 0; dtEx1PlatformRequireLevitate = 0; dtEx1Levitating = 0; break;
            case "HailOfFeathers": dtEx1HailCasters.Clear(); dtEx1HailCasts = 0; break;
            case "BlightedBolt": dtEx1BlightedTargets.Clear(); dtEx1BlightedActivation = default; dtEx1BlightedCasts = 0; break;
            case "ArcaneLighning": dtEx1ArcaneAoes.Clear(); dtEx1ArcaneCasts = 0; break;
            case "IceTalon": dtEx1IceTalonBaits.Clear(); dtEx1IceTalonCasts = 0; break;
            case "RuinfallTower": dtEx1RuinfallTowers.Clear(); dtEx1RuinfallTowerCasts = 0; break;
            case "RuinfallKnockback": dtEx1RuinfallKbs.Clear(); dtEx1RuinfallKbCasts = 0; break;
            case "Beacons": dtEx1Beacons.Clear(); break;
            case "CalamitousCry": dtEx1CrySource = null; Array.Clear(dtEx1CryRoles); dtEx1CryCasts = 0; break;
        }
    }

    private void ReplayDtEx1Rule(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "MountainFire":
                dtEx1MountainFireNonTanks = DtEx1ComputeNonTanks();
                break;
            case "FireScourgeOfIce":
            case "FreezingDust":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Statuses.Any(s => s.Id == 3523u))
                        ++dtEx1NumActiveFreezes;
                break;
            case "ThunderPlatform":
                foreach (var (slot, a) in EwExAllSlots())
                    if (a.Actor.Statuses.Any(s => s.Id == 3974u))
                        dtEx1Levitating |= 1UL << slot;
                break;
            case "BlightedBolt":
                foreach (var (slot, _) in EwExAllSlots())
                {
                    var bit = 1UL << slot;
                    dtEx1PlatformRequireHint |= bit;
                    dtEx1PlatformRequireLevitate &= ~bit;
                }
                break;
            case "ThunderousBreath":
                foreach (var (slot, _) in EwExAllSlots())
                {
                    var bit = 1UL << slot;
                    dtEx1PlatformRequireHint |= bit;
                    dtEx1PlatformRequireLevitate |= bit;
                }
                break;
            case "SphereShatter":
                foreach (var a in Actors.Values.OrderBy(x => x.BirthOrder))
                    if (!a.Destroyed && a.Actor.Oid == 0x4492u)
                        dtEx1SphereShatters.Add((SbExQuantized(a.Actor.Position), Now.AddSeconds(6.5d), dtEx1SphereShatters.Count == 0));
                break;
            case "ChillingCataclysm":
                foreach (var a in Actors.Values.OrderBy(x => x.BirthOrder))
                    if (!a.Destroyed && a.Actor.Oid == 0x411Bu)
                        DtEx1AddChillingCataclysm(a);
                break;
            case "ArcaneLighning":
                foreach (var a in Actors.Values.OrderBy(x => x.BirthOrder))
                    if (!a.Destroyed && a.Actor.Oid == 0x4182u)
                        dtEx1ArcaneAoes.Add((SbExQuantized(a.Actor.Position), a.Actor.Rotation, Now.AddSeconds(8.6d)));
                break;
            case "Beacons":
                foreach (var a in Actors.Values.OrderBy(x => x.BirthOrder))
                    if (!a.Destroyed && a.Actor.Oid is 0x438Du or 0x438Eu or 0x438Fu)
                        dtEx1Beacons.Add(a);
                break;
            case "CalamitousCry":
                DtEx1ResetCryRoles();
                break;
        }
    }

    private ulong DtEx1ComputeNonTanks()
    {
        ulong mask = 0;
        foreach (var (slot, p) in EwExAllSlots())
            if (!EwExTank(p))
                mask |= 1UL << slot;
        return mask;
    }

    private void DtEx1ResetCryRoles()
    {
        dtEx1CrySource = null;
        Array.Clear(dtEx1CryRoles);
        foreach (var (slot, p) in EwExAllSlots())
            dtEx1CryRoles[slot] = EwExTank(p) ? 3 : 4;
    }

    private void DtEx1AddChillingCataclysm(BozjaActor actor)
    {
        var act = Now.AddSeconds(5.6d);
        var pos = SbExQuantized(actor.Actor.Position);
        dtEx1ChillingAoes.Add((pos, -0.003f * MathConstants.DegToRad, act));
        dtEx1ChillingAoes.Add((pos, 44.998f * MathConstants.DegToRad, act));
    }

    internal int DtEx1FireScourgeRemaining()
    {
        var max = 0;
        for (var i = 0; i < dtEx1FireScourgeStacks.Count; ++i)
        {
            var t = dtEx1FireScourgeStacks[i].Target;
            if (t.Destroyed || t.Actor.Dead) continue;
            if (dtEx1FireScourgeRemaining[i] > max)
                max = dtEx1FireScourgeRemaining[i];
        }
        return max;
    }

    internal bool DtEx1AnyBeaconActive => dtEx1Beacons.Any(a => !a.Destroyed && a.Actor.Targetable && !a.Actor.Dead);
    internal int DtEx1SpikesicleCasts => dtEx1SpikesicleCasts;
    internal int DtEx1SphereShatterCasts => dtEx1SphereShatterCasts;
    internal int DtEx1FireScourgeStacksCount => dtEx1FireScourgeStacks.Count;
    internal int DtEx1FireScourgeIceImminent => dtEx1FireScourgeIceImminent;
    internal int DtEx1NumActiveFreezes => dtEx1NumActiveFreezes;
    internal bool DtEx1IceScourgeActive => dtEx1IceScourgeStacks.Count != 0 || dtEx1IceScourgeSpreads.Count != 0;
    internal int DtEx1IceScourgeFinishedSpreads => dtEx1IceScourgeFinishedSpreads;
    internal int DtEx1FireIceSpreadsCount => dtEx1FireIceSpreads.Count;
    internal int DtEx1FireIceFinishedSpreads => dtEx1FireIceFinishedSpreads;
    internal int DtEx1ThunderFireStacksCount => dtEx1ThunderFireStacks.Count;
    internal int DtEx1ThunderFireFinishedStacks => dtEx1ThunderFireFinishedStacks;
    internal int DtEx1ThunderIceSpreadsCount => dtEx1ThunderIceSpreads.Count;
    internal int DtEx1ThunderIceCasts => dtEx1ThunderIceCasts;
    internal bool DtEx1VolcanicHasAoe => dtEx1VolcanicAoe != null;
    internal int DtEx1VolcanicCasts => dtEx1VolcanicCasts;
    internal int DtEx1StanceCasts => dtEx1StanceCasts;
    internal int DtEx1CharringStacksCount => dtEx1CharringStacks.Count;
    internal int DtEx1ChillingCasts => dtEx1ChillingCasts;
    internal int DtEx1MountainFireCasts => dtEx1MountainFireCasts;
    internal int DtEx1MountainFireConeCasts => dtEx1MountainFireConeCasts;
    internal bool DtEx1NorthernCrossHasAoe => dtEx1NorthernCrossAoe != null;
    internal int DtEx1NorthernCrossCasts => dtEx1NorthernCrossCasts;
    internal int DtEx1HailCasts => dtEx1HailCasts;
    internal int DtEx1BlightedCasts => dtEx1BlightedCasts;
    internal int DtEx1ArcaneAoeCount => dtEx1ArcaneAoes.Count;
    internal int DtEx1ArcaneCasts => dtEx1ArcaneCasts;
    internal int DtEx1IceTalonCasts => dtEx1IceTalonCasts;
    internal int DtEx1RuinfallTowerCasts => dtEx1RuinfallTowerCasts;
    internal int DtEx1RuinfallKbCasts => dtEx1RuinfallKbCasts;
    internal bool DtEx1HasActiveCasts(string component) => Casts.Any(c => c.Rule.Component == component);

    private void UpdateDtEx1()
    {
        if (EndwalkerExtremePhase == 0 && EndwalkerExtremeTimeline?.CurrentId == 0xB0000u && Primary?.Actor.Cast is { ActionId: var forkAid })
        {
            if (forkAid == 36817u) TransitionEwExPhase(1);
            else if (forkAid == 38339u) TransitionEwExPhase(2);
        }

        if (EwExHas("FireScourgeOfFireVoidzone") && dtEx1VoidzoneByEvent.Count != 0)
        {
            foreach (var z in Actors.Values)
            {
                if (z.Destroyed || z.Actor.Oid != 0x1E8D9Bu || z.Actor.EventState == 7) continue;
                for (var i = 0; i < dtEx1VoidzoneByEvent.Count; ++i)
                {
                    if (SbExInCircle(dtEx1VoidzoneByEvent[i].Origin, z.Actor.Position, 2f))
                    {
                        dtEx1VoidzoneByEvent.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        if (EwExHas("IceScourgeOfFireIce"))
            dtEx1IceScourgeSpreads.RemoveAll(s => s.Target.Destroyed || s.Target.Actor.Dead);
        if (EwExHas("FireIceScourgeOfThunder"))
            dtEx1FireIceSpreads.RemoveAll(s => s.Target.Destroyed || s.Target.Actor.Dead);
        if (EwExHas("ThunderScourgeOfIceThunder"))
            dtEx1ThunderIceSpreads.RemoveAll(s => s.Target.Destroyed || s.Target.Actor.Dead);
        if (EwExHas("IceTalon"))
            dtEx1IceTalonBaits.RemoveAll(b => b.Target.Destroyed || b.Target.Actor.Dead);
    }

    private void DtEx1ActorCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x4492u && EwExHas("SphereShatter"))
            dtEx1SphereShatters.Add((SbExQuantized(actor.Actor.Position), Now.AddSeconds(6.5d), dtEx1SphereShatters.Count == 0));
        else if (actor.Actor.Oid == 0x411Bu && EwExHas("ChillingCataclysm"))
            DtEx1AddChillingCataclysm(actor);
        else if (actor.Actor.Oid == 0x4182u && EwExHas("ArcaneLighning"))
            dtEx1ArcaneAoes.Add((SbExQuantized(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(8.6d)));
        else if (actor.Actor.Oid is 0x438Du or 0x438Eu or 0x438Fu && EwExHas("Beacons"))
            dtEx1Beacons.Add(actor);
    }

    private void DtEx1ActorTargetable(BozjaActor actor, bool targetable) { }

    private void DtEx1MapEffect(byte index, uint state)
    {
        if (EwExHas("Spikesicle") && state == 0x00020004u && index is >= 4 and <= 13 && Primary != null)
        {
            var shape = DtEx1SpikesicleShapes[(index - 4) >> 1];
            var odd = (index & 1) != 0;
            var x = index < 12 ? (odd ? -20f : 20f) : (odd ? 17f : -17f);
            var delay = 11.3d + 0.2d * dtEx1Spikesicles.Count;
            var pos = SbExQuantized(Primary.Actor.Position + new Vector3(x, 0f, 0f));
            dtEx1Spikesicles.Add((shape, pos, Now.AddSeconds(delay), dtEx1Spikesicles.Count == 0));
        }

        if (EwExHas("NorthernCross") && index == 0x03)
        {
            Vector3? pos = state switch
            {
                0x00200010u => new(131.487f, 0f, 107.988f),
                0x00020001u => new(116.472f, 0f, 127.977f),
                _ => null
            };
            if (pos is { } p)
                dtEx1NorthernCrossAoe = (p, -126.875f * MathConstants.DegToRad, Now.AddSeconds(9.2d));
        }

        if (EwExHas("VolcanicDrop") && index is 0x0E or 0x0F && state == 0x00200010u)
        {
            var pos = SbExQuantized(DawntrailExtremeCatalog.DtExCenter + new Vector3(index == 0x0E ? 13f : -13f, 0f, 0f));
            dtEx1VolcanicAoe = (pos, Now.AddSeconds(7.8d));
        }
    }

    private void DtEx1Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (status.Id == 3523u && (onlyRule?.Component is "FireScourgeOfIce" or "FreezingDust" || onlyRule == null && (EwExHas("FireScourgeOfIce") || EwExHas("FreezingDust"))))
        {
            if (gain) ++dtEx1NumActiveFreezes;
            else --dtEx1NumActiveFreezes;
        }
        if (status.Id == 3974u && (onlyRule?.Component == "ThunderPlatform" || onlyRule == null && EwExHas("ThunderPlatform")))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64)
            {
                if (gain) dtEx1Levitating |= 1UL << slot;
                else dtEx1Levitating &= ~(1UL << slot);
            }
        }
    }

    private void DtEx1Icon(BozjaActor actor, uint icon)
    {
        switch (icon)
        {
            case 508u:
                if (EwExHas("FireScourgeOfFire"))
                {
                    dtEx1FireScourgeStacks.Add(new(actor, 5f, Now.AddSeconds(7.1d), 4, 8, 0UL));
                    dtEx1FireScourgeRemaining.Add(3);
                }
                if (EwExHas("IceScourgeOfFireIce"))
                    dtEx1IceScourgeStacks.Add(new(actor, 5f, Now.AddSeconds(7.1d), 3, 3, 0UL));
                if (EwExHas("ThunderScourgeOfFire"))
                    dtEx1ThunderFireStacks.Add(new(actor, 5f, Now.AddSeconds(7.1d), 4, 4, 0UL));
                break;
            case 509u:
                if (EwExHas("FireScourgeOfIce"))
                {
                    var slot = SbExSlot(actor);
                    if (slot is >= 0 and < 64)
                    {
                        dtEx1StayMoveActivation[slot] = Now.AddSeconds(7d);
                        ++dtEx1FireScourgeIceImminent;
                    }
                }
                if (EwExHas("IceScourgeOfFireIce"))
                    dtEx1IceScourgeSpreads.Add(new(actor, 16f, Now.AddSeconds(7.1d)));
                if (EwExHas("ThunderScourgeOfIceThunder"))
                {
                    dtEx1ThunderIceSpreads.Add(new(actor, 8f, Now.AddSeconds(7.1d)));
                    var slot = SbExSlot(actor);
                    if (slot is >= 0 and < 64 && EwExHas("ThunderPlatform"))
                    {
                        var bit = 1UL << slot;
                        dtEx1PlatformRequireHint |= bit;
                        dtEx1PlatformRequireLevitate |= bit;
                    }
                }
                break;
            case 507u:
                if (EwExHas("FireIceScourgeOfThunder"))
                    dtEx1FireIceSpreads.Add(new(actor, 5f, Now.AddSeconds(7.1d)));
                if (EwExHas("ThunderScourgeOfIceThunder"))
                {
                    dtEx1ThunderIceSpreads.Add(new(actor, 8f, Now.AddSeconds(7.1d)));
                    var slot = SbExSlot(actor);
                    if (slot is >= 0 and < 64 && EwExHas("ThunderPlatform"))
                    {
                        var bit = 1UL << slot;
                        dtEx1PlatformRequireHint |= bit;
                        dtEx1PlatformRequireLevitate &= ~bit;
                    }
                }
                break;
            case 344u:
                if (EwExHas("IceTalon") && Primary != null)
                    dtEx1IceTalonBaits.Add(new(Primary, actor, DtEx1IceTalonCircle, Now.AddSeconds(5.1d)));
                break;
        }
    }

    private bool StartDtEx1Rule(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        switch (rule.Component)
        {
            case "Stance":
            {
                var shape = cast.ActionId switch
                {
                    36808u => DtEx1StanceCone,
                    36812u => DtEx1StanceOut,
                    36816u => DtEx1StanceIn,
                    _ => null
                };
                if (shape != null)
                    dtEx1StanceAoe = (shape, cast.Location with { Y = 0f }, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor));
                return true;
            }
            case "CharringCataclysm":
            {
                var act = AllianceRaidwideActivation(actor, 0.7f);
                foreach (var (_, p) in SbExLivingParty(true))
                    if (EwExSupport(p))
                        dtEx1CharringStacks.Add(new(p, 4f, act, 2, 2, 0UL));
                return true;
            }
            case "MountainFire":
                dtEx1MountainFireTowers.Add(new(cast.Location with { Y = 0f }, 3f, 1, 1,
                    dtEx1MountainFireNonTanks | dtEx1MountainFireLastSoakers, default));
                return true;
            case "MountainFireCone":
                if (cast.ActionId == 36889u)
                    dtEx1MountainFireCone = (cast.Location with { Y = 0f }, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor, 0.4d));
                return true;
            case "FireScourgeOfFireVoidzone":
                if (cast.ActionId == 36847u)
                    dtEx1VoidzoneByCast.Add((actor.Actor.Id, AllianceRaidwideActivation(actor)));
                return true;
            case "FreezingDust":
                if (cast.ActionId == 36848u)
                    Array.Fill(dtEx1StayMoveActivation, AllianceRaidwideActivation(actor, 1d));
                return true;
            case "HailOfFeathers":
                dtEx1HailCasters.Add((actor.Actor.Id, cast.Location with { Y = 0f }, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                if (dtEx1HailCasters.Count >= 6)
                    dtEx1HailCasters.Sort((a, b) => a.Activation.CompareTo(b.Activation));
                return true;
            case "BlightedBolt":
                if (cast.ActionId == 36833u && Actors.GetValueOrDefault(cast.TargetId) is { } target)
                {
                    dtEx1BlightedTargets.Add(target);
                    dtEx1BlightedActivation = AllianceRaidwideActivation(actor);
                }
                return true;
            case "RuinfallTower":
            {
                ulong nonTanks = 0;
                foreach (var (slot, p) in EwExAllSlots())
                    if (!EwExTank(p))
                        nonTanks |= 1UL << slot;
                dtEx1RuinfallTowers.Add(new(cast.Location with { Y = 0f }, 6f, 2, 2, nonTanks, AllianceRaidwideActivation(actor)));
                return true;
            }
            case "RuinfallKnockback":
                dtEx1RuinfallKbs.Add((actor.Actor.Id, cast.Location with { Y = 0f }, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private bool FinishDtEx1Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "MountainFire":
                dtEx1MountainFireTowers.Clear();
                return true;
            case "FireScourgeOfFireVoidzone":
                for (var i = 0; i < dtEx1VoidzoneByCast.Count; ++i)
                    if (dtEx1VoidzoneByCast[i].CasterId == actor.Actor.Id)
                    {
                        dtEx1VoidzoneByCast.RemoveAt(i);
                        break;
                    }
                return true;
            case "HailOfFeathers":
                for (var i = 0; i < dtEx1HailCasters.Count; ++i)
                    if (dtEx1HailCasters[i].CasterId == actor.Actor.Id)
                    {
                        dtEx1HailCasters.RemoveAt(i);
                        break;
                    }
                return true;
            case "BlightedBolt":
                ++dtEx1BlightedCasts;
                for (var i = 0; i < dtEx1BlightedTargets.Count; ++i)
                    if (dtEx1BlightedTargets[i].Actor.Id == spell.TargetId)
                    {
                        dtEx1BlightedTargets.RemoveAt(i);
                        break;
                    }
                return true;
            case "RuinfallTower":
                dtEx1RuinfallTowers.Clear();
                return true;
            case "RuinfallKnockback":
                for (var i = 0; i < dtEx1RuinfallKbs.Count; ++i)
                    if (dtEx1RuinfallKbs[i].CasterId == actor.Actor.Id)
                    {
                        dtEx1RuinfallKbs.RemoveAt(i);
                        break;
                    }
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private void DtEx1Effect(BozjaActor caster, uint action, ulong target, IReadOnlyList<ulong>? targets)
    {
        switch (action)
        {
            case 36853u or 36854u or 36855u or 36856u or 36857u when EwExHas("Spikesicle"):
                ++dtEx1SpikesicleCasts;
                if (dtEx1Spikesicles.Count > 0)
                {
                    var oldCount = dtEx1Spikesicles.Count;
                    dtEx1Spikesicles.RemoveAt(0);
                    if (oldCount > 2)
                        dtEx1Spikesicles[0] = dtEx1Spikesicles[0] with { Danger = true };
                }
                break;
            case 39261u when EwExHas("SphereShatter"):
                ++dtEx1SphereShatterCasts;
                if (dtEx1SphereShatters.Count > 0)
                {
                    var oldCount = dtEx1SphereShatters.Count;
                    dtEx1SphereShatters.RemoveAt(0);
                    if (oldCount > 2)
                        dtEx1SphereShatters[0] = dtEx1SphereShatters[0] with { Danger = true };
                }
                break;
            case 36808u or 36812u or 36816u when EwExHas("Stance"):
                ++dtEx1StanceCasts;
                break;
            case 36804u when EwExHas("CharringCataclysm"):
                dtEx1CharringStacks.Clear();
                break;
            case 36803u when EwExHas("ChillingCataclysm"):
                ++dtEx1ChillingCasts;
                break;
            case 36827u or 36828u when EwExHas("NorthernCross"):
                ++dtEx1NorthernCrossCasts;
                dtEx1NorthernCrossAoe = null;
                break;
            case 36838u when EwExHas("VolcanicDrop"):
                ++dtEx1VolcanicCasts;
                break;
            case 36889u when EwExHas("MountainFire"):
                ++dtEx1MountainFireCasts;
                dtEx1MountainFireLastSoakers = 0;
                if (targets is { Count: > 0 })
                {
                    foreach (var tid in targets)
                        if (Actors.GetValueOrDefault(tid) is { } tp && SbExSlot(tp) is >= 0 and < 64 and var s)
                            dtEx1MountainFireLastSoakers |= 1UL << s;
                }
                else if (target != 0 && Actors.GetValueOrDefault(target) is { } tp && SbExSlot(tp) is >= 0 and < 64 and var s)
                {
                    dtEx1MountainFireLastSoakers |= 1UL << s;
                }
                break;
            case 36890u when EwExHas("MountainFireCone"):
                ++dtEx1MountainFireConeCasts;
                dtEx1MountainFireCone = null;
                break;
            case 36847u:
                if (EwExHas("FireScourgeOfFire"))
                {
                    var idx = dtEx1FireScourgeStacks.FindIndex(s => s.Target.Actor.Id == target);
                    if (idx >= 0) --dtEx1FireScourgeRemaining[idx];
                }
                if (EwExHas("FireScourgeOfFireVoidzone"))
                {
                    ++dtEx1VoidzoneCasts;
                    var vPos = Actors.GetValueOrDefault(target)?.Actor.Position ?? caster.Cast?.Location ?? caster.Actor.Position;
                    dtEx1VoidzoneByEvent.Add((vPos with { Y = 0f }, Now.AddSeconds(0.9f)));
                }
                break;
            case 36846u when EwExHas("IceScourgeOfFireIce"):
            {
                var idx = dtEx1IceScourgeStacks.FindIndex(s => s.Target.Actor.Id == target);
                if (idx >= 0) { dtEx1IceScourgeStacks.RemoveAt(idx); ++dtEx1IceScourgeFinishedStacks; }
                else if (dtEx1IceScourgeStacks.Count != 0) { dtEx1IceScourgeStacks.RemoveAt(0); ++dtEx1IceScourgeFinishedStacks; }
                break;
            }
            case 36844u when EwExHas("IceScourgeOfFireIce"):
            {
                var idx = dtEx1IceScourgeSpreads.FindIndex(s => s.Target.Actor.Id == target);
                if (idx >= 0) { dtEx1IceScourgeSpreads.RemoveAt(idx); ++dtEx1IceScourgeFinishedSpreads; }
                else if (dtEx1IceScourgeSpreads.Count != 0) { dtEx1IceScourgeSpreads.RemoveAt(0); ++dtEx1IceScourgeFinishedSpreads; }
                break;
            }
            case 36842u when EwExHas("FireIceScourgeOfThunder"):
                ++dtEx1FireIceFinishedSpreads;
                dtEx1FireIceSpreads.Clear();
                break;
            case 36845u when EwExHas("ThunderScourgeOfFire"):
                ++dtEx1ThunderFireFinishedStacks;
                dtEx1ThunderFireStacks.Clear();
                break;
            case 36840u or 36841u when EwExHas("ThunderScourgeOfIceThunder"):
                ++dtEx1ThunderIceCasts;
                dtEx1ThunderIceSpreads.Clear();
                break;
            case 36893u or 36894u or 36895u or 36896u or 36897u or 36898u when EwExHas("HailOfFeathers"):
                ++dtEx1HailCasts;
                break;
            case 39002u when EwExHas("ArcaneLighning"):
                ++dtEx1ArcaneCasts;
                break;
            case 36859u when EwExHas("IceTalon"):
                ++dtEx1IceTalonCasts;
                if (dtEx1IceTalonBaits.Count != 0) dtEx1IceTalonBaits.RemoveAt(0);
                break;
            case 36861u when EwExHas("RuinfallTower"):
                ++dtEx1RuinfallTowerCasts;
                break;
            case 36863u when EwExHas("RuinfallKnockback"):
                ++dtEx1RuinfallKbCasts;
                break;
            case 34722u or 26708u when EwExHas("CalamitousCry"):
                dtEx1CrySource = Primary;
                if (Actors.GetValueOrDefault(target) is { } cryTarget && SbExSlot(cryTarget) is >= 0 and < 64 and var cs)
                    dtEx1CryRoles[cs] = 1;
                break;
            case 36869u when EwExHas("CalamitousCry"):
                ++dtEx1CryCasts;
                DtEx1ResetCryRoles();
                break;
        }
    }

    private (string Mode, DateTime Activation)? DtEx1SpecialMode(BozjaActor viewer)
    {
        if (!EwExHas("FireScourgeOfIce") && !EwExHas("FreezingDust")) return null;
        var slot = SbExSlot(viewer);
        if (slot is < 0 or >= 64) return null;
        var act = dtEx1StayMoveActivation[slot];
        return act == default ? null : ("Freezing", act);
    }

    private bool DtEx1ShouldShowMountainFireCone(BozjaActor viewer)
    {
        if (dtEx1MountainFireCone is not { } cone) return false;
        var slot = SbExSlot(viewer);
        if (slot >= 0)
            foreach (var t in dtEx1MountainFireTowers)
                if ((t.ForbiddenMask & (1UL << slot)) != 0)
                    return true;
        return !SbExInCircle(viewer.Actor.Position, cone.Origin, 3f);
    }

    private IEnumerable<(Vector3 Origin, DateTime Activation)> DtEx1VoidzoneInstances()
    {
        foreach (var (cid, act) in dtEx1VoidzoneByCast)
            if (Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Id == cid) is { Actor.Cast: { } cast })
            {
                var pos = (cast.TargetId != 0 ? Actors.GetValueOrDefault(cast.TargetId)?.Actor.Position : null) ?? cast.Location;
                yield return (pos with { Y = 0f }, act);
            }
        foreach (var (pos, act) in dtEx1VoidzoneByEvent)
            yield return (pos, act);
        foreach (var z in Actors.Values.OrderBy(a => a.BirthOrder))
            if (!z.Destroyed && z.Actor.Oid == 0x1E8D9Bu && z.Actor.EventState != 7)
                yield return (SbExQuantized(z.Actor.Position), default);
    }

    private IEnumerable<Vector3> DtEx1PlatformBlockedCenters(BozjaActor viewer)
    {
        var slot = SbExSlot(viewer);
        if (slot is < 0 or >= 64 || (dtEx1PlatformRequireHint & (1UL << slot)) == 0) yield break;
        var needLev = (dtEx1PlatformRequireLevitate & (1UL << slot)) != 0;
        var center = DawntrailExtremeCatalog.DtExCenter;
        for (var x = 0; x < 2; ++x)
            for (var z = 0; z < 3; ++z)
            {
                var cellLev = ((x ^ z) & 1) != 0;
                if (cellLev != needLev)
                {
                    yield return center + new Vector3(-5f - 10f * x, 0f, -10f + 10f * z);
                    yield return center + new Vector3(5f + 10f * x, 0f, -10f + 10f * z);
                }
            }
    }

    private IEnumerable<BozjaActor> DtEx1ActiveBlightedFeathers()
    {
        if (dtEx1BlightedTargets.Count == 6) yield break;
        var hasDead = false;
        for (var i = 0; i < dtEx1BlightedTargets.Count; ++i)
            if (dtEx1BlightedTargets[i].Actor.Dead) { hasDead = true; break; }
        if (!hasDead) yield break;
        for (var i = 0; i < dtEx1BlightedTargets.Count; ++i)
        {
            var t = dtEx1BlightedTargets[i];
            if (!t.Actor.Dead) yield return t;
        }
    }

    private IEnumerable<BozjaAoe> DtEx1Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (Primary == null) yield break;
        switch (rule.Component)
        {
            case "Spikesicle":
                for (var i = 0; i < dtEx1Spikesicles.Count && i < 2; ++i)
                {
                    var a = dtEx1Spikesicles[i];
                    yield return new(EwExMakeCast(rule, Primary, a.Shape, a.Origin, 0f, a.Activation), a.Danger);
                }
                yield break;
            case "SphereShatter":
                for (var i = 0; i < dtEx1SphereShatters.Count && i < 2; ++i)
                {
                    var a = dtEx1SphereShatters[i];
                    yield return new(EwExMakeCast(rule, Primary, DtEx1SphereCircle, a.Origin, 0f, a.Activation), a.Danger);
                }
                yield break;
            case "Stance":
                if (dtEx1StanceAoe is { } s)
                    yield return new(EwExMakeCast(rule, Primary, s.Shape, s.Origin, s.Rotation, s.Activation), false);
                yield break;
            case "ChillingCataclysm":
                foreach (var a in dtEx1ChillingAoes)
                    yield return new(EwExMakeCast(rule, Primary, DtEx1ChillingCross, a.Origin, a.Rotation, a.Activation), false);
                yield break;
            case "NorthernCross":
                if (dtEx1NorthernCrossAoe is { } nc && (!EwExHas("ChillingCataclysm") || dtEx1ChillingAoes.Count == 0))
                    yield return new(EwExMakeCast(rule, Primary, DtEx1NorthernCrossRect, nc.Origin, nc.Rotation, nc.Activation), false);
                yield break;
            case "VolcanicDrop":
                if (dtEx1VolcanicAoe is { } vd)
                    yield return new(EwExMakeCast(rule, Primary, DtEx1VolcanicCircle, vd.Origin, 0f, vd.Activation), false);
                yield break;
            case "MountainFire":
                foreach (var a in EwExTowersVisible(viewer, rule, dtEx1MountainFireTowers)) yield return a;
                yield break;
            case "MountainFireCone":
                if (viewer != null && dtEx1MountainFireCone is { } cone && DtEx1ShouldShowMountainFireCone(viewer))
                    yield return new(EwExMakeCast(rule, Primary, DtEx1MountainFireCone, cone.Origin, cone.Rotation, cone.Activation), false);
                yield break;
            case "FireScourgeOfFireVoidzone":
                foreach (var (pos, act) in DtEx1VoidzoneInstances())
                    yield return new(EwExMakeCast(rule, Primary, DtEx1VoidzoneCircle, pos, 0f, act), false);
                yield break;
            case "ThunderPlatform":
                if (viewer != null)
                    foreach (var pos in DtEx1PlatformBlockedCenters(viewer))
                        yield return new(EwExMakeCast(rule, Primary, DtEx1PlatformCell, pos, 0f, default), false);
                yield break;
            case "HailOfFeathers":
                for (var i = 0; i < dtEx1HailCasters.Count && i < 2; ++i)
                    yield return new(EwExMakeCast(rule, Primary, DtEx1HailCircle, dtEx1HailCasters[i].Origin, dtEx1HailCasters[i].Rotation, dtEx1HailCasters[i].Activation),
                        dtEx1HailCasters.Count > 1 && i == 0);
                yield break;
            case "BlightedBolt":
                foreach (var t in DtEx1ActiveBlightedFeathers())
                    yield return new(EwExMakeCast(rule, t, DtEx1BlightedCircle, t.Actor.Position with { Y = 0f }, 0f, dtEx1BlightedActivation), false);
                yield break;
            case "ArcaneLighning":
                foreach (var a in dtEx1ArcaneAoes)
                    yield return new(EwExMakeCast(rule, Primary, DtEx1ArcaneRect, a.Origin, a.Rotation, a.Activation), false);
                yield break;
            case "IceTalon":
                foreach (var a in EwExBaitVisible(viewer, rule, dtEx1IceTalonBaits, true)) yield return a;
                yield break;
            case "RuinfallTower":
                foreach (var a in EwExTowersVisible(viewer, rule, dtEx1RuinfallTowers)) yield return a;
                yield break;
            case "CalamitousCry":
                foreach (var a in EwExWildChargeVisible(viewer, rule, dtEx1CrySource, dtEx1CryRoles, 3f, 80f)) yield return a;
                yield break;
        }
    }

    private IEnumerable<BozjaHint> DtEx1Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "CharringCataclysm":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx1CharringStacks, [])) yield return h;
                yield break;
            case "MountainFire":
                foreach (var h in EwExTowersHints(viewer, dtEx1MountainFireTowers)) yield return h;
                yield break;
            case "MountainFireCone":
                if (dtEx1MountainFireCone is { } cone && DtEx1ShouldShowMountainFireCone(viewer) && SbExConeCheck(viewer.Actor.Position, cone.Origin, 40f, cone.Rotation, 165f * MathConstants.DegToRad))
                    yield return new("GTFO from aoe!", true);
                yield break;
            case "FireScourgeOfFire":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx1FireScourgeStacks, [])) yield return h;
                yield break;
            case "FireScourgeOfFireVoidzone":
                foreach (var (pos, _) in DtEx1VoidzoneInstances())
                    if (SbExInCircle(viewer.Actor.Position, pos, 5f))
                    {
                        yield return new("GTFO from voidzone!", true);
                        yield break;
                    }
                yield break;
            case "FireScourgeOfIce":
            case "FreezingDust":
            {
                var slot = SbExSlot(viewer);
                if (slot is >= 0 and < 64)
                {
                    var act = dtEx1StayMoveActivation[slot];
                    if (act != default && act <= Now.AddSeconds(1e3d))
                    {
                        var prev = dtEx1PreviousPositions.GetValueOrDefault(viewer, viewer.Actor.Position);
                        var invalidPrev = float.IsNaN(prev.X) || float.IsNaN(prev.Z);
                        yield return new("Move!", !invalidPrev && viewer.Actor.Position.Y == prev.Y);
                    }
                    if (viewer.Actor.Dead && act != default)
                        dtEx1StayMoveActivation[slot] = default;
                }
                yield break;
            }
            case "IceScourgeOfFireIce":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx1IceScourgeStacks, dtEx1IceScourgeSpreads)) yield return h;
                yield break;
            case "FireIceScourgeOfThunder":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dtEx1FireIceSpreads)) yield return h;
                yield break;
            case "ThunderScourgeOfFire":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx1ThunderFireStacks, [])) yield return h;
                yield break;
            case "ThunderScourgeOfIceThunder":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dtEx1ThunderIceSpreads)) yield return h;
                yield break;
            case "ThunderPlatform":
            {
                var slot = SbExSlot(viewer);
                if (slot is >= 0 and < 64 && (dtEx1PlatformRequireHint & (1UL << slot)) != 0)
                {
                    var needLev = (dtEx1PlatformRequireLevitate & (1UL << slot)) != 0;
                    var isLev = (dtEx1Levitating & (1UL << slot)) != 0;
                    yield return new(needLev ? "Levitate" : "Stay on ground", needLev != isLev);
                }
                yield break;
            }
            case "BlightedBolt":
            {
                foreach (var t in DtEx1ActiveBlightedFeathers())
                    if (SbExInCircle(viewer.Actor.Position, t.Actor.Position, 8f))
                    {
                        yield return new("GTFO from aoe!", true);
                        break;
                    }
                if (dtEx1BlightedTargets.Count == 6 && !dtEx1BlightedTargets.Any(t => t.Actor.Dead))
                    yield return new("Kill a feather!", true);
                yield break;
            }
            case "IceTalon":
                foreach (var h in EwExBaitHints(viewer, dtEx1IceTalonBaits, true, 0UL)) yield return h;
                yield break;
            case "RuinfallTower":
                foreach (var h in EwExTowersHints(viewer, dtEx1RuinfallTowers)) yield return h;
                yield break;
            case "RuinfallKnockback":
                foreach (var (_, to) in DtEx1Movements(viewer, rule))
                    if (!Arena.Contains(to, 0f))
                    {
                        yield return new("About to be knocked into danger!", true);
                        yield break;
                    }
                yield break;
            case "CalamitousCry":
                foreach (var h in EwExWildChargeHints(viewer, dtEx1CrySource, dtEx1CryRoles, 3f, 80f)) yield return h;
                yield break;
        }
    }

    private IEnumerable<string> DtEx1GlobalHints(BozjaRule rule)
    {
        if (rule.Component == "IceTalon" && dtEx1IceTalonBaits.Count != 0)
            yield return "Tankbuster cleave";
    }

    private IEnumerable<BozjaZone> DtEx1Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Spikesicle":
                for (var i = 0; i < dtEx1Spikesicles.Count && i < 2; ++i)
                    yield return new($"dtex1/spikesicle/{i}", rule.Component, dtEx1Spikesicles[i].Activation, dtEx1Spikesicles[i].Shape, dtEx1Spikesicles[i].Origin, 0f);
                yield break;
            case "SphereShatter":
                for (var i = 0; i < dtEx1SphereShatters.Count && i < 2; ++i)
                    yield return new($"dtex1/sphere/{i}", rule.Component, dtEx1SphereShatters[i].Activation, DtEx1SphereCircle, dtEx1SphereShatters[i].Origin, 0f);
                yield break;
            case "Stance":
                if (dtEx1StanceAoe is { } s)
                    yield return new("dtex1/stance", rule.Component, s.Activation, s.Shape, s.Origin, s.Rotation);
                yield break;
            case "CharringCataclysm":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dtEx1CharringStacks, [])) yield return z;
                yield break;
            case "ChillingCataclysm":
                for (var i = 0; i < dtEx1ChillingAoes.Count; ++i)
                    yield return new($"dtex1/chilling/{i}", rule.Component, dtEx1ChillingAoes[i].Activation, DtEx1ChillingCross, dtEx1ChillingAoes[i].Origin, dtEx1ChillingAoes[i].Rotation);
                yield break;
            case "NorthernCross":
                if (dtEx1NorthernCrossAoe is { } nc && (!EwExHas("ChillingCataclysm") || dtEx1ChillingAoes.Count == 0))
                    yield return new("dtex1/northerncross", rule.Component, nc.Activation, DtEx1NorthernCrossRect, nc.Origin, nc.Rotation);
                yield break;
            case "VolcanicDrop":
                if (dtEx1VolcanicAoe is { } vd)
                    yield return new("dtex1/volcanic", rule.Component, vd.Activation, DtEx1VolcanicCircle, vd.Origin, 0f);
                yield break;
            case "MountainFire":
                foreach (var z in EwExTowersNavigation(viewer, rule, dtEx1MountainFireTowers, "dtex1/mtfire")) yield return z;
                yield break;
            case "MountainFireCone":
                if (dtEx1MountainFireCone is { } cone && DtEx1ShouldShowMountainFireCone(viewer))
                    yield return new("dtex1/mtfirecone", rule.Component, cone.Activation, DtEx1MountainFireCone, cone.Origin, cone.Rotation);
                yield break;
            case "FireScourgeOfFire":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dtEx1FireScourgeStacks, [])) yield return z;
                yield break;
            case "FireScourgeOfFireVoidzone":
            {
                var i = 0;
                foreach (var (pos, act) in DtEx1VoidzoneInstances())
                    yield return new($"dtex1/fsofv/{i++}", rule.Component, act, DtEx1VoidzoneCircle, pos, 0f);
                yield break;
            }
            case "IceScourgeOfFireIce":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dtEx1IceScourgeStacks, dtEx1IceScourgeSpreads)) yield return z;
                yield break;
            case "FireIceScourgeOfThunder":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dtEx1FireIceSpreads)) yield return z;
                yield break;
            case "ThunderScourgeOfFire":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dtEx1ThunderFireStacks, [])) yield return z;
                yield break;
            case "ThunderScourgeOfIceThunder":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dtEx1ThunderIceSpreads)) yield return z;
                yield break;
            case "ThunderPlatform":
            {
                var i = 0;
                foreach (var pos in DtEx1PlatformBlockedCenters(viewer))
                    yield return new($"dtex1/platform/{i++}", rule.Component, default, DtEx1PlatformCell, pos, 0f);
                yield break;
            }
            case "HailOfFeathers":
                for (var i = 0; i < dtEx1HailCasters.Count && i < 2; ++i)
                    yield return new($"dtex1/hail/{i}", rule.Component, dtEx1HailCasters[i].Activation, DtEx1HailCircle, dtEx1HailCasters[i].Origin, 0f);
                yield break;
            case "BlightedBolt":
            {
                var i = 0;
                foreach (var t in DtEx1ActiveBlightedFeathers())
                    yield return new($"dtex1/blighted/{i++}", rule.Component, dtEx1BlightedActivation, DtEx1BlightedCircle, t.Actor.Position with { Y = 0f }, 0f);
                yield break;
            }
            case "ArcaneLighning":
                for (var i = 0; i < dtEx1ArcaneAoes.Count; ++i)
                    yield return new($"dtex1/arcane/{i}", rule.Component, dtEx1ArcaneAoes[i].Activation, DtEx1ArcaneRect, dtEx1ArcaneAoes[i].Origin, dtEx1ArcaneAoes[i].Rotation);
                yield break;
            case "IceTalon":
                foreach (var z in EwExBaitNavigation(viewer, rule, dtEx1IceTalonBaits, true)) yield return z;
                yield break;
            case "RuinfallTower":
                foreach (var z in EwExTowersNavigation(viewer, rule, dtEx1RuinfallTowers, "dtex1/ruinfall")) yield return z;
                yield break;
            case "CalamitousCry":
                foreach (var z in EwExWildChargeNavigation(viewer, rule, dtEx1CrySource, dtEx1CryRoles, 3f, 80f, default)) yield return z;
                yield break;
        }
    }

    private IEnumerable<BozjaDamage> DtEx1Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "CharringCataclysm":
                foreach (var d in EwExUniformStackSpreadDamage(dtEx1CharringStacks, [])) yield return d;
                yield break;
            case "MountainFire":
                foreach (var d in EwExTowersDamage(dtEx1MountainFireTowers)) yield return d;
                yield break;
            case "FireScourgeOfFire":
                foreach (var d in EwExUniformStackSpreadDamage(dtEx1FireScourgeStacks, [])) yield return d;
                yield break;
            case "IceScourgeOfFireIce":
                foreach (var d in EwExUniformStackSpreadDamage(dtEx1IceScourgeStacks, dtEx1IceScourgeSpreads)) yield return d;
                yield break;
            case "FireIceScourgeOfThunder":
                foreach (var d in EwExUniformStackSpreadDamage([], dtEx1FireIceSpreads)) yield return d;
                yield break;
            case "ThunderScourgeOfFire":
                foreach (var d in EwExUniformStackSpreadDamage(dtEx1ThunderFireStacks, [])) yield return d;
                yield break;
            case "ThunderScourgeOfIceThunder":
                foreach (var d in EwExUniformStackSpreadDamage([], dtEx1ThunderIceSpreads)) yield return d;
                yield break;
            case "IceTalon":
                foreach (var d in EwExBaitDamage(dtEx1IceTalonBaits, true, "Tankbuster")) yield return d;
                yield break;
            case "RuinfallTower":
                foreach (var d in EwExTowersDamage(dtEx1RuinfallTowers)) yield return d;
                yield break;
            case "CalamitousCry":
                foreach (var d in EwExWildChargeDamage(dtEx1CrySource, dtEx1CryRoles, 3f, 80f, default)) yield return d;
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> DtEx1Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "RuinfallKnockback")
        {
            var from = viewer.Actor.Position;
            foreach (var kb in dtEx1RuinfallKbs)
            {
                if (EwExIsKnockbackImmune(viewer, kb.Activation)) continue;
                var (sin, cos) = EwExDir(kb.Rotation);
                var to = from + new Vector3(25f * sin, 0f, 25f * cos);
                yield return (from, to);
                from = to;
            }
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> DtEx1ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (Primary == null) yield break;
        switch (rule.Component)
        {
            case "CharringCataclysm":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dtEx1CharringStacks, [])) yield return o;
                yield break;
            case "MountainFire":
                foreach (var o in EwExTowersOutlines(viewer, rule, dtEx1MountainFireTowers)) yield return o;
                yield break;
            case "FireScourgeOfFire":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dtEx1FireScourgeStacks, [])) yield return o;
                yield break;
            case "IceScourgeOfFireIce":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dtEx1IceScourgeStacks, dtEx1IceScourgeSpreads)) yield return o;
                yield break;
            case "FireIceScourgeOfThunder":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], dtEx1FireIceSpreads)) yield return o;
                yield break;
            case "ThunderScourgeOfFire":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dtEx1ThunderFireStacks, [])) yield return o;
                yield break;
            case "ThunderScourgeOfIceThunder":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], dtEx1ThunderIceSpreads)) yield return o;
                yield break;
            case "IceTalon":
                foreach (var o in EwExBaitOutlines(viewer, rule, dtEx1IceTalonBaits, true)) yield return o;
                yield break;
            case "RuinfallTower":
                foreach (var o in EwExTowersOutlines(viewer, rule, dtEx1RuinfallTowers)) yield return o;
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DtEx1ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "CharringCataclysm":
                foreach (var s in dtEx1CharringStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead)
                        yield return (s.Target, false, null);
                yield break;
            case "FireScourgeOfFire":
                foreach (var s in dtEx1FireScourgeStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead)
                        yield return (s.Target, false, null);
                yield break;
            case "IceScourgeOfFireIce":
                foreach (var s in dtEx1IceScourgeStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead)
                        yield return (s.Target, false, null);
                foreach (var s in dtEx1IceScourgeSpreads)
                    yield return (s.Target, true, null);
                yield break;
            case "FireIceScourgeOfThunder":
                foreach (var s in dtEx1FireIceSpreads)
                    yield return (s.Target, true, null);
                yield break;
            case "ThunderScourgeOfFire":
                foreach (var s in dtEx1ThunderFireStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead)
                        yield return (s.Target, false, null);
                yield break;
            case "ThunderScourgeOfIceThunder":
                foreach (var s in dtEx1ThunderIceSpreads)
                    yield return (s.Target, true, null);
                yield break;
            case "IceTalon":
                foreach (var p in EwExBaitImportantPlayers(dtEx1IceTalonBaits)) yield return p;
                yield break;
            case "CalamitousCry":
                foreach (var (slot, p) in EwExAllSlots())
                    if (dtEx1CryRoles[slot] == 1)
                        yield return (p, false, null);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> DtEx1DrawEnemies()
    {
        if (Primary != null) yield return (Primary, false, true);
        foreach (var jail in Actors.Values.OrderBy(a => a.BirthOrder))
            if (!jail.Destroyed && jail.Actor.Oid == 0x411Au && !jail.Actor.Dead)
                yield return (jail, false, true);
        if (EwExHas("Beacons"))
            foreach (var b in dtEx1Beacons)
                if (!b.Destroyed && !b.Actor.Dead)
                    yield return (b, false, true);
        if (EwExHas("FeatherOfRuin"))
            foreach (var f in Actors.Values.OrderBy(a => a.BirthOrder))
                if (!f.Destroyed && f.Actor.Oid == 0x4119u && !f.Actor.Dead)
                    yield return (f, false, true);
    }
}
