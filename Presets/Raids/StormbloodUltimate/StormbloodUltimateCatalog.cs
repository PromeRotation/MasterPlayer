using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class StormbloodUltimateCatalog
{

    internal const uint UWUTerritory = 777u;
    internal const uint UWUPrimaryOid = 0x2212u;
    internal const uint UCOBTerritory = 733u;
    internal const uint UCOBPrimaryOid = 0x1FDFu;

    internal static readonly Vector3 UWUCenter = new(100f, 0f, 100f);
    internal static readonly Vector3 UCOBCenter = Vector3.Zero;

    internal static readonly ClipperPolygon UWUArenaPoly64 = BuildRegularPolygon(new(100f, 100f), 20f, 64);
    internal static readonly ClipperPolygon UWURelPoly64 = BuildRegularPolygon(Vector2.Zero, 20f, 64);
    internal static readonly IGeometryShape UWUArena20 = UWUArenaPoly64.ToArenaGeometry(UWUCenter);
    internal static readonly IGeometryShape UWUCircle16 = new CircleGeometry(UWUCenter, 16f);
    internal static readonly IGeometryShape UWUCircle12 = new CircleGeometry(UWUCenter, 12f);
    internal static readonly IGeometryShape UCOBArena21 = new CircleGeometry(UCOBCenter, 21f);

    // UWU shapes (verified against Upstream Stormblood/Ultimate/UWU)
    internal static readonly GeometryTemplate SlipstreamCone = new FanTemplate(11.7f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate DownburstCone = new FanTemplate(11.7f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate EyeOfTheStormDonut = new DonutTemplate(12f, 25f);
    internal static readonly GeometryTemplate GigastormCircle = new CircleTemplate(6.5f);
    internal static readonly GeometryTemplate FeatherRainCircle = new CircleTemplate(3f);
    internal static readonly GeometryTemplate GreatWhirlwindCircle = new CircleTemplate(8f);
    internal static readonly GeometryTemplate MistralBossRect = new RectangleTemplate(10f, 40f);
    internal static readonly GeometryTemplate MistralAddsRect = new RectangleTemplate(10f, 40f);
    internal static readonly GeometryTemplate WickedWheelCircle = new CircleTemplate(8.7f);
    internal static readonly GeometryTemplate WickedTornadoDonut = new DonutTemplate(7f, 20f);
    internal static readonly GeometryTemplate WickedSisterCircle = new CircleTemplate(8.36f);
    internal static readonly GeometryTemplate WickedCombinedCircle = new CircleTemplate(20f);
    internal static readonly GeometryTemplate CrimsonMainRect = BackRayRect(-9f, 9f, 49f, 5f);
    internal static readonly GeometryTemplate CrimsonCrossRect = BackRayRect(-5f, 5f, 44.5f, 0.5f);
    internal static readonly GeometryTemplate RadiantPlumeCircle = new CircleTemplate(8f);
    internal static readonly GeometryTemplate IncinerateCone = new FanTemplate(15f, 120f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate EruptionCircle = new CircleTemplate(8f);
    internal static readonly GeometryTemplate Geocrush1Circle = new CircleTemplate(18f);
    internal static readonly GeometryTemplate Geocrush2Circle = new CircleTemplate(24f);
    internal static readonly GeometryTemplate RockBusterCone = new FanTemplate(10.55f, 120f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate MountainBusterCone = new FanTemplate(15.55f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate WeightOfTheLandCircle = new CircleTemplate(6f);
    internal static readonly GeometryTemplate BurstCircle = new CircleTemplate(6.3f);
    internal static readonly GeometryTemplate FreefireGaolCircle = new CircleTemplate(6f);
    internal static readonly GeometryTemplate LandslideBossRect = BackRayRect(-3f, 3f, 44.55f, 4.55f);
    internal static readonly GeometryTemplate LandslideHelperRect = BackRayRect(-3f, 3f, 40.5f, 0.5f);
    internal static readonly GeometryTemplate FreefireIntermissionCircle = new CircleTemplate(15f);
    internal static readonly GeometryTemplate DiffractiveCone = new FanTemplate(18f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate AetheroplasmApplyCircle = new CircleTemplate(2f);
    internal static readonly GeometryTemplate CeruleumVentCircle = new CircleTemplate(14f);
    internal static readonly GeometryTemplate MistralCone = new FanTemplate(21.7f, 150f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate AetherochemicalRect = new RectangleTemplate(8f, 46f);
    internal static readonly GeometryTemplate LightPillarCircle = new CircleTemplate(3f);

    // UCOB shapes (verified against Upstream Stormblood/Ultimate/UCOB)
    internal static readonly GeometryTemplate UcobPlummetCone = new FanTemplate(12f, 120f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate UcobFlareBreathCone = new FanTemplate(29.2f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate UcobTwisterCircle = new CircleTemplate(2f);
    internal static readonly GeometryTemplate UcobLiquidHellCircle = new CircleTemplate(6f);
    internal static readonly GeometryTemplate UcobHeavensfallPillarRect = new ThaleiaBackRectTemplate(5f, 5f, 5f);
    internal static readonly GeometryTemplate UcobThermionicBurstCone = new FanTemplate(24.5f, 22.5f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate UcobDalamudDiveCircle = new CircleTemplate(5f);
    internal static readonly GeometryTemplate UcobIronChariotCircle = new CircleTemplate(8.55f);
    internal static readonly GeometryTemplate UcobLunarDynamoDonut = new DonutTemplate(6f, 22f);
    internal static readonly GeometryTemplate UcobWingsOfSalvationCircle = new CircleTemplate(4f);
    internal static readonly GeometryTemplate UcobCauterizeRect = RayRectangleTemplate.Symmetric(20f, 52f);
    internal static readonly GeometryTemplate UcobHypernovaCircle = new CircleTemplate(5f);
    internal static readonly GeometryTemplate UcobTwistingDiveRect = RayRectangleTemplate.Symmetric(8f, 63.96f);
    internal static readonly GeometryTemplate UcobLunarDiveRect = RayRectangleTemplate.Symmetric(8f, 62.55f);
    internal static readonly GeometryTemplate UcobMegaflareDiveRect = RayRectangleTemplate.Symmetric(12f, 64.2f);
    internal static readonly GeometryTemplate UcobMegaflarePuddleCircle = new CircleTemplate(6f);
    internal static readonly GeometryTemplate UcobMegaflareTowerCircle = new CircleTemplate(3f);
    internal static readonly GeometryTemplate UcobEarthShakerCone = new FanTemplate(60f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate UcobEarthShakerVoidzoneCircle = new CircleTemplate(5f);
    internal static readonly GeometryTemplate UcobExaflareCircle = new CircleTemplate(6f);

    // Verified against CN sqpack Action.ExtraCastTime100ms (all UWU actions have ExtraCastTime100ms == 0).
    internal static float ExtraCastTime(uint _) => 0f;

    internal static readonly BozjaDefinition UWU = new(
        "UWU",
        "究极神兵",
        UWUPrimaryOid,
        0,
        UWUCenter,
        UWUArena20,
        [
            new("P1Plumes", [], BozjaRuleKind.Artillery),
            new("P1PlumeShield", [], BozjaRuleKind.Artillery),
            new("P1Gigastorm", [11078u], BozjaRuleKind.Aoe, GigastormCircle),
            new("P1GreatWhirlwind", [11073u], BozjaRuleKind.Aoe, GreatWhirlwindCircle),
            new("P1Slipstream", [11091u], BozjaRuleKind.Aoe, SlipstreamCone),
            new("P1Downburst", [], BozjaRuleKind.Artillery),
            new("P1EyeOfTheStorm", [11090u], BozjaRuleKind.Aoe, EyeOfTheStormDonut),
            new("P1FeatherRain", [11085u], BozjaRuleKind.Artillery),
            new("P1Mesohigh", [], BozjaRuleKind.Artillery),
            new("P1MistralSongBoss", [], BozjaRuleKind.Artillery),
            new("P1MistralSongAdds", [], BozjaRuleKind.Artillery),
            new("P1WickedWheel", [11086u, 11084u], BozjaRuleKind.Artillery),
            new("P2Nails", [], BozjaRuleKind.Artillery),
            new("P2InfernalFetters", [], BozjaRuleKind.Artillery),
            new("P2SearingWind", [11099u], BozjaRuleKind.Artillery),
            new("P2CrimsonCyclone", [11103u], BozjaRuleKind.Artillery),
            new("P2RadiantPlume", [11105u], BozjaRuleKind.Aoe, RadiantPlumeCircle),
            new("P2VulcanBurst", [], BozjaRuleKind.Artillery),
            new("P2Incinerate", [], BozjaRuleKind.Artillery),
            new("P2Eruption", [11098u], BozjaRuleKind.Artillery, EruptionCircle),
            new("P2FlamingCrush", [], BozjaRuleKind.Artillery),
            new("P3Geocrush1", [11517u], BozjaRuleKind.Aoe, Geocrush1Circle),
            new("P3Geocrush2", [11110u], BozjaRuleKind.Artillery),
            new("P3RockBuster", [], BozjaRuleKind.Artillery),
            new("P3MountainBuster", [], BozjaRuleKind.Artillery),
            new("P3WeightOfTheLand", [11109u], BozjaRuleKind.Aoe, WeightOfTheLandCircle),
            new("P3Upheaval", [11111u], BozjaRuleKind.Artillery),
            new("P3Tumult", [], BozjaRuleKind.Artillery),
            new("P3Burst", [11114u], BozjaRuleKind.Artillery),
            new("P3Gaols", [], BozjaRuleKind.Artillery),
            new("P3Landslide", [11119u, 11120u, 11121u, 11298u, 11134u, 11135u], BozjaRuleKind.Artillery),
            new("P4Freefire", [], BozjaRuleKind.Artillery),
            new("P4MagitekBits", [], BozjaRuleKind.Artillery),
            new("P4Blight", [], BozjaRuleKind.Artillery),
            new("P4HomingLasers", [11131u], BozjaRuleKind.Artillery),
            new("P4DiffractiveLaser", [], BozjaRuleKind.Artillery),
            new("P4ViscousAetheroplasmApply", [], BozjaRuleKind.Artillery),
            new("P4ViscousAetheroplasmResolve", [11131u], BozjaRuleKind.Artillery),
            new("P4CeruleumVent", [], BozjaRuleKind.Artillery),
            new("P4UltimatePredation", [11103u], BozjaRuleKind.Artillery),
            new("P4WickedWheel", [11086u, 11084u], BozjaRuleKind.Artillery),
            new("P4CrimsonCyclone", [11103u], BozjaRuleKind.Artillery),
            new("P4Landslide", [11119u, 11120u, 11121u, 11298u, 11134u, 11135u], BozjaRuleKind.Artillery),
            new("P4UltimateAnnihilation", [], BozjaRuleKind.Artillery),
            new("P4FlamingCrush", [], BozjaRuleKind.Artillery),
            new("P4VulcanBurst", [], BozjaRuleKind.Artillery),
            new("P5MistralSongCone", [11150u], BozjaRuleKind.Aoe, MistralCone),
            new("P5AetherochemicalLaser", [11140u, 11141u, 11142u], BozjaRuleKind.Aoe, AetherochemicalRect),
            new("P5LightPillar", [11139u], BozjaRuleKind.Aoe, LightPillarCircle),
            new("P5AethericBoom", [11144u], BozjaRuleKind.Artillery),
            new("P5ViscousAetheroplasmTriple", [], BozjaRuleKind.Artillery),
            new("P5FlamingCrush", [], BozjaRuleKind.Artillery),
        ],
        Territory: UWUTerritory,
        PullRadius: 20f,
        SampleRadius: 20f);

    internal static readonly BozjaDefinition UCOB = new(
        "UCOB",
        "双塔尼亚",
        UCOBPrimaryOid,
        0,
        UCOBCenter,
        UCOBArena21,
        [
            new("P1Plummet", [], BozjaRuleKind.Artillery),
            new("P1DeathSentence", [], BozjaRuleKind.Artillery),
            new("P1Fireball", [], BozjaRuleKind.Artillery),
            new("P1Twister", [9898u], BozjaRuleKind.Artillery),
            new("P1LiquidHell", [9901u], BozjaRuleKind.Artillery),
            new("Twister", [9898u], BozjaRuleKind.Artillery),
            new("LiquidHell", [9901u], BozjaRuleKind.Artillery),
            new("Hatch", [9903u], BozjaRuleKind.Artillery),
            new("P2BahamutsClaw", [], BozjaRuleKind.Artillery),
            new("P2Ravensbeak", [], BozjaRuleKind.Artillery),
            new("P2Heavensfall", [9912u], BozjaRuleKind.Artillery),
            new("P2HeavensfallPillar", [], BozjaRuleKind.Artillery),
            new("P2ThermionicBurst", [9913u], BozjaRuleKind.Aoe, UcobThermionicBurstCone),
            new("P2MeteorStream", [], BozjaRuleKind.Artillery),
            new("P2HeavensfallDalamudDive", [], BozjaRuleKind.Artillery),
            new("P2BahamutsFavorFireball", [], BozjaRuleKind.Artillery),
            new("P2BahamutsFavorChainLightning", [], BozjaRuleKind.Artillery),
            new("P2BahamutsFavorDeathstorm", [], BozjaRuleKind.Artillery),
            new("P2BahamutsFavorWingsOfSalvation", [9930u], BozjaRuleKind.Aoe, UcobWingsOfSalvationCircle),
            new("P2Cauterize", [9931u, 9932u, 9933u, 9934u, 9935u], BozjaRuleKind.Artillery),
            new("P2Hypernova", [9919u], BozjaRuleKind.Artillery),
            new("P2BlockTransition", [], BozjaRuleKind.Artillery),
            new("Quote", [], BozjaRuleKind.Artillery),
            new("QuoteIronChariotLunarDynamo", [], BozjaRuleKind.Artillery),
            new("QuoteThermionicBeam", [], BozjaRuleKind.Artillery),
            new("QuoteRavenDive", [], BozjaRuleKind.Artillery),
            new("QuoteMeteorStream", [], BozjaRuleKind.Artillery),
            new("QuoteDalamudDive", [], BozjaRuleKind.Artillery),
            new("P3SeventhUmbralEra", [9937u], BozjaRuleKind.Artillery),
            new("P3CalamitousFlame", [], BozjaRuleKind.Artillery),
            new("P3CalamitousBlaze", [], BozjaRuleKind.Artillery),
            new("P3FlareBreath", [], BozjaRuleKind.Artillery),
            new("P3QuickmarchTrio", [], BozjaRuleKind.Artillery),
            new("P3TwistingDive", [9906u], BozjaRuleKind.Aoe, UcobTwistingDiveRect),
            new("P3LunarDive", [9923u], BozjaRuleKind.Aoe, UcobLunarDiveRect),
            new("P3MegaflareDive", [9953u], BozjaRuleKind.Aoe, UcobMegaflareDiveRect),
            new("P3Twister", [], BozjaRuleKind.Artillery),
            new("P3MegaflareSpreadStack", [], BozjaRuleKind.Artillery),
            new("P3MegaflarePuddle", [9949u], BozjaRuleKind.Aoe, UcobMegaflarePuddleCircle),
            new("P3EarthShaker", [], BozjaRuleKind.Artillery),
            new("P3EarthShakerVoidzone", [], BozjaRuleKind.Artillery),
            new("P3TempestWing", [9943u], BozjaRuleKind.Artillery),
            new("P3BlackfireTrio", [], BozjaRuleKind.Artillery),
            new("P3ThermionicBeam", [], BozjaRuleKind.Artillery),
            new("P3MegaflareTower", [9951u], BozjaRuleKind.Artillery),
            new("P3MegaflareStack", [], BozjaRuleKind.Artillery),
            new("P3AethericProfusion", [9905u], BozjaRuleKind.Artillery),
            new("P3HeavensfallTrio", [], BozjaRuleKind.Artillery),
            new("P3HeavensfallTowers", [9951u], BozjaRuleKind.Artillery),
            new("P3HeavensfallFireball", [], BozjaRuleKind.Artillery),
            new("P3GrandOctet", [9931u, 9932u, 9933u, 9934u, 9935u, 9923u, 9906u, 9953u], BozjaRuleKind.Artillery),
            new("P5Teraflare", [], BozjaRuleKind.Artillery),
            new("P5FlamesOfRebirth", [], BozjaRuleKind.Artillery),
            new("P5MornAfah", [9964u], BozjaRuleKind.Artillery),
            new("P5AhkMorn", [9962u], BozjaRuleKind.Artillery),
            new("P5Exaflare", [9968u], BozjaRuleKind.Artillery),
            new("P5Enrage", [9965u], BozjaRuleKind.Artillery),
        ],
        Territory: UCOBTerritory,
        PullRadius: 21f,
        SampleRadius: 21f);

    internal static GeometryTemplate BackRayRect(float minLocalX, float maxLocalX, float frontLength, float backLength) =>
        new ThaleiaBackRectTemplate((maxLocalX - minLocalX) * 0.5f, frontLength, backLength);

    internal static ClipperPolygon BuildRegularPolygon(Vector2 center, float radius, int edges)
    {
        var verts = new Vector2[edges];
        var step = (2d * Math.PI) / edges;
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = Math.SinCos(i * step);
            verts[i] = new(center.X + radius * (float)sin, center.Y + radius * (float)cos);
        }
        return ClipperPolygon.Difference([verts], [], out _, out _, out _, out _);
    }
}
