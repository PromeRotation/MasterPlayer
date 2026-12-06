using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ForkedNormalIndexCatalog
{

    internal static readonly Vector3 ArenaCenter = new(0f, 0f, -628f);

    private static Vector2[] RelHexagon(float edge)
    {
        var verts = new Vector2[6];
        for (var i = 0; i < 6; ++i)
        {
            var (sin, cos) = MathF.SinCos((30f + 60f * i) * MathConstants.DegToRad);
            verts[i] = new(sin * edge, cos * edge);
        }
        return verts;
    }

    private static Vector2[] SquareOnEdge(Vector2 a, Vector2 b)
    {
        var mid = (a + b) * 0.5f;
        var normal = Vector2.Normalize(mid);
        return [a, b, b + normal * 15f, a + normal * 15f];
    }

    private static Vector2[] WorldHexagon(float edge)
    {
        var c = new Vector2(ArenaCenter.X, ArenaCenter.Z);
        var verts = new Vector2[6];
        for (var i = 0; i < 6; ++i)
        {
            var (sinD, cosD) = Math.SinCos((30f + 60f * i) * MathConstants.DegToRad);
            verts[i] = c + new Vector2((float)sinD, (float)cosD) * edge;
        }
        return verts;
    }

    private static Vector2[] WorldSquareOnEdge(Vector2 a, Vector2 b)
    {
        var c = new Vector2(ArenaCenter.X, ArenaCenter.Z);
        var mid = new Vector2((a.X + b.X) * 0.5f, (a.Y + b.Y) * 0.5f);
        var d = mid - c;
        var inv = 1f / MathF.Sqrt(d.X * d.X + d.Y * d.Y);
        var normal = new Vector2(d.X * inv, d.Y * inv);
        return [a, b, b + normal * 15f, a + normal * 15f];
    }

    private static readonly Vector2[] DeathHole = RelHexagon(6f);
    private static readonly Vector2[] Hex15 = RelHexagon(15f);
    private static readonly Vector2[] WorldHex15 = WorldHexagon(15f);
    private static readonly Vector2[] SquareS = SquareOnEdge(Hex15[5], Hex15[0]);
    private static readonly Vector2[] SquareSE = WorldSquareOnEdge(WorldHex15[0], WorldHex15[1]);
    private static readonly Vector2[] SquareNE = SquareOnEdge(Hex15[1], Hex15[2]);
    private static readonly Vector2[] SquareN = WorldSquareOnEdge(WorldHex15[2], WorldHex15[3]);
    private static readonly Vector2[] SquareNW = SquareOnEdge(Hex15[3], Hex15[4]);
    private static readonly Vector2[] SquareSW = WorldSquareOnEdge(WorldHex15[4], WorldHex15[5]);

    internal static readonly ClipperPolygon InitialPoly =
        JeunoClipperHelper.BuildFromRelative([Hex15, SquareS, SquareNE, SquareNW], [DeathHole]);

    internal static readonly ClipperPolygon FullPoly =
        JeunoClipperHelper.BuildRelative(ArenaCenter, [WorldHex15, WorldSquareOnEdge(WorldHex15[5], WorldHex15[0]), SquareSE, WorldSquareOnEdge(WorldHex15[1], WorldHex15[2]), SquareN, WorldSquareOnEdge(WorldHex15[3], WorldHex15[4]), SquareSW], [WorldHexagon(6f)]);

    internal static readonly ClipperPolygon ExtraPoly =
        JeunoClipperHelper.BuildRelative(ArenaCenter, [SquareSE, SquareSW, SquareN]);

    internal static readonly IGeometryShape InitialBounds = InitialPoly.ToArenaGeometry(ArenaCenter);
    internal static readonly IGeometryShape FullBounds = FullPoly.ToArenaGeometry(ArenaCenter);
    internal static readonly GeometryTemplate ExtraShape = new JeunoClipperPolygonTemplate(ExtraPoly, ArenaCenter);

    internal const float InitialRadius = 27.990387f;
    internal const float FullRadius = 27.990387f;

    internal static readonly Vector3[] PhantomPositions =
    [
        new(0f, 0f, -612.5f),
        new(-13.423f, 0f, -635.75f),
        new(13.423f, 0f, -635.75f),
    ];

    internal static readonly Vector3[] ElementWaitSpots = BuildWaitSpots();

    private static Vector3[] BuildWaitSpots()
    {
        var spots = new Vector3[6];
        for (var i = 0; i < 6; ++i)
        {
            var (sin, cos) = MathF.SinCos((30f + 60f * i) * MathConstants.DegToRad);
            spots[i] = new(ArenaCenter.X + sin * 9f, 0f, ArenaCenter.Z + cos * 9f);
        }
        return spots;
    }

    internal static readonly BozjaDefinition Definition = new(
        "FTMN4Index",
        "魔之塔·目录",
        0x4B5Fu,
        0,
        ArenaCenter,
        InitialBounds,
        [
            new("ArenaShapes", [48394u, 48401u], BozjaRuleKind.Artillery),
            new("FlyingDecreeGuide", [48403u, 48405u, 48406u], BozjaRuleKind.Artillery),
            new("FlyingDecreeKnockbacks", [48403u, 48405u, 48406u], BozjaRuleKind.Artillery),
            new("FlareCasts", [48415u, 48416u], BozjaRuleKind.Artillery),
            new("SealedImplementsAway", [48385u], BozjaRuleKind.Artillery),
            new("SealedImplementsNear", [48387u], BozjaRuleKind.Artillery),
            new("ElementOrbs", [], BozjaRuleKind.Artillery),
            new("ElementFloor", [], BozjaRuleKind.Artillery),
            new("ElementRings", [], BozjaRuleKind.Artillery),
            new("ElementWaitGuide", [], BozjaRuleKind.Artillery),
            new("ElementaryChemistryRects", [48905u], BozjaRuleKind.Artillery),
            new("HolyLanceShockwaves", [48405u, 48406u], BozjaRuleKind.Artillery),
            new("SlashCombos", [48391u, 48389u], BozjaRuleKind.Artillery),
            new("AllConsumingFlames", [48420u], BozjaRuleKind.Artillery),
            new("ProphecyMeteors", [48413u, 48414u], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: InitialRadius, Territory: 1346);
}
