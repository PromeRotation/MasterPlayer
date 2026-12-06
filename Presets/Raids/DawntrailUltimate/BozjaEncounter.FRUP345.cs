using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    // P3 state
    private struct FruRelativityPlayerState
    {
        internal int FireOrder;
        internal int RewindOrder;
        internal int LaserOrder;
        internal bool HaveDarkEruption;
        internal bool HaveDarkBlizzard;
        internal Vector3 AssignedDir;
        internal Vector3 ReturnPos;
    }

    internal int FruP3JunctionCasts { get; private set; }
    private readonly FruRelativityPlayerState[] fruRelStates = new FruRelativityPlayerState[64];
    private readonly List<(BozjaActor Origin, float Rotation, DateTime Activation)> fruRelLaserRotations = [];
    internal int FruRelativityCasts { get; private set; }
    internal int FruRelativityReturnStuns { get; private set; }
    private Vector3 fruRelNorth;
    private int fruRelYellowTethers;
    private DateTime fruRelNextImminent;
    private readonly List<EwExStackEntry> fruRelDfUdStacks = [];
    private readonly List<EwExSpreadEntry> fruRelDfUdSpreads = [];
    private int fruRelLaserBaitCasts;
    private readonly List<BozjaCast> fruRelMeltdownAoes = [];
    private readonly List<BozjaActor> fruRelBlizzSources = [];
    private DateTime fruRelBlizzAct;
    private readonly List<Vector3> fruRelEyePositions = [];
    private DateTime fruRelEyeAct;

    private readonly List<EwExStackEntry> fruShellCrusherStacks = [];
    internal int FruShellCrusherStacksCount => fruShellCrusherStacks.Count;

    private BozjaActor? fruBlackHaloSource;
    private BozjaActor? fruBlackHaloTarget;
    private DateTime fruBlackHaloAct;
    internal int FruBlackHaloCasts { get; private set; }

    private readonly List<EwExSpreadEntry> fruSpiritTakerSpreads = [];
    internal int FruSpiritTakerSpreadsCount => fruSpiritTakerSpreads.Count;

    private float? fruApocStarting;
    private float fruApocRot;
    private readonly List<BozjaCast> fruApocAoes = [];
    internal int FruApocCasts { get; private set; }

    private struct FruApocWaterState
    {
        internal int Order;
        internal DateTime Expiration;
    }

    private readonly FruApocWaterState[] fruApocWaterStates = new FruApocWaterState[64];
    internal int FruApocDarkWaterStatuses { get; private set; }
    private readonly List<EwExStackEntry> fruApocWaterStacks = [];
    internal int FruApocWaterStacksCount => fruApocWaterStacks.Count;

    private readonly List<EwExSpreadEntry> fruApocEruptionSpreads = [];
    internal int FruApocEruptionFinished { get; private set; }

    private BozjaActor? fruDarkestDanceBaitSource;
    private DateTime fruDarkestDanceBaitAct;
    internal int FruDarkestDanceBaitCasts { get; private set; }
    private BozjaActor? fruDarkestDanceKbCaster;
    private DateTime fruDarkestDanceKbAct;
    internal int FruDarkestDanceKbCasts { get; private set; }

    // P4 state
    private readonly List<BozjaCast> fruAkhRhaiAoes = [];
    internal int FruAkhRhaiAoesCount => fruAkhRhaiAoes.Count;
    internal int FruAkhRhaiCasts { get; private set; }

    private ulong fruDarklitStacksMask;
    private ulong fruDarklitTowerSoakers;
    private readonly List<(BozjaActor From, BozjaActor To)> fruDarklitTethers = [];
    private int fruDarklitBhTethers;
    private readonly List<DtSavTower> fruDarklitTowers = [];
    private BozjaActor? fruDarklitPathSource;
    private DateTime fruDarklitPathAct;
    private ulong fruDarklitPathForbidden;
    internal int FruP4PathOfLightCasts { get; private set; }
    private bool fruDarklitWaterShow;
    private readonly List<EwExStackEntry> fruDarklitWaterStacks = [];
    internal int FruDarklitWaterStacksCount => fruDarklitWaterStacks.Count;
    private BozjaActor? fruSomberSource;
    private DateTime fruSomberAct;
    private ulong fruSomberForbidden;
    internal int FruSomberDanceCasts { get; private set; }

    private readonly List<EwExStackEntry> fruP4AkhMornStacks = [];
    internal int FruP4AkhMornCasts { get; private set; }
    private readonly List<EwExStackEntry> fruMornAfahStacks = [];
    internal int FruMornAfahStacksCount => fruMornAfahStacks.Count;

    private enum FruCtMechanic { None, FangEruption, FangWater, FangDarkness, FangBlizzard, ClawAir, ClawBlizzard }
    private readonly FruCtMechanic[] fruCtMechanics = new FruCtMechanic[64];
    private Vector3 fruCtNorthSlow;
    private readonly List<(BozjaActor Head, int Side)> fruCtHeads = [];
    private readonly List<(BozjaActor Puddle, FruCtMechanic Soaker)> fruCtPuddles = [];
    private int fruCtHeadMaelstroms;
    private readonly List<BozjaCast> fruCtMaelstroms = [];
    internal int FruCtMaelstromCasts { get; private set; }
    private readonly List<EwExStackEntry> fruCtWaterStacks = [];
    internal int FruCtWaterStacksCount => fruCtWaterStacks.Count;
    private readonly List<EwExBait> fruCtEruptionBaits = [];
    internal int FruCtEruptionCasts { get; private set; }
    private readonly List<BozjaActor> fruCtAeroSources = [];
    private DateTime fruCtAeroAct;
    private readonly List<EwExStackEntry> fruCtUnholyStacks = [];
    internal int FruCtUnholyStacksCount => fruCtUnholyStacks.Count;
    private readonly List<(Vector3 Pos, float Dir, DateTime Act, int Left)> fruCtTidalLines = [];
    private readonly List<(Vector3 Pos, float Dir)> fruCtTidalStarts = [];
    private Vector3 fruCtTidalOffsetSum;
    internal int FruCtQuietusCasts { get; private set; }
    internal bool FruCtRewindDone { get; private set; }
    internal bool FruCtReturnDone { get; private set; }

    // P5 state
    private readonly List<(BozjaActor Actor, Vector3 Dir)> fruFulgentLines = [];
    private Vector3 fruFulgentInitSafe;
    private DateTime fruFulgentNextBundle;
    private readonly List<(Vector3 Next, Vector3 Advance, float Rotation, DateTime NextExp, int Left)> fruFulgentExa = [];
    internal bool FruFulgentActive => fruFulgentExa.Count > 0;
    internal int FruFulgentCasts { get; private set; }

    internal BozjaActor? FruP5AkhMornSource { get; private set; }
    private DateTime fruP5AkhMornAct;
    private readonly List<EwExStackEntry> fruP5AkhMornStacks = [];

    private readonly List<DtSavTower> fruParadiseTowers = [];
    internal int FruParadiseTowersCasts { get; private set; }
    private Vector3 fruParadiseRelSouth;
    private BozjaActor? fruParadiseBaitsSource;
    private BozjaActor? fruParadiseFirstTarget;
    private GeometryTemplate? fruParadiseCurCleave;
    private DateTime fruParadiseBaitsAct;
    private bool fruParadiseTetherClosest;
    internal int FruParadiseBaitsCasts { get; private set; }

    private float fruParadiseCleaveOffset;
    private static readonly GeometryTemplate fruParadiseCleaveShape = new FanTemplate(100f, 240f * (MathF.PI / 180f));

    private BozjaActor? fruPolarSource;
    private bool fruPolarBaitsActive;
    private readonly List<BozjaCast> fruPolarAoes = [];
    private ulong fruPolarForbiddenLight;
    private ulong fruPolarForbiddenDark;
    internal int FruPolarizingCasts { get; private set; }
    internal int FruParadiseLostCasts { get; private set; }

    internal void FruShowApocWaterOrder(int order)
    {
        for (var i = 0; i < 64; ++i)
            if (fruApocWaterStates[i].Order == order)
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s == i)
                        fruApocWaterStacks.Add(new(p, 6f, fruApocWaterStates[i].Expiration, 4, 4, 0UL));
    }

    internal void FruShowApocalypse(float delay)
    {
        void AddAoe(Vector3 pos, DateTime act)
            => fruApocAoes.Add(EwExMakeCast(SbUltRule("P3Apocalypse")!, FruBossP3() ?? Primary!, DawntrailUltimateCatalog.FruCircle9, pos, 0f, act));
        void AddPair(Vector3 offset, DateTime act)
        {
            AddAoe(Center + offset, act);
            AddAoe(Center - offset, act);
        }
        void AddAt(int position, DateTime act)
        {
            if (position >= 0 && fruApocStarting is { } st)
            {
                var rad = st + fruApocRot * position;
                AddPair(new Vector3(14f * MathF.Sin(rad), 0f, 14f * MathF.Cos(rad)), act);
            }
            else if (position == -1) AddPair(default, act);
        }
        var actTime = Now.AddSeconds(delay);
        for (var i = -1; i < 5; ++i)
        {
            AddAt(i + 1, actTime);
            AddAt(i, actTime);
            AddAt(i - 1, actTime);
            actTime = actTime.AddSeconds(2d);
        }
    }

    internal void FruShowDarklitWater() => fruDarklitWaterShow = true;

    private FruCtMechanic FruAssignCtPuddle(FruCtMechanic first, FruCtMechanic second)
        => fruCtPuddles.Any(p => p.Soaker == first) ? second : first;

    private void FruCtAssignMechanic(int slot, FruCtMechanic mech, FruCtMechanic lowerPrio = FruCtMechanic.None, FruCtMechanic higherPrio = FruCtMechanic.None)
    {
        var cur = fruCtMechanics[slot];
        if (cur == FruCtMechanic.None || cur == lowerPrio) fruCtMechanics[slot] = mech;
    }

    private void ClearFruP345State()
    {
        FruP3JunctionCasts = 0;
        Array.Clear(fruRelStates); fruRelLaserRotations.Clear();
        FruRelativityCasts = 0; FruRelativityReturnStuns = 0;
        fruRelNorth = default; fruRelYellowTethers = 0; fruRelNextImminent = default;
        fruRelDfUdStacks.Clear(); fruRelDfUdSpreads.Clear();
        fruRelLaserBaitCasts = 0; fruRelMeltdownAoes.Clear();
        fruRelBlizzSources.Clear(); fruRelBlizzAct = default;
        fruRelEyePositions.Clear(); fruRelEyeAct = default;
        fruShellCrusherStacks.Clear();
        fruBlackHaloSource = null; fruBlackHaloTarget = null; fruBlackHaloAct = default; FruBlackHaloCasts = 0;
        fruSpiritTakerSpreads.Clear();
        fruApocStarting = null; fruApocRot = 0f; fruApocAoes.Clear(); FruApocCasts = 0;
        Array.Clear(fruApocWaterStates); FruApocDarkWaterStatuses = 0; fruApocWaterStacks.Clear();
        fruApocEruptionSpreads.Clear(); FruApocEruptionFinished = 0;
        fruDarkestDanceBaitSource = null; fruDarkestDanceBaitAct = default; FruDarkestDanceBaitCasts = 0;
        fruDarkestDanceKbCaster = null; fruDarkestDanceKbAct = default; FruDarkestDanceKbCasts = 0;

        fruAkhRhaiAoes.Clear(); FruAkhRhaiCasts = 0;
        fruDarklitStacksMask = 0; fruDarklitTowerSoakers = 0; fruDarklitTethers.Clear();
        fruDarklitBhTethers = 0; fruDarklitTowers.Clear();
        fruDarklitPathSource = null; fruDarklitPathAct = default; fruDarklitPathForbidden = 0; FruP4PathOfLightCasts = 0;
        fruDarklitWaterShow = false; fruDarklitWaterStacks.Clear();
        fruSomberSource = null; fruSomberAct = default; fruSomberForbidden = 0; FruSomberDanceCasts = 0;
        fruP4AkhMornStacks.Clear(); FruP4AkhMornCasts = 0;
        fruMornAfahStacks.Clear();

        Array.Clear(fruCtMechanics); fruCtNorthSlow = default;
        fruCtHeads.Clear(); fruCtPuddles.Clear(); fruCtHeadMaelstroms = 0;
        fruCtMaelstroms.Clear(); FruCtMaelstromCasts = 0;
        fruCtWaterStacks.Clear(); fruCtEruptionBaits.Clear(); FruCtEruptionCasts = 0;
        fruCtAeroSources.Clear(); fruCtAeroAct = default;
        fruCtUnholyStacks.Clear();
        fruCtTidalLines.Clear(); fruCtTidalStarts.Clear(); fruCtTidalOffsetSum = default;
        FruCtQuietusCasts = 0; FruCtRewindDone = false; FruCtReturnDone = false;

        fruFulgentLines.Clear(); fruFulgentInitSafe = default; fruFulgentNextBundle = default;
        fruFulgentExa.Clear(); FruFulgentCasts = 0;
        FruP5AkhMornSource = null; fruP5AkhMornAct = default; fruP5AkhMornStacks.Clear();
        fruParadiseTowers.Clear(); FruParadiseTowersCasts = 0;
        fruParadiseRelSouth = default; fruParadiseBaitsSource = null; fruParadiseFirstTarget = null;
        fruParadiseCurCleave = null; fruParadiseBaitsAct = default; fruParadiseTetherClosest = false; FruParadiseBaitsCasts = 0;
        fruParadiseCleaveOffset = 0f;
        fruPolarSource = null; fruPolarBaitsActive = false; fruPolarAoes.Clear();
        fruPolarForbiddenLight = 0; fruPolarForbiddenDark = 0; FruPolarizingCasts = 0;
        FruParadiseLostCasts = 0;
    }

    private bool ClearFruP345Component(string name)
    {
        switch (name)
        {
            case "P3Junction": FruP3JunctionCasts = 0; return true;
            case "P3UltimateRelativity":
                Array.Clear(fruRelStates); fruRelLaserRotations.Clear();
                FruRelativityCasts = 0; FruRelativityReturnStuns = 0;
                fruRelNorth = default; fruRelYellowTethers = 0; fruRelNextImminent = default; return true;
            case "P3UltimateRelativityDarkFireUnholyDarkness": fruRelDfUdStacks.Clear(); fruRelDfUdSpreads.Clear(); return true;
            case "P3UltimateRelativitySinboundMeltdownBait": fruRelLaserBaitCasts = 0; return true;
            case "P3UltimateRelativitySinboundMeltdownAOE": fruRelMeltdownAoes.Clear(); return true;
            case "P3UltimateRelativityDarkBlizzard": fruRelBlizzSources.Clear(); fruRelBlizzAct = default; return true;
            case "P3UltimateRelativityShadoweye": fruRelEyePositions.Clear(); fruRelEyeAct = default; return true;
            case "P3ShellCrusher": fruShellCrusherStacks.Clear(); return true;
            case "P3BlackHalo": fruBlackHaloSource = null; fruBlackHaloTarget = null; fruBlackHaloAct = default; FruBlackHaloCasts = 0; return true;
            case "P3ApocalypseSpiritTaker" or "P4DarklitDragonsongSpiritTaker" or "P4CrystallizeTimeSpiritTaker":
                fruSpiritTakerSpreads.Clear(); return true;
            case "P3Apocalypse": fruApocStarting = null; fruApocRot = 0f; fruApocAoes.Clear(); FruApocCasts = 0; return true;
            case "P3ApocalypseDarkWater": Array.Clear(fruApocWaterStates); FruApocDarkWaterStatuses = 0; fruApocWaterStacks.Clear(); return true;
            case "P3ApocalypseDarkEruption": fruApocEruptionSpreads.Clear(); FruApocEruptionFinished = 0; return true;
            case "P3ApocalypseAIWater1" or "P3ApocalypseAIWater2" or "P3ApocalypseAIWater3": return true;
            case "P3DarkestDanceBait": fruDarkestDanceBaitSource = null; fruDarkestDanceBaitAct = default; FruDarkestDanceBaitCasts = 0; return true;
            case "P3DarkestDanceKnockback": fruDarkestDanceKbCaster = null; fruDarkestDanceKbAct = default; FruDarkestDanceKbCasts = 0; return true;

            case "P4Preposition" or "P4FragmentOfFate" or "P4MornAfahHPCheck": return true;
            case "P4AkhRhai": fruAkhRhaiAoes.Clear(); FruAkhRhaiCasts = 0; return true;
            case "P4DarklitDragonsong":
                fruDarklitStacksMask = 0; fruDarklitTowerSoakers = 0; fruDarklitTethers.Clear(); return true;
            case "P4DarklitDragonsongBrightHunger": fruDarklitBhTethers = 0; fruDarklitTowers.Clear(); return true;
            case "P4DarklitDragonsongPathOfLight":
                fruDarklitPathSource = null; fruDarklitPathAct = default; fruDarklitPathForbidden = 0; FruP4PathOfLightCasts = 0; return true;
            case "P4DarklitDragonsongDarkWater": fruDarklitWaterShow = false; fruDarklitWaterStacks.Clear(); return true;
            case "P4SomberDance":
                fruSomberSource = null; fruSomberAct = default; fruSomberForbidden = 0; FruSomberDanceCasts = 0; return true;
            case "P4AkhMorn": fruP4AkhMornStacks.Clear(); FruP4AkhMornCasts = 0; return true;
            case "P4MornAfah": fruMornAfahStacks.Clear(); return true;
            case "P4CrystallizeTime": Array.Clear(fruCtMechanics); fruCtNorthSlow = default; return true;
            case "P4CrystallizeTimeDragonHead": fruCtHeads.Clear(); fruCtPuddles.Clear(); fruCtHeadMaelstroms = 0; return true;
            case "P4CrystallizeTimeMaelstrom": fruCtMaelstroms.Clear(); FruCtMaelstromCasts = 0; return true;
            case "P4CrystallizeTimeDarkWater": fruCtWaterStacks.Clear(); return true;
            case "P4CrystallizeTimeDarkEruption": fruCtEruptionBaits.Clear(); FruCtEruptionCasts = 0; return true;
            case "P4CrystallizeTimeDarkAero": fruCtAeroSources.Clear(); fruCtAeroAct = default; return true;
            case "P4CrystallizeTimeUnholyDarkness": fruCtUnholyStacks.Clear(); return true;
            case "P4CrystallizeTimeTidalLight": fruCtTidalLines.Clear(); fruCtTidalStarts.Clear(); fruCtTidalOffsetSum = default; return true;
            case "P4CrystallizeTimeQuietus": FruCtQuietusCasts = 0; return true;
            case "P4CrystallizeTimeHints": return true;
            case "P4CrystallizeTimeRewind": FruCtRewindDone = false; FruCtReturnDone = false; return true;

            case "P5FulgentBlade":
                fruFulgentLines.Clear(); fruFulgentInitSafe = default; fruFulgentNextBundle = default;
                fruFulgentExa.Clear(); FruFulgentCasts = 0; return true;
            case "P5AkhMorn": FruP5AkhMornSource = null; fruP5AkhMornAct = default; fruP5AkhMornStacks.Clear(); return true;
            case "P5ParadiseRegainedTowers": fruParadiseTowers.Clear(); FruParadiseTowersCasts = 0; return true;
            case "P5ParadiseRegainedBaits":
                fruParadiseRelSouth = default; fruParadiseBaitsSource = null; fruParadiseFirstTarget = null;
                fruParadiseCurCleave = null; fruParadiseBaitsAct = default; fruParadiseTetherClosest = false; FruParadiseBaitsCasts = 0; fruParadiseCleaveOffset = 0f; return true;
            case "P5PolarizingStrikes":
                fruPolarSource = null; fruPolarBaitsActive = false; fruPolarAoes.Clear();
                fruPolarForbiddenLight = 0; fruPolarForbiddenDark = 0; FruPolarizingCasts = 0; return true;
            case "P5ParadiseLost": FruParadiseLostCasts = 0; return true;
        }
        return false;
    }

    private bool ActivateFruP345Rule(BozjaRule rule, string name)
    {
        switch (name)
        {
            case "P3UltimateRelativity":
                fruRelNextImminent = Now.AddSeconds(21.9f - 2.5f);
                return true;
            case "P4CrystallizeTimeMaelstrom":
                foreach (var a in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x45ADu))
                    ObserveFruActorCreated(a);
                return true;
            case "P5FulgentBlade":
                foreach (var a in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EBBF7u))
                    ObserveFruActorCreated(a);
                return true;
            case "P5ParadiseRegainedBaits":
                fruParadiseRelSouth = fruParadiseTowers.Count > 0 ? fruParadiseTowers[0].Position - Center : default;
                return true;
        }
        return false;
    }

    private void UpdateFruP345()
    {
        if (SbUltHas("P3BlackHalo") && fruBlackHaloSource != null)
            fruBlackHaloTarget = Actors.GetValueOrDefault(fruBlackHaloSource.Actor.TargetId);

        if (SbUltHas("P5AkhMorn"))
        {
            fruP5AkhMornStacks.Clear();
            if (FruP5AkhMornSource is { } amSrc)
            {
                var left = SbExOrthoL(new Vector3(MathF.Sin(amSrc.Actor.Rotation), 0f, MathF.Cos(amSrc.Actor.Rotation)));
                BozjaActor? tL = null, tR = null;
                float dL = float.MaxValue, dR = float.MaxValue;
                foreach (var (_, p) in SbExLivingParty(false))
                {
                    var off = p.Actor.Position - amSrc.Actor.Position;
                    var side = left.X * off.X + left.Z * off.Z > 0f;
                    var dSq = off.X * off.X + off.Z * off.Z;
                    if (side && dSq < dL) { dL = dSq; tL = p; }
                    else if (!side && dSq < dR) { dR = dSq; tR = p; }
                }
                if (tL != null) fruP5AkhMornStacks.Add(new(tL, 4f, fruP5AkhMornAct, 4, 8, 0UL));
                if (tR != null) fruP5AkhMornStacks.Add(new(tR, 4f, fruP5AkhMornAct, 4, 8, 0UL));
            }
        }
    }

    private bool StartFruP345(BozjaActor actor, BozjaRule rule)
    {
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "P3ShellCrusher" when spell.ActionId == 40286u:
                if (Actors.GetValueOrDefault(actor.Actor.TargetId) is { } scTgt)
                    fruShellCrusherStacks.Add(new(scTgt, 6f, SbUltCastFinish(actor, 0.4d), 8, 8, 0UL));
                return true;
            case "P3BlackHalo" when spell.ActionId == 40290u:
                fruBlackHaloSource = actor;
                fruBlackHaloTarget = Actors.GetValueOrDefault(actor.Actor.TargetId);
                fruBlackHaloAct = SbUltCastFinish(actor);
                return true;
            case "P3ApocalypseSpiritTaker" or "P4DarklitDragonsongSpiritTaker" or "P4CrystallizeTimeSpiritTaker" when spell.ActionId == 40288u:
                var stAct = SbUltCastFinish(actor, 0.3d);
                foreach (var (s, p) in SbExLivingParty(true))
                    fruSpiritTakerSpreads.Add(new(p, 5f + (s < 8 ? 0f : p.Actor.HitboxRadius), stAct));
                return true;
            case "P3DarkestDanceBait" when spell.ActionId == 40181u:
                fruDarkestDanceBaitSource = actor;
                fruDarkestDanceBaitAct = SbUltCastFinish(actor, 0.4d);
                return true;
            case "P4AkhRhai" when spell.ActionId == 40237u:
                fruAkhRhaiAoes.Add(EwExMakeCast(rule, actor, DawntrailUltimateCatalog.FruCircle4, spell.Location, 0f, SbUltCastFinish(actor)));
                return true;
            case "P4DarklitDragonsongPathOfLight" when spell.ActionId == 40239u:
                fruDarklitPathSource = actor;
                fruDarklitPathAct = SbUltCastFinish(actor, 12d);
                return true;
            case "P4SomberDance" when spell.ActionId == 40283u:
                fruSomberSource = actor;
                fruSomberAct = SbUltCastFinish(actor, 0.4d);
                fruSomberForbidden = 0;
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && !AlthykTank(p)) fruSomberForbidden |= 1UL << s;
                return true;
            case "P4AkhMorn" when spell.ActionId is 40247u or 40302u:
                if (Actors.GetValueOrDefault(actor.Actor.TargetId) is { } amTgt)
                    fruP4AkhMornStacks.Add(new(amTgt, 4f, SbUltCastFinish(actor, 0.9d), 4, 8, 0UL));
                return true;
            case "P4MornAfah" when spell.ActionId == 40249u:
                if (Actors.GetValueOrDefault(actor.Actor.TargetId) is { } maTgt)
                    fruMornAfahStacks.Add(new(maTgt, 4f, SbUltCastFinish(actor, 0.9d), 8, 8, 0UL));
                return true;
            case "P4CrystallizeTimeTidalLight" when spell.ActionId == 40252u:
                var rot = spell.Rotation ?? actor.Actor.Rotation;
                var dir = new Vector3(MathF.Sin(rot), 0f, MathF.Cos(rot));
                fruCtTidalLines.Add((spell.Location, rot, SbUltCastFinish(actor), 4));
                fruCtTidalStarts.Add((spell.Location, rot));
                fruCtTidalOffsetSum += spell.Location - Center;
                return true;
            case "P5FulgentBlade" when spell.ActionId is 40307u or 40118u:
                if (fruFulgentExa.Count == 0 && fruFulgentLines.Count == 6)
                {
                    if (DistanceSquared(fruFulgentLines[5].Actor.Actor.Position, actor.Actor.Position) <= 1f
                        || DistanceSquared(fruFulgentLines[4].Actor.Actor.Position, actor.Actor.Position) <= 1f)
                        fruFulgentLines.Reverse();
                }
                var fRot = spell.Rotation ?? actor.Actor.Rotation;
                var fDir = new Vector3(MathF.Sin(fRot), 0f, MathF.Cos(fRot));
                var relX = actor.Actor.Position.X - Center.X;
                var relZ = actor.Actor.Position.Z - Center.Z;
                var distBorder = MathF.Sqrt(MathF.Max(0f, 484f - (relX * relX + relZ * relZ) + MathF.Pow(relX * fDir.X + relZ * fDir.Z, 2))) - (relX * fDir.X + relZ * fDir.Z);
                var countEx = Math.Max(1, (int)(distBorder / 5f) + 1);
                fruFulgentExa.Add((actor.Actor.Position, 5f * fDir, fRot, SbUltCastFinish(actor), countEx));
                return true;
            case "P5AkhMorn" when spell.ActionId == 40310u:
                FruP5AkhMornSource = actor;
                fruP5AkhMornAct = SbUltCastFinish(actor, 0.1d);
                return true;
            case "P5ParadiseRegainedBaits" when spell.ActionId is 40233u or 40313u:
                fruParadiseBaitsSource = actor;
                fruParadiseFirstTarget = Actors.GetValueOrDefault(actor.Actor.TargetId);
                fruParadiseCurCleave = fruParadiseCleaveShape;
                fruParadiseCleaveOffset = (spell.ActionId == 40233u ? -60f : 60f) * (MathF.PI / 180f);
                fruParadiseTetherClosest = spell.ActionId == 40233u;
                fruParadiseBaitsAct = SbUltCastFinish(actor, 0.3d);
                return true;
            case "P5PolarizingStrikes" when spell.ActionId is 40316u or 40234u:
                fruPolarSource = actor;
                fruPolarBaitsActive = true;
                return true;
            case "P5PolarizingStrikes" when spell.ActionId is 40317u or 40318u:
                fruPolarBaitsActive = false;
                return true;
        }
        return false;
    }

    private bool FinishFruP345(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (rule.Component == "P3BlackHalo") { fruBlackHaloSource = null; fruBlackHaloTarget = null; return true; }
        if (rule.Component == "P4CrystallizeTimeQuietus" && spell.ActionId == 40281u) { ++FruCtQuietusCasts; return true; }
        return false;
    }

    private void ObserveFruP345Effect(BozjaActor caster, uint action, ulong target, Vector3 position, ulong[]? targets, ushort? rotationInt = null)
    {
        var effectRot = rotationInt is { } ri ? ri * (MathF.Tau / 65535f) - MathF.PI : (caster.Cast?.Rotation ?? caster.Actor.Rotation);
        if (action is 40277u or 40235u && SbUltHas("P3UltimateRelativity") && Now > fruRelNextImminent)
        {
            ++FruRelativityCasts;
            fruRelNextImminent = Now.AddSeconds(2.5d);
        }
        switch (action)
        {
            case 40226u when SbUltHas("P3Junction"): ++FruP3JunctionCasts; break;
            case 40235u:
                if (SbUltHas("P3UltimateRelativitySinboundMeltdownBait")) ++fruRelLaserBaitCasts;
                if (SbUltHas("P3UltimateRelativitySinboundMeltdownAOE"))
                {
                    var rot = SbUltHas("P3UltimateRelativity") ? FruRelLaserRotationAt(caster.Actor.Position) : 0f;
                    for (var i = 1; i < 10; ++i)
                        fruRelMeltdownAoes.Add(EwExMakeCast(SbUltRule("P3UltimateRelativitySinboundMeltdownAOE")!, caster,
                            DawntrailUltimateCatalog.FruRect50x2_5, caster.Actor.Position, effectRot + i * rot, Now.AddSeconds(i + 1)));
                }
                break;
            case 40292u when SbUltHas("P3UltimateRelativitySinboundMeltdownAOE"):
                fruRelMeltdownAoes.RemoveAll(a => DistanceSquared(a.Origin, caster.Actor.Position) <= 1f && MathF.Abs(SbExNormalizeAngle(a.Rotation - effectRot)) <= 0.1f);
                break;
            case 40278u when SbUltHas("P3UltimateRelativityShadoweye"): fruRelEyePositions.Clear(); break;
            case 40287u when SbUltHas("P3ShellCrusher"): fruShellCrusherStacks.Clear(); break;
            case 40290u when SbUltHas("P3BlackHalo"): ++FruBlackHaloCasts; break;
            case 40289u when SbUltHas("P3ApocalypseSpiritTaker") || SbUltHas("P4DarklitDragonsongSpiritTaker") || SbUltHas("P4CrystallizeTimeSpiritTaker"):
                fruSpiritTakerSpreads.Clear(); break;
            case 40297u when SbUltHas("P3Apocalypse"):
                ++FruApocCasts;
                var idx = fruApocAoes.FindIndex(a => DistanceSquared(a.Origin, caster.Actor.Position) <= 1f);
                if (idx >= 0) fruApocAoes.RemoveAt(idx);
                break;
            case 40271u:
                if (SbUltHas("P3ApocalypseDarkWater")) fruApocWaterStacks.Clear();
                if (SbUltHas("P4DarklitDragonsongDarkWater")) fruDarklitWaterStacks.Clear();
                if (SbUltHas("P4CrystallizeTimeDarkWater")) fruCtWaterStacks.Clear();
                break;
            case 40274u:
                if (SbUltHas("P3ApocalypseDarkEruption")) { fruApocEruptionSpreads.Clear(); ++FruApocEruptionFinished; }
                if (SbUltHas("P4CrystallizeTimeDarkEruption")) { ++FruCtEruptionCasts; fruCtEruptionBaits.Clear(); }
                break;
            case 40182u:
                if (SbUltHas("P3DarkestDanceBait")) ++FruDarkestDanceBaitCasts;
                if (SbUltHas("P3DarkestDanceKnockback")) { fruDarkestDanceKbCaster = caster; fruDarkestDanceKbAct = Now.AddSeconds(2.8d); }
                break;
            case 40183u when SbUltHas("P3DarkestDanceKnockback"): ++FruDarkestDanceKbCasts; break;
            case 40238u when SbUltHas("P4AkhRhai"): ++FruAkhRhaiCasts; break;
            case 40190u when SbUltHas("P4DarklitDragonsongPathOfLight"): ++FruP4PathOfLightCasts; break;
            case 40284u or 40285u when SbUltHas("P4SomberDance"):
                ++FruSomberDanceCasts;
                fruSomberAct = Now.AddSeconds(3.2d);
                if (targets != null)
                foreach (var tid in targets)
                {
                    if (Actors.TryGetValue(tid, out var ts) && SbExSlot(ts) is >= 0 and < 64)
                        fruSomberForbidden |= 1UL << SbExSlot(ts);
                }
                break;
            case 40303u when SbUltHas("P4AkhMorn"): ++FruP4AkhMornCasts; break;
            case 40250u when SbUltHas("P4MornAfah"): fruMornAfahStacks.Clear(); break;
            case 40244u when SbUltHas("P4CrystallizeTimeDragonHead"):
                fruCtHeads.RemoveAll(h => ReferenceEquals(h.Head, caster)); break;
            case 40299u:
                if (SbUltHas("P4CrystallizeTimeDragonHead")) ++fruCtHeadMaelstroms;
                if (SbUltHas("P4CrystallizeTimeMaelstrom"))
                {
                    ++FruCtMaelstromCasts;
                    var mi = fruCtMaelstroms.FindIndex(a => DistanceSquared(a.Origin, caster.Actor.Position) <= 1f);
                    if (mi >= 0) fruCtMaelstroms.RemoveAt(mi);
                }
                break;
            case 40277u when SbUltHas("P4CrystallizeTimeUnholyDarkness"): fruCtUnholyStacks.Clear(); break;
            case 40252u or 40253u when SbUltHas("P4CrystallizeTimeTidalLight"):
                var ti = fruCtTidalLines.FindIndex(l => DistanceSquared(l.Pos, caster.Actor.Position) <= 1f);
                if (ti >= 0)
                {
                    var l = fruCtTidalLines[ti];
                    var d = new Vector3(MathF.Sin(l.Dir), 0f, MathF.Cos(l.Dir));
                    if (l.Left - 1 <= 0) fruCtTidalLines.RemoveAt(ti);
                    else fruCtTidalLines[ti] = (l.Pos + 10f * d, l.Dir, Now.AddSeconds(2.1d), l.Left - 1);
                }
                break;
            case 40281u when SbUltHas("P4CrystallizeTimeQuietus"): ++FruCtQuietusCasts; break;
            case 40307u or 40308u or 40118u or 40309u when SbUltHas("P5FulgentBlade"):
                if (Now > fruFulgentNextBundle) { ++FruFulgentCasts; fruFulgentNextBundle = Now.AddSeconds(1d); }
                var fi = fruFulgentExa.FindIndex(l => DistanceSquared(l.Next, caster.Actor.Position) <= 1f);
                if (fi >= 0)
                {
                    var fl = fruFulgentExa[fi];
                    if (fl.Left - 1 <= 0) fruFulgentExa.RemoveAt(fi);
                    else fruFulgentExa[fi] = (fl.Next + fl.Advance, fl.Advance, fl.Rotation, Now.AddSeconds(2d), fl.Left - 1);
                }
                break;
            case 40311u or 40312u when SbUltHas("P5AkhMorn"): FruP5AkhMornSource = null; break;
            case 40320u when SbUltHas("P5ParadiseRegainedTowers"):
                ++FruParadiseTowersCasts;
                if (fruParadiseTowers.Count > 0) fruParadiseTowers.RemoveAt(0);
                break;
            case 40314u or 40315u when SbUltHas("P5ParadiseRegainedBaits"):
                ++FruParadiseBaitsCasts;
                fruParadiseCurCleave = fruParadiseCleaveShape;
                fruParadiseCleaveOffset = (action == 40314u ? -60f : 60f) * (MathF.PI / 180f);
                fruParadiseBaitsAct = Now.AddSeconds(3.7d);
                fruParadiseTetherClosest = !fruParadiseTetherClosest;
                break;
            case 40317u or 40318u when SbUltHas("P5PolarizingStrikes"):
                ++FruPolarizingCasts;
                fruPolarAoes.Add(EwExMakeCast(SbUltRule("P5PolarizingStrikes")!, caster, DawntrailUltimateCatalog.FruRect100x3,
                    caster.Actor.Position, caster.Cast?.Rotation ?? caster.Actor.Rotation, Now.AddSeconds(2d)));
                break;
            case 40119u or 40120u when SbUltHas("P5PolarizingStrikes"):
                ++FruPolarizingCasts;
                fruPolarAoes.Clear();
                break;
            case 40328u when SbUltHas("P5ParadiseLost"): ++FruParadiseLostCasts; break;
        }
    }

    private float FruRelLaserRotationAt(Vector3 pos)
        => fruRelLaserRotations.FirstOrDefault(r => DistanceSquared(r.Origin.Actor.Position, pos) <= 1f).Rotation;

    private void FruRelInitAssignments()
    {
        int eastSuppSlot = -1, eastSuppPrio = -1, eastDdSlot = -1, eastDdPrio = -1;
        int tankIdx = 0, healerIdx = 2, meleeIdx = 4, rangedIdx = 6;
        foreach (var (s, p) in SbExLivingParty(false))
        {
            var r = AlthykTank(p) ? tankIdx++ : EwExHealer(p) ? healerIdx++ : FruIsMelee(p) ? meleeIdx++ : rangedIdx++;
            if (r >= 8 || s is < 0 or >= 64) continue;
            var group = r & 3;
            var supp = FruIsSupport(p);
            if (fruRelStates[s].FireOrder != (supp ? 3 : 1)) continue;
            if (supp) { if (group > eastSuppPrio) { eastSuppPrio = group; eastSuppSlot = s; } }
            else { if (group > eastDdPrio) { eastDdPrio = group; eastDdSlot = s; } }
        }
        var northRad = MathF.Atan2(fruRelNorth.X, fruRelNorth.Z);
        foreach (var (i, p) in SbExLivingParty(false))
        {
            if (i is < 0 or >= 64) continue;
            var supp = FruIsSupport(p);
            var eastSlot = supp ? eastSuppSlot : eastDdSlot;
            bool? preferEast = eastSlot >= 0 ? eastSlot == i : null;
            float offsetDeg = supp
                ? fruRelStates[i].FireOrder switch
                {
                    2 => 90f,
                    3 => preferEast == null ? 0f : preferEast.Value ? -45f : 45f,
                    _ => 0f,
                }
                : fruRelStates[i].FireOrder switch
                {
                    1 => preferEast == null ? 0f : preferEast.Value ? -135f : 135f,
                    2 => -90f,
                    _ => 180f,
                };
            var a = northRad + offsetDeg * MathConstants.DegToRad;
            fruRelStates[i].AssignedDir = new Vector3(MathF.Sin(a), 0f, MathF.Cos(a));
        }
    }

    private Vector3 FruRelSafeSpot(int slot, float range)
    {
        var dir = fruRelStates[slot].AssignedDir;
        var safespot = Center + range * dir;
        var isBaiting = FruRelativityCasts switch
        {
            1 => fruRelStates[slot].LaserOrder == 1,
            3 => fruRelStates[slot].LaserOrder == 2,
            5 => fruRelStates[slot].LaserOrder == 3,
            _ => false,
        };
        if (isBaiting && FruRelLaserRotationAt(safespot) is var rot && rot != 0f)
        {
            var a = MathF.Atan2(dir.X, dir.Z) - 4.5f * rot;
            safespot += 1.5f * new Vector3(MathF.Sin(a), 0f, MathF.Cos(a));
        }
        return safespot;
    }

    private List<EwExBait> FruRelLaserBaits()
    {
        var baits = new List<EwExBait>();
        for (var i = fruRelLaserBaitCasts; i < fruRelLaserRotations.Count; ++i)
        {
            var r = fruRelLaserRotations[i];
            var closest = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, r.Origin.Actor.Position)).Actor;
            if (closest != null) baits.Add(new(r.Origin, closest, DawntrailUltimateCatalog.FruRect60x2_5, r.Activation));
        }
        return baits;
    }

    private List<EwExBait> FruDarklitPathBaits()
    {
        var baits = new List<EwExBait>(4);
        if (fruDarklitPathSource != null && fruDarklitPathForbidden != 0)
            foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, fruDarklitPathSource.Actor.Position)).Take(4))
                baits.Add(new(fruDarklitPathSource, p, DawntrailUltimateCatalog.FruPathOfLightCone, fruDarklitPathAct));
        return baits;
    }

    private List<EwExBait> FruSomberBaits()
    {
        var baits = new List<EwExBait>(1);
        if (fruSomberSource != null)
        {
            var t = FruSomberDanceCasts == 0
                ? SbExLivingParty(false).MaxBy(x => DistanceSquared(x.Actor.Actor.Position, fruSomberSource.Actor.Position)).Actor
                : SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, fruSomberSource.Actor.Position)).Actor;
            if (t != null) baits.Add(new(fruSomberSource, t, DawntrailUltimateCatalog.FruCircle8, fruSomberAct));
        }
        return baits;
    }

    private List<EwExBait> FruParadiseBaits()
    {
        var baits = new List<EwExBait>(2);
        if (fruParadiseBaitsSource != null && fruParadiseCurCleave != null)
        {
            var cTgt = FruParadiseBaitsCasts == 0 ? fruParadiseFirstTarget : Actors.GetValueOrDefault(fruParadiseBaitsSource.Actor.TargetId);
            if (cTgt != null) baits.Add(new(fruParadiseBaitsSource, cTgt, fruParadiseCurCleave, fruParadiseBaitsAct));
            var tTgt = fruParadiseTetherClosest
                ? SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, fruParadiseBaitsSource.Actor.Position)).Actor
                : SbExLivingParty(false).MaxBy(x => DistanceSquared(x.Actor.Actor.Position, fruParadiseBaitsSource.Actor.Position)).Actor;
            if (tTgt != null) baits.Add(new(tTgt, tTgt, DawntrailUltimateCatalog.FruCircle4, fruParadiseBaitsAct));
        }
        return baits;
    }

    private (BozjaActor? Left, BozjaActor? Right) FruPolarBaiters()
    {
        if (fruPolarSource == null || fruPolarAoes.Count != 0 || !fruPolarBaitsActive) return (null, null);
        var (sin, cos) = MathF.SinCos(fruPolarSource.Actor.Rotation);
        var left = new Vector3((float)cos, 0f, -(float)sin);
        BozjaActor? bL = null, bR = null;
        float dL = float.MaxValue, dR = float.MaxValue;
        foreach (var (_, p) in SbExLivingParty(false))
        {
            var off = p.Actor.Position - fruPolarSource.Actor.Position;
            var dSq = off.X * off.X + off.Z * off.Z;
            if (left.X * off.X + left.Z * off.Z > 0f) { if (dSq < dL) { dL = dSq; bL = p; } }
            else { if (dSq < dR) { dR = dSq; bR = p; } }
        }
        return (bL, bR);
    }

    private Vector3 FruFulgentSafeSpot()
    {
        if (fruFulgentExa.Count == 0 || fruFulgentLines.Count != 6) return default;
        var (i1, i2, dist) = FruFulgentCasts switch
        {
            < 2 => (0, 1, 11f),
            2 => (0, 1, 9f),
            3 => (2, 3, 11f),
            4 => (2, 3, 9f),
            5 => (4, 5, 11f),
            _ => (4, 5, 9f),
        };
        var l1 = fruFulgentLines[i1];
        var l2 = fruFulgentLines[i2];
        var p1 = l1.Actor.Actor.Position - dist * l1.Dir;
        var p2 = l2.Actor.Actor.Position - dist * l2.Dir;
        var d1 = SbExOrthoL(l1.Dir);
        var d2 = SbExOrthoL(l2.Dir);
        p1 -= 50f * d1;
        p2 -= 50f * d2;
        var n = SbExOrthoL(d2);
        var ddn = d1.X * n.X + d1.Z * n.Z;
        var off = p1 - p2;
        var odn = off.X * n.X + off.Z * n.Z;
        float t;
        if (ddn == 0f)
            t = odn == 0f ? 0f : float.MaxValue;
        else
        {
            var raw = -odn / ddn;
            t = raw >= 0f ? raw : float.MaxValue;
        }
        return t is > 0f and < 100f ? p1 + t * d1 : default;
    }

    private IEnumerable<BozjaAoe> FruP345Visible(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P3UltimateRelativitySinboundMeltdownAOE":
                foreach (var a in fruRelMeltdownAoes) yield return new(a, false);
                break;
            case "P3UltimateRelativityDarkBlizzard":
                foreach (var s in fruRelBlizzSources)
                    yield return new(EwExMakeCast(rule, s, DawntrailUltimateCatalog.FruDonut3_12, s.Actor.Position, 0f, fruRelBlizzAct), false);
                break;
            case "P3BlackHalo" when !AlthykTank(viewer) && fruBlackHaloSource != null && fruBlackHaloTarget != null:
                var bhRot = MathF.Atan2(fruBlackHaloTarget.Actor.Position.X - fruBlackHaloSource.Actor.Position.X,
                    fruBlackHaloTarget.Actor.Position.Z - fruBlackHaloSource.Actor.Position.Z);
                yield return new(EwExMakeCast(rule, fruBlackHaloSource, DawntrailUltimateCatalog.FruBlackHaloCone,
                    fruBlackHaloSource.Actor.Position, bhRot, fruBlackHaloAct), true);
                break;
            case "P3Apocalypse":
                var apocShown = 0;
                foreach (var a in fruApocAoes)
                {
                    yield return new(a, false);
                    if (++apocShown == 6) break;
                }
                break;
            case "P4DarklitDragonsongBrightHunger":
                foreach (var a in DtSavTowerVisible(viewer, rule, fruDarklitTowers)) yield return a;
                break;
            case "P4AkhRhai":
                foreach (var a in fruAkhRhaiAoes) yield return new(a, false);
                break;
            case "P4CrystallizeTimeMaelstrom":
                var mShown = 0;
                foreach (var a in fruCtMaelstroms)
                {
                    yield return new(a, false);
                    if (++mShown == 2) break;
                }
                break;
            case "P4CrystallizeTimeTidalLight":
                foreach (var l in fruCtTidalLines)
                {
                    yield return new(EwExMakeCast(rule, Primary ?? viewer, DawntrailUltimateCatalog.FruRect10x20, l.Pos, l.Dir, l.Act), true);
                    if (l.Left > 1)
                    {
                        var nxt = l.Pos + 10f * new Vector3(MathF.Sin(l.Dir), 0f, MathF.Cos(l.Dir));
                        yield return new(EwExMakeCast(rule, Primary ?? viewer, DawntrailUltimateCatalog.FruRect10x20, nxt, l.Dir, l.Act.AddSeconds(2.1d)), false);
                    }
                }
                break;
            case "P5FulgentBlade":
                foreach (var l in fruFulgentExa)
                    yield return new(EwExMakeCast(rule, Primary ?? viewer, DawntrailUltimateCatalog.FruRect5x40, SbExQuantized(l.Next), l.Rotation, l.NextExp), false);
                break;
            case "P5ParadiseRegainedTowers":
                foreach (var a in DtSavTowerVisible(viewer, rule, fruParadiseTowers)) yield return a;
                break;
            case "P5PolarizingStrikes":
                foreach (var a in fruPolarAoes) yield return new(a, false);
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> FruP345ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P3UltimateRelativityDarkFireUnholyDarkness":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruRelDfUdStacks, fruRelDfUdSpreads)) yield return (o.Cast, o.Safe, false);
                break;
            case "P3UltimateRelativitySinboundMeltdownBait":
                foreach (var b in FruRelLaserBaits())
                    if (ReferenceEquals(b.Target, viewer))
                    {
                        var rot = MathF.Atan2(b.Target.Actor.Position.X - b.Source.Actor.Position.X,
                            b.Target.Actor.Position.Z - b.Source.Actor.Position.Z);
                        yield return (EwExMakeCast(rule, b.Source, b.Shape, b.Source.Actor.Position, rot, b.Activation), false, false);
                    }
                break;
            case "P3UltimateRelativityShadoweye" when slot is >= 0 and < 64 && SbUltHas("P3UltimateRelativity") && fruRelStates[slot].ReturnPos != default:
                yield return (EwExMakeCast(rule, viewer, DawntrailUltimateCatalog.FruCircle1, fruRelStates[slot].ReturnPos, viewer.Actor.Rotation, default), false, true);
                break;
            case "P3ShellCrusher":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruShellCrusherStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "P3BlackHalo" when AlthykTank(viewer) && fruBlackHaloSource != null && fruBlackHaloTarget != null:
                var bhRot = MathF.Atan2(fruBlackHaloTarget.Actor.Position.X - fruBlackHaloSource.Actor.Position.X,
                    fruBlackHaloTarget.Actor.Position.Z - fruBlackHaloSource.Actor.Position.Z);
                yield return (EwExMakeCast(rule, fruBlackHaloSource, DawntrailUltimateCatalog.FruBlackHaloCone,
                    fruBlackHaloSource.Actor.Position, bhRot, fruBlackHaloAct), !ReferenceEquals(fruBlackHaloTarget, viewer), false);
                break;
            case "P3ApocalypseSpiritTaker" or "P4DarklitDragonsongSpiritTaker" or "P4CrystallizeTimeSpiritTaker":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], fruSpiritTakerSpreads)) yield return (o.Cast, o.Safe, false);
                break;
            case "P3ApocalypseDarkWater":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruApocWaterStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "P3ApocalypseDarkEruption":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], fruApocEruptionSpreads)) yield return (o.Cast, o.Safe, false);
                if (fruApocStarting is { } apSt)
                {
                    var mDir = SbExNormalizeAngle(apSt - fruApocRot);
                    var rPos = new Vector3(10f * MathF.Sin(mDir), 0f, 10f * MathF.Cos(mDir));
                    yield return (EwExMakeCast(rule, viewer, DawntrailUltimateCatalog.FruCircle1, Center + rPos, 0f, default), false, false);
                    yield return (EwExMakeCast(rule, viewer, DawntrailUltimateCatalog.FruCircle1, Center - rPos, 0f, default), false, false);
                }
                break;
            case "P3DarkestDanceBait":
                var ddBaits = new List<EwExBait>(1);
                if (fruDarkestDanceBaitSource != null && SbExLivingParty(false).MaxBy(x => DistanceSquared(x.Actor.Actor.Position, fruDarkestDanceBaitSource.Actor.Position)).Actor is { } ddT)
                    ddBaits.Add(new(fruDarkestDanceBaitSource, ddT, DawntrailUltimateCatalog.FruCircle8, fruDarkestDanceBaitAct));
                foreach (var o in EwExBaitOutlines(viewer, rule, ddBaits, true)) yield return (o.Cast, o.Safe, false);
                break;
            case "P4Preposition":
                if (FruBossP4Usurper() is { } u4)
                    yield return (EwExMakeCast(rule, u4, DawntrailUltimateCatalog.FruCircle1, u4.Actor.Position, 0f, default), true, false);
                break;
            case "P4FragmentOfFate":
                foreach (var f in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x45B1u))
                    yield return (EwExMakeCast(rule, f, new CircleTemplate(f.Actor.HitboxRadius), f.Actor.Position, 0f, default), false, true);
                break;
            case "P4DarklitDragonsongPathOfLight":
                foreach (var o in EwExBaitOutlines(viewer, rule, FruDarklitPathBaits(), false)) yield return (o.Cast, o.Safe, false);
                break;
            case "P4DarklitDragonsongDarkWater" when fruDarklitWaterShow:
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruDarklitWaterStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "P4SomberDance":
                foreach (var o in EwExBaitOutlines(viewer, rule, FruSomberBaits(), true)) yield return (o.Cast, o.Safe, false);
                break;
            case "P4AkhMorn":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruP4AkhMornStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "P4MornAfah":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruMornAfahStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "P4CrystallizeTimeDarkWater":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruCtWaterStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "P4CrystallizeTimeDarkEruption":
                foreach (var o in EwExBaitOutlines(viewer, rule, fruCtEruptionBaits, true)) yield return (o.Cast, o.Safe, false);
                break;
            case "P4CrystallizeTimeUnholyDarkness":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruCtUnholyStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "P4CrystallizeTimeRewind" when !FruCtRewindDone && fruCtTidalStarts.Count > 0:
                yield return (EwExMakeCast(rule, viewer, DawntrailUltimateCatalog.FruCircle1, Center + 0.5f * fruCtTidalOffsetSum, 0f, default), false, false);
                break;
            case "P5FulgentBlade" when FruFulgentSafeSpot() is var fs && fs != default:
                yield return (EwExMakeCast(rule, viewer, DawntrailUltimateCatalog.FruCircle1, fs, 0f, default), true, false);
                break;
            case "P5AkhMorn":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, fruP5AkhMornStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "P5ParadiseRegainedBaits":
                var pBaitsOut = FruParadiseBaits();
                for (var bi = 0; bi < pBaitsOut.Count; ++bi)
                {
                    var b = pBaitsOut[bi];
                    if (!ReferenceEquals(b.Target, viewer)) continue;
                    var rot = bi == 0
                        ? MathF.Atan2(b.Target.Actor.Position.X - b.Source.Actor.Position.X, b.Target.Actor.Position.Z - b.Source.Actor.Position.Z) + fruParadiseCleaveOffset
                        : 0f;
                    var origin = bi == 0 ? b.Source.Actor.Position : b.Target.Actor.Position;
                    yield return (EwExMakeCast(rule, b.Source, b.Shape, origin, rot, b.Activation), false, false);
                }
                break;
            case "P5PolarizingStrikes" when fruPolarSource != null && fruPolarBaitsActive:
                var (bL, bR) = FruPolarBaiters();
                if (bL != null)
                {
                    var rot = MathF.Atan2(bL.Actor.Position.X - fruPolarSource.Actor.Position.X, bL.Actor.Position.Z - fruPolarSource.Actor.Position.Z);
                    var forb = slot is >= 0 and < 64 && (fruPolarForbiddenLight & (1UL << slot)) != 0;
                    yield return (EwExMakeCast(rule, fruPolarSource, DawntrailUltimateCatalog.FruRect100x3, fruPolarSource.Actor.Position, rot, default), !forb, false);
                }
                if (bR != null)
                {
                    var rot = MathF.Atan2(bR.Actor.Position.X - fruPolarSource.Actor.Position.X, bR.Actor.Position.Z - fruPolarSource.Actor.Position.Z);
                    var forb = slot is >= 0 and < 64 && (fruPolarForbiddenDark & (1UL << slot)) != 0;
                    yield return (EwExMakeCast(rule, fruPolarSource, DawntrailUltimateCatalog.FruRect100x3, fruPolarSource.Actor.Position, rot, default), !forb, false);
                }
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool NoColor)> FruP345ForegroundLines(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        if (rule.Component == "P4DarklitDragonsong")
            foreach (var (from, to) in fruDarklitTethers)
                yield return (from.Actor.Position, to.Actor.Position, true, false);
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> FruP345Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        var imm = new DateTime[3];
        if (slot is >= 0 and < 64) { imm[0] = immunity[slot, 0]; imm[1] = immunity[slot, 1]; imm[2] = immunity[slot, 2]; }

        switch (rule.Component)
        {
            case "P3DarkestDanceKnockback" when fruDarkestDanceKbCaster != null:
                foreach (var (from, to) in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, imm,
                    [(fruDarkestDanceKbCaster.Actor.Position, 21f, fruDarkestDanceKbAct, null, 0f, FruKbKind.AwayFromOrigin, true)]))
                    yield return (from, to, false);
                break;
            case "P4CrystallizeTimeDarkAero" when fruCtAeroSources.Count > 0:
                var aeroKb = fruCtAeroSources.Where(s => !ReferenceEquals(s, viewer))
                    .Select(s => (s.Actor.Position, 30f, fruCtAeroAct, (GeometryTemplate?)new CircleTemplate(15f), 0f, FruKbKind.AwayFromOrigin, false));
                foreach (var (from, to) in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, imm, aeroKb))
                    yield return (from, to, false);
                break;
            case "P4CrystallizeTimeRewind" when !FruCtRewindDone && slot is >= 0 and < 64 && SbUltHas("P4CrystallizeTime") && (fruCtMechanics[slot] is FruCtMechanic.None ? false : false):
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool ObjectColor, bool CyanColor)> FruP345ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        if (rule.Component == "P3BlackHalo" && fruBlackHaloTarget != null)
            yield return (fruBlackHaloTarget, false, false, true);
        if (rule.Component == "P4FragmentOfFate")
            foreach (var f in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x45B1u))
                yield return (f, true, true, false);
    }

    private IEnumerable<BozjaHint> FruP345Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P3UltimateRelativity" when slot is >= 0 and < 64 && fruRelStates[slot].RewindOrder != 0:
                var supp = FruIsSupport(viewer);
                var steps = Enumerable.Range(FruRelativityCasts, Math.Max(0, 7 - FruRelativityCasts)).Select(i => i switch
                {
                    0 => fruRelStates[slot].FireOrder == 1 ? "Out" : "Stack",
                    1 => fruRelStates[slot].LaserOrder == 1 ? "Laser" : fruRelStates[slot].HaveDarkEruption ? "Hourglass" : "Mid",
                    2 => fruRelStates[slot].FireOrder == 2 ? "Out" : "Stack",
                    3 => fruRelStates[slot].LaserOrder == 2 ? "Laser" : fruRelStates[slot].RewindOrder == 2 ? "Mid" : "Chill",
                    4 => fruRelStates[slot].FireOrder == 3 ? "Out" : "Stack",
                    5 => fruRelStates[slot].LaserOrder == 3 ? "Laser" : "Chill",
                    _ => "Look out",
                });
                yield return new(string.Join(" > ", steps), false);
                break;
            case "P3UltimateRelativityDarkFireUnholyDarkness":
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruRelDfUdStacks, fruRelDfUdSpreads)) yield return h;
                break;
            case "P3UltimateRelativitySinboundMeltdownBait":
                var lBaits = FruRelLaserBaits();
                if (lBaits.Count > 0 && slot is >= 0 and < 64)
                {
                    var curOrder = fruRelLaserBaitCasts < 3 ? 1 : fruRelLaserBaitCasts < 6 ? 2 : fruRelLaserBaitCasts < 8 ? 3 : 0;
                    var shouldBait = fruRelStates[slot].LaserOrder == curOrder;
                    var isBaiting = lBaits.Any(b => ReferenceEquals(b.Target, viewer));
                    if (isBaiting != shouldBait)
                        yield return new(shouldBait ? "Bait laser!" : "GTFO from hourglass!");
                    foreach (var b in lBaits)
                    {
                        if (ReferenceEquals(b.Target, viewer)) continue;
                        var rot = MathF.Atan2(b.Target.Actor.Position.X - b.Source.Actor.Position.X, b.Target.Actor.Position.Z - b.Source.Actor.Position.Z);
                        if (b.Shape.Resolve(b.Source.Actor.Position, rot, null).Contains(viewer.Actor.Position, 0f))
                        { yield return new("GTFO from baited aoe!"); break; }
                    }
                }
                break;
            case "P3UltimateRelativityShadoweye":
                var pos = slot is >= 0 and < 64 && SbUltHas("P3UltimateRelativity") && fruRelStates[slot].ReturnPos != default
                    ? fruRelStates[slot].ReturnPos : viewer.Actor.Position;
                foreach (var eye in fruRelEyePositions)
                {
                    if (eye == pos) continue;
                    var dx = eye.X - pos.X;
                    var dz = eye.Z - pos.Z;
                    var dist = MathF.Sqrt(dx * dx + dz * dz);
                    var dot = MathF.Sin(viewer.Actor.Rotation) * dx + MathF.Cos(viewer.Actor.Rotation) * dz;
                    if (dist > 1e-5f && dot / dist >= 0.707107f) { yield return new("Turn away from gaze!"); break; }
                }
                break;
            case "P3ShellCrusher":
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruShellCrusherStacks, [])) yield return h;
                break;
            case "P3BlackHalo" when fruBlackHaloSource != null && fruBlackHaloTarget != null:
            {
                var bhConeRot = MathF.Atan2(fruBlackHaloTarget.Actor.Position.X - fruBlackHaloSource.Actor.Position.X,
                    fruBlackHaloTarget.Actor.Position.Z - fruBlackHaloSource.Actor.Position.Z);
                var bhResolved = DawntrailUltimateCatalog.FruBlackHaloCone.Resolve(fruBlackHaloSource.Actor.Position, bhConeRot, null);
                if (ReferenceEquals(fruBlackHaloTarget, viewer))
                {
                    var otherTanksInAoe = SbExLivingParty(false).Any(x => !ReferenceEquals(x.Actor, viewer) && AlthykTank(x.Actor) && bhResolved.Contains(x.Actor.Actor.Position, 0f));
                    yield return new("Stack with other tanks or press invuln!", !otherTanksInAoe);
                }
                else if (AlthykTank(viewer))
                {
                    yield return new("Stack with tank!", !bhResolved.Contains(viewer.Actor.Position, 0f));
                }
                else
                {
                    yield return new("GTFO from tank!", bhResolved.Contains(viewer.Actor.Position, 0f));
                }
                break;
            }
            case "P3ApocalypseSpiritTaker" or "P4DarklitDragonsongSpiritTaker" or "P4CrystallizeTimeSpiritTaker":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], fruSpiritTakerSpreads)) yield return h;
                break;
            case "P3ApocalypseDarkWater":
                if (slot is >= 0 and < 64 && fruApocWaterStates[slot].Order > 0)
                    yield return new($"Order: {fruApocWaterStates[slot].Order}", false);
                break;
            case "P3ApocalypseDarkEruption":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], fruApocEruptionSpreads)) yield return h;
                break;
            case "P3DarkestDanceBait":
                var ddBaits = new List<EwExBait>(1);
                if (fruDarkestDanceBaitSource != null && SbExLivingParty(false).MaxBy(x => DistanceSquared(x.Actor.Actor.Position, fruDarkestDanceBaitSource.Actor.Position)).Actor is { } ddT)
                    ddBaits.Add(new(fruDarkestDanceBaitSource, ddT, DawntrailUltimateCatalog.FruCircle8, fruDarkestDanceBaitAct));
                foreach (var h in EwExBaitHints(viewer, ddBaits, true, 0)) yield return h;
                break;
            case "P3DarkestDanceKnockback":
                if (FruP345Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
            case "P4DarklitDragonsongBrightHunger":
                foreach (var h in DtSavTowerHints(viewer, fruDarklitTowers)) yield return h;
                break;
            case "P4DarklitDragonsongPathOfLight":
                var pathBaits = FruDarklitPathBaits();
                if (pathBaits.Count > 0)
                {
                    var idx = pathBaits.FindIndex(b => ReferenceEquals(b.Target, viewer));
                    var forb = slot is >= 0 and < 64 && (fruDarklitPathForbidden & (1UL << slot)) != 0;
                    if (forb) { if (idx >= 0) yield return new("Stay farther away!"); }
                    else
                    {
                        if (idx < 0) yield return new("Stay closer to bait!");
                        else
                        {
                            var b = pathBaits[idx];
                            var rot = MathF.Atan2(b.Target.Actor.Position.X - b.Source.Actor.Position.X, b.Target.Actor.Position.Z - b.Source.Actor.Position.Z);
                            var cone = b.Shape.Resolve(b.Source.Actor.Position, rot, null);
                            if (SbExLivingParty(false).Any(x => !ReferenceEquals(x.Actor, b.Target) && cone.Contains(x.Actor.Actor.Position, 0f)))
                                yield return new("Bait cone away from raid!");
                        }
                    }
                    foreach (var b in pathBaits)
                    {
                        if (ReferenceEquals(b.Target, viewer)) continue;
                        var rot = MathF.Atan2(b.Target.Actor.Position.X - b.Source.Actor.Position.X, b.Target.Actor.Position.Z - b.Source.Actor.Position.Z);
                        if (b.Shape.Resolve(b.Source.Actor.Position, rot, null).Contains(viewer.Actor.Position, 0f))
                        { yield return new("GTFO from baited cone!"); break; }
                    }
                }
                break;
            case "P4DarklitDragonsongDarkWater" when fruDarklitWaterShow:
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruDarklitWaterStacks, [])) yield return h;
                break;
            case "P4SomberDance":
                foreach (var h in EwExBaitHints(viewer, FruSomberBaits(), true, 0)) yield return h;
                break;
            case "P4AkhMorn":
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruP4AkhMornStacks, [])) yield return h;
                break;
            case "P4MornAfah":
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruMornAfahStacks, [])) yield return h;
                break;
            case "P4CrystallizeTimeDarkWater":
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruCtWaterStacks, [])) yield return h;
                break;
            case "P4CrystallizeTimeDarkEruption":
                foreach (var h in EwExBaitHints(viewer, fruCtEruptionBaits, true, 0)) yield return h;
                break;
            case "P4CrystallizeTimeDarkAero":
                if (FruP345Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
            case "P4CrystallizeTimeUnholyDarkness":
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruCtUnholyStacks, [])) yield return h;
                break;
            case "P5AkhMorn":
                foreach (var h in EwExUniformStackSpreadHints(viewer, fruP5AkhMornStacks, [])) yield return h;
                break;
            case "P5ParadiseRegainedTowers":
                foreach (var h in DtSavTowerHints(viewer, fruParadiseTowers)) yield return h;
                break;
            case "P5ParadiseRegainedBaits":
                var pBaits = FruParadiseBaits();
                var pForb = slot is >= 0 and < 64 && !AlthykTank(viewer);
                if (!pForb && pBaits.Count == 2 && fruParadiseBaitsSource != null && fruParadiseFirstTarget != null)
                {
                    var isFirst = ReferenceEquals(viewer, fruParadiseFirstTarget);
                    if (fruParadiseBaitsSource.Actor.TargetId == fruParadiseFirstTarget.Actor.Id)
                        yield return new(isFirst ? "Pass aggro!" : "Taunt!");
                    var shouldBaitTether = isFirst == (FruParadiseBaitsCasts > 0);
                    if (shouldBaitTether && !ReferenceEquals(pBaits[1].Target, viewer))
                        yield return new(fruParadiseTetherClosest ? "Go closer!" : "Go farther!");
                }
                foreach (var h in EwExBaitHints(viewer, pBaits, false, 0)) yield return h;
                break;
            case "P5PolarizingStrikes" when fruPolarSource != null && fruPolarBaitsActive:
                var (bL, bR) = FruPolarBaiters();
                var pForbMask = (fruPolarForbiddenLight | fruPolarForbiddenDark);
                if ((ReferenceEquals(bL, viewer) || ReferenceEquals(bR, viewer)) && slot is >= 0 and < 64 && (pForbMask & (1UL << slot)) != 0)
                    yield return new("Hide behind party!");
                var inL = bL != null && (ReferenceEquals(bL, viewer) || DawntrailUltimateCatalog.FruRect100x3.Resolve(
                    fruPolarSource.Actor.Position, MathF.Atan2(bL.Actor.Position.X - fruPolarSource.Actor.Position.X, bL.Actor.Position.Z - fruPolarSource.Actor.Position.Z), null)
                    .Contains(viewer.Actor.Position, 0f));
                var inR = bR != null && (ReferenceEquals(bR, viewer) || DawntrailUltimateCatalog.FruRect100x3.Resolve(
                    fruPolarSource.Actor.Position, MathF.Atan2(bR.Actor.Position.X - fruPolarSource.Actor.Position.X, bR.Actor.Position.Z - fruPolarSource.Actor.Position.Z), null)
                    .Contains(viewer.Actor.Position, 0f));
                if (inL == inR) yield return new("Stay in group!");
                else if (slot is >= 0 and < 64 && ((inL ? fruPolarForbiddenLight : fruPolarForbiddenDark) & (1UL << slot)) != 0)
                    yield return new("Go to correct group!");
                break;
        }
    }

    private IEnumerable<string> FruP345GlobalHints(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        if (rule.Component == "P4MornAfahHPCheck" && FruBossP4Usurper() is { } u && FruBossP4Oracle() is { } o && u.Actor.MaxHp > 0)
        {
            var diff = (int)(u.Actor.Hp - o.Actor.Hp) * 100.0f / u.Actor.MaxHp;
            yield return $"Usurper HP: {(diff > 0f ? "+" : "")}{diff:f1}%";
        }
    }

    private IEnumerable<BozjaZone> FruP345Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "P3UltimateRelativity" when slot is >= 0 and < 64 && fruRelStates[slot].AssignedDir != default:
                ref readonly var relState = ref fruRelStates[slot];
                var range = FruRelativityCasts switch
                {
                    0 => relState.FireOrder == 1 ? 12f : 1f,
                    1 => relState.LaserOrder == 1 ? 9.5f : relState.HaveDarkEruption ? 9f : 1f,
                    2 => relState.FireOrder == 2 ? 12f : 1f,
                    3 => relState.LaserOrder == 2 ? 9.5f : relState.RewindOrder == 2 ? 2f : -1f,
                    4 => relState.FireOrder == 3 ? 12f : 1f,
                    5 => relState.LaserOrder == 3 ? 9.5f : -1f,
                    _ => -1f,
                };
                switch (range)
                {
                    case 12f:
                        if (Now < fruRelNextImminent)
                        {
                            yield return new("fru/p3/rel/outwait", rule.Component, fruRelNextImminent,
                                new SbExInvertedCircleSdfTemplate(FruRelSafeSpot(slot, 9f), 1f), default, 0f);
                        }
                        else
                        {
                            var avoidBlizz = FruRelativityCasts == 2;
                            foreach (var (i, p) in SbExLivingParty(false))
                                if (i != slot && i is >= 0 and < 64)
                                    yield return new($"fru/p3/rel/spread/{p.BirthOrder}", rule.Component, default,
                                        new SbExCircleSdfTemplate(p.Actor.Position, avoidBlizz && fruRelStates[i].HaveDarkBlizzard ? 12f : 8f), default, 0f);
                            if (SbUltHas("P3UltimateRelativitySinboundMeltdownAOE"))
                                foreach (var laser in fruRelMeltdownAoes)
                                    yield return new($"fru/p3/rel/laser/{laser.Origin.X:F1},{laser.Origin.Z:F1},{laser.Activation.Ticks}",
                                        rule.Component, laser.Activation, laser.Shape, laser.Origin, laser.Rotation);
                        }
                        break;
                    case 9.5f:
                    case 9f:
                    case 2f:
                        yield return new("fru/p3/rel/spot", rule.Component, fruRelNextImminent,
                            new FruPrecisePositionSdf(FruRelSafeSpot(slot, range), new Vector3(0f, 0f, 1f), 0.5f, viewer.Actor.Position, 0.1f), default, 0f);
                        break;
                    default:
                        var dest = FruRelativityCasts >= 6 ? FruRelSafeSpot(slot, range) : Center;
                        yield return new("fru/p3/rel/mid", rule.Component, fruRelNextImminent,
                            new FruPrecisePositionSdf(dest, new Vector3(0f, 0f, 1f), 0.5f, viewer.Actor.Position, 0.1f), default, 0f);
                        break;
                }
                break;
            case "P3ShellCrusher":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, fruShellCrusherStacks, [])) yield return z;
                break;
            case "P3BlackHalo" when fruBlackHaloSource != null && fruBlackHaloTarget != null && !ReferenceEquals(fruBlackHaloTarget, viewer):
                var bhRot = MathF.Atan2(fruBlackHaloTarget.Actor.Position.X - fruBlackHaloSource.Actor.Position.X,
                    fruBlackHaloTarget.Actor.Position.Z - fruBlackHaloSource.Actor.Position.Z);
                var (bhSin, bhCos) = MathF.SinCos(bhRot);
                var halfRad = 45f * (MathF.PI / 180f);
                GeometryTemplate shape = AlthykTank(viewer)
                    ? new DtExInvertedConeSdfTemplate(fruBlackHaloSource.Actor.Position, 60f, bhRot, halfRad)
                    : DawntrailUltimateCatalog.FruBlackHaloCone;
                yield return new("fru/p3/blackhalo", rule.Component, fruBlackHaloAct, shape,
                    AlthykTank(viewer) ? default : fruBlackHaloSource.Actor.Position, AlthykTank(viewer) ? 0f : bhRot);
                break;
            case "P3ApocalypseSpiritTaker" or "P4DarklitDragonsongSpiritTaker" or "P4CrystallizeTimeSpiritTaker":
                foreach (var s in fruSpiritTakerSpreads)
                    if (!ReferenceEquals(s.Target, viewer))
                    {
                        var dir = FruNormalizedMovement(s.Target);
                        yield return new($"fru/st/{rule.Component}/{s.Target.BirthOrder}", rule.Component, s.Activation,
                            new EwExCapsuleSdfTemplate(s.Target.Actor.Position, dir.X, dir.Z, 2f, s.Radius + 1f), default, 0f);
                    }
                if (rule.Component == "P3ApocalypseSpiritTaker")
                    yield return new("fru/p3/apocst/center", rule.Component, DateTime.MaxValue, new SbExCircleSdfTemplate(Center, 6f), default, 0f);
                break;
            case "P4Preposition":
                foreach (var u in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x45A9u))
                    yield return new($"fru/p4/prep/{u.BirthOrder}", rule.Component, DateTime.MaxValue, new SbExInvertedCircleSdfTemplate(u.Actor.Position, 8f), default, 0f);
                break;
            case "P4AkhRhai":
                foreach (var a in fruAkhRhaiAoes)
                    yield return new($"fru/p4/akhrhai/{a.Origin.X:F1},{a.Origin.Z:F1}", rule.Component, a.Activation, a.Shape, a.Origin, 0f);
                if (fruAkhRhaiAoes.Count == 0)
                {
                    var d = 10f * 0.70710677f;
                    var off = new Vector3(d, 0f, d);
                    yield return new("fru/p4/akhrhai/pre", rule.Component, DateTime.MaxValue,
                        new FruInvertedUnionSdf([new SbExCircleSdfTemplate(Center + off, 1f), new SbExCircleSdfTemplate(Center - off, 1f)]), default, 0f);
                }
                break;
            case "P4DarklitDragonsongBrightHunger":
                foreach (var z in DtSavTowerNavigation(viewer, rule, fruDarklitTowers, "fru/p4/bh")) yield return z;
                break;
            case "P4DarklitDragonsongPathOfLight":
                foreach (var z in EwExBaitNavigation(viewer, rule, FruDarklitPathBaits(), false)) yield return z;
                break;
            case "P4HallowedWings":
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    yield return new($"fru/p4/hw/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                break;
            case "P4SomberDance":
                foreach (var z in EwExBaitNavigation(viewer, rule, FruSomberBaits(), true)) yield return z;
                break;
            case "P4AkhMorn":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, fruP4AkhMornStacks, [])) yield return z;
                break;
            case "P4MornAfah":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, fruMornAfahStacks, [])) yield return z;
                break;
            case "P4CrystallizeTimeTidalLight":
                foreach (var l in fruCtTidalLines)
                    yield return new($"fru/p4/tidal/{l.Pos.X:F1},{l.Pos.Z:F1},{l.Dir:F2}", rule.Component, l.Act, DawntrailUltimateCatalog.FruRect10x20, l.Pos, l.Dir);
                break;
            case "P5FulgentBlade":
                foreach (var l in fruFulgentExa)
                    yield return new($"fru/p5/fulgent/{l.Next.X:F1},{l.Next.Z:F1},{l.Rotation:F2}", rule.Component, l.NextExp, DawntrailUltimateCatalog.FruRect5x40, SbExQuantized(l.Next), l.Rotation);
                if (fruFulgentExa.Count != 0 && FruFulgentCasts <= 6 && FruFulgentSafeSpot() is var ss && ss != default)
                    yield return new("fru/p5/fulgent/safe", rule.Component, DateTime.MaxValue, new SbExInvertedCircleSdfTemplate(ss, 1f), default, 0f);
                break;
            case "P5ParadiseRegainedTowers":
                foreach (var z in DtSavTowerNavigation(viewer, rule, fruParadiseTowers, "fru/p5/pr")) yield return z;
                break;
            case "P5PolarizingStrikes" when fruPolarSource != null:
                if (fruPolarAoes.Count > 0)
                {
                    foreach (var a in fruPolarAoes)
                        yield return new($"fru/p5/polar/{a.Rotation:F3}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                }
                else if (fruPolarBaitsActive)
                {
                    var pAssign = FruBanishRoleIndex(viewer);
                    int[] pSpots = [0, 4, 3, 7, 1, 5, 2, 6];
                    var role = pAssign is >= 0 and < 8 ? pSpots[pAssign] : -1;
                    if (role >= 0)
                    {
                        var left = role < 4;
                        var order = role & 3;
                        var curOrder = FruPolarizingCasts >> 2;
                        var front = curOrder == order;
                        if (curOrder > order) left ^= true;
                        var dist = front ? 5f : 9f;
                        var dirRad = fruPolarSource.Actor.Rotation + (left ? 135f : -135f) * (MathF.PI / 180f);
                        yield return new("fru/p5/polar/spot", rule.Component, DateTime.MaxValue,
                            new SbExInvertedCircleSdfTemplate(fruPolarSource.Actor.Position + dist * new Vector3(MathF.Sin(dirRad), 0f, MathF.Cos(dirRad)), 1f), default, 0f);
                    }
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> FruP345Damage(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "P3ShellCrusher":
                foreach (var d in EwExUniformStackSpreadDamage(fruShellCrusherStacks, [])) yield return d;
                break;
            case "P3BlackHalo" when fruBlackHaloSource != null:
                foreach (var d in TeaSharedTankbusterDamage(fruBlackHaloSource, fruBlackHaloAct)) yield return d;
                break;
            case "P3ApocalypseSpiritTaker" or "P4DarklitDragonsongSpiritTaker" or "P4CrystallizeTimeSpiritTaker":
                foreach (var d in EwExUniformStackSpreadDamage([], fruSpiritTakerSpreads)) yield return d;
                break;
            case "P3ApocalypseDarkEruption":
                foreach (var d in EwExUniformStackSpreadDamage([], fruApocEruptionSpreads)) yield return d;
                break;
            case "P4AkhMorn":
                foreach (var d in EwExUniformStackSpreadDamage(fruP4AkhMornStacks, [])) yield return d;
                break;
            case "P4MornAfah":
                foreach (var d in EwExUniformStackSpreadDamage(fruMornAfahStacks, [])) yield return d;
                break;
            case "P4CrystallizeTimeDarkWater":
                foreach (var d in EwExUniformStackSpreadDamage(fruCtWaterStacks, [])) yield return d;
                break;
            case "P4CrystallizeTimeUnholyDarkness":
                foreach (var d in EwExUniformStackSpreadDamage(fruCtUnholyStacks, [])) yield return d;
                break;
        }
    }
}
