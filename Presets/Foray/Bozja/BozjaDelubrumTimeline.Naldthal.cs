using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action NaldthalReset(params string[] components) => () =>
    {
        foreach (var component in components) encounter.ResetNaldthal(component);
    };

    private void NaldthalCast(uint id, float delay, float duration, uint[] actions, string name = "",
        Action? exit = null, ScriptTimelineHint hints = default)
    {
        Start(id, delay, actions);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null,
            exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void NaldthalAbove(uint id, float delay, Action? exit = null)
        => NaldthalCast(id, delay, 5, [28904, 28905], "Raidwide", exit, ScriptTimelineHint.Raidwide);

    private void NaldthalHeat(uint id, float delay, bool hearth = false)
    {
        Start(id, delay, hearth ? [29723, 29642, 29643, 29644] : [29604, 29605]);
        Add(id + 1, 12, "In or out", () => encounter.NaldthalHeat.NumCasts != 0, true,
            exit: NaldthalReset("HeatAboveFlamesBelow"), hints: ScriptTimelineHint.BossCastEnd);
    }

    private void NaldthalTrial(uint id, float delay)
    {
        NaldthalCast(id, delay, 5, [28958]);
        Add(id + 2, .5f, "Stack", () => encounter.NaldthalCasters("HeavensTrialStack") == 0, true);
        Add(id + 3, .4f, "Baited cones", () => encounter.NaldthalCones.NumCasts != 0, true,
            exit: NaldthalReset("HeavensTrialCone"));
    }

    private void NaldthalGolden(uint id, float delay)
    {
        NaldthalCast(id, delay, 5, [28954]);
        Add(id + 2, .5f, "Shared tankbuster", () => encounter.NaldthalGolden.NumCasts > 0, true,
            exit: NaldthalReset("GoldenTenet"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void NaldthalStygian(uint id, float delay)
    {
        NaldthalCast(id, delay, 5, [28956]);
        Add(id + 0x10, .5f, "Tankbusters", () => encounter.NaldthalCount("StygianTenet") > 0, true,
            exit: NaldthalReset("StygianTenet"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void NaldthalFar(uint id, float delay, bool hearth = false)
    {
        if (hearth) NaldthalHeat(id, delay, true);
        else NaldthalCast(id, delay, 12, [29610, 29611]);
        Add(id + 0x10, .9f, "Line stack or baited puddles start",
            () => encounter.NaldthalFire.NumCasts != 0 || encounter.NaldthalPit.Active, true,
            exit: NaldthalReset("FarFlungFire"));
        if (hearth)
            NaldthalCast(id + 0x100, 5.3f, 5, [28954, 28961], "Shared tankbuster -or- Raidwide",
                NaldthalReset("DeepestPit", "GoldenTenet"));
        else NaldthalAbove(id + 0x100, 5.3f, NaldthalReset("DeepestPit"));
    }

    private void NaldthalOnceStart(uint id, float delay)
    {
        Start(id, delay, [29631, 29632, 29724, 29725]);
        Add(id + 2, 12.6f, "Exaflares start", () => encounter.NaldthalExaflares.NumCasts != 0, true,
            hints: ScriptTimelineHint.BossCastEnd);
    }

    private void NaldthalOnce(uint id, float delay, bool trial = false)
    {
        NaldthalOnceStart(id, delay);
        if (!trial)
        {
            Add(id + 0x10, 6, "Exaflares end", () => encounter.NaldthalExaflares.NumCasts > 30, true);
            return;
        }
        Start(id + 0x10, 5.6f, [28958, 28956]);
        Add(id + 0x20, .4f, "", () => encounter.NaldthalExaflares.NumCasts > 30, true);
        Add(id + 0x30, 4.6f, "", () => encounter.Primary?.Actor.Cast == null,
            exit: NaldthalReset("OnceAboveEverBelow"), hints: ScriptTimelineHint.BossCastEnd);
        Add(id + 0x40, .5f, "Tankbusters -or- Stack & baited cones",
            () => encounter.FinishedStacks(NaldthalCatalog.Definition.Rules.Single(r => r.Component == "HeavensTrialStack")) != 0
                || encounter.NaldthalCones.NumCasts != 0 && encounter.NaldthalCount("StygianTenet") != 0,
            true, exit: NaldthalReset("StygianTenet", "HeavensTrialStack", "HeavensTrialCone"));
    }

    private void NaldthalHell(uint id, float delay, bool resetWayward = false)
    {
        NaldthalCast(id, delay, 8, [29367, 29369], exit: NaldthalReset("OnceAboveEverBelow"));
        Add(id + 2, 1, "Half-arena cleave", () => encounter.NaldthalCount("HellOfFire") != 0, true,
            exit: NaldthalReset(resetWayward ? ["HellOfFire", "WaywardSoul"] : ["HellOfFire"]));
    }

    private void NaldthalWayward(uint id, float delay, bool hell = false)
    {
        NaldthalCast(id, delay, 3, [28942]);
        Add(id + 0x10, .8f, "", () => encounter.NaldthalCasters("WaywardSoul") != 0, true);
        Add(id + 0x20, 8, "Circles start", () => encounter.NaldthalCount("WaywardSoul") != 0, true);
        if (hell) NaldthalHell(id + 0x100, 14.1f, true);
        else Add(id + 0x100, 32.2f, "Circles resolve", () => encounter.NaldthalCasters("WaywardSoul") == 0, true,
            exit: NaldthalReset("WaywardSoul"));
    }

    private void NaldthalFiredUp(uint id, float delay, bool three)
    {
        NaldthalCast(id, delay, 4, [28945, 28946]);
        NaldthalCast(id + 0x10, 2.1f, 4, [29577, 29578]);
        if (three) NaldthalCast(id + 0x20, 2.1f, 4, [29721, 29722]);
        NaldthalCast(id + 0x100, 2.1f, 8, [28947]);
        Add(id + 0x110, 2.5f, "AOE/Knockback 1", () => encounter.NaldthalOrder.NumComplete != 0, true);
        var reset = NaldthalReset("FortuneFluxOrder", "FortuneFluxAOE", "FortuneFluxKnockback");
        Add(id + 0x120, 2, "AOE/Knockback 2", () => encounter.NaldthalOrder.NumComplete > 1, true,
            exit: three ? null : reset);
        if (three) Add(id + 0x130, 1.5f, "AOE/Knockback 3", () => encounter.NaldthalOrder.NumComplete > 2, true, exit: reset);
    }

    private void NaldthalSoulMeasure(uint id, float delay)
    {
        NaldthalCast(id, delay, 6, [28962]);
        Add(id + 0x10, 1.1f, "Boss disappears", () => encounter.Primary?.Actor.Targetable == false,
            hints: ScriptTimelineHint.DowntimeStart);
        Add(id + 0x20, 20.6f, "Adds appear", () => encounter.NaldthalActiveVessels.Any(), true,
            hints: ScriptTimelineHint.DowntimeEnd);
        Add(id + 0x30, 100, "Adds enrage", () => !encounter.NaldthalActiveVessels.Any(), true,
            exit: NaldthalReset("Twingaze", "MagmaticSpell", "SoulVessel"), hints: ScriptTimelineHint.DowntimeStart);
        NaldthalCast(id + 0x100, 5.2f, 12.5f, [28965], "Balance check");
        Add(id + 0x110, 38.2f, "Raidwide", () => encounter.NaldthalScales.NumCasts > 0, true,
            exit: NaldthalReset("TippedScales"));
        Add(id + 0x120, 8.1f, "Boss reappears", () => encounter.Primary?.Actor.Targetable == true,
            hints: ScriptTimelineHint.DowntimeEnd);
    }

    private void BuildNaldthal()
    {
        NaldthalAbove(0, 6.7f);
        NaldthalHeat(0x10000, 2.2f);
        NaldthalAbove(0x20000, 4.1f);
        NaldthalHeat(0x30000, 2.2f);
        NaldthalTrial(0x40000, 6.2f);
        NaldthalGolden(0x50000, 2.3f);
        NaldthalAbove(0x60000, 6);
        NaldthalFar(0x70000, 2.2f);
        NaldthalOnce(0x80000, 2.2f);
        NaldthalHell(0x90000, 7);
        NaldthalWayward(0xA0000, 7);
        NaldthalHell(0xB0000, 6.2f);
        NaldthalFiredUp(0xC0000, 11.9f, false);
        NaldthalFiredUp(0xD0000, 2.1f, true);
        NaldthalSoulMeasure(0xE0000, 4.4f);
        NaldthalAbove(0x100000, 6.4f);
        NaldthalOnce(0x110000, 2.2f, true);
        NaldthalAbove(0x120000, 4.7f);
        NaldthalFar(0x130000, 2.2f, true);
        NaldthalHell(0x140000, 8.4f);
        NaldthalWayward(0x150000, 9.5f, true);
        NaldthalStygian(0x160000, 4.2f);
        NaldthalCast(0x170000, 9.7f, 5, [28961], "Raidwide", hints: ScriptTimelineHint.Raidwide);
        NaldthalAbove(0x180000, 5.5f);
        Add(0xFF0000, 10, "???", () => false);
    }
}
