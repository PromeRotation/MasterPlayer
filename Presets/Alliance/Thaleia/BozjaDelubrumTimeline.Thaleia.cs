using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterAllianceFinish(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.ActivateAllianceFinishRule(name);
    };

    private Action ExitAllianceFinish(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.DeactivateAllianceFinishRule(name);
    };

    private void AllianceFinishAdd(uint id, float expected, string name, Func<bool> ready,
        bool overdue = false, uint[]? actions = null, Action? enter = null, Action? exit = null,
        ScriptTimelineHint hints = default, float maxOverdue = 1f)
        => Add(id, expected, name, ready, overdue, actions, enter, exit, hints, maxOverdue);

    private void AllianceFinishCondition(uint id, float expected, string component, Func<bool> ready,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, float maxOverdue = 1f)
        => Add(id, expected, name, () => !encounter.AllianceFinishHas(component) || ready(), true,
            enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);

    private void AllianceFinishCast(uint id, float delay, float duration, uint[] actions, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, BozjaActor? actor = null,
        Func<BozjaActor?>? actorResolver = null)
    {
        BozjaActor? Resolve() => actorResolver?.Invoke() ?? actor ?? encounter.Primary;
        Add(id, delay, "", () => Resolve() is { Destroyed: false, Cast: not null }, actions: actions,
            hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1, duration, name, () => Resolve() is not { Destroyed: false, Cast: not null }, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void AllianceFinishCastStart(uint id, float delay, uint[] actions, Action? enter = null, Func<BozjaActor?>? actorResolver = null)
    {
        BozjaActor? Resolve() => actorResolver?.Invoke() ?? encounter.Primary;
        Add(id, delay, "", () => Resolve() is { Destroyed: false, Cast: not null }, actions: actions, enter: enter,
            hints: ScriptTimelineHint.BossCastStart);
    }

    private void AllianceFinishCastEnd(uint id, float duration, string name = "", Action? enter = null, Action? exit = null,
        ScriptTimelineHint hints = default, Func<BozjaActor?>? actorResolver = null)
    {
        BozjaActor? Resolve() => actorResolver?.Invoke() ?? encounter.Primary;
        Add(id, duration, name, () => Resolve() is not { Destroyed: false, Cast: not null }, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    // ========================== A32 Llymlaen ==========================
    private void BuildLlymlaen()
    {
        LlymlaenTempest(0u, 7.2f);
        LlymlaenSeafoamSpiral(0x10000u, 5.2f);
        LlymlaenWindRose(0x20000u, 3.2f);
        LlymlaenNavigatorsTridentNormal(0x30000u, 10.6f);
        LlymlaenWindRoseSeafoamSpiral(0x40000u, 6.2f);
        LlymlaenSurgingWaveSeaFoam(0x50000u, 2.1f);
        LlymlaenDeepDiveNormal(0x60000u, 3.2f);
        LlymlaenTorrentialTridents(0x70000u, 9.3f, false);
        LlymlaenStormySeas(0x80000u, 1.3f);
        LlymlaenDenizensOfTheDeep(0x90000u, 9.9f);
        LlymlaenGodsbane(0xA0000u, 3.6f);
        LlymlaenNavigatorsTridentAdds(0xB0000u, 9.5f);
        LlymlaenWindRoseSeafoamSpiral(0xC0000u, 5.1f);
        LlymlaenSurgingWaveToTheLast(0xD0000u, 2.1f);
        LlymlaenDeepDiveHardWater(0xE0000u, 5.3f);
        LlymlaenTorrentialTridents(0xF0000u, 6.2f, true);
        LlymlaenStormySeasMaelstrom(0x100000u, 0.3f);
        LlymlaenGodsbane(0x110000u, 4.3f);
        LlymlaenWindRoseSeafoamSpiral(0x120000u, 11.3f);
        LlymlaenStormySeas(0x130000u, 2.9f);
        LlymlaenLeftRightStrait(0x140000u, 0.3f);
        LlymlaenTempest(0x150000u, 6.2f);
        LlymlaenNavigatorsTridentAdds(0x160000u, 11.5f);
        LlymlaenWindRoseSeafoamSpiral(0x170000u, 5f);
        LlymlaenSurgingWaveToTheLast(0x180000u, 2.1f);
        Add(0xFF0000u, 10f, "???", () => false);
    }

    private void LlymlaenTempest(uint id, float delay)
        => AllianceFinishCast(id, delay, 5f, [34827u], "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void LlymlaenSeafoamSpiral(uint id, float delay)
        => AllianceFinishCast(id, delay, 6f, [34829u], "In",
            EnterAllianceFinish("SeafoamSpiral"), ExitAllianceFinish("SeafoamSpiral"));

    private void LlymlaenWindRose(uint id, float delay)
        => AllianceFinishCast(id, delay, 6f, [34828u], "Out",
            EnterAllianceFinish("WindRose"), ExitAllianceFinish("WindRose"));

    private void LlymlaenWindRoseSeafoamSpiral(uint id, float delay, Action? extraExit = null)
        => AllianceFinishCast(id, delay, 6f, [34828u, 34829u], "In/out",
            EnterAllianceFinish("WindRose", "SeafoamSpiral"),
            () =>
            {
                encounter.DeactivateAllianceFinishRule("WindRose");
                encounter.DeactivateAllianceFinishRule("SeafoamSpiral");
                extraExit?.Invoke();
            });

    private void LlymlaenLeftRightStrait(uint id, float delay)
        => AllianceFinishCast(id, delay, 6f, [34897u, 34898u], "Side",
            EnterAllianceFinish("Strait"), ExitAllianceFinish("Strait"));

    private void LlymlaenNavigatorsTridentNormal(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 6.5f, [34830u],
            enter: EnterAllianceFinish("DireStraits"));
        AllianceFinishCondition(id + 0x10u, 1.0f, "DireStraits", () => encounter.AllianceFinishCount("DireStraits") > 0, "Side 1");
        AllianceFinishCondition(id + 0x11u, 1.8f, "DireStraits", () => encounter.AllianceFinishCount("DireStraits") > 1, "Side 2",
            exit: ExitAllianceFinish("DireStraits"));

        AllianceFinishCondition(id + 0x20u, 1.8f, "NavigatorsTridentAOE",
            () => encounter.Casts.Any(c => c.Rule.Component == "NavigatorsTridentAOE"),
            enter: EnterAllianceFinish("NavigatorsTridentAOE", "SurgingWaveFrothingSea"));
        AllianceFinishCondition(id + 0x21u, 7f, "NavigatorsTridentAOE",
            () => encounter.AllianceFinishCount("NavigatorsTridentAOE") > 0, "Knockback",
            enter: EnterAllianceFinish("SurgingWaveCorridor", "NavigatorsTridentKnockback"),
            exit: ExitAllianceFinish("NavigatorsTridentKnockback", "NavigatorsTridentAOE"),
            hints: ScriptTimelineHint.Raidwide);
    }

    private void LlymlaenSurgingWaveSeaFoam(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 9f, [34834u], enter: () =>
        {
            encounter.ActivateAllianceFinishRule("SurgingWaveAOE");
            encounter.ActivateAllianceFinishRule("SurgingWaveShockwave");
            encounter.ActivateAllianceFinishRule("SurgingWaveSeaFoam");
            encounter.EnterLlymlaenCorridor();
        });
        AllianceFinishCondition(id + 0x10u, 1f, "SurgingWaveAOE", () => encounter.AllianceFinishCount("SurgingWaveAOE") > 0,
            exit: ExitAllianceFinish("SurgingWaveAOE"));
        AllianceFinishCondition(id + 0x11u, 0.2f, "SurgingWaveShockwave", () => encounter.AllianceFinishCount("SurgingWaveShockwave") > 0,
            "Knockback", exit: ExitAllianceFinish("SurgingWaveShockwave"));
        AllianceFinishCondition(id + 0x20u, 6.2f, "SurgingWaveFrothingSea",
            () => encounter.AllianceFinishCount("SurgingWaveFrothingSea") > 0);
        AllianceFinishCastStart(id + 0x30u, 7.8f, [34897u, 34898u]);
        AllianceFinishCondition(id + 0x40u, 3.9f, "SurgingWaveFrothingSea",
            () => encounter.AllianceFinishCount("SurgingWaveFrothingSea") > 12,
            enter: EnterAllianceFinish("Strait"));
        AllianceFinishCondition(id + 0x50u, 0.5f, "SurgingWaveCorridor", () => encounter.LlymlaenCorridorDir == default,
            exit: () =>
            {
                encounter.DeactivateAllianceFinishRule("SurgingWaveSeaFoam");
                encounter.DeactivateAllianceFinishRule("SurgingWaveCorridor");
                encounter.DeactivateAllianceFinishRule("SurgingWaveFrothingSea");
                encounter.ExitLlymlaenCorridor();
            });
        AllianceFinishCastEnd(id + 0x60u, 1.6f, "Side", exit: ExitAllianceFinish("Strait"));
    }

    private void LlymlaenDeepDiveNormal(uint id, float delay)
        => AllianceFinishCast(id, delay, 5f, [34841u], "Stack",
            EnterAllianceFinish("DeepDiveNormal"), ExitAllianceFinish("DeepDiveNormal"));

    private void LlymlaenTorrentialTridents(uint id, float delay, bool longDelay)
    {
        AllianceFinishCast(id, delay, 4f, [34842u], enter: EnterAllianceFinish("TorrentialTridentAOE"));
        AllianceFinishCondition(id + 0x10u, 2.8f, "TorrentialTridentLanding",
            () => encounter.AllianceFinishCount("TorrentialTridentLanding") > 0,
            enter: EnterAllianceFinish("TorrentialTridentLanding"));
        AllianceFinishCondition(id + 0x20u, 5f, "TorrentialTridentLanding",
            () => encounter.AllianceFinishCount("TorrentialTridentLanding") > 5, "Raidwide x6",
            exit: ExitAllianceFinish("TorrentialTridentLanding"));
        AllianceFinishCondition(id + 0x30u, longDelay ? 4.1f : 2.1f, "TorrentialTridentAOE",
            () => encounter.LlymlaenTridentsCount > 0);
        AllianceFinishCondition(id + 0x40u, longDelay ? 10f : 8f, "TorrentialTridentAOE",
            () => encounter.AllianceFinishCount("TorrentialTridentAOE") > 0, "Explosions start");
        AllianceFinishCondition(id + 0x50u, 5f, "TorrentialTridentAOE",
            () => encounter.AllianceFinishCount("TorrentialTridentAOE") > 5, "Explosions end",
            exit: ExitAllianceFinish("TorrentialTridentAOE"));
    }

    private void LlymlaenStormySeas(uint id, float delay)
    {
        AllianceFinishCondition(id, delay, "Stormwhorl",
            () => encounter.Casts.Any(c => c.Rule.Component == "Stormwhorl"),
            enter: EnterAllianceFinish("Stormwhorl"));
        AllianceFinishCondition(id + 0x10u, 4f, "Stormwhorl",
            () => encounter.AllianceFinishCount("Stormwhorl") > 0, "Puddles",
            enter: EnterAllianceFinish("Stormwinds"));
        AllianceFinishCondition(id + 0x11u, 2f, "Stormwhorl",
            () => encounter.AllianceFinishCount("Stormwhorl") > 3);
        AllianceFinishCondition(id + 0x12u, 2f, "Stormwhorl",
            () => encounter.AllianceFinishCount("Stormwhorl") > 6,
            exit: ExitAllianceFinish("Stormwhorl"));
        AllianceFinishCondition(id + 0x20u, 1f, "Stormwinds",
            () => encounter.AllianceFinishCount("Stormwinds") > 0, "Spread",
            exit: ExitAllianceFinish("Stormwinds"));
    }

    private void LlymlaenDenizensOfTheDeep(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 4f, [34848u]);
        AllianceFinishCondition(id + 0x10u, 6.0f, "SerpentsTide",
            () => encounter.LlymlaenSerpentsCount > 0, enter: EnterAllianceFinish("SerpentsTide"));
        LlymlaenWindRose(id + 0x20u, 2f);
        AllianceFinishCondition(id + 0x30u, 0.2f, "SerpentsTide",
            () => encounter.LlymlaenSerpentsCount == 0, "Lines 1");
        AllianceFinishCondition(id + 0x100u, 3.1f, "SerpentsTide",
            () => encounter.LlymlaenSerpentsCount > 0);
        AllianceFinishCastStart(id + 0x110u, 7f, [34897u, 34898u]);
        AllianceFinishCondition(id + 0x120u, 1.2f, "SerpentsTide",
            () => encounter.LlymlaenSerpentsCount == 0, "Lines 2", enter: EnterAllianceFinish("Strait"));
        AllianceFinishCondition(id + 0x130u, 2.8f, "SerpentsTide",
            () => encounter.LlymlaenSerpentsCount > 0);
        AllianceFinishCastEnd(id + 0x140u, 2f, "Side", exit: ExitAllianceFinish("Strait"));
        AllianceFinishCondition(id + 0x150u, 6.2f, "SerpentsTide",
            () => encounter.LlymlaenSerpentsCount == 0, "Lines 3", exit: ExitAllianceFinish("SerpentsTide"));
        AllianceFinishCondition(id + 0x200u, 0.6f, "Maelstrom",
            () => encounter.Casts.Any(c => c.Rule.Component == "Maelstrom"), enter: EnterAllianceFinish("Maelstrom"));
        AllianceFinishCondition(id + 0x201u, 4f, "Maelstrom",
            () => encounter.AllianceFinishCount("Maelstrom") > 0, "Puddles", exit: ExitAllianceFinish("Maelstrom"));
    }

    private void LlymlaenGodsbane(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 5f, [34849u]);
        AllianceFinishCondition(id + 2u, 2f, "Godsbane",
            () => encounter.AllianceFinishCount("Godsbane") > 0, "Raidwide",
            EnterAllianceFinish("Godsbane"), ExitAllianceFinish("Godsbane"), ScriptTimelineHint.Raidwide);
    }

    private void LlymlaenNavigatorsTridentAdds(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 6.5f, [34830u], enter: EnterAllianceFinish("DireStraits"));
        AllianceFinishCondition(id + 0x10u, 1.0f, "DireStraits", () => encounter.AllianceFinishCount("DireStraits") > 0, "Side 1");
        AllianceFinishCondition(id + 0x11u, 1.8f, "DireStraits", () => encounter.AllianceFinishCount("DireStraits") > 1, "Side 2",
            exit: ExitAllianceFinish("DireStraits"));
        AllianceFinishCondition(id + 0x20u, 1.8f, "NavigatorsTridentAOE",
            () => encounter.Casts.Any(c => c.Rule.Component == "NavigatorsTridentAOE"),
            enter: EnterAllianceFinish("NavigatorsTridentAOE", "SurgingWaveFrothingSea"));
        AllianceFinishCondition(id + 0x21u, 7f, "NavigatorsTridentAOE",
            () => encounter.AllianceFinishCount("NavigatorsTridentAOE") > 0, "Knockback",
            enter: EnterAllianceFinish("SurgingWaveCorridor", "SerpentsTide", "NavigatorsTridentKnockback"),
            exit: ExitAllianceFinish("NavigatorsTridentKnockback", "NavigatorsTridentAOE"),
            hints: ScriptTimelineHint.Raidwide);
        AllianceFinishCondition(id + 0x30u, 1.2f, "SerpentsTide",
            () => encounter.LlymlaenSerpentsCount == 0, "Lines", exit: ExitAllianceFinish("SerpentsTide"));
    }

    private void LlymlaenSurgingWaveToTheLast(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 9f, [34834u], enter: () =>
        {
            encounter.ActivateAllianceFinishRule("SurgingWaveAOE");
            encounter.ActivateAllianceFinishRule("SurgingWaveShockwave");
            encounter.EnterLlymlaenCorridor();
        });
        AllianceFinishCondition(id + 0x10u, 1f, "SurgingWaveAOE", () => encounter.AllianceFinishCount("SurgingWaveAOE") > 0,
            exit: ExitAllianceFinish("SurgingWaveAOE"));
        AllianceFinishCondition(id + 0x11u, 0.2f, "SurgingWaveShockwave", () => encounter.AllianceFinishCount("SurgingWaveShockwave") > 0,
            "Knockback", exit: ExitAllianceFinish("SurgingWaveShockwave"));
        AllianceFinishCastStart(id + 0x20u, 3.0f, [34837u]);
        AllianceFinishCondition(id + 0x30u, 6.0f, "ToTheLast",
            () => encounter.AllianceFinishCount("ToTheLast") > 0, "Side 1", enter: EnterAllianceFinish("ToTheLast"));
        AllianceFinishCondition(id + 0x40u, 2.0f, "ToTheLast", () => encounter.AllianceFinishCount("ToTheLast") > 1, "Side 2");
        AllianceFinishCondition(id + 0x50u, 2.0f, "ToTheLast", () => encounter.AllianceFinishCount("ToTheLast") > 2, "Side 3",
            exit: ExitAllianceFinish("ToTheLast"));
        AllianceFinishCastStart(id + 0x60u, 1.4f, [34897u, 34898u]);
        AllianceFinishCondition(id + 0x70u, 4.0f, "SurgingWaveCorridor", () => encounter.LlymlaenCorridorDir == default,
            enter: EnterAllianceFinish("Strait"),
            exit: () =>
            {
                encounter.DeactivateAllianceFinishRule("SurgingWaveCorridor");
                encounter.DeactivateAllianceFinishRule("SurgingWaveFrothingSea");
                encounter.ExitLlymlaenCorridor();
            });
        AllianceFinishCastEnd(id + 0x80u, 2.0f, "Side", exit: ExitAllianceFinish("Strait"));
    }

    private void LlymlaenDeepDiveHardWater(uint id, float delay)
        => AllianceFinishCast(id, delay, 9f, [34868u], "Stack x3",
            EnterAllianceFinish("DeepDiveHardWater"), ExitAllianceFinish("DeepDiveHardWater"));

    private void LlymlaenStormySeasMaelstrom(uint id, float delay)
    {
        AllianceFinishCondition(id, delay, "Stormwhorl",
            () => encounter.Casts.Any(c => c.Rule.Component == "Stormwhorl"), enter: EnterAllianceFinish("Stormwhorl"));
        AllianceFinishCondition(id + 0x10u, 4f, "Stormwhorl",
            () => encounter.AllianceFinishCount("Stormwhorl") > 0, "Puddles", enter: EnterAllianceFinish("Stormwinds"));
        AllianceFinishCondition(id + 0x11u, 2f, "Stormwhorl",
            () => encounter.AllianceFinishCount("Stormwhorl") > 3, enter: EnterAllianceFinish("SerpentsTide"));
        AllianceFinishCondition(id + 0x12u, 2f, "Stormwhorl",
            () => encounter.AllianceFinishCount("Stormwhorl") > 6, exit: ExitAllianceFinish("Stormwhorl"));
        AllianceFinishCondition(id + 0x20u, 1f, "Stormwinds",
            () => encounter.AllianceFinishCount("Stormwinds") > 0, "Spread", exit: ExitAllianceFinish("Stormwinds"));
        AllianceFinishCondition(id + 0x30u, 4.4f, "SerpentsTide",
            () => encounter.LlymlaenSerpentsCount == 0, "Lines", exit: ExitAllianceFinish("SerpentsTide"));
        AllianceFinishCondition(id + 0x100u, 0.6f, "Maelstrom",
            () => encounter.Casts.Any(c => c.Rule.Component == "Maelstrom"), enter: EnterAllianceFinish("Maelstrom"));
        LlymlaenWindRoseSeafoamSpiral(id + 0x110u, 2.3f, () => encounter.DeactivateAllianceFinishRule("Maelstrom"));
    }

    // ========================== A33 Oschon ==========================
    private void BuildOschon()
    {
        if (encounter.AllianceFinishPhase == 0)
        {
            OschonP1SuddenDownpour(0u, 10.2f);
            OschonP1TrekShot(0x10000u, 4.4f);
            OschonP1Reproduce(0x20000u, 5.8f);
            OschonP1Reproduce(0x30000u, 2.4f);
            OschonP1FlintedFoehn(0x40000u, 2.3f);
            OschonP1SoaringMinuet(0x50000u, 1.4f);
            OschonP1Arrow(0x60000u, 3.2f);
            OschonP1Reproduce(0x70000u, 4.2f);
            OschonP1SuddenDownpour(0x80000u, 0.1f);
            OschonP1DownhillClimbingShot(0x90000u, 4.4f);
            OschonP1FlintedFoehn(0xA0000u, 3.2f);
            OschonP1TrekShot(0xB0000u, 1.3f);
            OschonP1SuddenDownpour(0xC0000u, 2.6f);
            OschonP1SuddenDownpour(0xD0000u, 1.1f);
            OschonP1Reproduce(0xE0000u, 7.4f);
            OschonP1SuddenDownpour(0xF0000u, 0.1f);
            OschonP1DownhillClimbingShot(0x100000u, 4.4f);
            OschonP1FlintedFoehn(0x110000u, 3.1f);
            OschonP1TrekShot(0x120000u, 1.4f);
            OschonP1SuddenDownpour(0x130000u, 2.6f);
            Add(0xFF0000u, 10f, "???", () => false);
            return;
        }
        const uint P2 = 0x01000000u;
        OschonP2LoftyPeaks(P2, 0f);
        OschonP2PitonPull(P2 + 0x10000u, 5.2f);
        OschonP2PitonPull(P2 + 0x20000u, 3.7f);
        OschonP2Altitude(P2 + 0x30000u, 5.7f);
        OschonP2FlintedFoehn(P2 + 0x40000u, 5.2f);
        OschonP2WanderingShot(P2 + 0x50000u, 3.3f);
        OschonP2WanderingShot(P2 + 0x60000u, 3.5f);
        OschonP2Arrow(P2 + 0x70000u, 3.5f);
        OschonP2ArrowTrail(P2 + 0x80000u, 5.2f);
        OschonP2WanderingVolley(P2 + 0x90000u, 6.7f);
        OschonP2FlintedFoehn(P2 + 0xA0000u, 5.7f);
        OschonP2Arrow(P2 + 0xB0000u, 1.1f);
        OschonP2Altitude(P2 + 0xC0000u, 2.2f);
        OschonP2SuddenDownpour(P2 + 0xD0000u, 7.2f);
        OschonP2SuddenDownpour(P2 + 0xE0000u, 5.1f);
        OschonP2ArrowTrail(P2 + 0xF0000u, 7.2f);
        Add(P2 + 0xFF0000u, 10f, "???", () => false);
    }

    private BozjaActor? OschonBossP1() => encounter.Primary;
    private BozjaActor? OschonBossP2() => encounter.OschonBossP2Actor;

    private void OschonP1SuddenDownpour(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 4f, [35225u], actorResolver: OschonBossP1);
        AllianceFinishCondition(id + 2u, 1f, "P1SuddenDownpour",
            () => encounter.AllianceFinishCount("P1SuddenDownpour") > 0, "Raidwide",
            EnterAllianceFinish("P1SuddenDownpour"), ExitAllianceFinish("P1SuddenDownpour"), ScriptTimelineHint.Raidwide);
    }

    private void OschonP1TrekShot(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 6f, [35213u, 35214u],
            enter: EnterAllianceFinish("P1TrekShotN", "P1TrekShotS"), actorResolver: OschonBossP1);
        AllianceFinishAdd(id + 2u, 3.5f, "Cone",
            () => encounter.AllianceFinishCount("P1TrekShotN") > 0 || encounter.AllianceFinishCount("P1TrekShotS") > 0, true,
            exit: ExitAllianceFinish("P1TrekShotN", "P1TrekShotS"));
    }

    private void OschonP1Reproduce(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 3f, [35209u], actorResolver: OschonBossP1);
        AllianceFinishCondition(id + 0x10u, 2.9f, "P1SwingingDraw",
            () => encounter.OschonSwingingCount > 0, enter: EnterAllianceFinish("P1SwingingDraw"));
        AllianceFinishCondition(id + 0x20u, 13.2f, "P1SwingingDraw",
            () => encounter.AllianceFinishCount("P1SwingingDraw") > 0, "Cone", exit: ExitAllianceFinish("P1SwingingDraw"));
    }

    private void OschonP1FlintedFoehn(uint id, float delay)
    {
        AllianceFinishCastStart(id, delay, [35235u], EnterAllianceFinish("P1FlintedFoehn"), OschonBossP1);
        AllianceFinishCastEnd(id + 1u, 4.5f, actorResolver: OschonBossP1);
        AllianceFinishCondition(id + 0x10u, 0.6f, "P1FlintedFoehn",
            () => encounter.AllianceFinishCount("P1FlintedFoehn") > 0, "Stack 1");
        AllianceFinishCondition(id + 0x20u, 5.3f, "P1FlintedFoehn",
            () => encounter.AllianceFinishCount("P1FlintedFoehn") > 5, "Stack 6", exit: ExitAllianceFinish("P1FlintedFoehn"));
    }

    private void OschonP1SoaringMinuet(uint id, float delay)
        => AllianceFinishCast(id, delay, 5f, [36110u], "Wide cone",
            EnterAllianceFinish("P1SoaringMinuet1"), ExitAllianceFinish("P1SoaringMinuet1"), actorResolver: OschonBossP1);

    private void OschonP1Arrow(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 4f, [35227u], enter: EnterAllianceFinish("P1Arrow"), actorResolver: OschonBossP1);
        AllianceFinishCondition(id + 2u, 1f, "P1Arrow",
            () => encounter.AllianceFinishCount("P1Arrow") > 0, "Tankbusters",
            exit: ExitAllianceFinish("P1Arrow"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void OschonP1DownhillClimbingShot(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 3f, [35231u], actorResolver: OschonBossP1);
        AllianceFinishCondition(id + 0x10u, 0.4f, "P1Downhill",
            () => encounter.Casts.Any(c => c.Rule.Component == "P1Downhill"), enter: EnterAllianceFinish("P1Downhill"));
        AllianceFinishCast(id + 0x20u, 1.7f, 5f, [35216u, 35217u, 35218u, 35219u], "Knockback",
            EnterAllianceFinish("P1ClimbingShot"), ExitAllianceFinish("P1ClimbingShot"), ScriptTimelineHint.Knockback,
            actorResolver: OschonBossP1);
        AllianceFinishCondition(id + 0x30u, 1.8f, "P1Downhill",
            () => encounter.AllianceFinishCount("P1Downhill") > 0, "Puddles", exit: ExitAllianceFinish("P1Downhill"));
        AllianceFinishCast(id + 0x100u, 1.3f, 5f, [35220u], "Wide cone",
            EnterAllianceFinish("P1SoaringMinuet2"), ExitAllianceFinish("P1SoaringMinuet2"), actorResolver: OschonBossP1);
    }

    private void OschonP2LoftyPeaks(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 5f, [35239u], "Boss disappears",
            hints: ScriptTimelineHint.DowntimeStart, actorResolver: OschonBossP1);
        AllianceFinishCondition(id + 0x10u, 1.1f, "P2MovingMountains",
            () => encounter.AllianceFinishCount("P2MovingMountains") > 0, "Raidwide 1",
            enter: EnterAllianceFinish("P2MovingMountains"), hints: ScriptTimelineHint.Raidwide);
        AllianceFinishCondition(id + 0x11u, 1.5f, "P2MovingMountains",
            () => encounter.AllianceFinishCount("P2MovingMountains") > 1, "Raidwide 2",
            hints: ScriptTimelineHint.Raidwide);
        AllianceFinishCondition(id + 0x12u, 1.5f, "P2MovingMountains",
            () => encounter.AllianceFinishCount("P2MovingMountains") > 2, "Raidwide 3",
            exit: ExitAllianceFinish("P2MovingMountains"), hints: ScriptTimelineHint.Raidwide);
        AllianceFinishCondition(id + 0x13u, 3.9f, "P2PeakPeril",
            () => encounter.AllianceFinishCount("P2PeakPeril") > 0, "Raidwide 4",
            enter: EnterAllianceFinish("P2PeakPeril"),
            exit: () =>
            {
                encounter.DeactivateAllianceFinishRule("P2PeakPeril");
                encounter.ShrinkOschonP2Arena();
            },
            hints: ScriptTimelineHint.Raidwide);
        AllianceFinishCondition(id + 0x20u, 15.7f, "P2Shockwave",
            () => encounter.AllianceFinishCount("P2Shockwave") > 0, "Raidwide 5",
            enter: EnterAllianceFinish("P2Shockwave"), exit: ExitAllianceFinish("P2Shockwave"), hints: ScriptTimelineHint.Raidwide);
        AllianceFinishAdd(id + 0x30u, 2f, "Boss appears",
            () => OschonBossP2() is { Actor.Targetable: true }, true, hints: ScriptTimelineHint.DowntimeEnd);
    }

    private void OschonP2PitonPull(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 8f, [35241u, 35242u], enter: EnterAllianceFinish("P2PitonPull"), actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 2u, 0.5f, "P2PitonPull",
            () => encounter.AllianceFinishCount("P2PitonPull") > 0, "Diagonal circles", exit: ExitAllianceFinish("P2PitonPull"));
    }

    private void OschonP2Altitude(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 6f, [35247u], enter: EnterAllianceFinish("P2Altitude"), actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 2u, 1f, "P2Altitude",
            () => encounter.AllianceFinishCount("P2Altitude") > 0, "Puddles", exit: ExitAllianceFinish("P2Altitude"));
    }

    private void OschonP2FlintedFoehn(uint id, float delay)
    {
        AllianceFinishCastStart(id, delay, [35236u], EnterAllianceFinish("P2FlintedFoehn"), OschonBossP2);
        AllianceFinishCastEnd(id + 1u, 4.5f, actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 0x10u, 0.6f, "P2FlintedFoehn",
            () => encounter.AllianceFinishCount("P2FlintedFoehn") > 0, "Stack 1");
        AllianceFinishCondition(id + 0x20u, 5.3f, "P2FlintedFoehn",
            () => encounter.AllianceFinishCount("P2FlintedFoehn") > 5, "Stack 6", exit: ExitAllianceFinish("P2FlintedFoehn"));
    }

    private void OschonP2WanderingShot(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 7f, [36086u, 36087u], enter: EnterAllianceFinish("P2WanderingShot"), actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 0x10u, 3.6f, "P2WanderingShot",
            () => encounter.AllianceFinishCount("P2WanderingShot") > 0, "N/S circle", exit: ExitAllianceFinish("P2WanderingShot"));
    }

    private void OschonP2Arrow(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 6f, [35228u], enter: EnterAllianceFinish("P2Arrow"), actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 2u, 1f, "P2Arrow",
            () => encounter.AllianceFinishCount("P2Arrow") > 0, "Tankbusters",
            exit: ExitAllianceFinish("P2Arrow"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void OschonP2ArrowTrail(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 3f, [35250u], actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 0x10u, 2.4f, "P2ArrowTrail",
            () => encounter.AllianceFinishCount("P2ArrowTrail") > 0, "Exaflares start", enter: EnterAllianceFinish("P2ArrowTrail"));
        AllianceFinishCondition(id + 0x20u, 5.7f, "P2DownhillArrowTrailDownhill",
            () => encounter.Casts.Any(c => c.Rule.Component == "P2DownhillArrowTrailDownhill"),
            enter: EnterAllianceFinish("P2DownhillArrowTrailDownhill"));
        AllianceFinishCondition(id + 0x21u, 3f, "P2DownhillArrowTrailDownhill",
            () => encounter.AllianceFinishCount("P2DownhillArrowTrailDownhill") > 0, "Puddles 1");
        AllianceFinishCondition(id + 0x30u, 1f, "P2DownhillArrowTrailDownhill",
            () => encounter.Casts.Any(c => c.Rule.Component == "P2DownhillArrowTrailDownhill"));
        AllianceFinishCondition(id + 0x31u, 3f, "P2DownhillArrowTrailDownhill",
            () => encounter.AllianceFinishCount("P2DownhillArrowTrailDownhill") > 3, "Puddles 2");
        AllianceFinishCondition(id + 0x40u, 1f, "P2DownhillArrowTrailDownhill",
            () => encounter.Casts.Any(c => c.Rule.Component == "P2DownhillArrowTrailDownhill"));
        AllianceFinishCastStart(id + 0x41u, 2.1f, [35241u, 35242u], actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 0x42u, 0.9f, "P2DownhillArrowTrailDownhill",
            () => encounter.AllianceFinishCount("P2DownhillArrowTrailDownhill") > 6, "Puddles 3",
            enter: EnterAllianceFinish("P2PitonPull"), exit: ExitAllianceFinish("P2DownhillArrowTrailDownhill"));
        AllianceFinishCondition(id + 0x43u, 0.8f, "P2ArrowTrail",
            () => encounter.AllianceFinishCount("P2ArrowTrail") >= 64, "Exaflares resolve",
            exit: ExitAllianceFinish("P2ArrowTrail"));
        AllianceFinishCastEnd(id + 0x44u, 6.2f, actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 0x45u, 0.5f, "P2PitonPull",
            () => encounter.AllianceFinishCount("P2PitonPull") > 0, "Diagonal circles", exit: ExitAllianceFinish("P2PitonPull"));
    }

    private void OschonP2WanderingVolley(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 3f, [35232u], actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 0x10u, 0.5f, "P2WanderingVolleyDownhill",
            () => encounter.Casts.Any(c => c.Rule.Component == "P2WanderingVolleyDownhill"),
            enter: EnterAllianceFinish("P2WanderingVolleyDownhill"));
        AllianceFinishCast(id + 0x20u, 2.7f, 10f, [35244u, 35245u], "Knockback sides",
            EnterAllianceFinish("P2WanderingVolleyKnockback", "P2WanderingVolleyAOE", "P2WanderingShot"),
            ExitAllianceFinish("P2WanderingVolleyKnockback", "P2WanderingVolleyAOE"),
            actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 0x30u, 1.3f, "P2WanderingVolleyDownhill",
            () => encounter.AllianceFinishCount("P2WanderingVolleyDownhill") > 0, "Puddles",
            exit: ExitAllianceFinish("P2WanderingVolleyDownhill"));
        AllianceFinishCastStart(id + 0x40u, 1.9f, [35241u, 35242u], actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 0x41u, 0.5f, "P2WanderingShot",
            () => encounter.AllianceFinishCount("P2WanderingShot") > 0, "N/S circle",
            enter: EnterAllianceFinish("P2PitonPull"), exit: ExitAllianceFinish("P2WanderingShot"));
        AllianceFinishCastEnd(id + 0x42u, 7.5f, actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 0x43u, 0.5f, "P2PitonPull",
            () => encounter.AllianceFinishCount("P2PitonPull") > 0, "Diagonal circles", exit: ExitAllianceFinish("P2PitonPull"));
    }

    private void OschonP2SuddenDownpour(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 4f, [35226u], actorResolver: OschonBossP2);
        AllianceFinishCondition(id + 2u, 1f, "P2SuddenDownpour",
            () => encounter.AllianceFinishCount("P2SuddenDownpour") > 0, "Raidwide",
            EnterAllianceFinish("P2SuddenDownpour"), ExitAllianceFinish("P2SuddenDownpour"), ScriptTimelineHint.Raidwide);
    }

    // ========================== A34 Eulogia ==========================
    private void BuildEulogia()
    {
        EulogiaDawnOfTime(0u, 9.5f);
        EulogiaQuintessence(0x10000u, 10f);
        EulogiaQuintessence(0x20000u, 18.3f);
        EulogiaSunbeam(0x30000u, 7.2f);
        EulogiaWhorl(0x40000u, 8.6f);
        EulogiaLovesLight(0x50000u, 3.2f);
        EulogiaSolarFans(0x60000u, 0.1f);
        EulogiaHydrostasis(0x70000u, 2.2f);
        EulogiaDestructiveBolt(0x80000u, 2.3f);
        EulogiaHieroglyphikaHand(0x90000u, 5.5f);
        EulogiaMatronsBreath(0xA0000u, 5.8f);
        EulogiaTorrentialTridents(0xB0000u, 1.5f);
        EulogiaDestructiveBolt(0xC0000u, 0.6f);
        EulogiaByregotsStrike(0xD0000u, 3.4f);
        EulogiaThousandfoldThrust(0xE0000u, 1.2f);
        EulogiaAsAboveSoBelow(0xF0000u, 5.8f);
        EulogiaEudaimonEorzea(0x100000u, 6.9f);
        EulogiaQuintessence(0x110000u, 17.7f);
        EulogiaSunbeam(0x120000u, 7.2f);
        EulogiaWhorl(0x130000u, 10.7f);
        EulogiaMechanicsInRandomOrder(0x140000u, 241.7f);
        EulogiaDawnOfTime(0x150000u, 0f);
        EulogiaQuintessence(0x160000u, 13.6f);
        EulogiaSunbeam(0x170000u, 7.2f);
        EulogiaWhorl(0x180000u, 8.6f);
        EulogiaMechanicsInRandomOrder(0x190000u, 241.7f);
        Add(0xFF0000u, 10f, "???", () => false);
    }

    private void EulogiaMechanicsInRandomOrder(uint id, float delay)
        => Add(id, delay, "Mechanics in random order", () => Elapsed >= delay, true,
            enter: EnterAllianceFinish("LovesLight", "SolarFans", "RadiantRhythm", "RadiantFlourish",
                "Hydrostasis", "DestructiveBolt", "Hieroglyphika", "HandOfTheDestroyer",
                "MatronsBreath", "TorrentialTrident", "ByregotStrikeJump", "ByregotStrikeKnockback",
                "ByregotStrikeCone", "ThousandfoldThrust", "AsAboveSoBelow", "ClimbingShot", "SoaringMinuet"));

    private void EulogiaDawnOfTime(uint id, float delay)
        => AllianceFinishCast(id, delay, 5f, [35331u], "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void EulogiaQuintessence(uint id, float delay)
    {
        AllianceFinishCastStart(id, delay, [35338u, 35341u, 35344u], EnterAllianceFinish("Quintessence"));
        AllianceFinishCastEnd(id + 1u, 7f);
        AllianceFinishCast(id + 0x10u, 0.2f, 7f, [35339u, 35342u, 35345u]);
        AllianceFinishCast(id + 0x20u, 0.2f, 7f, [35340u, 35343u, 35346u]);
        AllianceFinishCast(id + 0x30u, 0.2f, 4f, [35350u]);
        AllianceFinishCondition(id + 0x40u, 0.8f, "Quintessence", () => encounter.AllianceFinishCount("Quintessence") > 0, "Form 1");
        AllianceFinishCondition(id + 0x50u, 3.5f, "Quintessence", () => encounter.AllianceFinishCount("Quintessence") > 1, "Form 2");
        AllianceFinishCondition(id + 0x60u, 3.6f, "Quintessence", () => encounter.AllianceFinishCount("Quintessence") > 2, "Form 3",
            exit: ExitAllianceFinish("Quintessence"));
    }

    private void EulogiaSunbeam(uint id, float delay)
        => AllianceFinishCast(id, delay, 5f, [35328u], "Tankbusters",
            EnterAllianceFinish("Sunbeam"), ExitAllianceFinish("Sunbeam"), ScriptTimelineHint.Tankbuster);

    private void EulogiaWhorl(uint id, float delay)
        => AllianceFinishCast(id, delay, 7f, [35375u], "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void EulogiaLovesLight(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 4f, [35376u]);
        AllianceFinishCast(id + 0x10u, 5.1f, 3f, [35377u]);
        AllianceFinishCondition(id + 0x20u, 0.9f, "LovesLight",
            () => encounter.EulogiaLovesLightCount > 0, enter: EnterAllianceFinish("LovesLight"));
        AllianceFinishCondition(id + 0x30u, 10.3f, "LovesLight", () => encounter.AllianceFinishCount("LovesLight") >= 1, "Line 1");
        AllianceFinishCondition(id + 0x31u, 2f, "LovesLight", () => encounter.AllianceFinishCount("LovesLight") >= 2, "Line 2");
        AllianceFinishCondition(id + 0x32u, 2f, "LovesLight", () => encounter.AllianceFinishCount("LovesLight") >= 3, "Line 3");
        AllianceFinishCondition(id + 0x33u, 2f, "LovesLight", () => encounter.AllianceFinishCount("LovesLight") >= 4, "Line 4",
            exit: ExitAllianceFinish("LovesLight"));
    }

    private void EulogiaSolarFans(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 3f, [35387u], enter: EnterAllianceFinish("SolarFans", "RadiantRhythm", "RadiantFlourish"));
        AllianceFinishCondition(id + 2u, 1f, "SolarFans",
            () => encounter.AllianceFinishCount("SolarFans") > 0, "Charge", exit: ExitAllianceFinish("SolarFans"));
        AllianceFinishCondition(id + 0x10u, 2.8f, "RadiantRhythm", () => encounter.AllianceFinishCount("RadiantRhythm") > 0);
        AllianceFinishCondition(id + 0x20u, 2.1f, "RadiantRhythm", () => encounter.AllianceFinishCount("RadiantRhythm") > 2);
        AllianceFinishCondition(id + 0x30u, 2.1f, "RadiantRhythm", () => encounter.AllianceFinishCount("RadiantRhythm") > 4);
        AllianceFinishCondition(id + 0x40u, 2.1f, "RadiantRhythm", () => encounter.AllianceFinishCount("RadiantRhythm") > 6,
            exit: ExitAllianceFinish("RadiantRhythm"));
        AllianceFinishCast(id + 0x50u, 1.5f, 3f, [35392u], "Solar fans resolve", exit: ExitAllianceFinish("RadiantFlourish"));
    }

    private void EulogiaHydrostasis(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 4f, [35383u]);
        AllianceFinishCast(id + 0x10u, 2.1f, 6f, [35378u], enter: EnterAllianceFinish("Hydrostasis"));
        AllianceFinishCondition(id + 0x20u, 2.9f, "Hydrostasis", () => encounter.AllianceFinishCount("Hydrostasis") > 0, "Knockback 1",
            hints: ScriptTimelineHint.Knockback);
        AllianceFinishCondition(id + 0x21u, 3f, "Hydrostasis", () => encounter.AllianceFinishCount("Hydrostasis") > 1, "Knockback 2");
        AllianceFinishCondition(id + 0x22u, 3f, "Hydrostasis", () => encounter.AllianceFinishCount("Hydrostasis") > 2, "Knockback 3",
            exit: ExitAllianceFinish("Hydrostasis"));
    }

    private void EulogiaDestructiveBolt(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 6f, [36076u], enter: EnterAllianceFinish("DestructiveBolt"));
        AllianceFinishCondition(id + 2u, 1.1f, "DestructiveBolt",
            () => encounter.AllianceFinishCount("DestructiveBolt") > 0, "Stack", exit: ExitAllianceFinish("DestructiveBolt"));
    }

    private void EulogiaHieroglyphikaHand(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 5f, [35395u]);
        AllianceFinishCondition(id + 0x10u, 1f, "Hieroglyphika",
            () => encounter.EulogiaHieroglyphCount > 0, enter: EnterAllianceFinish("Hieroglyphika"));
        AllianceFinishCondition(id + 0x20u, 12.8f, "Hieroglyphika", () => encounter.EulogiaBindsAssigned, "Binds");
        AllianceFinishCastStart(id + 0x30u, 0.5f, [35399u, 35400u]);
        AllianceFinishCondition(id + 0x31u, 2.8f, "Hieroglyphika",
            () => encounter.AllianceFinishCount("Hieroglyphika") > 0, "Squares",
            enter: EnterAllianceFinish("HandOfTheDestroyer"), exit: ExitAllianceFinish("Hieroglyphika"));
        AllianceFinishCastEnd(id + 0x32u, 4.7f);
        AllianceFinishCondition(id + 0x33u, 0.5f, "HandOfTheDestroyer",
            () => encounter.AllianceFinishCount("HandOfTheDestroyer") != 0, "Half-arena cleave",
            exit: ExitAllianceFinish("HandOfTheDestroyer"));
    }

    private void EulogiaMatronsBreath(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 3f, [35403u], enter: EnterAllianceFinish("MatronsBreath"));
        AllianceFinishCondition(id + 0x10u, 15.1f, "MatronsBreath", () => encounter.AllianceFinishCount("MatronsBreath") >= 1, "Flower 1");
        AllianceFinishCondition(id + 0x11u, 3.5f, "MatronsBreath", () => encounter.AllianceFinishCount("MatronsBreath") >= 2, "Flower 2");
        AllianceFinishCondition(id + 0x12u, 3.5f, "MatronsBreath", () => encounter.AllianceFinishCount("MatronsBreath") >= 3, "Flower 3");
        AllianceFinishCondition(id + 0x13u, 3.5f, "MatronsBreath", () => encounter.AllianceFinishCount("MatronsBreath") >= 4, "Flower 4",
            exit: ExitAllianceFinish("MatronsBreath"));
    }

    private void EulogiaTorrentialTridents(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 2f, [35406u]);
        AllianceFinishCondition(id + 0x10u, 0.9f, "TorrentialTrident",
            () => encounter.EulogiaTridentsCount > 0, enter: EnterAllianceFinish("TorrentialTrident"));
        AllianceFinishCondition(id + 0x20u, 5.5f, "TorrentialTrident",
            () => encounter.EulogiaTridentsCount > 5, "Raidwide x6");
        AllianceFinishCondition(id + 0x30u, 8.1f, "TorrentialTrident",
            () => encounter.AllianceFinishCount("TorrentialTrident") > 0, "Explosions start");
        AllianceFinishCondition(id + 0x40u, 5f, "TorrentialTrident",
            () => encounter.AllianceFinishCount("TorrentialTrident") > 5, "Explosions end",
            exit: ExitAllianceFinish("TorrentialTrident"));
    }

    private void EulogiaByregotsStrike(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 6f, [35410u], "Jump",
            EnterAllianceFinish("ByregotStrikeJump", "ByregotStrikeKnockback", "ByregotStrikeCone"),
            ExitAllianceFinish("ByregotStrikeJump"));
        AllianceFinishCondition(id + 2u, 0.7f, "ByregotStrikeKnockback",
            () => encounter.AllianceFinishCount("ByregotStrikeKnockback") > 0, "Knockback + cones",
            exit: ExitAllianceFinish("ByregotStrikeKnockback", "ByregotStrikeCone"));
    }

    private void EulogiaThousandfoldThrust(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 5f, [35415u, 35416u], enter: EnterAllianceFinish("ThousandfoldThrust"));
        AllianceFinishCondition(id + 0x10u, 1.3f, "ThousandfoldThrust",
            () => encounter.AllianceFinishCount("ThousandfoldThrust") > 0, "Half-room cleave start");
        AllianceFinishCondition(id + 0x20u, 4.3f, "ThousandfoldThrust",
            () => encounter.AllianceFinishCount("ThousandfoldThrust") > 4, "Half-room cleave resolve",
            exit: ExitAllianceFinish("ThousandfoldThrust"));
    }

    private void EulogiaAsAboveSoBelow(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 5f, [35419u, 35420u]);
        AllianceFinishCast(id + 0x10u, 4.1f, 8f, [36106u, 36107u],
            enter: EnterAllianceFinish("AsAboveSoBelow", "ClimbingShot"));
        AllianceFinishCondition(id + 0x20u, 0.2f, "ClimbingShot",
            () => encounter.AllianceFinishCount("ClimbingShot") > 0, "Knockback",
            exit: ExitAllianceFinish("ClimbingShot"), hints: ScriptTimelineHint.Knockback);
        AllianceFinishCondition(id + 0x30u, 0.8f, "AsAboveSoBelow",
            () => encounter.AllianceFinishCount("AsAboveSoBelow") > 0, "Exaflare start");
        AllianceFinishCast(id + 0x40u, 2.3f, 7f, [35433u], "Wide cleave",
            EnterAllianceFinish("SoaringMinuet"), ExitAllianceFinish("SoaringMinuet", "AsAboveSoBelow"));
    }

    private void EulogiaEudaimonEorzea(uint id, float delay)
    {
        AllianceFinishCast(id, delay, 22.2f, [35372u]);
        AllianceFinishCondition(id + 0x10u, 2.7f, "EudaimonEorzea",
            () => encounter.AllianceFinishCount("EudaimonEorzea") > 0, "Raidwide x13",
            EnterAllianceFinish("EudaimonEorzea"), ExitAllianceFinish("EudaimonEorzea"), ScriptTimelineHint.Raidwide);
    }

    // ========================== A33 RedGirl ==========================
    private void BuildRedGirl()
    {
        if (encounter.AllianceFinishPhase == 0)
        {
            Add(0u, float.MaxValue, "???", () => false,
                enter: EnterAllianceFinish("ArenaChanges", "WipeBlackWhite", "CrueltyP1", "PointBlackWhite",
                    "ShockWhiteBaitSlow", "ShockWhiteBaitFast", "ShockBlackBait", "SublimeTranscendence",
                    "GenerateBarrier1", "GenerateBarrier2", "ShockWhiteBlack", "ManipulateEnergy", "DiffuseEnergy"));
            return;
        }
        if (encounter.AllianceFinishPhase == 1)
        {
            Add(1u, float.MaxValue, "???", () => false,
                enter: EnterAllianceFinish("IntermissionArena", "IntermissionAIModule",
                    "WaveWhite", "WaveBlack", "BigExplosion"));
            return;
        }
        Add(2u, float.MaxValue, "???", () => false,
            enter: EnterAllianceFinish("ArenaChanges", "WipeBlackWhite", "ShockBlackBait", "ShockWhiteBaitSlow",
                "PointBlackWhite", "CrueltyP2", "Explosion", "GenerateBarrier2", "GenerateBarrier3",
                "GenerateBarrier4", "ManipulateEnergy", "DiffuseEnergy", "ChildsPlay"));
    }
}
