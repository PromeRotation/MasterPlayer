using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterDuel(params string[] names) => () =>
    {
        foreach (var name in names) encounter.ActivateDuelRule(name);
    };

    private Action ExitDuel(params string[] names) => () =>
    {
        foreach (var name in names) encounter.DeactivateDuelRule(name);
    };

    private void DuelCondition(uint id, float expected, string component, Func<bool> ready, string name = "",
        Action? enter = null, Action? exit = null, float maxOverdue = 1f)
        => Add(id, expected, name, () => !encounter.DuelHas(component) || ready(), true,
            enter: enter, exit: exit, maxOverdue: maxOverdue);

    private void DuelCastEnd(uint id, float duration, Action? enter = null, string name = "", Action? exit = null)
        => Add(id, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: ScriptTimelineHint.BossCastEnd);

    private void BuildDuel1Gabriel()
    {
        GabrielMagitekCannon(0, 8.2f);
        GabrielDynamicSensoryJammer(0x10000u, 8.9f);
        GabrielEnhancedMobility(0x20000u, 5.4f);
        GabrielMagitekCannon(0x30000u, 9.2f);
        GabrielScanner2x(0x40000u, 5.3f);
        GabrielCruiseMissile(0x50000u, 12.8f);
        GabrielDynamicSensoryJammer(0x60000u, 0.7f);
        GabrielScannerFullyAnalyzed(0x70000u, 11.1f);
        GabrielMagitekCannon(0x80000u, 10f);
        GabrielScanner3x(0x90000u, 5.3f);
        GabrielCruiseMissile(0xA0000u, 12.8f);
        GabrielDynamicSensoryJammer(0xB0000u, 0.7f);
        GabrielMagitekCannon(0xC0000u, 7.1f);
        GabrielScanner3x(0xD0000u, 5.3f);
        GabrielCruiseMissile(0xE0000u, 12.8f);
        GabrielDynamicSensoryJammer(0xF0000u, 0.7f);
        GabrielMagitekCannon(0x100000u, 7.1f);
        GabrielScanner3x(0x110000u, 5.3f);
        GabrielCruiseMissile(0x120000u, 12.8f);
        GabrielDynamicSensoryJammer(0x130000u, 0.7f);
        GabrielMagitekCannon(0x140000u, 7.1f);
        GabrielScanner3x(0x150000u, 5.3f);
        GabrielCruiseMissile(0x160000u, 12.8f);
        Add(0x170000u, 2.3f, "Enrage", () => false);
    }

    private void GabrielDynamicSensoryJammer(uint id, float delay)
    {
        DuelCondition(id, delay, "DynamicSensoryJammer", () => encounter.DuelStayRequirement(0) != 0, "Extreme caution starts",
            enter: EnterDuel("DynamicSensoryJammer"), exit: EnterDuel("MissileLauncher"));
        DuelCondition(id + 0x10u, 5f, "DynamicSensoryJammer", () => encounter.DuelStayRequirement(0) == 0, "Extreme caution resolves",
            exit: ExitDuel("DynamicSensoryJammer"));
        DuelCondition(id + 0x20u, 2.1f, "MissileLauncher", () => encounter.DuelCount("MissileLauncher") != 0, "Circle AOEs",
            exit: ExitDuel("MissileLauncher"));
    }

    private void GabrielEnhancedMobility(uint id, float delay)
    {
        DuelCondition(id, delay, "EnhancedMobility", () => encounter.DuelCount("EnhancedMobility") != 0, "Knockback",
            enter: EnterDuel("EnhancedMobility"), exit: ExitDuel("EnhancedMobility"));
    }

    private void GabrielScanner2x(uint id, float delay)
    {
        Cast(id, delay, 4f, [20113], name: "Apply weakspot");
        DuelCondition(id + 0x10u, 12.1f, "EnhancedMobility", () => encounter.DuelCount("EnhancedMobility") != 0, "Knockback 1",
            enter: EnterDuel("EnhancedMobility", "EnhancedMobilityWeakpoint", "Burst"));
        DuelCondition(id + 0x20u, 1.3f, "Burst", () => encounter.DuelCount("Burst") != 0, "Tower 1");
        DuelCondition(id + 0x30u, 5.1f, "EnhancedMobility", () => encounter.DuelCount("EnhancedMobility") == 2, "Knockback 2");
        DuelCondition(id + 0x40u, 1.3f, "Burst", () => encounter.DuelCount("Burst") == 2, "Tower 2",
            exit: ExitDuel("EnhancedMobility", "Burst", "EnhancedMobilityWeakpoint"));
    }

    private void GabrielScanner3x(uint id, float delay)
    {
        Cast(id, delay, 4f, [20113], name: "Apply weakspot");
        DuelCondition(id + 0x10u, 12.1f, "EnhancedMobility", () => encounter.DuelCount("EnhancedMobility") != 0, "Knockback 1",
            enter: EnterDuel("EnhancedMobility", "EnhancedMobilityWeakpoint", "Burst"));
        DuelCondition(id + 0x20u, 1.3f, "Burst", () => encounter.DuelCount("Burst") != 0, "Tower 1");
        DuelCondition(id + 0x30u, 5.1f, "EnhancedMobility", () => encounter.DuelCount("EnhancedMobility") == 2, "Knockback 2");
        DuelCondition(id + 0x40u, 1.3f, "Burst", () => encounter.DuelCount("Burst") == 2, "Tower 2");
        DuelCondition(id + 0x50u, 5.1f, "EnhancedMobility", () => encounter.DuelCount("EnhancedMobility") == 3, "Knockback 3");
        DuelCondition(id + 0x60u, 1.3f, "Burst", () => encounter.DuelCount("Burst") == 3, "Tower 3",
            exit: ExitDuel("EnhancedMobility", "Burst", "EnhancedMobilityWeakpoint"));
    }

    private void GabrielScannerFullyAnalyzed(uint id, float delay)
    {
        Cast(id, delay, 4f, [20113], name: "Apply impossible weakspot");
        DuelCondition(id + 0x10u, 12.1f, "EnhancedMobility", () => encounter.DuelCount("EnhancedMobility") != 0, "Knockback",
            enter: EnterDuel("EnhancedMobility", "Burst", "EnhancedMobilityFullyAnalyzedHint"));
        DuelCondition(id + 0x20u, 1.3f, "Burst", () => encounter.DuelCount("Burst") != 0, "Tower 1",
            exit: ExitDuel("EnhancedMobility", "Burst", "EnhancedMobilityFullyAnalyzedHint"));
    }

    private void GabrielMagitekCannon(uint id, float delay)
    {
        Cast(id, delay, 2f, [20108], name: "Baited voidzones", exit: EnterDuel("MagitekCannonChase"));
        for (var i = 1; i <= 5; ++i)
        {
            var offset = id + (uint)((i - 1) * 0x10u);
            var casts = i;
            var desc = $"Baited voidzone {i}";
            DuelCondition(offset, i == 1 ? 7.1f : 3.3f, "MagitekCannonVoidzone",
                () => encounter.DuelCount("MagitekCannonVoidzone") == casts, desc,
                exit: i == 5 ? () =>
                {
                    encounter.DeactivateDuelRule("MagitekCannonChase");
                    encounter.ResetDuelCount("MagitekCannonVoidzone");
                } : null);
        }
    }

    private void GabrielCruiseMissile(uint id, float delay)
    {
        DuelCondition(id, delay, "InfraredHomingMissileBait", () => encounter.DuelGabrielHasBait, "Prey + missiles",
            enter: EnterDuel("InfraredHomingMissileBait"));
        DuelCondition(id + 0x10u, 4.3f, "InfraredHomingMissile", () => encounter.DuelCasters("InfraredHomingMissile") != 0, "Proximity AOE appears",
            enter: EnterDuel("InfraredHomingMissile"), exit: ExitDuel("InfraredHomingMissileBait"));
        DuelCondition(id + 0x20u, 6f, "InfraredHomingMissile", () => encounter.DuelCount("InfraredHomingMissile") == 1, "Proximity AOE resolves",
            exit: ExitDuel("InfraredHomingMissile"));
    }

    private void BuildDuel4Dabog()
    {
        DabogLSlash(0, 10.2f);
        DabogRCometLCutter(0x10000u, 6.4f);
        DabogLLCRRayLCutter(0x20000u, 14.3f);
        DabogRLCRCometLCutter(0x30000u, 5.1f);

        DabogCellDivision(0x100000u, 14.3f);
        DabogLWaveRBlaster(0x110000u, 1.5f);
        DabogLLCArmUnit(0x120000u, 8.2f);
        DabogLSlash(0x130000u, 9.1f);
        DabogRLCRRay(0x140000u, 9.2f);
        DabogRLCArmUnit(0x150000u, 1.3f);
        DabogLSlash(0x160000u, 9.1f);

        DabogCellDivision(0x200000u, 9.5f);
        DabogLWaveRBlaster(0x210000u, 1.5f);
        DabogRLCArmUnit(0x220000u, 8.2f);
        DabogLSlash(0x230000u, 9.1f);
        DabogRLCRRay(0x240000u, 9.2f);
        DabogLLCArmUnit(0x250000u, 1.3f);
        DabogLSlash(0x260000u, 9.1f);

        Cast(0x300000u, 4.4f, 10f, [24247], name: "Enrage");
    }

    private void DabogLSlash(uint id, float delay)
        => Cast(id, delay, 3f, [24267], EnterDuel("LeftArmSlash"), "Cleave", ExitDuel("LeftArmSlash"));

    private void DabogRCometLCutter(uint id, float delay)
    {
        Cast(id, delay, 5f, [24257]);
        Start(id + 0x100u, 6.1f, [24251], EnterDuel("RightArmCometShort"));
        DuelCondition(id + 0x110u, 2.2f, "RightArmCometShort", () => encounter.DuelCount("RightArmCometShort") > 0, "Tower knockback short",
            enter: EnterDuel("LeftArmMetalCutterAOE"),
            exit: ExitDuel("RightArmCometShort"));
        DuelCastEnd(id + 0x120u, 2.8f, enter: EnterDuel("LeftArmMetalCutterKnockbackShort"));
        DuelCondition(id + 0x130u, 0.6f, "LeftArmMetalCutterKnockbackShort", () => encounter.DuelCount("LeftArmMetalCutterKnockbackShort") > 0,
            "Boss knockback short", exit: ExitDuel("LeftArmMetalCutterKnockbackShort"));
        DuelCondition(id + 0x200u, 0.4f, "LeftArmMetalCutterAOE", () => encounter.DabogCutterState == 1, "Cones 1");
        DuelCondition(id + 0x300u, 5.1f, "LeftArmMetalCutterAOE", () => encounter.DabogCutterState == 2, "Cones 2",
            exit: ExitDuel("LeftArmMetalCutterAOE"));
    }

    private void DabogLLCRRayLCutter(uint id, float delay)
    {
        Cast(id, delay, 4f, [24249]);
        Cast(id + 0x10u, 3.3f, 4f, [24270], enter: EnterDuel("RightArmRayNormal"));
        Cast(id + 0x20u, 3.5f, 5f, [24251], enter: EnterDuel("LeftArmMetalCutterAOE", "LeftArmMetalCutterKnockbackLong"));
        DuelCondition(id + 0x30u, 0.6f, "LeftArmMetalCutterKnockbackLong", () => encounter.DuelCount("LeftArmMetalCutterKnockbackLong") > 0,
            "Boss knockback long", exit: ExitDuel("LeftArmMetalCutterKnockbackLong"));
        DuelCondition(id + 0x40u, 0.4f, "LeftArmMetalCutterAOE", () => encounter.DabogCutterState == 1, "Cones 1");
        DuelCondition(id + 0x50u, 2.3f, "RightArmRayNormal", () => encounter.DuelCount("RightArmRayNormal") > 0, "Circles",
            exit: ExitDuel("RightArmRayNormal"));
        DuelCondition(id + 0x60u, 2.8f, "LeftArmMetalCutterAOE", () => encounter.DabogCutterState == 2, "Cones 2",
            exit: ExitDuel("LeftArmMetalCutterAOE"));
    }

    private void DabogRLCRCometLCutter(uint id, float delay)
    {
        Cast(id, delay, 4f, [24250]);
        Cast(id + 0x10u, 3.3f, 5f, [24257]);
        Start(id + 0x100u, 5.9f, [24251], EnterDuel("RightArmCometLong"));
        DuelCondition(id + 0x110u, 2.4f, "RightArmCometLong", () => encounter.DuelCount("RightArmCometLong") > 0, "Tower knockback long",
            enter: EnterDuel("LeftArmMetalCutterAOE"),
            exit: ExitDuel("RightArmCometLong"));
        DuelCastEnd(id + 0x120u, 2.6f, enter: EnterDuel("LeftArmMetalCutterKnockbackShort"));
        DuelCondition(id + 0x130u, 0.6f, "LeftArmMetalCutterKnockbackShort", () => encounter.DuelCount("LeftArmMetalCutterKnockbackShort") > 0,
            "Boss knockback short", exit: ExitDuel("LeftArmMetalCutterKnockbackShort"));
        DuelCondition(id + 0x200u, 0.4f, "LeftArmMetalCutterAOE", () => encounter.DabogCutterState == 1, "Cones 1");
        DuelCondition(id + 0x300u, 5.1f, "LeftArmMetalCutterAOE", () => encounter.DabogCutterState == 2, "Cones 2",
            exit: ExitDuel("LeftArmMetalCutterAOE"));
    }

    private void DabogCellDivision(uint id, float delay)
    {
        Cast(id, delay, 4f, [24263]);
        DuelCondition(id + 0x10u, 9.2f, "RightArmBlasterFragment", () => encounter.DuelCasters("RightArmBlasterFragment") > 0,
            "Lines 1 bait", enter: EnterDuel("RightArmBlasterFragment"));
        Start(id + 0x11u, 3.2f, [24251]);
        DuelCondition(id + 0x12u, 0.8f, "RightArmBlasterFragment", () => encounter.DuelCasters("RightArmBlasterFragment") == 0,
            "Lines 1 resolve",
            enter: EnterDuel("LeftArmMetalCutterAOE", "LeftArmMetalCutterKnockbackShort"),
            exit: ExitDuel("RightArmBlasterFragment"));
        DuelCastEnd(id + 0x13u, 4.2f);
        DuelCondition(id + 0x20u, 0.6f, "LeftArmMetalCutterKnockbackShort", () => encounter.DuelCount("LeftArmMetalCutterKnockbackShort") > 0,
            "Boss knockback short", exit: ExitDuel("LeftArmMetalCutterKnockbackShort"));
        DuelCondition(id + 0x30u, 0.4f, "LeftArmMetalCutterAOE", () => encounter.DabogCutterState == 1, "Cones 1");
        DuelCondition(id + 0x40u, 2.7f, "RightArmBlasterFragment", () => encounter.DuelCasters("RightArmBlasterFragment") > 0,
            "Lines 2 bait", enter: EnterDuel("RightArmBlasterFragment"));
        DuelCondition(id + 0x50u, 2.4f, "LeftArmMetalCutterAOE", () => encounter.DabogCutterState == 2,
            "Cones 2", exit: ExitDuel("LeftArmMetalCutterAOE"));
        DuelCondition(id + 0x60u, 1.6f, "RightArmBlasterFragment", () => encounter.DuelCasters("RightArmBlasterFragment") == 0,
            "Lines 2 resolve", exit: ExitDuel("RightArmBlasterFragment"));
    }

    private void DabogLWaveRBlaster(uint id, float delay)
    {
        Cast(id, delay, 5f, [24268], name: "Large aoe bait");
        DuelCondition(id + 0x10u, 3.1f, "LeftArmWave", () => encounter.DuelCount("LeftArmWave") > 0, "Large aoe resolve",
            enter: EnterDuel("LeftArmWave"), exit: ExitDuel("LeftArmWave"));
        Cast(id + 0x100u, 0.2f, 4f, [24266], EnterDuel("RightArmBlasterBoss"), "Cleave", ExitDuel("RightArmBlasterBoss"));
    }

    private void DabogLLCArmUnit(uint id, float delay)
    {
        Cast(id, delay, 4f, [24249]);
        Cast(id + 0x10u, 3.5f, 5f, [24261], enter: EnterDuel("LeftArmMetalCutterAOE", "LeftArmMetalCutterKnockbackLong", "RightArmCometShort"));
        DuelCondition(id + 0x20u, 0.6f, "LeftArmMetalCutterKnockbackLong", () => encounter.DuelCount("LeftArmMetalCutterKnockbackLong") > 0,
            "Boss knockback long", exit: ExitDuel("LeftArmMetalCutterKnockbackLong"));
        DuelCondition(id + 0x30u, 0.4f, "LeftArmMetalCutterAOE", () => encounter.DabogCutterState == 1, "Cones 1");
        DuelCondition(id + 0x40u, 1.5f, "RightArmCometShort", () => encounter.DuelCount("RightArmCometShort") > 0,
            "Tower knockback short", exit: ExitDuel("RightArmCometShort"));
        DuelCondition(id + 0x50u, 2.6f, "LeftArmMetalCutterAOE", () => encounter.DabogCutterState == 2,
            "Cones 2", exit: ExitDuel("LeftArmMetalCutterAOE"));
    }

    private void DabogRLCArmUnit(uint id, float delay)
    {
        Cast(id, delay, 4f, [24250]);
        Cast(id + 0x10u, 4.6f, 5f, [24261], enter: EnterDuel("LeftArmMetalCutterAOE", "LeftArmMetalCutterKnockbackShort", "RightArmCometLong"));
        DuelCondition(id + 0x20u, 0.6f, "LeftArmMetalCutterKnockbackShort", () => encounter.DuelCount("LeftArmMetalCutterKnockbackShort") > 0,
            "Boss knockback short", exit: ExitDuel("LeftArmMetalCutterKnockbackShort"));
        DuelCondition(id + 0x30u, 0.4f, "LeftArmMetalCutterAOE", () => encounter.DabogCutterState == 1, "Cones 1");
        DuelCondition(id + 0x40u, 1.5f, "RightArmCometLong", () => encounter.DuelCount("RightArmCometLong") > 0,
            "Tower knockback long", exit: ExitDuel("RightArmCometLong"));
        DuelCondition(id + 0x50u, 2.6f, "LeftArmMetalCutterAOE", () => encounter.DabogCutterState == 2,
            "Cones 2", exit: ExitDuel("LeftArmMetalCutterAOE"));
    }

    private void DabogRLCRRay(uint id, float delay)
    {
        Cast(id, delay, 4f, [24250]);
        Cast(id + 0x10u, 3.2f, 4f, [24272]);
        DuelCondition(id + 0x20u, 5.8f, "RightArmRayBuffed", () => encounter.DabogRayBuffedActive, enter: EnterDuel("RightArmRayBuffed"));
        DuelCondition(id + 0x30u, 8.8f, "RightArmRayVoidzone", () => encounter.DuelCount("RightArmRayVoidzone") > 0,
            "Rotating aoes + voidzones start", enter: EnterDuel("RightArmRayVoidzone"));
        DuelCondition(id + 0x40u, 17.3f, "RightArmRayBuffed", () => !encounter.DabogRayBuffedActive,
            "Rotating aoes end", exit: ExitDuel("RightArmRayBuffed", "RightArmRayVoidzone"));
    }

    private void BuildDuel5Menenius()
    {
        MeneniusCallousCrossfire(0, 13f);

        MeneniusMinefield(0x10000u, 12f);
        MeneniusGigaTempest(0x20000u, 11.25f);
        MeneniusReadyShot(0x30000u, 15.5f);
        MeneniusGunberd(0x40000u, 2f);
        MeneniusImpetus(0x50000u, 2.6f);
        MeneniusMinefield(0x60000u, 6.2f);
        MeneniusReadyShot(0x70000u, 10.25f);
        MeneniusGunberd(0x80000u, 2f);
        MeneniusMinefield(0x90000u, 5.6f);
        MeneniusRuination(0xA0000u, 6.5f);
        MeneniusSpiralScourge(0xB0000u, 18.25f);

        MeneniusProactiveMunition(0x100000u, 7.25f);
        MeneniusMinefield(0x110000u, 7.25f);
        MeneniusReactiveMunition(0x120000u, 7.25f);
        MeneniusSenseWeakness(0x130000u, 13f);
        MeneniusReadyShot(0x140000u, 12.25f);
        MeneniusGigaTempest(0x150000u, 2f);
        MeneniusImpetus(0x160000u, 3.3f);
        MeneniusGunberd(0x170000u, 10f);
        MeneniusReactiveMunition(0x180000u, 13.6f);
        MeneniusRuination(0x190000u, 4f);
        MeneniusSenseWeakness(0x1A0000u, 8.25f);
        MeneniusDetonation(0x1B0000u, 3.25f);

        MeneniusReadyShot(0x200000u, 11.25f);
        MeneniusReactiveMunition(0x210000u, 2f);
        MeneniusMinefield(0x220000u, 2f);
        MeneniusImpetus(0x230000u, 10.3f);
        MeneniusMinefield(0x240000u, 8.25f);
        MeneniusGunberd(0x250000u, 9.25f);
        MeneniusMinefield(0x260000u, 8.6f);
        MeneniusReadyShot(0x270000u, 12.5f);
        MeneniusRuination(0x280000u, 2.25f);
        MeneniusMinefield(0x290000u, 10.3f);
        MeneniusGunberd(0x2A0000u, 9.3f);
        MeneniusReadyShot(0x2B0000u, 13.8f);
        MeneniusGigaTempest(0x2C0000u, 2.2f);
        MeneniusImpetus(0x2D0000u, 3.5f);
        MeneniusGunberd(0x2E0000u, 10.3f);
        MeneniusReactiveMunition(0x2F0000u, 13.7f);
        MeneniusRuination(0x300000u, 4.5f);
        MeneniusSenseWeakness(0x310000u, 8.25f);
        MeneniusDetonation(0x320000u, 3.2f);

        Cast(0x400000u, 12.9f, 25f, [23904], name: "Enrage");
    }

    private void MeneniusCallousCrossfire(uint id, float delay)
        => Cast(id, delay, 4f, [23901], EnterDuel("CallousCrossfire"), "Turret Crossfire", ExitDuel("CallousCrossfire"));

    private void MeneniusMinefield(uint id, float delay)
        => Cast(id, delay, 3f, [23887], name: "Place Mine");

    private void MeneniusDetonation(uint id, float delay)
        => Cast(id, delay, 4f, [23892], name: "Detonate Mines");

    private void MeneniusGigaTempest(uint id, float delay)
        => Cast(id, delay, 5f, [23875], name: "Gigatempest");

    private void MeneniusImpetus(uint id, float delay)
        => Cast(id, delay, 3f, [23899], name: "Place Forced March");

    private void MeneniusReadyShot(uint id, float delay)
        => Cast(id, delay, 4f, [23884, 23883], name: "Load Dark/Windslicer Shot");

    private void MeneniusGunberd(uint id, float delay)
        => Cast(id, delay, 4f, [23886, 23885], name: "Shoot Dark/Windslicer Shot");

    private void MeneniusRuination(uint id, float delay)
        => Cast(id, delay, 4f, [23880], EnterDuel("RuinationCross"), "Ruination", ExitDuel("RuinationCross"));

    private void MeneniusSpiralScourge(uint id, float delay)
        => Cast(id, delay, 6f, [23900], EnterDuel("SpiralScourge"), "Tankbuster", ExitDuel("SpiralScourge"));

    private void MeneniusProactiveMunition(uint id, float delay)
        => Cast(id, delay, 5f, [23896], name: "Chasing AOE");

    private void MeneniusReactiveMunition(uint id, float delay)
        => Cast(id, delay, 3f, [23894], name: "Place Acceleration Bomb");

    private void MeneniusSenseWeakness(uint id, float delay)
        => Cast(id, delay, 4.5f, [23893], EnterDuel("SenseWeakness"), "Move", ExitDuel("SenseWeakness"));
}
