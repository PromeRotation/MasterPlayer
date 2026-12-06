using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class LindwurmNormalCatalog
{
    internal static readonly BozjaDefinition Definition = new("LindwurmNormal", "重量级4·林德布鲁姆", 0x4AF7, 0,
        new(100, 0, 100), new RectangleGeometry(new(100, 0, 100), 0, 40, 30),
        [
            new("ArenaChanges", [], BozjaRuleKind.Artillery),
            new("TheFixer", [46228], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SerpentineScourge", [46181, 46182], BozjaRuleKind.Artillery),
            new("RavenousReach", [46189], BozjaRuleKind.Artillery),
            new("Burst", [], BozjaRuleKind.Artillery),
            new("VisceralBurst", [], BozjaRuleKind.Artillery),
            new("Splattershed", [47552, 48096], BozjaRuleKind.Artillery),
            new("BringDownTheHouse", [46205], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 15)),
            new("SplitScourge", [46207], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 30)),
            new("VenomousScourge", [], BozjaRuleKind.Artillery),
            new("GrandEntrance", [46202, 46203], BozjaRuleKind.Aoe, new CircleTemplate(2), GroupedFinish: true),
            new("MindlessFlesh", [48090, 48091, 48092, 48093, 48094], BozjaRuleKind.Aoe,
                RayRectangleTemplate.Symmetric(8, 30), GroupedFinish: true, MaxCasts: 2, ExpectedNumCasters: 2),
            new("MindlessFleshBig", [48095], BozjaRuleKind.Artillery),
            new("FleshTele", [], BozjaRuleKind.Artillery),
            new("CruelCoil", [46198], BozjaRuleKind.Artillery),
            new("BurstingGrotesquerie", [], BozjaRuleKind.Artillery),
            new("SharedGrotesquerie", [], BozjaRuleKind.Artillery),
            new("DirectedGrotesquerie", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1326);
}
