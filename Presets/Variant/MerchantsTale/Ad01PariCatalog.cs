using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class Ad01PariCatalog
{
    internal const uint TerritoryId = 1316;

    internal static readonly BozjaDefinition Definition = new("Ad011PariOfPlenty", "深读商客奇谭·火仙女佩莉", 0x4A6D, 0,
        new(-760, 0, -805), new RectangleGeometry(new(-760, 0, -805), 0, 40, 40),
        [
            new("HeatBurst", [45516], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("FireFlight", [45427, 45426, 45430, 45432, 45431, 45433, 45425, 46949, 46951, 47021, 46948, 46950, 47020, 45447], BozjaRuleKind.CastCounter),
            new("BurningGleam", [45499, 47397, 45043], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40, 5), GroupedFinish: true),
            new("CharmedChains", [], BozjaRuleKind.CastCounter),
            new("SimpleFableFlight", [45429, 45428], BozjaRuleKind.Aoe, new FanTemplate(60, MathF.PI), GroupedFinish: true),
            new("FireOfVictory", [45518], BozjaRuleKind.CastCounter),
            new("LeftRightFireflight", [45462, 45461], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(4, 40), GroupedFinish: true),
            new("WheelOfFireflight", [45462, 45461, 45463, 45464, 45465, 45466], BozjaRuleKind.CastCounter),
            new("FellSpark", [45475], BozjaRuleKind.CastCounter),
            new("CurseOfCompanionshipSolitude", [], BozjaRuleKind.CastCounter),
            new("DoubleFableFlight", [46947, 46946, 47024, 45430, 45432, 45431, 45433, 45425, 46949, 46951, 47021, 46948, 46950, 47020], BozjaRuleKind.CastCounter),
            new("SpurningFlames", [45481], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("ImpassionedSpark", [45487], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("SparkPuddle", [], BozjaRuleKind.CastCounter),
            new("BurningPillar", [45526], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("FireWell", [45528], BozjaRuleKind.CastCounter),
            new("ScouringScorn", [45490], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("FireFlightFactOrFiction", [47026, 47025, 45430, 45432, 45431, 45433, 45425, 46949, 46951, 47021, 46948, 46950, 47020, 45447], BozjaRuleKind.CastCounter),
            new("FalseFlameDisplay", [], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: TerritoryId);
}
