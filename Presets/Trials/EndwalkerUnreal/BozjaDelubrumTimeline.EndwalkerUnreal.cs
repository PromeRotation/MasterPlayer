using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void UnActorCastStart(uint id, uint oid, uint aid, float delay, Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, delay, "", () => encounter.Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == oid)?.Actor.Cast != null,
            true, actions: [aid], enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastStart);

    private void UnActorCastStartMulti(uint id, uint oid, uint[] aids, float delay, bool interruptible,
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, delay, "", () => encounter.Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == oid)?.Actor.Cast != null,
            interruptible, actions: aids, enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastStart);

    private void UnActorCastEnd(uint id, uint oid, float duration, bool interruptible, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, duration, name, () => encounter.Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == oid)?.Actor.Cast == null,
            interruptible, enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);

    private void UnActorCast(uint id, uint oid, uint aid, float delay, float duration, bool interruptible, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        UnActorCastStart(id, oid, aid, delay, hints: hints);
        UnActorCastEnd(id + 1u, oid, duration, interruptible, name, enter: enter, exit: exit, hints: hints);
    }

    private void UnActorCastMulti(uint id, uint oid, uint[] aids, float delay, float duration, bool interruptible, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        Add(id, delay, "", () => encounter.Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == oid)?.Actor.Cast != null,
            true, actions: aids, hints: hints | ScriptTimelineHint.BossCastStart);
        UnActorCastEnd(id + 1u, oid, duration, interruptible, name, enter: enter, exit: exit, hints: hints);
    }

    private void UnActorTargetable(uint id, uint oid, bool targetable, float delay, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
        => Add(id, delay, name, () => encounter.Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == oid)?.Actor.Targetable == targetable,
            false, enter: enter, exit: exit,
            hints: hints == default ? (targetable ? ScriptTimelineHint.DowntimeEnd : ScriptTimelineHint.DowntimeStart) : hints);

    // ========================== Un1Ultima ==========================
    private void BuildUn1Ultima()
    {
        Add(0u, 600f, "???", () => false,
            enter: EnterEwEx("Phases", "Mechanics", "Garuda", "TitanIfrit"));
    }

    // ========================== Un2Sephirot ==========================
    private void BuildUn2Sephirot()
    {
        switch (encounter.EndwalkerExtremePhase)
        {
            case 0: Un2Phase1(0u); break;
            case 1: Un2Phase2(0u); break;
            default: Un2Phase3(0u); break;
        }
    }

    private void Un2Phase1(uint id)
    {
        Un2Phase1Start(id, 6.1f);
        Un2Phase1Repeat(id + 0x100000u, 6.1f);
        Un2Phase1Repeat(id + 0x200000u, 6.1f);
        Un2Phase1Repeat(id + 0x300000u, 6.1f);
        Add(id + 0xFF0000u, 10000f, "???", () => false);
    }

    private void Un2Phase1Start(uint id, float delay)
    {
        EwExCondition(id, delay, "P1TripleTrial", () => encounter.EwExCount("P1TripleTrial") >= 1, "Cleave 1",
            enter: EnterEwEx("P1TripleTrial"), hints: ScriptTimelineHint.Tankbuster);
        EwExCondition(id + 0x10u, 14.3f, "P1TripleTrial", () => encounter.EwExCount("P1TripleTrial") >= 2, "Cleave 2",
            exit: ExitEwEx("P1TripleTrial"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void Un2Phase1Repeat(uint id, float delay)
    {
        Un2P1FiendishRage(id, delay);
        Un2P1Chesed(id + 0x10000u, 11f);
        Un2P1EinRatzon(id + 0x20000u, 8.1f);
        Un2P1Chesed(id + 0x30000u, 5.8f);
    }

    private void Un2P1FiendishRage(uint id, float delay)
    {
        EwExCondition(id, delay, "EinSof", () => encounter.Un2EinSofActive, "",
            enter: EnterEwEx("EinSof"));
        EwExCondition(id + 2u, 4f, "EinSof", () => encounter.EwExCount("EinSof") > 0, "Orbs");
        EwExCondition(id + 0x10u, 6.3f, "P1FiendishRage", () => encounter.EwExCount("P1FiendishRage") > 0, "Hit 1",
            enter: EnterEwEx("P1FiendishRage"));
        EwExCondition(id + 0x11u, 3.3f, "P1FiendishRage", () => encounter.EwExCount("P1FiendishRage") > 1, "Hit 2",
            exit: ExitEwEx("P1FiendishRage"));
        EwExCondition(id + 0x20u, 2.4f, "EinSof", () => !encounter.Un2EinSofActive, "Orbs disappear",
            exit: ExitEwEx("EinSof"));
    }

    private void Un2P1Chesed(uint id, float delay)
    {
        EwExCast(id, 30356u, delay, 4f, "Tankbuster",
            enter: EnterEwEx("P1TripleTrial"), hints: ScriptTimelineHint.Tankbuster);
        EwExCondition(id + 0x10u, 2.2f, "P1TripleTrial", () => encounter.EwExCount("P1TripleTrial") > 0, "Cleave",
            exit: ExitEwEx("P1TripleTrial"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void Un2P1EinRatzon(uint id, float delay)
    {
        EwExCondition(id, delay, "EinSof", () => encounter.Un2EinSofActive, "",
            enter: EnterEwEx("EinSof"));
        EwExCondition(id + 2u, 4f, "EinSof", () => encounter.EwExCount("EinSof") > 0, "Orbs");
        EwExCastStart(id + 0x10u, 30358u, 2.2f, enter: EnterEwEx("P1Ratzon"));
        EwExCastEnd(id + 0x11u, 4f, enter: EnterEwEx("P1Ein"), exit: ExitEwEx("P1Ein"));
        EwExCondition(id + 0x20u, 5.7f, "EinSof", () => !encounter.Un2EinSofActive, "Orbs disappear",
            exit: CombineEwEx(ExitEwEx("P1Ratzon"), ExitEwEx("EinSof")));
    }

    private void Un2Phase2(uint id)
    {
        Add(id, 0f, "", () => true, false,
            hints: ScriptTimelineHint.DowntimeStart);
        Add(id + 1u, 2.6f, "Initial adds",
            () => encounter.Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x39DCu && a.Actor.Targetable),
            true, hints: ScriptTimelineHint.DowntimeEnd);
        Add(id + 0xFF0000u, 10000f, "Adds enrage", () => false);
    }

    private void Un2Phase3(uint id)
    {
        Un2Phase3Start(id);
        Un2Phase3Repeat(id + 0x100000u, 1.2f);
        Un2Phase3Repeat(id + 0x200000u, 8.1f);
        Add(id + 0x300000u, 16.2f, "Enrage", () => false);
    }

    private void Un2Phase3Start(uint id)
    {
        Add(id, 0f, "", () => true, false,
            hints: ScriptTimelineHint.DowntimeStart);
        EwExCondition(id + 0x10u, 29.2f, "P3EinSofOhr", () => encounter.EwExCount("P3EinSofOhr") > 0, "Raidwide",
            enter: EnterEwEx("P3EinSofOhr"), exit: ExitEwEx("P3EinSofOhr"), hints: ScriptTimelineHint.Raidwide);
        UnActorTargetable(id + 0x20u, 0x39DBu, true, 9f, "Reappear", hints: ScriptTimelineHint.DowntimeEnd);
    }

    private void Un2Phase3Repeat(uint id, float delay)
    {
        Un2P3Yesod(id, delay);
        Un2P3ForceField(id + 0x10000u, 10.2f);
        Un2P3EarthshakerYesod(id + 0x20000u, 2.5f);
        Un2P3Daat(id + 0x30000u, 1.6f);
        Un2P3FiendishWail(id + 0x40000u, 1.1f);
        Un2P3GevurahChesed(id + 0x50000u, 2.1f);
        Un2P3PillarsOfMercy(id + 0x60000u, 3.6f);
        Un2P3Earthshaker(id + 0x70000u, 4.4f);
        Un2P3DaatYesod(id + 0x80000u, 3.3f);
        Un2P3FiendishWail(id + 0x90000u, 1.1f);
        Un2P3GevurahChesed(id + 0xA0000u, 2.1f);
        Un2P3Malkuth(id + 0xB0000u, 1.6f);
        Un2P3StormOfWords(id + 0xC0000u, 4.2f);
    }

    private void Un2P3Yesod(uint id, float delay)
    {
        EwExRawCondition(id, delay, "Twisters bait", () => encounter.Casts.Any(c => c.Rule.Component == "P3Yesod"));
        EwExRawCondition(id + 1u, 3f, "Twisters resolve", () => !encounter.Casts.Any(c => c.Rule.Component == "P3Yesod"));
    }

    private void Un2P3ForceField(uint id, float delay)
    {
        UnActorCastMulti(id, 0x39DBu, [30373u, 30374u], delay, 5f, true, enter: EnterEwEx("P3GevurahChesed"));
        EwExCondition(id + 2u, 0.6f, "P3GevurahChesed", () => encounter.EwExCount("P3GevurahChesed") > 0, "Match color",
            exit: ExitEwEx("P3GevurahChesed"));
        EwExCondition(id + 0x10u, 1.6f, "P3FiendishWail", () => encounter.Un2FiendishWailActive, "",
            enter: EnterEwEx("P3FiendishWail"));
        EwExCondition(id + 0x11u, 4f, "P3FiendishWail", () => !encounter.Un2FiendishWailActive, "Towers 1",
            enter: EnterEwEx("EinSof"), exit: ExitEwEx("P3FiendishWail"));
        EwExCondition(id + 0x40u, 14.6f, "P3FiendishWail", () => encounter.Un2FiendishWailActive, "",
            enter: EnterEwEx("P3FiendishWail"), exit: ExitEwEx("EinSof"));
        EwExCondition(id + 0x41u, 4f, "P3FiendishWail", () => !encounter.Un2FiendishWailActive, "Towers 2",
            exit: ExitEwEx("P3FiendishWail"));
        UnActorCastMulti(id + 0x50u, 0x39DBu, [30373u, 30374u], 2.2f, 5f, true, enter: EnterEwEx("P3GevurahChesed"));
        EwExCondition(id + 0x52u, 0.6f, "P3GevurahChesed", () => encounter.EwExCount("P3GevurahChesed") > 0, "Match color",
            exit: ExitEwEx("P3GevurahChesed"));
    }

    private void Un2P3EarthshakerYesod(uint id, float delay)
    {
        EwExCondition(id, delay, "P3Earthshaker", () => encounter.Un2EarthshakerActive, "", enter: EnterEwEx("P3Earthshaker"));
        EwExRawCondition(id + 1u, 3.6f, "Twisters bait", () => encounter.Casts.Any(c => c.Rule.Component == "P3Yesod"));
        EwExCondition(id + 2u, 1.3f, "P3Earthshaker", () => !encounter.Un2EarthshakerActive, "Earthshakers", exit: ExitEwEx("P3Earthshaker"));
        EwExRawCondition(id + 3u, 1.7f, "Twisters resolve", () => !encounter.Casts.Any(c => c.Rule.Component == "P3Yesod"));
    }

    private void Un2P3Daat(uint id, float delay)
    {
        UnActorCast(id, 0x39DBu, 30367u, delay, 5f, true, "Spread hit 1", enter: EnterEwEx("P3Daat"));
        EwExCondition(id + 0x10u, 3.2f, "P3Daat", () => encounter.EwExCount("P3Daat") >= 3, "Spread hit 4", exit: ExitEwEx("P3Daat"));
    }

    private void Un2P3FiendishWail(uint id, float delay)
    {
        EwExCondition(id, delay, "P3FiendishWail", () => encounter.Un2FiendishWailActive, "", enter: EnterEwEx("P3FiendishWail"));
        EwExCondition(id + 1u, 4f, "P3FiendishWail", () => !encounter.Un2FiendishWailActive, "Towers (tanks)", exit: ExitEwEx("P3FiendishWail"));
    }

    private void Un2P3GevurahChesed(uint id, float delay)
    {
        UnActorCastMulti(id, 0x39DBu, [30373u, 30374u], delay, 5f, true, enter: EnterEwEx("P3GevurahChesed"));
        EwExCondition(id + 2u, 0.6f, "P3GevurahChesed", () => encounter.EwExCount("P3GevurahChesed") > 0, "Raidwide",
            exit: ExitEwEx("P3GevurahChesed"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Un2P3PillarsOfMercy(uint id, float delay)
    {
        EwExRawCondition(id, delay, "", () => encounter.HasEwUnSimpleKb("P3PillarOfMercyKnockback"),
            enter: EnterEwEx("P3PillarOfMercyAOE", "P3PillarOfMercyKnockback", "EinSof"));
        EwExRawCondition(id + 1u, 1.7f, "Twisters bait", () => encounter.Casts.Any(c => c.Rule.Component == "P3Yesod"));
        EwExCondition(id + 2u, 2.7f, "P3PillarOfMercyKnockback", () => encounter.EwExCount("P3PillarOfMercyKnockback") >= 1, "Knockback 1");
        EwExRawCondition(id + 3u, 0.3f, "", () => !encounter.Casts.Any(c => c.Rule.Component == "P3Yesod"));
        EwExCondition(id + 0x10u, 4.8f, "P3PillarOfMercyKnockback", () => encounter.EwExCount("P3PillarOfMercyKnockback") >= 2, "Knockback 2");
        EwExCondition(id + 0x20u, 4f, "P3PillarOfMercyKnockback", () => encounter.EwExCount("P3PillarOfMercyKnockback") >= 3, "Knockback 3",
            exit: ExitEwEx("P3PillarOfMercyAOE", "P3PillarOfMercyKnockback", "EinSof"));
    }

    private void Un2P3Earthshaker(uint id, float delay)
    {
        EwExCondition(id, delay, "P3Earthshaker", () => encounter.Un2EarthshakerActive, "", enter: EnterEwEx("P3Earthshaker"));
        EwExCondition(id + 1u, 4.9f, "P3Earthshaker", () => !encounter.Un2EarthshakerActive, "Earthshakers", exit: ExitEwEx("P3Earthshaker"));
    }

    private void Un2P3DaatYesod(uint id, float delay)
    {
        UnActorCastStart(id, 0x39DBu, 30367u, delay);
        EwExRawCondition(id + 1u, 4.1f, "Twisters bait", () => encounter.Casts.Any(c => c.Rule.Component == "P3Yesod"), enter: EnterEwEx("P3Daat"));
        UnActorCastEnd(id + 2u, 0x39DBu, 0.9f, true, "Spread hit 1");
        EwExRawCondition(id + 0x10u, 2.1f, "Twisters resolve", () => !encounter.Casts.Any(c => c.Rule.Component == "P3Yesod"));
        EwExCondition(id + 0x20u, 1.1f, "P3Daat", () => encounter.EwExCount("P3Daat") >= 3, "Spread hit 4", exit: ExitEwEx("P3Daat"));
    }

    private void Un2P3Malkuth(uint id, float delay)
    {
        UnActorCast(id, 0x39DBu, 30383u, delay, 4f, true, "Knockback",
            enter: EnterEwEx("P3Malkuth"), exit: ExitEwEx("P3Malkuth"));
    }

    private void Un2P3StormOfWords(uint id, float delay)
    {
        Un2P3GevurahChesed(id, delay);
        EwExCondition(id + 0x1000u, 1.5f, "P3FiendishWail", () => encounter.Un2FiendishWailActive, "", enter: EnterEwEx("P3FiendishWail"));
        EwExRawCondition(id + 0x1001u, 2.7f, "Twisters bait", () => encounter.Casts.Any(c => c.Rule.Component == "P3Yesod"));
        EwExCondition(id + 0x1002u, 1.3f, "P3FiendishWail", () => !encounter.Un2FiendishWailActive, "Towers (tanks)", exit: ExitEwEx("P3FiendishWail"));
        EwExRawCondition(id + 0x1003u, 1.7f, "Twisters resolve", () => !encounter.Casts.Any(c => c.Rule.Component == "P3Yesod"));
        Un2P3GevurahChesed(id + 0x2000u, 0.5f);
        EwExRawCondition(id + 0x3000u, 9.5f, "Twisters bait", () => encounter.Casts.Any(c => c.Rule.Component == "P3Yesod"));
        UnActorCastStartMulti(id + 0x3001u, 0x39DBu, [30373u, 30374u], 1.1f, true);
        EwExRawCondition(id + 0x3002u, 1.9f, "Twisters resolve", () => !encounter.Casts.Any(c => c.Rule.Component == "P3Yesod"), enter: EnterEwEx("P3GevurahChesed"));
        UnActorCastEnd(id + 0x3003u, 0x39DBu, 3.1f, true);
        EwExCondition(id + 0x3004u, 0.6f, "P3GevurahChesed", () => encounter.EwExCount("P3GevurahChesed") > 0, "Raidwide",
            exit: ExitEwEx("P3GevurahChesed"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x4000u, 10.6f, "P3Ascension", () => encounter.EwExCount("P3Ascension") > 0, "Ascension",
            enter: EnterEwEx("P3Ascension"), exit: ExitEwEx("P3Ascension"));
    }

    // ========================== Un3Sophia ==========================
    private void BuildUn3Sophia()
    {
        switch (encounter.EndwalkerExtremePhase)
        {
            case 0: Un3Phase1(0u); break;
            case 1: Un3Phase2(0u); break;
            case 2: Un3Phase3(0u); break;
            default: Un3Phase4(0u); break;
        }
    }

    private void Un3Phase1(uint id)
    {
        Un3ThunderCone(id, 8.2f);
        Un3Gnosis(id + 0x10000u, 7.4f);
        Un3Execute(id + 0x20000u, 15.4f);
        Un3ArmsOfWisdom(id + 0x30000u, 6.2f);
        Add(id + 0x40000u, 15.4f, "Add phase (83% short circuit)", () => false);
    }

    private void Un3Phase2(uint id)
    {
        Un3CloudyHeavensScalesOfWisdom(id, 0.1f);
        Un3Proximity(id + 0x10000u, 5.2f);
        Un3ThunderDonutAero(id + 0x20000u, 1.5f);
        Un3Quasar(id + 0x30000u, 3.2f);
        Un3Cintamani(id + 0x40000u, 4.7f, false);
        Un3ArmsOfWisdom(id + 0x50000u, 2.2f);
        Add(id + 0x60000u, 4.5f, "Frontal cone (75% short circuit)", () => false);
    }

    private void Un3Phase3(uint id)
    {
        Un3ThunderCone(id, 0f);
        Un3QuasarOnrush(id + 0x10000u, 3.2f);
        Un3PairsCintamani(id + 0x20000u, 10.1f);
        Un3ArmsOfWisdom(id + 0x30000u, 3.1f);
        Add(id + 0x40000u, 8.6f, "Raidwide x3 (68% short circuit)", () => false);
    }

    private void Un3Phase4(uint id)
    {
        Un3Cintamani(id, 3.9f, true);
        Un3ExecuteArmsOfWisdomLightDew(id + 0x10000u, 3.1f);
        Un3Cintamani(id + 0x20000u, 10.5f, true);
        Un3ArmsOfWisdom(id + 0x30000u, 3.1f);
        Un3QuasarLightDew(id + 0x40000u, 3.2f);

        Un3ThunderDonut(id + 0x100000u, 9.3f);
        Un3ArmsOfWisdom(id + 0x110000u, 4.2f);
        Un3QuasarOnrushLightDew(id + 0x120000u, 3.3f);
        Un3Cintamani(id + 0x130000u, 7.2f, true);
        Un3ArmsOfWisdom(id + 0x140000u, 3.1f);
        Un3ThunderCone(id + 0x150000u, 4.2f);
        Un3PairsGnosis(id + 0x160000u, 5.1f);
        Un3ArmsOfWisdom(id + 0x170000u, 8.3f);
        Un3PairsQuasar(id + 0x180000u, 11.2f);
        Un3Cintamani(id + 0x190000u, 5.7f, true);
        Un3ArmsOfWisdom(id + 0x1A0000u, 3.1f);
        Un3ExecuteProximityArmsOfWisdomPairs(id + 0x1B0000u, 4.2f);
        Un3Cintamani(id + 0x1C0000u, 12.2f, true);
        Un3ArmsOfWisdom(id + 0x1D0000u, 3.1f);
        Un3QuasarLightDew(id + 0x1E0000u, 3.2f);

        Un3ThunderDonut(id + 0x200000u, 9.3f);
        Un3ArmsOfWisdom(id + 0x210000u, 4.2f);
        Un3QuasarOnrushLightDew(id + 0x220000u, 3.3f);
        Un3Cintamani(id + 0x230000u, 7.2f, true);
        Un3ArmsOfWisdom(id + 0x240000u, 3.1f);
        Un3ThunderCone(id + 0x250000u, 4.2f);
        Un3PairsGnosis(id + 0x260000u, 5.1f);
        Un3ArmsOfWisdom(id + 0x270000u, 8.3f);
        Add(id + 0x300000u, 13.4f, "Enrage", () => false);
    }

    private void Un3ArmsOfWisdom(uint id, float delay)
        => EwExCast(id, 32190u, delay, 4f, "Tankbuster",
            enter: EnterEwEx("ArmsOfWisdom"), exit: ExitEwEx("ArmsOfWisdom"), hints: ScriptTimelineHint.Tankbuster);

    private void Un3Gnosis(uint id, float delay)
        => UnActorCast(id, 0x3E16u, 32188u, delay, 3f, false, "Knockback",
            enter: EnterEwEx("Gnosis"), exit: ExitEwEx("Gnosis"));

    private void Un3Cintamani(uint id, float delay, bool triple)
    {
        EwExCondition(id, delay, "Cintamani", () => encounter.EwExCount("Cintamani") > 0, "Raidwide (1)",
            enter: EnterEwEx("Cintamani"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x10u, triple ? 4.1f : 2.1f, "Cintamani", () => encounter.EwExCount("Cintamani") >= (triple ? 3 : 2),
            triple ? "Raidwide (3)" : "Raidwide (2)",
            exit: ExitEwEx("Cintamani"), hints: ScriptTimelineHint.Raidwide);
    }

    private void Un3ThunderCone(uint id, float delay)
        => EwExCast(id, 32170u, delay, 3f, "Frontal cone", enter: EnterEwEx("ThunderCone"), exit: ExitEwEx("ThunderCone"));

    private void Un3ThunderDonut(uint id, float delay)
        => EwExCast(id, 32166u, delay, 3f, "Donut", enter: EnterEwEx("ThunderDonut"), exit: ExitEwEx("ThunderDonut"));

    private void Un3Aero(uint id, float delay)
        => EwExCast(id, 32168u, delay, 3f, "Circle", enter: EnterEwEx("Aero"), exit: ExitEwEx("Aero"));

    private void Un3RandomThunder(uint id, float delay)
        => EwExCastMulti(id, [32166u, 32170u], delay, 3f, "Donut/cone",
            enter: EnterEwEx("ThunderDonut", "ThunderCone"), exit: ExitEwEx("ThunderDonut", "ThunderCone"));

    private void Un3ThunderDonutAero(uint id, float delay)
        => EwExCastMulti(id, [32166u, 32168u], delay, 3f, "Donut/circle",
            enter: EnterEwEx("ThunderDonut", "Aero"), exit: ExitEwEx("ThunderDonut", "Aero"));

    private void Un3Execute(uint id, float delay)
    {
        Un3RandomThunder(id, delay);
        Un3Aero(id + 0x100u, 3.2f);
        EwExCast(id + 0x200u, 32164u, 5.2f, 5f, "Repeat by copies",
            enter: EnterEwEx("ExecuteDonut", "ExecuteAero", "ExecuteCone"),
            exit: ExitEwEx("ExecuteDonut", "ExecuteAero", "ExecuteCone"));
    }

    private void Un3ExecuteArmsOfWisdomLightDew(uint id, float delay)
    {
        Un3ThunderDonut(id, delay);
        Un3Aero(id + 0x100u, 3.1f);
        Un3ArmsOfWisdom(id + 0x200u, 5.2f);
        EwExCastStart(id + 0x300u, 32164u, 7.3f);
        UnActorCastStart(id + 0x301u, 0x3E16u, 32185u, 2.1f,
            enter: EnterEwEx("ExecuteDonut", "ExecuteAero", "ExecuteCone"));
        UnActorCastEnd(id + 0x302u, 0x3E16u, 2f, false, "Line",
            enter: EnterEwEx("LightDewShort"), exit: ExitEwEx("LightDewShort"));
        EwExCastEnd(id + 0x303u, 0.9f, "Repeat by copies",
            exit: ExitEwEx("ExecuteDonut", "ExecuteAero", "ExecuteCone"));
    }

    private void Un3CloudyHeavensScalesOfWisdom(uint id, float delay)
    {
        EwExTargetable(id, true, delay);
        EwExCast(id + 0x10u, 32184u, 2.1f, 3f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x1000u, 1.5f, "Demiurges", () => encounter.Un3DemiurgesActive, "Adds appear",
            enter: EnterEwEx("Demiurges"));
        EwExCondition(id + 0x2000u, 80f, "Demiurges", () => !encounter.Un3DemiurgesActive, "Adds enrage", maxOverdue: 100f,
            enter: EnterEwEx("DivineSpark", "GnosticRant", "GnosticSpear", "RingOfPain"),
            exit: ExitEwEx("Demiurges", "DivineSpark", "GnosticRant", "GnosticSpear"),
            hints: ScriptTimelineHint.DowntimeStart);
        EwExCondition(id + 0x3000u, 2.4f, "ScalesOfWisdom", () => encounter.Un3ScalesDistance > 0f, "", maxOverdue: 5f,
            enter: EnterEwEx("ScalesOfWisdom"));
        EwExCondition(id + 0x3001u, 8f, "ScalesOfWisdom", () => encounter.Un3ScalesNumCasts > 0, "Tilt 1");
        EwExCondition(id + 0x3002u, 5f, "ScalesOfWisdom", () => encounter.Un3ScalesNumCasts > 1, "Tilt 2");
        EwExCondition(id + 0x3003u, 4.5f, "ScalesOfWisdom", () => encounter.Un3ScalesRaidwideDone, "Raidwide",
            exit: ExitEwEx("ScalesOfWisdom"), hints: ScriptTimelineHint.Raidwide);
        EwExTargetable(id + 0x4000u, true, 5.5f, "Boss reappears", exit: ExitEwEx("RingOfPain"));
    }

    private void Un3Proximity(uint id, float delay)
    {
        EwExCast(id, 32155u, delay, 2.7f);
        EwExRawCondition(id + 0x10u, 1f, "Proximity baits", () => encounter.Casts.Any(c => c.Rule.Component == "QuasarProximity1"),
            enter: EnterEwEx("QuasarProximity1", "QuasarProximity2"));
        EwExRawCondition(id + 0x11u, 5f, "Proximity resolve", () => !encounter.Casts.Any(c => c.Rule.Component == "QuasarProximity1"),
            exit: ExitEwEx("QuasarProximity1", "QuasarProximity2"));
    }

    private void Un3Quasar(uint id, float delay)
    {
        EwExCast(id, 32155u, delay, 2.7f);
        EwExCondition(id + 0x10u, 1f, "Quasar", () => encounter.Un3QuasarWeightSum > 0, enter: EnterEwEx("Quasar"));
        EwExCondition(id + 0x20u, 7.8f, "Quasar", () => encounter.Un3QuasarNumCasts > 0, "Tilt", exit: ExitEwEx("Quasar"));
    }

    private void Un3QuasarOnrush(uint id, float delay)
    {
        EwExCast(id, 32161u, delay, 3f);
        EwExTargetable(id + 0x10u, false, 0.9f, "Boss disappear");
        EwExCondition(id + 0x20u, 0.1f, "Quasar", () => encounter.Un3QuasarWeightSum > 0, enter: EnterEwEx("Quasar"));
        EwExCast(id + 0x30u, 32187u, 3.2f, 3f, "Half room aoe", enter: EnterEwEx("Onrush"), exit: ExitEwEx("Onrush"));
        EwExCondition(id + 0x40u, 1.6f, "Quasar", () => encounter.Un3QuasarNumCasts > 0, "Tilt", exit: ExitEwEx("Quasar"));
        EwExTargetable(id + 0x50u, true, 3.6f, "Boss reappear");
    }

    private void Un3QuasarLightDew(uint id, float delay)
    {
        EwExCast(id, 32155u, delay, 2.7f);
        EwExCondition(id + 0x10u, 1f, "Quasar", () => encounter.Un3QuasarWeightSum > 0, enter: EnterEwEx("Quasar"));
        EwExCondition(id + 0x20u, 7.8f, "Quasar", () => encounter.Un3QuasarNumCasts > 0, "Tilt", exit: ExitEwEx("Quasar"));
        UnActorCast(id + 0x30u, 0x3E16u, 32185u, 0.5f, 2f, false, "Line",
            enter: EnterEwEx("LightDewShort"), exit: ExitEwEx("LightDewShort"));
    }

    private void Un3QuasarOnrushLightDew(uint id, float delay)
    {
        EwExCast(id, 32161u, delay, 3f);
        EwExTargetable(id + 0x10u, false, 0.9f, "Boss disappear");
        EwExCondition(id + 0x20u, 0f, "Quasar", () => encounter.Un3QuasarWeightSum > 0, enter: EnterEwEx("Quasar"));
        UnActorCastStart(id + 0x30u, 0x3E16u, 32186u, 3.3f);
        EwExCastStart(id + 0x31u, 32187u, 3f, enter: EnterEwEx("LightDewLong"));
        EwExCondition(id + 0x40u, 1.5f, "Quasar", () => encounter.Un3QuasarNumCasts > 0, "Tilt",
            enter: EnterEwEx("Onrush"), exit: ExitEwEx("Quasar"));
        EwExCastEnd(id + 0x42u, 1.5f, "Half room aoe", exit: ExitEwEx("Onrush"));
        UnActorCastEnd(id + 0x43u, 0x3E16u, 1f, false, "Line", exit: ExitEwEx("LightDewLong"));
        EwExTargetable(id + 0x50u, true, 4.2f, "Boss reappear");
    }

    private void Un3PairsCintamani(uint id, float delay)
    {
        EwExCondition(id, delay, "Pairs", () => encounter.Un3PairsActive, enter: EnterEwEx("Pairs"));
        EwExCondition(id + 1u, 5f, "Pairs", () => !encounter.Un3PairsActive, "Color pairs", exit: ExitEwEx("Pairs"));
        Un3Cintamani(id + 0x100u, 0.2f, false);
    }

    private void Un3PairsGnosis(uint id, float delay)
    {
        EwExCondition(id, delay, "Pairs", () => encounter.Un3PairsActive, enter: EnterEwEx("Pairs"));
        EwExCondition(id + 1u, 5f, "Pairs", () => !encounter.Un3PairsActive, "Color pairs", exit: ExitEwEx("Pairs"));
        Un3Gnosis(id + 0x100u, 1.3f);
    }

    private void Un3PairsQuasar(uint id, float delay)
    {
        EwExCondition(id, delay, "Pairs", () => encounter.Un3PairsActive, enter: EnterEwEx("Pairs"));
        EwExCast(id + 0x10u, 32155u, 1.1f, 2.7f);
        EwExCondition(id + 0x20u, 1f, "Quasar", () => encounter.Un3QuasarWeightSum > 0, enter: EnterEwEx("Quasar"));
        EwExCondition(id + 0x21u, 0.2f, "Pairs", () => !encounter.Un3PairsActive, "Color pairs", exit: ExitEwEx("Pairs"));
        EwExCondition(id + 0x30u, 7.6f, "Quasar", () => encounter.Un3QuasarNumCasts > 0, "Tilt", exit: ExitEwEx("Quasar"));
    }

    private void Un3ExecuteProximityArmsOfWisdomPairs(uint id, float delay)
    {
        Un3ThunderCone(id, delay);
        Un3Aero(id + 0x1000u, 3.1f);
        Un3Proximity(id + 0x2000u, 3.2f);
        Un3ArmsOfWisdom(id + 0x3000u, 2.5f);
        EwExCondition(id + 0x4000u, 7.1f, "Pairs", () => encounter.Un3PairsActive, enter: EnterEwEx("Pairs"));
        EwExCastStart(id + 0x4001u, 32164u, 2.1f);
        EwExCondition(id + 0x4002u, 2.9f, "Pairs", () => !encounter.Un3PairsActive, "Color pairs",
            enter: EnterEwEx("ExecuteDonut", "ExecuteAero", "ExecuteCone"), exit: ExitEwEx("Pairs"));
        EwExCastEnd(id + 0x4003u, 2.1f, "Repeat by copies",
            exit: ExitEwEx("ExecuteDonut", "ExecuteAero", "ExecuteCone"));
    }

    // ========================== Un4Zurvan ==========================
    private void BuildUn4Zurvan()
    {
        switch (encounter.EndwalkerExtremePhase)
        {
            case 0: Un4Phase1(0u); break;
            case 1: Un4Phase2(0u); break;
            case 2: Un4Phase3(0u); break;
            default: Un4Phase4(0u); break;
        }
    }

    private void Un4Phase1(uint id)
    {
        Un4Phase1Platforms(id, 9.2f);
        Un4Phase2EarlyWaveCannon(id + 0x10000u, 9f);
    }

    private void Un4Phase2(uint id)
    {
        Un4Phase2EarlySoar(id, 6.2f);
        Un4Phase2EarlySoar(id + 0x100000u, 6.2f);
    }

    private void Un4Phase3(uint id)
    {
        Un4MetalCutter(id, 7.3f);
        Un4MetalCutter(id + 0x10000u, 4.1f);
        Un4MetalCutter(id + 0x20000u, 4.1f);
        Un4Phase2Icy(id + 0x30000u, 3.3f);
        Un4Phase2Adds(id + 0x40000u, 6.8f);
    }

    private void Un4Phase4(uint id)
    {
        UnActorTargetable(id, 0x3F67u, true, 27.9f, "Reappear");
        Un4Phase2BrokenSeals(id + 0x100000u, 6.2f, 5);
        Un4Phase2BrokenSeals(id + 0x200000u, 6.2f, 7);
    }

    private void Un4Phase1Platforms(uint id, float delay)
    {
        EwExCondition(id, delay, "P1Platforms", () => encounter.Un4PlatformCount >= 1,
            enter: EnterEwEx("P1MetalCutter", "P1Platforms"));
        UnActorCastStart(id + 0x10u, 0x3F66u, 34135u, 3.2f);
        EwExCondition(id + 0x20u, 1.8f, "P1Platforms", () => encounter.EwExCount("P1Platforms") >= 1, "Platform E",
            enter: EnterEwEx("P1FlareStar"));
        UnActorCastEnd(id + 0x30u, 0x3F66u, 1.2f, true);
        EwExCondition(id + 0x40u, 0.6f, "P1FlareStar", () => encounter.EwExCount("P1FlareStar") > 0, "Puddles",
            exit: ExitEwEx("P1FlareStar"));
        EwExCondition(id + 0x100u, 4.5f, "P1Platforms", () => encounter.Un4PlatformCount >= 2);
        EwExCondition(id + 0x110u, 5f, "P1Platforms", () => encounter.EwExCount("P1Platforms") >= 2, "Platform N");
        EwExCondition(id + 0x200u, 5.2f, "P1Platforms", () => encounter.Un4PlatformCount >= 3,
            exit: ExitEwEx("P1MetalCutter"));
        UnActorCast(id + 0x210u, 0x3F66u, 34135u, 0.1f, 3f, true, enter: EnterEwEx("P1FlareStar"));
        EwExCondition(id + 0x220u, 0.6f, "P1FlareStar", () => encounter.EwExCount("P1FlareStar") > 0, "Puddles",
            exit: ExitEwEx("P1FlareStar"));
        EwExCondition(id + 0x230u, 1.3f, "P1Platforms", () => encounter.EwExCount("P1Platforms") >= 3, "Platform W");
        EwExCondition(id + 0x300u, 3.6f, "P1Purge", () => encounter.EwExCount("P1Purge") > 0, "Raidwide",
            enter: EnterEwEx("P1Purge"), exit: ExitEwEx("P1Purge"), hints: ScriptTimelineHint.Raidwide);
        UnActorTargetable(id + 0x310u, 0x3F66u, false, 9f, "Disappear",
            exit: ExitEwEx("P1Platforms"), hints: ScriptTimelineHint.DowntimeStart);
    }

    private void Un4Phase2EarlyWaveCannon(uint id, float delay)
    {
        UnActorTargetable(id, 0x3F67u, true, delay, "Reappear", hints: ScriptTimelineHint.DowntimeEnd);
        Add(id + 0x100u, 3.2f, "??? (until 89%)", () => false, enter: EnterEwEx("P2MetalCutter"));
    }

    private void Un4Phase2EarlySoar(uint id, float delay)
    {
        Un4MetalCutter(id, delay);
        Un4MetalCutter(id + 0x10000u, 5.1f);
        Un4Soar(id + 0x20000u, 5.1f);
        Un4MetalCutter(id + 0x30000u, 3.1f);
        Un4MetalCutter(id + 0x40000u, 5.1f);
        Un4DemonsClaw(id + 0x50000u, 5.2f);
    }

    private void Un4Phase2Icy(uint id, float delay)
    {
        UnActorCastStart(id, 0x3F67u, 34146u, delay, enter: EnterEwEx("P2IcyVoidzone"));
        UnActorCastEnd(id + 1u, 0x3F67u, 5f, true, "Frontal cone",
            enter: EnterEwEx("P2BitingHalberd"), exit: ExitEwEx("P2BitingHalberd"));
        Un4SouthernCross(id + 0x100u, 3.2f);
        UnActorCastStartMulti(id + 0x200u, 0x3F67u, [34146u, 34147u, 34148u], 6.8f, true,
            enter: EnterEwEx("P2SouthernCrossVoidzone", "P2MetalCutter"), exit: ExitEwEx("P2MetalCutter"));
        UnActorCastEnd(id + 0x201u, 0x3F67u, 5f, true, "Cone/in/out",
            enter: EnterEwEx("P2BitingHalberd", "P2TailEnd", "P2Ciclicle"),
            exit: ExitEwEx("P2SouthernCrossVoidzone", "P2BitingHalberd", "P2TailEnd", "P2Ciclicle"));
        UnActorTargetable(id + 0x300u, 0x3F67u, false, 3.2f, "Disappear",
            exit: ExitEwEx("P2IcyVoidzone"));
    }

    private void Un4Phase2Adds(uint id, float delay)
    {
        EwExCondition(id, delay, "P2ExecratedWill", () => encounter.Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x3F69u),
            "Add wave 1", enter: EnterEwEx("P2ExecratedWill"));
        Add(id + 0x100u, 100f, "Wave 1: tank+aoe N; wave 2: tank W, caster E, gaze S; wave 3: tank S, aoe E, caster E, gaze N",
            () => false, enter: EnterEwEx("P2ExecratedWit", "P2ExecratedWile", "P2ExecratedThew", "P2Comet", "P2MeracydianFear"));
    }

    private void Un4Phase2BrokenSeals(uint id, float delay, int firstTyrfings)
    {
        Un4BrokenSeal(id, delay, firstTyrfings);
        Un4MetalCutter(id + 0x10000u, 6.2f);
        Un4BrokenSeal(id + 0x20000u, 5.1f, firstTyrfings + 1);
        Un4MetalCutter(id + 0x30000u, 6.2f);
        Un4Soar(id + 0x40000u, 5.1f);
        Un4DemonsClaw(id + 0x50000u, 3.1f);
    }

    private void Un4MetalCutter(uint id, float delay, Action? extraEnter = null)
        => EwExCondition(id, delay, "P2MetalCutter", () => encounter.EwExCount("P2MetalCutter") > 0, "Cleave",
            enter: CombineEwEx(EnterEwEx("P2MetalCutter"), extraEnter), exit: ExitEwEx("P2MetalCutter"),
            hints: ScriptTimelineHint.Tankbuster);

    private void Un4Soar(uint id, float delay)
    {
        UnActorCastStart(id, 0x3F67u, 34174u, delay);
        UnActorCastEnd(id + 1u, 0x3F67u, 5f, true, "Soar", enter: EnterEwEx("P2SoarTwinSpirit"));
        UnActorTargetable(id + 0x10u, 0x3F67u, false, 0.2f);
        EwExCondition(id + 0x20u, 9f, "P2SoarTwinSpirit", () => encounter.EwExCount("P2SoarTwinSpirit") > 0, "Charges",
            enter: EnterEwEx("P2SoarFlamingHalberd", "P2SoarDemonicDiveCoolFlame"), exit: ExitEwEx("P2SoarTwinSpirit"));
        EwExCondition(id + 0x21u, 0.1f, "P2SoarFlamingHalberd", () => !encounter.Un4FlamingHalberdActive, "",
            exit: ExitEwEx("P2SoarFlamingHalberd"));
        EwExCondition(id + 0x30u, 5.1f, "P2SoarDemonicDiveCoolFlame", () => encounter.Un4SoarStackCount == 0, "Stack",
            enter: EnterEwEx("P2SoarFlamingHalberdVoidzone"));
        EwExCondition(id + 0x31u, 0.9f, "P2SoarDemonicDiveCoolFlame", () => !encounter.Un4SoarDiveActive, "Spread",
            exit: ExitEwEx("P2SoarDemonicDiveCoolFlame"));
        UnActorTargetable(id + 0x40u, 0x3F67u, true, 2.2f, "Reappear",
            exit: ExitEwEx("P2SoarFlamingHalberdVoidzone"));
    }

    private void Un4DemonsClaw(uint id, float delay)
    {
        UnActorCastStart(id, 0x3F67u, 34170u, delay);
        UnActorCastEnd(id + 1u, 0x3F67u, 3f, true, "Knockback tankbuster",
            enter: EnterEwEx("P2DemonsClawKnockback", "P2DemonsClawWaveCannon"),
            exit: ExitEwEx("P2DemonsClawKnockback"));
        EwExCondition(id + 0x10u, 2.1f, "P2DemonsClawWaveCannon", () => encounter.Un4ClawWildReady, "",
            hints: ScriptTimelineHint.BossCastStart);
        UnActorCastEnd(id + 0x11u, 0x3F67u, 5f, true, "Shared aoe",
            exit: ExitEwEx("P2DemonsClawWaveCannon"));
    }

    private void Un4SouthernCross(uint id, float delay)
    {
        UnActorCast(id, 0x3F67u, 34149u, delay, 3f, true, "Puddles bait");
        EwExCondition(id + 0x10u, 3.6f, "P2SouthernCross", () => encounter.EwExCount("P2SouthernCross") > 0, "Puddles resolve",
            enter: EnterEwEx("P2SouthernCross"), exit: ExitEwEx("P2SouthernCross"));
    }

    private void Un4BrokenSeal(uint id, float delay, int tyrfings)
    {
        EwExCondition(id, delay, "P2BrokenSeal", () => encounter.Un4BrokenSealAssigned > 0, "",
            enter: EnterEwEx("P2BrokenSeal"));
        UnActorCast(id + 0x100u, 0x3F67u, 34172u, 3f, 5f, true, "Wave cannon",
            enter: EnterEwEx("P2WaveCannon"), exit: ExitEwEx("P2WaveCannon"));
        UnActorCast(id + 0x200u, 0x3F67u, 34166u, 4.4f, 3f, true, $"Multi tankbuster ({tyrfings})",
            hints: ScriptTimelineHint.Tankbuster);
        EwExCondition(id + 0x210u, tyrfings * 1f + 0.3f, "P2TyrfingFire", () => encounter.EwExCount("P2TyrfingFire") > 0,
            "AOE tankbuster", maxOverdue: 10f, enter: EnterEwEx("P2TyrfingFire"), exit: ExitEwEx("P2TyrfingFire"),
            hints: ScriptTimelineHint.Tankbuster);
        Un4SouthernCross(id + 0x300u, 3.2f);
        Un4MetalCutter(id + 0x400u, 1.6f, extraEnter: EnterEwEx("P2SouthernCrossVoidzone"));
        UnActorCast(id + 0x500u, 0x3F67u, 34173u, 6.2f, 3f, true, exit: ExitEwEx("P2SouthernCrossVoidzone"));
        UnActorCastStartMulti(id + 0x510u, 0x3F67u, [34146u, 34147u, 34148u], 10.5f, true);
        EwExCondition(id + 0x520u, 1.2f, "P2BrokenSeal", () => encounter.Un4BrokenSealCasts > 0, "Towers", maxOverdue: 2f,
            enter: EnterEwEx("P2BitingHalberd", "P2TailEnd", "P2Ciclicle"), exit: ExitEwEx("P2BrokenSeal"));
        UnActorCastEnd(id + 0x530u, 0x3F67u, 3.8f, true, "Cone/in/out",
            exit: ExitEwEx("P2BitingHalberd", "P2TailEnd", "P2Ciclicle"));
    }
}
