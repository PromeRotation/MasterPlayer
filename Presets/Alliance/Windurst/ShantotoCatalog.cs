using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ShantotoCatalog
{
    internal static readonly BozjaDefinition Definition = new("A30Shantoto", "风之第三巡行1·香托托", 0x4D9F, 0,
        new(0, 0, -720), new RectangleGeometry(new(0, 0, -720), 0, 48, 60),
        [
            new("FlarePlay", [50215], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Vidohunir", [50214], BozjaRuleKind.Artillery),
            new("EmpiricalResearch", [50208], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(12f, 80f)),
            new("SuperiorStoneIITelegraph", [50194], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(13f, 21f)),
            new("SuperiorStoneIIArena", [50193, 50194, 50196], BozjaRuleKind.Artillery),
            new("GroundBreakingQuake", [50196], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(12f, 30f)),
            new("DiagrammaticDoorway", [], BozjaRuleKind.Artillery),
            new("LocalizedBlizzard", [50203], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("ThunderAndError", [50204], BozjaRuleKind.Spread, new CircleTemplate(5f)),
            new("SmallSpecimen", [50184], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("LargeSpecimen", [50186], BozjaRuleKind.Aoe, new CircleTemplate(13f)),
            new("StardustSpecimen", [50185], BozjaRuleKind.Stack, new CircleTemplate(6f), MinStackSize: 2, MaxStackSize: int.MaxValue),
            new("Shockwave", [50187], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("FallingRubble", [50191], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 35f)),
            new("FallingRubble1", [50189], BozjaRuleKind.Aoe, new CircleTemplate(12f)),
            new("FallingRubble2", [50188], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
            new("FallingRubble3", [50190], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6f, 25f)),
            new("AeroDynamics", [50194, 50195], BozjaRuleKind.Artillery),
            new("FinalExam", [50211], BozjaRuleKind.Stack, new CircleTemplate(6f), MinStackSize: 2, MaxStackSize: int.MaxValue),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 1368);
}
