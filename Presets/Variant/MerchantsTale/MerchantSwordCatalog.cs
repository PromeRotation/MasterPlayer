using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class MerchantSwordCatalog
{
    internal static readonly BozjaDefinition Definition = new("V14LoneSwordmaster", "商客奇谭·剑术大师", 0x4B12, 0,
        new(170, 0, -815), new RectangleGeometry(new(170, 0, -815), 0, 40, 40),
        [
            new("DebuffTracker", [], BozjaRuleKind.CastCounter),
            new("LashOfLight", [46614], BozjaRuleKind.Aoe, new FanTemplate(40, MathF.PI / 2), MaxCasts: 2),
            new("WillOfTheUnderworld", [47571], BozjaRuleKind.CastCounter, RayRectangleTemplate.Symmetric(20, 40)),
            new("EarthRendingEight", [46619], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("EarthRendingEightCross", [46620], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40, 4)),
            new("WaitingWounds", [46622], BozjaRuleKind.Aoe, new CircleTemplate(10), MaxCasts: 6),
            new("HeavensConfluence", [46625, 46626, 46627, 46628], BozjaRuleKind.CastCounter),
            new("HeavensConfluenceIcon", [46623, 46624], BozjaRuleKind.CastCounter),
            new("CrusherOfLions", [47994], BozjaRuleKind.CastCounter, new FanTemplate(40, MathF.PI / 2)),
            new("UnyieldingWill", [46630, 46631], BozjaRuleKind.CastCounter),
            new("SteelsbreathRelease", [46632], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SteelsbreathRelease1", [46638], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Concentrativity", [46644], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("ConcentrativityKnockback", [46644], BozjaRuleKind.CastCounter),
            new("ConcentravityMagnetFloor", [46644], BozjaRuleKind.CastCounter),
            new("ConcentrativityRocks", [46635, 46636], BozjaRuleKind.CastCounter),
            new("MawOfTheWolf", [46643], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(80, 80)),
            new("StingOfTheScorpion", [46645], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("PlummetSmall", [46633], BozjaRuleKind.Aoe, new CircleTemplate(3)),
            new("Plummet", [46639], BozjaRuleKind.Aoe, new CircleTemplate(5), MaxCasts: 4),
            new("PlummetBig", [46640], BozjaRuleKind.Aoe, new CircleTemplate(10), MaxCasts: 4),
            new("PlummetProximity", [46641], BozjaRuleKind.Aoe, new CircleTemplate(25)),
            new("WillOfTheUnderworldRocks", [46615], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1315);
}
