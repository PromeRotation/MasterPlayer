using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class EndwalkerSavageCatalog
{
    internal static readonly Vector3 Center = new(100f, 0f, 100f);

    // P1S Erichthonios
    internal static readonly IGeometryShape P1SSquareArena = new RectangleGeometry(Center, 0f, 40f, 40f);
    internal static readonly IGeometryShape P1SCircleArena = new CircleGeometry(Center, 20f);

    // P2S Hippokampos
    internal static readonly IGeometryShape P2SDefaultArena = new RectangleGeometry(Center, 0f, 35f, 45f);
    private static readonly Vector2[] P2SDefaultRect = BlackCatNormalArena.RectangleContour(Center, 17.5f, 22.5f);
    private static readonly Vector2[][] P2SCornerSquares =
    [
        BlackCatNormalArena.RectangleContour(new(90.5f, 0f, 90.5f), 4.5f, 4.5f),
        BlackCatNormalArena.RectangleContour(new(109.5f, 0f, 90.5f), 4.5f, 4.5f),
        BlackCatNormalArena.RectangleContour(new(90.5f, 0f, 109.5f), 4.5f, 4.5f),
        BlackCatNormalArena.RectangleContour(new(109.5f, 0f, 109.5f), 4.5f, 4.5f),
    ];
    private static readonly Vector2[][] P2SBridgeRects =
    [
        BlackCatNormalArena.RectangleContour(new(100f, 0f, 90.5f), 5f, 2f),
        BlackCatNormalArena.RectangleContour(new(100f, 0f, 109.5f), 5f, 2f),
        BlackCatNormalArena.RectangleContour(new(90.5f, 0f, 100f), 2f, 5f),
        BlackCatNormalArena.RectangleContour(new(109.5f, 0f, 100f), 2f, 5f),
    ];

    internal static (IGeometryShape BoundsArena, Vector3 BoundsCenter, float BoundsRadius, ClipperPolygon FloodHazardPoly) BuildP2SDelugeGeometry(int floodedCornerIndex)
    {
        var union = new List<Vector2[]>(8);
        for (var i = 0; i < 4; ++i)
            if (i + 1 != floodedCornerIndex)
                union.Add(P2SCornerSquares[i]);
        for (var i = 0; i < 4; ++i)
            union.Add(P2SBridgeRects[i]);

        var boundsPoly = ClipperPolygon.Difference(union, [], out var boundsCenter, out _, out _, out var boundsRadius);
        var hazardPoly = ClipperPolygon.Difference([P2SDefaultRect], union, out _, out _, out _, out _);
        return (boundsPoly.ToArenaGeometry(boundsCenter), boundsCenter, boundsRadius, hazardPoly);
    }

    // P3S Phoinix
    internal static readonly IGeometryShape P3SArena = new CircleGeometry(Center, 20f);

    // P4S1 / P4S2 Hesperos, P5S Proto-Carbuncle, P6S Hegemone, P7S Agdistis & P8S1/P8S2 Hephaistos
    internal static readonly IGeometryShape P4S1Arena = new RectangleGeometry(Center, 0f, 40f, 40f);
    internal static readonly IGeometryShape P4S2Arena = new CircleGeometry(Center, 20f);
    internal static readonly IGeometryShape P5SArena = new RectangleGeometry(Center, 0f, 30f, 30f);
    internal static readonly IGeometryShape P6SArena = new RectangleGeometry(Center, 0f, 40f, 40f);
    internal static readonly IGeometryShape P8S1Arena = new RectangleGeometry(Center, 0f, 40f, 40f);
    internal static readonly IGeometryShape P8S2Arena = new RectangleGeometry(Center, 0f, 40f, 40f);
    internal static readonly IGeometryShape P11SArena = new CircleGeometry(Center, 20f);

    // P9S Kokytos Clipper arenas & SafeWalls
    internal static readonly (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena) P9SDefaultArenaData = BuildP9SArena([]);
    internal static readonly (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena) P9SArenaUplift0Data = BuildP9SArena([
        JeunoClipperHelper.RectContour(new(100f, 0f, 119.5f), 8f, 2f),
        JeunoClipperHelper.RectContour(new(80.5f, 0f, 100f), 2f, 8f),
        JeunoClipperHelper.RectContour(new(119.5f, 0f, 100f), 2f, 8f),
        JeunoClipperHelper.RectContour(new(100f, 0f, 80.5f), 8f, 2f),
    ]);
    internal static readonly (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena) P9SArenaUplift45Data = BuildP9SArena([
        P9SRotatedRect(new(100f, 0f, 119.5f), -45f * MathConstants.DegToRad),
        P9SRotatedRect(new(80.5f, 0f, 100f), -135f * MathConstants.DegToRad),
        P9SRotatedRect(new(119.5f, 0f, 100f), 45f * MathConstants.DegToRad),
        P9SRotatedRect(new(100f, 0f, 80.5f), 135f * MathConstants.DegToRad),
    ]);
    internal static readonly (Vector3 Vertex1, Vector3 Vertex2)[] P9SWalls0 =
    [
        (new(93f, 0f, 117.5f), new(108f, 0f, 117.5f)),
        (new(82.5f, 0f, 93f), new(82.5f, 0f, 108f)),
        (new(117.5f, 0f, 93f), new(117.5f, 0f, 108f)),
        (new(93f, 0f, 82.5f), new(108f, 0f, 82.5f)),
    ];
    internal static readonly (Vector3 Vertex1, Vector3 Vertex2)[] P9SWalls45 = BuildP9SWalls45();

    private static Vector2[] P9SRotatedRect(Vector3 position, float rotRad)
        => JeunoClipperHelper.RotatedRectContour(P9SRotateAroundCenter(position), 8f, 2f, rotRad);

    private static Vector3 P9SRotateAroundCenter(Vector3 point)
    {
        var (sin, cos) = Math.SinCos(45d * (Math.PI / 180d));
        var dx = point.X - Center.X;
        var dz = point.Z - Center.Z;
        return new(Center.X + (float)cos * dx - (float)sin * dz, 0f, Center.Z + (float)sin * dx + (float)cos * dz);
    }

    private static (Vector3 Vertex1, Vector3 Vertex2)[] BuildP9SWalls45()
    {
        var walls = new (Vector3, Vector3)[4];
        for (var i = 0; i < 4; ++i)
            walls[i] = (P9SRotateAroundCenter(P9SWalls0[i].Vertex1), P9SRotateAroundCenter(P9SWalls0[i].Vertex2));
        return walls;
    }

    private static (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena) BuildP9SArena(Vector2[][] differences)
    {
        var poly = ClipperPolygon.Difference([JeunoClipperHelper.CircleContour(Center, 20f)], differences,
            out var center, out _, out _, out var radius);
        return (poly, center, radius, poly.ToArenaGeometry(center));
    }

    // P10S Pandaemonium Clipper arenas
    private static readonly Vector2[][] P10SUnion =
    [
        JeunoClipperHelper.RectContour(new(100f, 0f, 100f), 13f, 15f),
        JeunoClipperHelper.RectContour(new(125f, 0f, 85f), 4f, 15f),
        JeunoClipperHelper.RectContour(new(75f, 0f, 85f), 4f, 15f),
    ];
    private static readonly Vector2[] P10SBridgeL = JeunoClipperHelper.RectContour(new(83f, 0f, 92.5f), 4f, 1f);
    private static readonly Vector2[] P10SBridgeR = JeunoClipperHelper.RectContour(new(117f, 0f, 92.5f), 4f, 1f);
    internal static readonly (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena) P10SDefaultArenaData = BuildP10SArena(P10SUnion);
    internal static readonly (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena) P10SArenaLData = BuildP10SArena([.. P10SUnion, P10SBridgeL]);
    internal static readonly (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena) P10SArenaRData = BuildP10SArena([.. P10SUnion, P10SBridgeR]);
    internal static readonly (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena) P10SArenaLRData = BuildP10SArena([.. P10SUnion, P10SBridgeL, P10SBridgeR]);
    internal static readonly Vector3 P10SCenter = P10SDefaultArenaData.Center;
    internal static readonly float P10SRadius = P10SDefaultArenaData.Radius;

    private static (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena) BuildP10SArena(Vector2[][] union)
    {
        var poly = ClipperPolygon.Difference(union, [], out var center, out _, out _, out var radius);
        return (poly, center, radius, poly.ToArenaGeometry(center));
    }

    // P7S Agdistis Clipper arena & bridge geometry
    internal static readonly Vector3 P7SCircleNW = new(85.71058f, 0f, 91.75f);
    internal static readonly Vector3 P7SCircleS = new(100f, 0f, 116.5f);
    internal static readonly Vector3 P7SCircleNE = new(114.28942f, 0f, 91.75f);
    private static readonly Vector2[][] P7SCircleContours =
    [
        JeunoClipperHelper.PolygonContour(P7SCircleNW, 10f, 48),
        JeunoClipperHelper.PolygonContour(P7SCircleS, 10f, 48),
        JeunoClipperHelper.PolygonContour(P7SCircleNE, 10f, 48),
    ];
    internal static readonly (Vector3 Start, Vector3 End)[] P7SBridgeN =
    [
        (P7SCircleNW, P7SCircleNE),
    ];
    internal static readonly (Vector3 Start, Vector3 End)[] P7SBridgeEW =
    [
        (P7SCircleNW, P7SCircleS),
        (P7SCircleNE, P7SCircleS),
    ];
    internal static readonly (Vector3 Start, Vector3 End)[] P7SBridgeCenter =
    [
        (Center, P7SCircleNW),
        (Center, P7SCircleS),
        (Center, P7SCircleNE),
    ];
    internal static readonly (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena) P7SDefaultArenaData = BuildP7SDefaultArena();
    internal static readonly Vector3 P7SDefaultCenter = P7SDefaultArenaData.Center;
    internal static readonly float P7SDefaultRadius = P7SDefaultArenaData.Radius;
    internal static readonly IGeometryShape P7SDefaultArena = P7SDefaultArenaData.Arena;
    internal static readonly (ClipperPolygon Poly, Vector3 Origin) P7SSmallPrepAoe = BuildP7SSmallPrepAoe();

    private static Vector2[][] P7SRelCircleContours(Vector3 origin) =>
    [
        JeunoClipperHelper.RelPolygonContour(P7SCircleNW, origin, 10f, 48),
        JeunoClipperHelper.RelPolygonContour(P7SCircleS, origin, 10f, 48),
        JeunoClipperHelper.RelPolygonContour(P7SCircleNE, origin, 10f, 48),
    ];

    private static (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena) BuildP7SDefaultArena()
    {
        var poly = ClipperPolygon.Difference(
            [JeunoClipperHelper.PolygonContour(Center, 20f, 128)],
            [],
            out var center,
            out _,
            out _,
            out var radius);
        return (poly, center, radius, poly.ToArenaGeometry(center));
    }

    private static (ClipperPolygon Poly, Vector3 Origin) BuildP7SSmallPrepAoe()
    {
        var poly = JeunoClipperHelper.BuildFromRelative(
            [JeunoClipperHelper.RelRotatedSquareContour(Center, Center, 20f, 0f)],
            P7SRelCircleContours(Center));
        return (poly, Center);
    }

    internal static (ClipperPolygon Poly, Vector3 Origin) BuildP7SLargePrepAoe(Vector3 origin)
    {
        var poly = JeunoClipperHelper.BuildFromRelative(
            [JeunoClipperHelper.RelPolygonContour(Center, origin, 24.5f, 128)],
            [JeunoClipperHelper.RelPolygonContour(Center, origin, 20f, 128)]);
        return (poly, origin);
    }

    internal static (IGeometryShape Arena, Vector3 Center, float Radius) BuildP7SSmallPlatforms(IEnumerable<(Vector3 Start, Vector3 End)> activeBridges)
    {
        var bridgeContours = activeBridges.Select(b => JeunoClipperHelper.RectSEContour(b.Start, b.End, 4f));
        var poly = ClipperPolygon.Difference([.. P7SCircleContours, .. bridgeContours], [], out var center, out _, out _, out var radius);
        return (poly.ToArenaGeometry(center), center, radius);
    }

    internal static (ClipperPolygon Poly, Vector3 Origin) BuildP7SBridgeWarningAoe(IEnumerable<(Vector3 Start, Vector3 End)> disappearingBridges, Vector3 origin)
    {
        var relBridges = disappearingBridges.Select(b => JeunoClipperHelper.RelRectSEContour(b.Start, b.End, origin, 4f));
        var poly = JeunoClipperHelper.BuildFromRelative(relBridges, P7SRelCircleContours(origin));
        return (poly, origin);
    }

    internal static readonly BozjaDefinition P1SErichthonios = new(
        "P1SErichthonios",
        "零式万魔殿 边境之狱1",
        0x3522u,
        0,
        Center,
        P1SSquareArena,
        [
            new("AetherExplosion", [], BozjaRuleKind.Artillery),
            new("Flails", [], BozjaRuleKind.Artillery),
            new("Intemperance", [26143u, 26144u], BozjaRuleKind.Artillery),
            new("Knockback", [], BozjaRuleKind.Artillery),
            new("Shackles", [], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: 20f,
        Territory: 1003);

    internal static readonly BozjaDefinition P2SHippokampos = new(
        "P2SHippokampos",
        "零式万魔殿 边境之狱2",
        0x359Bu,
        0,
        Center,
        P2SDefaultArena,
        [
            new("SewageDeluge", [], BozjaRuleKind.Artillery),
            new("DoubledImpact", [26674u], BozjaRuleKind.Artillery),
            new("SewageEruption", [26673u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("Cataract", [], BozjaRuleKind.Artillery),
            new("ChannelingFlow", [], BozjaRuleKind.Artillery),
            new("Coherence", [], BozjaRuleKind.Artillery),
            new("Dissociation", [], BozjaRuleKind.Artillery),
            new("KampeosHarma", [], BozjaRuleKind.Artillery),
            new("OminousBubbling", [], BozjaRuleKind.Artillery),
            new("PredatoryAvarice", [], BozjaRuleKind.Artillery),
            new("TaintedFlood", [], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: 22.5f,
        Territory: 1005);

    internal static readonly BozjaDefinition P3SPhoinix = new(
        "P3SPhoinix",
        "零式万魔殿 边境之狱3",
        0x353Fu,
        0,
        Center,
        P3SArena,
        [
            new("HeatOfCondemnation", [], BozjaRuleKind.Artillery),
            new("TrailOfCondemnationAOE", [26365u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(15f, 40f)),
            new("SearingBreeze", [26373u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("LeftCinderwing", [26371u], BozjaRuleKind.Aoe, new FanTemplate(60f, 180f * MathConstants.DegToRad)),
            new("RightCinderwing", [26370u], BozjaRuleKind.Aoe, new FanTemplate(60f, 180f * MathConstants.DegToRad)),
            new("DevouringBrand", [28035u], BozjaRuleKind.Artillery),
            new("Fireplume", [26303u, 26305u, 26311u, 26315u], BozjaRuleKind.Artillery),
            new("FlamesOfAsphodelos", [26354u, 26355u, 26356u], BozjaRuleKind.Artillery),
            new("TwisterVoidzone", [], BozjaRuleKind.Artillery),
            new("BurningTwister", [26362u], BozjaRuleKind.Aoe, new DonutTemplate(7f, 20f)),
            new("DarkTwister", [26361u], BozjaRuleKind.Artillery),
            new("SunBirdLarge", [], BozjaRuleKind.Artillery, EnemyOid: 0x3543u),
            new("SunBirdSmall", [], BozjaRuleKind.Artillery, EnemyOid: 0x3541u),
            new("DarkenedFireAdd", [], BozjaRuleKind.Artillery, EnemyOid: 0x3545u),
            new("Ashplume", [], BozjaRuleKind.Artillery),
            new("SmallBirdDistance", [], BozjaRuleKind.Artillery),
            new("LargeBirdDistance", [], BozjaRuleKind.Artillery),
            new("BirdTether", [], BozjaRuleKind.Artillery),
            new("BrightenedFire", [], BozjaRuleKind.Artillery),
            new("DarkenedFire", [], BozjaRuleKind.Artillery),
            new("FledglingFlight", [26342u], BozjaRuleKind.Artillery),
            new("StormsOfAsphodelos", [], BozjaRuleKind.Artillery),
            new("SunshadowTether", [], BozjaRuleKind.Artillery),
            new("TrailOfCondemnation", [], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: 20f,
        Territory: 1007);

    internal static readonly BozjaDefinition P4S1Hesperos = new(
        "P4S1Hesperos",
        "零式万魔殿 边境之狱4 门神",
        0x35FDu,
        0,
        Center,
        P4S1Arena,
        [
            new("SettingTheScene", [27092u, 27093u, 27094u, 27095u], BozjaRuleKind.Artillery),
            new("PinaxUptime", [], BozjaRuleKind.Artillery),
            new("Pinax", [27092u, 27093u, 27094u, 27095u], BozjaRuleKind.Artillery),
            new("Shift", [27137u, 27142u], BozjaRuleKind.Artillery),
            new("ElementalBelone", [27129u, 27130u, 27131u, 27132u], BozjaRuleKind.Artillery),
            new("VengefulBelone", [], BozjaRuleKind.Artillery),
            new("InversiveChlamys", [], BozjaRuleKind.Artillery),
            new("DirectorsBelone", [], BozjaRuleKind.Artillery),
            new("BeloneCoils", [27102u, 27103u], BozjaRuleKind.Artillery),
            new("ElegantEvisceration", [], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: 20f,
        Territory: 1009);

    internal static readonly BozjaDefinition P4S2Hesperos = new(
        "P4S2Hesperos",
        "零式万魔殿 边境之狱4 本体",
        0x3600u,
        0,
        Center,
        P4S2Arena,
        [
            new("DemigodDouble", [28280u], BozjaRuleKind.Artillery),
            new("HeartStake", [], BozjaRuleKind.Artillery),
            new("NearFarSight", [], BozjaRuleKind.Artillery),
            new("HellsSting", [27168u], BozjaRuleKind.Artillery),
            new("WreathOfThorns1", [], BozjaRuleKind.Artillery),
            new("WreathOfThorns2", [], BozjaRuleKind.Artillery),
            new("WreathOfThorns3", [], BozjaRuleKind.Artillery),
            new("WreathOfThorns4", [], BozjaRuleKind.Artillery),
            new("WreathOfThorns5", [], BozjaRuleKind.Artillery),
            new("CurtainCall", [], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: 20f,
        Territory: 1009);

    internal static readonly BozjaDefinition P5SProtoCarbuncle = new(
        "P5SProtoCarbuncle",
        "零式万魔殿 炼净之狱1",
        0x39EAu,
        0,
        Center,
        P5SArena,
        [
            new("VenomDrops", [30489u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("DoubleRush", [30491u], BozjaRuleKind.Artillery),
            new("DoubleRushReturn", [], BozjaRuleKind.Artillery),
            new("VenomousMass", [30493u], BozjaRuleKind.Artillery),
            new("ToxicCrunch", [], BozjaRuleKind.Artillery),
            new("SonicShatter", [], BozjaRuleKind.Artillery),
            new("DevourBait", [], BozjaRuleKind.Artillery),
            new("RubyGlow1", [], BozjaRuleKind.Artillery),
            new("RubyGlow2", [30491u], BozjaRuleKind.Artillery),
            new("RubyGlow3", [30467u, 30468u, 30469u, 30470u], BozjaRuleKind.Artillery),
            new("RubyGlow4", [], BozjaRuleKind.Artillery),
            new("RubyGlow5", [], BozjaRuleKind.Artillery),
            new("RubyGlow6", [], BozjaRuleKind.Artillery),
            new("VenomSquallSurge", [30487u, 30489u], BozjaRuleKind.Artillery),
            new("VenomTowers", [], BozjaRuleKind.Artillery),
            new("ClawTail", [30478u, 30482u], BozjaRuleKind.Artillery),
            new("StarvingStampede", [31235u], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: 15f,
        Territory: 1082);

    internal static readonly BozjaDefinition P6SHegemone = new(
        "P6SHegemone",
        "零式万魔殿 炼净之狱2",
        0x3A37u,
        0,
        Center,
        P6SArena,
        [
            new("Synergy", [30856u, 30857u, 30858u], BozjaRuleKind.Artillery),
            new("Polyominoid", [], BozjaRuleKind.Artillery),
            new("UnholyDarkness", [30866u], BozjaRuleKind.Artillery),
            new("Exocleaver", [30826u], BozjaRuleKind.Artillery),
            new("PathogenicCells", [], BozjaRuleKind.Artillery),
            new("Agonies", [30829u, 30830u, 31247u, 30832u, 30833u, 30834u], BozjaRuleKind.Artillery),
            new("ChorosIxou", [30853u, 30854u, 31211u, 31212u], BozjaRuleKind.Artillery),
            new("Transmission", [], BozjaRuleKind.Artillery),
            new("DarkDome", [30860u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("DarkAshes", [30862u], BozjaRuleKind.Artillery),
            new("AetheronecrosisPredation", [], BozjaRuleKind.Artillery),
            new("PteraIxou", [], BozjaRuleKind.Artillery),
            new("PteraIxouSpreadStack", [30847u, 30848u], BozjaRuleKind.Artillery),
            new("DarkSphere", [30864u], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: 20f,
        Territory: 1084);

    internal static readonly BozjaDefinition P7SAgdistis = new(
        "P7SAgdistis",
        "零式万魔殿 炼净之狱3",
        0x3A2Du,
        0,
        P7SDefaultCenter,
        P7SDefaultArena,
        [
            new("Border", [], BozjaRuleKind.Artillery),
            new("DispersedCondensedAero", [30773u, 30774u], BozjaRuleKind.Artillery),
            new("BladesOfAttis", [30767u], BozjaRuleKind.Artillery),
            new("HemitheosHoly", [30779u], BozjaRuleKind.Artillery),
            new("BoughOfAttisBack", [30759u], BozjaRuleKind.Aoe, new CircleTemplate(25f)),
            new("BoughOfAttisFront", [30754u], BozjaRuleKind.Aoe, new CircleTemplate(19f)),
            new("BoughOfAttisSide", [30757u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(25f, 50f)),
            new("WindsHoly", [], BozjaRuleKind.Artillery),
            new("HemitheosAeroKnockback1", [31243u], BozjaRuleKind.Artillery),
            new("HemitheosAeroKnockback2", [30772u], BozjaRuleKind.Artillery),
            new("HemitheosHolySpread", [30770u], BozjaRuleKind.Artillery),
            new("HemitheosTornado", [30751u], BozjaRuleKind.Aoe, new CircleTemplate(25f)),
            new("HemitheosGlareMine", [30752u], BozjaRuleKind.Aoe, new DonutTemplate(5f, 30f)),
            new("ForbiddenFruit1", [30738u, 30741u, 30745u], BozjaRuleKind.Artillery),
            new("ForbiddenFruit2", [30738u, 30741u, 30745u], BozjaRuleKind.Artillery),
            new("ForbiddenFruit3", [30738u, 30741u, 30745u], BozjaRuleKind.Artillery),
            new("ForbiddenFruit4", [30738u, 30741u, 30745u], BozjaRuleKind.Artillery),
            new("ForbiddenFruit5", [30738u, 30741u, 30745u], BozjaRuleKind.Artillery),
            new("ForbiddenFruit6", [30738u, 30741u, 30745u], BozjaRuleKind.Artillery),
            new("ForbiddenFruit7", [30738u, 30741u, 30745u], BozjaRuleKind.Artillery),
            new("ForbiddenFruit8", [30738u, 30741u, 30745u], BozjaRuleKind.Artillery),
            new("ForbiddenFruit9", [30738u, 30741u, 30745u], BozjaRuleKind.Artillery),
            new("ForbiddenFruit10", [30738u, 30741u, 30745u], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: P7SDefaultRadius,
        Territory: 1086);

    internal static readonly BozjaDefinition P8S1Hephaistos = new(
        "P8S1Hephaistos",
        "零式万魔殿 炼净之狱4 门神",
        0x3AC9u,
        0,
        Center,
        P8S1Arena,
        [
            new("VolcanicTorches", [31015u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 10f)),
            new("AbyssalFires", [31060u], BozjaRuleKind.Aoe, new CircleTemplate(15f)),
            new("SunforgeCenterHint", [30992u], BozjaRuleKind.Artillery),
            new("SunforgeSidesHint", [30993u], BozjaRuleKind.Artillery),
            new("SunforgeCenter", [30994u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(28f, 42f)),
            new("SunforgeSides", [30995u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(42f, 14f)),
            new("SunforgeCenterIntermission", [31058u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(14f, 42f)),
            new("SunforgeSidesIntermission", [31059u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(84f, 14f)),
            new("TetraOctaFlareImmediate", [31005u, 31006u], BozjaRuleKind.Artillery),
            new("TetraOctaFlareConceptual", [30996u, 30997u], BozjaRuleKind.Artillery),
            new("ManifoldFlames", [], BozjaRuleKind.Artillery),
            new("NestOfFlamevipersBaited", [], BozjaRuleKind.Artillery),
            new("NestOfFlamevipersEveryone", [31007u], BozjaRuleKind.Artillery),
            new("CthonicVent", [31011u, 31012u, 31013u], BozjaRuleKind.Artillery),
            new("Flameviper", [31045u], BozjaRuleKind.Artillery),
            new("Footprint", [], BozjaRuleKind.Artillery),
            new("RearingRampageSecond", [], BozjaRuleKind.Artillery),
            new("RearingRampageLast", [], BozjaRuleKind.Artillery),
            new("UpliftStompDead", [], BozjaRuleKind.Artillery),
            new("SnakingKick", [], BozjaRuleKind.Artillery),
            new("Snake1", [31019u], BozjaRuleKind.Artillery),
            new("Gorgospit", [31026u], BozjaRuleKind.Artillery),
            new("Snake2", [31019u], BozjaRuleKind.Artillery),
            new("QuadrupedalImpact", [31236u], BozjaRuleKind.Artillery),
            new("QuadrupedalCrush", [31237u], BozjaRuleKind.Artillery),
            new("CentaurTetraflare", [30998u], BozjaRuleKind.Artillery),
            new("CentaurDiflare", [30999u], BozjaRuleKind.Artillery),
            new("BlazingFootfalls", [31035u, 31036u, 31037u, 31038u, 28934u, 28935u], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: 20f,
        Territory: 1088);

    internal static readonly BozjaDefinition P8S2Hephaistos = new(
        "P8S2Hephaistos",
        "零式万魔殿 炼净之狱4 本体",
        0x3AE5u,
        0,
        Center,
        P8S2Arena,
        [
            new("TyrantsFlare", [31370u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("LimitlessDesolationTyrantsFlare", [31368u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
            new("AshingBlaze", [31191u, 31192u], BozjaRuleKind.Artillery),
            new("TyrantsUnholyDarkness", [], BozjaRuleKind.Artillery),
            new("NaturalAlignment", [], BozjaRuleKind.Artillery),
            new("EndOfDays", [31371u], BozjaRuleKind.Artillery),
            new("HighConcept1", [], BozjaRuleKind.Artillery),
            new("HighConcept2", [], BozjaRuleKind.Artillery),
            new("EndOfDaysTethered", [], BozjaRuleKind.Artillery),
            new("LimitlessDesolation", [], BozjaRuleKind.Artillery),
            new("EgoDeath", [], BozjaRuleKind.Artillery),
            new("Dominion", [31196u], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: 20f,
        Territory: 1088);

    internal static readonly BozjaDefinition P9SKokytos = new(
        "P9SKokytos",
        "零式万魔殿 荒天之狱1",
        0x3ED7u,
        0,
        Center,
        P9SDefaultArenaData.Arena,
        [
            new("ArenaChanges", [], BozjaRuleKind.Artillery),
            new("GluttonysAugur", [], BozjaRuleKind.Artillery),
            new("SoulSurge", [], BozjaRuleKind.Artillery),
            new("BeastlyFury", [], BozjaRuleKind.Artillery),
            new("DualityOfDeath", [], BozjaRuleKind.Artillery),
            new("DualspellFire", [33108u, 33156u], BozjaRuleKind.Artillery),
            new("DualspellLightning", [33109u, 33157u], BozjaRuleKind.Artillery),
            new("DualspellIce", [], BozjaRuleKind.Artillery),
            new("Uplift", [33118u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(16f, 4f)),
            new("ArchaicRockbreakerCenter", [33119u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("ArchaicRockbreakerShockwave", [], BozjaRuleKind.Artillery),
            new("ArchaicRockbreakerPairs", [], BozjaRuleKind.Artillery),
            new("ArchaicRockbreakerLine", [33121u], BozjaRuleKind.Artillery),
            new("ArchaicRockbreakerCombination", [33127u, 33128u, 33129u, 33130u], BozjaRuleKind.Artillery),
            new("ArchaicDemolish", [33133u], BozjaRuleKind.Artillery),
            new("LevinstrikeSummoningIcemeld", [], BozjaRuleKind.Artillery),
            new("LevinstrikeSummoningFiremeld", [], BozjaRuleKind.Artillery),
            new("LevinstrikeSummoningShock", [], BozjaRuleKind.Artillery),
            new("Charibdys", [33137u], BozjaRuleKind.Artillery),
            new("Comet", [], BozjaRuleKind.Artillery),
            new("CometImpact", [33139u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("CometBurst", [33140u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("BeastlyBile", [], BozjaRuleKind.Artillery),
            new("Thunderbolt", [], BozjaRuleKind.Artillery),
            new("EclipticMeteor", [33160u], BozjaRuleKind.Artillery),
            new("ChimericSuccession", [34702u, 34703u], BozjaRuleKind.Artillery),
            new("SwingingKickFront", [34709u], BozjaRuleKind.Aoe, new FanTemplate(40f, 180f * MathConstants.DegToRad)),
            new("SwingingKickRear", [34710u], BozjaRuleKind.Aoe, new FanTemplate(40f, 180f * MathConstants.DegToRad)),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: P9SDefaultArenaData.Radius,
        Territory: 1148);

    internal static readonly BozjaDefinition P10SPandaemonium = new(
        "P10SPandaemonium",
        "零式万魔殿 荒天之狱2",
        0x3F1Du,
        0,
        P10SCenter,
        P10SDefaultArenaData.Arena,
        [
            new("Border", [], BozjaRuleKind.Artillery),
            new("SoulGrasp", [], BozjaRuleKind.Artillery),
            new("DividingWings", [], BozjaRuleKind.Artillery),
            new("SteelWebStack", [], BozjaRuleKind.Artillery),
            new("SteelWebTethers", [], BozjaRuleKind.Artillery),
            new("EntanglingWebAOE", [33406u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("EntanglingWebHints", [33406u], BozjaRuleKind.Artillery),
            new("Silkspit", [], BozjaRuleKind.Artillery),
            new("DaemoniacBonds", [], BozjaRuleKind.Artillery),
            new("PandaemonsHoly", [33446u], BozjaRuleKind.Aoe, new CircleTemplate(36f)),
            new("CirclesOfPandaemonium", [33447u], BozjaRuleKind.Aoe, new DonutTemplate(12f, 40f)),
            new("PandaemoniacPillars", [33410u], BozjaRuleKind.Artillery),
            new("Imprisonment", [33413u], BozjaRuleKind.Aoe, new CircleTemplate(4f)),
            new("Cannonspawn", [33415u], BozjaRuleKind.Aoe, new DonutTemplate(3f, 8f)),
            new("WickedStep", [33434u, 33435u], BozjaRuleKind.Artillery),
            new("PandaemoniacRay", [33418u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(50f, 30f)),
            new("JadePassage", [], BozjaRuleKind.Artillery),
            new("Touchdown", [33422u], BozjaRuleKind.Aoe, new CircleTemplate(20f)),
            new("Turrets", [], BozjaRuleKind.Artillery),
            new("PealOfDamnation", [34736u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(7f, 50f)),
            new("PandaemoniacMeltdown", [], BozjaRuleKind.Artillery),
            new("HarrowingHell", [], BozjaRuleKind.Artillery),
            new("PartedPlumes", [33429u], BozjaRuleKind.Artillery),
            new("PartedPlumesVoidzone", [], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: P10SRadius,
        Territory: 1150);

    internal static readonly BozjaDefinition P11SThemis = new(
        "P11SThemis",
        "零式万魔殿 荒天之狱3",
        0x3EF2u,
        0,
        Center,
        P11SArena,
        [
            new("Dike", [33327u], BozjaRuleKind.Artillery),
            new("Styx", [33303u], BozjaRuleKind.Artillery),
            new("JuryOverrulingProtean", [], BozjaRuleKind.Artillery),
            new("IllusoryGlare", [33258u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("IllusoryGloom", [33259u], BozjaRuleKind.Aoe, new DonutTemplate(2f, 9f)),
            new("InevitableLawSentence", [33260u, 33261u, 34739u, 34740u, 34696u, 34697u], BozjaRuleKind.Artillery),
            new("UpheldOverruling", [34771u, 34772u, 34768u, 34769u], BozjaRuleKind.Artillery),
            new("LightburstBoss", [33270u], BozjaRuleKind.Aoe, new CircleTemplate(13f)),
            new("DarkPerimeterBoss", [33271u], BozjaRuleKind.Aoe, new DonutTemplate(8f, 50f)),
            new("LightburstClone", [33316u], BozjaRuleKind.Aoe, new CircleTemplate(13f)),
            new("DarkPerimeterClone", [33317u], BozjaRuleKind.Aoe, new DonutTemplate(8f, 50f)),
            new("DivisiveOverruling", [33262u, 33308u, 34741u, 33264u, 33310u, 34743u, 33265u, 33311u, 34744u, 33263u, 33309u, 34742u], BozjaRuleKind.Artillery),
            new("ArcaneRevelation", [33293u, 33294u, 33295u, 33296u, 33297u, 33298u], BozjaRuleKind.Artillery),
            new("DismissalOverruling", [34694u, 34695u], BozjaRuleKind.Artillery),
            new("InnerLight", [34696u], BozjaRuleKind.Aoe, new CircleTemplate(13f)),
            new("OuterDark", [34697u], BozjaRuleKind.Aoe, new DonutTemplate(8f, 50f)),
            new("Lightstream", [], BozjaRuleKind.Artillery),
            new("DarkAndLight", [], BozjaRuleKind.Artillery),
            new("DarkCurrent", [], BozjaRuleKind.Artillery),
            new("BlindingLight", [33322u], BozjaRuleKind.Artillery),
            new("HeartOfJudgment", [], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: 20f,
        Territory: 1152);

    // P12S1 Athena / P12S2 Pallas Athena
    internal static readonly Vector3 P12S2DefaultCenter = new(100f, 0f, 95f);
    internal static readonly IGeometryShape P12S2DefaultArena = new RectangleGeometry(P12S2DefaultCenter, 0f, 40f, 30f);
    internal static readonly Vector3 P12S2SmallCenter = new(100f, 0f, 90f);
    internal static readonly IGeometryShape P12S2SmallArena = new CircleGeometry(P12S2SmallCenter, 7f);

    internal static readonly BozjaDefinition P12S1Athena = new(
        "P12S1Athena",
        "雅典娜",
        0x3F2Bu,
        0,
        Center,
        P1SSquareArena,
        [
            new("Glaukopis", [33532u], BozjaRuleKind.Artillery),
            new("WhiteFlame", [], BozjaRuleKind.Artillery),
            new("TrinityOfSouls", [33505u, 33506u, 33511u, 33512u], BozjaRuleKind.Artillery),
            new("EngravementOfSoulsTethers", [], BozjaRuleKind.Artillery),
            new("EngravementOfSouls1Spread", [], BozjaRuleKind.Artillery),
            new("EngravementOfSoulsTowers", [33550u, 33551u], BozjaRuleKind.Artillery),
            new("RayOfLight", [33518u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 60f)),
            new("SuperchainTheory1", [], BozjaRuleKind.Artillery),
            new("EngravementOfSouls2Lines", [], BozjaRuleKind.Artillery),
            new("EngrameventOfSouls2Spread", [], BozjaRuleKind.Artillery),
            new("Dialogos", [33534u, 33535u], BozjaRuleKind.Artillery),
            new("EngravementOfSouls3Hints", [], BozjaRuleKind.Artillery),
            new("UnnaturalEnchainment", [], BozjaRuleKind.Artillery),
            new("EngravementOfSouls3Shock", [33554u], BozjaRuleKind.Artillery),
            new("EngravementOfSouls3Spread", [], BozjaRuleKind.Artillery),
            new("TheosCrossSaltire", [33546u, 33547u], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40f, 3f)),
            new("UltimaBlade", [], BozjaRuleKind.Artillery),
            new("Palladion", [], BozjaRuleKind.Artillery),
            new("PalladionArena", [], BozjaRuleKind.Artillery),
            new("PalladionShockwave", [], BozjaRuleKind.Artillery),
            new("PalladionStack", [], BozjaRuleKind.Artillery),
            new("PalladionVoidzone", [], BozjaRuleKind.Artillery),
            new("PalladionClearCut", [], BozjaRuleKind.Artillery),
            new("PalladionWhiteFlame", [], BozjaRuleKind.Artillery),
            new("PalladionDestroyPlatforms", [], BozjaRuleKind.Artillery),
            new("SuperchainTheory2A", [], BozjaRuleKind.Artillery),
            new("SuperchainTheory2B", [], BozjaRuleKind.Artillery),
            new("Parthenos", [33539u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(16f, 120f)),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: 20f,
        Territory: 1154);

    internal static readonly BozjaDefinition P12S2PallasAthena = new(
        "P12S2PallasAthena",
        "帕拉斯雅典娜",
        0x3F35u,
        0,
        P12S2DefaultCenter,
        P12S2DefaultArena,
        [
            new("PalladianGrasp", [33562u], BozjaRuleKind.Artillery),
            new("CrushHelm", [], BozjaRuleKind.Artillery),
            new("Gaiaochos", [33613u], BozjaRuleKind.Aoe, new DonutTemplate(7f, 30f)),
            new("MissingLink", [], BozjaRuleKind.Artillery),
            new("UltimaRay", [33584u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6f, 20f)),
            new("DemiParhelion", [33576u], BozjaRuleKind.Aoe, new CircleTemplate(2f)),
            new("Geocentrism", [33577u, 33578u, 33579u], BozjaRuleKind.Artillery),
            new("DivineExcoriation", [], BozjaRuleKind.Artillery),
            new("GaiaochosEnd", [], BozjaRuleKind.Artillery),
            new("UltimaBlow", [], BozjaRuleKind.Artillery),
            new("ClassicalConcepts1", [], BozjaRuleKind.Artillery),
            new("ClassicalConcepts2", [], BozjaRuleKind.Artillery),
            new("Implode", [33587u], BozjaRuleKind.Aoe, new CircleTemplate(4f)),
            new("PalladianRayBait", [], BozjaRuleKind.Artillery),
            new("PalladianRayAOE", [], BozjaRuleKind.Artillery),
            new("CaloricTheory1Part1", [33597u], BozjaRuleKind.Artillery),
            new("CaloricTheory1Part2", [], BozjaRuleKind.Artillery),
            new("CaloricTheory1Part3", [], BozjaRuleKind.Artillery),
            new("CaloricTheory2Part1", [34706u, 33598u], BozjaRuleKind.Artillery),
            new("CaloricTheory2Part2", [], BozjaRuleKind.Artillery),
            new("EntropicExcess", [33596u], BozjaRuleKind.Aoe, new CircleTemplate(7f)),
            new("EkpyrosisProximityH", [34435u], BozjaRuleKind.Aoe, new CircleTemplate(19f)),
            new("EkpyrosisProximityV", [33569u], BozjaRuleKind.Aoe, new CircleTemplate(19f)),
            new("EkpyrosisExaflare", [33567u], BozjaRuleKind.Artillery),
            new("EkpyrosisSpread", [], BozjaRuleKind.Artillery),
            new("Pangenesis", [33603u, 33604u], BozjaRuleKind.Artillery),
            new("FactorIn", [], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity,
        SampleRadius: 20f,
        Territory: 1154);

    internal static readonly BozjaDefinition[] Definitions =
        [P1SErichthonios, P2SHippokampos, P3SPhoinix, P4S1Hesperos, P4S2Hesperos, P5SProtoCarbuncle, P6SHegemone, P7SAgdistis, P8S1Hephaistos, P8S2Hephaistos, P9SKokytos, P10SPandaemonium, P11SThemis, P12S1Athena, P12S2PallasAthena];

    internal static float ExtraCastTime(uint actionId) => actionId switch
    {
        33417u or 33419u or 34768u or 34769u or 34771u or 34772u => 0.2f,
        >= 26102u and <= 26107u or >= 26114u and <= 26119u or 30482u or 30851u or 30849u or 30744u or 33306u or 33307u or 34692u or 34693u => 0.5f,
        31032u or 33400u or 33437u or 33439u => 0.6f,
        30855u => 0.7f,
        30758u or 31236u or 31237u or 33423u => 0.8f,
        30992u or 30993u or 33133u or 33136u or 33138u or 33145u or 33421u => 1.0f,
        33433u => 1.1f,
        30753u or 33408u => 1.2f,
        33260u or 33261u or 34739u or 34740u => 1.9f,
        33141u => 2.0f,
        33571u => 2.6f,
        33254u or 33255u => 2.8f,
        31148u => 4.3f,
        _ => 0f,
    };
}
