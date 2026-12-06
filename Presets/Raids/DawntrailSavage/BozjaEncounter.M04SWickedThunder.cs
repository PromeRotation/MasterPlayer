using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private const int M04SPartyLimit = 8;

    private static readonly GeometryTemplate M04SJoltRect = RayRectangleTemplate.Symmetric(5f, 60f);
    private static readonly GeometryTemplate M04SElectrayRect = RayRectangleTemplate.Symmetric(5f, 40f);
    private static readonly GeometryTemplate M04SEwSpreadCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate M04SEwResolveCircle5 = new CircleTemplate(5f);
    private static readonly GeometryTemplate M04SWnOutCircle = new CircleTemplate(10f);
    private static readonly GeometryTemplate M04SWnInDonut = new DonutTemplate(10f, 60f);
    private static readonly GeometryTemplate M04SWnBaitCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate M04SWitchgleamCross = new DungeonCrossTemplate(60f, 2.5f);
    private static readonly GeometryTemplate M04SCellRect = new RectangleTemplate(8f, 8f);
    private static readonly GeometryTemplate M04SCageBaitRect = RayRectangleTemplate.Symmetric(5f, 60f);
    private static readonly GeometryTemplate M04SStampedingRect = RayRectangleTemplate.Symmetric(30f, 40f);
    private static readonly GeometryTemplate M04SStreamRect = RayRectangleTemplate.Symmetric(10f, 40f);
    private static readonly GeometryTemplate M04SCurrentCircle = new CircleTemplate(2f);
    private static readonly GeometryTemplate M04SCurrentDonut = new DonutTemplate(10f, 25f);
    private static readonly GeometryTemplate M04SCurrentCone = new FanTemplate(50f, 25f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M04SFulminousCone = new FanTemplate(30f, 30f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M04SFissuresRect = RayRectangleTemplate.Symmetric(10f, 40f);
    private static readonly GeometryTemplate M04SSabertailCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate M04STailThrustCircle = new CircleTemplate(18f);
    private static readonly GeometryTemplate M04STwilightCone = new FanTemplate(60f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M04SMidnightCannon = RayRectangleTemplate.Symmetric(10f, 40f);
    private static readonly GeometryTemplate M04SMidnightDonut = new DonutTemplate(5f, 15f);
    private static readonly GeometryTemplate M04SFlameSlashRect = RayRectangleTemplate.Symmetric(20f, 40f);
    private static readonly GeometryTemplate M04SChainCircle = new CircleTemplate(7f);
    private static readonly GeometryTemplate M04SSunriseStreamRect = RayRectangleTemplate.Symmetric(12f, 40f);
    private static readonly GeometryTemplate M04SSwordBurstRect = new RectangleTemplate(12f, 60f);
    private static readonly GeometryTemplate M04SSwordLacerationCone = new FanTemplate(40f, 60f * MathConstants.DegToRad);

    // LightningCage grid patterns: (bitmask, safe, two1, two2, three1, three2)
    private static readonly (ulong Pattern, int Safe, int Two1, int Two2, int Three1, int Three2)[] M04SCagePatterns =
    [
        ((1UL << 0) | (1UL << 1) | (1UL << 3) | (1UL << 4) | (1UL << 10) | (1UL << 18) | (1UL << 24) | (1UL << 26) | (1UL << 28) | (1UL << 33) | (1UL << 34) | (1UL << 35), 2, 8, 12, 32, 36),
        ((1UL << 1) | (1UL << 4) | (1UL << 8) | (1UL << 12) | (1UL << 16) | (1UL << 17) | (1UL << 18) | (1UL << 19) | (1UL << 24) | (1UL << 28) | (1UL << 33) | (1UL << 36), 20, 3, 35, 0, 32),
        ((1UL << 1) | (1UL << 2) | (1UL << 3) | (1UL << 8) | (1UL << 10) | (1UL << 12) | (1UL << 18) | (1UL << 26) | (1UL << 32) | (1UL << 33) | (1UL << 35) | (1UL << 36), 34, 24, 28, 0, 4),
        ((1UL << 0) | (1UL << 3) | (1UL << 8) | (1UL << 12) | (1UL << 17) | (1UL << 18) | (1UL << 19) | (1UL << 20) | (1UL << 24) | (1UL << 28) | (1UL << 32) | (1UL << 35), 16, 1, 33, 4, 36),
    ];

    internal BozjaActor? m04sBossP2;

    // Simple counters for M04S timeline
    private readonly List<(ulong ActorId, Vector3 Pos, float Rot, DateTime Activation)> m04sElectrays = [];
    internal int m04sBewitchingCasts;
    internal int m04sEwHuntBurstCasters;
    internal int m04sEwHuntBurstCasts;
    internal int m04sWickedSpecialCasts;
    internal int m04sWickedFireCasters;
    internal int m04sWickedFireCasts;
    internal int m04sSoulshockCasts;
    internal int m04sImpactCasts;
    internal int m04sCannonboltCasts;
    internal int m04sCrossTailCasts;
    internal int m04sCrossTailLastCasts;

    // WickedJolt (TankSwap)
    private BozjaActor? m04sJoltSource;
    private ulong m04sJoltPrevTarget;
    private readonly List<EwExBait> m04sJoltBaits = [];
    internal int m04sWickedJoltCasts;

    // ElectrifyingWitchHuntSpread & Resolve
    internal readonly List<EwExSpreadEntry> m04sEwHuntSpreads = [];
    internal int m04sEwHuntResolveMech; // 0=None, 1=Near, 2=Far
    internal ulong m04sEwHuntForbidBait;
    private ulong m04sEwHuntBaitsMask;
    private DateTime m04sEwHuntResolveAct;

    // WideningNarrowingWitchHunt & Bait
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation)> m04sWnHuntAoes = [];
    internal int m04sWnHuntCasts;
    private int m04sWnBaitMech; // 0=None, 1=Near, 2=Far
    private DateTime m04sWnBaitAct;
    private ulong m04sWnBaitForbidden;
    private int m04sWnBaitCasts;
    private readonly List<EwExBait> m04sWnBaits = [];

    // ElectropeEdge
    private BozjaCast? m04sEeWitchgleamAoe;
    internal int m04sEeWitchgleamCasts;
    private readonly List<EwExStackEntry> m04sEeStacks = [];
    private readonly List<EwExSpreadEntry> m04sEeSpreads = [];

    // LightningCage
    internal ulong m04sCagePatternMask;
    private DateTime m04sCageActivation;
    internal int m04sCageNumSparks;
    internal int m04sCageNumGleams;
    internal int m04sCageNumCasts;
    private readonly int[] m04sCageOrder = new int[M04SPartyLimit];
    private readonly int[] m04sCageGleams = new int[M04SPartyLimit];
    private readonly List<EwExBait> m04sCageBaits = [];
    internal int m04sLcWitchgleamCasts;

    // WickedBolt
    private readonly List<EwExStackEntry> m04sWickedBoltStacks = [];
    internal int m04sWickedBoltFinished;

    // IonCluster / StampedingThunder / ElectronStream / ElectronStreamCurrent
    internal BozjaCast? m04sStampedingAoe;
    internal bool m04sStampedingSmallArena;
    internal int m04sStampedingCasts;
    private BozjaActor? m04sPosCaster;
    private BozjaActor? m04sNegCaster;
    private ulong m04sPositronMask;
    private ulong m04sNegatronMask;
    private readonly uint[] m04sCurrentStatus = new uint[M04SPartyLimit];
    private DateTime m04sCurrentActivation;
    internal int m04sCurrentNumCasts;

    // ElectropeTransplant / FulminousField / ConductionPoint / ForkedFissures
    internal bool m04sFulminousActive;
    private Vector3 m04sFulminousPos;
    private float m04sFulminousDir;
    private DateTime m04sFulminousAct;
    internal int m04sFulminousCasts;
    private readonly List<EwExSpreadEntry> m04sConductionSpreads = [];
    private BozjaActor? m04sFissuresSource;
    private readonly int[] m04sFissuresRoles = new int[M04SPartyLimit]; // 0=Ignore, 1=Share, 2=TargetNotFirst
    private int m04sFissuresCasts;

    // Sabertail / WickedBlaze
    internal sealed class M04SSabertailLine(
        Vector3 next,
        Vector3 advance,
        DateTime nextExplosion,
        double timeToNext,
        int explosionsLeft,
        int maxShown)
    {
        public Vector3 Next = next;
        public readonly Vector3 Advance = advance;
        public DateTime NextExplosion = nextExplosion;
        public readonly double TimeToNext = timeToNext;
        public int ExplosionsLeft = explosionsLeft;
        public readonly int MaxShown = maxShown;
    }

    internal readonly List<M04SSabertailLine> m04sSabertailLines = [];
    internal int m04sSabertailCasts;
    private readonly List<EwExStackEntry> m04sWickedBlazeStacks = [];
    internal int m04sWickedBlazeFinished;
    private DateTime m04sWickedBlazeNextNonDup;

    // MustardBomb
    internal int m04sMustardMech; // 0=None, 1=Tethers, 2=Nisi, 3=Done
    private BozjaActor? m04sMustardTetherTarget;
    private ulong m04sMustardBombTargets;
    private ulong m04sMustardForbidden;
    private readonly List<EwExSpreadEntry> m04sMustardSpreads = [];

    // AetherialConversion
    private int m04sAetherialMech; // 0=None, 1=AOE, 2=Knockback
    private float m04sAetherialFirstOffsetX;
    internal int m04sAetherialCasts;

    // TwilightSabbath
    internal readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> m04sTwilightAoes = [];
    internal int m04sTwilightCasts;

    // MidnightSabbath / ConcentratedScatteredBurst
    internal readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> m04sMidnightAoes = [];
    internal int m04sMidnightCasts;
    private readonly List<EwExStackEntry> m04sCsbStacks = [];
    private readonly List<EwExSpreadEntry> m04sCsbSpreads = [];
    private int m04sCsbFinishedStacks;
    private int m04sCsbFinishedSpreads;

    // FlameSlash / RainingSwords / ChainLightning
    private BozjaCast? m04sFlameSlashAoe;
    internal bool m04sFlameSlashSmallArena;
    internal int m04sFlameSlashCasts;
    private readonly List<DtSavTower> m04sRainingTowers = [];
    internal int m04sRainingSwordsCasts;
    private readonly List<Vector3> m04sChainAoes = [];
    internal int m04sChainLightningCasts;

    // SunriseSabbath
    private ulong m04sSunrisePositron;
    private readonly int[] m04sSunriseBaitOrder = new int[M04SPartyLimit];
    private readonly List<BozjaActor> m04sSunriseBirds = [];
    internal readonly List<DtSavTower> m04sSunriseTowers = [];
    internal int m04sSunriseTowersCasts;
    internal readonly List<(BozjaActor Cannon, bool Positron)> m04sSunriseCannons = [];
    private ulong m04sSunriseStreamForbidden;
    internal int m04sSunriseStreamCasts;

    // SwordQuiver
    internal int m04sSwordQuiverRaidwideCasts;
    private readonly List<BozjaCast> m04sSwordQuiverBursts = [];
    internal int m04sSwordQuiverBurstCasts;
    internal int m04sSwordQuiverLacerationCasts;

    internal void M04SSetArena(IGeometryShape shape, Vector3 center, float sampleRadius)
    {
        Arena = shape;
        Center = center;
        dtSavSampleRadius = sampleRadius;
    }

    private void ClearM04S()
    {
        m04sBossP2 = null;
        m04sBewitchingCasts = 0;
        m04sEwHuntBurstCasters = 0;
        m04sEwHuntBurstCasts = 0;
        m04sWickedSpecialCasts = 0;
        m04sWickedFireCasters = 0;
        m04sWickedFireCasts = 0;
        m04sSoulshockCasts = 0;
        m04sImpactCasts = 0;
        m04sCannonboltCasts = 0;
        m04sCrossTailCasts = 0;
        m04sCrossTailLastCasts = 0;

        ClearM04SRule("WickedJolt");
        ClearM04SRule("ElectrifyingWitchHuntSpread");
        ClearM04SRule("ElectrifyingWitchHuntResolve");
        ClearM04SRule("WideningNarrowingWitchHunt");
        ClearM04SRule("WideningNarrowingWitchHuntBait");
        ClearM04SRule("ElectropeEdgeWitchgleam");
        ClearM04SRule("ElectropeEdgeStar");
        ClearM04SRule("LightningCage");
        ClearM04SRule("LightningCageWitchgleam");
        ClearM04SRule("WickedBolt");
        ClearM04SRule("StampedingThunder");
        ClearM04SRule("ElectronStream");
        ClearM04SRule("ElectronStreamCurrent");
        ClearM04SRule("FulminousField");
        ClearM04SRule("ConductionPoint");
        ClearM04SRule("ForkedFissures");
        ClearM04SRule("Sabertail");
        ClearM04SRule("WickedBlaze");
        ClearM04SRule("MustardBomb");
        ClearM04SRule("AetherialConversion");
        ClearM04SRule("TwilightSabbath");
        ClearM04SRule("MidnightSabbath");
        ClearM04SRule("ConcentratedScatteredBurst");
        ClearM04SRule("FlameSlash");
        ClearM04SRule("RainingSwords");
        ClearM04SRule("ChainLightning");
        ClearM04SRule("SunriseSabbath");
        ClearM04SRule("SunriseSabbathSoaringSoulpress");
        ClearM04SRule("SunriseSabbathElectronStream");
        ClearM04SRule("SwordQuiverRaidwide");
        ClearM04SRule("SwordQuiverBurst");
        ClearM04SRule("SwordQuiverLaceration");
    }

    private void ClearM04SRule(string name)
    {
        switch (name)
        {
            case "BewitchingFlight":
                m04sBewitchingCasts = 0;
                break;
            case "Electray":
                m04sElectrays.Clear();
                break;
            case "ElectrifyingWitchHuntBurst":
                m04sEwHuntBurstCasters = 0;
                m04sEwHuntBurstCasts = 0;
                break;
            case "WickedSpecialCenter":
            case "WickedSpecialSides":
                m04sWickedSpecialCasts = 0;
                break;
            case "WickedFire":
                m04sWickedFireCasters = 0;
                m04sWickedFireCasts = 0;
                break;
            case "Soulshock":
                m04sSoulshockCasts = 0;
                break;
            case "Impact":
                m04sImpactCasts = 0;
                break;
            case "Cannonbolt":
                m04sCannonboltCasts = 0;
                break;
            case "CrossTailSwitch":
                m04sCrossTailCasts = 0;
                break;
            case "CrossTailSwitchLast":
                m04sCrossTailLastCasts = 0;
                break;
            case "WickedJolt":
                m04sJoltSource = null;
                m04sJoltPrevTarget = 0;
                m04sJoltBaits.Clear();
                m04sWickedJoltCasts = 0;
                break;
            case "ElectrifyingWitchHuntSpread":
                m04sEwHuntSpreads.Clear();
                break;
            case "ElectrifyingWitchHuntResolve":
                m04sEwHuntResolveMech = 0;
                m04sEwHuntForbidBait = 0;
                m04sEwHuntBaitsMask = 0;
                m04sEwHuntResolveAct = default;
                break;
            case "WideningNarrowingWitchHunt":
                m04sWnHuntAoes.Clear();
                m04sWnHuntCasts = 0;
                break;
            case "WideningNarrowingWitchHuntBait":
                m04sWnBaitMech = 0;
                m04sWnBaitAct = default;
                m04sWnBaitForbidden = 0;
                m04sWnBaitCasts = 0;
                m04sWnBaits.Clear();
                break;
            case "ElectropeEdgeWitchgleam":
                m04sEeWitchgleamAoe = null;
                m04sEeWitchgleamCasts = 0;
                break;
            case "ElectropeEdgeStar":
                m04sEeStacks.Clear();
                m04sEeSpreads.Clear();
                break;
            case "LightningCage":
                m04sCagePatternMask = 0;
                m04sCageActivation = default;
                m04sCageNumSparks = 0;
                m04sCageNumGleams = 0;
                m04sCageNumCasts = 0;
                Array.Clear(m04sCageOrder);
                Array.Clear(m04sCageGleams);
                break;
            case "LightningCageWitchgleam":
                m04sCageBaits.Clear();
                m04sLcWitchgleamCasts = 0;
                break;
            case "WickedBolt":
                m04sWickedBoltStacks.Clear();
                m04sWickedBoltFinished = 0;
                break;
            case "StampedingThunder":
                m04sStampedingAoe = null;
                m04sStampedingSmallArena = false;
                m04sStampedingCasts = 0;
                break;
            case "ElectronStream":
                m04sPosCaster = null;
                m04sNegCaster = null;
                m04sPositronMask = 0;
                m04sNegatronMask = 0;
                break;
            case "ElectronStreamCurrent":
                Array.Clear(m04sCurrentStatus);
                m04sCurrentActivation = default;
                m04sCurrentNumCasts = 0;
                break;
            case "FulminousField":
                m04sFulminousActive = false;
                m04sFulminousPos = default;
                m04sFulminousDir = 0f;
                m04sFulminousAct = default;
                m04sFulminousCasts = 0;
                break;
            case "ConductionPoint":
                m04sConductionSpreads.Clear();
                break;
            case "ForkedFissures":
                m04sFissuresSource = null;
                Array.Fill(m04sFissuresRoles, 1);
                m04sFissuresCasts = 0;
                break;
            case "Sabertail":
                m04sSabertailLines.Clear();
                m04sSabertailCasts = 0;
                break;
            case "WickedBlaze":
                m04sWickedBlazeStacks.Clear();
                m04sWickedBlazeFinished = 0;
                m04sWickedBlazeNextNonDup = default;
                break;
            case "MustardBomb":
                m04sMustardMech = 0;
                m04sMustardTetherTarget = null;
                m04sMustardBombTargets = 0;
                m04sMustardForbidden = 0;
                m04sMustardSpreads.Clear();
                break;
            case "AetherialConversion":
                m04sAetherialMech = 0;
                m04sAetherialFirstOffsetX = 0f;
                m04sAetherialCasts = 0;
                break;
            case "TwilightSabbath":
                m04sTwilightAoes.Clear();
                m04sTwilightCasts = 0;
                break;
            case "MidnightSabbath":
                m04sMidnightAoes.Clear();
                m04sMidnightCasts = 0;
                break;
            case "ConcentratedScatteredBurst":
                m04sCsbStacks.Clear();
                m04sCsbSpreads.Clear();
                m04sCsbFinishedStacks = 0;
                m04sCsbFinishedSpreads = 0;
                break;
            case "FlameSlash":
                m04sFlameSlashAoe = null;
                m04sFlameSlashSmallArena = false;
                m04sFlameSlashCasts = 0;
                break;
            case "RainingSwords":
                m04sRainingTowers.Clear();
                m04sRainingSwordsCasts = 0;
                break;
            case "ChainLightning":
                m04sChainAoes.Clear();
                m04sChainLightningCasts = 0;
                break;
            case "SunriseSabbath":
                m04sSunrisePositron = 0;
                Array.Clear(m04sSunriseBaitOrder);
                break;
            case "SunriseSabbathSoaringSoulpress":
                m04sSunriseBirds.Clear();
                m04sSunriseTowers.Clear();
                m04sSunriseTowersCasts = 0;
                break;
            case "SunriseSabbathElectronStream":
                m04sSunriseCannons.Clear();
                m04sSunriseStreamForbidden = 0;
                m04sSunriseStreamCasts = 0;
                break;
            case "SwordQuiverRaidwide":
                m04sSwordQuiverRaidwideCasts = 0;
                break;
            case "SwordQuiverBurst":
                m04sSwordQuiverBursts.Clear();
                m04sSwordQuiverBurstCasts = 0;
                break;
            case "SwordQuiverLaceration":
                m04sSwordQuiverLacerationCasts = 0;
                break;
        }
    }

    private void ReplayM04SRule(BozjaRule rule)
    {
        if (rule.Component == "ConductionPoint")
        {
            var act = Now.AddSeconds(12d);
            foreach (var (_, p) in SbExLivingParty())
                m04sConductionSpreads.Add(new(p, 6f, act));
        }
        else if (rule.Component == "ForkedFissures")
        {
            Array.Fill(m04sFissuresRoles, 1);
        }
        else if (rule.Component == "Electray")
        {
            foreach (var actor in Actors.Values)
                if (!actor.Destroyed && actor.Actor.Oid == 0x43ACu)
                    m04sElectrays.Add((actor.Actor.Id, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(6.8d)));
        }
    }

    private void M04SActorCreated(BozjaActor actor)
    {
        if (DtSavHas("Electray") && actor.Actor.Oid == 0x43ACu)
            m04sElectrays.Add((actor.Actor.Id, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(6.8d)));
    }

    private void UpdateM04S()
    {
        m04sBossP2 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x43AEu);

        if (DtSavHas("WickedJolt") && m04sJoltSource != null && m04sJoltBaits.Count != 0
            && Actors.TryGetValue(m04sJoltSource.Actor.TargetId, out var joltTarget) && !joltTarget.Destroyed)
        {
            if (m04sJoltBaits.Count == 1 && m04sWickedJoltCasts == 1)
                m04sJoltBaits[0] = m04sJoltBaits[0] with { Target = joltTarget };
            else if (m04sJoltBaits.Count == 2)
                m04sJoltBaits[1] = m04sJoltBaits[1] with { Target = joltTarget };
        }

        if (DtSavHas("WideningNarrowingWitchHuntBait") && m04sWnBaitMech != 0 && Primary != null)
        {
            m04sWnBaits.Clear();
            var isNear = m04sWnBaitMech == 1;
            var sorted = SbExLivingParty()
                .OrderBy(p =>
                {
                    var dSq = DistanceSquared(p.Actor.Actor.Position, Center);
                    return isNear ? dSq : -dSq;
                })
                .Take(2);
            foreach (var (_, p) in sorted)
                m04sWnBaits.Add(new(Primary, p, M04SWnBaitCircle, m04sWnBaitAct));
        }

        if (DtSavHas("ElectrifyingWitchHuntResolve"))
        {
            m04sEwHuntBaitsMask = 0;
            if (m04sEwHuntResolveMech != 0)
            {
                var ordered = SbExLivingParty()
                    .OrderBy(p => DistanceSquared(p.Actor.Actor.Position, Center))
                    .ToArray();
                var slice = m04sEwHuntResolveMech == 1 ? ordered.Take(4) : ordered.TakeLast(4);
                foreach (var (slot, _) in slice)
                    if (slot is >= 0 and < 64)
                        m04sEwHuntBaitsMask |= 1UL << slot;
            }
        }

        if (DtSavHas("SunriseSabbathElectronStream") && DtSavHas("SunriseSabbath"))
        {
            var baitOrder = m04sSunriseStreamCasts == 0 ? 1 : 2;
            ulong forbid = 0;
            foreach (var (slot, _) in SbExLivingParty())
                if (slot is >= 0 and < M04SPartyLimit && m04sSunriseBaitOrder[slot] != baitOrder)
                    forbid |= 1UL << slot;
            m04sSunriseStreamForbidden = forbid;
        }
    }

    private int M04SSlotById(ulong id)
        => Actors.TryGetValue(id, out var actor) ? SbExSlot(actor) : -1;

    private static Vector3 M04SKnockbackEnd(Vector3 pos, Vector3 origin, float dist)
    {
        var dx = pos.X - origin.X;
        var dz = pos.Z - origin.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        return len < 1e-4f ? pos : pos + new Vector3(dist * dx / len, 0f, dist * dz / len);
    }

    private static bool M04SInCone(Vector3 pos, Vector3 origin, float dirRad, float radius, float halfAngleRad)
    {
        var dx = pos.X - origin.X;
        var dz = pos.Z - origin.Z;
        var lenSq = dx * dx + dz * dz;
        if (lenSq > radius * radius) return false;
        if (lenSq < 1e-6f) return true;
        var (sin, cos) = MathF.SinCos(dirRad);
        return dx * sin + dz * cos >= MathF.Sqrt(lenSq) * MathF.Cos(halfAngleRad);
    }

    private bool StartM04S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "ElectrifyingWitchHuntBurst" when spell.ActionId == 38378u:
                ++m04sEwHuntBurstCasters;
                return false;
            case "WickedFire" when spell.ActionId == 38449u:
                ++m04sWickedFireCasters;
                return false;
            case "WickedJolt" when spell.ActionId == 38384u:
                m04sJoltSource = actor;
                if (Actors.TryGetValue(actor.Actor.TargetId, out var t) && !t.Destroyed)
                {
                    m04sJoltBaits.Add(new(actor, t, M04SJoltRect, DtSavCastFinish(actor)));
                    m04sJoltBaits.Add(new(actor, t, M04SJoltRect, DtSavCastFinish(actor, 3.2d)));
                }
                return true;
            case "ElectrifyingWitchHuntSpread" when spell.ActionId == 38373u:
                var ewAct = DtSavCastFinish(actor, 0.1f);
                foreach (var (_, p) in SbExLivingParty())
                    m04sEwHuntSpreads.Add(new(p, 6f, ewAct));
                return true;
            case "WideningNarrowingWitchHunt" when spell.ActionId is 38368u or 38369u:
                var outFirst = spell.ActionId == 38368u;
                var first = outFirst ? M04SWnOutCircle : M04SWnInDonut;
                var second = outFirst ? M04SWnInDonut : M04SWnOutCircle;
                m04sWnHuntAoes.Add((first, spell.Location, DtSavCastFinish(actor, 1.1f)));
                m04sWnHuntAoes.Add((second, spell.Location, DtSavCastFinish(actor, 4.6f)));
                m04sWnHuntAoes.Add((first, spell.Location, DtSavCastFinish(actor, 8.1f)));
                m04sWnHuntAoes.Add((second, spell.Location, DtSavCastFinish(actor, 11.6f)));
                return true;
            case "ElectropeEdgeWitchgleam" when spell.ActionId == 38342u:
                m04sEeWitchgleamAoe = SbExMakeCast(rule, actor, M04SWitchgleamCross, spell.Location, 45f * MathConstants.DegToRad, DtSavCastFinish(actor, 1.2d));
                return true;
            case "LightningCage" when spell.ActionId == 38351u:
                var idx = M04SPositionToIndex(actor.Actor.Position);
                m04sCagePatternMask |= 1UL << idx;
                m04sCageActivation = DtSavCastFinish(actor);
                return true;
            case "LightningCageWitchgleam" when spell.ActionId == 38789u:
                var lcAct = DtSavCastFinish(actor, 1.2d);
                foreach (var (_, p) in SbExLivingParty())
                    m04sCageBaits.Add(new(actor, p, M04SCageBaitRect, lcAct));
                return true;
            case "ElectronStream":
                if (spell.ActionId == 38360u) m04sPosCaster = actor;
                else if (spell.ActionId == 38361u) m04sNegCaster = actor;
                return true;
            case "FulminousField" when spell.ActionId == 37118u:
                m04sFulminousActive = true;
                m04sFulminousDir = spell.Rotation ?? actor.Actor.Rotation;
                m04sFulminousPos = spell.Location;
                m04sFulminousAct = DtSavCastFinish(actor);
                return true;
            case "Sabertail" when spell.ActionId == 38389u:
                var rot = spell.Rotation ?? actor.Actor.Rotation;
                var (sin, cos) = MathF.SinCos(rot);
                var dx = sin;
                var dz = cos;
                var pos = actor.Actor.Position;
                var ox = pos.X - Center.X;
                var oz = (pos.Z - Center.Z) * 0.99f;
                var distToBorder = M04SRaycastRect(ox, oz, dx, dz, 20f, 15f);
                var step = new Vector3(6.5f * dx, 0f, 6.5f * dz);
                var count = float.IsFinite(distToBorder) && distToBorder < 1000f ? (int)(distToBorder / 6.5f) + 1 : 0;
                m04sSabertailLines.Add(new(pos, step, DtSavCastFinish(actor), 0.7d, count, 5));
                return true;
            case "AetherialConversion" when spell.ActionId is 38402u or 38403u or 38404u or 38405u:
                m04sAetherialMech = spell.ActionId is 38402u or 38404u ? 1 : 2;
                m04sAetherialFirstOffsetX = spell.ActionId is 38402u or 38403u ? -10f : 10f;
                return true;
            case "ConcentratedScatteredBurst" when spell.ActionId is 38443u or 38444u:
                var csbAct = DtSavCastFinish(actor, 0.1f);
                if (spell.ActionId == 38443u) M04SAddCsbStacks(csbAct);
                else M04SAddCsbSpreads(csbAct);
                return true;
            case "FlameSlash" when spell.ActionId == 38421u:
                m04sFlameSlashAoe = SbExMakeCast(rule, actor, M04SFlameSlashRect, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor));
                return true;
            case "RainingSwords" when spell.ActionId == 38423u:
                m04sRainingTowers.Add(new(spell.Location, 3f, 1, 1, 0UL, DtSavCastFinish(actor)));
                return true;
            case "SwordQuiverBurst" when spell.ActionId is 38393u or 38394u or 38395u:
                var sqAct = DtSavCastFinish(actor, 8.9f);
                m04sSwordQuiverBursts.Add(SbExMakeCast(rule, actor, M04SSwordBurstRect, Center, -0.003f * MathConstants.DegToRad, sqAct));
                m04sSwordQuiverBursts.Add(SbExMakeCast(rule, actor, M04SSwordBurstRect, Center, 117.998f * MathConstants.DegToRad, sqAct));
                m04sSwordQuiverBursts.Add(SbExMakeCast(rule, actor, M04SSwordBurstRect, Center, -118.003f * MathConstants.DegToRad, sqAct));
                var zOff = spell.ActionId == 38393u ? -10f : spell.ActionId == 38395u ? 10f : 0f;
                m04sSwordQuiverBursts.Add(SbExMakeCast(rule, actor, M04SSwordBurstRect, Center + new Vector3(0f, 0f, zOff), 89.999f * MathConstants.DegToRad, sqAct));
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private bool FinishM04S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "LightningCage" when spell.ActionId == 38351u:
                ++m04sCageNumCasts;
                m04sCagePatternMask = 0;
                return true;
            case "ElectronStream":
                if (spell.ActionId == 38360u) m04sPosCaster = null;
                else if (spell.ActionId == 38361u) m04sNegCaster = null;
                return true;
            case "FlameSlash" when spell.ActionId == 38421u:
                m04sFlameSlashAoe = null;
                m04sFlameSlashSmallArena = true;
                ++m04sFlameSlashCasts;
                return true;
            case "RainingSwords" when spell.ActionId == 38423u:
                m04sRainingTowers.RemoveAll(t => AlmostEqual(t.Position, spell.Location));
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private void M04SEffect(BozjaActor caster, uint action, ulong target, ulong[] targets)
    {
        if (action == 38377u && DtSavHas("BewitchingFlight")) ++m04sBewitchingCasts;
        if (action == 38379u && DtSavHas("Electray"))
        {
            for (var i = 0; i < m04sElectrays.Count; ++i)
                if (m04sElectrays[i].ActorId == caster.Actor.Id)
                {
                    m04sElectrays.RemoveAt(i);
                    break;
                }
        }
        if (action == 38378u && DtSavHas("ElectrifyingWitchHuntBurst")) ++m04sEwHuntBurstCasts;
        if (action is 38417u or 38419u) ++m04sWickedSpecialCasts;
        if (action == 38449u && DtSavHas("WickedFire")) ++m04sWickedFireCasts;
        if (action == 20033u && DtSavHas("Soulshock")) ++m04sSoulshockCasts;
        if (action == 20034u && DtSavHas("Impact")) ++m04sImpactCasts;
        if (action == 39120u && DtSavHas("Cannonbolt")) ++m04sCannonboltCasts;
        if (action == 38387u && DtSavHas("CrossTailSwitch")) ++m04sCrossTailCasts;
        if (action == 38388u && DtSavHas("CrossTailSwitchLast")) ++m04sCrossTailLastCasts;

        if (DtSavHas("WickedJolt") && action is 38384u or 38385u)
        {
            ++m04sWickedJoltCasts;
            m04sJoltPrevTarget = target == caster.Actor.Id && targets.Length != 0 ? targets[0] : target;
            if (m04sJoltBaits.Count != 0) m04sJoltBaits.RemoveAt(0);
        }

        if (DtSavHas("ElectrifyingWitchHuntSpread") && action == 38374u)
            m04sEwHuntSpreads.Clear();

        if (DtSavHas("ElectrifyingWitchHuntResolve"))
        {
            if (action == 38367u)
            {
                m04sEwHuntResolveMech = 0;
                m04sEwHuntBaitsMask = 0;
            }
            else if (action == 38375u) m04sEwHuntForbidBait = 0;
        }

        if (DtSavHas("WideningNarrowingWitchHunt") && action is 19729u or 19730u)
        {
            ++m04sWnHuntCasts;
            if (m04sWnHuntAoes.Count != 0) m04sWnHuntAoes.RemoveAt(0);
        }

        if (DtSavHas("WideningNarrowingWitchHuntBait") && action == 38372u)
        {
            ++m04sWnBaitCasts;
            var slot = M04SSlotById(target);
            if (slot is >= 0 and < 64) m04sWnBaitForbidden |= 1UL << slot;
            m04sWnBaitAct = Now.AddSeconds(3.5d);
            if ((m04sWnBaitCasts & 1) == 0 && m04sWnBaitMech != 0)
                m04sWnBaitMech = m04sWnBaitMech == 1 ? 2 : 1;
        }

        if (DtSavHas("ElectropeEdgeWitchgleam") && action == 38343u)
            ++m04sEeWitchgleamCasts;

        if (DtSavHas("ElectropeEdgeStar") && action is 38352u or 38353u)
        {
            m04sEeStacks.Clear();
            m04sEeSpreads.Clear();
        }

        if (DtSavHas("LightningCage"))
        {
            if (action == 38790u)
            {
                ++m04sCageNumGleams;
                for (var i = 0; i < targets.Length; ++i)
                {
                    var slot = M04SSlotById(targets[i]);
                    if (slot is >= 0 and < M04SPartyLimit) ++m04sCageGleams[slot];
                }
            }
            else if (action is 38347u or 38348u)
            {
                ++m04sCageNumSparks;
            }
        }

        if (DtSavHas("LightningCageWitchgleam") && action == 38790u)
            ++m04sLcWitchgleamCasts;

        if (DtSavHas("WickedBolt") && action == 38382u)
            ++m04sWickedBoltFinished;

        if (DtSavHas("StampedingThunder"))
        {
            switch (action)
            {
                case 38354u:
                    m04sStampedingAoe = SbExMakeCast(DtSavRule("StampedingThunder")!, caster, M04SStampedingRect,
                        caster.Actor.Position - new Vector3(5f, 0f, 0f), caster.Actor.Rotation, Now.AddSeconds(2.4d));
                    break;
                case 38355u:
                    m04sStampedingAoe = SbExMakeCast(DtSavRule("StampedingThunder")!, caster, M04SStampedingRect,
                        caster.Actor.Position + new Vector3(5f, 0f, 0f), caster.Actor.Rotation, Now.AddSeconds(2.4d));
                    break;
                case 36151u:
                    ++m04sStampedingCasts;
                    break;
                case 36399u:
                    ++m04sStampedingCasts;
                    m04sStampedingAoe = null;
                    var centerX = 100f + 3f * (100f - caster.Actor.Position.X);
                    var ionCenter = new Vector3(centerX, 0f, 100f);
                    M04SSetArena(new RectangleGeometry(ionCenter, 0f, 10f, 40f), ionCenter, 20f);
                    m04sStampedingSmallArena = true;
                    break;
            }
        }

        if (DtSavHas("ElectronStreamCurrent") && action == 38362u)
            ++m04sCurrentNumCasts;

        if (DtSavHas("FulminousField") && m04sFulminousActive && action is 37118u or 39117u)
        {
            ++m04sFulminousCasts;
            m04sFulminousDir = caster.Actor.Rotation + 22.5f * MathConstants.DegToRad;
            m04sFulminousAct = Now.AddSeconds(3d);
        }

        if (DtSavHas("ForkedFissures"))
        {
            if (action == 39118u)
            {
                m04sFissuresSource = caster;
                var slot = M04SSlotById(target);
                if (slot is >= 0 and < M04SPartyLimit) m04sFissuresRoles[slot] = 2;
            }
            else if (action == 39119u)
            {
                ++m04sFissuresCasts;
            }
        }

        if (DtSavHas("Sabertail") && action is 38389u or 38390u)
        {
            ++m04sSabertailCasts;
            var pos = caster.Actor.Position;
            for (var i = 0; i < m04sSabertailLines.Count; ++i)
            {
                var line = m04sSabertailLines[i];
                if (AlmostEqual(line.Next, pos))
                {
                    line.Next = pos + line.Advance;
                    line.NextExplosion = Now.AddSeconds(line.TimeToNext);
                    --line.ExplosionsLeft;
                    if (line.ExplosionsLeft == 0)
                        m04sSabertailLines.RemoveAt(i);
                    break;
                }
            }
        }

        if (DtSavHas("WickedBlaze") && action == 38392u && Now > m04sWickedBlazeNextNonDup)
        {
            ++m04sWickedBlazeFinished;
            m04sWickedBlazeNextNonDup = Now.AddSeconds(0.5d);
        }

        if (DtSavHas("MustardBomb"))
        {
            if (action is 38431u or 38432u)
            {
                m04sMustardMech = 2;
                m04sMustardSpreads.Clear();
                var slot = M04SSlotById(target);
                if (slot is >= 0 and < 64) m04sMustardForbidden |= 1UL << slot;
            }
            else if (action == 38433u)
            {
                m04sMustardMech = 3;
                m04sMustardSpreads.Clear();
            }
        }

        if (DtSavHas("AetherialConversion") && action is 38414u or 38415u)
            ++m04sAetherialCasts;

        if (DtSavHas("TwilightSabbath") && action is 38441u or 38442u)
        {
            ++m04sTwilightCasts;
            if (m04sTwilightAoes.Count != 0) m04sTwilightAoes.RemoveAt(0);
        }

        if (DtSavHas("MidnightSabbath") && action is 38439u or 38436u)
        {
            ++m04sMidnightCasts;
            if (m04sMidnightAoes.Count != 0) m04sMidnightAoes.RemoveAt(0);
        }

        if (DtSavHas("ConcentratedScatteredBurst"))
        {
            if (action == 38445u)
            {
                ++m04sCsbFinishedSpreads;
                m04sCsbSpreads.Clear();
                if (m04sCsbFinishedStacks == 0) M04SAddCsbStacks(Now.AddSeconds(3.1d));
            }
            else if (action == 38446u)
            {
                ++m04sCsbFinishedStacks;
                m04sCsbStacks.Clear();
                if (m04sCsbFinishedSpreads == 0) M04SAddCsbSpreads(Now.AddSeconds(3.1d));
            }
        }

        if (DtSavHas("RainingSwords") && action == 38423u)
            ++m04sRainingSwordsCasts;

        if (DtSavHas("ChainLightning") && action is 38426u or 38427u)
        {
            ++m04sChainLightningCasts;
            if (m04sChainAoes.Count != 0) m04sChainAoes.RemoveAt(0);
        }

        if (DtSavHas("SunriseSabbathSoaringSoulpress"))
        {
            if (action is 38440u or 39259u)
            {
                ++m04sSunriseTowersCasts;
                m04sSunriseTowers.Clear();
            }
            else if (action is 38417u or 38419u)
            {
                foreach (var b in m04sSunriseBirds) M04SAddSunriseTower(b, 2);
            }
        }

        if (DtSavHas("SunriseSabbathElectronStream") && action is 38437u or 38438u or 39257u or 39258u)
        {
            ++m04sSunriseStreamCasts;
            m04sSunriseCannons.Clear();
        }

        if (DtSavHas("SwordQuiverRaidwide") && action is 38396u or 38397u or 38398u or 38399u)
            ++m04sSwordQuiverRaidwideCasts;
        if (DtSavHas("SwordQuiverBurst") && action == 38400u)
            ++m04sSwordQuiverBurstCasts;
        if (DtSavHas("SwordQuiverLaceration") && action == 38401u)
            ++m04sSwordQuiverLacerationCasts;
    }

    private void M04SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Want(string name) => DtSavHas(name) && (onlyRule == null || onlyRule.Component == name);

        if (Want("ElectrifyingWitchHuntResolve") && gain)
        {
            if (status.Id == 587u && SbExSlot(actor) is >= 0 and < 64 and var fSlot)
                m04sEwHuntForbidBait |= 1UL << fSlot;
            else if (status.Id == 2970u)
            {
                m04sEwHuntResolveMech = status.Param switch { 0x2F6 => 1, 0x2F7 => 2, _ => 0 };
                m04sEwHuntResolveAct = status.ExpiresAt;
            }
        }

        if (Want("WideningNarrowingWitchHuntBait") && gain && status.Id == 2970u && m04sWnBaitMech == 0)
        {
            m04sWnBaitAct = status.ExpiresAt.AddSeconds(12.2d);
            m04sWnBaitMech = status.Param switch { 0x2F6 => 1, 0x2F7 => 2, _ => 0 };
        }

        if (Want("ElectropeEdgeStar") && gain && status.Id == 2970u)
        {
            if (status.Param == 0x2F0)
            {
                var cageActive = DtSavHas("LightningCage");
                var act = status.ExpiresAt.AddSeconds(1d);
                foreach (var (slot, p) in SbExLivingParty())
                    if (cageActive ? (slot is >= 0 and < M04SPartyLimit && m04sCageOrder[slot] == 2) : EwExSupport(p))
                        m04sEeStacks.Add(new(p, 6f, act, 2, int.MaxValue, 0UL));
            }
            else if (status.Param == 0x2F1)
            {
                var act = status.ExpiresAt.AddSeconds(1d);
                foreach (var (_, p) in SbExLivingParty())
                    m04sEeSpreads.Add(new(p, 6f, act));
            }
        }

        if (Want("LightningCage") && gain && status.Id == 3999u && SbExSlot(actor) is >= 0 and < M04SPartyLimit and var cSlot)
            m04sCageOrder[cSlot] = (status.ExpiresAt - Now).TotalSeconds < 30d ? 1 : 2;

        if (Want("ElectronStream") && gain && SbExSlot(actor) is >= 0 and < 64 and var eSlot)
        {
            if (status.Id == 4000u) m04sPositronMask |= 1UL << eSlot;
            else if (status.Id == 4001u) m04sNegatronMask |= 1UL << eSlot;
        }

        if (Want("ElectronStreamCurrent") && gain && status.Id is 4002u or 4003u or 4004u or 4005u or 4006u)
        {
            if (SbExSlot(actor) is >= 0 and < M04SPartyLimit and var curSlot)
                m04sCurrentStatus[curSlot] = status.Id;
            m04sCurrentActivation = status.ExpiresAt;
        }

        if (Want("MustardBomb") && status.Id == 4007u)
        {
            var slot = SbExSlot(actor);
            if (gain)
            {
                if (slot is >= 0 and < 64) m04sMustardBombTargets |= 1UL << slot;
                m04sMustardSpreads.Add(new(actor, 6f, status.ExpiresAt));
            }
            else
            {
                if (slot is >= 0 and < 64) m04sMustardBombTargets &= ~(1UL << slot);
                m04sMustardSpreads.RemoveAll(s => ReferenceEquals(s.Target, actor));
            }
        }

        if (Want("SunriseSabbath") && gain && status.Id is 4000u or 4001u
            && SbExSlot(actor) is >= 0 and < M04SPartyLimit and var sSlot)
        {
            if (status.Id == 4000u) m04sSunrisePositron |= 1UL << sSlot;
            else m04sSunrisePositron &= ~(1UL << sSlot);
            m04sSunriseBaitOrder[sSlot] = (status.ExpiresAt - Now).TotalSeconds < 30d ? 1 : 2;
        }

        if (Want("SunriseSabbathElectronStream") && gain && actor.Actor.Oid == 0x43ABu && status.Id == 2970u)
        {
            m04sSunriseCannons.Add((actor, status.Param == 0x2F5));
            var baitOrder = m04sSunriseStreamCasts == 0 ? 1 : 2;
            ulong forbid = 0;
            foreach (var (slot, _) in SbExLivingParty())
                if (slot is >= 0 and < M04SPartyLimit && m04sSunriseBaitOrder[slot] != baitOrder)
                    forbid |= 1UL << slot;
            m04sSunriseStreamForbidden = forbid;
        }
    }

    private void M04SIcon(BozjaActor actor, uint icon)
    {
        if (icon != 316u) return;
        if (DtSavHas("WickedBolt"))
            m04sWickedBoltStacks.Add(new(actor, 5f, Now.AddSeconds(5.1d), 8, 8, 0UL));
        if (DtSavHas("WickedBlaze"))
            m04sWickedBlazeStacks.Add(new(actor, 10f, Now.AddSeconds(5.1d), 4, 4, 0UL));
    }

    private void M04STether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule)
    {
        bool Want(string name) => DtSavHas(name) && (onlyRule == null || onlyRule.Component == name);

        if (Want("MustardBomb") && tether.Id == 283u)
        {
            var slot = SbExSlot(source);
            if (cancel)
            {
                if (slot is >= 0 and < 64) m04sMustardBombTargets &= ~(1UL << slot);
                return;
            }
            if (slot is >= 0 and < 64) m04sMustardBombTargets |= 1UL << slot;
            if (m04sMustardMech == 0)
            {
                m04sMustardMech = 1;
                Actors.TryGetValue(tether.Target, out m04sMustardTetherTarget);
                var act = Now.AddSeconds(8.8d);
                foreach (var (_, p) in SbExLivingParty())
                    m04sMustardSpreads.Add(new(p, 6f, act));
            }
        }

        if (!cancel && Want("ChainLightning") && tether.Id is 279u or 280u)
            m04sChainAoes.Add(DungeonEncounter.QuantizedDungeonPosition(source.Actor.Position));
    }

    private void M04SActionTimeline(BozjaActor actor, ushort id)
    {
        if (actor.Actor.Oid != 0x43ABu) return;

        if (DtSavHas("TwilightSabbath"))
        {
            var (offset, delay) = id switch
            {
                0x11D6 => (-1, 7.1d),
                0x11D7 => (-1, 15.2d),
                0x11D8 => (1, 7.1d),
                0x11D9 => (1, 15.2d),
                _ => (0, 0d)
            };
            if (offset != 0)
            {
                m04sTwilightAoes.Add((DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
                    actor.Actor.Rotation + offset * (90f * MathConstants.DegToRad), Now.AddSeconds(delay)));
                m04sTwilightAoes.Sort((a, b) => a.Activation.CompareTo(b.Activation));
            }
        }

        if (DtSavHas("MidnightSabbath"))
        {
            var (shape, delay) = id switch
            {
                0x11D1 => (M04SMidnightCannon, 8.1d),
                0x11D2 => (M04SMidnightCannon, 12.1d),
                0x11D3 => (M04SMidnightDonut, 8.1d),
                0x11D4 => (M04SMidnightDonut, 12.1d),
                _ => ((GeometryTemplate?)null, 0d)
            };
            if (shape != null)
            {
                m04sMidnightAoes.Add((shape, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
                    actor.Actor.Rotation, Now.AddSeconds(delay)));
                m04sMidnightAoes.Sort((a, b) => a.Activation.CompareTo(b.Activation));
            }
        }

        if (DtSavHas("SunriseSabbathSoaringSoulpress") && id == 0x11D5)
        {
            m04sSunriseBirds.Add(actor);
            M04SAddSunriseTower(actor, 1);
        }
    }

    private void M04SMapEffect(byte index, uint state)
    {
        if (DtSavHas("StampedingThunder") && index == 0x00 && state is 0x00400004u or 0x00800004u)
        {
            M04SSetArena(DawntrailSavageCatalog.M04SP1DefaultArena, DawntrailSavageCatalog.M04SP1Center, 20f);
            m04sStampedingSmallArena = false;
        }
        if (DtSavHas("FlameSlash") && index == 17 && state == 0x00400001u)
            m04sFlameSlashSmallArena = false;
    }

    private void M04SAddCsbStacks(DateTime activation)
    {
        foreach (var (_, p) in SbExLivingParty())
            if (EwExSupport(p))
                m04sCsbStacks.Add(new(p, 5f, activation, 2, int.MaxValue, 0UL));
    }

    private void M04SAddCsbSpreads(DateTime activation)
    {
        foreach (var (_, p) in SbExLivingParty())
            m04sCsbSpreads.Add(new(p, 5f, activation));
    }

    private void M04SAddSunriseTower(BozjaActor bird, int forbiddenOrder)
    {
        var intercard = ((int)MathF.Round((bird.Actor.Rotation / MathConstants.DegToRad) / 45f) & 1) != 0;
        var (sin, cos) = MathF.SinCos(bird.Actor.Rotation);
        var dist = intercard ? 21.21320344f : 30f;
        var pos = bird.Actor.Position + new Vector3(sin * dist, 0f, cos * dist);
        ulong forbid = 0;
        foreach (var (slot, _) in SbExLivingParty())
            if (slot is >= 0 and < M04SPartyLimit && m04sSunriseBaitOrder[slot] == forbiddenOrder)
                forbid |= 1UL << slot;
        m04sSunriseTowers.Add(new(pos, 3.6f, 2, 2, forbid, default));
    }

    private static float M04SRaycastRect(float ox, float oz, float dx, float dz, float halfX, float halfZ)
    {
        var invX = 1f / dx;
        var invZ = 1f / dz;
        var tmin = -float.Epsilon;
        var tmax = float.MaxValue;
        var tx1 = (-halfX - ox) * invX;
        var tx2 = (halfX - ox) * invX;
        var tz1 = (-halfZ - oz) * invZ;
        var tz2 = (halfZ - oz) * invZ;
        static float Min(float x, float y) => x < y ? x : y;
        static float Max(float x, float y) => x > y ? x : y;
        tmin = Min(Max(tx1, tmin), Max(tx2, tmin));
        tmax = Max(Min(tx1, tmax), Min(tx2, tmax));
        tmin = Min(Max(tz1, tmin), Max(tz2, tmin));
        tmax = Max(Min(tz1, tmax), Min(tz2, tmax));
        return tmin > tmax ? float.MaxValue : tmin >= 0f ? tmin : tmax >= 0f ? tmax : float.MaxValue;
    }

    private static int M04SCoordToIndex(float c) => c switch
    {
        < 88f => 0,
        < 96f => 1,
        < 104f => 2,
        < 112f => 3,
        _ => 4
    };

    private static int M04SPositionToIndex(Vector3 pos) => (M04SCoordToIndex(pos.Z) << 3) | M04SCoordToIndex(pos.X);
    private static Vector3 M04SCellCenter(int index) => new(84f + 8f * (index & 7), 0f, 84f + 8f * (index >> 3));

    private List<int> M04SCageSafeCells(int slot)
    {
        if (m04sCagePatternMask == 0 || slot is < 0 or >= M04SPartyLimit) return [];
        var pIdx = -1;
        for (var i = 0; i < M04SCagePatterns.Length; ++i)
            if (M04SCagePatterns[i].Pattern == m04sCagePatternMask) { pIdx = i; break; }
        if (pIdx < 0) return [];
        var p = M04SCagePatterns[pIdx];
        var nextOrder = m04sCageNumSparks < 4 ? 1 : m04sCageNumSparks < 8 ? 2 : 3;
        if (m04sCageOrder[slot] != nextOrder) return [p.Safe];
        var sum = m04sCageGleams[slot] + nextOrder;
        if (sum == 3) return [p.Two1, p.Two2];
        if (sum == 4) return [p.Three1, p.Three2];
        return [];
    }

    private IEnumerable<(uint Status, BozjaActor Source, BozjaActor? Target)> M04SCurrentEntries(BozjaActor viewer)
    {
        var viewerZ = viewer.Actor.Position.Z - (Primary?.Actor.Position.Z ?? 100f);
        var vSlot = ViewerSlot(viewer);
        var vStatus = vSlot is >= 0 and < M04SPartyLimit ? m04sCurrentStatus[vSlot] : 0u;
        var party = SbExLivingParty().ToArray();
        for (var i = 0; i < party.Length; ++i)
        {
            var (idx, p) = party[i];
            if (idx is < 0 or >= M04SPartyLimit) continue;
            var st = m04sCurrentStatus[idx];
            if (st == 4002u)
            {
                if (vStatus == 4006u && (p.Actor.Position.Z - (Primary?.Actor.Position.Z ?? 100f)) * viewerZ < 0f) continue;
                yield return (st, p, M04SFindCurrentBaitTarget(party, p, true));
            }
            else if (st == 4003u)
            {
                if (vStatus == 4006u && (p.Actor.Position.Z - (Primary?.Actor.Position.Z ?? 100f)) * viewerZ > 0f) continue;
                yield return (st, p, M04SFindCurrentBaitTarget(party, p, false));
            }
            else if (st is 4004u or 4005u)
            {
                yield return (st, p, null);
            }
        }
    }

    private static BozjaActor? M04SFindCurrentBaitTarget((int Slot, BozjaActor Actor)[] party, BozjaActor source, bool farthest)
    {
        BozjaActor? best = null;
        var bestSq = farthest ? -1f : float.MaxValue;
        for (var i = 0; i < party.Length; ++i)
        {
            var p = party[i].Actor;
            if (ReferenceEquals(p, source)) continue;
            var sq = DistanceSquared(p.Actor.Position, source.Actor.Position);
            if (farthest ? sq > bestSq : sq < bestSq) { bestSq = sq; best = p; }
        }
        return best;
    }

    private (BozjaActor? Source, BozjaActor? Target) M04SFindColliderBaitPair(BozjaActor viewer)
    {
        var bossZ = Primary?.Actor.Position.Z ?? 100f;
        var tOff = viewer.Actor.Position.Z - bossZ;
        var party = SbExLivingParty().ToArray();
        for (var i = 0; i < party.Length; ++i)
        {
            var (slot, a) = party[i];
            if (slot is < 0 or >= M04SPartyLimit) continue;
            var st = m04sCurrentStatus[slot];
            var match = st switch
            {
                4002u => (a.Actor.Position.Z - bossZ) * tOff < 0f,
                4003u => (a.Actor.Position.Z - bossZ) * tOff > 0f,
                _ => false
            };
            if (match)
                return (a, M04SFindCurrentBaitTarget(party, a, st == 4002u));
        }
        return (null, null);
    }

    private IEnumerable<Vector3> M04SCurrentSafeSpots(int slot, BozjaActor viewer)
    {
        if (Primary == null || slot is < 0 or >= M04SPartyLimit) yield break;
        var dirZ = viewer.Actor.Position.Z - Primary.Actor.Position.Z > 0f ? 1f : -1f;
        var origin = Primary.Actor.Position;
        switch (m04sCurrentStatus[slot])
        {
            case 4002u:
            case 4003u:
                yield return origin + new Vector3(0f, 0f, 5f * dirZ);
                break;
            case 4004u:
            case 4005u:
                yield return origin + new Vector3(-2.5f, 0f, 2.5f * dirZ);
                yield return origin + new Vector3(2.5f, 0f, 2.5f * dirZ);
                break;
            case 4006u:
                yield return origin + new Vector3(0f, 0f, 6f * dirZ);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsTarget)> M04SSunriseStreamBaits()
    {
        var party = SbExLivingParty().ToArray();
        for (var i = 0; i < m04sSunriseCannons.Count; ++i)
        {
            var c = m04sSunriseCannons[i].Cannon;
            BozjaActor? closest = null;
            var bestSq = float.MaxValue;
            for (var j = 0; j < party.Length; ++j)
            {
                var p = party[j].Actor;
                var sq = DistanceSquared(p.Actor.Position, c.Actor.Position);
                if (sq < bestSq) { bestSq = sq; closest = p; }
            }
            if (closest != null)
                yield return (c, true);
        }
    }

    private BozjaActor? M04SClosestTo(BozjaActor cannon)
    {
        BozjaActor? closest = null;
        var bestSq = float.MaxValue;
        foreach (var (_, p) in SbExLivingParty())
        {
            var sq = DistanceSquared(p.Actor.Position, cannon.Actor.Position);
            if (sq < bestSq) { bestSq = sq; closest = p; }
        }
        return closest;
    }

    private IEnumerable<BozjaAoe> M04SVisible(BozjaActor viewer, BozjaRule rule)
    {
        var src = m04sBossP2 ?? Primary;
        if (src == null) yield break;
        var vSlot = ViewerSlot(viewer);

        switch (rule.Component)
        {
            case "Electray":
                for (var i = 0; i < m04sElectrays.Count; ++i)
                {
                    var e = m04sElectrays[i];
                    if (!Actors.TryGetValue(e.ActorId, out var elecSrc) || elecSrc.Destroyed)
                        elecSrc = src;
                    yield return new(SbExMakeCast(rule, elecSrc, M04SElectrayRect, e.Pos, e.Rot, e.Activation), false);
                }
                break;
            case "WickedJolt":
                foreach (var a in EwExBaitVisible(viewer, rule, m04sJoltBaits, false, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "WideningNarrowingWitchHunt" when m04sWnHuntAoes.Count != 0:
                var wn = m04sWnHuntAoes[0];
                yield return new(SbExMakeCast(rule, src, wn.Shape, wn.Origin, 0f, wn.Activation), false);
                break;
            case "WideningNarrowingWitchHuntBait":
                foreach (var a in EwExBaitVisible(viewer, rule, m04sWnBaits, true, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "ElectropeEdgeWitchgleam" when m04sEeWitchgleamAoe != null:
                yield return new(m04sEeWitchgleamAoe, false);
                break;
            case "LightningCage" when m04sCagePatternMask != 0:
                for (var b = 0; b < 64; ++b)
                    if ((m04sCagePatternMask & (1UL << b)) != 0)
                        yield return new(SbExMakeCast(rule, src, M04SCellRect, M04SCellCenter(b), 0f, m04sCageActivation), false);
                foreach (var cell in M04SCageSafeCells(vSlot))
                    yield return new(SbExMakeCast(rule, src, M04SCellRect, M04SCellCenter(cell), 0f, m04sCageActivation), false, Risky: false, SafeColor: true);
                break;
            case "LightningCageWitchgleam":
                foreach (var a in EwExBaitVisible(viewer, rule, m04sCageBaits, false, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "StampedingThunder" when m04sStampedingAoe != null:
                yield return new(m04sStampedingAoe, false);
                break;
            case "ElectronStream":
                if (m04sPosCaster?.Cast is { } posSpell)
                {
                    var isPos = vSlot is >= 0 and < 64 && (m04sPositronMask & (1UL << vSlot)) != 0;
                    yield return new(SbExMakeCast(rule, m04sPosCaster, M04SStreamRect, m04sPosCaster.Actor.Position, posSpell.Rotation ?? 0f, DtSavCastFinish(m04sPosCaster)), false, Risky: isPos, SafeColor: !isPos);
                }
                if (m04sNegCaster?.Cast is { } negSpell)
                {
                    var isNeg = vSlot is >= 0 and < 64 && (m04sNegatronMask & (1UL << vSlot)) != 0;
                    yield return new(SbExMakeCast(rule, m04sNegCaster, M04SStreamRect, m04sNegCaster.Actor.Position, negSpell.Rotation ?? 0f, DtSavCastFinish(m04sNegCaster)), false, Risky: isNeg, SafeColor: !isNeg);
                }
                break;
            case "ElectronStreamCurrent":
                var vCur = vSlot is >= 0 and < M04SPartyLimit ? m04sCurrentStatus[vSlot] : 0u;
                foreach (var (st, s, t) in M04SCurrentEntries(viewer))
                {
                    if (st is 4002u or 4003u && t != null)
                    {
                        var rot = DtSavAngleFromDir(t.Actor.Position.X - s.Actor.Position.X, t.Actor.Position.Z - s.Actor.Position.Z);
                        var risky = st != 4002u || vCur != 4002u;
                        yield return new(SbExMakeCast(rule, s, M04SCurrentCone, s.Actor.Position, rot, m04sCurrentActivation), false, Risky: risky);
                    }
                    else if (st == 4004u)
                        yield return new(SbExMakeCast(rule, s, M04SCurrentCircle, s.Actor.Position, 0f, m04sCurrentActivation), false);
                    else if (st == 4005u)
                        yield return new(SbExMakeCast(rule, s, M04SCurrentDonut, s.Actor.Position, 0f, m04sCurrentActivation), false);
                }
                break;
            case "FulminousField" when m04sFulminousActive:
                for (var i = 0; i < 8; ++i)
                    yield return new(SbExMakeCast(rule, src, M04SFulminousCone, m04sFulminousPos, m04sFulminousDir + i * (45f * MathConstants.DegToRad), m04sFulminousAct), false);
                break;
            case "ForkedFissures" when m04sFissuresSource != null:
                var sPos = m04sFissuresSource.Actor.Position;
                var vRole = vSlot is >= 0 and < M04SPartyLimit ? m04sFissuresRoles[vSlot] : 0;
                foreach (var (slot, p) in SbExLivingParty())
                    if (slot is >= 0 and < M04SPartyLimit && m04sFissuresRoles[slot] == 2)
                    {
                        var rot = DtSavAngleFromDir(p.Actor.Position.X - sPos.X, p.Actor.Position.Z - sPos.Z);
                        yield return new(SbExMakeCast(rule, m04sFissuresSource, M04SFissuresRect, sPos, rot, default), false, Risky: vRole == 0, SafeColor: vRole != 0);
                    }
                break;
            case "Sabertail":
                for (var i = 0; i < m04sSabertailLines.Count; ++i)
                {
                    var line = m04sSabertailLines[i];
                    var show = Math.Min(line.ExplosionsLeft, line.MaxShown);
                    var pos = line.Next;
                    var time = line.NextExplosion > Now ? line.NextExplosion : Now;
                    for (var k = 1; k < show; ++k)
                    {
                        pos += line.Advance;
                        time = time.AddSeconds(line.TimeToNext);
                        yield return new(SbExMakeCast(rule, src, M04SSabertailCircle, DungeonEncounter.QuantizedDungeonPosition(pos), 0f, time), false);
                    }
                }
                for (var i = 0; i < m04sSabertailLines.Count; ++i)
                {
                    var line = m04sSabertailLines[i];
                    if (line.ExplosionsLeft != 0)
                    {
                        var pos = DungeonEncounter.QuantizedDungeonPosition(line.Next);
                        yield return new(SbExMakeCast(rule, src, M04SSabertailCircle, pos, 0f, line.NextExplosion), true);
                    }
                }
                break;
            case "AetherialConversionTailThrust" when m04sAetherialMech == 1 && m04sAetherialCasts < 2:
                var offX = m04sAetherialCasts == 0 ? m04sAetherialFirstOffsetX : -m04sAetherialFirstOffsetX;
                var origin = DungeonEncounter.QuantizedDungeonPosition(Center + new Vector3(offX, 0f, 0f));
                yield return new(SbExMakeCast(rule, src, M04STailThrustCircle, origin, 0f, default), false);
                break;
            case "TwilightSabbath":
                var twMax = Math.Min(2, m04sTwilightAoes.Count);
                for (var i = 0; i < twMax; ++i)
                {
                    var tw = m04sTwilightAoes[i];
                    yield return new(SbExMakeCast(rule, src, M04STwilightCone, tw.Origin, tw.Rotation, tw.Activation), false);
                }
                break;
            case "MidnightSabbath":
                var mnMax = Math.Min(4, m04sMidnightAoes.Count);
                for (var i = 0; i < mnMax; ++i)
                {
                    var mn = m04sMidnightAoes[i];
                    yield return new(SbExMakeCast(rule, src, mn.Shape, mn.Origin, mn.Rotation, mn.Activation), false);
                }
                break;
            case "FlameSlash" when m04sFlameSlashAoe != null:
                yield return new(m04sFlameSlashAoe, false);
                break;
            case "RainingSwords":
                foreach (var a in DtSavTowerVisible(viewer, rule, m04sRainingTowers))
                    yield return a;
                break;
            case "ChainLightning":
                var clMax = Math.Min(6, m04sChainAoes.Count);
                for (var i = 0; i < clMax; ++i)
                    yield return new(SbExMakeCast(rule, src, M04SChainCircle, m04sChainAoes[i], 0f, default), false);
                break;
            case "SunriseSabbathSoaringSoulpress":
                foreach (var a in DtSavTowerVisible(viewer, rule, m04sSunriseTowers))
                    yield return a;
                break;
            case "SunriseSabbathElectronStream":
                foreach (var (c, _) in m04sSunriseCannons)
                {
                    var t = M04SClosestTo(c);
                    if (t == null) continue;
                    var isForbidden = vSlot >= 0 && vSlot < 64 && (m04sSunriseStreamForbidden & (1UL << vSlot)) != 0;
                    if (!ReferenceEquals(t, viewer) || isForbidden)
                    {
                        var rot = DtSavAngleFromDir(t.Actor.Position.X - c.Actor.Position.X, t.Actor.Position.Z - c.Actor.Position.Z);
                        yield return new(SbExMakeCast(rule, c, M04SSunriseStreamRect, c.Actor.Position, rot, default), false);
                    }
                }
                break;
            case "SwordQuiverBurst":
                for (var i = 0; i < m04sSwordQuiverBursts.Count; ++i)
                    yield return new(m04sSwordQuiverBursts[i], false);
                break;
        }
    }

    private IEnumerable<BozjaHint> M04SHints(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "WickedJolt":
                if (m04sJoltSource != null && m04sJoltSource.Actor.TargetId == m04sJoltPrevTarget && EwExTank(viewer))
                    yield return new(m04sJoltPrevTarget != viewer.Actor.Id ? "Provoke!" : "Pass aggro!", true);
                foreach (var h in EwExBaitHints(viewer, m04sJoltBaits, false, 0UL))
                    yield return h;
                break;
            case "CannonboltKB":
                if (Primary != null && !EwExIsKnockbackImmune(viewer, Now)
                    && M04SKnockbackEnd(viewer.Actor.Position, Primary.Actor.Position, 50f) is var kbEnd
                    && !Arena.Contains(kbEnd, 0f))
                    yield return new("About to be knocked into danger!", true);
                break;
            case "ElectrifyingWitchHuntSpread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m04sEwHuntSpreads)) yield return h;
                break;
            case "ElectrifyingWitchHuntResolve":
                if (m04sEwHuntResolveMech != 0 && vSlot is >= 0 and < 64)
                {
                    var wantBait = (m04sEwHuntForbidBait & (1UL << vSlot)) == 0;
                    var baitNear = m04sEwHuntResolveMech == 1;
                    var bad = ((m04sEwHuntBaitsMask & (1UL << vSlot)) != 0) == !wantBait;
                    yield return new(wantBait == baitNear ? "Go near!" : "Go far!", bad);
                }
                var resolveSpreads = M04SBuildEwResolveSpreads();
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], resolveSpreads)) yield return h;
                break;
            case "WideningNarrowingWitchHuntBait":
                foreach (var h in EwExBaitHints(viewer, m04sWnBaits, true, m04sWnBaitForbidden)) yield return h;
                break;
            case "ElectropeEdgeStar":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m04sEeStacks, m04sEeSpreads)) yield return h;
                break;
            case "LightningCage":
                if (m04sCageNumGleams >= 8 && vSlot is >= 0 and < M04SPartyLimit)
                {
                    var active = m04sCagePatternMask != 0;
                    var safeExists = false;
                    if (active)
                    {
                        foreach (var cell in M04SCageSafeCells(vSlot))
                            if (SbExRectCheck(viewer.Actor.Position, M04SCellCenter(cell), 0f, 1f, 4f, 4f, 4f))
                            {
                                safeExists = true;
                                break;
                            }
                    }
                    yield return new($"Order: {m04sCageOrder[vSlot]}, position: {m04sCageGleams[vSlot] + m04sCageOrder[vSlot] - 1}", active && !safeExists);
                }
                break;
            case "LightningCageWitchgleam":
                foreach (var h in EwExBaitHints(viewer, m04sCageBaits, false, 0UL)) yield return h;
                break;
            case "WickedBolt":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m04sWickedBoltStacks, [])) yield return h;
                break;
            case "ElectronStream" when Primary != null:
                var offZ = viewer.Actor.Position.Z - Primary.Actor.Position.Z;
                var hasCloser = false;
                var hasCloserTank = false;
                foreach (var (_, p) in SbExLivingParty())
                {
                    if (ReferenceEquals(p, viewer)) continue;
                    var off = p.Actor.Position.Z - Primary.Actor.Position.Z;
                    if (off * offZ > 0f && MathF.Abs(off) < MathF.Abs(offZ))
                    {
                        hasCloser = true;
                        if (EwExTank(p)) hasCloserTank = true;
                    }
                }
                if (EwExTank(viewer))
                {
                    if (hasCloser) yield return new("Move closer!", true);
                }
                else
                {
                    if (!hasCloserTank) yield return new("Hide behind tank!", true);
                }
                break;
            case "ElectronStreamCurrent" when vSlot is >= 0 and < M04SPartyLimit && m04sCurrentStatus[vSlot] == 4006u:
                var (cSrc, cTarg) = M04SFindColliderBaitPair(viewer);
                if (cSrc != null && cTarg != null)
                {
                    var rot = DtSavAngleFromDir(cTarg.Actor.Position.X - cSrc.Actor.Position.X, cTarg.Actor.Position.Z - cSrc.Actor.Position.Z);
                    if (!M04SInCone(viewer.Actor.Position, cSrc.Actor.Position, rot, 50f, 12.5f * MathConstants.DegToRad))
                        yield return new("Get hit by the cone!", true);
                }
                break;
            case "ConductionPoint":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m04sConductionSpreads)) yield return h;
                break;
            case "ForkedFissures" when m04sFissuresSource != null && vSlot is >= 0 and < M04SPartyLimit:
                var role = m04sFissuresRoles[vSlot];
                var sPos = m04sFissuresSource.Actor.Position;
                bool M04SWildHit((Vector3 Origin, float Nx, float Nz) aoe, Vector3 pos)
                    => SbExRectCheck(pos, aoe.Origin, aoe.Nx, aoe.Nz, 40f, 0f, 5f);
                bool M04SWildCloser((Vector3 Origin, float Nx, float Nz) aoe, int r1, int r2, float maxDistSq)
                {
                    foreach (var (ps, pa) in SbExLivingParty())
                        if (ps is >= 0 and < M04SPartyLimit && (m04sFissuresRoles[ps] == r1 || m04sFissuresRoles[ps] == r2)
                            && DistanceSquared(pa.Actor.Position, sPos) < maxDistSq && M04SWildHit(aoe, pa.Actor.Position))
                            return true;
                    return false;
                }
                if (role == 2)
                {
                    var inOther = false;
                    foreach (var (slot, p) in SbExLivingParty())
                    {
                        if (slot == vSlot || slot is < 0 or >= M04SPartyLimit || m04sFissuresRoles[slot] != 2) continue;
                        var dx = p.Actor.Position.X - sPos.X;
                        var dz = p.Actor.Position.Z - sPos.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        if (len > 0f && M04SWildHit((sPos, dx / len, dz / len), viewer.Actor.Position)) { inOther = true; break; }
                    }
                    if (inOther) yield return new("GTFO from other charges!", true);
                    else
                    {
                        var dx = viewer.Actor.Position.X - sPos.X;
                        var dz = viewer.Actor.Position.Z - sPos.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        if (len > 0f && !M04SWildCloser((sPos, dx / len, dz / len), 1, 1, DistanceSquared(viewer.Actor.Position, sPos)))
                            yield return new("Hide behind tank!", true);
                    }
                }
                else if (role == 1)
                {
                    var badShare = false;
                    var numShares = 0;
                    var viewerDistSq = DistanceSquared(viewer.Actor.Position, sPos);
                    foreach (var (slot, p) in SbExLivingParty())
                    {
                        if (slot is < 0 or >= M04SPartyLimit || m04sFissuresRoles[slot] != 2) continue;
                        var dx = p.Actor.Position.X - sPos.X;
                        var dz = p.Actor.Position.Z - sPos.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        if (len <= 0f) continue;
                        var aoe = (sPos, dx / len, dz / len);
                        if (!M04SWildHit(aoe, viewer.Actor.Position)) continue;
                        if (++numShares > 1) break;
                        badShare = M04SWildCloser(aoe, 2, 2, viewerDistSq);
                    }
                    if (numShares == 0) yield return new("Stay inside charge!", true);
                    else if (numShares > 1) yield return new("Stay in single charge!", true);
                    else if (badShare) yield return new("Move closer to charge source!", true);
                }
                break;
            case "WickedBlaze":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m04sWickedBlazeStacks, [])) yield return h;
                break;
            case "MustardBomb":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m04sMustardSpreads)) yield return h;
                if (vSlot is >= 0 and < 64)
                {
                    var hasTether = (m04sMustardBombTargets & (1UL << vSlot)) != 0;
                    if (m04sMustardMech == 1)
                    {
                        var want = EwExTank(viewer);
                        if (want != hasTether) yield return new(want ? "Grab tether!" : "Pass tether!", true);
                    }
                    else if (m04sMustardMech == 2)
                    {
                        var want = (m04sMustardForbidden & (1UL << vSlot)) == 0;
                        if (want != hasTether) yield return new(want ? "Grab nisi!" : "Pass nisi!", true);
                    }
                }
                break;
            case "AetherialConversionSwitchOfTides" when m04sAetherialMech == 2 && m04sAetherialCasts < 2:
                var offX = m04sAetherialCasts == 0 ? m04sAetherialFirstOffsetX : -m04sAetherialFirstOffsetX;
                var origin = Center + new Vector3(offX, 0f, 0f);
                if (!EwExIsKnockbackImmune(viewer, Now)
                    && M04SKnockbackEnd(viewer.Actor.Position, origin, 25f) is var swEnd
                    && !Arena.Contains(swEnd, 0f))
                    yield return new("About to be knocked into danger!", true);
                break;
            case "ConcentratedScatteredBurst":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m04sCsbStacks, m04sCsbSpreads)) yield return h;
                break;
            case "RainingSwords":
                foreach (var h in DtSavTowerHints(viewer, m04sRainingTowers)) yield return h;
                break;
            case "SunriseSabbath" when vSlot is >= 0 and < M04SPartyLimit && m04sSunriseBaitOrder[vSlot] != 0:
                yield return new($"Bait order: {m04sSunriseBaitOrder[vSlot]}", false);
                break;
            case "SunriseSabbathSoaringSoulpress":
                foreach (var h in DtSavTowerHints(viewer, m04sSunriseTowers)) yield return h;
                break;
            case "SunriseSabbathElectronStream":
                var sunriseBaits = M04SBuildSunriseBaits();
                foreach (var h in EwExBaitHints(viewer, sunriseBaits, false, m04sSunriseStreamForbidden)) yield return h;
                break;
            case "SwordQuiverLaceration":
                var vSupport = EwExSupport(viewer);
                var vDir = DtSavAngleFromDir(viewer.Actor.Position.X - Center.X, viewer.Actor.Position.Z - Center.Z);
                var matchCount = 0;
                var mismatchCount = 0;
                foreach (var (_, p) in SbExLivingParty())
                {
                    if (ReferenceEquals(p, viewer)) continue;
                    if (M04SInCone(p.Actor.Position, Center, vDir, 40f, 30f * MathConstants.DegToRad))
                    {
                        if (EwExSupport(p) == vSupport) ++matchCount;
                        else ++mismatchCount;
                    }
                }
                if (matchCount != 0 || mismatchCount != 1)
                    yield return new("Spread by roles!", true);
                break;
        }
    }

    private IEnumerable<string> M04SGlobalHints(BozjaRule rule)
    {
        if (rule.Component == "WideningNarrowingWitchHuntBait" && m04sWnBaitMech != 0)
            yield return $"Next bait: {(m04sWnBaitMech == 1 ? "Near" : "Far")}";
        else if (rule.Component == "AetherialConversion" && m04sAetherialMech != 0)
            yield return $"{(m04sAetherialMech == 1 ? "AOE" : "Knockback")} {(m04sAetherialFirstOffsetX < 0f ? "L->R" : "R->L")}";
    }

    private IEnumerable<BozjaZone> M04SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "Electray":
                for (var i = 0; i < m04sElectrays.Count; ++i)
                {
                    var e = m04sElectrays[i];
                    yield return new($"m04s/elec/{e.ActorId}", rule.Component, e.Activation, M04SElectrayRect, e.Pos, e.Rot);
                }
                break;
            case "WickedJolt":
                foreach (var z in EwExBaitNavigation(viewer, rule, m04sJoltBaits, false)) yield return z;
                break;
            case "ElectrifyingWitchHuntSpread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m04sEwHuntSpreads)) yield return z;
                break;
            case "ElectrifyingWitchHuntResolve":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], M04SBuildEwResolveSpreads())) yield return z;
                break;
            case "WideningNarrowingWitchHunt" when m04sWnHuntAoes.Count != 0:
                var wn = m04sWnHuntAoes[0];
                yield return new("m04s/wn", rule.Component, wn.Activation, wn.Shape, wn.Origin, 0f);
                break;
            case "WideningNarrowingWitchHuntBait":
                foreach (var z in EwExBaitNavigation(viewer, rule, m04sWnBaits, true)) yield return z;
                break;
            case "ElectropeEdgeWitchgleam" when m04sEeWitchgleamAoe != null:
                yield return new("m04s/eew", rule.Component, m04sEeWitchgleamAoe.Activation, m04sEeWitchgleamAoe.Shape, m04sEeWitchgleamAoe.Origin, m04sEeWitchgleamAoe.Rotation);
                break;
            case "ElectropeEdgeStar":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m04sEeStacks, m04sEeSpreads)) yield return z;
                break;
            case "LightningCage" when m04sCagePatternMask != 0:
                for (var b = 0; b < 64; ++b)
                    if ((m04sCagePatternMask & (1UL << b)) != 0)
                        yield return new($"m04s/cage/{b}", rule.Component, m04sCageActivation, M04SCellRect, M04SCellCenter(b), 0f);
                break;
            case "LightningCageWitchgleam":
                foreach (var z in EwExBaitNavigation(viewer, rule, m04sCageBaits, false)) yield return z;
                break;
            case "WickedBolt":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m04sWickedBoltStacks, [])) yield return z;
                break;
            case "StampedingThunder" when m04sStampedingAoe != null:
                yield return new("m04s/stamp", rule.Component, m04sStampedingAoe.Activation, m04sStampedingAoe.Shape, m04sStampedingAoe.Origin, m04sStampedingAoe.Rotation);
                break;
            case "ElectronStream":
                if (m04sPosCaster?.Cast is { } posSpell && vSlot is >= 0 and < 64 && (m04sPositronMask & (1UL << vSlot)) != 0)
                    yield return new("m04s/pos", rule.Component, DtSavCastFinish(m04sPosCaster), M04SStreamRect, m04sPosCaster.Actor.Position, posSpell.Rotation ?? 0f);
                if (m04sNegCaster?.Cast is { } negSpell && vSlot is >= 0 and < 64 && (m04sNegatronMask & (1UL << vSlot)) != 0)
                    yield return new("m04s/neg", rule.Component, DtSavCastFinish(m04sNegCaster), M04SStreamRect, m04sNegCaster.Actor.Position, negSpell.Rotation ?? 0f);
                break;
            case "ElectronStreamCurrent":
                var vCur = vSlot is >= 0 and < M04SPartyLimit ? m04sCurrentStatus[vSlot] : 0u;
                var ci = 0;
                foreach (var (st, s, t) in M04SCurrentEntries(viewer))
                {
                    if (st is 4002u or 4003u && t != null && !(st == 4002u && vCur == 4002u))
                    {
                        var rot = DtSavAngleFromDir(t.Actor.Position.X - s.Actor.Position.X, t.Actor.Position.Z - s.Actor.Position.Z);
                        yield return new($"m04s/cur/{ci++}", rule.Component, m04sCurrentActivation, M04SCurrentCone, s.Actor.Position, rot);
                    }
                    else if (st == 4004u)
                        yield return new($"m04s/cur/{ci++}", rule.Component, m04sCurrentActivation, M04SCurrentCircle, s.Actor.Position, 0f);
                    else if (st == 4005u)
                        yield return new($"m04s/cur/{ci++}", rule.Component, m04sCurrentActivation, M04SCurrentDonut, s.Actor.Position, 0f);
                }
                break;
            case "FulminousField" when m04sFulminousActive:
                for (var i = 0; i < 8; ++i)
                    yield return new($"m04s/fulm/{i}", rule.Component, m04sFulminousAct, M04SFulminousCone, m04sFulminousPos, m04sFulminousDir + i * (45f * MathConstants.DegToRad));
                break;
            case "ConductionPoint":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m04sConductionSpreads)) yield return z;
                break;
            case "ForkedFissures" when m04sFissuresSource != null && vSlot is >= 0 and < M04SPartyLimit && m04sFissuresRoles[vSlot] is 1 or 2:
                var fsPos = m04sFissuresSource.Actor.Position;
                var invTemplates = new List<ISbExDistanceTemplate>();
                if (m04sFissuresRoles[vSlot] == 1)
                {
                    foreach (var (slot, p) in SbExLivingParty())
                        if (slot is >= 0 and < M04SPartyLimit && m04sFissuresRoles[slot] == 2)
                        {
                            var dx = p.Actor.Position.X - fsPos.X;
                            var dz = p.Actor.Position.Z - fsPos.Z;
                            var len = MathF.Sqrt(dx * dx + dz * dz);
                            if (len > 0f)
                                invTemplates.Add(new EwExInvertedRectSdfTemplate(fsPos, dx / len, dz / len, 40f, 0f, 5f));
                        }
                }
                else
                {
                    var closest = SbExLivingParty()
                        .Where(x => x.Slot is >= 0 and < M04SPartyLimit && m04sFissuresRoles[x.Slot] == 1)
                        .OrderBy(x => DistanceSquared(x.Actor.Actor.Position, viewer.Actor.Position))
                        .FirstOrDefault().Actor;
                    if (closest != null)
                    {
                        var dx = closest.Actor.Position.X - fsPos.X;
                        var dz = closest.Actor.Position.Z - fsPos.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        if (len > 0f)
                            invTemplates.Add(new EwExInvertedRectSdfTemplate(fsPos, dx / len, dz / len, 40f, 0f, 2.5f));
                    }
                }
                if (invTemplates.Count != 0)
                    yield return new("m04s/fissures", rule.Component, default, new EwExOutsideOfUnionSdfTemplate([.. invTemplates]), fsPos, 0f);
                break;
            case "Sabertail":
                var sIdx = 0;
                for (var i = 0; i < m04sSabertailLines.Count; ++i)
                {
                    var line = m04sSabertailLines[i];
                    var show = Math.Min(line.ExplosionsLeft, line.MaxShown);
                    var pos = line.Next;
                    var time = line.NextExplosion > Now ? line.NextExplosion : Now;
                    for (var k = 1; k < show; ++k)
                    {
                        pos += line.Advance;
                        time = time.AddSeconds(line.TimeToNext);
                        yield return new($"m04s/sab/f/{sIdx++}", rule.Component, time, M04SSabertailCircle, DungeonEncounter.QuantizedDungeonPosition(pos), 0f);
                    }
                }
                for (var i = 0; i < m04sSabertailLines.Count; ++i)
                {
                    var line = m04sSabertailLines[i];
                    if (line.ExplosionsLeft != 0)
                        yield return new($"m04s/sab/i/{i}", rule.Component, line.NextExplosion, M04SSabertailCircle, DungeonEncounter.QuantizedDungeonPosition(line.Next), 0f);
                }
                break;
            case "WickedBlaze":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m04sWickedBlazeStacks, [])) yield return z;
                break;
            case "MustardBomb":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m04sMustardSpreads)) yield return z;
                break;
            case "AetherialConversionTailThrust" when m04sAetherialMech == 1 && m04sAetherialCasts < 2:
                var offX = m04sAetherialCasts == 0 ? m04sAetherialFirstOffsetX : -m04sAetherialFirstOffsetX;
                yield return new("m04s/tail", rule.Component, default, M04STailThrustCircle, DungeonEncounter.QuantizedDungeonPosition(Center + new Vector3(offX, 0f, 0f)), 0f);
                break;
            case "TwilightSabbath":
                var twMax = Math.Min(2, m04sTwilightAoes.Count);
                for (var i = 0; i < twMax; ++i)
                    yield return new($"m04s/tw/{i}", rule.Component, m04sTwilightAoes[i].Activation, M04STwilightCone, m04sTwilightAoes[i].Origin, m04sTwilightAoes[i].Rotation);
                break;
            case "MidnightSabbath":
                var mnMax = Math.Min(4, m04sMidnightAoes.Count);
                for (var i = 0; i < mnMax; ++i)
                    yield return new($"m04s/mn/{i}", rule.Component, m04sMidnightAoes[i].Activation, m04sMidnightAoes[i].Shape, m04sMidnightAoes[i].Origin, m04sMidnightAoes[i].Rotation);
                break;
            case "ConcentratedScatteredBurst":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m04sCsbStacks, m04sCsbSpreads)) yield return z;
                break;
            case "FlameSlash" when m04sFlameSlashAoe != null:
                yield return new("m04s/flame", rule.Component, m04sFlameSlashAoe.Activation, m04sFlameSlashAoe.Shape, m04sFlameSlashAoe.Origin, m04sFlameSlashAoe.Rotation);
                break;
            case "RainingSwords":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m04sRainingTowers, "m04s/rain")) yield return z;
                break;
            case "ChainLightning":
                var clMax = Math.Min(6, m04sChainAoes.Count);
                for (var i = 0; i < clMax; ++i)
                    yield return new($"m04s/chain/{i}", rule.Component, default, M04SChainCircle, m04sChainAoes[i], 0f);
                break;
            case "SunriseSabbathSoaringSoulpress":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m04sSunriseTowers, "m04s/sr")) yield return z;
                break;
            case "SunriseSabbathElectronStream":
                foreach (var z in EwExBaitNavigation(viewer, rule, M04SBuildSunriseBaits(), false)) yield return z;
                break;
            case "SwordQuiverBurst":
                for (var i = 0; i < m04sSwordQuiverBursts.Count; ++i)
                    yield return new($"m04s/sq/{i}", rule.Component, m04sSwordQuiverBursts[i].Activation, m04sSwordQuiverBursts[i].Shape, m04sSwordQuiverBursts[i].Origin, m04sSwordQuiverBursts[i].Rotation);
                break;
        }
    }

    private IEnumerable<BozjaDamage> M04SDamage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "WickedJolt":
                foreach (var d in EwExBaitDamage(m04sJoltBaits, false, "Tankbuster")) yield return d;
                break;
            case "ElectrifyingWitchHuntSpread":
                foreach (var d in EwExUniformStackSpreadDamage([], m04sEwHuntSpreads)) yield return d;
                break;
            case "ElectrifyingWitchHuntResolve":
                foreach (var d in EwExUniformStackSpreadDamage([], M04SBuildEwResolveSpreads())) yield return d;
                break;
            case "ElectropeEdgeStar":
                foreach (var d in EwExUniformStackSpreadDamage(m04sEeStacks, m04sEeSpreads)) yield return d;
                break;
            case "WickedBolt":
                foreach (var d in EwExUniformStackSpreadDamage(m04sWickedBoltStacks, [])) yield return d;
                break;
            case "ConductionPoint":
                foreach (var d in EwExUniformStackSpreadDamage([], m04sConductionSpreads)) yield return d;
                break;
            case "ForkedFissures" when m04sFissuresSource != null:
                var dFsPos = m04sFissuresSource.Actor.Position;
                foreach (var (slot, p) in SbExLivingParty())
                    if (slot is >= 0 and < M04SPartyLimit && m04sFissuresRoles[slot] == 2)
                    {
                        var dx = p.Actor.Position.X - dFsPos.X;
                        var dz = p.Actor.Position.Z - dFsPos.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        if (len <= 0f) continue;
                        var nx = dx / len;
                        var nz = dz / len;
                        ulong mask = 0;
                        foreach (var (pi, pa) in SbExLivingParty())
                            if (pi is >= 0 and < 64 && SbExRectCheck(pa.Actor.Position, dFsPos, nx, nz, 40f, 0f, 5f))
                                mask |= 1UL << pi;
                        yield return new(mask, default, "Raidwide");
                    }
                break;
            case "WickedBlaze":
                foreach (var d in EwExUniformStackSpreadDamage(m04sWickedBlazeStacks, [])) yield return d;
                break;
            case "MustardBomb":
                foreach (var d in EwExUniformStackSpreadDamage([], m04sMustardSpreads)) yield return d;
                break;
            case "ConcentratedScatteredBurst":
                foreach (var d in EwExUniformStackSpreadDamage(m04sCsbStacks, m04sCsbSpreads)) yield return d;
                break;
            case "RainingSwords":
                foreach (var d in DtSavTowerDamage(m04sRainingTowers)) yield return d;
                break;
            case "SunriseSabbathSoaringSoulpress":
                foreach (var d in DtSavTowerDamage(m04sSunriseTowers)) yield return d;
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> M04SMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "CannonboltKB" && Primary != null && !EwExIsKnockbackImmune(viewer, Now))
        {
            var from = viewer.Actor.Position;
            var to = M04SKnockbackEnd(from, Primary.Actor.Position, 50f);
            if (!AlmostEqual(from, to)) yield return (from, to);
        }
        else if (rule.Component == "AetherialConversionSwitchOfTides" && m04sAetherialMech == 2 && m04sAetherialCasts < 2 && !EwExIsKnockbackImmune(viewer, Now))
        {
            var offX = m04sAetherialCasts == 0 ? m04sAetherialFirstOffsetX : -m04sAetherialFirstOffsetX;
            var from = viewer.Actor.Position;
            var to = M04SKnockbackEnd(from, Center + new Vector3(offX, 0f, 0f), 25f);
            if (!AlmostEqual(from, to)) yield return (from, to);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M04SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "WickedJolt":
                foreach (var o in EwExBaitOutlines(viewer, rule, m04sJoltBaits, false)) yield return o;
                break;
            case "ElectrifyingWitchHuntSpread":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m04sEwHuntSpreads)) yield return o;
                break;
            case "ElectrifyingWitchHuntResolve":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], M04SBuildEwResolveSpreads())) yield return o;
                break;
            case "WideningNarrowingWitchHuntBait":
                foreach (var o in EwExBaitOutlines(viewer, rule, m04sWnBaits, true)) yield return o;
                break;
            case "ElectropeEdgeStar":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m04sEeStacks, m04sEeSpreads)) yield return o;
                break;
            case "LightningCageWitchgleam":
                foreach (var o in EwExBaitOutlines(viewer, rule, m04sCageBaits, false)) yield return o;
                break;
            case "WickedBolt":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m04sWickedBoltStacks, [])) yield return o;
                break;
            case "ElectronStreamCurrent" when vSlot is >= 0 and < M04SPartyLimit:
                switch (m04sCurrentStatus[vSlot])
                {
                    case 4002u:
                    case 4003u:
                        var party = SbExLivingParty().ToArray();
                        var targ = M04SFindCurrentBaitTarget(party, viewer, m04sCurrentStatus[vSlot] == 4002u);
                        if (targ != null)
                        {
                            var rot = DtSavAngleFromDir(targ.Actor.Position.X - viewer.Actor.Position.X, targ.Actor.Position.Z - viewer.Actor.Position.Z);
                            yield return (SbExMakeCast(rule, viewer, M04SCurrentCone, viewer.Actor.Position, rot, m04sCurrentActivation), false);
                        }
                        break;
                    case 4004u:
                        yield return (SbExMakeCast(rule, viewer, M04SCurrentCircle, viewer.Actor.Position, 0f, m04sCurrentActivation), false);
                        break;
                    case 4005u:
                        yield return (SbExMakeCast(rule, viewer, M04SCurrentDonut, viewer.Actor.Position, 0f, m04sCurrentActivation), false);
                        break;
                    case 4006u:
                        var (cSrc, cTarg) = M04SFindColliderBaitPair(viewer);
                        if (cSrc != null && cTarg != null)
                        {
                            var rot = DtSavAngleFromDir(cTarg.Actor.Position.X - cSrc.Actor.Position.X, cTarg.Actor.Position.Z - cSrc.Actor.Position.Z);
                            yield return (SbExMakeCast(rule, cSrc, M04SCurrentCone, cSrc.Actor.Position, rot, m04sCurrentActivation), true);
                        }
                        break;
                }
                foreach (var sp in M04SCurrentSafeSpots(vSlot, viewer))
                    yield return (SbExMakeCast(rule, viewer, new CircleTemplate(1f), sp, 0f, m04sCurrentActivation), true);
                break;
            case "ConductionPoint":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m04sConductionSpreads)) yield return o;
                break;
            case "WickedBlaze":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m04sWickedBlazeStacks, [])) yield return o;
                break;
            case "MustardBomb":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m04sMustardSpreads)) yield return o;
                break;
            case "ConcentratedScatteredBurst":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m04sCsbStacks, m04sCsbSpreads)) yield return o;
                break;
            case "RainingSwords":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m04sRainingTowers)) yield return o;
                break;
            case "SunriseSabbathSoaringSoulpress":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m04sSunriseTowers)) yield return o;
                break;
            case "SunriseSabbathElectronStream":
                foreach (var o in EwExBaitOutlines(viewer, rule, M04SBuildSunriseBaits(), false)) yield return o;
                var isForbidden = vSlot >= 0 && vSlot < 64 && (m04sSunriseStreamForbidden & (1UL << vSlot)) != 0;
                if (!isForbidden && DtSavHas("SunriseSabbath") && vSlot is >= 0 and < 64)
                {
                    var viewerPositron = (m04sSunrisePositron & (1UL << vSlot)) != 0;
                    foreach (var (c, positron) in m04sSunriseCannons)
                        if (positron == viewerPositron)
                            yield return (SbExMakeCast(rule, c, new CircleTemplate(1f), c.Actor.Position, 0f, default), true);
                }
                break;
            case "SwordQuiverLaceration":
                var vDir = DtSavAngleFromDir(viewer.Actor.Position.X - Center.X, viewer.Actor.Position.Z - Center.Z);
                yield return (SbExMakeCast(rule, viewer, M04SSwordLacerationCone, Center, vDir, default), false);
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> M04SForegroundLines(BozjaRule rule)
    {
        if (rule.Component == "MustardBomb" && m04sMustardMech == 1 && m04sMustardTetherTarget != null)
            foreach (var (slot, p) in SbExLivingParty())
                if (slot is >= 0 and < 64 && (m04sMustardBombTargets & (1UL << slot)) != 0)
                    yield return (m04sMustardTetherTarget.Actor.Position, p.Actor.Position, false);
    }

    private IEnumerable<(Vector3 Position, float Rotation, bool Safe, bool IsObject)> M04SForegroundObjects(BozjaRule rule)
    {
        if (rule.Component == "SunriseSabbathElectronStream")
            foreach (var (c, _) in m04sSunriseCannons)
                yield return (c.Actor.Position, c.Actor.Rotation, false, true);
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M04SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ElectrifyingWitchHuntSpread":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m04sEwHuntSpreads)) yield return p;
                break;
            case "ElectrifyingWitchHuntResolve":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], M04SBuildEwResolveSpreads())) yield return p;
                break;
            case "ElectropeEdgeStar":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m04sEeStacks, m04sEeSpreads)) yield return p;
                break;
            case "WickedBolt":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m04sWickedBoltStacks, [])) yield return p;
                break;
            case "ConductionPoint":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m04sConductionSpreads)) yield return p;
                break;
            case "WickedBlaze":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m04sWickedBlazeStacks, [])) yield return p;
                break;
            case "MustardBomb":
                if (m04sMustardMech == 2)
                {
                    foreach (var (slot, p) in SbExLivingParty())
                        if (!ReferenceEquals(p, viewer) && slot is >= 0 and < 64)
                            yield return (p, (m04sMustardBombTargets & (1UL << slot)) != 0 || (m04sMustardForbidden & (1UL << slot)) == 0, null);
                }
                else
                {
                    foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m04sMustardSpreads)) yield return p;
                }
                break;
            case "ConcentratedScatteredBurst":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m04sCsbStacks, m04sCsbSpreads)) yield return p;
                break;
        }
    }

    private List<EwExSpreadEntry> M04SBuildEwResolveSpreads()
    {
        var list = new List<EwExSpreadEntry>();
        foreach (var (slot, p) in SbExLivingParty())
        {
            if (slot is < 0 or >= 64) continue;
            var bit = 1UL << slot;
            if ((m04sEwHuntForbidBait & bit) != 0) list.Add(new(p, 5f, m04sEwHuntResolveAct));
            if ((m04sEwHuntBaitsMask & bit) != 0) list.Add(new(p, 6f, m04sEwHuntResolveAct));
        }
        return list;
    }

    private List<EwExBait> M04SBuildSunriseBaits()
    {
        var list = new List<EwExBait>();
        foreach (var (c, _) in m04sSunriseCannons)
        {
            var t = M04SClosestTo(c);
            if (t != null) list.Add(new(c, t, M04SSunriseStreamRect, default));
        }
        return list;
    }
}
