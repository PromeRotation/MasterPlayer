using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void EwSavCast(uint id, uint aid, float delay, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Start(id, delay, [aid]);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void EwSavCastStart(uint id, uint aid, float delay, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, delay, name, () => encounter.Primary?.Actor.Cast != null, actions: [aid], enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastStart);
    }

    private void EwSavCastStartMulti(uint id, uint[] aids, float delay, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, delay, name, () => encounter.Primary?.Actor.Cast != null, actions: aids, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastStart);
    }

    private void EwSavCastEnd(uint id, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Add(id, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void EwSavCastMulti(uint id, uint[] aids, float delay, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
    {
        Start(id, delay, aids);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void EwSavCond(uint id, float expected, string name, Func<bool> ready,
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None, float maxOverdue = 1f)
    {
        Add(id, expected, name, ready, true, enter: enter, exit: exit, hints: hints, maxOverdue: maxOverdue);
    }

    private Action EnterEwSav(params string[] rules) => () =>
    {
        foreach (var r in rules) encounter.ActivateEndwalkerSavageRule(r);
    };

    private Action ExitEwSav(params string[] rules) => () =>
    {
        foreach (var r in rules) encounter.DeactivateEndwalkerSavageRule(r);
    };

    private static Action CombineEwSav(params Action?[] actions) => () =>
    {
        foreach (var a in actions) a?.Invoke();
    };

    // =========================================================================
    // P1S Erichthonios
    // =========================================================================
    private void BuildP1SErichthonios()
    {
        P1SHeavyHand(0u, 8.2f);
        P1SAetherialShackles(0x010000u, 6f, false);
        P1SGaolerFlail(0x020000u, 4.6f);
        P1SKnockback(0x030000u, 5.7f);
        P1SGaolerFlail(0x040000u, 3.3f);
        P1SWarderWrath(0x050000u, 5.6f);
        P1SIntemperancePhase(0x060000u, 11.2f, true);
        P1SKnockback(0x070000u, 5.4f);

        P1SShiningCells(0x100000u, 9.3f);
        P1SAetherflail(0x110000u, 8f);
        P1SKnockback(0x120000u, 7.7f);
        P1SAetherflail(0x130000u, 3f);
        P1SShacklesOfTime(0x140000u, 4.6f, false);
        P1SSlamShut(0x150000u, 1.6f);

        P1SFourfoldShackles(0x200000u, 12.8f);
        P1SWarderWrath(0x210000u, 5.4f);
        P1SIntemperancePhase(0x220000u, 11.2f, false);
        P1SWarderWrath(0x230000u, 3.7f);

        P1SShiningCells(0x300000u, 11.2f);
        EwSavCastStartMulti(0x310000u, [26149u, 26140u], 6.2f, "Shackles+Aetherchains -or- ShacklesOfTime+Knockback",
            exit: () =>
            {
                var fork1 = encounter.Primary?.Actor.Cast?.ActionId == 26149u;
                steps.RemoveRange(index + 1, steps.Count - (index + 1));
                if (fork1) P1SFork1(0x310001u);
                else P1SFork2(0x310002u);
            });
        Add(0xFF0000u, 1000f, "???", () => false);

        void P1SCastMaybeOmitStart(uint id, uint aid, float delay, float castTime, string name, Action? enter = null)
        {
            if (delay > 0f) EwSavCast(id, aid, delay, castTime, name, enter: enter);
            else EwSavCastEnd(id, castTime, name, enter: enter);
        }

        void P1SHeavyHand(uint id, float delay)
            => EwSavCast(id, 26153u, delay, 5f, "Tankbuster", hints: ScriptTimelineHint.Tankbuster);

        void P1SWarderWrath(uint id, float delay)
            => EwSavCast(id, 26154u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void P1SAetherchain(uint id, float delay)
            => EwSavCast(id, 26137u, delay, 5f, "Aetherchain", enter: EnterEwSav("AetherExplosion"), exit: ExitEwSav("AetherExplosion"));

        void P1SAetherialShackles(uint id, float delay, bool withAetherchains)
        {
            P1SCastMaybeOmitStart(id, 26149u, delay, 3f, "Shackles", enter: EnterEwSav("Shackles"));
            if (withAetherchains)
            {
                P1SAetherchain(id + 0x1000u, 6.1f);
                P1SAetherchain(id + 0x1100u, 3.2f);
            }
            else
            {
                P1SWarderWrath(id + 0x1000u, 4.1f);
            }
            EwSavCond(id + 0x2000u, withAetherchains ? 0f : 9.7f, "Shackles resolve",
                () => encounter.p1sShacklesExpiredDebuffs >= 2, exit: ExitEwSav("Shackles"));
        }

        void P1SFourfoldShackles(uint id, float delay)
        {
            EwSavCast(id, 26150u, delay, 3f, "FourShackles", enter: EnterEwSav("Shackles"));
            EwSavCond(id + 0x10u, 8.9f, "Hit1", () => encounter.p1sShacklesExpiredDebuffs >= 2, maxOverdue: 3f);
            EwSavCond(id + 0x20u, 5f, "Hit2", () => encounter.p1sShacklesExpiredDebuffs >= 4);
            EwSavCond(id + 0x30u, 5f, "Hit3", () => encounter.p1sShacklesExpiredDebuffs >= 6);
            EwSavCond(id + 0x40u, 5f, "Hit4", () => encounter.p1sShacklesExpiredDebuffs >= 8, exit: ExitEwSav("Shackles"));
        }

        void P1SShacklesOfTime(uint id, float delay, bool withKnockback)
        {
            P1SCastMaybeOmitStart(id, 26140u, delay, 4f, "ShacklesOfTime", enter: EnterEwSav("AetherExplosion"));
            if (withKnockback)
                P1SKnockback(id + 0x1000u, 2.2f);
            else
                P1SHeavyHand(id + 0x1000u, 5.2f);
            EwSavCond(id + 0x2000u, withKnockback ? 3.4f : 4.7f, "Shackles resolve",
                () => encounter.p1sSotActor == null, exit: ExitEwSav("AetherExplosion"));
        }

        void P1SGaolerFlail(uint id, float delay)
        {
            EwSavCastStartMulti(id, [26102u, 26103u, 26104u, 26105u, 26106u, 26107u], delay);
            EwSavCastEnd(id + 1u, 11.5f, "", enter: EnterEwSav("Flails"));
            EwSavCond(id + 2u, 3.6f, "Flails", () => encounter.p1sFlailsNumCasts == 2, exit: ExitEwSav("Flails"));
        }

        void P1SAetherflail(uint id, float delay)
        {
            EwSavCastStartMulti(id, [26114u, 26115u, 26116u, 26117u, 26118u, 26119u], delay);
            EwSavCastEnd(id + 1u, 11.5f, "", enter: EnterEwSav("Flails", "AetherExplosion"));
            EwSavCond(id + 2u, 3.6f, "Aetherflail", () => encounter.p1sFlailsNumCasts == 2, exit: ExitEwSav("Flails", "AetherExplosion"));
        }

        void P1SKnockback(uint id, float delay)
        {
            EwSavCastStartMulti(id, [26126u, 26127u], delay);
            EwSavCastEnd(id + 1u, 5f, "Knockback", enter: EnterEwSav("Knockback"), hints: ScriptTimelineHint.Tankbuster);
            EwSavCond(id + 2u, 4.3f, "Explode", () => encounter.p1sKbDone, exit: ExitEwSav("Knockback"));
        }

        void P1SIntemperancePhase(uint id, float delay, bool withWraths)
        {
            EwSavCast(id, 26142u, delay, 2f, "Intemperance");
            EwSavCastStartMulti(id + 0x1000u, [26143u, 26144u], 5.9f, "", enter: EnterEwSav("Intemperance"));
            EwSavCastEnd(id + 0x1001u, 10f);
            EwSavCond(id + 0x2000u, 1.2f, "Cube1", () => encounter.p1sIntempExplosions > 0);
            if (withWraths)
            {
                P1SWarderWrath(id + 0x3000u, 1f);
                EwSavCond(id + 0x4000u, 5f, "Cube2", () => encounter.p1sIntempExplosions > 1);
                P1SWarderWrath(id + 0x5000u, 0.2f);
            }
            else
            {
                EwSavCastStartMulti(id + 0x3000u, [26102u, 26103u, 26104u, 26105u, 26106u, 26107u], 3f);
                EwSavCond(id + 0x4000u, 8f, "Cube2", () => encounter.p1sIntempExplosions > 1, enter: EnterEwSav("Flails"));
                EwSavCastEnd(id + 0x5000u, 3.5f);
                EwSavCond(id + 0x5001u, 3.6f, "Flails", () => encounter.p1sFlailsNumCasts == 2, exit: ExitEwSav("Flails"));
            }
            EwSavCond(id + 0x6000u, withWraths ? 5.8f : 3.9f, "Cube3", () => encounter.p1sIntempExplosions > 2,
                exit: ExitEwSav("Intemperance"));
        }

        void P1SShiningCells(uint id, float delay)
            => EwSavCast(id, 26134u, delay, 7f, "Cells",
                exit: () => encounter.SetP1SCellsArena(true), hints: ScriptTimelineHint.Raidwide);

        void P1SSlamShut(uint id, float delay)
            => EwSavCast(id, 26135u, delay, 7f, "SlamShut",
                exit: () => encounter.SetP1SCellsArena(false), hints: ScriptTimelineHint.Raidwide);

        void P1SFork1(uint id)
        {
            P1SAetherialShackles(id, 0f, true);
            P1SWarderWrath(id + 0x10000u, 5.2f);
            P1SShacklesOfTime(id + 0x20000u, 7.2f, true);
            P1SWarderWrath(id + 0x30000u, 5.9f);
            P1SForkMerge(id + 0x40000u, 9f);
        }

        void P1SFork2(uint id)
        {
            P1SShacklesOfTime(id, 0f, true);
            P1SWarderWrath(id + 0x10000u, 3.9f);
            P1SAetherialShackles(id + 0x20000u, 9f, true);
            P1SWarderWrath(id + 0x30000u, 7.2f);
            P1SForkMerge(id + 0x40000u, 8.8f);
        }

        void P1SForkMerge(uint id, float delay)
        {
            P1SAetherflail(id, delay);
            P1SAetherflail(id + 0x10000u, 2.7f);
            P1SAetherflail(id + 0x20000u, 2.7f);
            P1SWarderWrath(id + 0x30000u, 10.7f);
            P1SWarderWrath(id + 0x40000u, 4.2f);
            P1SWarderWrath(id + 0x50000u, 4.2f);
            EwSavCast(id + 0x60000u, 26136u, 8.2f, 12f, "Enrage");
        }
    }

    // =========================================================================
    // P2S Hippokampos
    // =========================================================================
    private void BuildP2SHippokampos()
    {
        P2SMurkyDepths(0u, 10.2f);
        P2SDoubledImpact(0x010000u, 5.2f);

        P2SSewageDeluge(0x100000u, 7.8f);
        P2SCataract(0x110000u, 15f);
        P2SCoherence(0x120000u, 8.1f);
        P2SMurkyDepths(0x130000u, 8.2f);
        P2SOminousBubblingShockwave(0x140000u, 3.7f);
        P2SAvariceCataract(0x150000u, 10.9f);

        P2SFlow1(0x200000u, 8.6f);
        P2SDoubledImpact(0x210000u, 8.2f);
        P2SMurkyDepths(0x220000u, 5.2f);

        P2SSewageDeluge(0x300000u, 11.7f);
        P2SShockwave(0x310000u, 9.6f);
        P2SKampeosHarma(0x320000u, 4.4f);
        P2SDoubledImpact(0x330000u, 10f);
        P2SMurkyDepths(0x340000u, 4.2f);
        P2SFlow2(0x350000u, 8.6f);
        P2SCataract(0x360000u, 0.7f);

        P2SAvariceDissociationCataract(0x400000u, 15.2f);
        P2SDissociationEruptionFloodCoherence(0x410000u, 9.8f);
        P2SDoubledImpact(0x420000u, 7.2f);
        P2SMurkyDepths(0x430000u, 3.2f);

        P2SSewageDeluge(0x500000u, 12.8f);
        P2SFlow3(0x510000u, 11.7f);
        P2SDissociationEruption(0x520000u, 6.9f);
        P2SOminousBubblingShockwave(0x530000u, 0.8f);
        P2SDoubledImpact(0x540000u, 5.4f);
        P2SMurkyDepths(0x550000u, 7.2f);
        P2SMurkyDepths(0x560000u, 6.2f);

        EwSavCast(0x600000u, 26676u, 5.3f, 10f, "Enrage");

        void P2SMurkyDepths(uint id, float delay)
            => EwSavCast(id, 26675u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void P2SDoubledImpact(uint id, float delay)
            => EwSavCast(id, 26674u, delay, 5f, "Shared Tankbuster",
                enter: EnterEwSav("DoubledImpact"), exit: ExitEwSav("DoubledImpact"), hints: ScriptTimelineHint.Tankbuster);

        void P2SSewageDeluge(uint id, float delay)
            => EwSavCast(id, 26640u, delay, 5f, "Deluge", hints: ScriptTimelineHint.Raidwide);

        void P2SCataract(uint id, float delay, Action? extraExit = null)
        {
            EwSavCastStartMulti(id, [26647u, 26648u], delay);
            EwSavCastEnd(id + 1u, 8f, "Cataract", enter: EnterEwSav("Cataract"), exit: CombineEwSav(ExitEwSav("Cataract"), extraExit));
        }

        void P2SCoherence(uint id, float delay, Action? extraExit = null)
        {
            EwSavCast(id, 26651u, delay, 12f, "", enter: EnterEwSav("Coherence"));
            EwSavCond(id + 2u, 3.2f, "Coherence", () => encounter.EwSavCount("Coherence") > 0,
                exit: CombineEwSav(ExitEwSav("Coherence"), extraExit), hints: ScriptTimelineHint.Raidwide);
        }

        void P2SShockwave(uint id, float delay)
            => EwSavCast(id, 26671u, delay, 8f, "Shockwave", hints: ScriptTimelineHint.Knockback);

        void P2SPredatoryAvarice(uint id, float delay)
            => EwSavCast(id, 26663u, delay, 4f, "Avarice", enter: EnterEwSav("PredatoryAvarice"));

        void P2SDissociation(uint id, float delay)
            => EwSavCast(id, 26668u, delay, 4f, "Dissociation", enter: EnterEwSav("Dissociation"));

        void P2STaintedFlood(uint id, float delay, Action? extraExit = null)
            => EwSavCast(id, 26679u, delay, 3f, "Flood", enter: EnterEwSav("TaintedFlood"), exit: extraExit);

        void P2SSewageEruption(uint id, float delay)
            => EwSavCast(id, 26672u, delay, 5f, "Eruption", enter: EnterEwSav("SewageEruption"));

        void P2SAvariceCataract(uint id, float delay)
        {
            P2SPredatoryAvarice(id, delay);
            P2SCataract(id + 0x1000u, 9.8f);
            EwSavCond(id + 0x2000u, 6.2f, "Avarice resolve", () => !encounter.P2SAvariceActive,
                exit: ExitEwSav("PredatoryAvarice"), hints: ScriptTimelineHint.Raidwide);
        }

        void P2SAvariceDissociationCataract(uint id, float delay)
        {
            P2SPredatoryAvarice(id, delay);
            P2SDissociation(id + 0x1000u, 2.4f);
            P2SCataract(id + 0x2000u, 10.1f, ExitEwSav("PredatoryAvarice", "Dissociation"));
        }

        void P2SDissociationEruptionFloodCoherence(uint id, float delay)
        {
            P2SDissociation(id, delay);
            P2SSewageEruption(id + 0x1000u, 8.2f);
            P2STaintedFlood(id + 0x2000u, 2.4f, ExitEwSav("Dissociation"));
            P2SCoherence(id + 0x3000u, 4.7f, ExitEwSav("SewageEruption", "TaintedFlood"));
        }

        void P2SDissociationEruption(uint id, float delay)
        {
            P2SDissociation(id, delay);
            P2SSewageEruption(id + 0x1000u, 8.3f);
            EwSavCond(id + 0x2000u, 7.6f, "Resolve",
                () => encounter.EwSavCount("SewageEruption") > 0 && encounter.Casts.All(c => c.Rule.Component != "SewageEruption"),
                exit: ExitEwSav("Dissociation", "SewageEruption"));
        }

        void P2SFlow1(uint id, float delay)
        {
            EwSavCast(id, 26654u, delay, 5f, "Flow 1", enter: EnterEwSav("ChannelingFlow"));
            EwSavCond(id + 0x1000u, 14f, "", () => encounter.p2sFlowStunned > 0, hints: ScriptTimelineHint.DowntimeStart);
            EwSavCond(id + 0x2000u, 3f, "Flow resolve", () => encounter.p2sFlowStunned == 0,
                exit: ExitEwSav("ChannelingFlow"), hints: ScriptTimelineHint.DowntimeEnd | ScriptTimelineHint.Raidwide);
        }

        void P2SFlow2(uint id, float delay)
        {
            EwSavCast(id, 28098u, delay, 5f, "Flow 2", enter: EnterEwSav("ChannelingFlow"));
            P2STaintedFlood(id + 0x1000u, 4.2f);
            EwSavCond(id + 0x2000u, 6.8f, "", () => encounter.p2sFlowStunned > 0);
            EwSavCond(id + 0x2001u, 0.3f, "", () => encounter.EwSavCount("TaintedFlood") > 0, exit: ExitEwSav("TaintedFlood"));
            EwSavCond(id + 0x2002u, 2.7f, "Hit 1", () => encounter.p2sFlowStunned == 0, hints: ScriptTimelineHint.Raidwide);
            P2STaintedFlood(id + 0x3000u, 2.6f);
            EwSavCond(id + 0x4000u, 6.4f, "", () => encounter.p2sFlowStunned > 0);
            EwSavCond(id + 0x4001u, 0.6f, "", () => encounter.EwSavCount("TaintedFlood") > 0, exit: ExitEwSav("TaintedFlood"));
            EwSavCond(id + 0x4002u, 2.4f, "Hit 2", () => encounter.p2sFlowStunned == 0,
                exit: ExitEwSav("ChannelingFlow"), hints: ScriptTimelineHint.Raidwide);
        }

        void P2SFlow3(uint id, float delay)
        {
            EwSavCast(id, 28098u, delay, 5f, "Flow 3", enter: EnterEwSav("ChannelingFlow"));
            P2SCoherence(id + 0x1000u, 5.5f);
            EwSavCond(id + 0x2000u, 8.3f, "", () => encounter.p2sFlowStunned > 0);
            EwSavCond(id + 0x3000u, 3f, "Flow resolve", () => encounter.p2sFlowStunned == 0, exit: ExitEwSav("ChannelingFlow"));
        }

        void P2SOminousBubblingShockwave(uint id, float delay)
        {
            EwSavCast(id, 26666u, delay, 3f, "TwoStacks", enter: EnterEwSav("OminousBubbling"));
            P2SShockwave(id + 0x1000u, 2.8f);
            EwSavCond(id + 0x2000u, 3.8f, "AOE resolve", () => encounter.EwSavCount("OminousBubbling") > 0,
                exit: ExitEwSav("OminousBubbling"), hints: ScriptTimelineHint.Raidwide);
        }

        void P2SKampeosHarma(uint id, float delay)
        {
            EwSavCastStart(id, 26659u, delay, "", enter: EnterEwSav("KampeosHarma"));
            EwSavCastEnd(id + 1u, 8.5f, "Harma");
            Add(id + 2u, 0f, "", () => encounter.Primary?.Actor.Targetable == false);
            Add(id + 3u, 7.4f, "Harma resolve", () => encounter.Primary?.Actor.Targetable == true, exit: ExitEwSav("KampeosHarma"));
        }
    }

    // =========================================================================
    // P3S Phoinix
    // =========================================================================
    private void BuildP3SPhoinix()
    {
        P3SScorchedExaltation(0u, 8.1f);
        P3SHeatOfCondemnation(0x010000u, 3.2f);
        P3SFireplumeCinderwing(0x020000u, 5.1f);
        P3SDarkenedFire(0x030000u, 8.2f);
        P3SHeatOfCondemnation(0x040000u, 6.6f);
        P3SScorchedExaltation(0x050000u, 2.1f);
        P3SDevouringBrandFireplumeBreezeCinderwing(0x060000u, 7.2f);
        P3SHeatOfCondemnation(0x070000u, 3.2f);

        P3SFlyAwayBirds(0x100000u, 2.1f);

        P3SDeadRebirth(0x200000u, 9.2f);
        P3SHeatOfCondemnation(0x210000u, 9.2f);
        P3SFledglingFlight(0x220000u, 7.1f);
        P3SGloryplumeMulti(0x230000u, 8f);
        P3SFountainOfFire(0x240000u, 12.1f);

        P3SScorchedExaltation(0x300000u, 2.1f);
        P3SScorchedExaltation(0x310000u, 2.1f);
        P3SHeatOfCondemnation(0x320000u, 5.2f);
        P3SFirestormsOfAsphodelos(0x330000u, 8.6f);
        P3SConesAshplume(0x340000u, 3.2f);
        P3SConesStorms(0x350000u, 2.1f);
        P3SDarkblazeTwister(0x360000u, 2.2f);
        P3SScorchedExaltation(0x370000u, 2.1f);
        P3SDeathToll(0x380000u, 7.2f);

        P3SGloryplumeSingle(0x400000u, 7.3f);
        P3SFlyAwayNoBirds(0x410000u, 3f);
        P3SDevouringBrandFireplumeBreezeCinderwing(0x420000u, 5.1f);
        P3SScorchedExaltation(0x430000u, 6.2f);
        P3SScorchedExaltation(0x440000u, 2.2f);
        EwSavCast(0x450000u, 27691u, 2.1f, 10f, "Enrage");

        void P3SScorchedExaltation(uint id, float delay)
            => EwSavCast(id, 26374u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void P3SDeadRebirth(uint id, float delay)
            => EwSavCast(id, 26340u, delay, 10f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void P3SFirestormsOfAsphodelos(uint id, float delay)
            => EwSavCast(id, 26352u, delay, 5f, "Raidwide",
                exit: EnterEwSav("FlamesOfAsphodelos", "TwisterVoidzone"), hints: ScriptTimelineHint.Raidwide);

        void P3SHeatOfCondemnation(uint id, float delay)
        {
            EwSavCast(id, 26368u, delay, 6f, "", enter: EnterEwSav("HeatOfCondemnation"));
            EwSavCond(id + 2u, 1.1f, "Tankbuster tethers", () => encounter.EwSavCount("HeatOfCondemnation") > 0,
                exit: ExitEwSav("HeatOfCondemnation"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P3SFireplume(uint id, float delay)
        {
            EwSavCastStartMulti(id, [26302u, 26304u], delay);
            EwSavCastEnd(id + 1u, 5f, "Fireplume", enter: EnterEwSav("Fireplume"));
        }

        void P3SAshplumeCast(uint id, float delay)
            => EwSavCastMulti(id, [26306u, 26308u], delay, 5f, "Stack/Spread", enter: EnterEwSav("Ashplume"));

        void P3SAshplumeResolve(uint id, float delay, Action? extraExit = null)
            => EwSavCond(id, delay, "Stack/Spread resolve", () => encounter.p3sAshplumeState == 3,
                exit: CombineEwSav(ExitEwSav("Ashplume"), extraExit), hints: ScriptTimelineHint.Raidwide);

        void P3SGloryplumeMulti(uint id, float delay)
        {
            EwSavCast(id, 26314u, delay, 5f, "Circles", enter: EnterEwSav("Ashplume"));
            EwSavCond(id + 0x10u, 13.2f, "Circles resolve", () => encounter.p3sAshplumeState == 3,
                enter: EnterEwSav("Fireplume"), exit: ExitEwSav("Fireplume", "Ashplume"), hints: ScriptTimelineHint.Raidwide);
        }

        void P3SGloryplumeSingle(uint id, float delay)
        {
            EwSavCast(id, 26310u, delay, 5f, "Circle", enter: EnterEwSav("Ashplume"));
            EwSavCond(id + 0x10u, 7.2f, "Circle resolves", () => encounter.p3sAshplumeState == 3,
                enter: EnterEwSav("Fireplume"), exit: ExitEwSav("Fireplume", "Ashplume"), hints: ScriptTimelineHint.Raidwide);
        }

        void P3SCinderwing(uint id, float delay, Action? extraEnterOnCastEnd = null, Action? extraExitOnCastEnd = null)
            => EwSavCastMulti(id, [26370u, 26371u], delay, 5f, "Side cleave",
                enter: CombineEwSav(extraEnterOnCastEnd, EnterEwSav("LeftCinderwing", "RightCinderwing")),
                exit: CombineEwSav(ExitEwSav("LeftCinderwing", "RightCinderwing"), extraExitOnCastEnd));

        void P3SFireplumeCinderwing(uint id, float delay)
        {
            P3SFireplume(id, delay);
            P3SCinderwing(id + 0x1000u, 5.7f, extraExitOnCastEnd: ExitEwSav("Fireplume"));
        }

        void P3SDevouringBrandFireplumeBreezeCinderwing(uint id, float delay)
        {
            EwSavCast(id, 26318u, delay, 3f, "Devouring Brand");
            P3SFireplume(id + 0x1000u, 2.1f);
            EwSavCastStart(id + 0x2000u, 26372u, 7.2f, "",
                enter: EnterEwSav("SearingBreeze", "DevouringBrand"), exit: ExitEwSav("Fireplume"));
            EwSavCastEnd(id + 0x2001u, 3f, "Baited AOEs");
            P3SCinderwing(id + 0x3000u, 3.2f,
                extraEnterOnCastEnd: ExitEwSav("DevouringBrand"),
                extraExitOnCastEnd: ExitEwSav("SearingBreeze"));
        }

        void P3SDarkenedFire(uint id, float delay)
        {
            EwSavCastStart(id, 26297u, delay);
            EwSavCastEnd(id + 0x1000u, 6f, "Darkened Fire phase",
                enter: EnterEwSav("DarkenedFire"), exit: ExitEwSav("DarkenedFire"));
            EwSavCastStart(id + 0x2000u, 26300u, 5.2f, "", enter: EnterEwSav("BrightenedFire"));
            EwSavCastEnd(id + 0x2001u, 5f, "Numbers", enter: EnterEwSav("DarkenedFireAdd"));
            EwSavCond(id + 0x3000u, 8.4f, "", () => encounter.EwSavCount("BrightenedFire") == 8,
                exit: ExitEwSav("BrightenedFire"));
            Add(id + 0x4000u, 6.6f, "Darkened Fire resolve", () => false, true,
                exit: ExitEwSav("DarkenedFireAdd"), maxOverdue: 0f);
        }

        void P3STrailOfCondemnation(uint id, float delay, Action? extraExit = null)
        {
            EwSavCastMulti(id, [26363u, 26364u], delay, 6f, "",
                enter: EnterEwSav("TrailOfCondemnationAOE", "TrailOfCondemnation"));
            EwSavCond(id + 2u, 1.5f, "Sides/Center AOE", () => encounter.p3sTrailDone,
                exit: CombineEwSav(ExitEwSav("TrailOfCondemnation", "TrailOfCondemnationAOE"), extraExit));
        }

        void P3SSmallBirdsPhase(uint id, float delay)
        {
            EwSavCond(id, delay, "Small birds", () => encounter.P3SActiveSmallBirdsCount() != 0,
                enter: EnterEwSav("SunBirdSmall"), hints: ScriptTimelineHint.DowntimeEnd, maxOverdue: 10000f);
            EwSavCond(id + 0x010u, 25f, "Small birds enrage", () => encounter.P3SActiveSmallBirdsCount() == 0,
                enter: EnterEwSav("SmallBirdDistance"), exit: ExitEwSav("SmallBirdDistance", "SunBirdSmall"),
                hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.DowntimeStart, maxOverdue: 10000f);
        }

        void P3SLargeBirdsPhase(uint id, float delay)
        {
            EwSavCond(id, delay, "Large birds", () => encounter.P3SActiveLargeBirdsCount() != 0,
                enter: EnterEwSav("SunBirdLarge"), hints: ScriptTimelineHint.DowntimeEnd, maxOverdue: 10000f);
            EwSavCond(id + 0x1000u, 18.2f, "", () => encounter.p3sSunBirdFinishedTethers >= 4 || encounter.P3SActiveLargeBirdsCount() == 0,
                enter: EnterEwSav("BirdTether"), exit: ExitEwSav("BirdTether"), maxOverdue: 10000f);
            EwSavCond(id + 0x2000u, 36.8f, "Large birds enrage", () => encounter.P3SActiveLargeBirdsCount() == 0,
                enter: EnterEwSav("LargeBirdDistance"), exit: ExitEwSav("LargeBirdDistance", "SunBirdLarge"),
                hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.DowntimeStart, maxOverdue: 10000f);
        }

        void P3SFlyAwayBirds(uint id, float delay)
        {
            P3SFireplume(id, delay);
            Add(id + 0x10000u, 4.6f, "Boss disappears", () => encounter.Primary?.Actor.Targetable == false,
                hints: ScriptTimelineHint.DowntimeStart);
            P3STrailOfCondemnation(id + 0x20000u, 3.8f, ExitEwSav("Fireplume"));
            P3SSmallBirdsPhase(id + 0x30000u, 7.3f);
            P3SLargeBirdsPhase(id + 0x40000u, 4.3f);
            Add(id + 0x50000u, 5.2f, "Boss reappears", () => encounter.Primary?.Actor.Targetable == true,
                hints: ScriptTimelineHint.DowntimeEnd);
        }

        void P3SFlyAwayNoBirds(uint id, float delay)
        {
            Add(id, delay, "Boss disappears", () => encounter.Primary?.Actor.Targetable == false,
                hints: ScriptTimelineHint.DowntimeStart);
            P3STrailOfCondemnation(id + 0x1000u, 3.8f);
            Add(id + 0x2000u, 3.1f, "Boss reappears", () => encounter.Primary?.Actor.Targetable == true,
                hints: ScriptTimelineHint.DowntimeEnd);
        }

        void P3SFledglingFlight(uint id, float delay)
        {
            EwSavCast(id, 26282u, delay, 3f, "", enter: EnterEwSav("FledglingFlight"));
            EwSavCond(id + 0x10u, 10.3f, "Eyes place", () => encounter.p3sFledglingPlacementDone);
            EwSavCond(id + 0x20u, 4f, "Eyes resolve", () => encounter.p3sFledglingCastsDone, exit: ExitEwSav("FledglingFlight"));
        }

        void P3SDeathToll(uint id, float delay)
        {
            EwSavCast(id, 26349u, delay, 6f, "Death Toll");
            EwSavCast(id + 0x1000u, 26282u, 3.2f, 3f, "Eyes", enter: EnterEwSav("FledglingFlight"));
            EwSavCast(id + 0x2000u, 26350u, 2.1f, 24f, "Life Agonies", exit: ExitEwSav("FledglingFlight"));
        }

        void P3SFountainOfFire(uint id, float delay)
        {
            EwSavCast(id, 26343u, delay, 6f, "Fountain of Fire");
            EwSavCast(id + 0x1000u, 26346u, 2.1f, 6f, "First birds");
            EwSavCond(id + 0x2000u, 16.1f, "Charges", () => encounter.p3sSunshadowCharged.Count == 6,
                enter: EnterEwSav("SunshadowTether"), exit: ExitEwSav("SunshadowTether"));
        }

        void P3SConesAshplume(uint id, float delay)
        {
            EwSavCast(id, 26353u, delay, 3f, "Cones");
            P3SAshplumeCast(id + 0x1000u, 2.1f);
            P3SAshplumeResolve(id + 0x2000u, 6.1f);
        }

        void P3SConesStorms(uint id, float delay)
        {
            EwSavCast(id, 26353u, delay, 3f, "Cones");
            EwSavCast(id + 0x1000u, 26357u, 10.2f, 8f, "Storms",
                enter: EnterEwSav("StormsOfAsphodelos"),
                exit: ExitEwSav("StormsOfAsphodelos", "FlamesOfAsphodelos"),
                hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.Tankbuster);
        }

        void P3SDarkblazeTwister(uint id, float delay)
        {
            EwSavCast(id, 26360u, delay, 4f, "Twister", enter: EnterEwSav("DarkTwister", "BurningTwister"));
            EwSavCast(id + 0x1000u, 26372u, 4.1f, 3f, "Searing Breeze", enter: EnterEwSav("SearingBreeze"));
            P3SAshplumeCast(id + 0x2000u, 4.1f);
            EwSavCond(id + 0x3000u, 2.8f, "Knockback", () => encounter.p3sDarkTwisters.Count == 0,
                enter: ExitEwSav("SearingBreeze"), exit: ExitEwSav("DarkTwister"), hints: ScriptTimelineHint.Knockback);
            EwSavCond(id + 0x4000u, 2f, "AOE", () => encounter.EwSavCount("BurningTwister") == 2,
                exit: ExitEwSav("BurningTwister"));
            P3SAshplumeResolve(id + 0x5000u, 2.3f, ExitEwSav("TwisterVoidzone"));
        }
    }

    private void BuildP4S1Hesperos()
    {
        P4S1Decollation(0u, 9.3f);
        P4S1BloodrakeBelone(0x010000u, 4.2f);
        P4S1Decollation(0x020000u, 3.4f);
        P4S1ElegantEvisceration(0x030000u, 4.2f);

        P4S1Pinax(0x100000u, 11.3f, true);
        P4S1ElegantEvisceration(0x110000u, 4.1f);

        P4S1VengefulElementalBelone(0x200000u, 4.2f);

        P4S1BeloneCoils(0x300000u, 8.2f);
        P4S1Decollation(0x310000u, 3.4f);
        P4S1ElegantEvisceration(0x320000u, 4.2f);

        P4S1Pinax(0x400000u, 11.3f, false);
        P4S1Decollation(0x410000u, 0f);
        P4S1Decollation(0x420000u, 4.2f);
        P4S1Decollation(0x430000u, 4.2f);
        Add(0x440000u, 10f, "Enrage", () => encounter.Primary?.Actor.Targetable == false);

        void P4S1Decollation(uint id, float delay)
            => EwSavCast(id, 27145u, delay, 5f, "AOE", hints: ScriptTimelineHint.Raidwide);

        void P4S1ElegantEvisceration(uint id, float delay)
        {
            EwSavCast(id, 27144u, delay, 5f, "Tankbuster", enter: EnterEwSav("ElegantEvisceration"), hints: ScriptTimelineHint.Tankbuster);
            EwSavCond(id + 2u, 3.2f, "Tankbuster", () => encounter.EwSavCount("ElegantEvisceration") > 0,
                exit: ExitEwSav("ElegantEvisceration"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P4S1InversiveChlamys(uint id, float delay, Action? extraExit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
        {
            EwSavCast(id, 27117u, delay, 7f);
            EwSavCond(id + 2u, 0.8f, "Chlamys", () => !encounter.P4S1ChlamysTethersActive, exit: extraExit, hints: hints);
        }

        void P4S1BloodrakeBelone(uint id, float delay)
        {
            EwSavCast(id, 27096u, delay, 4f, "Bloodrake 1", enter: EnterEwSav("InversiveChlamys"));
            EwSavCast(id + 0x1000u, 27116u, 3.2f, 4f);
            EwSavCast(id + 0x2000u, 27096u, 4.2f, 4f, "Bloodrake 2", enter: EnterEwSav("DirectorsBelone"));
            EwSavCastStart(id + 0x3000u, 27110u, 4.2f, hints: ScriptTimelineHint.PositioningStart);
            EwSavCastEnd(id + 0x3001u, 5f);
            P4S1InversiveChlamys(id + 0x4000u, 9.2f, ExitEwSav("InversiveChlamys", "DirectorsBelone"), ScriptTimelineHint.PositioningEnd);
        }

        void P4S1Pinax(uint id, float delay, bool keepScene)
        {
            EwSavCast(id, 27083u, delay, 4f, "Scene", enter: EnterEwSav("SettingTheScene"), hints: ScriptTimelineHint.PositioningStart);
            EwSavCastStart(id + 0x1000u, 27087u, 8.2f, enter: EnterEwSav("PinaxUptime"), exit: ExitEwSav("PinaxUptime"), hints: ScriptTimelineHint.PositioningEnd);
            EwSavCastEnd(id + 0x1001u, 5f, "Pinax", hints: ScriptTimelineHint.PositioningStart);
            EwSavCond(id + 0x2000u, 10.1f, "Corner1", () => encounter.p4s1PinaxNumFinished == 1, enter: EnterEwSav("Pinax"));
            EwSavCond(id + 0x3000u, 3f, "Corner2", () => encounter.p4s1PinaxNumFinished == 2, hints: ScriptTimelineHint.PositioningEnd);
            EwSavCastStartMulti(id + 0x4000u, [27133u, 27134u, 27135u, 27136u, 27138u, 27139u, 27140u, 27141u], 3.9f, hints: ScriptTimelineHint.PositioningStart);
            EwSavCond(id + 0x5000u, 6.1f, "Corner3", () => encounter.p4s1PinaxNumFinished == 3, enter: EnterEwSav("Shift"));
            EwSavCastEnd(id + 0x6000u, 1.9f, "Shift");
            EwSavCond(id + 0x7000u, 9.1f, "Pinax resolve", () => encounter.p4s1PinaxNumFinished == 4,
                exit: keepScene ? ExitEwSav("Pinax", "Shift") : ExitEwSav("SettingTheScene", "Pinax", "Shift"),
                hints: ScriptTimelineHint.PositioningEnd);
        }

        void P4S1VengefulElementalBelone(uint id, float delay)
        {
            EwSavCast(id, 27096u, delay, 4f, "Bloodrake 3",
                enter: EnterEwSav("ElementalBelone"), exit: ExitEwSav("SettingTheScene"), hints: ScriptTimelineHint.Raidwide);
            EwSavCast(id + 0x1000u, 27083u, 7.3f, 4f, "Scene",
                enter: EnterEwSav("SettingTheScene"), exit: () => encounter.p4s1ElementalVisible = true);
            EwSavCast(id + 0x2000u, 28194u, 8.2f, 4f, "Roles", enter: EnterEwSav("VengefulBelone"));
            EwSavCast(id + 0x3000u, 27122u, 4.2f, 4f);
            EwSavCast(id + 0x4000u, 27096u, 4.2f, 4f, "Bloodrake 4", hints: ScriptTimelineHint.Raidwide);
            EwSavCast(id + 0x5000u, 27097u, 4.2f, 5f, "Orbs", hints: ScriptTimelineHint.PositioningStart);
            EwSavCast(id + 0x6000u, 27124u, 9.2f, 5f, "Square explode",
                exit: ExitEwSav("SettingTheScene", "ElementalBelone", "VengefulBelone"), hints: ScriptTimelineHint.PositioningEnd);
        }

        void P4S1BeloneCoils(uint id, float delay)
        {
            EwSavCast(id, 27096u, delay, 4f, "Bloodrake 5", hints: ScriptTimelineHint.Raidwide);
            EwSavCast(id + 0x1000u, 27101u, 3.2f, 4f, "Coils 1",
                enter: EnterEwSav("BeloneCoils", "InversiveChlamys"), hints: ScriptTimelineHint.PositioningStart);
            P4S1InversiveChlamys(id + 0x2000u, 3.2f, hints: ScriptTimelineHint.PositioningEnd);
            EwSavCast(id + 0x3000u, 27116u, 2.4f, 4f);
            EwSavCast(id + 0x4000u, 27096u, 4.2f, 4f, "Bloodrake 6", hints: ScriptTimelineHint.Raidwide);
            EwSavCast(id + 0x5000u, 27101u, 4.2f, 4f, "Coils 2",
                enter: EnterEwSav("DirectorsBelone"), hints: ScriptTimelineHint.PositioningStart);
            EwSavCast(id + 0x6000u, 27110u, 9.2f, 5f);
            P4S1InversiveChlamys(id + 0x7000u, 9.2f,
                ExitEwSav("BeloneCoils", "InversiveChlamys", "DirectorsBelone"), ScriptTimelineHint.PositioningEnd);
        }
    }

    private void BuildP4S2Hesperos()
    {
        P4S2SearingStream(0u, 10.1f);
        P4S2AkanthaiAct1(0x010000u, 10.2f);
        P4S2FarNearSight(0x020000u, 1f);

        P4S2AkanthaiAct2(0x100000u, 7.1f);

        P4S2AkanthaiAct3(0x200000u, 8.2f);
        P4S2FarNearSight(0x210000u, 4.1f);
        P4S2HeartStake(0x220000u, 9.2f);

        P4S2AkanthaiAct4(0x300000u, 4.2f);
        P4S2SearingStream(0x310000u, 9.3f);

        P4S2AkanthaiAct5(0x400000u, 4.2f);
        P4S2SearingStream(0x410000u, 7.2f);
        P4S2DemigodDouble(0x420000u, 4.2f);

        P4S2AkanthaiAct6(0x500000u, 8.2f);
        EwSavCast(0x510000u, 27191u, 4.8f, 10f, "Enrage");

        void P4S2SearingStream(uint id, float delay, Action? extraExit = null, ScriptTimelineHint extraHints = ScriptTimelineHint.None)
            => EwSavCast(id, 27181u, delay, 5f, "AOE", exit: extraExit, hints: ScriptTimelineHint.Raidwide | extraHints);

        void P4S2UltimateImpulse(uint id, float delay, Action? extraExit = null, ScriptTimelineHint extraHints = ScriptTimelineHint.None)
            => EwSavCast(id, 27180u, delay, 7f, "AOE", exit: extraExit, hints: ScriptTimelineHint.Raidwide | extraHints);

        void P4S2FarNearSight(uint id, float delay, Action? extraExit = null)
        {
            EwSavCastStartMulti(id, [27174u, 27175u], delay, hints: ScriptTimelineHint.PositioningStart);
            EwSavCastEnd(id + 1u, 5f, enter: EnterEwSav("NearFarSight"));
            EwSavCond(id + 2u, 1.1f, "Far/nearsight", () => encounter.p4s2NearFarState == 2,
                exit: CombineEwSav(ExitEwSav("NearFarSight"), extraExit),
                hints: ScriptTimelineHint.Tankbuster | ScriptTimelineHint.PositioningEnd);
        }

        void P4S2DemigodDouble(uint id, float delay)
            => EwSavCast(id, 28280u, delay, 5f, "Shared Tankbuster",
                enter: EnterEwSav("DemigodDouble"), exit: ExitEwSav("DemigodDouble"), hints: ScriptTimelineHint.Tankbuster);

        void P4S2HeartStake(uint id, float delay)
        {
            EwSavCast(id, 27179u, delay, 5f, "Tankbuster", enter: EnterEwSav("HeartStake"), hints: ScriptTimelineHint.Tankbuster);
            EwSavCond(id + 2u, 3.1f, "Tankbuster", () => encounter.EwSavCount("HeartStake") > 0,
                exit: ExitEwSav("HeartStake"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P4S2HellSting(uint id, float delay)
        {
            EwSavCast(id, 27166u, delay, 2.4f, enter: EnterEwSav("HellsSting"));
            EwSavCond(id + 0x10u, 0.6f, "Cone", () => encounter.EwSavCount("HellsSting") > 0);
            EwSavCond(id + 0x20u, 3.1f, "Cone", () => encounter.EwSavCount("HellsSting") > 8, exit: ExitEwSav("HellsSting"));
        }

        void P4S2AkanthaiAct1(uint id, float delay)
        {
            EwSavCast(id, 27148u, delay, 5f, "Act1");
            P4S2SearingStream(id + 0x1000u, 4.2f);
            EwSavCast(id + 0x2000u, 27183u, 6.2f, 8f, "Wreath1",
                enter: EnterEwSav("WreathOfThorns1"), hints: ScriptTimelineHint.PositioningStart);
            EwSavCond(id + 0x3000u, 3f, "AOE 1", () => encounter.p4s2Wreath1State != 0);
            EwSavCond(id + 0x4000u, 3f, "Towers", () => encounter.p4s2Wreath1State != 1);
            EwSavCond(id + 0x5000u, 3f, "AOE 2", () => encounter.p4s2Wreath1State != 2,
                exit: ExitEwSav("WreathOfThorns1"), hints: ScriptTimelineHint.PositioningEnd);
        }

        void P4S2AkanthaiAct2(uint id, float delay)
        {
            EwSavCast(id, 28340u, delay, 5f, "Act2");
            P4S2DemigodDouble(id + 0x1000u, 4.2f);
            EwSavCast(id + 0x2000u, 27184u, 4.2f, 6f, "Wreath2",
                enter: EnterEwSav("WreathOfThorns2"), hints: ScriptTimelineHint.PositioningStart);
            EwSavCast(id + 0x3000u, 27177u, 3.2f, 5f, "DarkDesign");
            EwSavCond(id + 0x4000u, 4.9f, "Resolve 1", () => encounter.p4s2Wreath2State != 1);
            EwSavCond(id + 0x5000u, 7f, "Resolve 2", () => encounter.p4s2Wreath2State != 2);
            P4S2UltimateImpulse(id + 0x6000u, 0.3f, ExitEwSav("WreathOfThorns2"), ScriptTimelineHint.PositioningEnd);
        }

        void P4S2AkanthaiAct3(uint id, float delay)
        {
            EwSavCast(id, 28341u, delay, 5f, "Act3");
            EwSavCast(id + 0x1000u, 27185u, 4.2f, 8f, "Wreath3",
                enter: EnterEwSav("WreathOfThorns3"), hints: ScriptTimelineHint.PositioningStart);
            EwSavCast(id + 0x2000u, 27170u, 3.2f, 4.9f, "Jump1");
            EwSavCond(id + 0x2100u, 4.3f, "Cones1", () => encounter.p4s2Wreath3NumCones > 0);
            EwSavCond(id + 0x2200u, 0.8f, "Towers1", () => encounter.p4s2Wreath3State != 0);
            EwSavCond(id + 0x3000u, 2f, "Knockback", () => encounter.p4s2Wreath3State != 1, hints: ScriptTimelineHint.Knockback);
            EwSavCond(id + 0x4000u, 3.3f, "Jump2", () => encounter.p4s2Wreath3NumJumps > 1);
            EwSavCond(id + 0x4100u, 0.7f, "Towers2", () => encounter.p4s2Wreath3State != 2);
            EwSavCond(id + 0x4200u, 3.4f, "Cones2", () => encounter.p4s2Wreath3NumCones > 1,
                exit: ExitEwSav("WreathOfThorns3"), hints: ScriptTimelineHint.PositioningEnd);
        }

        void P4S2AkanthaiAct4(uint id, float delay)
        {
            EwSavCast(id, 28342u, delay, 5f, "Act4");
            P4S2SearingStream(id + 0x1000u, 4.2f);
            EwSavCast(id + 0x2000u, 27186u, 4.2f, 5f, "Wreath4", enter: EnterEwSav("WreathOfThorns4"));
            P4S2SearingStream(id + 0x3000u, 3.2f, () => encounter.p4s2Wreath4ReadyToBreak = true, ScriptTimelineHint.PositioningStart);
            P4S2UltimateImpulse(id + 0x4000u, 28.2f, ExitEwSav("WreathOfThorns4"), ScriptTimelineHint.PositioningEnd);
        }

        void P4S2AkanthaiAct5(uint id, float delay)
        {
            EwSavCast(id, 28343u, delay, 5f, "Act5");
            EwSavCast(id + 0x1000u, 27188u, 4.2f, 5f, "Wreath5", enter: EnterEwSav("WreathOfThorns5"));
            EwSavCast(id + 0x2000u, 28344u, 3.2f, 4.9f, "Impulse");
            EwSavCast(id + 0x3000u, 27189u, 13.6f, 6f, "Wreath6");
            P4S2FarNearSight(id + 0x4000u, 11.2f, ExitEwSav("WreathOfThorns5"));
        }

        void P4S2AkanthaiAct6(uint id, float delay)
        {
            EwSavCast(id, 27190u, delay, 5f, "Act6", exit: EnterEwSav("CurtainCall"));
            P4S2HellSting(id + 0x1000u, 10.2f);
            P4S2HellSting(id + 0x2000u, 14.2f);
            P4S2UltimateImpulse(id + 0x3000u, 9.2f, CombineEwSav(ExitEwSav("CurtainCall"), EnterEwSav("CurtainCall")));
            P4S2HellSting(id + 0x4000u, 7.2f);
            P4S2HellSting(id + 0x5000u, 14.2f);
            P4S2UltimateImpulse(id + 0x6000u, 9.2f, ExitEwSav("CurtainCall"));
        }
    }

    private void BuildP5SProtoCarbuncle()
    {
        var exitRubyCommon = ExitEwSav("RubyGlow1", "RubyGlow2", "RubyGlow4", "RubyGlow5", "RubyGlow6");

        P5SSonicHowl(0u, 9.2f);
        P5SRubyGlowTopazStones(0x10000u, 2.1f);
        P5SVenomousMassToxicCrunch(0x20000u, 8.2f, true);
        P5SVenomTowers(0x30000u, 8.1f);
        P5SVenomousMassToxicCrunch(0x40000u, 4.1f);
        P5SRubyGlowTopazStonesDoubleRush(0x50000u, 9.1f);
        P5SSonicHowl(0x60000u, 4.7f, true);
        P5SRubyGlowTopazCluster(0x70000u, 8.2f);
        P5SVenomousMassToxicCrunch(0x80000u, 3.6f);
        P5SVenomSquallSurge(0x90000u, 6.1f);
        P5SClawTail(0xA0000u, 2.4f);
        P5SStarvingStampede(0xB0000u, 19.6f);
        P5SSonicHowl(0xC0000u, 8.3f);
        P5SRubyGlowTopazStonesVenomPoolRayClaw(0xD0000u, 2.1f);
        P5SVenomousMassToxicCrunch(0xE0000u, 9.3f, true);
        P5SRubyGlowTopazStonesVenomSquall(0xF0000u, 8.2f);
        P5SVenomTowersClawTail(0x100000u, 0.3f);
        P5SVenomousMassToxicCrunch(0x110000u, 2.8f);
        P5SSonicHowl(0x120000u, 6.1f);
        P5SRubyGlowTopazStonesVenomPoolDoubleRush(0x130000u, 2.2f);
        P5SVenomousMassToxicCrunch(0x140000u, 3.2f, true);
        P5SSonicHowl(0x150000u, 8.2f);
        P5SVenomSquallSurge(0x160000u, 3.2f);
        P5SClawTail(0x170000u, 0.5f);
        P5SVenomousMassToxicCrunch(0x180000u, 4.4f);
        P5SSonicShatter(0x190000u, 9.1f);
        EwSavCast(0x1A0000u, 30499u, 15.3f, 5f, "Enrage");

        void P5SVenomousMassToxicCrunch(uint id, float delay, bool endRubyGlow = false)
        {
            EwSavCast(id, 30493u, delay, 5f, enter: EnterEwSav("VenomousMass"), exit: endRubyGlow ? exitRubyCommon : null);
            EwSavCond(id + 2u, 0.8f, "Tankbuster 1", () => encounter.EwSavCount("VenomousMass") > 0, exit: ExitEwSav("VenomousMass"));
            EwSavCast(id + 0x1000u, 30794u, 1.3f, 5f, enter: EnterEwSav("ToxicCrunch"));
            EwSavCond(id + 0x1002u, 0.3f, "Tankbuster 2", () => encounter.EwSavCount("ToxicCrunch") > 0, exit: ExitEwSav("ToxicCrunch"));
        }

        void P5SSonicHowl(uint id, float delay, bool endRubyGlow = false)
            => EwSavCast(id, 30496u, delay, 5f, "Raidwide",
                exit: endRubyGlow ? exitRubyCommon : null, hints: ScriptTimelineHint.Raidwide);

        void P5SRubyGlow(uint id, float delay, Action? enter = null)
            => EwSavCast(id, 30451u, delay, 5f, "Raidwide", enter: enter, hints: ScriptTimelineHint.Raidwide);

        void P5SDoubleRush(uint id, float delay)
        {
            EwSavCast(id, 30491u, delay, 6f, "Charge 1", enter: EnterEwSav("DoubleRush"), exit: ExitEwSav("DoubleRush"));
            EwSavCond(id + 2u, 2.1f, "Charge 2", () => encounter.EwSavCount("DoubleRushReturn") > 0,
                enter: EnterEwSav("DoubleRushReturn"), exit: ExitEwSav("DoubleRushReturn"));
        }

        void P5SRubyGlowTopazStones(uint id, float delay)
        {
            P5SRubyGlow(id, delay, EnterEwSav("RubyGlow1"));
            EwSavCast(id + 0x1000u, 30461u, 3.2f, 4f);
            EwSavCond(id + 0x1010u, 0.5f, "", () => encounter.P5SMagicStonesCount != 0);
            EwSavCond(id + 0x1020u, 13.5f, "Cells", () => encounter.P5SMagicStonesCount == 0);
        }

        void P5SRubyGlowTopazStonesDoubleRush(uint id, float delay)
        {
            P5SRubyGlow(id, delay, EnterEwSav("RubyGlow2"));
            EwSavCast(id + 0x1000u, 30461u, 3.2f, 4f);
            P5SDoubleRush(id + 0x1010u, 4.5f);
            EwSavCond(id + 0x1020u, 1.5f, "Cells", () => encounter.P5SMagicStonesCount == 0);
        }

        void P5SRubyGlowTopazCluster(uint id, float delay)
        {
            P5SRubyGlow(id, delay, EnterEwSav("RubyGlow3"));
            EwSavCast(id + 0x1000u, 30466u, 2.1f, 4f);
            EwSavCond(id + 0x1010u, 11.1f, "Cells 1", () => encounter.EwSavCount("RubyGlow3") >= 2);
            EwSavCond(id + 0x1011u, 2.5f, "Cells 2", () => encounter.EwSavCount("RubyGlow3") >= 4);
            EwSavCond(id + 0x1012u, 2.5f, "Cells 3", () => encounter.EwSavCount("RubyGlow3") >= 7);
            EwSavCond(id + 0x1013u, 2.5f, "Cells 4", () => encounter.EwSavCount("RubyGlow3") >= 10, exit: ExitEwSav("RubyGlow3"));
        }

        void P5SRubyGlowTopazStonesVenomPoolRayClaw(uint id, float delay)
        {
            P5SRubyGlow(id, delay, EnterEwSav("RubyGlow4"));
            EwSavCast(id + 0x1000u, 30461u, 2.1f, 4f);
            EwSavCast(id + 0x1010u, 31202u, 2.1f, 5f);
            EwSavCond(id + 0x1020u, 3.9f, "Recolor", () => encounter.EwSavCount("RubyGlow4") > 0);
            EwSavCond(id + 0x1030u, 3f, "Cells", () => encounter.P5SMagicStonesCount == 0);
            EwSavCastMulti(id + 0x2000u, [30455u, 30458u], 0.2f, 5f, "Searing ray / Raging claw");
        }

        void P5SRubyGlowTopazStonesVenomSquall(uint id, float delay)
        {
            P5SRubyGlow(id, delay, EnterEwSav("RubyGlow5"));
            EwSavCast(id + 0x1000u, 30461u, 3.1f, 4f);
            EwSavCond(id + 0x1010u, 0.5f, "", () => encounter.P5SMagicStonesCount != 0);
            EwSavCastStart(id + 0x1020u, 30486u, 8.6f);
            EwSavCond(id + 0x1021u, 4.9f, "Cells", () => encounter.P5SMagicStonesCount == 0);
            EwSavCastEnd(id + 0x1022u, 0.1f, enter: EnterEwSav("VenomSquallSurge"));
            EwSavCond(id + 0x1023u, 3.8f, "Spread", () => encounter.p5sSquallProgress > 0);
            EwSavCond(id + 0x1024u, 3f, "Mid bait", () => encounter.p5sSquallProgress > 1);
            EwSavCond(id + 0x1025u, 3f, "", () => encounter.EwSavCount("VenomDrops") > 0,
                enter: EnterEwSav("VenomDrops"), exit: ExitEwSav("VenomDrops", "RubyGlow5"));
            EwSavCond(id + 0x1026u, 3f, "Stack", () => encounter.p5sSquallProgress > 2, exit: ExitEwSav("VenomSquallSurge"));
        }

        void P5SRubyGlowTopazStonesVenomPoolDoubleRush(uint id, float delay)
        {
            P5SRubyGlow(id, delay, EnterEwSav("RubyGlow6"));
            EwSavCast(id + 0x1000u, 30461u, 2.1f, 4f);
            EwSavCast(id + 0x1010u, 31202u, 2.1f, 5f);
            EwSavCond(id + 0x1020u, 3.9f, "Recolor", () => encounter.EwSavCount("RubyGlow6") > 0);
            EwSavCond(id + 0x1030u, 3f, "Cells", () => encounter.P5SMagicStonesCount == 0);
            P5SDoubleRush(id + 0x1040u, 4f);
        }

        void P5SVenomSquallSurge(uint id, float delay)
        {
            EwSavCastMulti(id, [30486u, 30487u], delay, 5f, enter: EnterEwSav("VenomSquallSurge"));
            EwSavCond(id + 2u, 3.8f, "Spread/stack", () => encounter.p5sSquallProgress > 0);
            EwSavCond(id + 3u, 3f, "Mid bait", () => encounter.p5sSquallProgress > 1);
            EwSavCond(id + 4u, 3f, "", () => encounter.EwSavCount("VenomDrops") > 0,
                enter: EnterEwSav("VenomDrops"), exit: ExitEwSav("VenomDrops"));
            EwSavCond(id + 5u, 3f, "Stack/spread", () => encounter.p5sSquallProgress > 2, exit: ExitEwSav("VenomSquallSurge"));
        }

        void P5SVenomTowers(uint id, float delay)
        {
            EwSavCond(id, delay, "", () => encounter.p5sTowerOffsets.Count > 0, enter: EnterEwSav("VenomTowers"));
            EwSavCond(id + 0x10u, 13f, "Towers", () => encounter.p5sTowerOffsets.Count == 0, exit: ExitEwSav("VenomTowers"));
        }

        void P5SClawTail(uint id, float delay)
        {
            EwSavCastStartMulti(id, [30478u, 30482u], delay);
            EwSavCond(id + 1u, 6f, "Claw/tail hit 1", () => encounter.p5sClawTailProgress > 0,
                enter: EnterEwSav("ClawTail"), hints: ScriptTimelineHint.BossCastEnd);
            EwSavCond(id + 0x100u, 4.2f, "Claw/tail end", () => encounter.p5sClawTailProgress >= 8, exit: ExitEwSav("ClawTail"));
        }

        void P5SVenomTowersClawTail(uint id, float delay)
        {
            EwSavCond(id, delay, "", () => encounter.p5sTowerOffsets.Count > 0, enter: EnterEwSav("VenomTowers"));
            EwSavCastStartMulti(id + 1u, [30478u, 30482u], 12.2f);
            EwSavCond(id + 2u, 0.8f, "Towers", () => encounter.p5sTowerOffsets.Count == 0, exit: ExitEwSav("VenomTowers"));
            EwSavCond(id + 3u, 5.2f, "Claw/tail hit 1", () => encounter.p5sClawTailProgress > 0,
                enter: EnterEwSav("ClawTail"), hints: ScriptTimelineHint.BossCastEnd);
            EwSavCond(id + 0x100u, 4.2f, "Claw/tail end", () => encounter.p5sClawTailProgress >= 8, exit: ExitEwSav("ClawTail"));
        }

        void P5SStarvingStampede(uint id, float delay)
        {
            Add(id, delay, "Jumps disappear", () => encounter.Primary?.Actor.Targetable == false,
                enter: EnterEwSav("StarvingStampede"));
            EwSavCond(id + 1u, 0.9f, "", () => encounter.p5sTowerOffsets.Count > 0, enter: EnterEwSav("VenomTowers"));
            Add(id + 2u, 9.7f, "Jumps reappear", () => encounter.Primary?.Actor.Targetable == true,
                exit: ExitEwSav("StarvingStampede"));
            EwSavCond(id + 3u, 3.3f, "Towers", () => encounter.p5sTowerOffsets.Count == 0, exit: ExitEwSav("VenomTowers"));
            EwSavCond(id + 0x10u, 2.3f, "Devour", () => encounter.EwSavCount("DevourBait") > 0,
                enter: EnterEwSav("DevourBait"), exit: ExitEwSav("DevourBait"), maxOverdue: 20f);
        }

        void P5SSonicShatter(uint id, float delay)
        {
            EwSavCast(id, 30497u, delay, 5f, "Raidwide hit 1", hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 2u, 3.1f, "Hit 2", () => encounter.EwSavCount("SonicShatter") >= 1,
                enter: EnterEwSav("SonicShatter"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 3u, 3.1f, "Hit 3", () => encounter.EwSavCount("SonicShatter") >= 2, hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 4u, 3.1f, "Hit 4", () => encounter.EwSavCount("SonicShatter") >= 3, hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 5u, 3.1f, "Hit 5", () => encounter.EwSavCount("SonicShatter") >= 4,
                exit: ExitEwSav("SonicShatter"), hints: ScriptTimelineHint.Raidwide);
        }
    }

    // =========================================================================
    // P6S Hegemone
    // =========================================================================
    private void BuildP6SHegemone()
    {
        P6SHemitheosDark(0u, 8.2f);
        P6SSynergy(0x10000u, 6.7f);
        P6SPolyominoidUnholyDarknessExocleaver(0x20000u, 9.9f);
        P6SPathogenicCells(0x30000u, 6f);
        P6SExchangeOfAgoniesChorosIxou(0x40000u, 8.3f);
        P6SSynergy(0x50000u, 7.1f);
        P6SHemitheosDark(0x60000u, 7.2f);
        P6STransmissionChorosIxou(0x70000u, 6.7f);
        P6SPolyominoidSigmaDarkDome(0x80000u, 6.2f);
        P6SExchangeOfAgoniesExocleaver(0x90000u, 6.6f);
        P6SSynergy(0xA0000u, 6.1f);
        P6SHemitheosDark(0xB0000u, 7.2f);
        P6SPolyominoidUnholyDarkness(0xC0000u, 6.7f);
        P6SDarkAshesChorosIxou(0xD0000u, 7.8f);
        P6SCachexiaDualPredationPteraIxou(0xE0000u, 8.9f);
        P6SSynergy(0xF0000u, 7.2f);
        P6SHemitheosDark(0x100000u, 7.2f);
        P6SPolyominoidDarkSphereDarkDome(0x110000u, 6.7f);
        P6SExchangeOfAgoniesChorosIxou(0x120000u, 7.6f);
        P6SPolyominoidSigmaChorosIxou(0x130000u, 6.1f);
        P6SSynergy(0x140000u, 6.1f);
        P6SHemitheosDark(0x150000u, 7.2f);
        P6SCachexiaTransmissionPolyominoidPteraIxou(0x160000u, 9.4f);
        P6SAethericPolyominoidDarkDome(0x170000u, 8.2f);
        P6SAethericPolyominoidChorosIxou(0x180000u, 7.5f);
        P6SSynergy(0x190000u, 6.2f);
        P6SHemitheosDark(0x1A0000u, 7.2f);
        EwSavCast(0x1B0000u, 30867u, 10f, 10f, "Enrage");

        void P6SHemitheosDark(uint id, float delay)
            => EwSavCast(id, 30816u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void P6SSynergy(uint id, float delay)
        {
            EwSavCastStartMulti(id, [30855u, 30858u], delay);
            EwSavCond(id + 1u, 7f, "Tankbuster", () => encounter.p6sSynergyDone,
                enter: EnterEwSav("Synergy"), exit: ExitEwSav("Synergy"),
                hints: ScriptTimelineHint.Tankbuster | ScriptTimelineHint.BossCastEnd);
        }

        void P6SPathogenicCells(uint id, float delay)
        {
            EwSavCastStart(id, 30820u, delay, enter: EnterEwSav("PathogenicCells"));
            EwSavCastEnd(id + 1u, 8f, "Limit cut start");
            EwSavCond(id + 0x10u, 14f, "Limit cut resolve", () => encounter.EwSavCount("PathogenicCells") >= 8,
                exit: ExitEwSav("PathogenicCells"));
        }

        void P6SChorosIxouStart(uint id, float delay, bool withParasiteStun = false)
        {
            EwSavCastMulti(id, [30849u, 30851u], delay, 4.5f, withParasiteStun ? "Parasite stun" : "",
                enter: EnterEwSav("ChorosIxou"), hints: withParasiteStun ? ScriptTimelineHint.DowntimeStart : ScriptTimelineHint.None);
            EwSavCond(id + 2u, 0.5f, "Cones 1", () => encounter.p6sChorosFirstDone);
        }

        void P6SChorosIxouEnd(uint id, float delay)
            => EwSavCond(id, delay, "Cones 2", () => encounter.p6sChorosSecondDone, exit: ExitEwSav("ChorosIxou"));

        void P6SExchangeOfAgoniesStart(uint id, float delay)
        {
            EwSavCast(id, 30797u, delay, 3f);
            EwSavCast(id + 2u, 30828u, 2.7f, 4f);
            EwSavCond(id + 4u, 0.9f, "", () => encounter.p6sAgoniesActive, enter: EnterEwSav("Agonies"));
        }

        void P6SExchangeOfAgoniesResolve(uint id, float delay)
            => EwSavCond(id, delay, "Stack/spread", () => !encounter.p6sAgoniesActive, exit: ExitEwSav("Agonies"));

        void P6SDarkDomeBait(uint id, float delay, string activateName = "", Action? extraExit = null)
        {
            EwSavCast(id, 30859u, delay, 4f, "Puddles bait");
            EwSavCond(id + 2u, 0.9f, activateName, () => encounter.Casts.Any(c => c.Rule.Component == "DarkDome"),
                enter: EnterEwSav("DarkDome"), exit: extraExit);
        }

        void P6SDarkDomeEnd(uint id, float delay)
            => EwSavCond(id, delay, "Puddles resolve", () => encounter.Casts.All(c => c.Rule.Component != "DarkDome"),
                exit: ExitEwSav("DarkDome"));

        void P6SExchangeOfAgoniesChorosIxou(uint id, float delay)
        {
            P6SExchangeOfAgoniesStart(id, delay);
            P6SChorosIxouStart(id + 0x10u, 1.9f);
            P6SExchangeOfAgoniesResolve(id + 0x20u, 0.1f);
            P6SChorosIxouEnd(id + 0x30u, 3f);
        }

        void P6STransmissionChorosIxou(uint id, float delay)
        {
            EwSavCast(id, 30817u, delay, 5f, "", enter: EnterEwSav("Transmission"));
            P6SChorosIxouStart(id + 0x10u, 8.4f, true);
            EwSavCond(id + 0x20u, 1.5f, "", () => !encounter.p6sTransStunsActive,
                exit: ExitEwSav("Transmission"), hints: ScriptTimelineHint.DowntimeEnd);
            P6SChorosIxouEnd(id + 0x30u, 1.6f);
        }

        void P6SDarkAshesChorosIxou(uint id, float delay)
        {
            EwSavCast(id, 30861u, delay, 4f, "", enter: EnterEwSav("DarkAshes"));
            P6SChorosIxouStart(id + 0x10u, 3.5f);
            EwSavCond(id + 0x20u, 0.4f, "Spread", () => encounter.EwSavCount("DarkAshes") > 0, exit: ExitEwSav("DarkAshes"));
            P6SChorosIxouEnd(id + 0x30u, 2.7f);
        }

        void P6SPolyominoidSigmaChorosIxou(uint id, float delay)
        {
            EwSavCast(id, 30797u, delay, 3f);
            EwSavCast(id + 0x10u, 30824u, 2.7f, 4f, "", enter: EnterEwSav("Polyominoid"));
            P6SChorosIxouStart(id + 0x20u, 7.4f);
            EwSavCond(id + 0x30u, 0.3f, "Cells resolve", () => encounter.EwSavCount("Polyominoid") > 0, exit: ExitEwSav("Polyominoid"));
            P6SChorosIxouEnd(id + 0x40u, 2.8f);
        }

        void P6SAethericPolyominoidChorosIxou(uint id, float delay)
        {
            EwSavCast(id, 30822u, delay, 4f, "", enter: EnterEwSav("Polyominoid"));
            P6SChorosIxouStart(id + 0x20u, 4.8f);
            EwSavCond(id + 0x30u, 0.2f, "Cells resolve", () => encounter.EwSavCount("Polyominoid") > 0, exit: ExitEwSav("Polyominoid"));
            P6SChorosIxouEnd(id + 0x40u, 2.9f);
        }

        void P6SPolyominoidUnholyDarkness(uint id, float delay)
        {
            EwSavCast(id, 30797u, delay, 3f);
            EwSavCast(id + 0x10u, 30824u, 2.6f, 4f, "", enter: EnterEwSav("Polyominoid"));
            EwSavCast(id + 0x20u, 30865u, 2.7f, 4f);
            EwSavCond(id + 0x30u, 7.1f, "Cells resolve + Party stacks", () => encounter.EwSavCount("UnholyDarkness") > 0,
                enter: EnterEwSav("UnholyDarkness"), exit: ExitEwSav("UnholyDarkness", "Polyominoid"));
        }

        void P6SPolyominoidUnholyDarknessExocleaver(uint id, float delay)
        {
            EwSavCast(id, 30822u, delay, 4f, "", enter: EnterEwSav("Polyominoid"));
            EwSavCast(id + 0x10u, 30865u, 2.7f, 4f);
            EwSavCast(id + 0x20u, 30825u, 2.2f, 4f, "Cells resolve + Pizzas 1",
                enter: EnterEwSav("UnholyDarkness", "Exocleaver"), exit: ExitEwSav("Polyominoid"));
            EwSavCond(id + 0x30u, 2.2f, "Party stacks", () => encounter.EwSavCount("UnholyDarkness") > 0, exit: ExitEwSav("UnholyDarkness"));
            EwSavCond(id + 0x31u, 0.4f, "Pizzas 2", () => encounter.EwSavCount("Exocleaver") > 0, exit: ExitEwSav("Exocleaver"));
        }

        void P6SExchangeOfAgoniesExocleaver(uint id, float delay)
        {
            P6SExchangeOfAgoniesStart(id, delay);
            EwSavCast(id + 0x10u, 30825u, 3f, 4f, "Pizzas 1", enter: EnterEwSav("Exocleaver"));
            P6SExchangeOfAgoniesResolve(id + 0x20u, 0f);
            EwSavCond(id + 0x30u, 2.6f, "Pizzas 2", () => encounter.EwSavCount("Exocleaver") > 0, exit: ExitEwSav("Exocleaver"));
        }

        void P6SPolyominoidSigmaDarkDome(uint id, float delay)
        {
            EwSavCast(id, 30797u, delay, 3f);
            EwSavCast(id + 0x10u, 30824u, 2.7f, 4f, "", enter: EnterEwSav("Polyominoid"));
            P6SDarkDomeBait(id + 0x20u, 5.7f);
            EwSavCond(id + 0x30u, 3.9f, "Cells resolve", () => encounter.EwSavCount("Polyominoid") > 0, exit: ExitEwSav("Polyominoid"));
            P6SDarkDomeEnd(id + 0x40u, 0.1f);
        }

        void P6SAethericPolyominoidDarkDome(uint id, float delay)
        {
            EwSavCast(id, 30822u, delay, 4f, "", enter: EnterEwSav("Polyominoid"));
            P6SDarkDomeBait(id + 0x10u, 4.7f);
            EwSavCond(id + 0x20u, 3.6f, "Cells resolve", () => encounter.EwSavCount("Polyominoid") > 0, exit: ExitEwSav("Polyominoid"));
            P6SDarkDomeEnd(id + 0x30u, 0.4f);
        }

        void P6SPolyominoidDarkSphereDarkDome(uint id, float delay)
        {
            EwSavCast(id, 30822u, delay, 4f, "", enter: EnterEwSav("Polyominoid"));
            EwSavCast(id + 0x10u, 30863u, 2.7f, 4f, "", enter: EnterEwSav("DarkSphere"));
            P6SDarkDomeBait(id + 0x20u, 2.1f, "Spread + Cells resolve", ExitEwSav("DarkSphere", "Polyominoid"));
            P6SDarkDomeEnd(id + 0x30u, 4f);
        }

        void P6SCachexiaDualPredationPteraIxou(uint id, float delay)
        {
            EwSavCast(id, 30838u, delay, 3f, "", enter: EnterEwSav("AetheronecrosisPredation"));
            EwSavCond(id + 2u, 0.9f, "Cachexia 1 start", () => encounter.p6sAetherActive);
            EwSavCond(id + 0x10u, 8f, "Explode 1", () => encounter.p6sAetherNumCasts > 0);
            EwSavCastStart(id + 0x20u, 30840u, 2.3f);
            EwSavCond(id + 0x21u, 1.7f, "Explode 2", () => encounter.p6sAetherNumCasts > 2);
            EwSavCond(id + 0x22u, 4f, "Explode 3", () => encounter.p6sAetherNumCasts > 4);
            EwSavCastEnd(id + 0x23u, 0.3f);
            EwSavCond(id + 0x24u, 0.9f, "Wing/snake 1", () => encounter.p6sPredationNumCasts > 0);
            EwSavCond(id + 0x25u, 2.8f, "Explode 4", () => encounter.p6sAetherNumCasts > 6);
            EwSavCond(id + 0x30u, 1.2f, "Wing/snake 2", () => encounter.p6sPredationNumCasts > 1);
            EwSavCond(id + 0x31u, 4f, "Wing/snake 3", () => encounter.p6sPredationNumCasts > 2);
            EwSavCond(id + 0x32u, 4f, "Wing/snake 4", () => encounter.p6sPredationNumCasts > 3, exit: ExitEwSav("AetheronecrosisPredation"));
            EwSavCast(id + 0x40u, 30844u, 3.1f, 6f, "", enter: EnterEwSav("PteraIxou"));
            EwSavCond(id + 0x42u, 1f, "Sides", () => encounter.EwSavCount("PteraIxou") > 0, exit: ExitEwSav("PteraIxou"));
        }

        void P6SCachexiaTransmissionPolyominoidPteraIxou(uint id, float delay)
        {
            EwSavCast(id, 30838u, delay, 3f, "", enter: EnterEwSav("PteraIxou"));
            EwSavCast(id + 0x10u, 30817u, 2.7f, 5f, "", enter: EnterEwSav("Transmission"));
            EwSavCast(id + 0x20u, 30797u, 4.6f, 3f);
            EwSavCast(id + 0x30u, 30824u, 2.7f, 4f, "", enter: EnterEwSav("Polyominoid"));
            EwSavCastStart(id + 0x40u, 30844u, 7.5f);
            EwSavCond(id + 0x41u, 5.2f, "Parasite stun", () => encounter.p6sTransStunsActive,
                enter: EnterEwSav("PteraIxouSpreadStack"), hints: ScriptTimelineHint.DowntimeStart);
            EwSavCastEnd(id + 0x42u, 0.8f, "Cells resolve + Spread/stack",
                exit: ExitEwSav("PteraIxouSpreadStack", "Polyominoid"));
            EwSavCond(id + 0x43u, 1f, "", () => encounter.EwSavCount("PteraIxou") > 0, exit: ExitEwSav("PteraIxou"));
            EwSavCond(id + 0x44u, 0.2f, "Sides", () => !encounter.p6sTransStunsActive,
                exit: ExitEwSav("Transmission"), hints: ScriptTimelineHint.DowntimeEnd);
        }
    }

    // =========================================================================
    // P7S Agdistis
    // =========================================================================
    private void BuildP7SAgdistis()
    {
        P7SSparkOfLife(0u, 7.3f, EnterEwSav("Border"));
        P7SDispersedCondensedAero(0x10000u, 6.3f);
        P7SBladesOfAttisImmortalsObol(0x20000u, 3.8f);
        P7SForbiddenFruit1(0x30000u, 12.5f);
        P7SDispersedCondensedAero(0x40000u, 3.9f);
        P7SSparkOfLife(0x50000u, 4.7f);
        P7SInviolateBonds(0x60000u, 5.3f);
        P7SRootsOfAttis(0x70000u, 2.7f, "N bridge disappear");
        P7SDispersedCondensedAero(0x80000u, 11.5f);
        P7SForbiddenFruit2(0x90000u, 3.6f);
        P7SRootsOfAttis(0xA0000u, 4.3f, "All bridges disappear");
        P7SForbiddenFruit3(0xB0000u, 7.4f);
        P7SBoughOfAttisFrontSide(0xC0000u, 10.4f);
        P7SDispersedCondensedAero(0xD0000u, 2.2f);
        P7SForbiddenFruit4(0xE0000u, 2.6f);
        P7SBladesOfAttisMulticast(0xF0000u, 4.8f);
        P7SDispersedCondensedAero(0x100000u, 7.4f, true);
        P7SForbiddenFruit5(0x110000u, 4.6f);
        P7SSparkOfLife(0x120000u, 3.5f);
        P7SImmortalsObol(0x130000u, 7.4f);
        P7SForbiddenFruit6(0x140000u, 5.2f);
        P7SForbiddenFruit7(0x150000u, 4.8f);
        P7SFaminesHarvest(0x160000u, 2.9f);
        P7SDeathsHarvest(0x170000u, 7.8f);
        P7SWarsHarvest(0x180000u, 7.8f);
        P7SSparkOfLife(0x190000u, 8f);
        P7SBoughOfAttisFrontSideHemitheosHoly(0x1A0000u, 7.3f);
        P7SSparkOfLife(0x1B0000u, 3.2f);
        P7SSparkOfLife(0x1C0000u, 8.3f);
        EwSavCast(0x1D0000u, 30783u, 7.3f, 10f, "Enrage");

        void P7SSparkOfLife(uint id, float delay, Action? startEnter = null)
        {
            Start(id, delay, [30777u], enter: startEnter);
            EwSavCastEnd(id + 1u, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        }

        void P7SDispersedCondensedAero(uint id, float delay, bool duringBladesOfAttis = false)
        {
            EwSavCastStartMulti(id, [30773u, 30774u], delay);
            EwSavCastEnd(id + 1u, 7f, "",
                enter: EnterEwSav("DispersedCondensedAero"),
                exit: duringBladesOfAttis ? ExitEwSav("BladesOfAttis") : null,
                hints: duringBladesOfAttis ? ScriptTimelineHint.PositioningEnd : ScriptTimelineHint.None);
            EwSavCond(id + 2u, 1.1f, "Tankbuster", () => encounter.p7sAeroDone, exit: ExitEwSav("DispersedCondensedAero"));
        }

        void P7SImmortalsObol(uint id, float delay)
            => EwSavCast(id, 30732u, delay, 5.5f, "Destroy platform");

        void P7SRootsOfAttis(uint id, float delay, string name)
            => EwSavCast(id, 30734u, delay, 3f, name);

        void P7SBoughOfAttisFrontSide(uint id, float delay, bool withHoly = false)
        {
            EwSavCast(id, 30753u, delay, 5.8f, "", enter: EnterEwSav("BoughOfAttisFront"));
            EwSavCond(id + 0x2u, 1.2f, withHoly ? "Front hit + stacks" : "Front hit",
                () => encounter.EwSavCount("BoughOfAttisFront") > 0,
                exit: withHoly ? ExitEwSav("BoughOfAttisFront", "HemitheosHoly") : ExitEwSav("BoughOfAttisFront"));
            EwSavCastMulti(id + 0x10u, [30755u, 30756u], 2.4f, 4f, "", enter: EnterEwSav("BoughOfAttisSide"));
            EwSavCond(id + 0x12u, 1f, "Side hit", () => encounter.EwSavCount("BoughOfAttisSide") > 0,
                exit: ExitEwSav("BoughOfAttisSide"));
        }

        void P7SBoughOfAttisFrontSideHemitheosHoly(uint id, float delay)
        {
            EwSavCast(id, 30778u, delay, 3f, "", enter: EnterEwSav("HemitheosHoly"));
            P7SBoughOfAttisFrontSide(id + 0x100u, 3.2f, true);
        }

        void P7SBladesOfAttisImmortalsObol(uint id, float delay)
        {
            EwSavCast(id, 30766u, delay, 3f, "", enter: EnterEwSav("BladesOfAttis"));
            P7SImmortalsObol(id + 0x10u, 3.2f);
        }

        void P7SBladesOfAttisMulticast(uint id, float delay)
        {
            EwSavCast(id, 30766u, delay, 3f, "", enter: EnterEwSav("BladesOfAttis"));
            EwSavCast(id + 0x10u, 31221u, 3.2f, 3f);
            EwSavCond(id + 0x20u, 2.7f, "", () => encounter.p7sHolyActive,
                enter: EnterEwSav("HemitheosAeroKnockback2", "HemitheosHoly"));
            EwSavCond(id + 0x21u, 3.3f, "Knockback", () => encounter.EwSavCount("HemitheosAeroKnockback2") > 0,
                exit: ExitEwSav("HemitheosAeroKnockback2"), hints: ScriptTimelineHint.PositioningStart);
            EwSavCond(id + 0x22u, 2.6f, "Stacks", () => !encounter.p7sHolyActive, exit: ExitEwSav("HemitheosHoly"));
        }

        void P7SForbiddenFruitHarvestStart(uint id, float delay, string enterRule, Action? exitAction = null, uint cast = 30736u)
        {
            EwSavCast(id, cast, delay, 4f);
            EwSavCast(id + 2u, 30737u, 2.1f, 3f, "", enter: EnterEwSav(enterRule), exit: exitAction);
        }

        void P7SForbiddenFruit1(uint id, float delay)
        {
            P7SForbiddenFruitHarvestStart(id, delay, "ForbiddenFruit1", ExitEwSav("BladesOfAttis"));
            EwSavCast(id + 0x10u, 30778u, 3.3f, 3f);
            EwSavCastStart(id + 0x20u, 30758u, 3.2f);
            EwSavCond(id + 0x21u, 3.6f, "", () => encounter.p7sFfActiveAoes.Count > 0,
                enter: EnterEwSav("HemitheosHoly", "BoughOfAttisBack"));
            EwSavCond(id + 0x22u, 2.4f, "Stacks", () => !encounter.p7sHolyActive, exit: ExitEwSav("HemitheosHoly"));
            EwSavCastEnd(id + 0x23u, 0.2f);
            EwSavCond(id + 0x24u, 0.4f, "", () => encounter.EwSavCount("ForbiddenFruit1") > 0, exit: ExitEwSav("ForbiddenFruit1"));
            EwSavCond(id + 0x25u, 0.5f, "Fruit 1 (2 birds + bull + stacks) resolve", () => encounter.EwSavCount("BoughOfAttisBack") > 0,
                exit: ExitEwSav("BoughOfAttisBack"));
        }

        void P7SInviolateBonds(uint id, float delay)
        {
            EwSavCast(id, 30746u, delay, 4f);
            EwSavCond(id + 2u, 1f, "", () => encounter.p7sWindsActive, enter: EnterEwSav("WindsHoly"));
            EwSavCastStart(id + 0x10u, 30753u, 3.2f, hints: ScriptTimelineHint.PositioningStart);
            EwSavCastEnd(id + 0x11u, 5.8f, enter: EnterEwSav("BoughOfAttisFront"));
            EwSavCond(id + 0x12u, 0.1f, "Stack/spread back", () => encounter.EwSavCount("WindsHoly") >= 1);
            EwSavCond(id + 0x13u, 1.1f, "", () => encounter.EwSavCount("BoughOfAttisFront") > 0, exit: ExitEwSav("BoughOfAttisFront"));
            EwSavCastMulti(id + 0x20u, [30755u, 30756u], 2.4f, 4f, "", enter: EnterEwSav("BoughOfAttisSide"));
            EwSavCond(id + 0x22u, 1f, "", () => encounter.EwSavCount("BoughOfAttisSide") > 0, exit: ExitEwSav("BoughOfAttisSide"));
            EwSavCond(id + 0x23u, 2.5f, "Stack/spread front", () => encounter.EwSavCount("WindsHoly") >= 2,
                exit: ExitEwSav("WindsHoly"), hints: ScriptTimelineHint.PositioningEnd);
        }

        void P7SForbiddenFruit2(uint id, float delay)
        {
            P7SForbiddenFruitHarvestStart(id, delay, "ForbiddenFruit2");
            EwSavCast(id + 0x10u, 31221u, 2.1f, 3f);
            EwSavCond(id + 0x20u, 4.8f, "", () => encounter.p7sHolySpreadActive,
                enter: EnterEwSav("HemitheosAeroKnockback1", "HemitheosHolySpread"));
            EwSavCond(id + 0x30u, 1.2f, "Knockback", () => encounter.EwSavCount("HemitheosAeroKnockback1") > 0,
                exit: ExitEwSav("HemitheosAeroKnockback1"));
            EwSavCond(id + 0x40u, 3.8f, "Spread", () => !encounter.p7sHolySpreadActive, exit: ExitEwSav("HemitheosHolySpread"));
            EwSavCond(id + 0x50u, 1f, "Fruit 2 (3 birds + spread) resolve", () => encounter.EwSavCount("ForbiddenFruit2") > 0,
                exit: ExitEwSav("ForbiddenFruit2"));
        }

        void P7SForbiddenFruit3(uint id, float delay)
        {
            P7SForbiddenFruitHarvestStart(id, delay, "ForbiddenFruit3");
            EwSavCast(id + 0x10u, 30778u, 3.8f, 3f);
            EwSavCond(id + 0x20u, 0.1f, "", () => encounter.p7sHolyActive, enter: EnterEwSav("HemitheosHoly"));
            EwSavCond(id + 0x30u, 6f, "Stacks", () => !encounter.p7sHolyActive, exit: ExitEwSav("HemitheosHoly"));
            EwSavCond(id + 0x40u, 1.1f, "Fruit 3 (3 bulls + stack) resolve", () => encounter.EwSavCount("ForbiddenFruit3") > 0,
                exit: ExitEwSav("ForbiddenFruit3"));
        }

        void P7SForbiddenFruit4(uint id, float delay)
        {
            P7SForbiddenFruitHarvestStart(id, delay, "ForbiddenFruit4");
            EwSavCond(id + 0x10u, 6.5f, "Tethers", () => encounter.p7sFfNumAssignedTethers > 0);
            EwSavCond(id + 0x20u, 6.4f, "Center bait", () => encounter.p7sFfMinotaursBaited);
            EwSavCond(id + 0x30u, 3f, "Fruit 4 (bull + minotaurs) resolve", () => encounter.EwSavCount("ForbiddenFruit4") > 0,
                exit: ExitEwSav("ForbiddenFruit4"));
        }

        void P7SForbiddenFruit5(uint id, float delay)
        {
            P7SForbiddenFruitHarvestStart(id, delay, "ForbiddenFruit5");
            EwSavCond(id + 0x10u, 6f, "Tethers", () => encounter.p7sFfNumAssignedTethers > 0);
            EwSavCond(id + 0x20u, 9.6f, "Fruit 5 (birds + towers) resolve", () => encounter.EwSavCount("ForbiddenFruit5") > 0,
                exit: ExitEwSav("ForbiddenFruit5"));
        }

        void P7SForbiddenFruit6(uint id, float delay)
        {
            P7SForbiddenFruitHarvestStart(id, delay, "ForbiddenFruit6");
            EwSavCast(id + 0x10u, 30750u, 2.2f, 4f);
            EwSavCond(id + 0x12u, 1f, "", () => encounter.p7sWindsActive, enter: EnterEwSav("WindsHoly"));
            EwSavCastStart(id + 0x20u, 30946u, 6.3f);
            EwSavCond(id + 0x30u, 3.8f, "Stack/spread 1", () => encounter.EwSavCount("WindsHoly") >= 1,
                hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x40u, 0.4f, "", () => encounter.EwSavCount("ForbiddenFruit6") > 0, exit: ExitEwSav("ForbiddenFruit6"));
            EwSavCond(id + 0x50u, 14.6f, "Stack/spread 2", () => encounter.EwSavCount("WindsHoly") >= 2,
                enter: EnterEwSav("HemitheosTornado", "HemitheosGlareMine"), hints: ScriptTimelineHint.Raidwide);
            EwSavCastEnd(id + 0x60u, 7.2f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
            EwSavCastStart(id + 0x61u, 30946u, 5.2f);
            EwSavCond(id + 0x70u, 2.6f, "Stack/spread 3", () => encounter.EwSavCount("WindsHoly") >= 3,
                hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x80u, 15f, "Stack/spread 4", () => encounter.EwSavCount("WindsHoly") >= 4,
                exit: ExitEwSav("WindsHoly"), hints: ScriptTimelineHint.Raidwide);
            EwSavCastEnd(id + 0x90u, 8.4f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x91u, 6.7f, "Last dropped AOE", () => encounter.EwSavCount("HemitheosGlareMine") >= 4,
                exit: ExitEwSav("HemitheosGlareMine", "HemitheosTornado"));
        }

        void P7SForbiddenFruit7(uint id, float delay)
        {
            P7SForbiddenFruitHarvestStart(id, delay, "ForbiddenFruit7");
            P7SRootsOfAttis(id + 0x10u, 2.2f, "");
            EwSavCast(id + 0x20u, 30760u, 2.2f, 5f);
            EwSavCond(id + 0x30u, 7.7f, "Fruit 7 (2 birds + chasing aoes) resolve", () => encounter.EwSavCount("ForbiddenFruit7") > 0,
                exit: ExitEwSav("ForbiddenFruit7"));
        }

        void P7SFaminesHarvest(uint id, float delay)
        {
            P7SForbiddenFruitHarvestStart(id, delay, "ForbiddenFruit8", cast: 31311u);
            EwSavCond(id + 0x10u, 6.5f, "Tethers", () => encounter.p7sFfNumAssignedTethers > 0);
            EwSavCond(id + 0x20u, 6.4f, "Bait", () => encounter.p7sFfMinotaursBaited);
            EwSavCond(id + 0x30u, 3f, "Fruit 8 (6 minotaurs + 2 birds) resolve", () => encounter.EwSavCount("ForbiddenFruit8") > 0,
                exit: ExitEwSav("ForbiddenFruit8"));
        }

        void P7SDeathsHarvest(uint id, float delay)
        {
            P7SForbiddenFruitHarvestStart(id, delay, "ForbiddenFruit9", cast: 31312u);
            EwSavCond(id + 0x10u, 6.5f, "Tethers", () => encounter.p7sFfNumAssignedTethers > 0);
            EwSavCond(id + 0x20u, 9.3f, "Fruit 9 (3 bulls + 2 birds) resolve", () => encounter.EwSavCount("ForbiddenFruit9") > 0,
                exit: ExitEwSav("ForbiddenFruit9"));
        }

        void P7SWarsHarvest(uint id, float delay)
        {
            P7SForbiddenFruitHarvestStart(id, delay, "ForbiddenFruit10", cast: 31313u);
            EwSavCond(id + 0x10u, 6.5f, "Tethers", () => encounter.p7sFfNumAssignedTethers > 0);
            EwSavCond(id + 0x20u, 9.1f, "Fruit 10 (bull + 2 birds + 2 minotaurs) resolve", () => encounter.EwSavCount("ForbiddenFruit10") > 0,
                exit: ExitEwSav("ForbiddenFruit10"));
        }
    }

    // =========================================================================
    // P8S1 Hephaistos
    // =========================================================================
    private void BuildP8S1Hephaistos()
    {
        P8S1GenesisOfFlame(0u, 6.2f);
        P8S1VolcanicTorchesSunforge(0x10000u, 3.2f);
        P8S1Flameviper(0x20000u, 2f);
        EwSavCastStartMulti(0x30000u, [31051u, 31052u], 9.4f, "Centaur -or- Snake",
            exit: () =>
            {
                var forkCentaur = encounter.Primary?.Actor.Cast?.ActionId == 31051u;
                steps.RemoveRange(index + 1, steps.Count - (index + 1));
                if (forkCentaur) P8S1ForkCentaur(0x100000u);
                else P8S1ForkSnake(0x200000u);
                Add(0xFF0000u, 1000f, "???", () => false);
            });
        Add(0xFF0000u, 1000f, "???", () => false);

        void P8S1ForkCentaur(uint id)
        {
            P8S1Centaur1(id, -1f);
            P8S1Intermission(id + 0x10000u, 14.4f);
            P8S1Snake1(id + 0x20000u, 9.5f);
            P8S1FourfoldFires(id + 0x30000u, 15.4f);
            P8S1Flameviper(id + 0x40000u, 2f);
            P8S1Centaur2(id + 0x50000u, 9.4f);
            P8S1Flameviper(id + 0x60000u, 7.6f);
            P8S1Snake2(id + 0x70000u, 9.4f);
            P8S1GenesisOfFlame(id + 0x80000u, 8.1f);
            P8S1Enrage(id + 0x90000u, 8.2f);
        }

        void P8S1ForkSnake(uint id)
        {
            P8S1Snake1(id, -1f);
            P8S1Intermission(id + 0x10000u, 15.4f);
            P8S1Centaur1(id + 0x20000u, 9.5f);
            P8S1FourfoldFires(id + 0x30000u, 14.4f);
            P8S1Flameviper(id + 0x40000u, 2f);
            P8S1Snake2(id + 0x50000u, 9.4f);
            P8S1Flameviper(id + 0x60000u, 8f);
            P8S1Centaur2(id + 0x70000u, 9.4f);
            P8S1GenesisOfFlame(id + 0x80000u, 7.6f);
            P8S1Enrage(id + 0x90000u, 8.2f);
        }

        void P8S1GenesisOfFlame(uint id, float delay)
            => EwSavCast(id, 31044u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void P8S1VolcanicTorchesSunforge(uint id, float delay)
        {
            EwSavCastMulti(id, [30996u, 30997u], delay, 3f, "", enter: EnterEwSav("TetraOctaFlareConceptual"));
            EwSavCast(id + 0x10u, 30967u, 3.2f, 3f, "", enter: EnterEwSav("VolcanicTorches"));
            EwSavCastStartMulti(id + 0x20u, [30992u, 30993u], 8.5f);
            EwSavCond(id + 0x30u, 5.5f, "Torches", () => encounter.EwSavCount("VolcanicTorches") > 0,
                enter: EnterEwSav("SunforgeCenterHint", "SunforgeSidesHint"),
                exit: ExitEwSav("VolcanicTorches", "SunforgeCenterHint", "SunforgeSidesHint"));
            EwSavCastEnd(id + 0x40u, 1.4f, "",
                enter: CombineEwSav(EnterEwSav("SunforgeCenter", "SunforgeSides"), encounter.P8S1ShowConceptualFlare));
            EwSavCond(id + 0x50u, 1.1f, "Sunforge + stack/spread", () => !encounter.p8s1TetraConceptualActive,
                exit: ExitEwSav("TetraOctaFlareConceptual", "SunforgeCenter", "SunforgeSides"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void P8S1Flameviper(uint id, float delay)
        {
            EwSavCast(id, 31045u, delay, 5f, "Tankbuster hit 1", enter: EnterEwSav("Flameviper"), hints: ScriptTimelineHint.Tankbuster);
            EwSavCond(id + 2u, 3.4f, "Tankbuster hit 2", () => encounter.EwSavCount("Flameviper") > 0,
                exit: ExitEwSav("Flameviper"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P8S1Intermission(uint id, float delay)
        {
            EwSavCast(id, 31004u, delay, 3f);
            EwSavCast(id + 0x10u, 31055u, 3.2f, 3f, "", enter: EnterEwSav("SunforgeCenterIntermission", "SunforgeSidesIntermission"));
            EwSavCast(id + 0x20u, 31009u, 3.2f, 5f, "", enter: EnterEwSav("ManifoldFlames"));
            EwSavCond(id + 0x30u, 0.8f, "Spread in safe cells", () => encounter.p8s1NestBaitedActive,
                enter: EnterEwSav("NestOfFlamevipersBaited"),
                exit: ExitEwSav("ManifoldFlames", "SunforgeCenterIntermission", "SunforgeSidesIntermission"));
            EwSavCond(id + 0x40u, 4.2f, "Baits", () => !encounter.p8s1NestBaitedActive,
                exit: ExitEwSav("NestOfFlamevipersBaited"));

            EwSavCastStartMulti(id + 0x50u, [31007u, 31006u], 2.3f, "",
                enter: EnterEwSav("SunforgeCenterIntermission", "SunforgeSidesIntermission", "TetraOctaFlareImmediate", "NestOfFlamevipersEveryone"));
            EwSavCastEnd(id + 0x51u, 5f);
            EwSavCond(id + 0x60u, 0.8f, "Spread/stack in pairs",
                () => !encounter.p8s1NestEveryoneActive && !encounter.p8s1TetraImmediateActive,
                exit: ExitEwSav("SunforgeCenterIntermission", "SunforgeSidesIntermission", "TetraOctaFlareImmediate", "NestOfFlamevipersEveryone"));

            EwSavCond(id + 0x70u, 2.3f, "", () => encounter.Casts.Any(c => c.Rule.Component == "VolcanicTorches"),
                enter: EnterEwSav("VolcanicTorches"));
            EwSavCastStart(id + 0x71u, 31044u, 9.2f);
            EwSavCond(id + 0x72u, 0.8f, "Torches", () => !encounter.Casts.Any(c => c.Rule.Component == "VolcanicTorches"),
                exit: ExitEwSav("VolcanicTorches"));
            EwSavCastEnd(id + 0x73u, 4.2f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        }

        void P8S1FourfoldFires(uint id, float delay)
        {
            EwSavCastMulti(id, [30996u, 30997u], delay, 3f, "", enter: EnterEwSav("TetraOctaFlareConceptual"));
            EwSavCast(id + 0x10u, 30962u, 3.2f, 3f);
            EwSavCond(id + 0x12u, 5.8f, "Proximity aoes", () => encounter.EwSavCount("AbyssalFires") > 0,
                enter: EnterEwSav("AbyssalFires"), exit: ExitEwSav("AbyssalFires"));

            EwSavCast(id + 0x20u, 30960u, 0.4f, 3f);
            EwSavCond(id + 0x30u, 5.8f, "Vent 1", () => encounter.EwSavCount("CthonicVent") > 0,
                enter: EnterEwSav("CthonicVent"));
            EwSavCastStartMulti(id + 0x40u, [31006u, 31005u], 4.4f);
            EwSavCond(id + 0x50u, 4.7f, "Vent 2", () => encounter.EwSavCount("CthonicVent") > 2,
                enter: EnterEwSav("TetraOctaFlareImmediate"));
            EwSavCastEnd(id + 0x60u, 0.3f);
            EwSavCond(id + 0x61u, 0.8f, "Spread/stack in pairs", () => !encounter.p8s1TetraImmediateActive,
                exit: ExitEwSav("TetraOctaFlareImmediate"));
            EwSavCastStartMulti(id + 0x70u, [30992u, 30993u], 5.7f);
            EwSavCond(id + 0x80u, 2.2f, "Vent 3", () => encounter.EwSavCount("CthonicVent") > 4,
                enter: EnterEwSav("SunforgeCenterHint", "SunforgeSidesHint"),
                exit: ExitEwSav("CthonicVent", "SunforgeCenterHint", "SunforgeSidesHint"));
            EwSavCastEnd(id + 0x90u, 4.7f, "",
                enter: CombineEwSav(EnterEwSav("SunforgeCenter", "SunforgeSides"), encounter.P8S1ShowConceptualFlare));
            EwSavCond(id + 0xA0u, 1.1f, "Sunforge + stack/spread", () => !encounter.p8s1TetraConceptualActive,
                exit: ExitEwSav("TetraOctaFlareConceptual", "SunforgeCenter", "SunforgeSides"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void P8S1CentaurStart(uint id, float delay)
        {
            if (delay >= 0f)
                EwSavCastStart(id, 31051u, delay);
            EwSavCastEnd(id + 1u, 3f, "", enter: EnterEwSav("Footprint"));
            EwSavCond(id + 2u, 6.5f, "Centaur knockback", () => encounter.EwSavCount("Footprint") > 0,
                exit: ExitEwSav("Footprint"));
        }

        void P8S1Centaur1(uint id, float delay)
        {
            P8S1CentaurStart(id, delay);
            EwSavCast(id + 0x100u, 31027u, 0.9f, 5f, "First raidwide",
                enter: EnterEwSav("UpliftStompDead"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x110u, 2.2f, "", () => encounter.EwSavCount("RearingRampageSecond") > 0,
                enter: EnterEwSav("RearingRampageSecond"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x120u, 2.1f, "", () => encounter.EwSavCount("RearingRampageSecond") > 1,
                exit: ExitEwSav("RearingRampageSecond"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x130u, 2.1f, "", () => encounter.EwSavCount("RearingRampageLast") > 0,
                enter: EnterEwSav("RearingRampageLast"), exit: ExitEwSav("RearingRampageLast"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x140u, 1f, "Last uplift", () => encounter.p8s1NumUplifts >= 8);

            EwSavCast(id + 0x150u, 31030u, 1.2f, 5f);
            EwSavCond(id + 0x152u, 0.3f, "First stomp", () => encounter.p8s1NumStomps > 0);
            EwSavCond(id + 0x153u, 2.3f, "", () => encounter.p8s1NumStomps > 1);
            EwSavCond(id + 0x154u, 2.3f, "", () => encounter.p8s1NumStomps > 2);
            EwSavCond(id + 0x155u, 2.3f, "Last stomp", () => encounter.p8s1NumStomps > 3,
                exit: ExitEwSav("UpliftStompDead"));
        }

        void P8S1Centaur2(uint id, float delay)
        {
            P8S1CentaurStart(id, delay);
            EwSavCastMulti(id + 0x100u, [31236u, 31237u], 1.1f, 5f, "",
                enter: EnterEwSav("QuadrupedalImpact", "QuadrupedalCrush"));
            EwSavCond(id + 0x102u, 0.9f, "Knockback or aoe",
                () => encounter.EwSavCount("QuadrupedalImpact") + encounter.EwSavCount("QuadrupedalCrush") > 0,
                exit: ExitEwSav("QuadrupedalImpact", "QuadrupedalCrush"));

            EwSavCastMulti(id + 0x110u, [30998u, 30999u], 2.7f, 3f, "",
                enter: EnterEwSav("CentaurTetraflare", "CentaurDiflare"));

            EwSavCast(id + 0x120u, 31032u, 3.2f, 12f, "Boss disappear",
                enter: EnterEwSav("BlazingFootfalls"), hints: ScriptTimelineHint.DowntimeStart);
            EwSavCond(id + 0x130u, 0.7f, "", () => encounter.p8s1NumFootfallsDone > 0);
            EwSavCond(id + 0x140u, 4.8f, "Knockback/aoe 1", () => encounter.p8s1NumFootfallsDone > 1);
            EwSavCond(id + 0x150u, 3.7f, "Horizonal", () => encounter.p8s1NumFootfallsDone > 2,
                enter: EnterEwSav("VolcanicTorches"));
            EwSavCond(id + 0x160u, 2.8f, "Knockback/aoe 2", () => encounter.p8s1NumFootfallsDone > 3,
                exit: ExitEwSav("BlazingFootfalls"));
            EwSavCond(id + 0x170u, 3.5f, "Torches", () => encounter.EwSavCount("VolcanicTorches") > 0,
                exit: ExitEwSav("VolcanicTorches"));
            EwSavCond(id + 0x180u, 0.8f, "Boss reappear", () => encounter.Primary?.Actor.Targetable == true);
        }

        void P8S1SnakeStart(uint id, float delay, string component)
        {
            if (delay >= 0f)
                EwSavCastStart(id, 31052u, delay);
            EwSavCastEnd(id + 1u, 3f, "", enter: EnterEwSav("SnakingKick"));
            EwSavCond(id + 2u, 7.3f, "Snake aoe", () => encounter.EwSavCount("SnakingKick") > 0,
                exit: ExitEwSav("SnakingKick"));
            EwSavCast(id + 0x10u, 31002u, 3.2f, 3f);
            EwSavCastStart(id + 0x20u, 31018u, 3.2f, "", enter: EnterEwSav(component));
            EwSavCastEnd(id + 0x21u, 3f);
        }

        void P8S1Snake1(uint id, float delay)
        {
            P8S1SnakeStart(id, delay, "Snake1");
            EwSavCond(id + 0x110u, 15.2f, "First snakes appear", () => encounter.p8s1SnakeNumCasts > 0);
            EwSavCond(id + 0x120u, 2.5f, "First order petrify", () => encounter.p8s1SnakeNumEyeCasts > 0);
            EwSavCond(id + 0x121u, 3.0f, "First order explode", () => encounter.p8s1SnakeNumBloodCasts > 0);
            EwSavCond(id + 0x130u, 2.5f, "Second snakes appear", () => encounter.p8s1SnakeNumCasts > 2);
            EwSavCond(id + 0x140u, 2.5f, "Second order petrify", () => encounter.p8s1SnakeNumEyeCasts > 2);
            EwSavCond(id + 0x141u, 3.0f, "Second order explode", () => encounter.p8s1SnakeNumBloodCasts > 2,
                exit: ExitEwSav("Snake1"));
            EwSavCast(id + 0x150u, 31210u, 4.6f, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        }

        void P8S1Snake2(uint id, float delay)
        {
            P8S1SnakeStart(id, delay, "Snake2");
            EwSavCond(id + 0x110u, 15.2f, "Snakes appear", () => encounter.p8s1SnakeNumCasts > 0,
                enter: EnterEwSav("Gorgospit"));
            EwSavCond(id + 0x120u, 2.5f, "First order petrify/explode", () => encounter.p8s1SnakeNumEyeCasts > 0);
            EwSavCast(id + 0x130u, 31025u, 1.6f, 3f);
            EwSavCond(id + 0x140u, 1.4f, "Second order petrify/explode", () => encounter.p8s1SnakeNumEyeCasts > 4);
            EwSavCond(id + 0x150u, 9f, "Blockable petrify", () => encounter.p8s1SnakeNumCrownCasts > 0,
                exit: ExitEwSav("Gorgospit"));
            EwSavCond(id + 0x151u, 1f, "Party stacks", () => encounter.p8s1SnakeNumBreathCasts > 0,
                exit: ExitEwSav("Snake2"));
        }

        void P8S1Enrage(uint id, float delay)
        {
            EwSavCond(id, delay, "Enrage", () => encounter.Primary?.Actor.Targetable == false);
            EwSavCast(id + 0x10u, 31050u, 0.1f, 5f, "Finish");
        }
    }

    // =========================================================================
    // P8S2 Hephaistos
    // =========================================================================
    private void BuildP8S2Hephaistos()
    {
        P8S2Aioniopyr(0u, 10.2f);
        P8S2TyrantsUnholyDarkness(0x10000u, 6.2f);
        P8S2NaturalAlignment1(0x20000u, 7.1f);
        P8S2TyrantsUnholyDarkness(0x30000u, 8.2f);
        P8S2HighConcept1(0x40000u, 6.1f);
        P8S2LimitlessDesolation(0x50000u, 9.4f);
        P8S2TyrantsUnholyDarkness(0x60000u, 8.2f);
        P8S2NaturalAlignment2(0x70000u, 9.1f);
        P8S2TyrantsUnholyDarkness(0x80000u, 8.2f);
        P8S2HighConcept2(0x90000u, 6.1f);
        P8S2EgoDeath(0xA0000u, 6.1f);
        P8S2Aionagonia(0xB0000u, 9.2f);
        P8S2DominionAionagonia(0xC0000u, 3.2f);
        P8S2DominionAionagonia(0xD0000u, 3.2f);
        EwSavCast(0xE0000u, 31204u, 7.1f, 16f, "Enrage");
        Add(0xFF0000u, 1000f, "???", () => false);

        void P8S2Aioniopyr(uint id, float delay)
            => EwSavCast(id, 31199u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void P8S2TyrantsUnholyDarkness(uint id, float delay)
        {
            EwSavCast(id, 31197u, delay, 5f, "", enter: EnterEwSav("TyrantsUnholyDarkness"));
            EwSavCond(id + 2u, 1.2f, "Tankbuster", () => encounter.EwSavCount("TyrantsUnholyDarkness") > 0,
                exit: ExitEwSav("TyrantsUnholyDarkness"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P8S2NaturalAlignment1(uint id, float delay)
        {
            EwSavCast(id, 31163u, delay, 5f, "", enter: EnterEwSav("NaturalAlignment"));
            EwSavCast(id + 0x10u, 31164u, 6.2f, 3f);
            EwSavCast(id + 0x20u, 31369u, 3.2f, 3f, "Puddle bait");
            EwSavCond(id + 0x30u, 3f, "Stack/spread", () => encounter.p8s2NaProgress > 0,
                enter: EnterEwSav("TyrantsFlare"), exit: ExitEwSav("TyrantsFlare"));
            EwSavCastMulti(id + 0x40u, [31191u, 31192u], 0.2f, 6f, "Spread/stack",
                enter: EnterEwSav("AshingBlaze"), exit: ExitEwSav("AshingBlaze"));
            EwSavCond(id + 0x50u, 3.7f, "", () => encounter.p8s2NaProgress == 0);
            EwSavCond(id + 0x51u, 0.5f, "", () => encounter.p8s2EndOfDaysCastersCount > 0,
                enter: EnterEwSav("EndOfDays"));
            EwSavCond(id + 0x60u, 7.6f, "", () => encounter.p8s2NaProgress > 0);
            EwSavCond(id + 0x61u, 0.5f, "Fire/ice", () => encounter.EwSavCount("EndOfDays") > 0);
            EwSavCond(id + 0x70u, 5.6f, "", () => encounter.p8s2NaProgress > 1,
                exit: ExitEwSav("NaturalAlignment"));
            EwSavCond(id + 0x71u, 0.4f, "Ice/fire", () => encounter.p8s2EndOfDaysCastersCount == 0,
                exit: ExitEwSav("EndOfDays"));
            P8S2Aioniopyr(id + 0x1000u, 0.9f);
        }

        void P8S2NaturalAlignment2(uint id, float delay)
        {
            EwSavCast(id, 31163u, delay, 5f, "", enter: EnterEwSav("NaturalAlignment"));
            EwSavCast(id + 0x10u, 31170u, 3.2f, 3f);
            EwSavCast(id + 0x20u, 31164u, 3.2f, 3f);
            EwSavCond(id + 0x30u, 1f, "", () => encounter.p8s2EndOfDaysCastersCount > 0,
                enter: EnterEwSav("EndOfDays"));
            EwSavCond(id + 0x40u, 8.1f, "Stack/spread", () => encounter.p8s2NaProgress > 0);
            EwSavCond(id + 0x50u, 6.1f, "Spread/stack", () => encounter.p8s2NaProgress > 1,
                exit: ExitEwSav("EndOfDays"));
            EwSavCond(id + 0x60u, 4.7f, "", () => encounter.p8s2NaProgress == 0);
            EwSavCond(id + 0x61u, 0.2f, "", () => encounter.p8s2EndOfDaysCastersCount > 0,
                enter: EnterEwSav("EndOfDays"));
            EwSavCond(id + 0x70u, 7.9f, "", () => encounter.p8s2NaProgress > 0);
            EwSavCond(id + 0x71u, 0.2f, "Fire/ice", () => encounter.EwSavCount("EndOfDays") > 0);
            EwSavCond(id + 0x80u, 5.9f, "Ice/fire", () => encounter.p8s2NaProgress > 1,
                exit: ExitEwSav("NaturalAlignment", "EndOfDays"));
            EwSavCastMulti(id + 0x90u, [31191u, 31192u], 0.1f, 6f, "",
                enter: EnterEwSav("AshingBlaze"), exit: ExitEwSav("AshingBlaze"));
            P8S2Aioniopyr(id + 0x1000u, 3.2f);
        }

        void P8S2HighConcept1(uint id, float delay)
        {
            EwSavCast(id, 31148u, delay, 5f);
            EwSavCond(id + 2u, 4.4f, "High Concept 1", () => encounter.Primary?.Actor.Targetable == false,
                enter: EnterEwSav("HighConcept1"), hints: ScriptTimelineHint.Raidwide);
            EwSavCast(id + 0x10u, 31158u, 4.8f, 3f, "Explosion 1");
            EwSavCastMulti(id + 0x30u, [31191u, 31192u], 6.2f, 6f, "Towers 1",
                enter: EnterEwSav("AshingBlaze"), exit: ExitEwSav("AshingBlaze"));
            EwSavCast(id + 0x100u, 31158u, 3.2f, 3f, "Explosion 2");
            EwSavCastMulti(id + 0x120u, [31191u, 31192u], 6.2f, 6f, "Towers 2",
                enter: EnterEwSav("AshingBlaze"), exit: ExitEwSav("AshingBlaze"));
            EwSavCond(id + 0x200u, 3.1f, "Reappear", () => encounter.Primary?.Actor.Targetable == true);
            EwSavCast(id + 0x210u, 31374u, 0.1f, 3f, "", exit: ExitEwSav("HighConcept1"));
            P8S2Aioniopyr(id + 0x1000u, 3.2f);
        }

        void P8S2HighConcept2(uint id, float delay)
        {
            EwSavCast(id, 31148u, delay, 5f);
            EwSavCond(id + 2u, 4.4f, "High Concept 2", () => encounter.Primary?.Actor.Targetable == false,
                enter: EnterEwSav("HighConcept2"), hints: ScriptTimelineHint.Raidwide);
            EwSavCast(id + 0x10u, 31158u, 4.7f, 3f, "Explosion 1");
            EwSavCastMulti(id + 0x30u, [31191u, 31192u], 6.2f, 6f, "Towers 1",
                enter: EnterEwSav("AshingBlaze"), exit: ExitEwSav("AshingBlaze"));
            EwSavCast(id + 0x100u, 31158u, 3.2f, 3f, "Explosion 2");
            EwSavCond(id + 0x110u, 7.1f, "Tethers", () => encounter.p8s2EndOfDaysTetheredActive,
                enter: EnterEwSav("EndOfDaysTethered"));
            EwSavCond(id + 0x111u, 5.1f, "Towers 2", () => !encounter.p8s2EndOfDaysTetheredActive,
                exit: ExitEwSav("EndOfDaysTethered"));
            EwSavCond(id + 0x200u, 3.9f, "Reappear", () => encounter.Primary?.Actor.Targetable == true,
                exit: ExitEwSav("HighConcept2"));
        }

        void P8S2LimitlessDesolation(uint id, float delay)
        {
            EwSavCast(id, 30189u, delay, 5f, "", enter: EnterEwSav("LimitlessDesolation"));
            EwSavCond(id + 0x10u, 1.1f, "Limitless desolation start", () => encounter.p8s2LdNumAoes > 0);
            EwSavCond(id + 0x11u, 0.9f, "", () => encounter.p8s2LdNumTowers > 0);
            EwSavCond(id + 0x12u, 2.1f, "", () => encounter.p8s2LdNumAoes > 2);
            EwSavCond(id + 0x13u, 0.9f, "", () => encounter.p8s2LdNumTowers > 2);
            EwSavCond(id + 0x14u, 2.1f, "", () => encounter.p8s2LdNumAoes > 4);
            EwSavCond(id + 0x15u, 0.9f, "", () => encounter.p8s2LdNumTowers > 4);
            EwSavCond(id + 0x16u, 2.1f, "", () => encounter.p8s2LdNumAoes > 6,
                enter: EnterEwSav("LimitlessDesolationTyrantsFlare"));
            EwSavCond(id + 0x17u, 0.9f, "", () => encounter.p8s2LdNumTowers > 6);
            EwSavCond(id + 0x20u, 1.0f, "", () => encounter.p8s2LdNumBursts > 0);
            EwSavCond(id + 0x21u, 3.0f, "", () => encounter.p8s2LdNumBursts > 2);
            EwSavCond(id + 0x22u, 3.0f, "", () => encounter.p8s2LdNumBursts > 4);
            EwSavCond(id + 0x23u, 3.0f, "", () => encounter.p8s2LdNumBursts > 6,
                exit: ExitEwSav("LimitlessDesolationTyrantsFlare", "LimitlessDesolation"));
            P8S2Aioniopyr(id + 0x1000u, 1.9f);
        }

        void P8S2EgoDeath(uint id, float delay)
        {
            EwSavCast(id, 31162u, delay, 10f);
            EwSavCond(id + 0x10u, 2.2f, "Cutscene start", () => encounter.p8s2EgoInEventMask != 0ul,
                enter: EnterEwSav("EgoDeath"), hints: ScriptTimelineHint.DowntimeStart);
            EwSavCond(id + 0x11u, 15.1f, "Cutscene end", () => encounter.p8s2EgoInEventMask == 0ul,
                exit: ExitEwSav("EgoDeath"), hints: ScriptTimelineHint.DowntimeEnd);
        }

        void P8S2Aionagonia(uint id, float delay)
            => EwSavCast(id, 31266u, delay, 8f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void P8S2DominionAionagonia(uint id, float delay)
        {
            EwSavCast(id, 31193u, delay, 7f, "Raidwide",
                enter: EnterEwSav("Dominion"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x10u, 1.1f, "Spread", () => encounter.p8s2DominionNumDeformations > 0);
            EwSavCond(id + 0x20u, 7.0f, "Towers 1", () => encounter.p8s2DominionNumShifts > 0);
            EwSavCastStart(id + 0x30u, 31266u, 3.1f);
            EwSavCond(id + 0x31u, 2.9f, "Towers 2", () => encounter.p8s2DominionNumShifts > 4,
                exit: ExitEwSav("Dominion"));
            EwSavCastEnd(id + 0x32u, 5.1f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        }
    }

    // =========================================================================
    // P9S Kokytos
    // =========================================================================
    private void BuildP9SKokytos()
    {
        P9SGluttonysAugur(0u, 6.5f);

        P9SRavening(0x100000u, 8.4f, 33048u, false, false);
        P9SDualityOfDeath(0x110000u, 10.0f);
        P9STripleDualspell(0x120000u, 5.2f);

        P9SRavening(0x200000u, 16.1f, 33049u, true, false);
        P9SAscendantFist(0x210000u, 7.8f);
        P9SArchaicRockbreakerCombination(0x220000u, 7.4f);
        P9SGluttonysAugur(0x230000u, 1.0f);
        P9SAscendantFist(0x240000u, 5.8f);

        P9SRavening(0x300000u, 17.3f, 33147u, true, false);
        P9SLevinstrikeSummoning(0x310000u, 2.5f);
        P9SGluttonysAugur(0x320000u, 1.0f);

        P9SRavening(0x400000u, 13.6f, 33050u, false, true);
        P9SCharibdys(0x410000u, 2.5f);

        P9SRavening(0x500000u, 14.3f, 33147u, true, false);
        P9SDualityOfDeath(0x510000u, 7.9f);
        P9SArchaicRockbreakerDualspell(0x520000u, 1.0f);
        P9SGluttonysAugur(0x530000u, 0.3f);
        P9SChimericSuccession(0x540000u, 6.9f);
        P9SDualspell(0x550000u, 3.8f, true);

        P9SRavening(0x600000u, 11.0f, 33048u, false, false);
        P9SDualspell(0x610000u, 2.5f);
        P9SGluttonysAugur(0x620000u, 0.4f);
        P9SDualspell(0x630000u, 1.6f);
        P9SDualityOfDeath(0x640000u, 1.3f);
        P9SDualspell(0x650000u, 1.0f);
        P9SGluttonysAugur(0x660000u, 0.3f);

        P9SRavening(0x700000u, 16.8f, 33147u, false, false);
        EwSavCast(0x710000u, 33162u, 2.5f, 10f, "Enrage");

        void P9SGluttonysAugur(uint id, float delay)
        {
            EwSavCast(id, 33100u, delay, 5f);
            EwSavCond(id + 2u, 0.5f, "Raidwide", () => encounter.EwSavCount("GluttonysAugur") > 0,
                enter: EnterEwSav("GluttonysAugur"), exit: ExitEwSav("GluttonysAugur"), hints: ScriptTimelineHint.Raidwide);
        }

        void P9SRavening(uint id, float delay, uint aid, bool withUplift, bool shortCast)
        {
            EwSavCast(id, aid, delay, shortCast ? 3f : 4f,
                enter: withUplift ? EnterEwSav("Uplift") : null);
            EwSavCond(id + 2u, shortCast ? 7.8f : 6.6f, "Raidwide", () => encounter.EwSavCount("SoulSurge") > 0,
                enter: EnterEwSav("SoulSurge"), exit: ExitEwSav("SoulSurge"), hints: ScriptTimelineHint.Raidwide);
        }

        void P9SDualityOfDeath(uint id, float delay)
        {
            EwSavCastStart(id, 33105u, delay, enter: EnterEwSav("DualityOfDeath"));
            EwSavCastEnd(id + 1u, 5f);
            EwSavCond(id + 2u, 0.8f, "Tankbuster 1", () => encounter.EwSavCount("DualityOfDeath") >= 1,
                hints: ScriptTimelineHint.Tankbuster);
            EwSavCond(id + 3u, 2.3f, "Tankbuster 2", () => encounter.EwSavCount("DualityOfDeath") >= 2,
                exit: ExitEwSav("DualityOfDeath"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P9SDualspell(uint id, float delay, bool isTwoMinds = false, Action? extraExit = null)
        {
            EwSavCastMulti(id, [isTwoMinds ? 33156u : 33108u, isTwoMinds ? 33157u : 33109u], delay, isTwoMinds ? 7f : 5f,
                enter: EnterEwSav("DualspellFire", "DualspellLightning", "DualspellIce"));
            EwSavCond(id + 0x10u, isTwoMinds ? 1.2f : 7.8f, "Dualspell", () => encounter.EwSavCount("DualspellIce") > 0,
                exit: CombineEwSav(ExitEwSav("DualspellFire", "DualspellLightning", "DualspellIce"), extraExit),
                hints: ScriptTimelineHint.Raidwide);
        }

        void P9STripleDualspell(uint id, float delay)
        {
            P9SDualspell(id, delay);
            P9SDualspell(id + 0x1000u, 0.3f);
            P9SDualspell(id + 0x2000u, 0.3f);
        }

        void P9SAscendantFist(uint id, float delay)
            => EwSavCast(id, 33135u, delay, 5f, "Tankbuster swap", hints: ScriptTimelineHint.Tankbuster);

        void P9SArchaicRockbreaker(uint id, float delay)
        {
            EwSavCast(id, 33119u, delay, 5f,
                enter: EnterEwSav("ArchaicRockbreakerCenter", "ArchaicRockbreakerShockwave", "ArchaicRockbreakerPairs"),
                exit: ExitEwSav("ArchaicRockbreakerCenter"));
            EwSavCond(id + 0x10u, 1.5f, "Knockback", () => encounter.EwSavCount("ArchaicRockbreakerShockwave") > 0,
                exit: ExitEwSav("ArchaicRockbreakerShockwave"));
            EwSavCond(id + 0x20u, 1.3f, "Pairs", () => !encounter.p9sPairsActive,
                enter: EnterEwSav("ArchaicRockbreakerLine"),
                exit: ExitEwSav("ArchaicRockbreakerPairs"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void P9SArchaicRockbreakerCombination(uint id, float delay)
        {
            P9SArchaicRockbreaker(id, delay);

            EwSavCastMulti(id + 0x100u, [33127u, 33128u, 33129u, 33130u], 0.3f, 6f,
                enter: EnterEwSav("ArchaicRockbreakerCombination"));
            EwSavCond(id + 0x110u, 0.4f, "", () => encounter.EwSavCount("ArchaicRockbreakerLine") > 0,
                exit: ExitEwSav("ArchaicRockbreakerLine"));
            EwSavCond(id + 0x111u, 0.6f, "In/out", () => encounter.EwSavCount("ArchaicRockbreakerCombination") >= 1);
            EwSavCond(id + 0x120u, 3.1f, "Front/back", () => encounter.EwSavCount("ArchaicRockbreakerCombination") >= 2,
                enter: EnterEwSav("ArchaicRockbreakerLine"));
            EwSavCond(id + 0x130u, 2.9f, "Out/in", () => encounter.EwSavCount("ArchaicRockbreakerCombination") >= 3,
                exit: ExitEwSav("ArchaicRockbreakerLine", "ArchaicRockbreakerCombination"));

            EwSavCast(id + 0x200u, 33133u, 2.4f, 4f, enter: EnterEwSav("ArchaicDemolish"));
            EwSavCond(id + 0x210u, 1.2f, "Party stacks", () => !encounter.p9sDemolishActive,
                exit: ExitEwSav("ArchaicDemolish", "Uplift"), hints: ScriptTimelineHint.Raidwide);
        }

        void P9SArchaicRockbreakerDualspell(uint id, float delay)
        {
            P9SArchaicRockbreaker(id, delay);
            P9SDualspell(id + 0x100u, 2.3f, extraExit: ExitEwSav("ArchaicRockbreakerLine", "Uplift"));
        }

        void P9SLevinstrikeSummoning(uint id, float delay)
        {
            EwSavCast(id, 33148u, delay, 4f,
                enter: EnterEwSav("LevinstrikeSummoningIcemeld", "LevinstrikeSummoningFiremeld", "LevinstrikeSummoningShock"));
            EwSavCast(id + 0x10u, 33149u, 2.1f, 10f);
            Add(id + 0x20u, 0.1f, "Disappear", () => encounter.Primary?.Actor.Targetable == false,
                hints: ScriptTimelineHint.DowntimeStart);
            EwSavCond(id + 0x30u, 2.5f, "", () => encounter.EwSavCount("LevinstrikeSummoningShock") >= 1);
            EwSavCond(id + 0x31u, 2.3f, "", () => encounter.EwSavCount("LevinstrikeSummoningFiremeld") >= 1);
            EwSavCond(id + 0x32u, 0.2f, "", () => encounter.EwSavCount("LevinstrikeSummoningIcemeld") >= 1);
            EwSavCond(id + 0x33u, 0.8f, "Tower 1", () => encounter.p9sShockNumTowers >= 1);
            EwSavCond(id + 0x40u, 2.4f, "", () => encounter.EwSavCount("LevinstrikeSummoningShock") >= 2);
            EwSavCond(id + 0x41u, 2.3f, "", () => encounter.EwSavCount("LevinstrikeSummoningFiremeld") >= 2);
            EwSavCond(id + 0x42u, 0.3f, "", () => encounter.EwSavCount("LevinstrikeSummoningIcemeld") >= 2);
            EwSavCond(id + 0x43u, 0.8f, "Tower 2", () => encounter.p9sShockNumTowers >= 2);
            EwSavCond(id + 0x50u, 2.4f, "", () => encounter.EwSavCount("LevinstrikeSummoningShock") >= 3);
            EwSavCond(id + 0x51u, 2.3f, "", () => encounter.EwSavCount("LevinstrikeSummoningFiremeld") >= 3);
            EwSavCond(id + 0x52u, 0.3f, "", () => encounter.EwSavCount("LevinstrikeSummoningIcemeld") >= 3);
            EwSavCond(id + 0x53u, 0.8f, "Tower 3", () => encounter.p9sShockNumTowers >= 3);
            EwSavCond(id + 0x60u, 2.5f, "", () => encounter.EwSavCount("LevinstrikeSummoningShock") >= 4);
            EwSavCond(id + 0x61u, 2.3f, "", () => encounter.EwSavCount("LevinstrikeSummoningFiremeld") >= 4,
                exit: ExitEwSav("LevinstrikeSummoningFiremeld"));
            EwSavCond(id + 0x62u, 0.3f, "", () => encounter.EwSavCount("LevinstrikeSummoningIcemeld") >= 4,
                exit: ExitEwSav("LevinstrikeSummoningIcemeld"));
            EwSavCond(id + 0x63u, 0.8f, "Tower 4", () => encounter.p9sShockNumTowers >= 4,
                exit: ExitEwSav("LevinstrikeSummoningShock"));
            Add(id + 0x70u, 1.4f, "Reappear", () => encounter.Primary?.Actor.Targetable == true,
                hints: ScriptTimelineHint.DowntimeEnd);

            P9SDualspell(id + 0x1000u, 0.1f, true, ExitEwSav("Uplift"));
        }

        void P9SChimericSuccession(uint id, float delay)
        {
            EwSavCast(id, 33211u, delay, 5f);
            EwSavCastStartMulti(id + 0x10u, [34702u, 34703u], 7.5f, enter: EnterEwSav("ChimericSuccession"));
            EwSavCond(id + 0x20u, 3.3f, "Defamation 1", () => encounter.EwSavCount("ChimericSuccession") >= 1);
            EwSavCond(id + 0x21u, 3.0f, "Defamation 2", () => encounter.EwSavCount("ChimericSuccession") >= 2);
            EwSavCastEnd(id + 0x30u, 1.7f);
            EwSavCond(id + 0x31u, 0.4f, "Baited jump", () => !encounter.p9sChimericJumpActive);
            EwSavCond(id + 0x40u, 0.9f, "Defamation 3", () => encounter.EwSavCount("ChimericSuccession") >= 3);
            EwSavCastStartMulti(id + 0x50u, [34709u, 34710u], 1.2f);
            EwSavCond(id + 0x60u, 1.8f, "Defamation 4", () => encounter.EwSavCount("ChimericSuccession") >= 4,
                enter: EnterEwSav("SwingingKickFront", "SwingingKickRear"), exit: ExitEwSav("ChimericSuccession"));
            EwSavCastEnd(id + 0x70u, 1.2f, "Front/back cleave",
                exit: ExitEwSav("SwingingKickFront", "SwingingKickRear"));
        }

        void P9SCharibdys(uint id, float delay)
        {
            EwSavCast(id, 33136u, delay, 3f, enter: EnterEwSav("Charibdys"));
            EwSavCast(id + 0x10u, 33138u, 2.1f, 5f, enter: EnterEwSav("CometImpact"));
            EwSavCond(id + 0x20u, 1.1f, "Proximity", () => encounter.EwSavCount("CometImpact") > 0,
                exit: ExitEwSav("CometImpact"));

            EwSavCastStart(id + 0x100u, 33143u, 3.1f,
                enter: EnterEwSav("Comet", "CometBurst", "BeastlyBile", "Thunderbolt"));
            EwSavCastEnd(id + 0x101u, 5f);
            EwSavCast(id + 0x110u, 33145u, 2.1f, 3f);
            EwSavCond(id + 0x120u, 1.0f, "Proteans 1", () => encounter.EwSavCount("Thunderbolt") > 0);
            EwSavCond(id + 0x121u, 0.9f, "Stack 1", () => encounter.EwSavCount("BeastlyBile") >= 1);
            EwSavCast(id + 0x130u, 33145u, 1.3f, 3f);
            EwSavCond(id + 0x140u, 1.0f, "Proteans 2", () => encounter.EwSavCount("Thunderbolt") > 4,
                exit: ExitEwSav("Thunderbolt"));
            EwSavCond(id + 0x141u, 0.9f, "Stack 2", () => encounter.EwSavCount("BeastlyBile") >= 2,
                exit: ExitEwSav("BeastlyBile"));

            EwSavCastStart(id + 0x200u, 33141u, 2.4f, enter: EnterEwSav("EclipticMeteor"));
            EwSavCastEnd(id + 0x201u, 7f);
            EwSavCond(id + 0x210u, 1.9f, "LOS meteor", () => encounter.EwSavCount("EclipticMeteor") > 0,
                exit: ExitEwSav("EclipticMeteor"));

            EwSavCast(id + 0x300u, 33158u, 6.7f, 5f);
            EwSavCond(id + 0x310u, 1.0f, "Raidwide", () => encounter.EwSavCount("BeastlyFury") > 0,
                enter: EnterEwSav("BeastlyFury"), exit: ExitEwSav("BeastlyFury", "Comet", "CometBurst"),
                hints: ScriptTimelineHint.Raidwide);
        }
    }

    // =========================================================================
    // P10S Pandaemonium
    // =========================================================================
    private void BuildP10SPandaemonium()
    {
        P10SUltima(0u, 8.4f);
        P10SSoulGrasp(0x10000u, 4.2f);
        P10SDividingWings1(0x20000u, 2.8f);
        P10SWickedStepPandaemoniacPillars(0x30000u, 2.7f);
        P10SSilkspit(0x40000u, 2.0f);
        P10SDaemoniacBondsPandaemoniacMeltdownTouchdown(0x50000u, 1.4f);
        P10SUltima(0x60000u, 5.9f);
        P10SSoulGrasp(0x70000u, 4.2f);
        P10SDaemoniacBondsPandaemoniacTurrets(0x80000u, 7.5f);
        P10SUltima(0x90000u, 6.6f);
        P10SSoulGrasp(0xA0000u, 4.2f);
        P10SWickedStepSilkspit(0xB0000u, 7.5f);
        P10SDividingWings2(0xC0000u, 1.4f);
        P10SSoulGrasp(0xD0000u, 3.6f);
        P10SDividingWings3(0xE0000u, 11.6f);
        P10SUltima(0xF0000u, 13.2f);
        P10SSoulGrasp(0x100000u, 5.2f);
        P10SWickedStepEntanglingWeb(0x110000u, 10.7f);
        P10SPartedPlumesPandaemoniacRay(0x120000u, 6.7f);
        P10SSilkspit(0x130000u, 3.2f);
        P10SPandaemoniacPillarsTurrets(0x140000u, 2.4f, 33408u);
        P10SCirclesHolyPillars(0x150000u, 1.5f);
        P10SPandaemoniacMeltdown(0x160000u, 2.0f);
        P10SHarrowingHell(0x170000u, 17.1f, true);

        void P10SUltima(uint id, float delay)
            => EwSavCast(id, 33445u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void P10SSoulGrasp(uint id, float delay)
        {
            EwSavCastStart(id, 33439u, delay, enter: EnterEwSav("SoulGrasp"));
            EwSavCastEnd(id + 1u, 5f);
            EwSavCond(id + 0x10u, 0.8f, "Tankbuster hit 1", () => encounter.EwSavCount("SoulGrasp") >= 1, hints: ScriptTimelineHint.Tankbuster);
            EwSavCond(id + 0x11u, 1.6f, "", () => encounter.EwSavCount("SoulGrasp") >= 2, hints: ScriptTimelineHint.Tankbuster);
            EwSavCond(id + 0x12u, 1.6f, "", () => encounter.EwSavCount("SoulGrasp") >= 3, hints: ScriptTimelineHint.Tankbuster);
            EwSavCond(id + 0x13u, 1.6f, "Tankbuster hit 4", () => encounter.EwSavCount("SoulGrasp") >= 4,
                exit: ExitEwSav("SoulGrasp"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P10SCirclesHoly(uint id, float delay, Action? extraEnter = null, Action? extraExit = null)
            => EwSavCastMulti(id, [33446u, 33447u], delay, 4f, "In/out",
                enter: CombineEwSav(EnterEwSav("PandaemonsHoly", "CirclesOfPandaemonium"), extraEnter),
                exit: CombineEwSav(ExitEwSav("PandaemonsHoly", "CirclesOfPandaemonium"), extraExit));

        void P10SCirclesHolyPillars(uint id, float delay)
        {
            P10SCirclesHoly(id, delay, extraEnter: EnterEwSav("Imprisonment", "Cannonspawn", "PealOfDamnation"));
            EwSavCond(id + 0x10u, 0.7f, "Pillars", () => encounter.EwSavCount("Imprisonment") > 0,
                exit: ExitEwSav("PealOfDamnation", "Imprisonment", "Cannonspawn"));
        }

        void P10SWickedStep(uint id, float delay)
        {
            EwSavCast(id, 33433u, delay, 6f, enter: EnterEwSav("WickedStep"));
            EwSavCond(id + 0x10u, 1.1f, "Tower L", () => encounter.EwSavCount("WickedStep") >= 1, hints: ScriptTimelineHint.Tankbuster);
            EwSavCond(id + 0x20u, 2.4f, "Tower R", () => encounter.EwSavCount("WickedStep") >= 2,
                exit: ExitEwSav("WickedStep"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P10SEntanglingWeb(uint id, float delay)
        {
            EwSavCast(id, 34594u, delay, 3f);
            EwSavCond(id + 0x10u, 8f, "Web bait", () => encounter.p10sEntanglingWebCasters > 0,
                enter: EnterEwSav("EntanglingWebHints", "EntanglingWebAOE"),
                exit: ExitEwSav("EntanglingWebHints"));
            EwSavCond(id + 0x20u, 3f, "Web resolve", () => encounter.EwSavCount("EntanglingWebAOE") > 0,
                exit: ExitEwSav("EntanglingWebAOE"));
        }

        void P10SPandaemoniacPillarsTurrets(uint id, float delay, uint aid)
        {
            EwSavCast(id, aid, delay, 5f, enter: EnterEwSav("PandaemoniacPillars"));
            EwSavCond(id + 0x10u, 1.2f, "Towers", () => encounter.EwSavCount("PandaemoniacPillars") > 0,
                exit: ExitEwSav("PandaemoniacPillars"));
        }

        void P10SPandaemoniacMeltdown(uint id, float delay, Action? extraEnter = null, Action? extraExit = null)
        {
            EwSavCastStart(id, 33437u, delay, enter: CombineEwSav(extraEnter, EnterEwSav("PandaemoniacMeltdown")));
            EwSavCastEnd(id + 1u, 5f);
            EwSavCond(id + 2u, 0.6f, "Line stack/spread", () => encounter.EwSavCount("PandaemoniacMeltdown") > 0,
                exit: CombineEwSav(ExitEwSav("PandaemoniacMeltdown"), extraExit));
        }

        void P10STouchdown(uint id, float delay)
        {
            EwSavCast(id, 33421u, delay, 8f, enter: EnterEwSav("Touchdown"));
            EwSavCond(id + 2u, 1f, "", () => encounter.EwSavCount("Touchdown") > 0, exit: ExitEwSav("Touchdown"));
        }

        void P10SSilkspit(uint id, float delay)
        {
            EwSavCast(id, 33404u, delay, 3f);
            EwSavCond(id + 0x10u, 1.9f, "", () => encounter.p10sSilkspitActive, enter: EnterEwSav("Silkspit"));
            EwSavCond(id + 0x20u, 8.1f, "Silkspit", () => !encounter.p10sSilkspitActive,
                exit: ExitEwSav("Silkspit"), hints: ScriptTimelineHint.Raidwide);
        }

        void P10SDaemoniacBondsCast(uint id, float delay)
            => EwSavCast(id, 33441u, delay, 3f, enter: EnterEwSav("DaemoniacBonds"));

        void P10SDaemoniacBondsResolve(uint id, float delay)
        {
            EwSavCond(id, delay, "Stack/spread", () => encounter.p10sDaemoniacNumMechanics >= 1);
            EwSavCond(id + 1u, 3f, "Spread/stack", () => encounter.p10sDaemoniacNumMechanics >= 2,
                exit: ExitEwSav("DaemoniacBonds"));
        }

        void P10SPandaemoniacRay(uint id, float delay)
        {
            EwSavCastMulti(id, [33417u, 33419u], delay, 5f, enter: EnterEwSav("PandaemoniacRay"));
            EwSavCond(id + 2u, 0.2f, "Half-room cleave", () => encounter.EwSavCount("PandaemoniacRay") > 0,
                exit: ExitEwSav("PandaemoniacRay"));
            EwSavCond(id + 0x10u, 3.6f, "Lines", () => encounter.EwSavCount("JadePassage") > 0,
                enter: EnterEwSav("JadePassage"), exit: ExitEwSav("JadePassage"));
        }

        void P10SPartedPlumesPandaemoniacRay(uint id, float delay)
        {
            EwSavCast(id, 33429u, delay, 3f);
            EwSavCastStartMulti(id + 0x10u, [33417u, 33419u], 7.3f,
                enter: EnterEwSav("PartedPlumes", "PartedPlumesVoidzone"));
            EwSavCond(id + 0x20u, 0.5f, "Plumes start", () => encounter.EwSavCount("PartedPlumes") > 0,
                enter: EnterEwSav("PandaemoniacRay"));
            EwSavCond(id + 0x30u, 2.4f, "Plumes end", () => encounter.p10sPartedPlumesCasters == 0,
                exit: ExitEwSav("PartedPlumes", "PartedPlumesVoidzone"));
            EwSavCastEnd(id + 0x40u, 2.1f);
            EwSavCond(id + 0x41u, 0.2f, "Half-room cleave", () => encounter.EwSavCount("PandaemoniacRay") > 0,
                exit: ExitEwSav("PandaemoniacRay"));
            EwSavCastStartMulti(id + 0x50u, [33446u, 33447u], 3f, enter: EnterEwSav("JadePassage"));
            EwSavCond(id + 0x60u, 0.6f, "Lines", () => encounter.EwSavCount("JadePassage") > 0,
                enter: EnterEwSav("PandaemonsHoly", "CirclesOfPandaemonium"),
                exit: ExitEwSav("JadePassage"));
            EwSavCastEnd(id + 0x70u, 3.3f, "In/out",
                exit: ExitEwSav("PandaemonsHoly", "CirclesOfPandaemonium"));
        }

        void P10SWickedStepEntanglingWeb(uint id, float delay)
        {
            P10SWickedStep(id, delay);
            P10SEntanglingWeb(id + 0x1000u, 3.6f);
        }

        void P10SWickedStepPandaemoniacPillars(uint id, float delay)
        {
            P10SWickedStep(id, delay);
            P10SEntanglingWeb(id + 0x1000u, 4.7f);
            P10SPandaemoniacPillarsTurrets(id + 0x2000u, 1.4f, 33408u);
            P10SCirclesHolyPillars(id + 0x3000u, 1.5f);
        }

        void P10SWickedStepSilkspit(uint id, float delay)
        {
            P10SWickedStep(id, delay);

            EwSavCast(id + 0x1000u, 34594u, 4.7f, 3f);
            EwSavCastStart(id + 0x1010u, 33404u, 7.3f,
                enter: EnterEwSav("EntanglingWebHints", "EntanglingWebAOE"));
            EwSavCond(id + 0x1011u, 0.7f, "Web bait", () => encounter.p10sEntanglingWebCasters > 0,
                exit: ExitEwSav("EntanglingWebHints"));
            EwSavCastEnd(id + 0x1012u, 2.3f);
            EwSavCond(id + 0x1013u, 0.7f, "Web resolve", () => encounter.EwSavCount("EntanglingWebAOE") > 0,
                exit: ExitEwSav("EntanglingWebAOE"));
            EwSavCond(id + 0x1020u, 1.2f, "", () => encounter.p10sSilkspitActive, enter: EnterEwSav("Silkspit"));
            P10SDaemoniacBondsCast(id + 0x1030u, 4.2f);
            EwSavCond(id + 0x1040u, 0.8f, "Silkspit", () => !encounter.p10sSilkspitActive,
                exit: ExitEwSav("Silkspit"), hints: ScriptTimelineHint.Raidwide);

            P10SPandaemoniacPillarsTurrets(id + 0x2000u, 2.3f, 33408u);
            P10SCirclesHolyPillars(id + 0x3000u, 1.5f);

            EwSavCastStartMulti(id + 0x4000u, [33417u, 33419u], 2.0f, enter: () => encounter.P10SShowDaemoniacBonds());
            EwSavCond(id + 0x4010u, 4.4f, "Stack/spread", () => encounter.p10sDaemoniacNumMechanics >= 1,
                enter: EnterEwSav("PandaemoniacRay"));
            EwSavCastEnd(id + 0x4020u, 0.6f);
            EwSavCond(id + 0x4030u, 0.2f, "Half-room cleave", () => encounter.EwSavCount("PandaemoniacRay") > 0,
                exit: ExitEwSav("PandaemoniacRay"));
            EwSavCond(id + 0x4040u, 3.2f, "Spread/stack", () => encounter.p10sDaemoniacNumMechanics >= 2,
                enter: EnterEwSav("JadePassage"), exit: ExitEwSav("DaemoniacBonds"));
            EwSavCond(id + 0x4050u, 0.4f, "Lines", () => encounter.EwSavCount("JadePassage") > 0,
                exit: ExitEwSav("JadePassage"));
        }

        void P10SHarrowingHell(uint id, float delay, bool isEnrage, Action? extraExit = null)
        {
            EwSavCast(id, 33423u, delay, 5f);
            EwSavCond(id + 0x11u, 1.0f, "Hell start", () => encounter.EwSavCount("HarrowingHell") >= 1,
                enter: EnterEwSav("HarrowingHell"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x12u, 1.9f, "", () => encounter.EwSavCount("HarrowingHell") >= 2, hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x13u, 1.7f, "", () => encounter.EwSavCount("HarrowingHell") >= 3, hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x14u, 1.7f, "", () => encounter.EwSavCount("HarrowingHell") >= 4, hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x15u, 1.7f, "", () => encounter.EwSavCount("HarrowingHell") >= 5, hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x16u, 1.5f, "", () => encounter.EwSavCount("HarrowingHell") >= 6, hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x17u, 1.4f, "", () => encounter.EwSavCount("HarrowingHell") >= 7, hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x18u, 1.3f, "", () => encounter.EwSavCount("HarrowingHell") >= 8, hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x20u, 3.9f, isEnrage ? "Enrage" : "Hell resolve", () => encounter.EwSavCount("HarrowingHell") >= 9,
                exit: CombineEwSav(ExitEwSav("HarrowingHell"), extraExit), hints: ScriptTimelineHint.Raidwide);
        }

        void P10SDividingWings1(uint id, float delay)
        {
            EwSavCast(id, 33431u, delay, 3f);
            EwSavCast(id + 0x10u, 34595u, 3.2f, 3f);
            EwSavCond(id + 0x20u, 7.7f, "Tethers", () => encounter.EwSavCount("DividingWings") > 0,
                enter: EnterEwSav("DividingWings", "SteelWebStack"), exit: ExitEwSav("DividingWings"));
            EwSavCond(id + 0x30u, 0.3f, "Web", () => !encounter.p10sSteelWebActive,
                enter: EnterEwSav("SteelWebTethers"), exit: ExitEwSav("SteelWebStack"));
            P10SCirclesHoly(id + 0x1000u, 6.1f, extraExit: ExitEwSav("SteelWebTethers"));
        }

        void P10SDividingWings2(uint id, float delay)
        {
            EwSavCast(id, 33431u, delay, 3f, enter: EnterEwSav("DividingWings"));
            EwSavCast(id + 0x10u, 34595u, 3.2f, 3f, enter: EnterEwSav("SteelWebStack"));
            EwSavCast(id + 0x20u, 33421u, 4.1f, 8f, enter: EnterEwSav("Touchdown"));
            EwSavCond(id + 0x30u, 0.6f, "Tethers", () => encounter.EwSavCount("DividingWings") > 0,
                exit: ExitEwSav("DividingWings"));
            EwSavCond(id + 0x40u, 0.3f, "Web", () => !encounter.p10sSteelWebActive,
                enter: EnterEwSav("SteelWebTethers"), exit: ExitEwSav("SteelWebStack"));
            EwSavCond(id + 0x50u, 0.1f, "", () => encounter.EwSavCount("Touchdown") > 0,
                exit: ExitEwSav("Touchdown"));
            P10SPandaemoniacMeltdown(id + 0x1000u, 12.5f, extraExit: ExitEwSav("SteelWebTethers"));
        }

        void P10SDividingWings3(uint id, float delay)
        {
            EwSavCast(id, 33431u, delay, 3f);
            EwSavCast(id + 0x10u, 34596u, 3.2f, 3f);

            EwSavCastStart(id + 0x100u, 33446u, 4.1f,
                enter: EnterEwSav("DividingWings", "SteelWebStack", "EntanglingWebHints", "EntanglingWebAOE"));
            EwSavCond(id + 0x110u, 3.5f, "Tethers", () => encounter.EwSavCount("DividingWings") > 0,
                enter: EnterEwSav("PandaemonsHoly"), exit: ExitEwSav("DividingWings"));
            EwSavCond(id + 0x120u, 0.4f, "Web stack & bait 1", () => !encounter.p10sSteelWebActive,
                enter: EnterEwSav("SteelWebTethers"), exit: ExitEwSav("SteelWebStack"));
            EwSavCastEnd(id + 0x130u, 0.1f, exit: ExitEwSav("PandaemonsHoly"));
            EwSavCond(id + 0x140u, 2.8f, "", () => encounter.EwSavCount("EntanglingWebAOE") > 0);

            EwSavCastStart(id + 0x200u, 33441u, 1.3f);
            EwSavCond(id + 0x210u, 1.7f, "Web bait 2", () => encounter.p10sEntanglingWebCasters > 0,
                exit: ExitEwSav("EntanglingWebHints"));
            EwSavCastEnd(id + 0x220u, 1.3f);
            EwSavCond(id + 0x230u, 1.7f, "", () => encounter.p10sEntanglingWebCasters == 0,
                enter: EnterEwSav("DaemoniacBonds"), exit: ExitEwSav("EntanglingWebAOE"));

            P10SHarrowingHell(id + 0x300u, 4.6f, false,
                CombineEwSav(ExitEwSav("SteelWebTethers"), () => encounter.P10SShowDaemoniacBonds()));

            P10SDaemoniacBondsResolve(id + 0x400u, 5.4f);
        }

        void P10SDaemoniacBondsPandaemoniacMeltdownTouchdown(uint id, float delay)
        {
            P10SDaemoniacBondsCast(id, delay);
            P10SPandaemoniacMeltdown(id + 0x100u, 4.2f, extraExit: () => encounter.P10SShowDaemoniacBonds());
            P10STouchdown(id + 0x200u, 3.6f);
            P10SDaemoniacBondsResolve(id + 0x300u, 0.5f);
        }

        void P10SDaemoniacBondsPandaemoniacTurrets(uint id, float delay)
        {
            P10SDaemoniacBondsCast(id, delay);
            P10SPandaemoniacPillarsTurrets(id + 0x100u, 4.2f, 34735u);
            EwSavCond(id + 0x200u, 10.7f, "Knockback 1", () => encounter.EwSavCount("Turrets") > 0,
                enter: EnterEwSav("Turrets"));
            EwSavCond(id + 0x201u, 4.5f, "Knockback 2", () => encounter.EwSavCount("Turrets") > 2);
            EwSavCond(id + 0x202u, 4.5f, "Knockback 3", () => encounter.EwSavCount("Turrets") > 4);
            EwSavCond(id + 0x203u, 4.5f, "Knockback 4", () => encounter.EwSavCount("Turrets") > 6,
                exit: CombineEwSav(ExitEwSav("Turrets"), () => encounter.P10SShowDaemoniacBonds()));
            P10SDaemoniacBondsResolve(id + 0x300u, 4.3f);
            P10SPandaemoniacRay(id + 0x400u, 1.8f);
        }
    }

    // =========================================================================
    // P11S Themis
    // =========================================================================
    private void BuildP11SThemis()
    {
        P11SEunomia(0u, 10.2f);
        P11SDike(0x10000u, 3.2f);
        P11SJuryOverruling(0x20000u, 7.2f);
        P11SUpheldOverruling(0x30000u, 6.2f);
        P11SDivisiveOverruling(0x40000u, 7.3f);
        P11SStyx(0x50000u, 4.3f, 5);
        P11SArcaneRevelationMirrors(0x60000u, 10.4f);
        P11SShadowedMessengers(0x70000u, 22.9f);
        P11SStyx(0x80000u, 3.1f, 6);
        P11SLightstream(0x90000u, 8.2f);
        P11SEunomia(0xA0000u, 7.2f);
        P11SUpheldOverruling(0xB0000u, 7.2f);
        P11SDarkAndLight(0xC0000u, 14.3f);
        P11SStyx(0xD0000u, 3.3f, 7);
        P11SDike(0xE0000u, 5.1f);
        P11SDarkCurrent(0xF0000u, 15.4f);
        P11SJuryOverruling(0x100000u, 2.6f);
        P11SUpheldOverruling(0x110000u, 6.2f);
        P11SDivisiveOverruling(0x120000u, 9.3f);
        P11SEunomia(0x130000u, 8.2f);
        P11SLetterOfTheLaw(0x140000u, 22.4f);
        P11SStyx(0x150000u, 3.6f, 8);
        P11SLightstream(0x160000u, 7.2f);
        P11SDike(0x170000u, 9.2f);
        P11SJuryOverruling(0x180000u, 10.1f);
        P11SEunomia(0x190000u, 6.1f);
        EwSavCast(0x1A0000u, 33324u, 6.5f, 10f, "Enrage");

        void P11SEunomia(uint id, float delay)
            => EwSavCast(id, 33323u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

        void P11SDike(uint id, float delay)
        {
            EwSavCast(id, 33325u, delay, 7f, "Tankbuster 1", enter: EnterEwSav("Dike"), hints: ScriptTimelineHint.Tankbuster);
            EwSavCond(id + 2u, 3.1f, "Tankbuster 2", () => encounter.EwSavCount("Dike") > 0,
                exit: ExitEwSav("Dike"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P11SStyx(uint id, float delay, int numCasts)
        {
            EwSavCast(id, 33303u, delay, 5f, "Stack hit 1", enter: EnterEwSav("Styx"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x10u, 1.1f * numCasts - 1.0f, $"Stack hit {numCasts}", () => encounter.EwSavCount("Styx") >= numCasts,
                exit: ExitEwSav("Styx"), hints: ScriptTimelineHint.Raidwide);
        }

        void P11SJuryOverrulingResolve(uint id, float delay)
        {
            EwSavCastEnd(id, delay, enter: EnterEwSav("JuryOverrulingProtean"));
            EwSavCond(id + 0x10u, 1.8f, "Proteans", () => encounter.EwSavCount("JuryOverrulingProtean") > 0,
                enter: EnterEwSav("InevitableLawSentence"), exit: ExitEwSav("JuryOverrulingProtean"));
            EwSavCond(id + 0x20u, 4.2f, "Circles/donuts + Party/pair stacks", () => !encounter.p11sLawSentenceActive,
                enter: EnterEwSav("IllusoryGlare", "IllusoryGloom"),
                exit: ExitEwSav("IllusoryGlare", "IllusoryGloom", "InevitableLawSentence"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void P11SJuryOverruling(uint id, float delay)
        {
            EwSavCastStartMulti(id, [33254u, 33255u], delay);
            P11SJuryOverrulingResolve(id + 0x100u, 6f);
        }

        void P11SUpheldOverruling(uint id, float delay)
        {
            EwSavCastMulti(id, [34771u, 34772u], delay, 7.3f, enter: EnterEwSav("UpheldOverruling"));
            EwSavCond(id + 0x10u, 0.4f, "Stack/away from tank", () => !encounter.p11sUpheldActive,
                enter: EnterEwSav("InevitableLawSentence"), exit: ExitEwSav("UpheldOverruling"));
            EwSavCond(id + 0x20u, 4.2f, "In/out + Party/pair stacks", () => !encounter.p11sLawSentenceActive,
                enter: EnterEwSav("LightburstBoss", "DarkPerimeterBoss"),
                exit: ExitEwSav("LightburstBoss", "DarkPerimeterBoss", "InevitableLawSentence"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void P11SDivisiveOverrulingResolve(uint id, float delay)
        {
            EwSavCond(id, delay, "Narrow line", () => encounter.EwSavCount("DivisiveOverruling") > 0);
            EwSavCond(id + 1u, 2.6f, "Wide line/sides", () => encounter.EwSavCount("DivisiveOverruling") > 1,
                exit: ExitEwSav("DivisiveOverruling"));
            EwSavCond(id + 0x10u, 0.1f, "Party/pair stacks", () => !encounter.p11sLawSentenceActive,
                exit: ExitEwSav("InevitableLawSentence"), hints: ScriptTimelineHint.Raidwide);
        }

        void P11SDivisiveOverruling(uint id, float delay)
        {
            EwSavCastMulti(id, [33260u, 33261u], delay, 6.3f,
                enter: EnterEwSav("InevitableLawSentence", "DivisiveOverruling"));
            P11SDivisiveOverrulingResolve(id + 0x100u, 1.9f);
        }

        void P11SArcaneRevelationMirrors(uint id, float delay)
        {
            EwSavCastMulti(id, [33293u, 33294u], delay, 5f, enter: EnterEwSav("ArcaneRevelation"));
            EwSavCastMulti(id + 0x10u, [34692u, 34693u], 2.1f, 5f,
                enter: EnterEwSav("InevitableLawSentence", "DismissalOverruling"));
            EwSavCond(id + 0x20u, 0.5f, "Knockback", () => encounter.EwSavCount("DismissalOverruling") > 0,
                exit: ExitEwSav("DismissalOverruling"));
            EwSavCond(id + 0x30u, 2f, "Mirrors", () => encounter.EwSavCount("ArcaneRevelation") > 0,
                exit: ExitEwSav("ArcaneRevelation"));
            EwSavCond(id + 0x40u, 3.0f, "In/out + Party/pair stacks", () => !encounter.p11sLawSentenceActive,
                enter: EnterEwSav("InnerLight", "OuterDark"),
                exit: ExitEwSav("InnerLight", "OuterDark", "InevitableLawSentence"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void P11SShadowedMessengers(uint id, float delay)
        {
            EwSavCast(id, 33305u, delay, 4f);
            EwSavCond(id + 0x10u, 5.2f, "", () => encounter.p11sDivisiveAoesCount > 0,
                enter: EnterEwSav("DivisiveOverruling"));
            EwSavCastStartMulti(id + 0x20u, [34739u, 34740u], 4.0f);
            EwSavCond(id + 0x30u, 5.2f, "Clone lines 1", () => encounter.EwSavCount("DivisiveOverruling") > 0);
            EwSavCastEnd(id + 0x40u, 2.6f, enter: EnterEwSav("InevitableLawSentence"));
            EwSavCond(id + 0x50u, 0.6f, "Clone lines 2", () => encounter.EwSavCount("DivisiveOverruling") > 2);
            EwSavCond(id + 0x60u, 1.3f, "Narrow line", () => encounter.EwSavCount("DivisiveOverruling") > 5);
            EwSavCond(id + 0x70u, 2.6f, "Wide line/sides", () => encounter.EwSavCount("DivisiveOverruling") > 6,
                exit: ExitEwSav("DivisiveOverruling"));
            EwSavCond(id + 0x80u, 0.1f, "Party/pair stacks", () => !encounter.p11sLawSentenceActive,
                exit: ExitEwSav("InevitableLawSentence"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x100u, 5.4f, "Stack away from tank", () => !encounter.p11sUpheldActive,
                enter: EnterEwSav("UpheldOverruling"), exit: ExitEwSav("UpheldOverruling"));
            EwSavCastStartMulti(id + 0x110u, [33254u, 33255u], 3.8f,
                enter: EnterEwSav("LightburstClone", "DarkPerimeterClone"));
            EwSavCond(id + 0x120u, 0.3f, "Circle + donut", () => encounter.EwSavCount("DarkPerimeterClone") > 0,
                exit: ExitEwSav("LightburstClone", "DarkPerimeterClone"));
            P11SJuryOverrulingResolve(id + 0x200u, 5.7f);
        }

        void P11SLightstream(uint id, float delay)
        {
            EwSavCast(id, 33283u, delay, 4f);
            EwSavCond(id + 0x10u, 12.2f, "Rotating orbs start", () => encounter.EwSavCount("Lightstream") > 0,
                enter: EnterEwSav("Lightstream"));
            EwSavCastStartMulti(id + 0x20u, [33260u, 33261u], 0.6f);
            EwSavCond(id + 0x30u, 5.8f, "", () => encounter.EwSavCount("Lightstream") >= 21,
                enter: EnterEwSav("InevitableLawSentence", "DivisiveOverruling"),
                exit: ExitEwSav("Lightstream"), maxOverdue: 2f);
            EwSavCastEnd(id + 0x40u, 0.5f);
            P11SDivisiveOverrulingResolve(id + 0x100u, 1.9f);
        }

        void P11SDarkAndLight(uint id, float delay)
        {
            EwSavCast(id, 33278u, delay, 4f, enter: EnterEwSav("DarkAndLight"));
            EwSavCastMulti(id + 0x1000u, [33295u, 33296u], 8.2f, 5f, enter: EnterEwSav("ArcaneRevelation"));
            EwSavCond(id + 0x1010u, 9.7f, "Spheres", () => encounter.EwSavCount("ArcaneRevelation") > 0,
                enter: () => encounter.P11SHideDarkAndLightSafespots(),
                exit: ExitEwSav("ArcaneRevelation"));
            P11SJuryOverruling(id + 0x2000u, 0.5f);
            P11SDivisiveOverruling(id + 0x3000u, 6.2f);
            EwSavCast(id + 0x4000u, 33282u, 3.2f, 4f, "Tethers resolve", exit: ExitEwSav("DarkAndLight"));
        }

        void P11SDarkCurrent(uint id, float delay)
        {
            EwSavCast(id, 33284u, delay, 4f, enter: EnterEwSav("DarkCurrent"));
            EwSavCastStart(id + 0x10u, 33321u, 5.2f);
            EwSavCond(id + 0x11u, 2.9f, "Rotating aoe start", () => encounter.EwSavCount("DarkCurrent") > 0,
                enter: EnterEwSav("BlindingLight"));
            EwSavCastEnd(id + 0x12u, 2.1f, "Spreads",
                exit: ExitEwSav("BlindingLight"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x20u, 5.5f, "Rotating aoe end", () => encounter.EwSavCount("DarkCurrent") >= 24,
                exit: ExitEwSav("DarkCurrent"));
        }

        void P11SLetterOfTheLaw(uint id, float delay)
        {
            EwSavCast(id, 34770u, delay, 4f);
            EwSavCastMulti(id + 0x10u, [33297u, 33298u], 2.1f, 5f,
                enter: EnterEwSav("ArcaneRevelation", "UpheldOverruling"));
            EwSavCast(id + 0x20u, 33318u, 6.2f, 3f);
            EwSavCond(id + 0x30u, 0.5f, "Mirrors + spheres", () => encounter.EwSavCount("ArcaneRevelation") > 0,
                exit: ExitEwSav("ArcaneRevelation"));
            EwSavCond(id + 0x40u, 2.5f, "Stack away from tank", () => !encounter.p11sUpheldActive,
                exit: ExitEwSav("UpheldOverruling"));
            EwSavCond(id + 0x50u, 4.1f, "Circle + donut", () => encounter.EwSavCount("DarkPerimeterClone") > 0,
                enter: EnterEwSav("LightburstClone", "DarkPerimeterClone"),
                exit: ExitEwSav("LightburstClone", "DarkPerimeterClone"));
            EwSavCond(id + 0x60u, 4.9f, "Towers", () => encounter.EwSavCount("HeartOfJudgment") > 0,
                enter: EnterEwSav("HeartOfJudgment"), exit: ExitEwSav("HeartOfJudgment"));
            EwSavCond(id + 0x70u, 3.4f, "Clone lines 1", () => encounter.EwSavCount("DivisiveOverruling") > 0,
                enter: EnterEwSav("DivisiveOverruling"));
            EwSavCastStartMulti(id + 0x80u, [34692u, 34693u], 0.7f);
            EwSavCond(id + 0x90u, 2.5f, "Clone lines 2", () => encounter.EwSavCount("DivisiveOverruling") > 2,
                exit: ExitEwSav("DivisiveOverruling"));
            EwSavCastEnd(id + 0xA0u, 2.5f, enter: EnterEwSav("DismissalOverruling", "InevitableLawSentence"));
            EwSavCond(id + 0xB0u, 0.5f, "Knockback", () => encounter.EwSavCount("DismissalOverruling") > 0,
                exit: ExitEwSav("DismissalOverruling"));
            EwSavCond(id + 0xC0u, 5.1f, "In/out + Party/pair stacks", () => !encounter.p11sLawSentenceActive,
                enter: EnterEwSav("InnerLight", "OuterDark"),
                exit: ExitEwSav("InnerLight", "OuterDark", "InevitableLawSentence"),
                hints: ScriptTimelineHint.Raidwide);
        }
    }

    // =========================================================================
    // P12S1 Athena
    // =========================================================================
    private void BuildP12S1Athena()
    {
        P12S1OnTheSoul(0u, 6.2f);
        P12S1TrinityOfSoulsWhiteFlame(0x10000u, 7.2f);
        P12S1EngravementOfSouls1(0x20000u, 11.7f);
        P12S1OnTheSoul(0x30000u, 2.0f);
        P12S1Glaukopis(0x40000u, 3.2f);
        P12S1SuperchainTheory1(0x50000u, 11.2f);
        P12S1TrinityOfSouls(0x60000u, 1.0f);
        P12S1Dialogos(0x70000u, 3.3f);
        P12S1OnTheSoul(0x80000u, 1.6f);
        P12S1EngravementOfSouls3(0x90000u, 13.6f);
        P12S1Glaukopis(0xA0000u, 7.2f);
        P12S1Palladion(0xB0000u, 22.2f);
        P12S1SuperchainTheory2A(0xC0000u, 14.5f);
        P12S1Dialogos(0xD0000u, 1.0f);
        P12S1OnTheSoul(0xE0000u, 1.6f);
        P12S1SuperchainTheory2B(0xF0000u, 9.6f);
        P12S1OnTheSoul(0x100000u, 3.2f);
        EwSavCond(0x110000u, 8.0f, "Enrage", () => encounter.Primary?.Actor.Targetable == false);

        void P12S1OnTheSoul(uint id, float delay, Action? extraExit = null)
            => EwSavCast(id, 33540u, delay, 5f, "Raidwide", exit: extraExit, hints: ScriptTimelineHint.Raidwide);

        void P12S1Glaukopis(uint id, float delay)
        {
            EwSavCast(id, 33532u, delay, 5f, enter: EnterEwSav("Glaukopis"));
            EwSavCond(id + 0x10u, 0.1f, "Tankbuster 1", () => encounter.EwSavCount("Glaukopis") >= 1, hints: ScriptTimelineHint.Tankbuster);
            EwSavCond(id + 0x11u, 3.2f, "Tankbuster 2", () => encounter.EwSavCount("Glaukopis") >= 2,
                exit: ExitEwSav("Glaukopis"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P12S1Dialogos(uint id, float delay)
        {
            EwSavCastMulti(id, [33534u, 33535u], delay, 5f, enter: EnterEwSav("Dialogos"));
            EwSavCond(id + 0x10u, 0.3f, "Tankbuster in/out", () => encounter.EwSavCount("Dialogos") >= 1, hints: ScriptTimelineHint.Tankbuster);
            EwSavCond(id + 0x11u, 1f, "Party stack out/in", () => encounter.EwSavCount("Dialogos") >= 2,
                exit: ExitEwSav("Dialogos"), hints: ScriptTimelineHint.Raidwide);
        }

        void P12S1TrinityOfSoulsCast(uint id, float delay)
            => EwSavCastMulti(id, [33505u, 33506u, 33511u, 33512u], delay, 10f, "Wings 1",
                enter: EnterEwSav("TrinityOfSouls"));

        void P12S1TrinityOfSoulsResolve(uint id, float delay)
        {
            EwSavCond(id, delay, "Wings 2", () => encounter.EwSavCount("TrinityOfSouls") >= 2);
            EwSavCond(id + 1u, 2.6f, "Wings 3", () => encounter.EwSavCount("TrinityOfSouls") >= 3,
                exit: ExitEwSav("TrinityOfSouls"));
        }

        void P12S1TrinityOfSouls(uint id, float delay)
        {
            P12S1TrinityOfSoulsCast(id, delay);
            P12S1TrinityOfSoulsResolve(id + 0x10u, 2.6f);
        }

        void P12S1TrinityOfSoulsWhiteFlame(uint id, float delay)
        {
            EwSavCast(id, 33517u, delay, 3f, enter: CombineEwSav(EnterEwSav("WhiteFlame"), () => encounter.P12S1EnableWhiteFlame()));
            P12S1TrinityOfSoulsCast(id + 0x10u, 5.6f);
            EwSavCond(id + 0x20u, 0.8f, "Baits 1", () => encounter.EwSavCount("WhiteFlame") > 0);
            P12S1TrinityOfSoulsResolve(id + 0x30u, 1.8f);
            EwSavCond(id + 0x40u, 0.7f, "Baits 2", () => encounter.EwSavCount("WhiteFlame") > 4,
                exit: ExitEwSav("WhiteFlame"));
        }

        void P12S1EngravementOfSouls1(uint id, float delay)
        {
            EwSavCast(id, 33517u, delay, 3f);
            EwSavCast(id + 0x10u, 33541u, 3.7f, 4f);
            EwSavCond(id + 0x20u, 9.9f, "Tethers", () => encounter.EwSavCount("EngravementOfSoulsTethers") > 0,
                enter: EnterEwSav("EngravementOfSoulsTethers", "EngravementOfSouls1Spread", "EngravementOfSoulsTowers"));
            EwSavCond(id + 0x30u, 1f, "Tower baits", () => !encounter.p12s1Engravement1Active,
                exit: ExitEwSav("EngravementOfSouls1Spread"));
            EwSavCond(id + 0x40u, 1f, "", () => encounter.p12s1TowersStarted,
                enter: EnterEwSav("RayOfLight"));
            EwSavCond(id + 0x41u, 2f, "Towers", () => encounter.EwSavCount("EngravementOfSoulsTowers") > 0,
                exit: ExitEwSav("EngravementOfSoulsTowers", "EngravementOfSoulsTethers"));
            EwSavCond(id + 0x50u, 3f, "Lines", () => encounter.EwSavCount("RayOfLight") > 0,
                exit: ExitEwSav("RayOfLight"));
        }

        void P12S1SuperchainTheory1(uint id, float delay)
        {
            EwSavCast(id, 33498u, delay, 5f, enter: EnterEwSav("SuperchainTheory1"));
            EwSavCast(id + 0x10u, 33541u, 3.2f, 4f);
            EwSavCond(id + 0x20u, 5.1f, "Chain 1", () => encounter.EwSavCount("SuperchainTheory1") >= 2);
            EwSavCond(id + 0x30u, 7.0f, "Chain 2", () => encounter.EwSavCount("SuperchainTheory1") >= 4,
                enter: EnterEwSav("EngravementOfSouls2Lines"));
            EwSavCond(id + 0x31u, 0.3f, "Rays", () => encounter.EwSavCount("EngravementOfSouls2Lines") > 0,
                exit: ExitEwSav("EngravementOfSouls2Lines"));
            EwSavCond(id + 0x40u, 4.7f, "Chain 3 first", () => encounter.EwSavCount("SuperchainTheory1") >= 5);
            EwSavCond(id + 0x41u, 2.0f, "Chain 3 second", () => encounter.EwSavCount("SuperchainTheory1") >= 6,
                enter: EnterEwSav("EngrameventOfSouls2Spread"),
                exit: ExitEwSav("SuperchainTheory1"));
            EwSavCond(id + 0x50u, 1.5f, "Tower baits", () => encounter.EwSavCount("EngrameventOfSouls2Spread") > 0,
                enter: EnterEwSav("EngravementOfSoulsTowers"));
            EwSavCond(id + 0x51u, 1.0f, "", () => encounter.p12s1TowersStarted);
            EwSavCond(id + 0x52u, 0.7f, "Spreads", () => !encounter.p12s1Engravement2SpreadActive,
                exit: ExitEwSav("EngrameventOfSouls2Spread"));
            EwSavCond(id + 0x60u, 1.3f, "Towers", () => encounter.EwSavCount("EngravementOfSoulsTowers") > 0,
                exit: ExitEwSav("EngravementOfSoulsTowers"));
        }

        void P12S1EngravementOfSouls3(uint id, float delay)
        {
            EwSavCast(id, 33517u, delay, 3f);
            EwSavCast(id + 0x10u, 33541u, 3.2f, 4f,
                enter: EnterEwSav("EngravementOfSouls3Hints", "EngravementOfSoulsTethers"));
            EwSavCast(id + 0x20u, 33503u, 3.2f, 7f, "Fixed towers",
                enter: EnterEwSav("UnnaturalEnchainment", "EngravementOfSouls3Shock", "WhiteFlame"),
                exit: ExitEwSav("EngravementOfSouls3Shock"));
            EwSavCond(id + 0x30u, 1.3f, "Destroy platforms + Tethers", () => encounter.EwSavCount("EngravementOfSoulsTethers") > 0);
            EwSavCond(id + 0x40u, 3.7f, "Cross/plus bait", () => encounter.p12s1CrossSaltireCasters > 0,
                enter: EnterEwSav("EngravementOfSouls3Spread", "EngravementOfSoulsTowers", "TheosCrossSaltire"));
            EwSavCond(id + 0x41u, 3.0f, "Cross/plus resolve", () => encounter.EwSavCount("TheosCrossSaltire") > 0,
                enter: () => encounter.P12S1EnableWhiteFlame(),
                exit: ExitEwSav("TheosCrossSaltire"));
            EwSavCond(id + 0x42u, 0.3f, "Tower baits", () => !encounter.p12s1Engravement3SpreadActive,
                exit: ExitEwSav("EngravementOfSouls3Spread", "EngravementOfSoulsTethers"));
            EwSavCond(id + 0x43u, 0.8f, "Line baits", () => encounter.EwSavCount("WhiteFlame") > 0,
                exit: ExitEwSav("WhiteFlame"));
            EwSavCond(id + 0x50u, 0.2f, "", () => encounter.p12s1TowersStarted);
            EwSavCond(id + 0x51u, 2.0f, "Towers resolve", () => encounter.EwSavCount("EngravementOfSoulsTowers") > 0,
                exit: ExitEwSav("EngravementOfSoulsTowers", "EngravementOfSouls3Hints"));
            P12S1OnTheSoul(id + 0x1000u, 1.0f, extraExit: ExitEwSav("UnnaturalEnchainment"));
        }

        void P12S1Palladion(uint id, float delay)
        {
            EwSavCond(id, delay, "Raidwide", () => encounter.EwSavCount("UltimaBlade") > 0,
                enter: EnterEwSav("Palladion", "UltimaBlade"),
                exit: ExitEwSav("UltimaBlade"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x10u, 12.8f, "Disappear", () => encounter.Primary?.Actor.Targetable == false,
                enter: EnterEwSav("PalladionArena"));
            EwSavCast(id + 0x100u, 33525u, 2.4f, 8f, "Limit cut start",
                enter: EnterEwSav("PalladionShockwave", "PalladionStack", "PalladionVoidzone", "PalladionClearCut", "PalladionWhiteFlame"));
            EwSavCond(id + 0x200u, 21.8f, "Limit cut resolve", () => encounter.EwSavCount("PalladionShockwave") >= 8,
                exit: ExitEwSav("PalladionShockwave", "PalladionStack", "PalladionClearCut", "PalladionWhiteFlame", "Palladion"));
            EwSavCond(id + 0x300u, 9.2f, "Destroy platforms", () => encounter.EwSavCount("PalladionDestroyPlatforms") > 0,
                enter: EnterEwSav("PalladionDestroyPlatforms"),
                exit: ExitEwSav("PalladionVoidzone", "PalladionArena"));
            EwSavCond(id + 0x310u, 3.0f, "Reappear", () => encounter.Primary?.Actor.Targetable == true);
            EwSavCast(id + 0x400u, 33530u, 1.8f, 7f, "Raidwide",
                exit: ExitEwSav("PalladionDestroyPlatforms"), hints: ScriptTimelineHint.Raidwide);
        }

        void P12S1SuperchainTheory2A(uint id, float delay)
        {
            EwSavCast(id, 34554u, delay, 5f, enter: EnterEwSav("SuperchainTheory2A"));
            P12S1TrinityOfSoulsCast(id + 0x10u, 3.2f);
            P12S1TrinityOfSoulsResolve(id + 0x40u, 2.6f);
            EwSavCond(id + 0x50u, 3.4f, "Superchain 2A resolve", () => encounter.EwSavCount("SuperchainTheory2A") >= 7,
                exit: ExitEwSav("SuperchainTheory2A"));
        }

        void P12S1SuperchainTheory2B(uint id, float delay)
        {
            EwSavCast(id, 34555u, delay, 5f, enter: EnterEwSav("SuperchainTheory2B"));
            EwSavCast(id + 0x10u, 33517u, 3.2f, 3f);
            EwSavCastStart(id + 0x20u, 33539u, 5.2f);
            EwSavCond(id + 0x30u, 1.9f, "Chain 1 (donut + circle)", () => encounter.EwSavCount("SuperchainTheory2B") >= 2);
            EwSavCastEnd(id + 0x40u, 3.1f, "Middle line",
                enter: EnterEwSav("Parthenos"), exit: ExitEwSav("Parthenos"));
            EwSavCond(id + 0x50u, 3.9f, "Chain 2 (spread/pairs)", () => encounter.EwSavCount("SuperchainTheory2B") >= 4,
                enter: EnterEwSav("RayOfLight"));
            EwSavCond(id + 0x60u, 2.4f, "Lines", () => encounter.EwSavCount("RayOfLight") > 0,
                exit: ExitEwSav("RayOfLight"));
            EwSavCastStart(id + 0x70u, 33503u, 2.4f);
            EwSavCond(id + 0x80u, 4.2f, "Chain 3 (circles + spread/pairs)", () => encounter.EwSavCount("SuperchainTheory2B") >= 7,
                exit: ExitEwSav("SuperchainTheory2B"));
            EwSavCastEnd(id + 0x90u, 2.8f, enter: EnterEwSav("UnnaturalEnchainment"));
            EwSavCond(id + 0xA0u, 1.2f, "Destroy platforms", () => encounter.EwSavCount("UnnaturalEnchainment") > 0);
            P12S1OnTheSoul(id + 0x1000u, 2.0f, extraExit: ExitEwSav("UnnaturalEnchainment"));
        }
    }

    // =========================================================================
    // P12S2 Pallas Athena
    // =========================================================================
    private void BuildP12S2PallasAthena()
    {
        P12S2Ultima(0u, 6.2f);
        P12S2PalladianGrasp(0x10000u, 7.2f);
        P12S2Gaiaochos1(0x20000u, 6.1f);
        P12S2ClassicalConcepts1(0x30000u, 5.0f);
        P12S2Ultima(0x40000u, 1.6f);
        P12S2CrushHelm(0x50000u, 4.2f);
        P12S2CaloricTheory1(0x60000u, 6.1f);
        P12S2Ekpyrosis(0x70000u, 6.3f);
        P12S2Pangenesis(0x80000u, 7.2f);
        P12S2ClassicalConcepts2(0x90000u, 6.2f);
        P12S2Ultima(0xA0000u, 1.6f);
        P12S2CrushHelm(0xB0000u, 4.2f);
        P12S2CaloricTheory2(0xC0000u, 6.1f);
        P12S2Gaiaochos2(0xD0000u, 7.2f);
        EwSavCast(0xE0000u, 33609u, 13.8f, 15f, "Enrage");

        void P12S2Ultima(uint id, float delay, Action? extraExit = null)
            => EwSavCast(id, 34434u, delay, 5f, "Raidwide", exit: extraExit, hints: ScriptTimelineHint.Raidwide);

        void P12S2PalladianGraspResolve(uint id, float delay)
        {
            EwSavCond(id, delay, "Cleave 1", () => encounter.EwSavCount("PalladianGrasp") >= 1, hints: ScriptTimelineHint.Tankbuster);
            EwSavCast(id + 0x10u, 33563u, 2.1f, 1f);
            EwSavCond(id + 0x20u, 0.2f, "Cleave 2", () => encounter.EwSavCount("PalladianGrasp") >= 2,
                exit: ExitEwSav("PalladianGrasp"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P12S2PalladianGrasp(uint id, float delay)
        {
            EwSavCast(id, 33562u, delay, 5f, enter: EnterEwSav("PalladianGrasp"));
            P12S2PalladianGraspResolve(id + 0x100u, 0.2f);
        }

        void P12S2CrushHelm(uint id, float delay)
        {
            EwSavCast(id, 33559u, delay, 5f);
            EwSavCond(id + 0x10u, 4.0f, "Max vuln stacks", () => encounter.p12s2CrushSmallHits >= 4,
                enter: EnterEwSav("CrushHelm"));
            EwSavCond(id + 0x20u, 2.1f, "Tankbuster", () => encounter.p12s2CrushLargeHits > 0,
                exit: ExitEwSav("CrushHelm"), hints: ScriptTimelineHint.Tankbuster);
        }

        void P12S2EkpyrosisResolve(uint id, float delay)
        {
            EwSavCastEnd(id, delay);
            EwSavCond(id + 0x10u, 6.8f, "Exaflare", () => encounter.EwSavCount("EkpyrosisExaflare") > 0,
                enter: EnterEwSav("EkpyrosisProximityH", "EkpyrosisProximityV", "EkpyrosisExaflare"));
            EwSavCond(id + 0x20u, 1.0f, "Proximity",
                () => encounter.EwSavCount("EkpyrosisProximityH") > 0 || encounter.EwSavCount("EkpyrosisProximityV") > 0,
                exit: ExitEwSav("EkpyrosisProximityH", "EkpyrosisProximityV"));
            EwSavCond(id + 0x30u, 3.1f, "Spread", () => !encounter.p12s2EkpyrosisSpreadActive,
                enter: EnterEwSav("EkpyrosisSpread"), exit: ExitEwSav("EkpyrosisSpread"),
                hints: ScriptTimelineHint.Raidwide);
            P12S2Ultima(id + 0x40u, 3.3f, extraExit: ExitEwSav("EkpyrosisExaflare"));
        }

        void P12S2Ekpyrosis(uint id, float delay)
        {
            EwSavCastStart(id, 33566u, delay);
            P12S2EkpyrosisResolve(id + 0x100u, 4f);
        }

        void P12S2Gaiaochos1(uint id, float delay)
        {
            EwSavCast(id, 33574u, delay, 7f, "Raidwide + small arena 1 start",
                enter: EnterEwSav("Gaiaochos"),
                exit: CombineEwSav(ExitEwSav("Gaiaochos"), () => encounter.P12S2SetArenaSmall()),
                hints: ScriptTimelineHint.Raidwide);
            EwSavCast(id + 0x10u, 33583u, 8.2f, 3f);
            EwSavCond(id + 0x20u, 7.1f, "Tethers", () => encounter.p12s2MissingLinkAssigned,
                enter: EnterEwSav("MissingLink", "UltimaRay"));
            EwSavCond(id + 0x30u, 4.8f, "Lines", () => encounter.EwSavCount("UltimaRay") > 0,
                exit: ExitEwSav("UltimaRay"));
            EwSavCond(id + 0x40u, 1.3f, "", () => encounter.EwSavCount("MissingLink") > 0,
                exit: ExitEwSav("MissingLink"));

            EwSavCast(id + 0x100u, 33575u, 6.0f, 3f, enter: EnterEwSav("DemiParhelion"));
            EwSavCastMulti(id + 0x110u, [33577u, 33578u, 33579u], 3.2f, 7f,
                enter: EnterEwSav("Geocentrism", "DivineExcoriation"));
            EwSavCond(id + 0x120u, 0.1f, "Circles", () => encounter.EwSavCount("DemiParhelion") > 0,
                exit: ExitEwSav("DemiParhelion"));
            EwSavCond(id + 0x130u, 0.5f, "Lines/donut start", () => encounter.EwSavCount("Geocentrism") > 0);
            EwSavCond(id + 0x140u, 0.4f, "Spreads", () => !encounter.p12s2DivineActive,
                exit: ExitEwSav("DivineExcoriation"));
            EwSavCond(id + 0x150u, 2.5f, "Lines/donut resolve", () => encounter.EwSavCount("Geocentrism") >= encounter.p12s2GeoConcurrent * 6,
                exit: ExitEwSav("Geocentrism"));

            EwSavCast(id + 0x200u, 34550u, 1.6f, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x210u, 2.2f, "Small arena 1 resolve", () => encounter.p12s2GaiaochosFinished,
                enter: EnterEwSav("GaiaochosEnd"),
                exit: CombineEwSav(ExitEwSav("GaiaochosEnd"), () => encounter.P12S2SetArenaDefault()));
        }

        void P12S2Gaiaochos2(uint id, float delay)
        {
            EwSavCast(id, 33574u, delay, 7f, "Raidwide + small arena 2 start",
                enter: EnterEwSav("Gaiaochos"),
                exit: CombineEwSav(ExitEwSav("Gaiaochos"), () => encounter.P12S2SetArenaSmall()),
                hints: ScriptTimelineHint.Raidwide);
            EwSavCast(id + 0x10u, 33583u, 8.2f, 3f);
            EwSavCast(id + 0x20u, 33575u, 3.1f, 3f, enter: EnterEwSav("DemiParhelion"));
            EwSavCastStartMulti(id + 0x30u, [33577u, 33578u, 33579u], 3.2f);
            EwSavCond(id + 0x40u, 1.8f, "Tethers", () => encounter.p12s2MissingLinkAssigned,
                enter: EnterEwSav("MissingLink", "Geocentrism", "UltimaRay"));
            EwSavCastEnd(id + 0x50u, 5.2f);
            EwSavCond(id + 0x60u, 0.1f, "Circles", () => encounter.EwSavCount("DemiParhelion") > 0,
                exit: ExitEwSav("DemiParhelion"));
            EwSavCond(id + 0x70u, 0.5f, "Lines/donut start", () => encounter.EwSavCount("Geocentrism") > 0,
                exit: ExitEwSav("UltimaRay"));
            EwSavCond(id + 0x80u, 0.3f, "", () => encounter.p12s2DivineActive,
                enter: EnterEwSav("DivineExcoriation"), exit: ExitEwSav("MissingLink"));
            EwSavCond(id + 0x90u, 2.6f, "Lines/donut resolve", () => encounter.EwSavCount("Geocentrism") >= encounter.p12s2GeoConcurrent * 6,
                exit: ExitEwSav("Geocentrism"));
            EwSavCond(id + 0xA0u, 0.5f, "Spreads", () => !encounter.p12s2DivineActive,
                exit: ExitEwSav("DivineExcoriation"));

            EwSavCast(id + 0x100u, 33583u, 5.1f, 3f);
            EwSavCastStart(id + 0x110u, 34550u, 10.2f, enter: EnterEwSav("UltimaBlow"));
            EwSavCond(id + 0x120u, 0.8f, "Charges", () => encounter.EwSavCount("UltimaBlow") > 0,
                exit: ExitEwSav("UltimaBlow"));
            EwSavCastEnd(id + 0x130u, 4.2f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

            EwSavCastStart(id + 0x200u, 34550u, 9.2f, enter: EnterEwSav("UltimaBlow"));
            EwSavCond(id + 0x210u, 0.6f, "Charges", () => encounter.EwSavCount("UltimaBlow") > 0,
                exit: ExitEwSav("UltimaBlow"));
            EwSavCastEnd(id + 0x220u, 4.4f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        }

        void P12S2PalladianRayResolve(uint id, float delay, Action? extraExit = null)
        {
            EwSavCastEnd(id, delay);
            EwSavCond(id + 0x10u, 2.7f, "Cones bait", () => encounter.EwSavCount("PalladianRayBait") > 0,
                enter: EnterEwSav("PalladianRayAOE"), exit: ExitEwSav("PalladianRayBait"));
            EwSavCond(id + 0x20u, 1.6f, "", () => encounter.EwSavCount("PalladianRayAOE") > 0);
            EwSavCond(id + 0x30u, 2.3f, "Cones resolve",
                () => encounter.EwSavCount("PalladianRayAOE") >= 5 * encounter.p12s2RayConcurrent,
                exit: CombineEwSav(ExitEwSav("PalladianRayAOE"), extraExit));
        }

        void P12S2ClassicalConcepts1(uint id, float delay)
        {
            EwSavCast(id, 33585u, delay, 7f, "Raidwide + playstation 1 start",
                enter: EnterEwSav("ClassicalConcepts1"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x10u, 5.0f, "Player tethers", () => encounter.p12s2NumPlayerTethers > 0);
            EwSavCond(id + 0x20u, 7.8f, "Shape tethers", () => encounter.p12s2NumShapeTethers > 0);
            EwSavCond(id + 0x30u, 3.0f, "Tethers resolve", () => encounter.p12s2NumShapeTethers == 0,
                hints: ScriptTimelineHint.Raidwide);

            EwSavCond(id + 0x100u, 2.8f, "", () => encounter.p12s2ImplodeCasters > 0,
                enter: EnterEwSav("Implode"), exit: ExitEwSav("ClassicalConcepts1"));
            EwSavCastStart(id + 0x110u, 33571u, 1.6f, enter: EnterEwSav("PalladianRayBait"));
            EwSavCond(id + 0x120u, 1.4f, "", () => encounter.EwSavCount("Implode") > 0,
                exit: ExitEwSav("Implode"));
            P12S2PalladianRayResolve(id + 0x200u, 0.6f);
        }

        void P12S2ClassicalConcepts2(uint id, float delay)
        {
            EwSavCast(id, 33585u, delay, 7f, "Raidwide + playstation 2 start",
                enter: EnterEwSav("ClassicalConcepts2"), hints: ScriptTimelineHint.Raidwide);
            EwSavCast(id + 0x10u, 33590u, 7.2f, 10f);
            EwSavCond(id + 0x20u, 2.6f, "Shape tethers", () => encounter.p12s2NumShapeTethers > 0);
            EwSavCastStart(id + 0x30u, 33571u, 1.6f, enter: EnterEwSav("PalladianRayBait"));
            EwSavCond(id + 0x40u, 1.4f, "Tethers resolve", () => encounter.p12s2NumShapeTethers == 0,
                enter: EnterEwSav("Implode"), exit: ExitEwSav("ClassicalConcepts2"),
                hints: ScriptTimelineHint.Raidwide);
            P12S2PalladianRayResolve(id + 0x100u, 0.6f, extraExit: ExitEwSav("Implode"));
        }

        void P12S2CaloricTheory1(uint id, float delay)
        {
            EwSavCastStart(id, 33592u, delay, enter: EnterEwSav("CaloricTheory1Part1"));
            EwSavCastEnd(id + 1u, 8f, "Raidwide + caloric 1 start",
                exit: ExitEwSav("CaloricTheory1Part1"), hints: ScriptTimelineHint.Raidwide);
            EwSavCond(id + 0x10u, 0.8f, "", () => encounter.p12s2Caloric1Part2Active,
                enter: EnterEwSav("CaloricTheory1Part2"));
            EwSavCond(id + 0x11u, 12f, "Fire stacks", () => !encounter.p12s2Caloric1Part2Active,
                exit: ExitEwSav("CaloricTheory1Part2"));
            EwSavCond(id + 0x20u, 0.6f, "", () => encounter.p12s2Caloric1Part3Stacks > 0,
                enter: EnterEwSav("CaloricTheory1Part3"));
            EwSavCond(id + 0x30u, 10.8f, "Caloric 1 resolve", () => !encounter.p12s2Caloric1Part3Active,
                exit: ExitEwSav("CaloricTheory1Part3"));
        }

        void P12S2CaloricTheory2(uint id, float delay)
        {
            EwSavCastStart(id, 33592u, delay, enter: EnterEwSav("CaloricTheory2Part1"));
            EwSavCastEnd(id + 1u, 8f, "Raidwide + caloric 2 start",
                exit: ExitEwSav("CaloricTheory2Part1"), hints: ScriptTimelineHint.Raidwide);
            EwSavCastStart(id + 0x100u, 33566u, 26.2f,
                enter: EnterEwSav("CaloricTheory2Part2", "EntropicExcess"));
            EwSavCond(id + 0x110u, 1.7f, "Caloric 2 resolve", () => encounter.p12s2Caloric2Part2Done,
                exit: ExitEwSav("EntropicExcess", "CaloricTheory2Part2"));
            P12S2EkpyrosisResolve(id + 0x200u, 2.3f);
        }

        void P12S2Pangenesis(uint id, float delay)
        {
            EwSavCast(id, 33599u, delay, 7f, "Raidwide + towers start",
                enter: EnterEwSav("Pangenesis"), hints: ScriptTimelineHint.Raidwide);
            EwSavCast(id + 0x10u, 33602u, 4.1f, 4f);
            EwSavCond(id + 0x20u, 5.8f, "Towers 1", () => encounter.EwSavCount("Pangenesis") >= 2);
            EwSavCond(id + 0x30u, 5.0f, "Towers 2", () => encounter.EwSavCount("Pangenesis") >= 6);
            EwSavCond(id + 0x40u, 5.0f, "Towers 3", () => encounter.EwSavCount("Pangenesis") >= 10,
                exit: ExitEwSav("Pangenesis"));

            EwSavCastStart(id + 0x1000u, 33562u, 10.4f, enter: EnterEwSav("FactorIn"));
            EwSavCond(id + 0x1010u, 2.0f, "Slime baits", () => encounter.EwSavCount("FactorIn") > 0,
                enter: EnterEwSav("PalladianGrasp"), exit: ExitEwSav("FactorIn"));
            EwSavCastEnd(id + 0x1020u, 3.0f);
            P12S2PalladianGraspResolve(id + 0x1100u, 0.2f);
        }
    }
}
