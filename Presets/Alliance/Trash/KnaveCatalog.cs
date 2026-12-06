using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class KnaveCatalog
{
    internal static readonly BozjaDefinition Definition = new("A31KnaveofHearts", "杰克", 0x31B8, 0,
        KnaveArena.Center, new RectangleGeometry(KnaveArena.Center, 0, 60, 60),
        [
            new("ArenaChanges", [24240], BozjaRuleKind.KnaveArena),
            new("Roar", [24245], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("ColossalImpact", [24774, 24775, 24776, 24229, 24230, 24231], BozjaRuleKind.Aoe,
                RayRectangleTemplate.Symmetric(20, 61), GroupedFinish: true),
            new("MagicArtilleryBeta", [24243], BozjaRuleKind.CircleBait, new CircleTemplate(3)),
            new("MagicArtilleryAlpha", [24235], BozjaRuleKind.Spread, new CircleTemplate(5)),
            new("Energy", [], BozjaRuleKind.Artillery, new BozjaCapsuleTemplate(1, 3)),
            new("LightLeap", [24239], BozjaRuleKind.Aoe, new CircleTemplate(28)),
            new("BoxSpawn", [24240], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8, 8)),
            new("MagicBarrage", [24236], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5, 61), MaxCasts: 6),
            new("Lunge", [24241], BozjaRuleKind.KnaveLunge),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 966);
}
