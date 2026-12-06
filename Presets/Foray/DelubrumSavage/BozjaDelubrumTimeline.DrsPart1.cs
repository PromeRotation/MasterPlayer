using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterDrsPart1(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.ActivateDrsPart1Rule(name);
    };

    private Action ExitDrsPart1(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.DeactivateDrsPart1Rule(name);
    };

    private void DrsCondition(uint id, float expected, string component, Func<bool> ready,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, float maxOverdue = 1f)
        => Add(id, expected, name, () => !encounter.DrsPart1Has(component) || ready(), true,
            enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);

    private void DrsCast(uint id, float delay, float duration, uint[] actions, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        Add(id, delay, "", () => encounter.Primary is { Destroyed: false, Cast: not null }, actions: actions,
            hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1, duration, name, () => encounter.Primary is not { Destroyed: false, Cast: not null }, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void DrsCastStart(uint id, float delay, uint[] actions, Action? enter = null, Action? exit = null, string name = "")
        => Add(id, delay, name, () => encounter.Primary is { Destroyed: false, Cast: not null }, actions: actions, enter: enter, exit: exit,
            hints: ScriptTimelineHint.BossCastStart);

    private void DrsCastEnd(uint id, float duration, string name = "", Action? enter = null, Action? exit = null,
        ScriptTimelineHint hints = default)
        => Add(id, duration, name, () => encounter.Primary is not { Destroyed: false, Cast: not null }, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);

    // ========================== DRS1 TrinitySeeker ==========================
    private void BuildDrs1()
    {
        if (encounter.DrsPart1Phase == 0)
        {
            encounter.ActivateDrsPart1Rule("ArenaChange");
            Drs1VerdantTempest(0u, 6.1f);
            Drs1MercyFourfoldSeasonsOfMercy(0x10000u, 4.9f);
            Drs1VerdantTempest(0x20000u, 2.3f);
            Drs1MercifulArc(0x30000u, 10f);
            Add(0x40000u, 10f, "Next phase", () => false);
        }
        else if (encounter.DrsPart1Phase == 1)
        {
            Drs1VerdantPathSword(0u, 0f);
            Drs1BalefulOnslaughtDouble(0x10000u, 4.2f);
            Drs1BurningChainsBalefulBlade(0x20000u, 13.4f);
            Drs1BalefulFirestormBalefulBlade(0x30000u, 2.3f);
            Drs1VerdantTempest(0x40000u, 4.1f);
            Add(0x50000u, 5.5f, "Next phase", () => false);
        }
        else if (encounter.DrsPart1Phase == 2)
        {
            Drs1VerdantPathFist(0u, 0f);
            Drs1IronRoseIronSplitter(0x10000u, 5.4f);
            Drs1IronSplitterDeadIronIronRose(0x20000u, 5.5f);
            Drs1VerdantTempest(0x30000u, 6.1f);
            Add(0x40000u, 5.5f, "Next phase", () => false);
        }
        else
        {
            Drs1VerdantPathKatana(0u, 0f);
            Drs1BalefulFirestormMercyFourfoldSeasonsOfMercy(0x10000u, 7.5f);
            Drs1VerdantTempest(0x20000u, 8.4f, true);
            Drs1MercifulArc(0x30000u, 5.4f);
            Drs1MercyFourfoldIronSplitter(0x40000u, 4.5f);
            Drs1SeasonsOfMercyIronSplitterIronRose(0x50000u, 4.7f);
            Drs1VerdantTempest(0x60000u, 5.2f);

            Drs1VerdantPathSword(0x70000u, 9.5f);
            Drs1BalefulBladeMercyFourfold(0x80000u, 4.4f);
            Drs1VerdantTempest(0x90000u, 8.5f, true);
            Drs1IronSplitterBalefulBlade(0xA0000u, 2.8f);
            Drs1BurningChainsMercyFourfoldBalefulBlade(0xB0000u, 6.5f);
            Add(0xFF0000u, 100f, "???", () => false);
        }
    }

    private void Drs1VerdantTempest(uint id, float delay, bool withChains = false)
    {
        DrsCastStart(id, delay, [23251u], enter: withChains ? EnterDrsPart1("BurningChains") : null);
        DrsCastEnd(id + 1u, 5f, enter: EnterDrsPart1("VerdantTempest"));
        DrsCondition(id + 2u, 0.7f, "VerdantTempest",
            () => encounter.DrsPart1Count("VerdantTempest") > 0,
            withChains ? "Chains + Raidwide" : "Raidwide",
            exit: () =>
            {
                encounter.DeactivateDrsPart1Rule("VerdantTempest");
                if (withChains) encounter.DeactivateDrsPart1Rule("BurningChains");
            },
            hints: ScriptTimelineHint.Raidwide);
    }

    private void Drs1VerdantPathKatana(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23191u], enter: EnterDrsPart1("ActOfMercy"));
        DrsCondition(id + 2u, 4.6f, "ActOfMercy", () => encounter.DrsPart1Count("ActOfMercy") > 0, "Cross aoe",
            exit: ExitDrsPart1("ActOfMercy"));
    }

    private void Drs1MercyFourfoldHints(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23393u], enter: EnterDrsPart1("MercyFourfold"));
        DrsCast(id + 0x10u, 0.2f, 3f, [23394u]);
        DrsCast(id + 0x20u, 0.2f, 3f, [23395u]);
        DrsCast(id + 0x30u, 0.2f, 3f, [23396u]);
    }

    private void Drs1MercyFourfoldResolve(uint id, float delay, bool activateSeasons, Action? finalExit = null)
    {
        DrsCondition(id, delay, "MercyFourfold", () => encounter.DrsPart1Count("MercyFourfold") >= 1, "Mercy 1");
        DrsCondition(id + 0x10u, 1.9f, "MercyFourfold", () => encounter.DrsPart1Count("MercyFourfold") >= 2, "Mercy 2");
        DrsCondition(id + 0x20u, 1.9f, "MercyFourfold", () => encounter.DrsPart1Count("MercyFourfold") >= 3, "Mercy 3",
            enter: activateSeasons ? EnterDrsPart1("MercifulMoon") : null);
        DrsCondition(id + 0x30u, 1.9f, "MercyFourfold", () => encounter.DrsPart1Count("MercyFourfold") >= 4, "Mercy 4",
            enter: activateSeasons ? EnterDrsPart1("MercifulBreeze", "MercifulBlooms") : null,
            exit: () =>
            {
                encounter.DeactivateDrsPart1Rule("MercyFourfold");
                finalExit?.Invoke();
            });
    }

    private void Drs1MercyFourfold(uint id, float delay, bool activateSeasons, Action? finalExit = null)
    {
        Drs1MercyFourfoldHints(id, delay);
        DrsCast(id + 0x100u, 0.2f, 2f, [23224u]);
        Drs1MercyFourfoldResolve(id + 0x200u, 0.2f, activateSeasons, finalExit);
    }

    private void Drs1SeasonsOfMercy(uint id, float delay)
    {
        DrsCondition(id, delay, "MercifulBreeze", () => encounter.DrsPart1Count("MercifulBreeze") > 0, "Crisscross 1");
        DrsCondition(id + 0x10u, 1.5f, "MercifulMoon", () => encounter.DrsPart1Count("MercifulMoon") > 0, "Gaze",
            exit: ExitDrsPart1("MercifulMoon"));
        DrsCondition(id + 0x20u, 0.1f, "MercifulBreeze", () => encounter.Casts.Any(c => c.Rule.Component == "MercifulBreeze"));
        DrsCondition(id + 0x30u, 2.5f, "MercifulBreeze", () => !encounter.Casts.Any(c => c.Rule.Component == "MercifulBreeze"), "Crisscross 2",
            exit: ExitDrsPart1("MercifulBreeze"));
        DrsCondition(id + 0x40u, 3.4f, "MercifulBlooms", () => encounter.DrsPart1Count("MercifulBlooms") > 0, "Bloom",
            exit: ExitDrsPart1("MercifulBlooms"));
    }

    private void Drs1MercyFourfoldSeasonsOfMercy(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23258u]);
        Drs1MercyFourfold(id + 0x1000u, 5.2f, true);
        Drs1SeasonsOfMercy(id + 0x2000u, 1.4f);
    }

    private void Drs1MercifulArc(uint id, float delay)
    {
        DrsCondition(id, delay, "MercifulArc", () => encounter.Drs1HasMercifulArcBait,
            enter: EnterDrsPart1("MercifulArc"));
        DrsCondition(id + 1u, 5.1f, "MercifulArc", () => encounter.DrsPart1Count("MercifulArc") > 0, "Cleave",
            exit: ExitDrsPart1("MercifulArc"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void Drs1VerdantPathSword(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23192u], enter: EnterDrsPart1("BalefulSwathe"));
        DrsCondition(id + 2u, 4.6f, "BalefulSwathe", () => encounter.DrsPart1Count("BalefulSwathe") > 0, "Side aoes",
            exit: ExitDrsPart1("BalefulSwathe"));
    }

    private void Drs1BalefulOnslaughtDouble(uint id, float delay)
    {
        DrsCast(id, delay, 4f, [23690u], enter: EnterDrsPart1("BalefulOnslaught1"));
        DrsCondition(id + 2u, 0.2f, "BalefulOnslaught1", () => encounter.DrsPart1Count("BalefulOnslaught1") > 0, "Tankbuster (shared/invuln)",
            exit: ExitDrsPart1("BalefulOnslaught1"), hints: ScriptTimelineHint.Tankbuster);
        DrsCast(id + 0x10u, 3.2f, 4f, [23229u]);
        DrsCast(id + 0x20u, 2.2f, 4f, [23690u], enter: EnterDrsPart1("BalefulOnslaught2"));
        DrsCondition(id + 0x22u, 0.2f, "BalefulOnslaught2", () => encounter.DrsPart1Count("BalefulOnslaught2") > 0, "Tankbuster (solo)",
            exit: ExitDrsPart1("BalefulOnslaught2"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void Drs1BalefulBladeCastStart(uint id, float delay, Action? enter = null)
        => Add(id, delay, "", () => encounter.Primary?.Cast?.ActionId is 23230u or 23231u, true,
            enter: enter, hints: ScriptTimelineHint.BossCastStart, maxOverdue: 10000f);

    private void Drs1BurningChainsBalefulBlade(uint id, float delay)
    {
        Drs1BalefulBladeCastStart(id, delay, EnterDrsPart1("BurningChains"));
        DrsCastEnd(id + 1u, 8f, "Chains + Knockback",
            enter: EnterDrsPart1("BalefulBlade"),
            exit: ExitDrsPart1("BalefulBlade", "BurningChains"));
    }

    private void Drs1BalefulFirestormBalefulBlade(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23258u]);
        Drs1BalefulBladeCastStart(id + 0x10u, 13.5f, EnterDrsPart1("BalefulFirestorm"));
        DrsCastEnd(id + 0x11u, 8f, "Dashes + Knockback",
            enter: EnterDrsPart1("BalefulBlade"),
            exit: ExitDrsPart1("BalefulBlade", "BalefulFirestorm"));
    }

    private void Drs1VerdantPathFist(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23193u], enter: EnterDrsPart1("IronImpact"));
        DrsCondition(id + 2u, 4.8f, "IronImpact", () => encounter.DrsPart1Count("IronImpact") > 0, "Line stack",
            exit: ExitDrsPart1("IronImpact"));
    }

    private void Drs1IronRoseIronSplitter(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23258u]);
        DrsCondition(id + 0x10u, 9.4f, "IronRose", () => encounter.Casts.Any(c => c.Rule.Component == "IronRose"),
            enter: EnterDrsPart1("IronRose"));
        DrsCondition(id + 0x11u, 3.5f, "IronRose", () => encounter.DrsPart1Count("IronRose") > 0, "Line AOEs",
            exit: ExitDrsPart1("IronRose"));
        DrsCast(id + 0x20u, 0.8f, 5f, [23232u], "Tiles/sands",
            enter: EnterDrsPart1("IronSplitter"), exit: ExitDrsPart1("IronSplitter"));
    }

    private void Drs1IronSplitterDeadIronIronRose(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23258u]);
        DrsCast(id + 0x100u, 6f, 5f, [23232u], "Tiles/sands",
            enter: EnterDrsPart1("IronSplitter", "DeadIron"), exit: ExitDrsPart1("IronSplitter"));
        DrsCondition(id + 0x110u, 2.8f, "DeadIron", () => encounter.DrsPart1Count("DeadIron") > 0, "Earthshakers 1",
            exit: ExitDrsPart1("DeadIron"));
        DrsCastStart(id + 0x200u, 4.2f, [23232u], enter: EnterDrsPart1("DeadIron"));
        DrsCondition(id + 0x201u, 3.2f, "DeadIron", () => encounter.DrsPart1Count("DeadIron") > 0, "Earthshakers 2",
            enter: EnterDrsPart1("IronSplitter"), exit: ExitDrsPart1("DeadIron"));
        DrsCastEnd(id + 0x202u, 1.8f, "Tiles/sands", exit: ExitDrsPart1("IronSplitter"));
        DrsCondition(id + 0x300u, 1.4f, "IronRose", () => encounter.Casts.Any(c => c.Rule.Component == "IronRose"),
            enter: EnterDrsPart1("IronRose"));
        DrsCondition(id + 0x301u, 3.6f, "IronRose", () => !encounter.Casts.Any(c => c.Rule.Component == "IronRose"), "Line AOEs",
            exit: ExitDrsPart1("IronRose"));
    }

    private void Drs1BalefulFirestormMercyFourfoldSeasonsOfMercy(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23258u], exit: EnterDrsPart1("BalefulFirestorm"));
        Drs1MercyFourfold(id + 0x1000u, 11.4f, true, ExitDrsPart1("BalefulFirestorm"));
        Drs1SeasonsOfMercy(id + 0x2000u, 1.4f);
    }

    private void Drs1MercyFourfoldIronSplitter(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23258u], exit: EnterDrsPart1("IronSplitter"));
        Drs1MercyFourfoldHints(id + 0x100u, 4.2f);
        DrsCastStart(id + 0x200u, 0.2f, [23224u]);
        DrsCondition(id + 0x210u, 0.5f, "IronSplitter", () => encounter.DrsPart1Count("IronSplitter") > 0, "Tiles/sands 1",
            exit: ExitDrsPart1("IronSplitter"), maxOverdue: 2f);
        DrsCastEnd(id + 0x220u, 1.5f, exit: EnterDrsPart1("IronSplitter"));
        Drs1MercyFourfoldResolve(id + 0x300u, 0.2f, false);
        DrsCondition(id + 0x400u, 1.5f, "IronSplitter", () => encounter.DrsPart1Count("IronSplitter") > 0, "Tiles/sands 2",
            exit: ExitDrsPart1("IronSplitter"), maxOverdue: 2f);
    }

    private void Drs1SeasonsOfMercyIronSplitterIronRose(uint id, float delay)
    {
        DrsCastStart(id, delay, [23239u], enter: EnterDrsPart1("IronSplitter"));
        DrsCondition(id + 0x10u, 4f, "IronSplitter", () => encounter.DrsPart1Count("IronSplitter") > 0, "Tiles/sands",
            exit: ExitDrsPart1("IronSplitter"), maxOverdue: 2f);
        DrsCastEnd(id + 0x20u, 1f, exit: EnterDrsPart1("MercifulMoon"));
        DrsCondition(id + 0x30u, 2f, "MercifulBreeze", () => encounter.Casts.Any(c => c.Rule.Component == "MercifulBreeze"),
            enter: EnterDrsPart1("MercifulBreeze"));
        DrsCondition(id + 0x40u, 2.5f, "MercifulBreeze", () => !encounter.Casts.Any(c => c.Rule.Component == "MercifulBreeze"), "Crisscross 1",
            enter: EnterDrsPart1("MercifulBlooms"), exit: ExitDrsPart1("MercifulBreeze"));
        DrsCondition(id + 0x50u, 1.5f, "MercifulMoon", () => encounter.DrsPart1Count("MercifulMoon") > 0, "Gaze",
            exit: ExitDrsPart1("MercifulMoon"));
        DrsCondition(id + 0x60u, 0.1f, "MercifulBreeze", () => encounter.Casts.Any(c => c.Rule.Component == "MercifulBreeze"),
            enter: EnterDrsPart1("MercifulBreeze"));
        DrsCondition(id + 0x70u, 2.5f, "MercifulBreeze", () => !encounter.Casts.Any(c => c.Rule.Component == "MercifulBreeze"), "Crisscross 2",
            enter: EnterDrsPart1("IronRose"), exit: ExitDrsPart1("MercifulBreeze"));
        DrsCondition(id + 0x80u, 2f, "IronRose", () => encounter.DrsPart1Count("IronRose") > 0, "Line AOEs",
            exit: ExitDrsPart1("IronRose"));
        DrsCondition(id + 0x90u, 1.3f, "MercifulBlooms", () => encounter.DrsPart1Count("MercifulBlooms") > 0, "Bloom",
            exit: ExitDrsPart1("MercifulBlooms"));
    }

    private void Drs1BalefulBladeMercyFourfold(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23258u]);
        Drs1BalefulBladeCastStart(id + 0x10u, 13.4f, EnterDrsPart1("MercyFourfold"));
        DrsCastEnd(id + 0x11u, 8f, "Knockback", enter: EnterDrsPart1("BalefulBlade"), exit: ExitDrsPart1("BalefulBlade"));
        Drs1MercyFourfoldResolve(id + 0x100u, 3.9f, false);
    }

    private void Drs1IronSplitterBalefulBlade(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23258u]);
        Drs1BalefulBladeCastStart(id + 0x10u, 12.5f, EnterDrsPart1("IronSplitter"));
        DrsCondition(id + 0x20u, 4.2f, "IronSplitter", () => encounter.DrsPart1Count("IronSplitter") > 0, "Tiles/sands",
            enter: EnterDrsPart1("BalefulBlade"), exit: ExitDrsPart1("IronSplitter"), maxOverdue: 2f);
        DrsCastEnd(id + 0x30u, 3.8f, "Knockback", exit: ExitDrsPart1("BalefulBlade"));
    }

    private void Drs1BurningChainsMercyFourfoldBalefulBlade(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [23258u]);
        DrsCondition(id + 0x10u, 9.3f, "MercyFourfold", () => encounter.Drs1MercyCount > 0,
            enter: EnterDrsPart1("MercyFourfold"));
        Drs1BalefulBladeCastStart(id + 0x20u, 20f, EnterDrsPart1("BurningChains"));
        DrsCastEnd(id + 0x21u, 8f, "Chains + Mercies + Knockback ...",
            enter: EnterDrsPart1("BalefulBlade"),
            exit: ExitDrsPart1("BurningChains", "MercyFourfold", "BalefulBlade"));
    }

    // ========================== DRS2 StygimolochWarrior ==========================
    private void BuildDrs2()
    {
        encounter.ActivateDrsPart1Rule("Devour");
        Drs2SurgeOfVigor(0u, 8.2f);
        Drs2UnrelentingCharge(0x10000u, 9.2f);
        Drs2Entrapment(0x20000u, 9f);
        Drs2ViciousSwipeCrazedRampage(0x30000u, 1.1f);
        Drs2FocusedTremorForcefulStrike(0x40000u, 8.2f);
        Drs2InescapableEntrapment1(0x50000u, 11.5f);
        Drs2SurgeOfVigor(0x60000u, 9.4f);
        Drs2FocusedTremorFlailingStrike(0x70000u, 11.2f);
        Drs2InescapableEntrapment2(0x80000u, 9.8f);
        Drs2FocusedTremorCoerceForcefulStrike(0x90000u, 9.7f);
        Drs2SurgeOfVigor(0xA0000u, 10.2f);
        Drs2UnrelentingCharge(0xB0000u, 11.2f);
        Drs2ViciousSwipeCrazedRampage(0xC0000u, 1.6f);
        Drs2SunsIre(0xD0000u, 9.5f);
        Add(0xFF0000u, 600f, "???", () => false);
    }

    private void Drs2SurgeOfVigor(uint id, float delay)
    {
        Add(id, delay, "", () => encounter.Primary?.Cast?.ActionId == 22422u, true,
            hints: ScriptTimelineHint.BossCastStart, maxOverdue: 100f);
        DrsCastEnd(id + 1u, 3f, "Damage up");
    }

    private void Drs2UnrelentingCharge(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22425u], enter: EnterDrsPart1("UnrelentingCharge"));
        DrsCondition(id + 0x10u, 0.3f, "UnrelentingCharge", () => encounter.DrsPart1Count("UnrelentingCharge") >= 1, "Knockback 1");
        DrsCondition(id + 0x11u, 1.6f, "UnrelentingCharge", () => encounter.DrsPart1Count("UnrelentingCharge") >= 2, "Knockback 2");
        DrsCondition(id + 0x12u, 1.6f, "UnrelentingCharge", () => encounter.DrsPart1Count("UnrelentingCharge") >= 3, "Knockback 3",
            exit: ExitDrsPart1("UnrelentingCharge"));
    }

    private void Drs2Entrapment(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22397u], enter: EnterDrsPart1("EntrapmentAttract"));
        DrsCondition(id + 0x10u, 0.8f, "EntrapmentAttract", () => encounter.DrsPart1Count("EntrapmentAttract") > 0, "Traps",
            exit: ExitDrsPart1("EntrapmentAttract"));
        DrsCast(id + 0x20u, 1.3f, 20f, [22399u], "Traps deadline",
            enter: EnterDrsPart1("LethalBlow", "EntrapmentNormal"),
            exit: ExitDrsPart1("LethalBlow"));
        DrsCondition(id + 0x30u, 1f, "EntrapmentNormal", () => encounter.DrsPart1Count("EntrapmentNormal") >= 16, "Traps resolve",
            exit: ExitDrsPart1("EntrapmentNormal"));
    }

    private void Drs2InescapableEntrapment1(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22400u], "Traps", enter: EnterDrsPart1("EntrapmentInescapable"));
        DrsCast(id + 0x10u, 8.2f, 13f, [22401u, 22405u], "Traps resolve (ice/mini)",
            exit: ExitDrsPart1("EntrapmentInescapable"));
    }

    private void Drs2InescapableEntrapment2(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22400u], "Traps", enter: EnterDrsPart1("EntrapmentInescapable"));
        DrsCast(id + 0x10u, 3.2f, 13f, [22401u, 22405u], "Traps resolve (ice/mini)");
        Add(id + 0x100u, 6.6f, "", () => encounter.Primary?.Cast?.ActionId == 22403u, true,
            hints: ScriptTimelineHint.BossCastStart, maxOverdue: 100f);
        DrsCastEnd(id + 0x101u, 10f, "Traps resolve (toad)");
        DrsCast(id + 0x110u, 0.3f, 8f, [22410u], "Remove toad", exit: ExitDrsPart1("EntrapmentInescapable"));
        DrsCondition(id + 0x120u, 0.5f, "LeapingSpark", () => encounter.DrsPart1Count("LeapingSpark") >= 1,
            enter: EnterDrsPart1("LeapingSpark"), hints: ScriptTimelineHint.Raidwide);
        DrsCondition(id + 0x121u, 1.1f, "LeapingSpark", () => encounter.DrsPart1Count("LeapingSpark") >= 2,
            hints: ScriptTimelineHint.Raidwide);
        DrsCondition(id + 0x122u, 1.1f, "LeapingSpark", () => encounter.DrsPart1Count("LeapingSpark") >= 3, "Raidwide x3",
            exit: ExitDrsPart1("LeapingSpark"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Drs2ViciousSwipeCrazedRampage(uint id, float delay)
    {
        DrsCast(id, delay, 4f, [22423u], "Out",
            enter: EnterDrsPart1("ViciousSwipe", "CrazedRampage"), exit: ExitDrsPart1("ViciousSwipe"));
        DrsCondition(id + 0x10u, 2f, "CrazedRampage", () => encounter.DrsPart1Count("CrazedRampage") > 0, "Knockback",
            exit: ExitDrsPart1("CrazedRampage"));
    }

    private void Drs2FocusedTremorForcefulStrike(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22414u]);
        DrsCondition(id + 0x10u, 0.8f, "FocusedTremorLarge", () => encounter.Casts.Any(c => c.Rule.Component == "FocusedTremorLarge"),
            enter: EnterDrsPart1("FocusedTremorLarge"));
        DrsCastStart(id + 0x20u, 2.7f, [22418u]);
        DrsCondition(id + 0x30u, 5.2f, "FocusedTremorLarge", () => encounter.DrsPart1Count("FocusedTremorLarge") >= 1, "Tile 1");
        DrsCondition(id + 0x31u, 2f, "FocusedTremorLarge", () => encounter.DrsPart1Count("FocusedTremorLarge") >= 2, "Tile 2");
        DrsCondition(id + 0x32u, 2f, "FocusedTremorLarge", () => encounter.DrsPart1Count("FocusedTremorLarge") >= 3, "Tile 3");
        DrsCondition(id + 0x33u, 2f, "FocusedTremorLarge", () => encounter.DrsPart1Count("FocusedTremorLarge") >= 4, "Tile 4",
            enter: EnterDrsPart1("ForcefulStrike"), exit: ExitDrsPart1("FocusedTremorLarge"));
        DrsCastEnd(id + 0x40u, 3.8f, "Cleave", exit: ExitDrsPart1("ForcefulStrike"));
    }

    private void Drs2FocusedTremorFlailingStrike(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22414u]);
        DrsCondition(id + 0x10u, 0.8f, "FocusedTremorSmall", () => encounter.Casts.Any(c => c.Rule.Component == "FocusedTremorSmall"),
            enter: EnterDrsPart1("FocusedTremorSmall"));
        DrsCondition(id + 0x20u, 4.7f, "FlailingStrikeBait", () => encounter.Drs2HasFlailingBait,
            enter: EnterDrsPart1("FlailingStrikeBait"));
        DrsCastStart(id + 0x30u, 6.1f, [22412u], exit: ExitDrsPart1("FlailingStrikeBait"), name: "Cone bait");
        DrsCastEnd(id + 0x31u, 3f, "Cone 1",
            enter: () =>
            {
                encounter.ActivateDrsPart1Rule("FlailingStrike");
                encounter.ActivateDrs2SmallTremors();
            });
        DrsCondition(id + 0x40u, 1.2f, "FocusedTremorSmall", () => encounter.DrsPart1Count("FocusedTremorSmall") >= 1, "Tile 1");
        DrsCondition(id + 0x100u, 7.5f, "FlailingStrike", () => encounter.DrsPart1Count("FlailingStrike") >= 6, "Cone 6",
            exit: ExitDrsPart1("FlailingStrike"));
        Drs2ViciousSwipeCrazedRampage(id + 0x200u, 0.8f);
        DrsCondition(id + 0x300u, 0.7f, "FocusedTremorSmall", () => encounter.DrsPart1Count("FocusedTremorSmall") >= 16, "Tiles resolve",
            exit: ExitDrsPart1("FocusedTremorSmall"));
    }

    private void Drs2FocusedTremorCoerceForcefulStrike(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22420u], enter: EnterDrsPart1("Coerce"));
        Drs2SurgeOfVigor(id + 0x10u, 3.2f);
        DrsCast(id + 0x100u, 9.2f, 3f, [22414u]);
        DrsCondition(id + 0x110u, 0.8f, "FocusedTremorLarge", () => encounter.Casts.Any(c => c.Rule.Component == "FocusedTremorLarge"),
            enter: EnterDrsPart1("FocusedTremorLarge"));
        DrsCastStart(id + 0x120u, 2.7f, [22418u]);
        DrsCondition(id + 0x130u, 5.2f, "FocusedTremorLarge", () => encounter.DrsPart1Count("FocusedTremorLarge") >= 1, "Tile 1");
        DrsCondition(id + 0x131u, 1.6f, "Coerce", () => encounter.Drs2ActiveForcedMarches > 0, "Forced march");
        DrsCondition(id + 0x132u, 0.4f, "FocusedTremorLarge", () => encounter.DrsPart1Count("FocusedTremorLarge") >= 2, "Tile 2");
        DrsCondition(id + 0x133u, 2f, "FocusedTremorLarge", () => encounter.DrsPart1Count("FocusedTremorLarge") >= 3, "Tile 3");
        DrsCondition(id + 0x134u, 2f, "FocusedTremorLarge", () => encounter.DrsPart1Count("FocusedTremorLarge") >= 4, "Tile 4",
            enter: EnterDrsPart1("ForcefulStrike"), exit: ExitDrsPart1("FocusedTremorLarge", "Coerce"));
        DrsCastEnd(id + 0x140u, 3.8f, "Cleave", exit: ExitDrsPart1("ForcefulStrike"));
    }

    private void Drs2SunsIre(uint id, float delay)
    {
        DrsCast(id, delay, 12f, [22394u]);
        Add(id + 0x10u, 0.7f, "Enrage", () => false);
    }

    // ========================== DRS7 StygimolochLord ==========================
    private void BuildDrs7()
    {
        if (encounter.DrsPart1Phase == 0)
        {
            encounter.ActivateDrsPart1Rule("RapidBoltsAOE");
            Drs7FoeSplitter(0u, 8.2f);
            Drs7ViciousSwipe(0x10000u, 8.2f);
            Drs7Whack(0x20000u, 2.4f);
            Drs7ThousandTonzeSwing(0x30000u, 4.7f);
            Add(0xFF0000u, 100f, "???", () => false);
        }
        else if (encounter.DrsPart1Phase == 1)
        {
            encounter.ActivateDrsPart1Rule("Border");
            Drs7MemoryOfTheLabyrinth(0u, 2f);
            Drs7LabyrinthineFateFatefulWords(0x10000u, 24.4f);
            Drs7DevastatingBolt(0x20000u, 2.6f);
            Drs7RendingBolt(0x30000u, 2.8f);
            Drs7LabyrinthineFateDevastatingBoltRendingBoltFatefulWords(0x40000u, 7.3f);
            Drs7RendingBoltDevastatingBolt(0x50000u, 4.6f);
            Drs7LabyrinthineFateDevastatingBoltRendingBoltFatefulWords(0x60000u, 7.3f);
            Drs7RendingBoltDevastatingBolt(0x70000u, 4.6f);
            Drs7LabyrinthineFateDevastatingBoltRendingBoltFatefulWords(0x80000u, 7.3f);
            Drs7RendingBoltDevastatingBolt(0x90000u, 4.6f);
            Add(0xFF0000u, 100f, "???", () => false);
        }
        else
        {
            encounter.ActivateDrsPart1Rule("RapidBoltsAOE");
            Drs7ThunderousDischarge(0u, 8.1f);
            Drs7RapidBolts(0x10000u, 9.4f);
            Drs7ThousandTonzeSwing(0x20000u, 6.1f);
            Drs7RapidBolts(0x30000u, 6.1f);
            Drs7RapidBolts(0x40000u, 2.1f);
            Drs7CrushingHoof(0x50000u, 2.1f);
            Drs7Whack(0x60000u, 2.3f);
            Drs7FoeSplitter(0x70000u, 11.8f);
            Drs7ViciousSwipe(0x80000u, 5.2f);
            Drs7Whack(0x90000u, 2.3f);
            Add(0xFF0000u, 100f, "???", () => false);
        }
    }

    private void Drs7FoeSplitter(uint id, float delay)
    {
        DrsCast(id, delay, 5f, [22487u], "Tankbuster",
            enter: EnterDrsPart1("FoeSplitter"), exit: ExitDrsPart1("FoeSplitter"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void Drs7ViciousSwipe(uint id, float delay)
    {
        DrsCondition(id, delay, "ViciousSwipe", () => encounter.DrsPart1Count("ViciousSwipe") > 0, "Knockback",
            enter: EnterDrsPart1("ViciousSwipe"), exit: ExitDrsPart1("ViciousSwipe"));
    }

    private void Drs7ThunderousDischarge(uint id, float delay)
    {
        DrsCast(id, delay, 5f, [22482u]);
        DrsCondition(id + 2u, 0.7f, "ThunderousDischarge", () => encounter.DrsPart1Count("ThunderousDischarge") > 0, "Raidwide",
            enter: EnterDrsPart1("ThunderousDischarge"), exit: ExitDrsPart1("ThunderousDischarge"));
    }

    private void Drs7RapidBolts(uint id, float delay)
    {
        DrsCastStart(id, delay, [22477u], enter: EnterDrsPart1("RapidBoltsBait"));
        DrsCastEnd(id + 1u, 5f, "Baited puddles", exit: ExitDrsPart1("RapidBoltsBait"));
    }

    private void Drs7ThousandTonzeSwing(uint id, float delay)
    {
        DrsCast(id, delay, 6f, [22488u], "Center aoe",
            enter: EnterDrsPart1("ThousandTonzeSwing"), exit: ExitDrsPart1("ThousandTonzeSwing"));
    }

    private void Drs7CrushingHoof(uint id, float delay)
    {
        DrsCast(id, delay, 5f, [22485u], enter: EnterDrsPart1("CrushingHoof"));
        DrsCondition(id + 2u, 1f, "CrushingHoof", () => encounter.DrsPart1Count("CrushingHoof") > 0, "Baited proximity",
            exit: ExitDrsPart1("CrushingHoof"));
    }

    private void Drs7Whack(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22479u], "Cone 1", enter: EnterDrsPart1("Whack"));
        DrsCondition(id + 2u, 2f, "Whack", () => encounter.DrsPart1Count("Whack") >= 2, "Cone 2");
        DrsCondition(id + 3u, 2f, "Whack", () => encounter.DrsPart1Count("Whack") >= 3, "Cone 3",
            exit: ExitDrsPart1("Whack"));
    }

    private void Drs7MemoryOfTheLabyrinth(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22467u]);
        Add(id + 0x10u, 0.9f, "Adds appear", () => encounter.Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x30B3u && a.Actor.Targetable), true);
    }

    private void Drs7FatefulWords(uint id, float delay, Action? extraExit = null)
    {
        DrsCast(id, delay, 5f, [22473u], enter: EnterDrsPart1("FatefulWords"));
        DrsCondition(id + 2u, 0.5f, "FatefulWords", () => encounter.DrsPart1Count("FatefulWords") > 0, "Knockback/attract",
            exit: () =>
            {
                encounter.DeactivateDrsPart1Rule("FatefulWords");
                extraExit?.Invoke();
            });
    }

    private void Drs7LabyrinthineFateFatefulWords(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22471u]);
        Drs7FatefulWords(id + 0x10u, 3.3f);
    }

    private void Drs7DevastatingBolt(uint id, float delay, Action? extraExit = null)
    {
        DrsCast(id, delay, 3f, [22468u]);
        DrsCondition(id + 0x10u, 4.5f, "DevastatingBoltInner", () => encounter.DrsPart1Count("DevastatingBoltInner") > 0, "Alcoves",
            enter: EnterDrsPart1("DevastatingBoltOuter", "DevastatingBoltInner"),
            exit: () =>
            {
                encounter.DeactivateDrsPart1Rule("DevastatingBoltOuter");
                encounter.DeactivateDrsPart1Rule("DevastatingBoltInner");
                extraExit?.Invoke();
            });
    }

    private void Drs7RendingBolt(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22475u], "Puddles first", enter: EnterDrsPart1("Electrocution"));
        DrsCondition(id + 0x10u, 4f, "Electrocution", () => !encounter.Casts.Any(c => c.Rule.Component == "Electrocution"), "Puddles last",
            exit: ExitDrsPart1("Electrocution"));
    }

    private void Drs7LabyrinthineFateDevastatingBoltRendingBoltFatefulWords(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22471u]);
        Drs7DevastatingBolt(id + 0x100u, 3.3f);
        DrsCast(id + 0x200u, 2.8f, 3f, [22475u], "Puddles first", enter: EnterDrsPart1("Electrocution"));
        Drs7FatefulWords(id + 0x210u, 3.3f, ExitDrsPart1("Electrocution"));
    }

    private void Drs7RendingBoltDevastatingBolt(uint id, float delay)
    {
        DrsCast(id, delay, 3f, [22475u], "Puddles first", enter: EnterDrsPart1("Electrocution"));
        Drs7DevastatingBolt(id + 0x100u, 1.3f, ExitDrsPart1("Electrocution"));
    }
}
