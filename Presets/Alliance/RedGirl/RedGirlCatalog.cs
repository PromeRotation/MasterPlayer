using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class RedGirlCatalog
{
    internal static readonly Vector3 ArenaCenter = new(845f, 0f, -851f);
    internal static readonly IGeometryShape StartingArena = new RectangleGeometry(ArenaCenter, 0f, 49f, 49f);
    internal static readonly Vector2[] InnerSquareVertices =
    [
        new(847.5f, -848.5f),
        new(847.5f, -853.5f),
        new(842.5f, -853.5f),
        new(842.49945f, -848.50018f),
    ];
    internal static readonly Vector2[] BigSquareVertices = ThaleiaPolygonHelpers.RectVertices(new(845f, -851f), 24.5f, 24.5f);
    internal static readonly Vector2[] DefaultSquareVertices = ThaleiaPolygonHelpers.RectVertices(new(845f, -851f), 20f, 20f);
    internal static readonly ClipperPolygon DefaultArenaPoly;
    internal static readonly ClipperPolygon ArenaTransitionOuterPoly;
    internal static readonly Vector3 DefaultArenaPolyCenter;
    internal static readonly float DefaultArenaSampleRadius;

    internal static readonly Vector2[] VirusArena1 =
    [
        new(6f, 856f), new(-6f, 856f), new(-6f, 868f), new(-1.5f, 868f), new(-1.5f, 880f),
        new(-8f, 880f), new(-8f, 882f), new(-12f, 882f), new(-12f, 884f), new(-14f, 884f),
        new(-14f, 886f), new(-16f, 886f), new(-16f, 888f), new(-18f, 888f), new(-18f, 892f),
        new(-20f, 892f), new(-20f, 908f), new(-18f, 908f), new(-18f, 912f), new(-16f, 912f),
        new(-16f, 914f), new(-14f, 914f), new(-14f, 916f), new(-12f, 916f), new(-12f, 918f),
        new(-8f, 918f), new(-8f, 920f), new(-1.5f, 920f), new(-1.5f, 932f), new(-6f, 932f),
        new(-6f, 944f), new(6f, 944f), new(6f, 932f), new(1.5f, 932f), new(1.5f, 920f),
        new(8f, 920f), new(8f, 918f), new(12f, 918f), new(12f, 916f), new(14f, 916f),
        new(14f, 914f), new(16f, 914f), new(16f, 912f), new(18f, 912f), new(18f, 908f),
        new(20f, 908f), new(20f, 892f), new(18f, 892f), new(18f, 888f), new(16f, 888f),
        new(16f, 886f), new(14f, 886f), new(14f, 884f), new(12f, 884f), new(12f, 882f),
        new(8f, 882f), new(8f, 880f), new(1.5f, 880f), new(1.5f, 868f), new(6f, 868f),
    ];
    internal static readonly Vector2[] VirusArena2 = ShiftPoly(VirusArena1, -500f);
    internal static readonly Vector2[] VirusArena3 = ShiftPoly(VirusArena1, -1000f);

    private static Vector2[] ShiftPoly(Vector2[] src, float dz)
    {
        var dst = new Vector2[src.Length];
        for (var i = 0; i < src.Length; ++i)
            dst[i] = new(src[i].X, src[i].Y + dz);
        return dst;
    }

    static RedGirlCatalog()
    {
        DefaultArenaPoly = ClipperPolygon.Difference([DefaultSquareVertices], [InnerSquareVertices],
            out DefaultArenaPolyCenter, out _, out _, out DefaultArenaSampleRadius);
        var outerRel = JeunoClipperHelper.BuildRelative(ArenaCenter, [BigSquareVertices], [DefaultSquareVertices]);
        var innerRel = JeunoClipperHelper.BuildRelative(ArenaCenter, [InnerSquareVertices], []);
        ArenaTransitionOuterPoly = new([.. outerRel.Parts, .. innerRel.Parts]);
    }

    internal static readonly BozjaDefinition Definition = new("A33RedGirl", "希望之炮台：“塔”·红衣少女", 0x32BB, 0,
        ArenaCenter, StartingArena,
        [
            new("ArenaChanges", [], BozjaRuleKind.Artillery),
            new("WipeBlackWhite", [24588u, 24589u], BozjaRuleKind.Artillery),
            new("CrueltyP1", [24594u, 24596u], BozjaRuleKind.Artillery),
            new("CrueltyP2", [24595u, 24596u], BozjaRuleKind.Artillery),
            new("PointBlackWhite", [24607u, 24609u, 24608u, 24610u], BozjaRuleKind.Artillery),
            new("ShockWhiteBaitSlow", [24591u], BozjaRuleKind.Artillery),
            new("ShockWhiteBaitFast", [24591u], BozjaRuleKind.Artillery),
            new("ShockBlackBait", [24593u], BozjaRuleKind.Artillery),
            new("SublimeTranscendence", [25098u, 25099u], BozjaRuleKind.Artillery),
            new("GenerateBarrier1", [24584u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(3f, 18f)),
            new("GenerateBarrier2", [24585u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(3f, 24f)),
            new("GenerateBarrier3", [24583u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(3f, 12f)),
            new("GenerateBarrier4", [24582u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(3f, 6f)),
            new("ShockWhiteBlack", [24592u, 24972u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("ManipulateEnergy", [24602u], BozjaRuleKind.Artillery),
            new("DiffuseEnergy", [24611u, 24662u, 24612u, 24613u], BozjaRuleKind.Artillery),
            new("IntermissionArena", [], BozjaRuleKind.Artillery),
            new("IntermissionAIModule", [], BozjaRuleKind.Artillery),
            new("WaveWhite", [24973u], BozjaRuleKind.Artillery),
            new("WaveBlack", [24974u], BozjaRuleKind.Artillery),
            new("BigExplosion", [24615u], BozjaRuleKind.Artillery),
            new("Explosion", [24614u], BozjaRuleKind.Aoe, new CircleTemplate(9f), RiskyWithSecondsLeft: 5d),
            new("ChildsPlay", [24612u, 24613u], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 24.5f, Territory: 966);
}
