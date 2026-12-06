using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterC01Amt(params string[] names) => () =>
    {
        foreach (var name in names) encounter.ActivateC01AmtRule(name);
    };

    private Action ExitC01Amt(params string[] names) => () =>
    {
        foreach (var name in names) encounter.DeactivateC01AmtRule(name);
    };

    private void C01AmtCondition(uint id, float expected, string component, Func<bool> ready, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, float maxOverdue = 1f)
        => Add(id, expected, name, () => !encounter.C01AmtHas(component) || ready(), true,
            enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);

    private void C01AmtCast(uint id, float delay, float duration, uint[] actions,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        Add(id, delay, "", () => encounter.Primary?.Actor.Cast != null, actions: actions,
            hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    // ─── C011 Darya the Sea Maid ──────────────────────────────────────────────

    private void BuildC011Darya()
    {
        DaryaFamiliarCall(0u, 7.1f);
        DaryaAlluringOrder1(0x200u, 6.3f);
        DaryaCeaselessCurrent(0x300u, 7.4f);
        DaryaAlluringOrder2(0x400u, 7.0f);
        DaryaAquaSpear1(0x500u, 5.9f);
        DaryaSunkenTreasure1(0x700u, 5.2f);
        DaryaEnrage(0x1000u, 1f);
    }

    private void DaryaFamiliarCall(uint id, float delay)
    {
        C01AmtCast(id, delay, 5f, [45870u], "Raidwide",
            enter: EnterC01Amt("PiercingPlunge"), exit: ExitC01Amt("PiercingPlunge"));
        C01AmtCast(id + 0x10u, 10.4f, 3f, [45771u], "Adds spawn",
            enter: EnterC01Amt("EchoedSerenade"));
        C01AmtCast(id + 0x50u, 5.1f, 8.5f, [45773u], "",
            enter: EnterC01Amt("Hydrobullet"));
        C01AmtCondition(id + 0x60u, 3.6f, "EchoedSerenade", () => encounter.C01AmtCount("EchoedSerenade") > 0, "First add");
        C01AmtCondition(id + 0x70u, 3.1f, "EchoedSerenade", () => encounter.C01AmtCount("EchoedSerenade") > 1, "Second add");
        C01AmtCondition(id + 0x80u, 0.1f, "Hydrobullet", () => encounter.DaryaHydrobulletFinishedSpreads > 0, "Spreads");
        C01AmtCondition(id + 0x90u, 3.0f, "EchoedSerenade", () => encounter.C01AmtCount("EchoedSerenade") > 2, "Third add");
        C01AmtCondition(id + 0x100u, 3.2f, "EchoedSerenade", () => encounter.C01AmtCount("EchoedSerenade") > 3, "Fourth add",
            exit: ExitC01Amt("EchoedSerenade"));
        C01AmtCondition(id + 0x110u, 0.2f, "Hydrobullet", () => encounter.DaryaHydrobulletFinishedSpreads > 4, "Spreads",
            enter: EnterC01Amt("SurgingCurrent"),
            exit: ExitC01Amt("Hydrobullet"));
        C01AmtCondition(id + 0x120u, 8.0f, "SurgingCurrent", () => encounter.C01AmtCount("SurgingCurrent") >= 4, "SurgingCurrent",
            exit: ExitC01Amt("SurgingCurrent"));
    }

    private void DaryaAlluringOrder1(uint id, float delay)
    {
        C01AmtCast(id, delay, 4f, [45861u], "Raidwide",
            enter: () =>
            {
                encounter.ActivateC01AmtRule("AlluringOrder");
                encounter.ActivateC01AmtRule("AlluringOrderForcedMarch");
                encounter.ActivateC01AmtRule("Tidalspout");
            },
            exit: ExitC01Amt("AlluringOrder"));
        C01AmtCast(id + 0x10u, 5.4f, 4f, [45845u], "SwimmingInTheAir",
            enter: EnterC01Amt("SwimmingInTheAir"));
        C01AmtCondition(id + 0x20u, 7.0f, "SwimmingInTheAir", () => encounter.DaryaSwimmingActiveAoes >= 7, "Puddles Spawn");
        C01AmtCondition(id + 0x30u, 2.7f, "AlluringOrderForcedMarch", () => encounter.DaryaActiveForcedMarches > 0, "Controlled Walk");
        C01AmtCondition(id + 0x40u, 3.9f, "SwimmingInTheAir", () => encounter.C01AmtCount("SwimmingInTheAir") > 0, "Puddles + Stack Resolve",
            exit: ExitC01Amt("SwimmingInTheAir", "Tidalspout", "AlluringOrderForcedMarch"));
    }

    private void DaryaCeaselessCurrent(uint id, float delay)
    {
        C01AmtCast(id + 0x10u, delay, 4f, [45862u], "CeaselessCurrent",
            enter: EnterC01Amt("CeaselessCurrent", "SurgingCurrent2", "CrossCurrent"));
        C01AmtCondition(id + 0x20u, 8.1f, "CeaselessCurrent", () => encounter.C01AmtCount("CeaselessCurrent") > 0, "Exaflares start");
        C01AmtCondition(id + 0x30u, 8.3f, "CeaselessCurrent", () => encounter.C01AmtCount("CeaselessCurrent") >= 10, "Exaflares end",
            exit: ExitC01Amt("CeaselessCurrent", "SurgingCurrent2", "CrossCurrent"));
    }

    private void DaryaAlluringOrder2(uint id, float delay)
    {
        C01AmtCast(id, delay, 5f, [45870u], "Raidwide",
            enter: EnterC01Amt("PiercingPlunge"), exit: ExitC01Amt("PiercingPlunge"));
        C01AmtCast(id + 0x10u, 7.2f, 4f, [45861u], "Raidwide",
            enter: () =>
            {
                encounter.ActivateC01AmtRule("AlluringOrder");
                encounter.ActivateC01AmtRule("AlluringOrderForcedMarch");
                encounter.ActivateC01AmtRule("Tidalspout");
            },
            exit: ExitC01Amt("AlluringOrder"));
        C01AmtCast(id + 0x20u, 5.2f, 3f, [45849u], "Spawns Spheres/Donuts",
            enter: EnterC01Amt("SunkenTreasure", "SurgingCurrent2"));
        C01AmtCondition(id + 0x30u, 13f, "AlluringOrderForcedMarch", () => encounter.DaryaActiveForcedMarches > 0, "Controlled Walk");
        C01AmtCondition(id + 0x40u, 4.0f, "Tidalspout", () => !encounter.DaryaTidalspoutActive, "Sphere Shatter + Stack Resolves",
            exit: ExitC01Amt("AlluringOrderForcedMarch", "Tidalspout"));
        C01AmtCondition(id + 0x50u, 3.4f, "SurgingCurrent2", () => encounter.C01AmtCount("SurgingCurrent2") >= 4, "2nd SurgingCurrent Resolves",
            exit: ExitC01Amt("SurgingCurrent2"));
        C01AmtCondition(id + 0x60u, 3.4f, "SunkenTreasure", () => encounter.C01AmtCount("SunkenTreasure") >= 6, "2nd Sphere Shatter",
            exit: ExitC01Amt("SunkenTreasure"));
    }

    private void DaryaAquaSpear1(uint id, float delay)
    {
        C01AmtCast(id, delay, 3f, [45852u], "Aqua Spear",
            enter: EnterC01Amt("AquaSpear"));
        C01AmtCondition(id + 0x10u, 6.8f, "AquaSpear", () => encounter.C01AmtCount("AquaSpear") >= 4, "Spreads resolve");
        C01AmtCast(id + 0x20u, 4.7f, 3f, [45771u], "Adds spawn",
            enter: EnterC01Amt("EchoedSerenade2", "AquaBall", "CrossCurrent"));
        C01AmtCast(id + 0x30u, 5.1f, 8.5f, [45773u]);
        C01AmtCondition(id + 0x40u, 3.6f, "EchoedSerenade2", () => encounter.C01AmtCount("EchoedSerenade2") > 0, "First add");
        C01AmtCondition(id + 0x50u, 3.1f, "EchoedSerenade2", () => encounter.C01AmtCount("EchoedSerenade2") > 1, "Second add");
        C01AmtCondition(id + 0x60u, 3.1f, "EchoedSerenade2", () => encounter.C01AmtCount("EchoedSerenade2") > 2, "Third add");
        C01AmtCondition(id + 0x70u, 3.1f, "EchoedSerenade2", () => encounter.C01AmtCount("EchoedSerenade2") > 3, "Fourth add");
        C01AmtCast(id + 0x100u, 13.9f, 3f, [45771u], "Adds spawn",
            exit: ExitC01Amt("AquaBall", "CrossCurrent"));
        C01AmtCast(id + 0x110u, 6.2f, 4.0f, [45844u]);
        C01AmtCondition(id + 0x120u, 3.5f, "EchoedSerenade2", () => encounter.C01AmtCount("EchoedSerenade2") > 0, "First add");
        C01AmtCondition(id + 0x130u, 3.1f, "EchoedSerenade2", () => encounter.C01AmtCount("EchoedSerenade2") > 1, "Second add");
        C01AmtCondition(id + 0x140u, 3.1f, "EchoedSerenade2", () => encounter.C01AmtCount("EchoedSerenade2") > 2, "Third add");
        C01AmtCondition(id + 0x150u, 3.1f, "EchoedSerenade2", () => encounter.C01AmtCount("EchoedSerenade2") > 3, "Fourth add",
            exit: () =>
            {
                encounter.ActivateC01AmtRule("SurgingCurrent");
                encounter.DeactivateC01AmtRule("EchoedSerenade2");
            });
        C01AmtCondition(id + 0x160u, 5.9f, "SurgingCurrent", () => encounter.C01AmtCount("SurgingCurrent") >= 4, "SurgingCurrent",
            exit: ExitC01Amt("SurgingCurrent", "AquaSpear"));
    }

    private void DaryaSunkenTreasure1(uint id, float delay)
    {
        C01AmtCast(id, delay, 4f, [45856u], "Sea Shackles",
            enter: EnterC01Amt("SeaShackles", "HydrobulletStack"));
        C01AmtCast(id + 0x10u, 3.2f, 3f, [45849u], "Spawns Spheres/Donuts",
            enter: EnterC01Amt("SunkenTreasure2"));
        C01AmtCast(id + 0x20u, 8.2f, 1.9f, [45867u], "",
            enter: EnterC01Amt("AquaBall"));
        C01AmtCondition(id + 0x30u, 1.1f, "AquaBall", () => encounter.C01AmtCasters("AquaBall") > 0, "1st Aqua Ball Baits");
        C01AmtCondition(id + 0x40u, 2.0f, "AquaBall", () => encounter.C01AmtCasters("AquaBall") >= 8, "2nd Aqua Ball Baits");
        C01AmtCondition(id + 0x50u, 2.5f, "AquaBall",
            () => encounter.C01AmtCasters("AquaBall") >= 8 && encounter.C01AmtCount("AquaBall") >= 4,
            "3rd Aqua Ball Baits + 1st Spheres/Donuts resolve",
            exit: ExitC01Amt("HydrobulletStack"));
        C01AmtCondition(id + 0x60u, 6.8f, "SunkenTreasure2", () => encounter.C01AmtCount("SunkenTreasure2") >= 8,
            "2nd Sphere Shatter + Tethers resolve",
            exit: ExitC01Amt("SunkenTreasure2", "AquaBall", "SeaShackles"));
    }

    private void DaryaEnrage(uint id, float delay)
    {
        C01AmtCast(id, delay, 5f, [45870u], "Raidwide",
            enter: EnterC01Amt("PiercingPlunge"), exit: ExitC01Amt("PiercingPlunge"));
        C01AmtCast(id, 9.1f, 10f, [45872u], "Enrage");
    }

    // ─── C013 Pari of Plenty ──────────────────────────────────────────────────

    private void BuildC013Pari()
    {
        PariFireFlight(0u, 8.1f);
        PariWheelOfFableFlight(0x100u, 12.7f);
        PariFireFlightFourLongNight(0x200u, 7.0f);
        PariParisCurse(0x300u, 9.3f);
        PariSpurningFlames(0x400u, 8.4f);
        PariDoubling(0x500u, 7.2f);
        Add(0xFF0000u, 10000f, "???", () => false);
    }

    private void PariFireFlight(uint id, float delay)
    {
        C01AmtCast(id, delay, 5f, [45517u], "Raidwide",
            enter: EnterC01Amt("HeatBurst"), exit: ExitC01Amt("HeatBurst"));
        C01AmtCast(id + 0x10u, 10.1f, 10.0f, [45436u, 45437u, 45434u, 45435u], "Fireflight",
            enter: EnterC01Amt("Fireflight", "FireflightStackSpread"));
        C01AmtCondition(id + 0x20u, 2.6f, "Fireflight", () => encounter.C01AmtCount("Fireflight") > 0, "Cleave 1");
        C01AmtCondition(id + 0x30u, 2.1f, "Fireflight", () => encounter.C01AmtCount("Fireflight") > 1, "Cleave 2");
        C01AmtCondition(id + 0x40u, 2.0f, "Fireflight", () => encounter.C01AmtCount("Fireflight") > 2, "Cleave 3",
            enter: EnterC01Amt("SunCirclet"),
            exit: ExitC01Amt("Fireflight"));
        C01AmtCast(id + 0x50u, 1.7f, 2.0f, [45448u], "SunCirclet",
            exit: ExitC01Amt("SunCirclet"));
        C01AmtCondition(id + 0x60u, 1.1f, "FireflightStackSpread", () => !encounter.PariFireflightStackSpreadActive, "Spread/Stack",
            enter: EnterC01Amt("WheelOfFableFlight"),
            exit: ExitC01Amt("FireflightStackSpread"));
    }

    private void PariWheelOfFableFlight(uint id, float delay)
    {
        C01AmtCast(id, delay, 11.0f, [45479u, 45478u], "WheelOfFableFlight",
            enter: EnterC01Amt("WheelofFableFlightStackSpread"));
        C01AmtCondition(id + 0x10u, 0.3f, "WheelOfFableFlight", () => encounter.C01AmtCount("WheelOfFableFlight") > 0, "Cleaves");
        C01AmtCondition(id + 0x20u, 0.5f, "WheelofFableFlightStackSpread", () => Elapsed >= 0.5f && !encounter.PariWheelStackSpreadActive, "Spread/Stack",
            exit: ExitC01Amt("WheelOfFableFlight", "WheelofFableFlightStackSpread"));
        C01AmtCast(id + 0x30u, 4.4f, 5.0f, [45519u], "Tankbuster",
            enter: EnterC01Amt("FireOfVictory"), exit: ExitC01Amt("FireOfVictory"));
    }

    private void PariFireFlightFourLongNight(uint id, float delay)
    {
        C01AmtCast(id, delay, 17.0f, [45468u, 45467u], "FireFlightFourLongNight",
            enter: EnterC01Amt("FireFlightFourLongNight", "WitchHunt", "WitchHuntStack"));
        C01AmtCondition(id + 0x10u, 2.1f, "FireFlightFourLongNight", () => encounter.C01AmtCount("FireFlightFourLongNight") > 0, "Bait 1");
        C01AmtCondition(id + 0x20u, 3.0f, "FireFlightFourLongNight", () => encounter.C01AmtCount("FireFlightFourLongNight") > 1, "Bait 2");
        C01AmtCondition(id + 0x30u, 3.0f, "FireFlightFourLongNight", () => encounter.C01AmtCount("FireFlightFourLongNight") > 2, "Bait 3");
        C01AmtCondition(id + 0x40u, 3.0f, "FireFlightFourLongNight", () => encounter.C01AmtCount("FireFlightFourLongNight") > 3, "Bait 4",
            exit: ExitC01Amt("FireFlightFourLongNight", "WitchHunt", "WitchHuntStack"));
    }

    private void PariParisCurse(uint id, float delay)
    {
        C01AmtCast(id, delay, 5f, [45551u], "Pari's Curse",
            enter: EnterC01Amt("ParisCurse", "Fableflight"));
        C01AmtCondition(id + 0x10u, 32.0f, "ParisCurse", () => encounter.C01AmtCount("ParisCurse") > 0, "Spread/Stack Resolve",
            exit: ExitC01Amt("ParisCurse"));
    }

    private void PariSpurningFlames(uint id, float delay)
    {
        C01AmtCast(id, delay, 7f, [45482u], "Spurning Flames",
            enter: EnterC01Amt("SpurningFlames"),
            exit: () =>
            {
                encounter.DeactivateC01AmtRule("SpurningFlames");
                encounter.ActivateC01AmtRule("ImpassionedSparks");
                encounter.ActivateC01AmtRule("BurningPillar");
            });
        C01AmtCondition(id + 0x10u, 20.0f, "BurningPillar", () => encounter.C01AmtCount("BurningPillar") > 0, "Baits 1");
        C01AmtCondition(id + 0x20u, 5.0f, "BurningPillar", () => encounter.C01AmtCount("BurningPillar") > 2, "Baits 2");
        C01AmtCondition(id + 0x30u, 5.0f, "BurningPillar", () => encounter.C01AmtCount("BurningPillar") > 4, "Baits 3");
        C01AmtCondition(id + 0x40u, 5.0f, "BurningPillar", () => encounter.C01AmtCount("BurningPillar") > 6, "Baits 4",
            enter: EnterC01Amt("BurningPillarSpreads", "FireChains"));
        C01AmtCondition(id + 0x50u, 3.7f, "FireChains", () => encounter.PariFireChainsAssigned, "Chains");
        C01AmtCast(id + 0x60u, 5.6f, 6.0f, [45491u], "Raidwide",
            enter: EnterC01Amt("ScouringScorn"),
            exit: ExitC01Amt("ScouringScorn", "ImpassionedSparks", "BurningPillar", "FireChains"));
    }

    private void PariDoubling(uint id, float delay)
    {
        C01AmtCast(id, delay, 3f, [47041u], "Doubling",
            enter: EnterC01Amt("Doubling"));
        C01AmtCondition(id + 0x10u, 14.2f, "Doubling", () => encounter.C01AmtCount("Doubling") > 0, "1st Towers");
        C01AmtCondition(id + 0x20u, 7.0f, "Doubling", () => encounter.C01AmtCount("Doubling") > 4, "2nd Towers",
            enter: EnterC01Amt("RedCrystals", "KindleFlameStackIcon"),
            exit: ExitC01Amt("Doubling"));
        C01AmtCondition(id + 0x30u, 11.7f, "RedCrystals", () => encounter.C01AmtCount("RedCrystals") > 0, "Stacks + Crystals resolve",
            exit: ExitC01Amt("RedCrystals", "KindleFlameStackIcon"));
        C01AmtCast(id + 0x40u, 5.0f, 17.5f, [47032u, 47031u], "CharmedFlightFourNights",
            enter: EnterC01Amt("CharmedFlightFourNights", "RedCrystals2"));
    }
}
