using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class DawntrailSavageCatalog
{
    internal static readonly Vector3 Center = new(100f, 0f, 100f);

    // M01S Black Cat (Same 4x4 grid as M01N, Offset: -1f)
    internal static readonly (IGeometryShape Shape, Vector3 Center, float Radius, ClipperPolygon Polygon, ClipperPolygon InsetPolygon) M01SDefaultBoundsData
        = BlackCatNormalArena.Build(0u);
    internal static readonly IGeometryShape M01SDefaultArena = M01SDefaultBoundsData.Shape;
    internal static readonly Vector3 M01SDefaultCenter = M01SDefaultBoundsData.Center;
    internal static readonly float M01SDefaultRadius = M01SDefaultBoundsData.Radius;

    // M02S Honey B. Lovely
    internal static readonly IGeometryShape M02SArena = new CircleGeometry(Center, 20f);

    // M03S Brute Bomber (Square(15) & Fusefield Square(15) - Polygon(center, 5, 80))
    internal static readonly ClipperPolygon M03SDefaultPoly;
    internal static readonly IGeometryShape M03SDefaultArena;
    internal static readonly ClipperPolygon M03SFuseFieldPoly;
    internal static readonly Vector3 M03SFuseFieldCenter;
    internal static readonly float M03SFuseFieldRadius;
    internal static readonly IGeometryShape M03SFuseFieldArena;

    // M04S Wicked Thunder
    internal static readonly Vector3 M04SP1Center = new(100f, 0f, 100f);
    internal static readonly Vector3 M04SP2Center = new(100f, 0f, 165f);
    internal static readonly IGeometryShape M04SP1DefaultArena = new RectangleGeometry(M04SP1Center, 0f, 40f, 40f);
    internal static readonly IGeometryShape M04SP2DefaultArena = new RectangleGeometry(M04SP2Center, 0f, 40f, 30f);
    internal static readonly ClipperPolygon M04STransitionPoly;
    internal static readonly Vector3 M04STransitionCenter;
    internal static readonly float M04STransitionRadius;
    internal static readonly IGeometryShape M04STransitionArena;
    internal static readonly ClipperPolygon M04SP2CirclePoly;
    internal static readonly IGeometryShape M04SP2CircleArena;
    internal static readonly ClipperPolygon M04SP2TowersPoly;
    internal static readonly IGeometryShape M04SP2TowersArena;

    // M05S Dancing Green
    internal static readonly IGeometryShape M05SArena = new RectangleGeometry(Center, 0f, 40f, 40f);

    // M06S Sugar Riot (reuses SugarNormalArena for Default & River; adds LavaAOE/LavaArena & Bridges)
    internal static readonly Vector2[] M06SRemoveWestBridgeWorld = [new(92.707f, 99.682f), new(88.088f, 101.596f), new(90.448f, 107.294f), new(95.068f, 105.382f)];
    internal static readonly Vector2[] M06SRemoveEastBridgeWorld = [new(103.371f, 106.475f), new(107.338f, 109.518f), new(111.093f, 104.625f), new(107.127f, 101.58f)];
    internal static readonly Vector2[] M06SRemoveNorthBridgeWorld = [new(103.923f, 93.843f), new(104.574f, 88.886f), new(98.459f, 88.081f), new(97.804f, 93.038f)];
    internal static readonly Vector2[] M06SBridgeEastWorld = [new(102.813f, 107.202f), new(106.781f, 110.245f), new(111.651f, 103.898f), new(107.684f, 100.853f)];
    internal static readonly Vector2[] M06SBridgeNorthWorld = [new(104.831f, 93.963f), new(105.482f, 89.005f), new(97.550f, 87.961f), new(96.903f, 92.876f)];
    internal static readonly Vector2[] M06SBridgeWestWorld = [new(92.318f, 98.853f), new(87.738f, 100.750f), new(90.838f, 108.124f), new(95.419f, 106.228f)];
    internal static readonly Vector2[] M06SBridgeEastRel;
    internal static readonly Vector2[] M06SBridgeNorthRel;
    internal static readonly Vector2[] M06SBridgeWestRel;
    internal static readonly ClipperPolygon M06SRiverAoePoly;
    internal static readonly ClipperPolygon M06SLavaAoePoly;
    internal static readonly ClipperPolygon M06SLavaArenaPoly;
    internal static readonly Vector3 M06SLavaCenter;
    internal static readonly float M06SLavaRadius;
    internal static readonly IGeometryShape M06SLavaArena;

    internal static readonly BozjaDefinition M01SBlackCat;
    internal static readonly BozjaDefinition M02SHoneyBLovely;
    internal static readonly BozjaDefinition M03SBruteBomber;
    internal static readonly BozjaDefinition M04SWickedThunder;
    internal static readonly BozjaDefinition M05SDancingGreen;
    internal static readonly BozjaDefinition M06SSugarRiot;
    internal static readonly BozjaDefinition M07SBruteAbombinator;
    internal static readonly BozjaDefinition M08SHowlingBlade;
    internal static readonly BozjaDefinition M09SVampFatale;
    internal static readonly BozjaDefinition M10STheXtremes;
    internal static readonly BozjaDefinition M11STheTyrant;
    internal static readonly BozjaDefinition M12SLindwurm;
    internal static readonly BozjaDefinition M12S2TheLindwurm;
    internal static readonly BozjaDefinition[] Definitions;

    // M08S Howling Blade
    internal static readonly Vector2[] M08SStartingOuterVerts = PolygonVertices(Center, 12f, 40);
    internal static readonly ClipperPolygon M08SStartingPoly;
    internal static readonly IGeometryShape M08SStartingArena;
    internal static readonly ClipperPolygon M08SDonutPoly;
    internal static readonly IGeometryShape M08SDonutArena;
    internal static readonly Vector2[][] M08SPillarPolys =
    [
        PolygonVertices(new(107f, 0f, 100f), 5.5f, 20, -89.98f * MathConstants.DegToRad),
        PolygonVertices(new(93f, 0f, 100f), 5.5f, 20, 89.98f * MathConstants.DegToRad),
        PolygonVertices(new(100f, 0f, 93f), 5.5f, 20),
        PolygonVertices(new(100f, 0f, 107f), 5.5f, 20),
    ];
    internal static readonly Vector3[] M08SEndPlatformCenters =
    [
        new(100f, 0f, 117.5f),
        new(83.357f, 0f, 105.408f),
        new(89.714f, 0f, 85.842f),
        new(110.286f, 0f, 85.842f),
        new(116.643f, 0f, 105.408f),
    ];
    internal static readonly float[] M08SEndPlatformAnglesDeg = [0f, -72f, -144f, -216f, -288f];
    internal static readonly Vector2[][] M08SEndPlatformPolys;
    internal static readonly Vector3[] M08STeleporterPositions;

    internal static (IGeometryShape Shape, Vector3 Center, float Radius) M08SBuildPillarArena(int mask)
    {
        var clips = new List<IReadOnlyList<Vector2>>(4);
        for (var i = 0; i < 4; ++i)
            if ((mask & (1 << i)) != 0)
                clips.Add(M08SPillarPolys[i]);
        var poly = ClipperPolygon.Difference([M08SStartingOuterVerts], clips, out var center, out _, out _, out var radius);
        return (poly.ToArenaGeometry(center), center, radius);
    }

    internal static (IGeometryShape Shape, Vector3 Center, float Radius) M08SBuildEndPlatformsArena(int activeMask)
    {
        var unions = new List<IReadOnlyList<Vector2>>(5);
        for (var i = 0; i < 5; ++i)
            if ((activeMask & (1 << i)) != 0)
                unions.Add(M08SEndPlatformPolys[i]);
        if (unions.Count == 0)
            return (M08SStartingArena, Center, 12f);
        var poly = ClipperPolygon.Difference(unions, [], out var center, out _, out _, out var radius);
        return (poly.ToArenaGeometry(center), center, radius);
    }

    // M09S Vamp Fatale
    internal static readonly IGeometryShape M09SDefaultArena = new RectangleGeometry(Center, 0f, 40f, 40f);
    internal static readonly IGeometryShape M09SNarrowArena = new RectangleGeometry(Center, 0f, 20f, 40f);
    internal static readonly IGeometryShape M09SCircleArena = new CircleGeometry(Center, 20f);
    internal static readonly Vector3 M09SShiftedCenter1 = new(100f, 0f, 105f);
    internal static readonly Vector3 M09SShiftedCenter2 = new(100f, 0f, 110f);
    internal static readonly Vector3 M09SShiftedCenter3 = new(100f, 0f, 115f);
    internal static readonly IGeometryShape M09SShiftedArena1 = new RectangleGeometry(M09SShiftedCenter1, 0f, 20f, 30f);
    internal static readonly IGeometryShape M09SShiftedArena2 = new RectangleGeometry(M09SShiftedCenter2, 0f, 20f, 20f);
    internal static readonly IGeometryShape M09SShiftedArena3 = new RectangleGeometry(M09SShiftedCenter3, 0f, 20f, 10f);

    // M10S The Xtremes
    internal static readonly IGeometryShape M10SDefaultArena = new RectangleGeometry(Center, 0f, 40f, 40f);
    internal static readonly IGeometryShape M10SCircleArena = new CircleGeometry(Center, 20f);

    // M11S The Tyrant
    internal static readonly IGeometryShape M11SDefaultArena = new RectangleGeometry(Center, 0f, 40f, 40f);
    internal static readonly Vector3 M11SWestCenter = new(85f, 0f, 100f);
    internal static readonly Vector3 M11SEastCenter = new(115f, 0f, 100f);
    internal static readonly ClipperPolygon M11SSplitPoly;
    internal static readonly float M11SSplitRadius;
    internal static readonly IGeometryShape M11SSplitArena;
    internal static readonly ClipperPolygon M11SWestPoly;
    internal static readonly float M11SWestRadius;
    internal static readonly IGeometryShape M11SWestArena;
    internal static readonly ClipperPolygon M11SEastPoly;
    internal static readonly float M11SEastRadius;
    internal static readonly IGeometryShape M11SEastArena;

    // M12S P1 & P2 Lindwurm
    internal static readonly IGeometryShape M12SP1DefaultArena = new RectangleGeometry(Center, 0f, 40f, 30f);
    internal static readonly Vector2[] M12SP2OuterVerts = PolygonVertices(Center, 20f, 60);
    internal static readonly ClipperPolygon M12SP2DefaultPoly;
    internal static readonly float M12SP2DefaultRadius;
    internal static readonly IGeometryShape M12SP2DefaultArena;
    internal static readonly Vector2[] M12SP2WestPlatformVerts = PolygonVertices(new(-14f, 0f, 0f), 10f, 60);
    internal static readonly Vector2[] M12SP2EastPlatformVerts = PolygonVertices(new(14f, 0f, 0f), 10f, 60);
    internal static readonly ClipperPolygon M12SP2SplitPoly;
    internal static readonly float M12SP2SplitRadius;
    internal static readonly IGeometryShape M12SP2SplitArena;
    internal static readonly ClipperPolygon M12SP2SplitAoePoly;

    internal static Vector2[] PolygonVertices(Vector3 center, float radius, int edges, float rotRad = 0f)
    {
        var inc = MathF.Tau / edges;
        var pts = new Vector2[edges];
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = ((float, float))Math.SinCos(i * inc + rotRad);
            pts[i] = new(center.X + radius * sin, center.Z + radius * cos);
        }
        return pts;
    }

    internal static int[] CircleSegments(float radius, float angularLengthRad, float maxError = 0.01f)
    {
        var tessAngle = 2f * MathF.Acos(1f - MathF.Min(maxError / radius, 1f));
        var n = (int)MathF.Ceiling(MathF.Abs(angularLengthRad) / tessAngle);
        n = (n + 1) & ~1;
        return [Math.Clamp(n, 4, 512)];
    }

    internal static Vector2[] ConeVerticesRel(Vector3 coneOrigin, Vector3 arenaCenter, float radius, float centerDirRad, float halfAngleRad, float maxError = 0.01f)
    {
        var start = centerDirRad - halfAngleRad;
        var end = centerDirRad + halfAngleRad;
        var length = end - start;
        var numSegments = CircleSegments(radius, length, maxError)[0];
        var angleInc = length / numSegments;
        var ox = coneOrigin.X - arenaCenter.X;
        var oz = coneOrigin.Z - arenaCenter.Z;
        var pts = new Vector2[numSegments + 2];
        pts[0] = new(ox, oz);
        for (var i = 0; i <= numSegments; ++i)
        {
            var a = start + i * angleInc;
            var (sin, cos) = ((float, float))Math.SinCos(a);
            pts[i + 1] = new(radius * sin + ox, radius * cos + oz);
        }
        return pts;
    }

    internal static Vector2[] RectSeVerticesRel(Vector3 start, Vector3 end, float halfWidth, Vector3 arenaCenter)
    {
        var rot = MathF.Atan2(end.X - start.X, end.Z - start.Z);
        var (sin, cos) = ((float, float))Math.SinCos(rot);
        var dirX = sin;
        var dirZ = cos;
        var orthoX = cos;
        var orthoZ = -sin;
        var cx = (start.X + end.X) * 0.5f - arenaCenter.X;
        var cz = (start.Z + end.Z) * 0.5f - arenaCenter.Z;
        var hh = MathF.Sqrt((end.X - start.X) * (end.X - start.X) + (end.Z - start.Z) * (end.Z - start.Z)) * 0.5f;
        var dxX = orthoX * halfWidth;
        var dxZ = orthoZ * halfWidth;
        var dzX = dirX * hh;
        var dzZ = dirZ * hh;
        return
        [
            new(cx + dxX - dzX, cz + dxZ - dzZ),
            new(cx - dxX - dzX, cz - dxZ - dzZ),
            new(cx - dxX + dzX, cz - dxZ + dzZ),
            new(cx + dxX + dzX, cz + dxZ + dzZ),
        ];
    }

    internal static ClipperPolygon BuildCustomClipper(
        IReadOnlyList<Vector2[]> safeShapesRel,
        IReadOnlyList<Vector2[]>? diffShapesRel,
        IReadOnlyList<Vector2[]>? coneShapesRel,
        bool intersectCone)
    {
        static Paths64 ToPaths(IReadOnlyList<Vector2[]> list)
        {
            var paths = new Paths64(list.Count);
            for (var i = 0; i < list.Count; ++i)
                paths.Add(ClipperPolygon.ToPath64(list[i]));
            return paths;
        }

        static ClipperPolygon PolyFromPaths(Paths64 paths)
        {
            var tree = new PolyTree64();
            var c = new Clipper64 { PreserveCollinear = false };
            c.AddSubject(paths);
            c.Execute(ClipType.Union, FillRule.NonZero, tree);
            var parts = new List<ClipperPolygon.Part>();
            static Vector2[] ToVerts(Path64 path)
            {
                var arr = new Vector2[path.Count];
                for (var j = 0; j < path.Count; ++j)
                    arr[j] = new((float)(path[j].X * ClipperPolygon.InvScale), (float)(path[j].Y * ClipperPolygon.InvScale));
                return arr;
            }
            static void Walk(PolyPath64 node, List<ClipperPolygon.Part> dst)
            {
                for (var i = 0; i < node.Count; ++i)
                {
                    var ext = node[i];
                    var holes = new Vector2[ext.Count][];
                    for (var j = 0; j < ext.Count; ++j)
                    {
                        holes[j] = ToVerts(ext[j].Polygon!);
                        Walk(ext[j], dst);
                    }
                    dst.Add(new(ToVerts(ext.Polygon!), holes));
                }
            }
            Walk(tree, parts);
            return new([.. parts]);
        }

        var c1 = new Clipper64 { PreserveCollinear = false };
        c1.AddSubject(ToPaths(safeShapesRel));
        var poly = new Paths64();
        c1.Execute(ClipType.Union, FillRule.NonZero, poly);

        if (coneShapesRel is { Count: > 0 } && intersectCone)
        {
            for (var i = 0; i < coneShapesRel.Count; ++i)
            {
                var ci = new Clipper64 { PreserveCollinear = false };
                ci.AddSubject(poly);
                ci.AddClip([ClipperPolygon.ToPath64(coneShapesRel[i])]);
                var next = new Paths64();
                ci.Execute(ClipType.Intersection, FillRule.NonZero, next);
                poly = next;
            }
        }

        if (diffShapesRel is { Count: > 0 })
        {
            var cd = new Clipper64 { PreserveCollinear = false };
            cd.AddSubject(poly);
            cd.AddClip(ToPaths(diffShapesRel));
            var next = new Paths64();
            cd.Execute(ClipType.Difference, FillRule.NonZero, next);
            poly = next;
        }

        if (coneShapesRel is { Count: > 0 } && !intersectCone)
        {
            var cu = new Clipper64 { PreserveCollinear = false };
            cu.AddSubject(ToPaths(coneShapesRel));
            cu.AddSubject(poly);
            var next = new Paths64();
            cu.Execute(ClipType.Union, FillRule.NonZero, next);
            poly = next;
        }

        return PolyFromPaths(poly);
    }

    static DawntrailSavageCatalog()
    {
        M03SDefaultPoly = ClipperPolygon.Difference(
            [BlackCatNormalArena.RectangleContour(Center, 15f, 15f)],
            [], out _, out _, out _, out _);
        M03SDefaultArena = M03SDefaultPoly.ToArenaGeometry(Center);

        M03SFuseFieldPoly = ClipperPolygon.Difference(
            [BlackCatNormalArena.RectangleContour(Center, 15f, 15f)],
            [PolygonVertices(Center, 5f, 80)],
            out M03SFuseFieldCenter, out _, out _, out M03SFuseFieldRadius);
        M03SFuseFieldArena = M03SFuseFieldPoly.ToArenaGeometry(M03SFuseFieldCenter);

        M04STransitionPoly = ClipperPolygon.Difference(
            [
                BlackCatNormalArena.RectangleContour(M04SP1Center, 20f, 20f),
                BlackCatNormalArena.RectangleContour(M04SP2Center, 20f, 15f),
            ],
            [], out M04STransitionCenter, out _, out _, out M04STransitionRadius);
        M04STransitionArena = M04STransitionPoly.ToArenaGeometry(M04STransitionCenter);

        M04SP2CirclePoly = ClipperPolygon.Difference(
            [PolygonVertices(M04SP2Center, 15f, 50, 3.6f * MathConstants.DegToRad)],
            [], out _, out _, out _, out _);
        M04SP2CircleArena = M04SP2CirclePoly.ToArenaGeometry(M04SP2Center);

        M04SP2TowersPoly = ClipperPolygon.Difference(
            [
                BlackCatNormalArena.RectangleContour(new(115f, 0f, 100f), 5f, 15f),
                BlackCatNormalArena.RectangleContour(new(85f, 0f, 100f), 5f, 15f),
            ],
            [], out _, out _, out _, out _);
        M04SP2TowersArena = M04SP2TowersPoly.ToArenaGeometry(M04SP2Center);

        Vector2[] RelWorldPts(Vector2[] world)
        {
            var rel = new Vector2[world.Length];
            for (var i = 0; i < world.Length; ++i)
                rel[i] = new(world[i].X - Center.X, world[i].Y - Center.Z);
            return rel;
        }
        M06SBridgeEastRel = RelWorldPts(M06SBridgeEastWorld);
        M06SBridgeNorthRel = RelWorldPts(M06SBridgeNorthWorld);
        M06SBridgeWestRel = RelWorldPts(M06SBridgeWestWorld);
        M06SRiverAoePoly = BuildCustomClipper(
            SugarNormalArena.RiverParts.Select(RelWorldPts).ToArray(),
            null, null, false);
        M06SLavaAoePoly = BuildCustomClipper(
            [RelWorldPts(M06SRemoveEastBridgeWorld), RelWorldPts(M06SRemoveNorthBridgeWorld), RelWorldPts(M06SRemoveWestBridgeWorld)],
            null, null, false);
        var m06sLavaDiffs = new Vector2[SugarNormalArena.RiverParts.Length + 3][];
        for (var i = 0; i < SugarNormalArena.RiverParts.Length; ++i)
            m06sLavaDiffs[i] = SugarNormalArena.RiverParts[i];
        m06sLavaDiffs[^3] = M06SRemoveEastBridgeWorld;
        m06sLavaDiffs[^2] = M06SRemoveNorthBridgeWorld;
        m06sLavaDiffs[^1] = M06SRemoveWestBridgeWorld;
        M06SLavaArenaPoly = ClipperPolygon.Difference(
            [BlackCatNormalArena.RectangleContour(Center, 20f, 20f)],
            m06sLavaDiffs, out M06SLavaCenter, out _, out _, out M06SLavaRadius);
        M06SLavaArena = M06SLavaArenaPoly.ToArenaGeometry(M06SLavaCenter);

        M08SStartingPoly = ClipperPolygon.Difference([M08SStartingOuterVerts], [], out _, out _, out _, out _);
        M08SStartingArena = M08SStartingPoly.ToArenaGeometry(Center);
        M08SDonutPoly = ClipperPolygon.Difference([M08SStartingOuterVerts], [PolygonVertices(Center, 8f, 40)], out _, out _, out _, out _);
        M08SDonutArena = M08SDonutPoly.ToArenaGeometry(Center);
        M08SEndPlatformPolys = new Vector2[5][];
        for (var i = 0; i < 5; ++i)
            M08SEndPlatformPolys[i] = PolygonVertices(M08SEndPlatformCenters[i], 8f, 40);
        M08STeleporterPositions = new Vector3[10];
        var teleIdx = 0;
        for (var i = 0; i < 5; ++i)
        {
            var zero = i == 0;
            var angleDeg = M08SEndPlatformAnglesDeg[i];
            var (s1, c1) = MathF.SinCos((zero ? -120f : 120f + angleDeg) * MathConstants.DegToRad);
            var (s2, c2) = MathF.SinCos((zero ? 120f : -120f + angleDeg) * MathConstants.DegToRad);
            M08STeleporterPositions[teleIdx++] = M08SEndPlatformCenters[i] + 6f * new Vector3(s1, 0f, c1);
            M08STeleporterPositions[zero ? 9 : teleIdx++] = M08SEndPlatformCenters[i] + 6f * new Vector3(s2, 0f, c2);
        }

        M11SSplitPoly = ClipperPolygon.Difference(
            [new Vector2[] { new(75f, 80f), new(75f, 120f), new(125f, 120f), new(125f, 80f) }],
            [new Vector2[] { new(95f, 80f), new(95f, 120f), new(105f, 120f), new(105f, 80f) }],
            out _, out _, out _, out M11SSplitRadius);
        M11SSplitArena = M11SSplitPoly.ToArenaGeometry(Center);
        M11SWestPoly = ClipperPolygon.Difference(
            [new Vector2[] { new(75f, 80f), new(75f, 120f), new(95f, 120f), new(95f, 80f) }],
            [], out _, out _, out _, out M11SWestRadius);
        M11SWestArena = M11SWestPoly.ToArenaGeometry(M11SWestCenter);
        M11SEastPoly = ClipperPolygon.Difference(
            [new Vector2[] { new(105f, 80f), new(105f, 120f), new(125f, 120f), new(125f, 80f) }],
            [], out _, out _, out _, out M11SEastRadius);
        M11SEastArena = M11SEastPoly.ToArenaGeometry(M11SEastCenter);

        M12SP2DefaultPoly = ClipperPolygon.Difference([M12SP2OuterVerts], [], out _, out _, out _, out M12SP2DefaultRadius);
        M12SP2DefaultArena = M12SP2DefaultPoly.ToArenaGeometry(Center);
        M12SP2SplitPoly = ClipperPolygon.Difference([M12SP2WestPlatformVerts, M12SP2EastPlatformVerts], [], out _, out _, out _, out M12SP2SplitRadius);
        M12SP2SplitArena = M12SP2SplitPoly.ToArenaGeometry(Center);
        M12SP2SplitAoePoly = ClipperPolygon.Difference(
            [BlackCatNormalArena.RectangleContour(Vector3.Zero, 20f, 20f)],
            [M12SP2WestPlatformVerts, M12SP2EastPlatformVerts],
            out _, out _, out _, out _);

        M01SBlackCat = new(
            "M01SBlackCat",
            "阿卡狄亚零式登天斗技场 轻量级1",
            0x4329u,
            0,
            M01SDefaultCenter,
            M01SDefaultArena,
            [
                new("ArenaChanges", [], BozjaRuleKind.Artillery),
                new("BiscuitMaker", [38037u, 38038u], BozjaRuleKind.Artillery),
                new("QuadrupleCrossingProtean", [37948u, 38959u, 37975u, 37951u, 37979u, 38013u, 38022u], BozjaRuleKind.Artillery),
                new("QuadrupleCrossingAOE", [37951u, 37979u, 38013u, 37952u, 37980u, 38014u], BozjaRuleKind.Artillery),
                new("OneTwoPawBoss", [37943u, 37944u, 37947u, 37946u], BozjaRuleKind.Artillery),
                new("OneTwoPawShade", [37942u, 37945u, 37989u, 37990u, 37993u, 37992u], BozjaRuleKind.Artillery),
                new("LeapingOneTwoPaw", [37965u, 37966u, 37967u, 37968u, 37970u, 37971u, 37974u, 37973u, 38004u, 38005u, 38008u, 38007u], BozjaRuleKind.Artillery),
                new("QuadrupleSwipeBoss", [37982u], BozjaRuleKind.Artillery),
                new("DoubleSwipeBoss", [37984u], BozjaRuleKind.Artillery),
                new("QuadrupleSwipeShade", [38016u], BozjaRuleKind.Artillery),
                new("DoubleSwipeShade", [38018u], BozjaRuleKind.Artillery),
                new("TempestuousTear", [34722u, 38020u], BozjaRuleKind.Artillery),
                new("Nailchipper", [38022u], BozjaRuleKind.Artillery),
                new("Mouser", [37955u, 39276u, 39822u, 37956u], BozjaRuleKind.Artillery),
                new("ElevateAndEviscerateShockwave", [37959u, 37961u, 39251u, 39252u, 37962u], BozjaRuleKind.Artillery),
                new("ElevateAndEviscerate", [37958u, 37960u, 37959u, 37961u, 37962u], BozjaRuleKind.Artillery),
                new("ElevateAndEviscerateHint", [], BozjaRuleKind.Artillery),
                new("GrimalkinGaleShockwave", [37964u], BozjaRuleKind.Artillery),
                new("GrimalkinGaleSpread", [39812u], BozjaRuleKind.Artillery),
                new("Overshadow", [26708u, 38040u], BozjaRuleKind.Artillery),
                new("SplinteringNails", [38041u, 38042u], BozjaRuleKind.Artillery),
                new("RainingCatsTether", [38045u], BozjaRuleKind.Artillery),
                new("RainingCatsStack", [39611u, 39612u, 39613u, 38047u], BozjaRuleKind.Artillery),
                new("PredaceousPounce", [38026u, 38027u, 38028u, 38029u, 38030u, 38031u, 38032u, 38033u, 38034u, 38035u, 39632u, 39633u, 39704u, 39709u, 39270u, 38025u], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: M01SDefaultRadius,
            Territory: 1226);

        M02SHoneyBLovely = new(
            "M02SHoneyBLovely",
            "阿卡狄亚零式登天斗技场 轻量级2",
            0x422Du,
            0,
            Center,
            M02SArena,
            [
                new("StingingSlash", [37277u], BozjaRuleKind.Artillery),
                new("KillerSting", [37278u], BozjaRuleKind.Artillery),
                new("DropSplashOfVenom", [37252u, 39688u, 37253u, 39689u, 39626u, 39625u, 39697u, 39696u, 37257u, 37258u, 39694u, 39695u], BozjaRuleKind.Artillery),
                new("HoneyBeeline", [39625u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(14f, 60f)),
                new("TemptingTwist", [39626u], BozjaRuleKind.Aoe, new DonutTemplate(7f, 30f)),
                new("PoisonCloudSplinter", [37256u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
                new("HoneyBeelineBeat", [39696u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(14f, 60f)),
                new("TemptingTwistBeat", [39697u], BozjaRuleKind.Aoe, new DonutTemplate(7f, 30f)),
                new("SweetheartSplinter", [39691u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
                new("HoneyBLiveBeat1", [39551u], BozjaRuleKind.Artillery),
                new("HoneyBLiveBeat2", [39975u], BozjaRuleKind.Artillery),
                new("HoneyBLiveBeat3", [39976u], BozjaRuleKind.Artillery),
                new("StageCombo", [37292u, 37293u, 37297u, 37298u, 37299u, 37300u], BozjaRuleKind.Artillery),
                new("HoneyBLiveHearts", [], BozjaRuleKind.Artillery),
                new("Fracture1", [37283u], BozjaRuleKind.Artillery),
                new("Fracture2", [37283u], BozjaRuleKind.Artillery),
                new("Fracture3", [37283u], BozjaRuleKind.Artillery),
                new("Loveseeker", [39806u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
                new("HeartStruck", [37287u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
                new("Heartsore", [37281u], BozjaRuleKind.Artillery),
                new("SweetheartsS", [37285u], BozjaRuleKind.Artillery),
                new("Heartsick1", [37280u], BozjaRuleKind.Artillery),
                new("Heartsick2", [37280u], BozjaRuleKind.Artillery),
                new("BlindingLoveBait", [39629u], BozjaRuleKind.Artillery),
                new("BlindingLoveCharge1", [39627u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 45f)),
                new("BlindingLoveCharge2", [39628u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 45f)),
                new("PoisonStingBait", [37267u], BozjaRuleKind.Artillery),
                new("PoisonStingVoidzone", [], BozjaRuleKind.Artillery),
                new("BeeSting", [37289u], BozjaRuleKind.Artillery),
                new("HoneyBLiveBeat3BigBurst", [37283u, 37302u], BozjaRuleKind.Artillery),
                new("RottenHeart", [37330u], BozjaRuleKind.Artillery),
                new("RottenHeartBigBurst", [37291u, 37251u], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 1228);

        M03SBruteBomber = new(
            "M03SBruteBomber",
            "阿卡狄亚零式登天斗技场 轻量级3",
            0x42C6u,
            0,
            Center,
            M03SDefaultArena,
            [
                new("BrutalImpact", [37926u], BozjaRuleKind.Artillery),
                new("KnuckleSandwich", [37923u, 37924u], BozjaRuleKind.Artillery),
                new("OctupleLariatOut", [37864u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
                new("OctupleLariatIn", [37865u], BozjaRuleKind.Aoe, new DonutTemplate(10f, 60f)),
                new("QuadrupleLariatOut", [37866u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
                new("QuadrupleLariatIn", [37867u], BozjaRuleKind.Aoe, new DonutTemplate(10f, 60f)),
                new("BlazingLariat", [37848u, 37849u, 37850u, 37851u, 37852u, 37853u], BozjaRuleKind.Artillery),
                new("OctoboomDiveProximity", [37868u], BozjaRuleKind.Aoe, new CircleTemplate(20f)),
                new("OctoboomDiveKnockback", [37869u], BozjaRuleKind.Artillery),
                new("QuadroboomDiveProximity", [37877u], BozjaRuleKind.Aoe, new CircleTemplate(20f)),
                new("QuadroboomDiveKnockback", [37878u], BozjaRuleKind.Artillery),
                new("Diveboom", [37868u, 37869u, 37877u, 37878u, 37858u, 37859u], BozjaRuleKind.Artillery),
                new("BarbarousBarrageTowers", [38542u, 37884u, 38543u], BozjaRuleKind.Artillery),
                new("BarbarousBarrageKnockback", [], BozjaRuleKind.Artillery),
                new("BarbarousBarrageMurderousMist", [37886u], BozjaRuleKind.Aoe, new FanTemplate(40f, 270f * MathConstants.DegToRad)),
                new("BarbarousBarrageLariatCombo", [39656u, 39657u, 39658u, 39659u, 39664u, 39665u, 39666u, 39667u], BozjaRuleKind.Artillery),
                new("TagTeamLariatCombo", [39732u, 39733u, 39734u, 39735u, 39917u, 39918u, 39919u, 39920u, 39895u], BozjaRuleKind.Artillery),
                new("FinalFusedownSelfDestruct", [37889u, 37890u], BozjaRuleKind.Artillery),
                new("FinalFusedownExplosion", [37892u, 37893u], BozjaRuleKind.Artillery),
                new("FusefieldVoidzone", [], BozjaRuleKind.Artillery),
                new("Fusefield", [37875u, 39527u], BozjaRuleKind.Artillery),
                new("BombarianSpecial", [38738u, 37898u, 38739u, 38740u], BozjaRuleKind.Artillery),
                new("BombarianSpecialRaidwide", [37899u, 37900u, 37901u, 37902u, 37903u, 37906u, 37932u, 37933u, 37934u, 37935u, 37936u, 37939u], BozjaRuleKind.Artillery),
                new("BombarianSpecialOut", [37904u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
                new("BombarianSpecialIn", [37905u], BozjaRuleKind.Aoe, new DonutTemplate(6f, 40f)),
                new("BombarianSpecialAOE", [37907u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
                new("BombarianSpecialKnockback", [37908u], BozjaRuleKind.Artillery),
                new("InfernalSpin", [37916u, 37917u, 39855u, 39856u], BozjaRuleKind.Artillery),
                new("ExplosiveRain", [37910u, 37911u, 37912u, 37913u, 37914u, 37915u], BozjaRuleKind.Artillery),
                new("SpecialBombarianSpecialOut", [37937u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
                new("SpecialBombarianSpecialIn", [37938u], BozjaRuleKind.Aoe, new DonutTemplate(6f, 40f)),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 15f,
            Territory: 1230);

        M04SWickedThunder = new(
            "M04SWickedThunder",
            "阿卡狄亚零式登天斗技场 轻量级4",
            0x43AAu,
            0,
            M04SP1Center,
            M04SP1DefaultArena,
            [
                new("BewitchingFlight", [38377u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5f, 40f)),
                new("WickedJolt", [38384u, 38385u], BozjaRuleKind.Artillery),
                new("Soulshock", [20033u], BozjaRuleKind.Artillery),
                new("Impact", [20034u], BozjaRuleKind.Artillery),
                new("Cannonbolt", [39120u], BozjaRuleKind.Artillery),
                new("CannonboltKB", [], BozjaRuleKind.Artillery),
                new("CrossTailSwitch", [38387u], BozjaRuleKind.Artillery),
                new("CrossTailSwitchLast", [38388u], BozjaRuleKind.Artillery),
                new("WickedSpecialCenter", [38417u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20f, 40f)),
                new("WickedSpecialSides", [38419u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(15f, 40f)),
                new("Electray", [38379u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(5f, 40f)),
                new("ElectrifyingWitchHuntBurst", [38378u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(16f, 40f)),
                new("ElectrifyingWitchHuntSpread", [38373u, 38374u], BozjaRuleKind.Artillery),
                new("ElectrifyingWitchHuntResolve", [38367u, 38375u], BozjaRuleKind.Artillery),
                new("WideningNarrowingWitchHunt", [38368u, 38369u, 19729u, 19730u], BozjaRuleKind.Artillery),
                new("WideningNarrowingWitchHuntBait", [38372u], BozjaRuleKind.Artillery),
                new("ElectropeEdgeWitchgleam", [38342u, 38343u], BozjaRuleKind.Artillery),
                new("ElectropeEdgeSpark1", [38345u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 10f)),
                new("ElectropeEdgeSpark2", [38346u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30f, 30f)),
                new("ElectropeEdgeSidewiseSpark", [38380u, 38381u], BozjaRuleKind.Aoe, new FanTemplate(60f, MathF.PI)),
                new("ElectropeEdgeStar", [38352u, 38353u], BozjaRuleKind.Artillery),
                new("LightningCage", [38351u, 38790u, 38347u, 38348u], BozjaRuleKind.Artillery),
                new("LightningCageWitchgleam", [38789u, 38790u], BozjaRuleKind.Artillery),
                new("WickedBolt", [38382u], BozjaRuleKind.Artillery),
                new("StampedingThunder", [38354u, 38355u, 36151u, 36399u], BozjaRuleKind.Artillery),
                new("ElectronStream", [38360u, 38361u], BozjaRuleKind.Artillery),
                new("ElectronStreamCurrent", [38362u], BozjaRuleKind.Artillery),
                new("FulminousField", [37118u, 39117u], BozjaRuleKind.Artillery),
                new("ConductionPoint", [], BozjaRuleKind.Artillery),
                new("ForkedFissures", [39118u, 39119u], BozjaRuleKind.Artillery),
                new("Sabertail", [38389u, 38390u], BozjaRuleKind.Artillery),
                new("WickedBlaze", [38392u], BozjaRuleKind.Artillery),
                new("MustardBomb", [38431u, 38432u, 38433u], BozjaRuleKind.Artillery),
                new("AetherialConversion", [38402u, 38403u, 38404u, 38405u, 38414u, 38415u], BozjaRuleKind.Artillery),
                new("AetherialConversionTailThrust", [38414u], BozjaRuleKind.Artillery),
                new("AetherialConversionSwitchOfTides", [38415u], BozjaRuleKind.Artillery),
                new("TwilightSabbath", [38441u, 38442u], BozjaRuleKind.Artillery),
                new("WickedFire", [38449u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
                new("MidnightSabbath", [38439u, 38436u], BozjaRuleKind.Artillery),
                new("ConcentratedScatteredBurst", [38443u, 38444u, 38445u, 38446u], BozjaRuleKind.Artillery),
                new("FlameSlash", [38421u], BozjaRuleKind.Artillery),
                new("RainingSwords", [38423u], BozjaRuleKind.Artillery),
                new("ChainLightning", [38426u, 38427u], BozjaRuleKind.Artillery),
                new("SunriseSabbath", [], BozjaRuleKind.Artillery),
                new("SunriseSabbathSoaringSoulpress", [38440u, 39259u, 38417u, 38419u], BozjaRuleKind.Artillery),
                new("SunriseSabbathElectronStream", [38437u, 38438u, 39257u, 39258u], BozjaRuleKind.Artillery),
                new("SwordQuiverRaidwide", [38396u, 38397u, 38398u, 38399u], BozjaRuleKind.Artillery),
                new("SwordQuiverBurst", [38393u, 38394u, 38395u, 38400u], BozjaRuleKind.Artillery),
                new("SwordQuiverLaceration", [38401u], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 1232);

        M05SDancingGreen = new(
            "M05SDancingGreen",
            "阿卡狄亚零式登天斗技场 中量级1",
            0x47B9u,
            0,
            Center,
            M05SArena,
            [
                new("DeepCut", [42786u], BozjaRuleKind.Artillery),
                new("TwoThreeFourSnapTwistDropTheNeedle", [42792u, 42793u, 42794u, 42795u, 42796u, 42797u, 42203u, 42204u, 42798u, 42799u, 42205u, 42206u, 42800u, 42801u, 42802u, 42803u, 42804u, 42805u, 42806u, 42807u, 42808u, 42207u, 42208u, 42809u, 42810u, 42811u, 42812u, 42813u, 42814u, 42815u, 42816u, 42817u, 42818u], BozjaRuleKind.Artillery),
                new("FlipToABSide", [42880u, 42881u, 42883u, 42884u], BozjaRuleKind.Artillery),
                new("FunkyFloor", [42835u], BozjaRuleKind.Artillery),
                new("Spotlights1", [], BozjaRuleKind.Artillery),
                new("Spotlights2", [], BozjaRuleKind.Artillery),
                new("InsideOutOutsideIn", [42876u, 42878u, 37826u, 37827u, 37828u, 37829u], BozjaRuleKind.Artillery),
                new("GetDownOutIn", [39908u, 42850u, 42851u], BozjaRuleKind.Artillery),
                new("GetDownBait", [39908u, 42852u], BozjaRuleKind.Artillery),
                new("GetDownCone", [42853u], BozjaRuleKind.Artillery, new FanTemplate(40f, 45f * MathConstants.DegToRad)),
                new("LetsDance", [39901u], BozjaRuleKind.Artillery),
                new("LetsDanceRemix", [41877u], BozjaRuleKind.Artillery),
                new("WavelengthAlphaBeta", [42852u], BozjaRuleKind.Artillery),
                new("RideTheWaves", [42837u], BozjaRuleKind.Artillery),
                new("QuarterBeats", [42844u], BozjaRuleKind.Artillery),
                new("EighthBeats", [42846u], BozjaRuleKind.Artillery),
                new("Moonburn", [42867u, 42868u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(15f, 40f)),
                new("BackUpDance", [42871u, 42872u], BozjaRuleKind.Artillery),
                new("DoTheHustle", [42869u, 42870u, 42789u, 42788u], BozjaRuleKind.Artillery, new FanTemplate(50f, 180f * MathConstants.DegToRad)),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 1257);

        M06SSugarRiot = new(
            "M06SSugarRiot",
            "阿卡狄亚零式登天斗技场 中量级2",
            0x479Fu,
            0,
            Center,
            SugarNormalArena.Default,
            [
                new("SprayPain1", [42657u], BozjaRuleKind.Aoe, new CircleTemplate(10f), MaxCasts: 10, MaxDangerColor: 5),
                new("SprayPain2", [39468u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
                new("LightningBolt", [42650u], BozjaRuleKind.Aoe, new CircleTemplate(4f)),
                new("ColorRiot", [42641u, 42642u, 42644u, 42643u], BozjaRuleKind.Artillery),
                new("Wingmark", [], BozjaRuleKind.Artillery),
                new("ColorClash", [42637u, 42635u, 42639u, 42640u], BozjaRuleKind.Artillery),
                new("SingleDoubleStyle1", [42619u, 42617u, 42628u, 42630u, 42629u], BozjaRuleKind.Artillery),
                new("StickyMousse", [42645u, 42646u, 42647u], BozjaRuleKind.Artillery),
                new("Sweltering", [], BozjaRuleKind.Artillery),
                new("HeatingBurningUp", [42658u, 39469u], BozjaRuleKind.Artillery),
                new("Quicksand", [], BozjaRuleKind.Artillery),
                new("QuicksandDoubleStyleHeavenBomb", [], BozjaRuleKind.Artillery),
                new("QuicksandDoubleStylePaintBomb", [], BozjaRuleKind.Artillery),
                new("PaintBombHeavenBomb", [42619u, 42617u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
                new("PuddingGraf", [42678u], BozjaRuleKind.Artillery),
                new("Adds", [], BozjaRuleKind.Artillery),
                new("ICraveViolence", [42673u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
                new("OreRigato", [42668u], BozjaRuleKind.Artillery),
                new("WaterIIIVoidzone", [42671u], BozjaRuleKind.Artillery),
                new("WaterIIIBait", [42671u], BozjaRuleKind.Artillery),
                new("ManxomeWindersnatch", [42669u], BozjaRuleKind.Artillery),
                new("ArenaChanges", [42631u, 42633u, 42632u, 42634u], BozjaRuleKind.Artillery),
                new("TasteOfThunderFire", [42631u, 42633u, 42632u, 42634u], BozjaRuleKind.Artillery),
                new("Highlightning", [42651u], BozjaRuleKind.Artillery),
                new("LightningStorm", [42654u], BozjaRuleKind.Artillery),
                new("LightningStormHint", [42655u, 42656u], BozjaRuleKind.Artillery),
                new("TasteOfThunderAOE", [42653u], BozjaRuleKind.Aoe, new CircleTemplate(3f)),
                new("PuddingParty", [42681u], BozjaRuleKind.Artillery),
                new("MousseDripTowers", [42659u], BozjaRuleKind.Artillery),
                new("Moussacre", [42682u, 42683u], BozjaRuleKind.Artillery),
                new("MousseDripVoidzone", [42680u], BozjaRuleKind.Artillery),
                new("MousseDripStack", [42680u], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 1259);

        M07SBruteAbombinator = new(
            "M07SBruteAbombinator",
            "阿卡狄亚零式登天斗技场 中量级3",
            0x4783u,
            0,
            BruteNormalArena.FirstCenter,
            BruteNormalArena.DefaultAt(BruteNormalArena.FirstCenter),
            [
                new("BrutalImpact", [42332u], BozjaRuleKind.Artillery),
                new("RevengeOfTheVines2", [42553u], BozjaRuleKind.Artillery),
                new("Slaminator", [42414u], BozjaRuleKind.Artillery),
                new("Explosion", [42358u], BozjaRuleKind.Aoe, new CircleTemplate(25f), MaxCasts: 2, MaxDangerColor: 1),
                new("Sporesplosion", [42379u], BozjaRuleKind.Aoe, new CircleTemplate(8f), MaxCasts: 12, MaxDangerColor: 6),
                new("NeoBombarianSpecialKB", [42364u], BozjaRuleKind.Artillery),
                new("ArenaChanges", [42364u], BozjaRuleKind.Artillery),
                new("BrutalSwing", [42337u, 42403u, 42386u, 42338u, 42387u, 42405u], BozjaRuleKind.Artillery),
                new("BrutalSmash", [42335u, 42336u, 42342u, 42341u], BozjaRuleKind.Artillery),
                new("SporeSac", [42346u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
                new("Pollen", [42347u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
                new("SinisterSeedsAOE", [42353u], BozjaRuleKind.Aoe, new CircleTemplate(7f)),
                new("SinisterSeedsSpread", [42350u], BozjaRuleKind.Artillery),
                new("TendrilsOfTerrorPrediction", [42350u, 42392u, 42395u, 42352u, 42394u, 42397u], BozjaRuleKind.Artillery),
                new("TendrilsOfTerrorBait", [42350u, 42392u, 42395u], BozjaRuleKind.Artillery),
                new("Impact", [42350u, 42355u], BozjaRuleKind.Artillery),
                new("TendrilsOfTerror", [42352u, 42394u, 42397u], BozjaRuleKind.Artillery),
                new("RootsOfEvil", [42354u], BozjaRuleKind.Aoe, new CircleTemplate(12f)),
                new("CrossingCrosswinds", [43278u], BozjaRuleKind.Aoe, new DungeonCrossTemplate(50f, 5f)),
                new("AddInterruptHint", [43277u, 43278u], BozjaRuleKind.Artillery),
                new("WindingWildwinds", [43277u], BozjaRuleKind.Aoe, new DonutTemplate(5f, 60f)),
                new("QuarrySwamp", [42357u], BozjaRuleKind.Artillery),
                new("PulpSmash", [42361u], BozjaRuleKind.Artillery),
                new("TheUnpotted", [42362u, 42363u], BozjaRuleKind.Artillery),
                new("ItCameFromTheDirt", [42362u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
                new("ElectrogeneticForce", [42403u, 42405u, 42386u, 42387u, 42374u], BozjaRuleKind.Artillery),
                new("GlowerPower", [42403u, 42405u, 42386u, 42387u, 43340u, 43358u], BozjaRuleKind.Artillery),
                new("ThornsOfDeath", [], BozjaRuleKind.Artillery),
                new("AbominableBlink", [43156u], BozjaRuleKind.Artillery),
                new("StrangeSeeds", [42392u], BozjaRuleKind.Artillery),
                new("KillerSeeds", [42395u], BozjaRuleKind.Artillery),
                new("LashingLariat", [42408u, 42410u], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 1261);

        M08SHowlingBlade = new(
            "M08SHowlingBlade",
            "阿卡狄亚零式登天斗技场 中量级4",
            0x4727u,
            0,
            Center,
            M08SStartingArena,
            [
                new("ArenaChanges", [], BozjaRuleKind.Artillery),
                new("Teleporters", [], BozjaRuleKind.Artillery),
                new("ExtraplanarPursuit", [42831u], BozjaRuleKind.Artillery),
                new("TitanicPursuit", [42833u], BozjaRuleKind.Artillery),
                new("HowlingHavoc", [41949u], BozjaRuleKind.Artillery),
                new("RavenousSaber", [42825u, 42826u, 42827u, 43518u, 41931u], BozjaRuleKind.Artillery),
                new("GreatDivide", [41944u], BozjaRuleKind.Artillery),
                new("WindfangStonefang", [41904u, 41890u, 41889u, 41887u, 41885u, 41886u], BozjaRuleKind.Artillery),
                new("StonefangBait", [41904u, 41905u], BozjaRuleKind.Artillery),
                new("WindfangBait", [41887u, 41888u], BozjaRuleKind.Artillery),
                new("WolvesReignCircle", [43308u, 43309u, 43310u, 43312u, 43313u], BozjaRuleKind.Artillery),
                new("WolvesReignRect", [43312u, 43313u, 43369u, 43370u], BozjaRuleKind.Artillery),
                new("WolvesReignConeCircle", [41880u, 42927u, 43312u, 43313u, 42929u, 42930u], BozjaRuleKind.Artillery),
                new("SovereignScar", [41880u, 42927u, 41884u], BozjaRuleKind.Artillery),
                new("ReignsEnd", [41880u, 42927u, 41883u], BozjaRuleKind.Artillery),
                new("BreathOfDecay", [41908u], BozjaRuleKind.Artillery),
                new("AeroIII", [41912u], BozjaRuleKind.Artillery),
                new("ProwlingGale", [41910u], BozjaRuleKind.Artillery),
                new("Gust", [41907u], BozjaRuleKind.Artillery),
                new("WindsOfDecayTether", [41909u], BozjaRuleKind.Artillery),
                new("WindsOfDecayBait", [41909u], BozjaRuleKind.Artillery),
                new("TrackingTremors", [41915u], BozjaRuleKind.Artillery),
                new("TerrestrialTitans", [41925u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
                new("Towerfall", [41925u, 41926u], BozjaRuleKind.Artillery),
                new("FangedCrossing", [41943u], BozjaRuleKind.Artillery),
                new("Adds", [], BozjaRuleKind.Artillery),
                new("EarthWindborneEnd", [], BozjaRuleKind.Artillery),
                new("StalkingStoneWind", [41935u, 41956u], BozjaRuleKind.Artillery),
                new("AlphaWindStone", [41933u, 41954u], BozjaRuleKind.Artillery),
                new("FangedCharge", [41942u], BozjaRuleKind.Artillery),
                new("HeavensearthSuspendedStone", [41920u, 41919u], BozjaRuleKind.Artillery),
                new("Shadowchase", [41917u], BozjaRuleKind.Artillery),
                new("RoaringWind", [42890u], BozjaRuleKind.Artillery),
                new("WealOfStone", [42894u, 42898u], BozjaRuleKind.Artillery),
                new("MoonbeamsBite", [41922u, 41923u], BozjaRuleKind.Artillery),
                new("QuakeIII", [42075u], BozjaRuleKind.Artillery),
                new("UltraviolentRay", [42077u], BozjaRuleKind.Artillery),
                new("GleamingBeam", [42078u], BozjaRuleKind.Artillery),
                new("Twinbite", [42189u, 42190u], BozjaRuleKind.Artillery),
                new("HerosBlow", [42082u, 42080u, 42083u, 42084u], BozjaRuleKind.Artillery),
                new("Mooncleaver1", [42086u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
                new("HuntersHarvest", [42093u], BozjaRuleKind.Aoe, new FanTemplate(40f, 210f * MathConstants.DegToRad)),
                new("HuntersHarvestBait", [42093u], BozjaRuleKind.Artillery),
                new("AerotemporalBlast", [42088u], BozjaRuleKind.Artillery),
                new("GeotemporalBlast", [42089u], BozjaRuleKind.Artillery),
                new("ProwlingGaleP2", [42095u], BozjaRuleKind.Artillery),
                new("TwofoldTempestVoidzone", [], BozjaRuleKind.Artillery),
                new("TwofoldTempestTetherAOE", [42098u], BozjaRuleKind.Artillery),
                new("TwofoldTempestTetherVoidzone", [42098u], BozjaRuleKind.Artillery),
                new("TwofoldTempestRect", [42097u, 42099u], BozjaRuleKind.Artillery),
                new("ChampionsCircuit", [42103u, 42106u, 42108u, 42109u, 42107u, 42105u, 42111u], BozjaRuleKind.Artillery),
                new("GleamingBarrage", [42102u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8f, 31f)),
                new("LamentOfTheCloseDistant", [], BozjaRuleKind.Artillery),
                new("ProwlingGaleLast", [42118u, 42119u, 42120u], BozjaRuleKind.Artillery),
                new("HowlingEight", [43523u, 42133u, 43530u, 42140u], BozjaRuleKind.Artillery),
                new("Mooncleaver2", [42829u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 12f,
            Territory: 1263);

        M09SVampFatale = new(
            "M09SVampFatale",
            "阿卡狄亚零式登天斗技场 重量级1",
            0x4ADFu,
            0,
            Center,
            M09SDefaultArena,
            [
                new("ArenaChanges", [], BozjaRuleKind.Artillery),
                new("KillerVoice", [45956u], BozjaRuleKind.Artillery),
                new("Hardcore", [45951u, 45952u], BozjaRuleKind.Artillery),
                new("VampStomp", [45940u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
                new("BombpyreRing", [45940u], BozjaRuleKind.Artillery),
                new("BlastBeat", [45941u], BozjaRuleKind.Artillery),
                new("CurseOfTheBombpyre", [], BozjaRuleKind.Artillery),
                new("BrutalRain", [45955u], BozjaRuleKind.Artillery),
                new("SadisticScreech", [45875u], BozjaRuleKind.Artillery),
                new("Coffinmaker", [], BozjaRuleKind.Artillery),
                new("Coffinfiller", [45928u, 45929u, 45930u], BozjaRuleKind.Artillery),
                new("DeadWake", [45927u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20f, 10f)),
                new("HalfMoon", [45943u, 45947u, 45945u, 45949u, 45944u, 45948u, 45946u, 45950u], BozjaRuleKind.Artillery),
                new("CrowdKill", [45886u, 45933u], BozjaRuleKind.Artillery),
                new("FinaleFatale", [45888u, 45889u, 45935u, 45936u], BozjaRuleKind.Artillery),
                new("PulpingPulse", [45939u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
                new("AetherlettingCone", [45969u], BozjaRuleKind.Artillery),
                new("AetherlettingPuddle", [45970u], BozjaRuleKind.Artillery),
                new("AetherlettingCross", [45971u], BozjaRuleKind.Artillery),
                new("InsatiableThirst", [45892u, 45938u], BozjaRuleKind.Artillery),
                new("GravegrazerBig", [], BozjaRuleKind.Artillery),
                new("GravegrazerSmall", [], BozjaRuleKind.Artillery),
                new("DeadlyDoornail", [], BozjaRuleKind.Artillery),
                new("FatalFlail", [], BozjaRuleKind.Artillery),
                new("Plummet", [45963u], BozjaRuleKind.Artillery),
                new("Electrocution", [46857u], BozjaRuleKind.Aoe, new CircleTemplate(3f)),
                new("ElectrocutionVoidzone", [46857u], BozjaRuleKind.Artillery),
                new("BloodyBondage", [45974u], BozjaRuleKind.Artillery),
                new("CharnelCells", [], BozjaRuleKind.Artillery),
                new("UltrasonicSpreadTank", [45980u, 47235u], BozjaRuleKind.Artillery),
                new("UltrasonicSpreadRest", [45980u, 45982u], BozjaRuleKind.Artillery),
                new("UltrasonicAmp", [45981u, 45983u], BozjaRuleKind.Artillery),
                new("BloodyBondageUndeadDeathmatch", [45985u], BozjaRuleKind.Artillery),
                new("SanguineScratch", [45989u, 45991u], BozjaRuleKind.Artillery),
                new("BreakdownWing", [45992u, 45993u, 45994u, 45995u], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 1321);

        M10STheXtremes = new(
            "M10STheXtremes",
            "阿卡狄亚零式登天斗技场 重量级2",
            0x4B57u,
            0,
            Center,
            M10SDefaultArena,
            [
                new("ArenaChanges", [], BozjaRuleKind.Artillery),
                new("DebuffTracker", [], BozjaRuleKind.Artillery),
                new("HotImpact", [46518u], BozjaRuleKind.Artillery),
                new("FlameFloater", [46522u, 46523u, 46524u, 46525u, 46526u], BozjaRuleKind.Artillery),
                new("FlameFloaterPuddle", [], BozjaRuleKind.Artillery),
                new("AlleyOopInferno", [46529u], BozjaRuleKind.Artillery),
                new("AlleyOopInfernoPuddle", [], BozjaRuleKind.Artillery),
                new("CutbackBlaze", [46537u, 46538u], BozjaRuleKind.Artillery),
                new("CutbackBlazePuddle", [], BozjaRuleKind.Artillery),
                new("Pyrorotation", [46531u], BozjaRuleKind.Artillery),
                new("PyrorotationPuddle", [], BozjaRuleKind.Artillery),
                new("DiversDareRed", [46520u], BozjaRuleKind.Artillery),
                new("FreakyPyrotation", [46487u], BozjaRuleKind.Artillery),
                new("AwesomeSplashSlab", [46543u, 46544u, 46551u, 46552u, 46487u], BozjaRuleKind.Artillery),
                new("SickSwell1", [46540u], BozjaRuleKind.Artillery),
                new("SickestTakeOff", [46542u], BozjaRuleKind.Artillery),
                new("AlleyOopWater", [46557u, 46560u, 46558u, 46561u], BozjaRuleKind.Artillery),
                new("AlleyOopWaterAfter", [46558u, 46561u, 46559u, 46562u], BozjaRuleKind.Artillery),
                new("DeepImpact", [46519u, 44486u], BozjaRuleKind.Artillery),
                new("DeepImpactKnockback", [], BozjaRuleKind.Artillery),
                new("DiversDareBlue", [46521u], BozjaRuleKind.Artillery),
                new("XtremeSpectacular", [46500u], BozjaRuleKind.Artillery),
                new("XtremeSpectacularLast", [47050u], BozjaRuleKind.Artillery),
                new("InsaneAirTest", [46577u, 46581u, 46585u, 46578u, 46582u, 46586u], BozjaRuleKind.Artillery),
                new("BlastingSnapPuddle", [], BozjaRuleKind.Artillery),
                new("Firesnaking", [45953u], BozjaRuleKind.Artillery),
                new("Watersnaking", [45954u], BozjaRuleKind.Artillery),
                new("DeepVarial", [46547u], BozjaRuleKind.Artillery),
                new("HotImpact2", [46464u], BozjaRuleKind.Artillery),
                new("AwesomeSplashSlabAerial", [46551u, 46552u], BozjaRuleKind.Artillery),
                new("SteamBurst", [46587u], BozjaRuleKind.Artillery),
                new("HotAerial", [46532u, 47393u], BozjaRuleKind.Artillery),
                new("DeepAerial", [46564u], BozjaRuleKind.Artillery),
                new("WateryGrave", [], BozjaRuleKind.Artillery),
                new("ScathingSteam", [44487u], BozjaRuleKind.Artillery),
                new("RedTether", [46545u], BozjaRuleKind.Artillery),
                new("BlueTether", [46546u], BozjaRuleKind.Artillery),
                new("FlameFloaterSplit", [46548u, 46527u], BozjaRuleKind.Artillery),
                new("XtremeFiresnaking", [46510u], BozjaRuleKind.Artillery),
                new("XtremeWatersnaking", [46511u], BozjaRuleKind.Artillery),
                new("Bailout", [46512u, 46513u], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 1323);

        M11STheTyrant = new(
            "M11STheTyrant",
            "阿卡狄亚零式登天斗技场 重量级3",
            0x4AECu,
            0,
            Center,
            M11SDefaultArena,
            [
                new("ArenaChanges", [], BozjaRuleKind.Artillery),
                new("CrownOfArcadia", [46086u], BozjaRuleKind.Artillery),
                new("RawSteelTrophyAxe", [46114u, 46091u, 46092u], BozjaRuleKind.Artillery),
                new("RawSteelTrophyScythe", [46115u, 46095u, 46096u], BozjaRuleKind.Artillery),
                new("AssaultWeaponTimeline", [46102u, 47085u, 46103u, 47086u, 46106u, 46104u, 46105u], BozjaRuleKind.Artillery),
                new("AssaultFloorPredictor", [], BozjaRuleKind.Artillery),
                new("AssaultWeaponSafeSpots", [], BozjaRuleKind.Artillery),
                new("AssaultEvolvedSword", [46405u, 46106u, 46109u], BozjaRuleKind.Artillery),
                new("AssaultEvolvedAxeStack", [46403u, 46107u, 46104u], BozjaRuleKind.Artillery),
                new("AssaultEvolvedScythe", [46404u, 46105u, 46108u], BozjaRuleKind.Artillery),
                new("Cometite", [46099u], BozjaRuleKind.Artillery),
                new("Comet", [46100u], BozjaRuleKind.Artillery),
                new("CrushingComet", [46101u], BozjaRuleKind.Artillery),
                new("EyeOfTheHurricane", [46116u], BozjaRuleKind.Artillery),
                new("Explosion", [46112u, 47036u], BozjaRuleKind.Artillery),
                new("MaelstromVoidZones", [], BozjaRuleKind.Artillery),
                new("MaelstromGustCones", [46119u], BozjaRuleKind.Artillery),
                new("MaelstromBaitSafeSpots", [], BozjaRuleKind.Artillery),
                new("GreatWallOfFire", [46123u], BozjaRuleKind.Artillery),
                new("GreatWallOfFireExplosion", [46124u, 46125u, 46126u], BozjaRuleKind.Artillery),
                new("OrbitalOmen", [46131u], BozjaRuleKind.Artillery),
                new("FireAndFury", [46129u, 46128u], BozjaRuleKind.Artillery),
                new("MeteorainComets", [46136u, 46142u, 46176u], BozjaRuleKind.Artillery),
                new("FearsomeFireball", [46138u], BozjaRuleKind.Artillery),
                new("CosmicKiss", [46133u], BozjaRuleKind.Artillery),
                new("CometTethers", [46134u], BozjaRuleKind.Artillery),
                new("TripleTyrannhilation", [46140u, 46141u, 46176u], BozjaRuleKind.Artillery),
                new("Flatliner", [46143u], BozjaRuleKind.Artillery),
                new("FlatlinerKB", [47760u], BozjaRuleKind.Artillery),
                new("UltimateTrophyWeapons", [47085u], BozjaRuleKind.CastHint),
                new("ExplosionTowers", [46148u], BozjaRuleKind.Artillery),
                new("ExplosionTowerKnockback", [], BozjaRuleKind.Artillery),
                new("MajesticMeteor", [46145u], BozjaRuleKind.Artillery),
                new("Tether1", [], BozjaRuleKind.Artillery),
                new("Tether2", [], BozjaRuleKind.Artillery),
                new("FireBreath", [46151u], BozjaRuleKind.Artillery),
                new("MeteorainPortals", [46150u, 46146u], BozjaRuleKind.Artillery),
                new("MeteorMechanicHints", [], BozjaRuleKind.Artillery),
                new("ExplosionTowerHints", [], BozjaRuleKind.Artillery),
                new("MassiveMeteor", [46153u], BozjaRuleKind.Artillery),
                new("ArcadionAvalanche", [46154u, 46156u, 46158u, 46160u], BozjaRuleKind.Artillery),
                new("ArcadionAvalancheSmash", [46155u, 46157u, 46159u, 46161u], BozjaRuleKind.Artillery),
                new("MajesticMeteorStorm", [46165u], BozjaRuleKind.Artillery),
                new("MammothMeteor", [46163u], BozjaRuleKind.Artillery),
                new("AtomicImpact", [46164u], BozjaRuleKind.Artillery),
                new("AtomicImpactVoidZones", [], BozjaRuleKind.Artillery),
                new("CosmicKissTowers", [46166u], BozjaRuleKind.Artillery),
                new("WeightyImpactTowers", [46167u], BozjaRuleKind.Artillery),
                new("TwoWayFireball", [47037u], BozjaRuleKind.Artillery),
                new("FourWayFireball", [46170u], BozjaRuleKind.Artillery),
                new("HeartBreakerTower", [46173u, 46174u, 46175u, 46178u], BozjaRuleKind.Artillery),
                new("OneAndOnly", [46121u], BozjaRuleKind.Artillery),
                new("DanceOfDomination", [47035u, 46110u, 46111u, 46113u, 47082u], BozjaRuleKind.Artillery),
                new("Charybdistopia", [46117u], BozjaRuleKind.Artillery),
                new("AtomicImpactBaitPath", [46164u], BozjaRuleKind.Artillery),
                new("Shockwave", [46141u], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 1325);

        M12SLindwurm = new(
            "M12SLindwurm",
            "阿卡狄亚零式登天斗技场 重量级4·林德布鲁姆",
            0x4AFBu,
            0,
            Center,
            M12SP1DefaultArena,
            [
                new("Slaughtershed", [46278u], BozjaRuleKind.Artillery),
                new("TheFixer", [46295u], BozjaRuleKind.Artillery),
                new("MortalSlayer", [46229u], BozjaRuleKind.Artillery),
                new("BurstingGrotesquerieAct1", [], BozjaRuleKind.Artillery),
                new("SharedGrotesquerieAct1", [], BozjaRuleKind.Artillery),
                new("DirectedGrotesquerieAct1", [], BozjaRuleKind.Artillery),
                new("PhagocyteSpotlight0", [46238u], BozjaRuleKind.Artillery),
                new("RavenousReach1", [46237u], BozjaRuleKind.Artillery),
                new("DramaticLysis0", [46250u], BozjaRuleKind.Artillery),
                new("FourthWallFusion0", [46254u], BozjaRuleKind.Artillery),
                new("Burst", [46239u], BozjaRuleKind.Artillery),
                new("VisceralBurst", [], BozjaRuleKind.Artillery),
                new("FourthWallFusion2", [], BozjaRuleKind.Artillery),
                new("GrotesquerieAct2", [], BozjaRuleKind.Artillery),
                new("PhagocyteSpotlight1", [46262u], BozjaRuleKind.Artillery),
                new("CruelCoil", [], BozjaRuleKind.Artillery),
                new("unk_46194", [46194u], BozjaRuleKind.Artillery),
                new("DramaticLysis2", [46260u], BozjaRuleKind.Artillery),
                new("UnmitigatedExplosion", [46258u], BozjaRuleKind.Artillery),
                new("Constrictor", [46274u], BozjaRuleKind.Artillery),
                new("Splattershed2", [47558u], BozjaRuleKind.Artillery),
                new("GrotesquerieAct3", [48649u, 46241u, 46242u, 46244u, 46245u, 46246u], BozjaRuleKind.Artillery),
                new("GrandEntrance1", [46241u], BozjaRuleKind.Artillery),
                new("GrandEntrance3", [46243u], BozjaRuleKind.Artillery),
                new("GrandEntrance0", [46240u], BozjaRuleKind.Artillery),
                new("BringDownTheHouse0", [46244u], BozjaRuleKind.Artillery),
                new("BringDownTheHouse1", [46245u], BozjaRuleKind.Artillery),
                new("DramaticLysis1", [46256u], BozjaRuleKind.Artillery),
                new("SplitScourge1", [46251u], BozjaRuleKind.Artillery),
                new("GrandEntrance2", [46242u], BozjaRuleKind.Artillery),
                new("BringDownTheHouse2", [46246u], BozjaRuleKind.Artillery),
                new("GrotesquerieCurtainCall", [], BozjaRuleKind.Artillery),
                new("Slaughtershed0", [44489u], BozjaRuleKind.Artillery),
                new("DramaticLysis4", [46292u], BozjaRuleKind.Artillery),
                new("DramaticLysis", [], BozjaRuleKind.Artillery),
                new("FourthWallFusion1", [], BozjaRuleKind.Artillery),
                new("RaptorKnuckles2", [47559u], BozjaRuleKind.Artillery),
                new("SerpentineScourge2", [47548u], BozjaRuleKind.Artillery),
                new("RefreshingOverkill2", [46394u], BozjaRuleKind.Artillery),
                new("RefreshingOverkill1", [46393u], BozjaRuleKind.Artillery),
                new("unk_48028", [48028u], BozjaRuleKind.Artillery),
                new("unk_46395", [46395u], BozjaRuleKind.Artillery),
                new("ArcadiaAflame", [46376u], BozjaRuleKind.Artillery),
                new("TopTierSlam1", [46302u], BozjaRuleKind.Artillery),
                new("WingedScourge2", [46300u], BozjaRuleKind.Artillery),
                new("MightyMagic1", [46304u], BozjaRuleKind.Artillery),
                new("EsotericFinisher", [46374u], BozjaRuleKind.Artillery),
                new("FirefallSplash1", [46308u], BozjaRuleKind.Artillery),
                new("ManaBurst1", [46311u], BozjaRuleKind.Artillery),
                new("HeavySlam0", [46312u], BozjaRuleKind.Artillery),
                new("UnmitigatedImpact", [46320u], BozjaRuleKind.Artillery),
                new("HeavySlam2", [48733u], BozjaRuleKind.Artillery),
                new("SerpentineScourge", [], BozjaRuleKind.Artillery),
                new("RaptorKnuckles", [], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 1327);

        M12S2TheLindwurm = new(
            "M12S2TheLindwurm",
            "阿卡狄亚零式登天斗技场 重量级4·林德布鲁姆 P2",
            0x4B02u,
            0,
            Center,
            M12SP2DefaultArena,
            [
                new("ArcadiaAflame", [46376u], BozjaRuleKind.Artillery),
                new("Replication1SecondBait", [46301u, 46303u, 46298u, 46299u], BozjaRuleKind.Artillery),
                new("Replication1Guidance", [], BozjaRuleKind.Artillery),
                new("WingedScourge", [46300u], BozjaRuleKind.Artillery),
                new("WingedScourgeSecond", [46298u, 46299u], BozjaRuleKind.Artillery),
                new("MightyMagicTopTierSlamFirstBait", [46301u, 46303u], BozjaRuleKind.Artillery),
                new("SnakingKick", [46375u], BozjaRuleKind.Artillery),
                new("MightyMagicTopTierSlamSecondBait", [], BozjaRuleKind.Artillery),
                new("DoubleSobatBuster", [], BozjaRuleKind.Artillery),
                new("DoubleSobatRepeat", [46373u], BozjaRuleKind.Artillery),
                new("EsotericFinisher", [46374u], BozjaRuleKind.Artillery),
                new("Replication2Staging", [], BozjaRuleKind.Artillery),
                new("Replication2FirefallSplash", [], BozjaRuleKind.Artillery),
                new("Replication2ScaldingWaves", [], BozjaRuleKind.Artillery),
                new("Replication2ManaBurst", [], BozjaRuleKind.Artillery),
                new("Replication2HeavySlam", [], BozjaRuleKind.Artillery),
                new("Replication2HemorrhagicProjection", [], BozjaRuleKind.Artillery),
                new("Replication2ReenactmentOrder", [46316u], BozjaRuleKind.Artillery),
                new("Replication2ReenactmentAOEs", [46316u], BozjaRuleKind.Artillery),
                new("Replication2ReenactmentScaldingWaves", [46316u], BozjaRuleKind.Artillery),
                new("Replication2ReenactmentTowers", [46316u], BozjaRuleKind.Artillery),
                new("Replication2TimelessSpite", [46382u, 46383u], BozjaRuleKind.Artillery),
                new("ManaSphere", [], BozjaRuleKind.Artillery),
                new("BloodWakeningReplay", [46336u], BozjaRuleKind.Artillery),
                new("Netherworld", [46379u, 46380u], BozjaRuleKind.Artillery),
                new("IdyllicDreamRaidwide", [46345u], BozjaRuleKind.Artillery),
                new("IdyllicDreamStaging", [], BozjaRuleKind.Artillery),
                new("IdyllicDreamArena", [], BozjaRuleKind.Artillery),
                new("IdyllicDreamPowerGusherSnakingKick", [46354u, 46353u], BozjaRuleKind.Artillery),
                new("LindwurmsMeteor", [46322u], BozjaRuleKind.Artillery),
                new("IdyllicDreamElementalMeteor", [], BozjaRuleKind.Artillery),
                new("ArcadianArcanum", [46377u], BozjaRuleKind.Artillery),
                new("IdyllicDreamWurmStackSpread", [], BozjaRuleKind.Artillery),
                new("IdyllicDreamSharedState", [], BozjaRuleKind.Artillery),
                new("IdyllicDreamLindwurmsDarkII", [], BozjaRuleKind.Artillery),
                new("IdyllicDreamWindTower", [], BozjaRuleKind.Artillery),
                new("IdyllicDreamHotBlooded", [], BozjaRuleKind.Artillery),
                new("IdyllicDreamDoom", [], BozjaRuleKind.Artillery),
                new("LindwurmsStoneIII", [46327u], BozjaRuleKind.Artillery),
                new("LindwurmsPortent", [], BozjaRuleKind.Artillery),
                new("IdyllicDreamManaBurstPlayer", [], BozjaRuleKind.Artillery),
                new("IdyllicDreamHeavySlamPlayer", [], BozjaRuleKind.Artillery),
                new("IdyllicDreamPlayerCastCounter", [], BozjaRuleKind.Artillery),
                new("ArcadianHell5x", [46388u], BozjaRuleKind.Artillery),
                new("ArcadianHell9x", [46389u], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 1327);

        Definitions = [M01SBlackCat, M02SHoneyBLovely, M03SBruteBomber, M04SWickedThunder, M05SDancingGreen, M06SSugarRiot, M07SBruteAbombinator, M08SHowlingBlade, M09SVampFatale, M10STheXtremes, M11STheTyrant, M12SLindwurm, M12S2TheLindwurm];
    }

    internal static float ExtraCastTime(uint actionId) => actionId switch
    {
        // M01SBlackCat
        37981u or 37983u or 38015u or 38017u or 38019u or 38021u or 37963u => 1.0f,

        // M02SHoneyBLovely
        37275u or 37276u or 37292u or 37293u or 39805u or 37288u => 1.0f,
        37254u or 37255u or 37272u or 37264u or 37265u or 39692u or 39693u => 0.7f,
        37268u => 1.6f,
        37290u => 4.0f,
        39972u or 39973u or 39974u => 6.3f,

        // M03SBruteBomber
        37848u or 37849u or 37850u or 37851u or 37854u or 37855u or 37856u or 37857u => 0.8f,
        39656u or 39657u or 39658u or 39659u or 39724u or 39726u or 39896u or 39898u => 1.2f,
        37916u or 37917u => 0.5f,

        // M04SWickedThunder
        37570u or 36335u or 38513u or 38368u or 38369u or 38386u or 38416u or 38418u
            or 38430u or 38406u or 38407u or 38408u or 38409u or 38420u or 38422u or 38425u => 1.0f,
        38393u or 38394u or 38395u => 1.3f,

        // M05SDancingGreen
        42834u or 42836u => 0.5f,

        // M06SSugarRiot
        42641u or 42642u => 2.0f,
        42614u or 42624u or 42627u or 42631u or 42626u or 42633u or 37834u or 42621u
            or 42623u or 42622u or 42625u or 37896u or 39485u or 42685u => 0.9f,
        42645u => 0.6f,
        42600u or 42595u => 7.0f,
        42602u or 42604u or 42648u or 42649u => 6.0f,
        42605u or 42682u => 1.0f,

        // M07SBruteAbombinator
        42334u or 42368u or 42333u or 42367u or 42401u or 42400u => 3.5f,
        42380u or 42383u or 42385u or 42402u or 42411u or 42384u or 42412u or 42381u or 42382u => 3.8f,
        42335u or 42336u or 42349u or 42413u => 1.0f,
        42359u => 2.0f,
        42373u or 43338u or 42377u => 1.3f,
        42407u or 42409u => 0.5f,

        // M08S (Lumina verified ExtraCastTime100ms)
        41880u or 41881u or 41882u or 42927u => 0.5f,
        42103u or 42104u => 0.7f,
        42079u or 42081u or 42085u or 42828u or 42132u or 43522u => 1.0f,
        41927u or 41946u => 2.4f,
        // M09S (Lumina verified ExtraCastTime100ms)
        46853u => 0.5f,
        45967u or 45988u => 0.7f,
        45898u => 0.9f,
        45917u or 45973u or 45984u => 1.2f,
        45914u => 2.0f,
        45892u => 2.2f,
        45886u => 4.9f,

        // M10S (Lumina verified ExtraCastTime100ms)
        46486u or 46528u or 46530u or 46537u => 0.7f,
        47249u => 1.0f,
        46566u or 46567u or 47255u or 47256u or 47257u or 47258u => 1.5f,

        // M11S (Lumina verified ExtraCastTime100ms)
        46098u or 46120u or 46127u or 46140u or 46150u or 46170u or 46173u or 47037u => 1.0f,
        46121u or 46143u => 2.0f,
        46114u or 46115u or 47035u => 4.0f,
        46154u or 46156u or 46158u or 46160u => 9.5f,

        // M12S1 (Lumina verified ExtraCastTime100ms; M12S2 has 0 non-zero actions)
        46275u or 46278u or 47555u or 47556u => 2.1f,
        46185u => 10.7f,
        _ => 0f,
    };
}
