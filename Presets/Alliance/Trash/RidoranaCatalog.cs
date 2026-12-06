using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class RidoranaCatalog
{
    internal static readonly BozjaDefinition[] Definitions =
    [
        Create("A21Famfrit", "暗黑之云法姆弗里特", 0x225A, new CircleGeometry(new(-200, 0, 66.5f), 30),
        [
            new("Tsunami9", [11344], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 15, KnockbackStopAtWall: true),
            new("Materialize", [11347], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("DarkRain2", [11334], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("DarkeningDeluge", [11350], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("WaterIV", [11325], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("TidePod", [11326], BozjaRuleKind.Tankbuster, GlobalHint: true),
        ]),
        Create("A22Belias", "魔人贝利亚斯", 0x22A4, new RectangleGeometry(new(-200, 0, -541), 0, 60, 60),
        [
            new("TimeEruption", [11487, 11488], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20, 20),
                GroupedFinish: true, ExpectedNumCasters: 9),
            new("TimeBomb2", [11495], BozjaRuleKind.Aoe, new FanTemplate(60, MathF.PI / 2)),
            new("Eruption", [11485], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("FireIV", [11484], BozjaRuleKind.Raidwide, GlobalHint: true),
        ]),
        Create("A24Yiazmat", "鬼龙雅兹玛特", 0x2253, new CircleGeometry(new(800, 0, -400), 30),
        [
            new("RakeTB", [11302], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("RakeSpread", [11598], BozjaRuleKind.Spread, new CircleTemplate(5)),
            new("RakeAOE", [11826], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("RakeLoc1", [11324], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("RakeLoc2", [11599], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("StoneBreath", [11305], BozjaRuleKind.Aoe, new FanTemplate(60, MathF.PI / 4)),
            new("DustStorm2", [11318], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("WhiteBreath", [11313], BozjaRuleKind.Aoe, new DonutTemplate(10, 60)),
            new("AncientAero", [11320], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 40)),
            new("Karma", [9842], BozjaRuleKind.Aoe, new FanTemplate(30, MathF.PI / 2)),
            new("UnholyDarkness", [9843], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("SolarStorm1", [11308], BozjaRuleKind.Raidwide, GlobalHint: true),
        ]),
        Construct7Catalog.Definition,
    ];

    private static BozjaDefinition Create(string key, string name, uint oid, IGeometryShape arena, BozjaRule[] rules)
        => new(key, name, oid, 0, arena.Position, arena, rules, PullRadius: float.PositiveInfinity,
            SampleRadius: 30, Territory: 776);
}
