using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsUWU => Definition == StormbloodUltimateCatalog.UWU;
    internal bool IsUCOB => Definition == StormbloodUltimateCatalog.UCOB;
    internal bool IsStormbloodUltimate => IsUWU || IsUCOB || IsTEA || IsTOP || IsDSW1 || IsDSW2 || IsFRU || IsDMU;
    internal bool HasStormbloodUltimateDrawing => IsStormbloodUltimate && !Completed && Primary != null;

    internal int StormbloodUltimatePhase { get; private set; }
    internal BozjaDelubrumTimeline? StormbloodUltimateTimeline { get; private set; }
    private readonly List<BozjaRule> sbUltActiveRules = [];
    private float sbUltSampleRadius;

    private bool SbUltHas(string name) => sbUltActiveRules.Any(r => r.Component == name);
    private BozjaRule? SbUltRule(string name) => Definition.Rules.FirstOrDefault(r => r.Component == name);
    private DateTime SbUltCastFinish(BozjaActor actor, double extraDelay = 0d) => Activation(actor, extraDelay);

    // Cached phase bosses (matching UWU.cs)
    internal bool UwuPlumesActive => Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid is 0x2214u or 0x2216u or 0x2215u && a.Actor.Targetable);
    private BozjaActor? uwuMainIfrit;
    internal BozjaActor? UwuGaruda() => Primary is { Destroyed: false } p ? p : null;
    internal BozjaActor? UwuIfrit() => uwuMainIfrit;
    internal BozjaActor? UwuTitan() => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x2217u);
    internal BozjaActor? UwuLahabrea() => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x221Cu);
    internal BozjaActor? UwuUltima() => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x221Eu);

    // P1FeatherRain
    private readonly List<(Vector3 Position, DateTime Activation)> uwuFeatherPredicted = [];
    private readonly List<BozjaCast> uwuFeatherCasts = [];
    internal bool UwuFeatherRainPredicted => uwuFeatherPredicted.Count > 0;
    internal bool UwuFeatherRainActive => uwuFeatherCasts.Count > 0;
    internal int UwuFeatherRainCasts { get; private set; }

    // P1GreatWhirlwind / P1EyeOfTheStorm / P1Downburst / P1Mesohigh
    internal int UwuWhirlwindCastersCount => Casts.Count(c => c.Rule.Component == "P1GreatWhirlwind");
    internal int UwuWhirlwindCasts { get; private set; }
    internal int UwuEyeCastersCount => Casts.Count(c => c.Rule.Component == "P1EyeOfTheStorm");
    internal int UwuEyeCasts { get; private set; }
    internal int UwuDownburstCasts { get; private set; }
    internal int UwuMesohighCasts { get; private set; }

    // P1MistralSongBoss / P1MistralSongAdds
    private BozjaActor? uwuMistralBossSource;
    private DateTime uwuMistralBossAct;
    private readonly int[] uwuMistralBossRoles = new int[64];
    internal int UwuMistralBossCasts { get; private set; }
    private readonly List<BozjaActor> uwuMistralAddsTargets = [];
    internal int UwuMistralAddsCasts { get; private set; }

    // WickedWheel (shared P1 / P4 / P5)
    private sealed class UwuWheelState
    {
        internal DateTime AwakenedResolve;
        internal int NumCasts;
        internal readonly List<(BozjaActor Source, GeometryTemplate Shape, DateTime Activation, bool IsTornado)> Sources = [];
    }
    private readonly UwuWheelState uwuP1Wheel = new();
    private readonly UwuWheelState uwuP4Wheel = new();
    internal int UwuWickedWheelCasts => uwuP1Wheel.NumCasts;
    internal int UwuWickedWheelCount(string name) => name == "P4WickedWheel" ? uwuP4Wheel.Sources.Count : uwuP1Wheel.Sources.Count;
    internal bool UwuWickedWheelActive(string name) => UwuWickedWheelCount(name) > 0;
    internal bool UwuWickedWheelDone(string name)
    {
        var st = name == "P4WickedWheel" ? uwuP4Wheel : uwuP1Wheel;
        return st.NumCasts >= 2 || (st.Sources.Count == 0 && Now >= st.AwakenedResolve);
    }

    // P2Nails / P2InfernalFetters / P2SearingWind
    internal bool UwuNailsActive => Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x221Bu && a.Actor.Targetable);
    private ulong uwuFettersMask;
    private int uwuFettersStrength;
    private readonly List<EwExSpreadEntry> uwuSearingSpreads = [];
    internal bool UwuSearingWindActive => uwuSearingSpreads.Count > 0;

    // P2CrimsonCyclone / P4CrimsonCyclone
    private sealed class UwuCycloneState
    {
        internal int NumCasts;
        internal readonly List<(GeometryTemplate Shape, Vector3 Pos, float Rot, DateTime Activation)> Predicted = [];
        internal readonly List<BozjaActor> Casters = [];
    }
    private readonly UwuCycloneState uwuP2Cyclone = new();
    private readonly UwuCycloneState uwuP4Cyclone = new();
    internal bool UwuCrimsonPredicted => uwuP2Cyclone.Predicted.Count > 0;
    internal int UwuCycloneCasts => uwuP2Cyclone.NumCasts;

    // P2RadiantPlume / P2VulcanBurst / P2Incinerate / P2Eruption / FlamingCrush
    internal int UwuPlumeCasts { get; private set; }
    internal int UwuVulcanCasts { get; private set; }
    internal int UwuIncinerateCasts { get; private set; }
    private int uwuEruptionStarted;
    private ulong uwuEruptionBaiters;
    internal int UwuEruptionCasts { get; private set; }
    internal int UwuEruptionCastersCount => Casts.Count(c => c.Rule.Component == "P2Eruption");
    private ulong uwuP2CrushAvoid;
    private ulong uwuP5CrushAvoid;
    private readonly List<EwExStackEntry> uwuP2CrushStacks = [];
    private readonly List<EwExStackEntry> uwuP4CrushStacks = [];
    private readonly List<EwExStackEntry> uwuP5CrushStacks = [];
    internal bool UwuFlamingCrushActive(string name) => name switch
    {
        "P2FlamingCrush" => uwuP2CrushStacks.Any(s => !s.Target.Destroyed && !s.Target.Actor.Dead),
        "P4FlamingCrush" => uwuP4CrushStacks.Any(s => !s.Target.Destroyed && !s.Target.Actor.Dead),
        "P5FlamingCrush" => uwuP5CrushStacks.Any(s => !s.Target.Destroyed && !s.Target.Actor.Dead),
        _ => false,
    };

    // P3 Titan
    private BozjaActor? uwuGeocrush2Caster;
    private int uwuGeocrush2Casts;
    internal int UwuRockBusterCasts { get; private set; }
    internal int UwuMountainBusterCasts { get; private set; }
    internal int UwuWeightCastersCount => Casts.Count(c => c.Rule.Component == "P3WeightOfTheLand");
    internal int UwuWeightCasts { get; private set; }
    internal int UwuTumultCasts { get; private set; }
    private readonly Dictionary<ulong, DateTime?> uwuBurstAct = [];
    internal int UwuBurstCasts { get; private set; }

    // P3Gaols
    private enum UwuGaolState { None, TargetSelection, Fetters, Done }
    private UwuGaolState uwuGaolState;
    private ulong uwuGaolTargets;
    internal bool UwuGaolsTargetSelection => uwuGaolState == UwuGaolState.TargetSelection;

    // Landslide (P3 / P4)
    private sealed class UwuLandslideState
    {
        internal bool Awakened;
        internal int NumCasts;
        internal DateTime PredictedActivation;
        internal BozjaActor? PredictedSource;
        internal readonly List<BozjaCast> Aoes = [];
    }
    private readonly UwuLandslideState uwuP3Landslide = new();
    private readonly UwuLandslideState uwuP4Landslide = new();
    internal bool UwuLandslideActive(string name) => (name == "P4Landslide" ? uwuP4Landslide : uwuP3Landslide).Aoes.Count > 0;
    internal bool UwuLandslideAwakenedDone(string name)
    {
        var st = name == "P4Landslide" ? uwuP4Landslide : uwuP3Landslide;
        return st.Awakened ? st.NumCasts >= 10 : (st.NumCasts >= 5 && Now >= st.PredictedActivation);
    }

    // P4 / P5
    private readonly List<BozjaCast> uwuFreefireAoes = [];
    internal int UwuFreefireCasts { get; private set; }
    internal bool UwuMagitekBitsActive => Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x221Du && a.Actor.Targetable);
    internal int UwuBlightCasts { get; private set; }
    internal int UwuDiffractiveCasts { get; private set; }
    internal int UwuAetherApplyCasts { get; private set; }
    private readonly List<EwExSpreadEntry> uwuHomingSpreads = [];
    private readonly List<EwExStackEntry> uwuAetherResolveStacks = [];
    internal bool UwuAetherResolveActive => uwuAetherResolveStacks.Any(s => !s.Target.Destroyed && !s.Target.Actor.Dead);
    private BozjaActor? uwuCeruleumSource;
    private DateTime uwuCeruleumAct;

    private enum UwuPredationState { Inactive, Predicted, First, Second, Done }
    private UwuPredationState uwuPredState;
    private readonly List<Vector3> uwuPredHints = [];
    internal bool UwuPredationPredicted => uwuPredState == UwuPredationState.Predicted;
    internal bool UwuPredationSecond => uwuPredState == UwuPredationState.Second;
    internal bool UwuPredationDone => uwuPredState == UwuPredationState.Done;

    private readonly List<(BozjaActor Target, DateTime Resolve)> uwuAetherTripleList = [];
    private readonly List<EwExStackEntry> uwuAetherTripleStacks = [];
    internal int UwuAetherTripleCasts { get; private set; }

    private void BeginStormbloodUltimate()
    {
        ClearStormbloodUltimateStateOnly(resetArena: true);
        StormbloodUltimatePhase = 0;
        StormbloodUltimateTimeline = new(this);
        StormbloodUltimateTimeline.Begin();
    }

    private void ClearStormbloodUltimate()
    {
        StormbloodUltimateTimeline?.Stop();
        StormbloodUltimateTimeline = null;
        ClearStormbloodUltimateStateOnly(resetArena: true);
    }

    private void ClearStormbloodUltimateStateOnly(bool resetArena)
    {
        sbUltActiveRules.Clear();
        ClearUcobState();
        ClearTopState();
        ClearDsw1State();
        ClearDsw2State();
        ClearTeaState();
        ClearFruState();
        uwuMainIfrit = null;
        StormbloodUltimatePhase = 0;
        if (resetArena)
        {
            Arena = Definition.Arena;
            sbUltSampleRadius = Definition.SampleRadius;
        }
        uwuFeatherPredicted.Clear();
        uwuFeatherCasts.Clear();
        UwuFeatherRainCasts = 0;
        UwuWhirlwindCasts = 0;
        UwuEyeCasts = 0;
        UwuDownburstCasts = 0;
        UwuMesohighCasts = 0;
        uwuMistralBossSource = null;
        uwuMistralBossAct = default;
        Array.Clear(uwuMistralBossRoles);
        UwuMistralBossCasts = 0;
        uwuMistralAddsTargets.Clear();
        UwuMistralAddsCasts = 0;
        uwuP1Wheel.AwakenedResolve = default; uwuP1Wheel.NumCasts = 0; uwuP1Wheel.Sources.Clear();
        uwuP4Wheel.AwakenedResolve = default; uwuP4Wheel.NumCasts = 0; uwuP4Wheel.Sources.Clear();
        uwuFettersMask = 0; uwuFettersStrength = 0;
        uwuSearingSpreads.Clear();
        uwuP2Cyclone.NumCasts = 0; uwuP2Cyclone.Predicted.Clear(); uwuP2Cyclone.Casters.Clear();
        uwuP4Cyclone.NumCasts = 0; uwuP4Cyclone.Predicted.Clear(); uwuP4Cyclone.Casters.Clear();
        UwuPlumeCasts = 0;
        UwuVulcanCasts = 0;
        UwuIncinerateCasts = 0;
        uwuEruptionStarted = 0; uwuEruptionBaiters = 0; UwuEruptionCasts = 0;
        uwuP2CrushAvoid = 0; uwuP5CrushAvoid = 0;
        uwuP2CrushStacks.Clear(); uwuP4CrushStacks.Clear(); uwuP5CrushStacks.Clear();
        uwuGeocrush2Caster = null; uwuGeocrush2Casts = 0;
        UwuRockBusterCasts = 0; UwuMountainBusterCasts = 0;
        UwuWeightCasts = 0; UwuTumultCasts = 0;
        uwuBurstAct.Clear(); UwuBurstCasts = 0;
        uwuGaolState = UwuGaolState.None; uwuGaolTargets = 0;
        uwuP3Landslide.Awakened = false; uwuP3Landslide.NumCasts = 0; uwuP3Landslide.PredictedActivation = default; uwuP3Landslide.PredictedSource = null; uwuP3Landslide.Aoes.Clear();
        uwuP4Landslide.Awakened = false; uwuP4Landslide.NumCasts = 0; uwuP4Landslide.PredictedActivation = default; uwuP4Landslide.PredictedSource = null; uwuP4Landslide.Aoes.Clear();
        uwuFreefireAoes.Clear(); UwuFreefireCasts = 0;
        UwuBlightCasts = 0; UwuDiffractiveCasts = 0; UwuAetherApplyCasts = 0;
        uwuHomingSpreads.Clear(); uwuAetherResolveStacks.Clear();
        uwuCeruleumSource = null; uwuCeruleumAct = default;
        uwuPredState = UwuPredationState.Inactive; uwuPredHints.Clear();
        uwuAetherTripleList.Clear(); uwuAetherTripleStacks.Clear(); UwuAetherTripleCasts = 0;
    }

    internal void ActivateStormbloodUltimateRule(string name)
    {
        DeactivateStormbloodUltimateRule(name);
        var rule = SbUltRule(name);
        if (rule == null) return;
        ClearStormbloodUltimateComponent(name);
        if (IsUCOB)
        {
            ActivateUcobRule(rule, name);
            sbUltActiveRules.Add(rule);
            ReplayStormbloodUltimateRule(rule);
            return;
        }
        if (IsTOP)
        {
            ActivateTopRule(rule, name);
            sbUltActiveRules.Add(rule);
            ReplayStormbloodUltimateRule(rule);
            return;
        }
        if (IsDSW1)
        {
            ActivateDsw1Rule(rule, name);
            sbUltActiveRules.Add(rule);
            ReplayStormbloodUltimateRule(rule);
            return;
        }
        if (IsTEA)
        {
            ActivateTeaRule(name);
            sbUltActiveRules.Add(rule);
            ReplayStormbloodUltimateRule(rule);
            return;
        }
        if (IsFRU)
        {
            ActivateFruRule(rule, name);
            sbUltActiveRules.Add(rule);
            ReplayStormbloodUltimateRule(rule);
            return;
        }
        if (IsDMU)
        {
            ActivateDmuRule(rule, name);
            sbUltActiveRules.Add(rule);
            ReplayStormbloodUltimateRule(rule);
            return;
        }
        if (IsDSW2)
        {
            ActivateDsw2Rule(rule, name);
            sbUltActiveRules.Add(rule);
            ReplayStormbloodUltimateRule(rule);
            return;
        }
        if (name == "P2FlamingCrush")
        {
            uwuP2CrushAvoid = 0;
            foreach (var s in uwuSearingSpreads)
            {
                var slot = SbExSlot(s.Target);
                if (slot is >= 0 and < 64) uwuP2CrushAvoid |= 1UL << slot;
            }
        }
        else if (name == "P5FlamingCrush")
        {
            uwuP5CrushAvoid = 0;
            foreach (var (slot, p) in SbExLivingParty(true))
                if (slot is >= 0 and < 64 && p.Statuses.OfType<ReplayStatus>().Any(s => s.Id == 1525u) && !EwExHealer(p))
                    uwuP5CrushAvoid |= 1UL << slot;
        }
        sbUltActiveRules.Add(rule);
        ReplayStormbloodUltimateRule(rule);
    }

    internal void DeactivateStormbloodUltimateRule(string name)
    {
        var rule = sbUltActiveRules.FirstOrDefault(r => r.Component == name);
        if (rule == null) return;
        sbUltActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ClearStormbloodUltimateComponent(name);
    }

    private void ClearStormbloodUltimateComponent(string name)
    {
        if (IsUCOB) { ClearUcobComponent(name); return; }
        if (IsTOP) { ClearTopComponent(name); return; }
        if (IsDSW1) { ClearDsw1Component(name); return; }
        if (IsTEA) { ClearTeaComponent(name); return; }
        if (IsFRU) { ClearFruComponent(name); return; }
        if (IsDMU) { ClearDmuComponent(name); return; }
        if (IsDSW2) { ClearDsw2Component(name); return; }
        switch (name)
        {
            case "P1FeatherRain": uwuFeatherPredicted.Clear(); uwuFeatherCasts.Clear(); UwuFeatherRainCasts = 0; break;
            case "P1GreatWhirlwind": UwuWhirlwindCasts = 0; break;
            case "P1EyeOfTheStorm": UwuEyeCasts = 0; break;
            case "P1Downburst": UwuDownburstCasts = 0; break;
            case "P1Mesohigh": UwuMesohighCasts = 0; break;
            case "P1MistralSongBoss": uwuMistralBossSource = null; uwuMistralBossAct = default; Array.Clear(uwuMistralBossRoles); UwuMistralBossCasts = 0; break;
            case "P1MistralSongAdds": uwuMistralAddsTargets.Clear(); UwuMistralAddsCasts = 0; break;
            case "P1WickedWheel": uwuP1Wheel.AwakenedResolve = default; uwuP1Wheel.NumCasts = 0; uwuP1Wheel.Sources.Clear(); break;
            case "P4WickedWheel": uwuP4Wheel.AwakenedResolve = default; uwuP4Wheel.NumCasts = 0; uwuP4Wheel.Sources.Clear(); break;
            case "P2InfernalFetters": uwuFettersMask = 0; uwuFettersStrength = 0; break;
            case "P2SearingWind": uwuSearingSpreads.Clear(); break;
            case "P2CrimsonCyclone": uwuP2Cyclone.NumCasts = 0; uwuP2Cyclone.Predicted.Clear(); uwuP2Cyclone.Casters.Clear(); break;
            case "P4CrimsonCyclone": uwuP4Cyclone.NumCasts = 0; uwuP4Cyclone.Predicted.Clear(); uwuP4Cyclone.Casters.Clear(); break;
            case "P2RadiantPlume": UwuPlumeCasts = 0; break;
            case "P2VulcanBurst":
            case "P4VulcanBurst": UwuVulcanCasts = 0; break;
            case "P2Incinerate": UwuIncinerateCasts = 0; break;
            case "P2Eruption": uwuEruptionStarted = 0; uwuEruptionBaiters = 0; UwuEruptionCasts = 0; break;
            case "P2FlamingCrush": uwuP2CrushAvoid = 0; uwuP2CrushStacks.Clear(); break;
            case "P4FlamingCrush": uwuP4CrushStacks.Clear(); break;
            case "P5FlamingCrush": uwuP5CrushAvoid = 0; uwuP5CrushStacks.Clear(); break;
            case "P3Geocrush2": uwuGeocrush2Caster = null; uwuGeocrush2Casts = 0; break;
            case "P3RockBuster": UwuRockBusterCasts = 0; break;
            case "P3MountainBuster": UwuMountainBusterCasts = 0; break;
            case "P3WeightOfTheLand": UwuWeightCasts = 0; break;
            case "P3Tumult": UwuTumultCasts = 0; break;
            case "P3Burst": uwuBurstAct.Clear(); UwuBurstCasts = 0; break;
            case "P3Gaols": uwuGaolState = UwuGaolState.None; uwuGaolTargets = 0; break;
            case "P3Landslide": uwuP3Landslide.Awakened = false; uwuP3Landslide.NumCasts = 0; uwuP3Landslide.PredictedActivation = default; uwuP3Landslide.PredictedSource = null; uwuP3Landslide.Aoes.Clear(); break;
            case "P4Landslide": uwuP4Landslide.Awakened = false; uwuP4Landslide.NumCasts = 0; uwuP4Landslide.PredictedActivation = default; uwuP4Landslide.PredictedSource = null; uwuP4Landslide.Aoes.Clear(); break;
            case "P4Freefire": uwuFreefireAoes.Clear(); UwuFreefireCasts = 0; break;
            case "P4Blight": UwuBlightCasts = 0; break;
            case "P4HomingLasers": uwuHomingSpreads.Clear(); break;
            case "P4DiffractiveLaser": UwuDiffractiveCasts = 0; break;
            case "P4ViscousAetheroplasmApply": UwuAetherApplyCasts = 0; break;
            case "P4ViscousAetheroplasmResolve": uwuAetherResolveStacks.Clear(); break;
            case "P4CeruleumVent": uwuCeruleumSource = null; uwuCeruleumAct = default; break;
            case "P4UltimatePredation": uwuPredState = UwuPredationState.Inactive; uwuPredHints.Clear(); break;
            case "P5ViscousAetheroplasmTriple": uwuAetherTripleList.Clear(); uwuAetherTripleStacks.Clear(); UwuAetherTripleCasts = 0; break;
        }
    }

    private void ReplayStormbloodUltimateRule(BozjaRule rule)
    {
        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null && rule.Actions.Contains(actor.Cast.ActionId))
                Start(actor, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ObserveStormbloodUltimateStatus(actor, status, true, rule);
            if (IsUCOB && actor.ObservedTether.Target != 0)
                ObserveUcobTether(actor, actor.ObservedTether, false, rule);
            if (IsTEA && actor.ObservedTether.Target != 0)
                ObserveTeaTether(actor, actor.ObservedTether, false, rule);
            if (IsFRU && actor.ObservedTether.Target != 0)
                ObserveFruInitialTether(actor, rule.Component);
            if (IsDMU && actor.ObservedTether.Target != 0)
                ObserveDmuInitialTether(actor, rule.Component);
            if (IsTOP && actor.ObservedTether.Target != 0)
                ObserveTopTether(actor, actor.ObservedTether, false, rule);
            if (IsDSW1 && actor.ObservedTether.Target != 0)
                ObserveDsw1Tether(actor, actor.ObservedTether, false, rule);
            if (IsDSW2 && actor.ObservedTether.Target != 0)
                ObserveDsw2Tether(actor, actor.ObservedTether, false, rule);
        }
    }

    private void UpdateStormbloodUltimate()
    {
        if (!IsStormbloodUltimate) return;
        if (IsUCOB) { UpdateUCOB(); return; }
        if (IsTOP) { UpdateTOP(); return; }
        if (IsDSW1) { UpdateDSW1(); return; }
        if (IsTEA) { UpdateTEA(); return; }
        if (IsFRU) { UpdateFRU(); return; }
        if (IsDMU) { UpdateDMU(); return; }
        if (IsDSW2) { UpdateDSW2(); return; }

        // Match BossModule.UpdateModule + StateMachine.Update loop
        while (Active)
        {
            if (StormbloodUltimatePhase == 1 && uwuMainIfrit == null)
            {
                foreach (var a in Actors.Values)
                {
                    if (!a.Destroyed && a.Actor.Oid == 0x221Au && a.Actor.Targetable)
                    {
                        uwuMainIfrit = a;
                        break;
                    }
                }
            }

            bool transition;
            switch (StormbloodUltimatePhase)
            {
                case 0:
                    transition = Primary == null || Primary.Destroyed || (Primary.Actor.Hp <= 1 && !Primary.Actor.Targetable);
                    break;
                case 1:
                    var ifrit = UwuIfrit();
                    transition = Primary == null || Primary.Destroyed || (ifrit != null && ifrit.Actor.Hp <= 1 && !ifrit.Actor.Targetable);
                    break;
                case 2:
                    var titan = UwuTitan();
                    transition = Primary == null || Primary.Destroyed || (titan != null && titan.Actor.Hp <= 1 && !titan.Actor.Targetable);
                    break;
                case 3:
                    var ultimaP3 = UwuUltima();
                    transition = Primary == null || Primary.Destroyed || ultimaP3?.Cast?.ActionId == 11597u;
                    break;
                case 4:
                    var ultimaP4 = UwuUltima();
                    if (Primary == null || Primary.Destroyed || ultimaP4?.Actor.Dead == true)
                    {
                        StormbloodUltimateTimeline?.Stop();
                        Active = false;
                        Completed = true;
                        return;
                    }
                    transition = false;
                    break;
                default:
                    transition = false;
                    break;
            }

            if (!transition) break;
            var oldPhase = StormbloodUltimatePhase;
            StormbloodUltimateTimeline?.Stop();
            foreach (var r in sbUltActiveRules.ToArray())
                DeactivateStormbloodUltimateRule(r.Component);
            if (oldPhase == 2)
            {
                Arena = StormbloodUltimateCatalog.UWUArena20;
                sbUltSampleRadius = 20f;
            }
            StormbloodUltimatePhase = oldPhase + 1;
            StormbloodUltimateTimeline = new(this);
            StormbloodUltimateTimeline.Begin();
        }

        // UpdateModule after ActivePhase transition matches BossModule timing on targetable P2 Ifrit
        if (StormbloodUltimatePhase == 1 && uwuMainIfrit == null)
        {
            foreach (var a in Actors.Values)
            {
                if (!a.Destroyed && a.Actor.Oid == 0x221Au && a.Actor.Targetable)
                {
                    uwuMainIfrit = a;
                    break;
                }
            }
        }

        // Component Updates (active components only)
        if (SbUltHas("P2Eruption") && uwuEruptionStarted == 0 && UwuIfrit() is { } erSrc)
        {
            var dds = SbExLivingParty(false)
                .Where(p => p.Actor.Actor.ClassJob is 2 or 4 or 5 or 7 or 20 or 22 or 23 or 25 or 26 or 27 or 29 or 30 or 31 or 34 or 35 or 36 or 38 or 39 or 41 or 42)
                .Select(p => (p.Slot, DistSq: DistanceSquared(p.Actor.Actor.Position, erSrc.Actor.Position)))
                .OrderBy(x => x.DistSq)
                .ToArray();
            uwuEruptionBaiters = 0;
            for (var i = Math.Max(0, dds.Length - 2); i < dds.Length; ++i)
                if (dds[i].Slot is >= 0 and < 64)
                    uwuEruptionBaiters |= 1UL << dds[i].Slot;
        }
        if (SbUltHas("P3Burst"))
        {
            foreach (var a in Actors.Values)
            {
                if (!a.Destroyed && a.Actor.Oid == 0x2218u && !uwuBurstAct.ContainsKey(a.Actor.Id))
                    uwuBurstAct[a.Actor.Id] = Now.AddSeconds(6.5d);
            }
        }

        StormbloodUltimateTimeline?.Update();
    }

    private void ObserveStormbloodUltimateMapEffect(byte index, uint state)
    {
        if (IsDSW2 && Active) ObserveDsw2MapEffect(index, state);
        if (IsFRU && Active) ObserveFruMapEffect(index, state);
        if (IsDMU && Active) ObserveDmuMapEffect(index, state);
    }

    private void ObserveStormbloodUltimateDirector(uint command, uint param1, uint param2)
    {
        if (IsDSW2 && Active) ObserveDsw2Director(command, param1, param2);
    }

    private void ObserveStormbloodUltimatePlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (!IsStormbloodUltimate || !Active) return;
        if (IsUCOB) { ObserveUcobPlayActionTimeline(actor, id); return; }
        if (IsTOP) { ObserveTopPlayActionTimeline(actor, id); return; }
        if (IsDSW1) { ObserveDsw1PlayActionTimeline(actor, id); return; }
        if (IsDSW2) { ObserveDsw2PlayActionTimeline(actor, id); return; }
        if (IsFRU) { ObserveFruPlayActionTimeline(actor, id); return; }

        if (SbUltHas("P1FeatherRain") && id == 0x1E3Au && actor.Actor.Oid is 0x2212u or 0x2213u)
        {
            uwuFeatherPredicted.Clear();
            var act = Now.AddSeconds(2.5d);
            foreach (var (_, p) in SbExLivingParty(false))
                uwuFeatherPredicted.Add((p.Actor.Position, act));
        }

        foreach (var comp in new[] { "P1WickedWheel", "P4WickedWheel" })
        {
            if (comp == "P4WickedWheel" && SbUltHas(comp) && actor.Actor.Oid == 0x2212u && id == 0x1E43u)
                uwuP4Wheel.Sources.Add((actor, StormbloodUltimateCatalog.WickedCombinedCircle, Now.AddSeconds(8.1d), false));
        }

        foreach (var (name, delay, st) in new[] { ("P2CrimsonCyclone", 5.2f, uwuP2Cyclone), ("P4CrimsonCyclone", 8.1f, uwuP4Cyclone) })
        {
            if (SbUltHas(name) && st.NumCasts == 0 && actor.Actor.Oid == 0x221Au && id == 0x1E43u)
                st.Predicted.Add((StormbloodUltimateCatalog.CrimsonMainRect, actor.Actor.Position, actor.Actor.Rotation, Now.AddSeconds(delay)));
        }

        if (SbUltHas("P4Landslide") && actor.Actor.Oid == 0x2217u && id == 0x1E43u)
        {
            uwuP4Landslide.PredictedSource = actor;
            uwuP4Landslide.PredictedActivation = Now.AddSeconds(8.1d);
        }

        if (SbUltHas("P4CeruleumVent") && actor.Actor.Oid == 0x221Eu && id == 0x1E43u)
        {
            uwuCeruleumSource = actor;
            uwuCeruleumAct = Now.AddSeconds(10.1d);
        }

        if (SbUltHas("P4Freefire") && actor.Actor.Oid == 0x233Cu && id == 0x0449u && SbUltRule("P4Freefire") is { } ffRule)
        {
            uwuFreefireAoes.Add(EwExMakeCast(ffRule, actor, StormbloodUltimateCatalog.FreefireIntermissionCircle,
                SbExQuantized(actor.Actor.Position), 0f, Now.AddSeconds(5.9d)));
        }

        if (SbUltHas("P4UltimatePredation") && uwuPredState == UwuPredationState.Inactive && id == 0x1E43u)
        {
            RecalculateUwuPredation();
            uwuPredState = UwuPredationState.Predicted;
        }
    }

    private void RecalculateUwuPredation()
    {
        uwuPredHints.Clear();
        var garuda = UwuGaruda();
        var titan = UwuTitan();
        var ifrit = UwuIfrit();
        var ultima = UwuUltima();
        if (garuda == null || titan == null || ifrit == null || ultima == null) return;

        const float dodgeRadius = 19f;
        const float cushionRad = 2.5f * (MathF.PI / 180f);
        var center = StormbloodUltimateCatalog.UWUCenter;
        var first = new UwUArcList(center, dodgeRadius);
        var second = new UwUArcList(center, dodgeRadius);

        var tRot = titan.Actor.Rotation;
        var tPos = titan.Actor.Position;
        var deg45 = 45f * (MathF.PI / 180f);
        var deg225 = 22.5f * (MathF.PI / 180f);
        var deg90 = 90f * (MathF.PI / 180f);
        first.ForbidInfiniteRect(tPos, tRot, 3f);
        first.ForbidInfiniteRect(tPos, tRot + deg45, 3f);
        first.ForbidInfiniteRect(tPos, tRot - deg45, 3f);
        second.ForbidInfiniteRect(tPos, tRot + deg225, 3f);
        second.ForbidInfiniteRect(tPos, tRot - deg225, 3f);
        second.ForbidInfiniteRect(tPos, tRot + deg90, 3f);
        first.ForbidInfiniteRect(ifrit.Actor.Position, ifrit.Actor.Rotation, 9f);
        second.ForbidInfiniteRect(center - new Vector3(sbUltSampleRadius, 0f, 0f), deg90, 5f);
        second.ForbidInfiniteRect(center - new Vector3(0f, 0f, sbUltSampleRadius), 0f, 5f);
        first.ForbidCircle(garuda.Actor.Position, 20f);
        second.ForbidCircle(garuda.Actor.Position, 20f);
        second.ForbidCircle(ultima.Actor.Position, 14f);

        var safe1 = first.Allowed(cushionRad).ToArray();
        var safe2 = second.Allowed(cushionRad).ToArray();
        var bestDist = float.MaxValue;
        float bestA1 = 0f, bestA2 = 0f;
        var found = false;

        void Consider(float a1, float a2)
        {
            var dist = MathF.Abs(a1 - a2);
            if (dist >= MathF.PI) dist = 2f * MathF.PI - dist;
            if (!found || dist < bestDist) { found = true; bestDist = dist; bestA1 = a1; bestA2 = a2; }
        }

        foreach (var (min1, max1) in safe1)
        {
            foreach (var (min2, max2) in safe2)
            {
                var iMin = MathF.Max(min1, min2);
                var iMax = MathF.Min(max1, max2);
                if (iMin < iMax)
                {
                    var mid = UwUArcList.NormalizedAngle((iMin + iMax) * 0.5f);
                    Consider(mid, mid);
                }
                else
                {
                    Consider(UwUArcList.NormalizedAngle(max1), UwUArcList.NormalizedAngle(min2));
                    Consider(UwUArcList.NormalizedAngle(min1), UwUArcList.NormalizedAngle(max2));
                }
            }
        }
        if (found)
        {
            Vector3 AtAngle(float rad)
            {
                var (s, c) = MathF.SinCos(rad);
                return new(center.X + dodgeRadius * s, 0f, center.Z + dodgeRadius * c);
            }
            uwuPredHints.Add(AtAngle(bestA1));
            uwuPredHints.Add(AtAngle(bestA2));
        }
    }

    private void ObserveStormbloodUltimateStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!IsStormbloodUltimate || !Active) return;
        if (IsUCOB) { ObserveUcobStatus(actor, status, gain, onlyRule); return; }
        if (IsTOP) { ObserveTopStatus(actor, status, gain, onlyRule); return; }
        if (IsDSW1) { ObserveDsw1Status(actor, status, gain, onlyRule); return; }
        if (IsTEA) { ObserveTeaStatus(actor, status, gain, onlyRule); return; }
        if (IsFRU) { ObserveFruStatus(actor, status, gain, onlyRule?.Component); return; }
        if (IsDMU) { ObserveDmuStatus(actor, status, gain, onlyRule?.Component); return; }
        if (IsDSW2) { ObserveDsw2Status(actor, status, gain, onlyRule); return; }
        bool Match(string name) => SbUltHas(name) && (onlyRule == null || onlyRule.Component == name);

        if (status.Id == 377u && Match("P2InfernalFetters"))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64)
            {
                if (gain)
                {
                    uwuFettersMask |= 1UL << slot;
                    uwuFettersStrength = status.Param;
                }
                else
                {
                    uwuFettersMask &= ~(1UL << slot);
                }
            }
        }
        if (gain && status.Id == 292u && Match("P3Gaols"))
        {
            if (uwuGaolState == UwuGaolState.TargetSelection)
            {
                uwuGaolState = UwuGaolState.Fetters;
                uwuGaolTargets = 0;
            }
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64) uwuGaolTargets |= 1UL << slot;
        }
        if (gain && status.Id == 1532u && Match("P5ViscousAetheroplasmTriple"))
        {
            uwuAetherTripleList.Add((actor, status.ExpiresAt));
            uwuAetherTripleList.Sort(static (a, b) => a.Resolve.CompareTo(b.Resolve));
            uwuAetherTripleStacks.Clear();
            if (uwuAetherTripleList.Count != 0)
                uwuAetherTripleStacks.Add(new(uwuAetherTripleList[0].Target, 4f, uwuAetherTripleList[0].Resolve, 8, 8, 0));
        }
    }

    private void ObserveStormbloodUltimateIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsStormbloodUltimate || !Active) return;
        if (IsUCOB) { ObserveUcobIcon(actor, icon, target); return; }
        if (IsTOP) { ObserveTopIcon(actor, icon, target); return; }
        if (IsDSW1) { ObserveDsw1Icon(actor, icon, target); return; }
        if (IsTEA) { ObserveTeaIcon(actor, icon, target); return; }
        if (IsFRU) { ObserveFruIcon(actor, icon, target); return; }
        if (IsDMU) { ObserveDmuIcon(actor, icon, target); return; }
        if (IsDSW2) { ObserveDsw2Icon(actor, icon, target); return; }
        if (icon == 16u)
        {
            if (SbUltHas("P1MistralSongBoss"))
            {
                uwuMistralBossSource = Primary;
                uwuMistralBossAct = Now.AddSeconds(5.2f);
                Array.Clear(uwuMistralBossRoles);
                var bossTarget = Primary?.Actor.TargetId ?? 0;
                foreach (var (slot, p) in SbExLivingParty(true))
                {
                    if (slot is < 0 or >= 64) continue;
                    uwuMistralBossRoles[slot] = ReferenceEquals(p, actor) ? 2 // TargetNotFirst
                        : (AlthykTank(p) && bossTarget != p.Actor.Id ? 3 : 4); // Share : ShareNotFirst
                }
            }
            if (SbUltHas("P1MistralSongAdds"))
                uwuMistralAddsTargets.Add(actor);
        }
        else if (icon == 117u)
        {
            if (SbUltHas("P2FlamingCrush")) uwuP2CrushStacks.Add(new(actor, 4f, default, 6, 6, uwuP2CrushAvoid));
            if (SbUltHas("P4FlamingCrush")) uwuP4CrushStacks.Add(new(actor, 4f, default, 6, 6, 0));
            if (SbUltHas("P5FlamingCrush")) uwuP5CrushStacks.Add(new(actor, 4f, default, 6, 6, uwuP5CrushAvoid));
        }
    }

    private bool StartStormbloodUltimate(BozjaActor actor, BozjaRule rule)
    {
        if (!IsStormbloodUltimate) return false;
        if (IsUCOB) return StartUcob(actor, rule);
        if (IsTOP) return StartTop(actor, rule);
        if (IsDSW1) return StartDsw1(actor, rule);
        if (IsTEA) return StartTea(actor, rule);
        if (IsFRU) return StartFRU(actor, rule);
        if (IsDMU) return StartDMU(actor, rule);
        if (IsDSW2) return StartDsw2(actor, rule);
        if (!sbUltActiveRules.Contains(rule) || actor.Cast is not { } spell)
            return true;

        switch (rule.Component)
        {
            case "P1FeatherRain" when spell.ActionId == 11085u:
                uwuFeatherPredicted.Clear();
                uwuFeatherCasts.Add(EwExMakeCast(rule, actor, StormbloodUltimateCatalog.FeatherRainCircle, spell.Location, 0f, SbUltCastFinish(actor)));
                return true;
            case "P1WickedWheel" or "P4WickedWheel" when spell.ActionId is 11086u or 11084u:
                var wheelSt = rule.Component == "P4WickedWheel" ? uwuP4Wheel : uwuP1Wheel;
                if (spell.ActionId == 11086u)
                {
                    var idx = wheelSt.Sources.FindIndex(s => ReferenceEquals(s.Source, actor));
                    var act = SbUltCastFinish(actor);
                    if (idx >= 0) wheelSt.Sources[idx] = (actor, wheelSt.Sources[idx].Shape, act, wheelSt.Sources[idx].IsTornado);
                    else wheelSt.Sources.Add((actor, StormbloodUltimateCatalog.WickedWheelCircle, act, false));
                }
                else
                {
                    wheelSt.Sources.Add((actor, StormbloodUltimateCatalog.WickedSisterCircle, SbUltCastFinish(actor), false));
                }
                return true;
            case "P2SearingWind" when spell.ActionId == 11099u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } swTarget)
                    uwuSearingSpreads.Add(new(swTarget, 14f, Now.AddSeconds(8d)));
                return true;
            case "P2CrimsonCyclone" or "P4CrimsonCyclone" or "P4UltimatePredation" when spell.ActionId == 11103u:
                if (rule.Component == "P4UltimatePredation")
                {
                    if (uwuPredState == UwuPredationState.Predicted) uwuPredState = UwuPredationState.First;
                    return true;
                }
                var cycSt = rule.Component == "P4CrimsonCyclone" ? uwuP4Cyclone : uwuP2Cyclone;
                if (cycSt.NumCasts == 0) cycSt.Predicted.Clear();
                cycSt.Casters.Add(actor);
                return true;
            case "P2Eruption" when spell.ActionId == 11098u:
                if (uwuEruptionStarted < 2)
                {
                    if (uwuEruptionStarted == 0) uwuEruptionBaiters = 0;
                    BozjaActor? closest = null;
                    var closestSlot = -1;
                    var minDist = float.MaxValue;
                    foreach (var (slot, p) in SbExLivingParty(false))
                    {
                        if (slot is >= 0 and < 64 && (uwuEruptionBaiters & (1UL << slot)) != 0) continue;
                        var d = DistanceSquared(p.Actor.Position, spell.Location);
                        if (d < minDist) { minDist = d; closest = p; closestSlot = slot; }
                    }
                    if (closest != null && closestSlot is >= 0 and < 64) uwuEruptionBaiters |= 1UL << closestSlot;
                }
                ++uwuEruptionStarted;
                if (uwuEruptionStarted >= 8) uwuEruptionBaiters = 0;
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "P3Geocrush2" when spell.ActionId == 11110u:
                uwuGeocrush2Caster = actor;
                Arena = uwuGeocrush2Casts == 0 ? StormbloodUltimateCatalog.UWUCircle16 : StormbloodUltimateCatalog.UWUCircle12;
                sbUltSampleRadius = uwuGeocrush2Casts == 0 ? 16f : 12f;
                return true;
            case "P3Upheaval" when spell.ActionId == 11111u:
            case "P5AethericBoom" when spell.ActionId == 11144u:
                Casts.Add(new(++serial, rule, actor, spell.Location, 0f, SbUltCastFinish(actor)));
                return true;
            case "P3Burst" when spell.ActionId == 11114u:
                return true;
            case "P3Landslide" or "P4Landslide":
                var lsSt = rule.Component == "P4Landslide" ? uwuP4Landslide : uwuP3Landslide;
                lsSt.Aoes.Add(EwExMakeCast(rule, actor, RayRectangleTemplate.Symmetric(6f, 40f + actor.Actor.HitboxRadius),
                    spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                lsSt.PredictedSource = null;
                if (spell.ActionId == 11121u) lsSt.Awakened = true;
                return true;
            case "P4HomingLasers" or "P4ViscousAetheroplasmResolve" when spell.ActionId == 11131u:
                if (rule.Component == "P4HomingLasers" && Actors.GetValueOrDefault(spell.TargetId) is { } hlTarget)
                    uwuHomingSpreads.Add(new(hlTarget, 4f, SbUltCastFinish(actor)));
                if (rule.Component == "P4ViscousAetheroplasmResolve")
                {
                    var hlSlot = Actors.GetValueOrDefault(spell.TargetId) is { } a ? SbExSlot(a) : -1;
                    var avoid = hlSlot is >= 0 and < 64 ? 1UL << hlSlot : 0UL;
                    for (var i = 0; i < uwuAetherResolveStacks.Count; ++i)
                        uwuAetherResolveStacks[i] = uwuAetherResolveStacks[i] with { ForbiddenMask = avoid };
                }
                return true;
            case "P1Gigastorm" or "P1GreatWhirlwind" or "P1Slipstream" or "P1EyeOfTheStorm"
                or "P2RadiantPlume" or "P3Geocrush1" or "P3WeightOfTheLand"
                or "P5MistralSongCone" or "P5AetherochemicalLaser" or "P5LightPillar":
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            default:
                return true;
        }
    }

    private bool FinishStormbloodUltimate(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsStormbloodUltimate || !sbUltActiveRules.Contains(rule))
            return IsStormbloodUltimate;
        if (IsUCOB) return FinishUcob(actor, rule, spell);
        if (IsTOP) return FinishTop(actor, rule, spell);
        if (IsDSW1) return FinishDsw1(actor, rule, spell);
        if (IsTEA) return FinishTea(actor, rule, spell);
        if (IsFRU) return FinishFRU(actor, rule, spell);
        if (IsDMU) return FinishDMU(actor, rule, spell);
        if (IsDSW2) return FinishDsw2(actor, rule, spell);

        switch (rule.Component)
        {
            case "P1FeatherRain" when spell.ActionId == 11085u:
                if (uwuFeatherCasts.Count != 0) uwuFeatherCasts.RemoveAt(0);
                return true;
            case "P2CrimsonCyclone" or "P4CrimsonCyclone" when spell.ActionId == 11103u:
                var cycSt = rule.Component == "P4CrimsonCyclone" ? uwuP4Cyclone : uwuP2Cyclone;
                cycSt.Casters.Remove(actor);
                if (ReferenceEquals(actor, UwuIfrit()) && actor.Statuses.OfType<ReplayStatus>().Any(s => s.Id == 1529u))
                {
                    var act = Now.AddSeconds(2.2d);
                    var rot = spell.Rotation ?? actor.Actor.Rotation;
                    var deg45 = 45f * (MathF.PI / 180f);
                    foreach (var angle in new[] { rot + deg45, rot - deg45 })
                    {
                        var (s, c) = MathF.SinCos(angle);
                        var pos = StormbloodUltimateCatalog.UWUCenter - new Vector3(19.5f * s, 0f, 19.5f * c);
                        cycSt.Predicted.Add((StormbloodUltimateCatalog.CrimsonCrossRect, pos, angle, act));
                    }
                }
                return true;
            case "P3Geocrush2" when spell.ActionId == 11110u:
                uwuGeocrush2Caster = null;
                return true;
            case "P3Upheaval" or "P5AethericBoom":
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "P3Burst" when spell.ActionId == 11114u:
                uwuBurstAct[actor.Actor.Id] = null;
                return true;
            case "P3Landslide" or "P4Landslide":
                var lsSt = rule.Component == "P4Landslide" ? uwuP4Landslide : uwuP3Landslide;
                for (var i = 0; i < lsSt.Aoes.Count; ++i)
                {
                    if (lsSt.Aoes[i].Source.Actor.Id == actor.Actor.Id)
                    {
                        lsSt.Aoes.RemoveAt(i);
                        return true; // Preserves upstream Landslide.OnCastFinished early-return parity
                    }
                }
                ++lsSt.NumCasts;
                if (spell.ActionId == 11119u) lsSt.PredictedActivation = Now.AddSeconds(2d);
                return true;
            case "P4HomingLasers" when spell.ActionId == 11131u:
                uwuHomingSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "P1Gigastorm" or "P1GreatWhirlwind" or "P1Slipstream" or "P1EyeOfTheStorm"
                or "P2RadiantPlume" or "P2Eruption" or "P3Geocrush1" or "P3WeightOfTheLand"
                or "P5MistralSongCone" or "P5AetherochemicalLaser" or "P5LightPillar":
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            default:
                return true;
        }
    }

    private void ObserveStormbloodUltimateEffect(BozjaActor caster, uint action, ulong target, Vector3? position, ulong[]? targets = null, ushort? rotationInt = null)
    {
        if (!IsStormbloodUltimate || !Active) return;
        if (IsUCOB) { ObserveUcobEffect(caster, action, target, position, targets); return; }
        if (IsTOP) { ObserveTopEffect(caster, action, target, position, targets); return; }
        if (IsDSW1) { ObserveDsw1Effect(caster, action, target, position, targets); return; }
        if (IsTEA) { ObserveTeaEffect(caster, action, target, position, targets); return; }
        if (IsFRU) { ObserveFruEffect(caster, action, target, position ?? default, targets, rotationInt); return; }
        if (IsDMU) { ObserveDmuEffect(caster, action, target, position ?? default, targets, rotationInt); return; }
        if (IsDSW2) { ObserveDsw2Effect(caster, action, target, position, targets); return; }

        switch (action)
        {
            case 11085u when SbUltHas("P1FeatherRain"): ++UwuFeatherRainCasts; break;
            case 11073u when SbUltHas("P1GreatWhirlwind"): ++UwuWhirlwindCasts; break;
            case 11090u when SbUltHas("P1EyeOfTheStorm"): ++UwuEyeCasts; break;
            case 11088u when SbUltHas("P1Downburst"): ++UwuDownburstCasts; break;
            case 11081u when SbUltHas("P1Mesohigh"): ++UwuMesohighCasts; break;
            case 11074u when SbUltHas("P1MistralSongBoss"): ++UwuMistralBossCasts; break;
            case 11083u when SbUltHas("P1MistralSongAdds"): ++UwuMistralAddsCasts; break;
            case 11105u when SbUltHas("P2RadiantPlume"): ++UwuPlumeCasts; break;
            case 11095u when SbUltHas("P2VulcanBurst"): ++UwuVulcanCasts; break;
            case 11508u when SbUltHas("P4VulcanBurst"): ++UwuVulcanCasts; break;
            case 11094u when SbUltHas("P2Incinerate"): ++UwuIncinerateCasts; break;
            case 11098u when SbUltHas("P2Eruption"): ++UwuEruptionCasts; break;
            case 11106u when SbUltHas("P3RockBuster"): ++UwuRockBusterCasts; break;
            case 11107u when SbUltHas("P3MountainBuster"): ++UwuMountainBusterCasts; break;
            case 11109u when SbUltHas("P3WeightOfTheLand"): ++UwuWeightCasts; break;
            case 11288u when SbUltHas("P3Tumult"): ++UwuTumultCasts; break;
            case 11110u when SbUltHas("P3Geocrush2"): ++uwuGeocrush2Casts; break;
            case 11114u when SbUltHas("P3Burst"): ++UwuBurstCasts; break;
            case 11509u when SbUltHas("P4Freefire"): ++UwuFreefireCasts; break;
            case 11123u when SbUltHas("P4Blight"): ++UwuBlightCasts; break;
            case 11128u when SbUltHas("P4DiffractiveLaser"): ++UwuDiffractiveCasts; break;
            case 11101u:
                if (SbUltHas("P2FlamingCrush")) uwuP2CrushStacks.Clear();
                if (SbUltHas("P4FlamingCrush")) uwuP4CrushStacks.Clear();
                if (SbUltHas("P5FlamingCrush")) uwuP5CrushStacks.Clear();
                break;
        }

        if (action is 11086u or 11087u or 11084u)
        {
            foreach (var (name, wheel) in new[] { ("P1WickedWheel", uwuP1Wheel), ("P4WickedWheel", uwuP4Wheel) })
            {
                if (!SbUltHas(name)) continue;
                switch (action)
                {
                    case 11086u:
                        wheel.Sources.RemoveAll(s => ReferenceEquals(s.Source, caster));
                        wheel.AwakenedResolve = Now.AddSeconds(2.1f);
                        if (caster.Statuses.OfType<ReplayStatus>().Any(s => s.Id == 1529u))
                            wheel.Sources.Add((caster, StormbloodUltimateCatalog.WickedTornadoDonut, wheel.AwakenedResolve, true));
                        ++wheel.NumCasts;
                        break;
                    case 11087u:
                        wheel.Sources.RemoveAll(s => s.IsTornado);
                        ++wheel.NumCasts;
                        break;
                    case 11084u:
                        wheel.Sources.RemoveAll(s => ReferenceEquals(s.Source, caster));
                        ++wheel.NumCasts;
                        break;
                }
            }
        }

        if (action == 11100u && SbUltHas("P2SearingWind") && uwuSearingSpreads.Count != 0)
        {
            var pos = position ?? Actors.GetValueOrDefault(target)?.Actor.Position ?? caster.Actor.Position;
            var bestIdx = 0;
            var bestDist = float.MaxValue;
            for (var i = 0; i < uwuSearingSpreads.Count; ++i)
            {
                var d = DistanceSquared(pos, uwuSearingSpreads[i].Target.Actor.Position);
                if (d < bestDist) { bestDist = d; bestIdx = i; }
            }
            var sp = uwuSearingSpreads[bestIdx];
            var st = sp.Target.Statuses.OfType<ReplayStatus>().FirstOrDefault(s => s.Id == 1578u);
            if (st == null || (st.ExpiresAt - Now).TotalSeconds < 6d)
                uwuSearingSpreads.RemoveAt(bestIdx);
            else
                uwuSearingSpreads[bestIdx] = sp with { Activation = Now.AddSeconds(6d) };
        }

        if (action is 11103u or 11104u)
        {
            foreach (var (name, cyc) in new[] { ("P2CrimsonCyclone", uwuP2Cyclone), ("P4CrimsonCyclone", uwuP4Cyclone) })
            {
                if (!SbUltHas(name)) continue;
                if (action == 11103u) ++cyc.NumCasts;
                else cyc.Predicted.Clear();
            }
            if (SbUltHas("P4UltimatePredation"))
            {
                if (action == 11103u && uwuPredState == UwuPredationState.First)
                {
                    uwuPredState = UwuPredationState.Second;
                    if (uwuPredHints.Count > 0) uwuPredHints.RemoveAt(0);
                }
                else if (action == 11104u && uwuPredState == UwuPredationState.Second)
                {
                    uwuPredState = UwuPredationState.Done;
                    uwuPredHints.Clear();
                }
            }
        }

        if (action is 11115u or 11116u && SbUltHas("P3Gaols"))
        {
            uwuGaolState = UwuGaolState.TargetSelection;
            if (Actors.GetValueOrDefault(target) is { } tActor)
            {
                var slot = SbExSlot(tActor);
                if (slot is >= 0 and < 64) uwuGaolTargets |= 1UL << slot;
            }
        }
        else if (action == 11118u && SbUltHas("P3Gaols"))
        {
            var cPos = caster.Actor.Position;
            var bestSlot = -1;
            var bestDist = float.MaxValue;
            foreach (var (slot, p) in SbExLivingParty(true))
            {
                if (slot is >= 0 and < 64 && (uwuGaolTargets & (1UL << slot)) != 0)
                {
                    var d = DistanceSquared(p.Actor.Position, cPos);
                    if (d < bestDist) { bestDist = d; bestSlot = slot; }
                }
            }
            if (bestSlot >= 0)
            {
                uwuGaolTargets &= ~(1UL << bestSlot);
                if (uwuGaolTargets == 0) uwuGaolState = UwuGaolState.Done;
            }
        }

        if (action == 11129u)
        {
            if (SbUltHas("P4ViscousAetheroplasmApply")) ++UwuAetherApplyCasts;
            if (SbUltHas("P4ViscousAetheroplasmResolve") && Actors.GetValueOrDefault(target) is { } aTarget)
            {
                ulong tankAvoid = 0;
                foreach (var (slot, p) in SbExLivingParty(true))
                    if (slot is >= 0 and < 64 && p.Actor.Id != target && AlthykTank(p))
                        tankAvoid |= 1UL << slot;
                uwuAetherResolveStacks.Add(new(aTarget, 4f, default, 7, int.MaxValue, tankAvoid));
            }
        }
        else if (action == 11130u)
        {
            if (SbUltHas("P4ViscousAetheroplasmResolve")) uwuAetherResolveStacks.Clear();
            if (SbUltHas("P5ViscousAetheroplasmTriple"))
            {
                ++UwuAetherTripleCasts;
                uwuAetherTripleList.RemoveAll(a => a.Target.Actor.Id == target);
                uwuAetherTripleStacks.Clear();
                if (uwuAetherTripleList.Count != 0)
                    uwuAetherTripleStacks.Add(new(uwuAetherTripleList[0].Target, 4f, uwuAetherTripleList[0].Resolve, 8, 8, 0));
            }
        }
        else if (action == 11131u && SbUltHas("P4ViscousAetheroplasmResolve"))
        {
            for (var i = 0; i < uwuAetherResolveStacks.Count; ++i)
                uwuAetherResolveStacks[i] = uwuAetherResolveStacks[i] with { ForbiddenMask = 0 };
        }
    }

    private IEnumerable<BozjaAoe> StormbloodUltimateVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsStormbloodUltimate || !sbUltActiveRules.Contains(rule)) yield break;
        if (IsUCOB) { foreach (var aoe in UcobVisible(viewer, rule)) yield return aoe; yield break; }
        if (IsTOP) { foreach (var aoe in TopVisible(viewer, rule)) yield return aoe; yield break; }
        if (IsDSW1) { foreach (var aoe in Dsw1Visible(viewer, rule)) yield return aoe; yield break; }
        if (IsTEA) { foreach (var aoe in TeaVisible(viewer, rule)) yield return aoe; yield break; }
        if (IsFRU && viewer != null) { foreach (var aoe in FruVisible(viewer, rule)) yield return aoe; yield break; }
        if (IsFRU) { yield break; }
        if (IsDMU && viewer != null) { foreach (var aoe in DmuVisible(viewer, rule)) yield return aoe; yield break; }
        if (IsDMU) { yield break; }
        if (IsDSW2) { foreach (var aoe in Dsw2Visible(viewer, rule)) yield return aoe; yield break; }
        switch (rule.Component)
        {
            case "P1FeatherRain":
                foreach (var (pos, act) in uwuFeatherPredicted)
                    yield return new(EwExMakeCast(rule, Primary!, StormbloodUltimateCatalog.FeatherRainCircle, pos, 0f, act), false);
                foreach (var c in uwuFeatherCasts)
                    yield return new(c, false);
                break;
            case "P1MistralSongBoss" when uwuMistralBossSource != null:
                foreach (var item in EwExWildChargeVisible(viewer, rule, uwuMistralBossSource, uwuMistralBossRoles, 5f, 40f)) yield return item;
                break;
            case "P1MistralSongAdds":
                var sisters = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2213u).ToArray();
                for (var i = 0; i < sisters.Length && i < uwuMistralAddsTargets.Count; ++i)
                {
                    var s = sisters[i];
                    var t = uwuMistralAddsTargets[i];
                    var dir = SbExAngleFromDirection(t.Actor.Position.X - s.Actor.Position.X, t.Actor.Position.Z - s.Actor.Position.Z);
                    yield return new(EwExMakeCast(rule, s, StormbloodUltimateCatalog.MistralAddsRect, s.Actor.Position, dir, default), false, SafeColor: true);
                }
                break;
            case "P1WickedWheel":
            case "P4WickedWheel":
                var wheel = rule.Component == "P4WickedWheel" ? uwuP4Wheel : uwuP1Wheel;
                foreach (var (src, shape, act, _) in wheel.Sources)
                    yield return new(EwExMakeCast(rule, src, shape, src.Actor.Position, src.Actor.Rotation, act), false);
                break;
            case "P2CrimsonCyclone" or "P4CrimsonCyclone":
                var cyc = rule.Component == "P4CrimsonCyclone" ? uwuP4Cyclone : uwuP2Cyclone;
                if (cyc.Predicted.Count <= 2)
                {
                    foreach (var p in cyc.Predicted)
                        yield return new(EwExMakeCast(rule, Primary!, p.Shape, p.Pos, p.Rot, p.Activation), false);
                }
                foreach (var c in cyc.Casters)
                    yield return new(EwExMakeCast(rule, c, StormbloodUltimateCatalog.CrimsonMainRect, c.Actor.Position, c.Cast?.Rotation ?? c.Actor.Rotation, SbUltCastFinish(c)), false);
                break;
            case "P3Geocrush2" when uwuGeocrush2Caster?.Cast is { } gcCast:
                yield return new(EwExMakeCast(rule, uwuGeocrush2Caster, StormbloodUltimateCatalog.Geocrush2Circle, uwuGeocrush2Caster.Actor.Position, gcCast.Rotation ?? uwuGeocrush2Caster.Actor.Rotation, SbUltCastFinish(uwuGeocrush2Caster)), false);
                break;
            case "P3Burst":
                foreach (var b in Actors.Values)
                {
                    if (b.Destroyed || b.Actor.Oid != 0x2218u) continue;
                    if (!uwuBurstAct.TryGetValue(b.Actor.Id, out var act) || act == null) continue;
                    yield return new(EwExMakeCast(rule, b, StormbloodUltimateCatalog.BurstCircle, b.Actor.Position, b.Actor.Rotation, b.Cast != null ? SbUltCastFinish(b) : act.Value), false);
                }
                break;
            case "P3Gaols" when viewer != null:
                var vSlot = SbExSlot(viewer);
                if (uwuGaolState == UwuGaolState.Fetters && (vSlot < 0 || (uwuGaolTargets & (1UL << vSlot)) == 0))
                {
                    for (var slot = 0; slot < 64; ++slot)
                    {
                        if ((uwuGaolTargets & (1UL << slot)) == 0) continue;
                        var m = Party.FirstOrDefault(p => p.Slot == slot);
                        if (m != null && Actors.GetValueOrDefault(m.EntityId) is { Destroyed: false } t)
                            yield return new(EwExMakeCast(rule, t, StormbloodUltimateCatalog.FreefireGaolCircle, t.Actor.Position, 0f, default), false);
                    }
                }
                break;
            case "P3Landslide" or "P4Landslide":
                var ls = rule.Component == "P4Landslide" ? uwuP4Landslide : uwuP3Landslide;
                if (ls.PredictedSource != null)
                {
                    var pPos = ls.PredictedSource.Actor.Position;
                    var pRot = ls.PredictedSource.Actor.Rotation;
                    var deg45 = 45f * (MathF.PI / 180f);
                    var deg135 = 135f * (MathF.PI / 180f);
                    yield return new(EwExMakeCast(rule, ls.PredictedSource, StormbloodUltimateCatalog.LandslideBossRect, pPos, pRot, ls.PredictedActivation), false);
                    yield return new(EwExMakeCast(rule, ls.PredictedSource, StormbloodUltimateCatalog.LandslideHelperRect, pPos, pRot + deg45, ls.PredictedActivation), false);
                    yield return new(EwExMakeCast(rule, ls.PredictedSource, StormbloodUltimateCatalog.LandslideHelperRect, pPos, pRot - deg45, ls.PredictedActivation), false);
                    yield return new(EwExMakeCast(rule, ls.PredictedSource, StormbloodUltimateCatalog.LandslideHelperRect, pPos, pRot + deg135, ls.PredictedActivation), false);
                    yield return new(EwExMakeCast(rule, ls.PredictedSource, StormbloodUltimateCatalog.LandslideHelperRect, pPos, pRot - deg135, ls.PredictedActivation), false);
                }
                else
                {
                    foreach (var aoe in ls.Aoes) yield return new(aoe, false);
                }
                break;
            case "P4Freefire":
                foreach (var aoe in uwuFreefireAoes) yield return new(aoe, false);
                break;
            case "P4CeruleumVent" when uwuCeruleumSource != null:
                yield return new(EwExMakeCast(rule, uwuCeruleumSource, StormbloodUltimateCatalog.CeruleumVentCircle, uwuCeruleumSource.Actor.Position, uwuCeruleumSource.Actor.Rotation, uwuCeruleumAct), false);
                break;
            case "P2Eruption":
                foreach (var c in Casts.Where(c => c.Rule == rule)) yield return new(c, false);
                break;
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> StormbloodUltimateForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsStormbloodUltimate || !sbUltActiveRules.Contains(rule)) yield break;
        if (IsUCOB) { foreach (var o in UcobForegroundOutlines(viewer, rule)) yield return o; yield break; }
        if (IsTOP) { foreach (var o in TopForegroundOutlines(viewer, rule)) yield return o; yield break; }
        if (IsDSW1) { foreach (var o in Dsw1ForegroundOutlines(viewer, rule)) yield return o; yield break; }
        if (IsTEA) { foreach (var o in TeaForegroundOutlines(viewer, rule)) yield return o; yield break; }
        if (IsFRU) { foreach (var o in FruForegroundOutlines(viewer, rule)) yield return o; yield break; }
        if (IsDMU) { foreach (var o in DmuForegroundOutlines(viewer, rule)) yield return o; yield break; }
        if (IsDSW2) { foreach (var o in Dsw2ForegroundOutlines(viewer, rule)) yield return o; yield break; }
        switch (rule.Component)
        {
            case "P1PlumeShield":
                var shield = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1E8F68u);
                if (shield != null)
                {
                    var safe = SbExInCircle(viewer.Actor.Position, shield.Actor.Position, 6f);
                    yield return (EwExMakeCast(rule, shield, new CircleTemplate(6f), shield.Actor.Position, 0f, default), safe, false);
                }
                break;
            case "P1Downburst":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x2212u))
                    yield return (EwExMakeCast(rule, origin, StormbloodUltimateCatalog.DownburstCone, SbExQuantized(origin.Actor.Position), angle, default), false, false);
                break;
            case "P1Mesohigh":
                foreach (var s in UwuMesohighSources())
                    if (Actors.GetValueOrDefault(s.ObservedTether.Target) is { Destroyed: false } t)
                        yield return (EwExMakeCast(rule, t, new CircleTemplate(3f), t.Actor.Position, 0f, default), false, false);
                break;
            case "P1MistralSongAdds" when !AlthykTank(viewer):
                var fixedLoc = new Vector3(107f, 0f, 107f);
                yield return (EwExMakeCast(rule, Primary!, new CircleTemplate(2f), fixedLoc, 0f, default), SbExInCircle(viewer.Actor.Position, fixedLoc, 2f), false);
                break;
            case "P2Incinerate":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x221Au))
                    yield return (EwExMakeCast(rule, origin, StormbloodUltimateCatalog.IncinerateCone, SbExQuantized(origin.Actor.Position), angle, default), false, false);
                break;
            case "P2Eruption":
                var vSlot = SbExSlot(viewer);
                if (vSlot is >= 0 and < 64 && (uwuEruptionBaiters & (1UL << vSlot)) != 0)
                    yield return (EwExMakeCast(rule, viewer, StormbloodUltimateCatalog.EruptionCircle, viewer.Actor.Position, 0f, default), true, false);
                break;
            case "P3RockBuster":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x2217u))
                    yield return (EwExMakeCast(rule, origin, StormbloodUltimateCatalog.RockBusterCone, SbExQuantized(origin.Actor.Position), angle, default), false, false);
                break;
            case "P3MountainBuster":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x2217u))
                    yield return (EwExMakeCast(rule, origin, StormbloodUltimateCatalog.MountainBusterCone, SbExQuantized(origin.Actor.Position), angle, default), false, false);
                break;
            case "P4DiffractiveLaser":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x221Eu))
                    yield return (EwExMakeCast(rule, origin, StormbloodUltimateCatalog.DiffractiveCone, SbExQuantized(origin.Actor.Position), angle, default), false, false);
                break;
            case "P4ViscousAetheroplasmApply":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x221Eu, originAtTarget: true))
                    yield return (EwExMakeCast(rule, origin, StormbloodUltimateCatalog.AetheroplasmApplyCircle, SbExQuantized(origin.Actor.Position), angle, default), false, false);
                break;
            case "P2SearingWind":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], uwuSearingSpreads, includeDeadTargets: true))
                    yield return (cast, safe, false);
                break;
            case "P2FlamingCrush":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, uwuP2CrushStacks, []))
                    yield return (cast, safe, false);
                break;
            case "P4FlamingCrush":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, uwuP4CrushStacks, []))
                    yield return (cast, safe, false);
                break;
            case "P5FlamingCrush":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, uwuP5CrushStacks, []))
                    yield return (cast, safe, false);
                break;
            case "P4HomingLasers":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], uwuHomingSpreads))
                    yield return (cast, safe, false);
                break;
            case "P4ViscousAetheroplasmResolve":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, uwuAetherResolveStacks, []))
                    yield return (cast, safe, false);
                break;
            case "P5ViscousAetheroplasmTriple":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, uwuAetherTripleStacks, []))
                    yield return (cast, safe, false);
                break;
            case "P4UltimateAnnihilation":
                foreach (var orb in Actors.Values)
                    if (!orb.Destroyed && orb.Actor.Oid == 0x221Fu && !orb.Actor.Dead)
                        yield return (EwExMakeCast(rule, orb, new CircleTemplate(6f), orb.Actor.Position, 0f, default), false, true);
                break;
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool NoColor)> StormbloodUltimateForegroundLines(BozjaRule rule)
    {
        if (!Active || !IsStormbloodUltimate || !sbUltActiveRules.Contains(rule)) yield break;
        if (IsUCOB) { foreach (var l in UcobForegroundLines(rule)) yield return l; yield break; }
        if (IsTOP) { foreach (var l in TopForegroundLines(rule)) yield return l; yield break; }
        if (IsDSW1) { foreach (var l in Dsw1ForegroundLines(rule)) yield return l; yield break; }
        if (IsTEA) { foreach (var l in TeaForegroundLines(rule)) yield return l; yield break; }
        if (IsFRU) { foreach (var l in FruForegroundLines(rule)) yield return l; yield break; }
        if (IsDMU) { foreach (var l in DmuForegroundLines(rule)) yield return l; yield break; }
        if (IsDSW2) { foreach (var l in Dsw2ForegroundLines(rule)) yield return l; yield break; }
        switch (rule.Component)
        {
            case "P1Mesohigh":
                foreach (var s in UwuMesohighSources())
                    if (Actors.GetValueOrDefault(s.ObservedTether.Target) is { Destroyed: false } t)
                        yield return (s.Actor.Position, t.Actor.Position, false, false);
                break;
            case "P2InfernalFetters":
                if (System.Numerics.BitOperations.PopCount(uwuFettersMask) > 1)
                {
                    var lo = System.Numerics.BitOperations.TrailingZeroCount(uwuFettersMask);
                    var hi = 63 - System.Numerics.BitOperations.LeadingZeroCount(uwuFettersMask);
                    var mLo = Party.FirstOrDefault(p => p.Slot == lo);
                    var mHi = Party.FirstOrDefault(p => p.Slot == hi);
                    if (mLo != null && mHi != null
                        && Actors.GetValueOrDefault(mLo.EntityId) is { Destroyed: false } aLo
                        && Actors.GetValueOrDefault(mHi.EntityId) is { Destroyed: false } aHi)
                        yield return (aLo.Actor.Position, aHi.Actor.Position, true, uwuFettersStrength > 1);
                }
                break;
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe)> StormbloodUltimateMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsStormbloodUltimate || !sbUltActiveRules.Contains(rule))
            yield break;
        if (IsUCOB) { foreach (var m in UcobMovements(viewer, rule)) yield return m; yield break; }
        if (IsTOP) { foreach (var m in TopMovements(viewer, rule)) yield return m; yield break; }
        if (IsDSW1) { foreach (var m in Dsw1Movements(viewer, rule)) yield return m; yield break; }
        if (IsTEA) { foreach (var m in TeaMovements(viewer, rule)) yield return m; yield break; }
        if (IsFRU) { foreach (var m in FruMovements(viewer, rule)) yield return m; yield break; }
        if (IsDMU) { foreach (var m in DmuMovements(viewer, rule)) yield return m; yield break; }
        if (IsDSW2) { foreach (var m in Dsw2Movements(viewer, rule)) yield return m; yield break; }
        if (rule.Component == "P4UltimatePredation")
        {
            var cur = viewer.Actor.Position;
            var safe = true;
            foreach (var p in uwuPredHints)
            {
                yield return (cur, p, safe);
                cur = p;
                safe = false;
            }
            yield break;
        }
        if (rule.Component == "P3Upheaval" && Casts.FirstOrDefault(c => c.Rule == rule) is { } uph)
        {
            var to = UwuKbPoint(viewer.Actor.Position, uph.Origin, 24f);
            if (to != viewer.Actor.Position) yield return (viewer.Actor.Position, to, false);
        }
        else if (rule.Component == "P5AethericBoom" && Casts.FirstOrDefault(c => c.Rule == rule) is { } ab && !EwExIsKnockbackImmune(viewer, ab.Activation))
        {
            var to = UwuKbPoint(viewer.Actor.Position, ab.Origin, 10f);
            if (to != viewer.Actor.Position) yield return (viewer.Actor.Position, to, false);
        }
        else if (rule.Component is "P2VulcanBurst" or "P4VulcanBurst" && !EwExIsKnockbackImmune(viewer))
        {
            var vbSrc = rule.Component == "P4VulcanBurst" ? UwuUltima() : UwuIfrit();
            if (vbSrc != null)
            {
                var to = UwuKbPoint(viewer.Actor.Position, vbSrc.Actor.Position, 15f);
                if (to != viewer.Actor.Position) yield return (viewer.Actor.Position, to, false);
            }
        }
    }

    internal IEnumerable<(BozjaActor Actor, bool Danger, bool ObjectColor, bool ImportantCyan)> StormbloodUltimateImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsStormbloodUltimate || !sbUltActiveRules.Contains(rule)) yield break;
        if (IsUCOB) { foreach (var p in UcobImportantPlayers(viewer, rule)) yield return p; yield break; }
        if (IsTOP) { foreach (var p in TopImportantPlayers(viewer, rule)) yield return p; yield break; }
        if (IsDSW1) { foreach (var p in Dsw1ImportantPlayers(viewer, rule)) yield return p; yield break; }
        if (IsTEA) { foreach (var p in TeaImportantPlayers(viewer, rule)) yield return p; yield break; }
        if (IsFRU) { foreach (var p in FruImportantPlayers(viewer, rule)) yield return p; yield break; }
        if (IsDMU) { foreach (var p in DmuImportantPlayers(viewer, rule)) yield return p; yield break; }
        if (IsDSW2) { foreach (var p in Dsw2ImportantPlayers(viewer, rule)) yield return p; yield break; }
        switch (rule.Component)
        {
            case "P1Mesohigh":
                foreach (var (_, p) in SbExLivingParty(true))
                {
                    var danger = Actors.Values.Any(s => !s.Destroyed && s.Actor.Oid == 0x2213u && s.ObservedTether.Target == p.Actor.Id);
                    if (danger) yield return (p, true, false, false);
                }
                break;
            case "P1MistralSongAdds":
                foreach (var t in uwuMistralAddsTargets)
                    if (!t.Destroyed) yield return (t, false, false, true);
                break;
            case "P2InfernalFetters":
                foreach (var (slot, p) in SbExLivingParty(true))
                    if (slot is >= 0 and < 64 && (uwuFettersMask & (1UL << slot)) != 0)
                        yield return (p, false, false, false);
                break;
            case "P2SearingWind":
                foreach (var s in uwuSearingSpreads)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, true, false, false);
                break;
            case "P2FlamingCrush":
                foreach (var s in uwuP2CrushStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                break;
            case "P4FlamingCrush":
                foreach (var s in uwuP4CrushStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                break;
            case "P5FlamingCrush":
                foreach (var s in uwuP5CrushStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                break;
            case "P4HomingLasers":
                foreach (var s in uwuHomingSpreads)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, true, false, false);
                break;
            case "P4ViscousAetheroplasmResolve":
                foreach (var s in uwuAetherResolveStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                break;
            case "P5ViscousAetheroplasmTriple":
                foreach (var s in uwuAetherTripleStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead && !ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                break;
        }
    }

    internal IEnumerable<(BozjaActor Actor, bool IsObject, bool IsDanger)> StormbloodUltimateDrawActors()
    {
        if (!HasStormbloodUltimateDrawing) yield break;
        if (IsUCOB) { foreach (var a in UcobDrawActors()) yield return a; yield break; }
        if (IsTOP) { foreach (var a in TopDrawActors()) yield return a; yield break; }
        if (IsDSW1) { foreach (var a in Dsw1DrawActors()) yield return a; yield break; }
        if (IsTEA) { foreach (var a in TeaDrawActors()) yield return a; yield break; }
        if (IsFRU) { foreach (var a in FruDrawActors()) yield return a; yield break; }
        if (IsDMU) { foreach (var a in DmuDrawActors()) yield return a; yield break; }
        if (IsDSW2) { foreach (var a in Dsw2DrawActors()) yield return a; yield break; }
        if (UwuGaruda() is { } g) yield return (g, false, true);
        if (UwuIfrit() is { } i) yield return (i, false, true);
        if (UwuTitan() is { } t) yield return (t, false, true);
        if (UwuLahabrea() is { } l) yield return (l, false, true);
        if (UwuUltima() is { } u) yield return (u, false, true);

        if (SbUltHas("P1Plumes"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid is 0x2214u or 0x2216u or 0x2215u)
                    yield return (a, false, true);
        if (SbUltHas("P1MistralSongAdds"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x2213u)
                    yield return (a, true, false);
        if (SbUltHas("P2Nails"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x221Bu)
                    yield return (a, false, true);
        if (SbUltHas("P4MagitekBits"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x221Du)
                    yield return (a, false, true);
        if (SbUltHas("P4UltimateAnnihilation"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x221Fu && !a.Actor.Dead)
                    yield return (a, true, false);
    }

    private IEnumerable<BozjaActor> UwuMesohighSources()
    {
        foreach (var a in Actors.Values)
            if (!a.Destroyed && a.Actor.Oid == 0x2213u && a.ObservedTether.Id == 4u)
                yield return a;
        if (Primary is { Destroyed: false } p && p.ObservedTether.Id == 4u)
            yield return p;
    }

    private IEnumerable<BozjaHint> StormbloodUltimateHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsStormbloodUltimate || !sbUltActiveRules.Contains(rule)) yield break;
        if (IsUCOB) { foreach (var h in UcobHints(viewer, rule)) yield return h; yield break; }
        if (IsTOP) { foreach (var h in TopHints(viewer, rule)) yield return h; yield break; }
        if (IsDSW1) { foreach (var h in Dsw1Hints(viewer, rule)) yield return h; yield break; }
        if (IsTEA) { foreach (var h in TeaHints(viewer, rule)) yield return h; yield break; }
        if (IsFRU) { foreach (var h in FruHints(viewer, rule)) yield return h; yield break; }
        if (IsDMU) { foreach (var h in DmuHints(viewer, rule)) yield return h; yield break; }
        if (IsDSW2) { foreach (var h in Dsw2Hints(viewer, rule)) yield return h; yield break; }
        switch (rule.Component)
        {
            case "P1Downburst":
                foreach (var h in EwUnCleaveHints(viewer, 0x2212u, StormbloodUltimateCatalog.DownburstCone)) yield return h;
                break;
            case "P1MistralSongBoss":
                foreach (var h in EwExWildChargeHints(viewer, uwuMistralBossSource, uwuMistralBossRoles, 5f, 40f)) yield return h;
                break;
            case "P1MistralSongAdds":
                var sisters = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2213u).ToArray();
                bool IsClosestAdds(BozjaActor a)
                {
                    for (var i = 0; i < sisters.Length && i < uwuMistralAddsTargets.Count; ++i)
                    {
                        var s = sisters[i];
                        var t = uwuMistralAddsTargets[i];
                        var rot = SbExAngleFromDirection(t.Actor.Position.X - s.Actor.Position.X, t.Actor.Position.Z - s.Actor.Position.Z);
                        BozjaActor? closest = null;
                        var bestDist = float.MaxValue;
                        foreach (var (_, p) in SbExLivingParty(false))
                        {
                            if (!EwUnRectCheck(p.Actor.Position, s.Actor.Position, rot, 40f, 0f, 5f)) continue;
                            var d = DistanceSquared(p.Actor.Position, s.Actor.Position);
                            if (d < bestDist) { bestDist = d; closest = p; }
                        }
                        if (ReferenceEquals(closest, a)) return true;
                    }
                    return false;
                }
                if (AlthykTank(viewer) && uwuMistralAddsTargets.Count != 0)
                    yield return new("Intercept charge!", !IsClosestAdds(viewer));
                else if (uwuMistralAddsTargets.Contains(viewer))
                    yield return new("Hide behind tank!", IsClosestAdds(viewer));
                break;
            case "P2Incinerate":
                foreach (var h in EwUnCleaveHints(viewer, 0x221Au, StormbloodUltimateCatalog.IncinerateCone)) yield return h;
                break;
            case "P2SearingWind":
                if (uwuSearingSpreads.Any(s => ReferenceEquals(s.Target, viewer)))
                {
                    var qPos = SbExQuantized(viewer.Actor.Position);
                    var hit = SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, qPos, 14f));
                    yield return new("Spread!", hit);
                }
                else if (uwuSearingSpreads.Any(s => !ReferenceEquals(s.Target, viewer) && SbExInCircle(viewer.Actor.Position, SbExQuantized(s.Target.Actor.Position), 14f)))
                {
                    yield return new("GTFO from spreads!", true);
                }
                break;
            case "P2FlamingCrush":
                foreach (var h in EwExUniformStackSpreadHints(viewer, uwuP2CrushStacks, [])) yield return h;
                break;
            case "P4FlamingCrush":
                foreach (var h in EwExUniformStackSpreadHints(viewer, uwuP4CrushStacks, [])) yield return h;
                break;
            case "P5FlamingCrush":
                foreach (var h in EwExUniformStackSpreadHints(viewer, uwuP5CrushStacks, [])) yield return h;
                break;
            case "P3RockBuster":
                foreach (var h in EwUnCleaveHints(viewer, 0x2217u, StormbloodUltimateCatalog.RockBusterCone)) yield return h;
                break;
            case "P3MountainBuster":
                foreach (var h in EwUnCleaveHints(viewer, 0x2217u, StormbloodUltimateCatalog.MountainBusterCone)) yield return h;
                break;
            case "P3Upheaval" when Casts.FirstOrDefault(c => c.Rule == rule) is { } uph:
                if (!Arena.Contains(UwuKbPoint(viewer.Actor.Position, uph.Origin, 24f), 0f))
                    yield return new("About to be knocked into danger!", true);
                break;
            case "P2VulcanBurst" or "P4VulcanBurst":
                var vbSource = rule.Component == "P4VulcanBurst" ? UwuUltima() : UwuIfrit();
                if (vbSource != null && !EwExIsKnockbackImmune(viewer) && !Arena.Contains(UwuKbPoint(viewer.Actor.Position, vbSource.Actor.Position, 15f), 0f))
                    yield return new("About to be knocked into danger!", true);
                break;
            case "P5AethericBoom" when Casts.FirstOrDefault(c => c.Rule == rule) is { } ab:
                if (!EwExIsKnockbackImmune(viewer, ab.Activation) && !Arena.Contains(UwuKbPoint(viewer.Actor.Position, ab.Origin, 10f), 0f))
                    yield return new("About to be knocked into danger!", true);
                break;
            case "P4HomingLasers":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], uwuHomingSpreads)) yield return h;
                break;
            case "P4DiffractiveLaser":
                foreach (var h in EwUnCleaveHints(viewer, 0x221Eu, StormbloodUltimateCatalog.DiffractiveCone)) yield return h;
                break;
            case "P4ViscousAetheroplasmApply":
                foreach (var h in EwUnCleaveHints(viewer, 0x221Eu, StormbloodUltimateCatalog.AetheroplasmApplyCircle, originAtTarget: true)) yield return h;
                break;
            case "P4ViscousAetheroplasmResolve":
                foreach (var h in EwExUniformStackSpreadHints(viewer, uwuAetherResolveStacks, [])) yield return h;
                break;
            case "P5ViscousAetheroplasmTriple":
                foreach (var h in EwExUniformStackSpreadHints(viewer, uwuAetherTripleStacks, [])) yield return h;
                break;
        }
    }

    private static Vector3 UwuKbPoint(Vector3 player, Vector3 origin, float dist)
    {
        var dx = player.X - origin.X;
        var dz = player.Z - origin.Z;
        var lenSq = dx * dx + dz * dz;
        if (lenSq <= 0f) return player;
        var scale = dist / MathF.Sqrt(lenSq);
        return new(player.X + dx * scale, 0f, player.Z + dz * scale);
    }

    private IEnumerable<string> StormbloodUltimateGlobalHints(BozjaRule rule)
    {
        if (!Active || !IsStormbloodUltimate || !sbUltActiveRules.Contains(rule)) yield break;
        if (IsUCOB) { foreach (var g in UcobGlobalHints(rule)) yield return g; yield break; }
        if (IsTOP) { foreach (var g in TopGlobalHints(rule)) yield return g; yield break; }
        if (IsDSW1) { foreach (var g in Dsw1GlobalHints(rule)) yield return g; yield break; }
        if (IsTEA) { foreach (var g in TeaGlobalHints(rule)) yield return g; yield break; }
        if (IsFRU) { foreach (var g in FruGlobalHints(rule)) yield return g; yield break; }
        if (IsDMU) { foreach (var g in DmuGlobalHints(rule)) yield return g; yield break; }
        if (IsDSW2) { foreach (var g in Dsw2GlobalHints(rule)) yield return g; yield break; }
        if (rule.Component == "P3Gaols" && uwuGaolState == UwuGaolState.TargetSelection && uwuGaolTargets != 0)
            yield return "Gaols: "; // Matches upstream default empty PartyRolesConfig offline contract
    }

    private IEnumerable<BozjaZone> StormbloodUltimateNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsStormbloodUltimate || !sbUltActiveRules.Contains(rule)) yield break;
        if (IsUCOB) { foreach (var z in UcobNavigation(viewer, rule)) yield return z; yield break; }
        if (IsTOP) { foreach (var z in TopNavigation(viewer, rule)) yield return z; yield break; }
        if (IsDSW1) { foreach (var z in Dsw1Navigation(viewer, rule)) yield return z; yield break; }
        if (IsTEA) { foreach (var z in TeaNavigation(viewer, rule)) yield return z; yield break; }
        if (IsFRU) { foreach (var z in FruNavigation(viewer, rule)) yield return z; yield break; }
        if (IsDMU) { foreach (var z in DmuNavigation(viewer, rule)) yield return z; yield break; }
        if (IsDSW2) { foreach (var z in Dsw2Navigation(viewer, rule)) yield return z; yield break; }
        switch (rule.Component)
        {
            case "P1FeatherRain" or "P1WickedWheel" or "P4WickedWheel" or "P2CrimsonCyclone" or "P4CrimsonCyclone"
                or "P2Eruption" or "P3Geocrush2" or "P3Burst" or "P3Gaols" or "P3Landslide" or "P4Landslide"
                or "P4Freefire" or "P4CeruleumVent":
                foreach (var aoe in StormbloodUltimateVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"sbult/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                            aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "P1Downburst":
                foreach (var z in EwUnCleaveNavigation(viewer, rule, 0x2212u, StormbloodUltimateCatalog.DownburstCone)) yield return z;
                break;
            case "P1MistralSongBoss" when uwuMistralBossSource != null:
                foreach (var z in EwExWildChargeNavigation(viewer, rule, uwuMistralBossSource, uwuMistralBossRoles, 5f, 40f, uwuMistralBossAct)) yield return z;
                break;
            case "P2Incinerate":
                foreach (var z in EwUnCleaveNavigation(viewer, rule, 0x221Au, StormbloodUltimateCatalog.IncinerateCone)) yield return z;
                break;
            case "P2SearingWind":
                if (uwuSearingSpreads.Count != 0)
                {
                    var living = SbExLivingParty(true).ToArray();
                    if (living.Length >= 2)
                    {
                        for (var i = 0; i < uwuSearingSpreads.Count; ++i)
                        {
                            var s = uwuSearingSpreads[i];
                            if (!ReferenceEquals(s.Target, viewer))
                            {
                                yield return new($"uwu/sw/other/{i}", rule.Component, s.Activation, new CircleTemplate(15f), SbExQuantized(s.Target.Actor.Position), 0f);
                            }
                            else
                            {
                                for (var j = 0; j < living.Length; ++j)
                                {
                                    var o = living[j].Actor;
                                    if (!uwuSearingSpreads.Any(x => ReferenceEquals(x.Target, o)))
                                        yield return new($"uwu/sw/self/{j}", rule.Component, s.Activation, new CircleTemplate(15f), SbExQuantized(o.Actor.Position), 0f);
                                }
                            }
                        }
                    }
                }
                break;
            case "P2FlamingCrush":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, uwuP2CrushStacks, [])) yield return z;
                break;
            case "P4FlamingCrush":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, uwuP4CrushStacks, [])) yield return z;
                break;
            case "P5FlamingCrush":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, uwuP5CrushStacks, [])) yield return z;
                break;
            case "P3RockBuster":
                foreach (var z in EwUnCleaveNavigation(viewer, rule, 0x2217u, StormbloodUltimateCatalog.RockBusterCone)) yield return z;
                break;
            case "P3MountainBuster":
                foreach (var z in EwUnCleaveNavigation(viewer, rule, 0x2217u, StormbloodUltimateCatalog.MountainBusterCone)) yield return z;
                break;
            case "P4HomingLasers":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], uwuHomingSpreads)) yield return z;
                break;
            case "P4DiffractiveLaser":
                foreach (var z in EwUnCleaveNavigation(viewer, rule, 0x221Eu, StormbloodUltimateCatalog.DiffractiveCone)) yield return z;
                break;
            case "P4ViscousAetheroplasmApply":
                foreach (var z in EwUnCleaveNavigation(viewer, rule, 0x221Eu, StormbloodUltimateCatalog.AetheroplasmApplyCircle, originAtTarget: true)) yield return z;
                break;
            case "P4ViscousAetheroplasmResolve":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, uwuAetherResolveStacks, [])) yield return z;
                break;
            case "P5ViscousAetheroplasmTriple":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, uwuAetherTripleStacks, [])) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> StormbloodUltimateDamage(BozjaRule rule)
    {
        if (!Active || !IsStormbloodUltimate || !sbUltActiveRules.Contains(rule)) yield break;
        if (IsUCOB) { foreach (var d in UcobDamage(rule)) yield return d; yield break; }
        if (IsTOP) { foreach (var d in TopDamage(rule)) yield return d; yield break; }
        if (IsDSW1) { foreach (var d in Dsw1Damage(rule)) yield return d; yield break; }
        if (IsTEA) { foreach (var d in TeaDamage(rule)) yield return d; yield break; }
        if (IsFRU) { foreach (var d in FruDamage(rule)) yield return d; yield break; }
        if (IsDMU) { foreach (var d in DmuDamage(rule)) yield return d; yield break; }
        if (IsDSW2) { foreach (var d in Dsw2Damage(rule)) yield return d; yield break; }
        switch (rule.Component)
        {
            case "P1MistralSongBoss" when uwuMistralBossSource != null:
                foreach (var d in EwExWildChargeDamage(uwuMistralBossSource, uwuMistralBossRoles, 5f, 40f, uwuMistralBossAct)) yield return d;
                break;
            case "P2SearingWind" when uwuSearingSpreads.Count != 0:
                ulong swMask = 0;
                var swFirst = DateTime.MaxValue;
                foreach (var s in uwuSearingSpreads)
                {
                    var slot = SbExSlot(s.Target);
                    if (slot >= 0) swMask |= 1UL << slot;
                    if (s.Activation < swFirst) swFirst = s.Activation;
                }
                if (swMask != 0) yield return new(swMask, swFirst, "Raidwide");
                break;
            case "P2FlamingCrush":
                foreach (var d in EwExUniformStackSpreadDamage(uwuP2CrushStacks, [])) yield return d;
                break;
            case "P4FlamingCrush":
                foreach (var d in EwExUniformStackSpreadDamage(uwuP4CrushStacks, [])) yield return d;
                break;
            case "P5FlamingCrush":
                foreach (var d in EwExUniformStackSpreadDamage(uwuP5CrushStacks, [])) yield return d;
                break;
            case "P4ViscousAetheroplasmResolve":
                foreach (var d in EwExUniformStackSpreadDamage(uwuAetherResolveStacks, [])) yield return d;
                break;
            case "P5ViscousAetheroplasmTriple":
                foreach (var d in EwExUniformStackSpreadDamage(uwuAetherTripleStacks, [])) yield return d;
                break;
        }
    }
}
