using MasterPlayer.Replay;
using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void BuildFRU()
    {
        switch (encounter.StormbloodUltimatePhase)
        {
            case 0:
                BuildFRUPhase1(0u);
                break;
            case 1:
                BuildFRUPhase2(0u);
                break;
            case 2:
                BuildFRUPhase34(0u);
                break;
            case 3:
                BuildFRUPhase5(0u);
                break;
        }
    }

    private void BuildFRUPhase1(uint id)
    {
        FruP1CyclonicBreakPowderMarkTrail(id, 7.2f);
        FruP1UtopianSky(id + 0x10000u, 6.7f);
        FruP1CyclonicBreakImage(id + 0x20000u, 6.3f);
        FruP1TurnOfTheHeavensBoundOfFaith(id + 0x30000u, 2.2f);
        FruP1BurnishedGlory(id + 0x40000u, 1.1f);
        FruP1FallOfFaith(id + 0x50000u, 6.6f);
        FruP1BurnishedGlory(id + 0x60000u, 2.7f);
        FruP1PowderMarkTrailExplosions(id + 0x70000u, 3.5f);
        SbUltCast(id + 0x80000u, () => encounter.FruBossP1(), 40128u, 4.6f, 10f, true, "Enrage");
    }

    private void BuildFRUPhase2(uint id)
    {
        SbUltTargetable(id, () => encounter.FruBossP2(), true, 4.4f, "Boss appears");
        FruP2QuadrupleSlap(id + 0x10000u, 6.1f);
        FruP2DiamondDust(id + 0x20000u, 6.5f);
        FruP2HallowedRay(id + 0x30000u, 2.1f);
        FruP2MirrorMirror(id + 0x40000u, 6.1f);
        FruP2LightRampant(id + 0x50000u, 4.4f);
        FruP2AbsoluteZero(id + 0x60000u, 8.4f);
    }

    private void BuildFRUPhase34(uint id)
    {
        FruP3JunctionHellsJudgment(id, 13.3f);
        FruP3UltimateRelativity(id + 0x10000u, 4.3f);
        FruP3BlackHalo(id + 0x20000u, 3.2f);
        FruP3Apocalypse(id + 0x30000u, 7.2f);
        FruP3Enrage(id + 0x40000u, 3.7f);

        FruP4AkhRhai(id + 0x100000u, 5.5f);
        FruP4DarklitDragonsong(id + 0x110000u, 1.9f);
        FruP4AkhMornMornAfah(id + 0x120000u, 5.8f, first: true);
        FruP4CrystallizeTime(id + 0x130000u, 4.6f);
        FruP4AkhMornMornAfah(id + 0x140000u, 0.1f, first: false);
        FruP4Enrage(id + 0x150000u, 2.3f);
    }

    private void BuildFRUPhase5(uint id)
    {
        SbUltTargetable(id, () => encounter.FruBossP5(), true, 77f, "Boss appears");
        FruP5FulgentBlade(id + 0x10000u, 5.3f, withAkhMorn: true);
        FruP5ParadiseRegained(id + 0x20000u, 4.2f);
        FruP5PolarizingStrikes(id + 0x30000u, 7.6f);
        SbUltCast(id + 0x40000u, () => encounter.FruBossP5(), 40326u, 5.8f, 12f, true, "Tank LB", hints: ScriptTimelineHint.Raidwide);
        FruP5FulgentBlade(id + 0x50000u, 6.2f, withAkhMorn: true);
        FruP5ParadiseRegained(id + 0x60000u, 8.4f);
        FruP5PolarizingStrikes(id + 0x70000u, 2.3f);
        FruP5FulgentBlade(id + 0x80000u, 2.6f, withAkhMorn: true);
        FruP5Enrage(id + 0x90000u, 8.4f);
    }

    private void FruP1CyclonicBreakPowderMarkTrail(uint id, float delay)
    {
        SbUltCastMulti(id, () => encounter.FruBossP1(), [40144u, 40148u], delay, 6.5f, true, "",
            enter: EnterSbUlt("P1CyclonicBreakSpreadStack", "P1CyclonicBreakProtean", "P1CyclonicBreakAIBait"));
        SbUltCond(id + 0x10u, 0.6f, "Protean 1", () => encounter.FruCyclonicProteanCasts > 0,
            enter: EnterSbUlt("P1CyclonicBreakCone"),
            exit: ExitSbUlt("P1CyclonicBreakProtean", "P1CyclonicBreakAIBait"));
        SbUltCond(id + 0x11u, 2.1f, "Protean 2 + Spread/Stack", () => encounter.FruCyclonicConeCasts > 0,
            enter: EnterSbUlt("P1CyclonicBreakAIDodgeSpreadStack"),
            exit: ExitSbUlt("P1CyclonicBreakAIDodgeSpreadStack", "P1CyclonicBreakSpreadStack"));
        SbUltCond(id + 0x12u, 2.1f, "Protean 3", () => encounter.FruCyclonicConeCasts > 1,
            enter: EnterSbUlt("P1CyclonicBreakAIDodgeRest"));

        SbUltCastStart(id + 0x100u, () => encounter.FruBossP1(), 40168u, 0.8f, true);
        SbUltCond(id + 0x101u, 1.3f, "Protean 4", () => encounter.FruCyclonicConeCasts > 2,
            exit: ExitSbUlt("P1CyclonicBreakCone", "P1CyclonicBreakAIDodgeRest"));
        SbUltCastEnd(id + 0x102u, () => encounter.FruBossP1(), 3.7f, true, "Tankbuster", hints: ScriptTimelineHint.Tankbuster);
    }

    private void FruP1UtopianSky(uint id, float delay)
    {
        SbUltCastMulti(id, () => encounter.FruBossP1(), [40154u, 40155u], delay, 4f, true, "Boss disappears",
            hints: ScriptTimelineHint.DowntimeStart,
            enter: EnterSbUlt("P1UtopianSkySpreadStack"));
        SbUltCond(id + 0x10u, 5.2f, "", () => encounter.FruBlastingZoneActive,
            enter: EnterSbUlt("P1PowderMarkTrail", "P1UtopianSkyBlastingZone", "P1UtopianSkyAIInitial"));
        SbUltCond(id + 0x11u, 0.2f, "Tankbusters", () => encounter.FruPowderMarkCasts > 0,
            hints: ScriptTimelineHint.Tankbuster,
            exit: ExitSbUlt("P1PowderMarkTrail", "P1UtopianSkyAIInitial"));
        SbUltCond(id + 0x20u, 8.9f, "Lines", () => encounter.FruBlastingZoneCasts > 0,
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("P1UtopianSkyAIResolve");
                encounter.FruShowUtopianSkySpreadStack(encounter.Now.AddSeconds(9.7f));
            },
            exit: ExitSbUlt("P1UtopianSkyBlastingZone"));
        SbUltCond(id + 0x21u, 0.8f, "Spread/stack", () => !encounter.FruUtopianSpreadStackActive,
            exit: ExitSbUlt("P1UtopianSkyAIResolve", "P1UtopianSkySpreadStack"));
    }

    private void FruP1CyclonicBreakImage(uint id, float delay)
    {
        SbUltCond(id, delay, "Protean 1", () => encounter.FruCyclonicProteanCasts > 0,
            enter: EnterSbUlt("P1CyclonicBreakSpreadStack", "P1CyclonicBreakProtean", "P1CyclonicBreakCone", "P1CyclonicBreakAIBait"),
            exit: ExitSbUlt("P1CyclonicBreakAIBait", "P1CyclonicBreakProtean"));
        SbUltCond(id + 1u, 2.1f, "Protean 2 + Spread/Stack", () => encounter.FruCyclonicConeCasts > 0,
            enter: EnterSbUlt("P1CyclonicBreakAIDodgeSpreadStack"),
            exit: ExitSbUlt("P1CyclonicBreakAIDodgeSpreadStack", "P1CyclonicBreakSpreadStack"));
        SbUltCond(id + 2u, 2.1f, "Protean 3", () => encounter.FruCyclonicConeCasts > 1,
            enter: EnterSbUlt("P1CyclonicBreakAIDodgeRest"));
        SbUltCond(id + 3u, 2.1f, "Protean 4", () => encounter.FruCyclonicConeCasts > 2,
            exit: ExitSbUlt("P1CyclonicBreakAIDodgeRest", "P1CyclonicBreakCone"));
    }

    private void FruP1TurnOfTheHeavensBoundOfFaith(uint id, float delay)
    {
        SbUltCond(id, delay, "Line 1", () => encounter.FruP1BurntLightningCasts > 0,
            enter: EnterSbUlt("P1BoundOfFaith", "P1TurnOfHeavensBurntStrikeLightning", "P1TurnOfHeavensBurnout", "P1BoundOfFaithAIKnockback"),
            exit: ExitSbUlt("P1TurnOfHeavensBurntStrikeLightning"));
        SbUltCond(id + 0x10u, 1.7f, "Line 2", () => encounter.FruP1BurnoutCasts > 0,
            exit: ExitSbUlt("P1TurnOfHeavensBurnout"));
        SbUltCond(id + 0x11u, 0.4f, "", () => encounter.FruBrightfireSmallCasters > 0,
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("P1TurnOfHeavensBurntStrikeFire");
                encounter.ActivateStormbloodUltimateRule("P1Blastburn");
                encounter.ActivateStormbloodUltimateRule("P1BrightfireSmall");
                encounter.ActivateStormbloodUltimateRule("P1BrightfireLarge");
                encounter.FruSetBrightfireLargeRisky(false);
            });
        SbUltCond(id + 0x12u, 3.9f, "Line 3", () => encounter.FruP1BurntFireCasts > 0,
            exit: ExitSbUlt("P1TurnOfHeavensBurntStrikeFire"));
        SbUltCond(id + 0x13u, 2f, "Knockback", () => encounter.FruBlastburnCasts > 0,
            exit: ExitSbUlt("P1BoundOfFaithAIKnockback", "P1Blastburn"));
        SbUltCond(id + 0x20u, 2.1f, "Circles", () => encounter.FruBrightfireSmallCasts > 0,
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("P1BoundOfFaithAIStack");
                encounter.FruSetBrightfireLargeRisky(true);
                encounter.FruEnableBoundOfFaithHints();
            },
            exit: ExitSbUlt("P1BrightfireSmall", "P1BrightfireLarge"));
        SbUltCond(id + 0x30u, 4f, "Stacks", () => !encounter.FruBoundOfFaithActive,
            exit: ExitSbUlt("P1BoundOfFaithAIStack", "P1BoundOfFaith"));
        SbUltTargetable(id + 0x100u, () => encounter.FruBossP1(), true, 1.4f, "Boss reappears");
    }

    private void FruP1BurnishedGlory(uint id, float delay)
        => SbUltCast(id, () => encounter.FruBossP1(), 40170u, delay, 5f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void FruP1FallOfFaith(uint id, float delay)
    {
        SbUltCastMulti(id, () => encounter.FruBossP1(), [40137u, 40140u], delay, 9f, true, "",
            enter: EnterSbUlt("P1FallOfFaith"));
        SbUltCond(id + 0x10u, 4.1f, "Baits 1", () => encounter.FruFallOfFaithCasts >= 1);
        SbUltCond(id + 0x20u, 3.1f, "Baits 2", () => encounter.FruFallOfFaithCasts >= 2);
        SbUltCond(id + 0x30u, 2.5f, "Baits 3", () => encounter.FruFallOfFaithCasts >= 3);
        SbUltCond(id + 0x40u, 2.5f, "Baits 4", () => encounter.FruFallOfFaithCasts >= 4,
            exit: ExitSbUlt("P1FallOfFaith"));
    }

    private void FruP1PowderMarkTrailExplosions(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP1(), 40168u, delay, 5f, true, "Tankbuster", hints: ScriptTimelineHint.Tankbuster);
        SbUltCond(id + 0x100u, 5.1f, "", () => encounter.FruExplosionTowersCount > 0,
            enter: EnterSbUlt("P1Explosion"));
        SbUltCond(id + 0x101u, 6.5f, "Narrow line",
            () => encounter.FruExplosionBurntFireCasts > 0 || encounter.FruExplosionBurntLightningCasts > 0,
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("P1ExplosionBurntStrikeFire");
                encounter.ActivateStormbloodUltimateRule("P1ExplosionBurntStrikeLightning");
                encounter.ActivateStormbloodUltimateRule("P1ExplosionBurnout");
                encounter.ActivateStormbloodUltimateRule("P1Blastburn");
                encounter.FruSetExplosionBurnoutRisky(false);
            },
            exit: ExitSbUlt("P1ExplosionBurntStrikeFire", "P1ExplosionBurntStrikeLightning"));
        SbUltCond(id + 0x102u, 2f, "Line/Knockback",
            () => encounter.FruExplosionBurnoutCasts > 0 || encounter.FruBlastburnCasts > 0,
            enter: () => encounter.FruSetExplosionBurnoutRisky(true),
            exit: ExitSbUlt("P1ExplosionBurnout", "P1Blastburn"));
        SbUltCond(id + 0x103u, 2f, "Towers", () => encounter.FruExplosionCasts > 0,
            enter: EnterSbUlt("P1PowderMarkTrail"),
            exit: ExitSbUlt("P1Explosion"));
        SbUltCond(id + 0x104u, 0.5f, "Tankbusters", () => encounter.FruPowderMarkCasts > 0,
            hints: ScriptTimelineHint.Tankbuster,
            exit: ExitSbUlt("P1PowderMarkTrail"));
    }

    private void FruP2QuadrupleSlap(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP2(), 40191u, delay, 5f, true, "Tankbuster 1", hints: ScriptTimelineHint.Tankbuster,
            enter: EnterSbUlt("P2QuadrupleSlap"));
        SbUltCast(id + 0x10u, () => encounter.FruBossP2(), 40192u, 1.7f, 2.5f, true, "Tankbuster 2", hints: ScriptTimelineHint.Tankbuster,
            exit: ExitSbUlt("P2QuadrupleSlap"));
    }

    private void FruP2DiamondDust(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP2(), 40180u, delay, 3f, true);
        SbUltCast(id + 0x10u, () => encounter.FruBossP2(), 40197u, 2.1f, 5f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        SbUltTargetable(id + 0x20u, () => encounter.FruBossP2(), false, 3.1f, "Boss disappears",
            enter: EnterSbUlt("P2AxeKick", "P2ScytheKick", "P2IcicleImpact", "P2FrigidStone", "P2DiamondDustHouseOfLight", "P2DiamondDustSafespots"));
        SbUltCond(id + 0x30u, 5.7f, "In/out", () => encounter.FruAxeKickCasts > 0 || encounter.FruScytheKickCasts > 0,
            exit: ExitSbUlt("P2AxeKick", "P2ScytheKick"));
        SbUltCond(id + 0x31u, 0.8f, "Proteans", () => encounter.FruDdHouseOfLightCasts > 0,
            enter: () => encounter.FruEnableFrigidStoneHints(),
            exit: ExitSbUlt("P2DiamondDustHouseOfLight"));
        SbUltCond(id + 0x32u, 1.6f, "Ice baits", () => encounter.FruFrigidStoneCasts > 0,
            exit: ExitSbUlt("P2FrigidStone", "P2DiamondDustSafespots"));
        SbUltCond(id + 0x33u, 0.4f, "Ice circle 1", () => encounter.FruIcicleCasts > 0);
        SbUltCond(id + 0x40u, 3.9f, "Knockback", () => encounter.FruHeavenlyStrikeCasts > 0,
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("P2HeavenlyStrike");
                encounter.ActivateStormbloodUltimateRule("P2FrigidNeedleCircle");
                encounter.ActivateStormbloodUltimateRule("P2FrigidNeedleCross");
                encounter.ActivateStormbloodUltimateRule("P2ThinIce");
                encounter.ActivateStormbloodUltimateRule("P2TwinStillnessSilence");
                encounter.FruSetFrigidNeedleRisky(false);
            },
            exit: ExitSbUlt("P2HeavenlyStrike"));
        SbUltCond(id + 0x50u, 2.8f, "Stars", () => encounter.FruFrigidNeedleCrossCasts > 0,
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("P2SinboundHoly");
                encounter.FruSetFrigidNeedleRisky(true);
            },
            exit: ExitSbUlt("P2FrigidNeedleCircle", "P2FrigidNeedleCross"));
        SbUltCond(id + 0x60u, 1.3f, "", () => encounter.FruSinboundHolyCasts > 0);
        SbUltCond(id + 0x70u, 4.7f, "", () => encounter.FruSinboundHolyCasts >= 4,
            enter: EnterSbUlt("P2SinboundHolyVoidzone", "P2ShiningArmor"),
            exit: ExitSbUlt("P2IcicleImpact", "P2SinboundHoly"));
        SbUltCond(id + 0x80u, 3.7f, "Gaze", () => encounter.FruShiningArmorCasts > 0,
            enter: () =>
            {
                encounter.FruEnableTwinAIHints();
                encounter.FruSetSinboundVoidzoneAIHints(false);
            },
            exit: ExitSbUlt("P2ShiningArmor"));
        SbUltCond(id + 0x90u, 3.0f, "", () => encounter.FruTwinAoesCount > 0);
        SbUltCond(id + 0x91u, 3.5f, "Front/back", () => encounter.FruTwinCasts > 0);
        SbUltCond(id + 0x92u, 2.1f, "Back/front", () => encounter.FruTwinCasts > 1,
            exit: ExitSbUlt("P2TwinStillnessSilence", "P2SinboundHolyVoidzone"));
        SbUltTargetable(id + 0xA0u, () => encounter.FruBossP2(), true, 3.6f, "Boss reappears");
    }

    private void FruP2HallowedRay(uint id, float delay)
    {
        SbUltCastStart(id, () => encounter.FruBossP2(), 40210u, delay, true,
            enter: EnterSbUlt("P2HallowedRay"));
        SbUltCastEnd(id + 1u, () => encounter.FruBossP2(), 5f, true);
        SbUltCond(id + 2u, 0.6f, "Line stack", () => encounter.FruHallowedRayCasts > 0,
            exit: ExitSbUlt("P2ThinIce", "P2HallowedRay"));
    }

    private void FruP2MirrorMirror(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP2(), 40179u, delay, 3f, true,
            enter: EnterSbUlt("P2MirrorMirrorReflectedScytheKickBlue", "P2MirrorMirrorHouseOfLight"));
        SbUltCast(id + 0x10u, () => encounter.FruBossP2(), 40203u, 8.2f, 6f, true,
            enter: EnterSbUlt("P2ScytheKick"),
            exit: ExitSbUlt("P2ScytheKick", "P2MirrorMirrorReflectedScytheKickBlue"));
        SbUltCond(id + 0x12u, 0.7f, "Mirror 1", () => encounter.FruMirrorHouseOfLightCasts > 0);
        SbUltCond(id + 0x20u, 9.3f, "", () => encounter.FruMirrorRedCasts > 0,
            enter: EnterSbUlt("P2MirrorMirrorReflectedScytheKickRed"),
            exit: ExitSbUlt("P2MirrorMirrorReflectedScytheKickRed"));
        SbUltCond(id + 0x21u, 0.6f, "Mirror 2", () => encounter.FruMirrorHouseOfLightCasts > 8,
            enter: EnterSbUlt("P2MirrorMirrorBanish"),
            exit: ExitSbUlt("P2MirrorMirrorHouseOfLight"));

        SbUltCastMulti(id + 0x100u, () => encounter.FruBossP2(), [40220u, 40221u], 0.5f, 5f, true);
        SbUltCond(id + 0x102u, 0.1f, "Spread/Stack", () => !encounter.FruBanishActive,
            exit: ExitSbUlt("P2MirrorMirrorBanish"));
    }

    private void FruP2LightRampant(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP2(), 40212u, delay, 5f, true, "Raidwide (light rampant)", hints: ScriptTimelineHint.Raidwide);
        SbUltTargetable(id + 0x10u, () => encounter.FruBossP2(), false, 3.1f, "Boss disappears",
            enter: EnterSbUlt("P2LightRampant", "P2LuminousHammer", "P2BrightHunger1", "P2LightRampantAITowers"));
        SbUltCond(id + 0x20u, 4.8f, "Puddle bait", () => encounter.FruLuminousHammerCasts > 0);
        SbUltCond(id + 0x30u, 3.3f, "Towers", () => encounter.FruBrightHunger1Casts > 0,
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("P2SinboundHolyVoidzone");
                encounter.FruSetSinboundVoidzoneAIHints(true);
            },
            exit: ExitSbUlt("P2LightRampantAITowers", "P2BrightHunger1"));
        SbUltCond(id + 0x38u, 3.2f, "", () => encounter.FruHolyLightCastersCount > 0,
            enter: EnterSbUlt("P2HolyLightBurst", "P2PowerfulLight", "P2LightRampantAIStackPrepos"),
            exit: ExitSbUlt("P2LightRampantAIStackPrepos", "P2LuminousHammer"));
        SbUltCond(id + 0x40u, 2.5f, "Stack", () => !encounter.FruPowerfulLightActive,
            enter: EnterSbUlt("P2LightRampantAIStackResolve"),
            exit: ExitSbUlt("P2LightRampantAIStackResolve", "P2PowerfulLight"));
        SbUltCond(id + 0x50u, 2.4f, "Orbs 1", () => encounter.FruHolyLightCasts > 0,
            enter: EnterSbUlt("P2LightRampantAIOrbs", "P2BrightHunger2"));
        SbUltCond(id + 0x60u, 3f, "Orbs 2", () => encounter.FruHolyLightCasts > 3,
            exit: ExitSbUlt("P2LightRampantAIOrbs", "P2HolyLightBurst", "P2LightRampant"));

        SbUltCastStartMulti(id + 0x70u, () => encounter.FruBossP2(), [40220u, 40221u], 1.7f, true,
            enter: EnterSbUlt("P2LightRampantBanish"));
        SbUltCond(id + 0x71u, 1.9f, "Central tower", () => encounter.FruBrightHunger2Casts > 0,
            exit: ExitSbUlt("P2BrightHunger2", "P2SinboundHolyVoidzone"));
        SbUltCastEnd(id + 0x72u, () => encounter.FruBossP2(), 3.1f, true);
        SbUltCond(id + 0x73u, 0.1f, "Spread/Stack", () => !encounter.FruBanishActive,
            exit: ExitSbUlt("P2LightRampantBanish"));
        SbUltTargetable(id + 0x80u, () => encounter.FruBossP2(), true, 3f, "Boss reappears");

        SbUltCast(id + 0x1000u, () => encounter.FruBossP2(), 40189u, 0.1f, 5f, true,
            enter: EnterSbUlt("P2HouseOfLightBoss"));
        SbUltCond(id + 0x1002u, 0.9f, "Proteans", () => encounter.FruHouseOfLightBossCasts > 0,
            exit: ExitSbUlt("P2HouseOfLightBoss"));
    }

    private void FruP2AbsoluteZero(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP2(), 40224u, delay, 10f, true, "Intermission start", hints: ScriptTimelineHint.DowntimeStart);
        SbUltCond(id + 2u, 0.9f, "Raidwide", () => encounter.FruAbsoluteZeroCasts > 0,
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("P2AbsoluteZero", "P2SwellingFrost"),
            exit: ExitSbUlt("P2AbsoluteZero"));
        SbUltCond(id + 3u, 2.3f, "Knockback", () => encounter.FruSwellingFrostCasts > 0,
            exit: ExitSbUlt("P2SwellingFrost"));

        SbUltCond(id + 0x1000u, 18.9f, "Crystals appear", () => encounter.FruIntermissionCrystalsActive,
            hints: ScriptTimelineHint.DowntimeEnd,
            enter: EnterSbUlt("P2SinboundBlizzard", "P2Intermission"));
        SbUltCast(id + 0x1010u, () => encounter.FruIceVeil(), 40259u, 4.7f, 40f, true, "Enrage",
            enter: EnterSbUlt("P2HiemalStorm", "P2HiemalRay"),
            exit: ExitSbUlt("P2SinboundBlizzard", "P2HiemalStorm", "P2HiemalRay"));
    }

    private void FruP3JunctionHellsJudgment(uint id, float delay)
    {
        SbUltCond(id, delay, "Raidwide", () => encounter.FruP3JunctionCasts > 0,
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("P3Junction"),
            exit: ExitSbUlt("P2Intermission", "P3Junction"));
        SbUltTargetable(id + 0x10u, () => encounter.FruBossP3(), true, 14.2f, "Boss appears");
        SbUltCast(id + 0x20u, () => encounter.FruBossP3(), 40265u, 0.1f, 4f, true, "1hp", hints: ScriptTimelineHint.Raidwide);
    }

    private void FruP3UltimateRelativity(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP3(), 40266u, delay, 10f, true, "Raidwide (relativity)", hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("P3UltimateRelativity"));
        SbUltCast(id + 0x10u, () => encounter.FruBossP3(), 40293u, 4.1f, 5.5f, true,
            enter: EnterSbUlt("P3UltimateRelativityDarkFireUnholyDarkness"));
        SbUltCond(id + 0x20u, 2.3f, "Spread/stack 1", () => encounter.FruRelativityCasts >= 1,
            exit: ExitSbUlt("P3UltimateRelativityDarkFireUnholyDarkness"));
        SbUltCond(id + 0x30u, 5.1f, "Lasers 1", () => encounter.FruRelativityCasts >= 2,
            enter: EnterSbUlt("P3UltimateRelativitySinboundMeltdownBait", "P3UltimateRelativitySinboundMeltdownAOE"));
        SbUltCond(id + 0x40u, 4.9f, "Spread/stack 2", () => encounter.FruRelativityCasts >= 3,
            enter: EnterSbUlt("P3UltimateRelativityDarkBlizzard", "P3UltimateRelativityDarkFireUnholyDarkness"),
            exit: ExitSbUlt("P3UltimateRelativityDarkBlizzard", "P3UltimateRelativityDarkFireUnholyDarkness"));
        SbUltCond(id + 0x50u, 5.1f, "Lasers 2", () => encounter.FruRelativityCasts >= 4);
        SbUltCond(id + 0x60u, 4.9f, "Spread/stack 3", () => encounter.FruRelativityCasts >= 5,
            enter: EnterSbUlt("P3UltimateRelativityDarkFireUnholyDarkness"),
            exit: ExitSbUlt("P3UltimateRelativityDarkFireUnholyDarkness"));
        SbUltCond(id + 0x70u, 6.1f, "Lasers 3", () => encounter.FruRelativityCasts >= 6,
            exit: ExitSbUlt("P3UltimateRelativitySinboundMeltdownBait"));
        SbUltCond(id + 0x80u, 2.8f, "Return", () => encounter.FruRelativityReturnStuns > 0,
            hints: ScriptTimelineHint.DowntimeStart,
            enter: EnterSbUlt("P3UltimateRelativityShadoweye"));

        SbUltCastStart(id + 0x90u, () => encounter.FruBossP3(), 40286u, 3.9f, true, "Relativity resolve",
            hints: ScriptTimelineHint.DowntimeEnd,
            exit: ExitSbUlt("P3UltimateRelativityShadoweye", "P3UltimateRelativity"));
        SbUltCastEnd(id + 0x91u, () => encounter.FruBossP3(), 3f, true,
            enter: EnterSbUlt("P3ShellCrusher"));
        SbUltCond(id + 0x92u, 0.4f, "Stack", () => encounter.FruShellCrusherStacksCount == 0,
            exit: ExitSbUlt("P3ShellCrusher"));

        FruP3ShockwavePulsar(id + 0x1000u, 3.5f, exitMeltdown: true);
    }

    private void FruP3ShockwavePulsar(uint id, float delay, bool exitMeltdown = false)
        => SbUltCast(id, () => encounter.FruBossP3(), 40282u, delay, 5f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide,
            exit: exitMeltdown ? ExitSbUlt("P3UltimateRelativitySinboundMeltdownAOE") : null);

    private void FruP3BlackHalo(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP3(), 40290u, delay, 5f, true,
            enter: EnterSbUlt("P3BlackHalo"));
        SbUltCond(id + 2u, 0.2f, "Tankbuster", () => encounter.FruBlackHaloCasts > 0,
            hints: ScriptTimelineHint.Tankbuster,
            exit: ExitSbUlt("P3BlackHalo"));
    }

    private void FruP3Apocalypse(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP3(), 40269u, delay, 2f, true);
        SbUltCast(id + 0x10u, () => encounter.FruBossP3(), 40270u, 3.2f, 5f, true);
        SbUltCond(id + 0x12u, 0.6f, "", () => encounter.FruApocDarkWaterStatuses >= 6,
            enter: EnterSbUlt("P3Apocalypse", "P3ApocalypseDarkWater", "P3ApocalypseAIWater1"),
            exit: () => encounter.FruShowApocWaterOrder(1));
        SbUltCast(id + 0x20u, () => encounter.FruBossP3(), 40296u, 2.6f, 4f, true);
        SbUltCastStart(id + 0x30u, () => encounter.FruBossP3(), 40288u, 2.2f, true);
        SbUltCond(id + 0x31u, 1.3f, "Stack 1", () => encounter.FruApocWaterStacksCount == 0,
            exit: ExitSbUlt("P3ApocalypseAIWater1"));
        SbUltCastEnd(id + 0x32u, () => encounter.FruBossP3(), 1.7f, true,
            enter: EnterSbUlt("P3ApocalypseSpiritTaker"));
        SbUltCond(id + 0x33u, 0.3f, "Jump", () => encounter.FruSpiritTakerSpreadsCount == 0,
            exit: ExitSbUlt("P3ApocalypseSpiritTaker"));
        SbUltCastStart(id + 0x40u, () => encounter.FruBossP3(), 40273u, 6.2f, true,
            enter: () =>
            {
                encounter.FruShowApocalypse(8.5f);
                encounter.ActivateStormbloodUltimateRule("P3ApocalypseDarkEruption");
            });
        SbUltCond(id + 0x41u, 2.4f, "Apocalypse start", () => encounter.FruApocCasts >= 4);
        SbUltCastEnd(id + 0x42u, () => encounter.FruBossP3(), 1.6f, true);
        SbUltCond(id + 0x43u, 0.4f, "", () => encounter.FruApocCasts >= 10);
        SbUltCond(id + 0x44u, 0.7f, "Spread", () => encounter.FruApocEruptionFinished > 0,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("P3ApocalypseDarkEruption");
                encounter.FruShowApocWaterOrder(2);
            });
        SbUltCond(id + 0x45u, 1.3f, "", () => encounter.FruApocCasts >= 16,
            enter: EnterSbUlt("P3ApocalypseAIWater2"));
        SbUltCastStart(id + 0x50u, () => encounter.FruBossP3(), 40181u, 1.3f, true);
        SbUltCond(id + 0x51u, 0.7f, "", () => encounter.FruApocCasts >= 22);
        SbUltCond(id + 0x52u, 2.0f, "", () => encounter.FruApocCasts >= 28);
        SbUltCond(id + 0x53u, 0.5f, "Stack 2", () => encounter.FruApocWaterStacksCount == 0);
        SbUltCond(id + 0x54u, 1.5f, "", () => encounter.FruApocCasts >= 34,
            enter: EnterSbUlt("P3DarkestDanceBait"),
            exit: ExitSbUlt("P3Apocalypse"));
        SbUltCastEnd(id + 0x55u, () => encounter.FruBossP3(), 0.3f, true);
        SbUltCond(id + 0x56u, 0.4f, "Tankbuster", () => encounter.FruDarkestDanceBaitCasts > 0,
            hints: ScriptTimelineHint.Tankbuster,
            enter: EnterSbUlt("P3DarkestDanceKnockback"),
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("P3ApocalypseAIWater2");
                encounter.DeactivateStormbloodUltimateRule("P3DarkestDanceBait");
                encounter.FruShowApocWaterOrder(3);
            });
        SbUltCond(id + 0x57u, 2.8f, "Knockback", () => encounter.FruDarkestDanceKbCasts > 0,
            enter: EnterSbUlt("P3ApocalypseAIWater3"),
            exit: ExitSbUlt("P3DarkestDanceKnockback"));
        SbUltCond(id + 0x60u, 4.1f, "Stack 3", () => encounter.FruApocWaterStacksCount == 0,
            exit: ExitSbUlt("P3ApocalypseAIWater3", "P3ApocalypseDarkWater"));

        FruP3ShockwavePulsar(id + 0x1000u, 0.3f);
    }

    private void FruP3Enrage(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP3(), 40300u, delay, 10f, true, "Enrage");
        SbUltTargetable(id + 0x10u, () => encounter.FruBossP3(), false, 3.5f, "Boss disappears");
    }

    private void FruP4AkhRhai(uint id, float delay)
    {
        SbUltTargetable(id, () => encounter.FruBossP4Usurper(), true, delay, "Usurper appears",
            enter: EnterSbUlt("P4Preposition", "P4FragmentOfFate"),
            exit: ExitSbUlt("P4Preposition"));
        SbUltCastStart(id + 0x10u, () => encounter.FruBossP4Usurper(), 40246u, 5.1f, true,
            enter: EnterSbUlt("P4AkhRhai"));
        SbUltCastEnd(id + 0x11u, () => encounter.FruBossP4Usurper(), 3f, true);
        SbUltCond(id + 0x20u, 11.2f, "Puddle baits", () => encounter.FruAkhRhaiAoesCount > 0);
        SbUltCond(id + 0x30u, 2.6f, "", () => encounter.FruAkhRhaiCasts > 0);
        SbUltTargetable(id + 0x50u, () => encounter.FruBossP4Oracle(), true, 3.6f, "Oracle appears");
        SbUltCond(id + 0x60u, 1.6f, "Puddle resolve", () => encounter.FruAkhRhaiCasts >= 10 * encounter.FruAkhRhaiAoesCount,
            enter: EnterSbUlt("P4MornAfahHPCheck"),
            exit: ExitSbUlt("P4AkhRhai"));
    }

    private void FruP4DarklitDragonsong(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP4Usurper(), 40239u, delay, 5f, true, "Raidwide (darklit)", hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("P4DarklitDragonsong", "P4DarklitDragonsongBrightHunger", "P4DarklitDragonsongPathOfLight", "P4DarklitDragonsongDarkWater"));
        SbUltCast(id + 0x10u, () => encounter.FruBossP4Usurper(), 40187u, 3.2f, 8f, true);
        SbUltCastStart(id + 0x20u, () => encounter.FruBossP4Oracle(), 40288u, 0.1f, true, "Towers",
            exit: ExitSbUlt("P4DarklitDragonsongBrightHunger"));
        SbUltCond(id + 0x21u, 0.8f, "Proteans", () => encounter.FruP4PathOfLightCasts > 0,
            exit: ExitSbUlt("P4DarklitDragonsongPathOfLight"));
        SbUltCastEnd(id + 0x22u, () => encounter.FruBossP4Oracle(), 2.2f, true,
            enter: EnterSbUlt("P4DarklitDragonsongSpiritTaker"));
        SbUltCastStartMulti(id + 0x23u, () => encounter.FruBossP4Usurper(), [40227u, 40228u], 0.1f, true);
        SbUltCond(id + 0x24u, 0.3f, "Jump", () => encounter.FruSpiritTakerSpreadsCount == 0,
            exit: ExitSbUlt("P4DarklitDragonsongSpiritTaker"));
        SbUltCastStart(id + 0x25u, () => encounter.FruBossP4Oracle(), 40283u, 2.8f, false,
            enter: () =>
            {
                encounter.ActivateStormbloodUltimateRule("P4HallowedWings");
                encounter.FruShowDarklitWater();
            });
        SbUltCond(id + 0x26u, 1.7f, "Stacks", () => encounter.FruDarklitWaterStacksCount == 0,
            exit: ExitSbUlt("P4DarklitDragonsongDarkWater"));
        SbUltCastEnd(id + 0x27u, () => encounter.FruBossP4Usurper(), 0.2f, false, "Side cleave",
            enter: EnterSbUlt("P4SomberDance"),
            exit: ExitSbUlt("P4HallowedWings"));
        SbUltCastEnd(id + 0x28u, () => encounter.FruBossP4Oracle(), 3.1f, true,
            exit: ExitSbUlt("P4DarklitDragonsong"));
        SbUltCond(id + 0x29u, 0.4f, "Tankbuster 1", () => encounter.FruSomberDanceCasts > 0,
            hints: ScriptTimelineHint.Tankbuster);
        SbUltCond(id + 0x2Au, 3.2f, "Tankbuster 2", () => encounter.FruSomberDanceCasts > 1,
            hints: ScriptTimelineHint.Tankbuster,
            exit: ExitSbUlt("P4SomberDance"));
    }

    private void FruP4AkhMornMornAfah(uint id, float delay, bool first)
    {
        SbUltCast(id, () => encounter.FruBossP4Usurper(), 40247u, delay, 4f, true,
            enter: EnterSbUlt("P4AkhMorn"));
        SbUltCond(id + 0x10u, 0.9f, "Party stack 1", () => encounter.FruP4AkhMornCasts >= 1);
        SbUltCond(id + 0x11u, 1.1f, "Party stack 2", () => encounter.FruP4AkhMornCasts >= 2);
        SbUltCond(id + 0x12u, 1.1f, "Party stack 3", () => encounter.FruP4AkhMornCasts >= 3);
        SbUltCond(id + 0x13u, 1.1f, "Party stack 4", () => encounter.FruP4AkhMornCasts >= 4,
            exit: ExitSbUlt("P4AkhMorn"));

        SbUltCast(id + 0x1000u, () => encounter.FruBossP4Usurper(), 40249u, 0.1f, 6f, true,
            enter: EnterSbUlt("P4MornAfah"));
        SbUltCond(id + 0x1010u, 0.9f, "Raid stack + HP check", () => encounter.FruMornAfahStacksCount == 0,
            exit: ExitSbUlt("P4MornAfah"));
    }

    private void FruP4CrystallizeTime(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP4Oracle(), 40298u, delay, 10f, true, "Raidwide (crystallize)", hints: ScriptTimelineHint.Raidwide);
        SbUltTargetable(id + 0x10u, () => encounter.FruBossP4Usurper(), false, 3.1f, "Usurper disappears",
            enter: EnterSbUlt("P4CrystallizeTime", "P4CrystallizeTimeDragonHead"));
        SbUltTargetable(id + 0x11u, () => encounter.FruBossP4Oracle(), false, 1.1f, "Oracle disappears");
        SbUltCast(id + 0x20u, () => encounter.FruBossP4Oracle(), 40293u, 0.1f, 5.5f, true,
            enter: EnterSbUlt("P4CrystallizeTimeMaelstrom", "P4CrystallizeTimeDarkWater", "P4CrystallizeTimeHints"));
        SbUltCond(id + 0x30u, 2.2f, "Hourglass 1", () => encounter.FruCtMaelstromCasts > 0);
        SbUltCond(id + 0x31u, 1.0f, "", () => encounter.FruCtWaterStacksCount == 0,
            enter: EnterSbUlt("P4CrystallizeTimeDarkEruption", "P3UltimateRelativityDarkBlizzard", "P4CrystallizeTimeDarkAero"),
            exit: ExitSbUlt("P4CrystallizeTimeDarkWater"));
        SbUltCond(id + 0x32u, 2.0f, "Knockbacks", () => encounter.FruCtEruptionCasts > 0,
            exit: ExitSbUlt("P4CrystallizeTimeDarkEruption", "P3UltimateRelativityDarkBlizzard", "P4CrystallizeTimeDarkAero"));
        SbUltCond(id + 0x33u, 2.5f, "Hourglass 2", () => encounter.FruCtMaelstromCasts > 2,
            enter: EnterSbUlt("P4CrystallizeTimeUnholyDarkness"));
        SbUltCond(id + 0x34u, 0.5f, "", () => encounter.FruCtUnholyStacksCount == 0,
            exit: ExitSbUlt("P4CrystallizeTimeUnholyDarkness"));
        SbUltCast(id + 0x40u, () => encounter.FruBossP4Usurper(), 40251u, 0.5f, 3f, true, "Exaline EW start",
            enter: EnterSbUlt("P4CrystallizeTimeTidalLight"));
        SbUltCond(id + 0x50u, 1.1f, "Hourglass 3", () => encounter.FruCtMaelstromCasts > 4,
            exit: ExitSbUlt("P4CrystallizeTimeMaelstrom", "P4CrystallizeTimeHints"));
        SbUltCast(id + 0x60u, () => encounter.FruBossP4Usurper(), 40251u, 2.3f, 3f, true, "Exaline NS start",
            enter: EnterSbUlt("P4CrystallizeTimeRewind"));
        SbUltCond(id + 0x70u, 4.1f, "", () => encounter.FruCtQuietusCasts > 0,
            hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("P4CrystallizeTimeQuietus"),
            exit: ExitSbUlt("P4CrystallizeTimeQuietus"));
        SbUltCond(id + 0x80u, 1.9f, "Rewind place", () => encounter.FruCtRewindDone,
            exit: ExitSbUlt("P4CrystallizeTimeTidalLight", "P4CrystallizeTimeDragonHead", "P4CrystallizeTime"));
        SbUltCastStart(id + 0x90u, () => encounter.FruBossP4Oracle(), 40288u, 0.4f, false);
        SbUltCastStart(id + 0x91u, () => encounter.FruBossP4Usurper(), 40229u, 2.2f, false,
            enter: EnterSbUlt("P4CrystallizeTimeSpiritTaker"));
        SbUltCastEnd(id + 0x92u, () => encounter.FruBossP4Oracle(), 0.8f, false);
        SbUltCond(id + 0x93u, 0.3f, "Jump", () => encounter.FruSpiritTakerSpreadsCount == 0,
            exit: ExitSbUlt("P4CrystallizeTimeSpiritTaker"));
        SbUltCond(id + 0x94u, 3.3f, "Rewind return", () => encounter.FruCtReturnDone,
            exit: ExitSbUlt("P4CrystallizeTimeRewind"));
        SbUltCastEnd(id + 0x95u, () => encounter.FruBossP4Usurper(), 0.3f, false);
        SbUltCast(id + 0xA0u, () => encounter.FruBossP4Usurper(), 40332u, 1.4f, 0.5f, true);
        SbUltCast(id + 0xB0u, () => encounter.FruBossP4Usurper(), 40230u, 2.1f, 0.5f, true);
        SbUltCast(id + 0xC0u, () => encounter.FruBossP4Usurper(), 40332u, 1.4f, 0.5f, true);
        SbUltTargetable(id + 0xD0u, () => encounter.FruBossP4Usurper(), true, 5.3f, "Bosses reappear");
    }

    private void FruP4Enrage(uint id, float delay)
        => SbUltCast(id, () => encounter.FruBossP4Usurper(), 40245u, delay, 10f, true, "Enrage");

    private void FruP5FulgentBlade(uint id, float delay, bool withAkhMorn)
    {
        SbUltCast(id, () => encounter.FruBossP5(), 40306u, delay, 6f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide,
            enter: EnterSbUlt("P5FulgentBlade"));
        SbUltCond(id + 0x10u, 4.1f, "", () => encounter.FruFulgentActive);
        SbUltCond(id + 0x20u, 7f, "Exaline 1", () => encounter.FruFulgentCasts > 0);
        SbUltCond(id + 0x21u, 2f, "Exaline 2", () => encounter.FruFulgentCasts > 1);
        SbUltCond(id + 0x22u, 2f, "Exaline 3", () => encounter.FruFulgentCasts > 2);
        SbUltCond(id + 0x23u, 2f, "Exaline 4", () => encounter.FruFulgentCasts > 3);
        SbUltCastStart(id + 0x30u, () => encounter.FruBossP5(), 40310u, 1.8f, true);
        SbUltCond(id + 0x31u, 0.2f, "Exaline 5", () => encounter.FruFulgentCasts > 4,
            enter: EnterSbUlt("P5AkhMorn"));
        SbUltCond(id + 0x32u, 2f, "Exaline 6", () => encounter.FruFulgentCasts > 5);
        SbUltCastEnd(id + 0x33u, () => encounter.FruBossP5(), 5.8f, true);
        SbUltCond(id + 0x34u, 0.1f, "Left/right stack", () => encounter.FruP5AkhMornSource == null,
            exit: ExitSbUlt("P5AkhMorn", "P5FulgentBlade"));
    }

    private void FruP5ParadiseRegained(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP5(), 40319u, delay, 4f, true,
            enter: EnterSbUlt("P5ParadiseRegainedTowers"));
        SbUltCastMulti(id + 0x10u, () => encounter.FruBossP5(), [40233u, 40313u], 3.2f, 6.9f, true, "",
            enter: EnterSbUlt("P5ParadiseRegainedBaits"));
        SbUltCond(id + 0x20u, 0.3f, "Light/dark", () => encounter.FruParadiseBaitsCasts > 0);
        SbUltCond(id + 0x30u, 3.7f, "Dark/light", () => encounter.FruParadiseBaitsCasts > 1,
            exit: ExitSbUlt("P5ParadiseRegainedBaits"));
        SbUltCond(id + 0x40u, 3.4f, "Towers resolve", () => encounter.FruParadiseTowersCasts > 2,
            exit: ExitSbUlt("P5ParadiseRegainedTowers"));
    }

    private void FruP5PolarizingStrikes(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP5(), 40316u, delay, 6.5f, true,
            enter: EnterSbUlt("P5PolarizingStrikes"));
        SbUltCond(id + 0x10u, 0.6f, "Polarizing bait 1", () => encounter.FruPolarizingCasts > 0);
        SbUltCastStart(id + 0x20u, () => encounter.FruBossP5(), 40234u, 1.5f, true);
        SbUltCond(id + 0x21u, 0.5f, "Polarizing AOE 1", () => encounter.FruPolarizingCasts > 2);
        SbUltCastEnd(id + 0x22u, () => encounter.FruBossP5(), 2f, true);
        SbUltCond(id + 0x30u, 0.6f, "Polarizing bait 2", () => encounter.FruPolarizingCasts > 4);
        SbUltCastStart(id + 0x40u, () => encounter.FruBossP5(), 40234u, 1.5f, true);
        SbUltCond(id + 0x41u, 0.5f, "Polarizing AOE 2", () => encounter.FruPolarizingCasts > 6);
        SbUltCastEnd(id + 0x42u, () => encounter.FruBossP5(), 2f, true);
        SbUltCond(id + 0x50u, 0.6f, "Polarizing bait 3", () => encounter.FruPolarizingCasts > 8);
        SbUltCastStart(id + 0x60u, () => encounter.FruBossP5(), 40234u, 1.5f, true);
        SbUltCond(id + 0x61u, 0.5f, "Polarizing AOE 3", () => encounter.FruPolarizingCasts > 10);
        SbUltCastEnd(id + 0x62u, () => encounter.FruBossP5(), 2f, true);
        SbUltCond(id + 0x70u, 0.6f, "Polarizing bait 4", () => encounter.FruPolarizingCasts > 12);
        SbUltCond(id + 0x80u, 2.0f, "Polarizing AOE 4", () => encounter.FruPolarizingCasts > 14,
            exit: ExitSbUlt("P5PolarizingStrikes"));
    }

    private void FruP5Enrage(uint id, float delay)
    {
        SbUltCast(id, () => encounter.FruBossP5(), 40327u, delay, 12f, true);
        SbUltCond(id + 2u, 9.5f, "Enrage", () => encounter.FruParadiseLostCasts > 0,
            enter: EnterSbUlt("P5ParadiseLost"),
            exit: ExitSbUlt("P5ParadiseLost"));
    }
}
