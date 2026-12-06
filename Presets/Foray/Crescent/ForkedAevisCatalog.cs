using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ForkedAevisCatalog
{
    internal static readonly GeometryTemplate Cross = new RectangleTemplate(11, 35);
    internal static readonly BozjaDefinition Definition = new("FTME1TwoHeadedAevis", "超魔之塔·双头魔龙",
        0x4C18, 0, new(-900, 0, 700), new RectangleGeometry(new(-900, 0, 700), 0, 40, 40),
    [
        new("TwoHeadedAevisAOEs", [47639,47640,50727,47629,47641,50728,47630,47685,47686,47703,47702,50697,50698,47706,47707,49720],
            BozjaRuleKind.Aoe),
        new("IceFlameCross", [47685], BozjaRuleKind.Aoe),
        new("MahjongMechanics", [], BozjaRuleKind.Aoe),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1346);

    internal static bool LocationTargeted(uint action)
        => action is 47639 or 47640 or 50727 or 47629 or 47641 or 50728 or 47630 or 50697 or 50698;

    internal static GeometryTemplate? Shape(uint action) => action switch
    {
        47639 => new CircleTemplate(18),
        47640 or 50727 or 47629 => new DonutTemplate(18, 60),
        47641 or 50728 or 47630 => new CircleTemplate(20),
        47685 => Cross,
        47686 => new DonutTemplate(5, 60),
        47703 => new RectangleTemplate(20, 40),
        47702 => new RectangleTemplate(40, 40),
        50697 or 50698 or 47706 or 47707 => new CircleTemplate(15),
        49720 => new RectangleTemplate(5, 60),
        _ => null,
    };
}
