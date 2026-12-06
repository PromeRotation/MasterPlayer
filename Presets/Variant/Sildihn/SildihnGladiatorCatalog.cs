using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class SildihnGladiatorCatalog
{
    internal static readonly BozjaDefinition Definition = new("V13Gladiator", "希拉狄哈水道·希拉狄哈剑斗士", 0x399F, 0,
        new(-35, 0, -271), new RectangleGeometry(new(-35, 0, -271), 0, 39, 39),
        [
            new("SunderedRemains", [30281], BozjaRuleKind.Aoe, new CircleTemplate(10), MaxCasts: 8),
            new("BitingWindSmall", [31222], BozjaRuleKind.CastCounter),
            new("BitingWindUpdraft", [30285], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("BitingWindUpdraftVoidzone", [30285, 30283], BozjaRuleKind.CastCounter),
            new("RingOfMight1", [30271, 30274], BozjaRuleKind.CastCounter),
            new("RingOfMight2", [30272, 30275], BozjaRuleKind.CastCounter),
            new("RingOfMight3", [30273, 30276], BozjaRuleKind.CastCounter),
            new("RackAndRuin", [30278], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5, 40), MaxCasts: 8),
            new("RushOfMight", [30269, 30270], BozjaRuleKind.CastCounter),
            new("ShatteringSteelMeteor", [30283], BozjaRuleKind.CastCounter),
            new("FlashOfSteel", [30284, 30294], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SculptorsPassion", [30282], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8, 60)),
            new("GoldenFlame", [30290], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 60)),
            new("SilverFlame", [30291, 30292, 30293], BozjaRuleKind.CastCounter),
            new("Landing", [30288], BozjaRuleKind.Aoe, new CircleTemplate(20)),
            new("MightySmite", [30295], BozjaRuleKind.DelayedTankbuster, Hint: "Tankbuster", GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: 1069);
}
