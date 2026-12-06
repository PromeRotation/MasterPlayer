using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class EndwalkerMsqSoloCatalog
{

    internal static readonly Vector3 EndwalkerCenter = new(100f, 0f, 100f);
    internal static readonly IGeometryShape EndwalkerArena = new RectangleGeometry(EndwalkerCenter, 0f, 39f, 39f);

    internal static readonly Vector3 WorthyCenter = new(-630f, 0f, 72f);
    internal static readonly ClipperPolygon WorthyStartPoly;
    internal static readonly ClipperPolygon WorthyDefaultPoly;
    internal static readonly IGeometryShape WorthyStartArena;
    internal static readonly IGeometryShape WorthyDefaultArena;

    internal static readonly BozjaDefinition EndwalkerQuest;
    internal static readonly BozjaDefinition WorthyOfHisBack;
    internal static readonly BozjaDefinition[] Definitions;

    static EndwalkerMsqSoloCatalog()
    {
        WorthyStartPoly = ClipperPolygon.Difference([PolygonVertices(WorthyCenter, 24.5f, 20)], [],
            out _, out _, out _, out _);
        WorthyDefaultPoly = ClipperPolygon.Difference([PolygonVertices(WorthyCenter, 20f, 20)], [],
            out _, out _, out _, out _);
        WorthyStartArena = WorthyStartPoly.ToArenaGeometry(WorthyCenter);
        WorthyDefaultArena = WorthyDefaultPoly.ToArenaGeometry(WorthyCenter);

        EndwalkerQuest = new("EndwalkerQuest", "晓月之终途", 0x3364u, 0,
            EndwalkerCenter, EndwalkerArena,
        [
            new("Megaflare", [26919u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("TidalWave", [26918u], BozjaRuleKind.Artillery),
            new("Puddles", [26922u], BozjaRuleKind.Artillery),
            new("JudgementBolt", [26921u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Hellfire", [26923u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("AkhMorn", [26924u, 26925u], BozjaRuleKind.Artillery),
            new("StarBeyondStars", [26929u], BozjaRuleKind.Aoe, new FanTemplate(50f, 2f * (15f * MathConstants.DegToRad)), MaxCasts: 6),
            new("TheEdgeUnbound", [26962u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("WyrmsTongue", [26931u], BozjaRuleKind.Aoe, new FanTemplate(40f, 2f * (30f * MathConstants.DegToRad))),
            new("NineNightsAvatar", [26963u], BozjaRuleKind.Artillery, new CircleTemplate(10f)),
            new("NineNightsHelpers", [26964u], BozjaRuleKind.Aoe, new CircleTemplate(10f), MaxDangerColor: 2, MaxCasts: 6),
            new("VeilAsunder", [26933u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("Exaflare", [26935u, 26936u], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("DiamondDust", [26938u], BozjaRuleKind.Artillery, GlobalHint: true, Hint: "Raidwide. Turns floor to ice."),
            new("DeadGaze", [26968u], BozjaRuleKind.Gaze),
            new("MortalCoil", [26966u], BozjaRuleKind.Aoe, new DonutTemplate(8f, 20f)),
            new("TidalWave2", [26940u], BozjaRuleKind.Artillery),
            new("AetherialRay", [26944u, 26945u], BozjaRuleKind.Artillery),
            new("SilveredEdge", [26946u, 26947u], BozjaRuleKind.Artillery),
            new("SwiftAsShadow", [26948u], BozjaRuleKind.Charge, RayRectangleTemplate.Symmetric(2f, 0f)),
            new("Candlewick", [26949u, 26950u], BozjaRuleKind.Artillery),
            new("Extinguishment", [26952u], BozjaRuleKind.Aoe, new DonutTemplate(10f, 30f)),
            new("UnmovingDvenadkatik", [26956u], BozjaRuleKind.Aoe, new FanTemplate(50f, 2f * (15f * MathConstants.DegToRad)), MaxDangerColor: 2, MaxCasts: 6),
            new("TheEdgeUnbound2", [26957u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: 1013);

        WorthyOfHisBack = new("WorthyOfHisBack", "上一任阿谢姆的教导", 0x342Cu, 0,
            WorthyCenter, WorthyStartArena,
        [
            new("ArenaChange", [25597u], BozjaRuleKind.Artillery, new DonutTemplate(20f, 25f)),
            new("Kleos", [25597u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("TrueAeroIV", [25615u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("TrueHolyRaidwide", [25619u], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("CrepuscularRay", [25595u], BozjaRuleKind.Charge, RayRectangleTemplate.Symmetric(8f, 0f)),
            new("CircumzenithalArc", [28466u, 28376u], BozjaRuleKind.Artillery, new FanTemplate(40f, 2f * (90f * MathConstants.DegToRad))),
            new("CircleOfBrilliance", [25602u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("Enomotos", [25603u, 25604u], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("EpeaPteroenta", [25605u, 25607u], BozjaRuleKind.Artillery, new FanTemplate(20f, 2f * (60f * MathConstants.DegToRad))),
            new("ParhelionDonut", [25612u, 25613u, 25614u], BozjaRuleKind.Artillery),
            new("ParhelionCone", [25610u, 25611u], BozjaRuleKind.Artillery, new FanTemplate(20f, 2f * (22.5f * MathConstants.DegToRad))),
            new("Windage", [25616u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("AfflatusAzem", [25617u, 25618u], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("WindageSlow", [28116u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("TrueHoly", [25619u], BozjaRuleKind.Artillery),
            new("TrueStoneIV", [25621u], BozjaRuleKind.Aoe, new CircleTemplate(10f), MaxCasts: 7),
            new("EnomotosSmall", [28392u], BozjaRuleKind.Aoe, new CircleTemplate(4f)),
            new("Adds", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 24.5f, Territory: 1014);

        Definitions = [EndwalkerQuest, WorthyOfHisBack];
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
