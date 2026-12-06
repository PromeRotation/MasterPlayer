using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterThaliak(params string[] names) => () =>
    {
        foreach (var name in names) encounter.ActivateThaliak(name);
    };
    private Action ExitThaliak(params string[] names) => () =>
    {
        foreach (var name in names) encounter.DeactivateThaliak(name);
    };
    private void ThaliakCondition(uint id, float expected, string component, Func<bool> ready, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, expected, name, () => !encounter.ThaliakHas(component) || ready(), true,
            enter: enter, exit: exit, hints: hints);

    private void ThaliakKatarraktes(uint id, float delay)
    {
        Cast(id, delay, 5, [35025]);
        ThaliakCondition(id + 2, .7f, "Katarraktes", () => encounter.ThaliakCount("Katarraktes") > 0, "Raidwide",
            EnterThaliak("Katarraktes"), ExitThaliak("Katarraktes"), ScriptTimelineHint.Raidwide);
    }

    private void ThaliakRheognosis(uint id, float delay, bool petrine = false)
    {
        Cast(id, delay, 5, petrine ? [35013] : [35012], EnterThaliak("RheognosisKnockback"));
        ThaliakCondition(id + 0x10, 20.3f, "RheognosisKnockback", () => encounter.ThaliakCount("RheognosisKnockback") > 0, "Knockback",
            petrine ? EnterThaliak("RheognosisCrash") : null, ExitThaliak("RheognosisKnockback"), ScriptTimelineHint.Knockback | ScriptTimelineHint.Raidwide);
        if (petrine)
            ThaliakCondition(id + 0x20, 1.8f, "RheognosisCrash", () => encounter.ThaliakCount("RheognosisCrash") >= 5,
                "Half-arena cleave", exit: ExitThaliak("RheognosisCrash"));
    }

    private void ThaliakThlipsis(uint id, float delay)
    {
        Cast(id, delay, 4, [35032], EnterThaliak("Thlipsis"));
        ThaliakCondition(id + 2, 2, "Thlipsis", () => encounter.FinishedStacks(encounter.Definition.Rules.Single(r => r.Component == "Thlipsis")) > 0,
            "Stack", exit: ExitThaliak("Thlipsis"));
    }

    private void ThaliakBank(uint id, float delay)
        => Cast(id, delay, 5, [35026, 35027], EnterThaliak("Bank"), "Half-arena cleave", ExitThaliak("Bank"));

    private void ThaliakHydroptosis(uint id, float delay)
    {
        Cast(id, delay, 4, [35028], EnterThaliak("Hydroptosis"));
        ThaliakCondition(id + 2, 1, "Hydroptosis", () => encounter.ThaliakCount("Hydroptosis") > 0,
            "Spread", exit: ExitThaliak("Hydroptosis"));
    }

    private void ThaliakRhyton(uint id, float delay)
    {
        Start(id, delay, [35030], EnterThaliak("Rhyton"));
        Add(id + 1, 5, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        ThaliakCondition(id + 2, .9f, "Rhyton", () => encounter.ThaliakCount("Rhyton") > 0,
            "Tankbusters", exit: ExitThaliak("Rhyton"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void ThaliakTetraktys(uint id, float delay, bool second = false)
    {
        Start(id, delay, [35017], EnterThaliak("TetraktysBorder"));
        Add(id + 1, 6, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        ThaliakCondition(id + 2, .4f, "TetraktysBorder", () => encounter.ThaliakBorder.Active, "Triangles start");
        ThaliakCondition(id + 0x10, 3.6f, "Tetraktys", () => encounter.ThaliakTetraktys.Aoes.Count > 0, enter: EnterThaliak("Tetraktys"));
        ThaliakCondition(id + 0x11, 3.9f, "Tetraktys", () => encounter.ThaliakTetraktys.NumCasts >= 3, "Small tri 1");
        ThaliakCondition(id + 0x20, 2.5f, "Tetraktys", () => encounter.ThaliakTetraktys.NumCasts >= 6, "Small tri 2");
        ThaliakCondition(id + 0x30, 2.5f, "Tetraktys", () => encounter.ThaliakTetraktys.NumCasts >= 9, "Small tri 3");
        ThaliakCondition(id + 0x40, 2.5f, "Tetraktys", () => encounter.ThaliakTetraktys.NumCasts >= 10, "Large tri 1");
        ThaliakCondition(id + 0x50, 2.5f, "Tetraktys", () => encounter.ThaliakTetraktys.NumCasts >= 11, "Large tri 2");
        if (second)
        {
            Start(id + 0x60, 2.2f, [35020]);
            ThaliakCondition(id + 0x61, .3f, "Tetraktys", () => encounter.ThaliakTetraktys.NumCasts >= 12, "Large tri 3", exit: ExitThaliak("Tetraktys"));
            Add(id + 0x100, 3.7f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        }
        else
        {
            ThaliakCondition(id + 0x60, 2.5f, "Tetraktys", () => encounter.ThaliakTetraktys.NumCasts >= 12, "Large tri 3", exit: ExitThaliak("Tetraktys"));
            Cast(id + 0x100, 1.7f, 4, [35020]);
        }
        ThaliakCondition(id + 0x110, .8f, "TetraktuosKosmos", () => encounter.ThaliakKosmos.Aoes.Count > 0,
            enter: second ? EnterThaliak("TetraktuosKosmos") : EnterThaliak("TetraktuosKosmosCounter", "TetraktuosKosmos"));
        Start(id + 0x120, 6.3f, [35020]);
        ThaliakCondition(id + 0x121, 1.7f, "TetraktuosKosmos", () => encounter.ThaliakKosmos.NumCasts >= (second ? 2 : 1),
            second ? "Splitting tri 1+2" : "Splitting tri 1");
        Add(id + 0x122, 2.3f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        ThaliakCondition(id + 0x130, .8f, "TetraktuosKosmos", () => encounter.ThaliakKosmos.Aoes.Count > 0);
        ThaliakCondition(id + 0x140, 8, "TetraktuosKosmos", () => encounter.ThaliakKosmos.NumCasts >= (second ? 4 : 3),
            second ? "Splitting tri 3+4" : "Splitting tri 2+3", exit: ExitThaliak("TetraktuosKosmos"));
        ThaliakCondition(id + 0x200, second ? 3.2f : 4.2f, "TetraktysBorder", () => !encounter.ThaliakBorder.Active,
            "Triangles resolve", exit: ExitThaliak("TetraktysBorder"));
    }

    private void ThaliakHieroglyphika(uint id, float delay, bool bank = false)
    {
        Cast(id, delay, 5, [35023], bank ? EnterThaliak("Bank") : null);
        ThaliakCondition(id + 0x10, .9f, "Hieroglyphika", () => encounter.ThaliakGlyphs.SafeSideDir != default,
            enter: EnterThaliak("Hieroglyphika"));
        if (bank) Start(id + 0x11, 1.2f, [35884, 35885]);
        ThaliakCondition(id + (bank ? 0x12u : 0x11u), bank ? .8f : 2, "Hieroglyphika", () => encounter.ThaliakGlyphs.Aoes.Count > 0);
        ThaliakCondition(id + 0x20, 13, "Hieroglyphika", () => encounter.ThaliakGlyphs.BindsAssigned, "Binds");
        ThaliakCondition(id + 0x30, 4.1f, "Hieroglyphika", () => encounter.ThaliakGlyphs.NumCasts > 0,
            "Squares", exit: ExitThaliak("Hieroglyphika"));
        if (bank)
            Add(id + 0x40, 4.1f, "Half-arena cleave", () => encounter.Primary?.Actor.Cast == null,
                exit: ExitThaliak("Bank"), hints: ScriptTimelineHint.BossCastEnd);
    }

    private void BuildThaliak()
    {
        ThaliakKatarraktes(0, 5.2f);
        ThaliakRheognosis(0x10000, 7.8f);
        ThaliakThlipsis(0x20000, 3.9f);
        ThaliakBank(0x30000, 8.5f);
        ThaliakBank(0x40000, 2.1f);
        ThaliakHydroptosis(0x50000, 2.1f);
        ThaliakRhyton(0x60000, 6.2f);
        ThaliakTetraktys(0x70000, 8.7f);
        ThaliakRheognosis(0x80000, 8.4f, true);
        ThaliakHieroglyphika(0x90000, 6.5f);
        ThaliakHieroglyphika(0xA0000, 4.4f, true);
        ThaliakTetraktys(0xB0000, 8.4f, true);
        ThaliakRhyton(0xC0000, 6.1f);
        ThaliakRheognosis(0xD0000, 7.6f, true);
        ThaliakThlipsis(0xE0000, 2.1f);
        ThaliakHieroglyphika(0xF0000, 6.6f, true);
        ThaliakHydroptosis(0x100000, 2.1f);
        ThaliakKatarraktes(0x110000, 5.2f);
        ThaliakTetraktys(0x120000, 7.7f, true);
        Add(0xFF0000, 10, "???", () => false);
    }
}
