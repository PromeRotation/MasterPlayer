using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ForkedMagicExtremeCatalog
{
    internal static readonly GeometryTemplate DarkSurge = new RectangleTemplate(10, 60);
    internal static readonly BozjaDefinition[] Definitions =
    [
        Create("FTME2SwordDancer", "超魔之塔·剑舞者", 0x4D7E, new(600, 0, 704),
        [
            new("SwordDancerAOEs", [49585, 49616, 49622, 48848], BozjaRuleKind.Aoe),
            new("DancingSwordTelegraph", [], BozjaRuleKind.Aoe),
        ]),
        Create("FTME3Necrophobia", "超魔之塔·惧死者", 0x4BE7, new(100, 0, 789),
        [
            new("NecrophobiaAOEs", [47500, 47502, 47490, 47491, 47492, 47521, 47522, 47493], BozjaRuleKind.Aoe),
            new("DarkSurgeTreads", [47500], BozjaRuleKind.Aoe),
        ]),
        Create("FTME4Index", "超魔之塔·Index", 0x4B67, new(0, 0, -628),
        [
            new("IndexAOEs", [48384, 48386, 48389, 48391, 48413, 48414], BozjaRuleKind.Aoe),
        ]),
    ];

    private static BozjaDefinition Create(string key, string name, uint oid, Vector3 center, BozjaRule[] rules)
        => new(key, name, oid, 0, center, new RectangleGeometry(center, 0, 50, 50), rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 25, Territory: 1346);

    internal static GeometryTemplate? Shape(string key, uint action) => (key, action) switch
    {
        ("FTME2SwordDancer", 49585) => new RectangleTemplate(96, 48),
        ("FTME2SwordDancer", 49616) => new RectangleTemplate(6, 30),
        ("FTME2SwordDancer", 49622) => new RectangleTemplate(7, 48),
        ("FTME2SwordDancer", 48848) => new CircleTemplate(20),
        ("FTME3Necrophobia", 47500) => DarkSurge,
        ("FTME3Necrophobia", 47502) => new FanTemplate(30, MathF.PI),
        ("FTME3Necrophobia", 47490) => new CircleTemplate(13),
        ("FTME3Necrophobia", 47491 or 47522) => new DungeonCrossTemplate(45, 7.5f),
        ("FTME3Necrophobia", 47492 or 47493) => new FanTemplate(60, 45f * (MathF.PI / 180)),
        ("FTME3Necrophobia", 47521) => new CircleTemplate(18),
        ("FTME4Index", 48384) => new CircleTemplate(15),
        ("FTME4Index", 48386) => new CircleTemplate(11),
        ("FTME4Index", 48389 or 48391) => new FanTemplate(30, 60f * (MathF.PI / 180)),
        ("FTME4Index", 48413) => new CircleTemplate(10),
        ("FTME4Index", 48414) => new DonutTemplate(0, 15),
        ("FTME1TwoHeadedAevis", _) => ForkedAevisCatalog.Shape(action),
        _ => null,
    };
}
