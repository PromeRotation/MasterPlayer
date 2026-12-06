using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class EnenraCatalog
{
    internal static readonly Vector3 Center = new(900, 0, -900);
    internal static readonly BozjaDefinition Definition = new("V25Enenra", "六根山·烟烟罗",
        0x3EAD, 0, Center, new CircleGeometry(Center, 20.5f),
    [
        new("ArenaChange", [32834], BozjaRuleKind.Aoe, new DonutTemplate(20, 21)),
        new("PipeCleaner", [], BozjaRuleKind.SeekerIconBait, RayRectangleTemplate.Symmetric(10, 60)),
        new("Uplift", [32855], BozjaRuleKind.Aoe, new CircleTemplate(6)),
        new("Snuff", [32854], BozjaRuleKind.CircleBait, new CircleTemplate(6)),
        new("Smoldering", [32848], BozjaRuleKind.Aoe, new CircleTemplate(8), MaxCasts: 8),
        new("IntoTheFire", [32856], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(50, 50)),
        new("FlagrantCombustion", [32834], BozjaRuleKind.Raidwide, GlobalHint: true),
        new("SmokeRings", [32851], BozjaRuleKind.Aoe, new CircleTemplate(16)),
        // The instance movement branch preserves source stopAfterWall (+intersection error).
        new("ClearingSmoke", [32850], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 16, KnockbackStopAtWall: true),
        new("StringRock", [32840, 32841, 32842, 32843], BozjaRuleKind.Artillery, new CircleTemplate(6)),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 20.5f, Territory: 1137);
}
