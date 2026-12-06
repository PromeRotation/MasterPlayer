using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void BuildCriterionAloalo()
    {
        var savage = encounter.CriterionAloaloSavage;
        if (encounter.IsCriterionIslekeeper)
        {
            var quaga = savage ? 35897u : 35918u;
            RawCast(0, 11.9f, 5, [quaga], "Raidwide", ScriptTimelineHint.Raidwide);
            Cast(0x10000, 6.3f, 5, [savage ? 35898u : 35781u],
                () => encounter.ActivateCriterionAloalo(0), "Stack", () => encounter.DeactivateCriterionAloalo(0));
            Cast(0x20000, 2.1f, 5, [savage ? 35900u : 35951u],
                () => encounter.ActivateCriterionAloalo(1), "Puddle", () => encounter.DeactivateCriterionAloalo(1));
            RawCast(0x30000, 8.5f, 5, [quaga], "Raidwide", ScriptTimelineHint.Raidwide);
            Cast(0x40000, 4.1f, 10, [savage ? 35914u : 35887u], name: "Enrage");
        }
        else
        {
            Start(0, 11.5f, [savage ? 35794u : 35916u]);
            // Source intentionally measures five seconds from state entry even
            // if interrupted earlier, then waits for any delayed cast to end.
            Add(1, 5, "Interruptible raidwide", () => encounter.Primary?.Actor.Cast == null && Elapsed >= 5);
            Cast(0x10000, 2, 5, [savage ? 35795u : 35917u],
                () => encounter.ActivateCriterionAloalo(0), "Spread", () => encounter.DeactivateCriterionAloalo(0));
            Cast(0x20000, 2.7f, 4, [savage ? 35796u : 35777u],
                () => encounter.ActivateCriterionAloalo(1), "Line", () => encounter.DeactivateCriterionAloalo(1));
            Add(0xFF0000, 10, "???", () => false);
        }
    }
}
