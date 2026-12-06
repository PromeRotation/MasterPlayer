using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentWebCatalog
{
    internal static readonly BozjaDefinition Definition = new("CE213WebOfTerror", "残暴的母蜘蛛——新月阿剌克涅",
        0x4DFA, 55, new(170, 0, -136), new CircleGeometry(new(170, 0, -136), 25),
    [
        new("LethalBoundary", [], BozjaRuleKind.Artillery),
        new("ArachnidWeb", [], BozjaRuleKind.Artillery),
        new("Conformity", [0xC4C8, 0xC4C9], BozjaRuleKind.Artillery),
        new("ArachnidFunnelPath", [0xC4C1, 0xC4C2, 0xC4C3, 0xC4C4, 0xC5F8], BozjaRuleKind.Artillery),
        new("BedrockUplift", [0xC4CB, 0xC4CC, 0xC4CD], BozjaRuleKind.Artillery),
        new("Implosion", [0xC4BE], BozjaRuleKind.Raidwide, GlobalHint: true),
        new("VenomEruption", [0xC4C7], BozjaRuleKind.Raidwide, GlobalHint: true),
        new("Daughters", [], BozjaRuleKind.Artillery),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 25, Territory: 1346);

    internal static GeometryTemplate? ShapeFor(uint action) => action switch
    {
        0xC4C8 or 0xC4C9 => new FanTemplate(50, 45f * (MathF.PI / 180f)),
        0xC4CB => new CircleTemplate(10),
        0xC4CC => new DonutTemplate(10, 20),
        0xC4CD => new DonutTemplate(20, 30),
        _ => null,
    };
}
