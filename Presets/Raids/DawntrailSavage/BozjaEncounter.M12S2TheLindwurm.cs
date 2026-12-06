using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly CircleTemplate M12S2Circle1_1 = new(1.1f);
    private static readonly CircleTemplate M12S2Circle1_25 = new(1.25f);
    private static readonly CircleTemplate M12S2Circle2 = new(2f);
    private static readonly CircleTemplate M12S2Circle3 = new(3f);
    private static readonly CircleTemplate M12S2Circle4 = new(4f);
    private static readonly CircleTemplate M12S2Circle5 = new(5f);
    private static readonly CircleTemplate M12S2Circle6 = new(6f);
    private static readonly CircleTemplate M12S2Circle8 = new(8f);
    private static readonly CircleTemplate M12S2Circle10 = new(10f);
    private static readonly CircleTemplate M12S2Circle20 = new(20f);
    private static readonly CircleTemplate M12S2SafeSpot1 = new(1f);
    private static readonly CircleTemplate M12S2SafeSpot1_5 = new(1.5f);
    private static readonly DonutTemplate M12S2Donut1_2 = new(0.6f, 1.2f);
    private static readonly DonutTemplate M12S2Donut5_60 = new(5f, 60f);
    private static readonly FanTemplate M12S2BowtieCone = new(1.2f, 60f * MathConstants.DegToRad);
    private static readonly FanTemplate M12S2Cone30_50 = new(50f, 30f * MathConstants.DegToRad);
    private static readonly FanTemplate M12S2Cone10_50 = new(50f, 10f * MathConstants.DegToRad);
    private static readonly FanTemplate M12S2Cone45_50 = new(50f, 45f * MathConstants.DegToRad);
    private static readonly FanTemplate M12S2Cone50_50 = new(50f, 50f * MathConstants.DegToRad);
    private static readonly FanTemplate M12S2Cone90_60 = new(60f, 90f * MathConstants.DegToRad);
    private static readonly FanTemplate M12S2Cone30_60 = new(60f, 30f * MathConstants.DegToRad);
    private static readonly FanTemplate M12S2Cone120_40 = new(40f, 120f * MathConstants.DegToRad);
    private static readonly FanTemplate M12S2Cone180_40 = new(40f, 180f * MathConstants.DegToRad);
    private static readonly RayRectangleTemplate M12S2DarkIIRect = RayRectangleTemplate.Symmetric(10f, 50f);

    // State counters toggled by timeline
    internal int m12s2Rep1FirstFire;
    internal int m12s2Rep1FirstDark;
    internal int m12s2Rep1SecondFire;
    internal int m12s2Rep1SecondDark;
    internal int m12s2WingedScourgeCasts;
    internal int m12s2WingedScourgeActiveCasts;
    internal int m12s2SnakingKickCasts;
    internal int m12s2DoubleSobatBusterCasts;
    internal int m12s2DoubleSobatRepeatCasts;
    internal int m12s2EsotericCasts;
    internal int m12s2Rep2FirefallCasts;
    internal int m12s2Rep2ScaldingCasts;
    internal int m12s2Rep2ManaBurstCasts;
    internal int m12s2Rep2HeavySlamCasts;
    internal int m12s2Rep2HemorrhagicCasts;
    internal int m12s2TimelessSpiteCasts;
    internal int m12s2BloodWakeningCasts;
    internal int m12s2NetherworldCasts;
    internal int m12s2ArcanumCasts;
    internal int m12s2DreamWurmCasts;
    internal int m12s2MeteorCasts;
    internal int m12s2StoneIIICasts;
    internal int m12s2PortentCasts;
    internal int m12s2PlayerReplayCasts;
    internal int m12s2SpheresCount => m12s2ManaSpheres.Count;
    internal int m12s2DreamArenaState;
    internal int m12s2PowerGusherCasts;

    internal bool m12s2SnakingRisky;
    internal bool m12s2EsotericEnableHints = true;
    internal bool m12s2Rep2PlayersAssigned;
    internal bool m12s2Rep2WurmsAssigned;
    internal bool m12s2HaveDebuff;
    internal bool m12s2SwapDone;
    internal bool m12s2DreamWatchSpawns = true;
    internal bool m12s2PowerGusherVisible;
    internal bool m12s2PowerGusherRisky;
    internal bool m12s2PowerGusherWatchTeleport;
    internal bool m12s2ManaBurstPlayerRisky;
    internal bool m12s2DreamPlayersAssigned;
    internal bool m12s2DreamWurmsAssigned;
    internal bool m12s2DreamWurmsFinished;
    internal ulong m12s2DoomCleanseMask;

    // Generic cast collections
    private readonly Dictionary<string, List<BozjaCast>> m12s2Casts = [];

    // ---- Replication 1 ----
    private enum M12S2Rep1Assign { None, Fire, Dark }
    private sealed class M12S2Rep1FirstCaster(BozjaActor actor, bool stack, DateTime activation)
    {
        public readonly BozjaActor Actor = actor;
        public readonly bool Stack = stack;
        public readonly DateTime Activation = activation;
    }
    private readonly List<M12S2Rep1FirstCaster> m12s2Rep1FirstCasters = [];
    private readonly List<EwExStackEntry> m12s2Rep1FirstStacks = [];
    private readonly List<EwExSpreadEntry> m12s2Rep1FirstSpreads = [];

    private readonly M12S2Rep1Assign[] m12s2Rep1SecondAssign = new M12S2Rep1Assign[8];
    private readonly List<(BozjaActor Actor, M12S2Rep1Assign Element)> m12s2Rep1SecondClones = [];
    private readonly List<(BozjaActor Actor, Vector3 Position, M12S2Rep1Assign Element)> m12s2Rep1SecondFinals = [];
    private int m12s2Rep1SecondBaitFire;
    private int m12s2Rep1SecondBaitDark;
    private bool m12s2Rep1HighlightClone;

    private float m12s2WingedSecondOrient;
    private bool m12s2WingedSecondRecorded;
    private bool m12s2WingedSecondDraw;
    private readonly List<BozjaActor> m12s2WingedSecondClones = [];
    private readonly List<(Vector3 Source, DateTime Activation)> m12s2WingedSecondSources = [];

    private readonly List<(Vector3 Position, bool Stack, DateTime Activation)> m12s2Rep1SecondBaitSources = [];
    private readonly List<EwExStackEntry> m12s2Rep1SecondStacks = [];
    private readonly List<EwExSpreadEntry> m12s2Rep1SecondSpreads = [];
    private ulong m12s2Rep1FireVuln;
    private ulong m12s2Rep1DarkVuln;

    private readonly List<EwExBait> m12s2DoubleSobatBaits = [];
    private readonly List<EwExBait> m12s2EsotericBaits = [];

    // ---- Replication 2 ----
    private enum M12S2CloneShape { Boss, Cone, Spread, Stack }
    private enum M12S2Rep2Role { Boss, None, Cone1, Cone2, Stack1, Stack2, Defam1, Defam2 }
    private enum M12S2Rep3Role { Stack1, Stack2, Stack3, Stack4, Defam1, Defam2, Defam3, Defam4 }
    private enum M12S2Element { None, Wind, Dark, Earth, Fire }

    private sealed class M12S2PlayerClone(BozjaActor actor, float angleRad, int spawnOrder, int clockIdx)
    {
        public readonly BozjaActor Actor = actor;
        public readonly float PositionAngle = angleRad;
        public readonly int SpawnOrder = spawnOrder;
        public readonly int Clock = clockIdx; // 0=N .. 7=NW
        public int WantedRole = -1;
    }

    private sealed class M12S2WurmClone(BozjaActor actor, float angleRad, int spawnOrder)
    {
        public readonly BozjaActor Actor = actor;
        public readonly float PositionAngle = angleRad;
        public readonly int SpawnOrder = spawnOrder;
        public int AssignedRole;
        public bool Locked;
        public BozjaActor? Target;
        public M12S2CloneShape? Shape;
    }

    // Rep2 Staging
    private readonly List<M12S2PlayerClone> m12s2Rep2PlayerClones = [];
    private readonly List<M12S2WurmClone> m12s2Rep2WurmClones = [];
    private readonly M12S2PlayerClone?[] m12s2Rep2PlayersBySlot = new M12S2PlayerClone?[8];
    private readonly M12S2WurmClone?[] m12s2Rep2WurmsBySlot = new M12S2WurmClone?[8];
    private bool m12s2Rep2WurmsOrganized;
    private int m12s2Rep2TotalPlayerSpawns;
    private int m12s2Rep2TotalCloneSpawns;

    // Rep2 Active mechanics
    private readonly List<EwExSpreadEntry> m12s2Rep2FirefallSpreads = [];
    private BozjaActor? m12s2Rep2ScaldingSource;
    private Vector3? m12s2Rep2ScaldingSourcePos;
    private DateTime m12s2Rep2ScaldingActivation;
    private ulong m12s2Rep2ScaldingTargets;
    private readonly List<EwExBait> m12s2Rep2ScaldingBaits = [];

    private readonly List<EwExSpreadEntry> m12s2Rep2ManaBurstSpreads = [];
    private readonly List<EwExStackEntry> m12s2Rep2HeavySlamStacks = [];
    private ulong m12s2Rep2HemorrhagicTargets;
    private DateTime m12s2Rep2HemorrhagicActivation;
    private readonly List<EwExBait> m12s2Rep2HemorrhagicBaits = [];

    private readonly List<(BozjaActor Understudy, M12S2CloneShape Shape, int Order)> m12s2Rep2ReplayOrder = [];
    private sealed record M12S2ReenactAoe(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation);
    private readonly List<M12S2ReenactAoe?> m12s2Rep2ReenactAoes = [];
    private readonly List<(Vector3? Position, DateTime Activation)> m12s2Rep2ReenactTowers = [];
    private readonly List<(BozjaActor? Source, DateTime Activation)> m12s2Rep2ReenactWaves = [];
    private ulong m12s2Rep2ReenactWaveTargets;
    private readonly List<EwExBait> m12s2Rep2ReenactWaveBaits = [];

    private bool m12s2TimelessFar;
    private DateTime m12s2TimelessActivation;
    private readonly List<EwExStackEntry> m12s2TimelessStacks = [];

    // ---- Blood Mana ----
    private enum M12S2SphereShape { BlueSphere, GreenDonut, PurpleBowtie, OrangeBowtie }
    private sealed class M12S2Sphere(BozjaActor actor, M12S2SphereShape shape, Vector3 origin)
    {
        public readonly BozjaActor Actor = actor;
        public readonly M12S2SphereShape Shape = shape;
        public readonly Vector3 Origin = origin;
        public int Side;
        public int Order;
    }
    private sealed class M12S2BlackHole(Vector3 pos)
    {
        public readonly Vector3 Position = pos;
        public readonly M12S2SphereShape[][] Waves = [new M12S2SphereShape[4], new M12S2SphereShape[4]];
        public readonly int[] WaveCounts = new int[2];
    }
    private readonly List<M12S2Sphere> m12s2ManaSpheres = [];
    private readonly M12S2BlackHole[] m12s2BlackHoles = [new(new(90f, 0f, 100f)), new(new(110f, 0f, 100f))];
    private readonly M12S2SphereShape[] m12s2CloseShapes = new M12S2SphereShape[4];
    private int m12s2CloseShapeCount;
    private int m12s2CloseSide = -1;
    private readonly int[] m12s2ManaLetters = new int[8]; // 0=None, 1=A, 2=B

    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> m12s2BloodWave1 = [];
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> m12s2BloodWave2 = [];
    private int m12s2BloodWave1Resolved;
    private int m12s2BloodWave2Resolved;
    private int m12s2BloodActiveWave = -1;

    private ulong m12s2NetherForbidden;
    private DateTime m12s2NetherActivation;
    private bool m12s2NetherFar;
    private readonly List<EwExStackEntry> m12s2NetherStacks = [];

    // ---- Idyllic Dream ----
    private readonly List<M12S2PlayerClone> m12s2DreamPlayerClones = [];
    private readonly List<M12S2WurmClone> m12s2DreamWurmClones = [];
    private readonly M12S2PlayerClone?[] m12s2DreamPlayersBySlot = new M12S2PlayerClone?[8];
    private readonly M12S2WurmClone?[] m12s2DreamWurmsBySlot = new M12S2WurmClone?[8];
    private bool m12s2DreamWurmsOrganized;
    private int m12s2DreamTotalPlayerSpawns;
    private int m12s2DreamTotalCloneSpawns;

    private DateTime m12s2DreamArenaPredictAct;
    private sealed record M12S2PowerGusherEntry(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation, bool IsCone);
    private readonly List<M12S2PowerGusherEntry> m12s2PowerGusherPredicted = [];
    private readonly List<M12S2PowerGusherEntry> m12s2PowerGusherPortaled = [];

    private readonly List<EwExSpreadEntry> m12s2ArcanumSpreads = [];
    private readonly List<(BozjaActor Target, M12S2CloneShape Shape, DateTime Activation)> m12s2DreamWurmStored = [];
    private readonly List<EwExStackEntry> m12s2DreamWurmStacks = [];
    private readonly List<EwExSpreadEntry> m12s2DreamWurmSpreads = [];

    private readonly int[] m12s2SharedTowerAssignments = [-1, -1, -1, -1, -1, -1, -1, -1];
    private readonly M12S2Element[] m12s2SharedTowerElements = new M12S2Element[8];
    private readonly Vector3[] m12s2SharedTowerPositions = new Vector3[8];

    private sealed record M12S2MeteorEntry(BozjaActor Actor, M12S2Element Element);
    private readonly List<M12S2MeteorEntry> m12s2Meteors = [];
    private readonly List<DtSavTower> m12s2MeteorTowers = [];
    private ulong m12s2LightVuln;
    private bool m12s2MeteorDrawIcons;

    private readonly List<(BozjaActor Source, DateTime Activation)> m12s2DarkIISources = [];
    private readonly List<EwExBait> m12s2DarkIIBaits = [];
    private readonly List<(Vector3 Origin, float Distance, DateTime Activation)> m12s2WindTowerKbs = [];
    private bool m12s2WindTowerInit;

    private readonly List<BozjaActor> m12s2HotBloodedSources = [];
    private DateTime m12s2HotBloodedAct;
    private bool m12s2HotBloodedResolved;
    private readonly DateTime[] m12s2HotBloodedStay = new DateTime[8];

    private ulong m12s2DoomSlots;

    private sealed class M12S2PortentEntry(BozjaActor source, bool far, DateTime expire)
    {
        public readonly BozjaActor Source = source;
        public readonly bool Far = far;
        public readonly DateTime Expire = expire;
    }
    private readonly List<M12S2PortentEntry> m12s2PortentSources = [];
    private readonly List<EwExBait> m12s2PortentBaits = [];

    private readonly List<(Vector3 Origin, DateTime Activation)> m12s2ManaBurstPlayerPredicted = [];
    private readonly List<DtSavTower> m12s2HeavySlamPlayerTowers = [];

    private static readonly string[] M12S2ClockNames = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];
    private static readonly string[] M12S2Rep2RoleNames = ["Boss", "None", "Cone (CW)", "Cone (CCW)", "Stack (CW)", "Stack (CCW)", "Defamation (CW)", "Defamation (CCW)"];
    private static readonly string[] M12S2Rep3RoleNames = ["Stack N1", "Stack N2", "Stack S1", "Stack S2", "Defamation N1", "Defamation N2", "Defamation S1", "Defamation S2"];

    private static float M12S2NormRad(float angle)
    {
        while (angle > MathF.PI) angle -= MathF.Tau;
        while (angle <= -MathF.PI) angle += MathF.Tau;
        return angle;
    }

    private static float M12S2ToBossModAngleRad(Vector3 delta)
    {
        if (delta.X == 0f && delta.Z == 0f) return 0f;
        var a = MathF.Atan2(delta.X, delta.Z);
        return M12S2NormRad(a);
    }

    private static int M12S2ClosestClock(float rad)
    {
        var best = 0;
        var bestDiff = float.MaxValue;
        for (var i = 0; i < 8; ++i)
        {
            var cRad = M12S2NormRad((180f - i * 45f) * MathConstants.DegToRad);
            var diff = MathF.Abs(cRad - rad);
            if (diff < bestDiff) { bestDiff = diff; best = i; }
        }
        return best;
    }

    private static float M12S2ClockAngleRad(int c) => M12S2NormRad((180f - c * 45f) * MathConstants.DegToRad);

    private static (float X, float Z) M12S2Dir(float rad)
    {
        var (s, c) = MathF.SinCos(rad);
        return (s, c);
    }

    private void ClearM12S2()
    {
        m12s2Rep1FirstFire = 0;
        m12s2Rep1FirstDark = 0;
        m12s2Rep1SecondFire = 0;
        m12s2Rep1SecondDark = 0;
        m12s2WingedScourgeCasts = 0;
        m12s2WingedScourgeActiveCasts = 0;
        m12s2SnakingKickCasts = 0;
        m12s2DoubleSobatBusterCasts = 0;
        m12s2DoubleSobatRepeatCasts = 0;
        m12s2EsotericCasts = 0;
        m12s2Rep2FirefallCasts = 0;
        m12s2Rep2ScaldingCasts = 0;
        m12s2Rep2ManaBurstCasts = 0;
        m12s2Rep2HeavySlamCasts = 0;
        m12s2Rep2HemorrhagicCasts = 0;
        m12s2TimelessSpiteCasts = 0;
        m12s2BloodWakeningCasts = 0;
        m12s2NetherworldCasts = 0;
        m12s2ArcanumCasts = 0;
        m12s2DreamWurmCasts = 0;
        m12s2MeteorCasts = 0;
        m12s2StoneIIICasts = 0;
        m12s2PortentCasts = 0;
        m12s2PlayerReplayCasts = 0;
        m12s2DreamArenaState = 0;
        m12s2PowerGusherCasts = 0;

        m12s2SnakingRisky = false;
        m12s2EsotericEnableHints = true;
        m12s2Rep2PlayersAssigned = false;
        m12s2Rep2WurmsAssigned = false;
        m12s2HaveDebuff = false;
        m12s2SwapDone = false;
        m12s2DreamWatchSpawns = true;
        m12s2PowerGusherVisible = false;
        m12s2PowerGusherRisky = false;
        m12s2PowerGusherWatchTeleport = false;
        m12s2ManaBurstPlayerRisky = false;
        m12s2DreamPlayersAssigned = false;
        m12s2DreamWurmsAssigned = false;
        m12s2DreamWurmsFinished = false;
        m12s2DoomCleanseMask = 0;

        m12s2Casts.Clear();
        m12s2Rep1FirstCasters.Clear();
        m12s2Rep1FirstStacks.Clear();
        m12s2Rep1FirstSpreads.Clear();
        Array.Clear(m12s2Rep1SecondAssign);
        m12s2Rep1SecondClones.Clear();
        m12s2Rep1SecondFinals.Clear();
        m12s2Rep1SecondBaitFire = 0;
        m12s2Rep1SecondBaitDark = 0;
        m12s2Rep1HighlightClone = false;
        m12s2WingedSecondOrient = 0f;
        m12s2WingedSecondRecorded = false;
        m12s2WingedSecondDraw = false;
        m12s2WingedSecondClones.Clear();
        m12s2WingedSecondSources.Clear();
        m12s2Rep1SecondBaitSources.Clear();
        m12s2Rep1SecondStacks.Clear();
        m12s2Rep1SecondSpreads.Clear();
        m12s2Rep1FireVuln = 0;
        m12s2Rep1DarkVuln = 0;
        m12s2DoubleSobatBaits.Clear();
        m12s2EsotericBaits.Clear();

        m12s2Rep2PlayerClones.Clear();
        m12s2Rep2WurmClones.Clear();
        Array.Clear(m12s2Rep2PlayersBySlot);
        Array.Clear(m12s2Rep2WurmsBySlot);
        m12s2Rep2WurmsOrganized = false;
        m12s2Rep2TotalPlayerSpawns = 0;
        m12s2Rep2TotalCloneSpawns = 0;
        m12s2Rep2FirefallSpreads.Clear();
        m12s2Rep2ScaldingSource = null;
        m12s2Rep2ScaldingSourcePos = null;
        m12s2Rep2ScaldingActivation = default;
        m12s2Rep2ScaldingTargets = 0;
        m12s2Rep2ScaldingBaits.Clear();
        m12s2Rep2ManaBurstSpreads.Clear();
        m12s2Rep2HeavySlamStacks.Clear();
        m12s2Rep2HemorrhagicTargets = 0;
        m12s2Rep2HemorrhagicActivation = default;
        m12s2Rep2HemorrhagicBaits.Clear();
        m12s2Rep2ReplayOrder.Clear();
        m12s2Rep2ReenactAoes.Clear();
        m12s2Rep2ReenactTowers.Clear();
        m12s2Rep2ReenactWaves.Clear();
        m12s2Rep2ReenactWaveTargets = 0;
        m12s2Rep2ReenactWaveBaits.Clear();
        m12s2TimelessFar = false;
        m12s2TimelessActivation = default;
        m12s2TimelessStacks.Clear();

        m12s2ManaSpheres.Clear();
        foreach (var bh in m12s2BlackHoles) Array.Clear(bh.WaveCounts);
        m12s2CloseShapeCount = 0;
        m12s2CloseSide = -1;
        Array.Clear(m12s2ManaLetters);
        m12s2BloodWave1.Clear();
        m12s2BloodWave2.Clear();
        m12s2BloodWave1Resolved = 0;
        m12s2BloodWave2Resolved = 0;
        m12s2BloodActiveWave = -1;
        m12s2NetherForbidden = 0;
        m12s2NetherActivation = default;
        m12s2NetherFar = false;
        m12s2NetherStacks.Clear();

        m12s2DreamPlayerClones.Clear();
        m12s2DreamWurmClones.Clear();
        Array.Clear(m12s2DreamPlayersBySlot);
        Array.Clear(m12s2DreamWurmsBySlot);
        m12s2DreamWurmsOrganized = false;
        m12s2DreamTotalPlayerSpawns = 0;
        m12s2DreamTotalCloneSpawns = 0;
        m12s2DreamArenaPredictAct = default;
        m12s2PowerGusherPredicted.Clear();
        m12s2PowerGusherPortaled.Clear();
        m12s2ArcanumSpreads.Clear();
        m12s2DreamWurmStored.Clear();
        m12s2DreamWurmStacks.Clear();
        m12s2DreamWurmSpreads.Clear();
        Array.Fill(m12s2SharedTowerAssignments, -1);
        Array.Clear(m12s2SharedTowerElements);
        Array.Clear(m12s2SharedTowerPositions);
        m12s2Meteors.Clear();
        m12s2MeteorTowers.Clear();
        m12s2LightVuln = 0;
        m12s2MeteorDrawIcons = false;
        m12s2DarkIISources.Clear();
        m12s2DarkIIBaits.Clear();
        m12s2WindTowerKbs.Clear();
        m12s2WindTowerInit = false;
        m12s2HotBloodedSources.Clear();
        m12s2HotBloodedAct = default;
        m12s2HotBloodedResolved = false;
        Array.Clear(m12s2HotBloodedStay);
        m12s2DoomSlots = 0;
        m12s2PortentSources.Clear();
        m12s2PortentBaits.Clear();
        m12s2ManaBurstPlayerPredicted.Clear();
        m12s2HeavySlamPlayerTowers.Clear();
    }

    private void ClearM12S2Rule(string name)
    {
        m12s2Casts.Remove(name);
        switch (name)
        {
            case "WingedScourge":
                m12s2WingedScourgeCasts = 0;
                m12s2WingedScourgeActiveCasts = 0;
                break;
            case "SnakingKick":
                m12s2SnakingKickCasts = 0;
                m12s2SnakingRisky = false;
                break;
            case "DoubleSobatRepeat":
                m12s2DoubleSobatRepeatCasts = 0;
                break;
            case "MightyMagicTopTierSlamFirstBait":
                m12s2Rep1FirstCasters.Clear();
                m12s2Rep1FirstStacks.Clear();
                m12s2Rep1FirstSpreads.Clear();
                m12s2Rep1FirstFire = 0;
                m12s2Rep1FirstDark = 0;
                break;
            case "Replication1SecondBait":
                Array.Clear(m12s2Rep1SecondAssign);
                m12s2Rep1SecondClones.Clear();
                m12s2Rep1SecondFinals.Clear();
                m12s2Rep1SecondBaitFire = 0;
                m12s2Rep1SecondBaitDark = 0;
                m12s2Rep1HighlightClone = false;
                break;
            case "WingedScourgeSecond":
                m12s2WingedSecondOrient = 0f;
                m12s2WingedSecondRecorded = false;
                m12s2WingedSecondDraw = false;
                m12s2WingedSecondClones.Clear();
                m12s2WingedSecondSources.Clear();
                break;
            case "MightyMagicTopTierSlamSecondBait":
                m12s2Rep1SecondBaitSources.Clear();
                m12s2Rep1SecondStacks.Clear();
                m12s2Rep1SecondSpreads.Clear();
                m12s2Rep1SecondFire = 0;
                m12s2Rep1SecondDark = 0;
                m12s2Rep1FireVuln = 0;
                m12s2Rep1DarkVuln = 0;
                break;
            case "DoubleSobatBuster":
                m12s2DoubleSobatBusterCasts = 0;
                m12s2DoubleSobatBaits.Clear();
                break;
            case "EsotericFinisher":
                m12s2EsotericCasts = 0;
                m12s2EsotericBaits.Clear();
                break;
            case "Replication2Staging":
                m12s2Rep2PlayersAssigned = false;
                m12s2Rep2WurmsAssigned = false;
                m12s2Rep2PlayerClones.Clear();
                m12s2Rep2WurmClones.Clear();
                Array.Clear(m12s2Rep2PlayersBySlot);
                Array.Clear(m12s2Rep2WurmsBySlot);
                m12s2Rep2WurmsOrganized = false;
                m12s2Rep2TotalPlayerSpawns = 0;
                m12s2Rep2TotalCloneSpawns = 0;
                break;
            case "Replication2FirefallSplash":
                m12s2Rep2FirefallCasts = 0;
                m12s2Rep2FirefallSpreads.Clear();
                break;
            case "Replication2ScaldingWaves":
                m12s2Rep2ScaldingCasts = 0;
                m12s2Rep2ScaldingSource = null;
                m12s2Rep2ScaldingSourcePos = null;
                m12s2Rep2ScaldingActivation = default;
                m12s2Rep2ScaldingTargets = 0;
                m12s2Rep2ScaldingBaits.Clear();
                break;
            case "Replication2ManaBurst":
                m12s2Rep2ManaBurstCasts = 0;
                m12s2Rep2ManaBurstSpreads.Clear();
                break;
            case "Replication2HeavySlam":
                m12s2Rep2HeavySlamCasts = 0;
                m12s2Rep2HeavySlamStacks.Clear();
                break;
            case "Replication2HemorrhagicProjection":
                m12s2Rep2HemorrhagicCasts = 0;
                m12s2Rep2HemorrhagicTargets = 0;
                m12s2Rep2HemorrhagicActivation = default;
                m12s2Rep2HemorrhagicBaits.Clear();
                break;
            case "Replication2ReenactmentOrder":
                m12s2Rep2ReplayOrder.Clear();
                break;
            case "Replication2ReenactmentAOEs":
                m12s2Rep2ReenactAoes.Clear();
                break;
            case "Replication2ReenactmentTowers":
                m12s2Rep2ReenactTowers.Clear();
                break;
            case "Replication2ReenactmentScaldingWaves":
                m12s2Rep2ReenactWaves.Clear();
                m12s2Rep2ReenactWaveTargets = 0;
                m12s2Rep2ReenactWaveBaits.Clear();
                break;
            case "Replication2TimelessSpite":
                m12s2TimelessSpiteCasts = 0;
                m12s2TimelessFar = false;
                m12s2TimelessActivation = default;
                m12s2TimelessStacks.Clear();
                break;
            case "ManaSphere":
                m12s2HaveDebuff = false;
                m12s2SwapDone = false;
                m12s2ManaSpheres.Clear();
                foreach (var bh in m12s2BlackHoles) Array.Clear(bh.WaveCounts);
                m12s2CloseShapeCount = 0;
                m12s2CloseSide = -1;
                Array.Clear(m12s2ManaLetters);
                break;
            case "BloodWakeningReplay":
                m12s2BloodWakeningCasts = 0;
                m12s2BloodWave1.Clear();
                m12s2BloodWave2.Clear();
                m12s2BloodWave1Resolved = 0;
                m12s2BloodWave2Resolved = 0;
                m12s2BloodActiveWave = -1;
                break;
            case "Netherworld":
                m12s2NetherworldCasts = 0;
                m12s2NetherForbidden = 0;
                m12s2NetherActivation = default;
                m12s2NetherFar = false;
                m12s2NetherStacks.Clear();
                break;
            case "IdyllicDreamArena":
                m12s2DreamArenaPredictAct = default;
                m12s2DreamArenaState = 0;
                Arena = DawntrailSavageCatalog.M12SP2DefaultArena;
                dtSavSampleRadius = Definition.SampleRadius;
                break;
            case "IdyllicDreamStaging":
                m12s2DreamPlayersAssigned = false;
                m12s2DreamWurmsAssigned = false;
                m12s2DreamWurmsFinished = false;
                m12s2DreamWatchSpawns = true;
                m12s2DreamPlayerClones.Clear();
                m12s2DreamWurmClones.Clear();
                Array.Clear(m12s2DreamPlayersBySlot);
                Array.Clear(m12s2DreamWurmsBySlot);
                m12s2DreamWurmsOrganized = false;
                m12s2DreamTotalPlayerSpawns = 0;
                m12s2DreamTotalCloneSpawns = 0;
                break;
            case "IdyllicDreamPowerGusherSnakingKick":
                m12s2PowerGusherCasts = 0;
                m12s2PowerGusherVisible = false;
                m12s2PowerGusherRisky = false;
                m12s2PowerGusherWatchTeleport = false;
                m12s2PowerGusherPredicted.Clear();
                m12s2PowerGusherPortaled.Clear();
                break;
            case "ArcadianArcanum":
                m12s2ArcanumCasts = 0;
                m12s2ArcanumSpreads.Clear();
                break;
            case "IdyllicDreamWurmStackSpread":
                m12s2DreamWurmCasts = 0;
                m12s2DreamWurmStored.Clear();
                m12s2DreamWurmStacks.Clear();
                m12s2DreamWurmSpreads.Clear();
                break;
            case "IdyllicDreamSharedState":
                Array.Fill(m12s2SharedTowerAssignments, -1);
                Array.Clear(m12s2SharedTowerElements);
                Array.Clear(m12s2SharedTowerPositions);
                break;
            case "IdyllicDreamElementalMeteor":
                m12s2MeteorCasts = 0;
                m12s2Meteors.Clear();
                m12s2MeteorTowers.Clear();
                m12s2LightVuln = 0;
                m12s2MeteorDrawIcons = false;
                break;
            case "IdyllicDreamLindwurmsDarkII":
                m12s2DarkIISources.Clear();
                m12s2DarkIIBaits.Clear();
                break;
            case "IdyllicDreamWindTower":
                m12s2WindTowerKbs.Clear();
                m12s2WindTowerInit = false;
                break;
            case "IdyllicDreamHotBlooded":
                m12s2HotBloodedSources.Clear();
                m12s2HotBloodedAct = default;
                m12s2HotBloodedResolved = false;
                Array.Clear(m12s2HotBloodedStay);
                break;
            case "IdyllicDreamDoom":
                m12s2DoomSlots = 0;
                m12s2DoomCleanseMask = 0;
                break;
            case "LindwurmsStoneIII":
                m12s2StoneIIICasts = 0;
                break;
            case "LindwurmsPortent":
                m12s2PortentCasts = 0;
                m12s2PortentSources.Clear();
                m12s2PortentBaits.Clear();
                break;
            case "IdyllicDreamManaBurstPlayer":
                m12s2ManaBurstPlayerRisky = false;
                m12s2ManaBurstPlayerPredicted.Clear();
                break;
            case "IdyllicDreamHeavySlamPlayer":
                m12s2HeavySlamPlayerTowers.Clear();
                break;
            case "IdyllicDreamPlayerCastCounter":
                m12s2PlayerReplayCasts = 0;
                break;
        }
    }

    private void ReplayM12S2Rule(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Replication2Staging":
                foreach (var a in Actors.Values)
                {
                    if (a.Tether is { Id: not 0 } rt)
                        M12S2Tether(a, (rt.Id, rt.TargetId), rule);
                }
                break;
            case "MightyMagicTopTierSlamSecondBait":
            case "ManaSphere":
            case "IdyllicDreamElementalMeteor":
            case "IdyllicDreamHotBlooded":
            case "IdyllicDreamDoom":
            case "LindwurmsPortent":
                foreach (var a in Actors.Values)
                    foreach (var s in a.Statuses.OfType<ReplayStatus>())
                        M12S2Status(a, s, true, rule);
                break;
            case "EsotericFinisher":
                M12S2InitEsotericFinisher();
                break;
            case "Replication2FirefallSplash":
                M12S2InitRep2FirefallSplash();
                break;
            case "Replication2ScaldingWaves":
                M12S2InitRep2ScaldingWaves();
                break;
            case "Replication2ManaBurst":
                M12S2InitRep2ManaBurst();
                break;
            case "Replication2HeavySlam":
                M12S2InitRep2HeavySlam();
                break;
            case "Replication2HemorrhagicProjection":
                M12S2InitRep2Hemorrhagic();
                break;
            case "IdyllicDreamWurmStackSpread":
                M12S2InitDreamWurmStackSpread();
                break;
            case "IdyllicDreamHotBlooded_Init":
                break;
        }
        if (rule.Component == "IdyllicDreamHotBlooded")
            M12S2InitHotBlooded();
    }

    internal void M12S2ArenaPredict(double seconds)
    {
        m12s2DreamArenaPredictAct = Now.AddSeconds(seconds);
    }

    internal void M12S2CreateMeteorTowers()
    {
        if (!DtSavHas("IdyllicDreamElementalMeteor")) return;
        m12s2MeteorDrawIcons = true;
        var act = Now.AddSeconds(8.4d);
        for (var i = 0; i < m12s2Meteors.Count; ++i)
        {
            var m = m12s2Meteors[i];
            var forbidden = m.Element is M12S2Element.Wind or M12S2Element.Dark ? m12s2LightVuln : ~m12s2LightVuln;
            m12s2MeteorTowers.Add(new(m.Actor.Actor.Position, 3f, 1, 1, forbidden, act));
        }
    }

    internal void M12S2PredictPlayerReplay(int spawnOrder)
    {
        var act = Now.AddSeconds(10d);
        foreach (var (slot, player) in SbExLivingParty(true))
        {
            if (slot is < 0 or >= 8) continue;
            var pClone = m12s2DreamPlayersBySlot[slot];
            var wClone = m12s2DreamWurmsBySlot[slot];
            if (pClone == null || wClone == null || pClone.SpawnOrder != spawnOrder) continue;
            if (DtSavHas("IdyllicDreamManaBurstPlayer") && wClone.Shape == M12S2CloneShape.Spread)
                m12s2ManaBurstPlayerPredicted.Add((pClone.Actor.Actor.Position, act));
            if (DtSavHas("IdyllicDreamHeavySlamPlayer") && wClone.Shape == M12S2CloneShape.Stack)
                m12s2HeavySlamPlayerTowers.Add(new(pClone.Actor.Actor.Position, 5f, 2, 6, 0, act));
        }
    }

    private void M12S2InitEsotericFinisher()
    {
        var party = SbExLivingParty().Select(p => p.Actor).ToArray();
        BozjaActor? first = null;
        BozjaActor? second = null;
        for (var i = 0; i < party.Length; ++i)
        {
            if (M12S1GetRoleInfo(party[i]).isTank)
            {
                if (first == null) first = party[i];
                else { second = party[i]; break; }
            }
        }
        if (second == null)
        {
            for (var i = 0; i < party.Length; ++i)
            {
                if (ReferenceEquals(party[i], first)) continue;
                if (first == null) first = party[i];
                else { second = party[i]; break; }
            }
        }
        var act = Now.AddSeconds(10d);
        m12s2EsotericBaits.Clear();
        if (first != null && Primary != null) m12s2EsotericBaits.Add(new(Primary, first, M12S2Circle10, act, 0));
        if (second != null && Primary != null) m12s2EsotericBaits.Add(new(Primary, second, M12S2Circle10, act, 0));
    }

    private void M12S2InitRep2FirefallSplash()
    {
        var act = Now.AddSeconds(5.9f);
        m12s2Rep2FirefallSpreads.Clear();
        foreach (var (slot, player) in SbExLivingParty(true))
        {
            if (slot is < 0 or >= 8) continue;
            var w = m12s2Rep2WurmsBySlot[slot];
            if (w != null && w.AssignedRole == (int)M12S2Rep2Role.Boss)
                m12s2Rep2FirefallSpreads.Add(new(player, 5f, act));
        }
    }

    private void M12S2InitRep2ScaldingWaves()
    {
        m12s2Rep2ScaldingActivation = Now.AddSeconds(6.2f);
        m12s2Rep2ScaldingSource = null;
        foreach (var (slot, player) in SbExLivingParty(true))
        {
            if (slot is < 0 or >= 8) continue;
            var w = m12s2Rep2WurmsBySlot[slot];
            if (w != null && w.AssignedRole == (int)M12S2Rep2Role.Boss)
            {
                m12s2Rep2ScaldingSource = player;
                break;
            }
        }
    }

    private void M12S2InitRep2ManaBurst()
    {
        var act = Now.AddSeconds(8d);
        m12s2Rep2ManaBurstSpreads.Clear();
        foreach (var (slot, player) in SbExLivingParty(true))
        {
            if (slot is < 0 or >= 8) continue;
            var w = m12s2Rep2WurmsBySlot[slot];
            if (w == null || (M12S2Rep2Role)w.AssignedRole is M12S2Rep2Role.None or M12S2Rep2Role.Defam1 or M12S2Rep2Role.Defam2)
                m12s2Rep2ManaBurstSpreads.Add(new(player, 20f, act));
        }
    }

    private void M12S2InitRep2HeavySlam()
    {
        var act = Now.AddSeconds(7d);
        m12s2Rep2HeavySlamStacks.Clear();
        foreach (var (slot, player) in SbExLivingParty(true))
        {
            if (slot is < 0 or >= 8) continue;
            var w = m12s2Rep2WurmsBySlot[slot];
            if (w != null && (M12S2Rep2Role)w.AssignedRole is M12S2Rep2Role.Stack1 or M12S2Rep2Role.Stack2)
                m12s2Rep2HeavySlamStacks.Add(new(player, 5f, act, 3, int.MaxValue, 0));
        }
    }

    private void M12S2InitRep2Hemorrhagic()
    {
        m12s2Rep2HemorrhagicActivation = Now.AddSeconds(8.8f);
        m12s2Rep2HemorrhagicTargets = 0;
        foreach (var (slot, _) in SbExLivingParty(true))
        {
            if (slot is < 0 or >= 8) continue;
            var w = m12s2Rep2WurmsBySlot[slot];
            if (w != null && (M12S2Rep2Role)w.AssignedRole is M12S2Rep2Role.Cone1 or M12S2Rep2Role.Cone2)
                m12s2Rep2HemorrhagicTargets |= 1UL << slot;
        }
    }

    private void M12S2InitDreamWurmStackSpread()
    {
        var firstCast = Now.AddSeconds(10.5f);
        var clones = new List<M12S2WurmClone>(m12s2DreamWurmClones);
        clones.Sort((a, b) => a.SpawnOrder.CompareTo(b.SpawnOrder));
        m12s2DreamWurmStored.Clear();
        for (var i = 0; i < clones.Count; ++i)
        {
            var c = clones[i];
            if (c.Target == null || c.Shape == null) continue;
            var baseDelay = c.SpawnOrder * 5f;
            var extraDelay = c.Shape.Value == M12S2CloneShape.Spread ? 1.2f : 0f;
            m12s2DreamWurmStored.Add((c.Target, c.Shape.Value, firstCast.AddSeconds(baseDelay + extraDelay)));
        }
    }

    private void M12S2InitHotBlooded()
    {
        m12s2HotBloodedSources.Clear();
        if (m12s2MeteorTowers.Count > 0)
            m12s2HotBloodedAct = m12s2MeteorTowers[0].Activation;
        for (var i = 0; i < m12s2Meteors.Count; ++i)
            if (m12s2Meteors[i].Element == M12S2Element.Fire)
                m12s2HotBloodedSources.Add(m12s2Meteors[i].Actor);
    }

    private void UpdateM12S2()
    {
        // Rep1 first bait update (live closest target tracking)
        if (DtSavHas("MightyMagicTopTierSlamFirstBait"))
        {
            m12s2Rep1FirstStacks.Clear();
            m12s2Rep1FirstSpreads.Clear();
            var party = SbExLivingParty().Select(p => p.Actor).ToArray();
            for (var i = 0; i < m12s2Rep1FirstCasters.Count; ++i)
            {
                var entry = m12s2Rep1FirstCasters[i];
                var qSource = SbExQuantized(entry.Actor.Actor.Position);
                var needed = entry.Stack ? 1 : 2;
                BozjaActor? first = null, second = null;
                float firstD = float.MaxValue, secondD = float.MaxValue;
                for (var r = 0; r < party.Length; ++r)
                {
                    var t = party[r];
                    var qPos = SbExQuantized(t.Actor.Position);
                    var d = (qPos.X - qSource.X) * (qPos.X - qSource.X) + (qPos.Z - qSource.Z) * (qPos.Z - qSource.Z);
                    if (d < firstD) { second = first; secondD = firstD; first = t; firstD = d; }
                    else if (needed > 1 && d < secondD) { second = t; secondD = d; }
                }
                if (first != null)
                {
                    if (entry.Stack) m12s2Rep1FirstStacks.Add(new(first, 5f, entry.Activation, 2, 2, 0));
                    else m12s2Rep1FirstSpreads.Add(new(first, 5f, entry.Activation));
                }
                if (!entry.Stack && second != null)
                    m12s2Rep1FirstSpreads.Add(new(second, 5f, entry.Activation));
            }
        }

        // Rep1 second bait update
        if (DtSavHas("MightyMagicTopTierSlamSecondBait"))
        {
            m12s2Rep1SecondStacks.Clear();
            m12s2Rep1SecondSpreads.Clear();
            var party = SbExLivingParty().Select(p => p.Actor).ToArray();
            for (var i = 0; i < m12s2Rep1SecondBaitSources.Count; ++i)
            {
                var s = m12s2Rep1SecondBaitSources[i];
                var origin = SbExQuantized(s.Position);
                var needed = s.Stack ? 1 : 2;
                BozjaActor? first = null, second = null;
                float firstD = float.MaxValue, secondD = float.MaxValue;
                for (var r = 0; r < party.Length; ++r)
                {
                    var t = party[r];
                    var qPos = SbExQuantized(t.Actor.Position);
                    var d = (qPos.X - origin.X) * (qPos.X - origin.X) + (qPos.Z - origin.Z) * (qPos.Z - origin.Z);
                    if (d < firstD) { second = first; secondD = firstD; first = t; firstD = d; }
                    else if (needed > 1 && d < secondD) { second = t; secondD = d; }
                }
                if (first != null)
                {
                    if (s.Stack) m12s2Rep1SecondStacks.Add(new(first, 5f, s.Activation, 2, 2, m12s2Rep1FireVuln));
                    else m12s2Rep1SecondSpreads.Add(new(first, 5f, s.Activation));
                }
                if (!s.Stack && second != null)
                    m12s2Rep1SecondSpreads.Add(new(second, 5f, s.Activation));
            }
        }

        // Rep2 ScaldingWaves (4 nearest living players)
        if (DtSavHas("Replication2ScaldingWaves"))
        {
            m12s2Rep2ScaldingBaits.Clear();
            var pos = m12s2Rep2ScaldingSourcePos ?? m12s2Rep2ScaldingSource?.Actor.Position;
            if (pos != null && Primary != null)
            {
                var pVal = pos.Value;
                var candidates = SbExLivingParty()
                    .Select(p => (Actor: p.Actor, DistSq: (p.Actor.Actor.Position.X - pVal.X) * (p.Actor.Actor.Position.X - pVal.X) + (p.Actor.Actor.Position.Z - pVal.Z) * (p.Actor.Actor.Position.Z - pVal.Z)))
                    .ToList();
                var n = Math.Min(4, candidates.Count);
                for (var i = 0; i < n; ++i)
                {
                    var bestIdx = i;
                    for (var j = i + 1; j < candidates.Count; ++j)
                        if (candidates[j].DistSq < candidates[bestIdx].DistSq)
                            bestIdx = j;
                    if (bestIdx != i) (candidates[bestIdx], candidates[i]) = (candidates[i], candidates[bestIdx]);
                    var target = candidates[i].Actor;
                    var dx = target.Actor.Position.X - pVal.X;
                    var dz = target.Actor.Position.Z - pVal.Z;
                    var rot = dx == 0f && dz == 0f ? 0f : MathF.Atan2(dx, dz);
                    m12s2Rep2ScaldingBaits.Add(new(Primary, target, M12S2Cone10_50, m12s2Rep2ScaldingActivation, 0, rot, pVal - Primary.Actor.Position));
                }
            }
        }

        // Rep2 HemorrhagicProjection
        if (DtSavHas("Replication2HemorrhagicProjection"))
        {
            m12s2Rep2HemorrhagicBaits.Clear();
            if (Primary != null)
            {
                var party = SbExLivingParty().ToArray();
                for (var i = 0; i < party.Length; ++i)
                {
                    if (i >= 64 || (m12s2Rep2HemorrhagicTargets & (1UL << i)) == 0) continue;
                    var slotTarget = Party.FirstOrDefault(p => p.Slot == i) is { } m && Actors.TryGetValue(m.EntityId, out var pa) && !pa.Destroyed && !pa.Actor.Dead ? pa : null;
                    if (slotTarget == null) continue;
                    m12s2Rep2HemorrhagicBaits.Add(new(Primary, slotTarget, M12S2Cone45_50, m12s2Rep2HemorrhagicActivation, 0, slotTarget.Actor.Rotation));
                }
            }
        }

        // Rep2 Reenactment ScaldingWaves
        if (DtSavHas("Replication2ReenactmentScaldingWaves"))
        {
            m12s2Rep2ReenactWaveBaits.Clear();
            var limit = Math.Min(2, m12s2Rep2ReenactWaves.Count);
            for (var i = 0; i < limit; ++i)
            {
                var (source, act) = m12s2Rep2ReenactWaves[i];
                if (source == null) continue;
                foreach (var (slot, p) in SbExLivingParty())
                {
                    if (slot is < 0 or >= 64 || (m12s2Rep2ReenactWaveTargets & (1UL << slot)) == 0) continue;
                    m12s2Rep2ReenactWaveBaits.Add(new(source, p, M12S2Cone10_50, act, 0));
                }
            }
        }

        // Rep2 TimelessSpite
        if (DtSavHas("Replication2TimelessSpite"))
        {
            m12s2TimelessStacks.Clear();
            if (m12s2TimelessActivation != default && Primary != null)
            {
                var bossPos = Primary.Actor.Position;
                var living = SbExLivingParty().ToArray();
                var dList = living.Select(p =>
                {
                    var dx = p.Actor.Actor.Position.X - bossPos.X;
                    var dz = p.Actor.Actor.Position.Z - bossPos.Z;
                    return (p.Actor, DistSq: dx * dx + dz * dz);
                }).ToList();
                dList.Sort((a, b) => m12s2TimelessFar ? b.DistSq.CompareTo(a.DistSq) : a.DistSq.CompareTo(b.DistSq));
                for (var i = 0; i < Math.Min(2, dList.Count); ++i)
                    m12s2TimelessStacks.Add(new(dList[i].Actor, 6f, m12s2TimelessActivation, 2, 2, 0));
            }
        }

        // BloodMana Netherworld
        if (DtSavHas("Netherworld"))
        {
            m12s2NetherStacks.Clear();
            if (m12s2NetherActivation != default && Primary != null)
            {
                var bossPos = Primary.Actor.Position;
                BozjaActor? target = null;
                var bestDist = m12s2NetherFar ? -1f : float.MaxValue;
                foreach (var (_, a) in SbExLivingParty())
                {
                    var d = (a.Actor.Position.X - bossPos.X) * (a.Actor.Position.X - bossPos.X) + (a.Actor.Position.Z - bossPos.Z) * (a.Actor.Position.Z - bossPos.Z);
                    if (m12s2NetherFar ? d > bestDist : d < bestDist) { bestDist = d; target = a; }
                }
                if (target != null) m12s2NetherStacks.Add(new(target, 6f, m12s2NetherActivation, 4, 4, m12s2NetherForbidden));
            }
        }

        // IdyllicDream WurmStackSpread
        if (DtSavHas("IdyllicDreamWurmStackSpread"))
        {
            m12s2DreamWurmStacks.Clear();
            m12s2DreamWurmSpreads.Clear();
            var limit = Math.Min(2, m12s2DreamWurmStored.Count);
            for (var i = 0; i < limit; ++i)
            {
                var entry = m12s2DreamWurmStored[i];
                if (entry.Shape == M12S2CloneShape.Spread)
                    m12s2DreamWurmSpreads.Add(new(entry.Target, 20f, entry.Activation));
                else
                    m12s2DreamWurmStacks.Add(new(entry.Target, 5f, entry.Activation, 3, int.MaxValue, 0));
            }
        }

        // IdyllicDream WindTower lazy init
        if (DtSavHas("IdyllicDreamWindTower") && !m12s2WindTowerInit && m12s2MeteorTowers.Count > 0 && m12s2Meteors.Count > 0)
        {
            var act = m12s2MeteorTowers[0].Activation;
            for (var i = 0; i < m12s2Meteors.Count; ++i)
            {
                var m = m12s2Meteors[i];
                if (m.Element == M12S2Element.Wind)
                    m12s2WindTowerKbs.Add((m.Actor.Actor.Position, 23.5f, act));
            }
            m12s2WindTowerInit = true;
        }

        // IdyllicDream LindwurmsDarkII
        if (DtSavHas("IdyllicDreamLindwurmsDarkII"))
        {
            if (m12s2DarkIISources.Count == 0 && m12s2MeteorTowers.Count > 0 && m12s2Meteors.Count > 0)
            {
                var act = m12s2MeteorTowers[0].Activation;
                for (var i = 0; i < m12s2Meteors.Count; ++i)
                    if (m12s2Meteors[i].Element == M12S2Element.Dark)
                        m12s2DarkIISources.Add((m12s2Meteors[i].Actor, act));
            }
            m12s2DarkIIBaits.Clear();
            if (m12s2DarkIISources.Count > 0 && Now < m12s2DarkIISources[0].Activation)
            {
                var living = SbExLivingParty().Select(p => p.Actor).ToArray();
                for (var i = 0; i < m12s2DarkIISources.Count; ++i)
                {
                    var (src, act) = m12s2DarkIISources[i];
                    var target = M12SClosest(living, src.Actor.Position);
                    if (target != null && SbExInCircle(target.Actor.Position, src.Actor.Position, 3f))
                        m12s2DarkIIBaits.Add(new(src, target, M12S2DarkIIRect, act, 0));
                }
            }
        }

        // IdyllicDream HotBlooded StayMove
        if (DtSavHas("IdyllicDreamHotBlooded") && !m12s2HotBloodedResolved && m12s2HotBloodedAct != default)
        {
            foreach (var (slot, p) in SbExLivingParty())
            {
                if (slot is < 0 or >= 8) continue;
                var inside = false;
                for (var i = 0; i < m12s2HotBloodedSources.Count; ++i)
                {
                    var sPos = m12s2HotBloodedSources[i].Actor.Position;
                    var dx = p.Actor.Position.X - sPos.X;
                    var dz = p.Actor.Position.Z - sPos.Z;
                    if (dx * dx + dz * dz <= 9f) { inside = true; break; }
                }
                m12s2HotBloodedStay[slot] = inside ? m12s2HotBloodedAct : default;
            }
        }

        // IdyllicDream Doom diagnostic cleanse mask
        m12s2DoomCleanseMask = DtSavHas("IdyllicDreamDoom") ? m12s2DoomSlots : 0;

        // IdyllicDream Portent proximity baits
        if (DtSavHas("LindwurmsPortent"))
        {
            m12s2PortentBaits.Clear();
            var living = SbExLivingParty().Select(p => p.Actor).ToArray();
            for (var i = 0; i < m12s2PortentSources.Count; ++i)
            {
                var s = m12s2PortentSources[i];
                var sPos = s.Source.Actor.Position;
                BozjaActor? target = null;
                if (s.Far)
                {
                    var maxD = -1f;
                    for (var j = 0; j < living.Length; ++j)
                    {
                        var p = living[j];
                        var d = (p.Actor.Position.X - sPos.X) * (p.Actor.Position.X - sPos.X) + (p.Actor.Position.Z - sPos.Z) * (p.Actor.Position.Z - sPos.Z);
                        if (d > maxD) { maxD = d; target = p; }
                    }
                }
                else
                {
                    var minD = float.MaxValue;
                    for (var j = 0; j < living.Length; ++j)
                    {
                        var p = living[j];
                        if (ReferenceEquals(p, s.Source)) continue;
                        var d = (p.Actor.Position.X - sPos.X) * (p.Actor.Position.X - sPos.X) + (p.Actor.Position.Z - sPos.Z) * (p.Actor.Position.Z - sPos.Z);
                        if (d < minD) { minD = d; target = p; }
                    }
                }
                if (target != null)
                    m12s2PortentBaits.Add(new(s.Source, target, M12S2Cone30_60, s.Expire, 0));
            }
        }
    }

    private void M12S2ActionTimeline(BozjaActor actor, ushort id)
    {
        if (DtSavHas("Replication2Staging") && !m12s2Rep2WurmsAssigned)
        {
            if (actor.Actor.Oid == 0x4B0Au && id == 0x11D2)
            {
                var ang = M12S2ToBossModAngleRad(actor.Actor.Position - Center);
                m12s2Rep2PlayerClones.Add(new(actor, ang, m12s2Rep2TotalPlayerSpawns++ / 2, M12S2ClosestClock(ang)));
            }
            if (actor.Actor.Oid == 0x4B04u && id == 0x1E46)
            {
                var ang = M12S2ToBossModAngleRad(actor.Actor.Position - Center);
                m12s2Rep2WurmClones.Add(new(actor, ang, m12s2Rep2TotalCloneSpawns++ / 6));
            }
        }

        if (DtSavHas("IdyllicDreamStaging") && !m12s2DreamWurmsAssigned)
        {
            if (actor.Actor.Oid == 0x4B0Au && id == 0x11D2)
            {
                var ang = M12S2ToBossModAngleRad(actor.Actor.Position - Center);
                m12s2DreamPlayerClones.Add(new(actor, ang, m12s2DreamTotalPlayerSpawns++ / 4, M12S2ClosestClock(ang)));
            }
            if (actor.Actor.Oid == 0x4B04u && id == 0x1E46 && m12s2DreamWatchSpawns)
            {
                var ang = M12S2ToBossModAngleRad(actor.Actor.Position - Center);
                m12s2DreamWurmClones.Add(new(actor, ang, m12s2DreamTotalCloneSpawns++ / 2));
            }
        }
    }

    private void M12S2ActionTimelineSync(BozjaActor actor, IReadOnlyList<(ulong InstanceId, ushort Id)> events)
    {
        if (DtSavHas("Replication1SecondBait"))
        {
            for (var i = 0; i < m12s2Rep1SecondClones.Count; ++i)
            {
                if (ReferenceEquals(m12s2Rep1SecondClones[i].Actor, actor))
                {
                    var elem = m12s2Rep1SecondClones[i].Element;
                    m12s2Rep1SecondClones.RemoveAt(i);
                    for (var e = 0; e < events.Count; ++e)
                    {
                        if (events[e].Id == 0x11D3 && Actors.TryGetValue(events[e].InstanceId, out var child))
                            m12s2Rep1SecondClones.Add((child, elem));
                    }
                    break;
                }
            }
        }

        if (DtSavHas("WingedScourgeSecond"))
        {
            for (var i = 0; i < m12s2WingedSecondClones.Count; ++i)
            {
                if (ReferenceEquals(m12s2WingedSecondClones[i], actor))
                {
                    m12s2WingedSecondClones.RemoveAt(i);
                    m12s2WingedSecondRecorded = true;
                    for (var e = 0; e < events.Count; ++e)
                    {
                        if (events[e].Id == 0x11D3 && Actors.TryGetValue(events[e].InstanceId, out var child))
                            m12s2WingedSecondClones.Add(child);
                    }
                    break;
                }
            }
        }
    }

    private (string Mode, DateTime Activation)? M12S2SpecialMode(BozjaActor viewer)
    {
        if (!DtSavHas("IdyllicDreamHotBlooded") || m12s2HotBloodedResolved) return null;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 8) return null;
        return m12s2HotBloodedStay[slot] != default ? ("NoMovement", m12s2HotBloodedStay[slot]) : null;
    }

    private IEnumerable<(float Center, float HalfWidth, DateTime Activation)> M12S2Directions(BozjaActor viewer)
    {
        if (!DtSavHas("Replication2HemorrhagicProjection")) yield break;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 64 || (m12s2Rep2HemorrhagicTargets & (1UL << slot)) == 0) yield break;

        var forbidden = new List<(float Start, float End)>();
        var half = 28f * MathConstants.DegToRad;
        foreach (var (_, ally) in SbExLivingParty())
        {
            if (ReferenceEquals(ally, viewer)) continue;
            var angle = M12S2ToBossModAngleRad(ally.Actor.Position - viewer.Actor.Position);
            var min = M12S2NormRad(angle - half);
            var max = M12S2NormRad(angle + half);
            if (min <= max) forbidden.Add((min, max));
            else
            {
                forbidden.Add((-MathF.PI, max));
                forbidden.Add((min, MathF.PI));
            }
        }
        if (forbidden.Count == 0) yield break;
        forbidden.Sort(static (a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.End.CompareTo(b.End));
        var curStart = forbidden[0].Start;
        var curEnd = forbidden[0].End;
        for (var i = 1; i < forbidden.Count; ++i)
        {
            var next = forbidden[i];
            if (next.Start <= curEnd + 1e-6f)
            {
                if (next.End > curEnd) curEnd = next.End;
            }
            else
            {
                yield return ((curStart + curEnd) * 0.5f, (curEnd - curStart) * 0.5f, m12s2Rep2HemorrhagicActivation);
                curStart = next.Start;
                curEnd = next.End;
            }
        }
        yield return ((curStart + curEnd) * 0.5f, (curEnd - curStart) * 0.5f, m12s2Rep2HemorrhagicActivation);
    }

    private void M12S2EAnim(ulong source, uint state)
    {
        if (!DtSavHas("IdyllicDreamElementalMeteor") || state != 0x00010002u) return;
        if (!Actors.TryGetValue(source, out var actor)) return;
        var elem = actor.Actor.Oid switch
        {
            0x1EBF25u => M12S2Element.Wind,
            0x1EBF26u => M12S2Element.Dark,
            0x1EBF27u => M12S2Element.Earth,
            0x1EBF28u => M12S2Element.Fire,
            _ => M12S2Element.None,
        };
        if (elem != M12S2Element.None)
            m12s2Meteors.Add(new(actor, elem));
    }

    private void M12S2MapEffect(byte index, uint state)
    {
        if (!DtSavHas("IdyllicDreamArena") || index != 0x21) return;
        switch (state)
        {
            case 0x00800040u:
            case 0x02000040u:
                m12s2DreamArenaPredictAct = default;
                Arena = DawntrailSavageCatalog.M12SP2SplitArena;
                dtSavSampleRadius = DawntrailSavageCatalog.M12SP2SplitRadius;
                m12s2DreamArenaState = 1;
                break;
            case 0x01000001u:
                Arena = DawntrailSavageCatalog.M12SP2DefaultArena;
                dtSavSampleRadius = Definition.SampleRadius;
                m12s2DreamArenaState = 0;
                break;
        }
    }

    private void M12S2Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        var slot = ViewerSlot(actor);
        var inSlot8 = slot is >= 0 and < 8;

        if ((onlyRule == null || onlyRule.Component == "MightyMagicTopTierSlamSecondBait") && DtSavHas("MightyMagicTopTierSlamSecondBait") && gain && slot is >= 0 and < 64)
        {
            if (status.Id == 2937u) m12s2Rep1FireVuln |= 1UL << slot;
            else if (status.Id == 3323u) m12s2Rep1DarkVuln |= 1UL << slot;
        }

        if ((onlyRule == null || onlyRule.Component == "ManaSphere") && DtSavHas("ManaSphere") && gain && inSlot8)
        {
            var letter = status.Id switch
            {
                4769u => 1,
                4771u => 2,
                4770u => 0,
                _ => -1,
            };
            if (letter >= 0)
            {
                if (status.Id == 4770u) m12s2SwapDone = true;
                m12s2HaveDebuff = true;
                m12s2ManaLetters[slot] = letter;
            }
        }

        if ((onlyRule == null || onlyRule.Component == "IdyllicDreamElementalMeteor") && DtSavHas("IdyllicDreamElementalMeteor") && gain && slot is >= 0 and < 64 && status.Id == 4164u)
            m12s2LightVuln |= 1UL << slot;

        if ((onlyRule == null || onlyRule.Component == "IdyllicDreamHotBlooded") && DtSavHas("IdyllicDreamHotBlooded") && status.Id == 4768u)
        {
            if (gain) m12s2HotBloodedResolved = true;
            if (inSlot8) m12s2HotBloodedStay[slot] = default;
        }

        if ((onlyRule == null || onlyRule.Component == "IdyllicDreamDoom") && DtSavHas("IdyllicDreamDoom") && slot is >= 0 and < 64 && status.Id == 3364u)
        {
            if (gain) m12s2DoomSlots |= 1UL << slot;
            else m12s2DoomSlots &= ~(1UL << slot);
        }

        if ((onlyRule == null || onlyRule.Component == "LindwurmsPortent") && DtSavHas("LindwurmsPortent") && gain && inSlot8)
        {
            if (status.Id == 4766u) m12s2PortentSources.Add(new(actor, true, status.ExpiresAt));
            else if (status.Id == 4767u) m12s2PortentSources.Add(new(actor, false, status.ExpiresAt));
        }
    }

    private void M12S2Icon(BozjaActor actor, uint icon)
    {
        if (DtSavHas("DoubleSobatBuster") && icon == 598u && Primary != null)
            m12s2DoubleSobatBaits.Add(new(Primary, actor, M12S2Cone180_40, Now.AddSeconds(5.1f), 0));
    }

    private void M12S2Tether(BozjaActor source, (uint Id, ulong Target) tether, BozjaRule? onlyRule)
    {
        if ((onlyRule == null || onlyRule.Component == "Replication2Staging") && DtSavHas("Replication2Staging"))
            M12S2HandleStagingTether(isRep2: true, source, tether);
        if ((onlyRule == null || onlyRule.Component == "IdyllicDreamStaging") && DtSavHas("IdyllicDreamStaging"))
            M12S2HandleStagingTether(isRep2: false, source, tether);
    }

    private void M12S2HandleStagingTether(bool isRep2, BozjaActor source, (uint Id, ulong Target) tether)
    {
        var pClones = isRep2 ? m12s2Rep2PlayerClones : m12s2DreamPlayerClones;
        var wClones = isRep2 ? m12s2Rep2WurmClones : m12s2DreamWurmClones;
        var pBySlot = isRep2 ? m12s2Rep2PlayersBySlot : m12s2DreamPlayersBySlot;
        var wBySlot = isRep2 ? m12s2Rep2WurmsBySlot : m12s2DreamWurmsBySlot;

        if (tether.Id == 373u)
        {
            var slot = Party.FirstOrDefault(p => p.EntityId == tether.Target)?.Slot ?? -1;
            if (slot is < 0 or >= 8) return;
            if (source.Actor.Oid == 0x4B0Au)
            {
                var assignedFlag = isRep2 ? m12s2Rep2PlayersAssigned : m12s2DreamPlayersAssigned;
                if (!assignedFlag)
                {
                    var c = pClones.FirstOrDefault(x => ReferenceEquals(x.Actor, source));
                    if (c != null)
                    {
                        pBySlot[slot] = c;
                        if (!pBySlot.Any(x => x == null))
                        {
                            foreach (var pc in pClones)
                            {
                                if (isRep2)
                                {
                                    // Rep2 DN default: RelativeNorth = N (180 deg)
                                    var adj = M12S2NormRad(pc.PositionAngle - MathF.PI + MathF.PI);
                                    pc.WantedRole = (int)M12S2Rep2PresetDn(M12S2ClosestClock(adj));
                                }
                                else
                                {
                                    pc.WantedRole = pc.Clock; // default [Stack1..4, Defam1..4] matches index 0..7
                                }
                            }
                            if (isRep2) m12s2Rep2PlayersAssigned = true;
                            else m12s2DreamPlayersAssigned = true;
                        }
                    }
                }
            }
            if (source.Actor.Oid is 0x4B04u or 0x4B02u)
            {
                var w = wClones.FirstOrDefault(x => ReferenceEquals(x.Actor, source));
                if (w != null)
                {
                    w.Locked = true;
                    wBySlot[slot] = w;
                    var wAssigned = isRep2 ? m12s2Rep2WurmsAssigned : m12s2DreamWurmsAssigned;
                    if (!wAssigned && !wClones.Any(x => !x.Locked))
                    {
                        for (var i = 0; i < wClones.Count; ++i)
                        {
                            var wc = wClones[i];
                            if (wc.Target == null) continue;
                            var tSlot = ViewerSlot(wc.Target);
                            if (tSlot is >= 0 and < 8) wBySlot[tSlot] = wc;
                        }
                        if (isRep2) m12s2Rep2WurmsAssigned = true;
                        else m12s2DreamWurmsAssigned = true;
                    }
                }
            }
            return;
        }

        M12S2CloneShape? shape = tether.Id switch
        {
            374u => M12S2CloneShape.Boss,
            367u => M12S2CloneShape.Cone,
            369u => M12S2CloneShape.Stack,
            368u => M12S2CloneShape.Spread,
            _ => null,
        };
        if (shape == null) return;

        var wurm = wClones.FirstOrDefault(x => ReferenceEquals(x.Actor, source));
        if (wurm != null)
        {
            wurm.Shape = shape.Value;
            wurm.Target = Actors.GetValueOrDefault(tether.Target);
        }
        else if (shape == M12S2CloneShape.Boss && ReferenceEquals(source, Primary))
        {
            wClones.Add(new(source, 0f, -1)
            {
                Shape = M12S2CloneShape.Boss,
                Target = Actors.GetValueOrDefault(tether.Target),
            });
        }
        else return;

        var org = isRep2 ? m12s2Rep2WurmsOrganized : m12s2DreamWurmsOrganized;
        if (org || wClones.Any(x => x.Shape == null)) return;
        if (isRep2 && !wClones.Any(x => x.Shape == M12S2CloneShape.Boss)) return;

        if (isRep2)
        {
            var sorted = new List<M12S2WurmClone>(wClones);
            for (var i = 0; i < sorted.Count - 1; ++i)
            {
                var maxIdx = i;
                var maxVal = M12S2NormRad(M12S2ToBossModAngleRad(sorted[i].Actor.Actor.Position - Center) - MathF.PI + MathF.PI);
                for (var j = i + 1; j < sorted.Count; ++j)
                {
                    var val = M12S2NormRad(M12S2ToBossModAngleRad(sorted[j].Actor.Actor.Position - Center) - MathF.PI + MathF.PI);
                    if (val > maxVal) { maxVal = val; maxIdx = j; }
                }
                if (maxIdx != i) (sorted[i], sorted[maxIdx]) = (sorted[maxIdx], sorted[i]);
            }
            int[] nextRoles = [(int)M12S2Rep2Role.Boss, (int)M12S2Rep2Role.Cone1, (int)M12S2Rep2Role.Defam1, (int)M12S2Rep2Role.Stack1];
            for (var i = 0; i < sorted.Count; ++i)
                sorted[i].AssignedRole = nextRoles[(int)sorted[i].Shape!.Value]++;
            m12s2Rep2WurmsOrganized = true;
        }
        else
        {
            for (var i = 0; i < wClones.Count; ++i)
            {
                var wc = wClones[i];
                var clock = M12S2ClosestClock(wc.PositionAngle);
                var sp = wc.Shape == M12S2CloneShape.Spread;
                wc.AssignedRole = clock switch
                {
                    0 or 1 => (int)(sp ? M12S2Rep3Role.Defam1 : M12S2Rep3Role.Stack1),
                    2 or 3 => (int)(sp ? M12S2Rep3Role.Defam2 : M12S2Rep3Role.Stack2),
                    4 or 5 => (int)(sp ? M12S2Rep3Role.Defam3 : M12S2Rep3Role.Stack3),
                    _ => (int)(sp ? M12S2Rep3Role.Defam4 : M12S2Rep3Role.Stack4),
                };
            }
            m12s2DreamWurmsOrganized = true;
        }
    }

    private static M12S2Rep2Role M12S2Rep2PresetDn(int clock) => clock switch
    {
        0 => M12S2Rep2Role.Boss,
        1 => M12S2Rep2Role.Cone1,
        2 => M12S2Rep2Role.Stack1,
        3 => M12S2Rep2Role.Defam1,
        4 => M12S2Rep2Role.None,
        5 => M12S2Rep2Role.Defam2,
        6 => M12S2Rep2Role.Stack2,
        7 => M12S2Rep2Role.Cone2,
        _ => M12S2Rep2Role.None,
    };

    private static GeometryTemplate? M12S2SimpleShape(string comp) => comp switch
    {
        "WingedScourge" => M12S2Cone30_50,
        "SnakingKick" or "DoubleSobatRepeat" => M12S2Cone180_40,
        "LindwurmsStoneIII" => M12S2Circle4,
        _ => null,
    };

    private bool StartM12S2(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "MightyMagicTopTierSlamFirstBait":
                if (aid == 46301u) m12s2Rep1FirstCasters.Add(new(actor, true, DtSavCastFinish(actor).AddSeconds(1d)));
                else if (aid == 46303u) m12s2Rep1FirstCasters.Add(new(actor, false, DtSavCastFinish(actor).AddSeconds(1d)));
                return true;
            case "Replication1SecondBait":
                if (!(m12s2Rep1FirstFire >= 1 && m12s2Rep1FirstDark >= 2))
                {
                    if (aid is 46301u or 46303u)
                    {
                        if (m12s2Rep1SecondClones.Count == 0) m12s2Rep1SecondFinals.Clear();
                        m12s2Rep1SecondClones.Add((actor, aid == 46301u ? M12S2Rep1Assign.Fire : M12S2Rep1Assign.Dark));
                    }
                    else if (aid is 46298u or 46299u)
                    {
                        m12s2Rep1SecondClones.Add((actor, M12S2Rep1Assign.None));
                    }
                }
                return true;
            case "WingedScourgeSecond":
                if (!m12s2WingedSecondRecorded && aid is 46298u or 46299u)
                {
                    m12s2WingedSecondClones.Add(actor);
                    m12s2WingedSecondOrient = aid == 46298u ? 0f : 90f * MathConstants.DegToRad;
                }
                return true;
            case "Replication2ReenactmentOrder" when aid == 46316u:
                m12s2Rep2ReplayOrder.Clear();
                foreach (var (slot, _) in SbExLivingParty(true))
                {
                    if (slot is < 0 or >= 8) continue;
                    var assign = m12s2Rep2PlayersBySlot[slot];
                    if (assign == null) continue;
                    var w = m12s2Rep2WurmsBySlot[slot];
                    var shape = w?.Shape ?? M12S2CloneShape.Spread;
                    m12s2Rep2ReplayOrder.Add((assign.Actor, shape, assign.SpawnOrder));
                }
                m12s2Rep2ReplayOrder.Sort((a, b) => a.Order.CompareTo(b.Order));
                return true;
            case "Replication2ReenactmentAOEs" when aid == 46316u:
                {
                    var mechStart = DtSavCastFinish(actor).AddSeconds(8.2f);
                    for (var i = 0; i < m12s2Rep2ReplayOrder.Count; ++i)
                    {
                        var (u, sh, ord) = m12s2Rep2ReplayOrder[i];
                        var init = mechStart.AddSeconds(4 * ord);
                        GeometryTemplate? g = null;
                        var delay = 0f;
                        switch (sh)
                        {
                            case M12S2CloneShape.Boss: g = M12S2Circle5; break;
                            case M12S2CloneShape.Spread: g = M12S2Circle20; delay = 1.2f; break;
                            case M12S2CloneShape.Cone: g = M12S2Cone45_50; delay = 1.9f; break;
                        }
                        if (g != null)
                            m12s2Rep2ReenactAoes.Add(new(g, u.Actor.Position, u.Actor.Rotation, init.AddSeconds(delay)));
                        else
                            m12s2Rep2ReenactAoes.Add(null);
                    }
                    m12s2Rep2ReenactAoes.Sort(static (a, b) =>
                    {
                        if (a == null && b == null) return 0;
                        if (a == null) return 1;
                        if (b == null) return -1;
                        return a.Activation.CompareTo(b.Activation);
                    });
                    return true;
                }
            case "Replication2ReenactmentTowers" when aid == 46316u:
                {
                    var mechStart = DtSavCastFinish(actor).AddSeconds(8.2f);
                    for (var i = 0; i < m12s2Rep2ReplayOrder.Count; ++i)
                    {
                        var (u, sh, ord) = m12s2Rep2ReplayOrder[i];
                        var init = mechStart.AddSeconds(4 * ord);
                        if (sh == M12S2CloneShape.Stack) m12s2Rep2ReenactTowers.Add((u.Actor.Position, init.AddSeconds(1.6f)));
                        else m12s2Rep2ReenactTowers.Add((null, init));
                    }
                    m12s2Rep2ReenactTowers.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
                    return true;
                }
            case "Replication2ReenactmentScaldingWaves" when aid == 46316u:
                {
                    m12s2Rep2ReenactWaveTargets = m12s2Rep2ScaldingTargets;
                    var mechStart = DtSavCastFinish(actor).AddSeconds(8.2f);
                    for (var i = 0; i < m12s2Rep2ReplayOrder.Count; ++i)
                    {
                        var (u, sh, ord) = m12s2Rep2ReplayOrder[i];
                        var init = mechStart.AddSeconds(4 * ord);
                        if (sh == M12S2CloneShape.Boss) m12s2Rep2ReenactWaves.Add((u, init.AddSeconds(1.9f)));
                        else m12s2Rep2ReenactWaves.Add((null, init));
                    }
                    m12s2Rep2ReenactWaves.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
                    return true;
                }
            case "Replication2TimelessSpite" when aid is 46382u or 46383u:
                m12s2TimelessActivation = DtSavCastFinish(actor, 1.2f);
                m12s2TimelessFar = aid == 46383u;
                return true;
            case "BloodWakeningReplay" when aid == 46336u:
                {
                    var act1 = DtSavCastFinish(actor, 1.7d);
                    var act2 = act1.AddSeconds(5.1d);
                    M12S2BuildBloodWave(0, act1, m12s2BloodWave1);
                    M12S2BuildBloodWave(1, act2, m12s2BloodWave2);
                    m12s2BloodWave1Resolved = 0;
                    m12s2BloodWave2Resolved = 0;
                    m12s2BloodActiveWave = m12s2BloodWave1.Count > 0 ? 0 : -1;
                    return true;
                }
            case "Netherworld" when aid is 46379u or 46380u:
                m12s2NetherFar = aid == 46380u;
                m12s2NetherActivation = DtSavCastFinish(actor, 1.3d);
                m12s2NetherForbidden = 0;
                foreach (var (slot, a) in SbExLivingParty())
                    if (slot is >= 0 and < 64 && a.Statuses.OfType<ReplayStatus>().Any(s => s.Id == 4769u))
                        m12s2NetherForbidden |= 1UL << slot;
                return true;
            case "IdyllicDreamPowerGusherSnakingKick":
                {
                    GeometryTemplate? shape = aid switch
                    {
                        46354u => M12S2Cone90_60,
                        46353u => M12S2Circle10,
                        _ => null,
                    };
                    if (shape != null)
                        m12s2PowerGusherPredicted.Add(new(shape, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Now.AddSeconds(29.3d), aid == 46354u));
                    return true;
                }
            case "ArcadianArcanum" when aid == 46377u:
                {
                    var act = DtSavCastFinish(actor, 1.4d);
                    foreach (var (_, a) in SbExLivingParty())
                        m12s2ArcanumSpreads.Add(new(a, 6f, act));
                    return true;
                }
            case "ArcadiaAflame" or "IdyllicDreamRaidwide" or "LindwurmsMeteor" or "ArcadianHell5x" or "ArcadianHell9x":
                {
                    var list = m12s2Casts.TryGetValue(rule.Component, out var ex) ? ex : m12s2Casts[rule.Component] = [];
                    list.Add(new(++serial, rule, actor, actor.Actor.Position, 0f, DtSavCastFinish(actor)));
                    return true;
                }
        }
        if (M12S2SimpleShape(rule.Component) is { } simple && rule.Actions.Contains(aid))
        {
            var list = m12s2Casts.TryGetValue(rule.Component, out var ex) ? ex : m12s2Casts[rule.Component] = [];
            list.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor))
            {
                ShapeOverride = simple,
            });
            if (rule.Component == "WingedScourge") m12s2WingedScourgeActiveCasts = list.Count;
            return true;
        }
        return true;
    }

    private void M12S2BuildBloodWave(int waveIdx, DateTime act, List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> dst)
    {
        dst.Clear();
        for (var h = 0; h < m12s2BlackHoles.Length; ++h)
        {
            var hole = m12s2BlackHoles[h];
            var shapes = hole.Waves[waveIdx];
            var count = hole.WaveCounts[waveIdx];
            for (var i = 0; i < count; ++i)
            {
                switch (shapes[i])
                {
                    case M12S2SphereShape.BlueSphere: dst.Add((M12S2Circle8, hole.Position, 0f, act)); break;
                    case M12S2SphereShape.GreenDonut: dst.Add((M12S2Donut5_60, hole.Position, 0f, act)); break;
                    case M12S2SphereShape.PurpleBowtie:
                        dst.Add((M12S2Cone120_40, hole.Position, 0f, act));
                        dst.Add((M12S2Cone120_40, hole.Position, 180f * MathConstants.DegToRad, act));
                        break;
                    case M12S2SphereShape.OrangeBowtie:
                        dst.Add((M12S2Cone120_40, hole.Position, 90f * MathConstants.DegToRad, act));
                        dst.Add((M12S2Cone120_40, hole.Position, -90f * MathConstants.DegToRad, act));
                        break;
                }
            }
        }
    }

    private bool FinishM12S2(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (m12s2Casts.TryGetValue(rule.Component, out var casts))
        {
            casts.RemoveAll(c => ReferenceEquals(c.Source, actor));
            if (rule.Component == "WingedScourge") m12s2WingedScourgeActiveCasts = casts.Count;
        }
        return true;
    }

    private void M12S2Effect(BozjaActor caster, uint action, ulong target, Vector3? point, ushort? rotationInt)
    {
        var targetXZ = point ?? (Actors.TryGetValue(target, out var tgt) ? tgt.Actor.Position : caster.Actor.Position);

        if (DtSavHas("WingedScourge") && action == 46300u) ++m12s2WingedScourgeCasts;
        if (DtSavHas("SnakingKick") && action == 46375u) ++m12s2SnakingKickCasts;
        if (DtSavHas("DoubleSobatBuster") && action is 46369u or 46370u or 46371u or 46372u)
        {
            ++m12s2DoubleSobatBusterCasts;
            m12s2DoubleSobatBaits.Clear();
        }
        if (DtSavHas("DoubleSobatRepeat") && action == 46373u) ++m12s2DoubleSobatRepeatCasts;
        if (DtSavHas("EsotericFinisher") && action == 46374u)
        {
            ++m12s2EsotericCasts;
            m12s2EsotericBaits.Clear();
        }

        if (DtSavHas("MightyMagicTopTierSlamFirstBait"))
        {
            if (action == 46302u)
            {
                m12s2Rep1FirstCasters.RemoveAll(x => x.Stack);
                ++m12s2Rep1FirstFire;
            }
            else if (action == 46304u)
            {
                m12s2Rep1FirstCasters.RemoveAll(x => !x.Stack);
                ++m12s2Rep1FirstDark;
            }
        }

        if (DtSavHas("Replication1SecondBait"))
        {
            if (action is 46302u or 46304u)
            {
                if (action == 46302u) ++m12s2Rep1SecondBaitFire; else ++m12s2Rep1SecondBaitDark;
                if (m12s2Rep1SecondBaitFire == 1 && m12s2Rep1SecondBaitDark == 2)
                {
                    foreach (var (slot, a) in SbExLivingParty())
                    {
                        if (slot is < 0 or >= 8) continue;
                        var hasDarkRes = a.Statuses.OfType<ReplayStatus>().Any(s => s.Id == 3323u);
                        m12s2Rep1SecondAssign[slot] = hasDarkRes ? M12S2Rep1Assign.Fire : M12S2Rep1Assign.Dark;
                    }
                }
            }
            else if (action == 46297u)
            {
                m12s2Rep1HighlightClone = true;
                foreach (var c in m12s2Rep1SecondClones)
                {
                    if (ReferenceEquals(c.Actor, caster) && c.Element != M12S2Rep1Assign.None)
                    {
                        m12s2Rep1SecondFinals.Add((caster, targetXZ, c.Element));
                        break;
                    }
                }
            }
        }

        if (DtSavHas("WingedScourgeSecond") && action == 46297u)
        {
            foreach (var c in m12s2WingedSecondClones)
            {
                if (ReferenceEquals(c, caster))
                {
                    m12s2WingedSecondDraw = true;
                    m12s2WingedSecondSources.Add((targetXZ, Now.AddSeconds(7.2f)));
                    break;
                }
            }
        }

        if (DtSavHas("MightyMagicTopTierSlamSecondBait"))
        {
            if (action == 46297u)
            {
                foreach (var c in m12s2Rep1SecondClones)
                {
                    if (ReferenceEquals(c.Actor, caster) && c.Element != M12S2Rep1Assign.None)
                    {
                        m12s2Rep1SecondBaitSources.Add((targetXZ, c.Element == M12S2Rep1Assign.Fire, Now.AddSeconds(10d)));
                        break;
                    }
                }
            }
            else if (action == 46302u)
            {
                ++m12s2Rep1SecondFire;
                m12s2Rep1SecondBaitSources.RemoveAll(s => s.Stack);
            }
            else if (action == 46304u)
            {
                ++m12s2Rep1SecondDark;
                m12s2Rep1SecondBaitSources.RemoveAll(s => !s.Stack);
            }
        }

        if (DtSavHas("Replication2FirefallSplash") && action == 46308u)
        {
            ++m12s2Rep2FirefallCasts;
            m12s2Rep2FirefallSpreads.RemoveAll(s => s.Radius == 5f);
        }

        if (DtSavHas("Replication2ScaldingWaves"))
        {
            if (action == 46308u)
                m12s2Rep2ScaldingSourcePos = targetXZ;
            else if (action == 46309u)
            {
                m12s2Rep2ScaldingSource = null;
                m12s2Rep2ScaldingSourcePos = null;
                ++m12s2Rep2ScaldingCasts;
                var spellRotRad = M12S2NormRad((rotationInt ?? 0) * (MathF.Tau / 65535f) - MathF.PI);
                var bestSlot = -1;
                var bestDiff = float.MaxValue;
                foreach (var (slot, player) in SbExLivingParty())
                {
                    if (slot is < 0 or >= 64 || (m12s2Rep2ScaldingTargets & (1UL << slot)) != 0) continue;
                    var ang = M12S2ToBossModAngleRad(player.Actor.Position - caster.Actor.Position);
                    var diff = MathF.Abs(ang - spellRotRad);
                    if (diff < bestDiff) { bestDiff = diff; bestSlot = slot; }
                }
                if (bestSlot >= 0) m12s2Rep2ScaldingTargets |= 1UL << bestSlot;
            }
        }

        if (DtSavHas("Replication2ManaBurst") && action == 46311u)
        {
            var bestIdx = -1;
            var bestDist = float.MaxValue;
            for (var i = 0; i < m12s2Rep2ManaBurstSpreads.Count; ++i)
            {
                var p = m12s2Rep2ManaBurstSpreads[i].Target.Actor.Position;
                var d = (p.X - targetXZ.X) * (p.X - targetXZ.X) + (p.Z - targetXZ.Z) * (p.Z - targetXZ.Z);
                if (d < bestDist) { bestDist = d; bestIdx = i; }
            }
            if (bestIdx >= 0) m12s2Rep2ManaBurstSpreads.RemoveAt(bestIdx);
            ++m12s2Rep2ManaBurstCasts;
        }

        if (DtSavHas("Replication2HeavySlam") && action == 46312u)
        {
            var bestIdx = -1;
            var bestDist = float.MaxValue;
            for (var i = 0; i < m12s2Rep2HeavySlamStacks.Count; ++i)
            {
                var p = m12s2Rep2HeavySlamStacks[i].Target.Actor.Position;
                var d = (p.X - targetXZ.X) * (p.X - targetXZ.X) + (p.Z - targetXZ.Z) * (p.Z - targetXZ.Z);
                if (d < bestDist) { bestDist = d; bestIdx = i; }
            }
            if (bestIdx >= 0) m12s2Rep2HeavySlamStacks.RemoveAt(bestIdx);
            ++m12s2Rep2HeavySlamCasts;
        }

        if (DtSavHas("Replication2HemorrhagicProjection") && action == 46315u)
        {
            ++m12s2Rep2HemorrhagicCasts;
            m12s2Rep2HemorrhagicTargets = 0;
        }

        if (DtSavHas("Replication2ReenactmentAOEs") && action is 46317u or 48099u or 47394u or 48733u)
        {
            if (m12s2Rep2ReenactAoes.Count > 0) m12s2Rep2ReenactAoes.RemoveAt(0);
        }

        if (DtSavHas("Replication2ReenactmentTowers") && action is 46317u or 48099u or 47394u or 48733u)
        {
            if (m12s2Rep2ReenactTowers.Count > 0) m12s2Rep2ReenactTowers.RemoveAt(0);
        }

        if (DtSavHas("Replication2ReenactmentScaldingWaves"))
        {
            if (action is 48099u or 47394u or 48733u)
            {
                if (m12s2Rep2ReenactWaves.Count > 0) m12s2Rep2ReenactWaves.RemoveAt(0);
            }
            else if (action == 47329u)
            {
                m12s2Rep2ReenactWaves.Clear();
            }
        }

        if (DtSavHas("Replication2TimelessSpite") && action == 46384u)
        {
            ++m12s2TimelessSpiteCasts;
            if (m12s2TimelessSpiteCasts >= 2) m12s2TimelessActivation = default;
        }

        if (DtSavHas("ManaSphere"))
        {
            if (action == 46333u)
            {
                M12S2SphereShape? sh = caster.Actor.Oid switch
                {
                    0x4B06u => M12S2SphereShape.BlueSphere,
                    0x4B07u => M12S2SphereShape.GreenDonut,
                    0x4B08u => M12S2SphereShape.PurpleBowtie,
                    0x4B09u => M12S2SphereShape.OrangeBowtie,
                    _ => null,
                };
                if (sh != null)
                {
                    m12s2ManaSpheres.Add(new(caster, sh.Value, targetXZ));
                    if (m12s2ManaSpheres.Count == 8) M12S2SortManaSpheres();
                }
            }
            else if (action == 46335u)
            {
                for (var i = 0; i < m12s2ManaSpheres.Count; ++i)
                {
                    if (ReferenceEquals(m12s2ManaSpheres[i].Actor, caster))
                    {
                        var s = m12s2ManaSpheres[i];
                        var hole = m12s2BlackHoles[s.Side];
                        hole.Waves[s.Order][hole.WaveCounts[s.Order]++] = s.Shape;
                        m12s2ManaSpheres.RemoveAt(i);
                        break;
                    }
                }
            }
            else if (action == 46334u && Actors.TryGetValue(target, out var burstTgt))
            {
                var pos = burstTgt.Actor.Position;
                for (var i = 0; i < m12s2ManaSpheres.Count; ++i)
                {
                    var s = m12s2ManaSpheres[i];
                    if (s.Order == 0 && SbExInCircle(s.Actor.Actor.Position, pos, 5f))
                        s.Order = 1;
                }
            }
        }

        if (DtSavHas("BloodWakeningReplay") && action is 46337u or 46338u or 46339u or 46340u)
        {
            ++m12s2BloodWakeningCasts;
            if (m12s2BloodActiveWave == 0)
            {
                ++m12s2BloodWave1Resolved;
                if (m12s2BloodWave1Resolved >= m12s2BloodWave1.Count)
                    m12s2BloodActiveWave = m12s2BloodWave2.Count > 0 ? 1 : -1;
            }
            else if (m12s2BloodActiveWave == 1)
            {
                ++m12s2BloodWave2Resolved;
                if (m12s2BloodWave2Resolved >= m12s2BloodWave2.Count)
                    m12s2BloodActiveWave = -1;
            }
        }

        if (DtSavHas("Netherworld") && action == 46381u)
        {
            m12s2NetherActivation = default;
            ++m12s2NetherworldCasts;
        }

        if (DtSavHas("IdyllicDreamPowerGusherSnakingKick"))
        {
            if (action is 46358u or 48789u)
            {
                ++m12s2PowerGusherCasts;
                m12s2PowerGusherVisible = false;
                if (m12s2PowerGusherWatchTeleport) m12s2PowerGusherPredicted.Clear();
            }
            if (m12s2PowerGusherWatchTeleport)
            {
                if (action == 46365u)
                {
                    var cPos = caster.Actor.Position;
                    for (var i = m12s2PowerGusherPredicted.Count - 1; i >= 0; --i)
                    {
                        if (SbExInCircle(m12s2PowerGusherPredicted[i].Origin, cPos, 1f))
                        {
                            m12s2PowerGusherPortaled.Add(m12s2PowerGusherPredicted[i]);
                            m12s2PowerGusherPredicted.RemoveAt(i);
                        }
                    }
                }
                else if (action == 46366u)
                {
                    for (var i = 0; i < m12s2PowerGusherPortaled.Count; ++i)
                        m12s2PowerGusherPredicted.Add(m12s2PowerGusherPortaled[i] with { Origin = targetXZ });
                    m12s2PowerGusherPortaled.Clear();
                }
                else if (action == 46297u)
                {
                    var oldPos = caster.Actor.Position;
                    for (var i = 0; i < m12s2PowerGusherPredicted.Count; ++i)
                    {
                        if (SbExInCircle(m12s2PowerGusherPredicted[i].Origin, oldPos, 1f))
                            m12s2PowerGusherPredicted[i] = m12s2PowerGusherPredicted[i] with { Origin = targetXZ };
                    }
                }
            }
        }

        if (DtSavHas("ArcadianArcanum") && action == 47577u)
        {
            ++m12s2ArcanumCasts;
            m12s2ArcanumSpreads.Clear();
        }

        if (DtSavHas("IdyllicDreamWurmStackSpread"))
        {
            if (action is 46359u or 46361u) ++m12s2DreamWurmCasts;
            if (action is 46360u or 46361u && m12s2DreamWurmStored.Count > 0) m12s2DreamWurmStored.RemoveAt(0);
        }

        if (DtSavHas("IdyllicDreamElementalMeteor") && action == 46324u)
        {
            ++m12s2MeteorCasts;
            m12s2MeteorTowers.Clear();
            m12s2Meteors.Clear();
            m12s2LightVuln = 0;
            m12s2MeteorDrawIcons = false;
        }

        if (DtSavHas("IdyllicDreamWindTower") && action == 46326u)
        {
            m12s2WindTowerKbs.Clear();
            m12s2WindTowerInit = false;
        }

        if (DtSavHas("IdyllicDreamLindwurmsDarkII") && action is 46326u or 46324u)
        {
            m12s2DarkIISources.Clear();
        }

        if (DtSavHas("LindwurmsStoneIII") && action == 46327u) ++m12s2StoneIIICasts;
        if (DtSavHas("LindwurmsPortent") && action == 46330u)
        {
            ++m12s2PortentCasts;
            m12s2PortentSources.Clear();
            m12s2PortentBaits.Clear();
        }

        if (DtSavHas("IdyllicDreamManaBurstPlayer") && action == 48099u && Actors.TryGetValue(target, out var mbTgt))
        {
            var pos = mbTgt.Actor.Position;
            for (var i = m12s2ManaBurstPlayerPredicted.Count - 1; i >= 0; --i)
                if (SbExInCircle(m12s2ManaBurstPlayerPredicted[i].Origin, pos, 1f))
                    m12s2ManaBurstPlayerPredicted.RemoveAt(i);
        }

        if (DtSavHas("IdyllicDreamHeavySlamPlayer") && action == 48733u)
        {
            var pos = caster.Actor.Position;
            for (var i = m12s2HeavySlamPlayerTowers.Count - 1; i >= 0; --i)
                if (SbExInCircle(m12s2HeavySlamPlayerTowers[i].Position, pos, 1f))
                    m12s2HeavySlamPlayerTowers.RemoveAt(i);
        }

        if (DtSavHas("IdyllicDreamPlayerCastCounter") && action is 48099u or 48733u) ++m12s2PlayerReplayCasts;
    }

    private void M12S2SortManaSpheres()
    {
        m12s2CloseShapeCount = 0;
        m12s2CloseSide = -1;
        for (var i = 0; i < m12s2ManaSpheres.Count; ++i)
            m12s2ManaSpheres[i].Side = m12s2ManaSpheres[i].Origin.X < 100f ? 0 : 1;

        for (var side = 0; side < 2; ++side)
        {
            var hPos = m12s2BlackHoles[side].Position;
            if (!m12s2ManaSpheres.Any(s => s.Side == side && SbExInCircle(s.Origin, hPos, 8f))) continue;
            m12s2CloseSide = side;
            for (var i = 0; i < m12s2ManaSpheres.Count; ++i)
            {
                var s = m12s2ManaSpheres[i];
                if (s.Side != side) continue;
                if (SbExInCircle(s.Origin, hPos, 8f))
                {
                    s.Order = 0;
                    m12s2CloseShapes[m12s2CloseShapeCount++] = s.Shape;
                }
                else s.Order = 1;
            }
        }
    }

    private IEnumerable<BozjaAoe> M12S2Visible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SnakingKick":
                if (m12s2Casts.TryGetValue(rule.Component, out var sks))
                    foreach (var c in sks) yield return new(c, false, Risky: m12s2SnakingRisky);
                yield break;
            case "WingedScourgeSecond":
                if (m12s2WingedSecondDraw)
                    foreach (var s in m12s2WingedSecondSources)
                    {
                        yield return new(EwExMakeCast(rule, Primary!, M12S2Cone30_50, s.Source, m12s2WingedSecondOrient, s.Activation), false);
                        yield return new(EwExMakeCast(rule, Primary!, M12S2Cone30_50, s.Source, m12s2WingedSecondOrient + MathF.PI, s.Activation), false);
                    }
                yield break;
            case "DoubleSobatBuster":
                foreach (var a in EwExBaitVisible(viewer, rule, m12s2DoubleSobatBaits, false)) yield return a;
                yield break;
            case "EsotericFinisher":
                foreach (var a in EwExBaitVisible(viewer, rule, m12s2EsotericBaits, true)) yield return a;
                yield break;
            case "Replication2ScaldingWaves":
                if (!ReferenceEquals(viewer, m12s2Rep2ScaldingSource))
                    foreach (var a in EwExBaitVisible(viewer, rule, m12s2Rep2ScaldingBaits, false)) yield return a;
                yield break;
            case "Replication2HemorrhagicProjection":
                foreach (var a in EwExBaitVisible(viewer, rule, m12s2Rep2HemorrhagicBaits, true)) yield return a;
                yield break;
            case "Replication2ReenactmentAOEs":
                {
                    var limit = Math.Min(4, m12s2Rep2ReenactAoes.Count);
                    for (var i = 0; i < limit; ++i)
                    {
                        var p = m12s2Rep2ReenactAoes[i];
                        if (p == null) continue;
                        yield return new(EwExMakeCast(rule, Primary!, p.Shape, p.Origin, p.Rotation, p.Activation), i < 2, Risky: i < 2);
                    }
                    yield break;
                }
            case "Replication2ReenactmentTowers":
                {
                    var limit = Math.Min(4, m12s2Rep2ReenactTowers.Count);
                    for (var i = 0; i < limit; ++i)
                    {
                        var t = m12s2Rep2ReenactTowers[i];
                        if (t.Position != null)
                            yield return new(SbExMakeCast(rule, Primary!, M12S2Circle5, t.Position.Value, 0f, t.Activation), false, SafeColor: i < 2);
                    }
                    yield break;
                }
            case "Replication2ReenactmentScaldingWaves":
                foreach (var a in EwExBaitVisible(viewer, rule, m12s2Rep2ReenactWaveBaits, false)) yield return a;
                yield break;
            case "BloodWakeningReplay":
                {
                    if (m12s2BloodActiveWave == 0)
                        for (var i = m12s2BloodWave1Resolved; i < m12s2BloodWave1.Count; ++i)
                            yield return new(EwExMakeCast(rule, Primary!, m12s2BloodWave1[i].Shape, m12s2BloodWave1[i].Origin, m12s2BloodWave1[i].Rotation, m12s2BloodWave1[i].Activation), false);
                    else if (m12s2BloodActiveWave == 1)
                        for (var i = m12s2BloodWave2Resolved; i < m12s2BloodWave2.Count; ++i)
                            yield return new(EwExMakeCast(rule, Primary!, m12s2BloodWave2[i].Shape, m12s2BloodWave2[i].Origin, m12s2BloodWave2[i].Rotation, m12s2BloodWave2[i].Activation), false);
                    yield break;
                }
            case "IdyllicDreamArena":
                if (m12s2DreamArenaPredictAct != default)
                    yield return new(EwExMakeCast(rule, Primary!, new JeunoClipperPolygonTemplate(DawntrailSavageCatalog.M12SP2SplitAoePoly, Center), Center, 0f, m12s2DreamArenaPredictAct), false);
                yield break;
            case "IdyllicDreamPowerGusherSnakingKick":
                if (m12s2PowerGusherVisible)
                    foreach (var p in m12s2PowerGusherPredicted)
                        yield return new(EwExMakeCast(rule, Primary!, p.Shape, p.Origin, p.Rotation, p.Activation), false);
                yield break;
            case "IdyllicDreamElementalMeteor":
                if (m12s2MeteorDrawIcons)
                {
                    var vSlot = ViewerSlot(viewer);
                    var lightVuln = vSlot is >= 0 and < 64 && (m12s2LightVuln & (1UL << vSlot)) != 0;
                    for (var i = 0; i < m12s2Meteors.Count; ++i)
                    {
                        var m = m12s2Meteors[i];
                        var pos = m.Actor.Actor.Position;
                        var forbidden = m.Element is M12S2Element.Wind or M12S2Element.Dark ? lightVuln : !lightVuln;
                        yield return new(SbExMakeCast(rule, Primary!, M12S2Circle3, pos, 0f, m12s2MeteorTowers.Count > 0 ? m12s2MeteorTowers[0].Activation : Now), false, SafeColor: !forbidden);
                    }
                }
                yield break;
            case "IdyllicDreamLindwurmsDarkII":
                foreach (var a in EwExBaitVisible(viewer, rule, m12s2DarkIIBaits, false)) yield return a;
                yield break;
            case "LindwurmsPortent":
                foreach (var a in EwExBaitVisible(viewer, rule, m12s2PortentBaits, false)) yield return a;
                yield break;
            case "IdyllicDreamManaBurstPlayer":
                foreach (var m in m12s2ManaBurstPlayerPredicted)
                    yield return new(EwExMakeCast(rule, Primary!, M12S2Circle20, m.Origin, 0f, m.Activation), false);
                yield break;
            case "IdyllicDreamHeavySlamPlayer":
                foreach (var t in m12s2HeavySlamPlayerTowers)
                    yield return new(SbExMakeCast(rule, Primary!, M12S2Circle5, t.Position, 0f, t.Activation), false, SafeColor: true);
                yield break;
        }
        if (M12S2SimpleShape(rule.Component) != null && m12s2Casts.TryGetValue(rule.Component, out var list))
            foreach (var c in list) yield return new(c, false);
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M12S2ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "MightyMagicTopTierSlamFirstBait":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m12s2Rep1FirstStacks, m12s2Rep1FirstSpreads)) yield return o;
                yield break;
            case "Replication1SecondBait":
                {
                    var vSlot = ViewerSlot(viewer);
                    var assign = vSlot is >= 0 and < 8 ? m12s2Rep1SecondAssign[vSlot] : M12S2Rep1Assign.None;
                    if (m12s2Rep1HighlightClone)
                        foreach (var c in m12s2Rep1SecondClones)
                            if (c.Element != M12S2Rep1Assign.None && (assign == M12S2Rep1Assign.None || c.Element == assign))
                                yield return (SbExMakeCast(rule, Primary!, M12S2Circle1_25, c.Actor.Actor.Position, 0f, Now), false);
                    yield break;
                }
            case "MightyMagicTopTierSlamSecondBait":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m12s2Rep1SecondStacks, m12s2Rep1SecondSpreads)) yield return o;
                yield break;
            case "DoubleSobatBuster":
                foreach (var o in EwExBaitOutlines(viewer, rule, m12s2DoubleSobatBaits, false)) yield return o;
                yield break;
            case "EsotericFinisher":
                foreach (var o in EwExBaitOutlines(viewer, rule, m12s2EsotericBaits, true)) yield return o;
                yield break;
            case "Replication2FirefallSplash":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m12s2Rep2FirefallSpreads, includeDeadTargets: true)) yield return o;
                yield break;
            case "Replication2ScaldingWaves":
                {
                    if (!ReferenceEquals(viewer, m12s2Rep2ScaldingSource))
                        foreach (var o in EwExBaitOutlines(viewer, rule, m12s2Rep2ScaldingBaits, false)) yield return o;
                    var vSlot = ViewerSlot(viewer);
                    var source = m12s2Rep2ScaldingSource;
                    var clone = vSlot is >= 0 and < 8 ? m12s2Rep2WurmsBySlot[vSlot] : null;
                    if (clone != null && source != null && ((M12S2Rep2Role)clone.AssignedRole is M12S2Rep2Role.Cone1 or M12S2Rep2Role.Cone2 or M12S2Rep2Role.Stack1 or M12S2Rep2Role.Stack2))
                    {
                        var (bX, bZ) = M12S2Dir(MathF.PI); // DN RelativeNorth = N
                        var bossPos = Center + 18f * new Vector3(bX, 0f, bZ);
                        var perp = new Vector3(-bZ, 0f, bX); // OrthoR in XZ left-handed: check OrthoR = (-d.Z, d.X)
                        Vector3 targetPos = (M12S2Rep2Role)clone.AssignedRole switch
                        {
                            M12S2Rep2Role.Stack1 => bossPos + 6f * perp,
                            M12S2Rep2Role.Cone1 => bossPos + 2f * perp,
                            M12S2Rep2Role.Cone2 => bossPos - 2f * perp,
                            _ => bossPos - 6f * perp,
                        };
                        var inPos = SbExInCircle(viewer.Actor.Position, targetPos, 2f);
                        yield return (SbExMakeCast(rule, Primary!, M12S2SafeSpot1, targetPos, 0f, Now), inPos);
                    }
                    yield break;
                }
            case "Replication2ManaBurst":
                {
                    foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m12s2Rep2ManaBurstSpreads, includeDeadTargets: true)) yield return o;
                    var vSlot = ViewerSlot(viewer);
                    var clone = vSlot is >= 0 and < 8 ? m12s2Rep2WurmsBySlot[vSlot] : null;
                    if (clone != null && (M12S2Rep2Role)clone.AssignedRole is M12S2Rep2Role.None or M12S2Rep2Role.Defam1 or M12S2Rep2Role.Defam2)
                    {
                        var ang = (M12S2Rep2Role)clone.AssignedRole switch
                        {
                            M12S2Rep2Role.Defam1 => M12S2NormRad(MathF.PI - 100f * MathConstants.DegToRad),
                            M12S2Rep2Role.Defam2 => M12S2NormRad(MathF.PI + 100f * MathConstants.DegToRad),
                            _ => 0f,
                        };
                        var (s, c) = M12S2Dir(ang);
                        var targetPos = Center + 19f * new Vector3(s, 0f, c);
                        var inPos = SbExInCircle(viewer.Actor.Position, targetPos, 2f);
                        yield return (SbExMakeCast(rule, Primary!, M12S2SafeSpot1, targetPos, 0f, Now), inPos);
                    }
                    yield break;
                }
            case "Replication2HeavySlam":
                {
                    var vSlot = ViewerSlot(viewer);
                    var clone = vSlot is >= 0 and < 8 ? m12s2Rep2WurmsBySlot[vSlot] : null;
                    if (clone == null)
                    {
                        foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m12s2Rep2HeavySlamStacks, [], includeDeadTargets: true)) yield return o;
                        yield break;
                    }
                    var isCw = (M12S2Rep2Role)clone.AssignedRole is M12S2Rep2Role.Boss or M12S2Rep2Role.Cone1 or M12S2Rep2Role.Stack1 or M12S2Rep2Role.Defam1;
                    foreach (var s in m12s2Rep2HeavySlamStacks)
                    {
                        var sSlot = ViewerSlot(s.Target);
                        var sClone = sSlot is >= 0 and < 8 ? m12s2Rep2WurmsBySlot[sSlot] : null;
                        if (sClone == null) continue;
                        var stackCw = (M12S2Rep2Role)sClone.AssignedRole == M12S2Rep2Role.Stack1;
                        if (isCw == stackCw)
                            foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [s], [], includeDeadTargets: true))
                                yield return o;
                    }
                    yield break;
                }
            case "Replication2HemorrhagicProjection":
                foreach (var o in EwExBaitOutlines(viewer, rule, m12s2Rep2HemorrhagicBaits, true)) yield return o;
                yield break;
            case "Replication2ReenactmentScaldingWaves":
                foreach (var o in EwExBaitOutlines(viewer, rule, m12s2Rep2ReenactWaveBaits, false)) yield return o;
                yield break;
            case "Replication2TimelessSpite":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m12s2TimelessStacks, [])) yield return o;
                yield break;
            case "ManaSphere":
                {
                    var vSlot = ViewerSlot(viewer);
                    var letter = vSlot is >= 0 and < 8 ? m12s2ManaLetters[vSlot] : 0;
                    for (var i = 0; i < m12s2ManaSpheres.Count; ++i)
                    {
                        var s = m12s2ManaSpheres[i];
                        var pos = s.Actor.Actor.Position;
                        GeometryTemplate sh = s.Shape switch
                        {
                            M12S2SphereShape.BlueSphere => new CircleTemplate(1.2f),
                            M12S2SphereShape.GreenDonut => M12S2Donut1_2,
                            _ => M12S2BowtieCone,
                        };
                        var rot = s.Shape == M12S2SphereShape.OrangeBowtie ? 90f * MathConstants.DegToRad : 0f;
                        yield return (SbExMakeCast(rule, Primary!, sh, pos, rot, Now), false);
                        if (s.Shape is M12S2SphereShape.PurpleBowtie or M12S2SphereShape.OrangeBowtie)
                            yield return (SbExMakeCast(rule, Primary!, sh, pos, rot + MathF.PI, Now), false);
                        if (letter == 2 && s.Order == 0 && s.Side != m12s2CloseSide && m12s2CloseShapes.Take(m12s2CloseShapeCount).Contains(s.Shape))
                            yield return (SbExMakeCast(rule, Primary!, M12S2Circle2, pos, 0f, Now), true);
                    }
                    yield break;
                }
            case "Netherworld":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m12s2NetherStacks, [])) yield return o;
                yield break;
            case "ArcadianArcanum":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m12s2ArcanumSpreads)) yield return o;
                yield break;
            case "IdyllicDreamWurmStackSpread":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m12s2DreamWurmStacks, m12s2DreamWurmSpreads)) yield return o;
                yield break;
            case "IdyllicDreamLindwurmsDarkII":
                foreach (var o in EwExBaitOutlines(viewer, rule, m12s2DarkIIBaits, false)) yield return o;
                yield break;
            case "LindwurmsPortent":
                foreach (var o in EwExBaitOutlines(viewer, rule, m12s2PortentBaits, false)) yield return o;
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> M12S2ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component is not ("Replication2Staging" or "IdyllicDreamStaging")) yield break;
        var isRep2 = rule.Component == "Replication2Staging";
        var wAssigned = isRep2 ? m12s2Rep2WurmsAssigned : m12s2DreamWurmsAssigned;
        if (wAssigned) yield break;
        var vSlot = ViewerSlot(viewer);
        var pClone = vSlot is >= 0 and < 8 ? (isRep2 ? m12s2Rep2PlayersBySlot[vSlot] : m12s2DreamPlayersBySlot[vSlot]) : null;
        if (pClone == null) yield break;
        var wClones = isRep2 ? m12s2Rep2WurmClones : m12s2DreamWurmClones;
        for (var i = 0; i < wClones.Count; ++i)
        {
            var w = wClones[i];
            if (w.Locked || w.Target == null) continue;
            yield return (w.Actor.Actor.Position, w.Target.Actor.Position, pClone.WantedRole == w.AssignedRole);
        }
    }

    private IEnumerable<(Vector3 Position, float Rotation, bool Safe, bool IsObject)> M12S2ForegroundObjects(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "Replication1SecondBait")
        {
            var vSlot = ViewerSlot(viewer);
            var assign = vSlot is >= 0 and < 8 ? m12s2Rep1SecondAssign[vSlot] : M12S2Rep1Assign.None;
            foreach (var c in m12s2Rep1SecondClones)
            {
                if (c.Element == M12S2Rep1Assign.None) continue;
                if (assign != M12S2Rep1Assign.None)
                {
                    if (c.Element == assign)
                        yield return (c.Actor.Actor.Position, c.Actor.Actor.Rotation, false, true);
                }
                else
                {
                    yield return (c.Actor.Actor.Position, c.Actor.Actor.Rotation, c.Element == M12S2Rep1Assign.Fire ? false : false, c.Element == M12S2Rep1Assign.Fire);
                }
            }
        }
        else if (rule.Component is "Replication2Staging" or "IdyllicDreamStaging")
        {
            var isRep2 = rule.Component == "Replication2Staging";
            if (isRep2 ? m12s2Rep2WurmsAssigned : m12s2DreamWurmsAssigned) yield break;
            var vSlot = ViewerSlot(viewer);
            var pClone = vSlot is >= 0 and < 8 ? (isRep2 ? m12s2Rep2PlayersBySlot[vSlot] : m12s2DreamPlayersBySlot[vSlot]) : null;
            if (pClone == null) yield break;
            var wClones = isRep2 ? m12s2Rep2WurmClones : m12s2DreamWurmClones;
            for (var i = 0; i < wClones.Count; ++i)
            {
                var w = wClones[i];
                if (!w.Locked && w.Target != null)
                    yield return (w.Actor.Actor.Position, w.Actor.Actor.Rotation, false, true);
            }
        }
    }

    private IEnumerable<BozjaHint> M12S2Hints(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "MightyMagicTopTierSlamFirstBait":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m12s2Rep1FirstStacks, m12s2Rep1FirstSpreads)) yield return h;
                yield break;
            case "Replication1SecondBait":
                if (vSlot is >= 0 and < 8 && m12s2Rep1SecondAssign[vSlot] != M12S2Rep1Assign.None)
                    yield return new($"Assignment: {m12s2Rep1SecondAssign[vSlot]}", false);
                yield break;
            case "Replication1Guidance":
                if (SbExLivingParty().Any(p => p.Actor.Statuses.OfType<ReplayStatus>().Any(s => s.Id is 2937u or 3323u)))
                {
                    var bait = viewer.Statuses.OfType<ReplayStatus>().Any(s => s.Id == 3323u) ? "Fire" : "Dark";
                    yield return new($"Bait {bait}", false);
                }
                yield break;
            case "MightyMagicTopTierSlamSecondBait":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m12s2Rep1SecondStacks, m12s2Rep1SecondSpreads)) yield return h;
                if (vSlot is >= 0 and < 64)
                {
                    var bit = 1UL << vSlot;
                    if ((m12s2Rep1FireVuln & bit) != 0 && m12s2Rep1SecondStacks.Any(s => ReferenceEquals(s.Target, viewer)))
                        yield return new("Avoid baiting fire!");
                    if ((m12s2Rep1DarkVuln & bit) != 0 && m12s2Rep1SecondSpreads.Any(s => ReferenceEquals(s.Target, viewer)))
                        yield return new("Avoid baiting dark!");
                }
                yield break;
            case "DoubleSobatBuster":
                foreach (var h in EwExBaitHints(viewer, m12s2DoubleSobatBaits, false, 0)) yield return h;
                yield break;
            case "EsotericFinisher":
                if (m12s2EsotericEnableHints)
                    foreach (var h in EwExBaitHints(viewer, m12s2EsotericBaits, true, 0)) yield return h;
                yield break;
            case "Replication2Staging" or "IdyllicDreamStaging":
                {
                    var isRep2 = rule.Component == "Replication2Staging";
                    if (vSlot is < 0 or >= 8) yield break;
                    var p = isRep2 ? m12s2Rep2PlayersBySlot[vSlot] : m12s2DreamPlayersBySlot[vSlot];
                    if (p == null) yield break;
                    var w = isRep2 ? m12s2Rep2WurmsBySlot[vSlot] : m12s2DreamWurmsBySlot[vSlot];
                    if (isRep2 || !m12s2DreamWurmsFinished)
                    {
                        if (w != null)
                        {
                            if (isRep2) yield return new($"Clone: {M12S2Rep2RoleNames[w.AssignedRole]}", false);
                            else yield return new($"Clone: {w.Shape}, order {w.SpawnOrder + 1}, group {(w.PositionAngle > 0f ? "N" : "S")}", false);
                        }
                        else
                        {
                            var wName = p.WantedRole < 0 ? "???" : (isRep2 ? M12S2Rep2RoleNames[p.WantedRole] : M12S2Rep3RoleNames[p.WantedRole]);
                            yield return new($"Position: {M12S2ClockNames[p.Clock]}, role: {wName}", false);
                        }
                    }
                    if (!(isRep2 ? m12s2Rep2WurmsAssigned : m12s2DreamWurmsAssigned))
                    {
                        var wClones = isRep2 ? m12s2Rep2WurmClones : m12s2DreamWurmClones;
                        var correctExists = wClones.Any(wc => wc.Target != null && p.WantedRole == wc.AssignedRole && !ReferenceEquals(wc.Target, viewer));
                        var wrongGrab = wClones.Any(wc => ReferenceEquals(wc.Target, viewer) && p.WantedRole != wc.AssignedRole);
                        if (correctExists) yield return new("Grab correct tether!");
                        if (wrongGrab) yield return new("Pass tether!");
                    }
                    yield break;
                }
            case "Replication2FirefallSplash":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m12s2Rep2FirefallSpreads)) yield return h;
                yield break;
            case "Replication2ScaldingWaves":
                if (!ReferenceEquals(viewer, m12s2Rep2ScaldingSource))
                    foreach (var h in EwExBaitHints(viewer, m12s2Rep2ScaldingBaits, false, 0)) yield return h;
                yield break;
            case "Replication2ManaBurst":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m12s2Rep2ManaBurstSpreads)) yield return h;
                yield break;
            case "Replication2HeavySlam":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m12s2Rep2HeavySlamStacks, [])) yield return h;
                yield break;
            case "Replication2HemorrhagicProjection":
                foreach (var h in EwExBaitHints(viewer, m12s2Rep2HemorrhagicBaits, true, 0)) yield return h;
                yield break;
            case "Replication2ReenactmentTowers":
                foreach (var h in DtSavTowerHints(viewer, M12S2BuildReenactTowers())) yield return h;
                yield break;
            case "Replication2ReenactmentScaldingWaves":
                foreach (var h in EwExBaitHints(viewer, m12s2Rep2ReenactWaveBaits, false, 0)) yield return h;
                yield break;
            case "Replication2TimelessSpite":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m12s2TimelessStacks, [])) yield return h;
                yield break;
            case "ManaSphere":
                if (vSlot is >= 0 and < 8 && m12s2ManaLetters[vSlot] != 0)
                    yield return new($"Debuff: {(m12s2ManaLetters[vSlot] == 1 ? "A" : "B")}", false);
                yield break;
            case "Netherworld":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m12s2NetherStacks, [])) yield return h;
                yield break;
            case "ArcadianArcanum":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m12s2ArcanumSpreads)) yield return h;
                yield break;
            case "IdyllicDreamElementalMeteor":
                if (m12s2MeteorDrawIcons)
                    foreach (var h in DtSavTowerHints(viewer, m12s2MeteorTowers)) yield return h;
                yield break;
            case "IdyllicDreamWindTower":
                if (M12S2Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                yield break;
            case "IdyllicDreamDoom":
                if (m12s2DoomSlots != 0 && M12S2CanEsuna(viewer.Actor.ClassJob))
                {
                    foreach (var (slot, a) in SbExLivingParty())
                        if (slot is >= 0 and < 64 && (m12s2DoomSlots & (1UL << slot)) != 0)
                        {
                            yield return new($"Cleanse {a.Actor.Name}!");
                            yield break;
                        }
                }
                yield break;
            case "IdyllicDreamHotBlooded":
                if (!m12s2HotBloodedResolved && vSlot is >= 0 and < 8 && m12s2HotBloodedStay[vSlot] != default)
                    yield return new((m12s2HotBloodedStay[vSlot] - Now).TotalSeconds <= 1.5d ? "Don't move!" : "Prepare to stop", false);
                yield break;
            case "LindwurmsPortent":
                foreach (var h in EwExBaitHints(viewer, m12s2PortentBaits.Where(b => !ReferenceEquals(b.Source, viewer) || ReferenceEquals(b.Target, viewer)), false, 0)) yield return h;
                yield break;
            case "IdyllicDreamArena":
                if (m12s2DreamArenaPredictAct != default && DtSavClipperDistance(DawntrailSavageCatalog.M12SP2SplitAoePoly, Center, viewer.Actor.Position.X, viewer.Actor.Position.Z) <= 0f)
                    yield return new("Go to correct plattform!");
                yield break;
        }
    }

    private static bool M12S2CanEsuna(uint cj) => cj is 6 or 24 or 28 or 33 or 40 or 26 or 42;

    private IEnumerable<string> M12S2GlobalHints(BozjaRule rule)
    {
        if (rule.Component is "ArcadiaAflame" or "IdyllicDreamRaidwide" or "LindwurmsMeteor" or "ArcadianHell5x" or "ArcadianHell9x")
        {
            if (m12s2Casts.TryGetValue(rule.Component, out var list) && list.Count > 0)
                yield return "Raidwide";
        }
    }

    private IEnumerable<BozjaZone> M12S2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SnakingKick":
                if (m12s2SnakingRisky && m12s2Casts.TryGetValue(rule.Component, out var sks))
                    foreach (var c in sks)
                        yield return new($"m12s2/snaking/{c.Generation}", rule.Component, c.Activation, c.Shape!, c.Origin, c.Rotation);
                yield break;
            case "MightyMagicTopTierSlamFirstBait":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m12s2Rep1FirstStacks, m12s2Rep1FirstSpreads)) yield return z;
                yield break;
            case "WingedScourgeSecond":
                if (m12s2WingedSecondDraw)
                    for (var i = 0; i < m12s2WingedSecondSources.Count; ++i)
                    {
                        var s = m12s2WingedSecondSources[i];
                        yield return new($"m12s2/ws2/{i}/a", rule.Component, s.Activation, M12S2Cone30_50, s.Source, m12s2WingedSecondOrient);
                        yield return new($"m12s2/ws2/{i}/b", rule.Component, s.Activation, M12S2Cone30_50, s.Source, m12s2WingedSecondOrient + MathF.PI);
                    }
                yield break;
            case "MightyMagicTopTierSlamSecondBait":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m12s2Rep1SecondStacks, m12s2Rep1SecondSpreads)) yield return z;
                yield break;
            case "DoubleSobatBuster":
                foreach (var z in DtSavBaitNavigation(viewer, rule, m12s2DoubleSobatBaits, false)) yield return z;
                yield break;
            case "EsotericFinisher":
                foreach (var z in DtSavBaitNavigation(viewer, rule, m12s2EsotericBaits, true)) yield return z;
                yield break;
            case "Replication2FirefallSplash":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m12s2Rep2FirefallSpreads)) yield return z;
                yield break;
            case "Replication2ManaBurst":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m12s2Rep2ManaBurstSpreads)) yield return z;
                yield break;
            case "Replication2HeavySlam":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m12s2Rep2HeavySlamStacks, [])) yield return z;
                yield break;
            case "Replication2ReenactmentAOEs":
                {
                    var limit = Math.Min(2, m12s2Rep2ReenactAoes.Count);
                    for (var i = 0; i < limit; ++i)
                    {
                        var p = m12s2Rep2ReenactAoes[i];
                        if (p != null)
                            yield return new($"m12s2/reenact/aoe/{i}", rule.Component, p.Activation, p.Shape, p.Origin, p.Rotation);
                    }
                    yield break;
                }
            case "Replication2ReenactmentTowers":
                foreach (var z in DtSavTowerNavigation(viewer, rule, M12S2BuildReenactTowers(), "m12s2/reenact/tower")) yield return z;
                yield break;
            case "Replication2ReenactmentScaldingWaves":
                foreach (var z in DtSavBaitNavigation(viewer, rule, m12s2Rep2ReenactWaveBaits, false)) yield return z;
                yield break;
            case "Replication2TimelessSpite":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m12s2TimelessStacks, [])) yield return z;
                yield break;
            case "BloodWakeningReplay":
                {
                    if (m12s2BloodActiveWave == 0)
                        for (var i = m12s2BloodWave1Resolved; i < m12s2BloodWave1.Count; ++i)
                            yield return new($"m12s2/bw1/{i}", rule.Component, m12s2BloodWave1[i].Activation, m12s2BloodWave1[i].Shape, m12s2BloodWave1[i].Origin, m12s2BloodWave1[i].Rotation);
                    else if (m12s2BloodActiveWave == 1)
                        for (var i = m12s2BloodWave2Resolved; i < m12s2BloodWave2.Count; ++i)
                            yield return new($"m12s2/bw2/{i}", rule.Component, m12s2BloodWave2[i].Activation, m12s2BloodWave2[i].Shape, m12s2BloodWave2[i].Origin, m12s2BloodWave2[i].Rotation);
                    yield break;
                }
            case "Netherworld":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m12s2NetherStacks, [])) yield return z;
                yield break;
            case "IdyllicDreamArena":
                if (m12s2DreamArenaPredictAct != default)
                    yield return new("m12s2/dream/arena", rule.Component, m12s2DreamArenaPredictAct,
                        new DtSavClipperSdfTemplate(DawntrailSavageCatalog.M12SP2SplitAoePoly, Center, false), Center, 0f);
                yield break;
            case "IdyllicDreamPowerGusherSnakingKick":
                if (m12s2PowerGusherVisible)
                    for (var i = 0; i < m12s2PowerGusherPredicted.Count; ++i)
                    {
                        var p = m12s2PowerGusherPredicted[i];
                        yield return new($"m12s2/pg/{i}", rule.Component, p.Activation, p.Shape, p.Origin, p.Rotation);
                    }
                yield break;
            case "ArcadianArcanum":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m12s2ArcanumSpreads)) yield return z;
                yield break;
            case "IdyllicDreamWurmStackSpread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m12s2DreamWurmStacks, m12s2DreamWurmSpreads)) yield return z;
                yield break;
            case "IdyllicDreamElementalMeteor":
                if (m12s2MeteorDrawIcons)
                    foreach (var z in DtSavTowerNavigation(viewer, rule, m12s2MeteorTowers, "m12s2/meteor/tower")) yield return z;
                yield break;
            case "IdyllicDreamLindwurmsDarkII":
                foreach (var z in DtSavBaitNavigation(viewer, rule, m12s2DarkIIBaits, false)) yield return z;
                yield break;
            case "LindwurmsPortent":
                foreach (var z in DtSavBaitNavigation(viewer, rule, m12s2PortentBaits, false)) yield return z;
                yield break;
            case "IdyllicDreamManaBurstPlayer":
                for (var i = 0; i < m12s2ManaBurstPlayerPredicted.Count; ++i)
                    yield return new($"m12s2/mbplayer/{i}", rule.Component, m12s2ManaBurstPlayerPredicted[i].Activation, M12S2Circle20, m12s2ManaBurstPlayerPredicted[i].Origin, 0f);
                yield break;
            case "IdyllicDreamHeavySlamPlayer":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m12s2HeavySlamPlayerTowers, "m12s2/hsplayer")) yield return z;
                yield break;
        }
        if (M12S2SimpleShape(rule.Component) != null && m12s2Casts.TryGetValue(rule.Component, out var list))
            foreach (var c in list) yield return new($"m12s2/{rule.Component}/{c.Generation}", rule.Component, c.Activation, c.Shape!, c.Origin, c.Rotation);
    }

    private IEnumerable<(Vector3 From, Vector3 To)> M12S2Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "IdyllicDreamWindTower")
        {
            var from = viewer.Actor.Position;
            for (var i = 0; i < m12s2WindTowerKbs.Count; ++i)
            {
                var kb = m12s2WindTowerKbs[i];
                if (!SbExInCircle(from, kb.Origin, 3f)) continue;
                var to = Ex3AwayFromSource(from, kb.Origin, kb.Distance);
                if (to != from)
                {
                    yield return (from, to);
                    from = to;
                }
            }
        }
    }

    private IEnumerable<BozjaDamage> M12S2Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ArcadiaAflame" or "IdyllicDreamRaidwide" or "LindwurmsMeteor" or "ArcadianHell5x" or "ArcadianHell9x":
                if (m12s2Casts.TryGetValue(rule.Component, out var rws))
                    foreach (var c in rws) yield return new(M10SLivingAllMask(), DtSavCastFinish(c.Source), "Raidwide");
                yield break;
            case "MightyMagicTopTierSlamFirstBait":
                foreach (var d in EwExUniformStackSpreadDamage(m12s2Rep1FirstStacks, m12s2Rep1FirstSpreads)) yield return d;
                yield break;
            case "MightyMagicTopTierSlamSecondBait":
                foreach (var d in EwExUniformStackSpreadDamage(m12s2Rep1SecondStacks, m12s2Rep1SecondSpreads)) yield return d;
                yield break;
            case "DoubleSobatBuster":
                foreach (var d in EwExBaitDamage(m12s2DoubleSobatBaits, false, "Tankbuster")) yield return d;
                yield break;
            case "Replication2FirefallSplash":
                foreach (var d in EwExUniformStackSpreadDamage([], m12s2Rep2FirefallSpreads)) yield return d;
                yield break;
            case "Replication2ManaBurst":
                foreach (var d in EwExUniformStackSpreadDamage([], m12s2Rep2ManaBurstSpreads)) yield return d;
                yield break;
            case "Replication2HeavySlam":
                foreach (var d in EwExUniformStackSpreadDamage(m12s2Rep2HeavySlamStacks, [])) yield return d;
                yield break;
            case "Replication2ReenactmentTowers":
                foreach (var d in DtSavTowerDamage(M12S2BuildReenactTowers())) yield return d;
                yield break;
            case "Replication2TimelessSpite":
                foreach (var d in EwExUniformStackSpreadDamage(m12s2TimelessStacks, [])) yield return d;
                yield break;
            case "Netherworld":
                foreach (var d in EwExUniformStackSpreadDamage(m12s2NetherStacks, [])) yield return d;
                yield break;
            case "ArcadianArcanum":
                foreach (var d in EwExUniformStackSpreadDamage([], m12s2ArcanumSpreads)) yield return d;
                yield break;
            case "IdyllicDreamWurmStackSpread":
                foreach (var d in EwExUniformStackSpreadDamage(m12s2DreamWurmStacks, m12s2DreamWurmSpreads)) yield return d;
                yield break;
            case "IdyllicDreamElementalMeteor":
                if (m12s2MeteorDrawIcons)
                    foreach (var d in DtSavTowerDamage(m12s2MeteorTowers)) yield return d;
                yield break;
            case "IdyllicDreamHeavySlamPlayer":
                foreach (var d in DtSavTowerDamage(m12s2HeavySlamPlayerTowers)) yield return d;
                yield break;
        }
    }

    private List<DtSavTower> M12S2BuildReenactTowers()
    {
        var limit = Math.Min(4, m12s2Rep2ReenactTowers.Count);
        var ts = new List<DtSavTower>();
        for (var i = 0; i < limit; ++i)
        {
            var t = m12s2Rep2ReenactTowers[i];
            if (t.Position != null) ts.Add(new(t.Position.Value, 5f, 1, 4, 0, t.Activation));
        }
        return ts;
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M12S2ImportantPlayers(BozjaActor viewer, BozjaRule rule) => rule.Component switch
    {
        "MightyMagicTopTierSlamFirstBait" => DtSavUniformStackSpreadImportantPlayers(viewer, m12s2Rep1FirstStacks, m12s2Rep1FirstSpreads),
        "MightyMagicTopTierSlamSecondBait" => DtSavUniformStackSpreadImportantPlayers(viewer, m12s2Rep1SecondStacks, m12s2Rep1SecondSpreads),
        "DoubleSobatBuster" => EwExBaitImportantPlayers(m12s2DoubleSobatBaits),
        "EsotericFinisher" => EwExBaitImportantPlayers(m12s2EsotericBaits),
        "Replication2FirefallSplash" => DtSavUniformStackSpreadImportantPlayers(viewer, [], m12s2Rep2FirefallSpreads),
        "Replication2ScaldingWaves" => EwExBaitImportantPlayers(m12s2Rep2ScaldingBaits),
        "Replication2ManaBurst" => DtSavUniformStackSpreadImportantPlayers(viewer, [], m12s2Rep2ManaBurstSpreads),
        "Replication2HeavySlam" => DtSavUniformStackSpreadImportantPlayers(viewer, m12s2Rep2HeavySlamStacks, []),
        "Replication2HemorrhagicProjection" => EwExBaitImportantPlayers(m12s2Rep2HemorrhagicBaits),
        "Replication2ReenactmentScaldingWaves" => EwExBaitImportantPlayers(m12s2Rep2ReenactWaveBaits),
        "Replication2TimelessSpite" => DtSavUniformStackSpreadImportantPlayers(viewer, m12s2TimelessStacks, []),
        "Netherworld" => DtSavUniformStackSpreadImportantPlayers(viewer, m12s2NetherStacks, []),
        "ArcadianArcanum" => DtSavUniformStackSpreadImportantPlayers(viewer, [], m12s2ArcanumSpreads),
        "IdyllicDreamWurmStackSpread" => DtSavUniformStackSpreadImportantPlayers(viewer, m12s2DreamWurmStacks, m12s2DreamWurmSpreads),
        "IdyllicDreamLindwurmsDarkII" => EwExBaitImportantPlayers(m12s2DarkIIBaits),
        "LindwurmsPortent" => EwExBaitImportantPlayers(m12s2PortentBaits),
        _ => [],
    };
}
