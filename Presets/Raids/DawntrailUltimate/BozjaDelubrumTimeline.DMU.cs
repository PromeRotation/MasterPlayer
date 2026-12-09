using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void BuildDMU()
    {
        switch (encounter.StormbloodUltimatePhase)
        {
            case 0:
                BuildDMUPhase1(0u);
                break;
            case 1:
                BuildDMUPhase2(0u);
                break;
            case 2:
                BuildDMUPhase3(0u);
                break;
            case 3:
                BuildDMUPhase4(0u);
                break;
            case 4:
                BuildDMUPhase5(0u);
                break;
        }
    }

    private void BuildDMUPhase1(uint id)
    {
        DmuP1RevoltingRuinIII(id, 10.1f);
        DmuP1GravenImage(id + 0x1000u, 7.7f);
        DmuP1Gravitas(id + 0x2000u, 4.0f);
        DmuP1TeleTrouncing(id + 0x3000u, 6.8f);
        SbUltTargetable(id + 0x1000u, () => encounter.DmuBossP1(), false, 11.0f, "Boss disappears");
    }

    private void DmuP1RevoltingRuinIII(uint id, float delay)
    {
        SbUltCast(id, () => encounter.DmuBossP1(), 50179u, delay, 5.0f, true, "1st Tankbuster",
            hints: ScriptTimelineHint.Tankbuster, enter: EnterSbUlt("RevoltingRuinIII"));
        SbUltCond(id + 0x05u, 3.25f, "2nd Tankbuster", () => encounter.DmuP1RevoltingCasts > 1,
            hints: ScriptTimelineHint.Tankbuster, exit: ExitSbUlt("RevoltingRuinIII"));
    }

    private void DmuP1GravenImage(uint id, float delay)
    {
        SbUltCast(id + 0x10u, () => encounter.DmuBossP1(), 48370u, delay, 3.0f, true, "Graven Image",
            enter: EnterSbUlt("GravenImage", "BlizzardSafeSpots", "StackSpreadOrbs"));
        SbUltCastStart(id + 0x20u, () => encounter.DmuBossP1(), 47764u, 3.2f, true);
        SbUltCond(id + 0x30u, 2.6f, "Knockbacks", () => encounter.DmuP1GravenImageCasts > 0,
            exit: ExitSbUlt("GravenImage"));
        SbUltCond(id + 0x40u, 2.3f, "Blizzard safe spots", () => encounter.DmuP1BlizzardCasts > 0,
            exit: ExitSbUlt("BlizzardSafeSpots"));
        SbUltCond(id + 0x41u, 0.8f, "Stack / Spread", () => !encounter.DmuP1StackSpreadActive,
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("WaveCannon");
            },
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("StackSpreadOrbs");
                encounter.ActivateStormbloodUltimateRule("DoubleTroubleTrapKnockback");
                encounter.ActivateStormbloodUltimateRule("DoubleTroubleTrapStacks");
            });
        SbUltCond(id + 0x50u, 4.2f, "Wave Cannon Spreads", () => encounter.DmuP1WaveCannonCasts > 0,
            enter: EnterSbUlt("WaveCannonTowers"),
            exit: ExitSbUlt("WaveCannon"));
        SbUltCond(id + 0x60u, 3.6f, "Towers resolve", () => encounter.DmuP1WaveCannonTowerCasts > 0,
            exit: ExitSbUlt("WaveCannonTowers"));
        SbUltCastStart(id + 0x70u, () => encounter.DmuBossP1(), 47764u, 2.7f, true,
            enter: EnterSbUlt("LightningSafeSpots", "BlizzardSafeSpots"));
        SbUltCond(id + 0x80u, 1.0f, "Stacks + Knockbacks", () => encounter.DmuP1DoubleTroubleKbCasts > 0,
            exit: ExitSbUlt("DoubleTroubleTrapStacks", "DoubleTroubleTrapKnockback"));
        SbUltCond(id + 0x90u, 3.9f, "Blizzard + Lightning safe spots", () => encounter.DmuP1BlizzardCasts > 0,
            exit: ExitSbUlt("LightningSafeSpots", "BlizzardSafeSpots"));
    }

    private void DmuP1Gravitas(uint id, float delay)
    {
        SbUltCast(id + 0x90u, () => encounter.DmuBossP1(), 50722u, delay, 5.0f, true, "Raidwide",
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("LightOfJudgment", "HyperDrive"),
            exit: ExitSbUlt("LightOfJudgment"));
        SbUltCond(id + 0x100u, 3.2f, "1st Tankbuster", () => encounter.DmuP1HyperDriveCasts > 0, hints: ScriptTimelineHint.Tankbuster);
        SbUltCond(id + 0x110u, 2.1f, "2nd Tankbuster", () => encounter.DmuP1HyperDriveCasts > 1, hints: ScriptTimelineHint.Tankbuster);
        SbUltCond(id + 0x120u, 2.1f, "3rd Tankbuster", () => encounter.DmuP1HyperDriveCasts > 2,
            hints: ScriptTimelineHint.Tankbuster, exit: ExitSbUlt("HyperDrive"));

        SbUltCast(id + 0x130u, () => encounter.DmuBossP1(), 48370u, 7.3f, 3.0f, true, "Graven Image",
            enter: EnterSbUlt("BlizzardSafeSpots", "Gravitas", "GravitasPuddles"));
        SbUltCond(id + 0x140u, 7.15f, "Blizzard safe spots + Stack", () => encounter.DmuP1BlizzardCasts > 0,
            exit: ExitSbUlt("BlizzardSafeSpots"));
        SbUltCond(id + 0x150u, 4.1f, "Spreads", () => !encounter.DmuP1GravitasActive,
            enter: EnterSbUlt("RevoltingRuinIII", "GravitationalWave"));
        SbUltCast(id + 0x160u, () => encounter.DmuBossP1(), 50179u, 0.7f, 5.0f, true, "1st Tankbuster",
            hints: ScriptTimelineHint.Tankbuster);
        SbUltCond(id + 0x165u, 3.25f, "2nd Tankbuster", () => encounter.DmuP1RevoltingCasts > 1,
            hints: ScriptTimelineHint.Tankbuster, exit: ExitSbUlt("RevoltingRuinIII"));
        SbUltCond(id + 0x170u, 0.80f, "Left/Right Cleave", () => encounter.DmuP1GravWaveCasts > 0,
            exit: ExitSbUlt("GravitationalWave"));
        SbUltCond(id + 0x180u, 4.6f, "Stack", () => encounter.DmuP1GravitasCasts > 4);
        SbUltCond(id + 0x190u, 4.0f, "Spreads", () => !encounter.DmuP1GravitasActive,
            enter: EnterSbUlt("GravitationalWave"),
            exit: ExitSbUlt("Gravitas"));
        SbUltCond(id + 0x200u, 4.5f, "Left/Right Cleave", () => encounter.DmuP1GravWaveCasts > 0,
            enter: EnterSbUlt("DoubleTroubleTrapKnockback", "DoubleTroubleTrapStacks"),
            exit: ExitSbUlt("GravitationalWave"));
        SbUltCond(id + 0x210u, 3.8f, "Stacks + Knockbacks", () => encounter.DmuP1DoubleTroubleKbCasts > 0,
            exit: ExitSbUlt("DoubleTroubleTrapStacks", "DoubleTroubleTrapKnockback"));

        SbUltCast(id + 0x220u, () => encounter.DmuBossP1(), 50722u, 9.2f, 5.0f, true, "Raidwide",
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("LightOfJudgment", "HyperDrive"),
            exit: ExitSbUlt("GravitasPuddles", "LightOfJudgment"));
        SbUltCond(id + 0x215u, 3.2f, "1st Tankbuster", () => encounter.DmuP1HyperDriveCasts > 0, hints: ScriptTimelineHint.Tankbuster);
        SbUltCond(id + 0x221u, 2.1f, "2nd Tankbuster", () => encounter.DmuP1HyperDriveCasts > 1, hints: ScriptTimelineHint.Tankbuster);
        SbUltCond(id + 0x225u, 2.1f, "3rd Tankbuster", () => encounter.DmuP1HyperDriveCasts > 2,
            hints: ScriptTimelineHint.Tankbuster, exit: ExitSbUlt("HyperDrive"));
    }

    private void DmuP1TeleTrouncing(uint id, float delay)
    {
        SbUltCast(id + 0x230u, () => encounter.DmuBossP1(), 47801u, delay, 5.0f, true, "TeleTrouncing",
            enter: EnterSbUlt("TeleTrouncing"));
        SbUltCond(id + 0x240u, 7.8f, "First Arrows", () => encounter.DmuP1TeleCasts > 0);
        SbUltCond(id + 0x250u, 3.0f, "Second Arrows", () => encounter.DmuP1TeleCasts > 9,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("TeleTrouncing");
                encounter.ActivateStormbloodUltimateRule("DoubleTroubleTrapKnockback");
                encounter.ActivateStormbloodUltimateRule("DoubleTroubleTrapStacks");
            });
        SbUltCond(id + 0x260u, 5.4f, "Stacks + Knockbacks", () => encounter.DmuP1DoubleTroubleKbCasts > 0,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("DoubleTroubleTrapStacks");
                encounter.DeactivateStormbloodUltimateRule("DoubleTroubleTrapKnockback");
                encounter.ActivateStormbloodUltimateRule("GravenImage3");
            });
        SbUltCond(id + 0x270u, 5.6f, "Sleeps + Confusion Spreads", () => !encounter.DmuP1GravenImage3Active,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("GravenImage3");
                encounter.ActivateStormbloodUltimateRule("Gaze");
            });
        SbUltCastStart(id + 0x280u, () => encounter.DmuBossP1(), 47764u, 7.9f, true,
            enter: EnterSbUlt("LightningSafeSpots", "StackSpreadOrbs"));
        SbUltCond(id + 0x290u, 5.0f, "Lightning + Gaze",
            () => encounter.DmuP1LightningCasts > 0 && encounter.DmuP1GazeCasts > 0,
            exit: ExitSbUlt("LightningSafeSpots", "StackSpreadOrbs", "Gaze"));
    }

    private void BuildDMUPhase2(uint id)
    {
        SbUltTargetable(id, () => encounter.DmuBossP2(), true, 10.3f, "Boss appears");
        SbUltCast(id + 0x10u, () => encounter.DmuBossP2(), 49740u, 7.2f, 5.0f, true, "Tankbuster",
            hints: ScriptTimelineHint.Tankbuster,
            enter: EnterSbUlt("UltimateEmbrace"),
            exit: ExitSbUlt("UltimateEmbrace"));
        SbUltCast(id + 0x20u, () => encounter.DmuBossP2(), 47804u, 8.2f, 7.0f, true, "Raidwide",
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("Forsaken", "ForsakenShapes", "PathOfLight", "ForsakenBaitsSpreadStacks", "ForsakenBaitsCone", "ForsakenSolverSet1"),
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("Forsaken");
                encounter.ActivateStormbloodUltimateRule("ForsakenBaitsBossClones");
            });

        // Tower set 1
        SbUltCond(id + 0x30u, 13.2f, "1st Tower Set", () => encounter.DmuP2CurrentTowerSet > 1,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("ForsakenSolverSet1");
                encounter.ActivateStormbloodUltimateRule("ForsakenSolverSet2");
            });

        // Tower set 2
        SbUltCond(id + 0x40u, 10.0f, "2nd Tower Set", () => encounter.DmuP2CurrentTowerSet > 2,
            enter: EnterSbUlt("AllThingsEnding", "AllThingsEndingCasts"),
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("ForsakenSolverSet2");
                encounter.ActivateStormbloodUltimateRule("ForsakenSolverSet1");
                encounter.DmuP2SetSolverColorDanger(true);
                encounter.DmuP2AllThingsAoesLocked = false;
            });

        // Clones baits 1
        SbUltCond(id + 0x50u, 5.7f, "Boss/Clones baits", () => encounter.DmuP2AllThingsAoesLocked,
            exit: () => encounter.DmuP2SetSolverColorDanger(false));

        // Tower set 3
        SbUltCond(id + 0x60u, 5.4f, "3rd Tower Set + baits",
            () => encounter.DmuP2AllThingsCasts >= 4 && encounter.DmuP2CurrentTowerSet > 3,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("AllThingsEnding");
                encounter.DeactivateStormbloodUltimateRule("AllThingsEndingCasts");
                encounter.DeactivateStormbloodUltimateRule("ForsakenSolverSet1");
                encounter.ActivateStormbloodUltimateRule("ForsakenSolverSet2");
            });

        // Tower set 4
        SbUltCond(id + 0x70u, 10.0f, "4th Tower Set", () => encounter.DmuP2CurrentTowerSet > 4,
            enter: EnterSbUlt("AllThingsEnding", "AllThingsEndingCasts"),
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("ForsakenSolverSet2");
                encounter.ActivateStormbloodUltimateRule("ForsakenSolverSet1");
                encounter.DmuP2SetSolverColorDanger(true);
                encounter.DmuP2AllThingsAoesLocked = false;
            });

        // Clones baits 2
        SbUltCond(id + 0x80u, 5.7f, "Boss/Clones baits", () => encounter.DmuP2AllThingsAoesLocked,
            exit: () => encounter.DmuP2SetSolverColorDanger(false));

        // Tower set 5
        SbUltCond(id + 0x90u, 5.4f, "5th Tower Set + baits",
            () => encounter.DmuP2AllThingsCasts >= 4 && encounter.DmuP2CurrentTowerSet > 5,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("AllThingsEnding");
                encounter.DeactivateStormbloodUltimateRule("AllThingsEndingCasts");
                encounter.DeactivateStormbloodUltimateRule("ForsakenSolverSet1");
                encounter.ActivateStormbloodUltimateRule("ForsakenSolverSet2");
            });

        // Tower set 6
        SbUltCond(id + 0x100u, 10.0f, "6th Tower Set", () => encounter.DmuP2CurrentTowerSet > 6,
            enter: EnterSbUlt("AllThingsEnding", "AllThingsEndingCasts"),
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("ForsakenSolverSet2");
                encounter.ActivateStormbloodUltimateRule("ForsakenSolverSet1");
                encounter.DmuP2SetSolverColorDanger(true);
                encounter.DmuP2AllThingsAoesLocked = false;
            });

        // Clones baits 3
        SbUltCond(id + 0x110u, 5.7f, "Boss/Clones baits", () => encounter.DmuP2AllThingsAoesLocked,
            exit: () => encounter.DmuP2SetSolverColorDanger(false));

        // Tower set 7
        SbUltCond(id + 0x120u, 5.4f, "7th Tower Set + baits",
            () => encounter.DmuP2AllThingsCasts >= 4 && encounter.DmuP2CurrentTowerSet > 7,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("AllThingsEnding");
                encounter.DeactivateStormbloodUltimateRule("AllThingsEndingCasts");
                encounter.DeactivateStormbloodUltimateRule("ForsakenSolverSet1");
                encounter.ActivateStormbloodUltimateRule("ForsakenSolverSet2");
            });

        // Tower set 8
        SbUltCond(id + 0x130u, 10.0f, "8th Tower Set", () => encounter.DmuP2CurrentTowerSet > 8,
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("AllThingsEnding");
                encounter.ActivateStormbloodUltimateRule("AllThingsEndingCasts");
                encounter.DmuP2AllThingsAoesLocked = false;
            },
            exit: ExitSbUlt("ForsakenSolverSet2"));

        // Clones baits 4
        SbUltCond(id + 0x140u, 5.4f, "Boss/Clones baits", () => encounter.DmuP2AllThingsAoesLocked);
        SbUltCond(id + 0x145u, 5.2f, "Boss/Clones baits Resolve", () => encounter.DmuP2AllThingsCasts >= 4,
            exit: ExitSbUlt("ForsakenShapes", "ForsakenBaitsSpreadStacks", "ForsakenBaitsCone", "ForsakenBaitsBossClones", "AllThingsEnding", "AllThingsEndingCasts"));

        SbUltCast(id + 0x150u, () => encounter.DmuBossP2(), 47805u, 4.1f, 5.0f, true, "Raidwide",
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("LightOfJudgmentP2"),
            exit: ExitSbUlt("LightOfJudgmentP2"));

        SbUltCast(id + 0x160u, () => encounter.DmuBossP2(), 47839u, 8.2f, 3.0f, true, "Trine",
            enter: EnterSbUlt("Trine"));

        SbUltCastMulti(id + 0x170u, () => encounter.DmuBossP2(), [47821u, 47822u], 3.1f, 4.0f, true, "Left / Right",
            enter: EnterSbUlt("WingsOfDestructionLeftRight"),
            exit: ExitSbUlt("WingsOfDestructionLeftRight"));

        SbUltCond(id + 0x180u, 5.7f, "Trine 1 Explosions", () => encounter.DmuP2TrineCasts == 10);
        SbUltCastStart(id + 0x190u, () => encounter.DmuBossP2(), 50311u, 0.6f, true,
            enter: EnterSbUlt("WingsOfDestructionTB"));
        SbUltCond(id + 0x200u, 1.5f, "Trine 2 Explosions", () => encounter.DmuP2TrineCasts == 13);
        SbUltCond(id + 0x210u, 2.0f, "Trine 3 Explosions", () => encounter.DmuP2TrineCasts == 22,
            exit: ExitSbUlt("Trine"));
        SbUltCond(id + 0x220u, 0.6f, "Tankbuster", () => encounter.DmuP2WingsTbCasts > 0,
            hints: ScriptTimelineHint.Tankbuster,
            exit: ExitSbUlt("WingsOfDestructionTB"));
        SbUltCast(id + 0x221u, () => encounter.DmuBossP2(), 49740u, 2.1f, 5.0f, true, "Tankbuster",
            hints: ScriptTimelineHint.Tankbuster,
            enter: EnterSbUlt("UltimateEmbrace"),
            exit: ExitSbUlt("UltimateEmbrace"));

        SbUltTargetable(id + 0x30000u, () => encounter.DmuBossP2(), false, 4.1f, "Boss disappears");
    }

    private void BuildDMUPhase3(uint id)
    {
        SbUltCast(id, () => encounter.DmuBossP3(), 50167u, 2.4f, 3.0f, false, "Knockback",
            enter: EnterSbUlt("AeroIIIAssault"),
            exit: ExitSbUlt("AeroIIIAssault"));
        SbUltCast(id + 0x10u, () => encounter.DmuBossP3(), 47842u, 33.7f, 4.0f, false, "");
        SbUltTargetable(id + 0x20u, () => encounter.DmuExdeathP3(), true, 3.1f, "Bosses appear");

        SbUltCast(id + 0x30u, () => encounter.DmuChaosP3(), 49890u, 0.2f, 3.0f, true, "",
            enter: EnterSbUlt("TheDecisiveBattle"),
            exit: ExitSbUlt("TheDecisiveBattle"));

        SbUltCast(id + 0x40u, () => encounter.DmuChaosP3(), 47858u, 14.4f, 5.0f, true, "Raidwide",
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("BowelsOfAgony"),
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("BowelsOfAgony");
                encounter.ActivateStormbloodUltimateRule("Crystals");
            });

        SbUltCast(id + 0x50u, () => encounter.DmuExdeathP3(), 47890u, 12.3f, 7.0f, true, "Thunder + element 1",
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("ThunderIII");
                encounter.DmuP3ActivateNextCrystal();
            },
            exit: ExitSbUlt("ThunderIII"));

        SbUltCond(id + 0x60u, 0.8f, "1st Crystal", () => encounter.DmuP3CrystalActiveCasts > 0,
            exit: () => encounter.DmuP3DeactivateCurrentCrystal());

        SbUltCast(id + 0x70u, () => encounter.DmuExdeathP3(), 47890u, 3.4f, 5.0f, true, "Tankbuster cast",
            hints: ScriptTimelineHint.Tankbuster,
            enter: EnterSbUlt("ThunderIIITB"));
        SbUltCond(id + 0x75u, 0.1f, "Tankbuster 1st hit", () => encounter.DmuP3ThunderTbCasts > 0, hints: ScriptTimelineHint.Tankbuster);
        SbUltCond(id + 0x80u, 3.0f, "Tankbuster 2nd hit", () => encounter.DmuP3ThunderTbCasts > 1,
            hints: ScriptTimelineHint.Tankbuster, exit: ExitSbUlt("ThunderIIITB"));

        SbUltCastStartMulti(id + 0x90u, () => encounter.DmuChaosP3(), [47869u, 47870u], 4.8f, true,
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("LongitudinalLatitudinalImplosion");
                encounter.DmuP3ActivateNextCrystal();
            });
        SbUltCond(id + 0x100u, 5.6f, "Front/sides 1st", () => encounter.DmuP3ImplosionCasts > 0);
        SbUltCond(id + 0x110u, 2.0f, "Front/sides 2nd", () => encounter.DmuP3ImplosionCasts > 2,
            exit: ExitSbUlt("LongitudinalLatitudinalImplosion"));

        SbUltCond(id + 0x120u, 3.1f, "2nd Crystal", () => encounter.DmuP3CrystalActiveCasts > 0,
            enter: EnterSbUlt("UltimaBlaster"),
            exit: () =>
            {
                encounter.DmuP3DeactivateCurrentCrystal();
                encounter.ActivateStormbloodUltimateRule("UmbraSmash");
            });

        SbUltCastStart(id + 0x130u, () => encounter.DmuChaosP3(), 47872u, 9.3f, true,
            enter: EnterSbUlt("UltimaBlasterLimitCut"));
        SbUltCond(id + 0x140u, 0.8f, "Raidwides start", () => encounter.DmuP3UltimaBlasterCasts > 0, hints: ScriptTimelineHint.Raidwide);
        SbUltCond(id + 0x150u, 4.1f, "UmbraSmash bait resolves", () => encounter.DmuP3UmbraSmashCasts > 0,
            enter: EnterSbUlt("HeadTailWind", "Cyclone"),
            exit: ExitSbUlt("UmbraSmash"));
        SbUltCond(id + 0x160u, 3.1f, "Knockback", () => encounter.DmuP3HeadTailWindCasts > 0);
        SbUltCond(id + 0x170u, 3.9f, "Wind stacks", () => encounter.DmuP3CycloneCasts == 8,
            exit: ExitSbUlt("HeadTailWind", "Cyclone", "Crystals"));

        SbUltCond(id + 0x180u, 11.0f, "Limit cut starts", () => encounter.DmuP3LimitCutCasts > 0);
        SbUltCond(id + 0x190u, 1.6f, "Limit cut ends", () => encounter.DmuP3LimitCutCasts == 8,
            exit: ExitSbUlt("UltimaBlaster", "UltimaBlasterLimitCut"));

        SbUltCast(id + 0x200u, () => encounter.DmuExdeathP3(), 47890u, 1.0f, 5.0f, true, "Tankbuster cast",
            hints: ScriptTimelineHint.Tankbuster, enter: EnterSbUlt("ThunderIIITB"));
        SbUltCond(id + 0x205u, 0.1f, "Tankbuster 1st hit", () => encounter.DmuP3ThunderTbCasts > 0, hints: ScriptTimelineHint.Tankbuster);
        SbUltCond(id + 0x210u, 3.1f, "Tankbuster 2nd hit", () => encounter.DmuP3ThunderTbCasts > 1,
            hints: ScriptTimelineHint.Tankbuster, exit: ExitSbUlt("ThunderIIITB"));

        SbUltCast(id + 0x220u, () => encounter.DmuChaosP3(), 49890u, 1.9f, 3.0f, true, "",
            enter: EnterSbUlt("TheDecisiveBattle"),
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("TheDecisiveBattle");
                encounter.ActivateStormbloodUltimateRule("ThunderIIITB");
            });
        SbUltCond(id + 0x235u, 9.2f, "Tankbuster 1st hit", () => encounter.DmuP3ThunderTbCasts > 0, hints: ScriptTimelineHint.Tankbuster);
        SbUltCond(id + 0x240u, 3.1f, "Tankbuster 2nd hit", () => encounter.DmuP3ThunderTbCasts > 1,
            hints: ScriptTimelineHint.Tankbuster,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("ThunderIIITB");
                encounter.ActivateStormbloodUltimateRule("EarthquakeRaidwide");
            });
        SbUltCond(id + 0x250u, 1.8f, "Raidwide", () => encounter.DmuP3EarthquakeCasts > 0,
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("KefkaMax"),
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("EarthquakeRaidwide");
                encounter.ActivateStormbloodUltimateRule("SlapHappy");
                encounter.ActivateStormbloodUltimateRule("SlapHappyBaits");
                encounter.ActivateStormbloodUltimateRule("BlackHole");
                encounter.ActivateStormbloodUltimateRule("BlackHoleActors");
            });
        SbUltCond(id + 0x260u, 18.8f, "SlapHappy AOEs resolve + Baits", () => encounter.DmuP3SlapHappyCasts == 4,
            exit: ExitSbUlt("SlapHappy", "SlapHappyBaits"));
        SbUltCond(id + 0x270u, 7.4f, "Tethers set 1-1", () => encounter.DmuP3BlackHoleCasts == 1);

        SbUltCastStart(id + 0x280u, () => encounter.DmuExdeathP3(), 47890u, 5.3f, true,
            enter: EnterSbUlt("ThunderIIITB"));
        SbUltCond(id + 0x290u, 1.8f, "Tethers set 1-2", () => encounter.DmuP3BlackHoleCasts > 1);
        SbUltCond(id + 0x295u, 3.2f, "Tankbuster 1st hit", () => encounter.DmuP3ThunderTbCasts > 0, hints: ScriptTimelineHint.Tankbuster);
        SbUltCond(id + 0x300u, 3.1f, "Tankbuster 2nd hit", () => encounter.DmuP3ThunderTbCasts > 1,
            hints: ScriptTimelineHint.Tankbuster,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("ThunderIIITB");
                encounter.ActivateStormbloodUltimateRule("DamningEdict");
            });

        SbUltCond(id + 0x310u, 5.0f, "Frontal", () => encounter.DmuP3DamningEdictCasts > 0,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("DamningEdict");
                encounter.ActivateStormbloodUltimateRule("SlapHappy");
                encounter.ActivateStormbloodUltimateRule("SlapHappyBaits");
            });
        SbUltCond(id + 0x320u, 4.7f, "SlapHappy AOEs resolve + Baits", () => encounter.DmuP3SlapHappyCasts == 4,
            exit: ExitSbUlt("SlapHappy", "SlapHappyBaits"));

        SbUltCond(id + 0x340u, 7.5f, "Tethers set 2-1", () => encounter.DmuP3BlackHoleCasts > 3);
        SbUltCond(id + 0x350u, 5.0f, "Tethers set 2-2", () => encounter.DmuP3BlackHoleCasts > 6);
        SbUltCond(id + 0x360u, 5.1f, "Tethers set 2-3", () => encounter.DmuP3BlackHoleCasts > 9,
            enter: EnterSbUlt("DamningEdict"));
        SbUltCond(id + 0x370u, 4.9f, "Frontal", () => encounter.DmuP3DamningEdictCasts > 0,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("DamningEdict");
                encounter.ActivateStormbloodUltimateRule("LookUponMeAndDespairAOE");
            });
        SbUltCond(id + 0x380u, 1.4f, "Middle line AOE", () => encounter.DmuP3LookUponCasts > 0,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("LookUponMeAndDespairAOE");
                encounter.ActivateStormbloodUltimateRule("ThunderIIITB");
            });
        SbUltCond(id + 0x395u, 4.5f, "Tankbuster 1st hit", () => encounter.DmuP3ThunderTbCasts > 0, hints: ScriptTimelineHint.Tankbuster);
        SbUltCond(id + 0x400u, 3.1f, "Tankbuster 2nd hit", () => encounter.DmuP3ThunderTbCasts > 1,
            hints: ScriptTimelineHint.Tankbuster, exit: ExitSbUlt("ThunderIIITB"));

        SbUltCond(id + 0x410u, 10.1f, "Tethers set 3-1", () => encounter.DmuP3BlackHoleCasts > 12);
        SbUltCond(id + 0x420u, 5.0f, "Tethers set 3-2", () => encounter.DmuP3BlackHoleCasts > 15);
        SbUltCond(id + 0x430u, 5.1f, "Tethers set 3-3", () => encounter.DmuP3BlackHoleCasts > 18,
            enter: EnterSbUlt("WhiteHole"));
        SbUltCond(id + 0x440u, 11.0f, "Raidwide", () => encounter.DmuP3WhiteHoleCasts > 0,
            hints: ScriptTimelineHint.Raidwide,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("WhiteHole");
                encounter.ActivateStormbloodUltimateRule("LongitudinalLatitudinalImplosion");
                encounter.ActivateStormbloodUltimateRule("SlapHappy");
                encounter.ActivateStormbloodUltimateRule("SlapHappyBaits");
            });
        SbUltCond(id + 0x450u, 0.7f, "Front/sides 1st", () => encounter.DmuP3ImplosionCasts > 0);
        SbUltCond(id + 0x460u, 2.0f, "Front/sides 2nd", () => encounter.DmuP3ImplosionCasts > 2,
            exit: ExitSbUlt("LongitudinalLatitudinalImplosion"));
        SbUltCond(id + 0x470u, 2.2f, "SlapHappy AOEs resolve + Baits", () => encounter.DmuP3SlapHappyCasts == 4,
            exit: ExitSbUlt("SlapHappy", "SlapHappyBaits"));

        SbUltCond(id + 0x480u, 7.3f, "Tethers set 4-1", () => encounter.DmuP3BlackHoleCasts > 21,
            enter: EnterSbUlt("LookUponMeAndDespairAOE"));
        SbUltCond(id + 0x490u, 7.0f, "Tethers set 4-2 + Middle line AOE", () => encounter.DmuP3BlackHoleCasts > 23,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("LookUponMeAndDespairAOE");
                encounter.ActivateStormbloodUltimateRule("P3Blizzard");
            });

        SbUltCast(id + 0x500u, () => encounter.DmuExdeathP3(), 47887u, 5.3f, 3.0f, true, "1st Blizzard Baits",
            enter: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("KefkaMax");
                encounter.DeactivateStormbloodUltimateRule("BlackHoleActors");
                encounter.DeactivateStormbloodUltimateRule("BlackHole");
                encounter.ActivateStormbloodUltimateRule("P3BlizzardBaits");
                encounter.ActivateStormbloodUltimateRule("KnockDown");
                encounter.ActivateStormbloodUltimateRule("StompAMole");
            });
        SbUltCond(id + 0x510u, 0.1f, "1st Blizzard Baits", () => encounter.DmuP3BlizzardCasts > 0);
        SbUltCond(id + 0x520u, 3.0f, "1st Blizzard Baits Resolve", () => encounter.DmuP3BlizzardBaitCasts > 0);
        SbUltCond(id + 0x530u, 0.1f, "2nd Blizzard Baits", () => encounter.DmuP3BlizzardCasts > 8);
        SbUltCond(id + 0x540u, 2.2f, "1st Tower", () => encounter.DmuP3StompCasts > 0);
        SbUltCond(id + 0x550u, 0.8f, "2nd Blizzard Baits Resolve", () => encounter.DmuP3BlizzardBaitCasts > 8,
            exit: ExitSbUlt("P3Blizzard", "P3BlizzardBaits"));
        SbUltCond(id + 0x570u, 0.5f, "2nd Tower", () => encounter.DmuP3StompCasts > 1);
        SbUltCond(id + 0x580u, 1.3f, "3rd Tower", () => encounter.DmuP3StompCasts > 2);
        SbUltCond(id + 0x590u, 1.3f, "4th Tower", () => encounter.DmuP3StompCasts > 3);
        SbUltCond(id + 0x600u, 1.8f, "2nd Stack", () => !encounter.DmuP3KnockDownActive,
            enter: EnterSbUlt("BigBang", "P3BlizzardMove"),
            exit: ExitSbUlt("StompAMole"));
        SbUltCond(id + 0x610u, 3.5f, "Blizzard Raidwide", () => encounter.DmuP3BlizzardMoveCasts > 0,
            hints: ScriptTimelineHint.Raidwide,
            exit: ExitSbUlt("P3BlizzardMove"));
        SbUltCond(id + 0x620u, 1.2f, "Stack AOEs resolve", () => encounter.DmuP3BigBangCasts > 1,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("BigBang");
                encounter.DeactivateStormbloodUltimateRule("KnockDown");
                encounter.ActivateStormbloodUltimateRule("P3Enrage");
            });
        SbUltCond(id + 0x640u, 17.6f, "Enrage", () => !encounter.DmuP3EnrageActive);
    }

    private void BuildDMUPhase4(uint id)
    {
        SbUltTargetable(id, () => encounter.DmuKefkaP4(), true, 2.1f, "Boss appears");
        SbUltCast(id + 0x05u, () => encounter.DmuKefkaP4(), 49884u, 5.2f, 5.0f, true, "Other bosses spawn",
            enter: EnterSbUlt("GrandCrossOrder", "TsunamiInfernoOrder"));

        SbUltCastStart(id + 0x10u, () => encounter.DmuKefkaP4(), 47764u, 4.6f, true,
            enter: EnterSbUlt("BlizzardSafeSpots", "LightningSafeSpots"));
        SbUltCond(id + 0x20u, 5.0f, "Blizzard + Lightning safe spots", () => encounter.DmuP1BlizzardCasts > 0,
            exit: ExitSbUlt("LightningSafeSpots", "BlizzardSafeSpots"));

        SbUltCond(id + 0x30u, 4.4f, "Raidwide (1st Grand Cross)", () => encounter.DmuP4GrandCrossCurrent > 0,
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("GrandCrossRaidwide"),
            exit: ExitSbUlt("GrandCrossRaidwide"));
        SbUltCond(id + 0x40u, 5.1f, "Raidwide (1st Tsunami Inferno)", () => encounter.DmuP4TsunamiInfernoCurrent > 0,
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("TsunamiRaidwide", "InfernoRaidwide"),
            exit: ExitSbUlt("TsunamiRaidwide", "InfernoRaidwide"));

        SbUltCastStart(id + 0x50u, () => encounter.DmuKefkaP4(), 47764u, 0.5f, true,
            enter: EnterSbUlt("BlizzardSafeSpots", "LightningSafeSpots"));
        SbUltCond(id + 0x60u, 5.0f, "Blizzard + Lightning safe spots", () => encounter.DmuP1BlizzardCasts > 0,
            exit: ExitSbUlt("LightningSafeSpots", "BlizzardSafeSpots"));

        SbUltCond(id + 0x70u, 4.2f, "Raidwide (2nd Grand Cross)", () => encounter.DmuP4GrandCrossCurrent > 1,
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("GrandCrossRaidwide"),
            exit: ExitSbUlt("GrandCrossRaidwide"));
        SbUltCond(id + 0x80u, 5.2f, "Raidwide (2nd Tsunami Inferno)", () => encounter.DmuP4TsunamiInfernoCurrent > 1,
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("TsunamiRaidwide", "InfernoRaidwide"),
            exit: ExitSbUlt("TsunamiRaidwide", "InfernoRaidwide"));

        SbUltCastStart(id + 0x90u, () => encounter.DmuKefkaP4(), 47764u, 0.7f, true,
            enter: EnterSbUlt("BlizzardSafeSpots", "LightningSafeSpots"));
        SbUltCond(id + 0x100u, 5.0f, "Blizzard + Lightning safe spots", () => encounter.DmuP1BlizzardCasts > 0,
            exit: ExitSbUlt("LightningSafeSpots", "BlizzardSafeSpots"));

        SbUltCond(id + 0x110u, 3.9f, "Raidwide (3rd Grand Cross)", () => encounter.DmuP4GrandCrossCurrent > 2,
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("GrandCrossRaidwide"),
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("GrandCrossRaidwide");
                encounter.ActivateStormbloodUltimateRule("AntiLight");
                encounter.ActivateStormbloodUltimateRule("EdgeOfDeath");
            });

        SbUltCond(id + 0x120u, 12.6f, "Antilight + Edge of Death", () => encounter.DmuP4AntiLightCasts >= 4,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("AntiLight");
                encounter.DeactivateStormbloodUltimateRule("EdgeOfDeath");
                encounter.ActivateStormbloodUltimateRule("ForkedWater");
                encounter.ActivateStormbloodUltimateRule("AccelerationBomb");
            });

        SbUltCond(id + 0x130u, 8.4f, "Spreads + Stacks + Acceleration Bombs Resolve",
            () => encounter.DmuP4AccelCasts >= 4 && encounter.DmuP4ForkedWaterCasts >= 4,
            enter: EnterSbUlt("LightningSafeSpots"),
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("ForkedWater");
                encounter.DeactivateStormbloodUltimateRule("AccelerationBomb");
                encounter.ActivateStormbloodUltimateRule("CursedShriek");
                encounter.ActivateStormbloodUltimateRule("KefkaOrder");
            });

        SbUltCond(id + 0x140u, 8.1f, "Lightning Safe Spots", () => encounter.DmuP1LightningCasts > 0);
        SbUltCond(id + 0x150u, 0.8f, "Gazes Resolve", () => encounter.DmuP4CursedShriekCasts > 0,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("CursedShriek");
                encounter.DeactivateStormbloodUltimateRule("LightningSafeSpots");
                encounter.ActivateStormbloodUltimateRule("Inferno");
                encounter.ActivateStormbloodUltimateRule("InfernoBaits");
            });

        SbUltCastStart(id + 0x160u, () => encounter.DmuKefkaP4(), 49738u, 4.3f, true,
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("UltimaUpsurge");
                encounter.ActivateStormbloodUltimateRule("ForkedWater");
                encounter.ActivateStormbloodUltimateRule("AccelerationBomb");
                encounter.DmuP4ForkedWaterActive = false;
            });
        SbUltCond(id + 0x165u, 2.5f, "Baits dropped", () => encounter.DmuP4InfernoActive,
            exit: () => encounter.DmuP4ForkedWaterActive = true);
        SbUltCond(id + 0x166u, 2.5f, "Raidwide", () => encounter.DmuP4UltimaUpsurgeCasts > 0,
            hints: ScriptTimelineHint.Raidwide,
            exit: ExitSbUlt("UltimaUpsurge"));
        SbUltCond(id + 0x170u, 2.5f, "Inferno Baits", () => encounter.DmuP4InfernoBaitsCasts >= 8,
            exit: ExitSbUlt("Inferno", "InfernoBaits"));

        SbUltCond(id + 0x180u, 4.2f, "Spreads + Stacks + Acceleration Bombs Resolve",
            () => encounter.DmuP4AccelCasts >= 4 && encounter.DmuP4ForkedWaterCasts >= 4,
            enter: EnterSbUlt("BlizzardSafeSpots"),
            exit: ExitSbUlt("ForkedWater", "AccelerationBomb"));
        SbUltCond(id + 0x190u, 1.5f, "Blizzard Safe spots", () => encounter.DmuP1BlizzardCasts > 0,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("BlizzardSafeSpots");
                encounter.ActivateStormbloodUltimateRule("CursedShriek");
            });
        SbUltCond(id + 0x200u, 7.1f, "Gazes Resolve", () => encounter.DmuP4CursedShriekCasts > 0,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("CursedShriek");
                encounter.ActivateStormbloodUltimateRule("Tsunami");
                encounter.ActivateStormbloodUltimateRule("TsunamiBaits");
            });
        SbUltCond(id + 0x210u, 10.7f, "Tsunami Baits", () => encounter.DmuP4TsunamiBaitsCasts >= 8,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("Tsunami");
                encounter.DeactivateStormbloodUltimateRule("TsunamiBaits");
                encounter.ActivateStormbloodUltimateRule("BlizzardSafeSpots");
                encounter.ActivateStormbloodUltimateRule("P4LightningSafeSpots");
            });
        SbUltCond(id + 0x220u, 0.5f, "Blizzard + Lightning Safe Spots", () => encounter.DmuP4LightningCasts > 0,
            exit: ExitSbUlt("P4LightningSafeSpots", "BlizzardSafeSpots", "GrandCrossOrder", "TsunamiInfernoOrder", "KefkaOrder"));

        SbUltCast(id + 0x40000u, () => encounter.DmuKefkaP4(), 49738u, 4.2f, 5.0f, true, "Enrage",
            enter: EnterSbUlt("UltimaUpsurge"),
            exit: ExitSbUlt("UltimaUpsurge"));
        SbUltCond(id + 0x40010u, 31.0f, "Downtime", () => false);
    }

    private void BuildDMUPhase5(uint id)
    {
        SbUltTargetable(id, () => encounter.DmuKefkaP5(), true, 0.1f, "Boss appears");

        SbUltCast(id + 0x10u, () => encounter.DmuKefkaP5(), 47936u, 3.0f, 5.0f, true, "Ultima Repeater",
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("UltimaRepeater");
                encounter.ActivateStormbloodUltimateRule("FellForces");
                encounter.DmuP5FellForcesActive = true;
            },
            exit: ExitSbUlt("UltimaRepeater"));

        SbUltCond(id + 0x20u, 6.0f, "1st Auto Attack Stack", () => encounter.DmuP5FellForcesCasts > 0);
        SbUltCond(id + 0x25u, 3.1f, "2nd Auto Attack Stack", () => encounter.DmuP5FellForcesCasts > 3);
        SbUltCond(id + 0x30u, 3.1f, "3rd Auto Attack Stack", () => encounter.DmuP5FellForcesCasts > 6,
            exit: ExitSbUlt("FellForces"));

        SbUltCast(id + 0x40u, () => encounter.DmuKefkaP5(), 49471u, 0.3f, 5.0f, true, "Chaotic Flood",
            enter: EnterSbUlt("ChaoticFlood", "ChaoticFloodStack"));
        SbUltCond(id + 0x45u, 1.0f, "1st Stack", () => encounter.DmuP5ChaoticFloodStackCasts > 0);
        SbUltCond(id + 0x50u, 0.1f, "1st Flood", () => encounter.DmuP5ChaoticFloodCasts > 0);
        SbUltCond(id + 0x55u, 1.0f, "2nd Stack", () => encounter.DmuP5ChaoticFloodStackCasts > 1);
        SbUltCond(id + 0x60u, 0.1f, "2nd Flood", () => encounter.DmuP5ChaoticFloodCasts > 2);
        SbUltCond(id + 0x65u, 1.0f, "3rd Stack", () => encounter.DmuP5ChaoticFloodStackCasts > 2);
        SbUltCond(id + 0x70u, 0.1f, "3rd Flood", () => encounter.DmuP5ChaoticFloodCasts > 4);
        SbUltCond(id + 0x75u, 1.0f, "4th Stack", () => encounter.DmuP5ChaoticFloodStackCasts > 3);
        SbUltCond(id + 0x80u, 0.1f, "4th Flood", () => encounter.DmuP5ChaoticFloodCasts > 6,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("ChaoticFloodStack");
                encounter.DeactivateStormbloodUltimateRule("ChaoticFlood");
                encounter.ActivateStormbloodUltimateRule("MaddeningOrchestra");
            });

        SbUltCond(id + 0x90u, 9.9f, "1st Baits Resolve", () => encounter.DmuP5MaddeningCasts > 0,
            exit: () =>
            {
                encounter.ActivateStormbloodUltimateRule("ChaoticFlareTB");
                encounter.DmuP5ChaoticFlareTbActive = true;
            });
        SbUltCond(id + 0x100u, 3.2f, "2nd Baits + TB Resolve", () => encounter.DmuP5MaddeningCasts > 5,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("ChaoticFlareTB");
                encounter.DeactivateStormbloodUltimateRule("MaddeningOrchestra");
                encounter.ActivateStormbloodUltimateRule("ChaoticHolyFlareDiffusion");
            });
        SbUltCond(id + 0x110u, 3.5f, "Tank Baits Resolve", () => encounter.DmuP5DiffusionCasts >= 2,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("ChaoticHolyFlareDiffusion");
                encounter.ActivateStormbloodUltimateRule("FellForces");
                encounter.DmuP5FellForcesActive = true;
                encounter.DmuP5FellForcesExpected = 6;
            });

        SbUltCond(id + 0x120u, 4.6f, "1st Auto Attack Stack", () => encounter.DmuP5FellForcesCasts > 0);
        SbUltCond(id + 0x130u, 3.1f, "2nd Auto Attack Stack", () => encounter.DmuP5FellForcesCasts > 3,
            exit: ExitSbUlt("FellForces"));

        SbUltCast(id + 0x140u, () => encounter.DmuKefkaP5(), 47938u, 1.4f, 5.0f, true, "Celestraid",
            enter: EnterSbUlt("Celestriad", "CatastrophicChoice"));
        SbUltCond(id + 0x150u, 9.1f, "1st Tower Set", () => encounter.DmuP5CelestriadCasts > 0);
        SbUltCond(id + 0x155u, 0.2f, "In/Out", () => encounter.DmuP5CatastrophicCasts > 0);
        SbUltCond(id + 0x160u, 5.8f, "2nd Tower Set", () => encounter.DmuP5CelestriadCasts > 4);
        SbUltCond(id + 0x170u, 6.0f, "3rd Tower Set", () => encounter.DmuP5CelestriadCasts > 8);
        SbUltCond(id + 0x175u, 0.2f, "2nd In/Out", () => encounter.DmuP5CatastrophicCasts > 1);

        SbUltCast(id + 0x180u, () => encounter.DmuKefkaP5(), 47936u, 4.0f, 4.0f, true, "Ultima Repeater",
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("UltimaRepeater");
                encounter.ActivateStormbloodUltimateRule("FellForces");
                encounter.DmuP5FellForcesActive = true;
                encounter.DmuP5FellForcesExpected = 6;
            },
            exit: ExitSbUlt("UltimaRepeater"));

        SbUltCond(id + 0x190u, 6.0f, "1st Auto Attack Stack", () => encounter.DmuP5FellForcesCasts > 0);
        SbUltCond(id + 0x200u, 3.1f, "2nd Auto Attack Stack", () => encounter.DmuP5FellForcesCasts > 3,
            exit: ExitSbUlt("FellForces"));

        SbUltCast(id + 0x210u, () => encounter.DmuKefkaP5(), 47931u, 1.5f, 5.0f, true, "Exa-flares start",
            enter: EnterSbUlt("StrayApocalypse", "StrayEntropy"));
        SbUltCond(id + 0x220u, 15.8f, "Exa-Flares end", () => encounter.DmuP5StrayApocCasts >= 84);
        SbUltCond(id + 0x230u, 2.3f, "Spreads", () => !encounter.DmuP5StrayEntropyActive,
            exit: ExitSbUlt("StrayApocalypse", "StrayEntropy"));

        SbUltCast(id + 0x240u, () => encounter.DmuKefkaP5(), 47952u, 3.3f, 5.0f, true, "Maddening Orchestra",
            enter: EnterSbUlt("MaddeningOrchestra"));
        SbUltCond(id + 0x250u, 0.9f, "1st Baits Resolve", () => encounter.DmuP5MaddeningCasts > 0,
            exit: () =>
            {
                encounter.ActivateStormbloodUltimateRule("ChaoticFlareTB");
                encounter.DmuP5ChaoticFlareTbActive = true;
            });
        SbUltCond(id + 0x260u, 3.2f, "2nd Baits + TB Resolve", () => encounter.DmuP5MaddeningCasts > 5,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("ChaoticFlareTB");
                encounter.DeactivateStormbloodUltimateRule("MaddeningOrchestra");
                encounter.ActivateStormbloodUltimateRule("ChaoticHolyFlareDiffusion");
            });
        SbUltCond(id + 0x270u, 3.5f, "Tank Baits Resolve", () => encounter.DmuP5DiffusionCasts > 0,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("ChaoticHolyFlareDiffusion");
                encounter.ActivateStormbloodUltimateRule("FellForces");
                encounter.DmuP5FellForcesActive = true;
            });

        SbUltCond(id + 0x280u, 4.7f, "1st Auto Attack Stack", () => encounter.DmuP5FellForcesCasts > 0);
        SbUltCond(id + 0x290u, 3.1f, "2nd Auto Attack Stack", () => encounter.DmuP5FellForcesCasts > 3);
        SbUltCond(id + 0x300u, 3.1f, "3rd Auto Attack Stack", () => encounter.DmuP5FellForcesCasts > 6,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("FellForces");
                encounter.ActivateStormbloodUltimateRule("P5ForsakenBait");
                encounter.ActivateStormbloodUltimateRule("P5ForsakenRaidWide");
                encounter.ActivateStormbloodUltimateRule("P5ForsakenGround");
                encounter.ActivateStormbloodUltimateRule("P5ForsakenStack");
            });

        SbUltCond(id + 0x500000u, 30.0f, "P5 Unknown", () => false);
    }
}
