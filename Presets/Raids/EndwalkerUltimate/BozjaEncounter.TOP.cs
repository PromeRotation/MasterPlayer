using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsTOP => Definition == EndwalkerUltimateCatalog.TOP;

    private BozjaActor? topOpticalUnit;
    private BozjaActor? topOmegaM;
    private BozjaActor? topOmegaF;
    private BozjaActor? topBossP3;
    private BozjaActor? topBossP5;
    private BozjaActor? topBossP6;

    internal BozjaActor? TopBossP1() => Primary is { Destroyed: false } p ? p : null;
    internal BozjaActor? TopOpticalUnit() => topOpticalUnit;
    internal BozjaActor? TopBossP2M() => topOmegaM;
    internal BozjaActor? TopBossP2F() => topOmegaF;
    internal BozjaActor? TopBossP3() => topBossP3;
    internal BozjaActor? TopBossP5() => topBossP5;
    internal BozjaActor? TopBossP6() => topBossP6;

    // P1ProgramLoop & P1Pantokrator & P1WaveCannons
    private readonly int[] topAssignOrder = new int[64];
    private readonly int[] topAssignGroup = new int[64];
    internal int TopProgramLoopTowersDone { get; private set; }
    internal int TopProgramLoopTethersDone { get; private set; }
    private readonly List<BozjaActor> topProgramLoopTowers = [];
    private ulong topProgramLoopTethers;
    internal int TopPantokratorSpreadsDone { get; private set; }
    internal int TopPantokratorStacksDone { get; private set; }
    private readonly List<BozjaCast> topFlameThrowerAoes = [];
    internal int TopFlameThrowerAoesCount => topFlameThrowerAoes.Count;
    private readonly List<EwExBait> topP1DiffuseBaits = [];
    internal int TopP1DiffuseCasts { get; private set; }
    private readonly List<EwExBait> topP1WaveCannonBaits = [];
    internal int TopP1WaveCannonBaitsCount => topP1WaveCannonBaits.Count;

    // P2
    private readonly List<BozjaActor> topInvincibleActors = [];
    private readonly List<BozjaActor> topPacketOmegaM = [];
    private readonly List<BozjaActor> topPacketOmegaF = [];
    private readonly int[] topPacketPlayerStates = new int[64]; // 0=None, 1=PacketFilterF, 2=PacketFilterM
    private BozjaActor? topPassageOmegaM;
    private readonly List<EwExBait> topSolarRayMBaits = [];
    private readonly List<EwExBait> topSolarRayFBaits = [];

    private int topSynergyGlitch; // 0=Unknown, 1=Mid, 2=Remote
    private bool topSynergyDistanceHints;
    internal void SetTopSynergyDistanceHints(bool enabled) => topSynergyDistanceHints = enabled;
    private readonly List<BozjaCast> topSynergyDoubleAoes = [];
    internal int TopSynergyDoubleAoesCount => topSynergyDoubleAoes.Count;
    internal int TopSynergyDoubleCasts { get; private set; }
    private readonly List<EwExSpreadEntry> topSynergyFireSpreads = [];
    internal bool TopSynergyFireActive => topSynergyFireSpreads.Count > 0;
    private BozjaActor? topOpticalLaserSource;
    private DateTime topOpticalLaserAct;
    internal int TopOpticalLaserCasts { get; private set; }
    internal void ShowTopOpticalLaser() => topOpticalLaserAct = Now.AddSeconds(6.8d);
    internal int TopDischargerCasts { get; private set; }
    private readonly List<BozjaActor> topBladeworkSources = [];
    private DateTime topBladeworkAct;
    private int topBladeworkFirstStackSlot = -1;
    private ulong topBladeworkFirstGroup;
    private string topBladeworkSwaps = "";
    internal int TopEfficientBladeworkCasts { get; private set; }
    private readonly List<BozjaActor> topSpotlightBuffered = [];
    private readonly List<EwExStackEntry> topSpotlightStacks = [];

    private readonly List<EwExBait> topBladedanceBaits = [];
    internal int TopBladedanceCasts { get; private set; }
    private BozjaActor? topBeyondSource;
    internal int TopBeyondDefenseMechanic { get; private set; } // 0=None, 1=Spread, 2=Stack
    private DateTime topBeyondAct;
    private ulong topBeyondForbiddenStack;
    private readonly List<EwExSpreadEntry> topBeyondSpreads = [];
    private readonly List<EwExStackEntry> topBeyondStacks = [];
    internal int TopCosmoMemoryCasts { get; private set; }

    // P3
    private readonly List<EwExSpreadEntry> topSniperSpreads = [];
    private readonly List<EwExStackEntry> topSniperStacks = [];
    private readonly int[] topSniperRoles = new int[64]; // 0=None, 1=Spread, 2=Stack
    internal bool TopSniperCannonActive => topSniperSpreads.Count > 0 || topSniperStacks.Count > 0;
    private readonly List<(Vector3 Origin, int NextOrder, DateTime NextActivation)> topWaveRepeaterSeqs = [];
    internal int TopWaveRepeaterSeqsCount => topWaveRepeaterSeqs.Count;
    internal int TopWaveRepeaterCasts { get; private set; }
    private readonly List<BozjaCast> topColossalAoes = [];
    internal int TopColossalAoesCount => topColossalAoes.Count;
    internal int TopColossalCasts { get; private set; }

    private readonly int[] topHwInitialRoles = new int[64]; // -1=None, 0=Defamation, 1=RemoteTether, 2=Stack, 3=LocalTether
    private readonly int[] topHwInitialRots = new int[64]; // 0=None, 1=Red, 2=Blue
    private int topHwDefamationColor;
    private ulong topHwDefamationTowersMask;
    private ulong topHwDefamationRotDone;
    private ulong topHwStackRotDone;
    private readonly List<(DtSavTower Tower, bool IsDefamation)> topHwTowers = [];
    internal int TopHelloWorldCasts { get; private set; }
    internal int TopHelloWorldRotExplodes { get; private set; }
    internal int TopHelloWorldTetherBreaks { get; private set; }

    private BozjaActor? topP3MonitorBoss;
    private float topP3MonitorBossAngle;
    private readonly float[] topP3MonitorPlayerAngles = new float[64];
    private readonly int[] topP3MonitorPlayerOrder = new int[64];
    private int topP3MonitorNumAngles;
    private readonly List<int> topP3MonitorOrder = [];
    private DateTime topP3MonitorResolve;
    private readonly UwUArcList[] topP3MonitorSafeAngles = CreateTopArcLists();
    private readonly List<EwExSpreadEntry> topP3MonitorSpreads = [];
    internal bool TopP3MonitorSpreadActive => topP3MonitorSpreads.Count > 0;

    private static UwUArcList[] CreateTopArcLists()
    {
        var arr = new UwUArcList[64];
        for (var i = 0; i < arr.Length; ++i)
            arr[i] = new(EndwalkerUltimateCatalog.TOPCenter, 50f);
        return arr;
    }

    // P4
    private BozjaActor? topP4ProteanSource;
    private readonly List<EwExBait> topP4ProteanBaits = [];
    internal int TopP4ProteanCasts { get; private set; }
    internal int TopP4ProteanAoeCasts { get; private set; }
    private ulong topP4StackTargets;
    private bool topP4StackImminent;
    internal bool TopP4StackActive => topP4StackTargets != 0;
    internal void SetTopP4StackImminent(bool imminent) => topP4StackImminent = imminent;
    internal void ShowTopP4Proteans()
    {
        TopP4ProteanCasts = 0;
        topP4ProteanBaits.Clear();
        if (topP4ProteanSource != null)
            foreach (var (_, p) in SbExLivingParty(true))
                topP4ProteanBaits.Add(new(topP4ProteanSource, p, EndwalkerUltimateCatalog.TopP4Rect100x6, default));
    }
    internal int TopBlueScreenCasts { get; private set; }

    // P5
    private readonly List<EwExBait> topP5SolarRayBaits = [];
    internal int TopP5SolarRayCasts { get; private set; }
    internal BozjaActor? TopDeltaOpticalSource { get; private set; }
    private DateTime topDeltaOpticalAct;
    internal int TopDeltaOpticalCasts { get; private set; }
    private sealed class TopDeltaPlayerState
    {
        internal int PartnerSlot = -1;
        internal bool IsLocal;
        internal bool TetherBroken;
        internal BozjaActor? RocketPunch;
        internal int PairAssignment; // 0=None, 1=Inner, 2=Outer
        internal int SideAssignment; // 0=None, 1=North, 2=South
    }
    private readonly TopDeltaPlayerState[] topDeltaPlayers = CreateTopDeltaPlayers();
    private static TopDeltaPlayerState[] CreateTopDeltaPlayers()
    {
        var arr = new TopDeltaPlayerState[64];
        for (var i = 0; i < arr.Length; ++i) arr[i] = new();
        return arr;
    }
    private readonly float[] topDeltaArmRotations = new float[6];
    internal int TopDeltaPunchesSpawned { get; private set; }
    internal int TopDeltaTethersBroken { get; private set; }
    internal bool TopDeltaTethersActive { get; private set; }
    private bool topDeltaExplosionsBaited;
    private BozjaActor? topDeltaNearWorld;
    private BozjaActor? topDeltaDistantWorld;
    private BozjaActor? topDeltaMonitorTarget;
    private BozjaActor? topDeltaBeyondTarget;
    private Vector3 topDeltaEyeDir;
    private Vector3 topDeltaMonitorSafeDir;
    private Vector3 topDeltaSwivelSafeDir;
    private readonly List<(int S1, int S2)> topDeltaLocalTethers = [];
    private readonly List<(int S1, int S2)> topDeltaRemoteTethers = [];
    internal bool TopDeltaHasArmRotations
    {
        get
        {
            for (var i = 0; i < 6; ++i)
                if (topDeltaArmRotations[i] != 0f) return true;
            return false;
        }
    }
    internal int TopDeltaExplosionCastersCount => Casts.Count(c => c.Rule.Component == "P5DeltaExplosion");
    internal int TopDeltaExplosionCasts { get; private set; }
    private readonly List<BozjaCast> topDeltaHyperPulseAoes = [];
    internal int TopDeltaHyperPulseCasts { get; private set; }
    private BozjaActor? topDeltaMonitorBoss;
    private float topDeltaMonitorBossAngle;
    private ulong topDeltaMonitorBossIntended;
    private BozjaActor? topDeltaMonitorPlayer;
    private float topDeltaMonitorPlayerAngle;
    private ulong topDeltaMonitorPlayerIntended;
    private readonly List<EwExSpreadEntry> topDeltaMonitorSpreads = [];
    internal bool TopDeltaMonitorActive => topDeltaMonitorSpreads.Count > 0;
    private BozjaCast? topDeltaSwivelAoe;
    internal bool TopDeltaSwivelActive => topDeltaSwivelAoe != null;

    private sealed class TopNearDistantState
    {
        internal int NumNearJumpsDone;
        internal int NumDistantJumpsDone;
        internal BozjaActor? NearWorld;
        internal BozjaActor? DistantWorld;
        internal ulong CompletedJumps;
        internal ulong Targets;
        internal ulong Risky;
        internal DateTime FirstActivation;
        internal readonly List<EwExSpreadEntry> Spreads = [];
        internal readonly List<EwExSpreadEntry> ComputedSpreads = [];
    }
    private readonly TopNearDistantState topDeltaNdw = new();
    private readonly TopNearDistantState topSigmaNdw = new();
    private readonly TopNearDistantState topOmegaNdw = new();
    private ulong topSigmaDynamisStacks;
    private ulong topOmegaNdwNear;
    private ulong topOmegaNdwDistant;
    private ulong topOmegaNdwFirst;
    private ulong topOmegaNdwSecond;
    private DateTime topOmegaNdwFirstAct;
    private DateTime topOmegaNdwSecondAct;
    internal bool TopOmegaHaveDebuffs => (topOmegaNdwNear | topOmegaNdwDistant | topOmegaNdwFirst | topOmegaNdwSecond) != 0;
    internal void ShowTopOmegaNdwFirst()
    {
        var nearSlot = System.Numerics.BitOperations.TrailingZeroCount(topOmegaNdwNear & topOmegaNdwFirst);
        var distSlot = System.Numerics.BitOperations.TrailingZeroCount(topOmegaNdwDistant & topOmegaNdwFirst);
        ResetTopNdw(topOmegaNdw, nearSlot < 64 ? SbExPartyMemberActor(nearSlot) : null, distSlot < 64 ? SbExPartyMemberActor(distSlot) : null, topOmegaNdwFirstAct);
    }
    internal void ShowTopOmegaNdwSecond()
    {
        var nearSlot = System.Numerics.BitOperations.TrailingZeroCount(topOmegaNdwNear & topOmegaNdwSecond);
        var distSlot = System.Numerics.BitOperations.TrailingZeroCount(topOmegaNdwDistant & topOmegaNdwSecond);
        ResetTopNdw(topOmegaNdw, nearSlot < 64 ? SbExPartyMemberActor(nearSlot) : null, distSlot < 64 ? SbExPartyMemberActor(distSlot) : null, topOmegaNdwSecondAct);
    }
    internal int TopNearJumpsDone(string name) => TopNdwFor(name)?.NumNearJumpsDone ?? 0;

    // P5Sigma & P5Omega & P5BlindFaith
    private readonly int[] topSigmaOrders = new int[64];
    private readonly int[] topSigmaPartners = new int[64];
    private readonly bool[] topSigmaWaveTargets = new bool[64];
    private readonly float[] topSigmaSpreadAngles = new float[64];
    private int topSigmaGlitch;
    private Vector3 topSigmaWaveNorthDir;
    private int topSigmaNumWaveTargets;
    private bool topSigmaWaveDone;
    private ulong topSigmaWaveMask;
    private readonly List<EwExBait> topSigmaWaveBaits = [];
    internal int TopSigmaWaveCannonBaitsCount => topSigmaWaveBaits.Count;
    internal int TopSigmaWaveCannonCasts { get; private set; }
    private readonly List<EwExBait> topSigmaHyperBaits = [];
    internal int TopSigmaHyperPulseCasts { get; private set; }
    private readonly List<DtSavTower> topSigmaTowers = [];
    private int topSigmaTowerSoakerSum;
    internal int TopSigmaTowersCount => topSigmaTowers.Count;
    internal int TopSigmaTowerCasts { get; private set; }
    private Vector3 topSigmaLaserOrigin;
    private float topSigmaLaserStartDir;
    private float topSigmaLaserCurDir;
    private float topSigmaLaserRot;
    private DateTime topSigmaLaserNextAct;
    private DateTime topSigmaLaserBaseTime;
    private int topSigmaLaserLeft;
    internal bool TopSigmaRearLasersActive => topSigmaLaserLeft > 0;
    internal int TopSigmaRearLaserCasts { get; private set; }
    private bool topSigmaDoubleShow;
    private readonly List<BozjaCast> topSigmaDoubleAoes = [];
    internal int TopSigmaDoubleCasts { get; private set; }
    internal void SetTopSigmaDoubleShow(bool show) => topSigmaDoubleShow = show;

    private readonly List<BozjaCast> topOmegaDoubleAoes = [];
    internal int TopOmegaDoubleAoesCount => topOmegaDoubleAoes.Count;
    internal int TopOmegaDoubleCasts { get; private set; }
    private readonly List<BozjaCast> topOmegaDiffuseAoes = [];
    private BozjaActor? topOmegaMonitorBoss;
    private float topOmegaMonitorBossAngle;
    private readonly List<EwExSpreadEntry> topOmegaMonitorSpreads = [];
    internal bool TopOmegaMonitorActive => topOmegaMonitorBoss != null;
    private readonly List<EwExBait> topOmegaBlasterBaits = [];
    private ulong topOmegaBlasterForbidden = 0xFFUL;
    internal int TopOmegaBlasterBaitsCount => topOmegaBlasterBaits.Count;
    internal int TopOmegaBlasterCasts { get; private set; }
    private readonly List<BozjaActor> topBlindFaithCasters = [];

    // P6
    private readonly List<EwExBait> topFlashGaleBaits = [];
    internal int TopFlashGaleCasts { get; private set; }
    private int topCosmoArrowPattern; // 0=Unknown, 1=InOut, 2=OutIn
    private sealed class TopCosmoLine
    {
        internal GeometryTemplate? Shape;
        internal Vector3 Next;
        internal float Direction;
        internal Vector3 Advance;
        internal DateTime NextExplosion;
        internal int ExplosionsLeft;
    }
    private readonly List<TopCosmoLine> topCosmoArrowLines = [];
    internal int TopCosmoArrowCasts { get; private set; }
    internal bool TopCosmoArrowIsOutIn => topCosmoArrowPattern == 2;
    private BozjaActor? topCosmoDiveSource;
    private DateTime topCosmoDiveAct;
    private readonly List<EwExSpreadEntry> topCosmoDiveSpreads = [];
    private readonly List<EwExStackEntry> topCosmoDiveStacks = [];
    internal bool TopCosmoDiveActive => topCosmoDiveSpreads.Count > 0 || topCosmoDiveStacks.Count > 0;
    private readonly List<BozjaExaflare> topP6Exaflares = [];
    private readonly List<BozjaAoe> topP6ExaflareCache = [];
    private int topP6ExaflareVersion, topP6ExaflareLastVersion, topP6ExaflareLastCount;
    internal int TopP6ExaflareCasts { get; private set; }
    internal int TopSimpleAoeCastersCount(string comp) => Casts.Count(c => c.Rule.Component == comp);
    private readonly List<EwExBait> topP6ProteanBaits = [];
    internal int TopP6ProteansCasts { get; private set; }
    private BozjaActor? topP6WildChargeSource;
    private readonly int[] topP6WildChargeRoles = new int[64];
    internal int TopP6WildChargeCasts { get; private set; }
    internal int TopCosmoMeteorPuddleCasts { get; private set; }
    private readonly List<EwExSpreadEntry> topCosmoMeteorSpreads = [];
    internal int TopCosmoMeteorSpreadCasts { get; private set; }
    private readonly List<EwExSpreadEntry> topCosmoMeteorFlareSpreads = [];
    private readonly List<EwExStackEntry> topCosmoMeteorFlareStacks = [];
    internal bool TopCosmoMeteorFlaresActive => topCosmoMeteorFlareSpreads.Count > 0 || topCosmoMeteorFlareStacks.Count > 0;

    private TopNearDistantState? TopNdwFor(string name) => name switch
    {
        "P5NearDistantWorld" => topDeltaNdw,
        "P5SigmaNearDistantWorld" => topSigmaNdw,
        "P5OmegaNearDistantWorld" => topOmegaNdw,
        _ => null,
    };

    private static void ResetTopNdw(TopNearDistantState st, BozjaActor? near, BozjaActor? distant, DateTime act)
    {
        st.NumNearJumpsDone = st.NumDistantJumpsDone = 0;
        st.NearWorld = near;
        st.DistantWorld = distant;
        st.CompletedJumps = 0;
        st.FirstActivation = act;
    }

    private void ClearTopState()
    {
        topOpticalUnit = topOmegaM = topOmegaF = topBossP3 = topBossP5 = topBossP6 = null;
        Array.Clear(topAssignOrder); Array.Clear(topAssignGroup);
        TopProgramLoopTowersDone = TopProgramLoopTethersDone = 0;
        topProgramLoopTowers.Clear(); topProgramLoopTethers = 0;
        TopPantokratorSpreadsDone = TopPantokratorStacksDone = 0;
        topFlameThrowerAoes.Clear();
        topP1DiffuseBaits.Clear(); TopP1DiffuseCasts = 0;
        topP1WaveCannonBaits.Clear();

        topInvincibleActors.Clear(); topPacketOmegaM.Clear(); topPacketOmegaF.Clear();
        Array.Clear(topPacketPlayerStates); topPassageOmegaM = null;
        topSolarRayMBaits.Clear(); topSolarRayFBaits.Clear();
        topSynergyGlitch = 0; topSynergyDistanceHints = false;
        topSynergyDoubleAoes.Clear(); TopSynergyDoubleCasts = 0;
        topSynergyFireSpreads.Clear();
        topOpticalLaserSource = null; topOpticalLaserAct = default; TopOpticalLaserCasts = 0;
        TopDischargerCasts = 0;
        topBladeworkSources.Clear(); topBladeworkAct = default;
        topBladeworkFirstStackSlot = -1; topBladeworkFirstGroup = 0; topBladeworkSwaps = ""; TopEfficientBladeworkCasts = 0;
        topSpotlightBuffered.Clear(); topSpotlightStacks.Clear();
        topBladedanceBaits.Clear(); TopBladedanceCasts = 0;
        topBeyondSource = null; TopBeyondDefenseMechanic = 0; topBeyondAct = default;
        topBeyondForbiddenStack = 0; topBeyondSpreads.Clear(); topBeyondStacks.Clear();
        TopCosmoMemoryCasts = 0;

        topSniperSpreads.Clear(); topSniperStacks.Clear(); Array.Clear(topSniperRoles);
        topWaveRepeaterSeqs.Clear(); TopWaveRepeaterCasts = 0;
        topColossalAoes.Clear(); TopColossalCasts = 0;
        Array.Fill(topHwInitialRoles, -1); Array.Clear(topHwInitialRots);
        topHwDefamationColor = 0; topHwDefamationTowersMask = 0; topHwDefamationRotDone = 0; topHwStackRotDone = 0;
        topHwTowers.Clear(); TopHelloWorldCasts = TopHelloWorldRotExplodes = TopHelloWorldTetherBreaks = 0;
        topP3MonitorBoss = null; topP3MonitorBossAngle = 0f;
        Array.Clear(topP3MonitorPlayerAngles); Array.Clear(topP3MonitorPlayerOrder);
        topP3MonitorNumAngles = 0; topP3MonitorOrder.Clear(); topP3MonitorResolve = default;
        topP3MonitorSpreads.Clear();

        topP4ProteanSource = null; topP4ProteanBaits.Clear(); TopP4ProteanCasts = TopP4ProteanAoeCasts = 0;
        topP4StackTargets = 0; topP4StackImminent = false; TopBlueScreenCasts = 0;

        topP5SolarRayBaits.Clear(); TopP5SolarRayCasts = 0;
        TopDeltaOpticalSource = null; topDeltaOpticalAct = default; TopDeltaOpticalCasts = 0;
        foreach (var p in topDeltaPlayers)
        {
            p.PartnerSlot = -1; p.IsLocal = false; p.TetherBroken = false; p.RocketPunch = null;
            p.PairAssignment = p.SideAssignment = 0;
        }
        Array.Clear(topDeltaArmRotations); TopDeltaPunchesSpawned = TopDeltaTethersBroken = 0;
        TopDeltaTethersActive = false; topDeltaExplosionsBaited = false;
        topDeltaNearWorld = topDeltaDistantWorld = topDeltaMonitorTarget = topDeltaBeyondTarget = null;
        topDeltaEyeDir = topDeltaMonitorSafeDir = topDeltaSwivelSafeDir = default;
        topDeltaLocalTethers.Clear(); topDeltaRemoteTethers.Clear();
        TopDeltaExplosionCasts = 0; topDeltaHyperPulseAoes.Clear(); TopDeltaHyperPulseCasts = 0;
        topDeltaMonitorBoss = null; topDeltaMonitorBossAngle = 0f; topDeltaMonitorBossIntended = 0;
        topDeltaMonitorPlayer = null; topDeltaMonitorPlayerAngle = 0f; topDeltaMonitorPlayerIntended = 0;
        topDeltaMonitorSpreads.Clear(); topDeltaSwivelAoe = null;
        ResetTopNdw(topDeltaNdw, null, null, default); topDeltaNdw.Targets = topDeltaNdw.Risky = 0; topDeltaNdw.Spreads.Clear(); topDeltaNdw.ComputedSpreads.Clear();
        ResetTopNdw(topSigmaNdw, null, null, default); topSigmaNdw.Targets = topSigmaNdw.Risky = 0; topSigmaNdw.Spreads.Clear(); topSigmaNdw.ComputedSpreads.Clear();
        ResetTopNdw(topOmegaNdw, null, null, default); topOmegaNdw.Targets = topOmegaNdw.Risky = 0; topOmegaNdw.Spreads.Clear(); topOmegaNdw.ComputedSpreads.Clear();
        topSigmaDynamisStacks = 0;
        topOmegaNdwNear = topOmegaNdwDistant = topOmegaNdwFirst = topOmegaNdwSecond = 0;
        topOmegaNdwFirstAct = topOmegaNdwSecondAct = default;
        Array.Clear(topSigmaOrders); Array.Fill(topSigmaPartners, -1); Array.Clear(topSigmaWaveTargets); Array.Clear(topSigmaSpreadAngles);
        topSigmaGlitch = 0; topSigmaWaveNorthDir = default; topSigmaNumWaveTargets = 0; topSigmaWaveDone = false;
        topSigmaWaveMask = 0; topSigmaWaveBaits.Clear(); TopSigmaWaveCannonCasts = 0;
        topSigmaHyperBaits.Clear(); TopSigmaHyperPulseCasts = 0;
        topSigmaTowers.Clear(); topSigmaTowerSoakerSum = 0; TopSigmaTowerCasts = 0;
        topSigmaLaserOrigin = default; topSigmaLaserStartDir = topSigmaLaserCurDir = topSigmaLaserRot = 0f; topSigmaLaserNextAct = topSigmaLaserBaseTime = default;
        topSigmaLaserLeft = 0; TopSigmaRearLaserCasts = 0;
        topSigmaDoubleShow = false; topSigmaDoubleAoes.Clear(); TopSigmaDoubleCasts = 0;
        topOmegaDoubleAoes.Clear(); TopOmegaDoubleCasts = 0;
        topOmegaDiffuseAoes.Clear();
        topOmegaMonitorBoss = null; topOmegaMonitorBossAngle = 0f; topOmegaMonitorSpreads.Clear();
        topOmegaBlasterBaits.Clear(); topOmegaBlasterForbidden = 0xFFUL; TopOmegaBlasterCasts = 0;
        topBlindFaithCasters.Clear();

        topFlashGaleBaits.Clear(); TopFlashGaleCasts = 0;
        topCosmoArrowPattern = 0; topCosmoArrowLines.Clear(); TopCosmoArrowCasts = 0;
        topCosmoDiveSource = null; topCosmoDiveAct = default; topCosmoDiveSpreads.Clear(); topCosmoDiveStacks.Clear();
        topP6Exaflares.Clear(); topP6ExaflareCache.Clear(); topP6ExaflareVersion = topP6ExaflareLastVersion = topP6ExaflareLastCount = 0; TopP6ExaflareCasts = 0;
        topP6ProteanBaits.Clear(); TopP6ProteansCasts = 0;
        topP6WildChargeSource = null; Array.Clear(topP6WildChargeRoles); TopP6WildChargeCasts = 0;
        TopCosmoMeteorPuddleCasts = 0; topCosmoMeteorSpreads.Clear(); TopCosmoMeteorSpreadCasts = 0;
        topCosmoMeteorFlareSpreads.Clear(); topCosmoMeteorFlareStacks.Clear();
    }

    private void ActivateTopRule(BozjaRule rule, string name)
    {
        switch (name)
        {
            case "P2PartySynergyOptimizedFire":
                foreach (var (_, p) in SbExLivingParty(true))
                    topSynergyFireSpreads.Add(new(p, 7f, default));
                break;
            case "P2PartySynergyOpticalLaser":
                topOpticalLaserSource = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3D64u);
                break;
            case "P2PartySynergyEfficientBladework":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid == 0x3D61u)
                        topBladeworkSources.Add(a);
                break;
            case "P2OptimizedPassageOfArms":
                topPassageOmegaM = null;
                break;
            case "P6FlashGale":
                TopFlashGaleCasts = 0;
                break;
            case "P6CosmoMeteorSpread":
                foreach (var (_, p) in SbExLivingParty(true))
                    topCosmoMeteorSpreads.Add(new(p, 5f, default));
                break;
        }
    }

    private void ClearTopComponent(string name)
    {
        switch (name)
        {
            case "P1ProgramLoop":
                Array.Clear(topAssignOrder); Array.Clear(topAssignGroup);
                TopProgramLoopTowersDone = TopProgramLoopTethersDone = 0;
                topProgramLoopTowers.Clear(); topProgramLoopTethers = 0;
                break;
            case "P1Pantokrator":
                Array.Clear(topAssignOrder); Array.Clear(topAssignGroup);
                TopPantokratorSpreadsDone = TopPantokratorStacksDone = 0;
                break;
            case "P1FlameThrower": topFlameThrowerAoes.Clear(); break;
            case "P1DiffuseWaveCannonKyrios": topP1DiffuseBaits.Clear(); TopP1DiffuseCasts = 0; break;
            case "P1WaveCannonKyrios": topP1WaveCannonBaits.Clear(); break;
            case "P2Invincibility": topInvincibleActors.Clear(); break;
            case "P2PacketFilter": topPacketOmegaM.Clear(); topPacketOmegaF.Clear(); Array.Clear(topPacketPlayerStates); break;
            case "SolarRayM": topSolarRayMBaits.Clear(); break;
            case "SolarRayF": topSolarRayFBaits.Clear(); break;
            case "P2PartySynergy": Array.Clear(topAssignOrder); Array.Clear(topAssignGroup); topSynergyGlitch = 0; topSynergyDistanceHints = false; break;
            case "P2PartySynergyDoubleAOEs": topSynergyDoubleAoes.Clear(); TopSynergyDoubleCasts = 0; break;
            case "P2PartySynergyOptimizedFire": topSynergyFireSpreads.Clear(); break;
            case "P2PartySynergyOpticalLaser": topOpticalLaserSource = null; topOpticalLaserAct = default; TopOpticalLaserCasts = 0; break;
            case "P2PartySynergyDischarger": TopDischargerCasts = 0; break;
            case "P2PartySynergyEfficientBladework":
                topBladeworkSources.Clear(); topBladeworkAct = default;
                topBladeworkFirstStackSlot = -1; topBladeworkFirstGroup = 0; topBladeworkSwaps = ""; TopEfficientBladeworkCasts = 0;
                break;
            case "P2PartySynergySpotlight": topSpotlightBuffered.Clear(); topSpotlightStacks.Clear(); break;
            case "P2OptimizedPassageOfArms": topPassageOmegaM = null; break;
            case "P2OptimizedBladedance": topBladedanceBaits.Clear(); TopBladedanceCasts = 0; break;
            case "P2BeyondDefense":
                topBeyondSource = null; TopBeyondDefenseMechanic = 0; topBeyondAct = default;
                topBeyondForbiddenStack = 0; topBeyondSpreads.Clear(); topBeyondStacks.Clear();
                break;
            case "P2CosmoMemory": TopCosmoMemoryCasts = 0; break;
            case "P3SniperCannon": topSniperSpreads.Clear(); topSniperStacks.Clear(); Array.Clear(topSniperRoles); break;
            case "P3WaveRepeater": topWaveRepeaterSeqs.Clear(); TopWaveRepeaterCasts = 0; break;
            case "P3ColossalBlow": topColossalAoes.Clear(); TopColossalCasts = 0; break;
            case "P3HelloWorld":
                Array.Fill(topHwInitialRoles, -1); Array.Clear(topHwInitialRots);
                topHwDefamationColor = 0; topHwDefamationTowersMask = 0; topHwDefamationRotDone = 0; topHwStackRotDone = 0;
                topHwTowers.Clear(); TopHelloWorldCasts = TopHelloWorldRotExplodes = TopHelloWorldTetherBreaks = 0;
                break;
            case "P3OversampledWaveCannon":
                topP3MonitorBoss = null; topP3MonitorBossAngle = 0f;
                Array.Clear(topP3MonitorPlayerAngles); Array.Clear(topP3MonitorPlayerOrder);
                topP3MonitorNumAngles = 0; topP3MonitorOrder.Clear(); topP3MonitorResolve = default;
                break;
            case "P3OversampledWaveCannonSpread": topP3MonitorSpreads.Clear(); break;
            case "P4WaveCannonProtean": topP4ProteanSource = null; topP4ProteanBaits.Clear(); TopP4ProteanCasts = 0; break;
            case "P4WaveCannonStack": topP4StackTargets = 0; topP4StackImminent = false; break;
            case "P4WaveCannonProteanAOE": TopP4ProteanAoeCasts = 0; break;
            case "P4BlueScreen": TopBlueScreenCasts = 0; break;
            case "P5SolarRay": topP5SolarRayBaits.Clear(); TopP5SolarRayCasts = 0; break;
            case "P5DeltaOpticalLaser": TopDeltaOpticalSource = null; topDeltaOpticalAct = default; TopDeltaOpticalCasts = 0; break;
            case "P5Delta":
                foreach (var p in topDeltaPlayers)
                {
                    p.PartnerSlot = -1; p.IsLocal = false; p.TetherBroken = false; p.RocketPunch = null;
                    p.PairAssignment = p.SideAssignment = 0;
                }
                Array.Clear(topDeltaArmRotations); TopDeltaPunchesSpawned = TopDeltaTethersBroken = 0;
                TopDeltaTethersActive = false; topDeltaExplosionsBaited = false;
                topDeltaNearWorld = topDeltaDistantWorld = topDeltaMonitorTarget = topDeltaBeyondTarget = null;
                topDeltaEyeDir = topDeltaMonitorSafeDir = topDeltaSwivelSafeDir = default;
                topDeltaLocalTethers.Clear(); topDeltaRemoteTethers.Clear();
                break;
            case "P5DeltaExplosion": TopDeltaExplosionCasts = 0; break;
            case "P5DeltaHyperPulse": topDeltaHyperPulseAoes.Clear(); TopDeltaHyperPulseCasts = 0; break;
            case "P5DeltaOversampledWaveCannon":
                topDeltaMonitorBoss = null; topDeltaMonitorBossAngle = 0f; topDeltaMonitorBossIntended = 0;
                topDeltaMonitorPlayer = null; topDeltaMonitorPlayerAngle = 0f; topDeltaMonitorPlayerIntended = 0;
                topDeltaMonitorSpreads.Clear();
                break;
            case "P5DeltaSwivelCannon": topDeltaSwivelAoe = null; break;
            case "P5NearDistantWorld":
                ResetTopNdw(topDeltaNdw, null, null, default); topDeltaNdw.Targets = topDeltaNdw.Risky = 0; topDeltaNdw.Spreads.Clear(); topDeltaNdw.ComputedSpreads.Clear();
                break;
            case "P5Sigma":
                Array.Clear(topSigmaOrders); Array.Fill(topSigmaPartners, -1); Array.Clear(topSigmaWaveTargets); Array.Clear(topSigmaSpreadAngles);
                topSigmaGlitch = 0; topSigmaWaveNorthDir = default; topSigmaNumWaveTargets = 0; topSigmaWaveDone = false;
                break;
            case "P5SigmaWaveCannon": topSigmaWaveMask = 0; topSigmaWaveBaits.Clear(); TopSigmaWaveCannonCasts = 0; break;
            case "P5SigmaHyperPulse": topSigmaHyperBaits.Clear(); TopSigmaHyperPulseCasts = 0; break;
            case "P5SigmaTowers": topSigmaTowers.Clear(); topSigmaTowerSoakerSum = 0; TopSigmaTowerCasts = 0; break;
            case "P5SigmaRearLasers":
                topSigmaLaserOrigin = default; topSigmaLaserStartDir = topSigmaLaserCurDir = topSigmaLaserRot = 0f; topSigmaLaserNextAct = topSigmaLaserBaseTime = default;
                topSigmaLaserLeft = 0; TopSigmaRearLaserCasts = 0;
                break;
            case "P5SigmaDoubleAOEs": topSigmaDoubleShow = false; topSigmaDoubleAoes.Clear(); TopSigmaDoubleCasts = 0; break;
            case "P5SigmaNearDistantWorld":
                ResetTopNdw(topSigmaNdw, null, null, default); topSigmaNdw.Targets = topSigmaNdw.Risky = 0; topSigmaNdw.Spreads.Clear(); topSigmaNdw.ComputedSpreads.Clear();
                topSigmaDynamisStacks = 0;
                break;
            case "P5OmegaNearDistantWorld":
                ResetTopNdw(topOmegaNdw, null, null, default); topOmegaNdw.Targets = topOmegaNdw.Risky = 0; topOmegaNdw.Spreads.Clear(); topOmegaNdw.ComputedSpreads.Clear();
                topOmegaNdwNear = topOmegaNdwDistant = topOmegaNdwFirst = topOmegaNdwSecond = 0;
                topOmegaNdwFirstAct = topOmegaNdwSecondAct = default;
                break;
            case "P5OmegaDoubleAOEs": topOmegaDoubleAoes.Clear(); TopOmegaDoubleCasts = 0; break;
            case "P5OmegaDiffuseWaveCannon": topOmegaDiffuseAoes.Clear(); break;
            case "P5OmegaOversampledWaveCannon": topOmegaMonitorBoss = null; topOmegaMonitorBossAngle = 0f; topOmegaMonitorSpreads.Clear(); break;
            case "P5OmegaBlaster": topOmegaBlasterBaits.Clear(); topOmegaBlasterForbidden = 0xFFUL; TopOmegaBlasterCasts = 0; break;
            case "P5BlindFaith": topBlindFaithCasters.Clear(); break;
            case "P6FlashGale": topFlashGaleBaits.Clear(); TopFlashGaleCasts = 0; break;
            case "P6CosmoArrow": topCosmoArrowPattern = 0; topCosmoArrowLines.Clear(); TopCosmoArrowCasts = 0; break;
            case "P6CosmoDive": topCosmoDiveSource = null; topCosmoDiveAct = default; topCosmoDiveSpreads.Clear(); topCosmoDiveStacks.Clear(); break;
            case "P6WaveCannonExaflare":
                topP6Exaflares.Clear(); topP6ExaflareCache.Clear(); topP6ExaflareVersion = topP6ExaflareLastVersion = topP6ExaflareLastCount = 0; TopP6ExaflareCasts = 0;
                break;
            case "P6WaveCannonPuddle": break;
            case "P6WaveCannonProteans": topP6ProteanBaits.Clear(); TopP6ProteansCasts = 0; break;
            case "P6WaveCannonWildCharge": topP6WildChargeSource = null; Array.Clear(topP6WildChargeRoles); TopP6WildChargeCasts = 0; break;
            case "P6CosmoMeteorPuddles": TopCosmoMeteorPuddleCasts = 0; break;
            case "P6CosmoMeteorSpread": topCosmoMeteorSpreads.Clear(); TopCosmoMeteorSpreadCasts = 0; break;
            case "P6CosmoMeteorFlares": topCosmoMeteorFlareSpreads.Clear(); topCosmoMeteorFlareStacks.Clear(); break;
        }
    }

    private void RefreshTopActors()
    {
        switch (StormbloodUltimatePhase)
        {
            case 0:
                topOpticalUnit ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3D64u);
                break;
            case 1:
                topOmegaF ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3D61u);
                topOmegaM ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3D60u);
                break;
            case 2:
                topBossP3 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3D65u);
                break;
            case 4:
                topBossP5 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3D68u);
                break;
            case >= 5:
                topBossP6 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3D6Du);
                break;
        }
    }

    private static bool TopEffectivelyDead(BozjaActor? actor) => actor != null && !actor.Destroyed && !actor.Actor.Targetable && actor.Actor.Hp <= 1;

    private void UpdateTOP()
    {
        while (Active)
        {
            var opticalDestroyed = topOpticalUnit == null || topOpticalUnit.Destroyed;
            var transition = false;
            switch (StormbloodUltimatePhase)
            {
                case 0:
                    transition = Primary == null || Primary.Destroyed || !Primary.Actor.Targetable;
                    break;
                case 1:
                    transition = opticalDestroyed || (TopEffectivelyDead(topOmegaM) && TopEffectivelyDead(topOmegaF));
                    break;
                case 2:
                    transition = opticalDestroyed || TopEffectivelyDead(topBossP3);
                    break;
                case 3:
                    transition = opticalDestroyed || TopBlueScreenCasts > 0;
                    break;
                case 4:
                    transition = opticalDestroyed || topBlindFaithCasters.Count > 0;
                    break;
                case 5:
                    if (opticalDestroyed)
                    {
                        StormbloodUltimateTimeline?.Stop();
                        Active = false;
                        Completed = true;
                        return;
                    }
                    break;
            }
            if (!transition) break;
            var oldPhase = StormbloodUltimatePhase;
            StormbloodUltimateTimeline?.Stop();
            foreach (var r in sbUltActiveRules.ToArray())
                DeactivateStormbloodUltimateRule(r.Component);
            StormbloodUltimatePhase = oldPhase + 1;
            StormbloodUltimateTimeline = new(this);
            StormbloodUltimateTimeline.Begin();
        }

        RefreshTopActors();
        StormbloodUltimateTimeline?.Update();

        // Component Updates
        if (SbUltHas("P1DiffuseWaveCannonKyrios") && TopBossP1() is { } p1)
        {
            topP1DiffuseBaits.Clear();
            var party = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, EndwalkerUltimateCatalog.TOPCenter)).ToArray();
            for (var i = Math.Max(0, party.Length - 2); i < party.Length; ++i)
                topP1DiffuseBaits.Add(new(p1, party[i].Actor, EndwalkerUltimateCatalog.TopDiffuseCone, default));
        }

        if (SbUltHas("P2BeyondDefense"))
        {
            topBeyondSpreads.Clear();
            topBeyondStacks.Clear();
            if (topBeyondSource != null)
            {
                if (TopBeyondDefenseMechanic == 1)
                {
                    foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, topBeyondSource.Actor.Position)).Take(2))
                        topBeyondSpreads.Add(new(p, 5f, topBeyondAct));
                }
                else if (TopBeyondDefenseMechanic == 2)
                {
                    var closest = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, topBeyondSource.Actor.Position)).FirstOrDefault().Actor;
                    if (closest != null)
                        topBeyondStacks.Add(new(closest, 6f, topBeyondAct, 3, int.MaxValue, topBeyondForbiddenStack));
                }
            }
        }

        if (SbUltHas("P5OmegaOversampledWaveCannon"))
        {
            topOmegaMonitorSpreads.Clear();
            if (topOmegaMonitorBoss != null)
            {
                var (sin, cos) = EwExDir(topOmegaMonitorBoss.Actor.Rotation + topOmegaMonitorBossAngle);
                foreach (var (_, p) in SbExLivingParty(false))
                    if (SbExRectCheck(p.Actor.Position, topOmegaMonitorBoss.Actor.Position, sin, cos, 50f, 0f, 50f))
                        topOmegaMonitorSpreads.Add(new(p, 7f, default));
            }
        }

        if (SbUltHas("P6FlashGale"))
        {
            topFlashGaleBaits.Clear();
            var src = TopBossP6() ?? Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3D6Du);
            if (src != null)
            {
                var mainTarget = Actors.GetValueOrDefault(src.Actor.TargetId);
                if (mainTarget != null && !mainTarget.Destroyed)
                    topFlashGaleBaits.Add(new(src, mainTarget, EndwalkerUltimateCatalog.TopCircle5, default));
                var far = SbExLivingParty(false).OrderByDescending(x => DistanceSquared(x.Actor.Actor.Position, src.Actor.Position)).FirstOrDefault().Actor;
                if (far != null)
                    topFlashGaleBaits.Add(new(src, far, EndwalkerUltimateCatalog.TopCircle5, default));
            }
        }

        if (SbUltHas("P6CosmoDive"))
        {
            topCosmoDiveSpreads.Clear();
            topCosmoDiveStacks.Clear();
            if (topCosmoDiveSource != null)
            {
                ulong forbidden = 0;
                foreach (var (s, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, topCosmoDiveSource.Actor.Position)).Take(2))
                {
                    topCosmoDiveSpreads.Add(new(p, 8f, topCosmoDiveAct));
                    if (s is >= 0 and < 64) forbidden |= 1UL << s;
                }
                var farthest = SbExLivingParty(false).OrderByDescending(x => DistanceSquared(x.Actor.Actor.Position, topCosmoDiveSource.Actor.Position)).FirstOrDefault().Actor;
                if (farthest != null)
                    topCosmoDiveStacks.Add(new(farthest, 6f, topCosmoDiveAct, 6, 6, forbidden));
            }
        }

        UpdateTopNdw(topDeltaNdw, "P5NearDistantWorld");
        UpdateTopNdw(topSigmaNdw, "P5SigmaNearDistantWorld");
        UpdateTopNdw(topOmegaNdw, "P5OmegaNearDistantWorld");
    }

    private void UpdateTopNdw(TopNearDistantState st, string name)
    {
        if (!SbUltHas(name)) return;
        st.Spreads.Clear();
        st.Risky = 0;
        st.Targets = st.CompletedJumps;

        void AddChain(BozjaActor? start, int numDone, bool close)
        {
            void AddSpread(BozjaActor target, float radius, int order)
            {
                st.Spreads.Add(new(target, radius, st.FirstActivation.AddSeconds(order)));
                var slot = SbExSlot(target);
                if (slot is >= 0 and < 64)
                {
                    var bit = 1UL << slot;
                    if ((st.Targets & bit) != 0) st.Risky |= bit;
                    else st.Targets |= bit;
                }
            }
            if (numDone == 0 && start != null)
                AddSpread(start, 8f, 0);
            if (numDone <= 1 && start != null)
            {
                var q = SbExLivingParty(false).Where(x => !ReferenceEquals(x.Actor, start));
                start = (close
                    ? q.OrderBy(x => DistanceSquared(x.Actor.Actor.Position, start.Actor.Position))
                    : q.OrderByDescending(x => DistanceSquared(x.Actor.Actor.Position, start.Actor.Position))).FirstOrDefault().Actor;
                if (start != null) AddSpread(start, 4f, 1);
            }
            if (numDone <= 2 && start != null)
            {
                var q = SbExLivingParty(false).Where(x => !ReferenceEquals(x.Actor, start));
                start = (close
                    ? q.OrderBy(x => DistanceSquared(x.Actor.Actor.Position, start.Actor.Position))
                    : q.OrderByDescending(x => DistanceSquared(x.Actor.Actor.Position, start.Actor.Position))).FirstOrDefault().Actor;
                if (start != null) AddSpread(start, 4f, 2);
            }
        }

        AddChain(st.NearWorld, st.NumNearJumpsDone, true);
        AddChain(st.DistantWorld, st.NumDistantJumpsDone, false);

        // Mirror GenericStackSpread.Update filtering overlapping Stack targets -> Spreads
        st.ComputedSpreads.Clear();
        st.ComputedSpreads.AddRange(st.Spreads);
    }

    private void ObserveTopActorCreated(BozjaActor actor)
    {
        if (!Active) return;
        if (SbUltHas("P1ProgramLoop") && actor.Actor.Oid == 0x1EB83Du)
            topProgramLoopTowers.Add(actor);
        if (SbUltHas("P5Delta") && actor.Actor.Oid is 0x3D5Du or 0x3D5Eu)
        {
            var (closestSlot, closestPlayer) = SbExLivingParty(true)
                .OrderBy(x => DistanceSquared(x.Actor.Actor.Position, actor.Actor.Position))
                .FirstOrDefault();
            if (closestPlayer != null && closestSlot is >= 0 and < 64)
                topDeltaPlayers[closestSlot].RocketPunch = actor;
            if (++TopDeltaPunchesSpawned == 8)
                InitTopDeltaAssignments();
        }
        if (SbUltHas("P5Sigma") && SbUltHas("P5SigmaTowers") || SbUltHas("P5SigmaTowers"))
        {
            var numSoakers = actor.Actor.Oid switch { 0x1EB83Du => 1, 0x1EB83Eu => 2, _ => 0 };
            if (numSoakers > 0 && SbUltHas("P5SigmaTowers"))
            {
                topSigmaTowers.Add(new(actor.Actor.Position, 3f, numSoakers, numSoakers, 0, default, actor.Actor.Id));
                topSigmaTowerSoakerSum += numSoakers;
                if (topSigmaTowerSoakerSum == 8)
                    InitTopSigmaTowerAssignments();
            }
        }
    }

    private void ObserveTopPlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (id == 0x1E43)
        {
            if (SbUltHas("P2PartySynergyDoubleAOEs"))
            {
                var pos = SbExQuantized(actor.Actor.Position);
                var act = Now.AddSeconds(5.1d);
                var rot = actor.Actor.Rotation;
                var rule = SbUltRule("P2PartySynergyDoubleAOEs")!;
                if (actor.Actor.Oid == 0x3D62u)
                    topSynergyDoubleAoes.Add(EwExMakeCast(rule, actor, actor.Actor.ModelState == 4 ? EndwalkerUltimateCatalog.TopDonut10_40 : EndwalkerUltimateCatalog.TopCircle10, pos, rot, act));
                else if (actor.Actor.Oid == 0x3D63u)
                {
                    if (actor.Actor.ModelState == 4)
                    {
                        topSynergyDoubleAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopSideRect, pos, rot + MathF.PI * 0.5f, act));
                        topSynergyDoubleAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopSideRect, pos, rot - MathF.PI * 0.5f, act));
                    }
                    else
                    {
                        topSynergyDoubleAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopCross100x5, pos, rot, act));
                    }
                }
            }
            if (SbUltHas("P2PartySynergyEfficientBladework") && actor.Actor.Oid == 0x3D62u)
                topBladeworkSources.Add(actor);
            if (SbUltHas("P5Delta"))
            {
                if (actor.Actor.Oid == 0x3D6Cu)
                    topDeltaEyeDir = SbExOrthoR(Vector3.Normalize((actor.Actor.Position - EndwalkerUltimateCatalog.TOPCenter) with { Y = 0f }));
                else if (actor.Actor.Oid == 0x394Du)
                    topDeltaEyeDir = SbExOrthoL(Vector3.Normalize((actor.Actor.Position - EndwalkerUltimateCatalog.TOPCenter) with { Y = 0f }));
            }
            if (SbUltHas("P5DeltaOpticalLaser") && actor.Actor.Oid is 0x3D6Cu or 0x394Du)
            {
                TopDeltaOpticalSource ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3D64u);
                topDeltaOpticalAct = Now.AddSeconds(20d);
            }
            if (SbUltHas("P5Sigma"))
            {
                if (actor.Actor.Oid == 0x3D67u)
                    topSigmaWaveNorthDir -= (actor.Actor.Position - EndwalkerUltimateCatalog.TOPCenter) with { Y = 0f };
                else if (actor.Actor.Oid == 0x3D68u)
                    topSigmaWaveNorthDir = (actor.Actor.Position - EndwalkerUltimateCatalog.TOPCenter) with { Y = 0f };
            }
            if (SbUltHas("P5SigmaDoubleAOEs") && actor.Actor.Oid == 0x3D68u)
            {
                var pos = SbExQuantized(actor.Actor.Position);
                var act = Now.AddSeconds(15.1d);
                var rot = actor.Actor.Rotation;
                var rule = SbUltRule("P5SigmaDoubleAOEs")!;
                if (actor.Actor.ModelState == 4)
                {
                    topSigmaDoubleAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopSideRect, pos, rot + MathF.PI * 0.5f, act));
                    topSigmaDoubleAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopSideRect, pos, rot - MathF.PI * 0.5f, act));
                }
                else
                {
                    topSigmaDoubleAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopCross100x5, pos, rot, act));
                    topSigmaDoubleShow = true;
                }
            }
            if (SbUltHas("P5OmegaDoubleAOEs"))
            {
                var pos = SbExQuantized(actor.Actor.Position);
                var act = Now.AddSeconds(13.2d);
                var rot = actor.Actor.Rotation;
                var rule = SbUltRule("P5OmegaDoubleAOEs")!;
                if (actor.Actor.Oid == 0x3D69u)
                    topOmegaDoubleAoes.Add(EwExMakeCast(rule, actor, actor.Actor.ModelState == 4 ? EndwalkerUltimateCatalog.TopDonut10_40 : EndwalkerUltimateCatalog.TopCircle10, pos, rot, act));
                else if (actor.Actor.Oid == 0x3D6Au)
                {
                    if (actor.Actor.ModelState == 4)
                    {
                        topOmegaDoubleAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopSideRect, pos, rot + MathF.PI * 0.5f, act));
                        topOmegaDoubleAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopSideRect, pos, rot - MathF.PI * 0.5f, act));
                    }
                    else
                    {
                        topOmegaDoubleAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopCross100x5, pos, rot, act));
                    }
                }
            }
        }
        if (SbUltHas("P3ColossalBlow") && actor.Actor.Oid is 0x3D66u or 0x3D67u && id is 0x1E43 or 0x1E44)
            topColossalAoes.Add(EwExMakeCast(SbUltRule("P3ColossalBlow")!, actor, EndwalkerUltimateCatalog.TopCircle11, SbExQuantized(actor.Actor.Position), 0f, Now.AddSeconds(13.5d)));
    }

    private void ObserveTopStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        bool Match(string name) => SbUltHas(name) && (onlyRule == null || onlyRule.Component == name);
        var slot = SbExSlot(actor);

        if (gain && (Match("P1ProgramLoop") || Match("P1Pantokrator")))
        {
            var order = status.Id switch { 3004u => 1, 3005u => 2, 3006u => 3, 3451u => 4, _ => 0 };
            if (order > 0 && slot is >= 0 and < 64)
                topAssignOrder[slot] = order;
        }
        if (Match("P2Invincibility") && status.Id == 671u)
        {
            if (gain && !topInvincibleActors.Contains(actor)) topInvincibleActors.Add(actor);
            else if (!gain) topInvincibleActors.Remove(actor);
        }
        if (Match("P2PacketFilter"))
        {
            if (gain)
            {
                if (status.Id == 1675u) { topPacketOmegaM.Remove(actor); if (!topPacketOmegaF.Contains(actor)) topPacketOmegaF.Add(actor); }
                else if (status.Id == 3454u) { topPacketOmegaF.Remove(actor); if (!topPacketOmegaM.Contains(actor)) topPacketOmegaM.Add(actor); }
                else if (status.Id is 3499u or 3500u && slot is >= 0 and < 64)
                    topPacketPlayerStates[slot] = status.Id == 3500u ? 1 : 2;
            }
            else if (status.Id is 3499u or 3500u && slot is >= 0 and < 64)
                topPacketPlayerStates[slot] = 0;
        }
        if (Match("P2OptimizedPassageOfArms") && status.Id == 671u && actor.Actor.Oid == 0x3D60u)
        {
            if (gain) topPassageOmegaM = actor;
            else if (ReferenceEquals(topPassageOmegaM, actor)) topPassageOmegaM = null;
        }
        if (gain && Match("P2PartySynergy"))
        {
            if (status.Id == 3427u) topSynergyGlitch = 1;
            else if (status.Id == 3428u) topSynergyGlitch = 2;
        }
        if (Match("P3SniperCannon"))
        {
            if (gain)
            {
                if (status.Id == 3425u)
                {
                    topSniperSpreads.Add(new(actor, 6f, status.ExpiresAt));
                    if (slot is >= 0 and < 64) topSniperRoles[slot] = 1;
                }
                else if (status.Id == 3426u)
                {
                    topSniperStacks.Add(new(actor, 6f, status.ExpiresAt, 2, 2, 0));
                    if (slot is >= 0 and < 64) topSniperRoles[slot] = 2;
                }
            }
            else
            {
                if (status.Id == 3425u) topSniperSpreads.RemoveAll(s => ReferenceEquals(s.Target, actor));
                else if (status.Id == 3426u) topSniperStacks.RemoveAll(s => ReferenceEquals(s.Target, actor));
            }
        }
        if (gain && Match("P3HelloWorld") && slot is >= 0 and < 64)
        {
            switch (status.Id)
            {
                case 3436u: TopHwAssignRole(slot, 2); break;
                case 3437u: TopHwAssignRole(slot, 0); break;
                case 3438u: TopHwAssignRot(slot, 1); break;
                case 3439u: TopHwAssignRot(slot, 2); break;
                case 3503u when (status.ExpiresAt - Now).TotalSeconds < 30d: TopHwAssignRole(slot, 3); break;
                case 3441u when (status.ExpiresAt - Now).TotalSeconds < 30d: TopHwAssignRole(slot, 1); break;
            }
        }
        if (gain && Match("P3OversampledWaveCannon") && slot is >= 0 and < 64)
        {
            var angle = status.Id switch { 3453u => MathF.PI * 0.5f, 3452u => -MathF.PI * 0.5f, _ => 0f };
            if (angle != 0f)
            {
                topP3MonitorPlayerAngles[slot] = angle;
                if (++topP3MonitorNumAngles == 3)
                {
                    // With empty PartyRolesConfig, P3MonitorsAssignments.Resolve(Raid) is empty; order stays 0.
                }
            }
        }
        if (gain && Match("P5Delta"))
        {
            switch (status.Id)
            {
                case 3442u: topDeltaNearWorld = actor; break;
                case 3443u: topDeltaDistantWorld = actor; break;
                case 3452u or 3453u: topDeltaMonitorTarget = actor; break;
            }
        }
        if (gain && Match("P5DeltaOversampledWaveCannon"))
        {
            var angle = status.Id switch { 3453u => MathF.PI * 0.5f, 3452u => -MathF.PI * 0.5f, _ => 0f };
            if (angle != 0f && slot is >= 0 and < 64)
            {
                topDeltaMonitorPlayer = actor;
                topDeltaMonitorPlayerAngle = angle;
            }
        }
        if (gain && Match("P5NearDistantWorld"))
        {
            if (status.Id == 3442u) { topDeltaNdw.NearWorld = actor; topDeltaNdw.FirstActivation = status.ExpiresAt; }
            else if (status.Id == 3443u) { topDeltaNdw.DistantWorld = actor; topDeltaNdw.FirstActivation = status.ExpiresAt; }
        }
        if (gain && Match("P5SigmaNearDistantWorld"))
        {
            if (status.Id == 3442u) { topSigmaNdw.NearWorld = actor; topSigmaNdw.FirstActivation = status.ExpiresAt; }
            else if (status.Id == 3443u) { topSigmaNdw.DistantWorld = actor; topSigmaNdw.FirstActivation = status.ExpiresAt; }
            else if (status.Id == 3444u && slot is >= 0 and < 64) topSigmaDynamisStacks |= 1UL << slot;
        }
        if (gain && Match("P5Sigma"))
        {
            if (status.Id == 3427u) topSigmaGlitch = 1;
            else if (status.Id == 3428u) topSigmaGlitch = 2;
        }
        if (gain && Match("P5OmegaNearDistantWorld") && slot is >= 0 and < 64)
        {
            switch (status.Id)
            {
                case 3442u: topOmegaNdwNear |= 1UL << slot; break;
                case 3443u: topOmegaNdwDistant |= 1UL << slot; break;
                case 3004u: topOmegaNdwFirst |= 1UL << slot; topOmegaNdwFirstAct = status.ExpiresAt; break;
                case 3005u: topOmegaNdwSecond |= 1UL << slot; topOmegaNdwSecondAct = status.ExpiresAt; break;
            }
        }
        if (gain && Match("P5OmegaBlaster") && status.Id == 3444u && status.Param >= 3 && slot is >= 0 and < 64)
            topOmegaBlasterForbidden &= ~(1UL << slot);
    }

    private void TopHwAssignRole(int slot, int role)
    {
        if (topHwInitialRoles[slot] == -1)
        {
            topHwInitialRoles[slot] = role;
            TopHwInitDefamation(slot);
        }
    }

    private void TopHwAssignRot(int slot, int color)
    {
        if (topHwInitialRots[slot] == 0)
        {
            topHwInitialRots[slot] = color;
            TopHwInitDefamation(slot);
        }
    }

    private void TopHwInitDefamation(int slot)
    {
        var role = topHwInitialRoles[slot];
        var color = topHwInitialRots[slot];
        if (role == -1 || color == 0 || role is 1 or 3) return;
        if (role == 2) color = color == 1 ? 2 : 1;
        if (topHwDefamationColor == 0) topHwDefamationColor = color;
    }

    private void ObserveTopIcon(BozjaActor actor, uint icon, ulong target)
    {
        var slot = SbExSlot(actor);
        if (SbUltHas("P1WaveCannonKyrios") && icon == 23u && TopBossP1() is { } p1)
            topP1WaveCannonBaits.Add(new(p1, actor, EndwalkerUltimateCatalog.TopWaveCannon50x6Rect, default));
        if (SbUltHas("P2PartySynergy"))
        {
            var order = icon switch { 419u => 1, 418u => 2, 416u => 3, 417u => 4, _ => 0 };
            if (order > 0 && slot is >= 0 and < 64)
                topAssignOrder[slot] = order;
        }
        if (SbUltHas("P2PartySynergySpotlight") && icon == 100u)
            topSpotlightBuffered.Add(actor);
        if (SbUltHas("P2PartySynergyEfficientBladework") && icon == 100u && slot is >= 0 and < 64)
        {
            if (topBladeworkFirstStackSlot < 0) topBladeworkFirstStackSlot = slot;
            else
            {
                var o1 = topAssignOrder[topBladeworkFirstStackSlot];
                var o2 = topAssignOrder[slot];
                var g1 = topAssignGroup[topBladeworkFirstStackSlot];
                var g2 = topAssignGroup[slot];
                if (g1 == g2)
                {
                    int NsOrder(int g, int o) => (g == 1 || topSynergyGlitch == 1) ? o : (o switch { 1 => 4, 2 => 3, 3 => 2, 4 => 1, _ => 0 });
                    var s1o = NsOrder(g1, o1);
                    var s2o = NsOrder(g2, o2);
                    var adjustOrder = s1o > s2o ? o1 : o2;
                    for (var s = 0; s < 64; ++s)
                    {
                        if (topAssignOrder[s] == adjustOrder)
                        {
                            topBladeworkFirstGroup ^= 1UL << s;
                            if (topBladeworkSwaps.Length > 0) topBladeworkSwaps += ", ";
                            if (SbExPartyMemberActor(s) is { } m)
                                topBladeworkSwaps += ""; // replay actors preserve slot match without name lookup
                        }
                    }
                }
                else topBladeworkSwaps = "None";
            }
        }
        if (SbUltHas("P5Delta") && actor.Actor.Oid is 0x3D66u or 0x3D67u)
        {
            var rot = icon switch { 156u => -20f * (MathF.PI / 180f), 157u => 20f * (MathF.PI / 180f), _ => 0f };
            if (rot != 0f)
                topDeltaArmRotations[TopDeltaArmIndex(actor.Actor.Position - EndwalkerUltimateCatalog.TOPCenter)] = rot;
        }
        if (SbUltHas("P5Sigma") && slot is >= 0 and < 64)
        {
            var order = icon switch { 419u => 1, 418u => 2, 416u => 3, 417u => 4, _ => 0 };
            if (order > 0) topSigmaOrders[slot] = order;
            else if (icon == 244u)
            {
                topSigmaWaveTargets[slot] = true;
                if (++topSigmaNumWaveTargets == 6) InitTopSigmaSpreadPositions();
            }
        }
        if (SbUltHas("P5SigmaWaveCannon") && icon == 244u && slot is >= 0 and < 64)
            topSigmaWaveMask |= 1UL << slot;
        if (SbUltHas("P5SigmaRearLasers") && actor.Actor.Oid == 0x3D6Bu)
        {
            var rot = icon switch { 156u => -9f * (MathF.PI / 180f), 157u => 9f * (MathF.PI / 180f), _ => 0f };
            if (rot != 0f)
            {
                topSigmaLaserOrigin = actor.Actor.Position;
                topSigmaLaserStartDir = actor.Actor.Rotation;
                topSigmaLaserCurDir = actor.Actor.Rotation;
                topSigmaLaserRot = rot;
                topSigmaLaserNextAct = Now.AddSeconds(10.1d);
                topSigmaLaserBaseTime = topSigmaLaserNextAct > Now ? topSigmaLaserNextAct : Now;
                topSigmaLaserLeft = 14;
            }
        }
        if (SbUltHas("P6CosmoMeteorFlares") && icon == 346u)
        {
            topCosmoMeteorFlareSpreads.Add(new(actor, 20f, Now.AddSeconds(8.1d)));
            if (topCosmoMeteorFlareSpreads.Count == 3)
            {
                var stackTarget = SbExLivingParty(false).FirstOrDefault(x => !topCosmoMeteorFlareSpreads.Any(s => ReferenceEquals(s.Target, x.Actor))).Actor;
                if (stackTarget != null)
                    topCosmoMeteorFlareStacks.Add(new(stackTarget, 6f, Now.AddSeconds(8.1f), 5, 8, 0));
            }
        }
    }

    private void ObserveTopTether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        bool Match(string name) => SbUltHas(name) && (onlyRule == null || onlyRule.Component == name);
        var sSlot = SbExSlot(source);
        var tSlot = Actors.TryGetValue(tether.Target, out var tgtActor) ? SbExSlot(tgtActor) : -1;

        if (Match("P1ProgramLoop") && tether.Id == 89u && sSlot is >= 0 and < 64)
        {
            if (lost) topProgramLoopTethers &= ~(1UL << sSlot);
            else topProgramLoopTethers |= 1UL << sSlot;
        }
        if (Match("P2OptimizedBladedance") && tether.Id == 84u && tgtActor != null)
        {
            var player = source.Actor.Oid == 0 ? source : (tgtActor.Actor.Oid == 0 ? tgtActor : null);
            var enemy = ReferenceEquals(player, source) ? tgtActor : (ReferenceEquals(player, tgtActor) ? source : null);
            if (player != null && enemy != null)
            {
                if (lost)
                    topBladedanceBaits.RemoveAll(b => ReferenceEquals(b.Source, enemy) && ReferenceEquals(b.Target, player));
                else
                    topBladedanceBaits.Add(new(enemy, player, EndwalkerUltimateCatalog.TopBladedanceCone, topBladedanceBaits.Count > 0 ? topBladedanceBaits[0].Activation : Now));
            }
        }
        if (!lost && Match("P5Delta"))
        {
            if (tether.Id is 200u or 201u && sSlot is >= 0 and < 64 && tSlot is >= 0 and < 64)
            {
                var isLocal = tether.Id == 200u;
                topDeltaPlayers[sSlot].PartnerSlot = tSlot;
                topDeltaPlayers[tSlot].PartnerSlot = sSlot;
                topDeltaPlayers[sSlot].IsLocal = topDeltaPlayers[tSlot].IsLocal = isLocal;
                (isLocal ? topDeltaLocalTethers : topDeltaRemoteTethers).Add((sSlot, tSlot));
            }
            else if (tether.Id is 224u or 225u)
            {
                TopDeltaTethersActive = true;
            }
        }
        if (lost && Match("P5Delta") && tether.Id is 224u or 225u && sSlot is >= 0 and < 64 && tSlot is >= 0 and < 64)
        {
            topDeltaPlayers[sSlot].TetherBroken = topDeltaPlayers[tSlot].TetherBroken = true;
            ++TopDeltaTethersBroken;
        }
        if (!lost && Match("P5Sigma") && tether.Id == 222u && sSlot is >= 0 and < 64 && tSlot is >= 0 and < 64)
        {
            topSigmaPartners[sSlot] = tSlot;
            topSigmaPartners[tSlot] = sSlot;
        }
        if (Match("P5SigmaHyperPulse") && tether.Id == 17u && tgtActor != null)
        {
            var player = source.Actor.Oid == 0 ? source : (tgtActor.Actor.Oid == 0 ? tgtActor : null);
            var enemy = ReferenceEquals(player, source) ? tgtActor : (ReferenceEquals(player, tgtActor) ? source : null);
            if (player != null && enemy != null)
            {
                if (lost)
                    topSigmaHyperBaits.RemoveAll(b => ReferenceEquals(b.Source, enemy) && ReferenceEquals(b.Target, player));
                else
                    topSigmaHyperBaits.Add(new(enemy, player, EndwalkerUltimateCatalog.TopSigmaHyperPulseRect, topSigmaHyperBaits.Count > 0 ? topSigmaHyperBaits[0].Activation : Now));
            }
        }
        if (Match("P5OmegaBlaster") && tether.Id == 89u && tgtActor != null)
        {
            var player = source.Actor.Oid == 0 ? source : (tgtActor.Actor.Oid == 0 ? tgtActor : null);
            var enemy = ReferenceEquals(player, source) ? tgtActor : (ReferenceEquals(player, tgtActor) ? source : null);
            if (player != null && enemy != null)
            {
                if (lost)
                    topOmegaBlasterBaits.RemoveAll(b => ReferenceEquals(b.Source, enemy) && ReferenceEquals(b.Target, player));
                else
                    topOmegaBlasterBaits.Add(new(enemy, player, EndwalkerUltimateCatalog.TopCircle15, topOmegaBlasterBaits.Count > 0 ? topOmegaBlasterBaits[0].Activation : Now));
            }
        }
    }

    private bool StartTop(BozjaActor actor, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule) || actor.Cast is not { } spell)
            return true;

        switch (rule.Component)
        {
            case "P1FlameThrower" when spell.ActionId is 31501u or 32368u:
                topFlameThrowerAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopFlameThrowerCone, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "SolarRayM" when spell.ActionId == 32362u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } srm)
                    topSolarRayMBaits.Add(new(actor, srm, EndwalkerUltimateCatalog.TopCircle5, SbUltCastFinish(actor)));
                return true;
            case "SolarRayF" when spell.ActionId == 32363u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } srf)
                    topSolarRayFBaits.Add(new(actor, srf, EndwalkerUltimateCatalog.TopCircle5, SbUltCastFinish(actor)));
                return true;
            case "P2BeyondDefense":
                if (spell.ActionId == 32369u) topBeyondSource = actor;
                else if (spell.ActionId == 31527u)
                {
                    topBeyondSource = actor;
                    TopBeyondDefenseMechanic = 1;
                    topBeyondAct = SbUltCastFinish(actor, 0.2d);
                }
                return true;
            case "P3WaveRepeater" when spell.ActionId == 31567u:
                topWaveRepeaterSeqs.Add((spell.Location, 0, SbUltCastFinish(actor)));
                return true;
            case "P3HelloWorld" when spell.ActionId is 31583u or 31584u:
                var isDef = (spell.ActionId == 31583u ? 1 : 2) == topHwDefamationColor;
                var soakerRole = isDef ? 0 : 2;
                if (isDef && topHwTowers.Count < 64) topHwDefamationTowersMask |= 1UL << topHwTowers.Count;
                ulong hwForbidden = 0;
                foreach (var (s, _) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && TopHwRoleForNextTowers(s) != soakerRole)
                        hwForbidden |= 1UL << s;
                topHwTowers.Add((new(spell.Location, 6f, 1, 1, hwForbidden, default, actor.Actor.Id), isDef));
                return true;
            case "P3OversampledWaveCannon" when spell.ActionId is 31595u or 31596u:
                topP3MonitorBoss = actor;
                topP3MonitorBossAngle = spell.ActionId == 31596u ? MathF.PI * 0.5f : -MathF.PI * 0.5f;
                topP3MonitorResolve = SbUltCastFinish(actor);
                return true;
            case "P3OversampledWaveCannonSpread" when spell.ActionId is 31595u or 31596u:
                var actP3Mon = SbUltCastFinish(actor);
                foreach (var (_, p) in SbExLivingParty(true))
                    topP3MonitorSpreads.Add(new(p, 7f, actP3Mon));
                return true;
            case "P4WaveCannonProtean" when spell.ActionId == 31617u:
                topP4ProteanSource = actor;
                ShowTopP4Proteans();
                return true;
            case "P5SolarRay" when spell.ActionId is 33196u or 33197u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } p5sr)
                    topP5SolarRayBaits.Add(new(actor, p5sr, EndwalkerUltimateCatalog.TopCircle5, default));
                return true;
            case "P5Delta" when spell.ActionId == 31482u:
                topDeltaExplosionsBaited = true;
                return true;
            case "P5Delta" when spell.ActionId == 31639u:
                topDeltaMonitorSafeDir = TopAngleToDir((spell.Rotation ?? actor.Actor.Rotation) + MathF.PI * 0.5f) * -1f;
                return true;
            case "P5Delta" when spell.ActionId == 31638u:
                topDeltaMonitorSafeDir = TopAngleToDir((spell.Rotation ?? actor.Actor.Rotation) - MathF.PI * 0.5f) * -1f;
                return true;
            case "P5Delta" when spell.ActionId is 31636u or 31637u:
                topDeltaSwivelSafeDir = TopAngleToDir(spell.Rotation ?? actor.Actor.Rotation) * -1f;
                return true;
            case "P5DeltaHyperPulse" when spell.ActionId == 31600u:
                var dRot = topDeltaArmRotations[TopDeltaArmIndex(actor.Actor.Position - EndwalkerUltimateCatalog.TOPCenter)];
                for (var i = 0; i < 6; ++i)
                    topDeltaHyperPulseAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopDeltaHyperPulseRect,
                        spell.Location, SbExNormalizeAngle((spell.Rotation ?? actor.Actor.Rotation) + i * dRot), SbUltCastFinish(actor, i * 0.6d)));
                return true;
            case "P5DeltaOversampledWaveCannon" when spell.ActionId is 31638u or 31639u:
                var angle = spell.ActionId == 31639u ? MathF.PI * 0.5f : -MathF.PI * 0.5f;
                topDeltaMonitorBoss = actor;
                topDeltaMonitorBossAngle = angle;
                var bossSide = angle > 0f ? 2 : 1; // 2=South, 1=North
                var dMonAct = SbUltCastFinish(actor);
                topDeltaMonitorBossIntended = topDeltaMonitorPlayerIntended = 0;
                foreach (var (s, p) in SbExLivingParty(true))
                {
                    if (s is < 0 or >= 64) continue;
                    var ps = topDeltaPlayers[s];
                    if (ps.IsLocal)
                    {
                        topDeltaMonitorSpreads.Add(new(p, 7f, dMonAct));
                        if (ps.SideAssignment == bossSide) topDeltaMonitorBossIntended |= 1UL << s;
                        else topDeltaMonitorPlayerIntended |= 1UL << s;
                    }
                }
                return true;
            case "P5DeltaSwivelCannon" when spell.ActionId is 31636u or 31637u:
                topDeltaSwivelAoe = EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopSwivelCone, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor));
                return true;
            case "P5SigmaWaveCannon" when spell.ActionId == 31603u:
                for (var s = 0; s < 64; ++s)
                    if ((topSigmaWaveMask & (1UL << s)) != 0 && SbExPartyMemberActor(s) is { } tgt)
                        topSigmaWaveBaits.Add(new(actor, tgt, EndwalkerUltimateCatalog.TopSigmaWaveCannonCone, default));
                return true;
            case "P5OmegaDiffuseWaveCannon" when spell.ActionId is 31643u or 31644u:
                var first = (spell.Rotation ?? actor.Actor.Rotation) + (spell.ActionId == 31643u ? 0f : MathF.PI * 0.5f);
                var act1 = SbUltCastFinish(actor, 1.1d);
                var act2 = SbUltCastFinish(actor, 5.2d);
                topOmegaDiffuseAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopOmegaDiffuseCone, spell.Location, first, act1));
                topOmegaDiffuseAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopOmegaDiffuseCone, spell.Location, first + MathF.PI, act1));
                topOmegaDiffuseAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopOmegaDiffuseCone, spell.Location, first + MathF.PI * 0.5f, act2));
                topOmegaDiffuseAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopOmegaDiffuseCone, spell.Location, first - MathF.PI * 0.5f, act2));
                return true;
            case "P5OmegaOversampledWaveCannon" when spell.ActionId is 31638u or 31639u:
                topOmegaMonitorBoss = actor;
                topOmegaMonitorBossAngle = spell.ActionId == 31639u ? MathF.PI * 0.5f : -MathF.PI * 0.5f;
                return true;
            case "P5BlindFaith" when spell.ActionId == 32626u:
                topBlindFaithCasters.Add(actor);
                return true;
            case "P6CosmoArrow" when spell.ActionId == 31651u:
                var off = actor.Actor.Position - EndwalkerUltimateCatalog.TOPCenter;
                var ax = MathF.Abs(off.X);
                var az = MathF.Abs(off.Z);
                var cAct = SbUltCastFinish(actor);
                var cRot = spell.Rotation ?? actor.Actor.Rotation;
                var cPos = actor.Actor.Position;
                if (ax < 5f)
                {
                    topCosmoArrowLines.Add(new() { Shape = EndwalkerUltimateCatalog.TopCosmoArrowFirstRect, Next = cPos, Direction = cRot, Advance = Vector3.UnitX, NextExplosion = cAct, ExplosionsLeft = 4 });
                    topCosmoArrowLines.Add(new() { Shape = null, Next = cPos, Direction = cRot, Advance = -Vector3.UnitX, NextExplosion = cAct, ExplosionsLeft = 4 });
                    if (topCosmoArrowPattern == 0) topCosmoArrowPattern = 1;
                }
                else if (az < 5f)
                {
                    topCosmoArrowLines.Add(new() { Shape = EndwalkerUltimateCatalog.TopCosmoArrowFirstRect, Next = cPos, Direction = cRot, Advance = Vector3.UnitZ, NextExplosion = cAct, ExplosionsLeft = 4 });
                    topCosmoArrowLines.Add(new() { Shape = null, Next = cPos, Direction = cRot, Advance = -Vector3.UnitZ, NextExplosion = cAct, ExplosionsLeft = 4 });
                    if (topCosmoArrowPattern == 0) topCosmoArrowPattern = 1;
                }
                else if (ax < 18f)
                {
                    topCosmoArrowLines.Add(new() { Shape = EndwalkerUltimateCatalog.TopCosmoArrowFirstRect, Next = cPos, Direction = cRot, Advance = new(off.X < 0 ? 1f : -1f, 0f, 0f), NextExplosion = cAct, ExplosionsLeft = 7 });
                    if (topCosmoArrowPattern == 0) topCosmoArrowPattern = 2;
                }
                else if (az < 18f)
                {
                    topCosmoArrowLines.Add(new() { Shape = EndwalkerUltimateCatalog.TopCosmoArrowFirstRect, Next = cPos, Direction = cRot, Advance = new(0f, 0f, off.Z < 0 ? 1f : -1f), NextExplosion = cAct, ExplosionsLeft = 7 });
                    if (topCosmoArrowPattern == 0) topCosmoArrowPattern = 2;
                }
                return true;
            case "P6CosmoDive" when spell.ActionId == 31654u:
                topCosmoDiveSource = actor;
                topCosmoDiveAct = SbUltCastFinish(actor, 2.5d);
                return true;
            case "P6WaveCannonExaflare" when spell.ActionId == 31661u:
                var rotEx = spell.Rotation ?? actor.Actor.Rotation;
                var (sx, cx) = EwExDir(rotEx);
                topP6Exaflares.Add(new(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.TopCircle8, actor.Actor.Position, 0f, SbUltCastFinish(actor)),
                    new Vector3(8f * sx, 0f, 8f * cx), left: 7, maxShown: 2, interval: 1.1d));
                ++topP6ExaflareVersion;
                return true;
            case "P6WaveCannonProteans" when spell.ActionId == 31657u:
                foreach (var (_, p) in SbExLivingParty(true))
                    topP6ProteanBaits.Add(new(actor, p, EndwalkerUltimateCatalog.TopP6WaveCannonRect, default));
                return true;
            case "P6WaveCannonWildCharge" when spell.ActionId == 31657u:
                topP6WildChargeSource = actor;
                Array.Clear(topP6WildChargeRoles);
                var targetAssigned = false;
                foreach (var (s, p) in SbExLivingParty(true))
                {
                    if (s is < 0 or >= 64) continue;
                    topP6WildChargeRoles[s] = EwExTank(p) ? 3 : (targetAssigned ? 4 : 1);
                    if (topP6WildChargeRoles[s] == 1) targetAssigned = true;
                }
                return true;
            case "P1BallisticImpact" or "P2OptimizedSagittariusArrow" or "P4WaveCannonProteanAOE"
                or "P5DeltaExplosion" or "P6WaveCannonPuddle" or "P6CosmoMeteorPuddles":
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            default:
                return true;
        }
    }

    private bool FinishTop(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!sbUltActiveRules.Contains(rule)) return true;

        switch (rule.Component)
        {
            case "P1FlameThrower" when spell.ActionId is 31501u or 32368u:
                if (topFlameThrowerAoes.Count != 0) topFlameThrowerAoes.RemoveAt(0);
                return true;
            case "P3HelloWorld" when spell.ActionId is 31583u or 31584u:
                topHwTowers.RemoveAll(t => SbExInCircle(t.Tower.Position, actor.Actor.Position, 1f));
                if (topHwTowers.Count == 0) topHwDefamationTowersMask = 0;
                ++TopHelloWorldCasts;
                return true;
            case "P5DeltaSwivelCannon" when spell.ActionId is 31636u or 31637u:
                topDeltaSwivelAoe = null;
                return true;
            case "P5BlindFaith" when spell.ActionId == 32626u:
                topBlindFaithCasters.Remove(actor);
                return true;
            case "P1BallisticImpact" or "P2OptimizedSagittariusArrow" or "P4WaveCannonProteanAOE"
                or "P5DeltaExplosion" or "P6WaveCannonPuddle" or "P6CosmoMeteorPuddles":
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            default:
                return true;
        }
    }

    private void ObserveTopEffect(BozjaActor caster, uint action, ulong target, Vector3? position, ulong[]? targets = null)
    {
        switch (action)
        {
            case 31492u or 31494u when SbUltHas("P1ProgramLoop"): ++TopProgramLoopTowersDone; break;
            case 31498u when SbUltHas("P1ProgramLoop"): ++TopProgramLoopTethersDone; break;
            case 31502u when SbUltHas("P1Pantokrator"): ++TopPantokratorSpreadsDone; break;
            case 31503u when SbUltHas("P1Pantokrator"): ++TopPantokratorStacksDone; break;
            case 31504u when SbUltHas("P1DiffuseWaveCannonKyrios"): ++TopP1DiffuseCasts; break;
            case 31505u when SbUltHas("P1WaveCannonKyrios"): topP1WaveCannonBaits.Clear(); break;
            case 32362u when SbUltHas("SolarRayM"): topSolarRayMBaits.Clear(); break;
            case 32363u when SbUltHas("SolarRayF"): topSolarRayFBaits.Clear(); break;
            case 31525u or 31526u or 31530u or 31533u:
                if (SbUltHas("P2PartySynergyDoubleAOEs")) ++TopSynergyDoubleCasts;
                if (action == 31526u && SbUltHas("P2PartySynergyEfficientBladework")) ++TopEfficientBladeworkCasts;
                if (SbUltHas("P5OmegaDoubleAOEs")) ++TopOmegaDoubleCasts;
                break;
            case 31535u when SbUltHas("P2PartySynergyOptimizedFire"): topSynergyFireSpreads.Clear(); break;
            case 31521u:
                if (SbUltHas("P2PartySynergyOpticalLaser")) ++TopOpticalLaserCasts;
                if (SbUltHas("P2PartySynergyEfficientBladework")) topBladeworkAct = Now.AddSeconds(9.8d);
                if (SbUltHas("P5DeltaOpticalLaser")) ++TopDeltaOpticalCasts;
                break;
            case 31534u:
                if (SbUltHas("P2PartySynergyDischarger")) ++TopDischargerCasts;
                if (SbUltHas("P2PartySynergySpotlight"))
                {
                    foreach (var p in topSpotlightBuffered) topSpotlightStacks.Add(new(p, 6f, default, 4, 4, 0));
                    topSpotlightBuffered.Clear();
                }
                break;
            case 31536u when SbUltHas("P2PartySynergySpotlight"):
                topSpotlightStacks.RemoveAll(s => s.Target.Actor.Id == target);
                break;
            case 32629u when SbUltHas("P2OptimizedBladedance"):
                ++TopBladedanceCasts;
                break;
            case 31528u when SbUltHas("P2BeyondDefense"):
                if (targets is { Length: > 0 })
                {
                    foreach (var tid in targets)
                        if (Actors.GetValueOrDefault(tid) is { } ta && SbExSlot(ta) is >= 0 and < 64)
                            topBeyondForbiddenStack |= 1UL << SbExSlot(ta);
                }
                else if (Actors.GetValueOrDefault(target) is { } t1 && SbExSlot(t1) is >= 0 and < 64)
                    topBeyondForbiddenStack |= 1UL << SbExSlot(t1);
                else if (SbExLivingParty(false).FirstOrDefault(x => x.Actor.Actor.Id == target).Slot is >= 0 and < 64)
                { }
                if (SbUltHas("P5Delta")) topDeltaBeyondTarget = Actors.GetValueOrDefault(target);
                TopBeyondDefenseMechanic = 2;
                topBeyondAct = Now.AddSeconds(3.2d);
                break;
            case 31529u when SbUltHas("P2BeyondDefense"):
                TopBeyondDefenseMechanic = 0;
                break;
            case 31524u when SbUltHas("P2CosmoMemory"):
                ++TopCosmoMemoryCasts;
                break;
            case 31567u or 31568u or 31569u or 31570u when SbUltHas("P3WaveRepeater"):
                var ringOrder = action switch { 31567u => 0, 31568u => 1, 31569u => 2, _ => 3 };
                for (var i = 0; i < topWaveRepeaterSeqs.Count; ++i)
                {
                    var seq = topWaveRepeaterSeqs[i];
                    if (seq.NextOrder == ringOrder && SbExInCircle(caster.Actor.Position, seq.Origin, 1f))
                    {
                        var next = ringOrder + 1;
                        if (next >= 4) topWaveRepeaterSeqs.RemoveAt(i);
                        else topWaveRepeaterSeqs[i] = (seq.Origin, next, Now.AddSeconds(2.1d));
                        break;
                    }
                }
                ++TopWaveRepeaterCasts;
                break;
            case 31566u when SbUltHas("P3ColossalBlow"):
                ++TopColossalCasts;
                topColossalAoes.RemoveAll(aoe => SbExInCircle(aoe.Origin, caster.Actor.Position, 1f));
                break;
            case 31578u or 31579u when SbUltHas("P3HelloWorld"):
                var rotSlot = Actors.TryGetValue(target, out var ra) ? SbExSlot(ra) : -1;
                if (rotSlot is >= 0 and < 64)
                {
                    if ((action == 31578u ? 1 : 2) == topHwDefamationColor) topHwDefamationRotDone |= 1UL << rotSlot;
                    else topHwStackRotDone |= 1UL << rotSlot;
                }
                ++TopHelloWorldRotExplodes;
                break;
            case 31587u or 32505u when SbUltHas("P3HelloWorld"):
                ++TopHelloWorldTetherBreaks;
                break;
            case 31597u:
                if (SbUltHas("P3OversampledWaveCannonSpread")) topP3MonitorSpreads.Clear();
                if (SbUltHas("P5DeltaOversampledWaveCannon")) topDeltaMonitorSpreads.Clear();
                if (SbUltHas("P5OmegaOversampledWaveCannon")) { topOmegaMonitorSpreads.Clear(); topOmegaMonitorBoss = null; }
                break;
            case 31614u when SbUltHas("P4WaveCannonProtean"):
                topP4ProteanBaits.Clear();
                ++TopP4ProteanCasts;
                break;
            case 31616u when SbUltHas("P4WaveCannonProteanAOE"):
                ++TopP4ProteanAoeCasts;
                break;
            case 22393u when SbUltHas("P4WaveCannonStack"):
                if (Actors.GetValueOrDefault(target) is { } p4s && SbExSlot(p4s) is >= 0 and < 64)
                    topP4StackTargets |= 1UL << SbExSlot(p4s);
                break;
            case 31615u when SbUltHas("P4WaveCannonStack"):
                topP4StackImminent = false;
                topP4StackTargets = 0;
                break;
            case 31612u when SbUltHas("P4BlueScreen"):
                ++TopBlueScreenCasts;
                break;
            case 33196u or 31489u or 33197u or 31490u when SbUltHas("P5SolarRay"):
                topP5SolarRayBaits.Clear();
                if (++TopP5SolarRayCasts < 2 && Actors.GetValueOrDefault(caster.Actor.TargetId) is { } nextTgt)
                    topP5SolarRayBaits.Add(new(caster, nextTgt, EndwalkerUltimateCatalog.TopCircle5, default));
                break;
            case 31482u when SbUltHas("P5DeltaExplosion"):
                ++TopDeltaExplosionCasts;
                break;
            case 31600u or 31601u when SbUltHas("P5DeltaHyperPulse"):
                ++TopDeltaHyperPulseCasts;
                for (var i = 0; i < topDeltaHyperPulseAoes.Count; ++i)
                {
                    var aoe = topDeltaHyperPulseAoes[i];
                    if (aoe.Source.Actor.Id == caster.Actor.Id && MathF.Abs(SbExNormalizeAngle(aoe.Rotation - caster.Actor.Rotation)) <= MathF.PI / 180f)
                    {
                        topDeltaHyperPulseAoes.RemoveAt(i);
                        break;
                    }
                }
                break;
            case 31625u or 31626u or 33040u or 33041u:
                foreach (var ndw in new[] { topDeltaNdw, topSigmaNdw, topOmegaNdw })
                {
                    var compName = ndw == topDeltaNdw ? "P5NearDistantWorld" : ndw == topSigmaNdw ? "P5SigmaNearDistantWorld" : "P5OmegaNearDistantWorld";
                    if (!SbUltHas(compName)) continue;
                    var mSlot = Actors.TryGetValue(target, out var ma) ? SbExSlot(ma) : -1;
                    if (action is 31625u or 31626u)
                    {
                        ++ndw.NumNearJumpsDone;
                        if (mSlot is >= 0 and < 64) { ndw.CompletedJumps |= 1UL << mSlot; ndw.NearWorld = ma; }
                    }
                    else
                    {
                        ++ndw.NumDistantJumpsDone;
                        if (mSlot is >= 0 and < 64) { ndw.CompletedJumps |= 1UL << mSlot; ndw.DistantWorld = ma; }
                    }
                }
                break;
            case 31602u when SbUltHas("P5SigmaHyperPulse"):
                ++TopSigmaHyperPulseCasts;
                topSigmaHyperBaits.Clear();
                break;
            case 31604u:
                if (SbUltHas("P5SigmaWaveCannon")) { ++TopSigmaWaveCannonCasts; topSigmaWaveBaits.Clear(); }
                if (SbUltHas("P5Sigma")) topSigmaWaveDone = true;
                break;
            case 31492u or 31493u or 31494u when SbUltHas("P5SigmaTowers"):
                ++TopSigmaTowerCasts;
                topSigmaTowers.Clear();
                break;
            case 31631u or 31632u when SbUltHas("P5SigmaRearLasers"):
                ++TopSigmaRearLaserCasts;
                --topSigmaLaserLeft;
                topSigmaLaserCurDir += topSigmaLaserRot;
                topSigmaLaserNextAct = Now.AddSeconds(0.6d);
                topSigmaLaserBaseTime = topSigmaLaserNextAct > Now ? topSigmaLaserNextAct : Now;
                break;
            case 31531u or 31532u or 31533u or 31530u when SbUltHas("P5SigmaDoubleAOEs"):
                ++TopSigmaDoubleCasts;
                break;
            case 31609u when SbUltHas("P5OmegaDiffuseWaveCannon"):
                topOmegaDiffuseAoes.RemoveAll(a => MathF.Abs(SbExNormalizeAngle(a.Rotation - caster.Actor.Rotation)) <= 0.1f);
                break;
            case 32373u when SbUltHas("P5OmegaBlaster"):
                ++TopOmegaBlasterCasts;
                topOmegaBlasterBaits.Clear();
                break;
            case 32223u when SbUltHas("P6FlashGale"):
                ++TopFlashGaleCasts;
                break;
            case 31651u or 31652u when SbUltHas("P6CosmoArrow"):
                var stepDist = action == 31651u ? 7.5f : 5f;
                ++TopCosmoArrowCasts;
                foreach (var l in topCosmoArrowLines)
                {
                    if (!SbExInCircle(l.Next, caster.Actor.Position, 1f)
                        || MathF.Abs(SbExNormalizeAngle(l.Direction - caster.Actor.Rotation)) > 0.1f
                        || (l.NextExplosion - Now).TotalSeconds > 1d)
                        continue;
                    l.Shape = EndwalkerUltimateCatalog.TopCosmoArrowRestRect;
                    l.Next += l.Advance * stepDist;
                    l.NextExplosion = Now.AddSeconds(2d);
                    --l.ExplosionsLeft;
                }
                break;
            case 31655u or 31656u when SbUltHas("P6CosmoDive"):
                topCosmoDiveSource = null;
                topCosmoDiveSpreads.Clear();
                topCosmoDiveStacks.Clear();
                break;
            case 31661u or 31662u when SbUltHas("P6WaveCannonExaflare"):
                ++TopP6ExaflareCasts;
                var posEx = position ?? caster.Actor.Position;
                for (var i = 0; i < topP6Exaflares.Count; ++i)
                {
                    var line = topP6Exaflares[i];
                    if (SbExInCircle(line.Cast.Origin, posEx, 1f))
                    {
                        if (--line.Left <= 0) topP6Exaflares.RemoveAt(i);
                        else line.Cast = line.Cast with { Origin = posEx + line.Advance, Activation = Now.AddSeconds(line.Interval) };
                        ++topP6ExaflareVersion;
                        break;
                    }
                }
                break;
            case 31659u when SbUltHas("P6WaveCannonProteans"):
                ++TopP6ProteansCasts;
                if (targets is { Length: 1 })
                    topP6ProteanBaits.RemoveAll(b => b.Target.Actor.Id == targets[0]);
                else if (targets == null && target != 0)
                    topP6ProteanBaits.RemoveAll(b => b.Target.Actor.Id == target);
                break;
            case 31658u when SbUltHas("P6WaveCannonWildCharge"):
                ++TopP6WildChargeCasts;
                break;
            case 31666u when SbUltHas("P6CosmoMeteorPuddles"):
                ++TopCosmoMeteorPuddleCasts;
                break;
            case 32699u when SbUltHas("P6CosmoMeteorSpread"):
                ++TopCosmoMeteorSpreadCasts;
                break;
            case 31667u or 31668u when SbUltHas("P6CosmoMeteorFlares"):
                topCosmoMeteorFlareSpreads.Clear();
                topCosmoMeteorFlareStacks.Clear();
                break;
        }
    }

    // ---- Assignments / Math helpers ----
    private int TopProgramLoopNextTowers(int skip = 0)
    {
        var idx = TopProgramLoopTowersDone + skip * 2;
        return idx < 8 ? (idx >> 1) + 1 : 0;
    }

    private int TopProgramLoopNextTethers(int skip = 0)
    {
        var idx = TopProgramLoopTethersDone + skip * 2;
        return idx < 8 ? (idx >> 1) + (idx < 4 ? 3 : -1) : 0;
    }

    private int TopPantokratorNextSpread(int skip = 0)
    {
        var idx = TopPantokratorSpreadsDone + skip * 2;
        return idx < 8 ? (idx >> 1) + 1 : 0;
    }

    private int TopPantokratorNextStack(int skip = 0)
    {
        var idx = TopPantokratorStacksDone + skip * 2;
        return idx < 8 ? (idx >> 1) + (idx < 4 ? 3 : -1) : 0;
    }

    private int TopHwNextTowerOrder => TopHelloWorldCasts >> 2;
    private int TopHwRoleForNextTowers(int slot, int offset = 0)
    {
        var r = topHwInitialRoles[slot];
        return r < 0 ? -1 : ((r + TopHwNextTowerOrder + offset) & 3);
    }

    private bool TopHwPendingRot(int slot) => TopHwRoleForNextTowers(slot) switch
    {
        1 => (topHwDefamationRotDone & (1UL << slot)) == 0,
        3 => (topHwStackRotDone & (1UL << slot)) == 0,
        _ => false,
    };

    private int TopHwPartnerSlot(int slot)
    {
        var r = topHwInitialRoles[slot];
        if (r < 0) return -1;
        for (var i = 0; i < 64; ++i)
            if (i != slot && topHwInitialRoles[i] == r) return i;
        return -1;
    }

    private static Vector3 SbExOrthoL(Vector3 v) => new(v.Z, 0f, -v.X);
    private static Vector3 SbExOrthoR(Vector3 v) => new(-v.Z, 0f, v.X);

    private static float SbExNormalizeAngle(float rad)
    {
        rad %= 2f * MathF.PI;
        if (rad <= -MathF.PI) rad += 2f * MathF.PI;
        else if (rad > MathF.PI) rad -= 2f * MathF.PI;
        return rad;
    }

    private static Vector3 TopAngleToDir(float angleRad)
    {
        var (s, c) = MathF.SinCos(angleRad);
        return new(s, 0f, c);
    }

    private int TopDeltaArmIndex(Vector3 offset) => Vector3.Dot(topDeltaEyeDir, offset with { Y = 0f }) switch
    {
        > 19f => 0,
        < -19f => 3,
        > 0f => Vector3.Dot(SbExOrthoL(topDeltaEyeDir), offset with { Y = 0f }) > 0f ? 1 : 5,
        _ => Vector3.Dot(SbExOrthoL(topDeltaEyeDir), offset with { Y = 0f }) > 0f ? 2 : 4,
    };

    private Vector3 TopDeltaArmOffset(int index) => 20f * TopAngleToDir(SbExAngleFromDirection(topDeltaEyeDir.X, topDeltaEyeDir.Z) + index * (60f * MathF.PI / 180f));

    private Vector3 TopDeltaTransformRelNorth(float x, float z) => x * SbExOrthoR(topDeltaEyeDir) - z * topDeltaEyeDir;

    private Vector3 TopDeltaBaitOffset(int index)
        => 19f * TopAngleToDir(SbExAngleFromDirection(topDeltaEyeDir.X, topDeltaEyeDir.Z) + index * (60f * MathF.PI / 180f) - 0.15f * topDeltaArmRotations[index]);

    private void InitTopDeltaAssignments()
    {
        float SlotOffsetX(int slot) => SbExPartyMemberActor(slot) is { } a
            ? Vector3.Dot(SbExOrthoR(topDeltaEyeDir), (a.Actor.Position - EndwalkerUltimateCatalog.TOPCenter) with { Y = 0f }) : 0f;
        float PairOffsetX((int S1, int S2) pair) => MathF.Abs(SlotOffsetX(pair.S1) + SlotOffsetX(pair.S2));
        var outerLocal = topDeltaLocalTethers.OrderByDescending(PairOffsetX).FirstOrDefault();
        var outerRemote = topDeltaRemoteTethers.OrderByDescending(PairOffsetX).FirstOrDefault();

        foreach (var p in topDeltaPlayers)
        {
            if (p.PartnerSlot < 0) continue;
            var outer = p.IsLocal ? outerLocal : outerRemote;
            p.PairAssignment = p.PartnerSlot == outer.S1 || p.PartnerSlot == outer.S2 ? 2 : 1; // 2=Outer, 1=Inner
        }

        foreach (var (s1, s2) in topDeltaLocalTethers.Concat(topDeltaRemoteTethers))
        {
            if (SbExPartyMemberActor(s1) is { } p1 && SbExPartyMemberActor(s2) is { } p2)
            {
                var p12n = Vector3.Dot(topDeltaEyeDir, (p1.Actor.Position - p2.Actor.Position) with { Y = 0f }) > 0f;
                topDeltaPlayers[s1].SideAssignment = p12n ? 1 : 2;
                topDeltaPlayers[s2].SideAssignment = p12n ? 2 : 1;
            }
        }

        foreach (var p in topDeltaPlayers)
        {
            if (p.PairAssignment != 1) continue;
            var outer = p.IsLocal ? outerLocal : outerRemote;
            var nearOuter = topDeltaPlayers[outer.S1].SideAssignment == p.SideAssignment ? outer.S1 : outer.S2;
            if (p.RocketPunch?.Actor.Oid == topDeltaPlayers[nearOuter].RocketPunch?.Actor.Oid)
                p.SideAssignment = p.SideAssignment == 1 ? 2 : 1;
        }
    }

    private void InitTopSigmaSpreadPositions()
    {
        var northAngle = SbExAngleFromDirection(topSigmaWaveNorthDir.X, topSigmaWaveNorthDir.Z);
        var perPair = new int[4];
        for (var i = 0; i < 64; ++i)
            if (topSigmaWaveTargets[i] && topSigmaOrders[i] > 0 && topSigmaOrders[i] <= 4)
                perPair[topSigmaOrders[i] - 1] |= 1 << i;

        var nextSingle = 0;
        var nextDouble = 0;
        var deg45 = 45f * (MathF.PI / 180f);
        var deg90 = 90f * (MathF.PI / 180f);
        var deg135 = 135f * (MathF.PI / 180f);
        foreach (var mask in perPair)
        {
            if (System.Numerics.BitOperations.PopCount((uint)mask) == 2)
            {
                var s1 = System.Numerics.BitOperations.TrailingZeroCount((uint)mask);
                var s2 = 31 - System.Numerics.BitOperations.LeadingZeroCount((uint)mask);
                var p1 = SbExPartyMemberActor(s1)?.Actor.Position ?? default;
                var p2 = SbExPartyMemberActor(s2)?.Actor.Position ?? default;
                var dir = (p2 - p1) with { Y = 0f };
                if (Vector3.Dot(SbExOrthoL(topSigmaWaveNorthDir), dir) > 0f)
                    (s1, s2) = (s2, s1);
                if (nextSingle == 0)
                {
                    topSigmaSpreadAngles[s1] = northAngle;
                    topSigmaSpreadAngles[s2] = northAngle + MathF.PI;
                }
                else
                {
                    topSigmaSpreadAngles[s1] = northAngle + deg90;
                    topSigmaSpreadAngles[s2] = northAngle - deg90;
                }
                ++nextSingle;
            }
            else if (mask != 0)
            {
                var s1 = System.Numerics.BitOperations.TrailingZeroCount((uint)mask);
                var s2 = topSigmaPartners[s1];
                if (s2 >= 0)
                {
                    if (nextDouble == 0)
                    {
                        topSigmaSpreadAngles[s1] = northAngle - deg135;
                        topSigmaSpreadAngles[s2] = northAngle + deg45;
                    }
                    else
                    {
                        topSigmaSpreadAngles[s1] = northAngle + deg135;
                        topSigmaSpreadAngles[s2] = northAngle - deg45;
                    }
                }
                ++nextDouble;
            }
        }
        for (var i = 0; i < 64; ++i)
            topSigmaSpreadAngles[i] = SbExNormalizeAngle(topSigmaSpreadAngles[i]);
    }

    private void InitTopSigmaTowerAssignments()
    {
        Vector3 relNorth = default;
        foreach (var t in topSigmaTowers)
            relNorth -= (t.Position - EndwalkerUltimateCatalog.TOPCenter) with { Y = 0f };
        var relLeft = SbExOrthoL(relNorth);

        var deg = MathF.PI / 180f;
        for (var ti = 0; ti < topSigmaTowers.Count; ++ti)
        {
            var t = topSigmaTowers[ti];
            var off = (t.Position - EndwalkerUltimateCatalog.TOPCenter) with { Y = 0f };
            var left = Vector3.Dot(relLeft, off) > 0f;
            float[] allowedAngles;
            if (topSigmaTowers.Count == 5)
            {
                if (t.MinSoakers == 1) allowedAngles = [(left ? 180f : -90f) * deg];
                else if (Vector3.Dot(relNorth, off) > 0f) allowedAngles = [135f * deg, 45f * deg];
                else if (left) allowedAngles = [90f * deg, -45f * deg];
                else allowedAngles = [0f, -135f * deg];
            }
            else
            {
                if (t.MinSoakers == 2) allowedAngles = [(left ? 180f : -90f) * deg, (left ? -45f : -135f) * deg];
                else if (Vector3.Dot(relNorth, off) > 0f) allowedAngles = [(left ? 135f : 45f) * deg];
                else allowedAngles = [(left ? 90f : 0f) * deg];
            }

            ulong forbidden = 0;
            for (var i = 0; i < 64; ++i)
            {
                var found = false;
                var sp = topSigmaSpreadAngles[i];
                for (var j = 0; j < allowedAngles.Length; ++j)
                    if (MathF.Abs(SbExNormalizeAngle(allowedAngles[j] - sp)) <= 0.1f) { found = true; break; }
                if (!found) forbidden |= 1UL << i;
            }
            topSigmaTowers[ti] = t with { ForbiddenMask = forbidden };
        }
    }

    // ---- Outputs: Visible / Foreground / Lines / Movements / Priorities / Hints / Navigation / Damage / Actors / Gaze ----
    private IEnumerable<BozjaAoe> TopVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P1FlameThrower":
                for (var i = 0; i < topFlameThrowerAoes.Count; ++i)
                {
                    var c = topFlameThrowerAoes[i];
                    var risky = i < 2;
                    yield return new(c, Danger: risky && topFlameThrowerAoes.Count > 2, Risky: risky);
                }
                break;
            case "P1DiffuseWaveCannonKyrios":
                foreach (var a in EwExBaitVisible(viewer, rule, topP1DiffuseBaits, false)) yield return a;
                break;
            case "P1WaveCannonKyrios":
                foreach (var a in EwExBaitVisible(viewer, rule, topP1WaveCannonBaits, false)) yield return a;
                break;
            case "SolarRayM":
                foreach (var a in EwExBaitVisible(viewer, rule, topSolarRayMBaits, true)) yield return a;
                break;
            case "SolarRayF":
                foreach (var a in EwExBaitVisible(viewer, rule, topSolarRayFBaits, true)) yield return a;
                break;
            case "P2PartySynergyDoubleAOEs":
                foreach (var c in topSynergyDoubleAoes) yield return new(c, false);
                break;
            case "P2PartySynergyOpticalLaser" when topOpticalLaserAct != default && topOpticalLaserSource != null:
                yield return new(EwExMakeCast(rule, topOpticalLaserSource, EndwalkerUltimateCatalog.TopOpticalLaserRect,
                    SbExQuantized(topOpticalLaserSource.Actor.Position), topOpticalLaserSource.Actor.Rotation, topOpticalLaserAct), false);
                break;
            case "P2PartySynergyEfficientBladework" when topBladeworkAct != default:
                foreach (var src in topBladeworkSources)
                    yield return new(EwExMakeCast(rule, src, EndwalkerUltimateCatalog.TopCircle10, SbExQuantized(src.Actor.Position), 0f, topBladeworkAct), false);
                break;
            case "P2OptimizedBladedance":
                foreach (var a in EwExBaitVisible(viewer, rule, topBladedanceBaits, false)) yield return a;
                break;
            case "P3WaveRepeater":
                foreach (var seq in topWaveRepeaterSeqs)
                    if (seq.NextOrder < 4)
                        yield return new(EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.TopWaveRepeaterShapes[seq.NextOrder], seq.Origin, 0f, seq.NextActivation),
                            Danger: false, Risky: true);
                break;
            case "P3ColossalBlow":
                for (var i = 0; i < Math.Min(3, topColossalAoes.Count); ++i)
                    yield return new(topColossalAoes[i], false);
                break;
            case "P3IntermissionVoidzone":
                foreach (var z in Actors.Values)
                    if (!z.Destroyed && z.Actor.Oid == 0x1EB821u && z.Actor.EventState != 7)
                        yield return new(EwExMakeCast(rule, z, EndwalkerUltimateCatalog.TopCircle6, z.Actor.Position, 0f, default), false);
                break;
            case "P3HelloWorld" when viewer != null:
                foreach (var (t, _) in topHwTowers)
                    yield return new(EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.TopCircle6, t.Position, 0f, t.Activation), false, Risky: false);
                break;
            case "P3OversampledWaveCannon" when topP3MonitorBoss != null && viewer != null:
                foreach (var aoe in TopP3MonitorAoes(viewer))
                    if (!aoe.Source)
                        yield return new(EwExMakeCast(rule, aoe.Actor, EndwalkerUltimateCatalog.TopMonitorCone, aoe.Actor.Actor.Position, aoe.Rot, topP3MonitorResolve),
                            false, Risky: false, SafeColor: aoe.Safe);
                break;
            case "P4WaveCannonProtean":
                foreach (var a in EwExBaitVisible(viewer, rule, topP4ProteanBaits, false)) yield return a;
                break;
            case "P5SolarRay":
                foreach (var a in EwExBaitVisible(viewer, rule, topP5SolarRayBaits, true)) yield return a;
                break;
            case "P5DeltaOpticalLaser" when TopDeltaOpticalSource != null:
                yield return new(EwExMakeCast(rule, TopDeltaOpticalSource, EndwalkerUltimateCatalog.TopOpticalLaserRect,
                    TopDeltaOpticalSource.Actor.Position, TopDeltaOpticalSource.Actor.Rotation, topDeltaOpticalAct), false);
                break;
            case "P5DeltaHyperPulse":
                if (topDeltaHyperPulseAoes.Count != 0)
                {
                    foreach (var c in topDeltaHyperPulseAoes) yield return new(c, false);
                }
                else if (SbUltHas("P5Delta"))
                {
                    for (var i = 0; i < 6; ++i)
                    {
                        var armPos = SbExQuantized(EndwalkerUltimateCatalog.TOPCenter + TopDeltaArmOffset(i));
                        var closest = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, armPos)).FirstOrDefault().Actor;
                        if (ReferenceEquals(closest, viewer) && viewer != null)
                        {
                            var baseAng = SbExAngleFromDirection(viewer.Actor.Position.X - armPos.X, viewer.Actor.Position.Z - armPos.Z);
                            for (var j = 0; j < 6; ++j)
                                yield return new(EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.TopDeltaHyperPulseRect, armPos, baseAng + j * topDeltaArmRotations[i], default), false, Risky: false);
                        }
                    }
                }
                break;
            case "P5DeltaOversampledWaveCannon" when viewer != null:
                var dMonSlot = SbExSlot(viewer);
                if (topDeltaMonitorBoss != null)
                    yield return new(EwExMakeCast(rule, topDeltaMonitorBoss, EndwalkerUltimateCatalog.TopDeltaMonitorRect,
                        topDeltaMonitorBoss.Actor.Position, topDeltaMonitorBoss.Actor.Rotation + topDeltaMonitorBossAngle, default),
                        false, Risky: false, SafeColor: dMonSlot >= 0 && (topDeltaMonitorBossIntended & (1UL << dMonSlot)) != 0);
                if (topDeltaMonitorPlayer != null)
                    yield return new(EwExMakeCast(rule, topDeltaMonitorPlayer, EndwalkerUltimateCatalog.TopDeltaMonitorRect,
                        topDeltaMonitorPlayer.Actor.Position, topDeltaMonitorPlayer.Actor.Rotation + topDeltaMonitorPlayerAngle, default),
                        false, Risky: false, SafeColor: dMonSlot >= 0 && (topDeltaMonitorPlayerIntended & (1UL << dMonSlot)) != 0);
                break;
            case "P5DeltaSwivelCannon" when topDeltaSwivelAoe != null:
                yield return new(topDeltaSwivelAoe, false);
                break;
            case "P5SigmaWaveCannon":
                foreach (var a in EwExBaitVisible(viewer, rule, topSigmaWaveBaits, false)) yield return a;
                break;
            case "P5SigmaHyperPulse":
                foreach (var a in EwExBaitVisible(viewer, rule, topSigmaHyperBaits, false)) yield return a;
                break;
            case "P5SigmaTowers" when viewer != null:
                foreach (var a in DtSavTowerVisible(viewer, rule, topSigmaTowers)) yield return a;
                break;
            case "P5SigmaRearLasers" when topSigmaLaserLeft > 0:
                var numLasers = Math.Min(topSigmaLaserLeft, 9);
                var laserTime = topSigmaLaserBaseTime;
                var laserRot = topSigmaLaserCurDir;
                for (var i = 1; i < numLasers; ++i)
                {
                    laserRot += topSigmaLaserRot;
                    laserTime = laserTime.AddSeconds(0.6d);
                    yield return new(EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.TopRearLaserRect,
                        topSigmaLaserOrigin, laserRot, laserTime),
                        Danger: false, Risky: true);
                }
                yield return new(EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.TopRearLaserRect,
                    topSigmaLaserOrigin, topSigmaLaserCurDir, topSigmaLaserNextAct),
                    Danger: topSigmaLaserLeft > 1, Risky: true);
                break;
            case "P5SigmaDoubleAOEs" when topSigmaDoubleShow:
                foreach (var c in topSigmaDoubleAoes) yield return new(c, false);
                break;
            case "P5OmegaDoubleAOEs" when topOmegaDoubleAoes.Count != 0:
                var mid = topOmegaDoubleAoes[0].Activation.AddSeconds(2d);
                if (TopOmegaDoubleCasts == 0)
                {
                    foreach (var c in topOmegaDoubleAoes)
                        if (c.Activation <= mid) yield return new(c, false);
                }
                else
                {
                    foreach (var c in topOmegaDoubleAoes)
                        if (c.Activation > mid) yield return new(c, false);
                }
                break;
            case "P5OmegaDiffuseWaveCannon":
                for (var i = 0; i < Math.Min(2, topOmegaDiffuseAoes.Count); ++i)
                    yield return new(topOmegaDiffuseAoes[i], false);
                break;
            case "P5OmegaOversampledWaveCannon" when topOmegaMonitorBoss != null:
                yield return new(EwExMakeCast(rule, topOmegaMonitorBoss, EndwalkerUltimateCatalog.TopDeltaMonitorRect,
                    topOmegaMonitorBoss.Actor.Position, topOmegaMonitorBoss.Actor.Rotation + topOmegaMonitorBossAngle, default), false, Risky: false);
                break;
            case "P5OmegaBlaster":
                foreach (var a in EwExBaitVisible(viewer, rule, topOmegaBlasterBaits, true)) yield return a;
                break;
            case "P6FlashGale":
                foreach (var a in EwExBaitVisible(viewer, rule, topFlashGaleBaits, true)) yield return a;
                break;
            case "P6CosmoArrow":
                foreach (var l in topCosmoArrowLines)
                    if (l.Shape != null && l.ExplosionsLeft > 0)
                        yield return new(EwExMakeCast(rule, Primary!, l.Shape, l.Next, l.Direction, l.NextExplosion), false);
                break;
            case "P6WaveCannonExaflare":
                if (topP6Exaflares.Count != topP6ExaflareLastCount || topP6ExaflareVersion != topP6ExaflareLastVersion)
                {
                    topP6ExaflareCache.Clear();
                    BozjaExaflarePublication.Publish(topP6Exaflares, Now, topP6ExaflareCache, ref serial);
                    topP6ExaflareLastCount = topP6Exaflares.Count;
                    topP6ExaflareLastVersion = topP6ExaflareVersion;
                }
                foreach (var aoe in topP6ExaflareCache) yield return aoe;
                break;
            case "P6WaveCannonProteans":
                foreach (var a in EwExBaitVisible(viewer, rule, topP6ProteanBaits, false)) yield return a;
                break;
            case "P6WaveCannonWildCharge" when topP6WildChargeSource != null:
                foreach (var a in EwExWildChargeVisible(viewer, rule, topP6WildChargeSource, topP6WildChargeRoles, 4f, 100f)) yield return a;
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> TopForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P1ProgramLoop":
                foreach (var t in topProgramLoopTowers.Skip(TopProgramLoopTowersDone).Take(2))
                    yield return (EwExMakeCast(rule, t, EndwalkerUltimateCatalog.TopCircle3, t.Actor.Position, 0f, default),
                        slot >= 0 && topAssignOrder[slot] == TopProgramLoopNextTowers(), false);
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && (topProgramLoopTethers & (1UL << s)) != 0)
                        yield return (EwExMakeCast(rule, p, EndwalkerUltimateCatalog.TopCircle15, p.Actor.Position, 0f, default), ReferenceEquals(p, viewer), false);
                break;
            case "P1Pantokrator":
                var spOrd = TopPantokratorNextSpread();
                var stOrd = TopPantokratorNextStack();
                foreach (var (s, p) in SbExLivingParty(true))
                {
                    if (s is < 0 or >= 64) continue;
                    var ord = topAssignOrder[s];
                    if (ord == spOrd)
                        yield return (EwExMakeCast(rule, p, EndwalkerUltimateCatalog.TopCircle5, p.Actor.Position, 0f, default), s == slot, false);
                    else if (ord == stOrd && TopBossP1() is { } p1)
                    {
                        var ang = SbExAngleFromDirection(p.Actor.Position.X - p1.Actor.Position.X, p.Actor.Position.Z - p1.Actor.Position.Z);
                        yield return (EwExMakeCast(rule, p1, EndwalkerUltimateCatalog.TopWaveCannon50x6Rect, p1.Actor.Position, ang, default), s == slot, false);
                    }
                }
                break;
            case "P1DiffuseWaveCannonKyrios":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, topP1DiffuseBaits, false)) yield return (c, safe, false);
                break;
            case "P1WaveCannonKyrios":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, topP1WaveCannonBaits, false)) yield return (c, safe, false);
                break;
            case "SolarRayM":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, topSolarRayMBaits, true)) yield return (c, safe, false);
                break;
            case "SolarRayF":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, topSolarRayFBaits, true)) yield return (c, safe, false);
                break;
            case "P2PartySynergyOptimizedFire":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], topSynergyFireSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P2PartySynergySpotlight":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, topSpotlightStacks, [], includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P2OptimizedBladedance":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, topBladedanceBaits, false)) yield return (c, safe, false);
                break;
            case "P2BeyondDefense":
                if (topBeyondSource != null)
                    yield return (EwExMakeCast(rule, topBeyondSource, EndwalkerUltimateCatalog.TopCircle5, topBeyondSource.Actor.Position, 0f, default), false, true);
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, topBeyondStacks, topBeyondSpreads)) yield return (c, safe, false);
                break;
            case "P3SniperCannon":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, topSniperStacks, topSniperSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P3HelloWorld" when slot is >= 0 and < 64:
                foreach (var (t, _) in topHwTowers)
                    if ((t.ForbiddenMask & (1UL << slot)) == 0)
                        yield return (EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.TopCircle6, t.Position, 0f, t.Activation), true, false);
                if (topHwTowers.Count == 4)
                {
                    var pcRole = TopHwRoleForNextTowers(slot);
                    foreach (var (s, p) in SbExLivingParty(true))
                    {
                        if (s is < 0 or >= 64) continue;
                        var r = TopHwRoleForNextTowers(s);
                        if (r == 0)
                            yield return (EwExMakeCast(rule, p, EndwalkerUltimateCatalog.TopCircle20, p.Actor.Position, 0f, default), pcRole == (TopHelloWorldCasts < 12 ? 3 : -1), false);
                        else if (r == 2)
                            yield return (EwExMakeCast(rule, p, EndwalkerUltimateCatalog.TopCircle5, p.Actor.Position, 0f, default), pcRole == 1, false);
                    }
                    Vector3 defMid = default;
                    for (var ti = 0; ti < topHwTowers.Count; ++ti)
                        if (topHwTowers[ti].IsDefamation)
                            defMid += (topHwTowers[ti].Tower.Position - EndwalkerUltimateCatalog.TOPCenter) with { Y = 0f };
                    var defDir = SbExAngleFromDirection(defMid.X, defMid.Z);
                    var deg = MathF.PI / 180f;
                    var (hwR, hwOff1, hwOff2) = pcRole switch
                    {
                        0 => (15.5f, -45f * deg, 45f * deg),
                        1 => (-12.5f, -12f * deg, 12f * deg),
                        2 => (-12.5f, -25f * deg, 25f * deg),
                        3 when TopHelloWorldCasts < 12 => (15.5f, -75f * deg, 75f * deg),
                        3 => (-12.5f, -12f * deg, 12f * deg),
                        _ => (0f, 0f, 0f),
                    };
                    if (hwR != 0f)
                    {
                        yield return (EwExMakeCast(rule, Primary!, new CircleTemplate(1f), EndwalkerUltimateCatalog.TOPCenter + hwR * TopAngleToDir(defDir + hwOff1), 0f, default), true, false);
                        yield return (EwExMakeCast(rule, Primary!, new CircleTemplate(1f), EndwalkerUltimateCatalog.TOPCenter + hwR * TopAngleToDir(defDir + hwOff2), 0f, default), true, false);
                    }
                }
                else if (TopHelloWorldRotExplodes < TopHelloWorldCasts)
                {
                    foreach (var (s, p) in SbExLivingParty(true))
                        if (s is >= 0 and < 64 && TopHwPendingRot(s))
                            yield return (EwExMakeCast(rule, p, EndwalkerUltimateCatalog.TopCircle5, p.Actor.Position, 0f, default), false, false);
                }
                break;
            case "P3OversampledWaveCannon" when viewer != null:
                foreach (var aoe in TopP3MonitorAoes(viewer))
                    if (aoe.Source)
                        yield return (EwExMakeCast(rule, aoe.Actor, EndwalkerUltimateCatalog.TopMonitorCone, aoe.Actor.Actor.Position, aoe.Rot, topP3MonitorResolve), false, false);
                break;
            case "P3OversampledWaveCannonSpread":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], topP3MonitorSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P4WaveCannonProtean":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, topP4ProteanBaits, false)) yield return (c, safe, false);
                break;
            case "P4WaveCannonStack" when topP4StackImminent:
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && (topP4StackTargets & (1UL << s)) != 0)
                        yield return (EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.TopP4Rect100x6, EndwalkerUltimateCatalog.TOPCenter,
                            SbExAngleFromDirection(p.Actor.Position.X - EndwalkerUltimateCatalog.TOPCenter.X, p.Actor.Position.Z - EndwalkerUltimateCatalog.TOPCenter.Z), default), true, false);
                break;
            case "P5SolarRay":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, topP5SolarRayBaits, true)) yield return (c, safe, false);
                break;
            case "P5Delta" when slot is >= 0 and < 64:
                var dpDelta = topDeltaPlayers[slot];
                if (dpDelta.PartnerSlot < 0 || topDeltaEyeDir == default) break;
                IEnumerable<Vector3> SafeOffsets()
                {
                    if (TopDeltaPunchesSpawned < 8)
                    {
                        if (dpDelta.IsLocal)
                        {
                            yield return TopDeltaTransformRelNorth(9f, -11f);
                            yield return TopDeltaTransformRelNorth(9f, +11f);
                            yield return TopDeltaTransformRelNorth(13f, -11f);
                            yield return TopDeltaTransformRelNorth(13f, +11f);
                        }
                        else
                        {
                            yield return TopDeltaTransformRelNorth(-9f, -8f);
                            yield return TopDeltaTransformRelNorth(-9f, +8f);
                            yield return TopDeltaTransformRelNorth(-13f, -4f);
                            yield return TopDeltaTransformRelNorth(-13f, +4f);
                        }
                        yield break;
                    }
                    if (dpDelta.SideAssignment == 0 || dpDelta.PairAssignment == 0) yield break;
                    var dirZ = dpDelta.SideAssignment == 1 ? -1 : 1;
                    if (!topDeltaExplosionsBaited)
                    {
                        if (dpDelta.IsLocal) yield return TopDeltaTransformRelNorth(11f, 11f * dirZ);
                        else yield return TopDeltaTransformRelNorth(-13f, (dpDelta.PairAssignment == 1 && TopDeltaTethersBroken == 0 ? 8f : 4f) * dirZ);
                        yield break;
                    }
                    if (topDeltaBeyondTarget == null)
                    {
                        if (dpDelta.IsLocal)
                            yield return dpDelta.PairAssignment == 1 ? TopDeltaBaitOffset(dirZ > 0 ? 3 : 0) : TopDeltaBaitOffset(dirZ > 0 ? 4 : 5);
                        else
                            yield return dpDelta.PairAssignment == 1 ? TopDeltaTransformRelNorth(0f, 5f * dirZ) : TopDeltaBaitOffset(dirZ > 0 ? 2 : 1);
                        yield break;
                    }
                    if (topDeltaSwivelSafeDir == default)
                    {
                        if (dpDelta.IsLocal)
                        {
                            var dirX = dpDelta.PairAssignment == 1 ? -1 : 1;
                            yield return TopDeltaTransformRelNorth(7f * dirX, 13f * dirZ);
                        }
                        else if (!ReferenceEquals(viewer, topDeltaBeyondTarget))
                        {
                            yield return (ReferenceEquals(viewer, topDeltaMonitorTarget) ? 5f : 2.5f) * topDeltaMonitorSafeDir;
                        }
                        else
                        {
                            var stackPos = (ReferenceEquals(viewer, topDeltaMonitorTarget) ? 5f : 2.5f) * topDeltaMonitorSafeDir;
                            var horiz = TopDeltaTransformRelNorth(15f, 0f);
                            yield return stackPos + horiz;
                            yield return stackPos - horiz;
                        }
                        yield break;
                    }
                    var relNorthSafe = Vector3.Dot(topDeltaSwivelSafeDir, topDeltaEyeDir) > 0f;
                    var safeDirZ = relNorthSafe ? -1 : 1;
                    if (dpDelta.IsLocal)
                    {
                        var startingFromSafe = (dpDelta.SideAssignment == 1) == relNorthSafe;
                        if (dpDelta.PairAssignment == 1) yield return TopDeltaTransformRelNorth(-10f, (startingFromSafe ? 12f : 6f) * safeDirZ);
                        else if (startingFromSafe) yield return TopDeltaTransformRelNorth(15f, 11f * safeDirZ);
                        else yield return TopDeltaTransformRelNorth(-18f, 2f * safeDirZ);
                    }
                    else if (ReferenceEquals(viewer, topDeltaDistantWorld))
                        yield return TopDeltaTransformRelNorth(0f, 19f * safeDirZ);
                    else if (ReferenceEquals(viewer, topDeltaNearWorld))
                        yield return TopDeltaTransformRelNorth(0f, 6f * safeDirZ);
                    else
                        yield return TopDeltaTransformRelNorth(9f, 15f * safeDirZ);
                }
                foreach (var off in SafeOffsets())
                    yield return (EwExMakeCast(rule, Primary!, new CircleTemplate(1f), EndwalkerUltimateCatalog.TOPCenter + off, 0f, default), true, false);
                break;
            case "P5DeltaExplosion" when Casts.All(c => c.Rule != rule) && slot is >= 0 and < 64:
                var dp = topDeltaPlayers[slot];
                var dPartner = SbExLivingParty(true).FirstOrDefault(x => x.Slot != dp.PartnerSlot && topDeltaPlayers[x.Slot].IsLocal == dp.IsLocal
                    && topDeltaPlayers[x.Slot].RocketPunch?.Actor.Oid != dp.RocketPunch?.Actor.Oid).Actor;
                if (dPartner != null)
                    yield return (EwExMakeCast(rule, dPartner, EndwalkerUltimateCatalog.TopCircle3, dPartner.Actor.Position, 0f, default), true, false);
                break;
            case "P5DeltaOversampledWaveCannon":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], topDeltaMonitorSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P5NearDistantWorld":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], topDeltaNdw.ComputedSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P5Sigma" when slot is >= 0 and < 64 && topSigmaWaveNorthDir != default:
                if (topSigmaNumWaveTargets < 6)
                {
                    var dirS = Vector3.Normalize(topSigmaWaveNorthDir with { Y = 0f });
                    var offS = (20f - 2.5f * topSigmaOrders[slot]) * dirS;
                    yield return (EwExMakeCast(rule, Primary!, new CircleTemplate(1f), EndwalkerUltimateCatalog.TOPCenter + offS + 2f * SbExOrthoL(dirS), 0f, default), true, false);
                    yield return (EwExMakeCast(rule, Primary!, new CircleTemplate(1f), EndwalkerUltimateCatalog.TOPCenter + offS + 2f * SbExOrthoR(dirS), 0f, default), true, false);
                }
                else if (!topSigmaWaveDone)
                {
                    var spPos = EndwalkerUltimateCatalog.TOPCenter + (topSigmaGlitch == 1 ? 11f : 19f) * TopAngleToDir(topSigmaSpreadAngles[slot]);
                    yield return (EwExMakeCast(rule, Primary!, new CircleTemplate(1f), spPos, 0f, default), true, false);
                }
                break;
            case "P5SigmaWaveCannon":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, topSigmaWaveBaits, false)) yield return (c, safe, false);
                break;
            case "P5SigmaHyperPulse":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, topSigmaHyperBaits, false)) yield return (c, safe, false);
                break;
            case "P5SigmaTowers":
                foreach (var (c, safe) in DtSavTowerOutlines(viewer, rule, topSigmaTowers)) yield return (c, safe, false);
                break;
            case "P5SigmaNearDistantWorld":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], topSigmaNdw.ComputedSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P5OmegaNearDistantWorld":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], topOmegaNdw.ComputedSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P5OmegaOversampledWaveCannon":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], topOmegaMonitorSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P5OmegaBlaster":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, topOmegaBlasterBaits, true)) yield return (c, safe, false);
                break;
            case "P6FlashGale":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, topFlashGaleBaits, true)) yield return (c, safe, false);
                break;
            case "P6CosmoDive":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, topCosmoDiveStacks, topCosmoDiveSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P6WaveCannonProteans":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, topP6ProteanBaits, false)) yield return (c, safe, false);
                break;
            case "P6CosmoMeteorSpread":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], topCosmoMeteorSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P6CosmoMeteorFlares":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, topCosmoMeteorFlareStacks, topCosmoMeteorFlareSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool NoColor)> TopForegroundLines(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var viewerId = Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? SourcePlayerId;
        var viewer = Actors.GetValueOrDefault(viewerId);
        var vSlot = viewer != null ? SbExSlot(viewer) : -1;
        switch (rule.Component)
        {
            case "P1ProgramLoop":
                foreach (var (s, t) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && (topProgramLoopTethers & (1UL << s)) != 0 && TopBossP1() is { } p1)
                        yield return (t.Actor.Position, p1.Actor.Position, topAssignOrder[s] == TopProgramLoopNextTethers(), topAssignOrder[s] != TopProgramLoopNextTethers());
                break;
            case "P2PartySynergy" when viewer != null && vSlot is >= 0 and < 64:
                var psOrder = topAssignOrder[vSlot];
                var psGroup = topAssignGroup[vSlot];
                var partner = psOrder > 0 ? SbExLivingParty(true).FirstOrDefault(x => topAssignOrder[x.Slot] == psOrder && topAssignGroup[x.Slot] != psGroup).Actor : null;
                if (partner != null)
                {
                    var dSq = DistanceSquared(viewer.Actor.Position, partner.Actor.Position);
                    var (min, max) = topSynergyGlitch switch { 1 => (20f, 26f), 2 => (34f, 50f), _ => (0f, 50f) };
                    yield return (viewer.Actor.Position, partner.Actor.Position, !(dSq < min * min || dSq > max * max), false);
                }
                break;
            case "P2OptimizedBladedance":
                foreach (var b in topBladedanceBaits)
                    if (!b.Source.Actor.Dead) yield return (b.Source.Actor.Position, b.Target.Actor.Position, false, true);
                break;
            case "P3HelloWorld" when viewer != null && vSlot is >= 0 and < 64 && TopHelloWorldTetherBreaks < 16:
                var hwPartner = TopHwPartnerSlot(vSlot) is >= 0 and var ps2 ? SbExPartyMemberActor(ps2) : null;
                if (hwPartner != null && (viewer.ObservedTether.Target == hwPartner.Actor.Id || hwPartner.ObservedTether.Target == viewer.Actor.Id))
                    yield return (viewer.Actor.Position, hwPartner.Actor.Position, false, false);
                break;
            case "P5Delta" when viewer != null && vSlot is >= 0 and < 64:
                var dp = topDeltaPlayers[vSlot];
                var dPartner = dp.TetherBroken ? null : SbExPartyMemberActor(dp.PartnerSlot);
                if (dPartner != null) yield return (viewer.Actor.Position, dPartner.Actor.Position, false, true);
                break;
            case "P5Sigma" when viewer != null && vSlot is >= 0 and < 64:
                var sPartner = SbExPartyMemberActor(topSigmaPartners[vSlot]);
                if (sPartner != null)
                {
                    var dSq = DistanceSquared(viewer.Actor.Position, sPartner.Actor.Position);
                    var (min, max) = topSigmaGlitch switch { 1 => (20f, 26f), 2 => (34f, 50f), _ => (0f, 50f) };
                    yield return (viewer.Actor.Position, sPartner.Actor.Position, !(dSq < min * min || dSq > max * max), true);
                }
                break;
            case "P5SigmaHyperPulse":
                foreach (var b in topSigmaHyperBaits)
                    if (!b.Source.Actor.Dead) yield return (b.Source.Actor.Position, b.Target.Actor.Position, false, true);
                break;
            case "P5OmegaBlaster":
                foreach (var b in topOmegaBlasterBaits)
                    if (!b.Source.Actor.Dead) yield return (b.Source.Actor.Position, b.Target.Actor.Position, false, true);
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> TopMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        if (rule.Component == "P2PartySynergyDischarger")
        {
            var to = UwuKbPoint(viewer.Actor.Position, EndwalkerUltimateCatalog.TOPCenter, 13f);
            if (to != viewer.Actor.Position) yield return (viewer.Actor.Position, to, false);
        }
        else if (rule.Component == "P4WaveCannonStack")
        {
            var slot = SbExSlot(viewer);
            var group = slot is >= 0 and < 64 ? topAssignGroup[slot] : -1;
            if (group >= 0)
            {
                var safeDir = topP4StackImminent ? (((group & 1) == 0 ? -22.5f : 22.5f) * (MathF.PI / 180f))
                    : ((((group & 1) != 0 ? 1f : -1f) * (112.5f - 22.5f * (group >> 1))) * (MathF.PI / 180f));
                yield return (viewer.Actor.Position, EndwalkerUltimateCatalog.TOPCenter + 12f * TopAngleToDir(safeDir), true);
            }
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool ObjectColor, bool ImportantCyan)> TopImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P1ProgramLoop" when slot is >= 0 and < 64:
                foreach (var (s, p) in SbExLivingParty(true))
                {
                    if (s is < 0 or >= 64 || ReferenceEquals(p, viewer)) continue;
                    var pOrd = topAssignOrder[s];
                    if (pOrd == ((topAssignOrder[slot] & 3) + 1)) yield return (p, false, false, true);
                    else if (pOrd != 0 && pOrd == topAssignOrder[slot]) yield return (p, true, false, false);
                }
                break;
            case "P1Pantokrator" or "P2PartySynergy" when slot is >= 0 and < 64:
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && !ReferenceEquals(p, viewer) && topAssignOrder[s] != 0 && topAssignOrder[s] == topAssignOrder[slot])
                        yield return (p, true, false, false);
                break;
            case "P1DiffuseWaveCannonKyrios":
            case "P1WaveCannonKyrios":
            case "SolarRayM":
            case "SolarRayF":
            case "P2OptimizedBladedance":
            case "P4WaveCannonProtean":
            case "P5SolarRay":
            case "P5SigmaWaveCannon":
            case "P5SigmaHyperPulse":
            case "P5OmegaBlaster":
            case "P6FlashGale":
            case "P6WaveCannonProteans":
                var baits = rule.Component switch
                {
                    "P1DiffuseWaveCannonKyrios" => topP1DiffuseBaits,
                    "P1WaveCannonKyrios" => topP1WaveCannonBaits,
                    "SolarRayM" => topSolarRayMBaits,
                    "SolarRayF" => topSolarRayFBaits,
                    "P2OptimizedBladedance" => topBladedanceBaits,
                    "P4WaveCannonProtean" => topP4ProteanBaits,
                    "P5SolarRay" => topP5SolarRayBaits,
                    "P5SigmaWaveCannon" => topSigmaWaveBaits,
                    "P5SigmaHyperPulse" => topSigmaHyperBaits,
                    "P5OmegaBlaster" => topOmegaBlasterBaits,
                    "P6FlashGale" => topFlashGaleBaits,
                    _ => topP6ProteanBaits,
                };
                foreach (var b in baits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer))
                        yield return (b.Target, true, false, false);
                break;
            case "P2PartySynergyOptimizedFire":
                foreach (var s in topSynergyFireSpreads) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P2PartySynergySpotlight":
                foreach (var s in topSpotlightStacks) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, false, false, true);
                break;
            case "P2BeyondDefense":
                foreach (var s in topBeyondStacks) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, false, false, true);
                foreach (var s in topBeyondSpreads) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P3SniperCannon":
                foreach (var s in topSniperStacks) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, false, false, true);
                foreach (var s in topSniperSpreads) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P3HelloWorld" when slot is >= 0 and < 64 && topHwInitialRoles[slot] >= 0:
                foreach (var (s, p) in SbExLivingParty(true))
                {
                    if (s is < 0 or >= 64 || ReferenceEquals(p, viewer)) continue;
                    if (topHwInitialRoles[s] == topHwInitialRoles[slot]) yield return (p, false, false, true);
                    else
                    {
                        var avoid = (TopHwRoleForNextTowers(topHwInitialRoles[slot]), TopHwRoleForNextTowers(topHwInitialRoles[s])) switch
                        {
                            (0, _) => (topHwDefamationRotDone & (1UL << s)) == 0,
                            (2, _) => (topHwStackRotDone & (1UL << s)) == 0,
                            (_, 0) => (topHwDefamationRotDone & (1UL << slot)) == 0,
                            (_, 2) => (topHwStackRotDone & (1UL << slot)) == 0,
                            _ => false,
                        };
                        if (avoid) yield return (p, true, false, false);
                    }
                }
                break;
            case "P3OversampledWaveCannonSpread":
                foreach (var s in topP3MonitorSpreads) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P5Delta" when slot is >= 0 and < 64:
                var dp = topDeltaPlayers[slot];
                foreach (var (s, p) in SbExLivingParty(true))
                {
                    if (s is < 0 or >= 64 || ReferenceEquals(p, viewer)) continue;
                    var ps = topDeltaPlayers[s];
                    if (dp.PartnerSlot == s) yield return (p, false, false, true);
                    else if (!topDeltaExplosionsBaited && dp.SideAssignment != 0 && dp.IsLocal == ps.IsLocal && dp.SideAssignment == ps.SideAssignment)
                        yield return (p, true, false, false);
                }
                break;
            case "P5DeltaOversampledWaveCannon":
                foreach (var s in topDeltaMonitorSpreads) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P5NearDistantWorld":
                foreach (var s in topDeltaNdw.ComputedSpreads) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P5SigmaNearDistantWorld":
                foreach (var s in topSigmaNdw.ComputedSpreads) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P5OmegaNearDistantWorld":
                foreach (var s in topOmegaNdw.ComputedSpreads) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P5OmegaOversampledWaveCannon":
                foreach (var s in topOmegaMonitorSpreads) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P6CosmoDive":
                foreach (var s in topCosmoDiveStacks) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, false, false, true);
                foreach (var s in topCosmoDiveSpreads) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P6CosmoMeteorSpread":
                foreach (var s in topCosmoMeteorSpreads) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P6CosmoMeteorFlares":
                foreach (var s in topCosmoMeteorFlareStacks) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, false, false, true);
                foreach (var s in topCosmoMeteorFlareSpreads) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool IsDanger)> TopDrawActors()
    {
        if (TopBossP1() is { } p1) yield return (p1, false, true);
        if (topOmegaM is { Destroyed: false } om) yield return (om, false, true);
        if (topOmegaF is { Destroyed: false } of) yield return (of, false, true);
        if (topBossP3 is { Destroyed: false } p3) yield return (p3, false, true);
        if (topBossP5 is { Destroyed: false } p5) yield return (p5, false, true);
        if (topBossP6 is { Destroyed: false } p6) yield return (p6, false, true);

        if (SbUltHas("P2PartySynergyOpticalLaser") && topOpticalLaserSource is { Destroyed: false })
            yield return (topOpticalLaserSource, true, false);
        if (SbUltHas("P5SigmaHyperPulse"))
            foreach (var b in topSigmaHyperBaits)
                if (!b.Source.Destroyed) yield return (b.Source, true, false);
        if (SbUltHas("P6CosmoMeteorAddComet"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x3D6Fu) yield return (a, false, true);
        if (SbUltHas("P6CosmoMeteorAddMeteor"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x3D6Eu) yield return (a, false, true);
    }

    private IEnumerable<BozjaHint> TopHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P1ProgramLoop" when slot is >= 0 and < 64 && topAssignOrder[slot] != 0:
                var plOrd = topAssignOrder[slot];
                yield return new($"Order: {plOrd}, group: {topAssignGroup[slot]}", false);
                var soakingTower = topProgramLoopTowers.Skip(TopProgramLoopTowersDone).Take(2).Any(t => SbExInCircle(viewer.Actor.Position, t.Actor.Position, 3f));
                if (plOrd == TopProgramLoopNextTowers()) yield return new("Soak next tower", !soakingTower);
                else if (soakingTower) yield return new("GTFO from tower!", true);
                var hasTether = (topProgramLoopTethers & (1UL << slot)) != 0;
                if (plOrd != TopProgramLoopNextTethers())
                {
                    if (hasTether) yield return new("Pass the tether!", true);
                    if (SbExLivingParty(true).Any(x => !ReferenceEquals(x.Actor, viewer) && (topProgramLoopTethers & (1UL << x.Slot)) != 0 && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 15f)))
                        yield return new("GTFO from tether targets!", true);
                }
                else if (topProgramLoopTethers != 0)
                {
                    if (!hasTether) yield return new("Grab the tether!", true);
                    else if (SbExLivingParty(true).Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 15f)))
                        yield return new("GTFO from raid!", true);
                }
                break;
            case "P1Pantokrator" when slot is >= 0 and < 64 && topAssignOrder[slot] != 0:
                var pkOrd = topAssignOrder[slot];
                yield return new($"Order: {pkOrd}, group: {topAssignGroup[slot]}", false);
                var pkStackOrd = TopPantokratorNextStack();
                if (pkOrd == TopPantokratorNextSpread())
                {
                    yield return new("Spread!", SbExLivingParty(false).Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 5f)));
                }
                else if (pkOrd != pkStackOrd && TopBossP1() is { } p1)
                {
                    var stSlot = Array.FindIndex(Enumerable.Range(0, 64).ToArray(), i => topAssignOrder[i] == pkStackOrd && topAssignGroup[i] == topAssignGroup[slot]);
                    var stTgt = stSlot >= 0 ? SbExPartyMemberActor(stSlot) : null;
                    if (stTgt != null)
                    {
                        var ang = SbExAngleFromDirection(stTgt.Actor.Position.X - p1.Actor.Position.X, stTgt.Actor.Position.Z - p1.Actor.Position.Z);
                        var (sin, cos) = EwExDir(ang);
                        if (!SbExRectCheck(viewer.Actor.Position, p1.Actor.Position, sin, cos, 50f, 0f, 3f))
                            yield return new("Stack!", true);
                    }
                }
                break;
            case "P1DiffuseWaveCannonKyrios":
                foreach (var h in EwExBaitHints(viewer, topP1DiffuseBaits, false, TopNonTankMask())) yield return h;
                break;
            case "P1WaveCannonKyrios":
                foreach (var h in EwExBaitHints(viewer, topP1WaveCannonBaits, false, 0)) yield return h;
                break;
            case "P2Invincibility":
                if (topInvincibleActors.Any(a => a.Actor.Id == viewer.Actor.TargetId))
                    yield return new("Attacking invincible target!", true);
                break;
            case "P2PacketFilter" when slot is >= 0 and < 64:
                var forbidden = topPacketPlayerStates[slot] switch { 1 => topPacketOmegaF, 2 => topPacketOmegaM, _ => null };
                if (forbidden != null && forbidden.Any(a => a.Actor.Id == viewer.Actor.TargetId))
                    yield return new("Attacking invincible target!", true);
                break;
            case "P2OptimizedPassageOfArms":
                if (topPassageOmegaM != null && topPassageOmegaM.Actor.Id == viewer.Actor.TargetId)
                    yield return new("Attacking invincible target!", true);
                break;
            case "SolarRayM":
                foreach (var h in EwExBaitHints(viewer, topSolarRayMBaits, true, 0)) yield return h;
                break;
            case "SolarRayF":
                foreach (var h in EwExBaitHints(viewer, topSolarRayFBaits, true, 0)) yield return h;
                break;
            case "P2PartySynergy" when slot is >= 0 and < 64:
                if (topAssignOrder[slot] != 0)
                    yield return new($"Order: {topAssignOrder[slot]}, group: {topAssignGroup[slot]}", false);
                if (topSynergyDistanceHints)
                {
                    var psOrder = topAssignOrder[slot];
                    var psGroup = topAssignGroup[slot];
                    var partner = psOrder > 0 ? SbExLivingParty(true).FirstOrDefault(x => topAssignOrder[x.Slot] == psOrder && topAssignGroup[x.Slot] != psGroup).Actor : null;
                    if (partner != null)
                    {
                        var dSq = DistanceSquared(viewer.Actor.Position, partner.Actor.Position);
                        var (min, max) = topSynergyGlitch switch { 1 => (20f, 26f), 2 => (34f, 50f), _ => (0f, 50f) };
                        if (dSq < min * min) yield return new("Move away from partner!", true);
                        else if (dSq > max * max) yield return new("Move closer to partner!", true);
                    }
                }
                break;
            case "P2PartySynergyOptimizedFire":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], topSynergyFireSpreads)) yield return h;
                break;
            case "P2PartySynergyDischarger":
                var toDis = UwuKbPoint(viewer.Actor.Position, EndwalkerUltimateCatalog.TOPCenter, 13f);
                if (!Arena.Contains(toDis, 0)) yield return new("About to be knocked into danger!", true);
                break;
            case "P2PartySynergySpotlight":
                foreach (var h in EwExUniformStackSpreadHints(viewer, topSpotlightStacks, [])) yield return h;
                break;
            case "P2OptimizedBladedance":
                foreach (var h in EwExBaitHints(viewer, topBladedanceBaits, false, TopNonTankMask())) yield return h;
                break;
            case "P2BeyondDefense":
                foreach (var h in EwExUniformStackSpreadHints(viewer, topBeyondStacks, topBeyondSpreads)) yield return h;
                break;
            case "P3SniperCannon":
                foreach (var h in EwExUniformStackSpreadHints(viewer, topSniperStacks, topSniperSpreads)) yield return h;
                break;
            case "P3HelloWorld" when slot is >= 0 and < 64:
                if (topHwInitialRoles[slot] >= 0 && TopHelloWorldCasts < 16)
                {
                    var nr = TopHwRoleForNextTowers(slot) switch { 0 => "Defamation", 1 => "RemoteTether", 2 => "Stack", _ => "LocalTether" };
                    yield return new($"Next role: {nr}", false);
                }
                if (topHwTowers.Count == 4)
                {
                    var party = SbExLivingParty(false).ToArray();
                    switch (TopHwRoleForNextTowers(slot))
                    {
                        case 0:
                            if (party.Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 20f) && TopHwRoleForNextTowers(x.Slot) != 3))
                                yield return new("GTFO from others!", true);
                            break;
                        case 1:
                            if (party.Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 20f) && TopHwRoleForNextTowers(x.Slot) == 0))
                                yield return new("GTFO from defamation!", true);
                            if (party.Count(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 5f) && TopHwRoleForNextTowers(x.Slot) == 2) != 1)
                                yield return new("Stay near one stack!", true);
                            break;
                        case 2:
                            if (party.Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 20f) && TopHwRoleForNextTowers(x.Slot) == 0))
                                yield return new("GTFO from defamation!", true);
                            if (party.Count(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 5f) && TopHwRoleForNextTowers(x.Slot) == 1) != 1)
                                yield return new("Stay near one tether!", true);
                            break;
                        case 3:
                            if (TopHelloWorldCasts < 12)
                            {
                                if (party.Count(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 20f) && TopHwRoleForNextTowers(x.Slot) == 0) != 1)
                                    yield return new("Stay inside one defamation!", true);
                            }
                            else if (party.Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 20f) && TopHwRoleForNextTowers(x.Slot) == 0))
                                yield return new("GTFO from defamation!", true);
                            break;
                    }
                }
                else if (TopHelloWorldRotExplodes < TopHelloWorldCasts)
                {
                    if (TopHwPendingRot(slot))
                    {
                        if (SbExLivingParty(false).Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 5f)))
                            yield return new("GTFO from raid!", true);
                    }
                    else if (SbExLivingParty(true).Any(x => TopHwPendingRot(x.Slot) && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 5f)))
                        yield return new("GTFO from rots!", true);
                }
                foreach (var h in DtSavTowerHints(viewer, topHwTowers.Select(x => x.Tower).ToArray())) yield return h;
                break;
            case "P3OversampledWaveCannon" when slot is >= 0 and < 64:
                if (topP3MonitorPlayerOrder[slot] != 0)
                    yield return new($"Order: {(topP3MonitorPlayerAngles[slot] != 0f ? "M" : "N")}{topP3MonitorPlayerOrder[slot]}", false);
                var numHit = TopP3MonitorAoes(viewer).Count(a => !a.Source && SbExConeCheck(viewer.Actor.Position, a.Actor.Actor.Position, 40f, a.Rot, MathF.PI * 0.5f));
                if (numHit != 1) yield return new($"Hit by {numHit} monitors!", true);
                break;
            case "P3OversampledWaveCannonSpread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], topP3MonitorSpreads)) yield return h;
                break;
            case "P4WaveCannonProtean":
                foreach (var h in EwExBaitHints(viewer, topP4ProteanBaits, false, 0)) yield return h;
                break;
            case "P4WaveCannonStack" when topP4StackImminent:
                var clips = 0;
                foreach (var (s, p) in SbExLivingParty(true))
                {
                    if (s is < 0 or >= 64 || (topP4StackTargets & (1UL << s)) == 0) continue;
                    var ang = SbExAngleFromDirection(p.Actor.Position.X - EndwalkerUltimateCatalog.TOPCenter.X, p.Actor.Position.Z - EndwalkerUltimateCatalog.TOPCenter.Z);
                    var (sin, cos) = EwExDir(ang);
                    if (SbExRectCheck(viewer.Actor.Position, EndwalkerUltimateCatalog.TOPCenter, sin, cos, 100f, 0f, 3f)) ++clips;
                }
                if (clips != 1) yield return new(clips == 0 ? "Share the stack!" : "GTFO from second stack!", true);
                break;
            case "P5SolarRay":
                if (TopP5SolarRayCasts == 0 && topP5SolarRayBaits.FirstOrDefault(b => b.Source.Actor.TargetId == b.Target.Actor.Id) is { } b5 && EwExTank(viewer))
                    yield return new(b5.Source.Actor.TargetId != viewer.Actor.Id ? "Taunt!" : "Pass aggro!", true);
                foreach (var h in EwExBaitHints(viewer, topP5SolarRayBaits, true, 0)) yield return h;
                break;
            case "P5DeltaOversampledWaveCannon":
                if (ReferenceEquals(topDeltaMonitorPlayer, viewer) && slot is >= 0 and < 64)
                {
                    var (sin, cos) = EwExDir(viewer.Actor.Rotation + topDeltaMonitorPlayerAngle);
                    var bad = SbExLivingParty(false).Any(x => !ReferenceEquals(x.Actor, viewer)
                        && SbExRectCheck(x.Actor.Actor.Position, viewer.Actor.Position, sin, cos, 50f, 0f, 50f) != ((topDeltaMonitorPlayerIntended & (1UL << x.Slot)) != 0));
                    if (bad) yield return new("Aim monitor!", true);
                }
                else if (topDeltaMonitorPlayer != null && slot is >= 0 and < 64)
                {
                    var (sin, cos) = EwExDir(topDeltaMonitorPlayer.Actor.Rotation + topDeltaMonitorPlayerAngle);
                    var hit = SbExRectCheck(viewer.Actor.Position, topDeltaMonitorPlayer.Actor.Position, sin, cos, 50f, 0f, 50f);
                    if (hit != ((topDeltaMonitorPlayerIntended & (1UL << slot)) != 0))
                        yield return new(hit ? "GTFO from player monitor!" : "Soak player monitor!", true);
                }
                if (topDeltaMonitorBoss != null && slot is >= 0 and < 64)
                {
                    var (sin, cos) = EwExDir(topDeltaMonitorBoss.Actor.Rotation + topDeltaMonitorBossAngle);
                    var hit = SbExRectCheck(viewer.Actor.Position, topDeltaMonitorBoss.Actor.Position, sin, cos, 50f, 0f, 50f);
                    if (hit != ((topDeltaMonitorBossIntended & (1UL << slot)) != 0))
                        yield return new(hit ? "GTFO from boss monitor!" : "Soak boss monitor!", true);
                }
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], topDeltaMonitorSpreads)) yield return h;
                break;
            case "P5NearDistantWorld":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], topDeltaNdw.ComputedSpreads)) yield return h;
                if (slot is >= 0 and < 64 && (topDeltaNdw.Risky & (1UL << slot)) != 0) yield return new("Avoid baiting jump!", true);
                break;
            case "P5Sigma" when slot is >= 0 and < 64 && topSigmaOrders[slot] > 0:
                yield return new($"Order: {topSigmaOrders[slot]}", false);
                break;
            case "P5SigmaWaveCannon":
                foreach (var h in EwExBaitHints(viewer, topSigmaWaveBaits, false, 0)) yield return h;
                break;
            case "P5SigmaHyperPulse":
                foreach (var h in EwExBaitHints(viewer, topSigmaHyperBaits, false, 0)) yield return h;
                break;
            case "P5SigmaTowers":
                foreach (var h in DtSavTowerHints(viewer, topSigmaTowers)) yield return h;
                break;
            case "P5SigmaNearDistantWorld":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], topSigmaNdw.ComputedSpreads)) yield return h;
                if (slot is >= 0 and < 64 && (topSigmaNdw.Risky & (1UL << slot)) != 0) yield return new("Avoid baiting jump!", true);
                break;
            case "P5OmegaNearDistantWorld":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], topOmegaNdw.ComputedSpreads)) yield return h;
                if (slot is >= 0 and < 64 && (topOmegaNdw.Risky & (1UL << slot)) != 0) yield return new("Avoid baiting jump!", true);
                break;
            case "P5OmegaOversampledWaveCannon":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], topOmegaMonitorSpreads)) yield return h;
                break;
            case "P5OmegaBlaster":
                foreach (var h in EwExBaitHints(viewer, topOmegaBlasterBaits, true, topOmegaBlasterForbidden)) yield return h;
                break;
            case "P6FlashGale":
                foreach (var h in EwExBaitHints(viewer, topFlashGaleBaits, true, TopNonTankMask())) yield return h;
                break;
            case "P6CosmoDive":
                foreach (var h in EwExUniformStackSpreadHints(viewer, topCosmoDiveStacks, topCosmoDiveSpreads)) yield return h;
                break;
            case "P6WaveCannonProteans":
                foreach (var h in EwExBaitHints(viewer, topP6ProteanBaits, false, 0)) yield return h;
                break;
            case "P6WaveCannonWildCharge" when topP6WildChargeSource != null:
                foreach (var h in EwExWildChargeHints(viewer, topP6WildChargeSource, topP6WildChargeRoles, 4f, 100f)) yield return h;
                break;
            case "P6CosmoMeteorSpread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], topCosmoMeteorSpreads)) yield return h;
                break;
            case "P6CosmoMeteorFlares":
                foreach (var h in EwExUniformStackSpreadHints(viewer, topCosmoMeteorFlareStacks, topCosmoMeteorFlareSpreads)) yield return h;
                break;
        }
    }

    private IEnumerable<string> TopGlobalHints(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P2PartySynergy" when topSynergyGlitch != 0:
                yield return $"Glitch: {(topSynergyGlitch == 1 ? "Mid" : "Remote")}";
                break;
            case "P2PartySynergyEfficientBladework" when topBladeworkSwaps.Length > 0:
                yield return $"Swaps: {topBladeworkSwaps}";
                break;
            case "P3HelloWorld" when topHwDefamationColor != 0 && TopHelloWorldCasts < 16:
                yield return $"Defamation color: {(topHwDefamationColor == 1 ? "Red" : "Blue")}";
                break;
            case "P5Sigma" when topSigmaGlitch != 0:
                yield return $"Glitch: {(topSigmaGlitch == 1 ? "Mid" : "Remote")}";
                break;
            case "P5BlindFaith" when topBlindFaithCasters.Count > 0:
                yield return "Intermission";
                break;
            case "P6CosmoArrow" when topCosmoArrowPattern != 0:
                yield return $"Pattern: {(topCosmoArrowPattern == 1 ? "in -> out" : "out -> in")}";
                break;
        }
    }

    private IEnumerable<BozjaZone> TopNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P1FlameThrower" or "P2PartySynergyDoubleAOEs" or "P2PartySynergyOpticalLaser"
                or "P2PartySynergyEfficientBladework" or "P3WaveRepeater" or "P3ColossalBlow"
                or "P3IntermissionVoidzone" or "P5DeltaOpticalLaser" or "P5DeltaHyperPulse"
                or "P5DeltaSwivelCannon" or "P5SigmaRearLasers" or "P5SigmaDoubleAOEs"
                or "P5OmegaDoubleAOEs" or "P5OmegaDiffuseWaveCannon" or "P6CosmoArrow"
                or "P6WaveCannonExaflare":
                foreach (var aoe in TopVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"sbult/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                            aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation, Obstacle: rule.Component == "P3IntermissionVoidzone");
                break;
            case "P1DiffuseWaveCannonKyrios":
                foreach (var z in EwExBaitNavigation(viewer, rule, topP1DiffuseBaits, false)) yield return z;
                break;
            case "P1WaveCannonKyrios":
                foreach (var z in EwExBaitNavigation(viewer, rule, topP1WaveCannonBaits, false)) yield return z;
                break;
            case "SolarRayM":
                foreach (var z in EwExBaitNavigation(viewer, rule, topSolarRayMBaits, true)) yield return z;
                break;
            case "SolarRayF":
                foreach (var z in EwExBaitNavigation(viewer, rule, topSolarRayFBaits, true)) yield return z;
                break;
            case "P2PartySynergyOptimizedFire":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], topSynergyFireSpreads)) yield return z;
                break;
            case "P2PartySynergySpotlight":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, topSpotlightStacks, [])) yield return z;
                break;
            case "P2OptimizedBladedance":
                foreach (var z in EwExBaitNavigation(viewer, rule, topBladedanceBaits, false)) yield return z;
                break;
            case "P2BeyondDefense":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, topBeyondStacks, topBeyondSpreads)) yield return z;
                break;
            case "P3SniperCannon":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, topSniperStacks, topSniperSpreads)) yield return z;
                break;
            case "P3HelloWorld":
                foreach (var z in DtSavTowerNavigation(viewer, rule, topHwTowers.Select(x => x.Tower).ToArray(), "top/hw")) yield return z;
                break;
            case "P3OversampledWaveCannonSpread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], topP3MonitorSpreads)) yield return z;
                break;
            case "P4WaveCannonProtean":
                foreach (var z in EwExBaitNavigation(viewer, rule, topP4ProteanBaits, false)) yield return z;
                break;
            case "P5SolarRay":
                foreach (var z in EwExBaitNavigation(viewer, rule, topP5SolarRayBaits, true)) yield return z;
                break;
            case "P5DeltaOversampledWaveCannon":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], topDeltaMonitorSpreads)) yield return z;
                break;
            case "P5NearDistantWorld":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], topDeltaNdw.ComputedSpreads)) yield return z;
                break;
            case "P5SigmaWaveCannon":
                foreach (var z in EwExBaitNavigation(viewer, rule, topSigmaWaveBaits, false)) yield return z;
                break;
            case "P5SigmaHyperPulse":
                foreach (var z in EwExBaitNavigation(viewer, rule, topSigmaHyperBaits, false)) yield return z;
                break;
            case "P5SigmaTowers":
                foreach (var z in DtSavTowerNavigation(viewer, rule, topSigmaTowers, "top/sigma")) yield return z;
                break;
            case "P5SigmaNearDistantWorld":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], topSigmaNdw.ComputedSpreads)) yield return z;
                break;
            case "P5OmegaNearDistantWorld":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], topOmegaNdw.ComputedSpreads)) yield return z;
                break;
            case "P5OmegaOversampledWaveCannon":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], topOmegaMonitorSpreads)) yield return z;
                break;
            case "P5OmegaBlaster":
                foreach (var z in EwExBaitNavigation(viewer, rule, topOmegaBlasterBaits, true)) yield return z;
                break;
            case "P6FlashGale":
                foreach (var z in EwExBaitNavigation(viewer, rule, topFlashGaleBaits, true)) yield return z;
                break;
            case "P6CosmoDive":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, topCosmoDiveStacks, topCosmoDiveSpreads)) yield return z;
                break;
            case "P6WaveCannonProteans":
                foreach (var z in EwExBaitNavigation(viewer, rule, topP6ProteanBaits, false)) yield return z;
                break;
            case "P6WaveCannonWildCharge" when topP6WildChargeSource != null:
                foreach (var z in EwExWildChargeNavigation(viewer, rule, topP6WildChargeSource, topP6WildChargeRoles, 4f, 100f, default)) yield return z;
                break;
            case "P6CosmoMeteorSpread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], topCosmoMeteorSpreads)) yield return z;
                break;
            case "P6CosmoMeteorFlares":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, topCosmoMeteorFlareStacks, topCosmoMeteorFlareSpreads)) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> TopBaitDamage(List<EwExBait> baits, string kind)
    {
        if (baits.Count == 0) yield break;
        ulong mask = 0;
        foreach (var b in baits)
            if (!b.Source.Actor.Dead && SbExSlot(b.Target) is >= 0 and var s)
                mask |= 1UL << s;
        if (mask != 0) yield return new(mask, baits[0].Activation, kind);
    }

    private IEnumerable<BozjaDamage> TopDamage(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "SolarRayM":
                foreach (var d in TopBaitDamage(topSolarRayMBaits, "Raidwide")) yield return d;
                break;
            case "SolarRayF":
                foreach (var d in TopBaitDamage(topSolarRayFBaits, "Raidwide")) yield return d;
                break;
            case "P2PartySynergyOptimizedFire":
                foreach (var d in EwExUniformStackSpreadDamage([], topSynergyFireSpreads)) yield return d;
                break;
            case "P2PartySynergySpotlight":
                foreach (var d in EwExUniformStackSpreadDamage(topSpotlightStacks, [])) yield return d;
                break;
            case "P2OptimizedBladedance":
                foreach (var d in TopBaitDamage(topBladedanceBaits, "Tankbuster")) yield return d;
                break;
            case "P2BeyondDefense":
                foreach (var d in EwExUniformStackSpreadDamage(topBeyondStacks, topBeyondSpreads)) yield return d;
                break;
            case "P3SniperCannon":
                foreach (var d in EwExUniformStackSpreadDamage(topSniperStacks, topSniperSpreads)) yield return d;
                break;
            case "P3HelloWorld":
                foreach (var d in DtSavTowerDamage(topHwTowers.Select(x => x.Tower).ToArray())) yield return d;
                break;
            case "P3OversampledWaveCannon" when topP3MonitorBoss != null:
                ulong allMask = 0;
                foreach (var (s, _) in SbExLivingParty(false))
                    if (s is >= 0 and < 64) allMask |= 1UL << s;
                if (allMask != 0) yield return new(allMask, topP3MonitorResolve, "Raidwide");
                break;
            case "P3OversampledWaveCannonSpread":
                foreach (var d in EwExUniformStackSpreadDamage([], topP3MonitorSpreads)) yield return d;
                break;
            case "P5SigmaTowers":
                foreach (var d in DtSavTowerDamage(topSigmaTowers)) yield return d;
                break;
            case "P5SigmaHyperPulse":
                foreach (var d in TopBaitDamage(topSigmaHyperBaits, "Tankbuster")) yield return d;
                break;
            case "P5DeltaOversampledWaveCannon":
                foreach (var d in EwExUniformStackSpreadDamage([], topDeltaMonitorSpreads)) yield return d;
                break;
            case "P5NearDistantWorld":
                foreach (var d in EwExUniformStackSpreadDamage([], topDeltaNdw.ComputedSpreads)) yield return d;
                break;
            case "P5SigmaNearDistantWorld":
                foreach (var d in EwExUniformStackSpreadDamage([], topSigmaNdw.ComputedSpreads)) yield return d;
                break;
            case "P5OmegaNearDistantWorld":
                foreach (var d in EwExUniformStackSpreadDamage([], topOmegaNdw.ComputedSpreads)) yield return d;
                break;
            case "P5OmegaOversampledWaveCannon":
                foreach (var d in EwExUniformStackSpreadDamage([], topOmegaMonitorSpreads)) yield return d;
                break;
            case "P5OmegaBlaster":
                foreach (var d in TopBaitDamage(topOmegaBlasterBaits, "Tankbuster")) yield return d;
                break;
            case "P6CosmoDive":
                foreach (var d in EwExUniformStackSpreadDamage(topCosmoDiveStacks, topCosmoDiveSpreads)) yield return d;
                break;
            case "P6WaveCannonWildCharge" when topP6WildChargeSource != null:
                foreach (var d in EwExWildChargeDamage(topP6WildChargeSource, topP6WildChargeRoles, 4f, 100f, default)) yield return d;
                break;
            case "P6CosmoMeteorSpread":
                foreach (var d in EwExUniformStackSpreadDamage([], topCosmoMeteorSpreads)) yield return d;
                break;
            case "P6CosmoMeteorFlares":
                foreach (var d in EwExUniformStackSpreadDamage(topCosmoMeteorFlareStacks, topCosmoMeteorFlareSpreads)) yield return d;
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, float Rot, bool Safe, bool Source)> TopP3MonitorAoes(BozjaActor viewer)
    {
        var slot = SbExSlot(viewer);
        var isMon = slot is >= 0 and < 64 && topP3MonitorPlayerAngles[slot] != 0f;
        var pOrder = slot is >= 0 and < 64 ? topP3MonitorPlayerOrder[slot] : 0;
        var order = (isMon, pOrder) switch
        {
            (_, 1) => 2,
            (true, _) => 0,
            (_, 2 or 3) => 1,
            _ => 3,
        };
        if (topP3MonitorBoss != null)
            yield return (topP3MonitorBoss, topP3MonitorBoss.Actor.Rotation + topP3MonitorBossAngle, 0 == order, isMon && pOrder == 0);
        for (var i = 0; i < topP3MonitorOrder.Count; ++i)
        {
            var ms = topP3MonitorOrder[i];
            if (SbExPartyMemberActor(ms) is { } ma)
                yield return (ma, ma.Actor.Rotation + topP3MonitorPlayerAngles[ms], (i + 1) == order, isMon && (i + 1) == pOrder);
        }
    }

    internal IEnumerable<(float Center, float HalfWidth, DateTime Activation)> TopDirections(ReplayActorState viewer)
    {
        if (!Active || !SbUltHas("P3OversampledWaveCannon")) yield break;
        var actor = Actors.GetValueOrDefault(viewer.Id);
        if (actor == null) yield break;
        var slot = SbExSlot(actor);
        if (slot is < 0 or >= 64 || topP3MonitorPlayerAngles[slot] == 0f) yield break;

        var safeCW = topP3MonitorBossAngle > 0f;
        var targetCW = topP3MonitorPlayerOrder[slot] switch
        {
            1 => safeCW,
            3 => !safeCW,
            2 => safeCW,
            _ => false,
        };

        var al = topP3MonitorSafeAngles[slot];
        al.Forbidden.Clear();
        al.Center = viewer.Position;

        var startAng = SbExAngleFromDirection(viewer.Position.X - EndwalkerUltimateCatalog.TOPCenter.X, viewer.Position.Z - EndwalkerUltimateCatalog.TOPCenter.Z);
        var clockList = new List<(BozjaActor Actor, float Angle)>();
        foreach (var (_, p) in SbExLivingParty(false))
        {
            var thisAng = SbExAngleFromDirection(p.Actor.Position.X - EndwalkerUltimateCatalog.TOPCenter.X, p.Actor.Position.Z - EndwalkerUltimateCatalog.TOPCenter.Z);
            if (!targetCW)
            {
                if (!ReferenceEquals(p, actor) && thisAng < startAng) thisAng += MathF.Tau;
            }
            else
            {
                if (!ReferenceEquals(p, actor) && thisAng > startAng) thisAng -= MathF.Tau;
            }
            clockList.Add((p, thisAng));
        }
        clockList.Sort(!targetCW ? static (a, b) => a.Angle.CompareTo(b.Angle) : static (a, b) => b.Angle.CompareTo(a.Angle));
        if (clockList.Count < 4) yield break;
        if (targetCW) (clockList[2], clockList[3]) = (clockList[3], clockList[2]);

        var angR = SbExAngleFromDirection(clockList[2].Actor.Actor.Position.X - viewer.Position.X, clockList[2].Actor.Actor.Position.Z - viewer.Position.Z);
        var angL = SbExAngleFromDirection(clockList[3].Actor.Actor.Position.X - viewer.Position.X, clockList[3].Actor.Actor.Position.Z - viewer.Position.Z);
        al.ForbidArc(angL, UwUArcList.NormalizedAngle(angR + MathF.PI));
        al.ForbidArc(UwUArcList.NormalizedAngle(angL + MathF.PI), angR);
        var dirToUnsafe = SbExAngleFromDirection(EndwalkerUltimateCatalog.TOPCenter.X - viewer.Position.X, EndwalkerUltimateCatalog.TOPCenter.Z - viewer.Position.Z) - topP3MonitorPlayerAngles[slot];
        al.ForbidArc(dirToUnsafe - MathF.PI * 0.5f, dirToUnsafe + MathF.PI * 0.5f);

        foreach (var (min, max) in al.Allowed(2f * (MathF.PI / 180f)))
            yield return ((max + min) * 0.5f, (max - min) * 0.5f, topP3MonitorResolve);
    }

    private int? TopTargetPriority(ReplayActorState actor)
    {
        if (SbUltHas("P2Invincibility") && topInvincibleActors.Any(a => a.Actor.Id == actor.Id))
            return -2;
        if (SbUltHas("P2OptimizedPassageOfArms") && topPassageOmegaM?.Actor.Id == actor.Id)
            return -2;
        if (SbUltHas("P2PacketFilter"))
        {
            var viewerId = Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? SourcePlayerId;
            var viewer = Actors.GetValueOrDefault(viewerId);
            var slot = viewer != null ? SbExSlot(viewer) : -1;
            if (slot is >= 0 and < 64)
            {
                var forbidden = topPacketPlayerStates[slot] switch { 1 => topPacketOmegaF, 2 => topPacketOmegaM, _ => null };
                if (forbidden != null && forbidden.Any(a => a.Actor.Id == actor.Id))
                    return -2;
            }
        }
        return null;
    }

    private ulong TopNonTankMask()
    {
        ulong m = 0;
        foreach (var (s, p) in SbExLivingParty(true))
            if (s is >= 0 and < 64 && !EwExTank(p)) m |= 1UL << s;
        return m;
    }

    private BozjaActor? SbExPartyMemberActor(int slot)
        => Party.FirstOrDefault(p => p.Slot == slot) is { } m ? Actors.GetValueOrDefault(m.EntityId) : null;
}
