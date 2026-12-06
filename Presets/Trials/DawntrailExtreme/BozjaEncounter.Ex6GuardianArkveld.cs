using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate DtEx6ChainbladeBlowRect = RayRectangleTemplate.Symmetric(4f, 40f);
    private static readonly GeometryTemplate DtEx6CleaveRect = RayRectangleTemplate.Symmetric(28f, 80f);
    private static readonly GeometryTemplate DtEx6SiegeFirstRect = RayRectangleTemplate.Symmetric(8f, 40f);
    private static readonly GeometryTemplate DtEx6SiegeGuardianRect = RayRectangleTemplate.Symmetric(16f, 40f);
    private static readonly GeometryTemplate DtEx6SiegeWyvernRect = RayRectangleTemplate.Symmetric(18f, 40f);
    private static readonly GeometryTemplate DtEx6Exa1Rect = RayRectangleTemplate.Symmetric(40f, 8f);
    private static readonly GeometryTemplate DtEx6Exa2Rect1 = RayRectangleTemplate.Symmetric(8f, 40f);
    private static readonly GeometryTemplate DtEx6Exa2Rect2 = RayRectangleTemplate.Symmetric(4f, 40f);
    private static readonly GeometryTemplate DtEx6CircleSmall = new CircleTemplate(6f);
    private static readonly GeometryTemplate DtEx6CircleBig = new CircleTemplate(12f);
    private static readonly GeometryTemplate DtEx6WealRect = RayRectangleTemplate.Symmetric(6f, 60f);
    private static readonly GeometryTemplate DtEx6ChaseCone = new FanTemplate(60f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate[] DtEx6ConcentricShapes =
    [
        new CircleTemplate(8f),
        new DonutTemplate(8f, 14f),
        new DonutTemplate(14f, 20f),
        new DonutTemplate(20f, 26f),
    ];

    private sealed class DtEx6ExaLine(Vector3 next, Vector3 advance, DateTime nextExplosion, double timeToMove, int explosionsLeft, int maxShown, float rotation)
    {
        public Vector3 Next = next;
        public readonly Vector3 Advance = advance;
        public DateTime NextExplosion = nextExplosion;
        public readonly double TimeToMove = timeToMove;
        public int ExplosionsLeft = explosionsLeft;
        public readonly int MaxShown = maxShown;
        public readonly float Rotation = rotation;
    }

    private sealed class DtEx6RushAoe(GeometryTemplate shape, Vector3 origin, float rotation, DateTime activation, bool danger)
    {
        public readonly GeometryTemplate Shape = shape;
        public readonly Vector3 Origin = origin;
        public readonly float Rotation = rotation;
        public readonly DateTime Activation = activation;
        public bool Danger = danger;
    }

    private sealed class DtEx6AoeEntry(GeometryTemplate shape, Vector3 origin, float rotation, DateTime activation, ulong actorId = 0, bool danger = false, bool risky = true)
    {
        public readonly GeometryTemplate Shape = shape;
        public Vector3 Origin = origin;
        public readonly float Rotation = rotation;
        public readonly DateTime Activation = activation;
        public readonly ulong ActorId = actorId;
        public bool Danger = danger;
        public bool Risky = risky;
    }

    private sealed class DtEx6ConcentricSeq(Vector3 origin, DateTime nextActivation)
    {
        public readonly Vector3 Origin = origin;
        public DateTime NextActivation = nextActivation;
        public int NumCastsDone;
    }

    private DateTime? dtEx6RoarActivation;
    private readonly List<(ulong ActorId, DateTime Activation)> dtEx6ForgedFuries = [];
    private int dtEx6RoarCasts;
    private int dtEx6FuryCasts;
    private int dtEx6CleaveCasts;
    private int dtEx6SiegeCasts;
    private int dtEx6CircleCasts;
    private int dtEx6RushNumCharges;
    private int dtEx6RushCasts;
    private int dtEx6SteeltailCasts;
    private int dtEx6TowerCasts;
    private int dtEx6Exa2Casts;
    private int dtEx6VengeanceCasts;
    private int dtEx6CrystalCasts;
    private int dtEx6ChainCircleCasts;
    private int dtEx6WealAoeCasts;
    private int dtEx6WhiteFlashFinished;
    private int dtEx6WildFinishedSpreads;
    private int dtEx6ChainFinishedStacks;

    private readonly List<DtEx6AoeEntry> dtEx6Cleaves = [];
    private readonly List<DtEx6AoeEntry> dtEx6Sieges = [];
    private readonly List<(ulong ActorId, Vector3 Offset)> dtEx6SiegeOffsets = [];
    private readonly List<EwExStackEntry> dtEx6WhiteFlashStacks = [];
    private readonly List<EwExStackEntry> dtEx6DragonsparkStacks = [];
    private readonly List<EwExSpreadEntry> dtEx6WildSpreads = [];
    private readonly List<EwExStackEntry> dtEx6ChainStacks = [];

    private readonly List<DtEx6ExaLine> dtEx6Exa1Lines = [];
    private readonly List<DtEx6AoeEntry> dtEx6Exa2Aoes = [];
    private readonly List<DtEx6RushAoe> dtEx6RushAoes = [];
    private readonly List<DtEx6ConcentricSeq> dtEx6ConcentricSeqs = [];

    private readonly List<SbExTower> dtEx6Towers = [];
    private readonly List<ulong> dtEx6TowerTypes = [];
    private ulong dtEx6TowerForbidden;
    private bool dtEx6TowersAoesStarted;
    private bool dtEx6TowersAoesEnded;

    private readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation)> dtEx6Crystals = [];
    private bool dtEx6CrystalsAdded;
    private readonly List<DtEx6ExaLine> dtEx6VengeanceLines = [];

    private readonly uint[] dtEx6ChaseOrder = new uint[64];
    private readonly List<EwExBait> dtEx6ChaseBaits = [];
    private bool dtEx6ChaseIsCcw;
    private bool dtEx6ChaseActive;
    private bool dtEx6ChaseIconsAssigned;
    private int dtEx6ChaseBaitCasts;
    private DtEx6AoeEntry? dtEx6ChaseAoe;
    private int dtEx6ChaseAoeCasts;

    private readonly List<EwExBait> dtEx6WealBaits = [];
    private int dtEx6WealFinishedLasers;

    internal int DtEx6RoarCasts => dtEx6RoarCasts;
    internal int DtEx6FuryCasts => dtEx6FuryCasts;
    internal int DtEx6CleaveCasts => dtEx6CleaveCasts;
    internal int DtEx6SiegeCasts => dtEx6SiegeCasts;
    internal int DtEx6CircleCasts => dtEx6CircleCasts;
    internal int DtEx6RushNumCharges => dtEx6RushNumCharges;
    internal int DtEx6RushCasts => dtEx6RushCasts;
    internal int DtEx6SteeltailCasts => dtEx6SteeltailCasts;
    internal int DtEx6TowerCasts => dtEx6TowerCasts;
    internal int DtEx6Exa2Casts => dtEx6Exa2Casts;
    internal int DtEx6VengeanceCasts => dtEx6VengeanceCasts;
    internal int DtEx6CrystalCasts => dtEx6CrystalCasts;
    internal int DtEx6ChainCircleCasts => dtEx6ChainCircleCasts;
    internal int DtEx6WealAoeCasts => dtEx6WealAoeCasts;
    internal int DtEx6WhiteFlashFinished => dtEx6WhiteFlashFinished;
    internal int DtEx6WildFinishedSpreads => dtEx6WildFinishedSpreads;
    internal int DtEx6ChainFinishedStacks => dtEx6ChainFinishedStacks;
    internal bool DtEx6Exa1HasLines => dtEx6Exa1Lines.Count != 0;
    internal bool DtEx6ConcentricHasSequences => dtEx6ConcentricSeqs.Count != 0;
    internal bool DtEx6HasTowers => dtEx6Towers.Count != 0;
    internal bool DtEx6HasCircleCasters => Casts.Any(c => c.Rule.Component == "WyvernsRadianceGuardianResonanceCircle");
    internal bool DtEx6VengeanceHasLines => dtEx6VengeanceLines.Count != 0;
    internal bool DtEx6ChaseIconsAssigned => dtEx6ChaseIconsAssigned;
    internal int DtEx6ChaseBaitCasts => dtEx6ChaseBaitCasts;
    internal int DtEx6ChaseAoeCasts => dtEx6ChaseAoeCasts;
    internal bool DtEx6WealHasBaits => dtEx6WealBaits.Count != 0;
    internal int DtEx6WealFinishedLasers => dtEx6WealFinishedLasers;
    internal void DtEx6ResetWealAoe() => dtEx6WealAoeCasts = 0;

    private static readonly (float X, float Z, float Rot)[] DtEx6Exa2Table44 = BuildDtEx6Exa2Table44();
    private static readonly (float X, float Z, float Rot)[] DtEx6Exa2TableNeg89 = BuildDtEx6Exa2TableNeg89();

    private static (float X, float Z, float Rot)[] BuildDtEx6Exa2Table44()
    {
        var a45 = 44.998f * MathConstants.DegToRad;
        var am45 = -45.003f * MathConstants.DegToRad;
        return
        [
            (85.832f, 85.832f, a45), (114.122f, 85.832f, am45),
            (109.88f, 81.59f, am45), (90.074f, 81.59f, a45), (81.590f, 90.074f, a45), (118.364f, 90.074f, am45),
            (121.202f, 92.912f, am45), (107.042f, 78.782f, am45), (78.782f, 92.912f, a45), (92.912f, 78.782f, a45),
            (95.75f, 75.944f, a45), (124.041f, 95.750f, am45), (104.234f, 75.944f, am45), (75.944f, 95.75f, a45),
            (126.848f, 98.558f, am45), (101.396f, 73.106f, am45), (98.558f, 73.106f, a45), (73.106f, 98.558f, a45),
            (126.848f, 98.558f, am45), (101.396f, 73.106f, am45), (98.558f, 73.106f, a45), (73.106f, 98.558f, a45),
            (104.234f, 75.944f, am45), (124.041f, 95.75f, am45), (95.75f, 75.944f, a45), (75.944f, 95.75f, a45),
            (78.782f, 92.912f, a45), (107.042f, 78.782f, am45), (121.202f, 92.912f, am45), (92.912f, 78.782f, a45),
            (109.88f, 81.59f, am45), (81.59f, 90.074f, a45), (118.364f, 90.074f, am45), (90.074f, 81.590f, a45),
            (112.718f, 84.428f, am45), (115.526f, 87.266f, am45), (87.266f, 84.428f, a45), (84.428f, 87.266f, a45),
            (84.428f, 87.266f, a45), (115.526f, 87.266f, am45), (112.718f, 84.428f, am45), (87.266f, 84.428f, a45),
            (109.88f, 81.59f, am45), (118.364f, 90.074f, am45), (90.074f, 81.59f, a45), (81.59f, 90.074f, a45),
            (121.202f, 92.912f, am45), (78.782f, 92.912f, a45), (107.042f, 78.782f, am45), (92.912f, 78.782f, a45),
            (104.234f, 75.944f, am45), (124.041f, 95.750f, am45), (95.750f, 75.944f, a45), (75.944f, 95.750f, a45),
            (73.106f, 98.558f, a45), (126.848f, 98.558f, am45), (101.396f, 73.106f, am45), (98.558f, 73.106f, a45),
        ];
    }

    private static (float X, float Z, float Rot)[] BuildDtEx6Exa2TableNeg89()
    {
        var am180 = -179.984f * MathConstants.DegToRad;
        var am90 = -89.982f * MathConstants.DegToRad;
        return
        [
            (99.992f, 119.982f, am180), (119.982f, 99.992f, am90),
            (106.004f, 119.982f, am180), (93.980f, 119.982f, am180), (119.982f, 105.974f, am90), (119.982f, 93.98f, am90),
            (89.982f, 119.982f, am180), (110.002f, 119.982f, am180), (119.982f, 109.972f, am90), (119.982f, 89.982f, am90),
            (85.985f, 119.982f, am180), (119.982f, 85.985f, am90), (114f, 119.982f, am180), (119.982f, 113.97f, am90),
            (119.982f, 81.987f, am90), (81.987f, 119.982f, am180), (117.998f, 119.982f, am180), (119.982f, 117.968f, am90),
            (81.987f, 119.982f, am180), (117.998f, 119.982f, am180), (119.982f, 117.968f, am90), (119.982f, 81.987f, am90),
            (85.985f, 119.982f, am180), (114f, 119.982f, am180), (119.982f, 85.985f, am90), (119.982f, 113.970f, am90),
            (110.002f, 119.982f, am180), (119.982f, 89.982f, am90), (89.982f, 119.982f, am180), (119.982f, 109.972f, am90),
            (106.004f, 119.982f, am180), (119.982f, 105.974f, am90), (93.98f, 119.982f, am180), (119.982f, 93.980f, am90),
            (102.007f, 119.982f, am180), (97.978f, 119.982f, am180), (119.982f, 97.978f, am90), (119.982f, 101.976f, am90),
            (119.982f, 101.976f, am90), (102.007f, 119.982f, am180), (97.978f, 119.982f, am180), (119.982f, 97.978f, am90),
            (93.980f, 119.982f, am180), (119.982f, 93.980f, am90), (106.004f, 119.982f, am180), (119.982f, 105.974f, am90),
            (89.982f, 119.982f, am180), (119.982f, 109.972f, am90), (119.982f, 89.982f, am90), (110.002f, 119.982f, am180),
            (85.985f, 119.982f, am180), (114f, 119.982f, am180), (119.982f, 113.97f, am90), (119.982f, 85.985f, am90),
            (81.987f, 119.982f, am180), (119.982f, 117.968f, am90), (117.998f, 119.982f, am180), (119.982f, 81.987f, am90),
        ];
    }

    private void ClearDtEx6()
    {
        dtEx6RoarActivation = null;
        dtEx6ForgedFuries.Clear();
        dtEx6RoarCasts = 0;
        dtEx6FuryCasts = 0;
        dtEx6CleaveCasts = 0;
        dtEx6SiegeCasts = 0;
        dtEx6CircleCasts = 0;
        dtEx6RushNumCharges = 0;
        dtEx6RushCasts = 0;
        dtEx6SteeltailCasts = 0;
        dtEx6TowerCasts = 0;
        dtEx6Exa2Casts = 0;
        dtEx6VengeanceCasts = 0;
        dtEx6CrystalCasts = 0;
        dtEx6ChainCircleCasts = 0;
        dtEx6WealAoeCasts = 0;
        dtEx6WhiteFlashFinished = 0;
        dtEx6WildFinishedSpreads = 0;
        dtEx6ChainFinishedStacks = 0;
        dtEx6Cleaves.Clear();
        dtEx6Sieges.Clear();
        dtEx6SiegeOffsets.Clear();
        dtEx6WhiteFlashStacks.Clear();
        dtEx6DragonsparkStacks.Clear();
        dtEx6WildSpreads.Clear();
        dtEx6ChainStacks.Clear();
        dtEx6Exa1Lines.Clear();
        dtEx6Exa2Aoes.Clear();
        dtEx6RushAoes.Clear();
        dtEx6ConcentricSeqs.Clear();
        dtEx6Towers.Clear();
        dtEx6TowerTypes.Clear();
        dtEx6TowerForbidden = 0;
        dtEx6TowersAoesStarted = false;
        dtEx6TowersAoesEnded = false;
        dtEx6Crystals.Clear();
        dtEx6CrystalsAdded = false;
        dtEx6VengeanceLines.Clear();
        Array.Clear(dtEx6ChaseOrder);
        dtEx6ChaseBaits.Clear();
        dtEx6ChaseIsCcw = false;
        dtEx6ChaseActive = false;
        dtEx6ChaseIconsAssigned = false;
        dtEx6ChaseBaitCasts = 0;
        dtEx6ChaseAoe = null;
        dtEx6ChaseAoeCasts = 0;
        dtEx6WealBaits.Clear();
        dtEx6WealFinishedLasers = 0;
    }

    private void ClearDtEx6Rule(string name)
    {
        switch (name)
        {
            case "Roar":
                dtEx6RoarActivation = null;
                dtEx6RoarCasts = 0;
                break;
            case "ForgedFury":
                dtEx6ForgedFuries.Clear();
                dtEx6FuryCasts = 0;
                break;
            case "WyvernsRadianceCleave":
                dtEx6Cleaves.Clear();
                dtEx6CleaveCasts = 0;
                break;
            case "GuardianWyvernsSiegeflight":
                dtEx6Sieges.Clear();
                dtEx6SiegeOffsets.Clear();
                dtEx6SiegeCasts = 0;
                break;
            case "WhiteFlash":
                dtEx6WhiteFlashStacks.Clear();
                dtEx6WhiteFlashFinished = 0;
                break;
            case "Dragonspark":
                dtEx6DragonsparkStacks.Clear();
                break;
            case "WildEnergy":
                dtEx6WildSpreads.Clear();
                dtEx6WildFinishedSpreads = 0;
                break;
            case "ChainbladeCharge":
                dtEx6ChainStacks.Clear();
                dtEx6ChainFinishedStacks = 0;
                break;
            case "WyvernsRadianceGuardianResonanceCircle":
                dtEx6CircleCasts = 0;
                break;
            case "WyvernsRadianceExaflare1":
                dtEx6Exa1Lines.Clear();
                break;
            case "WyvernsRadianceExaflare2":
                dtEx6Exa2Aoes.Clear();
                dtEx6Exa2Casts = 0;
                break;
            case "WyvernsRadianceRush":
                dtEx6RushAoes.Clear();
                dtEx6RushNumCharges = 0;
                dtEx6RushCasts = 0;
                break;
            case "WyvernsRadianceConcentric":
                dtEx6ConcentricSeqs.Clear();
                break;
            case "SteeltailThrust":
                dtEx6SteeltailCasts = 0;
                break;
            case "GuardianResonanceTowers":
                dtEx6Towers.Clear();
                dtEx6TowerTypes.Clear();
                dtEx6TowerCasts = 0;
                dtEx6TowersAoesStarted = false;
                dtEx6TowersAoesEnded = false;
                dtEx6TowerForbidden = 0;
                foreach (var (slot, p) in EwExAllSlots())
                    if (EwExTank(p))
                        dtEx6TowerForbidden |= 1UL << slot;
                break;
            case "WyvernsRadianceChainbladeCharge":
                dtEx6ChainCircleCasts = 0;
                break;
            case "WyvernsRadianceCrackedCrystal":
                dtEx6Crystals.Clear();
                dtEx6CrystalsAdded = false;
                dtEx6CrystalCasts = 0;
                break;
            case "WyvernsVengeance":
                dtEx6VengeanceLines.Clear();
                dtEx6VengeanceCasts = 0;
                break;
            case "ClamorousChaseBait":
                Array.Clear(dtEx6ChaseOrder);
                dtEx6ChaseBaits.Clear();
                dtEx6ChaseIsCcw = false;
                dtEx6ChaseActive = false;
                dtEx6ChaseIconsAssigned = false;
                dtEx6ChaseBaitCasts = 0;
                break;
            case "ClamorousChaseAOE":
                dtEx6ChaseAoe = null;
                dtEx6ChaseAoeCasts = 0;
                break;
            case "WyvernsWeal":
                dtEx6WealBaits.Clear();
                dtEx6WealFinishedLasers = 0;
                break;
            case "WyvernsWealAOE":
                dtEx6WealAoeCasts = 0;
                break;
        }
    }

    private void ReplayDtEx6Rule(BozjaRule rule)
    {
        if (rule.Component == "GuardianResonanceTowers")
        {
            dtEx6TowerForbidden = 0;
            foreach (var (slot, p) in EwExAllSlots())
                if (EwExTank(p))
                    dtEx6TowerForbidden |= 1UL << slot;
        }
    }

    private void UpdateDtEx6()
    {
        if (EwExHas("ClamorousChaseBait") && dtEx6ChaseActive)
        {
            if (dtEx6ChaseBaits.Count < 4)
            {
                var party = EwExAllSlots().ToArray();
                while (dtEx6ChaseBaits.Count < 4)
                {
                    var count = dtEx6ChaseBaits.Count;
                    var expectedOrder = (uint)(dtEx6ChaseBaitCasts + count + 1);
                    BozjaActor? found = null;
                    for (var i = 0; i < party.Length; ++i)
                    {
                        if (dtEx6ChaseOrder[party[i].Slot] == expectedOrder)
                        {
                            found = party[i].Actor;
                            break;
                        }
                    }
                    if (found == null || Primary == null)
                        break;
                    var act = count == 0 ? Now.AddSeconds(8.3d) : dtEx6ChaseBaits[count - 1].Activation.AddSeconds(3d);
                    dtEx6ChaseBaits.Add(new(Primary, found, DtEx6CircleSmall, act));
                }
            }
        }
    }

    private void DtEx6ActorCreated(BozjaActor actor)
    {
        if (dtEx6Exa1Lines.Count > 0) { }
    }

    private void DtEx6ModelState(BozjaActor actor, byte modelState, byte animState1, byte animState2)
    {
        if (EwExHas("WyvernsWeal") && ReferenceEquals(actor, Primary) && modelState == 0 && animState1 == 0 && animState2 == 1)
            ++dtEx6WealFinishedLasers;
    }

    private void DtEx6Icon(BozjaActor actor, uint icon, ulong target)
    {
        if (EwExHas("ChainbladeCharge") && icon == 100u && Actors.GetValueOrDefault(target) is { } stackTarget)
            dtEx6ChainStacks.Add(new(stackTarget, 6f, Now.AddSeconds(8.4d), 8, 8, 0UL));

        if (EwExHas("ClamorousChaseBait") && icon is >= 404u and <= 411u)
        {
            var idx = FindPartySlotByEntityId(target);
            if (idx >= 0 && idx < 64)
            {
                dtEx6ChaseOrder[idx] = icon - 404u + 1u;
                dtEx6ChaseIconsAssigned = true;
            }
        }

        if (icon == 470u)
        {
            if (EwExHas("WyvernsWeal") && Primary != null)
                dtEx6WealBaits.Add(new(Primary, actor, DtEx6WealRect, Now.AddSeconds(8.1d)));
            if (EwExHas("WyvernsRadianceCrackedCrystal") && !dtEx6CrystalsAdded)
                DtEx6AddCrystalAoes(Now.AddSeconds(8.1d));
        }
    }

    private int FindPartySlotByEntityId(ulong entityId)
    {
        foreach (var member in Party)
            if (member.EntityId == entityId)
                return member.Slot;
        return -1;
    }

    private static Vector3 DtEx6RoundDir(float rad)
    {
        var deg = MathF.Round(rad * (180f / MathF.PI));
        var roundedRad = deg * MathConstants.DegToRad;
        var (s, c) = EwExDir(roundedRad);
        return new(s, 0f, c);
    }

    private void DtEx6AddCrystalAoes(DateTime activation)
    {
        foreach (var a in Actors.Values)
        {
            if (a.Destroyed) continue;
            if (a.Actor.Oid == 0x48E7u)
                dtEx6Crystals.Add((DtEx6CircleBig, SbExQuantized(a.Actor.Position), activation));
            else if (a.Actor.Oid == 0x48E6u)
                dtEx6Crystals.Add((DtEx6CircleSmall, SbExQuantized(a.Actor.Position), activation));
        }
        dtEx6CrystalsAdded = true;
    }

    private void DtEx6SortSieges()
    {
        if (dtEx6Sieges.Count == 2)
        {
            if (dtEx6Sieges[0].Activation > dtEx6Sieges[1].Activation)
                (dtEx6Sieges[0], dtEx6Sieges[1]) = (dtEx6Sieges[1], dtEx6Sieges[0]);
        }
        else if (dtEx6Sieges.Count >= 3)
        {
            dtEx6Sieges.Sort((a, b) => a.Activation.CompareTo(b.Activation));
        }
    }

    private bool StartDtEx6Rule(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } cast) return false;
        var aid = cast.ActionId;
        var loc = cast.Location with { Y = 0f };
        var rot = cast.Rotation ?? actor.Actor.Rotation;
        var act = AllianceRaidwideActivation(actor);

        switch (rule.Component)
        {
            case "Roar":
                dtEx6RoarActivation = act;
                return true;
            case "ForgedFury":
                dtEx6ForgedFuries.Add((actor.Actor.Id, act));
                return true;
            case "WyvernsRadianceCleave":
                if (aid is 43891u or 43892u or 45085u or 45088u)
                {
                    var (s, c) = EwExDir(rot);
                    var orthoL = new Vector3(c * 30f, 0f, -s * 30f);
                    var orthoR = new Vector3(-c * 30f, 0f, s * 30f);
                    var offset = aid is 43892u or 45088u ? orthoL : orthoR;
                    dtEx6Cleaves.Add(new(DtEx6CleaveRect, loc, rot, act));
                    dtEx6Cleaves.Add(new(DtEx6CleaveRect, loc + offset, rot, AllianceRaidwideActivation(actor, 4.1d)));
                }
                else if (aid is 43897u or 43898u or 45093u or 45096u && dtEx6Cleaves.Count != 0)
                {
                    dtEx6Cleaves[0].Origin = loc;
                }
                return true;
            case "GuardianWyvernsSiegeflight":
                switch (aid)
                {
                    case 43900u or 45099u or 43903u or 45101u:
                        dtEx6Sieges.Add(new(DtEx6SiegeFirstRect, loc, rot, act, actor.Actor.Id));
                        DtEx6SortSieges();
                        break;
                    case 43901u or 45100u:
                        dtEx6Sieges.Add(new(DtEx6SiegeGuardianRect, loc, rot, act, actor.Actor.Id));
                        DtEx6SortSieges();
                        break;
                    case 43905u or 43904u or 45102u or 45103u:
                    {
                        var (s, c) = EwExDir(rot);
                        var dx = -4f * s;
                        var dz = -4f * c;
                        var offset = aid is 43905u or 45103u
                            ? new Vector3(dz, 0f, -dx)
                            : new Vector3(-dz, 0f, dx);
                        dtEx6Sieges.Add(new(DtEx6SiegeWyvernRect, loc + offset, rot, act, actor.Actor.Id));
                        dtEx6SiegeOffsets.Add((actor.Actor.Id, offset));
                        DtEx6SortSieges();
                        break;
                    }
                }
                return true;
            case "WhiteFlash":
                if (aid == 43906u && Actors.GetValueOrDefault(cast.TargetId) is { } wfTarget)
                    dtEx6WhiteFlashStacks.Add(new(wfTarget, 6f, act, 4, 4, 0UL));
                return true;
            case "Dragonspark":
                if (aid == 43907u && Actors.GetValueOrDefault(cast.TargetId) is { } dsTarget)
                    dtEx6DragonsparkStacks.Add(new(dsTarget, 6f, act, 4, 4, 0UL));
                return true;
            case "WildEnergy":
                if (aid == 43932u && Actors.GetValueOrDefault(cast.TargetId) is { } weTarget)
                    dtEx6WildSpreads.Add(new(weTarget, 6f, act));
                return true;
            case "WyvernsRadianceExaflare1":
                if (aid == 43940u)
                    dtEx6Exa1Lines.Add(new(actor.Actor.Position with { Y = 0f }, 8f * DtEx6RoundDir(actor.Actor.Rotation), act, 2.6d, 5, 2, rot));
                return true;
            case "WyvernsRadianceExaflare2":
                if (aid == 43944u)
                {
                    var deg = (int)(rot * (180f / MathF.PI));
                    var table = deg == 44 ? DtEx6Exa2Table44 : deg == -89 ? DtEx6Exa2TableNeg89 : null;
                    if (table != null)
                    {
                        for (var i = 0; i < 58; ++i)
                        {
                            var delay = i switch
                            {
                                < 2 => 0d, < 6 => 2.6d, < 10 => 5.2d, < 14 => 7.8d,
                                < 18 => 10.4d, < 22 => 13d, < 26 => 15.1d, < 30 => 17.7d,
                                < 34 => 20.3d, < 38 => 22.9d, < 42 => 25.5d, < 46 => 28.1d,
                                < 50 => 30.7d, < 54 => 33.3d, _ => 35.9d,
                            };
                            var first = i < 2;
                            var e = table[i];
                            dtEx6Exa2Aoes.Add(new(first ? DtEx6Exa2Rect1 : DtEx6Exa2Rect2, new(e.X, 0f, e.Z), e.Rot, act.AddSeconds(delay), 0, first, first));
                        }
                    }
                }
                return true;
            case "WyvernsRadianceRush":
                if (aid == 43908u)
                {
                    var pos = SbExQuantized(actor.Actor.Position);
                    var dx = loc.X - actor.Actor.Position.X;
                    var dz = loc.Z - actor.Actor.Position.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    var shape = RayRectangleTemplate.Symmetric(12f, len);
                    var rRot = SbExAngleFromDirection(dx, dz);
                    var first = dtEx6RushNumCharges == 0;
                    dtEx6RushAoes.Add(new(shape, pos, rRot, AllianceRaidwideActivation(actor, first ? 6d : 2.6d), first));
                    ++dtEx6RushNumCharges;
                }
                return true;
            case "WyvernsRadianceConcentric":
                if (aid == 43911u)
                    dtEx6ConcentricSeqs.Add(new(loc, act));
                return true;
            case "GuardianResonanceTowers":
                if (aid is 43921u or 43920u)
                {
                    var radius = aid == 43921u ? 4f : 2f;
                    var forbidden = radius == 2f ? dtEx6TowerForbidden : ~dtEx6TowerForbidden;
                    dtEx6Towers.Add(new(loc, radius, 1, 1, forbidden, act));
                    dtEx6TowerTypes.Add((ulong)radius);
                }
                else if (aid == 43923u && dtEx6Towers.Count > 0)
                {
                    if (!dtEx6TowersAoesStarted)
                    {
                        dtEx6TowersAoesStarted = true;
                        for (var i = 0; i < Math.Min(6, dtEx6Towers.Count); ++i)
                            dtEx6Towers[i] = dtEx6Towers[i] with { ForbiddenMask = ~0UL };
                    }
                    else if (!dtEx6TowersAoesEnded && (dtEx6Towers[0].Activation - Now).TotalSeconds < 4d)
                    {
                        dtEx6TowersAoesEnded = true;
                        for (var i = 0; i < Math.Min(6, dtEx6Towers.Count); ++i)
                            dtEx6Towers[i] = dtEx6Towers[i] with { ForbiddenMask = dtEx6TowerTypes[i] == 2UL ? dtEx6TowerForbidden : ~dtEx6TowerForbidden };
                    }
                }
                return true;
            case "WyvernsRadianceCrackedCrystal":
                if (!dtEx6CrystalsAdded && aid is 43926u or 43952u)
                    DtEx6AddCrystalAoes(AllianceRaidwideActivation(actor, aid == 43926u ? 1.6d : 2.7d));
                return true;
            case "WyvernsVengeance":
                if (aid is 43926u or 43952u)
                    dtEx6VengeanceLines.Add(new(actor.Actor.Position with { Y = 0f }, 8f * DtEx6RoundDir(rot), act, 1.1d, aid == 43926u ? 3 : 6, 3, 0f));
                return true;
            case "ClamorousChaseBait":
                if (aid == 43958u)
                {
                    dtEx6ChaseIsCcw = true;
                    dtEx6ChaseActive = true;
                }
                else if (aid == 43955u)
                {
                    dtEx6ChaseActive = true;
                }
                return true;
            case "ClamorousChaseAOE":
                if (aid is 43960u or 43957u)
                    dtEx6ChaseAoe = new(DtEx6ChaseCone, loc, rot, act);
                return true;
            case "WyvernsWeal":
                if (aid == 43937u && dtEx6WealBaits.Count != 0)
                    dtEx6WealBaits.RemoveAt(0);
                return true;
        }
        return false;
    }

    private bool FinishDtEx6Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        var pos = actor.Actor.Position with { Y = 0f };
        switch (rule.Component)
        {
            case "Roar":
                dtEx6RoarActivation = null;
                return true;
            case "ForgedFury":
                var idxF = dtEx6ForgedFuries.FindIndex(f => f.ActorId == actor.Actor.Id);
                if (idxF >= 0) dtEx6ForgedFuries.RemoveAt(idxF);
                else if (dtEx6ForgedFuries.Count > 0) dtEx6ForgedFuries.RemoveAt(0);
                return true;
            case "WyvernsRadianceCleave":
            {
                var count = dtEx6Cleaves.Count;
                ++dtEx6CleaveCasts;
                if (count != 0)
                {
                    dtEx6Cleaves.RemoveAt(0);
                    if (count == 2)
                    {
                        var (s, c) = EwExDir(spell.Rotation ?? actor.Actor.Rotation);
                        var dir16X = 16f * s;
                        var dir16Z = 16f * c;
                        var offset = aid is 43892u or 45088u
                            ? new Vector3(-dir16Z, 0f, dir16X)
                            : new Vector3(dir16Z, 0f, -dir16X);
                        dtEx6Cleaves[0].Origin += offset;
                    }
                }
                return true;
            }
            case "GuardianWyvernsSiegeflight":
            {
                ++dtEx6SiegeCasts;
                var count = dtEx6Sieges.Count;
                if (count != 0)
                {
                    dtEx6Sieges.RemoveAt(0);
                    if (count == 3)
                    {
                        for (var i = 0; i < 2; ++i)
                        {
                            var aoe = dtEx6Sieges[i];
                            for (var j = 0; j < dtEx6SiegeOffsets.Count; ++j)
                            {
                                var o = dtEx6SiegeOffsets[j];
                                if (o.ActorId == aoe.ActorId)
                                {
                                    aoe.Origin -= o.Offset;
                                    break;
                                }
                            }
                        }
                    }
                }
                return true;
            }
            case "WhiteFlash":
                if (aid == 43906u)
                {
                    ++dtEx6WhiteFlashFinished;
                    var idx = dtEx6WhiteFlashStacks.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                    if (idx >= 0) dtEx6WhiteFlashStacks.RemoveAt(idx);
                    else if (dtEx6WhiteFlashStacks.Count > 0) dtEx6WhiteFlashStacks.RemoveAt(0);
                }
                return true;
            case "Dragonspark":
                if (aid == 43907u)
                {
                    var idx = dtEx6DragonsparkStacks.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                    if (idx >= 0) dtEx6DragonsparkStacks.RemoveAt(idx);
                    else if (dtEx6DragonsparkStacks.Count > 0) dtEx6DragonsparkStacks.RemoveAt(0);
                }
                return true;
            case "WildEnergy":
                if (aid == 43932u)
                {
                    ++dtEx6WildFinishedSpreads;
                    var idx = dtEx6WildSpreads.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                    if (idx >= 0) dtEx6WildSpreads.RemoveAt(idx);
                    else if (dtEx6WildSpreads.Count > 0) dtEx6WildSpreads.RemoveAt(0);
                }
                return true;
            case "WyvernsRadianceExaflare1":
                if (aid is 43940u or 43941u)
                {
                    for (var i = 0; i < dtEx6Exa1Lines.Count; ++i)
                    {
                        var l = dtEx6Exa1Lines[i];
                        if (SbExInCircle(l.Next, pos, 1f))
                        {
                            l.Next = pos + l.Advance;
                            l.NextExplosion = Now.AddSeconds(l.TimeToMove);
                            if (--l.ExplosionsLeft == 0)
                                dtEx6Exa1Lines.RemoveAt(i);
                            break;
                        }
                    }
                }
                return true;
            case "WyvernsRadianceExaflare2":
                if (aid is 43944u or 43945u or 43946u)
                {
                    ++dtEx6Exa2Casts;
                    var count = dtEx6Exa2Aoes.Count;
                    if (count > 0 && dtEx6Exa2Casts < count)
                    {
                        var max = dtEx6Exa2Casts == 0 ? 6 : count > 8 ? 8 : count;
                        var maxC = Math.Min(max, count - dtEx6Exa2Casts);
                        var maxI = dtEx6Exa2Casts + maxC;
                        var first = dtEx6Exa2Aoes[dtEx6Exa2Casts].Activation;
                        var last = dtEx6Exa2Aoes[maxI - 1].Activation;
                        for (var i = dtEx6Exa2Casts; i < maxI; ++i)
                        {
                            var aoe = dtEx6Exa2Aoes[i];
                            if (aoe.Activation != last)
                            {
                                aoe.Danger = true;
                                aoe.Risky = true;
                            }
                            else if (last == first)
                            {
                                aoe.Risky = true;
                            }
                        }
                    }
                }
                return true;
            case "WyvernsRadianceConcentric":
                if (dtEx6ConcentricSeqs.Count != 0)
                {
                    var order = aid switch { 43911u => 0, 43912u => 1, 43913u => 2, 43914u => 3, _ => -1 };
                    if (order >= 0)
                    {
                        var sLoc = spell.Location with { Y = 0f };
                        for (var i = 0; i < dtEx6ConcentricSeqs.Count; ++i)
                        {
                            var seq = dtEx6ConcentricSeqs[i];
                            if (seq.NumCastsDone == order && SbExInCircle(seq.Origin, sLoc, 1f))
                            {
                                ++seq.NumCastsDone;
                                seq.NextActivation = Now.AddSeconds(2d);
                                if (seq.NumCastsDone == DtEx6ConcentricShapes.Length)
                                    dtEx6ConcentricSeqs.RemoveAt(i);
                                break;
                            }
                        }
                    }
                }
                return true;
            case "GuardianResonanceTowers":
                if (aid == 43921u)
                    ++dtEx6TowerCasts;
                return true;
            case "WyvernsRadianceCrackedCrystal":
                if (aid is 44810u or 44809u)
                {
                    ++dtEx6CrystalCasts;
                    for (var i = 0; i < dtEx6Crystals.Count; ++i)
                    {
                        if (SbExInCircle(pos, dtEx6Crystals[i].Origin, 1f))
                        {
                            dtEx6Crystals.RemoveAt(i);
                            break;
                        }
                    }
                }
                return true;
            case "ClamorousChaseAOE":
                if (aid is 43960u or 43957u)
                {
                    dtEx6ChaseAoe = null;
                    ++dtEx6ChaseAoeCasts;
                }
                return true;
        }
        return false;
    }

    private void DtEx6Effect(BozjaActor caster, uint action, ulong target, Vector3? position, ushort? rotationInt = null)
    {
        if (EwExHas("Roar") && action is 43950u or 45202u or 43951u)
            ++dtEx6RoarCasts;

        if (EwExHas("ForgedFury") && action is 43935u or 44792u or 44793u)
            ++dtEx6FuryCasts;

        if (EwExHas("WyvernsRadianceGuardianResonanceCircle") && action is 43942u or 43923u)
            ++dtEx6CircleCasts;

        if (EwExHas("SteeltailThrust") && action is 44805u or 45109u)
            ++dtEx6SteeltailCasts;

        if (EwExHas("WyvernsRadianceChainbladeCharge") && action == 43933u)
            ++dtEx6ChainCircleCasts;

        if (EwExHas("WyvernsWealAOE") && action is 43937u or 43938u)
            ++dtEx6WealAoeCasts;

        if (EwExHas("WyvernsRadianceRush") && action is 43909u or 43910u)
        {
            ++dtEx6RushCasts;
            if (dtEx6RushAoes.Count != 0)
            {
                dtEx6RushAoes.RemoveAt(0);
                if (dtEx6RushAoes.Count > 0)
                    dtEx6RushAoes[0].Danger = true;
            }
        }

        if (EwExHas("ChainbladeCharge") && action == 44812u)
        {
            ++dtEx6ChainFinishedStacks;
            var idx = dtEx6ChainStacks.FindIndex(s => s.Target.Actor.Id == target);
            if (idx >= 0) dtEx6ChainStacks.RemoveAt(idx);
            else if (dtEx6ChainStacks.Count > 0) dtEx6ChainStacks.RemoveAt(0);
        }

        if (EwExHas("WyvernsVengeance") && action is 43926u or 43952u or 43927u or 43953u)
        {
            var isFirst = action is 43926u or 43952u;
            var loc = (isFirst ? caster.Actor.Position : (position ?? caster.Actor.Position)) with { Y = 0f };
            if (isFirst)
                ++dtEx6VengeanceCasts;
            for (var i = 0; i < dtEx6VengeanceLines.Count; ++i)
            {
                var l = dtEx6VengeanceLines[i];
                if (SbExInCircle(l.Next, loc, 1f))
                {
                    l.Next = loc + l.Advance;
                    l.NextExplosion = Now.AddSeconds(l.TimeToMove);
                    if (--l.ExplosionsLeft == 0)
                        dtEx6VengeanceLines.RemoveAt(i);
                    break;
                }
            }
        }

        if (EwExHas("ClamorousChaseBait") && action is 43959u or 43956u)
        {
            if (++dtEx6ChaseBaitCasts == 8)
                dtEx6ChaseActive = false;
            if (dtEx6ChaseBaits.Count != 0)
                dtEx6ChaseBaits.RemoveAt(0);
        }

        if (EwExHas("ClamorousChaseAOE") && action is 43959u or 43956u && position is { } jumpPos)
        {
            var offset = (action == 43959u ? -90f : 90f) * MathConstants.DegToRad;
            var spellRot = (rotationInt ?? 0) * (MathF.Tau / 65535f) - MathF.PI;
            dtEx6ChaseAoe = new(DtEx6ChaseCone, jumpPos with { Y = 0f }, spellRot + offset, Now.AddSeconds(2d));
        }
    }

    private Vector3? DtEx6ChaseSpotHint(uint order)
    {
        if (order == 0) return null;
        if (order <= dtEx6ChaseBaitCasts + 4 && order > dtEx6ChaseBaitCasts)
        {
            if (dtEx6ChaseIsCcw)
            {
                return order switch
                {
                    1 or 5 => new(80f, 0f, 100f),
                    2 or 6 => new(100f, 0f, 120f),
                    3 or 7 => new(120f, 0f, 100f),
                    _ => new(100f, 0f, 80f),
                };
            }
            return order switch
            {
                1 or 5 => new(120f, 0f, 100f),
                2 or 6 => new(100f, 0f, 120f),
                3 or 7 => new(80f, 0f, 100f),
                _ => new(100f, 0f, 80f),
            };
        }
        return DawntrailExtremeCatalog.DtExCenter;
    }

    private IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation, bool Danger, bool Risky)> DtEx6EnumerateExaflare(
        List<DtEx6ExaLine> lines, GeometryTemplate shape)
    {
        foreach (var l in lines)
        {
            var num = Math.Min(l.ExplosionsLeft, l.MaxShown);
            var pos = l.Next;
            var time = l.NextExplosion > Now ? l.NextExplosion : Now;
            for (var j = 1; j < num; ++j)
            {
                pos += l.Advance;
                time = time.AddSeconds(l.TimeToMove);
                yield return (shape, SbExQuantized(pos), l.Rotation, time, false, true);
            }
        }
        foreach (var l in lines)
        {
            if (l.ExplosionsLeft != 0)
                yield return (shape, SbExQuantized(l.Next), l.Rotation, l.NextExplosion, true, true);
        }
    }

    private IEnumerable<BozjaAoe> DtEx6Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "WyvernsRadianceCleave":
                foreach (var a in dtEx6Cleaves)
                    yield return new(EwExMakeCast(rule, Primary!, a.Shape, a.Origin, a.Rotation, a.Activation), false);
                yield break;
            case "GuardianWyvernsSiegeflight":
                foreach (var a in dtEx6Sieges)
                    yield return new(EwExMakeCast(rule, Primary!, a.Shape, a.Origin, a.Rotation, a.Activation), false);
                yield break;
            case "WhiteFlash":
                foreach (var a in EwExUniformStackSpreadVisiblePlaceholder(viewer, rule, dtEx6WhiteFlashStacks, []))
                    yield return a;
                yield break;
            case "Dragonspark":
                foreach (var a in EwExUniformStackSpreadVisiblePlaceholder(viewer, rule, dtEx6DragonsparkStacks, []))
                    yield return a;
                yield break;
            case "WildEnergy":
                foreach (var a in EwExUniformStackSpreadVisiblePlaceholder(viewer, rule, [], dtEx6WildSpreads))
                    yield return a;
                yield break;
            case "ChainbladeCharge":
                foreach (var a in EwExUniformStackSpreadVisiblePlaceholder(viewer, rule, dtEx6ChainStacks, []))
                    yield return a;
                yield break;
            case "WyvernsRadianceExaflare1":
                foreach (var e in DtEx6EnumerateExaflare(dtEx6Exa1Lines, DtEx6Exa1Rect))
                    yield return new(EwExMakeCast(rule, Primary!, e.Shape, e.Origin, e.Rotation, e.Activation), e.Danger, e.Risky);
                yield break;
            case "WyvernsRadianceExaflare2":
            {
                var count = dtEx6Exa2Aoes.Count;
                if (count > 0 && dtEx6Exa2Casts < count)
                {
                    var max = dtEx6Exa2Casts == 0 ? 6 : count > 8 ? 8 : count;
                    var maxC = Math.Min(max, count - dtEx6Exa2Casts);
                    for (var i = 0; i < maxC; ++i)
                    {
                        var e = dtEx6Exa2Aoes[dtEx6Exa2Casts + i];
                        yield return new(EwExMakeCast(rule, Primary!, e.Shape, e.Origin, e.Rotation, e.Activation), e.Danger, e.Risky);
                    }
                }
                yield break;
            }
            case "WyvernsRadianceRush":
                foreach (var r in dtEx6RushAoes)
                    yield return new(EwExMakeCast(rule, Primary!, r.Shape, r.Origin, r.Rotation, r.Activation), r.Danger, true);
                yield break;
            case "WyvernsRadianceConcentric":
                foreach (var s in dtEx6ConcentricSeqs)
                    yield return new(EwExMakeCast(rule, Primary!, DtEx6ConcentricShapes[s.NumCastsDone], s.Origin, 0f, s.NextActivation), false);
                yield break;
            case "GuardianResonanceTowers":
                foreach (var a in EwExTowersVisible(viewer, rule, dtEx6Towers))
                    yield return a;
                yield break;
            case "WyvernsRadianceCrackedCrystal":
                foreach (var c in dtEx6Crystals)
                    yield return new(EwExMakeCast(rule, Primary!, c.Shape, c.Origin, 0f, c.Activation), false);
                yield break;
            case "WyvernsVengeance":
                foreach (var e in DtEx6EnumerateExaflare(dtEx6VengeanceLines, DtEx6CircleSmall))
                    yield return new(EwExMakeCast(rule, Primary!, e.Shape, e.Origin, e.Rotation, e.Activation), e.Danger, e.Risky);
                yield break;
            case "ClamorousChaseBait":
                if (dtEx6ChaseActive)
                    foreach (var a in EwExBaitVisible(viewer, rule, dtEx6ChaseBaits, centerAtTarget: true))
                        yield return a;
                yield break;
            case "ClamorousChaseAOE":
                if (dtEx6ChaseAoe is { } chase)
                    yield return new(EwExMakeCast(rule, Primary!, chase.Shape, chase.Origin, chase.Rotation, chase.Activation), false);
                yield break;
            case "WyvernsWeal":
                foreach (var a in EwExBaitVisible(viewer, rule, dtEx6WealBaits, centerAtTarget: false))
                    yield return a;
                yield break;
        }
    }

    private IEnumerable<BozjaAoe> EwExUniformStackSpreadVisiblePlaceholder(
        BozjaActor? viewer,
        BozjaRule rule,
        IReadOnlyList<EwExStackEntry> stacks,
        IReadOnlyList<EwExSpreadEntry> spreads)
    {
        if (viewer == null || (stacks.Count == 0 && spreads.Count == 0))
            yield break;
        yield break;
    }

    private IEnumerable<BozjaHint> DtEx6Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "WyvernsRadianceCleave":
                foreach (var a in dtEx6Cleaves)
                    if (EwExShapeContains(a.Shape, a.Origin, a.Rotation, viewer.Actor.Position))
                    {
                        yield return new("GTFO from aoe!", true);
                        yield break;
                    }
                yield break;
            case "GuardianWyvernsSiegeflight":
                foreach (var a in dtEx6Sieges)
                    if (EwExShapeContains(a.Shape, a.Origin, a.Rotation, viewer.Actor.Position))
                    {
                        yield return new("GTFO from aoe!", true);
                        yield break;
                    }
                yield break;
            case "WhiteFlash":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx6WhiteFlashStacks, [], "Stack!"))
                    yield return h;
                yield break;
            case "Dragonspark":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx6DragonsparkStacks, [], "Stack!"))
                    yield return h;
                yield break;
            case "WildEnergy":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dtEx6WildSpreads))
                    yield return h;
                yield break;
            case "ChainbladeCharge":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx6ChainStacks, [], "Stack!"))
                    yield return h;
                yield break;
            case "WyvernsRadianceExaflare1":
                foreach (var e in DtEx6EnumerateExaflare(dtEx6Exa1Lines, DtEx6Exa1Rect))
                    if (EwExShapeContains(e.Shape, e.Origin, e.Rotation, viewer.Actor.Position))
                    {
                        yield return new("GTFO from exaflare!", true);
                        yield break;
                    }
                yield break;
            case "WyvernsRadianceExaflare2":
            {
                var count = dtEx6Exa2Aoes.Count;
                if (count > 0 && dtEx6Exa2Casts < count)
                {
                    var max = dtEx6Exa2Casts == 0 ? 6 : count > 8 ? 8 : count;
                    var maxC = Math.Min(max, count - dtEx6Exa2Casts);
                    for (var i = 0; i < maxC; ++i)
                    {
                        var e = dtEx6Exa2Aoes[dtEx6Exa2Casts + i];
                        if (e.Risky && EwExShapeContains(e.Shape, e.Origin, e.Rotation, viewer.Actor.Position))
                        {
                            yield return new("GTFO from aoe!", true);
                            yield break;
                        }
                    }
                }
                yield break;
            }
            case "WyvernsRadianceRush":
                foreach (var r in dtEx6RushAoes)
                    if (EwExShapeContains(r.Shape, r.Origin, r.Rotation, viewer.Actor.Position))
                    {
                        yield return new("GTFO from aoe!", true);
                        yield break;
                    }
                yield break;
            case "WyvernsRadianceConcentric":
                foreach (var s in dtEx6ConcentricSeqs)
                    if (EwExShapeContains(DtEx6ConcentricShapes[s.NumCastsDone], s.Origin, 0f, viewer.Actor.Position))
                    {
                        yield return new("GTFO from aoe!", true);
                        yield break;
                    }
                yield break;
            case "GuardianResonanceTowers":
                foreach (var h in EwExTowersHints(viewer, dtEx6Towers))
                    yield return h;
                yield break;
            case "WyvernsRadianceCrackedCrystal":
                foreach (var c in dtEx6Crystals)
                    if (EwExShapeContains(c.Shape, c.Origin, 0f, viewer.Actor.Position))
                    {
                        yield return new("GTFO from aoe!", true);
                        yield break;
                    }
                yield break;
            case "WyvernsVengeance":
                foreach (var e in DtEx6EnumerateExaflare(dtEx6VengeanceLines, DtEx6CircleSmall))
                    if (EwExShapeContains(e.Shape, e.Origin, e.Rotation, viewer.Actor.Position))
                    {
                        yield return new("GTFO from exaflare!", true);
                        yield break;
                    }
                yield break;
            case "ClamorousChaseBait":
                if (dtEx6ChaseActive)
                {
                    if (slot is >= 0 and < 64 && dtEx6ChaseOrder[slot] > 0)
                        yield return new($"Your order: {dtEx6ChaseOrder[slot]}, current order: {dtEx6ChaseBaitCasts + 1}", false);
                    foreach (var h in EwExBaitHints(viewer, dtEx6ChaseBaits, centerAtTarget: true, forbiddenPlayers: 0UL))
                        yield return h;
                }
                yield break;
            case "ClamorousChaseAOE":
                if (dtEx6ChaseAoe is { } chase && EwExShapeContains(chase.Shape, chase.Origin, chase.Rotation, viewer.Actor.Position))
                    yield return new("GTFO from aoe!", true);
                yield break;
            case "WyvernsWeal":
                foreach (var h in EwExBaitHints(viewer, dtEx6WealBaits, centerAtTarget: false, forbiddenPlayers: 0UL))
                    yield return h;
                yield break;
        }
    }

    private IEnumerable<string> DtEx6GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Roar":
                if (dtEx6RoarActivation != null)
                    yield return "Raidwide";
                yield break;
            case "ForgedFury":
                if (dtEx6ForgedFuries.Count != 0)
                    yield return "Raidwide";
                yield break;
            case "GuardianResonanceTowers":
                if (dtEx6Towers.Count != 0)
                    yield return "Bait 3 AOEs before going into the towers!";
                yield break;
        }
    }

    private IEnumerable<BozjaZone> DtEx6Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "WyvernsRadianceCleave":
                for (var i = 0; i < dtEx6Cleaves.Count; ++i)
                {
                    var a = dtEx6Cleaves[i];
                    yield return new($"dtex6/cleave/{i}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                }
                yield break;
            case "GuardianWyvernsSiegeflight":
                for (var i = 0; i < dtEx6Sieges.Count; ++i)
                {
                    var a = dtEx6Sieges[i];
                    yield return new($"dtex6/siege/{i}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                }
                yield break;
            case "WhiteFlash":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dtEx6WhiteFlashStacks, []))
                    yield return z;
                yield break;
            case "Dragonspark":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dtEx6DragonsparkStacks, []))
                    yield return z;
                yield break;
            case "WildEnergy":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dtEx6WildSpreads))
                    yield return z;
                yield break;
            case "ChainbladeCharge":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dtEx6ChainStacks, []))
                    yield return z;
                yield break;
            case "WyvernsRadianceExaflare1":
                for (var i = 0; i < dtEx6Exa1Lines.Count; ++i)
                {
                    var l = dtEx6Exa1Lines[i];
                    if (l.ExplosionsLeft != 0)
                        yield return new($"dtex6/exa1/{i}", rule.Component, l.NextExplosion, DtEx6Exa1Rect, SbExQuantized(l.Next), l.Rotation);
                }
                yield break;
            case "WyvernsRadianceExaflare2":
            {
                var count = dtEx6Exa2Aoes.Count;
                if (count > 0 && dtEx6Exa2Casts < count)
                {
                    var max = dtEx6Exa2Casts == 0 ? 6 : count > 8 ? 8 : count;
                    var maxC = Math.Min(max, count - dtEx6Exa2Casts);
                    for (var i = 0; i < maxC; ++i)
                    {
                        var e = dtEx6Exa2Aoes[dtEx6Exa2Casts + i];
                        if (e.Risky)
                            yield return new($"dtex6/exa2/{i}", rule.Component, e.Activation, e.Shape, e.Origin, e.Rotation);
                    }
                }
                yield break;
            }
            case "WyvernsRadianceRush":
                for (var i = 0; i < dtEx6RushAoes.Count; ++i)
                {
                    var r = dtEx6RushAoes[i];
                    yield return new($"dtex6/rush/{i}", rule.Component, r.Activation, r.Shape, r.Origin, r.Rotation);
                }
                yield break;
            case "WyvernsRadianceConcentric":
                for (var i = 0; i < dtEx6ConcentricSeqs.Count; ++i)
                {
                    var s = dtEx6ConcentricSeqs[i];
                    yield return new($"dtex6/conc/{i}", rule.Component, s.NextActivation, DtEx6ConcentricShapes[s.NumCastsDone], s.Origin, 0f);
                }
                yield break;
            case "GuardianResonanceTowers":
                foreach (var z in EwExTowersNavigation(viewer, rule, dtEx6Towers, "dtex6/towers", avoidMargin: 4.5f))
                    yield return z;
                yield break;
            case "WyvernsRadianceCrackedCrystal":
                for (var i = 0; i < dtEx6Crystals.Count; ++i)
                {
                    var c = dtEx6Crystals[i];
                    yield return new($"dtex6/crystal/{i}", rule.Component, c.Activation, c.Shape, c.Origin, 0f);
                }
                yield break;
            case "WyvernsVengeance":
            {
                var idx = 0;
                foreach (var e in DtEx6EnumerateExaflare(dtEx6VengeanceLines, DtEx6CircleSmall))
                    yield return new($"dtex6/veng/{idx++}", rule.Component, e.Activation, e.Shape, e.Origin, e.Rotation);
                yield break;
            }
            case "ClamorousChaseBait":
                if (dtEx6ChaseActive)
                {
                    foreach (var z in EwExBaitNavigation(viewer, rule, dtEx6ChaseBaits, centerAtTarget: true))
                        yield return z;
                    var slot = SbExSlot(viewer);
                    if (slot is >= 0 and < 64 && DtEx6ChaseSpotHint(dtEx6ChaseOrder[slot]) is { } spot)
                        yield return new("dtex6/chase/spot", rule.Component, Now.AddSeconds(3d), new SbExInvertedCircleSdfTemplate(spot, 2f), spot, 0f);
                }
                yield break;
            case "ClamorousChaseAOE":
                if (dtEx6ChaseAoe is { } chase)
                    yield return new("dtex6/chase/aoe", rule.Component, chase.Activation, chase.Shape, chase.Origin, chase.Rotation);
                yield break;
            case "WyvernsWeal":
                foreach (var z in EwExBaitNavigation(viewer, rule, dtEx6WealBaits, centerAtTarget: false))
                    yield return z;
                yield break;
        }
    }

    private IEnumerable<BozjaDamage> DtEx6Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Roar":
                return dtEx6RoarActivation is { } r ? [new(PartyMask(_ => true), r, "Raidwide")] : [];
            case "ForgedFury":
                return dtEx6ForgedFuries.Select(f => new BozjaDamage(PartyMask(_ => true), f.Activation, "Raidwide"));
            case "ChainbladeCharge":
                return EwExUniformStackSpreadDamage(dtEx6ChainStacks, []);
            case "GuardianResonanceTowers":
                return EwExTowersDamage(dtEx6Towers);
            case "ClamorousChaseBait":
                return dtEx6ChaseActive ? EwExBaitDamage(dtEx6ChaseBaits, true, "Tankbuster") : [];
            default:
                return [];
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> DtEx6ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "WhiteFlash":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dtEx6WhiteFlashStacks, []))
                    yield return o;
                yield break;
            case "Dragonspark":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dtEx6DragonsparkStacks, []))
                    yield return o;
                yield break;
            case "WildEnergy":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], dtEx6WildSpreads))
                    yield return o;
                yield break;
            case "ChainbladeCharge":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dtEx6ChainStacks, [], includeDeadTargets: true))
                    yield return o;
                yield break;
            case "GuardianResonanceTowers":
                foreach (var o in EwExTowersOutlines(viewer, rule, dtEx6Towers))
                    yield return o;
                yield break;
            case "ClamorousChaseBait":
                if (dtEx6ChaseActive)
                {
                    foreach (var o in EwExBaitOutlines(viewer, rule, dtEx6ChaseBaits, centerAtTarget: true))
                        yield return o;
                    var slot = SbExSlot(viewer);
                    if (slot is >= 0 and < 64 && DtEx6ChaseSpotHint(dtEx6ChaseOrder[slot]) is { } spot)
                        yield return (EwExMakeCast(rule, Primary!, new CircleTemplate(2f), spot, 0f, default), true);
                }
                yield break;
            case "WyvernsWeal":
                foreach (var o in EwExBaitOutlines(viewer, rule, dtEx6WealBaits, centerAtTarget: false))
                    yield return o;
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DtEx6ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "WhiteFlash":
                foreach (var p in EwExUniformStackSpreadImportantPlayers(dtEx6WhiteFlashStacks, []))
                    yield return p;
                yield break;
            case "Dragonspark":
                foreach (var p in EwExUniformStackSpreadImportantPlayers(dtEx6DragonsparkStacks, []))
                    yield return p;
                yield break;
            case "WildEnergy":
                foreach (var p in EwExUniformStackSpreadImportantPlayers([], dtEx6WildSpreads))
                    yield return p;
                yield break;
            case "ChainbladeCharge":
                foreach (var p in EwExUniformStackSpreadImportantPlayers(dtEx6ChainStacks, [], includeDeadTargets: true))
                    yield return p;
                yield break;
            case "ClamorousChaseBait":
                if (dtEx6ChaseActive)
                    foreach (var p in EwExBaitImportantPlayers(dtEx6ChaseBaits))
                        yield return p;
                yield break;
            case "WyvernsWeal":
                foreach (var p in EwExBaitImportantPlayers(dtEx6WealBaits))
                    yield return p;
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> EwExUniformStackSpreadImportantPlayers(
        IReadOnlyList<EwExStackEntry> stacks,
        IReadOnlyList<EwExSpreadEntry> spreads,
        bool includeDeadTargets = false)
    {
        foreach (var s in stacks)
            if (includeDeadTargets || (!s.Target.Destroyed && !s.Target.Actor.Dead))
                yield return (s.Target, false, null);
        foreach (var s in spreads)
            if (includeDeadTargets || (!s.Target.Destroyed && !s.Target.Actor.Dead))
                yield return (s.Target, false, null);
    }

    private bool EwExShapeContains(GeometryTemplate shape, Vector3 origin, float rotation, Vector3 pos)
    {
        if (shape is CircleTemplate circle) return SbExInCircle(pos, origin, circle.Radius);
        if (shape is DonutTemplate donut)
        {
            var dSq = DistanceSquared(pos, origin);
            return dSq >= donut.InnerRadius * donut.InnerRadius && dSq <= donut.OuterRadius * donut.OuterRadius;
        }
        if (shape is FanTemplate fan) return SbExConeCheck(pos, origin, fan.Radius, rotation, fan.AngleRadians * 0.5f);
        if (shape is RayRectangleTemplate ray)
        {
            var (sin, cos) = EwExDir(rotation);
            return SbExRectCheck(pos, origin, sin, cos, ray.Length, 0f, (ray.MaxLocalX - ray.MinLocalX) * 0.5f);
        }
        return false;
    }
}
