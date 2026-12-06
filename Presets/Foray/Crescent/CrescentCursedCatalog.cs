using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentCursedCatalog
{
    internal static readonly BozjaDefinition Definition = new("CE212CursedResurgence", "暗红尸骸——赤龙", 0x4C46, 53,
        new(-688, 0, 150), new RectangleGeometry(new(-688, 0, 150), 0, 40, 40),
    [
        new("CursedResurgenceAOEs", [0xBC78, 0xBC8E, 0xBC84, 0xBC86, 0xBC89, 0xC534], BozjaRuleKind.Artillery),
        new("CauterizedNecrohaze", [0xBC89, 0xBC8B], BozjaRuleKind.Artillery),
        new("ZombieGas", [], BozjaRuleKind.Artillery),
        new("MovingNecrohaze", [0xBC8C, 0xBC8D, 0xBC94], BozjaRuleKind.Artillery),
        new("NecrohazeBoundary", [], BozjaRuleKind.Artillery),
        new("MagicBarrierDirectionalParry", [], BozjaRuleKind.Artillery),
        new("AetherialWardBarrier", [], BozjaRuleKind.Artillery),
        new("CursedResurgenceRaidwides", [0xBC90, 0xBC95], BozjaRuleKind.Raidwide, GlobalHint: true),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1346);

    internal static GeometryTemplate? ShapeFor(uint action) => action switch
    {
        0xBC78 or 0xBC8E => new FanTemplate(60, 120f * (MathF.PI / 180f)),
        0xBC84 => new FanTemplate(60, 270f * (MathF.PI / 180f)),
        0xBC86 => new CircleTemplate(8),
        0xBC89 => RayRectangleTemplate.Symmetric(10, 40),
        0xC534 => new CircleTemplate(5),
        _ => null,
    };
}
