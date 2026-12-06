using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class UltimaAllianceCatalog
{
    internal static readonly Vector3 Center = new(600, 0, -600);
    internal static readonly BozjaDefinition[] Definitions =
    [
        Create("A34UltimaP1", 0x2604,
        [
            new("HolyIVBait", [14490], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("HolyIVSpread", [14491], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("AuralightAOE", [14488], BozjaRuleKind.Aoe, new CircleTemplate(20)),
            new("AuralightRect", [14487], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 70)),
            new("GrandCrossAOE", [14510], BozjaRuleKind.Aoe, new DungeonCrossTemplate(60, 7.5f)),
            new("TimeEruption", [14544, 14545], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20, 20),
                GroupedFinish: true, ExpectedNumCasters: 9),
            new("Eruption2", [15480], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("ControlTower2", [14549], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("ExtremeEdge1", [14554], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(36, 60)),
            new("ExtremeEdge2", [14555], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(36, 60)),
            new("CrushWeapon", [14515], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("Searchlight", [14513], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("HallowedBolt", [14514], BozjaRuleKind.Aoe, new CircleTemplate(6)),
        ]),
        // Repeated ActivateComponent removes the old instance and appends its
        // replacement. Keep the final source component order.
        Create("A35UltimaP2", 0x25A9,
        [
            new("Redemption", [14506], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("Auralight1", [14504], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 50)),
            new("Auralight2", [14505], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 25)),
            new("Bombardment", [14526], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("Embrace2", [14521], BozjaRuleKind.Aoe, new CircleTemplate(3)),
            new("GrandCrossAOE", [14510], BozjaRuleKind.Aoe, new DungeonCrossTemplate(60, 7.5f)),
            new("Holy", [14507], BozjaRuleKind.Aoe, new CircleTemplate(2)),
            new("HolyIVBait", [14490], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("HolyIVSpread", [14491], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("Plummet", [14509], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(15, 15)),
            new("Cataclysm", [], BozjaRuleKind.OzmaBomb),
        ]),
    ];

    private static BozjaDefinition Create(string key, uint oid, BozjaRule[] rules)
        => new(key, "圣天使阿尔蒂玛", oid, 0, Center, new RectangleGeometry(Center, 0, 60, 60), rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 826);
}
