using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class DaringNormalCatalog
{
    internal static readonly BozjaDefinition Definition = new("DaringNormal", "重量级2·炽红与深蓝", 0x4B53, 0,
        new(100, 0, 100), new RectangleGeometry(new(100, 0, 100), 0, 40, 40),
        [
            new("HotImpact", [46464], BozjaRuleKind.Artillery),
            new("DeepImpact", [46465], BozjaRuleKind.Artillery),
            new("DiversDare", [46466], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("DiversDareBlue", [46467], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("CutbackBlazeBait", [], BozjaRuleKind.Artillery),
            new("CutbackBlazePersistent", [], BozjaRuleKind.Artillery),
            new("AlleyOopInfernoSpread", [46471], BozjaRuleKind.Spread, new CircleTemplate(5)),
            new("AlleyOopInfernoPuddles", [], BozjaRuleKind.Artillery),
            new("AlleyOopMaelstromSequential", [46495, 46496], BozjaRuleKind.Artillery),
            new("SteamBurst", [46507], BozjaRuleKind.Aoe, new CircleTemplate(9)),
            new("HotAerialTowers", [46476], BozjaRuleKind.Tower, new CircleTemplate(6), TowerMinSoakers: 1, TowerMaxSoakers: 1),
            new("HotAerialFirePuddles", [], BozjaRuleKind.Artillery),
            new("DeepVarialCone", [46488], BozjaRuleKind.Aoe, new FanTemplate(60, 120 * (MathF.PI / 180))),
            new("SickestTakeOffLine", [46483], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(15, 50)),
            new("SickSwellKB", [46481], BozjaRuleKind.Artillery),
            new("PyrotationStack", [], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 2, MaxStackSize: 8),
            new("PyrotationPuddles", [], BozjaRuleKind.Artillery),
            new("XtremeSpectacularRaidwide", [46499], BozjaRuleKind.Artillery),
            new("XtremeSpectacularEdge", [46499], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(36, 50)),
            new("InsaneAirSnaps", [], BozjaRuleKind.Artillery),
            new("BlastingSnapPersistent", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1322);
}
