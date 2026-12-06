using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class C03AaiCatalog
{
    internal const uint NORMAL_TERRITORY = 1179;
    internal const uint SAVAGE_TERRITORY = 1180;

    internal static readonly Vector3 KetudukeCenter = new(0f, 0f, 0f);
    internal static readonly IGeometryShape KetudukeArena = new RectangleGeometry(KetudukeCenter, 0f, 40f, 40f);

    internal static readonly Vector3 LalaCenter = new(200f, 0f, 0f);
    internal static readonly IGeometryShape LalaArena = new RectangleGeometry(LalaCenter, 0f, 40f, 40f);

    internal static readonly Vector3 StaticeCenter = new(-200f, 0f, 0f);
    internal static readonly IGeometryShape StaticeArena = new CircleGeometry(StaticeCenter, 20f);

    internal static bool IsSavage(BozjaDefinition def) => def.Territory == SAVAGE_TERRITORY;
    internal static bool IsKetudukeKey(BozjaDefinition def) => def.Key is "C031NKetuduke" or "C031SKetuduke";
    internal static bool IsLalaKey(BozjaDefinition def) => def.Key is "C032NLala" or "C032SLala";
    internal static bool IsStaticeKey(BozjaDefinition def) => def.Key is "C033NStatice" or "C033SStatice";

    // From sqpack Lumina Action.ExtraCastTime100ms
    internal static float ExtraCastTime(uint action) => action switch
    {
        35496u or 35517u or 35536u or 35515u or 35527u or 35520u => 0.8f,
        35501u or 35525u => 0.9f,
        35530u => 1.1f,
        36062u or 36064u => 0.5f,
        35147u or 35176u => 0.7f,
        _ => 0f,
    };

    private static BozjaDefinition BuildKetuduke(bool savage)
    {
        uint oid = savage ? 0x40A3u : 0x409Cu;
        var key = savage ? "C031SKetuduke" : "C031NKetuduke";
        var name = savage ? "零式异闻阿罗阿罗岛·凯图嘟凯" : "异闻阿罗阿罗岛·凯图嘟凯";
        var territory = savage ? SAVAGE_TERRITORY : NORMAL_TERRITORY;
        BozjaRule[] rules =
        [
            new(savage ? "STidalRoar" : "NTidalRoar", [savage ? 35565u : 35541u], BozjaRuleKind.Artillery),
            new(savage ? "SBubbleNet1" : "NBubbleNet1", [savage ? 35549u : 35502u], BozjaRuleKind.Artillery),
            new(savage ? "SBubbleNet2" : "NBubbleNet2", [savage ? 35556u : 35526u], BozjaRuleKind.Artillery),
            new("SpringCrystalsRectMove", [35500u, 35548u], BozjaRuleKind.Artillery),
            new("SpringCrystalsRectStay", [35500u, 35548u], BozjaRuleKind.Artillery),
            new("SpringCrystalsSphere", [35499u, 35547u], BozjaRuleKind.Artillery),
            new("FlukeGale", [35506u, 35507u, 35508u, 35512u], BozjaRuleKind.Artillery),
            new("HydrofallHydrobullet", [35508u, 35509u, 35511u, 35550u, 35512u, 35949u, 35514u, 35551u], BozjaRuleKind.Artillery),
            new("BlowingBubbles", [], BozjaRuleKind.Artillery),
            new(savage ? "SHydrobomb" : "NHydrobomb", [savage ? 35563u : 35537u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("StrewnBubbles", [35516u, 35552u], BozjaRuleKind.Artillery),
            new("RecedingEncroachingTwintides", [35532u, 35533u, 35534u, 35535u, 35559u, 35560u, 35561u, 35562u], BozjaRuleKind.Artillery),
            new("Roar", [35529u, 35531u, 35557u, 35558u], BozjaRuleKind.Artillery),
            new("AngrySeasAOE", [35521u, 35553u], BozjaRuleKind.Artillery),
            new("AngrySeasKnockback", [35521u, 35553u], BozjaRuleKind.Artillery),
            new("FlukeTyphoon", [35504u], BozjaRuleKind.Artillery),
            new("FlukeTyphoonBurst", [35522u, 35523u, 35554u, 35555u], BozjaRuleKind.Artillery),
            new("KetudukeTimeline", [35540u, 35501u, 35525u, 35496u, 35508u, 35512u, 35505u, 35517u,
                35536u, 35515u, 35532u, 35534u, 35559u, 35561u, 35524u, 35527u, 35520u, 35503u, 35542u], BozjaRuleKind.Artillery),
        ];
        return new(key, name, oid, 0, KetudukeCenter, KetudukeArena, rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: territory);
    }

    private static BozjaDefinition BuildLala(bool savage)
    {
        uint oid = savage ? 0x40DCu : 0x403Eu;
        var key = savage ? "C032SLala" : "C032NLala";
        var name = savage ? "零式异闻阿罗阿罗岛·拉拉鲁" : "异闻阿罗阿罗岛·拉拉鲁";
        var territory = savage ? SAVAGE_TERRITORY : NORMAL_TERRITORY;
        BozjaRule[] rules =
        [
            new(savage ? "SArcaneBlight" : "NArcaneBlight", [savage ? 35814u : 34959u], BozjaRuleKind.Aoe, new FanTemplate(60f, 270f * MathConstants.DegToRad)),
            new("Analysis", [], BozjaRuleKind.Artillery),
            new("ArcaneArray", [34961u, 34962u, 35816u, 35817u], BozjaRuleKind.Artillery),
            new("AnalysisRadiance", [34964u, 35819u], BozjaRuleKind.Artillery),
            new("TargetedLight", [36063u, 36065u], BozjaRuleKind.Artillery),
            new("PlanarTactics", [34970u, 35825u], BozjaRuleKind.Artillery),
            new("PlanarTacticsForcedMarch", [], BozjaRuleKind.Artillery),
            new("SymmetricSurge", [34974u, 35829u], BozjaRuleKind.Artillery),
            new("SpatialTactics", [36127u, 36128u, 34963u, 35818u], BozjaRuleKind.Artillery),
            new(savage ? "SConstructiveFigure" : "NConstructiveFigure", [savage ? 35835u : 34980u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8f, 50f)),
            new("ArcanePlot", [34961u, 34962u, 35816u, 35817u], BozjaRuleKind.Artillery),
            new("ArcanePoint", [34982u, 35837u], BozjaRuleKind.Artillery),
            new(savage ? "SExplosiveTheorem" : "NExplosiveTheorem", [savage ? 35839u : 34984u], BozjaRuleKind.Artillery),
            new(savage ? "STelluricTheorem" : "NTelluricTheorem", [savage ? 35840u : 34985u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
            new("LalaTimeline", [34990u, 35845u, 34989u, 35844u, 34953u, 36142u, 35808u, 36143u,
                34955u, 34956u, 34957u, 34958u, 35810u, 35811u, 35812u, 35813u,
                34965u, 35820u, 34960u, 35815u, 36062u, 36064u, 34968u, 35823u,
                34969u, 35824u, 34976u, 35831u, 34975u, 35830u, 34977u, 35832u,
                34978u, 35833u, 34979u, 35834u, 34981u, 35836u, 34983u, 35838u], BozjaRuleKind.Artillery),
        ];
        return new(key, name, oid, 0, LalaCenter, LalaArena, rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: territory);
    }

    private static BozjaDefinition BuildStatice(bool savage)
    {
        uint oid = savage ? 0x4065u : 0x405Du;
        var key = savage ? "C033SStatice" : "C033NStatice";
        var name = savage ? "零式异闻阿罗阿罗岛·斯塔缇丝" : "异闻阿罗阿罗岛·斯塔缇丝";
        var territory = savage ? SAVAGE_TERRITORY : NORMAL_TERRITORY;
        BozjaRule[] rules =
        [
            new("TrickReload", [35109u, 35110u], BozjaRuleKind.Artillery),
            new("Trapshooting", [36122u, 35161u, 36124u, 35190u, 35162u, 35163u, 35191u, 35192u], BozjaRuleKind.Artillery),
            new(savage ? "STriggerHappy" : "NTriggerHappy", [savage ? 35177u : 35148u], BozjaRuleKind.Aoe, new FanTemplate(40f, 60f * MathConstants.DegToRad)),
            new("RingARingOExplosions", [35165u, 35194u], BozjaRuleKind.Artillery),
            new("Dartboard", [35156u, 36034u, 35185u, 36035u], BozjaRuleKind.Artillery),
            new(savage ? "SSurpriseBalloon" : "NSurpriseBalloon", [savage ? 35179u : 35150u], BozjaRuleKind.Artillery),
            new("BeguilingGlitter", [], BozjaRuleKind.Artillery),
            new("Fireworks", [35167u, 35196u, 35168u, 35197u], BozjaRuleKind.Artillery),
            new("Fireworks1Hints", [], BozjaRuleKind.Artillery),
            new("Fireworks2Hints", [], BozjaRuleKind.Artillery),
            new(savage ? "SFaerieRing" : "NFaerieRing", [savage ? 35187u : 35158u], BozjaRuleKind.Aoe, new DonutTemplate(6f, 12f)),
            new("BurningChains", [], BozjaRuleKind.Artillery),
            new("FireSpread", [35154u, 35321u, 35183u, 35323u], BozjaRuleKind.Artillery),
            new("StaticeTimeline", [35145u, 35174u, 35144u, 35173u, 35146u, 35175u,
                36122u, 35161u, 36124u, 35190u, 35147u, 35176u, 35164u, 35193u,
                36029u, 36032u, 35149u, 35178u, 35171u, 35200u, 35157u, 35186u,
                35166u, 35195u, 36028u, 36031u, 35875u], BozjaRuleKind.Artillery),
        ];
        return new(key, name, oid, 0, StaticeCenter, StaticeArena, rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: territory);
    }

    internal static BozjaDefinition[] Definitions { get; } =
    [
        BuildKetuduke(false), BuildKetuduke(true),
        BuildLala(false), BuildLala(true),
        BuildStatice(false), BuildStatice(true),
    ];
}
