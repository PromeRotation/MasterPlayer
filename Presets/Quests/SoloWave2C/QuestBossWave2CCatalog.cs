using System.Numerics;
using MasterPlayer.Mechanics.Shared;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class QuestBossWave2CCatalog
{
    internal static readonly Vector3 RanjitCenter;
    internal static readonly Vector3 ArchUltimaCenter = new(240f, 0f, 230f);
    internal static readonly Vector3 BovianCenter = new(-440f, 0f, -691f);
    internal static readonly Vector3 TadricCenter = new(100f, 0f, 100f);
    internal static readonly Vector3 BalamQuitzCenter = new(-247.11f, 0f, 688.33f);
    internal static readonly Vector3 YxtliltonCenter = new(-120f, 0f, -770f);

    internal static readonly ClipperPolygon RanjitPolygon;
    internal static readonly IGeometryShape RanjitArena;

    internal static readonly BozjaDefinition Ranjit;
    internal static readonly BozjaDefinition ArchUltima;
    internal static readonly BozjaDefinition Bovian;
    internal static readonly BozjaDefinition TadricTheVainglorious;
    internal static readonly BozjaDefinition BalamQuitz;
    internal static readonly BozjaDefinition Yxtlilton;
    internal static readonly BozjaDefinition[] Definitions;

    static QuestBossWave2CCatalog()
    {
        RanjitPolygon = ClipperPolygon.Difference(
            [PolygonVertices(new(-203f, 0f, 395f), 19.5f, 20)],
            [],
            out RanjitCenter,
            out _,
            out _,
            out var ranjitRadius);
        RanjitArena = RanjitPolygon.ToArenaGeometry(RanjitCenter);

        Ranjit = new(
            "Ranjit",
            "废都拿巴示艾兰 兰吉特将军",
            0x295Cu,
            0,
            RanjitCenter,
            RanjitArena,
            [
                new("HotPursuit", [16430u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
                new("ThancredAI", [], BozjaRuleKind.Artillery),
                new("NexusOfThunder", [16427u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5f, 60f)),
                new("CoiledLevin", [16428u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
                new("LightningVoidzone", [], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
                new("KatunCycle", [16413u], BozjaRuleKind.Aoe, new DonutTemplate(5f, 40f)),
                new("MercilessEvisceration", [33202u, 16431u, 16419u], BozjaRuleKind.Aoe, new FanTemplate(40f, 2f * (60f * MathConstants.DegToRad))),
                new("UnceremoniousBeheading", [16412u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: ranjitRadius,
            Territory: 860);

        ArchUltima = new(
            "ArchUltima",
            "纯白誓约、漆黑密约 至高究极神兵",
            0x2C85u,
            0,
            ArchUltimaCenter,
            new RectangleGeometry(ArchUltimaCenter, 0f, 39f, 39f),
            [
                new("MagitekRay", [18783u, 18784u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8f, 45f)),
                new("AngrySalamander", [18787u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6f, 40f)),
                new("TerminusEstCircle", [18889u], BozjaRuleKind.Aoe, new CircleTemplate(3f)),
                new("TerminusEstRects", [18889u, 18789u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(4f, 40f)),
                new("FireII", [18959u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
                new("GarleanFire", [4007u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
                new("MetalCutter", [18794u], BozjaRuleKind.Aoe, new FanTemplate(30f, 2f * (10f * MathConstants.DegToRad))),
                new("MagitekRayBits", [18791u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(2f, 50f)),
                new("AtomicRay", [18796u], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
                new("SelfDetonate", [18792u], BozjaRuleKind.Artillery, GlobalHint: true, Hint: "Enrage if bits are not killed before cast"),
                new("AutoEstinien", [], BozjaRuleKind.Artillery),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 19.5f,
            Territory: 893);

        Bovian = new(
            "Bovian",
            "奈贝尔特的后悔 牛头人",
            0x2977u,
            0,
            BovianCenter,
            new CircleGeometry(BovianCenter, 20f),
            [
                new("NyelbertAI", [], BozjaRuleKind.Artillery),
                new("FallingRock", [16595u], BozjaRuleKind.Aoe, new CircleTemplate(4f)),
                new("ZoomIn", [16599u, 16598u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(8f, 42f)),
                new("TwoThousandMinaSlash", [16601u], BozjaRuleKind.Artillery),
                new("PassageOfArms", [16604u], BozjaRuleKind.Artillery, new FanTemplate(8f, 2f * (60f * MathConstants.DegToRad))),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 876);

        TadricTheVainglorious = new(
            "TadricTheVainglorious",
            "摇摆的天平 背信弃义 塔德里克",
            0x2919u,
            0,
            TadricCenter,
            new RectangleGeometry(TadricCenter, 0f, 40f, 40f),
            [
                new("BrandenAI", [], BozjaRuleKind.Artillery),
                new("SanctifiedFireIII", [18090u], BozjaRuleKind.Stack, new CircleTemplate(6f), MinStackSize: 2),
                new("TwistedTalent", [13637u], BozjaRuleKind.Spread, new CircleTemplate(5f)),
                new("AbyssalCharge", [15539u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(4f, 40f)),
                new("TankbusterTether", [15543u], BozjaRuleKind.Artillery),
                new("RustingClaw", [15540u], BozjaRuleKind.Aoe, new FanTemplate(10.3f, 2f * (45f * MathConstants.DegToRad))),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 873);

        BalamQuitz = new(
            "BalamQuitz",
            "勇敢的猎人 微笑妖豹",
            0x29EEu,
            0,
            BalamQuitzCenter,
            new CircleGeometry(BalamQuitzCenter, 19.5f),
            [
                new("RendaRaeAI", [], BozjaRuleKind.Artillery),
                new("BalamBlaster", [17137u, 17138u], BozjaRuleKind.Aoe, new FanTemplate(38.05f, 2f * (135f * MathConstants.DegToRad))),
                new("ElectricWhisker", [17126u], BozjaRuleKind.Aoe, new FanTemplate(16.05f, 2f * (45f * MathConstants.DegToRad))),
                new("RoaringThunder", [17135u], BozjaRuleKind.Aoe, new DonutTemplate(8f, 30f)),
                new("StreakLightning", [17148u], BozjaRuleKind.Aoe, new CircleTemplate(3f)),
                new("StreakLightning1", [17147u], BozjaRuleKind.Aoe, new CircleTemplate(3f)),
                new("AlternatingCurrent", [17150u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5f, 60f)),
                new("RumblingThunder", [17134u], BozjaRuleKind.Stack, new CircleTemplate(5f), MinStackSize: 1),
                new("Thunderbolt", [17140u], BozjaRuleKind.Spread, new CircleTemplate(5f)),
                new("RonkanAura", [], BozjaRuleKind.Artillery, new CircleTemplate(10f)),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 19.5f,
            Territory: 875);

        Yxtlilton = new(
            "Yxtlilton",
            "古代大再生魔法 伊斯特里尔顿",
            0x29B0u,
            0,
            YxtliltonCenter,
            new CircleGeometry(YxtliltonCenter, 20f),
            [
                new("AutoLamitt", [], BozjaRuleKind.Artillery),
                new("CodexOfDarknessII", [17010u], BozjaRuleKind.Raidwide, GlobalHint: true),
                new("CodexOfGravity", [17014u], BozjaRuleKind.Stack, new CircleTemplate(6f), MinStackSize: 2),
            ],
            PullRadius: float.PositiveInfinity,
            SampleRadius: 20f,
            Territory: 874);

        Definitions =
        [
            Ranjit,
            ArchUltima,
            Bovian,
            TadricTheVainglorious,
            BalamQuitz,
            Yxtlilton,
        ];
    }

    private static Vector2[] PolygonVertices(Vector3 center, float radius, int edges)
    {
        var inc = MathF.Tau / edges;
        var verts = new Vector2[edges];
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = ((float, float))Math.SinCos(i * inc);
            verts[i] = new(center.X + radius * sin, center.Z + radius * cos);
        }

        return verts;
    }
}
