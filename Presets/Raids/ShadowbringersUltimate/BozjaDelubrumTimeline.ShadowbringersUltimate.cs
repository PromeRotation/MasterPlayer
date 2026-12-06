namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void BuildTEA()
    {
        switch (encounter.StormbloodUltimatePhase)
        {
            case 0:
                BuildTEAPhase1(0u);
                break;
            case 1:
                BuildTEAPhase2(0u);
                break;
            case 2:
                BuildTEAPhase3(0u);
                break;
            case 3:
                BuildTEAPhase4(0u);
                break;
        }
    }

    private void BuildTEAPhase1(uint id)
    {
        // P1FluidSwing
        SbUltCond(id, 10.2f, "Cleave", () => encounter.TeaP1FluidSwingCasts > 0,
            enter: EnterSbUlt("P1FluidSwing"), exit: ExitSbUlt("P1FluidSwing"));

        // P1Cascade
        SbUltCast(id + 0x10000u, () => encounter.TeaBossP1(), 18470u, 4.1f, 4f, true, "Raidwide",
            enter: EnterSbUlt("P1Cascade", "P1Embolus"));

        // P1HandsProteansDollsCleaves
        id += 0x20000u;
        SbUltCond(id, 11.1f, "Hand of parting/prayer bait", () => (encounter.TeaLiquidHand()?.Actor.ModelState ?? 0) != 0);
        SbUltCond(id + 1u, 3.1f, "", () => encounter.TeaP1TornadoVisCasters > 0,
            enter: EnterSbUlt("P1HandOfPartingPrayer", "P1ProteanWaveTornadoVisBait", "P1ProteanWaveTornadoVisCast"),
            exit: ExitSbUlt("P1ProteanWaveTornadoVisBait"));
        SbUltCond(id + 2u, 1f, "", () => encounter.TeaJagdDollsActive,
            enter: EnterSbUlt("P1JagdDolls"));
        SbUltCond(id + 3u, 1f, "Resolve", () => encounter.TeaHandPartingPrayerResolved,
            exit: ExitSbUlt("P1HandOfPartingPrayer"));
        SbUltCond(id + 0x10u, 1f, "", () => encounter.TeaP1TornadoVisCasters == 0,
            enter: EnterSbUlt("P1FluidStrike", "P1FluidSwing"),
            exit: ExitSbUlt("P1ProteanWaveTornadoVisCast"));
        SbUltCond(id + 0x20u, 1.1f, "Cleaves", () => encounter.TeaP1FluidSwingCasts > 0,
            enter: EnterSbUlt("P1ProteanWaveTornadoInvis"),
            exit: ExitSbUlt("P1FluidStrike", "P1FluidSwing"));
        SbUltCond(id + 0x30u, 1f, "", () => encounter.TeaP1TornadoInvisCasts > 0,
            exit: ExitSbUlt("P1ProteanWaveTornadoInvis"));
        SbUltCond(id + 0x100u, 1f, "Exhaust 1", () => encounter.TeaJagdDollExhausts > 0);
        SbUltCond(id + 0x200u, 3.1f, "HP check 1", () => encounter.TeaHandOfPainCasts >= 1);
        SbUltCond(id + 0x300u, 7.5f, "Exhaust 2", () => encounter.TeaJagdDollExhausts > 1);
        SbUltCond(id + 0x400u, 6.4f, "Cleaves", () => encounter.TeaP1FluidSwingCasts > 0,
            enter: EnterSbUlt("P1FluidStrike", "P1FluidSwing"),
            exit: ExitSbUlt("P1FluidStrike", "P1FluidSwing"));

        // P1ProteansBoss
        id += 0x10000u; // 0x30000u
        SbUltCast(id + 1u, () => encounter.TeaBossP1(), 18466u, 10.2f, 3f, true, "Protean baited",
            enter: EnterSbUlt("P1ProteanWaveLiquid"),
            exit: ExitSbUlt("P1ProteanWaveLiquid"));
        SbUltCond(id + 0x10u, 0.2f, "HP check 2", () => encounter.TeaHandOfPainCasts >= 2,
            enter: EnterSbUlt("P1ProteanWaveLiquidInvisFixed", "P1ProteanWaveLiquidInvisBaited", "P1Sluice"));
        SbUltCond(id + 0x20u, 1.9f, "Protean 1", () => encounter.TeaLiquidInvisFixedCasts > 0);
        SbUltCond(id + 0x30u, 3.0f, "Protean 2", () => encounter.TeaLiquidInvisFixedCasts > 1,
            exit: ExitSbUlt("P1ProteanWaveLiquidInvisFixed", "P1ProteanWaveLiquidInvisBaited", "P1Sluice"));

        // P1SplashDrainageCascade
        id += 0x10000u; // 0x40000u
        SbUltCond(id, 6.1f, "Splash start", () => encounter.TeaSplashCasts > 0,
            enter: EnterSbUlt("P1Splash", "P1Drainage"));
        SbUltCond(id + 1u, 1.1f, "", () => encounter.TeaSplashCasts > 1);
        SbUltCond(id + 2u, 1.1f, "", () => encounter.TeaSplashCasts > 2);
        SbUltCond(id + 3u, 1.1f, "", () => encounter.TeaSplashCasts > 3);
        SbUltCond(id + 4u, 1.1f, "", () => encounter.TeaSplashCasts > 4);
        SbUltCond(id + 5u, 1.1f, "", () => encounter.TeaSplashCasts > 5,
            exit: ExitSbUlt("P1Splash", "P1Drainage"));
        SbUltCastStart(id + 0x100u, () => encounter.TeaBossP1(), 18470u, 1.1f, true);
        SbUltCond(id + 0x101u, 1.3f, "HP check 3", () => encounter.TeaHandOfPainCasts >= 3);
        SbUltCastEnd(id + 0x102u, () => encounter.TeaBossP1(), 2.7f, true, "Raidwide");

        // P1Throttle
        id += 0x10000u; // 0x50000u
        SbUltCond(id, 4.6f, "Debuffs", () => encounter.TeaThrottleApplied,
            enter: EnterSbUlt("P1Throttle"),
            exit: ExitSbUlt("P1Throttle"));

        // P1ProteansBoth
        id += 0x10000u; // 0x60000u
        SbUltCast(id, () => encounter.TeaBossP1(), 18466u, 7.7f, 3f, true, "Protean baited",
            enter: EnterSbUlt("P1ProteanWaveLiquid"),
            exit: ExitSbUlt("P1ProteanWaveLiquid"));
        SbUltCond(id + 0x10u, 2f, "HP check 4", () => encounter.TeaHandOfPainCasts >= 4,
            enter: EnterSbUlt("P1ProteanWaveLiquidInvisFixed", "P1ProteanWaveLiquidInvisBaited", "P1Sluice",
                "P1ProteanWaveTornadoVisBait", "P1ProteanWaveTornadoVisCast"));
        SbUltCond(id + 0x11u, 0.1f, "Protean 1", () => encounter.TeaLiquidInvisFixedCasts > 0);
        SbUltCond(id + 0x12u, 0.9f, "", () => encounter.TeaP1TornadoVisCasters > 0,
            exit: ExitSbUlt("P1ProteanWaveTornadoVisBait"));
        SbUltCond(id + 0x20u, 2.1f, "Protean 2", () => encounter.TeaLiquidInvisFixedCasts > 1,
            exit: ExitSbUlt("P1ProteanWaveLiquidInvisFixed", "P1ProteanWaveLiquidInvisBaited", "P1Sluice"));
        SbUltCond(id + 0x21u, 0.8f, "", () => encounter.TeaP1TornadoVisCasters == 0,
            exit: ExitSbUlt("P1ProteanWaveTornadoVisCast"));
        SbUltCond(id + 0x30u, 2.1f, "", () => encounter.TeaP1TornadoInvisCasts > 0,
            enter: EnterSbUlt("P1ProteanWaveTornadoInvis"),
            exit: ExitSbUlt("P1ProteanWaveTornadoInvis"));
        SbUltCond(id + 0x40u, 3.9f, "Hand of parting/prayer bait", () => (encounter.TeaLiquidHand()?.Actor.ModelState ?? 0) != 0);
        SbUltCond(id + 0x41u, 5.1f, "Resolve", () => encounter.TeaHandPartingPrayerResolved,
            enter: EnterSbUlt("P1HandOfPartingPrayer"),
            exit: ExitSbUlt("P1HandOfPartingPrayer"));

        // P1PainSplashCleaves
        id += 0x10000u; // 0x70000u
        SbUltCond(id + 1u, 5.1f, "HP check 5", () => encounter.TeaHandOfPainCasts >= 5,
            exit: ExitSbUlt("P1HandOfPain"));
        SbUltCond(id + 0x10u, 0.3f, "Splash start", () => encounter.TeaSplashCasts > 0,
            enter: EnterSbUlt("P1Splash", "P1FluidSwing"));
        SbUltCond(id + 0x11u, 1.1f, "", () => encounter.TeaSplashCasts > 1);
        SbUltCond(id + 0x12u, 1.1f, "", () => encounter.TeaSplashCasts > 2);
        SbUltCond(id + 0x13u, 1.1f, "", () => encounter.TeaSplashCasts > 3,
            exit: ExitSbUlt("P1Splash"));
        SbUltCond(id + 0x20u, 1.2f, "Cleave", () => encounter.TeaP1FluidSwingCasts > 0,
            exit: ExitSbUlt("P1FluidSwing"));

        id += 0x10000u; // 0x80000u
        SbUltCast(id, () => encounter.TeaBossP1(), 18867u, 3.1f, 4f, true, "Enrage");
    }

    private void BuildTEAPhase2(uint id)
    {
        // P2Intermission
        Add(id, 0f, "", () => true, overdue: false);
        SbUltCond(id + 0x10u, 5.2f, "First aoe", () => encounter.TeaHawkIntermissionCasts > 0,
            enter: EnterSbUlt("P2IntermissionLimitCut", "P2IntermissionHawkBlaster"));
        SbUltCond(id + 0x20u, 7.4f, "Hit 1", () => encounter.TeaP2LimitCutCasts >= 1);
        SbUltCond(id + 0x30u, 4.6f, "Hit 3", () => encounter.TeaP2LimitCutCasts >= 3);
        SbUltCond(id + 0x40u, 4.6f, "Hit 5", () => encounter.TeaP2LimitCutCasts >= 5);
        SbUltCond(id + 0x50u, 4.6f, "Hit 7", () => encounter.TeaP2LimitCutCasts >= 7);
        SbUltCond(id + 0x100u, 4.6f, "", () => encounter.TeaJKickCasts > 0,
            enter: EnterSbUlt("P2JKick"),
            exit: ExitSbUlt("P2IntermissionHawkBlaster", "P2IntermissionLimitCut", "P2JKick"));
        SbUltTargetable(id + 0x101u, () => encounter.TeaBruteJustice(), true, 3f, "Intermission end");

        // P2WhirlwindDebuffs
        id += 0x10000u;
        SbUltCastStart(id, () => encounter.TeaCruiseChaser(), 18882u, 5.2f, false);
        SbUltCastStart(id + 1u, () => encounter.TeaBruteJustice(), 18494u, 3f, false);
        SbUltCastEnd(id + 2u, () => encounter.TeaCruiseChaser(), 1f, false, "Raidwide");
        SbUltCastEnd(id + 3u, () => encounter.TeaBruteJustice(), 3f, false, "Nisi",
            enter: EnterSbUlt("P2Nisi"));
        SbUltCast(id + 0x10u, () => encounter.TeaBruteJustice(), 18495u, 3.2f, 3f, false, "Debuffs",
            enter: EnterSbUlt("P2CompressedWaterLightning"));

        // P2ChakramOpticalSightPhoton
        id += 0x10000u; // 0x20000u
        SbUltCastStart(id, () => encounter.TeaCruiseChaser(), 18479u, 6f, false,
            enter: EnterSbUlt("P2EyeOfTheChakram"));
        SbUltCastEnd(id + 1u, () => encounter.TeaCruiseChaser(), 2f, false, "");
        SbUltCond(id + 2u, 0.9f, "Chakrams", () => encounter.TeaChakramCasts > 0,
            enter: EnterSbUlt("P2HawkBlasterOpticalSight"),
            exit: ExitSbUlt("P2EyeOfTheChakram"));
        SbUltCastStart(id + 0x10u, () => encounter.TeaCruiseChaser(), 18486u, 3.3f, false);
        SbUltCond(id + 0x11u, 1.1f, "Puddles", () => encounter.TeaHawkP2Casts > 0,
            exit: ExitSbUlt("P2HawkBlasterOpticalSight"));
        SbUltCastEnd(id + 0x12u, () => encounter.TeaCruiseChaser(), 1.9f, false, "",
            enter: () => encounter.TeaNisiShowPassHint = 1,
            exit: () => encounter.TeaWaterLightningImminent = true);
        SbUltCond(id + 0x13u, 0.3f, "Photon", () => encounter.TeaPhotonCasts > 0,
            enter: EnterSbUlt("P2Photon"),
            exit: ExitSbUlt("P2Photon"));

        // P2SpinCrusherCompressedWaterLightning
        id += 0x10000u; // 0x30000u
        SbUltCast(id, () => encounter.TeaCruiseChaser(), 19058u, 6.9f, 3f, false, "Baited cleave",
            enter: EnterSbUlt("P2SpinCrusher"),
            exit: ExitSbUlt("P2SpinCrusher"));
        SbUltCond(id + 0x10u, 4.6f, "Water/lightning 1", () => !encounter.TeaWaterLightningImminent,
            enter: EnterSbUlt("P2Drainage"));

        // P2MissileCommand
        id += 0x10000u; // 0x40000u
        SbUltCast(id, () => encounter.TeaBruteJustice(), 18509u, 4.3f, 3f, false, "");
        SbUltCond(id + 0x10u, 1.2f, "Bait missiles", () => encounter.TeaEarthMissileBaitedHaveCasters,
            enter: EnterSbUlt("P2EarthMissileBaited"));
        SbUltCond(id + 0x20u, 1.9f, "", () => encounter.TeaEnumerationActive,
            enter: EnterSbUlt("P2Enumeration"));
        SbUltCond(id + 0x30u, 0.1f, "", () => encounter.TeaHiddenMineCasters > 0,
            enter: EnterSbUlt("P2HiddenMinefield"));
        SbUltCond(id + 0x40u, 1.0f, "", () => !encounter.TeaEarthMissileBaitedHaveCasters);
        SbUltCond(id + 0x50u, 2.0f, "", () => encounter.TeaHiddenMineCasters == 0);
        SbUltCond(id + 0x60u, 2.1f, "Enumerations + Ice", () => !encounter.TeaEnumerationActive,
            enter: EnterSbUlt("P2EarthMissileIce"),
            exit: ExitSbUlt("P2Enumeration"));
        SbUltCond(id + 0x70u, 0.8f, "", () => encounter.TeaEarthMissileIceHasSources);
        SbUltCond(id + 0x80u, 9.8f, "Voidzones disappear", () => !encounter.TeaEarthMissileIceHasSources,
            enter: () =>
            {
                encounter.TeaNisiShowPassHint = 2;
                encounter.TeaWaterLightningImminent = true;
            },
            exit: ExitSbUlt("P2Drainage", "P2EarthMissileBaited", "P2HiddenMinefield", "P2EarthMissileIce"));

        // P2VerdictGavel
        id += 0x10000u; // 0x50000u
        SbUltCastStart(id, () => encounter.TeaBruteJustice(), 18491u, 1.4f, false);
        SbUltCond(id + 0x10u, 2.2f, "Water/lightning 2", () => !encounter.TeaWaterLightningImminent,
            enter: EnterSbUlt("P2Drainage"));
        SbUltCastEnd(id + 0x20u, () => encounter.TeaBruteJustice(), 1.8f, false, "");
        SbUltCast(id + 0x100u, () => encounter.TeaCruiseChaser(), 18483u, 3.2f, 2f, false, "CC invuln",
            enter: EnterSbUlt("P2Flarethrower", "P2CCInvincible"));
        SbUltCastEnd(id + 0x102u, () => encounter.TeaBruteJustice(), 1.9f, false, "",
            enter: EnterSbUlt("P2PlasmaShield"));
        SbUltCond(id + 0x103u, 0.3f, "Baited flamethrower", () => encounter.TeaP2FlarethrowerCasts > 0,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("P2Flarethrower");
                encounter.TeaNisiShowPassHint = 3;
                encounter.TeaWaterLightningImminent = true;
            });
        SbUltCast(id + 0x110u, () => encounter.TeaCruiseChaser(), 18882u, 8.0f, 4f, false, "Raidwide",
            exit: ExitSbUlt("P2PlasmaShield"));
        SbUltCond(id + 0x200u, 8.7f, "Water/lightning 3", () => !encounter.TeaWaterLightningImminent,
            exit: () =>
            {
                encounter.DeactivateStormbloodUltimateRule("P2CompressedWaterLightning");
                encounter.DeactivateStormbloodUltimateRule("P2CCInvincible");
                encounter.TeaNisiShowPassHint = 4;
            });
        SbUltCastStart(id + 0x300u, () => encounter.TeaCruiseChaser(), 18482u, 12.5f, false);
        SbUltCastStart(id + 0x301u, () => encounter.TeaBruteJustice(), 18492u, 3f, false,
            enter: EnterSbUlt("P2PropellerWind"));
        SbUltCastEnd(id + 0x302u, () => encounter.TeaCruiseChaser(), 3f, false, "LOS",
            exit: ExitSbUlt("P2PropellerWind"));
        SbUltCastEnd(id + 0x303u, () => encounter.TeaBruteJustice(), 2f, false, "Gavel");
        SbUltCond(id + 0x304u, 2f, "Nisi resolve", () => encounter.TeaNisiNumActive == 0,
            exit: ExitSbUlt("P2Nisi", "P2Drainage"));

        // P2PhotonDoubleRocketPunch
        id += 0x10000u; // 0x60000u
        SbUltCast(id, () => encounter.TeaCruiseChaser(), 18486u, 5.5f, 3f, false, "");
        SbUltCond(id + 2u, 0.3f, "Photon", () => encounter.TeaPhotonCasts > 0,
            enter: EnterSbUlt("P2Photon"),
            exit: ExitSbUlt("P2Photon"));
        SbUltCast(id + 0x100u, () => encounter.TeaBruteJustice(), 18503u, 3.4f, 4f, false, "Shared tankbuster",
            enter: EnterSbUlt("P2DoubleRocketPunch"),
            exit: ExitSbUlt("P2DoubleRocketPunch"));

        // P2SuperJumpApocalypticRay
        id += 0x10000u; // 0x70000u
        SbUltCast(id, () => encounter.TeaBruteJustice(), 18505u, 3.2f, 3.9f, false, "",
            enter: EnterSbUlt("P2SuperJump"));
        SbUltCond(id + 2u, 0.4f, "Jump", () => encounter.TeaSuperJumpCasts > 0,
            exit: ExitSbUlt("P2SuperJump"));
        SbUltCond(id + 0x10u, 2.3f, "", () => encounter.TeaP2ApocalypticSource != null,
            enter: EnterSbUlt("P2ApocalypticRay"));
        SbUltCond(id + 0x15u, 4.9f, "AOE end", () => encounter.TeaP2ApocalypticCasts >= 5,
            exit: ExitSbUlt("P2ApocalypticRay"));

        // P2Whirlwind x2 + Enrage
        SbUltCast(id + 0x10000u, () => encounter.TeaCruiseChaser(), 18882u, 1.5f, 4f, false, "Raidwide");
        SbUltCast(id + 0x20000u, () => encounter.TeaCruiseChaser(), 18882u, 4.2f, 4f, false, "Raidwide");
        Add(id + 0x30000u, 10f, "Enrage", () => false, overdue: false);
    }

    private void BuildTEAPhase3(uint id)
    {
        // P3TemporalStasis
        SbUltTargetable(id, () => encounter.TeaAlexPrime(), false, 0f);
        SbUltCast(id + 0x10u, () => encounter.TeaAlexPrime(), 18522u, 7.5f, 8f, true, "",
            enter: EnterSbUlt("P3TemporalStasis"));
        SbUltCond(id + 0x20u, 1.2f, "Temporal stasis", () => encounter.TeaTemporalFrozen);
        SbUltCond(id + 0x30u, 6.4f, "", () => encounter.TeaP3StasisCasts >= 2,
            exit: ExitSbUlt("P3TemporalStasis"));
        SbUltTargetable(id + 0x40u, () => encounter.TeaAlexPrime(), true, 3.7f, "Boss appears");

        // P3ChasteningHeat(false)
        BuildTEAP3ChasteningHeat(id + 0x10000u, 5.1f, false);

        // P3InceptionFormation
        var iid = id + 0x20000u;
        SbUltCast(iid, () => encounter.TeaAlexPrime(), 18543u, 5.3f, 4f, true, "");
        SbUltTargetable(iid + 0x10u, () => encounter.TeaAlexPrime(), false, 3.1f, "Inception formation");
        SbUltCond(iid + 0x20u, 4.2f, "", () => encounter.TeaAllSpheresSpawned,
            enter: EnterSbUlt("P3Inception1", "P3Tetrashatter", "P3Inception2"));
        SbUltCast(iid + 0x30u, () => encounter.TeaAlexPrime(), 18523u, 4.2f, 3f, true, "");
        SbUltCond(iid + 0x40u, 5.8f, "Crystals", () => encounter.TeaCrystalsDone);
        SbUltTargetable(iid + 0x50u, () => encounter.TeaTrueHeart(), true, 0.7f, "",
            enter: EnterSbUlt("P3TrueHeart"));
        SbUltCond(iid + 0x100u, 10.6f, "Bait 1", () => encounter.TeaInception2Casts >= 1,
            exit: ExitSbUlt("P3Inception1"));
        SbUltCond(iid + 0x101u, 2.2f, "Bait 2", () => encounter.TeaInception2Casts >= 2);
        SbUltCond(iid + 0x102u, 2.2f, "Bait 3", () => encounter.TeaInception2Casts >= 3,
            exit: ExitSbUlt("P3Tetrashatter", "P3Inception2"));
        SbUltCast(iid + 0x200u, () => encounter.TeaAlexPrime(), 18526u, 2.2f, 5f, true, "",
            enter: EnterSbUlt("P3Inception3Sacrament", "P3Inception3EarlyHints", "P3Inception4Hints"));
        SbUltCond(iid + 0x208u, 4.0f, "Heart disappears", () => encounter.TeaTrueHeart()?.Actor.Dead ?? true,
            exit: ExitSbUlt("P3TrueHeart"));
        SbUltCond(iid + 0x210u, 4.3f, "Shared sentence", () => encounter.TeaInception3SacramentCasts > 0,
            enter: EnterSbUlt("P3Inception3Debuffs"),
            exit: ExitSbUlt("P3Inception3Debuffs", "P3Inception3Sacrament", "P3Inception3EarlyHints"));
        SbUltCastStart(iid + 0x300u, () => encounter.TeaBruteJustice(), 18505u, 5.1f, false,
            enter: EnterSbUlt("P2SuperJump", "P3Inception4Cleaves"));
        SbUltCond(iid + 0x301u, 0.9f, "", () => encounter.TeaInception4CleavesCasts >= 1,
            exit: ExitSbUlt("P3Inception4Hints"));
        SbUltCond(iid + 0x302u, 1.1f, "", () => encounter.TeaInception4CleavesCasts >= 2);
        SbUltCond(iid + 0x303u, 1.1f, "", () => encounter.TeaInception4CleavesCasts >= 3,
            exit: ExitSbUlt("P3Inception4Cleaves"));
        SbUltCastEnd(iid + 0x304u, () => encounter.TeaBruteJustice(), 0.8f, false, "");
        SbUltCond(iid + 0x305u, 0.3f, "Jump", () => encounter.TeaSuperJumpCasts > 0,
            exit: ExitSbUlt("P2SuperJump"));
        SbUltTargetable(iid + 0x400u, () => encounter.TeaAlexPrime(), true, 2.1f, "Inception resolve");

        // P3ChasteningHeat(true)
        BuildTEAP3ChasteningHeat(id + 0x30000u, 5.1f, true);

        // P3WormholeFormation
        var wid = id + 0x40000u;
        SbUltCast(wid, () => encounter.TeaAlexPrime(), 18542u, 5.2f, 4f, false, "");
        SbUltTargetable(wid + 0x10u, () => encounter.TeaAlexPrime(), false, 3.1f, "Wormhole formation");
        SbUltCast(wid + 0x100u, () => encounter.TeaAlexPrime(), 18534u, 8.4f, 3f, true, "",
            enter: EnterSbUlt("P3WormholeLimitCut", "P3WormholeRepentance", "P2EyeOfTheChakram"));
        SbUltCastStart(wid + 0x110u, () => encounter.TeaBruteJustice(), 18505u, 3.2f, false);
        SbUltCond(wid + 0x120u, 2.7f, "Chakrams", () => encounter.TeaChakramCasts > 0,
            enter: EnterSbUlt("P2SuperJump"),
            exit: ExitSbUlt("P2EyeOfTheChakram"));
        SbUltCastEnd(wid + 0x130u, () => encounter.TeaBruteJustice(), 1.1f, false, "");
        SbUltCond(wid + 0x140u, 0.3f, "Jump", () => encounter.TeaSuperJumpCasts > 0,
            exit: ExitSbUlt("P2SuperJump"));
        SbUltCastStart(wid + 0x200u, () => encounter.TeaAlexPrime(), 18519u, 0.8f, true,
            enter: EnterSbUlt("P3ApocalypticRay"));
        SbUltCond(wid + 0x210u, 1.6f, "", () => encounter.TeaP3ApocalypticSource != null,
            enter: EnterSbUlt("P3WormholeSacrament"));
        SbUltCond(wid + 0x220u, 2.1f, "Wormhole 1", () => encounter.TeaWormholeNumSoaks >= 1);
        SbUltCastEnd(wid + 0x230u, () => encounter.TeaAlexPrime(), 2.3f, true, "",
            exit: ExitSbUlt("P3WormholeSacrament"));
        SbUltCond(wid + 0x240u, 0.5f, "", () => encounter.TeaP3ApocalypticCasts >= 5,
            exit: ExitSbUlt("P3ApocalypticRay"));
        SbUltCond(wid + 0x250u, 1.5f, "Wormhole 2", () => encounter.TeaWormholeNumSoaks >= 2);
        SbUltCond(wid + 0x260u, 4.2f, "Wormhole 3", () => encounter.TeaWormholeNumSoaks >= 3,
            exit: ExitSbUlt("P3WormholeRepentance"));
        SbUltCastStart(wid + 0x300u, () => encounter.TeaAlexPrime(), 19025u, 1.0f, true);
        SbUltCond(wid + 0x310u, 0.1f, "", () => encounter.TeaP3LimitCutCasts >= 8,
            exit: ExitSbUlt("P3WormholeLimitCut"));
        SbUltCastEnd(wid + 0x320u, () => encounter.TeaAlexPrime(), 4.9f, true, "Stack",
            enter: EnterSbUlt("P3WormholeIncineratingHeat", "P3WormholeEnumeration"),
            exit: ExitSbUlt("P3WormholeIncineratingHeat"));
        SbUltTargetable(wid + 0x330u, () => encounter.TeaAlexPrime(), true, 4.2f, "");
        SbUltCond(wid + 0x340u, 0.5f, "Enumerations", () => !encounter.TeaWormholeEnumActive,
            exit: ExitSbUlt("P3WormholeEnumeration"));

        // P3MegaHoly
        SbUltCast(id + 0x50000u, () => encounter.TeaAlexPrime(), 19075u, 4.3f, 4f, true, "Raidwide");
        SbUltCast(id + 0x50010u, () => encounter.TeaAlexPrime(), 19075u, 3.2f, 4f, true, "Raidwide");

        // P3SummonAlexander
        SbUltCast(id + 0x60000u, () => encounter.TeaAlexPrime(), 19029u, 6.4f, 3f, true, "");
        SbUltTargetable(id + 0x60010u, () => encounter.TeaAlexPrime(), false, 6.2f, "Alex disappers");
        SbUltCast(id + 0x60020u, () => encounter.TeaAlexPrime(), 18552u, 1.3f, 75f, true, "Enrage");
    }

    private void BuildTEAP3ChasteningHeat(uint id, float delay, bool longDivineSpearDelay)
    {
        SbUltCast(id, () => encounter.TeaAlexPrime(), 19072u, delay, 5f, true, "Tankbuster (vuln)",
            enter: EnterSbUlt("P3ChasteningHeat"),
            exit: ExitSbUlt("P3ChasteningHeat"));
        SbUltCond(id + 0x10u, longDivineSpearDelay ? 5.2f : 3.2f, "", () => encounter.TeaDivineSpearCasts >= 1,
            enter: EnterSbUlt("P3DivineSpear"));
        SbUltCond(id + 0x11u, 2.1f, "", () => encounter.TeaDivineSpearCasts >= 2);
        SbUltCond(id + 0x12u, 2.1f, "Tankbuster (cones)", () => encounter.TeaDivineSpearCasts >= 3,
            exit: ExitSbUlt("P3DivineSpear"));
    }

    private void BuildTEAPhase4(uint id)
    {
        // P4Intermission
        SbUltTargetable(id, () => encounter.TeaAlexPrime(), false, 2.1f);
        SbUltCond(id + 1u, 13.5f, "Tank LB", () => encounter.TeaDivineJudgmentCasts > 0,
            enter: EnterSbUlt("P3DivineJudgmentRaidwide"),
            exit: ExitSbUlt("P3DivineJudgmentRaidwide"));
        SbUltTargetable(id + 2u, () => encounter.TeaPerfectAlex(), true, 57.8f, "Alex appear");

        // P4FinalWord
        var fid = id + 0x10000u;
        SbUltCast(fid, () => encounter.TeaPerfectAlex(), 18557u, 10.1f, 4f, true, "",
            enter: EnterSbUlt("P4FinalWordDebuffs"));
        BuildTEAP4OrdainedMotionStillness(fid + 0x10u, 3.1f,
            enter: EnterSbUlt("P4FinalWordStillnessMotion"));
        SbUltCond(fid + 0x20u, 3.5f, "Forced march", () => encounter.TeaFinalWordDone);
        BuildTEAP4OrdainedMotionStillness(fid + 0x30u, 3.6f,
            exit: ExitSbUlt("P4FinalWordDebuffs", "P4FinalWordStillnessMotion"));

        // P4DoubleOpticalSight
        BuildTEAP4OpticalSight(id + 0x20000u, 7.2f);
        BuildTEAP4OpticalSight(id + 0x20010u, 1.1f);

        // P4FateCalibrationAlpha
        var aid = id + 0x30000u;
        SbUltCast(aid, () => encounter.TeaPerfectAlex(), 18555u, 7.9f, 5f, true, "",
            enter: EnterSbUlt("P4FateProjection"));
        SbUltCast(aid + 0x10u, () => encounter.TeaPerfectAlex(), 18556u, 3.2f, 22f, true, "",
            enter: EnterSbUlt("P4FateCalibrationAlphaStillnessMotion", "P4FateCalibrationAlphaDebuffs", "P4FateCalibrationAlphaSacrament"));
        SbUltTargetable(aid + 0x100u, () => encounter.TeaPerfectAlex(), false, 3f, "Fate calibration alpha");
        SbUltCond(aid + 0x110u, 4.1f, "Stay/move", () => encounter.TeaAlphaMotionCasts >= 1,
            enter: () => encounter.TeaApplyAlphaNextRequirement());
        SbUltCond(aid + 0x140u, 4.1f, "Stay/move", () => encounter.TeaAlphaMotionCasts >= 2,
            exit: ExitSbUlt("P4FateCalibrationAlphaDebuffs", "P4FateCalibrationAlphaStillnessMotion"));
        SbUltCond(aid + 0x160u, 1.1f, "", () => encounter.TeaAlphaSacramentCasts >= 3,
            exit: ExitSbUlt("P4FateCalibrationAlphaSacrament", "P4FateProjection"));
        SbUltTargetable(aid + 0x200u, () => encounter.TeaPerfectAlex(), true, 5.1f, "Boss reappear");

        // P4OrdainedPunishment 1
        BuildTEAP4OrdainedPunishment(id + 0x40000u, 5.1f);

        // P4FateCalibrationBeta
        var bid = id + 0x50000u;
        SbUltCast(bid, () => encounter.TeaPerfectAlex(), 19219u, 10.1f, 5f, true, "",
            enter: EnterSbUlt("P4FateProjection"));
        SbUltCast(bid + 0x10u, () => encounter.TeaPerfectAlex(), 19220u, 3.2f, 35f, true, "",
            enter: EnterSbUlt("P4FateCalibrationBetaDebuffs", "P4FateCalibrationBetaJJump", "P4FateCalibrationBetaOpticalSight", "P4FateCalibrationBetaRadiantSacrament"));
        SbUltTargetable(bid + 0x100u, () => encounter.TeaPerfectAlex(), false, 3.1f, "Fate calibration beta");
        SbUltCond(bid + 0x110u, 2f, "", () => encounter.TeaBetaDebuffsDone);
        SbUltCond(bid + 0x120u, 8.1f, "Jumps", () => encounter.TeaBetaJumpCasts > 0,
            enter: () => encounter.TeaBetaJumpShow = true,
            exit: ExitSbUlt("P4FateCalibrationBetaDebuffs", "P4FateCalibrationBetaJJump"));
        SbUltCond(bid + 0x130u, 6f, "Stack/spread", () => encounter.TeaBetaOpticalDone,
            enter: () => encounter.TeaShowBetaOptical(),
            exit: ExitSbUlt("P4FateCalibrationBetaOpticalSight"));
        SbUltCond(bid + 0x140u, 5f, "Donut", () => encounter.TeaBetaDonutCasts > 0,
            enter: () => encounter.TeaBetaDonutShow = true,
            exit: ExitSbUlt("P4FateCalibrationBetaRadiantSacrament", "P4FateProjection"));
        SbUltTargetable(bid + 0x200u, () => encounter.TeaPerfectAlex(), true, 5.2f, "Boss reappear");

        // P4OrdainedPunishment 2
        BuildTEAP4OrdainedPunishment(id + 0x60000u, 5.2f);

        // P4AlmightyJudgmentIrresistibleGrace 1
        BuildTEAP4AlmightyGrace(id + 0x70000u, 7.1f);

        // P4OrdainedPunishment 3
        BuildTEAP4OrdainedPunishment(id + 0x80000u, 7.1f);

        // P4AlmightyJudgmentIrresistibleGrace 2
        BuildTEAP4AlmightyGrace(id + 0x90000u, 6.9f);

        // P4TemporalInterference
        var tid = id + 0xA0000u;
        SbUltCast(tid, () => encounter.TeaPerfectAlex(), 18582u, 10.0f, 5f, true, "",
            enter: EnterSbUlt("P4TemporalPrison"));
        SbUltCastStart(tid + 0x10u, () => encounter.TeaPerfectAlex(), 18583u, 3.2f, true);
        SbUltCond(tid + 0x20u, 10f, "Prison 1", () => encounter.TeaNumPrisons >= 1);
        SbUltCond(tid + 0x21u, 5f, "Prison 2", () => encounter.TeaNumPrisons >= 2);
        SbUltCond(tid + 0x22u, 5f, "Prison 3", () => encounter.TeaNumPrisons >= 3);
        SbUltCond(tid + 0x23u, 5f, "Prison 4", () => encounter.TeaNumPrisons >= 4);
        SbUltCond(tid + 0x24u, 5f, "Prison 5", () => encounter.TeaNumPrisons >= 5);
        SbUltCond(tid + 0x25u, 5f, "Prison 6", () => encounter.TeaNumPrisons >= 6);
        SbUltCond(tid + 0x26u, 5f, "Prison 7", () => encounter.TeaNumPrisons >= 7);
        SbUltCastEnd(tid + 0x30u, () => encounter.TeaPerfectAlex(), 2f, true, "Enrage");
        Add(tid + 0x40u, 3f, "???", () => false, overdue: false);
    }

    private void BuildTEAP4OrdainedMotionStillness(uint id, float delay, Action? enter = null, Action? exit = null)
        => SbUltCastMulti(id, () => encounter.TeaPerfectAlex(), [18558u, 18559u], delay, 4f, true, "Stay/move", enter: enter, exit: exit);

    private void BuildTEAP4OpticalSight(uint id, float delay)
    {
        SbUltCastStartMulti(id, () => encounter.TeaPerfectAlex(), [18570u, 18571u], delay, true,
            enter: EnterSbUlt("P4OpticalSight"));
        SbUltCastEnd(id + 1u, () => encounter.TeaPerfectAlex(), 3f, true, "");
        SbUltCond(id + 2u, 2.1f, "Spread/stack", () => !encounter.TeaP4OpticalActive,
            exit: ExitSbUlt("P4OpticalSight"));
    }

    private void BuildTEAP4OrdainedPunishment(uint id, float delay)
    {
        SbUltCast(id, () => encounter.TeaPerfectAlex(), 18578u, delay, 3f, true, "",
            enter: EnterSbUlt("P4OrdainedCapitalPunishment"));
        SbUltCond(id + 0x10u, 3.1f, "Shared tankbuster 1", () => encounter.TeaCapitalPunishmentCasts >= 1);
        SbUltCastStart(id + 0x20u, () => encounter.TeaPerfectAlex(), 18577u, 1.1f, true);
        SbUltCond(id + 0x30u, 1.0f, "Shared tankbuster 3", () => encounter.TeaCapitalPunishmentCasts >= 3,
            exit: ExitSbUlt("P4OrdainedCapitalPunishment"));
        SbUltCastEnd(id + 0x40u, () => encounter.TeaPerfectAlex(), 4f, true, "Solo tankbuster",
            enter: EnterSbUlt("P4OrdainedPunishment"),
            exit: ExitSbUlt("P4OrdainedPunishment"));
    }

    private void BuildTEAP4AlmightyGrace(uint id, float delay)
    {
        SbUltCast(id, () => encounter.TeaPerfectAlex(), 18574u, delay, 3f, true, "");
        SbUltCastStart(id + 0x10u, () => encounter.TeaPerfectAlex(), 18580u, 11.1f, true, "Exatrines 1",
            enter: EnterSbUlt("P4IrresistibleGrace", "P4AlmightyJudgment"));
        SbUltCond(id + 0x20u, 4f, "Exatrines 3", () => !encounter.TeaAlmightyActive,
            exit: ExitSbUlt("P4AlmightyJudgment"));
        SbUltCastEnd(id + 0x30u, () => encounter.TeaPerfectAlex(), 1f, true, "Stack",
            exit: ExitSbUlt("P4IrresistibleGrace"));
    }
}
