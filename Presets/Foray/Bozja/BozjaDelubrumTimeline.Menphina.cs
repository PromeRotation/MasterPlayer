using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private static readonly uint[] menphinaMountedFrost = [31703, 31704, 31705, 31706];
    private static readonly uint[] menphinaDismountedFrost = [31716, 31717, 31718, 31719, 32522, 32523, 32524, 32525];
    private const string MENPHINA_FROST = "MidnightFrostWaxingClaw";
    private Action EnterMenphina(params string[] names) => () =>
    {
        foreach (var name in names) encounter.ActivateMenphina(name);
    };
    private Action ExitMenphina(params string[] names) => () =>
    {
        foreach (var name in names) encounter.DeactivateMenphina(name);
    };
    private void MenphinaCondition(uint id, float expected, string component, Func<bool> ready, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, expected, name, () => !encounter.MenphinaHas(component) || ready(), true,
            enter: enter, exit: exit, hints: hints);

    private void MenphinaBlue(uint id, float delay, bool mounted)
    {
        Cast(id, delay, 5, mounted ? [31739] : [31738]);
        MenphinaCondition(id + 2, .9f, "BlueMoon", () => encounter.MenphinaCount("BlueMoon") > 0, "Raidwide",
            EnterMenphina("BlueMoon"), ExitMenphina("BlueMoon"), ScriptTimelineHint.Raidwide);
    }
    private void MenphinaKiss(uint id, float delay, bool mounted)
    {
        Start(id, delay, mounted ? [31736] : [31735], EnterMenphina("LunarKiss"));
        Add(id + 1, 7, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        MenphinaCondition(id + 2, .9f, "LunarKiss", () => encounter.MenphinaCount("LunarKiss") > 0, "Tankbusters",
            exit: ExitMenphina("LunarKiss"), hints: ScriptTimelineHint.Tankbuster);
    }
    private void MenphinaRays(uint id, float delay)
        => Cast(id, delay, 5, [33017], EnterMenphina("MoonsetRays"), "Stack", ExitMenphina("MoonsetRays"));
    private void MenphinaFrost(uint id, float delay, bool mounted = false)
    {
        Cast(id, delay, mounted ? 8 : 6, mounted ? menphinaMountedFrost : [31691, 31692], EnterMenphina(MENPHINA_FROST));
        MenphinaCondition(id + 2, .2f, MENPHINA_FROST, () => encounter.MenphinaCount(MENPHINA_FROST) > 0,
            mounted ? "Double cleave" : "Half-arena cleave", exit: ExitMenphina(MENPHINA_FROST));
    }
    private void MenphinaOrbit(uint id, float delay)
    {
        Cast(id, delay, 2.6f, [31714, 31715]);
        Cast(id + 0x10, 2.2f, 8, menphinaDismountedFrost, EnterMenphina(MENPHINA_FROST));
        MenphinaCondition(id + 0x12, .2f, MENPHINA_FROST, () => encounter.MenphinaCount(MENPHINA_FROST) > 0,
            "Double cleave", exit: ExitMenphina(MENPHINA_FROST));
    }
    private void MenphinaBeam(uint id, float delay)
    {
        Cast(id, delay, 3, [31731]);
        MenphinaCondition(id + 2, 1.5f, "KeenMoonbeam", () => encounter.MenphinaCasters("KeenMoonbeam") > 0,
            enter: EnterMenphina("KeenMoonbeam"));
        Start(id + 0x10, 2.9f, menphinaMountedFrost);
        MenphinaCondition(id + 0x11, 2.1f, "KeenMoonbeam", () => encounter.MenphinaCasters("KeenMoonbeam") == 0,
            "Spreads", EnterMenphina(MENPHINA_FROST), ExitMenphina("KeenMoonbeam"));
        Add(id + 0x12, 5.9f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        MenphinaCondition(id + 0x13, .2f, MENPHINA_FROST, () => encounter.MenphinaCount(MENPHINA_FROST) > 0,
            "Double cleave", exit: ExitMenphina(MENPHINA_FROST));
    }
    private void MenphinaChill(uint id, float delay)
    {
        Cast(id, delay, 3, [31726]);
        MenphinaCondition(id + 2, 1.5f, "CrateringChill", () => encounter.MenphinaCasters("CrateringChill") > 0,
            enter: EnterMenphina("CrateringChill"));
        Cast(id + 0x10, 2.7f, 3, [31725]);
        MenphinaCondition(id + 0x20, .3f, "CrateringChill", () => encounter.MenphinaCount("CrateringChill") > 0,
            "Proximity + icy floor", exit: ExitMenphina("CrateringChill"));
        Cast(id + 0x30, 1.6f, 2.6f, [31714, 31715]);
        Cast(id + 0x40, 2.2f, 8, [31720, 31721, 32526, 32527], EnterMenphina(MENPHINA_FROST, "WinterHalo"));
        MenphinaCondition(id + 0x42, .2f, "WinterHalo", () => encounter.MenphinaCount("WinterHalo") > 0,
            "Donut + half-arena cleave", exit: ExitMenphina(MENPHINA_FROST, "WinterHalo"));
    }
    private void MenphinaLightOne(uint id, float delay, bool mounted)
    {
        Cast(id, delay, 3, mounted ? [31682] : [31672]);
        Cast(id + 0x10, mounted ? 1.6f : 2.7f, 3, mounted ? [31685] : [31675]);
        MenphinaCondition(id + 0x20, mounted ? .8f : .9f, "FirstBlush", () => encounter.MenphinaCasters("FirstBlush") > 0,
            enter: EnterMenphina("FirstBlush"));
        if (!mounted)
        {
            MenphinaCondition(id + 0x21, 10.5f, "FirstBlush", () => encounter.MenphinaCount("FirstBlush") > 0,
                "Line through center", exit: ExitMenphina("FirstBlush"));
            return;
        }
        Cast(id + 0x30, 1.9f, 2.6f, [31714, 31715]);
        Start(id + 0x40, 2.2f, menphinaDismountedFrost);
        MenphinaCondition(id + 0x50, 3.8f, "FirstBlush", () => encounter.MenphinaCount("FirstBlush") > 0,
            "Line through center", EnterMenphina(MENPHINA_FROST), ExitMenphina("FirstBlush"));
        Add(id + 0x60, 4.2f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        MenphinaCondition(id + 0x70, .2f, MENPHINA_FROST, () => encounter.MenphinaCount(MENPHINA_FROST) > 0,
            "Double cleave", exit: ExitMenphina(MENPHINA_FROST));
    }
    private void MenphinaLightFour(uint id, float delay, bool mounted, bool frost)
    {
        Cast(id, delay, 3, mounted ? [31683] : [31673]);
        Cast(id + 0x10, mounted ? 1.6f : 2.7f, 3, mounted ? [31685] : [31675]);
        MenphinaCondition(id + 0x20, mounted ? .8f : .9f, "LoversBridgeShort",
            () => encounter.MenphinaCasters("LoversBridgeShort") > 0, enter: EnterMenphina("LoversBridgeShort"));
        if (mounted && frost)
        {
            Start(id + 0x30, 3.1f, [31695, 31696]);
            MenphinaCondition(id + 0x40, 2.9f, "LoversBridgeShort", () => encounter.MenphinaCount("LoversBridgeShort") > 0,
                "Moons 1", EnterMenphina(MENPHINA_FROST), ExitMenphina("LoversBridgeShort"));
            Add(id + 0x50, 3.1f, "", () => encounter.Primary?.Actor.Cast == null,
                enter: EnterMenphina("LoversBridgeLong"), hints: ScriptTimelineHint.BossCastEnd);
            MenphinaCondition(id + 0x51, .2f, MENPHINA_FROST, () => encounter.MenphinaCount(MENPHINA_FROST) > 0,
                "Half-arena cleave", exit: ExitMenphina(MENPHINA_FROST));
            MenphinaCondition(id + 0x60, 2.7f, "LoversBridgeLong", () => encounter.MenphinaCount("LoversBridgeLong") > 0,
                "Moons 2", exit: ExitMenphina("LoversBridgeLong"));
            return;
        }
        MenphinaCondition(id + 0x21, 6, "LoversBridgeShort", () => encounter.MenphinaCount("LoversBridgeShort") > 0,
            "Moons 1", exit: ExitMenphina("LoversBridgeShort"));
        if (mounted)
        {
            MenphinaCondition(id + 0x22, 6, "LoversBridgeLong", () => encounter.MenphinaCount("LoversBridgeLong") > 0,
                "Moons 2", EnterMenphina("LoversBridgeLong"), ExitMenphina("LoversBridgeLong"));
            return;
        }
        Start(id + 0x30, 5, [31691, 31692], EnterMenphina("LoversBridgeLong"));
        MenphinaCondition(id + 0x31, 1, "LoversBridgeLong", () => encounter.MenphinaCount("LoversBridgeLong") > 0,
            "Moons 2", EnterMenphina(MENPHINA_FROST), ExitMenphina("LoversBridgeLong"));
        Add(id + 0x32, 5, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        MenphinaCondition(id + 0x33, .2f, MENPHINA_FROST, () => encounter.MenphinaCount(MENPHINA_FROST) > 0,
            "Half-arena cleave", exit: ExitMenphina(MENPHINA_FROST));
    }
    private void MenphinaMirror(uint id, float delay, bool mounted)
    {
        Cast(id, delay, 4, mounted ? [31402] : [31733], EnterMenphina("SilverMirror"), "Puddles");
        if (mounted)
        {
            Cast(id + 0x10, 1.7f, 8, [31703, 31704, 31705, 31706, 31707, 31708],
                EnterMenphina(MENPHINA_FROST, "WinterHalo"), exit: ExitMenphina("SilverMirror"));
            MenphinaCondition(id + 0x12, .2f, MENPHINA_FROST, () => encounter.MenphinaCount(MENPHINA_FROST) > 0,
                "Donut + half-arena cleave / double cleave", exit: ExitMenphina(MENPHINA_FROST, "WinterHalo"));
            return;
        }
        Cast(id + 0x10, 2.7f, 4, [31688], EnterMenphina("Moonset"), exit: ExitMenphina("SilverMirror"));
        MenphinaCondition(id + 0x20, 1, "Moonset", () => encounter.MenphinaCount("Moonset") >= 1, "Jump 1");
        MenphinaCondition(id + 0x21, 2.2f, "Moonset", () => encounter.MenphinaCount("Moonset") >= 2, "Jump 2");
        MenphinaCondition(id + 0x22, 2.2f, "Moonset", () => encounter.MenphinaCount("Moonset") >= 3,
            "Jump 3", exit: ExitMenphina("Moonset"));
        Cast(id + 0x30, 1.5f, 5, [31686], EnterMenphina("WinterHalo"));
        MenphinaCondition(id + 0x32, .3f, "WinterHalo", () => encounter.MenphinaCount("WinterHalo") > 0,
            "Donut", exit: ExitMenphina("WinterHalo"));
    }
    private void MenphinaAdds(uint id, float delay)
    {
        RawCast(id, delay, 3, [31420], "Boss disappears", ScriptTimelineHint.DowntimeStart);
        MenphinaCondition(id + 0x10, 4.5f, "CeremonialPillar", () => encounter.MenphinaActivePillars.Any(), "Adds appear",
            EnterMenphina("CeremonialPillar"), hints: ScriptTimelineHint.DowntimeEnd);
        MenphinaCondition(id + 0x100, 100, "CeremonialPillar", () => !encounter.MenphinaActivePillars.Any(), "Adds enrage",
            EnterMenphina("AncientBlizzard", "KeenMoonbeam"), ExitMenphina("AncientBlizzard", "KeenMoonbeam", "CeremonialPillar"),
            ScriptTimelineHint.DowntimeStart);
        MenphinaCondition(id + 0x110, 11.1f, "RiseOfTheTwinMoons", () => encounter.MenphinaCount("RiseOfTheTwinMoons") > 0,
            "Raidwide", EnterMenphina("RiseOfTheTwinMoons"), ExitMenphina("RiseOfTheTwinMoons"), ScriptTimelineHint.Raidwide);
        Add(id + 0x120, 3.3f, "Boss reappears", () => encounter.Primary?.Actor.Targetable == true,
            hints: ScriptTimelineHint.DowntimeEnd);
    }
    private void BuildMenphina()
    {
        MenphinaBlue(0, 7.2f, false);
        MenphinaLightOne(0x10000, 3.8f, false);
        MenphinaFrost(0x20000, 4.7f);
        MenphinaKiss(0x30000, 5.4f, false);
        MenphinaMirror(0x40000, 3.8f, false);
        MenphinaLightFour(0x50000, 5.5f, false, true);
        MenphinaAdds(0x60000, 7.3f);
        MenphinaFrost(0x100000, 5.4f, true);
        MenphinaOrbit(0x110000, 6.2f);
        MenphinaBlue(0x120000, 8.1f, true);
        MenphinaBeam(0x130000, 3.9f);
        MenphinaChill(0x140000, 3.9f);
        MenphinaRays(0x150000, 6);
        MenphinaLightFour(0x160000, 5.7f, true, false);
        MenphinaMirror(0x170000, 2, true);
        MenphinaLightOne(0x180000, 7.2f, true);
        MenphinaRays(0x190000, 6);
        MenphinaKiss(0x1A0000, 7.6f, true);
        MenphinaLightFour(0x1B0000, 3.9f, true, true);
        MenphinaBlue(0x1C0000, .7f, true);
        MenphinaKiss(0x1D0000, 2.8f, true);
        MenphinaBeam(0x1E0000, 3);
        Add(0xFF0000, 100, "???", () => false);
    }
}
