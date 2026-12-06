using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action EnterC02Amr(params string[] names) => () =>
    {
        foreach (var name in names) encounter.ActivateC02AmrRule(name);
    };

    private Action ExitC02Amr(params string[] names) => () =>
    {
        foreach (var name in names) encounter.DeactivateC02AmrRule(name);
    };

    private void C02AmrCondition(uint id, float expected, string component, Func<bool> ready, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default, float maxOverdue = 1f)
        => Add(id, expected, name, () => !encounter.C02AmrHas(component) || ready(), true,
            enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);

    private void C02AmrCast(uint id, float delay, float duration, uint[] actions,
        string name = "", Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        Add(id, delay, "", () => encounter.Primary?.Actor.Cast != null, actions: actions,
            hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void C02AmrTargetable(uint id, bool targetable, float delay, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, delay, name, () => encounter.Primary?.Actor.Targetable == targetable, true,
            enter: enter, exit: exit,
            hints: hints | (targetable ? ScriptTimelineHint.DowntimeEnd : ScriptTimelineHint.DowntimeStart));

    // ─── C021 Shishio ─────────────────────────────────────────────────────────

    private void BuildC021Shishio()
    {
        var s = encounter.IsC02AmrSavage;
        ShishioEnkyo(0u, 6.2f, s);
        ShishioStormcloudSummonsRokujoRevel(0x10000u, 4.5f, s);
        ShishioSplittingCrySlither(0x20000u, 3.4f, s);
        ShishioNoblePursuit(0x30000u, 7.6f, s);
        ShishioUnnaturalWailHauntingCry(0x40000u, 4.3f, s);
        ShishioStormcloudSummonsLightningBolt(0x50000u, 6.6f, s);
        ShishioUnnaturalWailEyeVortex(0x60000u, 4.4f, s);
        ShishioEnkyo(0x70000u, 3.5f, s);
        ShishioHauntingCryAddsTowers(0x80000u, 5.2f, s);
        ShishioThunderVortex(0x90000u, 2.1f, s);
        ShishioSplittingCrySlither(0xA0000u, 2.1f, s);
        ShishioStormcloudSummonsRokujoRevel(0xB0000u, 7.4f, s);
        ShishioStormcloudSummonsLightningBolt(0xC0000u, 4.7f, s);
        ShishioUnnaturalWailEyeVortex(0xD0000u, 0.6f, s);
        C02AmrCast(0xE0000u, 5.2f, 10f, [s ? 33861u : 33822u], "Enrage");
    }

    private void ShishioEnkyo(uint id, float delay, bool s)
        => C02AmrCast(id, delay, 5f, [s ? 33857u : 33818u], "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void ShishioStormcloudSummonsRokujoRevel(uint id, float delay, bool s)
    {
        C02AmrCast(id, delay, 3f, [s ? 33823u : 33784u]);
        C02AmrCast(id + 0x10u, 2.2f, 2.5f, [s ? 33824u : 33785u], enter: EnterC02Amr("RokujoRevel"));
        Add(id + 0x20u, 2.1f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 33827u : 33788u], hints: ScriptTimelineHint.BossCastStart | ScriptTimelineHint.PositioningStart);
        Add(id + 0x21u, 7.5f, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        C02AmrCondition(id + 0x30u, 0.5f, "RokujoRevel", () => encounter.C02AmrCount("RokujoRevel") > 0, "Lines + circles start");
        C02AmrCondition(id + 0x40u, 4.3f, "RokujoRevel", () => !encounter.ShishioRokujoActive, "Lines + circles resolve",
            exit: ExitC02Amr("RokujoRevel"), hints: ScriptTimelineHint.PositioningEnd, maxOverdue: 3f);
    }

    private void ShishioStormcloudSummonsLightningBolt(uint id, float delay, bool s)
    {
        var comp = s ? "SLightningBolt" : "NLightningBolt";
        C02AmrCast(id, delay, 3f, [s ? 33823u : 33784u]);
        C02AmrCast(id + 0x10u, 2.2f, 2.5f, [s ? 33824u : 33785u]);
        C02AmrCast(id + 0x20u, 2.1f, 3f, [s ? 33833u : 33794u], enter: EnterC02Amr(comp));
        C02AmrCondition(id + 0x30u, 1.0f, comp, () => encounter.C02AmrCount(comp) > 0, "Lines start",
            exit: ExitC02Amr(comp), hints: ScriptTimelineHint.PositioningStart);
        C02AmrCondition(id + 0x40u, 0.9f, "CloudToCloud", () => encounter.ShishioCloudToCloudActive,
            enter: EnterC02Amr("CloudToCloud"));
        C02AmrCondition(id + 0x50u, 18.3f, "CloudToCloud", () => !encounter.ShishioCloudToCloudActive, "Lines resolve",
            exit: ExitC02Amr("CloudToCloud"), hints: ScriptTimelineHint.PositioningEnd, maxOverdue: 5f);
    }

    private void ShishioSplittingCrySlither(uint id, float delay, bool s)
    {
        var tb = s ? "SSplittingCry" : "NSplittingCry";
        C02AmrCast(id, delay, 5f, [s ? 33858u : 33819u], "Tankbuster",
            enter: EnterC02Amr(tb, "Slither"), exit: ExitC02Amr(tb), hints: ScriptTimelineHint.Tankbuster);
        C02AmrCast(id + 0x10u, 2.2f, 2f, [s ? 33859u : 33820u], "Back cleave",
            exit: ExitC02Amr("Slither"));
    }

    private void ShishioNoblePursuit(uint id, float delay, bool s)
    {
        Add(id, delay, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 33838u : 33799u], hints: ScriptTimelineHint.BossCastStart | ScriptTimelineHint.PositioningStart);
        Add(id + 1u, 8f, "Charge 1", () => encounter.Primary?.Actor.Cast == null,
            enter: EnterC02Amr("NoblePursuit"), hints: ScriptTimelineHint.BossCastEnd);
        C02AmrCondition(id + 0x10u, 1.4f, "NoblePursuit", () => encounter.C02AmrCount("NoblePursuit") > 1, "Charge 2");
        C02AmrCondition(id + 0x20u, 1.4f, "NoblePursuit", () => encounter.C02AmrCount("NoblePursuit") > 2, "Charge 3");
        C02AmrCondition(id + 0x30u, 1.4f, "NoblePursuit", () => encounter.C02AmrCount("NoblePursuit") > 3, "Charge 4");
        C02AmrCondition(id + 0x40u, 0.8f, "NoblePursuit", () => !encounter.ShishioNoblePursuitActive, "",
            exit: ExitC02Amr("NoblePursuit"), hints: ScriptTimelineHint.PositioningEnd);
        ShishioEnkyo(id + 0x1000u, 0.7f, s);
    }

    private void ShishioUnnaturalWailHauntingCry(uint id, float delay, bool s)
    {
        C02AmrCast(id, delay, 3f, [s ? 33854u : 33815u], enter: EnterC02Amr("UnnaturalWail"));
        C02AmrCast(id + 0x10u, 2.2f, 3f, [s ? 33841u : 33802u]);
        C02AmrCondition(id + 0x20u, 12f, "HauntingCrySwipes", () => encounter.C02AmrCount("HauntingCrySwipes") > 0, "Swipes",
            enter: EnterC02Amr("HauntingCrySwipes"));
        C02AmrCondition(id + 0x21u, 0.9f, "UnnaturalWail", () => encounter.C02AmrCount("UnnaturalWail") > 0, "Spread/stack 1");
        C02AmrCondition(id + 0x30u, 6.1f, "HauntingCrySwipes", () => encounter.C02AmrCount("HauntingCrySwipes") > 4, "Swipes",
            exit: ExitC02Amr("HauntingCrySwipes"));
        C02AmrCondition(id + 0x31u, 0.9f, "UnnaturalWail", () => encounter.C02AmrCount("UnnaturalWail") > 1, "Stack/spread 2",
            exit: ExitC02Amr("UnnaturalWail"));
    }

    private void ShishioUnnaturalWailEyeVortex(uint id, float delay, bool s)
    {
        C02AmrCast(id, delay, 3f, [s ? 33854u : 33815u], enter: EnterC02Amr("UnnaturalWail"));
        C02AmrCast(id + 0x10u, 2.2f, 5.2f,
            [s ? 33850u : 33811u, s ? 33852u : 33813u], "In/out", enter: EnterC02Amr("EyeThunderVortex"));
        C02AmrCondition(id + 0x20u, 0.6f, "UnnaturalWail", () => encounter.C02AmrCount("UnnaturalWail") > 0, "Spread/stack 1");
        C02AmrCondition(id + 0x30u, 3.4f, "EyeThunderVortex", () => encounter.C02AmrCount("EyeThunderVortex") > 1, "Out/in",
            exit: ExitC02Amr("EyeThunderVortex"));
        C02AmrCondition(id + 0x31u, 0.6f, "UnnaturalWail", () => encounter.C02AmrCount("UnnaturalWail") > 1, "Stack/spread 2",
            exit: ExitC02Amr("UnnaturalWail"));
    }

    private void ShishioHauntingCryAddsTowers(uint id, float delay, bool s)
    {
        var verm = s ? "SHauntingCryVermilionAura" : "NHauntingCryVermilionAura";
        var styg = s ? "SHauntingCryStygianAura" : "NHauntingCryStygianAura";
        C02AmrCast(id, delay, 3f, [s ? 33841u : 33802u], enter: EnterC02Amr("HauntingCryReisho"));
        C02AmrCondition(id + 0x10u, 6.0f, "HauntingCryReisho", () => encounter.C02AmrCount("HauntingCryReisho") > 0, "Ghost aoes start");
        Add(id + 0x20u, 1.5f, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [s ? 33845u : 33806u], hints: ScriptTimelineHint.BossCastStart);
        C02AmrCondition(id + 0x30u, 0.5f, "HauntingCryReisho", () => encounter.C02AmrCount("HauntingCryReisho") > 1,
            enter: EnterC02Amr(verm, styg));
        C02AmrCondition(id + 0x31u, 2.1f, "HauntingCryReisho", () => encounter.C02AmrCount("HauntingCryReisho") > 2);
        C02AmrCondition(id + 0x32u, 2.1f, "HauntingCryReisho", () => encounter.C02AmrCount("HauntingCryReisho") > 3);
        C02AmrCondition(id + 0x33u, 2.1f, "HauntingCryReisho", () => encounter.C02AmrCount("HauntingCryReisho") > 4);
        C02AmrCondition(id + 0x34u, 2.1f, "HauntingCryReisho", () => encounter.C02AmrCount("HauntingCryReisho") > 5);
        C02AmrCondition(id + 0x35u, 2.1f, "HauntingCryReisho", () => encounter.C02AmrCount("HauntingCryReisho") > 6);
        C02AmrCondition(id + 0x36u, 2.1f, "HauntingCryReisho", () => encounter.C02AmrCount("HauntingCryReisho") > 7, "Ghost aoes end",
            exit: ExitC02Amr("HauntingCryReisho"));
        Add(id + 0x40u, 2.1f, "Towers/defamations", () => encounter.Primary?.Actor.Cast == null,
            exit: ExitC02Amr(verm, styg), hints: ScriptTimelineHint.BossCastEnd);
    }

    private void ShishioThunderVortex(uint id, float delay, bool s)
    {
        var comp = s ? "SThunderVortex" : "NThunderVortex";
        C02AmrCast(id, delay, 5f, [s ? 33849u : 33810u], "In",
            enter: EnterC02Amr(comp), exit: ExitC02Amr(comp));
    }

    // ─── C022 Gorai ───────────────────────────────────────────────────────────

    private void BuildC022Gorai()
    {
        var s = encounter.IsC02AmrSavage;
        GoraiUnenlightenment(0u, 8.2f, s);
        GoraiSealOfScurryingSparksFlameAndSulphur(0x10000u, 9.1f);
        GoraiImpurePurgation(0x20000u, 3.3f, s);
        GoraiThundercall(0x30000u, 8.1f);
        GoraiTorchingTorment(0x40000u, 5.6f);
        GoraiRousingReincarnation(0x50000u, 8.1f, s);
        GoraiUnenlightenment(0x60000u, 6.4f, s);
        GoraiSealOfScurryingSparksCloudToGround(0x70000u, 9.1f);
        GoraiFightingSpirits(0x80000u, 10.3f, s);
        GoraiTorchingTorment(0x90000u, 7.1f);
        GoraiMalformedReincarnation(0xA0000u, 8.1f, s);
        GoraiSealOfScurryingSparksFlameAndSulphur(0xB0000u, 10.6f);
        GoraiUnenlightenment(0xC0000u, 4.4f, s);
        C02AmrCast(0xD0000u, 6.3f, 10f, [34102u], "Enrage");
    }

    private void GoraiUnenlightenment(uint id, float delay, bool s)
    {
        var comp = s ? "SUnenlightenment" : "NUnenlightenment";
        C02AmrCast(id, delay, 5f, [34100u], enter: EnterC02Amr(comp));
        C02AmrCondition(id + 0x10u, 0.6f, comp, () => encounter.C02AmrCount(comp) > 0, "Raidwide",
            exit: ExitC02Amr(comp), hints: ScriptTimelineHint.Raidwide);
    }

    private void GoraiTorchingTorment(uint id, float delay)
    {
        C02AmrCast(id, delay, 5f, [34098u], enter: EnterC02Amr("TorchingTorment"));
        C02AmrCondition(id + 0x10u, 0.6f, "TorchingTorment", () => encounter.C02AmrCount("TorchingTorment") > 0, "Tankbuster",
            exit: ExitC02Amr("TorchingTorment"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void GoraiSealOfScurryingSparksFlameAndSulphur(uint id, float delay)
    {
        C02AmrCast(id, delay, 4f, [34051u], enter: EnterC02Amr("SealOfScurryingSparks"));
        C02AmrCast(id + 0x10u, 2.4f, 3f, [34056u]);
        C02AmrCast(id + 0x20u, 6.4f, 5f, [34057u, 34058u], enter: EnterC02Amr("FlameAndSulphur"));
        C02AmrCondition(id + 0x30u, 3.1f, "FlameAndSulphur", () => encounter.C02AmrCount("FlameAndSulphur") > 0,
            "Expanding/splitting aoes", exit: ExitC02Amr("FlameAndSulphur"));
        C02AmrCondition(id + 0x31u, 0.4f, "SealOfScurryingSparks", () => encounter.C02AmrCount("SealOfScurryingSparks") > 0,
            "Pairs", exit: ExitC02Amr("SealOfScurryingSparks"));
    }

    private void GoraiSealOfScurryingSparksCloudToGround(uint id, float delay)
    {
        C02AmrCast(id, delay, 4f, [34051u], enter: EnterC02Amr("SealOfScurryingSparks"));
        C02AmrCast(id + 0x10u, 2.4f, 6.2f, [34088u],
            enter: EnterC02Amr("CloudToGround"), hints: ScriptTimelineHint.PositioningStart);
        C02AmrCondition(id + 0x20u, 0.8f, "CloudToGround", () => encounter.C02AmrCount("CloudToGround") > 0, "Exaflares start");
        C02AmrCondition(id + 0x30u, 1.9f, "SealOfScurryingSparks", () => encounter.C02AmrCount("SealOfScurryingSparks") > 0, "Stack/spread");
        C02AmrCondition(id + 0x40u, 5.0f, "SealOfScurryingSparks", () => encounter.C02AmrCount("SealOfScurryingSparks") > 1, "Spread/stack",
            exit: () =>
            {
                encounter.DeactivateC02AmrRule("CloudToGround");
                encounter.DeactivateC02AmrRule("SealOfScurryingSparks");
            }, hints: ScriptTimelineHint.PositioningEnd);
    }

    private void GoraiImpurePurgation(uint id, float delay, bool s)
    {
        var aoeComp = s ? "SImpurePurgationAOE" : "NImpurePurgationAOE";
        C02AmrCast(id, delay, 3.6f, [34095u], enter: EnterC02Amr("ImpurePurgationBait"));
        C02AmrCondition(id + 0x10u, 0.6f, "ImpurePurgationBait", () => encounter.C02AmrCount("ImpurePurgationBait") > 0,
            "Proteans bait", exit: ExitC02Amr("ImpurePurgationBait"));
        C02AmrCondition(id + 0x20u, 2.0f, aoeComp, () => encounter.C02AmrCount(aoeComp) > 0,
            "Proteans resolve", enter: EnterC02Amr(aoeComp), exit: ExitC02Amr(aoeComp));
    }

    private void GoraiThundercall(uint id, float delay)
    {
        C02AmrCast(id, delay, 3f, [34080u]);
        C02AmrCast(id + 0x10u, 5.9f, 5f, [34084u], "Reduce aoe size",
            enter: EnterC02Amr("Thundercall", "Flintlock"), hints: ScriptTimelineHint.PositioningStart);
        C02AmrCondition(id + 0x20u, 4.1f, "Flintlock", () => encounter.C02AmrCount("Flintlock") > 0,
            "Wild charge", exit: ExitC02Amr("Flintlock"));
        C02AmrCondition(id + 0x21u, 0.1f, "Thundercall", () => encounter.C02AmrCount("Thundercall") > 0,
            "AOEs", exit: ExitC02Amr("Thundercall"), hints: ScriptTimelineHint.PositioningEnd);
    }

    private void GoraiRousingReincarnation(uint id, float delay, bool s)
    {
        var comp = s ? "SRousingReincarnation" : "NRousingReincarnation";
        C02AmrCast(id, delay, 5f, [34066u], enter: EnterC02Amr(comp));
        C02AmrCondition(id + 0x10u, 0.6f, comp, () => encounter.C02AmrCount(comp) > 0,
            "Towers/proteans start", exit: ExitC02Amr(comp));
        C02AmrCast(id + 0x20u, 1.8f, 4f, [34072u], enter: EnterC02Amr("MalformedPrayer1"));
        C02AmrCast(id + 0x30u, 3.4f, 8f, [34077u], enter: EnterC02Amr("PointedPurgation"),
            hints: ScriptTimelineHint.PositioningStart);
        C02AmrCondition(id + 0x40u, 0.7f, "MalformedPrayer1", () => encounter.C02AmrCount("MalformedPrayer1") > 0, "Towers/proteans 1");
        C02AmrCondition(id + 0x50u, 6f, "MalformedPrayer1", () => encounter.C02AmrCount("MalformedPrayer1") > 2, "Towers/proteans 2");
        C02AmrCondition(id + 0x60u, 6f, "MalformedPrayer1", () => encounter.C02AmrCount("MalformedPrayer1") > 4, "Towers/proteans 3");
        C02AmrCondition(id + 0x70u, 6f, "MalformedPrayer1", () => encounter.C02AmrCount("MalformedPrayer1") > 6, "Towers/proteans 4",
            exit: () =>
            {
                encounter.DeactivateC02AmrRule("MalformedPrayer1");
                encounter.DeactivateC02AmrRule("PointedPurgation");
            }, hints: ScriptTimelineHint.PositioningEnd);
    }

    private void GoraiFightingSpirits(uint id, float delay, bool s)
    {
        var kbComp = s ? "SFightingSpirits" : "NFightingSpirits";
        Add(id, delay, "", () => encounter.Primary?.Actor.Cast != null,
            actions: [34091u], enter: EnterC02Amr("WorldlyPursuitBait"),
            hints: ScriptTimelineHint.BossCastStart);
        Add(id + 1u, 5f, "", () => encounter.Primary?.Actor.Cast == null,
            enter: EnterC02Amr(kbComp), hints: ScriptTimelineHint.BossCastEnd);
        C02AmrCondition(id + 2u, 1.2f, kbComp, () => encounter.C02AmrCount(kbComp) > 0, "Knockback",
            exit: ExitC02Amr(kbComp));
        C02AmrTargetable(id + 0x10u, false, 2.7f, "Boss disappears");
        C02AmrCondition(id + 0x20u, 0.7f, "WorldlyPursuitBait", () => encounter.C02AmrCount("WorldlyPursuitBait") > 0, "Jump 1");
        C02AmrCondition(id + 0x30u, 3.1f, "WorldlyPursuitBait", () => encounter.C02AmrCount("WorldlyPursuitBait") > 1, "Jump 2");
        C02AmrCondition(id + 0x40u, 3.1f, "WorldlyPursuitBait", () => encounter.C02AmrCount("WorldlyPursuitBait") > 2, "Jump 3");
        C02AmrCondition(id + 0x50u, 3.1f, "WorldlyPursuitBait", () => encounter.C02AmrCount("WorldlyPursuitBait") > 3, "Jump 4",
            exit: ExitC02Amr("WorldlyPursuitBait"));
        C02AmrCondition(id + 0x60u, 3.1f, "WorldlyPursuitLast", () => encounter.C02AmrCount("WorldlyPursuitLast") > 0, "Jump 5",
            enter: EnterC02Amr("WorldlyPursuitLast"), exit: ExitC02Amr("WorldlyPursuitLast"));
        C02AmrTargetable(id + 0x70u, true, 2.5f, "Boss reappears");
    }

    private void GoraiMalformedReincarnation(uint id, float delay, bool s)
    {
        var reincComp = s ? "SMalformedReincarnation" : "NMalformedReincarnation";
        var flameComp = s ? "SFlickeringFlame" : "NFlickeringFlame";
        C02AmrCast(id, delay, 5f, [34068u], enter: EnterC02Amr(reincComp));
        C02AmrCondition(id + 0x10u, 0.6f, reincComp, () => encounter.C02AmrCount(reincComp) > 0, "Towers start",
            exit: ExitC02Amr(reincComp));
        C02AmrCast(id + 0x20u, 1.8f, 4f, [34072u], enter: EnterC02Amr("MalformedPrayer2"));
        Add(id + 0x30u, 10.2f, "Towers drop", () => encounter.Primary?.Actor.Cast != null,
            actions: [34064u], hints: ScriptTimelineHint.BossCastStart | ScriptTimelineHint.PositioningStart);
        Add(id + 0x31u, 3f, "", () => encounter.Primary?.Actor.Cast == null,
            enter: EnterC02Amr(flameComp), hints: ScriptTimelineHint.BossCastEnd);
        C02AmrCondition(id + 0x40u, 2.0f, "MalformedPrayer2", () => encounter.C02AmrCount("MalformedPrayer2") > 0, "Towers 1", maxOverdue: 0f);
        C02AmrCondition(id + 0x50u, 2.5f, "MalformedPrayer2", () => encounter.C02AmrCount("MalformedPrayer2") > 4, "Towers 2", maxOverdue: 0f);
        C02AmrCondition(id + 0x60u, 2.0f, "MalformedPrayer2", () => encounter.C02AmrCount("MalformedPrayer2") > 8, "Towers 3",
            exit: ExitC02Amr("MalformedPrayer2"), maxOverdue: 0f);
        C02AmrCondition(id + 0x70u, 0.5f, flameComp, () => encounter.C02AmrCount(flameComp) >= 8, "Criss-cross 1");
        C02AmrCondition(id + 0x80u, 2.1f, flameComp, () => encounter.C02AmrCount(flameComp) >= 16, "Criss-cross 2",
            exit: ExitC02Amr(flameComp), hints: ScriptTimelineHint.PositioningEnd);
    }

    // ─── C023 Moko ────────────────────────────────────────────────────────────

    private void BuildC023Moko()
    {
        var s = encounter.IsC02AmrSavage;
        MokoKenkiRelease(0u, 10.2f, s);
        MokoTripleKasumiGiri(0x10000u, 7.2f, s);
        MokoTripleKasumiGiri(0x20000u, 2.2f, s);
        MokoLateralSlice(0x30000u, 4.3f, s);
        MokoScarletAuspice(0x40000u, 7.4f, s);
        MokoKenkiRelease(0x50000u, 3.1f, s);
        MokoShadowTwin(0x60000u, 8.5f, s);
        MokoKenkiRelease(0x70000u, 0.1f, s);
        MokoAzureAuspice(0x80000u, 9.4f, s);
        MokoKenkiRelease(0x90000u, 2.2f, s);
        MokoSoldiersOfDeath(0xA0000u, 9.6f);
        MokoTripleKasumiGiri(0xB0000u, 1.5f, s);
        MokoKenkiRelease(0xC0000u, 2.1f, s);
        MokoLateralSlice(0xD0000u, 5.3f, s);
        MokoKenkiRelease(0xE0000u, 3.1f, s);
        C02AmrCast(0xF0000u, 5.3f, 10f, [34273u], "Enrage");
    }

    private void MokoKenkiRelease(uint id, float delay, bool s)
        => C02AmrCast(id, delay, 5f, [s ? 34316u : 34272u], "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void MokoLateralSlice(uint id, float delay, bool s)
    {
        var comp = s ? "SLateralSlice" : "NLateralSlice";
        C02AmrCast(id, delay, 5f, [s ? 34317u : 34275u], enter: EnterC02Amr(comp));
        C02AmrCondition(id + 2u, 0.2f, comp, () => encounter.C02AmrCount(comp) > 0, "Tankbuster",
            exit: ExitC02Amr(comp), hints: ScriptTimelineHint.Tankbuster);
    }

    private void MokoTripleKasumiGiri(uint id, float delay, bool s, Action? exitExtra = null)
    {
        uint[] firstCasts = s
            ? [34276u, 34277u, 34278u, 34279u, 34286u, 34287u, 34288u, 34289u]
            : [34224u, 34225u, 34226u, 34227u, 34234u, 34235u, 34236u, 34237u];
        uint[] restCasts = s
            ? [34280u, 34281u, 34282u, 34283u, 34290u, 34291u, 34292u, 34293u]
            : [34228u, 34229u, 34230u, 34231u, 34238u, 34239u, 34240u, 34241u];
        C02AmrCast(id, delay, 12f, firstCasts, "Cleave 1",
            enter: EnterC02Amr("TripleKasumiGiri"), hints: ScriptTimelineHint.PositioningStart);
        C02AmrCast(id + 0x10u, 2.1f, 1f, restCasts, "Cleave 2");
        C02AmrCast(id + 0x20u, 2.1f, 1f, restCasts, "Cleave 3",
            exit: () =>
            {
                encounter.DeactivateC02AmrRule("TripleKasumiGiri");
                exitExtra?.Invoke();
            }, hints: ScriptTimelineHint.PositioningEnd);
    }

    private void MokoScarletAuspice(uint id, float delay, bool s)
    {
        var scarlet = s ? "SScarletAuspice" : "NScarletAuspice";
        var first = s ? "SBoundlessScarletFirst" : "NBoundlessScarletFirst";
        var rest = s ? "SBoundlessScarletRest" : "NBoundlessScarletRest";
        C02AmrCast(id, delay, 5f, [s ? 34304u : 34257u], "Out",
            enter: EnterC02Amr(scarlet), exit: ExitC02Amr(scarlet), hints: ScriptTimelineHint.PositioningStart);
        C02AmrCast(id + 0x10u, 3.2f, 2.4f, [34201u], enter: EnterC02Amr(first));
        C02AmrCondition(id + 0x12u, 0.6f, first, () => encounter.C02AmrCount(first) > 0, "Lines",
            exit: ExitC02Amr(first), hints: ScriptTimelineHint.PositioningEnd);
        C02AmrCast(id + 0x20u, 3.5f, 3f, [34267u], enter: EnterC02Amr("InvocationOfVengeance"));
        C02AmrCast(id + 0x30u, 3.2f, 9f, [34242u], "Jump",
            enter: EnterC02Amr("FleetingIaiGiriBait", "IaiGiriResolve", rest));
        C02AmrCast(id + 0x40u, 1.6f, 1f, [34244u, 34245u, 34246u, 34294u, 34295u, 34296u], "Cleave",
            exit: () =>
            {
                encounter.DeactivateC02AmrRule("FleetingIaiGiriBait");
                encounter.DeactivateC02AmrRule("IaiGiriResolve");
            });
        C02AmrCondition(id + 0x50u, 1.2f, "InvocationOfVengeance", () => encounter.C02AmrCount("InvocationOfVengeance") > 0, "Stack/spread");
        C02AmrCondition(id + 0x60u, 6.8f, rest, () => encounter.C02AmrCasters(rest) == 0, "Lines resolve",
            exit: ExitC02Amr(rest));
        C02AmrCondition(id + 0x70u, 1.1f, "InvocationOfVengeance", () => encounter.C02AmrCount("InvocationOfVengeance") > 1, "Spread/stack",
            exit: ExitC02Amr("InvocationOfVengeance"));
    }

    private void MokoAzureAuspice(uint id, float delay, bool s)
    {
        var azure = s ? "SAzureAuspice" : "NAzureAuspice";
        var boundless = s ? "SBoundlessAzure" : "NBoundlessAzure";
        C02AmrCast(id, delay, 5f, [s ? 34307u : 34260u], "In",
            enter: EnterC02Amr(azure), exit: ExitC02Amr(azure), hints: ScriptTimelineHint.PositioningStart);
        C02AmrCast(id + 0x10u, 3.2f, 2.4f, [34205u], enter: EnterC02Amr(boundless));
        C02AmrCondition(id + 0x12u, 0.6f, boundless, () => encounter.C02AmrCount(boundless) > 0, "Lines",
            exit: ExitC02Amr(boundless), hints: ScriptTimelineHint.PositioningEnd);
        C02AmrCondition(id + 0x20u, 11.0f, "Upwell", () => encounter.C02AmrCount("Upwell") > 0, "Expanding start",
            enter: EnterC02Amr("Upwell"));
        MokoTripleKasumiGiri(id + 0x1000u, 7.8f, s, ExitC02Amr("Upwell"));
    }

    private void MokoShadowTwin(uint id, float delay, bool s)
    {
        C02AmrCast(id, delay, 3f, [34247u]);
        C02AmrCast(id + 0x10u, 3.1f, 3f, [s ? 34314u : 34270u], "Raidwide",
            enter: EnterC02Amr("DoubleIaiGiriBait", "IaiGiriResolve", "Clearout"),
            hints: ScriptTimelineHint.Raidwide);
        C02AmrTargetable(id + 0x20u, false, 3.1f, "Boss disappears");
        C02AmrCast(id + 0x30u, 0.1f, 6f, [34264u, 34265u], enter: EnterC02Amr("AccursedEdge"));
        C02AmrCondition(id + 0x32u, 0.1f, "AccursedEdge", () => encounter.C02AmrCount("AccursedEdge") > 0, "Jump/bait 1",
            exit: ExitC02Amr("AccursedEdge"));
        C02AmrCondition(id + 0x40u, 2.8f, "IaiGiriResolve", () => encounter.C02AmrCount("IaiGiriResolve") >= 2, "Cleave back");
        C02AmrCondition(id + 0x50u, 3.1f, "IaiGiriResolve", () => encounter.C02AmrCount("IaiGiriResolve") >= 4, "Cleave 2",
            exit: () =>
            {
                encounter.DeactivateC02AmrRule("DoubleIaiGiriBait");
                encounter.DeactivateC02AmrRule("Clearout");
                encounter.DeactivateC02AmrRule("IaiGiriResolve");
            });

        C02AmrCast(id + 0x100u, 2.5f, 3f, [s ? 34314u : 34270u], "Raidwide",
            enter: EnterC02Amr("DoubleIaiGiriBait", "IaiGiriResolve", "Clearout"),
            hints: ScriptTimelineHint.Raidwide);
        C02AmrCast(id + 0x110u, 3.2f, 6f, [34264u, 34265u], enter: EnterC02Amr("AccursedEdge"));
        C02AmrCondition(id + 0x112u, 0.1f, "AccursedEdge", () => encounter.C02AmrCount("AccursedEdge") > 0, "Jump/bait 2",
            exit: ExitC02Amr("AccursedEdge"));
        C02AmrCondition(id + 0x120u, 2.8f, "IaiGiriResolve", () => encounter.C02AmrCount("IaiGiriResolve") >= 2, "Cleave back",
            exit: ExitC02Amr("DoubleIaiGiriBait"));
        C02AmrCondition(id + 0x130u, 3.1f, "IaiGiriResolve", () => encounter.C02AmrCount("IaiGiriResolve") >= 4, "Cleave 2",
            exit: () =>
            {
                encounter.DeactivateC02AmrRule("Clearout");
                encounter.DeactivateC02AmrRule("IaiGiriResolve");
            });

        C02AmrTargetable(id + 0x200u, true, 2.2f, "Boss reappears");
    }

    private void MokoSoldiersOfDeath(uint id, float delay)
    {
        C02AmrCast(id, delay, 3f, [34195u]);
        C02AmrCast(id + 0x10u, 3.2f, 3f, [34247u]);
        C02AmrCondition(id + 0x20u, 0.9f, "IronRainStorm", () => encounter.MokoIronRainStormHasAoes,
            enter: EnterC02Amr("DoubleIaiGiriBait", "IronRainStorm"));
        C02AmrCondition(id + 0x30u, 15f, "IronRainStorm", () => encounter.C02AmrCount("IronRainStorm") > 0, "Jumps + AOEs",
            enter: EnterC02Amr("IaiGiriResolve"), exit: ExitC02Amr("DoubleIaiGiriBait"));
        C02AmrCondition(id + 0x40u, 2.3f, "IaiGiriResolve", () => encounter.C02AmrCount("IaiGiriResolve") > 0, "Cleave back");
        C02AmrCondition(id + 0x50u, 3.1f, "IaiGiriResolve", () => encounter.C02AmrCount("IaiGiriResolve") > 4, "Cleave sides",
            exit: ExitC02Amr("IaiGiriResolve"));
        C02AmrCondition(id + 0x60u, 0.7f, "IronRainStorm", () => encounter.C02AmrCount("IronRainStorm") > 5, "AOE resolve",
            exit: ExitC02Amr("IronRainStorm"));
    }
}
