using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class PromathiaCatalog
{
    internal static readonly BozjaDefinition Definition = new("A34Promathia", "风之第三巡行5·普罗玛西亚", 0x4DEE, 0,
        new(-820, 0, -820), new CircleGeometry(new(-820, 0, -820), 25),
        [
            new("EmptySalvation", [50317], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Explosion", [50320], BozjaRuleKind.Aoe, new CircleTemplate(16f)),
            new("WheelofImpregnability", [50321], BozjaRuleKind.Artillery),
            new("BastionOfTwilight", [50322], BozjaRuleKind.Artillery),
            new("PestilentPenance", [50331], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(50f, 50f)),
            new("Comet", [], BozjaRuleKind.Artillery),
            new("FalseGenesis", [50343], BozjaRuleKind.Artillery),
            new("ArenaChanges", [50343], BozjaRuleKind.Artillery),
            new("MemoryReceptacle", [], BozjaRuleKind.Artillery),
            new("EmptyBeleaguer", [50351], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("AuroralDrape", [50355], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(7f, 7f)),
            new("WindsOfPromyvion", [], BozjaRuleKind.Artillery),
            new("EmptySeed", [50349], BozjaRuleKind.Artillery, new CircleTemplate(10f)),
            new("DeadlyRebirth", [50694], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("MalevolentBlessingCone", [50328], BozjaRuleKind.Aoe, new FanTemplate(40f, 23f * (MathF.PI / 180f))),
            new("MalevolentBlessingRect", [50329], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(50f, 50f)),
            new("PestilentPenanceLink", [50332], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5f, 50f)),
            new("InfernalDeliveranceTower", [50335], BozjaRuleKind.Tower, new CircleTemplate(4f), TowerMinSoakers: 1, TowerMaxSoakers: 8),
            new("InfernalDeliveranceAOE", [50565], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
            new("Meteor", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 25, Territory: 1368);
}
