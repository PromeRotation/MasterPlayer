using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class C01AmtCatalog
{
    internal const uint TerritoryId = 1317;

    internal static readonly Vector3 DaryaCenter = new(375f, 0f, 530f);
    internal static readonly IGeometryShape DaryaArena = new RectangleGeometry(DaryaCenter, 0f, 40f, 40f);

    internal static readonly Vector3 PariCenter = new(-760f, 0f, -805f);
    internal static readonly IGeometryShape PariArena = new RectangleGeometry(PariCenter, 0f, 40f, 40f);

    // From sqpack Lumina Action.ExtraCastTime100ms (CFC 1079 / Ter 1317)
    internal static float ExtraCastTime(BozjaDefinition def, uint action)
        => def.Key == "C011DaryaTheSeaMaid"
            ? action switch
            {
                45771u or 45865u or 45862u or 45849u or 45867u or 45856u => 1.0f,
                45773u or 45844u => 0.5f,
                _ => 0f,
            }
            : 0f;

    private static BozjaDefinition BuildDarya()
    {
        BozjaRule[] rules =
        [
            new("PiercingPlunge", [45870u], BozjaRuleKind.Artillery),
            new("SurgingCurrent", [45866u], BozjaRuleKind.Artillery),
            new("SurgingCurrent2", [45866u], BozjaRuleKind.Artillery),
            new("CrossCurrent", [], BozjaRuleKind.Artillery),
            new("AquaBall", [45868u], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("AlluringOrder", [45861u], BozjaRuleKind.Artillery),
            new("AlluringOrderForcedMarch", [], BozjaRuleKind.Artillery),
            new("Tidalspout", [], BozjaRuleKind.Artillery),
            new("SwimmingInTheAir", [45846u], BozjaRuleKind.Artillery),
            new("SunkenTreasure", [], BozjaRuleKind.Artillery),
            new("SunkenTreasure2", [], BozjaRuleKind.Artillery),
            new("AquaSpear", [45853u], BozjaRuleKind.Artillery),
            new("CeaselessCurrent", [45863u, 45864u], BozjaRuleKind.Artillery),
            new("EchoedSerenade", [45844u], BozjaRuleKind.Artillery),
            new("EchoedSerenade2", [45844u], BozjaRuleKind.Artillery),
            new("Hydrobullet", [45848u], BozjaRuleKind.Artillery),
            new("SeaShackles", [], BozjaRuleKind.Artillery),
            new("HydrobulletStack", [], BozjaRuleKind.Artillery),
            new("DaryaTimeline", [45771u, 45773u, 45865u, 45845u, 45862u, 45849u, 45852u, 45867u, 45856u, 45872u], BozjaRuleKind.Artillery),
        ];
        return new("C011DaryaTheSeaMaid", "异闻商客奇谭·人鱼达莉娅", 0x4A99u, 0, DaryaCenter, DaryaArena, rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: TerritoryId);
    }

    private static BozjaDefinition BuildPari()
    {
        BozjaRule[] rules =
        [
            new("HeatBurst", [45517u], BozjaRuleKind.Artillery),
            new("FireOfVictory", [45519u], BozjaRuleKind.Artillery),
            new("RedCrystals", [45548u], BozjaRuleKind.Artillery),
            new("RedCrystals2", [45548u], BozjaRuleKind.Artillery),
            new("KindleFlameStackIcon", [], BozjaRuleKind.Artillery),
            new("Fireflight", [45434u, 45435u, 45436u, 45437u], BozjaRuleKind.Artillery),
            new("FireflightStackSpread", [45434u, 45435u, 45436u, 45437u], BozjaRuleKind.Artillery),
            new("SunCirclet", [45448u], BozjaRuleKind.Aoe, new DonutTemplate(8f, 60f)),
            new("WheelOfFableFlight", [45478u, 45479u], BozjaRuleKind.Artillery),
            new("WheelofFableFlightStackSpread", [45538u, 45536u], BozjaRuleKind.Artillery),
            new("FireFlightFourLongNight", [45467u, 45468u], BozjaRuleKind.Artillery),
            new("CharmedFlightFourNights", [47031u, 47032u], BozjaRuleKind.Artillery),
            new("WitchHunt", [45467u, 45468u], BozjaRuleKind.Artillery),
            new("WitchHuntStack", [45467u, 45468u], BozjaRuleKind.Artillery),
            new("ParisCurse", [45551u, 45501u, 45503u, 45504u, 45506u, 45548u, 45438u, 45439u], BozjaRuleKind.Artillery),
            new("Fableflight", [45438u, 45439u], BozjaRuleKind.Artillery),
            new("SpurningFlames", [45482u], BozjaRuleKind.Artillery),
            new("ScouringScorn", [45491u], BozjaRuleKind.Artillery),
            new("ImpassionedSparks", [45488u], BozjaRuleKind.Aoe, new CircleTemplate(8f), MaxCasts: 8),
            new("BurningPillar", [45527u], BozjaRuleKind.Artillery),
            new("BurningPillarSpreads", [], BozjaRuleKind.Artillery),
            new("FireChains", [], BozjaRuleKind.Artillery),
            new("Doubling", [45532u, 45450u, 45452u, 45449u, 45451u], BozjaRuleKind.Artillery),
            new("PariTimeline", [45436u, 45437u, 45434u, 45435u, 45478u, 45479u, 45538u, 45536u, 45467u, 45468u, 47041u, 47031u, 47032u], BozjaRuleKind.Artillery),
        ];
        return new("C013PariOfPlenty", "异闻商客奇谭·火仙女佩莉", 0x4A70u, 0, PariCenter, PariArena, rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: TerritoryId);
    }

    internal static readonly BozjaDefinition[] Definitions =
    [
        BuildDarya(),
        BuildPari(),
    ];
}
