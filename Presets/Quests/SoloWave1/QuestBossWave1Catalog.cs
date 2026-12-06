using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class QuestBossWave1Catalog
{

    internal static readonly Vector3 OriginCenter = Vector3.Zero;
    internal static readonly Vector3 FaunehmCenter = new(4f, 0f, 248.5f);
    internal static readonly Vector3 OvooCenter = new(354f, 0f, 296.5f);
    internal static readonly Vector3 LakshmiCenter = new(250f, 0f, -353f);
    internal static readonly Vector3 AethericShadowCenter = new(73.6f, 0f, -743.6f);
    internal static readonly Vector3 SophrosyneCenter = new(-651.8f, 0f, -127.25f);

    internal static readonly ClipperPolygon WarriorPolygon;
    internal static readonly IGeometryShape WarriorArena;
    internal static readonly ClipperPolygon RocksplitterPolygon;
    internal static readonly IGeometryShape RocksplitterArena;

    internal static readonly BozjaDefinition WarriorOfDarkness;
    internal static readonly BozjaDefinition Faunehm;
    internal static readonly BozjaDefinition Ovoo;
    internal static readonly BozjaDefinition Lakshmi;
    internal static readonly BozjaDefinition FordolaRemLupis;
    internal static readonly BozjaDefinition AethericShadow;
    internal static readonly BozjaDefinition SecondOrderRocksplitter;
    internal static readonly BozjaDefinition Sophrosyne;
    internal static readonly BozjaDefinition[] Definitions;

    static QuestBossWave1Catalog()
    {
        WarriorPolygon = ClipperPolygon.Difference([PolygonVertices(OriginCenter, 19.5f, 36)], [],
            out _, out _, out _, out _);
        WarriorArena = WarriorPolygon.ToArenaGeometry(OriginCenter);

        RocksplitterPolygon = ClipperPolygon.Difference([PolygonVertices(OriginCenter, 26.5f, 24)], [],
            out _, out _, out _, out _);
        RocksplitterArena = RocksplitterPolygon.ToArenaGeometry(OriginCenter);

        WarriorOfDarkness = new("WarriorOfDarkness", "纠缠不清的宿命 暗之战士", 0x17CDu, 0,
            OriginCenter, WarriorArena,
        [
            new("Overpower", [6683u], BozjaRuleKind.Aoe, new FanTemplate(7f, 2f * (45f * MathConstants.DegToRad))),
            new("Adds", [], BozjaRuleKind.Artillery),
            new("TargetPriorityHandler", [], BozjaRuleKind.Artillery),
            new("UnlitCyclone", [6684u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("UnlitCycloneAdds", [6685u], BozjaRuleKind.Aoe, new CircleTemplate(9f)),
            new("Skydrive", [6686u], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("SkydrivePuddle", [], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("BladeOfLight", [], BozjaRuleKind.Artillery),
            new("RollingBlade", [6691u], BozjaRuleKind.Aoe, new CircleTemplate(7f)),
            new("RollingBladeCone", [6692u], BozjaRuleKind.Aoe, new FanTemplate(60f, 2f * (15f * MathConstants.DegToRad))),
            new("UtterDestruction", [6690u], BozjaRuleKind.Aoe, new DonutTemplate(10f, 20f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: 592);

        Faunehm = new("Faunehm", "红血之龙骑士 法乌涅姆", 0x1CDDu, 0,
            FaunehmCenter, new CircleGeometry(FaunehmCenter, 25f),
        [
            new("AbyssicBuster", [8929u], BozjaRuleKind.Aoe, new FanTemplate(31.84f, 2f * (45f * MathConstants.DegToRad))),
            new("Heavensfall", [8935u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("DarkStar", [8931u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Enervation", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 25f, Territory: 714);

        Ovoo = new("Ovoo", "那达慕 无垢的大地", 0x1EA4E1u, 0,
            OvooCenter, new CircleGeometry(OvooCenter, 20f),
        [
            new("ActivateOvoo", [], BozjaRuleKind.Artillery),
            new("DrawOvoo", [], BozjaRuleKind.Artillery),
            new("ProtectOvoo", [], BozjaRuleKind.Artillery),
            new("ViolentEarth", [8389u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("DispellingWind", [8394u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8f, 40.5f)),
            new("Epigraph", [8339u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8f, 45f)),
            new("DiffractiveLaser", [9122u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("AugmentedSuffering", [8492u], BozjaRuleKind.Aoe, new CircleTemplate(6.5f)),
            new("AugmentedUprising", [8493u], BozjaRuleKind.Aoe, new FanTemplate(8.5f, 2f * (60f * MathConstants.DegToRad))),
            new("ProtectSadu", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 688, PullWhileUntargetable: true);

        Lakshmi = new("Lakshmi", "英雄归来 吉祥天女", 0x1FD2u, 0,
            LakshmiCenter, new RectangleGeometry(LakshmiCenter, 0f, 46f, 46f),
        [
            new("Deflect", [], BozjaRuleKind.Artillery),
            new("BlissfulSpear", [9872u], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40f, 4f)),
            new("ThePallOfLight", [9877u], BozjaRuleKind.Stack, new CircleTemplate(6f), MinStackSize: 1),
            new("PathOfLight", [9875u], BozjaRuleKind.Aoe, new FanTemplate(43.5f, 2f * (60f * MathConstants.DegToRad))),
            new("BlissfulHammer", [9874u], BozjaRuleKind.Artillery, new CircleTemplate(7f)),
            new("FordolaShield", [], BozjaRuleKind.Artillery, new CircleTemplate(4f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 23f, Territory: 403);

        FordolaRemLupis = new("FordolaRemLupis", "于里昂热的秘策 芙朵拉", 0x1B7Du, 0,
            OriginCenter, new RectangleGeometry(OriginCenter, 0f, 39f, 39f),
        [
            new("Siphon", [], BozjaRuleKind.Artillery),
            new("MagitekRay", [9104u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(2f, 45.6f)),
            new("ChoppingBlock", [9110u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("TerminusEst", [9106u, 9108u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(4f, 41f)),
            new("Skullbreaker", [9112u], BozjaRuleKind.Aoe, new CircleTemplate(12f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: 684);

        AethericShadow = new("AethericShadow", "最精彩的演出 染污意", 0x2AC7u, 0,
            AethericShadowCenter, new CircleGeometry(AethericShadowCenter, 20f),
        [
            new("ForebodingAura", [], BozjaRuleKind.Artillery, new CircleTemplate(8f)),
            new("Anguish", [17487u], BozjaRuleKind.Stack, new CircleTemplate(6f), MinStackSize: 2),
            new("Adds", [], BozjaRuleKind.Artillery),
            new("WhelmingLoss", [17480u, 17481u], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("Dread", [17476u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("BitterLove", [15650u], BozjaRuleKind.Aoe, new FanTemplate(12f, 2f * (60f * MathConstants.DegToRad))),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 868);

        SecondOrderRocksplitter = new("SecondOrderRocksplitter", "威尔布兰德扬帆起航 碎岩", 0x3187u, 0,
            OriginCenter, RocksplitterArena,
        [
            new("Breakthrough", [22948u], BozjaRuleKind.Artillery),
            new("TenTrolleyTap", [23362u], BozjaRuleKind.Aoe, new FanTemplate(8f, 2f * (60f * MathConstants.DegToRad))),
            new("TenTrolleyTorque", [22949u], BozjaRuleKind.Aoe, new CircleTemplate(16f)),
            new("TenTrolleyWallop", [22950u], BozjaRuleKind.Aoe, new FanTemplate(40f, 2f * (30f * MathConstants.DegToRad))),
            new("SelfDestruct2", [23501u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("Bulldoze", [22955u, 22956u, 22957u], BozjaRuleKind.Artillery),
            new("TunnelShaker", [22959u], BozjaRuleKind.Aoe, new FanTemplate(60f, 2f * (15f * MathConstants.DegToRad))),
            new("Uplift", [22961u, 22962u, 22963u], BozjaRuleKind.Artillery),
            new("BombTether", [22952u], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 26.5f, Territory: 954, PullWhileUntargetable: true);

        Sophrosyne = new("Sophrosyne", "光荣的被驱逐者 节德", 0x29CEu, 0,
            SophrosyneCenter, new CircleGeometry(SophrosyneCenter, 20f),
        [
            new("HolyBlur", [17547u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Focus", [17548u], BozjaRuleKind.Artillery),
            new("Repose", [], BozjaRuleKind.Artillery),
            new("SanctifiedAero", [16911u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6f, 40.5f)),
            new("SanctifiedStone", [17322u], BozjaRuleKind.Stack, new CircleTemplate(5f), MinStackSize: 1),
            new("TemperedVirtue", [15928u], BozjaRuleKind.Aoe, new CircleTemplate(15f)),
            new("WaterAndWine", [15604u], BozjaRuleKind.Aoe, new DonutTemplate(6f, 12f)),
            new("ForceOfRestraint", [15603u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(4f, 60f)),
            new("SanctifiedHoly1", [16909u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
            new("SanctifiedHoly2", [17604u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 870);

        Definitions =
        [
            WarriorOfDarkness, Faunehm, Ovoo, Lakshmi,
            FordolaRemLupis, AethericShadow, SecondOrderRocksplitter, Sophrosyne,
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
