using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentAppallingCatalog
{
    internal static readonly BozjaDefinition Definition = new("CE203AppallingBehavior", "诅咒的继承者——惨白魔人",
        0x4D8F, 59, new(807, 0, -562), new CircleGeometry(new(807, 0, -562), 20),
    [
        new("ElectricBoundary", [], BozjaRuleKind.Artillery),
        new("ChainSchedule", [], BozjaRuleKind.Artillery),
        new("ChainSafeGuide", [], BozjaRuleKind.Artillery),
        new("AppallingAOEs", [0xC26D, 0xC26E, 0xC271, 0xC273, 0xC53B, 0xC53D, 0xC280, 0xC282, 0xC285], BozjaRuleKind.Artillery),
        new("DeathRouletteGrid", [0xC27B], BozjaRuleKind.Artillery),
        new("GreatWhirlwind", [0xC286], BozjaRuleKind.Raidwide, GlobalHint: true),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1346);
}
