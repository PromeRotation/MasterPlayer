using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class Duel6LyonCatalog
{
    private static readonly Vector3 Center = new(50f, 0f, -410f);

    internal static readonly BozjaDefinition Definition = new("Duel6Lyon", "战栗的百兽之王——兽王莱昂", 0x31C1, 31,
        Center, new CircleGeometry(Center, 20f),
        [
            new("OnFire", [23864], BozjaRuleKind.Artillery),
            new("WildfiresFury", [23865], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("HeavenAndEarth", [23855, 24554, 23857], BozjaRuleKind.Artillery),
            new("CagedHeartOfNature", [23837], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("HeartOfNatureConcentric", [23845, 23846, 23847], BozjaRuleKind.Artillery),
            new("TasteOfBloodAndDuelOrDie", [23843, 23836], BozjaRuleKind.Artillery),
            new("FlamesMeet", [23854], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40f, 7f), MaxDangerColor: 1, MaxCasts: 2),
            new("WindsPeak", [23850], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("WindsPeakKB", [23850], BozjaRuleKind.Artillery),
            new("SplittingRage", [23863], BozjaRuleKind.Artillery),
            new("NaturesBlood", [23848], BozjaRuleKind.Artillery),
            new("MoveMountains", [23861], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6f, 40f)),
            new("WildfireCrucible", [23836], BozjaRuleKind.TimedCastHint, Hint: "Enrage!"),
        ], PullRadius: 20f, SampleRadius: 20f, Territory: BozjaCatalog.ZADNOR_TERRITORY);
}
