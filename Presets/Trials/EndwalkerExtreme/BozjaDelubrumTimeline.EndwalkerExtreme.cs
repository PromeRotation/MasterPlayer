using MasterPlayer.Replay;
using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterEwEx(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.ActivateEwExRule(name);
    };

    private Action ExitEwEx(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.DeactivateEwExRule(name);
    };

    private Action CombineEwEx(Action? a, Action? b)
        => a == null ? (b ?? (() => { })) : b == null ? a : () => { a(); b(); };

    private Action CombineEwEx(params Action?[] actions)
    {
        Action? combined = null;
        foreach (var action in actions)
            combined = CombineEwEx(combined, action);
        return combined ?? (() => { });
    }

    private void EwExCondition(uint id, float expected, string component, Func<bool> ready,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, float maxOverdue = 1f, float checkDelay = 0f)
        => Add(id, expected, name, () => Elapsed >= checkDelay && (!encounter.EwExHas(component) || ready()), true,
            enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);

    private void EwExRawCondition(uint id, float expected, string name, Func<bool> ready,
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, float maxOverdue = 1f)
        => Add(id, expected, name, ready, true, enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);

    private void EwExCast(uint id, uint aid, float delay, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        Start(id, delay, [aid]);
        Add(id + 1u, duration, name, () => encounter.Primary?.Actor.Cast == null,
            enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void EwExCastMulti(uint id, uint[] actions, float delay, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        Start(id, delay, actions);
        Add(id + 1u, duration, name, () => encounter.Primary?.Actor.Cast == null,
            enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void EwExCastStart(uint id, uint aid, float delay, Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, delay, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [aid], enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastStart);

    private void EwExCastStartMulti(uint id, uint[] actions, float delay, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, delay, name, () => encounter.Primary?.Actor.Cast != null,
            actions: actions, enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastStart);

    private void EwExCastEnd(uint id, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, duration, name, () => encounter.Primary?.Actor.Cast == null,
            enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);

    private void EwExTargetable(uint id, bool targetable, float delay, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, float maxOverdue = 1f)
        => Add(id, delay, name, () => encounter.Primary?.Actor.Targetable == targetable, overdue: maxOverdue != 1f,
            enter: enter, exit: exit,
            hints: hints == default ? (targetable ? ScriptTimelineHint.DowntimeEnd : ScriptTimelineHint.DowntimeStart) : hints,
            maxOverdue: maxOverdue);

    // ========================== Ex1Zodiark ==========================
    private void BuildEx1Zodiark()
    {
        uint id = 0;
        EwExCast(id, 27744u, 6.1f, 4f, "Kokytos");
        Ex1Paradeigma1(id + 0x010000u, 7.2f);
        Ex1Ania(id + 0x020000u, 2.7f);
        Ex1Exoterikos1(id + 0x030000u, 4.1f);
        Ex1Paradeigma2(id + 0x040000u, 9.2f);
        Ex1Phobos(id + 0x050000u, 7.2f);
        Ex1Paradeigma3(id + 0x060000u, 7.2f);
        Ex1Ania(id + 0x070000u, 3f);
        Ex1Paradeigma4(id + 0x080000u, 3.2f);

        Ex1Intermission(id + 0x100000u, 9.5f);
        Ex1AstralEclipse(id + 0x110000u, 6.1f, true);

        Ex1Paradeigma5(id + 0x200000u, 10.1f);
        Ex1Ania(id + 0x210000u, 9f);
        Ex1Exoterikos4(id + 0x220000u, 6.2f);
        Ex1Paradeigma6(id + 0x230000u, 10.2f);
        Ex1TrimorphosExoterikos(id + 0x240000u, 0.6f, true);
        Ex1AstralEclipse(id + 0x250000u, 8.5f, false);

        Ex1Ania(id + 0x300000u, 7.2f);
        Ex1Paradeigma7(id + 0x310000u, 6.2f);
        Ex1Exoterikos6(id + 0x320000u, 2.5f);
        Ex1Paradeigma8(id + 0x330000u, 5.1f);
        Ex1Phobos(id + 0x340000u, 4.9f);
        Ex1TrimorphosExoterikos(id + 0x350000u, 10.2f, false);
        Ex1Styx(id + 0x360000u, 3.2f, 9);
        Ex1Paradeigma9(id + 0x370000u, 0.4f);
        EwExCast(id + 0x380000u, 26613u, 3.5f, 8f, "Enrage");
        Add(0xFF0000u, 100f, "???", () => false);
    }

    private void Ex1Ania(uint id, float delay)
    {
        EwExCast(id, 26607u, delay, 4f, enter: EnterEwEx("Ania"));
        EwExCondition(id + 2u, 1f, "Ania", () => encounter.Ex1AniaDone, "Tankbuster",
            exit: ExitEwEx("Ania"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void Ex1Phobos(uint id, float delay)
        => EwExCast(id, 26608u, delay, 4f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void Ex1Algedon(uint id, float delay, bool setPosFlags, Action? extraExit = null)
    {
        EwExCastStartMulti(id, [26604u, 26605u], delay,
            hints: setPosFlags ? ScriptTimelineHint.PositioningStart : default);
        EwExCastEnd(id + 1u, 7f, enter: EnterEwEx("Algedon"));
        EwExCondition(id + 2u, 1f, "Algedon", () => encounter.Ex1AlgedonDone, "Diagonal",
            exit: CombineEwEx(ExitEwEx("Algedon"), extraExit),
            hints: setPosFlags ? ScriptTimelineHint.PositioningEnd : default);
    }

    private void Ex1Adikia(uint id, float delay, Action? extraExit = null)
    {
        EwExCast(id, 26609u, delay, 6f, enter: EnterEwEx("Adikia"));
        EwExCondition(id + 0x10u, 1.7f, "Adikia", () => encounter.Ex1AdikiaDone, "SideSmash",
            exit: CombineEwEx(ExitEwEx("Adikia"), extraExit));
    }

    private void Ex1Styx(uint id, float delay, int numHits, Action? resolveEnter = null, Action? resolveExit = null)
    {
        EwExCastStart(id, 26611u, delay, enter: EnterEwEx("Styx"));
        EwExCastEnd(id + 1u, 5f, "Stack");
        EwExCondition(id + 0x10u, 1.1f * numHits - 0.1f, "Styx", () => encounter.Ex1StyxCasts >= numHits, "Stack resolve",
            enter: resolveEnter, exit: CombineEwEx(ExitEwEx("Styx"), resolveExit), maxOverdue: 2f);
    }

    private void Ex1TripleEsotericRay(uint id, float delay, bool startExo, bool setPosFlags, Action? extraExit = null)
    {
        EwExCast(id, 26564u, delay, 7f, "TripleRay",
            enter: startExo ? EnterEwEx("Exoterikos") : null,
            hints: setPosFlags ? ScriptTimelineHint.PositioningStart : default);
        EwExCondition(id + 0x10u, 3.1f, "Exoterikos", () => encounter.Ex1ExoDone, "TripleRay resolve",
            exit: CombineEwEx(ExitEwEx("Exoterikos"), extraExit),
            hints: setPosFlags ? ScriptTimelineHint.PositioningEnd : default);
    }

    private void Ex1ParadeigmaStart(uint id, float delay, string name)
        => EwExCast(id, 26559u, delay, 3f, name, enter: EnterEwEx("Paradeigma"));

    private void Ex1AstralFlow(uint id, float delay, Action? resolveExit = null)
    {
        EwExCastStartMulti(id, [26210u, 26211u], delay);
        EwExCastEnd(id + 1u, 10f, "Rotate", hints: ScriptTimelineHint.PositioningStart);
        EwExRawCondition(id + 0x10u, 6.2f, "Rotate resolve", () => encounter.Ex1AllTenebrousCleared(),
            exit: CombineEwEx(ExitEwEx("Paradeigma"), resolveExit),
            hints: ScriptTimelineHint.PositioningEnd, maxOverdue: 5f);
    }

    private void Ex1ExoterikosStart(uint id, float delay, string name)
        => EwExCast(id, 26561u, delay, 5f, name, enter: EnterEwEx("Exoterikos"));

    private void Ex1Paradeigma1(uint id, float delay)
    {
        Ex1ParadeigmaStart(id, delay, "Para1 (4 birds)");
        Ex1Styx(id + 0x1000u, 11.2f, 6, resolveEnter: ExitEwEx("Paradeigma"));
    }

    private void Ex1Exoterikos1(uint id, float delay)
    {
        Ex1ExoterikosStart(id, delay, "Exo1 (side tri)");
        EwExCast(id + 0x1000u, 26560u, 2.1f, 7f, "Exo2 (front)", exit: ExitEwEx("Exoterikos"));
    }

    private void Ex1Paradeigma2(uint id, float delay)
    {
        Ex1ParadeigmaStart(id, delay, "Para2 (birds/behemoths)");
        Ex1Algedon(id + 0x1000u, 5.2f, true, ExitEwEx("Paradeigma"));
    }

    private void Ex1Paradeigma3(uint id, float delay)
    {
        Ex1ParadeigmaStart(id, delay, "Para3 (snakes)");
        Ex1ExoterikosStart(id + 0x1000u, 2.1f, "Exo3 (side)");
        Ex1AstralFlow(id + 0x2000u, 2.2f, ExitEwEx("Exoterikos"));
    }

    private void Ex1Paradeigma4(uint id, float delay)
    {
        Ex1ParadeigmaStart(id, delay, "Para4 (snakes side)");
        Ex1Adikia(id + 0x1000u, 4.1f, ExitEwEx("Paradeigma"));
    }

    private void Ex1Paradeigma5(uint id, float delay)
    {
        Ex1ParadeigmaStart(id, delay, "Para5 (birds/behemoths)");
        Ex1AstralFlow(id + 0x1000u, 5.2f);
    }

    private void Ex1Exoterikos4(uint id, float delay)
    {
        Ex1ExoterikosStart(id, delay, "Exo4 (side sq)");
        Ex1Algedon(id + 0x1000u, 2.1f, true, ExitEwEx("Exoterikos"));
    }

    private void Ex1Paradeigma6(uint id, float delay)
    {
        Ex1ParadeigmaStart(id, delay, "Para6 (4 birds + snakes)");
        Ex1AstralFlow(id + 0x1000u, 5.2f);
        Ex1Styx(id + 0x2000u, 0f, 7);
    }

    private void Ex1TrimorphosExoterikos(uint id, float delay, bool first)
    {
        EwExCast(id, 26562u, delay, 13f, "TriExo", enter: EnterEwEx("Exoterikos"));
        if (first) Ex1Adikia(id + 0x1000u, 6.2f, ExitEwEx("Exoterikos"));
        else Ex1Algedon(id + 0x1000u, 5.2f, true, ExitEwEx("Exoterikos"));
    }

    private void Ex1Paradeigma7(uint id, float delay)
    {
        Ex1ParadeigmaStart(id, delay, "Para7 (snakes)");
        Ex1ExoterikosStart(id + 0x1000u, 2.1f, "Exo5 (side)");
        Ex1AstralFlow(id + 0x2000u, 2.2f, ExitEwEx("Exoterikos"));
        EwExCast(id + 0x3000u, 26603u, 0f, 2.9f, "Puddles", enter: EnterEwEx("Phlegethon"));
        Ex1Styx(id + 0x4000u, 2.2f, 8, resolveExit: ExitEwEx("Phlegethon"));
    }

    private void Ex1Exoterikos6(uint id, float delay)
    {
        Ex1ExoterikosStart(id, delay, "Exo6 (side)");
        Ex1TripleEsotericRay(id + 0x1000u, 2.1f, false, true);
    }

    private void Ex1Paradeigma8(uint id, float delay)
    {
        Ex1ParadeigmaStart(id, delay, "Para8 (birds/behemoths)");
        Ex1ExoterikosStart(id + 0x1000u, 2.1f, "Exo7 (back sq)");
        Ex1AstralFlow(id + 0x2000u, 2.1f, ExitEwEx("Exoterikos"));
    }

    private void Ex1Paradeigma9(uint id, float delay)
    {
        Ex1ParadeigmaStart(id, delay, "Para9 (4 birds + snakes)");
        Ex1ExoterikosStart(id + 0x1000u, 2.1f, "Exo8 (side/back?)");
        Ex1AstralFlow(id + 0x2000u, 2.1f, ExitEwEx("Exoterikos"));
        Ex1Styx(id + 0x3000u, 0f, 9);
    }

    private void Ex1Intermission(uint id, float delay)
    {
        EwExTargetable(id, false, delay, "Intermission start", hints: default);
        EwExCastStartMulti(id + 0x1000u, [26600u, 26601u], 40f, "Add enrage",
            enter: EnterEwEx("Exoterikos"), exit: ExitEwEx("Exoterikos"), hints: ScriptTimelineHint.DowntimeStart);
        EwExCastEnd(id + 0x2000u, 1.1f);
        EwExCondition(id + 0x3000u, 11.5f, "Apomnemoneumata", () => encounter.Ex1ApomCast, "Raidwide",
            enter: EnterEwEx("Apomnemoneumata"), exit: ExitEwEx("Apomnemoneumata"), hints: ScriptTimelineHint.Raidwide);
        EwExTargetable(id + 0x4000u, true, 10.6f, "Intermission end");
    }

    private void Ex1AstralEclipse(uint id, float delay, bool first)
    {
        EwExCast(id, 26563u, delay, 5f, "Eclipse", hints: ScriptTimelineHint.DowntimeStart);
        EwExTargetable(id + 0x1000u, true, 12.1f, "Boss reappear",
            enter: EnterEwEx("AstralEclipse"), hints: ScriptTimelineHint.DowntimeEnd | ScriptTimelineHint.PositioningStart, maxOverdue: 1f);
        var exit = CombineEwEx(ExitEwEx("AstralEclipse"));
        if (first) Ex1TripleEsotericRay(id + 0x2000u, 8.2f, true, false, exit);
        else Ex1Algedon(id + 0x2000u, 10.6f, false, exit);
        var last = steps[^1];
        steps[^1] = (last.Id, last.Expected, last.Name, last.Ready, last.Overdue, last.Actions,
            last.Enter, last.Exit, last.Hints | ScriptTimelineHint.PositioningEnd, last.MaxOverdue);
    }

    // ========================== Ex2Hydaelyn ==========================
    private void BuildEx2Hydaelyn()
    {
        EnterEwEx("WeaponTracker")();
        if (encounter.EndwalkerExtremePhase == 0)
        {
            uint id = 0;
            Ex2HerosRadiance(id, 10.2f);
            Ex2ShiningSaber(id + 0x10000u, 5.2f);
            Ex2CrystallizeSwitchWeapon(id + 0x20000u, 5.5f, false);
            Ex2ForkByWeapon(id + 0x30000u, 8u, Ex2ForkFirstStaff, Ex2ForkFirstChakram);
        }
        else
        {
            uint id = 0;
            Ex2Intermission(id + 0x100000u, 2.2f);
            Ex2Halo(id + 0x200000u, 10.2f);
            Ex2Lightwave1(id + 0x210000u, 4.1f);
            Ex2Lightwave2(id + 0x220000u, 2.1f);
            Ex2Halo(id + 0x230000u, 3.8f);
            Ex2HerosSundering(id + 0x240000u, 6.1f);
            Ex2ShiningSaber(id + 0x250000u, 5.3f);
            Ex2SwitchWeapon(id + 0x260000u, 3.4f, false);
            Ex2ForkByWeapon(id + 0x270000u, 4u, Ex2ForkSecondStaff, Ex2ForkSecondChakram);
        }
    }

    private void Ex2ForkByWeapon(uint id, uint secondOffset, Action<uint> forkStaff, Action<uint> forkChakram)
    {
        Add(id, 0f, "", () => encounter.Ex2WeaponIsStaff || encounter.Ex2WeaponIsChakram, false,
            exit: () =>
            {
                steps.RemoveRange(index + 1, steps.Count - (index + 1));
                if (encounter.Ex2WeaponIsStaff)
                    forkStaff(((id >> 24) + 1u) << 24);
                else
                    forkChakram(((id >> 24) + secondOffset) << 24);
                Add(0xFF0000u, 100f, "???", () => false);
            });
        Add(0xFF0000u, 100f, "???", () => false);
    }

    private void Ex2ForkFirstStaff(uint id)
    {
        Ex2MagosRadiance(id, 2.7f);
        Ex2Aureole(id + 0x10000u, 5.2f);
        Ex2CrystallizeSwitchWeapon(id + 0x20000u, 4.6f, false);
        Ex2MousaScorn(id + 0x30000u, 3.2f);
        Ex2Aureole(id + 0x40000u, 5.2f);
        Ex2CrystallizeSwitchWeapon(id + 0x50000u, 4.6f, true);
    }

    private void Ex2ForkFirstChakram(uint id)
    {
        Ex2MousaScorn(id, 3.2f);
        Ex2Aureole(id + 0x10000u, 5.2f);
        Ex2CrystallizeSwitchWeapon(id + 0x20000u, 4.6f, false);
        Ex2MagosRadiance(id + 0x30000u, 2.7f);
        Ex2Aureole(id + 0x40000u, 5.2f);
        Ex2CrystallizeSwitchWeapon(id + 0x50000u, 4.6f, true);
    }

    private void Ex2ForkSecondStaff(uint id)
    {
        Ex2MagosRadiance(id, 5.2f);
        Ex2CrystallizeParhelicCircleAureole(id + 0x10000u, 5.2f);
        Ex2SwitchWeapon(id + 0x20000u, 2.5f, false);
        Ex2MousaScorn(id + 0x30000u, 5.2f);
        Ex2ParhelionCrystallizeAureole(id + 0x40000u, 6.8f);
        Ex2SwitchWeapon(id + 0x50000u, 2.5f, true);
        Ex2ForkSecondMerge(id, 8f);
    }

    private void Ex2ForkSecondChakram(uint id)
    {
        Ex2MousaScorn(id, 5.2f);
        Ex2ParhelionCrystallizeAureole(id + 0x10000u, 6.8f);
        Ex2SwitchWeapon(id + 0x20000u, 2.5f, false);
        Ex2MagosRadiance(id + 0x30000u, 5.2f);
        Ex2CrystallizeParhelicCircleAureole(id + 0x40000u, 5.2f);
        Ex2SwitchWeapon(id + 0x50000u, 2.5f, true);
        Ex2ForkSecondMerge(id, 8f);
    }

    private void Ex2ForkSecondMerge(uint id, float delay)
    {
        Ex2RadiantHalo(id + 0x100000u, delay);
        Ex2Lightwave3(id + 0x110000u, 5.2f);
        Ex2CrystallizeShiningSaber(id + 0x120000u, 9.1f);
        Ex2SwitchWeapon(id + 0x130000u, 1.3f, false, true);
        Ex2Lightwave3(id + 0x140000u, 7.3f);
        Ex2CrystallizeAureole(id + 0x150000u, 9.1f, true);
        Ex2SwitchWeapon(id + 0x160000u, 1.3f, false, true);
        Ex2CrystallizeAureole(id + 0x170000u, 7.3f, false);
        Ex2SwitchWeapon(id + 0x180000u, 1.3f, true, true);
        EwExCast(id + 0x190000u, 24571u, 9.5f, 10f, "Enrage");
    }

    private void Ex2Intermission(uint id, float delay)
    {
        EwExTargetable(id, false, delay, "Intermission start");
        EwExCondition(id + 0x10000u, 12.5f, "PureCrystal", () => encounter.Ex2PureCrystalCasts > 0, "Raidwide + adds appear",
            enter: EnterEwEx("PureCrystal"), exit: ExitEwEx("PureCrystal"), hints: ScriptTimelineHint.DowntimeEnd);
        EwExRawCondition(id + 0x20000u, 60f, "Adds down", () => encounter.Ex2EchoesDown(),
            enter: EnterEwEx("IntermissionAdds"), exit: ExitEwEx("IntermissionAdds"),
            hints: ScriptTimelineHint.DowntimeStart, maxOverdue: 10000f);
        EwExCondition(id + 0x30000u, 16.9f, "Exodus", () => encounter.Ex2ExodusCasts > 0, "Raidwide",
            enter: EnterEwEx("Exodus"), exit: ExitEwEx("Exodus"));
        EwExTargetable(id + 0x40000u, true, 5.2f, "Intermission end");
    }

    private void Ex2Lightwave1(uint id, float delay)
    {
        EwExCast(id, 26259u, delay, 4f, "Lightwave1");
        EwExCondition(id + 0x1000u, 12.1f, "Lightwave1", () => encounter.Ex2Lightwave1Casts > 0, "Crystal1",
            enter: EnterEwEx("Lightwave1"), hints: ScriptTimelineHint.PositioningStart);
        EwExCondition(id + 0x2000u, 2.1f, "Lightwave1", () => encounter.Ex2Lightwave1Casts > 1, "Crystal2");
        EwExCastStart(id + 0x3000u, 26217u, 1.3f, enter: EnterEwEx("InfralateralArc"));
        EwExCastEnd(id + 0x3001u, 4.9f, "InfralateralArc");
        EwExCondition(id + 0x4000u, 1.3f, "Lightwave1", () => encounter.Ex2Lightwave1Casts > 2, "Crystal3",
            exit: ExitEwEx("Lightwave1"));
        EwExCondition(id + 0x6000u, 2.2f, "InfralateralArc", () => encounter.Ex2ArcCasts > 2, "Resolve",
            exit: ExitEwEx("InfralateralArc"), hints: ScriptTimelineHint.PositioningEnd, maxOverdue: 1.5f);
    }

    private void Ex2Lightwave2(uint id, float delay)
    {
        EwExCast(id, 26259u, delay, 4f, "Lightwave2");
        EwExCast(id + 0x1000u, 26024u, 4.7f, 5f, "Glory1",
            enter: EnterEwEx("Lightwave2"), hints: ScriptTimelineHint.PositioningStart);
        EwExCondition(id + 0x2000u, 4.6f, "Lightwave2", () => encounter.Ex2Lightwave2Casts > 0, "Crystal1");
        EwExCondition(id + 0x3000u, 3.0f, "Lightwave2", () => encounter.Ex2Lightwave2Casts > 1);
        EwExCondition(id + 0x4000u, 2.9f, "Lightwave2", () => encounter.Ex2Lightwave2Casts > 2);
        EwExCondition(id + 0x5000u, 3.0f, "Lightwave2", () => encounter.Ex2Lightwave2Casts > 3);
        EwExCast(id + 0x6000u, 26024u, 0.5f, 5f, "Glory2");
        EwExCondition(id + 0x7000u, 1.3f, "Lightwave2", () => encounter.Ex2Lightwave2Casts > 4, "Resolve",
            exit: ExitEwEx("Lightwave2"), hints: ScriptTimelineHint.PositioningEnd);
    }

    private void Ex2Lightwave3(uint id, float delay)
    {
        EwExCastMulti(id, [26259u, 26260u, 26261u], delay, 4f, "Lightwave");
        EwExCastStartMulti(id + 0x1000u, [26037u, 26038u, 26039u], 15.2f,
            enter: EnterEwEx("Lightwave3", "Echoes"));
        EwExCastEnd(id + 0x1001u, 5f, "Stack");
        EwExCondition(id + 0x2000u, 4.5f, "Echoes", () => encounter.Ex2EchoesCasts > 4, "Echoes resolve",
            exit: ExitEwEx("Echoes", "Lightwave3"));
        EwExCondition(id + 0x3000u, 3.5f, "Spectrum", () => encounter.Ex2SpectrumCasts > 0, "Stack/spread",
            enter: EnterEwEx("Spectrum", "Lightwave3"), exit: ExitEwEx("Spectrum"));
    }

    private void Ex2HerosRadiance(uint id, float delay)
        => EwExCast(id, 26049u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void Ex2MagosRadiance(uint id, float delay)
        => EwExCast(id, 26050u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void Ex2MousaScorn(uint id, float delay)
        => EwExCast(id, 26048u, delay, 5f, "Shared Tankbuster",
            enter: EnterEwEx("MousaScorn"), exit: ExitEwEx("MousaScorn"), hints: ScriptTimelineHint.Tankbuster);

    private void Ex2Halo(uint id, float delay)
        => EwExCast(id, 26021u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void Ex2RadiantHalo(uint id, float delay)
        => EwExCast(id, 26036u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void Ex2HerosSundering(uint id, float delay)
        => EwExCast(id, 26047u, delay, 5f, "AOE Tankbuster",
            enter: EnterEwEx("HerosSundering"), exit: ExitEwEx("HerosSundering"), hints: ScriptTimelineHint.Tankbuster);

    private void Ex2ShiningSaber(uint id, float delay)
        => EwExCast(id, 26824u, delay, 4.9f, "Stack",
            enter: EnterEwEx("ShiningSaber"), exit: ExitEwEx("ShiningSaber"), hints: ScriptTimelineHint.Raidwide);

    private void Ex2Aureole(uint id, float delay, Action? extraExit = null)
    {
        EwExCastMulti(id, [27793u, 28433u, 26053u, 28435u], delay, 5f, enter: EnterEwEx("Aureole"));
        EwExCondition(id + 2u, 0.5f, "Aureole", () => encounter.Ex2AureoleCasts != 0, "Aureole",
            exit: CombineEwEx(ExitEwEx("Aureole"), extraExit));
    }

    private void Ex2ParhelicCircle(uint id, float delay)
    {
        EwExCast(id, 26028u, delay, 6f, "Orbs", enter: EnterEwEx("ParhelicCircle"));
        EwExCondition(id + 0x10u, 1.9f, "ParhelicCircle", () => encounter.Ex2ParhelicCasts > 0, "Orbs resolve",
            exit: ExitEwEx("ParhelicCircle"));
    }

    private void Ex2SwitchWeapon(uint id, float delay, bool toSword, bool shorter = false)
    {
        EwExCondition(id, delay, "WeaponTracker", () => encounter.Ex2WeaponImminent, "Select weapon");
        EwExCondition(id + 0x10u, toSword && !shorter ? 6.9f : !toSword && !shorter ? 6f : toSword && shorter ? 5.8f : 5f,
            "WeaponTracker", () => !encounter.Ex2WeaponImminent, "Weapon AOE");
    }

    private void Ex2CrystallizeCast(uint id, float delay, string name = "Crystallize", Action? extraEnter = null)
        => EwExCastMulti(id, [26010u, 26011u, 26012u, 26013u, 26014u, 28373u], delay, 4f, name,
            enter: CombineEwEx(EnterEwEx("Crystallize"), extraEnter),
            hints: ScriptTimelineHint.PositioningStart);

    private void Ex2CrystallizeResolve(uint id, float delay, string name = "Element resolve")
        => EwExCondition(id, delay, "Crystallize", () => encounter.Ex2CrystallizeNone, name,
            exit: ExitEwEx("Crystallize"), hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.PositioningEnd);

    private void Ex2CrystallizeSwitchWeapon(uint id, float delay, bool toSword)
    {
        Ex2CrystallizeCast(id, delay);
        Ex2SwitchWeapon(id + 0x200u, 3.1f, toSword);
        Ex2CrystallizeResolve(id + 0x300u, toSword ? 3.2f : 4f);
    }

    private void Ex2CrystallizeParhelicCircleAureole(uint id, float delay)
    {
        Ex2CrystallizeCast(id, delay, "Crystallize (ice)");
        Ex2ParhelicCircle(id + 0x1000u, 4.8f);
        Ex2CrystallizeResolve(id + 0x3000u, 3.5f, "Ice resolve");
        Ex2Aureole(id + 0x4000u, 1f);
    }

    private void Ex2ParhelionCrystallizeAureole(uint id, float delay)
    {
        EwExCast(id, 26032u, delay, 5f, "Parhelion", enter: EnterEwEx("Parhelion"));
        Ex2CrystallizeCast(id + 0x1000u, 4.8f, "Crystallize (water)");
        EwExCast(id + 0x2000u, 27734u, 3.2f, 5f, "Subparhelion");
        Ex2CrystallizeResolve(id + 0x2800u, 2f, "Water resolve");
        Ex2Aureole(id + 0x3000u, 3.3f, ExitEwEx("Parhelion"));
    }

    private void Ex2CrystallizeShiningSaber(uint id, float delay)
    {
        Ex2CrystallizeCast(id, delay);
        var prev = steps[^1];
        steps[^1] = (prev.Id, prev.Expected, prev.Name, prev.Ready, prev.Overdue, prev.Actions,
            prev.Enter, CombineEwEx(prev.Exit, ExitEwEx("Lightwave3")), prev.Hints, prev.MaxOverdue);
        Ex2ShiningSaber(id + 0x1000u, 3.2f);
        Ex2CrystallizeResolve(id + 0x3000u, 4.3f);
    }

    private void Ex2CrystallizeAureole(uint id, float delay, bool afterLightwave)
    {
        Ex2CrystallizeCast(id, delay);
        if (afterLightwave)
        {
            var prev = steps[^1];
            steps[^1] = (prev.Id, prev.Expected, prev.Name, prev.Ready, prev.Overdue, prev.Actions,
                prev.Enter, CombineEwEx(prev.Exit, ExitEwEx("Lightwave3")), prev.Hints, prev.MaxOverdue);
        }
        Ex2Aureole(id + 0x1000u, 3.1f);
        Ex2CrystallizeResolve(id + 0x3000u, 3.7f);
    }

    // ========================== Ex3Endsinger ==========================
    private void BuildEx3Endsinger()
    {
        uint id = 0;
        Ex3ElegeiaUnforgotten(id, 6.2f, true);
        Ex3ElegeiaUnforgotten(id + 0x10000u, 9.9f, false);
        Ex3KatasterismoiGripElenchos(id + 0x20000u, 10.9f);
        Ex3Telos(id + 0x30000u, 4.1f);
        Ex3Hubris(id + 0x40000u, 5.1f);

        Ex3ElegeiaUnforgotten(id + 0x100000u, 6.2f, true);
        Ex3Eironeia(id + 0x110000u, 8.9f);
        Ex3ElegeiaFatalism(id + 0x120000u, 4.1f);

        Ex3TwinsongAporrhoia(id + 0x200000u, 6.2f);
        Ex3Hubris(id + 0x210000u, 4.2f);
        Ex3DespairUnforgotten(id + 0x220000u, 6.2f);
        Ex3Telomania(id + 0x230000u, 2f);
        Ex3EndsongAporrhoia(id + 0x240000u, 11f);
        Ex3Telos(id + 0x250000u, 4.2f);
        Ex3Hubris(id + 0x260000u, 5.2f);

        Ex3ElegeiaUnforgotten(id + 0x300000u, 8.3f, true);
        Ex3Eironeia(id + 0x310000u, 8.9f);
        Ex3ElegeiaDoubleFatalism(id + 0x320000u, 2.1f, false);

        Ex3Telomania(id + 0x400000u, 4.1f);
        Ex3TwinsongAporrhoia(id + 0x410000u, 10.9f);
        Ex3Hubris(id + 0x420000u, 4.2f);
        Ex3EndsongAporrhoia(id + 0x430000u, 6.2f);
        Ex3Telos(id + 0x440000u, 4.2f);
        Ex3ElegeiaDoubleFatalism(id + 0x450000u, 10.2f, true);

        Ex3Enrage(id + 0x500000u, 9.3f);
        Add(0xFF0000u, 100f, "???", () => false);
    }

    private void Ex3Telos(uint id, float delay, Action? extraExit = null, ScriptTimelineHint extraHints = default)
        => EwExCast(id, 28718u, delay, 5f, "Raidwide", exit: extraExit, hints: ScriptTimelineHint.Raidwide | extraHints);

    private void Ex3Hubris(uint id, float delay)
    {
        EwExCastStart(id, 28716u, delay);
        EwExCastEnd(id + 1u, 5f, enter: EnterEwEx("Hubris"));
        EwExCondition(id + 2u, 1f, "Hubris", () => encounter.Ex3HubrisCasts > 0, "Tankbuster",
            exit: ExitEwEx("Hubris"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void Ex3Elenchos(uint id, float delay, Action? extraEnter = null, Action? extraExit = null, ScriptTimelineHint extraHints = default)
        => EwExCastMulti(id, [28706u, 28704u], delay, 6f, "Elenchos",
            enter: CombineEwEx(EnterEwEx("Elenchos"), extraEnter),
            exit: CombineEwEx(ExitEwEx("Elenchos"), extraExit),
            hints: extraHints);

    private void Ex3Telomania(uint id, float delay)
    {
        EwExCast(id, 29379u, delay, 5f);
        EwExCondition(id + 0x10u, 10.2f, "Telomania", () => encounter.Ex3TelomaniaCasts > 0, "Raidwide",
            enter: EnterEwEx("Telomania"), exit: ExitEwEx("Telomania"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Ex3ElegeiaUnforgotten(uint id, float delay, bool first)
    {
        EwExCast(id, 28662u, delay, 5f);
        EwExCondition(id + 0x10u, 3.3f, "Elegeia", () => encounter.Ex3ElegeiaCasts > 0, "Planets",
            enter: CombineEwEx(EnterEwEx("Elegeia"), first ? EnterEwEx("Planets") : null),
            exit: ExitEwEx("Elegeia"),
            hints: ScriptTimelineHint.Raidwide);
    }

    private void Ex3ElegeiaFatalism(uint id, float delay)
    {
        EwExCast(id, 28669u, delay, 3f, "Double Planets",
            enter: EnterEwEx("Planets"), hints: ScriptTimelineHint.PositioningStart);
        Ex3Elenchos(id + 0x100u, 17.2f, extraExit: ExitEwEx("Planets"), extraHints: ScriptTimelineHint.PositioningEnd);
    }

    private void Ex3ElegeiaDoubleFatalism(uint id, float delay, bool withTelos)
    {
        EwExCast(id, 28669u, delay, 3f, "Quad Planets", enter: EnterEwEx("Planets"));
        EwExCast(id + 0x1000u, 28669u, 7.2f, 3f, hints: ScriptTimelineHint.PositioningStart);
        if (withTelos)
        {
            Ex3Telos(id + 0x2000u, 19.3f, extraExit: ExitEwEx("Planets"), extraHints: ScriptTimelineHint.PositioningEnd);
        }
        else
        {
            EwExCast(id + 0x2000u, 28713u, 11.2f, 3f, "Towers");
            Ex3Elenchos(id + 0x3000u, 6.2f, extraExit: ExitEwEx("Planets"), extraHints: ScriptTimelineHint.PositioningEnd);
        }
    }

    private void Ex3KatasterismoiGripElenchos(uint id, float delay)
    {
        EwExCast(id, 28713u, delay, 3f, "Towers", exit: ExitEwEx("Planets"));
        EwExCast(id + 0x1000u, 28701u, 3.2f, 5f, "Tethers");
        Ex3Elenchos(id + 0x2000u, 4.1f);
    }

    private void Ex3Eironeia(uint id, float delay)
    {
        EwExCastStart(id, 28719u, delay, exit: ExitEwEx("Planets"));
        EwExCastEnd(id + 1u, 5f, enter: EnterEwEx("Eironeia"));
        EwExCondition(id + 2u, 1f, "Eironeia", () => encounter.Ex3EironeiaCasts > 0, "Party stacks",
            exit: ExitEwEx("Eironeia"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Ex3AporrhoiaUnforgotten(uint id, float delay, Action? enter = null)
    {
        EwExCastStart(id, 28680u, delay, hints: ScriptTimelineHint.PositioningStart);
        EwExCastEnd(id + 1u, 5f, enter: enter, hints: ScriptTimelineHint.PositioningEnd);
    }

    private void Ex3TwinsongAporrhoia(uint id, float delay)
    {
        EwExCast(id, 28679u, delay, 3f, "Twinsong");
        Ex3AporrhoiaUnforgotten(id + 0x100u, 6.2f, EnterEwEx("TwinsongAporrhoia"));
        Ex3AporrhoiaUnforgotten(id + 0x200u, 4.2f);
        Ex3AporrhoiaUnforgotten(id + 0x300u, 4.2f);
        EwExCast(id + 0x400u, 28683u, 5.2f, 3f, "Rewind", hints: ScriptTimelineHint.PositioningStart);
        Ex3Elenchos(id + 0x500u, 7.2f,
            extraEnter: EnterEwEx("Eironeia"),
            extraExit: ExitEwEx("TwinsongAporrhoia", "Eironeia"),
            extraHints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.PositioningEnd);
    }

    private void Ex3DespairUnforgotten(uint id, float delay)
    {
        EwExCast(id, 28690u, delay, 3f, "Despair 1", enter: EnterEwEx("DespairUnforgotten"));
        EwExCast(id + 0x100u, 28690u, 10.2f, 3f, "Despair 2");
        Ex3Elenchos(id + 0x200u, 6.2f);
        EwExCast(id + 0x300u, 28690u, 5.2f, 3f, "Despair 3");
        EwExCast(id + 0x400u, 28683u, 11.2f, 3f, "Rewind");
        EwExCondition(id + 0x500u, 10.1f, "DespairUnforgotten", () => encounter.Ex3DespairDone, "Despair resolve",
            exit: ExitEwEx("DespairUnforgotten"));
    }

    private void Ex3EndsongAporrhoia(uint id, float delay)
    {
        EwExCast(id, 29361u, delay, 3f, "Endsong");
        EwExCast(id + 0x100u, 28699u, 5.2f, 3f, enter: EnterEwEx("Endsong"), hints: ScriptTimelineHint.PositioningStart);
        Ex3Elenchos(id + 0x200u, 26.2f, extraExit: ExitEwEx("Endsong"), extraHints: ScriptTimelineHint.PositioningEnd);
    }

    private void Ex3Enrage(uint id, float delay)
    {
        EwExCast(id, 28721u, delay, 5f);
        EwExCondition(id + 2u, 27.4f, "UltimateFate", () => encounter.Ex3UltimateFateCasts > 0, "Enrage",
            enter: EnterEwEx("UltimateFate"), exit: ExitEwEx("UltimateFate"));
    }

    // ========================== Ex4Barbariccia ==========================
    private void BuildEx4Barbariccia()
    {
        uint id = 0;
        Ex4VoidAeroRaidwide(id, 9.2f);
        Ex4RagingStorm(id + 0x10000u, 7.2f);
        Ex4SavageBarberyHairRaid(id + 0x20000u, 3.3f);
        Ex4RagingStorm(id + 0x30000u, 1.9f);
        Ex4SavageBarberyHairRaid(id + 0x40000u, 3.3f);
        Ex4VoidAeroRaidwide(id + 0x50000u, 2.9f);
        Ex4VoidAeroTankbuster(id + 0x60000u, 2.1f);
        Ex4RagingStorm(id + 0x70000u, 7.2f);
        Ex4TeasingTangles1(id + 0x80000u, 3.1f);
        Ex4VoidAeroRaidwide(id + 0x90000u, 0.9f);
        Ex4RagingStorm(id + 0xA0000u, 7.2f);
        Ex4CurlingIron(id + 0xB0000u, 3.4f);
        Ex4Catabasis(id + 0xC0000u, 6.2f);

        Ex4BrutalRush(id + 0x100000u, 3f);
        Ex4WindingGaleBoulderBreak(id + 0x110000u, 1.6f);
        Ex4BrutalRush(id + 0x120000u, 1.7f);
        Ex4KnuckleDrum(id + 0x130000u, 3f);
        Ex4BlowAwayImpactBoldBoulderTrample(id + 0x140000u, 2.1f);
        Ex4TeasingTangles2(id + 0x150000u, 4.7f);
        Ex4KnuckleDrum(id + 0x160000u, 3.3f);

        Ex4IronOut(id + 0x200000u, 11.7f);
        Ex4RagingStorm(id + 0x210000u, 6.1f);
        Ex4EntanglementSecretBreeze(id + 0x220000u, 3.1f);
        Ex4SavageBarberyHairRaid(id + 0x230000u, 3.4f);
        Ex4VoidAeroRaidwide(id + 0x240000u, 3.9f);
        Ex4VoidAeroTankbuster(id + 0x250000u, 2.2f);
        Ex4RagingStorm(id + 0x260000u, 7.2f);
        Ex4EntanglementUpbraid(id + 0x270000u, 3.1f);
        Ex4SavageBarberyHairRaid(id + 0x280000u, 1.6f, true);
        Ex4VoidAeroRaidwide(id + 0x290000u, 4.3f);
        Ex4RagingStorm(id + 0x2A0000u, 7.2f);
        Ex4CurlingIron(id + 0x2B0000u, 3.2f);

        Ex4BrutalRush(id + 0x300000u, 4f);
        Ex4KnuckleDrum(id + 0x310000u, 3f);
        Ex4BlowAwayBoulders(id + 0x320000u, 2.1f);
        Ex4TornadoChainImpactHairSpray(id + 0x330000u, 1.5f);
        Ex4BrutalRushDryBlowsBoulderBreakWindingGale(id + 0x340000u, 0.6f);
        Ex4KnuckleDrum(id + 0x350000u, 6.2f);

        Ex4IronOut(id + 0x400000u, 10.5f);
        Ex4RagingStorm(id + 0x410000u, 6.1f);
        Ex4EntanglementSecretBreeze(id + 0x420000u, 3.1f);
        Ex4SavageBarberyHairRaid(id + 0x430000u, 3.3f);
        Ex4VoidAeroRaidwide(id + 0x440000u, 3.9f);
        Ex4RagingStorm(id + 0x450000u, 2.1f);
        EwExCast(id + 0x460000u, 30142u, 3.4f, 9f, "Enrage");
        Add(0xFF0000u, 100f, "???", () => false);
    }

    private void Ex4VoidAeroTankbuster(uint id, float delay)
        => EwExCast(id, 30065u, delay, 5f, "Tankbuster",
            enter: EnterEwEx("VoidAeroTankbuster"), exit: ExitEwEx("VoidAeroTankbuster"), hints: ScriptTimelineHint.Tankbuster);

    private void Ex4VoidAeroRaidwide(uint id, float delay, Action? enter = null)
        => EwExCast(id, 30064u, delay, 5f, "Raidwide", enter: enter, hints: ScriptTimelineHint.Raidwide);

    private void Ex4RagingStorm(uint id, float delay)
        => EwExCondition(id, delay, "RagingStorm", () => encounter.EwExCount("RagingStorm") > 0, "Raidwide",
            enter: EnterEwEx("RagingStorm"), exit: ExitEwEx("RagingStorm"), hints: ScriptTimelineHint.Raidwide);

    private void Ex4CurlingIron(uint id, float delay)
    {
        EwExCast(id, 30130u, delay, 5f);
        EwExCondition(id + 0x10u, 8.2f, "CurlingIron", () => encounter.EwExCount("CurlingIron") > 0, "Raidwide",
            enter: EnterEwEx("CurlingIron"), exit: ExitEwEx("CurlingIron"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Ex4IronOut(uint id, float delay)
        => EwExCondition(id, delay, "IronOut", () => encounter.EwExCount("IronOut") > 0, "Raidwide",
            enter: EnterEwEx("IronOut"), exit: ExitEwEx("IronOut"), hints: ScriptTimelineHint.Raidwide);

    private void Ex4Catabasis(uint id, float delay)
    {
        EwExTargetable(id, false, delay, "Disappear");
        EwExCondition(id + 1u, 11f, "Catabasis", () => encounter.EwExCount("Catabasis") > 0, "Raidwide",
            enter: EnterEwEx("Catabasis"), exit: ExitEwEx("Catabasis"), hints: ScriptTimelineHint.Raidwide);
        EwExTargetable(id + 2u, true, 0.1f, "Reappear");
    }

    private void Ex4KnuckleDrum(uint id, float delay)
    {
        EwExCondition(id, delay, "KnuckleDrum", () => encounter.EwExCount("KnuckleDrum") > 0, "Raidwide first hit",
            enter: EnterEwEx("KnuckleDrum"), exit: ExitEwEx("KnuckleDrum"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x100u, 7.7f, "KnuckleDrumLast", () => encounter.EwExCount("KnuckleDrumLast") > 0, "Raidwide last hit",
            enter: EnterEwEx("KnuckleDrumLast"), exit: ExitEwEx("KnuckleDrumLast"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Ex4BrutalRush(uint id, float delay)
    {
        EwExCondition(id, delay, "BrutalRush", () => encounter.Ex4HasPendingRushes, enter: EnterEwEx("BrutalRush"));
        EwExCondition(id + 1u, 3.4f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 1, "Charge 1");
        EwExCondition(id + 2u, 1.7f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 2, "Charge 2");
        EwExCondition(id + 3u, 1.7f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 3, "Charge 3");
        EwExCondition(id + 4u, 1.7f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 4, "Charge 4", exit: ExitEwEx("BrutalRush"));
    }

    private void Ex4SavageBarberyHairRaid(uint id, float delay, bool fast = false)
    {
        EwExCastMulti(id, [29796u, 29797u, 29798u, 30067u, 29833u, 29835u], delay, 6f, enter: EnterEwEx("SavageBarbery"));
        EwExCondition(id + 0x10u, 1f, "SavageBarbery", () => encounter.Ex4SavageCount < 2, "Donut/rect");
        EwExCondition(id + 0x20u, 2.1f, "SavageBarbery", () => encounter.Ex4SavageCount == 0, "Sword", exit: ExitEwEx("SavageBarbery"));

        EwExCastMulti(id + 0x1000u, [30076u, 30078u], fast ? 1f : 4.2f, 6f, enter: EnterEwEx("HairRaid", "HairSprayDeadlyTwist"));
        EwExCondition(id + 0x1010u, 2f, "HairRaid", () => encounter.Ex4HairCount == 0, "Donut/cone", exit: ExitEwEx("HairRaid"));
        EwExCondition(id + 0x1020u, fast ? 1.9f : 2.3f, "HairSprayDeadlyTwist", () => !encounter.Ex4HairSprayActive, "Stack/spread",
            exit: ExitEwEx("HairSprayDeadlyTwist"));
    }

    private void Ex4WindingGaleBoulderBreak(uint id, float delay)
    {
        EwExCondition(id, delay, "WarningGale", () => encounter.Ex4ActiveCastCount("WarningGale") != 0, enter: EnterEwEx("WarningGale"));
        EwExCondition(id + 1u, 0.8f, "BoulderBreak", () => encounter.Ex4BoulderBreakActive, enter: EnterEwEx("BoulderBreak"));
        EwExCondition(id + 2u, 4.2f, "WarningGale", () => encounter.EwExCount("WarningGale") != 0, "Spirals",
            enter: EnterEwEx("WindingGale"), exit: ExitEwEx("WindingGale", "WarningGale"));
        EwExCondition(id + 3u, 0.8f, "BoulderBreak", () => encounter.EwExCount("BoulderBreak") != 0, "Shared tankbuster",
            exit: ExitEwEx("BoulderBreak"));

        EwExCondition(id + 0x10u, 2.8f, "WindingGaleCharge", () => encounter.Ex4WindingChargeCount != 0, enter: EnterEwEx("WindingGaleCharge"));
        EwExCondition(id + 0x11u, 2f, "WindingGaleCharge", () => encounter.Ex4WindingChargeCount > 6);
        EwExCondition(id + 0x12u, 0.5f, "WindingGaleCharge", () => encounter.Ex4WindingChargeCount <= 6);
        EwExCondition(id + 0x13u, 2f, "WindingGaleCharge", () => encounter.Ex4WindingChargeCount == 0, exit: ExitEwEx("WindingGaleCharge"));

        EwExCondition(id + 0x20u, 1.5f, "WarningGale", () => encounter.Ex4ActiveCastCount("WarningGale") != 0, enter: EnterEwEx("WarningGale"));
        EwExCondition(id + 0x21u, 1.1f, "Boulder", () => encounter.Ex4ActiveCastCount("Boulder") != 0, "Bait",
            enter: EnterEwEx("WindingGale", "Boulder"));
        EwExCondition(id + 0x22u, 3f, "BrittleBoulder", () => encounter.EwExCount("BrittleBoulder") != 0, "Spread",
            enter: EnterEwEx("BrittleBoulder"), exit: ExitEwEx("BrittleBoulder"));

        EwExCondition(id + 0x30u, 0.2f, "HairFlayUpbraid", () => encounter.Ex4HairFlayActive, enter: EnterEwEx("HairFlayUpbraid"));
        EwExCondition(id + 0x31u, 0.4f, "TornadoChainInner", () => encounter.Ex4ActiveCastCount("TornadoChainInner") != 0, enter: EnterEwEx("TornadoChainInner"));
        EwExCondition(id + 0x32u, 0.2f, "WarningGale", () => encounter.EwExCount("WarningGale") != 0, "Spirals",
            exit: ExitEwEx("WarningGale", "WindingGale"));
        EwExCondition(id + 0x33u, 0.2f, "Boulder", () => encounter.EwExCount("Boulder") != 0, exit: ExitEwEx("Boulder"));

        EwExCondition(id + 0x40u, 3.6f, "TornadoChainInner", () => encounter.EwExCount("TornadoChainInner") != 0, "Out", exit: ExitEwEx("TornadoChainInner"));
        EwExCondition(id + 0x41u, 2.5f, "TornadoChainOuter", () => encounter.EwExCount("TornadoChainOuter") != 0, "In",
            enter: EnterEwEx("TornadoChainOuter"), exit: ExitEwEx("TornadoChainOuter"));

        EwExCondition(id + 0x50u, 1.1f, "HairFlayUpbraid", () => !encounter.Ex4HairFlayActive, "Stack in pairs", exit: ExitEwEx("HairFlayUpbraid"));
    }

    private void Ex4BlowAwayImpactBoldBoulderTrample(uint id, float delay)
    {
        EwExCondition(id, delay, "BlowAwayRaidwide", () => encounter.EwExCount("BlowAwayRaidwide") != 0,
            enter: EnterEwEx("BlowAwayRaidwide"), exit: ExitEwEx("BlowAwayRaidwide"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 1u, 1.7f, "BlowAwayPuddle", () => encounter.Ex4ActiveCastCount("BlowAwayPuddle") != 0, "Bait 1",
            enter: EnterEwEx("BlowAwayPuddle"));
        EwExCondition(id + 2u, 0.7f, "BrutalRush", () => encounter.Ex4HasPendingRushes, enter: EnterEwEx("BrutalRush"));

        EwExCondition(id + 0x100u, 7.7f, "ImpactAOE", () => encounter.Ex4ActiveCastCount("ImpactAOE") != 0, enter: EnterEwEx("ImpactAOE"));
        EwExCondition(id + 0x110u, 0.7f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 4, "Charges",
            enter: EnterEwEx("ImpactKnockback"), exit: ExitEwEx("BrutalRush"));
        EwExCondition(id + 0x120u, 0.3f, "BoldBoulderTrample", () => encounter.Ex4BoldStackCount != 0, enter: EnterEwEx("BoldBoulderTrample"));
        EwExCondition(id + 0x130u, 0.6f, "BlowAwayPuddle", () => encounter.Ex4ActiveCastCount("BlowAwayPuddle") == 0, exit: ExitEwEx("BlowAwayPuddle"));
        EwExCondition(id + 0x200u, 4.7f, "ImpactAOE", () => encounter.EwExCount("ImpactAOE") > 0, "Knockback",
            exit: ExitEwEx("ImpactAOE", "ImpactKnockback"));
        EwExCondition(id + 0x201u, 1.8f, "BoldBoulderTrample", () => encounter.Ex4BoldSpreadCount == 0, "Flare");
        EwExCondition(id + 0x202u, 0.3f, "BoldBoulderTrample", () => encounter.Ex4BoldStackCount == 0, "Stack", exit: ExitEwEx("BoldBoulderTrample"));
    }

    private void Ex4BlowAwayBoulders(uint id, float delay)
    {
        EwExCondition(id, delay, "BlowAwayRaidwide", () => encounter.EwExCount("BlowAwayRaidwide") != 0,
            enter: EnterEwEx("BlowAwayRaidwide"), exit: ExitEwEx("BlowAwayRaidwide"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 1u, 1.7f, "BlowAwayPuddle", () => encounter.Ex4ActiveCastCount("BlowAwayPuddle") != 0, "Bait 1",
            enter: EnterEwEx("BlowAwayPuddle"));

        EwExCondition(id + 0x100u, 8.4f, "BrutalRush", () => encounter.Ex4HasPendingRushes, enter: EnterEwEx("BrutalRush"));
        EwExCondition(id + 0x110u, 1.1f, "Boulder", () => encounter.Ex4ActiveCastCount("Boulder") != 0, "Bait center", enter: EnterEwEx("Boulder"));
        EwExCondition(id + 0x120u, 2.5f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 1, "Charge 1",
            enter: EnterEwEx("BrittleBoulder"), exit: ExitEwEx("BlowAwayPuddle"));
        EwExCondition(id + 0x130u, 0.5f, "BrittleBoulder", () => encounter.Ex4BrittleSpreadsCount == 0, "Spread", exit: ExitEwEx("BrittleBoulder"));
        EwExCondition(id + 0x140u, 1f, "Boulder", () => encounter.EwExCount("Boulder") != 0, exit: ExitEwEx("Boulder"));
        EwExCondition(id + 0x150u, 3.6f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 4, "Charge 4", exit: ExitEwEx("BrutalRush"));
    }

    private void Ex4TeasingTangles1(uint id, float delay)
    {
        EwExCast(id, 30121u, delay, 4f, enter: EnterEwEx("Tangle"));
        EwExCondition(id + 2u, 0.6f, "Tangle", () => encounter.EwExCount("Tangle") != 0, "Tangles 1 start");
        EwExCondition(id + 0x10u, 0.6f, "Tangle", () => encounter.Ex4TangleTethers != 0);
        EwExCondition(id + 0x20u, 2.8f, "HairFlayUpbraid", () => encounter.Ex4HairFlayActive, enter: EnterEwEx("HairFlayUpbraid"));
        EwExCast(id + 0x30u, 30080u, 4.5f, 3f, enter: EnterEwEx("SecretBreezeCones"));
        EwExCondition(id + 0x40u, 0.5f, "HairFlayUpbraid", () => !encounter.Ex4HairFlayActive, "Stack/spread", exit: ExitEwEx("HairFlayUpbraid"));
        EwExCondition(id + 0x50u, 0.5f, "SecretBreezeCones", () => encounter.EwExCount("SecretBreezeCones") != 0, "Cones", exit: ExitEwEx("SecretBreezeCones"));
        EwExCondition(id + 0x60u, 2f, "SecretBreezeProteans", () => encounter.EwExCount("SecretBreezeProteans") != 0, "Proteans",
            enter: EnterEwEx("SecretBreezeProteans"), exit: ExitEwEx("SecretBreezeProteans"));
        EwExCondition(id + 0x70u, 3.2f, "Tangle", () => encounter.Ex4TangleTethers == 0, "Tangles 1 end", exit: ExitEwEx("Tangle"));
    }

    private void Ex4TeasingTangles2(uint id, float delay)
    {
        EwExCondition(id, delay, "BrutalRush", () => encounter.Ex4HasPendingRushes, enter: EnterEwEx("BrutalRush"));
        EwExCondition(id + 1u, 3.4f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 1, "Charge 1");
        EwExCondition(id + 2u, 1.7f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 2);
        EwExCondition(id + 3u, 1.7f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 3, enter: EnterEwEx("Tangle"));
        EwExCondition(id + 4u, 1.7f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 4, "Charge 4", exit: ExitEwEx("BrutalRush"));

        EwExCondition(id + 0x10u, 0.4f, "BlusteryRuler", () => encounter.Ex4ActiveCastCount("BlusteryRuler") != 0, enter: EnterEwEx("BlusteryRuler"));
        EwExCondition(id + 0x20u, 0.8f, "Tangle", () => encounter.EwExCount("Tangle") != 0, "Tangles 2 start");
        EwExCondition(id + 0x21u, 0.5f, "Tangle", () => encounter.Ex4TangleTethers != 0);
        EwExCondition(id + 0x30u, 3.7f, "BlusteryRuler", () => encounter.Ex4ActiveCastCount("BlusteryRuler") == 0, exit: ExitEwEx("BlusteryRuler"));

        EwExCondition(id + 0x40u, 2.8f, "DryBlowsRaidwide", () => encounter.EwExCount("DryBlowsRaidwide") > 0,
            enter: EnterEwEx("DryBlowsRaidwide"), exit: ExitEwEx("DryBlowsRaidwide"), hints: ScriptTimelineHint.Raidwide);

        EwExCondition(id + 0x50u, 7.6f, "TornadoChainInner", () => encounter.Ex4ActiveCastCount("TornadoChainInner") != 0,
            enter: EnterEwEx("TornadoChainInner", "DryBlowsPuddle"));
        EwExCondition(id + 0x51u, 0.3f, "HairFlayUpbraid", () => encounter.Ex4HairFlayActive, enter: EnterEwEx("HairFlayUpbraid"));
        EwExCondition(id + 0x52u, 3.7f, "TornadoChainInner", () => encounter.EwExCount("TornadoChainInner") != 0, "Out", exit: ExitEwEx("TornadoChainInner"));
        EwExCondition(id + 0x53u, 2.5f, "TornadoChainOuter", () => encounter.EwExCount("TornadoChainOuter") != 0, "In",
            enter: EnterEwEx("TornadoChainOuter"), exit: ExitEwEx("TornadoChainOuter"));
        EwExCondition(id + 0x54u, 1.8f, "HairFlayUpbraid", () => !encounter.Ex4HairFlayActive, "Stack in pairs",
            exit: ExitEwEx("HairFlayUpbraid", "Tangle", "DryBlowsPuddle"));
    }

    private void Ex4EntanglementSecretBreeze(uint id, float delay)
    {
        EwExCast(id, 30125u, delay, 4f, "Playstation");
        EwExCast(id + 0x10u, 30080u, 6.5f, 3f, enter: EnterEwEx("SecretBreezeCones"));
        EwExCondition(id + 0x12u, 1f, "SecretBreezeCones", () => encounter.EwExCount("SecretBreezeCones") != 0, "Cones", exit: ExitEwEx("SecretBreezeCones"));
        EwExCondition(id + 0x13u, 2f, "SecretBreezeProteans", () => encounter.EwExCount("SecretBreezeProteans") != 0, "Proteans",
            enter: EnterEwEx("SecretBreezeProteans"), exit: ExitEwEx("SecretBreezeProteans"));
    }

    private void Ex4EntanglementUpbraid(uint id, float delay)
    {
        EwExCast(id, 30125u, delay, 4f, "Playstation");
        EwExCondition(id + 0x10u, 6f, "HairFlayUpbraid", () => encounter.Ex4HairFlayActive, enter: EnterEwEx("HairFlayUpbraid"));
        EwExCondition(id + 0x11u, 8f, "HairFlayUpbraid", () => !encounter.Ex4HairFlayActive, "Stack in pairs", exit: ExitEwEx("HairFlayUpbraid"));
    }

    private void Ex4TornadoChainImpactHairSpray(uint id, float delay)
    {
        EwExCondition(id, delay, "TornadoChainInner", () => encounter.Ex4ActiveCastCount("TornadoChainInner") != 0, enter: EnterEwEx("TornadoChainInner"));
        EwExCondition(id + 1u, 3.9f, "HairSprayDeadlyTwist", () => encounter.Ex4HairSprayActive, enter: EnterEwEx("HairSprayDeadlyTwist"));
        EwExCondition(id + 2u, 0.1f, "TornadoChainInner", () => encounter.EwExCount("TornadoChainInner") != 0, "Out", exit: ExitEwEx("TornadoChainInner"));
        EwExCondition(id + 0x10u, 2.5f, "TornadoChainOuter", () => encounter.EwExCount("TornadoChainOuter") != 0, "In",
            enter: EnterEwEx("TornadoChainOuter", "ImpactAOE", "ImpactKnockback"), exit: ExitEwEx("TornadoChainOuter"));
        EwExCondition(id + 0x20u, 3.9f, "ImpactAOE", () => encounter.EwExCount("ImpactAOE") != 0, "Knockback",
            exit: ExitEwEx("ImpactAOE", "ImpactKnockback"));
        EwExCondition(id + 0x21u, 1.5f, "HairSprayDeadlyTwist", () => !encounter.Ex4HairSprayActive, "Spread", exit: ExitEwEx("HairSprayDeadlyTwist"));
    }

    private void Ex4BrutalRushDryBlowsBoulderBreakWindingGale(uint id, float delay)
    {
        EwExCondition(id, delay, "BrutalRush", () => encounter.Ex4HasPendingRushes, enter: EnterEwEx("BrutalRush"));
        EwExCondition(id + 1u, 3.4f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 1, "Charge 1");
        EwExCondition(id + 2u, 1.7f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 2, enter: EnterEwEx("BlusteryRuler"));
        EwExCondition(id + 3u, 1.7f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 3);
        EwExCondition(id + 4u, 1.7f, "BrutalRush", () => encounter.EwExCount("BrutalRush") >= 4, "Charge 4", exit: ExitEwEx("BrutalRush"));
        EwExCondition(id + 5u, 1f, "BlusteryRuler", () => encounter.EwExCount("BlusteryRuler") != 0, exit: ExitEwEx("BlusteryRuler"));

        EwExCondition(id + 0x10u, 3.1f, "DryBlowsRaidwide", () => encounter.EwExCount("DryBlowsRaidwide") != 0,
            enter: EnterEwEx("DryBlowsRaidwide"), exit: ExitEwEx("DryBlowsRaidwide"), hints: ScriptTimelineHint.Raidwide);

        EwExCondition(id + 0x20u, 5.6f, "TornadoChainInner", () => encounter.Ex4ActiveCastCount("TornadoChainInner") != 0,
            enter: EnterEwEx("TornadoChainInner", "DryBlowsPuddle"));
        EwExCondition(id + 0x21u, 4f, "TornadoChainInner", () => encounter.EwExCount("TornadoChainInner") != 0, "Out", exit: ExitEwEx("TornadoChainInner"));
        EwExCondition(id + 0x22u, 2.5f, "TornadoChainOuter", () => encounter.EwExCount("TornadoChainOuter") != 0, "In",
            enter: EnterEwEx("BoulderBreak", "TornadoChainOuter"), exit: ExitEwEx("TornadoChainOuter"));
        EwExCondition(id + 0x23u, 2.5f, "BoulderBreak", () => encounter.EwExCount("BoulderBreak") != 0, "Shared tankbuster",
            exit: ExitEwEx("BoulderBreak", "DryBlowsPuddle"));

        EwExCondition(id + 0x30u, 0.3f, "WarningGale", () => encounter.Ex4ActiveCastCount("WarningGale") != 0, enter: EnterEwEx("WarningGale"));
        EwExCondition(id + 0x31u, 5f, "WarningGale", () => encounter.EwExCount("WarningGale") != 0, "Spirals",
            enter: EnterEwEx("WindingGale"), exit: ExitEwEx("WindingGale", "WarningGale"));

        EwExCondition(id + 0x40u, 3.7f, "WindingGaleCharge", () => encounter.Ex4WindingChargeCount != 0, enter: EnterEwEx("WindingGaleCharge"));
        EwExCondition(id + 0x41u, 2f, "WindingGaleCharge", () => encounter.Ex4WindingChargeCount > 6, enter: EnterEwEx("TornadoChainInner"));
        EwExCondition(id + 0x42u, 0.5f, "WindingGaleCharge", () => encounter.Ex4WindingChargeCount <= 6);
        EwExCondition(id + 0x43u, 1.5f, "TornadoChainInner", () => encounter.EwExCount("TornadoChainInner") != 0, "Out", exit: ExitEwEx("TornadoChainInner"));
        EwExCondition(id + 0x44u, 0.5f, "WindingGaleCharge", () => encounter.Ex4WindingChargeCount == 0,
            enter: EnterEwEx("TornadoChainOuter"), exit: ExitEwEx("WindingGaleCharge"));

        EwExCondition(id + 0x50u, 1.8f, "WarningGale", () => encounter.Ex4ActiveCastCount("WarningGale") != 0, enter: EnterEwEx("WarningGale"));
        EwExCondition(id + 0x51u, 0.2f, "TornadoChainOuter", () => encounter.EwExCount("TornadoChainOuter") != 0, "In",
            enter: EnterEwEx("WindingGale"), exit: ExitEwEx("TornadoChainOuter"));
        EwExCondition(id + 0x52u, 1.6f, "BoldBoulderTrample", () => encounter.Ex4BoldStackCount != 0, enter: EnterEwEx("BoldBoulderTrample"));
        EwExCondition(id + 0x53u, 3.2f, "WarningGale", () => encounter.EwExCount("WarningGale") != 0, "Spirals",
            exit: ExitEwEx("WarningGale", "WindingGale"));
        EwExCondition(id + 0x54u, 2.7f, "BoldBoulderTrample", () => encounter.Ex4BoldStackCount == 0, "Stack");
        EwExCondition(id + 0x55u, 1f, "BoldBoulderTrample", () => encounter.Ex4BoldSpreadCount == 0, "Flare", exit: ExitEwEx("BoldBoulderTrample"));
    }

    // ========================== Ex5Rubicante ==========================
    private void BuildEx5Rubicante()
    {
        uint id = 0;
        if (encounter.EndwalkerExtremePhase == 0)
        {
            Ex5InfernoRaidwide(id, 6.1f);
            Ex5OrdealOfPurgation(id + 0x10000u, 25.5f);
            Ex5OrdealOfPurgation(id + 0x20000u, 6.6f);
            Ex5ShatteringHeatBoss(id + 0x30000u, 9.2f);
            Ex5ArchInferno(id + 0x40000u, 9.3f);
            Ex5InfernoRaidwide(id + 0x50000u, 4.3f);
            Ex5OrdealOfPurgation(id + 0x60000u, 25.6f);
            Ex5OrdealOfPurgation(id + 0x70000u, 6.7f);
            Ex5Flamesent(id + 0x80000u, 5.1f);
            Add(0xFF0000u, 100f, "???", () => false);
            return;
        }
        Ex5BlazingRapture(id, 0f);
        Ex5FlamespireBrand(id + 0x10000u, 26.9f);
        Ex5InfernoSpread(id + 0x20000u, 6.5f);
        Ex5ScaldingSignalRingSweepingImmolation(id + 0x30000u, 5.2f);
        Ex5Dualfire(id + 0x40000u, 8.8f);
        Ex5OrdealOfPurgation(id + 0x50000u, 31.7f);
        Ex5OrdealOfPurgation(id + 0x60000u, 6.7f);
        Ex5InfernoRaidwide(id + 0x70000u, 4.2f);
        Ex5FlamespireClaw(id + 0x80000u, 11.4f);
        Ex5InfernoSpread(id + 0x90000u, 5.2f);
        Ex5ScaldingSignalRingSweepingImmolation(id + 0xA0000u, 5.2f);
        Ex5Dualfire(id + 0xB0000u, 8.8f);
        Ex5OrdealOfPurgation(id + 0xC0000u, 32.0f);
        Ex5OrdealOfPurgation(id + 0xD0000u, 6.7f);
        EwExCast(id + 0xE0000u, 32043u, 11.6f, 10f, "Enrage");
        Add(0xFF0000u, 100f, "???", () => false);
    }

    private void Ex5InfernoRaidwide(uint id, float delay)
        => EwExCast(id, 32044u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void Ex5ShatteringHeatBoss(uint id, float delay)
        => EwExCast(id, 32045u, delay, 5f, "Tankbuster",
            enter: EnterEwEx("ShatteringHeatBoss"), exit: ExitEwEx("ShatteringHeatBoss"), hints: ScriptTimelineHint.Tankbuster);

    private void Ex5OrdealOfPurgation(uint id, float delay)
    {
        EwExCastStart(id, 33001u, delay, enter: EnterEwEx("OrdealOfPurgation"));
        EwExCastEnd(id + 1u, 12f, "Shackle");
        EwExCondition(id + 0x10u, 8.1f, "OrdealOfPurgation", () => encounter.EwExCount("OrdealOfPurgation") > 0, "Ordeal resolve",
            exit: ExitEwEx("OrdealOfPurgation"));
    }

    private void Ex5ArchInfernoSpreadStack(uint id, float delay, Action? extraExit = null)
    {
        EwExCondition(id, delay, "SpikeOfFlame", () => encounter.Ex5ArchInfernoSpreadStackActive,
            enter: EnterEwEx("SpikeOfFlame", "FourfoldFlame", "TwinfoldFlame"));
        EwExCondition(id + 1u, 5f, "SpikeOfFlame", () => !encounter.Ex5ArchInfernoSpreadStackActive, "Spread/stack",
            exit: CombineEwEx(ExitEwEx("SpikeOfFlame", "FourfoldFlame", "TwinfoldFlame"), extraExit));
    }

    private void Ex5ArchInferno(uint id, float delay)
    {
        EwExCast(id, 31993u, delay, 6f, "Rotating aoes start",
            enter: EnterEwEx("ArchInferno", "InfernoDevilFirst", "InfernoDevilRest"),
            exit: ExitEwEx("InfernoDevilFirst"));
        Ex5ArchInfernoSpreadStack(id + 0x10u, 4f);
        EwExCast(id + 0x20u, 31997u, 1.4f, 3f, "Line AOE", enter: EnterEwEx("Conflagration"), exit: ExitEwEx("Conflagration"));
        Ex5ArchInfernoSpreadStack(id + 0x30u, 4.1f, ExitEwEx("ArchInferno"));
        EwExCast(id + 0x40u, 31998u, 0.2f, 7f, enter: EnterEwEx("RadialFlagration"), exit: ExitEwEx("InfernoDevilRest"));
        EwExCondition(id + 0x50u, 0.9f, "RadialFlagration", () => encounter.EwExCount("RadialFlagration") > 0, "Protean",
            exit: ExitEwEx("RadialFlagration"));
    }

    private void Ex5Flamesent(uint id, float delay)
    {
        EwExTargetable(id, false, delay, "Boss disappear");
        EwExCondition(id + 0x10u, 4.9f, "GreaterFlamesent", () => encounter.Ex5GreaterFlamesentAny, "Adds appear",
            enter: EnterEwEx("GreaterFlamesent"), hints: ScriptTimelineHint.DowntimeEnd);
        Add(id + 0x1000u, 60f, "Adds enrage", () => false,
            enter: EnterEwEx("FlamesentNS", "FlamesentSS", "FlamesentNC", "GhastlyTorch", "ShatteringHeatAdd", "GhastlyWind", "GhastlyFlame"));
    }

    private void Ex5BlazingRapture(uint id, float delay)
    {
        EwExCast(id, 32006u, delay, 4f, "DOT");
        EwExCondition(id + 0x10u, 9.7f, "BlazingRapture", () => encounter.EwExCount("BlazingRapture") > 0, "Raidwide",
            enter: EnterEwEx("BlazingRapture"), exit: ExitEwEx("BlazingRapture"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Ex5FlamespireBrand(uint id, float delay)
    {
        EwExCast(id, 32019u, delay, 4f, enter: EnterEwEx("Welts", "Flamerake"));
        EwExCast(id + 0x10u, 32023u, 2.1f, 6f);
        EwExCondition(id + 0x20u, 2.5f, "Flamerake", () => encounter.EwExCount("Flamerake") >= 1, "Cross 1");
        EwExCondition(id + 0x21u, 2f, "Flamerake", () => encounter.EwExCount("Flamerake") >= 2, "Cross 2");
        EwExCondition(id + 0x30u, 0.5f, "Welts", () => encounter.Ex5WeltsNext == 1, "Stack/flares");
        EwExCondition(id + 0x40u, 2f, "Flamerake", () => encounter.EwExCount("Flamerake") >= 3, "Cross 3", exit: ExitEwEx("Flamerake"));
        EwExCondition(id + 0x50u, 1f, "Welts", () => encounter.Ex5WeltsNext == 2, "Spread", exit: ExitEwEx("Welts"));
    }

    private void Ex5InfernoSpread(uint id, float delay)
    {
        EwExCast(id, 32015u, delay, 4f, enter: EnterEwEx("InfernoSpread"));
        EwExCondition(id + 0x10u, 1f, "InfernoSpread", () => !encounter.Ex5InfernoSpreadActive, "Spread", exit: ExitEwEx("InfernoSpread"));
    }

    private void Ex5ScaldingSignalRingSweepingImmolation(uint id, float delay)
    {
        EwExCastMulti(id, [32036u, 32037u], delay, 5f, "Circle/donut",
            enter: EnterEwEx("ScaldingSignal", "ScaldingRing", "ScaldingFleetFirst"),
            exit: ExitEwEx("ScaldingSignal", "ScaldingRing"));
        EwExCondition(id + 0x10u, 1.1f, "ScaldingFleetFirst", () => encounter.EwExCount("ScaldingFleetFirst") > 0, "Baited lines",
            exit: ExitEwEx("ScaldingFleetFirst"));

        EwExCastMulti(id + 0x20u, [32032u, 32033u], 2.5f, 7f,
            enter: EnterEwEx("SweepingImmolation", "PartialTotalImmolation", "ScaldingFleetSecond"),
            exit: ExitEwEx("SweepingImmolation"));
        EwExCondition(id + 0x30u, 0.5f, "PartialTotalImmolation", () => encounter.Ex5ImmolationAnyFinished, "Spread/stack",
            exit: ExitEwEx("PartialTotalImmolation", "ScaldingFleetSecond"));
    }

    private void Ex5Dualfire(uint id, float delay)
    {
        EwExCastStart(id, 32046u, delay, enter: EnterEwEx("Dualfire"));
        EwExCastEnd(id + 1u, 5f);
        EwExCondition(id + 2u, 0.9f, "Dualfire", () => encounter.EwExCount("Dualfire") > 0, "Tankbusters",
            exit: ExitEwEx("Dualfire"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void Ex5FlamespireClaw(uint id, float delay)
    {
        EwExCastStart(id, 32040u, delay, enter: EnterEwEx("FlamespireClaw"));
        EwExCastEnd(id + 1u, 6f, "Limit cut start");
        EwExCondition(id + 0x10u, 19.5f, "FlamespireClaw", () => encounter.EwExCount("FlamespireClaw") >= 8, "Limit cut resolve",
            exit: ExitEwEx("FlamespireClaw"));
    }

    // ========================== Ex6Golbez ==========================
    private void BuildEx6Golbez()
    {
        uint id = 0;
        Ex6TerrastormLingeringSpark(id, 12.6f);
        Ex6BindingCold(id + 0x10000u, 4.5f);
        Ex6GaleSphere1(id + 0x20000u, 10.4f);
        Ex6BindingCold(id + 0x30000u, 4.5f);
        Ex6VoidMeteor(id + 0x40000u, 3.2f);
        Ex6BlackFang(id + 0x50000u, 9.6f);

        Ex6AzdajasShadow(id + 0x60000u, 8.6f);
        Ex6PhasesOfTheShadow(id + 0x70000u, 4.4f);

        Ex6DoubleMeteor(id + 0x80000u, 2.9f);

        Ex6AzdajasShadow(id + 0x90000u, 13.7f);
        Ex6VoidStardust(id + 0xA0000u, 4.5f);
        Ex6BindingCold(id + 0xB0000u, 8f);
        Ex6VoidMeteor(id + 0xC0000u, 3.1f);
        Ex6PhasesOfTheShadow(id + 0xD0000u, 4.4f);

        Ex6TerrastormArcticAssault(id + 0xE0000u, 9.9f);
        Ex6BindingCold(id + 0xF0000u, 2.2f);
        Ex6GaleSphere2(id + 0x100000u, 8.4f);
        Ex6BindingCold(id + 0x110000u, 4.5f);

        Ex6AzdajasShadow(id + 0x120000u, 8.2f);
        Ex6VoidStardustLingeringSpark(id + 0x130000u, 4.4f);
        Ex6PhasesOfTheShadow(id + 0x140000u, 6.1f);

        Ex6DoubleMeteor(id + 0x150000u, 2.9f);
        Ex6VoidMeteor(id + 0x160000u, 8.6f);
        Ex6GaleSphere2(id + 0x170000u, 9.6f);
        Ex6BindingCold(id + 0x180000u, 4.5f);

        Ex6AzdajasShadow(id + 0x190000u, 8.2f);
        Ex6PhasesOfTheShadow(id + 0x1A0000u, 5f);
        Ex6BindingCold(id + 0x1B0000u, 5f);
        Ex6BindingCold(id + 0x1C0000u, 8.2f);
        Ex6VoidMeteor(id + 0x1D0000u, 3f);
        Ex6BlackFangEnrage(id + 0x1E0000u, 6.5f);
        Add(0xFF0000u, 100f, "???", () => false);
    }

    private void Ex6BindingCold(uint id, float delay)
        => EwExCast(id, 33971u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void Ex6LingeringSparkStart(uint id, float delay)
        => EwExCastStart(id, 33896u, delay);

    private void Ex6LingeringSparkEnd(uint id, float delay)
    {
        EwExCastEnd(id, delay);
        EwExCondition(id + 1u, 1.2f, "LingeringSpark", () => encounter.Ex4ActiveCastCount("LingeringSpark") > 0, "Puddles bait",
            enter: EnterEwEx("LingeringSpark"));
        EwExCondition(id + 2u, 3f, "LingeringSpark", () => encounter.EwExCount("LingeringSpark") > 0, "Puddles resolve",
            exit: ExitEwEx("LingeringSpark"));
    }

    private void Ex6PhasesOfTheBlade(uint id, float delay)
    {
        EwExCast(id, 34523u, delay, 5f, "Front cleave",
            enter: EnterEwEx("PhasesOfTheBladeFront"), exit: ExitEwEx("PhasesOfTheBladeFront"));
        EwExCondition(id + 2u, 3.4f, "PhasesOfTheBladeBack", () => encounter.EwExCount("PhasesOfTheBladeBack") > 0, "Back cleave",
            enter: EnterEwEx("PhasesOfTheBladeBack"), exit: ExitEwEx("PhasesOfTheBladeBack"));
    }

    private void Ex6TerrastormLingeringSpark(uint id, float delay)
    {
        EwExCast(id, 33892u, delay, 3f);
        EwExCondition(id + 0x10u, 1.2f, "Terrastorm", () => encounter.Ex4ActiveCastCount("Terrastorm") > 0,
            enter: EnterEwEx("Terrastorm"));
        Ex6LingeringSparkStart(id + 0x20u, 6f);
        EwExCondition(id + 0x30u, 2f, "Terrastorm", () => encounter.EwExCount("Terrastorm") > 0, "Diagonals",
            exit: ExitEwEx("Terrastorm"));
        Ex6LingeringSparkEnd(id + 0x40u, 1f);
        Ex6PhasesOfTheBlade(id + 0x1000u, 0.3f);
    }

    private void Ex6TerrastormArcticAssault(uint id, float delay)
    {
        EwExCast(id, 33892u, delay, 3f);
        EwExCondition(id + 0x10u, 1.2f, "Terrastorm", () => encounter.Ex4ActiveCastCount("Terrastorm") > 0,
            enter: EnterEwEx("Terrastorm"));
        EwExCastStart(id + 0x20u, 33887u, 2f, enter: EnterEwEx("VoidBlizzard"));
        EwExCastEnd(id + 0x21u, 3f, enter: EnterEwEx("ArcticAssault"));
        EwExCondition(id + 0x22u, 1f, "ArcticAssault", () => encounter.EwExCount("ArcticAssault") > 0, "Half room",
            exit: ExitEwEx("ArcticAssault"));
        EwExCondition(id + 0x30u, 2f, "Terrastorm", () => encounter.EwExCount("Terrastorm") > 0, "Diagonals + Party stacks",
            exit: ExitEwEx("Terrastorm", "VoidBlizzard"));
    }

    private void Ex6GaleSphere1(uint id, float delay)
    {
        EwExCast(id, 33869u, delay, 3f);
        EwExCastStart(id + 0x10u, 33887u, 12.7f, enter: EnterEwEx("GaleSphere"));
        EwExCondition(id + 0x12u, 0.5f, "GaleSphere", () => encounter.Ex6GaleNumCasts >= 1, "Spheres 1");
        EwExCastEnd(id + 0x13u, 2.5f, enter: EnterEwEx("ArcticAssault"));
        EwExCondition(id + 0x14u, 1f, "GaleSphere", () => encounter.Ex6GaleNumCasts >= 2, "Spheres 2 + Half room",
            exit: ExitEwEx("ArcticAssault"));
        EwExCondition(id + 0x20u, 3.5f, "GaleSphere", () => encounter.Ex6GaleNumCasts >= 3, "Spheres 3");
        EwExCondition(id + 0x30u, 3.5f, "GaleSphere", () => encounter.Ex6GaleNumCasts >= 4, "Spheres 4",
            exit: ExitEwEx("GaleSphere"));
        Ex6PhasesOfTheBlade(id + 0x1000u, 0.3f);
    }

    private void Ex6GaleSphere2(uint id, float delay)
    {
        EwExCast(id, 33869u, delay, 3f);
        EwExCastStart(id + 0x10u, 33887u, 12.7f, enter: EnterEwEx("GaleSphere", "VoidAero", "VoidTornado"));
        EwExCondition(id + 0x11u, 0.3f, "VoidAero", () => !encounter.Ex6VoidStacksActive, "Stacks",
            exit: ExitEwEx("VoidAero", "VoidTornado"));
        EwExCondition(id + 0x12u, 0.2f, "GaleSphere", () => encounter.Ex6GaleNumCasts >= 1, "Spheres 1");
        EwExCastEnd(id + 0x13u, 2.5f, enter: EnterEwEx("ArcticAssault"));
        EwExCondition(id + 0x14u, 1f, "GaleSphere", () => encounter.Ex6GaleNumCasts >= 2, "Spheres 2 + Half room",
            exit: ExitEwEx("ArcticAssault"));
        EwExCondition(id + 0x20u, 3.5f, "GaleSphere", () => encounter.Ex6GaleNumCasts >= 3, "Spheres 3",
            enter: EnterEwEx("VoidAero", "VoidTornado"));
        EwExCondition(id + 0x30u, 3.5f, "GaleSphere", () => encounter.Ex6GaleNumCasts >= 4, "Spheres 4",
            exit: ExitEwEx("GaleSphere"));

        EwExCastStart(id + 0x1000u, 34523u, 0.3f);
        EwExCondition(id + 0x1001u, 0.9f, "VoidAero", () => !encounter.Ex6VoidStacksActive, "Stacks",
            enter: EnterEwEx("PhasesOfTheBladeFront"), exit: ExitEwEx("VoidAero", "VoidTornado"));
        EwExCastEnd(id + 0x1002u, 4.1f, "Front cleave", exit: ExitEwEx("PhasesOfTheBladeFront"));
        EwExCondition(id + 0x1003u, 3.4f, "PhasesOfTheBladeBack", () => encounter.EwExCount("PhasesOfTheBladeBack") > 0, "Back cleave",
            enter: EnterEwEx("PhasesOfTheBladeBack"), exit: ExitEwEx("PhasesOfTheBladeBack"));
    }

    private void Ex6VoidMeteor(uint id, float delay)
    {
        EwExCastStart(id, 33965u, delay, enter: EnterEwEx("VoidMeteor"));
        EwExCastEnd(id + 1u, 5f, "Small tankbusters start");
        EwExCondition(id + 0x10u, 4.1f, "VoidMeteor", () => encounter.EwExCount("VoidMeteor") > 0, "Tankbuster hit",
            exit: ExitEwEx("VoidMeteor"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void Ex6BlackFang(uint id, float delay)
    {
        EwExCast(id, 34559u, delay, 5f);
        EwExCast(id + 0x10u, 33905u, 6.2f, 4f);
        EwExCondition(id + 0x20u, 3.8f, "BlackFang", () => encounter.EwExCount("BlackFang") > 0, "Raidwide hit 1",
            enter: EnterEwEx("BlackFang"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x30u, 2.9f, "BlackFang", () => encounter.EwExCount("BlackFang") >= 6, "Raidwide hit 6",
            exit: ExitEwEx("BlackFang"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Ex6BlackFangEnrage(uint id, float delay)
    {
        EwExCast(id, 33977u, delay, 5f);
        EwExCast(id + 0x10u, 33978u, 5.1f, 4f);
        EwExCondition(id + 0x20u, 3.8f, "BlackFang", () => encounter.EwExCount("BlackFang") > 0, "Raidwide x5",
            enter: EnterEwEx("BlackFang"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x30u, 3.1f, "BlackFang", () => encounter.EwExCount("BlackFang") >= 6, "Enrage");
    }

    private void Ex6AzdajasShadow(uint id, float delay)
    {
        EwExCastMulti(id, [33912u, 33913u], delay, 8f, enter: EnterEwEx("AzdajasShadow"));
        EwExCondition(id + 0x10u, 5.2f, "FlamesOfEventide", () => encounter.EwExCount("FlamesOfEventide") >= 1, "Tankbuster 1",
            enter: EnterEwEx("FlamesOfEventide"), hints: ScriptTimelineHint.Tankbuster);
        EwExCondition(id + 0x11u, 3.1f, "FlamesOfEventide", () => encounter.EwExCount("FlamesOfEventide") >= 2, "Tankbuster 2",
            hints: ScriptTimelineHint.Tankbuster);
        EwExCondition(id + 0x12u, 3.1f, "FlamesOfEventide", () => encounter.EwExCount("FlamesOfEventide") >= 3, "Tankbuster 3",
            exit: ExitEwEx("FlamesOfEventide"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void Ex6PhasesOfTheShadow(uint id, float delay)
    {
        EwExCast(id, 34535u, delay, 5f, "Front cleave",
            enter: EnterEwEx("PhasesOfTheShadowFront"), exit: ExitEwEx("PhasesOfTheShadowFront"));
        EwExCondition(id + 2u, 3.4f, "PhasesOfTheShadowBack", () => encounter.EwExCount("PhasesOfTheShadowBack") > 0, "Back cleave",
            enter: EnterEwEx("PhasesOfTheShadowBack", "RisingBeacon", "RisingRing", "BurningShade", "ImmolatingShade"),
            exit: ExitEwEx("PhasesOfTheShadowBack"));
        EwExCondition(id + 0x10u, 1.3f, "RisingBeacon",
            () => encounter.EwExCount("RisingBeacon") + encounter.EwExCount("RisingRing") > 0, "In/out",
            exit: ExitEwEx("RisingBeacon", "RisingRing"));
        EwExCondition(id + 0x20u, 2.7f, "BurningShade", () => !encounter.Ex6ShadeStacksActive, "Spread/stack",
            exit: ExitEwEx("BurningShade", "ImmolatingShade", "AzdajasShadow"));
    }

    private void Ex6DoubleMeteor(uint id, float delay)
    {
        EwExCastStart(id, 33973u, delay, enter: EnterEwEx("DragonsDescent", "DoubleMeteor", "Explosion"));
        EwExCondition(id + 0x10u, 8f, "DragonsDescent", () => encounter.EwExCount("DragonsDescent") > 0, "Knockback",
            exit: ExitEwEx("DragonsDescent"));
        EwExCondition(id + 0x11u, 2.4f, "Explosion", () => encounter.Ex6ExplosionDone, "Towers",
            enter: EnterEwEx("Cauterize"), exit: ExitEwEx("Explosion"));
        EwExCastEnd(id + 0x12u, 0.5f);
        EwExCondition(id + 0x13u, 0.2f, "DoubleMeteor", () => !encounter.Ex6DoubleMeteorActive, "Flares",
            exit: ExitEwEx("DoubleMeteor"));
        EwExCondition(id + 0x20u, 1.5f, "Cauterize", () => encounter.EwExCount("Cauterize") > 0, "Line",
            exit: ExitEwEx("Cauterize"));
    }

    private void Ex6VoidStardustAbyssalQuasarStart(uint id, float delay)
    {
        EwExCast(id, 33956u, delay, 3f);
        EwExCondition(id + 0x10u, 6.3f, "VoidStardust", () => encounter.EwExCount("VoidStardust") > 0, "Exaflares start",
            enter: EnterEwEx("VoidStardust", "AbyssalQuasar"));
        EwExCondition(id + 0x20u, 2.9f, "VoidStardust", () => encounter.EwExCount("VoidStardust") >= 16, "Exaflares end",
            exit: ExitEwEx("VoidStardust"));
    }

    private void Ex6VoidStardust(uint id, float delay)
    {
        Ex6VoidStardustAbyssalQuasarStart(id, delay);
        EwExCastStartMulti(id + 0x100u, [33920u, 33925u], 3f);
        EwExCondition(id + 0x110u, 0.1f, "AbyssalQuasar", () => !encounter.Ex6QuasarActive, "Stack in pairs",
            enter: EnterEwEx("EventideFallTriad"), exit: ExitEwEx("AbyssalQuasar"));
        EwExCastEnd(id + 0x120u, 4.9f, "Triad/fall", exit: ExitEwEx("EventideFallTriad"));
    }

    private void Ex6VoidStardustLingeringSpark(uint id, float delay)
    {
        Ex6VoidStardustAbyssalQuasarStart(id, delay);
        Ex6LingeringSparkStart(id + 0x100u, 1f);
        EwExCondition(id + 0x110u, 2.1f, "AbyssalQuasar", () => !encounter.Ex6QuasarActive, "Stack in pairs",
            exit: ExitEwEx("AbyssalQuasar"));
        Ex6LingeringSparkEnd(id + 0x120u, 0.9f);
        EwExCastMulti(id + 0x200u, [33920u, 33925u], 0.1f, 5f, "Triad/fall",
            enter: EnterEwEx("EventideFallTriad"), exit: ExitEwEx("EventideFallTriad"));
    }

    // ========================== Ex7Zeromus ==========================
    private void BuildEx7Zeromus()
    {
        uint id = 0;
        if (encounter.EndwalkerExtremePhase == 0)
        {
            Ex7AbyssalNoxEchoesSableThread(id, 6.2f, false);
            Ex7DarkMatter(id + 0x10000u, 7.4f);
            Ex7VisceralWhirl(id + 0x20000u, 5.3f);
            Ex7Flare(id + 0x30000u, 7.1f);
            Ex7VoidBioVisceralWhirl(id + 0x40000u, 5.1f);
            Ex7BigBang(id + 0x50000u, 5.1f);
            Ex7VoidMeteor(id + 0x60000u, 10.2f);
            Ex7VisceralWhirlChainsBombs(id + 0x70000u, 4.4f);
            Ex7DarkMatterForkedLightningDarkBeckons(id + 0x80000u, 2.4f);
            Ex7BlackHole(id + 0x90000u, 5.3f);
            Ex7BigCrunch(id + 0xA0000u, 4.5f);
            Ex7AbyssalNoxEchoesSableThread(id + 0xB0000u, 10.3f, true);
            Ex7SparklingBrandingFlare(id + 0xC0000u, 7.5f);
            Ex7VoidBioVisceralWhirl(id + 0xD0000u, 3.9f);
            Ex7DarkMatter(id + 0xE0000u, 7.1f);
            Ex7SparklingBrandingFlare(id + 0xF0000u, 5.2f);
            Ex7AbyssalNoxEchoesSableThread(id + 0x100000u, 13.9f, true);
            Ex7SparklingBrandingFlare(id + 0x110000u, 7.5f);
            Ex7VoidBioVisceralWhirl(id + 0x120000u, 3.9f);
            Ex7DarkMatter(id + 0x130000u, 7.1f);
            Ex7SparklingBrandingFlare(id + 0x140000u, 5.2f);
            Ex7AbyssalNoxEchoesEnrage(id + 0x150000u, 13.9f);
            Add(0xFF0000u, 100f, "???", () => false);
            return;
        }
        if (encounter.EndwalkerExtremePhase == 1)
        {
            Ex7RendTheRift(id, 0f);
            Ex7DimensionalSurgeNostalgia(id + 0x10000u, 8.2f);
            Ex7FlowOfTheAbyss(id + 0x20000u, 7.4f, false);
            Ex7FlowOfTheAbyss(id + 0x30000u, 10.7f, true);
            Ex7DimensionalSurgeNostalgia(id + 0x40000u, 7.7f);
            Ex7FlowOfTheAbyss(id + 0x50000u, 7.4f, true);
            Ex7FlowOfTheAbyss(id + 0x60000u, 10.7f, true);
            Ex7DimensionalSurgeNostalgia(id + 0x70000u, 7.7f);
            Ex7FlowOfTheAbyss(id + 0x80000u, 7.4f, true);
            Ex7FlowOfTheAbyss(id + 0x90000u, 10.7f, true);
            Ex7DimensionalSurgeNostalgia(id + 0xA0000u, 7.7f);
            Ex7FlowOfTheAbyss(id + 0xB0000u, 7.4f, true);
            Ex7FlowOfTheAbyss(id + 0xC0000u, 10.7f, true);
            Ex7DimensionalSurgeNostalgia(id + 0xD0000u, 7.7f);
            Ex7FlowOfTheAbyss(id + 0xE0000u, 7.4f, true);
            Ex7FlowOfTheAbyss(id + 0xF0000u, 10.7f, true);
            Add(0xFF0000u, 10f, "???", () => false);
            return;
        }
        EwExCast(id, 35870u, 5f, 10f, "Enrage", enter: EnterEwEx("BigBangPuddle", "BigBangSpread"));
        Add(0xFF0000u, 100f, "???", () => false);
    }

    private void Ex7AbyssalNoxEchoesSableThread(uint id, float delay, bool second)
    {
        EwExCast(id, 35647u, delay, 5f);
        EwExCondition(id + 0x1000u, 0.1f, "AbyssalEchoes", () => encounter.Ex7EchoesCasterCount > 0,
            enter: () => { encounter.ActivateEwExRule("AbyssalEchoes"); encounter.SetEx7EchoesMaxCasts(0); });
        EwExCondition(id + 0x1010u, 5f, "AbyssalEchoes", () => encounter.Ex7EchoesCasterCount > 5, "1 hp");
        EwExCondition(id + 0x1020u, 11f, "AbyssalEchoes", () => encounter.EwExCount("AbyssalEchoes") > 0, "Circles 1",
            enter: () => encounter.SetEx7EchoesMaxCasts(5));
        EwExCondition(id + 0x1030u, 5f, "AbyssalEchoes", () => encounter.Ex7EchoesCasterCount == 0, "Circles 2",
            enter: EnterEwEx("SableThread"), exit: ExitEwEx("AbyssalEchoes"));

        EwExCast(id + 0x2000u, 35640u, second ? 0f : 5.1f, 5f);
        EwExCondition(id + 0x2010u, 0.7f, "SableThread", () => encounter.EwExCount("SableThread") > 0, "Wild charge start");
        EwExCondition(id + 0x2020u, second ? 8.9f : 7.5f, "SableThread", () => encounter.EwExCount("SableThread") >= (second ? 7 : 6),
            "Wild charge resolve", exit: ExitEwEx("SableThread"));
    }

    private void Ex7AbyssalNoxEchoesEnrage(uint id, float delay)
    {
        EwExCast(id, 35647u, delay, 5f);
        EwExCondition(id + 0x1000u, 0.1f, "AbyssalEchoes", () => encounter.Ex7EchoesCasterCount > 0,
            enter: () => { encounter.ActivateEwExRule("AbyssalEchoes"); encounter.SetEx7EchoesMaxCasts(0); });
        EwExCondition(id + 0x1010u, 5f, "AbyssalEchoes", () => encounter.Ex7EchoesCasterCount > 5, "1 hp");
        EwExCondition(id + 0x1020u, 11f, "AbyssalEchoes", () => encounter.EwExCount("AbyssalEchoes") > 0, "Circles 1",
            enter: () => encounter.SetEx7EchoesMaxCasts(5));
        EwExCondition(id + 0x1030u, 5f, "AbyssalEchoes", () => encounter.Ex7EchoesCasterCount == 0, "Circles 2",
            exit: ExitEwEx("AbyssalEchoes"));
        EwExCast(id + 0x2000u, 35870u, 5f, 10f, "Enrage", enter: EnterEwEx("BigBangPuddle", "BigBangSpread"));
    }

    private void Ex7DarkMatterCast(uint id, float delay, bool withStackSpread)
    {
        EwExCastStart(id, 35715u, delay,
            enter: withStackSpread ? EnterEwEx("DarkMatter", "ForkedLightningDarkBeckons") : EnterEwEx("DarkMatter"));
        EwExCastEnd(id + 1u, 4f);
    }

    private void Ex7DarkMatterResolve(uint id, float delay)
    {
        EwExCondition(id, delay, "DarkMatter", () => encounter.Ex7DarkMatterMinRem <= 2, "Tankbuster 1", hints: ScriptTimelineHint.Tankbuster);
        EwExCondition(id + 1u, 1.6f, "DarkMatter", () => encounter.Ex7DarkMatterMinRem <= 1, "Tankbuster 2", hints: ScriptTimelineHint.Tankbuster);
        EwExCondition(id + 2u, 1.6f, "DarkMatter", () => encounter.Ex7DarkMatterMinRem <= 0, "Tankbuster 3",
            exit: ExitEwEx("DarkMatter"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void Ex7DarkMatter(uint id, float delay)
    {
        Ex7DarkMatterCast(id, delay, false);
        Ex7DarkMatterResolve(id + 0x10u, 0.8f);
    }

    private void Ex7DarkMatterForkedLightningDarkBeckons(uint id, float delay)
    {
        Ex7DarkMatterCast(id, delay, true);
        EwExCondition(id + 0x10u, 0.6f, "ForkedLightningDarkBeckons", () => !encounter.Ex7ForkedActive, "Stack/spread",
            exit: ExitEwEx("ForkedLightningDarkBeckons"));
        Ex7DarkMatterResolve(id + 0x20u, 0.2f);
    }

    private void Ex7VisceralWhirl(uint id, float delay, Action? extraExit = null)
    {
        EwExCastMulti(id, [35651u, 35654u], delay, 8f, enter: EnterEwEx("VisceralWhirl"));
        EwExCondition(id + 2u, 0.8f, "VisceralWhirl", () => !encounter.Ex7VisceralActive, "Lines", exit: ExitEwEx("VisceralWhirl"));
        EwExCondition(id + 0x10u, 0.3f, "MiasmicBlast", () => encounter.Ex4ActiveCastCount("MiasmicBlast") > 0, enter: EnterEwEx("MiasmicBlast"));
        EwExCondition(id + 0x11u, 8f, "MiasmicBlast", () => encounter.EwExCount("MiasmicBlast") > 0, "Crosses",
            exit: CombineEwEx(ExitEwEx("MiasmicBlast"), extraExit));
    }

    private void Ex7VoidBioVisceralWhirl(uint id, float delay)
    {
        EwExCast(id, 35686u, delay, 5f, "Bubbles spawn", enter: EnterEwEx("VoidBio"));
        Ex7VisceralWhirl(id + 0x100u, 6.1f, ExitEwEx("VoidBio"));
    }

    private void Ex7VisceralWhirlChainsBombs(uint id, float delay)
    {
        EwExCastStartMulti(id, [35651u, 35654u], delay);
        EwExCondition(id + 1u, 1.9f, "BondsOfDarkness", () => encounter.Ex7BondCount > 0, "Chains appear",
            enter: EnterEwEx("VisceralWhirl", "BondsOfDarkness"));
        EwExCastEnd(id + 3u, 6f, "Stay still", exit: ExitEwEx("BondsOfDarkness"));
        EwExCondition(id + 5u, 0.8f, "VisceralWhirl", () => !encounter.Ex7VisceralActive, "Lines", exit: ExitEwEx("VisceralWhirl"));

        EwExCondition(id + 0x10u, 0.3f, "MiasmicBlast", () => encounter.Ex4ActiveCastCount("MiasmicBlast") > 0, enter: EnterEwEx("MiasmicBlast"));
        EwExCondition(id + 0x12u, 8f, "MiasmicBlast", () => encounter.EwExCount("MiasmicBlast") > 0, "Crosses", exit: ExitEwEx("MiasmicBlast"));
        EwExCondition(id + 0x20u, 3.5f, "DarkDivides", () => !encounter.Ex7DarkDividesActive, "Spread",
            enter: EnterEwEx("DarkDivides"), exit: ExitEwEx("DarkDivides"));
    }

    private void Ex7Flare(uint id, float delay)
    {
        EwExCast(id, 35677u, delay, 7f, enter: EnterEwEx("FlareTowers"));
        EwExCondition(id + 2u, 1f, "FlareTowers", () => encounter.EwExCount("FlareTowers") > 0, "Towers",
            enter: EnterEwEx("FlareScald"), exit: ExitEwEx("FlareTowers"));

        EwExCondition(id + 0x10u, 2.1f, "ProminenceSpine", () => encounter.Ex4ActiveCastCount("ProminenceSpine") > 0, "AOEs at towers",
            enter: EnterEwEx("ProminenceSpine"));
        EwExCondition(id + 0x20u, 5f, "ProminenceSpine", () => encounter.EwExCount("ProminenceSpine") > 0, "Lines",
            exit: ExitEwEx("FlareScald", "ProminenceSpine"));
    }

    private void Ex7SparklingBrandingFlare(uint id, float delay)
    {
        EwExCastMulti(id, [35678u, 35679u], delay, 7f, enter: EnterEwEx("FlareTowers"));
        EwExCondition(id + 2u, 1f, "FlareTowers", () => encounter.EwExCount("FlareTowers") > 0, "Towers",
            enter: EnterEwEx("FlareScald"), exit: ExitEwEx("FlareTowers"));

        EwExCastStart(id + 0x10u, 36136u, 1.1f, enter: EnterEwEx("SparklingBrandingFlare", "Nox"));
        EwExCondition(id + 0x11u, 1f, "ProminenceSpine", () => encounter.Ex4ActiveCastCount("ProminenceSpine") > 0, "AOEs at towers",
            enter: EnterEwEx("ProminenceSpine"));
        EwExCastEnd(id + 0x12u, 3f);

        EwExCondition(id + 0x20u, 2f, "ProminenceSpine", () => encounter.EwExCount("ProminenceSpine") > 0, "Stack/spread + Lines",
            exit: ExitEwEx("SparklingBrandingFlare", "FlareScald", "ProminenceSpine"));

        EwExCondition(id + 0x30u, 4f, "Nox", () => encounter.EwExCount("Nox") > 0, "Chaser start");
        EwExCondition(id + 0x40u, 6.3f, "Nox", () => encounter.Ex7NoxChaserCount == 0, "Chaser resolve", exit: ExitEwEx("Nox"));
    }

    private void Ex7BigBang(uint id, float delay)
        => EwExCast(id, 35660u, delay, 10f, "Raidwide",
            enter: EnterEwEx("BigBangPuddle", "BigBangSpread"),
            exit: ExitEwEx("BigBangPuddle", "BigBangSpread"),
            hints: ScriptTimelineHint.Raidwide);

    private void Ex7BigCrunch(uint id, float delay)
        => EwExCast(id, 35661u, delay, 10f, "Raidwide",
            enter: EnterEwEx("BigCrunchPuddle", "BigCrunchSpread"),
            exit: ExitEwEx("BigCrunchPuddle", "BigCrunchSpread"),
            hints: ScriptTimelineHint.Raidwide);

    private void Ex7VoidMeteor(uint id, float delay)
    {
        EwExCast(id, 35671u, delay, 4.8f, enter: EnterEwEx("MeteorImpactProximity"));
        EwExCondition(id + 2u, 1.2f, "MeteorImpactProximity", () => encounter.EwExCount("MeteorImpactProximity") > 0, "Proximity",
            enter: EnterEwEx("MeteorImpactCharge"), exit: ExitEwEx("MeteorImpactProximity"));
        EwExCast(id + 0x10u, 35670u, 0.9f, 11f);
        EwExCondition(id + 0x20u, 2.7f, "MeteorImpactCharge", () => encounter.EwExCount("MeteorImpactCharge") >= 4, "Charges 1");
        EwExCondition(id + 0x30u, 7f, "MeteorImpactCharge", () => encounter.EwExCount("MeteorImpactCharge") >= 8, "Charges 2",
            exit: ExitEwEx("MeteorImpactCharge"));
        EwExCondition(id + 0x40u, 2.1f, "MeteorImpactExplosion", () => encounter.Ex4ActiveCastCount("MeteorImpactExplosion") > 0,
            enter: EnterEwEx("MeteorImpactExplosion"));
        EwExCondition(id + 0x41u, 5f, "MeteorImpactExplosion", () => encounter.EwExCount("MeteorImpactExplosion") > 0, "Explosions",
            exit: ExitEwEx("MeteorImpactExplosion"));
    }

    private void Ex7BlackHole(uint id, float delay)
    {
        EwExCast(id, 35689u, delay, 5f);
        EwExCondition(id + 2u, 0.8f, "BlackHole", () => encounter.Ex7BlackHoleHasBaiter, enter: EnterEwEx("BlackHole"));
        EwExCastStartMulti(id + 0x10u, [35644u, 35645u], 1.4f);
        EwExCondition(id + 0x11u, 7.9f, "BlackHole", () => encounter.Ex7BlackHoleHasVoidzone, "Black hole bait",
            enter: EnterEwEx("FracturedEventide"));
        EwExCastEnd(id + 0x12u, 2.1f);
        EwExCondition(id + 0x13u, 0.5f, "FracturedEventide", () => encounter.EwExCount("FracturedEventide") > 0, "Laser start");
        EwExCondition(id + 0x20u, 9.2f, "FracturedEventide", () => encounter.EwExCount("FracturedEventide") > 20, "Laser end",
            exit: ExitEwEx("FracturedEventide"));
        EwExCondition(id + 0x30u, 4.1f, "BlackHole", () => !encounter.Ex7BlackHoleHasVoidzone, "Black hole resolve",
            exit: ExitEwEx("BlackHole"));
    }

    private void Ex7RendTheRift(uint id, float delay)
        => EwExCast(id, 35853u, delay, 6f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void Ex7DimensionalSurgeNostalgia(uint id, float delay)
    {
        EwExCondition(id, delay, "NostalgiaDimensionalSurge", () => encounter.Ex4ActiveCastCount("NostalgiaDimensionalSurge") > 0,
            enter: EnterEwEx("NostalgiaDimensionalSurge"));
        Add(id + 0x10u, 4f, "First puddles", () => encounter.Primary?.Actor.Cast != null,
            actions: [35691u], hints: ScriptTimelineHint.BossCastStart);
        EwExCondition(id + 0x20u, 4f, "NostalgiaDimensionalSurge", () => encounter.Ex4ActiveCastCount("NostalgiaDimensionalSurge") == 0,
            "Last puddles", exit: ExitEwEx("NostalgiaDimensionalSurge"));
        EwExCastEnd(id + 0x30u, 1f);
        EwExCondition(id + 0x40u, 0.8f, "Nostalgia", () => encounter.EwExCount("Nostalgia") >= 1, "Raidwides start",
            enter: EnterEwEx("Nostalgia"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x41u, 1f, "Nostalgia", () => encounter.EwExCount("Nostalgia") >= 2, hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x42u, 1f, "Nostalgia", () => encounter.EwExCount("Nostalgia") >= 3, hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x43u, 1f, "Nostalgia", () => encounter.EwExCount("Nostalgia") >= 4, hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x44u, 2f, "Nostalgia", () => encounter.EwExCount("Nostalgia") >= 5, hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x45u, 1f, "Nostalgia", () => encounter.EwExCount("Nostalgia") >= 6, hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x46u, 3f, "Nostalgia", () => encounter.EwExCount("Nostalgia") >= 7, "Raidwides end",
            exit: ExitEwEx("Nostalgia"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Ex7FlowOfTheAbyss(uint id, float delay, bool withPuddles)
    {
        EwExCastStart(id, 36090u, delay, enter: withPuddles ? EnterEwEx("NostalgiaDimensionalSurge") : null);
        EwExCondition(id + 1u, 3.1f, "FlowOfTheAbyssSpreadStack", () => encounter.Ex7FlowSpreadStackActive,
            enter: EnterEwEx("FlowOfTheAbyssDimensionalSurge", "FlowOfTheAbyssSpreadStack"),
            exit: withPuddles ? ExitEwEx("NostalgiaDimensionalSurge") : null);
        EwExCastEnd(id + 2u, 3.9f);
        EwExCondition(id + 3u, 1.1f, "FlowOfTheAbyssSpreadStack", () => !encounter.Ex7FlowSpreadStackActive, "Spread/stack/pairs",
            enter: EnterEwEx("FlowOfTheAbyssAkhRhai"), exit: ExitEwEx("FlowOfTheAbyssSpreadStack"));
        EwExCondition(id + 4u, 0.9f, "FlowOfTheAbyssDimensionalSurge", () => encounter.EwExCount("FlowOfTheAbyssDimensionalSurge") > 0,
            "Line", exit: ExitEwEx("FlowOfTheAbyssDimensionalSurge"));

        EwExCast(id + 0x10u, 35704u, 4.2f, 7f,
            enter: EnterEwEx("ChasmicNails", "FlowOfTheAbyssDimensionalSurge", "NostalgiaDimensionalSurge"),
            exit: ExitEwEx("FlowOfTheAbyssAkhRhai"));
        EwExCondition(id + 0x20u, 0.7f, "ChasmicNails", () => encounter.EwExCount("ChasmicNails") >= 1, "Pizza start");
        EwExCondition(id + 0x21u, 0.3f, "NostalgiaDimensionalSurge", () => encounter.EwExCount("NostalgiaDimensionalSurge") > 0, "Puddles",
            exit: ExitEwEx("NostalgiaDimensionalSurge"));
        EwExCondition(id + 0x22u, 0.4f, "ChasmicNails", () => encounter.EwExCount("ChasmicNails") >= 2);
        EwExCondition(id + 0x23u, 0.6f, "FlowOfTheAbyssDimensionalSurge", () => encounter.EwExCount("FlowOfTheAbyssDimensionalSurge") > 0,
            "Line", exit: ExitEwEx("FlowOfTheAbyssDimensionalSurge"));
        EwExCondition(id + 0x24u, 0.1f, "ChasmicNails", () => encounter.EwExCount("ChasmicNails") >= 3);
        EwExCondition(id + 0x25u, 0.7f, "ChasmicNails", () => encounter.EwExCount("ChasmicNails") >= 4);
        EwExCondition(id + 0x26u, 0.7f, "ChasmicNails", () => encounter.EwExCount("ChasmicNails") >= 5, "Pizza resolve",
            exit: ExitEwEx("ChasmicNails"));
    }
}
