using MasterPlayer.Replay;
using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterSbEx(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.ActivateSbExRule(name);
    };

    private Action ExitSbEx(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.DeactivateSbExRule(name);
    };

    private Action CombineSbEx(Action? a, Action? b)
        => a == null ? (b ?? (() => { })) : b == null ? a : () => { a(); b(); };

    private Action CombineSbEx(params Action?[] actions)
    {
        Action? combined = null;
        foreach (var action in actions)
            combined = CombineSbEx(combined, action);
        return combined ?? (() => { });
    }

    private void SbExCondition(uint id, float expected, string component, Func<bool> ready,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, float maxOverdue = 1f)
        => Add(id, expected, name, () => !encounter.SbExHas(component) || ready(), true,
            enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);

    private void SbExActorCast(uint id, Func<BozjaActor?> actor, uint[] actions, float delay, float duration,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        Add(id, delay, "", () => actor() is { Destroyed: false, Cast: not null },
            actions: actions, hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1u, duration, name, () => actor() is not { Destroyed: false, Cast: not null },
            enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void SbExActorCastStart(uint id, Func<BozjaActor?> actor, uint[] actions, float delay,
        Action? enter = null, Action? exit = null, string name = "")
        => Add(id, delay, name, () => actor() is { Destroyed: false, Cast: not null },
            actions: actions, enter: enter, exit: exit, hints: ScriptTimelineHint.BossCastStart);

    private void SbExActorCastEnd(uint id, Func<BozjaActor?> actor, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, duration, name, () => actor() is not { Destroyed: false, Cast: not null },
            enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);

    private void SbExTargetable(uint id, Func<BozjaActor?> actor, bool targetable, float delay, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, delay, name, () => actor()?.Actor.Targetable == targetable,
            enter: enter, exit: exit,
            hints: hints == default ? (targetable ? ScriptTimelineHint.DowntimeEnd : ScriptTimelineHint.DowntimeStart) : hints);

    private void SbExCast(uint id, uint aid, float delay, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        Start(id, delay, [aid]);
        Add(id + 1u, duration, name, () => encounter.Primary?.Actor.Cast == null,
            enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void SbExCastMulti(uint id, uint[] actions, float delay, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        Start(id, delay, actions);
        Add(id + 1u, duration, name, () => encounter.Primary?.Actor.Cast == null,
            enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void SbExCastStart(uint id, uint aid, float delay, Action? enter = null)
        => Start(id, delay, [aid], enter: enter);

    private void SbExCastEnd(uint id, float duration, string name = "", Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, duration, name, () => encounter.Primary?.Actor.Cast == null,
            exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);

    // ========================== Ex6Byakko ==========================
    private BozjaActor? Ex6Boss() => encounter.Primary;
    private BozjaActor? Ex6Hakutei() => encounter.Ex6Hakutei();

    private void BuildEx6Byakko()
    {
        EnterSbEx("UnrelentingAnguish")();
        uint id = 0;
        Ex6StormPulse(id, 6.2f);
        Ex6HeavenlyStrike(id + 0x10000u, 2.1f);
        Ex6StateOfShock(id + 0x20000u, 6.1f);
        Ex6UnrelentingAnguish1(id + 0x30000u, 11.1f);
        Ex6Hakutei1(id + 0x40000u, 13.4f);
        Ex6Intermission(id + 0x50000u, 2.1f);
        Ex6HeavenlyStrike(id + 0x60000u, 7.2f);
        Ex6HundredfoldHavoc1(id + 0x70000u, 6.2f);
        Ex6UnrelentingAnguish2(id + 0x80000u, 11.5f);
        Ex6Hakutei2(id + 0x90000u, 8.9f);
        Ex6StormPulseDouble(id + 0xA0000u, 11.2f);
        Ex6HundredfoldHavoc2(id + 0xB0000u, 8f);
        Ex6HeavenlyStrike(id + 0xC0000u, 10.2f);
        Ex6StormPulseDouble(id + 0xD0000u, 6.2f);
        Ex6DistantClap(id + 0xE0000u, 6.1f);
        Ex6HeavenlyStrike(id + 0xF0000u, 2.1f);
        Ex6UnrelentingAnguish2(id + 0x100000u, 9.5f);
        Ex6StormPulseDouble(id + 0x110000u, 10.5f);
        Ex6HundredfoldHavoc1(id + 0x120000u, 6.1f);
        Ex6StormPulseQuadruple(id + 0x130000u, 11.5f);
        SbExCast(id + 0x140000u, 10761u, 2.1f, 8f, "Enrage");
    }

    private void Ex6StormPulse(uint id, float delay, string name = "Raidwide", Action? enter = null, Action? exit = null)
        => SbExCast(id, 10204u, delay, 4f, name, enter: enter, exit: exit, hints: ScriptTimelineHint.Raidwide);

    private void Ex6StormPulseDouble(uint id, float delay, Action? enter = null, Action? exit = null)
    {
        Ex6StormPulse(id, delay, "Raidwide 1", enter: enter);
        SbExCondition(id + 2u, 2.2f, "StormPulseRepeat", () => encounter.SbExCount("StormPulseRepeat") > 0, "Raidwide 2",
            enter: EnterSbEx("StormPulseRepeat"), exit: CombineSbEx(ExitSbEx("StormPulseRepeat"), exit), hints: ScriptTimelineHint.Raidwide);
    }

    private void Ex6StormPulseQuadruple(uint id, float delay)
    {
        Ex6StormPulse(id, delay, "Raidwide 1");
        SbExCondition(id + 2u, 2.2f, "StormPulseRepeat", () => encounter.SbExCount("StormPulseRepeat") > 0, "Raidwide 2",
            enter: EnterSbEx("StormPulseRepeat"), hints: ScriptTimelineHint.Raidwide);
        SbExCondition(id + 3u, 2.1f, "StormPulseRepeat", () => encounter.SbExCount("StormPulseRepeat") > 1, "Raidwide 3",
            hints: ScriptTimelineHint.Raidwide);
        SbExCondition(id + 4u, 2.1f, "StormPulseRepeat", () => encounter.SbExCount("StormPulseRepeat") > 2, "Raidwide 4",
            exit: ExitSbEx("StormPulseRepeat"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Ex6HeavenlyStrike(uint id, float delay, Action? enter = null, Action? exit = null)
        => SbExCast(id, 10202u, delay, 4f, "Tankbuster",
            enter: CombineSbEx(EnterSbEx("HeavenlyStrike"), enter),
            exit: CombineSbEx(ExitSbEx("HeavenlyStrike"), exit),
            hints: ScriptTimelineHint.Tankbuster);

    private void Ex6DistantClap(uint id, float delay)
        => SbExCast(id, 10205u, delay, 5f, "Donut",
            enter: EnterSbEx("DistantClap"), exit: ExitSbEx("DistantClap"));

    private void Ex6StateOfShock(uint id, float delay)
    {
        SbExCast(id, 10208u, delay, 4f);
        SbExCondition(id + 0x10u, 0.9f, "StateOfShock", () => encounter.Ex6StunCount > 0, "Grab tank",
            enter: EnterSbEx("StateOfShock", "HighestStakes"));
        SbExCast(id + 0x20u, 10210u, 1.5f, 5f);
        SbExCondition(id + 0x30u, 0.8f, "HighestStakes", () => encounter.SbExCount("HighestStakes") > 0, "Tower 1",
            exit: ExitSbEx("StateOfShock"));
        SbExCondition(id + 0x40u, 2f, "StateOfShock", () => encounter.SbExCount("StateOfShock") > 0, "",
            enter: EnterSbEx("StateOfShock"));
        SbExCondition(id + 0x41u, 0.9f, "StateOfShock", () => encounter.Ex6StunCount > 0, "Grab tank");
        SbExCast(id + 0x50u, 10210u, 1.2f, 5f);
        SbExCondition(id + 0x60u, 0.8f, "HighestStakes", () => encounter.SbExCount("HighestStakes") > 1, "Tower 2",
            exit: ExitSbEx("StateOfShock", "HighestStakes"));
    }

    private void Ex6UnrelentingAnguish1(uint id, float delay)
    {
        SbExCast(id, 10221u, delay, 3f, "Orbs start");
        Ex6StormPulse(id + 0x10u, 2.2f);
        SbExCondition(id + 0x20u, 2.9f, "OminousWind", () => encounter.Ex6OminousAny, "",
            enter: EnterSbEx("OminousWind"));
        SbExCast(id + 0x30u, 10201u, 4.5f, 4f, "Line",
            enter: EnterSbEx("FireAndLightningBoss"), exit: ExitSbEx("FireAndLightningBoss"));
        SbExCondition(id + 0x40u, 1.5f, "OminousWind", () => !encounter.Ex6OminousAny, "Orbs end",
            exit: ExitSbEx("OminousWind"));
    }

    private void Ex6Hakutei1(uint id, float delay)
    {
        SbExTargetable(id, Ex6Hakutei, true, delay, "Tiger appears",
            enter: EnterSbEx("AratamaPuddleBait"));
        SbExCondition(id + 0x10u, 3.1f, "AratamaPuddleBait", () => encounter.Ex6AratamaFinished > 0, "Puddle baits start",
            enter: EnterSbEx("AratamaPuddleVoidzone"));
        Ex6StormPulse(id + 0x20u, 4f, enter: EnterSbEx("SteelClaw"), exit: ExitSbEx("AratamaPuddleBait"));
        SbExCondition(id + 0x30u, 0.1f, "SteelClaw", () => encounter.SbExCount("SteelClaw") > 0, "Cleave 1");
        SbExCastStart(id + 0x40u, 10202u, 6f);
        SbExCondition(id + 0x41u, 0.1f, "SteelClaw", () => encounter.SbExCount("SteelClaw") > 1, "Cleave 2",
            enter: EnterSbEx("HeavenlyStrike"), exit: ExitSbEx("SteelClaw"));
        SbExCastEnd(id + 0x42u, 3.9f, "Tankbuster", exit: ExitSbEx("HeavenlyStrike"), hints: ScriptTimelineHint.Tankbuster);
        SbExTargetable(id + 0x50u, Ex6Hakutei, false, 3.1f, "Tiger disappears");

        SbExCondition(id + 0x60u, 0.7f, "WhiteHerald", () => encounter.Ex6WhiteHeraldActive, "",
            enter: EnterSbEx("WhiteHerald"));
        SbExCastStart(id + 0x61u, 10205u, 2.4f);
        SbExCondition(id + 0x62u, 2.7f, "WhiteHerald", () => encounter.Ex6WhiteHeraldFinished > 0, "Flare",
            enter: EnterSbEx("DistantClap"), exit: ExitSbEx("WhiteHerald"));
        SbExTargetable(id + 0x63u, Ex6Hakutei, true, 2f, "Tiger reappears");
        SbExCastEnd(id + 0x64u, 0.3f, "Donut", exit: ExitSbEx("DistantClap"));
        SbExCondition(id + 0x65u, 3.9f, "FireAndLightningAdd", () => encounter.SbExCount("FireAndLightningAdd") > 0 || !encounter.Casts.Any(c => c.Rule.Component == "FireAndLightningAdd"),
            "Line", enter: EnterSbEx("FireAndLightningAdd"), exit: ExitSbEx("FireAndLightningAdd"));
        Ex6StormPulse(id + 0x70u, 0.2f, exit: ExitSbEx("AratamaPuddleVoidzone"));
    }

    private void Ex6Intermission(uint id, float delay)
    {
        SbExTargetable(id, Ex6Boss, false, delay, "Boss disappears");
        SbExActorCast(id + 0x10u, Ex6Hakutei, [10233u], 4.4f, 20f, "Add enrage",
            enter: EnterSbEx("VoiceOfThunder"), exit: ExitSbEx("VoiceOfThunder"),
            hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.DowntimeStart);
        SbExCondition(id + 0x12u, 5.7f, "Intermission", () => encounter.Ex6IntermissionActive, "",
            enter: EnterSbEx("Intermission"),
            exit: () => encounter.SetEx6IntermissionArena());
        SbExCondition(id + 0x20u, 36.5f, "IntermissionSweepTheLeg", () => encounter.Ex6SweepIntermissionCount, "Donut 1",
            enter: EnterSbEx("IntermissionOrbAratama", "IntermissionSweepTheLeg"));
        SbExCondition(id + 0x21u, 5.7f, "ImperialGuard", () => encounter.SbExCount("ImperialGuard") > 0, "Line 1",
            enter: EnterSbEx("ImperialGuard"));
        SbExCondition(id + 0x22u, 12f, "ImperialGuard", () => encounter.SbExCount("ImperialGuard") > 1, "Line 2");
        SbExCondition(id + 0x23u, 13.6f, "IntermissionSweepTheLeg", () => encounter.SbExCount("IntermissionSweepTheLeg") > 1, "Donut 2",
            exit: ExitSbEx("IntermissionOrbAratama", "IntermissionSweepTheLeg"));
        SbExCondition(id + 0x24u, 3.4f, "ImperialGuard", () => encounter.SbExCount("ImperialGuard") > 2, "Line 3",
            exit: ExitSbEx("ImperialGuard"));
        SbExCondition(id + 0x25u, 7.5f, "Intermission", () => !encounter.Ex6IntermissionActive, "",
            exit: CombineSbEx(ExitSbEx("Intermission"), () => encounter.SetEx6NormalArena()));
        SbExCondition(id + 0x26u, 20.2f, "FellSwoop", () => encounter.SbExCount("FellSwoop") > 0, "Raidwide",
            enter: EnterSbEx("FellSwoop"), exit: ExitSbEx("FellSwoop"), hints: ScriptTimelineHint.Raidwide);
        SbExTargetable(id + 0x30u, Ex6Boss, true, 7.9f, "Boss reappears");
    }

    private void Ex6HundredfoldHavoc1(uint id, float delay)
    {
        SbExCondition(id, delay, "HundredfoldHavoc", () => encounter.Ex6Visible(null, encounter.SbExRule("HundredfoldHavoc")!).Any(), "",
            enter: EnterSbEx("HundredfoldHavoc"));
        SbExCastStart(id + 1u, 10208u, 2.1f);
        SbExCondition(id + 2u, 2.9f, "HundredfoldHavoc", () => encounter.SbExCount("HundredfoldHavoc") > 0, "Exaflares start");
        SbExCastEnd(id + 3u, 1.1f);

        SbExCondition(id + 0x10u, 0.9f, "StateOfShock", () => encounter.Ex6StunCount > 0, "Grab tank",
            enter: EnterSbEx("StateOfShock", "HighestStakes"));
        SbExCast(id + 0x20u, 10210u, 1.5f, 5f, exit: ExitSbEx("HundredfoldHavoc"));
        SbExCondition(id + 0x30u, 0.8f, "HighestStakes", () => encounter.SbExCount("HighestStakes") > 0, "Tower 1",
            exit: ExitSbEx("StateOfShock"));
        SbExCondition(id + 0x40u, 2f, "StateOfShock", () => encounter.SbExCount("StateOfShock") > 0, "",
            enter: EnterSbEx("StateOfShock"));
        SbExCondition(id + 0x41u, 0.9f, "StateOfShock", () => encounter.Ex6StunCount > 0, "Grab tank");
        SbExCast(id + 0x50u, 10210u, 1.3f, 5f);
        SbExCondition(id + 0x60u, 0.8f, "HighestStakes", () => encounter.SbExCount("HighestStakes") > 1, "Tower 2",
            exit: ExitSbEx("StateOfShock", "HighestStakes"));
        SbExCast(id + 0x1000u, 10203u, 1.9f, 4f, "Wide cone",
            enter: EnterSbEx("SweepTheLegBoss"), exit: ExitSbEx("SweepTheLegBoss"));
    }

    private void Ex6UnrelentingAnguish2(uint id, float delay)
    {
        SbExCast(id, 10221u, delay, 3f, "Orbs start");
        Ex6StormPulseDouble(id + 0x10u, 2.1f);
        SbExCondition(id + 0x20u, 2f, "GaleForce", () => encounter.Ex6GaleForceActive, "",
            enter: EnterSbEx("GaleForce"));
        SbExCondition(id + 0x21u, 6.9f, "OminousWind", () => encounter.Ex6OminousAny, "",
            enter: EnterSbEx("VacuumClaw", "OminousWind"));
        SbExCondition(id + 0x22u, 1.2f, "GaleForce", () => encounter.Ex6GaleForceCasts > 0, "Baits",
            exit: ExitSbEx("GaleForce"));
        SbExCast(id + 0x30u, 10201u, 3.4f, 4f, "Line",
            enter: EnterSbEx("FireAndLightningBoss"), exit: ExitSbEx("FireAndLightningBoss"));
        SbExCondition(id + 0x40u, 1.5f, "OminousWind", () => !encounter.Ex6OminousAny, "Orbs end",
            exit: ExitSbEx("OminousWind"));
        SbExCast(id + 0x50u, 10201u, 3.4f, 4f, "Line",
            enter: EnterSbEx("FireAndLightningBoss"), exit: ExitSbEx("FireAndLightningBoss"));
        SbExCondition(id + 0x60u, 0.7f, "VacuumClaw", () => !encounter.Ex6VacuumActive, "Voidzones end",
            exit: ExitSbEx("VacuumClaw"));
    }

    private void Ex6Hakutei2(uint id, float delay)
    {
        SbExTargetable(id, Ex6Hakutei, true, delay, "Tiger appears", enter: EnterSbEx("AratamaPuddleBait"));
        SbExCondition(id + 0x10u, 3.1f, "AratamaPuddleBait", () => encounter.Ex6AratamaFinished > 0, "Puddle baits start",
            enter: EnterSbEx("AratamaPuddleVoidzone"));
        SbExTargetable(id + 0x20u, Ex6Hakutei, false, 6f, "Tiger disappears");
        SbExCondition(id + 0x30u, 0.7f, "WhiteHerald", () => encounter.Ex6WhiteHeraldActive, "", enter: EnterSbEx("WhiteHerald"));
        SbExCastStart(id + 0x31u, 10205u, 2.4f);
        SbExCondition(id + 0x32u, 2.7f, "WhiteHerald", () => encounter.Ex6WhiteHeraldFinished > 0, "Flare",
            enter: EnterSbEx("DistantClap"), exit: ExitSbEx("WhiteHerald"));
        SbExTargetable(id + 0x33u, Ex6Hakutei, true, 2f, "Tiger reappears");
        SbExCastEnd(id + 0x34u, 0.3f, "Donut 1", exit: ExitSbEx("DistantClap"));
        SbExCastStart(id + 0x40u, 10205u, 3.2f, enter: EnterSbEx("FireAndLightningAdd"));
        SbExCondition(id + 0x41u, 0.7f, "FireAndLightningAdd", () => true, "Line 1",
            enter: EnterSbEx("DistantClap"), exit: ExitSbEx("FireAndLightningAdd"));
        SbExCastEnd(id + 0x42u, 4.3f, "Donut 2", exit: ExitSbEx("DistantClap"));
        SbExCondition(id + 0x50u, 4f, "FireAndLightningAdd", () => true, "Line 2",
            enter: EnterSbEx("FireAndLightningAdd"), exit: ExitSbEx("FireAndLightningAdd"));
        Ex6HeavenlyStrike(id + 0x100u, 3.2f, enter: EnterSbEx("SteelClaw"), exit: ExitSbEx("SteelClaw"));
        SbExActorCastStart(id + 0x200u, Ex6Hakutei, [10233u], 10.6f, enter: EnterSbEx("VoiceOfThunder"), exit: ExitSbEx("AratamaPuddleVoidzone"));
        Ex6StormPulseDouble(id + 0x210u, 5.6f);
        SbExActorCastEnd(id + 0x220u, Ex6Hakutei, 8.2f, "Add enrage", exit: ExitSbEx("VoiceOfThunder"), hints: ScriptTimelineHint.Raidwide);
        SbExCast(id + 0x300u, 10201u, 8.3f, 4f, "Line", enter: EnterSbEx("FireAndLightningBoss"), exit: ExitSbEx("FireAndLightningBoss"));
    }

    private void Ex6HundredfoldHavoc2(uint id, float delay)
    {
        SbExCondition(id, delay, "GaleForce", () => encounter.Ex6GaleForceActive, "", enter: EnterSbEx("GaleForce"));
        SbExCondition(id + 0x10u, 2.2f, "HundredfoldHavoc", () => encounter.Ex6Visible(null, encounter.SbExRule("HundredfoldHavoc")!).Any(), "",
            enter: EnterSbEx("HundredfoldHavoc"));
        SbExCastStart(id + 0x11u, 10208u, 4.6f);
        SbExCondition(id + 0x12u, 0.4f, "HundredfoldHavoc", () => encounter.SbExCount("HundredfoldHavoc") > 0, "Exaflares start");
        SbExCondition(id + 0x13u, 0.9f, "GaleForce", () => encounter.Ex6GaleForceCasts > 0, "Baits",
            enter: EnterSbEx("VacuumClaw"), exit: ExitSbEx("GaleForce"));
        SbExCastEnd(id + 0x14u, 2.7f);
        SbExCondition(id + 0x20u, 0.9f, "StateOfShock", () => encounter.Ex6StunCount > 0, "Grab tank",
            enter: EnterSbEx("StateOfShock", "HighestStakes"));
        SbExCast(id + 0x30u, 10210u, 1.3f, 5f, exit: ExitSbEx("HundredfoldHavoc"));
        SbExCondition(id + 0x40u, 0.8f, "HighestStakes", () => encounter.SbExCount("HighestStakes") > 0, "Tower 1",
            exit: ExitSbEx("StateOfShock"));
        SbExCondition(id + 0x50u, 2f, "StateOfShock", () => encounter.SbExCount("StateOfShock") > 0, "", enter: EnterSbEx("StateOfShock"));
        SbExCondition(id + 0x51u, 0.9f, "StateOfShock", () => encounter.Ex6StunCount > 0, "Grab tank");
        SbExCast(id + 0x60u, 10210u, 1.2f, 5f, exit: ExitSbEx("VacuumClaw"));
        SbExCondition(id + 0x70u, 0.8f, "HighestStakes", () => encounter.SbExCount("HighestStakes") > 1, "Tower 2",
            exit: ExitSbEx("StateOfShock", "HighestStakes"));
        SbExCast(id + 0x1000u, 10203u, 1.9f, 4f, "Wide cone",
            enter: EnterSbEx("SweepTheLegBoss"), exit: ExitSbEx("SweepTheLegBoss"));
    }

    // ========================== Ex7Suzaku ==========================
    private BozjaActor? Ex7ScarletFeverHelper()
        => encounter.Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x233Cu && a.Cast?.ActionId == 13017u);

    private void BuildEx7Suzaku()
    {
        uint id = 0;
        Ex7Screams(id, 6.1f);
        Ex7PhoenixDown(id + 0x10000u, 8.5f);
        Ex7LimitBreakPhase(id + 0x20000u, 6.7f);
        Ex7Phase2Start(id + 0x30000u, 6.2f);
        Ex7Hotspot1(id + 0x40000u, 12.8f);
        Ex7Phase2AfterHotspot1(id + 0x50000u, 9.9f);
        Ex7Hotspot2(id + 0x60000u, 13.9f);
        Ex7Phase2AfterHotspot2(id + 0x70000u, 9.5f);
        Ex7Hotspot3(id + 0x80000u, 16.9f);
        Ex7Phase2AfterHotspot3(id + 0x90000u, 16.9f);
        Add(id + 0xA0000u, 23.5f, "Enrage", () => false);
    }

    private void Ex7Screams(uint id, float delay)
    {
        SbExCast(id, 13010u, delay, 3f, "Raidwide",
            enter: EnterSbEx("Rout", "RekindleP1"), hints: ScriptTimelineHint.Raidwide);
        SbExCondition(id + 0x10u, 9.9f, "RekindleP1", () => encounter.Ex7SpreadsP1Active, "Spreadmarkers appear");
        SbExCondition(id + 0x20u, 3.1f, "Rout", () => !encounter.Casts.Any(c => c.Rule.Component == "Rout"), "Rect AOE",
            exit: ExitSbEx("Rout"));
        SbExCondition(id + 0x30u, 2f, "RekindleP1", () => !encounter.Ex7SpreadsP1Active, "Spreads resolve",
            exit: CombineSbEx(EnterSbEx("FleetingSummer"), ExitSbEx("RekindleP1")));
        SbExCondition(id + 0x40u, 8.9f, "FleetingSummer", () => !encounter.Casts.Any(c => c.Rule.Component == "FleetingSummer"), "Cone AOE",
            exit: ExitSbEx("FleetingSummer"));
        SbExCast(id + 0x50u, 13009u, 4.6f, 3f, "Tankbuster", hints: ScriptTimelineHint.Tankbuster);
    }

    private void Ex7PhoenixDown(uint id, float delay)
    {
        SbExCast(id, 12836u, delay, 3f, "Feathers spawn");
        Add(id + 0x10u, 1f, "Feathers targetable", () => encounter.Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x2466u && a.Actor.Targetable),
            enter: EnterSbEx("RekindleP1", "ScarletPlumeTailFeather"));
        SbExCondition(id + 0x20u, 7.4f, "RekindleP1", () => encounter.Ex7SpreadsP1Active, "Spreadmarkers appear");
        SbExCondition(id + 0x30u, 5.1f, "RekindleP1", () => !encounter.Ex7SpreadsP1Active, "Spreads resolve",
            exit: ExitSbEx("RekindleP1"));
        SbExCast(id + 0x40u, 13009u, 7.9f, 10.9f, "Tankbuster", hints: ScriptTimelineHint.Tankbuster);
        SbExCondition(id + 0x50u, 1.1f, "ScarletPlumeTailFeather", () => encounter.Ex7FeatherAoeCount == 0, "Feathers resolve",
            exit: ExitSbEx("ScarletPlumeTailFeather"));
        SbExCast(id + 0x60u, 13010u, 9.4f, 3f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        Add(id + 0x70u, 10.1f, "Birds enrage", () => encounter.Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2465u).All(a => a.Actor.Dead));
        SbExTargetable(id + 0x80u, () => encounter.Primary, false, 1.4f, hints: ScriptTimelineHint.None);
        SbExTargetable(id + 0x90u, () => encounter.Primary, true, 0.7f, hints: ScriptTimelineHint.None);
    }

    private void Ex7LimitBreakPhase(uint id, float delay)
    {
        SbExTargetable(id, () => encounter.Primary, false, delay,
            enter: EnterSbEx("RapturousEchoTowers", "ScarletMelody"));
        SbExCondition(id + 0x10u, 20.4f, "RapturousEchoTowers", () => encounter.Ex7EchoTowerCount != 0, "DDR start");
        SbExCondition(id + 0x20u, 31.2f, "RapturousEchoTowers", () => encounter.Ex7EchoTowerCount == 0, "DDR end",
            exit: ExitSbEx("RapturousEchoTowers", "ScarletMelody"));
        SbExActorCast(id + 0x30u, Ex7ScarletFeverHelper, [13017u], 4.9f, 7f, "Raidwide",
            enter: EnterSbEx("ArenaChange"), hints: ScriptTimelineHint.Raidwide);
        Add(id + 0x40u, 0.7f, "Donut arena", () => encounter.Ex7ArenaIsPhase2, exit: ExitSbEx("ArenaChange"));
        SbExTargetable(id + 0x50u, () => encounter.Primary, true, 4f);
    }

    private void Ex7Phase2Start(uint id, float delay)
    {
        Ex7SouthronStar(id, delay, exit: EnterSbEx("MesmerizingMelody"));
        SbExCondition(id + 0x10u, 11.1f, "MesmerizingMelody", () => encounter.Ex7MelodicCasts != 0, "Pull",
            exit: CombineSbEx(ExitSbEx("MesmerizingMelody"), EnterSbEx("RekindleP2")), hints: ScriptTimelineHint.Knockback);
        Ex7RekindleWellScathing(id + 0x20u, 3.1f);
        Ex7PhantomFlurry(id + 0x70u, 1f, exit: EnterSbEx("Hotspot"));
    }

    private void Ex7Hotspot1(uint id, float delay)
    {
        SbExCondition(id, delay, "Hotspot", () => encounter.Ex7HotspotCount == 16, "Panels");
        float[] delays = [11.7f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 10.7f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f];
        for (var i = 0; i < 16; ++i)
        {
            var casts = i + 1;
            SbExCondition(id + (uint)(casts * 0x10u), delays[i], "Hotspot", () => encounter.Ex7HotspotCasts == casts,
                $"Hotspot {casts}", exit: i == 15 ? ExitSbEx("Hotspot") : null);
        }
    }

    private void Ex7Hotspot2(uint id, float delay)
    {
        SbExCondition(id, delay, "Hotspot", () => encounter.Ex7HotspotCount == 16, "Panels");
        Ex7KnockbackOrPull(id + 0x10u, 1.6f);
        float[] delays = [6.1f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 5.4f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f];
        for (var i = 0; i < 8; ++i)
        {
            var casts = i + 1;
            SbExCondition(id + 0x10u + (uint)(casts * 0x10u), delays[i], "Hotspot", () => encounter.Ex7HotspotCasts == casts, $"Hotspot {casts}");
        }
        Ex7SouthronStar(id + 0xA0u, 1.4f);
        for (var i = 8; i < 16; ++i)
        {
            var casts = i + 1;
            SbExCondition(id + 0xA0u + (uint)((casts - 8) * 0x10u), delays[i], "Hotspot", () => encounter.Ex7HotspotCasts == casts,
                $"Hotspot {casts}", exit: i == 15 ? ExitSbEx("Hotspot") : null);
        }
    }

    private void Ex7Hotspot3(uint id, float delay)
    {
        SbExCondition(id, delay, "Hotspot", () => encounter.Ex7HotspotCount == 8, "Panels", enter: EnterSbEx("RekindleP2"));
        SbExCondition(id + 0x10u, 2.9f, "RekindleP2", () => encounter.Ex7SpreadsP2Active, "Spreadmarkers appear", exit: EnterSbEx("WellOfFlame"));
        SbExCondition(id + 0x20u, 4.1f, "WellOfFlame", () => !encounter.Casts.Any(c => c.Rule.Component == "WellOfFlame"), "Frontal AOE", exit: ExitSbEx("WellOfFlame"));
        SbExCondition(id + 0x30u, 1f, "RekindleP2", () => !encounter.Ex7SpreadsP2Active, "Spreads resolve", exit: ExitSbEx("RekindleP2"));
        float[] delays = [6.1f, 1.25f, 1.25f, 1.25f, 0.45f, 1.25f, 1.25f, 0.25f, 5.3f, 1.25f, 1.25f, 1.25f, 0.65f, 1.25f, 1.25f, 1.25f];
        for (var i = 0; i < 4; ++i)
        {
            var casts = i + 1;
            SbExCondition(id + 0x30u + (uint)(casts * 0x10u), delays[i], "Hotspot", () => encounter.Ex7HotspotCasts == casts, $"Hotspot {casts}");
        }
        SbExCondition(id + 0x80u, 5f, "PayThePiperHotspotCombo", () => encounter.Ex7MarchHotspotAny, "Forced march tethers");
        SbExCondition(id + 0x90u, 10.3f, "PayThePiperHotspotCombo", () => encounter.Ex7MarchHotspotActive != 0, "Forced march starts");
        for (var i = 4; i < 8; ++i)
        {
            var casts = i + 1;
            SbExCondition(id + 0x90u + (uint)((casts - 4) * 0x10u), delays[i], "Hotspot", () => encounter.Ex7HotspotCasts == casts, $"Hotspot {casts}");
            if (i == 6)
                SbExCondition(id + 0xC1u, 1f, "PayThePiperHotspotCombo", () => encounter.Ex7MarchHotspotActive == 0, "Forced march ends");
        }
        Ex7KnockbackOrPull(id + 0xE0u, 5.8f, exit: ExitSbEx("PayThePiperHotspotCombo"));
        for (var i = 8; i < 12; ++i)
        {
            var casts = i + 1;
            SbExCondition(id + 0xE0u + (uint)((casts - 8) * 0x10u), delays[i], "Hotspot", () => encounter.Ex7HotspotCasts + 8 == casts, $"Hotspot {casts}");
        }
        Ex7PhantomFlurry(id + 0x130u, 3.2f);
        for (var i = 12; i < 16; ++i)
        {
            var casts = i + 1;
            SbExCondition(id + 0x160u + (uint)((casts - 12) * 0x10u), delays[i], "Hotspot", () => encounter.Ex7HotspotCasts + 8 == casts,
                $"Hotspot {casts}", exit: i == 15 ? ExitSbEx("Hotspot") : null);
        }
    }

    private void Ex7Phase2AfterHotspot1(uint id, float delay)
    {
        Ex7KnockbackOrPull(id, delay);
        SbExCast(id + 0x10u, 13028u, 7.2f, 4f, enter: EnterSbEx("PayThePiperRegular"));
        SbExCondition(id + 0x20u, 2.5f, "PayThePiperRegular", () => encounter.Ex7MarchRegularAny, "Forced march tethers");
        SbExCondition(id + 0x30u, 10.3f, "PayThePiperRegular", () => encounter.Ex7MarchRegularActive != 0, "Forced march starts");
        SbExCondition(id + 0x40u, 4f, "PayThePiperRegular", () => encounter.Ex7MarchRegularActive == 0, "Forced march ends",
            exit: CombineSbEx(ExitSbEx("PayThePiperRegular"), EnterSbEx("RekindleP2")));
        Ex7RekindleWellScathing(id + 0x50u, 0.5f);
        Ex7PhantomFlurry(id + 0xA0u, 4f, 1.6f, exit: EnterSbEx("Hotspot"));
    }

    private void Ex7Phase2AfterHotspot2(uint id, float delay)
    {
        Ex7PhantomFlurry(id, delay);
        Ex7SouthronStar(id + 0x40u, 5.1f, exit: EnterSbEx("RuthlessRefrain", "IncandescentInterlude", "RekindleP2"));
        SbExCondition(id + 0x50u, 14.3f, "IncandescentInterlude", () => encounter.Ex7InterludeCacheCount != 0, "Towers appear");
        SbExCondition(id + 0x60u, 4.8f, "RekindleP2", () => encounter.Ex7SpreadsP2Active, "Spreadmarkers appear");
        SbExCondition(id + 0x70u, 2.5f, "RuthlessRefrain", () => encounter.Ex7RefrainCasts != 0, "Knockback",
            exit: ExitSbEx("RuthlessRefrain"), hints: ScriptTimelineHint.Knockback);
        SbExCondition(id + 0x80u, 2.3f, "IncandescentInterlude", () => encounter.Ex7InterludeTowerCount == 0, "Towers resolve",
            exit: ExitSbEx("IncandescentInterlude"));
        SbExCondition(id + 0x90u, 0.25f, "RekindleP2", () => !encounter.Ex7SpreadsP2Active, "Spreads resolve",
            exit: CombineSbEx(EnterSbEx("WellOfFlame"), ExitSbEx("RekindleP2")));
        SbExCondition(id + 0xA0u, 4.8f, "WellOfFlame", () => !encounter.Casts.Any(c => c.Rule.Component == "WellOfFlame"), "Frontal AOE",
            exit: CombineSbEx(ExitSbEx("WellOfFlame"), EnterSbEx("PayThePiperHotspotCombo", "Hotspot")));
    }

    private void Ex7Phase2AfterHotspot3(uint id, float delay)
    {
        Ex7SouthronStar(id, delay);
        Ex7KnockbackOrPull(id + 0x10u, 9.1f, exit: EnterSbEx("RekindleP2"));
        Ex7RekindleWellScathing(id + 0x20u, 8.2f);
        Ex7PhantomFlurry(id + 0x70u, 1f);
        Ex7SouthronStar(id + 0xB0u, 5.1f);
        Ex7KnockbackOrPull(id + 0xC0u, 9.1f);
        Ex7SouthronStar(id + 0xD0u, 9.2f);
        Ex7PhantomFlurry(id + 0xE0u, 2.6f);
    }

    private void Ex7PhantomFlurry(uint id, float delay, float delay2 = 1.6f, Action? exit = null)
    {
        SbExCast(id, 13020u, delay, 4f, enter: EnterSbEx("PhantomFlurryAOE", "PhantomFlurryTB"));
        SbExCondition(id + 0x10u, 0.1f, "PhantomFlurryTB", () => encounter.Ex7FlurryCasts == 1, "Tank swap", hints: ScriptTimelineHint.Tankbuster);
        SbExCondition(id + 0x20u, 6.1f, "PhantomFlurryAOE", () => !encounter.Casts.Any(c => c.Rule.Component == "PhantomFlurryAOE"), "Frontal AOE",
            exit: ExitSbEx("PhantomFlurryAOE"));
        SbExCondition(id + 0x30u, delay2, "PhantomFlurryTB", () => encounter.Ex7FlurryCasts == 2,
            exit: CombineSbEx(ExitSbEx("PhantomFlurryTB"), exit));
    }

    private void Ex7KnockbackOrPull(uint id, float delay, Action? exit = null)
        => SbExCastMulti(id, [13018u, 13019u], delay, 4f, "Knockback OR Pull",
            enter: EnterSbEx("MesmerizingMelody", "RuthlessRefrain"),
            exit: CombineSbEx(ExitSbEx("MesmerizingMelody", "RuthlessRefrain"), exit),
            hints: ScriptTimelineHint.Knockback);

    private void Ex7SouthronStar(uint id, float delay, Action? exit = null)
        => SbExCast(id, 13023u, delay, 4f, "Raidwide", exit: exit, hints: ScriptTimelineHint.Raidwide);

    private void Ex7RekindleWellScathing(uint id, float delay)
    {
        SbExCondition(id, delay, "RekindleP2", () => encounter.Ex7SpreadsP2Active, "Spreadmarkers appear", exit: EnterSbEx("WellOfFlame"));
        SbExCondition(id + 0x10u, 4.2f, "WellOfFlame", () => !encounter.Casts.Any(c => c.Rule.Component == "WellOfFlame"), "Frontal AOE", exit: ExitSbEx("WellOfFlame"));
        SbExCondition(id + 0x20u, 0.9f, "RekindleP2", () => !encounter.Ex7SpreadsP2Active, "Spreads resolve",
            exit: CombineSbEx(ExitSbEx("RekindleP2"), EnterSbEx("ScathingNet")));
        SbExCondition(id + 0x30u, 1.2f, "ScathingNet", () => encounter.Ex7ScathingActive, "Stackmarker appears");
        SbExCondition(id + 0x40u, 5.1f, "ScathingNet", () => !encounter.Ex7ScathingActive, "Stack resolves", exit: ExitSbEx("ScathingNet"));
    }

    // ========================== Ex8Seiryu ==========================
    private void BuildEx8Seiryu()
    {
        if (encounter.StormbloodExtremePhase == 0)
        {
            if (encounter.Primary == null || encounter.Primary.Destroyed || !encounter.Primary.Actor.Targetable)
            {
                encounter.SetSbExPhase(1);
                BuildEx8Intermission();
                return;
            }
            Ex8Phase1();
            return;
        }
        if (encounter.StormbloodExtremePhase == 1)
        {
            if (encounter.Primary == null || encounter.Primary.Destroyed || encounter.Ex8StrengthCasts != 0)
            {
                encounter.SetEx8Phase2WaterArena();
                encounter.SetSbExPhase(2);
                BuildEx8Phase3();
                return;
            }
            BuildEx8Intermission();
            return;
        }
        if (encounter.StormbloodExtremePhase == 2)
        {
            if (encounter.Primary == null || encounter.Primary.Destroyed || encounter.Primary.Actor.Dead)
                return;
            BuildEx8Phase3();
        }
    }

    private void Ex8Phase1()
    {
        uint id = 0;
        Ex8FifthElement(id, 8.1f);
        Ex8SerpentAscending1(id + 0x10000u, 9.1f);
        Ex8Cursekeeper1(id + 0x20000u, 5.1f);
        Add(id + 0x30000u, 11.2f, "Intermission (timing varies)", () => false, hints: ScriptTimelineHint.DowntimeStart);
    }

    private void BuildEx8Intermission()
    {
        uint id = 0x100000u;
        Ex8IntermissionPart1(id, 5f);
        Ex8IntermissionPart2(id + 0x10000u, 1.9f);
        Add(id + 0x20000u, 68.8f, "Enrage or raidwide", () => false, hints: ScriptTimelineHint.DowntimeStart);
    }

    private void BuildEx8Phase3()
    {
        EnterSbEx("GreatTyphoonCone", "GreatTyphoonDonut", "ArenaChanges")();
        uint id = 0x200000u;
        SbExTargetable(id, () => encounter.Primary, true, 29.7f, "Boss targetable", hints: ScriptTimelineHint.DowntimeEnd);
        Ex8CoursingRiverHandprintForceOfNature(id + 0x10000u, 18.8f);
        Ex8ForbiddenArts(id + 0x20000u, 0.7f);
        Ex8OnmyoSerpentEye(id + 0x30000u, 26.7f);
        Ex8FortuneCalamity(id + 0x40000u, 16f);
        Ex8OnmyoSerpentEye(id + 0x50000u, 5.8f);
        Ex8FifthElement(id + 0x60000u, 3.6f);
        Ex8SerpentAscending2(id + 0x70000u, 16.2f);
        Ex8ForbiddenArts(id + 0x70000u, 2f);
        Ex8FifthElement(id + 0x80000u, 3.2f);
        Ex8Cursekeeper1(id + 0x90000u, 7.2f);
        Ex8Cursekeeper2(id + 0xA0000u, 1.1f);
        Ex8PseudoAddPhase(id + 0xB0000u, 25.5f);
        Ex8CoursingForce(id + 0xC0000u, 8.6f);
        Ex8OnmyoHandprint(id + 0xD0000u, 8.6f);
        Ex8CoursingForce(id + 0xE0000u, 8.6f);
        Ex8ForbiddenArts(id + 0xF0000u, 2.2f);
        Ex8FifthElement(id + 0x100000u, 3.2f);
        Ex8Cursekeeper1(id + 0x110000u, 12.2f);
        Ex8Cursekeeper2(id + 0x120000u, 1.1f);
        Ex8OnmyoSerpentEye(id + 0x130000u, 12.8f);
        Ex8SerpentAscending3(id + 0x140000u, 8.5f);
        Ex8FifthElement(id + 0x150000u, 0.6f);
        Ex8FifthElement(id + 0x160000u, 15.6f);
        Ex8FifthElement(id + 0x170000u, 3.2f);
        Add(id + 0x180000u, 22f, "Enrage", () => false);
    }

    private void Ex8FifthElement(uint id, float delay)
        => SbExCast(id, 14275u, delay, 4f, "Raidwide",
            enter: EnterSbEx("FifthElement"), exit: ExitSbEx("FifthElement"), hints: ScriptTimelineHint.Raidwide);

    private void Ex8SerpentAscending1(uint id, float delay)
    {
        SbExCondition(id, delay, "SerpentDescendingSpread", () => encounter.Ex8SpreadsActive, "Spreads appear",
            enter: EnterSbEx("SerpentDescendingSpread"), exit: EnterSbEx("FortuneCalamityBladeSigil"));
        SbExCondition(id + 0x10u, 6.1f, "SerpentDescendingSpread", () => !encounter.Ex8SpreadsActive, "Spreads resolve",
            exit: ExitSbEx("SerpentDescendingSpread"));
        SbExCondition(id + 0x20u, 1.8f, "FortuneCalamityBladeSigil", () => encounter.Ex8FortuneCasts == 9, "Criss-cross AOEs",
            exit: ExitSbEx("FortuneCalamityBladeSigil"));
        SbExCondition(id + 0x30u, 7.3f, "OnmyoSerpentEyeSigil", () => encounter.Ex8OnmyoCasts == 1, "Circle AOE",
            enter: EnterSbEx("OnmyoSerpentEyeSigil"), exit: ExitSbEx("OnmyoSerpentEyeSigil"));
    }

    private void Ex8Cursekeeper1(uint id, float delay)
    {
        SbExCondition(id, delay, "Cursekeeper", () => encounter.Ex8CurseActive, "Tank swap",
            enter: EnterSbEx("KarmicCurse", "Cursekeeper"));
        SbExCondition(id + 0x10u, 8.1f, "Cursekeeper", () => encounter.Ex8CurseCasts != 0, "Tankbuster",
            exit: ExitSbEx("Cursekeeper"), hints: ScriptTimelineHint.Tankbuster);
        SbExCondition(id + 0x20u, 4f, "KarmicCurse", () => encounter.Ex8KarmicCasts != 0, "Raidwide",
            exit: ExitSbEx("KarmicCurse"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Ex8Cursekeeper2(uint id, float delay)
    {
        SbExCondition(id, delay, "Cursekeeper", () => encounter.Ex8CurseActive, "Tank swap",
            enter: EnterSbEx("KarmicCurse", "Cursekeeper"));
        SbExCondition(id + 0x10u, 8.1f, "Cursekeeper", () => encounter.Ex8CurseCasts != 0, "Tankbuster",
            exit: ExitSbEx("Cursekeeper"), hints: ScriptTimelineHint.Tankbuster);
        SbExCondition(id + 0x20u, 4f, "KarmicCurse", () => encounter.Ex8KarmicCasts != 0, "Raidwide",
            exit: CombineSbEx(ExitSbEx("KarmicCurse"), EnterSbEx("FifthElement")), hints: ScriptTimelineHint.Raidwide);
        SbExCondition(id + 0x30u, 1.8f, "FifthElement", () => encounter.Ex8FifthElementCasts != 0, "Raidwide",
            exit: ExitSbEx("FifthElement"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Ex8IntermissionPart1(uint id, float delay)
    {
        SbExTargetable(id, () => encounter.Primary, false, delay, "Boss untargetable");
        SbExCondition(id + 0x10u, 5f, "BlueBolt", () => encounter.Ex8BlueBoltActive, "Line stack + baits appear",
            enter: EnterSbEx("BlueBolt", "BlueBoltStretch", "RedRush"));
        SbExCondition(id + 0x20u, 6f, "BlueBolt", () => !encounter.Ex8BlueBoltActive, "Line stack + baits resolve",
            exit: ExitSbEx("BlueBolt", "BlueBoltStretch", "RedRush"));
        SbExCondition(id + 0x30u, 4.8f, "HundredTonzeSwing", () => encounter.Ex8HundredTonzeCasts == 2, "Circle AOEs",
            enter: EnterSbEx("HundredTonzeSwing"), exit: ExitSbEx("HundredTonzeSwing"));
        SbExCondition(id + 0x40u, 3.1f, "Kanabo", () => encounter.Ex8KanaboActive, "Tank tethers appear",
            enter: EnterSbEx("Kanabo", "YamaKagura"));
        SbExCondition(id + 0x50u, 3.2f, "YamaKagura", () => encounter.Ex8YamaKaguraCasts == 4, "Rect AOEs",
            exit: ExitSbEx("YamaKagura"));
        SbExCondition(id + 0x60u, 3.1f, "Kanabo", () => encounter.Ex8KanaboCasts == 2, "Tankbusters",
            exit: ExitSbEx("Kanabo"), hints: ScriptTimelineHint.Tankbuster | ScriptTimelineHint.DowntimeEnd);
    }

    private void Ex8IntermissionPart2(uint id, float delay)
        => SbExCondition(id, delay, "Adds", () => encounter.Ex8AddsStarted, "Adds appear",
            enter: EnterSbEx("Adds", "StrengthOfSpirit", "Stoneskin"));

    private void Ex8CoursingRiverHandprintForceOfNature(uint id, float delay)
    {
        SbExCondition(id, delay, "CoursingRiverForceOfNature", () => encounter.Ex8CoursingCasts != 0, "Knockback",
            enter: EnterSbEx("CoursingRiverForceOfNature"), exit: ExitSbEx("CoursingRiverForceOfNature"), hints: ScriptTimelineHint.Knockback);
        SbExCondition(id + 0x10u, 14.3f, "Handprint", () => encounter.SbExCount("Handprint") != 0, "Half-room cleave 1",
            enter: EnterSbEx("Handprint"));
        SbExCondition(id + 0x20u, 4.6f, "FifthElement", () => encounter.Ex8FifthElementCasts != 0, "Raidwide",
            enter: EnterSbEx("FifthElement"), exit: ExitSbEx("FifthElement"), hints: ScriptTimelineHint.Raidwide);
        SbExCondition(id + 0x30u, 3.6f, "Handprint", () => encounter.SbExCount("Handprint") == 2, "Half-room cleave 2");
        SbExCondition(id + 0x40u, 8.1f, "Handprint", () => encounter.SbExCount("Handprint") == 3, "Half-room cleave 3",
            exit: ExitSbEx("Handprint"));
        SbExCondition(id + 0x50u, 8.6f, "ForceOfNatureAOE", () => encounter.SbExCount("ForceOfNatureAOE") != 0, "Circle AOE + Knockback 1",
            enter: EnterSbEx("ForceOfNatureAOE", "CoursingRiverForceOfNature"), exit: ExitSbEx("ForceOfNatureAOE"), hints: ScriptTimelineHint.Knockback);
        SbExCondition(id + 0x60u, 1.9f, "CoursingRiverForceOfNature", () => encounter.Ex8CoursingCasts == 2, "Knockback 2",
            exit: ExitSbEx("CoursingRiverForceOfNature"), hints: ScriptTimelineHint.Knockback);
    }

    private void Ex8ForbiddenArts(uint id, float delay)
    {
        SbExCondition(id, delay, "ForbiddenArts", () => encounter.Ex8ForbiddenArtsActive, "Line stacks appear",
            enter: EnterSbEx("ForbiddenArts"));
        SbExCondition(id + 0x10u, 5.3f, "ForbiddenArts", () => encounter.Ex8ForbiddenArtsCasts != 0, "Line stack 1");
        SbExCondition(id + 0x20u, 2.1f, "ForbiddenArts", () => encounter.Ex8ForbiddenArtsCasts == 2, "Line stack 2",
            exit: ExitSbEx("ForbiddenArts"));
    }

    private void Ex8OnmyoSerpentEye(uint id, float delay)
    {
        SbExCondition(id, delay, "OnmyoSerpentEyeSigil", () => encounter.Ex8OnmyoCasts != 0, "In or out AOE 1",
            enter: EnterSbEx("OnmyoSerpentEyeSigil"));
        SbExCondition(id + 0x10u, 3.2f, "OnmyoSerpentEyeSigil", () => encounter.Ex8OnmyoCasts == 2, "In or out AOE 2",
            exit: ExitSbEx("OnmyoSerpentEyeSigil"));
    }

    private void Ex8FortuneCalamity(uint id, float delay)
    {
        SbExCondition(id, delay, "FortuneCalamityBladeSigil", () => encounter.Ex8FortuneCasts != 0, "Criss-cross AOEs 1",
            enter: EnterSbEx("FortuneCalamityBladeSigil"));
        SbExCondition(id + 0x10u, 1.5f, "FortuneCalamityBladeSigil", () => encounter.Ex8FortuneCasts == 18, "Criss-cross AOEs 2",
            exit: ExitSbEx("FortuneCalamityBladeSigil"));
    }

    private void Ex8SerpentAscending2(uint id, float delay)
    {
        SbExCondition(id, delay, "SerpentDescendingSpread", () => encounter.Ex8SpreadsActive, "Spreads appear",
            enter: EnterSbEx("SerpentAscending", "SerpentDescendingSpread"));
        SbExCondition(id + 0x10u, 0.3f, "SerpentAscending", () => encounter.Ex8SerpentTowerCount != 0, "Towers appear");
        SbExCondition(id + 0x20u, 0.7f, "SerpentsDescendingAOE", () => encounter.Casts.Any(c => c.Rule.Component == "SerpentsDescendingAOE"),
            "Baited circle AOEs appear", enter: EnterSbEx("SerpentsDescendingAOE"));
        SbExCondition(id + 0x30u, 3f, "SerpentsDescendingAOE", () => !encounter.Casts.Any(c => c.Rule.Component == "SerpentsDescendingAOE"),
            "Circle AOEs resolve", exit: ExitSbEx("SerpentsDescendingAOE"));
        SbExCondition(id + 0x40u, 2f, "SerpentDescendingSpread", () => !encounter.Ex8SpreadsActive, "Spreads resolve",
            exit: ExitSbEx("SerpentDescendingSpread"));
        SbExCondition(id + 0x50u, 2.2f, "SerpentAscending", () => encounter.Ex8SerpentCasts == 4, "Towers resolve",
            exit: ExitSbEx("SerpentAscending"));
    }

    private void Ex8PseudoAddPhase(uint id, float delay)
    {
        SbExCondition(id, delay, "HundredTonzeSwing", () => encounter.Ex8HundredTonzeCasts == 2, "Circle AOEs",
            enter: EnterSbEx("HundredTonzeSwing", "OnmyoSerpentEyeSigil"), exit: ExitSbEx("HundredTonzeSwing"));
        SbExCondition(id + 0x10u, 0.5f, "OnmyoSerpentEyeSigil", () => encounter.Ex8OnmyoCasts != 0, "In or out AOE 1");
        SbExCondition(id + 0x20u, 2.5f, "Kanabo", () => encounter.Ex8KanaboActive, "Tank tethers appear", enter: EnterSbEx("Kanabo"));
        SbExCondition(id + 0x30u, 0.6f, "OnmyoSerpentEyeSigil", () => encounter.Ex8OnmyoCasts == 2, "In or out AOE 2",
            exit: ExitSbEx("OnmyoSerpentEyeSigil"));
        SbExCondition(id + 0x40u, 5.6f, "Kanabo", () => encounter.Ex8KanaboCasts == 2, "Tankbusters",
            exit: ExitSbEx("Kanabo"), hints: ScriptTimelineHint.Tankbuster);
        SbExCondition(id + 0x50u, 4f, "BlueBolt", () => encounter.Ex8BlueBoltActive, "Line stack + baits appear",
            enter: EnterSbEx("BlueBolt", "RedRushKnockback", "BlueBoltStretch", "RedRush"));
        SbExCondition(id + 0x60u, 6.1f, "BlueBolt", () => !encounter.Ex8BlueBoltActive, "Line stack + baits resolve",
            exit: ExitSbEx("BlueBolt", "BlueBoltStretch", "RedRushKnockback", "RedRush"));
        SbExCondition(id + 0x70u, 0.9f, "SerpentDescendingSpread", () => encounter.Ex8SpreadsActive, "Spreads appear",
            enter: EnterSbEx("SerpentDescendingSpread"));
        SbExCondition(id + 0x80u, 1.1f, "SerpentsDescendingAOE", () => encounter.Casts.Any(c => c.Rule.Component == "SerpentsDescendingAOE"),
            "Baited circle AOEs appear", enter: EnterSbEx("SerpentsDescendingAOE"), exit: EnterSbEx("FortuneCalamityBladeSigil"));
        SbExCondition(id + 0x90u, 3f, "SerpentsDescendingAOE", () => !encounter.Casts.Any(c => c.Rule.Component == "SerpentsDescendingAOE"),
            "Circle AOEs resolve", exit: ExitSbEx("SerpentsDescendingAOE"));
        SbExCondition(id + 0xA0u, 2f, "SerpentDescendingSpread", () => !encounter.Ex8SpreadsActive, "Spreads resolve",
            exit: ExitSbEx("SerpentDescendingSpread"));
        SbExCondition(id + 0xB0u, 3.4f, "FortuneCalamityBladeSigil", () => encounter.Ex8FortuneCasts != 0, "Criss-cross AOEs 1",
            exit: EnterSbEx("Handprint"));
        SbExCondition(id + 0xC0u, 1.5f, "FortuneCalamityBladeSigil", () => encounter.Ex8FortuneCasts == 18, "Criss-cross AOEs 2",
            exit: ExitSbEx("FortuneCalamityBladeSigil"));
        SbExCondition(id + 0xD0u, 2.9f, "Handprint", () => encounter.SbExCount("Handprint") != 0, "Half-room cleave 1");
        SbExCondition(id + 0xE0u, 5.3f, "FifthElement", () => encounter.Ex8FifthElementCasts != 0, "Raidwide",
            enter: EnterSbEx("FifthElement"), exit: ExitSbEx("FifthElement"), hints: ScriptTimelineHint.Raidwide);
        SbExCondition(id + 0xF0u, 2.9f, "Handprint", () => encounter.SbExCount("Handprint") == 2, "Half-room cleave 2");
        SbExCondition(id + 0x100u, 8.1f, "Handprint", () => encounter.SbExCount("Handprint") == 3, "Half-room cleave 3",
            exit: ExitSbEx("Handprint"));
    }

    private void Ex8CoursingForce(uint id, float delay)
    {
        SbExCondition(id, delay, "ForceOfNatureAOE", () => encounter.SbExCount("ForceOfNatureAOE") != 0, "Circle AOE + Knockback 1",
            enter: EnterSbEx("ForceOfNatureAOE", "CoursingRiverForceOfNature"), exit: ExitSbEx("ForceOfNatureAOE"), hints: ScriptTimelineHint.Knockback);
        SbExCondition(id + 0x10u, 2.5f, "CoursingRiverForceOfNature", () => encounter.Ex8CoursingCasts == 2, "Knockback 2",
            exit: ExitSbEx("CoursingRiverForceOfNature"), hints: ScriptTimelineHint.Knockback);
    }

    private void Ex8OnmyoHandprint(uint id, float delay)
    {
        SbExCondition(id, delay, "OnmyoSerpentEyeSigil", () => encounter.Ex8OnmyoCasts != 0, "In or out AOE 1",
            enter: EnterSbEx("Handprint", "OnmyoSerpentEyeSigil"));
        SbExCondition(id + 0x10u, 3.2f, "OnmyoSerpentEyeSigil", () => encounter.Ex8OnmyoCasts == 2, "In or out AOE 2",
            exit: ExitSbEx("OnmyoSerpentEyeSigil"));
        SbExCondition(id + 0x20u, 2.7f, "Handprint", () => encounter.SbExCount("Handprint") != 0, "Half-room cleave 1");
        SbExCondition(id + 0x30u, 8.1f, "Handprint", () => encounter.SbExCount("Handprint") == 2, "Half-room cleave 2");
        SbExCondition(id + 0x40u, 8.1f, "Handprint", () => encounter.SbExCount("Handprint") == 3, "Half-room cleave 3",
            exit: ExitSbEx("Handprint"));
    }

    private void Ex8SerpentAscending3(uint id, float delay)
    {
        SbExCondition(id, delay, "SerpentDescendingSpread", () => encounter.Ex8SpreadsActive, "Spreads appear",
            enter: EnterSbEx("SerpentAscending", "SerpentDescendingSpread"));
        SbExCondition(id + 0x10u, 0.3f, "SerpentAscending", () => encounter.Ex8SerpentTowerCount != 0, "Towers appear");
        SbExCondition(id + 0x20u, 0.7f, "SerpentsDescendingAOE", () => encounter.Casts.Any(c => c.Rule.Component == "SerpentsDescendingAOE"),
            "Baited circle AOEs appear", enter: EnterSbEx("SerpentsDescendingAOE"));
        SbExCondition(id + 0x30u, 3f, "SerpentsDescendingAOE", () => !encounter.Casts.Any(c => c.Rule.Component == "SerpentsDescendingAOE"),
            "Circle AOEs resolve", exit: CombineSbEx(EnterSbEx("FortuneCalamityBladeSigil"), ExitSbEx("SerpentsDescendingAOE")));
        SbExCondition(id + 0x40u, 2f, "SerpentDescendingSpread", () => !encounter.Ex8SpreadsActive, "Spreads resolve",
            exit: ExitSbEx("SerpentDescendingSpread"));
        SbExCondition(id + 0x50u, 2.2f, "SerpentAscending", () => encounter.Ex8SerpentCasts == 4, "Towers resolve",
            exit: ExitSbEx("SerpentAscending"));
        SbExCondition(id + 0x60u, 2.4f, "FortuneCalamityBladeSigil", () => encounter.Ex8FortuneCasts != 0, "Criss-cross AOEs 1");
        SbExCondition(id + 0x70u, 1.5f, "FortuneCalamityBladeSigil", () => encounter.Ex8FortuneCasts == 18, "Criss-cross AOEs 2",
            exit: ExitSbEx("FortuneCalamityBladeSigil"));
    }
}
