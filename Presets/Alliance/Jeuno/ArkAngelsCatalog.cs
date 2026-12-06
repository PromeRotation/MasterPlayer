using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ArkAngelsCatalog
{
    internal static readonly BozjaDefinition Definition = new("A13ArkAngels", "朱诺：第一巡行3·方舟天使", 0x4685, 0,
        new(865f, 0f, -820f), BozjaEncounter.ArkAngelsStartArena,
        [
            new("DecisiveBattle", [], BozjaRuleKind.Artillery),
            new("ArenaChange", [41078], BozjaRuleKind.Artillery),
            new("Cloudsplitter", [41079], BozjaRuleKind.Artillery),
            new("TachiYukikaze", [41081], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5f, 50f)),
            new("TachiGekko", [41082], BozjaRuleKind.CastGaze),
            new("TachiKasha", [41083], BozjaRuleKind.Aoe, new CircleTemplate(20f)),
            new("ConcertedDissolution", [41084], BozjaRuleKind.Artillery),
            new("LightsChain", [41085], BozjaRuleKind.Artillery),
            new("Meteor", [41098], BozjaRuleKind.Interrupt, Hint: "Interrupt!"),
            new("Utsusemi", [], BozjaRuleKind.Artillery),
            new("HavokSpiral", [41070], BozjaRuleKind.Artillery),
            new("SpiralFinish", [41069], BozjaRuleKind.Artillery),
            new("Dragonfall", [], BozjaRuleKind.Artillery),
            new("Guillotine", [41063], BozjaRuleKind.Artillery),
            new("DominionSlash", [], BozjaRuleKind.Artillery),
            new("CrossReaver", [41092], BozjaRuleKind.Artillery),
            new("Rampage", [41073, 41074], BozjaRuleKind.Artillery),
            new("Raiton", [41109], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("ArroganceIncarnate", [41095], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 34.5f, Territory: 1248);
}
