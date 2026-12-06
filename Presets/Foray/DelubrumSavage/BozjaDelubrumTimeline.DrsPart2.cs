using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterDrsPart2(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.ActivateDrsPart2Rule(name);
    };

    private Action ExitDrsPart2(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.DeactivateDrsPart2Rule(name);
    };

    private Action CombineActions(Action? a, Action? b)
        => a == null ? (b ?? (() => { })) : b == null ? a : () => { a(); b(); };

    private void Drs2Condition(uint id, float expected, string component, Func<bool> ready,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, float maxOverdue = 1f)
        => Add(id, expected, name, () => !encounter.DrsPart2Has(component) || ready(), true,
            enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);

    private void Drs2ActorCast(uint id, Func<BozjaActor?> actor, uint[] actions, float delay, float duration,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        Add(id, delay, "", () => actor() is { Destroyed: false, Cast: not null },
            actions: actions, hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1u, duration, name, () => actor() is not { Destroyed: false, Cast: not null },
            enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void Drs2ActorCastStart(uint id, Func<BozjaActor?> actor, uint[] actions, float delay,
        Action? enter = null, Action? exit = null, string name = "")
        => Add(id, delay, name, () => actor() is { Destroyed: false, Cast: not null },
            actions: actions, enter: enter, exit: exit, hints: ScriptTimelineHint.BossCastStart);

    private void Drs2ActorCastEnd(uint id, Func<BozjaActor?> actor, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, duration, name, () => actor() is not { Destroyed: false, Cast: not null },
            enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);

    private void Drs2Targetable(uint id, Func<BozjaActor?> actor, bool targetable, float delay, string name = "",
        Action? enter = null, Action? exit = null)
        => Add(id, delay, name, () => actor()?.Actor.Targetable == targetable,
            enter: enter, exit: exit,
            hints: targetable ? ScriptTimelineHint.DowntimeEnd : ScriptTimelineHint.DowntimeStart);

    // ========================== DRS4 QueensGuard ==========================
    private BozjaActor? Drs4Knight() => encounter.Drs4Knight();
    private BozjaActor? Drs4Warrior() => encounter.Drs4Warrior();
    private BozjaActor? Drs4Soldier() => encounter.Drs4Soldier();
    private BozjaActor? Drs4Gunner() => encounter.Drs4Gunner();

    private void BuildDrs4()
    {
        if (encounter.DrsPart2Phase == 0)
        {
            encounter.ActivateDrsPart2Rule("ArenaChange");
            Add(0u, 100f, "Raidwides until 80%", () => false);
        }
        else if (encounter.DrsPart2Phase == 1)
        {
            encounter.ActivateDrsPart2Rule("SpellforgeSteelstingHint");
            Drs2Targetable(0u, Drs4Knight, true, 3.3f, "Warrior + Knight appear");
            Drs4Phase1Repeat(0x100000u, 8.1f);
            Drs4Phase1Repeat(0x200000u, 8.1f);
            Add(0xFF0000u, 100f, "???", () => false);
        }
        else if (encounter.DrsPart2Phase == 2)
        {
            Drs2Targetable(0u, Drs4Soldier, true, 3.3f, "Soldier + Gunner appear");
            Drs4P2FoolsGambit(0x10000u, 8.2f);
            Drs4P2RapidSever(0x20000u, 5.6f);
            Drs4P2BloodAndBone(0x30000u, 4.2f);
            Drs4P2GunTurret(0x40000u, 10.2f);
            Drs4P2DoubleGambit(0x50000u, 10.3f);
            Drs4P2BloodAndBone(0x60000u, 5.7f);
            Drs4P2RapidSever(0x70000u, 4.1f);
            Drs4P2AutomaticTurret(0x80000u, 10.2f);
            Drs4P2BloodAndBone(0x90000u, 5.1f);
            Drs4P2RapidSever(0xA0000u, 4.1f);
            Add(0xB0000u, 15f, "Enrage", () => false);
        }
        else
        {
            encounter.ActivateDrsPart2Rule("CoatOfArms");
            Drs2ActorCast(0u, Drs4Knight, [22558u], 3.4f, 5f);
            Add(0x10u, 1.2f, "Wards + spheres 1", () => encounter.Drs4WardsActiveCount > 0, true);
            Drs2Condition(0x20u, 9.0f, "CoatOfArms", () => encounter.Drs4CoatOfArmsActive, "Shields 1",
                enter: EnterDrsPart2("Fracture"));
            Drs2Condition(0x21u, 0.9f, "Fracture", () => encounter.DrsPart2Count("Fracture") > 0, "Reflect 1",
                exit: ExitDrsPart2("Fracture"));
            Drs2Condition(0x22u, 12.1f, "CoatOfArms", () => !encounter.Drs4CoatOfArmsActive);

            Drs2Condition(0x30u, 4.1f, "CoatOfArms", () => encounter.Drs4CoatOfArmsActive, "Shields 2");
            Drs2Condition(0x31u, 13f, "CoatOfArms", () => !encounter.Drs4CoatOfArmsActive,
                enter: EnterDrsPart2("Fracture"));
            Drs2Condition(0x32u, 0.8f, "Fracture", () => encounter.DrsPart2Count("Fracture") > 0, "Reflect 2",
                exit: ExitDrsPart2("Fracture"));

            Drs2Condition(0x40u, 3.3f, "CoatOfArms", () => encounter.Drs4CoatOfArmsActive, "Shields 3");
            Drs2Condition(0x41u, 13f, "CoatOfArms", () => !encounter.Drs4CoatOfArmsActive);

            Drs2Condition(0x50u, 4.1f, "CoatOfArms", () => encounter.Drs4CoatOfArmsActive, "Shields 4");
            Add(0x60u, 11.5f, "Enrage", () => false);
        }
    }

    private void Drs4Phase1Repeat(uint id, float delay)
    {
        Drs2Condition(id, delay, "SpellforgeSteelstingHint", () => encounter.Drs4SpellforgeHint.Length > 0, "Spellforge/steelsting");
        Drs4P1OptimalOffensiveAboveBoard(id + 0x10000u, 9.1f);
        Drs4P1WindsOfWeightOptimalPlay(id + 0x20000u, 10.3f);
        Drs4P1RapidSever(id + 0x30000u, 4.2f);
    }

    private void Drs4P1BloodAndBone(uint id, float delay)
    {
        Add(id, delay, "", () => Drs4Knight()?.Cast?.ActionId == 22561u || Drs4Warrior()?.Cast?.ActionId == 22577u);
        Add(id + 1u, 5f, "Raidwide", () => Drs4Knight()?.Cast == null && Drs4Warrior()?.Cast == null, hints: ScriptTimelineHint.Raidwide);
    }

    private void Drs4P1RapidSever(uint id, float delay)
    {
        Add(id, delay, "", () => Drs4Knight()?.Cast?.ActionId == 22562u || Drs4Warrior()?.Cast?.ActionId == 22578u);
        Add(id + 1u, 5f, "Tankbuster", () => Drs4Knight()?.Cast == null && Drs4Warrior()?.Cast == null, hints: ScriptTimelineHint.Tankbuster);
    }

    private void Drs4P1OptimalOffensiveAboveBoard(uint id, float delay)
    {
        Drs2ActorCast(id, Drs4Knight, [22547u], delay, 5f);
        Drs2ActorCastStart(id + 0x10u, Drs4Knight, [22548u, 22549u], 3.2f);
        Drs2ActorCastStart(id + 0x11u, Drs4Warrior, [23294u], 1f);
        Drs2ActorCastEnd(id + 0x12u, Drs4Knight, 2f);
        Drs2ActorCastEnd(id + 0x13u, Drs4Warrior, 1f);

        Drs2ActorCastStart(id + 0x20u, Drs4Warrior, [22569u], 3.2f);
        Drs2Targetable(id + 0x21u, Drs4Knight, false, 3f, "Knight disappear");
        Drs2ActorCastEnd(id + 0x22u, Drs4Warrior, 1f);

        Drs2ActorCastStart(id + 0x30u, Drs4Knight, [22553u, 22554u], 2.3f);
        Drs2ActorCastStart(id + 0x31u, Drs4Warrior, [22566u], 2.9f,
            enter: EnterDrsPart2("OptimalOffensiveSword", "OptimalOffensiveShield", "OptimalOffensiveShieldKnockback", "UnluckyLot", "AboveBoard"));
        Drs2ActorCastEnd(id + 0x32u, Drs4Knight, 4.1f, "Charge",
            exit: ExitDrsPart2("OptimalOffensiveSword", "OptimalOffensiveShield", "OptimalOffensiveShieldKnockback"));
        Drs2ActorCastEnd(id + 0x33u, Drs4Warrior, 1.9f);

        Drs2Condition(id + 0x40u, 0.9f, "AboveBoard", () => encounter.DrsPart2AboveBoardState == 1, "Throw up",
            exit: ExitDrsPart2("UnluckyLot"));
        Drs2Condition(id + 0x50u, 2.1f, "AboveBoard", () => encounter.DrsPart2AboveBoardState == 2, "Bombs 1");
        Drs2Targetable(id + 0x60u, Drs4Knight, true, 1.4f, "Knight reappear");
        Drs2Condition(id + 0x70u, 2.8f, "AboveBoard", () => encounter.DrsPart2AboveBoardState == 3, "Bombs 2",
            exit: ExitDrsPart2("AboveBoard"));

        Drs2ActorCast(id + 0x1000u, Drs4Warrior, [22573u], 5.0f, 4f, "Damage up");
        Drs4P1BloodAndBone(id + 0x1010u, 3.1f);
    }

    private void Drs4P1WindsOfWeightOptimalPlay(uint id, float delay)
    {
        Drs2ActorCast(id, Drs4Warrior, [22565u], delay, 5f);
        Drs2ActorCast(id + 0x10u, Drs4Warrior, [22569u], 3.2f, 4f);

        Drs2ActorCastStart(id + 0x20u, Drs4Warrior, [22570u], 3.2f);
        Drs2ActorCastStart(id + 0x21u, Drs4Knight, [22548u, 22549u], 1.9f, enter: EnterDrsPart2("WindsOfWeight"));
        Drs2ActorCastEnd(id + 0x22u, Drs4Knight, 3f);
        Drs2ActorCastEnd(id + 0x23u, Drs4Warrior, 1.1f, "Wind/gravity", exit: ExitDrsPart2("WindsOfWeight"));

        Drs2ActorCastStart(id + 0x30u, Drs4Knight, [22550u, 22551u], 2.1f);
        Drs2ActorCastStart(id + 0x31u, Drs4Warrior, [22573u], 3f,
            enter: EnterDrsPart2("OptimalPlaySword", "OptimalPlayShield", "OptimalPlayCone"));
        Drs2ActorCastEnd(id + 0x32u, Drs4Knight, 2f, "Cone + circle/donut",
            exit: ExitDrsPart2("OptimalPlaySword", "OptimalPlayShield", "OptimalPlayCone"));
        Drs2ActorCastEnd(id + 0x33u, Drs4Warrior, 2f, "Damage up");
        Drs4P1BloodAndBone(id + 0x40u, 3.2f);
    }

    private void Drs4P2BloodAndBone(uint id, float delay, string startName = "")
    {
        Add(id, delay, startName, () => Drs4Soldier()?.Cast?.ActionId == 22593u || Drs4Gunner()?.Cast?.ActionId == 22612u);
        Add(id + 1u, 5f, "Raidwide", () => Drs4Soldier()?.Cast == null && Drs4Gunner()?.Cast == null, hints: ScriptTimelineHint.Raidwide);
    }

    private void Drs4P2RapidSever(uint id, float delay)
    {
        Add(id, delay, "", () => Drs4Soldier()?.Cast?.ActionId == 22594u || Drs4Gunner()?.Cast?.ActionId == 22613u);
        Add(id + 1u, 5f, "Tankbuster", () => Drs4Soldier()?.Cast == null && Drs4Gunner()?.Cast == null, hints: ScriptTimelineHint.Tankbuster);
    }

    private void Drs4P2FoolsGambit(uint id, float delay)
    {
        Drs2ActorCast(id, Drs4Soldier, [22580u], delay, 5f);
        Drs2ActorCast(id + 0x10u, Drs4Soldier, [22587u], 3.2f, 3f);

        Drs2ActorCastStart(id + 0x20u, Drs4Soldier, [22588u], 3.2f);
        Drs2ActorCastStart(id + 0x21u, Drs4Gunner, [22602u], 5.8f);
        Drs2ActorCastEnd(id + 0x22u, Drs4Soldier, 0.2f);
        Drs2ActorCastEnd(id + 0x23u, Drs4Gunner, 2.8f);

        Drs2ActorCast(id + 0x30u, Drs4Gunner, [22603u], 3.2f, 3f);

        Drs2ActorCastStart(id + 0x40u, Drs4Gunner, [22604u], 3.1f, enter: EnterDrsPart2("GreatBallOfFire"));
        Drs2Condition(id + 0x50u, 3.5f, "GreatBallOfFire", () => encounter.DrsPart2Count("GreatBallOfFire") > 0, "Flames",
            enter: EnterDrsPart2("QueensShotUnseen"), exit: ExitDrsPart2("GreatBallOfFire"));
        Drs2ActorCastEnd(id + 0x60u, Drs4Gunner, 3.5f, "Face gunner", exit: ExitDrsPart2("QueensShotUnseen"));

        Drs2Condition(id + 0x70u, 3.5f, "TurretsTourUnseen", () => encounter.DrsPart2Count("TurretsTourUnseen") > 0, "Face turret",
            enter: EnterDrsPart2("TurretsTourUnseen"), exit: ExitDrsPart2("TurretsTourUnseen"));
    }

    private void Drs4P2GunTurret(uint id, float delay)
    {
        Drs2ActorCast(id, Drs4Gunner, [22596u], delay, 5f);
        Drs2ActorCast(id + 0x10u, Drs4Gunner, [22607u], 3.2f, 3f);
        Add(id + 0x20u, 1.3f, "Spawn turrets", () => encounter.Drs4GunTurretsTargetable());
        Drs2ActorCast(id + 0x30u, Drs4Gunner, [22611u], 1.9f, 4f);
        Drs4P2BloodAndBone(id + 0x40u, 6.9f, "Turret tankbusters");
        Drs2ActorCast(id + 0x50u, Drs4Soldier, [22591u, 22592u], 11.2f, 6f, "Move/stay",
            enter: EnterDrsPart2("FieryPortent", "IcyPortent"),
            exit: ExitDrsPart2("FieryPortent", "IcyPortent"));
    }

    private void Drs4P2DoubleGambit(uint id, float delay)
    {
        Drs2ActorCast(id, Drs4Soldier, [22580u], delay, 5f);
        Drs2ActorCast(id + 0x10u, Drs4Soldier, [22583u], 3.2f, 3f);

        Drs2ActorCastStart(id + 0x20u, Drs4Soldier, [23407u], 3.2f);
        Drs2ActorCastStart(id + 0x21u, Drs4Gunner, [22602u], 1.8f);
        Drs2ActorCastEnd(id + 0x22u, Drs4Gunner, 3f);
        Drs2ActorCastEnd(id + 0x23u, Drs4Soldier, 0.2f);

        Drs2ActorCast(id + 0x30u, Drs4Gunner, [22603u], 3.0f, 3f);

        Drs2ActorCast(id + 0x40u, Drs4Gunner, [22604u], 3.1f, 7f, "Face gunner",
            enter: EnterDrsPart2("QueensShotUnseen", "PawnOff"),
            exit: ExitDrsPart2("QueensShotUnseen"));

        Drs2Condition(id + 0x50u, 3.5f, "TurretsTourUnseen", () => encounter.DrsPart2Count("TurretsTourUnseen") > 0, "Face turret",
            enter: EnterDrsPart2("TurretsTourUnseen"),
            exit: ExitDrsPart2("TurretsTourUnseen", "PawnOff"));
    }

    private void Drs4P2AutomaticTurret(uint id, float delay)
    {
        Drs2ActorCast(id, Drs4Gunner, [22596u], delay, 5f);
        Drs2ActorCast(id + 0x10u, Drs4Gunner, [22597u], 3.2f, 3f);
        Drs2ActorCast(id + 0x20u, Drs4Gunner, [22598u], 3.2f, 5f, "Turrets start",
            enter: EnterDrsPart2("TurretsTour"));
        Drs2ActorCastStart(id + 0x30u, Drs4Soldier, [22591u, 22592u], 0.9f);
        Drs2Condition(id + 0x31u, 0.8f, "TurretsTour", () => encounter.DrsPart2Count("TurretsTour") >= 4, "Turrets resolve",
            enter: EnterDrsPart2("FieryPortent", "IcyPortent"),
            exit: ExitDrsPart2("TurretsTour"));
        Drs2ActorCastEnd(id + 0x32u, Drs4Soldier, 5.2f, "Move/stay",
            exit: ExitDrsPart2("FieryPortent", "IcyPortent"));
    }

    // ========================== DRS6 TrinityAvowed ==========================
    private BozjaActor? Drs6Primary() => encounter.Primary;

    private void BuildDrs6()
    {
        encounter.ActivateDrsPart2Rule("ArenaChanges");
        encounter.ActivateDrsPart2Rule("AllegiantArsenal");
        Drs6WrathOfBozja(0u, 7.4f, false);
        Drs6GloryOfBozja(0x10000u, 3.2f);
        Drs6AllegiantArsenalAoe(0x20000u, 6.3f);
        Drs6AllegiantArsenalAoe(0x30000u, 5.2f);
        Add(0x40000u, 0f, "", () => true, exit: AppendDrs6Fork);
        Add(0xFF0000u, 100f, "???", () => false);
    }

    private void AppendDrs6Fork()
    {
        var forkIdx = steps.Count - 1;
        if (forkIdx > index)
            steps.RemoveRange(index + 1, steps.Count - (index + 1));
        switch (encounter.Drs6ArsenalOrder)
        {
            case Drs6ArsenalOrderKind.StaffSwordBow:
                const uint f1 = 1u << 24;
                Drs6Staff1(f1, 8f);
                Drs6Sword1(f1 + 0x100000u, 8f);
                Drs6Bow1(f1 + 0x200000u, 8f);
                Drs6Staff2(f1 + 0x300000u, 8f);
                Drs6Sword2(f1 + 0x400000u, 8f);
                Drs6Bow2(f1 + 0x500000u, 8f);
                Drs6Enrage(f1 + 0x600000u, 16f);
                break;
            case Drs6ArsenalOrderKind.BowSwordStaff:
                const uint f2 = 2u << 24;
                Drs6Bow1(f2, 6.0f);
                Drs6Sword1(f2 + 0x100000u, 7.4f);
                Drs6Staff1(f2 + 0x200000u, 7.5f);
                Drs6Bow2(f2 + 0x300000u, 9.6f);
                Drs6Sword2(f2 + 0x400000u, 8f);
                Drs6Staff2(f2 + 0x500000u, 8f);
                Drs6Enrage(f2 + 0x600000u, 16f);
                break;
            case Drs6ArsenalOrderKind.SwordBowStaff:
                const uint f3 = 3u << 24;
                Drs6Sword1(f3, 5.3f);
                Drs6Bow1(f3 + 0x100000u, 8.6f);
                Drs6Staff1(f3 + 0x200000u, 8f);
                Drs6Sword2(f3 + 0x300000u, 7.4f);
                Drs6Bow2(f3 + 0x400000u, 8.6f);
                Drs6Staff2(f3 + 0x500000u, 8.4f);
                Drs6Enrage(f3 + 0x600000u, 16f);
                break;
            case Drs6ArsenalOrderKind.StaffBowSword:
                const uint f4 = 4u << 24;
                Drs6Staff1(f4, 5.3f);
                Drs6Bow1(f4 + 0x100000u, 8.7f);
                Drs6Sword1(f4 + 0x200000u, 10.4f);
                Drs6Staff2(f4 + 0x300000u, 7.4f);
                Drs6Bow2(f4 + 0x400000u, 9.1f);
                Drs6Sword2(f4 + 0x500000u, 7.9f);
                Drs6Enrage(f4 + 0x600000u, 16f);
                break;
            case Drs6ArsenalOrderKind.SwordStaffBow:
                const uint f5 = 5u << 24;
                Drs6Sword1(f5, 5.2f);
                Drs6Staff1(f5 + 0x100000u, 7.6f);
                Drs6Bow1(f5 + 0x200000u, 8.9f);
                Drs6Sword2(f5 + 0x300000u, 7.7f);
                Drs6Staff2(f5 + 0x400000u, 7.6f);
                Drs6Bow2(f5 + 0x500000u, 9.7f);
                Drs6Enrage(f5 + 0x600000u, 15.8f);
                break;
            case Drs6ArsenalOrderKind.BowStaffSword:
                const uint f6 = 6u << 24;
                Drs6Bow1(f6, 6f);
                Drs6Staff1(f6 + 0x100000u, 7.9f);
                Drs6Sword1(f6 + 0x200000u, 7.5f);
                Drs6Bow2(f6 + 0x300000u, 8.5f);
                Drs6Staff2(f6 + 0x400000u, 8f);
                Drs6Sword2(f6 + 0x500000u, 7.5f);
                Drs6Enrage(f6 + 0x600000u, 20.5f);
                break;
            default:
                Add(0xFF0000u, 100f, "???", () => false);
                return;
        }
        Add(0xFF0000u, 100f, "???", () => false);
    }

    private void Drs6Sword1(uint id, float delay)
    {
        Drs6AllegiantArsenalAoe(id, delay);
        Drs2ActorCast(id + 0x10000u, Drs6Primary, [23471u], 4.5f, 3f);
        Drs2ActorCast(id + 0x10010u, Drs6Primary, [23354u], 6f, 3f);
        Drs2Targetable(id + 0x10020u, Drs6Primary, false, 5.7f, "Disappear");
        Drs6BladeOfEntropy(id + 0x10030u, 0.1f, "Sword 1");
        Drs6BladeOfEntropy(id + 0x10040u, 4.0f, "Sword 2");
        Drs2Targetable(id + 0x10050u, Drs6Primary, true, 3.1f, "Reappear");
        Drs6GloryOfBozja(id + 0x20000u, 6.5f);
    }

    private void Drs6Bow1(uint id, float delay)
    {
        Drs6AllegiantArsenalAoe(id, delay);
        Drs2ActorCast(id + 0x10000u, Drs6Primary, [23475u], 3.1f, 3f,
            enter: EnterDrsPart2("FlamesOfBozja1", "QuickMarchBow1"));
        Drs6WrathOfBozja(id + 0x10010u, 3.1f, true);
        Drs2ActorCast(id + 0x10020u, Drs6Primary, [22910u], 3.2f, 3f);
        Drs2Condition(id + 0x10030u, 5.7f, "QuickMarchBow1", () => encounter.Drs6NumActiveForcedMarches > 0, "Forced march start");
        Drs2Condition(id + 0x10040u, 4.5f, "FlamesOfBozja1", () => encounter.DrsPart2Count("FlamesOfBozja1") > 0, "Single safe row",
            exit: ExitDrsPart2("QuickMarchBow1"));

        Drs2ActorCast(id + 0x20000u, Drs6Primary, [23472u], 0.4f, 3f);
        Drs2ActorCast(id + 0x20010u, Drs6Primary, [22911u], 5f, 3f);
        Drs2Condition(id + 0x20020u, 16.2f, "ShimmeringShot1", () => encounter.DrsPart2Count("ShimmeringShot1") > 0, "Arrows hit",
            enter: EnterDrsPart2("ShimmeringShot1"), exit: ExitDrsPart2("ShimmeringShot1"));
        Drs2Condition(id + 0x20030u, 2.2f, "FlamesOfBozja1", () => !encounter.Drs6FlamesActive, "Bow 1 resolve",
            exit: ExitDrsPart2("FlamesOfBozja1"));
        Drs6GloryOfBozja(id + 0x30000u, 5.3f);
    }

    private void Drs6Staff1(uint id, float delay)
    {
        Drs6AllegiantArsenalAoe(id, delay);
        Drs2ActorCast(id + 0x10000u, Drs6Primary, [22907u], 3.1f, 3f);
        Drs2ActorCast(id + 0x10010u, Drs6Primary, [22913u], 4.1f, 3f);
        Drs2ActorCast(id + 0x10020u, Drs6Primary, [22908u], 3.2f, 3f);
        Drs2Condition(id + 0x10030u, 7.5f, "ElementalImpact", () => encounter.DrsPart2Count("ElementalImpact") > 0, "Proximity",
            enter: EnterDrsPart2("ElementalImpact"), exit: ExitDrsPart2("ElementalImpact"));
        Drs2Condition(id + 0x20000u, 6.5f, "QuickMarchStaff1", () => encounter.Drs6NumActiveForcedMarches > 0, "Forced march start",
            enter: EnterDrsPart2("FreedomOfBozja1", "QuickMarchStaff1"));
        Drs2Condition(id + 0x20010u, 3.3f, "FreedomOfBozja1", () => encounter.DrsPart2Count("FreedomOfBozja1") > 0, "Orbs hit",
            exit: ExitDrsPart2("QuickMarchStaff1", "FreedomOfBozja1"));
        Drs6GloryOfBozja(id + 0x30000u, 7.9f);
    }

    private void Drs6Sword2(uint id, float delay)
    {
        Drs6AllegiantArsenalAoe(id, delay);
        Drs2ActorCast(id + 0x10000u, Drs6Primary, [23471u], 4.4f, 3f);
        Drs2ActorCast(id + 0x10010u, Drs6Primary, [23473u], 4.1f, 3f);
        Drs2ActorCast(id + 0x10020u, Drs6Primary, [23354u], 3.2f, 3f);
        Drs2Targetable(id + 0x10030u, Drs6Primary, false, 6.0f, "Disappear");
        Drs6BladeOfEntropy(id + 0x10040u, 0.1f, "Sword 1");
        Drs6BladeOfEntropy(id + 0x10050u, 4.0f, "Sword 2");
        Drs2Targetable(id + 0x10060u, Drs6Primary, true, 3.1f, "Reappear");
        Drs6GloryOfBozja(id + 0x20000u, 6.5f);
    }

    private void Drs6Bow2(uint id, float delay)
    {
        Drs6AllegiantArsenalAoe(id, delay);
        Drs2ActorCast(id + 0x10000u, Drs6Primary, [23476u], 3.1f, 3f);
        Drs2ActorCast(id + 0x10010u, Drs6Primary, [22910u], 3.1f, 3f, enter: EnterDrsPart2("GleamingArrow"));
        Drs2Condition(id + 0x10020u, 5.1f, "GleamingArrow", () => encounter.DrsPart2Count("GleamingArrow") > 0, "Criss-cross",
            exit: ExitDrsPart2("GleamingArrow"));
        Drs2Condition(id + 0x10030u, 5f, "FlamesOfBozja2", () => encounter.DrsPart2Count("FlamesOfBozja2") > 0, "Single safe row",
            enter: EnterDrsPart2("FlamesOfBozja2"));

        Drs2ActorCast(id + 0x20000u, Drs6Primary, [23472u], 0f, 3f);
        Drs2ActorCast(id + 0x20010u, Drs6Primary, [23474u], 4.2f, 3f);
        Drs2ActorCast(id + 0x20020u, Drs6Primary, [23475u], 3.2f, 3f);
        Drs2ActorCast(id + 0x20030u, Drs6Primary, [22911u], 3.9f, 3f);
        Drs2Condition(id + 0x20040u, 13.2f, "QuickMarchBow2", () => encounter.Drs6NumActiveForcedMarches > 0, "Forced march start",
            enter: EnterDrsPart2("ShimmeringShot2", "QuickMarchBow2"));
        Drs2Condition(id + 0x20050u, 4f, "ShimmeringShot2", () => encounter.DrsPart2Count("ShimmeringShot2") > 0, "Arrows hit",
            exit: ExitDrsPart2("QuickMarchBow2", "ShimmeringShot2"));
        Drs2Condition(id + 0x20060u, 2.2f, "FlamesOfBozja2", () => !encounter.Drs6FlamesActive, "Bow 2 resolve",
            exit: ExitDrsPart2("FlamesOfBozja2"));

        Drs6GloryOfBozja(id + 0x30000u, 5.3f);
        Drs6WrathOfBozja(id + 0x40000u, 3.2f, false);
    }

    private void Drs6Staff2(uint id, float delay)
    {
        Drs6AllegiantArsenalAoe(id, delay);
        Drs2ActorCast(id + 0x10000u, Drs6Primary, [22907u], 3.1f, 3f);
        Drs2ActorCast(id + 0x10010u, Drs6Primary, [22909u], 4.1f, 3f);
        Drs2ActorCast(id + 0x10020u, Drs6Primary, [22908u], 3.2f, 3f, enter: EnterDrsPart2("ElementalImpact"));
        Drs2ActorCast(id + 0x10030u, Drs6Primary, [22912u], 3.1f, 3f);
        Drs2Condition(id + 0x10040u, 1.0f, "ElementalImpact", () => encounter.DrsPart2Count("ElementalImpact") > 0, "Proximity",
            exit: ExitDrsPart2("ElementalImpact"), maxOverdue: 10f);
        Drs2Condition(id + 0x20000u, 10f, "FreedomOfBozja2", () => encounter.DrsPart2Count("FreedomOfBozja2") > 0, "Orbs + criss-cross",
            enter: EnterDrsPart2("FreedomOfBozja2", "GleamingArrow"),
            exit: ExitDrsPart2("FreedomOfBozja2", "GleamingArrow"), maxOverdue: 10f);
        Drs6GloryOfBozja(id + 0x30000u, 8f);
    }

    private void Drs6WrathOfBozja(uint id, float delay, bool bow)
    {
        var comp = bow ? "WrathOfBozjaBow" : "WrathOfBozja";
        var aid = bow ? 23477u : 22862u;
        Drs2ActorCast(id, Drs6Primary, [aid], delay, 5f, "Tankbuster",
            enter: EnterDrsPart2(comp), exit: ExitDrsPart2(comp), hints: ScriptTimelineHint.Tankbuster);
    }

    private void Drs6GloryOfBozja(uint id, float delay)
        => Drs2ActorCast(id, Drs6Primary, [22863u], delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void Drs6AllegiantArsenalAoe(uint id, float delay)
    {
        Drs2ActorCast(id, Drs6Primary, [22917u, 22918u, 22919u], delay, 3f);
        Drs2Condition(id + 0x10u, 5.2f, "AllegiantArsenal", () => !encounter.Drs6ArsenalAoeActive, "Weapon aoe");
    }

    private void Drs6BladeOfEntropy(uint id, float delay, string name)
        => Drs2ActorCast(id, Drs6Primary, [22855u, 22871u, 22850u, 22870u, 22851u, 22875u, 22854u, 22874u], delay, 10f, name,
            enter: EnterDrsPart2("BladeOfEntropy"), exit: ExitDrsPart2("BladeOfEntropy"));

    private void Drs6Enrage(uint id, float delay)
        => Drs2ActorCast(id, Drs6Primary, [22868u], delay, 12f, "Enrage");

    // ========================== DRS8 Queen ==========================
    private BozjaActor? Drs8Primary() => encounter.Primary;
    private BozjaActor? Drs8Warrior() => encounter.Drs8Warrior();
    private BozjaActor? Drs8Soldier() => encounter.Drs8Soldier();
    private BozjaActor? Drs8Gunner() => encounter.Drs8Gunner();
    private BozjaActor? Drs8Knight() => encounter.Drs8Knight();

    private void BuildDrs8()
    {
        if (encounter.DrsPart2Phase == 0)
        {
            encounter.ActivateDrsPart2Rule("ArenaChange");
            Drs8EmpyreanIniquity(0u, 10.2f);
            Drs8QueensWill(0x10000u, 13.7f);
            Drs8CleansingSlash(0x20000u, 10.9f);
            Drs8EmpyreanIniquity(0x30000u, 4.2f);
            Drs8QueensEdict(0x40000u, 11.5f);
            Add(0x50000u, 12.5f, "Second phase", () => false);
        }
        else
        {
            Drs8GodsSaveTheQueen(0u, 0f);
            Drs8MaelstromsBolt(0x10000u, 31.7f);
            Drs8RelentlessPlay1(0x20000u, 7.3f);
            Drs8CleansingSlash(0x30000u, 4.4f);
            Drs8RelentlessPlay2(0x40000u, 8.2f);
            Drs8EmpyreanIniquity(0x50000u, 5.1f);
            Drs8QueensEdict(0x60000u, 11.5f);
            Drs8CleansingSlash(0x70000u, 2.1f);
            Drs8RelentlessPlay3(0x80000u, 10.2f);
            Drs8MaelstromsBolt(0x90000u, 16.3f);
            Drs8EmpyreanIniquity(0xA0000u, 6.2f);
            Drs8RelentlessPlay4(0xB0000u, 8.2f);
            Drs8RelentlessPlay5(0xC0000u, 0.1f);
            Add(0xD0000u, 20.8f, "Enrage", () => false);
        }
    }

    private void Drs8EmpyreanIniquity(uint id, float delay)
        => Drs2ActorCast(id, Drs8Primary, [23033u], delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void Drs8CleansingSlash(uint id, float delay)
    {
        Drs2ActorCast(id, Drs8Primary, [23029u], delay, 5f, "Tankbuster 1", hints: ScriptTimelineHint.Tankbuster);
        Drs2Condition(id + 2u, 3.1f, "CleansingSlashSecond", () => encounter.DrsPart2Count("CleansingSlashSecond") > 0, "Tankbuster 2",
            enter: EnterDrsPart2("CleansingSlashSecond"), exit: ExitDrsPart2("CleansingSlashSecond"),
            hints: ScriptTimelineHint.Tankbuster);
    }

    private void Drs8QueensWill(uint id, float delay)
    {
        Drs2ActorCast(id, Drs8Primary, [23014u], delay, 5f, enter: EnterDrsPart2("QueensWill"));
        Drs2ActorCast(id + 0x10u, Drs8Primary, [23027u], 3.2f, 3f, enter: EnterDrsPart2("NorthswainsGlow"));
        Drs2ActorCast(id + 0x20u, Drs8Primary, [23449u], 3.1f, 5f);
        Drs2Condition(id + 0x30u, 2.6f, "NorthswainsGlow", () => encounter.DrsPart2Count("NorthswainsGlow") > 0,
            exit: ExitDrsPart2("NorthswainsGlow"));
        Drs2ActorCastStart(id + 0x40u, Drs8Primary, [23450u], 0.5f);
        Drs2Condition(id + 0x41u, 1.1f, "QueensWill", () => encounter.DrsPart2Count("QueensWill") >= 2, "Easy chess 1");
        Drs2ActorCastEnd(id + 0x42u, Drs8Primary, 3.9f);
        Drs2Condition(id + 0x43u, 4.3f, "QueensWill", () => encounter.DrsPart2Count("QueensWill") >= 4, "Easy chess 2",
            exit: ExitDrsPart2("QueensWill"));
    }

    private void Drs8QueensEdict(uint id, float delay)
    {
        Drs2ActorCast(id, Drs8Primary, [23020u], delay, 5f, enter: EnterDrsPart2("QueensEdict"));
        Drs2Targetable(id + 0x10u, Drs8Primary, false, 3.1f, "Disappear");
        Drs2ActorCast(id + 0x20u, Drs8Primary, [23451u], 0.1f, 16.3f);

        Drs2ActorCastStart(id + 0x30u, Drs8Primary, [23452u], 3.2f);
        Drs2Condition(id + 0x31u, 1.3f, "QueensEdict", () => encounter.DrsPart2Count("QueensEdict") >= 2, "Super chess rows");
        Drs2ActorCastEnd(id + 0x32u, Drs8Primary, 7.4f);

        Drs2Condition(id + 0x40u, 2.4f, "QueensEdict", () => encounter.Drs8NumStuns > 0, "Super chess columns");
        Drs2Condition(id + 0x41u, 1.9f, "QueensEdict", () => encounter.DrsPart2Count("QueensEdict") >= 4);

        Drs2ActorCastStart(id + 0x50u, Drs8Primary, [23329u], 2.8f);
        Drs2Condition(id + 0x51u, 1.3f, "QueensEdict", () => encounter.Drs8NumStuns == 0);
        Drs2Condition(id + 0x52u, 9f, "QueensEdict", () => encounter.Drs8NumStuns > 0, "Super chess safespot");
        Drs2ActorCastEnd(id + 0x53u, Drs8Primary, 3.7f, exit: ExitDrsPart2("QueensEdict"));
        Drs2Targetable(id + 0x60u, Drs8Primary, true, 3.1f, "Reappear");
    }

    private void Drs8GodsSaveTheQueen(uint id, float delay)
    {
        Drs2ActorCast(id, Drs8Primary, [23034u], delay, 5f);
        Drs2Condition(id + 0x10u, 2.1f, "GodsSaveTheQueen", () => encounter.DrsPart2Count("GodsSaveTheQueen") > 0, "Raidwide",
            enter: EnterDrsPart2("GodsSaveTheQueen"), exit: ExitDrsPart2("GodsSaveTheQueen"),
            hints: ScriptTimelineHint.Raidwide);
    }

    private void Drs8MaelstromsBolt(uint id, float delay)
        => Drs2Condition(id, delay, "MaelstromsBolt", () => encounter.DrsPart2Count("MaelstromsBolt") > 0, "Reflect/raidwide",
            enter: EnterDrsPart2("MaelstromsBolt"), exit: ExitDrsPart2("MaelstromsBolt"));

    private void Drs8RelentlessPlay1(uint id, float delay)
    {
        Drs2ActorCast(id, Drs8Primary, [23036u], delay, 5f);
        Drs2ActorCast(id + 0x10u, Drs8Warrior, [23054u], 3.1f, 4f);

        Drs2ActorCastStart(id + 0x20u, Drs8Primary, [23027u], 1.1f);
        Drs2ActorCastStart(id + 0x21u, Drs8Gunner, [23084u], 2.1f);
        Drs2ActorCastEnd(id + 0x22u, Drs8Primary, 0.9f);
        Drs2ActorCastEnd(id + 0x23u, Drs8Gunner, 2.1f, enter: EnterDrsPart2("NorthswainsGlow"));

        Drs2ActorCastStart(id + 0x30u, Drs8Warrior, [23055u], 3.0f);
        Drs2ActorCastStart(id + 0x31u, Drs8Gunner, [23085u], 0.2f, enter: EnterDrsPart2("WindsOfWeight"));
        Drs2ActorCastEnd(id + 0x32u, Drs8Warrior, 5.8f, "Wind/gravity",
            enter: EnterDrsPart2("QueensShot"),
            exit: ExitDrsPart2("WindsOfWeight", "NorthswainsGlow"));
        Drs2ActorCastEnd(id + 0x33u, Drs8Gunner, 1.2f, "Face gunner", exit: ExitDrsPart2("QueensShot"));

        Drs2Condition(id + 0x40u, 3.5f, "TurretsTourUnseen", () => encounter.DrsPart2Count("TurretsTourUnseen") > 0, "Face turret",
            enter: EnterDrsPart2("TurretsTourUnseen"), exit: ExitDrsPart2("TurretsTourUnseen"));
    }

    private void Drs8RelentlessPlay2(uint id, float delay)
    {
        Drs2ActorCast(id, Drs8Primary, [23036u], delay, 5f);
        Drs2ActorCast(id + 0x10u, Drs8Knight, [23038u], 3.2f, 3f);

        Drs2ActorCastStart(id + 0x20u, Drs8Soldier, [23067u], 4.5f);
        Drs2Targetable(id + 0x21u, Drs8Primary, false, 0.4f, "Disappear");
        Drs2ActorCastStart(id + 0x22u, Drs8Knight, [23043u], 1.4f);
        Drs2ActorCastStart(id + 0x23u, Drs8Primary, [23026u, 23025u], 1.9f,
            enter: EnterDrsPart2("OptimalOffensive", "OptimalOffensiveKnockback", "UnluckyLotAetherialSphere"));
        Drs2ActorCastEnd(id + 0x24u, Drs8Soldier, 1.3f, enter: EnterDrsPart2("JudgmentBlade"));
        Drs2ActorCastStart(id + 0x25u, Drs8Soldier, [23435u], 3.2f);
        Drs2ActorCastEnd(id + 0x26u, Drs8Knight, 0.6f, "Charge + Knockback",
            exit: ExitDrsPart2("OptimalOffensive", "OptimalOffensiveKnockback"));
        Drs2ActorCastEnd(id + 0x27u, Drs8Primary, 1.9f);
        Drs2Condition(id + 0x28u, 0.3f, "JudgmentBlade", () => encounter.DrsPart2Count("JudgmentBlade") > 0, "Cleave",
            exit: ExitDrsPart2("JudgmentBlade"));
        Drs2Condition(id + 0x29u, 0.5f, "UnluckyLotAetherialSphere", () => encounter.DrsPart2Count("UnluckyLotAetherialSphere") > 0, "Sphere explosion",
            exit: ExitDrsPart2("UnluckyLotAetherialSphere"));
        Drs2ActorCastEnd(id + 0x2Au, Drs8Soldier, 1.7f);

        Drs2ActorCast(id + 0x30u, Drs8Primary, [23026u, 23025u], 2.2f, 7f,
            enter: EnterDrsPart2("JudgmentBlade", "PawnOff"));
        Drs2Condition(id + 0x32u, 0.3f, "JudgmentBlade", () => encounter.DrsPart2Count("JudgmentBlade") > 0, "Cleave",
            exit: ExitDrsPart2("JudgmentBlade"));
        Drs2Condition(id + 0x33u, 2.4f, "PawnOff", () => encounter.DrsPart2Count("PawnOff") > 0, "Real/fake aoes",
            exit: ExitDrsPart2("PawnOff"));
        Drs2Targetable(id + 0x40u, Drs8Primary, true, 2.0f, "Reappear");
    }

    private void Drs8RelentlessPlay3(uint id, float delay)
    {
        Drs2ActorCast(id, Drs8Primary, [23036u], delay, 5f);
        Drs2ActorCast(id + 0x10u, Drs8Knight, [23037u, 23038u], 3.1f, 3f);

        Drs2ActorCast(id + 0x20u, Drs8Knight, [23039u, 23040u], 6.5f, 5f, "Cone + circle/donut",
            enter: EnterDrsPart2("OptimalPlaySword", "OptimalPlayShield", "OptimalPlayCone"),
            exit: ExitDrsPart2("OptimalPlaySword", "OptimalPlayShield", "OptimalPlayCone"));

        Drs2ActorCast(id + 0x30u, Drs8Gunner, [23079u], 1f, 5f, "Turrets start",
            enter: EnterDrsPart2("TurretsTour"));
        Drs2Condition(id + 0x40u, 1.7f, "TurretsTour", () => encounter.DrsPart2Count("TurretsTour") >= 4, "Turrets resolve",
            exit: ExitDrsPart2("TurretsTour"));
    }

    private void Drs8RelentlessPlay4(uint id, float delay)
    {
        Drs2ActorCast(id, Drs8Primary, [23036u], delay, 5f);
        Drs2ActorCast(id + 0x10u, Drs8Warrior, [23359u], 3.1f, 3f);

        Drs2ActorCastStart(id + 0x20u, Drs8Warrior, [23054u], 3.2f);
        Drs2ActorCastStart(id + 0x21u, Drs8Primary, [23030u], 2.9f);
        Drs2ActorCastEnd(id + 0x22u, Drs8Warrior, 1.1f);
        Drs2ActorCastEnd(id + 0x23u, Drs8Primary, 1.9f);

        Drs2Condition(id + 0x30u, 0.8f, "HeavensWrathAOE", () => encounter.Casts.Any(c => c.Rule.Component == "HeavensWrathAOE"),
            enter: EnterDrsPart2("HeavensWrathAOE"));
        Drs2ActorCastStart(id + 0x31u, Drs8Soldier, [23073u, 23074u], 2.2f,
            enter: EnterDrsPart2("HeavensWrathKnockback", "AboveBoard"));
        Drs2Condition(id + 0x32u, 2.8f, "HeavensWrathAOE", () => encounter.DrsPart2Count("HeavensWrathAOE") > 0, "Knockback",
            enter: EnterDrsPart2("FieryIcyPortent"),
            exit: ExitDrsPart2("HeavensWrathAOE", "HeavensWrathKnockback"));
        Drs2ActorCastStart(id + 0x33u, Drs8Warrior, [23051u], 0.5f);
        Drs2Targetable(id + 0x34u, Drs8Primary, false, 1.8f, "Boss disappears");
        Drs2ActorCastEnd(id + 0x35u, Drs8Soldier, 0.9f, "Move/stay", exit: ExitDrsPart2("FieryIcyPortent"));
        Drs2ActorCastEnd(id + 0x36u, Drs8Soldier, 3.3f);

        Drs2Condition(id + 0x40u, 4.2f, "AboveBoard", () => encounter.DrsPart2AboveBoardState == 1, "Throw up");
        Drs2Condition(id + 0x41u, 2.0f, "AboveBoard", () => encounter.DrsPart2AboveBoardState == 2, "Bombs 1");
        Drs2Condition(id + 0x42u, 4.2f, "AboveBoard", () => encounter.DrsPart2AboveBoardState == 3, "Bombs 2",
            exit: ExitDrsPart2("AboveBoard"));
        Drs2Targetable(id + 0x50u, Drs8Primary, true, 3.0f, "Boss reappears");
    }

    private void Drs8RelentlessPlay5(uint id, float delay)
    {
        Drs2ActorCast(id, Drs8Primary, [23036u], delay, 5f);

        Drs2ActorCastStart(id + 0x10u, Drs8Warrior, [23062u], 3.1f);
        Drs2ActorCastStart(id + 0x11u, Drs8Soldier, [23075u], 3f);
        Drs2ActorCastEnd(id + 0x12u, Drs8Warrior, 2f, "Raidwide 1", hints: ScriptTimelineHint.Raidwide);
        Drs2ActorCastEnd(id + 0x13u, Drs8Soldier, 3f, "Raidwide 2", hints: ScriptTimelineHint.Raidwide);

        Drs2ActorCastStart(id + 0x20u, Drs8Warrior, [23062u], 0.1f);
        Drs2ActorCastStart(id + 0x21u, Drs8Soldier, [23075u], 3f);
        Drs2ActorCastEnd(id + 0x22u, Drs8Warrior, 2f, "Raidwide 3", hints: ScriptTimelineHint.Raidwide);
        Drs2ActorCastStart(id + 0x23u, Drs8Primary, [23033u], 0.8f);
        Drs2ActorCastEnd(id + 0x24u, Drs8Soldier, 2.2f, "Raidwide 4", hints: ScriptTimelineHint.Raidwide);
        Drs2ActorCastEnd(id + 0x25u, Drs8Primary, 2.8f, "Raidwide 5", hints: ScriptTimelineHint.Raidwide);

        Drs2ActorCastStart(id + 0x30u, Drs8Knight, [23048u], 1.3f);
        Drs2ActorCastStart(id + 0x31u, Drs8Warrior, [23062u], 3f);
        Drs2ActorCastEnd(id + 0x32u, Drs8Knight, 2f, "Raidwide 6", hints: ScriptTimelineHint.Raidwide);
        Drs2ActorCastStart(id + 0x33u, Drs8Soldier, [23075u], 1f);
        Drs2ActorCastEnd(id + 0x34u, Drs8Warrior, 2f, "Raidwide 7", hints: ScriptTimelineHint.Raidwide);
        Drs2ActorCastStart(id + 0x35u, Drs8Gunner, [23093u], 1f);
        Drs2ActorCastEnd(id + 0x36u, Drs8Soldier, 2f, "Raidwide 8", hints: ScriptTimelineHint.Raidwide);
        Drs2ActorCastEnd(id + 0x37u, Drs8Gunner, 3f, "Raidwide 9", hints: ScriptTimelineHint.Raidwide);
    }
}
