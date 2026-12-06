using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class Ad01SwordCatalog
{
    internal static readonly BozjaDefinition Definition = new("Ad013LoneSwordmaster", "深读商客奇谭·剑术大师", 0x4B17, 0,
        new(170, 0, -815), new RectangleGeometry(new(170, 0, -815), 0, 40, 40),
        [
            new("DebuffTracker", [], BozjaRuleKind.CastCounter),
            new("SteelsbreathRelease", [48136, 46681], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("MaleficPortent", [46653], BozjaRuleKind.CastCounter),
            new("LashOfLight", [46655], BozjaRuleKind.Aoe, new FanTemplate(40, MathF.PI / 2), MaxCasts: 2),
            new("UnyieldingWill", [46656], BozjaRuleKind.CastCounter),
            new("HeavensConfluence", [46662, 46663, 46664, 46665], BozjaRuleKind.CastCounter),
            new("NearFarFromHeaven", [47562, 47563, 47564, 47565, 46658, 46659, 46660, 46661], BozjaRuleKind.CastCounter),
            new("WolfsCrossing", [46669], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40, 4)),
            new("EchoingHush", [46747, 46667], BozjaRuleKind.Aoe, new CircleTemplate(8), GroupedFinish: true),
            new("EchoingHushPuddle", [], BozjaRuleKind.CastCounter),
            new("EchoingEight", [46671], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40, 4)),
            new("StingOfTheScorpion", [46646], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("MaleficAlignment", [46673], BozjaRuleKind.CastCounter, new FanTemplate(40, MathF.PI / 2)),
            new("WillOfTheUnderworld", [47762], BozjaRuleKind.CastCounter, RayRectangleTemplate.Symmetric(20, 40)),
            new("WillOfTheUnderworld1", [46683], BozjaRuleKind.CastCounter, RayRectangleTemplate.Symmetric(10, 40)),
            new("WaitingWounds", [46676], BozjaRuleKind.Aoe, new CircleTemplate(10), MaxCasts: 6),
            new("SilentEight", [46678], BozjaRuleKind.CastCounter),
            new("SteelsbreathReleaseArena", [], BozjaRuleKind.CastCounter),
            new("ChainTether", [], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: Ad01PariCatalog.TerritoryId);
}
