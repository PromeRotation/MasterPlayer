using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class EndwalkerUnrealCatalog
{
    internal static readonly Vector3 ArenaCenter = Vector3.Zero;

    internal static readonly IGeometryShape CircleArena = new CircleGeometry(ArenaCenter, 20f);
    internal static readonly IGeometryShape SophiaArena = new RectangleGeometry(ArenaCenter, 0f, 40f, 30f);

    internal static readonly BozjaDefinition Un1Ultima = new(
        "Un1Ultima", "究极神兵", 0x385Bu, 0, ArenaCenter, CircleArena,
        [
            new("Phases", [], BozjaRuleKind.Artillery),
            new("Mechanics", [28402u, 28403u, 28404u, 28421u], BozjaRuleKind.Artillery),
            new("Garuda", [28412u, 28414u, 28415u], BozjaRuleKind.Artillery),
            new("TitanIfrit", [28416u, 28417u, 28419u, 28420u], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 0u);

    internal static readonly BozjaDefinition Un2Sephirot = new(
        "Un2Sephirot", "萨菲洛特", 0x39DAu, 0, ArenaCenter, CircleArena,
        [
            new("P1TripleTrial", [30355u], BozjaRuleKind.Artillery, new FanTemplate(18.5f, 60f * MathConstants.DegToRad)),
            new("P1Ein", [30358u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(45f, 50f)),
            new("EinSof", [30364u], BozjaRuleKind.Artillery, new CircleTemplate(10f)),
            new("P1FiendishRage", [30362u], BozjaRuleKind.Artillery),
            new("P1Ratzon", [30360u, 30361u], BozjaRuleKind.Artillery),
            new("P2GenesisCochma", [30391u], BozjaRuleKind.Artillery),
            new("P2GenesisBinah", [30392u], BozjaRuleKind.Artillery),
            new("P3EinSofOhr", [30366u], BozjaRuleKind.Artillery),
            new("P3Yesod", [30379u], BozjaRuleKind.Artillery, new CircleTemplate(4f)),
            new("P3GevurahChesed", [30373u, 30374u, 30375u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(20f, 40f)),
            new("P3FiendishWail", [30371u], BozjaRuleKind.Artillery),
            new("P3Daat", [30368u], BozjaRuleKind.Artillery),
            new("P3Earthshaker", [30378u], BozjaRuleKind.Artillery, new FanTemplate(60f, 30f * MathConstants.DegToRad)),
            new("P3PillarOfMercyAOE", [30382u], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("P3PillarOfMercyKnockback", [30382u], BozjaRuleKind.Artillery),
            new("P3Malkuth", [30383u], BozjaRuleKind.Artillery),
            new("P3Ascension", [30385u], BozjaRuleKind.Artillery),
            new("P3PillarOfSeverity", [30387u], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 0u);

    internal static readonly BozjaDefinition Un3Sophia = new(
        "Un3Sophia", "索菲娅", 0x3E14u, 0, ArenaCenter, SophiaArena,
        [
            new("ThunderDonut", [32166u], BozjaRuleKind.Artillery, new DonutTemplate(5f, 20f)),
            new("ExecuteDonut", [32167u], BozjaRuleKind.Artillery, new DonutTemplate(5f, 20f)),
            new("Aero", [32168u], BozjaRuleKind.Artillery, new CircleTemplate(10f)),
            new("ExecuteAero", [32169u], BozjaRuleKind.Artillery, new CircleTemplate(10f)),
            new("ThunderCone", [32170u], BozjaRuleKind.Artillery, new FanTemplate(20f, 90f * MathConstants.DegToRad)),
            new("ExecuteCone", [32171u], BozjaRuleKind.Artillery, new FanTemplate(20f, 90f * MathConstants.DegToRad)),
            new("LightDewShort", [32185u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(18f, 55f)),
            new("LightDewLong", [32186u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(18f, 55f)),
            new("Onrush", [32187u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(16f, 55f)),
            new("Gnosis", [32188u], BozjaRuleKind.Artillery),
            new("Cintamani", [32191u], BozjaRuleKind.Artillery),
            new("QuasarProximity1", [32193u], BozjaRuleKind.Artillery, new CircleTemplate(15f)),
            new("QuasarProximity2", [32194u], BozjaRuleKind.Artillery, new CircleTemplate(15f)),
            new("ArmsOfWisdom", [32190u], BozjaRuleKind.Artillery),
            new("Demiurges", [32181u, 32182u], BozjaRuleKind.Artillery),
            new("DivineSpark", [32176u], BozjaRuleKind.CastGaze),
            new("GnosticRant", [32178u], BozjaRuleKind.Artillery, new FanTemplate(40f, 270f * MathConstants.DegToRad)),
            new("GnosticSpear", [32179u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(4f, 20.75f)),
            new("RingOfPain", [32180u], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("Pairs", [], BozjaRuleKind.Artillery),
            new("Quasar", [32162u, 32163u, 32195u, 32196u], BozjaRuleKind.Artillery),
            new("ScalesOfWisdom", [], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 0u);

    internal static readonly BozjaDefinition Un4Zurvan = new(
        "Un4Zurvan", "祖尔宛", 0x3F66u, 0, ArenaCenter, CircleArena,
        [
            new("P2Eidos", [], BozjaRuleKind.Artillery),
            new("P1MetalCutter", [34175u], BozjaRuleKind.Artillery, new FanTemplate(37.44f, 90f * MathConstants.DegToRad)),
            new("P1Platforms", [], BozjaRuleKind.Artillery, new FanTemplate(20f, 90f * MathConstants.DegToRad)),
            new("P1FlareStar", [34136u], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("P1Purge", [34137u], BozjaRuleKind.Artillery),
            new("P2MetalCutter", [34169u], BozjaRuleKind.Artillery, new FanTemplate(37.44f, 90f * MathConstants.DegToRad)),
            new("P2IcyVoidzone", [], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("P2BitingHalberd", [34146u], BozjaRuleKind.Artillery, new FanTemplate(55.27f, 270f * MathConstants.DegToRad)),
            new("P2TailEnd", [34147u], BozjaRuleKind.Artillery, new CircleTemplate(15f)),
            new("P2Ciclicle", [34148u], BozjaRuleKind.Artillery, new DonutTemplate(10f, 20f)),
            new("P2SouthernCross", [34150u], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("P2SouthernCrossVoidzone", [], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new("P2WaveCannon", [34172u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(10f, 55.27f)),
            new("P2TyrfingFire", [34168u], BozjaRuleKind.Artillery, new CircleTemplate(5f)),
            new("P2ExecratedWill", [], BozjaRuleKind.Artillery),
            new("P2ExecratedWit", [], BozjaRuleKind.Artillery),
            new("P2ExecratedWile", [], BozjaRuleKind.Artillery),
            new("P2ExecratedThew", [], BozjaRuleKind.Artillery),
            new("P2Comet", [34157u], BozjaRuleKind.Artillery, new CircleTemplate(4f)),
            new("P2MeracydianFear", [34159u], BozjaRuleKind.CastGaze),
            new("P2SoarTwinSpirit", [34139u, 34140u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(10f, 50f)),
            new("P2SoarFlamingHalberd", [34141u], BozjaRuleKind.Artillery),
            new("P2SoarFlamingHalberdVoidzone", [], BozjaRuleKind.Artillery, new CircleTemplate(8f)),
            new("P2SoarDemonicDiveCoolFlame", [34142u, 34143u], BozjaRuleKind.Artillery),
            new("P2DemonsClawKnockback", [34170u], BozjaRuleKind.Artillery),
            new("P2DemonsClawWaveCannon", [34170u, 34171u], BozjaRuleKind.Artillery),
            new("P2BrokenSeal", [], BozjaRuleKind.Artillery),
        ],
        PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 0u);

    internal static readonly BozjaDefinition[] Definitions =
    [
        Un1Ultima,
        Un2Sephirot,
        Un3Sophia,
        Un4Zurvan,
    ];

    internal static bool OwnsOid(uint oid) => oid is 0x385Bu or 0x39DAu or 0x3E14u or 0x3F66u;
}
