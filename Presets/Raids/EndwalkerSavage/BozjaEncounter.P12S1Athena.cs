using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P12S1Circle1 = new CircleTemplate(1f);
    private static readonly GeometryTemplate P12S1Circle4 = new CircleTemplate(4f);
    private static readonly GeometryTemplate P12S1Circle6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate P12S1Circle7 = new CircleTemplate(7f);
    private static readonly GeometryTemplate P12S1Donut6_70 = new DonutTemplate(6f, 70f);
    private static readonly GeometryTemplate P12S1SpreadCone = new FanTemplate(100f, 30f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P12S1PairCone = new FanTemplate(100f, 40f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P12S1TrinityCone = new FanTemplate(60f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P12S1GlaukopisRect = RayRectangleTemplate.Symmetric(5f, 60f);
    private static readonly GeometryTemplate P12S1WhiteFlameRect = RayRectangleTemplate.Symmetric(4f, 100f);
    private static readonly GeometryTemplate P12S1TetherRect = RayRectangleTemplate.Symmetric(6f, 60f);
    private static readonly GeometryTemplate P12S1Line2Rect = RayRectangleTemplate.Symmetric(6f, 100f);
    private static readonly GeometryTemplate P12S1EnchainRect = new RectangleTemplate(20f, 10f);
    private static readonly GeometryTemplate P12S1DestroyPlatformsRect = new RectangleTemplate(40f, 20f);

    // Glaukopis
    private ulong p12s1GlaukopisTargetId;
    private int p12s1GlaukopisNumCasts;

    // WhiteFlame
    private bool p12s1WhiteFlameEnabled;
    private readonly List<BozjaActor> p12s1WhiteFlameSources = [];
    private ulong p12s1WhiteFlameForbidden;
    private int p12s1WhiteFlameNumCasts;

    // TrinityOfSouls
    private bool p12s1TrinityInvertMiddle;
    private uint p12s1TrinityMoves;
    private int p12s1TrinityNumCasts;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> p12s1TrinityAoes = [];

    // EngravementOfSoulsTethers & 1/2/3 shared state
    private readonly (BozjaActor? Source, int Tether /* 0=None, 1=Light, 2=Dark */, bool TooClose)[] p12s1TetherStates = new (BozjaActor?, int, bool)[8];
    private readonly List<(BozjaActor Source, int Slot)> p12s1TetherBaits = [];
    private int p12s1TetherNumCasts;

    // EngravementOfSoulsTowers
    internal bool p12s1TowersStarted;
    private int p12s1TowersNumCasts;
    private ulong p12s1TowersGlobalForbidden;
    private ulong p12s1TowersLightForbidden;
    private ulong p12s1TowersDarkForbidden;
    private readonly List<(BozjaCast Cast, ulong Forbidden)> p12s1Towers = [];

    // EngravementOfSouls1Spread
    private readonly List<EwExSpreadEntry> p12s1Engrav1Spreads = [];
    private readonly (int Debuff /* 0=None, 1=Light, 2=Dark */, Vector3 CachedSafespot)[] p12s1Engrav1States = new (int, Vector3)[8];
    internal bool p12s1Engravement1Active => p12s1Engrav1Spreads.Count > 0;

    // SuperchainTheory (1, 2A, 2B)
    private enum P12S1SuperchainShape { Unknown, Circle, Donut, Spread, Pairs }
    private sealed record class P12S1SuperchainEntry(BozjaActor Origin, BozjaActor Moving, P12S1SuperchainShape Shape, DateTime Activation);
    private int p12s1SuperchainMode; // 0=None, 1=1, 2=2A, 3=2B
    private int p12s1SuperchainNumCasts;
    private readonly List<BozjaActor> p12s1SuperchainPending = [];
    private readonly List<P12S1SuperchainEntry> p12s1SuperchainChains = [];

    // EngravementOfSouls2Lines & Spread
    private int p12s1Engrav2LinesNumCasts;
    private BozjaActor? p12s1Engrav2LightRay;
    private BozjaActor? p12s1Engrav2DarkRay;
    private ulong p12s1Engrav2LightCamp;
    private ulong p12s1Engrav2DarkCamp;
    private readonly List<EwExSpreadEntry> p12s1Engrav2Spreads = [];
    private int p12s1Engrav2SpreadNumCasts;
    internal bool p12s1Engravement2SpreadActive => p12s1Engrav2Spreads.Count > 0;

    // Dialogos
    private int p12s1DialogosType; // 0=None, 1=TankOutPartyIn, 2=TankInPartyOut
    private int p12s1DialogosNumCasts;
    private DateTime p12s1DialogosTankAct;
    private readonly List<EwExStackEntry> p12s1DialogosStacks = [];
    private readonly List<EwExSpreadEntry> p12s1DialogosSpreads = [];

    // EngravementOfSouls3Shock & Spread & Hints & UnnaturalEnchainment
    private ulong p12s1Engrav3ShockTowersMask;
    private ulong p12s1Engrav3ShockPlusMask;
    private ulong p12s1Engrav3ShockCrossMask;
    private readonly List<(BozjaCast Cast, ulong Forbidden)> p12s1Engrav3ShockTowers = [];
    private int p12s1Engrav3ShockNumCasts;
    private readonly List<EwExSpreadEntry> p12s1Engrav3Spreads = [];
    private int p12s1Engrav3SoakerTether; // 0=None, 1=Light, 2=Dark
    internal bool p12s1Engravement3SpreadActive => p12s1Engrav3Spreads.Count > 0;
    private readonly List<(Vector3 Origin, DateTime Activation)> p12s1EnchainAoes = [];
    private int p12s1EnchainNumCasts;

    private enum P12S1Engrav3PlayerState { None, Tower, Plus, Cross, TetherTL, TetherBL, TetherTR, TetherBR }
    private enum P12S1Engrav3Mechanic { Start, FixedTowers, Tethers, CrossPlusBait, TowersBait, WhiteFlameBait, TowersResolve }
    private P12S1Engrav3Mechanic p12s1Engrav3Next;
    private bool p12s1Engrav3TopLeftSafe;
    private bool p12s1Engrav3TowersLight;
    private bool p12s1Engrav3LeftTowerMatchTether;
    private readonly P12S1Engrav3PlayerState[] p12s1Engrav3PlayerStates = new P12S1Engrav3PlayerState[8];

    // Simple counters
    private int p12s1RayOfLightNumCasts;
    internal int p12s1CrossSaltireCasters => Casts.Count(c => c.Rule.Component == "TheosCrossSaltire");
    private int p12s1CrossSaltireNumCasts;
    private int p12s1UltimaBladeNumCasts;
    private int p12s1ParthenosNumCasts;

    // Palladion
    private readonly BozjaActor?[] p12s1PalladionJumpTargets = new BozjaActor?[8];
    private readonly BozjaActor?[] p12s1PalladionPartners = new BozjaActor?[8];
    private uint p12s1PalladionBaitOrder;
    private int p12s1PalladionNumBaitsAssigned;
    private int p12s1PalladionNumBaitsDone;
    private readonly Dictionary<ulong, bool> p12s1PalladionBaitedLight = [];
    private Vector3 p12s1PalladionShockOrigin;
    private DateTime p12s1PalladionShockAct;
    private int p12s1PalladionShockNumCasts;
    private int p12s1PalladionStackNumCasts;
    private readonly List<EwExStackEntry> p12s1PalladionStacks = [];
    private readonly List<(Vector3 Pos, DateTime Time)> p12s1PalladionVoidPredicted = [];
    private int p12s1PalladionVoidNumCasts;
    private int p12s1PalladionWhiteFlameNumCasts;
    private ulong p12s1PalladionWhiteFlameForbidden;
    private int p12s1PalladionDestroyNumCasts;

    internal void P12S1EnableWhiteFlame() => p12s1WhiteFlameEnabled = true;

    private void ClearP12S1()
    {
        ClearP12S1Rule("Glaukopis");
        ClearP12S1Rule("WhiteFlame");
        ClearP12S1Rule("TrinityOfSouls");
        ClearP12S1Rule("EngravementOfSoulsTethers");
        ClearP12S1Rule("EngravementOfSoulsTowers");
        ClearP12S1Rule("EngravementOfSouls1Spread");
        ClearP12S1Rule("SuperchainTheory1");
        ClearP12S1Rule("EngravementOfSouls2Lines");
        ClearP12S1Rule("EngrameventOfSouls2Spread");
        ClearP12S1Rule("Dialogos");
        ClearP12S1Rule("EngravementOfSouls3Shock");
        ClearP12S1Rule("EngravementOfSouls3Spread");
        ClearP12S1Rule("UnnaturalEnchainment");
        ClearP12S1Rule("EngravementOfSouls3Hints");
        ClearP12S1Rule("RayOfLight");
        ClearP12S1Rule("TheosCrossSaltire");
        ClearP12S1Rule("UltimaBlade");
        ClearP12S1Rule("Palladion");
        ClearP12S1Rule("PalladionShockwave");
        ClearP12S1Rule("PalladionStack");
        ClearP12S1Rule("PalladionVoidzone");
        ClearP12S1Rule("PalladionWhiteFlame");
        ClearP12S1Rule("PalladionDestroyPlatforms");
        ClearP12S1Rule("Parthenos");
    }

    private void ClearP12S1Rule(string component)
    {
        switch (component)
        {
            case "Glaukopis":
                p12s1GlaukopisTargetId = 0;
                p12s1GlaukopisNumCasts = 0;
                break;
            case "WhiteFlame":
                p12s1WhiteFlameEnabled = false;
                p12s1WhiteFlameSources.Clear();
                p12s1WhiteFlameForbidden = 0;
                p12s1WhiteFlameNumCasts = 0;
                break;
            case "TrinityOfSouls":
                p12s1TrinityInvertMiddle = false;
                p12s1TrinityMoves = 0;
                p12s1TrinityNumCasts = 0;
                p12s1TrinityAoes.Clear();
                break;
            case "EngravementOfSoulsTethers":
                Array.Clear(p12s1TetherStates);
                p12s1TetherBaits.Clear();
                p12s1TetherNumCasts = 0;
                break;
            case "EngravementOfSoulsTowers":
                p12s1TowersStarted = false;
                p12s1TowersNumCasts = 0;
                p12s1TowersGlobalForbidden = 0;
                p12s1TowersLightForbidden = 0;
                p12s1TowersDarkForbidden = 0;
                p12s1Towers.Clear();
                break;
            case "EngravementOfSouls1Spread":
                p12s1Engrav1Spreads.Clear();
                Array.Clear(p12s1Engrav1States);
                break;
            case "SuperchainTheory1":
            case "SuperchainTheory2A":
            case "SuperchainTheory2B":
                p12s1SuperchainMode = 0;
                p12s1SuperchainNumCasts = 0;
                p12s1SuperchainPending.Clear();
                p12s1SuperchainChains.Clear();
                break;
            case "EngravementOfSouls2Lines":
                p12s1Engrav2LinesNumCasts = 0;
                p12s1Engrav2LightRay = null;
                p12s1Engrav2DarkRay = null;
                p12s1Engrav2LightCamp = 0;
                p12s1Engrav2DarkCamp = 0;
                break;
            case "EngrameventOfSouls2Spread":
                p12s1Engrav2Spreads.Clear();
                p12s1Engrav2SpreadNumCasts = 0;
                break;
            case "Dialogos":
                p12s1DialogosType = 0;
                p12s1DialogosNumCasts = 0;
                p12s1DialogosTankAct = default;
                p12s1DialogosStacks.Clear();
                p12s1DialogosSpreads.Clear();
                break;
            case "EngravementOfSouls3Shock":
                p12s1Engrav3ShockTowersMask = 0;
                p12s1Engrav3ShockPlusMask = 0;
                p12s1Engrav3ShockCrossMask = 0;
                p12s1Engrav3ShockTowers.Clear();
                p12s1Engrav3ShockNumCasts = 0;
                break;
            case "EngravementOfSouls3Spread":
                p12s1Engrav3Spreads.Clear();
                p12s1Engrav3SoakerTether = 0;
                break;
            case "UnnaturalEnchainment":
                p12s1EnchainAoes.Clear();
                p12s1EnchainNumCasts = 0;
                break;
            case "EngravementOfSouls3Hints":
                p12s1Engrav3Next = P12S1Engrav3Mechanic.Start;
                p12s1Engrav3TopLeftSafe = false;
                p12s1Engrav3TowersLight = false;
                p12s1Engrav3LeftTowerMatchTether = false;
                Array.Clear(p12s1Engrav3PlayerStates);
                break;
            case "RayOfLight":
                p12s1RayOfLightNumCasts = 0;
                break;
            case "TheosCrossSaltire":
                p12s1CrossSaltireNumCasts = 0;
                break;
            case "UltimaBlade":
                p12s1UltimaBladeNumCasts = 0;
                break;
            case "Palladion":
                Array.Clear(p12s1PalladionJumpTargets);
                Array.Clear(p12s1PalladionPartners);
                p12s1PalladionBaitOrder = 0;
                p12s1PalladionNumBaitsAssigned = 0;
                p12s1PalladionNumBaitsDone = 0;
                p12s1PalladionBaitedLight.Clear();
                break;
            case "PalladionShockwave":
                p12s1PalladionShockOrigin = default;
                p12s1PalladionShockAct = default;
                p12s1PalladionShockNumCasts = 0;
                break;
            case "PalladionStack":
                p12s1PalladionStackNumCasts = 0;
                p12s1PalladionStacks.Clear();
                break;
            case "PalladionVoidzone":
                p12s1PalladionVoidPredicted.Clear();
                p12s1PalladionVoidNumCasts = 0;
                break;
            case "PalladionWhiteFlame":
                p12s1PalladionWhiteFlameNumCasts = 0;
                p12s1PalladionWhiteFlameForbidden = 0;
                break;
            case "PalladionDestroyPlatforms":
                p12s1PalladionDestroyNumCasts = 0;
                break;
            case "Parthenos":
                p12s1ParthenosNumCasts = 0;
                break;
        }
    }

    private DateTime P12S1CastFinishAt(double extraDelay = default)
        => Primary != null ? Activation(Primary, extraDelay) : default;

    private void P12S1OnRuleAdded(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SuperchainTheory1":
                p12s1SuperchainMode = 1;
                break;
            case "SuperchainTheory2A":
                p12s1SuperchainMode = 2;
                break;
            case "SuperchainTheory2B":
                p12s1SuperchainMode = 3;
                break;
            case "PalladionShockwave":
                p12s1PalladionShockOrigin = Primary?.Actor.Position ?? default;
                p12s1PalladionShockAct = P12S1CastFinishAt(0.3d);
                break;
            case "PalladionStack":
                P12S1UpdatePalladionStack(P12S1CastFinishAt(0.3f));
                break;
            case "PalladionWhiteFlame":
                P12S1UpdatePalladionWhiteFlameBaiters();
                break;
        }
    }

    private void ReplayP12S1Rule(BozjaRule rule)
    {
        if (rule.Component == "Glaukopis" && Primary?.Cast is { ActionId: 33532u } gs)
            p12s1GlaukopisTargetId = gs.TargetId;
        else if (rule.Component is "PalladionStack" or "PalladionWhiteFlame")
        {
            if (rule.Component == "PalladionStack")
                P12S1UpdatePalladionStack(P12S1CastFinishAt(0.3f));
            else
                P12S1UpdatePalladionWhiteFlameBaiters();
        }
    }

    private static float P12S1SuperchainDelay(int mode, float distance) => mode switch
    {
        1 => distance switch
        {
            < 7f => 10.7f,
            < 16f => 12.7f,
            < 19f => 14.6f,
            _ => 16.6f,
        },
        2 => distance switch
        {
            < 10f => 11.9f,
            < 18f => 14.3f,
            < 25f => 16.9f,
            _ => 20.3f,
        },
        3 => distance switch
        {
            < 10f => 11.7f,
            < 20f => 15.1f,
            _ => 19.6f,
        },
        _ => 10f,
    };

    private static bool P12S1AlmostEqualXZ(Vector3 a, Vector3 b, float eps)
        => MathF.Abs(a.X - b.X) <= eps && MathF.Abs(a.Z - b.Z) <= eps;

    private static bool P12S1IsSupport(BozjaActor actor) => EwSavRole(actor) is 1 or 2;

    private void UpdateP12S1()
    {
        if (p12s1SuperchainMode != 0 && p12s1SuperchainPending.Count > 0)
        {
            for (var i = p12s1SuperchainPending.Count - 1; i >= 0; --i)
            {
                var source = p12s1SuperchainPending[i];
                var shape = source.ObservedTether.Id switch
                {
                    228u => P12S1SuperchainShape.Circle,
                    229u => P12S1SuperchainShape.Donut,
                    230u => P12S1SuperchainShape.Spread,
                    231u => P12S1SuperchainShape.Pairs,
                    _ => P12S1SuperchainShape.Unknown,
                };
                if (shape == P12S1SuperchainShape.Unknown)
                {
                    p12s1SuperchainPending.RemoveAt(i);
                }
                else if (Actors.GetValueOrDefault(source.ObservedTether.Target) is { Destroyed: false } origin)
                {
                    var delta = origin.Actor.Position - source.Actor.Position;
                    var dist = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                    p12s1SuperchainChains.Add(new(origin, source, shape, Now.AddSeconds(P12S1SuperchainDelay(p12s1SuperchainMode, dist))));
                    p12s1SuperchainChains.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
                    p12s1SuperchainPending.RemoveAt(i);
                }
            }
        }

        if (EwSavHas("Dialogos"))
        {
            p12s1DialogosStacks.Clear();
            p12s1DialogosSpreads.Clear();
            if (p12s1DialogosType != 0 && p12s1DialogosNumCasts < 2 && Primary != null)
            {
                var pPos = Primary.Actor.Position;
                BozjaActor? closest = null;
                BozjaActor? farthest = null;
                var bestMin = float.MaxValue;
                var bestMax = -1f;
                foreach (var (_, p) in SbExLivingParty())
                {
                    var d = DistanceSquared(p.Actor.Position, pPos);
                    if (d < bestMin) { bestMin = d; closest = p; }
                    if (d > bestMax) { bestMax = d; farthest = p; }
                }
                if (closest != null && farthest != null)
                {
                    if (p12s1DialogosNumCasts == 0)
                        p12s1DialogosSpreads.Add(new(p12s1DialogosType == 1 ? farthest : closest, 6f, p12s1DialogosTankAct));
                    if (p12s1DialogosNumCasts <= 1)
                        p12s1DialogosStacks.Add(new(p12s1DialogosType == 1 ? closest : farthest, 6f, p12s1DialogosTankAct.AddSeconds(1d), 7, 7, 0ul));
                }
            }
        }

        if (EwSavHas("PalladionVoidzone") && p12s1PalladionVoidPredicted.Count != 0)
        {
            foreach (var s in P12S1PalladionVoidzones())
            {
                for (var i = 0; i < p12s1PalladionVoidPredicted.Count; ++i)
                {
                    if (SbExInCircle(p12s1PalladionVoidPredicted[i].Pos, s.Actor.Position, 2f))
                    {
                        p12s1PalladionVoidPredicted.RemoveAt(i);
                        break;
                    }
                }
            }
        }
    }

    private IEnumerable<BozjaActor> P12S1PalladionVoidzones()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E8FEAu && a.Actor.EventState != 7).OrderBy(a => a.BirthOrder);

    private void P12S1ActionTimeline(BozjaActor actor, ushort id)
    {
        if (actor.Actor.Oid != 0x3F2Cu) return;
        if (EwSavHas("WhiteFlame") && id == 0x1E46u)
            p12s1WhiteFlameSources.Add(actor);
        if (EwSavHas("Palladion"))
        {
            switch (id)
            {
                case 0x11D3:
                    p12s1PalladionBaitedLight[actor.Actor.Id] = false;
                    break;
                case 0x11D4:
                    p12s1PalladionBaitedLight[actor.Actor.Id] = true;
                    break;
                case 0x1E39:
                    if (p12s1PalladionBaitedLight.TryGetValue(actor.Actor.Id, out var bait) && p12s1PalladionNumBaitsAssigned < 32)
                    {
                        if (bait) p12s1PalladionBaitOrder |= 1u << p12s1PalladionNumBaitsAssigned;
                        ++p12s1PalladionNumBaitsAssigned;
                    }
                    break;
            }
        }
    }

    private void P12S1Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        var slot = PartySlot(actor.Actor.Id);
        if (gain)
        {
            if ((onlyRule == null || onlyRule.Component == "EngravementOfSoulsTowers") && EwSavHas("EngravementOfSoulsTowers") && slot is >= 0 and < 64)
            {
                switch (status.Id)
                {
                    case 3576u: p12s1TowersLightForbidden |= 1UL << slot; break;
                    case 3577u: p12s1TowersDarkForbidden |= 1UL << slot; break;
                    case 3579u or 3580u or 3578u: p12s1TowersGlobalForbidden |= 1UL << slot; break;
                }
            }
            if ((onlyRule == null || onlyRule.Component == "EngravementOfSouls1Spread") && EwSavHas("EngravementOfSouls1Spread") && slot is >= 0 and < 8)
            {
                var type = status.Id switch
                {
                    3579u => 1,
                    3580u => 2,
                    _ => 0,
                };
                if (type != 0)
                {
                    p12s1Engrav1States[slot].Debuff = type;
                    p12s1Engrav1Spreads.Add(new(actor, 3f, Now.AddSeconds(10.1d)));
                }
            }
            if ((onlyRule == null || onlyRule.Component == "EngravementOfSouls2Lines") && EwSavHas("EngravementOfSouls2Lines") && slot is >= 0 and < 64)
            {
                switch (status.Id)
                {
                    case 3576u or 3579u: p12s1Engrav2LightCamp |= 1UL << slot; break;
                    case 3577u or 3580u: p12s1Engrav2DarkCamp |= 1UL << slot; break;
                    case 3581u:
                        p12s1Engrav2LightRay = actor;
                        p12s1Engrav2DarkCamp |= 1UL << slot;
                        break;
                    case 3582u:
                        p12s1Engrav2DarkRay = actor;
                        p12s1Engrav2LightCamp |= 1UL << slot;
                        break;
                }
            }
            if ((onlyRule == null || onlyRule.Component == "EngrameventOfSouls2Spread") && EwSavHas("EngrameventOfSouls2Spread"))
            {
                var radius = status.Id switch
                {
                    3579u or 3580u => 3f,
                    3578u => 6f,
                    _ => 0f,
                };
                if (radius != 0f)
                    p12s1Engrav2Spreads.Add(new(actor, radius, default));
            }
            if ((onlyRule == null || onlyRule.Component == "EngravementOfSouls3Shock") && EwSavHas("EngravementOfSouls3Shock") && slot is >= 0 and < 64)
            {
                switch (status.Id)
                {
                    case 3579u or 3580u: p12s1Engrav3ShockTowersMask |= 1UL << slot; break;
                    case 3583u: p12s1Engrav3ShockPlusMask |= 1UL << slot; break;
                    case 3584u: p12s1Engrav3ShockCrossMask |= 1UL << slot; break;
                }
            }
            if ((onlyRule == null || onlyRule.Component == "EngravementOfSouls3Spread") && EwSavHas("EngravementOfSouls3Spread"))
            {
                var soaker = status.Id switch
                {
                    3579u => 2, // Dark soakers
                    3580u => 1, // Light soakers
                    _ => 0,
                };
                if (soaker != 0)
                {
                    p12s1Engrav3SoakerTether = soaker;
                    p12s1Engrav3Spreads.Add(new(actor, 3f, default));
                }
            }
            if ((onlyRule == null || onlyRule.Component == "EngravementOfSouls3Hints") && EwSavHas("EngravementOfSouls3Hints") && slot is >= 0 and < 8)
            {
                switch (status.Id)
                {
                    case 3579u:
                        p12s1Engrav3TowersLight = true;
                        p12s1Engrav3PlayerStates[slot] = P12S1Engrav3PlayerState.Tower;
                        break;
                    case 3580u:
                        p12s1Engrav3TowersLight = false;
                        p12s1Engrav3PlayerStates[slot] = P12S1Engrav3PlayerState.Tower;
                        break;
                    case 3583u:
                        p12s1Engrav3PlayerStates[slot] = P12S1Engrav3PlayerState.Plus;
                        break;
                    case 3584u:
                        p12s1Engrav3PlayerStates[slot] = P12S1Engrav3PlayerState.Cross;
                        break;
                }
            }
        }
        else
        {
            if ((onlyRule == null || onlyRule.Component == "EngravementOfSoulsTowers") && EwSavHas("EngravementOfSoulsTowers") && slot is >= 0 and < 64)
            {
                switch (status.Id)
                {
                    case 3576u: p12s1TowersLightForbidden &= ~(1UL << slot); break;
                    case 3577u: p12s1TowersDarkForbidden &= ~(1UL << slot); break;
                }
            }
        }
    }

    private void P12S1Icon(BozjaActor actor, uint icon)
    {
        if (EwSavHas("TrinityOfSouls"))
        {
            switch (icon)
            {
                case 423u: P12S1AddTrinitySubsequent(90f * MathConstants.DegToRad, false); break;
                case 424u: P12S1AddTrinitySubsequent(-90f * MathConstants.DegToRad, false); break;
                case 431u or 433u: P12S1AddTrinitySubsequent(90f * MathConstants.DegToRad, true); break;
                case 432u or 434u: P12S1AddTrinitySubsequent(-90f * MathConstants.DegToRad, true); break;
            }
        }
        if (EwSavHas("Palladion"))
        {
            var (target, partner) = icon switch
            {
                336u => (0, 2),
                337u => (1, 3),
                338u => (2, 0),
                339u => (3, 1),
                437u => (4, 6),
                438u => (5, 7),
                439u => (6, 4),
                440u => (7, 5),
                _ => (-1, -1),
            };
            if (target >= 0)
            {
                p12s1PalladionJumpTargets[target] = actor;
                p12s1PalladionPartners[partner] = actor;
                if (EwSavHas("PalladionStack"))
                    P12S1UpdatePalladionStack(P12S1CastFinishAt(0.3f));
                if (EwSavHas("PalladionWhiteFlame"))
                    P12S1UpdatePalladionWhiteFlameBaiters();
            }
        }
    }

    private void P12S1AddTrinitySubsequent(float offsetRad, bool last)
    {
        if (Primary == null) return;
        var rot = (!last && p12s1TrinityInvertMiddle) ? Primary.Actor.Rotation - offsetRad : Primary.Actor.Rotation + offsetRad;
        var baseAct = p12s1TrinityAoes.Count > 0 ? p12s1TrinityAoes[^1].Activation : default;
        p12s1TrinityAoes.Add((Primary.Actor.Position, rot, baseAct.AddSeconds(2.6f)));
        if (p12s1TrinityAoes.Count > 1 && MathF.Abs(P12S1NormalizeRad(p12s1TrinityAoes[^1].Rotation - p12s1TrinityAoes[^2].Rotation)) > 0.05f)
            p12s1TrinityMoves |= last ? 2u : 1u;
    }

    private static float P12S1NormalizeRad(float r)
    {
        while (r > MathF.PI) r -= MathF.Tau;
        while (r < -MathF.PI) r += MathF.Tau;
        return r;
    }

    private void P12S1Tether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule)
    {
        if (cancel) return;
        if ((onlyRule == null || onlyRule.Component == "EngravementOfSoulsTethers") && EwSavHas("EngravementOfSoulsTethers"))
        {
            var (type, tooClose) = tether.Id switch
            {
                233u => (1, true),
                234u => (2, true),
                250u => (1, false),
                251u => (2, false),
                _ => (0, false),
            };
            var slot = PartySlot(tether.Target);
            if (type != 0 && slot is >= 0 and < 8)
            {
                if (p12s1TetherStates[slot].Source == null)
                {
                    p12s1TetherStates[slot] = (source, type, tooClose);
                    p12s1TetherBaits.Add((source, slot));
                }
                else if (ReferenceEquals(p12s1TetherStates[slot].Source, source) && p12s1TetherStates[slot].Tether == type)
                {
                    p12s1TetherStates[slot].TooClose = tooClose;
                }
            }
        }
        if ((onlyRule == null || onlyRule.Component is "SuperchainTheory1" or "SuperchainTheory2A" or "SuperchainTheory2B") && p12s1SuperchainMode != 0)
        {
            p12s1SuperchainPending.Add(source);
        }
        if ((onlyRule == null || onlyRule.Component == "UnnaturalEnchainment") && EwSavHas("UnnaturalEnchainment") && tether.Id == 232u)
        {
            p12s1EnchainAoes.Add((SbExQuantized(source.Actor.Position), Now.AddSeconds(8.2d)));
        }
        if ((onlyRule == null || onlyRule.Component == "EngravementOfSouls3Hints") && EwSavHas("EngravementOfSouls3Hints"))
        {
            switch (tether.Id)
            {
                case 233u or 250u:
                    P12S1AssignEngrav3Tether(source, PartySlot(tether.Target), true);
                    break;
                case 234u or 251u:
                    P12S1AssignEngrav3Tether(source, PartySlot(tether.Target), false);
                    break;
                case 232u:
                    if (source.Actor.Position.Z < 90f)
                    {
                        p12s1Engrav3TopLeftSafe = source.Actor.Position.X > Center.X;
                        if (p12s1Engrav3Next < P12S1Engrav3Mechanic.FixedTowers)
                            p12s1Engrav3Next = P12S1Engrav3Mechanic.FixedTowers;
                    }
                    break;
            }
        }
    }

    private void P12S1AssignEngrav3Tether(BozjaActor source, int slot, bool light)
    {
        if (slot is < 0 or >= 8) return;
        var stayLeft = source.Actor.Position.X > Center.X;
        var stayTop = source.Actor.Position.Z > Center.Z;
        p12s1Engrav3PlayerStates[slot] = stayLeft
            ? (stayTop ? P12S1Engrav3PlayerState.TetherTL : P12S1Engrav3PlayerState.TetherBL)
            : (stayTop ? P12S1Engrav3PlayerState.TetherTR : P12S1Engrav3PlayerState.TetherBR);
        var lightStayLeft = stayLeft == light;
        p12s1Engrav3LeftTowerMatchTether = lightStayLeft == p12s1Engrav3TowersLight;
    }

    private bool StartP12S1(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "Glaukopis":
                if (spell.ActionId == 33532u)
                    p12s1GlaukopisTargetId = spell.TargetId;
                return true;
            case "TrinityOfSouls":
                bool? invert = spell.ActionId switch
                {
                    33505u or 33506u => false,
                    33511u or 33512u => true,
                    _ => null,
                };
                if (invert != null)
                {
                    p12s1TrinityAoes.Add((spell.Location, spell.Rotation ?? actor.Actor.Rotation, spell.FinishAt));
                    p12s1TrinityInvertMiddle = invert.Value;
                }
                return true;
            case "EngravementOfSoulsTowers":
                if (spell.ActionId is 33550u or 33551u)
                    P12S1AddTower(rule, actor, spell.Location, spell.ActionId == 33550u, true, spell.FinishAt);
                return true;
            case "Dialogos":
                var type = spell.ActionId switch
                {
                    33534u => 1,
                    33535u => 2,
                    _ => 0,
                };
                if (type != 0)
                {
                    p12s1DialogosType = type;
                    p12s1DialogosTankAct = spell.FinishAt.AddSeconds(0.2d);
                }
                return true;
            case "EngravementOfSouls3Shock":
                if (spell.ActionId == 33554u)
                {
                    var forbidden = spell.Location.Z switch
                    {
                        < 90f => ~p12s1Engrav3ShockPlusMask,
                        > 110f => ~p12s1Engrav3ShockCrossMask,
                        _ => ~p12s1Engrav3ShockTowersMask,
                    };
                    p12s1Engrav3ShockTowers.Add((SbExMakeCast(rule, actor, P12S1Circle3, spell.Location, 0f, default), forbidden));
                }
                return true;
            default:
                return true;
        }
    }

    private static readonly GeometryTemplate P12S1Circle3 = new CircleTemplate(3f);

    private void P12S1AddTower(BozjaRule rule, BozjaActor caster, Vector3 pos, bool isLight, bool realCast, DateTime act)
    {
        if (realCast != p12s1TowersStarted)
        {
            if (realCast)
            {
                p12s1TowersStarted = true;
                p12s1Towers.Clear();
            }
            else
            {
                return;
            }
        }
        var forbidden = p12s1TowersGlobalForbidden | (isLight ? p12s1TowersLightForbidden : p12s1TowersDarkForbidden);
        p12s1Towers.Add((SbExMakeCast(rule, caster, P12S1Circle3, pos, 0f, default), forbidden));
    }

    private bool FinishP12S1(BozjaRule rule, ReplayCast spell) => true;

    private void P12S1Effect(BozjaActor caster, uint action, ulong target, Vector3 position, IReadOnlyList<ulong>? targets)
    {
        if (EwSavHas("Glaukopis") && action is 33532u or 33533u)
        {
            p12s1GlaukopisTargetId = 0;
            if (++p12s1GlaukopisNumCasts < 2)
                p12s1GlaukopisTargetId = caster.Actor.TargetId;
        }
        if (EwSavHas("WhiteFlame") && action == 33520u)
        {
            if (targets != null)
                foreach (var tid in targets)
                {
                    var ts = PartySlot(tid);
                    if (ts is >= 0 and < 64) p12s1WhiteFlameForbidden |= 1UL << ts;
                }
            p12s1WhiteFlameSources.RemoveAll(p => P12S1AlmostEqualXZ(p.Actor.Position, caster.Actor.Position, 1f));
            ++p12s1WhiteFlameNumCasts;
        }
        if (EwSavHas("TrinityOfSouls") && action is >= 33505u and <= 33516u)
        {
            if (p12s1TrinityAoes.Count > 0) p12s1TrinityAoes.RemoveAt(0);
            ++p12s1TrinityNumCasts;
        }
        if (EwSavHas("EngravementOfSoulsTethers") && action is 33521u or 33522u)
        {
            ++p12s1TetherNumCasts;
            p12s1TetherBaits.RemoveAll(b => ReferenceEquals(b.Source, caster));
        }
        if (EwSavHas("EngravementOfSoulsTowers") && EwSavRule("EngravementOfSoulsTowers") is { } towerRule)
        {
            switch (action)
            {
                case 33548u: P12S1AddTower(towerRule, caster, caster.Actor.Position, true, false, default); break;
                case 33549u: P12S1AddTower(towerRule, caster, caster.Actor.Position, false, false, default); break;
                case 33550u or 33551u:
                    ++p12s1TowersNumCasts;
                    p12s1Towers.Clear();
                    break;
            }
        }
        if (EwSavHas("EngravementOfSouls1Spread") && action is 33548u or 33549u)
            p12s1Engrav1Spreads.Clear();
        if (EwSavHas("RayOfLight") && action == 33518u)
            ++p12s1RayOfLightNumCasts;
        if (p12s1SuperchainMode != 0)
        {
            var shape = action switch
            {
                33499u => P12S1SuperchainShape.Circle,
                33500u => P12S1SuperchainShape.Donut,
                33501u => P12S1SuperchainShape.Spread,
                33502u => P12S1SuperchainShape.Pairs,
                _ => P12S1SuperchainShape.Unknown,
            };
            if (shape != P12S1SuperchainShape.Unknown)
            {
                for (var i = 0; i < p12s1SuperchainChains.Count; ++i)
                {
                    var c = p12s1SuperchainChains[i];
                    var posOrigin = c.Origin.Actor.Position;
                    if (c.Shape == shape
                        && P12S1AlmostEqualXZ(posOrigin, caster.Actor.Position, 1f)
                        && P12S1AlmostEqualXZ(posOrigin, c.Moving.Actor.Position, 3f))
                    {
                        ++p12s1SuperchainNumCasts;
                        p12s1SuperchainChains.RemoveAt(i);
                        break;
                    }
                }
            }
        }
        if (EwSavHas("EngravementOfSouls2Lines") && action is 33544u or 33545u)
            ++p12s1Engrav2LinesNumCasts;
        if (EwSavHas("EngrameventOfSouls2Spread"))
        {
            var r = action switch
            {
                33548u or 33549u => 3f,
                33542u => 6f,
                _ => 0f,
            };
            if (r != 0f)
            {
                p12s1Engrav2Spreads.RemoveAll(s => s.Radius == r);
                ++p12s1Engrav2SpreadNumCasts;
            }
        }
        if (EwSavHas("Dialogos") && action is 33536u or 33537u or 33538u)
            ++p12s1DialogosNumCasts;
        if (EwSavHas("EngravementOfSouls3Shock") && action == 33554u)
            ++p12s1Engrav3ShockNumCasts;
        if (EwSavHas("EngravementOfSouls3Spread") && action is 33548u or 33549u)
            p12s1Engrav3Spreads.Clear();
        if (EwSavHas("UnnaturalEnchainment") && action == 33504u)
            ++p12s1EnchainNumCasts;
        if (EwSavHas("EngravementOfSouls3Hints"))
        {
            switch (action)
            {
                case 33554u:
                    if (p12s1Engrav3Next < P12S1Engrav3Mechanic.Tethers) p12s1Engrav3Next = P12S1Engrav3Mechanic.Tethers;
                    break;
                case 33521u or 33522u:
                    if (p12s1Engrav3Next < P12S1Engrav3Mechanic.CrossPlusBait) p12s1Engrav3Next = P12S1Engrav3Mechanic.CrossPlusBait;
                    break;
                case 33548u or 33549u:
                    if (p12s1Engrav3Next < P12S1Engrav3Mechanic.WhiteFlameBait) p12s1Engrav3Next = P12S1Engrav3Mechanic.WhiteFlameBait;
                    break;
                case 33520u:
                    if (p12s1Engrav3Next < P12S1Engrav3Mechanic.TowersResolve) p12s1Engrav3Next = P12S1Engrav3Mechanic.TowersResolve;
                    break;
                case 33550u or 33551u:
                    p12s1Engrav3Next = P12S1Engrav3Mechanic.Start;
                    break;
            }
        }
        if (EwSavHas("TheosCrossSaltire") && action is 33546u or 33547u)
            ++p12s1CrossSaltireNumCasts;
        if (EwSavHas("UltimaBlade") && action == 33524u)
            ++p12s1UltimaBladeNumCasts;
        if (EwSavHas("Palladion") && action is 33531u or 33519u)
            ++p12s1PalladionNumBaitsDone;
        if (EwSavHas("PalladionShockwave") && action == 33526u)
        {
            p12s1PalladionShockOrigin = position;
            p12s1PalladionShockAct = Now.AddSeconds(3d);
            ++p12s1PalladionShockNumCasts;
        }
        if (EwSavHas("PalladionStack") && action == 33526u)
        {
            ++p12s1PalladionStackNumCasts;
            P12S1UpdatePalladionStack(Now.AddSeconds(3d));
        }
        if (EwSavHas("PalladionVoidzone") && action == 33526u)
        {
            var voidPos = Actors.GetValueOrDefault(target)?.Actor.Position ?? position;
            p12s1PalladionVoidPredicted.Add((voidPos, Now.AddSeconds(0.9d)));
            ++p12s1PalladionVoidNumCasts;
        }
        if (EwSavHas("PalladionWhiteFlame") && action == 33519u)
        {
            ++p12s1PalladionWhiteFlameNumCasts;
            P12S1UpdatePalladionWhiteFlameBaiters();
        }
        if (EwSavHas("PalladionDestroyPlatforms") && action == 33529u)
            ++p12s1PalladionDestroyNumCasts;
        if (EwSavHas("Parthenos") && action == 33539u)
            ++p12s1ParthenosNumCasts;
    }

    private void P12S1UpdatePalladionStack(DateTime activation)
    {
        p12s1PalladionStacks.Clear();
        if (p12s1PalladionStackNumCasts < p12s1PalladionJumpTargets.Length
            && p12s1PalladionJumpTargets[p12s1PalladionStackNumCasts] is { } target)
        {
            ulong forbidden = 0;
            var partner = p12s1PalladionPartners[p12s1PalladionStackNumCasts];
            for (var i = 0; i < Party.Length; ++i)
            {
                if (Party[i].EntityId != (partner?.Actor.Id ?? 0) && Party[i].Slot is >= 0 and < 64)
                    forbidden |= 1UL << Party[i].Slot;
            }
            p12s1PalladionStacks.Add(new(target, 6f, activation, 2, int.MaxValue, forbidden));
        }
    }

    private void P12S1UpdatePalladionWhiteFlameBaiters()
    {
        p12s1PalladionWhiteFlameForbidden = 0;
        if (p12s1PalladionWhiteFlameNumCasts < 4)
        {
            var (b1, b2) = p12s1PalladionWhiteFlameNumCasts switch
            {
                0 => (4, 6),
                1 => (5, 7),
                2 => (0, 2),
                _ => (1, 3),
            };
            var j1 = p12s1PalladionJumpTargets[b1];
            var j2 = p12s1PalladionJumpTargets[b2];
            for (var i = 0; i < Party.Length; ++i)
            {
                var p = Actors.GetValueOrDefault(Party[i].EntityId);
                if (!ReferenceEquals(p, j1) && !ReferenceEquals(p, j2) && Party[i].Slot is >= 0 and < 64)
                    p12s1PalladionWhiteFlameForbidden |= 1UL << Party[i].Slot;
            }
        }
    }

    private BozjaActor? P12S1GlaukopisTarget() => Actors.GetValueOrDefault(p12s1GlaukopisTargetId);

    private IEnumerable<EwExBait> P12S1WhiteFlameActiveBaits()
    {
        if (!p12s1WhiteFlameEnabled) yield break;
        var limit = Math.Min(2, p12s1WhiteFlameSources.Count);
        for (var i = 0; i < limit; ++i)
        {
            var s = p12s1WhiteFlameSources[i];
            if (s.Destroyed) continue;
            var count = 0;
            foreach (var (slot, t) in SbExLivingParty().OrderBy(p => DistanceSquared(p.Actor.Actor.Position, s.Actor.Position)).ThenBy(p => p.Slot))
            {
                if (count++ >= 2) break;
                yield return new(s, t, P12S1WhiteFlameRect, default);
            }
        }
    }

    private IEnumerable<EwExBait> P12S1TetherActiveBaits()
    {
        for (var i = 0; i < p12s1TetherBaits.Count; ++i)
        {
            var (src, slot) = p12s1TetherBaits[i];
            var target = Party.FirstOrDefault(p => p.Slot == slot) is { } m ? Actors.GetValueOrDefault(m.EntityId) : null;
            if (target != null && !src.Destroyed)
                yield return new(src, target, P12S1TetherRect, default);
        }
    }

    private IEnumerable<P12S1SuperchainEntry> P12S1ImminentSuperchains()
    {
        if (p12s1SuperchainChains.Count == 0) yield break;
        var threshold = p12s1SuperchainChains[0].Activation.AddSeconds(1d);
        for (var i = 0; i < p12s1SuperchainChains.Count; ++i)
        {
            var c = p12s1SuperchainChains[i];
            if (c.Activation < threshold)
                yield return c;
            else
                break;
        }
    }

    private IEnumerable<(BozjaActor Source, BozjaActor Target)> P12S1PalladionWhiteFlameBaits()
    {
        if (Primary == null || p12s1PalladionNumBaitsDone >= p12s1PalladionNumBaitsAssigned
            || (p12s1PalladionBaitOrder & (1u << p12s1PalladionNumBaitsDone)) == 0u)
            yield break;
        var count = 0;
        foreach (var (slot, t) in SbExLivingParty().OrderBy(p => DistanceSquared(p.Actor.Actor.Position, Center)).ThenBy(p => p.Slot))
        {
            if (count++ >= 2) break;
            yield return (Primary, t);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P12S1TowerOutlines(
        BozjaActor viewer, IReadOnlyList<(BozjaCast Cast, ulong Forbidden)> towers)
    {
        var slot = SbExSlot(viewer);
        var living = SbExLivingParty(true).ToArray();
        for (var i = 0; i < towers.Count; ++i)
        {
            var (cast, forbidden) = towers[i];
            if (slot >= 0 && slot < 64 && (forbidden & (1UL << slot)) != 0ul)
                continue;
            var inside = cast.Contains(viewer.Actor.Position);
            var numInside = living.Count(p => cast.Contains(p.Actor.Actor.Position));
            if (numInside < 1 || (inside && numInside <= 1))
                yield return (cast, true, false);
            else if (inside && numInside > 1)
                yield return (cast, false, false);
        }
    }

    private IEnumerable<BozjaAoe> P12S1TowerVisible(
        BozjaActor viewer, IReadOnlyList<(BozjaCast Cast, ulong Forbidden)> towers)
    {
        var slot = SbExSlot(viewer);
        var living = SbExLivingParty(true).ToArray();
        for (var i = 0; i < towers.Count; ++i)
        {
            var (cast, forbidden) = towers[i];
            var isForbidden = slot >= 0 && slot < 64 && (forbidden & (1UL << slot)) != 0ul;
            if (isForbidden || (!cast.Contains(viewer.Actor.Position) && living.Count(p => cast.Contains(p.Actor.Actor.Position)) >= 1))
                yield return new(cast, false, true);
        }
    }

    private IEnumerable<BozjaHint> P12S1TowerHints(
        BozjaActor viewer, IReadOnlyList<(BozjaCast Cast, ulong Forbidden)> towers)
    {
        if (towers.Count == 0) yield break;
        var slot = SbExSlot(viewer);
        var living = SbExLivingParty(true).ToArray();
        var gtfo = false;
        var soak = false;
        for (var i = 0; i < towers.Count; ++i)
        {
            var (cast, forbidden) = towers[i];
            if (!cast.Contains(viewer.Actor.Position)) continue;
            var isForbidden = slot >= 0 && slot < 64 && (forbidden & (1UL << slot)) != 0ul;
            if (isForbidden || living.Count(p => cast.Contains(p.Actor.Actor.Position)) > 1)
            {
                gtfo = true;
                break;
            }
            soak = true;
        }
        if (gtfo)
            yield return new("GTFO from tower!", true);
        else if (soak)
            yield return new("Soak the tower!", false);
        else
        {
            var anyMissing = towers.Any(t => living.Count(p => t.Cast.Contains(p.Actor.Actor.Position)) < 1);
            if (anyMissing && towers.Any(t => slot < 0 || slot >= 64 || (t.Forbidden & (1UL << slot)) == 0ul))
                yield return new("Soak the tower!", true);
        }
    }

    private IEnumerable<BozjaZone> P12S1TowerNavigation(
        BozjaActor viewer, BozjaRule rule, IReadOnlyList<(BozjaCast Cast, ulong Forbidden)> towers, string keyPrefix)
    {
        if (towers.Count == 0) yield break;
        var slot = SbExSlot(viewer);
        var living = SbExLivingParty().ToArray();
        var inTower = false;
        for (var i = 0; i < towers.Count; ++i)
        {
            var (cast, _) = towers[i];
            var num = living.Count(p => cast.Contains(p.Actor.Actor.Position));
            if (cast.Contains(viewer.Actor.Position) && num == 1)
            {
                inTower = true;
                break;
            }
        }
        var missingSoakers = !inTower && towers.Any(t => living.Count(p => t.Cast.Contains(p.Actor.Actor.Position)) < 1);
        var join = new List<Vector3>();
        var avoid = new List<BozjaCast>();
        for (var i = 0; i < towers.Count; ++i)
        {
            var (cast, forbidden) = towers[i];
            var inside = cast.Contains(viewer.Actor.Position);
            var num = living.Count(p => cast.Contains(p.Actor.Actor.Position));
            var forbiddenSlot = slot >= 0 && slot < 64 && (forbidden & (1UL << slot)) != 0ul;
            if (!forbiddenSlot && (num < 1 || (inside && num == 1)))
                join.Add(cast.Origin);
            else if (forbiddenSlot || num > 1 || (!inside && num == 1))
                avoid.Add(cast);
        }
        if ((avoid.Count == 0 || inTower || missingSoakers) && join.Count > 0)
            yield return new($"{keyPrefix}/join", rule.Component, towers[0].Cast.Activation, null, default, 0f, [.. join], JoinRadius: 3f);
        else if (avoid.Count > 0 && !inTower)
            for (var i = 0; i < avoid.Count; ++i)
                yield return new($"{keyPrefix}/avoid/{i}", rule.Component, towers[0].Cast.Activation, avoid[i].Shape, avoid[i].Origin, 0f);
    }

    private Vector3 P12S1Engrav1SafeSpot(int slot)
    {
        if (slot is < 0 or >= 8) return default;
        if (p12s1Engrav1States[slot].CachedSafespot == default && p12s1Engrav1States[slot].Debuff != 0 && p12s1TetherBaits.Count == 4)
        {
            Vector3[] offsets = [new(+1f, 0f, -1f), new(+1f, 0f, +1f), new(-1f, 0f, +1f), new(-1f, 0f, -1f)];
            var relevantTether = p12s1Engrav1States[slot].Debuff == 1 ? 2 : 1;
            var expected = new List<(Vector3 Pos, bool Match)>(4);
            for (var i = 0; i < 8; ++i)
            {
                var st = p12s1TetherStates[i];
                if (st.Source != null)
                    expected.Add((st.Source.Actor.Position + 40f * EwSavSinCos(st.Source.Actor.Rotation), st.Tether == relevantTether));
            }
            var isSupport = Party.FirstOrDefault(p => p.Slot == slot) is { } sm && Actors.GetValueOrDefault(sm.EntityId) is { } pActor && P12S1IsSupport(pActor);
            var ordered = isSupport ? offsets.AsEnumerable() : offsets.AsEnumerable().Reverse();
            foreach (var d in ordered)
            {
                var p = Center + 7f * d;
                var best = expected.MinBy(ep => DistanceSquared(ep.Pos, p));
                if (best.Match)
                {
                    p12s1Engrav1States[slot].CachedSafespot = p;
                    break;
                }
            }
        }
        return p12s1Engrav1States[slot].CachedSafespot;
    }

    private List<List<Vector3>> P12S1Engrav3PositionHints(int slot)
    {
        var dirs = new List<List<Vector3>>();
        if (slot is < 0 or >= 8 || p12s1Engrav3Next == P12S1Engrav3Mechanic.Start)
            return dirs;
        switch (p12s1Engrav3PlayerStates[slot])
        {
            case P12S1Engrav3PlayerState.Tower:
                dirs.Add(P12S1Engrav3HintsTower(true));
                dirs.Add(P12S1Engrav3HintsTower(false));
                break;
            case P12S1Engrav3PlayerState.Plus:
                dirs.Add(P12S1Engrav3HintsPlusCross(true));
                break;
            case P12S1Engrav3PlayerState.Cross:
                dirs.Add(P12S1Engrav3HintsPlusCross(false));
                break;
            case P12S1Engrav3PlayerState.TetherTL:
                dirs.Add(P12S1Engrav3HintsTether(true, true));
                break;
            case P12S1Engrav3PlayerState.TetherBL:
                dirs.Add(P12S1Engrav3HintsTether(false, true));
                break;
            case P12S1Engrav3PlayerState.TetherTR:
                dirs.Add(P12S1Engrav3HintsTether(true, false));
                break;
            case P12S1Engrav3PlayerState.TetherBR:
                dirs.Add(P12S1Engrav3HintsTether(false, false));
                break;
        }
        return dirs;
    }

    private List<Vector3> P12S1Engrav3HintsTower(bool left)
    {
        var dirs = new List<Vector3>(2);
        if (p12s1Engrav3Next <= P12S1Engrav3Mechanic.FixedTowers)
            dirs.Add(new(left ? -16f : 16f, 0f, left == p12s1Engrav3TopLeftSafe ? 5f : -5f));
        if (p12s1Engrav3Next <= P12S1Engrav3Mechanic.TowersBait)
        {
            if (p12s1Engrav3LeftTowerMatchTether == left)
                dirs.Add(new(left ? -1f : 1f, 0f, left == p12s1Engrav3TopLeftSafe ? 1f : -1f));
            else
                dirs.Add(new(left ? -12f : 12f, 0f, left == p12s1Engrav3TopLeftSafe ? 5f : -5f));
        }
        return dirs;
    }

    private List<Vector3> P12S1Engrav3HintsPlusCross(bool plus)
    {
        var left = p12s1Engrav3TopLeftSafe == plus;
        var dirs = new List<Vector3>(3);
        if (p12s1Engrav3Next <= P12S1Engrav3Mechanic.FixedTowers)
            dirs.Add(new(left ? -16f : 16f, 0f, plus ? -15f : 15f));
        if (p12s1Engrav3Next <= P12S1Engrav3Mechanic.CrossPlusBait)
            dirs.Add(new((left ? -1f : 1f) * (plus ? 19f : 1f), 0f, plus ? -19f : 19f));
        if (p12s1Engrav3Next <= P12S1Engrav3Mechanic.WhiteFlameBait)
            dirs.Add(new(left ? -10f : 10f, 0f, plus ? -11f : 15f));
        return dirs;
    }

    private List<Vector3> P12S1Engrav3HintsTether(bool top, bool left)
    {
        var centerZ = left == p12s1Engrav3TopLeftSafe ? 5f : -5f;
        var offZ = centerZ + (top ? -4f : 4f);
        var horiz = MathF.Abs(offZ) < 5f;
        var dirs = new List<Vector3>(3);
        if (p12s1Engrav3Next <= P12S1Engrav3Mechanic.Tethers)
            dirs.Add(new((left ? -1f : 1f) * (horiz ? 10f : 8f), 0f, offZ));
        var baitFlames = p12s1Engrav3LeftTowerMatchTether == left;
        if (p12s1Engrav3Next <= P12S1Engrav3Mechanic.WhiteFlameBait && baitFlames)
            dirs.Add(new((left ? -1f : 1f) * (horiz ? 10f : 1f), 0f, offZ));
        if (p12s1Engrav3Next <= P12S1Engrav3Mechanic.TowersResolve && !baitFlames)
            dirs.Add(horiz ? new(left ? -1f : 1f, 0f, offZ) : new(left ? -12f : 12f, 0f, centerZ));
        return dirs;
    }

    private IEnumerable<BozjaAoe> P12S1Visible(BozjaActor viewer, BozjaRule rule)
    {
        if (Primary == null) yield break;
        switch (rule.Component)
        {
            case "Glaukopis":
                if (P12S1GlaukopisTarget() is { } gt && !ReferenceEquals(gt, viewer))
                    yield return new(SbExMakeCast(rule, Primary, P12S1GlaukopisRect, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, gt.Actor.Position), default), false, true);
                yield break;
            case "WhiteFlame":
                foreach (var a in EwExBaitVisible(viewer, rule, P12S1WhiteFlameActiveBaits(), false)) yield return a;
                yield break;
            case "TrinityOfSouls":
                if (p12s1TrinityAoes.Count > 0)
                    yield return new(SbExMakeCast(rule, Primary, P12S1TrinityCone, p12s1TrinityAoes[0].Origin, p12s1TrinityAoes[0].Rotation, p12s1TrinityAoes[0].Activation), false, true);
                yield break;
            case "EngravementOfSoulsTethers":
                foreach (var a in EwExBaitVisible(viewer, rule, P12S1TetherActiveBaits(), false)) yield return a;
                yield break;
            case "EngravementOfSoulsTowers":
                foreach (var a in P12S1TowerVisible(viewer, p12s1Towers)) yield return a;
                yield break;
            case "SuperchainTheory1":
            case "SuperchainTheory2A":
            case "SuperchainTheory2B":
            {
                var living = SbExLivingParty().ToArray();
                var chains = P12S1ImminentSuperchains().ToArray();
                for (var i = 0; i < chains.Length; ++i)
                {
                    var c = p12s1SuperchainChains[i];
                    switch (c.Shape)
                    {
                        case P12S1SuperchainShape.Circle:
                            yield return new(SbExMakeCast(rule, c.Origin, P12S1Circle7, c.Origin.Actor.Position, c.Origin.Actor.Rotation, c.Activation), false, true);
                            break;
                        case P12S1SuperchainShape.Donut:
                            yield return new(SbExMakeCast(rule, c.Origin, P12S1Donut6_70, c.Origin.Actor.Position, c.Origin.Actor.Rotation, c.Activation), false, true);
                            break;
                        case P12S1SuperchainShape.Spread:
                            for (var j = 0; j < living.Length; ++j)
                            {
                                var p = living[j].Actor;
                                if (ReferenceEquals(p, viewer)) continue;
                                yield return new(SbExMakeCast(rule, c.Origin, P12S1SpreadCone, c.Origin.Actor.Position, EwSavAngle(c.Origin.Actor.Position, p.Actor.Position), default), false, true);
                            }
                            break;
                        case P12S1SuperchainShape.Pairs:
                            var pcSup = P12S1IsSupport(viewer);
                            for (var j = 0; j < living.Length; ++j)
                            {
                                var p = living[j].Actor;
                                if (!ReferenceEquals(p, viewer) && P12S1IsSupport(p) == pcSup)
                                    yield return new(SbExMakeCast(rule, c.Origin, P12S1PairCone, c.Origin.Actor.Position, EwSavAngle(c.Origin.Actor.Position, p.Actor.Position), default), false, true);
                            }
                            break;
                    }
                }
                yield break;
            }
            case "EngravementOfSouls3Shock":
                foreach (var a in P12S1TowerVisible(viewer, p12s1Engrav3ShockTowers)) yield return a;
                yield break;
            case "UnnaturalEnchainment":
                foreach (var a in p12s1EnchainAoes)
                    yield return new(SbExMakeCast(rule, Primary, P12S1EnchainRect, a.Origin, 0f, a.Activation), false, true);
                yield break;
            case "PalladionShockwave":
                if (p12s1PalladionShockNumCasts < p12s1PalladionJumpTargets.Length
                    && p12s1PalladionJumpTargets[p12s1PalladionShockNumCasts] is { } shockTarget
                    && !ReferenceEquals(viewer, shockTarget)
                    && !ReferenceEquals(viewer, p12s1PalladionPartners[p12s1PalladionShockNumCasts]))
                {
                    var qPos = SbExQuantized(shockTarget.Actor.Position);
                    var delta = qPos - p12s1PalladionShockOrigin;
                    var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                    if (len > 0.001f)
                        yield return new(SbExMakeCast(rule, Primary, RayRectangleTemplate.Symmetric(4f, len), p12s1PalladionShockOrigin, EwSavAngle(p12s1PalladionShockOrigin, qPos), p12s1PalladionShockAct), false, true);
                }
                yield break;
            case "PalladionVoidzone":
                for (var i = 0; i < p12s1PalladionVoidPredicted.Count; ++i)
                    yield return new(SbExMakeCast(rule, Primary, P12S1Circle6, p12s1PalladionVoidPredicted[i].Pos, 0f, p12s1PalladionVoidPredicted[i].Time), false, true);
                foreach (var vz in P12S1PalladionVoidzones())
                    yield return new(SbExMakeCast(rule, vz, P12S1Circle6, SbExQuantized(vz.Actor.Position), 0f, default), false, true);
                yield break;
            case "PalladionClearCut":
                if (p12s1PalladionNumBaitsDone < p12s1PalladionNumBaitsAssigned
                    && (p12s1PalladionBaitOrder & (1u << p12s1PalladionNumBaitsDone)) == 0u)
                    yield return new(SbExMakeCast(rule, Primary, P12S1Circle4, Center, 0f, default), false, true);
                yield break;
            case "PalladionWhiteFlame":
                foreach (var (src, target) in P12S1PalladionWhiteFlameBaits())
                    if (!ReferenceEquals(target, viewer))
                        yield return new(SbExMakeCast(rule, src, P12S1WhiteFlameRect, Center, EwSavAngle(Center, target.Actor.Position), default), false, true);
                yield break;
            case "PalladionDestroyPlatforms":
                yield return new(SbExMakeCast(rule, Primary, P12S1DestroyPlatformsRect, Center, 0f, default), false, true);
                yield break;
        }
    }

    private IEnumerable<BozjaHint> P12S1Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "Glaukopis":
                if (Primary != null && P12S1GlaukopisTarget() is { } gt)
                {
                    if (Primary.Actor.TargetId == gt.Actor.Id && EwSavRole(viewer) == 1)
                        yield return new(Primary.Actor.TargetId != viewer.Actor.Id ? "Taunt!" : "Pass aggro!", true);
                    var baits = new EwExBait[] { new(Primary, gt, P12S1GlaukopisRect, default) };
                    foreach (var h in EwExBaitHints(viewer, baits, false, 0ul)) yield return h;
                }
                yield break;
            case "WhiteFlame":
                foreach (var h in EwExBaitHints(viewer, P12S1WhiteFlameActiveBaits(), false, p12s1WhiteFlameForbidden)) yield return h;
                yield break;
            case "EngravementOfSoulsTethers":
                foreach (var h in EwExBaitHints(viewer, P12S1TetherActiveBaits(), false, 0ul)) yield return h;
                if (slot is >= 0 and < 8 && p12s1TetherStates[slot].TooClose)
                    yield return new("Stretch the tether!", true);
                yield break;
            case "EngravementOfSoulsTowers":
                foreach (var h in P12S1TowerHints(viewer, p12s1Towers)) yield return h;
                yield break;
            case "EngravementOfSouls1Spread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p12s1Engrav1Spreads)) yield return h;
                yield break;
            case "SuperchainTheory1":
            case "SuperchainTheory2A":
            case "SuperchainTheory2B":
            {
                var living = SbExLivingParty().ToArray();
                var chains = P12S1ImminentSuperchains().ToArray();
                for (var i = 0; i < chains.Length; ++i)
                {
                    var c = p12s1SuperchainChains[i];
                    var posOrigin = c.Origin.Actor.Position;
                    switch (c.Shape)
                    {
                        case P12S1SuperchainShape.Circle:
                            if (SbExInCircle(viewer.Actor.Position, posOrigin, 7f))
                                yield return new("GTFO from aoe!", true);
                            break;
                        case P12S1SuperchainShape.Donut:
                        {
                            var dSq = DistanceSquared(viewer.Actor.Position, posOrigin);
                            if (dSq >= 36f && dSq <= 4900f)
                                yield return new("GTFO from aoe!", true);
                            break;
                        }
                        case P12S1SuperchainShape.Spread:
                        {
                            var anyInside = false;
                            var angle = EwSavAngle(posOrigin, viewer.Actor.Position);
                            for (var j = 0; j < living.Length; ++j)
                            {
                                var p = living[j].Actor;
                                if (ReferenceEquals(p, viewer)) continue;
                                if (SbExConeCheck(p.Actor.Position, posOrigin, 100f, angle, 15f * MathConstants.DegToRad))
                                {
                                    anyInside = true;
                                    break;
                                }
                            }
                            yield return new("Spread!", anyInside);
                            break;
                        }
                        case P12S1SuperchainShape.Pairs:
                        {
                            var actorSup = P12S1IsSupport(viewer);
                            int sameRole = 0, diffRole = 0;
                            var angle = EwSavAngle(posOrigin, viewer.Actor.Position);
                            for (var j = 0; j < living.Length; ++j)
                            {
                                var p = living[j].Actor;
                                if (ReferenceEquals(p, viewer)) continue;
                                if (SbExConeCheck(p.Actor.Position, posOrigin, 100f, angle, 15f * MathConstants.DegToRad))
                                {
                                    if (P12S1IsSupport(p) == actorSup) ++sameRole;
                                    else ++diffRole;
                                }
                            }
                            yield return new("Stack in pairs!", sameRole != 0 || diffRole != 1);
                            break;
                        }
                    }
                }
                yield break;
            }
            case "EngravementOfSouls2Lines":
                if (Primary != null && slot is >= 0 and < 64)
                {
                    var dark = (p12s1Engrav2DarkCamp & (1UL << slot)) != 0ul;
                    var light = (p12s1Engrav2LightCamp & (1UL << slot)) != 0ul;
                    var inLightRay = p12s1Engrav2LightRay != null && P12S1InRayRect(viewer.Actor.Position, Primary.Actor.Position, p12s1Engrav2LightRay.Actor.Position);
                    if (inLightRay != dark)
                        yield return new(dark ? "Go to dark camp" : "GTFO from dark camp", true);
                    var inDarkRay = p12s1Engrav2DarkRay != null && P12S1InRayRect(viewer.Actor.Position, Primary.Actor.Position, p12s1Engrav2DarkRay.Actor.Position);
                    if (inDarkRay != light)
                        yield return new(light ? "Go to light camp" : "GTFO from light camp", true);
                }
                yield break;
            case "EngrameventOfSouls2Spread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p12s1Engrav2Spreads)) yield return h;
                yield break;
            case "Dialogos":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p12s1DialogosStacks, p12s1DialogosSpreads)) yield return h;
                if (p12s1DialogosSpreads.Count > 0 && EwSavRole(p12s1DialogosSpreads[0].Target) != 1)
                {
                    if (ReferenceEquals(p12s1DialogosSpreads[0].Target, viewer))
                        yield return new(p12s1DialogosType == 1 ? "Move closer!" : "Move farther!", true);
                    else if (EwSavRole(viewer) == 1)
                        yield return new(p12s1DialogosType == 1 ? "Move farther!" : "Move closer!", true);
                }
                yield break;
            case "EngravementOfSouls3Shock":
                foreach (var h in P12S1TowerHints(viewer, p12s1Engrav3ShockTowers)) yield return h;
                yield break;
            case "EngravementOfSouls3Spread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p12s1Engrav3Spreads)) yield return h;
                yield break;
            case "Palladion":
            {
                var order = Array.FindIndex(p12s1PalladionJumpTargets, x => ReferenceEquals(x, viewer));
                if (order >= 0)
                    yield return new($"Order: {order + 1}", false);
                yield break;
            }
            case "PalladionShockwave":
                foreach (var a in P12S1Visible(viewer, rule))
                    if (a.Risky && a.Cast.Contains(viewer.Actor.Position))
                    {
                        yield return new("GTFO from aoe!", true);
                        break;
                    }
                if (p12s1PalladionShockNumCasts < p12s1PalladionJumpTargets.Length
                    && p12s1PalladionJumpTargets[p12s1PalladionShockNumCasts] is { } st
                    && (ReferenceEquals(st, viewer) || ReferenceEquals(st, p12s1PalladionPartners[p12s1PalladionShockNumCasts]))
                    && SbExInCircle(viewer.Actor.Position, p12s1PalladionShockOrigin, 23f))
                    yield return new("Too close!", true);
                yield break;
            case "PalladionStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p12s1PalladionStacks, [])) yield return h;
                yield break;
            case "PalladionWhiteFlame":
            {
                var baits = P12S1PalladionWhiteFlameBaits().ToArray();
                var isForbidden = slot is >= 0 and < 64 && (p12s1PalladionWhiteFlameForbidden & (1UL << slot)) != 0ul;
                if (p12s1PalladionWhiteFlameNumCasts < 4 && !isForbidden)
                    yield return new("Bait next aoe", baits.Length != 0 && !baits.Any(b => ReferenceEquals(b.Target, viewer)));
                if (baits.Length == 0)
                    yield break;
                if (isForbidden)
                {
                    if (baits.Any(b => ReferenceEquals(b.Target, viewer)))
                        yield return new("Avoid baiting!", true);
                }
                else
                {
                    var anySelf = false;
                    foreach (var (_, t) in baits)
                    {
                        if (!ReferenceEquals(t, viewer)) continue;
                        var rot = EwSavAngle(Center, t.Actor.Position);
                        var (sin, cos) = EwExDir(rot);
                        if (SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExRectCheck(p.Actor.Actor.Position, Center, sin, cos, 100f, 0f, 2f)))
                        {
                            anySelf = true;
                            break;
                        }
                    }
                    if (anySelf) yield return new("Bait away from raid!", true);
                }
                foreach (var (_, t) in baits)
                {
                    if (ReferenceEquals(t, viewer)) continue;
                    var rot = EwSavAngle(Center, t.Actor.Position);
                    var (sin, cos) = EwExDir(rot);
                    if (SbExRectCheck(viewer.Actor.Position, Center, sin, cos, 100f, 0f, 2f))
                    {
                        yield return new("GTFO from baited aoe!", true);
                        break;
                    }
                }
                yield break;
            }
        }
    }

    private bool P12S1InRayRect(Vector3 pos, Vector3 origin, Vector3 target)
    {
        var (sin, cos) = EwExDir(EwSavAngle(origin, target));
        return SbExRectCheck(pos, origin, sin, cos, 100f, 0f, 3f);
    }

    private IEnumerable<string> P12S1GlobalHints(BozjaRule rule)
    {
        if (rule.Component == "TrinityOfSouls" && (p12s1TrinityAoes.Count == 3 || p12s1TrinityNumCasts > 0))
        {
            var hint = p12s1TrinityMoves switch
            {
                0u => "stay",
                1u => "move after first",
                2u => "move before last",
                _ => "move twice",
            };
            yield return $"Trinity: {hint}";
        }
        else if (rule.Component == "Dialogos" && p12s1DialogosType != 0 && p12s1DialogosNumCasts < 2)
        {
            yield return p12s1DialogosType == 1 ? "Tank out, party in" : "Tank in, party out";
        }
    }

    private IEnumerable<BozjaZone> P12S1Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (Primary == null) yield break;
        switch (rule.Component)
        {
            case "Glaukopis":
                if (P12S1GlaukopisTarget() is { } gt)
                    foreach (var z in P12S1BaitRectNavigation(viewer, rule, [new(Primary, gt, P12S1GlaukopisRect, default)])) yield return z;
                yield break;
            case "WhiteFlame":
                foreach (var z in P12S1BaitRectNavigation(viewer, rule, P12S1WhiteFlameActiveBaits())) yield return z;
                yield break;
            case "TrinityOfSouls":
                if (p12s1TrinityAoes.Count > 0)
                    yield return new("p12s1/trinity/0", rule.Component, p12s1TrinityAoes[0].Activation, P12S1TrinityCone, p12s1TrinityAoes[0].Origin, p12s1TrinityAoes[0].Rotation);
                yield break;
            case "EngravementOfSoulsTethers":
                foreach (var z in P12S1BaitRectNavigation(viewer, rule, P12S1TetherActiveBaits())) yield return z;
                yield break;
            case "EngravementOfSoulsTowers":
                foreach (var z in P12S1TowerNavigation(viewer, rule, p12s1Towers, "p12s1/engrav1/towers")) yield return z;
                yield break;
            case "EngravementOfSouls1Spread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], p12s1Engrav1Spreads)) yield return z;
                yield break;
            case "EngrameventOfSouls2Spread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], p12s1Engrav2Spreads)) yield return z;
                yield break;
            case "Dialogos":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p12s1DialogosStacks, p12s1DialogosSpreads)) yield return z;
                yield break;
            case "EngravementOfSouls3Shock":
                foreach (var z in P12S1TowerNavigation(viewer, rule, p12s1Engrav3ShockTowers, "p12s1/engrav3/shock")) yield return z;
                yield break;
            case "EngravementOfSouls3Spread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], p12s1Engrav3Spreads)) yield return z;
                yield break;
            case "UnnaturalEnchainment":
                for (var i = 0; i < p12s1EnchainAoes.Count; ++i)
                    yield return new($"p12s1/enchain/{i}", rule.Component, p12s1EnchainAoes[i].Activation, P12S1EnchainRect, p12s1EnchainAoes[i].Origin, 0f);
                yield break;
            case "PalladionShockwave":
                foreach (var a in P12S1Visible(viewer, rule))
                    if (a.Risky)
                        yield return new("p12s1/palladion/shock", rule.Component, a.Cast.Activation, a.Cast.Shape, a.Cast.Origin, a.Cast.Rotation);
                yield break;
            case "PalladionStack":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p12s1PalladionStacks, [])) yield return z;
                yield break;
            case "PalladionVoidzone":
            {
                var idx = 0;
                foreach (var a in P12S1Visible(viewer, rule))
                    yield return new($"p12s1/palladion/void/{idx++}", rule.Component, a.Cast.Activation, P12S1Circle6, a.Cast.Origin, 0f);
                yield break;
            }
            case "PalladionClearCut":
                if (p12s1PalladionNumBaitsDone < p12s1PalladionNumBaitsAssigned
                    && (p12s1PalladionBaitOrder & (1u << p12s1PalladionNumBaitsDone)) == 0u)
                    yield return new("p12s1/palladion/clearcut", rule.Component, default, P12S1Circle4, Center, 0f);
                yield break;
            case "PalladionWhiteFlame":
            {
                var living = SbExLivingParty().ToArray();
                var i = 0;
                foreach (var (_, t) in P12S1PalladionWhiteFlameBaits())
                {
                    if (!ReferenceEquals(t, viewer))
                    {
                        yield return new($"p12s1/pwf/{i}", rule.Component, default, P12S1WhiteFlameRect, Center, EwSavAngle(Center, t.Actor.Position));
                    }
                    else
                    {
                        foreach (var (_, a) in living)
                        {
                            if (ReferenceEquals(a, viewer)) continue;
                            var dx = a.Actor.Position.X - Center.X;
                            var dz = a.Actor.Position.Z - Center.Z;
                            var dist = MathF.Sqrt(dx * dx + dz * dz);
                            var halfAngle = dist > 2f ? (float)Math.Asin(2f / dist) : MathF.PI * 0.5f;
                            yield return new($"p12s1/pwf/self/{i}/{a.BirthOrder}", rule.Component, default,
                                new SbExConeSdfTemplate(Center, 100f, (float)Math.Atan2(dx, dz), halfAngle), Center, 0f);
                        }
                    }
                    ++i;
                }
                yield break;
            }
            case "PalladionDestroyPlatforms":
                yield return new("p12s1/palladion/destroy", rule.Component, default, P12S1DestroyPlatformsRect, Center, 0f);
                yield break;
        }
    }

    private IEnumerable<BozjaZone> P12S1BaitRectNavigation(
        BozjaActor viewer, BozjaRule rule, IEnumerable<EwExBait> baits)
    {
        var living = SbExLivingParty().ToArray();
        var i = 0;
        foreach (var b in baits)
        {
            if (b.Source.Actor.Dead) continue;
            var sPos = b.Source.Actor.Position with { Y = 0f };
            if (!ReferenceEquals(b.Target, viewer))
            {
                var rot = !ReferenceEquals(b.Source, b.Target)
                    ? (float)Math.Atan2(b.Target.Actor.Position.X - sPos.X, b.Target.Actor.Position.Z - sPos.Z)
                    : b.Source.Actor.Rotation;
                yield return new($"p12s1/{rule.Component}/bait/{i}", rule.Component, b.Activation, b.Shape, sPos, rot);
            }
            else if (!ReferenceEquals(b.Source, b.Target) && b.Shape is RayRectangleTemplate ray)
            {
                var hw = (ray.MaxLocalX - ray.MinLocalX) * 0.5f;
                foreach (var (_, a) in living)
                {
                    if (ReferenceEquals(a, viewer)) continue;
                    var dx = a.Actor.Position.X - sPos.X;
                    var dz = a.Actor.Position.Z - sPos.Z;
                    var dist = MathF.Sqrt(dx * dx + dz * dz);
                    var halfAngle = (float)Math.Asin(hw / dist);
                    yield return new($"p12s1/{rule.Component}/self/{i}/{a.BirthOrder}", rule.Component, b.Activation,
                        new SbExConeSdfTemplate(sPos, 100f, (float)Math.Atan2(dx, dz), halfAngle), sPos, 0f);
                }
            }
            ++i;
        }
    }

    private IEnumerable<BozjaDamage> P12S1Damage(BozjaRule rule) => rule.Component switch
    {
        "EngravementOfSoulsTowers" => EwSavTowerDamage(p12s1Towers),
        "EngrameventOfSouls2Spread" => EwExUniformStackSpreadDamage([], p12s1Engrav2Spreads),
        "Dialogos" => EwExUniformStackSpreadDamage(p12s1DialogosStacks, p12s1DialogosSpreads),
        "EngravementOfSouls3Shock" => EwSavTowerDamage(p12s1Engrav3ShockTowers),
        _ => [],
    };

    private IEnumerable<(Vector3 From, Vector3 To)> P12S1Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "EngravementOfSouls3Hints")
        {
            var hints = P12S1Engrav3PositionHints(PartySlot(viewer.Actor.Id));
            for (var i = 0; i < hints.Count; ++i)
            {
                var chain = hints[i];
                var from = viewer.Actor.Position;
                for (var j = 0; j < chain.Count; ++j)
                {
                    var to = Center + chain[j];
                    yield return (from, to);
                    from = to;
                }
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P12S1ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "EngravementOfSoulsTethers" && p12s1TetherNumCasts == 0)
        {
            var slot = PartySlot(viewer.Actor.Id);
            if (slot is >= 0 and < 8 && p12s1TetherStates[slot].Source is { } src)
                yield return (src.Actor.Position, viewer.Actor.Position, !p12s1TetherStates[slot].TooClose, false);
        }
        else if (rule.Component == "PalladionArena")
        {
            for (var i = 0; i < 8; ++i)
            {
                var p1 = Center + 14f * EwSavSinCos(i * 45f * MathConstants.DegToRad);
                var p2 = Center + 14f * EwSavSinCos(((i + 1) % 8) * 45f * MathConstants.DegToRad);
                yield return (p1, p2, true, false);
            }
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P12S1ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Glaukopis":
                if (Primary != null && P12S1GlaukopisTarget() is { } gt && ReferenceEquals(gt, viewer))
                    yield return (SbExMakeCast(rule, viewer, P12S1GlaukopisRect, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, gt.Actor.Position), default), false, false);
                yield break;
            case "WhiteFlame":
                foreach (var (c, s) in EwExBaitOutlines(viewer, rule, P12S1WhiteFlameActiveBaits(), false)) yield return (c, s, false);
                yield break;
            case "EngravementOfSoulsTethers":
                foreach (var (c, s) in EwExBaitOutlines(viewer, rule, P12S1TetherActiveBaits(), false)) yield return (c, s, false);
                yield break;
            case "EngravementOfSoulsTowers":
                foreach (var o in P12S1TowerOutlines(viewer, p12s1Towers)) yield return o;
                yield break;
            case "EngravementOfSouls1Spread":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, [], p12s1Engrav1Spreads, includeDeadTargets: true)) yield return (c, s, false);
                var safespot = P12S1Engrav1SafeSpot(PartySlot(viewer.Actor.Id));
                if (safespot != default)
                    yield return (SbExMakeCast(rule, viewer, P12S1Circle1, safespot, 0f, default), true, false);
                yield break;
            case "SuperchainTheory1":
            case "SuperchainTheory2A":
            case "SuperchainTheory2B":
            {
                var i = 0;
                foreach (var _ in P12S1ImminentSuperchains())
                {
                    var c = p12s1SuperchainChains[i++];
                    var angle = EwSavAngle(c.Origin.Actor.Position, viewer.Actor.Position);
                    if (c.Shape == P12S1SuperchainShape.Spread)
                        yield return (SbExMakeCast(rule, viewer, P12S1SpreadCone, c.Origin.Actor.Position, angle, default), false, false);
                    else if (c.Shape == P12S1SuperchainShape.Pairs)
                        yield return (SbExMakeCast(rule, viewer, P12S1PairCone, c.Origin.Actor.Position, angle, default), true, false);
                }
                yield break;
            }
            case "EngravementOfSouls2Lines":
                if (Primary != null)
                {
                    var slot = PartySlot(viewer.Actor.Id);
                    var dark = slot is >= 0 and < 64 && (p12s1Engrav2DarkCamp & (1UL << slot)) != 0ul;
                    var light = slot is >= 0 and < 64 && (p12s1Engrav2LightCamp & (1UL << slot)) != 0ul;
                    if (p12s1Engrav2LightRay != null)
                        yield return (SbExMakeCast(rule, p12s1Engrav2LightRay, P12S1Line2Rect, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, p12s1Engrav2LightRay.Actor.Position), default), dark, !dark);
                    if (p12s1Engrav2DarkRay != null)
                        yield return (SbExMakeCast(rule, p12s1Engrav2DarkRay, P12S1Line2Rect, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, p12s1Engrav2DarkRay.Actor.Position), default), light, !light);
                }
                yield break;
            case "EngrameventOfSouls2Spread":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, [], p12s1Engrav2Spreads)) yield return (c, s, false);
                yield break;
            case "Dialogos":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, p12s1DialogosStacks, p12s1DialogosSpreads)) yield return (c, s, false);
                yield break;
            case "EngravementOfSouls3Shock":
                foreach (var o in P12S1TowerOutlines(viewer, p12s1Engrav3ShockTowers)) yield return o;
                yield break;
            case "EngravementOfSouls3Spread":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, [], p12s1Engrav3Spreads)) yield return (c, s, false);
                yield break;
            case "EngravementOfSouls3Hints":
                foreach (var chain in P12S1Engrav3PositionHints(PartySlot(viewer.Actor.Id)))
                    if (chain.Count > 0)
                        yield return (SbExMakeCast(rule, viewer, P12S1Circle1, Center + chain[0], 0f, default), true, false);
                yield break;
            case "PalladionShockwave":
                if (Primary != null && p12s1PalladionShockNumCasts < p12s1PalladionJumpTargets.Length
                    && p12s1PalladionJumpTargets[p12s1PalladionShockNumCasts] is { } shockTarget
                    && (ReferenceEquals(viewer, shockTarget) || ReferenceEquals(viewer, p12s1PalladionPartners[p12s1PalladionShockNumCasts])))
                {
                    var delta = shockTarget.Actor.Position - p12s1PalladionShockOrigin;
                    var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                    if (len > 0.001f)
                        yield return (SbExMakeCast(rule, viewer, RayRectangleTemplate.Symmetric(4f, len), p12s1PalladionShockOrigin, EwSavAngle(p12s1PalladionShockOrigin, shockTarget.Actor.Position), default), true, false);
                }
                yield break;
            case "PalladionStack":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, p12s1PalladionStacks, [])) yield return (c, s, false);
                yield break;
            case "PalladionWhiteFlame":
                foreach (var (src, target) in P12S1PalladionWhiteFlameBaits())
                    if (ReferenceEquals(target, viewer))
                        yield return (SbExMakeCast(rule, src, P12S1WhiteFlameRect, Center, EwSavAngle(Center, target.Actor.Position), default), false, false);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P12S1ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Glaukopis":
                if (P12S1GlaukopisTarget() is { } gt) yield return (gt, false, false);
                yield break;
            case "WhiteFlame":
                foreach (var ip in EwExBaitImportantPlayers(P12S1WhiteFlameActiveBaits())) yield return ip;
                yield break;
            case "EngravementOfSoulsTethers":
                foreach (var ip in EwExBaitImportantPlayers(P12S1TetherActiveBaits())) yield return ip;
                yield break;
            case "EngravementOfSouls1Spread":
                foreach (var ip in DtSavUniformStackSpreadImportantPlayers(viewer, [], p12s1Engrav1Spreads)) yield return ip;
                yield break;
            case "EngravementOfSouls2Lines":
                if (p12s1Engrav2LightRay != null) yield return (p12s1Engrav2LightRay, false, false);
                if (p12s1Engrav2DarkRay != null) yield return (p12s1Engrav2DarkRay, false, false);
                yield break;
            case "EngrameventOfSouls2Spread":
                foreach (var ip in DtSavUniformStackSpreadImportantPlayers(viewer, [], p12s1Engrav2Spreads)) yield return ip;
                yield break;
            case "Dialogos":
                foreach (var ip in DtSavUniformStackSpreadImportantPlayers(viewer, p12s1DialogosStacks, p12s1DialogosSpreads)) yield return ip;
                yield break;
            case "EngravementOfSouls3Spread":
                if (p12s1Engrav3Spreads.Any(s => ReferenceEquals(s.Target, viewer)))
                {
                    foreach (var (slot, p) in SbExLivingParty())
                        if (slot is >= 0 and < 8 && p12s1TetherStates[slot].Tether == p12s1Engrav3SoakerTether)
                            yield return (p, true, false);
                }
                else
                {
                    foreach (var ip in DtSavUniformStackSpreadImportantPlayers(viewer, [], p12s1Engrav3Spreads)) yield return ip;
                }
                yield break;
            case "PalladionStack":
                foreach (var s in p12s1PalladionStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead)
                        yield return (s.Target, false, false);
                yield break;
            case "PalladionWhiteFlame":
                foreach (var (_, t) in P12S1PalladionWhiteFlameBaits())
                    yield return (t, false, false);
                yield break;
        }
    }
}
