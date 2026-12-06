using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    // Static shapes reused across M12SP1 components
    private static readonly CircleTemplate M12S1Circle2 = new(2f);
    private static readonly CircleTemplate M12S1Circle3 = new(3f);
    private static readonly CircleTemplate M12S1Circle4 = new(4f);
    private static readonly CircleTemplate M12S1Circle5 = new(5f);
    private static readonly CircleTemplate M12S1Circle6 = new(6f);
    private static readonly CircleTemplate M12S1Circle9 = new(9f);
    private static readonly CircleTemplate M12S1Circle10 = new(10f);
    private static readonly CircleTemplate M12S1Circle12 = new(12f);
    private static readonly CircleTemplate M12S1Circle13 = new(13f);
    private static readonly CircleTemplate M12S1Circle20 = new(20f);
    private static readonly CircleTemplate M12S1SafeSpot1 = new(1f);
    private static readonly CircleTemplate M12S1SafeSpot2 = new(2f);
    private static readonly DonutTemplate M12S1Donut20_30 = new(20f, 30f);
    private static readonly DonutTemplate M12S1SkinsplitterDonut = new(8.75f, 14.25f);
    private static readonly DonutTemplate M12S1ConstrictorDonut = new(8.75f, 14.25f);
    private static readonly FanTemplate M12S1Cone35_120 = new(35f, 120f * MathConstants.DegToRad);
    private static readonly FanTemplate M12S1Cone50_30 = new(50f, 30f * MathConstants.DegToRad);
    private static readonly FanTemplate M12S1Cone60_30 = new(60f, 30f * MathConstants.DegToRad);
    private static readonly RayRectangleTemplate M12S1Rect20x10 = RayRectangleTemplate.Symmetric(20f, 10f);
    private static readonly RayRectangleTemplate M12S1Rect15x10 = RayRectangleTemplate.Symmetric(15f, 10f);
    private static readonly RayRectangleTemplate M12S1Rect10x10 = RayRectangleTemplate.Symmetric(10f, 10f);
    private static readonly RayRectangleTemplate M12S1Rect10x60 = RayRectangleTemplate.Symmetric(10f, 60f);
    private static readonly RayRectangleTemplate M12S1Rect20x30 = RayRectangleTemplate.Symmetric(20f, 30f);

    // Phase progress
    internal int m12s1SlaughtershedCasts;

    // Generic SimpleAOEs, Raidwide, SpreadFromCastTargets & Knockback casts keyed by rule name
    private readonly Dictionary<string, List<BozjaCast>> m12s1Casts = [];
    private readonly Dictionary<string, List<(BozjaActor Source, DateTime Activation, float Distance)>> m12s1Kbs = [];

    // SpreadFromIcon & StackWithIcon state (FourthWallFusion1/2, VisceralBurst, DramaticLysis)
    private readonly List<EwExStackEntry> m12s1Fusion1Stacks = [];
    private readonly List<EwExStackEntry> m12s1Fusion2Stacks = [];
    private readonly List<EwExSpreadEntry> m12s1VisceralSpreads = [];
    private readonly List<EwExSpreadEntry> m12s1LysisSpreads = [];
    private readonly List<EwExSpreadEntry> m12s1MightySpreads = [];
    private readonly List<EwExSpreadEntry> m12s1EsotericSpreads = [];

    // Burst (EAnim)
    private readonly List<(Vector3 Position, DateTime Activation)> m12s1BurstAoes = [];

    // Constrictor
    private readonly List<(Vector3 Position, DateTime Activation)> m12s1ConstrictorAoes = [];
    private int m12s1ConstrictorRotCount;
    private bool m12s1ConstrictorAct2Active;

    // CruelCoil
    private bool m12s1CoilActive;
    private float m12s1CoilOpeningDir;
    private readonly DateTime[] m12s1BetaExpiry = new DateTime[8];
    private readonly bool[] m12s1HasUnbreakableBeta = new bool[8];

    // MortalSlayer
    private sealed record M12S1OrbInfo(BozjaActor Orb, bool IsPurple, bool IsLeft, int WaveIndex, DateTime SpawnTime, bool Baited);
    private readonly List<M12S1OrbInfo> m12s1AllOrbs = [];
    private readonly List<(Vector3 Position, DateTime Activation)> m12s1OrbAoes = [];
    private bool? m12s1PurpleSideIsLeft;
    private DateTime m12s1LastOrbSpawn;
    private int m12s1OrbWaveIndex;
    private int m12s1DpsGreenBaited;
    private int m12s1HealerGreenBaited;
    private int m12s1TankPurpleBaited;
    private DateTime m12s1MortalActivation;

    // Grotesquerie Act 1
    private readonly List<BozjaActor> m12s1Act1BurstTargets = [];
    private readonly List<EwExSpreadEntry> m12s1Act1BurstSpreads = [];
    private BozjaActor? m12s1Act1SharedTarget;
    private readonly List<EwExStackEntry> m12s1Act1SharedStacks = [];
    private readonly List<(BozjaActor Actor, ushort DirExtra)> m12s1Act1DirPending = [];
    private readonly List<EwExBait> m12s1Act1DirBaits = [];

    // Grotesquerie Act 2
    private readonly ulong[] m12s1Act2Vessels = new ulong[8];
    private int m12s1Act2NextSpawn;
    private readonly bool[] m12s1Act2Soaked = new bool[8];
    private readonly int[] m12s1Act2AlphaBeta = [-1, -1, -1, -1, -1, -1, -1, -1];
    private readonly int[] m12s1Act2Pos = new int[8];
    private readonly int[] m12s1Act2PlayerAssigned = [-1, -1, -1, -1, -1, -1, -1, -1];
    private readonly List<DtSavTower> m12s1Act2Towers = [];

    // Grotesquerie Act 3
    private enum M12S1Act3Pattern { Unknown, CardinalSafe, IntercardinalSafe }
    private enum M12S1Act3Phase { Normal, Disconnected, PartiallyConnected }
    private M12S1Act3Pattern m12s1Act3Pattern;
    private M12S1Act3Phase m12s1Act3Phase;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation)> m12s1Act3Aoes = [];
    private readonly ushort[] m12s1Act3Dir = new ushort[8];
    private readonly DateTime[] m12s1Act3MitoticExpire = new DateTime[8];

    // Grotesquerie Curtain Call
    private readonly bool[] m12s1CcHasBurst = new bool[8];
    private readonly bool[] m12s1CcHasRotting = new bool[8];
    private readonly bool[] m12s1CcHasBondsAlpha = new bool[8];
    private readonly bool[] m12s1CcHasUnbreakableAlpha = new bool[8];
    private DateTime m12s1CcChainActivation;
    private readonly List<EwExSpreadEntry> m12s1CcSpreads = [];

    // Slaughtershed SerpentineScourge / RaptorKnuckles
    private readonly List<(Vector3 Position, DateTime Activation)> m12s1SerpentineAoes = [];
    private string? m12s1SerpentineHint;
    private readonly List<(Vector3 Origin, float Distance, DateTime Activation)> m12s1RaptorKbs = [];
    private string? m12s1RaptorHint;
    private int m12s1RaptorCasts;

    private static readonly int[] M12S1DpsRoleOrder = [4, 5, 6, 7]; // M1, M2, R1, R2
    private static readonly int[] M12S1HealerRoleOrder = [2, 3]; // H1, H2
    private static readonly int[] M12S1TankRoleOrder = [0, 1]; // MT, OT
    private static readonly string[] M12S1RoleNames = ["MT", "OT", "H1", "H2", "M1", "M2", "R1", "R2"];

    private void ClearM12SP1()
    {
        m12s1SlaughtershedCasts = 0;
        m12s1Casts.Clear();
        m12s1Kbs.Clear();
        m12s1Fusion1Stacks.Clear();
        m12s1Fusion2Stacks.Clear();
        m12s1VisceralSpreads.Clear();
        m12s1LysisSpreads.Clear();
        m12s1MightySpreads.Clear();
        m12s1EsotericSpreads.Clear();
        m12s1BurstAoes.Clear();
        m12s1ConstrictorAoes.Clear();
        m12s1ConstrictorRotCount = 0;
        m12s1ConstrictorAct2Active = false;
        m12s1CoilActive = false;
        m12s1CoilOpeningDir = 0f;
        Array.Clear(m12s1BetaExpiry);
        Array.Clear(m12s1HasUnbreakableBeta);
        m12s1AllOrbs.Clear();
        m12s1OrbAoes.Clear();
        m12s1PurpleSideIsLeft = null;
        m12s1LastOrbSpawn = default;
        m12s1OrbWaveIndex = 0;
        m12s1DpsGreenBaited = 0;
        m12s1HealerGreenBaited = 0;
        m12s1TankPurpleBaited = 0;
        m12s1MortalActivation = default;
        m12s1Act1BurstTargets.Clear();
        m12s1Act1BurstSpreads.Clear();
        m12s1Act1SharedTarget = null;
        m12s1Act1SharedStacks.Clear();
        m12s1Act1DirPending.Clear();
        m12s1Act1DirBaits.Clear();
        Array.Clear(m12s1Act2Vessels);
        m12s1Act2NextSpawn = 0;
        Array.Clear(m12s1Act2Soaked);
        Array.Fill(m12s1Act2AlphaBeta, -1);
        Array.Clear(m12s1Act2Pos);
        Array.Fill(m12s1Act2PlayerAssigned, -1);
        m12s1Act2Towers.Clear();
        m12s1Act3Pattern = M12S1Act3Pattern.Unknown;
        m12s1Act3Phase = M12S1Act3Phase.Normal;
        m12s1Act3Aoes.Clear();
        Array.Clear(m12s1Act3Dir);
        Array.Clear(m12s1Act3MitoticExpire);
        Array.Clear(m12s1CcHasBurst);
        Array.Clear(m12s1CcHasRotting);
        Array.Clear(m12s1CcHasBondsAlpha);
        Array.Clear(m12s1CcHasUnbreakableAlpha);
        m12s1CcChainActivation = default;
        m12s1CcSpreads.Clear();
        m12s1SerpentineAoes.Clear();
        m12s1SerpentineHint = null;
        m12s1RaptorKbs.Clear();
        m12s1RaptorHint = null;
        m12s1RaptorCasts = 0;
    }

    private void ClearM12SP1Rule(string name)
    {
        m12s1Casts.Remove(name);
        m12s1Kbs.Remove(name);
        switch (name)
        {
            case "FourthWallFusion1": m12s1Fusion1Stacks.Clear(); break;
            case "FourthWallFusion2": m12s1Fusion2Stacks.Clear(); break;
            case "VisceralBurst": m12s1VisceralSpreads.Clear(); break;
            case "DramaticLysis": m12s1LysisSpreads.Clear(); break;
            case "Burst": m12s1BurstAoes.Clear(); break;
            case "Constrictor":
                m12s1ConstrictorAoes.Clear();
                m12s1ConstrictorRotCount = 0;
                m12s1ConstrictorAct2Active = false;
                break;
            case "CruelCoil":
                m12s1CoilActive = false;
                m12s1CoilOpeningDir = 0f;
                Array.Clear(m12s1BetaExpiry);
                Array.Clear(m12s1HasUnbreakableBeta);
                break;
            case "MortalSlayer":
                m12s1AllOrbs.Clear();
                m12s1OrbAoes.Clear();
                m12s1PurpleSideIsLeft = null;
                m12s1LastOrbSpawn = default;
                m12s1OrbWaveIndex = 0;
                m12s1DpsGreenBaited = 0;
                m12s1HealerGreenBaited = 0;
                m12s1TankPurpleBaited = 0;
                m12s1MortalActivation = default;
                break;
            case "BurstingGrotesquerieAct1":
                m12s1Act1BurstTargets.Clear();
                m12s1Act1BurstSpreads.Clear();
                break;
            case "SharedGrotesquerieAct1":
                m12s1Act1SharedTarget = null;
                m12s1Act1SharedStacks.Clear();
                break;
            case "DirectedGrotesquerieAct1":
                m12s1Act1DirPending.Clear();
                m12s1Act1DirBaits.Clear();
                break;
            case "GrotesquerieAct2":
                Array.Clear(m12s1Act2Vessels);
                m12s1Act2NextSpawn = 0;
                Array.Clear(m12s1Act2Soaked);
                Array.Fill(m12s1Act2AlphaBeta, -1);
                Array.Clear(m12s1Act2Pos);
                Array.Fill(m12s1Act2PlayerAssigned, -1);
                m12s1Act2Towers.Clear();
                break;
            case "GrotesquerieAct3":
                m12s1Act3Pattern = M12S1Act3Pattern.Unknown;
                m12s1Act3Phase = M12S1Act3Phase.Normal;
                m12s1Act3Aoes.Clear();
                Array.Clear(m12s1Act3Dir);
                Array.Clear(m12s1Act3MitoticExpire);
                break;
            case "GrotesquerieCurtainCall":
                Array.Clear(m12s1CcHasBurst);
                Array.Clear(m12s1CcHasRotting);
                Array.Clear(m12s1CcHasBondsAlpha);
                Array.Clear(m12s1CcHasUnbreakableAlpha);
                m12s1CcChainActivation = default;
                m12s1CcSpreads.Clear();
                break;
            case "SerpentineScourge":
                m12s1SerpentineAoes.Clear();
                m12s1SerpentineHint = null;
                break;
            case "RaptorKnuckles":
                m12s1RaptorKbs.Clear();
                m12s1RaptorHint = null;
                m12s1RaptorCasts = 0;
                break;
            case "MightyMagic1":
                m12s1MightySpreads.Clear();
                break;
            case "EsotericFinisher":
                m12s1EsotericSpreads.Clear();
                break;
        }
    }

    private void ReplayM12SP1Rule(BozjaRule rule)
    {
        if (rule.Component == "MortalSlayer")
        {
            foreach (var actor in Actors.Values)
                if (!actor.Destroyed && actor.Actor.Oid is 0x4B00u or 0x4B01u)
                    M12SP1ActorCreated(actor);
        }
    }

    private void M12SP1ResetArena()
    {
        Center = DawntrailSavageCatalog.Center;
        Arena = DawntrailSavageCatalog.M12SP1DefaultArena;
        dtSavSampleRadius = 20f;
    }

    private void M12SP1UpdateCoilArena(int openingIndex = 0)
    {
        m12s1CoilOpeningDir = (openingIndex == 0 ? 0f : (openingIndex - 0x02) * -45f) * MathConstants.DegToRad;
        var (shape, center, radius, _) = LindwurmNormalArena.BuildCruelCoil(DawntrailSavageCatalog.Center, openingIndex);
        Arena = shape;
        Center = center;
        dtSavSampleRadius = radius;
    }

    private void M12SP1UpdateAct3Arena()
    {
        List<(Vector3 Center, float HalfWidth, float HalfHeight)> rects = [];
        if (m12s1Act3Phase == M12S1Act3Phase.Disconnected)
        {
            if (m12s1Act3Pattern == M12S1Act3Pattern.CardinalSafe)
            {
                rects.Add((new(100f, 0f, 90f), 5f, 5f));
                rects.Add((new(100f, 0f, 110f), 5f, 5f));
                rects.Add((new(85f, 0f, 100f), 5f, 5f));
                rects.Add((new(115f, 0f, 100f), 5f, 5f));
            }
            else if (m12s1Act3Pattern == M12S1Act3Pattern.IntercardinalSafe)
            {
                rects.Add((new(85f, 0f, 90f), 5f, 5f));
                rects.Add((new(115f, 0f, 90f), 5f, 5f));
                rects.Add((new(85f, 0f, 110f), 5f, 5f));
                rects.Add((new(115f, 0f, 110f), 5f, 5f));
            }
        }
        else if (m12s1Act3Phase == M12S1Act3Phase.PartiallyConnected)
        {
            if (m12s1Act3Pattern == M12S1Act3Pattern.CardinalSafe)
            {
                rects.Add((new(100f, 0f, 100f), 10f, 5f));
                rects.Add((new(100f, 0f, 90f), 10f, 5f));
                rects.Add((new(100f, 0f, 110f), 10f, 5f));
                rects.Add((new(85f, 0f, 100f), 5f, 5f));
                rects.Add((new(115f, 0f, 100f), 5f, 5f));
            }
            else if (m12s1Act3Pattern == M12S1Act3Pattern.IntercardinalSafe)
            {
                rects.Add((new(92.5f, 0f, 100f), 2.5f, 15f));
                rects.Add((new(107.5f, 0f, 100f), 2.5f, 15f));
                rects.Add((new(100f, 0f, 100f), 5f, 5f));
                rects.Add((new(85f, 0f, 90f), 5f, 5f));
                rects.Add((new(115f, 0f, 90f), 5f, 5f));
                rects.Add((new(85f, 0f, 110f), 5f, 5f));
                rects.Add((new(115f, 0f, 110f), 5f, 5f));
            }
        }
        if (rects.Count == 0) return;
        var (shape, center, radius, _) = LindwurmNormalArena.BuildRects(rects);
        Arena = shape;
        Center = center;
        dtSavSampleRadius = radius;
    }

    private void M12SP1QueueAct3Aoes()
    {
        if (m12s1Act3Phase != M12S1Act3Phase.Normal) return;
        m12s1Act3Aoes.Clear();
        var activation = Now.AddSeconds(10d);
        if (m12s1Act3Pattern == M12S1Act3Pattern.CardinalSafe)
        {
            m12s1Act3Aoes.Add((M12S1Rect20x10, new(100f, 0f, 95f), activation));
            m12s1Act3Aoes.Add((M12S1Rect20x10, new(85f, 0f, 85f), activation));
            m12s1Act3Aoes.Add((M12S1Rect20x10, new(115f, 0f, 85f), activation));
            m12s1Act3Aoes.Add((M12S1Rect20x10, new(85f, 0f, 105f), activation));
            m12s1Act3Aoes.Add((M12S1Rect20x10, new(115f, 0f, 105f), activation));
        }
        else if (m12s1Act3Pattern == M12S1Act3Pattern.IntercardinalSafe)
        {
            m12s1Act3Aoes.Add((M12S1Rect20x10, new(100f, 0f, 85f), activation));
            m12s1Act3Aoes.Add((M12S1Rect20x10, new(100f, 0f, 95f), activation));
            m12s1Act3Aoes.Add((M12S1Rect20x10, new(100f, 0f, 105f), activation));
            m12s1Act3Aoes.Add((M12S1Rect10x10, new(85f, 0f, 95f), activation));
            m12s1Act3Aoes.Add((M12S1Rect10x10, new(115f, 0f, 95f), activation));
        }
    }

    private static bool M12S1IsVesselVisible(BozjaActor vessel)
    {
        var flags = (uint)(vessel.Actor.RenderFlags ?? 0);
        return (flags & 0x800u) == 0 && (flags & 0x4000u) == 0;
    }

    private static int M12S1DetermineTowerIndex(bool isAlpha, int pos)
    {
        var baseOffset = isAlpha ? 0 : 4;
        return pos switch
        {
            1 => baseOffset + 2,
            2 => baseOffset + 3,
            3 => baseOffset + 0,
            4 => baseOffset + 1,
            _ => -1,
        };
    }

    private static int M12S1RequiredPos(int towerInSet) => towerInSet switch
    {
        0 => 3,
        1 => 4,
        2 => 1,
        3 => 2,
        _ => 0,
    };

    private void M12S1RebuildAct2Towers()
    {
        m12s1Act2Towers.Clear();
        for (var spawnIndex = 0; spawnIndex < m12s1Act2NextSpawn; ++spawnIndex)
        {
            if (m12s1Act2Soaked[spawnIndex]) continue;
            var vesselId = m12s1Act2Vessels[spawnIndex];
            if (vesselId == 0) continue;
            if (Actors.GetValueOrDefault(vesselId) is not { Destroyed: false, Actor.Oid: 0x4AFFu } vessel
                || !M12S1IsVesselVisible(vessel))
                continue;
            var isAlphaTower = spawnIndex < 4;
            var requiredPos = M12S1RequiredPos(spawnIndex % 4);
            ulong forbidden = 0;
            for (var slot = 0; slot < 8; ++slot)
            {
                var playerIsAlpha = m12s1Act2AlphaBeta[slot] == 1;
                var shouldSoak = isAlphaTower == playerIsAlpha && m12s1Act2Pos[slot] == requiredPos
                    && m12s1Act2PlayerAssigned[slot] == spawnIndex;
                if (!shouldSoak) forbidden |= 1UL << slot;
            }
            m12s1Act2Towers.Add(new(vessel.Actor.Position, 3f, 1, 1, forbidden, default, vesselId));
        }
    }

    private void UpdateM12SP1()
    {
        // Constrictor: BloodVessel tracking
        if (DtSavHas("Constrictor"))
        {
            var hasVessels = Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x4AFFu);
            if (hasVessels && !m12s1ConstrictorAct2Active) m12s1ConstrictorRotCount = 0;
            m12s1ConstrictorAct2Active = hasVessels;
            if (!hasVessels && m12s1ConstrictorAoes.Count > 0) m12s1ConstrictorAoes.Clear();
        }

        // MortalSlayer: orb proximity update
        if (DtSavHas("MortalSlayer"))
        {
            m12s1OrbAoes.Clear();
            if (m12s1MortalActivation != default)
            {
                var activeOrbs = new List<BozjaActor>();
                for (var i = 0; i < m12s1AllOrbs.Count; ++i)
                {
                    var o = m12s1AllOrbs[i];
                    if (!o.Orb.Destroyed && !o.Baited) activeOrbs.Add(o.Orb);
                }
                if (activeOrbs.Count == 0 && m12s1AllOrbs.Count > 0)
                {
                    m12s1MortalActivation = default;
                }
                else
                {
                    var party = SbExLivingParty().Select(p => p.Actor).ToArray();
                    foreach (var orb in activeOrbs)
                    {
                        var closest = M12SClosest(party, orb.Actor.Position);
                        if (closest != null)
                            m12s1OrbAoes.Add((closest.Actor.Position, m12s1MortalActivation));
                    }
                }
            }
        }

        // GrotesquerieAct1: delayed threshold checks
        if (DtSavHas("BurstingGrotesquerieAct1"))
        {
            foreach (var actor in m12s1Act1BurstTargets)
            {
                var st = actor.Statuses.OfType<ReplayStatus>().FirstOrDefault(s => s.Id == 4761u);
                if (st == null) continue;
                var rem = (st.ExpiresAt - Now).TotalSeconds;
                if (rem <= 6d && rem > 0d && !m12s1Act1BurstSpreads.Any(x => ReferenceEquals(x.Target, actor)))
                    m12s1Act1BurstSpreads.Add(new(actor, 6f, st.ExpiresAt));
            }
        }
        if (DtSavHas("SharedGrotesquerieAct1") && m12s1Act1SharedTarget != null)
        {
            var st = m12s1Act1SharedTarget.Statuses.OfType<ReplayStatus>().FirstOrDefault(s => s.Id == 4762u);
            if (st != null)
            {
                var rem = (st.ExpiresAt - Now).TotalSeconds;
                if (rem <= 6d && rem > 0d && !m12s1Act1SharedStacks.Any(x => ReferenceEquals(x.Target, m12s1Act1SharedTarget)))
                    m12s1Act1SharedStacks.Add(new(m12s1Act1SharedTarget, 6f, st.ExpiresAt, 4, 4, 0));
            }
        }
        if (DtSavHas("DirectedGrotesquerieAct1"))
        {
            for (var i = 0; i < m12s1Act1DirPending.Count; ++i)
            {
                var (actor, dirExtra) = m12s1Act1DirPending[i];
                var st = actor.Statuses.OfType<ReplayStatus>().FirstOrDefault(s => s.Id == 4976u);
                if (st == null) continue;
                var rem = (st.ExpiresAt - Now).TotalSeconds;
                if (rem <= 6d && rem > 0d && !m12s1Act1DirBaits.Any(b => ReferenceEquals(b.Target, actor)))
                {
                    var offsetRad = (dirExtra - 0x40C) * -90f * MathConstants.DegToRad;
                    m12s1Act1DirBaits.Add(new(actor, actor, M12S1Cone60_30, st.ExpiresAt, CustomRotation: actor.Actor.Rotation + offsetRad));
                }
            }
            for (var i = 0; i < m12s1Act1DirBaits.Count; ++i)
            {
                var b = m12s1Act1DirBaits[i];
                var p = m12s1Act1DirPending.FirstOrDefault(x => ReferenceEquals(x.Actor, b.Target));
                if (p.Actor != null)
                {
                    var offsetRad = (p.DirExtra - 0x40C) * -90f * MathConstants.DegToRad;
                    m12s1Act1DirBaits[i] = b with { CustomRotation = b.Target.Actor.Rotation + offsetRad };
                }
            }
        }

        // GrotesquerieAct2: BloodVessel tracking & rebuild towers
        if (DtSavHas("GrotesquerieAct2"))
        {
            var vessels = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x4AFFu).ToArray();
            if (vessels.Length == 0)
            {
                Array.Clear(m12s1Act2Vessels);
                m12s1Act2NextSpawn = 0;
                Array.Clear(m12s1Act2Soaked);
                Array.Fill(m12s1Act2PlayerAssigned, -1);
                m12s1Act2Towers.Clear();
            }
            else
            {
                foreach (var v in vessels)
                {
                    if (!M12S1IsVesselVisible(v)) continue;
                    var tracked = false;
                    for (var i = 0; i < 8; ++i)
                        if (m12s1Act2Vessels[i] == v.Actor.Id) { tracked = true; break; }
                    if (!tracked && m12s1Act2NextSpawn < 8)
                        m12s1Act2Vessels[m12s1Act2NextSpawn++] = v.Actor.Id;
                }
                M12S1RebuildAct2Towers();
            }
        }
    }

    private void M12SP1ActorCreated(BozjaActor actor)
    {
        if (!DtSavHas("MortalSlayer") || actor.Actor.Oid is not (0x4B00u or 0x4B01u)) return;
        var bossPos = Primary?.Actor.Position ?? Center;
        var isLeft = actor.Actor.Position.X < bossPos.X;
        var isPurple = actor.Actor.Oid == 0x4B00u;
        if (isPurple && m12s1PurpleSideIsLeft == null)
            m12s1PurpleSideIsLeft = isLeft;
        if (m12s1LastOrbSpawn != default && (Now - m12s1LastOrbSpawn).TotalMilliseconds > 200d)
            ++m12s1OrbWaveIndex;
        m12s1LastOrbSpawn = Now;
        m12s1AllOrbs.Add(new(actor, isPurple, isLeft, m12s1OrbWaveIndex, Now, false));
    }

    private void M12SP1EAnim(ulong source, uint state)
    {
        if (DtSavHas("Burst") && Actors.GetValueOrDefault(source) is { Actor.Oid: 0x1EBF29u } a
            && state is 0x100020u or 0x10002u)
        {
            m12s1BurstAoes.Add((SbExQuantized(a.Actor.Position), Now.AddSeconds(2.2d)));
        }
    }

    private void M12SP1MapEffect(byte index, uint state)
    {
        if (DtSavHas("Constrictor") && index is >= 0x02 and <= 0x09 && state == 0x00010001u && m12s1ConstrictorAct2Active)
        {
            ++m12s1ConstrictorRotCount;
            if (m12s1ConstrictorRotCount >= 6 && m12s1ConstrictorAoes.Count == 0)
                m12s1ConstrictorAoes.Add((Center, Now.AddSeconds(3d)));
        }

        if (DtSavHas("CruelCoil"))
        {
            if (index == 0x0A)
            {
                if (state == 0x00010001u) m12s1CoilActive = false;
                else if (state == 0x00040004u) m12s1CoilActive = true;
            }
            if (index is >= 0x02 and <= 0x09 && state == 0x00010001u)
            {
                m12s1CoilActive = true;
                M12SP1UpdateCoilArena(index);
            }
        }

        if (DtSavHas("GrotesquerieAct3") && index == 0)
        {
            switch (state)
            {
                case 0x02000100u:
                case 0x00020001u:
                    if (m12s1Act3Pattern != M12S1Act3Pattern.Unknown)
                    {
                        m12s1Act3Phase = M12S1Act3Phase.Disconnected;
                        M12SP1UpdateAct3Arena();
                    }
                    break;
                case 0x08000400u:
                case 0x00200010u:
                    if (m12s1Act3Pattern != M12S1Act3Pattern.Unknown)
                    {
                        m12s1Act3Phase = M12S1Act3Phase.PartiallyConnected;
                        M12SP1UpdateAct3Arena();
                    }
                    break;
                case 0x00080004u:
                case 0x10000004u:
                    M12SP1ResetArena();
                    m12s1Act3Pattern = M12S1Act3Pattern.Unknown;
                    m12s1Act3Phase = M12S1Act3Phase.Normal;
                    m12s1Act3Aoes.Clear();
                    break;
            }
        }
    }

    private void M12SP1Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        var slot = ViewerSlot(actor);
        var inSlot8 = slot is >= 0 and < 8;

        if (onlyRule == null || onlyRule.Component == "CruelCoil")
        {
            if (DtSavHas("CruelCoil") && inSlot8)
            {
                if (status.Id == 4754u) m12s1BetaExpiry[slot] = gain ? status.ExpiresAt : default;
                else if (status.Id == 4755u) m12s1HasUnbreakableBeta[slot] = gain;
            }
        }

        if (onlyRule == null || onlyRule.Component == "BurstingGrotesquerieAct1")
        {
            if (DtSavHas("BurstingGrotesquerieAct1") && status.Id == 4761u)
            {
                if (gain) m12s1Act1BurstTargets.Add(actor);
                else
                {
                    m12s1Act1BurstTargets.Remove(actor);
                    m12s1Act1BurstSpreads.RemoveAll(s => ReferenceEquals(s.Target, actor));
                }
            }
        }

        if (onlyRule == null || onlyRule.Component == "SharedGrotesquerieAct1")
        {
            if (DtSavHas("SharedGrotesquerieAct1") && status.Id == 4762u)
            {
                if (gain) m12s1Act1SharedTarget = actor;
                else if (ReferenceEquals(m12s1Act1SharedTarget, actor))
                {
                    m12s1Act1SharedTarget = null;
                    m12s1Act1SharedStacks.Clear();
                }
            }
        }

        if (onlyRule == null || onlyRule.Component == "DirectedGrotesquerieAct1")
        {
            if (DtSavHas("DirectedGrotesquerieAct1") && status.Id == 3558u)
            {
                if (gain)
                {
                    if (status.Param is >= 0x40C and <= 0x40F)
                        m12s1Act1DirPending.Add((actor, status.Param));
                }
                else
                {
                    m12s1Act1DirPending.RemoveAll(p => ReferenceEquals(p.Actor, actor));
                    m12s1Act1DirBaits.RemoveAll(b => ReferenceEquals(b.Target, actor));
                }
            }
        }

        if (onlyRule == null || onlyRule.Component == "GrotesquerieAct2")
        {
            if (DtSavHas("GrotesquerieAct2") && inSlot8)
            {
                if (gain)
                {
                    if (status.Id == 4752u) m12s1Act2AlphaBeta[slot] = 1;
                    else if (status.Id == 4754u) m12s1Act2AlphaBeta[slot] = 0;
                    if (status.Id == 3004u) m12s1Act2Pos[slot] = 1;
                    else if (status.Id == 3005u) m12s1Act2Pos[slot] = 2;
                    else if (status.Id == 3006u) m12s1Act2Pos[slot] = 3;
                    else if (status.Id == 3451u) m12s1Act2Pos[slot] = 4;

                    if (m12s1Act2AlphaBeta[slot] >= 0 && m12s1Act2Pos[slot] > 0)
                        m12s1Act2PlayerAssigned[slot] = M12S1DetermineTowerIndex(m12s1Act2AlphaBeta[slot] == 1, m12s1Act2Pos[slot]);

                    if (status.Id == 3935u)
                        m12s1Act2PlayerAssigned[slot] = -1;
                }
                else
                {
                    if (status.Id is 4752u or 4754u) m12s1Act2AlphaBeta[slot] = -1;
                    if (status.Id is 3004u or 3005u or 3006u or 3451u) m12s1Act2Pos[slot] = 0;
                }
            }
        }

        if (onlyRule == null || onlyRule.Component == "GrotesquerieAct3")
        {
            if (DtSavHas("GrotesquerieAct3") && inSlot8)
            {
                if (status.Id == 3558u)
                {
                    if (gain && status.Param is >= 1078 and <= 1081) m12s1Act3Dir[slot] = status.Param;
                    else if (!gain) m12s1Act3Dir[slot] = 0;
                }
                else if (status.Id == 4764u)
                {
                    m12s1Act3MitoticExpire[slot] = gain ? status.ExpiresAt : default;
                }
            }
        }

        if (onlyRule == null || onlyRule.Component == "GrotesquerieCurtainCall")
        {
            if (DtSavHas("GrotesquerieCurtainCall") && inSlot8)
            {
                if (status.Id == 4761u)
                {
                    m12s1CcHasBurst[slot] = gain;
                    if (gain) m12s1CcSpreads.Add(new(actor, 6f, status.ExpiresAt));
                    else m12s1CcSpreads.RemoveAll(s => ReferenceEquals(s.Target, actor));
                }
                else if (status.Id == 4763u)
                {
                    m12s1CcHasRotting[slot] = gain;
                }
                else if (status.Id == 4752u)
                {
                    m12s1CcHasBondsAlpha[slot] = gain;
                    if (gain)
                    {
                        if (m12s1CcChainActivation == default)
                            m12s1CcChainActivation = status.ExpiresAt;
                    }
                    else if (!m12s1CcHasBondsAlpha.Any(x => x))
                    {
                        m12s1CcChainActivation = default;
                    }
                }
                else if (status.Id == 4753u)
                {
                    m12s1CcHasUnbreakableAlpha[slot] = gain;
                }
            }
        }
    }

    private void M12SP1Icon(BozjaActor actor, uint icon)
    {
        if (DtSavHas("FourthWallFusion1") && icon == 317u)
            m12s1Fusion1Stacks.Add(new(actor, 6f, Now.AddSeconds(5d), 4, 4, 0));
        else if (DtSavHas("FourthWallFusion2") && icon == 161u)
            m12s1Fusion2Stacks.Add(new(actor, 6f, Now.AddSeconds(5d), 6, 6, 0));
        else if (DtSavHas("VisceralBurst") && icon == 344u)
            m12s1VisceralSpreads.Add(new(actor, 6f, Now.AddSeconds(5d)));
        else if (DtSavHas("DramaticLysis") && icon == 375u)
            m12s1LysisSpreads.Add(new(actor, 6f, Now.AddSeconds(5d)));
    }

    private static GeometryTemplate? M12S1SimpleShape(string comp) => comp switch
    {
        "RavenousReach1" => M12S1Cone35_120,
        "PhagocyteSpotlight0" or "PhagocyteSpotlight1" or "TopTierSlam1" or "FirefallSplash1"
            or "HeavySlam0" or "HeavySlam2" => M12S1Circle5,
        "GrandEntrance0" or "GrandEntrance1" or "GrandEntrance2" or "GrandEntrance3" => M12S1Circle2,
        "BringDownTheHouse0" => M12S1Rect20x10,
        "BringDownTheHouse1" => M12S1Rect15x10,
        "BringDownTheHouse2" => M12S1Rect10x10,
        "DramaticLysis0" or "DramaticLysis4" or "FourthWallFusion0" => M12S1Circle6,
        "DramaticLysis1" => M12S1Circle9,
        "DramaticLysis2" => M12S1Circle4,
        "SplitScourge1" => M12S1Rect10x60,
        "RoilingMass0" or "RoilingMass1" or "Metamitosis1" => M12S1Circle3,
        "WingedScourge2" => M12S1Cone50_30,
        "ManaBurst1" => M12S1Circle20,
        "unk_46395" => M12S1Donut20_30,
        "SerpentineScourge2" => M12S1Rect20x30,
        _ => null,
    };

    private bool StartM12SP1(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "MortalSlayer" when aid == 46229u:
                m12s1AllOrbs.Clear();
                m12s1OrbAoes.Clear();
                m12s1PurpleSideIsLeft = null;
                m12s1LastOrbSpawn = default;
                m12s1OrbWaveIndex = 0;
                m12s1DpsGreenBaited = 0;
                m12s1HealerGreenBaited = 0;
                m12s1TankPurpleBaited = 0;
                m12s1MortalActivation = DtSavCastFinish(actor);
                return true;
            case "Constrictor" when aid == 46274u:
                m12s1ConstrictorAoes.Clear();
                m12s1ConstrictorAoes.Add((actor.Actor.Position, DtSavCastFinish(actor)));
                return true;
            case "GrotesquerieAct3":
                if (m12s1Act3Pattern == M12S1Act3Pattern.Unknown)
                {
                    if (aid == 46241u) { m12s1Act3Pattern = M12S1Act3Pattern.CardinalSafe; M12SP1QueueAct3Aoes(); }
                    else if (aid == 46242u) { m12s1Act3Pattern = M12S1Act3Pattern.IntercardinalSafe; M12SP1QueueAct3Aoes(); }
                }
                if (aid == 48649u && m12s1Act3Pattern != M12S1Act3Pattern.Unknown) M12SP1QueueAct3Aoes();
                if (aid is 46244u or 46245u or 46246u) m12s1Act3Aoes.Clear();
                return true;
            case "MightyMagic1" when aid == 46304u:
            case "EsotericFinisher" when aid == 46374u:
                {
                    var rad = rule.Component == "MightyMagic1" ? 5f : 10f;
                    var spreads = rule.Component == "MightyMagic1" ? m12s1MightySpreads : m12s1EsotericSpreads;
                    var t = Actors.GetValueOrDefault(spell.TargetId);
                    if (t != null) spreads.Add(new(t, rad, DtSavCastFinish(actor)));
                    return true;
                }
            case "RaptorKnuckles2" when aid == 47559u:
                {
                    var list = m12s1Kbs.TryGetValue(rule.Component, out var ex) ? ex : m12s1Kbs[rule.Component] = [];
                    list.Add((actor, DtSavCastFinish(actor), 30f));
                    return true;
                }
            case "Slaughtershed" or "Slaughtershed0" or "unk_46194" or "TheFixer" or "UnmitigatedExplosion"
                or "Splattershed2" or "RefreshingOverkill2" or "RefreshingOverkill1" or "unk_48028"
                or "ArcadiaAflame" or "UnmitigatedImpact":
                {
                    var list = m12s1Casts.TryGetValue(rule.Component, out var ex) ? ex : m12s1Casts[rule.Component] = [];
                    list.Add(new(++serial, rule, actor, actor.Actor.Position, 0f, DtSavCastFinish(actor)));
                    return true;
                }
        }
        if (M12S1SimpleShape(rule.Component) is { } shape && rule.Actions.Contains(aid))
        {
            var list = m12s1Casts.TryGetValue(rule.Component, out var ex) ? ex : m12s1Casts[rule.Component] = [];
            list.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor))
            {
                ShapeOverride = shape,
            });
            return true;
        }
        return true;
    }

    private bool FinishM12SP1(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (rule.Component is "RaptorKnuckles2" && m12s1Kbs.TryGetValue(rule.Component, out var kbs))
        {
            kbs.RemoveAll(k => ReferenceEquals(k.Source, actor));
            return true;
        }
        if (rule.Component is "MightyMagic1" or "EsotericFinisher")
        {
            var spreads = rule.Component == "MightyMagic1" ? m12s1MightySpreads : m12s1EsotericSpreads;
            var tid = spell.TargetId;
            spreads.RemoveAll(s => s.Target.Actor.Id == tid);
            return true;
        }
        if (m12s1Casts.TryGetValue(rule.Component, out var casts))
            casts.RemoveAll(c => ReferenceEquals(c.Source, actor));
        return true;
    }

    private void M12SP1Effect(BozjaActor caster, uint action, ulong target)
    {
        if (DtSavHas("Slaughtershed") && action == 46278u)
            ++m12s1SlaughtershedCasts;

        if (DtSavHas("FourthWallFusion1") && action == 46293u) m12s1Fusion1Stacks.Clear();
        if (DtSavHas("FourthWallFusion2") && action == 47545u) m12s1Fusion2Stacks.Clear();
        if (DtSavHas("VisceralBurst") && action == 46294u) m12s1VisceralSpreads.Clear();
        if (DtSavHas("DramaticLysis") && action == 46292u) m12s1LysisSpreads.Clear();
        if (DtSavHas("Burst") && action == 46239u) m12s1BurstAoes.Clear();
        if (DtSavHas("Constrictor") && action == 46274u) m12s1ConstrictorAoes.Clear();

        if (DtSavHas("CruelCoil"))
        {
            if (action == 46268u) { m12s1CoilActive = false; M12SP1UpdateCoilArena(0); }
            else if (action == 46274u) { m12s1CoilActive = false; M12SP1ResetArena(); }
        }

        if (DtSavHas("MortalSlayer") && action is 46230u or 46232u)
        {
            for (var i = 0; i < m12s1AllOrbs.Count; ++i)
            {
                var orb = m12s1AllOrbs[i];
                if (orb.Orb.Actor.Id == caster.Actor.Id && !orb.Baited)
                {
                    m12s1AllOrbs[i] = orb with { Baited = true };
                    if (orb.IsPurple) ++m12s1TankPurpleBaited;
                    else if (m12s1PurpleSideIsLeft != null && orb.IsLeft == m12s1PurpleSideIsLeft.Value) ++m12s1HealerGreenBaited;
                    else ++m12s1DpsGreenBaited;
                    break;
                }
            }
        }

        if (DtSavHas("BurstingGrotesquerieAct1") && action == 46250u)
        {
            m12s1Act1BurstSpreads.RemoveAll(s => s.Target.Actor.Id == target);
            m12s1Act1BurstTargets.RemoveAll(t => t.Actor.Id == target);
        }
        if (DtSavHas("SharedGrotesquerieAct1") && action == 46254u)
        {
            m12s1Act1SharedStacks.Clear();
            m12s1Act1SharedTarget = null;
        }
        if (DtSavHas("DirectedGrotesquerieAct1") && action is 46255u or 46315u or 47394u)
        {
            m12s1Act1DirBaits.Clear();
            m12s1Act1DirPending.Clear();
        }
        if (DtSavHas("GrotesquerieAct2") && action is 46259u or 46263u)
        {
            var castPos = caster.Actor.Position;
            foreach (var v in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x4AFFu))
            {
                if (SbExInCircle(v.Actor.Position, castPos, 1f))
                {
                    for (var i = 0; i < 8; ++i)
                        if (m12s1Act2Vessels[i] == v.Actor.Id) { m12s1Act2Soaked[i] = true; break; }
                    break;
                }
            }
            M12S1RebuildAct2Towers();
        }

        if (DtSavHas("SerpentineScourge"))
        {
            if (action is 46283u or 46285u)
            {
                var west = new Vector3(90f, 0f, 85f);
                var east = new Vector3(110f, 0f, 85f);
                var we = action == 46283u;
                m12s1SerpentineHint = we ? "Next: Cleave West -> East" : "Next: Cleave East -> West";
                m12s1SerpentineAoes.Add((we ? west : east, Now.AddSeconds(15d)));
                m12s1SerpentineAoes.Add((we ? east : west, Now.AddSeconds(17d)));
            }
            else if (action == 47548u)
            {
                if (m12s1SerpentineAoes.Count > 0) m12s1SerpentineAoes.RemoveAt(0);
                m12s1SerpentineHint = null;
            }
        }
        if (DtSavHas("RaptorKnuckles"))
        {
            if (action is 46284u or 46286u)
            {
                var west = new Vector3(82f, 0f, 89f);
                var east = new Vector3(118f, 0f, 89f);
                var we = action == 46284u;
                m12s1RaptorHint = we ? "Next: Knockback West -> East" : "Next: Knockback East -> West";
                m12s1RaptorKbs.Add((we ? west : east, 30f, Now.AddSeconds(15d)));
                m12s1RaptorKbs.Add((we ? east : west, 30f, Now.AddSeconds(17d)));
            }
            else if (action == 47559u)
            {
                if (m12s1RaptorKbs.Count > 0) m12s1RaptorKbs.RemoveAt(0);
                ++m12s1RaptorCasts;
                m12s1RaptorHint = null;
            }
        }
    }

    private (int BestIdx, float BestTime) M12S1NextPreview<T>(IReadOnlyList<T> items, Func<T, DateTime> getAct)
    {
        var bestIdx = -1;
        var bestTime = double.MaxValue;
        for (var i = 0; i < items.Count; ++i)
        {
            var dt = (getAct(items[i]) - Now).TotalSeconds;
            if (dt > 8d) continue;
            if (dt < bestTime) { bestTime = dt; bestIdx = i; }
        }
        return (bestIdx, (float)bestTime);
    }

    private IEnumerable<BozjaAoe> M12SP1Visible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Burst":
                for (var i = 0; i < m12s1BurstAoes.Count; ++i)
                    yield return new(EwExMakeCast(rule, Primary!, M12S1Circle12, m12s1BurstAoes[i].Position, 0f, m12s1BurstAoes[i].Activation), false);
                yield break;
            case "Constrictor":
                for (var i = 0; i < m12s1ConstrictorAoes.Count; ++i)
                    yield return new(EwExMakeCast(rule, Primary!, M12S1Circle13, m12s1ConstrictorAoes[i].Position, 0f, m12s1ConstrictorAoes[i].Activation), false);
                yield break;
            case "MortalSlayer":
                for (var i = 0; i < m12s1OrbAoes.Count; ++i)
                    yield return new(EwExMakeCast(rule, Primary!, M12S1Circle6, m12s1OrbAoes[i].Position, 0f, m12s1OrbAoes[i].Activation), false);
                yield break;
            case "GrotesquerieAct3":
                for (var i = 0; i < m12s1Act3Aoes.Count; ++i)
                    yield return new(EwExMakeCast(rule, Primary!, m12s1Act3Aoes[i].Shape, m12s1Act3Aoes[i].Origin, 0f, m12s1Act3Aoes[i].Activation), false);
                yield break;
            case "GrotesquerieAct2":
                {
                    var vSlot = ViewerSlot(viewer);
                    var assignedId = vSlot is >= 0 and < 8 && m12s1Act2PlayerAssigned[vSlot] is >= 0 and < 8
                        ? m12s1Act2Vessels[m12s1Act2PlayerAssigned[vSlot]]
                        : 0;
                    for (var i = 0; i < m12s1Act2Towers.Count; ++i)
                    {
                        var t = m12s1Act2Towers[i];
                        if (assignedId != 0 && t.ActorId == assignedId) continue;
                        yield return new(SbExMakeCast(rule, Primary!, M12S1Circle3, t.Position, 0f, t.Activation), false);
                    }
                    yield break;
                }
            case "SerpentineScourge":
                {
                    var (idx, _) = M12S1NextPreview(m12s1SerpentineAoes, x => x.Activation);
                    if (idx >= 0)
                        yield return new(EwExMakeCast(rule, Primary!, M12S1Rect20x30, m12s1SerpentineAoes[idx].Position, 0f, m12s1SerpentineAoes[idx].Activation), false);
                    yield break;
                }
            case "DirectedGrotesquerieAct1":
                foreach (var a in EwExBaitVisible(viewer, rule, m12s1Act1DirBaits, true)) yield return a;
                yield break;
        }
        if (M12S1SimpleShape(rule.Component) != null && m12s1Casts.TryGetValue(rule.Component, out var list))
            foreach (var c in list)
                yield return new(c, false);
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M12SP1ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "FourthWallFusion1":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m12s1Fusion1Stacks, [])) yield return o;
                yield break;
            case "FourthWallFusion2":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m12s1Fusion2Stacks, [])) yield return o;
                yield break;
            case "VisceralBurst":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m12s1VisceralSpreads)) yield return o;
                yield break;
            case "DramaticLysis":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m12s1LysisSpreads)) yield return o;
                yield break;
            case "BurstingGrotesquerieAct1":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m12s1Act1BurstSpreads)) yield return o;
                yield break;
            case "SharedGrotesquerieAct1":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m12s1Act1SharedStacks, [])) yield return o;
                yield break;
            case "DirectedGrotesquerieAct1":
                foreach (var o in EwExBaitOutlines(viewer, rule, m12s1Act1DirBaits, true)) yield return o;
                yield break;
            case "GrotesquerieAct2":
                {
                    var vSlot = ViewerSlot(viewer);
                    var assignedId = vSlot is >= 0 and < 8 && m12s1Act2PlayerAssigned[vSlot] is >= 0 and < 8
                        ? m12s1Act2Vessels[m12s1Act2PlayerAssigned[vSlot]]
                        : 0;
                    if (assignedId == 0) yield break;
                    for (var i = 0; i < m12s1Act2Towers.Count; ++i)
                    {
                        var t = m12s1Act2Towers[i];
                        if (t.ActorId != assignedId) continue;
                        var inside = SbExInCircle(viewer.Actor.Position, t.Position, t.Radius);
                        yield return (SbExMakeCast(rule, Primary!, M12S1Circle3, t.Position, 0f, t.Activation), !inside);
                    }
                    yield break;
                }
            case "CruelCoil":
                {
                    var vSlot = ViewerSlot(viewer);
                    if (vSlot is < 0 or >= 8) yield break;
                    var beta = m12s1BetaExpiry[vSlot];
                    if (beta != default && (beta - Now).TotalSeconds < 2.5f)
                    {
                        var inside = SbExInCircle(viewer.Actor.Position, Center, 0.5f);
                        yield return (SbExMakeCast(rule, Primary!, new CircleTemplate(0.5f), Center, 0f, Now), !inside);
                    }
                    else if (m12s1HasUnbreakableBeta[vSlot] && m12s1CoilActive)
                    {
                        var (s, c) = MathF.SinCos(m12s1CoilOpeningDir);
                        var towerPos = Center + 7.25f * new Vector3(s, 0f, c);
                        var inside = SbExInCircle(viewer.Actor.Position, towerPos, 1.75f);
                        yield return (SbExMakeCast(rule, Primary!, new CircleTemplate(1.75f), towerPos, 0f, Now), !inside);
                    }
                    yield break;
                }
            case "MortalSlayer":
                {
                    if (m12s1MortalActivation == default) yield break;
                    var wave = M12S1CurrentOrbWave();
                    if (wave < 0) yield break;
                    var party = SbExLivingParty().Select(p => p.Actor).ToArray();
                    if (party.Length == 0) yield break;
                    var waveOrbs = new List<M12S1OrbInfo>();
                    for (var i = 0; i < m12s1AllOrbs.Count; ++i)
                    {
                        var o = m12s1AllOrbs[i];
                        if (!o.Orb.Destroyed && !o.Baited && o.WaveIndex == wave) waveOrbs.Add(o);
                    }
                    foreach (var o in waveOrbs)
                    {
                        var closest = M12SClosest(party, o.Orb.Actor.Position);
                        if (closest == null) continue;
                        var isSelf = ReferenceEquals(closest, viewer);
                        var pSlot = ViewerSlot(closest);
                        var dangerous = isSelf && pSlot is >= 0 and < 8 && M12S1IsOrbBaitDangerous(closest, o, pSlot, waveOrbs);
                        yield return (SbExMakeCast(rule, o.Orb, M12S1Circle6, closest.Actor.Position, 0f, m12s1MortalActivation), isSelf && !dangerous);
                    }
                    yield break;
                }
            case "GrotesquerieAct3":
                {
                    if (m12s1Act3Pattern == M12S1Act3Pattern.Unknown) yield break;
                    var vSlot = ViewerSlot(viewer);
                    if (vSlot is < 0 or >= 8) yield break;
                    var dir = m12s1Act3Dir[vSlot];
                    if (dir == 0) yield break;
                    var isSupport = M12S1IsSupport(viewer);
                    var spot = M12S1Act3SafeSpot(dir, isSupport);
                    if (spot != default)
                    {
                        var inside = SbExInCircle(viewer.Actor.Position, spot, 1f);
                        yield return (SbExMakeCast(rule, Primary!, M12S1SafeSpot1, spot, 0f, Now), !inside);
                    }
                    foreach (var (_, a) in SbExLivingParty())
                    {
                        var st = a.Statuses.OfType<ReplayStatus>().FirstOrDefault(x => x.Id == 4764u);
                        if (st == null) continue;
                        var rem = (float)Math.Max(0d, (st.ExpiresAt - Now).TotalSeconds);
                        if (rem is > 0f and < 3f)
                            yield return (SbExMakeCast(rule, Primary!, M12S1Circle9, a.Actor.Position, 0f, Now), false);
                    }
                    var towerPos = M12S1Act3TowerPos(viewer.Actor.Position, dir);
                    yield return (SbExMakeCast(rule, Primary!, M12S1Circle3, towerPos, 0f, Now), false);
                    yield break;
                }
            case "GrotesquerieCurtainCall":
                {
                    foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m12s1CcSpreads)) yield return o;
                    var vSlot = ViewerSlot(viewer);
                    if (vSlot is < 0 or >= 8) yield break;
                    if (m12s1CcChainActivation != default && !m12s1CcHasUnbreakableAlpha[vSlot])
                    {
                        var timeUntil = (m12s1CcChainActivation - Now).TotalSeconds;
                        if (timeUntil > 0d && timeUntil <= 4d)
                            yield return (SbExMakeCast(rule, Primary!, M12S1SafeSpot2, Center, 0f, Now), true);
                    }
                    if (m12s1CcHasUnbreakableAlpha[vSlot] && M12S1CurtainBreakPartnerPos(vSlot, viewer) is { } breakPos)
                    {
                        var inPos = SbExInCircle(viewer.Actor.Position, breakPos, 2f);
                        yield return (SbExMakeCast(rule, Primary!, M12S1SafeSpot1, breakPos, 0f, Now), !inPos);
                    }
                    yield break;
                }
            case "RaptorKnuckles":
                {
                    var (idx, _) = M12S1NextPreview(m12s1RaptorKbs, x => x.Activation);
                    if (idx != 0) yield break;
                    var safe = m12s1RaptorKbs[0].Origin.X < Center.X ? new Vector3(84f, 0f, 89f) : new Vector3(116f, 0f, 89f);
                    yield return (SbExMakeCast(rule, Primary!, M12S1SafeSpot2, safe, 0f, m12s1RaptorKbs[0].Activation), true);
                    yield break;
                }
            case "MightyMagic1":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m12s1MightySpreads)) yield return o;
                yield break;
            case "EsotericFinisher":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m12s1EsotericSpreads)) yield return o;
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> M12SP1ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "GrotesquerieCurtainCall")
        {
            var vSlot = ViewerSlot(viewer);
            if (vSlot is < 0 or >= 8 || !m12s1CcHasUnbreakableAlpha[vSlot]) yield break;
            var isSupport = M12S1IsSupport(viewer);
            for (var i = 0; i < 8; ++i)
            {
                if (i == vSlot || !m12s1CcHasUnbreakableAlpha[i]) continue;
                var partner = Party.FirstOrDefault(p => p.Slot == i) is { } m && Actors.TryGetValue(m.EntityId, out var pa) ? pa : null;
                if (partner == null || isSupport == M12S1IsSupport(partner)) continue;
                yield return (viewer.Actor.Position, partner.Actor.Position, false);
                yield break;
            }
        }
    }

    private Vector3? M12S1CurtainBreakPartnerPos(int vSlot, BozjaActor viewer)
    {
        var isSupport = M12S1IsSupport(viewer);
        for (var i = 0; i < 8; ++i)
        {
            if (i == vSlot || !m12s1CcHasUnbreakableAlpha[i]) continue;
            var partner = Party.FirstOrDefault(p => p.Slot == i) is { } m && Actors.TryGetValue(m.EntityId, out var pa) ? pa : null;
            if (partner == null || isSupport == M12S1IsSupport(partner)) continue;
            var delta = partner.Actor.Position - viewer.Actor.Position;
            var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            var dirX = len > 1e-5f ? delta.X / len : 0f;
            var dirZ = len > 1e-5f ? delta.Z / len : 0f;
            var target = viewer.Actor.Position - new Vector3(dirX * 20f, 0f, dirZ * 20f);
            return new(Math.Clamp(target.X, Center.X - 20f, Center.X + 20f), target.Y, Math.Clamp(target.Z, Center.Z - 15f, Center.Z + 15f));
        }
        return null;
    }

    private int M12S1CurrentOrbWave()
    {
        var minWave = int.MaxValue;
        for (var i = 0; i < m12s1AllOrbs.Count; ++i)
        {
            var o = m12s1AllOrbs[i];
            if (!o.Orb.Destroyed && !o.Baited && o.WaveIndex < minWave) minWave = o.WaveIndex;
        }
        return minWave == int.MaxValue ? -1 : minWave;
    }

    private (bool isDps, bool isHealer, bool isTank) M12S1GetRoleInfo(BozjaActor actor)
    {
        var cj = actor.Actor.ClassJob;
        var isTank = cj is 1 or 3 or 19 or 21 or 32 or 37;
        var isHealer = cj is 6 or 24 or 28 or 33 or 40;
        var isDps = !isTank && !isHealer && cj != 0;
        return (isDps, isHealer, isTank);
    }

    private static bool M12S1IsSupport(BozjaActor actor)
        => actor.Actor.ClassJob is 1 or 3 or 6 or 19 or 21 or 24 or 28 or 32 or 33 or 37 or 40;

    private bool M12S1IsOrbBaitDangerous(BozjaActor player, M12S1OrbInfo orb, int slot, List<M12S1OrbInfo> waveOrbs)
    {
        if (player.Statuses.OfType<ReplayStatus>().Any(s => s.Id == 3935u)) return true;
        var (isDps, isHealer, isTank) = M12S1GetRoleInfo(player);
        var onPurpleSide = m12s1PurpleSideIsLeft != null && orb.IsLeft == m12s1PurpleSideIsLeft.Value;
        if (onPurpleSide)
        {
            var p = 0;
            var g = 0;
            foreach (var o in waveOrbs)
            {
                if (m12s1PurpleSideIsLeft != null && o.IsLeft == m12s1PurpleSideIsLeft.Value)
                {
                    if (o.IsPurple) ++p; else ++g;
                }
            }
            if (p == 1 && g == 1) return false;
        }
        if (isDps && (orb.IsPurple || onPurpleSide)) return true;
        if (isHealer && orb.IsPurple) return true;
        if (isTank && !orb.IsPurple) return true;
        return false;
    }

    private Vector3 M12S1Act3SafeSpot(ushort dir, bool isSupport)
    {
        if (m12s1Act3Pattern == M12S1Act3Pattern.CardinalSafe)
            return dir switch
            {
                1080 => isSupport ? new(96f, 0f, 86f) : new(104f, 0f, 94f),
                1078 => isSupport ? new(96f, 0f, 106f) : new(104f, 0f, 114f),
                1081 => isSupport ? new(111f, 0f, 104f) : new(119f, 0f, 96f),
                1079 => isSupport ? new(81f, 0f, 104f) : new(89f, 0f, 96f),
                _ => default,
            };
        return dir switch
        {
            1080 => isSupport ? new(111f, 0f, 94f) : new(119f, 0f, 86f),
            1078 => isSupport ? new(81f, 0f, 114f) : new(89f, 0f, 106f),
            1081 => isSupport ? new(111f, 0f, 114f) : new(119f, 0f, 106f),
            1079 => isSupport ? new(81f, 0f, 94f) : new(89f, 0f, 86f),
            _ => default,
        };
    }

    private static Vector3 M12S1Act3TowerPos(Vector3 pos, ushort dir) => dir switch
    {
        1078 => pos + new Vector3(0f, 0f, -20f),
        1079 => pos + new Vector3(20f, 0f, 0f),
        1080 => pos + new Vector3(0f, 0f, 20f),
        1081 => pos + new Vector3(-20f, 0f, 0f),
        _ => pos,
    };

    private IEnumerable<BozjaHint> M12SP1Hints(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "FourthWallFusion1":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m12s1Fusion1Stacks, [])) yield return h;
                yield break;
            case "FourthWallFusion2":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m12s1Fusion2Stacks, [])) yield return h;
                yield break;
            case "VisceralBurst":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m12s1VisceralSpreads)) yield return h;
                yield break;
            case "DramaticLysis":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m12s1LysisSpreads)) yield return h;
                yield break;
            case "BurstingGrotesquerieAct1":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m12s1Act1BurstSpreads)) yield return h;
                yield break;
            case "SharedGrotesquerieAct1":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m12s1Act1SharedStacks, [])) yield return h;
                yield break;
            case "DirectedGrotesquerieAct1":
                foreach (var h in EwExBaitHints(viewer, m12s1Act1DirBaits, true, 0)) yield return h;
                if (m12s1Act1DirBaits.Any(b => ReferenceEquals(b.Target, viewer)))
                    yield return new("Bait away!", false);
                yield break;
            case "CruelCoil":
                if (m12s1CoilActive && M12S1SkinsplitterDonut.Resolve(Center, 0f, null).Contains(viewer.Actor.Position))
                    yield return new("Get out of the snake coil!");
                if (vSlot is >= 0 and < 8)
                {
                    var beta = m12s1BetaExpiry[vSlot];
                    if (beta != default && (beta - Now).TotalSeconds < 2.5f)
                    {
                        if (!SbExInCircle(viewer.Actor.Position, Center, 0.5f))
                            yield return new("Go to center!");
                    }
                    else if (m12s1HasUnbreakableBeta[vSlot] && m12s1CoilActive)
                    {
                        var (s, c) = MathF.SinCos(m12s1CoilOpeningDir);
                        var towerPos = Center + 7.25f * new Vector3(s, 0f, c);
                        if (!SbExInCircle(viewer.Actor.Position, towerPos, 1.75f))
                            yield return new("Go to opposite tower!");
                    }
                }
                yield break;
            case "MortalSlayer":
                if (m12s1PurpleSideIsLeft != null && M12S1CurrentOrbWave() >= 0)
                {
                    var (isDps, isHealer, isTank) = M12S1GetRoleInfo(viewer);
                    var bossPos = Primary?.Actor.Position ?? Center;
                    var pLeft = viewer.Actor.Position.X < bossPos.X;
                    var onPurple = pLeft == m12s1PurpleSideIsLeft.Value;
                    var shouldPurple = isHealer || isTank;
                    if (onPurple != shouldPurple)
                    {
                        var targetLeft = shouldPurple ? m12s1PurpleSideIsLeft.Value : !m12s1PurpleSideIsLeft.Value;
                        yield return new($"Go {(targetLeft ? "left" : "right")}!", true);
                    }
                    else if (isDps && m12s1DpsGreenBaited < 4)
                        yield return new($"Order: {string.Join(" > ", M12S1DpsRoleOrder.Skip(m12s1DpsGreenBaited).Select(i => M12S1RoleNames[i]))}", false);
                    else if (isHealer && m12s1HealerGreenBaited < 2)
                        yield return new($"Order: {string.Join(" > ", M12S1HealerRoleOrder.Skip(m12s1HealerGreenBaited).Select(i => M12S1RoleNames[i]))}", false);
                    else if (isTank && m12s1TankPurpleBaited < 2)
                        yield return new($"Order: {string.Join(" > ", M12S1TankRoleOrder.Skip(m12s1TankPurpleBaited).Select(i => M12S1RoleNames[i]))}", false);
                }
                yield break;
            case "GrotesquerieAct2":
                if (m12s1Act2Towers.Count > 0)
                {
                    foreach (var h in DtSavTowerHints(viewer, m12s1Act2Towers)) yield return h;
                    if (vSlot is >= 0 and < 8 && m12s1Act2PlayerAssigned[vSlot] is >= 0 and var spawnIndex)
                        yield return new($"Soak {(spawnIndex < 4 ? "Boss" : "Chain")} Tower #{(spawnIndex % 4) + 1}", false);
                }
                yield break;
            case "GrotesquerieAct3":
                if (m12s1Act3Phase != M12S1Act3Phase.Normal && m12s1Act3Pattern != M12S1Act3Pattern.Unknown
                    && vSlot is >= 0 and < 8 && m12s1Act3Dir[vSlot] is not 0 and var d)
                {
                    var dirName = d switch { 1078 => "North", 1079 => "East", 1080 => "South", 1081 => "West", _ => "?" };
                    yield return new($"Add facing {dirName}, {(M12S1IsSupport(viewer) ? "Support" : "DPS")}", false);
                }
                yield break;
            case "GrotesquerieCurtainCall":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m12s1CcSpreads)) yield return h;
                if (vSlot is >= 0 and < 8)
                {
                    if (m12s1CcHasBurst[vSlot]) yield return new("Spread and avoid cone!", false);
                    else if (m12s1CcHasRotting[vSlot]) yield return new("Spread and get hit by cone!", false);
                    if (m12s1CcHasUnbreakableAlpha[vSlot]) yield return new("Break chains!", false);
                }
                yield break;
            case "SerpentineScourge":
                if (m12s1SerpentineHint != null) yield return new(m12s1SerpentineHint);
                yield break;
            case "RaptorKnuckles":
                if (m12s1RaptorHint != null) yield return new(m12s1RaptorHint);
                yield break;
            case "MightyMagic1":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m12s1MightySpreads)) yield return h;
                yield break;
            case "EsotericFinisher":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m12s1EsotericSpreads)) yield return h;
                yield break;
            case "RaptorKnuckles2":
                if (M12SP1Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                yield break;
        }
    }

    private IEnumerable<string> M12SP1GlobalHints(BozjaRule rule)
    {
        if (rule.Component == "GrotesquerieAct3" && m12s1Act3Pattern != M12S1Act3Pattern.Unknown)
        {
            yield return m12s1Act3Pattern == M12S1Act3Pattern.CardinalSafe ? "Cardinals Safe" : "Intercardinals Safe";
            yield break;
        }
        if (rule.Component is "Slaughtershed" or "Slaughtershed0" or "unk_46194" or "TheFixer"
            or "UnmitigatedExplosion" or "Splattershed2" or "RefreshingOverkill2" or "RefreshingOverkill1"
            or "unk_48028" or "ArcadiaAflame" or "UnmitigatedImpact")
        {
            if (m12s1Casts.TryGetValue(rule.Component, out var list) && list.Count > 0)
                yield return "Raidwide";
        }
    }

    private IEnumerable<BozjaZone> M12SP1Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "CruelCoil":
                if (m12s1CoilActive)
                    yield return new($"m12s1/cruelcoil", rule.Component, default, M12S1SkinsplitterDonut, Center, 0f);
                yield break;
            case "FourthWallFusion1":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m12s1Fusion1Stacks, [])) yield return z;
                yield break;
            case "FourthWallFusion2":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m12s1Fusion2Stacks, [])) yield return z;
                yield break;
            case "VisceralBurst":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m12s1VisceralSpreads)) yield return z;
                yield break;
            case "DramaticLysis":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m12s1LysisSpreads)) yield return z;
                yield break;
            case "BurstingGrotesquerieAct1":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m12s1Act1BurstSpreads)) yield return z;
                yield break;
            case "SharedGrotesquerieAct1":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m12s1Act1SharedStacks, [])) yield return z;
                yield break;
            case "DirectedGrotesquerieAct1":
                foreach (var z in DtSavBaitNavigation(viewer, rule, m12s1Act1DirBaits, true)) yield return z;
                yield break;
            case "GrotesquerieAct2":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m12s1Act2Towers, "m12s1/act2")) yield return z;
                yield break;
            case "GrotesquerieCurtainCall":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m12s1CcSpreads)) yield return z;
                yield break;
            case "Burst":
                for (var i = 0; i < m12s1BurstAoes.Count; ++i)
                    yield return new($"m12s1/burst/{i}", rule.Component, m12s1BurstAoes[i].Activation, M12S1Circle12, m12s1BurstAoes[i].Position, 0f);
                yield break;
            case "Constrictor":
                for (var i = 0; i < m12s1ConstrictorAoes.Count; ++i)
                    yield return new($"m12s1/constrictor/{i}", rule.Component, m12s1ConstrictorAoes[i].Activation, M12S1Circle13, m12s1ConstrictorAoes[i].Position, 0f);
                yield break;
            case "MortalSlayer":
                for (var i = 0; i < m12s1OrbAoes.Count; ++i)
                    yield return new($"m12s1/orb/{i}", rule.Component, m12s1OrbAoes[i].Activation, M12S1Circle6, m12s1OrbAoes[i].Position, 0f);
                yield break;
            case "GrotesquerieAct3":
                for (var i = 0; i < m12s1Act3Aoes.Count; ++i)
                    yield return new($"m12s1/act3/{i}", rule.Component, m12s1Act3Aoes[i].Activation, m12s1Act3Aoes[i].Shape, m12s1Act3Aoes[i].Origin, 0f);
                yield break;
            case "SerpentineScourge":
                {
                    var (idx, _) = M12S1NextPreview(m12s1SerpentineAoes, x => x.Activation);
                    if (idx >= 0)
                        yield return new($"m12s1/serp/{idx}", rule.Component, m12s1SerpentineAoes[idx].Activation, M12S1Rect20x30, m12s1SerpentineAoes[idx].Position, 0f);
                    yield break;
                }
            case "MightyMagic1":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m12s1MightySpreads)) yield return z;
                yield break;
            case "EsotericFinisher":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m12s1EsotericSpreads)) yield return z;
                yield break;
        }
        if (M12S1SimpleShape(rule.Component) != null && m12s1Casts.TryGetValue(rule.Component, out var list))
            foreach (var c in list)
                yield return new($"m12s1/{rule.Component}/{c.Generation}", rule.Component, c.Activation, c.Shape!, c.Origin, c.Rotation);
    }

    private IEnumerable<(Vector3 From, Vector3 To)> M12SP1Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "RaptorKnuckles2" && m12s1Kbs.TryGetValue(rule.Component, out var list))
        {
            if (EwExIsKnockbackImmune(viewer, Now)) yield break;
            foreach (var k in list)
            {
                if (EwExIsKnockbackImmune(viewer, k.Activation)) continue;
                var to = Ex3AwayFromSource(viewer.Actor.Position, k.Source.Actor.Position, k.Distance);
                if (to != viewer.Actor.Position) yield return (viewer.Actor.Position, to);
            }
        }
        else if (rule.Component == "RaptorKnuckles")
        {
            var (idx, _) = M12S1NextPreview(m12s1RaptorKbs, x => x.Activation);
            if (idx >= 0)
            {
                var kb = m12s1RaptorKbs[idx];
                if (!EwExIsKnockbackImmune(viewer, kb.Activation))
                {
                    var to = Ex3AwayFromSource(viewer.Actor.Position, kb.Origin, kb.Distance);
                    if (to != viewer.Actor.Position) yield return (viewer.Actor.Position, to);
                }
            }
        }
    }

    private IEnumerable<BozjaDamage> M12SP1Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Slaughtershed" or "Slaughtershed0" or "unk_46194" or "TheFixer" or "UnmitigatedExplosion"
                or "Splattershed2" or "RefreshingOverkill2" or "RefreshingOverkill1" or "unk_48028"
                or "ArcadiaAflame" or "UnmitigatedImpact":
                if (m12s1Casts.TryGetValue(rule.Component, out var rws))
                    foreach (var c in rws)
                        yield return new(M10SLivingAllMask(), DtSavCastFinish(c.Source), "Raidwide");
                yield break;
            case "FourthWallFusion1":
                foreach (var d in EwExUniformStackSpreadDamage(m12s1Fusion1Stacks, [])) yield return d;
                yield break;
            case "FourthWallFusion2":
                foreach (var d in EwExUniformStackSpreadDamage(m12s1Fusion2Stacks, [])) yield return d;
                yield break;
            case "VisceralBurst":
                foreach (var d in EwExUniformStackSpreadDamage([], m12s1VisceralSpreads)) yield return d;
                yield break;
            case "DramaticLysis":
                foreach (var d in EwExUniformStackSpreadDamage([], m12s1LysisSpreads)) yield return d;
                yield break;
            case "BurstingGrotesquerieAct1":
                foreach (var d in EwExUniformStackSpreadDamage([], m12s1Act1BurstSpreads)) yield return d;
                yield break;
            case "SharedGrotesquerieAct1":
                foreach (var d in EwExUniformStackSpreadDamage(m12s1Act1SharedStacks, [])) yield return d;
                yield break;
            case "GrotesquerieCurtainCall":
                foreach (var d in EwExUniformStackSpreadDamage([], m12s1CcSpreads)) yield return d;
                yield break;
            case "GrotesquerieAct2":
                foreach (var d in DtSavTowerDamage(m12s1Act2Towers)) yield return d;
                yield break;
        }
    }

    private static BozjaActor? M12SClosest(BozjaActor[] party, Vector3 pos)
    {
        BozjaActor? best = null;
        var bestDist = float.MaxValue;
        for (var i = 0; i < party.Length; ++i)
        {
            var p = party[i];
            var d = (p.Actor.Position.X - pos.X) * (p.Actor.Position.X - pos.X) + (p.Actor.Position.Z - pos.Z) * (p.Actor.Position.Z - pos.Z);
            if (d < bestDist) { bestDist = d; best = p; }
        }
        return best;
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M12SP1ImportantPlayers(BozjaActor viewer, BozjaRule rule) => rule.Component switch
    {
        "FourthWallFusion1" => DtSavUniformStackSpreadImportantPlayers(viewer, m12s1Fusion1Stacks, []),
        "FourthWallFusion2" => DtSavUniformStackSpreadImportantPlayers(viewer, m12s1Fusion2Stacks, []),
        "VisceralBurst" => DtSavUniformStackSpreadImportantPlayers(viewer, [], m12s1VisceralSpreads),
        "DramaticLysis" => DtSavUniformStackSpreadImportantPlayers(viewer, [], m12s1LysisSpreads),
        "BurstingGrotesquerieAct1" => DtSavUniformStackSpreadImportantPlayers(viewer, [], m12s1Act1BurstSpreads),
        "SharedGrotesquerieAct1" => DtSavUniformStackSpreadImportantPlayers(viewer, m12s1Act1SharedStacks, []),
        "GrotesquerieCurtainCall" => DtSavUniformStackSpreadImportantPlayers(viewer, [], m12s1CcSpreads),
        "MightyMagic1" => DtSavUniformStackSpreadImportantPlayers(viewer, [], m12s1MightySpreads),
        "EsotericFinisher" => DtSavUniformStackSpreadImportantPlayers(viewer, [], m12s1EsotericSpreads),
        _ => [],
    };
}
