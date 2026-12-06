using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ThorneKnightCatalog
{
    internal static readonly Vector3 Center = new(289, 0, -230);
    internal static readonly BozjaDefinition Definition = new("V15ThorneKnight", "希拉狄哈水道·索恩自走人偶",
        0x3917, 0, Center, new RectangleGeometry(Center, MathF.PI / 4, 35, 35),
    [
        new("SpringToLife", [28966, 28919, 28920], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 45)),
        new("BlisteringBlow", [28906], BozjaRuleKind.DelayedTankbuster),
        new("BlazingBeacon", [28921, 28928], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(16, 50), GroupedFinish: true),
        new("SignalFlare", [28923], BozjaRuleKind.Aoe, new CircleTemplate(10), MaxDangerColor: 3, MaxCasts: 6),
        new("Explosion", [28925], BozjaRuleKind.Aoe, new DungeonCrossTemplate(50, 3)),
        new("SacredFlay", [28922, 28929], BozjaRuleKind.Aoe, new FanTemplate(50, MathF.PI / 2), GroupedFinish: true),
        new("ForeHonor", [28908], BozjaRuleKind.Aoe, new FanTemplate(50, MathF.PI)),
        new("Cogwheel", [28907], BozjaRuleKind.Raidwide, GlobalHint: true),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 17.5f, Territory: 1069);
}
