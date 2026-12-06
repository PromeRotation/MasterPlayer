using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterC01Ass(params string[] names) => () =>
    {
        foreach (var name in names) encounter.ActivateC01AssRule(name);
    };

    private Action ExitC01Ass(params string[] names) => () =>
    {
        foreach (var name in names) encounter.DeactivateC01AssRule(name);
    };

    private void C01AssCondition(uint id, float expected, string component, Func<bool> ready, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, float maxOverdue = 1f)
        => Add(id, expected, name, () => !encounter.C01AssHas(component) || ready(), true,
            enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);

    private void C01AssCast(uint id, float delay, float duration, uint[] actions,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        Add(id, delay, "", () => encounter.Primary?.Actor.Cast != null, actions: actions,
            hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    // ─── C011 Silkie ──────────────────────────────────────────────────────────

    private void BuildC011Silkie()
    {
        var s = encounter.IsC01AssSavage;
        SilkieFizzlingSuds(0u, 8.2f, s);
        SilkieDustBluster(0x10000u, 5.2f, s);
        SilkieSqueakyCleanSlipperySoap(0x20000u, 2.3f, s);
        SilkieTotalWash(0x30000u, 6.2f, s);
        SilkieTethers1(0x40000u, 2.1f, s);
        SilkieSudsSlipperySoap(0x50000u, 2.1f, s, longCharge: true);
        SilkieTotalWash(0x60000u, 9.6f, s);
        SilkieEasternEwers(0x70000u, 2.1f, s);
        SilkieChillingCarpetSlippery(0x80000u, 4.2f, s);
        SilkieBracingSoaping(0x90000u, 9.5f, s);
        SilkieDustBluster(0xA0000u, 6.2f, s);
        SilkieTethers2(0xB0000u, 2.3f, s);
        SilkieTotalWash(0xC0000u, 2.1f, s);
        SilkieSudsSlipperySoap(0xD0000u, 6.2f, s);
        SilkieSudsSlipperySoap(0xE0000u, 2.5f, s);
        C01AssCast(0xF0000u, 3.2f, 10f, [31200u], "Enrage");
    }

    private void SilkieCarpetBeater(uint id, float delay, bool s)
        => C01AssCast(id, delay, 5f, [s ? 30578u : 30543u], "Tankbuster", hints: ScriptTimelineHint.Tankbuster);

    private void SilkieTotalWash(uint id, float delay, bool s)
        => C01AssCast(id, delay, 5f, [s ? 30579u : 30544u], "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void SilkieSoapingSpree(uint id, float delay, bool s, string name = "Puffs", Action? extraExit = null)
        => C01AssCast(id, delay, 5f, [s ? 30602u : 30567u], name,
            enter: EnterC01Ass("ChillingDusterPuff", "BracingDusterPuff", "FizzlingDusterPuff"),
            exit: () =>
            {
                encounter.DeactivateC01AssRule("ChillingDusterPuff");
                encounter.DeactivateC01AssRule("BracingDusterPuff");
                encounter.DeactivateC01AssRule("FizzlingDusterPuff");
                extraExit?.Invoke();
            });

    private void SilkieFizzlingSuds(uint id, float delay, bool s)
    {
        var comp = s ? "SFizzlingDuster" : "NFizzlingDuster";
        C01AssCast(id, delay, 3f, [s ? 30588u : 30553u]);
        C01AssCast(id + 0x10u, 2.1f, 4f, [s ? 30589u : 30554u], enter: EnterC01Ass(comp));
        C01AssCondition(id + 0x20u, 1f, comp, () => encounter.C01AssCount(comp) > 0, "Cones",
            exit: ExitC01Ass(comp));
    }

    private void SilkieDustBluster(uint id, float delay, bool s)
        => C01AssCast(id, delay, 5f, [s ? 30607u : 30572u], "Knockback",
            enter: EnterC01Ass("DustBluster"), exit: ExitC01Ass("DustBluster"));

    private void SilkieSqueakyClean(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 4.5f, [s ? 30580u : 30545u, s ? 30581u : 30546u],
            enter: EnterC01Ass("SqueakyCleanE", "SqueakyCleanW"));
        Add(id + 2u, 4.7f, "Recolor",
            () => encounter.C01AssCount("SqueakyCleanE") + encounter.C01AssCount("SqueakyCleanW") > 0,
            true, exit: ExitC01Ass("SqueakyCleanE", "SqueakyCleanW"));
    }

    private void SilkieSlipperySoap(uint id, float delay, bool s, bool longCharge = false)
    {
        Add(id, delay, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 30593u : 30558u], enter: EnterC01Ass("SlipperySoapCharge"),
            hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1u, 5f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        C01AssCondition(id + 2u, longCharge ? 0.5f : 0.3f, "SlipperySoapCharge",
            () => !encounter.SilkieChargeImminent, "Charge",
            exit: ExitC01Ass("SlipperySoapCharge"), hints: ScriptTimelineHint.Raidwide);
        C01AssCondition(id + 3u, 3.6f, "SlipperySoapAOE",
            () => !encounter.SilkieSoapAoeActive, "AOE",
            enter: EnterC01Ass("SlipperySoapAOE", "SoapsudStatic"),
            exit: ExitC01Ass("SlipperySoapAOE", "SoapsudStatic"));
    }

    private void SilkieSudsSlipperySoap(uint id, float delay, bool s, bool longCharge = false)
    {
        C01AssCast(id, delay, 3f,
            [s ? 30586u : 30551u, s ? 30587u : 30552u, s ? 30588u : 30553u]);
        SilkieSlipperySoap(id + 0x100u, 2.1f, s, longCharge);
    }

    private void SilkieChillingCarpetSlippery(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 3f, [s ? 30587u : 30552u]);
        SilkieCarpetBeater(id + 0x100u, 2.2f, s);
        SilkieSlipperySoap(id + 0x200u, 2.1f, s);
    }

    private void SilkieSqueakyCleanSlipperySoap(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 4f, [s ? 30601u : 30566u]);
        C01AssCast(id + 0x10u, 2.1f, 3f, [s ? 30586u : 30551u]);
        SilkieSqueakyClean(id + 0x20u, 2.1f, s);
        SilkieSudsSlipperySoap(id + 0x1000u, 4.2f, s);
        SilkieCarpetBeater(id + 0x2000u, 2.6f, s);
        SilkieSoapingSpree(id + 0x3000u, 4.1f, s);
    }

    private void SilkieEasternEwers(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 4f, [s ? 30601u : 30566u]);
        C01AssCast(id + 0x10u, 2.1f, 4f, [s ? 30608u : 30573u]);
        C01AssCondition(id + 0x20u, 1.2f, "EasternEwers",
            () => encounter.SilkieEwersActive, enter: EnterC01Ass("EasternEwers"));
        SilkieSoapingSpree(id + 0x1000u, 10f, s, "Exaflare + Puffs", ExitC01Ass("EasternEwers"));
    }

    private void SilkieBracingSoaping(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 3f, [s ? 30586u : 30551u]);
        SilkieSoapingSpree(id + 0x100u, 2.2f, s);
    }

    private void SilkieTethers1(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 3f, [s ? 30586u : 30551u, s ? 30587u : 30552u],
            enter: EnterC01Ass("PuffTethers1"));
        C01AssCast(id + 0x10u, 2.1f, 4f, [s ? 30601u : 30566u]);
        SilkieSoapingSpree(id + 0x1000u, 12.3f, s, "Tethers + Puffs", ExitC01Ass("PuffTethers1"));
    }

    private void SilkieTethers2(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 3f, [s ? 30586u : 30551u], enter: EnterC01Ass("PuffTethers2"));
        C01AssCast(id + 0x10u, 2.1f, 4f, [s ? 30601u : 30566u]);
        SilkieSqueakyClean(id + 0x20u, 2.1f, s);
        SilkieSoapingSpree(id + 0x30u, 4.1f, s, "Tethers + Puffs", ExitC01Ass("PuffTethers2"));
    }

    // ─── C012 Gladiator ───────────────────────────────────────────────────────

    private void BuildC012Gladiator()
    {
        var s = encounter.IsC01AssSavage;
        GladiatorFlashOfSteel(0u, 6.2f, s);
        GladiatorSpecterOfMight(0x10000u, 8.2f, s);
        GladiatorSculptorsPassion(0x20000u, 2.6f, s);
        GladiatorMightySmite(0x30000u, 10.2f, s);
        GladiatorCurseOfTheFallen(0x40000u, 8.2f, s);
        GladiatorFlashOfSteel(0x50000u, 2.8f, s);
        GladiatorHatefulVisage(0x60000u, 12.5f, s);
        GladiatorFlashOfSteel(0x70000u, 3.4f, s);
        GladiatorAccursedVisage(0x80000u, 7.2f, s);
        GladiatorFlashOfSteel(0x90000u, 3.4f, s);
        GladiatorCurseOfTheMonument(0xA0000u, 12.4f, s);
        GladiatorFlashOfSteel(0xB0000u, 2.2f, s);
        GladiatorSpecterOfMight(0xC0000u, 10.2f, s);
        GladiatorSculptorsPassion(0xD0000u, 2.6f, s);
        GladiatorFlashOfSteel(0xE0000u, 10.6f, s);
        C01AssCast(0xF0000u, 2.1f, 10f, [30329u], "Enrage");
    }

    private void GladiatorFlashOfSteel(uint id, float delay, bool s)
        => C01AssCast(id, delay, 5f, [s ? 30643u : 30321u], "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void GladiatorMightySmite(uint id, float delay, bool s)
        => C01AssCast(id, delay, 5f, [s ? 30644u : 30322u], "Tankbuster", hints: ScriptTimelineHint.Tankbuster);

    private void GladiatorSpecterOfMight(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 4f, [s ? 30645u : 30323u]);
        C01AssCondition(id + 0x10u, 4.2f, "RushOfMightFront",
            () => encounter.C01AssCasters("RushOfMightFront") > 0,
            enter: EnterC01Ass("RushOfMightFront"));
        C01AssCondition(id + 0x11u, 10.5f, "RushOfMightFront",
            () => encounter.C01AssCount("RushOfMightFront") > 0, "Charge 1 front",
            exit: ExitC01Ass("RushOfMightFront"));

        Add(id + 0x20u, 0.5f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 30645u : 30323u], enter: EnterC01Ass("RushOfMightBack"),
            hints: ScriptTimelineHint.BossCastStart);
        C01AssCondition(id + 0x21u, 1.5f, "RushOfMightBack",
            () => encounter.C01AssCount("RushOfMightBack") > 0, "Charge 1 back",
            exit: ExitC01Ass("RushOfMightBack"));
        Add(id + 0x22u, 2.5f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        C01AssCondition(id + 0x30u, 4.2f, "RushOfMightFront",
            () => encounter.C01AssCasters("RushOfMightFront") > 0,
            enter: EnterC01Ass("RushOfMightFront"));
        C01AssCondition(id + 0x31u, 10.5f, "RushOfMightFront",
            () => encounter.C01AssCount("RushOfMightFront") > 0, "Charge 2 front",
            exit: ExitC01Ass("RushOfMightFront"));
        C01AssCondition(id + 0x40u, 2f, "RushOfMightBack",
            () => encounter.C01AssCount("RushOfMightBack") > 0, "Charge 2 back",
            enter: EnterC01Ass("RushOfMightBack"), exit: ExitC01Ass("RushOfMightBack"));
    }

    private void GladiatorSculptorsPassion(uint id, float delay, bool s)
    {
        Add(id, delay, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 30638u : 30316u], enter: EnterC01Ass("SculptorsPassion"),
            hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1u, 5f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        C01AssCondition(id + 2u, 0.3f, "SculptorsPassion",
            () => encounter.C01AssCount("SculptorsPassion") > 0, "Wild charge",
            exit: ExitC01Ass("SculptorsPassion"), hints: ScriptTimelineHint.Raidwide);
    }

    private void GladiatorCurseOfTheFallen(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 5f, [s ? 30646u : 30324u]);
        C01AssCondition(id + 2u, 1.1f, "CurseOfTheFallen",
            () => encounter.GladiatorCurseActive, enter: EnterC01Ass("CurseOfTheFallen"));

        C01AssCast(id + 0x10u, 3.7f, 10f,
            [s ? 30623u : 30301u, s ? 30624u : 30302u, s ? 30625u : 30303u],
            "Out",
            enter: EnterC01Ass("RingOfMight1Out", "RingOfMight2Out", "RingOfMight3Out"),
            exit: ExitC01Ass("RingOfMight1Out", "RingOfMight2Out", "RingOfMight3Out"),
            hints: ScriptTimelineHint.Raidwide);

        Add(id + 0x20u, 2f, "In",
            () => encounter.C01AssCount("RingOfMight1In") + encounter.C01AssCount("RingOfMight2In") + encounter.C01AssCount("RingOfMight3In") > 0,
            true,
            enter: EnterC01Ass("RingOfMight1In", "RingOfMight2In", "RingOfMight3In"),
            exit: ExitC01Ass("RingOfMight1In", "RingOfMight2In", "RingOfMight3In"));

        C01AssCondition(id + 0x30u, 1.4f, "CurseOfTheFallen",
            () => !encounter.GladiatorCurseActive, "Resolve",
            exit: ExitC01Ass("CurseOfTheFallen"), hints: ScriptTimelineHint.Raidwide);
    }

    private void GladiatorWrathOfRuin(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 3f, [s ? 30629u : 30307u], enter: EnterC01Ass("GoldenSilverFlame"));
        Add(id + 0x10u, 5.7f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 30652u : 30347u], enter: EnterC01Ass("RackAndRuin"),
            hints: ScriptTimelineHint.BossCastStart);
        C01AssCondition(id + 0x20u, 3.4f, "GoldenSilverFlame",
            () => !encounter.GladiatorCellsActive, "Cells",
            enter: EnterC01Ass("NothingBesideRemains"), exit: ExitC01Ass("GoldenSilverFlame"));
        C01AssCondition(id + 0x21u, 0.3f, "RackAndRuin",
            () => encounter.C01AssCount("RackAndRuin") > 0, "Lines 1");
        Add(id + 0x30u, 1.3f, "Spread", () => encounter.Primary?.Actor.Cast == null,
            exit: ExitC01Ass("NothingBesideRemains"), hints: ScriptTimelineHint.BossCastEnd);
        C01AssCondition(id + 0x31u, 0.7f, "RackAndRuin",
            () => encounter.C01AssCasters("RackAndRuin") == 0, "Lines 2",
            exit: ExitC01Ass("RackAndRuin"));
    }

    private void GladiatorHatefulVisage(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 3f, [s ? 30640u : 30318u]);
        GladiatorWrathOfRuin(id + 0x100u, 2.2f, s);
    }

    private void GladiatorAccursedVisage(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 3f, [s ? 30654u : 30349u]);
        GladiatorWrathOfRuin(id + 0x100u, 2.2f, s);
    }

    private void GladiatorCurseOfTheMonument(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 4f, [s ? 30632u : 30310u]);
        C01AssCondition(id + 0x10u, 1.2f, "SunderedRemains",
            () => encounter.C01AssCasters("SunderedRemains") > 0, enter: EnterC01Ass("SunderedRemains"));
        C01AssCondition(id + 0x11u, 8.4f, "SunderedRemains",
            () => encounter.C01AssCasters("SunderedRemains") == 0, "Last aoe",
            exit: ExitC01Ass("SunderedRemains"));

        C01AssCast(id + 0x100u, 4.9f, 6f, [s ? 30635u : 30313u], enter: EnterC01Ass("ScreamOfTheFallen"));
        C01AssCondition(id + 0x110u, 0.5f, "ScreamOfTheFallen",
            () => encounter.C01AssCount("ScreamOfTheFallen") > 0, "Towers 1");
        C01AssCondition(id + 0x120u, 4f, "ScreamOfTheFallen",
            () => encounter.C01AssCount("ScreamOfTheFallen") > 2, "Towers 2",
            exit: ExitC01Ass("ScreamOfTheFallen"));
    }

    // ─── C013 Shadowcaster ────────────────────────────────────────────────────

    private void BuildC013Shadowcaster()
    {
        var s = encounter.IsC01AssSavage;
        ShadowShowOfStrength(0u, 10.2f, s);
        ShadowInfernBrand1(0x10000u, 8.2f, s);
        ShadowFiresteelFracture(0x20000u, 5.1f, s);
        ShadowInfernBrand2(0x30000u, 8.2f, s);
        ShadowShowOfStrength(0x40000u, 4.1f, s);
        ShadowInfernBrand3(0x50000u, 8.2f, s);
        ShadowFiresteelFracture(0x60000u, 3.4f, s);
        ShadowInfernBrand4(0x70000u, 8.2f, s);
        ShadowShowOfStrength(0x80000u, 5.1f, s);
        ShadowInfernBrand5(0x90000u, 8.2f, s);
        ShadowFiresteelFracture(0xA0000u, 1.6f, s);
        ShadowShowOfStrength(0xB0000u, 4.1f, s);
        C01AssCast(0xC0000u, 4.8f, 10f, [29887u], "Enrage");
    }

    private void ShadowShowOfStrength(uint id, float delay, bool s)
        => C01AssCast(id, delay, 5f, [s ? 30405u : 29871u], "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void ShadowFiresteelFracture(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 5f, [s ? 30404u : 29869u], enter: EnterC01Ass("FiresteelFracture"));
        C01AssCondition(id + 2u, 0.2f, "FiresteelFracture",
            () => encounter.C01AssCount("FiresteelFracture") > 0, "Tankbuster",
            exit: ExitC01Ass("FiresteelFracture"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void ShadowInfernBrand1(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 4f, [29841u]);
        C01AssCast(id + 0x10u, 3.2f, 4f, [29844u], enter: EnterC01Ass("PortalsBurn"));
        C01AssCast(id + 0x20u, 6.2f, 4.9f, [29872u], enter: EnterC01Ass("FiresteelStrike"));
        C01AssCondition(id + 0x22u, 0.3f, "FiresteelStrike",
            () => encounter.ShadowStrikeNumJumps > 0, "Jump 1");
        C01AssCondition(id + 0x30u, 1f, "PortalsBurn",
            () => encounter.C01AssCount("PortalsBurn") > 0, "Portal aoe",
            exit: ExitC01Ass("PortalsBurn"));
        C01AssCondition(id + 0x31u, 0.5f, "FiresteelStrike",
            () => encounter.ShadowStrikeNumJumps > 1, "Jump 2");

        C01AssCast(id + 0x40u, 3.1f, 4.9f, [29875u]);
        C01AssCondition(id + 0x42u, 0.5f, "FiresteelStrike",
            () => encounter.ShadowStrikeNumCleaves > 0, "Cleave 1");
        C01AssCondition(id + 0x43u, 2.2f, "FiresteelStrike",
            () => encounter.ShadowStrikeNumCleaves > 1, "Cleave 2",
            exit: ExitC01Ass("FiresteelStrike"));
    }

    private void ShadowInfernBrand2(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 4f, [29841u], enter: EnterC01Ass("BlazingBenifice"));
        C01AssCast(id + 0x10u, 3.2f, 8.3f, [29878u], enter: EnterC01Ass("CrypticFlames"));
        C01AssCondition(id + 0x12u, 2.7f, "CrypticFlames",
            () => encounter.ShadowCrypticReadyToBreak, "Lasers break start");
        Add(id + 0x20u, 6.7f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [29850u], hints: ScriptTimelineHint.BossCastStart);
        C01AssCondition(id + 0x21u, 4.1f, "BlazingBenifice",
            () => encounter.C01AssCount("BlazingBenifice") > 0, "Mirrors 1",
            enter: EnterC01Ass("CastShadow"));
        Add(id + 0x22u, 0.6f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        C01AssCondition(id + 0x23u, 0.7f, "CastShadow",
            () => encounter.C01AssCount("CastShadow") == 6, "Pizzas 1");
        C01AssCondition(id + 0x24u, 2f, "CastShadow",
            () => encounter.C01AssCount("CastShadow") == 12, "Pizzas 2",
            exit: ExitC01Ass("CastShadow"));

        Add(id + 0x30u, 7.7f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 30404u : 29869u], hints: ScriptTimelineHint.BossCastStart);
        C01AssCondition(id + 0x31u, 1f, "BlazingBenifice",
            () => encounter.C01AssCount("BlazingBenifice") >= 5, "Mirrors 2",
            enter: EnterC01Ass("FiresteelFracture"),
            exit: ExitC01Ass("CrypticFlames", "BlazingBenifice"));
        Add(id + 0x32u, 4f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        C01AssCondition(id + 0x33u, 0.2f, "FiresteelFracture",
            () => encounter.C01AssCount("FiresteelFracture") > 0, "Tankbuster",
            exit: ExitC01Ass("FiresteelFracture"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void ShadowInfernBrand3(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 4f, [29841u], enter: EnterC01Ass("CrypticFlames"));
        C01AssCast(id + 0x10u, 4.2f, 4f, [29882u]);
        C01AssCast(id + 0x20u, 4.5f, 4f, [29884u],
            enter: EnterC01Ass("InfernWave1", "PortalsWave"));
        C01AssCast(id + 0x30u, 4.2f, 4f, [29846u]);
        C01AssCondition(id + 0x40u, 2.9f, "PortalsWave",
            () => encounter.ShadowPortalsWaveDone, "Portals",
            exit: () =>
            {
                encounter.SetShadowWave1Hints(true);
                encounter.DeactivateC01AssRule("PortalsWave");
            });
        C01AssCondition(id + 0x50u, 4.8f, "InfernWave1",
            () => encounter.C01AssCount("InfernWave1") > 0, "Wave 1");
        C01AssCondition(id + 0x60u, 8f, "InfernWave1",
            () => encounter.C01AssCount("InfernWave1") > 4, "Wave 2",
            exit: ExitC01Ass("CrypticFlames", "InfernWave1"));
    }

    private void ShadowInfernBrand4(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 4f, [29841u]);
        C01AssCast(id + 0x10u, 3.2f, 4f, [29844u],
            enter: EnterC01Ass("PortalsMirror", "FiresteelStrike"));
        C01AssCast(id + 0x20u, 6.2f, 4.9f, [29872u]);
        C01AssCondition(id + 0x22u, 0.3f, "FiresteelStrike",
            () => encounter.ShadowStrikeNumJumps > 0, "Jump 1");
        C01AssCondition(id + 0x30u, 1f, "PortalsMirror",
            () => encounter.C01AssCount("PortalsMirror") > 0, "Mirror aoe",
            exit: ExitC01Ass("PortalsMirror"));
        C01AssCondition(id + 0x31u, 0.5f, "FiresteelStrike",
            () => encounter.ShadowStrikeNumJumps > 1, "Jump 2");

        C01AssCast(id + 0x40u, 3.1f, 4.9f, [29875u]);
        C01AssCondition(id + 0x42u, 0.5f, "FiresteelStrike",
            () => encounter.ShadowStrikeNumCleaves > 0, "Cleave 1");
        C01AssCondition(id + 0x43u, 2.1f, "FiresteelStrike",
            () => encounter.ShadowStrikeNumCleaves > 1, "Cleave 2",
            exit: ExitC01Ass("FiresteelStrike"));
    }

    private void ShadowInfernBrand5(uint id, float delay, bool s)
    {
        C01AssCast(id, delay, 4f, [29841u]);
        C01AssCast(id + 0x10u, 4.2f, 4f, [29882u], enter: EnterC01Ass("InfernWave2"));
        C01AssCast(id + 0x20u, 4.2f, 8.3f, [29878u], enter: EnterC01Ass("CrypticFlames"));
        C01AssCondition(id + 0x22u, 2.7f, "CrypticFlames",
            () => encounter.ShadowCrypticReadyToBreak, "Lasers break start");

        C01AssCondition(id + 0x30u, 1.3f, "InfernWave2",
            () => encounter.C01AssCount("InfernWave2") > 0, "Wave 1");
        Add(id + 0x40u, 8f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [29855u], hints: ScriptTimelineHint.BossCastStart);
        C01AssCondition(id + 0x41u, 2f, "InfernWave2",
            () => encounter.C01AssCount("InfernWave2") > 2, "Wave 2");
        Add(id + 0x42u, 1f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        C01AssCondition(id + 0x50u, 0.8f, "PureFire",
            () => encounter.C01AssCasters("PureFire") > 0, "Puddle bait",
            enter: EnterC01Ass("PureFire"));
        C01AssCondition(id + 0x51u, 3f, "PureFire",
            () => encounter.C01AssCasters("PureFire") == 0,
            exit: ExitC01Ass("PureFire"));

        Add(id + 0x60u, 4.9f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [29850u], hints: ScriptTimelineHint.BossCastStart);
        C01AssCondition(id + 0x61u, 0.4f, "InfernWave2",
            () => encounter.C01AssCount("InfernWave2") > 4, "Wave 3",
            enter: EnterC01Ass("CastShadow"));
        Add(id + 0x62u, 4.4f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        C01AssCondition(id + 0x63u, 0.7f, "CastShadow",
            () => encounter.C01AssCount("CastShadow") == 6, "Pizzas 1");
        C01AssCondition(id + 0x64u, 2f, "CastShadow",
            () => encounter.C01AssCount("CastShadow") == 12, "Pizzas 2",
            exit: ExitC01Ass("CastShadow"));
        C01AssCondition(id + 0x65u, 3f, "InfernWave2",
            () => encounter.C01AssCount("InfernWave2") > 6, "Wave 4",
            exit: ExitC01Ass("InfernWave2", "CrypticFlames"));
    }
}
