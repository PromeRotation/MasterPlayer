using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void BuildCriterionAloaloFront()
    {
        var savage = encounter.CriterionAloaloSavage;
        if (encounter.IsCriterionMonk)
        {
            Cast(0, 9.1f, 5, [savage ? 35793u : 35941u], name: "Single-target 1");
            Cast(0x10, 1.5f, 5, [savage ? 35793u : 35941u], name: "Single-target 2");
            Cast(0x20, 1.5f, 5, [savage ? 35793u : 35941u], name: "Single-target 3");
            RawCast(0x10000, 3.4f, 5, [savage ? 35919u : 35771u], "Tankbuster", ScriptTimelineHint.Tankbuster);
        }
        else if (encounter.Definition.Key.EndsWith("Kiwakin"))
        {
            CriterionLead(0, 8.1f, savage);
            RawCast(0x10000, 3.4f, 5, [savage ? 35784u : 35939u], "Tankbuster", ScriptTimelineHint.Tankbuster);
            Cast(0x20000, 4.2f, 5, [savage ? 35785u : 35768u], name: "AOE");
            CriterionLead(0x30000, 15.1f, savage);
        }
        else if (encounter.Definition.Key.EndsWith("Snipper"))
        {
            Cast(0, 7.7f, 5, [savage ? 35788u : 35940u], name: "Stack");
            CriterionBubble(0x10000, 2.1f, savage);
            Cast(0x20000, 11.3f, 5, [savage ? 35788u : 35940u], name: "Stack");
            CriterionBubble(0x30000, 2.1f, savage);
        }
        else
        {
            Cast(0, 8.3f, 5, [savage ? 35915u : 35773u], name: "Line AOE");
            Cast(0x10000, 2.1f, 5, [savage ? 35790u : 35775u], name: "Out");
            // Preserve the source's repeated Expulsion expectation for "In".
            Cast(0x10010, 2.1f, 5, [savage ? 35790u : 35775u], name: "In");
        }
        Add(0xFF0000, 10, "???", () => false);
    }

    private void CriterionBubble(uint id, float delay, bool savage)
    {
        Cast(id, delay, 5, [savage ? 35786u : 35769u], name: "Cleave front");
        Cast(id + 0x10, 2.1f, 1.5f, [savage ? 35787u : 35770u], name: "Cleave back");
    }

    private void CriterionLead(uint id, float delay, bool savage)
    {
        Cast(id, delay, 4, [savage ? 35783u : 35950u], () => encounter.ActivateCriterionAloalo(4));
        Add(id + 2, .1f, "Mini tankbuster hit 1", () => encounter.CriterionLeadCount > 0,
            true, hints: ScriptTimelineHint.Tankbuster);
        Add(id + 3, 1.1f, "", () => encounter.CriterionLeadCount > 1,
            true, hints: ScriptTimelineHint.Tankbuster);
        Add(id + 4, 1.1f, "Mini tankbuster hit 3", () => encounter.CriterionLeadCount > 2,
            true, exit: () => encounter.DeactivateCriterionAloalo(4), hints: ScriptTimelineHint.Tankbuster);
    }
}
