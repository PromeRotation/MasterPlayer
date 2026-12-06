using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CriterionTrashCatalog
{
    internal static readonly BozjaDefinition[] Definitions =
    [
        ASS1(false), ASS1(true), ASS2(false), ASS2(true), AMR2(false), AMR2(true),
        .. CriterionRokkonFirstCatalog.Definitions,
    ];

    internal static uint[] Trash(string key) => key switch
    {
        "C010NTrash1" => [0x3AD6, 0x3AD2, 0x3AD3, 0x3AD1, 0x3AD5, 0x3AD4],
        "C010STrash1" => [0x3ADF, 0x3ADB, 0x3ADC, 0x3ADA, 0x3ADE, 0x3ADD],
        "C010NTrash2" => [0x3AD7, 0x3AD8],
        // The source deliberately remains the oracle, including its NArmor entry.
        "C010STrash2" => [0x3AD8, 0x3AE1],
        "C020NTrash1" => CriterionRokkonFirstCatalog.Trash(false),
        "C020STrash1" => CriterionRokkonFirstCatalog.Trash(true),
        "C020NTrash2" => [0x3F98, 0x3F99, 0x3FA1],
        "C020STrash2" => [0x3F9E, 0x3F9F, 0x3FA3],
        _ => [],
    };

    internal static uint Cfc(string key) => key switch
    {
        "C010NTrash1" or "C010NTrash2" => 878,
        "C010STrash1" or "C010STrash2" => 879,
        "C020NTrash1" or "C020NTrash2" => 946,
        "C020STrash1" or "C020STrash2" => 947,
        _ => 0,
    };

    private static BozjaDefinition ASS1(bool savage)
    {
        var prefix = savage ? "S" : "N";
        var offset = savage ? 24u : 0u;
        BozjaRule Aoe(string name, uint action, GeometryTemplate shape)
            => new(prefix + name, [action + offset], BozjaRuleKind.Aoe, shape);
        return Create("C010" + prefix + "Trash1", savage ? "零式异闻希拉狄哈水道·第一组杂兵" : "异闻希拉狄哈水道·第一组杂兵",
            savage ? 0x3ADCu : 0x3AD3u, savage ? 1076u : 1075u, CriterionTrashArenas.ASS1(0),
            CriterionTrashArenas.ASS1Radius,
        [
            Aoe("AtropineSpore", 31072, new DonutTemplate(10, 40)),
            new(prefix + "FrondAffront", [31073 + offset], BozjaRuleKind.CastGaze),
            new(prefix + "Deracinator", [31074 + offset], BozjaRuleKind.Tankbuster, GlobalHint: true),
            Aoe("ArborealStorm", 31063, new CircleTemplate(12)),
            Aoe("AcornBomb", 31064, new CircleTemplate(6)),
            Aoe("GelidGale", 31065, new CircleTemplate(6)),
            Aoe("Uproot", 31066, new CircleTemplate(6)),
            Aoe("RightSweep", 31075, new FanTemplate(30, 2 * (105f * (MathF.PI / 180f)))),
            Aoe("LeftSweep", 31076, new FanTemplate(30, 2 * (105f * (MathF.PI / 180f)))),
            Aoe("CreepingIvy", 31077, new FanTemplate(10, 2 * (45f * (MathF.PI / 180f)))),
            Aoe("HoneyedLeft", 31067, new FanTemplate(30, MathF.PI)),
            Aoe("HoneyedRight", 31068, new FanTemplate(30, MathF.PI)),
            Aoe("HoneyedFront", 31069, new FanTemplate(30, 2 * (60f * (MathF.PI / 180f)))),
            Aoe("BloodyCaress", 31071, new FanTemplate(12, 2 * (60f * (MathF.PI / 180f)))),
        ]);
    }

    private static BozjaDefinition ASS2(bool savage)
    {
        var prefix = savage ? "S" : "N";
        var offset = savage ? 24u : 0u;
        return Create("C010" + prefix + "Trash2", savage ? "零式异闻希拉狄哈水道·第二组杂兵" : "异闻希拉狄哈水道·第二组杂兵",
            savage ? 0x3AE0u : 0x3AD7u, savage ? 1076u : 1075u, CriterionTrashArenas.ASS2(0),
            CriterionTrashArenas.ASS2Radius,
        [
            new(prefix + "DominionSlash", [31082 + offset], BozjaRuleKind.Aoe, new FanTemplate(12, MathF.PI / 2)),
            new(prefix + "InfernalWeight", [31083 + offset], BozjaRuleKind.Raidwide, Hint: "Raidwide with slow", GlobalHint: true),
            new(prefix + "HellsNebula", [31084 + offset], BozjaRuleKind.CastHint, Hint: "Reduce hp to 1"),
            new(prefix + "BlightedGloom", [31078 + offset], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new(prefix + "KingsWill", [31080 + offset], BozjaRuleKind.CastHint, Hint: "Damage increase buff"),
            new(prefix + "InfernalPain", [31081 + offset], BozjaRuleKind.Raidwide, GlobalHint: true),
        ]);
    }

    private static BozjaDefinition AMR2(bool savage)
    {
        var prefix = savage ? "S" : "N";
        var offset = savage ? 18u : 0u;
        return Create("C020" + prefix + "Trash2", savage ? "零式异闻六根山·第二组杂兵" : "异闻六根山·第二组杂兵",
            savage ? 0x3F9Fu : 0x3F99u, savage ? 1156u : 1155u,
            new RectangleGeometry(new(300, 0, 0), 0, 39, 79), 39.5f,
        [
            new("BladeOfTheTengu", [34396, 34397, 34398, 34414, 34415, 34416, 34399, 34417],
                BozjaRuleKind.Artillery, new FanTemplate(50, MathF.PI / 2)),
            new(prefix + "WrathOfTheTengu", [34400 + offset], BozjaRuleKind.Raidwide, Hint: "Raidwide with bleed", GlobalHint: true),
            new(prefix + "GazeOfTheTengu", [34401 + offset], BozjaRuleKind.CastGaze),
            new(prefix + "Issen", [34402 + offset], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new(prefix + "Huton", [34403 + offset], BozjaRuleKind.Tankbuster, Hint: "Cast speed buff", GlobalHint: true),
            new(prefix + "JujiShuriken", [34404 + offset], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(3, 40)),
            new(prefix + "JujiShurikenFast", [savage ? 34430u : 34429u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(3, 40)),
            new(prefix + "MountainBreeze", [savage ? 34442u : 34439u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8, 40)),
        ]);
    }

    private static BozjaDefinition Create(string key, string name, uint oid, uint territory,
        IGeometryShape arena, float radius, BozjaRule[] rules)
        => new(key, name, oid, 0, arena.Position, arena, rules, PullRadius: float.PositiveInfinity,
            SampleRadius: radius, Territory: territory);
}
