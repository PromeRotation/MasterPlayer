using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.Shared;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class QuestBossWave2BCatalog
{
    internal static readonly Vector3 IdolizerCenter = new(-300.75f, 0f, 151.46f);
    internal static readonly Vector3 LaceratorCenter = new(-260.28f, 0f, 80.73f);
    internal static readonly Vector3 TelotekGammaCenter = new(0f, 0f, -180f);
    internal static readonly Vector3 LunarOdinCenter = new(146.5f, 0f, 84.5f);
    internal static readonly Vector3 LunarRavanaCenter = new(-144f, 0f, 83f);
    internal static readonly Vector3 SapphireCenter = new(-15f, 0f, 610f);

    internal static readonly ClipperPolygon IdolizerPolygon;
    internal static readonly IGeometryShape IdolizerArena;
    internal static readonly ClipperPolygon LaceratorPolygon;
    internal static readonly IGeometryShape LaceratorArena;
    internal static readonly IGeometryShape SapphireArena = new RectangleGeometry(SapphireCenter, 0f, 119f, 119f);

    internal static readonly BozjaDefinition TerminusIdolizer;
    internal static readonly BozjaDefinition TerminusLacerator;
    internal static readonly BozjaDefinition TelotekGamma;
    internal static readonly BozjaDefinition LunarOdin;
    internal static readonly BozjaDefinition LunarRavana;
    internal static readonly BozjaDefinition GuidanceSystem;
    internal static readonly BozjaDefinition TheSapphireWeapon;
    internal static readonly BozjaDefinition[] Definitions;

    static QuestBossWave2BCatalog()
    {
        IdolizerPolygon = ClipperPolygon.Difference([PolygonVertices(IdolizerCenter, 19.5f, 20)], [],
            out _, out _, out _, out _);
        IdolizerArena = IdolizerPolygon.ToArenaGeometry(IdolizerCenter);

        LaceratorPolygon = ClipperPolygon.Difference([PolygonVertices(LaceratorCenter, 19.5f, 20)], [],
            out _, out _, out _, out _);
        LaceratorArena = LaceratorPolygon.ToArenaGeometry(LaceratorCenter);

        TerminusIdolizer = new("TerminusIdolizer", "扩散的末日 终末的爱慕", 0x35E9u, 0,
            IdolizerCenter, IdolizerArena,
        [
            new("DeadlyCharge", [26995u], BozjaRuleKind.Charge, RayRectangleTemplate.Symmetric(10f, 0f)),
            new("GriefOfParting", [26996u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("TentacleWhip", [27001u, 27003u, 27004u, 27006u], BozjaRuleKind.Aoe,
                new FanTemplate(60f, 2f * (90f * MathConstants.DegToRad)),
                GroupedFinish: true, MaxDangerColor: 1, MaxRisky: 1, ExpectedNumCasters: 2),
            new("DeadlyTentaclesTB", [26997u], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("SelfDestruct", [26991u], BozjaRuleKind.Artillery, new CircleTemplate(3f), MinStackSize: 2, MaxStackSize: 2),
            new("Petrifaction", [26999u], BozjaRuleKind.CastGaze),
            new("Whack", [27007u], BozjaRuleKind.Tankbuster, GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: 1012);

        TerminusLacerator = new("TerminusLacerator", "扩散的末日 终末的撕裂", 0x35ECu, 0,
            LaceratorCenter, LaceratorArena,
        [
            new("TheBlackDeath", [27010u], BozjaRuleKind.Artillery,
                new FanTemplate(25f, 2f * (60f * MathConstants.DegToRad)), EnemyOid: 0x35ECu),
            new("Burst", [27021u], BozjaRuleKind.Artillery, new CircleTemplate(5f), TowerMinSoakers: 1, TowerMaxSoakers: 1),
            new("DeadlyImpact", [27014u], BozjaRuleKind.Aoe, new CircleTemplate(10f), MaxCasts: 6),
            new("BlackStar", [27012u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("DeadlyImpact1", [27025u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
            new("DeadlyImpact2", [27024u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("Explosion", [27026u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("Meteor", [27027u], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: 1012);

        TelotekGamma = new("TelotekGamma", "死斗至黎明 终末伽马", 0x3376u, 0,
            TelotekGammaCenter, new CircleGeometry(TelotekGammaCenter, 20f),
        [
            new("AntiPersonnelMissile", [24845u], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("MRVMissile", [24843u], BozjaRuleKind.Aoe, new CircleTemplate(12f), MaxCasts: 6),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 977);

        LunarOdin = new("LunarOdin", "死斗至黎明 真月奥丁", 0x3200u, 0,
            LunarOdinCenter, new CircleGeometry(LunarOdinCenter, 20f),
        [
            new("Fetters", [], BozjaRuleKind.Adds, EnemyOid: 0x3218u),
            new("Gungnir", [24698u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("Gagnrath", [24030u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(4f, 50f)),
            new("GungnirSpread", [24029u], BozjaRuleKind.Artillery, new CircleTemplate(10f)),
            new("GunmetalSoul", [], BozjaRuleKind.Artillery, new DonutTemplate(4f, 100f)),
            new("LunarGungnir1", [24025u], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("LunarGungnir2", [24026u], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("Zantetsuken", [24032u, 24034u], BozjaRuleKind.Aoe,
                RayRectangleTemplate.Symmetric(39f, 70f), GroupedFinish: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 977, PullWhileUntargetable: true);

        LunarRavana = new("LunarRavana", "死斗至黎明 真月罗波那", 0x3201u, 0,
            LunarRavanaCenter, new CircleGeometry(LunarRavanaCenter, 20f),
        [
            new("DirectionalParry", [], BozjaRuleKind.GuardParry, EnemyOid: 0x3201u),
            new("Explosion", [24046u], BozjaRuleKind.Aoe, new DungeonCrossTemplate(80f, 5f), MaxCasts: 2),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 977, PullWhileUntargetable: true);

        GuidanceSystem = new("GuidanceSystem", "飞翔吧，前往维尔利特！ 目标系统", 0x2DFFu, 0,
            SapphireCenter, SapphireArena,
        [
            new("AerialBombardment", [21492u], BozjaRuleKind.Aoe, new CircleTemplate(12f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 59.5f, Territory: 925);

        TheSapphireWeapon = new("TheSapphireWeapon", "飞翔吧，前往维尔利特！ 蓝宝石神兵", 0x2DFAu, 0,
            SapphireCenter, SapphireArena,
        [
            new("MagitekSpread", [20336u], BozjaRuleKind.Aoe, new FanTemplate(43f, 2f * (120f * MathConstants.DegToRad))),
            new("TailSwing", [20326u], BozjaRuleKind.Aoe, new CircleTemplate(46f)),
            new("OptimizedJudgment", [20325u], BozjaRuleKind.Aoe, new DonutTemplate(22f, 60f)),
            new("SideraysLeft", [21021u], BozjaRuleKind.Aoe, new FanTemplate(128f, 2f * (45f * MathConstants.DegToRad))),
            new("SideraysRight", [20329u], BozjaRuleKind.Aoe, new FanTemplate(128f, 2f * (45f * MathConstants.DegToRad))),
            new("SapphireRay", [20327u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(40f, 120f)),
            new("MagitekRay", [20332u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6f, 100f)),
            new("ServantRoar", [20339u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8f, 100f)),
            new("FloodRay", [20338u], BozjaRuleKind.TimedCastHint, Hint: "Enrage", GlobalHint: true),
            new("SelfDestruct", [21489u], BozjaRuleKind.TimedCastHint, Hint: "Turrets are enraging!", GlobalHint: true),
            new("OptimizedUltima", [20342u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Swiftbreach", [21418u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("PlasmaCannon", [20341u], BozjaRuleKind.Aoe, new CircleTemplate(40f)),
            new("PlasmaShot", [20340u], BozjaRuleKind.Tankbuster, GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 59.5f, Territory: 926);

        Definitions =
        [
            TerminusIdolizer, TerminusLacerator,
            TelotekGamma, LunarOdin, LunarRavana,
            GuidanceSystem, TheSapphireWeapon,
        ];
    }

    private static Vector2[] PolygonVertices(Vector3 center, float radius, int edges)
    {
        var inc = MathF.Tau / edges;
        var verts = new Vector2[edges];
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = MathF.SinCos(i * inc);
            verts[i] = new(center.X + radius * sin, center.Z + radius * cos);
        }
        return verts;
    }
}
