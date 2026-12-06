using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ForkedNormalSwordCatalog
{
    internal static readonly BozjaDefinition Definition = new("FTMN2SwordDancer", "魔之塔·剑舞者", 0x4D76, 0,
        new(600, 0, 704), new CircleGeometry(new(600, 0, 704), 23.7f),
    [
        new("CycloswordsPreview", [49586,49589,49590,49592,49593], BozjaRuleKind.CastCounter),
        new("ThrownSwords", [50525,50526], BozjaRuleKind.CastCounter),
        new("SwordStorm", [49617], BozjaRuleKind.Raidwide, Hint: "剑技风暴：全屏伤害", GlobalHint: true),
        new("MartialMystique", [49585], BozjaRuleKind.CastCounter, RayRectangleTemplate.Symmetric(96,48)),
        new("SpinRing", [49589,49590], BozjaRuleKind.CastCounter, new DonutTemplate(15,60)),
        new("SpinOut", [49592], BozjaRuleKind.CastCounter, new CircleTemplate(15)),
        new("SpinOutFar", [49593], BozjaRuleKind.CastCounter, new CircleTemplate(20)),
        new("SwordDance", [49609,49614], BozjaRuleKind.CastCounter),
        new("Pierce", [49595], BozjaRuleKind.CastCounter, new CircleTemplate(5)),
        new("Swordspear", [49599,49596,49597], BozjaRuleKind.CastCounter),
        new("Rush", [49616], BozjaRuleKind.CastCounter, RayRectangleTemplate.Symmetric(6,30), MaxCasts: 8),
        new("Turn", [49563,49565,49566,49568,49569,49571,49572,49574], BozjaRuleKind.CastCounter),
        new("CenterGoal", [], BozjaRuleKind.CastCounter),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 23.7f, Territory: 1346);
}
