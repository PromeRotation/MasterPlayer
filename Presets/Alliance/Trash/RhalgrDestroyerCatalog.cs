using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class RhalgrDestroyerCatalog
{
    internal static readonly BozjaDefinition Definition = new("A12Rhalgr", "拉尔戈", 0x38D6, 0,
        RhalgrDestroyerArena.Normal(0).Position, RhalgrDestroyerArena.Normal(0),
        [
            new("DestructiveBolt", [28852], BozjaRuleKind.CircleBait, new CircleTemplate(3)),
            new("HandOfTheDestroyer", [28847, 28848], BozjaRuleKind.Artillery),
            new("BrokenWorld", [28854], BozjaRuleKind.Aoe, new CircleTemplate(30)),
            new("BrokenShards", [29147, 29152, 29149], BozjaRuleKind.Artillery),
            new("LightningStorm", [28858], BozjaRuleKind.Spread, new CircleTemplate(5)),
            new("RhalgrBeaconAOE", [29460], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("RhalgrBeaconKnockback", [28856], BozjaRuleKind.Artillery),
            new("RhalgrBeaconShock", [28851], BozjaRuleKind.Artillery),
            new("BronzeLightning", [28857], BozjaRuleKind.Aoe, new FanTemplate(50, 45f * (MathF.PI / 180f)), MaxCasts: 4),
            new("StrikingMeteor", [28859], BozjaRuleKind.Aoe, new CircleTemplate(6)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: RhalgrDestroyerArena.NormalRadius, Territory: 1054);
}
