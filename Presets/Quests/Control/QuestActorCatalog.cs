using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class QuestActorCatalog
{
    internal static readonly BozjaDefinition[] Definitions =
    [
        new("LostSophrosyne", "古代大再生魔法·节德", 0x29AA, 0, new(632, 0, 64.15f),
            new CircleGeometry(new(632, 0, 64.15f), 20),
        [
            new("Charge", [16999], BozjaRuleKind.Charge, RayRectangleTemplate.Symmetric(4, 1)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 874),
        new("Soroban", "穿越时空的龟·算盘", 0x2339, 0, new(62, 0, -372),
            new RectangleGeometry(new(62, 0, -372), 0, 38, 38),
        [
            new("Eddy", [11511], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("ShieldHint", [11513], BozjaRuleKind.Artillery),
            new("WaterDrop", [11301], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("ExplosiveTataru", [11706], BozjaRuleKind.Artillery),
            new("SpiritBurst", [11706], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("Whitewater", [11521], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(7, 40.5f)),
            new("Upwell", [11515], BozjaRuleKind.Aoe, new FanTemplate(41, 2 * (15f * (MathF.PI / 180f)))),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19, Territory: 781),
    ];
}
