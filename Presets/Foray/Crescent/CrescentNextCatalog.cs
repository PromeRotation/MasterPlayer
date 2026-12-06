using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentNextCatalog
{
    internal static readonly BozjaDefinition[] Definitions =
    [
        new("CE113ScourgeOfMind", "脑髓爱好者——夺心魔", 0x46B5, 33,
            CrescentNextArena.Center, CrescentNextArena.Bounds,
        [
            new("WallopNarrow", [41314, 41256], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 60), GroupedFinish: true),
            new("WallopWide", [41257], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20, 60)),
            new("SurpriseAttack", [41254], BozjaRuleKind.Charge, RayRectangleTemplate.Symmetric(6, 1)),
            new("DarkII", [41170], BozjaRuleKind.Aoe, new FanTemplate(65, 2f * (45f * (MathF.PI / 180f)))),
            new("MindBlast", [41166], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("ArcaneBlast", [41174], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("VoidThunderIII", [41172], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("FireIceTrap", [41254, 41250, 41251], BozjaRuleKind.Artillery),
        ], PullRadius: 30, SampleRadius: CrescentNextArena.Radius, Territory: 1252),
        Circle("CE114OnTheHunt", "双足狮人——跃立狮", 0x46DC, 42,
            DungeonEncounter.QuantizedDungeonPosition(new(636, 0, -54)), 26, 1252,
        [
            new("Shockwave", [41412, 41414], BozjaRuleKind.Artillery, Hint: "Raidwide x3"),
            new("FearsomeGlint", [41411], BozjaRuleKind.Aoe, new FanTemplate(60, 2f * (45f * (MathF.PI / 180f)))),
            new("FallingRock", [41410], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("Decompress", [41407], BozjaRuleKind.Aoe, new CircleTemplate(12)),
            new("AetherialRay", [41402], BozjaRuleKind.Artillery),
            new("BrightPulse", [41403], BozjaRuleKind.Artillery),
        ]),
        Circle("CE201FamiliarTactics", "求道的人造人——神木巨人", 0x4BD9, 58, new(-390, 0, 700), 30, 1346,
        [
            new("FamiliarRaidwides", [47528, 47544], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("BatteringArms", [47529], BozjaRuleKind.DelayedTankbuster),
            new("UnbowedSpirit", [47531, 47534, 47535, 47537, 47538, 47539, 47540], BozjaRuleKind.Artillery),
            new("BladePatterns", [47534, 47535, 47537, 47538, 47540, 47543], BozjaRuleKind.Artillery),
            new("SpinningSweep", [47541], BozjaRuleKind.Aoe, new FanTemplate(40, 2f * (60f * (MathF.PI / 180f)))),
        ]),
        Circle("CE204AlabasterGuardian", "纯白守护者——雪石膏之剑", 0x4BBE, 51, new(-519, 0, -641), 20, 1346,
        [
            new("AlabasterAOEs", [0xB835, 0xB836, 0xB83B, 0xB842, 0xB83C, 0xB83D], BozjaRuleKind.Artillery),
            new("AlabasterSlashes", [0xB83E, 0xB83F, 0xB840, 0xB841], BozjaRuleKind.Artillery),
            new("AlabasterRaidwides", [0xBA8D, 0xB843], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("AlabasterAdds", [], BozjaRuleKind.Artillery, EnemyOid: 0x4BBF),
        ]),
        new("CE209WhatGoesAround", "天道好轮回——魔亡灵法师", 0x4BC1, 57, new(224, 0, -860),
            new RectangleGeometry(new(224, 0, -860), 0, 39.4f, 39.4f),
        [
            new("WhatGoesAroundAOEs", [0xB847, 0xB848, 0xB84A, 0xB84C, 0xB84D], BozjaRuleKind.Artillery),
            new("DarkIV", [0xB84E], BozjaRuleKind.Raidwide, GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.7f, Territory: 1346),
    ];

    private static BozjaDefinition Circle(string key, string name, uint oid, uint eventId,
        Vector3 center, float radius, uint territory, BozjaRule[] rules)
        => new(key, name, oid, eventId, center, new CircleGeometry(center, radius), rules,
            PullRadius: territory == 1252 ? 30 : float.PositiveInfinity, SampleRadius: radius, Territory: territory);

    internal static GeometryTemplate? ValidatedShape(uint action) => action switch
    {
        0xB835 or 0xB836 => homage,
        0xB83B or 0xB842 => line,
        0xB83C => stone,
        0xB83D => tornado,
        0xB847 => spiritCircle,
        0xB848 => spiritCross,
        0xB84A => grudge,
        0xB84C => current,
        0xB84D => gloom,
        _ => null,
    };
    private static readonly GeometryTemplate homage = new FanTemplate(40, 2f * (45f * (MathF.PI / 180f)));
    private static readonly GeometryTemplate line = new RectangleTemplate(10, 100);
    private static readonly GeometryTemplate stone = new FanTemplate(40, 2f * (30f * (MathF.PI / 180f)));
    private static readonly GeometryTemplate tornado = new CircleTemplate(5);
    private static readonly GeometryTemplate spiritCircle = new CircleTemplate(8);
    private static readonly GeometryTemplate spiritCross = new DungeonCrossTemplate(80, 3.5f);
    private static readonly GeometryTemplate grudge = RayRectangleTemplate.Symmetric(5, 50);
    private static readonly GeometryTemplate current = new RectangleTemplate(12, 70);
    private static readonly GeometryTemplate gloom = RayRectangleTemplate.Symmetric(50, 50);
}
