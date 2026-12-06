using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class EaldnarcheCatalog
{
    internal static readonly BozjaDefinition Definition = new("A24Ealdnarche", "桑多利亚：第二巡行4·埃尔德纳修", 0x460F, 0,
        new(800, 0, -800), new RectangleGeometry(new(800, 0, -800), 0f, 48f, 48f),
        [
            new("ArenaChanges", [44379], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(16f, 16f)),
            new("UranosCascade", [44370], BozjaRuleKind.Artillery),
            new("CronosSlingRect", [44367, 44368], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(136f, 70f)),
            new("CronosSlingCircle", [44365], BozjaRuleKind.Aoe, new CircleTemplate(9f)),
            new("CronosSlingDonut", [44366], BozjaRuleKind.Aoe, new DonutTemplate(6f, 70f)),
            new("EmpyrealVortexOmegaJavelin", [44401, 44382], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("EmpyrealVortexSpread", [44400], BozjaRuleKind.Spread, new CircleTemplate(5f)),
            new("EmpyrealVortexRW", [44397], BozjaRuleKind.Artillery),
            new("Sleepga", [44375, 44376], BozjaRuleKind.Artillery),
            new("Sleep", [], BozjaRuleKind.Artillery),
            new("GaeaStream", [44372, 44373], BozjaRuleKind.Artillery),
            new("OmegaJavelinSpread", [], BozjaRuleKind.Artillery),
            new("Duplicate", [44408, 44406], BozjaRuleKind.Artillery),
            new("StellarBurst", [], BozjaRuleKind.Artillery),
            new("QuakeFreeze", [44388, 44389], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(48f, 16f)),
            new("FloodConcentric", [44391, 44392, 44393, 44394], BozjaRuleKind.Artillery),
            new("FloodProximity", [44390], BozjaRuleKind.Aoe, new CircleTemplate(20f)),
            new("TornadoFlareBurst", [44341, 44384, 44386], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("Tornado", [], BozjaRuleKind.Artillery),
            new("TornadoPull", [44395], BozjaRuleKind.Artillery),
            new("OrbitalLevin", [], BozjaRuleKind.Artillery),
            new("Paralysis", [], BozjaRuleKind.Artillery),
            new("FlareRect", [44385], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6f, 70f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 24f, Territory: 1304);
}
