using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action AzeymaReset(string component) => () => encounter.ResetAzeyma(component);
    private void AzeymaProminence(uint id, float delay, bool resetDancing = false)
    {
        Start(id, delay, [28832]);
        Add(id + 1, 6, "Raidwide", () => encounter.Primary?.Actor.Cast == null,
            exit: resetDancing ? AzeymaReset("DancingFlame") : null,
            hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.BossCastEnd);
    }
    private void AzeymaWarmth(uint id, float delay)
        => RawCast(id, delay, 5, [28830], "Tankbusters", ScriptTimelineHint.Tankbuster);
    private void AzeymaWings(uint id, float delay, bool sunshine = false)
    {
        RawCast(id, delay, 4, [28801], "Sides cleave");
        if (sunshine) RawCast(id + 0x10, 2.5f, 3, [28805], "");
        Add(id + (sunshine ? 0x20u : 0x10u), sunshine ? 13.5f : 7.7f, "Circles",
            () => encounter.AzeymaFlair.NumCasts >= 6, true, exit: () => encounter.AzeymaFlair.NumCasts = 0);
    }
    private void AzeymaFans(uint id, float delay)
    {
        RawCast(id, delay, 4, [28813], "Fans start");
        RawCast(id + 0x10, 3.2f, 5, [28815], "");
        Add(id + 0x12, .1f, "", () => encounter.AzeymaRhythm.NumCasts >= 2, true);
        Add(id + 0x20, 5.4f, "", () => encounter.Primary?.Actor.Cast != null, actions: [28817],
            exit: AzeymaReset("RadiantRhythm"), hints: ScriptTimelineHint.BossCastStart);
        Add(id + 0x21, 3, "Fans resolve", () => encounter.Primary?.Actor.Cast == null,
            hints: ScriptTimelineHint.BossCastEnd);
    }
    private void AzeymaSpark(uint id, float delay)
        => RawCast(id, delay, 5.5f, [28828], "Front/side cleave");
    private void AzeymaFold(uint id, float delay, bool first)
    {
        RawCast(id, delay, 2.6f, [28808], "");
        Add(id + 2, 1.4f, "Cross", () => encounter.AzeymaCount("SolarFold") != 0, true,
            exit: AzeymaReset("SolarFold"));
        RawCast(id + 0x10, 2.1f, 3, [28805], "");
        Add(id + 0x20, 5.8f, "", () => encounter.AzeymaDancing.Aoes.Count < 4, true);
        Add(id + 0x30, 13.1f, "Diagonals start", () => encounter.AzeymaDancing.NumCasts != 0, true);
        AzeymaProminence(id + 0x100, first ? 2.3f : .3f, true);
    }
    private void AzeymaWildfire(uint id, float delay)
    {
        RawCast(id, delay, 5, [28826], "");
        Add(id + 0x10, 16.2f, "Knockback 1", () => encounter.AzeymaCount("WildfireWard") != 0, true);
        Add(id + 0x11, 4, "Knockback 2", () => encounter.AzeymaCount("WildfireWard") > 1, true);
        Add(id + 0x12, 4, "Knockback 3", () => encounter.AzeymaCount("WildfireWard") > 2, true,
            exit: AzeymaReset("WildfireWard"));
    }
    private void AzeymaDawn(uint id, float delay)
    {
        RawCast(id, delay, 4, [28821], "");
        Add(id + 0x10, 4.9f, "", () => encounter.AzeymaCasters("Sunbeam") != 0, true);
        Add(id + 0x20, 6, "Puddles 1", () => encounter.AzeymaCount("Sunbeam") != 0, true);
        Add(id + 0x21, 2, "Puddles 2", () => encounter.AzeymaCount("Sunbeam") > 7, true);
        Add(id + 0x22, 2, "Puddles 3", () => encounter.AzeymaCount("Sunbeam") > 14, true,
            exit: AzeymaReset("Sunbeam"));
    }
    private void AzeymaSunset(uint id, float delay)
    {
        RawCast(id, delay, 9, [28824], "");
        Add(id + 2, .5f, "Large AOE", () => encounter.AzeymaCount("SublimeSunset") != 0, true,
            exit: AzeymaReset("SublimeSunset"));
    }
    private void BuildAzeyma()
    {
        AzeymaProminence(0, 6.2f);
        AzeymaWings(0x10000, 14);
        AzeymaWarmth(0x20000, 7.7f);
        AzeymaWings(0x30000, 11, true);
        AzeymaFans(0x40000, 5.3f);
        AzeymaWarmth(0x50000, 10.8f);
        AzeymaSpark(0x60000, 6.4f);
        AzeymaFold(0x70000, 10.3f, true);
        AzeymaWildfire(0x80000, 5.8f);
        AzeymaDawn(0x90000, 7.5f);
        AzeymaSunset(0xA0000, 5.3f);
        AzeymaFans(0xB0000, 13.1f);
        AzeymaSpark(0xC0000, 5);
        AzeymaWings(0xD0000, 15.2f, true);
        AzeymaWarmth(0xE0000, 2.6f);
        AzeymaFold(0xF0000, 9.5f, false);
        AzeymaDawn(0x100000, 7.8f);
        AzeymaSpark(0x110000, 2.6f);
        AzeymaSunset(0x120000, 4.7f);
        AzeymaWarmth(0x130000, 3.6f);
        AzeymaFans(0x140000, 11.1f);
        Add(0x0FF0000F, 10, "???", () => false);
    }
}
