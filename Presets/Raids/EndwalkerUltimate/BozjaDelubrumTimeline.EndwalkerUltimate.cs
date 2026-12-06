using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void BuildTOP()
    {
        Func<BozjaActor?> bossP1 = encounter.TopBossP1;
        Func<BozjaActor?> bossP2M = encounter.TopBossP2M;
        Func<BozjaActor?> bossP2F = encounter.TopBossP2F;
        Func<BozjaActor?> bossP3 = encounter.TopBossP3;
        Func<BozjaActor?> bossP5 = encounter.TopBossP5;
        Func<BozjaActor?> bossP6 = encounter.TopBossP6;

        void P1ProgramLoop(uint id, float delay)
        {
            SbUltCast(id, bossP1, 31491u, delay, 4f, true, enter: EnterSbUlt("P1ProgramLoop"));
            SbUltCast(id + 0x10u, bossP1, 31495u, 6.2f, 7.9f, true);
            SbUltCond(id + 0x20u, 0.1f, "Towers 1/tethers 3", () => encounter.TopProgramLoopTowersDone >= 2);
            SbUltCond(id + 0x30u, 9.0f, "Towers 2/tethers 4", () => encounter.TopProgramLoopTowersDone >= 4);
            SbUltCond(id + 0x40u, 9.0f, "Towers 3/tethers 1", () => encounter.TopProgramLoopTowersDone >= 6);
            SbUltCond(id + 0x50u, 9.0f, "Towers 4/tethers 2", () => encounter.TopProgramLoopTowersDone >= 8,
                exit: ExitSbUlt("P1ProgramLoop"));
        }

        void P1Pantokrator(uint id, float delay)
        {
            SbUltCast(id, bossP1, 31499u, delay, 5f, true);
            SbUltCond(id + 0x10u, 12.1f, "Spread 1/stack 3", () => encounter.TopPantokratorSpreadsDone >= 2,
                enter: EnterSbUlt("P1Pantokrator", "P1BallisticImpact", "P1FlameThrower"));
            SbUltCond(id + 0x20u, 6.0f, "Spread 2/stack 4", () => encounter.TopPantokratorSpreadsDone >= 4);
            SbUltCond(id + 0x30u, 6.0f, "Spread 3/stack 1", () => encounter.TopPantokratorSpreadsDone >= 6);
            SbUltCond(id + 0x40u, 6.0f, "Spread 4/stack 2", () => encounter.TopPantokratorSpreadsDone >= 8,
                exit: ExitSbUlt("P1Pantokrator"));
            SbUltCond(id + 0x50u, 2.0f, "Last flamethrower", () => encounter.TopFlameThrowerAoesCount == 0,
                exit: ExitSbUlt("P1BallisticImpact", "P1FlameThrower"));
        }

        void P1WaveCannons(uint id, float delay)
        {
            SbUltCond(id, delay, "Tankbusters (1) + spreads (1)", () => encounter.TopP1DiffuseCasts > 0,
                enter: EnterSbUlt("P1DiffuseWaveCannonKyrios", "P1WaveCannonKyrios"));
            SbUltCond(id + 0x10u, 8.3f, "Tankbusters resolve (5)", () => encounter.TopP1DiffuseCasts >= 10,
                exit: ExitSbUlt("P1DiffuseWaveCannonKyrios"));
            SbUltCond(id + 0x20u, 0.7f, "Spreads (2)", () => encounter.TopP1WaveCannonBaitsCount == 0,
                exit: ExitSbUlt("P1WaveCannonKyrios"));
        }

        void P2FirewallSolarRay(uint id, float delay)
        {
            SbUltTargetable(id, bossP2M, true, delay, "M/F appear",
                enter: EnterSbUlt("P2Invincibility", "P2PacketFilter"));
            SbUltCast(id + 0x10u, bossP2M, 31552u, 1.2f, 3f, false);
            SbUltCast(id + 0x20u, bossP2M, 32362u, 3.2f, 5f, false, "Tankbusters",
                enter: EnterSbUlt("SolarRayM", "SolarRayF"),
                exit: ExitSbUlt("SolarRayM", "SolarRayF"),
                hints: ScriptTimelineHint.Tankbuster);
        }

        void P2PartySynergy(uint id, float delay)
        {
            SbUltCast(id, bossP2M, 31550u, delay, 3f, false);
            SbUltTargetable(id + 0x10u, bossP2M, false, 3.1f, "M/F disappear",
                enter: EnterSbUlt("P2PartySynergy"));
            SbUltCond(id + 0x20u, 2.2f, "", () => encounter.TopSynergyDoubleAoesCount > 0,
                enter: EnterSbUlt("P2PartySynergyDoubleAOEs", "P2PartySynergyOpticalLaser"));
            SbUltCond(id + 0x21u, 5.1f, "Double AOEs", () => encounter.TopSynergyDoubleCasts > 0,
                exit: ExitSbUlt("P2PartySynergyDoubleAOEs"));

            SbUltCond(id + 0x30u, 6.4f, "Spreads", () => !encounter.TopSynergyFireActive,
                enter: CombineSbUlt(
                    EnterSbUlt("P2PartySynergyOptimizedFire"),
                    encounter.ShowTopOpticalLaser,
                    () => encounter.SetTopSynergyDistanceHints(true),
                    EnterSbUlt("P2PartySynergyEfficientBladework")),
                exit: ExitSbUlt("P2PartySynergyOptimizedFire"));
            SbUltCond(id + 0x31u, 0.4f, "", () => encounter.TopOpticalLaserCasts > 0,
                exit: CombineSbUlt(
                    ExitSbUlt("P2PartySynergyOpticalLaser"),
                    () => encounter.SetTopSynergyDistanceHints(false)));

            SbUltCond(id + 0x40u, 6.9f, "Knockback", () => encounter.TopDischargerCasts > 0,
                enter: EnterSbUlt("P2PartySynergyDischarger", "P2PartySynergySpotlight"),
                exit: ExitSbUlt("P2PartySynergyDischarger"));
            SbUltCond(id + 0x41u, 4.4f, "Stacks", () => encounter.TopEfficientBladeworkCasts > 0,
                enter: () => encounter.SetTopSynergyDistanceHints(true),
                exit: ExitSbUlt("P2PartySynergySpotlight", "P2PartySynergyEfficientBladework", "P2PartySynergy"));
            SbUltTargetable(id + 0x50u, bossP2M, true, 3.1f, "M/F reappear");
        }

        void P2LimitlessSynergy(uint id, float delay)
        {
            SbUltCast(id, bossP2F, 32369u, delay, 1f, true);
            SbUltCast(id + 0x10u, bossP2M, 31545u, 5.3f, 5f, true, "Remove debuffs");
            SbUltCastStart(id + 0x20u, bossP2M, 31557u, 5.0f, false, "F invincible",
                enter: EnterSbUlt("P2OptimizedPassageOfArms"));
            SbUltCond(id + 0x30u, 8.4f, "Baited rect + Tankbusters", () => encounter.TopBladedanceCasts > 0,
                enter: EnterSbUlt("P2OptimizedBladedance", "P2OptimizedSagittariusArrow", "P2BeyondDefense"),
                exit: ExitSbUlt("P2OptimizedBladedance", "P2OptimizedSagittariusArrow"),
                hints: ScriptTimelineHint.Tankbuster);
            SbUltCond(id + 0x40u, 6.0f, "", () => encounter.TopBeyondDefenseMechanic == 1);
            SbUltCond(id + 0x50u, 5.1f, "Jump bait", () => encounter.TopBeyondDefenseMechanic == 2);
            SbUltCond(id + 0x60u, 3.1f, "Flares + Stack", () => encounter.TopBeyondDefenseMechanic == 0,
                exit: ExitSbUlt("P2BeyondDefense"),
                hints: ScriptTimelineHint.Raidwide);
            SbUltCond(id + 0x70u, 10.2f, "Raidwide", () => encounter.TopCosmoMemoryCasts > 0,
                enter: EnterSbUlt("P2CosmoMemory"),
                exit: ExitSbUlt("P2CosmoMemory"),
                hints: ScriptTimelineHint.Raidwide);
            SbUltCastEnd(id + 0x80u, bossP2M, 27f, false, "Enrage",
                exit: ExitSbUlt("P2OptimizedPassageOfArms"));
        }

        void P3Intermission(uint id, float delay)
        {
            SbUltCond(id, delay, "", () => encounter.TopSniperCannonActive,
                enter: EnterSbUlt("P3SniperCannon"));
            SbUltCond(id + 1u, 0.1f, "", () => encounter.TopWaveRepeaterSeqsCount > 0,
                enter: EnterSbUlt("P3WaveRepeater"));
            SbUltCond(id + 0x10u, 3.0f, "", () => encounter.TopColossalAoesCount > 0,
                enter: EnterSbUlt("P3ColossalBlow"));
            SbUltCond(id + 0x11u, 2.0f, "Ring 1", () => encounter.TopWaveRepeaterCasts > 0);
            SbUltCond(id + 0x12u, 1.1f, "", () => encounter.TopColossalAoesCount > 3,
                enter: EnterSbUlt("P3IntermissionVoidzone"));
            SbUltCond(id + 0x13u, 1.0f, "Ring 2", () => encounter.TopWaveRepeaterCasts > 1);
            SbUltCond(id + 0x20u, 1.1f, "", () => encounter.TopWaveRepeaterSeqsCount > 1);
            SbUltCond(id + 0x21u, 1.0f, "Ring 3", () => encounter.TopWaveRepeaterCasts > 2);
            SbUltCond(id + 0x22u, 2.1f, "Ring 4", () => encounter.TopWaveRepeaterCasts > 3);
            SbUltCond(id + 0x30u, 1.9f, "Ring 5", () => encounter.TopWaveRepeaterCasts > 4);
            SbUltCond(id + 0x31u, 2.1f, "Ring 6", () => encounter.TopWaveRepeaterCasts > 5);
            SbUltCond(id + 0x40u, 1.8f, "Arms 1", () => encounter.TopColossalCasts > 0);
            SbUltCond(id + 0x41u, 0.3f, "Ring 7", () => encounter.TopWaveRepeaterCasts > 6);
            SbUltCond(id + 0x50u, 1.6f, "Stack/spread", () => !encounter.TopSniperCannonActive,
                exit: ExitSbUlt("P3SniperCannon"));
            SbUltCond(id + 0x51u, 0.4f, "", () => encounter.TopWaveRepeaterCasts > 7,
                exit: ExitSbUlt("P3WaveRepeater"));
            SbUltCond(id + 0x52u, 0.2f, "Arms 2", () => encounter.TopColossalCasts > 3,
                exit: ExitSbUlt("P3ColossalBlow"));
            SbUltTargetable(id + 0x100u, bossP3, true, 3.5f, "Boss reappears",
                exit: ExitSbUlt("P3IntermissionVoidzone"));
        }

        void P3HelloWorld(uint id, float delay)
        {
            SbUltCast(id, bossP3, 31573u, delay, 5f, true, "Hello World start + Raidwide",
                enter: EnterSbUlt("P3HelloWorld"),
                hints: ScriptTimelineHint.Raidwide);
            SbUltCast(id + 0x10u, bossP3, 31599u, 14.2f, 9f, true);
            SbUltCond(id + 0x12u, 1f, "Towers 1", () => encounter.TopHelloWorldCasts > 0);
            SbUltCond(id + 0x13u, 6f, "", () => encounter.TopHelloWorldRotExplodes > 0);
            SbUltCast(id + 0x20u, bossP3, 31599u, 5.1f, 9f, true);
            SbUltCond(id + 0x22u, 1f, "Towers 2", () => encounter.TopHelloWorldCasts > 4);
            SbUltCast(id + 0x30u, bossP3, 31599u, 11.1f, 9f, true);
            SbUltCond(id + 0x32u, 1f, "Towers 3", () => encounter.TopHelloWorldCasts > 8);
            SbUltCast(id + 0x40u, bossP3, 31599u, 11.1f, 9f, true);
            SbUltCond(id + 0x42u, 1f, "Towers 4", () => encounter.TopHelloWorldCasts > 12);
            SbUltCast(id + 0x50u, bossP3, 31588u, 13.2f, 8f, true, "Hello World resolve + Raidwide",
                exit: ExitSbUlt("P3HelloWorld"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void P3OversampledWaveCannon(uint id, float delay)
        {
            SbUltCastMulti(id, bossP3, [31595u, 31596u], delay, 10f, true,
                enter: EnterSbUlt("P3OversampledWaveCannon", "P3OversampledWaveCannonSpread"),
                exit: ExitSbUlt("P3OversampledWaveCannon"));
            SbUltCond(id + 2u, 0.1f, "Monitors", () => !encounter.TopP3MonitorSpreadActive,
                exit: ExitSbUlt("P3OversampledWaveCannonSpread"));
        }

        void P4WaveCannon(uint id, float delay)
        {
            SbUltTargetable(id, bossP3, true, delay, "Boss reappear");
            SbUltCast(id + 0x10u, bossP3, 31617u, 9.3f, 5f, true,
                enter: EnterSbUlt("P4WaveCannonProtean", "P4WaveCannonStack"));
            SbUltCond(id + 0x20u, 0.6f, "Proteans 1", () => encounter.TopP4ProteanCasts > 0);
            SbUltCond(id + 0x30u, 4.7f, "", () => encounter.TopP4ProteanAoeCasts > 0,
                enter: CombineSbUlt(
                    EnterSbUlt("P3WaveRepeater", "P4WaveCannonProteanAOE"),
                    () => encounter.SetTopP4StackImminent(true)),
                exit: ExitSbUlt("P4WaveCannonProteanAOE"));
            SbUltCond(id + 0x40u, 0.2f, "Stacks 1", () => !encounter.TopP4StackActive);
            SbUltCond(id + 0x50u, 2.5f, "", () => encounter.TopWaveRepeaterCasts > 0,
                enter: encounter.ShowTopP4Proteans);
            SbUltCond(id + 0x51u, 2.1f, "", () => encounter.TopWaveRepeaterCasts > 1);
            SbUltCond(id + 0x52u, 0.7f, "Proteans 2", () => encounter.TopP4ProteanCasts > 0);
            SbUltCond(id + 0x53u, 1.4f, "", () => encounter.TopWaveRepeaterCasts > 2,
                enter: CombineSbUlt(
                    EnterSbUlt("P4WaveCannonProteanAOE"),
                    () => encounter.SetTopP4StackImminent(true)));
            SbUltCond(id + 0x54u, 2.1f, "", () => encounter.TopWaveRepeaterCasts > 3);
            SbUltCond(id + 0x55u, 1.3f, "", () => encounter.TopP4ProteanAoeCasts > 0,
                exit: ExitSbUlt("P4WaveCannonProteanAOE"));
            SbUltCond(id + 0x56u, 0.2f, "Stack 2", () => !encounter.TopP4StackActive);
            SbUltCond(id + 0x60u, 5.3f, "Proteans 3", () => encounter.TopP4ProteanCasts > 0,
                enter: encounter.ShowTopP4Proteans,
                exit: ExitSbUlt("P4WaveCannonProtean"));
            SbUltCond(id + 0x61u, 4.5f, "", () => encounter.TopWaveRepeaterCasts > 4,
                enter: CombineSbUlt(
                    EnterSbUlt("P4WaveCannonProteanAOE"),
                    () => encounter.SetTopP4StackImminent(true)));
            SbUltCond(id + 0x62u, 0.3f, "", () => encounter.TopP4ProteanAoeCasts > 0,
                exit: ExitSbUlt("P4WaveCannonProteanAOE"));
            SbUltCond(id + 0x63u, 0.2f, "Stack 3", () => !encounter.TopP4StackActive,
                exit: ExitSbUlt("P4WaveCannonStack"));
            SbUltCond(id + 0x64u, 1.7f, "", () => encounter.TopWaveRepeaterCasts > 5);
            SbUltCond(id + 0x65u, 2.1f, "", () => encounter.TopWaveRepeaterCasts > 6);
            SbUltCond(id + 0x66u, 2.1f, "Ring 8", () => encounter.TopWaveRepeaterCasts > 7,
                exit: ExitSbUlt("P3WaveRepeater"));
        }

        void P4BlueScreen(uint id, float delay)
        {
            SbUltCast(id, bossP3, 31611u, delay, 8f, true);
            SbUltCond(id + 2u, 1f, "Enrage", () => encounter.TopBlueScreenCasts > 0,
                maxOverdue: 100f,
                enter: EnterSbUlt("P4BlueScreen"),
                exit: ExitSbUlt("P4BlueScreen"));
        }

        void P5SolarRay(uint id, float delay, bool afterModelChange)
        {
            SbUltCast(id, bossP5, afterModelChange ? 33197u : 33196u, delay, 5f, true, "Tankbuster 1",
                enter: EnterSbUlt("P5SolarRay"),
                hints: ScriptTimelineHint.Tankbuster);
            SbUltCond(id + 2u, 3.2f, "Tankbuster 2", () => encounter.TopP5SolarRayCasts > 1,
                exit: ExitSbUlt("P5SolarRay"),
                hints: ScriptTimelineHint.Tankbuster);
        }

        void P5RunMiDelta(uint id, float delay)
        {
            SbUltCast(id, bossP5, 31624u, delay, 5f, true, "Trio 1 raidwide", hints: ScriptTimelineHint.Raidwide);
            SbUltTargetable(id + 0x10u, bossP5, false, 3.1f, "Boss disappears",
                enter: EnterSbUlt("P5DeltaOpticalLaser", "P5Delta"));
            SbUltCond(id + 0x11u, 0.1f, "", () => encounter.TopDeltaOpticalSource != null);
            SbUltCond(id + 0x20u, 8.2f, "Fists spawn", () => encounter.TopDeltaPunchesSpawned > 0);
            SbUltCond(id + 0x30u, 7.0f, "", () => encounter.TopDeltaHasArmRotations);
            SbUltCond(id + 0x40u, 2.7f, "Tethers active", () => encounter.TopDeltaTethersActive);

            SbUltCond(id + 0x50u, 2.1f, "", () => encounter.TopDeltaOpticalCasts > 0,
                enter: EnterSbUlt("P5DeltaExplosion"),
                exit: ExitSbUlt("P5DeltaOpticalLaser"));
            SbUltCond(id + 0x51u, 0.1f, "Puddles bait", () => encounter.TopDeltaExplosionCastersCount > 0);

            SbUltCastStart(id + 0x60u, bossP5, 31527u, 0.3f, true, enter: EnterSbUlt("P5DeltaHyperPulse"));
            SbUltCond(id + 0x61u, 2.7f, "", () => encounter.TopDeltaExplosionCasts > 0,
                enter: EnterSbUlt("P2BeyondDefense"),
                exit: ExitSbUlt("P5DeltaExplosion"));
            SbUltCastEnd(id + 0x62u, bossP5, 2.2f, true);
            SbUltCond(id + 0x63u, 0.3f, "Bait rotates & jump", () => encounter.TopBeyondDefenseMechanic == 2);

            SbUltCond(id + 0x70u, 4.8f, "Monitors", () => !encounter.TopDeltaMonitorActive,
                enter: EnterSbUlt("P5DeltaOversampledWaveCannon"),
                exit: ExitSbUlt("P5DeltaOversampledWaveCannon"));
            SbUltCond(id + 0x71u, 0.3f, "", () => encounter.TopBeyondDefenseMechanic == 0,
                exit: ExitSbUlt("P2BeyondDefense"));
            SbUltCond(id + 0x72u, 0.2f, "", () => encounter.TopDeltaHyperPulseCasts >= 36,
                exit: ExitSbUlt("P5DeltaHyperPulse"));

            SbUltCond(id + 0x80u, 2.4f, "", () => encounter.TopDeltaSwivelActive,
                enter: EnterSbUlt("P5DeltaSwivelCannon"));
            SbUltCond(id + 0x82u, 10f, "Cleave", () => !encounter.TopDeltaSwivelActive,
                enter: EnterSbUlt("P5NearDistantWorld"),
                exit: ExitSbUlt("P5DeltaSwivelCannon"));
            SbUltCond(id + 0x83u, 0.7f, "Near/far 1", () => encounter.TopNearJumpsDone("P5NearDistantWorld") > 0);
            SbUltCond(id + 0x84u, 1.0f, "Near/far 2", () => encounter.TopNearJumpsDone("P5NearDistantWorld") > 1);
            SbUltCond(id + 0x85u, 1.0f, "Near/far 3", () => encounter.TopNearJumpsDone("P5NearDistantWorld") > 2,
                exit: ExitSbUlt("P5NearDistantWorld"));
            SbUltTargetable(id + 0x90u, bossP5, true, 2.2f, "Boss reappears",
                exit: ExitSbUlt("P5Delta"));
        }

        void P5RunMiSigma(uint id, float delay)
        {
            SbUltCast(id, bossP5, 32788u, delay, 5f, true, "Trio 2 raidwide", hints: ScriptTimelineHint.Raidwide);
            SbUltTargetable(id + 0x10u, bossP5, false, 3.1f, "Boss disappears",
                enter: EnterSbUlt("P5Sigma"));

            SbUltCond(id + 0x20u, 10.3f, "", () => encounter.TopSigmaWaveCannonBaitsCount > 0,
                enter: EnterSbUlt("P5SigmaWaveCannon"));
            SbUltCond(id + 0x22u, 8.8f, "Proteans", () => encounter.TopSigmaHyperPulseCasts > 0,
                enter: EnterSbUlt("P5SigmaHyperPulse"),
                exit: ExitSbUlt("P5SigmaHyperPulse"));
            SbUltCond(id + 0x23u, 0.2f, "", () => encounter.TopSigmaWaveCannonCasts > 0,
                exit: ExitSbUlt("P5SigmaWaveCannon"));

            SbUltCond(id + 0x40u, 2.7f, "", () => encounter.TopSigmaTowersCount > 0,
                enter: EnterSbUlt("P5SigmaTowers"));
            SbUltCond(id + 0x41u, 5.9f, "Knockback", () => encounter.TopDischargerCasts > 0,
                enter: EnterSbUlt("P2PartySynergyDischarger"),
                exit: ExitSbUlt("P2PartySynergyDischarger"));
            SbUltCond(id + 0x42u, 3.9f, "Towers", () => encounter.TopSigmaTowerCasts > 0,
                exit: ExitSbUlt("P5SigmaTowers", "P5Sigma"));

            SbUltCond(id + 0x100u, 4.3f, "", () => encounter.TopSigmaRearLasersActive,
                enter: EnterSbUlt("P5SigmaDoubleAOEs", "P5SigmaRearLasers"));
            SbUltCond(id + 0x110u, 10.1f, "Lasers start", () => encounter.TopSigmaRearLaserCasts > 0);
            SbUltCond(id + 0x120u, 3.1f, "Cross/sides", () => encounter.TopSigmaDoubleCasts > 0,
                enter: () => encounter.SetTopSigmaDoubleShow(true),
                exit: ExitSbUlt("P5SigmaDoubleAOEs"));
            SbUltCond(id + 0x130u, 4.5f, "Lasers end", () => encounter.TopSigmaRearLaserCasts >= 14,
                enter: EnterSbUlt("P5SigmaHyperPulse", "P5SigmaNearDistantWorld"),
                exit: ExitSbUlt("P5SigmaRearLasers"));
            SbUltCond(id + 0x140u, 2.3f, "Near/far 1", () => encounter.TopNearJumpsDone("P5SigmaNearDistantWorld") > 0);
            SbUltCond(id + 0x142u, 1.0f, "Near/far 2", () => encounter.TopNearJumpsDone("P5SigmaNearDistantWorld") > 1);
            SbUltCond(id + 0x143u, 1.0f, "Near/far 3", () => encounter.TopNearJumpsDone("P5SigmaNearDistantWorld") > 2,
                exit: ExitSbUlt("P5SigmaNearDistantWorld", "P5SigmaHyperPulse"));

            SbUltTargetable(id + 0x150u, bossP5, true, 2.6f, "Boss reappears");
        }

        void P5RunMiOmega(uint id, float delay)
        {
            SbUltCast(id, bossP5, 32789u, delay, 5f, true, "Trio 3 raidwide", hints: ScriptTimelineHint.Raidwide);
            SbUltCond(id + 0x10u, 3.1f, "", () => encounter.TopOmegaHaveDebuffs,
                enter: EnterSbUlt("P5OmegaNearDistantWorld"));
            SbUltCond(id + 0x20u, 2.1f, "", () => encounter.TopOmegaDoubleAoesCount > 0,
                enter: EnterSbUlt("P5OmegaDoubleAOEs", "P5OmegaDiffuseWaveCannon"));
            SbUltCond(id + 0x21u, 4f, "", () => encounter.TopOmegaDoubleAoesCount > 3);
            SbUltCond(id + 0x30u, 9.1f, "AOEs 1", () => encounter.TopOmegaDoubleCasts > 0);
            SbUltCond(id + 0x40u, 4f, "AOEs 2", () => encounter.TopOmegaDoubleCasts > 3,
                exit: ExitSbUlt("P5OmegaDoubleAOEs", "P5OmegaDiffuseWaveCannon"));
            SbUltTargetable(id + 0x50u, bossP5, false, 3.1f, "Boss disappears");

            SbUltCond(id + 0x100u, 0.2f, "", () => encounter.TopOmegaMonitorActive,
                enter: CombineSbUlt(encounter.ShowTopOmegaNdwFirst, EnterSbUlt("P5OmegaOversampledWaveCannon")));
            SbUltCond(id + 0x110u, 9.6f, "Near/far 1", () => encounter.TopNearJumpsDone("P5OmegaNearDistantWorld") > 0);
            SbUltCond(id + 0x112u, 1.0f, "Near/far 2", () => encounter.TopNearJumpsDone("P5OmegaNearDistantWorld") > 1);
            SbUltCond(id + 0x113u, 1.0f, "Near/far 3", () => encounter.TopNearJumpsDone("P5OmegaNearDistantWorld") > 2,
                exit: ExitSbUlt("P5OmegaOversampledWaveCannon"));

            SbUltCond(id + 0x200u, 2.1f, "", () => encounter.TopOmegaBlasterBaitsCount > 0,
                enter: CombineSbUlt(encounter.ShowTopOmegaNdwSecond, EnterSbUlt("P5OmegaBlaster")));
            SbUltCond(id + 0x210u, 12.2f, "Tethers", () => encounter.TopOmegaBlasterCasts > 0,
                exit: ExitSbUlt("P5OmegaBlaster"));
            SbUltCond(id + 0x220u, 1.7f, "Near/far 4", () => encounter.TopNearJumpsDone("P5OmegaNearDistantWorld") > 0);
            SbUltCond(id + 0x221u, 1.0f, "Near/far 5", () => encounter.TopNearJumpsDone("P5OmegaNearDistantWorld") > 1);
            SbUltCond(id + 0x222u, 1.0f, "Near/far 6", () => encounter.TopNearJumpsDone("P5OmegaNearDistantWorld") > 2,
                exit: ExitSbUlt("P5OmegaNearDistantWorld"));
            SbUltTargetable(id + 0x300u, bossP5, true, 2.3f, "Boss reappears");
        }

        void P6FlashGales(uint id, float delay)
        {
            SbUltCond(id, delay, "Auto 1", () => encounter.TopFlashGaleCasts >= 2,
                enter: EnterSbUlt("P6FlashGale"));
            SbUltCond(id + 0x10u, 3.1f, "Auto 2", () => encounter.TopFlashGaleCasts >= 4,
                exit: ExitSbUlt("P6FlashGale"));
        }

        void P6CosmoMemory(uint id, float delay)
        {
            SbUltTargetable(id, bossP6, true, delay, "Boss appears");
            SbUltCast(id + 0x1000u, bossP6, 31649u, 7.2f, 6f, true, "Raidwide (tank LB3)",
                hints: ScriptTimelineHint.Raidwide);
        }

        void P6CosmoArrowCosmoDive(uint id, float delay)
        {
            SbUltCast(id, bossP6, 31650u, delay, 6f, true, enter: EnterSbUlt("P6CosmoArrow"));
            SbUltCond(id + 0x10u, 2f, "Exasquare 1", () => encounter.TopCosmoArrowCasts > 0);
            SbUltCond(id + 0x11u, 2f, "Exasquare 2", () => encounter.TopCosmoArrowCasts >= 10);
            SbUltCond(id + 0x12u, 2f, "Exasquare 3", () => encounter.TopCosmoArrowCasts >= 18);
            SbUltCond(id + 0x13u, 2f, "Exasquare 4", () => encounter.TopCosmoArrowCasts >= 26);

            SbUltCastStart(id + 0x20u, bossP6, 31654u, 1.1f, true);
            SbUltCond(id + 0x21u, 0.9f, "Exasquare 5", () => encounter.TopCosmoArrowCasts >= (encounter.TopCosmoArrowIsOutIn ? 34 : 30),
                enter: EnterSbUlt("P6CosmoDive"));
            SbUltCond(id + 0x22u, 2f, "Exasquare 6", () => encounter.TopCosmoArrowCasts >= (encounter.TopCosmoArrowIsOutIn ? 38 : 34));
            SbUltCond(id + 0x23u, 2f, "Exasquare 7", () => encounter.TopCosmoArrowCasts >= (encounter.TopCosmoArrowIsOutIn ? 42 : 38));
            SbUltCastEnd(id + 0x24u, bossP6, 0.7f, true);
            SbUltCond(id + 0x30u, 2.5f, "Tankbusters + Stack", () => !encounter.TopCosmoDiveActive,
                exit: ExitSbUlt("P6CosmoDive", "P6CosmoArrow"),
                hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.Tankbuster);
        }

        void P6UnlimitedWaveCannon(uint id, float delay)
        {
            SbUltCast(id, bossP6, 31660u, delay, 5f, true, enter: EnterSbUlt("P6WaveCannonExaflare"));
            SbUltCond(id + 0x10u, 5f, "Puddles bait", () => encounter.TopSimpleAoeCastersCount("P6WaveCannonPuddle") > 0,
                enter: EnterSbUlt("P6WaveCannonPuddle"));
            SbUltCond(id + 0x11u, 2f, "Exaflares start", () => encounter.TopP6ExaflareCasts > 0);

            SbUltCastStart(id + 0x100u, bossP6, 31657u, 11.2f, true,
                exit: ExitSbUlt("P6WaveCannonPuddle", "P6WaveCannonExaflare"));
            SbUltCond(id + 0x101u, 3f, "Proteans 1", () => encounter.TopP6ProteansCasts > 0,
                enter: EnterSbUlt("P6WaveCannonProteans"));
            SbUltCond(id + 0x102u, 2f, "Proteans 2", () => encounter.TopP6ProteansCasts > 4,
                exit: ExitSbUlt("P6WaveCannonProteans"));
            SbUltCastEnd(id + 0x103u, bossP6, 5.9f, true, enter: EnterSbUlt("P6WaveCannonWildCharge"));
            SbUltCond(id + 0x104u, 0.4f, "Wild charge", () => encounter.TopP6WildChargeCasts > 0,
                exit: ExitSbUlt("P6WaveCannonWildCharge"),
                hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.Tankbuster);
        }

        void P6CosmoArrowWaveCannon(uint id, float delay)
        {
            SbUltCast(id, bossP6, 31650u, delay, 6f, true, enter: EnterSbUlt("P6CosmoArrow"));
            SbUltCond(id + 0x10u, 2f, "Exasquare 1", () => encounter.TopCosmoArrowCasts > 0);
            SbUltCond(id + 0x11u, 2f, "Exasquare 2", () => encounter.TopCosmoArrowCasts >= 10);
            SbUltCond(id + 0x12u, 2f, "Exasquare 3", () => encounter.TopCosmoArrowCasts >= 18);
            SbUltCastStart(id + 0x100u, bossP6, 31657u, 2f, true, "Exasquare 4");
            SbUltCond(id + 0x101u, 3f, "Proteans 1", () => encounter.TopP6ProteansCasts > 0,
                enter: EnterSbUlt("P6WaveCannonProteans"));
            SbUltCond(id + 0x102u, 2f, "Proteans 2", () => encounter.TopP6ProteansCasts > 4,
                exit: ExitSbUlt("P6WaveCannonProteans"));
            SbUltCastEnd(id + 0x103u, bossP6, 5.9f, true, enter: EnterSbUlt("P6WaveCannonWildCharge"));
            SbUltCond(id + 0x104u, 0.4f, "Wild charge", () => encounter.TopP6WildChargeCasts > 0,
                exit: ExitSbUlt("P6WaveCannonWildCharge", "P6CosmoArrow"),
                hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.Tankbuster);
        }

        void P6UnlimitedWaveCannonCosmoDive(uint id, float delay)
        {
            SbUltCast(id, bossP6, 31660u, delay, 5f, true, enter: EnterSbUlt("P6WaveCannonExaflare"));
            SbUltCond(id + 0x10u, 5f, "Puddles bait", () => encounter.TopSimpleAoeCastersCount("P6WaveCannonPuddle") > 0,
                enter: EnterSbUlt("P6WaveCannonPuddle"));
            SbUltCond(id + 0x11u, 2f, "Exaflares start", () => encounter.TopP6ExaflareCasts > 0);
            SbUltCast(id + 0x20u, bossP6, 31654u, 6.2f, 5.6f, true, enter: EnterSbUlt("P6CosmoDive"));
            SbUltCond(id + 0x30u, 2.5f, "Tankbusters + Stack", () => !encounter.TopCosmoDiveActive,
                exit: ExitSbUlt("P6CosmoDive", "P6WaveCannonExaflare", "P6WaveCannonPuddle"),
                hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.Tankbuster);
        }

        void P6CosmoMeteor(uint id, float delay)
        {
            SbUltCast(id, bossP6, 31664u, delay, 5f, true);
            SbUltCond(id + 0x10u, 0.1f, "Puddles bait", () => encounter.TopSimpleAoeCastersCount("P6CosmoMeteorPuddles") > 0,
                enter: EnterSbUlt("P6CosmoMeteorPuddles"));
            SbUltCond(id + 0x20u, 4.0f, "", () => encounter.TopCosmoMeteorPuddleCasts > 0,
                enter: EnterSbUlt("P6CosmoMeteorSpread", "P6CosmoMeteorAddComet", "P6CosmoMeteorAddMeteor"),
                exit: ExitSbUlt("P6CosmoMeteorPuddles"));
            SbUltCond(id + 0x30u, 1.2f, "Spreads 1", () => encounter.TopCosmoMeteorSpreadCasts > 0);
            SbUltCond(id + 0x31u, 1.0f, "Spreads 2", () => encounter.TopCosmoMeteorSpreadCasts > 4);
            SbUltCond(id + 0x32u, 5.0f, "Spreads 3", () => encounter.TopCosmoMeteorSpreadCasts > 8);
            SbUltCond(id + 0x33u, 1.0f, "Spreads 4", () => encounter.TopCosmoMeteorSpreadCasts > 12,
                exit: ExitSbUlt("P6CosmoMeteorSpread"));
            SbUltCond(id + 0x40u, 2.9f, "Caster LB", () => encounter.TopCosmoMeteorFlaresActive,
                enter: EnterSbUlt("P6CosmoMeteorFlares"));
            SbUltCond(id + 0x41u, 8.1f, "Flares + Ranged LB", () => !encounter.TopCosmoMeteorFlaresActive,
                exit: ExitSbUlt("P6CosmoMeteorFlares", "P6CosmoMeteorAddComet", "P6CosmoMeteorAddMeteor"));
        }

        void P6MagicNumbers(uint id, float delay)
        {
            SbUltCast(id, bossP6, 31670u, delay, 5f, true, "Tank+Heal LB 1");
            SbUltCast(id + 0x1000u, bossP6, 31670u, 11.2f, 5f, true, "Tank+Heal LB 2");
            SbUltCast(id + 0x2000u, bossP6, 31648u, 9.1f, 16f, true);
            Add(id + 0x2010u, 14f, "Enrage", () => false);
        }

        switch (encounter.StormbloodUltimatePhase)
        {
            case 0:
                P1ProgramLoop(0u, 10.2f);
                P1Pantokrator(0x10000u, 8.2f);
                P1WaveCannons(0x20000u, 6.7f);
                SbUltCast(0x30000u, bossP1, 31480u, 5.8f, 5f, true, "Enrage");
                break;
            case 1:
                P2FirewallSolarRay(0u, 3.4f);
                P2PartySynergy(0x10000u, 13.4f);
                P2LimitlessSynergy(0x20000u, 9.2f);
                break;
            case 2:
                P3Intermission(0u, 9.3f);
                P3HelloWorld(0x10000u, 4.2f);
                P3OversampledWaveCannon(0x20000u, 11.5f);
                SbUltCast(0x30000u, bossP3, 31560u, 6.0f, 10f, true, "Enrage");
                break;
            case 3:
                P4WaveCannon(0u, 7.2f);
                P4BlueScreen(0x10000u, 1.0f);
                break;
            case 4:
                SbUltTargetable(0u, bossP5, true, 15.5f, "Boss appears");
                P5SolarRay(0x10000u, 3.1f, false);
                P5RunMiDelta(0x20000u, 8.4f);
                P5SolarRay(0x30000u, 9.2f, false);
                P5RunMiSigma(0x40000u, 8.4f);
                P5SolarRay(0x50000u, 4.1f, true);
                P5RunMiOmega(0x60000u, 8.5f);
                P5SolarRay(0x70000u, 4.1f, true);
                SbUltCast(0x80000u, bossP5, 31623u, 8.9f, 10f, true, "Enrage", enter: EnterSbUlt("P5BlindFaith"));
                break;
            case 5:
                P6CosmoMemory(0u, 55.8f);
                P6FlashGales(0x10000u, 5.0f);
                P6CosmoArrowCosmoDive(0x20000u, 0.3f);
                P6FlashGales(0x30000u, 7.5f);
                P6UnlimitedWaveCannon(0x40000u, 0.3f);
                P6FlashGales(0x50000u, 4.9f);
                P6CosmoArrowWaveCannon(0x60000u, 0.3f);
                P6FlashGales(0x70000u, 4.9f);
                P6UnlimitedWaveCannonCosmoDive(0x80000u, 0.3f);
                P6FlashGales(0x90000u, 7.5f);
                P6CosmoMeteor(0xA0000u, 3.5f);
                P6MagicNumbers(0xB0000u, 7.1f);
                break;
        }
    }

    private void BuildDSW1()
    {
        Func<BozjaActor?> adelphel = encounter.Dsw1Adelphel;
        Func<BozjaActor?> grinnaux = encounter.Dsw1Grinnaux;
        Func<BozjaActor?> charibert = encounter.Dsw1Charibert;

        void HoliestOfHoly(uint id, float delay, Action? enter = null, ScriptTimelineHint extraHints = ScriptTimelineHint.None)
        {
            SbUltCast(id, adelphel, 25300u, delay, 4f, false, "Raidwide",
                enter: enter,
                hints: ScriptTimelineHint.Raidwide | extraHints);
        }

        void Heavensblaze(uint id, float delay)
        {
            SbUltCast(id, grinnaux, 25306u, delay, 5f, false, "Donut + Tankbuster",
                enter: EnterSbUlt("EmptyDimension", "HolyShieldBash", "HolyBladedance", "Heavensblaze"),
                exit: ExitSbUlt("EmptyDimension", "HolyShieldBash"),
                hints: ScriptTimelineHint.Tankbuster);
            SbUltCast(id + 0x10u, charibert, 25309u, 0.1f, 5f, false, "Stack",
                exit: ExitSbUlt("HolyBladedance", "Heavensblaze"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void HyperdimensionalSlash(uint id, float delay)
        {
            SbUltCastStart(id, grinnaux, 25302u, delay, false, "Adelphel disappear",
                enter: EnterSbUlt("HyperdimensionalSlash"),
                hints: ScriptTimelineHint.PositioningStart);
            SbUltCastEnd(id + 1u, grinnaux, 5f, false);
            SbUltCond(id + 0x10u, 1.1f, "Slash 1", () => encounter.Dsw1SlashCasts >= 1);
            SbUltCond(id + 0x11u, 7.1f, "Slash 2", () => encounter.Dsw1SlashCasts >= 2,
                exit: ExitSbUlt("HyperdimensionalSlash"),
                hints: ScriptTimelineHint.PositioningEnd);
        }

        void ShiningBlade(uint id, float delay)
        {
            SbUltCastStart(id, grinnaux, 25308u, delay, false,
                enter: EnterSbUlt("ShiningBladeKnockback", "ShiningBladeFlares"),
                hints: ScriptTimelineHint.PositioningStart);
            SbUltCastEnd(id + 1u, grinnaux, 4f, false, "Knockback");
            SbUltCastEnd(id + 2u, adelphel, 1.1f, false, "Raidwide",
                hints: ScriptTimelineHint.Raidwide);
            SbUltCond(id + 8u, 7.9f, "Execution", () => encounter.Dsw1ExecutionCasts > 0,
                enter: EnterSbUlt("ShiningBladeExecution"),
                exit: ExitSbUlt("ShiningBladeExecution"),
                hints: ScriptTimelineHint.Tankbuster);
            SbUltCond(id + 0x10u, 0.6f, "Charges", () => encounter.Dsw1FlaresDone,
                exit: ExitSbUlt("ShiningBladeKnockback", "ShiningBladeFlares"));
        }

        void HoliestHallowing(uint id, float delay, bool clearPosFlag)
        {
            SbUltCastStart(id, adelphel, 25296u, delay, false);
            Add(id + 1u, 4f, "Heal", () => adelphel()?.Actor.Cast == null && Elapsed >= 4f, overdue: false,
                enter: EnterSbUlt("HoliestHallowing"),
                exit: ExitSbUlt("HoliestHallowing"),
                hints: clearPosFlag ? ScriptTimelineHint.PositioningEnd : ScriptTimelineHint.None);
        }

        void Heavensflame(uint id, float delay)
        {
            SbUltCastStart(id, charibert, 25310u, delay, false,
                enter: EnterSbUlt("HeavensflameKnockback"),
                hints: ScriptTimelineHint.PositioningStart);
            SbUltCast(id + 0x10u, grinnaux, 25308u, 1.1f, 4f, false, "Knockback");
            SbUltCastEnd(id + 0x20u, charibert, 1.9f, false);
            SbUltCond(id + 0x30u, 0.6f, "Heavensflame", () => encounter.Dsw1HeavensflameCasts > 0,
                enter: EnterSbUlt("HeavensflameAOE"),
                exit: ExitSbUlt("HeavensflameAOE", "HeavensflameKnockback"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void EmptyFullDimension(uint id, float delay)
        {
            HoliestOfHoly(id, delay,
                enter: EnterSbUlt("EmptyDimension", "FullDimension"),
                extraHints: ScriptTimelineHint.PositioningStart);
            SbUltCastEnd(id + 0x10u, grinnaux, 2f, false, "Donut/circle",
                exit: ExitSbUlt("EmptyDimension", "FullDimension"),
                hints: ScriptTimelineHint.PositioningEnd);
        }

        void AdelphelGrinnauxEnrage(uint id, float delay)
        {
            Add(id, delay, "", () => (adelphel()?.Actor.Cast?.ActionId == 25292u) || (grinnaux()?.Actor.Cast?.ActionId == 25293u), overdue: false);
            Add(id + 1u, 3f, "Adelphel/Grinnaux Enrage", () => adelphel()?.Actor.Cast == null && grinnaux()?.Actor.Cast == null, overdue: false);
        }

        switch (encounter.StormbloodUltimatePhase)
        {
            case 0:
                HoliestOfHoly(0u, 5.2f);
                Heavensblaze(0x10000u, 8.2f);
                HyperdimensionalSlash(0x20000u, 10.4f);
                ShiningBlade(0x30000u, 3.9f);
                HoliestHallowing(0x40000u, 2.7f, true);
                Heavensflame(0x50000u, 4.9f);
                HoliestHallowing(0x60000u, 1.6f, true);
                EmptyFullDimension(0x70000u, 4.1f);
                HoliestHallowing(0x80000u, 5.1f, false);
                HoliestOfHoly(0x90000u, 5f);
                AdelphelGrinnauxEnrage(0xA0000u, 2.2f);
                break;
            case 1:
                SbUltTargetable(0u, charibert, false, 0f);
                SbUltTargetable(1u, charibert, true, 4f, "Appear");
                SbUltCastStart(2u, charibert, 25316u, 0.1f, true,
                    enter: EnterSbUlt("PureOfHeartBrightwing", "PureOfHeartSkyblindBait", "PureOfHeartSkyblind"));
                SbUltCond(0x10u, 15.4f, "Cone 1", () => encounter.Dsw1BrightwingCasts > 0);
                SbUltCond(0x20u, 5f, "Cone 2", () => encounter.Dsw1BrightwingCasts > 2);
                SbUltCond(0x30u, 5f, "Cone 3", () => encounter.Dsw1BrightwingCasts > 4);
                SbUltCond(0x40u, 5f, "Cone 4", () => encounter.Dsw1BrightwingCasts > 6,
                    exit: ExitSbUlt("PureOfHeartBrightwing"));
                SbUltCastEnd(0x50u, charibert, 5f, true, "Raidwide");
                SbUltTargetable(0x60u, charibert, false, 2.1f, "Disappear");
                break;
        }
    }

    private void BuildDSW2()
    {
        Func<BozjaActor?> bossP2 = encounter.Dsw2BossP2;
        Func<BozjaActor?> bossP3 = encounter.Dsw2BossP3;
        Func<BozjaActor?> leftEye = encounter.Dsw2LeftEye;
        Func<BozjaActor?> rightEye = encounter.Dsw2RightEye;
        Func<BozjaActor?> serCharibert = encounter.Dsw2SerCharibert;
        Func<BozjaActor?> spear = encounter.Dsw2Spear;
        Func<BozjaActor?> bossP5 = encounter.Dsw2BossP5;
        Func<BozjaActor?> nidhoggP6 = encounter.Dsw2NidhoggP6;
        Func<BozjaActor?> hraesvelgrP6 = encounter.Dsw2HraesvelgrP6;
        Func<BozjaActor?> bossP7 = encounter.Dsw2BossP7;

        void P2AscalonsMercyConcealedMight(uint id, float delay)
        {
            SbUltCast(id, bossP2, 25544u, delay, 3f, true, hints: ScriptTimelineHint.PositioningStart);
            SbUltCond(id + 2u, 1.6f, "Baited cones", () => encounter.Dsw2AscalonsMercyCasts > 0,
                enter: EnterSbUlt("P2AscalonsMercyConcealed"),
                exit: ExitSbUlt("P2AscalonsMercyConcealed"),
                hints: ScriptTimelineHint.PositioningEnd);
            SbUltCond(id + 0x1000u, 4.9f, "3x tankbuster cones", () => encounter.Dsw2AscalonMightCasts > 2,
                enter: EnterSbUlt("AscalonMight"),
                exit: ExitSbUlt("AscalonMight"),
                hints: ScriptTimelineHint.Tankbuster);
        }

        void P2StrengthOfTheWard(uint id, float delay)
        {
            SbUltCast(id, bossP2, 25555u, delay, 4f, true);
            SbUltTargetable(id + 0x10u, bossP2, false, 3.1f, "Trio 1");
            SbUltCastStart(id + 0x20u, bossP2, 25548u, 3.6f, true,
                enter: EnterSbUlt("P2StrengthOfTheWard1LightningStorm", "P2StrengthOfTheWard1SpiralThrust", "P2StrengthOfTheWard1HeavyImpact"));
            SbUltCastEnd(id + 0x21u, bossP2, 5.7f, true);
            SbUltCond(id + 0x30u, 0.3f, "Charges + Ring 1", () => encounter.Dsw2P2HeavyImpactCasts > 0,
                exit: ExitSbUlt("P2StrengthOfTheWard1SpiralThrust"));
            SbUltCond(id + 0x40u, 1.9f, "Ring 2", () => encounter.Dsw2P2HeavyImpactCasts > 1,
                exit: ExitSbUlt("P2StrengthOfTheWard1LightningStorm"));
            SbUltCond(id + 0x60u, 1.9f, "Ring 3", () => encounter.Dsw2P2HeavyImpactCasts > 2);
            SbUltCond(id + 0x80u, 1.9f, "Ring 4", () => encounter.Dsw2P2HeavyImpactCasts > 3,
                enter: EnterSbUlt("P2AscalonsMercyConcealed"));
            SbUltCond(id + 0x90u, 1f, "Baited cones", () => encounter.Dsw2AscalonsMercyCasts > 0,
                exit: ExitSbUlt("P2AscalonsMercyConcealed"));
            SbUltCond(id + 0xA0u, 0.9f, "Ring 5", () => encounter.Dsw2P2HeavyImpactCasts > 4,
                enter: EnterSbUlt("P2StrengthOfTheWard2SpreadStack", "P2StrengthOfTheWard2Voidzones", "P2StrengthOfTheWard2Charges"),
                exit: ExitSbUlt("P2StrengthOfTheWard1HeavyImpact"));
            SbUltCond(id + 0x100u, 9f, "Void zones + Leaps + Charges + Stacks", () => encounter.Dsw2Sotw2Done,
                exit: ExitSbUlt("P2StrengthOfTheWard2SpreadStack", "P2StrengthOfTheWard2Voidzones", "P2StrengthOfTheWard2Charges"),
                hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.Tankbuster);
            SbUltCond(id + 0x110u, 3.3f, "Towers", () => encounter.Dsw2P2Towers1Casts > 0,
                enter: EnterSbUlt("P2StrengthOfTheWard2Towers"),
                exit: ExitSbUlt("P2StrengthOfTheWard2Towers"));
            SbUltTargetable(id + 0x120u, bossP2, true, 1.7f, "Reappear");
        }

        void P2AncientQuaga(uint id, float delay)
            => SbUltCast(id, bossP2, 25542u, delay, 6f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void P2HeavenlyHeelAscalonMight(uint id, float delay)
        {
            SbUltCast(id, bossP2, 25543u, delay, 4f, true, "Tankbuster", hints: ScriptTimelineHint.Tankbuster);
            SbUltCond(id + 0x1000u, 6.5f, "3x tankbuster cones", () => encounter.Dsw2AscalonMightCasts > 2,
                enter: EnterSbUlt("AscalonMight"),
                exit: ExitSbUlt("AscalonMight"));
        }

        void P2SanctityOfTheWard(uint id, float delay)
        {
            SbUltCast(id, bossP2, 25569u, delay, 4f, true);
            SbUltTargetable(id + 0x10u, bossP2, false, 3.1f, "Trio 2");
            SbUltCastStart(id + 0x20u, bossP2, 25552u, 5.6f, true,
                enter: EnterSbUlt("P2SanctityOfTheWard1Gaze", "P2SanctityOfTheWard1Sever", "P2SanctityOfTheWard1Flares", "P2SanctityOfTheWard1Hints"));
            SbUltCastEnd(id + 0x21u, bossP2, 4f, true);
            SbUltCond(id + 0x30u, 1.2f, "Gazes", () => encounter.Dsw2P2GazeCasts > 0,
                exit: ExitSbUlt("P2SanctityOfTheWard1Gaze"));
            SbUltCond(id + 0x40u, 6.1f, "Charges", () => encounter.Dsw2FlareCasts >= 18,
                exit: ExitSbUlt("P2SanctityOfTheWard1Hints", "P2SanctityOfTheWard1Flares", "P2SanctityOfTheWard1Sever"));
            SbUltCond(id + 0x100u, 11.9f, "Storms", () => encounter.Dsw2HiemalStormCasts > 0,
                enter: EnterSbUlt("P2SanctityOfTheWard2HeavensStakeCircles", "P2SanctityOfTheWard2HeavensStakeDonut", "P2SanctityOfTheWard2HiemalStorm", "P2SanctityOfTheWard2Towers1"),
                exit: ExitSbUlt("P2SanctityOfTheWard2HeavensStakeCircles", "P2SanctityOfTheWard2HeavensStakeDonut", "P2SanctityOfTheWard2HiemalStorm"));
            SbUltCond(id + 0x110u, 4.2f, "Towers 1", () => encounter.Dsw2Sotw2Towers1Casts > 0,
                enter: EnterSbUlt("P2SanctityOfTheWard2VoidzoneFire", "P2SanctityOfTheWard2VoidzoneIce", "P2SanctityOfTheWard2Towers2"));
            SbUltCond(id + 0x120u, 10.4f, "Knockback", () => encounter.Dsw2Sotw2KbCasts > 0,
                enter: EnterSbUlt("P2SanctityOfTheWard2Knockback"),
                exit: ExitSbUlt("P2SanctityOfTheWard2Knockback", "P2SanctityOfTheWard2VoidzoneFire", "P2SanctityOfTheWard2VoidzoneIce"));
            SbUltCond(id + 0x130u, 3f, "Towers 2", () => encounter.Dsw2Sotw2Towers2Casts > 0,
                exit: ExitSbUlt("P2SanctityOfTheWard2Towers1", "P2SanctityOfTheWard2Towers2"));
            SbUltTargetable(id + 0x200u, bossP2, true, 4.5f, "Reappear");
        }

        void P2UltimateEnd(uint id, float delay)
        {
            SbUltCond(id, delay, "Raidwide", () => encounter.Dsw2UltimateEndCasts > 0,
                enter: EnterSbUlt("P2UltimateEnd"),
                exit: ExitSbUlt("P2UltimateEnd"),
                hints: ScriptTimelineHint.Raidwide);
            SbUltCond(id + 1u, 3.5f, "Vulnerable", () => encounter.Dsw2DiscomposedApplied,
                enter: EnterSbUlt("P2Discomposed"),
                exit: ExitSbUlt("P2Discomposed"));
        }

        void P2BroadSwing(uint id, float delay)
        {
            SbUltCastMulti(id, bossP2, [25537u, 25536u], delay, 3f, true, enter: EnterSbUlt("P2BroadSwing"));
            SbUltCond(id + 2u, 2.8f, "Swings", () => encounter.Dsw2BroadSwingCasts >= 3, exit: ExitSbUlt("P2BroadSwing"));
        }

        void P3Dives(uint id, float delay)
        {
            SbUltCast(id, bossP3, 26381u, delay, 5f, true, "Dive start",
                enter: EnterSbUlt("P3DiveFromGrace", "P3Geirskogul"));
            SbUltCastMulti(id + 0x10u, bossP3, [26386u, 26387u], 2.1f, 7.6f, true, "Stack + Jump 1",
                enter: EnterSbUlt("P3GnashAndLash"),
                hints: ScriptTimelineHint.Raidwide);
            SbUltCond(id + 0x20u, 3.7f, "In/out 1", () => encounter.Dsw2GnashCasts >= 1);
            SbUltCond(id + 0x30u, 3.1f, "Towers 1 + In/out 2", () => encounter.Dsw2GnashCasts >= 2);
            SbUltCond(id + 0x40u, 2.5f, "", () => encounter.Dsw2GeirskogulCastersCount > 0);
            SbUltCond(id + 0x50u, 0.8f, "Jump 2", () => encounter.Dsw2DiveJumps > 3);
            SbUltCastStartMulti(id + 0x58u, bossP3, [26386u, 26387u], 3.8f, true);
            SbUltCond(id + 0x60u, 2.8f, "Towers 2", () => encounter.Dsw2DiveCasts > 3);
            SbUltCond(id + 0x70u, 2.6f, "", () => encounter.Dsw2GeirskogulCastersCount > 0);
            SbUltCond(id + 0x80u, 1.8f, "Stack + Jump 3", () => encounter.Dsw2DiveJumps > 5);
            SbUltCastEnd(id + 0x88u, bossP3, 0.4f, true, hints: ScriptTimelineHint.Raidwide);
            SbUltCond(id + 0x90u, 3.7f, "In/out 3", () => encounter.Dsw2GnashCasts >= 3);
            SbUltCond(id + 0xA0u, 3.1f, "Towers 3 + In/out 4", () => encounter.Dsw2GnashCasts >= 4,
                exit: ExitSbUlt("P3GnashAndLash"));
            SbUltCond(id + 0xB0u, 2f, "", () => encounter.Dsw2GeirskogulCastersCount > 0);
            SbUltCond(id + 0xC0u, 4.5f, "Dive resolve", () => encounter.Dsw2GeirskogulCastersCount == 0,
                exit: ExitSbUlt("P3DiveFromGrace", "P3Geirskogul"));
        }

        void P3Drachenlance(uint id, float delay)
        {
            SbUltCast(id, bossP3, 26379u, delay, 2.9f, true, enter: EnterSbUlt("P3Drachenlance"));
            SbUltCond(id + 2u, 0.7f, "Cleave", () => encounter.Dsw2DrachenlanceCasts > 0, exit: ExitSbUlt("P3Drachenlance"));
        }

        void P3SoulTether(uint id, float delay)
        {
            SbUltCond(id, delay, "", () => encounter.Dsw2CounterTowersCount > 0, enter: EnterSbUlt("P3DarkdragonDiveCounter"));
            SbUltCond(id + 1u, 5f, "Towers", () => encounter.Dsw2CounterTowersCount == 0, exit: ExitSbUlt("P3DarkdragonDiveCounter"));
            SbUltCond(id + 0x10u, 7.1f, "Tethers", () => encounter.Dsw2SoulTetherCasts > 0,
                enter: EnterSbUlt("P3SoulTether", "P3Geirskogul"),
                exit: ExitSbUlt("P3SoulTether", "P3Geirskogul"));
        }

        void P5AncientQuaga(uint id, float delay, Action? exit = null)
            => SbUltCast(id, bossP5, 25542u, delay, 6f, true, "Raidwide", exit: exit, hints: ScriptTimelineHint.Raidwide);

        void P5HeavenlyHeelAscalonMight(uint id, float delay)
        {
            SbUltCast(id, bossP5, 25543u, delay, 4f, true, "Tankbuster", hints: ScriptTimelineHint.Tankbuster);
            SbUltCond(id + 0x1000u, 6.5f, "3x tankbuster cones", () => encounter.Dsw2AscalonMightCasts > 2,
                enter: EnterSbUlt("AscalonMight"),
                exit: ExitSbUlt("AscalonMight"));
        }

        void P5WrathOfHeavens(uint id, float delay)
        {
            SbUltCast(id, bossP5, 27526u, delay, 4f, true);
            SbUltCast(id + 0x10u, bossP5, 27527u, 3.2f, 3f, true);
            SbUltCast(id + 0x20u, bossP5, 27529u, 14.7f, 4f, true);
            SbUltTargetable(id + 0x30u, bossP5, false, 3.1f, "Trio 1");
            SbUltCond(id + 0x100u, 2.7f, "", () => encounter.Dsw2P5SkywardActive, enter: EnterSbUlt("P5WrathOfTheHeavensSkywardLeap"));
            SbUltCond(id + 0x110u, 3.7f, "", () => encounter.Dsw2P5LightningHasTargets,
                enter: EnterSbUlt("P5WrathOfTheHeavensSpiralPierce", "P5TwistingDive", "P5WrathOfTheHeavensChainLightning"));
            SbUltCond(id + 0x120u, 1.5f, "", () => encounter.Dsw2P5EmptyKnowPos,
                enter: EnterSbUlt("P5WrathOfTheHeavensEmptyDimension", "P5WrathOfTheHeavensCauterizeBait"));
            SbUltCond(id + 0x130u, 1f, "Charges + blue marker", () => encounter.Dsw2P5SpiralCasts > 0,
                exit: ExitSbUlt("P5TwistingDive", "P5WrathOfTheHeavensSkywardLeap", "P5WrathOfTheHeavensSpiralPierce"));
            SbUltCond(id + 0x140u, 1.2f, "Twisters", () => encounter.Dsw2P5TwistersSpawned, enter: EnterSbUlt("P5WrathOfTheHeavensTwister"));
            SbUltCast(id + 0x200u, bossP5, 25546u, 1f, 3.3f, true, enter: EnterSbUlt("P5WrathOfTheHeavensAscalonsMercyRevealed"));
            SbUltCond(id + 0x202u, 0.8f, "Proteans", () => encounter.Dsw2P5MercyCasts > 0,
                exit: ExitSbUlt("P5WrathOfTheHeavensAscalonsMercyRevealed", "P5WrathOfTheHeavensTwister"));
            SbUltCond(id + 0x210u, 0.9f, "Green marker bait", () => encounter.Casts.Any(c => c.Rule.Component == "P5Cauterize"),
                enter: CombineSbUlt(
                    () => encounter.ShowDsw2ChainLightningSpreads(5.2d),
                    EnterSbUlt("P5Cauterize", "P5WrathOfTheHeavensAltarFlare", "P5WrathOfTheHeavensLiquidHeaven")),
                exit: ExitSbUlt("P5WrathOfTheHeavensCauterizeBait"));
            SbUltCond(id + 0x220u, 1.2f, "", () => encounter.Casts.Any(c => c.Rule.Component == "P5WrathOfTheHeavensEmptyDimension"));
            SbUltCond(id + 0x230u, 5f, "Trio 1 resolve", () => encounter.Dsw2P5EmptyCasts > 0,
                exit: ExitSbUlt("P5Cauterize", "P5WrathOfTheHeavensEmptyDimension"));
            SbUltTargetable(id + 0x300u, bossP5, true, 1f, "Boss reappears");
            P5AncientQuaga(id + 0x1000u, 0.1f,
                exit: ExitSbUlt("P5WrathOfTheHeavensChainLightning", "P5WrathOfTheHeavensAltarFlare"));
        }

        void P5DeathOfTheHeavens(uint id, float delay)
        {
            SbUltCast(id, bossP5, 27538u, delay, 4f, true);
            SbUltTargetable(id + 0x10u, bossP5, false, 3.1f, "Trio 2");
            SbUltCond(id + 0x100u, 1.6f, "", () => encounter.Dsw2P5HeavyImpactActive, enter: EnterSbUlt("P5DeathOfTheHeavensHeavyImpact"));
            SbUltCond(id + 0x110u, 2.2f, "", () => encounter.Dsw2P5GazeActive,
                enter: EnterSbUlt("P5DeathOfTheHeavensGaze", "P5DeathOfTheHeavensDooms"));
            SbUltCond(id + 0x111u, 0.1f, "", () => encounter.Dsw2P5DoomsAny);
            SbUltCastStart(id + 0x120u, bossP5, 25548u, 4.1f, true);
            SbUltCond(id + 0x130u, 4.1f, "", () => encounter.Dsw2P5HeavyImpactCasts >= 1,
                enter: EnterSbUlt("P5TwistingDive", "P5Cauterize", "P5SpearOfTheFury", "P5DeathOfTheHeavensLightningStorm"));
            SbUltCastEnd(id + 0x140u, bossP5, 1.6f, true);
            SbUltCond(id + 0x150u, 0.3f, "Charges", () => encounter.Dsw2P5TwistingDiveCasts > 0,
                exit: ExitSbUlt("P5TwistingDive", "P5Cauterize", "P5SpearOfTheFury"));
            SbUltCond(id + 0x151u, 0.1f, "Ring 2", () => encounter.Dsw2P5HeavyImpactCasts >= 2);
            SbUltCond(id + 0x152u, 0.1f, "Spreads", () => !encounter.Dsw2P5DeathLightningActive,
                exit: ExitSbUlt("P5DeathOfTheHeavensLightningStorm"));
            SbUltCond(id + 0x160u, 1.1f, "Twisters", () => encounter.Dsw2P5TwistersSpawned, enter: EnterSbUlt("P5WrathOfTheHeavensTwister"));
            SbUltCond(id + 0x170u, 0.6f, "Ring 3", () => encounter.Dsw2P5HeavyImpactCasts >= 3);
            SbUltCond(id + 0x180u, 1.9f, "Ring 4", () => encounter.Dsw2P5HeavyImpactCasts >= 4);
            SbUltCond(id + 0x190u, 1.9f, "", () => encounter.Dsw2P5HeavyImpactCasts >= 5, exit: ExitSbUlt("P5DeathOfTheHeavensHeavyImpact"));
            SbUltCond(id + 0x1A0u, 0.6f, "", () => !encounter.Dsw2P5TwistersSpawned, exit: ExitSbUlt("P5WrathOfTheHeavensTwister"));
            SbUltCastStart(id + 0x200u, bossP5, 25552u, 1.9f, true, enter: EnterSbUlt("P5DeathOfTheHeavensHeavensflame"));
            SbUltCastEnd(id + 0x201u, bossP5, 4f, true, enter: encounter.EnableDsw2P5GazeHints);
            SbUltCond(id + 0x210u, 1.1f, "Knockback", () => encounter.Dsw2P5HfKnockbackDone);
            SbUltCond(id + 0x220u, 0.1f, "Gaze", () => encounter.Dsw2P5GazeCasts > 0, exit: ExitSbUlt("P5DeathOfTheHeavensGaze"));
            SbUltCond(id + 0x230u, 2.5f, "Playstation resolve", () => encounter.Dsw2P5HfCasts > 0,
                exit: ExitSbUlt("P5DeathOfTheHeavensHeavensflame", "P5DeathOfTheHeavensDooms"));
            SbUltCond(id + 0x300u, 2.4f, "Meteors spawn", () => encounter.Dsw2P5MeteorsSpawned,
                enter: EnterSbUlt("P5DeathOfTheHeavensMeteorCircle"));
            SbUltTargetable(id + 0x310u, bossP5, true, 14.8f, "Meteors enrage", exit: ExitSbUlt("P5DeathOfTheHeavensMeteorCircle"));
        }

        void P6AkhAfah(uint id, float delay)
        {
            SbUltCast(id, nidhoggP6, 27971u, delay, 8f, true, enter: EnterSbUlt("P6AkhAfah"));
            SbUltCond(id + 0x10u, 0.2f, "Party stacks + HP check", () => encounter.Dsw2P6AkhAfahDone, exit: ExitSbUlt("P6AkhAfah"));
        }

        void P6Wyrmsbreath(uint id, float delay, string comp, bool activateHpCheck)
        {
            Action? enter = activateHpCheck
                ? EnterSbUlt("P6HPCheck", comp, "P6WyrmsbreathTankbusterShared", "P6WyrmsbreathTankbusterSolo", "P6WyrmsbreathCone", "P6SwirlingBlizzard")
                : EnterSbUlt(comp, "P6WyrmsbreathTankbusterShared", "P6WyrmsbreathTankbusterSolo", "P6WyrmsbreathCone", "P6SwirlingBlizzard");
            SbUltCastMulti(id, nidhoggP6, [27954u, 27955u], delay, 6.3f, true, enter: enter);
            SbUltCond(id + 0x10u, 0.7f, "", () => encounter.Dsw2P6SwirlingCasts > 0, exit: ExitSbUlt("P6SwirlingBlizzard"));
            SbUltCond(id + 0x20u, 0.1f, comp == "P6Wyrmsbreath1" ? "Wyrmsbreath 1" : "Wyrmsbreath 2", () => encounter.Dsw2P6WyrmCasts > 0,
                exit: ExitSbUlt("P6WyrmsbreathTankbusterShared", "P6WyrmsbreathTankbusterSolo", "P6WyrmsbreathCone", comp));
        }

        void P6HallowedWingsPlume1(uint id, float delay)
        {
            SbUltTargetable(id, nidhoggP6, false, delay, "Nidhogg disappears");
            SbUltCastMulti(id + 0x10u, hraesvelgrP6, [27939u, 27940u, 27942u, 27943u], 1.8f, 7.5f, true,
                enter: EnterSbUlt("P6HallowedWings", "P6CauterizeN", "P6HallowedPlume1"));
            SbUltCond(id + 0x20u, 1f, "Safe quarter + near/far tankbusters", () => encounter.Dsw2P6HallowedWingsCasts > 0,
                exit: ExitSbUlt("P6HallowedWings", "P6CauterizeN", "P6HallowedPlume1"),
                hints: ScriptTimelineHint.Tankbuster);
            SbUltCond(id + 0x100u, 8.7f, "Mortal vow pass 1", () => encounter.Dsw2P6VowProgress > 1,
                enter: encounter.ShowDsw2MortalVowNextPass);
        }

        void P6HallowedWingsPlume2(uint id, float delay)
        {
            SbUltCastMulti(id, hraesvelgrP6, [27939u, 27940u, 27942u, 27943u], delay, 7.5f, true,
                enter: EnterSbUlt("P6HallowedWings", "P6HotWingTail", "P6HallowedPlume2"));
            SbUltCond(id + 0x10u, 1f, "Safe line + near/far tankbusters", () => encounter.Dsw2P6HotWingTailCasts > 0,
                exit: ExitSbUlt("P6HallowedWings", "P6HotWingTail", "P6HallowedPlume2"));
            SbUltCond(id + 0x100u, 8.7f, "Mortal vow pass 3", () => encounter.Dsw2P6VowProgress > 3,
                enter: encounter.ShowDsw2MortalVowNextPass);
        }

        void P6WrothFlames(uint id, float delay)
        {
            SbUltCast(id, nidhoggP6, 27973u, delay, 2.5f, true);
            SbUltTargetable(id + 0x10u, hraesvelgrP6, false, 0.5f, "Hraesvelgr disappears");
            SbUltTargetable(id + 0x20u, hraesvelgrP6, true, 1.3f);
            SbUltCastStart(id + 0x30u, nidhoggP6, 27974u, 1f, true,
                enter: EnterSbUlt("P7PhaseChange", "P6WrothFlames"));
            SbUltCastEnd(id + 0x31u, nidhoggP6, 8f, true, "Stack start", enter: EnterSbUlt("P6AkhMorn"));
            SbUltCond(id + 0x32u, 0.1f, "Line", () => encounter.Dsw2P6WrothCasts > 0, enter: EnterSbUlt("P6AkhMornVoidzone"));
            SbUltCond(id + 0x33u, 1.6f, "", () => encounter.Dsw2P6AkhMornCount >= 2);
            SbUltCond(id + 0x34u, 1.5f, "", () => encounter.Dsw2P6AkhMornCount >= 3);
            SbUltCond(id + 0x40u, 0.1f, "Cross 1", () => encounter.Dsw2P6WrothCasts > 1);
            SbUltCond(id + 0x41u, 1.5f, "", () => encounter.Dsw2P6AkhMornCount >= 4, exit: ExitSbUlt("P6AkhMorn"));
            SbUltCond(id + 0x50u, 0.5f, "Cross 2", () => encounter.Dsw2P6WrothCasts > 4,
                enter: EnterSbUlt("P6HotWingTail", "P6SpreadingEntangledFlames"));
            SbUltCastStartMulti(id + 0x60u, nidhoggP6, [27947u, 27949u], 1.1f, false);
            SbUltCond(id + 0x70u, 1.9f, "Cross 3", () => encounter.Dsw2P6WrothCasts > 7, exit: ExitSbUlt("P6WrothFlames"));
            SbUltCastEnd(id + 0x80u, nidhoggP6, 3.6f, false);
            SbUltCond(id + 0x90u, 1f, "Sides/center", () => encounter.Dsw2P6HotWingTailCasts > 0);
            SbUltCond(id + 0xA0u, 0.9f, "Stack/spread", () => !encounter.Dsw2P6FlamesActive,
                exit: ExitSbUlt("P6SpreadingEntangledFlames", "P6HotWingTail"));
            SbUltCond(id + 0x100u, 4f, "Mortal vow pass 2", () => encounter.Dsw2P6VowProgress > 2,
                enter: encounter.ShowDsw2MortalVowNextPass);
        }

        void P6Touchdown(uint id, float delay)
        {
            SbUltTargetable(id, nidhoggP6, false, delay, "Bosses disappear");
            SbUltTargetable(id + 1u, nidhoggP6, true, 1.3f);
            SbUltCast(id + 0x10u, nidhoggP6, 27966u, 1.2f, 5f, true, "Wild charges",
                enter: EnterSbUlt("P6TouchdownCauterize", "P6TouchdownPyretic"),
                exit: ExitSbUlt("P6TouchdownCauterize"));
            SbUltCond(id + 0x20u, 7f, "Proximity", () => encounter.Dsw2P6TouchdownCasts > 1,
                enter: EnterSbUlt("P6Touchdown"),
                exit: ExitSbUlt("P6TouchdownPyretic", "P6Touchdown"));
            SbUltCond(id + 0x100u, 1.3f, "", () => encounter.Dsw2P6EnrageActive,
                enter: CombineSbUlt(EnterSbUlt("P6Enrage"), encounter.ShowDsw2MortalVowNextPass));
            SbUltCond(id + 0x101u, 2.3f, "Mortal vow pass 4", () => encounter.Dsw2P6VowProgress > 4,
                exit: ExitSbUlt("P6MortalVow"));
            SbUltCond(id + 0x102u, 22.7f, "Enrage", () => !encounter.Dsw2P6EnrageActive);
        }

        void P7Trinity(uint id, float delay, Action? extraExit = null)
        {
            SbUltCond(id, delay, "Trinity 1", () => encounter.Dsw2P7TrinityCasts > 0, enter: EnterSbUlt("P7Trinity"));
            SbUltCond(id + 0x10u, 4f, "Trinity 2", () => encounter.Dsw2P7TrinityCasts > 3,
                exit: CombineSbUlt(ExitSbUlt("P7Trinity"), extraExit));
        }

        void P7ExaflareEdge(uint id, float delay)
        {
            SbUltCast(id, bossP7, 28059u, delay, 6f, true, enter: EnterSbUlt("P7ExaflaresEdge", "P7FlamesIceOfAscalon"));
            SbUltCond(id + 0x10u, 0.9f, "Exaflares 1", () => encounter.Dsw2P7ExaflareCasts > 0);
            SbUltCond(id + 0x11u, 0.3f, "In/out", () => encounter.Dsw2P7FlamesIceCasts > 0, exit: ExitSbUlt("P7FlamesIceOfAscalon"));
            SbUltCond(id + 0x20u, 1.6f, "Exaflares 2", () => encounter.Dsw2P7ExaflareCasts > 3);
            SbUltCond(id + 0x30u, 1.9f, "Exaflares 3", () => encounter.Dsw2P7ExaflareCasts > 12);
            P7Trinity(id + 0x100u, 4.5f, ExitSbUlt("P7ExaflaresEdge"));
        }

        void P7AkhMornsEdge(uint id, float delay, int count)
        {
            SbUltCast(id, bossP7, 28051u, delay, 6f, true, enter: EnterSbUlt("P7AkhMornsEdge", "P7FlamesIceOfAscalon"));
            SbUltCond(id + 0x10u, 0.7f, "Towers 1", () => encounter.Dsw2P7AkhMornsCasts >= 1);
            SbUltCond(id + 0x11u, 0.1f, "In/out", () => encounter.Dsw2P7FlamesIceCasts > 0, exit: ExitSbUlt("P7FlamesIceOfAscalon"));
            SbUltCond(id + 0x20u, 2.1f, "", () => encounter.Dsw2P7AkhMornsCasts >= 2);
            SbUltCond(id + 0x30u, 1.1f * (count - 2) - 0.1f, $"Towers {count}", () => encounter.Dsw2P7AkhMornsCasts >= count,
                exit: ExitSbUlt("P7AkhMornsEdge"));
            P7Trinity(id + 0x100u, 6.4f);
        }

        void P7GigaflaresEdge(uint id, float delay)
        {
            SbUltCast(id, bossP7, 28057u, delay, 8f, true, enter: EnterSbUlt("P7GigaflaresEdge", "P7FlamesIceOfAscalon"));
            SbUltCond(id + 0x10u, 1f, "Gigaflare 1", () => encounter.Dsw2P7GigaflareCasts >= 1);
            SbUltCond(id + 0x11u, 0.2f, "In/out", () => encounter.Dsw2P7FlamesIceCasts > 0, exit: ExitSbUlt("P7FlamesIceOfAscalon"));
            SbUltCond(id + 0x20u, 3.8f, "Gigaflare 2", () => encounter.Dsw2P7GigaflareCasts >= 2);
            SbUltCond(id + 0x30u, 4f, "Gigaflare 3", () => encounter.Dsw2P7GigaflareCasts >= 3, exit: ExitSbUlt("P7GigaflaresEdge"));
            P7Trinity(id + 0x100u, 10.2f);
        }

        void P7MornAfahsEdge(uint id, float delay)
        {
            SbUltCast(id, bossP7, 28206u, delay, 10f, true, enter: EnterSbUlt("P7MornAfahsEdge"));
            SbUltCond(id + 0x10u, 0.7f, "Enrage 1", () => encounter.Dsw2P7MornAfahCasts > 0);
            SbUltCond(id + 0x20u, 3.2f, "Enrage 2", () => encounter.Dsw2P7MornAfahCasts > 3);
            SbUltCond(id + 0x30u, 3.2f, "Enrage 3", () => encounter.Dsw2P7MornAfahCasts > 6);
        }

        switch (encounter.StormbloodUltimatePhase)
        {
            case 0:
                P2AscalonsMercyConcealedMight(0u, 8.4f);
                P2StrengthOfTheWard(0x10000u, 7.1f);
                P2AncientQuaga(0x20000u, 0.1f);
                P2HeavenlyHeelAscalonMight(0x30000u, 6.2f);
                P2SanctityOfTheWard(0x40000u, 7.1f);
                P2UltimateEnd(0x50000u, 13.5f);
                P2BroadSwing(0x60000u, 6f);
                P2BroadSwing(0x70000u, 2.8f);
                SbUltCast(0x80000u, bossP2, 25539u, 2.4f, 6f, true, "Enrage");
                break;
            case 1:
                Add(0u, 0f, "", () => true, overdue: false, hints: ScriptTimelineHint.DowntimeStart);
                SbUltTargetable(1u, bossP3, true, 9.2f, "Raidwide + Reappear");
                P3Dives(0x10000u, 13.2f);
                P3Drachenlance(0x20000u, 2.1f);
                P3SoulTether(0x30000u, 1.5f);
                P3Drachenlance(0x40000u, 21.1f);
                SbUltCast(0x50000u, bossP3, 29750u, 1.5f, 11f, true, "Enrage");
                break;
            case 2:
                Add(0u, 0f, "", () => true, overdue: false, hints: ScriptTimelineHint.DowntimeStart);
                SbUltTargetable(1u, leftEye, true, 17.3f, "Buffs + eyes appear");
                SbUltCond(0x10u, 7.3f, "Raidwide", () => encounter.Dsw2ResentmentCasts > 0,
                    enter: EnterSbUlt("P4Resentment"), exit: ExitSbUlt("P4Resentment"), hints: ScriptTimelineHint.Raidwide);
                SbUltCast(0x10000u, leftEye, 26814u, 5.4f, 3f, true);
                SbUltCond(0x10002u, 0.8f, "Colors", () => encounter.Dsw2HateboundColorsAssigned, enter: EnterSbUlt("P4Hatebound"));
                SbUltCond(0x10010u, 6.1f, "Pop yellow orbs", () => encounter.Dsw2HateYellowReady);
                SbUltCond(id: 0x10020u, expected: 6f, name: "Pop blue orbs", ready: () => encounter.Dsw2HateBlueReady);
                SbUltCast(0x11000u, leftEye, 26819u, 10.3f, 3f, true, enter: EnterSbUlt("P4MirageDive"));
                SbUltCond(0x11010u, 0.8f, "Dive 1", () => encounter.Dsw2MirageCasts >= 2);
                SbUltCond(0x11020u, 5.1f, "Dive 2", () => encounter.Dsw2MirageCasts >= 4);
                SbUltCond(0x11030u, 5.1f, "Dive 3", () => encounter.Dsw2MirageCasts >= 6);
                SbUltCond(0x11040u, 5.1f, "Dive 4", () => encounter.Dsw2MirageCasts >= 8, exit: ExitSbUlt("P4MirageDive", "P4Hatebound"));
                Add(0x20000u, 3.8f, "", () => leftEye()?.Actor.Cast?.ActionId == 26813u || rightEye()?.Actor.Cast?.ActionId == 26813u, overdue: false);
                Add(0x20001u, 6f, "Raidwide", () => leftEye()?.Actor.Cast == null && rightEye()?.Actor.Cast == null, overdue: false, hints: ScriptTimelineHint.Raidwide);
                Add(0x21000u, 7.2f, "Enrage", () => !(leftEye()?.Actor.Targetable ?? false) && !(rightEye()?.Actor.Targetable ?? false), overdue: false);
                break;
            case 3:
                Add(0u, 0f, "", () => true, overdue: false, hints: ScriptTimelineHint.DowntimeStart);
                SbUltTargetable(1u, serCharibert, true, 19.9f, "Boss appears");
                SbUltCastStart(2u, serCharibert, 25316u, 0.1f, true,
                    enter: EnterSbUlt("P4IntermissionBrightwing", "P4IntermissionSkyblindBait", "P4IntermissionSkyblind"));
                SbUltCond(3u, 6.6f, "Tank LB3", () => encounter.Dsw2HaurchefantAppear,
                    enter: EnterSbUlt("P4Haurchefant"), exit: ExitSbUlt("P4Haurchefant"));
                SbUltCond(0x10u, 8.7f, "Cone 1", () => encounter.Dsw2P4BrightwingCasts > 0);
                SbUltCond(0x20u, 5f, "Cone 2", () => encounter.Dsw2P4BrightwingCasts > 2);
                SbUltCond(0x30u, 5f, "Cone 3", () => encounter.Dsw2P4BrightwingCasts > 4);
                SbUltCond(0x40u, 5f, "Cone 4", () => encounter.Dsw2P4BrightwingCasts > 6, exit: ExitSbUlt("P4IntermissionBrightwing"));
                SbUltCastEnd(0x50u, serCharibert, 5f, true, "Raidwide");
                SbUltTargetable(0x60u, spear, true, 2f, "Spear appears");
                SbUltCast(0x10000u, spear, 26971u, 2.7f, 11f, true, "Enrage");
                break;
            case 4:
                Add(0u, 0f, "", () => true, overdue: false, hints: ScriptTimelineHint.DowntimeStart);
                SbUltTargetable(1u, bossP5, true, 15.2f, "Boss appears");
                P5WrathOfHeavens(0x10000u, 0.1f);
                P5HeavenlyHeelAscalonMight(0x20000u, 6.4f);
                P5DeathOfTheHeavens(0x30000u, 7.1f);
                P5AncientQuaga(0x40000u, 2.1f);
                P5HeavenlyHeelAscalonMight(0x50000u, 6.2f);
                SbUltCast(0x60000u, bossP5, 27528u, 4.8f, 6f, true, "Enrage");
                break;
            case 5:
                Add(0u, 0f, "", () => true, overdue: false, hints: ScriptTimelineHint.DowntimeStart);
                SbUltTargetable(1u, bossP5, false, 6.6f, "Boss disappears");
                SbUltTargetable(2u, nidhoggP6, true, 10.4f, "Dragons appear");
                P6Wyrmsbreath(0x10000u, 11.4f, "P6Wyrmsbreath1", true);
                SbUltCond(0x20000u, 7.2f, "Mortal vow apply", () => encounter.Dsw2P6VowProgress > 0, enter: EnterSbUlt("P6MortalVow"));
                P6AkhAfah(0x30000u, 3.1f);
                P6HallowedWingsPlume1(0x40000u, 3.8f);
                P6WrothFlames(0x50000u, 3f);
                P6AkhAfah(0x60000u, 4.2f);
                P6HallowedWingsPlume2(0x70000u, 4.5f);
                P6Wyrmsbreath(0x80000u, 3.9f, "P6Wyrmsbreath2", false);
                P6Touchdown(0x90000u, 5f);
                break;
            case 6:
                Add(0u, 0f, "", () => true, overdue: false, hints: ScriptTimelineHint.DowntimeStart);
                SbUltCond(0x10u, 10.3f, "Raidwide", () => encounter.Dsw2ResentmentCasts > 0,
                    enter: EnterSbUlt("P4Resentment"), exit: ExitSbUlt("P4Resentment"), hints: ScriptTimelineHint.Raidwide);
                SbUltCond(0x20u, 17f, "Raidwide", () => encounter.Dsw2P7ShockwaveCasts > 0,
                    enter: EnterSbUlt("P7Shockwave"), exit: ExitSbUlt("P7Shockwave"), hints: ScriptTimelineHint.Raidwide);
                SbUltCond(0x30u, 15.7f, "Raidwide", () => encounter.Dsw2P7AltEndCasts > 0,
                    enter: EnterSbUlt("P7AlternativeEnd"), exit: ExitSbUlt("P7AlternativeEnd"), hints: ScriptTimelineHint.Raidwide);
                SbUltTargetable(0x40u, bossP7, true, 9.1f, "Boss appears");
                P7ExaflareEdge(0x10000u, 4.2f);
                P7AkhMornsEdge(0x20000u, 2f, 5);
                P7GigaflaresEdge(0x30000u, 1.9f);
                P7ExaflareEdge(0x40000u, 2f);
                P7AkhMornsEdge(0x50000u, 2f, 6);
                P7GigaflaresEdge(0x60000u, 1.9f);
                P7ExaflareEdge(0x70000u, 2f);
                P7AkhMornsEdge(0x80000u, 2f, 7);
                P7MornAfahsEdge(0x90000u, 1.9f);
                break;
        }
    }
}
