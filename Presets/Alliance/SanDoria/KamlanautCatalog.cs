using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class KamlanautCatalog
{
    private static readonly BozjaRule[] BuiltRules = BuildRules();

    internal static readonly BozjaDefinition Definition = new("A23Kamlanaut", "桑多利亚：第二巡行3·卡姆拉纳特", 0x48F8, 0,
        new(-200, 0, 150), BozjaEncounter.KamlanautP1Arena,
        BuiltRules, PullRadius: float.PositiveInfinity, SampleRadius: 29.5f, Territory: 1304);

    private static BozjaRule[] BuildRules() =>
    [
        new("ArenaChanges", [45065], BozjaRuleKind.Artillery),
        new("ElementalBladeWide", [44200, 44201, 44197, 44198, 44199, 44202], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20f, 80f), RiskyWithSecondsLeft: 6d),
        new("ElementalBladeNarrow", [44194, 44195, 44191, 44192, 44193, 44196], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5f, 80f), RiskyWithSecondsLeft: 6d),
        new("ElementalResonance", [44216], BozjaRuleKind.Aoe, new CircleTemplate(18f), RiskyWithSecondsLeft: 6d),
        new("SublimeElementsWide", [44188, 44189, 44185, 44186, 44187, 44190], BozjaRuleKind.Aoe, new FanTemplate(40f, 100f * (MathF.PI / 180f)), RiskyWithSecondsLeft: 6d),
        new("SublimeElementsNarrow", [44182, 44183, 44179, 44180, 44181, 44184], BozjaRuleKind.Aoe, new FanTemplate(40f, 20f * (MathF.PI / 180f)), RiskyWithSecondsLeft: 6d),
        new("EmpyrealBanishIII", [44223], BozjaRuleKind.Spread, new CircleTemplate(5f)),
        new("EmpyrealBanishIV", [44224], BozjaRuleKind.Stack, new CircleTemplate(5f), MinStackSize: 24, MaxStackSize: 24),
        new("LightBladeIllumedEstoc", [44218, 44203], BozjaRuleKind.Artillery),
        new("ShieldBash", [44222], BozjaRuleKind.Artillery),
        new("SublimeEstoc", [44204], BozjaRuleKind.Artillery),
        new("GreatWheelCircle", [44205, 44206, 44207, 44208], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
        new("GreatWheelCone", [44209], BozjaRuleKind.Aoe, new FanTemplate(80f, 180f * (MathF.PI / 180f))),
        new("TranscendentUnion", [44212], BozjaRuleKind.Artillery),
        new("EnspiritedSwordplayShockwave", [44221, 44211], BozjaRuleKind.Raidwide, GlobalHint: true),
        new("PrincelyBlow", [], BozjaRuleKind.Artillery),
        new("PrincelyBlowKB", [], BozjaRuleKind.Artillery),
    ];
}
