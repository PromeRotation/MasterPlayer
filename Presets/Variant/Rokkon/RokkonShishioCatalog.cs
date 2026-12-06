using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class RokkonShishioCatalog
{
    internal const string KEY = "V24" + "Shishio";
    internal static readonly BozjaDefinition Definition = new(KEY, "六根山·狮子王", 0x3F40, 0,
        new(-40, 0, -300), new RectangleGeometry(new(-40, 0, -300), 0, 40, 40),
        [
            new("ArenaChange", [33751], BozjaRuleKind.CastCounter),
            new("ThunderVortex", [33780], BozjaRuleKind.Aoe, new DonutTemplate(8, 30)),
            new("Rush", [33774], BozjaRuleKind.Charge, RayRectangleTemplate.Symmetric(8, 0)),
            new("Vasoconstrictor", [33775], BozjaRuleKind.Aoe, new CircleTemplate(5)),
            new("FocusedTremorYokiUzu", [33772], BozjaRuleKind.CastCounter),
            new("RightLeftSwipe", [33776, 33777], BozjaRuleKind.Aoe, new FanTemplate(40, MathF.PI), GroupedFinish: true),
            new("Reisho1", [34604], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("Reisho2", [34604, 33778, 33780], BozjaRuleKind.CastCounter),
            new("UnsagelySpinYokiThunderOneTwoThreefold", [33773, 33771, 33762, 34809, 34811],
                BozjaRuleKind.Aoe, new CircleTemplate(6), GroupedFinish: true),
            new("NoblePursuit", [33766], BozjaRuleKind.Charge, RayRectangleTemplate.Symmetric(12, 0)),
            new("Levinburst", [33767], BozjaRuleKind.CastCounter),
            new("Enkyo", [33781], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("OnceTwiceThriceRokujo", [33757, 34725, 34732], BozjaRuleKind.Aoe,
                RayRectangleTemplate.Symmetric(14, 60), GroupedFinish: true, MaxDangerColor: 1),
            new("SplittingCry", [33782], BozjaRuleKind.SeekerIconBait, RayRectangleTemplate.Symmetric(14, 60)),
            new("CloudToCloud1", [33763], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(2, 100), MaxDangerColor: 6),
            new("CloudToCloud2", [33764], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 100), MaxDangerColor: 4),
            new("CloudToCloud3", [33765], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(12, 100), MaxDangerColor: 2),
            new("Rokujo", [33757, 34725, 34726, 33758, 33759, 33760, 33754], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1137);
}
