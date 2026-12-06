using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class HowlingNormalCatalog
{
    internal static readonly BozjaDefinition Definition = new("HowlingNormal", "中量级4·剑嚎", 0x4722, 0,
        new(100, 0, 100), HowlingNormalArena.Start,
        [
            new("ArenaChanges", [], BozjaRuleKind.Artillery),
            new("ExtraplanarTitanicPursuit", [42830, 42832], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("GreatDivide", [41869], BozjaRuleKind.Artillery),
            new("Heavensearth1", [41866], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8, MaxStackSize: 8),
            new("Heavensearth2", [41859], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8, MaxStackSize: 8),
            new("WolvesReignRect1", [43384], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 36)),
            new("WolvesReignRect2", [43368], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 28)),
            new("WolvesReignCone", [43383, 41841, 43386, 42928], BozjaRuleKind.Artillery),
            new("WolvesReignCircle", [43380, 43381, 43382, 43379, 43302, 43303, 43304, 43311],
                BozjaRuleKind.Aoe, new CircleTemplate(6), GroupedFinish: true),
            new("MoonbeamsBite", [43388, 43389, 41847, 41846], BozjaRuleKind.Aoe,
                RayRectangleTemplate.Symmetric(20, 40), GroupedFinish: true, MaxCasts: 2, ExpectedNumCasters: 6, MaxDangerColor: 1),
            new("RoaringWindShadowchase", [43397, 43393, 41844], BozjaRuleKind.Aoe,
                RayRectangleTemplate.Symmetric(8, 40), GroupedFinish: true),
            new("TargetedQuake", [41864], BozjaRuleKind.Aoe, new CircleTemplate(4)),
            new("FangedCharge", [41861], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 46),
                MaxDangerColor: 2, MaxRisky: 2),
            new("TerrestrialTitans", [43317], BozjaRuleKind.Aoe, new CircleTemplate(3)),
            new("Towerfall", [43317, 43315], BozjaRuleKind.Artillery),
            new("TrackingTremors", [], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8, MaxStackSize: 8),
            new("RavenousSaber", [41855], BozjaRuleKind.Raidwide, Hint: "Raidwide x5", GlobalHint: true),
            new("Gust", [41858], BozjaRuleKind.Spread, new CircleTemplate(5)),
            new("GrowlingWindWealofStone", [41893, 41895, 43401, 43405], BozjaRuleKind.Aoe,
                RayRectangleTemplate.Symmetric(6, 40), GroupedFinish: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 17, Territory: 1262);
}
