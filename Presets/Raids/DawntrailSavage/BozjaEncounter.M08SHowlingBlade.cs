using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Spatial.SafeZoneReborn.Solver;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate M08SArenaCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate M08SSharedDivideRect = RayRectangleTemplate.Symmetric(6f, 60f);
    private static readonly GeometryTemplate M08SFangCircle = new CircleTemplate(9f);
    private static readonly GeometryTemplate M08SFangDonut = new DonutTemplate(8f, 20f);
    private static readonly GeometryTemplate M08SFangCross = new DungeonCrossTemplate(15f, 3f);
    private static readonly GeometryTemplate M08SFangBaitCone15 = new FanTemplate(40f, 30f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M08SFangBaitCone30 = new FanTemplate(40f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M08SReignCircle6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate M08SReignCircleBig = new CircleTemplate(14f);
    private static readonly GeometryTemplate M08SReignCone = new FanTemplate(40f, 120f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M08SReignRect = RayRectangleTemplate.Symmetric(10f, 28f);
    private static readonly GeometryTemplate M08SBreathRect = RayRectangleTemplate.Symmetric(8f, 40f);
    private static readonly GeometryTemplate M08SStalkingRect = RayRectangleTemplate.Symmetric(6f, 40f);
    private static readonly GeometryTemplate M08SAlphaCone = new FanTemplate(40f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M08STowerfallRect = RayRectangleTemplate.Symmetric(10f, 30f);
    private static readonly GeometryTemplate M08SFangedCross = new DungeonCrossTemplate(21f, 3.5f);
    private static readonly GeometryTemplate M08SFangedChargeRect = RayRectangleTemplate.Symmetric(6f, 40f);
    private static readonly GeometryTemplate M08SShadowchaseRect = RayRectangleTemplate.Symmetric(8f, 40f);
    private static readonly GeometryTemplate M08SWealRect = RayRectangleTemplate.Symmetric(6f, 40f);
    private static readonly GeometryTemplate M08SMoonbeamsRect = RayRectangleTemplate.Symmetric(20f, 40f);
    private static readonly GeometryTemplate M08SUltraviolentRect = RayRectangleTemplate.Symmetric(17f, 40f);
    private static readonly GeometryTemplate M08SGleamingRect = RayRectangleTemplate.Symmetric(8f, 31f);
    private static readonly GeometryTemplate M08STwinbiteCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate M08SHerosCone = new FanTemplate(40f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M08SHerosDonut = new DonutTemplate(15f, 30f);
    private static readonly GeometryTemplate M08SHerosCircle = new CircleTemplate(22f);
    private static readonly GeometryTemplate M08SHarvestCone = new FanTemplate(40f, 210f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M08SGeoCircle = new CircleTemplate(16f);
    private static readonly GeometryTemplate M08SAeroCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate M08STwofoldVoidCircle = new CircleTemplate(9f);
    private static readonly GeometryTemplate M08STwofoldRect = RayRectangleTemplate.Symmetric(16f, 40f);
    private static readonly GeometryTemplate M08SChampCone = new FanTemplate(22f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M08SChampDonut = new DonutTemplate(4f, 13f);
    private static readonly GeometryTemplate M08SChampDonutSector = new PtDonutSectorTemplate(16f, 28f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M08SChampRect = RayRectangleTemplate.Symmetric(12f, 30f);
    private static readonly GeometryTemplate M08STempestOut235 = new CircleTemplate(23.5f);
    private static readonly GeometryTemplate M08STempestRadius6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate M08STempestRadius9 = new CircleTemplate(9f);
    private static readonly GeometryTemplate M08SKbSafeCircle4 = new CircleTemplate(4f);
    private static readonly GeometryTemplate M08SOrbOutlineCircle = new CircleTemplate(1.5f);
    private static readonly GeometryTemplate M08STeleOutlineCircle = new CircleTemplate(1f);
    private static readonly GeometryTemplate M08SReignSafeSpotOutline = new CircleTemplate(0.7f);
    private static readonly GeometryTemplate M08STeleBlockCircle = new CircleTemplate(1.5f);
    private static readonly GeometryTemplate M08SWindsBaitCone = new FanTemplate(4f, 40f * MathConstants.DegToRad);

    internal BozjaActor? m08sBossP2;

    // ArenaChanges & Teleporters
    private int m08sPillarMask;
    private int m08sPillarCount;
    private int m08sEndPlatformMask;
    internal int m08sEndPlatformCount;
    internal bool m08sRepaired => m08sEndPlatformCount == 5;
    private BozjaCast? m08sArenaAoe;
    private uint m08sActiveTeleMask;
    private readonly List<Vector3> m08sActiveTeleporters = [];
    private readonly List<(Vector3 Entrance, Vector3 Exit)> m08sTelePairs = [];
    private ulong m08sTeleBlockedMask;

    // Simple counters
    internal int m08sExtraplanarCasts;
    internal int m08sTitanicCasts;
    internal int m08sHowlingHavocCasts;
    internal int m08sRavenousCasts;
    private readonly DtSavSharedTbState m08sGreatDivide = new();
    internal int m08sGreatDivideCasts;

    // Windfang / Stonefang
    private readonly List<BozjaCast> m08sWindfangAoes = [];
    private bool m08sWindfangDraw;
    internal int m08sWindfangCasts;
    private readonly List<EwExBait> m08sStonefangBaits = [];
    private readonly List<EwExBait> m08sWindfangBaits = [];

    // Wolves' Reign
    private readonly List<BozjaCast> m08sReignCircles = [];
    internal int m08sReignCircleCasts;
    private BozjaCast? m08sReignRectAoe;
    internal int m08sReignRectCasts;
    private BozjaCast? m08sReignConeCircleAoe;
    private Vector3 m08sReignJumpLoc;
    private bool m08sReignIsCone;
    internal int m08sReignConeCircleCasts;
    private readonly List<EwExBait> m08sSovereignBaits = [];
    private readonly List<EwExBait> m08sReignsEndBaits = [];

    // Millennial Decay
    private readonly List<BozjaCast> m08sBreathAoes = [];
    internal int m08sBreathCasts;
    private readonly List<(Vector3 Origin, DateTime Activation)> m08sAeroKbs = [];
    internal int m08sAeroCasts;
    private readonly List<DtSavTower> m08sProwlingTowers = [];
    private ulong m08sProwlingForbidden;
    internal int m08sProwlingCasts;
    private readonly List<EwExSpreadEntry> m08sGustSpreads = [];
    internal int m08sGustFinished;
    private readonly List<(BozjaActor Enemy, BozjaActor Player, DateTime Activation, uint TetherId)> m08sWindsTethers = [];
    private readonly List<(BozjaActor Enemy, DateTime DelayExpiry)> m08sWindsDelay = [];
    private readonly List<EwExBait> m08sWindsBaits = [];
    internal int m08sWindsBaitCasts;
    internal bool m08sTremorsStacksActive => m08sTremorsStacks.Count != 0;
    internal bool m08sHowlingEightActive => m08sHowlingEightTowers.Count != 0;
    internal int m08sTitansCasts;
    private readonly List<EwExStackEntry> m08sTremorsStacks = [];
    internal int m08sTremorsCasts;

    private static Vector3 DtSavRotateXZ(Vector3 v, float rad)
    {
        var (sin, cos) = MathF.SinCos(rad);
        return new(v.X * cos + v.Z * sin, v.Y, v.Z * cos - v.X * sin);
    }

    // Terrestrial Titans / Tactical Pack
    private readonly List<BozjaCast> m08sTowerfallAoes = [];
    internal int m08sTowerfallCasts;
    private readonly List<BozjaCast> m08sFangedCrossAoes = [];
    internal int m08sFangedCrossCasts;
    private ulong m08sAddsWindTether;
    internal ulong m08sAddsWindpack;
    private ulong m08sAddsStonepack;
    private readonly (int Order, BozjaActor? Actor, DateTime Expiration, bool Wind)[] m08sEndDebuffs = new (int, BozjaActor?, DateTime, bool)[8];
    private ulong m08sVulnMask;
    private readonly List<EwExBait> m08sStalkingBaits = [];
    private ulong m08sStalkingTanks;
    internal int m08sStalkingCasts;
    private readonly List<EwExBait> m08sAlphaBaits = [];

    // Terrestrial Rage / Beckon Moonlight
    private readonly List<EwExSpreadEntry> m08sStoneSpreads = [];
    private readonly List<EwExStackEntry> m08sHeavenStacks = [];
    private ulong m08sHeavenForbidden;
    internal int m08sHeavenFinishedSpreads;
    private readonly List<BozjaCast> m08sFangedChargeAoes = [];
    internal int m08sFangedChargeCasts;
    private readonly List<BozjaCast> m08sShadowchaseAoes = [];
    internal int m08sShadowchaseCasts;
    private readonly List<BozjaCast> m08sRoaringAoes = [];
    private bool m08sRoaringDraw;
    internal int m08sRoaringCasts;
    private readonly List<BozjaCast> m08sWealAoes = [];
    private bool m08sWealDraw;
    internal int m08sWealCasts;
    private readonly List<BozjaActor> m08sMoonQueued = [];
    private readonly List<BozjaCast> m08sMoonAoes = [];
    internal int m08sMoonCasts;

    // Phase 2
    private readonly List<EwExBait> m08sQuakeBaits = [];
    internal int m08sQuakeCasts;
    private readonly List<EwExBait> m08sUltraBaits = [];
    private readonly List<BozjaCast> m08sGleamingBeamAoes = [];
    internal int m08sGleamingBeamCasts;
    private readonly List<EwExBait> m08sTwinbiteBaits = [];
    internal int m08sTwinbiteCasts;
    private readonly List<BozjaCast> m08sHerosAoes = [];
    internal int m08sHerosCasts;
    internal int m08sMooncleaver1Casts;
    internal int m08sMooncleaver2Casts;
    internal ulong m08sHarvestBind;
    private BozjaActor? m08sHarvestSpreadTarget;
    private readonly List<EwExBait> m08sHarvestBaits = [];
    private readonly List<EwExBait> m08sGeoBaits = [];
    internal int m08sGeoCasts;
    private readonly List<EwExBait> m08sAeroBaits = [];
    private readonly List<DtSavTower> m08sProwlingP2Towers = [];
    internal int m08sProwlingP2Casts;
    private readonly List<BozjaCast> m08sTwofoldVoids = [];
    private readonly List<(BozjaActor Enemy, BozjaActor Player)> m08sTwofoldTethers = [];
    private DateTime m08sTwofoldRectAct;
    internal int m08sTwofoldRectCasts;
    private readonly List<BozjaCast> m08sChampAoes = [];
    private bool m08sChampCw;
    internal int m08sChampCasts;
    private readonly (BozjaActor? Partner, bool Close)[] m08sLamentPartners = new (BozjaActor?, bool)[8];
    internal bool m08sLamentTethersAssigned;
    private readonly List<DtSavTower> m08sProwlingLastTowers = [];
    internal int m08sProwlingLastCasts;
    private readonly List<DtSavTower> m08sHowlingEightTowers = [];
    internal int m08sHowlingEightCasts;

    private IEnumerable<BozjaActor> M08SDrawAdds() => [];

    internal SolverTeleporter[] M08STeleporters()
    {
        if (!DtSavHas("Teleporters") || m08sTelePairs.Count == 0)
            return [];
        var arr = new SolverTeleporter[m08sTelePairs.Count];
        for (var i = 0; i < m08sTelePairs.Count; ++i)
            arr[i] = new(m08sTelePairs[i].Entrance, m08sTelePairs[i].Exit, 1f, true, 0f);
        return arr;
    }

    internal int? M08STargetPriority(BozjaActor viewer, ReplayActorState actor)
    {
        if (!DtSavHas("Adds") || m08sAddsStonepack == 0)
            return null;
        var vSlot = ViewerSlot(viewer);
        if (vSlot is < 0 or >= 64)
            return null;
        if ((m08sAddsWindpack & (1UL << vSlot)) != 0)
            return actor.Oid == 0x4731u ? 1 : -100;
        if ((m08sAddsStonepack & (1UL << vSlot)) != 0)
            return actor.Oid == 0x472Bu ? 1 : -100;
        return null;
    }

    internal void M08SSetWindfangDraw(bool draw) => m08sWindfangDraw = draw;
    internal void M08SSetRoaringDraw(bool draw) => m08sRoaringDraw = draw;
    internal void M08SSetWealDraw(bool draw) => m08sWealDraw = draw;

    private void ClearM08S(bool phaseTransition = false)
    {
        if (!phaseTransition)
            m08sBossP2 = null;
        m08sPillarMask = 0;
        m08sPillarCount = 0;
        m08sEndPlatformMask = 0;
        m08sEndPlatformCount = 0;
        m08sArenaAoe = null;
        m08sActiveTeleMask = 0;
        m08sActiveTeleporters.Clear();
        m08sTelePairs.Clear();
        m08sTeleBlockedMask = 0;
        m08sExtraplanarCasts = 0;
        m08sTitanicCasts = 0;
        m08sHowlingHavocCasts = 0;
        m08sRavenousCasts = 0;
        m08sGreatDivide.Clear();
        m08sGreatDivideCasts = 0;
        m08sWindfangAoes.Clear();
        m08sWindfangDraw = false;
        m08sWindfangCasts = 0;
        m08sStonefangBaits.Clear();
        m08sWindfangBaits.Clear();
        m08sReignCircles.Clear();
        m08sReignCircleCasts = 0;
        m08sReignRectAoe = null;
        m08sReignRectCasts = 0;
        m08sReignConeCircleAoe = null;
        m08sReignJumpLoc = default;
        m08sReignIsCone = false;
        m08sReignConeCircleCasts = 0;
        m08sSovereignBaits.Clear();
        m08sReignsEndBaits.Clear();
        m08sBreathAoes.Clear();
        m08sBreathCasts = 0;
        m08sAeroKbs.Clear();
        m08sAeroCasts = 0;
        m08sProwlingTowers.Clear();
        m08sProwlingForbidden = 0;
        m08sProwlingCasts = 0;
        m08sGustSpreads.Clear();
        m08sGustFinished = 0;
        m08sWindsTethers.Clear();
        m08sWindsDelay.Clear();
        m08sWindsBaits.Clear();
        m08sWindsBaitCasts = 0;
        m08sTremorsStacks.Clear();
        m08sTremorsCasts = 0;
        m08sTitansCasts = 0;
        m08sTowerfallAoes.Clear();
        m08sTowerfallCasts = 0;
        m08sFangedCrossAoes.Clear();
        m08sFangedCrossCasts = 0;
        m08sAddsWindTether = 0;
        m08sAddsWindpack = 0;
        m08sAddsStonepack = 0;
        Array.Clear(m08sEndDebuffs);
        m08sVulnMask = 0;
        m08sStalkingBaits.Clear();
        m08sStalkingTanks = 0;
        m08sStalkingCasts = 0;
        m08sAlphaBaits.Clear();
        m08sStoneSpreads.Clear();
        m08sHeavenStacks.Clear();
        m08sHeavenForbidden = 0;
        m08sHeavenFinishedSpreads = 0;
        m08sFangedChargeAoes.Clear();
        m08sFangedChargeCasts = 0;
        m08sShadowchaseAoes.Clear();
        m08sShadowchaseCasts = 0;
        m08sRoaringAoes.Clear();
        m08sRoaringDraw = false;
        m08sRoaringCasts = 0;
        m08sWealAoes.Clear();
        m08sWealDraw = false;
        m08sWealCasts = 0;
        m08sMoonQueued.Clear();
        m08sMoonAoes.Clear();
        m08sMoonCasts = 0;
        m08sQuakeBaits.Clear();
        m08sQuakeCasts = 0;
        m08sUltraBaits.Clear();
        m08sGleamingBeamAoes.Clear();
        m08sGleamingBeamCasts = 0;
        m08sTwinbiteBaits.Clear();
        m08sTwinbiteCasts = 0;
        m08sHerosAoes.Clear();
        m08sHerosCasts = 0;
        m08sMooncleaver1Casts = 0;
        m08sMooncleaver2Casts = 0;
        m08sHarvestBind = 0;
        m08sHarvestSpreadTarget = null;
        m08sHarvestBaits.Clear();
        m08sGeoBaits.Clear();
        m08sGeoCasts = 0;
        m08sAeroBaits.Clear();
        m08sProwlingP2Towers.Clear();
        m08sProwlingP2Casts = 0;
        m08sTwofoldVoids.Clear();
        m08sTwofoldTethers.Clear();
        m08sTwofoldRectAct = default;
        m08sTwofoldRectCasts = 0;
        m08sChampAoes.Clear();
        m08sChampCw = false;
        m08sChampCasts = 0;
        Array.Clear(m08sLamentPartners);
        m08sLamentTethersAssigned = false;
        m08sProwlingLastTowers.Clear();
        m08sProwlingLastCasts = 0;
        m08sHowlingEightTowers.Clear();
        m08sHowlingEightCasts = 0;
    }

    private void ClearM08SRule(string name)
    {
        switch (name)
        {
            case "ArenaChanges": m08sArenaAoe = null; break;
            case "Teleporters":
                m08sActiveTeleMask = 0;
                m08sActiveTeleporters.Clear();
                m08sTelePairs.Clear();
                m08sTeleBlockedMask = 0;
                break;
            case "ExtraplanarPursuit": m08sExtraplanarCasts = 0; break;
            case "TitanicPursuit": m08sTitanicCasts = 0; break;
            case "HowlingHavoc": m08sHowlingHavocCasts = 0; break;
            case "RavenousSaber": m08sRavenousCasts = 0; break;
            case "GreatDivide":
                m08sGreatDivide.Clear();
                m08sGreatDivideCasts = 0;
                break;
            case "WindfangStonefang":
                m08sWindfangAoes.Clear();
                m08sWindfangDraw = false;
                m08sWindfangCasts = 0;
                break;
            case "StonefangBait": m08sStonefangBaits.Clear(); break;
            case "WindfangBait": m08sWindfangBaits.Clear(); break;
            case "WolvesReignCircle":
                m08sReignCircles.Clear();
                m08sReignCircleCasts = 0;
                break;
            case "WolvesReignRect":
                m08sReignRectAoe = null;
                m08sReignRectCasts = 0;
                break;
            case "WolvesReignConeCircle":
                m08sReignConeCircleAoe = null;
                m08sReignJumpLoc = default;
                m08sReignIsCone = false;
                m08sReignConeCircleCasts = 0;
                break;
            case "SovereignScar": m08sSovereignBaits.Clear(); break;
            case "ReignsEnd": m08sReignsEndBaits.Clear(); break;
            case "BreathOfDecay":
                m08sBreathAoes.Clear();
                m08sBreathCasts = 0;
                break;
            case "AeroIII":
                m08sAeroKbs.Clear();
                m08sAeroCasts = 0;
                break;
            case "ProwlingGale":
                m08sProwlingTowers.Clear();
                m08sProwlingForbidden = 0;
                m08sProwlingCasts = 0;
                break;
            case "Gust":
                m08sGustSpreads.Clear();
                m08sGustFinished = 0;
                break;
            case "WindsOfDecayTether":
                m08sWindsTethers.Clear();
                m08sWindsDelay.Clear();
                break;
            case "WindsOfDecayBait":
                m08sWindsBaits.Clear();
                m08sWindsBaitCasts = 0;
                break;
            case "TrackingTremors":
                m08sTremorsStacks.Clear();
                m08sTremorsCasts = 0;
                break;
            case "TerrestrialTitans":
                m08sTitansCasts = 0;
                break;
            case "Towerfall":
                m08sTowerfallAoes.Clear();
                m08sTowerfallCasts = 0;
                break;
            case "FangedCrossing":
                m08sFangedCrossAoes.Clear();
                m08sFangedCrossCasts = 0;
                break;
            case "Adds":
                m08sAddsWindTether = 0;
                m08sAddsWindpack = 0;
                m08sAddsStonepack = 0;
                break;
            case "EarthWindborneEnd":
                Array.Clear(m08sEndDebuffs);
                m08sVulnMask = 0;
                break;
            case "StalkingStoneWind":
                m08sStalkingBaits.Clear();
                m08sStalkingTanks = 0;
                m08sStalkingCasts = 0;
                break;
            case "AlphaWindStone": m08sAlphaBaits.Clear(); break;
            case "FangedCharge":
                m08sFangedChargeAoes.Clear();
                m08sFangedChargeCasts = 0;
                break;
            case "HeavensearthSuspendedStone":
                m08sStoneSpreads.Clear();
                m08sHeavenStacks.Clear();
                m08sHeavenForbidden = 0;
                m08sHeavenFinishedSpreads = 0;
                break;
            case "Shadowchase":
                m08sShadowchaseAoes.Clear();
                m08sShadowchaseCasts = 0;
                break;
            case "RoaringWind":
                m08sRoaringAoes.Clear();
                m08sRoaringDraw = false;
                m08sRoaringCasts = 0;
                break;
            case "WealOfStone":
                m08sWealAoes.Clear();
                m08sWealDraw = false;
                m08sWealCasts = 0;
                break;
            case "MoonbeamsBite":
                m08sMoonQueued.Clear();
                m08sMoonAoes.Clear();
                m08sMoonCasts = 0;
                break;
            case "QuakeIII":
                m08sQuakeBaits.Clear();
                m08sQuakeCasts = 0;
                break;
            case "UltraviolentRay": m08sUltraBaits.Clear(); break;
            case "GleamingBeam":
                m08sGleamingBeamAoes.Clear();
                m08sGleamingBeamCasts = 0;
                break;
            case "Twinbite":
                m08sTwinbiteBaits.Clear();
                m08sTwinbiteCasts = 0;
                break;
            case "HerosBlow":
                m08sHerosAoes.Clear();
                m08sHerosCasts = 0;
                break;
            case "Mooncleaver1": m08sMooncleaver1Casts = 0; break;
            case "Mooncleaver2": m08sMooncleaver2Casts = 0; break;
            case "HuntersHarvestBait":
                m08sHarvestBind = 0;
                m08sHarvestSpreadTarget = null;
                m08sHarvestBaits.Clear();
                break;
            case "GeotemporalBlast":
                m08sGeoBaits.Clear();
                m08sGeoCasts = 0;
                break;
            case "AerotemporalBlast": m08sAeroBaits.Clear(); break;
            case "ProwlingGaleP2":
                m08sProwlingP2Towers.Clear();
                m08sProwlingP2Casts = 0;
                break;
            case "TwofoldTempestVoidzone": m08sTwofoldVoids.Clear(); break;
            case "TwofoldTempestTetherAOE":
                m08sTwofoldTethers.Clear();
                m08sVulnMask = 0;
                break;
            case "TwofoldTempestTetherVoidzone": m08sTwofoldTethers.Clear(); break;
            case "TwofoldTempestRect":
                m08sTwofoldRectAct = default;
                m08sTwofoldRectCasts = 0;
                m08sVulnMask = 0;
                break;
            case "ChampionsCircuit":
                m08sChampAoes.Clear();
                m08sChampCw = false;
                m08sChampCasts = 0;
                break;
            case "LamentOfTheCloseDistant":
                Array.Clear(m08sLamentPartners);
                m08sLamentTethersAssigned = false;
                break;
            case "ProwlingGaleLast":
                m08sProwlingLastTowers.Clear();
                m08sProwlingLastCasts = 0;
                break;
            case "HowlingEight":
                m08sHowlingEightTowers.Clear();
                m08sHowlingEightCasts = 0;
                break;
        }
    }

    private void ReplayM08SRule(BozjaRule rule)
    {
        if (rule.Component == "TwofoldTempestVoidzone")
        {
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x1EBD8Fu)
                    m08sTwofoldVoids.Add(SbExMakeCast(rule, a, M08STwofoldVoidCircle, DungeonEncounter.QuantizedDungeonPosition(a.Actor.Position), 0f, default));
        }
        else if (rule.Component == "LamentOfTheCloseDistant")
        {
            foreach (var a in Actors.Values)
                if (a.ObservedTether.Id is 317u or 318u && a.ObservedTether.Target != 0)
                    M08STether(a, a.ObservedTether, false, rule);
        }
    }

    private static int M08SFindPlatformIndex(Vector3 pos)
    {
        for (var i = 0; i < 5; ++i)
            if (SbExInCircle(pos, DawntrailSavageCatalog.M08SEndPlatformCenters[i], 8f))
                return i;
        return -1;
    }

    private void UpdateM08S()
    {
        if (DawntrailSavagePhase == 1)
            m08sBossP2 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x472Eu);

        for (var i = m08sWindsDelay.Count - 1; i >= 0; --i)
            if (Now > m08sWindsDelay[i].DelayExpiry)
                m08sWindsDelay.RemoveAt(i);

        if (DtSavHas("MoonbeamsBite") && m08sMoonQueued.Count != 0 && DtSavRule("MoonbeamsBite") is { } moonRule)
        {
            for (var i = m08sMoonQueued.Count - 1; i >= 0; --i)
            {
                var c = m08sMoonQueued[i];
                if (c.PrevPosition == c.Actor.Position)
                {
                    var rot = c.Actor.Rotation;
                    var sign = c.Actor.ModelState == 7 ? 1f : -1f;
                    var (sin, cos) = MathF.SinCos(rot + 90f * MathConstants.DegToRad);
                    var origin = DungeonEncounter.QuantizedDungeonPosition(c.Actor.Position + new Vector3(sign * 10f * sin, 0f, sign * 10f * cos));
                    m08sMoonAoes.Add(SbExMakeCast(moonRule, c, M08SMoonbeamsRect, origin, rot, Now.AddSeconds(11.1d + m08sMoonAoes.Count)));
                    m08sMoonQueued.RemoveAt(i);
                }
            }
        }

        if (DtSavHas("SovereignScar"))
            for (var i = 0; i < m08sSovereignBaits.Count; ++i)
            {
                var b = m08sSovereignBaits[i];
                var o = EwExBaitOrigin(b, false);
                m08sSovereignBaits[i] = b with { CustomRotation = DtSavAngleFromDir(b.Target.Actor.Position.X - o.X, b.Target.Actor.Position.Z - o.Z) };
            }

        if (DtSavHas("ReignsEnd"))
            for (var i = 0; i < m08sReignsEndBaits.Count; ++i)
            {
                var b = m08sReignsEndBaits[i];
                var o = EwExBaitOrigin(b, false);
                m08sReignsEndBaits[i] = b with { CustomRotation = DtSavAngleFromDir(b.Target.Actor.Position.X - o.X, b.Target.Actor.Position.Z - o.Z) };
            }

        if (DtSavHas("QuakeIII"))
        {
            for (var i = 0; i < m08sQuakeBaits.Count; ++i)
            {
                var j = M08SFindPlatformIndex(m08sQuakeBaits[i].Target.Actor.Position);
                if (j >= 0)
                {
                    var b = m08sQuakeBaits[i];
                    m08sQuakeBaits[i] = b with { Offset = DawntrailSavageCatalog.M08SEndPlatformCenters[j] - b.Source.Actor.Position };
                }
            }
        }

        if (DtSavHas("Twinbite"))
        {
            for (var i = 0; i < m08sTwinbiteBaits.Count; ++i)
            {
                var j = M08SFindPlatformIndex(m08sTwinbiteBaits[i].Target.Actor.Position);
                if (j >= 0)
                {
                    var b = m08sTwinbiteBaits[i];
                    m08sTwinbiteBaits[i] = b with { Offset = DawntrailSavageCatalog.M08SEndPlatformCenters[j] - b.Source.Actor.Position };
                }
            }
        }

        if (DtSavHas("UltraviolentRay"))
        {
            for (var i = 0; i < m08sUltraBaits.Count; ++i)
            {
                var j = M08SFindPlatformIndex(m08sUltraBaits[i].Target.Actor.Position);
                if (j >= 0)
                    m08sUltraBaits[i] = m08sUltraBaits[i] with { CustomRotation = DawntrailSavageCatalog.M08SEndPlatformAnglesDeg[j] * MathConstants.DegToRad };
            }
        }

        if (DtSavHas("HuntersHarvestBait") && m08sHarvestBaits.Count != 0)
        {
            var j = M08SFindPlatformIndex(m08sHarvestBaits[0].Target.Actor.Position);
            if (j >= 0)
                m08sHarvestBaits[0] = m08sHarvestBaits[0] with { CustomRotation = DawntrailSavageCatalog.M08SEndPlatformAnglesDeg[j] * MathConstants.DegToRad };
        }
    }

    private void M08SActorCreated(BozjaActor actor)
    {
        if (DtSavHas("TwofoldTempestVoidzone") && actor.Actor.Oid == 0x1EBD8Fu && DtSavRule("TwofoldTempestVoidzone") is { } r)
            m08sTwofoldVoids.Add(SbExMakeCast(r, actor, M08STwofoldVoidCircle, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), 0f, default));
    }

    private void M08SEState(ushort state)
    {
        if (DtSavHas("TwofoldTempestVoidzone") && m08sTwofoldVoids.Count != 0 && state == 0x004)
            m08sTwofoldVoids.RemoveAt(0);
    }

    private void M08SModelState(BozjaActor actor, byte modelState)
    {
        if (DtSavHas("MoonbeamsBite") && actor.Actor.Oid == 0x4729u && modelState is 6 or 7)
            m08sMoonQueued.Add(actor);
    }

    private void M08SActionTimeline(BozjaActor actor, ushort id)
    {
        if (DtSavHas("FangedCrossing") && id == 0x11D1 && actor.Actor.Oid == 0x472Du && DtSavRule("FangedCrossing") is { } fcRule)
            m08sFangedCrossAoes.Add(SbExMakeCast(fcRule, actor, M08SFangedCross, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(6d)));

        if (DtSavHas("FangedCharge") && id == 0x11D2 && actor.Actor.Oid == 0x472Cu && DtSavRule("FangedCharge") is { } chRule)
        {
            var pos = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position);
            var act = Now.AddSeconds(6d);
            m08sFangedChargeAoes.Add(SbExMakeCast(chRule, actor, M08SFangedChargeRect, pos, actor.Actor.Rotation, act));
            m08sFangedChargeAoes.Add(SbExMakeCast(chRule, actor, M08SFangedChargeRect, pos, actor.Actor.Rotation + MathF.PI, act));
        }

        if (DtSavHas("Shadowchase") && id == 0x11D1 && actor.Actor.Oid == 0x4728u && DtSavRule("Shadowchase") is { } scRule)
            m08sShadowchaseAoes.Add(SbExMakeCast(scRule, actor, M08SShadowchaseRect, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(3.1d)));

        if (DtSavHas("RoaringWind") && id == 0x11D2 && actor.Actor.Oid == 0x485Fu && DtSavRule("RoaringWind") is { } rwRule)
            m08sRoaringAoes.Add(SbExMakeCast(rwRule, actor, M08SBreathRect, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(5.6d)));

        if (DtSavHas("WealOfStone") && id == 0x11D2 && actor.Actor.Oid == 0x484Bu && DtSavRule("WealOfStone") is { } wsRule)
            m08sWealAoes.Add(SbExMakeCast(wsRule, actor, M08SWealRect, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(5.6d)));

        if (DtSavHas("GleamingBeam") && id == 0x11D3 && actor.Actor.Oid == 0x472Fu && DtSavRule("GleamingBeam") is { } gbRule)
            m08sGleamingBeamAoes.Add(SbExMakeCast(gbRule, actor, M08SGleamingRect, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(6.1d)));
    }

    private void M08SMapEffect(byte index, uint state)
    {
        if (DtSavHas("ArenaChanges"))
        {
            if (index == 0x01)
            {
                switch (state)
                {
                    case 0x00200010u:
                        if (Primary != null && DtSavRule("ArenaChanges") is { } rule)
                            m08sArenaAoe = SbExMakeCast(rule, Primary, M08SArenaCircle, Center, 0f, Now.AddSeconds(5.6d));
                        break;
                    case 0x00020001u:
                        m08sArenaAoe = null;
                        M04SSetArena(DawntrailSavageCatalog.M08SDonutArena, Center, 12f);
                        break;
                    case 0x00080004u:
                        M04SSetArena(DawntrailSavageCatalog.M08SStartingArena, Center, 12f);
                        break;
                }
            }
            if (index is >= 0x10 and <= 0x13)
            {
                if (state is 0x00020001u or 0x00800040u)
                {
                    var bit = 1 << (index - 0x10);
                    m08sPillarMask |= bit;
                    ++m08sPillarCount;
                    if (m08sPillarCount == 2)
                    {
                        var (shape, c, r) = DawntrailSavageCatalog.M08SBuildPillarArena(m08sPillarMask);
                        M04SSetArena(shape, c, r);
                    }
                }
                else if (state is 0x04000004u or 0x00200004u && !ReferenceEquals(Arena, DawntrailSavageCatalog.M08SStartingArena))
                {
                    m08sPillarMask = 0;
                    m08sPillarCount = 0;
                    M04SSetArena(DawntrailSavageCatalog.M08SStartingArena, Center, 12f);
                }
            }
            else if (index is >= 0x16 and <= 0x1A)
            {
                var i = index - 0x16;
                var bit = 1 << i;
                if (state is 0x00010001u or 0x00020001u)
                {
                    m08sEndPlatformMask |= bit;
                    ++m08sEndPlatformCount;
                    if (m08sEndPlatformCount == 5)
                    {
                        var (shape, c, r) = DawntrailSavageCatalog.M08SBuildEndPlatformsArena(m08sEndPlatformMask);
                        M04SSetArena(shape, c, r);
                    }
                }
                else if (state == 0x00080004u)
                {
                    m08sEndPlatformMask &= ~bit;
                    if (m08sEndPlatformCount > 0) --m08sEndPlatformCount;
                    if (m08sEndPlatformCount == 0)
                    {
                        Arena = DawntrailSavageCatalog.M08SStartingArena;
                        dtSavSampleRadius = 12f;
                        return;
                    }
                    var (shape, c, r) = DawntrailSavageCatalog.M08SBuildEndPlatformsArena(m08sEndPlatformMask);
                    M04SSetArena(shape, c, r);
                }
            }
        }

        if (DtSavHas("Teleporters") && index is >= 0x02 and <= 0x0B)
        {
            var idx = index - 0x02;
            switch (state)
            {
                case 0x00020001u:
                case 0x00200010u:
                    if ((m08sActiveTeleMask & (1u << idx)) == 0)
                    {
                        m08sActiveTeleMask |= 1u << idx;
                        m08sActiveTeleporters.Add(DawntrailSavageCatalog.M08STeleporterPositions[idx]);
                        if ((idx & 1) == 1) --idx;
                        if ((m08sActiveTeleMask & (1u << idx)) != 0)
                            m08sTelePairs.Add((DawntrailSavageCatalog.M08STeleporterPositions[idx], DawntrailSavageCatalog.M08STeleporterPositions[idx + 1]));
                    }
                    break;
                case 0x00080004u:
                    m08sActiveTeleMask &= ~(1u << idx);
                    var tele = DawntrailSavageCatalog.M08STeleporterPositions[idx];
                    m08sActiveTeleporters.Remove(tele);
                    for (var i = 0; i < m08sTelePairs.Count; ++i)
                    {
                        if (m08sTelePairs[i].Entrance == tele || m08sTelePairs[i].Exit == tele)
                        {
                            m08sTelePairs.RemoveAt(i);
                            break;
                        }
                    }
                    break;
            }
        }
    }

    private void M08SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Want(string name) => DtSavHas(name) && (onlyRule == null || onlyRule.Component == name);
        var slot = SbExSlot(actor);

        if (Want("Teleporters") && status.Id == 2578u && slot is >= 0 and < 64)
        {
            if (gain) m08sTeleBlockedMask |= 1UL << slot;
            else m08sTeleBlockedMask &= ~(1UL << slot);
        }

        if (Want("Adds") && slot is >= 0 and < 64)
        {
            if (status.Id == 4389u)
            {
                if (gain)
                {
                    m08sAddsWindpack |= 1UL << slot;
                    m08sAddsWindTether = 0;
                }
                else
                    m08sAddsWindpack &= ~(1UL << slot);
            }
            else if (status.Id == 4390u)
            {
                if (gain)
                    m08sAddsStonepack |= 1UL << slot;
                else
                    m08sAddsStonepack &= ~(1UL << slot);
            }
        }

        if (Want("EarthWindborneEnd") && slot is >= 0 and < 8 && status.Id is 4392u or 4391u)
        {
            if (gain)
            {
                var order = (status.ExpiresAt - Now).TotalSeconds switch { < 22d => 1, < 38d => 2, _ => 3 };
                m08sEndDebuffs[slot] = (order, actor, status.ExpiresAt, status.Id == 4392u);
            }
            else
                m08sEndDebuffs[slot] = default;
        }

        if ((Want("EarthWindborneEnd") || Want("TwofoldTempestTetherAOE") || Want("TwofoldTempestRect")) && status.Id == 2941u && slot is >= 0 and < 64)
        {
            if (gain) m08sVulnMask |= 1UL << slot;
            else m08sVulnMask &= ~(1UL << slot);
        }

        if (gain && Want("HuntersHarvestBait") && status.Id == 2518u && slot is >= 0 and < 64)
            m08sHarvestBind |= 1UL << slot;
    }

    private void M08SIcon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (DtSavHas("Gust") && icon == 376u)
            m08sGustSpreads.Add(new(actor, 5f, Now.AddSeconds(5.1d)));

        if (DtSavHas("TrackingTremors") && icon == 316u)
            m08sTremorsStacks.Add(new(actor, 6f, Now.AddSeconds(6d), 8, 8, 0UL));

        if (DtSavHas("StalkingStoneWind") && icon == 23u)
        {
            var act = Now.AddSeconds(5.2d);
            if (m08sStalkingTanks == 0)
                foreach (var (slot, p) in SbExLivingParty())
                    if (slot < 64 && EwExTank(p)) m08sStalkingTanks |= 1UL << slot;
            var earth = actor.Statuses.Any(s => s != null && s.Id == 4389u);
            var source = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == (earth ? 0x4731u : 0x472Bu));
            if (source != null)
                m08sStalkingBaits.Add(new(source, actor, M08SStalkingRect, act, m08sStalkingTanks));
        }

        if (DtSavHas("AlphaWindStone") && icon == 23u && m08sAlphaBaits.Count == 0)
        {
            var act = Now.AddSeconds(5.2d);
            var stonewolf = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4731u);
            var windwolf = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x472Bu);
            foreach (var (_, p) in SbExLivingParty())
            {
                if (EwExTank(p))
                {
                    var earth = p.Statuses.Any(s => s != null && s.Id == 4389u);
                    var source = earth ? stonewolf : windwolf;
                    if (source != null)
                        m08sAlphaBaits.Add(new(source, p, M08SAlphaCone, act));
                }
            }
        }

        if (DtSavHas("HeavensearthSuspendedStone"))
        {
            if (icon == 139u)
            {
                m08sStoneSpreads.Add(new(actor, 6f, Now.AddSeconds(5.1d)));
                if (Actors.TryGetValue(targetId, out var ts) && SbExSlot(ts) is >= 0 and < 64 and var fSlot)
                    m08sHeavenForbidden |= 1UL << fSlot;
                if (m08sHeavenStacks.Count != 0)
                    m08sHeavenStacks[0] = m08sHeavenStacks[0] with { ForbiddenMask = m08sHeavenForbidden };
            }
            else if (icon == 93u)
                m08sHeavenStacks.Add(new(actor, 6f, Now.AddSeconds(5.1d), 4, 4, m08sHeavenForbidden));
        }

        if (DtSavHas("QuakeIII") && icon == 93u && Primary != null)
            m08sQuakeBaits.Add(new(Primary, actor, M08STwinbiteCircle, Now.AddSeconds(5.1d), Offset: -Primary.Actor.Position));

        if (DtSavHas("UltraviolentRay") && icon == 14u && m08sBossP2 != null)
            m08sUltraBaits.Add(new(m08sBossP2, actor, M08SUltraviolentRect, Now.AddSeconds(6.1d)));

        if (DtSavHas("HuntersHarvestBait") && icon == 23u && EwExTank(actor) && m08sBossP2 != null)
        {
            m08sHarvestSpreadTarget = actor;
            foreach (var (_, p) in SbExLivingParty())
                if (EwExTank(p) && !ReferenceEquals(p, actor))
                {
                    m08sHarvestBaits.Add(new(m08sBossP2, p, M08SHarvestCone, Now.AddSeconds(10.3d)));
                    break;
                }
        }

        if (DtSavHas("GeotemporalBlast") && icon == 23u && EwExTank(actor) && Primary != null)
            m08sGeoBaits.Add(new(Primary, actor, M08SGeoCircle, Now.AddSeconds(10.3d)));

        if (DtSavHas("AerotemporalBlast") && icon == 23u && EwExHealer(actor))
        {
            ulong tanks = 0;
            foreach (var (s, p) in SbExLivingParty())
                if (s < 64 && EwExTank(p)) tanks |= 1UL << s;
            m08sAeroBaits.Add(new(actor, actor, M08SAeroCircle, Now.AddSeconds(10.3d), tanks));
        }
    }

    private void M08STether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule)
    {
        bool Want(string name) => DtSavHas(name) && (onlyRule == null || onlyRule.Component == name);

        if (!cancel && Want("ProwlingGale") && source.Actor.Oid == 0x472Au && tether.Id is 1u or 57u
            && BitOperations.PopCount(m08sProwlingForbidden) < 4)
        {
            if (Actors.TryGetValue(tether.Target, out var tp) && SbExSlot(tp) is >= 0 and < 64 and var tSlot)
            {
                m08sProwlingForbidden |= 1UL << tSlot;
                if (BitOperations.PopCount(m08sProwlingForbidden) == 4)
                    for (var i = 0; i < m08sProwlingTowers.Count; ++i)
                        m08sProwlingTowers[i] = m08sProwlingTowers[i] with { ForbiddenMask = m08sProwlingForbidden };
            }
        }

        if (Want("WindsOfDecayTether") && tether.Id is 57u or 1u && source.Actor.Oid == 0x472Au
            && Actors.TryGetValue(tether.Target, out var wt))
        {
            if (cancel)
                m08sWindsTethers.RemoveAll(x => ReferenceEquals(x.Enemy, source) && ReferenceEquals(x.Player, wt) && x.TetherId == tether.Id);
            else
            {
                var exp = default(DateTime);
                for (var i = 0; i < m08sWindsDelay.Count; ++i)
                    if (ReferenceEquals(m08sWindsDelay[i].Enemy, source))
                    {
                        exp = m08sWindsDelay[i].DelayExpiry;
                        break;
                    }
                if (exp == default)
                {
                    exp = Now.AddSeconds(5.7d);
                    m08sWindsDelay.Add((source, exp));
                }
                m08sWindsTethers.Add((source, wt, exp, tether.Id));
            }
        }

        if (!cancel && Want("WindsOfDecayBait") && m08sWindsBaits.Count < 4 && source.Actor.Oid == 0x472Au
            && tether.Id is 57u or 1u && Actors.TryGetValue(tether.Target, out var wbTarget))
            m08sWindsBaits.Add(new(source, wbTarget, M08SFangBaitCone15, Now.AddSeconds(7.1d)));

        if (!cancel && Want("Adds") && tether.Id == 336u && SbExSlot(source) is >= 0 and < 64 and var aSlot)
            m08sAddsWindTether |= 1UL << aSlot;

        if ((Want("TwofoldTempestTetherAOE") || Want("TwofoldTempestTetherVoidzone")) && tether.Id == 84u
            && Actors.TryGetValue(tether.Target, out var ttTarget))
        {
            var (enemy, player) = source.Actor.Oid == 0x472Eu ? (source, ttTarget) : (ttTarget, source);
            if (cancel)
                m08sTwofoldTethers.RemoveAll(t => ReferenceEquals(t.Enemy, enemy) && ReferenceEquals(t.Player, player));
            else if (!m08sTwofoldTethers.Any(t => ReferenceEquals(t.Enemy, enemy) && ReferenceEquals(t.Player, player)))
                m08sTwofoldTethers.Add((enemy, player));
        }

        if (Want("LamentOfTheCloseDistant") && tether.Id is 317u or 318u)
        {
            if (cancel)
            {
                if (SbExSlot(source) is >= 0 and < 8 and var s0) m08sLamentPartners[s0] = default;
                if (Actors.TryGetValue(tether.Target, out var t0) && SbExSlot(t0) is >= 0 and < 8 and var s1) m08sLamentPartners[s1] = default;
            }
            else if (Actors.TryGetValue(tether.Target, out var t1) && !t1.Destroyed)
            {
                m08sLamentTethersAssigned = true;
                var close = tether.Id == 317u;
                if (SbExSlot(source) is >= 0 and < 8 and var s0) m08sLamentPartners[s0] = (t1, close);
                if (SbExSlot(t1) is >= 0 and < 8 and var s1) m08sLamentPartners[s1] = (source, close);
            }
        }
    }

    private bool StartM08S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "GreatDivide" when spell.ActionId == 41944u:
                m08sGreatDivide.Source = actor;
                m08sGreatDivide.Target = Actors.GetValueOrDefault(spell.TargetId);
                m08sGreatDivide.Activation = DtSavCastFinish(actor);
                return true;
            case "WindfangStonefang":
            {
                var shape = spell.ActionId switch
                {
                    41904u => M08SFangCircle,
                    41890u or 41889u or 41885u or 41886u => M08SFangCross,
                    41887u => M08SFangDonut,
                    _ => null,
                };
                if (shape != null)
                    m08sWindfangAoes.Add(SbExMakeCast(rule, actor, shape, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                return true;
            }
            case "StonefangBait" when spell.ActionId == 41904u && Primary != null:
            {
                var act = DtSavCastFinish(actor, 0.1d);
                foreach (var (_, p) in SbExLivingParty())
                    m08sStonefangBaits.Add(new(Primary, p, M08SFangBaitCone15, act));
                return true;
            }
            case "WindfangBait" when spell.ActionId == 41887u && Primary != null:
            {
                var act = DtSavCastFinish(actor, 0.1d);
                foreach (var (_, p) in SbExLivingParty())
                    if (EwExSupport(p))
                        m08sWindfangBaits.Add(new(Primary, p, M08SFangBaitCone15, act));
                return true;
            }
            case "WolvesReignCircle" when spell.ActionId is 43308u or 43309u or 43310u or 43312u or 43313u:
                m08sReignCircles.Add(SbExMakeCast(rule, actor, M08SReignCircle6, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                return true;
            case "WolvesReignRect" when spell.ActionId is 43312u or 43313u:
            {
                var rot = spell.Rotation ?? actor.Actor.Rotation;
                var (sin, cos) = MathF.SinCos(rot);
                var origin = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position - new Vector3(4f * sin, 0f, 4f * cos));
                m08sReignRectAoe = SbExMakeCast(rule, actor, M08SReignRect, origin, rot, DtSavCastFinish(actor, 2.4d));
                return true;
            }
            case "WolvesReignConeCircle":
                if (spell.ActionId is 41880u or 42927u)
                {
                    var shape = spell.ActionId == 41880u ? M08SReignCone : M08SReignCircleBig;
                    var rot = DtSavAngleFromDir(Center.X - spell.Location.X, Center.Z - spell.Location.Z);
                    m08sReignConeCircleAoe = SbExMakeCast(rule, actor, shape, spell.Location, rot, DtSavCastFinish(actor, 3.6d));
                }
                else if (spell.ActionId is 43312u or 43313u)
                {
                    var delta = Center - spell.Location;
                    var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                    var dir = len > 1e-6f ? new Vector3(delta.X / len, 0f, delta.Z / len) : Vector3.Zero;
                    m08sReignJumpLoc = spell.Location + 17.5f * dir;
                    m08sReignIsCone = spell.ActionId == 43312u;
                }
                return true;
            case "SovereignScar" when spell.ActionId is 41880u or 42927u:
            {
                var act = DtSavCastFinish(actor, 3.6d);
                ulong forbidden = 0;
                foreach (var (s, p) in SbExLivingParty())
                    if (s < 64 && EwExTank(p)) forbidden |= 1UL << s;
                foreach (var (_, p) in SbExLivingParty())
                    if (EwExHealer(p))
                    {
                        var rot = DtSavAngleFromDir(p.Actor.Position.X - spell.Location.X, p.Actor.Position.Z - spell.Location.Z);
                        m08sSovereignBaits.Add(new(actor, p, M08SFangBaitCone15, act, forbidden, CustomRotation: rot, Offset: spell.Location - actor.Actor.Position));
                    }
                return true;
            }
            case "ReignsEnd" when spell.ActionId is 41880u or 42927u:
            {
                var act = DtSavCastFinish(actor, 3.6d);
                foreach (var (_, p) in SbExLivingParty())
                    if (EwExTank(p))
                    {
                        var rot = DtSavAngleFromDir(p.Actor.Position.X - spell.Location.X, p.Actor.Position.Z - spell.Location.Z);
                        m08sReignsEndBaits.Add(new(actor, p, M08SFangBaitCone30, act, CustomRotation: rot, Offset: spell.Location - actor.Actor.Position));
                    }
                return true;
            }
            case "BreathOfDecay" when spell.ActionId == 41908u:
                m08sBreathAoes.Add(SbExMakeCast(rule, actor, M08SBreathRect, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                return true;
            case "AeroIII" when spell.ActionId == 41912u:
                m08sAeroKbs.Add((spell.Location, DtSavCastFinish(actor)));
                return true;
            case "ProwlingGale" when spell.ActionId == 41910u:
                m08sProwlingTowers.Add(new(spell.Location, 2f, 1, 1, 0UL, DtSavCastFinish(actor)));
                return true;
            case "Towerfall":
                if (spell.ActionId == 41925u)
                {
                    var rot = spell.Rotation ?? actor.Actor.Rotation;
                    var act = DtSavCastFinish(actor, 14.7d);
                    m08sTowerfallAoes.Add(SbExMakeCast(rule, actor, M08STowerfallRect, spell.Location, rot, act));
                    m08sTowerfallAoes.Add(SbExMakeCast(rule, actor, M08STowerfallRect, spell.Location, rot + MathF.PI, act));
                }
                else if (spell.ActionId == 41926u)
                {
                    if (m08sTowerfallAoes.Count == 4) m08sTowerfallAoes.Clear();
                    m08sTowerfallAoes.Add(SbExMakeCast(rule, actor, M08STowerfallRect, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                }
                return true;
            case "FangedCharge" when spell.ActionId == 41942u:
                for (var i = m08sFangedChargeAoes.Count - 1; i >= 0; --i)
                    if (SbExInCircle(m08sFangedChargeAoes[i].Origin, actor.Actor.Position, 1f))
                        m08sFangedChargeAoes.RemoveAt(i);
                m08sFangedChargeAoes.Add(SbExMakeCast(rule, actor, M08SFangedChargeRect, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                return true;
            case "MoonbeamsBite" when spell.ActionId is 41922u or 41923u:
                for (var i = 0; i < m08sMoonAoes.Count; ++i)
                    if (m08sMoonAoes[i].Source.Actor.Id == actor.Actor.Id)
                    {
                        m08sMoonAoes[i] = m08sMoonAoes[i] with { Origin = spell.Location, Rotation = spell.Rotation ?? actor.Actor.Rotation, Activation = DtSavCastFinish(actor) };
                        break;
                    }
                return true;
            case "Twinbite" when spell.ActionId == 42189u:
            {
                var act = DtSavCastFinish(actor, 0.1d);
                foreach (var (_, p) in SbExLivingParty())
                    if (EwExTank(p))
                        m08sTwinbiteBaits.Add(new(actor, p, M08STwinbiteCircle, act, Offset: -actor.Actor.Position));
                return true;
            }
            case "HerosBlow":
            {
                var shape = spell.ActionId switch
                {
                    42082u or 42080u => M08SHerosCone,
                    42084u => M08SHerosDonut,
                    42083u => M08SHerosCircle,
                    _ => null,
                };
                if (shape != null)
                    m08sHerosAoes.Add(SbExMakeCast(rule, actor, shape, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                return true;
            }
            case "ProwlingGaleP2" when spell.ActionId == 42095u:
                m08sProwlingP2Towers.Add(new(spell.Location, 2f, 2, 2, 0UL, DtSavCastFinish(actor)));
                return true;
            case "TwofoldTempestRect" when spell.ActionId == 42097u:
                m08sTwofoldRectAct = DtSavCastFinish(actor, 0.1d);
                return true;
            case "ChampionsCircuit":
                if (spell.ActionId == 42103u) { m08sChampCw = true; return true; }
                var champShape = spell.ActionId switch
                {
                    42109u or 42107u => M08SChampDonutSector,
                    42106u => M08SChampDonut,
                    42108u => M08SChampCone,
                    42105u => M08SChampRect,
                    _ => null,
                };
                if (champShape != null)
                    m08sChampAoes.Add(SbExMakeCast(rule, actor, champShape, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                return true;
            case "ProwlingGaleLast" when spell.ActionId is 42118u or 42119u or 42120u:
            {
                var soakers = spell.ActionId == 42118u ? 1 : spell.ActionId == 42119u ? 2 : 3;
                ulong allowed = 0;
                var pos = actor.Actor.Position;
                foreach (var (slot, p) in SbExLivingParty())
                {
                    if (slot >= 64) continue;
                    var tether = m08sLamentPartners[slot];
                    var partner = tether.Partner;
                    if (partner == null) continue;
                    var ok = soakers switch
                    {
                        2 => (EwExTank(p) || EwExTank(partner)) && tether.Close,
                        3 => EwExHealer(p) || EwExHealer(partner) && tether.Close,
                        1 => pos.X > 100f ? EwExTank(partner) && !tether.Close
                            : pos.Z < 100f ? EwExHealer(partner) && !tether.Close : EwExTank(p) && !tether.Close,
                        _ => false,
                    };
                    if (ok) allowed |= 1UL << slot;
                }
                m08sProwlingLastTowers.Add(new(spell.Location, 2f, soakers, soakers, allowed == 0 ? 0UL : ~allowed, DtSavCastFinish(actor)));
                return true;
            }
            case "HowlingEight" when spell.ActionId is 43523u or 42133u:
                m08sHowlingEightTowers.Add(new(spell.Location, 8f, 8, 8, 0UL, DtSavCastFinish(actor)));
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private bool FinishM08S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "GreatDivide" when spell.ActionId == 41944u:
                m08sGreatDivide.Source = null;
                m08sGreatDivide.Target = null;
                ++m08sGreatDivideCasts;
                return true;
            case "WindfangStonefang" when spell.ActionId is 41904u or 41887u:
                ++m08sWindfangCasts;
                return true;
            case "WolvesReignCircle" when spell.ActionId is 43308u or 43309u or 43310u or 43312u or 43313u:
                m08sReignCircles.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id && SbExInCircle(c.Origin, spell.Location, 0.25f));
                return true;
            case "WolvesReignRect" when spell.ActionId is 43369u or 43370u:
                ++m08sReignRectCasts;
                return true;
            case "WolvesReignConeCircle" when spell.ActionId is 42929u or 42930u:
                ++m08sReignConeCircleCasts;
                return true;
            case "BreathOfDecay" when spell.ActionId == 41908u:
                m08sBreathAoes.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "AeroIII" when spell.ActionId == 41912u:
                m08sAeroKbs.Clear();
                return true;
            case "ProwlingGale" when spell.ActionId == 41910u:
                m08sProwlingTowers.RemoveAll(t => SbExInCircle(t.Position, spell.Location, 0.25f));
                return true;
            case "Towerfall" when spell.ActionId == 41926u:
                ++m08sTowerfallCasts;
                return true;
            case "FangedCrossing" when spell.ActionId == 41943u:
                ++m08sFangedCrossCasts;
                return true;
            case "FangedCharge" when spell.ActionId == 41942u:
                if (m08sFangedChargeAoes.Count != 0) m08sFangedChargeAoes.RemoveAt(0);
                ++m08sFangedChargeCasts;
                return true;
            case "Shadowchase" when spell.ActionId == 41917u:
                ++m08sShadowchaseCasts;
                return true;
            case "RoaringWind" when spell.ActionId == 42890u:
                ++m08sRoaringCasts;
                return true;
            case "WealOfStone" when spell.ActionId is 42894u or 42898u:
                ++m08sWealCasts;
                return true;
            case "MoonbeamsBite" when spell.ActionId is 41922u or 41923u:
                ++m08sMoonCasts;
                if (m08sMoonAoes.Count != 0) m08sMoonAoes.RemoveAt(0);
                return true;
            case "GleamingBeam" when spell.ActionId == 42078u:
                ++m08sGleamingBeamCasts;
                return true;
            case "HerosBlow" when spell.ActionId is 42082u or 42080u:
                ++m08sHerosCasts;
                return true;
            case "ProwlingGaleP2" when spell.ActionId == 42095u:
                m08sProwlingP2Towers.RemoveAll(t => SbExInCircle(t.Position, spell.Location, 0.25f));
                return true;
            case "ChampionsCircuit" when spell.ActionId is 42106u or 42111u:
                if (++m08sChampCasts < 5)
                {
                    var inc = (m08sChampCw ? -72f : 72f) * MathConstants.DegToRad;
                    var act = Now.AddSeconds(4.4d);
                    for (var i = 0; i < m08sChampAoes.Count; ++i)
                    {
                        var aoe = m08sChampAoes[i];
                        if (ReferenceEquals(aoe.ShapeOverride, M08SChampDonut))
                        {
                            var arenaCenter = new Vector3(100f, 0f, 100f);
                            var rotated = DtSavRotateXZ(actor.Actor.Position - arenaCenter, inc) + arenaCenter;
                            aoe = aoe with { Origin = DungeonEncounter.QuantizedDungeonPosition(rotated), Activation = act };
                        }
                        else
                            aoe = aoe with { Rotation = aoe.Rotation + inc, Activation = act };
                        m08sChampAoes[i] = aoe;
                    }
                }
                return true;
            case "ProwlingGaleLast" when spell.ActionId is 42118u or 42119u or 42120u:
                m08sProwlingLastTowers.RemoveAll(t => SbExInCircle(t.Position, spell.Location, 0.25f));
                return true;
            case "HowlingEight":
                if (spell.ActionId is 43523u or 42133u) ++m08sHowlingEightCasts;
                else if (spell.ActionId is 43530u or 42140u) m08sHowlingEightTowers.Clear();
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private void M08SEffect(BozjaActor caster, uint action, ulong targetId)
    {
        if (DtSavHas("ExtraplanarPursuit") && action == 42831u) ++m08sExtraplanarCasts;
        if (DtSavHas("WolvesReignCircle") && action is 43308u or 43309u or 43310u or 43312u or 43313u) ++m08sReignCircleCasts;
        if (DtSavHas("BreathOfDecay") && action == 41908u) ++m08sBreathCasts;
        if (DtSavHas("AeroIII") && action == 41912u) ++m08sAeroCasts;
        if (DtSavHas("ProwlingGale") && action == 41910u) ++m08sProwlingCasts;
        if (DtSavHas("TitanicPursuit") && action == 42833u) ++m08sTitanicCasts;
        if (DtSavHas("TerrestrialTitans") && action == 41925u) ++m08sTitansCasts;
        if (DtSavHas("HowlingHavoc") && action == 41949u) ++m08sHowlingHavocCasts;
        if (DtSavHas("RavenousSaber") && action is 42825u or 42826u or 42827u or 43518u or 41931u) ++m08sRavenousCasts;
        if (DtSavHas("Gust") && action == 41907u && m08sGustSpreads.Count != 0)
        {
            var idx = -1;
            for (var i = 0; i < m08sGustSpreads.Count; ++i)
                if (m08sGustSpreads[i].Target.Actor.Id == targetId) { idx = i; break; }
            m08sGustSpreads.RemoveAt(idx >= 0 ? idx : 0);
            ++m08sGustFinished;
        }
        if (DtSavHas("WindsOfDecayBait") && action == 41909u) ++m08sWindsBaitCasts;
        if (DtSavHas("TrackingTremors") && action == 41915u)
        {
            if (++m08sTremorsCasts >= 8)
            {
                m08sTremorsCasts = 0;
                m08sTremorsStacks.Clear();
            }
        }
        if (DtSavHas("StalkingStoneWind") && action is 41935u or 41956u)
        {
            ++m08sStalkingCasts;
            m08sStalkingBaits.Clear();
        }
        if (DtSavHas("AlphaWindStone") && action is 41933u or 41954u)
            m08sAlphaBaits.Clear();
        if (DtSavHas("HeavensearthSuspendedStone"))
        {
            if (action == 41919u)
            {
                if (m08sStoneSpreads.Count != 0)
                {
                    var idx = -1;
                    for (var i = 0; i < m08sStoneSpreads.Count; ++i)
                        if (m08sStoneSpreads[i].Target.Actor.Id == targetId) { idx = i; break; }
                    m08sStoneSpreads.RemoveAt(idx >= 0 ? idx : 0);
                    ++m08sHeavenFinishedSpreads;
                }
                m08sHeavenForbidden = 0;
            }
            else if (action == 41920u && m08sHeavenStacks.Count != 0)
            {
                var idx = -1;
                for (var i = 0; i < m08sHeavenStacks.Count; ++i)
                    if (m08sHeavenStacks[i].Target.Actor.Id == targetId) { idx = i; break; }
                m08sHeavenStacks.RemoveAt(idx >= 0 ? idx : 0);
            }
        }
        if (DtSavHas("QuakeIII") && action == 42075u)
        {
            m08sQuakeBaits.Clear();
            ++m08sQuakeCasts;
        }
        if (DtSavHas("Twinbite") && action == 42190u)
        {
            m08sTwinbiteBaits.Clear();
            ++m08sTwinbiteCasts;
        }
        if (DtSavHas("Mooncleaver1") && action == 42086u) ++m08sMooncleaver1Casts;
        if (DtSavHas("GeotemporalBlast") && action == 42089u)
        {
            ++m08sGeoCasts;
            m08sGeoBaits.Clear();
        }
        if (DtSavHas("ProwlingGaleP2") && action == 42095u) ++m08sProwlingP2Casts;
        if (DtSavHas("TwofoldTempestRect") && action == 42099u)
            ++m08sTwofoldRectCasts;
        if (DtSavHas("ProwlingGaleLast") && action == 42118u) ++m08sProwlingLastCasts;
        if (DtSavHas("Mooncleaver2") && action == 42829u) ++m08sMooncleaver2Casts;
    }

    private List<EwExBait> M08SBuildTwofoldRectBaits(BozjaActor? _)
    {
        var list = new List<EwExBait>(1);
        if (m08sTwofoldRectAct == default || m08sBossP2 == null) return list;
        BozjaActor? closest = null;
        var best = float.MaxValue;
        foreach (var (_, p) in SbExLivingParty())
        {
            var d = DistanceSquared(p.Actor.Position, m08sBossP2.Actor.Position);
            if (d < best) { best = d; closest = p; }
        }
        if (closest != null)
        {
            var j = M08SFindPlatformIndex(closest.Actor.Position);
            float? rot = j >= 0 ? DawntrailSavageCatalog.M08SEndPlatformAnglesDeg[j] * MathConstants.DegToRad : null;
            list.Add(new(m08sBossP2, closest, M08STwofoldRect, m08sTwofoldRectAct, CustomRotation: rot));
        }
        return list;
    }

    private List<EwExBait> M08SBuildWindsTetherBaits()
    {
        var list = new List<EwExBait>(m08sWindsTethers.Count);
        foreach (var (enemy, player, act, _) in m08sWindsTethers)
            list.Add(new(enemy, player, new CircleTemplate(0f), act));
        return list;
    }

    private List<Vector3> M08SReignSafeSpots(BozjaActor viewer)
    {
        if (m08sReignJumpLoc == default) return [];
        var isTank = EwExTank(viewer);
        var delta = Center - m08sReignJumpLoc;
        var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        var bossDir = len > 1e-6f ? new Vector3(delta.X / len, 0f, delta.Z / len) : Vector3.Zero;
        // Default ReignStrategy = Standard, single viewer slot has Unknown assignment -> lp = 0 (both LP spots)
        var list = new List<Vector3>(2);
        void AddSpot(float deg, float dist)
        {
            var d = DtSavRotateXZ(bossDir, deg * MathConstants.DegToRad);
            list.Add(m08sReignJumpLoc + d * dist);
        }
        if (m08sReignIsCone)
        {
            AddSpot(isTank ? -145f : -75f, isTank ? 4f : 7f);
            AddSpot(isTank ? 145f : 75f, isTank ? 4f : 7f);
        }
        else
        {
            AddSpot(isTank ? -53f : -12f, isTank ? 14.4f : 18f);
            AddSpot(isTank ? 53f : 12f, isTank ? 14.4f : 18f);
        }
        return list;
    }

    private IEnumerable<BozjaAoe> M08SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ArenaChanges" when m08sArenaAoe != null:
                yield return new(m08sArenaAoe, false);
                break;
            case "GreatDivide" when m08sGreatDivide.Source != null && m08sGreatDivide.Target != null && !EwExTank(viewer):
            {
                var src = m08sGreatDivide.Source;
                var rot = DtSavAngleFromDir(m08sGreatDivide.Target.Actor.Position.X - src.Actor.Position.X,
                    m08sGreatDivide.Target.Actor.Position.Z - src.Actor.Position.Z);
                yield return new(SbExMakeCast(rule, src, M08SSharedDivideRect, src.Actor.Position, rot, m08sGreatDivide.Activation), false);
                break;
            }
            case "WindfangStonefang" when m08sWindfangDraw:
                for (var i = 0; i < m08sWindfangAoes.Count; ++i)
                    yield return new(m08sWindfangAoes[i], false);
                break;
            case "StonefangBait":
                foreach (var a in EwExBaitVisible(viewer, rule, m08sStonefangBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "WindfangBait":
                foreach (var a in DtSavBaitStackVisible(viewer, rule, m08sWindfangBaits)) yield return a;
                break;
            case "WolvesReignCircle":
                for (var i = 0; i < m08sReignCircles.Count; ++i)
                    yield return new(m08sReignCircles[i], false);
                break;
            case "WolvesReignRect" when m08sReignRectAoe != null:
                yield return new(m08sReignRectAoe, false);
                break;
            case "WolvesReignConeCircle" when m08sReignConeCircleAoe != null:
                yield return new(m08sReignConeCircleAoe, Danger: true);
                break;
            case "SovereignScar":
                foreach (var a in DtSavBaitStackVisible(viewer, rule, m08sSovereignBaits)) yield return a;
                break;
            case "ReignsEnd":
                foreach (var a in EwExBaitVisible(viewer, rule, m08sReignsEndBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "BreathOfDecay":
                for (var i = 0; i < Math.Min(2, m08sBreathAoes.Count); ++i)
                    yield return new(m08sBreathAoes[i], i == 0 && m08sBreathAoes.Count > 1);
                break;
            case "ProwlingGale":
                foreach (var a in DtSavTowerVisible(viewer, rule, m08sProwlingTowers)) yield return a;
                break;
            case "WindsOfDecayTether":
                foreach (var a in EwExBaitVisible(viewer, rule, M08SBuildWindsTetherBaits(), false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "WindsOfDecayBait":
                foreach (var a in EwExBaitVisible(viewer, rule, m08sWindsBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "Towerfall":
                for (var i = 0; i < m08sTowerfallAoes.Count; ++i)
                    yield return new(m08sTowerfallAoes[i], false);
                break;
            case "FangedCrossing":
                for (var i = 0; i < m08sFangedCrossAoes.Count; ++i)
                    yield return new(m08sFangedCrossAoes[i], false);
                break;
            case "StalkingStoneWind":
                foreach (var a in DtSavBaitStackVisible(viewer, rule, m08sStalkingBaits)) yield return a;
                break;
            case "AlphaWindStone":
                foreach (var a in EwExBaitVisible(viewer, rule, m08sAlphaBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "FangedCharge":
            {
                var n = 0;
                if (m08sFangedChargeAoes.Count != 0)
                {
                    var deadline = m08sFangedChargeAoes[0].Activation.AddSeconds(1d);
                    while (n < m08sFangedChargeAoes.Count && m08sFangedChargeAoes[n].Activation < deadline) ++n;
                }
                for (var i = 0; i < n; ++i) yield return new(m08sFangedChargeAoes[i], false);
                break;
            }
            case "Shadowchase":
                for (var i = 0; i < m08sShadowchaseAoes.Count; ++i) yield return new(m08sShadowchaseAoes[i], false);
                break;
            case "RoaringWind" when m08sRoaringDraw:
                for (var i = 0; i < m08sRoaringAoes.Count; ++i) yield return new(m08sRoaringAoes[i], false);
                break;
            case "WealOfStone" when m08sWealDraw:
                for (var i = 0; i < m08sWealAoes.Count; ++i) yield return new(m08sWealAoes[i], false);
                break;
            case "MoonbeamsBite":
            {
                var max = Math.Min(2, m08sMoonAoes.Count);
                for (var i = 0; i < max; ++i)
                    yield return new(m08sMoonAoes[i], i == 0 && m08sMoonAoes.Count > 1);
                break;
            }
            case "QuakeIII":
                foreach (var a in DtSavBaitStackVisible(viewer, rule, m08sQuakeBaits)) yield return a;
                break;
            case "GleamingBeam":
                for (var i = 0; i < m08sGleamingBeamAoes.Count; ++i) yield return new(m08sGleamingBeamAoes[i], false);
                break;
            case "Twinbite":
                foreach (var a in EwExBaitVisible(viewer, rule, m08sTwinbiteBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "HuntersHarvestBait":
                foreach (var a in EwExBaitVisible(viewer, rule, m08sHarvestBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "HerosBlow":
                for (var i = 0; i < m08sHerosAoes.Count; ++i) yield return new(m08sHerosAoes[i], false);
                break;
            case "GeotemporalBlast":
                foreach (var a in EwExBaitVisible(viewer, rule, m08sGeoBaits, true, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "AerotemporalBlast":
                foreach (var a in DtSavBaitStackVisible(viewer, rule, m08sAeroBaits)) yield return a;
                break;
            case "ProwlingGaleP2":
                foreach (var a in DtSavTowerVisible(viewer, rule, m08sProwlingP2Towers)) yield return a;
                break;
            case "TwofoldTempestVoidzone":
                for (var i = 0; i < m08sTwofoldVoids.Count; ++i) yield return new(m08sTwofoldVoids[i], false);
                break;
            case "ChampionsCircuit":
                for (var i = 0; i < m08sChampAoes.Count; ++i) yield return new(m08sChampAoes[i], false);
                break;
            case "ProwlingGaleLast":
                foreach (var a in DtSavTowerVisible(viewer, rule, m08sProwlingLastTowers)) yield return a;
                break;
            case "HowlingEight":
                foreach (var a in DtSavTowerVisible(viewer, rule, m08sHowlingEightTowers)) yield return a;
                break;
        }
    }

    private IEnumerable<BozjaHint> M08SHints(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "ArenaChanges" when m08sArenaAoe != null && m08sArenaAoe.Contains(viewer.Actor.Position):
                yield return new("GTFO from aoe!", true);
                break;
            case "GreatDivide" when m08sGreatDivide.Source != null && m08sGreatDivide.Target != null:
            {
                var src = m08sGreatDivide.Source;
                var targ = m08sGreatDivide.Target;
                var rot = DtSavAngleFromDir(targ.Actor.Position.X - src.Actor.Position.X, targ.Actor.Position.Z - src.Actor.Position.Z);
                var (rsin, rcos) = MathF.SinCos(rot);
                var inAoe = SbExRectCheck(viewer.Actor.Position, src.Actor.Position, rsin, rcos, 60f, 0f, 3f);
                if (ReferenceEquals(targ, viewer))
                {
                    var otherTank = false;
                    foreach (var (_, a) in SbExLivingParty())
                        if (!ReferenceEquals(a, viewer) && EwExTank(a) && SbExRectCheck(a.Actor.Position, src.Actor.Position, rsin, rcos, 60f, 0f, 3f))
                        { otherTank = true; break; }
                    yield return new("Stack with other tanks or press invuln!", !otherTank);
                }
                else if (EwExTank(viewer))
                    yield return new("Stack with tank!", !inAoe);
                else if (inAoe)
                    yield return new("GTFO from tank!", true);
                break;
            }
            case "StonefangBait":
                foreach (var h in EwExBaitHints(viewer, m08sStonefangBaits, false, 0UL)) yield return h;
                break;
            case "WindfangBait":
                foreach (var h in DtSavBaitStackHints(viewer, m08sWindfangBaits)) yield return h;
                break;
            case "SovereignScar":
                foreach (var h in DtSavBaitStackHints(viewer, m08sSovereignBaits)) yield return h;
                break;
            case "ReignsEnd":
                foreach (var h in EwExBaitHints(viewer, m08sReignsEndBaits, false, 0UL)) yield return h;
                break;
            case "AeroIII" when m08sAeroKbs.Count != 0:
            {
                var origin = m08sAeroKbs[0].Origin;
                var act = m08sAeroKbs[0].Activation;
                if (!EwExIsKnockbackImmune(viewer, act))
                {
                    var delta = viewer.Actor.Position - origin;
                    var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                    var dir = len > 1e-6f ? new Vector3(delta.X / len, 0f, delta.Z / len) : Vector3.Zero;
                    if (!Arena.Contains(viewer.Actor.Position + 8f * dir, 0f))
                        yield return new("About to be knocked into danger!", true);
                }
                break;
            }
            case "ProwlingGale":
                foreach (var h in DtSavTowerHints(viewer, m08sProwlingTowers)) yield return h;
                break;
            case "Gust":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m08sGustSpreads)) yield return h;
                break;
            case "WindsOfDecayTether":
                if (m08sAeroCasts != 1)
                {
                    foreach (var (enemy, player, _, tid) in m08sWindsTethers)
                    {
                        if (!ReferenceEquals(player, viewer) || enemy.Actor.Dead) continue;
                        var distSq = DistanceSquared(player.Actor.Position, enemy.Actor.Position);
                        if (distSq < 256f && tid == 57u)
                            yield return new("Stretch tether further!", true);
                        else if (distSq >= 256f || tid == 1u)
                            yield return new("Tether is stretched!", false);
                        break;
                    }
                }
                break;
            case "WindsOfDecayBait":
                if (m08sAeroCasts == 1)
                {
                    if (m08sWindsBaits.Any(b => ReferenceEquals(b.Target, viewer)) && !EwExIsKnockbackImmune(viewer, m08sWindsBaits[0].Activation))
                        yield return new("Wait in marked spot for knockback!", true);
                }
                else
                    foreach (var h in EwExBaitHints(viewer, m08sWindsBaits, false, 0UL)) yield return h;
                break;
            case "TrackingTremors":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m08sTremorsStacks, [])) yield return h;
                break;
            case "Adds":
                if (m08sAddsStonepack == 0)
                {
                    if (m08sAddsWindTether != 0 && vSlot is >= 0 and < 64)
                    {
                        var tether = (m08sAddsWindTether & (1UL << vSlot)) != 0 ? "Earth" : "Wind";
                        yield return new($"Target: {tether} wolf", false);
                    }
                }
                else if (EwExTank(viewer) && vSlot is >= 0 and < 64)
                {
                    var wind = (m08sAddsWindpack & (1UL << vSlot)) != 0;
                    yield return new($"Don't let the {(wind ? "wind" : "earth")} orb catch the {(wind ? "earth" : "wind")} wolf", false);
                }
                break;
            case "EarthWindborneEnd" when vSlot is >= 0 and < 8 && m08sEndDebuffs[vSlot] is { Actor: not null } d:
                yield return new($"Order: {d.Order} - {(d.Wind ? "wind" : "earth")}", Math.Max(0d, (d.Expiration - Now).TotalSeconds) < 9d);
                break;
            case "StalkingStoneWind":
                foreach (var h in DtSavBaitStackHints(viewer, m08sStalkingBaits)) yield return h;
                break;
            case "AlphaWindStone":
                foreach (var h in EwExBaitHints(viewer, m08sAlphaBaits, false, 0UL)) yield return h;
                break;
            case "HeavensearthSuspendedStone":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m08sHeavenStacks, m08sStoneSpreads)) yield return h;
                break;
            case "QuakeIII":
                foreach (var h in DtSavBaitStackHints(viewer, m08sQuakeBaits)) yield return h;
                break;
            case "UltraviolentRay":
            {
                var pIdx = M08SFindPlatformIndex(viewer.Actor.Position);
                if (pIdx >= 0)
                {
                    var seen = 0;
                    for (var i = 0; i < m08sUltraBaits.Count; ++i)
                    {
                        var bj = M08SFindPlatformIndex(m08sUltraBaits[i].Target.Actor.Position);
                        if (bj >= 0)
                        {
                            if ((seen & (1 << bj)) != 0 && bj == pIdx)
                            {
                                yield return new("More than 1 defamation on your platform!", true);
                                yield break;
                            }
                            seen |= 1 << bj;
                        }
                    }
                }
                break;
            }
            case "Twinbite":
                foreach (var h in EwExBaitHints(viewer, m08sTwinbiteBaits, false, 0UL)) yield return h;
                break;
            case "HuntersHarvestBait":
                if (EwExTank(viewer) && m08sHarvestSpreadTarget != null && !ReferenceEquals(m08sHarvestSpreadTarget, viewer)
                    && m08sBossP2 != null && m08sBossP2.Actor.TargetId != viewer.Actor.Id)
                    yield return new("Provoke for tankbuster!", true);
                break;
            case "GeotemporalBlast":
                foreach (var h in EwExBaitHints(viewer, m08sGeoBaits, true, 0UL)) yield return h;
                break;
            case "AerotemporalBlast":
                foreach (var h in DtSavBaitStackHints(viewer, m08sAeroBaits)) yield return h;
                break;
            case "ProwlingGaleP2":
                foreach (var h in DtSavTowerHints(viewer, m08sProwlingP2Towers)) yield return h;
                break;
            case "TwofoldTempestTetherAOE":
                if (m08sTwofoldTethers.Count != 0 && ReferenceEquals(m08sTwofoldTethers[0].Player, viewer)
                    && vSlot is >= 0 and < 64 && (m08sVulnMask & (1UL << vSlot)) != 0)
                    yield return new("Pass tether!", true);
                break;
            case "TwofoldTempestRect":
            {
                var baits = M08SBuildTwofoldRectBaits(viewer);
                if (baits.Count != 0)
                {
                    var plat = M08SFindPlatformIndex(viewer.Actor.Position);
                    if (plat >= 0 && MathF.Abs(DawntrailSavageCatalog.M08SEndPlatformAnglesDeg[plat] * MathConstants.DegToRad - (baits[0].CustomRotation ?? 0f)) <= 0.01f)
                    {
                        if (vSlot is >= 0 and < 64 && (m08sVulnMask & (1UL << vSlot)) != 0)
                            yield return new("Avoid bait!", true);
                        else
                        {
                            var countP = 0;
                            foreach (var (_, p) in SbExLivingParty())
                                if (!ReferenceEquals(p, viewer) && SbExInCircle(p.Actor.Position, DawntrailSavageCatalog.M08SEndPlatformCenters[plat], 8f)
                                    && ++countP == 2)
                                    yield return new("More than 2 players on your platform!", true);
                        }
                    }
                }
                break;
            }
            case "LamentOfTheCloseDistant":
                if (vSlot is >= 0 and < 8 && m08sLamentPartners[vSlot].Partner != null)
                    yield return new(m08sLamentPartners[vSlot].Close ? "Stay close to partner!" : "Stay away from partner!", true);
                else if (!m08sLamentTethersAssigned)
                    yield return new(EwExTank(viewer) ? "Preposition on platform 3 (NW)!" : EwExHealer(viewer) ? "Preposition on platform 1 (S)!" : "Preposition on platform 5 (E)!", true);
                break;
            case "ProwlingGaleLast":
                foreach (var h in DtSavTowerHints(viewer, m08sProwlingLastTowers)) yield return h;
                break;
            case "HowlingEight":
                foreach (var h in DtSavTowerHints(viewer, m08sHowlingEightTowers)) yield return h;
                break;
        }
    }

    private IEnumerable<BozjaZone> M08SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "Teleporters":
                if (vSlot is >= 0 and < 64 && (m08sTeleBlockedMask & (1UL << vSlot)) != 0)
                {
                    for (var i = 0; i < m08sActiveTeleporters.Count; ++i)
                    {
                        var t = m08sActiveTeleporters[i];
                        if (SbExInCircle(viewer.Actor.Position, t, 1.5f))
                        {
                            yield return new("m08s/tele/block", rule.Component, default, M08STeleBlockCircle, t, 0f);
                            yield break;
                        }
                    }
                }
                break;
            case "GreatDivide" when m08sGreatDivide.Source != null && m08sGreatDivide.Target != null:
            {
                var src = m08sGreatDivide.Source;
                var targ = m08sGreatDivide.Target;
                var rot = DtSavAngleFromDir(targ.Actor.Position.X - src.Actor.Position.X, targ.Actor.Position.Z - src.Actor.Position.Z);
                if (!ReferenceEquals(targ, viewer))
                {
                    GeometryTemplate shape;
                    if (EwExTank(viewer))
                    {
                        var (dsin, dcos) = MathF.SinCos(rot);
                        shape = new SbExInvertedRectSdfTemplate(src.Actor.Position, dsin, dcos, 60f, 0f, 3f);
                    }
                    else
                        shape = M08SSharedDivideRect;
                    yield return new("m08s/divide", rule.Component, m08sGreatDivide.Activation, shape, src.Actor.Position, rot);
                }
                break;
            }
            case "StonefangBait":
                foreach (var z in EwExBaitNavigation(viewer, rule, m08sStonefangBaits, false)) yield return z;
                break;
            case "WindfangBait":
                foreach (var z in DtSavBaitStackNavigation(viewer, rule, m08sWindfangBaits)) yield return z;
                break;
            case "SovereignScar":
                foreach (var z in DtSavBaitStackNavigation(viewer, rule, m08sSovereignBaits)) yield return z;
                break;
            case "ReignsEnd":
                foreach (var z in DtSavBaitNavigation(viewer, rule, m08sReignsEndBaits, false)) yield return z;
                break;
            case "AeroIII" when m08sAeroKbs.Count != 0:
            {
                var act = m08sAeroKbs[0].Activation;
                if (!EwExIsKnockbackImmune(viewer, act))
                    yield return new("m08s/aero3/kb", rule.Component, act, new SbExInvertedCircleSdfTemplate(m08sAeroKbs[0].Origin, 4f), m08sAeroKbs[0].Origin, 0f);
                break;
            }
            case "ProwlingGale":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m08sProwlingTowers, "m08s/prowling")) yield return z;
                break;
            case "Gust":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m08sGustSpreads)) yield return z;
                break;
            case "WindsOfDecayTether":
                if (m08sAeroCasts != 1 || m08sWindsTethers.Any(t => ReferenceEquals(t.Player, viewer)) && EwExIsKnockbackImmune(viewer, m08sWindsTethers[0].Activation))
                {
                    foreach (var (enemy, player, act, _) in m08sWindsTethers)
                        if (ReferenceEquals(player, viewer) && !enemy.Actor.Dead)
                            yield return new("m08s/winds/stretch", rule.Component, act, new CircleTemplate(16f), enemy.Actor.Position, 0f);
                }
                break;
            case "WindsOfDecayBait":
                if (m08sAeroCasts == 1)
                {
                    foreach (var b in m08sWindsBaits)
                        if (ReferenceEquals(b.Target, viewer) && !EwExIsKnockbackImmune(viewer, b.Activation))
                        {
                            var dir = DtSavAngleFromDir(Center.X - b.Source.Actor.Position.X, Center.Z - b.Source.Actor.Position.Z);
                            yield return new("m08s/windsbait/kb", rule.Component, b.Activation, new DtSavInvertedConeSdfTemplate(Center, 4f, dir, 20f * MathConstants.DegToRad), Center, 0f);
                            break;
                        }
                }
                else
                    foreach (var z in EwExBaitNavigation(viewer, rule, m08sWindsBaits, false)) yield return z;
                break;
            case "TrackingTremors":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m08sTremorsStacks, [])) yield return z;
                break;
            case "StalkingStoneWind":
                foreach (var z in DtSavBaitStackNavigation(viewer, rule, m08sStalkingBaits)) yield return z;
                break;
            case "AlphaWindStone":
                foreach (var z in EwExBaitNavigation(viewer, rule, m08sAlphaBaits, false)) yield return z;
                break;
            case "HeavensearthSuspendedStone":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m08sHeavenStacks, m08sStoneSpreads)) yield return z;
                break;
            case "QuakeIII":
                foreach (var z in DtSavBaitStackNavigation(viewer, rule, m08sQuakeBaits)) yield return z;
                break;
            case "UltraviolentRay":
                if (m08sUltraBaits.Any(b => ReferenceEquals(b.Target, viewer)))
                {
                    var perPlat = new int[5];
                    var myPlat = -1;
                    for (var i = 0; i < m08sUltraBaits.Count; ++i)
                    {
                        var j = M08SFindPlatformIndex(m08sUltraBaits[i].Target.Actor.Position);
                        if (j >= 0)
                        {
                            ++perPlat[j];
                            if (ReferenceEquals(m08sUltraBaits[i].Target, viewer)) myPlat = j;
                        }
                    }
                    var act = m08sUltraBaits[0].Activation;
                    var loc = DungeonEncounter.QuantizedDungeonPosition(new Vector3(100f, 0f, 100f));
                    for (var i = 0; i < 5; ++i)
                        if (perPlat[i] > 1 || perPlat[i] == 1 && myPlat != i)
                            yield return new($"m08s/ultra/{i}", rule.Component, act, M08SUltraviolentRect, loc, DawntrailSavageCatalog.M08SEndPlatformAnglesDeg[i] * MathConstants.DegToRad);
                }
                break;
            case "ArenaChanges"
                or "WindfangStonefang"
                or "WolvesReignCircle"
                or "WolvesReignRect"
                or "WolvesReignConeCircle"
                or "BreathOfDecay"
                or "Towerfall"
                or "FangedCrossing"
                or "FangedCharge"
                or "Shadowchase"
                or "RoaringWind"
                or "WealOfStone"
                or "MoonbeamsBite"
                or "GleamingBeam"
                or "HerosBlow"
                or "TwofoldTempestVoidzone"
                or "ChampionsCircuit":
            {
                var idx = 0;
                foreach (var aoe in M08SVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"m08s/aoe/{rule.Component}/{idx++}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            }
            case "Twinbite":
                foreach (var z in DtSavBaitNavigation(viewer, rule, m08sTwinbiteBaits, false, virtualSourceOffset: true)) yield return z;
                break;
            case "HuntersHarvestBait":
                foreach (var z in EwExBaitNavigation(viewer, rule, m08sHarvestBaits, false)) yield return z;
                break;
            case "GeotemporalBlast":
                foreach (var z in EwExBaitNavigation(viewer, rule, m08sGeoBaits, true)) yield return z;
                break;
            case "AerotemporalBlast":
                foreach (var z in DtSavBaitStackNavigation(viewer, rule, m08sAeroBaits)) yield return z;
                break;
            case "ProwlingGaleP2":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m08sProwlingP2Towers, "m08s/prowlingp2")) yield return z;
                break;
            case "TwofoldTempestTetherAOE" when m08sTwofoldTethers.Count != 0:
                if (ReferenceEquals(m08sTwofoldTethers[0].Player, viewer))
                {
                    if (vSlot is >= 0 and < 64 && (m08sVulnMask & (1UL << vSlot)) == 0)
                        yield return new("m08s/twofold/away", rule.Component, default, M08STempestOut235, new Vector3(100f, 0f, 100f), 0f);
                }
                else
                    yield return new("m08s/twofold/tether", rule.Component, default, M08STempestRadius6, m08sTwofoldTethers[0].Player.Actor.Position, 0f);
                break;
            case "ProwlingGaleLast":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m08sProwlingLastTowers, "m08s/prowlinglast")) yield return z;
                break;
            case "HowlingEight":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m08sHowlingEightTowers, "m08s/howling8")) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> M08SDamage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "GreatDivide":
                foreach (var d in DtSavSharedTbDamage(m08sGreatDivide)) yield return d;
                break;
            case "StonefangBait":
                foreach (var d in EwExBaitDamage(m08sStonefangBaits, false, "Raidwide")) yield return d;
                break;
            case "WindfangBait":
                foreach (var d in DtSavBaitStackDamage(m08sWindfangBaits)) yield return d;
                break;
            case "SovereignScar":
                foreach (var d in DtSavBaitStackDamage(m08sSovereignBaits)) yield return d;
                break;
            case "ReignsEnd":
                foreach (var d in EwExBaitDamage(m08sReignsEndBaits, true, "Tankbuster")) yield return d;
                break;
            case "ProwlingGale":
                foreach (var d in DtSavTowerDamage(m08sProwlingTowers)) yield return d;
                break;
            case "Gust":
                foreach (var d in EwExUniformStackSpreadDamage([], m08sGustSpreads)) yield return d;
                break;
            case "WindsOfDecayBait" when m08sAeroCasts != 1:
                foreach (var d in EwExBaitDamage(m08sWindsBaits, false, "Raidwide")) yield return d;
                break;
            case "TrackingTremors":
                foreach (var d in EwExUniformStackSpreadDamage(m08sTremorsStacks, [])) yield return d;
                break;
            case "StalkingStoneWind":
                foreach (var d in DtSavBaitStackDamage(m08sStalkingBaits)) yield return d;
                break;
            case "AlphaWindStone":
                foreach (var d in EwExBaitDamage(m08sAlphaBaits, true, "Tankbuster")) yield return d;
                break;
            case "HeavensearthSuspendedStone":
                foreach (var d in EwExUniformStackSpreadDamage(m08sHeavenStacks, m08sStoneSpreads)) yield return d;
                break;
            case "QuakeIII":
                foreach (var d in DtSavBaitStackDamage(m08sQuakeBaits)) yield return d;
                break;
            case "Twinbite":
                foreach (var d in EwExBaitDamage(m08sTwinbiteBaits, true, "Tankbuster")) yield return d;
                break;
            case "HuntersHarvestBait":
                foreach (var d in EwExBaitDamage(m08sHarvestBaits, true, "Tankbuster")) yield return d;
                break;
            case "GeotemporalBlast":
                foreach (var d in EwExBaitDamage(m08sGeoBaits, true, "Tankbuster")) yield return d;
                break;
            case "AerotemporalBlast":
                foreach (var d in DtSavBaitStackDamage(m08sAeroBaits)) yield return d;
                break;
            case "ProwlingGaleP2":
                foreach (var d in DtSavTowerDamage(m08sProwlingP2Towers)) yield return d;
                break;
            case "ProwlingGaleLast":
                foreach (var d in DtSavTowerDamage(m08sProwlingLastTowers)) yield return d;
                break;
            case "HowlingEight":
                foreach (var d in DtSavTowerDamage(m08sHowlingEightTowers)) yield return d;
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> M08SMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "WolvesReignConeCircle")
        {
            foreach (var spot in M08SReignSafeSpots(viewer))
                yield return (viewer.Actor.Position, spot);
        }
        else if (rule.Component == "AeroIII" && m08sAeroKbs.Count != 0 && !EwExIsKnockbackImmune(viewer, m08sAeroKbs[0].Activation))
        {
            var delta = viewer.Actor.Position - m08sAeroKbs[0].Origin;
            var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            var dir = len > 1e-6f ? new Vector3(delta.X / len, 0f, delta.Z / len) : Vector3.Zero;
            yield return (viewer.Actor.Position, viewer.Actor.Position + 8f * dir);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M08SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "Teleporters":
                for (var i = 0; i < m08sActiveTeleporters.Count; ++i)
                    yield return (SbExMakeCast(rule, Primary!, M08STeleOutlineCircle, m08sActiveTeleporters[i], 0f, default), false);
                break;
            case "GreatDivide" when m08sGreatDivide.Source != null && m08sGreatDivide.Target != null && EwExTank(viewer):
            {
                var src = m08sGreatDivide.Source;
                var rot = DtSavAngleFromDir(m08sGreatDivide.Target.Actor.Position.X - src.Actor.Position.X,
                    m08sGreatDivide.Target.Actor.Position.Z - src.Actor.Position.Z);
                yield return (SbExMakeCast(rule, src, M08SSharedDivideRect, src.Actor.Position, rot, m08sGreatDivide.Activation), !ReferenceEquals(m08sGreatDivide.Target, viewer));
                break;
            }
            case "StonefangBait":
                foreach (var o in EwExBaitOutlines(viewer, rule, m08sStonefangBaits, false)) yield return o;
                break;
            case "WindfangBait":
                foreach (var o in DtSavBaitStackOutlines(viewer, rule, m08sWindfangBaits)) yield return o;
                break;
            case "WolvesReignConeCircle":
                foreach (var spot in M08SReignSafeSpots(viewer))
                    yield return (SbExMakeCast(rule, viewer, M08SReignSafeSpotOutline, spot, 0f, default), true);
                break;
            case "SovereignScar":
                foreach (var o in DtSavBaitStackOutlines(viewer, rule, m08sSovereignBaits)) yield return o;
                break;
            case "ReignsEnd":
                foreach (var o in EwExBaitOutlines(viewer, rule, m08sReignsEndBaits, false)) yield return o;
                break;
            case "ProwlingGale":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m08sProwlingTowers)) yield return o;
                break;
            case "Gust":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m08sGustSpreads)) yield return o;
                break;
            case "WindsOfDecayBait":
                foreach (var o in EwExBaitOutlines(viewer, rule, m08sWindsBaits, false)) yield return o;
                if (m08sAeroCasts != 2)
                    foreach (var b in m08sWindsBaits)
                        if (ReferenceEquals(b.Target, viewer) && !EwExIsKnockbackImmune(viewer, b.Activation))
                        {
                            var rot = DtSavAngleFromDir(Center.X - b.Source.Actor.Position.X, Center.Z - b.Source.Actor.Position.Z);
                            yield return (SbExMakeCast(rule, b.Source, M08SWindsBaitCone, Center, rot, b.Activation), true);
                            break;
                        }
                break;
            case "TrackingTremors":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m08sTremorsStacks, [])) yield return o;
                break;
            case "Adds" when EwExTank(viewer) && m08sAddsStonepack != 0 && vSlot is >= 0 and < 64:
            {
                var oid = (m08sAddsWindpack & (1UL << vSlot)) != 0 ? 0x4755u : 0x4756u;
                var orb = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == oid);
                if (orb != null)
                    yield return (SbExMakeCast(rule, orb, M08SOrbOutlineCircle, orb.Actor.Position, 0f, default), false);
                break;
            }
            case "EarthWindborneEnd" when vSlot is >= 0 and < 8 && m08sEndDebuffs[vSlot] is { Actor: not null } d:
            {
                var oid = d.Wind ? 0x4755u : 0x4756u;
                var orb = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == oid);
                if (orb != null)
                {
                    var rem = Math.Max(0d, (d.Expiration - Now).TotalSeconds);
                    yield return (SbExMakeCast(rule, orb, M08SOrbOutlineCircle, orb.Actor.Position, 0f, default), rem < 9d && m08sVulnMask == 0);
                }
                break;
            }
            case "StalkingStoneWind":
                foreach (var o in DtSavBaitStackOutlines(viewer, rule, m08sStalkingBaits)) yield return o;
                break;
            case "AlphaWindStone":
                foreach (var o in EwExBaitOutlines(viewer, rule, m08sAlphaBaits, false)) yield return o;
                break;
            case "HeavensearthSuspendedStone":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m08sHeavenStacks, m08sStoneSpreads)) yield return o;
                break;
            case "QuakeIII":
                foreach (var o in DtSavBaitStackOutlines(viewer, rule, m08sQuakeBaits)) yield return o;
                break;
            case "UltraviolentRay":
                foreach (var o in EwExBaitOutlines(viewer, rule, m08sUltraBaits, false, onlyShowOutlines: true)) yield return o;
                break;
            case "Twinbite":
                foreach (var o in EwExBaitOutlines(viewer, rule, m08sTwinbiteBaits, false)) yield return o;
                break;
            case "HuntersHarvestBait":
                foreach (var o in EwExBaitOutlines(viewer, rule, m08sHarvestBaits, false)) yield return o;
                break;
            case "GeotemporalBlast":
                foreach (var o in EwExBaitOutlines(viewer, rule, m08sGeoBaits, true)) yield return o;
                break;
            case "AerotemporalBlast":
                foreach (var o in DtSavBaitStackOutlines(viewer, rule, m08sAeroBaits)) yield return o;
                break;
            case "ProwlingGaleP2":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m08sProwlingP2Towers)) yield return o;
                break;
            case "TwofoldTempestTetherAOE" when m08sTwofoldTethers.Count != 0:
                yield return (SbExMakeCast(rule, m08sTwofoldTethers[0].Player, M08STempestRadius6, m08sTwofoldTethers[0].Player.Actor.Position, 0f, default), true);
                break;
            case "TwofoldTempestTetherVoidzone" when m08sTwofoldTethers.Count != 0 && ReferenceEquals(m08sTwofoldTethers[0].Player, viewer):
                yield return (SbExMakeCast(rule, viewer, M08STempestRadius9, viewer.Actor.Position, 0f, default), false);
                break;
            case "TwofoldTempestRect":
                foreach (var o in DtSavBaitStackOutlines(viewer, rule, M08SBuildTwofoldRectBaits(viewer), onlyShowOutlines: true)) yield return o;
                break;
            case "ProwlingGaleLast":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m08sProwlingLastTowers)) yield return o;
                break;
            case "HowlingEight":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m08sHowlingEightTowers)) yield return o;
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> M08SForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "WindsOfDecayTether")
        {
            foreach (var (enemy, player, _, tid) in m08sWindsTethers)
                if (ReferenceEquals(player, viewer) && !enemy.Actor.Dead)
                    yield return (enemy.Actor.Position, player.Actor.Position, tid == 1u);
        }
        else if (rule.Component == "TwofoldTempestTetherAOE" && m08sTwofoldTethers.Count != 0)
            yield return (m08sTwofoldTethers[0].Enemy.Actor.Position, m08sTwofoldTethers[0].Player.Actor.Position, false);
        else if (rule.Component == "LamentOfTheCloseDistant" && ViewerSlot(viewer) is >= 0 and < 8 and var vSlot
            && m08sLamentPartners[vSlot].Partner is { } partner)
            yield return (viewer.Actor.Position, partner.Actor.Position, false);
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M08SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "GreatDivide":
                foreach (var p in DtSavSharedTbImportantPlayers(m08sGreatDivide)) yield return p;
                break;
            case "Gust":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m08sGustSpreads)) yield return p;
                break;
            case "TrackingTremors":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m08sTremorsStacks, [])) yield return p;
                break;
            case "HeavensearthSuspendedStone":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m08sHeavenStacks, m08sStoneSpreads)) yield return p;
                break;
            case "LamentOfTheCloseDistant" when ViewerSlot(viewer) is >= 0 and < 8 and var vSlot && m08sLamentPartners[vSlot].Partner is { } p:
                yield return (p, true, null);
                break;
        }
    }

    private IEnumerable<string> M08SGlobalHints(BozjaRule rule)
    {
        if (rule.Component == "Twinbite" && m08sTwinbiteBaits.Any(b => !b.Source.Actor.Dead))
            yield return "Tankbuster cleave";
        else if (rule.Component == "GeotemporalBlast" && m08sGeoBaits.Any(b => !b.Source.Actor.Dead))
            yield return "Tankbuster cleave";
    }
}
