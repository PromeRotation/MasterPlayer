using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class DawntrailUltimateCatalog
{

    internal const uint FRUTerritory = 1238u;
    internal const uint FRUPrimaryOid = 0x459Bu;

    internal static readonly Vector3 FRUCenter = new(100f, 0f, 100f);
    internal static readonly ClipperPolygon FRUArenaPoly64 = StormbloodUltimateCatalog.BuildRegularPolygon(new(100f, 100f), 20f, 64);
    internal static readonly IGeometryShape FRUArenaCircle20 = FRUArenaPoly64.ToArenaGeometry(FRUCenter);
    internal static readonly ClipperPolygon FRUIntermissionPoly = BuildFruIntermissionPoly();
    internal static readonly IGeometryShape FRUIntermissionArena = FRUIntermissionPoly.ToArenaGeometry(FRUCenter);

    private static ClipperPolygon BuildFruIntermissionPoly()
    {
        var outer = new Vector2[64];
        var step = (2d * Math.PI) / 64;
        for (var i = 0; i < 64; ++i)
        {
            var (sin, cos) = Math.SinCos(i * step);
            outer[i] = new(100f + 20f * (float)sin, 100f + 20f * (float)cos);
        }
        var hole = new Vector2[16];
        step = (2d * Math.PI) / 16;
        for (var i = 0; i < 16; ++i)
        {
            var (sin, cos) = Math.SinCos(i * step);
            hole[i] = new(100.5f + 6f * (float)sin, 100f + 6f * (float)cos);
        }
        return ClipperPolygon.Difference([outer], [hole], out _, out _, out _, out _);
    }

    // Verified against CN sqpack Action.ExtraCastTime100ms (CFC 1006, all 212 AIDs in FRUEnums).
    internal static float FruExtraCastTime(uint aid) => aid switch
    {
        40229u => 1.3f, // CrystallizeTimeHallowedWings1
        40230u => 1.3f, // CrystallizeTimeHallowedWings2
        40233u => 0.1f, // WingsDarkAndLightDL
        40234u => 0.5f, // PolarizingPaths
        40273u => 1.0f, // ApocalypseDarkEruption
        40313u => 0.1f, // WingsDarkAndLightLD
        40316u => 0.5f, // PolarizingStrikes
        40327u => 9.5f, // ParadiseLostP5
        _ => 0f,
    };

    // FRU shapes (verified against Upstream Dawntrail/Ultimate/FRU)
    internal static readonly GeometryTemplate FruCircle1 = new CircleTemplate(1f);
    internal static readonly GeometryTemplate FruCircle3 = new CircleTemplate(3f);
    internal static readonly GeometryTemplate FruCircle4 = new CircleTemplate(4f);
    internal static readonly GeometryTemplate FruCircle5 = new CircleTemplate(5f);
    internal static readonly GeometryTemplate FruCircle6 = new CircleTemplate(6f);
    internal static readonly GeometryTemplate FruCircle7 = new CircleTemplate(7f);
    internal static readonly GeometryTemplate FruCircle8 = new CircleTemplate(8f);
    internal static readonly GeometryTemplate FruCircle9 = new CircleTemplate(9f);
    internal static readonly GeometryTemplate FruCircle10 = new CircleTemplate(10f);
    internal static readonly GeometryTemplate FruCircle11 = new CircleTemplate(11f);
    internal static readonly GeometryTemplate FruCircle12 = new CircleTemplate(12f);
    internal static readonly GeometryTemplate FruCircle16 = new CircleTemplate(16f);
    internal static readonly GeometryTemplate FruDonut3_12 = new DonutTemplate(3f, 12f);
    internal static readonly GeometryTemplate FruDonut4_20 = new DonutTemplate(4f, 20f);
    internal static readonly GeometryTemplate FruCyclonicCone = new FanTemplate(60f, 23f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate FruHouseOfLightCone = new FanTemplate(60f, 30f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate FruHouseOfLightBossCone = new FanTemplate(60f, 60f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate FruSinboundBlizzardCone = new FanTemplate(50f, 20f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate FruBlackHaloCone = new FanTemplate(60f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate FruFallFireCone = new FanTemplate(60f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate FruFallLightningCone = new FanTemplate(60f, 120f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate FruTwinFrontCone = new FanTemplate(30f, 270f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate FruTwinBackCone = new FanTemplate(30f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate FruCross40x2_5 = new DungeonCrossTemplate(40f, 2.5f);
    internal static readonly GeometryTemplate FruRect50x8 = new RayRectangleTemplate(-8f, 8f, 50f);
    internal static readonly GeometryTemplate FruRect80x5 = new RayRectangleTemplate(-5f, 5f, 80f);
    internal static readonly GeometryTemplate FruRect80x10 = new RayRectangleTemplate(-10f, 10f, 80f);
    internal static readonly GeometryTemplate FruRect80x20 = new RayRectangleTemplate(-20f, 20f, 80f);
    internal static readonly GeometryTemplate FruRect60x2_5 = new RayRectangleTemplate(-2.5f, 2.5f, 60f);
    internal static readonly GeometryTemplate FruRect50x2_5 = new RayRectangleTemplate(-2.5f, 2.5f, 50f);
    internal static readonly GeometryTemplate FruRect10x20 = new RayRectangleTemplate(-20f, 20f, 10f);
    internal static readonly GeometryTemplate FruRect5x40 = new RayRectangleTemplate(-40f, 40f, 5f);
    internal static readonly GeometryTemplate FruRect100x3 = new RayRectangleTemplate(-3f, 3f, 100f);
    internal static readonly GeometryTemplate FruHallowedRayRect = new RayRectangleTemplate(-3f, 3f, 65f);
    internal static readonly GeometryTemplate FruPathOfLightCone = new FanTemplate(60f, 60f * MathConstants.DegToRad);

    internal static readonly BozjaDefinition FRU = new(
        "FRU",
        "光暗未来绝境战",
        FRUPrimaryOid,
        0,
        FRUCenter,
        FRUArenaCircle20,
        [
            // Phase 1: Fatebreaker
            new("P1CyclonicBreakSpreadStack", [40144u, 40148u, 40329u, 40330u, 40147u, 40149u, 40145u], BozjaRuleKind.Artillery),
            new("P1CyclonicBreakProtean", [40145u], BozjaRuleKind.Artillery, FruCyclonicCone),
            new("P1CyclonicBreakCone", [40145u, 40146u], BozjaRuleKind.Artillery, FruCyclonicCone),
            new("P1CyclonicBreakAIBait", [], BozjaRuleKind.Artillery),
            new("P1CyclonicBreakAIDodgeSpreadStack", [], BozjaRuleKind.Artillery),
            new("P1CyclonicBreakAIDodgeRest", [], BozjaRuleKind.Artillery),
            new("P1PowderMarkTrail", [40169u], BozjaRuleKind.Artillery, FruCircle10),
            new("P1UtopianSkyBlastingZone", [40157u], BozjaRuleKind.Artillery, FruRect50x8),
            new("P1UtopianSkySpreadStack", [40154u, 40155u, 40159u, 40160u], BozjaRuleKind.Artillery),
            new("P1UtopianSkyAIInitial", [], BozjaRuleKind.Artillery),
            new("P1UtopianSkyAIResolve", [], BozjaRuleKind.Artillery),
            new("P1TurnOfHeavensBurntStrikeFire", [40161u], BozjaRuleKind.Aoe, FruRect80x5),
            new("P1TurnOfHeavensBurntStrikeLightning", [40163u], BozjaRuleKind.Aoe, FruRect80x5),
            new("P1TurnOfHeavensBurnout", [40164u], BozjaRuleKind.Aoe, FruRect80x10),
            new("P1BrightfireSmall", [40152u], BozjaRuleKind.Aoe, FruCircle5),
            new("P1BrightfireLarge", [40153u], BozjaRuleKind.Artillery, FruCircle10),
            new("P1Blastburn", [40162u, 40130u], BozjaRuleKind.Artillery),
            new("P1BoundOfFaith", [40150u, 40151u, 40167u], BozjaRuleKind.Artillery),
            new("P1BoundOfFaithAIKnockback", [], BozjaRuleKind.Artillery),
            new("P1BoundOfFaithAIStack", [40171u], BozjaRuleKind.Artillery),
            new("P1FallOfFaith", [40142u, 40156u], BozjaRuleKind.Artillery),
            new("P1ExplosionBurntStrikeFire", [40129u], BozjaRuleKind.Aoe, FruRect80x5),
            new("P1ExplosionBurntStrikeLightning", [40133u], BozjaRuleKind.Aoe, FruRect80x5),
            new("P1ExplosionBurnout", [40134u], BozjaRuleKind.Artillery, FruRect80x10),
            new("P1Explosion", [40135u, 40131u, 40125u, 40122u, 40126u, 40123u, 40124u, 40127u], BozjaRuleKind.Artillery, FruCircle4),

            // Phase 2: Usurper of Frost
            new("P2QuadrupleSlap", [40191u, 40192u], BozjaRuleKind.Artillery),
            new("P2AxeKick", [40202u], BozjaRuleKind.Aoe, FruCircle16),
            new("P2ScytheKick", [40203u], BozjaRuleKind.Aoe, FruDonut4_20),
            new("P2IcicleImpact", [40198u, 40206u, 40199u], BozjaRuleKind.Artillery, FruCircle10),
            new("P2FrigidStone", [40199u], BozjaRuleKind.Artillery, FruCircle5),
            new("P2DiamondDustHouseOfLight", [40206u, 40202u, 40203u], BozjaRuleKind.Artillery, FruHouseOfLightCone),
            new("P2DiamondDustSafespots", [], BozjaRuleKind.Artillery),
            new("P2HeavenlyStrike", [40207u], BozjaRuleKind.Artillery),
            new("P2FrigidNeedleCircle", [40200u], BozjaRuleKind.Artillery, FruCircle5),
            new("P2FrigidNeedleCross", [40201u], BozjaRuleKind.Artillery, FruCross40x2_5),
            new("P2ThinIce", [], BozjaRuleKind.Artillery),
            new("P2TwinStillnessSilence", [40193u, 40194u, 40195u, 40196u], BozjaRuleKind.Artillery),
            new("P2SinboundHoly", [40208u, 40209u], BozjaRuleKind.Artillery),
            new("P2SinboundHolyVoidzone", [], BozjaRuleKind.Artillery, FruCircle6),
            new("P2ShiningArmor", [40185u], BozjaRuleKind.Artillery),
            new("P2HallowedRay", [40211u], BozjaRuleKind.Artillery, FruHallowedRayRect),
            new("P2MirrorMirrorReflectedScytheKickBlue", [40204u], BozjaRuleKind.Artillery, FruDonut4_20),
            new("P2MirrorMirrorReflectedScytheKickRed", [40205u], BozjaRuleKind.Aoe, FruDonut4_20),
            new("P2MirrorMirrorHouseOfLight", [40206u], BozjaRuleKind.Artillery, FruHouseOfLightCone),
            new("P2MirrorMirrorBanish", [40220u, 40221u, 40222u, 40223u], BozjaRuleKind.Artillery),
            new("P2LightRampant", [], BozjaRuleKind.Artillery),
            new("P2LuminousHammer", [40218u], BozjaRuleKind.Artillery, FruCircle6),
            new("P2BrightHunger1", [40213u], BozjaRuleKind.Artillery, FruCircle4),
            new("P2LightRampantAITowers", [], BozjaRuleKind.Artillery),
            new("P2HolyLightBurst", [40219u], BozjaRuleKind.Artillery, FruCircle11),
            new("P2PowerfulLight", [40217u], BozjaRuleKind.Artillery),
            new("P2LightRampantAIStackPrepos", [], BozjaRuleKind.Artillery),
            new("P2LightRampantAIStackResolve", [], BozjaRuleKind.Artillery),
            new("P2LightRampantAIOrbs", [], BozjaRuleKind.Artillery),
            new("P2BrightHunger2", [40213u], BozjaRuleKind.Artillery, FruCircle4),
            new("P2LightRampantBanish", [40220u, 40221u, 40222u, 40223u], BozjaRuleKind.Artillery),
            new("P2HouseOfLightBoss", [40189u, 40188u], BozjaRuleKind.Artillery, FruHouseOfLightBossCone),
            new("P2AbsoluteZero", [40333u], BozjaRuleKind.Artillery),
            new("P2SwellingFrost", [40225u], BozjaRuleKind.Artillery),
            new("P2SinboundBlizzard", [40262u], BozjaRuleKind.Aoe, FruSinboundBlizzardCone),
            new("P2Intermission", [40121u], BozjaRuleKind.Artillery, FruSinboundBlizzardCone),
            new("P2HiemalStorm", [40256u, 40257u], BozjaRuleKind.Aoe, FruCircle7),
            new("P2HiemalRay", [40257u], BozjaRuleKind.Artillery, FruCircle4),

            // Phase 3/4: Oracle of Darkness & Both
            new("P3Junction", [40226u], BozjaRuleKind.Artillery),
            new("P3UltimateRelativity", [40277u, 40235u], BozjaRuleKind.Artillery),
            new("P3UltimateRelativityDarkFireUnholyDarkness", [], BozjaRuleKind.Artillery),
            new("P3UltimateRelativitySinboundMeltdownBait", [40235u], BozjaRuleKind.Artillery, FruRect60x2_5),
            new("P3UltimateRelativitySinboundMeltdownAOE", [40292u], BozjaRuleKind.Artillery, FruRect50x2_5),
            new("P3UltimateRelativityDarkBlizzard", [], BozjaRuleKind.Artillery, FruDonut3_12),
            new("P3UltimateRelativityShadoweye", [40278u], BozjaRuleKind.Artillery),
            new("P3ShellCrusher", [40286u, 40287u], BozjaRuleKind.Artillery),
            new("P3BlackHalo", [40290u], BozjaRuleKind.Artillery, FruBlackHaloCone),
            new("P3Apocalypse", [40297u], BozjaRuleKind.Artillery, FruCircle9),
            new("P3ApocalypseDarkWater", [40271u], BozjaRuleKind.Artillery),
            new("P3ApocalypseSpiritTaker", [40288u, 40289u], BozjaRuleKind.Artillery),
            new("P3ApocalypseDarkEruption", [40274u], BozjaRuleKind.Artillery, FruCircle6),
            new("P3ApocalypseAIWater1", [], BozjaRuleKind.Artillery),
            new("P3ApocalypseAIWater2", [], BozjaRuleKind.Artillery),
            new("P3ApocalypseAIWater3", [], BozjaRuleKind.Artillery),
            new("P3DarkestDanceBait", [40181u, 40182u], BozjaRuleKind.Artillery, FruCircle8),
            new("P3DarkestDanceKnockback", [40182u, 40183u], BozjaRuleKind.Artillery),
            new("P4Preposition", [], BozjaRuleKind.Artillery),
            new("P4FragmentOfFate", [], BozjaRuleKind.Artillery),
            new("P4AkhRhai", [40237u, 40238u], BozjaRuleKind.Artillery, FruCircle4),
            new("P4MornAfahHPCheck", [], BozjaRuleKind.Artillery),
            new("P4DarklitDragonsong", [], BozjaRuleKind.Artillery),
            new("P4DarklitDragonsongBrightHunger", [40213u], BozjaRuleKind.Artillery, FruCircle4),
            new("P4DarklitDragonsongPathOfLight", [40239u, 40190u], BozjaRuleKind.Artillery, FruPathOfLightCone),
            new("P4DarklitDragonsongSpiritTaker", [40288u, 40289u], BozjaRuleKind.Artillery),
            new("P4HallowedWings", [40227u, 40228u], BozjaRuleKind.Aoe, FruRect80x20),
            new("P4DarklitDragonsongDarkWater", [40271u], BozjaRuleKind.Artillery),
            new("P4SomberDance", [40283u, 40284u, 40285u], BozjaRuleKind.Artillery, FruCircle8),
            new("P4AkhMorn", [40247u, 40302u, 40303u], BozjaRuleKind.Artillery),
            new("P4MornAfah", [40249u, 40250u], BozjaRuleKind.Artillery),
            new("P4CrystallizeTime", [], BozjaRuleKind.Artillery),
            new("P4CrystallizeTimeDragonHead", [40244u, 40299u], BozjaRuleKind.Artillery),
            new("P4CrystallizeTimeMaelstrom", [40299u], BozjaRuleKind.Artillery, FruCircle12),
            new("P4CrystallizeTimeDarkWater", [40271u], BozjaRuleKind.Artillery),
            new("P4CrystallizeTimeDarkEruption", [40274u], BozjaRuleKind.Artillery, FruCircle6),
            new("P4CrystallizeTimeDarkAero", [40280u], BozjaRuleKind.Artillery),
            new("P4CrystallizeTimeUnholyDarkness", [40277u], BozjaRuleKind.Artillery),
            new("P4CrystallizeTimeTidalLight", [40252u, 40253u], BozjaRuleKind.Artillery, FruRect10x20),
            new("P4CrystallizeTimeQuietus", [40281u], BozjaRuleKind.Artillery),
            new("P4CrystallizeTimeHints", [], BozjaRuleKind.Artillery),
            new("P4CrystallizeTimeRewind", [], BozjaRuleKind.Artillery),
            new("P4CrystallizeTimeSpiritTaker", [40288u, 40289u], BozjaRuleKind.Artillery),

            // Phase 5: Pandora
            new("P5FulgentBlade", [40307u, 40308u, 40118u, 40309u], BozjaRuleKind.Artillery, FruRect5x40),
            new("P5AkhMorn", [40310u, 40311u, 40312u], BozjaRuleKind.Artillery),
            new("P5ParadiseRegainedTowers", [40320u], BozjaRuleKind.Artillery, FruCircle3),
            new("P5ParadiseRegainedBaits", [40233u, 40313u, 40314u, 40315u], BozjaRuleKind.Artillery),
            new("P5PolarizingStrikes", [40316u, 40234u, 40317u, 40318u, 40119u, 40120u], BozjaRuleKind.Artillery, FruRect100x3),
            new("P5ParadiseLost", [40328u], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.MaxValue,
        SampleRadius: 20f,
        Territory: FRUTerritory);
}
