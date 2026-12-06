using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CriterionAloaloFrontCatalog
{
    internal static readonly BozjaDefinition[] Definitions =
    [
        Create(false, "Kiwakin"), Create(true, "Kiwakin"),
        Create(false, "Snipper"), Create(true, "Snipper"),
        Create(false, "Ray"), Create(true, "Ray"),
    ];

    private static BozjaDefinition Create(bool savage, string kind)
    {
        var prefix = savage ? "S" : "N";
        var center = new Vector3(0, 0, 100);
        var tail = new BozjaRule(prefix + "TailScrew", [savage ? 35785u : 35768u], BozjaRuleKind.Aoe, new CircleTemplate(4));
        var water = new BozjaRule(prefix + "Water", [savage ? 35788u : 35940u], BozjaRuleKind.Stack,
            new CircleTemplate(8), MinStackSize: 4, MaxStackSize: 4);
        var bubble = new BozjaRule("BubbleShowerCrabDribble", [35769, 35786, 35770, 35787],
            BozjaRuleKind.Artillery, new FanTemplate(9, MathF.PI / 2));
        var twister = new BozjaRule("Twister", [], BozjaRuleKind.Artillery);
        BozjaRule[] rules = kind switch
        {
            "Kiwakin" => [tail, water, bubble, twister,
                new("LeadHook", [35950, 35938, 35923, 35783, 35782, 35924], BozjaRuleKind.CastCounter)],
            "Snipper" => [water, bubble, tail, twister],
            _ => [
                new(prefix + "Hydrocannon", [savage ? 35915u : 35773u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 15)),
                new(prefix + "Expulsion", [savage ? 35790u : 35775u], BozjaRuleKind.Aoe, new CircleTemplate(8)),
                new(prefix + "ElectricWhorl", [savage ? 35789u : 35774u], BozjaRuleKind.Aoe, new DonutTemplate(8, 60)),
                twister],
        };
        var oid = kind switch { "Kiwakin" => 0x40C8u, "Snipper" => 0x40C9u, _ => 0x40CCu };
        if (savage) oid += 10;
        var name = kind switch { "Kiwakin" => "阿罗阿罗奇洼金", "Snipper" => "阿罗阿罗利螯陆蟹", _ => "阿罗阿罗斑鳐" };
        return new("C030" + prefix + kind, (savage ? "零式异闻阿罗阿罗岛" : "异闻阿罗阿罗岛") + "·" + name,
            oid, 0, center, new RectangleGeometry(center, 0, 40, 60), rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: savage ? 1180u : 1179u);
    }
}
