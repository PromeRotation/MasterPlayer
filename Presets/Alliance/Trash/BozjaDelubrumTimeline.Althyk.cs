using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void BuildAlthyk()
    {
        AlthykCast(0, true, 31288, 10.3f, 4.5f);
        Add(0x10, .9f, "Gaze -or- stay/move", () => encounter.AlthykSelection.SelectedBranch != 0,
            enter: () => encounter.ActivateAlthyk("SpinnersWheelSelect"),
            exit: () =>
            {
                var gaze = encounter.AlthykSelection.SelectedBranch == 1;
                encounter.DeactivateAlthyk("SpinnersWheelSelect");
                // The source fork chooses a prebuilt branch. Append only that
                // branch before the ordinary transition increments index.
                steps.RemoveRange(index + 1, steps.Count - index - 1);
                BuildAlthykBranch(gaze ? 0x01000000u : 0x02000000u, gaze);
            });
        Add(0xFF0000, 100, "???", () => false);
    }

    private void BuildAlthykBranch(uint id, bool gaze)
    {
        if (gaze)
        {
            AlthykGazeResolve(id, 10.1f, true);
            AlthykCleave(id + 0x1000, .8f);
        }
        else AlthykStayCleave(id, 4.8f, true);
        AlthykCast(id + 0x10000, true, 31288, gaze ? 8.9f : 10.7f, 4.5f,
            enter: () => AlthykActivateWheel(gaze));
        AlthykCast(id + 0x10010, false, 31289, 1.7f, 10);
        if (gaze) AlthykGazeResolve(id + 0x10020, 2.7f);
        else AlthykStayResolve(id + 0x10020, 2.7f);
        AlthykRaidwide(id + 0x20000, gaze ? 20.5f : 16.5f);
        AlthykSpread(id + 0x30000, 3.4f);
        AlthykCast(id + 0x40000, false, 31298, gaze ? 5.8f : 6, 6);
        Add(id + 0x40010, .7f, "Kick up", () => !encounter.AlthykAxioma.ShouldBeInZone, true);
        AlthykHydrorythmos(id + 0x50000, 8.9f);
        AlthykHydrostasisPetrai(id + 0x60000, 14.8f);
        AlthykCast(id + 0x70000, true, 31288, gaze ? 11.3f : 13.4f, 4.5f);
        if (gaze)
        {
            AlthykGazeResolve(id + 0x71000, 21, true);
            AlthykCleave(id + 0x72000, .8f);
        }
        else AlthykStayCleave(id + 0x70010, 20.9f, false);
        AlthykSpread(id + 0x80000, gaze ? .6f : .7f);
        AlthykCast(id + 0x90000, false, 31304, gaze ? 10.2f : 11.2f, 5,
            enter: () => encounter.ActivateAlthyk("Petrai"));
        Add(id + 0x90010, 1, "Shared tankbuster", () => encounter.AlthykCount("Petrai") > 0, true,
            exit: () => encounter.DeactivateAlthyk("Petrai"), hints: ScriptTimelineHint.Tankbuster);
        AlthykCast(id + 0xA0000, true, 31290, gaze ? 8.8f : 8.9f, 4);
        Add(id + 0xA0010, 2, "", () => encounter.AlthykHydrostasis.Active, true,
            enter: () => encounter.ActivateAlthyk("Hydrostasis"));
        AlthykCast(id + 0xA0020, false, 31289, .1f, 10);
        AlthykKnockbackResolve(id + 0xA0030, 2);
        AlthykRaidwide(id + 0xB0000, 14.5f);
        if (gaze)
        {
            AlthykCast(id + 0xC0000, true, 31288, 9.4f, 4.5f);
            AlthykStart(id + 0xC0010, false, 31289, 1.5f, () => AlthykActivateWheel(true));
            AlthykCast(id + 0xC0020, true, 31295, .6f, 5, "Line 1",
                () => encounter.ActivateAlthyk("Hydrorythmos"));
            AlthykHydroCount(id + 0xC0030, 2.1f, 3);
            AlthykHydroCount(id + 0xC0031, 2.1f, 5);
            AlthykEnd(id + 0xC0040, false, .2f);
            AlthykHydroCount(id + 0xC0050, 1.9f, 7);
            AlthykHydroCount(id + 0xC0051, 2.1f, 9, () => encounter.DeactivateAlthyk("Hydrorythmos"));
            AlthykGazeResolve(id + 0xC0060, 5.6f);
        }
        Add(id + 0xFF0000, 100, "???", () => false);
    }

    private void AlthykStart(uint id, bool nymeia, uint action, float expected, Action? enter = null)
        => Add(id, expected, "", () =>
        {
            var actor = nymeia ? encounter.AlthykNymeia : encounter.Primary;
            if (actor?.Actor.Cast is not { } cast) return false;
            if (cast.ActionId != action) Diagnostics.Add($"State {id:X}: unexpected cast start: got {cast.ActionId}");
            return true;
        }, enter: enter);

    private void AlthykEnd(uint id, bool nymeia, float duration, string name = "", Action? enter = null,
        Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, duration, name, () => (nymeia ? encounter.AlthykNymeia : encounter.Primary)?.Actor.Cast == null,
            enter: enter, exit: exit, hints: hints);

    private void AlthykCast(uint id, bool nymeia, uint action, float delay, float duration,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        AlthykStart(id, nymeia, action, delay);
        AlthykEnd(id + 1, nymeia, duration, name, enter, exit, hints);
    }

    private void AlthykActivateWheel(bool gaze)
    {
        if (!gaze) encounter.ActivateAlthyk("SpinnersWheelStayMove");
        else
        {
            encounter.ActivateAlthyk("SpinnersWheelArcaneAttraction");
            encounter.ActivateAlthyk("SpinnersWheelAttractionReversed");
        }
    }

    private void AlthykGazeResolve(uint id, float delay, bool activate = false)
        => Add(id, delay, "Gaze resolve", () => encounter.AlthykCount("SpinnersWheelArcaneAttraction")
                + encounter.AlthykCount("SpinnersWheelAttractionReversed") > 0, true,
            enter: activate ? () => AlthykActivateWheel(true) : null,
            exit: () =>
            {
                encounter.DeactivateAlthyk("SpinnersWheelArcaneAttraction");
                encounter.DeactivateAlthyk("SpinnersWheelAttractionReversed");
            });

    private void AlthykStayResolve(uint id, float delay)
    {
        Add(id, delay, "Stay/move", () => encounter.AlthykStayMove.ActiveDebuffs > 0, true);
        Add(id + 1, 2, "Stay/move resolve", () => encounter.AlthykStayMove.ActiveDebuffs == 0, true,
            exit: () => encounter.DeactivateAlthyk("SpinnersWheelStayMove"));
    }

    private void AlthykStayCleave(uint id, float delay, bool first)
    {
        if (first)
        {
            AlthykStart(id, false, 31302, delay, () => AlthykActivateWheel(false));
            Add(id + 1, 5.2f, "Stay/move", () => encounter.AlthykStayMove.ActiveDebuffs > 0, true,
                enter: () => encounter.ActivateAlthyk("MythrilGreataxe"));
            AlthykEnd(id + 2, false, 1.8f, "Cleave", exit: () => encounter.DeactivateAlthyk("MythrilGreataxe"));
            Add(id + 3, .2f, "Stay/move resolve", () => encounter.AlthykStayMove.ActiveDebuffs == 0, true,
                exit: () => encounter.DeactivateAlthyk("SpinnersWheelStayMove"));
        }
        else
        {
            Add(id, delay, "Stay/move", () => encounter.AlthykStayMove.ActiveDebuffs > 0, true,
                enter: () => AlthykActivateWheel(false));
            AlthykStart(id + 1, false, 31302, .9f);
            Add(id + 2, 1.1f, "Stay/move resolve", () => encounter.AlthykStayMove.ActiveDebuffs == 0, true,
                enter: () => encounter.ActivateAlthyk("MythrilGreataxe"),
                exit: () => encounter.DeactivateAlthyk("SpinnersWheelStayMove"));
            AlthykEnd(id + 3, false, 5.9f, "Cleave", exit: () => encounter.DeactivateAlthyk("MythrilGreataxe"));
        }
    }

    private void AlthykCleave(uint id, float delay)
        => AlthykCast(id, false, 31302, delay, 7, "Cleave", () => encounter.ActivateAlthyk("MythrilGreataxe"),
            () => encounter.DeactivateAlthyk("MythrilGreataxe"));
    private void AlthykRaidwide(uint id, float delay)
        => AlthykCast(id, false, 31303, delay, 5, "Raidwide", hints: ScriptTimelineHint.Raidwide);
    private void AlthykSpread(uint id, float delay)
        => AlthykCast(id, true, 31300, delay, 5, "Spread", () => encounter.ActivateAlthyk("Hydroptosis"),
            () => encounter.DeactivateAlthyk("Hydroptosis"));
    private void AlthykHydroCount(uint id, float delay, int count, Action? exit = null)
        => Add(id, delay, "", () => encounter.AlthykHydrorythmos.NumCasts == count, true, exit: exit);

    private void AlthykHydrorythmos(uint id, float delay)
    {
        AlthykCast(id, true, 31295, delay, 5, "Line 1", () => encounter.ActivateAlthyk("Hydrorythmos"));
        AlthykHydroCount(id + 0x10, 2.1f, 3);
        AlthykHydroCount(id + 0x11, 2.1f, 5);
        AlthykStart(id + 0x20, false, 31302, .7f);
        Add(id + 0x30, 1.4f, "", () => encounter.AlthykHydrorythmos.NumCasts == 7, true,
            enter: () => encounter.ActivateAlthyk("MythrilGreataxe"));
        AlthykHydroCount(id + 0x31, 2.1f, 9, () => encounter.DeactivateAlthyk("Hydrorythmos"));
        AlthykEnd(id + 0x40, false, 3.5f, "Cleave", exit: () => encounter.DeactivateAlthyk("MythrilGreataxe"));
    }

    private void AlthykHydrostasisPetrai(uint id, float delay)
    {
        AlthykCast(id, true, 31290, delay, 4, enter: () => encounter.ActivateAlthyk("Petrai"));
        AlthykEnd(id + 2, false, 1.1f);
        Add(id + 0x10, 1, "Shared tankbuster", () => encounter.AlthykCount("Petrai") > 0, true,
            enter: () => encounter.ActivateAlthyk("Hydrostasis"),
            exit: () => encounter.DeactivateAlthyk("Petrai"), hints: ScriptTimelineHint.Tankbuster);
        AlthykKnockbackResolve(id + 0x20, 15);
    }

    private void AlthykKnockbackResolve(uint id, float delay)
    {
        Add(id, delay, "Knockback 1", () => encounter.AlthykHydrostasis.NumCasts >= 1, true, hints: ScriptTimelineHint.Knockback);
        Add(id + 1, 3, "Knockback 2", () => encounter.AlthykHydrostasis.NumCasts >= 2, true);
        Add(id + 2, 3, "Knockback 3", () => encounter.AlthykHydrostasis.NumCasts >= 3, true,
            exit: () => encounter.DeactivateAlthyk("Hydrostasis"));
    }
}
