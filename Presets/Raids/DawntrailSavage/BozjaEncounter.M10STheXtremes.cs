using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate M10SArenaDonut = new DonutTemplate(20f, 30f);
    private static readonly GeometryTemplate M10SRect60x8 = RayRectangleTemplate.Symmetric(8f, 60f);
    private static readonly GeometryTemplate M10SSickestRect = RayRectangleTemplate.Symmetric(15f, 50f);
    private static readonly GeometryTemplate M10SXtremeSpecRect = RayRectangleTemplate.Symmetric(36f, 50f);
    private static readonly GeometryTemplate M10SSteamCircle = new CircleTemplate(9f);
    private static readonly GeometryTemplate M10SCutbackCone = new FanTemplate(60f, 330f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M10SPuddleCircle5 = new CircleTemplate(5f);
    private static readonly GeometryTemplate M10SPuddleCircle6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate M10SSnapCone = new FanTemplate(60f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M10SAlleyCone = new FanTemplate(60f, 30f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M10SReverseCone = new FanTemplate(60f, 15f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M10SDeepVarialCone = new FanTemplate(60f, 120f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M10SBailoutCircle = new CircleTemplate(15f);
    private static readonly GeometryTemplate M10SWateryOrbCircle = new CircleTemplate(4f);

    private sealed class M10SProxBait(
        Vector3 position,
        GeometryTemplate shape,
        DateTime activation,
        int numTargets,
        bool fromNearest,
        bool isStack,
        int minStack,
        int maxStack,
        bool centerAtTarget,
        uint casterOid,
        ulong forbiddenMask,
        int abilityIndex = -1)
    {
        internal readonly Vector3 Position = position;
        internal readonly GeometryTemplate Shape = shape;
        internal readonly DateTime Activation = activation;
        internal readonly int NumTargets = numTargets;
        internal readonly bool FromNearest = fromNearest;
        internal readonly bool IsStack = isStack;
        internal readonly int MinStack = minStack;
        internal readonly int MaxStack = maxStack;
        internal readonly bool CenterAtTarget = centerAtTarget;
        internal readonly uint CasterOid = casterOid;
        internal readonly ulong ForbiddenMask = forbiddenMask;
        internal readonly int AbilityIndex = abilityIndex;
    }

    private enum M10SAlleyWaterState { None, BlueOnly, Snaking, SplitArena, PostInsane }
    private enum M10SSplashMech { None, Stack, Spread }

    // Shared debuffs / arena
    private ulong m10sFireMask;
    private ulong m10sWaterMask;
    private BozjaCast? m10sArenaDonut;

    // Entities
    private BozjaActor? m10sDeepBlue;
    private BozjaActor? m10sWateryGrave;
    internal BozjaActor? M10SDeepBlue => m10sDeepBlue;
    internal BozjaActor? M10SWateryGrave => m10sWateryGrave;

    // RedHot: HotImpact / HotImpact2 / FlameFloater / AlleyOopInferno / CutbackBlaze / Pyrorotation / HotAerial / FreakyPyrotation / FlameFloaterSplit
    private readonly DtSavSharedTbState m10sHotImpact1 = new();
    private readonly DtSavSharedTbState m10sHotImpact2 = new();

    private readonly int[] m10sFlameTargets = [-1, -1, -1, -1];
    private readonly int[] m10sFlameSlot = new int[8];
    internal bool m10sFlameActive;
    internal int m10sFlameCasts;
    private int m10sFlameVoidSpawned;

    private readonly List<EwExSpreadEntry> m10sInfernoSpreads = [];
    internal int m10sInfernoFinished;

    private bool m10sCutbackActive;
    internal int m10sCutbackCasts;

    private readonly List<EwExStackEntry> m10sPyroStacks = [];
    internal int m10sPyroCastCounter;
    internal int m10sPyroFinished;
    internal bool m10sHasPyro => m10sPyroStacks.Count != 0;
    internal int m10sDiversDareRedCasts;

    private readonly List<EwExStackEntry> m10sFreakyStacks = [];
    internal int m10sFreakyCastCounter;
    internal int m10sFreakyFinished;
    internal bool m10sHasFreaky => m10sFreakyStacks.Count != 0;

    private bool m10sHotAerialActive;
    private readonly List<EwExSpreadEntry> m10sHotAerialSpreads = [];

    private readonly List<BozjaCast> m10sFlameSplitCasters = [];
    private readonly List<BozjaCast> m10sXtremeSpecCasters = [];
    internal int m10sXtremeSpecCasts;
    internal int m10sXtremeSpecLastCasts;

    // DeepBlue: SickestTakeOff / SickSwell1 / AwesomeSplashSlab / AlleyOopWater / AlleyOopWaterAfter / DeepImpact / DeepVarial / AwesomeSplashSlabAerial / SteamBurst / Bailout
    private readonly List<BozjaCast> m10sSickestCasters = [];
    private readonly List<BozjaCast> m10sSickSwellCasters = [];
    internal int m10sSickSwellCasts;

    private readonly List<EwExStackEntry> m10sSplashStacks = [];
    private readonly List<EwExSpreadEntry> m10sSplashSpreads = [];
    private readonly List<EwExStackEntry> m10sSplashDelayFreaky = [];
    internal bool m10sSplashActive => m10sSplashStacks.Count != 0 || m10sSplashSpreads.Count != 0;

    private M10SAlleyWaterState m10sAlleyWaterState;
    internal void SetM10SAlleyWaterState(int s) => m10sAlleyWaterState = (M10SAlleyWaterState)s;
    private readonly List<EwExBait> m10sAlleyWaterBaits = [];
    internal int m10sAlleyWaterCasts;
    private readonly List<BozjaCast> m10sAlleyAfterAoes = [];
    internal int m10sAlleyAfterCasts;

    private readonly List<M10SProxBait> m10sDeepImpactBaits = [];
    internal int m10sDeepImpactCasts;
    internal bool m10sHasDeepImpactBaits => M10SActiveProxBaits(m10sDeepImpactBaits).Count != 0;

    private BozjaCast? m10sDeepVarialPrepared;
    private readonly List<BozjaCast> m10sDeepVarialCasters = [];

    private readonly List<EwExStackEntry> m10sAerialStacks = [];
    private readonly List<EwExSpreadEntry> m10sAerialSpreads = [];
    private readonly List<BozjaCast> m10sSteamCasters = [];
    private readonly List<BozjaCast> m10sBailoutCasters = [];

    // InsaneAir
    private readonly List<(Vector3 Position, int Mechanic)> m10sInsaneAbilities = [];
    private int m10sInsaneOrder;
    private readonly List<M10SProxBait> m10sInsaneBaits = [];
    internal bool m10sHasInsaneBaits => M10SActiveProxBaits(m10sInsaneBaits).Count != 0;

    // DeepAerial
    private readonly List<DtSavTower> m10sDeepAerialTowers = [];
    internal int m10sDeepAerialCasts;
    internal bool m10sHasDeepAerialTowers => m10sDeepAerialTowers.Count != 0;
    private readonly List<EwExBait> m10sRedTetherBaits = [];
    internal int m10sRedTetherCasts;
    private readonly List<EwExBait> m10sBlueTetherBaits = [];

    internal bool M10SIsPrimaryTargetable => Primary is { Destroyed: false, Actor.Targetable: true };
    internal bool M10SIsDeepBlueTargetable => m10sDeepBlue is { Destroyed: false, Actor.Targetable: true };
    internal bool M10SIsWateryGraveTargetable => m10sWateryGrave is { Destroyed: false, Actor.Targetable: true };

    private void ClearM10S()
    {
        m10sFireMask = 0;
        m10sWaterMask = 0;
        m10sArenaDonut = null;
        m10sDeepBlue = null;
        m10sWateryGrave = null;
        m10sHotImpact1.Clear();
        m10sHotImpact2.Clear();
        Array.Fill(m10sFlameTargets, -1);
        Array.Clear(m10sFlameSlot);
        m10sFlameActive = false;
        m10sFlameCasts = 0;
        m10sFlameVoidSpawned = 0;
        m10sInfernoSpreads.Clear();
        m10sInfernoFinished = 0;
        m10sCutbackActive = false;
        m10sCutbackCasts = 0;
        m10sPyroStacks.Clear();
        m10sPyroCastCounter = 0;
        m10sPyroFinished = 0;
        m10sDiversDareRedCasts = 0;
        m10sFreakyStacks.Clear();
        m10sFreakyCastCounter = 0;
        m10sFreakyFinished = 0;
        m10sHotAerialActive = false;
        m10sHotAerialSpreads.Clear();
        m10sFlameSplitCasters.Clear();
        m10sXtremeSpecCasters.Clear();
        m10sXtremeSpecCasts = 0;
        m10sXtremeSpecLastCasts = 0;
        m10sSickestCasters.Clear();
        m10sSickSwellCasters.Clear();
        m10sSickSwellCasts = 0;
        m10sSplashStacks.Clear();
        m10sSplashSpreads.Clear();
        m10sSplashDelayFreaky.Clear();
        m10sAlleyWaterState = M10SAlleyWaterState.None;
        m10sAlleyWaterBaits.Clear();
        m10sAlleyWaterCasts = 0;
        m10sAlleyAfterAoes.Clear();
        m10sAlleyAfterCasts = 0;
        m10sDeepImpactBaits.Clear();
        m10sDeepImpactCasts = 0;
        m10sDeepVarialPrepared = null;
        m10sDeepVarialCasters.Clear();
        m10sAerialStacks.Clear();
        m10sAerialSpreads.Clear();
        m10sSteamCasters.Clear();
        m10sBailoutCasters.Clear();
        m10sInsaneAbilities.Clear();
        m10sInsaneOrder = 0;
        m10sInsaneBaits.Clear();
        m10sDeepAerialTowers.Clear();
        m10sDeepAerialCasts = 0;
        m10sRedTetherBaits.Clear();
        m10sRedTetherCasts = 0;
        m10sBlueTetherBaits.Clear();
    }

    private void ClearM10SRule(string name)
    {
        switch (name)
        {
            case "ArenaChanges": m10sArenaDonut = null; break;
            case "DebuffTracker": m10sFireMask = 0; m10sWaterMask = 0; break;
            case "HotImpact": m10sHotImpact1.Clear(); break;
            case "HotImpact2": m10sHotImpact2.Clear(); break;
            case "FlameFloater":
                Array.Fill(m10sFlameTargets, -1);
                Array.Clear(m10sFlameSlot);
                m10sFlameActive = false;
                m10sFlameCasts = 0;
                m10sFlameVoidSpawned = 0;
                break;
            case "AlleyOopInferno": m10sInfernoSpreads.Clear(); m10sInfernoFinished = 0; break;
            case "CutbackBlaze": m10sCutbackActive = false; m10sCutbackCasts = 0; break;
            case "Pyrorotation": m10sPyroStacks.Clear(); m10sPyroCastCounter = 0; m10sPyroFinished = 0; break;
            case "DiversDareRed": m10sDiversDareRedCasts = 0; break;
            case "FreakyPyrotation": m10sFreakyStacks.Clear(); m10sFreakyCastCounter = 0; m10sFreakyFinished = 0; break;
            case "HotAerial": m10sHotAerialActive = false; m10sHotAerialSpreads.Clear(); break;
            case "FlameFloaterSplit": m10sFlameSplitCasters.Clear(); break;
            case "XtremeSpectacular": m10sXtremeSpecCasters.Clear(); m10sXtremeSpecCasts = 0; break;
            case "XtremeSpectacularLast": m10sXtremeSpecLastCasts = 0; break;
            case "SickestTakeOff": m10sSickestCasters.Clear(); break;
            case "SickSwell1": m10sSickSwellCasters.Clear(); m10sSickSwellCasts = 0; break;
            case "AwesomeSplashSlab":
                m10sSplashStacks.Clear();
                m10sSplashSpreads.Clear();
                m10sSplashDelayFreaky.Clear();
                break;
            case "AlleyOopWater": m10sAlleyWaterState = M10SAlleyWaterState.None; m10sAlleyWaterBaits.Clear(); m10sAlleyWaterCasts = 0; break;
            case "AlleyOopWaterAfter": m10sAlleyAfterAoes.Clear(); m10sAlleyAfterCasts = 0; break;
            case "DeepImpact": m10sDeepImpactBaits.Clear(); m10sDeepImpactCasts = 0; break;
            case "DeepVarial": m10sDeepVarialPrepared = null; m10sDeepVarialCasters.Clear(); break;
            case "AwesomeSplashSlabAerial": m10sAerialStacks.Clear(); m10sAerialSpreads.Clear(); break;
            case "SteamBurst": m10sSteamCasters.Clear(); break;
            case "Bailout": m10sBailoutCasters.Clear(); break;
            case "InsaneAirTest": m10sInsaneAbilities.Clear(); m10sInsaneOrder = 0; m10sInsaneBaits.Clear(); break;
            case "DeepAerial": m10sDeepAerialTowers.Clear(); m10sDeepAerialCasts = 0; break;
            case "RedTether": m10sRedTetherBaits.Clear(); m10sRedTetherCasts = 0; break;
            case "BlueTether": m10sBlueTetherBaits.Clear(); break;
        }
    }

    private void ReplayM10SRule(BozjaRule rule)
    {
        if (rule.Component == "FlameFloater")
        {
            foreach (var p in Actors.Values)
            {
                if (p.Destroyed) continue;
                foreach (var st in p.Statuses.OfType<ReplayStatus>())
                    M10SCheckFlameStatus(p, st);
            }
        }
    }

    private void UpdateM10S()
    {
        if (m10sDeepBlue is null or { Destroyed: true })
            m10sDeepBlue = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4B58u);
        if (m10sWateryGrave is null or { Destroyed: true })
            m10sWateryGrave = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4B5Cu);

        // IconStackSpread.Update removes dead Spreads
        if (DtSavHas("AlleyOopInferno")) M10SPruneDeadSpreads(m10sInfernoSpreads);

        // HotAerial.Update: track furthest FirePlayer (or masked living party)
        if (DtSavHas("HotAerial"))
        {
            if (m10sHotAerialActive)
            {
                m10sHotAerialSpreads.Clear();
                BozjaActor? selected = null;
                var bestDist = float.MinValue;
                if (Primary != null)
                {
                    foreach (var (slot, p) in SbExLivingParty())
                    {
                        if (slot >= 64 || (m10sFireMask & (1UL << slot)) == 0) continue;
                        var dSq = DistanceSquared(p.Actor.Position, Primary.Actor.Position);
                        if (dSq > bestDist)
                        {
                            bestDist = dSq;
                            selected = p;
                        }
                    }
                }
                if (selected != null)
                    m10sHotAerialSpreads.Add(new(selected, 6f, default));
            }
        }

        // BaitAwayIcon.Update removes dead targets for RedTether / BlueTether
        if (DtSavHas("RedTether")) m10sRedTetherBaits.RemoveAll(b => b.Target.Actor.Dead);
        if (DtSavHas("BlueTether")) m10sBlueTetherBaits.RemoveAll(b => b.Target.Actor.Dead);
    }

    private static void M10SPruneDeadSpreads(List<EwExSpreadEntry> spreads)
    {
        for (var i = spreads.Count - 1; i >= 0; --i)
            if (spreads[i].Target.Actor.Dead)
                spreads.RemoveAt(i);
    }

    private IEnumerable<BozjaActor> M10SDrawAdds()
    {
        if (m10sDeepBlue is { Destroyed: false })
            yield return m10sDeepBlue;
    }

    private void M10SActorCreated(BozjaActor actor)
    {
        if (DtSavHas("FlameFloater") && actor.Actor.Oid == 0x1EBF30u)
            ++m10sFlameVoidSpawned;
    }

    private void M10SActionTimeline(BozjaActor actor, ushort id)
    {
        if (!DtSavHas("DeepVarial") || actor.Actor.Oid != 0x4B5Au || id != 0x2487)
            return;
        if (m10sDeepBlue == null) return;
        var rot = actor.Actor.Rotation + MathF.PI;
        var dir = new Vector3(MathF.Sin(rot), 0f, MathF.Cos(rot));
        var origin = Center - dir * 20f;
        m10sDeepVarialPrepared = new(++serial, DtSavRule("DeepVarial")!, m10sDeepBlue, origin, rot, Now.AddSeconds(14.2d))
        {
            ShapeOverride = M10SDeepVarialCone,
        };
    }

    private void M10SMapEffect(byte index, uint state)
    {
        if (DtSavHas("ArenaChanges") && index == 0x01)
        {
            switch (state)
            {
                case 0x00020001u:
                    M04SSetArena(DawntrailSavageCatalog.M10SDefaultArena, Center, 20f);
                    break;
                case 0x00200010u:
                    m10sArenaDonut = new(++serial, DtSavRule("ArenaChanges")!, Primary!, Center, 0f, Now.AddSeconds(5d))
                    {
                        ShapeOverride = M10SArenaDonut,
                    };
                    break;
                case 0x00800040u:
                    m10sArenaDonut = null;
                    M04SSetArena(DawntrailSavageCatalog.M10SCircleArena, Center, 20f);
                    break;
            }
        }

        if (DtSavHas("InsaneAirTest") && index is >= 0x0E and <= 0x16)
        {
            var mech = state switch
            {
                0x00020001u or 0x02000100u => 0, // Spread
                0x00200010u or 0x08000400u => 1, // Stack
                0x00800040u or 0x20001000u => 2, // Tankbuster
                _ => -1,
            };
            if (mech >= 0)
            {
                var num = index - 0x0E;
                var row = num / 3;
                var col = num % 3;
                var pos = new Vector3(87f + col * 13f, 0f, 87f + row * 13f);
                m10sInsaneAbilities.Add((pos, mech));
                if (m10sInsaneBaits.Count < 2)
                {
                    var abIdx = m10sInsaneOrder++;
                    var ab = m10sInsaneAbilities[abIdx];
                    m10sInsaneBaits.Add(M10SCreateInsaneBait(ab.Position, ab.Mechanic, abIdx));
                }
            }
        }

        if (DtSavHas("AwesomeSplashSlabAerial") && index is 0x02 or 0x04 && state is 0x00800040u or 0x08000400u)
        {
            var act = Now.AddSeconds(4.7d);
            foreach (var p in M10SGetWaterActors())
            {
                if (state == 0x00800040u)
                {
                    if (EwExHealer(p))
                        m10sAerialStacks.Add(new(p, 6f, act, 4, 4, m10sFireMask));
                }
                else
                {
                    m10sAerialSpreads.Add(new(p, 5f, act));
                }
            }
        }
    }

    private static M10SProxBait M10SCreateInsaneBait(Vector3 pos, int mech, int abIdx)
    {
        var shape = mech == 2 ? M10SPuddleCircle6 : M10SSnapCone;
        var targetNum = mech == 0 ? 4 : 1;
        var isStack = mech == 1;
        var stackNum = mech == 1 ? 4 : 1;
        var centered = mech == 2;
        return new(pos, shape, default, targetNum, true, isStack, stackNum, stackNum, centered, 0u, 0UL, abIdx);
    }

    private void M10SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Handle(string name) => onlyRule == null ? DtSavHas(name) : onlyRule.Component == name;

        if (Handle("DebuffTracker") && status.Id is 4975u or 4828u or 4974u or 4827u)
        {
            var slot = ViewerSlot(actor);
            if (slot is >= 0 and < 64)
            {
                if (status.Id is 4975u or 4828u)
                {
                    if (gain) m10sWaterMask |= 1UL << slot;
                    else m10sWaterMask &= ~(1UL << slot);
                }
                else
                {
                    if (gain) m10sFireMask |= 1UL << slot;
                    else m10sFireMask &= ~(1UL << slot);
                }
            }
        }

        if (gain && Handle("FlameFloater"))
            M10SCheckFlameStatus(actor, status);

        if (gain && Handle("AwesomeSplashSlab") && status.Id == 2056u)
        {
            var act = Now.AddSeconds(15.8d);
            var party = m10sWaterMask != 0 ? M10SGetWaterActors() : M10SLivingPartyArray();
            switch (status.Param)
            {
                case 0x3ED:
                    for (var i = 0; i < party.Length; ++i)
                    {
                        if (!EwExHealer(party[i])) continue;
                        var st = new EwExStackEntry(party[i], 6f, act, 4, int.MaxValue, 0UL);
                        if (m10sFreakyStacks.Count == 0)
                            m10sSplashStacks.Add(st);
                        else
                            m10sSplashDelayFreaky.Add(st);
                    }
                    break;
                case 0x3EE:
                    for (var i = 0; i < party.Length; ++i)
                    {
                        m10sSplashSpreads.Add(new(party[i], 5f, act));
                    }
                    break;
                case 0x3EF:
                    for (var i = 0; i < party.Length; ++i)
                    {
                        if (!EwExHealer(party[i])) continue;
                        m10sSplashStacks.Add(new(party[i], 6f, act, 4, int.MaxValue, m10sFireMask));
                    }
                    break;
                case 0x3F0:
                    for (var i = 0; i < party.Length; ++i)
                    {
                        m10sSplashSpreads.Add(new(party[i], 5f, act));
                    }
                    break;
            }
        }
    }

    private void M10SCheckFlameStatus(BozjaActor actor, ReplayStatus status)
    {
        var order = status.Id switch
        {
            3004u => 0,
            3005u => 1,
            3006u => 2,
            3451u => 3,
            _ => -1,
        };
        if (order < 0) return;
        var slot = ViewerSlot(actor);
        if (slot < 0 || slot >= m10sFlameSlot.Length) return;
        m10sFlameTargets[order] = slot;
        m10sFlameSlot[slot] = order + 1;
        m10sFlameActive = true;
    }

    private void M10SIcon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (DtSavHas("Pyrorotation") && icon == 666u)
            m10sPyroStacks.Add(new(actor, 6f, Now.AddSeconds(5d), 6, 8, 0UL));
        if (DtSavHas("FreakyPyrotation") && icon == 659u)
            m10sFreakyStacks.Add(new(actor, 6f, Now.AddSeconds(5f), 2, 2, 0UL));
        if (DtSavHas("RedTether") && icon == 636u && Primary != null)
            m10sRedTetherBaits.Add(new(Primary, Actors.GetValueOrDefault(targetId) ?? actor, M10SRect60x8, Now.AddSeconds(5.1d)));
        if (DtSavHas("BlueTether") && icon == 635u && m10sDeepBlue != null)
            m10sBlueTetherBaits.Add(new(m10sDeepBlue, Actors.GetValueOrDefault(targetId) ?? actor, M10SRect60x8, Now.AddSeconds(5.1d)));
    }

    private bool StartM10S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "HotImpact" when spell.ActionId == 46518u:
                m10sHotImpact1.Source = actor;
                m10sHotImpact1.Target = Actors.GetValueOrDefault(spell.TargetId);
                m10sHotImpact1.Activation = DtSavCastFinish(actor);
                return true;
            case "HotImpact2" when spell.ActionId == 46464u:
                m10sHotImpact2.Source = actor;
                m10sHotImpact2.Target = Actors.GetValueOrDefault(spell.TargetId);
                m10sHotImpact2.Activation = DtSavCastFinish(actor);
                return true;
            case "AlleyOopInferno" when spell.ActionId == 46529u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } it)
                    m10sInfernoSpreads.Add(new(it, 5f, DtSavCastFinish(actor)));
                return true;
            case "CutbackBlaze" when spell.ActionId == 46537u:
                m10sCutbackActive = true;
                return true;
            case "HotAerial" when spell.ActionId == 46532u:
                m10sHotAerialActive = true;
                return true;
            case "FlameFloaterSplit" when spell.ActionId == 46548u:
                m10sFlameSplitCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor))
                {
                    ShapeOverride = M10SRect60x8,
                });
                return true;
            case "XtremeSpectacular" when spell.ActionId == 46500u:
                m10sXtremeSpecCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor))
                {
                    ShapeOverride = M10SXtremeSpecRect,
                });
                return true;
            case "SickestTakeOff" when spell.ActionId == 46542u:
                m10sSickestCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor))
                {
                    ShapeOverride = M10SSickestRect,
                });
                return true;
            case "SickSwell1" when spell.ActionId == 46540u:
                m10sSickSwellCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                return true;
            case "AlleyOopWater" when spell.ActionId is 46557u or 46560u:
                var act = DtSavCastFinish(actor);
                foreach (var p in M10SGetAlleyWaterTargets())
                    m10sAlleyWaterBaits.Add(new(actor, p, M10SAlleyCone, act));
                return true;
            case "DeepImpact" when spell.ActionId == 46519u:
                m10sDeepImpactBaits.Add(new(actor.Actor.Position, M10SPuddleCircle6, DtSavCastFinish(actor, 0.3d), 1, false, false, 1, 1, true, 0x4B58u, m10sFireMask));
                return true;
            case "DeepVarial" when spell.ActionId == 46547u:
                if (m10sDeepVarialCasters.Count == 0 && m10sDeepVarialPrepared != null)
                    m10sDeepVarialCasters.Add(m10sDeepVarialPrepared);
                return true;
            case "SteamBurst" when spell.ActionId == 46587u:
                m10sSteamCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor))
                {
                    ShapeOverride = M10SSteamCircle,
                });
                return true;
            case "Bailout" when spell.ActionId is 46512u or 46513u:
                m10sBailoutCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor))
                {
                    ShapeOverride = M10SBailoutCircle,
                });
                return true;
            case "DeepAerial" when spell.ActionId == 46564u:
                m10sDeepAerialTowers.Add(new(spell.Location, 6f, 2, 2, 0UL, DtSavCastFinish(actor), actor.Actor.Id));
                return true;
        }
        return false;
    }

    private bool FinishM10S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "HotImpact" when spell.ActionId == 46518u:
                m10sHotImpact1.Source = null;
                m10sHotImpact1.Target = null;
                ++m10sHotImpact1.NumCasts;
                return true;
            case "HotImpact2" when spell.ActionId == 46464u:
                m10sHotImpact2.Source = null;
                m10sHotImpact2.Target = null;
                ++m10sHotImpact2.NumCasts;
                return true;
            case "AlleyOopInferno" when spell.ActionId == 46529u:
                for (var i = 0; i < m10sInfernoSpreads.Count; ++i)
                    if (m10sInfernoSpreads[i].Target.Actor.Id == spell.TargetId)
                    {
                        ++m10sInfernoFinished;
                        m10sInfernoSpreads.RemoveAt(i);
                        break;
                    }
                return true;
            case "XtremeSpectacular" when spell.ActionId == 46500u:
                m10sXtremeSpecCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "SickestTakeOff" when spell.ActionId == 46542u:
                m10sSickestCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "SickSwell1" when spell.ActionId == 46540u:
                m10sSickSwellCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "DeepVarial" when spell.ActionId == 46547u:
                m10sDeepVarialCasters.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "SteamBurst" when spell.ActionId == 46587u:
                m10sSteamCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "Bailout" when spell.ActionId is 46512u or 46513u:
                m10sBailoutCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "DeepAerial" when spell.ActionId == 46564u:
                m10sDeepAerialTowers.RemoveAll(t => t.ActorId == actor.Actor.Id);
                return true;
        }
        return false;
    }

    private void M10SEffect(BozjaActor caster, uint action, ulong target, ushort? rotationInt = null)
    {
        if (DtSavHas("FlameFloater") && action is 46523u or 46524u or 46525u or 46526u)
        {
            ++m10sFlameCasts;
            if (m10sFlameCasts == 4) m10sFlameActive = false;
        }
        if (DtSavHas("CutbackBlaze") && action == 46538u)
        {
            ++m10sCutbackCasts;
            m10sCutbackActive = false;
        }
        if (DtSavHas("Pyrorotation") && action == 46531u)
        {
            if (m10sPyroStacks.Count == 1 && m10sPyroStacks[0].Target.Actor.Id != target && Actors.GetValueOrDefault(target) is { } nt)
                m10sPyroStacks[0] = m10sPyroStacks[0] with { Target = nt };
            if (++m10sPyroCastCounter == 3)
            {
                M10SRemoveIconStack(m10sPyroStacks, target);
                m10sPyroCastCounter = 0;
                ++m10sPyroFinished;
            }
        }
        if (DtSavHas("FreakyPyrotation") && action == 46487u)
        {
            if (++m10sFreakyCastCounter == 1)
            {
                M10SRemoveIconStack(m10sFreakyStacks, target);
                m10sFreakyCastCounter = 0;
                ++m10sFreakyFinished;
            }
        }
        if (DtSavHas("AwesomeSplashSlab"))
        {
            if (action is 46543u or 46544u or 46551u or 46552u)
            {
                m10sSplashSpreads.Clear();
                m10sSplashStacks.Clear();
            }
            else if (action == 46487u)
            {
                m10sSplashStacks.AddRange(m10sSplashDelayFreaky);
                m10sSplashDelayFreaky.Clear();
            }
        }
        if (DtSavHas("AwesomeSplashSlabAerial") && action is 46551u or 46552u)
        {
            m10sAerialStacks.Clear();
            m10sAerialSpreads.Clear();
        }
        if (DtSavHas("AlleyOopWater") && action is 46558u or 46561u)
        {
            ++m10sAlleyWaterCasts;
            m10sAlleyWaterBaits.Clear();
        }
        if (DtSavHas("AlleyOopWaterAfter"))
        {
            var r = DtSavRule("AlleyOopWaterAfter")!;
            var rot = rotationInt is { } rr ? rr * (MathF.Tau / 65535f) - MathF.PI : caster.Actor.Rotation;
            if (action == 46558u)
            {
                m10sAlleyAfterAoes.Add(new(++serial, r, caster, caster.Actor.Position, rot, Now.AddSeconds(2.8f))
                {
                    ShapeOverride = M10SAlleyCone,
                });
            }
            else if (action == 46561u)
            {
                const float off = 22.5f * MathConstants.DegToRad;
                m10sAlleyAfterAoes.Add(new(++serial, r, caster, caster.Actor.Position, rot + off, Now.AddSeconds(2.8f))
                {
                    ShapeOverride = M10SReverseCone,
                });
                m10sAlleyAfterAoes.Add(new(++serial, r, caster, caster.Actor.Position, rot - off, Now.AddSeconds(2.8f))
                {
                    ShapeOverride = M10SReverseCone,
                });
            }
            else if (action is 46559u or 46562u)
            {
                ++m10sAlleyAfterCasts;
                m10sAlleyAfterAoes.Clear();
            }
        }
        if (DtSavHas("DeepImpact") && action == 44486u)
        {
            ++m10sDeepImpactCasts;
            m10sDeepImpactBaits.Clear();
        }
        if (DtSavHas("SickSwell1") && action == 46540u) ++m10sSickSwellCasts;
        if (DtSavHas("XtremeSpectacular") && action == 46500u) ++m10sXtremeSpecCasts;
        if (DtSavHas("XtremeSpectacularLast") && action == 47050u) ++m10sXtremeSpecLastCasts;
        if (DtSavHas("HotAerial") && action == 47393u)
        {
            m10sHotAerialActive = false;
            m10sHotAerialSpreads.Clear();
        }
        if (DtSavHas("FlameFloaterSplit") && action == 46527u)
            m10sFlameSplitCasters.Clear();
        if (DtSavHas("DiversDareRed") && action == 46520u)
            ++m10sDiversDareRedCasts;
        if (DtSavHas("DeepAerial") && action == 46564u) ++m10sDeepAerialCasts;
        if (DtSavHas("RedTether") && action == 46545u)
        {
            ++m10sRedTetherCasts;
            if (m10sRedTetherBaits.Count != 0) m10sRedTetherBaits.RemoveAt(0);
        }
        if (DtSavHas("BlueTether") && action == 46546u)
        {
            if (m10sBlueTetherBaits.Count != 0) m10sBlueTetherBaits.RemoveAt(0);
        }
        if (DtSavHas("InsaneAirTest") && action is 46577u or 46581u or 46585u or 46578u or 46582u or 46586u)
        {
            for (var i = 0; i < m10sInsaneAbilities.Count; ++i)
            {
                var ab = m10sInsaneAbilities[i];
                if (DistanceSquared(caster.Actor.Position, ab.Position) <= 1f)
                {
                    for (var j = 0; j < m10sInsaneBaits.Count; ++j)
                    {
                        if (DistanceSquared(m10sInsaneBaits[j].Position, caster.Actor.Position) <= 1f)
                        {
                            m10sInsaneBaits.RemoveAt(j);
                            break;
                        }
                    }
                    if (m10sInsaneOrder < m10sInsaneAbilities.Count && m10sInsaneBaits.Count < 2)
                    {
                        var nxtIdx = m10sInsaneOrder++;
                        var nxt = m10sInsaneAbilities[nxtIdx];
                        m10sInsaneBaits.Add(M10SCreateInsaneBait(nxt.Position, nxt.Mechanic, nxtIdx));
                    }
                    return;
                }
            }
        }
    }

    private static void M10SRemoveIconStack(List<EwExStackEntry> stacks, ulong target)
    {
        for (var i = 0; i < stacks.Count; ++i)
            if (stacks[i].Target.Actor.Id == target)
            {
                stacks.RemoveAt(i);
                return;
            }
        if (stacks.Count != 0) stacks.RemoveAt(0);
    }

    private BozjaActor[] M10SLivingPartyArray()
    {
        var list = new List<BozjaActor>(8);
        foreach (var (_, p) in SbExLivingParty()) list.Add(p);
        return [.. list];
    }

    private BozjaActor[] M10SGetWaterActors()
    {
        if (m10sWaterMask == 0) return [];
        var list = new List<BozjaActor>(4);
        foreach (var (slot, p) in SbExLivingParty())
            if (slot < 64 && (m10sWaterMask & (1UL << slot)) != 0)
                list.Add(p);
        return [.. list];
    }

    private BozjaActor[] M10SGetAlleyWaterTargets()
    {
        if (m10sWaterMask != 0) return M10SGetWaterActors();
        return M10SLivingPartyArray();
    }

    private BozjaActor? M10SCutbackTarget()
    {
        if (Primary == null) return null;
        BozjaActor? furthest = null;
        var bestSq = float.MinValue;
        var useFire = m10sFireMask != 0;
        foreach (var (slot, p) in SbExLivingParty())
        {
            if (useFire && (slot >= 64 || (m10sFireMask & (1UL << slot)) == 0)) continue;
            var dSq = DistanceSquared(p.Actor.Position, Primary.Actor.Position);
            if (dSq > bestSq)
            {
                bestSq = dSq;
                furthest = p;
            }
        }
        return furthest;
    }

    private int M10SFlameBaitOrder(int slot)
    {
        for (var i = m10sFlameCasts; i < m10sFlameTargets.Length; ++i)
            if (m10sFlameTargets[i] == slot)
                return i;
        return -1;
    }

    private bool M10SIsFlameBaitTarget(int slot) => M10SFlameBaitOrder(slot) >= 0;

    private BozjaActor? M10SActorInSlot(int slot)
    {
        if (slot < 0) return null;
        foreach (var (s, p) in SbExLivingParty())
            if (s == slot)
                return p;
        return null;
    }

    private IEnumerable<BozjaActor> M10SVoidActors(uint oid)
    {
        foreach (var a in Actors.Values)
            if (!a.Destroyed && a.Actor.Oid == oid && a.Actor.EventState != 7)
                yield return a;
    }

    private List<M10SProxBait> M10SActiveProxBaits(List<M10SProxBait> baits)
    {
        if (baits.Count == 0) return baits;
        var res = new List<M10SProxBait>(baits.Count);
        for (var i = 0; i < baits.Count; ++i)
        {
            var b = baits[i];
            if (b.CasterOid != 0)
            {
                var caster = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == b.CasterOid);
                if (caster == null || caster.Actor.Dead || caster.Destroyed) continue;
            }
            var targets = M10SProxGetTargets(b);
            if (targets.Length != 0) res.Add(b);
        }
        return res;
    }

    private BozjaActor[] M10SProxGetTargets(M10SProxBait bait)
    {
        var candidates = new List<BozjaActor>(8);
        foreach (var (slot, p) in SbExLivingParty())
            if (slot >= 64 || (bait.ForbiddenMask & (1UL << slot)) == 0)
                candidates.Add(p);
        var len = candidates.Count;
        if (len == 0) return [];
        var distances = new (BozjaActor Actor, float DistSq)[len];
        for (var i = 0; i < len; ++i)
            distances[i] = (candidates[i], DistanceSquared(candidates[i].Actor.Position, bait.Position));
        var count = Math.Min(bait.NumTargets, len);
        var res = new BozjaActor[count];
        for (var i = 0; i < count; ++i)
        {
            var sel = i;
            for (var j = i + 1; j < len; ++j)
            {
                if (bait.FromNearest && distances[j].DistSq < distances[sel].DistSq
                    || !bait.FromNearest && distances[j].DistSq > distances[sel].DistSq)
                    sel = j;
            }
            if (sel != i) (distances[sel], distances[i]) = (distances[i], distances[sel]);
            res[i] = distances[i].Actor;
        }
        return res;
    }

    private static Vector3 M10SProxOrigin(M10SProxBait b, BozjaActor t) => b.CenterAtTarget ? t.Actor.Position : b.Position;
    private static float M10SProxRot(M10SProxBait b, BozjaActor t) => DtSavAngleFromDir(t.Actor.Position.X - b.Position.X, t.Actor.Position.Z - b.Position.Z);

    private static bool DtSavInCone(Vector3 pos, Vector3 origin, float radius, float rot, float halfAngle)
    {
        var dx = pos.X - origin.X;
        var dz = pos.Z - origin.Z;
        var dSq = dx * dx + dz * dz;
        if (dSq > radius * radius) return false;
        if (dSq == 0f) return true;
        var (sin, cos) = ((float, float))Math.SinCos(rot);
        return dx * sin + dz * cos >= MathF.Sqrt(dSq) * MathF.Cos(halfAngle);
    }

    private static bool DtSavInRect(Vector3 pos, Vector3 origin, float rot, float front, float back, float halfWidth)
    {
        var dx = pos.X - origin.X;
        var dz = pos.Z - origin.Z;
        var (sin, cos) = ((float, float))Math.SinCos(rot);
        var lz = dx * sin + dz * cos;
        var lx = dx * cos - dz * sin;
        return lz >= -back && lz <= front && MathF.Abs(lx) <= halfWidth;
    }

    private static bool M10SProxContains(M10SProxBait b, BozjaActor t, Vector3 pos)
    {
        var origin = M10SProxOrigin(b, t);
        var rot = M10SProxRot(b, t);
        if (b.Shape is CircleTemplate circle) return SbExInCircle(pos, origin, circle.Radius);
        if (b.Shape is FanTemplate fan) return DtSavInCone(pos, origin, fan.Radius, rot, fan.AngleRadians * 0.5f);
        return false;
    }

    private List<BozjaActor> M10SProxClipped(M10SProxBait b, BozjaActor target)
    {
        var res = new List<BozjaActor>(8);
        foreach (var (_, a) in SbExLivingParty())
            if (!ReferenceEquals(a, target) && M10SProxContains(b, target, a.Actor.Position))
                res.Add(a);
        return res;
    }

    private IEnumerable<BozjaAoe> M10SProxVisible(BozjaActor viewer, BozjaRule rule, List<M10SProxBait> baits)
    {
        var active = M10SActiveProxBaits(baits);
        for (var i = 0; i < active.Count; ++i)
        {
            var b = active[i];
            var targets = M10SProxGetTargets(b);
            for (var j = 0; j < targets.Length; ++j)
            {
                var t = targets[j];
                if (ReferenceEquals(t, viewer)) continue;
                yield return new(SbExMakeCast(rule, t, b.Shape, M10SProxOrigin(b, t), M10SProxRot(b, t), b.Activation), false, SafeColor: b.IsStack);
            }
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M10SProxOutlines(BozjaActor viewer, BozjaRule rule, List<M10SProxBait> baits)
    {
        var active = M10SActiveProxBaits(baits);
        for (var i = 0; i < active.Count; ++i)
        {
            var b = active[i];
            var targets = M10SProxGetTargets(b);
            for (var j = 0; j < targets.Length; ++j)
            {
                var t = targets[j];
                if (ReferenceEquals(t, viewer))
                    yield return (SbExMakeCast(rule, t, b.Shape, M10SProxOrigin(b, t), M10SProxRot(b, t), b.Activation), false);
            }
        }
    }

    private IEnumerable<BozjaHint> M10SProxHints(BozjaActor viewer, List<M10SProxBait> baits)
    {
        var active = M10SActiveProxBaits(baits);
        if (active.Count == 0) yield break;
        for (var i = 0; i < active.Count; ++i)
        {
            var b = active[i];
            var targets = M10SProxGetTargets(b);
            if (!targets.Contains(viewer)) continue;
            var clipped = M10SProxClipped(b, viewer);
            if (b.IsStack)
            {
                var count = clipped.Count + 1;
                if (count < b.MinStack) { yield return new("Not enough in stack!", true); break; }
                if (count > b.MaxStack) { yield return new("Too many in stack!", true); break; }
            }
            else if (clipped.Count != 0)
            {
                yield return new("Bait away from raid!", true);
                break;
            }
        }
        for (var i = 0; i < active.Count; ++i)
        {
            var b = active[i];
            var targets = M10SProxGetTargets(b);
            for (var j = 0; j < targets.Length; ++j)
            {
                var t = targets[j];
                if (ReferenceEquals(t, viewer)) continue;
                if (!M10SProxContains(b, t, viewer.Actor.Position)) continue;
                if (!b.IsStack || M10SProxClipped(b, t).Count + 1 > b.MaxStack)
                {
                    yield return new("GTFO from baited AOE!", true);
                    yield break;
                }
            }
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M10SProxImportant(List<M10SProxBait> baits)
    {
        if (baits.Count == 0) yield break;
        var active = M10SActiveProxBaits(baits);
        for (var i = 0; i < active.Count; ++i)
        {
            var targets = M10SProxGetTargets(active[i]);
            for (var j = 0; j < targets.Length; ++j)
                yield return (targets[j], true, null);
        }
    }

    private IEnumerable<BozjaAoe> M10SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ArenaChanges" when m10sArenaDonut != null:
                yield return new(m10sArenaDonut, false);
                break;
            case "HotImpact" when m10sHotImpact1.Source != null && m10sHotImpact1.Target != null && !EwExTank(viewer):
                yield return new(SbExMakeCast(rule, m10sHotImpact1.Source, M10SPuddleCircle6, m10sHotImpact1.Target.Actor.Position, 0f, m10sHotImpact1.Activation), false);
                break;
            case "HotImpact2" when m10sHotImpact2.Source != null && m10sHotImpact2.Target != null && !EwExTank(viewer):
                yield return new(SbExMakeCast(rule, m10sHotImpact2.Source, M10SPuddleCircle6, m10sHotImpact2.Target.Actor.Position, 0f, m10sHotImpact2.Activation), false);
                break;
            case "FlameFloater" when m10sFlameVoidSpawned < 4 && Primary != null:
            {
                var vSlot = ViewerSlot(viewer);
                if (vSlot == m10sFlameTargets[m10sFlameVoidSpawned]) break;
                var baiter = m10sFlameCasts < 4 ? M10SActorInSlot(m10sFlameTargets[m10sFlameVoidSpawned]) : null;
                if (baiter == null) break;
                var rot = DtSavAngleFromDir(baiter.Actor.Position.X - Primary.Actor.Position.X, baiter.Actor.Position.Z - Primary.Actor.Position.Z);
                yield return new(SbExMakeCast(rule, Primary, M10SRect60x8, Primary.Actor.Position, rot, default), false);
                break;
            }
            case "FlameFloaterPuddle":
                foreach (var v in M10SVoidActors(0x1EBF30u))
                    yield return new(SbExMakeCast(rule, v, M10SRect60x8, v.Actor.Position, v.Actor.Rotation, default), false);
                break;
            case "AlleyOopInfernoPuddle":
                foreach (var v in M10SVoidActors(0x1EBF31u))
                    yield return new(SbExMakeCast(rule, v, M10SPuddleCircle5, v.Actor.Position, v.Actor.Rotation, default), false);
                break;
            case "CutbackBlazePuddle":
                foreach (var v in M10SVoidActors(0x1EBF33u))
                    yield return new(SbExMakeCast(rule, v, M10SCutbackCone, v.Actor.Position, v.Actor.Rotation, default), false);
                break;
            case "PyrorotationPuddle":
                foreach (var v in M10SVoidActors(0x1EBF32u))
                    yield return new(SbExMakeCast(rule, v, M10SPuddleCircle6, v.Actor.Position, v.Actor.Rotation, default), false);
                break;
            case "BlastingSnapPuddle":
                foreach (var v in M10SVoidActors(0x1EBFCEu))
                    yield return new(SbExMakeCast(rule, v, M10SSnapCone, v.Actor.Position, v.Actor.Rotation, default), false);
                break;
            case "CutbackBlaze" when m10sCutbackActive && Primary != null:
                if (M10SCutbackTarget() is { } ct)
                {
                    var rot = DtSavAngleFromDir(ct.Actor.Position.X - Primary.Actor.Position.X, ct.Actor.Position.Z - Primary.Actor.Position.Z);
                    yield return new(SbExMakeCast(rule, Primary, M10SCutbackCone, Primary.Actor.Position, rot, default), false, Risky: false);
                }
                break;
            case "AlleyOopWater":
                foreach (var a in EwExBaitVisible(viewer, rule, m10sAlleyWaterBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "AlleyOopWaterAfter":
                for (var i = 0; i < m10sAlleyAfterAoes.Count; ++i) yield return new(m10sAlleyAfterAoes[i], false);
                break;
            case "DeepImpact":
                foreach (var a in M10SProxVisible(viewer, rule, m10sDeepImpactBaits)) yield return a;
                break;
            case "DeepVarial":
                for (var i = 0; i < m10sDeepVarialCasters.Count; ++i) yield return new(m10sDeepVarialCasters[i], false);
                break;
            case "SickestTakeOff":
                for (var i = 0; i < m10sSickestCasters.Count; ++i) yield return new(m10sSickestCasters[i], false);
                break;
            case "XtremeSpectacular":
                for (var i = 0; i < m10sXtremeSpecCasters.Count; ++i) yield return new(m10sXtremeSpecCasters[i], false);
                break;
            case "FlameFloaterSplit":
                for (var i = 0; i < m10sFlameSplitCasters.Count; ++i) yield return new(m10sFlameSplitCasters[i], false);
                break;
            case "SteamBurst":
                for (var i = 0; i < m10sSteamCasters.Count; ++i) yield return new(m10sSteamCasters[i], false);
                break;
            case "Bailout":
                for (var i = 0; i < m10sBailoutCasters.Count; ++i) yield return new(m10sBailoutCasters[i], false);
                break;
            case "InsaneAirTest":
                foreach (var a in M10SProxVisible(viewer, rule, m10sInsaneBaits)) yield return a;
                break;
            case "DeepAerial":
                foreach (var a in DtSavTowerVisible(viewer, rule, m10sDeepAerialTowers)) yield return a;
                break;
            case "RedTether":
                foreach (var a in EwExBaitVisible(viewer, rule, m10sRedTetherBaits, false)) yield return a;
                break;
            case "BlueTether":
                foreach (var a in EwExBaitVisible(viewer, rule, m10sBlueTetherBaits, false)) yield return a;
                break;
        }
    }

    private IEnumerable<BozjaHint> M10SHints(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "DebuffTracker":
                if (vSlot is >= 0 and < 64)
                {
                    if ((m10sFireMask & (1UL << vSlot)) != 0) yield return new("Fire debuff", false);
                    else if ((m10sWaterMask & (1UL << vSlot)) != 0) yield return new("Water debuff", false);
                }
                break;
            case "HotImpact":
                foreach (var h in DtSavSharedTbHints(viewer, m10sHotImpact1, 6f)) yield return h;
                break;
            case "HotImpact2":
                foreach (var h in DtSavSharedTbHints(viewer, m10sHotImpact2, 6f)) yield return h;
                break;
            case "FlameFloater":
            {
                if (M10SVisible(viewer, rule).Any(a => a.Risky && a.Cast.Contains(viewer.Actor.Position)))
                    yield return new("GTFO from aoe!");
                if (!m10sFlameActive || !M10SIsFlameBaitTarget(vSlot)) break;
                var slotOrder = (uint)vSlot < (uint)m10sFlameSlot.Length ? m10sFlameSlot[vSlot] : 0;
                if (slotOrder == 0) break;
                yield return new($"Bait order: {slotOrder}", false);
                var ord = M10SFlameBaitOrder(vSlot);
                if (ord == -1) break;
                var bait = M10SActorInSlot(m10sFlameTargets[ord == 0 ? ord : ord - 1]);
                if (bait == null || Primary == null) break;
                var startPos = ord == m10sFlameVoidSpawned ? Primary.Actor.Position : bait.Actor.Position;
                if (MathF.Sqrt(DistanceSquared(viewer.Actor.Position, startPos)) < 13.5f)
                    yield return new("Stretch tether further!");
                break;
            }
            case "AlleyOopInferno":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m10sInfernoSpreads)) yield return h;
                break;
            case "Pyrorotation":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m10sPyroStacks, [])) yield return h;
                break;
            case "FreakyPyrotation":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m10sFreakyStacks, [])) yield return h;
                break;
            case "AwesomeSplashSlab":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m10sSplashStacks, m10sSplashSpreads)) yield return h;
                break;
            case "AwesomeSplashSlabAerial":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m10sAerialStacks, m10sAerialSpreads)) yield return h;
                break;
            case "HotAerial":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m10sHotAerialSpreads)) yield return h;
                break;
            case "AlleyOopWater":
                foreach (var h in EwExBaitHints(viewer, m10sAlleyWaterBaits, false, 0UL)) yield return h;
                break;
            case "DeepImpact":
                foreach (var h in M10SProxHints(viewer, m10sDeepImpactBaits)) yield return h;
                foreach (var h in M10SDeepImpactKbHints(viewer)) yield return h;
                break;
            case "SickSwell1":
                foreach (var h in M10SSickSwellHints(viewer)) yield return h;
                break;
            case "InsaneAirTest":
                foreach (var h in M10SProxHints(viewer, m10sInsaneBaits)) yield return h;
                break;
            case "DeepAerial":
                foreach (var h in DtSavTowerHints(viewer, m10sDeepAerialTowers)) yield return h;
                break;
            case "RedTether":
                if (viewer.Statuses.Any(s => s?.Id == 4829u)) break;
                if (!m10sRedTetherBaits.Any(b => ReferenceEquals(b.Target, viewer) && !b.Source.Actor.Dead))
                {
                    foreach (var h in EwExBaitHints(viewer, m10sRedTetherBaits, false, 0UL)) yield return h;
                }
                else if (Primary != null)
                {
                    var d = MathF.Sqrt(DistanceSquared(viewer.Actor.Position, Primary.Actor.Position));
                    if (d <= 30f) yield return new("Stretch tether!");
                    if (m10sWateryGrave is { Destroyed: false })
                    {
                        var rot = DtSavAngleFromDir(viewer.Actor.Position.X - Primary.Actor.Position.X, viewer.Actor.Position.Z - Primary.Actor.Position.Z);
                        if (!DtSavInRect(m10sWateryGrave.Actor.Position, Primary.Actor.Position, rot, 60f, 0f, 7f))
                            yield return new("Bait through orb!");
                    }
                }
                break;
            case "BlueTether":
                if (viewer.Statuses.Any(s => s?.Id == 4829u)) break;
                if (!m10sBlueTetherBaits.Any(b => ReferenceEquals(b.Target, viewer) && !b.Source.Actor.Dead))
                {
                    foreach (var h in EwExBaitHints(viewer, m10sBlueTetherBaits, false, 0UL)) yield return h;
                }
                else if (m10sDeepBlue is { Destroyed: false })
                {
                    var d = MathF.Sqrt(DistanceSquared(viewer.Actor.Position, m10sDeepBlue.Actor.Position));
                    if (d <= 30f) yield return new("Stretch tether!");
                    if (m10sWateryGrave is { Destroyed: false })
                    {
                        var rot = DtSavAngleFromDir(viewer.Actor.Position.X - m10sDeepBlue.Actor.Position.X, viewer.Actor.Position.Z - m10sDeepBlue.Actor.Position.Z);
                        if (DtSavInRect(m10sWateryGrave.Actor.Position, m10sDeepBlue.Actor.Position, rot, 60f, 0f, 9f))
                            yield return new("Bait away from orb!");
                    }
                }
                break;
        }
    }

    private IEnumerable<BozjaHint> M10SSickSwellHints(BozjaActor viewer)
    {
        foreach (var (_, to) in M10SMovements(viewer, DtSavRule("SickSwell1")!))
            if (!Arena.Contains(to, 0f))
            {
                yield return new("About to be knocked into danger!");
                yield break;
            }
    }

    private IEnumerable<BozjaHint> M10SDeepImpactKbHints(BozjaActor viewer)
    {
        foreach (var (_, to) in M10SMovements(viewer, DtSavRule("DeepImpact")!))
            if (!Arena.Contains(to, 0f))
            {
                yield return new("About to be knocked into danger!");
                yield break;
            }
    }

    private IEnumerable<string> M10SGlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DiversDareRed" or "DiversDareBlue" or "Watersnaking" or "Firesnaking" or "ScathingSteam" or "XtremeWatersnaking" or "XtremeFiresnaking"
                when Casts.Any(c => c.Rule == rule):
                yield return "Raidwide";
                break;
        }
    }

    private IEnumerable<BozjaZone> M10SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ArenaChanges" or "FlameFloaterPuddle" or "AlleyOopInfernoPuddle" or "CutbackBlazePuddle"
                or "PyrorotationPuddle" or "BlastingSnapPuddle" or "AlleyOopWaterAfter" or "DeepVarial"
                or "SickestTakeOff" or "XtremeSpectacular" or "FlameFloaterSplit" or "SteamBurst" or "Bailout":
            {
                var idx = 0;
                foreach (var a in M10SVisible(viewer, rule))
                    if (a.Risky)
                        yield return new($"m10s/{rule.Component}/{idx++}", rule.Component, a.Cast.Activation, a.Cast.Shape, a.Cast.Origin, a.Cast.Rotation);
                break;
            }
            case "FlameFloater":
            {
                var idx = 0;
                foreach (var a in M10SVisible(viewer, rule))
                    if (a.Risky)
                        yield return new($"m10s/flame/{idx++}", rule.Component, a.Cast.Activation, a.Cast.Shape, a.Cast.Origin, a.Cast.Rotation);
                break;
            }
            case "HotImpact":
                foreach (var z in DtSavSharedTbNavigation(viewer, rule, m10sHotImpact1, 6f, "m10s/hot1")) yield return z;
                break;
            case "HotImpact2":
                foreach (var z in DtSavSharedTbNavigation(viewer, rule, m10sHotImpact2, 6f, "m10s/hot2")) yield return z;
                break;
            case "AlleyOopInferno":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m10sInfernoSpreads)) yield return z;
                break;
            case "Pyrorotation":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m10sPyroStacks, [])) yield return z;
                break;
            case "FreakyPyrotation":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m10sFreakyStacks, [])) yield return z;
                break;
            case "AwesomeSplashSlab":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m10sSplashStacks, m10sSplashSpreads)) yield return z;
                break;
            case "AwesomeSplashSlabAerial":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m10sAerialStacks, m10sAerialSpreads)) yield return z;
                break;
            case "HotAerial":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m10sHotAerialSpreads)) yield return z;
                break;
            case "AlleyOopWater":
                foreach (var z in EwExBaitNavigation(viewer, rule, m10sAlleyWaterBaits, false)) yield return z;
                break;
            case "DeepAerial":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m10sDeepAerialTowers, "m10s/deepaerial")) yield return z;
                break;
            case "RedTether":
                foreach (var z in EwExBaitNavigation(viewer, rule, m10sRedTetherBaits, false)) yield return z;
                break;
            case "BlueTether":
                foreach (var z in EwExBaitNavigation(viewer, rule, m10sBlueTetherBaits, false)) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> M10SDamage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HotImpact":
                foreach (var d in DtSavSharedTbDamage(m10sHotImpact1)) yield return d;
                break;
            case "HotImpact2":
                foreach (var d in DtSavSharedTbDamage(m10sHotImpact2)) yield return d;
                break;
            case "Pyrorotation":
                foreach (var d in EwExUniformStackSpreadDamage(m10sPyroStacks, [])) yield return d;
                break;
            case "FreakyPyrotation":
                foreach (var d in EwExUniformStackSpreadDamage(m10sFreakyStacks, [])) yield return d;
                break;
            case "AwesomeSplashSlabAerial":
                foreach (var d in EwExUniformStackSpreadDamage(m10sAerialStacks, m10sAerialSpreads)) yield return d;
                break;
            case "HotAerial":
                foreach (var d in EwExUniformStackSpreadDamage([], m10sHotAerialSpreads)) yield return d;
                break;
            case "AlleyOopWater":
                foreach (var d in EwExBaitDamage(m10sAlleyWaterBaits, false, null)) yield return d;
                break;
            case "DeepAerial":
                foreach (var d in DtSavTowerDamage(m10sDeepAerialTowers)) yield return d;
                break;
            case "RedTether":
                foreach (var d in EwExBaitDamage(m10sRedTetherBaits, false, "Raidwide")) yield return d;
                break;
            case "BlueTether":
                foreach (var d in EwExBaitDamage(m10sBlueTetherBaits, false, "Raidwide")) yield return d;
                break;
            case "DiversDareRed" or "DiversDareBlue" or "Watersnaking" or "Firesnaking" or "ScathingSteam" or "XtremeWatersnaking" or "XtremeFiresnaking":
                var mask = M10SLivingAllMask();
                if (mask != 0)
                    foreach (var c in Casts)
                        if (c.Rule == rule)
                            yield return new(mask, DtSavCastFinish(c.Source), "Raidwide");
                break;
        }
    }

    private ulong M10SLivingAllMask()
    {
        ulong mask = 0;
        foreach (var (slot, _) in SbExLivingParty())
            if (slot < 64) mask |= 1UL << slot;
        return mask;
    }

    private IEnumerable<(Vector3 From, Vector3 To)> M10SMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "SickSwell1")
        {
            for (var i = 0; i < m10sSickSwellCasters.Count; ++i)
            {
                var c = m10sSickSwellCasters[i];
                if (EwExIsKnockbackImmune(viewer, c.Activation)) continue;
                var sin = MathF.Sin(c.Rotation);
                var cos = MathF.Cos(c.Rotation);
                yield return (viewer.Actor.Position, viewer.Actor.Position + new Vector3(sin * 10f, 0f, cos * 10f));
            }
        }
        else if (rule.Component == "DeepImpact")
        {
            var active = M10SActiveProxBaits(m10sDeepImpactBaits);
            if (active.Count == 0) yield break;
            var bait = active[0];
            var targets = M10SProxGetTargets(bait);
            if (!targets.Contains(viewer) || EwExIsKnockbackImmune(viewer, bait.Activation)) yield break;
            var dir = DtSavAngleFromDir(viewer.Actor.Position.X - bait.Position.X, viewer.Actor.Position.Z - bait.Position.Z);
            yield return (viewer.Actor.Position, viewer.Actor.Position + new Vector3(MathF.Sin(dir) * 10f, 0f, MathF.Cos(dir) * 10f));
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M10SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HotImpact":
                foreach (var o in DtSavSharedTbOutlines(viewer, rule, m10sHotImpact1, 6f)) yield return o;
                break;
            case "HotImpact2":
                foreach (var o in DtSavSharedTbOutlines(viewer, rule, m10sHotImpact2, 6f)) yield return o;
                break;
            case "FlameFloater":
            {
                var vSlot = ViewerSlot(viewer);
                if (!m10sFlameActive || !M10SIsFlameBaitTarget(vSlot) || Primary == null) break;
                var ord = M10SFlameBaitOrder(vSlot);
                if (ord == -1) break;
                var bait = M10SActorInSlot(m10sFlameTargets[ord == 0 ? ord : ord - 1]);
                if (bait == null) break;
                var startPos = ord == m10sFlameVoidSpawned ? Primary.Actor.Position : bait.Actor.Position;
                var rot = DtSavAngleFromDir(viewer.Actor.Position.X - startPos.X, viewer.Actor.Position.Z - startPos.Z);
                yield return (SbExMakeCast(rule, viewer, M10SRect60x8, startPos, rot, default), false);
                break;
            }
            case "AlleyOopInferno":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m10sInfernoSpreads)) yield return o;
                break;
            case "Pyrorotation":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m10sPyroStacks, [])) yield return o;
                break;
            case "FreakyPyrotation":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m10sFreakyStacks, [])) yield return o;
                break;
            case "AwesomeSplashSlab":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m10sSplashStacks, m10sSplashSpreads)) yield return o;
                break;
            case "AwesomeSplashSlabAerial":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m10sAerialStacks, m10sAerialSpreads)) yield return o;
                break;
            case "HotAerial":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m10sHotAerialSpreads)) yield return o;
                break;
            case "AlleyOopWater":
                foreach (var o in EwExBaitOutlines(viewer, rule, m10sAlleyWaterBaits, false)) yield return o;
                break;
            case "DeepImpact":
                foreach (var o in M10SProxOutlines(viewer, rule, m10sDeepImpactBaits)) yield return o;
                break;
            case "InsaneAirTest":
                foreach (var o in M10SProxOutlines(viewer, rule, m10sInsaneBaits)) yield return o;
                break;
            case "DeepAerial":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m10sDeepAerialTowers)) yield return o;
                break;
            case "WateryGrave" when m10sWateryGrave is { Destroyed: false, Actor.Targetable: true } && Primary != null:
                yield return (SbExMakeCast(rule, Primary, M10SWateryOrbCircle, Center, 0f, default), false);
                break;
            case "RedTether":
                foreach (var o in EwExBaitOutlines(viewer, rule, m10sRedTetherBaits, false)) yield return o;
                break;
            case "BlueTether":
                foreach (var o in EwExBaitOutlines(viewer, rule, m10sBlueTetherBaits, false)) yield return o;
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M10SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HotImpact":
                foreach (var p in DtSavSharedTbImportantPlayers(m10sHotImpact1)) yield return p;
                break;
            case "HotImpact2":
                foreach (var p in DtSavSharedTbImportantPlayers(m10sHotImpact2)) yield return p;
                break;
            case "AlleyOopInferno":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m10sInfernoSpreads)) yield return p;
                break;
            case "Pyrorotation":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m10sPyroStacks, [])) yield return p;
                break;
            case "FreakyPyrotation":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m10sFreakyStacks, [])) yield return p;
                break;
            case "AwesomeSplashSlab":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m10sSplashStacks, m10sSplashSpreads)) yield return p;
                break;
            case "AwesomeSplashSlabAerial":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m10sAerialStacks, m10sAerialSpreads)) yield return p;
                break;
            case "HotAerial":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m10sHotAerialSpreads)) yield return p;
                break;
            case "AlleyOopWater":
                foreach (var b in m10sAlleyWaterBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer))
                        yield return (b.Target, false, null);
                break;
            case "RedTether":
                foreach (var b in m10sRedTetherBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer))
                        yield return (b.Target, false, null);
                break;
            case "BlueTether":
                foreach (var b in m10sBlueTetherBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer))
                        yield return (b.Target, false, null);
                break;
            case "DeepImpact":
                foreach (var p in M10SProxImportant(m10sDeepImpactBaits))
                    if (!ReferenceEquals(p.Actor, viewer))
                        yield return p;
                break;
            case "InsaneAirTest":
                foreach (var p in M10SProxImportant(m10sInsaneBaits))
                    if (!ReferenceEquals(p.Actor, viewer))
                        yield return p;
                break;
        }
    }
}
