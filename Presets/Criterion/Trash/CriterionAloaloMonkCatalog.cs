using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CriterionAloaloMonkCatalog
{
    internal static readonly BozjaDefinition[] Definitions = [Create(false), Create(true)];

    private static BozjaDefinition Create(bool savage)
    {
        var center = new Vector3(0, 0, 100);
        return new("C030" + (savage ? "S" : "N") + "Monk",
            (savage ? "零式异闻阿罗阿罗岛" : "异闻阿罗阿罗岛") + "·阿罗阿罗鬼鱼",
            savage ? 0x40D5u : 0x40CBu, 0, center, new RectangleGeometry(center, 0, 40, 60),
            [
                new("Hydroshot", [35941, 35793], BozjaRuleKind.Artillery),
                new("Twister", [], BozjaRuleKind.Artillery),
            ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: savage ? 1180u : 1179u);
    }
}
