using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate M11SCircle1 = new CircleTemplate(1f);
    private static readonly GeometryTemplate M11SCircle1_2 = new CircleTemplate(1.2f);
    private static readonly GeometryTemplate M11SCircle4 = new CircleTemplate(4f);
    private static readonly GeometryTemplate M11SCircle5 = new CircleTemplate(5f);
    private static readonly GeometryTemplate M11SCircle6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate M11SCircle8 = new CircleTemplate(8f);
    private static readonly GeometryTemplate M11SCircle18 = new CircleTemplate(18f);
    private static readonly GeometryTemplate M11SCircle60 = new CircleTemplate(60f);
    private static readonly GeometryTemplate M11SDonutScythe = new DonutTemplate(5f, 60f);
    private static readonly GeometryTemplate M11SSwordCross = new DungeonCrossTemplate(40f, 5f);
    private static readonly GeometryTemplate M11SRect60x6 = RayRectangleTemplate.Symmetric(6f, 60f);
    private static readonly GeometryTemplate M11SRect60x8 = RayRectangleTemplate.Symmetric(8f, 60f);
    private static readonly GeometryTemplate M11SRect60x10 = RayRectangleTemplate.Symmetric(10f, 60f);
    private static readonly GeometryTemplate M11SRect60x4 = RayRectangleTemplate.Symmetric(4f, 60f);
    private static readonly GeometryTemplate M11SFlatlinerRect = new RectangleTemplate(10f, 60f);
    private static readonly GeometryTemplate M11SAvalancheRect = RayRectangleTemplate.Symmetric(40f, 40f);
    private static readonly GeometryTemplate M11SCone10 = new FanTemplate(60f, 20f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M11SCone15 = new FanTemplate(60f, 30f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M11SCone45 = new FanTemplate(60f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M11SCircle0 = new CircleTemplate(0f);

    private enum M11SWeaponType { Sword, Axe, Scythe }
    private enum M11SSequenceMode { None, Rotation, Timeline }

    // ArenaChanges / RawSteel
    private DateTime m11sDanceAct;
    private readonly List<EwExStackEntry> m11sRawAxeStacks = [];
    private readonly List<EwExSpreadEntry> m11sRawAxeSpreads = [];
    internal int m11sRawAxeCasts;
    private readonly List<EwExBait> m11sRawScytheBaits = [];
    private readonly List<EwExBait> m11sRawScytheStacks = [];

    // AssaultWeaponTimeline / Predictor / Evolved mechanics
    private readonly List<(BozjaActor Actor, M11SWeaponType Type)> m11sWeaponsDiscovered = new(3);
    private readonly List<(BozjaActor Actor, M11SWeaponType Type)> m11sWeaponsSequence = new(3);
    private M11SSequenceMode m11sWeaponMode;
    private bool m11sWeaponExecuting;
    private int m11sWeaponIndex = -1;
    private DateTime m11sWeaponActivation;
    private BozjaCast? m11sActiveWeaponCast;
    private DateTime m11sNextWeaponPredictedAct;

    private bool m11sSwordActive;
    private Vector3 m11sSwordOrigin;
    private DateTime m11sSwordActivation;
    private readonly List<BozjaActor> m11sSwordHealers = [];

    private BozjaActor? m11sAxeStackTarget;
    private DateTime m11sAxeActivation;
    private bool m11sScytheActive;
    private Vector3 m11sScytheOrigin;
    private DateTime m11sScytheActivation;
    private readonly List<BozjaActor> m11sScythePlayers = [];

    // Standard AOEs / Stacks / Spreads / Baits / Lines
    private readonly List<BozjaCast> m11sCometiteCasters = [];
    private readonly List<EwExSpreadEntry> m11sCometSpreads = [];
    private readonly List<EwExStackEntry> m11sCrushingStacks = [];
    private readonly List<EwExStackEntry> m11sEyeStacks = [];
    private readonly List<BozjaCast> m11sExplosionCasters = [];
    private readonly List<BozjaCast> m11sFireAndFuryCasters = [];
    private readonly List<EwExBait> m11sGreatWallBaits = [];
    private readonly List<BozjaCast> m11sGreatWallExplosions = [];
    private readonly List<BozjaCast> m11sOrbitalCasters = [];
    private readonly FtbLineStackState m11sFearsomeLine = new(0u, 46138u, 5d, 60f, 4f, 4, 6, 1, markerIsFinalTarget: true);
    private readonly List<BozjaCast> m11sShockwaveCasters = [];
    private readonly List<BozjaCast> m11sFlatlinerCasters = [];
    private readonly List<BozjaCast> m11sFlatlinerKbs = [];

    // Maelstrom
    private bool m11sGustResolved;

    // Meteorain / Comets / LoS / Tethers
    private readonly HashSet<ulong> m11sConsumedComets = [];
    private bool m11sCometsActive = true;
    private readonly List<BozjaActor> m11sTyrannhilationCasters = [];
    private bool m11sTyrannhilationActive;
    private Vector3? m11sTyrannhilationOrigin;
    private BozjaCast? m11sTyrannhilationSafezone;
    private readonly List<(BozjaActor Player, BozjaActor Enemy)> m11sCometTethers = [];
    private ulong m11sCometTetherMask;
    private ulong m11sCometInAnyAoe;
    private DateTime m11sCometTetherAct;
    private readonly List<EwExSpreadEntry> m11sCosmicSpreads = [];

    // SplitArena / Final phase
    private readonly List<DtSavTower> m11sExplosionTowers = [];
    private readonly List<BozjaCast> m11sMajesticMeteorCasters = [];
    private readonly List<(BozjaActor Enemy, BozjaActor Player, DateTime Activation, uint Tid)> m11sTether1Baits = [];
    private readonly List<(BozjaActor Player, DateTime Expiry)> m11sTether1Timers = [];
    private readonly List<(BozjaActor Player, uint Tid)> m11sTether1OnActor = [];
    private readonly List<(BozjaActor Enemy, BozjaActor Player, DateTime Activation, uint Tid)> m11sTether2Baits = [];
    private readonly List<(BozjaActor Player, DateTime Expiry)> m11sTether2Timers = [];
    private readonly List<(BozjaActor Player, uint Tid)> m11sTether2OnActor = [];
    private readonly List<EwExBait> m11sFireBreathBaits = [];
    private readonly Dictionary<byte, Vector3> m11sPortals = [];
    private bool m11sPortalsArmed;
    private DateTime m11sPortalsAct;
    private readonly List<EwExStackEntry> m11sMassiveStacks = [];
    private int m11sMassiveCastCounter;
    private readonly List<BozjaCast> m11sAvalanchePickCasters = [];
    private readonly List<BozjaCast> m11sAvalancheSmashCasters = [];
    private readonly List<BozjaCast> m11sMajesticStormCasters = [];
    private readonly List<BozjaCast> m11sMammothCasters = [];
    private readonly List<EwExSpreadEntry> m11sAtomicSpreads = [];
    private readonly List<DtSavTower> m11sCosmicTowers = [];
    private readonly List<DtSavTower> m11sWeightyTowers = [];
    private readonly List<DtSavTower> m11sHeartBreakerTowers = [];
    private bool m11sTwoWayActive;
    private DateTime m11sTwoWayAct;
    private bool m11sFourWayActive;
    private DateTime m11sFourWayAct;

    private int m11sAtomicBaitSlot1 = -1;
    private int m11sAtomicBaitSlot2 = -1;
    private int m11sAtomicBaitCount1;
    private int m11sAtomicBaitCount2;
    private bool m11sAtomicNorthIsWest = true;
    private bool m11sAtomicQuadrantLocked;

    private static readonly Vector3[] M11SNorthPathWest = [new(93f, 0f, 81f), new(97f, 0f, 81f), new(103f, 0f, 81f), new(107f, 0f, 81f), new(102f, 0f, 88f), new(98f, 0f, 88f)];
    private static readonly Vector3[] M11SNorthPathEast = [new(111f, 0f, 81f), new(107f, 0f, 81f), new(101f, 0f, 81f), new(97f, 0f, 81f), new(102f, 0f, 88f), new(106f, 0f, 88f)];
    private static readonly Vector3[] M11SSouthPathWest = [new(93f, 0f, 119f), new(97f, 0f, 119f), new(103f, 0f, 119f), new(107f, 0f, 119f), new(102f, 0f, 112f), new(98f, 0f, 112f)];
    private static readonly Vector3[] M11SSouthPathEast = [new(111f, 0f, 119f), new(107f, 0f, 119f), new(101f, 0f, 119f), new(97f, 0f, 119f), new(102f, 0f, 112f), new(106f, 0f, 112f)];

    private void ClearM11S()
    {
        m11sDanceAct = default;
        m11sRawAxeStacks.Clear();
        m11sRawAxeSpreads.Clear();
        m11sRawAxeCasts = 0;
        m11sRawScytheBaits.Clear();
        m11sRawScytheStacks.Clear();
        M11SResetWeaponTimeline();
        m11sSwordActive = false;
        m11sSwordOrigin = default;
        m11sSwordActivation = default;
        m11sSwordHealers.Clear();
        m11sAxeStackTarget = null;
        m11sAxeActivation = default;
        m11sScytheActive = false;
        m11sScytheOrigin = default;
        m11sScytheActivation = default;
        m11sScythePlayers.Clear();
        m11sCometiteCasters.Clear();
        m11sCometSpreads.Clear();
        m11sCrushingStacks.Clear();
        m11sEyeStacks.Clear();
        m11sExplosionCasters.Clear();
        m11sFireAndFuryCasters.Clear();
        m11sGreatWallBaits.Clear();
        m11sGreatWallExplosions.Clear();
        m11sOrbitalCasters.Clear();
        m11sFearsomeLine.Clear();
        m11sShockwaveCasters.Clear();
        m11sFlatlinerCasters.Clear();
        m11sFlatlinerKbs.Clear();
        m11sGustResolved = false;
        m11sConsumedComets.Clear();
        m11sCometsActive = true;
        m11sTyrannhilationCasters.Clear();
        m11sTyrannhilationActive = false;
        m11sTyrannhilationOrigin = null;
        m11sTyrannhilationSafezone = null;
        m11sCometTethers.Clear();
        m11sCometTetherMask = 0;
        m11sCometInAnyAoe = 0;
        m11sCometTetherAct = default;
        m11sCosmicSpreads.Clear();
        m11sExplosionTowers.Clear();
        m11sMajesticMeteorCasters.Clear();
        m11sTether1Baits.Clear();
        m11sTether1Timers.Clear();
        m11sTether1OnActor.Clear();
        m11sTether2Baits.Clear();
        m11sTether2Timers.Clear();
        m11sTether2OnActor.Clear();
        m11sFireBreathBaits.Clear();
        m11sPortals.Clear();
        m11sPortalsArmed = false;
        m11sPortalsAct = default;
        m11sMassiveStacks.Clear();
        m11sMassiveCastCounter = 0;
        m11sAvalanchePickCasters.Clear();
        m11sAvalancheSmashCasters.Clear();
        m11sMajesticStormCasters.Clear();
        m11sMammothCasters.Clear();
        m11sAtomicSpreads.Clear();
        m11sCosmicTowers.Clear();
        m11sWeightyTowers.Clear();
        m11sHeartBreakerTowers.Clear();
        m11sTwoWayActive = false;
        m11sTwoWayAct = default;
        m11sFourWayActive = false;
        m11sFourWayAct = default;
        m11sAtomicBaitSlot1 = -1;
        m11sAtomicBaitSlot2 = -1;
        m11sAtomicBaitCount1 = 0;
        m11sAtomicBaitCount2 = 0;
        m11sAtomicNorthIsWest = true;
        m11sAtomicQuadrantLocked = false;
    }

    private void ClearM11SRule(string name)
    {
        switch (name)
        {
            case "DanceOfDomination": m11sDanceAct = default; break;
            case "RawSteelTrophyAxe": m11sRawAxeStacks.Clear(); m11sRawAxeSpreads.Clear(); m11sRawAxeCasts = 0; break;
            case "RawSteelTrophyScythe": m11sRawScytheBaits.Clear(); m11sRawScytheStacks.Clear(); break;
            case "AssaultWeaponTimeline": M11SResetWeaponTimeline(); break;
            case "AssaultEvolvedSword": m11sSwordActive = false; m11sSwordOrigin = default; m11sSwordActivation = default; m11sSwordHealers.Clear(); break;
            case "AssaultEvolvedAxeStack": m11sAxeStackTarget = null; m11sAxeActivation = default; break;
            case "AssaultEvolvedScythe": m11sScytheActive = false; m11sScytheOrigin = default; m11sScytheActivation = default; m11sScythePlayers.Clear(); break;
            case "Cometite": m11sCometiteCasters.Clear(); break;
            case "Comet": m11sCometSpreads.Clear(); break;
            case "CrushingComet": m11sCrushingStacks.Clear(); break;
            case "EyeOfTheHurricane": m11sEyeStacks.Clear(); break;
            case "Explosion": m11sExplosionCasters.Clear(); break;
            case "FireAndFury": m11sFireAndFuryCasters.Clear(); break;
            case "GreatWallOfFire": m11sGreatWallBaits.Clear(); break;
            case "GreatWallOfFireExplosion": m11sGreatWallExplosions.Clear(); break;
            case "OrbitalOmen": m11sOrbitalCasters.Clear(); break;
            case "FearsomeFireball": m11sFearsomeLine.Clear(); break;
            case "Shockwave": m11sShockwaveCasters.Clear(); break;
            case "Flatliner": m11sFlatlinerCasters.Clear(); break;
            case "FlatlinerKB": m11sFlatlinerKbs.Clear(); break;
            case "MaelstromGustCones": m11sGustResolved = false; break;
            case "MeteorainComets": m11sConsumedComets.Clear(); m11sCometsActive = true; break;
            case "TripleTyrannhilation":
                m11sTyrannhilationCasters.Clear();
                m11sTyrannhilationActive = false;
                m11sTyrannhilationOrigin = null;
                m11sTyrannhilationSafezone = null;
                break;
            case "CometTethers": m11sCometTethers.Clear(); m11sCometTetherMask = 0; m11sCometInAnyAoe = 0; m11sCometTetherAct = default; break;
            case "CosmicKiss": m11sCosmicSpreads.Clear(); break;
            case "ExplosionTowers": m11sExplosionTowers.Clear(); break;
            case "MajesticMeteor": m11sMajesticMeteorCasters.Clear(); break;
            case "Tether1": m11sTether1Baits.Clear(); m11sTether1Timers.Clear(); m11sTether1OnActor.Clear(); break;
            case "Tether2": m11sTether2Baits.Clear(); m11sTether2Timers.Clear(); m11sTether2OnActor.Clear(); break;
            case "FireBreath": m11sFireBreathBaits.Clear(); break;
            case "MeteorainPortals": m11sPortals.Clear(); m11sPortalsArmed = false; m11sPortalsAct = default; break;
            case "MassiveMeteor": m11sMassiveStacks.Clear(); m11sMassiveCastCounter = 0; break;
            case "ArcadionAvalanche": m11sAvalanchePickCasters.Clear(); break;
            case "ArcadionAvalancheSmash": m11sAvalancheSmashCasters.Clear(); break;
            case "MajesticMeteorStorm": m11sMajesticStormCasters.Clear(); break;
            case "MammothMeteor": m11sMammothCasters.Clear(); m11sAtomicQuadrantLocked = false; break;
            case "AtomicImpact": m11sAtomicSpreads.Clear(); break;
            case "CosmicKissTowers": m11sCosmicTowers.Clear(); break;
            case "WeightyImpactTowers": m11sWeightyTowers.Clear(); break;
            case "HeartBreakerTower": m11sHeartBreakerTowers.Clear(); break;
            case "TwoWayFireball": m11sTwoWayActive = false; m11sTwoWayAct = default; break;
            case "FourWayFireball": m11sFourWayActive = false; m11sFourWayAct = default; break;
        }
    }

    private void M11SResetWeaponTimeline()
    {
        m11sWeaponsDiscovered.Clear();
        m11sWeaponsSequence.Clear();
        m11sWeaponMode = M11SSequenceMode.None;
        m11sWeaponExecuting = false;
        m11sWeaponIndex = -1;
        m11sWeaponActivation = default;
        m11sActiveWeaponCast = null;
        m11sNextWeaponPredictedAct = default;
    }

    private void M11SDirector(uint command, uint param1)
    {
        if (!DtSavHas("ArenaChanges") || command != 0x8000000Du || param1 > 0x10u) return;
        switch (param1)
        {
            case 0x01u:
                M04SSetArena(DawntrailSavageCatalog.M11SDefaultArena, DawntrailSavageCatalog.Center, 20f);
                break;
            case 0x02u:
                M04SSetArena(DawntrailSavageCatalog.M11SSplitArena, DawntrailSavageCatalog.Center, DawntrailSavageCatalog.M11SSplitRadius);
                break;
            case 0x08u:
                M04SSetArena(DawntrailSavageCatalog.M11SEastArena, DawntrailSavageCatalog.M11SEastCenter, 20f);
                break;
            case 0x10u:
                M04SSetArena(DawntrailSavageCatalog.M11SWestArena, DawntrailSavageCatalog.M11SWestCenter, 20f);
                break;
        }
    }

    private void UpdateM11S()
    {
        if (DtSavHas("RawSteelTrophyAxe"))
        {
            M10SPruneDeadSpreads(m11sRawAxeSpreads);
            m11sRawAxeStacks.RemoveAll(s => s.Target.Destroyed || s.Target.Actor.Dead);
        }
        if (DtSavHas("RawSteelTrophyScythe"))
        {
            m11sRawScytheBaits.RemoveAll(b => b.Target.Destroyed || b.Target.Actor.Dead);
            m11sRawScytheStacks.RemoveAll(b => b.Target.Destroyed || b.Target.Actor.Dead);
        }
        if (DtSavHas("AssaultEvolvedSword") && m11sSwordActive)
            m11sSwordHealers.RemoveAll(h => h.Destroyed || h.Actor.Dead);
        if (DtSavHas("AssaultEvolvedAxeStack") && m11sAxeStackTarget is { } axeTgt && (axeTgt.Destroyed || axeTgt.Actor.Dead))
        {
            m11sAxeStackTarget = null;
            m11sAxeActivation = default;
        }
        if (DtSavHas("AssaultEvolvedScythe") && m11sScytheActive)
            m11sScythePlayers.RemoveAll(p => p.Destroyed || p.Actor.Dead);
        if (DtSavHas("Comet")) M10SPruneDeadSpreads(m11sCometSpreads);
        if (DtSavHas("CosmicKiss")) M10SPruneDeadSpreads(m11sCosmicSpreads);
        if (DtSavHas("AtomicImpact")) M10SPruneDeadSpreads(m11sAtomicSpreads);
        if (DtSavHas("FireBreath")) m11sFireBreathBaits.RemoveAll(b => b.Target.Actor.Dead);

        if (DtSavHas("Tether1"))
        {
            for (var i = m11sTether1Timers.Count - 1; i >= 0; --i)
                if (m11sTether1Timers[i].Expiry.AddSeconds(1d) <= Now)
                    m11sTether1Timers.RemoveAt(i);
        }
        if (DtSavHas("Tether2"))
        {
            for (var i = m11sTether2Timers.Count - 1; i >= 0; --i)
                if (m11sTether2Timers[i].Expiry.AddSeconds(1d) <= Now)
                    m11sTether2Timers.RemoveAt(i);
        }

        if (DtSavHas("CometTethers"))
        {
            m11sCometInAnyAoe = 0;
            if (m11sCometTethers.Count != 0)
            {
                // Circle(0f): player inside target circle iff DistanceSquared(p, t) == 0f
                foreach (var (slot, p) in SbExLivingParty())
                {
                    if (slot >= 64) continue;
                    for (var j = 0; j < m11sCometTethers.Count; ++j)
                    {
                        var t = m11sCometTethers[j].Player;
                        if (ReferenceEquals(t, p)) continue;
                        if (DistanceSquared(p.Actor.Position, t.Actor.Position) <= 0f)
                        {
                            m11sCometInAnyAoe |= 1UL << slot;
                            break;
                        }
                    }
                }
            }
        }
    }

    private IEnumerable<BozjaActor> M11SDrawAdds()
    {
        foreach (var a in Actors.Values)
            if (!a.Destroyed && a.Actor.Oid is 0x4AF2u or 0x4AF0u or 0x4AF1u or 0x4AEDu or 0x4AEFu && !a.Actor.Dead)
                yield return a;
    }

    private void M11SActionTimeline(BozjaActor actor, ushort id)
    {
        if (!DtSavHas("AssaultWeaponTimeline")) return;
        M11SWeaponType? type = id switch
        {
            0x11D1 => M11SWeaponType.Sword,
            0x11D2 => M11SWeaponType.Axe,
            0x11D3 => M11SWeaponType.Scythe,
            _ => null,
        };
        if (type == null) return;
        var entry = (actor, type.Value);
        m11sWeaponsDiscovered.Add(entry);
        if (m11sWeaponMode == M11SSequenceMode.Timeline)
            m11sWeaponsSequence.Add(entry);
    }

    private void M11SMapEffect(byte index, uint state)
    {
        if (!DtSavHas("MeteorainPortals") || state != 0x00200010u) return;
        Vector3? pos = index switch
        {
            0x16 => new(79f, 0f, 75f),
            0x17 => new(89f, 0f, 75f),
            0x18 => new(111f, 0f, 75f),
            0x19 => new(121f, 0f, 75f),
            _ => null,
        };
        if (pos is { } p) m11sPortals[index] = p;
    }

    private void M11SIcon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (DtSavHas("Comet") && icon == 139u)
            m11sCometSpreads.Add(new(actor, 6f, Now.AddSeconds(5d)));
        if (DtSavHas("FearsomeFireball") && icon == 525u && Actors.GetValueOrDefault(targetId) is { } ft)
            m11sFearsomeLine.Baits.Add((new(actor, ft, RayRectangleTemplate.Symmetric(m11sFearsomeLine.HalfWidth * 2f, m11sFearsomeLine.Length), Now.AddSeconds(m11sFearsomeLine.Delay)), m11sFearsomeLine.MaxCasts));
        if (DtSavHas("CosmicKiss") && icon == 244u)
            m11sCosmicSpreads.Add(new(actor, 4f, Now.AddSeconds(5d)));
        if (DtSavHas("FireBreath") && icon == 244u && Primary != null)
            m11sFireBreathBaits.Add(new(Primary, Actors.GetValueOrDefault(targetId) ?? actor, M11SRect60x6, Now.AddSeconds(5.1d)));
        if (DtSavHas("MassiveMeteor") && icon == 305u)
            m11sMassiveStacks.Add(new(actor, 6f, Now.AddSeconds(5d), 4, 4, 0UL));
        if (DtSavHas("AtomicImpact") && icon == 30u)
            m11sAtomicSpreads.Add(new(actor, 5f, Now.AddSeconds(6d)));
        if (icon == 30u)
        {
            var slot = ViewerSlot(actor);
            if (slot >= 0 && slot != m11sAtomicBaitSlot1 && slot != m11sAtomicBaitSlot2)
            {
                if (m11sAtomicBaitSlot1 < 0) m11sAtomicBaitSlot1 = slot;
                else m11sAtomicBaitSlot2 = slot;
            }
        }
    }

    private void M11STether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule)
    {
        bool Handle(string name) => onlyRule == null ? DtSavHas(name) : onlyRule.Component == name;

        if (Handle("CometTethers") && tether.Id == 356u && Actors.GetValueOrDefault(tether.Target) is { } tgt)
        {
            var (player, enemy) = M11SIsPartyActor(source) ? (source, tgt) : (tgt, source);
            var pSlot = ViewerSlot(player);
            if (!cancel)
            {
                m11sCometTethers.Add((player, enemy));
                if (pSlot is >= 0 and < 64) m11sCometTetherMask |= 1UL << pSlot;
                if (m11sCometTetherAct == default) m11sCometTetherAct = Now;
            }
            else
            {
                m11sCometTethers.Remove((player, enemy));
                if (pSlot is >= 0 and < 64) m11sCometTetherMask &= ~(1UL << pSlot);
            }
        }

        if (Handle("Tether1") && tether.Id == 57u)
            M11SHandleStretchTether(source, tether, cancel, m11sTether1Baits, m11sTether1Timers, m11sTether1OnActor);
        if (Handle("Tether2") && tether.Id == 249u)
            M11SHandleStretchTether(source, tether, cancel, m11sTether2Baits, m11sTether2Timers, m11sTether2OnActor);
    }

    private void M11SHandleStretchTether(
        BozjaActor source,
        (uint Id, ulong Target) tether,
        bool cancel,
        List<(BozjaActor Enemy, BozjaActor Player, DateTime Activation, uint Tid)> baits,
        List<(BozjaActor Player, DateTime Expiry)> timers,
        List<(BozjaActor Player, uint Tid)> onActor)
    {
        if (!Actors.TryGetValue(tether.Target, out var tgt)) return;
        var (player, enemy) = M11SIsPartyActor(source) ? (source, tgt) : (tgt, source);
        if (!cancel)
        {
            DateTime act = default;
            var found = false;
            for (var i = 0; i < timers.Count; ++i)
                if (ReferenceEquals(timers[i].Player, player))
                {
                    act = timers[i].Expiry;
                    found = true;
                    break;
                }
            if (!found)
            {
                act = Now;
                timers.Add((player, act));
            }
            baits.Add((enemy, player, act, tether.Id));
            onActor.Add((player, tether.Id));
        }
        else
        {
            baits.RemoveAll(b => ReferenceEquals(b.Enemy, enemy) && ReferenceEquals(b.Player, player));
            onActor.Remove((tgt, tether.Id));
        }
    }

    private bool M11SIsPartyActor(BozjaActor a)
    {
        foreach (var (_, p) in SbExLivingParty())
            if (ReferenceEquals(p, a))
                return true;
        return Party.Any(m => m.EntityId == a.Actor.Id);
    }

    private bool StartM11S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "DanceOfDomination" when spell.ActionId == 47035u:
                m11sDanceAct = DtSavCastFinish(actor, 6d);
                return true;
            case "RawSteelTrophyAxe" when spell.ActionId == 46114u:
            {
                m11sRawAxeStacks.Clear();
                m11sRawAxeSpreads.Clear();
                var tankAct = DtSavCastFinish(actor, 6.35d);
                var spreadAct = DtSavCastFinish(actor, 7.5d);
                var nonTankMask = M11SNonTankMask();
                BozjaActor? tankTarget = Actors.GetValueOrDefault(actor.Actor.TargetId) is { Destroyed: false, Actor.Dead: false } aggro && EwExTank(aggro)
                    ? aggro : null;
                foreach (var (_, p) in SbExLivingParty())
                {
                    if (EwExTank(p))
                    {
                        tankTarget ??= p;
                        continue;
                    }
                    m11sRawAxeSpreads.Add(new(p, 6f, spreadAct));
                }
                if (tankTarget != null)
                    m11sRawAxeStacks.Add(new(tankTarget, 6f, tankAct, 2, 2, nonTankMask));
                return true;
            }
            case "RawSteelTrophyScythe" when spell.ActionId == 46115u:
            {
                m11sRawScytheBaits.Clear();
                m11sRawScytheStacks.Clear();
                var act = DtSavCastFinish(actor, 7.45d);
                BozjaActor? stackTarget = null;
                foreach (var (_, p) in SbExLivingParty())
                {
                    if (EwExTank(p))
                        m11sRawScytheBaits.Add(new(actor, p, M11SCone45, act));
                    else if (EwExHealer(p) && stackTarget == null)
                        stackTarget = p;
                    else
                        stackTarget ??= p;
                }
                if (stackTarget != null)
                    m11sRawScytheStacks.Add(new(actor, stackTarget, M11SCone15, act, ForbiddenMask: M11STankMask()));
                return true;
            }
            case "AssaultWeaponTimeline":
                switch (spell.ActionId)
                {
                    case 46102u: M11SResetWeaponTimeline(); m11sWeaponMode = M11SSequenceMode.Rotation; return true;
                    case 47085u: M11SResetWeaponTimeline(); m11sWeaponMode = M11SSequenceMode.Timeline; return true;
                    case 46103u:
                        M11SBuildWeaponRotationOrder(spell.Rotation ?? actor.Actor.Rotation);
                        m11sWeaponExecuting = true;
                        m11sWeaponIndex = -1;
                        m11sActiveWeaponCast = null;
                        m11sNextWeaponPredictedAct = DtSavCastFinish(actor, 2.2d);
                        return true;
                    case 47086u:
                        m11sWeaponExecuting = true;
                        m11sWeaponIndex = -1;
                        m11sActiveWeaponCast = null;
                        m11sNextWeaponPredictedAct = DtSavCastFinish(actor, 2.2d);
                        return true;
                    case 46106u or 46104u or 46105u:
                        var shape = spell.ActionId switch
                        {
                            46106u => M11SSwordCross,
                            46104u => M11SCircle8,
                            _ => M11SDonutScythe,
                        };
                        var act = DtSavCastFinish(actor);
                        m11sActiveWeaponCast = new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, act) { ShapeOverride = shape };
                        if (m11sWeaponExecuting)
                        {
                            ++m11sWeaponIndex;
                            m11sWeaponActivation = act;
                            m11sNextWeaponPredictedAct = act.AddSeconds(5.15d);
                        }
                        return true;
                }
                break;
            case "Cometite" when spell.ActionId == 46099u:
                m11sCometiteCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)) { ShapeOverride = M11SCircle6 });
                return true;
            case "CrushingComet" when spell.ActionId == 46101u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } ct)
                    m11sCrushingStacks.Add(new(ct, 6f, DtSavCastFinish(actor), 2, int.MaxValue, 0UL));
                return true;
            case "EyeOfTheHurricane" when spell.ActionId == 46116u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } et)
                    m11sEyeStacks.Add(new(et, 6f, DtSavCastFinish(actor), 2, 2, 0UL));
                return true;
            case "Explosion" when spell.ActionId is 46112u or 47036u:
            {
                var rot = spell.Rotation ?? actor.Actor.Rotation;
                var origin = M11SResolveCenteredLineOrigin(spell.Location, actor.Actor.Position, rot, 30f);
                m11sExplosionCasters.Add(new(++serial, rule, actor, origin, rot, DtSavCastFinish(actor)) { ShapeOverride = M11SRect60x10 });
                return true;
            }
            case "FireAndFury" when spell.ActionId is 46129u or 46128u:
                m11sFireAndFuryCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)) { ShapeOverride = M11SCone45 });
                return true;
            case "GreatWallOfFire" when spell.ActionId == 46123u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } gwt)
                    m11sGreatWallBaits.Add(new(actor, gwt, M11SRect60x6, DtSavCastFinish(actor)));
                return true;
            case "GreatWallOfFireExplosion" when spell.ActionId is 46124u or 46125u or 46126u:
                m11sGreatWallExplosions.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)) { ShapeOverride = M11SRect60x6 });
                return true;
            case "OrbitalOmen" when spell.ActionId == 46131u:
                m11sOrbitalCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)) { ShapeOverride = M11SRect60x10 });
                return true;
            case "Shockwave" when spell.ActionId == 46141u:
                m11sShockwaveCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)) { ShapeOverride = M11SCircle1 });
                return true;
            case "TripleTyrannhilation" when spell.ActionId == 46140u:
                m11sTyrannhilationActive = true;
                m11sTyrannhilationOrigin = spell.Location;
                m11sTyrannhilationCasters.Add(actor);
                M11SRefreshTyrannhilation(rule, DtSavCastFinish(actor));
                return true;
            case "Flatliner" when spell.ActionId == 46143u:
                m11sFlatlinerCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)) { ShapeOverride = M11SFlatlinerRect });
                return true;
            case "FlatlinerKB" when spell.ActionId == 47760u:
                m11sFlatlinerKbs.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)) { ShapeOverride = M11SCircle60 });
                return true;
            case "ExplosionTowers" when spell.ActionId == 46148u:
                m11sExplosionTowers.Add(new(spell.Location, 4f, 2, 2, 0UL, DtSavCastFinish(actor), actor.Actor.Id));
                return true;
            case "MajesticMeteor" when spell.ActionId == 46145u:
                m11sMajesticMeteorCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)) { ShapeOverride = M11SCircle6 });
                return true;
            case "MeteorainPortals" when spell.ActionId == 46150u:
                m11sPortalsArmed = true;
                m11sPortalsAct = DtSavCastFinish(actor);
                return true;
            case "ArcadionAvalanche" when spell.ActionId is 46154u or 46156u or 46158u or 46160u:
                m11sAvalanchePickCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)) { ShapeOverride = M11SAvalancheRect });
                return true;
            case "ArcadionAvalancheSmash" when spell.ActionId is 46155u or 46157u or 46159u or 46161u:
                m11sAvalancheSmashCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)) { ShapeOverride = M11SAvalancheRect });
                return true;
            case "MajesticMeteorStorm" when spell.ActionId == 46165u:
                m11sMajesticStormCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)) { ShapeOverride = M11SCircle6 });
                return true;
            case "MammothMeteor" when spell.ActionId == 46163u:
                m11sMammothCasters.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)) { ShapeOverride = M11SCircle18 });
                if (!m11sAtomicQuadrantLocked && m11sMammothCasters.Count >= 2)
                {
                    var nw = false;
                    for (var i = 0; i < m11sMammothCasters.Count; ++i)
                        if (m11sMammothCasters[i].Origin.Z < 100f && m11sMammothCasters[i].Origin.X < 100f)
                        {
                            nw = true;
                            break;
                        }
                    m11sAtomicNorthIsWest = !nw;
                    m11sAtomicQuadrantLocked = true;
                }
                return true;
            case "CosmicKissTowers" when spell.ActionId == 46166u:
                m11sCosmicTowers.Add(new(spell.Location, 4f, 1, 1, M11SNonTankMask(), DtSavCastFinish(actor), actor.Actor.Id));
                return true;
            case "WeightyImpactTowers" when spell.ActionId == 46167u:
                m11sWeightyTowers.Add(new(spell.Location, 4f, 2, 2, M11STankMask(), DtSavCastFinish(actor), actor.Actor.Id));
                return true;
            case "HeartBreakerTower" when spell.ActionId == 46173u:
                m11sHeartBreakerTowers.Add(new(spell.Location, 4f, 8, 8, 0UL, DtSavCastFinish(actor)));
                return true;
            case "HeartBreakerTower" when spell.ActionId == 46178u:
                m11sHeartBreakerTowers.Clear();
                return true;
            case "TwoWayFireball" when spell.ActionId == 47037u:
                m11sTwoWayAct = DtSavCastFinish(actor);
                m11sTwoWayActive = true;
                return true;
            case "FourWayFireball" when spell.ActionId == 46170u:
                m11sFourWayAct = DtSavCastFinish(actor);
                m11sFourWayActive = true;
                return true;
        }
        return false;
    }

    private void M11SBuildWeaponRotationOrder(float bossRot)
    {
        m11sWeaponsSequence.Clear();
        if (m11sWeaponsDiscovered.Count == 0) return;

        var firstIdx = 0;
        var bestDiff = float.MaxValue;
        for (var i = 0; i < m11sWeaponsDiscovered.Count; ++i)
        {
            var diff = MathF.Abs(M11SNormAngle(m11sWeaponsDiscovered[i].Actor.Actor.Rotation - bossRot));
            if (diff < bestDiff)
            {
                bestDiff = diff;
                firstIdx = i;
            }
        }
        if (bestDiff > 0.05f) firstIdx = 0;
        var first = m11sWeaponsDiscovered[firstIdx];
        m11sWeaponsSequence.Add(first);

        var secondIdx = -1;
        var bestVecDiff = 0.15f;
        for (var i = 0; i < m11sWeaponsDiscovered.Count; ++i)
        {
            if (i == firstIdx) continue;
            var cand = m11sWeaponsDiscovered[i];
            var dx = cand.Actor.Actor.Position.X - first.Actor.Actor.Position.X;
            var dz = cand.Actor.Actor.Position.Z - first.Actor.Actor.Position.Z;
            if (dx * dx + dz * dz <= 1f) continue;
            var expectedRot = DtSavAngleFromDir(dx, dz);
            var diff = MathF.Abs(M11SNormAngle(cand.Actor.Actor.Rotation - expectedRot));
            if (diff < bestVecDiff)
            {
                bestVecDiff = diff;
                secondIdx = i;
            }
        }
        if (secondIdx < 0)
        {
            var bestCw = float.MaxValue;
            for (var i = 0; i < m11sWeaponsDiscovered.Count; ++i)
            {
                if (i == firstIdx) continue;
                var cw = M11SCwDelta(first.Actor.Actor.Rotation, m11sWeaponsDiscovered[i].Actor.Actor.Rotation);
                if (cw > 0f && cw < bestCw)
                {
                    bestCw = cw;
                    secondIdx = i;
                }
            }
        }
        if (secondIdx >= 0) m11sWeaponsSequence.Add(m11sWeaponsDiscovered[secondIdx]);
        for (var i = 0; i < m11sWeaponsDiscovered.Count; ++i)
            if (i != firstIdx && i != secondIdx)
                m11sWeaponsSequence.Add(m11sWeaponsDiscovered[i]);
    }

    private static float M11SNormAngle(float r)
    {
        r %= 2f * MathF.PI;
        if (r > MathF.PI) r -= 2f * MathF.PI;
        else if (r < -MathF.PI) r += 2f * MathF.PI;
        return r;
    }

    private static float M11SCwDelta(float from, float to)
    {
        var twoPi = 2f * MathF.PI;
        var diff = (from - to) % twoPi;
        if (diff < 0f) diff += twoPi;
        return diff;
    }

    private bool FinishM11S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "AssaultWeaponTimeline" when spell.ActionId is 46104u or 46105u or 46106u:
                if (m11sActiveWeaponCast != null && ReferenceEquals(m11sActiveWeaponCast.Source, actor))
                    m11sActiveWeaponCast = null;
                if (m11sWeaponExecuting && ((m11sWeaponMode == M11SSequenceMode.Rotation && m11sWeaponIndex >= 2)
                    || (m11sWeaponMode == M11SSequenceMode.Timeline && m11sWeaponIndex >= 5)))
                    m11sWeaponExecuting = false;
                return true;
            case "AssaultEvolvedSword" when spell.ActionId == 46106u && m11sSwordActive:
                m11sSwordActive = false;
                m11sSwordActivation = default;
                m11sSwordHealers.Clear();
                return true;
            case "AssaultEvolvedAxeStack" when spell.ActionId == 46104u && m11sAxeStackTarget != null:
                m11sAxeStackTarget = null;
                m11sAxeActivation = default;
                return true;
            case "AssaultEvolvedScythe" when spell.ActionId == 46105u && m11sScytheActive:
                m11sScytheActive = false;
                m11sScytheActivation = default;
                m11sScythePlayers.Clear();
                return true;
            case "Cometite" when spell.ActionId == 46099u:
                m11sCometiteCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "CrushingComet" when spell.ActionId == 46101u:
                for (var i = 0; i < m11sCrushingStacks.Count; ++i)
                    if (m11sCrushingStacks[i].Target.Actor.Id == spell.TargetId) { m11sCrushingStacks.RemoveAt(i); break; }
                return true;
            case "EyeOfTheHurricane" when spell.ActionId == 46116u:
                for (var i = 0; i < m11sEyeStacks.Count; ++i)
                    if (m11sEyeStacks[i].Target.Actor.Id == spell.TargetId) { m11sEyeStacks.RemoveAt(i); break; }
                return true;
            case "Explosion" when spell.ActionId is 46112u or 47036u:
                m11sExplosionCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "FireAndFury" when spell.ActionId is 46129u or 46128u:
                m11sFireAndFuryCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "GreatWallOfFireExplosion" when spell.ActionId is 46124u or 46125u or 46126u:
                m11sGreatWallExplosions.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "OrbitalOmen" when spell.ActionId == 46131u:
                m11sOrbitalCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "Shockwave" when spell.ActionId == 46141u:
                m11sShockwaveCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "TripleTyrannhilation" when spell.ActionId == 46140u:
                if (m11sTyrannhilationActive)
                    M11SRebuildTyrannhilation(rule);
                return true;
            case "Flatliner" when spell.ActionId == 46143u:
                m11sFlatlinerCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "FlatlinerKB" when spell.ActionId == 47760u:
                m11sFlatlinerKbs.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "ExplosionTowers" when spell.ActionId == 46148u:
                m11sExplosionTowers.RemoveAll(t => t.ActorId == actor.Actor.Id);
                return true;
            case "MajesticMeteor" when spell.ActionId == 46145u:
                m11sMajesticMeteorCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "ArcadionAvalanche" when spell.ActionId is 46154u or 46156u or 46158u or 46160u:
                m11sAvalanchePickCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "ArcadionAvalancheSmash" when spell.ActionId is 46155u or 46157u or 46159u or 46161u:
                m11sAvalancheSmashCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "MajesticMeteorStorm" when spell.ActionId == 46165u:
                m11sMajesticStormCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "MammothMeteor" when spell.ActionId == 46163u:
                m11sMammothCasters.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "CosmicKissTowers" when spell.ActionId == 46166u:
                m11sCosmicTowers.RemoveAll(t => t.ActorId == actor.Actor.Id);
                return true;
            case "WeightyImpactTowers" when spell.ActionId == 46167u:
                m11sWeightyTowers.RemoveAll(t => t.ActorId == actor.Actor.Id);
                return true;
        }
        return false;
    }

    private void M11SEffect(BozjaActor caster, uint action, ulong target, Vector3? point)
    {
        if (DtSavHas("DanceOfDomination") && action is 46110u or 46111u or 46113u or 47082u)
            m11sDanceAct = default;
        if (DtSavHas("RawSteelTrophyAxe"))
        {
            if (action == 46091u)
            {
                m11sRawAxeStacks.Clear();
                ++m11sRawAxeCasts;
            }
            else if (action == 46092u)
            {
                M10SRemoveSpreadByTarget(m11sRawAxeSpreads, target);
                ++m11sRawAxeCasts;
            }
        }
        if (DtSavHas("RawSteelTrophyScythe"))
        {
            if (action == 46095u)
                m11sRawScytheBaits.Clear();
            else if (action == 46096u)
                m11sRawScytheStacks.Clear();
        }

        if (DtSavHas("AssaultEvolvedSword"))
        {
            if (action == 46405u)
            {
                m11sSwordActive = true;
                m11sSwordOrigin = (point ?? default) with { Y = 0f };
                m11sSwordActivation = Now.AddSeconds(1.85d);
                m11sSwordHealers.Clear();
                foreach (var (_, p) in SbExLivingParty())
                    if (EwExHealer(p)) m11sSwordHealers.Add(p);
                if (m11sSwordHealers.Count == 0)
                    foreach (var (_, p) in SbExLivingParty())
                    {
                        m11sSwordHealers.Add(p);
                        if (m11sSwordHealers.Count >= 2) break;
                    }
            }
            else if (action == 46109u)
            {
                m11sSwordActive = false;
                m11sSwordActivation = default;
                m11sSwordHealers.Clear();
            }
        }
        if (DtSavHas("AssaultEvolvedAxeStack"))
        {
            if (action == 46403u)
            {
                m11sAxeStackTarget = null;
                BozjaActor? fallback = null;
                foreach (var (_, p) in SbExLivingParty())
                {
                    fallback ??= p;
                    if (EwExHealer(p)) { m11sAxeStackTarget = p; break; }
                }
                m11sAxeStackTarget ??= fallback;
                m11sAxeActivation = m11sAxeStackTarget != null ? Now.AddSeconds(1.85d) : default;
            }
            else if (action == 46107u)
            {
                m11sAxeStackTarget = null;
                m11sAxeActivation = default;
            }
        }
        if (DtSavHas("AssaultEvolvedScythe"))
        {
            if (action == 46404u)
            {
                m11sScytheActive = true;
                m11sScytheOrigin = (point ?? default) with { Y = 0f };
                m11sScytheActivation = Now.AddSeconds(1.85d);
                m11sScythePlayers.Clear();
                foreach (var (_, p) in SbExLivingParty()) m11sScythePlayers.Add(p);
            }
            else if (action == 46108u)
            {
                m11sScytheActive = false;
                m11sScytheActivation = default;
                m11sScythePlayers.Clear();
            }
        }
        if (DtSavHas("Comet") && action == 46100u) M10SRemoveSpreadByTarget(m11sCometSpreads, target);
        if (DtSavHas("GreatWallOfFire") && action == 46123u)
            for (var i = 0; i < m11sGreatWallBaits.Count; ++i)
                if (ReferenceEquals(m11sGreatWallBaits[i].Source, caster)) { m11sGreatWallBaits.RemoveAt(i); break; }
        if (DtSavHas("FearsomeFireball") && action == 46138u)
            FtbLineStackEffect(caster, action, target, m11sFearsomeLine);
        if (DtSavHas("MaelstromGustCones") && action == 46119u) m11sGustResolved = true;
        if (DtSavHas("CometTethers") && action == 46134u) m11sCometTetherAct = default;
        if (DtSavHas("CosmicKiss") && action == 46133u) M10SRemoveSpreadByTarget(m11sCosmicSpreads, target);
        if (DtSavHas("FireBreath") && action == 46151u && m11sFireBreathBaits.Count != 0) m11sFireBreathBaits.RemoveAt(0);
        if (DtSavHas("MeteorainPortals") && action == 46146u)
        {
            m11sPortalsArmed = false;
            m11sPortals.Clear();
        }
        if (DtSavHas("MassiveMeteor") && action == 46153u)
        {
            if (m11sMassiveStacks.Count == 1 && m11sMassiveStacks[0].Target.Actor.Id != target && Actors.GetValueOrDefault(target) is { } nt)
                m11sMassiveStacks[0] = m11sMassiveStacks[0] with { Target = nt };
            if (++m11sMassiveCastCounter == 5)
            {
                M10SRemoveIconStack(m11sMassiveStacks, target);
                m11sMassiveCastCounter = 0;
            }
        }
        if (DtSavHas("AtomicImpact") && action == 46164u) M10SRemoveSpreadByTarget(m11sAtomicSpreads, target);
        if (action == 46164u)
        {
            var slot = Actors.GetValueOrDefault(target) is { } at ? ViewerSlot(at) : -1;
            if (slot == m11sAtomicBaitSlot1) ++m11sAtomicBaitCount1;
            else if (slot == m11sAtomicBaitSlot2) ++m11sAtomicBaitCount2;
        }
        if (DtSavHas("HeartBreakerTower") && action == 46175u) m11sHeartBreakerTowers.Clear();
        if (DtSavHas("TwoWayFireball") && action == 47037u) m11sTwoWayActive = false;
        if (DtSavHas("FourWayFireball") && action == 46170u) m11sFourWayActive = false;
        if (DtSavHas("MeteorainComets"))
        {
            if (action is 46136u or 46142u) m11sConsumedComets.Add(caster.Actor.Id);
            else if (action == 46176u) m11sCometsActive = false;
        }
        if (DtSavHas("TripleTyrannhilation"))
        {
            if (action == 46141u && m11sTyrannhilationActive)
                M11SRebuildTyrannhilation(DtSavRule("TripleTyrannhilation")!);
            else if (action == 46176u)
            {
                m11sTyrannhilationActive = false;
                m11sTyrannhilationOrigin = null;
                m11sTyrannhilationSafezone = null;
            }
        }
    }

    private static void M10SRemoveSpreadByTarget(List<EwExSpreadEntry> spreads, ulong target)
    {
        for (var i = 0; i < spreads.Count; ++i)
            if (spreads[i].Target.Actor.Id == target) { spreads.RemoveAt(i); return; }
        if (spreads.Count != 0) spreads.RemoveAt(0);
    }

    private BozjaActor[] M11SValidComets()
    {
        var res = new List<BozjaActor>(4);
        foreach (var a in Actors.Values)
        {
            if (a.Destroyed || a.Actor.Oid != 0x4AEDu || a.Actor.Dead) continue;
            if (DistanceSquared(a.Actor.Position, Center) < 0.01f) continue;
            if (m11sConsumedComets.Contains(a.Actor.Id)) continue;
            res.Add(a);
        }
        res.Sort(static (a, b) => a.BirthOrder.CompareTo(b.BirthOrder));
        return [.. res];
    }

    private void M11SRefreshTyrannhilation(BozjaRule rule, DateTime act)
    {
        m11sTyrannhilationSafezone = null;
        if (m11sTyrannhilationOrigin is not { } orig) return;
        var blockers = M11SValidComets();
        if (blockers.Length == 0 || m11sTyrannhilationCasters.Count == 0) return;
        m11sTyrannhilationSafezone = new(++serial, rule, m11sTyrannhilationCasters[0], Center, 0f, act)
        {
            ShapeOverride = new BozjaMeteorTemplate(new(Center, orig, blockers, 60f, false, sourceIndexedDistance: true)),
        };
    }

    private void M11SRebuildTyrannhilation(BozjaRule rule)
    {
        if (m11sTyrannhilationOrigin is not { } orig) return;
        var blockers = M11SValidComets();
        if (blockers.Length == 0)
        {
            m11sTyrannhilationSafezone = null;
            return;
        }
        var src = m11sTyrannhilationCasters.FirstOrDefault() ?? Primary;
        if (src == null) return;
        m11sTyrannhilationSafezone = new(++serial, rule, src, Center, 0f, Now.AddSeconds(2d))
        {
            ShapeOverride = new BozjaMeteorTemplate(new(Center, orig, blockers, 60f, false, sourceIndexedDistance: true)),
        };
    }

    private static Vector3 M11SResolveCenteredLineOrigin(Vector3 castLocation, Vector3 actorPosition, float rotation, float halfLength)
    {
        // 46112/47036 (CastType=12, TargetArea=false) helpers stand at beam center while ActorCast.Pos is 30y behind.
        // Fallback reconstructs rear edge if a pre-fix replay or mid-cast join lacked packet Pos.
        if (castLocation == default || DistanceSquared(castLocation, actorPosition) < 1f)
        {
            var (sin, cos) = MathF.SinCos(rotation);
            return new(actorPosition.X - halfLength * sin, actorPosition.Y, actorPosition.Z - halfLength * cos);
        }
        return castLocation;
    }

    private ulong M11STankMask()
    {
        ulong mask = 0;
        foreach (var (slot, p) in SbExLivingParty())
            if (slot is >= 0 and < 64 && EwExTank(p)) mask |= 1UL << slot;
        return mask;
    }

    private ulong M11SNonTankMask()
    {
        ulong mask = 0;
        foreach (var (slot, p) in SbExLivingParty())
            if (slot is >= 0 and < 64 && !EwExTank(p)) mask |= 1UL << slot;
        return mask;
    }

    private List<EwExBait> M11SFireballBaits(BozjaRule rule, int count)
    {
        var res = new List<EwExBait>(4);
        if (Primary == null) return res;
        var act = rule.Component == "TwoWayFireball" ? m11sTwoWayAct : m11sFourWayAct;
        var sorted = new List<(BozjaActor Actor, float DistSq)>(8);
        foreach (var (_, p) in SbExLivingParty())
            sorted.Add((p, DistanceSquared(p.Actor.Position, Primary.Actor.Position)));
        sorted.Sort(static (a, b) => a.DistSq.CompareTo(b.DistSq));
        for (var i = 0; i < sorted.Count && i < count; ++i)
            res.Add(new(Primary, sorted[i].Actor, M11SRect60x6, act));
        return res;
    }

    private List<EwExBait> M11SStretchToEwBaits(List<(BozjaActor Enemy, BozjaActor Player, DateTime Activation, uint Tid)> src)
    {
        var res = new List<EwExBait>(src.Count);
        for (var i = 0; i < src.Count; ++i)
            res.Add(new(src[i].Enemy, src[i].Player, M11SRect60x10, src[i].Activation));
        return res;
    }

    private Vector3 M11SAtomicNextTarget(int slot, BozjaActor actor)
    {
        var north = actor.Actor.Position.Z < 100f;
        var index = slot == m11sAtomicBaitSlot1 ? m11sAtomicBaitCount1 : m11sAtomicBaitCount2;
        if (index >= 6) return Center;
        return north
            ? (m11sAtomicNorthIsWest ? M11SNorthPathWest[index] : M11SNorthPathEast[index])
            : (m11sAtomicNorthIsWest ? M11SSouthPathWest[index] : M11SSouthPathEast[index]);
    }

    private static void M11SEmitWindowed(List<BozjaCast> casters, List<BozjaAoe> dst, int maxCasts, int? maxDanger, double? riskySecs, DateTime now)
    {
        var max = Math.Min(casters.Count, maxCasts);
        var useDanger = maxDanger != null && casters.Count > maxDanger.Value;
        for (var i = 0; i < max; ++i)
        {
            var c = casters[i];
            var risky = riskySecs == null || (c.Activation - now).TotalSeconds <= riskySecs.Value;
            var danger = useDanger && i < maxDanger!.Value;
            dst.Add(new(c, Danger: danger, Risky: risky));
        }
    }

    private IEnumerable<BozjaAoe> M11SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "RawSteelTrophyScythe":
                foreach (var a in EwExBaitVisible(viewer, rule, m11sRawScytheBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                foreach (var a in DtSavBaitStackVisible(viewer, rule, m11sRawScytheStacks)) yield return a;
                break;
            case "AssaultFloorPredictor":
                if (m11sActiveWeaponCast is { } activeCast && Now < activeCast.Activation)
                {
                    yield return new(SbExMakeCast(rule, activeCast.Source, activeCast.ShapeOverride!, activeCast.Origin, activeCast.Rotation, activeCast.Activation), Danger: true, Risky: true);
                    var next = m11sWeaponIndex + 1;
                    if (m11sWeaponExecuting && next >= 0 && next < m11sWeaponsSequence.Count)
                    {
                        var e = m11sWeaponsSequence[next];
                        yield return new(SbExMakeCast(rule, e.Actor, M11SWeaponShape(e.Type), e.Actor.Actor.Position, e.Actor.Actor.Rotation, DateTime.MaxValue), Danger: false, Risky: false);
                    }
                }
                else if (m11sWeaponExecuting)
                {
                    var next = m11sWeaponIndex + 1;
                    if (next >= 0 && next < m11sWeaponsSequence.Count)
                    {
                        var e = m11sWeaponsSequence[next];
                        var predAct = m11sNextWeaponPredictedAct != default ? m11sNextWeaponPredictedAct : Now.AddSeconds(2d);
                        yield return new(SbExMakeCast(rule, e.Actor, M11SWeaponShape(e.Type), e.Actor.Actor.Position, e.Actor.Actor.Rotation, predAct), Danger: true, Risky: true);
                    }
                }
                break;
            case "AssaultEvolvedSword" when m11sSwordActive && Primary != null:
            {
                var viewerIsTarget = m11sSwordHealers.Any(h => ReferenceEquals(h, viewer));
                for (var i = 0; i < m11sSwordHealers.Count; ++i)
                {
                    var h = m11sSwordHealers[i];
                    var rot = DtSavAngleFromDir(h.Actor.Position.X - m11sSwordOrigin.X, h.Actor.Position.Z - m11sSwordOrigin.Z);
                    var safe = !viewerIsTarget || ReferenceEquals(h, viewer);
                    yield return new(SbExMakeCast(rule, Primary, M11SRect60x6, m11sSwordOrigin, rot, m11sSwordActivation), false, SafeColor: safe);
                }
                break;
            }
            case "AssaultEvolvedScythe" when m11sScytheActive && Primary != null:
                for (var i = 0; i < m11sScythePlayers.Count; ++i)
                {
                    var p = m11sScythePlayers[i];
                    if (ReferenceEquals(p, viewer)) continue;
                    var rot = DtSavAngleFromDir(p.Actor.Position.X - m11sScytheOrigin.X, p.Actor.Position.Z - m11sScytheOrigin.Z);
                    yield return new(SbExMakeCast(rule, Primary, M11SCone10, m11sScytheOrigin, rot, m11sScytheActivation), false);
                }
                break;
            case "Cometite":
            {
                var list = new List<BozjaAoe>();
                M11SEmitWindowed(m11sCometiteCasters, list, 24, 8, null, Now);
                foreach (var a in list) yield return a;
                break;
            }
            case "MajesticMeteorStorm":
            {
                var list = new List<BozjaAoe>();
                M11SEmitWindowed(m11sMajesticStormCasters, list, 36, 6, null, Now);
                foreach (var a in list) yield return a;
                break;
            }
            case "MajesticMeteor":
            {
                var list = new List<BozjaAoe>();
                M11SEmitWindowed(m11sMajesticMeteorCasters, list, 24, 8, null, Now);
                foreach (var a in list) yield return a;
                break;
            }
            case "OrbitalOmen":
            {
                var list = new List<BozjaAoe>();
                M11SEmitWindowed(m11sOrbitalCasters, list, 4, 2, null, Now);
                foreach (var a in list) yield return a;
                break;
            }
            case "ArcadionAvalancheSmash":
            {
                var list = new List<BozjaAoe>();
                M11SEmitWindowed(m11sAvalancheSmashCasters, list, int.MaxValue, null, 5d, Now);
                foreach (var a in list) yield return a;
                break;
            }
            case "Explosion":
                for (var i = 0; i < m11sExplosionCasters.Count; ++i) yield return new(m11sExplosionCasters[i], false);
                break;
            case "FireAndFury":
                for (var i = 0; i < m11sFireAndFuryCasters.Count; ++i) yield return new(m11sFireAndFuryCasters[i], false);
                break;
            case "GreatWallOfFire":
                foreach (var a in EwExBaitVisible(viewer, rule, m11sGreatWallBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "GreatWallOfFireExplosion":
                for (var i = 0; i < m11sGreatWallExplosions.Count; ++i) yield return new(m11sGreatWallExplosions[i], false);
                break;
            case "FearsomeFireball":
                foreach (var a in FtbLineStackVisible(viewer, rule, m11sFearsomeLine)) yield return a;
                break;
            case "Shockwave":
                for (var i = 0; i < m11sShockwaveCasters.Count; ++i) yield return new(m11sShockwaveCasters[i], false);
                break;
            case "Flatliner":
                for (var i = 0; i < m11sFlatlinerCasters.Count; ++i) yield return new(m11sFlatlinerCasters[i], false);
                break;
            case "ArcadionAvalanche":
                for (var i = 0; i < m11sAvalanchePickCasters.Count; ++i) yield return new(m11sAvalanchePickCasters[i], false);
                break;
            case "MammothMeteor":
                for (var i = 0; i < m11sMammothCasters.Count; ++i) yield return new(m11sMammothCasters[i], false);
                break;
            case "AtomicImpactVoidZones":
                foreach (var z in M10SVoidActors(0x1EBF24u))
                    yield return new(SbExMakeCast(rule, z, M11SCircle5, z.Actor.Position, z.Actor.Rotation, default), false);
                break;
            case "MaelstromVoidZones":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid == 0x4AEFu)
                        yield return new(SbExMakeCast(rule, a, M11SCircle4, a.Actor.Position, 0f, default), Danger: true);
                break;
            case "MaelstromGustCones" when !m11sGustResolved:
            {
                var maelstroms = new List<BozjaActor>(4);
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid == 0x4AEFu)
                        maelstroms.Add(a);
                if (maelstroms.Count < 4) break;
                for (var i = 0; i < maelstroms.Count; ++i)
                {
                    var m = maelstroms[i];
                    var near = SbExLivingParty().OrderBy(p => DistanceSquared(p.Actor.Actor.Position, m.Actor.Position)).Take(2);
                    foreach (var (_, p) in near)
                    {
                        var rot = DtSavAngleFromDir(p.Actor.Position.X - m.Actor.Position.X, p.Actor.Position.Z - m.Actor.Position.Z);
                        yield return new(SbExMakeCast(rule, m, M11SCone45, m.Actor.Position, rot, default), false);
                    }
                }
                break;
            }
            case "TripleTyrannhilation" when m11sTyrannhilationSafezone != null:
                yield return new(m11sTyrannhilationSafezone, false, SafeColor: true);
                break;
            case "Tether1":
                foreach (var a in EwExBaitVisible(viewer, rule, M11SStretchToEwBaits(m11sTether1Baits), false)) yield return a;
                break;
            case "Tether2":
                foreach (var a in EwExBaitVisible(viewer, rule, M11SStretchToEwBaits(m11sTether2Baits), false)) yield return a;
                break;
            case "FireBreath":
                foreach (var a in EwExBaitVisible(viewer, rule, m11sFireBreathBaits, false)) yield return a;
                break;
            case "ExplosionTowers":
                foreach (var a in DtSavTowerVisible(viewer, rule, m11sExplosionTowers)) yield return a;
                break;
            case "CosmicKissTowers":
                foreach (var a in DtSavTowerVisible(viewer, rule, m11sCosmicTowers)) yield return a;
                break;
            case "WeightyImpactTowers":
                foreach (var a in DtSavTowerVisible(viewer, rule, m11sWeightyTowers)) yield return a;
                break;
            case "HeartBreakerTower":
                foreach (var a in DtSavTowerVisible(viewer, rule, m11sHeartBreakerTowers)) yield return a;
                break;
            case "MeteorainPortals" when m11sPortalsArmed && Primary != null:
                foreach (var p in m11sPortals.Values)
                    yield return new(SbExMakeCast(rule, Primary, M11SRect60x10, p, 0f, m11sPortalsAct), false);
                break;
            case "TwoWayFireball" when m11sTwoWayActive:
                foreach (var a in DtSavBaitStackVisible(viewer, rule, M11SFireballBaits(rule, 2))) yield return a;
                break;
            case "FourWayFireball" when m11sFourWayActive:
                foreach (var a in DtSavBaitStackVisible(viewer, rule, M11SFireballBaits(rule, 4))) yield return a;
                break;
        }
    }

    private static GeometryTemplate M11SWeaponShape(M11SWeaponType t) => t switch
    {
        M11SWeaponType.Sword => M11SSwordCross,
        M11SWeaponType.Axe => M11SCircle8,
        _ => M11SDonutScythe,
    };

    private IEnumerable<BozjaHint> M11SHints(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "RawSteelTrophyAxe":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m11sRawAxeStacks, m11sRawAxeSpreads)) yield return h;
                break;
            case "RawSteelTrophyScythe":
                foreach (var h in EwExBaitHints(viewer, m11sRawScytheBaits, false, 0UL)) yield return h;
                foreach (var h in DtSavBaitStackHints(viewer, m11sRawScytheStacks)) yield return h;
                break;
            case "AssaultEvolvedSword" when m11sSwordActive:
                yield return new("Stack in light parties", true);
                break;
            case "AssaultEvolvedAxeStack" when m11sAxeStackTarget != null:
                yield return new("Party stack", !SbExInCircle(viewer.Actor.Position, m11sAxeStackTarget.Actor.Position, 6f));
                break;
            case "AssaultEvolvedScythe" when m11sScytheActive:
                yield return new("Spread cones, stay in donut", true);
                break;
            case "Comet":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m11sCometSpreads)) yield return h;
                break;
            case "CrushingComet":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m11sCrushingStacks, [])) yield return h;
                break;
            case "EyeOfTheHurricane":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m11sEyeStacks, [])) yield return h;
                break;
            case "GreatWallOfFire":
                foreach (var h in EwExBaitHints(viewer, m11sGreatWallBaits, false, 0UL)) yield return h;
                break;
            case "FearsomeFireball":
                foreach (var h in FtbLineStackHints(viewer, m11sFearsomeLine)) yield return h;
                break;
            case "CometTethers" when m11sCometTetherMask != 0:
                if (EwExTank(viewer))
                {
                    if (vSlot is >= 0 and < 64 && (m11sCometTetherMask & (1UL << vSlot)) == 0)
                    {
                        yield return new("Grab the tether!");
                        break;
                    }
                    foreach (var (_, p) in SbExLivingParty())
                    {
                        if (ReferenceEquals(p, viewer)) continue;
                        if (DistanceSquared(viewer.Actor.Position, p.Actor.Position) <= 0f)
                        {
                            yield return new("GTFO from raid!");
                            break;
                        }
                    }
                }
                else
                {
                    if (vSlot is >= 0 and < 64 && (m11sCometTetherMask & (1UL << vSlot)) != 0)
                        yield return new("Hit by tankbuster");
                    if (vSlot is >= 0 and < 64 && (m11sCometInAnyAoe & (1UL << vSlot)) != 0)
                        yield return new("GTFO from tankbuster!");
                }
                break;
            case "TripleTyrannhilation":
                if (m11sTyrannhilationSafezone is { } safe && m11sTyrannhilationOrigin is { } orig
                    && DistanceSquared(viewer.Actor.Position, orig) < 3600f && !safe.Contains(viewer.Actor.Position))
                    yield return new("Hide behind obstacle!");
                break;
            case "FlatlinerKB":
                foreach (var (_, to) in M11SMovements(viewer, rule))
                    if (!Arena.Contains(to, 0f)) { yield return new("About to be knocked into danger!"); break; }
                break;
            case "ExplosionTowers":
                foreach (var h in DtSavTowerHints(viewer, m11sExplosionTowers)) yield return h;
                break;
            case "ExplosionTowerKnockback":
                foreach (var (_, to) in M11SMovements(viewer, rule))
                    if (!Arena.Contains(to, 0f)) { yield return new("About to be knocked into danger!"); break; }
                break;
            case "CosmicKiss":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m11sCosmicSpreads)) yield return h;
                break;
            case "Tether1":
                foreach (var h in M11SStretchTetherHints(viewer, m11sTether1Baits, m11sTether1OnActor, 57u)) yield return h;
                break;
            case "Tether2":
                foreach (var h in M11SStretchTetherHints(viewer, m11sTether2Baits, m11sTether2OnActor, 249u)) yield return h;
                break;
            case "FireBreath":
                foreach (var h in EwExBaitHints(viewer, m11sFireBreathBaits, false, 0UL)) yield return h;
                break;
            case "MassiveMeteor":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m11sMassiveStacks, [])) yield return h;
                break;
            case "AtomicImpact":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m11sAtomicSpreads)) yield return h;
                break;
            case "CosmicKissTowers":
                foreach (var h in DtSavTowerHints(viewer, m11sCosmicTowers)) yield return h;
                break;
            case "WeightyImpactTowers":
                foreach (var h in DtSavTowerHints(viewer, m11sWeightyTowers)) yield return h;
                break;
            case "HeartBreakerTower":
                foreach (var h in DtSavTowerHints(viewer, m11sHeartBreakerTowers)) yield return h;
                break;
            case "TwoWayFireball" when m11sTwoWayActive:
                foreach (var h in DtSavBaitStackHints(viewer, M11SFireballBaits(rule, 2))) yield return h;
                break;
            case "FourWayFireball" when m11sFourWayActive:
                foreach (var h in DtSavBaitStackHints(viewer, M11SFireballBaits(rule, 4))) yield return h;
                break;
        }
    }

    private IEnumerable<BozjaHint> M11SStretchTetherHints(
        BozjaActor viewer,
        List<(BozjaActor Enemy, BozjaActor Player, DateTime Activation, uint Tid)> baits,
        List<(BozjaActor Player, uint Tid)> onActor,
        uint tid)
    {
        if (baits.Count == 0) yield break;
        for (var i = 0; i < baits.Count; ++i)
        {
            var b = baits[i];
            if (!ReferenceEquals(b.Player, viewer) || b.Enemy.Actor.Dead) continue;
            var dSq = DistanceSquared(b.Enemy.Actor.Position, viewer.Actor.Position);
            if (dSq < 1600f && onActor.Contains((viewer, tid)))
                yield return new("Stretch tether further!", true);
            else if (dSq >= 1600f || onActor.Contains((viewer, tid)))
                yield return new("Tether is stretched!", false);
            yield break;
        }
    }

    private IEnumerable<string> M11SGlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "CrownOfArcadia" when Casts.Any(c => c.Rule == rule):
            case "OneAndOnly" when Casts.Any(c => c.Rule == rule):
                yield return "Raidwide";
                break;
            case "UltimateTrophyWeapons" when Casts.Any(c => c.Rule == rule):
                yield return "Ultimate Trophy Weapons";
                break;
            case "Charybdistopia" when Casts.Any(c => c.Rule == rule):
                yield return "Set hp to 1";
                break;
            case "DanceOfDomination" when m11sDanceAct != default:
                yield return "Multi-hit Raidwide";
                break;
            case "GreatWallOfFire" when m11sGreatWallBaits.Count != 0:
                yield return "Tankbuster cleave";
                break;
        }
    }

    private IEnumerable<BozjaZone> M11SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "AssaultFloorPredictor" or "AssaultEvolvedScythe"
                or "Cometite" or "Explosion" or "FireAndFury" or "GreatWallOfFireExplosion"
                or "OrbitalOmen" or "Shockwave" or "Flatliner" or "MajesticMeteor"
                or "ArcadionAvalanche" or "ArcadionAvalancheSmash" or "MajesticMeteorStorm"
                or "MammothMeteor" or "MaelstromVoidZones"
                or "MaelstromGustCones" or "TripleTyrannhilation" or "MeteorainPortals":
            {
                var idx = 0;
                foreach (var a in M11SVisible(viewer, rule))
                    if (a.Risky)
                        yield return new($"m11s/{rule.Component}/{idx++}", rule.Component, a.Cast.Activation, a.Cast.Shape, a.Cast.Origin, a.Cast.Rotation);
                break;
            }
            case "AssaultEvolvedSword" when m11sSwordActive:
            {
                var viewerIsTarget = m11sSwordHealers.Any(h => ReferenceEquals(h, viewer));
                for (var i = 0; i < m11sSwordHealers.Count; ++i)
                {
                    var h = m11sSwordHealers[i];
                    var rot = DtSavAngleFromDir(h.Actor.Position.X - m11sSwordOrigin.X, h.Actor.Position.Z - m11sSwordOrigin.Z);
                    if (viewerIsTarget)
                    {
                        if (!ReferenceEquals(h, viewer))
                            yield return new($"m11s/AssaultEvolvedSword/avoid/{i}", rule.Component, m11sSwordActivation, M11SRect60x6, m11sSwordOrigin, rot);
                    }
                    else
                    {
                        yield return new($"m11s/AssaultEvolvedSword/goal/{i}", rule.Component, m11sSwordActivation, M11SRect60x6, m11sSwordOrigin, rot, Goal: true, GoalPriority: 100);
                    }
                }
                break;
            }
            case "AssaultEvolvedAxeStack" when m11sAxeStackTarget != null && !ReferenceEquals(viewer, m11sAxeStackTarget):
                yield return new("m11s/AssaultEvolvedAxeStack/goal", rule.Component, m11sAxeActivation, M11SCircle6, m11sAxeStackTarget.Actor.Position, 0f, Goal: true, GoalPriority: 100);
                break;
            case "AtomicImpactVoidZones":
            {
                var idx = 0;
                foreach (var z in M10SVoidActors(0x1EBF24u))
                    yield return new($"m11s/atomicvoid/{idx++}", rule.Component, default, M11SCircle5, z.Actor.Position, 0f, Obstacle: true);
                break;
            }
            case "RawSteelTrophyAxe":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m11sRawAxeStacks, m11sRawAxeSpreads)) yield return z;
                break;
            case "RawSteelTrophyScythe":
                foreach (var z in EwExBaitNavigation(viewer, rule, m11sRawScytheBaits, false)) yield return z;
                foreach (var z in DtSavBaitStackNavigation(viewer, rule, m11sRawScytheStacks)) yield return z;
                break;
            case "Comet":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m11sCometSpreads)) yield return z;
                break;
            case "CrushingComet":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m11sCrushingStacks, [])) yield return z;
                break;
            case "EyeOfTheHurricane":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m11sEyeStacks, [])) yield return z;
                break;
            case "GreatWallOfFire":
                foreach (var z in M11SBaitRectNavigation(viewer, rule, m11sGreatWallBaits)) yield return z;
                break;
            case "FearsomeFireball":
                foreach (var z in FtbLineStackNavigation(viewer, rule, m11sFearsomeLine)) yield return z;
                break;
            case "CometTethers" when m11sCometTetherMask != 0:
                for (var i = 0; i < m11sCometTethers.Count; ++i)
                {
                    var t = m11sCometTethers[i];
                    if (!ReferenceEquals(t.Player, viewer))
                        yield return new($"m11s/ct/{i}", rule.Component, m11sCometTetherAct, M11SCircle0, t.Player.Actor.Position, 0f);
                    else if (EwExTank(t.Player))
                    {
                        foreach (var (_, p) in SbExLivingParty())
                        {
                            if (ReferenceEquals(p, t.Player)) continue;
                            yield return new($"m11s/ct/p/{p.BirthOrder}", rule.Component, m11sCometTetherAct, M11SCircle0, p.Actor.Position, 0f);
                        }
                    }
                }
                break;
            case "ExplosionTowers":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m11sExplosionTowers, "m11s/exptower")) yield return z;
                break;
            case "CosmicKiss":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m11sCosmicSpreads)) yield return z;
                break;
            case "Tether1":
                foreach (var z in M11SStretchNavigation(viewer, rule, m11sTether1Baits)) yield return z;
                break;
            case "Tether2":
                foreach (var z in M11SStretchNavigation(viewer, rule, m11sTether2Baits)) yield return z;
                break;
            case "FireBreath":
                foreach (var z in M11SBaitRectNavigation(viewer, rule, m11sFireBreathBaits)) yield return z;
                break;
            case "MassiveMeteor":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m11sMassiveStacks, [])) yield return z;
                break;
            case "AtomicImpact":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m11sAtomicSpreads)) yield return z;
                break;
            case "CosmicKissTowers":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m11sCosmicTowers, "m11s/cosmictower")) yield return z;
                break;
            case "WeightyImpactTowers":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m11sWeightyTowers, "m11s/weightytower")) yield return z;
                break;
            case "HeartBreakerTower":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m11sHeartBreakerTowers, "m11s/hbtower")) yield return z;
                break;
            case "TwoWayFireball" when m11sTwoWayActive:
                foreach (var z in DtSavBaitStackNavigation(viewer, rule, M11SFireballBaits(rule, 2))) yield return z;
                break;
            case "FourWayFireball" when m11sFourWayActive:
                foreach (var z in DtSavBaitStackNavigation(viewer, rule, M11SFireballBaits(rule, 4))) yield return z;
                break;
            case "AtomicImpactBaitPath":
            {
                var vSlot = ViewerSlot(viewer);
                if (vSlot == m11sAtomicBaitSlot1 || vSlot == m11sAtomicBaitSlot2)
                {
                    var tgt = M11SAtomicNextTarget(vSlot, viewer);
                    yield return new("m11s/atomic/goal", rule.Component, default, new CrescentProximityTemplate(tgt, 1f, 1000f), tgt, 0f, Goal: true, GoalPriority: 1000);
                }
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> M11SBaitRectNavigation(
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
                var rot = EwExBaitRotation(b);
                yield return new($"m11s/{rule.Component}/bait/{i}", rule.Component, b.Activation, b.Shape, sPos, rot);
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
                    yield return new($"m11s/{rule.Component}/self/{i}/{a.BirthOrder}", rule.Component, b.Activation,
                        new SbExConeSdfTemplate(sPos, 100f, SbExAngleFromDirection(dx, dz), halfAngle), sPos, 0f);
                }
            }
            ++i;
        }
    }

    private IEnumerable<BozjaZone> M11SStretchNavigation(
        BozjaActor viewer, BozjaRule rule, List<(BozjaActor Enemy, BozjaActor Player, DateTime Activation, uint Tid)> baits)
    {
        if (baits.Count == 0) yield break;
        var ew = M11SStretchToEwBaits(baits);
        foreach (var z in M11SBaitRectNavigation(viewer, rule, ew)) yield return z;
        for (var i = 0; i < baits.Count; ++i)
        {
            var b = baits[i];
            if (!b.Enemy.Actor.Dead && ReferenceEquals(b.Player, viewer))
                yield return new($"m11s/{rule.Component}/stretch/{i}", rule.Component, b.Activation, new CircleTemplate(40f), b.Enemy.Actor.Position, 0f);
        }
    }

    private IEnumerable<BozjaDamage> M11SDamage(BozjaRule rule)
    {
        var allMask = M10SLivingAllMask();
        switch (rule.Component)
        {
            case "CrownOfArcadia" or "OneAndOnly":
                if (allMask != 0)
                    foreach (var c in Casts)
                        if (c.Rule == rule) yield return new(allMask, DtSavCastFinish(c.Source), "Raidwide");
                break;
            case "DanceOfDomination" when m11sDanceAct != default:
                if (allMask != 0) yield return new(allMask, m11sDanceAct, "Multi-hit Raidwide");
                break;
            case "RawSteelTrophyScythe":
                foreach (var d in EwExBaitDamage(m11sRawScytheBaits, true, "Tankbuster")) yield return d;
                foreach (var d in DtSavBaitStackDamage(m11sRawScytheStacks)) yield return d;
                break;
            case "Comet":
                foreach (var d in EwExUniformStackSpreadDamage([], m11sCometSpreads)) yield return d;
                break;
            case "GreatWallOfFire":
                foreach (var d in EwExBaitDamage(m11sGreatWallBaits, true, "Raidwide")) yield return d;
                break;
            case "FearsomeFireball":
                foreach (var d in FtbLineStackDamage(m11sFearsomeLine)) yield return d;
                break;
            case "CosmicKiss":
                foreach (var d in EwExUniformStackSpreadDamage([], m11sCosmicSpreads)) yield return d;
                break;
            case "Tether1":
                foreach (var d in M11SStretchDamage(m11sTether1Baits)) yield return d;
                break;
            case "Tether2":
                foreach (var d in M11SStretchDamage(m11sTether2Baits)) yield return d;
                break;
            case "FireBreath":
                foreach (var d in EwExBaitDamage(m11sFireBreathBaits, true, "Raidwide")) yield return d;
                break;
            case "MassiveMeteor":
                foreach (var d in EwExUniformStackSpreadDamage(m11sMassiveStacks, [])) yield return d;
                break;
            case "AtomicImpact":
                foreach (var d in EwExUniformStackSpreadDamage([], m11sAtomicSpreads)) yield return d;
                break;
            case "CosmicKissTowers":
                foreach (var d in DtSavTowerDamage(m11sCosmicTowers)) yield return d;
                break;
            case "WeightyImpactTowers":
                foreach (var d in DtSavTowerDamage(m11sWeightyTowers)) yield return d;
                break;
            case "ExplosionTowers":
                foreach (var d in DtSavTowerDamage(m11sExplosionTowers)) yield return d;
                break;
            case "HeartBreakerTower":
                foreach (var d in DtSavTowerDamage(m11sHeartBreakerTowers)) yield return d;
                break;
            case "TwoWayFireball" when m11sTwoWayActive:
                foreach (var d in DtSavBaitStackDamage(M11SFireballBaits(rule, 2))) yield return d;
                break;
            case "FourWayFireball" when m11sFourWayActive:
                foreach (var d in DtSavBaitStackDamage(M11SFireballBaits(rule, 4))) yield return d;
                break;
        }
    }

    private IEnumerable<BozjaDamage> M11SStretchDamage(List<(BozjaActor Enemy, BozjaActor Player, DateTime Activation, uint Tid)> baits)
    {
        if (baits.Count == 0) yield break;
        foreach (var d in EwExBaitDamage(M11SStretchToEwBaits(baits), true, "Tankbuster")) yield return d;
    }

    private IEnumerable<(Vector3 From, Vector3 To)> M11SMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "FlatlinerKB" && m11sFlatlinerKbs.Count != 0)
        {
            var kb = m11sFlatlinerKbs[0];
            var from = viewer.Actor.Position;
            if (!SbExInCircle(from, kb.Origin, 60f)) yield break;
            var dx = from.X - kb.Origin.X;
            var dz = from.Z - kb.Origin.Z;
            var len = MathF.Sqrt(dx * dx + dz * dz);
            if (len <= 0f) yield break;
            yield return (from, from + new Vector3(dx / len * 15f, 0f, dz / len * 15f));
        }
        else if (rule.Component == "ExplosionTowerKnockback" && m11sExplosionTowers.Count != 0)
        {
            var from = viewer.Actor.Position;
            for (var i = 0; i < m11sExplosionTowers.Count; ++i)
            {
                var t = m11sExplosionTowers[i];
                if (EwExIsKnockbackImmune(viewer, t.Activation)) continue;
                if (!SbExInCircle(from, t.Position, t.Radius)) continue;
                var dx = from.X - t.Position.X;
                var dz = from.Z - t.Position.Z;
                var len = MathF.Sqrt(dx * dx + dz * dz);
                if (len <= 0f) continue;
                var to = from + new Vector3(dx / len * 20f, 0f, dz / len * 20f);
                yield return (from, to);
                from = to;
            }
        }
        else if (rule.Component == "AtomicImpactBaitPath")
        {
            var vSlot = ViewerSlot(viewer);
            if (vSlot == m11sAtomicBaitSlot1 || vSlot == m11sAtomicBaitSlot2)
                yield return (viewer.Actor.Position, M11SAtomicNextTarget(vSlot, viewer));
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M11SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "RawSteelTrophyAxe":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m11sRawAxeStacks, m11sRawAxeSpreads)) yield return o;
                break;
            case "RawSteelTrophyScythe":
                foreach (var o in EwExBaitOutlines(viewer, rule, m11sRawScytheBaits, false)) yield return o;
                break;
            case "AssaultEvolvedAxeStack" when m11sAxeStackTarget != null:
                yield return (SbExMakeCast(rule, m11sAxeStackTarget, M11SCircle6, m11sAxeStackTarget.Actor.Position, 0f, m11sAxeActivation), true);
                break;
            case "AssaultEvolvedScythe" when m11sScytheActive && Primary != null:
                for (var i = 0; i < m11sScythePlayers.Count; ++i)
                {
                    var p = m11sScythePlayers[i];
                    if (!ReferenceEquals(p, viewer)) continue;
                    var rot = DtSavAngleFromDir(p.Actor.Position.X - m11sScytheOrigin.X, p.Actor.Position.Z - m11sScytheOrigin.Z);
                    yield return (SbExMakeCast(rule, Primary, M11SCone10, m11sScytheOrigin, rot, m11sScytheActivation), false);
                }
                break;
            case "Comet":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m11sCometSpreads)) yield return o;
                break;
            case "CrushingComet":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m11sCrushingStacks, [])) yield return o;
                break;
            case "EyeOfTheHurricane":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m11sEyeStacks, [])) yield return o;
                break;
            case "GreatWallOfFire":
                foreach (var o in EwExBaitOutlines(viewer, rule, m11sGreatWallBaits, false)) yield return o;
                break;
            case "MeteorainComets" when m11sCometsActive:
                foreach (var c in M11SValidComets())
                    yield return (SbExMakeCast(rule, c, new CircleTemplate(c.Actor.HitboxRadius > 0f ? c.Actor.HitboxRadius : 2.16f), c.Actor.Position, 0f, default), false);
                break;
            case "ExplosionTowers":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m11sExplosionTowers)) yield return o;
                break;
            case "CosmicKiss":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m11sCosmicSpreads)) yield return o;
                break;
            case "Tether1":
                foreach (var o in EwExBaitOutlines(viewer, rule, M11SStretchToEwBaits(m11sTether1Baits), false)) yield return o;
                break;
            case "Tether2":
                foreach (var o in EwExBaitOutlines(viewer, rule, M11SStretchToEwBaits(m11sTether2Baits), false)) yield return o;
                break;
            case "FireBreath":
                foreach (var o in EwExBaitOutlines(viewer, rule, m11sFireBreathBaits, false)) yield return o;
                break;
            case "MassiveMeteor":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m11sMassiveStacks, [])) yield return o;
                break;
            case "AtomicImpact":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m11sAtomicSpreads)) yield return o;
                break;
            case "AtomicImpactBaitPath":
            {
                var vSlot = ViewerSlot(viewer);
                if (vSlot == m11sAtomicBaitSlot1 || vSlot == m11sAtomicBaitSlot2)
                {
                    var tgt = M11SAtomicNextTarget(vSlot, viewer);
                    yield return (SbExMakeCast(rule, viewer, M11SCircle1_2, tgt, 0f, default), true);
                }
                break;
            }
            case "CosmicKissTowers":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m11sCosmicTowers)) yield return o;
                break;
            case "WeightyImpactTowers":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m11sWeightyTowers)) yield return o;
                break;
            case "HeartBreakerTower":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m11sHeartBreakerTowers)) yield return o;
                break;
            case "MeteorMechanicHints":
            {
                var lpLeftSafe = m11sPortals.ContainsKey(0x17);
                var rpLeftSafe = m11sPortals.ContainsKey(0x19);
                var tetherSrc = M11SMeteorTetherSource(viewer);
                if (tetherSrc != null)
                {
                    var spot = M11SChooseMeteorTetherSpot(tetherSrc, lpLeftSafe, rpLeftSafe);
                    yield return (SbExMakeCast(rule, viewer, M11SCircle1, spot, 0f, default), true);
                }
                else if (m11sFireBreathBaits.Any(b => ReferenceEquals(b.Target, viewer)))
                {
                    var onLeft = viewer.Actor.Position.X < 100f;
                    var leftSafe = onLeft ? lpLeftSafe : rpLeftSafe;
                    var z1 = 88f;
                    var z2 = 112f;
                    var x = onLeft ? (leftSafe ? 83f : 85f) : (leftSafe ? 115f : 117f);
                    yield return (SbExMakeCast(rule, viewer, M11SCircle1, new(x, 0f, z1), 0f, default), true);
                    yield return (SbExMakeCast(rule, viewer, M11SCircle1, new(x, 0f, z2), 0f, default), true);
                }
                break;
            }
        }
    }

    private BozjaActor? M11SMeteorTetherSource(BozjaActor pc)
    {
        for (var i = 0; i < m11sTether1Baits.Count; ++i)
            if (ReferenceEquals(m11sTether1Baits[i].Player, pc)) return m11sTether1Baits[i].Enemy;
        for (var i = 0; i < m11sTether2Baits.Count; ++i)
            if (ReferenceEquals(m11sTether2Baits[i].Player, pc)) return m11sTether2Baits[i].Enemy;
        return null;
    }

    private static Vector3 M11SChooseMeteorTetherSpot(BozjaActor src, bool lpLeftSafe, bool rpLeftSafe)
    {
        var wantSouth = src.Actor.Position.Z < 100f;
        var wantWest = src.Actor.Position.X > 125f;
        var x = wantWest ? (lpLeftSafe ? 83f : 85f) : (rpLeftSafe ? 115f : 117f);
        return new(x, 0f, wantSouth ? 119.5f : 80.5f);
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> M11SForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "CometTethers":
                for (var i = 0; i < m11sCometTethers.Count; ++i)
                {
                    var t = m11sCometTethers[i];
                    yield return (t.Enemy.Actor.Position, t.Player.Actor.Position, EwExTank(t.Player));
                }
                break;
            case "Tether1":
                foreach (var b in m11sTether1Baits)
                    if (!b.Enemy.Actor.Dead && ReferenceEquals(b.Player, viewer) && m11sTether1OnActor.Contains((viewer, 57u)))
                        yield return (b.Enemy.Actor.Position, b.Player.Actor.Position, false);
                break;
            case "Tether2":
                foreach (var b in m11sTether2Baits)
                    if (!b.Enemy.Actor.Dead && ReferenceEquals(b.Player, viewer) && m11sTether2OnActor.Contains((viewer, 249u)))
                        yield return (b.Enemy.Actor.Position, b.Player.Actor.Position, false);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M11SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "RawSteelTrophyAxe":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m11sRawAxeStacks, m11sRawAxeSpreads)) yield return p;
                break;
            case "RawSteelTrophyScythe":
                foreach (var b in m11sRawScytheBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer)) yield return (b.Target, false, null);
                foreach (var b in m11sRawScytheStacks)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer)) yield return (b.Target, EwExTank(viewer), EwExTank(viewer) ? null : true);
                break;
            case "Comet":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m11sCometSpreads)) yield return p;
                break;
            case "CrushingComet":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m11sCrushingStacks, [])) yield return p;
                break;
            case "EyeOfTheHurricane":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m11sEyeStacks, [])) yield return p;
                break;
            case "GreatWallOfFire":
                foreach (var b in m11sGreatWallBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer)) yield return (b.Target, false, null);
                break;
            case "FearsomeFireball":
                foreach (var p in DtSavLineStackImportantPlayers(viewer, m11sFearsomeLine)) yield return p;
                break;
            case "CometTethers":
                foreach (var (_, p) in SbExLivingParty())
                {
                    if (ReferenceEquals(p, viewer)) continue;
                    var ps = ViewerSlot(p);
                    if (ps is >= 0 and < 64 && (m11sCometTetherMask & (1UL << ps)) != 0)
                        yield return (p, true, null);
                    else if (EwExTank(viewer) && ps is >= 0 and < 64 && (m11sCometInAnyAoe & (1UL << ps)) != 0)
                        yield return (p, false, null);
                }
                break;
            case "CosmicKiss":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m11sCosmicSpreads)) yield return p;
                break;
            case "Tether1":
                foreach (var b in m11sTether1Baits)
                    if (!b.Enemy.Actor.Dead && !ReferenceEquals(b.Player, viewer)) yield return (b.Player, false, null);
                break;
            case "Tether2":
                foreach (var b in m11sTether2Baits)
                    if (!b.Enemy.Actor.Dead && !ReferenceEquals(b.Player, viewer)) yield return (b.Player, false, null);
                break;
            case "FireBreath":
                foreach (var b in m11sFireBreathBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer)) yield return (b.Target, false, null);
                break;
            case "MassiveMeteor":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m11sMassiveStacks, [])) yield return p;
                break;
            case "AtomicImpact":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m11sAtomicSpreads)) yield return p;
                break;
            case "TwoWayFireball" when m11sTwoWayActive:
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, M11SFireballBaits(rule, 2).Select(b => new EwExStackEntry(b.Target, 3f, b.Activation, 2, int.MaxValue, 0UL)).ToList(), []))
                    yield return p;
                break;
            case "FourWayFireball" when m11sFourWayActive:
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, M11SFireballBaits(rule, 4).Select(b => new EwExStackEntry(b.Target, 3f, b.Activation, 2, int.MaxValue, 0UL)).ToList(), []))
                    yield return p;
                break;
        }
    }
}
