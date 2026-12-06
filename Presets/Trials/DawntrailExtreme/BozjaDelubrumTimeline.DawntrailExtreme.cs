using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void DtEx1FireSkyruin(uint id, float delay, Action? lastExit = null)
    {
        EwExCast(id, 38340u, delay, 6f);
        EwExCondition(id + 0x10u, 5.5f, "SkyruinFire", () => encounter.EwExCount("SkyruinFire") > 0, "Raidwide + Fire start",
            enter: EnterEwEx("SkyruinFire"), exit: CombineEwEx(ExitEwEx("SkyruinFire"), lastExit), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx1IceSkyruin(uint id, float delay)
    {
        EwExCast(id, 36817u, delay, 6f);
        EwExCondition(id + 0x10u, 5.5f, "SkyruinIce", () => encounter.EwExCount("SkyruinIce") > 0, "Raidwide + Ice start",
            enter: EnterEwEx("SkyruinIce"), exit: ExitEwEx("SkyruinIce"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx1ThunderSkyruin(uint id, float delay)
    {
        EwExCast(id, 38339u, delay, 6f);
        EwExCondition(id + 0x10u, 5.5f, "SkyruinThunder", () => encounter.EwExCount("SkyruinThunder") > 0, "Raidwide + Thunder start",
            enter: EnterEwEx("SkyruinThunder"), exit: ExitEwEx("SkyruinThunder"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx1SpikesicleFireSkyruin(uint id, float delay)
    {
        EwExCastStart(id, 36850u, delay, enter: EnterEwEx("Spikesicle"));
        EwExCastEnd(id + 1u, 10f);
        EwExCondition(id + 0x10u, 1.3f, "Spikesicle", () => encounter.DtEx1SpikesicleCasts > 0, "Curves start");
        EwExCondition(id + 0x20u, 6.7f, "SphereShatter", () => encounter.DtEx1SphereShatterCasts > 0, "Circles start",
            enter: EnterEwEx("SphereShatter"));
        EwExCondition(id + 0x30u, 4.1f, "Spikesicle", () => encounter.DtEx1SpikesicleCasts >= 10,
            exit: ExitEwEx("Spikesicle"));

        DtEx1FireSkyruin(id + 0x1000u, 4.6f, ExitEwEx("SphereShatter"));
    }

    private void DtEx1Triscourge(uint id, float delay)
        => EwExCast(id, 36839u, delay, 3f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void DtEx1FireScourgeOfFire(uint id, float delay)
    {
        EwExCondition(id, delay, "FireScourgeOfFire", () => encounter.DtEx1FireScourgeStacksCount > 0,
            enter: EnterEwEx("FireScourgeOfFire"));
        EwExCondition(id + 0x10u, 7.1f, "FireScourgeOfFire", () => encounter.DtEx1FireScourgeRemaining() < 3, "Party stack 1",
            enter: EnterEwEx("FireScourgeOfFireVoidzone"), checkDelay: 7f);
        EwExCondition(id + 0x20u, 3.1f, "FireScourgeOfFire", () => encounter.DtEx1FireScourgeRemaining() < 2, "Party stack 2",
            checkDelay: 3f);
        EwExCondition(id + 0x30u, 3.1f, "FireScourgeOfFire", () => encounter.DtEx1FireScourgeRemaining() < 1, "Party stack 3",
            exit: ExitEwEx("FireScourgeOfFire"), checkDelay: 3f);
    }

    private void DtEx1FireScourgeOfIce(uint id, float delay, Action? lastEnter = null, Action? lastExit = null)
    {
        EwExCondition(id, delay, "FireScourgeOfIce", () => encounter.DtEx1FireScourgeIceImminent > 0,
            enter: EnterEwEx("FireScourgeOfIce"));
        EwExCondition(id + 1u, 7.0f, "FireScourgeOfIce", () => encounter.DtEx1NumActiveFreezes > 0, "Start moving");
        EwExCondition(id + 2u, 2.0f, "FireScourgeOfIce", () => encounter.DtEx1NumActiveFreezes == 0, "Chill resolve",
            enter: lastEnter, exit: CombineEwEx(ExitEwEx("FireScourgeOfIce"), lastExit));
    }

    private void DtEx1IceScourgeOfFireIce(uint id, float delay)
    {
        EwExCondition(id, delay, "IceScourgeOfFireIce", () => encounter.DtEx1IceScourgeActive,
            enter: EnterEwEx("IceScourgeOfFireIce"));
        EwExCondition(id + 1u, 7.1f, "IceScourgeOfFireIce", () => encounter.DtEx1IceScourgeFinishedSpreads > 0, "Party stack + defamations",
            exit: ExitEwEx("IceScourgeOfFireIce"));
    }

    private void DtEx1FireIceScourgeOfThunder(uint id, float delay, bool activate = true)
    {
        EwExCondition(id, delay, "FireIceScourgeOfThunder", () => encounter.DtEx1FireIceSpreadsCount > 0,
            enter: activate ? EnterEwEx("FireIceScourgeOfThunder") : null);
        EwExCondition(id + 1u, 7.1f, "FireIceScourgeOfThunder", () => encounter.DtEx1FireIceFinishedSpreads > 0, "Spread",
            exit: ExitEwEx("FireIceScourgeOfThunder"));
    }

    private void DtEx1ThunderScourgeOfFire(uint id, float delay)
    {
        EwExCondition(id, delay, "ThunderScourgeOfFire", () => encounter.DtEx1ThunderFireStacksCount > 0,
            enter: EnterEwEx("ThunderScourgeOfFire"));
        EwExCondition(id + 0x10u, 7.1f, "ThunderScourgeOfFire", () => encounter.DtEx1ThunderFireFinishedStacks > 0, "Party stack",
            exit: ExitEwEx("ThunderScourgeOfFire"));
    }

    private void DtEx1ThunderScourgeOfIceThunder(uint id, float delay)
    {
        EwExCondition(id, delay, "ThunderScourgeOfIceThunder", () => encounter.DtEx1ThunderIceSpreadsCount > 0,
            enter: EnterEwEx("ThunderPlatform", "ThunderScourgeOfIceThunder"));
        EwExCondition(id + 0x10u, 7.1f, "ThunderScourgeOfIceThunder", () => encounter.DtEx1ThunderIceCasts > 0, "Spread",
            exit: ExitEwEx("ThunderScourgeOfIceThunder", "ThunderPlatform"));
    }

    private void DtEx1FireVolcanicDropMid(uint id, float delay)
    {
        EwExCondition(id, delay, "VolcanicDropPuddle", () => encounter.DtEx1HasActiveCasts("VolcanicDropPuddle"),
            enter: EnterEwEx("VolcanicDropPuddle"));
        EwExCondition(id + 1u, 0.6f, "VolcanicDrop", () => encounter.DtEx1VolcanicCasts > 0, "Volcano");
        EwExCondition(id + 0x10u, 2.3f, "VolcanicDrop", () => encounter.DtEx1VolcanicCasts >= 5,
            exit: ExitEwEx("VolcanicDrop"));
    }

    private void DtEx1FireVolcanicDrop(uint id, float delay)
    {
        EwExCondition(id, 0.9f, "VolcanicDrop", () => encounter.DtEx1VolcanicHasAoe,
            enter: EnterEwEx("VolcanicDrop"));
        DtEx1FireVolcanicDropMid(id + 0x100u, 7.2f);
        EwExCondition(id + 0x200u, 1.6f, "VolcanicDropPuddle", () => !encounter.DtEx1HasActiveCasts("VolcanicDropPuddle"), "Puddles resolve",
            exit: ExitEwEx("VolcanicDropPuddle"));
    }

    private void DtEx1FireStance(uint id, float delay, Action? lastExit = null)
    {
        EwExCastMulti(id, [36807u, 36811u, 36815u], delay, 6.5f,
            enter: EnterEwEx("Stance", "CharringCataclysm"));
        EwExCondition(id + 2u, 0.8f, "Stance", () => encounter.DtEx1StanceCasts > 0, "Cone/out/in",
            exit: ExitEwEx("Stance"));
        EwExCondition(id + 3u, 0.7f, "CharringCataclysm", () => encounter.DtEx1CharringStacksCount == 0, "Pairs",
            exit: CombineEwEx(ExitEwEx("CharringCataclysm"), lastExit));
    }

    private void DtEx1IceStance(uint id, float delay, string castEndName = "", Action? castEndExit = null, Action? lastEnter = null)
    {
        EwExCastMulti(id, [36806u, 36810u, 36814u], delay, 6.5f, castEndName,
            enter: EnterEwEx("Stance"), exit: castEndExit);
        EwExCondition(id + 2u, 0.8f, "Stance", () => encounter.DtEx1StanceCasts > 0, "Cone/out/in",
            exit: ExitEwEx("Stance"));
        EwExCondition(id + 3u, 6.0f, "ChillingCataclysm", () => encounter.DtEx1ChillingCasts > 0, "Stars",
            enter: CombineEwEx(EnterEwEx("ChillingCataclysm"), lastEnter), exit: ExitEwEx("ChillingCataclysm"));
    }

    private void DtEx1ThunderStance(uint id, float delay)
    {
        EwExCastMulti(id, [36805u, 36809u, 36813u], delay, 6.5f,
            enter: EnterEwEx("Stance"));
        EwExCondition(id + 2u, 0.8f, "Stance", () => encounter.DtEx1StanceCasts > 0, "Cone/out/in",
            exit: ExitEwEx("Stance"));
        EwExCondition(id + 3u, 0.2f, "CracklingCataclysm", () => encounter.DtEx1HasActiveCasts("CracklingCataclysm"),
            enter: EnterEwEx("CracklingCataclysm"));
        EwExCondition(id + 4u, 3f, "CracklingCataclysm", () => encounter.EwExCount("CracklingCataclysm") > 0, "Puddles",
            exit: ExitEwEx("CracklingCataclysm"));
    }

    private void DtEx1MountainFire(uint id, float delay)
    {
        EwExCast(id, 36876u, delay, 4f);
        EwExCondition(id + 0x10u, 5.6f, "MountainFire", () => encounter.DtEx1MountainFireCasts >= 1, "Towers/cones 1",
            enter: EnterEwEx("MountainFire", "MountainFireCone"));
        EwExCondition(id + 0x11u, 0.4f, "MountainFireCone", () => encounter.DtEx1MountainFireConeCasts >= 1);
        EwExCondition(id + 0x20u, 4.6f, "MountainFire", () => encounter.DtEx1MountainFireCasts >= 2);
        EwExCondition(id + 0x21u, 0.4f, "MountainFireCone", () => encounter.DtEx1MountainFireConeCasts >= 2);
        EwExCondition(id + 0x30u, 4.6f, "MountainFire", () => encounter.DtEx1MountainFireCasts >= 3);
        EwExCondition(id + 0x31u, 0.4f, "MountainFireCone", () => encounter.DtEx1MountainFireConeCasts >= 3);
        EwExCondition(id + 0x40u, 4.6f, "MountainFire", () => encounter.DtEx1MountainFireCasts >= 4);
        EwExCondition(id + 0x41u, 0.4f, "MountainFireCone", () => encounter.DtEx1MountainFireConeCasts >= 4);
        EwExCondition(id + 0x50u, 4.6f, "MountainFire", () => encounter.DtEx1MountainFireCasts >= 5);
        EwExCondition(id + 0x51u, 0.4f, "MountainFireCone", () => encounter.DtEx1MountainFireConeCasts >= 5);
        EwExCondition(id + 0x60u, 4.6f, "MountainFire", () => encounter.DtEx1MountainFireCasts >= 6);
        EwExCondition(id + 0x61u, 0.4f, "MountainFireCone", () => encounter.DtEx1MountainFireConeCasts >= 6, "Towers/cones 6",
            exit: ExitEwEx("MountainFireCone", "MountainFire"));
    }

    private void DtEx1FireScourgeOfFireIceVolcanicDropStance(uint id, float delay)
    {
        DtEx1FireScourgeOfFire(id, delay);
        DtEx1FireScourgeOfIce(id + 0x1000u, 1.8f, EnterEwEx("VolcanicDrop"), ExitEwEx("FireScourgeOfFireVoidzone"));
        DtEx1FireVolcanicDropMid(id + 0x1100u, 7.0f);
        DtEx1FireStance(id + 0x2000u, 1.1f, ExitEwEx("VolcanicDropPuddle"));
    }

    private void DtEx1FireDisasterZone(uint id, float delay)
    {
        EwExCast(id, 36825u, delay, 3f);
        EwExCondition(id + 2u, 0.8f, "DisasterZoneFire", () => encounter.EwExCount("DisasterZoneFire") > 0, "Raidwide",
            enter: EnterEwEx("DisasterZoneFire"), exit: ExitEwEx("DisasterZoneFire"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx1IceDisasterZone(uint id, float delay)
    {
        EwExCast(id, 36821u, delay, 3f);
        EwExCondition(id + 2u, 0.8f, "DisasterZoneIce", () => encounter.EwExCount("DisasterZoneIce") > 0, "Raidwide",
            enter: EnterEwEx("DisasterZoneIce"), exit: ExitEwEx("DisasterZoneIce"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx1ThunderDisasterZone(uint id, float delay)
    {
        EwExCast(id, 36823u, delay, 3f);
        EwExCondition(id + 2u, 0.8f, "DisasterZoneThunder", () => encounter.EwExCount("DisasterZoneThunder") > 0, "Raidwide",
            enter: EnterEwEx("DisasterZoneThunder"), exit: ExitEwEx("DisasterZoneThunder"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx1IceNorthernCrossStance(uint id, float delay)
    {
        EwExCondition(id, delay, "NorthernCross", () => encounter.DtEx1NorthernCrossHasAoe,
            enter: EnterEwEx("NorthernCross"));
        DtEx1IceStance(id + 0x1000u, 3.2f, "Avalanche", ExitEwEx("NorthernCross"));
    }

    private void DtEx1IceSpikesicleNorthernCross(uint id, float delay)
    {
        EwExCastStart(id, 36850u, delay, enter: EnterEwEx("Spikesicle"));
        EwExCastEnd(id + 1u, 10f);
        EwExCondition(id + 0x10u, 1.3f, "Spikesicle", () => encounter.DtEx1SpikesicleCasts > 0, "Curves start");
        EwExCondition(id + 0x20u, 2.7f, "NorthernCross", () => encounter.DtEx1NorthernCrossHasAoe,
            enter: EnterEwEx("NorthernCross"));
        EwExCondition(id + 0x30u, 4.1f, "SphereShatter", () => encounter.DtEx1SphereShatterCasts > 0, "Circles start",
            enter: EnterEwEx("SphereShatter"));
        EwExCondition(id + 0x40u, 4.1f, "Spikesicle", () => encounter.DtEx1SpikesicleCasts >= 10,
            exit: ExitEwEx("Spikesicle"));
        EwExCondition(id + 0x50u, 0.9f, "NorthernCross", () => encounter.DtEx1NorthernCrossCasts > 0, "Avalanche",
            exit: ExitEwEx("NorthernCross"));
        EwExCondition(id + 0x60u, 5.8f, "SphereShatter", () => encounter.DtEx1SphereShatterCasts >= 10, "Circles resolve",
            exit: ExitEwEx("SphereShatter"));
    }

    private void DtEx1IceStanceNorthernCrossFreezingDust(uint id, float delay)
    {
        DtEx1IceStance(id, delay, lastEnter: EnterEwEx("NorthernCross"));
        EwExCastStart(id + 0x10u, 36848u, 3.8f);
        EwExCondition(id + 0x11u, 0.9f, "NorthernCross", () => encounter.DtEx1NorthernCrossCasts > 0, "Avalanche",
            exit: ExitEwEx("NorthernCross"));
        EwExCastEnd(id + 0x12u, 4.0f, "Start moving", enter: EnterEwEx("FreezingDust"));
        EwExCondition(id + 0x13u, 1.0f, "FreezingDust", () => encounter.DtEx1NumActiveFreezes > 0);
        EwExCondition(id + 0x14u, 2.0f, "FreezingDust", () => encounter.DtEx1NumActiveFreezes == 0, "Chill resolve",
            enter: EnterEwEx("FireIceScourgeOfThunder"), exit: ExitEwEx("FreezingDust"));
        DtEx1FireIceScourgeOfThunder(id + 0x1000u, 0.3f, activate: false);
    }

    private void DtEx1IceTalon(uint id, float delay)
    {
        EwExCastStart(id, 36858u, delay, enter: EnterEwEx("IceTalon"));
        EwExCastEnd(id + 1u, 4f);
        EwExCondition(id + 2u, 1f, "IceTalon", () => encounter.DtEx1IceTalonCasts > 0, "Tankbusters",
            exit: ExitEwEx("IceTalon"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void DtEx1ThunderHailOfFeathers(uint id, float delay)
    {
        EwExCast(id, 36829u, delay, 4f, enter: EnterEwEx("HailOfFeathers"));
        EwExCondition(id + 0x10u, 2f, "HailOfFeathers", () => encounter.DtEx1HailCasts >= 1, "Feather 1");
        EwExCondition(id + 0x20u, 3f, "HailOfFeathers", () => encounter.DtEx1HailCasts >= 2, "Feather 2",
            enter: EnterEwEx("FeatherOfRuin"));
        EwExCondition(id + 0x30u, 3f, "HailOfFeathers", () => encounter.DtEx1HailCasts >= 3, "Feather 3");
        EwExCondition(id + 0x40u, 3f, "HailOfFeathers", () => encounter.DtEx1HailCasts >= 4, "Feather 4");
        EwExCondition(id + 0x50u, 3f, "HailOfFeathers", () => encounter.DtEx1HailCasts >= 5, "Feather 5");
        EwExCondition(id + 0x60u, 3f, "HailOfFeathers", () => encounter.DtEx1HailCasts >= 6, "Feather 6",
            exit: ExitEwEx("HailOfFeathers"));

        EwExCast(id + 0x100u, 36831u, 4.3f, 5f, enter: EnterEwEx("ThunderPlatform", "BlightedBolt"));
        EwExCondition(id + 0x110u, 0.8f, "BlightedBolt", () => encounter.DtEx1BlightedCasts > 0, "Feathers explode",
            exit: ExitEwEx("BlightedBolt", "FeatherOfRuin", "ThunderPlatform"));
    }

    private void DtEx1ThunderousBreath(uint id, float delay)
    {
        EwExCondition(id, delay, "ArcaneLighning", () => encounter.DtEx1ArcaneAoeCount > 0,
            enter: EnterEwEx("ThunderPlatform", "ArcaneLighning"));
        EwExCast(id + 0x10u, 36834u, 0.7f, 7f, enter: EnterEwEx("ThunderousBreath"));
        EwExCondition(id + 0x20u, 0.9f, "ThunderousBreath", () => encounter.EwExCount("ThunderousBreath") > 0,
            exit: ExitEwEx("ThunderousBreath", "ThunderPlatform"));
        EwExCondition(id + 0x21u, 0.1f, "ArcaneLighning", () => encounter.DtEx1ArcaneCasts > 0, "Lines",
            exit: ExitEwEx("ArcaneLighning"));
    }

    private void DtEx1ThunderRuinfall(uint id, float delay)
    {
        EwExCast(id, 36860u, delay, 4f,
            enter: EnterEwEx("RuinfallTower", "RuinfallKnockback", "RuinfallAOE"));
        EwExCondition(id + 0x10u, 1.6f, "RuinfallTower", () => encounter.DtEx1RuinfallTowerCasts > 0, "Tankbuster tower",
            exit: ExitEwEx("RuinfallTower"), hints: ScriptTimelineHint.Tankbuster);
        EwExCondition(id + 0x20u, 2.4f, "RuinfallKnockback", () => encounter.DtEx1RuinfallKbCasts > 0, "Knockback",
            exit: ExitEwEx("RuinfallKnockback"));
        EwExCondition(id + 0x30u, 1.5f, "RuinfallAOE", () => encounter.EwExCount("RuinfallAOE") > 0, "Puddles",
            exit: ExitEwEx("RuinfallAOE"));
    }

    private void DtEx1RuinForetold(uint id, float delay)
    {
        EwExCast(id, 38546u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
        EwExTargetable(id + 0x10u, false, 0.9f, "Boss disappears");
        EwExCondition(id + 0x11u, 1.0f, "Beacons", () => encounter.DtEx1AnyBeaconActive, "Adds appear",
            enter: EnterEwEx("Beacons"), hints: ScriptTimelineHint.DowntimeEnd);
        EwExTargetable(id + 0x100u, true, 50f, "Adds enrage",
            enter: EnterEwEx("CalamitousCry", "CalamitousEcho"),
            exit: ExitEwEx("CalamitousCry", "CalamitousEcho", "Beacons"));
    }

    private void DtEx1Tulidisaster(uint id, float delay)
    {
        EwExCast(id, 36872u, delay, 7f);
        EwExCondition(id + 0x10u, 3.2f, "Tulidisaster1", () => encounter.EwExCount("Tulidisaster1") > 0, "Raidwide 1",
            enter: EnterEwEx("Tulidisaster1"), exit: ExitEwEx("Tulidisaster1"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x20u, 8.5f, "Tulidisaster2", () => encounter.EwExCount("Tulidisaster2") > 0, "Raidwide 2",
            enter: EnterEwEx("Tulidisaster2"), exit: ExitEwEx("Tulidisaster2"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x30u, 8.0f, "Tulidisaster3", () => encounter.EwExCount("Tulidisaster3") > 0, "Raidwide 3 (dot)",
            enter: EnterEwEx("Tulidisaster3"), exit: ExitEwEx("Tulidisaster3"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx1WrathUnfurled(uint id, float delay)
    {
        EwExCast(id, 36871u, delay, 4f);
        EwExCondition(id + 2u, 3.3f, "WrathUnfurled", () => encounter.EwExCount("WrathUnfurled") > 0, "Raidwide",
            enter: EnterEwEx("WrathUnfurled"), exit: ExitEwEx("WrathUnfurled"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx1Enrage(uint id, float delay)
    {
        EwExCast(id, 37452u, delay, 7f);
        EwExCondition(id + 0x10u, 3.2f, "TulidisasterEnrage1", () => encounter.EwExCount("TulidisasterEnrage1") > 0, "Raidwide 1",
            enter: EnterEwEx("TulidisasterEnrage1"), exit: ExitEwEx("TulidisasterEnrage1"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x20u, 8.5f, "TulidisasterEnrage2", () => encounter.EwExCount("TulidisasterEnrage2") > 0, "Raidwide 2",
            enter: EnterEwEx("TulidisasterEnrage2"), exit: ExitEwEx("TulidisasterEnrage2"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x30u, 8.1f, "TulidisasterEnrage3", () => encounter.EwExCount("TulidisasterEnrage3") > 0, "Enrage",
            enter: EnterEwEx("TulidisasterEnrage3"), exit: ExitEwEx("TulidisasterEnrage3"));
    }

    private void DtEx1SubphaseIce(uint id, float delay)
    {
        DtEx1IceSkyruin(id, delay);
        DtEx1Triscourge(id + 0x10000u, 5.7f);
        DtEx1IceScourgeOfFireIce(id + 0x20000u, 4.9f);
        DtEx1IceNorthernCrossStance(id + 0x30000u, 7.2f);
        DtEx1FireIceScourgeOfThunder(id + 0x40000u, 1.2f);
        DtEx1IceSpikesicleNorthernCross(id + 0x50000u, 5.6f);
        DtEx1IceStanceNorthernCrossFreezingDust(id + 0x60000u, 10.0f);
        DtEx1IceDisasterZone(id + 0x70000u, 3.7f);
        DtEx1IceTalon(id + 0x80000u, 4.3f);
    }

    private void DtEx1SubphaseThunder(uint id, float delay)
    {
        DtEx1ThunderSkyruin(id, delay);
        DtEx1Triscourge(id + 0x10000u, 5.7f);
        DtEx1ThunderScourgeOfFire(id + 0x20000u, 4.9f);
        DtEx1ThunderHailOfFeathers(id + 0x30000u, 7.3f);
        DtEx1ThunderScourgeOfIceThunder(id + 0x40000u, 2.6f);
        DtEx1ThunderStance(id + 0x50000u, 7.7f);
        DtEx1ThunderousBreath(id + 0x60000u, 3.0f);
        DtEx1ThunderScourgeOfIceThunder(id + 0x70000u, 3.0f);
        DtEx1ThunderStance(id + 0x80000u, 8.1f);
        DtEx1ThunderDisasterZone(id + 0x90000u, 2.6f);
        DtEx1ThunderRuinfall(id + 0xA0000u, 6.3f);
    }

    private void DtEx1SubphaseEnrage(uint id, float delay)
    {
        DtEx1WrathUnfurled(id, delay);
        DtEx1MountainFire(id + 0x10000u, 7.9f);
        DtEx1Enrage(id + 0x20000u, 6.3f);
    }

    private void BuildEx1Valigarmanda()
    {
        if (encounter.EndwalkerExtremePhase == 0)
        {
            uint id = 0;
            DtEx1SpikesicleFireSkyruin(id, 9.3f);
            DtEx1Triscourge(id + 0x10000u, 5.7f);
            DtEx1FireVolcanicDrop(id + 0x20000u, 0.9f);
            DtEx1FireStance(id + 0x30000u, 1.5f);
            DtEx1FireScourgeOfIce(id + 0x40000u, 0.7f);
            DtEx1MountainFire(id + 0x50000u, 1.4f);
            DtEx1FireScourgeOfFireIceVolcanicDropStance(id + 0x60000u, 1.5f);
            DtEx1FireIceScourgeOfThunder(id + 0x70000u, 3.0f);
            DtEx1FireDisasterZone(id + 0x80000u, 5.2f);
            DtEx1RuinForetold(id + 0x90000u, 3.3f);
            DtEx1Tulidisaster(id + 0xA0000u, 7.7f);
            Add(id + 0xB0000u, 3.5f, "Ice -or- Thunder", () => false, actions: [36817u, 38339u]);
            return;
        }
        if (encounter.EndwalkerExtremePhase == 1)
        {
            uint id = 0x1000000u;
            DtEx1SubphaseIce(id, 0f);
            DtEx1SubphaseThunder(id + 0x100000u, 3.1f);
            DtEx1SubphaseEnrage(id + 0x200000u, 0.7f);
            Add(0xFF0000u, 100f, "???", () => false);
            return;
        }
        {
            uint id = 0x2000000u;
            DtEx1SubphaseThunder(id, 0f);
            DtEx1SubphaseIce(id + 0x100000u, 0.6f);
            DtEx1SubphaseEnrage(id + 0x200000u, 3.2f);
            Add(0xFF0000u, 100f, "???", () => false);
        }
    }

    // ========================== Ex2ZoraalJa ==========================
    private void DtEx2Actualize(uint id, float delay)
        => EwExCast(id, 37784u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void DtEx2MultidirectionalDivideHalf(uint id, float delay)
    {
        EwExCast(id, 37794u, delay, 5f, "Cross",
            enter: EnterEwEx("MultidirectionalDivide"), exit: ExitEwEx("MultidirectionalDivide"));
        EwExCastStartMulti(id + 0x10u, [37755u, 37756u, 37757u, 37758u], 3.1f,
            enter: EnterEwEx("MultidirectionalDivideMain", "MultidirectionalDivideExtra"));
        EwExCastEnd(id + 0x11u, 8f, "Criss-cross",
            enter: EnterEwEx("ForwardBackwardHalf"), exit: ExitEwEx("MultidirectionalDivideMain", "MultidirectionalDivideExtra"));
        EwExCondition(id + 0x20u, 1.1f, "ForwardBackwardHalf", () => encounter.DtEx2ForwardBackwardCasts > 0, "Cleaves",
            exit: ExitEwEx("ForwardBackwardHalf"));
    }

    private void DtEx2MultidirectionalDivideRegicidalRage(uint id, float delay)
    {
        EwExCast(id, 37794u, delay, 5f, "Cross",
            enter: EnterEwEx("MultidirectionalDivide"), exit: ExitEwEx("MultidirectionalDivide"));
        EwExCastStart(id + 0x10u, 39227u, 3.2f,
            enter: EnterEwEx("MultidirectionalDivideMain", "MultidirectionalDivideExtra", "RegicidalRage"));
        EwExCondition(id + 0x11u, 7.8f, "MultidirectionalDivideMain", () => encounter.EwExCount("MultidirectionalDivideMain") > 0, "Criss-cross",
            exit: ExitEwEx("MultidirectionalDivideMain", "MultidirectionalDivideExtra"));
        EwExCastEnd(id + 0x12u, 0.2f);
        EwExCondition(id + 0x13u, 0.1f, "RegicidalRage", () => encounter.DtEx2RegicidalCasts > 0, "Tankbuster tethers",
            exit: ExitEwEx("RegicidalRage"));
    }

    private void DtEx2HalfFull(uint id, float delay)
    {
        EwExCastMulti(id, [37736u, 37737u], delay, 6f, enter: EnterEwEx("HalfFull"));
        EwExCondition(id + 2u, 0.3f, "HalfFull", () => encounter.DtEx2HalfFullCasts > 0, "Side cleave",
            exit: ExitEwEx("HalfFull"));
    }

    private void DtEx2DawnOfAnAge(uint id, float delay)
        => EwExCast(id, 37783u, delay, 7f, "Raidwide + small arena",
            enter: EnterEwEx("DawnOfAnAgeArenaChange"), hints: ScriptTimelineHint.Raidwide);

    private void DtEx2DutysEdgeResolve(uint id)
    {
        EwExCastEnd(id, 4.9f);
        EwExCondition(id + 1u, 0.4f, "DutysEdge", () => encounter.DtEx2DutysEdgeCasts >= 1, "Line stack 1", hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 2u, 2.1f, "DutysEdge", () => encounter.DtEx2DutysEdgeCasts >= 2, "Line stack 2", hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 3u, 2.1f, "DutysEdge", () => encounter.DtEx2DutysEdgeCasts >= 3, "Line stack 3", hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 4u, 2.1f, "DutysEdge", () => encounter.DtEx2DutysEdgeCasts >= 4, "Line stack 4",
            exit: ExitEwEx("DutysEdge"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx2DawnOfAnAge1(uint id, float delay)
    {
        DtEx2DawnOfAnAge(id, delay);

        EwExCast(id + 0x1000u, 37719u, 10.2f, 4f, enter: ExitEwEx("DawnOfAnAgeArenaChange"));
        EwExCast(id + 0x1010u, 37721u, 5.4f, 5f);
        EwExCondition(id + 0x1020u, 0.9f, "ChasmOfVollokFangSmall", () => encounter.DtEx2ChasmSmallAoeCount > 0,
            enter: EnterEwEx("ChasmOfVollokFangSmall"));
        EwExCastStartMulti(id + 0x1030u, [37736u, 37737u], 2.3f);
        EwExCondition(id + 0x1031u, 5.8f, "ChasmOfVollokFangSmall", () => encounter.DtEx2ChasmSmallCasts > 0, "Swords",
            enter: EnterEwEx("HalfFull"), exit: ExitEwEx("ChasmOfVollokFangSmall"));
        EwExCastEnd(id + 0x1032u, 0.2f);
        EwExCondition(id + 0x1033u, 0.3f, "HalfFull", () => encounter.DtEx2HalfFullCasts > 0, "Side cleave",
            exit: ExitEwEx("HalfFull"));

        EwExCast(id + 0x2000u, 37761u, 4.9f, 4f, enter: EnterEwEx("ForgedTrack"));
        EwExCast(id + 0x2010u, 37726u, 4.2f, 4f, enter: EnterEwEx("ForgedTrackKnockback"));
        EwExCast(id + 0x2020u, 37727u, 4.2f, 4f);
        EwExCondition(id + 0x2030u, 8.2f, "ForgedTrack", () => encounter.DtEx2ForgedCasts > 0, "Lanes",
            enter: EnterEwEx("ChasmOfVollokPlayer"), exit: () => encounter.DtEx2SetChasmPlayerActive(true));

        EwExCastStartMulti(id + 0x3000u, [37784u], 4.9f, "Cells",
            exit: ExitEwEx("ForgedTrackKnockback", "ForgedTrack", "ChasmOfVollokPlayer"));
        EwExCastEnd(id + 0x3001u, 5f, "Raidwide + normal arena",
            exit: () => encounter.DtEx2ResetArena(false), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx2DawnOfAnAge2(uint id, float delay)
    {
        DtEx2DawnOfAnAge(id, delay);
        EwExCondition(id + 0x10u, 4.9f, "DrumOfVollokPlatforms", () => encounter.DtEx2PlatformsActive,
            enter: CombineEwEx(ExitEwEx("DawnOfAnAgeArenaChange"), EnterEwEx("DrumOfVollokPlatforms")),
            exit: ExitEwEx("DrumOfVollokPlatforms"));

        EwExCast(id + 0x1000u, 37774u, 5.3f, 7.4f, enter: EnterEwEx("DrumOfVollok", "DrumOfVollokKnockback"));
        EwExCondition(id + 0x1010u, 0.6f, "DrumOfVollok", () => encounter.DtEx2DrumFinishedStacks > 0, "Enumeration",
            exit: ExitEwEx("DrumOfVollok", "DrumOfVollokKnockback"));

        EwExCast(id + 0x2000u, 37778u, 6.1f, 5f, enter: EnterEwEx("ChasmOfVollokFangLarge"));
        EwExCast(id + 0x2010u, 37721u, 4.2f, 5f);
        EwExCastStart(id + 0x2020u, 37776u, 4.2f,
            enter: () => { encounter.ActivateEwExRule("ChasmOfVollokPlayer"); encounter.DtEx2SetChasmPlayerActive(true); });
        EwExCondition(id + 0x2021u, 4.7f, "ChasmOfVollokFangLarge", () => encounter.DtEx2ChasmLargeCasts > 0, "Swords",
            exit: ExitEwEx("ChasmOfVollokFangLarge"));
        EwExCondition(id + 0x2022u, 0.1f, "ChasmOfVollokPlayer", () => encounter.DtEx2ChasmPlayerCasts > 0, "Cells",
            exit: ExitEwEx("ChasmOfVollokPlayer"));
        EwExCastEnd(id + 0x2023u, 0.2f);
        EwExCondition(id + 0x2030u, 1.2f, "AeroIII", () => encounter.DtEx2BitingWindCount > 0,
            enter: EnterEwEx("AeroIII"));

        EwExCastMulti(id + 0x3000u, [39322u, 39323u, 39324u, 39325u], 5.2f, 9f, enter: EnterEwEx("ForwardBackwardHalf"));
        EwExCondition(id + 0x3010u, 1.1f, "ForwardBackwardHalf", () => encounter.DtEx2ForwardBackwardCasts > 0, "Cleaves",
            exit: ExitEwEx("ForwardBackwardHalf"));

        EwExCastStart(id + 0x4000u, 37748u, 2.1f, enter: EnterEwEx("DutysEdge"));
        DtEx2DutysEdgeResolve(id + 0x4010u);

        EwExCast(id + 0x5000u, 37781u, 2.1f, 5f, "Chains", enter: EnterEwEx("BurningChains"));
        EwExCast(id + 0x6000u, 37784u, 15.2f, 5f, "Raidwide + normal arena",
            exit: () =>
            {
                encounter.DeactivateEwExRule("BurningChains");
                encounter.DeactivateEwExRule("AeroIII");
                encounter.DtEx2ResetArena(true);
            }, hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx2DawnOfAnAge3(uint id, float delay)
    {
        DtEx2DawnOfAnAge(id, delay);

        EwExCast(id + 0x1000u, 37719u, 10.2f, 4f);
        EwExCast(id + 0x1010u, 37721u, 4.2f, 5f);
        EwExCondition(id + 0x1020u, 0.9f, "ChasmOfVollokFangSmall", () => encounter.DtEx2ChasmSmallAoeCount > 0,
            enter: CombineEwEx(ExitEwEx("DawnOfAnAgeArenaChange"), EnterEwEx("ChasmOfVollokFangSmall")));
        EwExCondition(id + 0x1030u, 8f, "ChasmOfVollokFangSmall", () => encounter.DtEx2ChasmSmallCasts > 0, "Swords",
            enter: EnterEwEx("ChasmOfVollokPlayer"), exit: ExitEwEx("ChasmOfVollokFangSmall"));
        EwExCastStartMulti(id + 0x1040u, [37748u], 3.3f, "Cells",
            enter: CombineEwEx(() => encounter.DtEx2SetChasmPlayerActive(true), EnterEwEx("DutysEdge")),
            exit: ExitEwEx("ChasmOfVollokPlayer"));
        DtEx2DutysEdgeResolve(id + 0x1050u);

        EwExCast(id + 0x2000u, 37761u, 5.1f, 4f, enter: EnterEwEx("ForgedTrack"));
        EwExCast(id + 0x2010u, 37726u, 4.2f, 4f, enter: EnterEwEx("ForgedTrackKnockback"));
        EwExCast(id + 0x2020u, 37727u, 4.2f, 4f);
        EwExCondition(id + 0x2030u, 8.2f, "ForgedTrack", () => encounter.DtEx2ForgedCasts > 0, "Lanes",
            enter: EnterEwEx("ChasmOfVollokPlayer"), exit: () => encounter.DtEx2SetChasmPlayerActive(true));

        EwExCastStartMulti(id + 0x3000u, [37784u], 4.9f, "Cells",
            exit: ExitEwEx("ForgedTrackKnockback", "ForgedTrack", "ChasmOfVollokPlayer"));
        EwExCastEnd(id + 0x3001u, 5f, "Raidwide + normal arena",
            exit: () => encounter.DtEx2ResetArena(false), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx2ProjectionOfTriumph1(uint id, float delay)
    {
        EwExCast(id, 37770u, delay, 5f, enter: EnterEwEx("ProjectionOfTriumph"));
        EwExCast(id + 0x10u, 37770u, 5.2f, 5f, "Swords 1");
        EwExCondition(id + 0x20u, 4.9f, "ProjectionOfTriumph", () => encounter.DtEx2TriumphCastCount >= 16, "Swords 2");
        EwExCastStartMulti(id + 0x30u, [37755u, 37756u, 37757u, 37758u], 4.5f);
        EwExCondition(id + 0x31u, 0.6f, "ProjectionOfTriumph", () => encounter.DtEx2TriumphCastCount >= 32, "Swords 3",
            enter: EnterEwEx("ForwardBackwardHalf"));
        EwExCondition(id + 0x40u, 5.0f, "ProjectionOfTriumph", () => encounter.DtEx2TriumphCastCount >= 48, "Swords 4");
        EwExCastEnd(id + 0x41u, 2.4f);
        EwExCondition(id + 0x42u, 1.1f, "ForwardBackwardHalf", () => encounter.DtEx2ForwardBackwardCasts > 0, "Cleaves",
            exit: ExitEwEx("ForwardBackwardHalf"));
        EwExCondition(id + 0x50u, 1.5f, "ProjectionOfTriumph", () => encounter.DtEx2TriumphCastCount >= 56, "Swords 5");
        EwExCastStart(id + 0x60u, 37784u, 3.6f);
        EwExCondition(id + 0x61u, 1.5f, "ProjectionOfTriumph", () => encounter.DtEx2TriumphCastCount >= 64, "Swords 6",
            exit: ExitEwEx("ProjectionOfTriumph"));
        EwExCastEnd(id + 0x62u, 3.5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx2ProjectionOfTriumph2(uint id, float delay)
    {
        EwExCast(id, 37770u, delay, 5f, enter: EnterEwEx("ProjectionOfTriumph"));
        EwExCast(id + 0x10u, 37770u, 5.2f, 5f, "Swords 1");
        EwExCastStartMulti(id + 0x20u, [37739u, 37740u], 4.9f, "Swords 2");
        EwExCondition(id + 0x30u, 5.1f, "ProjectionOfTriumph", () => encounter.DtEx2TriumphCastCount >= 32, "Swords 3",
            enter: EnterEwEx("HalfCircuitRect", "HalfCircuitDonut", "HalfCircuitCircle"));
        EwExCastEnd(id + 0x40u, 1.9f, "In/out",
            exit: ExitEwEx("HalfCircuitDonut", "HalfCircuitCircle"));
        EwExCondition(id + 0x41u, 0.3f, "HalfCircuitRect", () => encounter.EwExCount("HalfCircuitRect") > 0, "Side cleave",
            exit: ExitEwEx("HalfCircuitRect"));
        EwExCondition(id + 0x50u, 2.8f, "ProjectionOfTriumph", () => encounter.DtEx2TriumphCastCount >= 48, "Swords 4");
        EwExCondition(id + 0x60u, 5f, "ProjectionOfTriumph", () => encounter.DtEx2TriumphCastCount >= 56, "Swords 5");
        EwExCastStart(id + 0x61u, 39227u, 0.1f, enter: EnterEwEx("RegicidalRage"));
        EwExCondition(id + 0x70u, 5.0f, "ProjectionOfTriumph", () => encounter.DtEx2TriumphCastCount >= 64, "Swords 6",
            exit: ExitEwEx("ProjectionOfTriumph"));
        EwExCastEnd(id + 0x71u, 3f);
        EwExCondition(id + 0x72u, 0.1f, "RegicidalRage", () => encounter.DtEx2RegicidalCasts > 0, "Tankbuster tethers",
            exit: ExitEwEx("RegicidalRage"));
    }

    private void DtEx2BitterWhirlwind(uint id, float delay, Action? lastExit = null)
    {
        EwExCast(id, 39229u, delay, 5f, "Tankbuster 1", enter: EnterEwEx("BitterWhirlwind"));
        EwExCondition(id + 0x10u, 3.3f, "BitterWhirlwind", () => encounter.DtEx2BwCasts >= 2, "Tankbuster 2");
        EwExCondition(id + 0x11u, 3.1f, "BitterWhirlwind", () => encounter.DtEx2BwCasts >= 3, "Tankbuster 3",
            exit: CombineEwEx(ExitEwEx("BitterWhirlwind"), lastExit));
    }

    private void DtEx2ProjectionOfTurmoil1(uint id, float delay)
    {
        EwExCast(id, 39560u, delay, 5f, "Moving line with stacks", enter: EnterEwEx("ProjectionOfTurmoil"));
        DtEx2BitterWhirlwind(id + 0x100u, 45.3f, ExitEwEx("ProjectionOfTurmoil"));
    }

    private void DtEx2ProjectionOfTurmoil2(uint id, float delay)
    {
        EwExCast(id, 39560u, delay, 5f, "Moving line with stacks", enter: EnterEwEx("ProjectionOfTurmoil"));
        DtEx2HalfFull(id + 0x100u, 16.6f);
        DtEx2HalfFull(id + 0x200u, 2.9f);
        DtEx2HalfFull(id + 0x300u, 4.1f);
        DtEx2BitterWhirlwind(id + 0x400u, 3.9f, ExitEwEx("ProjectionOfTurmoil"));
    }

    private void BuildEx2ZoraalJa()
    {
        uint id = 0;
        DtEx2Actualize(id, 10.7f);
        DtEx2MultidirectionalDivideHalf(id + 0x10000u, 5.6f);
        DtEx2MultidirectionalDivideRegicidalRage(id + 0x20000u, 4.5f);
        DtEx2DawnOfAnAge1(id + 0x30000u, 8.4f);
        DtEx2ProjectionOfTriumph1(id + 0x40000u, 7.2f);
        DtEx2ProjectionOfTurmoil1(id + 0x50000u, 7.2f);
        DtEx2DawnOfAnAge2(id + 0x60000u, 8.4f);
        DtEx2ProjectionOfTriumph2(id + 0x70000u, 8.3f);
        DtEx2ProjectionOfTurmoil2(id + 0x80000u, 7.2f);
        DtEx2DawnOfAnAge3(id + 0x90000u, 8.4f);
        DtEx2MultidirectionalDivideHalf(id + 0xA0000u, 8.3f);
        EwExCast(id + 0xB0000u, 39274u, 5.3f, 10f, "Enrage");
        Add(0xFF0000u, 100f, "???", () => false);
    }

    private void BuildEx3QueenEternal()
    {
        if (encounter.EndwalkerExtremePhase == 0)
        {
            DtEx3P1Aethertithe(0x0u, 12.2f);
            DtEx3P1VirtualShiftWind(0x10000u, 7.5f);
            DtEx3P1DivideAndConquer(0x20000u, 3.1f);
            DtEx3P1RoyalDomain(0x30000u, 3.0f);
            DtEx3P1VirtualShiftEarth(0x40000u, 8.2f);
            DtEx3P1ProsecutionOfWar(0x50000u, 7.2f);
            DtEx3P1Coronation(0x60000u, 3.1f);
            DtEx3P1AbsoluteAuthority(0x70000u, 6.2f);
            DtEx3P1VirtualShiftIce(0x80000u, 12.3f);
            DtEx3P1ProsecutionOfWar(0x90000u, 8.1f);
            DtEx3P1RoyalDomain(0xA0000u, 8.2f);
            DtEx3P1LegitimateForce(0xB0000u, 6.3f);
            DtEx3P1RoyalDomain(0xC0000u, 3.1f);
            EwExCast(0xD0000u, 41034u, 3.2f, 10f, "Enrage");
        }
        else
        {
            DtEx3P2Intermission(0x0u, 0f);
            DtEx3P2RadicalShift(0x10000u, 4.1f);
            DtEx3P2DimensionalDistortion(0x20000u, 7.2f);
            DtEx3P2DyingMemory(0x30000u, 1.3f);
            DtEx3P2RadicalShift(0x40000u, 11.4f);
            DtEx3BossP2Cast(0x50000u, 41053u, 7.3f, 14f, "Enrage");
        }
    }

    private void DtEx3BossP2Cast(uint id, uint aid, float delay, float duration, string name = "",
        Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default)
    {
        EwExRawCondition(id, delay, "",
            () => encounter.Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4678u)?.Cast?.ActionId == aid,
            hints: ScriptTimelineHint.BossCastStart);
        EwExRawCondition(id + 1u, duration, name,
            () => encounter.Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4678u)?.Cast == null,
            enter: enter, exit: exit, hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void DtEx3P1Aethertithe(uint id, float delay)
    {
        EwExCastStart(id, 40972u, delay, enter: EnterEwEx("ArenaChanges"));
        EwExCastEnd(id + 1u, 3f);
        EwExCondition(id + 0x10u, 5f, "Aethertithe", () => encounter.DtEx3HasAetherAoe,
            enter: EnterEwEx("Aethertithe"));
        EwExCondition(id + 0x11u, 5.1f, "Aethertithe", () => encounter.DtEx3AetherCasts >= 1, "Cone 1",
            enter: EnterEwEx("Retribute"));
        EwExCondition(id + 0x12u, 2.9f, "Retribute", () => encounter.DtEx3RetributeCasts > 0, "Line stacks 1");
        EwExCondition(id + 0x20u, 1.2f, "Aethertithe", () => encounter.DtEx3HasAetherAoe);
        EwExCondition(id + 0x21u, 5.1f, "Aethertithe", () => encounter.DtEx3AetherCasts >= 2, "Cone 2");
        EwExCondition(id + 0x22u, 2.9f, "Retribute", () => encounter.DtEx3RetributeCasts > 2, "Line stacks 2");
        EwExCondition(id + 0x30u, 1.2f, "Aethertithe", () => encounter.DtEx3HasAetherAoe);
        EwExCondition(id + 0x31u, 5.1f, "Aethertithe", () => encounter.DtEx3AetherCasts >= 3, "Cone 3",
            exit: ExitEwEx("Aethertithe"));
        EwExCondition(id + 0x32u, 2.9f, "Retribute", () => encounter.DtEx3RetributeCasts > 4, "Line stacks 3",
            exit: ExitEwEx("Retribute"));
    }

    private void DtEx3P1ProsecutionOfWar(uint id, float delay)
    {
        EwExCast(id, 40970u, delay, 5f, "Tankbuster 1",
            enter: EnterEwEx("ProsecutionOfWar"), hints: ScriptTimelineHint.Tankbuster);
        EwExCondition(id + 2u, 3.2f, "ProsecutionOfWar", () => encounter.DtEx3PowCasts > 1, "Tankbuster 2",
            exit: ExitEwEx("ProsecutionOfWar"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void DtEx3P1DivideAndConquer(uint id, float delay)
    {
        EwExCast(id, 40983u, delay, 7.5f,
            enter: EnterEwEx("DivideAndConquerBait", "DivideAndConquerAOE"));
        EwExCondition(id + 0x10u, 0.1f, "DivideAndConquerBait", () => encounter.DtEx3DivideBaitCasts > 0, "Protean 1");
        EwExCondition(id + 0x20u, 7f, "DivideAndConquerBait", () => encounter.DtEx3DivideBaitCasts >= 8, "Protean 8",
            exit: ExitEwEx("DivideAndConquerBait"));
        EwExCondition(id + 0x30u, 4f, "DivideAndConquerAOE", () => encounter.DtEx3DivideAoeCasts > 0, "Lines",
            exit: ExitEwEx("DivideAndConquerAOE"));
    }

    private void DtEx3P1RoyalDomain(uint id, float delay)
        => EwExCast(id, 41038u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void DtEx3P1LegitimateForce(uint id, float delay)
    {
        EwExCastMulti(id, [40990u, 40992u], delay, 8f, "Side 1",
            enter: EnterEwEx("LegitimateForce"));
        EwExCondition(id + 0x10u, 3.1f, "LegitimateForce", () => encounter.DtEx3LegitimateCasts > 1, "Side 2",
            exit: ExitEwEx("LegitimateForce"));
    }

    private void DtEx3P1Coronation(uint id, float delay)
    {
        EwExCast(id, 40979u, delay, 3f);
        EwExCondition(id + 0x10u, 2.1f, "Coronation", () => encounter.DtEx3CoronationGroupCount > 0,
            enter: EnterEwEx("Coronation"));
        EwExCast(id + 0x20u, 40981u, 1.1f, 3f);
        EwExCondition(id + 0x30u, 1.2f, "AtomicRay", () => encounter.DtEx3AtomicSpreadsCount > 0,
            enter: EnterEwEx("AtomicRay"));
        EwExCondition(id + 0x40u, 4.9f, "Coronation", () => encounter.DtEx3CoronationCasts > 0, "Coronation",
            exit: ExitEwEx("Coronation"));
        EwExCondition(id + 0x41u, 1.1f, "AtomicRay", () => encounter.DtEx3AtomicFinishedSpreads > 0, "Spread",
            exit: ExitEwEx("AtomicRay"));
    }

    private void DtEx3P1AbsoluteAuthority(uint id, float delay)
    {
        EwExCast(id, 41025u, delay, 10f);
        EwExCondition(id + 0x10u, 0.1f, "AbsoluteAuthorityPuddles", () => encounter.DtEx3HasActiveCasts("AbsoluteAuthorityPuddles"), "Puddles bait",
            enter: EnterEwEx("AbsoluteAuthorityPuddles"));
        EwExCondition(id + 0x20u, 10f, "AbsoluteAuthorityExpansionBoot", () => encounter.DtEx3AbsCasts > 0, "Spread/stack",
            enter: EnterEwEx("AbsoluteAuthorityExpansionBoot", "AbsoluteAuthorityHeel"),
            exit: ExitEwEx("AbsoluteAuthorityPuddles", "AbsoluteAuthorityExpansionBoot"));
        EwExCondition(id + 0x30u, 4f, "AbsoluteAuthorityHeel", () => encounter.DtEx3HeelCasts > 0, "Stack",
            exit: ExitEwEx("AbsoluteAuthorityHeel"));
        EwExCondition(id + 0x40u, 6.9f, "AbsoluteAuthorityKnockback", () => encounter.DtEx3AbsKbCasts > 0, "Knockback",
            enter: EnterEwEx("AbsoluteAuthorityKnockback"),
            exit: ExitEwEx("AbsoluteAuthorityKnockback"));
    }

    private void DtEx3P1VirtualShiftWind(uint id, float delay)
    {
        EwExCast(id, 40985u, delay, 5f, "Raidwide (wind platform)", hints: ScriptTimelineHint.Raidwide);
        EwExCast(id + 0x10u, 40995u, 5.2f, 4f);
        EwExCondition(id + 0x20u, 0.1f, "Aeroquell", () => encounter.DtEx3AeroStacksCount > 0,
            enter: EnterEwEx("Aeroquell"));
        EwExCondition(id + 0x21u, 5f, "Aeroquell", () => encounter.DtEx3AeroStacksCount == 0, "Party stacks",
            exit: ExitEwEx("Aeroquell"));

        EwExCastStartMulti(id + 0x100u, [40990u, 40992u], 5.1f,
            enter: EnterEwEx("AeroquellTwister"));
        EwExCondition(id + 0x101u, 0.8f, "MissingLink", () => encounter.DtEx3HasLinkPartners, "Chains",
            enter: EnterEwEx("LegitimateForce", "MissingLink"));
        EwExCastEnd(id + 0x102u, 7.2f, "Side 1");
        EwExCondition(id + 0x103u, 3.1f, "LegitimateForce", () => encounter.DtEx3LegitimateCasts > 1, "Side 2",
            exit: ExitEwEx("LegitimateForce"));

        EwExCondition(id + 0x200u, 3.2f, "WindOfChange", () => encounter.DtEx3WindKbCasts > 0, "Knockback",
            enter: EnterEwEx("WindOfChange"),
            exit: ExitEwEx("WindOfChange", "MissingLink"));

        EwExCast(id + 0x300u, 40988u, 3f, 5f, "Raidwide + platform end", hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x310u, 2.6f, "AeroquellTwister", () => !encounter.DtEx3HasTwister,
            exit: ExitEwEx("AeroquellTwister"));

        DtEx3P1ProsecutionOfWar(id + 0x1000u, 4.5f);
    }

    private void DtEx3P1VirtualShiftEarth(uint id, float delay)
    {
        EwExCast(id, 40986u, delay, 5f, "Raidwide (earth platform)", hints: ScriptTimelineHint.Raidwide);
        EwExCastStart(id + 0x10u, 41000u, 5.2f, enter: EnterEwEx("VirtualShiftEarth"));
        EwExCastEnd(id + 0x11u, 4f);

        DtEx3P1LegitimateForce(id + 0x100u, 3.2f);
        EwExCondition(id + 0x120u, 5f, "LawsOfEarthBurst1", () => encounter.DtEx3EarthTowerCasts > 0, "Towers",
            enter: EnterEwEx("LawsOfEarthBurst1"),
            exit: ExitEwEx("LawsOfEarthBurst1"));

        EwExCast(id + 0x200u, 41003u, 5.2f, 7f,
            enter: EnterEwEx("GravityPillar", "GravityRay", "LawsOfEarthBurst2"));
        EwExCondition(id + 0x210u, 1f, "GravityRay", () => encounter.DtEx3GravityRayCasts > 0, "Defamations + Cones",
            exit: ExitEwEx("GravityPillar", "GravityRay"));
        EwExCondition(id + 0x220u, 0.8f, "LawsOfEarthBurst2", () => encounter.DtEx3EarthTowerCasts > 0, "Towers",
            exit: ExitEwEx("LawsOfEarthBurst2"));

        EwExCondition(id + 0x300u, 5.5f, "MeteorImpact", () => encounter.DtEx3MeteorActive,
            enter: EnterEwEx("MeteorImpact"));
        EwExCondition(id + 0x301u, 6.1f, "MeteorImpact", () => encounter.DtEx3MeteorCasts > 0, "Meteors 1",
            enter: EnterEwEx("WeightyBlow"));
        EwExCondition(id + 0x310u, 1f, "MeteorImpact", () => encounter.DtEx3MeteorActive);
        EwExCondition(id + 0x311u, 6.1f, "MeteorImpact", () => encounter.DtEx3MeteorCasts > 0, "Meteors 2",
            exit: ExitEwEx("MeteorImpact"));

        EwExCast(id + 0x400u, 41011u, 2f, 5f);
        EwExCondition(id + 0x410u, 0.1f, "WeightyBlow", () => encounter.DtEx3WeightyCasts > 0, "LOS 1");
        EwExCondition(id + 0x411u, 3.1f, "WeightyBlow", () => encounter.DtEx3WeightyCasts > 2, "LOS 2");
        EwExCondition(id + 0x412u, 3.1f, "WeightyBlow", () => encounter.DtEx3WeightyCasts > 4, "LOS 3");
        EwExCondition(id + 0x413u, 3.1f, "WeightyBlow", () => encounter.DtEx3WeightyCasts > 6, "LOS 4",
            exit: ExitEwEx("WeightyBlow"));

        EwExCast(id + 0x500u, 40988u, 0.7f, 5f, "Raidwide + platform end",
            exit: ExitEwEx("VirtualShiftEarth"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx3P1VirtualShiftIce(uint id, float delay)
    {
        EwExCast(id, 40987u, delay, 5f, "Raidwide (ice platform)",
            enter: EnterEwEx("VirtualShiftIce"), hints: ScriptTimelineHint.Raidwide);
        EwExCastStart(id + 0x10u, 41013u, 5.2f);
        EwExCastEnd(id + 0x11u, 4f, enter: EnterEwEx("LawsOfIce"));
        EwExCondition(id + 0x12u, 1f, "LawsOfIce", () => encounter.DtEx3LawsOfIceCasts > 0, "Move");
        EwExCondition(id + 0x100u, 4.3f, "Rush", () => encounter.DtEx3HasRushActivation,
            enter: EnterEwEx("Rush"),
            exit: ExitEwEx("LawsOfIce"));
        EwExCastStartMulti(id + 0x101u, [40990u, 40992u], 11.9f);
        EwExCondition(id + 0x102u, 0.3f, "Rush", () => encounter.DtEx3RushCasts > 0, "Stretch tethers",
            exit: ExitEwEx("Rush"));
        EwExCastEnd(id + 0x103u, 7.7f, "Side 1", enter: EnterEwEx("LegitimateForce"));
        EwExCondition(id + 0x104u, 3.1f, "LegitimateForce", () => encounter.DtEx3LegitimateCasts > 1, "Side 2",
            exit: ExitEwEx("LegitimateForce"));

        EwExCast(id + 0x200u, 41013u, 6.1f, 4f, enter: EnterEwEx("LawsOfIce"));
        EwExCondition(id + 0x202u, 1f, "LawsOfIce", () => encounter.DtEx3LawsOfIceCasts > 0, "Move",
            enter: EnterEwEx("IceDart", "RaisedTribute"));
        EwExCondition(id + 0x210u, 6.1f, "IceDart", () => encounter.DtEx3IceDartCasts > 0, "Tethers + Line stack 1",
            exit: ExitEwEx("LawsOfIce"));
        EwExCondition(id + 0x220u, 7.1f, "IceDart", () => encounter.DtEx3IceDartCasts > 2, "Tethers + Line stack 2");
        EwExCondition(id + 0x230u, 7.1f, "IceDart", () => encounter.DtEx3IceDartCasts > 4, "Tethers + Line stack 3");
        EwExCondition(id + 0x240u, 7.1f, "IceDart", () => encounter.DtEx3IceDartCasts > 6, "Tethers + Line stack 4",
            exit: ExitEwEx("IceDart", "RaisedTribute"));

        EwExCast(id + 0x300u, 40988u, 3.1f, 5f, "Raidwide + platform end",
            exit: ExitEwEx("VirtualShiftIce"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx3P2Intermission(uint id, float delay)
    {
        EwExCast(id, 41034u, delay, 10f);
        EwExTargetable(id + 0x10u, false, 0.2f, "Boss disappears + Raidwide",
            hints: ScriptTimelineHint.Raidwide);
        EwExRawCondition(id + 0x20u, 24.8f, "Boss appears",
            () => encounter.Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x4678u && a.Actor.Targetable),
            hints: ScriptTimelineHint.DowntimeEnd);
    }

    private void DtEx3P2RadicalShift(uint id, float delay)
    {
        DtEx3BossP2Cast(id, 41039u, delay, 11f, "Raidwide (platform change)",
            enter: EnterEwEx("RadicalShift", "VirtualShiftIce", "RadicalShiftAOE"),
            hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x10u, 5.2f, "RadicalShiftAOE", () => encounter.DtEx3RadicalFinishedSpreads > 0, "Spread",
            exit: CombineEwEx(ExitEwEx("RadicalShiftAOE"), EnterEwEx("RadicalShiftAOE")));
        DtEx3BossP2Cast(id + 0x100u, 41039u, 3f, 11f, "Raidwide (platform change)",
            hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x110u, 5.2f, "RadicalShiftAOE", () => encounter.DtEx3RadicalFinishedSpreads > 0, "Spread",
            exit: ExitEwEx("RadicalShiftAOE"));
        DtEx3BossP2Cast(id + 0x200u, 30354u, 3f, 5f, "Raidwide + platform end",
            exit: ExitEwEx("RadicalShift", "VirtualShiftIce"),
            hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx3P2DimensionalDistortion(uint id, float delay)
    {
        DtEx3BossP2Cast(id, 41042u, delay, 4f,
            enter: EnterEwEx("DimensionalDistortion"));
        EwExCondition(id + 0x10u, 1f, "DimensionalDistortion", () => encounter.DtEx3DistortionCasts > 0, "Exaflares start");

        DtEx3BossP2Cast(id + 0x100u, 41045u, 5.2f, 5f, "Front half cleave",
            enter: EnterEwEx("TyrannysGraspAOE", "TyrannysGraspTowers"),
            exit: ExitEwEx("DimensionalDistortion", "TyrannysGraspAOE"));
        EwExCondition(id + 0x110u, 1.2f, "TyrannysGraspTowers", () => encounter.DtEx3TyrannyTowerCasts >= 1, "Tankbuster tower 1",
            hints: ScriptTimelineHint.Tankbuster);
        EwExCondition(id + 0x120u, 2.7f, "TyrannysGraspTowers", () => encounter.DtEx3TyrannyTowerCasts >= 2, "Tankbuster tower 2",
            exit: ExitEwEx("TyrannysGraspTowers"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void DtEx3P2DyingMemory(uint id, float delay)
    {
        EwExCondition(id, delay, "DyingMemory", () => encounter.EwExCount("DyingMemory") > 0, "Raidwide 1",
            enter: EnterEwEx("DyingMemory"), exit: ExitEwEx("DyingMemory"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x10u, 7.8f, "DyingMemoryLast", () => encounter.EwExCount("DyingMemoryLast") > 0, "Raidwide 8",
            enter: EnterEwEx("DyingMemoryLast"), exit: ExitEwEx("DyingMemoryLast"), hints: ScriptTimelineHint.Raidwide);

        EwExRawCondition(id + 0x100u, 3.1f, "",
            () => encounter.Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4678u)?.Cast?.ActionId == 41050u,
            enter: EnterEwEx("RoyalBanishment"), hints: ScriptTimelineHint.BossCastStart);
        EwExRawCondition(id + 0x101u, 5f, "",
            () => encounter.Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4678u)?.Cast == null,
            hints: ScriptTimelineHint.BossCastEnd);
        EwExCondition(id + 0x110u, 0.8f, "RoyalBanishment", () => encounter.DtEx3BanishmentCasts > 0, "Line stack 1");
        EwExCondition(id + 0x120u, 6f, "RoyalBanishment", () => encounter.DtEx3BanishmentCasts >= 7);
        EwExCondition(id + 0x130u, 3f, "RoyalBanishment", () => encounter.DtEx3BanishmentCasts >= 8, "Line stack 8",
            exit: ExitEwEx("RoyalBanishment"), hints: ScriptTimelineHint.Raidwide);
    }

    private void BuildEx4Zelenia()
    {
        if (encounter.EndwalkerExtremePhase == 0)
        {
            DtEx4ThornedCatharsis(0x0u, 6.2f);
            DtEx4AlexandrianHoly(0x10000u, 11.5f);
            DtEx4SpecterOfTheLost(0x20000u, 0.8f);
            DtEx4EscelonsFall1(0x30000u, 6.6f);
            DtEx4StockBreak(0x40000u, 10.3f);
            Add(0x50000u, 3f, "Blessed Barricade", () => false);
        }
        else if (encounter.EndwalkerExtremePhase == 1)
        {
            DtEx4BlessedBarricade(0x0u, 4.3f);
            Add(0x10000u, 8.2f, "Enrage", () => false);
        }
        else
        {
            DtEx4AlexandrianThunderIIplusIII(0x0u, 33.3f, includePhaseEnter: true);
            DtEx4ThornedCatharsis(0x10000u, 2.5f);
            DtEx4AlexandrianThunderIV(0x20000u, 20.3f);
            DtEx4SpecterOfTheLost(0x30000u, 2.4f);
            DtEx4RosebloodBloomIII(0x40000u, 22.7f);
            DtEx4ThornedCatharsis(0x50000u, 3.3f);
            DtEx4EscelonsFall2(0x60000u, 8.5f);
            DtEx4StockBreak(0x70000u, 10.4f);
            DtEx4RosebloodBloomIV(0x80000u, 15.1f);
            DtEx4ThornedCatharsis(0x90000u, 6.3f);
            DtEx4EscelonsFall3(0xA0000u, 8.6f);
            DtEx4StockBreak(0xB0000u, 8.5f);
            DtEx4RosebloodBloomV(0xC0000u, 17f);
            DtEx4SpecterOfTheLost(0xD0000u, 2.4f);
            DtEx4RosebloodBloomVI(0xE0000u, 24.9f);
            DtEx4AlexandrianThunderIIplusIII(0xF0000u, 20.6f);
            DtEx4ThornedCatharsis(0x100000u, 2.4f);
            DtEx4SpecterOfTheLost(0x110000u, 3f);
            DtEx4StockBreak(0x120000u, 14.8f);
            DtEx4StockBreak(0x130000u, 10f);
            DtEx4StockBreak(0x140000u, 10f);
            Add(0x150000u, 22f, "Enrage", () => false);
        }
    }

    private void DtEx4ThornedCatharsis(uint id, float delay)
        => EwExCast(id, 43166u, delay, 5f, "Raidwide", hints: ScriptTimelineHint.Raidwide);

    private void DtEx4AlexandrianHoly(uint id, float delay)
    {
        EwExCondition(id, delay, "ShockSpread", () => encounter.DtEx4ShockBaitsCount != 0, "Baits appear",
            enter: EnterEwEx("Towers1", "ShockSpread"));
        EwExCondition(id + 0x10u, 2.3f, "Towers1", () => encounter.DtEx4Towers1Count != 0, "Towers appear");
        EwExCondition(id + 0x20u, 5.7f, "ShockSpread", () => encounter.DtEx4ShockSpreadCasts != 0, "Baits turn into AOEs",
            enter: EnterEwEx("ShockAOE"),
            exit: ExitEwEx("ShockSpread"));
        EwExCondition(id + 0x30u, 1.2f, "Towers1", () => encounter.DtEx4Towers1Casts != 0, "Towers resolve",
            exit: ExitEwEx("Towers1"));
        EwExCondition(id + 0x40u, 4.2f, "ShockAOE", () => encounter.DtEx4ShockAoeDone, "AOEs disappear",
            exit: ExitEwEx("ShockAOE"));
    }

    private void DtEx4SpecterOfTheLost(uint id, float delay)
    {
        EwExCondition(id, delay, "SpecterOfTheLost", () => encounter.DtEx4SpecterActive, "Tank tethers appear",
            enter: EnterEwEx("SpecterOfTheLost"));
        EwExCondition(id + 0x10u, 7.7f, "SpecterOfTheLost", () => encounter.DtEx4SpecterCasts != 0, "Tankbusters",
            exit: ExitEwEx("SpecterOfTheLost"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void DtEx4EscelonsFall1(uint id, float delay)
    {
        EwExCast(id, 43181u, delay, 13f, "Select bait order",
            enter: EnterEwEx("EscelonsFall"));
        DtEx4EscelonsFallWaves(id, 0x30u, 1f);
    }

    private void DtEx4StockBreak(uint id, float delay)
    {
        EwExCondition(id, delay, "StockBreak", () => encounter.DtEx4StockBreakCasts != 0, "Stack hit 1",
            enter: EnterEwEx("StockBreak"));
        EwExCondition(id + 0x10u, 3.3f, "StockBreak", () => encounter.DtEx4StockBreakCasts == 2, "Stack hit 4",
            exit: ExitEwEx("StockBreak"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx4BlessedBarricade(uint id, float delay)
    {
        EwExCondition(id, delay, "RosebloodDrop", () => encounter.DtEx4RosebloodDropActiveCount != 0, "Adds become targetable",
            enter: EnterEwEx("RosebloodDrop", "Towers2", "SpearpointPushAOE", "SpearpointPushBait"));
        for (var i = 0; i < 4; ++i)
        {
            var baseOff = (uint)(0x50 * i);
            EwExCondition(id + baseOff + 0x10u, i == 0 ? 3.8f : 5.2f, "SpearpointPushBait",
                () => encounter.DtEx4SpearpointBaitsCount != 0, $"Baits {i + 1} appear");
            if (i < 3)
                EwExCondition(id + baseOff + 0x20u, 1f, "Towers2",
                    () => encounter.DtEx4Towers2Count != 0, $"Towers {i + 1} appear");
            EwExCondition(id + baseOff + (i > 2 ? 0x20u : 0x30u), i == 3 ? 5.3f : 4.3f, "SpearpointPushAOE",
                () => encounter.DtEx4SpearpointAoesCount != 0, $"Baits {i + 1} end + AOEs {i + 1} appear");
            EwExCondition(id + baseOff + (i > 2 ? 0x30u : 0x40u), 1.5f, "SpearpointPushAOE",
                () => encounter.DtEx4SpearpointAoesCount == 0, $"AOEs {i + 1} resolve");
            if (i < 3)
                EwExCondition(id + baseOff + 0x50u, 0.3f, "Towers2",
                    () => encounter.DtEx4Towers2Count == 0, $"Towers {i + 1} resolve");
        }
    }

    private void DtEx4AlexandrianThunderIIplusIII(uint id, float delay, bool includePhaseEnter = false)
    {
        EwExCondition(id, delay, "AlexandrianThunderII", () => encounter.DtEx4ThunderIICasts != 0, "Rotation start",
            enter: includePhaseEnter
                ? EnterEwEx("ArenaChanges", "FloorTiles", "ActiveTiles", "AlexandrianThunderII")
                : EnterEwEx("ActiveTiles", "AlexandrianThunderII"));
        EwExCondition(id + 0x10u, 14.2f, "AlexandrianThunderII", () => encounter.DtEx4ThunderIICasts == 45, "Rotation end",
            exit: ExitEwEx("AlexandrianThunderII"));
        EwExCondition(id + 0x20u, 0.5f, "AlexandrianThunderIIISpread", () => encounter.DtEx4ThunderIIISpreadsCount != 0, "Spreads appear",
            enter: EnterEwEx("AlexandrianThunderIIISpread"));
        EwExCondition(id + 0x30u, 5f, "AlexandrianThunderIIISpread", () => encounter.DtEx4ThunderIIIFinishedSpreads > 5, "Spreads resolved",
            exit: ExitEwEx("ActiveTiles", "AlexandrianThunderIIISpread"));
    }

    private void DtEx4AlexandrianThunderIV(uint id, float delay)
    {
        EwExCondition(id, delay, "AlexandrianThunderIV", () => encounter.DtEx4ThunderIVCasts != 0, "In OR Out AOE 1 + Cone AOE 1",
            enter: EnterEwEx("ActiveTiles", "ThunderSlash", "AlexandrianThunderIV"));
        for (var i = 2; i <= 3; ++i)
        {
            var casts = i;
            EwExCondition(id + (uint)((i - 1) * 0x10u), 1f, "ThunderSlash", () => encounter.DtEx4ThunderSlashCasts == casts, $"Cone AOE {i}");
        }
        EwExCondition(id + 0x30u, 1f, "AlexandrianThunderIV", () => encounter.DtEx4ThunderIVCasts == 2, "In OR Out AOE 2 + Cone AOE 4",
            exit: ExitEwEx("ActiveTiles", "AlexandrianThunderIV"));
        for (var i = 5; i <= 6; ++i)
        {
            var casts = i;
            EwExCondition(id + (uint)((i - 1) * 0x10u), 1f, "ThunderSlash", () => encounter.DtEx4ThunderSlashCasts == casts, $"Cone AOE {i}",
                exit: i == 6 ? ExitEwEx("ThunderSlash") : null);
        }
    }

    private void DtEx4RosebloodBloomIII(uint id, float delay)
    {
        EwExCondition(id, delay, "DonutSectorTowers", () => encounter.DtEx4DonutTowersCount != 0, "Towers appear",
            enter: EnterEwEx("DonutSectorTowers", "Emblazon"));
        EwExCondition(id + 0x10u, 1.9f, "Emblazon", () => encounter.DtEx4EmblazonTowersCount != 0, "Rose markers appear");
        EwExCondition(id + 0x20u, 6.8f, "Emblazon", () => encounter.DtEx4EmblazonCasts != 0, "Rose markers resolve",
            exit: ExitEwEx("Emblazon"));
        EwExCondition(id + 0x30u, 4.3f, "DonutSectorTowers", () => encounter.DtEx4DonutTowersCasts != 0, "Towers resolve",
            exit: ExitEwEx("DonutSectorTowers"));
    }

    private void DtEx4EscelonsFall2(uint id, float delay)
    {
        EwExCast(id, 43186u, delay, 3f);
        EwExCondition(id + 0x10u, 7.9f, "ShockSpread", () => encounter.DtEx4ShockBaitsCount != 0, "Baits appear",
            enter: EnterEwEx("ShockSpread"));
        EwExCastStart(id + 0x20u, 43181u, 1.3f,
            enter: EnterEwEx("EscelonsFall"));
        EwExCondition(id + 0x30u, 2f, "AlexandrianBanishII", () => encounter.DtEx4BanishIIStacksCount != 0, "Stacks appear",
            enter: EnterEwEx("AlexandrianBanishII"));
        EwExCondition(id + 0x40u, 4.7f, "ShockSpread", () => encounter.DtEx4ShockSpreadCasts != 0, "Baits turn into AOEs",
            enter: EnterEwEx("ShockAOE"),
            exit: ExitEwEx("ShockSpread"));
        EwExCondition(id + 0x50u, 1.1f, "AlexandrianBanishII", () => encounter.DtEx4BanishIIStacksCount == 0, "Stacks resolve",
            exit: ExitEwEx("AlexandrianBanishII"));
        EwExCondition(id + 0x60u, 4.4f, "ShockAOE", () => encounter.DtEx4ShockAoeDone, "AOEs disappear",
            exit: ExitEwEx("ShockAOE"));
        DtEx4EscelonsFallWaves(id, 0x70u, 1.7f);
    }

    private void DtEx4RosebloodBloomIV(uint id, float delay)
    {
        EwExCondition(id, delay, "Emblazon", () => encounter.DtEx4EmblazonTowersCount != 0, "Rose markers appear",
            enter: () =>
            {
                encounter.ActivateEwExRule("Emblazon");
                encounter.ActivateEwExRule("ActiveTiles");
                encounter.ActivateEwExRule("AlexandrianThunderIIIAOE");
                encounter.DtEx4SetEmblazonMechanic(false);
            });
        EwExCondition(id + 0x10u, 2.3f, "AlexandrianThunderIIISpread", () => encounter.DtEx4ThunderIIISpreadsCount != 0, "Spreads appear",
            enter: EnterEwEx("AlexandrianThunderIIISpread"));
        EwExCondition(id + 0x20u, 4.5f, "Emblazon", () => encounter.DtEx4EmblazonCasts != 0, "Rose markers resolve",
            exit: () => encounter.DtEx4ClearEmblazonTowers());
        EwExCondition(id + 0x30u, 0.5f, "AlexandrianThunderIIISpread", () => encounter.DtEx4ThunderIIISpreadsCount == 0, "Spreads resolve",
            exit: ExitEwEx("AlexandrianThunderIIISpread"));
        EwExCondition(id + 0x40u, 0.1f, "AlexandrianThunderIIIAOE", () => encounter.DtEx4ThunderIIIOrderCasts != 0, "Circle AOEs",
            exit: ExitEwEx("ActiveTiles", "AlexandrianThunderIIIAOE"));
        EwExCondition(id + 0x50u, 7.8f, "ThornyVine", () => encounter.DtEx4VineAssigned, "Chains appear",
            enter: EnterEwEx("ThornyVine"),
            exit: ExitEwEx("Emblazon"));
        EwExCondition(id + 0x60u, 0.3f, "AlexandrianBanishIII", () => encounter.DtEx4BanishIIIBaitCount != 0, "Stack appears",
            enter: EnterEwEx("AlexandrianBanishIIITargetHint", "AlexandrianBanishIII"));
        EwExCondition(id + 0x70u, 3.4f, "ThornyVine", () => encounter.DtEx4VineCasts > 1, "Chains resolve",
            exit: ExitEwEx("ThornyVine"), maxOverdue: 15f);
        EwExCondition(id + 0x80u, 1.5f, "AlexandrianBanishIII", () => encounter.DtEx4BanishIIICasts != 0, "Stack resolves",
            exit: ExitEwEx("AlexandrianBanishIII", "AlexandrianBanishIIITargetHint"));
    }

    private void DtEx4EscelonsFall3(uint id, float delay)
    {
        EwExCast(id, 43186u, delay, 3f);
        EwExCastStart(id + 0x10u, 43181u, 3.1f, enter: EnterEwEx("EscelonsFall"));
        EwExCondition(id + 0x20u, 9.9f, "PowerBreak", () => encounter.DtEx4PowerBreakCasts != 0, "Half room cleave 1",
            enter: EnterEwEx("PowerBreak"));
        DtEx4EscelonsFallWaves(id, 0x30u, 4f);
        EwExCondition(id + 0x70u, 1.9f, "PowerBreak", () => encounter.DtEx4PowerBreakCasts == 2, "Half room cleave 2",
            exit: ExitEwEx("PowerBreak"));
    }

    private void DtEx4EscelonsFallWaves(uint id, uint extra, float delay1)
    {
        for (var i = 1; i <= 4; ++i)
        {
            var casts = i * 4;
            EwExCondition(id + extra + (uint)((i - 1) * 0x10u), i == 1 ? delay1 : 3.1f, "EscelonsFall",
                () => encounter.DtEx4EscelonsCasts == casts, $"Baits {i}",
                exit: i == 4 ? ExitEwEx("EscelonsFall") : null);
        }
    }

    private void DtEx4RosebloodBloomV(uint id, float delay)
    {
        EwExCondition(id, delay, "ValorousAscension", () => encounter.EwExCount("ValorousAscension") != 0, "Raidwide 1",
            enter: EnterEwEx("ValorousAscension", "ValorousAscensionRect"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x10u, 1.8f, "ValorousAscension", () => encounter.EwExCount("ValorousAscension") == 3, "Raidwide 3",
            exit: CombineEwEx(ExitEwEx("ValorousAscension"), EnterEwEx("ActiveTiles", "ThunderSlash", "AlexandrianThunderIV")));
        EwExCondition(id + 0x20u, 9.2f, "ValorousAscensionRect", () => encounter.DtEx4ValorousRectCasts != 0, "Line AOEs 1");
        EwExCondition(id + 0x30u, 0.1f, "AlexandrianThunderIV", () => encounter.DtEx4ThunderIVCasts != 0, "In OR Out AOE 1 + Cone AOE 1");
        for (var i = 2; i <= 3; ++i)
        {
            var casts = i;
            EwExCondition(id + 0x30u + (uint)((i - 1) * 0x10u), 1f, "ThunderSlash", () => encounter.DtEx4ThunderSlashCasts == casts, $"Cone AOE {i}");
        }
        EwExCondition(id + 0x60u, 0.8f, "ValorousAscensionRect", () => encounter.DtEx4ValorousRectCasts == 4, "Line AOEs 2",
            exit: ExitEwEx("ValorousAscensionRect"));
        EwExCondition(id + 0x70u, 0.1f, "AlexandrianThunderIV", () => encounter.DtEx4ThunderIVCasts == 2, "In OR Out AOE 2 + Cone AOE 4",
            exit: ExitEwEx("ActiveTiles", "AlexandrianThunderIV"));
        for (var i = 5; i <= 6; ++i)
        {
            var casts = i;
            EwExCondition(id + 0x40u + (uint)((i - 1) * 0x10u), 1f, "ThunderSlash", () => encounter.DtEx4ThunderSlashCasts == casts, $"Cone AOE {i}",
                exit: i == 6 ? ExitEwEx("ThunderSlash") : null);
        }
    }

    private void DtEx4RosebloodBloomVI(uint id, float delay)
    {
        EwExCondition(id, delay, "Emblazon", () => encounter.DtEx4EmblazonAllowed != 0, "Rose markers appear",
            enter: () =>
            {
                encounter.ActivateEwExRule("Emblazon");
                encounter.DtEx4SetEmblazonMechanic(true);
                encounter.ActivateEwExRule("DonutSectorTowers");
            });
        EwExCondition(id + 0x10u, 0.1f, "DonutSectorTowers", () => encounter.DtEx4DonutTowersCount != 0, "Towers appear");
        EwExCondition(id + 0x20u, 6.8f, "Emblazon", () => encounter.DtEx4EmblazonCasts != 0, "Rose markers resolve",
            enter: EnterEwEx("HolyHazard"),
            exit: ExitEwEx("Emblazon"));
        EwExCondition(id + 0x30u, 3.3f, "HolyHazard", () => encounter.DtEx4HolyHazardCasts != 0, "Cone AOEs 1");
        EwExCondition(id + 0x40u, 3f, "HolyHazard", () => encounter.DtEx4HolyHazardCasts == 4, "Cone AOEs 2",
            exit: ExitEwEx("HolyHazard"));
        EwExCondition(id + 0x50u, 0.1f, "DonutSectorTowers", () => encounter.DtEx4DonutTowersCasts != 0, "Towers resolve",
            exit: ExitEwEx("DonutSectorTowers"));
    }

    // ==================== Ex5Necron ====================
    private void BuildEx5Necron()
    {
        if (encounter.EndwalkerExtremePhase == 0)
        {
            DtEx5BlueShockwave(0x0u, 7.2f, EnterEwEx("Wipe", "Intermission", "BlueShockwave"));
            DtEx5FearOfDeath1(0x10000u, 5f);
            DtEx5ColdGrip(0x20000u, 5.2f);
            DtEx5MementoMori(0x30000u, 10.6f);
            DtEx5SoulReaping1(0x40000u, 15.6f);
            DtEx5FearOfDeath2(0x50000u, 13.8f);
            DtEx5SoulReaping2(0x60000u, 7.1f);
            DtEx5GrandCross(0x70000u, 14.8f);
            EwExRawCondition(0x80000u, 9.6f, "Intermission", () => false);
        }
        else if (encounter.EndwalkerExtremePhase == 1)
        {
            DtEx5DarknessOfEternity(0x0u, 50.4f);
            DtEx5Prisons(0x10000u, 13.5f);
        }
        else
        {
            DtEx5Phase3Specter(0x0u, 17.9f);
            DtEx5RelentlessReaping(0x10000u, 40.1f);
            DtEx5CircleSoulReaping(0x20000u, 20.9f);
            DtEx5MassMacabre(0x30000u, 12.9f);
            DtEx5RelentlessReaping(0x40000u, 39.2f);
            DtEx5FearOfDeath1(0x50000u, 1.7f);
            DtEx5CircleInvitation(0x60000u, 15.3f);
            DtEx5MementoMori(0x70000u, 7.3f);
            DtEx5ColdGrip(0x80000u, 4.7f);
            DtEx5GrandCross(0x90000u, 11.6f);
            EwExTargetable(0xA0000u, false, 19.7f, "Enrage");
        }
    }

    private void DtEx5BlueShockwave(uint id, float delay, Action? extraEnter = null)
    {
        EwExCondition(id, delay, "BlueShockwave", () => encounter.DtEx5BlueBaitCount != 0, "Tank swap",
            enter: extraEnter ?? EnterEwEx("BlueShockwave"));
        EwExCondition(id + 0x10u, 7.2f, "BlueShockwave", () => encounter.DtEx5BlueCasts != 0, "Tankbuster 1",
            hints: ScriptTimelineHint.Tankbuster);
        EwExCondition(id + 0x20u, 4f, "BlueShockwave", () => encounter.DtEx5BlueCasts >= 2, "Tankbuster 2",
            exit: ExitEwEx("BlueShockwave"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void DtEx5FearOfDeath1(uint id, float delay)
    {
        EwExCast(id, 44550u, delay, 5f, "Raidwide",
            enter: EnterEwEx("FearOfDeath", "FearOfDeathAOE", "ChokingGraspBait1"),
            exit: ExitEwEx("FearOfDeath"),
            hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x10u, 3.2f, "FearOfDeathAOE", () => encounter.DtEx5FearCasts != 0, "Circle AOEs",
            exit: ExitEwEx("FearOfDeathAOE"));
        EwExCondition(id + 0x20u, 2.7f, "ChokingGraspBait1", () => encounter.DtEx5GraspBait1Casts != 0, "Baited line AOEs",
            exit: ExitEwEx("ChokingGraspBait1"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx5FearOfDeath2(uint id, float delay)
    {
        EwExCondition(id, delay, "FearOfDeath", () => !encounter.EwExHas("FearOfDeath"), "Raidwide",
            enter: EnterEwEx("FearOfDeath", "FearOfDeathAOE", "ChokingGraspBait1"),
            exit: ExitEwEx("FearOfDeath"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x10u, 3.2f, "FearOfDeathAOE", () => encounter.DtEx5FearCasts != 0, "Circle AOEs",
            exit: ExitEwEx("FearOfDeathAOE"));
        EwExCondition(id + 0x20u, 2.7f, "ChokingGraspBait1", () => encounter.DtEx5GraspBait1Casts != 0, "Baited line AOEs",
            exit: ExitEwEx("ChokingGraspBait1"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x30u, 4.3f, "TheEndsEmbrace", () => encounter.DtEx5EndsFinishedSpreads != 0, "Spreads resolve",
            enter: EnterEwEx("TheEndsEmbrace"), exit: ExitEwEx("TheEndsEmbrace"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x40u, 0.6f, "ChokingGraspBait2", () => encounter.DtEx5GraspBait2Count != 0, "Baited line AOEs start",
            enter: EnterEwEx("ChokingGraspBait2"));
        EwExCondition(id + 0x50u, 2.5f, "ChokingGrasp", () => encounter.Casts.Any(c => c.Rule.Component == "ChokingGrasp"), "Baited line AOEs end",
            enter: EnterEwEx("ChokingGrasp"), exit: ExitEwEx("ChokingGraspBait2"));
        EwExCondition(id + 0x60u, 0.9f, "BlueShockwave", () => encounter.DtEx5BlueBaitCount != 0, "Tank swap",
            enter: EnterEwEx("BlueShockwave"));
        EwExCondition(id + 0x70u, 2.4f, "ChokingGrasp", () => !encounter.Casts.Any(c => c.Rule.Component == "ChokingGrasp"), "Baited line AOEs resolve",
            exit: ExitEwEx("ChokingGrasp"));
        EwExCondition(id + 0x80u, 4.7f, "BlueShockwave", () => encounter.DtEx5BlueCasts != 0, "Tankbuster 1",
            hints: ScriptTimelineHint.Tankbuster);
        EwExCondition(id + 0x90u, 4.1f, "BlueShockwave", () => encounter.DtEx5BlueCasts >= 2, "Tankbuster 2",
            exit: ExitEwEx("BlueShockwave"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void DtEx5ColdGrip(uint id, float delay)
    {
        EwExCondition(id, delay, "ColdGripExistentialDread", () => encounter.DtEx5ColdCasts != 0, "Cleaves 1",
            enter: EnterEwEx("ColdGripExistentialDread"));
        EwExCondition(id + 0x10u, 1.6f, "ColdGripExistentialDread", () => encounter.DtEx5ColdCasts >= 3, "Cleave 2",
            exit: ExitEwEx("ColdGripExistentialDread"));
    }

    private void DtEx5MementoMori(uint id, float delay)
    {
        EwExCondition(id, delay, "MementoMori", () => encounter.DtEx5MementoCasts != 0, "Line AOE",
            enter: EnterEwEx("SmiteOfGloom", "ChokingGraspMM", "MementoMori"));
        EwExCondition(id + 0x10u, 1.1f, "MementoMori", () => !encounter.DtEx5IsDefaultArena, "Arena split");
        EwExCondition(id + 0x20u, 5.2f, "ChokingGraspMM", () => encounter.DtEx5MmGraspCasts != 0, "Line AOEs",
            exit: ExitEwEx("ChokingGraspMM"));
        EwExCondition(id + 0x30u, 0.8f, "SmiteOfGloom", () => encounter.DtEx5SmiteCasts != 0, "Spreads resolve",
            exit: ExitEwEx("SmiteOfGloom"));
        EwExCondition(id + 0x40u, 4f, "MementoMori", () => encounter.DtEx5IsDefaultArena, "Restore arena",
            exit: ExitEwEx("MementoMori"));
    }

    private void DtEx5SoulReaping1(uint id, float delay)
    {
        EwExCondition(id, delay, "Aetherblight", () => encounter.DtEx5AetherCasts != 0, "AOE resolves",
            enter: EnterEwEx("Shockwave", "Aetherblight"),
            exit: () => { encounter.DtEx5SetAetherShow(false); encounter.DtEx5ResetAetherCasts(); });
        EwExCondition(id + 0x10u, 0.2f, "Shockwave", () => encounter.DtEx5ShockwaveCasts != 0, "Stacks resolve",
            exit: ExitEwEx("Shockwave"));
    }

    private void DtEx5SoulReaping2(uint id, float delay)
    {
        EwExCondition(id, delay, "Aetherblight", () => encounter.DtEx5AetherCasts != 0, "AOE resolves",
            enter: () =>
            {
                encounter.ActivateEwExRule("Shockwave");
                encounter.DtEx5SetAetherShow(true);
                encounter.DtEx5UpdateAetherAoes(7.1d);
            },
            exit: ExitEwEx("Aetherblight"));
        EwExCondition(id + 0x10u, 0.2f, "Shockwave", () => encounter.DtEx5ShockwaveCasts != 0, "Stacks resolve",
            exit: ExitEwEx("Shockwave"));
    }

    private void DtEx5GrandCross(uint id, float delay)
    {
        EwExCondition(id, delay, "GrandCross", () => encounter.DtEx5GcCasts != 0, "Raidwide",
            enter: EnterEwEx("GrandCross", "GrandCrossArenaChange", "GrandCrossRect"),
            exit: ExitEwEx("GrandCross"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x10u, 1.1f, "GrandCrossArenaChange", () => !encounter.DtEx5IsDefaultArena, "Arena change",
            exit: ExitEwEx("GrandCrossArenaChange"));
        EwExCondition(id + 0x20u, 7.1f, "GrandCrossBait", () => encounter.DtEx5GcBaitCasts != 0, "Baited circle AOEs 1",
            enter: EnterEwEx("GrandCrossBait"));
        EwExCondition(id + 0x30u, 1f, "Shock", () => encounter.DtEx5GcShocksCount != 0, "Spreads + Towers 1 appear",
            enter: EnterEwEx("GrandCrossSpread", "Shock"));
        EwExCondition(id + 0x40u, 1f, "GrandCrossBait", () => encounter.DtEx5GcBaitCasts != 0, "Baited circle AOEs 2",
            enter: () => encounter.GetType());
        EwExCondition(id + 0x50u, 0.5f, "GrandCrossRect", () => encounter.DtEx5GcRectCasts != 0, "Line AOE 1");
        EwExCondition(id + 0x60u, 1.9f, "GrandCrossRect", () => encounter.DtEx5GcRectCasts == 2, "Line AOE 2");
        EwExCondition(id + 0x70u, 1.6f, "Shock", () => encounter.DtEx5GcShocksCount == 0, "Spreads + Towers 1 resolve");
        EwExCondition(id + 0x80u, 3.1f, "GrandCrossRect", () => encounter.DtEx5GcRectCasts == 3, "Line AOE 3");
        EwExCondition(id + 0x90u, 2.9f, "Shock", () => encounter.DtEx5GcShocksCount != 0, "Spreads + Towers 2 appear");
        EwExCondition(id + 0xA0u, 1.2f, "GrandCrossRect", () => encounter.DtEx5GcRectCasts == 4, "Line AOE 4");
        EwExCondition(id + 0xB0u, 2.6f, "GrandCrossRect", () => encounter.DtEx5GcRectCasts == 5, "Line AOE 5",
            exit: ExitEwEx("GrandCrossRect"));
        EwExCondition(id + 0xC0u, 1.2f, "Shock", () => encounter.DtEx5GcShocksCount == 0, "Spreads + Towers 2 resolve",
            exit: ExitEwEx("GrandCrossSpread", "Shock"));
        EwExCondition(id + 0xD0u, 7.1f, "GrandCrossBait", () => encounter.DtEx5GcBaitCasts != 0, "Baited circle AOEs 3",
            enter: EnterEwEx("GrandCrossProx", "GrandCrossRW"));
        EwExCondition(id + 0xE0u, 1.6f, "GrandCrossProx", () => encounter.DtEx5GcProxCasts != 0, "Proximity AOE",
            exit: ExitEwEx("GrandCrossRW", "GrandCrossProx"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0xF0u, 0.4f, "GrandCrossBait", () => encounter.DtEx5GcBaitCasts != 0, "Baited circle AOEs 4",
            exit: ExitEwEx("GrandCrossBait"));
        EwExCondition(id + 0x100u, 12.5f, "NeutronRing", () => encounter.DtEx5NeutronCasts != 0, "Raidwide + restore Arena",
            enter: CombineEwEx(EnterEwEx("NeutronRing"), encounter.DtEx5RestoreDefaultArena),
            exit: ExitEwEx("NeutronRing"), hints: ScriptTimelineHint.Raidwide);
    }

    private void DtEx5DarknessOfEternity(uint id, float delay)
    {
        EwExCastStart(id, 44580u, delay,
            enter: EnterEwEx("ChokingGrasp", "FearOfDeathAOE2", "MutedStruggle", "LimitBreakAdds"),
            exit: EnterEwEx("DarknessOfEternity"));
        EwExCondition(id + 0x10u, 16.4f, "DarknessOfEternity", () => encounter.DtEx5DarknessCasts != 0, "Raidwide",
            exit: ExitEwEx("MutedStruggle", "ChokingGrasp", "FearOfDeathAOE2", "LimitBreakAdds", "DarknessOfEternity"),
            hints: ScriptTimelineHint.Raidwide | ScriptTimelineHint.DowntimeStart);
    }

    private void DtEx5Prisons(uint id, float delay)
    {
        EwExCondition(id, delay, "Prisons", () => encounter.DtEx5NumDooms > 0, "Prison start",
            enter: EnterEwEx("Prisons", "PrisonAdds", "SpreadingFearEnrage", "SpreadingFearInterrupt",
                "ChokingGraspTB", "ChokingGraspHealer", "ChillingFingers", "ChokingGrasp3", "Slow"));
        EwExCondition(id + 0x10u, 50f, "Prisons", () => encounter.DtEx5DoomedMask == 0, "Prison end");
        EwExTargetable(id + 0x20u, true, 2.1f, "Boss targetable", hints: ScriptTimelineHint.DowntimeEnd);
    }

    private void DtEx5Phase3Specter(uint id, float delay)
    {
        EwExCondition(id, delay, "Invitation", () => encounter.DtEx5InvCasts != 0, "Line AOEs (prison!)",
            enter: EnterEwEx("Invitation", "TheEndsEmbrace"), exit: ExitEwEx("Invitation"));
        EwExCondition(id + 0x10u, 1f, "TheEndsEmbrace", () => encounter.DtEx5EndsFinishedSpreads != 0, "Spreads resolve",
            exit: ExitEwEx("TheEndsEmbrace"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x20u, 0.6f, "ChokingGraspBait2", () => encounter.DtEx5GraspBait2Count != 0, "Baited line AOEs start",
            enter: EnterEwEx("ChokingGraspBait2"));
        EwExCondition(id + 0x30u, 2.6f, "ChokingGrasp", () => encounter.Casts.Any(c => c.Rule.Component == "ChokingGrasp"), "Baited line AOEs end",
            enter: EnterEwEx("ChokingGrasp"), exit: ExitEwEx("ChokingGraspBait2"));
        EwExCondition(id + 0x40u, 3.1f, "ChokingGrasp", () => !encounter.Casts.Any(c => c.Rule.Component == "ChokingGrasp"), "Baited line AOEs resolve",
            exit: ExitEwEx("ChokingGrasp"));
        EwExCondition(id + 0x50u, 1.7f, "ColdGripExistentialDread", () => encounter.DtEx5ColdCasts != 0, "Cleaves 1",
            enter: EnterEwEx("ColdGripExistentialDread"));
        EwExCondition(id + 0x60u, 1.6f, "ColdGripExistentialDread", () => encounter.DtEx5ColdCasts >= 3, "Cleave 2",
            exit: ExitEwEx("ColdGripExistentialDread"));
    }

    private void DtEx5RelentlessReaping(uint id, float delay)
    {
        for (var i = 1; i <= 4; ++i)
        {
            var offset = id + (uint)((i - 1) * 0x10u);
            var time = i == 1 ? delay : 2.8f;
            var casts = i;
            var hints = 4 - i;
            EwExCondition(offset, time, "Aetherblight",
                i == 1 ? () => encounter.DtEx5AetherCasts == casts : () => encounter.DtEx5AetherHintsCount == hints,
                $"AOE resolve {i}",
                enter: i == 1 ? EnterEwEx("Shockwave", "Aetherblight") : null,
                exit: i == 4 ? ExitEwEx("Aetherblight") : null);
        }
        EwExCondition(id + 0x40u, 0.2f, "Shockwave", () => encounter.DtEx5ShockwaveCasts != 0, "Stacks resolve",
            exit: ExitEwEx("Shockwave"));
    }

    private void DtEx5CircleSoulReaping(uint id, float delay)
    {
        EwExCondition(id, delay, "CircleOfLives", () => encounter.DtEx5CircleCasts != 0, "Donut AOE 1",
            enter: () =>
            {
                encounter.ActivateEwExRule("Invitation");
                encounter.DtEx5SetInvShow(false);
                encounter.ActivateEwExRule("CircleOfLives");
            });
        EwExCondition(id + 0x10u, 4.9f, "CircleOfLives", () => encounter.DtEx5CircleCasts == 2, "Donut AOE 2",
            enter: () => encounter.DtEx5SetInvNextDanger(true),
            exit: () => encounter.DtEx5SetInvShow(true));
        EwExCondition(id + 0x20u, 2.7f, "Invitation", () => encounter.DtEx5InvCasts != 0, "Line AOE (prison!)",
            exit: () =>
            {
                encounter.DeactivateEwExRule("Invitation");
                encounter.ActivateEwExRule("Aetherblight");
                encounter.DtEx5SetAetherShow(false);
            });
        for (var i = 3; i <= 5; ++i)
        {
            var offset = id + 0x10u + (uint)((i - 1) * 0x10u);
            var time = i == 3 ? 2.3f : 5f;
            var casts = i;
            EwExCondition(offset, time, "CircleOfLives", () => encounter.DtEx5CircleCasts == casts, $"Donut AOE {i}",
                exit: i == 5 ? () =>
                {
                    encounter.DeactivateEwExRule("CircleOfLives");
                    encounter.DtEx5SetAetherShow(true);
                    encounter.ActivateEwExRule("Shockwave");
                }
                : null);
        }
        EwExCondition(id + 0x60u, 6.6f, "Aetherblight", () => encounter.DtEx5AetherCasts != 0, "AOE resolves",
            exit: ExitEwEx("Aetherblight"));
        EwExCondition(id + 0x70u, 0.2f, "Shockwave", () => encounter.DtEx5ShockwaveCasts != 0, "Stacks resolve",
            exit: ExitEwEx("Shockwave"));
    }

    private void DtEx5MassMacabre(uint id, float delay)
    {
        EwExCondition(id, delay, "MassMacabre", () => encounter.DtEx5MassTowersCount > 2, "Towers spawn",
            enter: EnterEwEx("MassMacabre"));
        EwExCondition(id + 0x10u, 6f, "MementoMori", () => encounter.DtEx5MementoCasts != 0, "Line AOE",
            enter: () =>
            {
                encounter.ActivateEwExRule("ChokingGraspMM");
                encounter.DtEx5SetMmGraspRisky(false);
                encounter.ActivateEwExRule("MementoMori");
            },
            exit: EnterEwEx("BlueShockwave"));
        EwExCondition(id + 0x20u, 1.1f, "MementoMori", () => !encounter.DtEx5IsDefaultArena, "Arena split");
        EwExCondition(id + 0x30u, 3.5f, "BlueShockwave", () => encounter.DtEx5BlueBaitCount != 0, "Tank swap");
        EwExCondition(id + 0x40u, 1.5f, "ChokingGraspMM", () => encounter.DtEx5MmGraspCasts != 0, "Line AOEs",
            exit: ExitEwEx("ChokingGraspMM"));
        EwExCondition(id + 0x50u, 5f, "MementoMori", () => encounter.DtEx5IsDefaultArena, "Restore arena",
            exit: ExitEwEx("MementoMori"));
        EwExCondition(id + 0x60u, 0.6f, "BlueShockwave", () => encounter.DtEx5BlueCasts != 0, "Tankbuster 1");
        EwExCondition(id + 0x70u, 4.1f, "BlueShockwave", () => encounter.DtEx5BlueCasts >= 2, "Tankbuster 2",
            exit: ExitEwEx("BlueShockwave"));
        EwExCondition(id + 0x80u, 1.1f, "MassMacabre", () => encounter.DtEx5MassTowersCount == 0, "Towers resolve",
            exit: EnterEwEx("ColdGripExistentialDread"));
        EwExCondition(id + 0x90u, 5.8f, "ColdGripExistentialDread", () => encounter.DtEx5ColdCasts != 0, "Cleaves 1", maxOverdue: 10f);
        EwExCondition(id + 0xA0u, 1.6f, "ColdGripExistentialDread", () => encounter.DtEx5ColdCasts >= 3, "Cleave 2",
            exit: ExitEwEx("ColdGripExistentialDread"));
    }

    private void DtEx5CircleInvitation(uint id, float delay)
    {
        EwExCondition(id, delay, "CircleOfLives", () => encounter.DtEx5CircleCasts != 0, "Donut AOE 1",
            enter: EnterEwEx("Invitation", "CircleOfLives"));
        EwExCondition(id + 0x10u, 4.9f, "CircleOfLives", () => encounter.DtEx5CircleCasts == 2, "Donut AOE 2");
        EwExCondition(id + 0x20u, 0.3f, "Invitation", () => encounter.DtEx5InvCasts == 2, "Line AOEs (prison!) 1");
        EwExCondition(id + 0x30u, 4.9f, "CircleOfLives", () => encounter.DtEx5CircleCasts == 3, "Donut AOE 3");
        EwExCondition(id + 0x40u, 4.9f, "Invitation", () => encounter.DtEx5InvCasts == 3, "Line AOE (prison!) 2");
        EwExCondition(id + 0x50u, 0.1f, "CircleOfLives", () => encounter.DtEx5CircleCasts == 4, "Donut AOE 4",
            exit: ExitEwEx("CircleOfLives"));
        EwExCondition(id + 0x60u, 2.7f, "Invitation", () => encounter.DtEx5InvCasts != 0, "Line AOE (prison!)",
            exit: ExitEwEx("Invitation"));
    }

    // ==================== Ex7Doomtrain ====================
    private void BuildEx7Doomtrain()
    {
        DtEx7Car1(0x0u, 8.2f);
        DtEx7Car2(0x10000u, 2.2f);
        DtEx7Car3p1(0x20000u, 5.8f);
        DtEx7Intermission(0x30000u, 10f);
        EwExRawCondition(0xFF0000u, 10000f, "???", () => false);
    }

    private void DtEx7Car1(uint id, float delay)
    {
        EwExCastStartMulti(id, [45663u, 45664u], delay, enter: EnterEwEx("ArenaChanges"));
        EwExCastEnd(id + 1u, 4f, "Select spread/stack", enter: EnterEwEx("DeadMansOverdraught"));
        EwExCondition(id + 0x10u, 8.1f, "DeadMansExpress", () => encounter.DtEx7ExpressCasts != 0, "Knockback",
            enter: EnterEwEx("PlasmaBeam", "DeadMansExpress"),
            exit: CombineEwEx(ExitEwEx("DeadMansExpress"), () => encounter.DtEx7AddOverdraughtStackSpread(5.1d)),
            hints: ScriptTimelineHint.Knockback);
        EwExCondition(id + 0x20u, 2f, "PlasmaBeam", () => encounter.DtEx7PlasmaBeamCasts != 0, "Line AOEs",
            exit: ExitEwEx("PlasmaBeam"));
        EwExCondition(id + 0x30u, 3.1f, "DeadMansOverdraught", () => encounter.DtEx7OverCounter == 1u, "Spread/stack resolves");
        EwExCastMulti(id + 0x40u, [45663u, 45664u], 2f, 4f, "Select spread/stack");
        EwExCondition(id + 0x50u, 8.1f, "DeadMansWindpipe", () => encounter.DtEx7WindpipeCasts != 0, "Pull",
            enter: () =>
            {
                encounter.ActivateEwExRule("DeadMansBlastpipe");
                encounter.DtEx7AddOverdraughtStackSpread(5.1d);
                encounter.ActivateEwExRule("DeadMansWindpipe");
            },
            exit: ExitEwEx("DeadMansWindpipe"), hints: ScriptTimelineHint.Knockback);
        EwExCondition(id + 0x60u, 2f, "DeadMansBlastpipe", () => encounter.DtEx7BlastpipeCasts != 0, "Rect AOE",
            exit: ExitEwEx("DeadMansBlastpipe"));
        EwExCondition(id + 0x70u, 2.1f, "DeadMansOverdraught", () => encounter.DtEx7OverCounter == 2u, "Spread/stack resolves",
            exit: ExitEwEx("DeadMansOverdraught"));
        EwExCondition(id + 0x80u, 7.8f, "UnlimitedExpress", () => encounter.DtEx7UnlimitedCasts != 0, "Raidwide",
            enter: EnterEwEx("UnlimitedExpress"), exit: ExitEwEx("UnlimitedExpress"), hints: ScriptTimelineHint.Raidwide);
        EwExTargetable(id + 0x90u, false, 0.2f, "Boss untargetable", hints: ScriptTimelineHint.DowntimeStart);
        EwExTargetable(id + 0xA0u, true, 5.8f, "Boss targetable", hints: ScriptTimelineHint.DowntimeEnd);
    }

    private void DtEx7Car2(uint id, float delay)
    {
        EwExCastMulti(id, [45663u, 45664u], delay, 4f, "Select spread/stack 1",
            enter: EnterEwEx("DeadMansOverdraught"));
        EwExCondition(id + 0x10u, 14.3f, "ElectrayLong", () => encounter.DtEx7ElectrayLongCasts != 0, "Line AOEs 1",
            enter: EnterEwEx("ElectrayShort", "ElectrayMedium", "ElectrayLong", "PlasmaBeam", "DeadMansBlastpipe", "DeadMansWindpipe", "DeadMansExpress"),
            exit: CombineEwEx(encounter.DtEx7ResetElectrayLongCasts, () => encounter.DtEx7AddOverdraughtStackSpread(5.9d)));
        EwExCondition(id + 0x20u, 5.9f, "DeadMansOverdraught", () => encounter.DtEx7OverCounter == 1u, "Spread/stack resolves 1");
        EwExCastMulti(id + 0x40u, [45663u, 45664u], 2f, 4f, "Select spread/stack 2",
            exit: EnterEwEx("LightningBurst"));
        EwExCondition(id + 0x30u, 4.6f, "ElectrayLong", () => encounter.DtEx7ElectrayLongCasts != 0, "Line AOEs 2",
            exit: encounter.DtEx7ResetElectrayLongCasts);
        EwExCondition(id + 0x28u, 2.6f, "LightningBurst", () => encounter.DtEx7LightningCasts != 0, "Tankbusters",
            exit: ExitEwEx("LightningBurst"));
        EwExCondition(id + 0x50u, 8.7f, "ElectrayLong", () => encounter.DtEx7ElectrayLongCasts != 0, "Line AOEs 3",
            exit: CombineEwEx(ExitEwEx("ElectrayShort", "ElectrayMedium", "ElectrayLong"), () => encounter.DtEx7AddOverdraughtStackSpread(5.9d)));
        EwExCondition(id + 0x60u, 5.9f, "DeadMansOverdraught", () => encounter.DtEx7OverCounter == 2u, "Spread/stack resolves 2",
            exit: ExitEwEx("DeadMansBlastpipe", "DeadMansWindpipe", "DeadMansExpress", "PlasmaBeam", "DeadMansOverdraught"));
        EwExCondition(id + 0x70u, 7.8f, "UnlimitedExpress", () => encounter.DtEx7UnlimitedCasts != 0, "Raidwide",
            enter: EnterEwEx("UnlimitedExpress"), exit: ExitEwEx("UnlimitedExpress"), hints: ScriptTimelineHint.Raidwide);
        EwExTargetable(id + 0x90u, false, 0.2f, "Boss untargetable", hints: ScriptTimelineHint.DowntimeStart);
    }

    private void DtEx7Car3p1(uint id, float delay)
    {
        EwExTargetable(id, true, delay, "Boss targetable", hints: ScriptTimelineHint.DowntimeEnd);
        EwExCondition(id + 0x10u, 2.6f, "LightningBurst", () => encounter.DtEx7LightningCasts != 0, "Tankbusters",
            exit: ExitEwEx("LightningBurst"));
        EwExCast(id + 0x11u, 45638u, 8.5f, 5f, "Runaway Train Phase Transition");
        EwExTargetable(id + 0x20u, false, 0.2f, "Boss untargetable", hints: ScriptTimelineHint.DowntimeStart);
    }

    private void DtEx7Intermission(uint id, float delay)
    {
        EwExRawCondition(id + 0x10u, 120f, "Aether down",
            () => encounter.Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x4A3Au && a.Actor.Dead),
            enter: EnterEwEx("AetherocharAetherosote", "AetherialRay"),
            exit: CombineEwEx(ExitEwEx("AetherocharAetherosote", "AetherialRay"), EnterEwEx("RunawayTrain")),
            maxOverdue: 10000f);
        EwExTargetable(id + 0x20u, true, 5.2f, "Intermission end",
            enter: ExitEwEx("RunawayTrain"), hints: ScriptTimelineHint.DowntimeEnd);
    }

    // ==================== Ex8Enuo ====================
    private void BuildEx8Enuo()
    {
        if (encounter.EndwalkerExtremePhase == 0)
        {
            DtEx8Meteorain(0x0u, 9.16f, EnterEwEx("ArenaChanges", "Meteorain", "NaughtGrowsWildCharge", "NaughtGrowsDonut", "NaughtGrowsCircle"));
            EwExCast(0x010000u, 49975u, 7.44f, 7f, "Naught Grows (Single)");
            EwExCast(0x010002u, 49973u, 7.23f, 2f, "Naught Wakes");
            DtEx8Meltdown(0x020000u, 2.09f);
            DtEx8Emptiness(0x030000u, 8.34f);
            EwExCast(0x040000u, 49975u, 3.46f, 7f, "Naught Grows (Single)");
            DtEx8GazeOfTheVoid(0x050000u, 10.52f);
            DtEx8Vacuum(0x060000u, 24.2f);
            DtEx8Emptiness(0x070000u, 8.65f);
            DtEx8DeepFreeze(0x080000u, 6.12f);
            DtEx8Meteorain(0x090000u, 3.24f);
            EwExRawCondition(0x100000u, 8.87f, "Adds", () => false);
        }
        else if (encounter.EndwalkerExtremePhase == 2)
        {
            EwExCastStart(0x0u, 50010u, 0f,
                enter: EnterEwEx("ArenaChanges", "LoomingShadowAdd", "AggressiveShadowAdd", "SupportShadowAdds",
                    "LoomingEmptinessKB", "LoomingEmptinessKillZone", "EmptyShadowTower", "VoidalTurbulanceCone",
                    "DemonEye", "DrainTouch", "WeightofNothing", "CurseoftheFlesh", "BeaconAdd", "Nothingness"));
            EwExCastEnd(0x1u, 5f, "Add Transition");
            DtEx8LoomingCast(0x01u, 49982u, 14.223f, 5f, "Knockback");
            DtEx8LoomingCast(0x02u, 50036u, 3.229f, 7f, "Cones + Towers");
            DtEx8LoomingCast(0x03u, 50036u, 13.607f, 7f, "Cones + Towers (again)");
            EwExRawCondition(0x04u, 60f, "Add Enrage?", () => false);
        }
        else
        {
            EwExCastStart(0x0u, 50029u, 96.84f,
                enter: EnterEwEx("ArenaChanges", "LightlessWorld"));
            EwExCastEnd(0x1u, 10f, "Lightless World");
            EwExCast(0x01u, 49972u, 10.18f, 5f, "Almagest",
                enter: EnterEwEx("NaughtGrowsWildCharge", "NaughtGrowsCircle", "NaughtGrowsDonut", "NaughtGrowsBossCircle", "NaughtGrowsBossDonut", "Almagest"));
            EwExCast(0x02u, 49976u, 5.82f, 8f, "Double Naught Grows");
            DtEx8NaughtWakesActive(0x03u, 7.29f);
            EwExCast(0x04u, 50045u, 19.48f, 6f, "Shrouded Holy",
                enter: EnterEwEx("ShroudedHoly", "DimensionZero"));
            EwExCast(0x05u, 49976u, 8.52f, 8f, "Double Naught Grows");
            EwExCast(0x06u, 50047u, 7.17f, 5f, "Dimension Zero");
            EwExCast(0x07u, 49994u, 10.97f, 3f, "Vacuum/Meltdown",
                enter: EnterEwEx("VacuumAOE", "VacuumArc1", "VacuumArc2", "VacuumArc3", "VacuumTelegraph",
                    "MeltdownAoE", "MeltdownSpread", "MeltdownWait"));
            EwExCast(0x08u, 50040u, 2.21f, 4f, "Meltdown");
            DtEx8GazeOfTheVoid(0x09u, 13.32f);
            EwExCast(0x10u, 49972u, 28.30f, 5f, "Almagest",
                enter: EnterEwEx("NaughtGrowsWildCharge", "NaughtGrowsCircle", "NaughtGrowsDonut", "NaughtGrowsBossCircle", "NaughtGrowsBossDonut", "Almagest"));
            DtEx8NaughtWakesActive(0x11u, 8.43f);
            EwExCast(0x12u, 49992u, 2.12f, 7f, "Naught Hunts");
            DtEx8Emptiness(0x13u, 23.27f);
            EwExCast(0x14u, 49992u, 6.26f, 7f, "Naught Hunts");
            DtEx8Emptiness(0x15u, 23.24f);
            EwExCast(0x16u, 50047u, 5.2f, 5f, "Dimension Zero");
            EwExCast(0x17u, 49972u, 10.1f, 5f, "Almagest");
            EwExCast(0x18u, 49976u, 5.7f, 8f, "Double Naught Grows");
            DtEx8NaughtWakesActive(0x19u, 7.2f);
            DtEx8DeepFreeze(0x20u, 19.4f);
            EwExCast(0x21u, 49976u, 7f, 8f, "Double Naught Grows");
            EwExCast(0x22u, 50047u, 7f, 5f, "Dimension Zero");
            DtEx8Meteorain(0x23u, 7f);
            DtEx8Meteorain(0x24u, 7f);
        }
    }

    private void DtEx8LoomingCast(uint id, uint aid, float delay, float duration, string name)
    {
        EwExRawCondition(id, delay, "",
            () => encounter.Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4DC7u)?.Cast?.ActionId == aid,
            hints: ScriptTimelineHint.BossCastStart);
        EwExRawCondition(id + 0x100u, duration, name,
            () => encounter.Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4DC7u)?.Cast == null,
            hints: ScriptTimelineHint.BossCastEnd);
    }

    private void DtEx8Meteorain(uint id, float delay, Action? enter = null)
        => EwExCast(id, 50049u, delay, 5f, "Meteorain",
            enter: enter ?? EnterEwEx("ArenaChanges", "Meteorain", "NaughtGrowsWildCharge", "NaughtGrowsDonut", "NaughtGrowsCircle"));

    private void DtEx8Meltdown(uint id, float delay)
        => EwExCast(id, 50040u, delay, 4f, "Meltdown",
            enter: EnterEwEx("MeltdownAoE", "MeltdownSpread", "MeltdownWait"));

    private void DtEx8Emptiness(uint id, float delay)
        => EwExCastMulti(id, [50032u, 50033u], delay, 4f, "Dense/Airy Emptiness",
            enter: EnterEwEx("DenseAiryEmptiness"));

    private void DtEx8GazeOfTheVoid(uint id, float delay)
        => EwExCast(id, 50002u, delay, 6f, "Gaze of the Void",
            enter: EnterEwEx("GazeOfTheVoidAOE", "GazeOfTheVoidSoaks"));

    private void DtEx8Vacuum(uint id, float delay)
        => EwExCast(id, 49994u, delay, 2f, "Vacuum",
            enter: EnterEwEx("VacuumAOE", "VacuumArc1", "VacuumArc2", "VacuumArc3", "VacuumTelegraph"));

    private void DtEx8DeepFreeze(uint id, float delay)
        => EwExCast(id, 50043u, delay, 5f, "Deep Freeze",
            enter: EnterEwEx("DeepFreezeFlares", "DeepFreeze"));

    private void DtEx8NaughtWakesActive(uint id, float delay)
        => EwExCast(id, 49973u, delay, 2f, "Naught Wakes AOEs",
            enter: EnterEwEx("PassageOfNaught", "NaughtHunts", "NaughtHuntsJumps"));

    // ==================== Ex6GuardianArkveld ====================
    private void BuildEx6GuardianArkveld()
    {
        uint id = 0;
        DtEx6Roar(id, 5.1f);
        DtEx6Cleave(id + 0x10000u, 11f);
        DtEx6Siegeflight(id + 0x20000u, 11.4f);
        DtEx6ExaflareSiegeflight(id + 0x30000u, 1f);
        DtEx6Cleave(id + 0x40000u, 8.9f);
        DtEx6Roar(id + 0x50000u, 6.5f);
        DtEx6Charges(id + 0x60000u, 12.2f);
        DtEx6SteeltailCharge1(id + 0x70000u, 7.6f);
        DtEx6Cleave(id + 0x80000u, 9.9f);
        DtEx6Roar(id + 0x90000u, 6.6f);
        DtEx6Towers(id + 0xA0000u, 14.8f);
        DtEx6VengeanceFury(id + 0xB0000u, 5.2f);
        DtEx6Roar(id + 0xC0000u, 16f);
        DtEx6ClamorousChase(id + 0xD0000u, 3.7f);
        DtEx6Roar(id + 0xE0000u, 6.1f);
        DtEx6Towers(id + 0xF0000u, 13.7f);
        DtEx6Weal(id + 0x100000u, 4.4f);
        DtEx6Roar(id + 0x110000u, 12.5f);
        DtEx6Exaflare2(id + 0x120000u, 9.6f);
        DtEx6SteeltailCharge2(id + 0x130000u, 6f);
        DtEx6Roar(id + 0x140000u, 6.6f);
        DtEx6Towers(id + 0x150000u, 14.8f);
        DtEx6Vengeance2(id + 0x160000u, 4.1f);
        DtEx6Siegeflight(id + 0x170000u, 16.9f);
        DtEx6ExaflareSiegeflight(id + 0x180000u, 1f, second: true);
        DtEx6Cleave(id + 0x190000u, 7.9f);
        DtEx6Roar(id + 0x1A0000u, 6.6f);
        DtEx6Charges(id + 0x1B0000u, 12.2f, second: true);
        DtEx6SteeltailCharge2(id + 0x1C0000u, 6f);
        DtEx6Roar(id + 0x1D0000u, 6.6f);
        DtEx6Roar(id + 0x1E0000u, 16.8f);
        DtEx6ForgedFuryEnrage(id + 0x1F0000u, 14.9f);
    }

    private void DtEx6Roar(uint id, float delay)
        => EwExCondition(id, delay, "Roar", () => encounter.DtEx6RoarCasts != 0, "Raidwide",
            enter: EnterEwEx("Roar"), exit: ExitEwEx("Roar"), hints: ScriptTimelineHint.Raidwide);

    private void DtEx6Cleave(uint id, float delay)
    {
        EwExCondition(id, delay, "WyvernsRadianceCleave", () => encounter.DtEx6CleaveCasts != 0, "Cleave 1",
            enter: EnterEwEx("ChainbladeBlow", "WyvernsRadianceCleave"));
        EwExCondition(id + 0x10u, 4.1f, "WyvernsRadianceCleave", () => encounter.DtEx6CleaveCasts == 2, "Cleave 2",
            exit: ExitEwEx("ChainbladeBlow", "WyvernsRadianceCleave"));
    }

    private void DtEx6Siegeflight(uint id, float delay)
    {
        EwExCondition(id, delay, "GuardianWyvernsSiegeflight", () => encounter.DtEx6SiegeCasts != 0, "Rect AOE 1",
            enter: EnterEwEx("GuardianWyvernsSiegeflight", "WhiteFlash", "Dragonspark"));
        EwExCondition(id + 0x10u, 3.5f, "GuardianWyvernsSiegeflight", () => encounter.DtEx6SiegeCasts >= 2, "Stacks resolve + Rect AOE 2",
            exit: ExitEwEx("GuardianWyvernsSiegeflight", "WhiteFlash", "Dragonspark"));
    }

    private void DtEx6ExaflareSiegeflight(uint id, float delay, bool second = false)
    {
        EwExCondition(id, delay, "WyvernsRadianceExaflare1", () => encounter.DtEx6Exa1HasLines, "Exaflare + baited circles appear",
            enter: EnterEwEx("WyvernsRadianceExaflare1", "WyvernsRadianceGuardianResonanceCircle"));
        EwExCondition(id + 0x10u, 5f, "WyvernsRadianceGuardianResonanceCircle", () => encounter.DtEx6CircleCasts != 0, "Baited circles resolve");
        EwExCondition(id + 0x20u, second ? 7.3f : 8.3f, "GuardianWyvernsSiegeflight", () => encounter.DtEx6SiegeCasts != 0, "Rect AOE 1",
            enter: EnterEwEx("GuardianWyvernsSiegeflight", "WhiteFlash", "Dragonspark"),
            exit: ExitEwEx("WyvernsRadianceExaflare1", "WyvernsRadianceGuardianResonanceCircle"));
        EwExCondition(id + 0x30u, 3.5f, "GuardianWyvernsSiegeflight", () => encounter.DtEx6SiegeCasts >= 2, "Stacks resolve + Rect AOE 2",
            exit: ExitEwEx("GuardianWyvernsSiegeflight", "WhiteFlash", "Dragonspark"));
    }

    private void DtEx6Charges(uint id, float delay, bool second = false, bool deactivateExas = false)
    {
        EwExCondition(id, delay, "WyvernsRadianceRush", () => encounter.DtEx6RushNumCharges != 0, "Charge telegraphs appear",
            enter: EnterEwEx("WyvernsRadianceRush", "WyvernsRadianceConcentric"));
        for (uint i = 1; i <= 3; ++i)
        {
            var offset = id + i * 0x10u;
            var time = i == 1 ? 6f : 2.1f;
            var casts = (int)i;
            EwExCondition(offset, time, "WyvernsRadianceRush", () => encounter.DtEx6RushCasts == casts, $"Charge {i}",
                exit: i == 3 ? ExitEwEx("WyvernsRadianceRush") : null);
        }
        EwExCondition(id + 0x40u, 7.4f, "WyvernsRadianceConcentric", () => !encounter.DtEx6ConcentricHasSequences, "Concentric AOEs finish",
            enter: EnterEwEx("WildEnergy", "WyvernsOuroblade"),
            exit: ExitEwEx("WyvernsRadianceConcentric"));
        EwExCondition(id + 0x50u, second ? 6.9f : 7.4f, "WildEnergy", () => encounter.DtEx6WildFinishedSpreads != 0, "Spreads + cleave resolve",
            exit: () =>
            {
                encounter.DeactivateEwExRule("WildEnergy");
                encounter.DeactivateEwExRule("WyvernsOuroblade");
                if (deactivateExas)
                    encounter.DeactivateEwExRule("WyvernsRadianceExaflare2");
            });
    }

    private void DtEx6SteeltailCharge1(uint id, float delay)
    {
        EwExCondition(id, delay, "SteeltailThrust", () => encounter.DtEx6SteeltailCasts != 0, "Line AOE",
            enter: EnterEwEx("SteeltailThrust"), exit: ExitEwEx("SteeltailThrust"));
        EwExCondition(id + 0x10u, 10.5f, "ChainbladeCharge", () => encounter.DtEx6ChainFinishedStacks == 1, "Stack resolves",
            enter: EnterEwEx("ChainbladeCharge"), exit: ExitEwEx("ChainbladeCharge"));
    }

    private void DtEx6Towers(uint id, float delay)
    {
        EwExCondition(id, delay, "GuardianResonanceTowers", () => encounter.DtEx6HasTowers, "Towers appear",
            enter: EnterEwEx("GuardianResonanceTowers", "WyvernsRadianceGuardianResonanceCircle"));
        EwExCondition(id + 0x10u, 3f, "WyvernsRadianceGuardianResonanceCircle", () => encounter.DtEx6HasCircleCasters, "Baited circles appear");
        EwExCondition(id + 0x20u, 7.9f, "GuardianResonanceTowers", () => encounter.DtEx6TowerCasts != 0, "Towers resolve",
            exit: ExitEwEx("GuardianResonanceTowers"));
        EwExCondition(id + 0x30u, 0.1f, "WyvernsRadianceGuardianResonanceCircle", () => !encounter.DtEx6HasCircleCasters, "Baited circles end",
            exit: ExitEwEx("WyvernsRadianceGuardianResonanceCircle"));
    }

    private void DtEx6VengeanceFury(uint id, float delay)
    {
        EwExCondition(id, delay, "WyvernsVengeance", () => encounter.DtEx6VengeanceHasLines, "Exaflares 1 appear",
            enter: EnterEwEx("WyvernsVengeance", "WyvernsRadianceCrackedCrystal"));
        EwExCondition(id + 0x10u, 5f, "WyvernsVengeance", () => encounter.DtEx6VengeanceCasts != 0, "Exaflares 1 start");
        EwExCondition(id + 0x20u, 1.7f, "WyvernsRadianceCrackedCrystal", () => encounter.DtEx6CrystalCasts != 0, "Crystals start exploding");
        EwExCondition(id + 0x30u, 5.3f, "WyvernsVengeance", () => encounter.DtEx6VengeanceCasts == 8, "Exaflares 2 start",
            enter: EnterEwEx("WildEnergy"), exit: ExitEwEx("WyvernsRadianceCrackedCrystal"));
        EwExCondition(id + 0x40u, 8.1f, "WyvernsVengeance", () => encounter.DtEx6VengeanceCasts == 12, "Exaflares 3 start + spreads 1 resolve");
        EwExCondition(id + 0x50u, 8.1f, "WyvernsVengeance", () => encounter.DtEx6VengeanceCasts == 16, "Exaflares 4 start + spreads 2 resolve",
            exit: ExitEwEx("WildEnergy"));
        EwExCondition(id + 0x60u, 2.2f, "WyvernsVengeance", () => !encounter.DtEx6VengeanceHasLines, "Exaflares end",
            exit: ExitEwEx("WyvernsVengeance"));
        for (uint i = 1; i <= 3; ++i)
        {
            var offset = id + 0x60u + i * 0x10u;
            var time = i == 1 ? 7.9f : i == 2 ? 0.8f : 2.4f;
            var casts = (int)i;
            EwExCondition(offset, time, "ForgedFury", () => encounter.DtEx6FuryCasts == casts, $"Raidwide {i}",
                enter: i == 1 ? EnterEwEx("ForgedFury") : null,
                exit: i == 3 ? ExitEwEx("ForgedFury") : null,
                hints: ScriptTimelineHint.Raidwide);
        }
    }

    private void DtEx6ClamorousChase(uint id, float delay)
    {
        EwExCondition(id, delay, "ClamorousChaseBait", () => encounter.DtEx6ChaseIconsAssigned, "Limit Cut assignments",
            enter: EnterEwEx("ClamorousChaseBait"));
        for (uint i = 1; i <= 8; ++i)
        {
            var offset = id + i * 0x10u;
            var time = i == 1 ? 8.3f : 3f;
            var casts = (int)i;
            EwExCondition(offset, time, "ClamorousChaseBait", () => encounter.DtEx6ChaseBaitCasts == casts, $"Jump {i}",
                enter: i == 1 ? EnterEwEx("ClamorousChaseAOE") : null,
                exit: i == 8 ? ExitEwEx("ClamorousChaseBait") : null);
        }
        EwExCondition(id + 0x90u, 2f, "ClamorousChaseAOE", () => encounter.DtEx6ChaseAoeCasts == 8, "Limit Cut end",
            exit: ExitEwEx("ClamorousChaseAOE"));
    }

    private void DtEx6Weal(uint id, float delay)
    {
        EwExCondition(id, delay, "WyvernsWeal", () => encounter.DtEx6WealHasBaits, "Baited laser 1 appears",
            enter: EnterEwEx("WyvernsWeal", "WyvernsRadianceCrackedCrystal"),
            exit: EnterEwEx("WyvernsWealAOE"));
        EwExCondition(id + 0x10u, 10f, "WyvernsWealAOE", () => encounter.DtEx6WealAoeCasts != 0, "Baited laser 1 starts");
        EwExCondition(id + 0x20u, 6.8f, "WyvernsWeal", () => encounter.DtEx6WealFinishedLasers == 1, "Baited laser 1 ends",
            exit: () =>
            {
                encounter.ActivateEwExRule("WhiteFlash");
                encounter.DtEx6ResetWealAoe();
            });
        EwExCondition(id + 0x30u, 2.8f, "WyvernsWealAOE", () => encounter.DtEx6WealAoeCasts != 0, "Baited laser 2 starts");
        EwExCondition(id + 0x40u, 5.5f, "WhiteFlash", () => encounter.DtEx6WhiteFlashFinished != 0, "Stacks resolve",
            exit: ExitEwEx("WhiteFlash"));
        EwExCondition(id + 0x50u, 1.3f, "WyvernsWeal", () => encounter.DtEx6WealFinishedLasers == 2, "Baited laser 2 ends",
            exit: () => encounter.DtEx6ResetWealAoe());
        EwExCondition(id + 0x60u, 2.8f, "WyvernsWealAOE", () => encounter.DtEx6WealAoeCasts != 0, "Baited laser 3 starts",
            exit: EnterEwEx("WildEnergy"));
        EwExCondition(id + 0x70u, 6.7f, "WyvernsWeal", () => encounter.DtEx6WealFinishedLasers == 3, "Baited laser 3 ends",
            exit: ExitEwEx("WyvernsWeal", "WyvernsRadianceCrackedCrystal", "WyvernsWealAOE"));
        EwExCondition(id + 0x80u, 3.5f, "WildEnergy", () => encounter.DtEx6WildFinishedSpreads != 0, "Spreads resolve",
            exit: ExitEwEx("WildEnergy"));
    }

    private void DtEx6Exaflare2(uint id, float delay)
    {
        EwExCondition(id, delay, "WyvernsRadianceExaflare2", () => encounter.DtEx6Exa2Casts != 0, "Exaflares start",
            enter: EnterEwEx("WyvernsRadianceExaflare2"));
        EwExCondition(id + 0x10u, 10.6f, "WyvernsRadianceCleave", () => encounter.DtEx6CleaveCasts != 0, "Cleave 1",
            enter: EnterEwEx("ChainbladeBlow", "WyvernsRadianceCleave"));
        EwExCondition(id + 0x20u, 4.1f, "WyvernsRadianceCleave", () => encounter.DtEx6CleaveCasts == 2, "Cleave 2",
            exit: ExitEwEx("ChainbladeBlow", "WyvernsRadianceCleave"));
        DtEx6Roar(id + 0x30u, 6.6f);
        DtEx6Charges(id + 0x40u, 12.1f, second: true, deactivateExas: true);
    }

    private void DtEx6SteeltailCharge2(uint id, float delay)
    {
        EwExCondition(id, delay, "SteeltailThrust", () => encounter.DtEx6SteeltailCasts != 0, "Line AOE",
            enter: EnterEwEx("SteeltailThrust"), exit: ExitEwEx("SteeltailThrust"));
        EwExCondition(id + 0x10u, 11.1f, "ChainbladeCharge", () => encounter.DtEx6ChainFinishedStacks == 1, "Stack resolves",
            enter: EnterEwEx("ChainbladeCharge"), exit: ExitEwEx("ChainbladeCharge"));
        EwExCondition(id + 0x20u, 5f, "WyvernsRadianceChainbladeCharge", () => encounter.DtEx6ChainCircleCasts == 1, "Circle AOE",
            enter: EnterEwEx("ChainbladeBlow", "WyvernsRadianceCleave", "WyvernsRadianceChainbladeCharge"),
            exit: ExitEwEx("WyvernsRadianceChainbladeCharge"));
        EwExCondition(id + 0x30u, 5f, "WyvernsRadianceCleave", () => encounter.DtEx6CleaveCasts != 0, "Cleave 1");
        EwExCondition(id + 0x40u, 4.1f, "WyvernsRadianceCleave", () => encounter.DtEx6CleaveCasts == 2, "Cleave 2",
            exit: ExitEwEx("ChainbladeBlow", "WyvernsRadianceCleave"));
    }

    private void DtEx6Vengeance2(uint id, float delay)
    {
        EwExCondition(id, delay, "WyvernsVengeance", () => encounter.DtEx6VengeanceHasLines, "Exaflares 1 appear",
            enter: EnterEwEx("WyvernsVengeance", "WyvernsRadianceCrackedCrystal"));
        DtEx6Roar(id + 0x10u, 3f);
        for (uint i = 1; i <= 3; ++i)
        {
            var offset = id + 0x10u + i * 0x10u;
            var time = i == 1 ? 5f : 3f;
            var casts = (int)(2 * i);
            EwExCondition(offset, time, "WyvernsVengeance", () => encounter.DtEx6VengeanceCasts == casts, $"Exaflares {i} start",
                exit: i == 3 ? EnterEwEx("ChainbladeCharge") : null);
        }
        EwExCondition(id + 0x50u, 5.4f, "WyvernsVengeance", () => !encounter.DtEx6VengeanceHasLines, "Exaflares end",
            exit: ExitEwEx("WyvernsVengeance"));
        EwExCondition(id + 0x60u, 6.8f, "ChainbladeCharge", () => encounter.DtEx6ChainFinishedStacks == 1, "Stack resolves",
            exit: ExitEwEx("WyvernsRadianceCrackedCrystal", "ChainbladeCharge"));
        EwExCondition(id + 0x70u, 5f, "WyvernsRadianceChainbladeCharge", () => encounter.DtEx6ChainCircleCasts == 1, "Circle AOE",
            enter: EnterEwEx("ChainbladeBlow", "WyvernsRadianceCleave", "WyvernsRadianceChainbladeCharge"),
            exit: ExitEwEx("WyvernsRadianceChainbladeCharge"));
        EwExCondition(id + 0x80u, 5f, "WyvernsRadianceCleave", () => encounter.DtEx6CleaveCasts != 0, "Cleave 1");
        EwExCondition(id + 0x90u, 4.1f, "WyvernsRadianceCleave", () => encounter.DtEx6CleaveCasts == 2, "Cleave 2",
            exit: ExitEwEx("ChainbladeBlow", "WyvernsRadianceCleave"));
    }

    private void DtEx6ForgedFuryEnrage(uint id, float delay)
    {
        EwExCondition(id, delay, "ForgedFury", () => encounter.DtEx6FuryCasts != 0, "Raidwide 1",
            enter: EnterEwEx("ForgedFury"), hints: ScriptTimelineHint.Raidwide);
        EwExCondition(id + 0x10u, 0.8f, "ForgedFury", () => encounter.DtEx6FuryCasts == 2, "Raidwide 2",
            exit: ExitEwEx("ForgedFury"), hints: ScriptTimelineHint.Raidwide);
        Add(id + 0x20u, 2.5f, "Enrage", () => false);
    }
}
