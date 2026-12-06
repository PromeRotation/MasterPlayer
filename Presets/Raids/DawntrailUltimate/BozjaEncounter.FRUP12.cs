using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    // P1 state
    private DateTime fruCyclonicAct = DateTime.MaxValue;
    private bool fruCyclonicFullHints;
    private readonly List<EwExSpreadEntry> fruCyclonicSpreads = [];
    private readonly List<EwExStackEntry> fruCyclonicStacks = [];
    internal int FruCyclonicProteanCasts { get; private set; }
    internal int FruCyclonicConeCasts { get; private set; }
    private readonly List<BozjaCast> fruCyclonicCones = [];
    private DateTime fruCyclonicBundle;

    private BozjaActor? fruPowderTarget;
    private DateTime fruPowderAct;
    internal int FruPowderMarkCasts { get; private set; }

    private int fruUtopianMechanic; // 0=None, 1=Spread, 2=Stack
    private DateTime fruUtopianAct = DateTime.MaxValue;
    private readonly List<EwExSpreadEntry> fruUtopianSpreads = [];
    private readonly List<EwExStackEntry> fruUtopianStacks = [];
    private readonly List<BozjaCast> fruBlastingZoneAoes = [];
    private int fruBlastingDangerSpots;
    private DateTime fruBlastingZoneAct = DateTime.MaxValue;
    private int fruBlastingSeenDanger;
    internal bool FruBlastingZoneActive => fruBlastingZoneAoes.Count > 0;
    internal int FruBlastingZoneCasts { get; private set; }
    internal bool FruUtopianSpreadStackActive => fruUtopianStacks.Count > 0 || fruUtopianSpreads.Count > 0;

    internal int FruP1BurntFireCasts { get; private set; }
    internal int FruP1BurntLightningCasts { get; private set; }
    internal int FruP1BurnoutCasts { get; private set; }
    internal int FruBrightfireSmallCasters => Casts.Count(c => c.Rule.Component == "P1BrightfireSmall");
    internal int FruBrightfireSmallCasts { get; private set; }
    private bool fruBrightfireLargeRisky = true;

    private BozjaActor? fruBlastburnCaster;
    private bool fruBlastburnAoeDone;
    internal int FruBlastburnCasts { get; private set; }

    private bool fruBoundHints;
    private uint fruBoundSafeHalo;
    private Vector3 fruBoundSafeSide;
    private DateTime fruBoundOfFaithAct;
    private readonly List<EwExStackEntry> fruBoundOfFaithStacks = [];
    private bool fruBoundHorizDone;
    private bool fruBoundHaveFetters;
    internal bool FruBoundOfFaithActive => fruBoundOfFaithStacks.Count > 0;

    private readonly List<BozjaActor> fruFallTetherTargets = [];
    private readonly int[] fruFallPlayerOrder = new int[64];
    private ulong fruFallFireMask;
    internal int FruFallOfFaithCasts { get; private set; }

    internal int FruExplosionBurntFireCasts { get; private set; }
    internal int FruExplosionBurntLightningCasts { get; private set; }
    internal int FruExplosionBurnoutCasts { get; private set; }
    private bool fruExplosionBurnoutRisky = true;
    private readonly List<(DtSavTower Tower, ulong ActorId)> fruExplosionTowers = [];
    private Vector3 fruExplosionTowerDir;
    private DateTime fruExplosionAct;
    private bool fruExplosionWideLine;
    private bool fruExplosionLineDone;
    internal int FruExplosionTowersCount => fruExplosionTowers.Count;
    internal int FruExplosionCasts { get; private set; }

    // P2 state
    private BozjaActor? fruQuadSource;
    private ulong fruQuadPrevTarget;

    internal int FruAxeKickCasts { get; private set; }
    internal int FruScytheKickCasts { get; private set; }
    private readonly List<(BozjaCast Cast, bool Risky)> fruIcicleAoes = [];
    internal int FruIcicleCasts { get; private set; }
    private readonly List<EwExBait> fruFrigidStoneBaits = [];
    private bool fruFrigidStoneEnableHints;
    internal int FruFrigidStoneCasts { get; private set; }
    private BozjaActor? fruDdHouseSource;
    private DateTime fruDdHouseAct;
    private ulong fruDdHouseForbidden;
    internal int FruDdHouseOfLightCasts { get; private set; }

    private DateTime fruHeavenlyAct;
    internal int FruHeavenlyStrikeCasts { get; private set; }
    private bool fruFrigidNeedleRisky = true;
    internal int FruFrigidNeedleCircleCasts { get; private set; }
    internal int FruFrigidNeedleCrossCasts { get; private set; }
    private ulong fruThinIceMask;
    private ulong fruTwinThinIce;
    private BozjaActor? fruTwinOracle;
    private readonly List<BozjaCast> fruTwinAoes = [];
    private readonly Vector3[] fruTwinSlideBack = new Vector3[64];
    private bool fruTwinAiHintsEnabled;
    internal int FruTwinAoesCount => fruTwinAoes.Count;
    internal int FruTwinCasts { get; private set; }

    private readonly List<EwExStackEntry> fruSinboundStacks = [];
    private Vector3 fruSinboundDestDir;
    private readonly Vector3[] fruSinboundInitSpots = new Vector3[64];
    private DateTime fruSinboundNextExp;
    internal int FruSinboundHolyCasts { get; private set; }
    private bool fruSinboundVoidzoneAiHints = true;

    private BozjaActor? fruShiningArmorSource;
    private DateTime fruShiningArmorAct;
    internal int FruShiningArmorCasts { get; private set; }

    private BozjaActor? fruHallowedRaySource;
    private DateTime fruHallowedRayAct;
    private readonly int[] fruHallowedRayRoles = new int[64];
    internal int FruHallowedRayCasts { get; private set; }

    private Vector3 fruMirrorBlueDir;
    private BozjaCast? fruMirrorBlueAoe;
    internal int FruMirrorRedCasts { get; private set; }
    private float? fruMirrorHouseBlueRad;
    private bool fruMirrorRedRangedLeftOfMelee;
    private readonly List<(BozjaActor Actor, DateTime Activation)> fruMirrorFirstSources = [];
    private readonly List<(BozjaActor Actor, DateTime Activation)> fruMirrorSecondSources = [];
    internal int FruMirrorHouseOfLightCasts { get; private set; }

    private readonly List<EwExSpreadEntry> fruBanishSpreads = [];
    private readonly List<EwExStackEntry> fruBanishStacks = [];
    private Vector3 fruMmBanishAnchorMelee;
    private Vector3 fruMmBanishAnchorRanged;
    private ulong fruMmBanishAroundRanged;
    private ulong fruMmBanishCloserToCenter;
    private ulong fruMmBanishLeftSide;
    internal bool FruBanishActive => fruBanishSpreads.Count > 0 || fruBanishStacks.Count > 0;

    private readonly BozjaActor?[] fruLrTetherTargets = new BozjaActor?[64];
    private readonly List<EwExBait> fruLuminousBaits = [];
    internal int FruLuminousHammerCasts { get; private set; }
    private ulong fruBh1Forbidden;
    private readonly List<DtSavTower> fruBh1Towers = [];
    internal int FruBrightHunger1Casts { get; private set; }
    internal int FruHolyLightCastersCount => Casts.Count(c => c.Rule.Component == "P2HolyLightBurst");
    internal int FruHolyLightCasts { get; private set; }
    private readonly List<EwExStackEntry> fruPowerfulLightStacks = [];
    internal bool FruPowerfulLightActive => fruPowerfulLightStacks.Count > 0;
    private ulong fruBh2Forbidden;
    private readonly List<DtSavTower> fruBh2Towers = [];
    internal int FruBrightHunger2Casts { get; private set; }
    private readonly List<EwExBait> fruHouseBossBaits = [];
    internal int FruHouseOfLightBossCasts { get; private set; }

    internal int FruAbsoluteZeroCasts { get; private set; }
    private DateTime fruSwellingFrostAct;
    internal int FruSwellingFrostCasts { get; private set; }
    private bool fruIntermissionIceVeilInvincible = true;
    internal bool FruIntermissionCrystalsActive => FruIntermissionCrystalsOfLight().Any();
    private bool fruHiemalSlowDodges;
    private readonly List<(Vector3 Pos, DateTime SpawnAt)> fruHiemalRayPredicted = [];

    internal void FruShowUtopianSkySpreadStack(DateTime act)
    {
        fruUtopianAct = act;
        if (fruUtopianMechanic == 2)
        {
            foreach (var (_, p) in SbExLivingParty(true))
                if (EwExHealer(p))
                    fruUtopianStacks.Add(new(p, 6f, act, 4, 8, 0UL));
        }
        else if (fruUtopianMechanic == 1)
        {
            foreach (var (_, p) in SbExLivingParty(true))
                fruUtopianSpreads.Add(new(p, 5f, act));
        }
    }

    internal void FruSetBrightfireLargeRisky(bool risky) => fruBrightfireLargeRisky = risky;
    internal void FruEnableBoundOfFaithHints() => fruBoundHints = true;
    internal void FruSetExplosionBurnoutRisky(bool risky) => fruExplosionBurnoutRisky = risky;
    internal void FruEnableFrigidStoneHints() => fruFrigidStoneEnableHints = true;
    internal void FruSetFrigidNeedleRisky(bool risky) => fruFrigidNeedleRisky = risky;
    internal void FruEnableTwinAIHints() => fruTwinAiHintsEnabled = true;
    internal void FruSetSinboundVoidzoneAIHints(bool enabled) => fruSinboundVoidzoneAiHints = enabled;

    private IEnumerable<BozjaActor> FruIntermissionCrystalsOfLight()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x45A3u);

    private void ClearFruP12State()
    {
        fruCyclonicAct = DateTime.MaxValue; fruCyclonicFullHints = false;
        fruCyclonicSpreads.Clear(); fruCyclonicStacks.Clear();
        FruCyclonicProteanCasts = 0; FruCyclonicConeCasts = 0;
        fruCyclonicCones.Clear(); fruCyclonicBundle = default;
        fruPowderTarget = null; fruPowderAct = default; FruPowderMarkCasts = 0;
        fruUtopianMechanic = 0; fruUtopianAct = DateTime.MaxValue;
        fruUtopianSpreads.Clear(); fruUtopianStacks.Clear();
        fruBlastingZoneAoes.Clear(); fruBlastingDangerSpots = 0;
        fruBlastingZoneAct = DateTime.MaxValue; fruBlastingSeenDanger = 0;
        FruBlastingZoneCasts = 0;
        FruP1BurntFireCasts = 0; FruP1BurntLightningCasts = 0; FruP1BurnoutCasts = 0;
        FruBrightfireSmallCasts = 0; fruBrightfireLargeRisky = true;
        fruBlastburnCaster = null; fruBlastburnAoeDone = false; FruBlastburnCasts = 0;
        fruBoundHints = false; fruBoundSafeHalo = 0; fruBoundSafeSide = default;
        fruBoundOfFaithAct = default; fruBoundOfFaithStacks.Clear();
        fruBoundHorizDone = false; fruBoundHaveFetters = false;
        fruFallTetherTargets.Clear(); Array.Clear(fruFallPlayerOrder);
        fruFallFireMask = 0; FruFallOfFaithCasts = 0;
        FruExplosionBurntFireCasts = 0; FruExplosionBurntLightningCasts = 0;
        FruExplosionBurnoutCasts = 0; fruExplosionBurnoutRisky = true;
        fruExplosionTowers.Clear(); fruExplosionTowerDir = default; fruExplosionAct = default;
        fruExplosionWideLine = false; fruExplosionLineDone = false; FruExplosionCasts = 0;

        fruQuadSource = null; fruQuadPrevTarget = 0;
        FruAxeKickCasts = 0; FruScytheKickCasts = 0;
        fruIcicleAoes.Clear(); FruIcicleCasts = 0;
        fruFrigidStoneBaits.Clear(); fruFrigidStoneEnableHints = false; FruFrigidStoneCasts = 0;
        fruDdHouseSource = null; fruDdHouseAct = default; fruDdHouseForbidden = 0; FruDdHouseOfLightCasts = 0;
        fruHeavenlyAct = default; FruHeavenlyStrikeCasts = 0;
        fruFrigidNeedleRisky = true; FruFrigidNeedleCircleCasts = 0; FruFrigidNeedleCrossCasts = 0;
        fruThinIceMask = 0; fruTwinThinIce = 0; fruTwinOracle = null;
        fruTwinAoes.Clear(); Array.Clear(fruTwinSlideBack);
        fruTwinAiHintsEnabled = false; FruTwinCasts = 0;
        fruSinboundStacks.Clear(); fruSinboundDestDir = default;
        Array.Clear(fruSinboundInitSpots); fruSinboundNextExp = default; FruSinboundHolyCasts = 0;
        fruSinboundVoidzoneAiHints = true;
        fruShiningArmorSource = null; fruShiningArmorAct = default; FruShiningArmorCasts = 0;
        fruHallowedRaySource = null; fruHallowedRayAct = default;
        Array.Clear(fruHallowedRayRoles); FruHallowedRayCasts = 0;
        fruMirrorBlueDir = default; fruMirrorBlueAoe = null; FruMirrorRedCasts = 0;
        fruMirrorHouseBlueRad = null; fruMirrorRedRangedLeftOfMelee = false;
        fruMirrorFirstSources.Clear(); fruMirrorSecondSources.Clear(); FruMirrorHouseOfLightCasts = 0;
        fruBanishSpreads.Clear(); fruBanishStacks.Clear();
        fruMmBanishAnchorMelee = default; fruMmBanishAnchorRanged = default;
        fruMmBanishAroundRanged = 0; fruMmBanishCloserToCenter = 0; fruMmBanishLeftSide = 0;
        Array.Clear(fruLrTetherTargets); fruLuminousBaits.Clear(); FruLuminousHammerCasts = 0;
        fruBh1Forbidden = 0; fruBh1Towers.Clear(); FruBrightHunger1Casts = 0;
        FruHolyLightCasts = 0; fruPowerfulLightStacks.Clear();
        fruBh2Forbidden = 0; fruBh2Towers.Clear(); FruBrightHunger2Casts = 0;
        fruHouseBossBaits.Clear(); FruHouseOfLightBossCasts = 0;
        FruAbsoluteZeroCasts = 0; fruSwellingFrostAct = default; FruSwellingFrostCasts = 0;
        fruIntermissionIceVeilInvincible = true;
        fruHiemalSlowDodges = false; fruHiemalRayPredicted.Clear();
    }

    private bool ClearFruP12Component(string name)
    {
        switch (name)
        {
            case "P1CyclonicBreakSpreadStack":
                fruCyclonicAct = DateTime.MaxValue; fruCyclonicFullHints = false;
                fruCyclonicSpreads.Clear(); fruCyclonicStacks.Clear(); return true;
            case "P1CyclonicBreakProtean": FruCyclonicProteanCasts = 0; return true;
            case "P1CyclonicBreakCone":
                FruCyclonicConeCasts = 0; fruCyclonicCones.Clear(); fruCyclonicBundle = default; return true;
            case "P1CyclonicBreakAIBait": case "P1CyclonicBreakAIDodgeSpreadStack": case "P1CyclonicBreakAIDodgeRest":
                return true;
            case "P1PowderMarkTrail": fruPowderTarget = null; fruPowderAct = default; FruPowderMarkCasts = 0; return true;
            case "P1UtopianSkyBlastingZone":
                fruBlastingZoneAoes.Clear(); FruBlastingZoneCasts = 0; return true;
            case "P1UtopianSkySpreadStack":
                fruUtopianMechanic = 0; fruUtopianAct = DateTime.MaxValue;
                fruUtopianSpreads.Clear(); fruUtopianStacks.Clear(); return true;
            case "P1UtopianSkyAIInitial": return true;
            case "P1UtopianSkyAIResolve": fruBlastingSeenDanger = 0; return true;
            case "P1TurnOfHeavensBurntStrikeFire": FruP1BurntFireCasts = 0; return true;
            case "P1TurnOfHeavensBurntStrikeLightning": FruP1BurntLightningCasts = 0; return true;
            case "P1TurnOfHeavensBurnout": FruP1BurnoutCasts = 0; return true;
            case "P1BrightfireSmall": FruBrightfireSmallCasts = 0; return true;
            case "P1BrightfireLarge": fruBrightfireLargeRisky = true; return true;
            case "P1Blastburn": fruBlastburnCaster = null; fruBlastburnAoeDone = false; FruBlastburnCasts = 0; return true;
            case "P1BoundOfFaith":
                fruBoundHints = false; fruBoundSafeHalo = 0; fruBoundSafeSide = default;
                fruBoundOfFaithAct = default; fruBoundOfFaithStacks.Clear(); return true;
            case "P1BoundOfFaithAIKnockback": fruBoundHorizDone = false; return true;
            case "P1BoundOfFaithAIStack": fruBoundHaveFetters = false; return true;
            case "P1FallOfFaith":
                fruFallTetherTargets.Clear(); Array.Clear(fruFallPlayerOrder);
                fruFallFireMask = 0; FruFallOfFaithCasts = 0; return true;
            case "P1ExplosionBurntStrikeFire": FruExplosionBurntFireCasts = 0; return true;
            case "P1ExplosionBurntStrikeLightning": FruExplosionBurntLightningCasts = 0; return true;
            case "P1ExplosionBurnout": FruExplosionBurnoutCasts = 0; fruExplosionBurnoutRisky = true; return true;
            case "P1Explosion":
                fruExplosionTowers.Clear(); fruExplosionTowerDir = default; fruExplosionAct = default;
                fruExplosionWideLine = false; fruExplosionLineDone = false; FruExplosionCasts = 0; return true;

            case "P2QuadrupleSlap": fruQuadSource = null; fruQuadPrevTarget = 0; return true;
            case "P2AxeKick": FruAxeKickCasts = 0; return true;
            case "P2ScytheKick": FruScytheKickCasts = 0; return true;
            case "P2IcicleImpact": fruIcicleAoes.Clear(); FruIcicleCasts = 0; return true;
            case "P2FrigidStone": fruFrigidStoneBaits.Clear(); fruFrigidStoneEnableHints = false; FruFrigidStoneCasts = 0; return true;
            case "P2DiamondDustHouseOfLight": fruDdHouseSource = null; fruDdHouseAct = default; fruDdHouseForbidden = 0; FruDdHouseOfLightCasts = 0; return true;
            case "P2DiamondDustSafespots": return true;
            case "P2HeavenlyStrike": fruHeavenlyAct = default; FruHeavenlyStrikeCasts = 0; return true;
            case "P2FrigidNeedleCircle": fruFrigidNeedleRisky = true; FruFrigidNeedleCircleCasts = 0; return true;
            case "P2FrigidNeedleCross": fruFrigidNeedleRisky = true; FruFrigidNeedleCrossCasts = 0; return true;
            case "P2ThinIce": fruThinIceMask = 0; return true;
            case "P2TwinStillnessSilence":
                fruTwinThinIce = 0; fruTwinOracle = null; fruTwinAoes.Clear();
                Array.Clear(fruTwinSlideBack); fruTwinAiHintsEnabled = false; FruTwinCasts = 0; return true;
            case "P2SinboundHoly":
                fruSinboundStacks.Clear(); fruSinboundDestDir = default; Array.Clear(fruSinboundInitSpots);
                fruSinboundNextExp = default; FruSinboundHolyCasts = 0; return true;
            case "P2SinboundHolyVoidzone": fruSinboundVoidzoneAiHints = true; return true;
            case "P2ShiningArmor": fruShiningArmorSource = null; fruShiningArmorAct = default; FruShiningArmorCasts = 0; return true;
            case "P2HallowedRay": fruHallowedRaySource = null; fruHallowedRayAct = default; Array.Clear(fruHallowedRayRoles); FruHallowedRayCasts = 0; return true;
            case "P2MirrorMirrorReflectedScytheKickBlue": fruMirrorBlueDir = default; fruMirrorBlueAoe = null; return true;
            case "P2MirrorMirrorReflectedScytheKickRed": FruMirrorRedCasts = 0; return true;
            case "P2MirrorMirrorHouseOfLight":
                fruMirrorHouseBlueRad = null; fruMirrorRedRangedLeftOfMelee = false;
                fruMirrorFirstSources.Clear(); fruMirrorSecondSources.Clear(); FruMirrorHouseOfLightCasts = 0; return true;
            case "P2MirrorMirrorBanish": case "P2LightRampantBanish":
                fruBanishSpreads.Clear(); fruBanishStacks.Clear();
                fruMmBanishAnchorMelee = default; fruMmBanishAnchorRanged = default;
                fruMmBanishAroundRanged = 0; fruMmBanishCloserToCenter = 0; fruMmBanishLeftSide = 0; return true;
            case "P2LightRampant": Array.Clear(fruLrTetherTargets); return true;
            case "P2LuminousHammer": fruLuminousBaits.Clear(); FruLuminousHammerCasts = 0; return true;
            case "P2BrightHunger1": fruBh1Forbidden = 0; fruBh1Towers.Clear(); FruBrightHunger1Casts = 0; return true;
            case "P2LightRampantAITowers": case "P2LightRampantAIStackPrepos": case "P2LightRampantAIStackResolve": case "P2LightRampantAIOrbs":
                return true;
            case "P2HolyLightBurst": FruHolyLightCasts = 0; return true;
            case "P2PowerfulLight": fruPowerfulLightStacks.Clear(); return true;
            case "P2BrightHunger2": fruBh2Forbidden = 0; fruBh2Towers.Clear(); FruBrightHunger2Casts = 0; return true;
            case "P2HouseOfLightBoss": fruHouseBossBaits.Clear(); FruHouseOfLightBossCasts = 0; return true;
            case "P2AbsoluteZero": FruAbsoluteZeroCasts = 0; return true;
            case "P2SwellingFrost": fruSwellingFrostAct = default; FruSwellingFrostCasts = 0; return true;
            case "P2SinboundBlizzard": return true;
            case "P2Intermission":
                fruIntermissionIceVeilInvincible = true;
                Arena = DawntrailUltimateCatalog.FRUArenaCircle20; sbUltSampleRadius = 20f; return true;
            case "P2HiemalStorm": fruHiemalSlowDodges = false; return true;
            case "P2HiemalRay": fruHiemalRayPredicted.Clear(); return true;
        }
        return false;
    }

    private bool ActivateFruP12Rule(BozjaRule rule, string name)
    {
        switch (name)
        {
            case "P1UtopianSkyBlastingZone":
                fruBlastingDangerSpots = 0; fruBlastingZoneAct = DateTime.MaxValue;
                return true;
            case "P2HeavenlyStrike":
                fruHeavenlyAct = Now.AddSeconds(3.9d);
                return true;
            case "P2SwellingFrost":
                fruSwellingFrostAct = Now.AddSeconds(3.2d);
                return true;
            case "P2TwinStillnessSilence":
                fruTwinOracle = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x45A0u);
                foreach (var (s, p) in SbExLivingParty(false))
                    if (s is >= 0 and < 64 && p.Actor.Statuses.Any(st => st.Id == 911u))
                        fruTwinThinIce |= 1UL << s;
                return true;
            case "P2ThinIce":
                foreach (var (s, p) in SbExLivingParty(false))
                    if (s is >= 0 and < 64 && p.Actor.Statuses.Any(st => st.Id == 911u))
                        fruThinIceMask |= 1UL << s;
                return true;
            case "P2SinboundHoly":
                var oracle = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x45A0u);
                if (fruIcicleAoes.Count > 0 && oracle != null)
                {
                    var idealDir = Vector3.Normalize((Center - oracle.Actor.Position) with { Y = 0f });
                    var ic0 = Vector3.Normalize((fruIcicleAoes[0].Cast.Origin - Center) with { Y = 0f });
                    var destDir = SbExOrthoL(ic0);
                    var dot = destDir.X * idealDir.X + destDir.Z * idealDir.Z;
                    fruSinboundDestDir = dot > 0.5f ? destDir : dot < -0.5f ? -destDir : default;
                }
                return true;
            case "P2MirrorMirrorReflectedScytheKickBlue" or "P2MirrorMirrorHouseOfLight":
                // Replay observed 0x18 / 0x01-0x08 map effects are driven dynamically via OnMapEffect
                return true;
            case "P2MirrorMirrorBanish":
                fruMmBanishAnchorMelee = default; fruMmBanishAnchorRanged = default;
                fruMmBanishAroundRanged = 0; fruMmBanishCloserToCenter = 0; fruMmBanishLeftSide = 0;
                if (fruMirrorFirstSources.Count == 2 && fruMirrorSecondSources.Count == 2)
                {
                    fruMmBanishAnchorMelee = fruMirrorFirstSources[0].Actor.Actor.Position;
                    fruMmBanishAnchorRanged = Center + 0.5f * (fruMirrorSecondSources[1].Actor.Actor.Position - Center);
                }
                return true;
            case "P2Intermission":
                fruIntermissionIceVeilInvincible = !(FruIceVeil()?.Actor.Statuses.All(s => s.Id != 775u) ?? false);
                return true;
        }
        return false;
    }

    private void UpdateFruP12()
    {
        if (SbUltHas("P1UtopianSkyAIResolve") && SbUltHas("P1UtopianSkyBlastingZone") && PopCount(fruBlastingSeenDanger) < 3)
        {
            var folded = (fruBlastingDangerSpots | (fruBlastingDangerSpots >> 4)) & 0xF;
            if (Now.AddSeconds(6d) > fruBlastingZoneAct)
            {
                fruBlastingSeenDanger = folded;
            }
            else
            {
                var cos30 = MathF.Cos(30f * MathConstants.DegToRad);
                int[] utoInitSpots = [0, 1, 6, 2, 5, 3, 7, 4];
                foreach (var (_, p) in SbExLivingParty(true))
                {
                    var assign = FruBanishRoleIndex(p);
                    if (assign is < 0 or >= 8) continue;
                    var group = utoInitSpots[assign];
                    var spot = group & 3;
                    if ((folded & (1 << spot)) == 0 || (fruBlastingSeenDanger & (1 << spot)) != 0) continue;
                    var dx = p.Actor.Position.X - Center.X;
                    var dz = p.Actor.Position.Z - Center.Z;
                    var lenSq = dx * dx + dz * dz;
                    var inDonut = lenSq <= 400f && lenSq > 144f;
                    var (ds, dc) = MathF.SinCos((180f - 45f * group) * MathConstants.DegToRad);
                    var inCone = lenSq > 0f && (dx * ds + dz * dc) / MathF.Sqrt(lenSq) >= cos30;
                    if (!(inDonut && inCone))
                        fruBlastingSeenDanger |= 1 << spot;
                }
            }
        }
        if (SbUltHas("P2TwinStillnessSilence") && fruTwinAoes.Count == 2)
        {
            foreach (var (s, p) in SbExLivingParty(false))
                if (s is >= 0 and < 64 && (fruTwinThinIce & (1UL << s)) != 0
                    && fruTwinSlideBack[s] == default && FruLastFrameMovement(p) != default)
                    fruTwinSlideBack[s] = p.PrevPosition;
        }
        if (SbUltHas("P2HiemalRay") && fruHiemalRayPredicted.Count > 0)
            fruHiemalRayPredicted.RemoveAll(e => Now >= e.SpawnAt || Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x1EA1CBu && a.Actor.EventState != 7 && DistanceSquared(a.Actor.Position, e.Pos) < 1f));
    }

    private static int PopCount(int v) => BitOperations.PopCount((uint)v);

    private void FruComputeBoundOfFaithSafeSide()
    {
        if (fruBoundSafeHalo == 0) return;
        Vector3 sum = default;
        foreach (var a in Actors.Values)
            if (!a.Destroyed && a.Actor.Oid == fruBoundSafeHalo)
                sum += a.Actor.Position - Center;
        fruBoundSafeSide = new(sum.X > 0f ? 1f : -1f, 0f, 0f);
    }

    private void FruRebuildBh1Towers()
    {
        fruBh1Towers.Clear();
        var act = Now.AddSeconds(10.3d);
        for (var i = 0; i < 6; ++i)
        {
            var deg = (240f - i * 60f) * (MathF.PI / 180f);
            var pos = Center + new Vector3(16f * MathF.Sin(deg), 0f, 16f * MathF.Cos(deg));
            fruBh1Towers.Add(new(pos, 4f, 1, 1, fruBh1Forbidden, act));
        }
    }

    private bool StartFruP12(BozjaActor actor, BozjaRule rule)
    {
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "P1CyclonicBreakSpreadStack" when spell.ActionId is 40144u or 40329u:
                fruCyclonicAct = SbUltCastFinish(actor, 2.7d);
                foreach (var (_, p) in SbExLivingParty(true))
                    if (FruIsSupport(p)) fruCyclonicStacks.Add(new(p, 6f, fruCyclonicAct, 2, 8, 0UL));
                return true;
            case "P1CyclonicBreakSpreadStack" when spell.ActionId is 40148u or 40330u:
                fruCyclonicAct = SbUltCastFinish(actor, 2.7d);
                foreach (var (_, p) in SbExLivingParty(true))
                    fruCyclonicSpreads.Add(new(p, 6f, fruCyclonicAct));
                return true;
            case "P1UtopianSkySpreadStack" when spell.ActionId is 40154u or 40155u:
                fruUtopianMechanic = spell.ActionId == 40154u ? 2 : 1;
                return true;
            case "P1BrightfireLarge" when spell.ActionId == 40153u:
                Casts.Add(EwExMakeCast(rule, actor, DawntrailUltimateCatalog.FruCircle10, spell.Location, 0f, SbUltCastFinish(actor)));
                return true;
            case "P1Blastburn" when spell.ActionId is 40162u or 40130u:
                fruBlastburnCaster = actor;
                return true;
            case "P1BoundOfFaith" when spell.ActionId is 40150u or 40151u:
                fruBoundSafeHalo = spell.ActionId == 40150u ? 0x459Eu : 0x459Du;
                return true;
            case "P1ExplosionBurnout" when spell.ActionId == 40134u:
                fruExplosionWideLine = true;
                Casts.Add(EwExMakeCast(rule, actor, DawntrailUltimateCatalog.FruRect80x10, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "P1Explosion" when spell.ActionId is 40135u or 40131u or 40125u or 40122u or 40126u or 40123u or 40124u or 40127u:
                var minSoakers = spell.ActionId is 40135u or 40131u ? 1 : spell.ActionId is 40125u or 40122u ? 2 : spell.ActionId is 40126u or 40123u ? 3 : 4;
                fruExplosionAct = SbUltCastFinish(actor);
                fruExplosionTowers.Add((new(spell.Location, 4f, minSoakers, minSoakers, 0UL, fruExplosionAct), actor.Actor.Id));
                if (fruExplosionTowers.Count == 3)
                {
                    fruExplosionTowers.Sort(static (a, b) => a.Tower.Position.Z.CompareTo(b.Tower.Position.Z));
                    var sumX = fruExplosionTowers.Sum(x => x.Tower.Position.X - 100f);
                    fruExplosionTowerDir = new(sumX > 0f ? 1f : -1f, 0f, 0f);
                }
                return true;

            case "P2QuadrupleSlap" when spell.ActionId == 40191u:
                fruQuadSource = actor;
                return true;
            case "P2IcicleImpact" when spell.ActionId == 40198u:
                fruIcicleAoes.Add((EwExMakeCast(rule, actor, DawntrailUltimateCatalog.FruCircle10, spell.Location, 0f, SbUltCastFinish(actor)), false));
                return true;
            case "P2DiamondDustHouseOfLight" when spell.ActionId is 40202u or 40203u:
                fruDdHouseSource = actor;
                fruDdHouseAct = SbUltCastFinish(actor, 0.8d);
                return true;
            case "P2TwinStillnessSilence" when spell.ActionId is 40193u or 40194u:
                var sRot = spell.Rotation ?? actor.Actor.Rotation;
                var front = DawntrailUltimateCatalog.FruTwinFrontCone;
                var back = DawntrailUltimateCatalog.FruTwinBackCone;
                var act = SbUltCastFinish(actor);
                if (spell.ActionId == 40193u)
                {
                    fruTwinAoes.Add(EwExMakeCast(rule, actor, front, spell.Location, sRot, act));
                    fruTwinAoes.Add(EwExMakeCast(rule, actor, back, spell.Location, SbExNormalizeAngle(sRot + MathF.PI), act.AddSeconds(2.1d)));
                }
                else
                {
                    fruTwinAoes.Add(EwExMakeCast(rule, actor, back, spell.Location, sRot, act));
                    fruTwinAoes.Add(EwExMakeCast(rule, actor, front, spell.Location, SbExNormalizeAngle(sRot + MathF.PI), act.AddSeconds(2.1d)));
                }
                return true;
            case "P2SinboundHoly" when spell.ActionId == 40208u:
                foreach (var (_, p) in SbExLivingParty(false))
                    if (EwExHealer(p))
                        fruSinboundStacks.Add(new(p, 6f, SbUltCastFinish(actor, 0.9d), 4, 8, 0UL));
                return true;
            case "P2MirrorMirrorReflectedScytheKickBlue" when spell.ActionId == 40203u && fruMirrorBlueDir != default:
                fruMirrorBlueAoe = EwExMakeCast(rule, actor, DawntrailUltimateCatalog.FruDonut4_20, Center + 20f * fruMirrorBlueDir, 0f, SbUltCastFinish(actor));
                return true;
            case "P2MirrorMirrorHouseOfLight" when spell.ActionId == 40203u:
                var mAct = SbUltCastFinish(actor, 0.7d);
                fruMirrorFirstSources.Add((actor, mAct));
                if (fruMirrorHouseBlueRad is { } bRad)
                {
                    var targetPos = Center + new Vector3(20f * MathF.Sin(bRad), 0f, 20f * MathF.Cos(bRad));
                    var mirror = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x45A1u).MinBy(a => DistanceSquared(a.Actor.Position, targetPos));
                    if (mirror != null) fruMirrorFirstSources.Add((mirror, mAct));
                }
                return true;
            case "P2MirrorMirrorHouseOfLight" when spell.ActionId == 40205u:
                fruMirrorSecondSources.Add((actor, SbUltCastFinish(actor, 0.6d)));
                if (fruMirrorSecondSources.Count == 2 && fruMirrorHouseBlueRad is { } bRad2)
                {
                    var p0 = fruMirrorSecondSources[0].Actor.Actor.Position - Center;
                    var p1 = fruMirrorSecondSources[1].Actor.Actor.Position - Center;
                    var d1 = SbExNormalizeAngle(MathF.Atan2(p0.X, p0.Z) - bRad2);
                    var d2 = SbExNormalizeAngle(MathF.Atan2(p1.X, p1.Z) - bRad2);
                    var d1abs = MathF.Abs(d1);
                    var d2abs = MathF.Abs(d2);
                    var swap = MathF.Abs(d2abs - d1abs) <= 0.1f ? d2 > 0f : d2abs > d1abs;
                    if (swap) (fruMirrorSecondSources[1], fruMirrorSecondSources[0]) = (fruMirrorSecondSources[0], fruMirrorSecondSources[1]);
                    var m0 = fruMirrorSecondSources[0].Actor.Actor.Position - Center;
                    var m1 = fruMirrorSecondSources[1].Actor.Actor.Position - Center;
                    var oL = SbExOrthoL(m0);
                    fruMirrorRedRangedLeftOfMelee = oL.X * m1.X + oL.Z * m1.Z > 0f;
                }
                return true;
            case "P2MirrorMirrorBanish" or "P2LightRampantBanish" when spell.ActionId == 40220u:
                foreach (var (_, p) in SbExLivingParty(true))
                    if (FruIsSupport(p)) fruBanishStacks.Add(new(p, 5f, SbUltCastFinish(actor, 0.1d), 2, 8, 0UL));
                return true;
            case "P2MirrorMirrorBanish" or "P2LightRampantBanish" when spell.ActionId == 40221u:
                foreach (var (_, p) in SbExLivingParty(true))
                    fruBanishSpreads.Add(new(p, 5f, SbUltCastFinish(actor, 0.1d)));
                return true;
            case "P2HouseOfLightBoss" when spell.ActionId == 40189u:
                var hAct = SbUltCastFinish(actor, 0.9d);
                foreach (var (_, p) in SbExLivingParty(true))
                    fruHouseBossBaits.Add(new(actor, p, DawntrailUltimateCatalog.FruHouseOfLightBossCone, hAct));
                return true;
            case "P2FrigidNeedleCircle" when spell.ActionId == 40200u:
                Casts.Add(EwExMakeCast(rule, actor, DawntrailUltimateCatalog.FruCircle5, spell.Location, 0f, SbUltCastFinish(actor)));
                return true;
            case "P2FrigidNeedleCross" when spell.ActionId == 40201u:
                Casts.Add(EwExMakeCast(rule, actor, DawntrailUltimateCatalog.FruCross40x2_5, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "P2HolyLightBurst" when spell.ActionId == 40219u:
                Casts.Add(EwExMakeCast(rule, actor, DawntrailUltimateCatalog.FruCircle11, spell.Location, 0f, SbUltCastFinish(actor)));
                return true;
        }
        return false;
    }

    private bool FinishFruP12(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "P1Blastburn":
                if (spell.ActionId is 40162u or 40130u) { fruBlastburnCaster = null; ++FruBlastburnCasts; fruExplosionLineDone = true; }
                else if (spell.ActionId is 40161u or 40129u) fruBlastburnAoeDone = true;
                return true;
            case "P1Explosion":
                if (spell.ActionId is 40134u or 40130u)
                {
                    fruExplosionLineDone = true;
                }
                else
                {
                    ++FruExplosionCasts;
                    fruExplosionTowers.RemoveAll(t => t.ActorId == actor.Actor.Id);
                }
                return true;
            case "P2BrightHunger2" when spell.ActionId == 40219u && fruBh2Towers.Count == 0:
                fruBh2Towers.Add(new(Center, 4f, 1, 8, fruBh2Forbidden, Now.AddSeconds(6.5d)));
                return true;
        }
        return false;
    }

    private void ObserveFruP12Effect(BozjaActor caster, uint action, ulong target, Vector3 position, ulong[]? targets, ushort? rotationInt = null)
    {
        switch (action)
        {
            case 40147u when SbUltHas("P1CyclonicBreakSpreadStack"): fruCyclonicStacks.Clear(); break;
            case 40149u when SbUltHas("P1CyclonicBreakSpreadStack"): fruCyclonicSpreads.Clear(); break;
            case 40145u:
                if (SbUltHas("P1CyclonicBreakSpreadStack")) fruCyclonicFullHints = true;
                if (SbUltHas("P1CyclonicBreakProtean")) ++FruCyclonicProteanCasts;
                if (SbUltHas("P1CyclonicBreakCone"))
                {
                    var rot = rotationInt is { } rr ? rr * (MathF.Tau / 65535f) - MathF.PI : (caster.Actor.Cast?.Rotation ?? caster.Actor.Rotation);
                    fruCyclonicCones.Add(EwExMakeCast(SbUltRule("P1CyclonicBreakCone")!, caster, DawntrailUltimateCatalog.FruCyclonicCone,
                        SbExQuantized(caster.Actor.Position), rot, Now.AddSeconds(2d)));
                }
                break;
            case 40146u when SbUltHas("P1CyclonicBreakCone"):
                if (Now > fruCyclonicBundle)
                {
                    fruCyclonicBundle = Now.AddSeconds(1d);
                    ++FruCyclonicConeCasts;
                    var dRot = 22.5f * (MathF.PI / 180f);
                    for (var i = 0; i < fruCyclonicCones.Count; ++i)
                        fruCyclonicCones[i] = fruCyclonicCones[i] with { Rotation = fruCyclonicCones[i].Rotation - dRot };
                }
                break;
            case 40169u when SbUltHas("P1PowderMarkTrail"):
                ++FruPowderMarkCasts; fruPowderTarget = null; break;
            case 40157u when SbUltHas("P1UtopianSkyBlastingZone"):
                ++FruBlastingZoneCasts; fruBlastingZoneAoes.Clear(); break;
            case 40159u when SbUltHas("P1UtopianSkySpreadStack"): fruUtopianStacks.Clear(); break;
            case 40160u when SbUltHas("P1UtopianSkySpreadStack"): fruUtopianSpreads.Clear(); break;
            case 40164u:
                if (SbUltHas("P1TurnOfHeavensBurnout")) ++FruP1BurnoutCasts;
                if (SbUltHas("P1BoundOfFaithAIKnockback")) fruBoundHorizDone = true;
                break;
            case 40161u when SbUltHas("P1TurnOfHeavensBurntStrikeFire"): ++FruP1BurntFireCasts; break;
            case 40163u when SbUltHas("P1TurnOfHeavensBurntStrikeLightning"): ++FruP1BurntLightningCasts; break;
            case 40152u when SbUltHas("P1BrightfireSmall"): ++FruBrightfireSmallCasts; break;
            case 40129u when SbUltHas("P1ExplosionBurntStrikeFire"): ++FruExplosionBurntFireCasts; break;
            case 40133u when SbUltHas("P1ExplosionBurntStrikeLightning"): ++FruExplosionBurntLightningCasts; break;
            case 40134u when SbUltHas("P1ExplosionBurnout"): ++FruExplosionBurnoutCasts; break;
            case 40202u when SbUltHas("P2AxeKick"): ++FruAxeKickCasts; break;
            case 40203u when SbUltHas("P2ScytheKick"): ++FruScytheKickCasts; break;
            case 40171u when SbUltHas("P1BoundOfFaithAIStack"): fruBoundHaveFetters = true; break;
            case 40167u when SbUltHas("P1BoundOfFaith"): fruBoundOfFaithStacks.Clear(); break;
            case 40142u or 40156u when SbUltHas("P1FallOfFaith"): ++FruFallOfFaithCasts; break;
            case 40191u or 40192u when SbUltHas("P2QuadrupleSlap"):
                fruQuadPrevTarget = target == caster.Actor.Id && targets is { Length: > 0 } ? targets[0] : target;
                break;
            case 40198u when SbUltHas("P2IcicleImpact"): ++FruIcicleCasts; break;
            case 40206u:
                if (SbUltHas("P2IcicleImpact"))
                    for (var i = 0; i < Math.Min(2, fruIcicleAoes.Count); ++i)
                        fruIcicleAoes[i] = (fruIcicleAoes[i].Cast, true);
                if (SbUltHas("P2DiamondDustHouseOfLight")) ++FruDdHouseOfLightCasts;
                if (SbUltHas("P2MirrorMirrorHouseOfLight")) ++FruMirrorHouseOfLightCasts;
                break;
            case 40199u:
                if (SbUltHas("P2IcicleImpact"))
                    for (var i = 2; i < fruIcicleAoes.Count; ++i)
                        fruIcicleAoes[i] = (fruIcicleAoes[i].Cast, true);
                if (SbUltHas("P2FrigidStone")) { ++FruFrigidStoneCasts; fruFrigidStoneBaits.Clear(); }
                break;
            case 40200u when SbUltHas("P2FrigidNeedleCircle"): ++FruFrigidNeedleCircleCasts; break;
            case 40201u when SbUltHas("P2FrigidNeedleCross"): ++FruFrigidNeedleCrossCasts; break;
            case 40205u when SbUltHas("P2MirrorMirrorReflectedScytheKickRed"): ++FruMirrorRedCasts; break;
            case 40207u when SbUltHas("P2HeavenlyStrike"): ++FruHeavenlyStrikeCasts; break;
            case 40219u when SbUltHas("P2HolyLightBurst"): ++FruHolyLightCasts; break;
            case 40209u when SbUltHas("P2SinboundHoly"):
                if (Now > fruSinboundNextExp)
                {
                    if (FruSinboundHolyCasts == 0)
                        foreach (var (s, p) in SbExLivingParty(false))
                            if (s is >= 0 and < 64) fruSinboundInitSpots[s] = p.Actor.Position;
                    ++FruSinboundHolyCasts;
                    fruSinboundNextExp = Now.AddSeconds(0.5d);
                }
                break;
            case 40185u when SbUltHas("P2ShiningArmor"): ++FruShiningArmorCasts; break;
            case 40193u or 40194u or 40195u or 40196u when SbUltHas("P2TwinStillnessSilence"):
                ++FruTwinCasts;
                if (fruTwinAoes.Count != 0) fruTwinAoes.RemoveAt(0);
                break;
            case 40211u when SbUltHas("P2HallowedRay"): ++FruHallowedRayCasts; fruHallowedRaySource = null; break;
            case 40204u when SbUltHas("P2MirrorMirrorReflectedScytheKickBlue"): fruMirrorBlueAoe = null; break;
            case 40222u when SbUltHas("P2MirrorMirrorBanish") || SbUltHas("P2LightRampantBanish"): fruBanishStacks.Clear(); break;
            case 40223u when SbUltHas("P2MirrorMirrorBanish") || SbUltHas("P2LightRampantBanish"): fruBanishSpreads.Clear(); break;
            case 40218u when SbUltHas("P2LuminousHammer"):
                ++FruLuminousHammerCasts;
                break;
            case 40213u:
                if (SbUltHas("P2BrightHunger1")) { ++FruBrightHunger1Casts; fruBh1Towers.Clear(); }
                if (SbUltHas("P2BrightHunger2")) { ++FruBrightHunger2Casts; fruBh2Towers.Clear(); }
                break;
            case 40217u when SbUltHas("P2PowerfulLight"): fruPowerfulLightStacks.Clear(); break;
            case 40188u when SbUltHas("P2HouseOfLightBoss"): ++FruHouseOfLightBossCasts; fruHouseBossBaits.Clear(); break;
            case 40333u when SbUltHas("P2AbsoluteZero"): ++FruAbsoluteZeroCasts; break;
            case 40225u when SbUltHas("P2SwellingFrost"): ++FruSwellingFrostCasts; break;
            case 40257u:
                if (SbUltHas("P2HiemalStorm")) fruHiemalSlowDodges = true;
                if (SbUltHas("P2HiemalRay"))
                {
                    var tgtPos = Actors.GetValueOrDefault(target)?.Actor.Position ?? position;
                    fruHiemalRayPredicted.Add((tgtPos, Now.AddSeconds(0.7d)));
                }
                break;
        }
    }

    private List<EwExBait> FruPowderMarkBaits()
    {
        var baits = new List<EwExBait>(2);
        if (fruPowderTarget != null && Primary != null)
        {
            var closest = SbExLivingParty(false).Where(x => !ReferenceEquals(x.Actor, fruPowderTarget))
                .MinBy(x => DistanceSquared(x.Actor.Actor.Position, fruPowderTarget.Actor.Position)).Actor;
            baits.Add(new(Primary, fruPowderTarget, DawntrailUltimateCatalog.FruCircle10, fruPowderAct));
            if (closest != null) baits.Add(new(Primary, closest, DawntrailUltimateCatalog.FruCircle10, fruPowderAct));
        }
        return baits;
    }

    private List<(BozjaActor? Source, BozjaActor Target, GeometryTemplate Shape, bool IsFire)> FruFallActiveBaits(BozjaActor viewer, bool wantDangerous)
    {
        var list = new List<(BozjaActor? Source, BozjaActor Target, GeometryTemplate Shape, bool IsFire)>();
        var slot = SbExSlot(viewer);
        if (fruFallTetherTargets.Count != 4 || FruFallOfFaithCasts >= fruFallTetherTargets.Count) return list;
        var isFire = (fruFallFireMask & (1UL << FruFallOfFaithCasts)) != 0;
        var source = fruFallTetherTargets[FruFallOfFaithCasts];
        var order = slot is >= 0 and < 64 ? fruFallPlayerOrder[slot] : 0;
        var shouldBait = order == 0 || ((order is 2 or 4 or 7 or 8) == ((FruFallOfFaithCasts & 1) != 0));
        var count = isFire ? 1 : 3;
        var baiters = SbExLivingParty(false).Where(x => !ReferenceEquals(x.Actor, source))
            .OrderBy(x => DistanceSquared(x.Actor.Actor.Position, source.Actor.Position)).Take(count);
        foreach (var (_, target) in baiters)
        {
            var dangerous = !shouldBait || (!isFire && !ReferenceEquals(target, viewer));
            if (dangerous == wantDangerous)
                list.Add((source, target, isFire ? DawntrailUltimateCatalog.FruFallFireCone : DawntrailUltimateCatalog.FruFallLightningCone, isFire));
        }
        return list;
    }

    private List<EwExBait> FruDdHouseBaits()
    {
        var baits = new List<EwExBait>(4);
        if (fruDdHouseSource == null || fruDdHouseForbidden == 0) return baits;
        var party = SbExLivingParty(false).ToArray();
        var len = party.Length;
        var srcPos = fruDdHouseSource.Actor.Position;
        var distances = new (BozjaActor Actor, float DistSq)[len];
        for (var i = 0; i < len; ++i)
            distances[i] = (party[i].Actor, DistanceSquared(party[i].Actor.Actor.Position, srcPos));
        var targets = Math.Min(4, len);
        for (var i = 0; i < targets; ++i)
        {
            var selIdx = i;
            for (var j = i + 1; j < len; ++j)
                if (distances[j].DistSq < distances[selIdx].DistSq)
                    selIdx = j;
            if (selIdx != i)
                (distances[selIdx], distances[i]) = (distances[i], distances[selIdx]);
            baits.Add(new(fruDdHouseSource, distances[i].Actor, DawntrailUltimateCatalog.FruHouseOfLightCone, fruDdHouseAct));
        }
        return baits;
    }

    private List<EwExBait> FruMirrorHouseBaits()
    {
        var baits = new List<EwExBait>(8);
        var sources = FruMirrorHouseOfLightCasts == 0 ? fruMirrorFirstSources : fruMirrorSecondSources;
        foreach (var (src, act) in sources)
            foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, src.Actor.Position)).Take(4))
                baits.Add(new(src, p, DawntrailUltimateCatalog.FruHouseOfLightCone, act));
        return baits;
    }

    private List<EwExBait> FruIntermissionBaits()
    {
        var baits = new List<EwExBait>();
        foreach (var c in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x45A4u))
        {
            var baiter = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, c.Actor.Position)).Actor;
            if (baiter != null) baits.Add(new(c, baiter, DawntrailUltimateCatalog.FruSinboundBlizzardCone, default));
        }
        return baits;
    }

    private IEnumerable<BozjaAoe> FruP12Visible(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P1CyclonicBreakCone":
                foreach (var a in fruCyclonicCones) yield return new(a, false);
                break;
            case "P1UtopianSkyBlastingZone":
                foreach (var a in fruBlastingZoneAoes) yield return new(a, false);
                break;
            case "P1BrightfireLarge":
                foreach (var c in Casts.Where(c => c.Rule == rule)) yield return new(c, false, Risky: fruBrightfireLargeRisky);
                break;
            case "P1ExplosionBurnout":
                foreach (var c in Casts.Where(c => c.Rule == rule)) yield return new(c, false, Risky: fruExplosionBurnoutRisky);
                break;
            case "P1Explosion":
                foreach (var a in DtSavTowerVisible(viewer, rule, fruExplosionTowers.Select(t => t.Tower).ToArray())) yield return a;
                break;
            case "P1FallOfFaith":
                foreach (var (src, tgt, shape, _) in FruFallActiveBaits(viewer, true))
                    if (src != null)
                        yield return new(EwExMakeCast(rule, src, shape, src.Actor.Position,
                            MathF.Atan2(tgt.Actor.Position.X - src.Actor.Position.X, tgt.Actor.Position.Z - src.Actor.Position.Z), default), false);
                break;
            case "P2IcicleImpact":
                for (var i = FruIcicleCasts; i < fruIcicleAoes.Count; ++i)
                {
                    var (cast, risky) = fruIcicleAoes[i];
                    yield return new(cast, false, Risky: risky);
                }
                break;
            case "P2FrigidNeedleCircle" or "P2FrigidNeedleCross":
                foreach (var c in Casts.Where(c => c.Rule == rule)) yield return new(c, false, Risky: fruFrigidNeedleRisky);
                break;
            case "P2TwinStillnessSilence":
                if (fruTwinAoes.Count != 0) yield return new(fruTwinAoes[0], false);
                break;
            case "P2SinboundHolyVoidzone":
                foreach (var z in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EBC4Fu && a.Actor.EventState != 7))
                    yield return new(EwExMakeCast(rule, z, DawntrailUltimateCatalog.FruCircle6, z.Actor.Position, 0f, default), false);
                break;
            case "P2HallowedRay" when fruHallowedRaySource != null:
                var tgtSlot = Array.IndexOf(fruHallowedRayRoles, 2);
                if (tgtSlot >= 0)
                {
                    var tgtActor = SbExLivingParty(true).FirstOrDefault(x => x.Slot == tgtSlot).Actor;
                    if (tgtActor != null)
                    {
                        var rot = MathF.Atan2(tgtActor.Actor.Position.X - fruHallowedRaySource.Actor.Position.X,
                            tgtActor.Actor.Position.Z - fruHallowedRaySource.Actor.Position.Z);
                        yield return new(EwExMakeCast(rule, fruHallowedRaySource, DawntrailUltimateCatalog.FruHallowedRayRect,
                            fruHallowedRaySource.Actor.Position, rot, fruHallowedRayAct), true);
                    }
                }
                break;
            case "P2MirrorMirrorReflectedScytheKickBlue" when fruMirrorBlueAoe != null:
                yield return new(fruMirrorBlueAoe, false);
                break;
            case "P2BrightHunger1":
                foreach (var a in DtSavTowerVisible(viewer, rule, fruBh1Towers)) yield return a;
                break;
            case "P2BrightHunger2":
                foreach (var a in DtSavTowerVisible(viewer, rule, fruBh2Towers)) yield return a;
                break;
            case "P2HolyLightBurst":
                var shown = 0;
                foreach (var c in Casts.Where(c => c.Rule == rule).OrderBy(c => c.Activation))
                {
                    yield return new(c, false);
                    if (++shown == 3) break;
                }
                break;
            case "P2HiemalRay":
                foreach (var z in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EA1CBu && a.Actor.EventState != 7))
                    yield return new(EwExMakeCast(rule, z, DawntrailUltimateCatalog.FruCircle4, z.Actor.Position, 0f, default), false);
                foreach (var (pos, spawnAt) in fruHiemalRayPredicted)
                    if (Primary != null)
                        yield return new(EwExMakeCast(rule, Primary, DawntrailUltimateCatalog.FruCircle4, pos, 0f, spawnAt), false);
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> FruP12ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P1CyclonicBreakProtean" when Primary != null:
                foreach (var (_, p) in SbExLivingParty(false))
                    yield return (EwExMakeCast(rule, Primary, DawntrailUltimateCatalog.FruCyclonicCone, Primary.Actor.Position,
                        MathF.Atan2(p.Actor.Position.X - Primary.Actor.Position.X, p.Actor.Position.Z - Primary.Actor.Position.Z), default), true, false);
                break;
            case "P1CyclonicBreakSpreadStack":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruCyclonicStacks, fruCyclonicSpreads)) yield return (o.Cast, o.Safe, false);
                break;
            case "P1PowderMarkTrail":
                foreach (var o in EwExBaitOutlines(viewer, rule, FruPowderMarkBaits(), true)) yield return (o.Cast, o.Safe, false);
                break;
            case "P1UtopianSkySpreadStack":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruUtopianStacks, fruUtopianSpreads)) yield return (o.Cast, o.Safe, false);
                break;
            case "P1BoundOfFaith":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruBoundOfFaithStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "P1FallOfFaith":
                foreach (var (src, tgt, shape, isFire) in FruFallActiveBaits(viewer, false))
                    if (src != null)
                        yield return (EwExMakeCast(rule, src, shape, src.Actor.Position,
                            MathF.Atan2(tgt.Actor.Position.X - src.Actor.Position.X, tgt.Actor.Position.Z - src.Actor.Position.Z), default), isFire, false);
                break;
            case "P2FrigidStone":
                foreach (var b in fruFrigidStoneBaits)
                    if (ReferenceEquals(b.Target, viewer))
                        yield return (EwExMakeCast(rule, b.Target, b.Shape, b.Target.Actor.Position, 0f, b.Activation), true, false);
                break;
            case "P2DiamondDustHouseOfLight":
                foreach (var o in EwExBaitOutlines(viewer, rule, FruDdHouseBaits(), false)) yield return (o.Cast, o.Safe, false);
                break;
            case "P2ThinIce" when SbExSlot(viewer) is >= 0 and < 64 && (fruThinIceMask & (1UL << SbExSlot(viewer))) != 0:
                // 32f circle drawn in ThinIce foreground using Colors.Vulnerable; here outline circle 32f
                yield return (EwExMakeCast(rule, viewer, new CircleTemplate(32f), viewer.Actor.Position, 0f, default), false, false);
                break;
            case "P2SinboundHoly":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruSinboundStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "P2MirrorMirrorReflectedScytheKickBlue" when fruMirrorBlueDir != default:
                var mirrorPos = Center + 20f * fruMirrorBlueDir;
                var facing = MathF.Atan2(-fruMirrorBlueDir.X, -fruMirrorBlueDir.Z);
                yield return (EwExMakeCast(rule, viewer, DawntrailUltimateCatalog.FruCircle1, mirrorPos, facing, default), false, true);
                break;
            case "P2MirrorMirrorHouseOfLight":
                foreach (var o in EwExBaitOutlines(viewer, rule, FruMirrorHouseBaits(), false)) yield return (o.Cast, o.Safe, false);
                break;
            case "P2MirrorMirrorBanish" or "P2LightRampantBanish":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruBanishStacks, fruBanishSpreads)) yield return (o.Cast, o.Safe, false);
                break;
            case "P2LuminousHammer":
                foreach (var o in EwExBaitOutlines(viewer, rule, fruLuminousBaits, true)) yield return (o.Cast, o.Safe, false);
                break;
            case "P2PowerfulLight":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruPowerfulLightStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "P2HouseOfLightBoss":
                foreach (var o in EwExBaitOutlines(viewer, rule, fruHouseBossBaits, false)) yield return (o.Cast, o.Safe, false);
                break;
            case "P2Intermission":
                foreach (var b in FruIntermissionBaits())
                    if (ReferenceEquals(b.Target, viewer))
                    {
                        var rot = MathF.Atan2(b.Target.Actor.Position.X - b.Source.Actor.Position.X,
                            b.Target.Actor.Position.Z - b.Source.Actor.Position.Z);
                        yield return (EwExMakeCast(rule, b.Source, b.Shape, b.Source.Actor.Position, rot, default), true, false);
                    }
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool NoColor)> FruP12ForegroundLines(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule) || rule.Component != "P2LightRampant") yield break;
        foreach (var (s, p) in SbExLivingParty(true))
        {
            if (s is >= 0 and < 64 && fruLrTetherTargets[s] is { } tgt)
            {
                var far = DistanceSquared(p.Actor.Position, tgt.Actor.Position) >= 625f;
                yield return (p.Actor.Position, tgt.Actor.Position, far, !far);
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> FruP12Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        var imm = new DateTime[3];
        if (slot is >= 0 and < 64) { imm[0] = immunity[slot, 0]; imm[1] = immunity[slot, 1]; imm[2] = immunity[slot, 2]; }

        switch (rule.Component)
        {
            case "P1Blastburn" when fruBlastburnCaster is { } bCaster:
                var bRot = bCaster.Cast?.Rotation ?? bCaster.Actor.Rotation;
                var (sin, cos) = MathF.SinCos(bRot);
                var orthoL = new Vector3((float)cos, 0f, -(float)sin);
                var kind = orthoL.X * (viewer.Actor.Position.X - bCaster.Actor.Position.X) + orthoL.Z * (viewer.Actor.Position.Z - bCaster.Actor.Position.Z) > 0f
                    ? FruKbKind.DirLeft : FruKbKind.DirRight;
                foreach (var (from, to) in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, imm,
                    [(bCaster.Actor.Position, 15f, fruBlastburnCaster.Cast != null ? SbUltCastFinish(bCaster) : default, null, bRot, kind, true)]))
                    yield return (from, to, false);
                break;
            case "P2HeavenlyStrike":
                foreach (var (from, to) in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, imm,
                    [(Center, 12f, fruHeavenlyAct, null, 0f, FruKbKind.AwayFromOrigin, false)]))
                    yield return (from, to, false);
                break;
            case "P2ThinIce" when slot is >= 0 and < 64 && (fruThinIceMask & (1UL << slot)) != 0:
                foreach (var (from, to) in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, imm,
                    [(viewer.Actor.Position, 32f, default, null, viewer.Actor.Rotation, FruKbKind.DirForward, false)]))
                    yield return (from, to, false);
                break;
            case "P2SwellingFrost":
                foreach (var (from, to) in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, imm,
                    [(Center, 10f, fruSwellingFrostAct, null, 0f, FruKbKind.AwayFromOrigin, true)]))
                    yield return (from, to, false);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool ObjectColor, bool CyanColor)> FruP12ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        if (rule.Component == "P1FallOfFaith" && fruFallTetherTargets.Count == 4 && FruFallOfFaithCasts < 4)
        {
            var slot = SbExSlot(viewer);
            var order = slot is >= 0 and < 64 ? fruFallPlayerOrder[slot] : 0;
            if (order > 0)
            {
                var nextCast = (order is 2 or 4 or 7 or 8) ? 1 : 0;
                if (FruFallOfFaithCasts > nextCast) nextCast += 2;
                if (FruFallOfFaithCasts <= nextCast && nextCast < fruFallTetherTargets.Count)
                {
                    var baitSource = fruFallTetherTargets[nextCast];
                    yield return (baitSource, true, false, false);
                }
            }
        }
    }

    private IEnumerable<BozjaHint> FruP12Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P1CyclonicBreakSpreadStack":
                if (fruCyclonicFullHints)
                    foreach (var h in EwExUniformStackSpreadHints(viewer, fruCyclonicStacks, fruCyclonicSpreads)) yield return h;
                else if (fruCyclonicStacks.Count > 0) yield return new("Prepare to stack", false);
                else if (fruCyclonicSpreads.Count > 0) yield return new("Prepare to spread", false);
                break;
            case "P1PowderMarkTrail" when fruPowderTarget != null:
                var closest = SbExLivingParty(false).Where(x => !ReferenceEquals(x.Actor, fruPowderTarget))
                    .MinBy(x => DistanceSquared(x.Actor.Actor.Position, fruPowderTarget.Actor.Position)).Actor;
                if (closest != null)
                {
                    if (AlthykTank(viewer))
                    {
                        if (!ReferenceEquals(viewer, closest) && !ReferenceEquals(viewer, fruPowderTarget))
                            yield return new("Get closer to co-tank!");
                        else if (SbExLivingParty(false).Any(x => !ReferenceEquals(x.Actor, viewer) && DistanceSquared(x.Actor.Actor.Position, viewer.Actor.Position) <= 100f && !AlthykTank(x.Actor)))
                            yield return new("Bait away from raid!");
                    }
                    else if (ReferenceEquals(viewer, closest) || DistanceSquared(viewer.Actor.Position, fruPowderTarget.Actor.Position) <= 100f || DistanceSquared(viewer.Actor.Position, closest.Actor.Position) <= 100f)
                    {
                        yield return new("GTFO from tanks!");
                    }
                }
                break;
            case "P1UtopianSkySpreadStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruUtopianStacks, fruUtopianSpreads)) yield return h;
                break;
            case "P1Blastburn" when fruBlastburnAoeDone && FruP12Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)):
                yield return new("About to be knocked into danger!");
                break;
            case "P1BoundOfFaith" when fruBoundHints:
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruBoundOfFaithStacks, [])) yield return h;
                break;
            case "P1FallOfFaith":
                var fo = slot is >= 0 and < 64 ? fruFallPlayerOrder[slot] : 0;
                if (fo > 4) yield return new($"Help group {(fo < 7 ? 1 : 2)}", false);
                else if (fo > 0) yield return new($"Order: {fo}", false);
                foreach (var (src, tgt, shape, _) in FruFallActiveBaits(viewer, true))
                    if (src != null && shape.Resolve(src.Actor.Position,
                        MathF.Atan2(tgt.Actor.Position.X - src.Actor.Position.X, tgt.Actor.Position.Z - src.Actor.Position.Z), null)
                        .Contains(viewer.Actor.Position, 0f))
                    { yield return new("GTFO from baited aoe!"); break; }
                break;
            case "P1Explosion":
                foreach (var h in DtSavTowerHints(viewer, fruExplosionTowers.Select(t => t.Tower).ToArray())) yield return h;
                break;
            case "P2QuadrupleSlap":
                if (fruQuadSource != null && fruQuadSource.Actor.TargetId == fruQuadPrevTarget && AlthykTank(viewer))
                    yield return new(fruQuadPrevTarget != viewer.Actor.Id ? "Provoke!" : "Pass aggro!");
                break;
            case "P2FrigidStone" when fruFrigidStoneEnableHints:
                foreach (var h in EwExBaitHints(viewer, fruFrigidStoneBaits, true, 0)) yield return h;
                break;
            case "P2DiamondDustHouseOfLight":
                var ddBaits = FruDdHouseBaits();
                if (ddBaits.Count > 0)
                {
                    var idx = ddBaits.FindIndex(b => ReferenceEquals(b.Target, viewer));
                    var forb = slot is >= 0 and < 64 && (fruDdHouseForbidden & (1UL << slot)) != 0;
                    if (forb) { if (idx >= 0) yield return new("Stay farther away!"); }
                    else
                    {
                        if (idx < 0) yield return new("Stay closer to bait!");
                        else
                        {
                            var b = ddBaits[idx];
                            var rot = MathF.Atan2(b.Target.Actor.Position.X - b.Source.Actor.Position.X, b.Target.Actor.Position.Z - b.Source.Actor.Position.Z);
                            var cone = b.Shape.Resolve(b.Source.Actor.Position, rot, null);
                            if (SbExLivingParty(false).Any(x => !ReferenceEquals(x.Actor, b.Target) && cone.Contains(x.Actor.Actor.Position, 0f)))
                                yield return new("Bait cone away from raid!");
                        }
                    }
                    foreach (var b in ddBaits)
                    {
                        if (ReferenceEquals(b.Target, viewer)) continue;
                        var rot = MathF.Atan2(b.Target.Actor.Position.X - b.Source.Actor.Position.X, b.Target.Actor.Position.Z - b.Source.Actor.Position.Z);
                        if (b.Shape.Resolve(b.Source.Actor.Position, rot, null).Contains(viewer.Actor.Position, 0f))
                        { yield return new("GTFO from baited cone!"); break; }
                    }
                }
                break;
            case "P2HeavenlyStrike":
                if (FruP12Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
            case "P2ThinIce":
                var firstMove = FruP12Movements(viewer, rule).FirstOrDefault();
                if (firstMove != default)
                {
                    var unsafeSlide = !Arena.Contains(firstMove.To, 0f)
                        || (fruTwinAoes.Count > 0 && fruTwinAoes[0].Shape!.Resolve(fruTwinAoes[0].Origin, fruTwinAoes[0].Rotation, null).Contains(firstMove.To, 0f));
                    if (unsafeSlide) yield return new("You are risking to slide into danger!");
                }
                break;
            case "P2SinboundHoly":
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruSinboundStacks, [])) yield return h;
                break;
            case "P2ShiningArmor" when fruShiningArmorSource != null:
                var dx = fruShiningArmorSource.Actor.Position.X - viewer.Actor.Position.X;
                var dz = fruShiningArmorSource.Actor.Position.Z - viewer.Actor.Position.Z;
                var dot = MathF.Sin(viewer.Actor.Rotation) * dx + MathF.Cos(viewer.Actor.Rotation) * dz;
                var dist = MathF.Sqrt(dx * dx + dz * dz);
                if (dist > 1e-5f && dot / dist >= 0.707107f) yield return new("Turn away from gaze!");
                break;
            case "P2HallowedRay" when fruHallowedRaySource != null && slot is >= 0 and < 64:
                foreach (var h in EwExWildChargeHints(viewer, fruHallowedRaySource, fruHallowedRayRoles, 3f, 65f)) yield return h;
                break;
            case "P2MirrorMirrorHouseOfLight":
                foreach (var h in EwExBaitHints(viewer, FruMirrorHouseBaits(), false, 0)) yield return h;
                break;
            case "P2MirrorMirrorBanish" or "P2LightRampantBanish":
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruBanishStacks, fruBanishSpreads)) yield return h;
                break;
            case "P2BrightHunger1":
                foreach (var h in DtSavTowerHints(viewer, fruBh1Towers)) yield return h;
                break;
            case "P2PowerfulLight":
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruPowerfulLightStacks, [])) yield return h;
                break;
            case "P2BrightHunger2":
                foreach (var h in DtSavTowerHints(viewer, fruBh2Towers)) yield return h;
                break;
            case "P2HouseOfLightBoss":
                foreach (var h in EwExBaitHints(viewer, fruHouseBossBaits, false, 0)) yield return h;
                break;
            case "P2SwellingFrost":
                if (FruP12Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
            case "P2Intermission":
                foreach (var h in EwExBaitHints(viewer, FruIntermissionBaits(), true, 0)) yield return h;
                break;
        }
    }

    private IEnumerable<string> FruP12GlobalHints(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        if (rule.Component == "P1UtopianSkySpreadStack" && fruUtopianMechanic != 0)
            yield return $"Next: {(fruUtopianMechanic == 1 ? "Spread" : "Stack")}";
        else if (rule.Component == "P1FallOfFaith" && fruFallTetherTargets.Count > FruFallOfFaithCasts)
            yield return string.Join(" -> ", Enumerable.Range(FruFallOfFaithCasts, fruFallTetherTargets.Count - FruFallOfFaithCasts)
                .Select(i => (fruFallFireMask & (1UL << i)) != 0 ? "Fire" : "Lightning"));
    }

    private IEnumerable<BozjaZone> FruP12Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P1UtopianSkyAIInitial":
                yield return new("fru/p1/utopian/init/center", rule.Component, default,
                    new SbExCircleSdfTemplate(Center, 18f), default, 0f);
                var utoAssign = FruBanishRoleIndex(viewer);
                int[] utoInitSpots = [0, 1, 6, 2, 5, 3, 7, 4];
                var utoClock = utoAssign is >= 0 and < 8 ? utoInitSpots[utoAssign] : -1;
                if (utoClock >= 0)
                {
                    yield return new("fru/p1/utopian/init/cone", rule.Component, DateTime.MaxValue,
                        new DtExInvertedConeSdfTemplate(Center, 50f, (180f - 45f * utoClock) * MathConstants.DegToRad, 5f * MathConstants.DegToRad), default, 0f);
                }
                break;
            case "P1UtopianSkyAIResolve":
                var numSeen = PopCount(fruBlastingSeenDanger);
                if (numSeen < 3)
                {
                    var utoResAssign = FruBanishRoleIndex(viewer);
                    int[] utoResSpots = [0, 1, 6, 2, 5, 3, 7, 4];
                    var cSpot = utoResAssign is >= 0 and < 8 ? utoResSpots[utoResAssign] : -1;
                    if (cSpot >= 0 && ((fruBlastingDangerSpots & (1 << cSpot)) != 0 || (fruBlastingSeenDanger & (1 << (cSpot & 3))) != 0))
                        yield return new("fru/p1/utopian/resolve/center", rule.Component, fruBlastingZoneAct,
                            new SbExInvertedCircleSdfTemplate(Center, 5f), default, 0f);
                }
                break;
            case "P1PowderMarkTrail" when Now.AddSeconds(2d) >= fruPowderAct:
                var isTank = AlthykTank(viewer);
                foreach (var (_, p) in SbExLivingParty(false))
                {
                    if (ReferenceEquals(p, viewer)) continue;
                    var otherTank = AlthykTank(p);
                    if (isTank && otherTank)
                    {
                        yield return new($"fru/p1/powder/spread/{p.BirthOrder}", rule.Component, fruPowderAct, DawntrailUltimateCatalog.FruCircle10, p.Actor.Position, 0f);
                        yield return new($"fru/p1/powder/near/{p.BirthOrder}", rule.Component, fruPowderAct, new SbExInvertedCircleSdfTemplate(p.Actor.Position, 13f), default, 0f);
                    }
                    else if (isTank != otherTank)
                    {
                        yield return new($"fru/p1/powder/avoid/{p.BirthOrder}", rule.Component, fruPowderAct, new SbExCircleSdfTemplate(p.Actor.Position, 13f), default, 0f);
                    }
                }
                break;
            case "P1UtopianSkyBlastingZone" when Now.AddSeconds(1d) > fruBlastingZoneAct:
                foreach (var a in fruBlastingZoneAoes)
                    yield return new($"fru/p1/blasting/{a.Origin.X:F1},{a.Origin.Z:F1}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                break;
            case "P1UtopianSkySpreadStack" when Now.AddSeconds(1.5d) > fruUtopianAct:
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, fruUtopianStacks, fruUtopianSpreads, extraAiSpreadThreshold: 0f)) yield return z;
                break;
            case "P1CyclonicBreakAIBait":
            {
                var cycAssign = FruBanishRoleIndex(viewer);
                int[] cycSpots = [0, 4, 6, 2, 5, 3, 7, 1];
                var cycClock = cycAssign is >= 0 and < 8 ? cycSpots[cycAssign] : -1;
                if (cycClock >= 0 && (fruCyclonicStacks.Count > 0 || fruCyclonicSpreads.Count > 0) && FruBossP1() is { } bossP1)
                {
                    var dirRad = (180f - 45f * cycClock) * MathConstants.DegToRad;
                    var (csin, ccos) = MathF.SinCos(dirRad);
                    yield return new("fru/p1/cyclonic/bait", rule.Component, fruCyclonicAct,
                        new SbExInvertedRectSdfTemplate(bossP1.Actor.Position, csin, ccos, 15f, -5f, 1f), default, 0f);
                }
                break;
            }
            case "P1CyclonicBreakAIDodgeSpreadStack" when fruCyclonicCones.Count > 0 && fruCyclonicAct != DateTime.MaxValue:
            {
                var cycAssign = FruBanishRoleIndex(viewer);
                int[] cycSpots = [0, 4, 6, 2, 5, 3, 7, 1];
                var cycClock = cycAssign is >= 0 and < 8 ? cycSpots[cycAssign] : -1;
                if (cycClock >= 0 && (fruCyclonicStacks.Count > 0 || fruCyclonicSpreads.Count > 0))
                {
                    var arc = new UwUArcList(FruBossP1()?.Actor.Position ?? Center, 0f);
                    foreach (var a in fruCyclonicCones)
                        arc.ForbidArcByLength(UwUArcList.NormalizedAngle(a.Rotation), 11.5f * MathConstants.DegToRad);
                    var supp = FruIsSupport(viewer);
                    var dodgeCcw = fruCyclonicStacks.Count > 0 ? supp : false;
                    var assignedDir = (180f - 45f * cycClock) * MathConstants.DegToRad;
                    var (minA, maxA) = arc.NextAllowed(assignedDir, dodgeCcw);
                    (float minR, float maxR) = fruCyclonicStacks.Count > 0 ? (4f, 10f) : cycAssign is 0 or 1 or 4 or 5 ? (3f, 6f) : (7f, 15f);
                    yield return new("fru/p1/cyclonic/dodge", rule.Component, fruCyclonicAct,
                        new DtExDonutSectorSdfTemplate(arc.Center, minR, maxR, (minA + maxA) * 0.5f, (maxA - minA) * 0.5f, true), default, 0f);
                    if (fruCyclonicAct < Now.AddSeconds(0.5d))
                    {
                        if (fruCyclonicStacks.Count > 0)
                        {
                            var partner = SbExLivingParty(false).Where(x => FruIsSupport(x.Actor) != supp)
                                .MinBy(x => DistanceSquared(x.Actor.Actor.Position, viewer.Actor.Position)).Actor;
                            if (partner != null)
                                yield return new("fru/p1/cyclonic/stackpartner", rule.Component, fruCyclonicAct,
                                    new SbExInvertedCircleSdfTemplate(partner.Actor.Position, 6f), default, 0f);
                        }
                        else
                        {
                            foreach (var (_, p) in SbExLivingParty(false))
                                if (!ReferenceEquals(p, viewer))
                                    yield return new($"fru/p1/cyclonic/spread/{p.BirthOrder}", rule.Component, fruCyclonicAct,
                                        new SbExCircleSdfTemplate(p.Actor.Position, 6f), default, 0f);
                        }
                    }
                }
                break;
            }
            case "P1CyclonicBreakAIDodgeRest":
                foreach (var a in fruCyclonicCones)
                    yield return new($"fru/p1/cyclonic/{a.Origin.X:F1},{a.Rotation:F3}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                break;
            case "P1Blastburn" when fruBlastburnCaster is { } bC:
                var bR = bC.Cast?.Rotation ?? bC.Actor.Rotation;
                var (bsin, bcos) = MathF.SinCos(bR);
                yield return new("fru/p1/blastburn", rule.Component, bC.Cast != null ? SbUltCastFinish(bC) : default,
                    new SbExInvertedRectSdfTemplate(bC.Actor.Position, (float)bsin, (float)bcos, 40f, 40f, 2f + (fruBlastburnAoeDone ? 0f : 5f)), default, 0f);
                break;
            case "P1BoundOfFaithAIKnockback" when fruBoundSafeSide != default:
                var sideOff = fruBoundHorizDone ? 0f : 7f;
                yield return new("fru/p1/bof/kb", rule.Component, fruBoundOfFaithAct,
                    new FruHalfPlaneSdf(Center + sideOff * fruBoundSafeSide, fruBoundSafeSide.X, fruBoundSafeSide.Z), default, 0f);
                break;
            case "P1BoundOfFaithAIStack":
                if (fruBoundHaveFetters && fruBoundOfFaithStacks.Count > 0)
                {
                    var minStack = fruBoundOfFaithStacks.MinBy(s => DistanceSquared(s.Target.Actor.Position, viewer.Actor.Position));
                    foreach (var s in fruBoundOfFaithStacks)
                    {
                        var tgtPos = s.Target.Actor.Position;
                        GeometryTemplate zone = minStack != null && ReferenceEquals(s.Target, minStack.Target)
                            ? new SbExInvertedCircleSdfTemplate(tgtPos, 4f)
                            : new SbExCircleSdfTemplate(tgtPos, 6f);
                        yield return new($"fru/p1/bof/stack/{s.Target.BirthOrder}", rule.Component, fruBoundOfFaithAct, zone, default, 0f);
                    }
                }
                else
                {
                    yield return new("fru/p1/bof/stack/center", rule.Component, DateTime.MaxValue,
                        new SbExInvertedRectSdfTemplate(Center, 1f, 0f, 1f, 1f, 20f), default, 0f);
                }
                break;
            case "P1Explosion":
            {
                var expAssign = FruBanishRoleIndex(viewer);
                int[] expSpots = [0, 1, 2, 4, 5, 6, 7, 3];
                var role = expAssign is >= 0 and < 8 ? expSpots[expAssign] : -1;
                if (role >= 0 && fruExplosionTowerDir != default)
                {
                    if (role < 2)
                    {
                        yield return new("fru/p1/exp/tank/h", rule.Component, fruExplosionAct,
                            new FruHalfPlaneSdf(Center, -fruExplosionTowerDir.X, -fruExplosionTowerDir.Z), default, 0f);
                        var vDirZ = role == 0 ? -1f : 1f;
                        yield return new("fru/p1/exp/tank/v", rule.Component, fruExplosionAct,
                            new FruHalfPlaneSdf(Center + new Vector3(0f, 0f, 5f * vDirZ), 0f, vDirZ), default, 0f);
                    }
                    else if (slot is >= 0 and < 64 && fruExplosionTowers.FirstOrDefault(t => (t.Tower.ForbiddenMask & (1UL << slot)) == 0) is { Tower: var tw } && tw.Radius > 0f)
                    {
                        var needSoak = fruExplosionLineDone || (fruExplosionWideLine && !AlthykTank(viewer) && !FruIsMelee(viewer));
                        GeometryTemplate shape = needSoak
                            ? new SbExInvertedCircleSdfTemplate(tw.Position, tw.Radius)
                            : new SbExInvertedRectSdfTemplate(new(Center.X, 0f, tw.Position.Z), fruExplosionTowerDir.X, fruExplosionTowerDir.Z, 20f, 0f, 4f);
                        yield return new("fru/p1/exp/soak", rule.Component, tw.Activation, shape, default, 0f);
                    }
                }
                break;
            }
            case "P2IcicleImpact":
                for (var i = FruIcicleCasts; i < fruIcicleAoes.Count; ++i)
                    if (fruIcicleAoes[i].Risky)
                        yield return new($"fru/p2/icicle/{i}", rule.Component, fruIcicleAoes[i].Cast.Activation, fruIcicleAoes[i].Cast.Shape, fruIcicleAoes[i].Cast.Origin, 0f);
                break;
            case "P2FrigidNeedleCircle" or "P2FrigidNeedleCross" when fruFrigidNeedleRisky:
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    yield return new($"fru/p2/needle/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                break;
            case "P2SinboundHoly":
                var closestHealer = !EwExHealer(viewer) && fruSinboundStacks.Count > 0
                    ? fruSinboundStacks.MinBy(s => DistanceSquared(s.Target.Actor.Position, viewer.Actor.Position))?.Target : null;
                if (closestHealer != null && (DistanceSquared(closestHealer.Actor.Position, viewer.Actor.Position) > 100f
                    || DistanceSquared(closestHealer.Actor.Position, Center) < 196f))
                    closestHealer = null;
                var moveQuickly = fruSinboundDestDir == default && FruSinboundHolyCasts > 0;
                Vector3 prefDir;
                if (fruSinboundDestDir != default) prefDir = fruSinboundDestDir;
                else
                {
                    var off = Vector3.Normalize((viewer.Actor.Position - Center) with { Y = 0f });
                    prefDir = SbExOrthoR(off);
                }
                if (closestHealer != null)
                {
                    var mSlot = SbExSlot(closestHealer);
                    if (mSlot is >= 0 and < 64 && FruSinboundHolyCasts > 0)
                    {
                        var mv = closestHealer.Actor.Position - fruSinboundInitSpots[mSlot];
                        if (prefDir.X * mv.X + prefDir.Z * mv.Z < -2f) prefDir = -prefDir;
                    }
                    moveQuickly &= DistanceSquared(viewer.Actor.Position, closestHealer.Actor.Position) < 25f;
                    var moveDir = FruSinboundHolyCasts > 0 ? FruNormalizedMovement(closestHealer) : default;
                    yield return new("fru/p2/sinbound/healer", rule.Component, DateTime.MaxValue,
                        new FruInvertedCapsuleSdf(closestHealer.Actor.Position + 2f * moveDir, moveDir, 4f, 1.5f), default, 0f);
                }
                var hTime = Now.AddSeconds(50d);
                yield return new("fru/p2/sinbound/ring", rule.Component, hTime, new SbExCircleSdfTemplate(Center, 16f), default, 0f);
                var planeOff = moveQuickly ? 2f : -2f;
                yield return new("fru/p2/sinbound/plane", rule.Component, hTime,
                    new FruHalfPlaneSdf(Center + planeOff * prefDir, prefDir.X, prefDir.Z), default, 0f);
                break;
            case "P2SinboundHolyVoidzone" when fruSinboundVoidzoneAiHints:
                foreach (var z in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EBC4Fu && a.Actor.EventState != 7))
                    yield return new($"fru/p2/vz/{z.BirthOrder}", rule.Component, default, DawntrailUltimateCatalog.FruCircle6, z.Actor.Position, 0f);
                break;
            case "P2TwinStillnessSilence" when fruTwinAiHintsEnabled && fruTwinOracle != null && slot is >= 0 and < 64:
                if ((fruTwinThinIce & (1UL << slot)) == 0)
                {
                    var zones = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EBC4Fu && a.Actor.EventState != 7).ToArray();
                    // Forbidden along border unless clear of voidzones at R17; use ArcList equivalent via UWUDisjointSegmentList on R17
                    yield return new("fru/p2/twin/ring", rule.Component, Now.AddSeconds(50d), new SbExCircleSdfTemplate(Center, 16f), default, 0f);
                }
                break;
            case "P2HallowedRay" when fruHallowedRaySource != null && slot is >= 0 and < 64:
                if (fruHallowedRayRoles[slot] == 2 || fruHallowedRayAct > Now.AddSeconds(2.5d))
                {
                    Vector3 avg = default;
                    foreach (var (_, p) in SbExLivingParty(false))
                        avg += Vector3.Normalize((p.Actor.Position - fruHallowedRaySource.Actor.Position) with { Y = 0f });
                    var aDir = MathF.Atan2(avg.X, avg.Z);
                    var (asin, acos) = MathF.SinCos(aDir);
                    yield return new("fru/p2/hallowedray/pre", rule.Component, fruHallowedRayAct,
                        new SbExInvertedRectSdfTemplate(fruHallowedRaySource.Actor.Position, (float)asin, (float)acos, 20f, -6f, 2f), default, 0f);
                }
                else
                {
                    foreach (var z in EwExWildChargeNavigation(viewer, rule, fruHallowedRaySource, fruHallowedRayRoles, 3f, 65f, fruHallowedRayAct)) yield return z;
                }
                break;
            case "P2MirrorMirrorReflectedScytheKickBlue":
                if (fruMirrorBlueAoe != null)
                    yield return new("fru/p2/mirrorblue/aoe", rule.Component, fruMirrorBlueAoe.Activation, fruMirrorBlueAoe.Shape, fruMirrorBlueAoe.Origin, 0f);
                if (fruMirrorBlueAoe == null && FruBossP2() is { } bossP2 && bossP2.Actor.TargetId == viewer.Actor.Id)
                    yield return new("fru/p2/mirrorblue/tank", rule.Component, DateTime.MaxValue,
                        new SbExInvertedCircleSdfTemplate(Center - 16f * fruMirrorBlueDir, 1f), default, 0f);
                break;
            case "P2MirrorMirrorHouseOfLight" when fruMirrorHouseBlueRad is { } mmBlueRad:
            {
                var srcs = FruMirrorHouseOfLightCasts == 0 ? fruMirrorFirstSources : fruMirrorSecondSources;
                var mmAssign = FruBanishRoleIndex(viewer);
                int[] mm1Spots = [0, 1, 4, 5, 2, 3, 6, 7];
                int[] mm2Spots = [1, 0, 6, 7, 2, 3, 4, 5];
                var grp = mmAssign is >= 0 and < 8 ? (FruMirrorHouseOfLightCasts == 0 ? mm1Spots : mm2Spots)[mmAssign] : -1;
                if (srcs.Count >= 2 && grp >= 0)
                {
                    var origin = srcs[grp < 4 ? 0 : 1];
                    float dirDeg;
                    if (FruMirrorHouseOfLightCasts == 0)
                    {
                        var offDeg = (grp & 3) switch { 0 => -135f, 1 => 135f, 2 => -95f, 3 => 95f, _ => 0f };
                        dirDeg = mmBlueRad / MathConstants.DegToRad + offDeg;
                    }
                    else
                    {
                        var pos = origin.Actor.Actor.Position - Center;
                        var baseDeg = MathF.Atan2(pos.X, pos.Z) / MathConstants.DegToRad;
                        var offDeg = grp switch
                        {
                            0 => fruMirrorRedRangedLeftOfMelee ? -95f : 95f,
                            1 => fruMirrorRedRangedLeftOfMelee ? 95f : -95f,
                            2 => 180f,
                            3 => fruMirrorRedRangedLeftOfMelee ? -135f : 135f,
                            4 => -95f,
                            5 => 95f,
                            6 => fruMirrorRedRangedLeftOfMelee ? 180f : -135f,
                            7 => fruMirrorRedRangedLeftOfMelee ? 135f : 180f,
                            _ => 0f,
                        };
                        dirDeg = baseDeg + offDeg;
                    }
                    yield return new("fru/p2/mm/hol", rule.Component, origin.Activation,
                        new DtExInvertedConeSdfTemplate(origin.Actor.Actor.Position, 4f, dirDeg * MathConstants.DegToRad, 15f * MathConstants.DegToRad), default, 0f);
                }
                break;
            }
            case "P2MirrorMirrorBanish":
            {
                var aroundRanged = slot is >= 0 and < 64 && (fruMmBanishAroundRanged & (1UL << slot)) != 0;
                var leftSide = slot is >= 0 and < 64 && (fruMmBanishLeftSide & (1UL << slot)) != 0;
                var closerToCenter = slot is >= 0 and < 64 && (fruMmBanishCloserToCenter & (1UL << slot)) != 0;
                float? mmAngle = fruBanishStacks.Count > 0 && fruBanishStacks[0].Activation > Now.AddSeconds(2.5d) ? 90f * MathConstants.DegToRad
                    : fruBanishSpreads.Count > 0 && fruBanishSpreads[0].Activation > Now.AddSeconds(2.5d) ? (closerToCenter ? 135f : 45f) * MathConstants.DegToRad
                    : null;
                if (mmAngle is { } ang)
                {
                    var anchor = aroundRanged ? fruMmBanishAnchorRanged : fruMmBanishAnchorMelee;
                    var offset = MathF.Atan2(anchor.X - Center.X, anchor.Z - Center.Z) + (leftSide ? ang : -ang);
                    var prepos = anchor + 6f * new Vector3(MathF.Sin(offset), 0f, MathF.Cos(offset));
                    yield return new("fru/p2/mm/banish/prepos", rule.Component, DateTime.MaxValue, new SbExInvertedCircleSdfTemplate(prepos, 1f), default, 0f);
                }
                else
                {
                    foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, fruBanishStacks, fruBanishSpreads)) yield return z;
                }
                break;
            }
            case "P2LightRampantBanish":
            {
                var assign = FruBanishRoleIndex(viewer);
                int[] banishSpots = [0, 4, 6, 2, 5, 3, 7, 1];
                var clockspot = assign is >= 0 and < 8 ? banishSpots[assign] : -1;
                var assignedDirRad = (180f - 45f * clockspot) * MathConstants.DegToRad;
                if (fruBh2Towers.Count > 0 && slot is >= 0 and < 64)
                {
                    var t = fruBh2Towers[0];
                    if ((t.ForbiddenMask & (1UL << slot)) != 0)
                    {
                        yield return new("fru/p2/lr/bh2/forb1", rule.Component, t.Activation, DawntrailUltimateCatalog.FruCircle4, t.Position, 0f);
                        yield return new("fru/p2/lr/bh2/forb2", rule.Component, Now.AddSeconds(30d), DawntrailUltimateCatalog.FruCircle6, t.Position, 0f);
                    }
                    else
                    {
                        yield return new("fru/p2/lr/bh2/soak1", rule.Component, t.Activation, new SbExInvertedCircleSdfTemplate(t.Position, 4f), default, 0f);
                        yield return new("fru/p2/lr/bh2/soak2", rule.Component, DateTime.MaxValue, new SbExInvertedCircleSdfTemplate(t.Position, 2f), default, 0f);
                        if (clockspot >= 0)
                            yield return new("fru/p2/lr/bh2/dir", rule.Component, DateTime.MaxValue,
                                new DtExInvertedConeSdfTemplate(t.Position, 50f, assignedDirRad, 30f * MathConstants.DegToRad), default, 0f);
                    }
                }
                else if (clockspot >= 0 && fruBanishStacks.Count > 0 && fruBanishStacks[0].Activation > Now.AddSeconds(1d))
                {
                    if (FruIsSupport(viewer)) assignedDirRad += 45f * MathConstants.DegToRad;
                    var prepos = Center + 10f * new Vector3(MathF.Sin(assignedDirRad), 0f, MathF.Cos(assignedDirRad));
                    yield return new("fru/p2/lr/banish/stackpre", rule.Component, DateTime.MaxValue, new SbExInvertedCircleSdfTemplate(prepos, 1f), default, 0f);
                }
                else if (clockspot >= 0 && fruBanishSpreads.Count > 0 && fruBanishSpreads[0].Activation > Now.AddSeconds(1d))
                {
                    var prepos = Center + 13f * new Vector3(MathF.Sin(assignedDirRad), 0f, MathF.Cos(assignedDirRad));
                    yield return new("fru/p2/lr/banish/spreadpre", rule.Component, DateTime.MaxValue, new SbExInvertedCircleSdfTemplate(prepos, 1f), default, 0f);
                }
                else
                {
                    foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, fruBanishStacks, fruBanishSpreads)) yield return z;
                }
                break;
            }
            case "P2LightRampantAIStackPrepos":
                var northCamp = viewer.Actor.Position.Z < Center.Z;
                var destPre = Center + new Vector3(0f, 0f, northCamp ? -18f : 18f);
                yield return new("fru/p2/lr/prepos", rule.Component, DateTime.MaxValue, new SbExInvertedCircleSdfTemplate(destPre, 1f), default, 0f);
                break;
            case "P2LightRampantAIStackResolve":
                var nc = viewer.Actor.Position.Z < Center.Z;
                var orbs = Casts.Where(c => c.Rule.Component == "P2HolyLightBurst").ToArray();
                var cDanger = orbs.Any(o => nc ? o.Origin.Z - Center.Z < -15f : o.Origin.Z - Center.Z > 15f);
                var destDeg = ((nc ? 180f : 0f) - (cDanger ? 40f : 20f)) * (MathF.PI / 180f);
                var destRes = Center + new Vector3(18f * MathF.Sin(destDeg), 0f, 18f * MathF.Cos(destDeg));
                var stackOnMe = fruPowerfulLightStacks.Any(s => ReferenceEquals(s.Target, viewer));
                if (stackOnMe)
                {
                    var toDest = destRes - viewer.Actor.Position;
                    var needWait = SbExLivingParty(false).Any(x =>
                    {
                        if (ReferenceEquals(x.Actor, viewer) || (x.Actor.Actor.Position.Z < Center.Z) != nc) return false;
                        var toPartner = x.Actor.Actor.Position - viewer.Actor.Position;
                        return toPartner.X * toPartner.X + toPartner.Z * toPartner.Z > 9f && (toDest.X * toPartner.X + toDest.Z * toPartner.Z) < 0f;
                    });
                    if (!needWait)
                        yield return new("fru/p2/lr/stack/me", rule.Component, DateTime.MaxValue, new SbExInvertedCircleSdfTemplate(destRes, 1f), default, 0f);
                }
                else if (fruPowerfulLightStacks.FirstOrDefault(s => (s.Target.Actor.Position.Z < Center.Z) == nc) is { Target: not null } stTgt)
                {
                    var dirToDest = destRes - stTgt.Target.Actor.Position;
                    var lenSq = dirToDest.X * dirToDest.X + dirToDest.Z * dirToDest.Z;
                    var d = lenSq <= 4f ? destRes : stTgt.Target.Actor.Position + (2f / MathF.Sqrt(lenSq)) * dirToDest;
                    yield return new("fru/p2/lr/stack/follow", rule.Component, DateTime.MaxValue, new SbExInvertedCircleSdfTemplate(d, 1f), default, 0f);
                }
                break;
            case "P2LightRampantAIOrbs":
                var orbCasts = Casts.Where(c => c.Rule.Component == "P2HolyLightBurst").OrderBy(c => c.Activation).Take(3).ToArray();
                if (orbCasts.Length > 0)
                {
                    foreach (var o in orbCasts)
                        yield return new($"fru/p2/lr/orb/{o.Generation}", rule.Component, o.Activation, new SbExCircleSdfTemplate(o.Origin, 12f), default, 0f);
                    if (FruHolyLightCasts == 0)
                    {
                        yield return new("fru/p2/lr/orbs/ring", rule.Component, default, new SbExCircleSdfTemplate(Center, 16f), default, 0f);
                        var shapes = orbCasts.Select(o => (ISbExDistanceTemplate)new SbExCircleSdfTemplate(o.Origin, 13.5f)).ToArray();
                        yield return new("fru/p2/lr/orbs/close", rule.Component, DateTime.MaxValue, new FruInvertedUnionSdf(shapes), default, 0f);
                    }
                    else if (orbCasts.Any(o => DistanceSquared(viewer.Actor.Position, o.Origin) <= 121f))
                    {
                        yield return new("fru/p2/lr/orbs/ring2", rule.Component, default, new SbExCircleSdfTemplate(Center, 16f), default, 0f);
                    }
                    else
                    {
                        yield return new("fru/p2/lr/orbs/in1", rule.Component, Now.AddSeconds(30d), new SbExInvertedCircleSdfTemplate(Center, 16f), default, 0f);
                        yield return new("fru/p2/lr/orbs/in2", rule.Component, Now.AddSeconds(40d), new SbExInvertedCircleSdfTemplate(Center, 13f), default, 0f);
                        yield return new("fru/p2/lr/orbs/in3", rule.Component, Now.AddSeconds(50d), new SbExInvertedCircleSdfTemplate(Center, 10f), default, 0f);
                        yield return new("fru/p2/lr/orbs/in4", rule.Component, DateTime.MaxValue, new SbExInvertedCircleSdfTemplate(Center, 7f), default, 0f);
                    }
                }
                break;
            case "P2HouseOfLightBoss":
                foreach (var z in EwExBaitNavigation(viewer, rule, fruHouseBossBaits, false)) yield return z;
                break;
            case "P2Intermission":
                foreach (var c in FruIntermissionCrystalsOfLight())
                    yield return new($"fru/p2/inter/light/{c.BirthOrder}", rule.Component, Now.AddSeconds(30d), DawntrailUltimateCatalog.FruCircle4, c.Actor.Position, 0f);
                var interAssign = FruBanishRoleIndex(viewer);
                int[] interSpots = [0, 2, 5, 3, 4, 6, 7, 1];
                var clockSpot = interAssign is >= 0 and < 8 ? interSpots[interAssign] : -1;
                if (clockSpot >= 0 && (clockSpot & 1) == 0)
                {
                    var assignedDirRad = (180f - 45f * clockSpot) * MathConstants.DegToRad;
                    var assignedPos = Center + 15f * new Vector3(MathF.Sin(assignedDirRad), 0f, MathF.Cos(assignedDirRad));
                    if (FruIntermissionCrystalsOfLight().Any(c => DistanceSquared(c.Actor.Position, assignedPos) <= 4f))
                    {
                        yield return new("fru/p2/inter/card/spot", rule.Component, Now.AddSeconds(60d), new SbExInvertedCircleSdfTemplate(assignedPos, 5f), default, 0f);
                        yield return new("fru/p2/inter/card/edge", rule.Component, DateTime.MaxValue, new SbExCircleSdfTemplate(Center, 17f), default, 0f);
                    }
                    else
                    {
                        yield return new("fru/p2/inter/card/veil", rule.Component, DateTime.MaxValue,
                            new DtExInvertedConeSdfTemplate(Center, 7f, assignedDirRad, 10f * MathConstants.DegToRad), default, 0f);
                    }
                }
                break;
            case "P2HiemalStorm":
                var deadline = fruHiemalSlowDodges ? Now.AddSeconds(1.5d) : DateTime.MaxValue;
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    yield return new($"fru/p2/hiemal/{c.Generation}", rule.Component, c.Activation,
                        new SbExCircleSdfTemplate(c.Origin, c.Activation > deadline ? 4f : 7f), default, 0f);
                break;
            case "P2HiemalRay":
                foreach (var z in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EA1CBu && a.Actor.EventState != 7))
                    yield return new($"fru/p2/hiemalray/{z.BirthOrder}", rule.Component, default, DawntrailUltimateCatalog.FruCircle4, z.Actor.Position, 0f);
                foreach (var (pos, spawnAt) in fruHiemalRayPredicted)
                    yield return new($"fru/p2/hiemalray/pred/{pos.X:F1},{pos.Z:F1}", rule.Component, spawnAt, DawntrailUltimateCatalog.FruCircle4, pos, 0f);
                break;
        }
    }

    private int FruBanishRoleIndex(BozjaActor viewer)
    {
        var tankIdx = 0;
        var healerIdx = 2;
        var ddIdx = 4;
        foreach (var (_, p) in SbExLivingParty(false))
        {
            var r = AlthykTank(p) ? tankIdx++ : EwExHealer(p) ? healerIdx++ : ddIdx++;
            if (ReferenceEquals(p, viewer)) return r < 8 ? r : -1;
        }
        return SbExSlot(viewer);
    }

    private IEnumerable<BozjaDamage> FruP12Damage(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P1UtopianSkySpreadStack" when Now.AddSeconds(1.5d) > fruUtopianAct:
                foreach (var d in EwExUniformStackSpreadDamage(fruUtopianStacks, fruUtopianSpreads)) yield return d;
                break;
            case "P2HallowedRay" when fruHallowedRaySource != null:
                foreach (var d in EwExWildChargeDamage(fruHallowedRaySource, fruHallowedRayRoles, 3f, 65f, fruHallowedRayAct)) yield return d;
                break;
            case "P2MirrorMirrorBanish":
                if (!((fruBanishStacks.Count > 0 && fruBanishStacks[0].Activation > Now.AddSeconds(2.5d))
                    || (fruBanishSpreads.Count > 0 && fruBanishSpreads[0].Activation > Now.AddSeconds(2.5d))))
                    foreach (var d in EwExUniformStackSpreadDamage(fruBanishStacks, fruBanishSpreads)) yield return d;
                break;
            case "P2LightRampantBanish":
                if (fruBh2Towers.Count == 0
                    && !((fruBanishStacks.Count > 0 && fruBanishStacks[0].Activation > Now.AddSeconds(1d))
                        || (fruBanishSpreads.Count > 0 && fruBanishSpreads[0].Activation > Now.AddSeconds(1d))))
                    foreach (var d in EwExUniformStackSpreadDamage(fruBanishStacks, fruBanishSpreads)) yield return d;
                break;
            case "P2LuminousHammer":
                foreach (var d in EwExBaitDamage(fruLuminousBaits, true, "Raidwide")) yield return d;
                break;
        }
    }
}
