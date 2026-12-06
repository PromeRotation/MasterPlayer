using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private static string VanguardComment(uint state)
    {
        if (state <= 8) return "Generic condition";
        if (state == 10) return "Condition on MagitekSelfDetonate";
        return "Cast end";
    }

    private void BuildVanguard()
    {
        float HpRatio() => (float)encounter.Primary!.Actor.Hp / encounter.Primary.Actor.MaxHp;
        Add(0, 300, "Adds 1", () => HpRatio() < .9f, true, enter: () =>
        {
            foreach (var name in new[] { "CermetPile", "Firebomb", "AugmentedSuffering", "OpenFire", "AugmentedUprising" })
                encounter.ActivateVanguard(name);
        });
        Add(2, 300, "Adds 2", () => HpRatio() < .75f, true);
        Add(4, 300, "Turrets", () => HpRatio() < .65f, true,
            enter: () => encounter.ActivateVanguard("MagitekTurret"));
        Add(6, 300, "Adds 3", () => HpRatio() < .55f, true);
        Add(8, 300, "Cutscene", () => HpRatio() < .4f, true,
            enter: () => encounter.ActivateVanguard("MagitekSelfDetonate"));
        Add(10, 18, "", () => encounter.VanguardSelfDetonates > 0, true);
        // A terminal source state has no successor. The timeline retains it
        // after Finish; only the DeathPhase condition ends this encounter.
        Add(12, 60, "Self-detonate", () => encounter.Primary?.RawCast == null,
            hints: ScriptTimelineHint.BossCastEnd | ScriptTimelineHint.DowntimeStart);
    }
}
