using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.Shared;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class QuestBossWave2ACatalog
{
    internal static readonly Vector3 OriginCenter = Vector3.Zero;
    internal static readonly Vector3 SaduP1Center = new(-223f, 0f, 519f);
    internal static readonly Vector3 SaduP2Center = new(-186.5f, 0f, 550.5f);
    internal static readonly IGeometryShape SaduP1Arena = new CircleGeometry(SaduP1Center, 20f);
    internal static readonly IGeometryShape SaduP2Arena = new CircleGeometry(SaduP2Center, 20f);

    internal static readonly ClipperPolygon GrynewahtHexPolygon;
    internal static readonly Vector3 GrynewahtHexCenter;
    internal static readonly float GrynewahtHexRadius;
    internal static readonly IGeometryShape GrynewahtHexArena;

    internal static readonly ClipperPolygon GrynewahtCirclePolygon;
    internal static readonly Vector3 GrynewahtCircleCenter;
    internal static readonly float GrynewahtCircleRadius;
    internal static readonly IGeometryShape GrynewahtCircleArena;

    internal static readonly ClipperPolygon FurcasPolygon;
    internal static readonly Vector3 FurcasCenter;
    internal static readonly float FurcasRadius;
    internal static readonly IGeometryShape FurcasArena;

    internal static readonly ClipperPolygon TakingAStandStartPolygon;
    internal static readonly Vector3 TakingAStandStartCenter;
    internal static readonly float TakingAStandStartRadius;
    internal static readonly IGeometryShape TakingAStandStartArena;

    internal static readonly ClipperPolygon TakingAStandDefaultPolygon;
    internal static readonly Vector3 TakingAStandDefaultCenter;
    internal static readonly float TakingAStandDefaultRadius;
    internal static readonly IGeometryShape TakingAStandDefaultArena;

    internal static readonly BozjaDefinition FF15Garuda;
    internal static readonly BozjaDefinition Grynewaht;
    internal static readonly BozjaDefinition HostileSkyArmor;
    internal static readonly BozjaDefinition SaduHeavensflame;
    internal static readonly BozjaDefinition Furcas;
    internal static readonly BozjaDefinition TakingAStand;
    internal static readonly BozjaDefinition[] Definitions;

    static QuestBossWave2ACatalog()
    {
        GrynewahtHexPolygon = ClipperPolygon.Difference(
            [PolygonVertices(OriginCenter, 10.675f, 6, 30f * MathConstants.DegToRad)], [],
            out GrynewahtHexCenter, out _, out _, out GrynewahtHexRadius);
        GrynewahtHexArena = GrynewahtHexPolygon.ToArenaGeometry(OriginCenter);

        GrynewahtCirclePolygon = ClipperPolygon.Difference(
            [PolygonVertices(new(-0.092f, 0f, 0.101f), 19.5f, 20)], [],
            out GrynewahtCircleCenter, out _, out _, out GrynewahtCircleRadius);
        GrynewahtCircleArena = GrynewahtCirclePolygon.ToArenaGeometry(GrynewahtCircleCenter);

        FurcasPolygon = ClipperPolygon.Difference(
            [PolygonVertices(new(97.85f, 0f, 286f), 19.5f, 20)], [],
            out FurcasCenter, out _, out _, out FurcasRadius);
        FurcasArena = FurcasPolygon.ToArenaGeometry(FurcasCenter);

        TakingAStandStartPolygon = ClipperPolygon.Difference(
            [PolygonVertices(new(500f, 0f, -175f), 24.5f, 20)], [],
            out TakingAStandStartCenter, out _, out _, out TakingAStandStartRadius);
        TakingAStandStartArena = TakingAStandStartPolygon.ToArenaGeometry(new(500f, 0f, -175f));

        TakingAStandDefaultPolygon = ClipperPolygon.Difference(
            [PolygonVertices(new(500f, 0f, -175f), 20f, 20)], [],
            out TakingAStandDefaultCenter, out _, out _, out TakingAStandDefaultRadius);
        TakingAStandDefaultArena = TakingAStandDefaultPolygon.ToArenaGeometry(new(500f, 0f, -175f));

        FF15Garuda = new("FF15Garuda", "风之使者 迦楼罗", 0x257Au, 0,
            OriginCenter, new CircleGeometry(OriginCenter, 22f),
        [
            new("MistralShriek", [14611u], BozjaRuleKind.Aoe, new CircleTemplate(30f)),
            new("GustFront", [14617u, 14618u], BozjaRuleKind.Artillery, new CircleTemplate(1.2f)),
            new("MistralSong", [14616u], BozjaRuleKind.Aoe, new FanTemplate(20f, 2f * (75f * MathConstants.DegToRad))),
            new("GravitationalForce", [14615u], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("MiniSupercell", [14588u, 14612u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(6f, 45f)),
            new("MiniSupercellKB", [14612u], BozjaRuleKind.Artillery),
            new("Microburst", [14619u], BozjaRuleKind.Aoe, new CircleTemplate(18f)),
            new("WickedTornado", [14613u], BozjaRuleKind.Aoe, new DonutTemplate(8f, 20f)),
            new("MistralGaol", [14621u], BozjaRuleKind.Artillery,
                Hint: "Prepare for Quick Time Event (spam buttons when it starts)", GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 22f, Territory: 834);

        Grynewaht = new("Grynewaht", "启动欧米茄 格林瓦特", 0x195Eu, 0,
            OriginCenter, GrynewahtHexArena,
        [
            new("AugmentedUprising", [7608u], BozjaRuleKind.Aoe, new FanTemplate(8.5f, 2f * (60f * MathConstants.DegToRad))),
            new("AugmentedSuffering", [7607u], BozjaRuleKind.Aoe, new CircleTemplate(6.5f)),
            new("Overpower", [720u], BozjaRuleKind.Aoe, new FanTemplate(6f, 2f * (45f * MathConstants.DegToRad))),
            new("Heartstopper", [866u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(3f, 3.5f)),
            new("GrandSword", [7615u], BozjaRuleKind.Aoe, new FanTemplate(21f, 2f * (60f * MathConstants.DegToRad))),
            new("MagitekRay", [7617u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("GrandStrike", [7616u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(4f, 48f)),
            new("ShrapnelShell", [7614u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("Firebomb", [], BozjaRuleKind.Artillery, new CircleTemplate(4f)),
            new("MagitekMissiles", [7612u], BozjaRuleKind.Aoe, new CircleTemplate(15f)),
            new("Bounds", [], BozjaRuleKind.Artillery),
            new("ReaperAI", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: GrynewahtHexRadius, Territory: 633);

        HostileSkyArmor = new("HostileSkyArmor", "拂晓的少年 袭击者的魔导浮空装甲", 0x234Bu, 0,
            OriginCenter, new CircleGeometry(OriginCenter, 20f),
        [
            new("AlphinaudAI", [], BozjaRuleKind.Artillery),
            new("LB", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 769);

        SaduHeavensflame = new("SaduHeavensflame", "楔石洞 天火 纱都", 0x24A0u, 0,
            SaduP1Center, SaduP1Arena,
        [
            new("P1Hints", [], BozjaRuleKind.Artillery),
            new("DispellingWind", [13223u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8f, 40f)),
            new("Epigraph", [13225u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8f, 45f)),
            new("Whisper", [13226u], BozjaRuleKind.Aoe, new DonutTemplate(6f, 12f)),
            new("Blizzard", [13227u], BozjaRuleKind.Aoe, new FanTemplate(40f, 2f * (22.5f * MathConstants.DegToRad))),
            new("Tornado", [13228u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("Epigraph1", [13222u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8f, 45f)),
            new("P2Hints", [], BozjaRuleKind.Artillery),
            new("YshtolaAI", [], BozjaRuleKind.Artillery),
            new("Scales", [], BozjaRuleKind.Artillery),
            new("FlatlandFury", [13244u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("FlatlandFuryEnrage", [13329u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("ViolentEarth", [13236u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("WindChisel", [13518u], BozjaRuleKind.Aoe, new FanTemplate(34f, 2f * (10f * MathConstants.DegToRad))),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 797);

        Furcas = new("Furcas", "一块面包的交易 佛尔卡斯", 0x3D71u, 0,
            FurcasCenter, FurcasArena,
        [
            new("AutoZero", [], BozjaRuleKind.Artillery),
            new("Explosion", [33004u], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("VoidSlash", [33027u], BozjaRuleKind.Aoe, new FanTemplate(9.7f, 2f * (45f * MathConstants.DegToRad))),
            new("JongleursX", [31802u], BozjaRuleKind.Tankbuster, Hint: "Tankbuster", GlobalHint: true),
            new("StraightSpindle", [31796u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5f, 51.08f)),
            new("VoidTorch", [33007u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("HellishScythe", [31800u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("FlameBlast", [33008u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(4f, 80.6f)),
            new("Blackout1", [31801u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Blackout2", [31798u], BozjaRuleKind.Artillery, Hint: "Kill the Voidskipper!", GlobalHint: true),
            new("JestersReward", [33031u], BozjaRuleKind.Aoe, new FanTemplate(28f, 2f * (90f * MathConstants.DegToRad))),
        ], PullRadius: float.PositiveInfinity, SampleRadius: FurcasRadius, Territory: 1120);

        TakingAStand = new("TakingAStand", "为守护笑容而战 巴库加加", 0x4211u, 0,
            new(500f, 0f, -175f), TakingAStandStartArena,
        [
            new("RoarArenaChange", [37090u], BozjaRuleKind.Artillery, new DonutTemplate(20f, 25f)),
            new("Roar", [37090u, 37091u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("MagickedStandard", [37099u, 37100u], BozjaRuleKind.Artillery),
            new("Kickdown", [37101u], BozjaRuleKind.Artillery),
            new("RiotousRampage", [36416u], BozjaRuleKind.Artillery, new CircleTemplate(4f)),
            new("LethalSwipe", [37092u], BozjaRuleKind.Aoe, new FanTemplate(45f, 2f * (90f * MathConstants.DegToRad))),
            new("Fireshower", [37802u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("GreatLeap", [37093u, 37094u], BozjaRuleKind.Artillery, new CircleTemplate(18f)),
            new("SelfSacrifice", [37104u, 37105u], BozjaRuleKind.Artillery, new CircleTemplate(10f)),
            new("TuraliQuake", [37117u], BozjaRuleKind.Aoe, new CircleTemplate(9f), MaxCasts: 5),
            new("TuraliStoneIII", [37115u], BozjaRuleKind.Aoe, new CircleTemplate(4f)),
            new("Fireflood", [37113u], BozjaRuleKind.Aoe, new CircleTemplate(18f)),
            new("RunThrough", [37111u, 37110u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5f, 45f)),
            new("WukLamatAI", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: TakingAStandStartRadius, Territory: 1211);

        Definitions =
        [
            FF15Garuda,
            Grynewaht,
            HostileSkyArmor,
            SaduHeavensflame,
            Furcas,
            TakingAStand,
        ];
    }

    private static Vector2[] PolygonVertices(Vector3 center, float radius, int edges, float rotation = 0f)
    {
        var inc = MathF.Tau / edges;
        var verts = new Vector2[edges];
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = ((float, float))Math.SinCos(i * inc + rotation);
            verts[i] = new(center.X + radius * sin, center.Z + radius * cos);
        }
        return verts;
    }
}
