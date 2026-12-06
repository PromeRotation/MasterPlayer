using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class SliceCatalog
{
    internal static readonly Vector3 Center = new(70.5f, 0, -36);
    // Resolved source contour, including its clipping precision; never a circle.
    internal static readonly Vector2[] Contour =
    [
        new(3.3589325f, -14.716461f),
        new(6.5494385f, -13.600052f),
        new(9.41153f, -11.801685f),
        new(11.8016815f, -9.41153f),
        new(13.600052f, -6.5494423f),
        new(14.716461f, -3.3589363f),
        new(15.094917f, 0f),
        new(14.716461f, 3.3589363f),
        new(13.600052f, 6.5494404f),
        new(11.8016815f, 9.41153f),
        new(9.41153f, 11.801683f),
        new(6.5494385f, 13.600052f),
        new(3.3589325f, 14.716459f),
        new(0f, 15.094921f),
        new(-3.3589325f, 14.716459f),
        new(-6.5494423f, 13.600052f),
        new(-9.41153f, 11.801683f),
        new(-11.8016815f, 9.411533f),
        new(-13.600052f, 6.5494423f),
        new(-14.716461f, 3.3589363f),
        new(-15.094921f, 0f),
        new(-14.716461f, -3.3589363f),
        new(-13.600052f, -6.5494423f),
        new(-11.801685f, -9.411526f),
        new(-9.41153f, -11.8016815f),
        new(-6.5494423f, -13.600052f),
        new(-3.3589325f, -14.716461f),
        new(0f, -15.094921f),
    ];
    internal static readonly BozjaDefinition Definition = new("TheSliceIsRight", "必中一闪快刀斩魔",
        0x25AB, 0, Center, new AllianceArenaGeometry(Center, Contour),
    [
        new("BambooSplits", [18327, 18333, 18334], BozjaRuleKind.Aoe, new CircleTemplate(3)),
        new("DaigoroGilJump", [18335, 18336], BozjaRuleKind.Charge,
            RayRectangleTemplate.Symmetric(7, 5), GroupedFinish: true),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 15.094921f, Territory: 144);
}
