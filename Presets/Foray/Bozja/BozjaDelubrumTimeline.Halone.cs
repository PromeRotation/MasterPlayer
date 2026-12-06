using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private static readonly uint[] haloneThrustVisuals = [32082, 32083, 32084, 32085];
    private Action EnterHalone(params string[] names) => () =>
    {
        foreach (var name in names) encounter.ActivateHalone(name);
    };
    private Action ExitHalone(params string[] names) => () =>
    {
        foreach (var name in names) encounter.DeactivateHalone(name);
    };
    private void HaloneCondition(uint id, float expected, string component, Func<bool> ready, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, float maxOverdue = 1)
        => Add(id, expected, name, () => !encounter.HaloneHas(component) || ready(), true,
            enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);

    private void HaloneRain(uint id, float delay)
    {
        Cast(id, delay, 4.3f, [32121]);
        HaloneCondition(id + 0x10, .7f, "RainOfSpearsFirst", () => encounter.HaloneCount("RainOfSpearsFirst") > 0, "Raidwide 1",
            EnterHalone("RainOfSpearsFirst"), ExitHalone("RainOfSpearsFirst"), ScriptTimelineHint.Raidwide);
        HaloneCondition(id + 0x11, 2.1f, "RainOfSpearsRest", () => encounter.HaloneCount("RainOfSpearsRest") > 0,
            enter: EnterHalone("RainOfSpearsRest"), hints: ScriptTimelineHint.Raidwide);
        HaloneCondition(id + 0x12, 2.1f, "RainOfSpearsRest", () => encounter.HaloneCount("RainOfSpearsRest") > 1, "Raidwide 3",
            exit: ExitHalone("RainOfSpearsRest"), hints: ScriptTimelineHint.Raidwide);
    }

    private void HaloneTetrapagosResolve(uint id, float delay)
    {
        for (var i = 0; i < 4; ++i)
        {
            var count = i + 1;
            HaloneCondition(id + (uint)i, i == 0 ? delay : i == 3 ? 2.2f : 2, "Tetrapagos",
                () => encounter.HaloneCount("Tetrapagos") >= count, "AOE " + count,
                exit: i == 3 ? ExitHalone("Tetrapagos") : null);
        }
    }

    private void HaloneTetrapagos(uint id, float delay, bool thrust = false)
    {
        Cast(id, delay, 13, thrust ? [32089] : [32069], EnterHalone("Tetrapagos"));
        HaloneTetrapagosResolve(id + 0x10, .8f);
        if (!thrust) return;
        HaloneCondition(id + 0x20, 3.3f, "ThousandfoldThrust", () => encounter.HaloneCount("ThousandfoldThrust") > 0,
            "Safe half start", EnterHalone("ThousandfoldThrust"));
        HaloneCondition(id + 0x30, 4.3f, "ThousandfoldThrust", () => encounter.HaloneCount("ThousandfoldThrust") > 4,
            "Safe half resolve", exit: ExitHalone("ThousandfoldThrust"));
    }

    private void HaloneDoom(uint id, float delay)
    {
        Cast(id, delay, 7, [32941], EnterHalone("DoomSpear"));
        for (var i = 0; i < 3; ++i)
        {
            var count = i + 1;
            HaloneCondition(id + 0x10 + (uint)i, i == 0 ? 1 : 2, "DoomSpear",
                () => encounter.HaloneCount("DoomSpear") >= count, "Tower " + count,
                exit: i == 2 ? ExitHalone("DoomSpear") : null);
        }
    }

    private void HaloneSpears(uint id, float delay)
    {
        Cast(id, delay, 4.3f, [32119], EnterHalone("SpearsThree"));
        HaloneCondition(id + 0x10, .7f, "SpearsThree", () => encounter.HaloneCount("SpearsThree") > 0,
            "Tankbusters", exit: ExitHalone("SpearsThree"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void HaloneThrust(uint id, float delay)
    {
        Cast(id, delay, 5, haloneThrustVisuals, EnterHalone("ThousandfoldThrust"));
        HaloneCondition(id + 0x10, 1.3f, "ThousandfoldThrust", () => encounter.HaloneCount("ThousandfoldThrust") > 0, "Safe half start");
        HaloneCondition(id + 0x20, 4.3f, "ThousandfoldThrust", () => encounter.HaloneCount("ThousandfoldThrust") > 4,
            "Safe half resolve", exit: ExitHalone("ThousandfoldThrust"));
    }

    private void HaloneLochos(uint id, float delay, bool thrust = false)
    {
        Start(id, delay, [32090], EnterHalone(thrust ? "Lochos2" : "Lochos1"));
        Add(id + 1, 5, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        if (!thrust)
        {
            HaloneCondition(id + 0x10, 5.9f, "Lochos", () => encounter.HaloneCount("Lochos") > 0, "Safe quarter start");
            HaloneCondition(id + 0x20, 4.4f, "Lochos", () => encounter.HaloneCount("Lochos") > 8,
                "Safe quarter resolve", exit: ExitHalone("Lochos"));
            return;
        }
        Cast(id + 0x10, 3.5f, 5, haloneThrustVisuals, EnterHalone("ThousandfoldThrust"));
        HaloneCondition(id + 0x20, 1.3f, "ThousandfoldThrust", () => encounter.HaloneCount("ThousandfoldThrust") > 0, "Safe eighth start");
        HaloneCondition(id + 0x30, 4.4f, "Lochos", () => encounter.HaloneCount("Lochos") > 8,
            "Safe eighth resolve", EnterHalone("IceDart"), ExitHalone("ThousandfoldThrust", "Lochos"));
        HaloneCondition(id + 0x40, 4.9f, "IceDart", () => encounter.HaloneCount("IceDart") > 0,
            "Spreads", exit: ExitHalone("IceDart"));
    }

    private void HaloneWill(uint id, float delay)
    {
        Cast(id, delay, 3, [32093]);
        HaloneCondition(id + 0x10, .8f, "WillOfTheFury", () => encounter.HaloneWill.Sequences.Count != 0,
            enter: EnterHalone("WillOfTheFury"));
        Start(id + 0x20, 3.3f, [32099]);
        for (var i = 0; i < 4; ++i)
        {
            var count = i + 1;
            HaloneCondition(id + 0x30 + (uint)i, i == 0 ? 1.7f : 2, "WillOfTheFury",
                () => encounter.HaloneCount("WillOfTheFury") >= count, i == 0 ? "Ring 1" : "",
                enter: i == 1 ? EnterHalone("WrathOfHalone") : null);
        }
        Add(id + 0x40, .3f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        HaloneCondition(id + 0x41, 1, "WrathOfHalone", () => encounter.HaloneCount("WrathOfHalone") > 0,
            "Proximity", exit: ExitHalone("WrathOfHalone"));
        HaloneCondition(id + 0x50, .7f, "WillOfTheFury", () => encounter.HaloneCount("WillOfTheFury") >= 5,
            "Rings resolve", exit: ExitHalone("WillOfTheFury"));
    }

    private void HaloneChalaza(uint id, float delay)
    {
        Cast(id, delay, 3, [32101]);
        Start(id + 0x10, 5.2f, [32069], EnterHalone("IceDart", "IceRondel"));
        HaloneCondition(id + 0x20, 1.6f, "IceDart", () => encounter.HaloneCasters("IceDart") == 0,
            "Stack/spread", EnterHalone("Tetrapagos"), ExitHalone("IceDart", "IceRondel"));
        Add(id + 0x30, 11.4f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        HaloneTetrapagosResolve(id + 0x40, .8f);
    }

    private void HaloneAdds(uint id, float delay)
    {
        HaloneCondition(id + 0x10, delay, "GlacialSpearSmall", () => encounter.HaloneAddsActive(0x3DAE), "Adds appear",
            EnterHalone("GlacialSpearSmall", "Octagons"), hints: ScriptTimelineHint.DowntimeEnd);
        HaloneCondition(id + 0x20, 7.5f, "GlacialSpearLarge", () => encounter.HaloneAddsActive(0x3DAF),
            enter: EnterHalone("GlacialSpearLarge"));
        Add(id + 0x100, 100, "Adds enrage", () => !encounter.HaloneAddsActive(0x3DAE) && !encounter.HaloneAddsActive(0x3DAF), true,
            enter: EnterHalone("IceDart", "Niphas"), exit: () =>
            {
                foreach (var name in new[] { "Niphas", "GlacialSpearSmall", "GlacialSpearLarge", "Octagons" })
                    encounter.DeactivateHalone(name);
                encounter.RestoreHaloneArena();
            }, hints: ScriptTimelineHint.DowntimeStart);
        HaloneCondition(id + 0x200, 8.7f, "FurysAegis", () => encounter.HaloneCount("FurysAegis") > 0, "Raidwide",
            EnterHalone("FurysAegis"), ExitHalone("IceDart"), ScriptTimelineHint.Raidwide, 10);
        var delays = new[] { 7.9f, .5f, .4f, .6f, .6f, 6.3f };
        for (var i = 0; i < 6; ++i)
        {
            var count = i + 2;
            var offset = i == 5 ? 0x220u : 0x210u + (uint)i;
            HaloneCondition(id + offset, delays[i], "FurysAegis", () => encounter.HaloneCount("FurysAegis") >= count,
                i == 0 ? "Multi raidwide start" : i == 5 ? "Multi raidwide resolve" : "",
                exit: i == 5 ? ExitHalone("FurysAegis") : null, hints: ScriptTimelineHint.Raidwide);
        }
        Add(id + 0x300, 8, "Boss reappears", () => encounter.Primary?.Actor.Targetable == true,
            hints: ScriptTimelineHint.DowntimeEnd);
    }

    private void BuildHalone()
    {
        if (encounter.HalonePhase == 0)
        {
            HaloneRain(0, 8.2f);
            HaloneTetrapagos(0x10000, 7);
            HaloneTetrapagos(0x20000, 4.3f);
            HaloneDoom(0x30000, 1.3f);
            HaloneSpears(0x40000, 1.2f);
            HaloneThrust(0x50000, 8.1f);
            HaloneThrust(0x60000, 6.3f);
            HaloneLochos(0x70000, 7.2f);
            HaloneWill(0x80000, 4.4f);
            Add(0x90000, 17.3f, "Boss disappears", () => encounter.Primary?.Actor.Targetable == false,
                hints: ScriptTimelineHint.DowntimeStart);
            return;
        }
        const uint P2 = 0x01000000;
        HaloneAdds(P2, 3.1f);
        HaloneLochos(P2 + 0x10000, 8.2f, true);
        HaloneWill(P2 + 0x20000, 1.7f);
        HaloneTetrapagos(P2 + 0x30000, 4.1f, true);
        HaloneDoom(P2 + 0x40000, 1.4f);
        HaloneRain(P2 + 0x50000, 1.2f);
        HaloneChalaza(P2 + 0x60000, 9.9f);
        HaloneSpears(P2 + 0x70000, 1.3f);
        HaloneLochos(P2 + 0x80000, 6.9f, true);
        HaloneWill(P2 + 0x90000, 1.7f);
        HaloneRain(P2 + 0xA0000, 2.5f);
        Add(P2 + 0xFF0000, 100, "???", () => false);
    }
}
