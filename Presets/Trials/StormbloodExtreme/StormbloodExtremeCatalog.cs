using System.Numerics;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class StormbloodExtremeCatalog
{

    // --- Ex6Byakko ---
    internal static readonly Vector3 ByakkoCenter = Vector3.Zero;
    internal static readonly ClipperPolygon ByakkoNormalPoly;
    internal static readonly IGeometryShape ByakkoNormalArena;
    internal static readonly ClipperPolygon ByakkoIntermissionPoly;
    internal static readonly IGeometryShape ByakkoIntermissionArena;

    // --- Ex7Suzaku ---
    internal static readonly Vector3 SuzakuCenter = new(100f, 0f, 100f);
    internal static readonly ClipperPolygon SuzakuPhase1Poly;
    internal static readonly IGeometryShape SuzakuPhase1Arena;
    internal static readonly ClipperPolygon SuzakuPhase2Poly;
    internal static readonly IGeometryShape SuzakuPhase2Arena;

    // --- Ex8Seiryu ---
    internal static readonly Vector3 SeiryuCenter = new(100f, 0f, 100f);
    internal static readonly ClipperPolygon SeiryuPhase1Poly;
    internal static readonly IGeometryShape SeiryuPhase1Arena;
    internal static readonly ClipperPolygon SeiryuPhase2Poly;
    internal static readonly IGeometryShape SeiryuPhase2Arena;
    internal static readonly ClipperPolygon SeiryuPhase2WaterPoly;
    internal static readonly IGeometryShape SeiryuPhase2WaterArena;

    static StormbloodExtremeCatalog()
    {
        ByakkoNormalPoly = ClipperPolygon.Difference([PolygonVertices(new(0f, 0f), 19.5f, 48)], [],
            out _, out _, out _, out _);
        ByakkoNormalArena = ByakkoNormalPoly.ToArenaGeometry(ByakkoCenter);
        ByakkoIntermissionPoly = ClipperPolygon.Difference([PolygonVertices(new(0f, 0f), 15f, 48)], [],
            out _, out _, out _, out _);
        ByakkoIntermissionArena = ByakkoIntermissionPoly.ToArenaGeometry(ByakkoCenter);

        SuzakuPhase1Poly = ClipperPolygon.Difference([PolygonVertices(new(100f, 100f), 19.5f, 80)], [],
            out _, out _, out _, out _);
        SuzakuPhase1Arena = SuzakuPhase1Poly.ToArenaGeometry(SuzakuCenter);
        SuzakuPhase2Poly = ClipperPolygon.Difference(
            [PolygonVertices(new(100f, 100f), 20f, 80)],
            [PolygonVertices(new(100f, 100f), 3.5f, 80)],
            out _, out _, out _, out _);
        SuzakuPhase2Arena = SuzakuPhase2Poly.ToArenaGeometry(SuzakuCenter);

        SeiryuPhase1Poly = ClipperPolygon.Difference([PolygonVertices(new(100f, 100f), 19.5f, 48)], [],
            out _, out _, out _, out _);
        SeiryuPhase1Arena = SeiryuPhase1Poly.ToArenaGeometry(SeiryuCenter);
        SeiryuPhase2Poly = ClipperPolygon.Difference([PolygonVertices(new(100f, 100f), 20f, 48)], [],
            out _, out _, out _, out _);
        SeiryuPhase2Arena = SeiryuPhase2Poly.ToArenaGeometry(SeiryuCenter);
        SeiryuPhase2WaterPoly = ClipperPolygon.Difference([PolygonVertices(new(100f, 100f), 44.5f, 48)], [],
            out _, out _, out _, out _);
        SeiryuPhase2WaterArena = SeiryuPhase2WaterPoly.ToArenaGeometry(SeiryuCenter);

        Ex6Byakko = new("Ex6Byakko", "白虎诗魂战", 0x20F3, 0,
            ByakkoCenter, ByakkoNormalArena,
        [
            new("StormPulseRepeat", [10564], BozjaRuleKind.Artillery),
            new("HeavenlyStrike", [10202], BozjaRuleKind.Artillery, new CircleTemplate(3f)),
            new("FireAndLightningBoss", [10201], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20f, 54.3f)),
            new("FireAndLightningAdd", [10206], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20f, 54.75f)),
            new("SteelClaw", [10207], BozjaRuleKind.Artillery, new FanTemplate(17.75f, 120f * MathConstants.DegToRad)),
            new("WhiteHerald", [10234], BozjaRuleKind.Artillery, new CircleTemplate(15f)),
            new("DistantClap", [10205], BozjaRuleKind.Aoe, new DonutTemplate(4f, 25f)),
            new("SweepTheLegBoss", [10203], BozjaRuleKind.Aoe, new FanTemplate(28.3f, 270f * MathConstants.DegToRad)),
            new("StateOfShock", [10070], BozjaRuleKind.Artillery),
            new("HighestStakes", [10211], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("UnrelentingAnguish", [], BozjaRuleKind.Artillery, new CircleTemplate(2f)),
            new("OminousWind", [], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("AratamaPuddleBait", [9821], BozjaRuleKind.Artillery, new CircleTemplate(4f)),
            new("AratamaPuddleVoidzone", [], BozjaRuleKind.Artillery, new CircleTemplate(4f)),
            new("VoiceOfThunder", [], BozjaRuleKind.Artillery, new CircleTemplate(2f)),
            new("Intermission", [], BozjaRuleKind.Artillery),
            new("IntermissionOrbAratama", [10224], BozjaRuleKind.Artillery, new CircleTemplate(2f)),
            new("IntermissionSweepTheLeg", [10228], BozjaRuleKind.Aoe, new DonutTemplate(5f, 25f)),
            new("ImperialGuard", [10225], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5f, 44.75f)),
            new("FellSwoop", [10235], BozjaRuleKind.Artillery),
            new("HundredfoldHavoc", [10213, 10214], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("GaleForce", [10216], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("VacuumClaw", [10217], BozjaRuleKind.Artillery, new CircleTemplate(12f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: 758);

        Ex7Suzaku = new("Ex7Suzaku", "朱雀诗魂战", 0x2464, 0,
            SuzakuCenter, SuzakuPhase1Arena,
        [
            new("Rout", [13040], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6f, 55f)),
            new("FleetingSummer", [13011], BozjaRuleKind.Aoe, new FanTemplate(40f, 90f * MathConstants.DegToRad)),
            new("WellOfFlame", [13025], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20f, 41f)),
            new("ScathingNet", [12867], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("PhantomFlurryTB", [13020, 13021, 12863], BozjaRuleKind.Artillery),
            new("PhantomFlurryAOE", [13022], BozjaRuleKind.Aoe, new FanTemplate(41f, 180f * MathConstants.DegToRad)),
            new("RekindleP1", [13024], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("RekindleP2", [13024], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("ScarletPlumeTailFeather", [13012], BozjaRuleKind.Artillery, new CircleTemplate(9f)),
            new("RapturousEchoTowers", [], BozjaRuleKind.Artillery, new CircleTemplate(1f)),
            new("ScarletMelody", [], BozjaRuleKind.Artillery),
            new("ArenaChange", [13017], BozjaRuleKind.Artillery, new CircleTemplate(3.5f)),
            new("MesmerizingMelody", [13018], BozjaRuleKind.Artillery),
            new("RuthlessRefrain", [13019], BozjaRuleKind.Artillery),
            new("Hotspot", [13026], BozjaRuleKind.Artillery, new FanTemplate(21f, 90f * MathConstants.DegToRad)),
            new("PayThePiperRegular", [], BozjaRuleKind.Artillery),
            new("PayThePiperHotspotCombo", [], BozjaRuleKind.Artillery),
            new("IncandescentInterlude", [13029, 12860], BozjaRuleKind.Artillery, new CircleTemplate(4f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: 811);

        Ex8Seiryu = new("Ex8Seiryu", "青龙诗魂战", 0x25EC, 0,
            SeiryuCenter, SeiryuPhase1Arena,
        [
            new("FifthElement", [14275], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SerpentDescendingSpread", [14301], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("SerpentsDescendingAOE", [14302], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("FortuneCalamityBladeSigil", [14306, 14307], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(4f, 50.5f)),
            new("OnmyoSerpentEyeSigil", [14849, 14851, 14854, 14853, 14852], BozjaRuleKind.Artillery),
            new("Cursekeeper", [14290, 14292], BozjaRuleKind.Artillery, new CircleTemplate(4f)),
            new("KarmicCurse", [14291], BozjaRuleKind.Artillery),
            new("BlueBolt", [14319, 14320], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(5f, 83f)),
            new("BlueBoltStretch", [], BozjaRuleKind.Artillery),
            new("RedRush", [14321], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(5f, 82.6f)),
            new("RedRushKnockback", [], BozjaRuleKind.Artillery),
            new("HundredTonzeSwing", [14317], BozjaRuleKind.Aoe, new CircleTemplate(16f)),
            new("Kanabo", [14318], BozjaRuleKind.Artillery, new FanTemplate(45f, 60f * MathConstants.DegToRad)),
            new("YamaKagura", [15393], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6f, 60f)),
            new("Adds", [], BozjaRuleKind.Artillery),
            new("StrengthOfSpirit", [14281], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Stoneskin", [14324], BozjaRuleKind.Interrupt),
            new("GreatTyphoonCone", [14328], BozjaRuleKind.Artillery, new PtDonutSectorTemplate(20f, 45f, 30f * MathConstants.DegToRad)),
            new("GreatTyphoonDonut", [14329, 14330, 14331], BozjaRuleKind.Artillery),
            new("ArenaChanges", [], BozjaRuleKind.Artillery),
            new("CoursingRiverForceOfNature", [14326, 14315], BozjaRuleKind.Artillery),
            new("Handprint", [14312], BozjaRuleKind.Aoe, new FanTemplate(40f, 180f * MathConstants.DegToRad)),
            new("ForceOfNatureAOE", [14314], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("ForbiddenArts", [14277, 14279, 14280, 15394, 15395], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(8f, 84.4f)),
            new("SerpentAscending", [14303, 14304], BozjaRuleKind.Artillery, new CircleTemplate(3f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: 825);

        Definitions =
        [
            Ex6Byakko,
            Ex7Suzaku,
            Ex8Seiryu,
        ];
    }

    internal static readonly BozjaDefinition Ex6Byakko;
    internal static readonly BozjaDefinition Ex7Suzaku;
    internal static readonly BozjaDefinition Ex8Seiryu;
    internal static readonly BozjaDefinition[] Definitions;

    private static Vector2[] PolygonVertices(Vector2 center, float radius, int edges)
    {
        var angleInc = (MathF.PI * 2f) / edges;
        var verts = new Vector2[edges];
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = ((float, float))Math.SinCos(i * angleInc);
            verts[i] = new(radius * sin + center.X, radius * cos + center.Y);
        }
        return verts;
    }
}
