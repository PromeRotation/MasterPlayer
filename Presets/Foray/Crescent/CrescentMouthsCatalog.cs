using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentMouthsCatalog
{
    internal static readonly BozjaDefinition Definition = new("CE215ManyMouthsToFeed", "四颚斧花——提蔛", 0x4BCA, 49,
        new(-870, 0, -560), new CircleGeometry(new(-870, 0, -560), 30),
    [
        new("VenomBoundary", [], BozjaRuleKind.Artillery),
        new("ManyMouthsAOEs", [0xB874, 0xB87C, 0xC573, 0xC574, 0xC575, 0xB877, 0xB87E, 0xB870], BozjaRuleKind.Artillery),
        new("SideLashes", [0xB875, 0xC241], BozjaRuleKind.Artillery),
        new("VenomPuddles", [], BozjaRuleKind.Artillery),
        new("VenomSpread", [0xB870, 0xB871], BozjaRuleKind.Artillery),
        new("PoisonRain", [0xB87F], BozjaRuleKind.Raidwide, GlobalHint: true),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 1346);

    internal static GeometryTemplate? ShapeFor(uint action) => action switch
    {
        0xB874 => new RectangleTemplate(10, 52),
        0xB87C or 0xC573 or 0xC574 or 0xC575 => new FanTemplate(30, MathF.PI / 2),
        0xB877 => new CircleTemplate(10),
        0xB87E => new CircleTemplate(5),
        0xB870 => new CircleTemplate(2),
        _ => null,
    };
}
