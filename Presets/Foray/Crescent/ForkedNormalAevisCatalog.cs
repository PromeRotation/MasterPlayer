using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ForkedNormalAevisCatalog
{
    internal static readonly BozjaDefinition Definition = new("FTMN1TwoHeadedAevis", "魔之塔·双头魔鸟",
        0x4C11, 0, new(-900, 0, 700), new RectangleGeometry(new(-900, 0, 700), 0, 40, 40),
    [
        new("TwoHeadedAevisAOEs", [47617,50697,50698,50658,47706,47707,49720,50703,50704,50705,47660], BozjaRuleKind.Aoe),
        new("OrbExplosions", [50697,50698,47735], BozjaRuleKind.Aoe),
        new("StormsBreathKnockback", [48243], BozjaRuleKind.AllianceKnockback),
        new("TimedCurseKnockback", [], BozjaRuleKind.AllianceKnockback),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1346);

    internal static bool LocationTargeted(uint action)
        => action is 47617 or 50697 or 50698 or 50658 or 50703 or 50704 or 50705;

    internal static GeometryTemplate? Shape(uint action) => action switch
    {
        47617 => new CircleTemplate(18),
        50697 or 50698 or 47706 or 47707 => new CircleTemplate(15),
        50658 => RayRectangleTemplate.Symmetric(10, 40),
        49720 => new RectangleTemplate(5, 60),
        50703 or 50704 or 50705 => new CircleTemplate(5),
        47660 => new DonutTemplate(5, 60),
        _ => null,
    };
}
