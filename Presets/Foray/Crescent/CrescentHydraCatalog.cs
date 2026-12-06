using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentHydraCatalog
{
    internal static readonly BozjaDefinition Definition = new("CE208AwakenedHydra", "苏醒的多头龙——魔许德拉", 0x4BC5, 62,
        new(-82, 0, 485), new CircleGeometry(new(-82, 0, 485), 20),
    [
        new("HydraAOEs", [0xB851, 0xB852, 0xB853, 0xB854, 0xB855, 0xB856, 0xB858, 0xB85A, 0xB85B, 0xB85C,
            0xB85F, 0xB860, 0xB861, 0xB862, 0xB863], BozjaRuleKind.Artillery),
        new("MultipleBreathsSequence", [0xB86C, 0xB86D, 0xC5F1, 0xC5F2, 0xC5F3], BozjaRuleKind.Artillery),
        new("ToxinPools", [0xB851, 0xB859], BozjaRuleKind.Artillery),
        new("BlindingFlash", [0xB857], BozjaRuleKind.CastGaze),
        new("QuintetRoar", [0xB869], BozjaRuleKind.Raidwide, GlobalHint: true),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1346);

    internal static GeometryTemplate? ShapeFor(uint action) => action switch
    {
        >= 0xB851 and <= 0xB855 => new CircleTemplate(6),
        0xB856 => RayRectangleTemplate.Symmetric(4, 70),
        0xB858 => new FanTemplate(40, 2f * (10f * (MathF.PI / 180f))),
        0xB85A => new CircleTemplate(10),
        0xB85B => new DonutTemplate(10, 20),
        0xB85C => new DonutTemplate(20, 30),
        >= 0xB85F and <= 0xB863 => new CircleTemplate(8),
        _ => null,
    };
    internal static bool LocationTargeted(uint action)
        => action is >= 0xB851 and <= 0xB855 or >= 0xB85F and <= 0xB863;
}
