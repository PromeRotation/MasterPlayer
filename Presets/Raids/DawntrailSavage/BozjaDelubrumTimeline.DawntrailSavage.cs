using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void DtSavCast(uint id, uint aid, float delay, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Start(id, delay, [aid]);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void DtSavCastStart(uint id, uint aid, float delay, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, delay, name, () => encounter.Primary?.Actor.Cast != null, actions: [aid], enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastStart);
    }

    private void DtSavCastStartMulti(uint id, uint[] aids, float delay, string name = "",
        Action? enter = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, delay, name, () => encounter.Primary?.Actor.Cast != null, actions: aids, enter: enter,
            hints: hints | ScriptTimelineHint.BossCastStart);
    }

    private void DtSavCastEnd(uint id, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, duration, name, () => encounter.Primary?.Actor.Cast == null, true, enter: enter, exit: exit, hints: hints);
    }

    private void DtSavCastMulti(uint id, uint[] aids, float delay, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Start(id, delay, aids);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void DtSavActorCast(uint id, Func<BozjaActor?> actor, uint aid, float delay, float duration, bool targetable = true, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, delay, "", () => actor()?.Actor.Cast != null, enter: null,
            hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1, duration, name, () => actor()?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void DtSavActorCastMulti(uint id, Func<BozjaActor?> actor, uint[] aids, float delay, float duration, bool targetable = true, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, delay, "", () => actor()?.Actor.Cast != null, enter: null,
            hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1, duration, name, () => actor()?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void DtSavActorCastStartMulti(uint id, Func<BozjaActor?> actor, uint[] aids, float delay, bool targetable = true, string name = "",
        Action? enter = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, delay, name, () => actor()?.Actor.Cast != null, enter: enter,
            hints: hints | ScriptTimelineHint.BossCastStart);
    }

    private void DtSavActorCastEnd(uint id, Func<BozjaActor?> actor, float duration, bool targetable = true, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, duration, name, () => actor()?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void DtSavActorTargetable(uint id, Func<BozjaActor?> actor, bool targetable, float delay, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, delay, name, () => actor()?.Actor.Targetable == targetable, true, enter: enter, exit: exit,
            hints: hints, maxOverdue: 1f);
    }

    private void DtSavCond(uint id, float expected, string name, Func<bool> ready,
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None, float checkDelay = 0f, float maxOverdue = 1f)
    {
        Add(id, expected, name, checkDelay > 0f ? () => Elapsed >= checkDelay && ready() : ready, true, enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);
    }

    private void DtSavTimeout(uint id, float expected, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, expected, name, () => Elapsed >= expected, false, enter: enter, exit: exit, hints: hints);
    }

    private Action EnterDtSav(params string[] rules) => () =>
    {
        foreach (var r in rules) encounter.ActivateDawntrailSavageRule(r);
    };

    private Action EnterDtSavIfInactive(params string[] rules) => () =>
    {
        foreach (var r in rules) encounter.ActivateDawntrailSavageRuleIfInactive(r);
    };

    private Action ExitDtSav(params string[] rules) => () =>
    {
        foreach (var r in rules) encounter.DeactivateDawntrailSavageRule(r);
    };

    private Action BothDtSav(Action? a, Action? b) => () => { a?.Invoke(); b?.Invoke(); };

    // =========================================================================
    // M01S Black Cat
    // =========================================================================
    private void BuildM01SBlackCat()
    {
        M01SQuadrupleCrossing(0u, 8.5f);
        M01SBiscuitMaker(0x10000u, 4.5f);
        M01SNineLives1(0x20000u, 12.2f);
        M01SBloodyScratch(0x30000u, 5.6f);
        M01SMouser1(0x40000u, 13.4f);
        M01SNineLives2Prepare(0x50000u, 12.5f);

        void M01SBiscuitMaker(uint id, float delay, Action? extraExit = null)
        {
            DtSavCast(id, 38037u, delay, 5f, "Tankbuster 1", enter: EnterDtSav("BiscuitMaker"), hints: ScriptTimelineHint.Tankbuster);
            DtSavCond(id + 0x10u, 2f, "Tankbuster 2", () => encounter.m01sBiscuitCasts > 1,
                exit: BothDtSav(ExitDtSav("BiscuitMaker"), extraExit), hints: ScriptTimelineHint.Tankbuster);
        }

        void M01SBloodyScratch(uint id, float delay)
            => DtSavCast(id, 38036u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void M01SQuadrupleCrossing(uint id, float delay, Action? onEnter = null)
        {
            DtSavCast(id, 37948u, delay, 5f, "", enter: BothDtSav(onEnter, EnterDtSav("QuadrupleCrossingProtean")));
            DtSavCond(id + 2u, 0.8f, "Proteans 1", () => encounter.m01sProteanCasts > 0, enter: EnterDtSav("QuadrupleCrossingAOE"));
            DtSavCast(id + 0x10u, 37949u, 1.2f, 1f);
            DtSavCond(id + 0x12u, 0.8f, "Proteans 2", () => encounter.m01sProteanCasts > 4, exit: ExitDtSav("QuadrupleCrossingProtean"));
            DtSavCast(id + 0x20u, 37949u, 1.2f, 1f);
            DtSavCond(id + 0x22u, 0.6f, "Cones 1", () => encounter.m01sCrossingAoeCasts > 0);
            DtSavCast(id + 0x30u, 37950u, 1.4f, 1f);
            DtSavCond(id + 0x32u, 0.6f, "Cones 2", () => encounter.m01sCrossingAoeCasts > 4, exit: ExitDtSav("QuadrupleCrossingAOE"));
        }

        void M01SNineLives1(uint id, float delay)
        {
            DtSavCast(id, 37985u, delay, 3f);
            DtSavCastMulti(id + 0x10u, [37942u, 37945u], 2f, 5f, "", enter: EnterDtSav("OneTwoPawBoss", "OneTwoPawShade"));
            DtSavCond(id + 0x20u, 1f, "Cleave 1", () => encounter.m01sOneTwoBossCasts > 0);
            DtSavCond(id + 0x21u, 3f, "Cleave 2", () => encounter.m01sOneTwoBossCasts > 1, exit: ExitDtSav("OneTwoPawBoss"));
            DtSavCast(id + 0x30u, 37986u, 1.1f, 3f);
            DtSavCast(id + 0x40u, 37985u, 11.4f, 3f);
            DtSavCond(id + 0x50u, 3f, "Clone cleaves 1", () => encounter.m01sOneTwoShadeCasts > 0);
            DtSavCastStartMulti(id + 0x60u, [37981u, 37983u], 1f);
            DtSavCond(id + 0x61u, 2f, "Clone cleaves 2", () => encounter.m01sOneTwoShadeCasts > 2,
                enter: EnterDtSav("QuadrupleSwipeBoss", "DoubleSwipeBoss"), exit: ExitDtSav("OneTwoPawShade"));
            DtSavCastEnd(id + 0x62u, 2f);
            DtSavCond(id + 0x63u, 1f, "Pair/party stacks", () => encounter.m01sQuadBossFinished > 0 || encounter.m01sDoubleBossFinished > 0,
                exit: ExitDtSav("QuadrupleSwipeBoss", "DoubleSwipeBoss"));
            DtSavCast(id + 0x70u, 37986u, 2.1f, 3f);

            DtSavCastMulti(id + 0x100u, [38959u, 37975u], 2.1f, 5f, "", enter: EnterDtSav("QuadrupleCrossingProtean"));
            DtSavCond(id + 0x102u, 1.8f, "Jump + Proteans 1", () => encounter.m01sProteanCasts > 0, enter: EnterDtSav("QuadrupleCrossingAOE"));
            DtSavCast(id + 0x110u, 37977u, 1.2f, 1f);
            DtSavCond(id + 0x112u, 0.8f, "Proteans 2", () => encounter.m01sProteanCasts > 4, exit: ExitDtSav("QuadrupleCrossingProtean"));
            DtSavCast(id + 0x120u, 37977u, 1.2f, 1f, "", enter: EnterDtSav("QuadrupleSwipeShade", "DoubleSwipeShade"));
            DtSavCond(id + 0x122u, 0.6f, "Cones 1", () => encounter.m01sCrossingAoeCasts > 0);
            DtSavCast(id + 0x130u, 37978u, 1.4f, 1f);
            DtSavCond(id + 0x132u, 0.6f, "Cones 2", () => encounter.m01sCrossingAoeCasts > 4, exit: ExitDtSav("QuadrupleCrossingAOE"));
            DtSavCond(id + 0x140u, 0.8f, "Pair/party stacks", () => encounter.m01sQuadShadeFinished > 0 || encounter.m01sDoubleShadeFinished > 0,
                exit: ExitDtSav("QuadrupleSwipeShade", "DoubleSwipeShade"));
        }

        void M01SNineLives2Prepare(uint id, float delay)
        {
            DtSavCast(id, 37985u, delay, 3f);
            DtSavCastMulti(id + 0x10u, [37965u, 37966u, 37967u, 37968u], 2.1f, 5f, "", enter: EnterDtSav("LeapingOneTwoPaw"));
            DtSavCond(id + 0x20u, 1.8f, "Cleave 1", () => encounter.m01sLeapingCasts > 0);
            DtSavCond(id + 0x21u, 2f, "Cleave 2", () => encounter.m01sLeapingCasts > 1);
            DtSavCast(id + 0x30u, 37986u, 2.2f, 3f);
            DtSavCast(id + 0x40u, 37985u, 2.1f, 3f);

            DtSavCastMulti(id + 0x100u, [38959u, 37975u], 2.3f, 5f, "", enter: EnterDtSav("QuadrupleCrossingProtean"));
            DtSavCond(id + 0x102u, 1.8f, "Jump + Proteans 1", () => encounter.m01sProteanCasts > 0, enter: EnterDtSav("QuadrupleCrossingAOE"));
            DtSavCast(id + 0x110u, 37977u, 1.2f, 1f);
            DtSavCond(id + 0x112u, 0.8f, "Proteans 2", () => encounter.m01sProteanCasts > 4);
            DtSavCast(id + 0x120u, 37977u, 1.2f, 1f);
            DtSavCond(id + 0x122u, 0.6f, "Cones 1", () => encounter.m01sCrossingAoeCasts > 0);
            DtSavCast(id + 0x130u, 37978u, 1.4f, 1f);
            DtSavCond(id + 0x132u, 0.6f, "Cones 2", () => encounter.m01sCrossingAoeCasts > 4, exit: ExitDtSav("QuadrupleCrossingAOE"));
            DtSavCast(id + 0x140u, 37986u, 1.4f, 3f);

            DtSavCond(id + 0x200u, 10f, "Clone tether",
                () => (encounter.m01sLeapingCasts == 2 && encounter.m01sLeapingAoes.Count != 0) || encounter.m01sProteanOrigin != null,
                exit: () =>
                {
                    var proteansFirst = encounter.m01sProteanOrigin != null;
                    steps.RemoveRange(index + 1, steps.Count - (index + 1));
                    if (proteansFirst)
                    {
                        M01SNineLives2Proteans(0x200000u, 0f);
                        M01SNineLives2Cleaves(0x210000u, 5.4f);
                        M01SForkMerge(0x300000u, 7.2f);
                    }
                    else
                    {
                        M01SNineLives2Cleaves(0x100000u, 0f);
                        M01SNineLives2Proteans(0x110000u, 6.2f);
                        M01SForkMerge(0x200000u, 6.4f);
                    }
                });
            Add(0xFF0000u, 1000f, "???", () => false);
        }

        void M01SNineLives2Cleaves(uint id, float delay)
        {
            DtSavCond(id, delay, "", () => encounter.m01sLeapingAoes.Count > 2, enter: EnterDtSav("TempestuousTear"));
            DtSavCast(id + 0x10u, 38019u, 10.3f, 5f);
            DtSavCond(id + 0x20u, 0.8f, "Cleave 1 + Line stacks", () => encounter.m01sLeapingCasts > 2, exit: ExitDtSav("TempestuousTear"));
            DtSavCond(id + 0x30u, 2f, "Cleave 2", () => encounter.m01sLeapingCasts > 3, exit: ExitDtSav("LeapingOneTwoPaw"));
        }

        void M01SNineLives2Proteans(uint id, float delay)
        {
            DtSavCond(id, delay, "", () => encounter.m01sProteanOrigin != null);
            DtSavCast(id + 0x10u, 38021u, 9.2f, 7f, "", enter: EnterDtSav("Nailchipper"));
            DtSavCond(id + 0x20u, 0.8f, "Protean 1", () => encounter.m01sProteanCasts > 8, enter: EnterDtSav("QuadrupleCrossingAOE"));
            DtSavCond(id + 0x21u, 0.2f, "Spread", () => encounter.m01sNailFinished > 0, exit: ExitDtSav("Nailchipper"));
            DtSavCond(id + 0x30u, 2.7f, "Protean 2", () => encounter.m01sProteanCasts > 12,
                enter: EnterDtSav("Nailchipper"), exit: ExitDtSav("QuadrupleCrossingProtean"));
            DtSavCond(id + 0x40u, 2.9f, "Cones 1", () => encounter.m01sCrossingAoeCasts > 0);
            DtSavCond(id + 0x50u, 3f, "Cones 2 + Spread", () => encounter.m01sCrossingAoeCasts > 4,
                exit: ExitDtSav("Nailchipper", "QuadrupleCrossingAOE"));
        }

        void M01SForkMerge(uint id, float delay)
        {
            M01SBloodyScratch(id, delay);
            M01SMouser2(id + 0x10000u, 13.4f);
            M01SRainingCats(id + 0x20000u, 13.6f);
            M01SPredaceousPounce(id + 0x30000u, 8.4f);
            M01SMouser3(id + 0x40000u, 14.2f);
        }

        void M01SMouserCore(uint id, float delay)
        {
            DtSavCast(id, 37953u, delay, 10f, "", enter: EnterDtSav("Mouser"));
            DtSavCond(id + 0x10u, 1.5f, "Tiles start", () => encounter.m01sMouserNumCasts >= 3);
            DtSavCond(id + 0x11u, 1f, "", () => encounter.m01sMouserNumCasts >= 6);
            DtSavCond(id + 0x12u, 1f, "", () => encounter.m01sMouserNumCasts >= 9);
            DtSavCond(id + 0x13u, 1f, "", () => encounter.m01sMouserNumCasts >= 12);
            DtSavCond(id + 0x14u, 1f, "", () => encounter.m01sMouserNumCasts >= 15);
            DtSavCond(id + 0x15u, 1f, "", () => encounter.m01sMouserNumCasts >= 18);
            DtSavCond(id + 0x16u, 1f, "", () => encounter.m01sMouserNumCasts >= 21);
            DtSavCond(id + 0x17u, 1f, "", () => encounter.m01sMouserNumCasts >= 24);
            DtSavCond(id + 0x18u, 1f, "", () => encounter.m01sMouserNumCasts >= 26);
            DtSavCond(id + 0x19u, 1f, "Tiles finish", () => encounter.m01sMouserNumCasts >= 28);
            DtSavCast(id + 0x20u, 37957u, 7.6f, 3f);
        }

        void M01SGrimalkinGale(uint id, float delay)
        {
            DtSavCast(id, 37963u, delay, 6f, "", enter: EnterDtSav("GrimalkinGaleShockwave"));
            DtSavCond(id + 0x10u, 1f, "Knockback", () => encounter.m01sGrimalkinKbCasts > 0, exit: ExitDtSav("GrimalkinGaleShockwave"));
            DtSavCond(id + 0x20u, 3.8f, "Spread", () => encounter.m01sGrimalkinSpreadFinished > 0,
                enter: EnterDtSav("GrimalkinGaleSpread"), exit: ExitDtSav("GrimalkinGaleSpread", "Mouser"));
        }

        void M01SMouser1(uint id, float delay)
        {
            M01SMouserCore(id, delay);
            DtSavCond(id + 0x100u, 13.1f, "Jump 1", () => encounter.m01sElevateCasts >= 1,
                enter: EnterDtSav("ElevateAndEviscerate", "ElevateAndEviscerateHint", "ElevateAndEviscerateShockwave"));
            DtSavCond(id + 0x110u, 11.2f, "Jump 2", () => encounter.m01sElevateCasts >= 2);
            DtSavCond(id + 0x120u, 11.2f, "Jump 3", () => encounter.m01sElevateCasts >= 3);
            DtSavCond(id + 0x130u, 11.2f, "Jump 4", () => encounter.m01sElevateCasts >= 4,
                exit: ExitDtSav("ElevateAndEviscerate", "ElevateAndEviscerateHint", "ElevateAndEviscerateShockwave"));
            M01SBiscuitMaker(id + 0x200u, 5.5f);
            M01SGrimalkinGale(id + 0x300u, 4f);
        }

        void M01SMouser2(uint id, float delay)
        {
            M01SMouserCore(id, delay);
            DtSavCastStartMulti(id + 0x100u, [38039u, 38041u], 8.4f, "",
                enter: EnterDtSav("ElevateAndEviscerate", "ElevateAndEviscerateHint", "ElevateAndEviscerateShockwave", "Overshadow"));
            DtSavCond(id + 0x101u, 4.7f, "Jump 1", () => encounter.m01sElevateCasts >= 1, enter: EnterDtSav("SplinteringNails"));
            DtSavCastEnd(id + 0x102u, 0.3f);
            DtSavCastStartMulti(id + 0x110u, [38039u, 38041u], 7.4f);
            DtSavCond(id + 0x111u, 4.7f, "Jump 2", () => encounter.m01sElevateCasts >= 2);
            DtSavCastEnd(id + 0x112u, 0.3f);
            DtSavCastStartMulti(id + 0x120u, [38039u, 38041u], 7.4f);
            DtSavCond(id + 0x121u, 4.7f, "Jump 3", () => encounter.m01sElevateCasts >= 3);
            DtSavCastEnd(id + 0x122u, 0.3f);
            DtSavCastStartMulti(id + 0x130u, [38039u, 38041u], 7.4f);
            DtSavCond(id + 0x131u, 4.7f, "Jump 4", () => encounter.m01sElevateCasts >= 4);
            DtSavCastEnd(id + 0x132u, 0.3f);
            M01SBiscuitMaker(id + 0x200u, 5.3f,
                extraExit: ExitDtSav("Overshadow", "SplinteringNails", "ElevateAndEviscerate", "ElevateAndEviscerateHint", "ElevateAndEviscerateShockwave"));
            M01SGrimalkinGale(id + 0x300u, 5.1f);
        }

        void M01SMouser3(uint id, float delay)
        {
            DtSavCast(id, 39822u, delay, 8f, "", enter: EnterDtSav("Mouser"));
            DtSavCond(id + 0x10u, 1.5f, "Tiles start", () => encounter.m01sMouserNumCasts >= 4);
            DtSavCond(id + 0x11u, 1f, "", () => encounter.m01sMouserNumCasts >= 8);
            DtSavCond(id + 0x12u, 1f, "", () => encounter.m01sMouserNumCasts >= 12);
            DtSavCond(id + 0x13u, 1f, "", () => encounter.m01sMouserNumCasts >= 16);
            DtSavCond(id + 0x14u, 1f, "", () => encounter.m01sMouserNumCasts >= 20);
            DtSavCond(id + 0x15u, 1f, "", () => encounter.m01sMouserNumCasts >= 24);
            DtSavCond(id + 0x16u, 1f, "", () => encounter.m01sMouserNumCasts >= 28);
            DtSavCond(id + 0x17u, 1f, "Enrage", () => encounter.m01sMouserNumCasts >= 32);
        }

        void M01SRainingCats(uint id, float delay)
        {
            DtSavCast(id, 39611u, delay, 6f, "", enter: EnterDtSav("RainingCatsTether", "RainingCatsStack"));
            DtSavCond(id + 2u, 0.8f, "Limit cut 1", () => encounter.m01sRainingCasts > 0);
            DtSavCast(id + 0x10u, 39612u, 0.3f, 5f);
            DtSavCond(id + 0x12u, 0.8f, "Limit cut 2", () => encounter.m01sRainingCasts > 2);
            DtSavCast(id + 0x20u, 39612u, 0.3f, 5f);
            DtSavCond(id + 0x22u, 0.8f, "Limit cut 3", () => encounter.m01sRainingCasts > 4);
            DtSavCast(id + 0x30u, 39613u, 0.3f, 5f);
            DtSavCond(id + 0x32u, 0.8f, "Limit cut 4", () => encounter.m01sRainingCasts > 6,
                exit: ExitDtSav("RainingCatsStack", "RainingCatsTether"));
        }

        void M01SPredaceousPounce(uint id, float delay)
        {
            DtSavCast(id, 37957u, delay, 3f);
            DtSavCond(id + 0x10u, 4.8f, "", () => encounter.m01sPounceAoes.Count > 0, enter: EnterDtSav("PredaceousPounce"));
            DtSavCond(id + 0x20u, 13.5f, "Jumps start", () => encounter.m01sPounceCasts > 0);
            DtSavCastMulti(id + 0x30u, [37942u, 37945u], 0.2f, 5f, "", enter: EnterDtSav("OneTwoPawBoss"));
            DtSavCond(id + 0x40u, 1f, "Cleave 1", () => encounter.m01sOneTwoBossCasts > 0, exit: ExitDtSav("PredaceousPounce"));
            DtSavCond(id + 0x41u, 3f, "Cleave 2", () => encounter.m01sOneTwoBossCasts > 1, exit: ExitDtSav("OneTwoPawBoss"));
        }
    }

    // =========================================================================
    // M02S Honey B. Lovely
    // =========================================================================
    private void BuildM02SHoneyBLovely()
    {
        M02SCallMeHoney(0u, 5.2f);
        M02SDropSplash(0x10000u, 2.1f, false);
        M02SDropSplash(0x20000u, 1.0f, true);
        M02SStingTankbuster(0x30000u, 3.0f);
        M02SBeat1(0x40000u, 10.5f);
        M02SStingTankbuster(0x50000u, 10.2f);
        M02SAlarmPheromones1(0x60000u, 4.2f);
        M02SBeat2(0x70000u, 7.8f);
        M02SAlarmPheromones2(0x80000u, 13.5f);
        M02SBeat3(0x90000u, 11.3f);
        M02SStingTankbuster(0xA0000u, 9.2f);
        M02SRottenHeart(0xB0000u, 11.4f);
        DtSavCast(0xC0000u, 37303u, 12.2f, 10f, "Enrage");

        void M02SCallMeHoney(uint id, float delay, string name = "Raidwide", Action? extraExit = null)
            => DtSavCast(id, 37251u, delay, 5f, name, exit: extraExit, hints: ScriptTimelineHint.Raidwide);

        bool VenomActive() => encounter.m02sVenomStacks.Count != 0 || encounter.m02sVenomSpreads.Count != 0;

        void M02SInOutResolve(uint id, float delay)
        {
            DtSavCastMulti(id, [37254u, 37255u], delay, 5.5f, "", enter: EnterDtSav("HoneyBeeline", "TemptingTwist"));
            DtSavCond(id + 2u, 0.7f, "In/out", () => encounter.m02sBeelineCasts > 0 || encounter.m02sTwistCasts > 0,
                exit: ExitDtSav("HoneyBeeline", "TemptingTwist"));
            DtSavCond(id + 3u, 4.5f, "Pairs/spread", () => !VenomActive(),
                enter: EnterDtSav("PoisonCloudSplinter"), exit: ExitDtSav("DropSplashOfVenom", "PoisonCloudSplinter"));
        }

        void M02SInOutBeatResolve(uint id, float delay)
        {
            DtSavCastMulti(id, [39692u, 39693u], delay, 5.5f, "", enter: EnterDtSav("HoneyBeelineBeat", "TemptingTwistBeat"));
            DtSavCond(id + 2u, 0.7f, "In/out", () => encounter.m02sBeelineBeatCasts > 0 || encounter.m02sTwistBeatCasts > 0,
                exit: ExitDtSav("HoneyBeelineBeat", "TemptingTwistBeat"));
            DtSavCond(id + 3u, 4.5f, "Pairs/spread", () => !VenomActive(),
                enter: EnterDtSav("SweetheartSplinter"), exit: ExitDtSav("DropSplashOfVenom", "SweetheartSplinter"));
        }

        void M02SDropSplash(uint id, float delay, bool shortDelay)
        {
            DtSavCastMulti(id, [37252u, 37253u], delay, 5f, "", enter: EnterDtSav("DropSplashOfVenom"));
            M02SInOutResolve(id + 0x10u, shortDelay ? 2.1f : 5.5f);
        }

        void M02SStingTankbuster(uint id, float delay, Action? extraExit = null)
        {
            DtSavCastStartMulti(id, [37275u, 37276u], delay, "", enter: EnterDtSav("StingingSlash", "KillerSting"));
            DtSavCastEnd(id + 1u, 4f);
            DtSavCond(id + 2u, 1f, "Tankbuster", () => encounter.m02sStingCasts > 0 || encounter.m02sKillerSting.NumCasts > 0,
                exit: BothDtSav(ExitDtSav("StingingSlash", "KillerSting"), extraExit), hints: ScriptTimelineHint.Tankbuster);
        }

        void M02SStageComboResolve(uint id, float delay, bool activate)
        {
            DtSavCastEnd(id, delay, "", enter: activate ? EnterDtSav("StageCombo") : null);
            DtSavCond(id + 1u, 1.2f, "In/out", () => encounter.m02sStageCasts > 0);
            DtSavCond(id + 2u, 3.0f, "Cross", () => encounter.m02sStageCasts > 5);
            DtSavCond(id + 3u, 3.3f, "Out/in", () => encounter.m02sStageCasts > 6, exit: ExitDtSav("StageCombo"));
        }

        void M02SStageCombo(uint id, float delay)
        {
            DtSavCastStartMulti(id, [37292u, 37293u], delay);
            M02SStageComboResolve(id + 1u, 5f, true);
        }

        void M02SBeat1(uint id, float delay)
        {
            DtSavCast(id, 39972u, delay, 2f);
            DtSavCond(id + 2u, 6.3f, "Beat 1 raidwide", () => encounter.m02sBeat1Casts > 0,
                enter: EnterDtSav("HoneyBLiveBeat1"), exit: ExitDtSav("HoneyBLiveBeat1"), hints: ScriptTimelineHint.Raidwide);
            M02SStageCombo(id + 0x100u, 2.9f);
            DtSavCast(id + 0x200u, 37279u, 4.2f, 4f);
            DtSavCond(id + 0x210u, 2.2f, "", () => encounter.m02sFractureTowers.Count > 0, enter: EnterDtSav("HoneyBLiveHearts", "Fracture1"));
            DtSavCond(id + 0x220u, 8f, "First tower", () => encounter.m02sFractureCasts > 0);
            DtSavCond(id + 0x230u, 20f, "Last tower", () => encounter.m02sFractureCasts >= 11, exit: ExitDtSav("Fracture1"));
            DtSavCast(id + 0x300u, 39805u, 0.1f, 3f, "", enter: EnterDtSav("Loveseeker"));
            DtSavCond(id + 0x302u, 1f, "Out", () => encounter.m02sLoveseekerCasts > 0, enter: EnterDtSav("SweetheartsS"), exit: ExitDtSav("Loveseeker"));
            DtSavCast(id + 0x400u, 37279u, 9.2f, 4f);
            DtSavCond(id + 0x410u, 1.1f, "", () => encounter.m02sHeartsickStacks.Count > 0, enter: EnterDtSav("Heartsick1"));
            DtSavCond(id + 0x420u, 7.1f, "Stack", () => encounter.m02sHeartsickFinished > 0, exit: ExitDtSav("Heartsick1", "HoneyBLiveHearts"));
            M02SStageCombo(id + 0x500u, 5.2f);
            DtSavCast(id + 0x600u, 37263u, 6.2f, 5f, "Beat 1 end raidwide", exit: ExitDtSav("SweetheartsS"), hints: ScriptTimelineHint.Raidwide);
        }

        void M02SAlarmPheromones1(uint id, float delay)
        {
            DtSavCast(id, 37245u, delay, 3f);
            DtSavCond(id + 0x10u, 3.6f, "", () => encounter.m02sBlindingBaits.Count > 0, enter: EnterDtSav("BlindingLoveBait"));
            DtSavCond(id + 0x20u, 7f, "Baited charges start", () => encounter.m02sBlindingBaitCasts > 0);
            DtSavCond(id + 0x30u, 18f, "Baited charges end", () => encounter.m02sBlindingBaitCasts >= 16, exit: ExitDtSav("BlindingLoveBait"));
        }

        void M02SBeat2(uint id, float delay)
        {
            DtSavCast(id, 39973u, delay, 2f);
            DtSavCond(id + 2u, 6.3f, "Beat 2 raidwide", () => encounter.m02sBeat2Casts > 0,
                enter: EnterDtSav("HoneyBLiveBeat2"), exit: ExitDtSav("HoneyBLiveBeat2"), hints: ScriptTimelineHint.Raidwide);
            DtSavCastMulti(id + 0x10u, [39688u, 39689u], 2.8f, 5f, "", enter: EnterDtSav("DropSplashOfVenom"));
            DtSavCast(id + 0x100u, 37279u, 6.2f, 4f);
            DtSavCond(id + 0x110u, 1.1f, "Puddles bait start", () => encounter.m02sHeartsickStacks.Count > 0,
                enter: EnterDtSav("HoneyBLiveHearts", "Heartsick2"));
            DtSavCond(id + 0x120u, 6.1f, "", () => encounter.m02sFractureTowers.Count > 0,
                enter: EnterDtSav("HeartStruck", "Heartsore", "Fracture2"));
            DtSavCond(id + 0x130u, 1f, "Stacks", () => encounter.m02sHeartsickFinished > 0, exit: ExitDtSav("Heartsick2"));
            DtSavCond(id + 0x140u, 6f, "Spreads", () => encounter.m02sHeartsoreFinished > 0, exit: ExitDtSav("HeartStruck", "Heartsore"));
            DtSavCond(id + 0x150u, 1f, "Towers", () => encounter.m02sFractureCasts > 0, exit: ExitDtSav("Fracture2", "HoneyBLiveHearts"));
            M02SInOutBeatResolve(id + 0x200u, 3.7f);
            DtSavCast(id + 0x300u, 37263u, 4f, 5f, "Beat 2 end raidwide", hints: ScriptTimelineHint.Raidwide);
        }

        void M02SAlarmPheromones2(uint id, float delay)
        {
            DtSavCastMulti(id, [37252u, 37253u], delay, 5f, "", enter: EnterDtSav("DropSplashOfVenom"));
            DtSavCast(id + 0x100u, 37245u, 2.1f, 3f);
            DtSavCast(id + 0x110u, 37268u, 3.2f, 4.7f, "", enter: EnterDtSav("PoisonStingBait", "PoisonStingVoidzone", "BlindingLoveCharge1", "BlindingLoveCharge2"));
            DtSavCond(id + 0x120u, 1.3f, "Puddle drop 1", () => encounter.m02sPoisonCasts > 0);
            DtSavCond(id + 0x130u, 5.0f, "Puddle drop 2", () => encounter.m02sPoisonCasts > 2);
            DtSavCond(id + 0x140u, 5.0f, "Puddle drop 3", () => encounter.m02sPoisonCasts > 4);
            DtSavCond(id + 0x150u, 5.0f, "Puddle drop 4", () => encounter.m02sPoisonCasts > 6, exit: ExitDtSav("PoisonStingBait"));
            DtSavCast(id + 0x200u, 37288u, 5f, 4f, "", enter: EnterDtSav("BeeSting"));
            DtSavCond(id + 0x210u, 1f, "Role stacks", () => encounter.m02sBeeFinished > 0, exit: ExitDtSav("BeeSting"));
            M02SStingTankbuster(id + 0x300u, 3.1f, extraExit: ExitDtSav("PoisonStingVoidzone", "BlindingLoveCharge1", "BlindingLoveCharge2"));
            M02SInOutResolve(id + 0x400u, 6.8f);
        }

        void M02SBeat3(uint id, float delay)
        {
            DtSavCast(id, 39974u, delay, 2f);
            DtSavCond(id + 2u, 6.3f, "Beat 3 raidwide", () => encounter.m02sBeat3Casts > 0,
                enter: EnterDtSav("HoneyBLiveBeat3", "HoneyBLiveBeat3BigBurst"), exit: ExitDtSav("HoneyBLiveBeat3"), hints: ScriptTimelineHint.Raidwide);
            DtSavCastMulti(id + 0x10u, [39688u, 39689u], 1.9f, 5f, "", enter: EnterDtSav("DropSplashOfVenom"));
            M02SStageCombo(id + 0x100u, 2.1f);
            DtSavCond(id + 0x110u, 4.6f, "Defamations 1", () => encounter.m02sBurstCasts > 0, enter: EnterDtSav("Fracture3"));
            DtSavCastStartMulti(id + 0x120u, [37292u, 37293u], 2.6f);
            DtSavCond(id + 0x121u, 0.8f, "Towers 1", () => encounter.m02sFractureCasts > 0,
                enter: EnterDtSav("StageCombo"), exit: ExitDtSav("Fracture3"));
            M02SStageComboResolve(id + 0x122u, 4.2f, false);
            DtSavCond(id + 0x130u, 5.0f, "Defamations 2", () => encounter.m02sBurstCasts > 4, enter: EnterDtSav("Fracture3"));
            DtSavCond(id + 0x140u, 3.0f, "Towers 2", () => encounter.m02sFractureCasts > 0,
                exit: ExitDtSav("Fracture3", "HoneyBLiveBeat3BigBurst"));
            M02SInOutBeatResolve(id + 0x200u, 4.2f);
            DtSavCast(id + 0x300u, 37263u, 3f, 5f, "Beat 3 end raidwide", hints: ScriptTimelineHint.Raidwide);
        }

        void M02SRottenHeart(uint id, float delay)
        {
            DtSavCast(id, 37290u, delay, 1f);
            DtSavCond(id + 2u, 3.6f, "Nisi start raidwide", () => encounter.m02sRottenHeartCasts > 0,
                enter: EnterDtSav("RottenHeart", "RottenHeartBigBurst"), exit: ExitDtSav("RottenHeart"), hints: ScriptTimelineHint.Raidwide);
            M02SCallMeHoney(id + 0x10u, 11.5f, "Raidwide 1");
            M02SCallMeHoney(id + 0x20u, 12.2f, "Raidwide 2");
            M02SCallMeHoney(id + 0x30u, 12.2f, "Raidwide 3");
            M02SCallMeHoney(id + 0x40u, 12.2f, "Raidwide 4", extraExit: ExitDtSav("RottenHeartBigBurst"));
        }
    }

    // =========================================================================
    // M03S Brute Bomber
    // =========================================================================
    private void BuildM03SBruteBomber()
    {
        M03SBrutalImpact(0u, 6.2f, 4);
        M03SKnuckleSandwich(0x10000u, 1.1f, 4);
        M03SLariat(0x20000u, 6.8f, true, false);
        M03SDiveboom(0x30000u, 2.9f, true, false);
        M03SBrutalImpact(0x40000u, 3.2f, 4);
        M03SBarbarousBarrage1(0x50000u, 9.2f);

        M03SDopingLariat(0x100000u, 9.8f);
        M03SDiveboom(0x110000u, 2.9f, false, true);
        M03SBrutalImpact(0x120000u, 3.2f, 6);
        M03SKnuckleSandwich(0x130000u, 1.1f, 6);
        M03STagTeam(0x140000u, 8.8f);
        M03SLariat(0x150000u, 1.2f, true, true);
        M03SBrutalImpact(0x160000u, 2.4f, 6);
        M03SFinalFusedown(0x170000u, 10.3f);
        M03SDiveboom(0x180000u, 0.1f, true, true);
        M03SFusefield(0x190000u, 11.8f);
        M03SKnuckleSandwich(0x1A0000u, 1.5f, 6);

        M03SBombarianSpecial(0x200000u, 7.8f);
        M03SFusesOfFury(0x210000u, 7.7f);
        M03SDiveboom(0x220000u, 1.3f, true, true);
        M03SBrutalImpact(0x230000u, 4.2f, 8);
        M03SKnuckleSandwich(0x240000u, 1.1f, 8);
        M03SFuseOrFoe(0x250000u, 7.8f);
        M03SBrutalImpact(0x260000u, 2.4f, 8);
        M03SBarbarousBarrage2(0x270000u, 8.2f);
        M03SKnuckleSandwich(0x280000u, 10.2f, 8);

        M03SSpecialBombarianSpecial(0x300000u, 11.1f);

        void M03SBrutalImpact(uint id, float delay, int count)
        {
            DtSavCast(id, 37925u, delay, 5f, "Raidwide hit 1", hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x10u, 1.1f * (count - 1) - 0.1f, $"Raidwide hit {count}",
                () => encounter.m03sBrutalImpactCasts >= count - 1,
                enter: EnterDtSav("BrutalImpact"), exit: ExitDtSav("BrutalImpact"), hints: ScriptTimelineHint.Raidwide);
        }

        void M03SKnuckleSandwich(uint id, float delay, int count)
        {
            DtSavCast(id, 37923u, delay, 5f, "Shared tankbuster hit 1", enter: EnterDtSav("KnuckleSandwich"), hints: ScriptTimelineHint.Tankbuster);
            DtSavCond(id + 0x10u, 1.1f * (count - 1) - 0.1f, $"Shared tankbuster hit {count}",
                () => encounter.m03sKnuckle.NumCasts >= count, exit: ExitDtSav("KnuckleSandwich"), hints: ScriptTimelineHint.Tankbuster);
        }

        void M03SLariatResolve(uint id, float delay, bool allowOut, bool allowIn, bool activate)
        {
            var rules = new List<string>(5);
            if (allowOut) rules.Add("OctupleLariatOut");
            if (allowIn) rules.Add("OctupleLariatIn");
            if (allowOut) rules.Add("QuadrupleLariatOut");
            if (allowIn) rules.Add("QuadrupleLariatIn");
            rules.Add("BlazingLariat");
            var arr = rules.ToArray();
            DtSavCastEnd(id, delay, "", enter: activate ? EnterDtSav(arr) : null);
            DtSavCond(id + 1u, 0.8f, $"{(!allowIn ? "Out" : !allowOut ? "In" : "In/Out")} + Spread/Pairs",
                () => encounter.m03sBlazingCasts > 0, exit: ExitDtSav(arr));
        }

        void M03SLariat(uint id, float delay, bool allowOut, bool allowIn)
        {
            DtSavCastStartMulti(id, [37848u, 37849u, 37850u, 37851u], delay);
            M03SLariatResolve(id + 1u, 6.2f, allowOut, allowIn, true);
        }

        void M03SDiveboom(uint id, float delay, bool allowProx, bool allowKb)
        {
            var enterRules = new List<string>(5);
            var exitRules = new List<string>(4);
            if (allowProx) { enterRules.Add("OctoboomDiveProximity"); exitRules.Add("OctoboomDiveProximity"); }
            if (allowKb) { enterRules.Add("OctoboomDiveKnockback"); exitRules.Add("OctoboomDiveKnockback"); }
            if (allowProx) { enterRules.Add("QuadroboomDiveProximity"); exitRules.Add("QuadroboomDiveProximity"); }
            if (allowKb) { enterRules.Add("QuadroboomDiveKnockback"); exitRules.Add("QuadroboomDiveKnockback"); }
            enterRules.Add("Diveboom");
            DtSavCastMulti(id, [37854u, 37855u, 37856u, 37857u], delay, 7.2f, "", enter: EnterDtSav([.. enterRules]));
            DtSavCond(id + 2u, 0.8f, !allowKb ? "Proximity" : !allowProx ? "Knockback" : "Proximity/Knockback",
                () => encounter.m03sProxOctCasts > 0 || encounter.m03sKbOctCasts > 0 || encounter.m03sProxQuadCasts > 0 || encounter.m03sKbQuadCasts > 0,
                exit: ExitDtSav([.. exitRules]));
            DtSavCond(id + 3u, 3.3f, "Spread/Pairs",
                () => encounter.m03sDiveStacks.Count == 0 && encounter.m03sDiveSpreads.Count == 0,
                exit: ExitDtSav("Diveboom"));
        }

        void M03SDopingLariat(uint id, float delay)
        {
            DtSavCast(id, 37895u, delay, 4f);
            M03SLariat(id + 0x1000u, 27.2f, false, true);
        }

        void M03SBarbarousBarrage1(uint id, float delay)
        {
            DtSavCast(id, 37883u, delay, 4f);
            DtSavCond(id + 0x10u, 1f, "", () => encounter.m03sBarrageState != 0, enter: EnterDtSav("BarbarousBarrageTowers"));
            DtSavCond(id + 0x20u, 10.1f, "Cardinal towers", () => encounter.m03sBarrageState >= 3, enter: EnterDtSav("BarbarousBarrageKnockback"));
            DtSavCastStart(id + 0x30u, 37886u, 2.2f);
            DtSavCond(id + 0x31u, 0.8f, "Corner towers", () => encounter.m03sBarrageState >= 4, enter: EnterDtSav("BarbarousBarrageMurderousMist"));
            DtSavCond(id + 0x40u, 3f, "Center tower", () => encounter.m03sBarrageState >= 5,
                exit: ExitDtSav("BarbarousBarrageKnockback", "BarbarousBarrageTowers"));
            DtSavCastEnd(id + 0x50u, 2.2f, "Cleave", exit: ExitDtSav("BarbarousBarrageMurderousMist"));
        }

        void M03STagTeam(uint id, float delay)
        {
            DtSavCast(id, 37863u, delay, 4f);
            DtSavCast(id + 0x10u, 37861u, 2.2f, 7f, "", enter: EnterDtSav("TagTeamLariatCombo"));
            DtSavCond(id + 0x20u, 3.2f, "", () => encounter.m03sTagAoes.Count > 0);
            DtSavCond(id + 0x30u, 6.1f, "Chain cleaves 1", () => encounter.m03sTagCasts > 0);
            DtSavCond(id + 0x40u, 4.3f, "Chain cleaves 2", () => encounter.m03sTagAoes.Count == 0, exit: ExitDtSav("TagTeamLariatCombo"));
        }

        void M03SFinalFusedown(uint id, float delay)
        {
            DtSavCast(id, 37894u, delay, 4f, "", enter: () =>
            {
                encounter.ActivateDawntrailSavageRule("FinalFusedownSelfDestruct");
                encounter.ActivateDawntrailSavageRule("FinalFusedownExplosion");
                encounter.M03SShowFusedownExplosion();
            });
            DtSavCond(id + 0x10u, 12.2f, "Bombs + spreads 1", () => encounter.m03sFusedownSelfCasts > 0);
            DtSavCond(id + 0x20u, 5f, "Bombs + spreads 2", () => encounter.m03sFusedownSelfCasts > 4,
                exit: ExitDtSav("FinalFusedownSelfDestruct", "FinalFusedownExplosion"));
        }

        void M03SFusefield(uint id, float delay)
        {
            DtSavCast(id, 37870u, delay, 4f, "", enter: EnterDtSav("FusefieldVoidzone", "Fusefield"));
            DtSavCast(id + 0x10u, 37871u, 3.2f, 3f);
            DtSavCond(id + 0x20u, 3.9f, "Fuses start", () => encounter.m03sFusefieldActive);
            DtSavCond(id + 0x30u, 40f, "Fuses resolve", () => !encounter.m03sFusefieldActive, exit: ExitDtSav("FusefieldVoidzone", "Fusefield"));
        }

        void M03SBombarianSpecial(uint id, float delay)
        {
            DtSavCast(id, 37927u, delay, 4f);
            DtSavCastMulti(id + 0x10u, [38738u, 37898u], 13.4f, 6f, "", enter: EnterDtSav("BombarianSpecial"));
            DtSavCond(id + 0x20u, 1f, "", () => encounter.m03sBombarianRwCasts >= 1,
                enter: EnterDtSav("BombarianSpecialRaidwide", "BombarianSpecialOut"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x21u, 1.5f, "", () => encounter.m03sBombarianRwCasts >= 2, hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x22u, 2.0f, "", () => encounter.m03sBombarianRwCasts >= 3, hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x23u, 2.2f, "", () => encounter.m03sBombarianRwCasts >= 4, hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x24u, 1.3f, "", () => encounter.m03sBombarianRwCasts >= 5, hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x25u, 1.8f, "Out", () => encounter.m03sBombarianOutCasts > 0, exit: ExitDtSav("BombarianSpecialOut"));
            DtSavCond(id + 0x26u, 2.5f, "In", () => encounter.m03sBombarianInCasts > 0, enter: EnterDtSav("BombarianSpecialIn"), exit: ExitDtSav("BombarianSpecialIn"));
            DtSavCond(id + 0x27u, 1.7f, "", () => encounter.m03sBombarianRwCasts >= 6,
                enter: EnterDtSav("BombarianSpecialAOE", "BombarianSpecialKnockback"), exit: ExitDtSav("BombarianSpecialRaidwide"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x28u, 6.5f, "Knockback", () => encounter.m03sBombarianKbCasts > 0, exit: ExitDtSav("BombarianSpecialAOE", "BombarianSpecialKnockback"));
            DtSavCond(id + 0x30u, 3.6f, "Spread/Pairs", () => encounter.m03sBombarianMech == 0,
                enter: () => encounter.M03SPrepareBombarian(3.6f), exit: ExitDtSav("BombarianSpecial"));
        }

        void M03SFusesOfFury(uint id, float delay)
        {
            DtSavCast(id, 37887u, delay, 4f, "", enter: EnterDtSav("FinalFusedownSelfDestruct"));
            DtSavCast(id + 0x10u, 37863u, 2.1f, 4f);
            DtSavCast(id + 0x20u, 37861u, 3.2f, 7f, "", enter: EnterDtSav("TagTeamLariatCombo"));
            DtSavCond(id + 0x30u, 2.8f, "Bombs 1", () => encounter.m03sFusedownSelfCasts > 0);
            DtSavCastStart(id + 0x40u, 39895u, 4f);
            DtSavCond(id + 0x50u, 1f, "Bombs 2", () => encounter.m03sFusedownSelfCasts > 4, exit: ExitDtSav("FinalFusedownSelfDestruct"));
            DtSavCastEnd(id + 0x60u, 7f, "Cone + chain cleaves 1");
            DtSavCond(id + 0x70u, 4.4f, "Chain cleaves 2", () => encounter.m03sTagAoes.Count == 0, exit: ExitDtSav("TagTeamLariatCombo"));
        }

        void M03SFuseOrFoe(uint id, float delay)
        {
            DtSavCast(id, 37891u, delay, 4f, "", enter: EnterDtSav("FinalFusedownExplosion"));
            DtSavCastMulti(id + 0x10u, [37916u, 37917u], 3.6f, 5.5f, "", enter: EnterDtSav("InfernalSpin", "ExplosiveRain"));
            DtSavCond(id + 0x20u, 0.5f, "Rotation + circles start", () => encounter.m03sSpinCasts > 0);
            DtSavCond(id + 0x30u, 4f, "", () => encounter.m03sRainCasts >= 4);
            DtSavCond(id + 0x40u, 3.6f, "", () => encounter.m03sRainCasts >= 6, exit: ExitDtSav("InfernalSpin"));
            DtSavCond(id + 0x41u, 0.4f, "", () => encounter.m03sRainCasts >= 8);
            DtSavCond(id + 0x50u, 3.2f, "Bombs 1", () => encounter.m03sFusedownExpCasts > 0, enter: () => encounter.M03SShowFusedownExplosion());
            DtSavCond(id + 0x51u, 0.4f, "", () => encounter.m03sRainCasts >= 10);
            DtSavCastStartMulti(id + 0x100u, [37848u, 37849u, 37850u, 37851u], 3.2f);
            DtSavCond(id + 0x110u, 0.8f, "", () => encounter.m03sRainCasts >= 12,
                enter: EnterDtSav("OctupleLariatOut", "OctupleLariatIn", "QuadrupleLariatOut", "QuadrupleLariatIn", "BlazingLariat"),
                exit: ExitDtSav("ExplosiveRain"));
            DtSavCond(id + 0x120u, 0.6f, "Bombs 2", () => encounter.m03sFusedownExpCasts >= 2, exit: ExitDtSav("FinalFusedownExplosion"));
            M03SLariatResolve(id + 0x130u, 4.8f, true, true, false);
        }

        void M03SBarbarousBarrage2(uint id, float delay)
        {
            DtSavCast(id, 37883u, delay, 4f);
            DtSavCond(id + 0x10u, 1f, "", () => encounter.m03sBarrageState != 0, enter: EnterDtSav("BarbarousBarrageTowers"));
            DtSavCond(id + 0x20u, 10.1f, "Cardinal towers", () => encounter.m03sBarrageState >= 3, enter: EnterDtSav("BarbarousBarrageKnockback"));
            DtSavCond(id + 0x30u, 3f, "Corner towers", () => encounter.m03sBarrageState >= 4);
            DtSavCastStartMulti(id + 0x40u, [39656u, 39657u, 39658u, 39659u], 0.2f);
            DtSavCond(id + 0x41u, 2.8f, "Center tower", () => encounter.m03sBarrageState >= 5,
                enter: EnterDtSav("BarbarousBarrageLariatCombo"), exit: ExitDtSav("BarbarousBarrageKnockback", "BarbarousBarrageTowers"));
            DtSavCastEnd(id + 0x42u, 2.1f);
            DtSavCond(id + 0x43u, 1.2f, "Charge 1", () => encounter.m03sBarrageLariatCasts >= 1);
            DtSavCastMulti(id + 0x50u, [39660u, 39661u, 39662u, 39663u], 1.3f, 3f);
            DtSavCond(id + 0x52u, 0.1f, "Charge 2", () => encounter.m03sBarrageLariatCasts >= 2, exit: ExitDtSav("BarbarousBarrageLariatCombo"));
        }

        void M03SSpecialBombarianSpecial(uint id, float delay)
        {
            DtSavCast(id, 39320u, delay, 4f);
            DtSavCast(id + 0x10u, 37931u, 13.4f, 6f);
            DtSavCond(id + 0x20u, 1f, "", () => encounter.m03sBombarianRwCasts >= 1,
                enter: EnterDtSav("BombarianSpecialRaidwide", "SpecialBombarianSpecialOut"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x21u, 1.5f, "", () => encounter.m03sBombarianRwCasts >= 2, hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x22u, 2.0f, "", () => encounter.m03sBombarianRwCasts >= 3, hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x23u, 2.2f, "", () => encounter.m03sBombarianRwCasts >= 4, hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x24u, 1.3f, "", () => encounter.m03sBombarianRwCasts >= 5, exit: ExitDtSav("BombarianSpecialRaidwide"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x25u, 1.8f, "Out", () => encounter.m03sSpecialOutCasts > 0, exit: ExitDtSav("SpecialBombarianSpecialOut"));
            DtSavCond(id + 0x26u, 2.5f, "In", () => encounter.m03sSpecialInCasts > 0, enter: EnterDtSav("SpecialBombarianSpecialIn"), exit: ExitDtSav("SpecialBombarianSpecialIn"));
            Add(id + 0x30u, 2.7f, "Enrage", () => encounter.Primary?.Actor.Targetable == false);
        }
    }

    // =========================================================================
    // M05S Dancing Green
    // =========================================================================
    private void BuildM05SDancingGreen()
    {
        M05SDeepCut(0u, 9.1f);
        M05SFlipToABSideSnapTwist(0x10000u, 7.8f);
        M05SCelebrateGoodTimes(0x20000u, 0.9f);
        M05SDiscoInfernal1(0x30000u, 8.4f);
        M05SCelebrateGoodTimes(0x40000u, 0.9f);
        M05SDeepCut(0x50000u, 2.1f);
        M05SGetDownLetsDance(0x60000u, 8f);
        M05SFlipToABSideRideTheWaves(0x70000u, 14.2f);
        M05SDeepCut(0x80000u, 1.9f);
        M05SCelebrateGoodTimes(0x90000u, 1.5f);
        M05SFrogtourage1(0xA0000u, 15.6f);
        M05SDiscoInfernal2(0xB0000u, 3.5f);
        M05SCelebrateGoodTimes(0xC0000u, 0.9f);
        M05SGetDownLetsDanceRemix(0xD0000u, 8.6f);
        M05SFrogtourage2(0xE0000u, 26.6f);
        M05SDeepCut(0xF0000u, 1.8f);
        M05SFunkyFloor2(0x100000u, 10.8f);
        M05SCelebrateGoodTimes(0x110000u, 1.5f);
        M05SCelebrateGoodTimes(0x120000u, 5.2f);
        Add(0x130000u, 35.5f, "Enrage", () => false);

        void M05SDeepCut(uint id, float delay)
        {
            DtSavCond(id, delay, "Tankbusters appear", () => encounter.m05sDeepCutBaits.Count != 0,
                enter: EnterDtSav("DeepCut"));
            DtSavCond(id + 0x10u, 5.7f, "Tankbuster resolve", () => encounter.m05sDeepCutCasts != 0,
                exit: ExitDtSav("DeepCut"), hints: ScriptTimelineHint.Tankbuster);
        }

        void M05SCelebrateGoodTimes(uint id, float delay)
            => DtSavCast(id, 42787u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void M05SFlipToABSideSnapTwist(uint id, float delay)
        {
            DtSavCond(id, delay, "Select stack kind", () => encounter.m05sFlipCasts != 0,
                enter: EnterDtSav("TwoThreeFourSnapTwistDropTheNeedle", "FlipToABSide"),
                exit: () => encounter.M05SSetFlipActivation(16.2d));
            DtSavCond(id + 0x10u, 11f, "Half room cleave 1", () => encounter.m05sSnapTwistCasts != 0);
            DtSavCond(id + 0x20u, 3.5f, "Half room cleave 2", () => encounter.m05sSnapTwistCasts == 3);
            DtSavCond(id + 0x30u, 1.7f, "Stack resolves", () => encounter.m05sFlipSource == null,
                exit: () =>
                {
                    encounter.ActivateDawntrailSavageRule("TwoThreeFourSnapTwistDropTheNeedle");
                    encounter.ActivateDawntrailSavageRule("FlipToABSide");
                });
            DtSavCond(id + 0x40u, 2.9f, "Store opposite stack kind", () => encounter.m05sFlipCasts != 0,
                exit: () => encounter.M05SSetFlipActivation(16.2d));
            DtSavCond(id + 0x50u, 11f, "Half room cleave 1", () => encounter.m05sSnapTwistCasts != 0);
            DtSavCond(id + 0x60u, 3.5f, "Half room cleave 2", () => encounter.m05sSnapTwistCasts == 3);
            DtSavCond(id + 0x70u, 1.7f, "Stack resolves", () => encounter.m05sFlipSource == null,
                exit: ExitDtSav("TwoThreeFourSnapTwistDropTheNeedle", "FlipToABSide"));
        }

        void M05SDiscoInfernal1(uint id, float delay)
        {
            DtSavCast(id, 42838u, delay, 4f, "Raidwide",
                enter: EnterDtSav("FunkyFloor", "Spotlights1"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x10u, 5.2f, "Checkerboard 1", () => encounter.m05sFunkyFloorCasts != 0,
                enter: EnterDtSav("InsideOutOutsideIn"));
            DtSavCond(id + 0x20u, 4f, "Checkerboard 2", () => encounter.m05sFunkyFloorCasts == 2);
            DtSavCond(id + 0x30u, 4f, "Checkerboard 3", () => encounter.m05sFunkyFloorCasts == 3);
            DtSavCond(id + 0x40u, 0.1f, "In/Out 1", () => encounter.m05sInOutAoes.Count == 1);
            DtSavCond(id + 0x50u, 2.4f, "In/Out 2", () => encounter.m05sInOutAoes.Count == 0,
                exit: ExitDtSav("InsideOutOutsideIn"));
            DtSavCond(id + 0x60u, 1.6f, "Checkerboard 4", () => encounter.m05sFunkyFloorCasts == 4);
            DtSavCond(id + 0x70u, 0.9f, "Select stack kind", () => encounter.m05sFlipCasts != 0,
                enter: EnterDtSav("TwoThreeFourSnapTwistDropTheNeedle", "FlipToABSide"),
                exit: () => encounter.M05SSetFlipActivation(26.3d));
            DtSavCond(id + 0x80u, 3f, "Checkerboard 5", () => encounter.m05sFunkyFloorCasts == 5);
            DtSavCond(id + 0x90u, 2.5f, "Spotlights resolve 1", () => encounter.m05sSpotlightFinished > 0);
            DtSavCond(id + 0xA0u, 1.4f, "Checkerboard 6", () => encounter.m05sFunkyFloorCasts == 6);
            DtSavCond(id + 0xB0u, 4f, "Checkerboard 7", () => encounter.m05sFunkyFloorCasts == 7);
            DtSavCond(id + 0xC0u, 2.6f, "Spotlights resolve 2", () => encounter.m05sSpotlightFinished > 4,
                exit: ExitDtSav("Spotlights1"));
            DtSavCond(id + 0xD0u, 1.4f, "Checkerboard 8", () => encounter.m05sFunkyFloorCasts == 8);
            DtSavCond(id + 0xE0u, 4f, "Checkerboard 9", () => encounter.m05sFunkyFloorCasts == 9);
            DtSavCond(id + 0xF0u, 2.2f, "Half room cleave 1", () => encounter.m05sSnapTwistCasts != 0);
            DtSavCond(id + 0x100u, 1.9f, "Checkerboard 10", () => encounter.m05sFunkyFloorCasts == 10,
                exit: ExitDtSav("FunkyFloor"));
            DtSavCond(id + 0x110u, 1.6f, "Half room cleave 2", () => encounter.m05sSnapTwistCasts == 3,
                exit: ExitDtSav("TwoThreeFourSnapTwistDropTheNeedle"));
            DtSavCond(id + 0x120u, 1.7f, "Stack resolves", () => encounter.m05sFlipSource == null,
                exit: ExitDtSav("FlipToABSide"));
        }

        void M05SGetDownLetsDance(uint id, float delay)
        {
            DtSavCast(id, 39474u, delay, 3f, "Spawn dancers");
            DtSavCond(id + 0x10u, 8.4f, "Circle AOE", () => encounter.m05sGetDownOutInCasts != 0,
                enter: EnterDtSav("GetDownOutIn", "GetDownBait", "GetDownCone", "LetsDance", "WavelengthAlphaBeta"));
            for (var i = 1; i <= 8; ++i)
            {
                var offset = id + (uint)(0x10u * (i + 1));
                var time = i == 1 ? 0.3f : 2.4f;
                var pattern = (i & 1) == 0 ? "donut" : "circle";
                var desc = i == 1 ? "Bait 1" : $"Bait {i} + {pattern} + cone repeat";
                var casts = i;
                DtSavCond(offset, time, desc, () => encounter.m05sGetDownBaitCasts == casts,
                    exit: i == 8 ? ExitDtSav("GetDownBait") : null);
            }
            DtSavCond(id + 0xA0u, 2.5f, "Cone repeat", () => encounter.m05sGetDownConeCasts == 8,
                exit: ExitDtSav("GetDownCone", "GetDownOutIn"));
            for (var i = 1; i <= 8; ++i)
            {
                var offset = id + 0xB0u + (uint)((i - 1) * 0x10u);
                var time = i == 1 ? 8.4f : 2.4f;
                var desc = ((i & 1) == 0 ? $"Stack {i / 2} + " : "") + $"Halfroom cleave {i}";
                var casts = i;
                DtSavCond(offset, time, desc, () => encounter.m05sLetsDanceCasts == casts);
            }
            DtSavCast(id + 0x130u, 42863u, 3.2f, 5f, "Raidwide",
                exit: ExitDtSav("LetsDance", "WavelengthAlphaBeta"));
        }

        void M05SFlipToABSideRideTheWaves(uint id, float delay)
        {
            DtSavCond(id, delay, "Select stack kind", () => encounter.m05sFlipCasts != 0,
                enter: EnterDtSav("TwoThreeFourSnapTwistDropTheNeedle", "RideTheWaves", "FlipToABSide"),
                exit: () => encounter.M05SSetFlipActivation(53.4d));
            DtSavCond(id + 0x10u, 10.5f, "Exaflare appears", () => encounter.m05sWaveAoes.Count != 0);
            DtSavCond(id + 0x20u, 3.1f, "Exaflare starts", () => encounter.m05sWaveCasts != 0);
            DtSavCond(id + 0x30u, 1.1f, "Spreads OR stacks 1",
                () => encounter.m05sQuarterStacks.Count != 0 || encounter.m05sEighthSpreads.Count != 0,
                enter: EnterDtSav("QuarterBeats", "EighthBeats"));
            DtSavCond(id + 0x40u, 5f, "Spreads/stacks 1 resolve",
                () => encounter.m05sQuarterStacks.Count == 0 && encounter.m05sEighthSpreads.Count == 0);
            DtSavCond(id + 0x50u, 3.2f, "Spreads OR stacks 2",
                () => encounter.m05sQuarterStacks.Count != 0 || encounter.m05sEighthSpreads.Count != 0);
            DtSavCond(id + 0x60u, 5f, "Spreads/stacks 2 resolve",
                () => encounter.m05sQuarterStacks.Count == 0 && encounter.m05sEighthSpreads.Count == 0,
                exit: () =>
                {
                    encounter.ActivateDawntrailSavageRule("InsideOutOutsideIn");
                    encounter.DeactivateDawntrailSavageRule("QuarterBeats");
                    encounter.DeactivateDawntrailSavageRule("EighthBeats");
                });
            DtSavCond(id + 0x70u, 10.5f, "In/Out 1", () => encounter.m05sInOutAoes.Count == 1);
            DtSavCond(id + 0x80u, 2.4f, "In/Out 2", () => encounter.m05sInOutAoes.Count == 0,
                exit: ExitDtSav("InsideOutOutsideIn"));
            DtSavCond(id + 0x90u, 3.4f, "Exaflare finishes", () => encounter.m05sWaveCasts == 16,
                exit: ExitDtSav("RideTheWaves"));
            DtSavCond(id + 0xA0u, 4f, "Half room cleave 1", () => encounter.m05sSnapTwistCasts != 0);
            DtSavCond(id + 0xB0u, 3.5f, "Half room cleave 2", () => encounter.m05sSnapTwistCasts == 3);
            DtSavCond(id + 0xC0u, 1.7f, "Stored stack resolves", () => encounter.m05sFlipSource == null,
                exit: ExitDtSav("TwoThreeFourSnapTwistDropTheNeedle", "FlipToABSide"));
        }

        void M05SFrogtourage1(uint id, float delay)
        {
            DtSavCond(id, delay, "Line AOEs appear", () => encounter.Casts.Any(c => c.Rule.Component == "Moonburn"),
                enter: EnterDtSav("Moonburn"),
                exit: EnterDtSav("QuarterBeats", "EighthBeats"));
            DtSavCond(id + 0x10u, 4.9f, "Spreads OR stacks",
                () => encounter.m05sQuarterStacks.Count != 0 || encounter.m05sEighthSpreads.Count != 0);
            DtSavCond(id + 0x20u, 5f, "Spreads/stacks resolve",
                () => encounter.m05sQuarterStacks.Count == 0 && encounter.m05sEighthSpreads.Count == 0,
                exit: ExitDtSav("QuarterBeats", "EighthBeats"));
            DtSavCond(id + 0x30u, 0.6f, "Line AOEs resolve", () => !encounter.Casts.Any(c => c.Rule.Component == "Moonburn"),
                exit: ExitDtSav("Moonburn"));
        }

        void M05SDiscoInfernal2(uint id, float delay)
        {
            DtSavCast(id, 42838u, delay, 4f, "Raidwide",
                enter: EnterDtSav("BackUpDance", "Spotlights2"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x10u, 10f, "Spotlights resolve 1", () => encounter.m05sSpotlightFinished != 0);
            DtSavCond(id + 0x20u, 1.8f, "Baits 1 resolve", () => encounter.m05sBackUpCasts != 0);
            DtSavCond(id + 0x30u, 5.5f, "Select stack kind", () => encounter.m05sFlipCasts != 0,
                enter: EnterDtSav("TwoThreeFourSnapTwistDropTheNeedle", "FlipToABSide"),
                exit: () => encounter.M05SSetFlipActivation(16.2d));
            DtSavCond(id + 0x40u, 2.7f, "Spotlights resolve 2", () => encounter.m05sSpotlightFinished > 4);
            DtSavCond(id + 0x50u, 1.9f, "Baits 2 resolve", () => encounter.m05sBackUpCasts > 4,
                exit: ExitDtSav("BackUpDance", "Spotlights2"));
            DtSavCond(id + 0x60u, 6.5f, "Half room cleave 1", () => encounter.m05sSnapTwistCasts != 0);
            DtSavCond(id + 0x70u, 3.5f, "Half room cleave 2", () => encounter.m05sSnapTwistCasts == 3);
            DtSavCond(id + 0x80u, 1.7f, "Stored stack resolves", () => encounter.m05sFlipSource == null,
                exit: ExitDtSav("TwoThreeFourSnapTwistDropTheNeedle", "FlipToABSide"));
        }

        void M05SGetDownLetsDanceRemix(uint id, float delay)
        {
            DtSavCast(id, 39474u, delay, 3f, "Spawn dancers");
            DtSavCond(id + 0x10u, 8.4f, "Circle AOE", () => encounter.m05sGetDownOutInCasts != 0,
                enter: () =>
                {
                    encounter.ActivateDawntrailSavageRule("GetDownOutIn");
                    encounter.ActivateDawntrailSavageRule("GetDownBait");
                    encounter.m05sGetDownFirst = false;
                    encounter.ActivateDawntrailSavageRule("GetDownCone");
                    encounter.ActivateDawntrailSavageRule("LetsDanceRemix");
                });
            for (var i = 1; i <= 8; ++i)
            {
                var offset = id + (uint)(0x20u * (i + 1));
                var time = i == 1 ? 0.3f : 2.4f;
                var pattern = (i & 1) == 0 ? "donut" : "circle";
                var desc = i == 1 ? "Bait 1" : $"Bait {i} + {pattern} + cone repeat";
                var casts = i;
                DtSavCond(offset, time, desc, () => encounter.m05sGetDownBaitCasts == casts,
                    exit: i == 8 ? ExitDtSav("GetDownBait") : null);
            }
            DtSavCond(id + 0x130u, 2.5f, "Cone repeat", () => encounter.m05sGetDownConeCasts == 8,
                exit: ExitDtSav("GetDownCone", "GetDownOutIn"));
            for (var i = 1; i <= 8; ++i)
            {
                var offset = id + 0x140u + (uint)((i - 1) * 0x10u);
                var casts = i;
                DtSavCond(offset, i == 1 ? 8.4f : 1.5f, $"Halfroom cleave {i}", () => encounter.m05sLetsDanceRemixCasts == casts);
            }
            DtSavCast(id + 0x1C0u, 42864u, 2.2f, 5f, "Raidwide", exit: ExitDtSav("LetsDanceRemix"));
        }

        void M05SFrogtourage2(uint id, float delay)
        {
            DtSavCond(id, delay, "Cleaves 1", () => encounter.m05sDoTheHustleCasts != 0,
                enter: EnterDtSav("DoTheHustle"));
            DtSavCond(id + 0x10u, 4f, "Cleaves 2", () => encounter.m05sDoTheHustleCasts == 4);
            DtSavCond(id + 0x20u, 4.2f, "Halfroom cleave", () => encounter.m05sDoTheHustleCasts == 5,
                exit: ExitDtSav("DoTheHustle"));
            DtSavCond(id + 0x30u, 6.3f, "Line AOEs 1 appear", () => encounter.Casts.Any(c => c.Rule.Component == "Moonburn"),
                enter: EnterDtSav("Moonburn"),
                exit: EnterDtSav("BackUpDance"));
            DtSavCond(id + 0x40u, 10.5f, "Line AOEs 1 resolve", () => !encounter.Casts.Any(c => c.Rule.Component == "Moonburn"));
            DtSavCond(id + 0x50u, 0.1f, "Baits 1 resolve", () => encounter.m05sBackUpCasts != 0);
            DtSavCond(id + 0x60u, 5.5f, "Line AOEs 2 appear", () => encounter.Casts.Any(c => c.Rule.Component == "Moonburn"));
            DtSavCond(id + 0x70u, 10.5f, "Line AOEs 2 resolve", () => !encounter.Casts.Any(c => c.Rule.Component == "Moonburn"),
                exit: ExitDtSav("Moonburn"));
            DtSavCond(id + 0x80u, 0.1f, "Baits 2 resolve", () => encounter.m05sBackUpCasts > 4,
                exit: BothDtSav(ExitDtSav("BackUpDance"), EnterDtSav("DoTheHustle")));
            DtSavCond(id + 0x90u, 9.5f, "Cleaves 3", () => encounter.m05sDoTheHustleCasts == 3,
                exit: BothDtSav(ExitDtSav("DoTheHustle"), EnterDtSav("FunkyFloor")));
        }

        void M05SFunkyFloor2(uint id, float delay)
        {
            DtSavCond(id, delay, "Checkerboard 1", () => encounter.m05sFunkyFloorCasts != 0,
                exit: EnterDtSav("QuarterBeats", "EighthBeats"));
            DtSavCond(id + 0x10u, 2.6f, "Spreads OR stacks 1",
                () => encounter.m05sQuarterStacks.Count != 0 || encounter.m05sEighthSpreads.Count != 0);
            DtSavCond(id + 0x20u, 1.4f, "Checkerboard 2", () => encounter.m05sFunkyFloorCasts == 2);
            DtSavCond(id + 0x30u, 3.6f, "Spreads/stacks resolve 1",
                () => encounter.m05sQuarterStacks.Count == 0 && encounter.m05sEighthSpreads.Count == 0);
            DtSavCond(id + 0x40u, 0.5f, "Checkerboard 3", () => encounter.m05sFunkyFloorCasts == 3,
                exit: EnterDtSav("InsideOutOutsideIn"));
            DtSavCond(id + 0x50u, 4f, "Checkerboard 4", () => encounter.m05sFunkyFloorCasts == 4);
            DtSavCond(id + 0x60u, 3.8f, "In/Out 1", () => encounter.m05sInOutAoes.Count == 1);
            DtSavCond(id + 0x70u, 0.3f, "Checkerboard 5", () => encounter.m05sFunkyFloorCasts == 5);
            DtSavCond(id + 0x80u, 2.1f, "In/Out 2", () => encounter.m05sInOutAoes.Count == 0,
                exit: ExitDtSav("InsideOutOutsideIn"));
            DtSavCond(id + 0x90u, 1.9f, "Checkerboard 6", () => encounter.m05sFunkyFloorCasts == 6);
            DtSavCond(id + 0xA0u, 2.5f, "Spreads OR stacks 2",
                () => encounter.m05sQuarterStacks.Count != 0 || encounter.m05sEighthSpreads.Count != 0);
            DtSavCond(id + 0xB0u, 1.5f, "Checkerboard 7", () => encounter.m05sFunkyFloorCasts == 7);
            DtSavCond(id + 0xC0u, 3.5f, "Spreads/stacks resolve 2",
                () => encounter.m05sQuarterStacks.Count == 0 && encounter.m05sEighthSpreads.Count == 0,
                exit: ExitDtSav("QuarterBeats", "EighthBeats"));
            DtSavCond(id + 0xD0u, 0.6f, "Checkerboard 8", () => encounter.m05sFunkyFloorCasts == 8,
                exit: ExitDtSav("FunkyFloor"));
        }
    }

    // =========================================================================
    // M07S Brute Abombinator
    // =========================================================================
    private void BuildM07SBruteAbombinator()
    {
        M07SBrutalImpact(0u, 5.2f, 5.6f, 6);
        M07SStoneRingerBrutalSmash(0x10000u, 5.1f);
        M07SAddPhase1(0x20000u, 6.2f);
        M07SExplosionsStoneringer(0x30000u, 12f);
        M07SPulpSmash(0x40000u, 7.7f);
        M07SNeoBombarianSpecial(0x50000u);
        M07SStoneRingerGlowerPower(0x60000u, 20.2f);
        M07SThornyDeathmatch(0x70000u, 8.2f);
        M07SDemolitionDeathmatch(0x80000u, 6.2f);
        M07SBrutalImpact(0x90000u, 24.5f, 6.7f, 7);
        M07SStoneRinger2GlowerPower(0xA0000u, 5.2f);
        M07SSlaminator(0xB0000u, 5.9f);
        M07SBrutalImpact(0xC0000u, 9.4f, 7.7f, 8);
        M07SStoneRingerBrutalSmash(0xD0000u, 3.1f);
        M07SDebrisDeathmatch(0xE0000u, 8.2f);
        M07SPulpSmash(0xF0000u, 3.4f);
        M07SBrutalImpact(0x100000u, 1.3f, 7.7f, 8);
        M07SStoneRinger2Tendrils(0x110000u, 8.2f);
        M07SSlaminator(0x120000u, 6.7f);
        M07SStoneRingerBrutalSmash(0x130000u, 4.2f);
        M07SBrutalImpact(0x140000u, 4.1f, 7.7f, 8);
        Add(0x150000u, 19.7f, "Enrage", () => encounter.Primary?.Actor.Targetable == false);

        void M07SBrutalImpact(uint id, float delay1, float delay2, int numCasts)
        {
            DtSavCast(id, 42331u, delay1, 5f, $"Raidwide x{numCasts}",
                enter: EnterDtSav("BrutalImpact"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x10u, delay2, $"Raidwide hit {numCasts}", () => encounter.m07sBrutalImpactCasts == numCasts,
                exit: ExitDtSav("BrutalImpact"));
        }

        void M07SSlaminator(uint id, float delay)
        {
            DtSavCond(id, delay, "Tower resolves", () => encounter.m07sSlaminatorCasts != 0,
                enter: EnterDtSav("Slaminator"), exit: ExitDtSav("Slaminator"), hints: ScriptTimelineHint.Raidwide);
        }

        void M07SStoneRingerBrutalSmash(uint id, float delay)
        {
            DtSavCastMulti(id, [42334u, 42333u, 42367u], delay, 2f, "Select AOE shape");
            DtSavCastMulti(id + 0x10u, [42335u, 42336u], 5.9f, 3f, "Proximity tankbuster appears",
                enter: EnterDtSav("BrutalSwing", "BrutalSmash"), hints: ScriptTimelineHint.Tankbuster);
            DtSavCond(id + 0x20u, 1f, "Stoneringer resolves", () => encounter.m07sBrutalSwingCasts != 0,
                exit: ExitDtSav("BrutalSwing"));
            DtSavCond(id + 0x30u, 1.2f, "Tankbuster resolves", () => encounter.m07sBrutalSmashCasts != 0,
                exit: ExitDtSav("BrutalSmash"));
        }

        void M07SAddPhase1(uint id, float delay)
        {
            DtSavCast(id, 42345u, delay, 3f, "Add phase 1");
            DtSavCond(id + 0x10u, 5.1f, "Circle AOEs 1", () => encounter.m07sSporeSacCasts != 0,
                enter: EnterDtSav("SporeSac"),
                exit: BothDtSav(EnterDtSav("Pollen"), ExitDtSav("SporeSac")));
            DtSavCond(id + 0x20u, 5.6f, "Circle AOEs 2", () => encounter.m07sPollenCasts != 0,
                exit: BothDtSav(
                    EnterDtSav("SinisterSeedsAOE", "SinisterSeedsSpread", "TendrilsOfTerrorPrediction", "TendrilsOfTerrorBait"),
                    ExitDtSav("Pollen")));
            DtSavCond(id + 0x30u, 2.8f, "Circle AOEs 3", () => encounter.m07sSinisterAoeCasts != 0);
            DtSavCond(id + 0x40u, 2f, "Circle AOEs 4", () => encounter.m07sSinisterAoeCasts > 4);
            DtSavCond(id + 0x50u, 2f, "Spreads resolve + circle AOEs 5", () => encounter.m07sSinisterFinished != 0,
                enter: EnterDtSav("Impact"),
                exit: ExitDtSav("SinisterSeedsSpread", "TendrilsOfTerrorBait"));
            DtSavCond(id + 0x60u, 1.7f, "Tendrils appear", () => encounter.m07sTendrilAoes.Count != 0,
                enter: EnterDtSav("TendrilsOfTerror"),
                exit: ExitDtSav("TendrilsOfTerrorPrediction"));
            DtSavCond(id + 0x70u, 0.4f, "Circle AOEs 6", () => encounter.m07sSinisterAoeCasts > 12,
                exit: ExitDtSav("SinisterSeedsAOE"));
            DtSavCond(id + 0x80u, 2.5f, "Stacks resolve", () => encounter.m07sImpactCasts != 0,
                exit: ExitDtSav("Impact"));
            DtSavCond(id + 0x90u, 0.1f, "Tendrils resolve", () => encounter.m07sTendrilAoes.Count == 0,
                exit: ExitDtSav("TendrilsOfTerror"));
            DtSavCond(id + 0xA0u, 5.4f, "Circle AOEs 7", () => encounter.m07sRootsCasts != 0,
                enter: EnterDtSav("RootsOfEvil"),
                exit: BothDtSav(
                    EnterDtSav("CrossingCrosswinds", "AddInterruptHint", "WindingWildwinds"),
                    ExitDtSav("RootsOfEvil")));
            DtSavCond(id + 0xB0u, 0.7f, "Interruptible add casts appear", () => encounter.Casts.Any(c => c.Rule.Component == "CrossingCrosswinds"));
            DtSavCond(id + 0xC0u, 21.9f, "Line of sight AOE", () => encounter.m07sQuarryCasts != 0,
                enter: EnterDtSav("QuarrySwamp"),
                exit: ExitDtSav("CrossingCrosswinds", "AddInterruptHint", "WindingWildwinds", "QuarrySwamp"));
        }

        void M07SExplosionsStoneringer(uint id, float delay)
        {
            DtSavCond(id, delay, "Proximity AOE 1", () => encounter.m07sExplosionCasts != 0,
                enter: EnterDtSav("Explosion"), hints: ScriptTimelineHint.Raidwide);
            DtSavCastStartMulti(id + 0x10u, [42334u, 42333u, 42367u], 1.2f, "Select AOE shape", hints: ScriptTimelineHint.Tankbuster);
            DtSavCond(id + 0x20u, 1.4f, "Proximity AOE 2", () => encounter.m07sExplosionCasts == 2, hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x30u, 2.5f, "Proximity AOE 3", () => encounter.m07sExplosionCasts == 3,
                exit: ExitDtSav("Explosion"), hints: ScriptTimelineHint.Raidwide);
            DtSavCastMulti(id + 0x40u, [42335u, 42336u], 4f, 3f, "Proximity tankbuster appears",
                enter: EnterDtSav("BrutalSwing", "BrutalSmash"), hints: ScriptTimelineHint.Tankbuster);
            DtSavCond(id + 0x50u, 1f, "Stoneringer resolves", () => encounter.m07sBrutalSwingCasts != 0,
                exit: ExitDtSav("BrutalSwing"));
            DtSavCond(id + 0x60u, 1.2f, "Tankbuster resolves", () => encounter.m07sBrutalSmashCasts != 0,
                exit: BothDtSav(EnterDtSav("PulpSmash"), ExitDtSav("BrutalSmash")));
        }

        void M07SPulpSmash(uint id, float delay)
        {
            DtSavCond(id, delay, "Stack resolves", () => encounter.m07sPulpFinished != 0,
                enter: EnterDtSav("TheUnpotted", "ItCameFromTheDirt"),
                exit: ExitDtSav("PulpSmash"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x10u, 2f, "Baited cones + circle AOE", () => encounter.m07sUnpottedCasts != 0,
                exit: ExitDtSav("ItCameFromTheDirt", "TheUnpotted"));
        }

        void M07SNeoBombarianSpecial(uint id)
            => DtSavCast(id, 42364u, 10.8f, 8f, "Raidwide",
                enter: EnterDtSav("ArenaChanges", "NeoBombarianSpecialKB"), hints: ScriptTimelineHint.Raidwide);

        void M07SStoneRingerGlowerPower(uint id, float delay)
        {
            DtSavCastMulti(id, [42368u, 42367u], delay, 2f, "Select AOE shape",
                enter: ExitDtSav("ArenaChanges"),
                exit: BothDtSav(ExitDtSav("NeoBombarianSpecialKB"), EnterDtSav("BrutalSwing")));
            DtSavCond(id + 0x10u, 14f, "Stoneringer resolves", () => encounter.m07sBrutalSwingCasts != 0,
                enter: EnterDtSav("ElectrogeneticForce", "GlowerPower"),
                exit: ExitDtSav("BrutalSwing"));
            DtSavCond(id + 0x20u, 4.7f, "Spreads resolve", () => encounter.m07sElectroCasts != 0,
                exit: ExitDtSav("ElectrogeneticForce"));
            DtSavCond(id + 0x30u, 0.1f, "Line AOE resolves", () => !encounter.m07sGlowerActive,
                exit: ExitDtSav("GlowerPower"));
            DtSavCast(id + 0x40u, 42375u, 0.9f, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        }

        void M07SThornyDeathmatch(uint id, float delay)
        {
            DtSavCast(id, 42376u, delay, 3f, "Thorny Deathmatch",
                exit: EnterDtSav("ThornsOfDeath"));
            DtSavCastMulti(id + 0x10u, [42368u, 42367u], 2.1f, 2f, "Select AOE shape",
                exit: EnterDtSav("AbominableBlink"));
            DtSavCond(id + 0x20u, 12.2f, "Flare resolves", () => encounter.m07sBlinkCasts != 0,
                exit: BothDtSav(EnterDtSav("Sporesplosion", "BrutalSwing"), ExitDtSav("AbominableBlink")),
                hints: ScriptTimelineHint.Raidwide);
            for (var i = 1; i <= 3; ++i)
            {
                var offset = id + 0x30u + (uint)((i - 1) * 0x10u);
                var time = i == 1 ? 15.3f : 2f;
                var casts = i * 6;
                DtSavCond(offset, time, $"Circle AOEs {i}", () => encounter.m07sSporesplosionCasts == casts,
                    exit: i == 3 ? ExitDtSav("Sporesplosion") : null);
            }
            DtSavCond(id + 0x60u, 5.1f, "Stoneringer resolves", () => encounter.m07sBrutalSwingCasts != 0,
                enter: EnterDtSav("ElectrogeneticForce", "GlowerPower"),
                exit: ExitDtSav("BrutalSwing"));
            DtSavCond(id + 0x70u, 4.8f, "Spreads resolve", () => encounter.m07sElectroCasts != 0,
                exit: ExitDtSav("ElectrogeneticForce"));
            DtSavCond(id + 0x80u, 0.2f, "Line AOE resolves", () => !encounter.m07sGlowerActive,
                exit: ExitDtSav("GlowerPower"));
            DtSavCast(id + 0x90u, 42375u, 0.8f, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        }

        void M07SDemolitionDeathmatch(uint id, float delay)
        {
            DtSavCast(id, 42390u, delay, 3f, "Demolition Deathmatch",
                exit: EnterDtSav("AbominableBlink"));
            DtSavCond(id + 0x10u, 14.5f, "Flare resolves", () => encounter.m07sBlinkCasts != 0,
                exit: ExitDtSav("AbominableBlink"), hints: ScriptTimelineHint.Raidwide);
            DtSavCast(id + 0x20u, 42391u, 3.1f, 4f, "",
                enter: EnterDtSav("StrangeSeeds", "TendrilsOfTerrorBait"),
                exit: EnterDtSav("TendrilsOfTerrorPrediction"));
            DtSavCastStartMulti(id + 0x30u, [42368u, 42367u], 5.2f, "Select AOE shape");
            DtSavCond(id + 0x40u, 1f, "Spreads 1 resolve", () => encounter.m07sStrangeFinished != 0);
            DtSavCond(id + 0x50u, 1.6f, "Tendrils 1 appear", () => encounter.m07sTendrilAoes.Count != 0,
                enter: EnterDtSav("TendrilsOfTerror"));
            DtSavCond(id + 0x60u, 3f, "Tendrils 1 resolve", () => encounter.m07sTendrilAoes.Count == 0);
            DtSavCond(id + 0x70u, 0.5f, "Spreads 2 resolve", () => encounter.m07sStrangeFinished > 2);
            DtSavCond(id + 0x80u, 1.6f, "Tendrils 2 appear", () => encounter.m07sTendrilAoes.Count != 0);
            DtSavCond(id + 0x90u, 3f, "Tendrils 2 resolve", () => encounter.m07sTendrilAoes.Count == 0);
            DtSavCond(id + 0xA0u, 0.3f, "Spreads 3 resolve", () => encounter.m07sStrangeFinished > 4);
            DtSavCond(id + 0xB0u, 1.7f, "Tendrils 3 appear", () => encounter.m07sTendrilAoes.Count != 0);
            DtSavCond(id + 0xC0u, 3f, "Tendrils 3 resolve", () => encounter.m07sTendrilAoes.Count == 0);
            DtSavCond(id + 0xD0u, 0.3f, "Spreads 4 resolve", () => encounter.m07sStrangeFinished > 6);
            DtSavCond(id + 0xE0u, 1.7f, "Tendrils 4 appear", () => encounter.m07sTendrilAoes.Count != 0,
                exit: ExitDtSav("StrangeSeeds"));
            DtSavCond(id + 0xF0u, 3f, "Tendrils 4 resolve", () => encounter.m07sTendrilAoes.Count == 0);
            DtSavCond(id + 0x100u, 5.3f, "Stacks resolve", () => encounter.m07sKillerFinished != 0,
                enter: EnterDtSav("KillerSeeds"),
                exit: ExitDtSav("KillerSeeds", "TendrilsOfTerrorBait"));
            DtSavCond(id + 0x110u, 1.6f, "Tendrils 5 appear", () => encounter.m07sTendrilAoes.Count != 0,
                exit: BothDtSav(EnterDtSav("BrutalSwing"), ExitDtSav("TendrilsOfTerrorPrediction")));
            DtSavCond(id + 0x120u, 3f, "Tendrils 5 resolve", () => encounter.m07sTendrilAoes.Count == 0,
                exit: ExitDtSav("TendrilsOfTerror"));
            DtSavCond(id + 0x130u, 5.6f, "Stoneringer resolves", () => encounter.m07sBrutalSwingCasts != 0,
                enter: EnterDtSav("ElectrogeneticForce", "GlowerPower"),
                exit: ExitDtSav("ThornsOfDeath", "BrutalSwing"));
            DtSavCond(id + 0x140u, 4.8f, "Spreads resolve", () => encounter.m07sElectroCasts != 0,
                exit: ExitDtSav("ElectrogeneticForce"));
            DtSavCond(id + 0x150u, 0.2f, "Line AOE resolves", () => !encounter.m07sGlowerActive,
                exit: ExitDtSav("GlowerPower"));
            DtSavCast(id + 0x160u, 42375u, 0.9f, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
            DtSavCast(id + 0x170u, 42398u, 6.2f, 6f, "Raidwide",
                enter: EnterDtSav("ArenaChanges"), hints: ScriptTimelineHint.Raidwide);
        }

        void M07SStoneRinger2GlowerPower(uint id, float delay)
        {
            DtSavCastMulti(id, [42401u, 42400u], delay, 2f, "Select AOE shapes",
                enter: ExitDtSav("ArenaChanges"),
                exit: EnterDtSav("LashingLariat", "BrutalSwing"));
            DtSavCond(id + 0x10u, 12.6f, "Stoneringer 1 resolves", () => encounter.m07sBrutalSwingCasts != 0,
                exit: EnterDtSav("RevengeOfTheVines2"));
            DtSavCond(id + 0x20u, 1f, "Raidwide", () => encounter.m07sRevenge2Casts != 0,
                exit: ExitDtSav("RevengeOfTheVines2"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x30u, 6.1f, "Huge cleave resolves", () => encounter.m07sLariatCasts != 0,
                exit: BothDtSav(EnterDtSav("GlowerPower", "ElectrogeneticForce"), ExitDtSav("LashingLariat")));
            DtSavCond(id + 0x40u, 8.4f, "Stoneringer 2 resolves", () => encounter.m07sBrutalSwingCasts == 2,
                exit: ExitDtSav("BrutalSwing"));
            DtSavCond(id + 0x50u, 2.9f, "Spreads resolve", () => encounter.m07sElectroCasts != 0,
                exit: ExitDtSav("ElectrogeneticForce"));
            DtSavCond(id + 0x60u, 0.1f, "Line AOE resolves", () => !encounter.m07sGlowerActive,
                exit: ExitDtSav("GlowerPower"));
        }

        void M07SDebrisDeathmatch(uint id, float delay)
        {
            DtSavCast(id, 42416u, delay, 3f, "Demolition Deathmatch",
                exit: EnterDtSav("ThornsOfDeath"));
            DtSavCond(id + 0x10u, 10.3f, "Circle AOEs 1", () => encounter.m07sSporeSacCasts != 0,
                enter: EnterDtSav("SporeSac"), exit: ExitDtSav("SporeSac"));
            DtSavCond(id + 0x20u, 5.6f, "Circle AOEs 2", () => encounter.m07sPollenCasts != 0,
                enter: EnterDtSav("Pollen", "KillerSeeds"),
                exit: BothDtSav(
                    EnterDtSav("TendrilsOfTerrorPrediction", "TendrilsOfTerrorBait"),
                    ExitDtSav("Pollen")));
            DtSavCond(id + 0x30u, 3.5f, "Stacks resolve", () => encounter.m07sKillerFinished != 0,
                exit: ExitDtSav("KillerSeeds"));
            DtSavCond(id + 0x40u, 1.7f, "Tendrils 1 appear", () => encounter.m07sTendrilAoes.Count != 0,
                enter: EnterDtSav("TendrilsOfTerror"));
            DtSavCond(id + 0x50u, 3f, "Tendrils 1 resolve", () => encounter.m07sTendrilAoes.Count == 0);
            DtSavCond(id + 0x60u, 12.3f, "Line of sight AOE", () => encounter.m07sQuarryCasts != 0,
                enter: EnterDtSav("QuarrySwamp"), exit: ExitDtSav("QuarrySwamp"));
            DtSavCond(id + 0x70u, 15.4f, "Circle AOEs 3", () => encounter.m07sSinisterAoeCasts != 0,
                enter: EnterDtSav("SinisterSeedsSpread", "SinisterSeedsAOE"));
            DtSavCond(id + 0x80u, 2f, "Circle AOEs 4", () => encounter.m07sSinisterAoeCasts > 4);
            DtSavCond(id + 0x90u, 2f, "Spreads resolve + circle AOEs 5", () => encounter.m07sSinisterFinished != 0,
                exit: ExitDtSav("SinisterSeedsSpread", "TendrilsOfTerrorBait"));
            DtSavCond(id + 0xA0u, 2f, "Circle AOEs 5", () => encounter.m07sSinisterAoeCasts > 12,
                exit: ExitDtSav("SinisterSeedsAOE"));
            DtSavCond(id + 0xB0u, 1.6f, "Tendrils 2 appear", () => encounter.m07sTendrilAoes.Count != 0,
                enter: BothDtSav(ExitDtSav("ThornsOfDeath"), EnterDtSav("PulpSmash", "RootsOfEvil")),
                exit: ExitDtSav("TendrilsOfTerrorPrediction"));
            DtSavCond(id + 0xC0u, 3f, "Tendrils 2 resolve", () => encounter.m07sTendrilAoes.Count == 0,
                exit: ExitDtSav("TendrilsOfTerror"));
            DtSavCond(id + 0xD0u, 0.2f, "Circle AOEs 6", () => encounter.m07sRootsCasts != 0,
                exit: ExitDtSav("RootsOfEvil"));
        }

        void M07SStoneRinger2Tendrils(uint id, float delay)
        {
            DtSavCastMulti(id, [42401u, 42400u], delay, 2f, "Select AOE shapes",
                enter: EnterDtSav("StrangeSeeds"),
                exit: EnterDtSav("LashingLariat", "BrutalSwing", "TendrilsOfTerrorPrediction", "TendrilsOfTerrorBait"));
            DtSavCond(id + 0x10u, 18.1f, "Spreads 1 resolve", () => encounter.m07sStrangeFinished != 0);
            DtSavCond(id + 0x20u, 2.1f, "Tendrils 1 appear", () => encounter.m07sTendrilAoes.Count != 0,
                enter: EnterDtSav("TendrilsOfTerror"));
            DtSavCond(id + 0x30u, 2.8f, "Stoneringer 1 resolves", () => encounter.m07sBrutalSwingCasts != 0);
            DtSavCond(id + 0x40u, 0.2f, "Tendrils 1 resolve", () => encounter.m07sTendrilAoes.Count == 0);
            DtSavCond(id + 0x50u, 4.9f, "Huge cleave", () => encounter.m07sLariatCasts != 0,
                exit: ExitDtSav("LashingLariat"));
            DtSavCond(id + 0x60u, 4.1f, "Spreads 2 resolve", () => encounter.m07sStrangeFinished > 4,
                exit: ExitDtSav("StrangeSeeds", "TendrilsOfTerrorBait"));
            DtSavCond(id + 0x70u, 2.2f, "Tendrils 1 appear", () => encounter.m07sTendrilAoes.Count != 0,
                exit: ExitDtSav("TendrilsOfTerrorPrediction"));
            DtSavCond(id + 0x80u, 3f, "Stoneringer 2 + Tendrils 2 resolve", () => encounter.m07sTendrilAoes.Count == 0,
                exit: ExitDtSav("BrutalSwing", "TendrilsOfTerror"));
        }
    }

    // =========================================================================
    // M04S Wicked Thunder
    // =========================================================================
    private void BuildM04SWickedThunder()
    {
        M04SWrathOfZeus(0u, 10.2f);
        M04SBewitchingFlight(0x10000u, 16.7f);
        M04SElectrifyingWitchHunt(0x20000u, 4.6f);
        M04SWideningNarrowingWitchHunt(0x30000u, 2.7f);
        M04SWrathOfZeus(0x40000u, 7.7f);
        M04SElectropeEdge(0x50000u, 8.4f);
        M04SWickedJolt(0x60000u, 3.2f);
        M04SLightningCage(0x70000u, 8.4f);
        M04SWickedBolt(0x80000u, 2.0f);
        M04SIonCluster(0x90000u, 4.2f);
        M04SWickedJolt(0xA0000u, 0.7f);
        M04SElectropeTransplant(0xB0000u, 17.8f);
        M04SPhaseTransition(0xC0000u, 10.4f);

        M04SSabertail(0x100000u, 1.0f);
        M04SWickedSpecial(0x110000u, 0.6f);
        M04SMustardBomb(0x120000u, 7.2f);
        M04SAetherialConversion(0x130000u, 0.6f);
        M04SAzureThunder(0x140000u, 12.2f);
        M04STwilightSabbath(0x150000u, 3.2f);
        M04SMidnightSabbath(0x160000u, 7.3f);
        M04SWickedThunderCast(0x170000u, 2.2f);
        M04SFlameSlash(0x180000u, 4.2f);
        M04SMustardBomb(0x190000u, 3.1f);
        M04SSunriseSabbath(0x1A0000u, 0.7f);
        M04SSwordQuiver(0x1B0000u, 6.2f);
        M04SSwordQuiver(0x1C0000u, 3.1f);
        M04SSwordQuiver(0x1D0000u, 3.1f);
        DtSavActorCast(0x1E0000u, () => encounter.m04sBossP2, 38450u, 9f, 10f, true, "Enrage");

        void M04SWrathOfZeus(uint id, float delay)
            => DtSavCast(id, 38383u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void M04SWickedJolt(uint id, float delay)
        {
            DtSavCast(id, 38384u, delay, 5f, "", enter: EnterDtSav("WickedJolt"));
            DtSavCond(id + 2u, 0.2f, "Tankbuster 1", () => encounter.m04sWickedJoltCasts > 0, hints: ScriptTimelineHint.Tankbuster);
            DtSavCond(id + 3u, 3.2f, "Tankbuster 2", () => encounter.m04sWickedJoltCasts > 1,
                exit: ExitDtSav("WickedJolt"), hints: ScriptTimelineHint.Tankbuster);
        }

        void M04SBewitchingFlight(uint id, float delay)
        {
            DtSavCastMulti(id, [36335u, 38513u], delay, 6f, "",
                enter: EnterDtSav("BewitchingFlight", "Electray"));
            DtSavCond(id + 2u, 1f, "Criss-cross", () => encounter.m04sBewitchingCasts > 0,
                exit: ExitDtSav("BewitchingFlight", "Electray"));
        }

        void M04SElectrifyingWitchHunt(uint id, float delay)
        {
            DtSavCond(id, delay, "", () => encounter.m04sEwHuntBurstCasters > 0,
                enter: EnterDtSav("ElectrifyingWitchHuntBurst"));
            DtSavCast(id + 0x10u, 38373u, 1f, 5f, "Center/sides",
                enter: EnterDtSav("Electray", "ElectrifyingWitchHuntSpread"),
                exit: ExitDtSav("ElectrifyingWitchHuntBurst", "Electray"));
            DtSavCond(id + 0x20u, 0.1f, "Spread", () => encounter.m04sEwHuntSpreads.Count == 0,
                exit: ExitDtSav("ElectrifyingWitchHuntSpread"));

            DtSavCond(id + 0x100u, 2.2f, "", () => encounter.m04sEwHuntBurstCasters > 0,
                enter: EnterDtSav("ElectrifyingWitchHuntBurst"));
            DtSavCast(id + 0x110u, 38366u, 0.9f, 5f, "",
                enter: EnterDtSav("ElectrifyingWitchHuntResolve"));
            DtSavCond(id + 0x120u, 0.1f, "Sides/center", () => encounter.m04sEwHuntBurstCasts > 0,
                exit: ExitDtSav("ElectrifyingWitchHuntBurst"));
            DtSavCond(id + 0x121u, 0.4f, "Spread", () => encounter.m04sEwHuntResolveMech == 0 && encounter.m04sEwHuntForbidBait == 0,
                exit: ExitDtSav("ElectrifyingWitchHuntResolve"));
        }

        void M04SWideningNarrowingWitchHunt(uint id, float delay)
        {
            DtSavCastMulti(id, [38368u, 38369u], delay, 14f, "",
                enter: EnterDtSav("WideningNarrowingWitchHunt", "WideningNarrowingWitchHuntBait"));
            DtSavCond(id + 0x10u, 1.1f, "In/out + Bait 1", () => encounter.m04sWnHuntCasts >= 1);
            DtSavCond(id + 0x20u, 3.6f, "Out/in + Bait 2", () => encounter.m04sWnHuntCasts >= 2);
            DtSavCond(id + 0x30u, 3.6f, "In/out + Bait 3", () => encounter.m04sWnHuntCasts >= 3);
            DtSavCond(id + 0x40u, 3.6f, "Out/in + Bait 4", () => encounter.m04sWnHuntCasts >= 4,
                exit: ExitDtSav("WideningNarrowingWitchHunt", "WideningNarrowingWitchHuntBait"));
        }

        void M04SElectropeEdge(uint id, float delay)
        {
            DtSavCast(id, 38341u, delay, 3f);
            DtSavCast(id + 0x10u, 38342u, 4.2f, 3f, "",
                enter: EnterDtSav("ElectropeEdgeWitchgleam"));
            DtSavCond(id + 0x12u, 1.2f, "Lines", () => encounter.m04sEeWitchgleamCasts >= 2);
            DtSavCond(id + 0x13u, 1.6f, "", () => encounter.m04sEeWitchgleamCasts >= 4);
            DtSavCond(id + 0x14u, 1.6f, "", () => encounter.m04sEeWitchgleamCasts >= 6,
                exit: ExitDtSav("ElectropeEdgeWitchgleam"));
            DtSavCast(id + 0x20u, 38344u, 0.4f, 3f);
            DtSavCastMulti(id + 0x30u, [38380u, 38381u], 3.2f, 7f, "Corner + Pairs/Spread",
                enter: EnterDtSav("ElectropeEdgeSpark1", "ElectropeEdgeSpark2", "ElectropeEdgeSidewiseSpark", "ElectropeEdgeStar"),
                exit: ExitDtSav("ElectropeEdgeSpark1", "ElectropeEdgeSpark2", "ElectropeEdgeSidewiseSpark", "ElectropeEdgeStar"));
        }

        void M04SLightningCage(uint id, float delay)
        {
            DtSavCast(id, 38341u, delay, 3f, "", enter: EnterDtSav("LightningCage"));
            DtSavCast(id + 0x10u, 38789u, 3.2f, 3f, "", enter: EnterDtSav("LightningCageWitchgleam"));
            DtSavCond(id + 0x12u, 1.2f, "Proteans", () => encounter.m04sLcWitchgleamCasts > 0);
            DtSavCond(id + 0x13u, 1.6f, "", () => encounter.m04sLcWitchgleamCasts > 4);
            DtSavCond(id + 0x14u, 1.6f, "", () => encounter.m04sLcWitchgleamCasts > 8);
            DtSavCond(id + 0x15u, 1.6f, "", () => encounter.m04sLcWitchgleamCasts > 12,
                exit: ExitDtSav("LightningCageWitchgleam"));
            DtSavCast(id + 0x20u, 38350u, 0.4f, 3f);
            DtSavCond(id + 0x30u, 1.0f, "", () => encounter.m04sCagePatternMask != 0);
            DtSavCond(id + 0x31u, 6.7f, "", () => encounter.m04sCageNumSparks > 0);
            DtSavCond(id + 0x32u, 0.3f, "Anchor 1", () => encounter.m04sCageNumCasts > 0);
            DtSavCastMulti(id + 0x40u, [38380u, 38381u], 2.2f, 7f, "Side + Pairs/Spread",
                enter: EnterDtSav("ElectropeEdgeSidewiseSpark", "ElectropeEdgeStar"),
                exit: ExitDtSav("ElectropeEdgeSidewiseSpark", "ElectropeEdgeStar"));
            DtSavCond(id + 0x50u, 4.2f, "", () => encounter.m04sCagePatternMask != 0);
            DtSavCond(id + 0x51u, 6.4f, "", () => encounter.m04sCageNumSparks > 4);
            DtSavCond(id + 0x52u, 0.6f, "Anchor 2", () => encounter.m04sCageNumCasts > 12,
                exit: ExitDtSav("LightningCage"));
        }

        void M04SWickedBolt(uint id, float delay)
        {
            DtSavCastStart(id, 37570u, delay, "", enter: EnterDtSav("WickedBolt"));
            DtSavCastEnd(id + 1u, 4f);
            DtSavCond(id + 0x10u, 1.1f, "Stack 1", () => encounter.m04sWickedBoltFinished >= 1);
            DtSavCond(id + 0x11u, 1f, "", () => encounter.m04sWickedBoltFinished >= 2);
            DtSavCond(id + 0x12u, 1f, "", () => encounter.m04sWickedBoltFinished >= 3);
            DtSavCond(id + 0x13u, 1f, "", () => encounter.m04sWickedBoltFinished >= 4);
            DtSavCond(id + 0x14u, 1f, "Stack 5", () => encounter.m04sWickedBoltFinished >= 5,
                exit: ExitDtSav("WickedBolt"));
        }

        void M04SElectronStream(uint id, float delay, int count)
        {
            DtSavCastMulti(id, [38358u, 38359u], delay, 6f, $"Side {count}",
                enter: EnterDtSav("ElectronStream"), exit: ExitDtSav("ElectronStream"));
            Add(id + 2u, 5.1f, $"Debuffs {count}", () => encounter.m04sCurrentNumCasts > 0, true,
                enter: EnterDtSav("ElectronStreamCurrent"), exit: ExitDtSav("ElectronStreamCurrent"), maxOverdue: 5f);
        }

        void M04SIonCluster(uint id, float delay)
        {
            DtSavCast(id, 38356u, delay, 3f);
            DtSavCond(id + 0x10u, 11.7f, "", () => encounter.m04sStampedingAoe != null,
                enter: EnterDtSav("StampedingThunder"));
            DtSavCond(id + 0x11u, 2.4f, "Cannon start", () => encounter.m04sStampedingCasts >= 1);
            DtSavCond(id + 0x12u, 1.1f, "", () => encounter.m04sStampedingCasts >= 2);
            DtSavCond(id + 0x13u, 1.1f, "", () => encounter.m04sStampedingCasts >= 3);
            DtSavCond(id + 0x14u, 1.1f, "", () => encounter.m04sStampedingCasts >= 4);
            DtSavCond(id + 0x15u, 1.1f, "", () => encounter.m04sStampedingCasts >= 5);
            DtSavCond(id + 0x20u, 2.7f, "Destroy platform", () => encounter.m04sStampedingSmallArena);

            M04SElectronStream(id + 0x100u, 4.2f, 1);
            M04SElectronStream(id + 0x200u, 2.1f, 2);
            M04SElectronStream(id + 0x300u, 2.1f, 3);

            DtSavCond(id + 0x400u, 2.5f, "Restore platform", () => !encounter.m04sStampedingSmallArena,
                exit: ExitDtSav("StampedingThunder"));
        }

        void M04SFulminousField(uint id, float delay)
        {
            DtSavCond(id, delay, "", () => encounter.m04sFulminousActive, enter: EnterDtSav("FulminousField"));
            DtSavCond(id + 1u, 3f, "Cones start", () => encounter.m04sFulminousCasts > 0);
            DtSavCond(id + 2u, 3f, "", () => encounter.m04sFulminousCasts > 8, enter: EnterDtSav("ConductionPoint"));
            DtSavCond(id + 3u, 3f, "", () => encounter.m04sFulminousCasts > 16);
            DtSavCond(id + 4u, 3f, "", () => encounter.m04sFulminousCasts > 24);
            DtSavCond(id + 5u, 3f, "Cones 5 + Spread", () => encounter.m04sFulminousCasts > 32,
                enter: EnterDtSav("ForkedFissures"), exit: ExitDtSav("ConductionPoint"));
            DtSavCond(id + 6u, 3f, "Cones 6 + Charges", () => encounter.m04sFulminousCasts > 40,
                exit: ExitDtSav("ForkedFissures"));
            DtSavCond(id + 7u, 3f, "Cones end", () => encounter.m04sFulminousCasts > 48,
                exit: ExitDtSav("FulminousField"));
        }

        void M04SElectropeTransplant(uint id, float delay)
        {
            DtSavCast(id, 39123u, delay, 4f);
            M04SFulminousField(id + 0x100u, 4.3f);
            M04SFulminousField(id + 0x200u, 5f);
        }

        void M04SPhaseTransition(uint id, float delay)
        {
            DtSavCond(id, delay, "Raidwide 1", () => encounter.m04sSoulshockCasts > 0,
                enter: BothDtSav(EnterDtSav("Soulshock", "CannonboltKB"), () => encounter.M04SSetArena(DawntrailSavageCatalog.M04STransitionArena, DawntrailSavageCatalog.M04STransitionCenter, DawntrailSavageCatalog.M04STransitionRadius)),
                exit: ExitDtSav("Soulshock"),
                hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 1u, 3.3f, "Raidwide 2", () => encounter.m04sImpactCasts > 0,
                enter: EnterDtSav("Impact"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 2u, 2.6f, "Raidwide 3", () => encounter.m04sImpactCasts > 1,
                exit: ExitDtSav("Impact"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 3u, 2.6f, "Raidwide 4", () => encounter.m04sCannonboltCasts > 0,
                enter: EnterDtSav("Cannonbolt"), exit: ExitDtSav("Cannonbolt"), hints: ScriptTimelineHint.Raidwide);

            Add(id + 0x10u, 0.1f, "Boss disappears", () => encounter.Primary?.Actor.Targetable == false, true, maxOverdue: 1f);
            DtSavActorTargetable(id + 0x20u, () => encounter.m04sBossP2, true, 11.9f, "Boss reappears",
                enter: BothDtSav(ExitDtSav("CannonboltKB"), () => encounter.M04SSetArena(DawntrailSavageCatalog.M04SP2DefaultArena, DawntrailSavageCatalog.M04SP2Center, 20f)),
                hints: ScriptTimelineHint.DowntimeEnd);

            DtSavActorCast(id + 0x30u, () => encounter.m04sBossP2, 38386u, 7.2f, 5f, true);
            DtSavCond(id + 0x40u, 1.2f, "Multi-hit raidwide 1", () => encounter.m04sCrossTailCasts > 0,
                enter: EnterDtSav("CrossTailSwitch"), exit: ExitDtSav("CrossTailSwitch"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x50u, 8.2f, "Multi-hit raidwide 9", () => encounter.m04sCrossTailLastCasts > 0,
                enter: EnterDtSav("CrossTailSwitchLast"), exit: ExitDtSav("CrossTailSwitchLast"), hints: ScriptTimelineHint.Raidwide);
        }

        void M04SAzureThunder(uint id, float delay)
        {
            DtSavActorCast(id, () => encounter.m04sBossP2, 38447u, delay, 5f, true, "Raidwide",
                exit: () => encounter.M04SSetArena(DawntrailSavageCatalog.M04SP2CircleArena, DawntrailSavageCatalog.M04SP2Center, 15f),
                hints: ScriptTimelineHint.Raidwide);
        }

        void M04SWickedThunderCast(uint id, float delay)
        {
            DtSavActorCast(id, () => encounter.m04sBossP2, 38043u, delay, 5f, true, "Raidwide",
                enter: () => encounter.M04SSetArena(DawntrailSavageCatalog.M04SP2DefaultArena, DawntrailSavageCatalog.M04SP2Center, 20f),
                hints: ScriptTimelineHint.Raidwide);
        }

        void M04SSabertail(uint id, float delay)
        {
            DtSavCond(id, delay, "", () => encounter.m04sSabertailLines.Count > 0,
                enter: EnterDtSav("Sabertail", "WickedBlaze"));
            DtSavActorCast(id + 0x10u, () => encounter.m04sBossP2, 38391u, 2.8f, 5f, true);
            DtSavCond(id + 0x20u, 0.2f, "Exaflares + Stacks", () => encounter.m04sSabertailCasts > 0);
            DtSavCond(id + 0x30u, 3.4f, "Exaflares resolve", () => encounter.m04sSabertailCasts > 60,
                exit: ExitDtSav("Sabertail"));
            DtSavCond(id + 0x40u, 1.0f, "Stacks resolve", () => encounter.m04sWickedBlazeFinished > 3,
                exit: ExitDtSav("WickedBlaze"));
        }

        void M04SWickedSpecial(uint id, float delay)
        {
            DtSavActorCastMulti(id, () => encounter.m04sBossP2, [38416u, 38418u], delay, 5f, true, "",
                enter: EnterDtSav("WickedSpecialCenter", "WickedSpecialSides"));
            DtSavCond(id + 2u, 1f, "Center/Sides", () => encounter.m04sWickedSpecialCasts > 0,
                exit: ExitDtSav("WickedSpecialCenter", "WickedSpecialSides"));
        }

        void M04SMustardBomb(uint id, float delay)
        {
            DtSavActorCast(id, () => encounter.m04sBossP2, 38430u, delay, 8f, true, "",
                enter: EnterDtSav("MustardBomb"));
            DtSavCond(id + 2u, 0.8f, "Spread", () => encounter.m04sMustardMech > 1);
            DtSavCond(id + 3u, 9.7f, "Nisi", () => encounter.m04sMustardMech > 2,
                exit: ExitDtSav("MustardBomb"));
        }

        void M04SAetherialConversionResolve(uint id, float delay, bool activate)
        {
            DtSavActorCastStartMulti(id, () => encounter.m04sBossP2, [38406u, 38407u, 38408u, 38409u], delay, true, "",
                enter: activate ? EnterDtSav("AetherialConversionSwitchOfTides", "AetherialConversionTailThrust") : null);
            DtSavActorCastEnd(id + 1u, () => encounter.m04sBossP2, 5f, true);
            DtSavCond(id + 2u, 1.1f, "AOE/Knockback L/R", () => encounter.m04sAetherialCasts > 0);
            DtSavCond(id + 3u, 4.1f, "AOE/Knockback R/L", () => encounter.m04sAetherialCasts > 1,
                exit: ExitDtSav("AetherialConversionSwitchOfTides", "AetherialConversionTailThrust", "AetherialConversion"));
        }

        void M04SAetherialConversion(uint id, float delay)
        {
            DtSavActorCastMulti(id, () => encounter.m04sBossP2, [38402u, 38403u, 38404u, 38405u], delay, 7f, true, "",
                enter: EnterDtSav("AetherialConversion", "AetherialConversionTailThrust", "AetherialConversionSwitchOfTides"));
            M04SAetherialConversionResolve(id + 0x10u, 3.2f, false);
        }

        void M04STwilightSabbath(uint id, float delay)
        {
            DtSavActorCast(id, () => encounter.m04sBossP2, 38435u, delay, 3f, true);
            DtSavCond(id + 2u, 3.2f, "", () => encounter.m04sTwilightAoes.Count > 0,
                enter: EnterDtSav("TwilightSabbath"));
            DtSavActorCast(id + 0x10u, () => encounter.m04sBossP2, 38448u, 1.0f, 4f, true);
            DtSavCond(id + 0x12u, 0.1f, "Puddle bait", () => encounter.m04sWickedFireCasters > 0,
                enter: EnterDtSav("WickedFire"));
            DtSavCond(id + 0x20u, 3.0f, "Cleaves 1", () => encounter.m04sTwilightCasts > 0);
            DtSavCond(id + 0x30u, 1.0f, "", () => encounter.m04sWickedFireCasts > 0,
                exit: ExitDtSav("WickedFire"));
            DtSavActorCastMulti(id + 0x40u, () => encounter.m04sBossP2, [38416u, 38418u], 1.1f, 5f, true, "",
                enter: EnterDtSav("WickedSpecialCenter", "WickedSpecialSides"));
            DtSavCond(id + 0x50u, 1f, "Cleaves 2 + Center/Sides", () => encounter.m04sTwilightCasts > 2,
                exit: ExitDtSav("WickedSpecialCenter", "WickedSpecialSides", "TwilightSabbath"));
        }

        void M04SMidnightSabbath(uint id, float delay)
        {
            DtSavActorCast(id, () => encounter.m04sBossP2, 39609u, delay, 3f, true);
            DtSavCond(id + 2u, 3.2f, "", () => encounter.m04sMidnightAoes.Count > 0,
                enter: EnterDtSav("MidnightSabbath"));
            DtSavActorCastMulti(id + 0x10u, () => encounter.m04sBossP2, [38443u, 38444u], 1.0f, 7f, true, "",
                enter: EnterDtSav("ConcentratedScatteredBurst"));
            DtSavCond(id + 0x20u, 0.1f, "Lines/Donuts + Spread/pairs 1", () => encounter.m04sMidnightCasts > 0);
            DtSavActorCastStartMulti(id + 0x30u, () => encounter.m04sBossP2, [38416u, 38418u], 3.1f, true);
            DtSavCond(id + 0x31u, 0.9f, "Lines/Donuts + Pairs/spread 2", () => encounter.m04sMidnightCasts > 4,
                exit: ExitDtSav("ConcentratedScatteredBurst", "MidnightSabbath"));
            DtSavActorCastEnd(id + 0x32u, () => encounter.m04sBossP2, 4.1f, true, "",
                enter: EnterDtSav("WickedSpecialCenter", "WickedSpecialSides"));
            DtSavCond(id + 0x33u, 1f, "Center/Sides", () => encounter.m04sWickedSpecialCasts > 0,
                exit: ExitDtSav("WickedSpecialCenter", "WickedSpecialSides"));
        }

        void M04SFlameSlash(uint id, float delay)
        {
            DtSavActorCastMulti(id, () => encounter.m04sBossP2, [38402u, 38403u, 38404u, 38405u], delay, 7f, true, "",
                enter: EnterDtSav("AetherialConversion"));
            DtSavActorCast(id + 0x10u, () => encounter.m04sBossP2, 38420u, 3.1f, 6f, true, "",
                enter: EnterDtSav("FlameSlash"));
            DtSavCond(id + 0x12u, 1f, "Destroy center", () => encounter.m04sFlameSlashCasts > 0,
                exit: () => encounter.M04SSetArena(DawntrailSavageCatalog.M04SP2TowersArena, DawntrailSavageCatalog.M04SP2Center, 20f));
            DtSavActorCast(id + 0x20u, () => encounter.m04sBossP2, 38422u, 2.2f, 2f, true, "",
                enter: EnterDtSav("RainingSwords"));
            DtSavCond(id + 0x22u, 1f, "Towers", () => encounter.m04sRainingSwordsCasts > 0,
                exit: ExitDtSav("RainingSwords"));
            DtSavActorCast(id + 0x30u, () => encounter.m04sBossP2, 38425u, 4.2f, 16f, true, "",
                enter: EnterDtSav("ChainLightning"));
            DtSavCond(id + 0x40u, 0.8f, "Lightning start", () => encounter.m04sChainLightningCasts >= 3);
            DtSavCond(id + 0x41u, 2.7f, "", () => encounter.m04sChainLightningCasts >= 6);
            DtSavCond(id + 0x42u, 2.7f, "", () => encounter.m04sChainLightningCasts >= 9);
            DtSavCond(id + 0x43u, 2.7f, "", () => encounter.m04sChainLightningCasts >= 12);
            DtSavCond(id + 0x44u, 2.7f, "", () => encounter.m04sChainLightningCasts >= 15);
            DtSavCond(id + 0x45u, 2.7f, "", () => encounter.m04sChainLightningCasts >= 18);
            DtSavCond(id + 0x46u, 2.7f, "", () => encounter.m04sChainLightningCasts >= 21);
            DtSavCond(id + 0x47u, 2.7f, "", () => encounter.m04sChainLightningCasts >= 24,
                exit: ExitDtSav("ChainLightning"));
            DtSavCond(id + 0x50u, 1f, "Restore center", () => !encounter.m04sFlameSlashSmallArena,
                exit: BothDtSav(
                    () => encounter.M04SSetArena(DawntrailSavageCatalog.M04SP2DefaultArena, DawntrailSavageCatalog.M04SP2Center, 20f),
                    ExitDtSav("FlameSlash")));
            M04SAetherialConversionResolve(id + 0x60u, 0.4f, true);
        }

        void M04SSunriseSabbath(uint id, float delay)
        {
            DtSavActorCastMulti(id, () => encounter.m04sBossP2, [38402u, 38403u, 38404u, 38405u], delay, 7f, true, "",
                enter: EnterDtSav("AetherialConversion"));
            M04SAzureThunder(id + 0x10u, 3.2f);
            DtSavActorCast(id + 0x20u, () => encounter.m04sBossP2, 38434u, 3.2f, 3f, true, "",
                enter: EnterDtSav("SunriseSabbath"));
            DtSavActorCast(id + 0x30u, () => encounter.m04sBossP2, 39610u, 3.2f, 3f, true);
            DtSavCond(id + 0x40u, 3.2f, "", () => encounter.m04sSunriseTowers.Count > 0,
                enter: EnterDtSav("SunriseSabbathSoaringSoulpress"));
            DtSavCond(id + 0x41u, 3.1f, "", () => encounter.m04sSunriseCannons.Count > 0,
                enter: EnterDtSav("SunriseSabbathElectronStream"));
            DtSavCond(id + 0x50u, 7.1f, "Towers 1", () => encounter.m04sSunriseTowersCasts > 0);
            DtSavCond(id + 0x51u, 0.5f, "Baits 1", () => encounter.m04sSunriseStreamCasts > 0);
            M04SWickedSpecial(id + 0x60u, 1.4f);
            DtSavCond(id + 0x70u, 1.7f, "", () => encounter.m04sSunriseCannons.Count > 0);
            DtSavCond(id + 0x80u, 7.1f, "Towers 2", () => encounter.m04sSunriseTowersCasts > 2,
                exit: ExitDtSav("SunriseSabbathSoaringSoulpress"));
            DtSavCond(id + 0x81u, 0.5f, "Baits 2", () => encounter.m04sSunriseStreamCasts > 4,
                exit: BothDtSav(
                    ExitDtSav("SunriseSabbathElectronStream", "SunriseSabbath"),
                    () => encounter.M04SSetArena(DawntrailSavageCatalog.M04SP2DefaultArena, DawntrailSavageCatalog.M04SP2Center, 20f)));
            M04SAetherialConversionResolve(id + 0x90u, 0.9f, true);
        }

        void M04SSwordQuiver(uint id, float delay)
        {
            DtSavActorCastMulti(id, () => encounter.m04sBossP2, [38393u, 38394u, 38395u], delay, 5f, true, "",
                enter: EnterDtSav("SwordQuiverBurst", "SwordQuiverLaceration"));
            DtSavCond(id + 0x10u, 1.4f, "", () => encounter.m04sSwordQuiverRaidwideCasts >= 1,
                enter: EnterDtSav("SwordQuiverRaidwide"));
            DtSavCond(id + 0x11u, 1.0f, "", () => encounter.m04sSwordQuiverRaidwideCasts >= 2);
            DtSavCond(id + 0x12u, 1.0f, "", () => encounter.m04sSwordQuiverRaidwideCasts >= 3);
            DtSavCond(id + 0x13u, 1.2f, "", () => encounter.m04sSwordQuiverRaidwideCasts >= 4,
                exit: ExitDtSav("SwordQuiverRaidwide"));
            DtSavCond(id + 0x20u, 4.3f, "", () => encounter.m04sSwordQuiverBurstCasts > 0,
                exit: ExitDtSav("SwordQuiverBurst"));
            DtSavCond(id + 0x21u, 0.2f, "Swords", () => encounter.m04sSwordQuiverLacerationCasts > 0,
                exit: ExitDtSav("SwordQuiverLaceration"));
        }
    }

    // =========================================================================
    // M06S Sugar Riot
    // =========================================================================
    private void BuildM06SSugarRiot()
    {
        M06SMousseMural(0u, 6.1f);
        M06SColorRiot(0x10000u, 13.2f, 2);
        M06SDoubleStyle(0x20000u, 6.6f);
        M06SStickyMousse(0x30000u, 2.3f);
        M06SColorRiot(0x40000u, 7.5f, 4);
        M06SSugarscapeDesert(0x50000u, 6.4f);
        M06SColorRiot(0x60000u, 9.5f, 6);
        M06SAddPhase(0x70000u, 5.1f);
        M06SColorRiot(0x80000u, 11.2f, 8);
        M06SMousseMural(0x90000u, 1.1f);
        M06SSugarscapeRiver(0xA0000u, 8.4f);
        M06SLavaArena(0xB0000u, 15.2f);
        M06SMousseMural(0xC0000u, 0f);
        M06SLavaArenaEnd(0xD0000u, 0.8f);
        M06SStickyMousse(0xE0000u, 4.3f);
        M06SColorRiot(0xF0000u, 7.5f, 10);
        M06SDoubleStyle(0x100000u, 6.6f);
        Add(0x110000u, 23.5f, "Enrage", () => false, true, maxOverdue: 1f);

        void M06SMousseMural(uint id, float delay, Action? enter = null)
            => DtSavCast(id, 42684u, delay, 5f, "Raidwide", enter: enter, hints: ScriptTimelineHint.Raidwide);

        void M06SColorRiot(uint id, float delay, int numCasts)
            => DtSavCond(id, delay, "Proximity tankbusters", () => encounter.m06sColorRiotCasts == numCasts,
                hints: ScriptTimelineHint.Tankbuster);

        void M06SDoubleStyle(uint id, float delay)
        {
            DtSavCast(id, 42614u, delay, 4f, "Apply wingmarks", enter: EnterDtSav("Wingmark"));
            DtSavCastMulti(id + 0x10u, [42637u, 42635u], 3.2f, 3f, "Store stack kind",
                enter: EnterDtSav("ColorClash"));
            DtSavCond(id + 0x20u, 7.2f, "Double Style starts", () => encounter.m06sStyleAoes.Count != 0,
                enter: EnterDtSav("SingleDoubleStyle1"));
            DtSavCond(id + 0x30u, 8.6f, "Stun", () => encounter.m06sStunMask != 0);
            DtSavCond(id + 0x40u, 3f, "Knockback resolves", () => encounter.m06sStunMask == 0);
            DtSavCond(id + 0x50u, 1.5f, "Double Style resolves", () => encounter.m06sStyleCasts != 0,
                exit: ExitDtSav("Wingmark", "SingleDoubleStyle1"));
            DtSavCond(id + 0x60u, 0.7f, "Stored stacks resolve", () => encounter.m06sColorClashStacks.Count == 0,
                exit: ExitDtSav("ColorClash"));
        }

        void M06SStickyMousse(uint id, float delay)
        {
            DtSavCond(id, delay, "Spreads appear", () => encounter.m06sStickySpreads.Count != 0,
                enter: EnterDtSav("StickyMousse"));
            DtSavCond(id + 0x10u, 5.8f, "Spreads resolve", () => encounter.m06sStickyStacks.Count != 0);
            DtSavCond(id + 0x20u, 6f, "Light party stacks resolve", () => encounter.m06sStickyCasts != 0,
                exit: ExitDtSav("StickyMousse"));
        }

        void M06SSugarscapeDesert(uint id, float delay)
        {
            DtSavCast(id, 42600u, delay, 1f, "Desert painting",
                enter: EnterDtSav("Sweltering", "HeatingBurningUp", "SprayPain1"));
            DtSavCond(id + 0x10u, 7f, "Bleed starts + defamation debuffs", () => encounter.m06sSwelteringMask != 0);
            for (var i = 1; i <= 6; ++i)
            {
                var offset = id + 0x20u + (uint)((i - 1) * 0x10u);
                var time = i == 1 ? 23.4f : 3f;
                var casts = i * 5;
                DtSavCond(offset, time, $"Circle AOEs {i}", () => encounter.m06sSprayPain1Casts == casts,
                    exit: i == 6 ? ExitDtSav("SprayPain1") : null);
            }
            DtSavCond(id + 0x90u, 4.5f, "Defamation 1 + stack resolve", () => encounter.m06sHeatBurnCasts == 3);
            DtSavCond(id + 0xA0u, 2.6f, "Spreads appear", () => encounter.m06sStickySpreads.Count != 0,
                enter: EnterDtSav("StickyMousse"));
            DtSavCond(id + 0xB0u, 5.7f, "Spreads resolve", () => encounter.m06sStickyStacks.Count != 0);
            DtSavCond(id + 0xC0u, 6f, "Light party stacks resolve", () => encounter.m06sStickyCasts != 0,
                exit: ExitDtSav("StickyMousse"));
            DtSavCond(id + 0xD0u, 8.7f, "Quicksand 1 appears", () => encounter.m06sQuicksandAoe != null,
                enter: EnterDtSav("SprayPain2", "QuicksandDoubleStyleHeavenBomb", "QuicksandDoubleStylePaintBomb", "PaintBombHeavenBomb", "Quicksand"));
            DtSavCond(id + 0xE0u, 7.9f, "Defamation 2 resolves", () => encounter.m06sHeatBurnCasts == 5,
                exit: ExitDtSav("HeatingBurningUp"));
            DtSavCond(id + 0xF0u, 0.7f, "Circle AOEs", () => encounter.m06sSprayPain2Casts != 0,
                exit: ExitDtSav("SprayPain2"));
            DtSavCond(id + 0x100u, 10.9f, "Bomb baits start", () => encounter.m06sPaintBombTargets != 0,
                exit: EnterDtSav("PuddingGraf"));
            DtSavCond(id + 0x110u, 6f, "Spreads resolve", () => encounter.m06sPuddingGrafFinished != 0,
                exit: ExitDtSav("PuddingGraf"));
            DtSavCond(id + 0x120u, 0.1f, "Bomb baits resolve", () => encounter.m06sPaintBombTargets == 0);
            DtSavCast(id + 0x130u, 42684u, 4.1f, 5f, "Raidwide",
                exit: ExitDtSav("QuicksandDoubleStyleHeavenBomb", "QuicksandDoubleStylePaintBomb", "PaintBombHeavenBomb", "Quicksand"),
                hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x140u, 0.7f, "Bleed ends", () => encounter.m06sSwelteringMask == 0,
                exit: ExitDtSav("Sweltering"));
        }

        void M06SAddPhase(uint id, float delay)
        {
            DtSavCast(id, 42661u, delay, 3f, "Add Phase", enter: EnterDtSav("Adds"));
            DtSavCond(id + 0x10u, 10.2f, "2x Mu + 1x Yan targetable", () => encounter.m06sAddsActiveCount != 0);
            DtSavCond(id + 0x20u, 2f, "GimmeCat targetable", () => encounter.m06sAddsActiveCount > 3,
                enter: EnterDtSav("ICraveViolence", "OreRigato"));
            DtSavCond(id + 0x30u, 25.1f, "2x Mu + 2x Featheray spawn", () => encounter.m06sCountMu == 4 && encounter.m06sCountFeatherRay == 2,
                enter: EnterDtSav("WaterIIIVoidzone", "WaterIIIBait"));
            DtSavCond(id + 0x40u, 22.2f, "Yan, GimmeCat, Jabberwock spawn", () => encounter.m06sCountYan == 2 && encounter.m06sCountGimmeCat == 2 && encounter.m06sCountJabberwock == 1,
                enter: EnterDtSav("ManxomeWindersnatch"));
            DtSavCast(id + 0x40u, 42666u, 22f, 7f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x50u, 10.1f, "Yan, GimmeCat, Jabberwock, 2x Mu, 2x FeatherRay spawn",
                () => encounter.m06sCountYan == 3 && encounter.m06sCountGimmeCat == 3 && encounter.m06sCountJabberwock == 2 && encounter.m06sCountMu == 6 && encounter.m06sCountFeatherRay == 4);
            DtSavCast(id + 0x60u, 42666u, 66.1f, 7f, "Raidwide",
                exit: EnterDtSav("SingleDoubleStyle1"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x70u, 13.3f, "Single Style resolves", () => encounter.m06sStyleCasts != 0,
                exit: ExitDtSav("ICraveViolence", "WaterIIIBait", "WaterIIIVoidzone", "SingleDoubleStyle1", "ManxomeWindersnatch", "OreRigato", "Adds"));
        }

        void M06SSugarscapeRiver(uint id, float delay)
        {
            DtSavCast(id, 42595u, delay, 1f, "River painting", enter: EnterDtSav("ArenaChanges"));
            DtSavCond(id + 0x10u, 24.3f, "Single Style resolves", () => encounter.m06sStyleCasts != 0,
                enter: EnterDtSav("TasteOfThunderFire", "SingleDoubleStyle1"),
                exit: ExitDtSav("SingleDoubleStyle1"));
            DtSavCond(id + 0x20u, 0.1f, "Spreads OR stacks resolve", () => encounter.m06sTasteCasts != 0,
                exit: ExitDtSav("TasteOfThunderFire"));
            DtSavCond(id + 0x30u, 8.2f, "River becomes dangerous", () => encounter.m06sDangerousRiver,
                enter: EnterDtSav("Highlightning", "TasteOfThunderAOE"),
                exit: EnterDtSav("LightningStorm", "LightningStormHint"));
            DtSavCond(id + 0x40u, 6.2f, "Small circle AOEs 1", () => encounter.m06sTasteAoeCasts != 0,
                exit: ExitDtSav("TasteOfThunderAOE"));
            DtSavCond(id + 0x50u, 1.9f, "Big circle AOE 1", () => encounter.m06sHighlightningCasts != 0);
            DtSavCond(id + 0x60u, 4.6f, "Small circle AOEs 2", () => encounter.m06sLightningBoltCasts != 0,
                enter: EnterDtSav("LightningBolt"));
            DtSavCond(id + 0x70u, 2.6f, "Small circle AOEs 3", () => encounter.m06sLightningBoltCasts > 6);
            DtSavCond(id + 0x80u, 3.5f, "Baited AOEs 1 + big circle AOE 2", () => encounter.m06sLightningStormCasts != 0);
            DtSavCond(id + 0x90u, 0.7f, "AOE on grass 1", () => encounter.m06sLightningHintCasts != 0);
            DtSavCond(id + 0xA0u, 3.8f, "Small circle AOEs 4", () => encounter.m06sLightningBoltCasts > 12);
            DtSavCond(id + 0xB0u, 3.8f, "Small circle AOEs 5", () => encounter.m06sLightningBoltCasts > 18);
            DtSavCond(id + 0xC0u, 3.5f, "Baited AOEs 2 + big circle AOE 3", () => encounter.m06sLightningStormCasts > 2);
            DtSavCond(id + 0xD0u, 0.6f, "AOE on grass 2", () => encounter.m06sLightningHintCasts > 2);
            DtSavCond(id + 0xE0u, 3.8f, "Small circle AOEs 6", () => encounter.m06sLightningBoltCasts > 24);
            DtSavCond(id + 0xF0u, 2.6f, "Small circle AOEs 7", () => encounter.m06sLightningBoltCasts > 30);
            DtSavCond(id + 0x100u, 3.5f, "Baited AOEs 3", () => encounter.m06sLightningStormCasts > 4);
            DtSavCond(id + 0x110u, 0.3f, "Big circle AOE 4", () => encounter.m06sHighlightningCasts == 4);
            DtSavCond(id + 0x120u, 0.4f, "AOE on grass 3", () => encounter.m06sLightningHintCasts > 4);
            DtSavCond(id + 0x130u, 3.8f, "Small circle AOEs 8", () => encounter.m06sLightningBoltCasts > 36);
            DtSavCond(id + 0x140u, 2.6f, "Small circle AOEs 9", () => encounter.m06sLightningBoltCasts > 42);
            DtSavCond(id + 0x150u, 3.5f, "Baited AOEs 4", () => encounter.m06sLightningStormCasts > 6,
                exit: ExitDtSav("LightningStorm"));
            DtSavCond(id + 0x160u, 0.3f, "Big circle AOE 5", () => encounter.m06sHighlightningCasts == 5,
                exit: ExitDtSav("LightningBolt", "Highlightning"));
            DtSavCond(id + 0x170u, 0.3f, "AOE on grass 4", () => encounter.m06sLightningHintCasts > 6,
                exit: ExitDtSav("LightningStormHint"));
            DtSavCond(id + 0x180u, 5.5f, "Stack hit 1", () => encounter.m06sPuddingPartyCasts != 0,
                enter: EnterDtSav("PuddingParty"));
            DtSavCond(id + 0x190u, 4.2f, "Stack hit 5", () => encounter.m06sPuddingPartyCasts == 5,
                exit: ExitDtSav("PuddingParty"));
        }

        void M06SLavaArena(uint id, float delay)
        {
            DtSavCond(id, delay, "Bridges disappear, lava arena", () => encounter.m06sDangerousLava,
                enter: EnterDtSav("MousseDripTowers"));
            DtSavCond(id + 0x10u, 10.1f, "Towers 1 + partner stacks appear", () => encounter.m06sMousseDripStacks.Count != 0,
                enter: EnterDtSav("Moussacre", "MousseDripVoidzone", "MousseDripStack"));
            DtSavCond(id + 0x20u, 5.2f, "Partner stacks hit 1", () => encounter.m06sMousseDripCasts != 0);
            DtSavCond(id + 0x30u, 2f, "Partner stacks hit 2", () => encounter.m06sMousseDripCasts > 2);
            DtSavCond(id + 0x40u, 2f, "Partner stacks hit 3", () => encounter.m06sMousseDripCasts > 4);
            DtSavCond(id + 0x50u, 1.8f, "Baited cones", () => encounter.m06sMoussacreCasts != 0,
                exit: ExitDtSav("Moussacre"));
            DtSavCond(id + 0x60u, 0.3f, "Partner stacks hit 4", () => encounter.m06sMousseDripCasts > 6,
                enter: EnterDtSav("TasteOfThunderAOE"),
                exit: ExitDtSav("MousseDripStack"));
            DtSavCond(id + 0x70u, 6f, "Small circle AOEs 1", () => encounter.m06sTasteAoeCasts != 0,
                exit: ExitDtSav("TasteOfThunderAOE"));
            DtSavCond(id + 0x80u, 1.8f, "Towers 1 resolve", () => encounter.m06sMousseDripTowers.Count == 0);
            DtSavCast(id + 0x90u, 42614u, 0.3f, 4f, "Apply wingmarks", enter: EnterDtSav("Wingmark"));
            DtSavCond(id + 0xA0u, 3.1f, "Towers 2 appear", () => encounter.m06sMousseDripTowers.Count != 0,
                enter: ExitDtSav("MousseDripVoidzone"));
            DtSavCond(id + 0xB0u, 8f, "Stun", () => encounter.m06sStunMask != 0);
            DtSavCond(id + 0xC0u, 3f, "Knockback resolves", () => encounter.m06sStunMask == 0,
                exit: ExitDtSav("Wingmark"));
            DtSavCond(id + 0xD0u, 6.2f, "Small circle AOEs 2", () => encounter.m06sTasteAoeCasts != 0,
                enter: EnterDtSav("TasteOfThunderAOE"),
                exit: ExitDtSav("TasteOfThunderAOE"));
            DtSavCond(id + 0xE0u, 1.9f, "Towers 2 resolve", () => encounter.m06sMousseDripTowers.Count == 0,
                exit: ExitDtSav("MousseDripTowers"));
        }

        void M06SLavaArenaEnd(uint id, float delay)
        {
            DtSavCond(id, delay, "Arena returns to normal", () => !encounter.m06sDangerousLava,
                exit: ExitDtSav("ArenaChanges"));
        }
    }

    // =========================================================================
    // M08S Howling Blade
    // =========================================================================
    private void BuildM08SHowlingBlade()
    {
        if (encounter.DawntrailSavagePhase == 0)
        {
            M08SExtraplanarPursuit(0u, 10.3f);
            M08SWindfangStonefang1(0x10000u, 9f);
            M08SWolvesReign(0x20000u, 5.2f);
            M08SExtraplanarPursuit(0x30000u, 2.2f);
            M08SMillennialDecay(0x40000u, 8.5f);
            M08STrackingTremors(0x50000u, 6.6f);
            M08SExtraplanarPursuit(0x60000u, 1.9f);
            M08SGreatDivide(0x70000u, 3.8f);
            M08STerrestrialTitans(0x80000u, 14.8f);
            M08SWolvesReign(0x90000u, 0.5f);
            M08STacticalPack(0xA0000u, 9.2f);
            M08STerrestrialRage(0xB0000u, 14.5f);
            M08SWolvesReign3(0xC0000u, 4.1f);
            M08SGreatDivide(0xD0000u, 5.4f);
            M08SBeckonMoonlight(0xE0000u, 11.3f);
            M08SWindfangStonefang2(0xF0000u, 3.3f);
            M08STrackingTremors(0x100000u, 10f);
            M08SExtraplanarPursuit(0x110000u, 1.8f);
            M08SExtraplanarPursuit(0x120000u, 10.8f, true);
            Add(0x130000u, 1.5f, "Enrage (timing varies)", () => false);
            return;
        }

        const uint P2 = 0x1000000u;
        DtSavActorTargetable(P2, () => encounter.m08sBossP2, true, 45.5f, "Boss targetable",
            enter: EnterDtSav("ArenaChanges", "Teleporters"), hints: ScriptTimelineHint.DowntimeEnd);
        M08SQuakeIII(P2 + 0x10000u, 12.2f);
        M08SUltraviolentRay(P2 + 0x20000u, 12.2f);
        M08STwinbite(P2 + 0x30000u, 11.2f);
        M08SHerosBlow(P2 + 0x40000u, 12.2f);
        M08SUltraviolentRay(P2 + 0x50000u, 10.2f);
        M08SQuakeIII(P2 + 0x60000u, 11.2f);
        M08SMooncleaver1(P2 + 0x70000u, 13.2f);
        M08SElementalPurge(P2 + 0x80000u, 7.1f);
        M08SProwlingGaleP2(P2 + 0x90000u, 14f);
        M08STwofoldTempest(P2 + 0xA0000u, 11.5f);
        M08SChampionsCircuit(P2 + 0xB0000u, 18.3f);
        M08SQuakeIII(P2 + 0xC0000u, 9.9f);
        M08SUltraviolentRay(P2 + 0xD0000u, 14.2f);
        M08STwinbite(P2 + 0xE0000u, 11.2f);
        M08SRiseOfTheHuntersBlade(P2 + 0xF0000u, 8.2f);
        M08SHerosBlow(P2 + 0x100000u, 9.4f);
        M08SUltraviolentRay(P2 + 0x110000u, 12.3f);
        M08SHowlingEight(P2 + 0x120000u, 16f);
        Add(P2 + 0x130000u, 11.3f, "Enrage", () => false);

        void M08SExtraplanarPursuit(uint id, float delay, bool last = false)
        {
            DtSavCast(id, 41946u, delay, 1.6f, enter: EnterDtSav("ExtraplanarPursuit"));
            DtSavCond(id + 0x10u, 2.4f, "Raidwide", () => encounter.m08sExtraplanarCasts != 0,
                exit: ExitDtSav("ExtraplanarPursuit"),
                hints: last ? ScriptTimelineHint.Raidwide | ScriptTimelineHint.GroupWithNext : ScriptTimelineHint.Raidwide);
        }

        void M08SGreatDivide(uint id, float delay)
            => DtSavCast(id, 41944u, delay, 5f, "Shared tankbuster",
                enter: EnterDtSav("GreatDivide"), exit: ExitDtSav("GreatDivide"), hints: ScriptTimelineHint.Tankbuster);

        void M08STrackingTremors(uint id, float delay)
        {
            DtSavCond(id, delay, "Stack x8 starts", () => encounter.m08sTremorsCasts != 0,
                enter: EnterDtSav("TrackingTremors"));
            DtSavCond(id + 0x10u, 7.5f, "Stack finishes", () => !encounter.m08sTremorsStacksActive,
                exit: ExitDtSav("TrackingTremors"), hints: ScriptTimelineHint.Raidwide);
        }

        void M08SWindfangStonefang1(uint id, float delay)
        {
            DtSavCastStartMulti(id, [41885u, 41886u, 41890u, 41889u], delay, "Wind-/Stonefang 1",
                enter: () =>
                {
                    encounter.ActivateDawntrailSavageRule("StonefangBait");
                    encounter.ActivateDawntrailSavageRule("WindfangBait");
                    encounter.ActivateDawntrailSavageRule("WindfangStonefang");
                    encounter.M08SSetWindfangDraw(true);
                });
            DtSavCond(id + 0x10u, 6f, "Baits + cross + circle OR donut", () => encounter.m08sWindfangCasts != 0,
                exit: ExitDtSav("StonefangBait", "WindfangBait", "WindfangStonefang"));
        }

        void M08SWolvesReign(uint id, float delay)
        {
            Add(id, delay, "Wolvesreign", () => encounter.Primary?.Actor.Cast != null,
                actions: [43283u, 43284u, 43281u, 43282u],
                enter: EnterDtSav("WolvesReignCircle"),
                exit: EnterDtSav("WolvesReignConeCircle", "WolvesReignRect"),
                hints: ScriptTimelineHint.BossCastStart);
            DtSavCond(id + 0x10u, 7f, "Circles resolve", () => encounter.m08sReignCircleCasts == 4,
                exit: BothDtSav(ExitDtSav("WolvesReignCircle"), EnterDtSav("ReignsEnd", "SovereignScar")));
            DtSavCond(id + 0x20u, 2.5f, "Line AOE", () => encounter.m08sReignRectCasts != 0,
                exit: ExitDtSav("WolvesReignRect"));
            Add(id + 0x30u, 3.1f, "Baits resolve + cone OR circle", () => encounter.m08sReignConeCircleCasts != 0,
                true, exit: ExitDtSav("WolvesReignConeCircle", "ReignsEnd", "SovereignScar"), maxOverdue: 2f);
        }

        void M08SMillennialDecay(uint id, float delay)
        {
            DtSavCast(id, 41906u, delay, 5f, "Raidwide",
                exit: EnterDtSav("BreathOfDecay", "AeroIII", "Gust"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x10u, 10.6f, "Knockback 1", () => encounter.m08sAeroCasts != 0);
            DtSavCond(id + 0x20u, 1.5f, "Line AOE 1", () => encounter.m08sBreathCasts != 0);
            DtSavCond(id + 0x30u, 0.4f, "Spreads 1 resolve", () => encounter.m08sGustFinished == 4);
            DtSavCond(id + 0x40u, 1.5f, "Line AOE 2", () => encounter.m08sBreathCasts == 2);
            DtSavCond(id + 0x50u, 2f, "Line AOE 3", () => encounter.m08sBreathCasts == 3);
            DtSavCond(id + 0x60u, 1.5f, "Spreads 2 resolve", () => encounter.m08sGustFinished == 8,
                exit: ExitDtSav("Gust"));
            DtSavCond(id + 0x70u, 0.5f, "Line AOE 4", () => encounter.m08sBreathCasts == 4);
            DtSavCond(id + 0x80u, 2f, "Line AOE 5", () => encounter.m08sBreathCasts == 5,
                exit: BothDtSav(EnterDtSav("ProwlingGale", "WindsOfDecayBait", "WindsOfDecayTether"), ExitDtSav("BreathOfDecay")));
            DtSavCond(id + 0x90u, 6.2f, "Knockback 2", () => encounter.m08sAeroCasts == 2,
                exit: ExitDtSav("AeroIII"));
            DtSavCond(id + 0xA0u, 2.3f, "Towers resolve", () => encounter.m08sProwlingCasts != 0,
                exit: ExitDtSav("ProwlingGale"));
            DtSavCond(id + 0xB0u, 0.2f, "Baits resolve", () => encounter.m08sWindsBaitCasts != 0,
                exit: ExitDtSav("WindsOfDecayTether", "WindsOfDecayBait"));
        }

        void M08STerrestrialTitans(uint id, float delay)
        {
            DtSavCond(id, delay, "Circle AOEs + pillars spawn", () => encounter.m08sTitansCasts != 0,
                enter: EnterDtSav("TerrestrialTitans", "ArenaChanges", "Towerfall"),
                exit: ExitDtSav("TerrestrialTitans"));
            DtSavCond(id + 0x10u, 7.1f, "Raidwide", () => encounter.m08sTitanicCasts != 0,
                enter: EnterDtSav("TitanicPursuit", "FangedCrossing"),
                exit: ExitDtSav("TitanicPursuit"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x20u, 7.6f, "Line AOEs + pillars disappear", () => encounter.m08sTowerfallCasts != 0,
                exit: ExitDtSav("ArenaChanges", "Towerfall"));
            DtSavCond(id + 0x30u, 0.2f, "Cross AOEs", () => encounter.m08sFangedCrossCasts != 0,
                exit: ExitDtSav("FangedCrossing"));
        }

        void M08STacticalPack(uint id, float delay)
        {
            DtSavCast(id, 41928u, delay, 3f, "Tactical Pack", exit: EnterDtSav("Adds", "ArenaChanges"));
            Add(id + 0x10u, 2f, "Boss untargetable", () => encounter.Primary?.Actor.Targetable == false, true);
            DtSavCond(id + 0x20u, 7.3f, "Raidwide", () => encounter.m08sHowlingHavocCasts != 0,
                enter: EnterDtSav("HowlingHavoc"), exit: ExitDtSav("HowlingHavoc"), hints: ScriptTimelineHint.Raidwide);
            Add(id + 0x30u, 0.5f, "Debuff assignment + donut arena", () => encounter.m08sAddsWindpack != 0,
                true, enter: EnterDtSav("EarthWindborneEnd"),
                exit: EnterDtSav("StalkingStoneWind", "AlphaWindStone"), maxOverdue: 3f);
            DtSavCond(id + 0x40u, 9.7f, "Baits and Line stacks 1", () => encounter.m08sStalkingCasts != 0);
            DtSavCond(id + 0x50u, 14.1f, "Baits and Line stacks 2", () => encounter.m08sStalkingCasts > 2);
            DtSavCond(id + 0x60u, 14.2f, "Baits and Line stacks 3", () => encounter.m08sStalkingCasts > 4,
                exit: ExitDtSav("StalkingStoneWind", "AlphaWindStone"));
            Add(id + 0x70u, 28.3f, "Raidwides x5 starts", () => encounter.m08sRavenousCasts != 0,
                true, enter: EnterDtSav("RavenousSaber"),
                exit: ExitDtSav("ArenaChanges", "EarthWindborneEnd", "Adds"),
                hints: ScriptTimelineHint.DowntimeEnd | ScriptTimelineHint.Raidwide, maxOverdue: 10f);
            DtSavCond(id + 0x80u, 3.9f, "Raidwides finish", () => encounter.m08sRavenousCasts == 5,
                exit: ExitDtSav("RavenousSaber"), hints: ScriptTimelineHint.Raidwide);
        }

        void M08STerrestrialRage(uint id, float delay)
        {
            DtSavCast(id, 41918u, delay, 3f, "Terrestial Rage",
                exit: EnterDtSav("FangedCharge", "HeavensearthSuspendedStone"));
            DtSavCond(id + 0x10u, 7f, "Line AOEs 1", () => encounter.m08sFangedChargeCasts != 0);
            DtSavCond(id + 0x20u, 1.3f, "Spreads + Stack 1 resolve", () => encounter.m08sHeavenFinishedSpreads == 4);
            DtSavCond(id + 0x30u, 1.2f, "Line AOEs 2", () => encounter.m08sFangedChargeCasts > 2,
                exit: BothDtSav(ExitDtSav("FangedCharge"), EnterDtSav("RoaringWind", "Shadowchase")));
            DtSavCond(id + 0x40u, 5.5f, "Spreads + Stack 2 resolve", () => encounter.m08sHeavenFinishedSpreads == 8,
                exit: ExitDtSav("HeavensearthSuspendedStone"));
            DtSavCond(id + 0x50u, 0.4f, "Line AOEs 3", () => encounter.m08sShadowchaseCasts != 0,
                exit: () =>
                {
                    encounter.M08SSetRoaringDraw(true);
                    encounter.DeactivateDawntrailSavageRule("Shadowchase");
                });
        }

        void M08SWolvesReign3(uint id, float delay)
        {
            DtSavCastStartMulti(id, [43283u, 43284u, 43281u, 43282u], delay, "Wolvesreign");
            DtSavCond(id + 0x10u, 0.5f, "Line AOEs 1", () => encounter.m08sRoaringCasts != 0,
                exit: BothDtSav(EnterDtSav("WolvesReignConeCircle", "WolvesReignRect", "WolvesReignCircle", "WealOfStone"), ExitDtSav("RoaringWind")));
            DtSavCond(id + 0x20u, 6.5f, "Circles resolve", () => encounter.m08sReignCircleCasts == 4,
                exit: BothDtSav(ExitDtSav("WolvesReignCircle"), EnterDtSav("ReignsEnd", "SovereignScar")));
            DtSavCond(id + 0x30u, 2.5f, "Line AOE", () => encounter.m08sReignRectCasts != 0,
                exit: ExitDtSav("WolvesReignRect"));
            DtSavCond(id + 0x40u, 3.1f, "Baits resolve + cone OR circle", () => encounter.m08sReignConeCircleCasts != 0,
                exit: () =>
                {
                    encounter.DeactivateDawntrailSavageRule("WolvesReignConeCircle");
                    encounter.DeactivateDawntrailSavageRule("ReignsEnd");
                    encounter.DeactivateDawntrailSavageRule("SovereignScar");
                    encounter.M08SSetWealDraw(true);
                });
            DtSavCond(id + 0x50u, 2.9f, "Line AOEs 2", () => encounter.m08sWealCasts != 0,
                exit: ExitDtSav("WealOfStone"));
        }

        void M08SBeckonMoonlight(uint id, float delay)
        {
            DtSavCast(id, 41921u, delay, 3f, "Beckon Moonlight",
                exit: EnterDtSav("MoonbeamsBite", "HeavensearthSuspendedStone"));
            DtSavCond(id + 0x10u, 12.7f, "Spreads + Stack 1 resolve", () => encounter.m08sHeavenFinishedSpreads == 4);
            for (var i = 1; i <= 4; ++i)
            {
                var offset = id + 0x20u + (uint)((i - 1) * 0x10u);
                var time = i == 1 ? 1.4f : 2f;
                var casts = i;
                DtSavCond(offset, time, $"Halfroom cleave {i}", () => encounter.m08sMoonCasts == casts,
                    enter: i == 4 ? EnterDtSav("WealOfStone") : null);
            }
            DtSavCond(id + 0x60u, 1f, "Spreads + Stack 2 resolve", () => encounter.m08sHeavenFinishedSpreads == 8,
                enter: ExitDtSav("MoonbeamsBite"),
                exit: () =>
                {
                    encounter.DeactivateDawntrailSavageRule("HeavensearthSuspendedStone");
                    encounter.M08SSetWealDraw(true);
                });
        }

        void M08SWindfangStonefang2(uint id, float delay)
        {
            DtSavCastStartMulti(id, [41885u, 41886u, 41890u, 41889u], delay, "Wind-/Stonefang 2",
                enter: EnterDtSav("WindfangStonefang"));
            DtSavCond(id + 0x10u, 1.1f, "Line AOEs", () => encounter.m08sWealCasts == 4,
                exit: () =>
                {
                    encounter.M08SSetWindfangDraw(true);
                    encounter.ActivateDawntrailSavageRule("StonefangBait");
                    encounter.ActivateDawntrailSavageRule("WindfangBait");
                    encounter.DeactivateDawntrailSavageRule("WealOfStone");
                });
            DtSavCond(id + 0x20u, 4.9f, "Baits + cross + circle OR donut", () => encounter.m08sWindfangCasts != 0,
                exit: ExitDtSav("StonefangBait", "WindfangBait", "WindfangStonefang"));
        }

        void M08SQuakeIII(uint id, float delay)
            => DtSavCond(id, delay, "Light party stacks", () => encounter.m08sQuakeCasts != 0,
                enter: EnterDtSav("QuakeIII"), exit: ExitDtSav("QuakeIII"), hints: ScriptTimelineHint.Raidwide);

        void M08SUltraviolentRay(uint id, float delay)
            => DtSavCond(id, delay, "Defamations + Line AOEs", () => encounter.m08sGleamingBeamCasts == 5,
                enter: EnterDtSav("UltraviolentRay", "GleamingBeam"), exit: ExitDtSav("UltraviolentRay", "GleamingBeam"));

        void M08STwinbite(uint id, float delay)
            => DtSavCond(id, delay, "Tankbusters", () => encounter.m08sTwinbiteCasts != 0,
                enter: EnterDtSav("Twinbite"), exit: ExitDtSav("Twinbite"), hints: ScriptTimelineHint.Tankbuster);

        void M08SHerosBlow(uint id, float delay)
            => DtSavCond(id, delay, "Cone + circle OR donut AOE", () => encounter.m08sHerosCasts != 0,
                enter: EnterDtSav("HerosBlow"), exit: ExitDtSav("HerosBlow"));

        void M08SMooncleaver1(uint id, float delay)
            => DtSavCond(id, delay, "Destroy a platform", () => encounter.m08sMooncleaver1Casts != 0,
                enter: EnterDtSav("Mooncleaver1"), exit: ExitDtSav("Mooncleaver1"));

        void M08SElementalPurge(uint id, float delay)
        {
            DtSavCond(id, delay, "Bind main tank", () => encounter.m08sHarvestBind != 0,
                enter: EnterDtSav("HuntersHarvest", "HuntersHarvestBait", "AerotemporalBlast", "GeotemporalBlast"));
            DtSavCond(id + 0x10u, 5.2f, "Stack + baited tankbusters", () => encounter.m08sGeoCasts != 0,
                exit: ExitDtSav("GeotemporalBlast", "HuntersHarvestBait", "AerotemporalBlast", "HuntersHarvest"));
        }

        void M08SProwlingGaleP2(uint id, float delay)
            => DtSavCond(id, delay, "Towers resolve", () => encounter.m08sProwlingP2Casts != 0,
                enter: EnterDtSav("ProwlingGaleP2"), exit: ExitDtSav("ProwlingGaleP2"));

        void M08STwofoldTempest(uint id, float delay)
        {
            for (var i = 1; i <= 4; ++i)
            {
                var offset = id + (uint)((i - 1) * 0x10u);
                var time = i == 1 ? delay : 7.1f;
                var casts = i;
                DtSavCond(offset, time, $"Baits {i} resolve", () => encounter.m08sTwofoldRectCasts == casts,
                    enter: i == 1 ? EnterDtSav("TwofoldTempestTetherVoidzone", "TwofoldTempestTetherAOE", "TwofoldTempestRect", "TwofoldTempestVoidzone") : null,
                    exit: i == 4 ? ExitDtSav("TwofoldTempestTetherVoidzone", "TwofoldTempestTetherAOE", "TwofoldTempestRect") : null);
            }
            DtSavCond(id + 0x40u, 5.9f, "Repair broken platform", () => encounter.m08sRepaired);
        }

        void M08SChampionsCircuit(uint id, float delay)
        {
            for (var i = 1; i <= 5; ++i)
            {
                var offset = id + (uint)((i - 1) * 0x10u);
                var time = i == 1 ? delay : 4.4f;
                var casts = i;
                DtSavCond(offset, time, $"Rotation {i}", () => encounter.m08sChampCasts == casts,
                    enter: i == 1 ? EnterDtSav("ChampionsCircuit", "GleamingBarrage") : null,
                    exit: i == 1 ? ExitDtSav("TwofoldTempestVoidzone") : i == 5 ? ExitDtSav("ChampionsCircuit", "GleamingBarrage") : null);
            }
        }

        void M08SRiseOfTheHuntersBlade(uint id, float delay)
        {
            DtSavActorCast(id, () => encounter.m08sBossP2, 43052u, delay, 7f, true, "Rise of the Hunter's Blade",
                enter: EnterDtSav("LamentOfTheCloseDistant"));
            DtSavActorCast(id + 0x10u, () => encounter.m08sBossP2, 42115u, 2.2f, 3f, true, "Lone Wolf's Lament");
            DtSavCond(id + 0x20u, 0.8f, "Tethers assigned", () => encounter.m08sLamentTethersAssigned);
            DtSavCond(id + 0x30u, 18.2f, "Towers resolve", () => encounter.m08sProwlingLastCasts != 0,
                enter: EnterDtSav("ProwlingGaleLast"), exit: ExitDtSav("ProwlingGaleLast"));
        }

        void M08SHowlingEight(uint id, float delay)
        {
            for (var i = 0; i < 5; ++i)
            {
                var phaseOffset = (uint)(i * 0x30u);
                var cast1Id = id + 0x10u + phaseOffset;
                var cast8Id = id + 0x20u + phaseOffset;
                var platformId = id + 0x30u + phaseOffset;
                var casts = i + 1;
                DtSavCond(cast1Id, i == 0 ? delay : 9.3f, $"Tower {casts} cast 1", () => encounter.m08sHowlingEightCasts == casts,
                    enter: i == 0 ? () =>
                    {
                        encounter.ActivateDawntrailSavageRule("HowlingEight");
                        encounter.ActivateDawntrailSavageRule("Mooncleaver2");
                        encounter.DeactivateDawntrailSavageRule("LamentOfTheCloseDistant");
                    } : null);
                DtSavCond(cast8Id, 6f, $"Tower {casts} cast 8", () => !encounter.m08sHowlingEightActive,
                    hints: ScriptTimelineHint.Raidwide);
                if (i < 4)
                    DtSavCond(platformId, 4.4f, "Destroy platform", () => encounter.m08sMooncleaver2Casts == casts);
            }
        }
    }

    // =========================================================================
    // M09S Vamp Fatale
    // =========================================================================
    private void BuildM09SVampFatale()
    {
        M09SKillerVoice(0u, 5.2f);
        M09SHardcore(0x10000u, 5.2f);
        M09SCurseOfTheBombpyre(0x30000u, 5f);
        M09SPreArena1(0x35000u, 6.9f);
        M09SArena1(0x40000u, 7f);
        M09SCrowdKill(0x50000u, 8.4f);
        M09SFinaleFatale(0x60000u, 12.8f);
        M09SAetherletting(0x70000u, 6f);
        M09SHardcore(0x80000u, 1.9f);
        M09SCurseOfTheBombpyre(0x90000u, 5.2f);
        M09SHalfMoon(0xA0000u, 5f);
        M09SArena2Start(0xB0000u, 5f);
        M09SArena2(0xC0000u, 5f);
        M09SHellInACell(0xD0000u, 8.5f);
        M09SSanguineScratch(0xE0000u, 22.1f);
        M09SEnrage(0xF0000u, 3.9f);
        Add(0xFF0000u, 10000f, "???", () => false);

        void M09SKillerVoice(uint id, float delay)
            => DtSavCast(id, 45956u, delay, 5f, "Raidwide",
                enter: EnterDtSav("KillerVoice"), exit: ExitDtSav("KillerVoice"), hints: ScriptTimelineHint.Raidwide);

        void M09SHardcore(uint id, float delay)
        {
            DtSavCast(id, 45914u, delay, 3f, enter: EnterDtSav("Hardcore"));
            DtSavCond(id + 0x10u, 2f, "Tankbuster spread", () => !encounter.m09sHasHardcoreBaits,
                exit: ExitDtSav("Hardcore"), hints: ScriptTimelineHint.Tankbuster);
        }

        void M09SCurseOfTheBombpyre(uint id, float delay)
        {
            DtSavCastStart(id, 45940u, delay,
                enter: EnterDtSav("VampStomp", "BombpyreRing", "BlastBeat", "CurseOfTheBombpyre", "BrutalRain"));
            DtSavCond(id + 0x10u, 5f, "Circle AOE", () => encounter.m09sVampStompCasts > 0,
                exit: ExitDtSav("VampStomp"));
            DtSavCond(id + 0x20u, 11f, "Bombpyre resolve", () => encounter.m09sBlastCasts >= 10,
                exit: ExitDtSav("BlastBeat"));
            DtSavCond(id + 0x30u, 2f, "Finish spreads", () => !encounter.m09sHasBombpyreSpreads,
                exit: ExitDtSav("CurseOfTheBombpyre", "BombpyreRing"));
        }

        void M09SPreArena1(uint id, float delay)
        {
            DtSavCond(id, delay, "Party stack", () => !encounter.m09sHasBrutalStacks,
                exit: ExitDtSav("BrutalRain"), checkDelay: 1f);
            DtSavCastStart(id + 0x10u, 45875u, 6.3f, enter: EnterDtSav("SadisticScreech"));
            DtSavCond(id + 0x20u, 5.9f, "Raidwide + Arena change", () => encounter.m09sArenaIsActive,
                exit: BothDtSav(ExitDtSav("SadisticScreech"), EnterDtSav("Coffinmaker", "Coffinfiller", "DeadWake", "HalfMoon")),
                hints: ScriptTimelineHint.Raidwide);
        }

        void M09SArena1(uint id, float delay)
        {
            DtSavCond(id, delay, "Coffinmaker spawn", () => encounter.m09sHasCoffinmaker);
            DtSavCond(id + 0x10u, 55.6f, "", () => encounter.m09sHalfMoonCasts >= 8);
            DtSavCastStart(id + 0x20u, 45875u, 9.2f, enter: EnterDtSav("SadisticScreech"));
            DtSavCond(id + 0x30u, 5.7f, "Raidwide + Arena change", () => !encounter.m09sArenaIsActive,
                exit: ExitDtSav("SadisticScreech", "Coffinfiller", "DeadWake", "HalfMoon"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void M09SCrowdKill(uint id, float delay)
        {
            DtSavCast(id, 45886u, delay, 0.5f, enter: EnterDtSav("CrowdKill"));
            DtSavCond(id + 0x10u, 5.3f, "Raidwide", () => encounter.m09sCrowdKillCasts > 0,
                exit: ExitDtSav("CrowdKill"), hints: ScriptTimelineHint.Raidwide);
        }

        void M09SFinaleFatale(uint id, float delay)
        {
            DtSavCastStart(id, 45888u, delay, enter: EnterDtSav("FinaleFatale"));
            DtSavCond(id + 0x10u, 6.1f, "Raidwide", () => encounter.m09sFinaleFataleCasts > 0,
                enter: EnterDtSav("PulpingPulse"), exit: ExitDtSav("FinaleFatale"), hints: ScriptTimelineHint.Raidwide);
        }

        void M09SAetherletting(uint id, float delay)
        {
            DtSavCastStart(id, 45967u, delay, "Aetherletting",
                enter: EnterDtSav("AetherlettingCone", "AetherlettingPuddle", "AetherlettingCross"));
            DtSavCond(id + 0x10u, 4f, "Cones start", () => encounter.m09sHasAetherCones);
            DtSavCond(id + 0x20u, 15.2f, "Cones end", () => encounter.m09sAetherConeCasts >= 8,
                exit: ExitDtSav("AetherlettingCone"));
            DtSavCond(id + 0x30u, 1.9f, "Puddles end", () => encounter.m09sAetherPuddleFinished >= 8,
                exit: ExitDtSav("AetherlettingPuddle"));
            DtSavCond(id + 0x40u, 14.5f, "Crosses end", () => encounter.m09sAetherCrossCasts >= 8,
                enter: EnterDtSav("HalfMoon"), exit: ExitDtSav("AetherlettingCross"));
        }

        void M09SHalfMoon(uint id, float delay)
        {
            DtSavCond(id, delay, "Cleave 1", () => encounter.m09sHalfMoonCasts > 0);
            DtSavCond(id + 0x10u, 3f, "Cleave 2", () => encounter.m09sHalfMoonCasts > 1,
                exit: BothDtSav(ExitDtSav("HalfMoon"), EnterDtSav("BrutalRain")));
            DtSavCond(id + 0x20u, 2.1f, "", () => encounter.m09sHasBrutalStacks);
            DtSavCond(id + 0x30u, 10.1f, "Party stack", () => !encounter.m09sHasBrutalStacks,
                exit: ExitDtSav("BrutalRain"));
        }

        void M09SArena2Start(uint id, float delay)
        {
            DtSavCast(id, 45892u, delay, 2.8f, enter: EnterDtSav("InsatiableThirst"));
            DtSavCond(id + 0x10u, 3.2f, "Raidwide", () => encounter.m09sInsatiableThirstCasts > 0,
                exit: ExitDtSav("InsatiableThirst"), hints: ScriptTimelineHint.Raidwide);
            DtSavCastStart(id + 0x10u, 45875u, 7.3f, enter: EnterDtSav("SadisticScreech", "GravegrazerBig", "GravegrazerSmall"));
            DtSavCond(id + 0x20u, 5.9f, "Raidwide + Arena change", () => encounter.m09sArenaIsActive,
                exit: ExitDtSav("SadisticScreech"), hints: ScriptTimelineHint.Raidwide);
        }

        void M09SArena2(uint id, float delay)
        {
            DtSavCond(id, delay, "", () => encounter.m09sArenaIsActive,
                enter: EnterDtSav("DeadlyDoornail", "FatalFlail", "Plummet", "Electrocution", "ElectrocutionVoidzone"));
            DtSavCond(id + 0x10u, 12.2f, "Tank towers 1", () => encounter.m09sPlummetCasts > 0);
            M09SKillerVoice(id + 0x20u, 4f);
            DtSavCond(id + 0x30u, 9.1f, "Tank towers 2", () => encounter.m09sPlummetCasts > 2);
            M09SKillerVoice(id + 0x40u, 4f);
            DtSavCond(id + 0x50u, 9.1f, "Tank towers 3", () => encounter.m09sPlummetCasts > 4);
            DtSavCastStart(id + 0x60u, 45875u, 18f, enter: EnterDtSav("SadisticScreech"));
            DtSavCond(id + 0x70u, 5.7f, "Raidwide + Arena change", () => !encounter.m09sArenaIsActive,
                exit: ExitDtSav("SadisticScreech", "GravegrazerBig", "GravegrazerSmall", "DeadlyDoornail", "FatalFlail", "Plummet", "Electrocution", "ElectrocutionVoidzone"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void M09SHellInACell(uint id, float delay)
        {
            M09SCrowdKill(id, delay);
            DtSavCastStart(id + 0x10u, 45888u, 12.8f, enter: EnterDtSav("FinaleFatale"));
            DtSavCond(id + 0x20u, 6.1f, "Raidwide", () => encounter.m09sFinaleFataleCasts > 0,
                exit: BothDtSav(ExitDtSav("FinaleFatale"), EnterDtSav("BloodyBondage")), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x30u, 11f, "Towers (party 1)", () => encounter.m09sBloodyCasts > 0,
                enter: EnterDtSav("CharnelCells"),
                exit: () =>
                {
                    encounter.ActivateDawntrailSavageRule("UltrasonicSpreadTank");
                    encounter.ActivateDawntrailSavageRule("UltrasonicSpreadRest");
                    encounter.ActivateDawntrailSavageRule("UltrasonicAmp");
                    encounter.DeactivateDawntrailSavageRule("PulpingPulse");
                });
            DtSavCond(id + 0x40u, 22.4f, "Towers (party 2)", () => encounter.m09sBloodyCasts > 4,
                enter: EnterDtSav("PulpingPulse"),
                exit: BothDtSav(EnterDtSav("CharnelCells"), ExitDtSav("BloodyBondage")));
            DtSavCond(id + 0x50u, 24.2f, "", () => encounter.m09sPulpingPulseCasts > 10,
                exit: BothDtSav(EnterDtSav("BloodyBondageUndeadDeathmatch"),
                    ExitDtSav("CharnelCells", "UltrasonicSpreadTank", "UltrasonicSpreadRest", "UltrasonicAmp")));
            DtSavCond(id + 0x60u, 6.2f, "Light party towers", () => encounter.m09sDeathmatchCasts > 0,
                exit: BothDtSav(ExitDtSav("BloodyBondageUndeadDeathmatch"), EnterDtSav("SanguineScratch", "BreakdownWing")));
        }

        void M09SSanguineScratch(uint id, float delay)
        {
            DtSavCond(id, delay, "Bat explosion 1", () => encounter.m09sBreakdownCasts > 0);
            DtSavCond(id + 0x10u, 21.3f, "Bat explosion 2", () => encounter.m09sBreakdownCasts > 2,
                exit: BothDtSav(ExitDtSav("BreakdownWing", "SanguineScratch"), EnterDtSav("BrutalRain")));
            DtSavCond(id + 0x20u, 1.7f, "Party stack", () => encounter.m09sHasBrutalStacks);
            DtSavCond(id + 0x30u, 10f, "Stack resolve", () => !encounter.m09sHasBrutalStacks,
                exit: BothDtSav(ExitDtSav("BrutalRain"), EnterDtSav("HalfMoon")));
        }

        void M09SEnrage(uint id, float delay)
        {
            M09SCurseOfTheBombpyre(id, delay);
            DtSavCond(id + 0x10u, 4.8f, "Cleave 1", () => encounter.m09sHalfMoonCasts > 0);
            DtSavCond(id + 0x20u, 3f, "Cleave 2", () => encounter.m09sHalfMoonCasts > 1,
                exit: BothDtSav(ExitDtSav("HalfMoon"), EnterDtSav("SanguineScratch")));
            M09SHardcore(id + 0x30u, 2.2f);
            DtSavCond(id + 0x40u, 21.9f, "", () => encounter.m09sScratchCasts >= 40,
                exit: ExitDtSav("SanguineScratch"));
            DtSavCast(id + 0x50u, 45892u, 4.6f, 2.8f, enter: EnterDtSav("InsatiableThirst"));
            DtSavCond(id + 0x60u, 3.2f, "Raidwide", () => encounter.m09sInsatiableThirstCasts > 0,
                exit: ExitDtSav("InsatiableThirst"), hints: ScriptTimelineHint.Raidwide);
            M09SCrowdKill(id + 0x70u, 7.9f);
            DtSavCast(id + 0x80u, 45934u, 14f, 10f, "Enrage");
        }
    }

    // =========================================================================
    // M10S The Xtremes
    // =========================================================================
    private void BuildM10STheXtremes()
    {
        encounter.ActivateDawntrailSavageRule("ArenaChanges");
        encounter.ActivateDawntrailSavageRule("DebuffTracker");

        M10SRedHot(0u, 9.3f);
        M10SDeepBlue(0x10000u, 1.9f);
        M10SXtremeSpectacular(0x20000u, 8.2f);
        M10SInsaneAir1(0x30000u, 3.9f);
        M10SSnaking(0x40000u, 10.9f);
        M10SDeepAerial(0x50000u, 8.4f);
        M10SSplitArena(0x60000u, 10.7f);
        M10SInsaneAir2(0x70000u, 10.6f);
        M10SAlleyOopPyro(0x80000u, 16.2f);
        DtSavCast(0x90000u, 46588u, 12.5f, 9f, "Enrage");
        Add(0xFF0000u, 10000f, "???", () => false);

        void M10SRedHot(uint id, float delay)
        {
            DtSavCast(id, 46518u, delay, 5f, "Shared tankbuster AOE",
                enter: EnterDtSav("HotImpact"),
                exit: BothDtSav(EnterDtSav("FlameFloater", "FlameFloaterPuddle"), ExitDtSav("HotImpact")),
                hints: ScriptTimelineHint.Tankbuster);

            DtSavCond(id + 0x10u, 8.4f, "Flame Floater order", () => encounter.m10sFlameActive);
            DtSavCond(id + 0x11u, 7.4f, "Flame Floater start", () => encounter.m10sFlameCasts > 0);
            DtSavCond(id + 0x12u, 9.7f, "Flame Floater end", () => encounter.m10sFlameCasts >= 4,
                exit: BothDtSav(EnterDtSav("AlleyOopInferno", "AlleyOopInfernoPuddle"), ExitDtSav("FlameFloater")));

            DtSavCond(id + 0x20u, 13.2f, "Spread puddles", () => encounter.m10sInfernoFinished > 0,
                exit: ExitDtSav("AlleyOopInferno"));

            DtSavCastStart(id + 0x30u, 46537u, 4.5f, "Bait safe cone",
                exit: EnterDtSav("CutbackBlaze", "CutbackBlazePuddle"));
            DtSavCond(id + 0x31u, 5.2f, "", () => encounter.m10sCutbackCasts > 0,
                exit: BothDtSav(EnterDtSav("Pyrorotation", "PyrorotationPuddle"), ExitDtSav("CutbackBlaze")));

            DtSavCond(id + 0x40u, 6.5f, "Stack x3 start", () => encounter.m10sPyroCastCounter > 0 || encounter.m10sPyroFinished > 0);
            DtSavCond(id + 0x41u, 4f, "", () => !encounter.m10sHasPyro,
                exit: ExitDtSav("Pyrorotation"));

            DtSavCast(id + 0x50u, 46520u, 4.3f, 5f, "Raidwide",
                enter: EnterDtSav("DiversDareRed"),
                exit: ExitDtSav("DiversDareRed", "FlameFloaterPuddle", "AlleyOopInfernoPuddle", "CutbackBlazePuddle", "PyrorotationPuddle"),
                hints: ScriptTimelineHint.Raidwide);

            DtSavActorTargetable(id + 0x60u, () => encounter.Primary, false, 6.4f, "Red untargetable",
                hints: ScriptTimelineHint.DowntimeStart);
        }

        void M10SDeepBlue(uint id, float delay)
        {
            DtSavActorTargetable(id, () => encounter.M10SDeepBlue, true, delay, "Blue targetable",
                enter: EnterDtSav("FreakyPyrotation", "AwesomeSplashSlab"));

            DtSavActorTargetable(id + 0x10u, () => encounter.M10SDeepBlue, false, 15.4f, "Untargetable",
                enter: EnterDtSav("SickSwell1", "SickestTakeOff"));

            DtSavCond(id + 0x20u, 11.7f, "Stack/spread", () => !encounter.m10sSplashActive,
                exit: BothDtSav(EnterDtSav("AlleyOopWater", "AlleyOopWaterAfter"),
                    ExitDtSav("SickSwell1", "SickestTakeOff", "AwesomeSplashSlab", "FreakyPyrotation")));

            DtSavCond(id + 0x30u, 8.3f, "Cones", () => encounter.m10sAlleyWaterCasts > 0,
                enter: () => encounter.SetM10SAlleyWaterState(1));
            DtSavCond(id + 0x40u, 2.5f, "Followup", () => encounter.m10sAlleyAfterCasts > 0,
                exit: ExitDtSav("AlleyOopWater", "AlleyOopWaterAfter"));

            DtSavActorCast(id + 0x50u, () => encounter.M10SDeepBlue, 46519u, 3f, 5f, true, "",
                enter: EnterDtSav("DeepImpact", "DeepImpactKnockback"));
            DtSavCond(id + 0x51u, 0.8f, "Baited tankbuster cleave", () => !encounter.m10sHasDeepImpactBaits,
                exit: ExitDtSav("DeepImpactKnockback", "DeepImpact"), hints: ScriptTimelineHint.Tankbuster, checkDelay: 1f);

            DtSavActorCast(id + 0x60u, () => encounter.M10SDeepBlue, 46521u, 1.4f, 5f, true, "Raidwide",
                hints: ScriptTimelineHint.Raidwide);
        }

        void M10SXtremeSpectacular(uint id, float delay)
        {
            DtSavActorTargetable(id, () => encounter.Primary, true, delay, "Red targetable",
                exit: EnterDtSav("XtremeSpectacular", "XtremeSpectacularLast"));

            DtSavActorTargetable(id + 0x10u, () => encounter.Primary, false, 10.1f, "Both untargetable");
            DtSavCond(id + 0x20u, 7f, "Proximity AOE", () => encounter.m10sXtremeSpecCasts > 0);
            DtSavCond(id + 0x30u, 4.8f, "Raidwides", () => encounter.m10sXtremeSpecLastCasts > 0,
                exit: ExitDtSav("XtremeSpectacular", "XtremeSpectacularLast"), hints: ScriptTimelineHint.Raidwide);
        }

        void M10SInsaneAir1(uint id, float delay)
        {
            DtSavActorTargetable(id, () => encounter.Primary, true, delay, "Both targetable",
                enter: EnterDtSav("InsaneAirTest", "PyrorotationPuddle", "BlastingSnapPuddle"));
            DtSavCastStart(id + 0x10u, 47255u, 11.3f, "Insane Air start");
            DtSavCond(id + 0x20u, 5.9f, "1st mechanic", () => encounter.m10sHasInsaneBaits);
            DtSavCond(id + 0x30u, 31f, "Insane Air end", () => !encounter.m10sHasInsaneBaits,
                exit: ExitDtSav("InsaneAirTest"));
            DtSavCast(id + 0x40u, 46520u, 4.7f, 5.1f, "Raidwide",
                exit: ExitDtSav("PyrorotationPuddle", "BlastingSnapPuddle"), hints: ScriptTimelineHint.Raidwide);
        }

        void M10SSnaking(uint id, float delay)
        {
            DtSavCast(id, 45953u, delay, 5f, "Raidwide (snaking)",
                enter: EnterDtSavIfInactive("Firesnaking", "Watersnaking", "AlleyOopWater", "AlleyOopWaterAfter", "AlleyOopInferno", "AlleyOopInfernoPuddle"),
                hints: ScriptTimelineHint.Raidwide);

            DtSavCond(id + 0x10u, 13f, "Cones + puddles", () => encounter.m10sAlleyWaterCasts > 0,
                enter: () => encounter.SetM10SAlleyWaterState(2),
                exit: ExitDtSav("AlleyOopWater", "AlleyOopInferno"));

            DtSavCond(id + 0x20u, 2.7f, "Followup", () => encounter.m10sAlleyAfterCasts > 0,
                enter: EnterDtSav("DeepVarial", "AlleyOopInferno"),
                exit: BothDtSav(EnterDtSav("SickSwell1", "SickestTakeOff"), ExitDtSav("AlleyOopWaterAfter")));

            DtSavCast(id + 0x30u, 46464u, 3.3f, 5f, "Shared tankbuster",
                enter: EnterDtSav("HotImpact2"),
                exit: BothDtSav(EnterDtSav("AwesomeSplashSlabAerial"), ExitDtSav("HotImpact2")),
                hints: ScriptTimelineHint.Tankbuster);

            DtSavActorCast(id + 0x40u, () => encounter.M10SDeepBlue, 46547u, 1.1f, 6.8f, true, "Big cone AOE",
                enter: EnterDtSav("SteamBurst"), exit: ExitDtSav("DeepVarial"));

            DtSavCond(id + 0x50u, 4.9f, "Stack/spreads", () => encounter.m10sInfernoFinished > 0,
                enter: EnterDtSav("FreakyPyrotation", "AwesomeSplashSlab"),
                exit: ExitDtSav("AlleyOopInferno", "AwesomeSplashSlabAerial"));

            DtSavCastStart(id + 0x60u, 46532u, 3.8f, "Fire baits start", enter: EnterDtSav("HotAerial"));
            DtSavCond(id + 0x70u, 17.7f, "Knockback", () => encounter.m10sSickSwellCasts > 0,
                exit: ExitDtSav("SickSwell1", "SickestTakeOff"), hints: ScriptTimelineHint.Knockback);

            DtSavCond(id + 0x80u, 2.6f, "Water stack/spread", () => !encounter.m10sSplashActive,
                exit: BothDtSav(EnterDtSav("CutbackBlaze"), ExitDtSav("AwesomeSplashSlab", "FreakyPyrotation")));

            DtSavCond(id + 0x90u, 3.6f, "Bait safe cone", () => encounter.m10sCutbackCasts > 0,
                enter: EnterDtSav("CutbackBlazePuddle"), exit: ExitDtSav("CutbackBlaze"));

            DtSavActorCast(id + 0xA0u, () => encounter.M10SDeepBlue, 46519u, 0.7f, 5f, true, "",
                enter: EnterDtSav("DeepImpact", "DeepImpactKnockback"));
            DtSavCond(id + 0xA1u, 0.8f, "Baited tankbuster cleave", () => !encounter.m10sHasDeepImpactBaits,
                exit: ExitDtSav("DeepImpactKnockback", "DeepImpact"), hints: ScriptTimelineHint.Tankbuster, checkDelay: 1f);

            DtSavCast(id + 0xB0u, 46520u, 2.1f, 5f, "Raidwide",
                enter: EnterDtSav("DiversDareRed", "DiversDareBlue"),
                exit: ExitDtSav("DiversDareRed", "DiversDareBlue", "AlleyOopInfernoPuddle", "CutbackBlazePuddle", "SteamBurst"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void M10SDeepAerial(uint id, float delay)
        {
            DtSavCond(id, delay, "", () => encounter.m10sHasDeepAerialTowers, enter: EnterDtSav("DeepAerial"));
            DtSavCond(id + 0x10u, 6f, "Towers + arena change", () => encounter.m10sDeepAerialCasts > 0, exit: ExitDtSav("DeepAerial"));
            DtSavActorTargetable(id + 0x20u, () => encounter.M10SWateryGrave, true, 3.3f, "Orb targetable",
                exit: EnterDtSav("WateryGrave", "ScathingSteam", "RedTether", "BlueTether"));
            DtSavCastStart(id + 0x30u, 46533u, 3f, "Deep aerial start");
            DtSavCond(id + 0x40u, 48.3f, "Deep aerial finish", () => encounter.m10sRedTetherCasts >= 6);
            DtSavCast(id + 0x50u, 46520u, 5.3f, 5f, "Raidwide",
                enter: EnterDtSav("DiversDareRed", "DiversDareBlue"),
                exit: BothDtSav(EnterDtSav("SickestTakeOff", "SickSwell1"),
                    ExitDtSav("DiversDareRed", "DiversDareBlue", "WateryGrave", "ScathingSteam", "RedTether", "BlueTether")),
                hints: ScriptTimelineHint.Raidwide);
        }

        void M10SSplitArena(uint id, float delay)
        {
            DtSavCast(id, 46548u, delay, 5f, "Arena split",
                enter: EnterDtSav("FlameFloaterSplit", "FlameFloaterPuddle"),
                exit: ExitDtSav("FlameFloaterSplit"));

            DtSavCast(id + 0x10u, 46528u, 4f, 5.1f, "Flame puddles",
                enter: EnterDtSav("AlleyOopInferno", "AlleyOopInfernoPuddle"),
                exit: BothDtSav(EnterDtSav("SteamBurst", "AlleyOopWater", "AlleyOopWaterAfter"), ExitDtSav("AlleyOopInferno")));

            DtSavCond(id + 0x20u, 8.3f, "Cones", () => encounter.m10sAlleyWaterCasts > 0,
                enter: () =>
                {
                    encounter.SetM10SAlleyWaterState(3);
                    encounter.ActivateDawntrailSavageRule("FreakyPyrotation");
                    encounter.ActivateDawntrailSavageRule("PyrorotationPuddle");
                    encounter.ActivateDawntrailSavageRule("AwesomeSplashSlab");
                });
            DtSavCond(id + 0x30u, 2.5f, "Followup", () => encounter.m10sAlleyAfterCasts > 0,
                exit: ExitDtSav("AlleyOopWater", "AlleyOopWaterAfter"));

            DtSavCond(id + 0x40u, 5.3f, "Fire puddles", () => encounter.m10sFreakyFinished > 0);
            DtSavCond(id + 0x50u, 7.5f, "Knockback", () => encounter.m10sSickSwellCasts > 0,
                exit: ExitDtSav("SickestTakeOff", "SickSwell1"), hints: ScriptTimelineHint.Knockback);

            DtSavCond(id + 0x60u, 2.6f, "LP stack", () => !encounter.m10sSplashActive,
                enter: EnterDtSav("DiversDareRed", "DiversDareBlue"),
                exit: ExitDtSav("AwesomeSplashSlab"));

            DtSavCond(id + 0x70u, 4.7f, "Raidwide", () => encounter.m10sDiversDareRedCasts > 0,
                enter: ExitDtSav("AlleyOopInfernoPuddle"),
                exit: ExitDtSav("SteamBurst", "DiversDareRed", "DiversDareBlue", "PyrorotationPuddle"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void M10SInsaneAir2(uint id, float delay)
        {
            DtSavCast(id, 46510u, delay, 5f, "Raidwide (snaking)",
                enter: EnterDtSavIfInactive("XtremeFiresnaking", "XtremeWatersnaking"),
                exit: EnterDtSav("InsaneAirTest"), hints: ScriptTimelineHint.Raidwide);
            DtSavCond(id + 0x10u, 8f, "Insane Air 2 start", () => encounter.m10sHasInsaneBaits);
            DtSavCond(id + 0x20u, 41f, "Insane Air end", () => !encounter.m10sHasInsaneBaits,
                enter: EnterDtSav("Bailout", "BlastingSnapPuddle", "PyrorotationPuddle"),
                exit: ExitDtSav("InsaneAirTest"));
            DtSavCast(id + 0x30u, 46520u, 4.7f, 5f, "Raidwide",
                enter: EnterDtSav("DiversDareRed", "DiversDareBlue"),
                exit: BothDtSav(EnterDtSav("AlleyOopWater"),
                    ExitDtSav("Bailout", "BlastingSnapPuddle", "PyrorotationPuddle", "DiversDareRed", "DiversDareBlue")),
                hints: ScriptTimelineHint.Raidwide);
        }

        void M10SAlleyOopPyro(uint id, float delay)
        {
            DtSavCond(id, delay, "Cones + puddle bait", () => encounter.m10sAlleyWaterCasts > 0,
                enter: () =>
                {
                    encounter.SetM10SAlleyWaterState(4);
                    encounter.ActivateDawntrailSavageRule("AlleyOopWaterAfter");
                    encounter.ActivateDawntrailSavageRule("AlleyOopInferno");
                    encounter.ActivateDawntrailSavageRule("AlleyOopInfernoPuddle");
                    encounter.ActivateDawntrailSavageRule("SteamBurst");
                },
                exit: BothDtSav(EnterDtSav("DeepImpact", "DeepImpactKnockback", "Pyrorotation", "PyrorotationPuddle"),
                    ExitDtSav("AlleyOopWater")));

            DtSavCond(id + 0x10u, 2.6f, "Followup + puddles", () => encounter.m10sAlleyAfterCasts > 0,
                exit: ExitDtSav("AlleyOopWaterAfter", "AlleyOopInferno"));

            DtSavCond(id + 0x20u, 3.3f, "", () => encounter.m10sHasPyro);
            DtSavCond(id + 0x21u, 5.7f, "Puddles + baited tankbuster cleave", () => encounter.m10sDeepImpactCasts > 0,
                hints: ScriptTimelineHint.Tankbuster);

            DtSavCond(id + 0x30u, 9.2f, "Finish puddles", () => !encounter.m10sHasPyro,
                exit: ExitDtSav("DeepImpact", "DeepImpactKnockback", "Pyrorotation"));

            DtSavCast(id + 0x40u, 46520u, 4.4f, 5f, "Raidwide 1",
                enter: EnterDtSav("DiversDareRed", "DiversDareBlue"),
                exit: ExitDtSav("PyrorotationPuddle"), hints: ScriptTimelineHint.Raidwide);
            DtSavCast(id + 0x50u, 46520u, 4.2f, 5f, "Raidwide 2",
                exit: ExitDtSav("DiversDareRed", "DiversDareBlue"), hints: ScriptTimelineHint.Raidwide);
        }
    }

    // =========================================================================
    // M11S The Tyrant
    // =========================================================================
    private void BuildM11STheTyrant()
    {
        encounter.ActivateDawntrailSavageRule("ArenaChanges");

        DtSavCast(0u, 46086u, 0f, 5f, "Crown of Arcadia",
            enter: EnterDtSav("CrownOfArcadia"),
            exit: EnterDtSav(
                "RawSteelTrophyAxe", "RawSteelTrophyScythe", "AssaultWeaponTimeline", "AssaultFloorPredictor",
                "AssaultWeaponSafeSpots", "AssaultEvolvedSword", "AssaultEvolvedAxeStack", "AssaultEvolvedScythe",
                "Cometite", "Comet", "CrushingComet", "EyeOfTheHurricane", "Explosion", "MaelstromVoidZones",
                "MaelstromGustCones", "MaelstromBaitSafeSpots", "GreatWallOfFire", "GreatWallOfFireExplosion",
                "OrbitalOmen", "FireAndFury", "MeteorainComets", "FearsomeFireball", "CosmicKiss",
                "CometTethers", "TripleTyrannhilation", "Flatliner", "FlatlinerKB",
                "DanceOfDomination", "Charybdistopia", "UltimateTrophyWeapons", "OneAndOnly", "Shockwave"),
            hints: ScriptTimelineHint.Raidwide);

        DtSavCond(0x10u, 362f, "Majestic Meteor", () => encounter.Primary?.Actor.Cast?.ActionId == 46144u,
            exit: () =>
            {
                ExitDtSav(
                    "RawSteelTrophyAxe", "RawSteelTrophyScythe", "AssaultWeaponTimeline", "AssaultFloorPredictor",
                    "AssaultWeaponSafeSpots", "AssaultEvolvedSword", "AssaultEvolvedAxeStack", "AssaultEvolvedScythe",
                    "Cometite", "Comet", "CrushingComet", "EyeOfTheHurricane", "Explosion", "MaelstromVoidZones",
                    "MaelstromGustCones", "MaelstromBaitSafeSpots", "FearsomeFireball", "CosmicKiss",
                    "CometTethers", "TripleTyrannhilation", "Flatliner", "FlatlinerKB",
                    "DanceOfDomination", "Charybdistopia", "UltimateTrophyWeapons", "OneAndOnly", "Shockwave")();
                EnterDtSav(
                    "GreatWallOfFire", "GreatWallOfFireExplosion", "OrbitalOmen", "FireAndFury",
                    "ExplosionTowers", "ExplosionTowerKnockback", "MajesticMeteor", "Tether1", "Tether2",
                    "FireBreath", "MeteorainPortals", "MeteorMechanicHints", "ExplosionTowerHints",
                    "MassiveMeteor", "ArcadionAvalanche", "ArcadionAvalancheSmash", "MajesticMeteorStorm",
                    "MammothMeteor", "AtomicImpact", "AtomicImpactVoidZones", "AtomicImpactBaitPath",
                    "CosmicKissTowers", "WeightyImpactTowers", "TwoWayFireball", "FourWayFireball", "HeartBreakerTower")();
            });

        DtSavCond(0x20u, 300f, "Ecliptic Stampede", () => encounter.Primary?.Actor.Cast?.ActionId == 46162u,
            exit: () =>
            {
                ExitDtSav(
                    "FireBreath", "MeteorainPortals", "MeteorMechanicHints",
                    "ArcadionAvalanche", "ArcadionAvalancheSmash",
                    "ExplosionTowers", "ExplosionTowerKnockback", "ExplosionTowerHints")();
                EnterDtSav(
                    "CrownOfArcadia", "GreatWallOfFire", "GreatWallOfFireExplosion", "OrbitalOmen",
                    "FireAndFury", "Tether1", "Tether2", "MassiveMeteor", "MammothMeteor", "AtomicImpact",
                    "AtomicImpactVoidZones", "AtomicImpactBaitPath", "CosmicKissTowers", "WeightyImpactTowers",
                    "TwoWayFireball", "FourWayFireball", "HeartBreakerTower")();
            });

        Add(0x30u, 1000f, "Final Phase", () => false);
    }

    // =========================================================================
    // M12S P1 Lindwurm
    // =========================================================================
    private void BuildM12SLindwurm()
    {
        DtSavCond(0u, 340f, "Slaughtershed", () => encounter.m12s1SlaughtershedCasts > 0,
            enter: EnterDtSav(
                "Slaughtershed", "TheFixer", "MortalSlayer", "BurstingGrotesquerieAct1",
                "SharedGrotesquerieAct1", "DirectedGrotesquerieAct1", "PhagocyteSpotlight0",
                "RavenousReach1", "DramaticLysis0", "FourthWallFusion0", "Burst",
                "VisceralBurst", "FourthWallFusion2", "GrotesquerieAct2", "PhagocyteSpotlight1",
                "CruelCoil", "unk_46194", "DramaticLysis2", "UnmitigatedExplosion", "Constrictor",
                "Splattershed2", "GrotesquerieAct3", "GrandEntrance1", "GrandEntrance3",
                "GrandEntrance0", "BringDownTheHouse0", "BringDownTheHouse1", "DramaticLysis1",
                "SplitScourge1", "GrandEntrance2", "BringDownTheHouse2", "GrotesquerieCurtainCall",
                "Slaughtershed0", "DramaticLysis4", "DramaticLysis", "FourthWallFusion1",
                "RaptorKnuckles2", "SerpentineScourge2", "RefreshingOverkill2", "RefreshingOverkill1",
                "unk_48028", "unk_46395", "ArcadiaAflame", "TopTierSlam1", "WingedScourge2",
                "MightyMagic1", "EsotericFinisher", "FirefallSplash1", "ManaBurst1",
                "HeavySlam0", "UnmitigatedImpact", "HeavySlam2"),
            checkDelay: 300f,
            maxOverdue: 300f);

        Add(0x10000u, 700f, "Slaughtershed to Clear", () => false,
            enter: EnterDtSav("SerpentineScourge", "RaptorKnuckles"));
    }

    // =========================================================================
    // M12S P2 The Lindwurm
    // =========================================================================
    private void BuildM12S2TheLindwurm()
    {
        DtSavM12S2Replication1(0u, 10.2f);
        DtSavM12S2Replication2(0x10000u, 11.2f);
        DtSavM12S2BloodMana(0x20000u, 15f);
        DtSavM12S2IdyllicDream(0x30000u, 11.2f);
        DtSavM12S2DoubleSobat(0x40000u, 3.2f);
        DtSavM12S2ArcadianHell(0x50000u, 8.4f);

        void DtSavM12S2Replication1(uint id, float delay)
        {
            DtSavCast(id, 46376u, delay, 5f, "Raidwide",
                enter: EnterDtSav("ArcadiaAflame"),
                exit: ExitDtSav("ArcadiaAflame"),
                hints: ScriptTimelineHint.Raidwide);

            DtSavCast(id + 0x100u, 46296u, 9.5f, 3f, "",
                enter: () =>
                {
                    EnterDtSav("Replication1SecondBait", "Replication1Guidance", "WingedScourge",
                        "WingedScourgeSecond", "MightyMagicTopTierSlamFirstBait", "SnakingKick")();
                    encounter.m12s2SnakingRisky = false;
                });

            DtSavCond(id + 0x110u, 11.6f, "Fire bait", () => encounter.m12s2Rep1FirstFire > 0);
            DtSavCond(id + 0x111u, 0.8f, "Cones", () => encounter.m12s2WingedScourgeCasts > 0);
            DtSavCond(id + 0x112u, 0.3f, "Dark baits", () => encounter.m12s2Rep1FirstDark > 0,
                exit: () =>
                {
                    ExitDtSav("MightyMagicTopTierSlamFirstBait")();
                    encounter.m12s2SnakingRisky = true;
                });

            DtSavCond(id + 0x120u, 4.6f, "Half-room cleave", () => encounter.m12s2SnakingKickCasts > 0,
                enter: EnterDtSav("MightyMagicTopTierSlamSecondBait"),
                exit: ExitDtSav("SnakingKick"));

            DtSavCond(id + 0x130u, 12.6f, "", () => encounter.m12s2WingedScourgeActiveCasts > 0,
                exit: ExitDtSav("WingedScourgeSecond"));

            DtSavCond(id + 0x140u, 3.2f, "Fire baits", () => encounter.m12s2Rep1SecondFire > 0);
            DtSavCond(id + 0x141u, 0.8f, "Cones", () => encounter.m12s2WingedScourgeCasts > 4);
            DtSavCond(id + 0x142u, 0.3f, "Dark baits", () => encounter.m12s2Rep1SecondDark > 0,
                exit: ExitDtSav("MightyMagicTopTierSlamSecondBait", "Replication1SecondBait", "Replication1Guidance", "WingedScourge"));

            DtSavM12S2DoubleSobat(id + 0x200u, 2.4f);
        }

        void DtSavM12S2DoubleSobat(uint id, float delay)
        {
            DtSavCastStart(id, 46368u, delay, "",
                enter: EnterDtSav("DoubleSobatBuster", "DoubleSobatRepeat"));
            DtSavCond(id + 1u, 5.6f, "Half-room buster", () => encounter.m12s2DoubleSobatBusterCasts > 0,
                exit: ExitDtSav("DoubleSobatBuster"),
                hints: ScriptTimelineHint.Tankbuster);
            DtSavCond(id + 0x10u, 4.6f, "Half-room cleave", () => encounter.m12s2DoubleSobatRepeatCasts > 0,
                enter: () =>
                {
                    encounter.ActivateDawntrailSavageRule("EsotericFinisher");
                    encounter.m12s2EsotericEnableHints = false;
                },
                exit: () =>
                {
                    encounter.DeactivateDawntrailSavageRule("DoubleSobatRepeat");
                    encounter.m12s2EsotericEnableHints = true;
                });
            DtSavCond(id + 0x20u, 2.5f, "Double tankbuster", () => encounter.m12s2EsotericCasts > 0,
                exit: ExitDtSav("EsotericFinisher"),
                hints: ScriptTimelineHint.Tankbuster);
        }

        void DtSavM12S2Replication2(uint id, float delay)
        {
            DtSavCast(id, 46305u, delay, 3f, "", enter: EnterDtSav("Replication2Staging"));
            DtSavCond(id + 3u, 7.9f, "Player clones appear", () => encounter.m12s2Rep2PlayersAssigned);
            DtSavCast(id + 0x10u, 46296u, 3.3f, 3f);

            DtSavCond(id + 0x100u, 16.5f, "Clone tethers", () => encounter.m12s2Rep2WurmsAssigned);
            DtSavCastStart(id + 0x101u, 46307u, 0.1f, "",
                enter: () =>
                {
                    EnterDtSav("Replication2FirefallSplash", "Replication2ScaldingWaves", "Replication2ManaBurst", "SnakingKick")();
                    encounter.m12s2SnakingRisky = false;
                });

            DtSavCond(id + 0x110u, 5.9f, "Boss jumps (spread)", () => encounter.m12s2Rep2FirefallCasts > 0,
                exit: ExitDtSav("Replication2FirefallSplash"));
            DtSavCond(id + 0x111u, 0.6f, "Proteans", () => encounter.m12s2Rep2ScaldingCasts > 0);
            DtSavCond(id + 0x112u, 1.4f, "Defamations", () => encounter.m12s2Rep2ManaBurstCasts > 0,
                enter: EnterDtSav("Replication2HeavySlam", "Replication2HemorrhagicProjection"),
                exit: ExitDtSav("Replication2ManaBurst"));
            DtSavCond(id + 0x113u, 5.5f, "Stacks", () => encounter.m12s2Rep2HeavySlamCasts > 0,
                exit: ExitDtSav("Replication2HeavySlam"));
            DtSavCond(id + 0x114u, 1.8f, "Cones", () => encounter.m12s2Rep2HemorrhagicCasts > 0,
                exit: ExitDtSav("Replication2HemorrhagicProjection"));

            DtSavCond(id + 0x120u, 3.8f, "Half-room cleave", () => encounter.m12s2SnakingKickCasts > 0,
                enter: () => encounter.m12s2SnakingRisky = true,
                exit: ExitDtSav("SnakingKick"));

            DtSavCast(id + 0x200u, 46316u, 7.2f, 3f, "",
                enter: EnterDtSav("Replication2ReenactmentOrder", "Replication2ReenactmentAOEs",
                    "Replication2ReenactmentScaldingWaves", "Replication2ReenactmentTowers"));

            DtSavCastMulti(id + 0x210u, [46382u, 46383u], 3.2f, 5f, "",
                enter: EnterDtSav("Replication2TimelessSpite"));
            DtSavCond(id + 0x220u, 1.2f, "Close/far stack + reenactment start", () => encounter.m12s2TimelessSpiteCasts > 0,
                exit: ExitDtSav("Replication2ScaldingWaves", "Replication2TimelessSpite", "Replication2ReenactmentOrder"));
        }

        void DtSavM12S2BloodMana(uint id, float delay)
        {
            DtSavTimeout(id, delay, "",
                exit: ExitDtSav("Replication2ReenactmentTowers", "Replication2ReenactmentScaldingWaves", "Replication2ReenactmentAOEs", "Replication2Staging"));

            DtSavCast(id + 1u, 46341u, 5.1f, 3f, "", enter: EnterDtSav("ManaSphere"));
            DtSavCond(id + 3u, 1.8f, "Alpha/beta debuffs", () => encounter.m12s2HaveDebuff);

            DtSavCond(id + 0x10u, 8.2f, "Shapes appear", () => encounter.m12s2SpheresCount > 0);
            DtSavCond(id + 0x11u, 8.7f, "Debuffs swap", () => encounter.m12s2SwapDone);

            DtSavCast(id + 0x100u, 46336u, 11.7f, 3f, "", enter: EnterDtSav("BloodWakeningReplay"));
            DtSavCond(id + 0x110u, 1.7f, "AOEs 1", () => encounter.m12s2BloodWakeningCasts > 0);
            DtSavCond(id + 0x111u, 5.1f, "AOEs 2", () => encounter.m12s2BloodWakeningCasts >= 12,
                exit: ExitDtSav("BloodWakeningReplay"));

            DtSavCastMulti(id + 0x200u, [46379u, 46380u], 0f, 4.3f, "", enter: EnterDtSav("Netherworld"));
            DtSavCond(id + 0x210u, 1.3f, "Close/far stack", () => encounter.m12s2NetherworldCasts > 0,
                exit: ExitDtSav("ManaSphere", "Netherworld"));

            DtSavCast(id + 0x300u, 46376u, 1.8f, 5f, "Raidwide",
                enter: EnterDtSav("ArcadiaAflame"),
                exit: ExitDtSav("ArcadiaAflame"),
                hints: ScriptTimelineHint.Raidwide);

            DtSavM12S2DoubleSobat(id + 0x400u, 4.3f);
        }

        void DtSavM12S2IdyllicDream(uint id, float delay)
        {
            DtSavCast(id, 46345u, delay, 5f, "Raidwide",
                enter: EnterDtSav("IdyllicDreamRaidwide", "IdyllicDreamStaging", "IdyllicDreamArena"),
                exit: () =>
                {
                    ExitDtSav("IdyllicDreamRaidwide")();
                    encounter.m12s2DreamWatchSpawns = false;
                },
                hints: ScriptTimelineHint.Raidwide);

            DtSavCast(id + 0x10u, 46305u, 3.2f, 3f);
            DtSavCond(id + 0x20u, 5.4f, "Player clones appear", () => encounter.m12s2DreamPlayersAssigned);

            DtSavCast(id + 0x100u, 48098u, 5.8f, 4f);
            DtSavCast(id + 0x110u, 46296u, 3.1f, 3f, "", enter: EnterDtSav("IdyllicDreamPowerGusherSnakingKick"));
            DtSavCast(id + 0x120u, 48098u, 8.5f, 4f);
            DtSavCast(id + 0x130u, 46296u, 3.2f, 3f, "", enter: () => encounter.m12s2DreamWatchSpawns = true);

            DtSavCastStart(id + 0x140u, 48098u, 15.5f, "", exit: () => encounter.m12s2PowerGusherVisible = true);
            DtSavCond(id + 0x141u, 3.9f, "Clone tethers", () => encounter.m12s2DreamWurmsAssigned,
                exit: () => encounter.m12s2PowerGusherRisky = true);
            DtSavCastEnd(id + 0x142u, 0.1f);

            DtSavCastStart(id + 0x150u, 46322u, 3.5f, "", enter: EnterDtSav("LindwurmsMeteor"));
            DtSavCond(id + 0x151u, 0.9f, "Stored AOEs", () => encounter.m12s2PowerGusherCasts > 0,
                exit: () => encounter.M12S2ArenaPredict(7.8d));
            DtSavCastEnd(id + 0x152u, 4.1f, "Raidwide",
                exit: ExitDtSav("LindwurmsMeteor"),
                hints: ScriptTimelineHint.Raidwide);

            DtSavCastStart(id + 0x160u, 46323u, 3.1f, "", enter: EnterDtSav("IdyllicDreamElementalMeteor"));
            DtSavCond(id + 0x161u, 0.9f, "Platforms appear", () => encounter.m12s2DreamArenaState == 1);
            DtSavCastEnd(id + 0x162u, 2.2f);

            DtSavCast(id + 0x200u, 46377u, 3.1f, 3f, "", enter: EnterDtSav("ArcadianArcanum"));
            DtSavCond(id + 0x202u, 1.3f, "Random spreads", () => encounter.m12s2ArcanumCasts > 0,
                exit: ExitDtSav("ArcadianArcanum"));

            DtSavCastStart(id + 0x210u, 48098u, 2.8f, "", enter: EnterDtSav("IdyllicDreamWurmStackSpread"));
            DtSavCond(id + 0x211u, 5.2f, "Platforms disappear", () => encounter.m12s2DreamArenaState == 0);

            DtSavCond(id + 0x220u, 5.2f, "Clone mechanics start", () => encounter.m12s2DreamWurmCasts == 2);
            DtSavCond(id + 0x221u, 15f, "Clone mechanics end", () => encounter.m12s2DreamWurmCasts == 8,
                exit: () => encounter.m12s2DreamWurmsFinished = true);

            DtSavTimeout(id + 0x222u, 1.5f, "",
                exit: () =>
                {
                    ExitDtSav("IdyllicDreamWurmStackSpread")();
                    encounter.M12S2ArenaPredict(8.8d);
                    encounter.M12S2CreateMeteorTowers();
                });

            DtSavCast(id + 0x230u, 48098u, 3.6f, 4f, "",
                enter: EnterDtSav("IdyllicDreamSharedState", "IdyllicDreamLindwurmsDarkII",
                    "IdyllicDreamWindTower", "IdyllicDreamHotBlooded", "IdyllicDreamDoom", "LindwurmsStoneIII"));

            DtSavCond(id + 0x232u, 1.3f, "Platforms appear", () => encounter.m12s2DreamArenaState == 1);
            DtSavCond(id + 0x233u, 3.1f, "Towers", () => encounter.m12s2MeteorCasts > 0,
                exit: ExitDtSav("IdyllicDreamElementalMeteor"));

            DtSavCond(id + 0x234u, 5.7f, "Delayed puddles", () => encounter.m12s2StoneIIICasts > 0,
                enter: EnterDtSav("LindwurmsPortent"),
                exit: ExitDtSav("IdyllicDreamLindwurmsDarkII", "IdyllicDreamWindTower", "LindwurmsStoneIII"));

            DtSavCond(id + 0x240u, 5f, "Proximity baits", () => encounter.m12s2PortentCasts > 0,
                exit: () =>
                {
                    ExitDtSav("LindwurmsPortent", "IdyllicDreamHotBlooded", "IdyllicDreamDoom", "IdyllicDreamSharedState")();
                    encounter.m12s2PowerGusherWatchTeleport = true;
                });

            DtSavCast(id + 0x300u, 46364u, 5.4f, 3f);

            DtSavCastStart(id + 0x310u, 48098u, 8.7f);
            DtSavCond(id + 0x311u, 5.2f, "Platforms disappear", () => encounter.m12s2DreamArenaState == 0,
                enter: () =>
                {
                    EnterDtSav("IdyllicDreamManaBurstPlayer", "IdyllicDreamHeavySlamPlayer", "IdyllicDreamPlayerCastCounter")();
                    encounter.M12S2PredictPlayerReplay(0);
                });

            DtSavCast(id + 0x320u, 46316u, 1.9f, 3f, "", enter: () => encounter.m12s2ManaBurstPlayerRisky = true);
            DtSavCond(id + 0x322u, 3.6f, "Reenactment 1", () => encounter.m12s2PlayerReplayCasts == 4,
                exit: () => encounter.M12S2ArenaPredict(6.7d));

            DtSavCast(id + 0x330u, 48098u, 1.5f, 4f, "",
                enter: () =>
                {
                    encounter.m12s2PowerGusherVisible = true;
                    encounter.m12s2PowerGusherCasts = 0;
                });
            DtSavCond(id + 0x332u, 1.3f, "Platforms appear", () => encounter.m12s2DreamArenaState == 1);

            DtSavCastStart(id + 0x340u, 48098u, 2.3f);
            DtSavCond(id + 0x341u, 0.9f, "Safe platform", () => encounter.m12s2PowerGusherCasts > 0,
                exit: () => encounter.M12S2PredictPlayerReplay(1));

            DtSavCond(id + 0x350u, 4.3f, "Platforms disappear", () => encounter.m12s2DreamArenaState == 0,
                exit: () => encounter.m12s2ManaBurstPlayerRisky = true);
            DtSavCond(id + 0x351u, 6.6f, "Reenactment 2", () => encounter.m12s2PlayerReplayCasts == 8,
                exit: () =>
                {
                    ExitDtSav("IdyllicDreamPlayerCastCounter", "IdyllicDreamManaBurstPlayer",
                        "IdyllicDreamHeavySlamPlayer", "IdyllicDreamStaging")();
                    encounter.m12s2PowerGusherVisible = true;
                    encounter.m12s2PowerGusherCasts = 0;
                });

            DtSavCond(id + 0x352u, 4.8f, "Stored AOE", () => encounter.m12s2PowerGusherCasts > 0,
                exit: ExitDtSav("IdyllicDreamPowerGusherSnakingKick"));

            DtSavCast(id + 0x400u, 46345u, 1f, 5f, "Raidwide",
                enter: EnterDtSav("IdyllicDreamRaidwide"),
                exit: ExitDtSav("IdyllicDreamRaidwide", "IdyllicDreamArena"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void DtSavM12S2ArcadianHell(uint id, float delay)
        {
            DtSavCast(id, 46188u, delay, 5f, "", enter: EnterDtSav("ArcadianHell5x", "ArcadianHell9x"));
            DtSavCast(id + 0x10u, 46387u, 8.5f, 5f, "Raidwide x5", hints: ScriptTimelineHint.Raidwide);
            DtSavCast(id + 0x20u, 46387u, 11.3f, 5f, "Raidwide x9", hints: ScriptTimelineHint.Raidwide);
            DtSavCast(id + 0x100u, 46391u, 12.9f, 10f, "Enrage");
        }
    }
}
