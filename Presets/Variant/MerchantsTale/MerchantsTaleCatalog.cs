using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class MerchantsTaleCatalog
{
    internal static readonly BozjaDefinition[] Definitions =
    [
        new("V11Genie", "商客奇谭·神灯灵", 0x4867, 0, new(160, 0, 787),
            new RectangleGeometry(new(160, 0, 787), 0, 35, 35),
        [
            new("FabulousFirecrackersBig", [43353], BozjaRuleKind.Aoe, new FanTemplate(30, MathF.PI)),
            new("FabulousFirecrackersSmall", [43354], BozjaRuleKind.Aoe, new FanTemplate(30, MathF.PI / 2)),
            new("ParadeOfWonders", [43345], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SpectacularSparks", [43349], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 36), MaxCasts: 3),
            new("Voyage", [47042], BozjaRuleKind.CastCounter),
            new("ExplosiveEnding", [43346], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Pyromagicks", [44261,44265], BozjaRuleKind.CastCounter),
            new("LampLighting", [45586], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8, 60)),
            new("FanningFlame", [44254,44255], BozjaRuleKind.Aoe, new FanTemplate(30, MathF.PI / 4),
                GroupedFinish: true, MaxCasts: 4, ExpectedNumCasters: 8),
            new("SupernaturalSurprise", [43343], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("RubBurn", [43344], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("RainbowRoad", [44771,44821], BozjaRuleKind.Aoe, new CircleTemplate(15),
                GroupedFinish: true, MaxCasts: 2, ExpectedNumCasters: 4),
            new("AetherialBlizzard", [44344], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(4, 36)),
            new("LampOil", [44252], BozjaRuleKind.Aoe, new CircleTemplate(8)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 17.5f, Territory: 1315),
        new("V10Rukhkh", "商客奇谭·怪鸟鲁克", 0x4AD5, 0, new(5, 0, -530),
            new CircleGeometry(new(5, 0, -530), 17.5f),
        [
            new("SphereOfSand", [45748], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SandPlume", [45752,46836], BozjaRuleKind.Aoe, new FanTemplate(20, MathF.PI / 4),
                GroupedFinish: true, MaxCasts: 4),
            new("SandBurst", [45749,45750,45959], BozjaRuleKind.CastCounter),
            new("SonicHowl", [45755,45761], BozjaRuleKind.CastCounter),
            new("DryTyphoon", [46957,46958], BozjaRuleKind.Aoe, new FanTemplate(20, MathF.PI / 6),
                GroupedFinish: true, MaxCasts: 9),
            new("WindborneSeeds", [47234,45762], BozjaRuleKind.CastCounter),
            new("StreamingSands", [45764], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("BitingScratch", [45763], BozjaRuleKind.Aoe, new FanTemplate(40, MathF.PI / 2)),
            new("BigBurst", [45758], BozjaRuleKind.CastCounter),
            new("FallingRock", [45759], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 17.5f, Territory: 1315),
        new("V15DeadlyDandan", "商客奇谭·丹丹", 0x4ACF, 0, new(805, 0, 670),
            new CircleGeometry(new(805, 0, 670), 20),
        [
            new("MurkyWaters", [45615], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Devour", [45589,45600], BozjaRuleKind.CastCounter),
            new("Spit", [45602], BozjaRuleKind.Aoe, new FanTemplate(50, 2 * MathF.PI / 3)),
            new("Dropsea", [47398], BozjaRuleKind.CircleBait, new CircleTemplate(5)),
            new("AiryBubbles", [], BozjaRuleKind.CastCounter),
            new("MawOfTheDeep", [45610], BozjaRuleKind.Aoe, new CircleTemplate(8), MaxCasts: 5),
            new("TidalGuillotine", [45605], BozjaRuleKind.Aoe, new CircleTemplate(20)),
            new("UnfathomableHorror", [48044,48045,48046,48047], BozjaRuleKind.CastCounter),
            new("SwallowedSea", [45616], BozjaRuleKind.Aoe, new FanTemplate(50, 2 * MathF.PI / 3)),
            new("StingingTentacle", [45607,45608], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1315),
        MerchantObjectsCatalog.Puppet,
        MerchantObjectsCatalog.Maw,
        MerchantPariCatalog.Definition,
        MerchantDaryaCatalog.Definition,
        MerchantSwordCatalog.Definition,
    ];
}
