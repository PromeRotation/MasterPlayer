using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class C01AssCatalog
{
    internal const uint NORMAL_TERRITORY = 1075;
    internal const uint SAVAGE_TERRITORY = 1076;

    internal static readonly Vector3 SilkieCenter = new(-335f, 0f, -155f);
    internal static readonly IGeometryShape SilkieStartingArena = new RectangleGeometry(SilkieCenter, 0f, 59f, 59f);
    internal static readonly IGeometryShape SilkieDefaultArena = new RectangleGeometry(SilkieCenter, 0f, 40f, 40f);
    internal static readonly GeometryTemplate SilkieCross = new DungeonCrossTemplate(60f, 5f);
    internal static readonly GeometryTemplate SilkieDonut = new DonutTemplate(5f, 60f);
    internal static readonly GeometryTemplate SilkieYellowCone = new FanTemplate(60f, 2f * 22.5f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate SilkieSqueakyHugeCone = new FanTemplate(60f, 2f * 112.5f * MathConstants.DegToRad);

    internal static readonly Vector3 GladiatorCenter = new(-35f, 0f, -271f);
    internal static readonly IGeometryShape GladiatorArena = new RectangleGeometry(GladiatorCenter, 0f, 39f, 39f);

    internal static readonly Vector3 ShadowcasterCenter = new(289f, 0f, -105f);
    internal static readonly IGeometryShape ShadowcasterStartingArena = new RectangleGeometry(ShadowcasterCenter, 0f, 49f, 59f);
    internal static readonly IGeometryShape ShadowcasterDefaultArena = new RectangleGeometry(ShadowcasterCenter, 0f, 30f, 40f);

    internal static bool IsSavage(BozjaDefinition def) => def.Territory == SAVAGE_TERRITORY;
    internal static bool IsSilkieKey(BozjaDefinition def) => def.Key is "C011NSilkie" or "C011SSilkie";
    internal static bool IsGladiatorKey(BozjaDefinition def) => def.Key is "C012NGladiator" or "C012SGladiator";
    internal static bool IsShadowcasterKey(BozjaDefinition def) => def.Key is "C013NShadowcaster" or "C013SShadowcaster";

    internal static float ExtraCastTime(uint action) => action switch
    {
        30554 or 30589 => 1f,
        30545 or 30546 or 30580 or 30581 => 1.5f,
        29850 => 0.7f,
        _ => 0f,
    };

    private static BozjaDefinition BuildSilkie(bool savage)
    {
        uint oid = savage ? 0x39F5u : 0x39F2u;
        var key = savage ? "C011SSilkie" : "C011NSilkie";
        var name = savage ? "零式异闻希拉狄哈水道·羽衣精" : "异闻希拉狄哈水道·羽衣精";
        var territory = savage ? SAVAGE_TERRITORY : NORMAL_TERRITORY;
        BozjaRule[] rules =
        [
            new("ArenaChange", [savage ? 30588u : 30553u], BozjaRuleKind.Artillery),
            new("PuffTracker", [], BozjaRuleKind.Artillery),
            new("NFizzlingDuster", [30557u], BozjaRuleKind.Aoe, SilkieYellowCone),
            new("SFizzlingDuster", [30592u], BozjaRuleKind.Aoe, SilkieYellowCone),
            new(savage ? "SDustBluster" : "NDustBluster", [savage ? 30607u : 30572u], BozjaRuleKind.Artillery),
            new(savage ? "SSqueakyCleanE" : "NSqueakyCleanE", [savage ? 30584u : 30549u], BozjaRuleKind.Aoe, SilkieSqueakyHugeCone),
            new(savage ? "SSqueakyCleanW" : "NSqueakyCleanW", [savage ? 30585u : 30550u], BozjaRuleKind.Aoe, SilkieSqueakyHugeCone),
            new(savage ? "SChillingDusterPuff" : "NChillingDusterPuff", [savage ? 30603u : 30568u], BozjaRuleKind.Aoe, SilkieCross),
            new(savage ? "SBracingDusterPuff" : "NBracingDusterPuff", [savage ? 30604u : 30569u], BozjaRuleKind.Aoe, SilkieDonut),
            new(savage ? "SFizzlingDusterPuff" : "NFizzlingDusterPuff", [savage ? 30605u : 30570u], BozjaRuleKind.Aoe, SilkieYellowCone),
            new("SlipperySoapCharge", [31227u, 30560u, 30561u, 30562u, 30595u, 30596u, 30597u], BozjaRuleKind.Artillery),
            new("SlipperySoapAOE", [30563u, 30564u, 30565u, 30598u, 30599u, 30600u], BozjaRuleKind.Artillery),
            new("SoapsudStatic", [30701u, 30702u], BozjaRuleKind.Artillery),
            new("EasternEwers", [30574u, 30609u, 30575u, 30610u], BozjaRuleKind.Artillery, new CircleTemplate(4f)),
            new("PuffTethers1", [], BozjaRuleKind.Artillery),
            new("PuffTethers2", [], BozjaRuleKind.Artillery),
            new("SilkieTimeline", [savage ? 30578u : 30543u, savage ? 30579u : 30544u,
                savage ? 30586u : 30551u, savage ? 30587u : 30552u, savage ? 30589u : 30554u,
                savage ? 30601u : 30566u, savage ? 30602u : 30567u, savage ? 30580u : 30545u,
                savage ? 30581u : 30546u, savage ? 30593u : 30558u, savage ? 30608u : 30573u,
                31200u], BozjaRuleKind.Artillery),
        ];
        return new(key, name, oid, 0, SilkieCenter, SilkieStartingArena, rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 29.5f, Territory: territory);
    }

    private static BozjaDefinition BuildGladiator(bool savage)
    {
        uint oid = savage ? 0x3A10u : 0x39A5u;
        var key = savage ? "C012SGladiator" : "C012NGladiator";
        var name = savage ? "零式异闻希拉狄哈水道·剑斗士" : "异闻希拉狄哈水道·剑斗士";
        var territory = savage ? SAVAGE_TERRITORY : NORMAL_TERRITORY;
        BozjaRule[] rules =
        [
            new(savage ? "SRushOfMightFront" : "NRushOfMightFront", [savage ? 30621u : 30299u], BozjaRuleKind.Aoe, new FanTemplate(60f, MathF.PI)),
            new(savage ? "SRushOfMightBack" : "NRushOfMightBack", [savage ? 30622u : 30300u], BozjaRuleKind.Aoe, new FanTemplate(60f, MathF.PI)),
            new(savage ? "SSculptorsPassion" : "NSculptorsPassion", [26708u, savage ? 30638u : 30316u, savage ? 31220u : 31219u], BozjaRuleKind.Artillery),
            new("CurseOfTheFallen", [savage ? 30647u : 30325u, savage ? 30648u : 30326u, savage ? 30649u : 30327u], BozjaRuleKind.Artillery),
            new(savage ? "SRingOfMight1Out" : "NRingOfMight1Out", [savage ? 30623u : 30301u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
            new(savage ? "SRingOfMight2Out" : "NRingOfMight2Out", [savage ? 30624u : 30302u], BozjaRuleKind.Aoe, new CircleTemplate(13f)),
            new(savage ? "SRingOfMight3Out" : "NRingOfMight3Out", [savage ? 30625u : 30303u], BozjaRuleKind.Aoe, new CircleTemplate(18f)),
            new(savage ? "SRingOfMight1In" : "NRingOfMight1In", [savage ? 30626u : 30304u], BozjaRuleKind.Aoe, new DonutTemplate(8f, 30f)),
            new(savage ? "SRingOfMight2In" : "NRingOfMight2In", [savage ? 30627u : 30305u], BozjaRuleKind.Aoe, new DonutTemplate(13f, 30f)),
            new(savage ? "SRingOfMight3In" : "NRingOfMight3In", [savage ? 30628u : 30306u], BozjaRuleKind.Aoe, new DonutTemplate(18f, 30f)),
            new("GoldenSilverFlame", [savage ? 30641u : 30319u, savage ? 30642u : 30320u], BozjaRuleKind.Artillery),
            new(savage ? "SRackAndRuin" : "NRackAndRuin", [savage ? 30630u : 30308u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5f, 40f), MaxCasts: 8),
            new(savage ? "SNothingBesideRemains" : "NNothingBesideRemains", [savage ? 30653u : 30348u], BozjaRuleKind.Spread, new CircleTemplate(8f)),
            new(savage ? "SSunderedRemains" : "NSunderedRemains", [savage ? 30634u : 30312u], BozjaRuleKind.Aoe, new CircleTemplate(10f), MaxCasts: 8),
            new("ScreamOfTheFallen", [savage ? 30636u : 30314u], BozjaRuleKind.Artillery),
            new("GladiatorTimeline", [savage ? 30643u : 30321u, savage ? 30644u : 30322u,
                savage ? 30645u : 30323u, savage ? 30646u : 30324u, savage ? 30629u : 30307u,
                savage ? 30652u : 30347u, savage ? 30640u : 30318u, savage ? 30654u : 30349u,
                savage ? 30632u : 30310u, savage ? 30635u : 30313u, 30329u], BozjaRuleKind.Artillery),
        ];
        return new(key, name, oid, 0, GladiatorCenter, GladiatorArena, rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: territory);
    }

    private static BozjaDefinition BuildShadowcaster(bool savage)
    {
        uint oid = savage ? 0x39E1u : 0x39AAu;
        var key = savage ? "C013SShadowcaster" : "C013NShadowcaster";
        var name = savage ? "零式异闻希拉狄哈水道·泽雷斯" : "异闻希拉狄哈水道·泽雷斯";
        var territory = savage ? SAVAGE_TERRITORY : NORMAL_TERRITORY;
        BozjaRule[] rules =
        [
            new("ArenaChange", [savage ? 30405u : 29871u], BozjaRuleKind.Artillery),
            new(savage ? "SFiresteelFracture" : "NFiresteelFracture", [savage ? 30404u : 29869u], BozjaRuleKind.Artillery),
            new(savage ? "SPortalsBurn" : "NPortalsBurn", [savage ? 30395u : 29840u], BozjaRuleKind.Artillery, new CircleTemplate(12f)),
            new(savage ? "SPortalsMirror" : "NPortalsMirror", [savage ? 30401u : 29862u], BozjaRuleKind.Artillery, new RectangleTemplate(10f, 120f)),
            new("FiresteelStrike", [29873u, 29874u, 30406u, 30407u, 29876u, 29877u, 30408u, 30409u], BozjaRuleKind.Artillery),
            new(savage ? "SBlazingBenifice" : "NBlazingBenifice", [savage ? 30401u : 29862u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(10f, 100f)),
            new("CrypticFlames", [], BozjaRuleKind.Artillery),
            new("CastShadow", [29852u, 29854u, 30397u, 30398u], BozjaRuleKind.Artillery, new FanTemplate(65f, 2f * 15f * MathConstants.DegToRad)),
            new(savage ? "SInfernWave1" : "NInfernWave1", [savage ? 30413u : 29883u], BozjaRuleKind.Artillery),
            new(savage ? "SInfernWave2" : "NInfernWave2", [savage ? 30413u : 29883u], BozjaRuleKind.Artillery),
            new("PortalsWave", [], BozjaRuleKind.Artillery),
            new(savage ? "SPureFire" : "NPureFire", [savage ? 30399u : 29857u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("ShadowcasterTimeline", [29841u, 29844u, 29872u, 29875u, 29878u, 29850u, 29882u, 29884u, 29846u, 29855u, 29887u], BozjaRuleKind.Artillery),
        ];
        return new(key, name, oid, 0, ShadowcasterCenter, ShadowcasterStartingArena, rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 29.5f, Territory: territory);
    }

    internal static readonly BozjaDefinition[] Definitions =
    [
        BuildSilkie(false),
        BuildSilkie(true),
        BuildGladiator(false),
        BuildGladiator(true),
        BuildShadowcaster(false),
        BuildShadowcaster(true),
    ];
}
