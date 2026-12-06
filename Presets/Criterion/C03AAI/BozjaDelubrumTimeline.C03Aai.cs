using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterC03Aai(params string[] names) => () =>
    {
        foreach (var name in names) encounter.ActivateC03AaiRule(name);
    };

    private Action ExitC03Aai(params string[] names) => () =>
    {
        foreach (var name in names) encounter.DeactivateC03AaiRule(name);
    };

    private void C03AaiCondition(uint id, float expected, string component, Func<bool> ready, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, float maxOverdue = 1f)
        => Add(id, expected, name, () => !encounter.C03AaiHas(component) || ready(), true,
            enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);

    private void C03AaiCast(uint id, float delay, float duration, uint[] actions,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        Add(id, delay, "", () => encounter.Primary?.Actor.Cast != null, actions: actions,
            hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void C03AaiTargetable(uint id, bool targetable, float delay, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, delay, name, () => encounter.Primary?.Actor.Targetable == targetable, true,
            enter: enter, exit: exit,
            hints: hints | (targetable ? ScriptTimelineHint.DowntimeEnd : ScriptTimelineHint.DowntimeStart));

    // ─── C031 Ketuduke ────────────────────────────────────────────────────────

    private void BuildC031Ketuduke()
    {
        var s = encounter.IsC03AaiSavage;
        KetudukeTidalRoar(0u, 9.2f, s);
        KetudukeFlukeGale(0x10000u, 8.5f, s);
        KetudukeBlowingBubbles(0x20000u, 5.0f, s);
        KetudukeStrewnBubbles(0x30000u, 1.9f, s);
        KetudukeRoar(0x40000u, 5.6f, s);
        KetudukeAngrySeas(0x50000u, 10.2f, s);
        KetudukeFlukeGale(0x60000u, 5.7f, s);
        KetudukeStrewnBubbles(0x70000u, 4.9f, s);
        KetudukeTidalRoar(0x80000u, 5.5f, s);
        C03AaiCast(0x90000u, 7f, 10f, [35542u], "Enrage");
    }

    private void KetudukeTidalRoar(uint id, float delay, bool s)
    {
        var comp = s ? "STidalRoar" : "NTidalRoar";
        C03AaiCast(id, delay, 5f, [35540u]);
        C03AaiCondition(id + 0x10u, 1f, comp, () => encounter.C03AaiCount(comp) > 0, "Raidwide",
            enter: EnterC03Aai(comp), exit: ExitC03Aai(comp), hints: ScriptTimelineHint.Raidwide);
    }

    private void KetudukeBubbleNet(uint id, float delay, bool variant2, bool s,
        Action? extraEnter = null, ScriptTimelineHint extraExitHints = default)
    {
        var comp = variant2 ? (s ? "SBubbleNet2" : "NBubbleNet2") : (s ? "SBubbleNet1" : "NBubbleNet1");
        C03AaiCast(id, delay, 4.1f, [variant2 ? 35525u : 35501u]);
        C03AaiCondition(id + 2u, 0.9f, comp, () => encounter.C03AaiCount(comp) > 0, "Raidwide",
            enter: () =>
            {
                encounter.ActivateC03AaiRule(comp);
                extraEnter?.Invoke();
            },
            exit: ExitC03Aai(comp),
            hints: ScriptTimelineHint.Raidwide | extraExitHints);
    }

    private void KetudukeFlukeGale(uint id, float delay, bool s)
    {
        C03AaiCast(id, delay, 2.2f, [35496u], enter: EnterC03Aai("SpringCrystalsRectMove"));
        KetudukeBubbleNet(id + 0x10u, 3f, false, s, extraEnter: EnterC03Aai("FlukeGale"));
        C03AaiCast(id + 0x20u, 2.2f, 4f, [35508u, 35512u], enter: EnterC03Aai("HydrofallHydrobullet"));
        C03AaiCast(id + 0x30u, 6.2f, 3f, [35505u]);
        C03AaiCondition(id + 0x40u, 2.1f, "FlukeGale", () => encounter.KetudukeGalesCount > 0,
            hints: ScriptTimelineHint.PositioningStart);
        C03AaiCondition(id + 0x50u, 8f, "FlukeGale", () => encounter.C03AaiCount("FlukeGale") >= 2, "Knockbacks 1");
        C03AaiCondition(id + 0x51u, 2f, "FlukeGale", () => encounter.C03AaiCount("FlukeGale") >= 4, "Knockbacks 2",
            enter: () => encounter.ActivateC031KetudukeHydro(0),
            exit: ExitC03Aai("FlukeGale"), hints: ScriptTimelineHint.PositioningEnd);
        C03AaiCondition(id + 0x60u, 3.1f, "SpringCrystalsRectMove", () => encounter.C03AaiCount("SpringCrystalsRectMove") > 0,
            exit: ExitC03Aai("SpringCrystalsRectMove"));
        C03AaiCondition(id + 0x61u, 0.2f, "HydrofallHydrobullet", () => encounter.KetudukeActiveHydro > 0, "Stack/spread",
            exit: ExitC03Aai("HydrofallHydrobullet"));
    }

    private void KetudukeBlowingBubbles(uint id, float delay, bool s)
    {
        var bomb = s ? "SHydrobomb" : "NHydrobomb";
        C03AaiCast(id, delay, 4f, [35508u, 35512u], enter: () =>
        {
            encounter.ActivateC03AaiRule("HydrofallHydrobullet");
            encounter.ActivateC031KetudukeHydro(0);
        });
        C03AaiCondition(id + 0x10u, 3.1f, "HydrofallHydrobullet", () => encounter.KetudukeHydroMechCount > 1);
        C03AaiCast(id + 0x20u, 3.1f, 4.2f, [35517u], enter: EnterC03Aai("BlowingBubbles"));
        C03AaiCast(id + 0x30u, 5.0f, 2.2f, [35536u]);
        C03AaiCondition(id + 0x40u, 1.1f, bomb, () => encounter.C03AaiCasters(bomb) > 0, "Puddles bait",
            enter: EnterC03Aai(bomb), hints: ScriptTimelineHint.PositioningStart);
        C03AaiCondition(id + 0x50u, 3.8f, "HydrofallHydrobullet", () => encounter.KetudukeActiveHydro > 0, "Spread/stack");
        C03AaiCondition(id + 0x60u, 6.1f, "HydrofallHydrobullet", () => encounter.KetudukeActiveHydro > 1, "Stack/spread",
            exit: ExitC03Aai("HydrofallHydrobullet"));
        C03AaiCondition(id + 0x70u, 5.2f, bomb, () => encounter.C03AaiCasters(bomb) == 0, "Puddles/exaflares resolve",
            exit: ExitC03Aai(bomb, "BlowingBubbles"), hints: ScriptTimelineHint.PositioningEnd);
    }

    private void KetudukeStrewnBubbles(uint id, float delay, bool s)
    {
        C03AaiCast(id, delay, 4f, [35508u], enter: () =>
        {
            encounter.ActivateC03AaiRule("HydrofallHydrobullet");
            encounter.ActivateC031KetudukeHydro(0);
        });
        C03AaiCast(id + 0x10u, 3.2f, 2.2f, [35515u], enter: EnterC03Aai("StrewnBubbles"));
        Add(id + 0x20u, 6.5f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 35559u : 35532u, s ? 35561u : 35534u],
            hints: ScriptTimelineHint.BossCastStart | ScriptTimelineHint.PositioningStart);
        Add(id + 0x21u, 5f, "In/out", () => encounter.Primary?.Actor.Cast == null,
            enter: EnterC03Aai("RecedingEncroachingTwintides"), hints: ScriptTimelineHint.BossCastEnd);
        C03AaiCondition(id + 0x22u, 0.6f, "StrewnBubbles", () => encounter.C03AaiCount("StrewnBubbles") > 0);
        C03AaiCondition(id + 0x30u, 2.5f, "RecedingEncroachingTwintides", () => encounter.C03AaiCount("RecedingEncroachingTwintides") > 1, "Out/in",
            exit: ExitC03Aai("RecedingEncroachingTwintides"));
        C03AaiCondition(id + 0x31u, 0.5f, "StrewnBubbles", () => encounter.C03AaiCount("StrewnBubbles") > 4,
            exit: ExitC03Aai("StrewnBubbles"));
        C03AaiCondition(id + 0x32u, 0.1f, "HydrofallHydrobullet", () => encounter.KetudukeActiveHydro > 0, "Stack",
            exit: ExitC03Aai("HydrofallHydrobullet"), hints: ScriptTimelineHint.PositioningEnd);
    }

    private void KetudukeRoar(uint id, float delay, bool s)
    {
        C03AaiCast(id, delay, 4f, [35512u], enter: () =>
        {
            encounter.ActivateC03AaiRule("HydrofallHydrobullet");
            encounter.ActivateC031KetudukeHydro(0);
        });
        C03AaiCast(id + 0x10u, 3.2f, 3f, [35524u], enter: EnterC03Aai("Roar"));
        C03AaiCast(id + 0x20u, 2.6f, 2.2f, [35496u], enter: EnterC03Aai("SpringCrystalsRectStay"));
        KetudukeBubbleNet(id + 0x30u, 6.0f, true, s, extraExitHints: ScriptTimelineHint.PositioningStart);
        C03AaiCondition(id + 0x40u, 11.5f, "HydrofallHydrobullet", () => encounter.KetudukeActiveHydro > 0, "Spread",
            exit: ExitC03Aai("HydrofallHydrobullet"));
        C03AaiCondition(id + 0x41u, 0.6f, "SpringCrystalsRectStay", () => encounter.C03AaiCount("SpringCrystalsRectStay") > 0,
            exit: ExitC03Aai("SpringCrystalsRectStay"));
        C03AaiCast(id + 0x50u, 1.0f, 4.2f, [35527u], enter: () => encounter.ActivateC031KetudukeRoarBaits());
        C03AaiCondition(id + 0x60u, 2.6f, "Roar", () => encounter.C03AaiCount("Roar") > 0, "Bait resolve",
            exit: ExitC03Aai("Roar"), hints: ScriptTimelineHint.PositioningEnd);
    }

    private void KetudukeAngrySeas(uint id, float delay, bool s)
    {
        C03AaiCast(id, delay, 4f, [35508u, 35512u], enter: () =>
        {
            encounter.ActivateC03AaiRule("HydrofallHydrobullet");
            encounter.ActivateC031KetudukeHydro(0);
        });
        C03AaiCondition(id + 0x10u, 3.1f, "HydrofallHydrobullet", () => encounter.KetudukeHydroMechCount > 1);
        C03AaiCast(id + 0x20u, 3.1f, 4.2f, [35520u],
            enter: EnterC03Aai("AngrySeasAOE", "AngrySeasKnockback"),
            hints: ScriptTimelineHint.PositioningStart);
        C03AaiCondition(id + 0x22u, 0.8f, "AngrySeasKnockback", () => encounter.C03AaiCount("AngrySeasKnockback") > 0, "Knockback",
            exit: ExitC03Aai("AngrySeasKnockback"));
        C03AaiCondition(id + 0x30u, 1.2f, "HydrofallHydrobullet", () => encounter.KetudukeActiveHydro > 0, "Stack/spread");

        C03AaiCast(id + 0x40u, 0.9f, 2.2f, [35496u], enter: EnterC03Aai("SpringCrystalsSphere"));
        C03AaiCondition(id + 0x50u, 2.0f, "HydrofallHydrobullet", () => encounter.KetudukeActiveHydro > 1, "Spread/stack",
            exit: ExitC03Aai("HydrofallHydrobullet"), hints: ScriptTimelineHint.PositioningEnd);
        KetudukeBubbleNet(id + 0x60u, 0.9f, false, s, extraEnter: EnterC03Aai("FlukeTyphoonBurst"));

        C03AaiCast(id + 0x100u, 2.2f, 3f, [35503u], "Bubbles");
        C03AaiCondition(id + 0x110u, 6.1f, "FlukeTyphoon", () => encounter.C03AaiCount("FlukeTyphoon") > 0,
            enter: EnterC03Aai("FlukeTyphoon"), exit: ExitC03Aai("FlukeTyphoon"));
        C03AaiCondition(id + 0x120u, 2.6f, "SpringCrystalsSphere", () => encounter.C03AaiCount("SpringCrystalsSphere") > 0, "Circles",
            exit: ExitC03Aai("SpringCrystalsSphere"));
        C03AaiCondition(id + 0x130u, 2.4f, "FlukeTyphoonBurst", () => encounter.C03AaiCount("FlukeTyphoonBurst") > 0, "Towers",
            exit: ExitC03Aai("FlukeTyphoonBurst", "AngrySeasAOE"));
    }

    // ─── C032 Lala ────────────────────────────────────────────────────────────

    private void BuildC032Lala()
    {
        var s = encounter.IsC03AaiSavage;
        LalaInfernoTheorem(0u, 5.2f, s);
        LalaAngularAdditionArcaneBlight(0x10000u, 4.4f, s);
        LalaAnalysis(0x20000u, 5.4f, s);
        LalaStrategicStrike(0x30000u, 5.6f, s);
        LalaPlanarTactics(0x40000u, 8.2f, s);
        LalaStrategicStrike(0x50000u, 5.2f, s);
        LalaSpatialTactics(0x60000u, 10.5f, s);
        LalaInfernoTheorem(0x70000u, 6.2f, s);
        LalaSymmetricSurge(0x80000u, 7.2f, s);
        LalaStrategicStrike(0x90000u, 8.0f, s);
        LalaInfernoTheorem(0xA0000u, 3.2f, s);
        LalaAnalysis(0xB0000u, 9.5f, s);
        LalaStrategicStrike(0xC0000u, 5.7f, s);
        Add(0xFF0000u, 100f, "???", () => false);
    }

    private void LalaInfernoTheorem(uint id, float delay, bool s,
        Action? exit = null)
        => C03AaiCast(id, delay, 5f, [s ? 35845u : 34990u], "Raidwide",
            exit: exit, hints: ScriptTimelineHint.Raidwide);

    private void LalaStrategicStrike(uint id, float delay, bool s)
        => C03AaiCast(id, delay, 5f, [s ? 35844u : 34989u], "Tankbuster",
            hints: ScriptTimelineHint.Tankbuster);

    private void LalaAngularAddition(uint id, float delay, bool s)
        => C03AaiCast(id, delay, 3f, [s ? 35808u : 34953u, s ? 36143u : 36142u]);

    private void LalaArcaneBlight(uint id, float delay, bool s, Action? extraEnter = null, Action? extraExit = null)
    {
        var comp = s ? "SArcaneBlight" : "NArcaneBlight";
        uint[] aids = s ? [35810u, 35811u, 35812u, 35813u] : [34955u, 34956u, 34957u, 34958u];
        C03AaiCast(id, delay, 6f, aids, "Cleave",
            enter: () =>
            {
                encounter.ActivateC03AaiRule(comp);
                extraEnter?.Invoke();
            },
            exit: () =>
            {
                encounter.DeactivateC03AaiRule(comp);
                extraExit?.Invoke();
            });
    }

    private void LalaAngularAdditionArcaneBlight(uint id, float delay, bool s)
    {
        LalaAngularAddition(id, delay, s);
        LalaArcaneBlight(id + 0x10u, 2.1f, s);
    }

    private void LalaAnalysis(uint id, float delay, bool s)
    {
        C03AaiCast(id, delay, 3f, [s ? 35820u : 34965u], enter: EnterC03Aai("Analysis"));
        C03AaiCast(id + 0x10u, 2.1f, 3f, [s ? 35815u : 34960u], enter: EnterC03Aai("ArcaneArray", "AnalysisRadiance"));
        LalaAngularAddition(id + 0x20u, 2.1f, s);
        C03AaiCondition(id + 0x30u, 0.6f, "ArcaneArray", () => encounter.C03AaiCount("ArcaneArray") >= 2);
        C03AaiCondition(id + 0x31u, 1.2f, "ArcaneArray", () => encounter.C03AaiCount("ArcaneArray") >= 4);
        C03AaiCondition(id + 0x32u, 0.2f, "AnalysisRadiance", () => encounter.C03AaiCount("AnalysisRadiance") > 0, "Orb 1 gaze");
        LalaArcaneBlight(id + 0x40u, 0.1f, s, extraEnter: EnterC03Aai("TargetedLight"));
        Add(id + 0x50u, 3.2f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 36064u : 36062u], hints: ScriptTimelineHint.BossCastStart);
        C03AaiCondition(id + 0x51u, 0.1f, "ArcaneArray", () => encounter.C03AaiCount("ArcaneArray") >= 20);
        C03AaiCondition(id + 0x52u, 0.2f, "AnalysisRadiance", () => encounter.C03AaiCount("AnalysisRadiance") > 1, "Orb 2 gaze",
            exit: ExitC03Aai("AnalysisRadiance"));
        Add(id + 0x53u, 4.7f, "", () => encounter.Primary?.Actor.Cast == null,
            enter: () => encounter.ActivateC032LalaTargetedLight(), hints: ScriptTimelineHint.BossCastEnd);
        C03AaiCondition(id + 0x54u, 0.5f, "TargetedLight", () => encounter.C03AaiCount("TargetedLight") > 0, "Tether gaze",
            exit: ExitC03Aai("TargetedLight", "Analysis", "ArcaneArray"));
    }

    private void LalaPlanarTactics(uint id, float delay, bool s)
    {
        C03AaiCast(id, delay, 5f, [s ? 35823u : 34968u], enter: EnterC03Aai("PlanarTactics"));
        C03AaiCast(id + 0x10u, 2.1f, 13.1f, [s ? 35824u : 34969u], enter: EnterC03Aai("PlanarTacticsForcedMarch"));
        C03AaiCondition(id + 0x20u, 1.7f, "PlanarTacticsForcedMarch", () => encounter.LalaPlanarActiveForcedMarches > 0, "Forced march",
            exit: ExitC03Aai("PlanarTactics"));
        Add(id + 0x30u, 5.4f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 35845u : 34990u], enter: EnterC03Aai("SymmetricSurge"), hints: ScriptTimelineHint.BossCastStart);
        C03AaiCondition(id + 0x31u, 0.7f, "SymmetricSurge", () => !encounter.LalaSymmetricSurgeActive, "Stack",
            exit: ExitC03Aai("PlanarTacticsForcedMarch", "SymmetricSurge"));
        Add(id + 0x32u, 4.3f, "Raidwide", () => encounter.Primary?.Actor.Cast == null,
            hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.BossCastEnd);
    }

    private void LalaSpatialTactics(uint id, float delay, bool s)
    {
        C03AaiCast(id, delay, 5f, [s ? 35831u : 34976u]);
        C03AaiCast(id + 0x10u, 2.1f, 3f, [s ? 35830u : 34975u], enter: EnterC03Aai("ArcaneArray", "SpatialTactics"));
        C03AaiCondition(id + 0x20u, 5.8f, "ArcaneArray", () => encounter.C03AaiCount("ArcaneArray") >= 2);
        C03AaiCondition(id + 0x21u, 1.2f, "ArcaneArray", () => encounter.C03AaiCount("ArcaneArray") >= 4);
        C03AaiCondition(id + 0x22u, 0.2f, "SpatialTactics", () => encounter.C03AaiCount("SpatialTactics") > 0, "First explosion");
        C03AaiCondition(id + 0x23u, 1.0f, "ArcaneArray", () => encounter.C03AaiCount("ArcaneArray") >= 6);
        C03AaiCondition(id + 0x24u, 1.2f, "ArcaneArray", () => encounter.C03AaiCount("ArcaneArray") >= 8);
        C03AaiCondition(id + 0x25u, 1.2f, "ArcaneArray", () => encounter.C03AaiCount("ArcaneArray") >= 10);
        LalaAngularAddition(id + 0x30u, 0.5f, s);
        C03AaiCondition(id + 0x40u, 1.2f, "ArcaneArray", () => encounter.C03AaiCount("ArcaneArray") >= 18);
        LalaArcaneBlight(id + 0x50u, 0.9f, s, extraExit: ExitC03Aai("SpatialTactics"));
        LalaInfernoTheorem(id + 0x60u, 3.2f, s, exit: ExitC03Aai("ArcaneArray"));
    }

    private void LalaSymmetricSurge(uint id, float delay, bool s)
    {
        var fig = s ? "SConstructiveFigure" : "NConstructiveFigure";
        var exp = s ? "SExplosiveTheorem" : "NExplosiveTheorem";
        var tel = s ? "STelluricTheorem" : "NTelluricTheorem";
        C03AaiCast(id, delay, 5f, [s ? 35832u : 34977u]);
        C03AaiCast(id + 0x10u, 2.1f, 3f, [s ? 35834u : 34979u], enter: EnterC03Aai(fig));
        C03AaiCast(id + 0x20u, 2.1f, 3f, [s ? 35833u : 34978u]);
        C03AaiCondition(id + 0x30u, 5.8f, "ArcanePlot", () => encounter.C03AaiCount("ArcanePlot") > 0,
            enter: EnterC03Aai("ArcanePlot", "ArcanePoint"));
        C03AaiCast(id + 0x40u, 3.4f, 5f, [s ? 35836u : 34981u]);
        C03AaiCondition(id + 0x50u, 0.5f, fig, () => encounter.C03AaiCount(fig) > 0, "Lines", exit: ExitC03Aai(fig));
        C03AaiCondition(id + 0x51u, 0.2f, "ArcanePoint", () => encounter.C03AaiCount("ArcanePoint") > 0);
        C03AaiCast(id + 0x60u, 3.4f, 5f, [s ? 35838u : 34983u], "Spread",
            enter: EnterC03Aai(exp), exit: ExitC03Aai(exp, "ArcanePoint"));
        C03AaiCondition(id + 0x70u, 0.7f, tel, () => encounter.C03AaiCasters(tel) > 0,
            enter: EnterC03Aai(tel, "SymmetricSurge"));
        C03AaiCondition(id + 0x71u, 3.8f, "SymmetricSurge", () => !encounter.LalaSymmetricSurgeActive, "Stack",
            exit: ExitC03Aai("SymmetricSurge"));
        C03AaiCondition(id + 0x72u, 0.7f, tel, () => encounter.C03AaiCount(tel) > 0, "Puddles resolve",
            exit: ExitC03Aai(tel, "ArcanePlot"));
    }

    // ─── C033 Statice ─────────────────────────────────────────────────────────

    private void BuildC033Statice()
    {
        var s = encounter.IsC03AaiSavage;
        StaticeAero(0u, 8.2f, s);
        StaticeTrickReload1(0x10000u, 5.7f, s);
        StaticeTrickReload2(0x20000u, 8.6f, s);
        StaticeAero(0x30000u, 3.1f, s);
        StaticeIntermission(0x40000u, 7.2f, s);
        StaticeShockingAbandon(0x50000u, 1.2f, s);
        StaticePinwheelingDartboard(0x60000u, 7.2f, s);
        StaticeAero(0x70000u, 3.1f, s);
        StaticeTrickReload3(0x80000u, 8.8f, s);
        StaticeAero(0x90000u, 2.0f, s);
        StaticeAero(0xA0000u, 3.2f, s);
        C03AaiCast(0xB0000u, 3.2f, 10f, [35875u], "Enrage");
    }

    private void StaticeAero(uint id, float delay, bool s)
        => C03AaiCast(id, delay, 5f, [s ? 35174u : 35145u], "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void StaticeShockingAbandon(uint id, float delay, bool s)
        => C03AaiCast(id, delay, 5f, [s ? 35173u : 35144u], "Tankbuster", hints: ScriptTimelineHint.Tankbuster);

    private void StaticeTrickReload1(uint id, float delay, bool s)
    {
        var trig = s ? "STriggerHappy" : "NTriggerHappy";
        C03AaiCast(id, delay, 4f, [s ? 35175u : 35146u], enter: EnterC03Aai("TrickReload"));
        C03AaiCast(id + 0x10u, 10.7f, 4f, [s ? 36124u : 36122u], enter: EnterC03Aai("Trapshooting"));
        C03AaiCondition(id + 0x12u, 4.1f, "Trapshooting", () => encounter.StaticeTrapshootingResolves > 0, "Stack/spread");
        C03AaiCast(id + 0x20u, 2.1f, 4.3f, [s ? 35176u : 35147u], enter: EnterC03Aai(trig));
        C03AaiCondition(id + 0x22u, 0.7f, trig, () => encounter.C03AaiCount(trig) > 0, "Pizza", exit: ExitC03Aai(trig));
        C03AaiCast(id + 0x30u, 4.2f, 3f, [s ? 35193u : 35164u], enter: EnterC03Aai("RingARingOExplosions"));
        C03AaiCast(id + 0x40u, 10.2f, 4f, [s ? 35190u : 35161u]);
        C03AaiCondition(id + 0x50u, 4.0f, "RingARingOExplosions", () => encounter.C03AaiCount("RingARingOExplosions") > 0, "Bombs",
            exit: ExitC03Aai("RingARingOExplosions"));
        C03AaiCondition(id + 0x51u, 0.1f, "Trapshooting", () => encounter.StaticeTrapshootingResolves > 1, "Spread/stack",
            exit: ExitC03Aai("Trapshooting", "TrickReload"));
    }

    private void StaticeTrickReload2(uint id, float delay, bool s)
    {
        var trig = s ? "STriggerHappy" : "NTriggerHappy";
        var balloon = s ? "SSurpriseBalloon" : "NSurpriseBalloon";
        C03AaiCast(id, delay, 4f, [s ? 35175u : 35146u], enter: EnterC03Aai("TrickReload"));
        C03AaiCast(id + 0x10u, 10.7f, 3f, [s ? 35193u : 35164u], enter: EnterC03Aai("RingARingOExplosions"));
        C03AaiCast(id + 0x20u, 2.2f, 3f, [s ? 36032u : 36029u], enter: EnterC03Aai("Dartboard"));
        C03AaiCast(id + 0x30u, 9.7f, 4f, [s ? 35190u : 35161u], enter: EnterC03Aai("Trapshooting"));
        C03AaiCondition(id + 0x40u, 1.9f, "RingARingOExplosions", () => encounter.C03AaiCount("RingARingOExplosions") > 0, "Bombs",
            exit: ExitC03Aai("RingARingOExplosions"));
        C03AaiCondition(id + 0x41u, 2.2f, "Trapshooting", () => encounter.StaticeTrapshootingResolves > 0, "Stack/spread");
        C03AaiCondition(id + 0x42u, 1.1f, "Dartboard", () => encounter.C03AaiCount("Dartboard") > 0, "Colors",
            exit: ExitC03Aai("Dartboard"));

        C03AaiCast(id + 0x100u, 8.5f, 4f, [s ? 35178u : 35149u]);
        C03AaiCast(id + 0x110u, 3.2f, 4f, [s ? 35200u : 35171u]);
        Add(id + 0x120u, 3.2f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 35176u : 35147u], hints: ScriptTimelineHint.BossCastStart);
        C03AaiCondition(id + 0x121u, 2.7f, balloon, () => encounter.C03AaiCount(balloon) > 0, "Knockback 1",
            enter: EnterC03Aai(trig, balloon));
        Add(id + 0x122u, 1.6f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        C03AaiCondition(id + 0x123u, 0.7f, trig, () => encounter.C03AaiCount(trig) > 0, "Pizza", exit: ExitC03Aai(trig));
        C03AaiCondition(id + 0x124u, 2.5f, balloon, () => encounter.C03AaiCount(balloon) > 1, "Knockback 2", exit: ExitC03Aai(balloon));

        C03AaiCast(id + 0x130u, 0.7f, 4f, [s ? 35190u : 35161u], enter: EnterC03Aai("BeguilingGlitter"));
        C03AaiCondition(id + 0x132u, 1.2f, "BeguilingGlitter", () => encounter.StaticeGlitterActiveForcedMarches > 0, "Forced march");
        C03AaiCondition(id + 0x133u, 2.9f, "Trapshooting", () => encounter.StaticeTrapshootingResolves > 1, "Spread/stack",
            exit: ExitC03Aai("BeguilingGlitter", "Trapshooting", "TrickReload"));
    }

    private void StaticeIntermission(uint id, float delay, bool s)
    {
        var ring = s ? "SFaerieRing" : "NFaerieRing";
        C03AaiTargetable(id, false, delay, "Boss disappears");
        C03AaiCast(id + 0x10u, 1.5f, 3f, [s ? 35193u : 35164u], enter: EnterC03Aai("RingARingOExplosions"));
        C03AaiCast(id + 0x20u, 2.1f, 3f, [s ? 35186u : 35157u], enter: EnterC03Aai("Fireworks", "Fireworks1Hints"));
        C03AaiCast(id + 0x30u, 2.1f, 3f, [s ? 35195u : 35166u], enter: EnterC03Aai(ring));
        C03AaiCondition(id + 0x40u, 4.6f, "BurningChains", () => encounter.StaticeChainsActive, "Chains",
            enter: EnterC03Aai("BurningChains"));
        C03AaiCondition(id + 0x50u, 5.1f, "Fireworks", () => encounter.StaticeFireworksSpreadsCount == 0, "Stack/spread",
            exit: ExitC03Aai("BurningChains"));
        C03AaiCondition(id + 0x51u, 0.1f, "Fireworks", () => !encounter.StaticeFireworksActive,
            exit: ExitC03Aai("Fireworks1Hints", "Fireworks"));
        C03AaiCondition(id + 0x52u, 0.1f, "RingARingOExplosions", () => encounter.C03AaiCount("RingARingOExplosions") > 0,
            exit: ExitC03Aai("RingARingOExplosions"));
        C03AaiCondition(id + 0x53u, 0.2f, ring, () => encounter.C03AaiCount(ring) > 0,
            exit: ExitC03Aai(ring));
        C03AaiTargetable(id + 0x60u, true, 2.0f, "Boss reappears");
    }

    private void StaticePinwheelingDartboard(uint id, float delay, bool s)
    {
        C03AaiCast(id, delay, 3f, [s ? 36031u : 36028u],
            enter: EnterC03Aai("Dartboard", "FireSpread", "Fireworks", "Fireworks2Hints"));
        C03AaiCast(id + 0x10u, 5.7f, 3f, [s ? 35195u : 35166u]);
        C03AaiCondition(id + 0x20u, 1.9f, "FireSpread", () => encounter.C03AaiCount("FireSpread") > 0);
        C03AaiCondition(id + 0x30u, 2.7f, "BurningChains", () => encounter.StaticeChainsActive, "Chains",
            enter: EnterC03Aai("BurningChains"));
        C03AaiCondition(id + 0x40u, 5.1f, "Fireworks", () => !encounter.StaticeFireworksActive, "Stack/spread",
            exit: ExitC03Aai("Fireworks2Hints", "BurningChains", "Fireworks"));
        C03AaiCondition(id + 0x50u, 0.4f, "Dartboard", () => encounter.C03AaiCount("Dartboard") > 0, "Colors",
            exit: ExitC03Aai("Dartboard"));
        C03AaiCondition(id + 0x60u, 3.9f, "FireSpread", () => encounter.C03AaiCount("FireSpread") >= 36, "Fire wall resolve",
            exit: ExitC03Aai("FireSpread"));
    }

    private void StaticeTrickReload3(uint id, float delay, bool s)
    {
        var ring = s ? "SFaerieRing" : "NFaerieRing";
        var trig = s ? "STriggerHappy" : "NTriggerHappy";
        C03AaiCast(id, delay, 4f, [s ? 35200u : 35171u]);
        C03AaiCast(id + 0x10u, 3.2f, 4f, [s ? 35175u : 35146u], enter: EnterC03Aai("TrickReload"));
        C03AaiCast(id + 0x20u, 10.7f, 4f, [s ? 36124u : 36122u], enter: EnterC03Aai("Trapshooting"));
        C03AaiCondition(id + 0x22u, 4.1f, "Trapshooting", () => encounter.StaticeTrapshootingResolves > 0, "Stack/spread");

        C03AaiCast(id + 0x30u, 0.1f, 3f, [s ? 35186u : 35157u]);
        C03AaiCast(id + 0x40u, 3.6f, 3f, [s ? 35193u : 35164u], enter: EnterC03Aai("BeguilingGlitter", ring));
        C03AaiCast(id + 0x50u, 3.1f, 4.3f, [s ? 35176u : 35147u], enter: EnterC03Aai(trig));
        C03AaiCondition(id + 0x52u, 0.6f, ring, () => encounter.C03AaiCount(ring) > 0, "Donuts", exit: ExitC03Aai(ring));
        C03AaiCondition(id + 0x53u, 0.1f, trig, () => encounter.C03AaiCount(trig) > 0, "Pizza", exit: ExitC03Aai(trig));

        Add(id + 0x60u, 2.1f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 35190u : 35161u], enter: EnterC03Aai("RingARingOExplosions"), hints: ScriptTimelineHint.BossCastStart);
        Add(id + 0x61u, 4f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        C03AaiCondition(id + 0x62u, 4.0f, "RingARingOExplosions", () => encounter.C03AaiCount("RingARingOExplosions") > 0, "Bombs",
            exit: ExitC03Aai("RingARingOExplosions"));
        C03AaiCondition(id + 0x63u, 0.1f, "Trapshooting", () => encounter.StaticeTrapshootingResolves > 1, "Spread/stack",
            exit: ExitC03Aai("BeguilingGlitter", "Trapshooting", "TrickReload"));
    }
}
