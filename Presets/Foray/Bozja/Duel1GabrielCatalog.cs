using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class Duel1GabrielCatalog
{
    private static readonly Vector3 Center = DungeonEncounter.QuantizedDungeonPosition(new(631f, 0f, 687f));

    internal static readonly BozjaDefinition Definition = new("Duel1Gabriel", "新型飞行型魔导装甲——加百列", 0x2DB7, 4,
        Center, new CircleGeometry(Center, 15f),
        [
            new("MagitekCannonVoidzone", [20109, 20110], BozjaRuleKind.Artillery),
            new("MagitekMissile", [], BozjaRuleKind.Pheromones, new BozjaCapsuleTemplate(1.3f, 5f), EnemyOid: 0x2DB8),
            new("MagitekCannonChase", [20109, 20110], BozjaRuleKind.Artillery, new CircleTemplate(3f)),
            new("DynamicSensoryJammer", [], BozjaRuleKind.Artillery),
            new("MissileLauncher", [20115], BozjaRuleKind.Aoe, new CircleTemplate(4f)),
            new("EnhancedMobility", [20111, 21480], BozjaRuleKind.Artillery),
            new("Burst", [21480], BozjaRuleKind.Tower, new CircleTemplate(4f)),
            new("EnhancedMobilityWeakpoint", [20111], BozjaRuleKind.Artillery),
            new("EnhancedMobilityFullyAnalyzedHint", [20111], BozjaRuleKind.CastHint, Hint: "Use manawall or tank invuln to survive!"),
            new("InfraredHomingMissileBait", [21398], BozjaRuleKind.Artillery),
            new("InfraredHomingMissile", [21398], BozjaRuleKind.Aoe, new CircleTemplate(15f)),
        ], PullRadius: 15f, SampleRadius: 15f, Territory: BozjaCatalog.TERRITORY);
}
