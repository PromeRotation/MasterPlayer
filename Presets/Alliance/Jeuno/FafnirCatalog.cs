using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class FafnirCatalog
{
    internal static readonly BozjaDefinition Definition = new("A12Fafnir", "朱诺：第一巡行2·法芙尼尔", 0x41E5, 0,
        new(-500f, 0f, 600f), BozjaEncounter.FafnirStartArena,
        [
            new("ArenaChange", [40854], BozjaRuleKind.Artillery),
            new("BalefulBreath", [], BozjaRuleKind.Artillery),
            new("SpikeFlail", [41114], BozjaRuleKind.Aoe, new FanTemplate(80f, 270f * (MathF.PI / 180f))),
            new("DragonBreath", [40814], BozjaRuleKind.Artillery),
            new("DragonBreathArenaChange", [], BozjaRuleKind.Artillery),
            new("Touchdown", [41116], BozjaRuleKind.Artillery),
            new("Darter", [], BozjaRuleKind.Artillery),
            new("PestilentSphere", [40859], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("Venom", [40858], BozjaRuleKind.Aoe, new FanTemplate(30f, 120f * (MathF.PI / 180f))),
            new("DarkMatterBlast", [40854], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SharpSpike", [], BozjaRuleKind.Artillery),
            new("HurricaneWingAOE", [40824, 40825, 40826, 40827, 40829, 40830, 40831, 40832, 40834, 40835, 40836, 40837, 40839, 40840, 40841, 40842], BozjaRuleKind.Artillery),
            new("Whirlwinds", [39873, 39874], BozjaRuleKind.Artillery),
            new("GreatWhirlwindLarge", [39873], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("GreatWhirlwindSmall", [39874], BozjaRuleKind.Aoe, new CircleTemplate(3f)),
            new("HorridRoarPuddle", [40850], BozjaRuleKind.Aoe, new CircleTemplate(4f)),
            new("HorridRoarSpread", [40851], BozjaRuleKind.Spread, new CircleTemplate(8f)),
            new("AbsoluteTerror", [40846], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20f, 70f)),
            new("HurricaneWingRW", [40817], BozjaRuleKind.Artillery),
            new("WingedTerror", [40848], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(25f, 70f)),
            new("ShudderingEarth", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 34.5f, Territory: 1248);
}
