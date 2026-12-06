using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsTEA => Definition == ShadowbringersUltimateCatalog.TEA;

    private BozjaActor? teaLiquidHand;
    private BozjaActor? teaBruteJustice;
    private BozjaActor? teaCruiseChaser;
    private BozjaActor? teaAlexPrime;
    private readonly List<BozjaActor> teaTrueHearts = [];
    private BozjaActor? teaPerfectAlex;

    internal BozjaActor? TeaBossP1() => Primary is { Destroyed: false } p ? p : null;
    internal BozjaActor? TeaLiquidHand() => teaLiquidHand;
    internal BozjaActor? TeaBruteJustice() => teaBruteJustice;
    internal BozjaActor? TeaCruiseChaser() => teaCruiseChaser;
    internal BozjaActor? TeaAlexPrime() => teaAlexPrime;
    internal BozjaActor? TeaTrueHeart() => teaTrueHearts.Count != 0 ? teaTrueHearts[0] : null;
    internal BozjaActor? TeaPerfectAlex() => teaPerfectAlex;

    // Frame timing for TrueHeart LastFrameMovement
    private DateTime teaPrevNow;
    private float teaDt;

    // P1 state
    internal int TeaP1FluidSwingCasts { get; private set; }
    internal int TeaP1TornadoVisCasters => Casts.Count(c => c.Rule.Component == "P1ProteanWaveTornadoVisCast");
    internal int TeaP1TornadoInvisCasts { get; private set; }
    private readonly List<BozjaActor> teaDolls = [];
    private readonly BozjaActor?[] teaDollsBySlot = new BozjaActor?[8];
    private bool teaHaveDollAssignments;
    private readonly HashSet<ulong> teaDollExhaustsDone = [];
    internal int TeaJagdDollExhausts { get; private set; }
    internal bool TeaJagdDollsActive => teaDolls.Any(d => !d.Destroyed && d.Actor.Targetable && !d.Actor.Dead);
    internal int TeaHandOfPainCasts { get; private set; }
    internal bool TeaHandPartingPrayerResolved { get; private set; }
    internal int TeaLiquidInvisFixedCasts { get; private set; }
    internal int TeaSplashCasts { get; private set; }
    internal bool TeaThrottleApplied { get; private set; }
    private ulong teaThrottleMask;

    // P2 & Shared LimitCut / ApocalypticRay state
    private enum TeaLimitCutState { Teleport, Alpha, Blasty }
    private readonly int[] teaPlayerOrder = new int[64];
    private TeaLimitCutState teaLcNextState;
    private BozjaActor? teaLcChaser;
    private Vector3 teaLcPrevPos;
    internal int TeaP2LimitCutCasts { get; private set; }
    internal int TeaP3LimitCutCasts { get; private set; }

    private float teaHawkStartingDirRad;
    private bool teaHawkDirSet;
    internal int TeaHawkIntermissionCasts { get; private set; }
    internal int TeaJKickCasts { get; private set; }
    internal int TeaChakramCasts { get; private set; }
    internal int TeaHawkP2Casts { get; private set; }
    internal int TeaPhotonCasts { get; private set; }

    internal int TeaNisiShowPassHint;
    internal int TeaNisiNumActive { get; private set; }
    private int teaNisiNumApps;
    private readonly int[] teaNisiPartners = new int[64];
    private readonly int[] teaNisiCurrent = new int[64]; // 0=None,1=Alpha,2=Beta,3=Gamma,4=Delta
    private readonly int[] teaNisiJudgments = new int[64];

    internal bool TeaWaterLightningImminent;
    private ulong teaForbiddenWater;
    private ulong teaForbiddenLightning;
    private readonly List<EwExStackEntry> teaWaterLightningStacks = [];

    private readonly List<BozjaCast> teaChakramAoes = [];
    private readonly List<BozjaActor> teaLiquidRage = [];
    private readonly List<(Vector3 Origin, DateTime MinActivation)> teaEarthBaitedWatch = [];
    internal bool TeaEarthMissileBaitedHaveCasters => Casts.Any(c => c.Rule.Component == "P2EarthMissileBaited");
    private readonly List<(Vector3 Origin, DateTime MinActivation)> teaEarthIceWatch = [];
    internal bool TeaEarthMissileIceHasSources => teaEarthIceActive.Count > 0;
    private readonly List<BozjaActor> teaEarthIceActive = [];

    private readonly List<EwExStackEntry> teaP2EnumStacks = [];
    private readonly List<EwExSpreadEntry> teaP2IceSpreads = [];
    internal bool TeaEnumerationActive => teaP2EnumStacks.Count > 0 || teaP2IceSpreads.Count > 0;

    private readonly List<Vector3> teaHiddenMines = [];
    internal int TeaHiddenMineCasters => Casts.Count(c => c.Rule.Component == "P2HiddenMinefield");
    private BozjaActor? teaFlarethrowerSource;
    private ulong teaFlarethrowerForbidden;
    internal int TeaP2FlarethrowerCasts { get; private set; }

    private readonly Dictionary<ulong, int> teaPlasmaParryStates = []; // bitmask: 1=Front,2=Back,4=Left,8=Right

    private readonly BozjaSight teaPropellerSight = new();

    private BozjaActor? teaDoubleRocketSource;
    private DateTime teaDoubleRocketAct;

    private BozjaActor? teaSuperJumpSource;
    internal int TeaSuperJumpCasts { get; private set; }

    internal BozjaActor? TeaP2ApocalypticSource { get; private set; }
    private float teaP2ApocRot;
    private DateTime teaP2ApocAct;
    internal int TeaP2ApocalypticCasts { get; private set; }

    // P3 state
    internal bool TeaTemporalFrozen { get; private set; }
    private readonly int[] teaTemporalMechanics = new int[64]; // 0=None, 1=AvoidDamage, 2=StayClose, 3=StayFar
    internal int TeaP3StasisCasts { get; private set; }
    private readonly List<EwExBait> teaChasteningBaits = [];
    internal int TeaDivineSpearCasts { get; private set; }

    private readonly List<BozjaActor> teaPlasmaspheres = [];
    private readonly BozjaActor?[] teaSphereTethers = new BozjaActor?[64];
    private readonly Vector3[] teaInception1Spots = new Vector3[64];
    internal bool TeaAllSpheresSpawned => teaPlasmaspheres.Count == 4;
    internal bool TeaCrystalsDone { get; private set; }
    private readonly List<BozjaCast> teaTetrashatterAoes = [];

    private int teaInception2Aetheroplasms;
    private int teaInception2Tetrashatters;
    private ulong teaInception2Taken;
    private ulong teaInception2Forbidden;
    internal int TeaInception2Casts { get; private set; }

    private BozjaCast? teaInception3SacramentAoe;
    private Vector3 teaInception3InitialBossPos;
    private DateTime teaInception3Activation;
    internal int TeaInception3SacramentCasts { get; private set; }

    private Vector3[]? teaInception3EarlySpots;
    private BozjaActor? teaInception3SharedSentence;
    private ulong teaInception3AvoidMask;
    private ulong teaInception3TetherMask;
    private bool teaInception3DebuffsInited;

    private List<Vector3>[]? teaInception4Spots;
    internal int TeaInception4CleavesCasts { get; private set; }

    internal int TeaWormholeNumSoaks { get; private set; }
    private bool teaWormholeChakramsDone;
    private readonly List<Vector3> teaWormholes = [];

    internal BozjaActor? TeaP3ApocalypticSource { get; private set; }
    private float teaP3ApocRot;
    private DateTime teaP3ApocAct;
    internal int TeaP3ApocalypticCasts { get; private set; }

    private readonly List<EwExStackEntry> teaIncineratingStacks = [];
    private ulong teaWormholeEnumTargets;
    private DateTime teaWormholeEnumAct;
    private readonly List<EwExStackEntry> teaWormholeEnumStacks = [];
    internal bool TeaWormholeEnumActive => teaWormholeEnumStacks.Count > 0;
    internal int TeaDivineJudgmentCasts { get; private set; }

    // P4 state
    private readonly int[] teaFinalWordDebuffs = new int[64]; // 0=None,1=LightBeacon,2=LightFollow,3=DarkBeacon,4=DarkFollow
    private BozjaActor? teaFinalWordLightBeacon;
    private BozjaActor? teaFinalWordDarkBeacon;
    internal bool TeaFinalWordDone { get; private set; }

    private int teaFinalWordFirstReq; // 0=None,1=Move,2=Stay
    private readonly (int Req, DateTime Act)[] teaFinalWordStates = new (int, DateTime)[64];

    private readonly List<EwExSpreadEntry> teaP4OptSpreads = [];
    private readonly List<EwExStackEntry> teaP4OptStacks = [];
    internal bool TeaP4OpticalActive => teaP4OptSpreads.Count > 0 || teaP4OptStacks.Count > 0;

    private BozjaActor? teaCapitalPunishmentSource;
    private DateTime teaCapitalPunishmentAct;
    internal int TeaCapitalPunishmentCasts { get; private set; }
    private readonly List<EwExBait> teaOrdainedPunishBaits = [];

    private readonly ulong[] teaFateProjections = new ulong[64];
    private int TeaProjectionOwner(ulong proj) => Array.IndexOf(teaFateProjections, proj);

    private int teaAlphaFirstReq;
    private int teaAlphaSecondReq;
    private readonly (int Req, DateTime Act)[] teaAlphaStates = new (int, DateTime)[64];
    internal int TeaAlphaMotionCasts { get; private set; }

    private readonly int[] teaAlphaDebuffs = new int[64]; // 0=None,1=Defamation,2=SharedSentence,3=AggravatedAssault
    private ulong teaAlphaAvoidMask;
    private readonly List<EwExSpreadEntry> teaAlphaSpreads = [];
    private readonly List<EwExStackEntry> teaAlphaStacks = [];

    private readonly List<(BozjaActor Caster, DateTime Act)> teaAlphaSacramentCasters = [];
    private Vector3[]? teaAlphaSacramentSpots;
    internal int TeaAlphaSacramentCasts { get; private set; }

    private readonly int[] teaBetaColors = new int[64]; // 0=Unknown,1=Light,2=Dark
    private readonly int[] teaBetaDebuffs = new int[64];
    private readonly int[] teaBetaFarTethers = [-1, -1];
    private readonly int[] teaBetaNearTethers = [-1, -1];
    private int teaBetaSharedSentence = -1;
    private BozjaActor? teaBetaLightBeacon;
    private BozjaActor? teaBetaDarkBeacon;
    internal bool TeaBetaDebuffsDone { get; private set; }

    internal bool TeaBetaJumpShow;
    private readonly List<BozjaActor> teaBetaJumpers = [];
    internal int TeaBetaJumpCasts { get; private set; }

    private int teaBetaOptMech; // 0=Unknown,1=Stack,2=Spread
    private readonly List<BozjaActor> teaBetaOptStackTargets = [];
    private readonly List<EwExSpreadEntry> teaBetaOptSpreads = [];
    private readonly List<EwExStackEntry> teaBetaOptStacks = [];
    internal bool TeaBetaOpticalDone { get; private set; }

    internal bool TeaBetaDonutShow;
    private BozjaActor? teaBetaDonutCaster;
    internal int TeaBetaDonutCasts { get; private set; }

    private readonly List<(BozjaCast Cast, bool Danger)> teaAlmightyAoes = [];
    internal bool TeaAlmightyActive => teaAlmightyAoes.Count > 0;
    private readonly List<EwExStackEntry> teaGraceStacks = [];

    private readonly List<(Vector3 Pos, DateTime Act)> teaPrisonTowers = [];
    internal int TeaNumPrisons { get; private set; }

    private void ClearTeaState()
    {
        StormbloodUltimatePhase = 0;
        teaLiquidHand = null; teaBruteJustice = null; teaCruiseChaser = null;
        teaAlexPrime = null; teaTrueHearts.Clear(); teaPerfectAlex = null;
        teaPrevNow = default; teaDt = 0f;
        ClearTeaPhaseComponents();
    }

    private void ClearTeaPhaseComponents()
    {
        TeaP1FluidSwingCasts = 0; TeaP1TornadoInvisCasts = 0;
        teaDolls.Clear(); Array.Clear(teaDollsBySlot); teaHaveDollAssignments = false;
        teaDollExhaustsDone.Clear(); TeaJagdDollExhausts = 0;
        TeaHandOfPainCasts = 0; TeaHandPartingPrayerResolved = false;
        TeaLiquidInvisFixedCasts = 0; TeaSplashCasts = 0;
        TeaThrottleApplied = false; teaThrottleMask = 0;

        Array.Clear(teaPlayerOrder); teaLcNextState = TeaLimitCutState.Teleport;
        teaLcChaser = null; teaLcPrevPos = default;
        TeaP2LimitCutCasts = 0; TeaP3LimitCutCasts = 0;
        teaHawkStartingDirRad = 0f; teaHawkDirSet = false;
        TeaHawkIntermissionCasts = 0; TeaJKickCasts = 0; TeaChakramCasts = 0;
        TeaHawkP2Casts = 0; TeaPhotonCasts = 0;

        TeaNisiShowPassHint = 0; TeaNisiNumActive = 0; teaNisiNumApps = 0;
        Array.Fill(teaNisiPartners, -1);
        Array.Clear(teaNisiCurrent); Array.Clear(teaNisiJudgments);

        TeaWaterLightningImminent = false; teaForbiddenWater = 0; teaForbiddenLightning = 0;
        teaWaterLightningStacks.Clear();
        teaChakramAoes.Clear(); teaLiquidRage.Clear();
        teaEarthBaitedWatch.Clear(); teaEarthIceWatch.Clear(); teaEarthIceActive.Clear();
        teaP2EnumStacks.Clear(); teaP2IceSpreads.Clear();
        teaHiddenMines.Clear();
        teaFlarethrowerSource = null; teaFlarethrowerForbidden = 0; TeaP2FlarethrowerCasts = 0;
        teaPlasmaParryStates.Clear();
        teaPropellerSight.Origin = null; teaPropellerSight.Casters.Clear(); teaPropellerSight.Safezones.Clear();
        teaDoubleRocketSource = null; teaDoubleRocketAct = default;
        teaSuperJumpSource = null; TeaSuperJumpCasts = 0;
        TeaP2ApocalypticSource = null; teaP2ApocRot = 0f; teaP2ApocAct = default; TeaP2ApocalypticCasts = 0;

        TeaTemporalFrozen = false; Array.Clear(teaTemporalMechanics); TeaP3StasisCasts = 0;
        teaChasteningBaits.Clear(); TeaDivineSpearCasts = 0;
        teaPlasmaspheres.Clear(); Array.Clear(teaSphereTethers); Array.Clear(teaInception1Spots);
        TeaCrystalsDone = false; teaTetrashatterAoes.Clear();
        teaInception2Aetheroplasms = 0; teaInception2Tetrashatters = 0;
        teaInception2Taken = 0; teaInception2Forbidden = 0; TeaInception2Casts = 0;
        teaInception3SacramentAoe = null; teaInception3InitialBossPos = default;
        teaInception3Activation = default; TeaInception3SacramentCasts = 0;
        teaInception3EarlySpots = null; teaInception3SharedSentence = null;
        teaInception3AvoidMask = 0; teaInception3TetherMask = 0; teaInception3DebuffsInited = false;
        teaInception4Spots = null; TeaInception4CleavesCasts = 0;
        TeaWormholeNumSoaks = 0; teaWormholeChakramsDone = false; teaWormholes.Clear();
        TeaP3ApocalypticSource = null; teaP3ApocRot = 0f; teaP3ApocAct = default; TeaP3ApocalypticCasts = 0;
        teaIncineratingStacks.Clear();
        teaWormholeEnumTargets = 0; teaWormholeEnumAct = default; teaWormholeEnumStacks.Clear();
        TeaDivineJudgmentCasts = 0;

        Array.Clear(teaFinalWordDebuffs); teaFinalWordLightBeacon = null; teaFinalWordDarkBeacon = null;
        TeaFinalWordDone = false; teaFinalWordFirstReq = 0; Array.Clear(teaFinalWordStates);
        teaP4OptSpreads.Clear(); teaP4OptStacks.Clear();
        teaCapitalPunishmentSource = null; teaCapitalPunishmentAct = default; TeaCapitalPunishmentCasts = 0;
        teaOrdainedPunishBaits.Clear();
        Array.Clear(teaFateProjections);
        teaAlphaFirstReq = 0; teaAlphaSecondReq = 0; Array.Clear(teaAlphaStates); TeaAlphaMotionCasts = 0;
        Array.Clear(teaAlphaDebuffs); teaAlphaAvoidMask = 0; teaAlphaSpreads.Clear(); teaAlphaStacks.Clear();
        teaAlphaSacramentCasters.Clear(); teaAlphaSacramentSpots = null; TeaAlphaSacramentCasts = 0;
        Array.Clear(teaBetaColors); Array.Clear(teaBetaDebuffs);
        teaBetaFarTethers[0] = teaBetaFarTethers[1] = -1;
        teaBetaNearTethers[0] = teaBetaNearTethers[1] = -1;
        teaBetaSharedSentence = -1; teaBetaLightBeacon = null; teaBetaDarkBeacon = null; TeaBetaDebuffsDone = false;
        TeaBetaJumpShow = false; teaBetaJumpers.Clear(); TeaBetaJumpCasts = 0;
        teaBetaOptMech = 0; teaBetaOptStackTargets.Clear(); teaBetaOptSpreads.Clear(); teaBetaOptStacks.Clear(); TeaBetaOpticalDone = false;
        TeaBetaDonutShow = false; teaBetaDonutCaster = null; TeaBetaDonutCasts = 0;
        teaAlmightyAoes.Clear(); teaGraceStacks.Clear();
        teaPrisonTowers.Clear(); TeaNumPrisons = 0;
    }

    private void ActivateTeaRule(string name)
    {
        switch (name)
        {
            case "P1FluidSwing":
            case "P1FluidStrike":
                TeaP1FluidSwingCasts = 0;
                break;
            case "P1ProteanWaveTornadoInvis":
                TeaP1TornadoInvisCasts = 0;
                break;
            case "P1ProteanWaveLiquidInvisFixed":
                TeaLiquidInvisFixedCasts = 0;
                break;
            case "P1HandOfPartingPrayer":
                TeaHandPartingPrayerResolved = false;
                break;
            case "P1Splash":
                TeaSplashCasts = 0;
                break;
            case "P1Throttle":
                TeaThrottleApplied = false; teaThrottleMask = 0;
                break;
            case "P2IntermissionLimitCut":
                Array.Clear(teaPlayerOrder); teaLcNextState = TeaLimitCutState.Teleport;
                teaLcChaser = null; teaLcPrevPos = default; TeaP2LimitCutCasts = 0;
                break;
            case "P3WormholeLimitCut":
                Array.Clear(teaPlayerOrder); teaLcNextState = TeaLimitCutState.Teleport;
                teaLcChaser = null; teaLcPrevPos = default; TeaP3LimitCutCasts = 0;
                break;
            case "P2IntermissionHawkBlaster":
                teaHawkStartingDirRad = 0f; teaHawkDirSet = false; TeaHawkIntermissionCasts = 0;
                break;
            case "P2JKick": TeaJKickCasts = 0; break;
            case "P2EyeOfTheChakram": TeaChakramCasts = 0; teaChakramAoes.Clear(); break;
            case "P2HawkBlasterOpticalSight": TeaHawkP2Casts = 0; break;
            case "P2Photon": TeaPhotonCasts = 0; break;
            case "P2Nisi":
                TeaNisiShowPassHint = 0; TeaNisiNumActive = 0; teaNisiNumApps = 0;
                Array.Fill(teaNisiPartners, -1);
                Array.Clear(teaNisiCurrent); Array.Clear(teaNisiJudgments);
                break;
            case "P2CompressedWaterLightning":
                TeaWaterLightningImminent = false; teaForbiddenWater = 0; teaForbiddenLightning = 0;
                teaWaterLightningStacks.Clear();
                break;
            case "P2EarthMissileBaited": teaEarthBaitedWatch.Clear(); break;
            case "P2EarthMissileIce": teaEarthIceWatch.Clear(); teaEarthIceActive.Clear(); break;
            case "P2Enumeration": teaP2EnumStacks.Clear(); teaP2IceSpreads.Clear(); break;
            case "P2HiddenMinefield": teaHiddenMines.Clear(); break;
            case "P2Flarethrower": teaFlarethrowerSource = null; teaFlarethrowerForbidden = 0; TeaP2FlarethrowerCasts = 0; break;
            case "P2PlasmaShield": teaPlasmaParryStates.Clear(); break;
            case "P2PropellerWind":
                teaPropellerSight.Origin = null; teaPropellerSight.Casters.Clear(); teaPropellerSight.Safezones.Clear();
                break;
            case "P2DoubleRocketPunch": teaDoubleRocketSource = null; teaDoubleRocketAct = default; break;
            case "P2SuperJump": teaSuperJumpSource = null; TeaSuperJumpCasts = 0; break;
            case "P2ApocalypticRay": TeaP2ApocalypticSource = null; TeaP2ApocalypticCasts = 0; break;
            case "P3TemporalStasis": TeaTemporalFrozen = false; Array.Clear(teaTemporalMechanics); TeaP3StasisCasts = 0; break;
            case "P3ChasteningHeat": teaChasteningBaits.Clear(); break;
            case "P3DivineSpear": TeaDivineSpearCasts = 0; break;
            case "P3Inception1":
                teaPlasmaspheres.Clear(); Array.Clear(teaSphereTethers); Array.Clear(teaInception1Spots);
                TeaCrystalsDone = false;
                break;
            case "P3Tetrashatter": teaTetrashatterAoes.Clear(); break;
            case "P3Inception2":
                teaInception2Aetheroplasms = 0; teaInception2Tetrashatters = 0;
                teaInception2Taken = 0; teaInception2Forbidden = 0;
                foreach (var (slot, p) in SbExLivingParty(false))
                    if (slot is >= 0 and < 64 && !AlthykTank(p)) teaInception2Forbidden |= 1UL << slot;
                TeaInception2Casts = 0;
                break;
            case "P3Inception3Sacrament":
                teaInception3SacramentAoe = null; teaInception3InitialBossPos = default;
                teaInception3Activation = default; TeaInception3SacramentCasts = 0;
                break;
            case "P3Inception3EarlyHints": teaInception3EarlySpots = null; break;
            case "P3Inception3Debuffs":
                teaInception3SharedSentence = null; teaInception3AvoidMask = 0;
                teaInception3TetherMask = 0; teaInception3DebuffsInited = false;
                break;
            case "P3Inception4Hints": teaInception4Spots = null; break;
            case "P3Inception4Cleaves": TeaInception4CleavesCasts = 0; break;
            case "P3WormholeRepentance": TeaWormholeNumSoaks = 0; teaWormholeChakramsDone = false; teaWormholes.Clear(); break;
            case "P3ApocalypticRay": TeaP3ApocalypticSource = null; TeaP3ApocalypticCasts = 0; break;
            case "P3WormholeIncineratingHeat": teaIncineratingStacks.Clear(); break;
            case "P3WormholeEnumeration": teaWormholeEnumTargets = 0; teaWormholeEnumAct = default; teaWormholeEnumStacks.Clear(); break;
            case "P3DivineJudgmentRaidwide": TeaDivineJudgmentCasts = 0; break;
            case "P4FinalWordDebuffs":
                Array.Clear(teaFinalWordDebuffs); teaFinalWordLightBeacon = null; teaFinalWordDarkBeacon = null;
                TeaFinalWordDone = false;
                break;
            case "P4FinalWordStillnessMotion": teaFinalWordFirstReq = 0; Array.Clear(teaFinalWordStates); break;
            case "P4OpticalSight": teaP4OptSpreads.Clear(); teaP4OptStacks.Clear(); break;
            case "P4OrdainedCapitalPunishment": teaCapitalPunishmentSource = null; teaCapitalPunishmentAct = default; TeaCapitalPunishmentCasts = 0; break;
            case "P4OrdainedPunishment": teaOrdainedPunishBaits.Clear(); break;
            case "P4FateProjection": Array.Clear(teaFateProjections); break;
            case "P4FateCalibrationAlphaStillnessMotion":
                teaAlphaFirstReq = 0; teaAlphaSecondReq = 0; Array.Clear(teaAlphaStates); TeaAlphaMotionCasts = 0;
                break;
            case "P4FateCalibrationAlphaDebuffs":
                Array.Clear(teaAlphaDebuffs); teaAlphaAvoidMask = 0; teaAlphaSpreads.Clear(); teaAlphaStacks.Clear();
                break;
            case "P4FateCalibrationAlphaSacrament":
                teaAlphaSacramentCasters.Clear(); teaAlphaSacramentSpots = null; TeaAlphaSacramentCasts = 0;
                break;
            case "P4FateCalibrationBetaDebuffs":
                Array.Clear(teaBetaColors); Array.Clear(teaBetaDebuffs);
                teaBetaFarTethers[0] = teaBetaFarTethers[1] = -1;
                teaBetaNearTethers[0] = teaBetaNearTethers[1] = -1;
                teaBetaSharedSentence = -1; teaBetaLightBeacon = null; teaBetaDarkBeacon = null;
                TeaBetaDebuffsDone = false;
                break;
            case "P4FateCalibrationBetaJJump": TeaBetaJumpShow = false; teaBetaJumpers.Clear(); TeaBetaJumpCasts = 0; break;
            case "P4FateCalibrationBetaOpticalSight":
                teaBetaOptMech = 0; teaBetaOptStackTargets.Clear(); teaBetaOptSpreads.Clear(); teaBetaOptStacks.Clear();
                TeaBetaOpticalDone = false;
                break;
            case "P4FateCalibrationBetaRadiantSacrament": TeaBetaDonutShow = false; teaBetaDonutCaster = null; TeaBetaDonutCasts = 0; break;
            case "P4AlmightyJudgment": teaAlmightyAoes.Clear(); break;
            case "P4IrresistibleGrace": teaGraceStacks.Clear(); break;
            case "P4TemporalPrison": teaPrisonTowers.Clear(); TeaNumPrisons = 0; break;
        }
    }

    private void ClearTeaComponent(string name)
    {
        switch (name)
        {
            case "P1FluidSwing": TeaP1FluidSwingCasts = 0; break;
            case "P1ProteanWaveTornadoInvis": TeaP1TornadoInvisCasts = 0; break;
            case "P1HandOfPartingPrayer": TeaHandPartingPrayerResolved = false; break;
            case "P1ProteanWaveLiquidInvisFixed": TeaLiquidInvisFixedCasts = 0; break;
            case "P1Splash": TeaSplashCasts = 0; break;
            case "P1Throttle": TeaThrottleApplied = false; teaThrottleMask = 0; break;
            case "P2IntermissionLimitCut":
            case "P3WormholeLimitCut":
                Array.Clear(teaPlayerOrder); teaLcNextState = TeaLimitCutState.Teleport; teaLcChaser = null; break;
            case "P2IntermissionHawkBlaster": TeaHawkIntermissionCasts = 0; teaHawkDirSet = false; break;
            case "P2EyeOfTheChakram": teaChakramAoes.Clear(); break;
            case "P2CompressedWaterLightning": teaWaterLightningStacks.Clear(); TeaWaterLightningImminent = false; break;
            case "P2EarthMissileBaited": teaEarthBaitedWatch.Clear(); break;
            case "P2EarthMissileIce": teaEarthIceWatch.Clear(); teaEarthIceActive.Clear(); break;
            case "P2Enumeration": teaP2EnumStacks.Clear(); teaP2IceSpreads.Clear(); break;
            case "P2HiddenMinefield": teaHiddenMines.Clear(); break;
            case "P2Flarethrower": teaFlarethrowerSource = null; teaFlarethrowerForbidden = 0; break;
            case "P2PlasmaShield": teaPlasmaParryStates.Clear(); break;
            case "P2PropellerWind": teaPropellerSight.Origin = null; teaPropellerSight.Casters.Clear(); teaPropellerSight.Safezones.Clear(); break;
            case "P2DoubleRocketPunch": teaDoubleRocketSource = null; break;
            case "P2SuperJump": teaSuperJumpSource = null; break;
            case "P2ApocalypticRay": TeaP2ApocalypticSource = null; break;
            case "P3TemporalStasis": Array.Clear(teaTemporalMechanics); TeaTemporalFrozen = false; break;
            case "P3ChasteningHeat": teaChasteningBaits.Clear(); break;
            case "P3Inception1": teaPlasmaspheres.Clear(); Array.Clear(teaSphereTethers); Array.Clear(teaInception1Spots); break;
            case "P3Tetrashatter": teaTetrashatterAoes.Clear(); break;
            case "P3Inception2": teaInception2Forbidden = 0; break;
            case "P3Inception3Sacrament": teaInception3SacramentAoe = null; break;
            case "P3Inception3EarlyHints": teaInception3EarlySpots = null; break;
            case "P3Inception3Debuffs": teaInception3SharedSentence = null; teaInception3AvoidMask = 0; teaInception3TetherMask = 0; teaInception3DebuffsInited = false; break;
            case "P3Inception4Hints": teaInception4Spots = null; break;
            case "P3WormholeRepentance": teaWormholes.Clear(); break;
            case "P3ApocalypticRay": TeaP3ApocalypticSource = null; break;
            case "P3WormholeIncineratingHeat": teaIncineratingStacks.Clear(); break;
            case "P3WormholeEnumeration": teaWormholeEnumStacks.Clear(); teaWormholeEnumTargets = 0; break;
            case "P4FinalWordDebuffs": Array.Clear(teaFinalWordDebuffs); TeaFinalWordDone = true; break;
            case "P4FinalWordStillnessMotion": Array.Clear(teaFinalWordStates); break;
            case "P4OpticalSight": teaP4OptSpreads.Clear(); teaP4OptStacks.Clear(); break;
            case "P4OrdainedCapitalPunishment": teaCapitalPunishmentSource = null; break;
            case "P4OrdainedPunishment": teaOrdainedPunishBaits.Clear(); break;
            case "P4FateCalibrationAlphaStillnessMotion": Array.Clear(teaAlphaStates); break;
            case "P4FateCalibrationAlphaDebuffs": teaAlphaSpreads.Clear(); teaAlphaStacks.Clear(); break;
            case "P4FateCalibrationAlphaSacrament": teaAlphaSacramentCasters.Clear(); teaAlphaSacramentSpots = null; break;
            case "P4FateCalibrationBetaDebuffs": TeaBetaDebuffsDone = true; Array.Clear(teaBetaDebuffs); break;
            case "P4FateCalibrationBetaJJump": TeaBetaJumpShow = false; teaBetaJumpers.Clear(); break;
            case "P4FateCalibrationBetaOpticalSight": teaBetaOptSpreads.Clear(); teaBetaOptStacks.Clear(); break;
            case "P4FateCalibrationBetaRadiantSacrament": TeaBetaDonutShow = false; teaBetaDonutCaster = null; break;
            case "P4AlmightyJudgment": teaAlmightyAoes.Clear(); break;
            case "P4IrresistibleGrace": teaGraceStacks.Clear(); break;
            case "P4TemporalPrison": teaPrisonTowers.Clear(); break;
        }
    }

    internal void TeaApplyAlphaNextRequirement()
    {
        var req = TeaAlphaMotionCasts switch { 0 => teaAlphaFirstReq, 1 => teaAlphaSecondReq, _ => 0 };
        Array.Fill(teaAlphaStates, (req, Now.AddSeconds(4.1d)));
    }

    internal void TeaShowBetaOptical()
    {
        teaBetaOptSpreads.Clear(); teaBetaOptStacks.Clear();
        if (teaBetaOptMech == 1)
        {
            var act = Now.AddSeconds(6.1d);
            foreach (var t in teaBetaOptStackTargets)
                teaBetaOptStacks.Add(new(t, 6f, act, 4, 4, 0));
        }
        else if (teaBetaOptMech == 2)
        {
            var act = Now.AddSeconds(6.1d);
            foreach (var (_, p) in SbExLivingParty(false))
                teaBetaOptSpreads.Add(new(p, 6f, act));
        }
    }

    private void ObserveTeaActorCreated(BozjaActor actor)
    {
        switch (actor.Actor.Oid)
        {
            case 0x2C49u when !teaLiquidRage.Contains(actor):
                teaLiquidRage.Add(actor);
                break;
            case 0x2C4Du when SbUltHas("P2EyeOfTheChakram") && SbUltRule("P2EyeOfTheChakram") is { } chkRule:
                teaChakramAoes.Add(EwExMakeCast(chkRule, actor, ShadowbringersUltimateCatalog.TeaChakramRect,
                    SbExQuantized(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(7.9d)));
                break;
            case 0x1E958Cu:
                for (var i = 0; i < teaEarthBaitedWatch.Count; ++i)
                {
                    if (DistanceSquared(teaEarthBaitedWatch[i].Origin, actor.Actor.Position) <= 4f)
                    {
                        teaEarthBaitedWatch.RemoveAt(i);
                        break;
                    }
                }
                break;
            case 0x1E958Du or 0x1E958Eu:
                for (var i = 0; i < teaEarthIceWatch.Count; ++i)
                {
                    if (DistanceSquared(teaEarthIceWatch[i].Origin, actor.Actor.Position) <= 4f)
                    {
                        teaEarthIceWatch.RemoveAt(i);
                        break;
                    }
                }
                if (!teaEarthIceActive.Contains(actor))
                    teaEarthIceActive.Add(actor);
                break;
            case 0x2C4Fu:
                teaPlasmaParryStates[actor.Actor.Id] = 0x2 | 0x4 | 0x8; // Left | Right | Back
                break;
            case 0x2C54u when SbUltHas("P3Tetrashatter") && SbUltRule("P3Tetrashatter") is { } crystalRule:
                teaTetrashatterAoes.Add(EwExMakeCast(crystalRule, actor, ShadowbringersUltimateCatalog.TeaCircle21,
                    SbExQuantized(actor.Actor.Position), 0f, Now.AddSeconds(5.3d)));
                break;
            case 0x1EA1DFu when SbUltHas("P3WormholeRepentance"):
                teaWormholes.Add(actor.Actor.Position);
                break;
        }
    }

    private void ObserveTeaActorBecameTargetable(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x2C4Au && !teaDolls.Contains(actor))
        {
            teaDolls.Add(actor);
            if (teaDolls.Count == 4)
                TeaAssignDolls();
        }
    }

    private void TeaAssignDolls()
    {
        if (teaLiquidRage.Count == 0 || teaDolls.Count < 4) return;
        // TEAConfig default P1DollAssignments: R2->0 (NW), R1->1 (NE), M2->2 (SE), M1->3 (SW)
        // PartyRolesConfig default in offline / no-assignment falls back gracefully unless assignments match
        var sumX = 0f; var sumZ = 0f;
        foreach (var r in teaLiquidRage) { sumX += r.Actor.Position.X; sumZ += r.Actor.Position.Z; }
        var avg = new Vector3(sumX / 3f, 0f, sumZ / 3f);
        var south = teaLiquidRage.MinBy(r => DistanceSquared(r.Actor.Position, avg))!;
        var relSouth = SbExAngleFromDirection(south.Actor.Position.X - ShadowbringersUltimateCatalog.TEACenter.X,
            south.Actor.Position.Z - ShadowbringersUltimateCatalog.TEACenter.Z);

        var dolls = new BozjaActor?[4];
        foreach (var doll in teaDolls)
        {
            var dollRel = SbExAngleFromDirection(doll.Actor.Position.X - ShadowbringersUltimateCatalog.TEACenter.X,
                doll.Actor.Position.Z - ShadowbringersUltimateCatalog.TEACenter.Z);
            var deg = (dollRel - relSouth) * (180f / MathF.PI);
            while (deg > 180f) deg -= 360f;
            while (deg < -180f) deg += 360f;
            var order = deg switch
            {
                > 0f and < 90f => 2,
                > 90f and < 180f => 1,
                < 0f and > -90f => 3,
                _ => 0,
            };
            dolls[order] = doll;
        }
        // Matches upstream default empty PartyRolesConfig offline contract (P1DollAssignments.Resolve(Raid) is empty when roles are unassigned).
        _ = dolls;
        teaHaveDollAssignments = false;
    }

    private static float TeaRayCircle(Vector3 origin, Vector3 dir, Vector3 center, float radius)
    {
        var ox = origin.X - center.X;
        var oz = origin.Z - center.Z;
        var halfB = ox * dir.X + oz * dir.Z;
        var halfDSq = halfB * halfB - (ox * ox + oz * oz) + radius * radius;
        if (halfDSq < 0f) return float.MaxValue;
        var t = -halfB + MathF.Sqrt(halfDSq);
        return t >= 0f ? t : float.MaxValue;
    }

    private static int TeaRayCircleAnglesDeg(Vector3 center, float radius, Vector3 origin, Vector3 dir, out float degEnter, out float degExit)
    {
        degEnter = degExit = default;
        var fx = origin.X - center.X;
        var fz = origin.Z - center.Z;
        var a = dir.X * dir.X + dir.Z * dir.Z;
        var b = 2f * (fx * dir.X + fz * dir.Z);
        var c = (fx * fx + fz * fz) - radius * radius;
        var disc = b * b - 4f * a * c;
        if (disc < 0f) return 0;
        var s = MathF.Sqrt(MathF.Max(0f, disc));
        var inv2A = 0.5f / a;
        var t0 = (-b - s) * inv2A;
        var t1 = (-b + s) * inv2A;
        var t0Ok = t0 >= 0f;
        var t1Ok = t1 >= 0f;
        if (!t0Ok && !t1Ok) return 0;

        static float HitDeg(Vector3 c, Vector3 o, Vector3 d, float t)
        {
            var p = o + t * d;
            var vx = p.X - c.X;
            var vz = p.Z - c.Z;
            var deg = MathF.Atan2(vx, vz) * (180f / MathF.PI);
            while (deg < -180f) deg += 360f;
            while (deg > 180f) deg -= 360f;
            return deg;
        }

        if (disc == 0f)
        {
            var t = Math.Max(t0, t1);
            if (t < 0f) return 0;
            degEnter = HitDeg(center, origin, dir, t);
            return 1;
        }
        if (t0Ok && t1Ok)
        {
            degEnter = HitDeg(center, origin, dir, MathF.Min(t0, t1));
            degExit = HitDeg(center, origin, dir, MathF.Max(t0, t1));
            return 2;
        }
        degExit = HitDeg(center, origin, dir, Math.Max(t0, t1));
        return 1;
    }

    private void UpdateTEA()
    {
        if (teaPrevNow != default && Now > teaPrevNow)
            teaDt = (float)(Now - teaPrevNow).TotalSeconds;
        else
            teaDt = 0f;
        teaPrevNow = Now;

        teaLiquidHand ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x2C48u);
        teaBruteJustice ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x2C4Cu);
        teaCruiseChaser ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x2C4Eu);
        teaAlexPrime ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x2C53u);
        teaPerfectAlex ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x2C55u);
        foreach (var a in Actors.Values)
        {
            if (a.Destroyed) continue;
            if (a.Actor.Oid == 0x2C52u && !teaTrueHearts.Contains(a)) teaTrueHearts.Add(a);
            if (a.Actor.Oid == 0x2C49u && !teaLiquidRage.Contains(a)) teaLiquidRage.Add(a);
            if (a.Actor.Oid == 0x2C4Au && a.Actor.Targetable && !teaDolls.Contains(a))
                ObserveTeaActorBecameTargetable(a);
        }
        teaTrueHearts.RemoveAll(a => a.Destroyed);
        teaEarthIceActive.RemoveAll(a => a.Destroyed || a.Actor.EventState == 7);

        while (Active)
        {
            var bj = TeaBruteJustice();
            var cc = TeaCruiseChaser();
            var alex = TeaAlexPrime();
            var pa = TeaPerfectAlex();
            var transition = StormbloodUltimatePhase switch
            {
                0 => Primary == null || Primary.Destroyed || Primary.Actor.Dead,
                1 => bj == null || cc == null
                    || ((Primary == null || Primary.Destroyed) && bj.Destroyed && cc.Destroyed)
                    || (!bj.Actor.Targetable && !cc.Actor.Targetable && (bj.Actor.Hp < bj.Actor.MaxHp || cc.Actor.Hp < cc.Actor.MaxHp)),
                2 => alex == null
                    || ((Primary == null || Primary.Destroyed) && alex.Destroyed)
                    || (alex.Actor.Hp <= 1 && alex.Cast == null),
                3 => ((Primary == null || Primary.Destroyed) && (pa == null || pa.Destroyed)) || pa?.Actor.Dead == true,
                _ => false,
            };
            if (!transition) break;
            var oldPhase = StormbloodUltimatePhase;
            StormbloodUltimateTimeline?.Stop();
            foreach (var r in sbUltActiveRules.ToArray())
                DeactivateStormbloodUltimateRule(r.Component);
            if (oldPhase == 3)
            {
                Active = false;
                Completed = pa?.Actor.Dead == true;
                return;
            }
            StormbloodUltimatePhase = oldPhase + 1;
            StormbloodUltimateTimeline = new(this);
            StormbloodUltimateTimeline.Begin();
        }

        StormbloodUltimateTimeline?.Update();

        if (!Active) return;

        // LimitCut Teleport state transition
        if ((SbUltHas("P2IntermissionLimitCut") || SbUltHas("P3WormholeLimitCut"))
            && teaLcNextState == TeaLimitCutState.Teleport && teaLcChaser != null
            && DistanceSquared(teaLcChaser.Actor.Position, teaLcPrevPos) > 0f)
        {
            teaLcNextState = TeaLimitCutState.Alpha;
            teaLcPrevPos = teaLcChaser.Actor.Position;
        }

        // EarthMissileBaited / EarthMissileIce watch expiration
        teaEarthBaitedWatch.RemoveAll(w => Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x1E958Cu && a.Actor.EventState != 7 && DistanceSquared(w.Origin, a.Actor.Position) <= 4f));
        teaEarthIceWatch.RemoveAll(w => Actors.Values.Any(a => !a.Destroyed && (a.Actor.Oid is 0x1E958Du or 0x1E958Eu) && a.Actor.EventState != 7 && DistanceSquared(w.Origin, a.Actor.Position) <= 4f));

        // PropellerWind refresh
        if (SbUltHas("P2PropellerWind") && teaPropellerSight.Casters.Count != 0)
        {
            RefreshCrystalSight(teaPropellerSight);
            teaPropellerSight.Safezones.Clear();
            var blockers = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2C81u && !a.Actor.Dead).ToArray();
            if (teaPropellerSight.Origin is { } origin && blockers.Length != 0 && SbUltRule("P2PropellerWind") is { } propRule)
            {
                var c0 = teaPropellerSight.Casters[0];
                teaPropellerSight.Safezones.Add(new(++serial, propRule, c0, Center, 0f, Activation(c0))
                {
                    ShapeOverride = new BozjaMeteorTemplate(new(Center, origin, blockers, 50f, false, sourceIndexedDistance: true)),
                });
            }
        }

        // P3Inception3Debuffs first-update init
        if (SbUltHas("P3Inception3Debuffs") && !teaInception3DebuffsInited)
        {
            teaInception3DebuffsInited = true;
            if (teaInception3SharedSentence != null)
            {
                // stored on-demand for active readers
            }
        }

        // P3Inception3Sacrament & EarlyHints from TrueHeart movement
        var heart = TeaTrueHeart();
        if (heart != null)
        {
            var lastX = heart.Actor.Position.X - heart.PrevPosition.X;
            var lastZ = heart.Actor.Position.Z - heart.PrevPosition.Z;
            var lenSq = lastX * lastX + lastZ * lastZ;
            if (lenSq > 0f)
            {
                if (SbUltHas("P3Inception3Sacrament") && teaInception3SacramentAoe == null && teaDt > 0f
                    && MathF.Sqrt(lenSq) / teaDt > 7f && heart.Statuses.OfType<ReplayStatus>().Any(s => s.Id == 2147u)
                    && SbUltRule("P3Inception3Sacrament") is { } inc3Rule)
                {
                    var lastDir = new Vector3(lastX, 0f, lastZ);
                    _ = TeaRayCircleAnglesDeg(Center, 20f, heart.Actor.Position, lastDir, out _, out var exitDeg);
                    var aRad = MathF.Round(exitDeg / 22.5f) * 22.5f * (MathF.PI / 180f);
                    var (s, c) = MathF.SinCos(aRad);
                    var pos = SbExQuantized(Center + 21.5f * new Vector3(s, 0f, c));
                    var rot = aRad + MathF.PI;
                    teaInception3SacramentAoe = EwExMakeCast(inc3Rule, heart, ShadowbringersUltimateCatalog.TeaCross100x8,
                        pos, rot, Now.AddSeconds(6.9d));
                }
                if (SbUltHas("P3Inception3EarlyHints") && teaInception3EarlySpots == null)
                {
                    var len = MathF.Sqrt(lenSq);
                    var dir = new Vector3(lastX / len, 0f, lastZ / len);
                    var edgeDist = TeaRayCircle(heart.Actor.Position, dir, Center, 21.5f);
                    if (edgeDist is > 0f and < float.MaxValue)
                    {
                        var heartPos = heart.Actor.Position + dir * edgeDist;
                        teaInception3EarlySpots = new Vector3[8];
                        var relNorth = SbExAngleFromDirection(heartPos.X - Center.X, heartPos.Z - Center.Z);
                        foreach (var (slot, p) in SbExLivingParty(false))
                        {
                            if (slot is < 0 or >= 8) continue;
                            var isShared = p.Statuses.OfType<ReplayStatus>().Any(st => st.Id == 1122u);
                            var safeSide = AlthykTank(p) || isShared ? -90f * (MathF.PI / 180f) : 90f * (MathF.PI / 180f);
                            var (ss, cc) = MathF.SinCos(relNorth + safeSide);
                            teaInception3EarlySpots[slot] = Center + 18f * new Vector3(ss, 0f, cc);
                        }
                    }
                }
            }
        }
    }

    private void ObserveTeaEAnim(ulong source, uint state)
    {
        if (!IsTEA || !Active || !SbUltHas("P4TemporalPrison")) return;
        if (Actors.GetValueOrDefault(source) is not { Actor.Oid: 0x1EA1A1u } actor) return;
        if (state == 0x04000840u)
        {
            var pos = actor.CreationLayoutId switch
            {
                0x7C86C6u => 1,
                0x7C86C8u => 2,
                0x7C86C9u => 3,
                0x7C86CAu => 4,
                0x7C86CBu => 5,
                0x7C86CCu => 6,
                0x7C86CDu => 7,
                _ => -1,
            };
            if (pos != -1)
            {
                var angle = pos * (-45f * MathF.PI / 180f) - MathF.PI;
                var (s, c) = MathF.SinCos(angle);
                teaPrisonTowers.Add((Center + 12f * new Vector3(s, 0f, c), Now.AddSeconds(8d)));
            }
        }
        else if (state == 0x10002000u)
        {
            if (teaPrisonTowers.Count != 0)
                teaPrisonTowers.RemoveAt(0);
            ++TeaNumPrisons;
        }
    }

    private void ObserveTeaTether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (!IsTEA || !Active || lost) return;
        bool Match(string name) => SbUltHas(name) && (onlyRule == null || onlyRule.Component == name);

        if (tether.Id == 12u && source.Actor.Oid == 0x2C50u && Match("P3Inception1"))
        {
            if (!teaPlasmaspheres.Contains(source))
                teaPlasmaspheres.Add(source);
            if (Actors.GetValueOrDefault(tether.Target) is { } tgt)
            {
                var slot = SbExSlot(tgt);
                if (slot is >= 0 and < 64) teaSphereTethers[slot] = source;
            }
            if (TeaAllSpheresSpawned)
            {
                var alexNorth = (TeaAlexPrime()?.Actor.Position.Z ?? Center.Z) < Center.Z;
                var boxPos = Center + new Vector3(0f, 0f, alexNorth ? 13f : -13f);
                for (var s = 0; s < teaSphereTethers.Length; ++s)
                {
                    var sphere = teaSphereTethers[s];
                    if (sphere != null)
                    {
                        var sp = sphere.Actor.Position;
                        var sphereWest = sp.X < Center.X;
                        var sameSide = teaPlasmaspheres.Find(o => !ReferenceEquals(o, sphere) && (o.Actor.Position.X < Center.X) == sphereWest);
                        var sphereNorth = sp.Z < (sameSide?.Actor.Position.Z ?? sp.Z);
                        var deg = alexNorth ? (sphereNorth ? 90f : 135f) : (sphereNorth ? 45f : 90f);
                        if (!sphereWest) deg = -deg;
                        var (sin, cos) = MathF.SinCos(deg * (MathF.PI / 180f));
                        teaInception1Spots[s] = Center + 18f * new Vector3(sin, 0f, cos);
                    }
                    else
                    {
                        teaInception1Spots[s] = boxPos;
                    }
                }
            }
        }
        else if (tether.Id == 98u && Match("P4FateProjection"))
        {
            var slot = SbExSlot(source);
            if (slot is >= 0 and < 64)
                teaFateProjections[slot] = tether.Target;
        }
        else if (tether.Id == 29u && Match("P4FateCalibrationBetaDebuffs"))
        {
            teaBetaFarTethers[0] = TeaProjectionOwner(source.Actor.Id);
            teaBetaFarTethers[1] = TeaProjectionOwner(tether.Target);
        }
        else if (tether.Id == 28u && Match("P4FateCalibrationBetaDebuffs"))
        {
            teaBetaNearTethers[0] = TeaProjectionOwner(source.Actor.Id);
            teaBetaNearTethers[1] = TeaProjectionOwner(tether.Target);
        }
    }

    private void ObserveTeaStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!IsTEA || !Active) return;
        bool Match(string name) => SbUltHas(name) && (onlyRule == null || onlyRule.Component == name);

        if (status.Id == 700u && Match("P1Throttle"))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64)
            {
                if (gain) { TeaThrottleApplied = true; teaThrottleMask |= 1UL << slot; }
                else teaThrottleMask &= ~(1UL << slot);
            }
            return;
        }

        if (status.Id == 1125u && actor.Actor.Oid == 0x2C4Fu) // DirectionalInvincibility on PlasmaShield
        {
            if (gain) teaPlasmaParryStates[actor.Actor.Id] = status.Param & 0xF;
            else
            {
                var next = teaPlasmaParryStates.GetValueOrDefault(actor.Actor.Id, 0) & ~0xF;
                if (next == 0) teaPlasmaParryStates.Remove(actor.Actor.Id);
                else teaPlasmaParryStates[actor.Actor.Id] = next;
            }
            return;
        }

        if (Match("P2Nisi"))
        {
            var nisi = status.Id switch { 2222u => 1, 2223u => 2, 2137u => 3, 2138u => 4, _ => 0 };
            if (nisi != 0 && SbExSlot(actor) is var nSlot && nSlot is >= 0 and < 64)
            {
                if (gain)
                {
                    if (teaNisiCurrent[nSlot] != nisi) ++teaNisiNumApps;
                    if (teaNisiCurrent[nSlot] == 0) ++TeaNisiNumActive;
                    teaNisiCurrent[nSlot] = nisi;
                }
                else if (teaNisiCurrent[nSlot] == nisi)
                {
                    teaNisiCurrent[nSlot] = 0;
                    --TeaNisiNumActive;
                }
            }
            if (gain)
            {
                var judg = status.Id switch { 2224u => 1, 2225u => 2, 2139u => 3, 2140u => 4, _ => 0 };
                if (judg != 0 && SbExSlot(actor) is var jSlot && jSlot is >= 0 and < 64)
                    teaNisiJudgments[jSlot] = judg;
            }
        }

        if (!gain) return;

        if (Match("P2CompressedWaterLightning"))
        {
            if (status.Id == 2142u)
            {
                teaWaterLightningStacks.Add(new(actor, 8f, status.ExpiresAt, 3, 6, teaForbiddenWater));
                teaForbiddenWater = 0;
            }
            else if (status.Id == 2143u)
            {
                teaWaterLightningStacks.Add(new(actor, 8f, status.ExpiresAt, 2, 2, teaForbiddenLightning));
                teaForbiddenLightning = 0;
            }
        }
        if (Match("P3TemporalStasis"))
        {
            var slot = SbExSlot(actor);
            if (status.Id == 1121u && slot is >= 0 and < 64) teaTemporalMechanics[slot] = 1;
            else if (status.Id == 1123u && slot is >= 0 and < 64) teaTemporalMechanics[slot] = 2;
            else if (status.Id == 1124u && slot is >= 0 and < 64) teaTemporalMechanics[slot] = 3;
            else if (status.Id == 1119u) TeaTemporalFrozen = true;
        }
        if (Match("P3Inception3Debuffs"))
        {
            var slot = SbExSlot(actor);
            if (status.Id == 1121u && slot is >= 0 and < 64) teaInception3AvoidMask |= 1UL << slot;
            else if (status.Id == 1122u) teaInception3SharedSentence = actor;
            else if (status.Id == 1124u && slot is >= 0 and < 64) teaInception3TetherMask |= 1UL << slot;
        }
        if (Match("P4FinalWordDebuffs"))
        {
            var slot = SbExSlot(actor);
            switch (status.Id)
            {
                case 2152u when slot is >= 0 and < 64: teaFinalWordDebuffs[slot] = 2; break;
                case 2153u when slot is >= 0 and < 64: teaFinalWordDebuffs[slot] = 1; teaFinalWordLightBeacon = actor; break;
                case 2154u when slot is >= 0 and < 64: teaFinalWordDebuffs[slot] = 4; break;
                case 2155u when slot is >= 0 and < 64: teaFinalWordDebuffs[slot] = 3; teaFinalWordDarkBeacon = actor; break;
                case 3055u or 3056u or 3057u or 3058u: TeaFinalWordDone = true; break;
            }
        }
        if (Match("P4FateCalibrationBetaDebuffs"))
        {
            if (status.Id == 2195u)
            {
                var slot = TeaProjectionOwner(actor.Actor.Id);
                if (slot is >= 0 and < 64)
                    teaBetaColors[slot] = status.Param switch { 0x84 => 1, 0x85 => 2, _ => 0 };
            }
            else if (status.Id is 3055u or 3056u or 3057u or 3058u)
            {
                TeaBetaDebuffsDone = true;
            }
        }
    }

    private void ObserveTeaIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsTEA || !Active) return;

        if (icon is >= 79u and <= 86u && (SbUltHas("P2IntermissionLimitCut") || SbUltHas("P3WormholeLimitCut")))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64) teaPlayerOrder[slot] = (int)icon - 78;
            if (teaLcChaser == null)
            {
                teaLcChaser = TeaCruiseChaser();
                teaLcPrevPos = teaLcChaser?.Actor.Position ?? default;
            }
        }
        else if (SbUltHas("P2Enumeration"))
        {
            if (icon == 65u)
            {
                ulong avoid = 0;
                foreach (var (s, p) in SbExLivingParty(false))
                    if (s is >= 0 and < 64 && AlthykTank(p)) avoid |= 1UL << s;
                teaP2EnumStacks.Add(new(actor, 5f, Now.AddSeconds(5.1d), 3, 3, avoid));
            }
            else if (icon == 67u)
            {
                teaP2IceSpreads.Add(new(actor, 6f, Now.AddSeconds(5.1d)));
            }
        }
        else if (icon == 65u && SbUltHas("P3WormholeEnumeration"))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64) teaWormholeEnumTargets |= 1UL << slot;
            teaWormholeEnumAct = Now.AddSeconds(5.1d);
        }
        else if (SbUltHas("P4OpticalSight"))
        {
            if (icon == 139u) teaP4OptSpreads.Add(new(actor, 6f, Now.AddSeconds(5.1d)));
            else if (icon == 62u) teaP4OptStacks.Add(new(actor, 6f, Now.AddSeconds(5.1d), 4, 4, 0));
        }
    }

    private bool StartTea(BozjaActor actor, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule) || actor.Cast is not { } spell) return true;

        switch (rule.Component)
        {
            case "P2EyeOfTheChakram" when spell.ActionId == 18517u:
                if (teaChakramAoes.All(a => !ReferenceEquals(a.Source, actor)))
                    teaChakramAoes.Add(EwExMakeCast(rule, actor, ShadowbringersUltimateCatalog.TeaChakramRect,
                        SbExQuantized(spell.Location), spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "P2EarthMissileBaited" when spell.ActionId == 18510u:
                Casts.Add(EwExMakeCast(rule, actor, rule.Shape!, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "P2HiddenMinefield" when spell.ActionId == 18513u:
                Casts.Add(EwExMakeCast(rule, actor, rule.Shape!, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                teaHiddenMines.Add(actor.Actor.Position);
                return true;
            case "P2Flarethrower" when spell.ActionId == 18501u:
                teaFlarethrowerSource = actor;
                teaFlarethrowerForbidden = 0;
                foreach (var (s, p) in SbExLivingParty(false))
                    if (s is >= 0 and < 64 && p.Actor.Id != spell.TargetId) teaFlarethrowerForbidden |= 1UL << s;
                return true;
            case "P2PropellerWind" when spell.ActionId == 18482u:
                teaPropellerSight.Casters.Add(actor);
                RefreshCrystalSight(teaPropellerSight);
                var blockers = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2C81u && !a.Actor.Dead).ToArray();
                if (teaPropellerSight.Origin is { } origin && blockers.Length != 0)
                    teaPropellerSight.Safezones.Add(new(++serial, rule, actor, Center, 0f, SbUltCastFinish(actor))
                    {
                        ShapeOverride = new BozjaMeteorTemplate(new(Center, origin, blockers, 50f, false, sourceIndexedDistance: true)),
                    });
                return true;
            case "P2DoubleRocketPunch" when spell.ActionId == 18503u:
                teaDoubleRocketSource = actor;
                teaDoubleRocketAct = SbUltCastFinish(actor);
                return true;
            case "P2SuperJump" when spell.ActionId == 18505u:
                teaSuperJumpSource = actor;
                return true;
            case "P3ChasteningHeat" when spell.ActionId == 19072u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } chTgt)
                    teaChasteningBaits.Add(new(actor, chTgt, ShadowbringersUltimateCatalog.TeaCircle5, SbUltCastFinish(actor)));
                return true;
            case "P3Inception3Sacrament" when spell.ActionId == 18526u:
                teaInception3InitialBossPos = actor.Actor.Position;
                teaInception3Activation = SbUltCastFinish(actor, 8.3d);
                return true;
            case "P3WormholeIncineratingHeat" when spell.ActionId == 19025u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } ihTgt)
                    teaIncineratingStacks.Add(new(ihTgt, 5f, SbUltCastFinish(actor), 8, 8, 0));
                return true;
            case "P4FinalWordStillnessMotion" when teaFinalWordFirstReq == 0 && spell.ActionId is 18558u or 18559u:
                teaFinalWordFirstReq = spell.ActionId == 18558u ? 1 : 2;
                Array.Fill(teaFinalWordStates, (teaFinalWordFirstReq, SbUltCastFinish(actor)));
                return true;
            case "P4OrdainedCapitalPunishment" when spell.ActionId == 18578u:
                teaCapitalPunishmentSource = actor;
                teaCapitalPunishmentAct = SbUltCastFinish(actor, 3.1d);
                return true;
            case "P4OrdainedPunishment" when spell.ActionId == 18577u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } opTgt)
                    teaOrdainedPunishBaits.Add(new(actor, opTgt, ShadowbringersUltimateCatalog.TeaCircle5, SbUltCastFinish(actor)));
                return true;
            case "P4AlmightyJudgment" when spell.ActionId == 18575u:
                teaAlmightyAoes.Add((EwExMakeCast(rule, actor, ShadowbringersUltimateCatalog.TeaCircle6,
                    spell.Location, 0f, Now.AddSeconds(8d)), false));
                if (teaAlmightyAoes.Count is 8 or 9)
                {
                    var dl = teaAlmightyAoes[0].Cast.Activation.AddSeconds(1d);
                    for (var i = 0; i < teaAlmightyAoes.Count; ++i)
                        if (teaAlmightyAoes[i].Cast.Activation < dl)
                            teaAlmightyAoes[i] = (teaAlmightyAoes[i].Cast, true);
                }
                return true;
            case "P4IrresistibleGrace" when spell.ActionId == 18580u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } igTgt)
                    teaGraceStacks.Add(new(igTgt, 6f, SbUltCastFinish(actor), 8, 8, 0));
                return true;
            default:
                return rule.Kind != BozjaRuleKind.Aoe;
        }
    }

    private bool FinishTea(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!sbUltActiveRules.Contains(rule)) return true;

        switch (rule.Component)
        {
            case "P2EyeOfTheChakram" when spell.ActionId == 18517u:
                teaChakramAoes.Clear();
                return true;
            case "P2EarthMissileBaited" when spell.ActionId == 18510u:
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "P2HiddenMinefield" when spell.ActionId == 18513u:
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "P2PropellerWind" when spell.ActionId == 18482u:
                teaPropellerSight.Casters.Remove(actor);
                RefreshCrystalSight(teaPropellerSight);
                if (teaPropellerSight.Safezones.Count != 0) teaPropellerSight.Safezones.RemoveAt(0);
                return true;
            case "P2DoubleRocketPunch" when spell.ActionId == 18503u:
                teaDoubleRocketSource = null;
                return true;
            case "P3ChasteningHeat" when spell.ActionId == 19072u:
                teaChasteningBaits.RemoveAll(b => ReferenceEquals(b.Source, actor));
                return true;
            case "P3WormholeIncineratingHeat" when spell.ActionId == 19025u:
                teaIncineratingStacks.Clear();
                return true;
            case "P4OrdainedPunishment" when spell.ActionId == 18577u:
                teaOrdainedPunishBaits.RemoveAll(b => ReferenceEquals(b.Source, actor));
                return true;
            case "P4IrresistibleGrace" when spell.ActionId == 18580u:
                teaGraceStacks.Clear();
                return true;
            default:
                return rule.Kind != BozjaRuleKind.Aoe;
        }
    }

    private void ObserveTeaEffect(BozjaActor caster, uint action, ulong target, Vector3? position, ulong[]? targets)
    {
        switch (action)
        {
            case 18864u when SbUltHas("P1FluidSwing"): ++TeaP1FluidSwingCasts; break;
            case 18870u when SbUltHas("P1ProteanWaveTornadoInvis"): ++TeaP1TornadoInvisCasts; break;
            case 18462u when SbUltHas("P1JagdDolls") && TeaJagdDollExhausts < 2:
                TeaJagdDollExhausts = teaDollExhaustsDone.Add(caster.Actor.Id) ? 1 : 2;
                break;
            case 18477u when SbUltHas("P1HandOfPain"): ++TeaHandOfPainCasts; break;
            case 18475u or 18476u when SbUltHas("P1HandOfPartingPrayer"): TeaHandPartingPrayerResolved = true; break;
            case 18467u when SbUltHas("P1ProteanWaveLiquidInvisFixed"): ++TeaLiquidInvisFixedCasts; break;
            case 18866u when SbUltHas("P1Splash"): ++TeaSplashCasts; break;
            case 18484u when SbUltHas("P2IntermissionLimitCut"):
                ++TeaP2LimitCutCasts; teaLcNextState = TeaLimitCutState.Blasty; break;
            case 19279u when SbUltHas("P2IntermissionLimitCut"):
                ++TeaP2LimitCutCasts; teaLcNextState = TeaLimitCutState.Teleport; break;
            case 18484u when SbUltHas("P3WormholeLimitCut"):
                ++TeaP3LimitCutCasts; teaLcNextState = TeaLimitCutState.Blasty; break;
            case 18883u when SbUltHas("P3WormholeLimitCut"):
                ++TeaP3LimitCutCasts; teaLcNextState = TeaLimitCutState.Teleport; break;
            case 18480u when SbUltHas("P2IntermissionHawkBlaster"):
                if (TeaHawkIntermissionCasts == 0)
                {
                    var p = position ?? Actors.GetValueOrDefault(target)?.Actor.Position ?? Center;
                    var dx = p.X - Center.X; var dz = p.Z - Center.Z;
                    var invert = MathF.Abs(dz) < 2f ? dx > 0f : dz > 0f;
                    if (invert) { dx = -dx; dz = -dz; }
                    teaHawkStartingDirRad = SbExAngleFromDirection(dx, dz);
                    teaHawkDirSet = true;
                }
                ++TeaHawkIntermissionCasts;
                break;
            case 18516u when SbUltHas("P2JKick"): ++TeaJKickCasts; break;
            case 18517u:
                if (SbUltHas("P2EyeOfTheChakram")) ++TeaChakramCasts;
                if (SbUltHas("P3WormholeRepentance")) teaWormholeChakramsDone = true;
                break;
            case 18481u when SbUltHas("P2HawkBlasterOpticalSight"): ++TeaHawkP2Casts; break;
            case 18487u when SbUltHas("P2Photon"): ++TeaPhotonCasts; break;
            case 18496u when SbUltHas("P2CompressedWaterLightning"):
                teaWaterLightningStacks.RemoveAll(s =>
                {
                    if (s.MaxSize != 6) return false;
                    var slot = SbExSlot(s.Target);
                    if (slot is >= 0 and < 64) teaForbiddenWater |= 1UL << slot;
                    return true;
                });
                TeaWaterLightningImminent = false;
                break;
            case 18497u when SbUltHas("P2CompressedWaterLightning"):
                teaWaterLightningStacks.RemoveAll(s =>
                {
                    if (s.MaxSize != 2) return false;
                    var slot = SbExSlot(s.Target);
                    if (slot is >= 0 and < 64) teaForbiddenLightning |= 1UL << slot;
                    return true;
                });
                TeaWaterLightningImminent = false;
                break;
            case 18512u:
                if (SbUltHas("P2Enumeration")) teaP2EnumStacks.Clear();
                if (SbUltHas("P3WormholeEnumeration")) teaWormholeEnumStacks.Clear();
                break;
            case 18510u when SbUltHas("P2EarthMissileBaited"):
                teaEarthBaitedWatch.Add((Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? caster.Actor.Position, Now.AddSeconds(0.9d)));
                break;
            case 18511u when SbUltHas("P2Enumeration") || SbUltHas("P2EarthMissileIce"):
                if (SbUltHas("P2Enumeration"))
                    teaP2IceSpreads.Clear();
                if (SbUltHas("P2EarthMissileIce"))
                    teaEarthIceWatch.Add((Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? caster.Actor.Position, Now.AddSeconds(0.8d)));
                break;
            case 18514u or 18515u when SbUltHas("P2HiddenMinefield"):
                teaHiddenMines.RemoveAll(m => DistanceSquared(m, caster.Actor.Position) <= 1f);
                break;
            case 18502u when SbUltHas("P2Flarethrower"): ++TeaP2FlarethrowerCasts; teaFlarethrowerSource = null; break;
            case 18506u when SbUltHas("P2SuperJump"): ++TeaSuperJumpCasts; teaSuperJumpSource = null; break;
            case 18507u:
                if (SbUltHas("P2ApocalypticRay"))
                {
                    TeaP2ApocalypticSource = caster;
                    var tgt = Actors.GetValueOrDefault(caster.Actor.TargetId);
                    teaP2ApocRot = tgt != null ? SbExAngleFromDirection(tgt.Actor.Position.X - caster.Actor.Position.X, tgt.Actor.Position.Z - caster.Actor.Position.Z) : caster.Actor.Rotation;
                    teaP2ApocAct = Now.AddSeconds(0.6d);
                }
                if (SbUltHas("P3ApocalypticRay"))
                {
                    TeaP3ApocalypticSource = caster;
                    teaP3ApocRot = SbExAngleFromDirection(Center.X - caster.Actor.Position.X, Center.Z - caster.Actor.Position.Z);
                    teaP3ApocAct = Now.AddSeconds(0.6d);
                }
                break;
            case 18508u:
                if (SbUltHas("P2ApocalypticRay"))
                {
                    ++TeaP2ApocalypticCasts;
                    teaP2ApocAct = Now.AddSeconds(1.1d);
                    teaP2ApocRot = caster.Actor.Rotation;
                }
                if (SbUltHas("P3ApocalypticRay"))
                {
                    ++TeaP3ApocalypticCasts;
                    teaP3ApocAct = Now.AddSeconds(1.1d);
                    teaP3ApocRot = caster.Actor.Rotation;
                }
                break;
            case 18540u:
                if (SbUltHas("P3TemporalStasis")) ++TeaP3StasisCasts;
                if (SbUltHas("P3Inception2"))
                {
                    ++TeaInception2Casts;
                    foreach (var tid in (targets is { Length: > 0 } ? targets : (target != 0 ? [target] : [])))
                    {
                        if (Actors.GetValueOrDefault(tid) is { } p && SbExSlot(p) is var s && s is >= 0 and < 64)
                        {
                            teaInception2Taken |= 1UL << s;
                            teaInception2Forbidden |= 1UL << s;
                        }
                    }
                    if (teaInception2Forbidden == 0xFFUL) teaInception2Forbidden = teaInception2Taken;
                }
                break;
            case 19074u when SbUltHas("P3DivineSpear"): ++TeaDivineSpearCasts; break;
            case 18524u when SbUltHas("P3Inception1"): TeaCrystalsDone = true; break;
            case 19080u:
                if (SbUltHas("P3Tetrashatter"))
                {
                    for (var i = 0; i < teaTetrashatterAoes.Count; ++i)
                    {
                        if (DistanceSquared(caster.Actor.Position, teaTetrashatterAoes[i].Origin) <= 1f)
                        {
                            teaTetrashatterAoes.RemoveAt(i);
                            break;
                        }
                    }
                }
                if (SbUltHas("P3Inception2")) ++teaInception2Tetrashatters;
                break;
            case 18546u when SbUltHas("P3Inception2"): ++teaInception2Aetheroplasms; break;
            case 18527u:
                if (SbUltHas("P3Inception3Sacrament")) ++TeaInception3SacramentCasts;
                if (SbUltHas("P3Inception4Hints")) TeaInitInception4Spots();
                break;
            case 18539u when SbUltHas("P3Inception4Cleaves"): ++TeaInception4CleavesCasts; break;
            case 18537u when SbUltHas("P3WormholeRepentance"): TeaWormholeNumSoaks = 1; break;
            case 18536u when SbUltHas("P3WormholeRepentance"): TeaWormholeNumSoaks = 2; break;
            case 18535u when SbUltHas("P3WormholeRepentance"): TeaWormholeNumSoaks = 3; break;
            case 19025u when SbUltHas("P3WormholeEnumeration"):
                teaWormholeEnumStacks.Clear();
                foreach (var (s, p) in SbExLivingParty(false))
                    if (s is >= 0 and < 64 && (teaWormholeEnumTargets & (1UL << s)) != 0)
                        teaWormholeEnumStacks.Add(new(p, 5f, teaWormholeEnumAct, 3, 3, 0));
                break;
            case 18554u when SbUltHas("P3DivineJudgmentRaidwide"): ++TeaDivineJudgmentCasts; break;
            case 19039u or 19040u or 18560u or 18561u when SbUltHas("P4FinalWordStillnessMotion"):
                if (Actors.GetValueOrDefault(target) is { } fwP && SbExSlot(fwP) is var fwSlot && fwSlot is >= 0 and < 64)
                {
                    var cur = teaFinalWordStates[fwSlot].Req;
                    var next = cur != teaFinalWordFirstReq ? 0 : (teaFinalWordFirstReq == 1 ? 2 : 1);
                    teaFinalWordStates[fwSlot] = next == 0 ? default : (next, Now.AddSeconds(11d));
                }
                break;
            case 18572u:
                if (SbUltHas("P4OpticalSight")) teaP4OptSpreads.Clear();
                if (SbUltHas("P4FateCalibrationBetaOpticalSight")) { teaBetaOptSpreads.Clear(); TeaBetaOpticalDone = true; }
                break;
            case 18573u:
                if (SbUltHas("P4OpticalSight")) teaP4OptStacks.Clear();
                if (SbUltHas("P4FateCalibrationBetaOpticalSight")) { teaBetaOptStacks.Clear(); TeaBetaOpticalDone = true; }
                break;
            case 18579u when SbUltHas("P4OrdainedCapitalPunishment"): ++TeaCapitalPunishmentCasts; break;
            case 19213u when SbUltHas("P4FateCalibrationAlphaStillnessMotion"): teaAlphaFirstReq = 1; break;
            case 19214u when SbUltHas("P4FateCalibrationAlphaStillnessMotion"): teaAlphaFirstReq = 2; break;
            case 18585u when SbUltHas("P4FateCalibrationAlphaStillnessMotion"): teaAlphaSecondReq = 1; break;
            case 18859u or 18860u when SbUltHas("P4FateCalibrationAlphaStillnessMotion"):
                ++TeaAlphaMotionCasts;
                TeaApplyAlphaNextRequirement();
                break;
            case 18596u when SbUltHas("P4FateCalibrationAlphaDebuffs"):
                var closestProj = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2C56u)
                    .MinBy(a => DistanceSquared(a.Actor.Position, caster.Actor.Position));
                var defSlot = closestProj != null ? TeaProjectionOwner(closestProj.Actor.Id) : -1;
                if (defSlot is >= 0 and < 64)
                {
                    teaAlphaDebuffs[defSlot] = 1;
                    var defTarget = SbExLivingParty(false).FirstOrDefault(p => p.Slot == defSlot).Actor;
                    if (defTarget != null) teaAlphaSpreads.Add(new(defTarget, 30f, Now.AddSeconds(20.1d)));
                }
                break;
            case 18598u:
                if (SbUltHas("P4FateCalibrationAlphaDebuffs"))
                {
                    var sSlot = TeaProjectionOwner(target);
                    if (sSlot is >= 0 and < 64)
                    {
                        teaAlphaDebuffs[sSlot] = 2;
                        var sTarget = SbExLivingParty(false).FirstOrDefault(p => p.Slot == sSlot).Actor;
                        if (sTarget != null) teaAlphaStacks.Add(new(sTarget, 4f, Now.AddSeconds(20.1d), 3, int.MaxValue, teaAlphaAvoidMask));
                    }
                }
                if (SbUltHas("P4FateCalibrationBetaDebuffs"))
                {
                    teaBetaSharedSentence = TeaProjectionOwner(target);
                    var lightBeaconSlot = -1;
                    for (var i = 0; i < 64; ++i)
                    {
                        if (teaBetaColors[i] == 1 && i != teaBetaSharedSentence
                            && !teaBetaFarTethers.Contains(i) && !teaBetaNearTethers.Contains(i))
                        { lightBeaconSlot = i; break; }
                    }
                    TeaInitBetaColor(1, lightBeaconSlot);
                }
                break;
            case 18597u when SbUltHas("P4FateCalibrationAlphaDebuffs"):
                var aSlot = TeaProjectionOwner(target);
                if (aSlot is >= 0 and < 64)
                {
                    teaAlphaDebuffs[aSlot] = 3;
                    teaAlphaAvoidMask |= 1UL << aSlot;
                    for (var i = 0; i < teaAlphaStacks.Count; ++i)
                        teaAlphaStacks[i] = teaAlphaStacks[i] with { ForbiddenMask = teaAlphaAvoidMask };
                }
                break;
            case 18591u:
                if (SbUltHas("P4FateCalibrationAlphaStillnessMotion") && teaAlphaSecondReq == 0) teaAlphaSecondReq = 2;
                if (SbUltHas("P4FateCalibrationAlphaSacrament"))
                {
                    teaAlphaSacramentCasters.Add((caster, Now.AddSeconds(18.1d)));
                    if (teaAlphaSacramentCasters.Count == 3)
                    {
                        var safeClone = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x2C55u
                            && !ReferenceEquals(a, TeaPerfectAlex()) && teaAlphaSacramentCasters.FindIndex(c => ReferenceEquals(c.Caster, a)) < 0);
                        if (safeClone != null)
                        {
                            var dx = safeClone.Actor.Position.X - Center.X; var dz = safeClone.Actor.Position.Z - Center.Z;
                            var len = MathF.Sqrt(dx * dx + dz * dz);
                            if (len > 0f)
                            {
                                var dirX = dx / len; var dirZ = dz / len;
                                var orthoX = -dirZ; var orthoZ = dirX;
                                teaAlphaSacramentSpots = new Vector3[64];
                                for (var i = 0; i < 64; ++i)
                                    teaAlphaSacramentSpots[i] = Center + teaAlphaDebuffs[i] switch
                                    {
                                        1 => new Vector3(18f * dirX, 0f, 18f * dirZ),
                                        3 => new Vector3(-18f * dirX + 3f * orthoX, 0f, -18f * dirZ + 3f * orthoZ),
                                        _ => new Vector3(-18f * dirX - 3f * orthoX, 0f, -18f * dirZ - 3f * orthoZ),
                                    };
                            }
                        }
                    }
                }
                break;
            case 18569u when SbUltHas("P4FateCalibrationAlphaSacrament"):
                teaAlphaSacramentCasters.RemoveAll(c => ReferenceEquals(c.Caster, caster));
                ++TeaAlphaSacramentCasts;
                break;
            case 18594u:
                if (SbUltHas("P4FateCalibrationBetaDebuffs"))
                {
                    var bSlot = TeaProjectionOwner(target);
                    if (bSlot is >= 0 and < 64) TeaInitBetaColor(teaBetaColors[bSlot], bSlot);
                }
                if (SbUltHas("P4FateCalibrationBetaOpticalSight")) teaBetaOptMech = 2;
                break;
            case 18595u:
                if (SbUltHas("P4FateCalibrationBetaDebuffs"))
                {
                    var bSlot = TeaProjectionOwner(target);
                    if (bSlot is >= 0 and < 64) TeaInitBetaColor(teaBetaColors[bSlot], bSlot);
                }
                if (SbUltHas("P4FateCalibrationBetaOpticalSight"))
                {
                    teaBetaOptMech = 1;
                    var bSlot = TeaProjectionOwner(target);
                    if (bSlot is >= 0 and < 64 && SbExLivingParty(false).FirstOrDefault(p => p.Slot == bSlot).Actor is { } st)
                        teaBetaOptStackTargets.Add(st);
                }
                break;
            case 18589u when SbUltHas("P4FateCalibrationBetaJJump"):
                if (!teaBetaJumpers.Contains(caster)) teaBetaJumpers.Add(caster);
                break;
            case 18565u when SbUltHas("P4FateCalibrationBetaJJump"):
                ++TeaBetaJumpCasts;
                teaBetaJumpers.Remove(caster);
                break;
            case 18590u when SbUltHas("P4FateCalibrationBetaRadiantSacrament"):
                teaBetaDonutCaster = caster;
                break;
            case 18566u when SbUltHas("P4FateCalibrationBetaRadiantSacrament"):
                ++TeaBetaDonutCasts;
                teaBetaDonutCaster = null;
                break;
            case 18576u when SbUltHas("P4AlmightyJudgment"):
                for (var i = 0; i < teaAlmightyAoes.Count; ++i)
                {
                    var o = teaAlmightyAoes[i].Cast.Origin;
                    if (MathF.Abs(caster.Actor.Position.X - o.X) <= 1f && MathF.Abs(caster.Actor.Position.Z - o.Z) <= 1f)
                    {
                        teaAlmightyAoes.RemoveAt(i);
                        break;
                    }
                }
                if (teaAlmightyAoes.Count is 16 or 17
                    && teaAlmightyAoes[1].Cast.Activation > teaAlmightyAoes[0].Cast.Activation.AddSeconds(1d))
                {
                    var lastAct = teaAlmightyAoes[^1].Cast.Activation.AddSeconds(-1d);
                    for (var i = 0; i < teaAlmightyAoes.Count; ++i)
                        if (teaAlmightyAoes[i].Cast.Activation <= lastAct)
                            teaAlmightyAoes[i] = (teaAlmightyAoes[i].Cast, true);
                }
                break;
        }
    }

    private void TeaInitBetaColor(int color, int beaconSlot)
    {
        if (color == 0) return;
        for (var i = 0; i < 64; ++i)
        {
            if (teaBetaColors[i] != color) continue;
            if (i == beaconSlot)
            {
                teaBetaDebuffs[i] = color == 1 ? 1 : 3;
                var a = SbExLivingParty(false).FirstOrDefault(p => p.Slot == i).Actor;
                if (color == 1) teaBetaLightBeacon = a;
                else teaBetaDarkBeacon = a;
            }
            else
            {
                teaBetaDebuffs[i] = color == 1 ? 2 : 4;
            }
        }
    }

    private void TeaInitInception4Spots()
    {
        teaInception4Spots = new List<Vector3>[8];
        for (var i = 0; i < 8; ++i) teaInception4Spots[i] = [];
        var jumpSrc = TeaBruteJustice();
        if (jumpSrc == null) return;
        var dx = jumpSrc.Actor.Position.X - Center.X; var dz = jumpSrc.Actor.Position.Z - Center.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        if (len <= 0f) return;
        var dirX = dx / len; var dirZ = dz / len;
        var rX = -dirZ; var rZ = dirX; // OrthoR = (-z, x) matching Upstream WDir.OrthoR

        foreach (var (slot, actor) in SbExLivingParty(false))
        {
            if (slot is < 0 or >= 8) continue;
            var hasPhysVuln = actor.Statuses.OfType<ReplayStatus>().Any(s => s.Id == 695u);
            if (hasPhysVuln)
            {
                teaInception4Spots[slot].Add(Center - new Vector3(dirX * 7f, 0f, dirZ * 7f));
                if (AlthykTank(actor))
                    teaInception4Spots[slot].Add(Center - new Vector3(dirX * 18.5f, 0f, dirZ * 18.5f));
            }
            else if (actor.Actor.ClassJob is 24 or 28 or 33 or 40) // Healer
            {
                teaInception4Spots[slot].Add(Center + new Vector3(rX * 2.5f, 0f, rZ * 2.5f));
                teaInception4Spots[slot].Add(Center - new Vector3(rX * 2.5f, 0f, rZ * 2.5f));
            }
            else
            {
                teaInception4Spots[slot].Add(Center + new Vector3(dirX * 2.5f, 0f, dirZ * 2.5f));
            }
        }
    }

    // ---- Helpers for shared components ----
    private IEnumerable<EwExBait> TeaLimitCutBaits()
    {
        if (teaLcChaser == null) yield break;
        var casts = SbUltHas("P3WormholeLimitCut") ? TeaP3LimitCutCasts : TeaP2LimitCutCasts;
        var order = casts + 1;
        BozjaActor? target = null;
        foreach (var (slot, p) in SbExLivingParty(false))
            if (slot is >= 0 and < 64 && teaPlayerOrder[slot] == order) { target = p; break; }
        if (target == null) yield break;
        if (teaLcNextState == TeaLimitCutState.Alpha)
            yield return new(teaLcChaser, target, ShadowbringersUltimateCatalog.TeaAlphaSwordCone, default);
        else if (teaLcNextState == TeaLimitCutState.Blasty)
            yield return new(teaLcChaser, target, ShadowbringersUltimateCatalog.TeaBlastyRect, default);
    }

    private Vector3[] TeaHawkIntermissionCenters(int index)
    {
        switch (index)
        {
            case 0: case 1: case 2: case 3:
            {
                var (s, c) = MathF.SinCos(teaHawkStartingDirRad - index * (45f * MathF.PI / 180f));
                var off = new Vector3(14f * s, 0f, 14f * c);
                return [Center + off, Center - off];
            }
            case 5: case 6: case 7: case 8:
            {
                var (s, c) = MathF.SinCos(teaHawkStartingDirRad - (index - 5) * (45f * MathF.PI / 180f));
                var off = new Vector3(14f * s, 0f, 14f * c);
                return [Center + off, Center - off];
            }
            case 4: case 9:
                return [Center];
            default:
                return [];
        }
    }

    private int TeaHawkNextIndex => TeaHawkIntermissionCasts switch
    {
        0 or 1 => 0,
        2 or 3 => 1,
        4 or 5 => 2,
        6 or 7 => 3,
        8 => 4,
        9 or 10 => 5,
        11 or 12 => 6,
        13 or 14 => 7,
        15 or 16 => 8,
        17 => 9,
        _ => 10,
    };

    private Vector3? TeaHawkSafeSpot(int slot)
    {
        if (TeaHawkNextIndex != 1 || !teaHawkDirSet || slot is < 0 or >= 64) return null;
        var invert = teaPlayerOrder[slot] is 3 or 4 or 7 or 8; // FirstForOddPairs default
        var (s, c) = MathF.SinCos(teaHawkStartingDirRad);
        var off = new Vector3(14f * s, 0f, 14f * c);
        return Center + (invert ? -off : off);
    }

    private int TeaNisiPassPartnerSlot(int slot)
    {
        if (slot is < 0 or >= 64) return -1;
        if (teaNisiNumApps < 4 || teaNisiNumApps >= 4 + 4 * TeaNisiShowPassHint) return -1;
        var partner = teaNisiPartners[slot];
        if (teaNisiJudgments[slot] != 0)
        {
            if (teaNisiCurrent[slot] == 0)
                partner = Array.IndexOf(teaNisiCurrent, teaNisiJudgments[slot]);
            else
            {
                partner = Array.IndexOf(teaNisiJudgments, teaNisiCurrent[slot]);
                if (partner >= 0 && teaNisiCurrent[partner] != 0 && partner < teaNisiJudgments.Length - 1)
                    partner = Array.IndexOf(teaNisiJudgments, teaNisiCurrent[slot], partner + 1);
            }
        }
        if (partner is < 0 or >= 64) return -1;
        if (teaNisiCurrent[slot] != 0 && teaNisiCurrent[partner] != 0) return -1;
        return partner;
    }

    private Vector3 TeaTemporalSafeSpot(int slot, BozjaActor actor)
    {
        if (slot is < 0 or >= 64) return Center;
        var bjLeft = (TeaBruteJustice()?.Actor.Position.X ?? Center.X) < Center.X;
        var isSupport = actor.Actor.ClassJob is 19 or 21 or 32 or 37 or 24 or 28 or 33 or 40;
        return Center + teaTemporalMechanics[slot] switch
        {
            1 => new Vector3(bjLeft ? -20f : +20f, 0f, 0f),
            2 => new Vector3(6f, 0f, isSupport ? -2f : +2f),
            3 => new Vector3(isSupport ? (bjLeft ? 15f : 20f) : (bjLeft ? -20f : -15f), 0f, 0f),
            _ => new Vector3(-6f, 0f, isSupport ? -2f : +2f),
        };
    }

    private Vector3? TeaWormholeSafeSpotOffset(BozjaActor viewer, int order)
    {
        var alex = TeaAlexPrime();
        if (alex == null || TeaWormholeNumSoaks >= 3 || order == 0) return null;
        var dx = alex.Actor.Position.X - Center.X; var dz = alex.Actor.Position.Z - Center.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        if (len <= 0f) return null;
        var dirToAlexX = dx / len; var dirToAlexZ = dz / len;
        // OrthoR = (-z, x), OrthoL = (z, -x) matching BossMod WDir
        var odd = (order & 1) != 0;
        var sideX = odd ? -dirToAlexZ : dirToAlexZ;
        var sideZ = odd ? dirToAlexX : -dirToAlexX;
        var ordersDone = TeaP3LimitCutCasts;
        if (order > ordersDone && order <= ordersDone + 4)
        {
            var towards = order is 3 or 4 or 7 or 8;
            return 13.435f * (towards
                ? new Vector3(sideX + dirToAlexX, 0f, sideZ + dirToAlexZ)
                : new Vector3(sideX - dirToAlexX, 0f, sideZ - dirToAlexZ));
        }
        if (teaWormholeChakramsDone)
            return new Vector3(19f * sideX, 0f, 19f * sideZ);
        return new Vector3(17.8f * sideX - 6.5f * dirToAlexX, 0f, 17.8f * sideZ - 6.5f * dirToAlexZ);
    }

    private static bool TeaWormholeShouldSoak(int order, int numSoaks) => order switch
    {
        5 or 6 => numSoaks == 0,
        7 or 8 => numSoaks == 1,
        1 or 2 => numSoaks == 2,
        _ => false,
    };

    private static Vector3 TeaFinalWordSafeOffset(int debuff) => debuff switch
    {
        1 => new(0f, 0f, -15f),
        3 => new(0f, 0f, 13f),
        _ => new(0f, 0f, 10f),
    };

    private Vector3 TeaBetaSafeOffset(int slot)
    {
        if (slot is < 0 or >= 64) return default;
        return teaBetaDebuffs[slot] switch
        {
            1 => new(-8f, 0f, -16f),
            2 => new(11f, 0f, -2f),
            3 => new(14f, 0f, 0f),
            _ => new(11f, 0f, Array.IndexOf(teaBetaNearTethers, slot) >= 0 ? -2f : (Array.IndexOf(teaBetaFarTethers, slot) >= 0 ? 2f : 0f)),
        };
    }

    private IEnumerable<BozjaAoe> TeaVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P1FluidSwing":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(ShadowbringersUltimateCatalog.TEAPrimaryOid))
                    yield return new(EwExMakeCast(rule, origin, ShadowbringersUltimateCatalog.TeaFluidSwingCone, origin.Actor.Position, angle, default), false);
                break;
            case "P1FluidStrike":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x2C48u))
                    yield return new(EwExMakeCast(rule, origin, ShadowbringersUltimateCatalog.TeaFluidStrikeCone, origin.Actor.Position, angle, default), false);
                break;
            case "P1Cascade":
                foreach (var z in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E9998u && a.Actor.EventState != 7))
                    yield return new(EwExMakeCast(rule, z, ShadowbringersUltimateCatalog.TeaCircle7, z.Actor.Position, 0f, default), false);
                break;
            case "P1Embolus":
                foreach (var z in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2C4Bu && !a.Actor.Dead))
                    yield return new(EwExMakeCast(rule, z, ShadowbringersUltimateCatalog.TeaEmbolusCapsule8, z.Actor.Position, z.Actor.Rotation, default), false);
                break;
            case "P1ProteanWaveLiquidInvisFixed" when Primary is { } pFixed:
                yield return new(EwExMakeCast(rule, pFixed, ShadowbringersUltimateCatalog.TeaProteanCone, pFixed.Actor.Position, pFixed.Actor.Rotation, default), false);
                break;
            case "P1ProteanWaveLiquidInvisBaited" when Primary is { } pBait:
                var baits4 = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, pBait.Actor.Position)).Take(4)
                    .Select(x => new EwExBait(pBait, x.Actor, ShadowbringersUltimateCatalog.TeaProteanCone, default));
                foreach (var aoe in EwExBaitVisible(viewer, rule, baits4, false)) yield return aoe;
                break;
            case "P1ProteanWaveTornadoVisBait" or "P1ProteanWaveTornadoInvis":
                foreach (var t in teaLiquidRage)
                {
                    if (t.Destroyed) continue;
                    var near = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, t.Actor.Position)).Actor;
                    if (near != null && !ReferenceEquals(near, viewer))
                    {
                        var rot = SbExAngleFromDirection(near.Actor.Position.X - t.Actor.Position.X, near.Actor.Position.Z - t.Actor.Position.Z);
                        yield return new(EwExMakeCast(rule, t, ShadowbringersUltimateCatalog.TeaProteanCone, t.Actor.Position, rot, default), false);
                    }
                }
                break;
            case "P1Drainage":
                foreach (var r in teaLiquidRage)
                {
                    if (r.Destroyed) continue;
                    foreach (var t in r.Actor.Tethers)
                        if (t.Id == 3u && Actors.GetValueOrDefault(t.TargetId) is { } p && !ReferenceEquals(p, viewer))
                            yield return new(EwExMakeCast(rule, r, ShadowbringersUltimateCatalog.TeaCircle6, p.Actor.Position, 0f, default), false);
                }
                break;
            case "P2IntermissionLimitCut" or "P3WormholeLimitCut":
                foreach (var aoe in EwExBaitVisible(viewer, rule, TeaLimitCutBaits(), false)) yield return aoe;
                break;
            case "P2IntermissionHawkBlaster" when TeaHawkIntermissionCasts > 0 && Primary is { } pHawk:
                var idx = TeaHawkNextIndex;
                foreach (var c in TeaHawkIntermissionCenters(idx + 1))
                    yield return new(EwExMakeCast(rule, pHawk, ShadowbringersUltimateCatalog.TeaCircle10, c, 0f, default), Danger: false, Risky: false);
                foreach (var c in TeaHawkIntermissionCenters(idx))
                    yield return new(EwExMakeCast(rule, pHawk, ShadowbringersUltimateCatalog.TeaCircle10, c, 0f, default), Danger: true, Risky: true);
                break;
            case "P2CompressedWaterLightning":
                break;
            case "P2EyeOfTheChakram":
                foreach (var a in teaChakramAoes) yield return new(a, false);
                break;
            case "P2Drainage":
                foreach (var r in teaLiquidRage)
                    if (!r.Destroyed) yield return new(EwExMakeCast(rule, r, ShadowbringersUltimateCatalog.TeaCircle8, r.Actor.Position, 0f, default), false);
                break;
            case "P2EarthMissileBaited":
                foreach (var c in Casts.Where(c => c.Rule == rule))
                {
                    var origin = Actors.GetValueOrDefault(c.Source.Cast?.TargetId ?? 0u)?.Actor.Position ?? c.Origin;
                    yield return new(EwExMakeCast(rule, c.Source, c.Shape, origin, 0f, c.Activation), false);
                }
                if ((Primary ?? viewer ?? Actors.Values.FirstOrDefault()) is { } baitedHost)
                {
                    foreach (var (orig, act) in teaEarthBaitedWatch)
                        yield return new(EwExMakeCast(rule, baitedHost, ShadowbringersUltimateCatalog.TeaCircle5, orig, 0f, act), false);
                }
                foreach (var z in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E958Cu && a.Actor.EventState != 7))
                    yield return new(EwExMakeCast(rule, z, ShadowbringersUltimateCatalog.TeaCircle5, SbExQuantized(z.Actor.Position), 0f, default), false);
                break;
            case "P2EarthMissileIce":
                if ((Primary ?? viewer ?? Actors.Values.FirstOrDefault()) is { } iceHost)
                {
                    foreach (var (orig, act) in teaEarthIceWatch)
                        yield return new(EwExMakeCast(rule, iceHost, ShadowbringersUltimateCatalog.TeaCircle10, orig, 0f, act), false);
                }
                var iceVoidzone = teaEarthIceActive.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1E958Du && a.Actor.EventState != 7)
                    ?? teaEarthIceActive.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1E958Eu && a.Actor.EventState != 7);
                if (iceVoidzone != null)
                    yield return new(EwExMakeCast(rule, iceVoidzone, ShadowbringersUltimateCatalog.TeaCircle10, SbExQuantized(iceVoidzone.Actor.Position), 0f, default), false);
                break;
            case "P2Enumeration":
                break;
            case "P2HiddenMinefield":
                foreach (var c in Casts.Where(c => c.Rule == rule)) yield return new(c, false);
                break;
            case "P2Flarethrower" when teaFlarethrowerSource != null:
                var ftNear = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, teaFlarethrowerSource.Actor.Position)).Actor;
                if (ftNear != null && !ReferenceEquals(ftNear, viewer))
                {
                    var rot = SbExAngleFromDirection(ftNear.Actor.Position.X - teaFlarethrowerSource.Actor.Position.X, ftNear.Actor.Position.Z - teaFlarethrowerSource.Actor.Position.Z);
                    yield return new(EwExMakeCast(rule, teaFlarethrowerSource, ShadowbringersUltimateCatalog.TeaFlarethrowerCone, teaFlarethrowerSource.Actor.Position, rot, default), false);
                }
                break;
            case "P2PropellerWind":
                foreach (var s in teaPropellerSight.Safezones) yield return new(s, Danger: false, Risky: true, SafeColor: true);
                break;
            case "P2DoubleRocketPunch" when teaDoubleRocketSource != null:
                var drTarget = Actors.GetValueOrDefault(teaDoubleRocketSource.Actor.TargetId);
                if (drTarget != null)
                    yield return new(EwExMakeCast(rule, teaDoubleRocketSource, ShadowbringersUltimateCatalog.TeaCircle3, drTarget.Actor.Position, 0f, teaDoubleRocketAct), Danger: false, Risky: true, SafeColor: true);
                break;
            case "P2SuperJump" when TeaBruteJustice() is { Destroyed: false } sjSrc:
                var sjTarget = SbExLivingParty(false).MaxBy(x => DistanceSquared(x.Actor.Actor.Position, sjSrc.Actor.Position)).Actor;
                if (sjTarget != null && !ReferenceEquals(sjTarget, viewer))
                    yield return new(EwExMakeCast(rule, sjSrc, ShadowbringersUltimateCatalog.TeaCircle10, sjTarget.Actor.Position, 0f, default), false);
                break;
            case "P2ApocalypticRay" when TeaP2ApocalypticSource != null:
                yield return new(EwExMakeCast(rule, TeaP2ApocalypticSource, ShadowbringersUltimateCatalog.TeaApocalypticCone, TeaP2ApocalypticSource.Actor.Position, teaP2ApocRot, teaP2ApocAct), false);
                break;
            case "P3TemporalStasis":
                if (TeaBruteJustice() is { } bjTs)
                    foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, bjTs.Actor.Position)).Take(2))
                        if (!ReferenceEquals(p, viewer))
                            yield return new(EwExMakeCast(rule, bjTs, ShadowbringersUltimateCatalog.TeaFlarethrowerCone, bjTs.Actor.Position,
                                SbExAngleFromDirection(p.Actor.Position.X - bjTs.Actor.Position.X, p.Actor.Position.Z - bjTs.Actor.Position.Z), default), false);
                if (TeaCruiseChaser() is { } ccTs)
                    foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, ccTs.Actor.Position)).Take(3))
                        if (!ReferenceEquals(p, viewer))
                            yield return new(EwExMakeCast(rule, ccTs, ShadowbringersUltimateCatalog.TeaAlphaSwordCone, ccTs.Actor.Position,
                                SbExAngleFromDirection(p.Actor.Position.X - ccTs.Actor.Position.X, p.Actor.Position.Z - ccTs.Actor.Position.Z), default), false);
                break;
            case "P3ChasteningHeat":
                foreach (var aoe in EwExBaitVisible(viewer, rule, teaChasteningBaits, true, ignoreOtherBaits: true)) yield return aoe;
                break;
            case "P3DivineSpear":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x2C53u))
                    yield return new(EwExMakeCast(rule, origin, ShadowbringersUltimateCatalog.TeaDivineSpearCone, origin.Actor.Position, angle, default), false);
                break;
            case "P3Tetrashatter":
                foreach (var a in teaTetrashatterAoes) yield return new(a, false);
                break;
            case "P3Inception2" when teaInception2Aetheroplasms >= 4 && !false:
                if (TeaBruteJustice() is { } bjInc && teaInception2Tetrashatters == 4)
                {
                    var near = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, bjInc.Actor.Position)).Actor;
                    if (near != null && !ReferenceEquals(near, viewer))
                        yield return new(EwExMakeCast(rule, bjInc, ShadowbringersUltimateCatalog.TeaFlarethrowerCone, bjInc.Actor.Position,
                            SbExAngleFromDirection(near.Actor.Position.X - bjInc.Actor.Position.X, near.Actor.Position.Z - bjInc.Actor.Position.Z), default), false);
                }
                break;
            case "P3Inception3Sacrament":
                if (teaInception3SacramentAoe != null) yield return new(teaInception3SacramentAoe, false);
                else if (teaInception3InitialBossPos != default && TeaAlexPrime() is { } alexSac && DistanceSquared(teaInception3InitialBossPos, alexSac.Actor.Position) > 0f)
                    yield return new(EwExMakeCast(rule, alexSac, ShadowbringersUltimateCatalog.TeaCross100x8, alexSac.Actor.Position, alexSac.Actor.Rotation, teaInception3Activation), false);
                break;
            case "P3Inception3Debuffs":
                break;
            case "P3Inception4Cleaves" when TeaCruiseChaser() is { } ccInc4:
                foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, ccInc4.Actor.Position)).Take(3))
                    if (!ReferenceEquals(p, viewer))
                        yield return new(EwExMakeCast(rule, ccInc4, ShadowbringersUltimateCatalog.TeaAlphaSwordCone, ccInc4.Actor.Position,
                            SbExAngleFromDirection(p.Actor.Position.X - ccInc4.Actor.Position.X, p.Actor.Position.Z - ccInc4.Actor.Position.Z), default), false);
                break;
            case "P3ApocalypticRay" when TeaP3ApocalypticSource != null:
                yield return new(EwExMakeCast(rule, TeaP3ApocalypticSource, ShadowbringersUltimateCatalog.TeaApocalypticCone, TeaP3ApocalypticSource.Actor.Position, teaP3ApocRot, teaP3ApocAct), false);
                break;
            case "P3WormholeIncineratingHeat":
            case "P3WormholeEnumeration":
            case "P4OpticalSight":
                break;
            case "P4OrdainedCapitalPunishment" when teaCapitalPunishmentSource != null:
                var cpTarget = Actors.GetValueOrDefault(teaCapitalPunishmentSource.Actor.TargetId);
                if (cpTarget != null)
                    yield return new(EwExMakeCast(rule, teaCapitalPunishmentSource, ShadowbringersUltimateCatalog.TeaCircle4, cpTarget.Actor.Position, 0f, teaCapitalPunishmentAct), Danger: false, Risky: true, SafeColor: true);
                break;
            case "P4OrdainedPunishment":
                foreach (var aoe in EwExBaitVisible(viewer, rule, teaOrdainedPunishBaits, true, ignoreOtherBaits: true)) yield return aoe;
                break;
            case "P4FateCalibrationAlphaDebuffs":
                break;
            case "P4FateCalibrationAlphaSacrament":
                foreach (var (c, act) in teaAlphaSacramentCasters)
                    yield return new(EwExMakeCast(rule, c, ShadowbringersUltimateCatalog.TeaCross100x8, c.Actor.Position, c.Actor.Rotation, act), false);
                break;
            case "P4FateCalibrationBetaJJump" when TeaBetaJumpShow:
                foreach (var src in teaBetaJumpers)
                {
                    var tgt = SbExLivingParty(false).MaxBy(x => DistanceSquared(x.Actor.Actor.Position, src.Actor.Position)).Actor;
                    if (tgt != null && !ReferenceEquals(tgt, viewer))
                        yield return new(EwExMakeCast(rule, src, ShadowbringersUltimateCatalog.TeaCircle10, tgt.Actor.Position, 0f, default), false);
                }
                break;
            case "P4FateCalibrationBetaOpticalSight":
                break;
            case "P4FateCalibrationBetaRadiantSacrament" when TeaBetaDonutShow && teaBetaDonutCaster != null:
                yield return new(EwExMakeCast(rule, teaBetaDonutCaster, ShadowbringersUltimateCatalog.TeaDonut8_60, teaBetaDonutCaster.Actor.Position, 0f, default), false);
                break;
            case "P4AlmightyJudgment" when teaAlmightyAoes.Count > 0:
                var deadline = teaAlmightyAoes[0].Cast.Activation.AddSeconds(3d);
                foreach (var (a, d) in teaAlmightyAoes)
                {
                    if (a.Activation >= deadline) break;
                    yield return new(a, Danger: d);
                }
                break;
            case "P4IrresistibleGrace":
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool Inverted)> TeaForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P1JagdDolls":
                foreach (var doll in teaDolls)
                {
                    if (doll.Destroyed || !doll.Actor.Targetable || doll.Actor.Dead) continue;
                    if (TeaJagdDollExhausts < 2)
                        yield return (EwExMakeCast(rule, doll, new CircleTemplate(8.8f), doll.Actor.Position, 0f, default), false, false);
                    var hasTether = doll.Actor.Tethers.Any(t => t.Id != 0 && Actors.ContainsKey(t.TargetId));
                    if (!hasTether && teaHaveDollAssignments && slot is >= 0 and < 8 && ReferenceEquals(teaDollsBySlot[slot], doll))
                        yield return (EwExMakeCast(rule, doll, new CircleTemplate(1.5f), doll.Actor.Position, 0f, default), true, false);
                }
                break;
            case "P1ProteanWaveLiquidInvisBaited" when Primary is { } pBait:
                var baits4 = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, pBait.Actor.Position)).Take(4)
                    .Select(x => new EwExBait(pBait, x.Actor, ShadowbringersUltimateCatalog.TeaProteanCone, default));
                foreach (var (c, s) in EwExBaitOutlines(viewer, rule, baits4, false)) yield return (c, s, false);
                break;
            case "P1ProteanWaveTornadoVisBait" or "P1ProteanWaveTornadoInvis":
                foreach (var t in teaLiquidRage)
                {
                    if (t.Destroyed) continue;
                    var near = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, t.Actor.Position)).Actor;
                    if (ReferenceEquals(near, viewer))
                    {
                        var rot = SbExAngleFromDirection(near.Actor.Position.X - t.Actor.Position.X, near.Actor.Position.Z - t.Actor.Position.Z);
                        yield return (EwExMakeCast(rule, t, ShadowbringersUltimateCatalog.TeaProteanCone, t.Actor.Position, rot, default), false, false);
                    }
                }
                break;
            case "P1Drainage":
                foreach (var r in teaLiquidRage)
                {
                    if (r.Destroyed) continue;
                    foreach (var t in r.Actor.Tethers)
                        if (t.Id == 3u && t.TargetId == viewer.Actor.Id)
                            yield return (EwExMakeCast(rule, r, ShadowbringersUltimateCatalog.TeaCircle6, viewer.Actor.Position, 0f, default), false, false);
                }
                break;
            case "P2IntermissionLimitCut" or "P3WormholeLimitCut":
                foreach (var (c, s) in EwExBaitOutlines(viewer, rule, TeaLimitCutBaits(), false)) yield return (c, s, false);
                break;
            case "P2IntermissionHawkBlaster" when TeaHawkSafeSpot(slot) is { } hawkSafe && Primary is { } pHawk:
                yield return (EwExMakeCast(rule, pHawk, ShadowbringersUltimateCatalog.TeaCircle1, hawkSafe, 0f, default), true, false);
                break;
            case "P2CompressedWaterLightning" when TeaWaterLightningImminent:
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, teaWaterLightningStacks, [])) yield return (c, s, false);
                break;
            case "P2Enumeration":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, teaP2EnumStacks, teaP2IceSpreads)) yield return (c, s, false);
                break;
            case "P2Flarethrower" when teaFlarethrowerSource != null:
                var ftNear = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, teaFlarethrowerSource.Actor.Position)).Actor;
                if (ReferenceEquals(ftNear, viewer))
                {
                    var rot = SbExAngleFromDirection(ftNear.Actor.Position.X - teaFlarethrowerSource.Actor.Position.X, ftNear.Actor.Position.Z - teaFlarethrowerSource.Actor.Position.Z);
                    yield return (EwExMakeCast(rule, teaFlarethrowerSource, ShadowbringersUltimateCatalog.TeaFlarethrowerCone, teaFlarethrowerSource.Actor.Position, rot, default), false, false);
                }
                break;
            case "P2SuperJump" when TeaBruteJustice() is { Destroyed: false } sjSrc:
                var sjTarget = SbExLivingParty(false).MaxBy(x => DistanceSquared(x.Actor.Actor.Position, sjSrc.Actor.Position)).Actor;
                if (ReferenceEquals(sjTarget, viewer))
                    yield return (EwExMakeCast(rule, sjSrc, ShadowbringersUltimateCatalog.TeaCircle10, sjTarget.Actor.Position, 0f, default), false, false);
                break;
            case "P3TemporalStasis" when TeaAlexPrime() is { } tsAlex:
                if (TeaBruteJustice() is { } bjTs)
                    foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, bjTs.Actor.Position)).Take(2))
                        if (ReferenceEquals(p, viewer))
                            yield return (EwExMakeCast(rule, bjTs, ShadowbringersUltimateCatalog.TeaFlarethrowerCone, bjTs.Actor.Position,
                                SbExAngleFromDirection(p.Actor.Position.X - bjTs.Actor.Position.X, p.Actor.Position.Z - bjTs.Actor.Position.Z), default), false, false);
                if (TeaCruiseChaser() is { } ccTs)
                    foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, ccTs.Actor.Position)).Take(3))
                        if (ReferenceEquals(p, viewer))
                            yield return (EwExMakeCast(rule, ccTs, ShadowbringersUltimateCatalog.TeaAlphaSwordCone, ccTs.Actor.Position,
                                SbExAngleFromDirection(p.Actor.Position.X - ccTs.Actor.Position.X, p.Actor.Position.Z - ccTs.Actor.Position.Z), default), false, false);
                yield return (EwExMakeCast(rule, tsAlex, ShadowbringersUltimateCatalog.TeaCircle1, TeaTemporalSafeSpot(slot, viewer), 0f, default), true, false);
                break;
            case "P3ChasteningHeat":
                foreach (var (c, s) in EwExBaitOutlines(viewer, rule, teaChasteningBaits, true)) yield return (c, s, false);
                break;
            case "P3Inception1" when TeaAllSpheresSpawned && slot is >= 0 and < 64 && TeaAlexPrime() is { } alex1:
                foreach (var (ps, p) in SbExLivingParty(false))
                {
                    var sphere = ps is >= 0 and < 64 ? teaSphereTethers[ps] : null;
                    if (sphere != null)
                    {
                        if (!sphere.Actor.Dead)
                            yield return (EwExMakeCast(rule, sphere, ShadowbringersUltimateCatalog.TeaCircle6, p.Actor.Position, 0f, default), false, false);
                    }
                    else if (!TeaCrystalsDone)
                    {
                        yield return (EwExMakeCast(rule, alex1, ShadowbringersUltimateCatalog.TeaCircle5, p.Actor.Position, 0f, default), false, false);
                    }
                }
                if (teaSphereTethers[slot] is { } mySphere)
                {
                    if (!mySphere.Actor.Dead)
                        yield return (EwExMakeCast(rule, alex1, ShadowbringersUltimateCatalog.TeaCircle1, teaInception1Spots[slot], 0f, default), true, false);
                }
                else if (!TeaCrystalsDone)
                {
                    var b = teaInception1Spots[slot];
                    yield return (EwExMakeCast(rule, alex1, ShadowbringersUltimateCatalog.TeaCircle1, b + new Vector3(-5f, 0f, -5f), 0f, default), true, false);
                    yield return (EwExMakeCast(rule, alex1, ShadowbringersUltimateCatalog.TeaCircle1, b + new Vector3(-5f, 0f, +5f), 0f, default), true, false);
                    yield return (EwExMakeCast(rule, alex1, ShadowbringersUltimateCatalog.TeaCircle1, b + new Vector3(+5f, 0f, -5f), 0f, default), true, false);
                    yield return (EwExMakeCast(rule, alex1, ShadowbringersUltimateCatalog.TeaCircle1, b + new Vector3(+5f, 0f, +5f), 0f, default), true, false);
                }
                break;
            case "P3Inception2" when teaInception2Aetheroplasms >= 4 && TeaBruteJustice() is { } bjInc:
                var nearInc = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, bjInc.Actor.Position)).Actor;
                if (nearInc != null && (teaInception2Tetrashatters != 4 || ReferenceEquals(nearInc, viewer)))
                {
                    var rot = SbExAngleFromDirection(nearInc.Actor.Position.X - bjInc.Actor.Position.X, nearInc.Actor.Position.Z - bjInc.Actor.Position.Z);
                    yield return (EwExMakeCast(rule, bjInc, ShadowbringersUltimateCatalog.TeaFlarethrowerCone, bjInc.Actor.Position, rot, default), false, false);
                }
                break;
            case "P3Inception3EarlyHints" when teaInception3EarlySpots != null && slot is >= 0 and < 8 && TeaTrueHeart() is { } h:
                yield return (EwExMakeCast(rule, h, ShadowbringersUltimateCatalog.TeaCircle1, teaInception3EarlySpots[slot], 0f, default), true, false);
                break;
            case "P3Inception3Debuffs" when teaInception3SharedSentence != null:
                var i3Stack = new List<EwExStackEntry> { new(teaInception3SharedSentence, 4f, default, 3, int.MaxValue, teaInception3AvoidMask) };
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, i3Stack, [])) yield return (c, s, false);
                break;
            case "P3Inception4Hints" when teaInception4Spots != null && slot is >= 0 and < 8 && TeaBruteJustice() is { } bj4:
                foreach (var sp in teaInception4Spots[slot])
                    yield return (EwExMakeCast(rule, bj4, ShadowbringersUltimateCatalog.TeaCircle1, sp, 0f, default), true, false);
                break;
            case "P3Inception4Cleaves" when TeaCruiseChaser() is { } ccInc4:
                foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, ccInc4.Actor.Position)).Take(3))
                    if (ReferenceEquals(p, viewer))
                        yield return (EwExMakeCast(rule, ccInc4, ShadowbringersUltimateCatalog.TeaAlphaSwordCone, ccInc4.Actor.Position,
                            SbExAngleFromDirection(p.Actor.Position.X - ccInc4.Actor.Position.X, p.Actor.Position.Z - ccInc4.Actor.Position.Z), default), false, false);
                break;
            case "P3WormholeRepentance" when slot is >= 0 and < 64 && TeaAlexPrime() is { } wAlex && teaPlayerOrder[slot] > 0:
                var wOrder = teaPlayerOrder[slot];
                var radii = new[] { 8f, 6f, 3f };
                if (TeaWormholeNumSoaks < 3)
                {
                    var ddx = wAlex.Actor.Position.X - Center.X; var ddz = wAlex.Actor.Position.Z - Center.Z;
                    var len = MathF.Sqrt(ddx * ddx + ddz * ddz);
                    var (toX, toZ) = len > 0f ? (ddx / len, ddz / len) : (0f, 0f);
                    var odd = (wOrder & 1) != 0;
                    var sideX = odd ? -toZ : toZ; var sideZ = odd ? toX : -toX;
                    var soak = TeaWormholeShouldSoak(wOrder, TeaWormholeNumSoaks);
                    foreach (var w in teaWormholes)
                    {
                        var good = soak && (sideX * (w.X - Center.X) + sideZ * (w.Z - Center.Z)) > 0f;
                        yield return (EwExMakeCast(rule, wAlex, new CircleTemplate(radii[TeaWormholeNumSoaks]), w, 0f, default), good, false);
                    }
                    if ((!soak || !teaWormholeChakramsDone) && TeaWormholeSafeSpotOffset(viewer, wOrder) is { } safeOff)
                        yield return (EwExMakeCast(rule, wAlex, ShadowbringersUltimateCatalog.TeaCircle1, Center + safeOff, 0f, default), true, false);
                }
                break;
            case "P3WormholeIncineratingHeat":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, teaIncineratingStacks, [])) yield return (c, s, false);
                break;
            case "P3WormholeEnumeration":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, teaWormholeEnumStacks, [])) yield return (c, s, false);
                break;
            case "P4FinalWordDebuffs" when !TeaFinalWordDone && slot is >= 0 and < 64 && teaFinalWordDebuffs[slot] != 0 && TeaPerfectAlex() is { } fwPa:
                yield return (EwExMakeCast(rule, fwPa, ShadowbringersUltimateCatalog.TeaCircle1, Center + TeaFinalWordSafeOffset(teaFinalWordDebuffs[slot]), 0f, default), true, false);
                break;
            case "P4OpticalSight":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, teaP4OptStacks, teaP4OptSpreads)) yield return (c, s, false);
                break;
            case "P4OrdainedPunishment":
                foreach (var (c, s) in EwExBaitOutlines(viewer, rule, teaOrdainedPunishBaits, true)) yield return (c, s, false);
                break;
            case "P4FateCalibrationAlphaDebuffs":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, teaAlphaStacks, teaAlphaSpreads)) yield return (c, s, false);
                break;
            case "P4FateCalibrationAlphaSacrament" when teaAlphaSacramentSpots != null && slot is >= 0 and < 64 && TeaPerfectAlex() is { } saPa:
                yield return (EwExMakeCast(rule, saPa, ShadowbringersUltimateCatalog.TeaCircle1, teaAlphaSacramentSpots[slot], 0f, default), true, false);
                break;
            case "P4FateCalibrationBetaDebuffs" when !TeaBetaDebuffsDone && slot is >= 0 and < 64 && teaBetaDebuffs[slot] != 0 && TeaPerfectAlex() is { } fbPa:
                yield return (EwExMakeCast(rule, fbPa, ShadowbringersUltimateCatalog.TeaCircle1, Center + TeaBetaSafeOffset(slot), 0f, default), true, false);
                break;
            case "P4FateCalibrationBetaJJump" when TeaBetaJumpShow:
                foreach (var src in teaBetaJumpers)
                {
                    var tgt = SbExLivingParty(false).MaxBy(x => DistanceSquared(x.Actor.Actor.Position, src.Actor.Position)).Actor;
                    if (ReferenceEquals(tgt, viewer))
                        yield return (EwExMakeCast(rule, src, ShadowbringersUltimateCatalog.TeaCircle10, tgt.Actor.Position, 0f, default), false, false);
                }
                break;
            case "P4FateCalibrationBetaOpticalSight":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, teaBetaOptStacks, teaBetaOptSpreads)) yield return (c, s, false);
                break;
            case "P4IrresistibleGrace":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, teaGraceStacks, [])) yield return (c, s, false);
                break;
            case "P4TemporalPrison" when TeaPerfectAlex() is { } tpPa:
                for (var i = 0; i < teaPrisonTowers.Count; ++i)
                    yield return (EwExMakeCast(rule, tpPa, ShadowbringersUltimateCatalog.TeaCircle4, teaPrisonTowers[i].Pos, 0f, teaPrisonTowers[i].Act), true, false);
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool NoColor)> TeaForegroundLines(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var viewerId = Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? SourcePlayerId;
        var viewer = Actors.GetValueOrDefault(viewerId);
        if (viewer == null) yield break;
        var slot = SbExSlot(viewer);

        switch (rule.Component)
        {
            case "P1JagdDolls":
                foreach (var doll in teaDolls)
                {
                    if (doll.Destroyed || !doll.Actor.Targetable || doll.Actor.Dead) continue;
                    foreach (var t in doll.Actor.Tethers)
                        if (t.Id != 0 && Actors.GetValueOrDefault(t.TargetId) is { } tgt)
                            yield return (doll.Actor.Position, tgt.Actor.Position, false, true);
                }
                break;
            case "P1Drainage":
                foreach (var r in teaLiquidRage)
                {
                    if (r.Destroyed) continue;
                    foreach (var t in r.Actor.Tethers)
                        if (t.Id == 3u && Actors.GetValueOrDefault(t.TargetId) is { } p)
                            yield return (r.Actor.Position, p.Actor.Position, AlthykTank(p), !AlthykTank(p));
                }
                break;
            case "P2Nisi" when TeaNisiPassPartnerSlot(slot) is var partnerSlot && partnerSlot >= 0:
                var partner = SbExLivingParty(false).FirstOrDefault(p => p.Slot == partnerSlot).Actor;
                if (partner != null)
                    yield return (viewer.Actor.Position, partner.Actor.Position, false, true);
                break;
            case "P3TemporalStasis" when slot is >= 0 and < 64 && teaTemporalMechanics[slot] is 2 or 3:
                BozjaActor? tsPartner = null;
                foreach (var (ps, pa) in SbExLivingParty(false))
                    if (ps != slot && ps is >= 0 and < 64 && teaTemporalMechanics[ps] == teaTemporalMechanics[slot]) tsPartner = pa;
                if (tsPartner != null)
                {
                    var dSq = DistanceSquared(viewer.Actor.Position, tsPartner.Actor.Position);
                    var safe = teaTemporalMechanics[slot] == 2 ? dSq <= 25f : dSq >= 300f;
                    yield return (viewer.Actor.Position, tsPartner.Actor.Position, safe, !safe);
                }
                break;
            case "P3Inception1" when TeaAllSpheresSpawned:
                foreach (var (ps, p) in SbExLivingParty(false))
                    if (ps is >= 0 and < 64 && teaSphereTethers[ps] is { Actor.Dead: false } sph)
                        yield return (sph.Actor.Position, p.Actor.Position, ps == slot, ps != slot);
                break;
            case "P3Inception3Debuffs" when slot is >= 0 and < 64 && (teaInception3TetherMask & (1UL << slot)) != 0:
                var rem = teaInception3TetherMask & ~(1UL << slot);
                var pSlot = rem != 0 ? BitOperations.TrailingZeroCount(rem) : -1;
                var iPartner = SbExLivingParty(false).FirstOrDefault(p => p.Slot == pSlot).Actor;
                if (iPartner != null)
                {
                    var safe = DistanceSquared(iPartner.Actor.Position, viewer.Actor.Position) >= 900f;
                    yield return (viewer.Actor.Position, iPartner.Actor.Position, safe, !safe);
                }
                break;
            case "P4FinalWordDebuffs" or "P4FateCalibrationBetaDebuffs" when slot is >= 0 and < 64:
                var debuffs = rule.Component == "P4FinalWordDebuffs" ? teaFinalWordDebuffs : teaBetaDebuffs;
                var done = rule.Component == "P4FinalWordDebuffs" ? TeaFinalWordDone : TeaBetaDebuffsDone;
                var lightB = rule.Component == "P4FinalWordDebuffs" ? teaFinalWordLightBeacon : teaBetaLightBeacon;
                var darkB = rule.Component == "P4FinalWordDebuffs" ? teaFinalWordDarkBeacon : teaBetaDarkBeacon;
                if (!done && debuffs[slot] == 2 && lightB != null)
                {
                    var dSq = DistanceSquared(viewer.Actor.Position, lightB.Actor.Position);
                    Vector3 toPos;
                    if (dSq <= 400f) toPos = lightB.Actor.Position;
                    else
                    {
                        var len = MathF.Sqrt(dSq);
                        toPos = viewer.Actor.Position + 20f * ((lightB.Actor.Position - viewer.Actor.Position) / len);
                    }
                    yield return (viewer.Actor.Position, toPos, false, true);
                }
                else if (!done && debuffs[slot] == 4 && darkB != null)
                {
                    var toPos = away(viewer.Actor.Position, darkB.Actor.Position, 20f);
                    yield return (viewer.Actor.Position, toPos, false, true);
                }
                break;
        }

        static Vector3 away(Vector3 pos, Vector3 src, float dist)
        {
            var dx = pos.X - src.X; var dz = pos.Z - src.Z;
            var len = MathF.Sqrt(dx * dx + dz * dz);
            if (len <= 0.001f) return pos;
            return pos + dist * new Vector3(dx / len, 0f, dz / len);
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> TeaMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P2IntermissionHawkBlaster" when TeaHawkSafeSpot(slot) is { } safe:
                yield return (viewer.Actor.Position, safe, true);
                break;
            case "P3TemporalStasis":
                yield return (viewer.Actor.Position, TeaTemporalSafeSpot(slot, viewer), true);
                break;
            case "P3Inception3EarlyHints" when teaInception3EarlySpots != null && slot is >= 0 and < 8:
                yield return (viewer.Actor.Position, teaInception3EarlySpots[slot], true);
                break;
            case "P3Inception4Hints" when teaInception4Spots != null && slot is >= 0 and < 8:
                foreach (var sp in teaInception4Spots[slot])
                    yield return (viewer.Actor.Position, sp, true);
                break;
            case "P3WormholeRepentance" when slot is >= 0 and < 64 && TeaAlexPrime() != null && teaPlayerOrder[slot] > 0:
                var order = teaPlayerOrder[slot];
                if (TeaWormholeNumSoaks < 3 && (!TeaWormholeShouldSoak(order, TeaWormholeNumSoaks) || !teaWormholeChakramsDone)
                    && TeaWormholeSafeSpotOffset(viewer, order) is { } off)
                    yield return (viewer.Actor.Position, Center + off, true);
                break;
            case "P4FinalWordDebuffs" when !TeaFinalWordDone && slot is >= 0 and < 64 && teaFinalWordDebuffs[slot] != 0:
                yield return (viewer.Actor.Position, Center + TeaFinalWordSafeOffset(teaFinalWordDebuffs[slot]), true);
                break;
            case "P4FateCalibrationAlphaSacrament" when teaAlphaSacramentSpots != null && slot is >= 0 and < 64:
                yield return (viewer.Actor.Position, teaAlphaSacramentSpots[slot], true);
                break;
            case "P4FateCalibrationBetaDebuffs" when !TeaBetaDebuffsDone && slot is >= 0 and < 64 && teaBetaDebuffs[slot] != 0:
                yield return (viewer.Actor.Position, Center + TeaBetaSafeOffset(slot), true);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool ObjectColor, bool ImportantCyan)> TeaImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P1Drainage":
                foreach (var (_, p) in SbExLivingParty(false))
                {
                    if (ReferenceEquals(p, viewer)) continue;
                    var tethered = teaLiquidRage.Any(r => !r.Destroyed && r.Actor.Tethers.Any(t => t.Id == 3u && t.TargetId == p.Actor.Id));
                    if (tethered) yield return (p, true, false, false);
                }
                break;
            case "P2CompressedWaterLightning" when TeaWaterLightningImminent:
                foreach (var s in teaWaterLightningStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                break;
            case "P2Enumeration":
                foreach (var s in teaP2EnumStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                foreach (var s in teaP2IceSpreads)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, true, false, false);
                break;
            case "P3Inception3Debuffs" when teaInception3SharedSentence != null:
                if (!teaInception3SharedSentence.Destroyed && !teaInception3SharedSentence.Actor.Dead && !ReferenceEquals(teaInception3SharedSentence, viewer))
                    yield return (teaInception3SharedSentence, false, false, true);
                break;
            case "P3WormholeIncineratingHeat":
                foreach (var s in teaIncineratingStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                break;
            case "P3WormholeEnumeration":
                foreach (var s in teaWormholeEnumStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                break;
            case "P4OpticalSight":
                foreach (var s in teaP4OptStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                foreach (var s in teaP4OptSpreads)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, true, false, false);
                break;
            case "P4FateCalibrationAlphaDebuffs":
                foreach (var s in teaAlphaStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                foreach (var s in teaAlphaSpreads)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, true, false, false);
                break;
            case "P4FateCalibrationBetaOpticalSight":
                foreach (var s in teaBetaOptStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                foreach (var s in teaBetaOptSpreads)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, true, false, false);
                break;
            case "P4IrresistibleGrace":
                foreach (var s in teaGraceStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool IsDanger)> TeaDrawActors()
    {
        if (StormbloodUltimatePhase == 0)
        {
            if (Primary is { Destroyed: false } p1) yield return (p1, false, true);
            if (TeaLiquidHand() is { Destroyed: false } h1) yield return (h1, false, true);
        }
        else if (StormbloodUltimatePhase == 1)
        {
            if (TeaBruteJustice() is { Destroyed: false } bj) yield return (bj, false, true);
            if (TeaCruiseChaser() is { Destroyed: false } cc) yield return (cc, false, true);
        }
        else if (StormbloodUltimatePhase == 2)
        {
            if (TeaAlexPrime() is { Destroyed: false, Actor.Targetable: true, Actor.Dead: false } ap) yield return (ap, false, true);
            if (TeaTrueHeart() is { Destroyed: false, Actor.Targetable: true, Actor.Dead: false } th) yield return (th, false, true);
            if (SbUltHas("P3TemporalStasis"))
            {
                if (TeaBruteJustice() is { Destroyed: false } bjt) yield return (bjt, false, true);
                if (TeaCruiseChaser() is { Destroyed: false } cct) yield return (cct, false, true);
            }
        }
        else if (StormbloodUltimatePhase == 3 && TeaPerfectAlex() is { Destroyed: false, Actor.Targetable: true, Actor.Dead: false } pa)
        {
            yield return (pa, false, true);
        }
        if (SbUltHas("P1JagdDolls"))
            foreach (var d in teaDolls)
                if (!d.Destroyed && d.Actor.Targetable && !d.Actor.Dead)
                    yield return (d, true, false);
        if (SbUltHas("P2PlasmaShield"))
            foreach (var s in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2C4Fu && a.Actor.Targetable && !a.Actor.Dead))
                yield return (s, false, true);
        if (SbUltHas("P3Inception1"))
            foreach (var sp in teaPlasmaspheres)
                if (!sp.Destroyed && !sp.Actor.Dead)
                    yield return (sp, true, false);
    }

    private IEnumerable<BozjaHint> TeaHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P1FluidSwing":
                foreach (var h in EwUnCleaveHints(viewer, ShadowbringersUltimateCatalog.TEAPrimaryOid, ShadowbringersUltimateCatalog.TeaFluidSwingCone)) yield return h;
                break;
            case "P1FluidStrike":
                foreach (var h in EwUnCleaveHints(viewer, 0x2C48u, ShadowbringersUltimateCatalog.TeaFluidStrikeCone)) yield return h;
                break;
            case "P1Cascade":
                if (Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x1E9998u && a.Actor.EventState != 7 && DistanceSquared(viewer.Actor.Position, a.Actor.Position) <= 49f))
                    yield return new("GTFO from voidzone!");
                break;
            case "P1Embolus":
                if (Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x2C4Bu && !a.Actor.Dead
                    && ShadowbringersUltimateCatalog.TeaEmbolusCapsule8.Contains(a.Actor.Position, a.Actor.Rotation, viewer.Actor.Position)))
                    yield return new("GTFO from voidzone!");
                break;
            case "P1ProteanWaveLiquidInvisFixed" when Primary is { } pFixed:
                if (SbExConeCheck(viewer.Actor.Position, pFixed.Actor.Position, 40f, pFixed.Actor.Rotation, 15f * MathF.PI / 180f))
                    yield return new("GTFO from aoe!");
                break;
            case "P1ProteanWaveTornadoInvis":
                foreach (var h in EwExBaitHints(viewer, teaLiquidRage.Where(r => !r.Destroyed).SelectMany(r =>
                {
                    var near = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, r.Actor.Position)).Actor;
                    return near != null ? new[] { new EwExBait(r, near, ShadowbringersUltimateCatalog.TeaProteanCone, default) } : [];
                }), false, 0)) yield return h;
                break;
            case "P1JagdDolls":
                if (TeaJagdDollExhausts < 2 && teaDolls.Count(d => !d.Destroyed && d.Actor.Targetable && !d.Actor.Dead
                    && DistanceSquared(viewer.Actor.Position, d.Actor.Position) <= 8.8f * 8.8f) > 1)
                    yield return new("GTFO from exhaust intersection");
                break;
            case "P1Drainage":
                if (slot is >= 0 and < 64)
                {
                    var tethered = teaLiquidRage.Any(r => !r.Destroyed && r.Actor.Tethers.Any(t => t.Id == 3u && t.TargetId == viewer.Actor.Id));
                    if (AlthykTank(viewer))
                    {
                        if (teaLiquidRage.Any(r => !r.Destroyed && r.Actor.Tethers.Any(t => t.Id == 3u)) && !tethered)
                            yield return new("Grab the tether!");
                    }
                    else if (tethered)
                    {
                        yield return new("Hit by tankbuster");
                    }
                }
                break;
            case "P1Throttle" when slot is >= 0 and < 64 && (teaThrottleMask & (1UL << slot)) != 0:
                yield return new("throttled");
                break;
            case "P2IntermissionLimitCut" or "P3WormholeLimitCut":
                if (slot is >= 0 and < 64 && teaPlayerOrder[slot] > 0)
                    yield return new($"Order: {teaPlayerOrder[slot]}", false);
                foreach (var h in EwExBaitHints(viewer, TeaLimitCutBaits(), false, 0)) yield return h;
                break;
            case "P2Nisi" when TeaNisiPassPartnerSlot(slot) >= 0:
                yield return new("Pass nisi!");
                break;
            case "P2CompressedWaterLightning" when TeaWaterLightningImminent:
                foreach (var h in EwExUniformStackSpreadHints(viewer, teaWaterLightningStacks, [])) yield return h;
                break;
            case "P2Drainage":
                if (teaLiquidRage.Any(r => !r.Destroyed && DistanceSquared(viewer.Actor.Position, r.Actor.Position) <= 64f))
                    yield return new("GTFO from voidzone!");
                break;
            case "P2Enumeration":
                foreach (var h in EwExUniformStackSpreadHints(viewer, teaP2EnumStacks, teaP2IceSpreads)) yield return h;
                break;
            case "P2Flarethrower" when teaFlarethrowerSource != null:
                var ftNear = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, teaFlarethrowerSource.Actor.Position)).Actor;
                if (ftNear != null)
                {
                    var baits = new[] { new EwExBait(teaFlarethrowerSource, ftNear, ShadowbringersUltimateCatalog.TeaFlarethrowerCone, default) };
                    foreach (var h in EwExBaitHints(viewer, baits, false, teaFlarethrowerForbidden)) yield return h;
                    if (ReferenceEquals(ftNear, viewer))
                    {
                        var dir = SbExAngleFromDirection(viewer.Actor.Position.X - teaFlarethrowerSource.Actor.Position.X,
                            viewer.Actor.Position.Z - teaFlarethrowerSource.Actor.Position.Z);
                        if (teaLiquidRage.Any(r => !r.Destroyed && !SbExConeCheck(r.Actor.Position, teaFlarethrowerSource.Actor.Position, 100f, dir, 45f * MathF.PI / 180f)))
                            yield return new("Aim towards tornado!");
                    }
                }
                break;
            case "P2PropellerWind":
                if (teaPropellerSight.Safezones.Count != 0 && teaPropellerSight.Origin is { } pOrigin)
                {
                    var s = teaPropellerSight.Safezones[0];
                    if (s.ShapeOverride is BozjaMeteorTemplate meteor && !meteor.Geometry.Contains(viewer.Actor.Position)
                        && DistanceSquared(viewer.Actor.Position, pOrigin) < 2500f)
                        yield return new("Hide behind obstacle!");
                }
                break;
            case "P2SuperJump" when TeaBruteJustice() is { Destroyed: false } sjSrc:
                var sjHintTarget = SbExLivingParty(false).MaxBy(x => DistanceSquared(x.Actor.Actor.Position, sjSrc.Actor.Position)).Actor;
                if (sjHintTarget != null)
                    foreach (var h in EwExBaitHints(viewer, [new EwExBait(sjSrc, sjHintTarget, ShadowbringersUltimateCatalog.TeaCircle10, default)], true, 0))
                        yield return h;
                break;
            case "P2DoubleRocketPunch" when teaDoubleRocketSource != null:
                foreach (var h in TeaSharedTankbusterHints(viewer, Actors.GetValueOrDefault(teaDoubleRocketSource.Actor.TargetId), 3f))
                    yield return h;
                break;
            case "P3Inception4Cleaves" when TeaCruiseChaser() is { } ccInc4:
                var baits3Hints = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, ccInc4.Actor.Position)).Take(3)
                    .Select(x => new EwExBait(ccInc4, x.Actor, ShadowbringersUltimateCatalog.TeaAlphaSwordCone, default));
                foreach (var h in EwExBaitHints(viewer, baits3Hints, false, 0)) yield return h;
                break;
            case "P3DivineSpear":
                foreach (var h in EwUnCleaveHints(viewer, 0x2C53u, ShadowbringersUltimateCatalog.TeaDivineSpearCone)) yield return h;
                break;
            case "P3TemporalStasis":
            {
                ulong forbidden = 0;
                for (var i = 0; i < 64; ++i)
                    if (teaTemporalMechanics[i] == 1) forbidden |= 1UL << i;
                foreach (var h in EwExBaitHints(viewer, TeaTemporalStasisBaits(), false, forbidden)) yield return h;
                if (slot is >= 0 and < 64 && teaTemporalMechanics[slot] is 2 or 3)
                {
                    foreach (var (ps, pa) in SbExLivingParty(false))
                        if (ps != slot && ps is >= 0 and < 64 && teaTemporalMechanics[ps] == teaTemporalMechanics[slot])
                        {
                            var dSq = DistanceSquared(viewer.Actor.Position, pa.Actor.Position);
                            if (teaTemporalMechanics[slot] == 2 && dSq > 25f) yield return new("Stay closer to partner!");
                            else if (teaTemporalMechanics[slot] == 3 && dSq < 900f) yield return new("Stay farther from partner!");
                        }
                }
                break;
            }
            case "P3Inception1" when TeaAllSpheresSpawned && slot is >= 0 and < 64:
                if (teaSphereTethers[slot] is { } sph)
                {
                    if (!sph.Actor.Dead && SbExLivingParty(false).Any(x => x.Slot != slot && x.Slot is >= 0 and < 64 && teaSphereTethers[x.Slot] != null
                        && DistanceSquared(x.Actor.Actor.Position, viewer.Actor.Position) <= 144f))
                        yield return new("GTFO from other tethers!");
                }
                else if (!TeaCrystalsDone)
                {
                    if (SbExLivingParty(false).Any(x => x.Slot != slot && x.Slot is >= 0 and < 64 && teaSphereTethers[x.Slot] == null
                        && DistanceSquared(x.Actor.Actor.Position, viewer.Actor.Position) <= 100f))
                        yield return new("GTFO from other crystals!");
                }
                break;
            case "P3Inception3Debuffs":
                if (teaInception3SharedSentence != null)
                {
                    var i3Stack = new List<EwExStackEntry> { new(teaInception3SharedSentence, 4f, default, 3, int.MaxValue, teaInception3AvoidMask) };
                    foreach (var h in EwExUniformStackSpreadHints(viewer, i3Stack, [])) yield return h;
                }
                if (slot is >= 0 and < 64 && (teaInception3TetherMask & (1UL << slot)) != 0)
                {
                    var rem = teaInception3TetherMask & ~(1UL << slot);
                    var pSlot = rem != 0 ? BitOperations.TrailingZeroCount(rem) : -1;
                    var partner = SbExLivingParty(false).FirstOrDefault(p => p.Slot == pSlot).Actor;
                    if (partner != null && DistanceSquared(partner.Actor.Position, viewer.Actor.Position) < 900f)
                        yield return new("Stay farther from partner!");
                }
                break;
            case "P3WormholeRepentance" when slot is >= 0 and < 64 && TeaAlexPrime() is { } wAlex && teaWormholeChakramsDone
                && TeaWormholeNumSoaks < 3 && teaPlayerOrder[slot] > 0:
                var soak = TeaWormholeShouldSoak(teaPlayerOrder[slot], TeaWormholeNumSoaks);
                var rad = new[] { 8f, 6f, 3f }[TeaWormholeNumSoaks];
                var soaking = teaWormholes.Any(w => DistanceSquared(viewer.Actor.Position, w) <= rad * rad);
                if (soaking != soak)
                    yield return new(soak ? "Soak the wormhole!" : "GTFO from wormhole!");
                break;
            case "P3WormholeIncineratingHeat":
                foreach (var h in EwExUniformStackSpreadHints(viewer, teaIncineratingStacks, [])) yield return h;
                break;
            case "P3WormholeEnumeration":
                foreach (var h in EwExUniformStackSpreadHints(viewer, teaWormholeEnumStacks, [])) yield return h;
                break;
            case "P4FinalWordDebuffs" or "P4FateCalibrationBetaDebuffs" when slot is >= 0 and < 64:
                var debuffs = rule.Component == "P4FinalWordDebuffs" ? teaFinalWordDebuffs : teaBetaDebuffs;
                var done = rule.Component == "P4FinalWordDebuffs" ? TeaFinalWordDone : TeaBetaDebuffsDone;
                var lightB = rule.Component == "P4FinalWordDebuffs" ? teaFinalWordLightBeacon : teaBetaLightBeacon;
                var darkB = rule.Component == "P4FinalWordDebuffs" ? teaFinalWordDarkBeacon : teaBetaDarkBeacon;
                if (!done && debuffs[slot] == 2 && lightB != null && DistanceSquared(viewer.Actor.Position, lightB.Actor.Position) < 484f)
                    yield return new("Move away from light beacon!");
                else if (!done && debuffs[slot] == 4 && darkB != null)
                {
                    var dx = viewer.Actor.Position.X - darkB.Actor.Position.X;
                    var dz = viewer.Actor.Position.Z - darkB.Actor.Position.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    var dest = len > 0.001f ? viewer.Actor.Position + 20f * new Vector3(dx / len, 0f, dz / len) : viewer.Actor.Position;
                    if (!TEAContains(dest)) yield return new("Aim away from wall!");
                    if (dx * dx + dz * dz > 25f) yield return new("Move closer to dark beacon!");
                }
                break;
            case "P4FinalWordStillnessMotion" or "P4FateCalibrationAlphaStillnessMotion" when slot is >= 0 and < 64:
                var st = rule.Component == "P4FinalWordStillnessMotion" ? teaFinalWordStates[slot] : teaAlphaStates[slot];
                if (st.Req != 0 && st.Act != default && st.Act <= Now.AddSeconds(1000d))
                {
                    var moved = viewer.Actor.Position != viewer.PrevPosition;
                    if (st.Req == 2 && (moved || viewer.Actor.Cast != null || viewer.Actor.TargetId != 0))
                        yield return new("Stop everything!");
                    else if (st.Req == 1 && !moved)
                        yield return new("Move!");
                }
                break;
            case "P4OpticalSight":
                foreach (var h in EwExUniformStackSpreadHints(viewer, teaP4OptStacks, teaP4OptSpreads)) yield return h;
                break;
            case "P4OrdainedCapitalPunishment" when teaCapitalPunishmentSource != null:
                foreach (var h in TeaSharedTankbusterHints(viewer, Actors.GetValueOrDefault(teaCapitalPunishmentSource.Actor.TargetId), 4f))
                    yield return h;
                break;
            case "P4OrdainedPunishment":
                foreach (var h in EwExBaitHints(viewer, teaOrdainedPunishBaits, true, 0)) yield return h;
                break;
            case "P4FateCalibrationAlphaDebuffs":
                foreach (var h in EwExUniformStackSpreadHints(viewer, teaAlphaStacks, teaAlphaSpreads)) yield return h;
                break;
            case "P4FateCalibrationBetaJJump" when TeaBetaJumpShow:
                foreach (var h in EwExBaitHints(viewer, TeaBetaJumpBaits(), true, 0)) yield return h;
                break;
            case "P4FateCalibrationBetaOpticalSight":
                foreach (var h in EwExUniformStackSpreadHints(viewer, teaBetaOptStacks, teaBetaOptSpreads)) yield return h;
                break;
            case "P4IrresistibleGrace":
                foreach (var h in EwExUniformStackSpreadHints(viewer, teaGraceStacks, [])) yield return h;
                break;
            case "P4TemporalPrison":
                foreach (var h in DtSavTowerHints(viewer, TeaPrisonTowers())) yield return h;
                break;
        }
    }

    private static bool TEAContains(Vector3 p)
    {
        var dx = p.X - ShadowbringersUltimateCatalog.TEACenter.X;
        var dz = p.Z - ShadowbringersUltimateCatalog.TEACenter.Z;
        return dx * dx + dz * dz <= 400f;
    }

    private (string Mode, DateTime Activation)? TeaSpecialMode(BozjaActor? viewer)
    {
        if (!Active || viewer == null) return null;
        var slot = SbExSlot(viewer);
        if (slot is < 0 or >= 64) return null;
        (int Req, DateTime Act) st = default;
        if (SbUltHas("P4FinalWordStillnessMotion") && teaFinalWordStates[slot].Req != 0)
            st = teaFinalWordStates[slot];
        else if (SbUltHas("P4FateCalibrationAlphaStillnessMotion") && teaAlphaStates[slot].Req != 0)
            st = teaAlphaStates[slot];
        if (st.Req == 0 || st.Act == default) return null;
        return st.Req switch
        {
            1 => ("Freezing", st.Act),
            2 => ("Pyretic", st.Act),
            _ => null,
        };
    }

    private IEnumerable<string> TeaGlobalHints(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P1HandOfPain" when TeaLiquidHand() is { } hand && Primary is { Actor.MaxHp: > 0 } p:
                var diff = (int)(hand.Actor.Hp - p.Actor.Hp) * 100.0f / p.Actor.MaxHp;
                yield return $"Hand HP: {(diff > 0f ? "+" : "")}{diff:f1}%";
                break;
            case "P1HandOfPartingPrayer":
                var mState = TeaLiquidHand()?.Actor.ModelState ?? 0;
                if (mState == 19) yield return "Split boss & hand";
                else if (mState == 20) yield return "Stack boss & hand";
                break;
            case "P3ChasteningHeat" when teaChasteningBaits.Any(b => !b.Source.Actor.Dead):
                yield return "Tankbuster cleave";
                break;
            case "P4FateCalibrationAlphaStillnessMotion" when teaAlphaFirstReq != 0:
                var f = teaAlphaFirstReq == 1 ? "Move" : "Stay";
                var s = teaAlphaSecondReq switch { 1 => "Move", 2 => "Stay", _ => "???" };
                yield return $"Movement: {f} -> {s}";
                break;
            case "P4FateCalibrationBetaOpticalSight" when teaBetaOptMech != 0:
                yield return $"{(teaBetaOptMech == 1 ? "Stack" : "Spread")} after jumps";
                break;
            case "P4OrdainedPunishment" when teaOrdainedPunishBaits.Any(b => !b.Source.Actor.Dead):
                yield return "Tankbuster cleave";
                break;
        }
    }

    private List<EwExBait> TeaTemporalStasisBaits()
    {
        var baits = new List<EwExBait>(5);
        if (TeaBruteJustice() is { } bjTs)
            foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, bjTs.Actor.Position)).Take(2))
                baits.Add(new(bjTs, p, ShadowbringersUltimateCatalog.TeaFlarethrowerCone, default));
        if (TeaCruiseChaser() is { } ccTs)
            foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, ccTs.Actor.Position)).Take(3))
                baits.Add(new(ccTs, p, ShadowbringersUltimateCatalog.TeaAlphaSwordCone, default));
        return baits;
    }

    private IEnumerable<BozjaHint> TeaSharedTankbusterHints(BozjaActor viewer, BozjaActor? target, float radius)
    {
        if (target == null) yield break;
        var sq = radius * radius;
        if (ReferenceEquals(target, viewer))
        {
            if (!SbExLivingParty(false).Any(x => !ReferenceEquals(x.Actor, viewer) && AlthykTank(x.Actor)
                && DistanceSquared(x.Actor.Actor.Position, target.Actor.Position) <= sq))
                yield return new("Stack with other tanks or press invuln!");
        }
        else if (AlthykTank(viewer))
        {
            if (DistanceSquared(viewer.Actor.Position, target.Actor.Position) > sq)
                yield return new("Stack with tank!");
        }
        else if (DistanceSquared(viewer.Actor.Position, target.Actor.Position) <= sq)
        {
            yield return new("GTFO from tank!");
        }
    }

    private IEnumerable<BozjaZone> TeaSharedTankbusterNavigation(
        BozjaActor viewer, BozjaRule rule, BozjaActor? source, BozjaActor? target,
        GeometryTemplate shape, float radius, DateTime act, string prefix)
    {
        if (source == null || target == null) yield break;
        if (!ReferenceEquals(target, viewer))
        {
            if (AlthykTank(viewer))
                yield return new($"{prefix}/safe", rule.Component, act, null, default, 0f, Join: [target.Actor.Position], JoinRadius: radius);
            else
                yield return new($"{prefix}/avoid", rule.Component, act, shape, target.Actor.Position, 0f);
        }
        else
        {
            foreach (var (_, p) in SbExLivingParty(false))
                if (!AlthykTank(p) && !ReferenceEquals(p, target))
                    yield return new($"{prefix}/spread/{p.BirthOrder}", rule.Component, act, shape, p.Actor.Position, 0f);
        }
    }

    private IEnumerable<BozjaDamage> TeaSharedTankbusterDamage(BozjaActor? source, DateTime act)
    {
        if (source == null) yield break;
        ulong mask = 0;
        foreach (var (s, p) in SbExLivingParty(false))
            if (s is >= 0 and < 64 && AlthykTank(p))
                mask |= 1UL << s;
        if (mask != 0)
            yield return new(mask, act, "Tankbuster");
    }

    private DtSavTower[] TeaPrisonTowers()
        => teaPrisonTowers.Select(t => new DtSavTower(t.Pos, 4f, 1, 1, 0UL, t.Act)).ToArray();

    private IEnumerable<EwExBait> TeaBetaJumpBaits()
    {
        foreach (var src in teaBetaJumpers)
        {
            var tgt = SbExLivingParty(false).MaxBy(x => DistanceSquared(x.Actor.Actor.Position, src.Actor.Position)).Actor;
            if (tgt != null)
                yield return new(src, tgt, ShadowbringersUltimateCatalog.TeaCircle10, default);
        }
    }

    private IEnumerable<BozjaZone> TeaNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P1FluidSwing":
                foreach (var z in EwUnCleaveNavigation(viewer, rule, ShadowbringersUltimateCatalog.TEAPrimaryOid, ShadowbringersUltimateCatalog.TeaFluidSwingCone)) yield return z;
                break;
            case "P1FluidStrike":
                foreach (var z in EwUnCleaveNavigation(viewer, rule, 0x2C48u, ShadowbringersUltimateCatalog.TeaFluidStrikeCone)) yield return z;
                break;
            case "P1Cascade":
                foreach (var z in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E9998u && a.Actor.EventState != 7))
                    yield return new($"tea/cascade/{z.BirthOrder}", rule.Component, default, ShadowbringersUltimateCatalog.TeaCircle7, z.Actor.Position, 0f, Obstacle: true);
                break;
            case "P1Embolus":
                foreach (var z in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2C4Bu && !a.Actor.Dead))
                {
                    yield return new($"tea/embolus/{z.BirthOrder}/1", rule.Component, Now.AddSeconds(1.1d), ShadowbringersUltimateCatalog.TeaEmbolusCapsule4, z.Actor.Position, z.Actor.Rotation);
                    yield return new($"tea/embolus/{z.BirthOrder}/2", rule.Component, Now.AddSeconds(3d), ShadowbringersUltimateCatalog.TeaEmbolusCapsule8, z.Actor.Position, z.Actor.Rotation);
                    yield return new($"tea/embolus/{z.BirthOrder}/3", rule.Component, Now.AddSeconds(10d), ShadowbringersUltimateCatalog.TeaEmbolusCapsule16, z.Actor.Position, z.Actor.Rotation);
                    yield return new($"tea/embolus/{z.BirthOrder}/4", rule.Component, DateTime.MaxValue, ShadowbringersUltimateCatalog.TeaEmbolusCapsule24, z.Actor.Position, z.Actor.Rotation);
                    yield return new($"tea/embolus/{z.BirthOrder}/obs", rule.Component, default, ShadowbringersUltimateCatalog.TeaCircle1, z.Actor.Position, 0f, Obstacle: true);
                }
                break;
            case "P1ProteanWaveLiquidInvisFixed" or "P2EyeOfTheChakram" or "P2IntermissionHawkBlaster"
                or "P2EarthMissileBaited" or "P2EarthMissileIce" or "P2HiddenMinefield" or "P2ApocalypticRay"
                or "P3Tetrashatter" or "P3Inception3Sacrament" or "P3ApocalypticRay"
                or "P4FateCalibrationAlphaSacrament" or "P4FateCalibrationBetaRadiantSacrament" or "P4AlmightyJudgment":
                foreach (var aoe in TeaVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"sbult/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                            aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "P1ProteanWaveLiquidInvisBaited" when Primary is { } pBait:
                var baits4 = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, pBait.Actor.Position)).Take(4)
                    .Select(x => new EwExBait(pBait, x.Actor, ShadowbringersUltimateCatalog.TeaProteanCone, default));
                foreach (var z in EwExBaitNavigation(viewer, rule, baits4, false)) yield return z;
                break;
            case "P1ProteanWaveTornadoVisBait" or "P1ProteanWaveTornadoInvis":
                foreach (var z in EwExBaitNavigation(viewer, rule, teaLiquidRage.Where(r => !r.Destroyed).SelectMany(r =>
                {
                    var near = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, r.Actor.Position)).Actor;
                    return near != null ? new[] { new EwExBait(r, near, ShadowbringersUltimateCatalog.TeaProteanCone, default) } : [];
                }), false)) yield return z;
                break;
            case "P1Drainage":
                foreach (var r in teaLiquidRage)
                {
                    if (r.Destroyed) continue;
                    foreach (var t in r.Actor.Tethers)
                        if (t.Id == 3u && t.TargetId != viewer.Actor.Id && Actors.GetValueOrDefault(t.TargetId) is { } tp)
                            yield return new($"tea/drainage/{r.BirthOrder}", rule.Component, default, ShadowbringersUltimateCatalog.TeaCircle6, tp.Actor.Position, 0f);
                }
                break;
            case "P2CompressedWaterLightning" when TeaWaterLightningImminent:
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, teaWaterLightningStacks, [])) yield return z;
                break;
            case "P2Drainage":
                foreach (var r in teaLiquidRage)
                    if (!r.Destroyed) yield return new($"tea/p2drainage/{r.BirthOrder}", rule.Component, default, ShadowbringersUltimateCatalog.TeaCircle8, r.Actor.Position, 0f, Obstacle: true);
                break;
            case "P2Enumeration":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, teaP2EnumStacks, teaP2IceSpreads)) yield return z;
                break;
            case "P2Flarethrower" when teaFlarethrowerSource != null:
                var ftNear = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, teaFlarethrowerSource.Actor.Position)).Actor;
                if (ftNear != null)
                    foreach (var z in EwExBaitNavigation(viewer, rule, [new EwExBait(teaFlarethrowerSource, ftNear, ShadowbringersUltimateCatalog.TeaFlarethrowerCone, default, teaFlarethrowerForbidden)], false))
                        yield return z;
                break;
            case "P2PropellerWind":
                foreach (var s in teaPropellerSight.Safezones)
                    yield return new($"tea/propeller/{s.Generation}", rule.Component, s.Activation, s.Shape, s.Origin, s.Rotation);
                break;
            case "P2DoubleRocketPunch" when teaDoubleRocketSource != null:
                foreach (var z in TeaSharedTankbusterNavigation(viewer, rule, teaDoubleRocketSource,
                    Actors.GetValueOrDefault(teaDoubleRocketSource.Actor.TargetId),
                    ShadowbringersUltimateCatalog.TeaCircle3, 3f, teaDoubleRocketAct, "tea/drp"))
                    yield return z;
                break;
            case "P2SuperJump" when TeaBruteJustice() is { Destroyed: false } sjSrc:
                var sjTgt = SbExLivingParty(false).MaxBy(x => DistanceSquared(x.Actor.Actor.Position, sjSrc.Actor.Position)).Actor;
                if (sjTgt != null)
                    foreach (var z in EwExBaitNavigation(viewer, rule, [new EwExBait(sjSrc, sjTgt, ShadowbringersUltimateCatalog.TeaCircle10, default)], true))
                        yield return z;
                break;
            case "P3TemporalStasis":
                foreach (var z in EwExBaitNavigation(viewer, rule, TeaTemporalStasisBaits(), false)) yield return z;
                break;
            case "P3ChasteningHeat":
                foreach (var z in EwExBaitNavigation(viewer, rule, teaChasteningBaits, true)) yield return z;
                break;
            case "P3DivineSpear":
                foreach (var z in EwUnCleaveNavigation(viewer, rule, 0x2C53u, ShadowbringersUltimateCatalog.TeaDivineSpearCone)) yield return z;
                break;
            case "P3Inception2" when teaInception2Aetheroplasms >= 4 && teaInception2Tetrashatters == 4 && TeaBruteJustice() is { } bjInc:
                var nearInc = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, bjInc.Actor.Position)).Actor;
                if (nearInc != null)
                    foreach (var z in EwExBaitNavigation(viewer, rule, [new EwExBait(bjInc, nearInc, ShadowbringersUltimateCatalog.TeaFlarethrowerCone, default, teaInception2Forbidden)], false))
                        yield return z;
                break;
            case "P3Inception3Debuffs" when teaInception3SharedSentence != null:
                var i3Stack = new List<EwExStackEntry> { new(teaInception3SharedSentence, 4f, default, 3, int.MaxValue, teaInception3AvoidMask) };
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, i3Stack, [])) yield return z;
                break;
            case "P3Inception4Cleaves" when TeaCruiseChaser() is { } ccInc4:
                var baits3 = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, ccInc4.Actor.Position)).Take(3)
                    .Select(x => new EwExBait(ccInc4, x.Actor, ShadowbringersUltimateCatalog.TeaAlphaSwordCone, default));
                foreach (var z in EwExBaitNavigation(viewer, rule, baits3, false)) yield return z;
                break;
            case "P3WormholeIncineratingHeat":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, teaIncineratingStacks, [])) yield return z;
                break;
            case "P3WormholeEnumeration":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, teaWormholeEnumStacks, [])) yield return z;
                break;
            case "P4OpticalSight":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, teaP4OptStacks, teaP4OptSpreads)) yield return z;
                break;
            case "P4OrdainedCapitalPunishment" when teaCapitalPunishmentSource != null:
                foreach (var z in TeaSharedTankbusterNavigation(viewer, rule, teaCapitalPunishmentSource,
                    Actors.GetValueOrDefault(teaCapitalPunishmentSource.Actor.TargetId),
                    ShadowbringersUltimateCatalog.TeaCircle4, 4f, teaCapitalPunishmentAct, "tea/ocp"))
                    yield return z;
                break;
            case "P4OrdainedPunishment":
                foreach (var z in EwExBaitNavigation(viewer, rule, teaOrdainedPunishBaits, true)) yield return z;
                break;
            case "P4FateCalibrationAlphaDebuffs":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, teaAlphaStacks, teaAlphaSpreads)) yield return z;
                break;
            case "P4FateCalibrationBetaJJump" when TeaBetaJumpShow:
                foreach (var z in EwExBaitNavigation(viewer, rule, TeaBetaJumpBaits(), true)) yield return z;
                break;
            case "P4FateCalibrationBetaOpticalSight":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, teaBetaOptStacks, teaBetaOptSpreads)) yield return z;
                break;
            case "P4IrresistibleGrace":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, teaGraceStacks, [])) yield return z;
                break;
            case "P4TemporalPrison":
                foreach (var z in DtSavTowerNavigation(viewer, rule, TeaPrisonTowers(), "tea/prison")) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> TeaDamage(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P2CompressedWaterLightning" when TeaWaterLightningImminent:
                foreach (var d in EwExUniformStackSpreadDamage(teaWaterLightningStacks, [])) yield return d;
                break;
            case "P2Enumeration":
                foreach (var d in EwExUniformStackSpreadDamage(teaP2EnumStacks, teaP2IceSpreads)) yield return d;
                break;
            case "P2DoubleRocketPunch":
                foreach (var d in TeaSharedTankbusterDamage(teaDoubleRocketSource, teaDoubleRocketAct)) yield return d;
                break;
            case "P3ChasteningHeat":
                foreach (var d in EwExBaitDamage(teaChasteningBaits, true, "Tankbuster")) yield return d;
                break;
            case "P3Inception3Debuffs" when teaInception3SharedSentence != null:
                var i3Stack = new List<EwExStackEntry> { new(teaInception3SharedSentence, 4f, default, 3, int.MaxValue, teaInception3AvoidMask) };
                foreach (var d in EwExUniformStackSpreadDamage(i3Stack, [])) yield return d;
                break;
            case "P3WormholeIncineratingHeat":
                foreach (var d in EwExUniformStackSpreadDamage(teaIncineratingStacks, [])) yield return d;
                break;
            case "P4OpticalSight":
                foreach (var d in EwExUniformStackSpreadDamage(teaP4OptStacks, teaP4OptSpreads)) yield return d;
                break;
            case "P4OrdainedCapitalPunishment":
                foreach (var d in TeaSharedTankbusterDamage(teaCapitalPunishmentSource, teaCapitalPunishmentAct)) yield return d;
                break;
            case "P4OrdainedPunishment":
                foreach (var d in EwExBaitDamage(teaOrdainedPunishBaits, true, "Tankbuster")) yield return d;
                break;
            case "P4FateCalibrationAlphaDebuffs":
                foreach (var d in EwExUniformStackSpreadDamage(teaAlphaStacks, teaAlphaSpreads)) yield return d;
                break;
            case "P4FateCalibrationBetaOpticalSight":
                foreach (var d in EwExUniformStackSpreadDamage(teaBetaOptStacks, teaBetaOptSpreads)) yield return d;
                break;
            case "P4IrresistibleGrace":
                foreach (var d in EwExUniformStackSpreadDamage(teaGraceStacks, [])) yield return d;
                break;
            case "P4TemporalPrison":
                foreach (var d in DtSavTowerDamage(TeaPrisonTowers())) yield return d;
                break;
        }
    }
}
