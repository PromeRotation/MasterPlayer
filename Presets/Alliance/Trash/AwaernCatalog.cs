using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class AwaernCatalog
{
    internal static readonly Vector3 Center = new(-720, 0, 720);
    internal static readonly BozjaDefinition Definition = new("A33Awaern", "温达斯：第三巡行·阿瓦·艾恩",
        0x4DB6, 0, Center, new RectangleGeometry(Center, 0, 60, 48),
    [
        new("Awzdei", [], BozjaRuleKind.Adds, EnemyOid: 0x4DB7),
        new("GlacierSplitter", [50105], BozjaRuleKind.Aoe, new FanTemplate(60, 30f * (MathF.PI / 180f))),
        new("OpticInduration", [50106], BozjaRuleKind.Aoe, new FanTemplate(60, 30f * (MathF.PI / 180f))),
        new("StaticFilament", [50487], BozjaRuleKind.Aoe, new CircleTemplate(8)),
        new("AuroralWind", [50502], BozjaRuleKind.Spread, new CircleTemplate(6)),
        new("ImpactStream", [50486], BozjaRuleKind.Raidwide, GlobalHint: true),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 1368);
}
