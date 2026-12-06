using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class DawntrailChaoticCatalog
{

    internal const uint Ch01Territory = 1241u;
    internal const uint Ch01PrimaryOid = 0x461Eu;

    internal static readonly Vector3 DefaultCenter = new(100f, 0f, 100f);
    internal static readonly Vector3 Phase1BoundsCenter = new(100f, 0f, 76.28427f);

    internal static readonly IGeometryShape DefaultArena = new CircleGeometry(DefaultCenter, 40f);
    internal static readonly Vector3 Phase1ArenaCenter;
    internal static readonly float Phase1Radius;
    internal static readonly ClipperPolygon Phase1Poly;
    internal static readonly IGeometryShape Phase1Arena;

    internal static readonly float Phase2RadiusWD;
    internal static readonly ClipperPolygon Phase2PolyWD;
    internal static readonly IGeometryShape Phase2ArenaWD;

    internal static readonly float Phase2RadiusND;
    internal static readonly ClipperPolygon Phase2PolyND;
    internal static readonly IGeometryShape Phase2ArenaND;

    internal static readonly ClipperPolygon P1TransitionPoly;
    internal static readonly ClipperPolygon P2TransitionPoly;

    internal static readonly GeometryTemplate BladeOfDarknessDonutCone = new PtDonutSectorTemplate(12f, 60f, 150f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate BladeOfDarknessCone = new FanTemplate(30f, 180f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate GhastlyGloomCross = new DungeonCrossTemplate(40f, 15f);
    internal static readonly GeometryTemplate GhastlyGloomDonut = new DonutTemplate(21f, 40f);
    internal static readonly GeometryTemplate GrimEmbraceForward = RayRectangleTemplate.Symmetric(8f, 8f);
    internal static readonly GeometryTemplate GrimEmbraceBackward = new RectangleTemplate(8f, 8f);
    internal static readonly GeometryTemplate ActivePivotRect = new RectangleTemplate(18f, 80f);
    internal static readonly GeometryTemplate InnerCellSquare = new RectangleTemplate(6f, 6f);
    internal static readonly GeometryTemplate ThirdArtCleaveCone = new FanTemplate(15f, 180f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate ThirdArtSpreadRect = RayRectangleTemplate.Symmetric(5f, 22f);
    internal static readonly GeometryTemplate PhaserCone = new FanTemplate(23f, 60f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate DarkEnergyCone = new FanTemplate(25f, 15f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate DarkDominionDonut = new DonutTemplate(34f, 40f);

    static DawntrailChaoticCatalog()
    {
        Vector2[] diamond =
        [
            new(115f, 63f),
            new(128.28427f, 76.28427f),
            new(100f, 104.56854f),
            new(71.71573f, 76.28427f),
            new(85f, 63f),
        ];

        Phase1Poly = ClipperPolygon.Difference([diamond], [], out Phase1ArenaCenter, out _, out _, out var rawP1Radius);
        Phase1Radius = rawP1Radius / 1.414f;
        Phase1Arena = Phase1Poly.ToArenaGeometry(Phase1ArenaCenter);

        var outerRing = RingRel(40f, 80);
        var innerRing = RingRel(34f, 80);
        var donutClipper = new Clipper64 { PreserveCollinear = false };
        donutClipper.AddSubject([ClipperPolygon.ToPath64(outerRing)]);
        donutClipper.AddClip([ClipperPolygon.ToPath64(innerRing)]);
        var donutPaths = new Paths64();
        donutClipper.Execute(ClipType.Difference, FillRule.NonZero, donutPaths);

        Vector2[][] phase2NdContours =
        [
            RectContour(new(0f, 0f, 15f), 24f, 3f),
            RectContour(new(0f, 0f, -15f), 24f, 3f),
            RectContour(new(15f, 0f, 0f), 3f, 24f),
            RectContour(new(-15f, 0f, 0f), 3f, 24f),
            RectContour(new(26.5f, 0f, 0f), 7.5f, 7.5f),
            RectContour(new(-26.5f, 0f, 0f), 7.5f, 7.5f),
        ];

        var ndPaths = new Paths64();
        foreach (var rect in phase2NdContours)
            ndPaths.AddRange(ClipperPolygon.Simplify([rect]));

        var wdUnion = new Clipper64 { PreserveCollinear = false };
        wdUnion.AddSubject(donutPaths);
        wdUnion.AddSubject(ndPaths);
        var wdUnionPaths = new Paths64();
        wdUnion.Execute(ClipType.Union, FillRule.NonZero, wdUnionPaths);

        var blockers = GenerateIntersectionBlockersRel();
        var blockerPaths = new Paths64();
        foreach (var blocker in blockers)
            blockerPaths.AddRange(ClipperPolygon.Simplify([blocker]));

        (Phase2PolyWD, _, Phase2RadiusWD) = BuildRelPolygon(wdUnionPaths, blockerPaths, DefaultCenter);
        Phase2ArenaWD = Phase2PolyWD.ToArenaGeometry(DefaultCenter);

        var ndClip = new Paths64(blockerPaths.Count + donutPaths.Count);
        ndClip.AddRange(blockerPaths);
        ndClip.AddRange(donutPaths);
        (Phase2PolyND, _, Phase2RadiusND) = BuildRelPolygon(ndPaths, ndClip, DefaultCenter);
        Phase2ArenaND = Phase2PolyND.ToArenaGeometry(DefaultCenter);

        var defaultSquareRel = RectContour(Vector3.Zero, 40f, 40f);
        var diamondRel = diamond.Select(v => new Vector2(v.X - DefaultCenter.X, v.Y - DefaultCenter.Z)).ToArray();
        P1TransitionPoly = ClipperPolygon.Difference([defaultSquareRel], [diamondRel], out _, out _, out _, out _);

        var defaultSquarePaths = ClipperPolygon.Simplify([defaultSquareRel]);
        (P2TransitionPoly, _, _) = BuildRelPolygon(defaultSquarePaths, wdUnionPaths, DefaultCenter);
    }

    private static Vector2[] RingRel(float radius, int edges)
    {
        var inc = MathF.Tau / edges;
        var pts = new Vector2[edges];
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = ((float, float))Math.SinCos(i * inc);
            pts[i] = new(radius * sin, radius * cos);
        }
        return pts;
    }

    private static List<Vector2[]> GenerateIntersectionBlockersRel()
    {
        float[] dirsX = [MathF.Sqrt(0.5f), MathF.Sqrt(0.5f), -MathF.Sqrt(0.5f), -MathF.Sqrt(0.5f)];
        float[] dirsZ = [MathF.Sqrt(0.5f), -MathF.Sqrt(0.5f), MathF.Sqrt(0.5f), -MathF.Sqrt(0.5f)];
        Vector3[] anchors = [new(-15f, 0f, -15f), new(15f, 0f, -15f), new(15f, 0f, 15f), new(-15f, 0f, 15f)];
        var dist = 3f * MathF.Sqrt(2f);
        var a45 = 45f * MathConstants.DegToRad;
        var list = new List<Vector2[]>(16);
        for (var i = 0; i < anchors.Length; ++i)
            for (var j = 0; j < dirsX.Length; ++j)
                list.Add(RectContour(anchors[i] + new Vector3(dist * dirsX[j], 0f, dist * dirsZ[j]), 1f, 1f, a45));
        return list;
    }

    private static Vector2[] RectContour(Vector3 center, float halfWidth, float halfDepth, float rotRad = 0f)
    {
        var (sin, cos) = ((float, float))Math.SinCos(rotRad);
        Vector2 Corner(float lx, float lz) => new(center.X + cos * lx + sin * lz, center.Z - sin * lx + cos * lz);
        return [Corner(-halfWidth, -halfDepth), Corner(-halfWidth, halfDepth), Corner(halfWidth, halfDepth), Corner(halfWidth, -halfDepth)];
    }

    private static (ClipperPolygon Poly, Vector3 Center, float Radius) BuildRelPolygon(
        Paths64 subject, Paths64 clip, Vector3 fixedCenter)
    {
        var c = new Clipper64 { PreserveCollinear = false };
        c.AddSubject(subject);
        c.AddClip(clip);
        var tree = new PolyTree64();
        c.Execute(ClipType.Difference, FillRule.NonZero, tree);

        var parts = new List<ClipperPolygon.Part>();
        static Vector2[] ToVerts(Path64 path)
        {
            var arr = new Vector2[path.Count];
            for (var i = 0; i < path.Count; ++i)
                arr[i] = new((float)(path[i].X * ClipperPolygon.InvScale), (float)(path[i].Y * ClipperPolygon.InvScale));
            return arr;
        }
        static void Collect(PolyPath64 node, List<ClipperPolygon.Part> dst)
        {
            for (var i = 0; i < node.Count; ++i)
            {
                var ext = node[i];
                var holes = new Vector2[ext.Count][];
                for (var j = 0; j < ext.Count; ++j)
                {
                    holes[j] = ToVerts(ext[j].Polygon!);
                    Collect(ext[j], dst);
                }
                dst.Add(new(ToVerts(ext.Polygon!), holes));
            }
        }
        Collect(tree, parts);
        var poly = new ClipperPolygon([.. parts]);
        var maxX = poly.IsEmpty ? 0f : MathF.Max(MathF.Abs(poly.Max.X), MathF.Abs(poly.Min.X));
        var maxZ = poly.IsEmpty ? 0f : MathF.Max(MathF.Abs(poly.Max.Y), MathF.Abs(poly.Min.Y));
        return (poly, fixedCenter, MathF.Max(maxX, maxZ));
    }

    internal static float ExtraCastTime(uint actionId) => actionId switch
    {
        40443u or 40445u or 40447u or 40512u or 40515u or 40524u
            or 40457u or 40459u or 40461u or 40464u or 40477u => 0.7f,
        40527u or 40529u => 1.0f,
        40480u or 40483u => 0.4f,
        40495u or 40496u => 2.0f,
        40467u or 40469u => 0.5f,
        _ => 0f,
    };

    internal static readonly BozjaDefinition Ch01CloudOfDarkness = new(
        "Ch01CloudOfDarkness",
        "暗黑之云",
        Ch01PrimaryOid,
        0,
        DefaultCenter,
        DefaultArena,
        [
            new("ArenaChanges", [40456u], BozjaRuleKind.Artillery),
            new("BladeOfDarkness", [40444u, 40446u, 40448u], BozjaRuleKind.Artillery),
            new("GrimEmbraceBait", [], BozjaRuleKind.Artillery),
            new("GrimEmbraceAOE", [40508u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8f, 8f)),
            new("RazingVolleyParticleBeam", [40511u], BozjaRuleKind.Artillery),
            new("EnaeroEndeath", [40524u, 40515u, 40532u, 40531u, 40444u, 40446u, 40448u], BozjaRuleKind.Artillery),
            new("EndeathAOE", [40517u, 40518u, 40520u, 40521u, 40515u, 40531u], BozjaRuleKind.Artillery),
            new("EnaeroAOE", [40523u, 40526u, 40524u, 40532u], BozjaRuleKind.Artillery),
            new("Flare", [], BozjaRuleKind.Artillery),
            new("UnholyDarkness", [], BozjaRuleKind.Artillery),
            new("Break", [40527u, 40529u, 40528u, 40530u], BozjaRuleKind.Artillery),
            new("RapidSequenceParticleBeam", [40512u], BozjaRuleKind.Artillery),
            new("StygianShadow", [], BozjaRuleKind.Artillery),
            new("Phase2AIHints", [], BozjaRuleKind.Artillery),
            new("Atomos", [], BozjaRuleKind.Artillery),
            new("Phase2InnerCells", [], BozjaRuleKind.Artillery),
            new("DarkEnergyParticleBeam", [], BozjaRuleKind.Artillery),
            new("ThirdArtOfDarknessCleave", [], BozjaRuleKind.Artillery),
            new("ThirdArtOfDarknessHyperFocusedParticleBeam", [], BozjaRuleKind.Artillery),
            new("ThirdArtOfDarknessMultiProngedParticleBeam", [], BozjaRuleKind.Artillery),
            new("ParticleConcentration", [], BozjaRuleKind.Artillery),
            new("GhastlyGloomCross", [40458u], BozjaRuleKind.Aoe, GhastlyGloomCross),
            new("GhastlyGloomDonut", [40460u], BozjaRuleKind.Aoe, GhastlyGloomDonut),
            new("CurseOfDarkness", [], BozjaRuleKind.Artillery),
            new("EvilSeedBait", [], BozjaRuleKind.Artillery),
            new("EvilSeedAOE", [40491u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("EvilSeedVoidzone", [], BozjaRuleKind.Artillery),
            new("ThornyVine", [], BozjaRuleKind.Artillery),
            new("FloodOfDarknessAdd", [40503u], BozjaRuleKind.Artillery),
            new("ChaosCondensedParticleBeam", [40461u], BozjaRuleKind.Artillery),
            new("DiffusiveForceParticleBeam", [40464u], BozjaRuleKind.Artillery),
            new("ActivePivotParticleBeam", [40467u, 40469u], BozjaRuleKind.Artillery),
            new("Phaser", [40497u], BozjaRuleKind.Artillery),
            new("Excruciate", [40502u], BozjaRuleKind.Artillery),
            new("LoomingChaos", [], BozjaRuleKind.Artillery),
            new("FeintParticleBeam", [40478u], BozjaRuleKind.Artillery),
        ],
        Territory: Ch01Territory,
        PullRadius: 40f,
        SampleRadius: 40f);
}
