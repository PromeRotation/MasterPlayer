using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ThaleiaCatalog
{
    internal static readonly Vector3 LlymlaenDefaultCenter = new(0f, 0f, -900f);
    internal static readonly IGeometryShape LlymlaenDefaultArena = new RectangleGeometry(LlymlaenDefaultCenter, 0f, 38f, 58f);
    internal static readonly ClipperPolygon LlymlaenEastCorridorPoly;
    internal static readonly ClipperPolygon LlymlaenWestCorridorPoly;
    internal static readonly ClipperPolygon LlymlaenEastCorridorShrinkPoly;
    internal static readonly ClipperPolygon LlymlaenWestCorridorShrinkPoly;
    internal static readonly Vector3 LlymlaenEastCorridorCenter;
    internal static readonly Vector3 LlymlaenWestCorridorCenter;
    internal static readonly float LlymlaenCorridorRadius;

    internal static readonly Vector3 OschonCenter = new(0f, 0f, 750f);
    internal static readonly IGeometryShape OschonP1Arena = new RectangleGeometry(OschonCenter, 0f, 50f, 50f);
    internal static readonly IGeometryShape OschonP2Arena = new RectangleGeometry(OschonCenter, 0f, 40f, 40f);

    internal static readonly Vector3 EulogiaCenter = new(945f, 0f, -945f);
    internal static readonly IGeometryShape EulogiaBigArena = new CircleGeometry(EulogiaCenter, 35f);
    internal static readonly IGeometryShape EulogiaSmallCircleArena = new CircleGeometry(EulogiaCenter, 30f);
    internal static readonly IGeometryShape EulogiaSquareArena = new RectangleGeometry(EulogiaCenter, 0f, 48f, 48f);
    internal static readonly ClipperPolygon EulogiaTransitionSquarePoly;

    static ThaleiaCatalog()
    {
        var baseRect = ThaleiaPolygonHelpers.RectVertices(new(0f, -900f), 19f, 29f);
        var eastWing = ThaleiaPolygonHelpers.RectVertices(new(39f, -900f), 40f, 10f);
        var westWing = ThaleiaPolygonHelpers.RectVertices(new(-39f, -900f), 40f, 10f);

        LlymlaenEastCorridorPoly = ClipperPolygon.Difference([baseRect, eastWing], [], out LlymlaenEastCorridorCenter, out _, out _, out var eastMax);
        LlymlaenWestCorridorPoly = ClipperPolygon.Difference([baseRect, westWing], [], out LlymlaenWestCorridorCenter, out _, out _, out _);
        LlymlaenCorridorRadius = eastMax / 1.5f;
        LlymlaenEastCorridorShrinkPoly = LlymlaenEastCorridorPoly.Offset(-1f);
        LlymlaenWestCorridorShrinkPoly = LlymlaenWestCorridorPoly.Offset(-1f);

        EulogiaTransitionSquarePoly = JeunoClipperHelper.BuildRelative(EulogiaCenter,
            [ThaleiaPolygonHelpers.RectVertices(new(945f, -945f), 30f, 30f)],
            [ThaleiaPolygonHelpers.RectVertices(new(945f, -945f), 24f, 24f)]);
    }

    internal static float LlymlaenExtraCastTime(uint aid) => aid switch
    {
        34830u => 1f,
        34849u or 34850u or 34851u => 2f,
        _ => 0f,
    };

    internal static float OschonExtraCastTime(uint aid) => aid switch
    {
        35225u or 35227u or 35247u or 35228u or 35226u => 1f,
        35213u or 35214u => 3.5f,
        35235u or 35241u or 35242u or 35236u => 0.5f,
        _ => 0f,
    };

    internal static float EulogiaExtraCastTime(uint aid) => aid switch
    {
        35387u or 36076u or 35403u or 35406u => 1f,
        35415u or 35416u => 1.3f,
        35372u => 2f,
        _ => 0f,
    };

    internal static readonly BozjaDefinition Llymlaen = new("A32Llymlaen", "荣华神域塔利亚2·利姆莱茵", 0x4024, 0,
        LlymlaenDefaultCenter, LlymlaenDefaultArena,
        [
            new("WindRose", [34828u], BozjaRuleKind.Aoe, new CircleTemplate(12f)),
            new("SeafoamSpiral", [34829u], BozjaRuleKind.Aoe, new DonutTemplate(6f, 70f)),
            new("DeepDiveNormal", [34841u], BozjaRuleKind.Stack, new CircleTemplate(6f), MinStackSize: 8),
            new("Stormwhorl", [34846u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("Stormwinds", [34847u], BozjaRuleKind.Spread, new CircleTemplate(6f)),
            new("Maelstrom", [34858u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("Godsbane", [35948u], BozjaRuleKind.CastCounter),
            new("DeepDiveHardWater", [34868u], BozjaRuleKind.Stack, new CircleTemplate(6f)),
            new("Strait", [34897u, 34898u], BozjaRuleKind.Aoe, new FanTemplate(100f, MathF.PI)),
            new("DireStraits", [36045u, 36046u, 34831u, 34832u], BozjaRuleKind.Artillery),
            new("NavigatorsTridentAOE", [34833u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 40f)),
            new("NavigatorsTridentKnockback", [34833u], BozjaRuleKind.Artillery),
            new("SurgingWaveCorridor", [], BozjaRuleKind.Artillery),
            new("SurgingWaveAOE", [34835u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("SurgingWaveShockwave", [34836u], BozjaRuleKind.Artillery),
            new("SurgingWaveSeaFoam", [], BozjaRuleKind.Artillery),
            new("SurgingWaveFrothingSea", [34826u], BozjaRuleKind.Artillery),
            new("ToTheLast", [34838u, 34840u], BozjaRuleKind.Artillery),
            new("TorrentialTridentLanding", [34843u], BozjaRuleKind.CastCounter),
            new("TorrentialTridentAOE", [34843u, 34844u], BozjaRuleKind.Artillery),
            new("SerpentsTide", [34853u, 34854u, 34855u, 34856u, 34857u], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 29f, Territory: 1178);

    internal static readonly BozjaDefinition Oschon = new("A33Oschon", "荣华神域塔利亚3·奥修昂", 0x406D, 0,
        OschonCenter, OschonP1Arena,
        [
            new("P1SuddenDownpour", [36026u], BozjaRuleKind.CastCounter),
            new("P1TrekShotN", [35215u], BozjaRuleKind.Aoe, new FanTemplate(65f, 2f * 60f * (MathF.PI / 180f))),
            new("P1TrekShotS", [35908u], BozjaRuleKind.Aoe, new FanTemplate(65f, 2f * 60f * (MathF.PI / 180f))),
            new("P1SwingingDraw", [35210u, 35211u, 35212u], BozjaRuleKind.Artillery),
            new("P1FlintedFoehn", [35237u], BozjaRuleKind.Artillery),
            new("P1SoaringMinuet1", [36110u], BozjaRuleKind.Aoe, new FanTemplate(65f, 2f * 135f * (MathF.PI / 180f))),
            new("P1SoaringMinuet2", [35220u], BozjaRuleKind.Aoe, new FanTemplate(65f, 2f * 135f * (MathF.PI / 180f))),
            new("P1Arrow", [35229u], BozjaRuleKind.CircleBait, new CircleTemplate(6f)),
            new("P1Downhill", [35233u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("P1ClimbingShot", [35216u, 35217u, 35218u, 35219u], BozjaRuleKind.Artillery),
            new("P2MovingMountains", [36067u], BozjaRuleKind.CastCounter),
            new("P2PeakPeril", [36068u], BozjaRuleKind.CastCounter),
            new("P2Shockwave", [35240u], BozjaRuleKind.CastCounter),
            new("P2PitonPull", [35243u], BozjaRuleKind.Aoe, new CircleTemplate(22f)),
            new("P2Altitude", [35249u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("P2FlintedFoehn", [35238u], BozjaRuleKind.Artillery),
            new("P2WanderingShot", [36086u, 36087u, 35244u, 35245u, 35246u], BozjaRuleKind.Artillery),
            new("P2Arrow", [35230u], BozjaRuleKind.CircleBait, new CircleTemplate(10f)),
            new("P2ArrowTrail", [35251u, 35252u], BozjaRuleKind.Artillery),
            new("P2DownhillArrowTrailDownhill", [35909u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("P2WanderingVolleyDownhill", [35234u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
            new("P2WanderingVolleyKnockback", [35244u, 35245u], BozjaRuleKind.Artillery),
            new("P2WanderingVolleyAOE", [35244u, 35245u], BozjaRuleKind.Artillery),
            new("P2SuddenDownpour", [36027u], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 25f, Territory: 1178);

    internal static readonly BozjaDefinition Eulogia = new("A34Eulogia", "荣华神域塔利亚4·欧罗基亚", 0x4086, 0,
        EulogiaCenter, EulogiaBigArena,
        [
            new("ArenaChanges", [35395u, 35375u], BozjaRuleKind.Artillery),
            new("Sunbeam", [35329u], BozjaRuleKind.CircleBait, new CircleTemplate(6f)),
            new("DestructiveBolt", [36093u], BozjaRuleKind.Stack, new CircleTemplate(6f), MinStackSize: 8),
            new("HandOfTheDestroyer", [35401u, 35402u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(40f, 90f)),
            new("SoaringMinuet", [35433u], BozjaRuleKind.Aoe, new FanTemplate(40f, 2f * 135f * (MathF.PI / 180f))),
            new("EudaimonEorzea", [36091u], BozjaRuleKind.CastCounter),
            new("Quintessence", [35338u, 35339u, 35340u, 35341u, 35342u, 35343u, 35344u, 35345u, 35346u, 35354u, 35355u, 35356u, 36069u, 36070u, 36071u, 36072u, 36073u, 36074u], BozjaRuleKind.Artillery),
            new("LovesLight", [35379u, 35380u, 35381u, 35382u], BozjaRuleKind.Artillery),
            new("SolarFans", [35388u], BozjaRuleKind.Charge, RayRectangleTemplate.Symmetric(10f, 100f)),
            new("RadiantRhythm", [35388u, 35391u], BozjaRuleKind.Artillery),
            new("RadiantFlourish", [35388u, 35393u], BozjaRuleKind.Artillery),
            new("Hydrostasis", [35384u, 35385u, 35386u], BozjaRuleKind.Artillery),
            new("Hieroglyphika", [35396u], BozjaRuleKind.Artillery),
            new("MatronsBreath", [35404u, 35405u], BozjaRuleKind.Artillery),
            new("TorrentialTrident", [35407u, 35408u], BozjaRuleKind.Artillery),
            new("ByregotStrikeJump", [35410u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
            new("ByregotStrikeKnockback", [35411u], BozjaRuleKind.Artillery),
            new("ByregotStrikeCone", [35412u], BozjaRuleKind.Aoe, new FanTemplate(90f, 2f * 22.5f * (MathF.PI / 180f))),
            new("ThousandfoldThrust", [35417u, 35418u], BozjaRuleKind.Artillery),
            new("AsAboveSoBelow", [36096u, 36097u, 36098u, 36099u], BozjaRuleKind.Artillery),
            new("ClimbingShot", [36106u, 36107u, 35429u, 35430u, 35431u, 35432u], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 35f, Territory: 1178);
}
