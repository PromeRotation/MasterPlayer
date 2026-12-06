using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class BomberNormalCatalog
{
    internal static readonly BozjaDefinition Definition = new("BomberNormal", "轻量级3·野蛮爆弹", 0x42C2, 0,
        new(100, 0, 100), new RectangleGeometry(new(100, 0, 100), 0, 30, 30),
        [
            new("KnuckleSandwich", [37845], BozjaRuleKind.Artillery),
            new("BrutalImpact", [37846], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("BarbarousBarrageTower", [], BozjaRuleKind.Tower, new CircleTemplate(4)),
            new("BarbarousBarrageKnockback", [], BozjaRuleKind.AllianceKnockback),
            new("BrutalLariat", [39638, 39639], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(34, 50), GroupedFinish: true),
            new("ExplosiveRainCircle", [38541], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("ExplosiveRainConcentric", [37837, 37838, 37839], BozjaRuleKind.Artillery),
            new("FireSpin", [37840, 37841, 39746, 39747, 39768, 39769, 39770, 39771], BozjaRuleKind.Artillery),
            new("LitFuse", [37814, 37816, 37817], BozjaRuleKind.Artillery),
            new("LariatCombo", [39644, 39645, 39646, 39647, 39652, 39653, 39654, 39655], BozjaRuleKind.Artillery),
            new("BrutalBurn", [37929], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8, MaxStackSize: 8),
            new("MurderousMist", [37813], BozjaRuleKind.Aoe, new FanTemplate(40, 270 * (MathF.PI / 180))),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 15, Territory: 1229);
}
