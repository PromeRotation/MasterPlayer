using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class AzeymaCatalog
{
    internal static readonly BozjaDefinition Definition = new("A13Azeyma", "阿泽玛", 0x38D1, 0,
        AzeymaArenas.Normal(0).Position, AzeymaArenas.Normal(0),
        [
            new("ArenaChanges", [], BozjaRuleKind.Artillery),
            new("WardensWarmth", [28831], BozjaRuleKind.CircleBait, new CircleTemplate(6)),
            new("SolarWingsL", [28802], BozjaRuleKind.Aoe, new FanTemplate(30, 150f * (MathF.PI / 180f))),
            new("SolarWingsR", [28803], BozjaRuleKind.Aoe, new FanTemplate(30, 150f * (MathF.PI / 180f))),
            new("SolarFlair", [29461, 28804], BozjaRuleKind.Artillery),
            new("RadiantFlourish", [29374, 28820, 28818], BozjaRuleKind.Artillery),
            new("SolarFans", [29374], BozjaRuleKind.Charge, RayRectangleTemplate.Symmetric(10, 0)),
            new("RadiantRhythm", [28814, 28819, 28817], BozjaRuleKind.Artillery),
            new("FleetingSpark", [28828], BozjaRuleKind.Aoe, new FanTemplate(60, 270f * (MathF.PI / 180f))),
            new("SolarFold", [29166], BozjaRuleKind.Aoe, new DungeonCrossTemplate(30, 5)),
            new("DancingFlame", [28810, 28811], BozjaRuleKind.Artillery),
            new("WildfireWard", [28827], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 15, KnockbackSide: -1),
            new("Sunbeam", [28823], BozjaRuleKind.Aoe, new CircleTemplate(9), MaxCasts: 14),
            new("SublimeSunset", [28825], BozjaRuleKind.Aoe, new CircleTemplate(40)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: AzeymaArenas.NormalRadius, Territory: 1054);
}
