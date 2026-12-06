using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void DtChCast(uint id, uint aid, float delay, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Start(id, delay, [aid]);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void DtChCastStart(uint id, uint aid, float delay, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, delay, name, () => encounter.Primary?.Actor.Cast != null, actions: [aid], enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastStart);
    }

    private void DtChCastStartMulti(uint id, uint[] aids, float delay, string name = "",
        Action? enter = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, delay, name, () => encounter.Primary?.Actor.Cast != null, actions: aids, enter: enter,
            hints: hints | ScriptTimelineHint.BossCastStart);
    }

    private void DtChCastEnd(uint id, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, duration, name, () => encounter.Primary?.Actor.Cast == null, overdue: false, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void DtChCond(uint id, float expected, string name, Func<bool> ready,
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
        => Add(id, expected, name, ready, overdue: true, enter: enter, exit: exit, hints: hints);

    private void DtChCastMulti(uint id, uint[] aids, float delay, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Start(id, delay, aids);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private Action EnterDtCh(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.ActivateDawntrailChaoticRule(name);
    };

    private Action ExitDtCh(params string[] names) => () =>
    {
        foreach (var name in names)
            encounter.DeactivateDawntrailChaoticRule(name);
    };

    private void BuildCh01CloudOfDarkness()
    {
        void BladeOfDarkness(uint id, float delay)
        {
            DtChCastMulti(id, [40443u, 40445u, 40447u], delay, 7f, enter: EnterDtCh("BladeOfDarkness"));
            DtChCond(id + 2, 0.7f, "In/out", () => encounter.Ch01BladeCasts > 0, exit: ExitDtCh("BladeOfDarkness"));
        }

        void DelugeOfDarkness1(uint id, float delay, bool first = false)
        {
            DtChCast(id, 40509u, delay, 8f, "Raidwide + arena transition",
                enter: first ? null : ExitDtCh("Phase2InnerCells"),
                hints: ScriptTimelineHint.Raidwide);
            DtChCastMulti(id + 0x100, [40505u, 40506u], 9.2f, 5f, "Debuffs 1",
                enter: EnterDtCh("GrimEmbraceBait", "GrimEmbraceAOE"));
            DtChCastMulti(id + 0x110, [40505u, 40506u], 3.1f, 5f, "Debuffs 2",
                enter: EnterDtCh("RazingVolleyParticleBeam", "EnaeroEndeath", "EndeathAOE", "EnaeroAOE"));
        }

        void RazingVolleyStart(uint id, float delay)
        {
            DtChCond(id, delay, "", () => encounter.Ch01RazingCastersCount > 0);
            DtChCond(id + 0x10, 8f, "Criss-cross start", () => encounter.Ch01RazingCasts > 0);
        }

        void DeathAero(uint id, float delay)
        {
            DtChCastMulti(id, [40515u, 40524u], delay, 5.6f);
            DtChCond(id + 0x10, 0.5f, "Knockback/attract", () => encounter.Ch01KnockbackCasts > 0);
        }

        void EndeathEnaero(uint id, float delay)
            => DtChCastMulti(id, [40531u, 40532u], delay, 5f, "Store knockback/attract");

        void BladeOfDarknessResolve(uint id, float delay)
        {
            BladeOfDarkness(id, delay);
            DtChCond(id + 0x100, 2.2f, "Knockback/attract", () => encounter.Ch01KnockbackCasts > 0);
        }

        void RazingVolleyBladeOfDarknessResolve(uint id, float delay)
        {
            RazingVolleyStart(id, delay);
            BladeOfDarknessResolve(id + 0x1000, 2.2f);
        }

        void Break(uint id, float delay)
        {
            DtChCast(id, 40527u, delay, 5f, enter: EnterDtCh("Break"));
            DtChCond(id + 0x10, 1.1f, "Gazes", () => encounter.Ch01BreakEyesCount == 0, exit: ExitDtCh("Break"));
        }

        void RapidSequence(uint id, float delay)
        {
            DtChCast(id, 40512u, delay, 7f, enter: EnterDtCh("RapidSequenceParticleBeam"));
            DtChCond(id + 0x10, 0.8f, "Wild charges 1", () => encounter.Ch01RapidSequenceCasts > 0);
            DtChCond(id + 0x11, 2f, "Wild charges 2", () => encounter.Ch01RapidSequenceCasts > 3);
            DtChCond(id + 0x13, 2f, "Wild charges 3", () => encounter.Ch01RapidSequenceCasts > 6);
            DtChCond(id + 0x14, 2f, "Wild charges 4", () => encounter.Ch01RapidSequenceCasts > 9, exit: ExitDtCh("RapidSequenceParticleBeam"));
        }

        void Flare(uint id, float delay)
        {
            DtChCast(id, 40536u, delay, 4f);
            DtChCond(id + 0x10, 1f, "", () => encounter.Ch01FlareSpreadsCount != 0, enter: EnterDtCh("Flare"));
            DtChCond(id + 0x20, 8.1f, "Flares", () => encounter.Ch01FlareFinishedSpreads > 0, exit: ExitDtCh("Flare"));
        }

        void FlareUnholyDarknessBlade(uint id, float delay)
        {
            DtChCastStart(id, 40536u, delay);
            DtChCond(id + 1, 1.9f, "Criss-cross start", () => encounter.Ch01RazingCasts > 0);
            DtChCond(id + 2, 2f, "", () => encounter.Ch01RazingCasts > 1);
            DtChCastEnd(id + 3, 0.1f);
            DtChCond(id + 0x10, 1f, "", () => encounter.Ch01FlareSpreadsCount != 0, enter: EnterDtCh("Flare"));
            DtChCond(id + 0x11, 0.9f, "", () => encounter.Ch01RazingCasts > 2);
            DtChCastStart(id + 0x20, 41261u, 1.2f);
            DtChCond(id + 0x21, 0.8f, "", () => encounter.Ch01RazingCasts > 3);
            DtChCastEnd(id + 0x22, 4.2f);
            DtChCond(id + 0x30, 0.7f, "", () => encounter.Ch01UnholyStacksCount > 0, enter: EnterDtCh("UnholyDarkness"));
            DtChCond(id + 0x40, 0.3f, "Flares", () => encounter.Ch01FlareFinishedSpreads != 0, exit: ExitDtCh("Flare"));
            DtChCastStartMulti(id + 0x50, [40443u, 40445u, 40447u], 7.1f);
            DtChCond(id + 0x51, 0.7f, "Stacks", () => encounter.Ch01UnholyFinishedStacks > 0,
                enter: EnterDtCh("BladeOfDarkness"), exit: ExitDtCh("UnholyDarkness"));
            DtChCastEnd(id + 0x52, 6.3f);
            DtChCond(id + 0x53, 0.7f, "In/out", () => encounter.Ch01BladeCasts > 0, exit: ExitDtCh("BladeOfDarkness"));
        }

        void FloodOfDarkness1(uint id, float delay)
            => DtChCast(id, 40510u, delay, 7f, "Raidwide + arena transition",
                exit: ExitDtCh("GrimEmbraceBait", "GrimEmbraceAOE", "RazingVolleyParticleBeam", "EnaeroEndeath", "EndeathAOE", "EnaeroAOE"),
                hints: ScriptTimelineHint.Raidwide);

        void Subphase1Variant1End(uint id, float delay)
        {
            FlareUnholyDarknessBlade(id + 0x100, delay);
            EndeathEnaero(id + 0x10000, 1.4f);
            Break(id + 0x20000, 13.2f);
            BladeOfDarknessResolve(id + 0x30000, 4f);
            RazingVolleyStart(id + 0x40000, 4.2f);
            DeathAero(id + 0x50000, 12.3f);
        }

        void Subphase1Variant2End(uint id, float delay)
        {
            DtChCond(id + 0x100, delay, "Criss-cross start", () => encounter.Ch01RazingCasts > 0);
            DeathAero(id + 0x10000, 3.2f);
            EndeathEnaero(id + 0x20000, 6f);
            RapidSequence(id + 0x30000, 4.1f);
            RazingVolleyBladeOfDarknessResolve(id + 0x40000, 12.3f);
            Flare(id + 0x50000, 9.3f);
        }

        void DelugeOfDarkness2(uint id, float delay)
        {
            DtChCast(id, 40449u, delay, 8f, "Raidwide + arena transition", hints: ScriptTimelineHint.Raidwide);
            DtChCond(id + 0x10, 4.2f, "Platform adds", () => encounter.Ch01StygianCount != 0,
                enter: EnterDtCh("StygianShadow", "Phase2AIHints", "Atomos", "Phase2InnerCells", "DarkEnergyParticleBeam"));
        }

        void DarkDominion(uint id, float delay)
            => DtChCast(id, 40456u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void ThirdArtParticleConcentration(uint id, float delay)
        {
            DtChCond(id, delay, "", () => encounter.Ch01ThirdArtCount > 0,
                enter: EnterDtCh("ThirdArtOfDarknessCleave", "ThirdArtOfDarknessHyperFocusedParticleBeam", "ThirdArtOfDarknessMultiProngedParticleBeam"));
            DtChCast(id + 0x10, 40472u, 2.1f, 6f, enter: EnterDtCh("ParticleConcentration"));
            DtChCond(id + 0x20, 1.5f, "Add cleave 1", () => encounter.Ch01ThirdArtCasts > 0);
            DtChCond(id + 0x30, 3f, "Add cleave 2", () => encounter.Ch01ThirdArtCasts > 2);
            DtChCond(id + 0x40, 3f, "Add cleave 3", () => encounter.Ch01ThirdArtCasts > 4,
                exit: ExitDtCh("ThirdArtOfDarknessHyperFocusedParticleBeam", "ThirdArtOfDarknessMultiProngedParticleBeam", "ThirdArtOfDarknessCleave"));
            DtChCond(id + 0x50, 3.6f, "Towers", () => encounter.Ch01TowersCount == 0,
                enter: () => encounter.Ch01ShowOuterTowers(),
                exit: ExitDtCh("ParticleConcentration"));
        }

        void GhastlyGloom(uint id, float delay, Action? extraExit = null)
        {
            DtChCastMulti(id, [40457u, 40459u], delay, 7.8f, enter: EnterDtCh("GhastlyGloomCross", "GhastlyGloomDonut"));
            DtChCond(id + 2, 0.7f, "Cross/donut", () => encounter.Ch01GhastlyCrossCasts > 0 || encounter.Ch01GhastlyDonutCasts > 0,
                exit: CombineActions(ExitDtCh("GhastlyGloomCross", "GhastlyGloomDonut"), extraExit));
        }

        void CurseOfDarkness(uint id, float delay)
            => DtChCond(id, delay, "Raidwide + bait debuffs", () => encounter.Ch01CurseCasts > 0,
                enter: EnterDtCh("CurseOfDarkness"), exit: ExitDtCh("CurseOfDarkness"), hints: ScriptTimelineHint.Raidwide);

        void FloodOfDarknessAdds(uint id, float delay)
        {
            DtChCond(id, delay, "", () => encounter.Ch01FloodAddCastersCount > 0, enter: EnterDtCh("FloodOfDarknessAdd"));
            Add(id + 1, 6f, "Interrupt adds", () => Elapsed >= 6f, exit: ExitDtCh("FloodOfDarknessAdd"));
        }

        void EvilSeedChaosCondensed(uint id, float delay)
        {
            DtChCond(id, delay, "", () => encounter.Ch01EvilSeedBaitersAny, enter: EnterDtCh("EvilSeedBait"));
            DtChCond(id + 0x10, 8.1f, "Seed plant", () => encounter.Ch01EvilSeedCastersCount > 0,
                enter: EnterDtCh("EvilSeedAOE", "EvilSeedVoidzone"), exit: ExitDtCh("EvilSeedBait"));
            GhastlyGloom(id + 0x1000, 2.8f, extraExit: ExitDtCh("EvilSeedAOE"));
            DtChCond(id + 0x2000, 14f, "", () => encounter.Ch01ThornyTargetsAny, enter: EnterDtCh("ThornyVine"));
            DtChCond(id + 0x2010, 3f, "Tethers", () => encounter.Ch01ThornyTethersAssigned);
            FloodOfDarknessAdds(id + 0x2020, 2.2f);
            DtChCastMulti(id + 0x3000, [40461u, 40464u], 8.1f, 8f,
                enter: EnterDtCh("ChaosCondensedParticleBeam", "DiffusiveForceParticleBeam"),
                exit: ExitDtCh("EvilSeedVoidzone", "ThornyVine"));
            DtChCond(id + 0x3010, 0.8f, "Spread/line stacks", () => encounter.Ch01ChaosCondensedCasts > 0 || encounter.Ch01DiffusiveForceCasts > 0,
                exit: ExitDtCh("ChaosCondensedParticleBeam", "DiffusiveForceParticleBeam"));
        }

        void ActivePivot(uint id, float delay)
        {
            DtChCastStartMulti(id, [40467u, 40469u], delay);
            DtChCond(id + 1, 0.8f, "", () => encounter.Ch01PhaserCastersCount > 0, enter: EnterDtCh("ActivePivotParticleBeam", "Phaser"));
            DtChCond(id + 2, 8f, "Adds front/sides", () => encounter.Ch01PhaserCasts > 0);
            DtChCond(id + 3, 1.5f, "Adds sides/front", () => encounter.Ch01PhaserCasts >= 6, exit: ExitDtCh("Phaser"));
            DtChCastEnd(id + 4, 3.7f);
            DtChCond(id + 0x10, 0.6f, "Rotation start", () => encounter.Ch01ActivePivotCasts > 0);
            DtChCond(id + 0x20, 6.6f, "Rotation end", () => encounter.Ch01ActivePivotCasts > 4, exit: ExitDtCh("ActivePivotParticleBeam"));
            DtChCond(id + 0x30, 0.7f, "", () => encounter.Ch01ExcruciateBaitsCount > 0, enter: EnterDtCh("Excruciate"));
            DtChCond(id + 0x31, 5f, "Adds tankbusters", () => encounter.Ch01ExcruciateCasts > 0, exit: ExitDtCh("Excruciate"));
        }

        void LoomingChaos(uint id, float delay)
        {
            DtChCast(id, 41674u, delay, 7f);
            DtChCond(id + 2, 0.7f, "Raidwide + swap positions", () => encounter.Ch01LoomingChaosCasts > 0,
                enter: EnterDtCh("LoomingChaos"), exit: ExitDtCh("LoomingChaos"), hints: ScriptTimelineHint.Raidwide);
        }

        void ParticleConcentrationPhaser(uint id, float delay)
        {
            DtChCastStart(id, 40472u, delay);
            DtChCond(id + 1, 1f, "", () => encounter.Ch01PhaserCastersCount > 0, enter: EnterDtCh("Phaser"));
            DtChCastEnd(id + 2, 5f);
            DtChCond(id + 0x10, 3f, "Adds front/sides", () => encounter.Ch01PhaserCasts > 0, enter: EnterDtCh("ParticleConcentration"));
            DtChCond(id + 0x11, 1.5f, "Adds sides/front", () => encounter.Ch01PhaserCasts >= 6, exit: ExitDtCh("Phaser"));
            DtChCond(id + 0x20, 6.6f, "Towers", () => encounter.Ch01TowersCount == 0,
                enter: () => encounter.Ch01ShowOuterTowers(),
                exit: ExitDtCh("ParticleConcentration"));
        }

        void FeintThirdArt(uint id, float delay)
        {
            DtChCastStart(id, 40477u, delay);
            DtChCond(id + 1, 4.9f, "", () => encounter.Ch01ThirdArtCount > 0,
                enter: EnterDtCh("ThirdArtOfDarknessCleave", "ThirdArtOfDarknessHyperFocusedParticleBeam", "ThirdArtOfDarknessMultiProngedParticleBeam"));
            DtChCastEnd(id + 2, 1.1f);
            DtChCond(id + 0x10, 1.1f, "", () => encounter.Ch01FeintChasersCount > 0, enter: EnterDtCh("FeintParticleBeam"));
            DtChCond(id + 0x11, 4f, "Chasers start", () => encounter.Ch01FeintCasts > 0);
            DtChCond(id + 0x20, 3.5f, "Add cleave 1", () => encounter.Ch01ThirdArtCasts > 0);
            DtChCond(id + 0x30, 3f, "Add cleave 2", () => encounter.Ch01ThirdArtCasts > 2, exit: ExitDtCh("FeintParticleBeam"));
            DtChCond(id + 0x40, 3f, "Add cleave 3", () => encounter.Ch01ThirdArtCasts > 4,
                exit: ExitDtCh("ThirdArtOfDarknessHyperFocusedParticleBeam", "ThirdArtOfDarknessMultiProngedParticleBeam", "ThirdArtOfDarknessCleave"));
        }

        void PhaserChaosCondensed(uint id, float delay)
        {
            DtChCond(id, delay, "", () => encounter.Ch01PhaserCastersCount > 0, enter: EnterDtCh("Phaser"));
            DtChCastStartMulti(id + 0x10, [40461u, 40464u], 7.5f);
            DtChCond(id + 0x11, 0.5f, "Adds front/sides", () => encounter.Ch01PhaserCasts > 0,
                enter: EnterDtCh("ChaosCondensedParticleBeam", "DiffusiveForceParticleBeam"));
            DtChCond(id + 0x12, 1.5f, "Adds sides/front", () => encounter.Ch01PhaserCasts >= 6, exit: ExitDtCh("Phaser"));
            DtChCastEnd(id + 0x13, 6f);
            DtChCond(id + 0x20, 0.8f, "Spread/line stacks", () => encounter.Ch01ChaosCondensedCasts > 0 || encounter.Ch01DiffusiveForceCasts > 0,
                exit: ExitDtCh("ChaosCondensedParticleBeam", "DiffusiveForceParticleBeam"));
        }

        void FloodOfDarkness2(uint id, float delay)
        {
            DtChCastStart(id, 40455u, delay, "Adds disappear",
                exit: ExitDtCh("StygianShadow", "Atomos", "Phase2AIHints", "DarkEnergyParticleBeam"));
            DtChCastEnd(id + 1, 7f, "Raidwide + arena transition", hints: ScriptTimelineHint.Raidwide);
        }

        void Subphase2(uint id, float delay)
        {
            DelugeOfDarkness2(id, delay);
            DarkDominion(id + 0x10000, 9.3f);
            ThirdArtParticleConcentration(id + 0x20000, 4f);
            GhastlyGloom(id + 0x30000, 12.3f);
            CurseOfDarkness(id + 0x40000, 8.3f);
            EvilSeedChaosCondensed(id + 0x50000, 10f);
            ActivePivot(id + 0x70000, 4.5f);
            LoomingChaos(id + 0x80000, 6.2f);
            CurseOfDarkness(id + 0x100000, 11.9f);
            ParticleConcentrationPhaser(id + 0x110000, 4.2f);
            DarkDominion(id + 0x120000, 1f);
            FeintThirdArt(id + 0x130000, 3.1f);
            GhastlyGloom(id + 0x140000, 11.4f);
            PhaserChaosCondensed(id + 0x150000, 3.3f);
            FloodOfDarknessAdds(id + 0x160000, 2.9f);
            FloodOfDarkness2(id + 0x170000, 8.6f);
        }

        void BuildFork1()
        {
            steps.RemoveRange(index + 1, steps.Count - (index + 1));
            Subphase1Variant1End(0x100000u, 0f);
            FloodOfDarkness1(0x200000u, 8f);
            Subphase2(0x300000u, 6.1f);
            DelugeOfDarkness1(0x500000u, 8.2f);
            DtChCond(0x510000u, 4f, "", () => encounter.Ch01RazingCastersCount > 0);
            Subphase1Variant2End(0x520000u, 8f);
            DtChCast(0x600000u, 40533u, 11.2f, 12f, "Enrage");
            Add(0x700000u, 100f, "???", () => false);
        }

        void BuildFork2()
        {
            steps.RemoveRange(index + 1, steps.Count - (index + 1));
            Subphase1Variant2End(0x100000u, 0f);
            FloodOfDarkness1(0x200000u, 11.2f);
            Subphase2(0x300000u, 6.1f);
            DelugeOfDarkness1(0x500000u, 8.2f);
            DtChCond(0x510000u, 4f, "", () => encounter.Ch01RazingCastersCount > 0);
            Subphase1Variant1End(0x520000u, 6.1f);
            DtChCast(0x600000u, 40533u, 8f, 12f, "Enrage");
            Add(0x700000u, 100f, "???", () => false);
        }

        BladeOfDarkness(0x00000u, 6.2f);
        BladeOfDarkness(0x10000u, 4.4f);
        DelugeOfDarkness1(0x20000u, 4.5f, true);
        DtChCond(0x30000u, 4f, "", () => encounter.Ch01RazingCastersCount > 0);
        Add(0x31000u, 8f, "Criss-cross start ...", () => encounter.Primary?.Actor.Cast != null, exit: () =>
        {
            if (encounter.Primary?.Actor.Cast?.ActionId == 40536u) BuildFork1();
            else BuildFork2();
        });
        Add(0x31001u, 100f, "???", () => false);
    }
}
