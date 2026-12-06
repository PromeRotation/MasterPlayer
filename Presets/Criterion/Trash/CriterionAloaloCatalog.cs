using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CriterionAloaloCatalog
{
    internal static readonly BozjaDefinition[] Definitions =
    [
        Create(false, false), Create(true, false), Create(false, true), Create(true, true),
    ];

    private static BozjaDefinition Create(bool savage, bool islekeeper)
    {
        var prefix = savage ? "S" : "N";
        var key = "C030" + prefix + (islekeeper ? "Islekeeper" : "WoodGolem");
        var center = new Vector3(200, 0, 128);
        var oid = savage ? 0x40DAu : 0x40D0u;
        if (islekeeper) oid = savage ? 0x40DBu : 0x40D1u;
        BozjaRule[] rules = islekeeper
            ? [
                new(prefix + "GravityForce", [savage ? 35898u : 35781u], BozjaRuleKind.Stack,
                    new CircleTemplate(6), MinStackSize: 4, MaxStackSize: 4),
                new(prefix + "IsleDrop", [savage ? 35900u : 35951u], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            ]
            : [
                new(prefix + "Tornado", [savage ? 35795u : 35917u], BozjaRuleKind.Spread, new CircleTemplate(4)),
                new(prefix + "Ovation", [savage ? 35796u : 35777u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(4, 12)),
            ];
        return new(key, (savage ? "零式异闻阿罗阿罗岛" : "异闻阿罗阿罗岛") + (islekeeper ? "·石巨人" : "·树人"),
            oid, 0, center, new RectangleGeometry(center, 0, 60, 60), rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: savage ? 1180u : 1179u);
    }
}
