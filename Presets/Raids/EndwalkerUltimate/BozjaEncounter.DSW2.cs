using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsDSW2 => Definition == EndwalkerUltimateCatalog.DSW2;

    // Cached phase actors (matching DSW2.cs)
    private BozjaActor? dsw2ArenaFeatures;
    private BozjaActor? dsw2BossP3;
    private BozjaActor? dsw2LeftEye;
    private BozjaActor? dsw2RightEye;
    private BozjaActor? dsw2NidhoggP4;
    private BozjaActor? dsw2SerCharibert;
    private BozjaActor? dsw2Spear;
    private BozjaActor? dsw2BossP5;
    private BozjaActor? dsw2NidhoggP6;
    private BozjaActor? dsw2HraesvelgrP6;
    private BozjaActor? dsw2BossP7;

    internal BozjaActor? Dsw2BossP2() => Primary is { Destroyed: false } p ? p : null;
    internal BozjaActor? Dsw2BossP3() => dsw2BossP3;
    internal BozjaActor? Dsw2LeftEye() => dsw2LeftEye;
    internal BozjaActor? Dsw2RightEye() => dsw2RightEye;
    internal BozjaActor? Dsw2SerCharibert() => dsw2SerCharibert;
    internal BozjaActor? Dsw2Spear() => dsw2Spear;
    internal BozjaActor? Dsw2BossP5() => dsw2BossP5;
    internal BozjaActor? Dsw2NidhoggP6() => dsw2NidhoggP6;
    internal BozjaActor? Dsw2HraesvelgrP6() => dsw2HraesvelgrP6;
    internal BozjaActor? Dsw2BossP7() => dsw2BossP7;

    // P2
    internal int Dsw2AscalonsMercyCasts { get; private set; }
    internal int Dsw2AscalonMightCasts { get; private set; }
    private readonly List<BozjaCast> dsw2BroadSwingAoes = [];
    internal int Dsw2BroadSwingCasts { get; private set; }
    internal int Dsw2UltimateEndCasts { get; private set; }
    internal bool Dsw2DiscomposedApplied { get; private set; }

    private readonly List<EwExSpreadEntry> dsw2LightningSpreads = [];
    private readonly List<BozjaActor> dsw2SpiralThrustKnights = [];
    private sealed class Dsw2HeavyImpactState
    {
        internal int NumCasts;
        internal GeometryTemplate? Shape;
        internal Vector3 Origin;
        internal DateTime Activation;
    }
    private readonly Dsw2HeavyImpactState dsw2P2HeavyImpact = new();
    private readonly Dsw2HeavyImpactState dsw2P5HeavyImpact = new();
    internal int Dsw2P2HeavyImpactCasts => dsw2P2HeavyImpact.NumCasts;
    internal bool Dsw2P5HeavyImpactActive => dsw2P5HeavyImpact.Shape != null;
    internal int Dsw2P5HeavyImpactCasts => dsw2P5HeavyImpact.NumCasts;

    private bool dsw2Sotw2LeapsDone;
    private bool dsw2Sotw2RageDone;
    internal bool Dsw2Sotw2Done => dsw2Sotw2LeapsDone && dsw2Sotw2RageDone;
    private BozjaActor? dsw2Sotw2LeftCharge;
    private BozjaActor? dsw2Sotw2RightCharge;
    private float dsw2Sotw2StackDir;
    private readonly List<EwExSpreadEntry> dsw2Sotw2Spreads = [];
    private readonly List<BozjaActor> dsw2Sotw2ChargeSources = [];
    internal int Dsw2Sotw2ChargeCasts { get; private set; }
    private readonly List<DtSavTower> dsw2P2Conviction1Towers = [];
    internal int Dsw2P2Towers1Count => dsw2P2Conviction1Towers.Count;
    internal int Dsw2P2Towers1Casts { get; private set; }

    private sealed class Dsw2GazeState
    {
        internal bool EnableHints;
        internal BozjaActor? Boss;
        internal Vector3 EyePos;
        internal DateTime Activation;
        internal int NumCasts;
        internal bool Active => Boss != null;
    }
    private readonly Dsw2GazeState dsw2P2Gaze = new();
    private readonly Dsw2GazeState dsw2P5Gaze = new();
    internal int Dsw2P2GazeCasts => dsw2P2Gaze.NumCasts;
    internal bool Dsw2P5GazeActive => dsw2P5Gaze.Active;
    internal int Dsw2P5GazeCasts => dsw2P5Gaze.NumCasts;

    private BozjaActor? dsw2SeverSource;
    private readonly List<EwExStackEntry> dsw2SeverStacks = [];
    internal int Dsw2SeverCasts { get; private set; }
    private sealed class Dsw2FlareChargeInfo(BozjaActor source)
    {
        internal readonly BozjaActor Source = source;
        internal readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rot)> ChargeAoes = [];
        internal readonly List<Vector3> Spheres = [];
    }
    private readonly List<Dsw2FlareChargeInfo> dsw2FlareCharges = [];
    private float dsw2FlareChargeAngle;
    internal int Dsw2FlareCasts { get; private set; }
    private bool dsw2Sotw1HintsInited;
    private float dsw2Sotw1SeverDir;
    private bool dsw2Sotw1ChargeEarly;

    internal int Dsw2HiemalStormCasts { get; private set; }
    private readonly List<DtSavTower> dsw2Sotw2Towers1 = [];
    internal int Dsw2Sotw2Towers1Casts { get; private set; }
    private bool dsw2Sotw2PreyOnTH;
    private ulong dsw2Sotw2PreyMask;
    private readonly List<DtSavTower> dsw2Sotw2Towers2 = [];
    internal int Dsw2Sotw2Towers2Casts { get; private set; }
    private bool dsw2Sotw2T2PreyOnTH;
    private ulong dsw2Sotw2T2PreyMask;
    internal int Dsw2Sotw2KbCasts { get; private set; }

    // P3
    internal int Dsw2DrachenlanceCasts { get; private set; }
    private readonly List<BozjaActor> dsw2GeirskogulPredicted = [];
    internal int Dsw2GeirskogulCastersCount => Casts.Count(c => c.Rule.Component == "P3Geirskogul");
    private readonly List<BozjaCast> dsw2GnashAoes = [];
    internal int Dsw2GnashCasts { get; private set; }

    private struct Dsw2DivePlayer
    {
        internal int JumpOrder;
        internal int JumpDirection;
        internal int AssignedSpot;
    }
    private bool dsw2DiveHaveDir;
    private readonly Dsw2DivePlayer[] dsw2DivePlayers = new Dsw2DivePlayer[64];
    private readonly ulong[] dsw2DiveOrderMasks = new ulong[3];
    private uint dsw2DiveOrdersWithArrows;
    private readonly List<DtSavTower> dsw2DiveTowers = [];
    private readonly List<DtSavTower> dsw2DivePredictedTowers = [];
    internal int Dsw2DiveJumps { get; private set; }
    internal int Dsw2DiveCasts { get; private set; }

    private readonly List<DtSavTower> dsw2CounterTowers = [];
    internal int Dsw2CounterTowersCount => dsw2CounterTowers.Count;
    private readonly List<(BozjaActor Player, BozjaActor Enemy)> dsw2SoulTethers = [];
    private ulong dsw2SoulTetherPlayers;
    private ulong dsw2SoulTetherInAny;
    private DateTime dsw2SoulTetherAct;
    internal int Dsw2SoulTetherCasts { get; private set; }

    // P4 + Intermission
    internal int Dsw2ResentmentCasts { get; private set; }
    internal bool Dsw2HateboundColorsAssigned { get; private set; }
    private readonly List<(BozjaActor Orb, int Color, bool Exploded)> dsw2HateOrbs = []; // 1=Red(Yellow), 2=Blue
    private readonly int[] dsw2HatePlayerColors = new int[64];
    internal bool Dsw2HateYellowReady => dsw2HateOrbs.Any(o => o.Color == 1 && o.Orb.Actor.HitboxRadius > 1.501f);
    internal bool Dsw2HateBlueReady => dsw2HateOrbs.Any(o => o.Color == 2 && o.Orb.Actor.HitboxRadius > 1.501f);

    private readonly List<int> dsw2MirageTargets = [];
    private ulong dsw2MirageForbidden;
    private ulong dsw2MirageBaiters;
    internal int Dsw2MirageCasts { get; private set; }

    private readonly List<EwExBait> dsw2P4BrightwingBaits = [];
    private ulong dsw2P4BrightwingForbidden;
    internal int Dsw2P4BrightwingCasts { get; private set; }
    private ulong dsw2P4SkyblindBaiters;
    internal bool Dsw2HaurchefantAppear { get; private set; }

    // P5
    internal int Dsw2SurrenderCasts { get; private set; }
    private readonly List<EwExSpreadEntry> dsw2P5SkywardSpreads = [];
    internal bool Dsw2P5SkywardActive => dsw2P5SkywardSpreads.Count > 0;
    private readonly List<EwExBait> dsw2P5SpiralBaits = [];
    internal int Dsw2P5SpiralCasts { get; private set; }
    private ulong dsw2P5LightningTargets;
    private readonly List<EwExSpreadEntry> dsw2P5LightningSpreads = [];
    internal bool Dsw2P5LightningHasTargets => dsw2P5LightningTargets != 0;
    private readonly List<Vector3> dsw2P5TwisterPredicted = [];
    internal bool Dsw2P5TwistersSpawned => Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x1E8910u);
    private BozjaActor? dsw2P5CauterizeTarget;
    private readonly List<EwExBait> dsw2P5MercyBaits = [];
    internal int Dsw2P5MercyCasts { get; private set; }
    private readonly List<BozjaActor> dsw2P5LiquidByCast = [];
    private readonly List<(Vector3 Pos, DateTime Time)> dsw2P5LiquidByEvent = [];
    private Vector3 dsw2P5EmptyPredicted;
    internal bool Dsw2P5EmptyKnowPos => dsw2P5EmptyPredicted != default;
    internal int Dsw2P5EmptyCasts { get; private set; }
    internal int Dsw2P5TwistingDiveCasts { get; private set; }
    internal int Dsw2P5LightningSpreadCount => dsw2P5LightningSpreads.Count;

    private ulong dsw2P5Dooms;
    private readonly List<EwExSpreadEntry> dsw2P5DeathLightningSpreads = [];
    internal bool Dsw2P5DeathLightningActive => dsw2P5DeathLightningSpreads.Count > 0;
    internal bool Dsw2P5DoomsAny => dsw2P5Dooms != 0;
    internal bool Dsw2P5HfKnockbackDone { get; private set; }
    private readonly Vector3[] dsw2P5HfAdjPos = new Vector3[64];
    private readonly int[] dsw2P5HfIcons = new int[64];
    private ulong dsw2P5HfBrokenTethers;
    private ulong dsw2P5HfDooms;
    private readonly List<Vector3> dsw2P5HfCleanses = [];
    private Vector3 dsw2P5HfRelSouth;
    internal int Dsw2P5HfCasts { get; private set; }
    internal bool Dsw2P5MeteorsSpawned => Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x3660u && a.Actor.Targetable && !a.Actor.Dead);

    // P6
    private readonly List<EwExStackEntry> dsw2P6AkhAfahStacks = [];
    internal bool Dsw2P6AkhAfahDone { get; private set; }
    private BozjaCast? dsw2P6HallowedWingsAoe;
    internal int Dsw2P6HallowedWingsCasts { get; private set; }
    private BozjaCast? dsw2P6CauterizeNAoe;
    private BozjaActor? dsw2P6Plume1Caster;
    private readonly List<EwExBait> dsw2P6Plume1Baits = [];
    private bool dsw2P6Plume1Far;
    private BozjaActor? dsw2P6Plume2Caster;
    private bool dsw2P6Plume2Far;
    private readonly List<BozjaCast> dsw2P6HotWingTailAoes = [];
    internal int Dsw2P6HotWingTailCasts { get; private set; }
    private readonly List<EwExSpreadEntry> dsw2P6VowSpreads = [];
    private readonly List<EwExStackEntry> dsw2P6VowStacks = [];
    private BozjaActor? dsw2P6VowHolder;
    private DateTime dsw2P6VowExpiration;
    private readonly DateTime[] dsw2P6AtonementExpiration = new DateTime[64];
    internal int Dsw2P6VowProgress { get; private set; }

    private BozjaCast[] dsw2P6TouchdownAoes = [];
    internal int Dsw2P6TouchdownCasts { get; private set; }
    private BozjaActor? dsw2P6TouchdownNidhogg;
    private BozjaActor? dsw2P6TouchdownHraesvelgr;
    private ulong dsw2P6Boiling;
    private ulong dsw2P6Freezing;
    private readonly DateTime[] dsw2P6PyreticStay = new DateTime[64];
    internal bool Dsw2P6EnrageActive { get; private set; }
    private bool dsw2P7PhaseChanged;

    private readonly List<BozjaCast> dsw2P6WrothAoes = [];
    private Vector3 dsw2P6WrothStartSpot;
    internal int Dsw2P6WrothCasts { get; private set; }
    private readonly List<EwExStackEntry> dsw2P6AkhMornStacks = [];
    internal int Dsw2P6AkhMornCount { get; private set; }
    private readonly List<EwExStackEntry> dsw2P6FlameStacks = [];
    private readonly List<EwExSpreadEntry> dsw2P6FlameSpreads = [];
    private bool dsw2P6VoidzonesNorth;
    internal bool Dsw2P6FlamesActive => dsw2P6FlameStacks.Count > 0 || dsw2P6FlameSpreads.Count > 0;

    private readonly BozjaActor?[] dsw2P6WyrmDragons = new BozjaActor?[2];
    private uint dsw2P6WyrmGlows;
    private readonly BozjaActor?[] dsw2P6WyrmTetheredTo = new BozjaActor?[64];
    private ulong dsw2P6WyrmTooClose;
    private readonly List<EwExBait> dsw2P6WyrmBaits = [];
    private bool dsw2P6WyrmAllowIntersect;
    internal int Dsw2P6WyrmCasts { get; private set; }
    private readonly DtSavSharedTbState dsw2P6WyrmSharedTb = new();
    private readonly List<EwExBait> dsw2P6WyrmSoloBaits = [];
    internal int Dsw2P6SwirlingCasts { get; private set; }

    // P7
    internal int Dsw2P7ShockwaveCasts { get; private set; }
    internal int Dsw2P7AltEndCasts { get; private set; }
    private readonly List<DtSavTower> dsw2P7AkhMornsTowers = [];
    internal int Dsw2P7AkhMornsCasts { get; private set; }
    private readonly List<BozjaExaflare> dsw2P7Exaflares = [];
    internal int Dsw2P7ExaflareCasts { get; private set; }
    private BozjaCast? dsw2P7FlamesIceAoe;
    internal int Dsw2P7FlamesIceCasts { get; private set; }
    private readonly List<BozjaCast> dsw2P7Gigaflares = [];
    internal int Dsw2P7GigaflareCasts { get; private set; }
    private readonly List<DtSavTower> dsw2P7MornAfahTowers = [];
    internal int Dsw2P7MornAfahCasts { get; private set; }
    private readonly List<EwExBait> dsw2P7TrinityBaits = [];
    internal int Dsw2P7TrinityCasts { get; private set; }

    private bool Dsw2IsReset => Primary == null || (Primary.Destroyed && (dsw2ArenaFeatures == null || dsw2ArenaFeatures.Destroyed));
    private bool Dsw2IsResetOrRewindFailed => Dsw2IsReset || Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == EndwalkerUltimateCatalog.DSW2PrimaryOid);
    private static bool Dsw2DeadOrDestroyed(BozjaActor? a) => a != null && (a.Destroyed || a.Actor.Dead);

    private void ClearDsw2State()
    {
        dsw2ArenaFeatures = null; dsw2BossP3 = null; dsw2LeftEye = null; dsw2RightEye = null;
        dsw2NidhoggP4 = null; dsw2SerCharibert = null; dsw2Spear = null; dsw2BossP5 = null;
        dsw2NidhoggP6 = null; dsw2HraesvelgrP6 = null; dsw2BossP7 = null;
        Dsw2AscalonsMercyCasts = 0; Dsw2AscalonMightCasts = 0;
        dsw2BroadSwingAoes.Clear(); Dsw2BroadSwingCasts = 0; Dsw2UltimateEndCasts = 0; Dsw2DiscomposedApplied = false;
        dsw2LightningSpreads.Clear(); dsw2SpiralThrustKnights.Clear();
        dsw2P2HeavyImpact.NumCasts = 0; dsw2P2HeavyImpact.Shape = null;
        dsw2P5HeavyImpact.NumCasts = 0; dsw2P5HeavyImpact.Shape = null;
        dsw2Sotw2LeapsDone = false; dsw2Sotw2RageDone = false; dsw2Sotw2LeftCharge = null; dsw2Sotw2RightCharge = null;
        dsw2Sotw2StackDir = 0f; dsw2Sotw2Spreads.Clear(); dsw2Sotw2ChargeSources.Clear(); Dsw2Sotw2ChargeCasts = 0;
        dsw2P2Conviction1Towers.Clear(); Dsw2P2Towers1Casts = 0;
        dsw2P2Gaze.EnableHints = false; dsw2P2Gaze.Boss = null; dsw2P2Gaze.EyePos = default; dsw2P2Gaze.Activation = default; dsw2P2Gaze.NumCasts = 0;
        dsw2P5Gaze.EnableHints = false; dsw2P5Gaze.Boss = null; dsw2P5Gaze.EyePos = default; dsw2P5Gaze.Activation = default; dsw2P5Gaze.NumCasts = 0;
        dsw2SeverSource = null; dsw2SeverStacks.Clear(); Dsw2SeverCasts = 0;
        dsw2FlareCharges.Clear(); dsw2FlareChargeAngle = 0f; Dsw2FlareCasts = 0;
        dsw2Sotw1HintsInited = false; dsw2Sotw1SeverDir = 0f; dsw2Sotw1ChargeEarly = false;
        Dsw2HiemalStormCasts = 0; dsw2Sotw2Towers1.Clear(); Dsw2Sotw2Towers1Casts = 0; dsw2Sotw2PreyOnTH = false; dsw2Sotw2PreyMask = 0;
        dsw2Sotw2Towers2.Clear(); Dsw2Sotw2Towers2Casts = 0; dsw2Sotw2T2PreyOnTH = false; dsw2Sotw2T2PreyMask = 0; Dsw2Sotw2KbCasts = 0;
        Dsw2DrachenlanceCasts = 0; dsw2GeirskogulPredicted.Clear(); dsw2GnashAoes.Clear(); Dsw2GnashCasts = 0;
        dsw2DiveHaveDir = false; Array.Clear(dsw2DivePlayers); Array.Clear(dsw2DiveOrderMasks); dsw2DiveOrdersWithArrows = 0;
        dsw2DiveTowers.Clear(); dsw2DivePredictedTowers.Clear(); Dsw2DiveJumps = 0; Dsw2DiveCasts = 0;
        dsw2CounterTowers.Clear(); dsw2SoulTethers.Clear(); dsw2SoulTetherPlayers = 0; dsw2SoulTetherInAny = 0; dsw2SoulTetherAct = default; Dsw2SoulTetherCasts = 0;
        Dsw2ResentmentCasts = 0; Dsw2HateboundColorsAssigned = false; dsw2HateOrbs.Clear(); Array.Clear(dsw2HatePlayerColors);
        dsw2MirageTargets.Clear(); dsw2MirageForbidden = 0; dsw2MirageBaiters = 0; Dsw2MirageCasts = 0;
        dsw2P4BrightwingBaits.Clear(); dsw2P4BrightwingForbidden = 0; Dsw2P4BrightwingCasts = 0; dsw2P4SkyblindBaiters = 0; Dsw2HaurchefantAppear = false;
        Dsw2SurrenderCasts = 0; dsw2P5SkywardSpreads.Clear(); dsw2P5SpiralBaits.Clear(); Dsw2P5SpiralCasts = 0;
        dsw2P5LightningTargets = 0; dsw2P5LightningSpreads.Clear(); dsw2P5TwisterPredicted.Clear(); dsw2P5CauterizeTarget = null;
        dsw2P5MercyBaits.Clear(); Dsw2P5MercyCasts = 0; dsw2P5LiquidByCast.Clear(); dsw2P5LiquidByEvent.Clear();
        dsw2P5EmptyPredicted = default; Dsw2P5EmptyCasts = 0; Dsw2P5TwistingDiveCasts = 0;
        dsw2P5Dooms = 0; dsw2P5DeathLightningSpreads.Clear(); Dsw2P5HfKnockbackDone = false;
        Array.Clear(dsw2P5HfAdjPos); Array.Clear(dsw2P5HfIcons); dsw2P5HfBrokenTethers = 0; dsw2P5HfDooms = 0; dsw2P5HfCleanses.Clear(); dsw2P5HfRelSouth = default; Dsw2P5HfCasts = 0;
        dsw2P6AkhAfahStacks.Clear(); Dsw2P6AkhAfahDone = false; dsw2P6HallowedWingsAoe = null; Dsw2P6HallowedWingsCasts = 0;
        dsw2P6CauterizeNAoe = null; dsw2P6Plume1Caster = null; dsw2P6Plume1Far = false; dsw2P6Plume2Caster = null; dsw2P6Plume2Far = false;
        dsw2P6Plume1Baits.Clear(); dsw2P6WyrmAllowIntersect = false;
        dsw2P6HotWingTailAoes.Clear(); Dsw2P6HotWingTailCasts = 0; dsw2P6VowSpreads.Clear(); dsw2P6VowStacks.Clear();
        dsw2P6VowHolder = null; dsw2P6VowExpiration = default; Array.Clear(dsw2P6AtonementExpiration); Dsw2P6VowProgress = 0;
        dsw2P6TouchdownAoes = []; Dsw2P6TouchdownCasts = 0; dsw2P6TouchdownNidhogg = null; dsw2P6TouchdownHraesvelgr = null;
        dsw2P6Boiling = 0; dsw2P6Freezing = 0; Array.Clear(dsw2P6PyreticStay); Dsw2P6EnrageActive = false; dsw2P7PhaseChanged = false;
        dsw2P6WrothAoes.Clear(); dsw2P6WrothStartSpot = default; Dsw2P6WrothCasts = 0; dsw2P6AkhMornStacks.Clear(); Dsw2P6AkhMornCount = 0;
        dsw2P6FlameStacks.Clear(); dsw2P6FlameSpreads.Clear(); dsw2P6VoidzonesNorth = false;
        Array.Clear(dsw2P6WyrmDragons); dsw2P6WyrmGlows = 0; Array.Clear(dsw2P6WyrmTetheredTo); dsw2P6WyrmTooClose = 0; dsw2P6WyrmBaits.Clear(); Dsw2P6WyrmCasts = 0;
        dsw2P6WyrmSharedTb.Source = null; dsw2P6WyrmSharedTb.Target = null; dsw2P6WyrmSharedTb.Activation = default; dsw2P6WyrmSoloBaits.Clear(); Dsw2P6SwirlingCasts = 0;
        Dsw2P7ShockwaveCasts = 0; Dsw2P7AltEndCasts = 0; dsw2P7AkhMornsTowers.Clear(); Dsw2P7AkhMornsCasts = 0;
        dsw2P7Exaflares.Clear(); Dsw2P7ExaflareCasts = 0; dsw2P7FlamesIceAoe = null; Dsw2P7FlamesIceCasts = 0;
        dsw2P7Gigaflares.Clear(); Dsw2P7GigaflareCasts = 0; dsw2P7MornAfahTowers.Clear(); Dsw2P7MornAfahCasts = 0;
        dsw2P7TrinityBaits.Clear(); Dsw2P7TrinityCasts = 0;
    }

    private void ClearDsw2Component(string name)
    {
        switch (name)
        {
            case "P2AscalonsMercyConcealed": Dsw2AscalonsMercyCasts = 0; break;
            case "AscalonMight": Dsw2AscalonMightCasts = 0; break;
            case "P2BroadSwing": dsw2BroadSwingAoes.Clear(); Dsw2BroadSwingCasts = 0; break;
            case "P2UltimateEnd": Dsw2UltimateEndCasts = 0; break;
            case "P2Discomposed": Dsw2DiscomposedApplied = false; break;
            case "P2StrengthOfTheWard1LightningStorm": dsw2LightningSpreads.Clear(); break;
            case "P2StrengthOfTheWard1SpiralThrust": dsw2SpiralThrustKnights.Clear(); break;
            case "P2StrengthOfTheWard1HeavyImpact": dsw2P2HeavyImpact.NumCasts = 0; dsw2P2HeavyImpact.Shape = null; break;
            case "P2StrengthOfTheWard2SpreadStack": dsw2Sotw2LeapsDone = false; dsw2Sotw2RageDone = false; dsw2Sotw2LeftCharge = null; dsw2Sotw2RightCharge = null; dsw2Sotw2Spreads.Clear(); break;
            case "P2StrengthOfTheWard2Charges": dsw2Sotw2ChargeSources.Clear(); Dsw2Sotw2ChargeCasts = 0; break;
            case "P2StrengthOfTheWard2Towers": dsw2P2Conviction1Towers.Clear(); Dsw2P2Towers1Casts = 0; break;
            case "P2SanctityOfTheWard1Gaze": dsw2P2Gaze.EnableHints = false; dsw2P2Gaze.Boss = null; dsw2P2Gaze.EyePos = default; dsw2P2Gaze.Activation = default; dsw2P2Gaze.NumCasts = 0; break;
            case "P2SanctityOfTheWard1Sever": dsw2SeverSource = null; dsw2SeverStacks.Clear(); Dsw2SeverCasts = 0; break;
            case "P2SanctityOfTheWard1Flares": dsw2FlareCharges.Clear(); dsw2FlareChargeAngle = 0f; Dsw2FlareCasts = 0; break;
            case "P2SanctityOfTheWard1Hints": dsw2Sotw1HintsInited = false; dsw2Sotw1SeverDir = 0f; dsw2Sotw1ChargeEarly = false; break;
            case "P2SanctityOfTheWard2HiemalStorm": Dsw2HiemalStormCasts = 0; break;
            case "P2SanctityOfTheWard2Towers1": dsw2Sotw2Towers1.Clear(); Dsw2Sotw2Towers1Casts = 0; dsw2Sotw2PreyOnTH = false; dsw2Sotw2PreyMask = 0; break;
            case "P2SanctityOfTheWard2Towers2": dsw2Sotw2Towers2.Clear(); Dsw2Sotw2Towers2Casts = 0; dsw2Sotw2T2PreyOnTH = false; dsw2Sotw2T2PreyMask = 0; break;
            case "P2SanctityOfTheWard2Knockback": Dsw2Sotw2KbCasts = 0; break;
            case "P3Drachenlance": Dsw2DrachenlanceCasts = 0; break;
            case "P3Geirskogul": dsw2GeirskogulPredicted.Clear(); break;
            case "P3GnashAndLash": dsw2GnashAoes.Clear(); Dsw2GnashCasts = 0; break;
            case "P3DiveFromGrace": dsw2DiveHaveDir = false; Array.Clear(dsw2DivePlayers); Array.Clear(dsw2DiveOrderMasks); dsw2DiveOrdersWithArrows = 0; dsw2DiveTowers.Clear(); dsw2DivePredictedTowers.Clear(); Dsw2DiveJumps = 0; Dsw2DiveCasts = 0; break;
            case "P3DarkdragonDiveCounter": dsw2CounterTowers.Clear(); break;
            case "P3SoulTether": dsw2SoulTethers.Clear(); dsw2SoulTetherPlayers = 0; dsw2SoulTetherInAny = 0; dsw2SoulTetherAct = default; Dsw2SoulTetherCasts = 0; break;
            case "P4Resentment": Dsw2ResentmentCasts = 0; break;
            case "P4Hatebound": Dsw2HateboundColorsAssigned = false; dsw2HateOrbs.Clear(); Array.Clear(dsw2HatePlayerColors); break;
            case "P4MirageDive": dsw2MirageTargets.Clear(); dsw2MirageForbidden = 0; dsw2MirageBaiters = 0; Dsw2MirageCasts = 0; break;
            case "P4IntermissionBrightwing": dsw2P4BrightwingBaits.Clear(); dsw2P4BrightwingForbidden = 0; Dsw2P4BrightwingCasts = 0; break;
            case "P4IntermissionSkyblindBait": dsw2P4SkyblindBaiters = 0; break;
            case "P4Haurchefant": Dsw2HaurchefantAppear = false; break;
            case "P5Surrender": Dsw2SurrenderCasts = 0; break;
            case "P5WrathOfTheHeavensSkywardLeap": dsw2P5SkywardSpreads.Clear(); break;
            case "P5WrathOfTheHeavensSpiralPierce": dsw2P5SpiralBaits.Clear(); Dsw2P5SpiralCasts = 0; break;
            case "P5TwistingDive": Dsw2P5TwistingDiveCasts = 0; break;
            case "P5WrathOfTheHeavensChainLightning": dsw2P5LightningTargets = 0; dsw2P5LightningSpreads.Clear(); break;
            case "P5WrathOfTheHeavensTwister": dsw2P5TwisterPredicted.Clear(); break;
            case "P5WrathOfTheHeavensCauterizeBait": dsw2P5CauterizeTarget = null; break;
            case "P5WrathOfTheHeavensAscalonsMercyRevealed": dsw2P5MercyBaits.Clear(); Dsw2P5MercyCasts = 0; break;
            case "P5WrathOfTheHeavensLiquidHeaven": dsw2P5LiquidByCast.Clear(); dsw2P5LiquidByEvent.Clear(); break;
            case "P5WrathOfTheHeavensEmptyDimension": dsw2P5EmptyPredicted = default; Dsw2P5EmptyCasts = 0; break;
            case "P5DeathOfTheHeavensHeavyImpact": dsw2P5HeavyImpact.NumCasts = 0; dsw2P5HeavyImpact.Shape = null; break;
            case "P5DeathOfTheHeavensGaze": dsw2P5Gaze.EnableHints = false; dsw2P5Gaze.Boss = null; dsw2P5Gaze.EyePos = default; dsw2P5Gaze.Activation = default; dsw2P5Gaze.NumCasts = 0; break;
            case "P5DeathOfTheHeavensDooms": dsw2P5Dooms = 0; break;
            case "P5DeathOfTheHeavensLightningStorm": dsw2P5DeathLightningSpreads.Clear(); break;
            case "P5DeathOfTheHeavensHeavensflame": Dsw2P5HfKnockbackDone = false; Array.Clear(dsw2P5HfAdjPos); Array.Clear(dsw2P5HfIcons); dsw2P5HfBrokenTethers = 0; dsw2P5HfDooms = 0; dsw2P5HfCleanses.Clear(); dsw2P5HfRelSouth = default; Dsw2P5HfCasts = 0; break;
            case "P6AkhAfah": dsw2P6AkhAfahStacks.Clear(); Dsw2P6AkhAfahDone = false; break;
            case "P6HallowedWings": dsw2P6HallowedWingsAoe = null; Dsw2P6HallowedWingsCasts = 0; break;
            case "P6CauterizeN": dsw2P6CauterizeNAoe = null; break;
            case "P6HallowedPlume1": dsw2P6Plume1Caster = null; dsw2P6Plume1Far = false; dsw2P6Plume1Baits.Clear(); break;
            case "P6HallowedPlume2": dsw2P6Plume2Caster = null; dsw2P6Plume2Far = false; break;
            case "P6HotWingTail": dsw2P6HotWingTailAoes.Clear(); Dsw2P6HotWingTailCasts = 0; break;
            case "P6MortalVow": dsw2P6VowSpreads.Clear(); dsw2P6VowStacks.Clear(); dsw2P6VowHolder = null; dsw2P6VowExpiration = default; Array.Clear(dsw2P6AtonementExpiration); Dsw2P6VowProgress = 0; break;
            case "P6Touchdown": dsw2P6TouchdownAoes = []; Dsw2P6TouchdownCasts = 0; break;
            case "P6TouchdownCauterize": dsw2P6TouchdownNidhogg = null; dsw2P6TouchdownHraesvelgr = null; dsw2P6Boiling = 0; dsw2P6Freezing = 0; break;
            case "P6TouchdownPyretic": Array.Clear(dsw2P6PyreticStay); break;
            case "P6Enrage": Dsw2P6EnrageActive = false; break;
            case "P7PhaseChange": dsw2P7PhaseChanged = false; break;
            case "P6WrothFlames": dsw2P6WrothAoes.Clear(); dsw2P6WrothStartSpot = default; Dsw2P6WrothCasts = 0; break;
            case "P6AkhMorn": dsw2P6AkhMornStacks.Clear(); Dsw2P6AkhMornCount = 0; break;
            case "P6SpreadingEntangledFlames": dsw2P6FlameStacks.Clear(); dsw2P6FlameSpreads.Clear(); dsw2P6VoidzonesNorth = false; break;
            case "P6Wyrmsbreath1":
            case "P6Wyrmsbreath2": Array.Clear(dsw2P6WyrmDragons); dsw2P6WyrmGlows = 0; Array.Clear(dsw2P6WyrmTetheredTo); dsw2P6WyrmTooClose = 0; dsw2P6WyrmBaits.Clear(); dsw2P6WyrmAllowIntersect = false; Dsw2P6WyrmCasts = 0; break;
            case "P6WyrmsbreathTankbusterShared": dsw2P6WyrmSharedTb.Source = null; dsw2P6WyrmSharedTb.Target = null; dsw2P6WyrmSharedTb.Activation = default; break;
            case "P6WyrmsbreathTankbusterSolo": dsw2P6WyrmSoloBaits.Clear(); break;
            case "P6SwirlingBlizzard": Dsw2P6SwirlingCasts = 0; break;
            case "P7Shockwave": Dsw2P7ShockwaveCasts = 0; break;
            case "P7AlternativeEnd": Dsw2P7AltEndCasts = 0; break;
            case "P7AkhMornsEdge": dsw2P7AkhMornsTowers.Clear(); Dsw2P7AkhMornsCasts = 0; break;
            case "P7ExaflaresEdge": dsw2P7Exaflares.Clear(); Dsw2P7ExaflareCasts = 0; break;
            case "P7FlamesIceOfAscalon": dsw2P7FlamesIceAoe = null; Dsw2P7FlamesIceCasts = 0; break;
            case "P7GigaflaresEdge": dsw2P7Gigaflares.Clear(); Dsw2P7GigaflareCasts = 0; break;
            case "P7MornAfahsEdge": dsw2P7MornAfahTowers.Clear(); Dsw2P7MornAfahCasts = 0; break;
            case "P7Trinity": dsw2P7TrinityBaits.Clear(); Dsw2P7TrinityCasts = 0; break;
        }
    }

    private void ActivateDsw2Rule(BozjaRule rule, string name)
    {
        switch (name)
        {
            case "P2StrengthOfTheWard1LightningStorm":
            case "P5DeathOfTheHeavensLightningStorm":
                var target = name == "P2StrengthOfTheWard1LightningStorm" ? dsw2LightningSpreads : dsw2P5DeathLightningSpreads;
                foreach (var (_, p) in SbExLivingParty(true))
                    target.Add(new(p, 5f, default));
                break;
            case "P2StrengthOfTheWard2SpreadStack":
                var c1 = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3139u);
                var c2 = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x313Au);
                if (c1 != null && c2 != null)
                {
                    var o1 = c1.Actor.Position - EndwalkerUltimateCatalog.DSW1Center;
                    var o2 = c2.Actor.Position - EndwalkerUltimateCatalog.DSW1Center;
                    var toStack = -(o1 + o2);
                    var orthoL = SbExOrthoL(toStack);
                    (dsw2Sotw2LeftCharge, dsw2Sotw2RightCharge) = (orthoL.X * o1.X + orthoL.Z * o1.Z > 0f) ? (c1, c2) : (c2, c1);
                    dsw2Sotw2StackDir = SbExAngleFromDirection(toStack.X, toStack.Z);
                }
                break;
            case "P2StrengthOfTheWard2Charges":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid is 0x3139u or 0x313Au)
                        dsw2Sotw2ChargeSources.Add(a);
                break;
            case "P2SanctityOfTheWard1Gaze":
                dsw2P2Gaze.EnableHints = true;
                break;
            case "P2SanctityOfTheWard1Sever":
                dsw2SeverSource = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3130u);
                break;
            case "P4Hatebound":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid is 0x313Fu or 0x3140u)
                        dsw2HateOrbs.Add((a, a.Actor.Oid == 0x313Fu ? 2 : 1, false));
                break;
            case "P5WrathOfTheHeavensTwister":
                foreach (var (_, p) in SbExLivingParty(false))
                    dsw2P5TwisterPredicted.Add(p.Actor.Position);
                break;
            case "P5WrathOfTheHeavensAscalonsMercyRevealed":
                if (dsw2BossP5 != null)
                {
                    DateTime act = default;
                    foreach (var (_, p) in SbExLivingParty(false))
                        dsw2P5MercyBaits.Add(new(dsw2BossP5, p, EndwalkerUltimateCatalog.Dsw2MercyCone, act));
                }
                break;
            case "P6CauterizeN":
                var n6 = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3144u);
                if (n6 != null)
                    dsw2P6CauterizeNAoe = EwExMakeCast(rule, n6, EndwalkerUltimateCatalog.Dsw2Cauterize6Rect, SbExQuantized(n6.Actor.Position), n6.Actor.Rotation, Now.AddSeconds(8.6d));
                break;
            case "P6MortalVow":
                foreach (var (_, p) in SbExLivingParty(true))
                    if (!AlthykTank(p) && !EwExHealer(p))
                        dsw2P6VowSpreads.Add(new(p, 5f, default));
                break;
            case "P6WrothFlames":
                var h6 = dsw2HraesvelgrP6 ?? Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3145u);
                if (h6 != null)
                {
                    dsw2P6WrothAoes.Add(EwExMakeCast(rule, h6, EndwalkerUltimateCatalog.Dsw2Cauterize6Rect, SbExQuantized(h6.Actor.Position), h6.Actor.Rotation, Now.AddSeconds(8.1d)));
                    dsw2P6WrothStartSpot = new(h6.Actor.Position.X < 95f ? 120f : 80f, 0f, dsw2P6WrothStartSpot.Z);
                }
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid == 0x33B6u)
                        Dsw2WrothAddScarletPrice(rule, a);
                break;
            case "P6SpreadingEntangledFlames":
                dsw2P6VoidzonesNorth = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EB683u).Sum(a => a.Actor.Position.Z - EndwalkerUltimateCatalog.DSW1Center.Z) < 0f;
                break;
            case "P6Wyrmsbreath1":
                dsw2P6WyrmAllowIntersect = true;
                break;
            case "P6Wyrmsbreath2":
                dsw2P6WyrmAllowIntersect = false;
                break;
            case "P6Touchdown":
                var actTd = Now.AddSeconds(7d);
                dsw2P6TouchdownAoes =
                [
                    EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.Dsw2Circle20, SbExQuantized(EndwalkerUltimateCatalog.DSW1Center), 0f, actTd),
                    EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.Dsw2Circle20, SbExQuantized(EndwalkerUltimateCatalog.DSW1Center + new Vector3(0f, 0f, 25f)), 0f, actTd),
                ];
                break;
            case "P7Trinity":
                UpdateDsw2Trinity();
                break;
        }
    }

    internal void ShowDsw2ChainLightningSpreads(double delay)
    {
        if (!SbUltHas("P5WrathOfTheHeavensChainLightning")) return;
        var act = Now.AddSeconds(delay);
        dsw2P5LightningSpreads.Clear();
        foreach (var (slot, p) in SbExLivingParty(true))
            if (slot is >= 0 and < 64 && (dsw2P5LightningTargets & (1UL << slot)) != 0)
                dsw2P5LightningSpreads.Add(new(p, 5f, act));
    }

    internal void EnableDsw2P5GazeHints() => dsw2P5Gaze.EnableHints = true;

    internal void ShowDsw2MortalVowNextPass()
    {
        if (dsw2P6VowHolder == null) return;
        ulong forbidden = 0;
        foreach (var (slot, _) in SbExLivingParty(true))
            if (slot is >= 0 and < 64 && dsw2P6AtonementExpiration[slot] < dsw2P6VowExpiration)
                forbidden |= 1UL << slot;
        dsw2P6VowStacks.Add(new(dsw2P6VowHolder, 5f, dsw2P6VowExpiration, 2, 2, forbidden));
    }

    private void Dsw2WrothAddScarletPrice(BozjaRule rule, BozjaActor actor)
    {
        if (dsw2P6WrothAoes.Count == 4)
            dsw2P6WrothStartSpot = new(dsw2P6WrothStartSpot.X, 0f, actor.Actor.Position.Z < EndwalkerUltimateCatalog.DSW1Center.Z ? 120f : 80f);
        var delay = dsw2P6WrothAoes.Count switch { < 4 => 8.7d, < 7 => 9.7d, _ => 6.9d };
        dsw2P6WrothAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.Dsw2FlameBlastCross, SbExQuantized(actor.Actor.Position), 0f, Now.AddSeconds(delay)));
    }

    private void UpdateDSW2()
    {
        void RefreshPhaseActors()
        {
            switch (StormbloodUltimatePhase)
            {
                case 0: dsw2ArenaFeatures ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1EA1A1u); break;
                case 1: dsw2BossP3 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x313Du); break;
                case 2:
                    dsw2LeftEye ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3141u);
                    dsw2RightEye ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3142u);
                    dsw2NidhoggP4 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3147u);
                    break;
                case 3:
                    dsw2SerCharibert ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x313Bu);
                    dsw2Spear ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x2E22u);
                    break;
                case 4:
                    dsw2BossP5 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3143u);
                    dsw2SerCharibert ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x313Bu);
                    break;
                case 5:
                    dsw2NidhoggP6 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3144u);
                    dsw2HraesvelgrP6 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3145u);
                    break;
                case 6: dsw2BossP7 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3148u); break;
            }
        }

        while (Active)
        {
            RefreshPhaseActors();
            var transition = StormbloodUltimatePhase switch
            {
                0 => Dsw2IsReset || Primary?.Actor.Dead == true,
                1 => Dsw2IsReset || Dsw2DeadOrDestroyed(dsw2BossP3),
                2 => Dsw2IsReset || (Dsw2DeadOrDestroyed(dsw2LeftEye) && Dsw2DeadOrDestroyed(dsw2RightEye) && Dsw2DeadOrDestroyed(dsw2NidhoggP4)),
                3 => Dsw2IsResetOrRewindFailed || Dsw2DeadOrDestroyed(dsw2Spear),
                4 => Dsw2IsResetOrRewindFailed || Dsw2SurrenderCasts > 0,
                5 => Dsw2IsResetOrRewindFailed || dsw2P7PhaseChanged,
                6 => Dsw2IsResetOrRewindFailed || Dsw2DeadOrDestroyed(dsw2BossP7),
                _ => false,
            };
            if (!transition) break;
            var oldPhase = StormbloodUltimatePhase;
            StormbloodUltimateTimeline?.Stop();
            foreach (var r in sbUltActiveRules.ToArray())
                DeactivateStormbloodUltimateRule(r.Component);
            if (oldPhase == 6)
            {
                Active = false;
                Completed = true;
                return;
            }
            if (oldPhase is 0 or 4)
            {
                Arena = EndwalkerUltimateCatalog.DSW1ArenaSquare22;
                sbUltSampleRadius = 22f;
            }
            else if (oldPhase == 2)
            {
                Arena = EndwalkerUltimateCatalog.DSW2ArenaCircle21;
                sbUltSampleRadius = 21f;
            }
            StormbloodUltimatePhase = oldPhase + 1;
            StormbloodUltimateTimeline = new(this);
            StormbloodUltimateTimeline.Begin();
        }

        RefreshPhaseActors();
        StormbloodUltimateTimeline?.Update();
        // Component Updates
        if (SbUltHas("P2SanctityOfTheWard1Hints") && !dsw2Sotw1HintsInited && dsw2SeverSource != null && dsw2SeverStacks.Count == 2 && dsw2FlareChargeAngle != 0f)
        {
            dsw2Sotw1HintsInited = true;
            dsw2Sotw1SeverDir = SbExAngleFromDirection(dsw2SeverSource.Actor.Position.X - EndwalkerUltimateCatalog.DSW1Center.X, dsw2SeverSource.Actor.Position.Z - EndwalkerUltimateCatalog.DSW1Center.Z);
            var severDirEast = dsw2Sotw1SeverDir < 0f ? dsw2Sotw1SeverDir + MathF.PI : dsw2Sotw1SeverDir;
            var severDiagonalSE = severDirEast < MathF.PI * 0.5f;
            var chargeCW = dsw2FlareChargeAngle < 0f;
            dsw2Sotw1ChargeEarly = severDiagonalSE == chargeCW;
        }
        if (SbUltHas("P3SoulTether"))
        {
            dsw2SoulTetherInAny = 0;
            if (dsw2SoulTethers.Count > 0)
            {
                foreach (var (slot, p) in SbExLivingParty(false))
                {
                    if (slot is < 0 or >= 64) continue;
                    foreach (var (tPlayer, _) in dsw2SoulTethers)
                    {
                        if (!ReferenceEquals(tPlayer, p) && SbExInCircle(p.Actor.Position, tPlayer.Actor.Position, 5f))
                            dsw2SoulTetherInAny |= 1UL << slot;
                    }
                }
            }
        }
        if (SbUltHas("P4IntermissionBrightwing"))
        {
            dsw2P4BrightwingBaits.Clear();
            if (Dsw2P4BrightwingCasts < 8 && dsw2SerCharibert is { Destroyed: false } ch)
            {
                var targets = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, ch.Actor.Position)).Take(2);
                foreach (var (_, t) in targets)
                    dsw2P4BrightwingBaits.Add(new(ch, t, EndwalkerUltimateCatalog.Dsw1BrightwingCone, default));
            }
        }
        if (SbUltHas("P5WrathOfTheHeavensLiquidHeaven") && dsw2P5LiquidByEvent.Count > 0)
        {
            foreach (var s in Actors.Values)
                if (!s.Destroyed && s.Actor.Oid == 0x1EB684u && s.Actor.EventState != 7)
                    dsw2P5LiquidByEvent.RemoveAll(p => SbExInCircle(s.Actor.Position, p.Pos, 2f));
        }
        if (SbUltHas("P5DeathOfTheHeavensHeavensflame"))
        {
            foreach (var (slot, p) in SbExLivingParty(false))
                if (slot is >= 0 and < 64)
                    dsw2P5HfAdjPos[slot] = !Dsw2P5HfKnockbackDone ? UwuKbPoint(p.Actor.Position, EndwalkerUltimateCatalog.DSW1Center, 16f) : p.Actor.Position;
        }
        if (SbUltHas("P6HallowedPlume1"))
            UpdateDsw2PlumeBaits(dsw2P6Plume1Caster, dsw2P6Plume1Far);
        if (SbUltHas("P6HallowedPlume2"))
            UpdateDsw2PlumeBaits(dsw2P6Plume2Caster, dsw2P6Plume2Far);
        if (SbUltHas("P6WyrmsbreathTankbusterShared"))
        {
            dsw2P6WyrmSharedTb.Source = dsw2P6WyrmSharedTb.Target = null;
            if (dsw2P6WyrmGlows == 3u)
            {
                dsw2P6WyrmSharedTb.Source = dsw2P6WyrmDragons[0];
                dsw2P6WyrmSharedTb.Target = Actors.GetValueOrDefault(dsw2P6WyrmSharedTb.Source?.Actor.TargetId ?? 0);
                dsw2P6WyrmSharedTb.Activation = dsw2P6WyrmSharedTb.Source?.Cast != null ? SbUltCastFinish(dsw2P6WyrmSharedTb.Source) : default;
            }
        }
        if (SbUltHas("P6WyrmsbreathTankbusterSolo"))
        {
            dsw2P6WyrmSoloBaits.Clear();
            if (dsw2P6WyrmGlows is 1u or 2u)
            {
                var src = dsw2P6WyrmDragons[dsw2P6WyrmGlows == 1u ? 1 : 0];
                var tgt = Actors.GetValueOrDefault(src?.Actor.TargetId ?? 0);
                if (src != null && tgt != null)
                    dsw2P6WyrmSoloBaits.Add(new(src, tgt, EndwalkerUltimateCatalog.Dsw2Circle15, default));
            }
        }
        if (SbUltHas("P7Trinity"))
            UpdateDsw2Trinity();
    }

    private void UpdateDsw2PlumeBaits(BozjaActor? caster, bool far)
    {
        if (!SbUltHas("P6HallowedPlume1") && !SbUltHas("P6HallowedPlume2")) return;
        dsw2P6Plume1Baits.Clear();
        if (caster == null) return;
        var sorted = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, caster.Actor.Position)).ToArray();
        var targets = far ? sorted.Skip(Math.Max(0, sorted.Length - 2)) : sorted.Take(2);
        foreach (var (_, t) in targets)
            dsw2P6Plume1Baits.Add(new(caster, t, EndwalkerUltimateCatalog.Dsw1Circle10, default));
    }

    private void UpdateDsw2Trinity()
    {
        dsw2P7TrinityBaits.Clear();
        var src = dsw2BossP7 ?? Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3148u);
        if (src == null) return;
        BozjaActor? closestNonTank = null;
        var closestDist = float.MaxValue;
        foreach (var (_, p) in SbExLivingParty(false))
        {
            if (AlthykTank(p))
                dsw2P7TrinityBaits.Add(new(src, p, EndwalkerUltimateCatalog.Dsw1Circle3, default));
            else
            {
                var d = DistanceSquared(p.Actor.Position, src.Actor.Position);
                if (d < closestDist) { closestDist = d; closestNonTank = p; }
            }
        }
        if (closestNonTank != null)
            dsw2P7TrinityBaits.Add(new(src, closestNonTank, EndwalkerUltimateCatalog.Dsw1Circle3, default));
    }

    private void ObserveDsw2ActorCreated(BozjaActor actor)
    {
        switch (actor.Actor.Oid)
        {
            case 0x313Fu when SbUltHas("P4Hatebound"):
                dsw2HateOrbs.Add((actor, 2, false));
                break;
            case 0x3140u when SbUltHas("P4Hatebound"):
                dsw2HateOrbs.Add((actor, 1, false));
                break;
            case 0x1E8910u when SbUltHas("P5WrathOfTheHeavensTwister"):
                for (var i = 0; i < dsw2P5TwisterPredicted.Count; ++i) dsw2P5TwisterPredicted[i] = default;
                break;
            case 0x33B6u when SbUltHas("P6WrothFlames") && SbUltRule("P6WrothFlames") is { } wfRule:
                Dsw2WrothAddScarletPrice(wfRule, actor);
                break;
        }
    }

    private void ObserveDsw2PlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (id == 0x1E43u)
        {
            if (actor.Actor.Oid is 0x3159u or 0x315Au or 0x315Bu && SbUltHas("P2StrengthOfTheWard1SpiralThrust"))
                dsw2SpiralThrustKnights.Add(actor);
            if (actor.Actor.Oid == 0x315Du)
            {
                if (SbUltHas("P2StrengthOfTheWard1HeavyImpact"))
                {
                    dsw2P2HeavyImpact.Shape = EndwalkerUltimateCatalog.Dsw1Circle6;
                    dsw2P2HeavyImpact.Origin = actor.Actor.Position;
                    dsw2P2HeavyImpact.Activation = Now.AddSeconds(8.2d);
                }
                if (SbUltHas("P5DeathOfTheHeavensHeavyImpact"))
                {
                    dsw2P5HeavyImpact.Shape = EndwalkerUltimateCatalog.Dsw1Circle6;
                    dsw2P5HeavyImpact.Origin = actor.Actor.Position;
                    dsw2P5HeavyImpact.Activation = Now.AddSeconds(10.5d);
                }
            }
            if (actor.Actor.Oid == 0x313Au && SbUltHas("P5WrathOfTheHeavensEmptyDimension"))
                dsw2P5EmptyPredicted = actor.Actor.Position;
        }
        else if (id == 0x11D3u && actor.Actor.Oid == 0x333Du && SbUltHas("P4Haurchefant"))
        {
            Dsw2HaurchefantAppear = true;
        }
    }

    private void ObserveDsw2MapEffect(byte index, uint state)
    {
        if (index > 0x07 || state != 0x00020001u) return;
        void ApplyGaze(Dsw2GazeState g, uint bossOid, double delay)
        {
            if (g.Activation == default) g.Activation = Now.AddSeconds(delay);
            g.Boss = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == bossOid);
            var rad = (180f - index * 45f) * (MathF.PI / 180f);
            g.EyePos = EndwalkerUltimateCatalog.DSW1Center + new Vector3(40f * MathF.Sin(rad), 0f, 40f * MathF.Cos(rad));
        }
        if (SbUltHas("P2SanctityOfTheWard1Gaze")) ApplyGaze(dsw2P2Gaze, EndwalkerUltimateCatalog.DSW2PrimaryOid, 9.4d);
        if (SbUltHas("P5DeathOfTheHeavensGaze")) ApplyGaze(dsw2P5Gaze, 0x3143u, 23.5d);
    }

    private void ObserveDsw2Director(uint command, uint param1, uint param2)
    {
        if (!IsDSW2 || !Active || !SbUltHas("P7PhaseChange")) return;
        if (command == 0x80000016u && param1 == 0x01u && param2 == 0x46u)
            dsw2P7PhaseChanged = true;
    }

    private void ObserveDsw2Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        bool Match(string name) => SbUltHas(name) && (onlyRule == null || onlyRule.Component == name);
        if (tether.Id == 84u && Match("P3SoulTether"))
        {
            if (Actors.GetValueOrDefault(tether.Target) is not { } target) return;
            var srcIsPlayer = Party.Any(p => p.EntityId == source.Actor.Id);
            var (player, enemy) = srcIsPlayer ? (source, target) : (target, source);
            var slot = SbExSlot(player);
            if (!lost)
            {
                dsw2SoulTethers.Add((player, enemy));
                if (slot is >= 0 and < 64) dsw2SoulTetherPlayers |= 1UL << slot;
                if (dsw2SoulTetherAct == default) dsw2SoulTetherAct = Now;
            }
            else
            {
                dsw2SoulTethers.Remove((player, enemy));
                if (slot is >= 0 and < 64) dsw2SoulTetherPlayers &= ~(1UL << slot);
            }
        }
        else if (tether.Id == 5u && Match("P5WrathOfTheHeavensSpiralPierce"))
        {
            if (Actors.GetValueOrDefault(tether.Target) is not { } target) return;
            var srcIsPlayer = Party.Any(p => p.EntityId == source.Actor.Id);
            var (player, enemy) = srcIsPlayer ? (source, target) : (target, source);
            if (!lost) dsw2P5SpiralBaits.Add(new(enemy, player, EndwalkerUltimateCatalog.Dsw2SpiralPierceRect, Now));
            else dsw2P5SpiralBaits.RemoveAll(b => ReferenceEquals(b.Source, enemy) && ReferenceEquals(b.Target, player));
        }
        else if (lost && Match("P5DeathOfTheHeavensHeavensflame"))
        {
            var s1 = SbExSlot(source);
            var s2 = Actors.GetValueOrDefault(tether.Target) is { } t ? SbExSlot(t) : -1;
            if (s1 is >= 0 and < 64) dsw2P5HfBrokenTethers |= 1UL << s1;
            if (s2 is >= 0 and < 64) dsw2P5HfBrokenTethers |= 1UL << s2;
        }
        else if (!lost && tether.Id is 194u or 195u or 196u && (Match("P6Wyrmsbreath1") || Match("P6Wyrmsbreath2")))
        {
            var slot = SbExSlot(source);
            var boss = Actors.GetValueOrDefault(tether.Target);
            if (slot is >= 0 and < 64 && boss != null)
            {
                if (dsw2P6WyrmTetheredTo[slot] == null)
                    dsw2P6WyrmBaits.Add(new(boss, source, EndwalkerUltimateCatalog.Dsw2WyrmsbreathBaitCone, default));
                if (tether.Id == 196u) dsw2P6WyrmTooClose |= 1UL << slot;
                else dsw2P6WyrmTooClose &= ~(1UL << slot);
                dsw2P6WyrmTetheredTo[slot] = boss;
            }
        }
    }

    private void ObserveDsw2Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        bool Match(string name) => SbUltHas(name) && (onlyRule == null || onlyRule.Component == name);
        var slot = SbExSlot(actor);
        if (gain)
        {
            switch (status.Id)
            {
                case 2733u when Match("P2Discomposed"):
                    Dsw2DiscomposedApplied = true;
                    break;
                case 562u when Match("P2SanctityOfTheWard2Towers2") && slot is >= 0 and < 64:
                    dsw2Sotw2T2PreyOnTH = !AlthykTank(actor) ? EwExHealer(actor) : true;
                    dsw2Sotw2T2PreyMask |= 1UL << slot;
                    break;
                case 3004u or 3005u or 3006u when Match("P3DiveFromGrace") && slot is >= 0 and < 64:
                    var order = (int)(status.Id - 3003u);
                    dsw2DivePlayers[slot].JumpOrder = order;
                    dsw2DiveOrderMasks[order - 1] |= 1UL << slot;
                    break;
                case 2755u or 2756u or 2757u when Match("P3DiveFromGrace") && slot is >= 0 and < 64:
                    dsw2DiveHaveDir = true;
                    var dir = status.Id == 2757u ? -1 : (status.Id == 2756u ? 1 : 0);
                    dsw2DivePlayers[slot].JumpDirection = dir;
                    var ord = dsw2DivePlayers[slot].JumpOrder;
                    if (dir != 0 && ord > 0)
                    {
                        dsw2DiveOrdersWithArrows |= 1u << ord;
                        for (var i = 0; i < 64; ++i)
                            if ((dsw2DiveOrderMasks[ord - 1] & (1UL << i)) != 0)
                                dsw2DivePlayers[i].AssignedSpot = dsw2DivePlayers[i].JumpDirection + 2;
                    }
                    break;
                case 2775u or 2776u when Match("P4Hatebound") && slot is >= 0 and < 64:
                    Dsw2HateboundColorsAssigned = true;
                    dsw2HatePlayerColors[slot] = status.Id == 2775u ? 1 : 2;
                    if (status.Id == 2775u && Match("P4MirageDive")) dsw2MirageBaiters |= 1UL << slot;
                    break;
                case 2775u when Match("P4MirageDive") && slot is >= 0 and < 64:
                    dsw2MirageBaiters |= 1UL << slot;
                    break;
                case 2661u when Match("P4IntermissionSkyblindBait") && slot is >= 0 and < 64:
                    dsw2P4SkyblindBaiters |= 1UL << slot;
                    break;
                case 2976u when Match("P5DeathOfTheHeavensHeavensflame") && slot is >= 0 and < 64:
                    dsw2P5HfDooms |= 1UL << slot;
                    break;
                case 2896u when Match("P6MortalVow"):
                    dsw2P6VowHolder = actor;
                    dsw2P6VowExpiration = status.ExpiresAt;
                    break;
                case 2897u when Match("P6MortalVow") && slot is >= 0 and < 64:
                    dsw2P6AtonementExpiration[slot] = status.ExpiresAt;
                    break;
                case 2758u when Match("P6SpreadingEntangledFlames"):
                    dsw2P6FlameSpreads.Add(new(actor, 5f, default));
                    break;
                case 2759u when Match("P6SpreadingEntangledFlames"):
                    dsw2P6FlameStacks.Add(new(actor, 4f, default, 2, int.MaxValue, 0));
                    break;
                case 2898u:
                    if (Match("P6TouchdownCauterize") && slot is >= 0 and < 64) dsw2P6Boiling |= 1UL << slot;
                    if (Match("P6TouchdownPyretic") && slot is >= 0 and < 64) dsw2P6PyreticStay[slot] = status.ExpiresAt;
                    break;
                case 2899u when Match("P6TouchdownCauterize") && slot is >= 0 and < 64:
                    dsw2P6Freezing |= 1UL << slot;
                    break;
                case 2056u when Match("P7FlamesIceOfAscalon") && actor.Actor.Oid == 0x3148u:
                    var rule = SbUltRule("P7FlamesIceOfAscalon")!;
                    var shape = status.Param == 0x12B ? EndwalkerUltimateCatalog.Dsw2Donut8_50 : EndwalkerUltimateCatalog.Dsw2Circle8;
                    dsw2P7FlamesIceAoe = EwExMakeCast(rule, actor, shape, actor.Actor.Position, 0f, Now.AddSeconds(6.2d));
                    break;
            }
        }
        else
        {
            switch (status.Id)
            {
                case 2775u when Match("P4MirageDive") && slot is >= 0 and < 64:
                    dsw2MirageBaiters &= ~(1UL << slot);
                    break;
                case 2661u when Match("P4IntermissionSkyblindBait") && slot is >= 0 and < 64:
                    dsw2P4SkyblindBaiters &= ~(1UL << slot);
                    break;
                case 2896u when Match("P6MortalVow") && ReferenceEquals(dsw2P6VowHolder, actor):
                    dsw2P6VowHolder = null;
                    break;
                case 2897u when Match("P6MortalVow") && slot is >= 0 and < 64:
                    dsw2P6AtonementExpiration[slot] = default;
                    break;
                case 960u when Match("P6TouchdownPyretic") && slot is >= 0 and < 64:
                    dsw2P6PyreticStay[slot] = default;
                    break;
            }
        }
    }

    private void ObserveDsw2Icon(BozjaActor actor, uint icon, ulong target)
    {
        var slot = SbExSlot(actor);
        switch (icon)
        {
            case 330u when SbUltHas("P2StrengthOfTheWard2SpreadStack"):
                dsw2Sotw2Spreads.Add(new(actor, 24f, default));
                break;
            case 50u when SbUltHas("P2SanctityOfTheWard1Sever"):
                dsw2SeverStacks.Insert(0, new(actor, 6f, default, 4, int.MaxValue, 0));
                Dsw2InitSotw1Flares();
                break;
            case 51u when SbUltHas("P2SanctityOfTheWard1Sever"):
                dsw2SeverStacks.Add(new(actor, 6f, default, 4, int.MaxValue, 0));
                break;
            case 285u when SbUltHas("P2SanctityOfTheWard2Towers1") && slot is >= 0 and < 64:
                dsw2Sotw2PreyOnTH = AlthykTank(actor) || EwExHealer(actor);
                dsw2Sotw2PreyMask |= 1UL << slot;
                break;
            case 14u when SbUltHas("P5WrathOfTheHeavensSkywardLeap"):
                dsw2P5SkywardSpreads.Add(new(actor, 24f, Now.AddSeconds(6.4d)));
                break;
            case 20u when SbUltHas("P5WrathOfTheHeavensCauterizeBait"):
                dsw2P5CauterizeTarget = actor;
                break;
            case 281u or 282u or 283u or 284u when SbUltHas("P5DeathOfTheHeavensHeavensflame") && slot is >= 0 and < 64:
                dsw2P5HfIcons[slot] = icon switch { 281u => 1, 282u => 2, 284u => 3, 283u => 4, _ => 0 };
                break;
        }
    }

    private void Dsw2InitSotw1Flares()
    {
        if (!SbUltHas("P2SanctityOfTheWard1Flares") || dsw2FlareCharges.Count >= 2) return;
        void AddKnight(uint oid)
        {
            var actor = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == oid);
            if (actor == null) return;
            var pos = actor.Actor.Position;
            if (MathF.Abs(pos.Z - EndwalkerUltimateCatalog.DSW1Center.Z) > 1f || MathF.Abs(MathF.Abs(pos.X - EndwalkerUltimateCatalog.DSW1Center.X) - 5f) > 1f)
                return;
            var right = pos.X > EndwalkerUltimateCatalog.DSW1Center.X;
            var facingSouth = MathF.Abs(actor.Actor.Rotation) < 0.1f;
            var cw = right == facingSouth;
            var info = new Dsw2FlareChargeInfo(actor);
            var firstDir = actor.Actor.Rotation;
            var angleBetween = (cw ? -1f : 1f) * (112.5f * (MathF.PI / 180f));
            Vector3 PosAt(float dir) => EndwalkerUltimateCatalog.DSW1Center + new Vector3(21f * MathF.Sin(dir), 0f, 21f * MathF.Cos(dir));
            var p0 = pos;
            var p1 = PosAt(firstDir);
            var p2 = PosAt(firstDir + angleBetween);
            var p3 = PosAt(firstDir + angleBetween * 2f);
            void AddCharge(Vector3 from, Vector3 to)
            {
                var d = to - from;
                var len = MathF.Sqrt(d.X * d.X + d.Z * d.Z);
                info.ChargeAoes.Add((RayRectangleTemplate.Symmetric(6f, len), from, SbExAngleFromDirection(d.X, d.Z)));
            }
            AddCharge(p0, p1);
            AddCharge(p1, p2);
            AddCharge(p2, p3);
            info.Spheres.Add(p0);
            info.Spheres.Add(Vector3.Lerp(p0, p1, 0.5f));
            info.Spheres.Add(p1);
            info.Spheres.Add(Vector3.Lerp(p1, p2, 1f / 3f));
            info.Spheres.Add(Vector3.Lerp(p1, p2, 2f / 3f));
            info.Spheres.Add(p2);
            info.Spheres.Add(Vector3.Lerp(p2, p3, 1f / 3f));
            info.Spheres.Add(Vector3.Lerp(p2, p3, 2f / 3f));
            info.Spheres.Add(p3);
            dsw2FlareCharges.Add(info);
            dsw2FlareChargeAngle = angleBetween;
        }
        AddKnight(0x3139u);
        AddKnight(0x313Au);
    }

    private bool StartDsw2(BozjaActor actor, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule) || actor.Cast is not { } spell)
            return true;

        switch (rule.Component)
        {
            case "P2AscalonsMercyConcealed" when spell.ActionId == 25545u:
            case "P2StrengthOfTheWard2Voidzones" when spell.ActionId == 25564u:
            case "P2SanctityOfTheWard2HeavensStakeCircles" when spell.ActionId == 28591u:
            case "P2SanctityOfTheWard2HeavensStakeDonut" when spell.ActionId == 28592u:
            case "P3Drachenlance" when spell.ActionId == 26380u:
            case "P4IntermissionSkyblind" when spell.ActionId == 25370u:
            case "P5TwistingDive" when spell.ActionId == 27531u:
            case "P5Cauterize" when spell.ActionId is 27533u or 27534u:
            case "P5WrathOfTheHeavensAltarFlare" when spell.ActionId == 25573u:
            case "P5SpearOfTheFury" when spell.ActionId == 27539u:
            case "P6SwirlingBlizzard" when spell.ActionId == 27960u:
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "P5WrathOfTheHeavensEmptyDimension" when spell.ActionId == 25306u:
                Casts.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.Dsw1Donut6_70, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "P2StrengthOfTheWard2Towers" when spell.ActionId == 25567u:
                ulong tankForbidden = 0;
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && AlthykTank(p)) tankForbidden |= 1UL << s;
                dsw2P2Conviction1Towers.Add(new(spell.Location, 3f, 1, 1, tankForbidden, default));
                return true;
            case "P2SanctityOfTheWard2Towers1" when spell.ActionId == 29564u:
                dsw2Sotw2Towers1.Add(new(spell.Location, 3f, 1, 1, 0, SbUltCastFinish(actor)));
                return true;
            case "P2SanctityOfTheWard2Towers2" when spell.ActionId == 28651u:
                dsw2Sotw2Towers2.Add(new(spell.Location, 3f, 1, 1, 0, default));
                return true;
            case "P2SanctityOfTheWard2Knockback" when spell.ActionId == 25308u:
                Casts.Add(new(++serial, rule, actor, spell.Location, 0f, SbUltCastFinish(actor)));
                return true;
            case "P2BroadSwing" when spell.ActionId is 25536u or 25537u:
                var rotOff = (spell.ActionId == 25536u ? -60f : 60f) * (MathF.PI / 180f);
                var baseRot = spell.Rotation ?? actor.Actor.Rotation;
                dsw2BroadSwingAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.Dsw1SlashCone, spell.Location, baseRot + rotOff, SbUltCastFinish(actor, 0.8d)));
                dsw2BroadSwingAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.Dsw1SlashCone, spell.Location, baseRot - rotOff, SbUltCastFinish(actor, 1.8d)));
                dsw2BroadSwingAoes.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.Dsw1SlashCone, spell.Location, baseRot + MathF.PI, SbUltCastFinish(actor, 2.8d)));
                return true;
            case "P3Geirskogul" when spell.ActionId == 26378u:
                dsw2GeirskogulPredicted.Clear();
                Casts.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.Dsw2GeirskogulRect, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "P3GnashAndLash" when spell.ActionId is 26386u or 26387u:
                dsw2GnashAoes.Clear();
                var isGnashFirst = spell.ActionId == 26386u;
                dsw2GnashAoes.Add(EwExMakeCast(rule, actor, isGnashFirst ? EndwalkerUltimateCatalog.Dsw2Circle8 : EndwalkerUltimateCatalog.Dsw2Donut8_40, spell.Location, 0f, Now.AddSeconds(3.7d)));
                dsw2GnashAoes.Add(EwExMakeCast(rule, actor, isGnashFirst ? EndwalkerUltimateCatalog.Dsw2Donut8_40 : EndwalkerUltimateCatalog.Dsw2Circle8, spell.Location, 0f, Now.AddSeconds(6.8d)));
                return true;
            case "P3DiveFromGrace" when spell.ActionId == 26385u:
                dsw2DivePredictedTowers.Clear();
                dsw2DiveTowers.Add(Dsw2CreateDiveTower(actor.Actor.Position, default));
                return true;
            case "P3DarkdragonDiveCounter" when spell.ActionId is 26391u or 26392u or 26393u or 26394u:
                var soakers = (int)(spell.ActionId - 26390u);
                dsw2CounterTowers.Add(new(spell.Location, 5f, soakers, soakers, 0, default));
                return true;
            case "P5WrathOfTheHeavensLiquidHeaven" when spell.ActionId == 27537u:
                dsw2P5LiquidByCast.Add(actor);
                return true;
            case "P5DeathOfTheHeavensHeavensflame" when spell.ActionId == 27542u:
                dsw2P5HfCleanses.Add(spell.Location);
                dsw2P5HfRelSouth += spell.Location - EndwalkerUltimateCatalog.DSW1Center;
                return true;
            case "P6AkhAfah" when spell.ActionId == 27971u:
                foreach (var (_, p) in SbExLivingParty(true))
                    if (EwExHealer(p))
                        dsw2P6AkhAfahStacks.Add(new(p, 4f, default, 4, int.MaxValue, 0));
                return true;
            case "P6HallowedWings" when spell.ActionId is 27939u or 27940u or 27942u or 27943u:
                var off = spell.ActionId is 27939u or 27940u ? 11f : -11f;
                var rot = spell.Rotation ?? actor.Actor.Rotation;
                var orthoL = SbExOrthoL(new(MathF.Sin(rot), 0f, MathF.Cos(rot)));
                var hwOrigin = actor.Actor.Position + off * orthoL;
                dsw2P6HallowedWingsAoe = EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.Dsw2HallowedWingsRect, SbExQuantized(hwOrigin), rot, SbUltCastFinish(actor, 0.8d));
                return true;
            case "P6HallowedPlume1" when spell.ActionId is 27939u or 27940u or 27942u or 27943u:
                dsw2P6Plume1Caster = actor;
                dsw2P6Plume1Far = spell.ActionId is 27940u or 27943u;
                return true;
            case "P6HallowedPlume2" when spell.ActionId is 27939u or 27940u or 27942u or 27943u:
                dsw2P6Plume2Caster = actor;
                dsw2P6Plume2Far = spell.ActionId is 27940u or 27943u;
                return true;
            case "P6HotWingTail" when spell.ActionId is 27948u or 27950u:
                var shapeHwt = spell.ActionId == 27948u ? EndwalkerUltimateCatalog.Dsw2HotWingRect : EndwalkerUltimateCatalog.Dsw2HotTailRect;
                dsw2P6HotWingTailAoes.Add(EwExMakeCast(rule, actor, shapeHwt, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "P6AkhMorn" when spell.ActionId == 27974u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } amTgt)
                    dsw2P6AkhMornStacks.Add(new(amTgt, 6f, SbUltCastFinish(actor), 8, 8, 0));
                return true;
            case "P6Wyrmsbreath1" or "P6Wyrmsbreath2" when spell.ActionId is 27954u or 27955u or 27956u or 27957u:
                if (spell.ActionId is 27954u or 27955u) dsw2P6WyrmDragons[0] = actor;
                else dsw2P6WyrmDragons[1] = actor;
                if (spell.ActionId == 27955u) dsw2P6WyrmGlows |= 1u;
                if (spell.ActionId == 27957u) dsw2P6WyrmGlows |= 2u;
                return true;
            case "P6TouchdownCauterize" when spell.ActionId is 27966u or 27967u:
                if (spell.ActionId == 27966u) dsw2P6TouchdownNidhogg = actor;
                else dsw2P6TouchdownHraesvelgr = actor;
                return true;
            case "P6Enrage" when spell.ActionId == 27937u:
                Dsw2P6EnrageActive = true;
                return true;
            case "P7AkhMornsEdge" when spell.ActionId is 29452u or 29453u or 29454u:
                dsw2P7AkhMornsTowers.Add(new(spell.Location, 4f, 1, 6, 0, default));
                return true;
            case "P7ExaflaresEdge" when spell.ActionId == 28060u:
                var rotExa = spell.Rotation ?? actor.Actor.Rotation;
                var dirFwd = new Vector3(7f * MathF.Sin(rotExa), 0f, 7f * MathF.Cos(rotExa));
                var exaAct = SbUltCastFinish(actor);
                void AddExaLine(Vector3 adv) => dsw2P7Exaflares.Add(new(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.Dsw1Circle6, actor.Actor.Position, 0f, exaAct), adv, left: 6, maxShown: 1, interval: 1.9d));
                AddExaLine(dirFwd);
                AddExaLine(SbExOrthoL(dirFwd));
                AddExaLine(-SbExOrthoL(dirFwd));
                return true;
            case "P7GigaflaresEdge" when spell.ActionId is 28058u or 28114u or 28115u:
                dsw2P7Gigaflares.Add(EwExMakeCast(rule, actor, EndwalkerUltimateCatalog.Dsw2Circle20, actor.Actor.Position, 0f, SbUltCastFinish(actor)));
                dsw2P7Gigaflares.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
                return true;
            case "P7MornAfahsEdge" when spell.ActionId is 29455u or 29456u or 29457u:
                dsw2P7MornAfahTowers.Add(new(spell.Location, 4f, 1, 1, 0, default));
                return true;
        }
        return true;
    }

    private bool FinishDsw2(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!sbUltActiveRules.Contains(rule)) return true;
        switch (rule.Component)
        {
            case "P2AscalonsMercyConcealed" when spell.ActionId == 25545u:
            case "P2StrengthOfTheWard2Voidzones" when spell.ActionId == 25564u:
            case "P2SanctityOfTheWard2HeavensStakeCircles" when spell.ActionId == 28591u:
            case "P2SanctityOfTheWard2HeavensStakeDonut" when spell.ActionId == 28592u:
            case "P3Drachenlance" when spell.ActionId == 26380u:
            case "P4IntermissionSkyblind" when spell.ActionId == 25370u:
            case "P5TwistingDive" when spell.ActionId == 27531u:
            case "P5Cauterize" when spell.ActionId is 27533u or 27534u:
            case "P5WrathOfTheHeavensAltarFlare" when spell.ActionId == 25573u:
            case "P5WrathOfTheHeavensEmptyDimension" when spell.ActionId == 25306u:
            case "P5SpearOfTheFury" when spell.ActionId == 27539u:
            case "P6SwirlingBlizzard" when spell.ActionId == 27960u:
            case "P2SanctityOfTheWard2Knockback" when spell.ActionId == 25308u:
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "P2StrengthOfTheWard2Towers" when spell.ActionId == 25567u:
                RemoveDsw2TowerAt(dsw2P2Conviction1Towers, spell.Location);
                return true;
            case "P2SanctityOfTheWard2Towers1" when spell.ActionId == 29564u:
                RemoveDsw2TowerAt(dsw2Sotw2Towers1, spell.Location);
                return true;
            case "P2SanctityOfTheWard2Towers2" when spell.ActionId == 28651u:
                RemoveDsw2TowerAt(dsw2Sotw2Towers2, spell.Location);
                return true;
            case "P3Geirskogul":
                if (spell.ActionId == 26378u) Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                if (spell.ActionId == 26385u) dsw2GeirskogulPredicted.Add(actor);
                return true;
            case "P3DarkdragonDiveCounter" when spell.ActionId is 26391u or 26392u or 26393u or 26394u:
                RemoveDsw2TowerAt(dsw2CounterTowers, actor.Actor.Position);
                return true;
            case "P5WrathOfTheHeavensLiquidHeaven" when spell.ActionId == 27537u:
                dsw2P5LiquidByCast.RemoveAll(c => c.Actor.Id == actor.Actor.Id);
                return true;
            case "P6Enrage" when spell.ActionId == 27937u:
                Dsw2P6EnrageActive = false;
                return true;
            case "P7GigaflaresEdge" when spell.ActionId is 28058u or 28114u or 28115u:
                ++Dsw2P7GigaflareCasts;
                if (dsw2P7Gigaflares.Count > 0) dsw2P7Gigaflares.RemoveAt(0);
                return true;
        }
        return true;
    }

    private static void RemoveDsw2TowerAt(List<DtSavTower> list, Vector3 pos)
    {
        for (var i = 0; i < list.Count; ++i)
        {
            if (SbExInCircle(list[i].Position, pos, 1f))
            {
                list.RemoveAt(i);
                return;
            }
        }
    }

    private DtSavTower Dsw2CreateDiveTower(Vector3 pos, DateTime act)
    {
        var off = pos - EndwalkerUltimateCatalog.DSW1Center;
        var spot = off.Z > MathF.Abs(off.X) ? 2 : (off.X > 0f ? 1 : 3);
        var order = Dsw2DiveCasts switch { < 3 => 3, < 5 => 1, < 8 => spot != 2 ? 2 : 1, _ => -1 };
        ulong forbidden = 0;
        foreach (var (s, _) in SbExLivingParty(true))
            if (s is >= 0 and < 64 && !(dsw2DivePlayers[s].JumpOrder == order && (dsw2DivePlayers[s].AssignedSpot == 0 || dsw2DivePlayers[s].AssignedSpot == spot)))
                forbidden |= 1UL << s;
        return new(pos, 5f, 1, 1, forbidden, act);
    }

    private void ObserveDsw2Effect(BozjaActor caster, uint action, ulong target, Vector3? position, ulong[]? targets)
    {
        switch (action)
        {
            case 25545u when SbUltHas("P2AscalonsMercyConcealed"): ++Dsw2AscalonsMercyCasts; break;
            case 25541u when SbUltHas("AscalonMight"): ++Dsw2AscalonMightCasts; break;
            case 25538u when SbUltHas("P2BroadSwing"):
                ++Dsw2BroadSwingCasts;
                if (dsw2BroadSwingAoes.Count > 0) dsw2BroadSwingAoes.RemoveAt(0);
                break;
            case 25534u when SbUltHas("P2UltimateEnd"): ++Dsw2UltimateEndCasts; break;
            case 25549u when SbUltHas("P2StrengthOfTheWard1LightningStorm"): dsw2LightningSpreads.Clear(); break;
            case 25556u when SbUltHas("P2StrengthOfTheWard1SpiralThrust"): dsw2SpiralThrustKnights.Remove(caster); break;
            case 25558u or 25559u or 25560u or 25561u or 25562u when SbUltHas("P2StrengthOfTheWard1HeavyImpact"):
                AdvanceDsw2HeavyImpact(dsw2P2HeavyImpact, caster.Actor.Position); break;
            case 25558u or 25559u or 25560u or 25561u or 25562u when SbUltHas("P5DeathOfTheHeavensHeavyImpact"):
                AdvanceDsw2HeavyImpact(dsw2P5HeavyImpact, caster.Actor.Position); break;
            case 25565u when SbUltHas("P2StrengthOfTheWard2SpreadStack"):
                dsw2Sotw2LeapsDone = true; dsw2Sotw2Spreads.Clear(); break;
            case 25551u when SbUltHas("P2StrengthOfTheWard2SpreadStack"):
                dsw2Sotw2RageDone = true; break;
            case 25297u when SbUltHas("P2StrengthOfTheWard2Charges"):
                dsw2Sotw2ChargeSources.Remove(caster); ++Dsw2Sotw2ChargeCasts; break;
            case 25567u when SbUltHas("P2StrengthOfTheWard2Towers"):
                ++Dsw2P2Towers1Casts; break;
            case 25553u when SbUltHas("P2SanctityOfTheWard1Gaze"): ++dsw2P2Gaze.NumCasts; break;
            case 25553u when SbUltHas("P5DeathOfTheHeavensGaze"): ++dsw2P5Gaze.NumCasts; break;
            case 25571u when SbUltHas("P2SanctityOfTheWard1Sever") && ++Dsw2SeverCasts >= 4: dsw2SeverStacks.Clear(); break;
            case 25570u when SbUltHas("P2SanctityOfTheWard1Flares"):
                var fc = dsw2FlareCharges.FirstOrDefault(c => ReferenceEquals(c.Source, caster));
                if (fc?.ChargeAoes.Count > 0) fc.ChargeAoes.RemoveAt(0);
                break;
            case 25295u when SbUltHas("P2SanctityOfTheWard1Flares"):
                foreach (var c in dsw2FlareCharges)
                    c.Spheres.RemoveAll(s => SbExInCircle(s, caster.Actor.Position, 2f));
                ++Dsw2FlareCasts;
                break;
            case 25575u:
                if (SbUltHas("P2SanctityOfTheWard2HiemalStorm")) ++Dsw2HiemalStormCasts;
                break;
            case 29564u when SbUltHas("P2SanctityOfTheWard2Towers1"):
                ++Dsw2Sotw2Towers1Casts; break;
            case 28651u when SbUltHas("P2SanctityOfTheWard2Towers2"):
                ++Dsw2Sotw2Towers2Casts; break;
            case 25308u when SbUltHas("P2SanctityOfTheWard2Knockback"): ++Dsw2Sotw2KbCasts; break;
            case 26380u when SbUltHas("P3Drachenlance"): ++Dsw2DrachenlanceCasts; break;
            case 26389u or 26390u when SbUltHas("P3GnashAndLash"):
                ++Dsw2GnashCasts; if (dsw2GnashAoes.Count > 0) dsw2GnashAoes.RemoveAt(0); break;
            case 26385u when SbUltHas("P3DiveFromGrace"):
                if (targets != null)
                    foreach (var t in targets) Dsw2AssignLateSpot(t, position ?? caster.Actor.Position);
                ++Dsw2DiveCasts;
                break;
            case 26382u or 26383u or 26384u when SbUltHas("P3DiveFromGrace"):
                ++Dsw2DiveJumps;
                Dsw2AssignLateSpot(target, caster.Actor.Position);
                var jRot = caster.Actor.Rotation;
                var jOff = action != 26382u ? new Vector3(14f * MathF.Sin(jRot), 0f, 14f * MathF.Cos(jRot)) : default;
                dsw2DivePredictedTowers.Add(Dsw2CreateDiveTower(caster.Actor.Position + jOff, default));
                break;
            case 26396u when SbUltHas("P3SoulTether"): ++Dsw2SoulTetherCasts; break;
            case 26810u when SbUltHas("P4Resentment"): ++Dsw2ResentmentCasts; break;
            case 26815u or 26817u or 26818u when SbUltHas("P4Hatebound"):
                var orbIdx = dsw2HateOrbs.FindIndex(o => ReferenceEquals(o.Orb, caster));
                if (orbIdx >= 0) dsw2HateOrbs[orbIdx] = dsw2HateOrbs[orbIdx] with { Exploded = true };
                break;
            case 26820u when SbUltHas("P4MirageDive"):
                ++Dsw2MirageCasts;
                var mSlot = Actors.GetValueOrDefault(target) is { } mTgt ? SbExSlot(mTgt) : -1;
                dsw2MirageTargets.Add(mSlot);
                dsw2MirageForbidden = 0;
                for (var i = Math.Max(0, dsw2MirageTargets.Count - 4); i < dsw2MirageTargets.Count; ++i)
                    if (dsw2MirageTargets[i] is >= 0 and < 64)
                        dsw2MirageForbidden |= 1UL << dsw2MirageTargets[i];
                break;
            case 25369u when SbUltHas("P4IntermissionBrightwing"):
                ++Dsw2P4BrightwingCasts;
                if (targets != null)
                    foreach (var t in targets)
                        if (Actors.GetValueOrDefault(t) is { } bt && SbExSlot(bt) is >= 0 and < 64 and var bs)
                            dsw2P4BrightwingForbidden |= 1UL << bs;
                break;
            case 26215u when SbUltHas("P5Surrender"): ++Dsw2SurrenderCasts; break;
            case 29346u when SbUltHas("P5WrathOfTheHeavensSkywardLeap"): dsw2P5SkywardSpreads.Clear(); break;
            case 27531u when SbUltHas("P5TwistingDive"): ++Dsw2P5TwistingDiveCasts; break;
            case 27530u when SbUltHas("P5WrathOfTheHeavensSpiralPierce"): ++Dsw2P5SpiralCasts; break;
            case 27535u when SbUltHas("P5WrathOfTheHeavensChainLightning") && targets != null:
                foreach (var t in targets)
                    if (Actors.GetValueOrDefault(t) is { } lt && SbExSlot(lt) is >= 0 and < 64 and var ls)
                        dsw2P5LightningTargets |= 1UL << ls;
                break;
            case 27536u when SbUltHas("P5WrathOfTheHeavensChainLightning"):
                dsw2P5LightningTargets = 0; dsw2P5LightningSpreads.Clear(); break;
            case 25547u when SbUltHas("P5WrathOfTheHeavensAscalonsMercyRevealed"):
                ++Dsw2P5MercyCasts; dsw2P5MercyBaits.Clear(); break;
            case 27537u when SbUltHas("P5WrathOfTheHeavensLiquidHeaven"):
                dsw2P5LiquidByEvent.Add((Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? caster.Actor.Position, Now.AddSeconds(1.1d)));
                break;
            case 25306u when SbUltHas("P5WrathOfTheHeavensEmptyDimension"): ++Dsw2P5EmptyCasts; break;
            case 27540u when SbUltHas("P5DeathOfTheHeavensDooms") && targets != null:
                foreach (var t in targets)
                    if (Actors.GetValueOrDefault(t) is { } dt && SbExSlot(dt) is >= 0 and < 64 and var ds)
                        dsw2P5Dooms |= 1UL << ds;
                break;
            case 25549u when SbUltHas("P5DeathOfTheHeavensLightningStorm"): dsw2P5DeathLightningSpreads.Clear(); break;
            case 25308u when SbUltHas("P5DeathOfTheHeavensHeavensflame"): Dsw2P5HfKnockbackDone = true; break;
            case 25311u when SbUltHas("P5DeathOfTheHeavensHeavensflame"): ++Dsw2P5HfCasts; break;
            case 27970u or 27972u when SbUltHas("P6AkhAfah"):
                dsw2P6AkhAfahStacks.Clear(); Dsw2P6AkhAfahDone = true; break;
            case 27941u or 27944u or 27966u when SbUltHas("P6HallowedWings"): ++Dsw2P6HallowedWingsCasts; break;
            case 27948u or 27950u when SbUltHas("P6HotWingTail"):
                ++Dsw2P6HotWingTailCasts;
                if (dsw2P6HotWingTailAoes.Count > 0) dsw2P6HotWingTailAoes.RemoveAt(0);
                break;
            case 27952u or 27953u when SbUltHas("P6MortalVow"):
                ++Dsw2P6VowProgress; dsw2P6VowSpreads.Clear(); dsw2P6VowStacks.Clear(); break;
            case 29739u when SbUltHas("P6SpreadingEntangledFlames"): dsw2P6FlameSpreads.Clear(); break;
            case 29740u when SbUltHas("P6SpreadingEntangledFlames"): dsw2P6FlameStacks.Clear(); break;
            case 27967u or 26409u when SbUltHas("P6WrothFlames"):
                ++Dsw2P6WrothCasts;
                if (dsw2P6WrothAoes.Count > 0) dsw2P6WrothAoes.RemoveAt(0);
                break;
            case 27974u or 27975u when SbUltHas("P6AkhMorn"):
                if (++Dsw2P6AkhMornCount >= 4) dsw2P6AkhMornStacks.Clear();
                break;
            case 27958u when SbUltHas("P6Wyrmsbreath1") || SbUltHas("P6Wyrmsbreath2"): ++Dsw2P6WyrmCasts; break;
            case 27960u when SbUltHas("P6SwirlingBlizzard"): ++Dsw2P6SwirlingCasts; break;
            case 28903u when SbUltHas("P6Touchdown"): ++Dsw2P6TouchdownCasts; break;
            case 29156u when SbUltHas("P7Shockwave"): ++Dsw2P7ShockwaveCasts; break;
            case 29752u when SbUltHas("P7AlternativeEnd"): ++Dsw2P7AltEndCasts; break;
            case 29454u or 28055u when SbUltHas("P7AkhMornsEdge"): ++Dsw2P7AkhMornsCasts; break;
            case 28060u or 28061u when SbUltHas("P7ExaflaresEdge"):
                var ePos = caster.Actor.Position;
                for (var i = dsw2P7Exaflares.Count - 1; i >= 0; --i)
                {
                    var line = dsw2P7Exaflares[i];
                    if (SbExInCircle(line.Cast.Origin, ePos, 1f))
                    {
                        if (--line.Left <= 0) dsw2P7Exaflares.RemoveAt(i);
                        else line.Cast = line.Cast with { Origin = ePos + line.Advance, Activation = Now.AddSeconds(line.Interval) };
                    }
                }
                ++Dsw2P7ExaflareCasts;
                break;
            case 28049u or 28050u when SbUltHas("P7FlamesIceOfAscalon"):
                ++Dsw2P7FlamesIceCasts; dsw2P7FlamesIceAoe = null; break;
            case 29455u or 29456u or 29457u or 28208u when SbUltHas("P7MornAfahsEdge"):
                ++Dsw2P7MornAfahCasts; break;
            case 28063u or 28064u or 28065u when SbUltHas("P7Trinity"):
                ++Dsw2P7TrinityCasts; break;
        }
    }

    private void AdvanceDsw2HeavyImpact(Dsw2HeavyImpactState st, Vector3 origin)
    {
        if (++st.NumCasts < 5)
        {
            var inner = 6f * st.NumCasts;
            st.Shape = new DonutTemplate(inner, inner + 6f);
            st.Origin = origin;
            st.Activation = Now.AddSeconds(1.9d);
        }
        else st.Shape = null;
    }

    private void Dsw2AssignLateSpot(ulong targetId, Vector3 pos)
    {
        var slot = Actors.GetValueOrDefault(targetId) is { } a ? SbExSlot(a) : -1;
        if (slot is >= 0 and < 64 && dsw2DivePlayers[slot].AssignedSpot == 0)
        {
            var off = pos - EndwalkerUltimateCatalog.DSW1Center;
            dsw2DivePlayers[slot].AssignedSpot = off.Z > MathF.Abs(off.X) ? 2 : (off.X > 0f ? 1 : 3);
        }
    }

    // ---- Outputs: Visible / Outlines / Lines / Movements / Players / Actors / Hints / Global / Nav / Damage / Gaze / SpecialMode ----
    private IEnumerable<BozjaAoe> Dsw2Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P3Geirskogul" or "P5WrathOfTheHeavensEmptyDimension":
                foreach (var c in Casts.Where(c => c.Rule == rule)) yield return new(c, false);
                break;
            case "P2BroadSwing":
                var bsMax = Math.Min(dsw2BroadSwingAoes.Count, 2);
                for (var i = 0; i < bsMax; ++i)
                    yield return new(dsw2BroadSwingAoes[i], Danger: i == 0, Risky: true);
                break;
            case "P2StrengthOfTheWard1SpiralThrust":
                foreach (var k in dsw2SpiralThrustKnights)
                    yield return new(EwExMakeCast(rule, k, EndwalkerUltimateCatalog.Dsw2SpiralThrustRect, k.Actor.Position, k.Actor.Rotation, default), false);
                break;
            case "P2StrengthOfTheWard1HeavyImpact":
            case "P5DeathOfTheHeavensHeavyImpact":
                var hi = rule.Component == "P5DeathOfTheHeavensHeavyImpact" ? dsw2P5HeavyImpact : dsw2P2HeavyImpact;
                if (hi.Shape != null)
                    yield return new(EwExMakeCast(rule, Primary!, hi.Shape, hi.Origin, 0f, hi.Activation), false);
                break;
            case "P2StrengthOfTheWard2Charges":
                foreach (var s in dsw2Sotw2ChargeSources)
                {
                    if (Actors.GetValueOrDefault(s.ObservedTether.Target) is not { } t) continue;
                    var dx = t.Actor.Position.X - s.Actor.Position.X;
                    var dz = t.Actor.Position.Z - s.Actor.Position.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    yield return new(EwExMakeCast(rule, s, RayRectangleTemplate.Symmetric(8f, len), s.Actor.Position, SbExAngleFromDirection(dx, dz), default), false);
                }
                break;
            case "P2SanctityOfTheWard1Flares":
                foreach (var c in dsw2FlareCharges)
                {
                    foreach (var a in c.ChargeAoes)
                        yield return new(EwExMakeCast(rule, c.Source, a.Shape, a.Origin, a.Rot, default), false);
                    var max = Math.Min(c.Spheres.Count, 6);
                    for (var i = 0; i < max; ++i)
                        yield return new(EwExMakeCast(rule, c.Source, EndwalkerUltimateCatalog.Dsw1Circle9, c.Spheres[i], 0f, default), false);
                }
                break;
            case "P2SanctityOfTheWard2VoidzoneFire":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid == 0x1EB686u && a.Actor.EventState != 7)
                        yield return new(EwExMakeCast(rule, a, EndwalkerUltimateCatalog.Dsw2Circle7, a.Actor.Position, 0f, default), false);
                break;
            case "P2SanctityOfTheWard2VoidzoneIce":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid == 0x1EB682u && a.Actor.EventState != 7)
                        yield return new(EwExMakeCast(rule, a, EndwalkerUltimateCatalog.Dsw2Circle7, a.Actor.Position, 0f, default), false);
                break;
            case "P3GnashAndLash" when dsw2GnashAoes.Count > 0:
                yield return new(dsw2GnashAoes[0], false, Risky: false);
                break;
            case "P3SoulTether" when viewer != null:
                foreach (var (tPlayer, _) in dsw2SoulTethers)
                    if (!ReferenceEquals(tPlayer, viewer))
                        yield return new(EwExMakeCast(rule, tPlayer, EndwalkerUltimateCatalog.Dsw1Circle5, tPlayer.Actor.Position, 0f, dsw2SoulTetherAct), false);
                break;
            case "P4IntermissionBrightwing":
                foreach (var a in EwExBaitVisible(viewer, rule, dsw2P4BrightwingBaits, false)) yield return a;
                break;
            case "P5WrathOfTheHeavensSpiralPierce":
                foreach (var a in EwExBaitVisible(viewer, rule, dsw2P5SpiralBaits, false)) yield return a;
                break;
            case "P5WrathOfTheHeavensTwister":
                foreach (var p in dsw2P5TwisterPredicted)
                    yield return new(EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.Dsw2Circle2, p, 0f, default), false);
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid == 0x1E8910u)
                        yield return new(EwExMakeCast(rule, a, EndwalkerUltimateCatalog.Dsw2Circle2, a.Actor.Position, 0f, default), false);
                break;
            case "P5WrathOfTheHeavensAscalonsMercyRevealed":
                foreach (var a in EwExBaitVisible(viewer, rule, dsw2P5MercyBaits, false)) yield return a;
                break;
            case "P5WrathOfTheHeavensLiquidHeaven":
                foreach (var p in dsw2P5LiquidByCast)
                    if (p.Cast != null)
                    {
                        var tgtPos = Actors.GetValueOrDefault(p.Cast.TargetId)?.Actor.Position ?? p.Cast.Location;
                        yield return new(EwExMakeCast(rule, p, EndwalkerUltimateCatalog.Dsw1Circle6, tgtPos, 0f, SbUltCastFinish(p)), false);
                    }
                foreach (var (pos, t) in dsw2P5LiquidByEvent)
                    yield return new(EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.Dsw1Circle6, pos, 0f, t), false);
                foreach (var z in Actors.Values)
                    if (!z.Destroyed && z.Actor.Oid == 0x1EB684u && z.Actor.EventState != 7)
                        yield return new(EwExMakeCast(rule, z, EndwalkerUltimateCatalog.Dsw1Circle6, SbExQuantized(z.Actor.Position), 0f, default), false);
                break;
            case "P6HallowedWings" when dsw2P6HallowedWingsAoe != null:
                yield return new(dsw2P6HallowedWingsAoe, false);
                break;
            case "P6CauterizeN" when dsw2P6CauterizeNAoe != null:
                yield return new(dsw2P6CauterizeNAoe, false);
                break;
            case "P6HallowedPlume1" or "P6HallowedPlume2":
                foreach (var a in EwExBaitVisible(viewer, rule, dsw2P6Plume1Baits, true)) yield return a;
                break;
            case "P6HotWingTail" when dsw2P6HotWingTailAoes.Count > 0:
                yield return new(dsw2P6HotWingTailAoes[0], false);
                break;
            case "P6WrothFlames":
                var wfMax = Math.Min(dsw2P6WrothAoes.Count, Dsw2P6WrothCasts > 0 ? 3 : 4);
                for (var i = 0; i < wfMax; ++i)
                    yield return new(dsw2P6WrothAoes[i], false);
                break;
            case "P6AkhMornVoidzone":
                foreach (var z in Actors.Values)
                    if (!z.Destroyed && z.Actor.Oid == 0x1EB683u && z.Actor.EventState != 7)
                        yield return new(EwExMakeCast(rule, z, EndwalkerUltimateCatalog.Dsw1Circle6, z.Actor.Position, z.Actor.Rotation, default), false);
                break;
            case "P6Touchdown":
                foreach (var a in dsw2P6TouchdownAoes) yield return new(a, false);
                break;
            case "P6TouchdownCauterize" when viewer != null && SbExSlot(viewer) is >= 0 and < 64 and var tSlot:
                if ((dsw2P6Boiling & (1UL << tSlot)) != 0 && dsw2P6TouchdownNidhogg != null)
                    yield return new(EwExMakeCast(rule, dsw2P6TouchdownNidhogg, EndwalkerUltimateCatalog.Dsw2Cauterize6Rect, dsw2P6TouchdownNidhogg.Actor.Position, dsw2P6TouchdownNidhogg.Actor.Rotation, default), false);
                if ((dsw2P6Freezing & (1UL << tSlot)) != 0 && dsw2P6TouchdownHraesvelgr != null)
                    yield return new(EwExMakeCast(rule, dsw2P6TouchdownHraesvelgr, EndwalkerUltimateCatalog.Dsw2Cauterize6Rect, dsw2P6TouchdownHraesvelgr.Actor.Position, dsw2P6TouchdownHraesvelgr.Actor.Rotation, default), false);
                break;
            case "P6Wyrmsbreath1" or "P6Wyrmsbreath2" when viewer != null:
                var partner = Dsw2WyrmPartner(viewer);
                foreach (var b in dsw2P6WyrmBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer) && !ReferenceEquals(b.Target, partner))
                    {
                        var rot = SbExAngleFromDirection(b.Target.Actor.Position.X - b.Source.Actor.Position.X, b.Target.Actor.Position.Z - b.Source.Actor.Position.Z);
                        yield return new(EwExMakeCast(rule, b.Source, b.Shape, b.Source.Actor.Position, rot, b.Activation), false);
                    }
                break;
            case "P6WyrmsbreathTankbusterSolo":
                foreach (var a in EwExBaitVisible(viewer, rule, dsw2P6WyrmSoloBaits, true)) yield return a;
                break;
            case "P6WyrmsbreathCone" when dsw2P6WyrmGlows is 1u or 2u:
                if (dsw2P6WyrmDragons[dsw2P6WyrmGlows == 1u ? 0 : 1] is { } cSrc)
                    yield return new(EwExMakeCast(rule, cSrc, EndwalkerUltimateCatalog.Dsw2MercyCone, cSrc.Actor.Position, cSrc.Actor.Rotation, default), false);
                break;
            case "P7ExaflaresEdge":
                foreach (var line in dsw2P7Exaflares)
                    yield return new(line.Cast with { Origin = SbExQuantized(line.Cast.Origin) }, Danger: false, Risky: true);
                break;
            case "P7FlamesIceOfAscalon" when dsw2P7FlamesIceAoe != null:
                yield return new(dsw2P7FlamesIceAoe, false);
                break;
            case "P7GigaflaresEdge" when dsw2P7Gigaflares.Count > 0:
                yield return new(dsw2P7Gigaflares[0], false);
                break;
            case "P7Trinity":
                foreach (var a in EwExBaitVisible(viewer, rule, dsw2P7TrinityBaits, true)) yield return a;
                break;
        }
    }

    private BozjaActor? Dsw2WyrmPartner(BozjaActor viewer)
    {
        var slot = SbExSlot(viewer);
        if (!dsw2P6WyrmAllowIntersect || slot is < 0 or >= 64 || dsw2P6WyrmTetheredTo[slot] == null) return null;
        BozjaActor? best = null;
        var bestDist = float.MaxValue;
        foreach (var (i, p) in SbExLivingParty(false))
        {
            if (i is >= 0 and < 64 && dsw2P6WyrmTetheredTo[i] != null && !ReferenceEquals(dsw2P6WyrmTetheredTo[i], dsw2P6WyrmTetheredTo[slot]))
            {
                var d = DistanceSquared(p.Actor.Position, viewer.Actor.Position);
                if (d < bestDist) { bestDist = d; best = p; }
            }
        }
        return best;
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> Dsw2ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P2StrengthOfTheWard1LightningStorm":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], dsw2LightningSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P2StrengthOfTheWard2SpreadStack":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], dsw2Sotw2Spreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P2SanctityOfTheWard1Sever":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, dsw2SeverStacks, [])) yield return (c, safe, false);
                break;
            case "P5WrathOfTheHeavensSkywardLeap":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], dsw2P5SkywardSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P5WrathOfTheHeavensChainLightning":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], dsw2P5LightningSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P5DeathOfTheHeavensLightningStorm":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], dsw2P5DeathLightningSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P6AkhAfah":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, dsw2P6AkhAfahStacks, [], includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P6MortalVow":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, dsw2P6VowStacks, dsw2P6VowSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P6AkhMorn":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, dsw2P6AkhMornStacks, [])) yield return (c, safe, false);
                break;
            case "P6SpreadingEntangledFlames":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, dsw2P6FlameStacks, dsw2P6FlameSpreads, includeDeadTargets: true)) yield return (c, safe, false);
                break;
            case "P2StrengthOfTheWard2Towers":
                foreach (var (c, safe) in DtSavTowerOutlines(viewer, rule, dsw2P2Conviction1Towers)) yield return (c, safe, false);
                break;
            case "P2SanctityOfTheWard2Towers1":
                foreach (var (c, safe) in DtSavTowerOutlines(viewer, rule, dsw2Sotw2Towers1)) yield return (c, safe, false);
                if (slot is >= 0 and < 64 && (dsw2Sotw2PreyMask & (1UL << slot)) != 0)
                    foreach (var comet in Actors.Values)
                        if (!comet.Destroyed && comet.Actor.Oid == 0x312Fu)
                            yield return (EwExMakeCast(rule, comet, EndwalkerUltimateCatalog.Dsw1Circle5, comet.Actor.Position, 0f, default), false, true);
                break;
            case "P2SanctityOfTheWard2Towers2":
                foreach (var (c, safe) in DtSavTowerOutlines(viewer, rule, dsw2Sotw2Towers2)) yield return (c, safe, false);
                break;
            case "P2SanctityOfTheWard2HiemalStorm":
                yield return (EwExMakeCast(rule, viewer, EndwalkerUltimateCatalog.Dsw2Circle7, viewer.Actor.Position, 0f, default), false, false);
                break;
            case "P3Geirskogul":
                foreach (var p in dsw2GeirskogulPredicted)
                {
                    var tgt = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, p.Actor.Position)).FirstOrDefault().Actor;
                    if (tgt != null)
                        yield return (EwExMakeCast(rule, p, EndwalkerUltimateCatalog.Dsw2GeirskogulRect, p.Actor.Position, SbExAngleFromDirection(tgt.Actor.Position.X - p.Actor.Position.X, tgt.Actor.Position.Z - p.Actor.Position.Z), default), false, false);
                }
                break;
            case "P3DiveFromGrace":
                foreach (var (c, safe) in DtSavTowerOutlines(viewer, rule, dsw2DiveTowers)) yield return (c, safe, false);
                foreach (var (c, safe) in DtSavTowerOutlines(viewer, rule, dsw2DivePredictedTowers)) yield return (c, safe, false);
                var baitOrder = dsw2DiveHaveDir ? Dsw2DiveJumps switch { < 3 => 1, < 5 => 2, < 8 => 3, _ => -1 } : -1;
                foreach (var (i, pl) in SbExLivingParty(true))
                {
                    if (i is >= 0 and < 64 && dsw2DivePlayers[i].JumpOrder == baitOrder)
                    {
                        var pos = pl.Actor.Position + dsw2DivePlayers[i].JumpDirection * 14f * new Vector3(MathF.Sin(pl.Actor.Rotation), 0f, MathF.Cos(pl.Actor.Rotation));
                        yield return (EwExMakeCast(rule, pl, EndwalkerUltimateCatalog.Dsw1Circle5, pos, 0f, default), false, true);
                    }
                }
                break;
            case "P3DarkdragonDiveCounter":
                foreach (var (c, safe) in DtSavTowerOutlines(viewer, rule, dsw2CounterTowers)) yield return (c, safe, false);
                break;
            case "P3SoulTether":
                foreach (var (tPlayer, _) in dsw2SoulTethers)
                    if (ReferenceEquals(tPlayer, viewer))
                        yield return (EwExMakeCast(rule, tPlayer, EndwalkerUltimateCatalog.Dsw1Circle5, tPlayer.Actor.Position, 0f, dsw2SoulTetherAct), false, false);
                break;
            case "P4Hatebound":
                foreach (var (orb, color, exploded) in dsw2HateOrbs)
                    if (!exploded && orb.Actor.HitboxRadius > 1.501f)
                        yield return (EwExMakeCast(rule, orb, EndwalkerUltimateCatalog.Dsw1Circle6, orb.Actor.Position, 0f, default), slot is >= 0 and < 64 && dsw2HatePlayerColors[slot] == 1 && color == 1, false);
                break;
            case "P4MirageDive":
                var pcCanSwap = slot is >= 0 and < 64 && (dsw2MirageForbidden & (1UL << slot)) == 0 && (dsw2MirageBaiters & (1UL << slot)) == 0;
                foreach (var (i, pl) in SbExLivingParty(true))
                    if (i is >= 0 and < 64 && (dsw2MirageBaiters & (1UL << i)) != 0)
                        yield return (EwExMakeCast(rule, pl, EndwalkerUltimateCatalog.Dsw2Circle4, pl.Actor.Position, 0f, default), pcCanSwap && (dsw2MirageForbidden & (1UL << i)) != 0, false);
                break;
            case "P4IntermissionBrightwing":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, dsw2P4BrightwingBaits, false)) yield return (c, safe, false);
                break;
            case "P4IntermissionSkyblindBait":
                foreach (var (i, pl) in SbExLivingParty(false))
                    if (i is >= 0 and < 64 && (dsw2P4SkyblindBaiters & (1UL << i)) != 0)
                        yield return (EwExMakeCast(rule, pl, EndwalkerUltimateCatalog.Dsw1Circle3, pl.Actor.Position, 0f, default), false, false);
                break;
            case "P5WrathOfTheHeavensSpiralPierce":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, dsw2P5SpiralBaits, false)) yield return (c, safe, false);
                break;
            case "P5WrathOfTheHeavensAscalonsMercyRevealed":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, dsw2P5MercyBaits, false)) yield return (c, safe, false);
                break;
            case "P5WrathOfTheHeavensEmptyDimension" when dsw2P5EmptyPredicted != default && Casts.All(c => c.Rule != rule):
                yield return (EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.Dsw1Circle6, dsw2P5EmptyPredicted, 0f, default), true, false);
                break;
            case "P5DeathOfTheHeavensHeavensflame" when slot is >= 0 and < 64 && dsw2P5HfIcons[slot] != 0:
                foreach (var (i, _) in SbExLivingParty(false))
                    if (i is >= 0 and < 64 && i != slot)
                        yield return (EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.Dsw1Circle10, dsw2P5HfAdjPos[i], 0f, default), false, false);
                break;
            case "P6HallowedPlume1" or "P6HallowedPlume2":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, dsw2P6Plume1Baits, true)) yield return (c, safe, false);
                break;
            case "P6Wyrmsbreath1" or "P6Wyrmsbreath2":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, dsw2P6WyrmBaits, false)) yield return (c, safe, false);
                break;
            case "P6WyrmsbreathTankbusterShared":
                foreach (var (c, safe) in DtSavSharedTbOutlines(viewer, rule, dsw2P6WyrmSharedTb, 6f)) yield return (c, safe, false);
                break;
            case "P6WyrmsbreathTankbusterSolo":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, dsw2P6WyrmSoloBaits, true)) yield return (c, safe, false);
                break;
            case "P7AkhMornsEdge":
                foreach (var (c, safe) in DtSavTowerOutlines(viewer, rule, dsw2P7AkhMornsTowers)) yield return (c, safe, false);
                break;
            case "P7MornAfahsEdge":
                foreach (var (c, safe) in DtSavTowerOutlines(viewer, rule, dsw2P7MornAfahTowers)) yield return (c, safe, false);
                break;
            case "P7Trinity":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, dsw2P7TrinityBaits, true)) yield return (c, safe, false);
                break;
        }
    }

    private IEnumerable<(Vector3 Center, float Radius, bool Safe)> Dsw2ForegroundCircles(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P2StrengthOfTheWard2SpreadStack":
                foreach (var p in Dsw2Sotw2SafeSpots(viewer)) yield return (p, 1f, true);
                break;
            case "P2SanctityOfTheWard1Hints" when dsw2Sotw1HintsInited && dsw2FlareCharges.Count == 2:
                foreach (var off in Dsw2Sotw1Offsets().Take(1))
                {
                    yield return (EndwalkerUltimateCatalog.DSW1Center + off, 1f, true);
                    yield return (EndwalkerUltimateCatalog.DSW1Center - off, 1f, true);
                }
                break;
            case "P3DiveFromGrace" when slot is >= 0 and < 64:
                foreach (var p in Dsw2DiveSafeSpots(slot)) yield return (p, 1f, true);
                break;
            case "P5WrathOfTheHeavensSkywardLeap" when dsw2P5SkywardSpreads.Any(s => ReferenceEquals(s.Target, viewer)):
                if (Dsw2P5SkywardSafeSpot() is var ss && ss != default) yield return (ss, 1f, true);
                break;
            case "P5WrathOfTheHeavensSpiralPierce":
                if (Dsw2P5SpiralSafeSpot(viewer) is var sp && sp != default) yield return (sp, 1f, true);
                break;
            case "P5WrathOfTheHeavensCauterizeBait" when ReferenceEquals(dsw2P5CauterizeTarget, viewer) && dsw2SerCharibert != null:
                yield return (Dsw2P5CauterizeSafeSpot(), 1f, true);
                break;
            case "P5DeathOfTheHeavensHeavensflame" when slot is >= 0 and < 64 && dsw2P5HfIcons[slot] != 0:
                foreach (var p in Dsw2P5HfPosHints(slot)) yield return (p, 1f, true);
                break;
            case "P6HallowedPlume1":
                foreach (var p in Dsw2P6Plume1SafeSpots(viewer)) yield return (p, 1f, true);
                break;
            case "P6HallowedPlume2":
                foreach (var p in Dsw2P6Plume2SafeSpots(viewer)) yield return (p, 1f, true);
                break;
            case "P6WrothFlames" when dsw2P6WrothStartSpot.X != 0 && dsw2P6WrothStartSpot.Z != 0 && Dsw2P6WrothCasts == 0:
                yield return (dsw2P6WrothStartSpot, 1f, true);
                break;
            case "P6SpreadingEntangledFlames":
                foreach (var p in Dsw2P6FlamesSafeSpots(viewer)) yield return (p, 1f, true);
                break;
            case "P7ExaflaresEdge" when Dsw2P7ExaflareCasts == 0 && dsw2P7Exaflares.Count >= 9:
                foreach (var p in Dsw2P7ExaSafeSpots()) yield return (p, 1f, true);
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool NoColor)> Dsw2ForegroundLines(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var viewerId = Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? SourcePlayerId;
        var viewer = Actors.GetValueOrDefault(viewerId);
        var slot = viewer != null ? SbExSlot(viewer) : -1;
        switch (rule.Component)
        {
            case "P2StrengthOfTheWard2Charges":
                foreach (var s in dsw2Sotw2ChargeSources)
                    if (Actors.GetValueOrDefault(s.ObservedTether.Target) is { } t)
                        yield return (s.Actor.Position, t.Actor.Position, false, true);
                break;
            case "P2SanctityOfTheWard1Sever" when dsw2SeverStacks.Count == 2 && dsw2SeverSource != null:
                yield return (dsw2SeverSource.Actor.Position, dsw2SeverStacks[Dsw2SeverCasts & 1].Target.Actor.Position, false, true);
                break;
            case "P3SoulTether":
                foreach (var (tPlayer, tEnemy) in dsw2SoulTethers)
                    yield return (tEnemy.Actor.Position, tPlayer.Actor.Position, AlthykTank(tPlayer), !AlthykTank(tPlayer));
                break;
            case "P5DeathOfTheHeavensHeavensflame" when viewer != null && Dsw2P5HfFindPartner(slot) is >= 0 and var ps && SbExPartyMemberActor(ps) is { } partner:
                yield return (viewer.Actor.Position, partner.Actor.Position, true, false);
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> Dsw2Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P2StrengthOfTheWard2SpreadStack":
                foreach (var s in Dsw2Sotw2SafeSpots(viewer)) yield return (viewer.Actor.Position, s, true);
                break;
            case "P2SanctityOfTheWard2Knockback" when Casts.FirstOrDefault(c => c.Rule == rule) is { } kb:
                if (!EwExIsKnockbackImmune(viewer, kb.Activation))
                {
                    var to = UwuKbPoint(viewer.Actor.Position, kb.Origin, 16f);
                    if (to != viewer.Actor.Position) yield return (viewer.Actor.Position, to, false);
                }
                break;
            case "P3DiveFromGrace" when slot is >= 0 and < 64:
                foreach (var s in Dsw2DiveSafeSpots(slot)) yield return (viewer.Actor.Position, s, true);
                break;
            case "P5WrathOfTheHeavensSkywardLeap" when dsw2P5SkywardSpreads.Any(s => ReferenceEquals(s.Target, viewer)):
                if (Dsw2P5SkywardSafeSpot() is var ss && ss != default) yield return (viewer.Actor.Position, ss, true);
                break;
            case "P5WrathOfTheHeavensSpiralPierce":
                if (Dsw2P5SpiralSafeSpot(viewer) is var sp && sp != default) yield return (viewer.Actor.Position, sp, true);
                break;
            case "P5WrathOfTheHeavensCauterizeBait" when ReferenceEquals(dsw2P5CauterizeTarget, viewer) && dsw2SerCharibert != null:
                yield return (viewer.Actor.Position, Dsw2P5CauterizeSafeSpot(), true);
                break;
            case "P6HallowedPlume1":
                foreach (var p in Dsw2P6Plume1SafeSpots(viewer)) yield return (viewer.Actor.Position, p, true);
                break;
            case "P6HallowedPlume2":
                foreach (var p in Dsw2P6Plume2SafeSpots(viewer)) yield return (viewer.Actor.Position, p, true);
                break;
            case "P6WrothFlames" when dsw2P6WrothStartSpot.X != 0 && dsw2P6WrothStartSpot.Z != 0 && Dsw2P6WrothCasts == 0:
                yield return (viewer.Actor.Position, dsw2P6WrothStartSpot, true);
                break;
            case "P6SpreadingEntangledFlames":
                foreach (var p in Dsw2P6FlamesSafeSpots(viewer)) yield return (viewer.Actor.Position, p, true);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool ObjectColor, bool ImportantCyan)> Dsw2ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var vSlot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P2StrengthOfTheWard1LightningStorm":
                foreach (var s in dsw2LightningSpreads)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P2SanctityOfTheWard1Sever":
                foreach (var s in dsw2SeverStacks)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer)) yield return (s.Target, false, false, true);
                break;
            case "P2SanctityOfTheWard2Towers1":
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && !ReferenceEquals(p, viewer) && (dsw2Sotw2PreyMask & (1UL << s)) != 0)
                        yield return (p, true, false, false);
                break;
            case "P3DiveFromGrace":
                var baitOrder = dsw2DiveHaveDir ? Dsw2DiveJumps switch { < 3 => 1, < 5 => 2, < 8 => 3, _ => -1 } : -1;
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && !ReferenceEquals(p, viewer) && dsw2DivePlayers[s].JumpOrder == baitOrder)
                        yield return (p, false, false, true);
                break;
            case "P3SoulTether":
                foreach (var (s, p) in SbExLivingParty(true))
                {
                    if (s is < 0 or >= 64 || ReferenceEquals(p, viewer)) continue;
                    if ((dsw2SoulTetherPlayers & (1UL << s)) != 0) yield return (p, true, false, false);
                    else if (AlthykTank(viewer) && (dsw2SoulTetherInAny & (1UL << s)) != 0) yield return (p, false, false, true);
                }
                break;
            case "P4MirageDive":
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && !ReferenceEquals(p, viewer) && (dsw2MirageBaiters & (1UL << s)) != 0)
                        yield return (p, true, false, false);
                break;
            case "P4IntermissionBrightwing":
                foreach (var b in dsw2P4BrightwingBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer)) yield return (b.Target, false, false, true);
                break;
            case "P4IntermissionSkyblindBait":
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && !ReferenceEquals(p, viewer) && (dsw2P4SkyblindBaiters & (1UL << s)) != 0)
                        yield return (p, true, false, false);
                break;
            case "P5WrathOfTheHeavensSkywardLeap":
                foreach (var s in dsw2P5SkywardSpreads)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P5WrathOfTheHeavensSpiralPierce":
                foreach (var b in dsw2P5SpiralBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer)) yield return (b.Target, false, false, true);
                break;
            case "P5WrathOfTheHeavensChainLightning":
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && !ReferenceEquals(p, viewer) && (dsw2P5LightningTargets & (1UL << s)) != 0)
                        yield return (p, true, false, false);
                break;
            case "P5WrathOfTheHeavensAscalonsMercyRevealed":
                foreach (var b in dsw2P5MercyBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer)) yield return (b.Target, false, false, true);
                break;
            case "P5DeathOfTheHeavensLightningStorm":
                foreach (var s in dsw2P5DeathLightningSpreads)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P5DeathOfTheHeavensHeavensflame" when vSlot is >= 0 and < 64 && dsw2P5HfIcons[vSlot] != 0 && (dsw2P5HfBrokenTethers & (1UL << vSlot)) == 0:
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && !ReferenceEquals(p, viewer) && dsw2P5HfIcons[s] == dsw2P5HfIcons[vSlot])
                        yield return (p, false, false, true);
                break;
            case "P6AkhAfah":
                foreach (var s in dsw2P6AkhAfahStacks)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer)) yield return (s.Target, false, false, true);
                break;
            case "P6MortalVow":
                foreach (var s in dsw2P6VowStacks)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer)) yield return (s.Target, false, false, true);
                foreach (var s in dsw2P6VowSpreads)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P6AkhMorn":
                foreach (var s in dsw2P6AkhMornStacks)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer)) yield return (s.Target, false, false, true);
                break;
            case "P6SpreadingEntangledFlames":
                foreach (var s in dsw2P6FlameStacks)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer)) yield return (s.Target, false, false, true);
                foreach (var s in dsw2P6FlameSpreads)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer)) yield return (s.Target, true, false, false);
                break;
            case "P6HallowedPlume1" or "P6HallowedPlume2":
                foreach (var b in dsw2P6Plume1Baits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer)) yield return (b.Target, false, false, true);
                break;
            case "P6WyrmsbreathTankbusterShared" when dsw2P6WyrmSharedTb.Source != null && dsw2P6WyrmSharedTb.Target != null && !ReferenceEquals(dsw2P6WyrmSharedTb.Target, viewer):
                yield return (dsw2P6WyrmSharedTb.Target, false, false, true);
                break;
            case "P6WyrmsbreathTankbusterSolo":
                foreach (var b in dsw2P6WyrmSoloBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer)) yield return (b.Target, false, false, true);
                break;
            case "P7Trinity":
                foreach (var b in dsw2P7TrinityBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer)) yield return (b.Target, false, false, true);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool IsDanger)> Dsw2DrawActors()
    {
        if (Primary is { Destroyed: false } p) yield return (p, false, true);
        if (dsw2BossP3 is { Destroyed: false } p3) yield return (p3, false, true);
        if (dsw2LeftEye is { Destroyed: false } le) yield return (le, false, true);
        if (dsw2RightEye is { Destroyed: false } re) yield return (re, false, true);
        if (dsw2NidhoggP4 is { Destroyed: false } n4) yield return (n4, false, true);
        if (dsw2SerCharibert is { Destroyed: false } ch) yield return (ch, false, true);
        if (dsw2Spear is { Destroyed: false } sp) yield return (sp, false, true);
        if (dsw2BossP5 is { Destroyed: false } p5) yield return (p5, false, true);
        if (dsw2NidhoggP6 is { Destroyed: false } n6) yield return (n6, false, true);
        if (dsw2HraesvelgrP6 is { Destroyed: false } h6) yield return (h6, false, true);
        if (dsw2BossP7 is { Destroyed: false } p7) yield return (p7, false, true);
        if (SbUltHas("P5DeathOfTheHeavensMeteorCircle"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x3660u)
                    yield return (a, false, true);
    }

    private IEnumerable<BozjaHint> Dsw2Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "AscalonMight":
                foreach (var h in EwUnCleaveHints(viewer, StormbloodUltimatePhase == 4 ? 0x3143u : 0x313Cu, EndwalkerUltimateCatalog.Dsw2MightCone)) yield return h;
                break;
            case "P2StrengthOfTheWard1LightningStorm":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dsw2LightningSpreads)) yield return h;
                break;
            case "P2StrengthOfTheWard2SpreadStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dsw2Sotw2Spreads)) yield return h;
                break;
            case "P2StrengthOfTheWard2Charges" when Dsw2Sotw2ChargeCasts == 0:
                var tethered = dsw2Sotw2ChargeSources.FirstOrDefault(s => s.ObservedTether.Target == viewer.Actor.Id);
                if (AlthykTank(viewer))
                {
                    if (tethered == null) yield return new("Grab tether!", true);
                    else if (Dsw2ChargeHitsNonTanks(tethered, viewer)) yield return new("Move away from raid!", true);
                }
                else
                {
                    if (tethered != null) yield return new("Pass tether!", true);
                    else if (Dsw2IsInChargeAoe(viewer)) yield return new("GTFO from tanks!", true);
                }
                break;
            case "P2StrengthOfTheWard2Towers":
                foreach (var h in DtSavTowerHints(viewer, dsw2P2Conviction1Towers)) yield return h;
                break;
            case "P2SanctityOfTheWard1Gaze" when dsw2P2Gaze.Active && dsw2P2Gaze.NumCasts == 0:
                if (Dsw2GazeHit(dsw2P2Gaze, viewer)) yield return new("Turn away from gaze!", true);
                break;
            case "P2SanctityOfTheWard1Sever":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dsw2SeverStacks, [])) yield return h;
                break;
            case "P3DiveFromGrace" when slot is >= 0 and < 64:
                var st = dsw2DivePlayers[slot];
                if (st.JumpOrder > 0) yield return new($"Order: {st.JumpOrder}", false);
                if (dsw2DiveHaveDir)
                    yield return new($"Spot: {st.AssignedSpot switch { 1 => "E", 2 => "S", 3 => "W", _ => "flex" }}", false);
                foreach (var h in DtSavTowerHints(viewer, dsw2DiveTowers)) yield return h;
                break;
            case "P3DarkdragonDiveCounter":
                foreach (var h in DtSavTowerHints(viewer, dsw2CounterTowers)) yield return h;
                break;
            case "P3SoulTether" when dsw2SoulTetherPlayers != 0 && slot is >= 0 and < 64:
                if (AlthykTank(viewer))
                {
                    if ((dsw2SoulTetherPlayers & (1UL << slot)) == 0) yield return new("Grab the tether!", true);
                    else
                    {
                        var hits = false;
                        foreach (var (_, p) in SbExLivingParty(false))
                            if (!ReferenceEquals(p, viewer) && SbExInCircle(p.Actor.Position, p.Actor.Position, 5f) && dsw2SoulTethers.Any(t => !ReferenceEquals(t.Player, viewer)))
                                { hits = true; break; }
                        if (hits) yield return new("GTFO from raid!", true);
                    }
                }
                else
                {
                    if ((dsw2SoulTetherPlayers & (1UL << slot)) != 0) yield return new("Hit by tankbuster", true);
                    if ((dsw2SoulTetherInAny & (1UL << slot)) != 0) yield return new("GTFO from tankbuster!", true);
                }
                break;
            case "P4Hatebound" when slot is >= 0 and < 64 && dsw2HatePlayerColors[slot] != 0:
                yield return new($"Color: {(dsw2HatePlayerColors[slot] == 1 ? "Red" : "Blue")}", false);
                break;
            case "P4MirageDive" when slot is >= 0 and < 64:
                if ((dsw2MirageBaiters & (1UL << slot)) != 0)
                {
                    if ((dsw2MirageForbidden & (1UL << slot)) == 0 && SbExLivingParty(false).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 4f)))
                        yield return new("GTFO from raid!", true);
                }
                else if (SbExLivingParty(true).Any(p => p.Slot is >= 0 and < 64 && (dsw2MirageBaiters & (1UL << p.Slot)) != 0 && (dsw2MirageForbidden & (1UL << p.Slot)) == 0 && SbExInCircle(viewer.Actor.Position, p.Actor.Actor.Position, 4f)))
                    yield return new("GTFO from baiters!", true);
                break;
            case "P4IntermissionBrightwing":
                foreach (var h in EwExBaitHints(viewer, dsw2P4BrightwingBaits, false, dsw2P4BrightwingForbidden)) yield return h;
                break;
            case "P4IntermissionSkyblindBait" when slot is >= 0 and < 64 && (dsw2P4SkyblindBaiters & (1UL << slot)) != 0:
                if (SbExLivingParty(false).Any(p => p.Slot is >= 0 and < 64 && (dsw2P4SkyblindBaiters & (1UL << p.Slot)) == 0 && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 3f)))
                    yield return new("GTFO from raid!", true);
                break;
            case "P5WrathOfTheHeavensSkywardLeap":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dsw2P5SkywardSpreads)) yield return h;
                break;
            case "P5WrathOfTheHeavensSpiralPierce":
                foreach (var h in EwExBaitHints(viewer, dsw2P5SpiralBaits, false, 0)) yield return h;
                break;
            case "P5WrathOfTheHeavensChainLightning":
                if (dsw2P5LightningSpreads.Count == 0 && slot is >= 0 and < 64 && (dsw2P5LightningTargets & (1UL << slot)) != 0)
                    yield return new("Prepare for lightning!", false);
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dsw2P5LightningSpreads)) yield return h;
                break;
            case "P5WrathOfTheHeavensCauterizeBait" when ReferenceEquals(dsw2P5CauterizeTarget, viewer):
                yield return new("Prepare for divebomb!", false);
                break;
            case "P5WrathOfTheHeavensAscalonsMercyRevealed":
                foreach (var h in EwExBaitHints(viewer, dsw2P5MercyBaits, false, 0)) yield return h;
                break;
            case "P5DeathOfTheHeavensGaze" when dsw2P5Gaze.Active && dsw2P5Gaze.NumCasts == 0 && dsw2P5Gaze.EnableHints:
                if (Dsw2GazeHit(dsw2P5Gaze, viewer)) yield return new("Turn away from gaze!", true);
                break;
            case "P5DeathOfTheHeavensDooms" when slot is >= 0 and < 64 && (dsw2P5Dooms & (1UL << slot)) != 0:
                yield return new("Doom", false);
                break;
            case "P5DeathOfTheHeavensLightningStorm":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dsw2P5DeathLightningSpreads)) yield return h;
                break;
            case "P5DeathOfTheHeavensHeavensflame" when slot is >= 0 and < 64 && dsw2P5HfIcons[slot] != 0:
                if (!Dsw2P5HfKnockbackDone && EwExIsKnockbackImmune(viewer, Now))
                    yield return new("Cancel knockback immunity!", true);
                var adj = dsw2P5HfAdjPos[slot];
                if (!Dsw1InBounds(adj))
                    yield return new("About to be knocked into wall!", true);
                if (SbExLivingParty(false).Any(p => p.Slot != slot && p.Slot is >= 0 and < 64 && SbExInCircle(dsw2P5HfAdjPos[p.Slot], adj, 10f)))
                    yield return new("Spread!", true);
                if (Dsw2P5HfFindPartner(slot) is >= 0 and var partner && SbExInCircle(dsw2P5HfAdjPos[partner], adj, 32f))
                    yield return new("Aim to break tether!", true);
                break;
            case "P6AkhAfah":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dsw2P6AkhAfahStacks, [])) yield return h;
                break;
            case "P6MortalVow":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dsw2P6VowStacks, dsw2P6VowSpreads)) yield return h;
                break;
            case "P6AkhMorn":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dsw2P6AkhMornStacks, [])) yield return h;
                break;
            case "P6SpreadingEntangledFlames":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dsw2P6FlameStacks, dsw2P6FlameSpreads)) yield return h;
                break;
            case "P6HallowedPlume1":
            case "P6HallowedPlume2":
                var pCaster = rule.Component == "P6HallowedPlume1" ? dsw2P6Plume1Caster : dsw2P6Plume2Caster;
                var pFar = rule.Component == "P6HallowedPlume1" ? dsw2P6Plume1Far : dsw2P6Plume2Far;
                var shouldBait = AlthykTank(viewer);
                var isBaiting = dsw2P6Plume1Baits.Any(b => ReferenceEquals(b.Target, viewer));
                var stayFar = shouldBait == pFar;
                yield return new(stayFar ? "Stay far!" : "Stay close!", shouldBait != isBaiting);
                if (shouldBait == isBaiting)
                {
                    if (shouldBait)
                    {
                        if (dsw2P6Plume1Baits.Any(b => ReferenceEquals(b.Target, viewer) && SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, b.Target.Actor.Position, 10f))))
                            yield return new("Bait away from raid!", true);
                    }
                    else
                    {
                        if (dsw2P6Plume1Baits.Any(b => !ReferenceEquals(b.Target, viewer) && SbExInCircle(viewer.Actor.Position, b.Target.Actor.Position, 10f)))
                            yield return new("GTFO from baited aoe!", true);
                    }
                }
                break;
            case "P6TouchdownCauterize" when slot is >= 0 and < 64:
                var nSide = Dsw2TouchdownNidhoggSide(viewer);
                var fMask = nSide ? dsw2P6Boiling : dsw2P6Freezing;
                if ((fMask & (1UL << slot)) != 0) yield return new("GTFO from wrong side!", true);
                BozjaActor? closestSide = null;
                var minZ = float.MaxValue;
                foreach (var (_, p) in SbExLivingParty(false))
                    if (Dsw2TouchdownNidhoggSide(p) == nSide && p.Actor.Position.Z < minZ) { minZ = p.Actor.Position.Z; closestSide = p; }
                var shouldBeClosest = AlthykTank(viewer);
                if (ReferenceEquals(closestSide, viewer) != shouldBeClosest)
                    yield return new(shouldBeClosest ? "Move closer to dragons!" : "Move away from dragons!", true);
                break;
            case "P6TouchdownPyretic" when slot is >= 0 and < 64 && dsw2P6PyreticStay[slot] != default:
                yield return new("Stop everything!", viewer.Actor.Cast != null || viewer.Actor.TargetId != 0);
                break;
            case "P6Wyrmsbreath1" or "P6Wyrmsbreath2" when slot is >= 0 and < 64:
                var firstBait = dsw2P6WyrmBaits.FirstOrDefault(b => ReferenceEquals(b.Target, viewer));
                if (firstBait?.Source == null)
                {
                    if (dsw2P6WyrmBaits.Any(b => EwExBaitContains(b, viewer.Actor.Position, false)))
                        yield return new("GTFO from baits!", true);
                }
                else
                {
                    if ((dsw2P6WyrmTooClose & (1UL << slot)) != 0)
                        yield return new("Stretch the tether!", true);
                    var wyrmPartner = Dsw2WyrmPartner(viewer);
                    if (dsw2P6WyrmBaits.Any(b => ReferenceEquals(b.Target, viewer) && SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && !ReferenceEquals(p.Actor, wyrmPartner) && EwExBaitContains(b, p.Actor.Actor.Position, false))))
                        yield return new("Bait away from raid!", true);
                    if (dsw2P6WyrmBaits.Any(b => !ReferenceEquals(b.Target, viewer) && !ReferenceEquals(b.Target, wyrmPartner) && EwExBaitContains(b, viewer.Actor.Position, false)))
                        yield return new("GTFO from baited aoe!", true);
                }
                break;
            case "P6WyrmsbreathTankbusterShared":
                foreach (var h in DtSavSharedTbHints(viewer, dsw2P6WyrmSharedTb, 6f)) yield return h;
                break;
            case "P6WyrmsbreathTankbusterSolo":
                foreach (var h in EwExBaitHints(viewer, dsw2P6WyrmSoloBaits, true, 0)) yield return h;
                break;
            case "P7AkhMornsEdge":
                foreach (var h in DtSavTowerHints(viewer, dsw2P7AkhMornsTowers)) yield return h;
                break;
            case "P7MornAfahsEdge":
                foreach (var h in DtSavTowerHints(viewer, dsw2P7MornAfahTowers)) yield return h;
                break;
            case "P7Trinity":
                foreach (var h in EwExBaitHints(viewer, dsw2P7TrinityBaits, true, 0)) yield return h;
                break;
        }
    }

    private IEnumerable<string> Dsw2GlobalHints(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P2SanctityOfTheWard1Hints" when dsw2Sotw1HintsInited:
                yield return "Swap: unconfigured";
                if (dsw2FlareChargeAngle != 0f)
                    yield return $"Move: {(dsw2FlareChargeAngle < 0f ? "clockwise" : "counterclockwise")} {(dsw2Sotw1ChargeEarly ? "early" : "late")}";
                break;
            case "P2SanctityOfTheWard2Towers1" when dsw2Sotw2Towers1.Count == 8:
                yield return $"Prey: {(dsw2Sotw2PreyOnTH ? "T/H" : "DD")}, swap unconfigured, prey towers unknown";
                break;
            case "P3DiveFromGrace" when dsw2DiveHaveDir:
                var bits = Enumerable.Range(0, 32).Where(i => (dsw2DiveOrdersWithArrows & (1u << i)) != 0).ToArray();
                yield return $"Arrows for: {(bits.Length != 0 ? string.Join(", ", bits) : "none")}";
                break;
            case "P6HPCheck" when dsw2NidhoggP6 != null && dsw2HraesvelgrP6 != null && dsw2NidhoggP6.Actor.MaxHp != 0:
                var diff = (int)((long)dsw2NidhoggP6.Actor.Hp - (long)dsw2HraesvelgrP6.Actor.Hp) * 100.0f / dsw2NidhoggP6.Actor.MaxHp;
                yield return $"Nidhogg HP: {(diff > 0 ? "+" : "")}{diff:f1}%";
                break;
            case "P6HallowedPlume1" when dsw2P6Plume1Caster != null:
                yield return $"Tankbuster {(dsw2P6Plume1Far ? "far" : "near")}";
                break;
            case "P6HallowedPlume2" when dsw2P6Plume2Caster != null:
                yield return $"Tankbuster {(dsw2P6Plume2Far ? "far" : "near")}";
                break;
            case "P6Wyrmsbreath1" or "P6Wyrmsbreath2" when dsw2P6WyrmGlows != 0:
                yield return dsw2P6WyrmGlows == 3u ? "Tankbuster: shared" : "Tankbuster: solo";
                break;
        }
    }

    private IEnumerable<BozjaZone> Dsw2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P3Geirskogul" or "P5WrathOfTheHeavensEmptyDimension"
                or "P2BroadSwing" or "P2StrengthOfTheWard1SpiralThrust" or "P2StrengthOfTheWard1HeavyImpact"
                or "P5DeathOfTheHeavensHeavyImpact" or "P2SanctityOfTheWard1Flares" or "P5WrathOfTheHeavensTwister"
                or "P5WrathOfTheHeavensLiquidHeaven" or "P6HallowedWings" or "P6CauterizeN"
                or "P6HotWingTail" or "P6WrothFlames" or "P6Touchdown" or "P6WyrmsbreathCone"
                or "P7ExaflaresEdge" or "P7FlamesIceOfAscalon" or "P7GigaflaresEdge":
                foreach (var aoe in Dsw2Visible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"sbult/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "P2SanctityOfTheWard2VoidzoneFire" or "P2SanctityOfTheWard2VoidzoneIce" or "P6AkhMornVoidzone":
                foreach (var aoe in Dsw2Visible(viewer, rule))
                    yield return new($"sbult/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation, Obstacle: true);
                break;
            case "AscalonMight":
                foreach (var z in EwUnCleaveNavigation(viewer, rule, StormbloodUltimatePhase == 4 ? 0x3143u : 0x313Cu, EndwalkerUltimateCatalog.Dsw2MightCone)) yield return z;
                break;
            case "P2StrengthOfTheWard1LightningStorm":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dsw2LightningSpreads)) yield return z;
                break;
            case "P2StrengthOfTheWard2SpreadStack":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dsw2Sotw2Spreads)) yield return z;
                break;
            case "P2StrengthOfTheWard2Towers":
                foreach (var z in DtSavTowerNavigation(viewer, rule, dsw2P2Conviction1Towers, "dsw2/c1")) yield return z;
                break;
            case "P2SanctityOfTheWard1Sever":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dsw2SeverStacks, [])) yield return z;
                break;
            case "P2SanctityOfTheWard2Towers1":
                foreach (var z in DtSavTowerNavigation(viewer, rule, dsw2Sotw2Towers1, "dsw2/sotw2t1")) yield return z;
                break;
            case "P2SanctityOfTheWard2Towers2":
                foreach (var z in DtSavTowerNavigation(viewer, rule, dsw2Sotw2Towers2, "dsw2/sotw2t2")) yield return z;
                break;
            case "P3DiveFromGrace":
                foreach (var z in DtSavTowerNavigation(viewer, rule, dsw2DiveTowers, "dsw2/dfg")) yield return z;
                break;
            case "P3DarkdragonDiveCounter":
                foreach (var z in DtSavTowerNavigation(viewer, rule, dsw2CounterTowers, "dsw2/ddc")) yield return z;
                break;
            case "P3SoulTether" when dsw2SoulTetherPlayers != 0:
                foreach (var (tPlayer, _) in dsw2SoulTethers)
                {
                    if (!ReferenceEquals(tPlayer, viewer))
                        yield return new($"dsw2/st/other/{tPlayer.Actor.Id}", rule.Component, dsw2SoulTetherAct, EndwalkerUltimateCatalog.Dsw1Circle5, tPlayer.Actor.Position, 0f);
                    else if (AlthykTank(tPlayer))
                    {
                        var j = 0;
                        foreach (var (_, p) in SbExLivingParty(false))
                            if (!ReferenceEquals(p, tPlayer))
                                yield return new($"dsw2/st/self/{j++}", rule.Component, dsw2SoulTetherAct, EndwalkerUltimateCatalog.Dsw1Circle5, p.Actor.Position, 0f);
                    }
                }
                break;
            case "P4IntermissionBrightwing":
                foreach (var z in EwExBaitNavigation(viewer, rule, dsw2P4BrightwingBaits, false)) yield return z;
                break;
            case "P5WrathOfTheHeavensSkywardLeap":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dsw2P5SkywardSpreads)) yield return z;
                break;
            case "P5WrathOfTheHeavensSpiralPierce":
                foreach (var z in EwExBaitNavigation(viewer, rule, dsw2P5SpiralBaits, false)) yield return z;
                break;
            case "P5WrathOfTheHeavensChainLightning":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dsw2P5LightningSpreads)) yield return z;
                break;
            case "P5WrathOfTheHeavensAscalonsMercyRevealed":
                foreach (var z in EwExBaitNavigation(viewer, rule, dsw2P5MercyBaits, false)) yield return z;
                break;
            case "P5DeathOfTheHeavensLightningStorm":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dsw2P5DeathLightningSpreads)) yield return z;
                break;
            case "P6AkhAfah":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dsw2P6AkhAfahStacks, [])) yield return z;
                break;
            case "P6MortalVow":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dsw2P6VowStacks, dsw2P6VowSpreads)) yield return z;
                break;
            case "P6AkhMorn":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dsw2P6AkhMornStacks, [])) yield return z;
                break;
            case "P6SpreadingEntangledFlames":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dsw2P6FlameStacks, dsw2P6FlameSpreads)) yield return z;
                break;
            case "P6HallowedPlume1" or "P6HallowedPlume2":
                foreach (var z in EwExBaitNavigation(viewer, rule, dsw2P6Plume1Baits, true)) yield return z;
                break;
            case "P6Wyrmsbreath1" or "P6Wyrmsbreath2":
                foreach (var z in EwExBaitNavigation(viewer, rule, dsw2P6WyrmBaits, false)) yield return z;
                break;
            case "P6WyrmsbreathTankbusterShared":
                foreach (var z in DtSavSharedTbNavigation(viewer, rule, dsw2P6WyrmSharedTb, 6f, "dsw2/wbs")) yield return z;
                break;
            case "P6WyrmsbreathTankbusterSolo":
                foreach (var z in EwExBaitNavigation(viewer, rule, dsw2P6WyrmSoloBaits, true)) yield return z;
                break;
            case "P7AkhMornsEdge":
                foreach (var z in DtSavTowerNavigation(viewer, rule, dsw2P7AkhMornsTowers, "dsw2/ame")) yield return z;
                break;
            case "P7MornAfahsEdge":
                foreach (var z in DtSavTowerNavigation(viewer, rule, dsw2P7MornAfahTowers, "dsw2/mae")) yield return z;
                break;
            case "P7Trinity":
                foreach (var z in EwExBaitNavigation(viewer, rule, dsw2P7TrinityBaits, true)) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> Dsw2Damage(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P2StrengthOfTheWard1LightningStorm":
                foreach (var d in EwExUniformStackSpreadDamage([], dsw2LightningSpreads)) yield return d; break;
            case "P2StrengthOfTheWard2SpreadStack":
                foreach (var d in EwExUniformStackSpreadDamage([], dsw2Sotw2Spreads)) yield return d; break;
            case "P2StrengthOfTheWard2Towers":
                foreach (var d in DtSavTowerDamage(dsw2P2Conviction1Towers)) yield return d; break;
            case "P2SanctityOfTheWard1Sever":
                foreach (var d in EwExUniformStackSpreadDamage(dsw2SeverStacks, [])) yield return d; break;
            case "P2SanctityOfTheWard2Towers1":
                foreach (var d in DtSavTowerDamage(dsw2Sotw2Towers1)) yield return d; break;
            case "P2SanctityOfTheWard2Towers2":
                foreach (var d in DtSavTowerDamage(dsw2Sotw2Towers2)) yield return d; break;
            case "P3DiveFromGrace":
                foreach (var d in DtSavTowerDamage(dsw2DiveTowers)) yield return d; break;
            case "P3DarkdragonDiveCounter":
                foreach (var d in DtSavTowerDamage(dsw2CounterTowers)) yield return d; break;
            case "P5WrathOfTheHeavensSkywardLeap":
                foreach (var d in EwExUniformStackSpreadDamage([], dsw2P5SkywardSpreads, raidwideOnResolve: false)) yield return d; break;
            case "P5WrathOfTheHeavensSpiralPierce":
                foreach (var d in EwExBaitDamage(dsw2P5SpiralBaits, false, "Tankbuster")) yield return d; break;
            case "P5WrathOfTheHeavensChainLightning":
                foreach (var d in EwExUniformStackSpreadDamage([], dsw2P5LightningSpreads)) yield return d; break;
            case "P5WrathOfTheHeavensAscalonsMercyRevealed":
                foreach (var d in EwExBaitDamage(dsw2P5MercyBaits, false, "Raidwide")) yield return d; break;
            case "P5DeathOfTheHeavensLightningStorm":
                foreach (var d in EwExUniformStackSpreadDamage([], dsw2P5DeathLightningSpreads)) yield return d; break;
            case "P6AkhAfah":
                foreach (var d in EwExUniformStackSpreadDamage(dsw2P6AkhAfahStacks, [])) yield return d; break;
            case "P6MortalVow":
                foreach (var d in EwExUniformStackSpreadDamage(dsw2P6VowStacks, dsw2P6VowSpreads, raidwideOnResolve: false)) yield return d; break;
            case "P6AkhMorn":
                foreach (var d in EwExUniformStackSpreadDamage(dsw2P6AkhMornStacks, [])) yield return d; break;
            case "P6SpreadingEntangledFlames":
                foreach (var d in EwExUniformStackSpreadDamage(dsw2P6FlameStacks, dsw2P6FlameSpreads)) yield return d; break;
            case "P6WyrmsbreathTankbusterShared":
                foreach (var d in DtSavSharedTbDamage(dsw2P6WyrmSharedTb)) yield return d; break;
            case "P7AkhMornsEdge":
                foreach (var d in DtSavTowerDamage(dsw2P7AkhMornsTowers)) yield return d; break;
            case "P7MornAfahsEdge":
                foreach (var d in DtSavTowerDamage(dsw2P7MornAfahTowers)) yield return d; break;
        }
    }

    internal IEnumerable<(float Center, float HalfWidth, DateTime Activation)> Dsw2Directions(ReplayActorState viewer)
    {
        if (!Active) yield break;
        IEnumerable<(float, float, DateTime)> GazeFor(Dsw2GazeState g)
        {
            if (!g.Active || g.NumCasts != 0) yield break;
            var r = g.EnableHints ? 10000f : 0f;
            foreach (var eyePos in new[] { g.EyePos, g.Boss!.Actor.Position })
            {
                if (DistanceSquared(eyePos, viewer.Position) <= r * r)
                {
                    var ang = SbExAngleFromDirection(eyePos.X - viewer.Position.X, eyePos.Z - viewer.Position.Z);
                    yield return (ang, 45f * (MathF.PI / 180f), g.Activation);
                }
            }
        }
        if (SbUltHas("P2SanctityOfTheWard1Gaze"))
            foreach (var d in GazeFor(dsw2P2Gaze)) yield return d;
        if (SbUltHas("P5DeathOfTheHeavensGaze"))
            foreach (var d in GazeFor(dsw2P5Gaze)) yield return d;
    }

    internal (string Mode, DateTime Activation)? StormbloodUltimateSpecialMode(BozjaActor? viewer)
    {
        if (IsTEA) return TeaSpecialMode(viewer);
        if (IsDMU) return DmuSpecialMode(viewer);
        if (!IsDSW2 || !Active || !SbUltHas("P6TouchdownPyretic") || viewer == null) return null;
        var slot = SbExSlot(viewer);
        if (slot is < 0 or >= 64) return null;
        var act = dsw2P6PyreticStay[slot];
        return act != default ? ("Pyretic", act) : null;
    }

    // ---- Small geometric / safe-spot helpers ----
    private bool Dsw2ChargeHitsNonTanks(BozjaActor source, BozjaActor target)
    {
        var dx = target.Actor.Position.X - source.Actor.Position.X;
        var dz = target.Actor.Position.Z - source.Actor.Position.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        var (sin, cos) = EwExDir(SbExAngleFromDirection(dx, dz));
        return SbExLivingParty(false).Any(p => !AlthykTank(p.Actor) && SbExRectCheck(p.Actor.Actor.Position, source.Actor.Position, sin, cos, len, 0f, 4f));
    }

    private bool Dsw2IsInChargeAoe(BozjaActor player)
    {
        foreach (var s in dsw2Sotw2ChargeSources)
        {
            if (Actors.GetValueOrDefault(s.ObservedTether.Target) is not { } t) continue;
            var dx = t.Actor.Position.X - s.Actor.Position.X;
            var dz = t.Actor.Position.Z - s.Actor.Position.Z;
            var len = MathF.Sqrt(dx * dx + dz * dz);
            var (sin, cos) = EwExDir(SbExAngleFromDirection(dx, dz));
            if (SbExRectCheck(player.Actor.Position, s.Actor.Position, sin, cos, len, 0f, 4f)) return true;
        }
        return false;
    }

    private static bool Dsw2GazeHit(Dsw2GazeState g, BozjaActor viewer)
    {
        if (!g.Active || g.NumCasts != 0 || g.Boss == null) return false;
        var r = g.EnableHints ? 10000f : 0f;
        foreach (var eyePos in new[] { g.EyePos, g.Boss.Actor.Position })
        {
            if (DistanceSquared(eyePos, viewer.Actor.Position) > r * r) continue;
            if (EyeDanger(new(0, eyePos, g.Activation, false), viewer.Actor)) return true;
        }
        return false;
    }

    private IEnumerable<Vector3> Dsw2Sotw2SafeSpots(BozjaActor player)
    {
        Vector3 At(float dir) => EndwalkerUltimateCatalog.DSW1Center + new Vector3(20f * MathF.Sin(dir), 0f, 20f * MathF.Cos(dir));
        var deg = MathF.PI / 180f;
        if (dsw2Sotw2Spreads.Any(s => ReferenceEquals(s.Target, player)))
        {
            if (!dsw2Sotw2LeapsDone)
            {
                yield return At(dsw2Sotw2StackDir + 100f * deg);
                yield return At(dsw2Sotw2StackDir + 180f * deg);
                yield return At(dsw2Sotw2StackDir - 100f * deg);
            }
        }
        else if (dsw2Sotw2LeftCharge?.ObservedTether.Target == player.Actor.Id)
            yield return At(dsw2Sotw2StackDir - 18f * deg);
        else if (dsw2Sotw2RightCharge?.ObservedTether.Target == player.Actor.Id)
            yield return At(dsw2Sotw2StackDir + 18f * deg);
        else if (!dsw2Sotw2RageDone)
            yield return At(dsw2Sotw2StackDir);
    }

    private IEnumerable<Vector3> Dsw2Sotw1Offsets()
    {
        var rad = MathF.PI / 180f;
        Vector3 Off(float offDeg)
        {
            var dir = dsw2Sotw1SeverDir + (dsw2FlareChargeAngle < 0f ? -1f : 1f) * (offDeg * rad);
            return new(20f * MathF.Sin(dir), 0f, 20f * MathF.Cos(dir));
        }
        var count = dsw2FlareCharges[0].Spheres.Count;
        if (count > (dsw2Sotw1ChargeEarly ? 6 : 4)) yield return Off(dsw2Sotw1ChargeEarly ? 15f : 11.7f);
        if (count > 0) yield return Off(33.3f);
    }

    private IEnumerable<Vector3> Dsw2DiveSafeSpots(int slot)
    {
        if (!dsw2DiveHaveDir) yield break;
        var dirStack = new Vector3(0f, 0f, -7f);
        var dirFwd = new Vector3(-7f, 0f, 0f);
        var st = dsw2DivePlayers[slot];
        var baitOrder = Dsw2DiveJumps switch { < 3 => 1, < 5 => 2, < 8 => 3, _ => -1 };
        if (st.JumpOrder == baitOrder)
        {
            var origin = EndwalkerUltimateCatalog.DSW1Center + (st.JumpOrder == 2 ? dirStack * 0.8f : Vector3.Zero);
            if (st.AssignedSpot is 0 or 1) yield return origin - dirFwd;
            if (st.AssignedSpot is 0 or 2 && st.JumpOrder != 2) yield return origin - dirStack;
            if (st.AssignedSpot is 0 or 3) yield return origin + dirFwd;
        }
        else if (Dsw2DiveJumps < (st.JumpOrder == 3 ? 3 : 8))
        {
            yield return EndwalkerUltimateCatalog.DSW1Center + dirStack;
        }
    }

    private Vector3 Dsw2P5SkywardSafeSpot()
    {
        var ved = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3166u);
        if (ved == null) return default;
        var dirToNorth = SbExAngleFromDirection(ved.Actor.Position.X - EndwalkerUltimateCatalog.DSW1Center.X, ved.Actor.Position.Z - EndwalkerUltimateCatalog.DSW1Center.Z);
        var a = dirToNorth + 60f * (MathF.PI / 180f);
        return EndwalkerUltimateCatalog.DSW1Center + new Vector3(20f * MathF.Sin(a), 0f, 20f * MathF.Cos(a));
    }

    private Vector3 Dsw2P5SpiralSafeSpot(BozjaActor actor)
    {
        var bait = dsw2P5SpiralBaits.FirstOrDefault(b => ReferenceEquals(b.Target, actor));
        if (bait?.Source == null) return default;
        Vector3 toMid = default;
        foreach (var b in dsw2P5SpiralBaits)
            toMid += b.Source.Actor.Position - EndwalkerUltimateCatalog.DSW1Center;
        var relSouth = SbExAngleFromDirection(-toMid.X, -toMid.Z);
        var srcOff = bait.Source.Actor.Position - EndwalkerUltimateCatalog.DSW1Center;
        var ortho = SbExOrthoL(toMid);
        var off = (ortho.X * srcOff.X + ortho.Z * srcOff.Z > 0f ? 20f : -20f) * (MathF.PI / 180f);
        var ang = relSouth + off;
        return EndwalkerUltimateCatalog.DSW1Center + new Vector3(20f * MathF.Sin(ang), 0f, 20f * MathF.Cos(ang));
    }

    private Vector3 Dsw2P5CauterizeSafeSpot()
    {
        if (dsw2SerCharibert == null) return default;
        var d = dsw2SerCharibert.Actor.Position - EndwalkerUltimateCatalog.DSW1Center;
        var len = MathF.Sqrt(d.X * d.X + d.Z * d.Z);
        return len > 0f ? EndwalkerUltimateCatalog.DSW1Center + new Vector3(20f * d.X / len, 0f, 20f * d.Z / len) : EndwalkerUltimateCatalog.DSW1Center;
    }

    private int Dsw2P5HfFindPartner(int slot)
    {
        if (slot is < 0 or >= 64 || (dsw2P5HfBrokenTethers & (1UL << slot)) != 0 || dsw2P5HfIcons[slot] == 0) return -1;
        for (var i = 0; i < 64; ++i)
            if (i != slot && dsw2P5HfIcons[i] == dsw2P5HfIcons[slot]) return i;
        return -1;
    }

    private IEnumerable<Vector3> Dsw2P5HfPosHints(int slot)
    {
        var icon = dsw2P5HfIcons[slot];
        if (icon == 0) yield break;
        var c = EndwalkerUltimateCatalog.DSW1Center;
        var ang = SbExAngleFromDirection(dsw2P5HfRelSouth.X, dsw2P5HfRelSouth.Z) + (135f - icon * 45f) * (MathF.PI / 180f);
        var off = new Vector3(16f * MathF.Sin(ang), 0f, 16f * MathF.Cos(ang));
        Vector3 ClosestCleanse(Vector3 p) => dsw2P5HfCleanses.MinBy(x => DistanceSquared(x, p));
        switch (icon)
        {
            case 1: yield return ClosestCleanse(c + off); yield return ClosestCleanse(c - off); break;
            case 2:
            case 4:
                var cs = ClosestCleanse(c + off);
                yield return (dsw2P5HfDooms & (1UL << slot)) != 0 ? cs : c - (cs - c);
                break;
            case 3: yield return c + off; yield return c - off; break;
        }
    }

    private IEnumerable<Vector3> Dsw2P6Plume1SafeSpots(BozjaActor actor)
    {
        if (dsw2P6HallowedWingsAoe == null || dsw2P6CauterizeNAoe == null) yield break;
        var c = EndwalkerUltimateCatalog.DSW1Center;
        var safeCenter = new Vector3(c.X - (dsw2P6CauterizeNAoe.Origin.X - c.X), 0f, c.Z - (dsw2P6HallowedWingsAoe.Origin.Z - c.Z));
        var shouldBait = AlthykTank(actor);
        var xOff = (shouldBait == dsw2P6Plume1Far) ? -9f : 9f;
        if (shouldBait)
        {
            yield return safeCenter + new Vector3(xOff, 0f, 9f);
            yield return safeCenter + new Vector3(xOff, 0f, -9f);
        }
        else yield return safeCenter + new Vector3(xOff, 0f, 0f);
    }

    private IEnumerable<Vector3> Dsw2P6Plume2SafeSpots(BozjaActor actor)
    {
        if (dsw2P6HallowedWingsAoe == null || !SbUltHas("P6HotWingTail")) yield break;
        var zCoeff = dsw2P6HotWingTailAoes.Count switch { 1 => 15.75f / 11f, 2 => 4f / 11f, _ => 1f };
        var c = EndwalkerUltimateCatalog.DSW1Center;
        var safeCenter = new Vector3(c.X, 0f, c.Z - zCoeff * (dsw2P6HallowedWingsAoe.Origin.Z - c.Z));
        var shouldBait = AlthykTank(actor);
        var xOff = (shouldBait == dsw2P6Plume2Far) ? -20f : 20f;
        if (shouldBait)
        {
            yield return safeCenter;
            yield return safeCenter + new Vector3(xOff, 0f, 0f);
        }
        else yield return safeCenter + new Vector3(xOff, 0f, 0f);
    }

    private IEnumerable<Vector3> Dsw2P6FlamesSafeSpots(BozjaActor viewer)
    {
        if (!SbUltHas("P6HotWingTail")) yield break;
        var x = EndwalkerUltimateCatalog.DSW1Center.X;
        var z = EndwalkerUltimateCatalog.DSW1Center.Z + (dsw2P6HotWingTailAoes.Count != 1 ? 0f : dsw2P6VoidzonesNorth ? 10f : -10f);
        if (dsw2P6FlameSpreads.Any(s => ReferenceEquals(s.Target, viewer)))
        {
            yield return new(x - 18f, 0f, z);
            yield return new(x - 12f, 0f, z);
            yield return new(x - 6f, 0f, z);
            yield return new(x, 0f, z);
        }
        else
        {
            yield return new(x + 9f, 0f, z);
            yield return new(x + 18f, 0f, z);
        }
    }

    private bool Dsw2TouchdownNidhoggSide(BozjaActor p)
    {
        float DistToHitbox(BozjaActor? a) => a == null ? float.MaxValue : MathF.Sqrt(DistanceSquared(p.Actor.Position, a.Actor.Position)) - a.Actor.HitboxRadius - p.Actor.HitboxRadius;
        return DistToHitbox(dsw2P6TouchdownNidhogg) < DistToHitbox(dsw2P6TouchdownHraesvelgr);
    }

    private IEnumerable<Vector3> Dsw2P7ExaSafeSpots()
    {
        var count = dsw2P7Exaflares.Count / 3;
        for (var i = 0; i < count; ++i)
        {
            var l = dsw2P7Exaflares[i * 3];
            var safe = true;
            for (var j = 0; j < count; ++j)
            {
                if (i == j) continue;
                var o = dsw2P7Exaflares[j * 3];
                var off = l.Cast.Origin - o.Cast.Origin;
                var px = o.Advance.X * off.X + o.Advance.Z * off.Z;
                var orth = SbExOrthoL(o.Advance);
                var pz = orth.X * off.X + orth.Z * off.Z;
                if (MathF.Abs(px) < 42f || (MathF.Abs(pz) < 42f && px > 0f)) { safe = false; break; }
            }
            if (safe) yield return l.Cast.Origin;
        }
    }
}
