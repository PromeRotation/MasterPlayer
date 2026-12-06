using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class Construct7Catalog
{
    internal static readonly Vector3 Center = new(800, 0, -141);
    internal static readonly BozjaDefinition Definition = new("A23Construct7", "劳动七号", 0x225D, 0,
        Center, new RectangleGeometry(Center, 0, 60, 60),
        [
            new("Destroy1", [11354], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("Destroy2", [11377], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("Accelerate", [11365], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("Compress1", [11356], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(7, 104.5f)),
            new("Compress2", [11357], BozjaRuleKind.Aoe, new DungeonCrossTemplate(100, 3.5f)),
            new("Pulverize2", [11362], BozjaRuleKind.Aoe, new CircleTemplate(12)),
            new("Dispose1", [11359], BozjaRuleKind.Aoe, new FanTemplate(100, MathF.PI / 2)),
            new("Dispose3", [11497], BozjaRuleKind.Aoe, new FanTemplate(100, MathF.PI / 2)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 776);
}
