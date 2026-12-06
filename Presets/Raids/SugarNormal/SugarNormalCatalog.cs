using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class SugarNormalCatalog
{
    internal static readonly BozjaDefinition Definition = new("SugarNormal", "中量级2·狂热糖潮", 0x4799, 0,
        SugarNormalArena.DefaultCenter, SugarNormalArena.Default,
        [
            new("ArenaChanges", [42588, 42590], BozjaRuleKind.Artillery),
            new("SingleDoubleStyle", [42581, 42583, 42585], BozjaRuleKind.Artillery),
            new("MousseMural", [42607], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SprayPain", [42603], BozjaRuleKind.Aoe, new CircleTemplate(10), MaxCasts: 10, MaxDangerColor: 5),
            new("WarmBomb", [42609], BozjaRuleKind.Artillery),
            new("CoolBomb", [42610], BozjaRuleKind.Artillery),
            new("PuddingParty", [], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8, MaxStackSize: 8),
            new("MousseTouchUp", [42613], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("LightningBolt", [42597], BozjaRuleKind.Aoe, new CircleTemplate(4)),
            new("TasteOfFire", [42588], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 4, MaxStackSize: 4),
            new("TasteOfThunder", [42590], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("Quicksand", [], BozjaRuleKind.Artillery),
            new("Highlightning", [42599], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1258);
}
