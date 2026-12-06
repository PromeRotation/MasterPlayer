using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentTinyCatalog
{
    internal static readonly BozjaDefinition Definition = new("CE202TinyTerror", "魔法军团——小小法师",
        0x4C6D, 60, new(152, 0, 716), new CircleGeometry(new(152, 0, 716), 20),
    [
        new("ElectricBoundary", [], BozjaRuleKind.Artillery),
        new("TinyThunderIII", [48329], BozjaRuleKind.Raidwide, GlobalHint: true),
        new("TinyQuake", [48323, 48324, 48325], BozjaRuleKind.Artillery),
        new("DiminutiveDualcast", [48319, 48318], BozjaRuleKind.Artillery),
        new("TinyMeteor", [48321], BozjaRuleKind.Artillery),
        new("Comet", [], BozjaRuleKind.Artillery),
        new("HolyGrowable", [48306, 48312], BozjaRuleKind.Artillery),
        new("FlareGrowable", [48306, 48311], BozjaRuleKind.Artillery),
        new("OrbPairTimeline", [50762, 48311, 48312], BozjaRuleKind.Artillery),
        new("FlareCombo", [], BozjaRuleKind.Artillery),
        new("HolyCombo", [], BozjaRuleKind.Artillery),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1346);

    internal static GeometryTemplate? Shape(uint action) => action switch
    {
        48323 => new CircleTemplate(10),
        48324 => new DonutTemplate(10, 20),
        48325 => new DonutTemplate(20, 30),
        48319 => new FanTemplate(40, 2f * (30f * (MathF.PI / 180))),
        48318 => new CircleTemplate(14),
        48321 => new CircleTemplate(6),
        _ => null,
    };
}
