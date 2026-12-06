using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentDisplacementCatalog
{
    internal static readonly BozjaDefinition[] Definitions =
    [
        new("CE205GluttonousCursefiend", "暴食咒鬼——阿尔戈尔", 0x4C4B, 54, new(765, 0, 0),
            new CircleGeometry(new(765, 0, 0), 23.5f),
        [
            new("MiasmaBoundary", [], BozjaRuleKind.Artillery),
            new("AlgolAOEs", [0xBBED, 0xBBEF, 0xBBEE, 0xBBF0, 0xBBF4, 0xC4F8, 0xBBF5, 0xC4F9, 0xC4F6, 0xC523, 0xC525], BozjaRuleKind.Artillery),
            new("AlgolDrawIn", [0xBBE8, 0xBBF1, 0xBBF2, 0xBBF3], BozjaRuleKind.Artillery),
            new("AlgolRaidwides", [0xBBE4, 0xBF4B, 0xC4FA, 0xC4FB], BozjaRuleKind.Raidwide, GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 23.5f, Territory: 1346),
        new("CE206RebelliousFamiliar", "叛逆使魔——负隅宝石兽", 0x4C4F, 56, new(238, 0, 352),
            new RectangleGeometry(new(238, 0, 352), 0, 40, 40),
        [
            new("ClawTailCombo", [0xBCA6, 0xBCA7, 0xBCA8, 0xBCA9], BozjaRuleKind.Artillery),
            new("TopazRay", [0xBC9A], BozjaRuleKind.Artillery),
            new("LethalBoundary", [], BozjaRuleKind.Artillery),
            new("RubyReflection", [0xBC98], BozjaRuleKind.Artillery),
            new("CircularKnockback", [0xBCA0, 0xC162], BozjaRuleKind.Artillery),
            new("KnockAside", [0xBCA1, 0xBCA0, 0xC163], BozjaRuleKind.Artillery),
            new("GemstoneRaidwides", [0xBC9C, 0xBCA3, 0xBCAA], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("RubyReflectionHint", [0xBC9C], BozjaRuleKind.CastHint, Hint: "Ruby reflection - watch the gemstone lines"),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1346),
        new("CE207IslandKidnapper", "孤岛的绑架犯——诱拐魔", 0x4BE1, 61, new(-150, 0, -860),
            new CircleGeometry(new(-150, 0, -860), 23.5f),
        [
            new("WindBoundary", [], BozjaRuleKind.Artillery),
            new("KidnapperAOEs", [0xB951, 0xB955, 0xB94F, 0xB958, 0xB959], BozjaRuleKind.Artillery),
            new("WindBloomAOEs", [0xB953], BozjaRuleKind.Artillery),
            new("HurricaneHazards", [], BozjaRuleKind.Artillery),
            new("HurricaneKnockbacks", [], BozjaRuleKind.Artillery),
            new("GustKnockback", [0xBC7A, 0xB950], BozjaRuleKind.Artillery),
            new("KidnapperRaidwides", [0xB94C, 0xBC7A], BozjaRuleKind.Raidwide, GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 23.5f, Territory: 1346),
    ];

    internal static GeometryTemplate? ShapeFor(uint action) => action switch
    {
        0xBBED or 0xBBEF => tomato,
        0xBBEE or 0xBBF0 => onion,
        0xBBF4 or 0xC4F8 => cannon,
        0xBBF5 => corrupt12,
        0xC4F9 => corrupt11,
        0xC4F6 or 0xC523 => devour12,
        0xC525 => devour8,
        0xBC9A => topaz,
        0xB951 => half60,
        0xB955 => cone60,
        0xB94F => rending,
        0xB958 => downburst,
        0xB959 => ring,
        _ => null,
    };
    internal static bool LocationTargeted(uint action) => action is 0xBBF5 or 0xC4F9 or 0xBC9A or 0xB958;
    internal static readonly GeometryTemplate Half45 = new FanTemplate(45, 2f * (90f * (MathF.PI / 180f)));
    internal static readonly GeometryTemplate Half40 = new FanTemplate(40, 2f * (90f * (MathF.PI / 180f)));
    private static readonly GeometryTemplate tomato = new RectangleTemplate(6, 50);
    private static readonly GeometryTemplate onion = new FanTemplate(60, 2f * (15f * (MathF.PI / 180f)));
    private static readonly GeometryTemplate cannon = RayRectangleTemplate.Symmetric(50, 40);
    private static readonly GeometryTemplate corrupt12 = new CircleTemplate(12);
    private static readonly GeometryTemplate corrupt11 = new CircleTemplate(11);
    private static readonly GeometryTemplate devour12 = new FanTemplate(12, 2f * (60f * (MathF.PI / 180f)));
    private static readonly GeometryTemplate devour8 = new FanTemplate(8, 2f * (60f * (MathF.PI / 180f)));
    private static readonly GeometryTemplate topaz = new CircleTemplate(4);
    private static readonly GeometryTemplate half60 = new FanTemplate(60, 2f * (90f * (MathF.PI / 180f)));
    private static readonly GeometryTemplate cone60 = new FanTemplate(60, 2f * (30f * (MathF.PI / 180f)));
    private static readonly GeometryTemplate rending = new DungeonCrossTemplate(60, 4);
    private static readonly GeometryTemplate downburst = new CircleTemplate(15);
    private static readonly GeometryTemplate ring = new DonutTemplate(5, 60);
}
