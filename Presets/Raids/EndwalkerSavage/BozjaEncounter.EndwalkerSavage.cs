using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsP1SErichthonios => Definition == EndwalkerSavageCatalog.P1SErichthonios;
    internal bool IsP2SHippokampos => Definition == EndwalkerSavageCatalog.P2SHippokampos;
    internal bool IsP3SPhoinix => Definition == EndwalkerSavageCatalog.P3SPhoinix;
    internal bool IsP4S1Hesperos => Definition == EndwalkerSavageCatalog.P4S1Hesperos;
    internal bool IsP4S2Hesperos => Definition == EndwalkerSavageCatalog.P4S2Hesperos;
    internal bool IsP5SProtoCarbuncle => Definition == EndwalkerSavageCatalog.P5SProtoCarbuncle;
    internal bool IsP6SHegemone => Definition == EndwalkerSavageCatalog.P6SHegemone;
    internal bool IsP7SAgdistis => Definition == EndwalkerSavageCatalog.P7SAgdistis;
    internal bool IsP8S1Hephaistos => Definition == EndwalkerSavageCatalog.P8S1Hephaistos;
    internal bool IsP8S2Hephaistos => Definition == EndwalkerSavageCatalog.P8S2Hephaistos;
    internal bool IsP9SKokytos => Definition == EndwalkerSavageCatalog.P9SKokytos;
    internal bool IsP10SPandaemonium => Definition == EndwalkerSavageCatalog.P10SPandaemonium;
    internal bool IsP11SThemis => Definition == EndwalkerSavageCatalog.P11SThemis;
    internal bool IsP12S1Athena => Definition == EndwalkerSavageCatalog.P12S1Athena;
    internal bool IsP12S2PallasAthena => Definition == EndwalkerSavageCatalog.P12S2PallasAthena;
    internal bool IsEndwalkerSavage => IsP1SErichthonios || IsP2SHippokampos || IsP3SPhoinix || IsP4S1Hesperos || IsP4S2Hesperos || IsP5SProtoCarbuncle || IsP6SHegemone || IsP7SAgdistis || IsP8S1Hephaistos || IsP8S2Hephaistos || IsP9SKokytos || IsP10SPandaemonium || IsP11SThemis || IsP12S1Athena || IsP12S2PallasAthena;
    internal bool HasEndwalkerSavageDrawing => IsEndwalkerSavage && !Completed && Primary != null;

    internal BozjaDelubrumTimeline? EndwalkerSavageTimeline { get; private set; }
    private readonly List<BozjaRule> ewSavActiveRules = [];
    private float ewSavSampleRadius;

    private bool EwSavHas(string name) => ewSavActiveRules.Any(r => r.Component == name);
    private BozjaRule? EwSavRule(string name) => Definition.Rules.FirstOrDefault(r => r.Component == name);
    internal int EwSavCount(string name) => name switch
    {
        "Coherence" => p2sCoherenceNumCasts,
        "KampeosHarma" => p2sHarmaNumCasts,
        "OminousBubbling" => p2sBubblingNumCasts,
        "TaintedFlood" => p2sFloodNumCasts,
        "SewageEruption" => p2sEruptionNumCasts,
        "HeatOfCondemnation" => p3sHeatNumCasts,
        "BrightenedFire" => p3sBrightNumCasts,
        "BurningTwister" => p3sBurningTwisterNumCasts,
        "ElegantEvisceration" => p4s1ElegantNumCasts,
        "DemigodDouble" => p4s2DemigodDouble.NumCasts,
        "HeartStake" => p4s2HeartStakeNumCasts,
        "HellsSting" => p4s2HellsStingNumCasts,
        "VenomDrops" => p5sVenomDropsNumCasts,
        "DoubleRushReturn" => p5sDoubleRushReturnNumCasts,
        "VenomousMass" => p5sVenomousMassNumCasts,
        "ToxicCrunch" => p5sToxicCrunchNumCasts,
        "SonicShatter" => p5sSonicShatterNumCasts,
        "DevourBait" => p5sDevourBaitNumCasts,
        "RubyGlow3" => p5sRuby3NumCasts,
        "RubyGlow4" or "RubyGlow6" => p5sRubyRecolorNumCasts,
        "Polyominoid" => p6sPolyNumCasts,
        "UnholyDarkness" => p6sUnholyFinished,
        "Exocleaver" => p6sExoNumCasts,
        "PathogenicCells" => p6sPathoNumCasts,
        "Transmission" => p6sTransNumCasts,
        "DarkAshes" => p6sDarkAshesFinished,
        "PteraIxou" => p6sPteraNumCasts,
        "DarkSphere" => p6sDarkSphereFinished,
        "BoughOfAttisBack" => p7sBoughBackNumCasts,
        "BoughOfAttisFront" => p7sBoughFrontNumCasts,
        "BoughOfAttisSide" => p7sBoughSideNumCasts,
        "WindsHoly" => p7sWindsNumCasts,
        "HemitheosAeroKnockback1" => p7sKb1NumCasts,
        "HemitheosAeroKnockback2" => p7sKb2NumCasts,
        "HemitheosGlareMine" => p7sGlareMineNumCasts,
        "ForbiddenFruit1" or "ForbiddenFruit2" or "ForbiddenFruit3" or "ForbiddenFruit4" or "ForbiddenFruit5"
            or "ForbiddenFruit6" or "ForbiddenFruit7" or "ForbiddenFruit8" or "ForbiddenFruit9" or "ForbiddenFruit10"
            => p7sFfNumCasts,
        "VolcanicTorches" => p8s1VolcanicNumCasts,
        "AbyssalFires" => p8s1AbyssalNumCasts,
        "CthonicVent" => p8s1VentNumCasts,
        "Flameviper" => p8s1FlameviperNumCasts,
        "Footprint" => p8s1FootprintNumCasts,
        "RearingRampageSecond" => p8s1RearingSecondNumCasts,
        "RearingRampageLast" => p8s1RearingLastNumCasts,
        "SnakingKick" => p8s1SnakingKickNumCasts,
        "QuadrupedalImpact" => p8s1ImpactNumCasts,
        "QuadrupedalCrush" => p8s1CrushNumCasts,
        "TyrantsUnholyDarkness" => p8s2TyrantsNumCasts,
        "EndOfDays" => p8s2EndOfDaysNumCasts,
        "GluttonysAugur" => p9sGluttonysNumCasts,
        "SoulSurge" => p9sSoulSurgeNumCasts,
        "BeastlyFury" => p9sBeastlyFuryNumCasts,
        "DualityOfDeath" => p9sDualityNumCasts,
        "DualspellIce" => p9sDualIceNumCasts,
        "ArchaicRockbreakerShockwave" => p9sRockKbNumCasts,
        "ArchaicRockbreakerLine" => p9sRockLineNumCasts,
        "ArchaicRockbreakerCombination" => p9sCombNumCasts,
        "LevinstrikeSummoningIcemeld" => p9sIcemeldNumCasts,
        "LevinstrikeSummoningFiremeld" => p9sFiremeldNumCasts,
        "LevinstrikeSummoningShock" => p9sShockNumCasts,
        "CometImpact" => p9sCometImpactNumCasts,
        "CometBurst" => p9sBurstNumCasts,
        "BeastlyBile" => p9sBeastlyBileNumCasts,
        "Thunderbolt" => p9sThunderboltNumCasts,
        "EclipticMeteor" => p9sMeteorNumCasts,
        "ChimericSuccession" => p9sChimericNumCasts,
        "SoulGrasp" => p10sSoulGrasp.NumCasts,
        "DividingWings" => p10sDividingNumCasts,
        "EntanglingWebAOE" => p10sEntanglingWebNumCasts,
        "Imprisonment" => p10sImprisonmentNumCasts,
        "PandaemoniacPillars" => p10sPillarsNumCasts,
        "WickedStep" => p10sWickedNumCasts,
        "PandaemoniacRay" => p10sRayNumCasts,
        "JadePassage" => p10sJadeNumCasts,
        "Touchdown" => p10sTouchdownNumCasts,
        "Turrets" => p10sTurretsNumCasts,
        "PandaemoniacMeltdown" => p10sMeltdownNumCasts,
        "HarrowingHell" => p10sHarrowingNumCasts,
        "PartedPlumes" => p10sPlumesNumCasts,
        "Dike" => p11sDikeNumCasts,
        "Styx" => p11sStyxNumCasts,
        "JuryOverrulingProtean" => p11sProteanNumCasts,
        "DarkPerimeterClone" => p11sDarkPerimeterCloneNumCasts,
        "DivisiveOverruling" => p11sDivisiveNumCasts,
        "ArcaneRevelation" => p11sArcaneNumCasts,
        "DismissalOverruling" => p11sDismissalNumCasts,
        "Lightstream" => p11sLightstreamNumCasts,
        "DarkCurrent" => p11sDarkCurrentNumCasts,
        "HeartOfJudgment" => p11sJudgmentNumCasts,
        "Glaukopis" => p12s1GlaukopisNumCasts,
        "WhiteFlame" => p12s1WhiteFlameNumCasts,
        "TrinityOfSouls" => p12s1TrinityNumCasts,
        "EngravementOfSoulsTethers" => p12s1TetherNumCasts,
        "EngravementOfSoulsTowers" => p12s1TowersNumCasts,
        "RayOfLight" => p12s1RayOfLightNumCasts,
        "SuperchainTheory1" or "SuperchainTheory2A" or "SuperchainTheory2B" => p12s1SuperchainNumCasts,
        "EngravementOfSouls2Lines" => p12s1Engrav2LinesNumCasts,
        "EngrameventOfSouls2Spread" => p12s1Engrav2SpreadNumCasts,
        "Dialogos" => p12s1DialogosNumCasts,
        "EngravementOfSouls3Hints" => p12s1TowersNumCasts,
        "UnnaturalEnchainment" => p12s1EnchainNumCasts,
        "TheosCrossSaltire" => p12s1CrossSaltireNumCasts,
        "UltimaBlade" => p12s1UltimaBladeNumCasts,
        "PalladionShockwave" => p12s1PalladionShockNumCasts,
        "PalladionDestroyPlatforms" => p12s1PalladionDestroyNumCasts,
        "Parthenos" => p12s1ParthenosNumCasts,
        "PalladianGrasp" => p12s2PalladianNumCasts,
        "MissingLink" => p12s2MissingLinkNumCasts,
        "UltimaRay" => p12s2UltimaRayNumCasts,
        "DemiParhelion" => p12s2DemiParhelionNumCasts,
        "Geocentrism" => p12s2GeoNumCasts,
        "UltimaBlow" => p12s2UltimaBlowNumCasts,
        "Implode" => p12s2ImplodeNumCasts,
        "PalladianRayBait" => p12s2RayBaitNumCasts,
        "PalladianRayAOE" => p12s2RayAoeNumCasts,
        "EkpyrosisProximityH" => p12s2EkpyrosisProxHNumCasts,
        "EkpyrosisProximityV" => p12s2EkpyrosisProxVNumCasts,
        "EkpyrosisExaflare" => p12s2EkpyrosisExaNumCasts,
        "Pangenesis" => p12s2PangNumCasts,
        "FactorIn" => p12s2FactorNumCasts,
        _ => 0,
    };

    private void BeginEndwalkerSavage()
    {
        ClearEndwalkerSavageStateOnly();
        EndwalkerSavageTimeline = new(this);
        EndwalkerSavageTimeline.Begin();
    }

    private void ClearEndwalkerSavage()
    {
        EndwalkerSavageTimeline?.Stop();
        EndwalkerSavageTimeline = null;
        ClearEndwalkerSavageStateOnly();
    }

    private void ClearEndwalkerSavageStateOnly()
    {
        ewSavActiveRules.Clear();
        Arena = Definition.Arena;
        Center = Definition.Center;
        ewSavSampleRadius = Definition.SampleRadius;
        Casts.Clear();
        ResetAllStacks();
        ClearP1S();
        ClearP2S();
        ClearP3S();
        ClearP4S1();
        ClearP4S2();
        ClearP5S();
        ClearP6S();
        ClearP7S();
        ClearP8S1();
        ClearP8S2();
        ClearP9S();
        ClearP10S();
        ClearP11S();
        ClearP12S1();
        ClearP12S2();
    }

    internal void ActivateEndwalkerSavageRule(string name)
    {
        DeactivateEndwalkerSavageRule(name);
        var rule = EwSavRule(name);
        if (rule == null) return;
        ClearEndwalkerSavageComponent(name);
        ewSavActiveRules.Add(rule);
        ReplayEndwalkerSavageRule(rule);
    }

    internal void DeactivateEndwalkerSavageRule(string name)
    {
        var rule = ewSavActiveRules.FirstOrDefault(r => r.Component == name);
        if (rule == null) return;
        ewSavActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ResetStacks(rule);
        ClearEndwalkerSavageComponent(name);
    }

    private void ClearEndwalkerSavageComponent(string name)
    {
        if (IsP1SErichthonios) ClearP1SRule(name);
        else if (IsP2SHippokampos) ClearP2SRule(name);
        else if (IsP3SPhoinix) ClearP3SRule(name);
        else if (IsP4S1Hesperos) ClearP4S1Rule(name);
        else if (IsP4S2Hesperos) ClearP4S2Rule(name);
        else if (IsP5SProtoCarbuncle) ClearP5SRule(name);
        else if (IsP6SHegemone) ClearP6SRule(name);
        else if (IsP7SAgdistis) ClearP7SRule(name);
        else if (IsP8S1Hephaistos) ClearP8S1Rule(name);
        else if (IsP8S2Hephaistos) ClearP8S2Rule(name);
        else if (IsP9SKokytos) ClearP9SRule(name);
        else if (IsP10SPandaemonium) ClearP10SRule(name);
        else if (IsP11SThemis) ClearP11SRule(name);
        else if (IsP12S1Athena) ClearP12S1Rule(name);
        else if (IsP12S2PallasAthena) ClearP12S2Rule(name);
    }

    private void ReplayEndwalkerSavageRule(BozjaRule rule)
    {
        if (IsP7SAgdistis) P7SOnRuleAdded(rule);
        else if (IsP8S1Hephaistos) P8S1OnRuleAdded(rule);
        else if (IsP8S2Hephaistos) P8S2OnRuleAdded(rule);
        else if (IsP9SKokytos) P9SOnRuleAdded(rule);
        else if (IsP10SPandaemonium) P10SOnRuleAdded(rule);
        else if (IsP11SThemis) P11SOnRuleAdded(rule);
        else if (IsP12S1Athena) P12S1OnRuleAdded(rule);
        else if (IsP12S2PallasAthena) P12S2OnRuleAdded(rule);
        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null && rule.Actions.Contains(actor.Cast.ActionId))
                Start(actor, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ObserveEndwalkerSavageStatus(actor, status, true, rule);
            if (actor.ObservedTether.Target != 0)
                ObserveEndwalkerSavageTether(actor, actor.ObservedTether, false, rule);
        }
        if (IsP1SErichthonios) ReplayP1SRule(rule);
        else if (IsP2SHippokampos) ReplayP2SRule(rule);
        else if (IsP3SPhoinix) ReplayP3SRule(rule);
        else if (IsP4S1Hesperos) ReplayP4S1Rule(rule);
        else if (IsP4S2Hesperos) ReplayP4S2Rule(rule);
        else if (IsP5SProtoCarbuncle) ReplayP5SRule(rule);
        else if (IsP6SHegemone) ReplayP6SRule(rule);
        else if (IsP7SAgdistis) ReplayP7SRule(rule);
        else if (IsP8S1Hephaistos) ReplayP8S1Rule(rule);
        else if (IsP8S2Hephaistos) ReplayP8S2Rule(rule);
        else if (IsP9SKokytos) ReplayP9SRule(rule);
        else if (IsP10SPandaemonium) ReplayP10SRule(rule);
        else if (IsP12S1Athena) ReplayP12S1Rule(rule);
        else if (IsP12S2PallasAthena) ReplayP12S2Rule(rule);
    }

    private void UpdateEndwalkerSavage()
    {
        if (!IsEndwalkerSavage) return;
        if (Primary == null || Primary.Destroyed
            || (!(IsP8S1Hephaistos || IsP12S1Athena) && Primary.Actor.Dead)
            || (IsP4S1Hesperos && !Primary.Actor.Targetable)
            || (IsP12S1Athena && Primary.Actor.Hp <= 1 && !Primary.Actor.Targetable))
        {
            EndwalkerSavageTimeline?.Stop();
            Active = false;
            Completed = true;
            return;
        }
        EndwalkerSavageTimeline?.Update();
        if (IsP1SErichthonios) UpdateP1S();
        else if (IsP2SHippokampos) UpdateP2S();
        else if (IsP3SPhoinix) UpdateP3S();
        else if (IsP4S1Hesperos) UpdateP4S1();
        else if (IsP4S2Hesperos) UpdateP4S2();
        else if (IsP6SHegemone) UpdateP6S();
        else if (IsP7SAgdistis) UpdateP7S();
        else if (IsP8S1Hephaistos) UpdateP8S1();
        else if (IsP8S2Hephaistos) UpdateP8S2();
        else if (IsP9SKokytos) UpdateP9S();
        else if (IsP10SPandaemonium) UpdateP10S();
        else if (IsP12S1Athena) UpdateP12S1();
        else if (IsP12S2PallasAthena) UpdateP12S2();
    }

    private void ObserveEndwalkerSavageMapEffect(byte index, uint state)
    {
        if (!IsEndwalkerSavage || !Active) return;
        if (IsP1SErichthonios) P1SMapEffect(index, state);
        else if (IsP2SHippokampos) P2SMapEffect(index, state);
        else if (IsP3SPhoinix) P3SMapEffect(index, state);
        else if (IsP4S1Hesperos) P4S1MapEffect(index, state);
        else if (IsP5SProtoCarbuncle) P5SMapEffect(index, state);
        else if (IsP6SHegemone) P6SMapEffect(index, state);
        else if (IsP7SAgdistis) P7SMapEffect(index, state);
        else if (IsP8S2Hephaistos) P8S2MapEffect(index, state);
        else if (IsP9SKokytos) P9SMapEffect(index, state);
        else if (IsP10SPandaemonium) P10SMapEffect(index, state);
        else if (IsP11SThemis) P11SMapEffect(index, state);
        else if (IsP12S2PallasAthena) P12S2MapEffect(index, state);
    }

    private void ObserveEndwalkerSavageActionTimeline(BozjaActor actor, ushort id)
    {
        if (!IsEndwalkerSavage || !Active) return;
        if (IsP7SAgdistis) P7SActionTimeline(actor, id);
        else if (IsP8S1Hephaistos) P8S1ActionTimeline(actor, id);
        else if (IsP8S2Hephaistos) P8S2ActionTimeline(actor, id);
        else if (IsP11SThemis) P11SActionTimeline(actor, id);
        else if (IsP12S1Athena) P12S1ActionTimeline(actor, id);
    }

    private void ObserveEndwalkerSavageEAnim(ulong source, uint state)
    {
        if (!IsEndwalkerSavage || !Active) return;
        if (IsP5SProtoCarbuncle) P5SEAnim(source, state);
    }

    private void ObserveEndwalkerSavageStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!IsEndwalkerSavage || !Active) return;
        if (IsP1SErichthonios) P1SStatus(actor, status, gain, onlyRule);
        else if (IsP2SHippokampos) P2SStatus(actor, status, gain, onlyRule);
        else if (IsP4S1Hesperos) P4S1Status(actor, status, gain, onlyRule);
        else if (IsP4S2Hesperos) P4S2Status(actor, status, gain, onlyRule);
        else if (IsP6SHegemone) P6SStatus(actor, status, gain, onlyRule);
        else if (IsP7SAgdistis) P7SStatus(actor, status, gain, onlyRule);
        else if (IsP8S1Hephaistos) P8S1Status(actor, status, gain, onlyRule);
        else if (IsP8S2Hephaistos) P8S2Status(actor, status, gain, onlyRule);
        else if (IsP10SPandaemonium) P10SStatus(actor, status, gain, onlyRule);
        else if (IsP12S1Athena) P12S1Status(actor, status, gain, onlyRule);
        else if (IsP12S2PallasAthena) P12S2Status(actor, status, gain, onlyRule);
    }

    private void ObserveEndwalkerSavageIcon(BozjaActor actor, uint icon)
    {
        if (!IsEndwalkerSavage || !Active) return;
        if (IsP2SHippokampos) P2SIcon(actor, icon);
        else if (IsP3SPhoinix) P3SIcon(actor, icon);
        else if (IsP4S2Hesperos) P4S2Icon(actor, icon);
        else if (IsP6SHegemone) P6SIcon(actor, icon);
        else if (IsP9SKokytos) P9SIcon(actor, icon);
        else if (IsP10SPandaemonium) P10SIcon(actor, icon);
        else if (IsP11SThemis) P11SIcon(actor, icon);
        else if (IsP12S1Athena) P12S1Icon(actor, icon);
        else if (IsP12S2PallasAthena) P12S2Icon(actor, icon);
    }

    private void ObserveEndwalkerSavageTether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule = null)
    {
        if (!IsEndwalkerSavage || !Active) return;
        if (IsP2SHippokampos && !cancel) P2STether(tether, onlyRule);
        else if (IsP3SPhoinix) P3STether(source, tether, cancel, onlyRule);
        else if (IsP4S2Hesperos) P4S2Tether(source, tether, cancel, onlyRule);
        else if (IsP6SHegemone && !cancel) P6STether(source, tether, onlyRule);
        else if (IsP7SAgdistis && !cancel) P7STether(source, tether, onlyRule);
        else if (IsP8S2Hephaistos && !cancel) P8S2Tether(source, tether, onlyRule);
        else if (IsP10SPandaemonium) P10STether(source, tether, cancel, onlyRule);
        else if (IsP11SThemis && !cancel) P11STether(source, tether, onlyRule);
        else if (IsP12S1Athena) P12S1Tether(source, tether, cancel, onlyRule);
        else if (IsP12S2PallasAthena) P12S2Tether(source, tether, cancel, onlyRule);
    }

    private bool StartEndwalkerSavage(BozjaActor actor, BozjaRule rule)
    {
        if (!IsEndwalkerSavage || actor.Cast is not { } spell || !ewSavActiveRules.Contains(rule))
            return IsEndwalkerSavage;
        if (rule.Kind == BozjaRuleKind.Aoe)
            return false;
        if (IsP1SErichthonios) return StartP1S(actor, rule, spell);
        if (IsP2SHippokampos) return StartP2S(actor, rule, spell);
        if (IsP3SPhoinix) return StartP3S(actor, rule, spell);
        if (IsP4S1Hesperos) return StartP4S1(actor, rule, spell);
        if (IsP4S2Hesperos) return StartP4S2(actor, rule, spell);
        if (IsP5SProtoCarbuncle) return StartP5S(actor, rule, spell);
        if (IsP6SHegemone) return StartP6S(actor, rule, spell);
        if (IsP7SAgdistis) return StartP7S(actor, rule, spell);
        if (IsP8S1Hephaistos) return StartP8S1(actor, rule, spell);
        if (IsP8S2Hephaistos) return StartP8S2(actor, rule, spell);
        if (IsP9SKokytos) return StartP9S(actor, rule, spell);
        if (IsP10SPandaemonium) return StartP10S(actor, rule, spell);
        if (IsP11SThemis) return StartP11S(actor, rule, spell);
        if (IsP12S1Athena) return StartP12S1(actor, rule, spell);
        return StartP12S2(actor, rule, spell);
    }

    private bool FinishEndwalkerSavage(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsEndwalkerSavage || !ewSavActiveRules.Contains(rule))
            return IsEndwalkerSavage;
        if (rule.Kind == BozjaRuleKind.Aoe)
            return false;
        if (IsP1SErichthonios) return FinishP1S(rule, spell);
        if (IsP2SHippokampos) return FinishP2S(actor, rule, spell);
        if (IsP3SPhoinix) return FinishP3S(actor, rule, spell);
        if (IsP4S1Hesperos) return FinishP4S1(actor, rule, spell);
        if (IsP4S2Hesperos) return FinishP4S2(rule, spell);
        if (IsP5SProtoCarbuncle) return FinishP5S(actor, rule, spell);
        if (IsP6SHegemone) return FinishP6S(rule, spell);
        if (IsP7SAgdistis) return FinishP7S(actor, rule, spell);
        if (IsP8S1Hephaistos) return FinishP8S1(actor, rule, spell);
        if (IsP8S2Hephaistos) return FinishP8S2(actor, rule, spell);
        if (IsP9SKokytos) return FinishP9S(actor, rule, spell);
        if (IsP10SPandaemonium) return FinishP10S(actor, rule, spell);
        if (IsP11SThemis) return FinishP11S(actor, rule, spell);
        if (IsP12S1Athena) return FinishP12S1(rule, spell);
        return FinishP12S2(rule, spell);
    }

    private void ObserveEndwalkerSavageEffect(BozjaActor caster, uint action, ulong target, Vector3 position, IReadOnlyList<ulong>? targets = null)
    {
        if (!IsEndwalkerSavage || !Active) return;
        if (IsP1SErichthonios) P1SEffect(action);
        else if (IsP2SHippokampos) P2SEffect(action);
        else if (IsP3SPhoinix) P3SEffect(caster, action);
        else if (IsP4S1Hesperos) P4S1Effect(caster, action);
        else if (IsP4S2Hesperos) P4S2Effect(action, target);
        else if (IsP5SProtoCarbuncle) P5SEffect(caster, action, position);
        else if (IsP6SHegemone) P6SEffect(action);
        else if (IsP7SAgdistis) P7SEffect(caster, action);
        else if (IsP8S1Hephaistos) { P8S1Effect(caster, action); P8S1EffectTarget(caster, action, target); }
        else if (IsP8S2Hephaistos) P8S2Effect(caster, action, target);
        else if (IsP9SKokytos) P9SEffect(caster, action, target, position, targets);
        else if (IsP10SPandaemonium) P10SEffect(action, target);
        else if (IsP11SThemis) P11SEffect(action);
        else if (IsP12S1Athena) P12S1Effect(caster, action, target, position, targets);
        else if (IsP12S2PallasAthena) P12S2Effect(caster, action, targets);
    }

    private IEnumerable<BozjaAoe> EndwalkerSavageVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsEndwalkerSavage || viewer == null || !ewSavActiveRules.Contains(rule))
            return [];
        if (IsP1SErichthonios) return P1SVisible(viewer, rule);
        if (IsP2SHippokampos) return P2SVisible(viewer, rule);
        if (IsP3SPhoinix) return P3SVisible(viewer, rule);
        if (IsP4S1Hesperos) return P4S1Visible(rule);
        if (IsP4S2Hesperos) return P4S2Visible(viewer, rule);
        if (IsP5SProtoCarbuncle) return P5SVisible(rule);
        if (IsP6SHegemone) return P6SVisible(viewer, rule);
        if (IsP7SAgdistis) return P7SVisible(rule);
        if (IsP8S1Hephaistos) return P8S1Visible(rule);
        if (IsP8S2Hephaistos) return P8S2Visible(rule);
        if (IsP9SKokytos) return P9SVisible(viewer, rule);
        if (IsP10SPandaemonium) return P10SVisible(viewer, rule);
        if (IsP11SThemis) return P11SVisible(viewer, rule);
        if (IsP12S1Athena) return P12S1Visible(viewer, rule);
        return P12S2Visible(viewer, rule);
    }

    private IEnumerable<BozjaHint> EndwalkerSavageHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerSavage || !ewSavActiveRules.Contains(rule))
            return [];
        if (IsP1SErichthonios) return P1SHints(viewer, rule);
        if (IsP2SHippokampos) return P2SHints(viewer, rule);
        if (IsP3SPhoinix) return P3SHints(viewer, rule);
        if (IsP4S1Hesperos) return P4S1Hints(viewer, rule);
        if (IsP4S2Hesperos) return P4S2Hints(viewer, rule);
        if (IsP5SProtoCarbuncle) return P5SHints(viewer, rule);
        if (IsP6SHegemone) return P6SHints(viewer, rule);
        if (IsP7SAgdistis) return P7SHints(viewer, rule);
        if (IsP8S1Hephaistos) return P8S1Hints(viewer, rule);
        if (IsP8S2Hephaistos) return P8S2Hints(viewer, rule);
        if (IsP9SKokytos) return P9SHints(viewer, rule);
        if (IsP10SPandaemonium) return P10SHints(viewer, rule);
        if (IsP11SThemis) return P11SHints(viewer, rule);
        if (IsP12S1Athena) return P12S1Hints(viewer, rule);
        return P12S2Hints(viewer, rule);
    }

    private IEnumerable<string> EndwalkerSavageGlobalHints(BozjaRule rule)
    {
        if (!Active || !IsEndwalkerSavage || !ewSavActiveRules.Contains(rule))
            return [];
        if (IsP1SErichthonios) return P1SGlobalHints(rule);
        if (IsP3SPhoinix) return P3SGlobalHints(rule);
        if (IsP4S1Hesperos) return P4S1GlobalHints(rule);
        if (IsP4S2Hesperos) return P4S2GlobalHints(rule);
        if (IsP5SProtoCarbuncle) return P5SGlobalHints(rule);
        if (IsP8S1Hephaistos) return P8S1GlobalHints(rule);
        if (IsP8S2Hephaistos) return P8S2GlobalHints(rule);
        if (IsP9SKokytos) return P9SGlobalHints(rule);
        if (IsP10SPandaemonium) return P10SGlobalHints(rule);
        if (IsP12S1Athena) return P12S1GlobalHints(rule);
        return [];
    }

    private IEnumerable<BozjaZone> EndwalkerSavageNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerSavage || !ewSavActiveRules.Contains(rule))
            return [];
        if (IsP2SHippokampos) return P2SNavigation(viewer, rule);
        if (IsP3SPhoinix) return P3SNavigation(viewer, rule);
        if (IsP4S2Hesperos) return P4S2Navigation(viewer, rule);
        if (IsP5SProtoCarbuncle) return P5SNavigation(rule);
        if (IsP6SHegemone) return P6SNavigation(viewer, rule);
        if (IsP7SAgdistis) return P7SNavigation(viewer, rule);
        if (IsP8S1Hephaistos) return P8S1Navigation(viewer, rule);
        if (IsP8S2Hephaistos) return P8S2Navigation(viewer, rule);
        if (IsP9SKokytos) return P9SNavigation(viewer, rule);
        if (IsP10SPandaemonium) return P10SNavigation(viewer, rule);
        if (IsP11SThemis) return P11SNavigation(viewer, rule);
        if (IsP12S1Athena) return P12S1Navigation(viewer, rule);
        if (IsP12S2PallasAthena) return P12S2Navigation(viewer, rule);
        return [];
    }

    private IEnumerable<BozjaDamage> EwSavTowerDamage(IReadOnlyList<BozjaCast> towers)
    {
        if (towers.Count == 0) yield break;
        ulong mask = 0;
        foreach (var (slot, a) in SbExLivingParty())
        {
            if (slot >= 64) continue;
            for (var i = 0; i < towers.Count; ++i)
            {
                var t = towers[i];
                if (t.Contains(a.Actor.Position))
                    mask |= 1UL << slot;
            }
        }
        yield return new(mask, towers[0].Activation, "Raidwide");
    }

    private IEnumerable<BozjaDamage> EwSavTowerDamage(IReadOnlyList<(BozjaCast Cast, ulong Forbidden)> towers)
    {
        if (towers.Count == 0) yield break;
        ulong mask = 0;
        foreach (var (slot, a) in SbExLivingParty())
        {
            if (slot >= 64) continue;
            for (var i = 0; i < towers.Count; ++i)
            {
                var (t, forbidden) = towers[i];
                if ((forbidden & (1UL << slot)) == 0ul && t.Contains(a.Actor.Position))
                    mask |= 1UL << slot;
            }
        }
        yield return new(mask, towers[0].Cast.Activation, "Raidwide");
    }

    private IEnumerable<BozjaDamage> EndwalkerSavageDamage(BozjaRule rule)
    {
        if (!Active || !IsEndwalkerSavage || !ewSavActiveRules.Contains(rule))
            return [];
        if (IsP2SHippokampos) return P2SDamage(rule);
        if (IsP4S2Hesperos) return P4S2Damage(rule);
        if (IsP6SHegemone) return P6SDamage(rule);
        if (IsP7SAgdistis) return P7SDamage(rule);
        if (IsP8S1Hephaistos) return P8S1Damage(rule);
        if (IsP8S2Hephaistos) return P8S2Damage(rule);
        if (IsP9SKokytos) return P9SDamage(rule);
        if (IsP10SPandaemonium) return P10SDamage(rule);
        if (IsP11SThemis) return P11SDamage(rule);
        if (IsP12S1Athena) return P12S1Damage(rule);
        if (IsP12S2PallasAthena) return P12S2Damage(rule);
        return [];
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> EndwalkerSavageMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerSavage || !ewSavActiveRules.Contains(rule))
            return [];
        if (IsP3SPhoinix) return P3SMovements(viewer, rule);
        if (IsP7SAgdistis) return P7SMovements(viewer, rule);
        if (IsP8S1Hephaistos) return P8S1Movements(viewer, rule);
        if (IsP9SKokytos) return P9SMovements(viewer, rule);
        if (IsP10SPandaemonium) return P10SMovements(viewer, rule);
        if (IsP11SThemis) return P11SMovements(viewer, rule);
        if (IsP12S1Athena) return P12S1Movements(viewer, rule);
        return [];
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> EndwalkerSavageForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerSavage || !ewSavActiveRules.Contains(rule))
            return [];
        if (IsP1SErichthonios) return P1SForegroundLines(viewer, rule);
        if (IsP2SHippokampos) return P2SForegroundLines(viewer, rule);
        if (IsP3SPhoinix) return P3SForegroundLines(viewer, rule);
        if (IsP4S1Hesperos) return P4S1ForegroundLines(viewer, rule);
        if (IsP4S2Hesperos) return P4S2ForegroundLines(viewer, rule);
        if (IsP5SProtoCarbuncle) return P5SForegroundLines(rule);
        if (IsP7SAgdistis) return P7SForegroundLines(viewer, rule);
        if (IsP8S1Hephaistos) return P8S1ForegroundLines(viewer, rule);
        if (IsP8S2Hephaistos) return P8S2ForegroundLines(viewer, rule);
        if (IsP9SKokytos) return P9SForegroundLines(viewer, rule);
        if (IsP10SPandaemonium) return P10SForegroundLines(viewer, rule);
        if (IsP11SThemis) return P11SForegroundLines(viewer, rule);
        if (IsP12S1Athena) return P12S1ForegroundLines(viewer, rule);
        if (IsP12S2PallasAthena) return P12S2ForegroundLines(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> EndwalkerSavageForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerSavage || !ewSavActiveRules.Contains(rule))
            return [];
        if (IsP1SErichthonios) return P1SForegroundOutlines(viewer, rule);
        if (IsP2SHippokampos) return P2SForegroundOutlines(viewer, rule);
        if (IsP3SPhoinix) return P3SForegroundOutlines(viewer, rule);
        if (IsP4S1Hesperos) return P4S1ForegroundOutlines(viewer, rule);
        if (IsP4S2Hesperos) return P4S2ForegroundOutlines(viewer, rule);
        if (IsP5SProtoCarbuncle) return P5SForegroundOutlines(viewer, rule);
        if (IsP6SHegemone) return P6SForegroundOutlines(viewer, rule);
        if (IsP7SAgdistis) return P7SForegroundOutlines(viewer, rule);
        if (IsP8S1Hephaistos) return P8S1ForegroundOutlines(viewer, rule);
        if (IsP8S2Hephaistos) return P8S2ForegroundOutlines(viewer, rule);
        if (IsP9SKokytos) return P9SForegroundOutlines(viewer, rule);
        if (IsP10SPandaemonium) return P10SForegroundOutlines(viewer, rule);
        if (IsP11SThemis) return P11SForegroundOutlines(viewer, rule);
        if (IsP12S1Athena) return P12S1ForegroundOutlines(viewer, rule);
        return P12S2ForegroundOutlines(viewer, rule);
    }

    internal IEnumerable<(Vector3 Position, float Rotation, bool Danger)> EndwalkerSavageForegroundProjectedActors(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerSavage || !ewSavActiveRules.Contains(rule))
            return [];
        if (IsP1SErichthonios) return P1SForegroundProjectedActors(viewer, rule);
        if (IsP4S1Hesperos) return P4S1ForegroundProjectedActors(viewer, rule);
        if (IsP8S1Hephaistos) return P8S1ForegroundProjectedActors(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> EndwalkerSavageImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsEndwalkerSavage || !ewSavActiveRules.Contains(rule))
            return [];
        if (IsP1SErichthonios) return P1SImportantPlayers(viewer, rule);
        if (IsP2SHippokampos) return P2SImportantPlayers(viewer, rule);
        if (IsP3SPhoinix) return P3SImportantPlayers(viewer, rule);
        if (IsP4S1Hesperos) return P4S1ImportantPlayers(viewer, rule);
        if (IsP4S2Hesperos) return P4S2ImportantPlayers(viewer, rule);
        if (IsP5SProtoCarbuncle) return P5SImportantPlayers(rule);
        if (IsP6SHegemone) return P6SImportantPlayers(viewer, rule);
        if (IsP7SAgdistis) return P7SImportantPlayers(viewer, rule);
        if (IsP8S1Hephaistos) return P8S1ImportantPlayers(viewer, rule);
        if (IsP8S2Hephaistos) return P8S2ImportantPlayers(viewer, rule);
        if (IsP9SKokytos) return P9SImportantPlayers(viewer, rule);
        if (IsP10SPandaemonium) return P10SImportantPlayers(viewer, rule);
        if (IsP11SThemis) return P11SImportantPlayers(viewer, rule);
        if (IsP12S1Athena) return P12S1ImportantPlayers(viewer, rule);
        return P12S2ImportantPlayers(viewer, rule);
    }

    internal IEnumerable<BozjaEye> EndwalkerSavageEyes()
        => Active && IsP8S1Hephaistos ? P8S1ActiveEyes() : [];

    internal IEnumerable<(BozjaActor Actor, bool Danger)> EndwalkerSavageDrawEnemies()
    {
        if (Primary != null)
            yield return (Primary, true);
        if (IsP3SPhoinix)
        {
            foreach (var r in ewSavActiveRules)
            {
                if (r.Component == "SunBirdLarge")
                    foreach (var b in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x3543u && !a.Actor.Dead).OrderBy(a => a.BirthOrder))
                        yield return (b, false);
                else if (r.Component == "SunBirdSmall")
                    foreach (var b in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x3541u && !a.Actor.Dead).OrderBy(a => a.BirthOrder))
                        yield return (b, false);
                else if (r.Component == "DarkenedFireAdd")
                    foreach (var b in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x3545u && !a.Actor.Dead).OrderBy(a => a.BirthOrder))
                        yield return (b, false);
            }
        }
        else if (IsP8S1Hephaistos && (EwSavHas("Snake1") || EwSavHas("Snake2")))
        {
            foreach (var g in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x3ACCu && !a.Actor.Dead).OrderBy(a => a.BirthOrder))
                yield return (g, false);
        }
        else if (IsP9SKokytos && EwSavHas("Comet"))
        {
            foreach (var c in P9SCometActors())
                if (!P9SCometFinished(c))
                    yield return (c, false);
        }
        else if (IsP10SPandaemonium)
        {
            if (EwSavHas("EntanglingWebHints") || EwSavHas("Silkspit"))
                foreach (var p in P10SPillarAdds())
                    yield return (p, false);
            if (EwSavHas("Turrets"))
            {
                foreach (var (t, _) in P10SImminentTurrets())
                    if (t != null) yield return (t, false);
                foreach (var t in P10SFutureTurrets())
                    if (t != null) yield return (t, false);
            }
        }
        else if (IsP12S1Athena)
        {
            if (EwSavHas("WhiteFlame"))
                foreach (var s in p12s1WhiteFlameSources.Take(2))
                    yield return (s, false);
            if (EwSavHas("EngravementOfSoulsTethers"))
                foreach (var (src, _) in p12s1TetherBaits)
                    yield return (src, false);
        }
        else if (IsP12S2PallasAthena)
        {
            if (EwSavHas("UltimaBlow"))
                foreach (var (src, _) in p12s2UltimaBlowTethers)
                    yield return (src, false);
            if (EwSavHas("FactorIn"))
                foreach (var (src, _) in p12s2FactorSlimes)
                    yield return (src, false);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> P1SCellsBorderLines()
    {
        if (!p1sCellsActive) yield break;
        var diag = ewSavSampleRadius / 1.414214f;
        yield return (Center + new Vector3(ewSavSampleRadius, 0f, 0f), Center - new Vector3(ewSavSampleRadius, 0f, 0f));
        yield return (Center + new Vector3(0f, 0f, ewSavSampleRadius), Center - new Vector3(0f, 0f, ewSavSampleRadius));
        yield return (Center + new Vector3(diag, 0f, diag), Center - new Vector3(diag, 0f, diag));
        yield return (Center + new Vector3(diag, 0f, -diag), Center - new Vector3(diag, 0f, -diag));
    }

    private static float EwSavAngle(Vector3 from, Vector3 to) => MathF.Atan2(to.X - from.X, to.Z - from.Z);

    private static Vector3 EwSavSinCos(float rad)
    {
        var (s, c) = EwExDir(rad);
        return new(s, 0f, c);
    }
}
