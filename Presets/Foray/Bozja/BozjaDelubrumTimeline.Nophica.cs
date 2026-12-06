using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterNophica(params string[] names) => () =>
    {
        foreach (var name in names) encounter.ActivateNophica(name);
    };
    private Action ExitNophica(params string[] names) => () =>
    {
        foreach (var name in names) encounter.DeactivateNophica(name);
    };
    private void NophicaCondition(uint id, float expected, string component, Func<bool> ready, string name = "",
        Action? enter = null, Action? exit = null)
        => Add(id, expected, name, () => !encounter.NophicaHas(component) || ready(), true, enter: enter, exit: exit);

    private void NophicaAbundance(uint id, float delay)
        => RawCast(id, delay, 5, [31780], "Raidwide", ScriptTimelineHint.Raidwide);

    private void NophicaGivingLandResolve(uint id, float delay, Action? exit = null)
        => Add(id, delay, "In/out", () => encounter.NophicaCount("SummerShade") + encounter.NophicaCount("SpringFlowers") > 0,
            true, exit: () =>
            {
                ExitNophica("SummerShade", "SpringFlowers")();
                exit?.Invoke();
            });

    private void NophicaGivingLand(uint id, float delay, bool floral = false)
    {
        Start(id, delay, [32792, 32794], floral ? EnterNophica("FloralHaze") : null);
        Add(id + 1, 5, "", () => encounter.Primary?.Actor.Cast == null,
            enter: EnterNophica("SummerShade", "SpringFlowers"), hints: ScriptTimelineHint.BossCastEnd);
        NophicaGivingLandResolve(id + 2, .3f, floral ? ExitNophica("FloralHaze") : null);
    }

    private void NophicaHarvest(uint id, float delay, Action? exit = null)
    {
        Start(id, delay, [31773, 31774]);
        Add(id + 1, 8, "Raidwide", () => encounter.Primary?.Actor.Cast == null, exit: exit,
            hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.BossCastEnd);
    }

    private void NophicaPlenty(uint id, float delay, bool floral = false)
    {
        Cast(id, delay, 2.5f, [31752]);
        if (floral)
        {
            Cast(id + 0x10, 5.2f, 3, [32235]);
            NophicaGivingLand(id + 0x20, 3.2f);
            NophicaGivingLand(id + 0x30, 5, true);
            NophicaHarvest(id + 0x40, 4.9f);
        }
        else
        {
            NophicaGivingLand(id + 0x10, 6.2f);
            NophicaGivingLand(id + 0x20, 6);
            NophicaHarvest(id + 0x30, 4.9f);
        }
    }

    private void NophicaGale(uint id, float delay)
    {
        Cast(id, delay, 4, [31755], EnterNophica("ReapersGale"));
        NophicaCondition(id + 0x10, .5f, "ReapersGale", () => encounter.NophicaCount("ReapersGale") > 0, "Criss-cross 1");
        NophicaCondition(id + 0x20, 2.5f, "ReapersGale", () => encounter.NophicaCasters("ReapersGale") == 0,
            "Criss-cross 2", exit: ExitNophica("ReapersGale"));
    }

    private void NophicaCombination(uint id, float delay)
    {
        Cast(id, delay, 2.5f, [31752]);
        Cast(id + 0x10, 6.2f, 3, [32235]);
        RawCast(id + 0x20, 2.1f, 4, [31769], "Raidwide");
        NophicaCondition(id + 0x30, 1.6f, "Landwaker", () => encounter.NophicaCasters("Landwaker") > 0, enter: EnterNophica("Landwaker"));
        Cast(id + 0x40, 1.5f, 4, [31756, 31757], EnterNophica("ReapersGale"));
        NophicaCondition(id + 0x50, .5f, "ReapersGale", () => encounter.NophicaCount("ReapersGale") > 0, "Criss-cross 1");
        Start(id + 0x60, 1.6f, [32792, 32794]);
        NophicaCondition(id + 0x70, .9f, "ReapersGale", () => encounter.NophicaCasters("ReapersGale") == 0,
            "Puddles + Criss-cross 2", exit: ExitNophica("Landwaker", "ReapersGale"));
        Add(id + 0x80, 4.1f, "", () => encounter.Primary?.Actor.Cast == null,
            enter: EnterNophica("SummerShade", "SpringFlowers", "FloralHaze"), hints: ScriptTimelineHint.BossCastEnd);
        NophicaGivingLandResolve(id + 0x81, .3f);
        Cast(id + 0x100, 2.9f, 4, [31761], EnterNophica("SowingCircle"));
        NophicaCondition(id + 0x110, 1, "SowingCircle", () => encounter.NophicaCount("SowingCircle") > 0, "Exaflare start");
        NophicaGivingLand(id + 0x120, 3.2f);
        NophicaHarvest(id + 0x200, 3.9f, ExitNophica("FloralHaze", "SowingCircle"));
    }

    private void NophicaBreath(uint id, float delay, bool second = false)
    {
        Cast(id, delay, 2.5f, [31775], EnterNophica("MatronsBreath"));
        var count = second ? 6 : 3;
        for (var i = 1; i <= count; ++i)
        {
            var n = i;
            NophicaCondition(id + 0xFu + (uint)i, i == 1 ? 15.5f : second ? 3.5f : 6,
                "MatronsBreath", () => encounter.NophicaCount("MatronsBreath") >= n,
                $"Tower {i}", exit: i == count ? ExitNophica("MatronsBreath") : null);
        }
    }

    private void BuildNophica()
    {
        NophicaAbundance(0, 6.2f);
        NophicaPlenty(0x10000, 6.2f);
        NophicaGale(0x20000, 8.2f);
        NophicaPlenty(0x30000, 2.2f, true);
        NophicaBreath(0x40000, 10.4f);
        NophicaAbundance(0x50000, .6f);
        NophicaCombination(0x60000, 6.2f);
        NophicaBreath(0x70000, 10.3f, true);
        Start(0x80000, .1f, [31766]);
        Add(0x80001, 6, "Stack", () => encounter.Primary?.Actor.Cast == null,
            enter: EnterNophica("Furrow"), exit: ExitNophica("Furrow"), hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.BossCastEnd);
        Start(0x90000, 3.1f, [31778]);
        Add(0x90001, 5, "Tankbusters", () => encounter.Primary?.Actor.Cast == null,
            enter: EnterNophica("HeavensEarth"), exit: ExitNophica("HeavensEarth"), hints: ScriptTimelineHint.Tankbuster | ScriptTimelineHint.BossCastEnd);
        NophicaAbundance(0xA0000, 6.3f);
        NophicaAbundance(0xB0000, 4.2f);
        // The source leaves the final combination timing unverified; keep its exact chain.
        NophicaCombination(0xC0000, 11.2f);
        Add(0xFF0000, 100, "???", () => false);
    }
}
