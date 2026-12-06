using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Scripting.Visual;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate C013VictoryCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate C013CrossShape = new DungeonCrossTemplate(40f, 5f);
    private static readonly GeometryTemplate C013WheelRect = RayRectangleTemplate.Symmetric(80f, 40f);
    private static readonly GeometryTemplate C013FourNightCone = new FanTemplate(40f, MathF.PI);
    private static readonly GeometryTemplate C013WitchCircle = new CircleTemplate(3f);
    private static readonly GeometryTemplate C013BurningPillarCircle = new CircleTemplate(10f);
    private static readonly GeometryTemplate C013BurningPillarNavCircle = new CircleTemplate(11f);
    private static readonly GeometryTemplate C013CellSquare = new RectangleTemplate(10f, 10f);
    private static readonly GeometryTemplate C013TowerCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate C013FireflightWide = RayRectangleTemplate.Symmetric(120f, 40f);
    private static readonly GeometryTemplate C013FireflightNarrow = RayRectangleTemplate.Symmetric(54f, 40f);

    // Cast / raidwide / bait / crystal state
    private BozjaCast? pariHeatBurstCast;
    private BozjaCast? pariSpurningCast;
    private BozjaCast? pariScouringCast;
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> pariVictoryBaits = [];
    private readonly List<BozjaCast> pariRedCrystalCasts = [];
    private readonly List<Vector3> pariBurningPillars = [];

    // KindleFlameStackIcon (Icon 161, StackTogether R5 delay 6s)
    private readonly List<BozjaActor> pariKindleTargets = [];
    private DateTime pariKindleActivation;

    // Fireflight (side +-1 on OnUntethered) & Fableflight (side +-1 on OnTethered + Update)
    private sealed class PariPathAoe
    {
        public BozjaActor? Actor;
        public Vector3 Start;
        public Vector3 End;
        public int PositionIndex;
    }

    private readonly List<PariPathAoe> pariFireflightPaths = [];
    private int pariFireflightSide;
    private readonly List<PariPathAoe> pariFableflightPaths = [];
    private int pariFableflightSide;

    // FireflightStackSpread
    private readonly List<(BozjaActor Target, DateTime Activation)> pariFireflightStacks = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> pariFireflightSpreads = [];
    internal bool PariFireflightStackSpreadActive => pariFireflightStacks.Count > 0 || pariFireflightSpreads.Count > 0;

    // WheelOfFableFlight
    private readonly List<(Vector3 Origin, float Rotation, float DirOffset, DateTime Activation)> pariWheelAoes = [];
    private float pariWheelOffset;

    // WheelofFableFlightStackSpread
    private readonly List<(BozjaActor Target, DateTime Activation)> pariWheelStacks = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> pariWheelSpreads = [];
    internal bool PariWheelStackSpreadActive => pariWheelStacks.Count > 0 || pariWheelSpreads.Count > 0;

    // FireFlightFourLongNight / CharmedFlightFourNights
    private readonly List<float> pariFourNightRotations = [];
    private bool pariFourNightStartLeft;
    private uint pariFourNightLastIcon;
    private float pariFourNightBossAngle;

    // WitchHunt / WitchHuntStack
    private readonly List<bool> pariWitchOrder = []; // true = Close (0x3F4), false = Far
    private readonly DateTime[] pariWitchVulns = new DateTime[64];
    private DateTime pariWitchNextActivation;
    private ulong pariWitchForbiddenMask;
    private BozjaActor? pariWitchBaitTarget;
    private int pariWitchStackRemaining;
    private DateTime pariWitchStackNextActivation;
    private BozjaActor? pariWitchStackTarget;

    // ParisCurse (4x4 10y GridMap centered at Center)
    private enum PariTile : byte { E = 0, B = 1, R = 2 }
    private enum PariSafeHalf : byte { Unknown = 0, North = 1, South = 2 }
    private PariTile[]? pariCurseGrid;
    private BozjaActor? pariCurseBlueCrystal;
    private BozjaActor? pariCurseBlueTracker;
    private float pariCurseBlueTrackerDist = float.MaxValue;
    private readonly List<BozjaActor> pariCurseRedCrystals = [];
    private PariSafeHalf pariCurseSafeHalf;
    private readonly List<int[]> pariCurseSafeTiles = [];
    private int? pariCurseAssignment;

    // BurningPillarSpreads & FireChains
    private readonly List<(BozjaActor Target, DateTime Activation)> pariHotFootSpreads = [];
    private readonly BozjaActor?[] pariFireChainPartner = new BozjaActor?[64];
    internal bool PariFireChainsAssigned { get; private set; }

    // Doubling (Towers R4, Tether 17, Icon 631 BlueRug)
    private readonly List<(Vector3 Position, ulong ActorId, DateTime Activation)> pariDoublingTowers = [];
    private int pariDoublingSide; // 1 = NE&SW, 2 = NW&SE
    private readonly Dictionary<ulong, int> pariDoublingTetheredRoles = []; // 0=N,1=E,2=S,3=W
    private readonly HashSet<ulong> pariDoublingEastPlayers = [];
    private readonly HashSet<ulong> pariDoublingWestPlayers = [];
    private readonly List<ulong> pariDoublingPriorityPlayers = [];
    private readonly List<(Vector3 Position, ulong ActorId, DateTime Activation)> pariDoublingEastTowers = [];
    private readonly List<(Vector3 Position, ulong ActorId, DateTime Activation)> pariDoublingWestTowers = [];
    private bool pariDoublingWave1Done;

    private static readonly Vector3 PariSouthPos = new(-759.988f, 0f, -785.093f);
    private static readonly Vector3 PariWestPos = new(-779.885f, 0f, -804.986f);
    private static readonly Vector3 PariEastPos = new(-740.095f, 0f, -805.000f);
    private static readonly Vector3 PariNorthPos = new(-760.000f, 0f, -824.900f);

    private void ResetC013PariState()
    {
        pariHeatBurstCast = null;
        pariSpurningCast = null;
        pariScouringCast = null;
        pariVictoryBaits.Clear();
        pariRedCrystalCasts.Clear();
        pariBurningPillars.Clear();
        pariKindleTargets.Clear();
        pariKindleActivation = default;
        pariFireflightPaths.Clear();
        pariFireflightSide = 0;
        pariFableflightPaths.Clear();
        pariFableflightSide = 0;
        pariFireflightStacks.Clear();
        pariFireflightSpreads.Clear();
        pariWheelAoes.Clear();
        pariWheelOffset = 0f;
        pariWheelStacks.Clear();
        pariWheelSpreads.Clear();
        pariFourNightRotations.Clear();
        pariFourNightStartLeft = false;
        pariFourNightLastIcon = 0;
        pariFourNightBossAngle = 0f;
        pariWitchOrder.Clear();
        Array.Clear(pariWitchVulns);
        pariWitchNextActivation = default;
        pariWitchForbiddenMask = 0;
        pariWitchBaitTarget = null;
        pariWitchStackRemaining = 0;
        pariWitchStackNextActivation = default;
        pariWitchStackTarget = null;
        pariCurseGrid = null;
        pariCurseBlueCrystal = null;
        pariCurseBlueTracker = null;
        pariCurseBlueTrackerDist = float.MaxValue;
        pariCurseRedCrystals.Clear();
        pariCurseSafeHalf = PariSafeHalf.Unknown;
        pariCurseSafeTiles.Clear();
        pariCurseAssignment = null;
        pariHotFootSpreads.Clear();
        Array.Clear(pariFireChainPartner);
        PariFireChainsAssigned = false;
        pariDoublingTowers.Clear();
        pariDoublingSide = 0;
        pariDoublingTetheredRoles.Clear();
        pariDoublingEastPlayers.Clear();
        pariDoublingWestPlayers.Clear();
        pariDoublingPriorityPlayers.Clear();
        pariDoublingEastTowers.Clear();
        pariDoublingWestTowers.Clear();
        pariDoublingWave1Done = false;
    }

    private void OnEnterC013PariRule(string component)
    {
        switch (component)
        {
            case "HeatBurst": pariHeatBurstCast = null; break;
            case "SpurningFlames": pariSpurningCast = null; break;
            case "ScouringScorn": pariScouringCast = null; break;
            case "FireOfVictory": pariVictoryBaits.Clear(); break;
            case "RedCrystals" or "RedCrystals2": pariRedCrystalCasts.Clear(); break;
            case "KindleFlameStackIcon":
                pariKindleTargets.Clear();
                pariKindleActivation = default;
                break;
            case "Fireflight":
                pariFireflightPaths.Clear();
                pariFireflightSide = 0;
                break;
            case "Fableflight":
                pariFableflightPaths.Clear();
                pariFableflightSide = 0;
                break;
            case "FireflightStackSpread":
                pariFireflightStacks.Clear();
                pariFireflightSpreads.Clear();
                break;
            case "WheelOfFableFlight":
                pariWheelAoes.Clear();
                pariWheelOffset = 0f;
                break;
            case "WheelofFableFlightStackSpread":
                pariWheelStacks.Clear();
                pariWheelSpreads.Clear();
                break;
            case "FireFlightFourLongNight" or "CharmedFlightFourNights":
                pariFourNightRotations.Clear();
                pariFourNightStartLeft = false;
                pariFourNightLastIcon = 0;
                pariFourNightBossAngle = 0f;
                break;
            case "WitchHunt":
                pariWitchOrder.Clear();
                Array.Clear(pariWitchVulns);
                pariWitchNextActivation = default;
                pariWitchForbiddenMask = 0;
                pariWitchBaitTarget = null;
                break;
            case "WitchHuntStack":
                pariWitchStackRemaining = 0;
                pariWitchStackNextActivation = default;
                pariWitchStackTarget = null;
                break;
            case "ParisCurse":
                pariCurseGrid = null;
                pariCurseBlueCrystal = null;
                pariCurseBlueTracker = null;
                pariCurseBlueTrackerDist = float.MaxValue;
                pariCurseRedCrystals.Clear();
                pariCurseSafeHalf = PariSafeHalf.Unknown;
                pariCurseSafeTiles.Clear();
                pariCurseAssignment = null;
                break;
            case "BurningPillar": pariBurningPillars.Clear(); break;
            case "BurningPillarSpreads": pariHotFootSpreads.Clear(); break;
            case "FireChains":
                Array.Clear(pariFireChainPartner);
                PariFireChainsAssigned = false;
                break;
            case "Doubling":
                pariDoublingTowers.Clear();
                pariDoublingSide = 0;
                pariDoublingTetheredRoles.Clear();
                pariDoublingEastPlayers.Clear();
                pariDoublingWestPlayers.Clear();
                pariDoublingPriorityPlayers.Clear();
                pariDoublingEastTowers.Clear();
                pariDoublingWestTowers.Clear();
                pariDoublingWave1Done = false;
                break;
        }
    }

    private void OnExitC013PariRule(string component) => OnEnterC013PariRule(component);

    private bool HasPariFourNightActive() => C01AmtHas("FireFlightFourLongNight") || C01AmtHas("CharmedFlightFourNights");
    private bool HasPariRedCrystalsActive() => C01AmtHas("RedCrystals") || C01AmtHas("RedCrystals2");

    private void C013PariStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule)
    {
        if (!gain) return;
        if (actor.Actor.Oid == 0x4A70u && status.Id == 2970u)
        {
            if ((singleRule == null || singleRule.Component == "WitchHunt") && C01AmtHas("WitchHunt"))
                pariWitchOrder.Add(status.Param == 0x3F4u);
            if ((singleRule == null || singleRule.Component == "WitchHuntStack") && C01AmtHas("WitchHuntStack"))
                ++pariWitchStackRemaining;
        }
        if ((singleRule == null || singleRule.Component == "WitchHunt") && C01AmtHas("WitchHunt") && status.Id == 3619u)
        {
            var slot = ViewerSlot(actor);
            if ((uint)slot < 64)
                pariWitchVulns[slot] = status.ExpiresAt;
        }
    }

    private void C013PariTether(BozjaActor source, (uint Id, ulong Target) tether, bool untether, BozjaRule? singleRule)
    {
        if (tether.Id == 355u && Actors.TryGetValue(tether.Target, out var carpetTarget))
        {
            if (!untether && (singleRule == null || singleRule.Component == "Fableflight") && C01AmtHas("Fableflight"))
                pariFableflightPaths.Add(new()
                {
                    Actor = carpetTarget,
                    Start = source.Actor.Position with { Y = 0f },
                    End = carpetTarget.Actor.Position with { Y = 0f },
                    PositionIndex = pariFableflightPaths.Count + 1,
                });
            else if (untether && (singleRule == null || singleRule.Component == "Fireflight") && C01AmtHas("Fireflight"))
                pariFireflightPaths.Add(new()
                {
                    Actor = carpetTarget,
                    Start = source.Actor.Position with { Y = 0f },
                    End = carpetTarget.Actor.Position with { Y = 0f },
                    PositionIndex = pariFireflightPaths.Count + 1,
                });
        }
        else if (tether.Id == 9u && (singleRule == null || singleRule.Component == "FireChains") && C01AmtHas("FireChains"))
        {
            var sSlot = ViewerSlot(source);
            if (!untether)
            {
                PariFireChainsAssigned = true;
                if (Actors.TryGetValue(tether.Target, out var partner))
                {
                    if ((uint)sSlot < 64) pariFireChainPartner[sSlot] = partner;
                    var tSlot = ViewerSlot(partner);
                    if ((uint)tSlot < 64) pariFireChainPartner[tSlot] = source;
                }
            }
            else
            {
                if ((uint)sSlot < 64) pariFireChainPartner[sSlot] = null;
                if (Actors.TryGetValue(tether.Target, out var partner))
                {
                    var tSlot = ViewerSlot(partner);
                    if ((uint)tSlot < 64) pariFireChainPartner[tSlot] = null;
                }
            }
        }
        else if (tether.Id == 17u && !untether && (singleRule == null || singleRule.Component == "Doubling") && C01AmtHas("Doubling"))
        {
            var pos = source.Actor.Position with { Y = 0f };
            if (AlmostEqualTol(pos, PariNorthPos, 1f)) pariDoublingTetheredRoles.TryAdd(tether.Target, 0);
            else if (AlmostEqualTol(pos, PariEastPos, 1f)) pariDoublingTetheredRoles.TryAdd(tether.Target, 1);
            else if (AlmostEqualTol(pos, PariSouthPos, 1f)) pariDoublingTetheredRoles.TryAdd(tether.Target, 2);
            else if (AlmostEqualTol(pos, PariWestPos, 1f)) pariDoublingTetheredRoles.TryAdd(tether.Target, 3);

            if (pariDoublingTetheredRoles.Count == 4)
            {
                foreach (var (playerId, role) in pariDoublingTetheredRoles)
                {
                    var westSide = pariDoublingSide == 1 ? (role is 3 or 2) : (role is 0 or 3);
                    if (westSide) pariDoublingWestPlayers.Add(playerId);
                    else pariDoublingEastPlayers.Add(playerId);
                }
            }
        }
    }

    private void C013PariIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (C01AmtHas("KindleFlameStackIcon") && icon == 161u && ViewerSlot(actor) >= 0)
        {
            pariKindleTargets.Add(actor);
            if (pariKindleActivation == default)
                pariKindleActivation = Now.AddSeconds(5d);
        }
        else if (C01AmtHas("WheelOfFableFlight") && icon is 628u or 629u or 646u or 647u)
        {
            var baseRot = actor.Actor.Rotation - MathF.PI / 2f;
            var dirOffset = icon is 628u or 646u ? pariWheelOffset : -pariWheelOffset;
            pariWheelAoes.Add((actor.Actor.Position with { Y = 0f }, baseRot, dirOffset, Now));
        }
        else if (HasPariFourNightActive() && icon is 624u or 625u or 644u or 645u)
        {
            var right = icon is 624u or 644u;
            if (pariFourNightLastIcon == 0)
            {
                if (pariFourNightStartLeft)
                    pariFourNightBossAngle = right ? MathF.PI : 0f;
                else
                    pariFourNightBossAngle = right ? 0f : MathF.PI;
            }
            if (pariFourNightLastIcon == icon)
                pariFourNightBossAngle += MathF.PI;
            pariFourNightRotations.Add(pariFourNightBossAngle);
            pariFourNightLastIcon = icon;
        }
        else if (C01AmtHas("BurningPillarSpreads") && icon == 138u && Actors.TryGetValue(target, out var tgt))
        {
            pariHotFootSpreads.Add((tgt, Now));
        }
        else if (C01AmtHas("Doubling") && icon == 631u)
        {
            pariDoublingPriorityPlayers.Add(target);
        }
    }

    private bool StartC013Pari(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "HeatBurst" when aid == 45517u:
                if (C01AmtHas("HeatBurst")) pariHeatBurstCast = new(++serial, rule, actor, cast.Location, 0f, Activation(actor)) { Action = aid };
                return true;
            case "SpurningFlames" when aid == 45482u:
                if (C01AmtHas("SpurningFlames")) pariSpurningCast = new(++serial, rule, actor, cast.Location, 0f, Activation(actor)) { Action = aid };
                return true;
            case "ScouringScorn" when aid == 45491u:
                if (C01AmtHas("ScouringScorn")) pariScouringCast = new(++serial, rule, actor, cast.Location, 0f, Activation(actor)) { Action = aid };
                return true;
            case "FireOfVictory" when aid == 45519u:
                if (C01AmtHas("FireOfVictory") && Actors.TryGetValue(cast.TargetId, out var tgt))
                    pariVictoryBaits.Add((actor, tgt, Activation(actor)));
                return true;
            case "RedCrystals" or "RedCrystals2" when aid == 45548u:
                if (HasPariRedCrystalsActive() && rule.Component == (C01AmtHas("RedCrystals2") ? "RedCrystals2" : "RedCrystals"))
                    pariRedCrystalCasts.Add(new(++serial, rule, actor, cast.Location, cast.Rotation ?? 0f, Activation(actor)) { Action = aid });
                return true;
            case "Fireflight" when aid is 45434u or 45436u or 45435u or 45437u:
                if (C01AmtHas("Fireflight"))
                    pariFireflightSide = aid is 45434u or 45436u ? -1 : 1;
                return true;
            case "Fableflight" when aid is 45438u or 45439u:
                if (C01AmtHas("Fableflight"))
                    pariFableflightSide = aid == 45438u ? -1 : 1;
                return true;
            case "FireflightStackSpread" when aid is 45436u or 45437u or 45434u or 45435u:
                if (C01AmtHas("FireflightStackSpread"))
                {
                    if (aid is 45436u or 45437u)
                    {
                        var first = Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot)
                            .Select(p => Actors.GetValueOrDefault(p.EntityId)).FirstOrDefault(a => a is { Actor.Dead: false });
                        if (first != null) pariFireflightStacks.Add((first, default));
                    }
                    else
                    {
                        foreach (var pm in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
                            if (Actors.TryGetValue(pm.EntityId, out var a) && !a.Actor.Dead)
                                pariFireflightSpreads.Add((a, default));
                    }
                }
                return true;
            case "WheelOfFableFlight" when aid is 45478u or 45479u:
                if (C01AmtHas("WheelOfFableFlight"))
                    pariWheelOffset = aid == 45478u ? -MathF.PI / 2f : MathF.PI / 2f;
                return true;
            case "WheelofFableFlightStackSpread" when aid is 45538u or 45536u:
                if (C01AmtHas("WheelofFableFlightStackSpread"))
                {
                    if (aid == 45538u)
                    {
                        foreach (var pm in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
                            if (Actors.TryGetValue(pm.EntityId, out var a) && !a.Actor.Dead && C01AmtIsSupport(a.Actor.ClassJob))
                                pariWheelStacks.Add((a, default));
                    }
                    else
                    {
                        foreach (var pm in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
                            if (Actors.TryGetValue(pm.EntityId, out var a) && !a.Actor.Dead)
                                pariWheelSpreads.Add((a, default));
                    }
                }
                return true;
            case "FireFlightFourLongNight" when aid is 45467u or 45468u:
                if (C01AmtHas("FireFlightFourLongNight"))
                    pariFourNightStartLeft = aid == 45468u;
                return true;
            case "CharmedFlightFourNights" when aid is 47031u or 47032u:
                if (C01AmtHas("CharmedFlightFourNights"))
                    pariFourNightStartLeft = aid == 47032u;
                return true;
            case "WitchHunt" when aid is 45467u or 45468u:
                if (C01AmtHas("WitchHunt"))
                    pariWitchNextActivation = Now.AddSeconds(17.0f + 2.2f);
                return true;
            case "WitchHuntStack" when aid is 45467u or 45468u:
                if (C01AmtHas("WitchHuntStack"))
                    pariWitchStackNextActivation = Now.AddSeconds(17.0f + 2.2f);
                return true;
            case "ParisCurse" when aid is 45551u or 45506u or 45548u or 45439u or 45438u:
                if (C01AmtHas("ParisCurse"))
                {
                    if (aid == 45551u)
                        pariCurseGrid = new PariTile[16];
                    else if (aid == 45548u)
                        pariCurseRedCrystals.Add(actor);
                    else if (aid == 45439u)
                        pariCurseSafeHalf = PariSafeHalf.North;
                    else if (aid == 45438u)
                        pariCurseSafeHalf = PariSafeHalf.South;
                    else if (aid == 45506u)
                    {
                        pariCurseSafeTiles.Clear();
                        pariCurseSafeTiles.AddRange(GeneratePariCurseSafeSpots());
                        pariCurseAssignment = ResolvePariCurseAssignment(pariCurseSafeTiles);
                    }
                }
                return true;
            case "BurningPillar" when aid == 45527u:
                if (C01AmtHas("BurningPillar"))
                {
                    pariBurningPillars.Add(actor.Actor.Position with { Y = 0f });
                    c01AmtCounts["BurningPillar"] = c01AmtCounts.GetValueOrDefault("BurningPillar", 0) + 1;
                }
                return true;
            case "Doubling":
                if (C01AmtHas("Doubling"))
                {
                    if (aid == 45532u)
                        pariDoublingTowers.Add((cast.Location with { Y = 0f }, actor.Actor.Id, Activation(actor)));
                    else if (aid is 45450u or 45452u && AlmostEqualTol(actor.Actor.Position, PariNorthPos, 1f))
                        pariDoublingSide = 1;
                    else if (aid is 45449u or 45451u && AlmostEqualTol(actor.Actor.Position, PariNorthPos, 1f))
                        pariDoublingSide = 2;
                }
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private bool FinishC013Pari(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "HeatBurst" when aid == 45517u:
                if (pariHeatBurstCast?.Source.Actor.Id == actor.Actor.Id) pariHeatBurstCast = null;
                return true;
            case "SpurningFlames" when aid == 45482u:
                if (pariSpurningCast?.Source.Actor.Id == actor.Actor.Id) pariSpurningCast = null;
                return true;
            case "ScouringScorn" when aid == 45491u:
                if (pariScouringCast?.Source.Actor.Id == actor.Actor.Id) pariScouringCast = null;
                return true;
            case "FireOfVictory" when aid == 45519u:
                return true; // EndsOnCastEvent = true
            case "RedCrystals" or "RedCrystals2" when aid == 45548u:
                pariRedCrystalCasts.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "ParisCurse" when aid is 45501u or 45503u or 45504u:
                if (C01AmtHas("ParisCurse"))
                {
                    if (aid == 45501u)
                        c01AmtCounts["ParisCurse"] = c01AmtCounts.GetValueOrDefault("ParisCurse", 0) + 1;
                    else if (aid == 45503u)
                        pariCurseBlueCrystal = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4A73u) ?? pariCurseBlueCrystal;
                    else if (aid == 45504u && pariCurseBlueCrystal != null)
                    {
                        var dist = MathF.Sqrt(DistanceSquared(actor.Actor.Position, pariCurseBlueCrystal.Actor.Position));
                        if (dist < pariCurseBlueTrackerDist)
                        {
                            pariCurseBlueTrackerDist = dist;
                            pariCurseBlueTracker = actor;
                        }
                    }
                }
                return true;
            case "Doubling" when aid == 45532u:
                if (C01AmtHas("Doubling"))
                {
                    pariDoublingTowers.RemoveAll(t => t.ActorId == actor.Actor.Id);
                    if (!pariDoublingWave1Done)
                    {
                        pariDoublingWave1Done = true;
                        if (pariDoublingPriorityPlayers.Count > 0) pariDoublingPriorityPlayers.RemoveAt(0);
                        if (pariDoublingPriorityPlayers.Count > 0) pariDoublingPriorityPlayers.RemoveAt(0);
                        pariDoublingEastTowers.Clear();
                        pariDoublingWestTowers.Clear();
                    }
                }
                return true;
            default:
                if (aid is 45442u or 45443u)
                {
                    if (rule.Component == "Fireflight" && C01AmtHas("Fireflight") && pariFireflightPaths.Count > 0)
                    {
                        pariFireflightPaths.RemoveAt(0);
                        c01AmtCounts["Fireflight"] = c01AmtCounts.GetValueOrDefault("Fireflight", 0) + 1;
                    }
                    else if (rule.Component == "Fableflight" && C01AmtHas("Fableflight") && pariFableflightPaths.Count > 0)
                    {
                        pariFableflightPaths.RemoveAt(0);
                        c01AmtCounts["Fableflight"] = c01AmtCounts.GetValueOrDefault("Fableflight", 0) + 1;
                    }
                }
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private void C013PariEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (action == 45517u && C01AmtHas("HeatBurst"))
            c01AmtCounts["HeatBurst"] = c01AmtCounts.GetValueOrDefault("HeatBurst", 0) + 1;
        else if (action == 45482u && C01AmtHas("SpurningFlames"))
            c01AmtCounts["SpurningFlames"] = c01AmtCounts.GetValueOrDefault("SpurningFlames", 0) + 1;
        else if (action == 45491u && C01AmtHas("ScouringScorn"))
            c01AmtCounts["ScouringScorn"] = c01AmtCounts.GetValueOrDefault("ScouringScorn", 0) + 1;
        else if (action == 45519u && C01AmtHas("FireOfVictory"))
        {
            c01AmtCounts["FireOfVictory"] = c01AmtCounts.GetValueOrDefault("FireOfVictory", 0) + 1;
            var idx = pariVictoryBaits.FindIndex(b => ReferenceEquals(b.Source, caster));
            if (idx >= 0) pariVictoryBaits.RemoveAt(idx);
        }
        else if (action == 45548u && HasPariRedCrystalsActive())
        {
            var key = C01AmtHas("RedCrystals2") ? "RedCrystals2" : "RedCrystals";
            c01AmtCounts[key] = c01AmtCounts.GetValueOrDefault(key, 0) + 1;
        }
        else if (action == 45445u && C01AmtHas("FireflightStackSpread"))
            pariFireflightStacks.Clear();
        else if (action == 45444u && C01AmtHas("FireflightStackSpread"))
            pariFireflightSpreads.Clear();
        else if (action is 45469u or 45470u or 45471u or 45472u)
        {
            if (C01AmtHas("WheelOfFableFlight"))
            {
                pariWheelAoes.Clear();
                c01AmtCounts["WheelOfFableFlight"] = c01AmtCounts.GetValueOrDefault("WheelOfFableFlight", 0) + 1;
            }
            if (HasPariFourNightActive() && pariFourNightRotations.Count > 0)
            {
                pariFourNightRotations.RemoveAt(0);
                var key = C01AmtHas("CharmedFlightFourNights") ? "CharmedFlightFourNights" : "FireFlightFourLongNight";
                c01AmtCounts[key] = c01AmtCounts.GetValueOrDefault(key, 0) + 1;
            }
        }
        else if (action == 45539u && C01AmtHas("WheelofFableFlightStackSpread"))
            pariWheelStacks.Clear();
        else if (action == 45537u && C01AmtHas("WheelofFableFlightStackSpread"))
            pariWheelSpreads.Clear();
        else if (action == 45476u && C01AmtHas("WitchHunt"))
        {
            c01AmtCounts["WitchHunt"] = c01AmtCounts.GetValueOrDefault("WitchHunt", 0) + 1;
            if (pariWitchOrder.Count > 0)
            {
                pariWitchOrder.RemoveAt(0);
                if (pariWitchOrder.Count > 0)
                {
                    pariWitchNextActivation = Now.AddSeconds(3.1f);
                    c01AmtCounts["WitchHunt"] = c01AmtCounts.GetValueOrDefault("WitchHunt", 0) + 1;
                }
            }
        }
        else if (action == 45477u && C01AmtHas("WitchHuntStack") && pariWitchStackRemaining > 0)
            --pariWitchStackRemaining;
        else if (action == 45542u && C01AmtHas("BurningPillarSpreads"))
            pariHotFootSpreads.Clear();
        else if (action == 45532u && C01AmtHas("Doubling"))
            c01AmtCounts["Doubling"] = c01AmtCounts.GetValueOrDefault("Doubling", 0) + 1;
    }

    private void UpdateC013Pari()
    {
        if (C01AmtHas("KindleFlameStackIcon") && pariKindleActivation != default && pariKindleActivation < Now)
        {
            pariKindleActivation = default;
            pariKindleTargets.Clear();
        }
        if (C01AmtHas("Fableflight"))
        {
            foreach (var p in pariFableflightPaths)
                if (p.Actor != null)
                    p.End = p.Actor.Actor.Position with { Y = 0f };
        }
        if (C01AmtHas("WitchHunt"))
        {
            pariWitchBaitTarget = null;
            pariWitchForbiddenMask = 0;
            if (pariWitchOrder.Count > 0 && Primary != null)
            {
                var ordered = Party.Where(pm => pm.Slot is >= 0 and < 64)
                    .Select(pm => Actors.GetValueOrDefault(pm.EntityId))
                    .Where(a => a is { Actor.Dead: false })
                    .Cast<BozjaActor>()
                    .OrderBy(a => DistanceSquared(a.Actor.Position, Primary.Actor.Position))
                    .ToArray();
                if (ordered.Length > 0)
                    pariWitchBaitTarget = pariWitchOrder[0] ? ordered[0] : ordered[^1];
                foreach (var pm in Party.Where(p => p.Slot is >= 0 and < 64))
                    if (pariWitchVulns[pm.Slot] > pariWitchNextActivation)
                        pariWitchForbiddenMask |= 1UL << pm.Slot;
            }
        }
        if (C01AmtHas("WitchHuntStack"))
        {
            pariWitchStackTarget = null;
            if (pariWitchStackRemaining > 0 && Primary != null)
            {
                var ordered = Party.Where(pm => pm.Slot is >= 0 and < 64)
                    .Select(pm => Actors.GetValueOrDefault(pm.EntityId))
                    .Where(a => a is { Actor.Dead: false })
                    .Cast<BozjaActor>()
                    .OrderBy(a => DistanceSquared(a.Actor.Position, Primary.Actor.Position))
                    .ToArray();
                if (ordered.Length > 1)
                    pariWitchStackTarget = ordered[1];
            }
        }
    }

    private Vector3 PariCurseGridToWorld(int cell)
    {
        var startX = Center.X - 20f + 5f;
        var startZ = Center.Z - 20f + 5f;
        return new(startX + (cell % 4) * 10f, 0f, startZ + (cell / 4) * 10f);
    }

    private static bool Cross40x4Contains(Vector3 point, Vector3 origin)
        => (MathF.Abs(point.X - origin.X) <= 4f && MathF.Abs(point.Z - origin.Z) <= 40f)
        || (MathF.Abs(point.Z - origin.Z) <= 4f && MathF.Abs(point.X - origin.X) <= 40f);

    private void MarkPariCurseTiles(Vector3 origin, PariTile tile)
    {
        if (pariCurseGrid == null) return;
        for (var i = 0; i < 16; ++i)
        {
            var c = PariCurseGridToWorld(i);
            var hit = Cross40x4Contains(c, origin)
                || Cross40x4Contains(new(c.X - 5f, 0f, c.Z - 5f), origin)
                || Cross40x4Contains(new(c.X - 5f, 0f, c.Z + 5f), origin)
                || Cross40x4Contains(new(c.X + 5f, 0f, c.Z - 5f), origin)
                || Cross40x4Contains(new(c.X + 5f, 0f, c.Z + 5f), origin);
            if (!hit) continue;
            if (tile == PariTile.R) pariCurseGrid[i] = PariTile.R;
            else if (tile == PariTile.B && pariCurseGrid[i] != PariTile.R) pariCurseGrid[i] = PariTile.B;
        }
    }

    private List<int[]> GeneratePariCurseSafeSpots()
    {
        if (pariCurseGrid == null || pariCurseBlueTracker == null)
            return [];
        MarkPariCurseTiles(pariCurseBlueTracker.Actor.Position, PariTile.B);
        foreach (var r in pariCurseRedCrystals)
            MarkPariCurseTiles(r.Actor.Position, PariTile.R);

        var results = new List<int[]>();
        var seen = new HashSet<(int, int, int)>();
        for (var y = 0; y < 4; ++y)
        {
            for (var x = 0; x < 4; ++x)
            {
                int[][] orientations =
                [
                    [y * 4 + x, y * 4 + x + 1, y * 4 + x + 2, (y + 1) * 4 + x, (y + 2) * 4 + x],
                    [y * 4 + x, y * 4 + x + 1, y * 4 + x + 2, (y - 1) * 4 + x, (y - 2) * 4 + x],
                    [y * 4 + x, y * 4 + x - 1, y * 4 + x - 2, (y + 1) * 4 + x, (y + 2) * 4 + x],
                    [y * 4 + x, y * 4 + x - 1, y * 4 + x - 2, (y - 1) * 4 + x, (y - 2) * 4 + x],
                ];
                foreach (var s in orientations)
                {
                    if (s.Any(id => id < 0 || id >= 16)) continue;
                    int p0 = s[0], p1 = s[1], p2 = s[2], p3 = s[3], p4 = s[4];
                    if (pariCurseGrid[p1] != PariTile.R || pariCurseGrid[p3] != PariTile.R) continue;
                    int blues = 0, empties = 0;
                    foreach (var p in new[] { p0, p2, p4 })
                    {
                        if (pariCurseGrid[p] == PariTile.B) ++blues;
                        if (pariCurseGrid[p] == PariTile.E) ++empties;
                    }
                    if (blues != 2 || empties != 1) continue;
                    int empty = -1, b1 = -1, b2 = -1;
                    foreach (var p in new[] { p0, p2, p4 })
                    {
                        if (pariCurseGrid[p] == PariTile.E) empty = p;
                        else if (b1 == -1) b1 = p;
                        else b2 = p;
                    }
                    if (seen.Add((Math.Min(b1, b2), Math.Max(b1, b2), empty)))
                        results.Add([b1, b2, empty]);
                }
            }
        }
        if (results.Count == 0)
            return [];
        int[] allowed = pariCurseSafeHalf == PariSafeHalf.North
            ? [0, 1, 2, 3, 4, 5, 6, 8, 9, 12]
            : [3, 6, 7, 9, 10, 11, 12, 13, 14, 15];
        return results.Where(t => allowed.Contains(t[0]) && allowed.Contains(t[1]) && allowed.Contains(t[2])).ToList();
    }

    private int? ResolvePariCurseAssignment(List<int[]> safeSpots)
    {
        if (pariCurseGrid == null) return null;
        var hasTank = false;
        var hasHealer = false;
        var hasMelee = false;
        var hasRanged = false;
        foreach (var pm in Party.Where(p => p.Slot is >= 0 and < 4))
            if (Actors.TryGetValue(pm.EntityId, out var a))
                switch (C01AmtRole(a.Actor.ClassJob))
                {
                    case 1: hasTank = true; break;
                    case 2: hasHealer = true; break;
                    case 3: hasMelee = true; break;
                    case 4: hasRanged = true; break;
                }
        if (!hasTank || !hasHealer || !hasMelee || !hasRanged)
            return null;

        int[] orderedSpots = [];
        if (safeSpots.Count > 0)
        {
            var s = safeSpots[0];
            var northNum = pariCurseSafeHalf == PariSafeHalf.South ? s.Min() : s.Max();
            var other = s.Where(t => t != northNum).ToArray();
            var second = pariCurseSafeHalf == PariSafeHalf.North ? Math.Min(other[0], other[1]) : Math.Max(other[0], other[1]);
            var third = other[0] == second ? other[1] : other[0];
            orderedSpots = [northNum, second, third];
        }

        var emptyTile = 0;
        var blueTiles = new List<int>();
        foreach (var spot in orderedSpots)
        {
            if (pariCurseGrid[spot] == PariTile.E) emptyTile = spot;
            if (pariCurseGrid[spot] == PariTile.B) blueTiles.Add(spot);
        }

        var localViewer = Actors.GetValueOrDefault(SourcePlayerId) ?? Actors.GetValueOrDefault(Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? 0);
        if (localViewer == null) return null;

        static int PriorityForRole(int role) => role switch { 1 => 0, 3 => 1, 4 => 2, 2 => 3, _ => -1 };
        var players = Party.Where(p => p.Slot is >= 0 and < 4)
            .Select(p => Actors.GetValueOrDefault(p.EntityId))
            .Where(a => a != null)
            .Select(a => new
            {
                Actor = a!,
                Fire = a!.Statuses.OfType<ReplayStatus>().Any(st => st.Id == 4617u),
                Spread = a.Statuses.OfType<ReplayStatus>().Any(st => st.Id == 4615u),
                Priority = PriorityForRole(C01AmtRole(a.Actor.ClassJob)),
            })
            .ToList();
        var me = players.FirstOrDefault(p => ReferenceEquals(p.Actor, localViewer));
        if (me == null) return null;
        if (!me.Fire) return emptyTile;
        if (blueTiles.Count < 2) return null;

        var firePlayers = players.Where(p => p.Fire).OrderBy(p => p.Priority).ToList();
        if (firePlayers.Count == 2)
        {
            var idx = firePlayers.FindIndex(p => ReferenceEquals(p.Actor, localViewer));
            return idx >= 0 && idx < blueTiles.Count ? blueTiles[idx] : null;
        }
        if (firePlayers.Count == 3)
        {
            var spread = firePlayers.FirstOrDefault(p => p.Spread);
            return spread != null && ReferenceEquals(localViewer, spread.Actor) ? blueTiles[1] : blueTiles[0];
        }
        return null;
    }

    private IEnumerable<BozjaAoe> C013PariVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!C01AmtHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "RedCrystals" or "RedCrystals2":
            {
                var danger = rule.Component == "RedCrystals2";
                var max = danger ? 2 : 3;
                foreach (var c in pariRedCrystalCasts.OrderBy(c => c.Activation).Take(max))
                    yield return new(c with { ShapeOverride = C013CrossShape }, danger, true);
                break;
            }
            case "Fireflight" or "Fableflight":
            {
                var paths = rule.Component == "Fireflight" ? pariFireflightPaths : pariFableflightPaths;
                var side = rule.Component == "Fireflight" ? pariFireflightSide : pariFableflightSide;
                var dirOffset = side == 1 ? MathF.PI / 2f : -MathF.PI / 2f;
                var shown = 0;
                foreach (var p in paths)
                {
                    if (shown >= 2) break;
                    var dx = p.End.X - p.Start.X;
                    var dz = p.End.Z - p.Start.Z;
                    var finalRot = MathF.Atan2(dx, dz);
                    var shape = p.PositionIndex == 2 ? C013FireflightNarrow : C013FireflightWide;
                    yield return new(new(-shown - 1, rule, Primary!, p.Start, finalRot, default)
                    {
                        ShapeOverride = new RotationOffsetTemplate(shape, dirOffset),
                    }, shown < 1, shown < 1);
                    ++shown;
                }
                break;
            }
            case "WheelOfFableFlight":
                for (var i = 0; i < pariWheelAoes.Count; ++i)
                    yield return new(new(-i - 1, rule, Primary!, pariWheelAoes[i].Origin, pariWheelAoes[i].Rotation,
                        pariWheelAoes[i].Activation)
                    {
                        ShapeOverride = new RotationOffsetTemplate(C013WheelRect, pariWheelAoes[i].DirOffset),
                    }, false, true);
                break;
            case "FireFlightFourLongNight" or "CharmedFlightFourNights":
                if (Primary != null)
                {
                    var shown = 0;
                    foreach (var rot in pariFourNightRotations.Take(2))
                    {
                        yield return new(new(-shown - 1, rule, Primary, Primary.Actor.Position with { Y = 0f }, rot, default)
                        {
                            ShapeOverride = C013FourNightCone,
                        }, shown == 0, shown == 0);
                        ++shown;
                    }
                }
                break;
            case "BurningPillar":
                for (var i = 0; i < pariBurningPillars.Count; ++i)
                    yield return new(new(-i - 1, rule, Primary!, pariBurningPillars[i], 0f, default)
                    {
                        ShapeOverride = C013BurningPillarCircle,
                    }, true, true);
                break;
            case "FireOfVictory":
                if (viewer != null)
                    foreach (var (_, tgt, act) in pariVictoryBaits)
                        if (!ReferenceEquals(tgt, viewer))
                            yield return new(new(-tgt.BirthOrder, rule, tgt, tgt.Actor.Position with { Y = 0f }, 0f, act)
                            {
                                ShapeOverride = C013VictoryCircle,
                            }, false, false);
                break;
            case "ParisCurse":
                if (pariCurseGrid != null && Primary != null)
                {
                    if (pariCurseAssignment is { } tile)
                        yield return new(new(-1, rule, Primary, PariCurseGridToWorld(tile), 0f, Now)
                        {
                            ShapeOverride = C013CellSquare,
                        }, false, false, SafeColor: true);
                    else if (pariCurseSafeTiles.Count > 0)
                    {
                        var i = 0;
                        foreach (var t in pariCurseSafeTiles[0])
                            yield return new(new(-(++i), rule, Primary, PariCurseGridToWorld(t), 0f, Now)
                            {
                                ShapeOverride = C013CellSquare,
                            }, false, false, SafeColor: pariCurseGrid[t] == PariTile.B);
                    }
                }
                break;
        }
    }

    internal IEnumerable<Vector3> C013PariGridCenters(BozjaRule rule)
    {
        if (!IsC01AmtPari || !Active || rule.Component != "ParisCurse" || !C01AmtHas("ParisCurse") || pariCurseGrid == null)
            yield break;
        for (var i = 0; i < 16; ++i)
            yield return PariCurseGridToWorld(i);
    }

    internal IEnumerable<(Vector3 Center, float Radius, bool Safe, bool Danger)> C013PariOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01AmtPari || !Active || !C01AmtHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "FireOfVictory":
                foreach (var (_, tgt, _) in pariVictoryBaits)
                    if (ReferenceEquals(tgt, viewer))
                        yield return (tgt.Actor.Position, 4f, false, true);
                break;
            case "KindleFlameStackIcon":
                foreach (var t in pariKindleTargets)
                    yield return (t.Actor.Position, 6f, true, false);
                break;
            case "FireflightStackSpread":
                foreach (var (t, _) in pariFireflightStacks)
                    yield return (t.Actor.Position, 3f, !ReferenceEquals(t, viewer), !ReferenceEquals(t, viewer) && pariFireflightSpreads.Any(s => ReferenceEquals(s.Target, viewer)));
                foreach (var (t, _) in pariFireflightSpreads)
                    if (!t.Actor.Dead)
                        yield return (t.Actor.Position, 3f, false, true);
                break;
            case "WheelofFableFlightStackSpread":
                foreach (var (t, _) in pariWheelStacks)
                    yield return (t.Actor.Position, 6f, !ReferenceEquals(t, viewer), !ReferenceEquals(t, viewer) && pariWheelSpreads.Any(s => ReferenceEquals(s.Target, viewer)));
                foreach (var (t, _) in pariWheelSpreads)
                    if (!t.Actor.Dead)
                        yield return (t.Actor.Position, 6f, false, true);
                break;
            case "WitchHunt":
                if (pariWitchBaitTarget != null && ReferenceEquals(pariWitchBaitTarget, viewer))
                    yield return (pariWitchBaitTarget.Actor.Position, 3f, false, true);
                break;
            case "WitchHuntStack":
                if (pariWitchStackTarget != null)
                    yield return (pariWitchStackTarget.Actor.Position, 3f, true, false);
                break;
            case "BurningPillarSpreads":
                foreach (var (t, _) in pariHotFootSpreads)
                    if (!t.Actor.Dead)
                        yield return (t.Actor.Position, 10f, false, true);
                break;
        }
    }

    internal BozjaActor? C013PariChainPartner(BozjaActor viewer)
    {
        if (!IsC01AmtPari || !Active || !C01AmtHas("FireChains"))
            return null;
        var slot = ViewerSlot(viewer);
        return (uint)slot < 64 ? pariFireChainPartner[slot] : null;
    }

    internal IEnumerable<(Vector3 Center, bool Safe)> C013PariDoublingTowers(BozjaActor viewer)
    {
        if (!IsC01AmtPari || !Active || !C01AmtHas("Doubling"))
            yield break;
        if (pariDoublingEastTowers.Count != 2 || pariDoublingWestTowers.Count != 2)
            SortPariDoublingTowers();
        var priority = pariDoublingPriorityPlayers.Take(2).Contains(viewer.Actor.Id);
        var east = pariDoublingEastPlayers.Contains(viewer.Actor.Id);
        var list = east ? pariDoublingEastTowers : pariDoublingWestTowers;
        var targetId = list.Count >= 2 ? list[priority ? 0 : 1].ActorId : 0UL;
        foreach (var (pos, id, _) in pariDoublingTowers.Take(4))
            yield return (pos, id == targetId);
    }

    private void SortPariDoublingTowers()
    {
        pariDoublingEastTowers.Clear();
        pariDoublingWestTowers.Clear();
        foreach (var t in pariDoublingTowers)
        {
            if (t.Position.X > Center.X) pariDoublingEastTowers.Add(t);
            else pariDoublingWestTowers.Add(t);
        }
        pariDoublingEastTowers.Sort((a, b) => PariDoublingTowerAngle(a.Position, true).CompareTo(PariDoublingTowerAngle(b.Position, true)));
        pariDoublingWestTowers.Sort((a, b) => PariDoublingTowerAngle(a.Position, false).CompareTo(PariDoublingTowerAngle(b.Position, false)));
    }

    private float PariDoublingTowerAngle(Vector3 pos, bool east)
    {
        var angle = MathF.Atan2(pos.X - Center.X, pos.Z - Center.Z);
        var startAngle = east ? (pariDoublingSide == 1 ? MathF.PI : 0f) : (pariDoublingSide == 1 ? 0f : MathF.PI);
        var delta = angle - startAngle;
        while (delta <= -MathF.PI) delta += MathF.Tau;
        while (delta > MathF.PI) delta -= MathF.Tau;
        if (pariDoublingSide == 1) delta = -delta;
        if (delta < 0f) delta += MathF.Tau;
        return delta;
    }

    private IEnumerable<string> C013PariGlobalHints(BozjaRule rule)
    {
        if (!C01AmtHas(rule.Component))
            yield break;
        if ((rule.Component == "HeatBurst" && pariHeatBurstCast != null)
            || (rule.Component == "SpurningFlames" && pariSpurningCast != null)
            || (rule.Component == "ScouringScorn" && pariScouringCast != null))
            yield return "Raidwide";
        else if (rule.Component == "FireOfVictory" && pariVictoryBaits.Count > 0)
            yield return "Tankbuster cleave";
        else if (rule.Component == "WitchHunt" && pariWitchOrder.Count > 0)
            yield return string.Join(" -> ", pariWitchOrder.Select(c => c ? "Close" : "Far"));
    }

    private IEnumerable<BozjaHint> C013PariHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!C01AmtHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "KindleFlameStackIcon":
            {
                if (pariKindleTargets.Count == 0) yield break;
                var foundSelf = false;
                var foundOther = false;
                foreach (var t in pariKindleTargets)
                {
                    if (ReferenceEquals(t, viewer)) foundSelf = true;
                    else if (DistanceSquared(t.Actor.Position, viewer.Actor.Position) <= 36f) foundOther = true;
                }
                if (foundSelf) yield return new("Stack with other targets!", !foundOther);
                break;
            }
            case "FireflightStackSpread":
                foreach (var h in UniformStackSpreadHints(viewer, pariFireflightStacks, pariFireflightSpreads, 3f, 3f))
                    yield return h;
                break;
            case "WheelofFableFlightStackSpread":
                foreach (var h in UniformStackSpreadHints(viewer, pariWheelStacks, pariWheelSpreads, 6f, 6f))
                    yield return h;
                break;
            case "BurningPillarSpreads":
                foreach (var h in UniformStackSpreadHints(viewer, [], pariHotFootSpreads, 0f, 10f))
                    yield return h;
                break;
            case "FireChains":
            {
                var slot = ViewerSlot(viewer);
                if ((uint)slot < 64 && pariFireChainPartner[slot] != null)
                    yield return new("Break the chains!");
                break;
            }
            case "FireOfVictory":
            {
                var isTarget = pariVictoryBaits.Any(b => ReferenceEquals(b.Target, viewer));
                if (isTarget)
                {
                    var clipping = Party.Any(p => Actors.TryGetValue(p.EntityId, out var a) && !a.Actor.Dead && !ReferenceEquals(a, viewer)
                        && DistanceSquared(a.Actor.Position, viewer.Actor.Position) <= 16f);
                    if (clipping) yield return new("Bait away from raid!");
                }
                if (pariVictoryBaits.Any(b => !ReferenceEquals(b.Target, viewer) && DistanceSquared(viewer.Actor.Position, b.Target.Actor.Position) <= 16f))
                    yield return new("GTFO from baited aoe!");
                break;
            }
            case "WitchHunt":
                if (pariWitchBaitTarget != null)
                {
                    if (ReferenceEquals(pariWitchBaitTarget, viewer))
                    {
                        var slot = ViewerSlot(viewer);
                        if ((uint)slot < 64 && (pariWitchForbiddenMask & (1UL << slot)) != 0)
                            yield return new("Avoid baiting!");
                        else
                        {
                            var clipping = Party.Any(p => Actors.TryGetValue(p.EntityId, out var a) && !a.Actor.Dead && !ReferenceEquals(a, viewer)
                                && DistanceSquared(a.Actor.Position, viewer.Actor.Position) <= 9f);
                            if (clipping) yield return new("Bait away from raid!");
                        }
                    }
                    else if (DistanceSquared(viewer.Actor.Position, pariWitchBaitTarget.Actor.Position) <= 9f)
                        yield return new("GTFO from baited aoe!");
                }
                break;
            case "Doubling" when pariDoublingTowers.Count > 0:
            {
                var party = Party.Where(p => p.Slot is >= 0 and < 64)
                    .Select(p => Actors.GetValueOrDefault(p.EntityId))
                    .Where(a => a is { Actor.Dead: false })
                    .Cast<BozjaActor>()
                    .ToArray();
                var soakedIdx = -1;
                for (var i = 0; i < pariDoublingTowers.Count; ++i)
                    if (DistanceSquared(viewer.Actor.Position, pariDoublingTowers[i].Position) <= 16f)
                    { soakedIdx = i; break; }
                if (soakedIdx >= 0)
                {
                    var count = party.Count(p => DistanceSquared(p.Actor.Position, pariDoublingTowers[soakedIdx].Position) <= 16f);
                    if (count < 1) yield return new("Too few soakers in the tower!");
                    else if (count > 1) yield return new("Too many soakers in the tower!");
                    else yield return new("Soak the tower!", false);
                }
                else if (pariDoublingTowers.Any(t => party.Count(p => DistanceSquared(p.Actor.Position, t.Position) <= 16f) < 1))
                    yield return new("Soak the tower!");
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> C013PariNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!C01AmtHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "RedCrystals" or "RedCrystals2":
            case "WheelOfFableFlight":
            case "BurningPillar":
            case "Fireflight" or "Fableflight":
            case "FireFlightFourLongNight" or "CharmedFlightFourNights":
            {
                var i = 0;
                foreach (var aoe in C013PariVisible(viewer, rule).Where(a => a.Risky))
                {
                    var shape = aoe.Cast.Shape;
                    var rot = aoe.Cast.Rotation;
                    if (shape is RotationOffsetTemplate offset) { shape = offset.Inner; rot += offset.OffsetRadians; }
                    yield return new($"c013pari/{rule.Component}/{i++}", rule.Component, aoe.Cast.Activation,
                        shape, aoe.Cast.Origin, rot);
                }
                break;
            }
            case "FireOfVictory":
            {
                var i = 0;
                foreach (var (_, tgt, act) in pariVictoryBaits)
                {
                    if (!ReferenceEquals(tgt, viewer))
                        yield return new($"c013pari/victory/{i++}", rule.Component, act, C013VictoryCircle, tgt.Actor.Position, 0f);
                    else
                        foreach (var pm in Party.Where(p => p.Slot is >= 0 and < 64))
                            if (Actors.TryGetValue(pm.EntityId, out var a) && !a.Actor.Dead && !ReferenceEquals(a, viewer))
                                yield return new($"c013pari/victory/bait/{i++}", rule.Component, act, C013VictoryCircle, a.Actor.Position, 0f);
                }
                break;
            }
            case "KindleFlameStackIcon":
            {
                var others = pariKindleTargets.Where(t => !ReferenceEquals(t, viewer)).Select(t => t.Actor.Position).ToArray();
                if (pariKindleTargets.Any(t => ReferenceEquals(t, viewer)))
                    yield return new("c013pari/kindle", rule.Component, pariKindleActivation, null, default, 0f,
                        others, JoinRadius: 6f, JoinRadii: others.Length == 0 ? [] : null);
                break;
            }
            case "FireflightStackSpread":
                foreach (var z in UniformStackSpreadNavigation(viewer, rule.Component, pariFireflightStacks, pariFireflightSpreads, 3f, C013WitchCircle))
                    yield return z;
                break;
            case "WheelofFableFlightStackSpread":
                foreach (var z in UniformStackSpreadNavigation(viewer, rule.Component, pariWheelStacks, pariWheelSpreads, 6f, C013TidalSpreadNavCircle()))
                    yield return z;
                break;
            case "BurningPillarSpreads":
                foreach (var z in UniformStackSpreadNavigation(viewer, rule.Component, [], pariHotFootSpreads, 0f, C013BurningPillarNavCircle))
                    yield return z;
                break;
            case "FireChains":
            {
                var slot = ViewerSlot(viewer);
                if ((uint)slot < 64 && pariFireChainPartner[slot] is { } partner)
                {
                    var dist = MathF.Sqrt(DistanceSquared(partner.Actor.Position, viewer.Actor.Position));
                    yield return new("c013pari/chains", rule.Component, Now.AddSeconds(10d),
                        new CircleTemplate(dist + 1f), partner.Actor.Position, 0f);
                }
                break;
            }
            case "WitchHunt":
                if (pariWitchBaitTarget != null && !ReferenceEquals(pariWitchBaitTarget, viewer))
                    yield return new("c013pari/wh", rule.Component, pariWitchNextActivation, C013WitchCircle,
                        pariWitchBaitTarget.Actor.Position, 0f);
                break;
            case "WitchHuntStack":
                if (pariWitchStackTarget != null)
                {
                    if (!ReferenceEquals(pariWitchStackTarget, viewer))
                        yield return new("c013pari/whs/join", rule.Component, pariWitchStackNextActivation, null, default, 0f,
                            [pariWitchStackTarget.Actor.Position], JoinRadius: 3f);
                    else
                    {
                        var buddies = Party.Where(p => p.Slot is >= 0 and < 64)
                            .Select(p => Actors.GetValueOrDefault(p.EntityId))
                            .Where(a => a is { Actor.Dead: false } && !ReferenceEquals(a, viewer))
                            .Select(a => a!.Actor.Position)
                            .ToArray();
                        if (buddies.Length > 0)
                            yield return new("c013pari/whs/self", rule.Component, pariWitchStackNextActivation, null, default, 0f,
                                buddies, JoinRadius: 2f);
                    }
                }
                break;
            case "Doubling" when pariDoublingTowers.Count > 0:
            {
                var party = Party.Where(p => p.Slot is >= 0 and < 64)
                    .Select(p => Actors.GetValueOrDefault(p.EntityId))
                    .Where(a => a is { Actor.Dead: false })
                    .Cast<BozjaActor>()
                    .ToArray();
                var inTower = false;
                var missing = false;
                var candidates = new List<Vector3>();
                var avoids = new List<(Vector3 Position, ulong ActorId, DateTime Activation)>();
                foreach (var t in pariDoublingTowers)
                {
                    var isInside = DistanceSquared(viewer.Actor.Position, t.Position) <= 16f;
                    var count = party.Count(p => DistanceSquared(p.Actor.Position, t.Position) <= 16f);
                    if (isInside && count == 1) inTower = true;
                    if (count < 1) missing = true;
                    if (count < 1 || isInside && count == 1)
                        candidates.Add(t.Position);
                    else if (count > 1 || !isInside && count == 1)
                        avoids.Add(t);
                }
                if (candidates.Count > 0 && (avoids.Count == 0 || inTower || missing))
                    yield return new("c013pari/doubling/join", rule.Component, pariDoublingTowers[0].Activation,
                        null, default, 0f, [.. candidates], JoinRadius: 4f);
                else if (!inTower)
                    foreach (var a in avoids)
                        yield return new($"c013pari/doubling/avoid/{a.ActorId}", rule.Component, pariDoublingTowers[0].Activation,
                            C013TowerCircle, a.Position, 0f);
                break;
            }
        }
    }

    private static GeometryTemplate C013TidalSpreadNavCircle() => new CircleTemplate(6f);

    private IEnumerable<BozjaDamage> C013PariDamage(BozjaRule rule)
    {
        if (!C01AmtHas(rule.Component))
            yield break;
        if (rule.Component == "HeatBurst" && pariHeatBurstCast != null)
            yield return new(PartyMask(_ => true), pariHeatBurstCast.Activation, "Raidwide");
        else if (rule.Component == "SpurningFlames" && pariSpurningCast != null)
            yield return new(PartyMask(_ => true), pariSpurningCast.Activation, "Raidwide");
        else if (rule.Component == "ScouringScorn" && pariScouringCast != null)
            yield return new(PartyMask(_ => true), pariScouringCast.Activation, "Raidwide");
        else if (rule.Component == "FireOfVictory" && pariVictoryBaits.Count > 0)
        {
            ulong mask = 0;
            var first = DateTime.MaxValue;
            foreach (var (_, tgt, act) in pariVictoryBaits)
            {
                var slot = ViewerSlot(tgt);
                if ((uint)slot < 64) mask |= 1UL << slot;
                if (act < first) first = act;
            }
            if (mask != 0) yield return new(mask, first, "Tankbuster");
        }
        else if (rule.Component == "WitchHuntStack" && pariWitchStackTarget != null)
            yield return new(ulong.MaxValue, pariWitchStackNextActivation, "Shared");
        else if (rule.Component == "FireflightStackSpread")
            foreach (var d in UniformStackSpreadDamage(pariFireflightStacks, pariFireflightSpreads))
                yield return d;
        else if (rule.Component == "WheelofFableFlightStackSpread")
            foreach (var d in UniformStackSpreadDamage(pariWheelStacks, pariWheelSpreads))
                yield return d;
        else if (rule.Component == "BurningPillarSpreads")
            foreach (var d in UniformStackSpreadDamage([], pariHotFootSpreads))
                yield return d;
        else if (rule.Component == "Doubling" && pariDoublingTowers.Count > 0)
        {
            ulong mask = 0;
            foreach (var t in pariDoublingTowers)
                mask |= PartyMask(p => DistanceSquared(p.Actor.Position, t.Position) <= 16f);
            yield return new(mask, pariDoublingTowers[0].Activation, "Raidwide");
        }
    }
}
