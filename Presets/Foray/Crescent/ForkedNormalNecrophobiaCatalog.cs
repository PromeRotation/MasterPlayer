using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ForkedNormalNecrophobiaCatalog
{
    internal static readonly GeometryTemplate Tread = new RectangleTemplate(10, 60);
    internal static readonly BozjaDefinition Definition = new("FTMN3Necrophobia", "魔之塔·惧死者",
        0x4BE5, 0, new(100, 0, 800), new CircleGeometry(new(100, 0, 800), 23.9f),
    [
        new("NecrophobiaAOEs", [47455,47465,47468,47456,47466,47469,47458,47471,47475,47473], BozjaRuleKind.Aoe),
        new("DarkCurrentTreadPreview", [47477,47478], BozjaRuleKind.Aoe),
        new("ElectricBoundary", [], BozjaRuleKind.Aoe),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 23.9f, Territory: 1346);

    internal static GeometryTemplate? Shape(uint action) => action switch
    {
        47455 or 47465 or 47468 => new CircleTemplate(18),
        47456 or 47466 or 47469 => new DungeonCrossTemplate(45, 7.5f),
        47458 or 47471 => new FanTemplate(60, 45f * (MathF.PI / 180)),
        47475 => RayRectangleTemplate.Symmetric(6, 30),
        47473 => new FanTemplate(30, MathF.PI),
        _ => null,
    };
}
