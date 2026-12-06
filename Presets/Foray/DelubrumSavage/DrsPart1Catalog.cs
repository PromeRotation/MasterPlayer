using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class DrsPart1Catalog
{

    // --- DRS1 TrinitySeeker ---
    internal static readonly Vector3 Drs1StartingCenter = DelubrumArenas.SeekerStarting(0f).Position;
    internal static readonly IGeometryShape Drs1StartingArena = DelubrumArenas.SeekerStarting(0f);
    internal static readonly Vector3 Drs1DefaultCenter = DelubrumArenas.SeekerDefault(0f).Position;
    internal static readonly IGeometryShape Drs1DefaultArena = DelubrumArenas.SeekerDefault(0f);

    internal static readonly ClipperPolygon Drs1Blade1Poly; // BalefulBlade1 (DonutSegmentV 20..30)
    internal static readonly ClipperPolygon Drs1Blade2Poly; // BalefulBlade2 (ConeV 20)

    // --- DRS2 StygimolochWarrior ---
    internal static readonly Vector3 Drs2ArenaCenter = new(-160f, 0f, 78f);
    internal static readonly IGeometryShape Drs2Arena = new RectangleGeometry(Drs2ArenaCenter, 0f, 35f, 35f);

    // --- DRS7 StygimolochLord ---
    internal static readonly Vector3 Drs7BaseCenter = new(-416f, 0f, -184f);
    internal static readonly ClipperPolygon Drs7DefaultPoly;
    internal static readonly Vector3 Drs7DefaultCenter;
    internal static readonly float Drs7DefaultRadius;
    internal static readonly IGeometryShape Drs7DefaultArena;

    internal static readonly ClipperPolygon Drs7LabPoly;
    internal static readonly Vector3 Drs7LabCenter;
    internal static readonly float Drs7LabRadius;
    internal static readonly IGeometryShape Drs7LabArena;

    internal static readonly ClipperPolygon Drs7BorderRelPoly;
    internal static readonly GeometryTemplate Drs7BorderTemplate;

    static DrsPart1Catalog()
    {
        Drs1Blade1Poly = JeunoClipperHelper.BuildRelative(default, BuildDrs1BladeShapes(false), []);
        Drs1Blade2Poly = JeunoClipperHelper.BuildRelative(default, BuildDrs1BladeShapes(true), []);

        var defaultCircle = new[] { PolygonVertices(new(-416f, -184f), 34.5f, 48) };
        var defaultDiffs = new[]
        {
            ThaleiaPolygonHelpers.RectVertices(new(-416f, -219f), 20f, 1.4f),
            ThaleiaPolygonHelpers.RectVertices(new(-416f, -149.014f), 20f, 1.25f),
        };
        Drs7DefaultPoly = ClipperPolygon.Difference(defaultCircle, defaultDiffs,
            out Drs7DefaultCenter, out _, out _, out Drs7DefaultRadius);
        Drs7DefaultArena = Drs7DefaultPoly.ToArenaGeometry(Drs7DefaultCenter);

        var labDiffs = new[]
        {
            DonutVertices(new(-416f, -184f), 30f, 34.5f, 48),
            DonutVertices(new(-416f, -184f), 17f, 25f, 48),
            PolygonVertices(new(-416f, -184f), 12f, 48),
        };
        var labUnions = BuildDrs7Alcoves();
        Drs7LabPoly = BuildUnionAfterDifference(defaultCircle, labDiffs, labUnions,
            out Drs7LabCenter, out Drs7LabRadius);
        Drs7LabArena = Drs7LabPoly.ToArenaGeometry(Drs7LabCenter);

        var relOrigin = new Vector2(-416f - Drs7DefaultCenter.X, -184f - Drs7DefaultCenter.Z);
        var relDiffs = new[]
        {
            DonutVertices(relOrigin, 30f, 34.5f, 48),
            DonutVertices(relOrigin, 17f, 25f, 48),
            PolygonVertices(relOrigin, 12f, 48),
        };
        var relUnions = BuildDrs7Alcoves(new(-416f, -184f), Drs7DefaultCenter);
        Drs7BorderRelPoly = JeunoClipperHelper.BuildFromRelative(relDiffs, relUnions);
        Drs7BorderTemplate = new JeunoClipperPolygonTemplate(Drs7BorderRelPoly, Drs7DefaultCenter);

        Drs7 = new("DRS7StygimolochLord", "零式冥河之王", 0x30B2, 0,
            Drs7DefaultCenter, Drs7DefaultArena,
        [
            new("RapidBoltsAOE", [22478], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("RapidBoltsBait", [], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("FoeSplitter", [22487], BozjaRuleKind.Artillery, new FanTemplate(9f, 90f * MathConstants.DegToRad)),
            new("ViciousSwipe", [21842], BozjaRuleKind.Artillery, new CircleTemplate(8f)),
            new("Whack", [22481], BozjaRuleKind.Aoe, new FanTemplate(40f, 60f * MathConstants.DegToRad)),
            new("ThousandTonzeSwing", [22488], BozjaRuleKind.Aoe, new CircleTemplate(20f)),
            new("ThunderousDischarge", [23352], BozjaRuleKind.CastCounter),
            new("CrushingHoof", [22485, 22486], BozjaRuleKind.Artillery, new CircleTemplate(25f)),
            new("Border", [22467], BozjaRuleKind.Artillery, Drs7BorderTemplate),
            new("FatefulWords", [22473, 22474], BozjaRuleKind.Artillery),
            new("DevastatingBoltOuter", [22469], BozjaRuleKind.Aoe, new DonutTemplate(25f, 30f)),
            new("DevastatingBoltInner", [22470], BozjaRuleKind.Aoe, new DonutTemplate(12f, 17f)),
            new("Electrocution", [22476], BozjaRuleKind.Aoe, new CircleTemplate(3f)),
        ], PullRadius: float.MaxValue, SampleRadius: Drs7DefaultRadius, Territory: 937);

        Definitions = [Drs1, Drs2, Drs7];
    }

    internal static GeometryTemplate BuildDrs1BladeSafeTemplate(bool phantomEdge, Vector3 origin)
        => new JeunoClipperPolygonTemplate(phantomEdge ? Drs1Blade2Poly : Drs1Blade1Poly, origin);

    internal static GeometryTemplate BuildDrs1BladeNavTemplate(bool phantomEdge, Vector3 origin)
        => new JeunoInvertedPolygonTemplate(phantomEdge ? Drs1Blade2Poly : Drs1Blade1Poly, origin, 30f);

    internal sealed record Drs7KnockbackTemplate(
        Vector3 ArenaCenter,
        Vector3 Origin,
        float SignedDistance,
        float MaxOriginRange,
        ClipperPolygon Polygon,
        float SampleRadius) : GeometryTemplate
    {
        public override GeometryKind Kind => GeometryKind.WorldPolygon;
        public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
            => new Drs7KnockbackGeometry(this, position.Y);

        internal bool Contains(float x, float z)
        {
            var dx = x - Origin.X;
            var dz = z - Origin.Z;
            var lenSq = dx * dx + dz * dz;
            if (lenSq > MaxOriginRange * MaxOriginRange)
                return false;
            var destX = x;
            var destZ = z;
            if (lenSq > 0f)
            {
                var len = MathF.Sqrt(lenSq);
                var dist = SignedDistance < 0f ? -MathF.Min(-SignedDistance, len) : SignedDistance;
                var scale = dist / len;
                destX += dx * scale;
                destZ += dz * scale;
            }
            return !Polygon.Contains(destX - ArenaCenter.X, destZ - ArenaCenter.Z);
        }

        internal float Distance(float x, float z) => Contains(x, z) ? 0f : 1f;
    }

    private sealed class Drs7KnockbackGeometry(Drs7KnockbackTemplate template, float y)
        : GeometryShape(template.ArenaCenter with { Y = y })
    {
        private readonly CircleGeometry exterior = new(template.ArenaCenter with { Y = y }, template.SampleRadius);
        private IReadOnlyList<IReadOnlyList<Vector3>>? contours;

        public override GeometryKind Kind => GeometryKind.WorldPolygon;
        public override GeometryBounds GetBounds() => exterior.GetBounds();
        public override bool Contains(Vector3 point, float epsilon = 1e-5f) => template.Contains(point.X, point.Z);

        public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
            => contours ??= GeometryGridSampler.Sample(Position, template.SampleRadius, template.Distance)
                .SelectMany(s => s.GetContours(segments)).ToArray();
    }

    private static Vector2[][] BuildDrs1BladeShapes(bool cone)
    {
        var shapes = new Vector2[4][];
        for (var i = 0; i < 4; ++i)
        {
            var dir = (45f + i * 90f) * MathConstants.DegToRad;
            var half = 22.5f * MathConstants.DegToRad;
            shapes[i] = cone
                ? ConeVertices(new(0f, 0f), 20f, dir, half, 6)
                : DonutSegmentVertices(new(0f, 0f), 20f, 30f, dir, half, 6);
        }
        return shapes;
    }

    private static Vector2[][] BuildDrs7Alcoves(Vector2 origin = default, Vector3 subtractCenter = default)
    {
        if (origin == default)
            origin = new(-416f, -184f);
        var a45 = -45f * MathConstants.DegToRad;
        var rects = new Vector2[16][];
        var outerBase = new Vector2(-416f, -211.5f);
        var innerStart = RotateAroundOrigin(22.5f, origin, new(-416f, -198.5f));
        var innerOffset = -22.5f * MathConstants.DegToRad;
        var sub = new Vector2(subtractCenter.X, subtractCenter.Z);
        for (var i = 0; i < 8; ++i)
        {
            var outerPos = (i == 0 ? outerBase : RotateAroundOrigin(i * 45f, origin, outerBase)) - sub;
            rects[i] = BossModRectVertices(outerPos, 2f, 4f, a45 * i);
            var innerPos = (i == 0 ? innerStart : RotateAroundOrigin(i * 45f, origin, innerStart)) - sub;
            rects[8 + i] = BossModRectVertices(innerPos, 2f, 4f, innerOffset + a45 * i);
        }
        return rects;
    }

    private static Vector2[] BossModRectVertices(Vector2 offset, float halfWidth, float halfHeight, float rotation)
    {
        var (s, c) = rotation != 0f ? ((float, float))Math.SinCos(rotation) : (0f, 1f);
        var dxX = c * halfWidth;
        var dxZ = -s * halfWidth;
        var dzX = s * halfHeight;
        var dzZ = c * halfHeight;
        return
        [
            new(dxX - dzX + offset.X, dxZ - dzZ + offset.Y),
            new(-dxX - dzX + offset.X, -dxZ - dzZ + offset.Y),
            new(-dxX + dzX + offset.X, -dxZ + dzZ + offset.Y),
            new(dxX + dzX + offset.X, dxZ + dzZ + offset.Y),
        ];
    }

    private static Vector2 RotateAroundOrigin(float degrees, Vector2 origin, Vector2 point)
    {
        var (sin, cos) = ((float, float))Math.SinCos(degrees * MathConstants.DegToRad);
        var dx = point.X - origin.X;
        var dz = point.Y - origin.Y;
        var rotatedX = cos * dx - sin * dz;
        var rotatedZ = sin * dx + cos * dz;
        return new(origin.X + rotatedX, origin.Y + rotatedZ);
    }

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

    private static Vector2[] DonutVertices(Vector2 center, float innerRadius, float outerRadius, int edges)
    {
        var angleInc = (MathF.PI * 2f) / edges;
        var verts = new Vector2[2 * edges + 2];
        var idxInner = 2 * edges + 1;
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = ((float, float))Math.SinCos(i * angleInc);
            verts[i] = new(outerRadius * sin + center.X, outerRadius * cos + center.Y);
            verts[idxInner - i] = new(innerRadius * sin + center.X, innerRadius * cos + center.Y);
        }
        var (s0, c0) = (0f, 1f);
        verts[edges] = new(outerRadius * s0 + center.X, outerRadius * c0 + center.Y);
        verts[edges + 1] = new(innerRadius * s0 + center.X, innerRadius * c0 + center.Y);
        return verts;
    }

    private static Vector2[] ConeVertices(Vector2 center, float radius, float centerDir, float halfAngle, int edges)
    {
        var angleInc = 2f * halfAngle / edges;
        var startAngle = centerDir - halfAngle;
        var verts = new Vector2[edges + 2];
        for (var i = 0; i <= edges; ++i)
        {
            var (sin, cos) = ((float, float))Math.SinCos(startAngle + i * angleInc);
            verts[i] = new(radius * sin + center.X, radius * cos + center.Y);
        }
        verts[edges + 1] = center;
        return verts;
    }

    private static Vector2[] DonutSegmentVertices(Vector2 center, float innerRadius, float outerRadius, float centerDir, float halfAngle, int edges)
    {
        var angleInc = 2f * halfAngle / edges;
        var startAngle = centerDir - halfAngle;
        var n = edges + 1;
        var verts = new Vector2[2 * edges + 2];
        var idxInner = 2 * edges + 1;
        for (var i = 0; i < n; ++i)
        {
            var (sin, cos) = ((float, float))Math.SinCos(startAngle + i * angleInc);
            verts[i] = new(outerRadius * sin + center.X, outerRadius * cos + center.Y);
            verts[idxInner - i] = new(innerRadius * sin + center.X, innerRadius * cos + center.Y);
        }
        return verts;
    }

    private static ClipperPolygon BuildUnionAfterDifference(
        IEnumerable<IReadOnlyList<Vector2>> unionShapes,
        IEnumerable<IReadOnlyList<Vector2>> diffShapes,
        IEnumerable<IReadOnlyList<Vector2>> additionalShapes,
        out Vector3 center,
        out float radius)
    {
        var basePoly = ClipperPolygon.Difference(unionShapes, diffShapes, out var baseCenter, out _, out _, out _);
        var worldBasePaths = new Paths64();
        var shift = new Vector2(baseCenter.X, baseCenter.Z);
        foreach (var part in basePoly.Parts)
        {
            worldBasePaths.Add(ToPath64(part.Exterior, shift));
            foreach (var hole in part.Holes)
                worldBasePaths.Add(ToPath64(hole, shift));
        }
        var addPaths = new Paths64();
        foreach (var add in additionalShapes)
            addPaths.AddRange(ClipperPolygon.Simplify([add]));

        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject(worldBasePaths);
        clipper.AddSubject(addPaths);
        var tree = new PolyTree64();
        clipper.Execute(ClipType.Union, FillRule.NonZero, tree);

        var worldParts = new List<ClipperPolygon.Part>();
        Collect(tree, worldParts);
        var minX = float.MaxValue;
        var maxX = float.MinValue;
        var minZ = float.MaxValue;
        var maxZ = float.MinValue;
        foreach (var part in worldParts)
            foreach (var v in part.Exterior)
            {
                if (v.X < minX) minX = v.X;
                if (v.X > maxX) maxX = v.X;
                if (v.Y < minZ) minZ = v.Y;
                if (v.Y > maxZ) maxZ = v.Y;
            }
        var cx = (minX + maxX) * 0.5f;
        var cz = (minZ + maxZ) * 0.5f;
        center = new(cx, 0f, cz);
        radius = MathF.Max((maxX - minX) * 0.5f, (maxZ - minZ) * 0.5f);

        var relParts = new ClipperPolygon.Part[worldParts.Count];
        var c2 = new Vector2(cx, cz);
        for (var i = 0; i < worldParts.Count; ++i)
        {
            var wp = worldParts[i];
            var ext = new Vector2[wp.Exterior.Length];
            for (var j = 0; j < ext.Length; ++j) ext[j] = wp.Exterior[j] - c2;
            var holes = new Vector2[wp.Holes.Length][];
            for (var j = 0; j < holes.Length; ++j)
            {
                holes[j] = new Vector2[wp.Holes[j].Length];
                for (var k = 0; k < holes[j].Length; ++k)
                    holes[j][k] = wp.Holes[j][k] - c2;
            }
            relParts[i] = new(ext, holes);
        }
        return new(relParts);

        static Path64 ToPath64(Vector2[] pts, Vector2 offset)
        {
            var path = new Path64(pts.Length);
            for (var i = 0; i < pts.Length; ++i)
                path.Add(new Point64((pts[i].X + offset.X) * ClipperPolygon.Scale, (pts[i].Y + offset.Y) * ClipperPolygon.Scale));
            return path;
        }

        static void Collect(PolyPath64 parent, List<ClipperPolygon.Part> parts)
        {
            for (var i = 0; i < parent.Count; ++i)
            {
                var ext = parent[i];
                if (ext.Polygon == null || ext.Polygon.Count == 0) continue;
                var extPts = new Vector2[ext.Polygon.Count];
                for (var j = 0; j < ext.Polygon.Count; ++j)
                    extPts[j] = new(ext.Polygon[j].X * ClipperPolygon.InvScale, ext.Polygon[j].Y * ClipperPolygon.InvScale);
                var holes = new List<Vector2[]>();
                for (var j = 0; j < ext.Count; ++j)
                {
                    var hole = ext[j];
                    if (hole.Polygon == null || hole.Polygon.Count == 0) continue;
                    var holePts = new Vector2[hole.Polygon.Count];
                    for (var k = 0; k < hole.Polygon.Count; ++k)
                        holePts[k] = new(hole.Polygon[k].X * ClipperPolygon.InvScale, hole.Polygon[k].Y * ClipperPolygon.InvScale);
                    holes.Add(holePts);
                    Collect(hole, parts);
                }
                parts.Add(new(extPts, [.. holes]));
            }
        }
    }

    internal static readonly BozjaDefinition Drs1 = new("DRS1TrinitySeeker", "零式求道之三位一体", 0x3135, 0,
        Drs1StartingCenter, Drs1StartingArena,
    [
        new("ArenaChange", [23251], BozjaRuleKind.Artillery, new DonutTemplate(25f, 30f)),
        new("VerdantTempest", [23347], BozjaRuleKind.Raidwide, GlobalHint: true),
        new("ActOfMercy", [23247], BozjaRuleKind.Artillery, new DungeonCrossTemplate(50f, 4f)),
        new("MercyFourfold", [23444], BozjaRuleKind.Artillery, new FanTemplate(50f, 180f * MathConstants.DegToRad)),
        new("MercifulMoon", [23241], BozjaRuleKind.CastCounter),
        new("MercifulBreeze", [23240], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5f, 50f)),
        new("MercifulBlooms", [23242], BozjaRuleKind.Aoe, new CircleTemplate(20f)),
        new("MercifulArc", [23252], BozjaRuleKind.Artillery, new FanTemplate(12f, 90f * MathConstants.DegToRad)),
        new("BalefulSwathe", [23248], BozjaRuleKind.Artillery, new ThaleiaBackRectTemplate(50f, 50f, -5f)),
        new("BalefulOnslaught1", [23253], BozjaRuleKind.Artillery, new FanTemplate(10f, 90f * MathConstants.DegToRad)),
        new("BalefulOnslaught2", [23254], BozjaRuleKind.Artillery, new FanTemplate(10f, 90f * MathConstants.DegToRad)),
        new("BurningChains", [23243], BozjaRuleKind.Artillery),
        new("BalefulBlade", [23230, 23231], BozjaRuleKind.Artillery),
        new("BalefulFirestorm", [23255, 23256], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(20f, 50f)),
        new("IronImpact", [23250], BozjaRuleKind.CastCounter),
        new("IronRose", [23257], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8f, 50f)),
        new("IronSplitter", [23232], BozjaRuleKind.Artillery),
        new("DeadIron", [23245], BozjaRuleKind.Artillery, new FanTemplate(50f, 30f * MathConstants.DegToRad)),
    ], PullRadius: float.MaxValue, SampleRadius: DelubrumArenas.SeekerStartingRadius, Territory: 937);

    internal static readonly BozjaDefinition Drs2 = new("DRS2StygimolochWarrior", "零式冥河战士", 0x30AB, 0,
        Drs2ArenaCenter, Drs2Arena,
    [
        new("Devour", [22409], BozjaRuleKind.Aoe, new FanTemplate(6f, 120f * MathConstants.DegToRad)),
        new("UnrelentingCharge", [22425, 22426], BozjaRuleKind.Artillery),
        new("EntrapmentAttract", [22397, 22398], BozjaRuleKind.Artillery),
        new("LethalBlow", [22399], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(48f, 44f)),
        new("EntrapmentNormal", [22430], BozjaRuleKind.Artillery, new CircleTemplate(2.5f)),
        new("EntrapmentInescapable", [22430, 22431, 22432, 22433], BozjaRuleKind.Artillery, new CircleTemplate(2.5f)),
        new("LeapingSpark", [22411], BozjaRuleKind.Raidwide, GlobalHint: true),
        new("ViciousSwipe", [22423], BozjaRuleKind.Aoe, new CircleTemplate(15f)),
        new("CrazedRampage", [22424], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 13f),
        new("FocusedTremorLarge", [22415], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20f, 20f), MaxCasts: 2),
        new("ForcefulStrike", [22418], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(48f, 44f)),
        new("FocusedTremorSmall", [22417], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(10f, 10f)),
        new("FlailingStrikeBait", [22412], BozjaRuleKind.Artillery, new FanTemplate(40f, 60f * MathConstants.DegToRad)),
        new("FlailingStrike", [22412, 22413], BozjaRuleKind.Artillery, new FanTemplate(60f, 60f * MathConstants.DegToRad)),
        new("Coerce", [], BozjaRuleKind.Artillery),
    ], PullRadius: float.MaxValue, SampleRadius: 17.5f, Territory: 937);

    internal static readonly BozjaDefinition Drs7;
    internal static readonly BozjaDefinition[] Definitions;
}
