using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class MerchantObjectsCatalog
{
    internal static readonly BozjaDefinition Puppet = new("V07StonePuppet", "商客奇谭·硬岩人偶", 0x4ABC, 0,
        new(150.655f, 0, -635.8f), new AllianceArenaGeometry(new(150.655f, 0, -635.8f),
        [
            [
                new Vector2(30.345001f, -14.840027f), new Vector2(30.345001f, -8.840027f),
                new Vector2(1.6849976f, 16.029968f), new Vector2(-24.494995f, 20.700012f),
                new Vector2(-30.345001f, -13.400024f), new Vector2(-21.065002f, -4.090027f),
                new Vector2(-15.694992f, 9.809998f), new Vector2(20.845001f, -20.700012f),
            ],
        ], null),
        [
            new("MagneticRock", [45721], BozjaRuleKind.CastCounter),
            new("RockHints", [], BozjaRuleKind.CastCounter),
            new("ForbiddenGolem", [], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 30.345001f, Territory: 1315);

    internal static readonly BozjaDefinition Maw = new("V08YawningMaw", "商客奇谭·大哈欠兽", 0x4AB2, 0,
        new(299.77f, 0, 681.98f), new CircleGeometry(new(299.77f, 0, 681.98f), 15),
        [
            new("GemHints", [], BozjaRuleKind.CastCounter),
            new("ForbiddenGoobue", [], BozjaRuleKind.CastCounter),
            new("Inhale", [45719], BozjaRuleKind.Aoe, new FanTemplate(23, 2 * MathF.PI / 3)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 15, Territory: 1315);
}
