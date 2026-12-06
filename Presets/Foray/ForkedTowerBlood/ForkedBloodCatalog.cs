using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ForkedBloodCatalog
{

    // FTB1 Demon Tablet (Center = (700, 0, 379))
    internal static readonly Vector3 Ftb1Center = new(700f, 0f, 379f);
    internal static readonly ClipperPolygon Ftb1DefaultPoly;
    internal static readonly ClipperPolygon Ftb1RotationPoly;
    internal static readonly Vector3 Ftb1DefaultCenter;
    internal static readonly float Ftb1DefaultRadius;
    internal static readonly Vector3 Ftb1RotationCenter;
    internal static readonly float Ftb1RotationRadius;
    internal static readonly IGeometryShape Ftb1DefaultArena;
    internal static readonly IGeometryShape Ftb1RotationArena;
    internal static readonly IGeometryShape Ftb1CompleteArena = new RectangleGeometry(Ftb1Center, 0f, 30f, 66f);

    // FTB2 Dead Stars (Center = (-800, 0, 360))
    internal static readonly Vector3 Ftb2Center = new(-800f, 0f, 360f);
    internal static readonly Vector3 Ftb2QuantizedCenter = Quantize(Ftb2Center);
    internal static readonly Vector3 Ftb2StartCenter;
    internal static readonly float Ftb2StartRadius;
    internal static readonly float Ftb2FistFightRadius;
    internal static readonly IGeometryShape Ftb2StartingArena;
    internal static readonly IGeometryShape Ftb2DefaultArena = new CircleGeometry(Ftb2QuantizedCenter, 30f);
    internal static readonly IGeometryShape Ftb2FistFightArena;

    // FTB3 Marble Dragon (Center = (-337, 0, 157))
    internal static readonly Vector3 Ftb3Center = new(-337f, 0f, 157f);
    internal static readonly Vector3 Ftb3QuantizedCenter = Quantize(Ftb3Center);
    internal static readonly Vector3 Ftb3StartCenter;
    internal static readonly float Ftb3StartRadius;
    internal static readonly IGeometryShape Ftb3StartingArena;
    internal static readonly IGeometryShape Ftb3DefaultArena = new CircleGeometry(Ftb3QuantizedCenter, 30f);

    // FTB4 Magitaur (Raw Center = (700, 0, -674))
    internal static readonly Vector3 Ftb4RawCenter = new(700f, 0f, -674f);
    internal static readonly Vector3 Ftb4Center;
    internal static readonly float Ftb4Radius;
    internal static readonly ClipperPolygon Ftb4ArenaPoly;
    internal static readonly IGeometryShape Ftb4Arena;
    internal static readonly Vector3[] Ftb4SquarePositions =
    [
        new(700f, 0f, -659.504f),
        new(712.554f, 0f, -681.248f),
        new(687.443f, 0f, -681.25f),
    ];
    internal static readonly float[] Ftb4SquareAnglesRad = [-45f * MathConstants.DegToRad, -15f * MathConstants.DegToRad, 105f * MathConstants.DegToRad];
    internal static readonly Vector2[] Ftb4SquareDirs =
    [
        new(MathF.Sin(-45f * MathConstants.DegToRad), MathF.Cos(-45f * MathConstants.DegToRad)),
        new(MathF.Sin(-15f * MathConstants.DegToRad), MathF.Cos(-15f * MathConstants.DegToRad)),
        new(MathF.Sin(105f * MathConstants.DegToRad), MathF.Cos(105f * MathConstants.DegToRad)),
    ];
    internal static readonly JeunoClipperPolygonTemplate Ftb4CircleMinusSquares;
    internal static readonly JeunoClipperPolygonTemplate Ftb4BigSpreadHint;
    internal static readonly JeunoClipperPolygonTemplate Ftb4CircleMinusSquaresSpread;
    internal static readonly JeunoClipperPolygonTemplate[] Ftb4StackInsideSquare;
    internal static readonly JeunoClipperPolygonTemplate[] Ftb4StackOutsideSquare;

    // BA4 Proto Ozma (Center = (-17.043, 0, 29.01))
    internal static readonly Vector3 Ba4RawCenter = new(-17.043f, 0f, 29.01f);
    internal static readonly Vector3 Ba4Center;
    internal static readonly float Ba4Radius;
    internal static readonly ClipperPolygon Ba4ArenaPoly;
    internal static readonly IGeometryShape Ba4Arena;
    internal static readonly Vector2[] Ba4Directions =
    [
        new(0f, 1f),
        new(MathF.Sin(120f * MathConstants.DegToRad), MathF.Cos(120f * MathConstants.DegToRad)),
        new(MathF.Sin(-120f * MathConstants.DegToRad), MathF.Cos(-120f * MathConstants.DegToRad)),
    ];

    private static Vector3 Quantize(Vector3 pos)
    {
        const float gridSize = 2000f / 65535f;
        const float gridSizeInv = 1f / gridSize;
        return new(((int)MathF.Round(pos.X * gridSizeInv) - 0.5f) * gridSize, 0f, ((int)MathF.Round(pos.Z * gridSizeInv) - 0.5f) * gridSize);
    }

    internal static readonly BozjaDefinition Ftb1DemonTablet;
    internal static readonly BozjaDefinition Ftb2DeadStars;
    internal static readonly BozjaDefinition Ftb3MarbleDragon;
    internal static readonly BozjaDefinition Ftb4Magitaur;
    internal static readonly BozjaDefinition Ba4ProtoOzma;
    internal static readonly BozjaDefinition[] Definitions;

    static ForkedBloodCatalog()
    {
        Ftb1DefaultPoly = ClipperPolygon.Difference(
            [JeunoClipperHelper.RectContour(Ftb1Center, 15f, 33f)],
            [JeunoClipperHelper.RectContour(Ftb1Center, 15f, 3.5f)],
            out Ftb1DefaultCenter, out _, out _, out Ftb1DefaultRadius);
        Ftb1DefaultArena = Ftb1DefaultPoly.ToArenaGeometry(Ftb1DefaultCenter);

        var ftb1RotRaw = ClipperPolygon.Difference(
            [JeunoClipperHelper.RectContour(Ftb1Center, 15.5f, 33.5f)],
            [JeunoClipperHelper.RotatedRectContour(Ftb1Center, 15f, 3f, -89.98f * MathConstants.DegToRad)],
            out _, out _, out _, out _);
        Ftb1RotationPoly = ftb1RotRaw.Offset(-0.5f, JoinType.Round);
        Ftb1RotationCenter = Ftb1Center;
        Ftb1RotationRadius = Ftb1DefaultRadius;
        Ftb1RotationArena = Ftb1RotationPoly.ToArenaGeometry(Ftb1RotationCenter);

        const float invCosPi48 = 1.0021457f; // CosPI.Pi48th = 1 / Cos(PI / 48)
        var ftb2StartPoly = ClipperPolygon.Difference(
            [JeunoClipperHelper.PolygonContour(Ftb2Center, 39.5f * invCosPi48, 48)],
            [
                JeunoClipperHelper.RectContour(new(-800f, 0f, 400f), 7.5f, 1.25f),
                JeunoClipperHelper.RectContour(new(-800f, 0f, 320f), 7.5f, 1.25f),
            ],
            out Ftb2StartCenter, out _, out _, out Ftb2StartRadius);
        Ftb2StartingArena = ftb2StartPoly.ToArenaGeometry(Ftb2StartCenter);

        var ftb2FistPoly = ClipperPolygon.Difference(
            [JeunoClipperHelper.PolygonContour(Ftb2QuantizedCenter, 30f, 64)],
            [JeunoClipperHelper.PolygonContour(Ftb2QuantizedCenter, 12f, 64)],
            out _, out _, out _, out Ftb2FistFightRadius);
        Ftb2FistFightArena = ftb2FistPoly.ToArenaGeometry(Ftb2QuantizedCenter);

        var ftb3StartPoly = ClipperPolygon.Difference(
            [JeunoClipperHelper.PolygonContour(Ftb3Center, 39.5f, 48)],
            [
                JeunoClipperHelper.RectContour(new(-337f, 0f, 116.853f), 11f, 1.25f),
                JeunoClipperHelper.RectContour(new(-337f, 0f, 197.413f), 11f, 1.25f),
            ],
            out Ftb3StartCenter, out _, out _, out Ftb3StartRadius);
        Ftb3StartingArena = ftb3StartPoly.ToArenaGeometry(Ftb3StartCenter);

        Ftb4ArenaPoly = ClipperPolygon.Difference(
            [JeunoClipperHelper.PolygonContour(Ftb4RawCenter, 31.5f, 90)],
            [
                JeunoClipperHelper.RectContour(new(700f, 0f, -705.916f), 7.5f, 1.25f),
                JeunoClipperHelper.RectContour(new(700f, 0f, -641.5f), 7.5f, 1.25f),
            ],
            out Ftb4Center, out _, out _, out Ftb4Radius);
        Ftb4Arena = Ftb4ArenaPoly.ToArenaGeometry(Ftb4Center);

        var ftb4BaseRel = JeunoClipperHelper.RelRotatedRectContour(Ftb4RawCenter, Ftb4Center, 31.5f, 31.5f, 0f);
        Vector2[][] ftb4Squares10Rel =
        [
            JeunoClipperHelper.RelRotatedSquareContour(Ftb4SquarePositions[0], Ftb4Center, 10f, Ftb4SquareAnglesRad[0]),
            JeunoClipperHelper.RelRotatedSquareContour(Ftb4SquarePositions[1], Ftb4Center, 10f, Ftb4SquareAnglesRad[1]),
            JeunoClipperHelper.RelRotatedSquareContour(Ftb4SquarePositions[2], Ftb4Center, 10f, Ftb4SquareAnglesRad[2]),
        ];
        Vector2[][] ftb4Squares10Raw =
        [
            JeunoClipperHelper.RelRotatedSquareContour(Ftb4SquarePositions[0], Ftb4RawCenter, 10f, Ftb4SquareAnglesRad[0]),
            JeunoClipperHelper.RelRotatedSquareContour(Ftb4SquarePositions[1], Ftb4RawCenter, 10f, Ftb4SquareAnglesRad[1]),
            JeunoClipperHelper.RelRotatedSquareContour(Ftb4SquarePositions[2], Ftb4RawCenter, 10f, Ftb4SquareAnglesRad[2]),
        ];
        Vector2[][] ftb4Squares5Rel =
        [
            JeunoClipperHelper.RelRotatedSquareContour(Ftb4SquarePositions[0], Ftb4Center, 5f, Ftb4SquareAnglesRad[0]),
            JeunoClipperHelper.RelRotatedSquareContour(Ftb4SquarePositions[1], Ftb4Center, 5f, Ftb4SquareAnglesRad[1]),
            JeunoClipperHelper.RelRotatedSquareContour(Ftb4SquarePositions[2], Ftb4Center, 5f, Ftb4SquareAnglesRad[2]),
        ];
        Ftb4CircleMinusSquares = new(JeunoClipperHelper.BuildFromRelative([ftb4BaseRel], ftb4Squares10Rel), Ftb4Center);
        Ftb4BigSpreadHint = new(JeunoClipperHelper.BuildFromRelative(ftb4Squares10Raw).Offset(11f, JoinType.Round), Ftb4Center);
        Ftb4CircleMinusSquaresSpread = new(JeunoClipperHelper.BuildFromRelative([ftb4BaseRel], ftb4Squares5Rel), Ftb4Center);
        Ftb4StackInsideSquare =
        [
            new(JeunoClipperHelper.BuildFromRelative([ftb4BaseRel], [JeunoClipperHelper.RelRotatedSquareContour(Ftb4SquarePositions[0], Ftb4Center, 4f, Ftb4SquareAnglesRad[0])]), Ftb4Center),
            new(JeunoClipperHelper.BuildFromRelative([ftb4BaseRel], [JeunoClipperHelper.RelRotatedSquareContour(Ftb4SquarePositions[1], Ftb4Center, 4f, Ftb4SquareAnglesRad[1])]), Ftb4Center),
            new(JeunoClipperHelper.BuildFromRelative([ftb4BaseRel], [JeunoClipperHelper.RelRotatedSquareContour(Ftb4SquarePositions[2], Ftb4Center, 4f, Ftb4SquareAnglesRad[2])]), Ftb4Center),
        ];
        Ftb4StackOutsideSquare =
        [
            new(JeunoClipperHelper.BuildFromRelative([ftb4Squares10Raw[1], ftb4Squares10Raw[2]]).Offset(6f, JoinType.Round), Ftb4Center),
            new(JeunoClipperHelper.BuildFromRelative([ftb4Squares10Raw[0], ftb4Squares10Raw[2]]).Offset(6f, JoinType.Round), Ftb4Center),
            new(JeunoClipperHelper.BuildFromRelative([ftb4Squares10Raw[0], ftb4Squares10Raw[1]]).Offset(6f, JoinType.Round), Ftb4Center),
        ];

        Vector2[] ba4BaseVerts =
        [
            new(-41.461f, 23.856f), new(-35.261f, 25.114f), new(-35.017f, 24.387f), new(-30.37f, 27.089f), new(-25.37f, 18.429f),
            new(-30.154f, 15.639f), new(-26.262f, 12.808f), new(-22.582f, 11.188f), new(-18.653f, 10.418f), new(-15.122f, 10.418f),
            new(-11.165f, 11.273f), new(-7.626f, 12.893f), new(-4.56f, 15.181f), new(-0.37f, 10.44f), new(-4.53f, 7.37f),
            new(-9.464f, 5.228f), new(-14.389f, 4.157f), new(-19.697f, 4.157f), new(-24.572f, 5.177f), new(-29.522f, 7.32f),
            new(-33.85f, 10.507f), new(-35.698f, 12.464f), new(-46.154f, 6.429f), new(-51.154f, 15.089f), new(-40.595f, 21.181f),
        ];
        static Vector2[] RotateBa4Verts(Vector2[] src, Vector3 center, float deg)
        {
            var (s, c) = ((float, float))Math.SinCos(deg * MathConstants.DegToRad);
            var dst = new Vector2[src.Length];
            for (var i = 0; i < src.Length; ++i)
            {
                var dx = src[i].X - center.X;
                var dz = src[i].Y - center.Z;
                dst[i] = new(center.X + c * dx - s * dz, center.Z + s * dx + c * dz);
            }
            return dst;
        }
        Ba4Center = new(-17.04288864f, 0f, 34.83424759f);
        Ba4Radius = 34.11111069f;
        Ba4ArenaPoly = JeunoClipperHelper.BuildRelative(
            Ba4Center,
            [ba4BaseVerts, RotateBa4Verts(ba4BaseVerts, Ba4RawCenter, 120f), RotateBa4Verts(ba4BaseVerts, Ba4RawCenter, 240f)]);
        Ba4Arena = Ba4ArenaPoly.ToArenaGeometry(Ba4Center);

        Ftb1DemonTablet = new(
            "FTB1DemonTablet",
            "恶魔板",
            0x470Au,
            0,
            Ftb1DefaultCenter,
            Ftb1DefaultArena,
            [
                new("ArenaChanges", [], BozjaRuleKind.Artillery),
                new("DemonicDarkII", [41734u, 41903u], BozjaRuleKind.Artillery),
                new("OccultChisel", [41736u], BozjaRuleKind.Artillery),
                new("RotationBig", [41731u], BozjaRuleKind.Aoe, new FanTemplate(37f, 90f * MathConstants.DegToRad)),
                new("RotationSmall", [41732u, 41733u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(3f, 33f), GroupedFinish: true),
                new("LacunateStream", [41729u, 41730u, 41726u], BozjaRuleKind.Artillery),
                new("RayOfIgnorance", [41717u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30f, 30f)),
                new("LandingSmall", [41812u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30f, 6f)),
                new("LandingMedium", [43293u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30f, 15f)),
                new("LandingCircle", [41709u], BozjaRuleKind.Aoe, new CircleTemplate(18f)),
                new("LandingKnockback", [43794u], BozjaRuleKind.Artillery),
                new("DemonographTowers", [41720u], BozjaRuleKind.Artillery),
                new("GravityTowers", [41711u, 41713u, 41707u], BozjaRuleKind.Artillery),
                new("EraseGravity", [41707u], BozjaRuleKind.Artillery),
                new("PortentousCometeorBait", [41702u], BozjaRuleKind.Artillery),
                new("PortentousCometeor", [41702u], BozjaRuleKind.Aoe, new CircleTemplate(43f)),
                new("PortentousComet", [41703u, 41704u], BozjaRuleKind.Artillery),
                new("PortentousCometKnockback", [41703u, 41704u], BozjaRuleKind.Artillery),
                new("Summon", [41741u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30f, 36f)),
                new("SummonedDemons", [], BozjaRuleKind.Artillery),
                new("DarkDefenses", [], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: Ftb1DefaultRadius,
            Territory: 1252);

        Ftb2DeadStars = new(
            "FTB2DeadStars",
            "星头三兄弟",
            0x4786u,
            0,
            Ftb2StartCenter,
            Ftb2StartingArena,
            [
                new("ArenaChange", [42490u], BozjaRuleKind.Artillery),
                new("DecisiveBattleStatus", [], BozjaRuleKind.Artillery),
                new("DecisiveBattleAOEs", [42490u, 42491u, 42492u], BozjaRuleKind.Artillery),
                new("SliceNDice", [42498u], BozjaRuleKind.Artillery),
                new("NoisomeNuisanceIceboundBuffoonBlazingBelligerent", [42551u, 42550u, 42549u], BozjaRuleKind.Aoe, new CircleTemplate(6f), GroupedFinish: true),
                new("PrimordialChaosRaidwide", [42457u, 42460u], BozjaRuleKind.Artillery),
                new("PrimordialChaos", [42463u, 42464u, 42467u, 42468u], BozjaRuleKind.Artillery),
                new("NoxiousNova", [42469u, 42470u], BozjaRuleKind.Artillery),
                new("VengefulBioIIIBlizzardIIIFireIII", [42431u, 42430u, 42429u], BozjaRuleKind.Aoe, new FanTemplate(60f, 120f * MathConstants.DegToRad), GroupedFinish: true),
                new("DeltaAttackRaidwide", [42493u, 42558u], BozjaRuleKind.Artillery),
                new("DeltaAttack", [42558u, 42559u], BozjaRuleKind.CastCounter),
                new("Firestrike1", [42500u, 42502u], BozjaRuleKind.Artillery),
                new("Firestrike2", [42503u, 42502u], BozjaRuleKind.Artillery),
                new("Snowboulder", [42447u, 42448u], BozjaRuleKind.Artillery),
                new("SnowBoulderKnockback", [42447u, 42448u], BozjaRuleKind.Artillery),
                new("IceboundBuffoonery", [], BozjaRuleKind.Artillery),
                new("Avalaunch", [42450u], BozjaRuleKind.Artillery),
                new("AvalaunchTether", [], BozjaRuleKind.Artillery),
                new("ChillingCollision", [42422u, 42452u], BozjaRuleKind.Artillery),
                new("SelfDestruct", [42454u, 42440u], BozjaRuleKind.Artillery),
                new("PhaseChange", [], BozjaRuleKind.Artillery),
                new("ElementalImpact", [42432u, 42433u, 42434u], BozjaRuleKind.Artillery),
                new("FireSpread", [42432u, 42433u, 42434u, 43272u], BozjaRuleKind.Artillery),
                new("GeothermalRupture", [42442u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
                new("FlameThrower", [42444u, 42445u], BozjaRuleKind.Artillery),
                new("SixHandedFistfightRaidwide", [42473u], BozjaRuleKind.CastCounter),
                new("SixHandedFistfightArenaChange", [42472u], BozjaRuleKind.Aoe, new CircleTemplate(12f)),
                new("CollateralColdGasHeatJet", [42479u, 42478u, 42480u], BozjaRuleKind.Aoe, new FanTemplate(40f, 60f * MathConstants.DegToRad), MaxRisky: 3, GroupedFinish: true),
                new("CollateralDamage", [42477u, 42481u, 42482u, 42483u], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: Ftb2StartRadius,
            Territory: 1252);

        Ftb3MarbleDragon = new(
            "FTB3MarbleDragon",
            "大理石龙",
            0x3974u,
            0,
            Ftb3StartCenter,
            Ftb3StartingArena,
            [
                new("ArenaChange", [30705u], BozjaRuleKind.Artillery),
                new("ImitationStar", [30705u, 40652u], BozjaRuleKind.Artillery),
                new("DraconiformMotion", [30694u, 30693u], BozjaRuleKind.Artillery),
                new("DraconiformMotionBait", [30657u], BozjaRuleKind.Artillery),
                new("ImitationRain", [30615u], BozjaRuleKind.Artillery),
                new("WitheringEternity", [30419u, 30615u], BozjaRuleKind.Artillery),
                new("WickedWater", [30695u, 30615u], BozjaRuleKind.Artillery),
                new("BallOfIce", [42773u, 42774u], BozjaRuleKind.Artillery),
                new("ImitationIcicle", [30180u], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
                new("ImitationBlizzard", [30694u, 37819u, 30180u, 30210u, 30228u], BozjaRuleKind.Artillery),
                new("ImitationBlizzardTowers", [37819u, 30229u, 30694u], BozjaRuleKind.Artillery),
                new("DreadDeluge", [30704u], BozjaRuleKind.Tankbuster, GlobalHint: true),
                new("FrigidTwister", [], BozjaRuleKind.Artillery),
                new("FrigidDive", [37819u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20f, 60f)),
                new("IceGolems", [], BozjaRuleKind.Artillery),
                new("IceSprite", [], BozjaRuleKind.Artillery),
                new("GelidGaol", [], BozjaRuleKind.Artillery),
                new("DamageUp", [37823u], BozjaRuleKind.CastHint, Hint: "Add enrage!"),
                new("VulnerabilityDown", [], BozjaRuleKind.Artillery),
                new("LifelessLegacy", [30616u, 37818u], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: Ftb3StartRadius,
            Territory: 1252);

        Ftb4Magitaur = new(
            "FTB4Magitaur",
            "魔陶洛斯",
            0x46E3u,
            0,
            Ftb4Center,
            Ftb4Arena,
            [
                new("UnsealedAura", [41572u, 39911u], BozjaRuleKind.Artillery),
                new("Unseal", [41538u, 41537u, 41542u, 41540u, 41574u], BozjaRuleKind.Artillery),
                new("AssassinsDagger", [41569u, 41570u, 41571u], BozjaRuleKind.Artillery),
                new("CriticalAxeLanceBlow", [41547u, 41543u, 41550u, 41549u, 41545u, 41544u], BozjaRuleKind.Artillery),
                new("ForkedFury", [41573u, 41574u], BozjaRuleKind.Artillery),
                new("AuraBurstHoly", [41563u, 41562u], BozjaRuleKind.Artillery),
                new("AuraBurstHolyRaidwide", [41563u, 41562u, 39909u, 39910u], BozjaRuleKind.Artillery),
                new("ArcaneRecoil", [41563u, 41562u, 41564u], BozjaRuleKind.Artillery),
                new("ArcaneReaction", [41565u], BozjaRuleKind.Artillery),
                new("SagesStaff", [41566u, 41567u], BozjaRuleKind.Artillery),
                new("RuneAxeStatus", [41553u, 41552u], BozjaRuleKind.Artillery),
                new("RuneAxeAOEs", [41551u], BozjaRuleKind.Artillery),
                new("RuneAxeSmallSpreadAOEs", [], BozjaRuleKind.Artillery),
                new("HolyLance", [41551u, 41557u, 41558u], BozjaRuleKind.Artillery),
                new("HolyIV", [41559u, 41558u], BozjaRuleKind.Artillery),
                new("HolyIVHints", [], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: Ftb4Radius,
            Territory: 1252);

        Ba4ProtoOzma = new(
            "BA4ProtoOzma",
            "奥兹玛原型",
            0x25E8u,
            0,
            Ba4Center,
            Ba4Arena,
            [
                new("TransitionAttacks", [14258u, 14238u, 14244u, 14247u, 14241u, 14261u], BozjaRuleKind.Artillery),
                new("AutoAttacksCube", [14251u, 14240u, 14252u, 14259u, 14245u, 14239u], BozjaRuleKind.Artillery),
                new("AutoAttacksPyramid", [14246u, 14259u, 14245u, 14239u], BozjaRuleKind.Artillery),
                new("AutoAttacksStar", [14260u, 14259u, 14245u, 14239u], BozjaRuleKind.Artillery),
                new("BlackHole", [14259u, 14245u, 14239u, 14237u], BozjaRuleKind.Artillery),
                new("Tornado", [14255u], BozjaRuleKind.Artillery),
                new("ShootingStar", [14264u], BozjaRuleKind.Artillery),
                new("MeteorStack", [14248u], BozjaRuleKind.Artillery),
                new("MeteorBait", [14256u], BozjaRuleKind.Artillery),
                new("MeteorImpact", [14256u], BozjaRuleKind.Aoe, new CircleTemplate(18f)),
                new("Ozmaspheres", [], BozjaRuleKind.Artillery),
                new("AccelerationBomb", [], BozjaRuleKind.Artillery),
                new("Holy", [14249u], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: Ba4Radius,
            Territory: 827);

        Definitions = [Ftb1DemonTablet, Ftb2DeadStars, Ftb3MarbleDragon, Ftb4Magitaur, Ba4ProtoOzma];
    }

    internal static float ExtraCastTime(uint actionId) => actionId switch
    {
        // FTB2 visual teleports
        42421u => 0.7f,
        42471u => 0.6f,
        // FTB3 visual casts
        30705u => 1.6f,
        30657u => 0.8f,
        30696u => 2.0f,
        30614u => 0.8f,
        30616u => 1.6f,
        30061u => 1.6f,
        // FTB4 visual casts
        41543u => 1.1f,
        41547u => 1.4f,
        41562u => 1.0f,
        41563u => 1.0f,
        41568u => 0.3f,
        41572u => 0.8f,
        41573u => 0.5f,
        41575u => 0.8f,
        _ => 0f,
    };
}
