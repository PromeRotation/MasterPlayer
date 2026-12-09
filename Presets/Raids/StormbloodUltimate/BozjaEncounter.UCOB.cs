using System.Numerics;
using System.Text;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private BozjaActor? ucobNael;
    private BozjaActor? ucobBahamut;

    internal BozjaActor? UcobTwintania() => Primary is { Destroyed: false } p ? p : null;
    internal BozjaActor? UcobNael() => ucobNael;
    internal BozjaActor? UcobBahamut() => ucobBahamut;

    internal int UcobPlummetCasts { get; private set; }
    private BozjaActor? ucobDeathSentenceCaster;
    private ulong ucobDeathSentenceTarget;
    private BozjaActor? ucobRavensbeakCaster;
    private ulong ucobRavensbeakTarget;
    private readonly List<EwExStackEntry> ucobP1FireballStacks = [];
    internal int UcobP1FireballStacksCount => ucobP1FireballStacks.Count;

    private sealed class UcobTwisterState
    {
        internal DateTime PredictStart = DateTime.MaxValue;
        internal DateTime PredictedActivation;
        internal readonly List<Vector3> PredictedPositions = [];
    }

    private readonly UcobTwisterState ucobP1Twister = new();
    private readonly UcobTwisterState ucobP3Twister = new();
    private readonly UcobTwisterState ucobP4Twister = new();

    private UcobTwisterState? UcobTwisterFor(string name) => name switch
    {
        "P1Twister" => ucobP1Twister,
        "P3Twister" => ucobP3Twister,
        "Twister" => ucobP4Twister,
        _ => null,
    };

    internal bool UcobTwisterActive(string component)
        => Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x1E8910u && a.Actor.EventState != 7);

    private sealed class UcobVoidzoneState
    {
        internal int NumCasts;
        internal readonly List<(BozjaActor Caster, DateTime Time)> PredictedByCast = [];
        internal readonly List<(Vector3 Pos, DateTime Time)> PredictedByEvent = [];
    }

    private readonly UcobVoidzoneState ucobP1LiquidHell = new();
    private readonly UcobVoidzoneState ucobP4LiquidHell = new();
    private readonly UcobVoidzoneState ucobP2Hypernova = new();

    private UcobVoidzoneState? UcobLiquidHellFor(string name) => name switch
    {
        "P1LiquidHell" => ucobP1LiquidHell,
        "LiquidHell" => ucobP4LiquidHell,
        _ => null,
    };

    internal int UcobLiquidHellCasts(string component) => UcobLiquidHellFor(component)?.NumCasts ?? 0;
    internal void ResetUcobLiquidHell(string component)
    {
        if (UcobLiquidHellFor(component) is { } st) st.NumCasts = 0;
    }

    private bool ucobHatchActive = true;
    private int ucobHatchNumNeurolinkSpawns;
    private ulong ucobHatchTargetsMask;
    internal int UcobHatchNumTargetsAssigned { get; private set; }
    internal int UcobHatchCasts { get; private set; }
    internal void SetUcobHatchActive(bool active) => ucobHatchActive = active;
    internal void ResetUcobHatch()
    {
        ucobHatchTargetsMask = 0;
        UcobHatchNumTargetsAssigned = 0;
        UcobHatchCasts = 0;
    }

    internal int UcobClawCasts { get; private set; }
    internal int UcobHeavensfallCasts { get; private set; }
    private BozjaCast? ucobHeavensfallPillar;
    internal int UcobThermionicCastersCount => Casts.Count(c => c.Rule.Component == "P2ThermionicBurst");
    internal int UcobThermionicCasts { get; private set; }
    private readonly List<EwExSpreadEntry> ucobMeteorSpreads = [];
    internal int UcobMeteorStreamCasts { get; private set; }
    private BozjaActor? ucobHeavensfallDalamudTarget;
    private bool ucobHeavensfallDalamudShown;
    internal int UcobHeavensfallDalamudCasts { get; private set; }
    internal void ShowUcobDalamudDive()
    {
        ucobHeavensfallDalamudShown = ucobHeavensfallDalamudTarget != null;
    }

    private BozjaActor? ucobQuoteSource;
    private readonly List<uint> ucobQuotePending = [];
    private DateTime ucobQuoteNextAct;
    internal int UcobQuotePendingCount => ucobQuotePending.Count;
    private readonly List<EwExStackEntry> ucobQuoteBeamStacks = [];
    private readonly List<EwExSpreadEntry> ucobQuoteRavenSpreads = [];
    private readonly List<EwExSpreadEntry> ucobQuoteMeteorSpreads = [];
    private BozjaActor? ucobQuoteDalamudTarget;

    private BozjaActor? ucobFavorFireballTarget;
    private ulong ucobFavorFireballForbidden;
    private DateTime ucobFavorFireballAct;
    private readonly List<EwExStackEntry> ucobFavorFireballStacks = [];
    internal bool UcobFavorFireballActive => ucobFavorFireballStacks.Count > 0;
    internal BozjaActor? UcobFavorFireballTarget => ucobFavorFireballTarget;
    internal void ShowUcobFavorFireball()
    {
        if (ucobFavorFireballTarget != null)
            ucobFavorFireballStacks.Add(new(ucobFavorFireballTarget, 4f, ucobFavorFireballAct, 1, int.MaxValue, ucobFavorFireballForbidden));
    }

    private ulong ucobChainPendingMask;
    private DateTime ucobChainExpectedStatuses;
    private readonly List<EwExSpreadEntry> ucobChainSpreads = [];
    internal bool UcobChainLightningActive => ucobChainSpreads.Count > 0;
    internal bool UcobChainLightningActiveOrSkipped
    {
        get
        {
            if (UcobChainLightningActive) return true;
            if (ucobChainPendingMask == 0 || Now < ucobChainExpectedStatuses) return false;
            for (var s = 0; s < 64; ++s)
            {
                if ((ucobChainPendingMask & (1UL << s)) == 0) continue;
                var m = Party.FirstOrDefault(p => p.Slot == s);
                if (m != null && Actors.GetValueOrDefault(m.EntityId) is { Destroyed: false, Actor.Dead: false })
                    return false;
            }
            return true;
        }
    }

    private sealed class UcobDoomEntry(BozjaActor player, DateTime expiration)
    {
        internal readonly BozjaActor Player = player;
        internal readonly DateTime Expiration = expiration;
        internal bool Cleansed;
    }

    private sealed class UcobCleanseEntry(Vector3 predicted)
    {
        internal readonly Vector3 Predicted = predicted;
        internal BozjaActor? Voidzone;
    }

    private readonly List<UcobDoomEntry> ucobDooms = [];
    private readonly List<UcobCleanseEntry> ucobCleanses = [];
    internal int UcobDeathstormCasts { get; private set; }
    internal int UcobSalvationCastersCount => Casts.Count(c => c.Rule.Component == "P2BahamutsFavorWingsOfSalvation");
    internal int UcobSalvationCasts { get; private set; }

    private readonly int[] ucobCauterizeBaitOrder = new int[8];
    private readonly List<BozjaCast> ucobCauterizeCasters = [];
    private readonly List<(BozjaActor Actor, int Pos)> ucobCauterizeDragons = [];
    internal int UcobCauterizeNumBaitsAssigned { get; private set; }
    internal int UcobCauterizeCasts { get; private set; }
    internal int UcobCauterizeCastersAndCasts => ucobCauterizeCasters.Count + UcobCauterizeCasts;
    private int UcobCauterizeNextBaitOrder => UcobCauterizeCastersAndCasts switch
    {
        0 => 1,
        1 or 2 => 2,
        3 => 3,
        _ => 4,
    };
    internal int UcobHypernovaCasts { get; private set; }

    private DateTime ucobSeventhUmbralAct;
    internal int UcobSeventhUmbralEraCasts { get; private set; }
    internal int UcobCalamitousFlameCasts { get; private set; }
    internal int UcobCalamitousBlazeCasts { get; private set; }
    internal int UcobFlareBreathCasts { get; private set; }

    private BozjaActor? ucobQuickmarchRelNorth;
    internal bool UcobQuickmarchActive => ucobQuickmarchRelNorth != null;
    internal int UcobSimpleAoeCastersCount(string name) => Casts.Count(c => c.Rule.Component == name);
    internal int UcobMegaflareDiveCasts { get; private set; }
    internal int UcobMegaflarePuddleCasts { get; private set; }

    private ulong ucobMegaSpreadStackMask;
    private readonly List<EwExSpreadEntry> ucobMegaSpreads = [];
    private readonly List<EwExStackEntry> ucobMegaSpreadStacks = [];
    internal int UcobMegaflareSpreadStackSpreadsCount => ucobMegaSpreads.Count;
    internal int UcobMegaflareSpreadStackStacksCount => ucobMegaSpreadStacks.Count;

    private readonly List<BozjaActor> ucobEarthShakerCurrent = [];
    private readonly List<BozjaActor> ucobEarthShakerFuture = [];
    private ulong ucobEarthShakerTargets;
    private readonly List<BozjaCast> ucobEarthShakerPredicted = [];
    internal int UcobEarthShakerBaitsCount => ucobEarthShakerCurrent.Count;
    internal int UcobEarthShakerCasts { get; private set; }

    private readonly List<(BozjaActor Player, BozjaActor Enemy)> ucobTempestTethers = [];
    private ulong ucobTempestTetheredPlayers;
    private ulong ucobTempestInAnyAoe;
    private DateTime ucobTempestAct;
    internal bool UcobTempestWingActive => ucobTempestTetheredPlayers != 0;
    internal int UcobTempestWingCasts { get; private set; }

    private BozjaActor? ucobBlackfireNael;
    internal bool UcobBlackfireActive => ucobBlackfireNael != null;
    private readonly List<EwExStackEntry> ucobP3ThermionicStacks = [];
    internal bool UcobP3ThermionicActive => ucobP3ThermionicStacks.Count > 0;
    private readonly List<DtSavTower> ucobMegaflareTowers = [];
    internal int UcobMegaflareTowersCount => ucobMegaflareTowers.Count;
    internal int UcobMegaflareTowerCasts { get; private set; }
    private readonly List<EwExStackEntry> ucobMegaflareSingleStacks = [];
    private ulong ucobMegaflareSingleAllowed;
    internal bool UcobMegaflareStackActive => ucobMegaflareSingleStacks.Count > 0;

    private bool ucobProfusionActive;
    internal int UcobProfusionCasts { get; private set; }
    internal void SetUcobProfusionActive(bool active) => ucobProfusionActive = active;

    private BozjaActor? ucobHeavensfallNael;
    internal bool UcobHeavensfallTrioActive => ucobHeavensfallNael != null;
    private readonly List<DtSavTower> ucobHeavensfallTowers = [];
    internal int UcobHeavensfallTowersCount => ucobHeavensfallTowers.Count;
    internal int UcobHeavensfallTowerCasts { get; private set; }
    private readonly List<EwExStackEntry> ucobHeavensfallFireballStacks = [];
    internal bool UcobHeavensfallFireballActive => ucobHeavensfallFireballStacks.Count > 0;
    internal int UcobHeavensfallFireballFinishedStacks { get; private set; }

    private readonly List<BozjaActor> ucobGrandOctetCasters = [];
    private BozjaActor? ucobGrandOctetNael;
    private BozjaActor? ucobGrandOctetTwin;
    private BozjaActor? ucobGrandOctetBaha;
    private readonly List<BozjaCast> ucobGrandOctetAoes = [];
    private int ucobGrandOctetDiveOrder;
    private Vector3 ucobGrandOctetSafeSpot;
    private readonly int[] ucobGrandOctetBaitOrder = new int[8];
    internal int UcobGrandOctetCastersCount => ucobGrandOctetCasters.Count;
    internal int UcobGrandOctetBaitsAssigned { get; private set; } = 1;
    internal int UcobGrandOctetCasts { get; private set; }
    internal int UcobGrandOctetAoesCount => ucobGrandOctetAoes.Count;
    private int UcobGrandOctetNextBaitOrder => (ucobGrandOctetAoes.Count + UcobGrandOctetCasts) + 1;

    internal bool UcobTeraflareDownForTheCount { get; private set; }
    internal int UcobTeraflareCasts { get; private set; }
    internal int UcobFlamesOfRebirthCasts { get; private set; }
    private readonly List<EwExStackEntry> ucobMornAfahStacks = [];
    private readonly DtSavSharedTbState ucobAhkMornState = new();
    internal int UcobAhkMornCasts => ucobAhkMornState.NumCasts;

    private readonly List<BozjaExaflare> ucobExaflares = [];
    private readonly List<BozjaAoe> ucobExaflareCache = [];
    private int ucobExaflareVersion, ucobExaflareLastVersion, ucobExaflareLastCount;
    internal int UcobExaflareCasts { get; private set; }
    internal void ResetUcobExaflare() => UcobExaflareCasts = 0;

    private readonly List<EwExSpreadEntry> ucobP5EnrageSpreads = [];

    private void ClearUcobState()
    {
        ucobNael = null;
        ucobBahamut = null;
        UcobPlummetCasts = 0;
        ucobDeathSentenceCaster = null; ucobDeathSentenceTarget = 0;
        ucobRavensbeakCaster = null; ucobRavensbeakTarget = 0;
        ucobP1FireballStacks.Clear();
        ucobP1Twister.PredictStart = DateTime.MaxValue; ucobP1Twister.PredictedActivation = default; ucobP1Twister.PredictedPositions.Clear();
        ucobP3Twister.PredictStart = DateTime.MaxValue; ucobP3Twister.PredictedActivation = default; ucobP3Twister.PredictedPositions.Clear();
        ucobP4Twister.PredictStart = DateTime.MaxValue; ucobP4Twister.PredictedActivation = default; ucobP4Twister.PredictedPositions.Clear();
        ucobP1LiquidHell.NumCasts = 0; ucobP1LiquidHell.PredictedByCast.Clear(); ucobP1LiquidHell.PredictedByEvent.Clear();
        ucobP4LiquidHell.NumCasts = 0; ucobP4LiquidHell.PredictedByCast.Clear(); ucobP4LiquidHell.PredictedByEvent.Clear();
        ucobP2Hypernova.NumCasts = 0; ucobP2Hypernova.PredictedByCast.Clear(); ucobP2Hypernova.PredictedByEvent.Clear();
        ucobHatchActive = true;
        ucobHatchNumNeurolinkSpawns = 0;
        ResetUcobHatch();
        UcobClawCasts = 0;
        UcobHeavensfallCasts = 0; ucobHeavensfallPillar = null;
        UcobThermionicCasts = 0;
        ucobMeteorSpreads.Clear(); UcobMeteorStreamCasts = 0;
        ucobHeavensfallDalamudTarget = null; ucobHeavensfallDalamudShown = false; UcobHeavensfallDalamudCasts = 0;
        ucobQuoteSource = null; ucobQuotePending.Clear(); ucobQuoteNextAct = default;
        ucobQuoteBeamStacks.Clear(); ucobQuoteRavenSpreads.Clear(); ucobQuoteMeteorSpreads.Clear(); ucobQuoteDalamudTarget = null;
        ucobFavorFireballTarget = null; ucobFavorFireballForbidden = 0; ucobFavorFireballAct = default; ucobFavorFireballStacks.Clear();
        ucobChainPendingMask = 0; ucobChainExpectedStatuses = default; ucobChainSpreads.Clear();
        ucobDooms.Clear(); ucobCleanses.Clear(); UcobDeathstormCasts = 0; UcobSalvationCasts = 0;
        Array.Clear(ucobCauterizeBaitOrder); ucobCauterizeCasters.Clear(); ucobCauterizeDragons.Clear(); UcobCauterizeNumBaitsAssigned = 0; UcobCauterizeCasts = 0;
        UcobHypernovaCasts = 0;
        ucobSeventhUmbralAct = default; UcobSeventhUmbralEraCasts = 0; UcobCalamitousFlameCasts = 0; UcobCalamitousBlazeCasts = 0; UcobFlareBreathCasts = 0;
        ucobQuickmarchRelNorth = null; UcobMegaflareDiveCasts = 0; UcobMegaflarePuddleCasts = 0;
        ucobMegaSpreadStackMask = 0; ucobMegaSpreads.Clear(); ucobMegaSpreadStacks.Clear();
        ucobEarthShakerCurrent.Clear(); ucobEarthShakerFuture.Clear(); ucobEarthShakerTargets = 0; ucobEarthShakerPredicted.Clear(); UcobEarthShakerCasts = 0;
        ucobTempestTethers.Clear(); ucobTempestTetheredPlayers = 0; ucobTempestInAnyAoe = 0; ucobTempestAct = default; UcobTempestWingCasts = 0;
        ucobBlackfireNael = null; ucobP3ThermionicStacks.Clear();
        ucobMegaflareTowers.Clear(); UcobMegaflareTowerCasts = 0; ucobMegaflareSingleStacks.Clear(); ucobMegaflareSingleAllowed = 0;
        ucobProfusionActive = false; UcobProfusionCasts = 0;
        ucobHeavensfallNael = null; ucobHeavensfallTowers.Clear(); UcobHeavensfallTowerCasts = 0;
        ucobHeavensfallFireballStacks.Clear(); UcobHeavensfallFireballFinishedStacks = 0;
        ucobGrandOctetCasters.Clear(); ucobGrandOctetNael = null; ucobGrandOctetTwin = null; ucobGrandOctetBaha = null;
        ucobGrandOctetAoes.Clear(); ucobGrandOctetDiveOrder = 0; ucobGrandOctetSafeSpot = default;
        Array.Clear(ucobGrandOctetBaitOrder); UcobGrandOctetBaitsAssigned = 1; UcobGrandOctetCasts = 0;
        UcobTeraflareDownForTheCount = false; UcobTeraflareCasts = 0; UcobFlamesOfRebirthCasts = 0;
        ucobMornAfahStacks.Clear(); ucobAhkMornState.Clear();
        ucobExaflares.Clear(); ucobExaflareCache.Clear(); ucobExaflareVersion = ucobExaflareLastVersion = ucobExaflareLastCount = 0; UcobExaflareCasts = 0;
        ucobP5EnrageSpreads.Clear();
    }

    private void ActivateUcobRule(BozjaRule rule, string name)
    {
        switch (name)
        {
            case "Hatch":
                ucobHatchActive = true;
                ucobHatchNumNeurolinkSpawns = 0;
                ResetUcobHatch();
                break;
            case "P2MeteorStream":
                foreach (var (_, p) in SbExLivingParty(false))
                    ucobMeteorSpreads.Add(new(p, 4f, Now.AddSeconds(5.6d)));
                break;
            case "P2HeavensfallDalamudDive":
                ucobHeavensfallDalamudTarget = Actors.GetValueOrDefault(Primary?.Actor.TargetId ?? 0);
                ucobHeavensfallDalamudShown = false;
                break;
            case "P3Twister":
                ucobP3Twister.PredictedPositions.Clear();
                foreach (var (_, p) in SbExLivingParty(false))
                    ucobP3Twister.PredictedPositions.Add(p.Actor.Position);
                ucobP3Twister.PredictedActivation = Now.AddSeconds(1.4f);
                break;
            case "P3SeventhUmbralEra":
                ucobSeventhUmbralAct = Now.AddSeconds(5.3d);
                break;
            case "P3MegaflareSpreadStack":
                var spreadAct = Now.AddSeconds(2.6d);
                foreach (var (_, p) in SbExLivingParty(false))
                    ucobMegaSpreads.Add(new(p, 5f, spreadAct));
                break;
            case "P3ThermionicBeam":
                if (Party.FirstOrDefault(p => p.Slot == 0) is { EntityId: var p0id }
                    && Actors.GetValueOrDefault(p0id) is { Destroyed: false } p0)
                    ucobP3ThermionicStacks.Add(new(p0, 4f, Now.AddSeconds(5.3d), 8, int.MaxValue, 0));
                break;
        }
    }

    private void ClearUcobComponent(string name)
    {
        switch (name)
        {
            case "P1Plummet": UcobPlummetCasts = 0; break;
            case "P1DeathSentence": ucobDeathSentenceCaster = null; ucobDeathSentenceTarget = 0; break;
            case "P2Ravensbeak": ucobRavensbeakCaster = null; ucobRavensbeakTarget = 0; break;
            case "P1Fireball": ucobP1FireballStacks.Clear(); break;
            case "P1Twister": ucobP1Twister.PredictStart = DateTime.MaxValue; ucobP1Twister.PredictedActivation = default; ucobP1Twister.PredictedPositions.Clear(); break;
            case "P3Twister": ucobP3Twister.PredictStart = DateTime.MaxValue; ucobP3Twister.PredictedActivation = default; ucobP3Twister.PredictedPositions.Clear(); break;
            case "Twister": ucobP4Twister.PredictStart = DateTime.MaxValue; ucobP4Twister.PredictedActivation = default; ucobP4Twister.PredictedPositions.Clear(); break;
            case "P1LiquidHell": ucobP1LiquidHell.NumCasts = 0; ucobP1LiquidHell.PredictedByCast.Clear(); ucobP1LiquidHell.PredictedByEvent.Clear(); break;
            case "LiquidHell": ucobP4LiquidHell.NumCasts = 0; ucobP4LiquidHell.PredictedByCast.Clear(); ucobP4LiquidHell.PredictedByEvent.Clear(); break;
            case "Hatch": ucobHatchActive = true; ucobHatchNumNeurolinkSpawns = 0; ResetUcobHatch(); break;
            case "P2BahamutsClaw": UcobClawCasts = 0; break;
            case "P2Heavensfall": UcobHeavensfallCasts = 0; break;
            case "P2HeavensfallPillar": ucobHeavensfallPillar = null; break;
            case "P2ThermionicBurst": UcobThermionicCasts = 0; break;
            case "P2MeteorStream": ucobMeteorSpreads.Clear(); UcobMeteorStreamCasts = 0; break;
            case "P2HeavensfallDalamudDive": ucobHeavensfallDalamudTarget = null; ucobHeavensfallDalamudShown = false; UcobHeavensfallDalamudCasts = 0; break;
            case "Quote": ucobQuoteSource = null; ucobQuotePending.Clear(); ucobQuoteNextAct = default; break;
            case "QuoteThermionicBeam": ucobQuoteBeamStacks.Clear(); break;
            case "QuoteRavenDive": ucobQuoteRavenSpreads.Clear(); break;
            case "QuoteMeteorStream": ucobQuoteMeteorSpreads.Clear(); break;
            case "QuoteDalamudDive": ucobQuoteDalamudTarget = null; break;
            case "P2BahamutsFavorFireball": ucobFavorFireballTarget = null; ucobFavorFireballForbidden = 0; ucobFavorFireballAct = default; ucobFavorFireballStacks.Clear(); break;
            case "P2BahamutsFavorChainLightning": ucobChainPendingMask = 0; ucobChainExpectedStatuses = default; ucobChainSpreads.Clear(); break;
            case "P2BahamutsFavorDeathstorm": ucobDooms.Clear(); ucobCleanses.Clear(); UcobDeathstormCasts = 0; break;
            case "P2BahamutsFavorWingsOfSalvation": UcobSalvationCasts = 0; break;
            case "P2Cauterize": Array.Clear(ucobCauterizeBaitOrder); ucobCauterizeCasters.Clear(); ucobCauterizeDragons.Clear(); UcobCauterizeNumBaitsAssigned = 0; UcobCauterizeCasts = 0; break;
            case "P2Hypernova": ucobP2Hypernova.NumCasts = 0; ucobP2Hypernova.PredictedByCast.Clear(); ucobP2Hypernova.PredictedByEvent.Clear(); UcobHypernovaCasts = 0; break;
            case "P3SeventhUmbralEra": ucobSeventhUmbralAct = default; UcobSeventhUmbralEraCasts = 0; break;
            case "P3CalamitousFlame": UcobCalamitousFlameCasts = 0; break;
            case "P3CalamitousBlaze": UcobCalamitousBlazeCasts = 0; break;
            case "P3FlareBreath": UcobFlareBreathCasts = 0; break;
            case "P3QuickmarchTrio": ucobQuickmarchRelNorth = null; break;
            case "P3MegaflareDive": UcobMegaflareDiveCasts = 0; break;
            case "P3MegaflarePuddle": UcobMegaflarePuddleCasts = 0; break;
            case "P3MegaflareSpreadStack": ucobMegaSpreadStackMask = 0; ucobMegaSpreads.Clear(); ucobMegaSpreadStacks.Clear(); break;
            case "P3EarthShaker": ucobEarthShakerCurrent.Clear(); ucobEarthShakerFuture.Clear(); UcobEarthShakerCasts = 0; break;
            case "P3EarthShakerVoidzone": ucobEarthShakerTargets = 0; ucobEarthShakerPredicted.Clear(); break;
            case "P3TempestWing": ucobTempestTethers.Clear(); ucobTempestTetheredPlayers = 0; ucobTempestInAnyAoe = 0; ucobTempestAct = default; UcobTempestWingCasts = 0; break;
            case "P3BlackfireTrio": ucobBlackfireNael = null; break;
            case "P3ThermionicBeam": ucobP3ThermionicStacks.Clear(); break;
            case "P3MegaflareTower": ucobMegaflareTowers.Clear(); UcobMegaflareTowerCasts = 0; break;
            case "P3MegaflareStack": ucobMegaflareSingleStacks.Clear(); ucobMegaflareSingleAllowed = 0; break;
            case "P3AethericProfusion": ucobProfusionActive = false; UcobProfusionCasts = 0; break;
            case "P3HeavensfallTrio": ucobHeavensfallNael = null; break;
            case "P3HeavensfallTowers": ucobHeavensfallTowers.Clear(); UcobHeavensfallTowerCasts = 0; break;
            case "P3HeavensfallFireball": ucobHeavensfallFireballStacks.Clear(); UcobHeavensfallFireballFinishedStacks = 0; break;
            case "P3GrandOctet":
                ucobGrandOctetCasters.Clear(); ucobGrandOctetNael = null; ucobGrandOctetTwin = null; ucobGrandOctetBaha = null;
                ucobGrandOctetAoes.Clear(); ucobGrandOctetDiveOrder = 0; ucobGrandOctetSafeSpot = default;
                Array.Clear(ucobGrandOctetBaitOrder); UcobGrandOctetBaitsAssigned = 1; UcobGrandOctetCasts = 0;
                break;
            case "P5Teraflare": UcobTeraflareDownForTheCount = false; UcobTeraflareCasts = 0; break;
            case "P5FlamesOfRebirth": UcobFlamesOfRebirthCasts = 0; break;
            case "P5MornAfah": ucobMornAfahStacks.Clear(); break;
            case "P5AhkMorn": ucobAhkMornState.Clear(); break;
            case "P5Exaflare": ucobExaflares.Clear(); ucobExaflareCache.Clear(); ucobExaflareVersion = ucobExaflareLastVersion = ucobExaflareLastCount = 0; UcobExaflareCasts = 0; break;
            case "P5Enrage": ucobP5EnrageSpreads.Clear(); break;
        }
    }

    private void RefreshUcobActors()
    {
        if (ucobNael == null)
            ucobNael = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1FE1u);
        if (ucobBahamut == null)
            ucobBahamut = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1FE8u);
    }

    private static bool UcobKeepRuleOnPhaseChange(int oldPhase, string component) => oldPhase switch
    {
        0 => component is "Hatch" or "P1Twister",
        1 or 2 => component is "Hatch" or "P1Twister" or "P1LiquidHell",
        3 => component == "Hatch",
        _ => false,
    };

    private void UpdateUCOB()
    {
        while (Active)
        {
            var transition = false;
            switch (StormbloodUltimatePhase)
            {
                case 0:
                    transition = Primary == null || Primary.Destroyed || ucobHatchNumNeurolinkSpawns > 0;
                    break;
                case 1:
                    transition = Primary == null || Primary.Destroyed || ucobHatchNumNeurolinkSpawns > 1;
                    break;
                case 2:
                    transition = Primary == null || Primary.Destroyed || !Primary.Actor.Targetable;
                    break;
                case 3:
                    transition = Primary == null || Primary.Destroyed || (ucobNael != null && !ucobNael.Actor.Targetable && ucobNael.Actor.Hp <= 1 && !SbUltHas("P2BlockTransition"));
                    break;
                case 4:
                    transition = Primary == null || Primary.Destroyed || (Primary.Actor.Dead && ucobNael != null && ucobNael.Actor.Dead);
                    break;
                case 5:
                    if (ucobBahamut == null || ucobBahamut.Destroyed || ucobBahamut.Actor.Dead)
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
            {
                if (!UcobKeepRuleOnPhaseChange(oldPhase, r.Component))
                    DeactivateStormbloodUltimateRule(r.Component);
            }
            StormbloodUltimatePhase = oldPhase + 1;
            StormbloodUltimateTimeline = new(this);
            StormbloodUltimateTimeline.Begin();
        }

        RefreshUcobActors();

        foreach (var name in new[] { "P1Twister", "Twister" })
        {
            if (!SbUltHas(name) || UcobTwisterFor(name) is not { } tw) continue;
            var anyTwisterEntity = Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x1E8910u);
            if (tw.PredictedPositions.Count == 0 && !anyTwisterEntity && Now >= tw.PredictStart)
            {
                tw.PredictedPositions.Clear();
                foreach (var (_, p) in SbExLivingParty(false))
                    tw.PredictedPositions.Add(p.Actor.Position);
                tw.PredictedActivation = Now.AddSeconds(0.5f + 0.3f);
                tw.PredictStart = DateTime.MaxValue;
            }
        }

        UpdateUcobVoidzone(ucobP1LiquidHell, 0x1E88FEu, "P1LiquidHell");
        UpdateUcobVoidzone(ucobP4LiquidHell, 0x1E88FEu, "LiquidHell");
        UpdateUcobVoidzone(ucobP2Hypernova, 0x1E91C1u, "P2Hypernova");

        if (SbUltHas("QuoteThermionicBeam"))
        {
            var stackImminent = ucobQuotePending.Count != 0 && ucobQuotePending[0] == 9917u;
            if (stackImminent && ucobQuoteBeamStacks.Count == 0
                && Party.FirstOrDefault(p => p.Slot == 0) is { EntityId: var pid }
                && Actors.GetValueOrDefault(pid) is { Destroyed: false } t)
                ucobQuoteBeamStacks.Add(new(t, 4f, ucobQuoteNextAct, 8, 8, 0));
            else if (!stackImminent && ucobQuoteBeamStacks.Count > 0)
                ucobQuoteBeamStacks.Clear();
        }

        if (SbUltHas("QuoteRavenDive"))
        {
            var imminent = ucobQuotePending.Count != 0 && ucobQuotePending[0] == 9918u;
            if (imminent && ucobQuoteRavenSpreads.Count == 0)
            {
                foreach (var (_, p) in SbExLivingParty(false))
                    ucobQuoteRavenSpreads.Add(new(p, 3f, ucobQuoteNextAct));
            }
            else if (!imminent && ucobQuoteRavenSpreads.Count > 0)
                ucobQuoteRavenSpreads.Clear();
        }

        if (SbUltHas("QuoteMeteorStream"))
        {
            var imminent = ucobQuotePending.Count > 0 && ucobQuotePending[0] == 9920u;
            if (imminent && ucobQuoteMeteorSpreads.Count == 0)
            {
                foreach (var (_, p) in SbExLivingParty(false))
                    ucobQuoteMeteorSpreads.Add(new(p, 4f, ucobQuoteNextAct));
            }
            else if (!imminent && ucobQuoteMeteorSpreads.Count > 0)
                ucobQuoteMeteorSpreads.Clear();
        }

        if (SbUltHas("QuoteDalamudDive"))
        {
            var imminent = ucobQuotePending.Count > 0 && ucobQuotePending[0] == 9921u;
            if (imminent && ucobQuoteDalamudTarget == null
                && UcobNael() is { } nael && Actors.GetValueOrDefault(nael.Actor.TargetId) is { Destroyed: false } t)
                ucobQuoteDalamudTarget = t;
            else if (!imminent && ucobQuoteDalamudTarget != null)
                ucobQuoteDalamudTarget = null;
        }

        if (SbUltHas("P3TempestWing"))
        {
            ucobTempestInAnyAoe = 0;
            if (ucobTempestTethers.Count != 0)
            {
                foreach (var (slot, p) in SbExLivingParty(false))
                {
                    if (slot is < 0 or >= 64) continue;
                    foreach (var (tp, _) in ucobTempestTethers)
                    {
                        if (ReferenceEquals(tp, p)) continue;
                        if (SbExInCircle(p.Actor.Position, tp.Actor.Position, 5f))
                        {
                            ucobTempestInAnyAoe |= 1UL << slot;
                            break;
                        }
                    }
                }
            }
        }

        if (SbUltHas("P5Exaflare") && (ucobExaflareLastCount != ucobExaflares.Count || ucobExaflareLastVersion != ucobExaflareVersion))
        {
            ucobExaflareLastCount = ucobExaflares.Count;
            ucobExaflareLastVersion = ucobExaflareVersion;
            ucobExaflareCache.Clear();
            BozjaExaflarePublication.Publish(ucobExaflares, Now, ucobExaflareCache, ref serial);
        }

        StormbloodUltimateTimeline?.Update();
    }

    private void UpdateUcobVoidzone(UcobVoidzoneState st, uint voidzoneOid, string component)
    {
        if (!SbUltHas(component) || st.PredictedByEvent.Count == 0) return;
        foreach (var s in Actors.Values)
        {
            if (s.Destroyed || s.Actor.Oid != voidzoneOid || s.Actor.EventState == 7) continue;
            for (var i = 0; i < st.PredictedByEvent.Count; ++i)
            {
                if (SbExInCircle(st.PredictedByEvent[i].Pos, s.Actor.Position, 2f))
                {
                    st.PredictedByEvent.RemoveAt(i);
                    break;
                }
            }
        }
    }

    internal void ObserveStormbloodUltimateNpcYell(ulong source, ushort id)
    {
        if (!IsUCOB || !Active || !SbUltHas("Quote")) return;
        uint[] aids = id switch
        {
            6492 => [9916u, 9915u],
            6493 => [9916u, 9917u],
            6494 => [9917u, 9915u],
            6495 => [9917u, 9916u],
            6496 => [9918u, 9915u],
            6497 => [9918u, 9916u],
            6500 => [9920u, 9921u],
            6501 => [9921u, 9917u],
            6502 => [9918u, 9916u, 9920u],
            6503 => [9916u, 9918u, 9920u],
            6504 => [9915u, 9917u, 9918u],
            6505 => [9915u, 9918u, 9917u],
            6506 => [9916u, 9918u, 9917u],
            6507 => [9916u, 9915u, 9918u],
            _ => [],
        };
        if (aids.Length > 0 && Actors.GetValueOrDefault(source) is { } actor)
        {
            ucobQuoteSource = actor;
            ucobQuotePending.Clear();
            ucobQuotePending.AddRange(aids);
            ucobQuoteNextAct = Now.AddSeconds(5.1d);
        }
    }

    private void ObserveStormbloodUltimateEAnim(ulong source, uint state)
    {
        if (IsTEA) { ObserveTeaEAnim(source, state); return; }
        if (IsDMU) { if (Active) ObserveDmuEAnim(source, state); return; }
        if (!IsUCOB || !Active || !SbUltHas("P2HeavensfallPillar")) return;
        if (Actors.GetValueOrDefault(source) is not { Actor.Oid: 0x1EA1A1u } actor) return;
        if (state == 0x00040008u && SbUltRule("P2HeavensfallPillar") is { } rule)
            ucobHeavensfallPillar = EwExMakeCast(rule, actor, StormbloodUltimateCatalog.UcobHeavensfallPillarRect, actor.Actor.Position, actor.Actor.Rotation, default);
        else if (state == 0x40008000u)
            ucobHeavensfallPillar = null;
    }

    private void ObserveStormbloodUltimateActorCreated(BozjaActor actor)
    {
        if (IsTEA) { if (Active) ObserveTeaActorCreated(actor); return; }
        if (IsFRU) { if (Active) ObserveFruActorCreated(actor); return; }
        if (IsDMU) { if (Active) ObserveDmuActorCreated(actor); return; }
        if (IsTOP) { if (Active) ObserveTopActorCreated(actor); return; }
        if (IsDSW2) { if (Active) ObserveDsw2ActorCreated(actor); return; }
        if (!IsUCOB || !Active) return;
        switch (actor.Actor.Oid)
        {
            case 0x1E8910u:
                if (SbUltHas("P1Twister")) ucobP1Twister.PredictedPositions.Clear();
                if (SbUltHas("P3Twister")) ucobP3Twister.PredictedPositions.Clear();
                if (SbUltHas("Twister")) ucobP4Twister.PredictedPositions.Clear();
                break;
            case 0x1E91D4u when SbUltHas("P2BahamutsFavorDeathstorm"):
                var idx = ucobCleanses.FindIndex(z => z.Voidzone == null && DistanceSquared(z.Predicted, actor.Actor.Position) <= 0.25f);
                if (idx >= 0) ucobCleanses[idx].Voidzone = actor;
                break;
            case 0x1E9663u when SbUltHas("P3EarthShakerVoidzone"):
                ucobEarthShakerPredicted.Clear();
                break;
            case 0x1FE3u or 0x1FE4u or 0x1FE5u or 0x1FE6u or 0x1FE7u:
                if (SbUltHas("P2Cauterize"))
                {
                    var dir = MathF.PI - SbExAngleFromDirection(actor.Actor.Position.X - StormbloodUltimateCatalog.UCOBCenter.X, actor.Actor.Position.Z - StormbloodUltimateCatalog.UCOBCenter.Z);
                    var pos = (int)MathF.Round(dir * (180f / MathF.PI) / 45f) & 7;
                    ucobCauterizeDragons.Add((actor, pos));
                    if (ucobCauterizeDragons.Count == 5)
                        ucobCauterizeDragons.Sort(static (a, b) => a.Pos.CompareTo(b.Pos));
                }
                if (SbUltHas("P3GrandOctet"))
                    ucobGrandOctetCasters.Add(actor);
                break;
        }
    }

    private void ObserveStormbloodUltimateTether(BozjaActor source, (uint Id, ulong Target) tether, bool lost)
    {
        if (IsTEA) { if (Active) ObserveTeaTether(source, tether, lost); return; }
        if (IsFRU) { if (Active) ObserveFruTether(source, tether, lost); return; }
        if (IsDMU) { if (Active) ObserveDmuTether(source, tether, lost); return; }
        if (IsTOP) { if (Active) ObserveTopTether(source, tether, lost); return; }
        if (IsDSW1) { if (Active) ObserveDsw1Tether(source, tether, lost); return; }
        if (IsDSW2) { if (Active) ObserveDsw2Tether(source, tether, lost); return; }
        ObserveUcobTether(source, tether, lost);
    }

    private void ObserveUcobTether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (!IsUCOB || !Active) return;
        bool Match(string name) => SbUltHas(name) && (onlyRule == null || onlyRule.Component == name);

        if (!lost && tether.Id == 5u && Match("P2BahamutsFavorFireball"))
        {
            ucobFavorFireballTarget = Actors.GetValueOrDefault(tether.Target);
            ucobFavorFireballAct = Now.AddSeconds(5.1d);
        }
        else if (tether.Id == 4u && Match("P3TempestWing"))
        {
            if (Actors.GetValueOrDefault(tether.Target) is not { } target) return;
            var sourceIsPlayer = Party.Any(p => p.EntityId == source.Actor.Id);
            var (player, enemy) = sourceIsPlayer ? (source, target) : (target, source);
            var slot = SbExSlot(player);
            if (!lost)
            {
                ucobTempestTethers.Add((player, enemy));
                if (slot is >= 0 and < 64) ucobTempestTetheredPlayers |= 1UL << slot;
                if (ucobTempestAct == default) ucobTempestAct = Now;
            }
            else
            {
                ucobTempestTethers.Remove((player, enemy));
                if (slot is >= 0 and < 64) ucobTempestTetheredPlayers &= ~(1UL << slot);
            }
        }
    }

    private void ObserveUcobPlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (SbUltHas("Hatch") && actor.Actor.Oid == 0x1FDFu && id == 0x94)
            ++ucobHatchNumNeurolinkSpawns;

        if (SbUltHas("P3QuickmarchTrio") && actor.Actor.Oid == 0x1FE8u && id == 0x1E43u)
            ucobQuickmarchRelNorth = actor;

        if (SbUltHas("P3BlackfireTrio") && actor.Actor.Oid == 0x1FE1u && id == 0x1E43u)
            ucobBlackfireNael = actor;

        if (SbUltHas("P3HeavensfallTrio"))
        {
            if (actor.Actor.Oid == 0x1FE1u && id == 0x1E43u) ucobHeavensfallNael = actor;
        }

        if (SbUltHas("P3GrandOctet"))
        {
            if (actor.Actor.Oid == 0x1FE1u && id == 0x1E43u) { ucobGrandOctetNael = actor; TryInitUcobGrandOctet(); }
            else if (actor.Actor.Oid == 0x1FDFu && id == 0x1E44u) { ucobGrandOctetTwin = actor; TryInitUcobGrandOctet(); }
            else if (actor.Actor.Oid == 0x1FE8u && id == 0x1E43u) { ucobGrandOctetBaha = actor; TryInitUcobGrandOctet(); }
        }
    }

    private void TryInitUcobGrandOctet()
    {
        if (ucobGrandOctetNael == null || ucobGrandOctetTwin == null || ucobGrandOctetBaha == null) return;
        var c = StormbloodUltimateCatalog.UCOBCenter;
        var dirToNael = SbExAngleFromDirection(ucobGrandOctetNael.Actor.Position.X - c.X, ucobGrandOctetNael.Actor.Position.Z - c.Z);
        var dirToBaha = SbExAngleFromDirection(ucobGrandOctetBaha.Actor.Position.X - c.X, ucobGrandOctetBaha.Actor.Position.Z - c.Z);

        var bahaDeg = dirToBaha * (180f / MathF.PI);
        ucobGrandOctetDiveOrder = ((int)MathF.Round(bahaDeg / 45f) & 1) != 0 ? -1 : 1;

        var drakes = ucobGrandOctetCasters.ToArray();
        var orders = new float[drakes.Length];
        for (var i = 0; i < drakes.Length; ++i)
        {
            var d = drakes[i];
            var dir = SbExAngleFromDirection(d.Actor.Position.X - c.X, d.Actor.Position.Z - c.Z);
            var ccwDeg = NormalizeRad(dir - dirToBaha) * (180f / MathF.PI);
            if (ccwDeg < -5f) ccwDeg += 360f;
            orders[i] = ucobGrandOctetDiveOrder * ccwDeg;
        }
        Array.Sort(orders, drakes);
        ucobGrandOctetCasters.Clear();
        ucobGrandOctetCasters.Add(ucobGrandOctetNael);
        ucobGrandOctetCasters.AddRange(drakes);
        ucobGrandOctetCasters.Add(ucobGrandOctetBaha);
        ucobGrandOctetCasters.Add(ucobGrandOctetTwin);

        var safeDir = dirToBaha + MathF.PI;
        if (MathF.Abs(NormalizeRad(safeDir - dirToNael)) < 0.1f)
            safeDir += ucobGrandOctetDiveOrder * (45f * MathF.PI / 180f);
        var (sin, cos) = MathF.SinCos(safeDir);
        ucobGrandOctetSafeSpot = new(c.X + 20f * sin, 0f, c.Z + 20f * cos);
    }

    private static float NormalizeRad(float rad) => UwUArcList.NormalizedAngle(rad);

    private void ObserveUcobStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        bool Match(string name) => SbUltHas(name) && (onlyRule == null || onlyRule.Component == name);

        if (status.Id == 464u && Match("P2BahamutsFavorFireball"))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64)
            {
                if (gain) ucobFavorFireballForbidden |= 1UL << slot;
                else ucobFavorFireballForbidden &= ~(1UL << slot);
                for (var i = 0; i < ucobFavorFireballStacks.Count; ++i)
                    ucobFavorFireballStacks[i] = ucobFavorFireballStacks[i] with { ForbiddenMask = ucobFavorFireballForbidden };
            }
        }
        else if (gain && status.Id == 466u && Match("P2BahamutsFavorChainLightning"))
        {
            ucobChainSpreads.Add(new(actor, 5f, status.ExpiresAt));
            ucobChainPendingMask = 0;
        }
        else if (status.Id == 210u && Match("P2BahamutsFavorDeathstorm"))
        {
            if (gain)
            {
                ucobDooms.Add(new(actor, status.ExpiresAt));
                ucobDooms.Sort(static (a, b) => a.Expiration.CompareTo(b.Expiration));
            }
            else
            {
                var idx = ucobDooms.FindIndex(d => ReferenceEquals(d.Player, actor));
                if (idx >= 0) ucobDooms[idx].Cleansed = true;
            }
        }
        else if (gain && status.Id == 783u && Match("P5Teraflare"))
        {
            UcobTeraflareDownForTheCount = true;
        }
    }

    private void ObserveUcobIcon(BozjaActor actor, uint icon, ulong target)
    {
        var slot = SbExSlot(actor);
        switch (icon)
        {
            case 117u:
                if (SbUltHas("P1Fireball"))
                    ucobP1FireballStacks.Add(new(actor, 4f, Now.AddSeconds(5.3f), 4, 4, 0));
                if (SbUltHas("P3HeavensfallFireball"))
                    ucobHeavensfallFireballStacks.Add(new(actor, 4f, Now.AddSeconds(5.3f), 8, 8, 0));
                break;
            case 118u when SbUltHas("Hatch"):
                if (slot is >= 0 and < 64) ucobHatchTargetsMask |= 1UL << slot;
                ++UcobHatchNumTargetsAssigned;
                break;
            case 20u:
                if (SbUltHas("P2Cauterize") && slot is >= 0 and < 8)
                    ucobCauterizeBaitOrder[slot] = ++UcobCauterizeNumBaitsAssigned;
                if (SbUltHas("P3GrandOctet") && slot is >= 0 and < 8)
                    ucobGrandOctetBaitOrder[slot] = ++UcobGrandOctetBaitsAssigned;
                break;
            case 39u:
                if (SbUltHas("P3MegaflareSpreadStack") && slot is >= 0 and < 64)
                    ucobMegaSpreadStackMask |= 1UL << slot;
                if (SbUltHas("P3MegaflareTower") && slot is >= 0 and < 64)
                    for (var i = 0; i < ucobMegaflareTowers.Count; ++i)
                        ucobMegaflareTowers[i] = ucobMegaflareTowers[i] with { ForbiddenMask = ucobMegaflareTowers[i].ForbiddenMask | (1UL << slot) };
                if (SbUltHas("P3MegaflareStack") && slot is >= 0 and < 64)
                {
                    ucobMegaflareSingleAllowed |= 1UL << slot;
                    if (ucobMegaflareSingleStacks.Count == 0)
                        ucobMegaflareSingleStacks.Add(new(actor, 5f, Now.AddSeconds(5d), 4, 4, 0xFFUL & ~ucobMegaflareSingleAllowed));
                    else
                        ucobMegaflareSingleStacks[0] = ucobMegaflareSingleStacks[0] with { ForbiddenMask = 0xFFUL & ~ucobMegaflareSingleAllowed };
                }
                break;
            case 40u:
                if (SbUltHas("P3EarthShaker") && Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1FE8u) is { } esSource)
                    (ucobEarthShakerCurrent.Count < 4 ? ucobEarthShakerCurrent : ucobEarthShakerFuture).Add(actor);
                if (SbUltHas("P3EarthShakerVoidzone") && slot is >= 0 and < 64)
                    ucobEarthShakerTargets |= 1UL << slot;
                break;
            case 119u when SbUltHas("P3GrandOctet") && slot is >= 0 and < 8:
                ucobGrandOctetBaitOrder[slot] = 1;
                break;
            case 41u when SbUltHas("P3GrandOctet") && slot is >= 0 and < 8:
                ucobGrandOctetBaitOrder[slot] = ++UcobGrandOctetBaitsAssigned;
                if (UcobGrandOctetBaitsAssigned == 7)
                    for (var i = 0; i < 8; ++i)
                        if (ucobGrandOctetBaitOrder[i] == 0)
                            ucobGrandOctetBaitOrder[i] = 8;
                break;
        }
    }

    private bool StartUcob(BozjaActor actor, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule) || actor.Cast is not { } spell) return true;

        switch (rule.Component)
        {
            case "P1DeathSentence" when spell.ActionId == 9897u:
                ucobDeathSentenceCaster = actor;
                ucobDeathSentenceTarget = spell.TargetId;
                return true;
            case "P2Ravensbeak" when spell.ActionId == 9910u:
                ucobRavensbeakCaster = actor;
                ucobRavensbeakTarget = spell.TargetId;
                return true;
            case "P1Twister" or "Twister" when spell.ActionId == 9898u:
                if (UcobTwisterFor(rule.Component) is { } tw && tw.PredictStart == DateTime.MaxValue)
                    tw.PredictStart = SbUltCastFinish(actor, -0.5f);
                return true;
            case "P1LiquidHell" or "LiquidHell" or "P2Hypernova":
                var vz = rule.Component == "P2Hypernova" ? ucobP2Hypernova : UcobLiquidHellFor(rule.Component);
                if (vz != null && ((rule.Component == "P2Hypernova" && spell.ActionId == 9919u) || (rule.Component != "P2Hypernova" && spell.ActionId == 9901u)))
                    vz.PredictedByCast.Add((actor, SbUltCastFinish(actor)));
                return true;
            case "P2Cauterize" when spell.ActionId is 9931u or 9932u or 9933u or 9934u or 9935u:
                ucobCauterizeCasters.Add(EwExMakeCast(rule, actor, StormbloodUltimateCatalog.UcobCauterizeRect,
                    spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "P3MegaflareTower" when spell.ActionId == 9951u:
                ucobMegaflareTowers.Add(new(spell.Location, 3f, 1, 1, 0, SbUltCastFinish(actor), actor.Actor.Id));
                return true;
            case "P3HeavensfallTowers" when spell.ActionId == 9951u:
                ucobHeavensfallTowers.Add(new(spell.Location, 3f, 1, 1, 0, SbUltCastFinish(actor), actor.Actor.Id));
                if (ucobHeavensfallTowers.Count == 8 && UcobNael() is { } nael)
                {
                    var c = StormbloodUltimateCatalog.UCOBCenter;
                    var refAngle = SbExAngleFromDirection(nael.Actor.Position.X - c.X, nael.Actor.Position.Z - c.Z);
                    ucobHeavensfallTowers.Sort((a, b) =>
                    {
                        float Key(DtSavTower t)
                        {
                            var ta = SbExAngleFromDirection(t.Position.X - c.X, t.Position.Z - c.Z);
                            var cwDeg = NormalizeRad(refAngle - ta) * (180f / MathF.PI);
                            return cwDeg < -5f ? cwDeg + 360f : cwDeg;
                        }
                        return Key(a).CompareTo(Key(b));
                    });
                }
                return true;
            case "P3GrandOctet":
                var goShape = spell.ActionId switch
                {
                    9906u or 9923u => StormbloodUltimateCatalog.UcobTwistingDiveRect,
                    9953u => StormbloodUltimateCatalog.UcobMegaflareDiveRect,
                    >= 9931u and <= 9935u => StormbloodUltimateCatalog.UcobCauterizeRect,
                    _ => null,
                };
                if (goShape != null)
                    ucobGrandOctetAoes.Add(EwExMakeCast(rule, actor, goShape, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "P5MornAfah" when spell.ActionId == 9964u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } maTarget)
                    ucobMornAfahStacks.Add(new(maTarget, 4f, SbUltCastFinish(actor), 8, 8, 0));
                return true;
            case "P5AhkMorn" when spell.ActionId == 9962u:
                ucobAhkMornState.Source = actor;
                ucobAhkMornState.Target = Actors.GetValueOrDefault(spell.TargetId);
                ucobAhkMornState.Activation = SbUltCastFinish(actor);
                return true;
            case "P5Exaflare" when spell.ActionId == 9968u:
                var rot = spell.Rotation ?? actor.Actor.Rotation;
                var (sin, cos) = MathF.SinCos(rot);
                ucobExaflares.Add(new(
                    EwExMakeCast(rule, actor, StormbloodUltimateCatalog.UcobExaflareCircle, actor.Actor.Position, 0f, SbUltCastFinish(actor)),
                    new(8f * sin, 0f, 8f * cos),
                    left: 6,
                    maxShown: 4,
                    interval: 1.5d));
                ++ucobExaflareVersion;
                return true;
            case "P5Enrage" when spell.ActionId == 9965u:
                var enrageAct = SbUltCastFinish(actor);
                foreach (var (_, p) in SbExLivingParty(false))
                    ucobP5EnrageSpreads.Add(new(p, 4f, enrageAct));
                return true;
            case "P2ThermionicBurst" or "P2BahamutsFavorWingsOfSalvation" or "P3TwistingDive" or "P3LunarDive" or "P3MegaflareDive" or "P3MegaflarePuddle":
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            default:
                return true;
        }
    }

    private bool FinishUcob(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!sbUltActiveRules.Contains(rule)) return true;

        switch (rule.Component)
        {
            case "P1Twister" or "Twister" when spell.ActionId == 9898u:
                if (UcobTwisterFor(rule.Component) is { } tw && tw.PredictStart < DateTime.MaxValue)
                {
                    tw.PredictedPositions.Clear();
                    foreach (var (_, p) in SbExLivingParty(false))
                        tw.PredictedPositions.Add(p.Actor.Position);
                    tw.PredictedActivation = Now.AddSeconds(0.3f);
                    tw.PredictStart = DateTime.MaxValue;
                }
                return true;
            case "P1LiquidHell" or "LiquidHell" or "P2Hypernova":
                var vz = rule.Component == "P2Hypernova" ? ucobP2Hypernova : UcobLiquidHellFor(rule.Component);
                vz?.PredictedByCast.RemoveAll(p => p.Caster.Actor.Id == actor.Actor.Id);
                return true;
            case "P2BahamutsFavorWingsOfSalvation" when spell.ActionId == 9930u:
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                if (SbUltHas("P2BahamutsFavorDeathstorm"))
                    ucobCleanses.Add(new(spell.Location));
                return true;
            case "P2Cauterize" when spell.ActionId is 9931u or 9932u or 9933u or 9934u or 9935u:
                if (ucobCauterizeCasters.Count > 0) ucobCauterizeCasters.RemoveAt(0);
                ++UcobCauterizeCasts;
                return true;
            case "P3MegaflareTower" when spell.ActionId == 9951u:
                ucobMegaflareTowers.RemoveAll(t => t.ActorId == actor.Actor.Id);
                return true;
            case "P3HeavensfallTowers" when spell.ActionId == 9951u:
                ucobHeavensfallTowers.RemoveAll(t => t.ActorId == actor.Actor.Id);
                return true;
            case "P3GrandOctet" when spell.ActionId is 9906u or 9923u or 9953u or 9931u or 9932u or 9933u or 9934u or 9935u:
                ++UcobGrandOctetCasts;
                ucobGrandOctetAoes.RemoveAll(a => a.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "P5MornAfah" when spell.ActionId == 9964u:
                ucobMornAfahStacks.Clear();
                return true;
            case "P5AhkMorn":
                return true; // Cast is only first hit
            case "P2ThermionicBurst" or "P3TwistingDive" or "P3LunarDive" or "P3MegaflareDive" or "P3MegaflarePuddle":
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            default:
                return true;
        }
    }

    private void ObserveUcobEffect(BozjaActor caster, uint action, ulong target, Vector3? position, ulong[]? targets)
    {
        var hitTargets = targets is { Length: > 0 } ? targets : (target != 0 ? [target] : Array.Empty<ulong>());

        switch (action)
        {
            case 9896u when SbUltHas("P1Plummet"): ++UcobPlummetCasts; break;
            case 9909u when SbUltHas("P2BahamutsClaw"): ++UcobClawCasts; break;
            case 9912u when SbUltHas("P2Heavensfall"): ++UcobHeavensfallCasts; break;
            case 9913u when SbUltHas("P2ThermionicBurst"): ++UcobThermionicCasts; break;
            case 9921u when SbUltHas("P2HeavensfallDalamudDive"):
                ++UcobHeavensfallDalamudCasts;
                break;
            case 9920u when SbUltHas("P2MeteorStream"):
                ++UcobMeteorStreamCasts;
                ucobMeteorSpreads.RemoveAll(s => s.Target.Actor.Id == target);
                break;
            case 9900u:
                if (SbUltHas("P1Fireball")) ucobP1FireballStacks.Clear();
                if (SbUltHas("P3HeavensfallFireball"))
                {
                    if (ucobHeavensfallFireballStacks.Count > 0) ucobHeavensfallFireballStacks.RemoveAt(0);
                    ++UcobHeavensfallFireballFinishedStacks;
                }
                break;
            case 9903u when SbUltHas("Hatch"):
                ++UcobHatchCasts;
                foreach (var tid in hitTargets)
                {
                    if (Actors.GetValueOrDefault(tid) is { } ta && SbExSlot(ta) is >= 0 and < 64 and var sl)
                        ucobHatchTargetsMask &= ~(1UL << sl);
                }
                break;
            case 9901u:
                var lhPos = Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? caster.Actor.Position;
                if (SbUltHas("P1LiquidHell"))
                {
                    ++ucobP1LiquidHell.NumCasts;
                    ucobP1LiquidHell.PredictedByEvent.Add((lhPos, Now.AddSeconds(1.3f)));
                }
                if (SbUltHas("LiquidHell"))
                {
                    ++ucobP4LiquidHell.NumCasts;
                    ucobP4LiquidHell.PredictedByEvent.Add((lhPos, Now.AddSeconds(1.3f)));
                }
                break;
            case 9919u when SbUltHas("P2Hypernova"):
                ++UcobHypernovaCasts;
                var hnPos = Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? caster.Actor.Position;
                ucobP2Hypernova.PredictedByEvent.Add((hnPos, Now.AddSeconds(1.4f)));
                break;
            case 9925u when SbUltHas("P2BahamutsFavorFireball"):
                ucobFavorFireballStacks.Clear();
                ucobFavorFireballTarget = null;
                ucobFavorFireballAct = default;
                break;
            case 9927u when SbUltHas("P2BahamutsFavorChainLightning"):
                ucobChainExpectedStatuses = Now.AddSeconds(1d);
                foreach (var tid in hitTargets)
                    if (Actors.GetValueOrDefault(tid) is { } ta && SbExSlot(ta) is >= 0 and < 64 and var sl)
                        ucobChainPendingMask |= 1UL << sl;
                break;
            case 9928u when SbUltHas("P2BahamutsFavorChainLightning"):
                ucobChainSpreads.Clear();
                break;
            case 9929u when SbUltHas("P2BahamutsFavorDeathstorm"):
                ucobDooms.Clear();
                ucobCleanses.Clear();
                ++UcobDeathstormCasts;
                break;
            case 9930u when SbUltHas("P2BahamutsFavorWingsOfSalvation"):
                ++UcobSalvationCasts;
                break;
            case 9937u when SbUltHas("P3SeventhUmbralEra"): ++UcobSeventhUmbralEraCasts; break;
            case 9938u when SbUltHas("P3CalamitousFlame"): ++UcobCalamitousFlameCasts; break;
            case 9939u when SbUltHas("P3CalamitousBlaze"): ++UcobCalamitousBlazeCasts; break;
            case 9940u when SbUltHas("P3FlareBreath"): ++UcobFlareBreathCasts; break;
            case 9953u when SbUltHas("P3MegaflareDive"): ++UcobMegaflareDiveCasts; break;
            case 9949u when SbUltHas("P3MegaflarePuddle"): ++UcobMegaflarePuddleCasts; break;
            case 9948u when SbUltHas("P3MegaflareSpreadStack"):
                ucobMegaSpreads.Clear();
                if (ucobMegaSpreadStacks.Count == 0 && ucobMegaSpreadStackMask != 0)
                {
                    BozjaActor? stackTarget = null;
                    for (var sl = 0; sl < 64; ++sl)
                    {
                        if ((ucobMegaSpreadStackMask & (1UL << sl)) == 0) continue;
                        var m = Party.FirstOrDefault(p => p.Slot == sl);
                        if (m != null && Actors.GetValueOrDefault(m.EntityId) is { Destroyed: false } p) { stackTarget = p; break; }
                    }
                    if (stackTarget != null)
                        ucobMegaSpreadStacks.Add(new(stackTarget, 5f, Now.AddSeconds(4d), 3, 3, ~ucobMegaSpreadStackMask));
                }
                break;
            case 9950u:
                if (SbUltHas("P3MegaflareSpreadStack")) ucobMegaSpreadStacks.Clear();
                if (SbUltHas("P3MegaflareStack")) ucobMegaflareSingleStacks.Clear();
                break;
            case 9917u when SbUltHas("P3ThermionicBeam"):
                ucobP3ThermionicStacks.Clear();
                break;
            case 9945u:
                if (SbUltHas("P3EarthShaker"))
                {
                    ucobEarthShakerCurrent.Clear();
                    ucobEarthShakerCurrent.AddRange(ucobEarthShakerFuture);
                    ucobEarthShakerFuture.Clear();
                }
                if (SbUltHas("P3EarthShakerVoidzone") && SbUltRule("P3EarthShakerVoidzone") is { } esVzRule)
                {
                    var vzAct = Now.AddSeconds(1.4d);
                    for (var sl = 0; sl < 64; ++sl)
                    {
                        if ((ucobEarthShakerTargets & (1UL << sl)) == 0) continue;
                        var m = Party.FirstOrDefault(p => p.Slot == sl);
                        if (m != null && Actors.GetValueOrDefault(m.EntityId) is { Destroyed: false } p)
                            ucobEarthShakerPredicted.Add(EwExMakeCast(esVzRule, p, StormbloodUltimateCatalog.UcobEarthShakerVoidzoneCircle, p.Actor.Position, 0f, vzAct));
                    }
                }
                break;
            case 9946u when SbUltHas("P3EarthShaker"):
                ++UcobEarthShakerCasts;
                break;
            case 9943u when SbUltHas("P3TempestWing"):
                ++UcobTempestWingCasts;
                ucobTempestAct = default;
                break;
            case 9951u:
                if (SbUltHas("P3MegaflareTower")) ++UcobMegaflareTowerCasts;
                if (SbUltHas("P3HeavensfallTowers")) ++UcobHeavensfallTowerCasts;
                break;
            case 9905u when SbUltHas("P3AethericProfusion"): ++UcobProfusionCasts; break;
            case 9961u when SbUltHas("P5Teraflare"): ++UcobTeraflareCasts; break;
            case 9970u when SbUltHas("P5FlamesOfRebirth"): ++UcobFlamesOfRebirthCasts; break;
            case 9962u or 9963u when SbUltHas("P5AhkMorn"): ++ucobAhkMornState.NumCasts; break;
            case 9968u or 9969u when SbUltHas("P5Exaflare"):
                ++UcobExaflareCasts;
                var exPos = caster.Actor.Position;
                for (var i = 0; i < ucobExaflares.Count; ++i)
                {
                    var l = ucobExaflares[i];
                    if (SbExInCircle(exPos, l.Cast.Origin, 1f))
                    {
                        if (--l.Left <= 0) ucobExaflares.RemoveAt(i);
                        else l.Cast = l.Cast with { Origin = exPos + l.Advance, Activation = Now.AddSeconds(l.Interval) };
                        ++ucobExaflareVersion;
                        break;
                    }
                }
                break;
        }

        if (SbUltHas("Quote") && ucobQuotePending.Count != 0 && action == ucobQuotePending[0])
        {
            ucobQuotePending.RemoveAt(0);
            ucobQuoteNextAct = Now.AddSeconds(3.1d);
        }
    }

    private IEnumerable<BozjaAoe> UcobVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "Hatch" when ucobHatchActive:
                foreach (var o in Actors.Values)
                    if (!o.Destroyed && o.Actor.Oid == 0x1FE0u && !o.Actor.Dead)
                        yield return new(EwExMakeCast(rule, o, new CircleTemplate(1f), o.Actor.Position, 0f, default), false);
                break;
            case "P1Twister" or "P3Twister" or "Twister":
                if (UcobTwisterFor(rule.Component) is { } tw)
                {
                    foreach (var p in tw.PredictedPositions)
                        yield return new(EwExMakeCast(rule, Primary!, StormbloodUltimateCatalog.UcobTwisterCircle, p, 0f, tw.PredictedActivation), false);
                    foreach (var a in Actors.Values)
                        if (!a.Destroyed && a.Actor.Oid == 0x1E8910u && a.Actor.EventState != 7)
                            yield return new(EwExMakeCast(rule, a, StormbloodUltimateCatalog.UcobTwisterCircle, a.Actor.Position, 0f, default), false);
                }
                break;
            case "P1LiquidHell" or "LiquidHell" or "P2Hypernova":
                var vz = rule.Component == "P2Hypernova" ? ucobP2Hypernova : UcobLiquidHellFor(rule.Component);
                var vzOid = rule.Component == "P2Hypernova" ? 0x1E91C1u : 0x1E88FEu;
                var vzShape = rule.Component == "P2Hypernova" ? StormbloodUltimateCatalog.UcobHypernovaCircle : StormbloodUltimateCatalog.UcobLiquidHellCircle;
                if (vz != null)
                {
                    foreach (var (c, act) in vz.PredictedByCast)
                        if (c.Cast != null)
                            yield return new(EwExMakeCast(rule, c, vzShape, Actors.GetValueOrDefault(c.Cast.TargetId)?.Actor.Position ?? c.Cast.Location, 0f, act), false);
                    foreach (var (pos, act) in vz.PredictedByEvent)
                        yield return new(EwExMakeCast(rule, Primary!, vzShape, pos, 0f, act), false);
                    foreach (var z in Actors.Values)
                        if (!z.Destroyed && z.Actor.Oid == vzOid && z.Actor.EventState != 7)
                            yield return new(EwExMakeCast(rule, z, vzShape, SbExQuantized(z.Actor.Position), 0f, default), false);
                }
                break;
            case "P2HeavensfallPillar" when ucobHeavensfallPillar != null:
                yield return new(ucobHeavensfallPillar, false);
                break;
            case "P2HeavensfallDalamudDive" when ucobHeavensfallDalamudShown && ucobHeavensfallDalamudTarget != null && viewer != null && !ReferenceEquals(ucobHeavensfallDalamudTarget, viewer):
                yield return new(EwExMakeCast(rule, ucobHeavensfallDalamudTarget, StormbloodUltimateCatalog.UcobDalamudDiveCircle, ucobHeavensfallDalamudTarget.Actor.Position, 0f, default), false);
                break;
            case "QuoteDalamudDive" when ucobQuoteDalamudTarget != null && viewer != null && !ReferenceEquals(ucobQuoteDalamudTarget, viewer):
                yield return new(EwExMakeCast(rule, ucobQuoteDalamudTarget, StormbloodUltimateCatalog.UcobDalamudDiveCircle, ucobQuoteDalamudTarget.Actor.Position, 0f, default), false);
                break;
            case "QuoteIronChariotLunarDynamo" when ucobQuoteSource != null && ucobQuotePending.Count != 0:
                var qShape = ucobQuotePending[0] switch
                {
                    9915u => StormbloodUltimateCatalog.UcobIronChariotCircle,
                    9916u => StormbloodUltimateCatalog.UcobLunarDynamoDonut,
                    _ => null,
                };
                if (qShape != null)
                    yield return new(EwExMakeCast(rule, ucobQuoteSource, qShape, ucobQuoteSource.Actor.Position, 0f, ucobQuoteNextAct), false);
                break;
            case "P2Cauterize":
                foreach (var c in ucobCauterizeCasters) yield return new(c, false);
                break;
            case "P3EarthShaker" when UcobBahamut() is { Destroyed: false, Actor.Dead: false } esBaha && viewer != null:
                foreach (var t in ucobEarthShakerCurrent)
                {
                    if (ReferenceEquals(t, viewer)) continue;
                    var rot = SbExAngleFromDirection(t.Actor.Position.X - esBaha.Actor.Position.X, t.Actor.Position.Z - esBaha.Actor.Position.Z);
                    yield return new(EwExMakeCast(rule, esBaha, StormbloodUltimateCatalog.UcobEarthShakerCone, esBaha.Actor.Position, rot, default), false);
                }
                break;
            case "P3EarthShakerVoidzone":
                foreach (var z in Actors.Values)
                    if (!z.Destroyed && z.Actor.Oid == 0x1E9663u && z.Actor.EventState != 7)
                        yield return new(EwExMakeCast(rule, z, StormbloodUltimateCatalog.UcobEarthShakerVoidzoneCircle, z.Actor.Position, 0f, default), false);
                foreach (var p in ucobEarthShakerPredicted)
                    yield return new(p, false);
                break;
            case "P3TempestWing" when viewer != null:
                foreach (var (tp, _) in ucobTempestTethers)
                    if (!ReferenceEquals(tp, viewer))
                        yield return new(EwExMakeCast(rule, tp, new CircleTemplate(5f), tp.Actor.Position, 0f, ucobTempestAct), false);
                break;
            case "P3MegaflareTower" when viewer != null:
                foreach (var aoe in DtSavTowerVisible(viewer, rule, ucobMegaflareTowers)) yield return aoe;
                break;
            case "P3HeavensfallTowers" when viewer != null:
                foreach (var aoe in DtSavTowerVisible(viewer, rule, ucobHeavensfallTowers)) yield return aoe;
                break;
            case "P3GrandOctet":
                foreach (var aoe in ucobGrandOctetAoes) yield return new(aoe, false);
                break;
            case "P5AhkMorn" when viewer != null:
                foreach (var aoe in DtSavSharedTbVisible(viewer, rule, ucobAhkMornState, 4f)) yield return aoe;
                break;
            case "P5Exaflare":
                foreach (var aoe in ucobExaflareCache) yield return aoe;
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> UcobForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var vSlot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P1Plummet":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x1FDFu))
                    yield return (EwExMakeCast(rule, origin, StormbloodUltimateCatalog.UcobPlummetCone, SbExQuantized(origin.Actor.Position), angle, default), false, false);
                break;
            case "P3FlareBreath":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x1FE8u))
                    yield return (EwExMakeCast(rule, origin, StormbloodUltimateCatalog.UcobFlareBreathCone, SbExQuantized(origin.Actor.Position), angle, default), false, false);
                break;
            case "P1Fireball":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, ucobP1FireballStacks, [], includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "P3HeavensfallFireball":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, ucobHeavensfallFireballStacks, [], includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "P2MeteorStream":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], ucobMeteorSpreads, includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "QuoteThermionicBeam":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, ucobQuoteBeamStacks, [], includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "QuoteRavenDive":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], ucobQuoteRavenSpreads, includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "QuoteMeteorStream":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], ucobQuoteMeteorSpreads, includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "P2BahamutsFavorFireball":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, ucobFavorFireballStacks, [], includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "P2BahamutsFavorChainLightning":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], ucobChainSpreads, includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "P3MegaflareSpreadStack":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, ucobMegaSpreadStacks, ucobMegaSpreads, includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "P3ThermionicBeam":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, ucobP3ThermionicStacks, [], includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "P3MegaflareStack":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, ucobMegaflareSingleStacks, [], includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "P5MornAfah":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, ucobMornAfahStacks, [], includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "P5Enrage":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], ucobP5EnrageSpreads, includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "Hatch" when ucobHatchActive:
                var targeted = vSlot is >= 0 and < 64 && (ucobHatchTargetsMask & (1UL << vSlot)) != 0;
                foreach (var nl in Actors.Values)
                    if (!nl.Destroyed && nl.Actor.Oid == 0x1E88FFu)
                        yield return (EwExMakeCast(rule, nl, new CircleTemplate(2f), nl.Actor.Position, 0f, default), targeted, false);
                break;
            case "P3AethericProfusion":
                foreach (var nl in Actors.Values)
                    if (!nl.Destroyed && nl.Actor.Oid == 0x1E88FFu)
                        yield return (EwExMakeCast(rule, nl, new CircleTemplate(2f), nl.Actor.Position, 0f, default), true, false);
                break;
            case "P2HeavensfallDalamudDive" when ucobHeavensfallDalamudShown && ReferenceEquals(ucobHeavensfallDalamudTarget, viewer):
                yield return (EwExMakeCast(rule, viewer, StormbloodUltimateCatalog.UcobDalamudDiveCircle, viewer.Actor.Position, 0f, default), false, false);
                break;
            case "QuoteDalamudDive" when ReferenceEquals(ucobQuoteDalamudTarget, viewer):
                yield return (EwExMakeCast(rule, viewer, StormbloodUltimateCatalog.UcobDalamudDiveCircle, viewer.Actor.Position, 0f, default), false, false);
                break;
            case "P2BahamutsFavorDeathstorm":
                var doomOrder = ucobDooms.FindIndex(d => ReferenceEquals(d.Player, viewer));
                if (doomOrder >= 0 && !ucobDooms[doomOrder].Cleansed && doomOrder < ucobCleanses.Count)
                {
                    var cleansePos = ucobCleanses[doomOrder].Voidzone?.Actor.Position ?? ucobCleanses[doomOrder].Predicted;
                    yield return (EwExMakeCast(rule, viewer, new CircleTemplate(1f), cleansePos, 0f, default), true, false);
                }
                break;
            case "P2Cauterize":
                if (vSlot is >= 0 and < 8 && ucobCauterizeBaitOrder[vSlot] >= UcobCauterizeNextBaitOrder && ucobCauterizeDragons.Count == 5)
                {
                    IEnumerable<BozjaActor> dragons = ucobCauterizeBaitOrder[vSlot] switch
                    {
                        1 => [ucobCauterizeDragons[0].Actor, ucobCauterizeDragons[1].Actor],
                        2 => [ucobCauterizeDragons[2].Actor],
                        3 => [ucobCauterizeDragons[3].Actor, ucobCauterizeDragons[4].Actor],
                        _ => [],
                    };
                    foreach (var d in dragons)
                    {
                        var rot = SbExAngleFromDirection(viewer.Actor.Position.X - d.Actor.Position.X, viewer.Actor.Position.Z - d.Actor.Position.Z);
                        yield return (EwExMakeCast(rule, d, StormbloodUltimateCatalog.UcobCauterizeRect, d.Actor.Position, rot, default), false, false);
                    }
                }
                break;
            case "P3EarthShaker" when UcobBahamut() is { Destroyed: false, Actor.Dead: false } esBaha:
                if (ucobEarthShakerCurrent.Any(t => ReferenceEquals(t, viewer)))
                {
                    var rot = SbExAngleFromDirection(viewer.Actor.Position.X - esBaha.Actor.Position.X, viewer.Actor.Position.Z - esBaha.Actor.Position.Z);
                    yield return (EwExMakeCast(rule, esBaha, StormbloodUltimateCatalog.UcobEarthShakerCone, esBaha.Actor.Position, rot, default), false, false);
                }
                break;
            case "P3TempestWing":
                foreach (var (tp, _) in ucobTempestTethers)
                    if (ReferenceEquals(tp, viewer))
                        yield return (EwExMakeCast(rule, tp, new CircleTemplate(5f), tp.Actor.Position, 0f, ucobTempestAct), false, false);
                break;
            case "P3MegaflareTower":
                foreach (var (c, s) in DtSavTowerOutlines(viewer, rule, ucobMegaflareTowers)) yield return (c, s, false);
                break;
            case "P3HeavensfallTowers":
                foreach (var (c, s) in DtSavTowerOutlines(viewer, rule, ucobHeavensfallTowers)) yield return (c, s, false);
                break;
            case "P3GrandOctet":
                if (UcobGrandOctetCasts == 0 && ucobGrandOctetAoes.Count <= 1 && ucobGrandOctetSafeSpot != default)
                    yield return (EwExMakeCast(rule, viewer, new CircleTemplate(1f), ucobGrandOctetSafeSpot, 0f, default), true, false);
                if (vSlot is >= 0 and < 8)
                {
                    var order = ucobGrandOctetBaitOrder[vSlot];
                    if (order >= UcobGrandOctetNextBaitOrder && order <= ucobGrandOctetCasters.Count)
                    {
                        var src = ucobGrandOctetCasters[order - 1];
                        var shape = order switch
                        {
                            1 or 8 => StormbloodUltimateCatalog.UcobTwistingDiveRect,
                            7 => StormbloodUltimateCatalog.UcobMegaflareDiveRect,
                            _ => StormbloodUltimateCatalog.UcobCauterizeRect,
                        };
                        var rot = SbExAngleFromDirection(viewer.Actor.Position.X - src.Actor.Position.X, viewer.Actor.Position.Z - src.Actor.Position.Z);
                        yield return (EwExMakeCast(rule, src, shape, src.Actor.Position, rot, default), false, false);
                    }
                }
                break;
            case "P5AhkMorn":
                foreach (var (c, s) in DtSavSharedTbOutlines(viewer, rule, ucobAhkMornState, 4f)) yield return (c, s, false);
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool NoColor)> UcobForegroundLines(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule) || rule.Component != "P3TempestWing") yield break;
        foreach (var (tp, enemy) in ucobTempestTethers)
        {
            var isTank = AlthykTank(tp);
            yield return (enemy.Actor.Position, tp.Actor.Position, isTank, !isTank);
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> UcobMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule) || rule.Component is not ("P2Heavensfall" or "P3SeventhUmbralEra"))
            yield break;
        var to = UwuKbPoint(viewer.Actor.Position, StormbloodUltimateCatalog.UCOBCenter, 11f);
        if (to != viewer.Actor.Position) yield return (viewer.Actor.Position, to, false);
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool ObjectColor, bool ImportantCyan)> UcobImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "Hatch" when ucobHatchActive:
                foreach (var (slot, p) in SbExLivingParty(true))
                    if (slot is >= 0 and < 64 && (ucobHatchTargetsMask & (1UL << slot)) != 0)
                        yield return (p, true, false, false);
                break;
            case "P1Fireball":
                foreach (var s in ucobP1FireballStacks) if (!s.Target.Destroyed) yield return (s.Target, false, false, true);
                break;
            case "P3HeavensfallFireball":
                foreach (var s in ucobHeavensfallFireballStacks) if (!s.Target.Destroyed) yield return (s.Target, false, false, true);
                break;
            case "P2MeteorStream":
                foreach (var s in ucobMeteorSpreads) if (!s.Target.Destroyed) yield return (s.Target, true, false, false);
                break;
            case "QuoteThermionicBeam":
                foreach (var s in ucobQuoteBeamStacks) if (!s.Target.Destroyed) yield return (s.Target, false, false, true);
                break;
            case "QuoteRavenDive":
                foreach (var s in ucobQuoteRavenSpreads) if (!s.Target.Destroyed) yield return (s.Target, true, false, false);
                break;
            case "QuoteMeteorStream":
                foreach (var s in ucobQuoteMeteorSpreads) if (!s.Target.Destroyed) yield return (s.Target, true, false, false);
                break;
            case "P2BahamutsFavorFireball":
                foreach (var s in ucobFavorFireballStacks) if (!s.Target.Destroyed) yield return (s.Target, false, false, true);
                break;
            case "P2BahamutsFavorChainLightning":
                foreach (var s in ucobChainSpreads) if (!s.Target.Destroyed) yield return (s.Target, true, false, false);
                break;
            case "P3MegaflareSpreadStack":
                foreach (var s in ucobMegaSpreadStacks) if (!s.Target.Destroyed) yield return (s.Target, false, false, true);
                foreach (var s in ucobMegaSpreads) if (!s.Target.Destroyed) yield return (s.Target, true, false, false);
                break;
            case "P3ThermionicBeam":
                foreach (var s in ucobP3ThermionicStacks) if (!s.Target.Destroyed) yield return (s.Target, false, false, true);
                break;
            case "P3MegaflareStack":
                foreach (var s in ucobMegaflareSingleStacks) if (!s.Target.Destroyed) yield return (s.Target, false, false, true);
                break;
            case "P5MornAfah":
                foreach (var s in ucobMornAfahStacks) if (!s.Target.Destroyed) yield return (s.Target, false, false, true);
                break;
            case "P5Enrage":
                foreach (var s in ucobP5EnrageSpreads) if (!s.Target.Destroyed) yield return (s.Target, true, false, false);
                break;
            case "P2HeavensfallDalamudDive" when ucobHeavensfallDalamudShown && ucobHeavensfallDalamudTarget != null && !ucobHeavensfallDalamudTarget.Actor.Dead:
                yield return (ucobHeavensfallDalamudTarget, false, false, false);
                break;
            case "QuoteDalamudDive" when ucobQuoteDalamudTarget != null && !ucobQuoteDalamudTarget.Actor.Dead:
                yield return (ucobQuoteDalamudTarget, false, false, false);
                break;
            case "P3EarthShaker" when UcobBahamut() is { Destroyed: false, Actor.Dead: false }:
                foreach (var t in ucobEarthShakerCurrent)
                    yield return (t, false, false, false);
                break;
            case "P3TempestWing":
                var viewerIsTank = AlthykTank(viewer);
                foreach (var (slot, p) in SbExLivingParty(true))
                {
                    if (slot is < 0 or >= 64) continue;
                    if ((ucobTempestTetheredPlayers & (1UL << slot)) != 0)
                        yield return (p, true, false, false);
                    else if (viewerIsTank && (ucobTempestInAnyAoe & (1UL << slot)) != 0)
                        yield return (p, false, false, false);
                }
                break;
            case "P5AhkMorn" when ucobAhkMornState.Target != null:
                yield return (ucobAhkMornState.Target, false, false, false);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool IsDanger)> UcobDrawActors()
    {
        if (UcobTwintania() is { } twin) yield return (twin, false, true);
        if (UcobNael() is { } nael) yield return (nael, false, true);
        if (UcobBahamut() is { } baha) yield return (baha, false, true);

        if (SbUltHas("P3QuickmarchTrio") && ucobQuickmarchRelNorth != null)
            yield return (ucobQuickmarchRelNorth, true, false);
        if (SbUltHas("P3BlackfireTrio") && ucobBlackfireNael != null)
            yield return (ucobBlackfireNael, true, false);
        if (SbUltHas("P3HeavensfallTrio") && ucobHeavensfallNael != null)
            yield return (ucobHeavensfallNael, true, false);

        var viewer = SourcePlayerId != 0 ? Actors.GetValueOrDefault(SourcePlayerId) : null;
        var vSlot = viewer != null ? SbExSlot(viewer) : -1;
        if (vSlot is >= 0 and < 8)
        {
            if (SbUltHas("P2Cauterize") && ucobCauterizeBaitOrder[vSlot] >= UcobCauterizeNextBaitOrder && ucobCauterizeDragons.Count == 5)
            {
                IEnumerable<BozjaActor> dragons = ucobCauterizeBaitOrder[vSlot] switch
                {
                    1 => [ucobCauterizeDragons[0].Actor, ucobCauterizeDragons[1].Actor],
                    2 => [ucobCauterizeDragons[2].Actor],
                    3 => [ucobCauterizeDragons[3].Actor, ucobCauterizeDragons[4].Actor],
                    _ => [],
                };
                foreach (var d in dragons) yield return (d, true, false);
            }
            if (SbUltHas("P3GrandOctet"))
            {
                var order = ucobGrandOctetBaitOrder[vSlot];
                if (order >= UcobGrandOctetNextBaitOrder && order <= ucobGrandOctetCasters.Count)
                    yield return (ucobGrandOctetCasters[order - 1], true, false);
            }
        }
    }

    private IEnumerable<BozjaHint> UcobHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var vSlot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P1Plummet":
                foreach (var h in EwUnCleaveHints(viewer, 0x1FDFu, StormbloodUltimateCatalog.UcobPlummetCone)) yield return h;
                break;
            case "P3FlareBreath":
                foreach (var h in EwUnCleaveHints(viewer, 0x1FE8u, StormbloodUltimateCatalog.UcobFlareBreathCone)) yield return h;
                break;
            case "P1DeathSentence" when ucobDeathSentenceCaster != null && ucobDeathSentenceCaster.Actor.TargetId == ucobDeathSentenceTarget:
                if (viewer.Actor.Id == ucobDeathSentenceTarget) yield return new("Pass aggro!", true);
                else if (AlthykTank(viewer)) yield return new("Taunt!", true);
                break;
            case "P2Ravensbeak" when ucobRavensbeakCaster != null && ucobRavensbeakCaster.Actor.TargetId == ucobRavensbeakTarget:
                if (viewer.Actor.Id == ucobRavensbeakTarget) yield return new("Pass aggro!", true);
                else if (AlthykTank(viewer)) yield return new("Taunt!", true);
                break;
            case "P1Fireball":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ucobP1FireballStacks, [])) yield return h;
                break;
            case "P3HeavensfallFireball":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ucobHeavensfallFireballStacks, [])) yield return h;
                break;
            case "P2MeteorStream":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ucobMeteorSpreads)) yield return h;
                break;
            case "QuoteThermionicBeam":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ucobQuoteBeamStacks, [])) yield return h;
                break;
            case "QuoteRavenDive":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ucobQuoteRavenSpreads)) yield return h;
                break;
            case "QuoteMeteorStream":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ucobQuoteMeteorSpreads)) yield return h;
                break;
            case "P2BahamutsFavorFireball":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ucobFavorFireballStacks, [])) yield return h;
                break;
            case "P2BahamutsFavorChainLightning":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ucobChainSpreads)) yield return h;
                break;
            case "P3MegaflareSpreadStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ucobMegaSpreadStacks, ucobMegaSpreads)) yield return h;
                break;
            case "P3ThermionicBeam":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ucobP3ThermionicStacks, [])) yield return h;
                break;
            case "P3MegaflareStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ucobMegaflareSingleStacks, [])) yield return h;
                break;
            case "P5MornAfah":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ucobMornAfahStacks, [])) yield return h;
                break;
            case "P5Enrage":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ucobP5EnrageSpreads)) yield return h;
                break;
            case "Hatch" when ucobHatchActive:
                var inNl = Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x1E88FFu && SbExInCircle(viewer.Actor.Position, a.Actor.Position, 2f));
                if (vSlot is >= 0 and < 64 && (ucobHatchTargetsMask & (1UL << vSlot)) != 0)
                    yield return new("Go to neurolink!", !inNl);
                else if (inNl)
                    yield return new("GTFO from neurolink!", true);
                break;
            case "P3AethericProfusion" when ucobProfusionActive:
                var inProfNl = Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x1E88FFu && SbExInCircle(viewer.Actor.Position, a.Actor.Position, 2f));
                yield return new("Go to neurolink!", !inProfNl);
                break;
            case "P2Heavensfall" or "P3SeventhUmbralEra":
                if (!Arena.Contains(UwuKbPoint(viewer.Actor.Position, StormbloodUltimateCatalog.UCOBCenter, 11f), 0f))
                    yield return new("About to be knocked into danger!", true);
                break;
            case "P2HeavensfallDalamudDive" when ucobHeavensfallDalamudShown && ucobHeavensfallDalamudTarget != null:
                if (ReferenceEquals(ucobHeavensfallDalamudTarget, viewer))
                {
                    if (SbExLivingParty(false).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 5f)))
                        yield return new("Bait away from raid!", true);
                }
                else if (SbExInCircle(viewer.Actor.Position, ucobHeavensfallDalamudTarget.Actor.Position, 5f))
                {
                    yield return new("GTFO from baited aoe!", true);
                }
                break;
            case "QuoteDalamudDive" when ucobQuoteDalamudTarget != null:
                if (ReferenceEquals(ucobQuoteDalamudTarget, viewer))
                {
                    if (SbExLivingParty(false).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 5f)))
                        yield return new("Bait away from raid!", true);
                }
                else if (SbExInCircle(viewer.Actor.Position, ucobQuoteDalamudTarget.Actor.Position, 5f))
                {
                    yield return new("GTFO from baited aoe!", true);
                }
                break;
            case "P2BahamutsFavorDeathstorm":
                var doomOrder = ucobDooms.FindIndex(d => ReferenceEquals(d.Player, viewer));
                if (doomOrder >= 0 && !ucobDooms[doomOrder].Cleansed)
                    yield return new($"Doom {doomOrder + 1}", (ucobDooms[doomOrder].Expiration - Now).TotalSeconds < 3d);
                break;
            case "P2Cauterize":
                if (vSlot is >= 0 and < 8 && ucobCauterizeBaitOrder[vSlot] >= UcobCauterizeNextBaitOrder)
                    yield return new($"Bait {ucobCauterizeBaitOrder[vSlot]}", false);
                break;
            case "P3GrandOctet":
                if (vSlot is >= 0 and < 8 && ucobGrandOctetBaitOrder[vSlot] >= UcobGrandOctetNextBaitOrder)
                    yield return new($"Bait {ucobGrandOctetBaitOrder[vSlot]}", false);
                break;
            case "P3EarthShaker" when UcobBahamut() is { Destroyed: false, Actor.Dead: false } esBaha:
                if (ucobEarthShakerCurrent.Any(t => ReferenceEquals(t, viewer)))
                {
                    var rot = SbExAngleFromDirection(viewer.Actor.Position.X - esBaha.Actor.Position.X, viewer.Actor.Position.Z - esBaha.Actor.Position.Z);
                    var cone = EwExMakeCast(rule, esBaha, StormbloodUltimateCatalog.UcobEarthShakerCone, esBaha.Actor.Position, rot, default);
                    if (SbExLivingParty(false).Any(p => !ReferenceEquals(p.Actor, viewer) && cone.Contains(p.Actor.Actor.Position)))
                        yield return new("Bait away from raid!", true);
                }
                if (ucobEarthShakerCurrent.Any(t => !ReferenceEquals(t, viewer)
                    && EwExMakeCast(rule, esBaha, StormbloodUltimateCatalog.UcobEarthShakerCone, esBaha.Actor.Position,
                        SbExAngleFromDirection(t.Actor.Position.X - esBaha.Actor.Position.X, t.Actor.Position.Z - esBaha.Actor.Position.Z), default).Contains(viewer.Actor.Position)))
                    yield return new("GTFO from baited aoe!", true);
                break;
            case "P3TempestWing" when ucobTempestTetheredPlayers != 0:
                if (AlthykTank(viewer))
                {
                    if (vSlot < 0 || vSlot >= 64 || (ucobTempestTetheredPlayers & (1UL << vSlot)) == 0)
                        yield return new("Grab the tether!", true);
                    else if (ucobTempestTethers.Any(t => !ReferenceEquals(t.Player, viewer)) && SbExLivingParty(false).Any(p => !ReferenceEquals(p.Actor, viewer)))
                        yield return new("GTFO from raid!", true);
                }
                else
                {
                    if (vSlot is >= 0 and < 64 && (ucobTempestTetheredPlayers & (1UL << vSlot)) != 0)
                        yield return new("Hit by tankbuster", true);
                    if (vSlot is >= 0 and < 64 && (ucobTempestInAnyAoe & (1UL << vSlot)) != 0)
                        yield return new("GTFO from tankbuster!", true);
                }
                break;
            case "P3MegaflareTower":
                foreach (var h in DtSavTowerHints(viewer, ucobMegaflareTowers)) yield return h;
                break;
            case "P3HeavensfallTowers":
                foreach (var h in DtSavTowerHints(viewer, ucobHeavensfallTowers)) yield return h;
                break;
            case "P5AhkMorn":
                foreach (var h in DtSavSharedTbHints(viewer, ucobAhkMornState, 4f)) yield return h;
                break;
        }
    }

    private IEnumerable<string> UcobGlobalHints(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        if (rule.Component == "Quote" && ucobQuotePending.Count > 0)
        {
            var sb = new StringBuilder();
            for (var i = 0; i < ucobQuotePending.Count; ++i)
            {
                var h = ucobQuotePending[i] switch
                {
                    9915u => "Out",
                    9916u => "In",
                    9917u => "Stack",
                    9918u or 9920u => "Spread",
                    9921u => "Tankbuster",
                    _ => "???",
                };
                if (sb.Length > 0) sb.Append(" > ");
                sb.Append(h);
            }
            yield return sb.ToString();
        }
        else if (rule.Component == "P3GrandOctet" && ucobGrandOctetDiveOrder != 0)
        {
            yield return $"Move {(ucobGrandOctetDiveOrder < 0 ? "CW" : "CCW")}";
        }
    }

    private IEnumerable<BozjaZone> UcobNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P1Twister" or "P3Twister" or "Twister" or "P1LiquidHell" or "LiquidHell" or "P2Hypernova"
                or "P2HeavensfallPillar" or "QuoteIronChariotLunarDynamo" or "P2Cauterize"
                or "P3EarthShakerVoidzone" or "P3GrandOctet" or "P5Exaflare":
                foreach (var aoe in UcobVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"sbult/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                            aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "P1Plummet":
                foreach (var z in EwUnCleaveNavigation(viewer, rule, 0x1FDFu, StormbloodUltimateCatalog.UcobPlummetCone)) yield return z;
                break;
            case "P3FlareBreath":
                foreach (var z in EwUnCleaveNavigation(viewer, rule, 0x1FE8u, StormbloodUltimateCatalog.UcobFlareBreathCone)) yield return z;
                break;
            case "P1Fireball":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ucobP1FireballStacks, [])) yield return z;
                break;
            case "P3HeavensfallFireball":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ucobHeavensfallFireballStacks, [])) yield return z;
                break;
            case "P2MeteorStream":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ucobMeteorSpreads)) yield return z;
                break;
            case "QuoteThermionicBeam":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ucobQuoteBeamStacks, [])) yield return z;
                break;
            case "QuoteRavenDive":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ucobQuoteRavenSpreads)) yield return z;
                break;
            case "QuoteMeteorStream":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ucobQuoteMeteorSpreads)) yield return z;
                break;
            case "P2BahamutsFavorFireball":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ucobFavorFireballStacks, [])) yield return z;
                break;
            case "P2BahamutsFavorChainLightning":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ucobChainSpreads)) yield return z;
                break;
            case "P3MegaflareSpreadStack":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ucobMegaSpreadStacks, ucobMegaSpreads)) yield return z;
                break;
            case "P3ThermionicBeam":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ucobP3ThermionicStacks, [])) yield return z;
                break;
            case "P3MegaflareStack":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ucobMegaflareSingleStacks, [])) yield return z;
                break;
            case "P5MornAfah":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ucobMornAfahStacks, [])) yield return z;
                break;
            case "P5Enrage":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ucobP5EnrageSpreads)) yield return z;
                break;
            case "P2HeavensfallDalamudDive" when ucobHeavensfallDalamudShown && ucobHeavensfallDalamudTarget != null && !ucobHeavensfallDalamudTarget.Actor.Dead && !ReferenceEquals(ucobHeavensfallDalamudTarget, viewer):
                yield return new("ucob/p2dalamud", rule.Component, default, StormbloodUltimateCatalog.UcobDalamudDiveCircle, ucobHeavensfallDalamudTarget.Actor.Position, 0f);
                break;
            case "QuoteDalamudDive" when ucobQuoteDalamudTarget != null && !ucobQuoteDalamudTarget.Actor.Dead && !ReferenceEquals(ucobQuoteDalamudTarget, viewer):
                yield return new("ucob/quotedalamud", rule.Component, default, StormbloodUltimateCatalog.UcobDalamudDiveCircle, ucobQuoteDalamudTarget.Actor.Position, 0f);
                break;
            case "P3EarthShaker" when UcobBahamut() is { Destroyed: false, Actor.Dead: false } esBaha:
                for (var i = 0; i < ucobEarthShakerCurrent.Count; ++i)
                {
                    var t = ucobEarthShakerCurrent[i];
                    if (!ReferenceEquals(t, viewer))
                    {
                        var rot = SbExAngleFromDirection(t.Actor.Position.X - esBaha.Actor.Position.X, t.Actor.Position.Z - esBaha.Actor.Position.Z);
                        yield return new($"ucob/es/other/{i}", rule.Component, default, StormbloodUltimateCatalog.UcobEarthShakerCone, esBaha.Actor.Position, rot);
                    }
                    else
                    {
                        var j = 0;
                        foreach (var (_, p) in SbExLivingParty(false))
                        {
                            if (ReferenceEquals(p, viewer)) continue;
                            var rot = SbExAngleFromDirection(p.Actor.Position.X - esBaha.Actor.Position.X, p.Actor.Position.Z - esBaha.Actor.Position.Z);
                            yield return new($"ucob/es/self/{j++}", rule.Component, default, new FanTemplate(100f, MathF.PI * 0.5f), esBaha.Actor.Position, rot);
                        }
                    }
                }
                break;
            case "P3TempestWing" when ucobTempestTetheredPlayers != 0:
                for (var i = 0; i < ucobTempestTethers.Count; ++i)
                {
                    var tp = ucobTempestTethers[i].Player;
                    if (!ReferenceEquals(tp, viewer))
                        yield return new($"ucob/tw/other/{i}", rule.Component, ucobTempestAct, new CircleTemplate(5f), tp.Actor.Position, 0f);
                    else if (AlthykTank(tp))
                    {
                        var j = 0;
                        foreach (var (_, p) in SbExLivingParty(false))
                            if (!ReferenceEquals(p, tp))
                                yield return new($"ucob/tw/self/{j++}", rule.Component, ucobTempestAct, new CircleTemplate(5f), p.Actor.Position, 0f);
                    }
                }
                break;
            case "P3MegaflareTower":
                foreach (var z in DtSavTowerNavigation(viewer, rule, ucobMegaflareTowers, "ucob/mftower")) yield return z;
                break;
            case "P3HeavensfallTowers":
                foreach (var z in DtSavTowerNavigation(viewer, rule, ucobHeavensfallTowers, "ucob/hftower")) yield return z;
                break;
            case "P5AhkMorn":
                foreach (var z in DtSavSharedTbNavigation(viewer, rule, ucobAhkMornState, 4f, "ucob/ahkmorn")) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> UcobDamage(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P1Fireball":
                foreach (var d in EwExUniformStackSpreadDamage(ucobP1FireballStacks, [])) yield return d;
                break;
            case "P3HeavensfallFireball":
                foreach (var d in EwExUniformStackSpreadDamage(ucobHeavensfallFireballStacks, [])) yield return d;
                break;
            case "P2MeteorStream":
                foreach (var d in EwExUniformStackSpreadDamage([], ucobMeteorSpreads)) yield return d;
                break;
            case "QuoteThermionicBeam":
                foreach (var d in EwExUniformStackSpreadDamage(ucobQuoteBeamStacks, [])) yield return d;
                break;
            case "QuoteRavenDive":
                foreach (var d in EwExUniformStackSpreadDamage([], ucobQuoteRavenSpreads)) yield return d;
                break;
            case "QuoteMeteorStream":
                foreach (var d in EwExUniformStackSpreadDamage([], ucobQuoteMeteorSpreads)) yield return d;
                break;
            case "P2BahamutsFavorFireball":
                foreach (var d in EwExUniformStackSpreadDamage(ucobFavorFireballStacks, [])) yield return d;
                break;
            case "P2BahamutsFavorChainLightning":
                foreach (var d in EwExUniformStackSpreadDamage([], ucobChainSpreads)) yield return d;
                break;
            case "P3MegaflareSpreadStack":
                foreach (var d in EwExUniformStackSpreadDamage(ucobMegaSpreadStacks, ucobMegaSpreads)) yield return d;
                break;
            case "P3ThermionicBeam":
                foreach (var d in EwExUniformStackSpreadDamage(ucobP3ThermionicStacks, [])) yield return d;
                break;
            case "P3MegaflareStack":
                foreach (var d in EwExUniformStackSpreadDamage(ucobMegaflareSingleStacks, [])) yield return d;
                break;
            case "P5MornAfah":
                foreach (var d in EwExUniformStackSpreadDamage(ucobMornAfahStacks, [])) yield return d;
                break;
            case "P5Enrage":
                foreach (var d in EwExUniformStackSpreadDamage([], ucobP5EnrageSpreads)) yield return d;
                break;
            case "P3MegaflareTower":
                foreach (var d in DtSavTowerDamage(ucobMegaflareTowers)) yield return d;
                break;
            case "P3HeavensfallTowers":
                foreach (var d in DtSavTowerDamage(ucobHeavensfallTowers)) yield return d;
                break;
            case "P5AhkMorn":
                foreach (var d in DtSavSharedTbDamage(ucobAhkMornState)) yield return d;
                break;
        }
    }
}
