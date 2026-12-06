using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class MateusCatalog
{
    internal static readonly Vector3 Center = new(-320, 0, 240);
    internal static readonly BozjaDefinition Definition = new("A11Mateus", "背德皇帝马提乌斯", 0x1F9B, 0,
        Center, new RectangleGeometry(Center, 0, 59, 59),
        [
            new("HypothermalCombustion", [9785], BozjaRuleKind.Aoe, new CircleTemplate(9.04f)),
            new("IceSpiral", [9780], BozjaRuleKind.Artillery),
            new("DarkBlizzardIII", [10045], BozjaRuleKind.Spread, new CircleTemplate(5)),
            new("Chill", [9798], BozjaRuleKind.Aoe, new FanTemplate(41, 20f * (MathF.PI / 180f))),
            new("BlizzardIV", [9790], BozjaRuleKind.Aoe, new CircleTemplate(15)),
            new(MateusTowers.COMPONENT, [10046], BozjaRuleKind.Artillery),
            new("FinRays", [9794], BozjaRuleKind.Cleave, new FanTemplate(11.8f, 120f * (MathF.PI / 180f)), EnemyOid: 0x1FA5),
            new("FlashFreeze", [9799], BozjaRuleKind.Cleave, new FanTemplate(16.5f, 120f * (MathF.PI / 180f))),
            new("Froth", [], BozjaRuleKind.Artillery, new CircleTemplate(1.4f), Safe: true),
            new("Snowpierce", [9792], BozjaRuleKind.Rush, RayRectangleTemplate.Symmetric(3, 0)),
            new("BlizzardSphere", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 29.5f, Territory: 734);
}
