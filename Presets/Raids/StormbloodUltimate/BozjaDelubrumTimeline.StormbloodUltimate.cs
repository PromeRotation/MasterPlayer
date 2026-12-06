using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterSbUlt(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.ActivateStormbloodUltimateRule(name);
    };

    private Action ExitSbUlt(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.DeactivateStormbloodUltimateRule(name);
    };

    private static Action CombineSbUlt(params Action?[] actions) => () =>
    {
        foreach (var action in actions)
            action?.Invoke();
    };

    private void SbUltCastStart(uint id, Func<BozjaActor?> actor, uint aid, float delay, bool isBoss,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, delay, name, () => actor()?.Actor.Cast != null, overdue: false, actions: [aid], enter: enter, exit: exit,
            hints: hints | (isBoss ? ScriptTimelineHint.BossCastStart : ScriptTimelineHint.None));
    }

    private void SbUltCastStartMulti(uint id, Func<BozjaActor?> actor, uint[] aids, float delay, bool isBoss,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, delay, name, () => actor()?.Actor.Cast != null, overdue: false, actions: aids, enter: enter, exit: exit,
            hints: hints | (isBoss ? ScriptTimelineHint.BossCastStart : ScriptTimelineHint.None));
    }

    private void SbUltCastEnd(uint id, Func<BozjaActor?> actor, float duration, bool isBoss,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, duration, name, () => actor()?.Actor.Cast == null, overdue: false, enter: enter, exit: exit,
            hints: hints | (isBoss ? ScriptTimelineHint.BossCastEnd : ScriptTimelineHint.None));
    }

    private void SbUltCast(uint id, Func<BozjaActor?> actor, uint aid, float delay, float duration, bool isBoss,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        SbUltCastStart(id, actor, aid, delay, isBoss);
        SbUltCastEnd(id + 1, actor, duration, isBoss, name, enter: enter, exit: exit, hints: hints);
    }

    private void SbUltCastMulti(uint id, Func<BozjaActor?> actor, uint[] aids, float delay, float duration, bool isBoss,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        SbUltCastStartMulti(id, actor, aids, delay, isBoss);
        SbUltCastEnd(id + 1, actor, duration, isBoss, name, enter: enter, exit: exit, hints: hints);
    }

    private void SbUltTargetable(uint id, Func<BozjaActor?> actor, bool targetable, float delay,
        string name = "", Action? enter = null, Action? exit = null)
    {
        Add(id, delay, name, () => actor()?.Actor.Targetable == targetable, overdue: false, enter: enter, exit: exit);
    }

    private void SbUltCond(uint id, float expected, string name, Func<bool> ready,
        Action? enter = null, Action? exit = null, float maxOverdue = 1f, ScriptTimelineHint hints = ScriptTimelineHint.None, float checkDelay = 0f)
    {
        Add(id, expected, name, checkDelay > 0f ? () => Elapsed >= checkDelay && ready() : ready, overdue: true, maxOverdue: maxOverdue, enter: enter, exit: exit, hints: hints);
    }

    private void BuildUWU()
    {
        Func<BozjaActor?> garuda = encounter.UwuGaruda;
        Func<BozjaActor?> ifrit = encounter.UwuIfrit;
        Func<BozjaActor?> titan = encounter.UwuTitan;
        Func<BozjaActor?> lahabrea = encounter.UwuLahabrea;
        Func<BozjaActor?> ultima = encounter.UwuUltima;

        void P1Slipstream(uint id, float delay, Action? enter = null)
            => SbUltCast(id, garuda, 11091u, delay, 2.5f, true, "Slipstream",
                enter: CombineSbUlt(EnterSbUlt("P1Slipstream"), enter),
                exit: ExitSbUlt("P1Slipstream"));

        void P1GarudaFeatherRainRaidwide(uint id, float delay, uint raidwide, string name = "Feathers", Action? extraStart = null)
        {
            SbUltTargetable(id, garuda, false, delay, "Disappear", enter: extraStart);
            SbUltCond(id + 1, 1.6f, "", () => encounter.UwuFeatherRainActive, enter: EnterSbUlt("P1FeatherRain"));
            SbUltCond(id + 2, 1f, name, () => !encounter.UwuFeatherRainActive, exit: ExitSbUlt("P1FeatherRain"));
            SbUltTargetable(id + 3, garuda, true, 1.7f, "Reappear");
            SbUltCast(id + 0x10, garuda, raidwide, 0.1f, 3f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        }

        void P1SistersFeatherRain(uint id, float delay, Action? extraEnter = null, Action? extraExit = null)
        {
            SbUltCond(id, delay, "Feathers bait", () => encounter.UwuFeatherRainPredicted,
                enter: CombineSbUlt(EnterSbUlt("P1FeatherRain"), extraEnter), exit: extraExit);
            SbUltCond(id + 1, 1.5f, "", () => encounter.UwuFeatherRainActive);
            SbUltCond(id + 2, 1f, "Feathers", () => !encounter.UwuFeatherRainActive, exit: ExitSbUlt("P1FeatherRain"));
        }

        void P1SlipstreamMistralSong(uint id, float delay)
        {
            SbUltCastStart(id, garuda, 11091u, delay, true, enter: EnterSbUlt("P1MistralSongBoss"));
            SbUltCastEnd(id + 1, garuda, 2.5f, true, "Slipstream",
                enter: EnterSbUlt("P1Slipstream"), exit: ExitSbUlt("P1Slipstream"));
            SbUltCond(id + 0x10, 2.7f, "Mistral song", () => encounter.UwuMistralBossCasts > 0,
                exit: ExitSbUlt("P1MistralSongBoss"));
        }

        void P1Adds1(uint id, float delay)
        {
            SbUltCond(id, delay, "Adds", () => encounter.UwuPlumesActive);
            P1Slipstream(id + 0x10, 1.8f);
            SbUltCond(id + 0x20, 3.5f, "Cleave + Cyclone 1", () => encounter.UwuDownburstCasts > 0,
                enter: EnterSbUlt("P1Downburst"), exit: ExitSbUlt("P1Downburst"));
            P1GarudaFeatherRainRaidwide(id + 0x1000, 7.3f, 11092u, "Cyclone 2 + Feathers");
        }

        void P1Frictions(uint id, float delay)
        {
            SbUltCast(id, garuda, 11080u, delay, 2f, true, "Friction 1");
            SbUltCast(id + 0x10, garuda, 11080u, 4.2f, 2f, true, "Friction 2");
        }

        void P1MistralSongEyeWickedFeathers(uint id, float delay)
        {
            SbUltCastStart(id, garuda, 11086u, delay, true,
                enter: EnterSbUlt("P1MistralSongAdds", "P1EyeOfTheStorm"));
            SbUltCond(id + 1, 2.5f, "Mistral song", () => encounter.UwuMistralAddsCasts > 0,
                enter: EnterSbUlt("P1WickedWheel"), exit: ExitSbUlt("P1MistralSongAdds"));
            SbUltCastEnd(id + 2, garuda, 0.5f, true,
                exit: ExitSbUlt("P1EyeOfTheStorm", "P1WickedWheel"));
            P1SistersFeatherRain(id + 0x10, 1.6f);
            SbUltCond(id + 0x20, 1.5f, "Whirlwind", () => encounter.UwuWhirlwindCastersCount == 0);
        }

        void P1Adds2(uint id, float delay)
        {
            SbUltCond(id, delay, "Adds", () => encounter.UwuPlumesActive);
            SbUltCastStart(id + 0x10, garuda, 11091u, 7.8f, true);
            SbUltCastEnd(id + 0x11, garuda, 2.5f, true, "Slipstream",
                enter: EnterSbUlt("P1Slipstream", "P1EyeOfTheStorm", "P1Mesohigh"),
                exit: ExitSbUlt("P1Slipstream"));
            SbUltCond(id + 0x20, 3.5f, "Cleave + Mesohigh", () => encounter.UwuDownburstCasts > 0,
                enter: EnterSbUlt("P1Downburst"),
                exit: ExitSbUlt("P1Downburst", "P1EyeOfTheStorm", "P1Mesohigh"));
        }

        void P1AwakenedWickedWheelDownburst(uint id, float delay)
        {
            SbUltCast(id, garuda, 11086u, delay, 3f, true, "Out", enter: EnterSbUlt("P1WickedWheel"));
            SbUltCond(id + 2, 2.1f, "In", () => encounter.UwuWickedWheelDone("P1WickedWheel"),
                exit: ExitSbUlt("P1WickedWheel"));
            SbUltCond(id + 0x10, 2.8f, "Cleave", () => encounter.UwuDownburstCasts > 0,
                enter: EnterSbUlt("P1Downburst"), exit: ExitSbUlt("P1Downburst"));
        }

        void P1Enrage(uint id, float delay)
        {
            SbUltTargetable(id, garuda, false, delay, "Disappear");
            SbUltCond(id + 1, 1.6f, "", () => encounter.UwuFeatherRainActive, enter: EnterSbUlt("P1FeatherRain"));
            SbUltCond(id + 2, 1f, "", () => !encounter.UwuFeatherRainActive, exit: ExitSbUlt("P1FeatherRain"));
            SbUltCast(id + 0x10, garuda, 11093u, 1.8f, 3f, true, "Enrage");
        }

        void P2Incinerate(uint id, float delay)
        {
            SbUltCond(id, delay, "Incinerate 1", () => encounter.UwuIncinerateCasts > 0, enter: EnterSbUlt("P2Incinerate"));
            SbUltCond(id + 1, 3.1f, "Incinerate 2", () => encounter.UwuIncinerateCasts > 1);
            SbUltCond(id + 2, 4.1f, "Incinerate 3", () => encounter.UwuIncinerateCasts > 2, exit: ExitSbUlt("P2Incinerate"));
        }

        void P3RockMountain(uint id, float delay, bool longDelay)
        {
            SbUltCond(id, delay, "Cleave 1", () => encounter.UwuRockBusterCasts > 0,
                enter: EnterSbUlt("P3RockBuster"), exit: ExitSbUlt("P3RockBuster"), hints: ScriptTimelineHint.Tankbuster);
            SbUltCond(id + 1, longDelay ? 4.1f : 3.1f, "Cleave 2", () => encounter.UwuMountainBusterCasts > 0,
                enter: EnterSbUlt("P3MountainBuster"), exit: ExitSbUlt("P3MountainBuster"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P3WeightFirst(uint id, float delay, string name)
        {
            SbUltCast(id, titan, 11108u, delay, 2.5f, true, enter: EnterSbUlt("P3WeightOfTheLand"));
            SbUltCond(id + 0x10, 0.5f, name, () => encounter.UwuWeightCasts > 0);
        }

        void P3LandslideNormal(uint id, float delay, string name = "Landslide", Action? extraEnter = null, Action? extraExit = null)
            => SbUltCast(id, titan, 11119u, delay, 2.2f, true, name,
                enter: CombineSbUlt(EnterSbUlt("P3Landslide"), extraEnter),
                exit: CombineSbUlt(ExitSbUlt("P3Landslide"), extraExit));

        void P3LandslideAwakened(uint id, float delay, Action? extraExit = null)
        {
            SbUltCastMulti(id, titan, [11119u, 11121u], delay, 2.2f, true, "Landslide (awakened)",
                enter: EnterSbUlt("P3Landslide"), exit: extraExit);
            SbUltCond(id + 0x10, 2f, "Landslide second hit", () => encounter.UwuLandslideAwakenedDone("P3Landslide"),
                exit: ExitSbUlt("P3Landslide"));
        }

        void P3GeocrushSide(uint id, float delay, Action? extraExit = null)
        {
            SbUltTargetable(id, titan, false, delay, "Disappear");
            SbUltCast(id + 1, titan, 11110u, 2.2f, 3f, true, "Proximity");
            SbUltTargetable(id + 3, titan, true, 2.4f, "Reappear", exit: extraExit);
        }

        void P3Tumult(uint id, float delay, uint numHits, Action? extraExit = null)
        {
            SbUltCond(id, delay, "Raidwide 1", () => encounter.UwuTumultCasts > 0,
                enter: EnterSbUlt("P3Tumult"), hints: ScriptTimelineHint.Raidwide);
            SbUltCond(id + numHits - 1, 0.1f + 1.1f * (numHits - 1), $"Raidwide {numHits}", () => encounter.UwuTumultCasts >= numHits,
                exit: CombineSbUlt(ExitSbUlt("P3Tumult"), extraExit), hints: ScriptTimelineHint.Raidwide);
        }

        void P4HomingLasers(uint id, float delay)
            => SbUltCast(id, ultima, 11131u, delay, 3f, true, "Tankbuster",
                enter: EnterSbUlt("P4HomingLasers"), exit: ExitSbUlt("P4HomingLasers"),
                hints: ScriptTimelineHint.Tankbuster);

        void P5PrimalGaruda(uint id, float delay)
        {
            SbUltCast(id, ultima, 11475u, delay, 2f, true);
            SbUltCast(id + 0x10, garuda, 11086u, 4.3f, 3f, false, "Out", enter: EnterSbUlt("P4WickedWheel"));
            SbUltCond(id + 0x20, 2.1f, "In", () => !encounter.UwuWickedWheelActive("P4WickedWheel"),
                exit: ExitSbUlt("P4WickedWheel"));
            SbUltCast(id + 0x30, garuda, 11093u, 1.8f, 3f, false, "Raidwide",
                enter: EnterSbUlt("P1FeatherRain"), hints: ScriptTimelineHint.Raidwide);
        }

        void P5PrimalIfrit(uint id, float delay)
        {
            SbUltCast(id, ultima, 11476u, delay, 2f, true);
            SbUltCast(id + 0x10, ifrit, 11097u, 4.3f, 2.5f, false,
                enter: EnterSbUlt("P2Eruption", "P2CrimsonCyclone"));
            SbUltCond(id + 0x20, 0.5f, "Eruptions + Charges", () => encounter.UwuEruptionCasts > 0,
                exit: ExitSbUlt("P2Eruption", "P2CrimsonCyclone"));
            SbUltCast(id + 0x30, ifrit, 11102u, 5f, 3f, false, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        }

        void P5PrimalTitan(uint id, float delay)
        {
            SbUltCast(id, ultima, 11477u, delay, 2f, true);
            SbUltCond(id + 0x10, 2.2f, "Puddles x3", () => encounter.UwuWeightCastersCount > 0,
                enter: EnterSbUlt("P3WeightOfTheLand"));
            SbUltCast(id + 0x30, titan, 11152u, 9.1f, 3f, false, "Raidwide",
                exit: ExitSbUlt("P3WeightOfTheLand"), hints: ScriptTimelineHint.Raidwide);
        }

        void P5Enrage(uint id, float delay)
        {
            SbUltTargetable(id, ultima, false, delay, "Disappear");
            SbUltTargetable(id + 1, ultima, true, 4.3f, "Reappear");
            Add(id + 2, 10f, "Enrage", () => Elapsed >= 10f, overdue: false);
            Add(id + 3, 100f, "???", () => false);
        }

        void BuildFork(Action<uint> build, uint seq)
        {
            steps.RemoveRange(index + 1, steps.Count - (index + 1));
            build(seq << 24);
        }

        if (encounter.StormbloodUltimatePhase == 0)
        {
            P1SlipstreamMistralSong(0u, 5.2f);
            P1Adds1(0x10000u, 8.5f);
            P1Frictions(0x20000u, 7.4f);
            P1GarudaFeatherRainRaidwide(0x30000u, 12.1f, 11093u);
            P1SistersFeatherRain(0x40000u, 13.7f);
            P1MistralSongEyeWickedFeathers(0x50000u, 4.4f);
            P1Adds2(0x60000u, 5.7f);
            P1SistersFeatherRain(0x70000u, 2f);
            P1Slipstream(0x80000u, 10f);
            P1AwakenedWickedWheelDownburst(0x90000u, 5.5f);
            P1Slipstream(0xA0000u, 5.5f);
            P1Enrage(0xB0000u, 9.4f);
            Add(0xB0020u, 100f, "???", () => false);
        }
        else if (encounter.StormbloodUltimatePhase == 1)
        {
            SbUltCond(0u, 4.2f, "", () => encounter.UwuCrimsonPredicted,
                enter: EnterSbUlt("P2CrimsonCyclone", "P2RadiantPlume"));
            SbUltCond(0x10u, 5.1f, "Charge", () => encounter.UwuCycloneCasts > 0,
                exit: ExitSbUlt("P2CrimsonCyclone"));
            SbUltCond(0x20u, 1f, "Plumes", () => encounter.UwuPlumeCasts > 0,
                exit: ExitSbUlt("P2RadiantPlume"));
            SbUltCond(0x100u, 3.2f, "Ifrit appears", () => ifrit() != null);
            SbUltCast(0x200u, ifrit, 11102u, 0.1f, 3f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide);

            SbUltCond(0x10000u, 8.2f, "Knockback", () => encounter.UwuVulcanCasts > 0,
                enter: EnterSbUlt("P2VulcanBurst"), exit: ExitSbUlt("P2VulcanBurst"));
            P2Incinerate(0x20000u, 2.8f);

            SbUltCond(0x30000u, 7.2f, "Nails spawn", () => encounter.UwuNailsActive);
            SbUltCast(0x30100u, ifrit, 11099u, 5.2f, 2f, true, "Searing wind start");
            SbUltCastStart(0x30110u, ifrit, 11097u, 3.2f, true, "Eruption baits",
                enter: EnterSbUlt("P2Eruption"));
            SbUltCastEnd(0x30111u, ifrit, 2.5f, true);
            SbUltCond(0x30120u, 6.5f, "", () => encounter.UwuEruptionCasts >= 8,
                exit: ExitSbUlt("P2Eruption"));
            SbUltCond(0x30130u, 5.8f, "Searing wind end", () => !encounter.UwuSearingWindActive);
            SbUltTargetable(0x30200u, ifrit, false, 5.1f, "Disappear");
            SbUltTargetable(0x30201u, ifrit, true, 4.3f, "Reappear");
            SbUltCast(0x30210u, ifrit, 11102u, 0.1f, 3f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide);

            SbUltCast(0x40000u, ifrit, 11099u, 6.3f, 2f, true, "Searing wind 1 start");
            SbUltCastStart(0x40010u, ifrit, 11097u, 3.2f, true, "Eruption baits",
                enter: EnterSbUlt("P2Eruption"));
            SbUltCastEnd(0x40021u, ifrit, 2.5f, true);
            SbUltCond(0x40030u, 2.5f, "", () => encounter.UwuCrimsonPredicted,
                enter: EnterSbUlt("P2CrimsonCyclone"));
            SbUltCond(0x40040u, 4f, "", () => encounter.UwuEruptionCasts >= 8,
                exit: ExitSbUlt("P2Eruption"));
            SbUltCond(0x40050u, 1f, "Charges", () => encounter.UwuCycloneCasts > 0,
                exit: ExitSbUlt("P2CrimsonCyclone"));

            SbUltCast(0x41000u, ifrit, 11099u, 2.9f, 2f, true, "Searing wind 2 start");
            SbUltCond(0x41010u, 5.1f, "", () => encounter.UwuFlamingCrushActive("P2FlamingCrush"),
                enter: EnterSbUlt("P2FlamingCrush"));
            SbUltCond(0x41020u, 5.1f, "Stack", () => !encounter.UwuFlamingCrushActive("P2FlamingCrush"),
                exit: ExitSbUlt("P2FlamingCrush"));

            SbUltTargetable(0x42000u, ifrit, false, 4.1f, "Disappear");
            SbUltCond(0x42001u, 2.3f, "", () => encounter.UwuCrimsonPredicted,
                enter: EnterSbUlt("P2CrimsonCyclone"));
            SbUltTargetable(0x42100u, ifrit, true, 13.5f, "Awakened charges + Reappear",
                exit: ExitSbUlt("P2CrimsonCyclone"));

            P2Incinerate(0x50000u, 4.2f);
            Add(0xFF0000u, 100f, "???", () => false);
        }
        else if (encounter.StormbloodUltimatePhase == 2)
        {
            SbUltCast(0u, titan, 11517u, 2.2f, 3f, true, "Proximity",
                enter: EnterSbUlt("P3Geocrush1"), exit: ExitSbUlt("P3Geocrush1"));
            SbUltTargetable(0x10u, titan, true, 2.4f, "Titan appears");
            SbUltCast(0x20u, titan, 11152u, 0.1f, 3f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide);

            P3RockMountain(0x10000u, 8.2f, false);

            P3WeightFirst(0x20000u, 2.1f, "Puddles x2");
            P3GeocrushSide(0x21000u, 3f, ExitSbUlt("P3WeightOfTheLand"));

            SbUltCast(0x30000u, titan, 11111u, 2.2f, 4f, true, "Knockback",
                enter: EnterSbUlt("P3Upheaval", "P3Burst"), exit: ExitSbUlt("P3Upheaval"));
            SbUltCond(0x30010u, 2.1f, "", () => encounter.UwuGaolsTargetSelection, enter: EnterSbUlt("P3Gaols"));
            SbUltCond(0x30011u, 0.4f, "", () => encounter.UwuBurstCasts > 0, exit: ExitSbUlt("P3Burst"));
            P3LandslideNormal(0x30020u, 1.8f, "Landslide 1", extraEnter: EnterSbUlt("P3Burst"));
            P3LandslideNormal(0x30030u, 2.3f, "Landslide 2", extraExit: ExitSbUlt("P3Burst"));
            P3Tumult(0x31000u, 2.1f, 8u, ExitSbUlt("P3Gaols"));

            P3WeightFirst(0x40000u, 5.1f, "Puddles x2");
            P3LandslideAwakened(0x41000u, 2.8f, ExitSbUlt("P3WeightOfTheLand"));

            P3GeocrushSide(0x50000u, 4.4f);

            P3LandslideAwakened(0x60000u, 12.3f);
            P3Tumult(0x70000u, 3.2f, 6u);
            P3RockMountain(0x80000u, 2.2f, true);

            SbUltCond(0x90000u, 4.2f, "", () => encounter.UwuWeightCastersCount > 0, enter: EnterSbUlt("P3WeightOfTheLand"));
            SbUltCond(0x90001u, 3f, "Puddles x3", () => encounter.UwuWeightCasts > 0, enter: EnterSbUlt("P3Burst"));
            P3LandslideAwakened(0x91000u, 3.3f, ExitSbUlt("P3WeightOfTheLand"));
            SbUltCond(0x92000u, 2.1f, "Central bombs", () => encounter.UwuBurstCasts >= 4, exit: ExitSbUlt("P3Burst"));

            P3RockMountain(0xA0000u, 4.2f, true);

            P3WeightFirst(0xB0000u, 2.1f, "Puddles x3");
            P3Tumult(0xB0100u, 7.6f, 8u, ExitSbUlt("P3WeightOfTheLand"));

            SbUltTargetable(0xC0000u, titan, false, 8f, "Disappear");
            SbUltCast(0xC0010u, titan, 11152u, 4.4f, 3f, true, "Enrage");
            Add(0xC0020u, 100f, "???", () => false);
        }
        else if (encounter.StormbloodUltimatePhase == 3)
        {
            SbUltCond(0u, 9.1f, "Proximity", () => encounter.UwuFreefireCasts > 0,
                enter: EnterSbUlt("P4Freefire"), exit: ExitSbUlt("P4Freefire"));
            SbUltCond(0x1000u, 2.2f, "Caster LB", () => encounter.UwuMagitekBitsActive,
                enter: EnterSbUlt("P4MagitekBits"));
            SbUltCond(0x2000u, 11.5f, "Heal LB", () => encounter.UwuBlightCasts > 0,
                enter: EnterSbUlt("P4Blight"), exit: ExitSbUlt("P4Blight"), maxOverdue: 10f);
            SbUltTargetable(0x3000u, lahabrea, true, 9.1f, "Melee LB", exit: ExitSbUlt("P4MagitekBits"));
            SbUltCast(0x4000u, ultima, 11147u, 18f, 5f, true, "Tank LB");

            SbUltTargetable(0x10000u, ultima, true, 39.7f, "Ultima appears");
            SbUltCast(0x10010u, ultima, 11143u, 0.1f, 4f, true, "Raidwide",
                enter: EnterSbUlt("P4ViscousAetheroplasmApply"), hints: ScriptTimelineHint.Raidwide);
            SbUltCond(0x10020u, 2.2f, "Aetheroplasm apply", () => encounter.UwuAetherApplyCasts > 0,
                enter: EnterSbUlt("P4ViscousAetheroplasmResolve"), exit: ExitSbUlt("P4ViscousAetheroplasmApply"));
            P4HomingLasers(0x10030u, 3.2f);
            SbUltCond(0x10040u, 4.9f, "Aetheroplasm resolve", () => !encounter.UwuAetherResolveActive,
                exit: ExitSbUlt("P4ViscousAetheroplasmResolve"));

            SbUltCast(0x20000u, ultima, 11126u, 3.2f, 3f, true);
            SbUltTargetable(0x20010u, ultima, false, 4.4f, "Disappear (predation)");
            SbUltCond(0x20020u, 2.2f, "", () => encounter.UwuPredationPredicted,
                enter: EnterSbUlt("P4UltimatePredation", "P4WickedWheel", "P4CrimsonCyclone", "P4Landslide", "P4CeruleumVent"));
            SbUltCond(0x20030u, 8.1f, "Predation 1", () => encounter.UwuPredationSecond);
            SbUltCond(0x20040u, 2.1f, "Predation 2", () => encounter.UwuPredationDone,
                exit: ExitSbUlt("P4UltimatePredation", "P4WickedWheel", "P4CrimsonCyclone", "P4Landslide", "P4CeruleumVent"));
            SbUltCond(0x20051u, 4.3f, "", () => encounter.UwuFeatherRainActive, enter: EnterSbUlt("P1FeatherRain"));
            SbUltCond(0x20052u, 1f, "Feathers", () => !encounter.UwuFeatherRainActive, exit: ExitSbUlt("P1FeatherRain"));

            SbUltTargetable(0x30000u, ultima, true, 2f, "Reappear");
            SbUltCast(0x30010u, ultima, 11476u, 3.2f, 2f, true);
            SbUltCastStart(0x31000u, ifrit, 11097u, 4.3f, false, "Eruption baits",
                enter: EnterSbUlt("P2Eruption"));
            SbUltCastEnd(0x31001u, ifrit, 2.5f, false);
            SbUltCast(0x31010u, ultima, 11477u, 2.4f, 2f, true);
            SbUltCond(0x31020u, 2.1f, "", () => encounter.UwuEruptionCasts >= 8,
                enter: EnterSbUlt("P2InfernalFetters"), exit: ExitSbUlt("P2Eruption"));
            SbUltCast(0x32000u, ultima, 11133u, 1.1f, 3.2f, true, enter: EnterSbUlt("P2RadiantPlume"));
            SbUltCond(0x32010u, 0.8f, "Outer plumes", () => encounter.UwuPlumeCasts > 0,
                enter: EnterSbUlt("P3Burst"), exit: ExitSbUlt("P2RadiantPlume"));
            SbUltCastStart(0x33000u, titan, 11121u, 1.4f, false);
            SbUltCastStart(0x33001u, ultima, 11134u, 0.6f, true, enter: EnterSbUlt("P3Landslide"));
            SbUltCastEnd(0x33002u, titan, 1.6f, false, "Landslides first");
            SbUltCastEnd(0x33003u, ultima, 0.6f, true);
            SbUltCond(0x33004u, 1.4f, "Landslides last", () => !encounter.UwuLandslideActive("P3Landslide"),
                enter: EnterSbUlt("P4ViscousAetheroplasmApply"), exit: ExitSbUlt("P3Landslide"));
            SbUltCast(0x34000u, ultima, 11475u, 1.8f, 2f, true);
            SbUltCond(0x34010u, 2.1f, "Aetheroplasm apply", () => encounter.UwuAetherApplyCasts > 0,
                enter: EnterSbUlt("P4ViscousAetheroplasmResolve"), exit: ExitSbUlt("P4ViscousAetheroplasmApply"));
            SbUltCond(0x35000u, 2.1f, "", () => encounter.UwuWickedWheelCount("P1WickedWheel") > 0,
                enter: EnterSbUlt("P1WickedWheel"));
            SbUltCastStart(0x35001u, garuda, 11092u, 2f, false);
            SbUltCond(0x35002u, 1f, "Wheels", () => encounter.UwuWickedWheelCasts > 0,
                exit: ExitSbUlt("P3Burst", "P1WickedWheel"));
            SbUltCastEnd(0x35003u, garuda, 2f, false, "Raidwide", hints: ScriptTimelineHint.Raidwide);

            SbUltCastStart(0x36000u, ultima, 11131u, 2f, true, enter: EnterSbUlt("P1FeatherRain"));
            SbUltCond(0x36001u, 1.3f, "Feathers 1", () => encounter.UwuFeatherRainCasts > 0,
                enter: EnterSbUlt("P4HomingLasers"), exit: ExitSbUlt("P1FeatherRain"));
            SbUltCond(0x36002u, 0.7f, "Aetheroplasm resolve", () => !encounter.UwuAetherResolveActive,
                enter: EnterSbUlt("P1FeatherRain"), exit: ExitSbUlt("P4ViscousAetheroplasmResolve"));
            SbUltCastEnd(0x36003u, ultima, 0.9f, true, "Tankbuster",
                exit: ExitSbUlt("P4HomingLasers"), hints: ScriptTimelineHint.Tankbuster);
            SbUltCond(0x36004u, 1.9f, "Feathers 2", () => encounter.UwuFeatherRainCasts > 0,
                exit: ExitSbUlt("P1FeatherRain", "P2InfernalFetters"));

            SbUltCast(0x40000u, ultima, 11596u, 2.3f, 3f, true);
            SbUltTargetable(0x40010u, ultima, false, 4.5f, "Disappear (annihilation)");
            SbUltTargetable(0x40020u, ultima, true, 4.3f, "Reappear",
                enter: EnterSbUlt("P3WeightOfTheLand", "P4FlamingCrush"));
            SbUltCond(0x40021u, 0f, "", () => encounter.UwuFlamingCrushActive("P4FlamingCrush"));
            SbUltCond(0x40030u, 5.1f, "Stack", () => !encounter.UwuFlamingCrushActive("P4FlamingCrush"),
                enter: EnterSbUlt("P1EyeOfTheStorm"), exit: ExitSbUlt("P4FlamingCrush"));
            SbUltCond(0x40040u, 3.2f, "Tether 1 resolve", () => encounter.UwuMesohighCasts > 0,
                enter: EnterSbUlt("P1Mesohigh", "P4UltimateAnnihilation", "P2SearingWind"),
                exit: ExitSbUlt("P1EyeOfTheStorm", "P1Mesohigh"));
            SbUltCond(0x40050u, 2.1f, "Feathers bait", () => encounter.UwuFeatherRainPredicted,
                enter: EnterSbUlt("P1FeatherRain"), exit: ExitSbUlt("P3WeightOfTheLand"));
            SbUltCastStart(0x40060u, ifrit, 11103u, 4.1f, false);
            SbUltCastStart(0x40061u, titan, 11121u, 1.5f, false,
                enter: EnterSbUlt("P2CrimsonCyclone"), exit: ExitSbUlt("P1FeatherRain"));
            SbUltCastEnd(0x40062u, ifrit, 1.5f, false, "Diag charge", enter: EnterSbUlt("P3Landslide"));
            SbUltCastEnd(0x40063u, titan, 0.7f, false, "Landslide 1");
            SbUltCond(0x40064u, 1.4f, "", () => !encounter.UwuCrimsonPredicted, exit: ExitSbUlt("P2CrimsonCyclone"));
            SbUltCond(0x40065u, 0.7f, "", () => !encounter.UwuLandslideActive("P3Landslide"), exit: ExitSbUlt("P3Landslide"));

            SbUltCastStart(0x40070u, ultima, 11143u, 4.3f, true,
                enter: EnterSbUlt("P1Mesohigh", "P1EyeOfTheStorm"), exit: ExitSbUlt("P1EyeOfTheStorm"));
            SbUltCond(0x40071u, 1.1f, "Tether 2 resolve", () => encounter.UwuMesohighCasts > 0,
                exit: ExitSbUlt("P1Mesohigh"));
            SbUltCond(0x40082u, 2.1f, "Feathers bait", () => encounter.UwuFeatherRainPredicted,
                enter: EnterSbUlt("P1FeatherRain"));
            SbUltCastEnd(0x40073u, ultima, 0.7f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide);
            SbUltCond(0x40074u, 1.8f, "", () => encounter.UwuFeatherRainCasts > 0, exit: ExitSbUlt("P1FeatherRain"));

            SbUltTargetable(0x40080u, ultima, false, 2.3f, "Disappear");
            SbUltTargetable(0x40081u, ultima, true, 4.3f, "Reappear");
            SbUltCond(0x40090u, 2.3f, "", () => !encounter.UwuSearingWindActive,
                enter: EnterSbUlt("P1EyeOfTheStorm"), exit: ExitSbUlt("P2SearingWind"));
            SbUltCond(0x40091u, 1.1f, "Annihilation resolve", () => encounter.UwuEyeCasts > 0,
                exit: ExitSbUlt("P4UltimateAnnihilation", "P1EyeOfTheStorm"));

            P4HomingLasers(0x50000u, 0.7f);
            SbUltCastStart(0x50100u, ultima, 11133u, 7.3f, true, enter: EnterSbUlt("P1EyeOfTheStorm"));
            SbUltCastEnd(0x50101u, ultima, 3.2f, true,
                enter: EnterSbUlt("P2RadiantPlume", "P4DiffractiveLaser"), exit: ExitSbUlt("P1EyeOfTheStorm"));
            SbUltCond(0x50102u, 0.8f, "Inner plumes", () => encounter.UwuPlumeCasts > 0, exit: ExitSbUlt("P2RadiantPlume"));
            SbUltCond(0x50200u, 2.5f, "Tankbuster", () => encounter.UwuDiffractiveCasts > 0, exit: ExitSbUlt("P4DiffractiveLaser"));
            SbUltCond(0x50300u, 3f, "", () => encounter.UwuEyeCastersCount > 0,
                enter: EnterSbUlt("P1EyeOfTheStorm", "P4VulcanBurst"));
            SbUltCond(0x50301u, 1f, "Knockback", () => encounter.UwuVulcanCasts > 0, exit: ExitSbUlt("P4VulcanBurst"));
            SbUltCond(0x50302u, 2f, "", () => encounter.UwuEyeCasts > 0, exit: ExitSbUlt("P1EyeOfTheStorm"));
            P4HomingLasers(0x50400u, 2.8f);
            SbUltCond(0x50500u, 3.1f, "", () => encounter.UwuEyeCastersCount > 0,
                enter: EnterSbUlt("P1EyeOfTheStorm", "P4VulcanBurst", "P4DiffractiveLaser"));
            SbUltCond(0x50501u, 1f, "Knockback", () => encounter.UwuVulcanCasts > 0, exit: ExitSbUlt("P4VulcanBurst"));
            SbUltCond(0x50502u, 2f, "", () => encounter.UwuEyeCasts > 0, exit: ExitSbUlt("P1EyeOfTheStorm"));
            SbUltCond(0x50600u, 1.5f, "Tankbuster", () => encounter.UwuDiffractiveCasts > 0, exit: ExitSbUlt("P4DiffractiveLaser"));

            Add(0x60000u, 3.1f, "Suppression start", () => Elapsed >= 3.1f, overdue: false);
            Add(0x60001u, 100f, "???", () => false);
        }
        else if (encounter.StormbloodUltimatePhase == 4)
        {
            SbUltCast(0u, ultima, 11597u, 0f, 3f, true);
            SbUltTargetable(0x10u, ultima, false, 4.4f, "Disappear (suppression)");
            SbUltCast(0x20u, ifrit, 11097u, 4.4f, 2.5f, false,
                enter: EnterSbUlt("P2Eruption", "P1MistralSongAdds"));
            SbUltCastStart(0x30u, ultima, 11138u, 3.5f, true);
            SbUltCond(0x31u, 0.1f, "Mistral song", () => encounter.UwuMistralAddsCasts > 0,
                exit: ExitSbUlt("P1MistralSongAdds"));
            SbUltCastStart(0x32u, garuda, 11150u, 0.3f, false);
            SbUltCastEnd(0x40u, ultima, 1.6f, true, enter: EnterSbUlt("P5MistralSongCone"));
            SbUltCond(0x41u, 0.2f, "Feathers bait 1", () => encounter.UwuFeatherRainPredicted,
                enter: EnterSbUlt("P1FeatherRain"));
            SbUltCastEnd(0x42u, garuda, 0.2f, false, exit: ExitSbUlt("P5MistralSongCone"));
            SbUltCond(0x50u, 0.6f, "", () => encounter.UwuEruptionCastersCount == 0,
                exit: ExitSbUlt("P2Eruption"));
            SbUltCastStartMulti(0x60u, ultima, [11140u, 11141u, 11142u], 1.2f, true, "Feathers bait 2",
                enter: EnterSbUlt("P5LightPillar", "P1GreatWhirlwind"));
            SbUltCond(0x61u, 0.5f, "", () => encounter.UwuFeatherRainCasts > 0);
            SbUltCond(0x62u, 1.5f, "", () => encounter.UwuWhirlwindCasts > 0,
                enter: EnterSbUlt("P5AetherochemicalLaser"), exit: ExitSbUlt("P1GreatWhirlwind"));
            SbUltCond(0x63u, 0.5f, "", () => !encounter.UwuFeatherRainPredicted && !encounter.UwuFeatherRainActive,
                exit: ExitSbUlt("P1FeatherRain"));
            SbUltCastEnd(0x64u, ultima, 0.5f, true, "Laser 1");
            SbUltCastMulti(0x70u, ultima, [11140u, 11141u, 11142u], 1.2f, 3f, true, "Laser 2",
                exit: ExitSbUlt("P5LightPillar"));
            SbUltCastStartMulti(0x80u, ultima, [11140u, 11141u, 11142u], 1.2f, true, "Landslide bait",
                enter: EnterSbUlt("P3Landslide", "P1Mesohigh"));
            SbUltCastEnd(0x81u, ultima, 3f, true, "Laser 3",
                enter: EnterSbUlt("P5FlamingCrush"), exit: ExitSbUlt("P5AetherochemicalLaser"));
            SbUltCond(0x82u, 1.3f, "", () => !encounter.UwuLandslideActive("P3Landslide"), exit: ExitSbUlt("P3Landslide"));
            SbUltCond(0x83u, 0.7f, "Mesohigh", () => encounter.UwuMesohighCasts > 0, exit: ExitSbUlt("P1Mesohigh"));
            SbUltCond(0x84u, 0.8f, "", () => !encounter.UwuFlamingCrushActive("P5FlamingCrush"), exit: ExitSbUlt("P5FlamingCrush"));
            SbUltCastStart(0x90u, ultima, 11143u, 1.4f, true);
            SbUltCond(0x91u, 0.9f, "Feathers bait 3", () => encounter.UwuFeatherRainPredicted,
                enter: EnterSbUlt("P1FeatherRain"));
            SbUltCond(0x93u, 2.5f, "", () => encounter.UwuFeatherRainCasts > 0, exit: ExitSbUlt("P1FeatherRain"));
            SbUltCastEnd(0x94u, ultima, 0.6f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide);

            SbUltTargetable(0x10000u, ultima, true, 6.3f, "Reappear");
            SbUltCast(0x10010u, ultima, 11147u, 0.1f, 5f, true, "Tank LB3", hints: ScriptTimelineHint.Raidwide);
            SbUltCast(0x20000u, ultima, 11144u, 6.2f, 4f, true, "Knockback + orbs",
                enter: EnterSbUlt("P5AethericBoom"), exit: ExitSbUlt("P5AethericBoom"));

            Add(0x30000u, 23.3f, "Primal roulette",
                () => ultima()?.Actor.Cast is { IsSpell: true },
                overdue: false,
                actions: [11475u, 11476u, 11477u],
                enter: EnterSbUlt("P5ViscousAetheroplasmTriple"),
                exit: () =>
                {
                    switch (ultima()?.Actor.Cast?.ActionId)
                    {
                        case 11475u:
                            BuildFork(s =>
                            {
                                P5PrimalGaruda(s, 0f);
                                P5PrimalIfrit(s + 0x10000u, 4f);
                                P5PrimalTitan(s + 0x20000u, 2.8f);
                                P5Enrage(s + 0x30000u, 3.9f);
                            }, 1u);
                            break;
                        case 11476u:
                            BuildFork(s =>
                            {
                                P5PrimalIfrit(s, 0f);
                                P5PrimalGaruda(s + 0x10000u, 2.8f);
                                P5PrimalTitan(s + 0x20000u, 4f);
                                P5Enrage(s + 0x30000u, 3.9f);
                            }, 2u);
                            break;
                        case 11477u:
                            BuildFork(s =>
                            {
                                P5PrimalTitan(s, 0f);
                                P5PrimalIfrit(s + 0x10000u, 4f);
                                P5PrimalGaruda(s + 0x20000u, 2.8f);
                                P5Enrage(s + 0x30000u, 4f);
                            }, 3u);
                            break;
                    }
                },
                hints: ScriptTimelineHint.BossCastStart);
            Add(0x30001u, 100f, "???", () => false);
        }
    }

    private void BuildUCOB()
    {
        Func<BozjaActor?> twintania = encounter.UcobTwintania;
        Func<BozjaActor?> nael = encounter.UcobNael;
        Func<BozjaActor?> bahamutPrime = encounter.UcobBahamut;

        void P1Plummet(uint id, float delay)
            => SbUltCond(id, delay, "Cleave", () => encounter.UcobPlummetCasts > 0,
                enter: EnterSbUlt("P1Plummet"), exit: ExitSbUlt("P1Plummet"));

        void P1DeathSentence(uint id, float delay)
            => SbUltCast(id, twintania, 9897u, delay, 4f, true, "Tankbuster",
                enter: EnterSbUlt("P1DeathSentence"), exit: ExitSbUlt("P1DeathSentence"),
                hints: ScriptTimelineHint.Tankbuster);

        void P1FireballResolve(uint id, float delay)
            => SbUltCond(id, delay, "Stack", () => encounter.UcobP1FireballStacksCount == 0,
                checkDelay: MathF.Max(0f, delay - 0.2f), exit: ExitSbUlt("P1Fireball"));

        void P1Twister(uint id, float delay, bool withFireball = false)
        {
            SbUltCastStart(id, twintania, 9898u, delay, true,
                enter: withFireball ? EnterSbUlt("P1Fireball") : null);
            SbUltCastEnd(id + 1, twintania, 2f, true);
            SbUltCond(id + 2, 0.3f, "Twisters", () => encounter.UcobTwisterActive("P1Twister"));
        }

        void P1TwisterFireball(uint id, float delay)
        {
            P1Twister(id, delay, true);
            P1FireballResolve(id + 0x10u, 2.8f);
        }

        void P1LiquidHell(uint id, float delay, bool withFireball = false)
        {
            SbUltCond(id, delay, "Puddle 1", () => encounter.UcobLiquidHellCasts("P1LiquidHell") >= 1,
                enter: CombineSbUlt(withFireball ? EnterSbUlt("P1Fireball") : null, () => encounter.ResetUcobLiquidHell("P1LiquidHell")));
            SbUltCond(id + 1, 1.2f, "", () => encounter.UcobLiquidHellCasts("P1LiquidHell") >= 2);
            SbUltCond(id + 2, 1.2f, "", () => encounter.UcobLiquidHellCasts("P1LiquidHell") >= 3);
            SbUltCond(id + 3, 1.2f, "", () => encounter.UcobLiquidHellCasts("P1LiquidHell") >= 4);
            SbUltCond(id + 4, 1.2f, "Puddle 5", () => encounter.UcobLiquidHellCasts("P1LiquidHell") >= 5);
        }

        void P1LiquidHellFireball(uint id, float delay)
        {
            P1LiquidHell(id, delay, true);
            P1FireballResolve(id + 0x10u, 2.2f);
        }

        void P1Generate(uint id, float delay)
            => SbUltCast(id, twintania, 9902u, delay, 3f, true, "Hatch");

        void P1GenerateTwister(uint id, float delay)
        {
            P1Generate(id, delay);
            P1Twister(id + 0x10u, 1.1f);
        }

        void P2BahamutsClaw(uint id, float delay, Action? extraExit = null)
        {
            SbUltCond(id, delay, "", () => encounter.UcobClawCasts > 0, enter: EnterSbUlt("P2BahamutsClaw"));
            SbUltCond(id + 0x10u, 3.2f, "5-hit tankbuster end", () => encounter.UcobClawCasts > 4,
                exit: CombineSbUlt(ExitSbUlt("P2BahamutsClaw"), extraExit));
        }

        void P2Ravensbeak(uint id, float delay, Action? extraExit = null)
            => SbUltCast(id, nael, 9910u, delay, 4f, true, "Tankbuster",
                enter: EnterSbUlt("P2Ravensbeak"), exit: CombineSbUlt(ExitSbUlt("P2Ravensbeak"), extraExit),
                hints: ScriptTimelineHint.Tankbuster);

        void P2Heavensfall(uint id, float delay)
        {
            SbUltCond(id, delay, "Knockback", () => encounter.UcobHeavensfallCasts > 0,
                enter: CombineSbUlt(() => { encounter.SetUcobHatchActive(false); encounter.ResetUcobHatch(); },
                    EnterSbUlt("P2HeavensfallDalamudDive", "P2Heavensfall", "P2HeavensfallPillar")),
                exit: ExitSbUlt("P2Heavensfall", "P1Twister", "P1LiquidHell"));
            SbUltCond(id + 0x10u, 4f, "", () => encounter.UcobThermionicCastersCount > 0,
                enter: EnterSbUlt("P2ThermionicBurst", "P2MeteorStream"));
            SbUltCond(id + 0x11u, 1.6f, "Spread 1", () => encounter.UcobMeteorStreamCasts > 0);
            SbUltCond(id + 0x12u, 1.4f, "Cones 1", () => encounter.UcobThermionicCasts > 0);
            SbUltCond(id + 0x20u, 1.2f, "", () => encounter.UcobThermionicCastersCount > 0);
            SbUltCond(id + 0x21u, 0.6f, "Spread 2", () => encounter.UcobMeteorStreamCasts > 4,
                maxOverdue: 2f, exit: ExitSbUlt("P2MeteorStream"));
            SbUltCond(id + 0x22u, 2.4f, "Cones 2", () => encounter.UcobThermionicCasts > 8,
                exit: CombineSbUlt(ExitSbUlt("P2ThermionicBurst"), encounter.ShowUcobDalamudDive));
            SbUltCond(id + 0x30u, 0.4f, "Tankbuster", () => encounter.UcobHeavensfallDalamudCasts > 0,
                exit: ExitSbUlt("P2HeavensfallDalamudDive"), hints: ScriptTimelineHint.Tankbuster);
            SbUltTargetable(id + 0x31u, nael, true, 2f, "Boss appears",
                enter: () => encounter.SetUcobHatchActive(true));
            P2BahamutsClaw(id + 0x40u, 0.3f, ExitSbUlt("P2HeavensfallPillar"));
        }

        void P2BahamutsFavor(uint id, float delay)
        {
            SbUltCast(id, nael, 9922u, delay, 3f, true);
            SbUltCond(id + 0x10u, 8f, "", () => encounter.UcobChainLightningActiveOrSkipped,
                enter: EnterSbUlt("Quote", "P2BahamutsFavorChainLightning"));
            SbUltCond(id + 0x11u, 0.1f, "", () => encounter.UcobQuotePendingCount > 0);
            SbUltCond(id + 0x20u, 5f, "Lightning spread", () => !encounter.UcobChainLightningActive,
                enter: EnterSbUlt("QuoteIronChariotLunarDynamo"), exit: ExitSbUlt("P2BahamutsFavorChainLightning"), checkDelay: 5f);
            SbUltCond(id + 0x21u, 0.1f, "In", () => encounter.UcobQuotePendingCount == 1);
            SbUltCond(id + 0x30u, 3.1f, "Out/Stack", () => encounter.UcobQuotePendingCount == 0,
                enter: EnterSbUlt("QuoteThermionicBeam", "P2BahamutsFavorFireball"),
                exit: CombineSbUlt(ExitSbUlt("QuoteIronChariotLunarDynamo", "QuoteThermionicBeam", "Quote"), encounter.ShowUcobFavorFireball));

            SbUltCond(id + 0x100u, 0.7f, "", () => encounter.UcobDeathstormCasts > 0, enter: EnterSbUlt("P2BahamutsFavorDeathstorm"));
            SbUltCond(id + 0x110u, 2f, "Fireball 1", () => !encounter.UcobFavorFireballActive,
                enter: EnterSbUlt("P2BahamutsFavorWingsOfSalvation"), exit: ExitSbUlt("P2BahamutsFavorFireball"));
            SbUltCond(id + 0x111u, 0.9f, "", () => encounter.UcobSalvationCasts > 0);
            SbUltCond(id + 0x120u, 1.2f, "", () => encounter.UcobSalvationCastersCount > 0);
            SbUltCond(id + 0x121u, 3f, "", () => encounter.UcobSalvationCasts > 1, exit: ExitSbUlt("P2BahamutsFavorWingsOfSalvation"));

            SbUltCond(id + 0x130u, 3.3f, "", () => encounter.UcobClawCasts > 0, enter: EnterSbUlt("P2BahamutsClaw"));
            SbUltCond(id + 0x132u, 1.6f, "", () => encounter.UcobFavorFireballTarget != null,
                enter: EnterSbUlt("P2BahamutsFavorFireball"), exit: encounter.ShowUcobFavorFireball);
            SbUltCond(id + 0x136u, 1.6f, "5-hit tankbuster end", () => encounter.UcobClawCasts > 4,
                exit: ExitSbUlt("P2BahamutsClaw"));

            SbUltCond(id + 0x200u, 2.5f, "", () => encounter.UcobChainLightningActiveOrSkipped,
                enter: EnterSbUlt("P2BahamutsFavorChainLightning"));
            SbUltCond(id + 0x210u, 1f, "Fireball 2", () => !encounter.UcobFavorFireballActive,
                exit: ExitSbUlt("P2BahamutsFavorFireball"));
            SbUltCond(id + 0x220u, 2.3f, "", () => encounter.UcobQuotePendingCount > 0,
                enter: EnterSbUlt("Quote"));
            SbUltCond(id + 0x230u, 1.8f, "Lightning spread", () => !encounter.UcobChainLightningActive,
                exit: ExitSbUlt("P2BahamutsFavorChainLightning"), checkDelay: 1.7f);
            SbUltCond(id + 0x240u, 3.3f, "Stack", () => encounter.UcobQuotePendingCount == 1,
                enter: EnterSbUlt("QuoteThermionicBeam"), exit: ExitSbUlt("QuoteThermionicBeam"));
            SbUltCond(id + 0x250u, 3.1f, "In/out", () => encounter.UcobQuotePendingCount == 0,
                enter: EnterSbUlt("QuoteIronChariotLunarDynamo"), exit: ExitSbUlt("QuoteIronChariotLunarDynamo", "Quote"));

            SbUltCond(id + 0x300u, 0.7f, "", () => encounter.UcobSalvationCastersCount > 0, enter: EnterSbUlt("P2BahamutsFavorWingsOfSalvation"));
            SbUltCond(id + 0x301u, 0.8f, "", () => encounter.UcobDeathstormCasts > 1);
            SbUltCond(id + 0x303u, 2.2f, "", () => encounter.UcobSalvationCasts > 0);
            SbUltCond(id + 0x310u, 1.2f, "", () => encounter.UcobSalvationCastersCount > 0);
            SbUltCond(id + 0x312u, 2.8f, "", () => encounter.UcobChainLightningActiveOrSkipped, enter: EnterSbUlt("P2BahamutsFavorChainLightning"));
            SbUltCond(id + 0x313u, 0.2f, "", () => encounter.UcobSalvationCasts > 1);
            SbUltCond(id + 0x320u, 1.2f, "", () => encounter.UcobSalvationCastersCount > 0);
            SbUltCond(id + 0x323u, 3f, "", () => encounter.UcobSalvationCasts > 2,
                enter: EnterSbUlt("P2BahamutsFavorFireball"), exit: ExitSbUlt("P2BahamutsFavorWingsOfSalvation"));
            SbUltCond(id + 0x324u, 0.8f, "Lightning spread", () => !encounter.UcobChainLightningActive,
                exit: CombineSbUlt(ExitSbUlt("P2BahamutsFavorChainLightning"), encounter.ShowUcobFavorFireball), checkDelay: 0.7f);
            SbUltCond(id + 0x350u, 3f, "Fireball 3", () => !encounter.UcobFavorFireballActive,
                exit: ExitSbUlt("P2BahamutsFavorFireball"));

            P2BahamutsClaw(id + 0x400u, 3.4f);

            SbUltCond(id + 0x500u, 2.8f, "", () => encounter.UcobQuotePendingCount > 0, enter: EnterSbUlt("Quote"));
            SbUltCond(id + 0x510u, 5.2f, "Spread", () => encounter.UcobQuotePendingCount == 1,
                enter: EnterSbUlt("QuoteRavenDive"), exit: ExitSbUlt("QuoteRavenDive"));
            SbUltCond(id + 0x511u, 1.4f, "", () => encounter.UcobFavorFireballTarget != null,
                enter: EnterSbUlt("P2BahamutsFavorFireball", "QuoteIronChariotLunarDynamo"), exit: encounter.ShowUcobFavorFireball);
            SbUltCond(id + 0x520u, 1.7f, "In/out", () => encounter.UcobQuotePendingCount == 0,
                exit: ExitSbUlt("QuoteIronChariotLunarDynamo", "Quote"));
            SbUltCond(id + 0x530u, 1.4f, "", () => encounter.UcobChainLightningActiveOrSkipped, enter: EnterSbUlt("P2BahamutsFavorChainLightning"));
            SbUltCond(id + 0x540u, 2.1f, "Fireball 4", () => !encounter.UcobFavorFireballActive, exit: ExitSbUlt("P2BahamutsFavorFireball"));

            SbUltCond(id + 0x600u, 0.2f, "", () => encounter.UcobSalvationCastersCount > 0, enter: EnterSbUlt("P2BahamutsFavorWingsOfSalvation"));
            SbUltCond(id + 0x601u, 0.5f, "", () => encounter.UcobDeathstormCasts > 2);
            SbUltCond(id + 0x610u, 2.3f, "Lightning spread", () => !encounter.UcobChainLightningActive,
                exit: ExitSbUlt("P2BahamutsFavorChainLightning"), checkDelay: 2.3f);
            SbUltCond(id + 0x611u, 0.2f, "", () => encounter.UcobSalvationCasts > 0);
            SbUltCond(id + 0x620u, 1.2f, "", () => encounter.UcobSalvationCastersCount > 0);
            SbUltCond(id + 0x623u, 3f, "", () => encounter.UcobSalvationCasts > 1);
            SbUltCond(id + 0x630u, 1.1f, "", () => encounter.UcobSalvationCastersCount > 0);
            SbUltCond(id + 0x634u, 3f, "", () => encounter.UcobSalvationCasts > 2, exit: ExitSbUlt("P2BahamutsFavorWingsOfSalvation"));

            P2Ravensbeak(id + 0x700u, 6.1f, ExitSbUlt("P2BahamutsFavorDeathstorm"));
        }

        void P2Divebombs(uint id, float delay)
        {
            SbUltCond(id, delay, "", () => encounter.UcobQuotePendingCount > 0, enter: EnterSbUlt("Quote", "P2Cauterize"));
            SbUltCond(id + 1u, 4f, "", () => encounter.UcobCauterizeNumBaitsAssigned >= 2,
                enter: EnterSbUlt("P2Hypernova", "QuoteDalamudDive", "QuoteMeteorStream"));
            SbUltCond(id + 2u, 1.2f, "", () => encounter.UcobHypernovaCasts >= 1);
            SbUltCond(id + 3u, 1.6f, "", () => encounter.UcobHypernovaCasts >= 2);
            SbUltCond(id + 0x10u, 0.6f, "Divebomb bait 1", () => encounter.UcobCauterizeCastersAndCasts >= 2,
                enter: EnterSbUlt("P2BlockTransition"));
            SbUltCond(id + 0x11u, 0.6f, "", () => encounter.UcobCauterizeNumBaitsAssigned >= 3);
            SbUltCond(id + 0x12u, 0.4f, "", () => encounter.UcobHypernovaCasts >= 3);
            SbUltCond(id + 0x13u, 1.6f, "", () => encounter.UcobHypernovaCasts >= 4);
            SbUltCond(id + 0x20u, 1.4f, "Divebomb bait 2", () => encounter.UcobCauterizeCastersAndCasts >= 3);
            SbUltCond(id + 0x30u, 3.3f, "Spread/tankbuster", () => encounter.UcobQuotePendingCount == 1, exit: ExitSbUlt("QuoteMeteorStream"));
            SbUltCond(id + 0x40u, 0.7f, "Divebomb bait 3", () => encounter.UcobCauterizeCastersAndCasts >= 5,
                enter: EnterSbUlt("QuoteThermionicBeam"));
            SbUltCond(id + 0x50u, 1.6f, "Tankbuster/stack", () => encounter.UcobQuotePendingCount == 0,
                maxOverdue: 2f, exit: ExitSbUlt("QuoteDalamudDive", "QuoteThermionicBeam", "Quote"));
            SbUltCond(id + 0x60u, 2.5f, "", () => encounter.UcobCauterizeCasts >= 5,
                exit: ExitSbUlt("P2Cauterize", "P2BlockTransition"));
            P2BahamutsClaw(id + 0x100u, 2.7f, ExitSbUlt("P2Hypernova"));
        }

        void P2BahamutsFavorQuote(uint id, float delay)
        {
            SbUltCond(id, delay, "", () => encounter.UcobQuotePendingCount > 0, enter: EnterSbUlt("Quote"));
            SbUltCond(id + 0x10u, 5.1f, "In/stack/spread", () => encounter.UcobQuotePendingCount == 1,
                enter: EnterSbUlt("QuoteIronChariotLunarDynamo", "QuoteThermionicBeam", "QuoteRavenDive"),
                exit: ExitSbUlt("QuoteRavenDive"));
            SbUltCond(id + 0x20u, 3.1f, "Out/stack/in", () => encounter.UcobQuotePendingCount == 0,
                exit: ExitSbUlt("QuoteIronChariotLunarDynamo", "QuoteThermionicBeam", "Quote"));
        }

        void P3SeventhUmbralEra(uint id, float delay)
        {
            SbUltCond(id, delay, "Knockback", () => encounter.UcobSeventhUmbralEraCasts > 0,
                enter: CombineSbUlt(() => encounter.SetUcobHatchActive(false), EnterSbUlt("P3SeventhUmbralEra")),
                exit: ExitSbUlt("P3SeventhUmbralEra"));
            SbUltCond(id + 0x10u, 3f, "", () => encounter.UcobCalamitousFlameCasts > 0,
                enter: EnterSbUlt("P3CalamitousFlame"), hints: ScriptTimelineHint.Raidwide);
            SbUltCond(id + 0x11u, 1f, "", () => encounter.UcobCalamitousFlameCasts > 1, hints: ScriptTimelineHint.Raidwide);
            SbUltCond(id + 0x12u, 1f, "", () => encounter.UcobCalamitousFlameCasts > 2,
                exit: ExitSbUlt("P3CalamitousFlame"), hints: ScriptTimelineHint.Raidwide);
            SbUltCond(id + 0x20u, 2.9f, "Tank LB", () => encounter.UcobCalamitousBlazeCasts > 0,
                enter: EnterSbUlt("P3CalamitousBlaze"), exit: ExitSbUlt("P3CalamitousBlaze"), hints: ScriptTimelineHint.Raidwide);
            SbUltTargetable(id + 0x100u, bahamutPrime, true, 3f, "Boss appears", enter: () => encounter.SetUcobHatchActive(true));
        }

        void P3FlareBreath(uint id, float delay, Action? extraExit = null)
            => SbUltCond(id, delay, "Cleave", () => encounter.UcobFlareBreathCasts > 0,
                enter: EnterSbUlt("P3FlareBreath"), exit: CombineSbUlt(ExitSbUlt("P3FlareBreath"), extraExit),
                hints: ScriptTimelineHint.Tankbuster);

        void P3Flatten(uint id, float delay, Action? extraExit = null)
            => SbUltCast(id, bahamutPrime, 9941u, delay, 4f, true, "Tankbuster",
                exit: extraExit, hints: ScriptTimelineHint.Tankbuster);

        void P3Gigaflare(uint id, float delay, Action? extraExit = null)
            => SbUltCast(id, bahamutPrime, 9942u, delay, 6f, true, "Raidwide",
                exit: extraExit, hints: ScriptTimelineHint.Raidwide);

        void P3QuickmarchTrio(uint id, float delay)
        {
            SbUltCast(id, bahamutPrime, 9954u, delay, 4f, true);
            SbUltTargetable(id + 0x10u, bahamutPrime, false, 2.1f, "Boss disappears (quickmarch trio)");
            SbUltCond(id + 0x20u, 1.2f, "", () => encounter.UcobQuickmarchActive,
                enter: CombineSbUlt(() => encounter.SetUcobHatchActive(false), EnterSbUlt("P3QuickmarchTrio")));
            SbUltCond(id + 0x30u, 1.1f, "", () => encounter.UcobSimpleAoeCastersCount("P3MegaflareDive") > 0,
                enter: EnterSbUlt("P3MegaflareDive"));
            SbUltCond(id + 0x31u, 4f, "Dives", () => encounter.UcobMegaflareDiveCasts > 0,
                enter: EnterSbUlt("P3TwistingDive", "P3LunarDive"),
                exit: ExitSbUlt("P3TwistingDive", "P3LunarDive", "P3MegaflareDive", "P3QuickmarchTrio"));
            SbUltCond(id + 0x40u, 1.3f, "Twisters", () => encounter.UcobTwisterActive("P3Twister"),
                enter: EnterSbUlt("P3Twister"));

            SbUltCond(id + 0x50u, 1.8f, "", () => encounter.UcobSimpleAoeCastersCount("P3MegaflarePuddle") > 0,
                enter: EnterSbUlt("P3MegaflareSpreadStack", "P3MegaflarePuddle"));
            SbUltCond(id + 0x51u, 1f, "Spread", () => encounter.UcobMegaflareSpreadStackSpreadsCount == 0);
            SbUltTargetable(id + 0x52u, bahamutPrime, true, 1.2f, "Boss reappears",
                enter: CombineSbUlt(() => encounter.SetUcobHatchActive(true), EnterSbUlt("P3EarthShaker", "P3EarthShakerVoidzone")));
            SbUltCond(id + 0x53u, 0.8f, "", () => encounter.UcobMegaflarePuddleCasts > 0, exit: ExitSbUlt("P3MegaflarePuddle"));
            SbUltCond(id + 0x54u, 0.3f, "", () => encounter.UcobTempestWingActive, enter: EnterSbUlt("P3TempestWing"));
            SbUltCond(id + 0x55u, 0.7f, "", () => !encounter.UcobTwisterActive("P3Twister"), exit: ExitSbUlt("P3Twister"));
            SbUltCond(id + 0x56u, 1f, "Enumeration", () => encounter.UcobMegaflareSpreadStackStacksCount == 0,
                exit: ExitSbUlt("P3MegaflareSpreadStack"));

            SbUltCond(id + 0x60u, 2.3f, "Baited cones", () => encounter.UcobEarthShakerCasts > 0, exit: ExitSbUlt("P3EarthShaker"));
            SbUltCond(id + 0x70u, 2f, "Tethers", () => encounter.UcobTempestWingCasts > 0, exit: ExitSbUlt("P3TempestWing"));
            P3FlareBreath(id + 0x1000u, 4.1f);
            P3Flatten(id + 0x2000u, 4.1f, ExitSbUlt("P3EarthShakerVoidzone"));
        }

        void P3BlackfireTrio(uint id, float delay)
        {
            SbUltCast(id, bahamutPrime, 9955u, delay, 4f, true);
            SbUltTargetable(id + 0x10u, bahamutPrime, false, 2.1f, "Boss disappears (blackfire trio)");
            SbUltCond(id + 0x20u, 1.2f, "", () => encounter.UcobBlackfireActive,
                enter: CombineSbUlt(() => encounter.SetUcobHatchActive(false), EnterSbUlt("P3BlackfireTrio", "P3ThermionicBeam")));
            SbUltCond(id + 0x30u, 1.2f, "Dive bait", () => encounter.UcobSimpleAoeCastersCount("P3MegaflareDive") > 0,
                enter: EnterSbUlt("P3MegaflareDive", "P1LiquidHell"));
            SbUltCond(id + 0x40u, 2.9f, "Stack", () => !encounter.UcobP3ThermionicActive, exit: ExitSbUlt("P3ThermionicBeam"));
            SbUltCond(id + 0x50u, 1f, "Dive", () => encounter.UcobMegaflareDiveCasts > 0,
                exit: ExitSbUlt("P3MegaflareDive", "P3BlackfireTrio"));

            SbUltCond(id + 0x100u, 2f, "", () => encounter.UcobMegaflareTowersCount > 0, enter: EnterSbUlt("P3MegaflareTower"));
            SbUltCond(id + 0x101u, 0.9f, "", () => encounter.UcobMegaflareStackActive, enter: EnterSbUlt("P3MegaflareStack"));
            SbUltCond(id + 0x110u, 5.1f, "Enumeration", () => !encounter.UcobMegaflareStackActive,
                enter: EnterSbUlt("P2Hypernova"), exit: ExitSbUlt("P3MegaflareStack"));
            SbUltCond(id + 0x120u, 1.9f, "Towers", () => encounter.UcobMegaflareTowerCasts > 0, exit: ExitSbUlt("P3MegaflareTower"));

            SbUltTargetable(id + 0x200u, bahamutPrime, true, 0.3f, "Boss reappears", enter: () => encounter.SetUcobHatchActive(true));
            P3Gigaflare(id + 0x210u, 0.1f, ExitSbUlt("P1LiquidHell"));
            P3FlareBreath(id + 0x1000u, 9.2f, ExitSbUlt("P2Hypernova"));
            P3FlareBreath(id + 0x1100u, 2.1f);
            P3FlareBreath(id + 0x1200u, 2.1f);
        }

        void P3FellruinTrio(uint id, float delay)
        {
            SbUltCast(id, bahamutPrime, 9956u, delay, 4f, true);
            SbUltTargetable(id + 0x10u, bahamutPrime, false, 2.1f, "Boss disappears (fellruin trio)");
            SbUltCond(id + 0x20u, 2.3f, "", () => encounter.UcobQuotePendingCount > 0,
                enter: CombineSbUlt(() => encounter.SetUcobHatchActive(false), EnterSbUlt("Quote", "P3AethericProfusion")));
            SbUltCond(id + 0x30u, 5.1f, "In/spread", () => encounter.UcobQuotePendingCount == 2,
                enter: EnterSbUlt("QuoteIronChariotLunarDynamo", "QuoteRavenDive"));
            SbUltCond(id + 0x40u, 3.1f, "Spread/in", () => encounter.UcobQuotePendingCount == 1,
                enter: EnterSbUlt("P3TempestWing"), exit: ExitSbUlt("QuoteIronChariotLunarDynamo", "QuoteRavenDive"));
            SbUltCond(id + 0x50u, 2.9f, "Tethers", () => encounter.UcobTempestWingCasts > 0,
                enter: () => encounter.SetUcobProfusionActive(true), exit: ExitSbUlt("P3TempestWing"));
            SbUltCond(id + 0x60u, 0.9f, "Neurolinks", () => encounter.UcobProfusionCasts > 0, exit: ExitSbUlt("P3AethericProfusion"));

            SbUltTargetable(id + 0x100u, bahamutPrime, true, 2.2f, "Boss reappears",
                enter: CombineSbUlt(() => encounter.SetUcobHatchActive(true), EnterSbUlt("QuoteMeteorStream")));
            SbUltCastStart(id + 0x101u, bahamutPrime, 9942u, 0.1f, true);
            SbUltCond(id + 0x102u, 1.2f, "Spread", () => encounter.UcobQuotePendingCount == 0,
                exit: ExitSbUlt("QuoteMeteorStream", "Quote"));
            SbUltCastEnd(id + 0x103u, bahamutPrime, 4.8f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide);
            P3FlareBreath(id + 0x1000u, 5.4f);
            P3Flatten(id + 0x2000u, 5.2f);
            P3FlareBreath(id + 0x3000u, 5.2f);
        }

        void P3HeavensfallTrio(uint id, float delay)
        {
            SbUltCast(id, bahamutPrime, 9957u, delay, 4f, true);
            SbUltTargetable(id + 0x10u, bahamutPrime, false, 2.1f, "Boss disappears (heavensfall trio)");
            SbUltCond(id + 0x20u, 1.2f, "", () => encounter.UcobHeavensfallTrioActive,
                enter: CombineSbUlt(() => encounter.SetUcobHatchActive(false), EnterSbUlt("P3HeavensfallTrio")));
            SbUltCond(id + 0x30u, 1.2f, "", () => encounter.UcobSimpleAoeCastersCount("P3MegaflareDive") > 0, enter: EnterSbUlt("P3MegaflareDive"));
            SbUltCond(id + 0x40u, 4f, "Dives", () => encounter.UcobMegaflareDiveCasts > 0,
                enter: EnterSbUlt("P3TwistingDive"), exit: ExitSbUlt("P3TwistingDive", "P3MegaflareDive", "P3HeavensfallTrio"));
            SbUltCond(id + 0x50u, 1.3f, "Twisters", () => encounter.UcobTwisterActive("P3Twister"), enter: EnterSbUlt("P3Twister"));

            SbUltCond(id + 0x60u, 0.7f, "", () => encounter.UcobHeavensfallTowersCount > 0, enter: EnterSbUlt("P3HeavensfallTowers"));
            SbUltCond(id + 0x61u, 1f, "", () => encounter.UcobSimpleAoeCastersCount("P3MegaflarePuddle") > 0,
                enter: EnterSbUlt("P3MegaflarePuddle", "P2Heavensfall"));
            SbUltCond(id + 0x62u, 3f, "", () => encounter.UcobMegaflarePuddleCasts > 0, exit: ExitSbUlt("P3MegaflarePuddle"));
            SbUltCond(id + 0x63u, 1.6f, "Knockback", () => encounter.UcobHeavensfallCasts > 0,
                enter: EnterSbUlt("P2HeavensfallPillar"), exit: ExitSbUlt("P3Twister", "P2Heavensfall"));
            SbUltCond(id + 0x64u, 2.4f, "Towers", () => encounter.UcobHeavensfallTowerCasts > 0, exit: ExitSbUlt("P3HeavensfallTowers"));

            SbUltCond(id + 0x100u, 1.6f, "", () => encounter.UcobThermionicCastersCount > 0, enter: EnterSbUlt("P2ThermionicBurst"));
            SbUltCond(id + 0x110u, 1.6f, "", () => encounter.UcobHypernovaCasts > 0, enter: EnterSbUlt("P2Hypernova"));
            SbUltCond(id + 0x120u, 1.4f, "Pizza start", () => encounter.UcobThermionicCasts > 0);
            SbUltCond(id + 0x130u, 0.2f, "", () => encounter.UcobHypernovaCasts > 1);
            SbUltCond(id + 0x140u, 1.6f, "", () => encounter.UcobHypernovaCasts > 2);
            SbUltCond(id + 0x150u, 0.9f, "", () => encounter.UcobHeavensfallFireballActive, enter: EnterSbUlt("P3HeavensfallFireball"));
            SbUltCond(id + 0x160u, 2.5f, "Pizza end", () => encounter.UcobThermionicCastersCount == 0, exit: ExitSbUlt("P2ThermionicBurst"));

            SbUltTargetable(id + 0x170u, bahamutPrime, true, 1.4f, "Boss reappears", enter: () => encounter.SetUcobHatchActive(true));
            SbUltCastStart(id + 0x171u, bahamutPrime, 9942u, 0.1f, true);
            SbUltCond(id + 0x172u, 1.2f, "Stack", () => encounter.UcobHeavensfallFireballFinishedStacks > 0, exit: ExitSbUlt("P3HeavensfallFireball"));
            SbUltCastEnd(id + 0x173u, bahamutPrime, 4.8f, true, "Raidwide",
                exit: ExitSbUlt("P2HeavensfallPillar"), hints: ScriptTimelineHint.Raidwide);
            P3FlareBreath(id + 0x1000u, 9.2f, ExitSbUlt("P2Hypernova"));
            P3FlareBreath(id + 0x2000u, 2.1f);
            P3FlareBreath(id + 0x3000u, 2.1f);
        }

        void P3TenstrikeTrio(uint id, float delay)
        {
            SbUltCast(id, bahamutPrime, 9958u, delay, 4f, true);
            SbUltTargetable(id + 0x10u, bahamutPrime, false, 2.1f, "Boss disappears (tenstrike trio)");
            SbUltCond(id + 0x20u, 2.2f, "", () => encounter.UcobHatchNumTargetsAssigned > 0,
                enter: CombineSbUlt(encounter.ResetUcobHatch, EnterSbUlt("P2MeteorStream")));
            SbUltCast(id + 0x30u, twintania, 9902u, 0.1f, 3f, true, "Hatch 1");
            SbUltCond(id + 0x40u, 0.9f, "", () => encounter.UcobMeteorStreamCasts > 0);
            SbUltCond(id + 0x41u, 0.1f, "", () => encounter.UcobHatchNumTargetsAssigned > 3);
            SbUltCastStart(id + 0x50u, twintania, 9902u, 0.1f, true);
            SbUltCond(id + 0x51u, 0.8f, "", () => encounter.UcobMeteorStreamCasts > 1);
            SbUltCond(id + 0x52u, 1f, "", () => encounter.UcobMeteorStreamCasts > 2);
            SbUltCond(id + 0x53u, 1f, "", () => encounter.UcobMeteorStreamCasts > 3);
            SbUltCastEnd(id + 0x54u, twintania, 0.2f, true, "Hatch 2");
            SbUltCond(id + 0x55u, 0.8f, "", () => encounter.UcobMeteorStreamCasts > 4);
            SbUltCond(id + 0x56u, 1f, "", () => encounter.UcobMeteorStreamCasts > 5);
            SbUltCond(id + 0x57u, 1f, "", () => encounter.UcobMeteorStreamCasts > 6);
            SbUltCond(id + 0x58u, 1f, "", () => encounter.UcobMeteorStreamCasts > 7, exit: ExitSbUlt("P2MeteorStream"));

            SbUltCond(id + 0x100u, 0.9f, "", () => encounter.UcobEarthShakerBaitsCount > 0, enter: EnterSbUlt("P3EarthShaker"));
            SbUltTargetable(id + 0x110u, bahamutPrime, true, 5.2f, "Boss reappears", enter: EnterSbUlt("P3EarthShakerVoidzone"));
            SbUltCond(id + 0x111u, 0.1f, "Baited cones 1", () => encounter.UcobEarthShakerCasts > 0);
            SbUltCond(id + 0x120u, 5f, "Baited cones 2", () => encounter.UcobEarthShakerCasts > 4, exit: ExitSbUlt("P3EarthShaker"));

            P3Gigaflare(id + 0x1000u, 2.1f);
            P3Flatten(id + 0x2000u, 7.2f, ExitSbUlt("P3EarthShakerVoidzone"));
            P3FlareBreath(id + 0x3000u, 3.2f);
        }

        void P3GrandOctet(uint id, float delay)
        {
            SbUltCast(id, bahamutPrime, 9959u, delay, 4f, true);
            SbUltTargetable(id + 0x10u, bahamutPrime, false, 2.1f, "Boss disappears (grand octet)");
            SbUltCond(id + 0x20u, 1.2f, "", () => encounter.UcobGrandOctetCastersCount == 8,
                enter: CombineSbUlt(() => encounter.SetUcobHatchActive(false), EnterSbUlt("P3GrandOctet")));
            SbUltCond(id + 0x30u, 5.1f, "Nael bait", () => encounter.UcobGrandOctetBaitsAssigned >= 2);
            SbUltCond(id + 0x31u, 2f, "", () => encounter.UcobGrandOctetBaitsAssigned >= 3);
            SbUltCond(id + 0x32u, 2f, "", () => encounter.UcobGrandOctetBaitsAssigned >= 4);
            SbUltCond(id + 0x33u, 2f, "", () => encounter.UcobGrandOctetBaitsAssigned >= 5);
            SbUltCond(id + 0x34u, 2f, "", () => encounter.UcobGrandOctetBaitsAssigned >= 6);
            SbUltCond(id + 0x40u, 9f, "Bahamut bait", () => encounter.UcobGrandOctetBaitsAssigned >= 7);
            SbUltCond(id + 0x50u, 4.3f, "", () => encounter.UcobGrandOctetCasts >= 7);
            SbUltCond(id + 0x60u, 1.8f, "", () => encounter.UcobMegaflareTowersCount > 0, enter: EnterSbUlt("P3MegaflareTower"));
            SbUltCond(id + 0x61u, 0.9f, "", () => encounter.UcobMegaflareStackActive, enter: EnterSbUlt("P3MegaflareStack"));
            SbUltCond(id + 0x70u, 2.3f, "Twintania bait", () => encounter.UcobGrandOctetAoesCount > 0);
            SbUltCond(id + 0x71u, 2.8f, "Stack", () => !encounter.UcobMegaflareStackActive, exit: ExitSbUlt("P3MegaflareStack"));
            SbUltCond(id + 0x72u, 1.2f, "", () => encounter.UcobGrandOctetCasts >= 8, exit: ExitSbUlt("P3GrandOctet"));
            SbUltCond(id + 0x73u, 0.8f, "Towers", () => encounter.UcobMegaflareTowerCasts > 0,
                enter: EnterSbUlt("P3Twister"), exit: ExitSbUlt("P3MegaflareTower"));
            SbUltCond(id + 0x74u, 0.5f, "Twisters", () => encounter.UcobTwisterActive("P3Twister"));
            SbUltTargetable(id + 0x1000u, twintania, true, 15.9f, "Adds appear",
                enter: () => encounter.SetUcobHatchActive(true), exit: ExitSbUlt("P3Twister"));
        }

        void P4PlummetBahamutsClaw(uint id, float delay)
        {
            SbUltCond(id, delay, "Cleave", () => encounter.UcobPlummetCasts > 0,
                enter: EnterSbUlt("LiquidHell", "Twister", "P1Plummet", "P2BahamutsClaw"),
                exit: ExitSbUlt("P1Plummet"));
            SbUltCond(id + 0x10u, 3.2f, "5-hit tankbuster end", () => encounter.UcobClawCasts > 4,
                exit: ExitSbUlt("P2BahamutsClaw"));
        }

        void P4LiquidHell(uint id, float delay)
        {
            SbUltCond(id, delay, "Puddle 1", () => encounter.UcobLiquidHellCasts("LiquidHell") >= 1);
            SbUltCond(id + 1u, 1.2f, "", () => encounter.UcobLiquidHellCasts("LiquidHell") >= 2);
            SbUltCond(id + 2u, 1.2f, "", () => encounter.UcobLiquidHellCasts("LiquidHell") >= 3);
            SbUltCond(id + 3u, 1.2f, "", () => encounter.UcobLiquidHellCasts("LiquidHell") >= 4);
            SbUltCond(id + 4u, 1.2f, "Puddle 5", () => encounter.UcobLiquidHellCasts("LiquidHell") >= 5);
        }

        void P4Twister(uint id, float delay)
        {
            SbUltCast(id, twintania, 9898u, delay, 2f, true);
            SbUltCond(id + 2u, 0.3f, "Twisters", () => encounter.UcobTwisterActive("Twister"));
        }

        void P4GenerateTwister(uint id, float delay)
        {
            SbUltCast(id, twintania, 9902u, delay, 3f, true, "Hatch");
            P4Twister(id + 0x100u, 2.2f);
        }

        void P4QuoteTwister(uint id, float delay)
        {
            SbUltCond(id, delay, "", () => encounter.UcobQuotePendingCount > 0, enter: EnterSbUlt("Quote"));
            SbUltCond(id + 0x10u, 5.1f, "Quote 1", () => encounter.UcobQuotePendingCount == 2,
                enter: EnterSbUlt("QuoteIronChariotLunarDynamo"));
            SbUltCond(id + 0x20u, 3.1f, "Quote 2", () => encounter.UcobQuotePendingCount == 1,
                enter: EnterSbUlt("QuoteRavenDive", "QuoteThermionicBeam"), exit: ExitSbUlt("QuoteIronChariotLunarDynamo"));
            SbUltCond(id + 0x30u, 3.1f, "Quote 3", () => encounter.UcobQuotePendingCount == 0,
                exit: ExitSbUlt("QuoteRavenDive", "QuoteThermionicBeam", "Quote"));
            P4Twister(id + 0x100u, 1.3f);
        }

        void P4Megaflare(uint id, float delay)
            => SbUltCast(id, nael, 9914u, delay, 5f, true, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void P4DeathSentenceRavensbeak(uint id, float delay)
            => SbUltCast(id, nael, 9910u, delay, 4f, true, "Tank swap",
                enter: EnterSbUlt("P1DeathSentence", "P2Ravensbeak"),
                exit: ExitSbUlt("P1DeathSentence", "P2Ravensbeak", "LiquidHell", "Twister"),
                hints: ScriptTimelineHint.Tankbuster);

        void P5Teraflare(uint id, float delay)
        {
            SbUltCond(id, delay, "", () => encounter.UcobTeraflareDownForTheCount,
                enter: EnterSbUlt("P5Teraflare"));
            SbUltCond(id + 1u, 13.2f, "", () => encounter.UcobTeraflareCasts > 0, exit: ExitSbUlt("P5Teraflare"));
            SbUltCond(id + 2u, 25.1f, "", () => encounter.UcobFlamesOfRebirthCasts > 0,
                enter: EnterSbUlt("P5FlamesOfRebirth"), exit: ExitSbUlt("P5FlamesOfRebirth"));
            SbUltTargetable(id + 3u, bahamutPrime, true, 19.9f, "Boss appears");
        }

        void P5MornAfah(uint id, float delay)
            => SbUltCast(id, bahamutPrime, 9964u, delay, 6f, true, "Stack",
                enter: EnterSbUlt("P5MornAfah"), exit: ExitSbUlt("P5MornAfah"),
                hints: ScriptTimelineHint.Raidwide);

        void P5AhkMorn(uint id, float delay, int count)
        {
            SbUltCast(id, bahamutPrime, 9962u, delay, 4f, true, "Tankbuster hit 1",
                enter: EnterSbUlt("P5AhkMorn"), hints: ScriptTimelineHint.Tankbuster);
            SbUltCond(id + 0x10u, 2.1f, "", () => encounter.UcobAhkMornCasts >= 2, hints: ScriptTimelineHint.Tankbuster);
            SbUltCond(id + 0x20u, 1.1f * (count - 2), $"Tankbuster hint {count}", () => encounter.UcobAhkMornCasts >= count,
                exit: ExitSbUlt("P5AhkMorn"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P5Exaflare(uint id, float delay)
        {
            SbUltCast(id, bahamutPrime, 9967u, delay, 4f, true, enter: encounter.ResetUcobExaflare);
            SbUltCond(id + 0x10u, 2f, "Exaflares 1", () => encounter.UcobExaflareCasts >= 2);
            SbUltCond(id + 0x20u, 3f, "Exaflares 2", () => encounter.UcobExaflareCasts >= 8);
            SbUltCond(id + 0x30u, 3f, "Exaflares 3", () => encounter.UcobExaflareCasts >= 18);
        }

        void P5Enrage(uint id, float delay)
        {
            SbUltCast(id, bahamutPrime, 9965u, delay, 10f, true, "Enrage", enter: EnterSbUlt("P5Enrage"));
            Add(id + 0x100u, 100f, "???", () => false);
        }

        if (encounter.StormbloodUltimatePhase == 0)
        {
            P1Plummet(0u, 6.2f);
            P1TwisterFireball(0x10000u, 4.1f);
            P1DeathSentence(0x20000u, 4.1f);
            P1Plummet(0x30000u, 3.2f);
            P1TwisterFireball(0x40000u, 3.2f);
            P1DeathSentence(0x50000u, 4.1f);
            Add(0xFF0000u, 10f, "???", () => false);
        }
        else if (encounter.StormbloodUltimatePhase == 1)
        {
            P1LiquidHell(0u, 9.3f);
            P1Generate(0x10000u, 1.2f);
            P1LiquidHell(0x20000u, 3.3f);
            P1DeathSentence(0x30000u, 3.2f);
            P1GenerateTwister(0x40000u, 4.2f);
            P1Plummet(0x50000u, 5.8f);
            P1LiquidHell(0x60000u, 5.4f);
            P1Generate(0x70000u, 1.2f);
            P1LiquidHell(0x80000u, 3.3f);
            P1DeathSentence(0x90000u, 3.2f);
            P1GenerateTwister(0xA0000u, 4.2f);
            P1Plummet(0xB0000u, 5.8f);
            Add(0xFF0000u, 10f, "???", () => false);
        }
        else if (encounter.StormbloodUltimatePhase == 2)
        {
            P1LiquidHell(0u, 9.4f);
            P1Generate(0x10000u, 1.2f);
            P1LiquidHellFireball(0x20000u, 3.3f);
            P1DeathSentence(0x30000u, 5.1f);
            P1Plummet(0x40000u, 3.2f);
            P1GenerateTwister(0x50000u, 4.1f);
            P1Plummet(0x60000u, 4.9f);
            P1LiquidHell(0x70000u, 2.3f);
            P1Generate(0x80000u, 1.2f);
            P1LiquidHellFireball(0x90000u, 3.3f);
            P1DeathSentence(0xA0000u, 5.1f);
            P1Plummet(0xB0000u, 3.2f);
            P1GenerateTwister(0xC0000u, 4.1f);
            P1Plummet(0xD0000u, 4.9f);
            Add(0xFF0000u, 10f, "???", () => false);
        }
        else if (encounter.StormbloodUltimatePhase == 3)
        {
            P2Heavensfall(0u, 8.4f);
            P2BahamutsFavor(0x10000u, 2.9f);
            P2Divebombs(0x20000u, 5.2f);
            P2BahamutsFavorQuote(0x30000u, 8.8f);
            P2BahamutsFavorQuote(0x40000u, 3f);
            P2Ravensbeak(0x50000u, 4.1f);
            Add(0xFF0000u, 100f, "???", () => false);
        }
        else if (encounter.StormbloodUltimatePhase == 4)
        {
            P3SeventhUmbralEra(0u, 5.3f);
            P3FlareBreath(0x10000u, 6.2f);
            P3Flatten(0x20000u, 4.1f);
            P3QuickmarchTrio(0x30000u, 3.2f);
            P3BlackfireTrio(0x40000u, 4.2f);
            P3FellruinTrio(0x50000u, 9.2f);
            P3HeavensfallTrio(0x60000u, 4.2f);
            P3TenstrikeTrio(0x70000u, 8.2f);
            P3GrandOctet(0x80000u, 4.2f);

            P4PlummetBahamutsClaw(0x100000u, 8.2f);
            P4LiquidHell(0x110000u, 0.1f);
            P4GenerateTwister(0x120000u, 1.2f);
            P4QuoteTwister(0x130000u, 2.4f);
            P4Megaflare(0x140000u, 5.8f);
            P4DeathSentenceRavensbeak(0x150000u, 4.2f);

            P4PlummetBahamutsClaw(0x160000u, 4.1f);
            P4LiquidHell(0x170000u, 5.9f);
            P4GenerateTwister(0x180000u, 1.2f);
            P4QuoteTwister(0x190000u, 2.4f);
            P4DeathSentenceRavensbeak(0x1A0000u, 8.8f);
            P4Megaflare(0x1B0000u, 7.1f);
            Add(0xFF0000u, 100f, "???", () => false);
        }
        else if (encounter.StormbloodUltimatePhase == 5)
        {
            P5Teraflare(0u, 4.1f);
            P5MornAfah(0x10000u, 0.1f);
            P5AhkMorn(0x20000u, 2.2f, 3);
            P5Exaflare(0x30000u, 5.1f);
            P5AhkMorn(0x40000u, 7.1f, 4);
            P5MornAfah(0x50000u, 7.3f);
            P5Exaflare(0x60000u, 8.2f);
            P5MornAfah(0x70000u, 7.1f);
            P5AhkMorn(0x80000u, 8.2f, 5);
            P5Exaflare(0x90000u, 7.2f);
            P5MornAfah(0xA0000u, 7.1f);
            P5AhkMorn(0xB0000u, 8.2f, 6);
            P5Exaflare(0xC0000u, 7.1f);
            P5MornAfah(0xD0000u, 7.1f);
            P5Enrage(0xE0000u, 2.1f);
        }
    }
}
