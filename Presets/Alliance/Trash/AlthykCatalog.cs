using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class AlthykCatalog
{
    internal static readonly Vector3 Center = new(50, 0, -750);
    internal static readonly BozjaDefinition Definition = new("A22AlthykNymeia", "阿尔基克和妮美雅", 0x3CDF, 0,
        Center, new RectangleGeometry(Center, 0, 50, 50),
        [
            new("Axioma", [31299], BozjaRuleKind.Artillery),
            new("SpinnersWheelSelect", [], BozjaRuleKind.Artillery),
            new("SpinnersWheelArcaneAttraction", [31316], BozjaRuleKind.Artillery),
            new("SpinnersWheelAttractionReversed", [31317], BozjaRuleKind.Artillery),
            new("SpinnersWheelStayMove", [], BozjaRuleKind.Artillery),
            new("MythrilGreataxe", [31302], BozjaRuleKind.Aoe, new FanTemplate(71, MathF.PI / 3), GroupedFinish: true),
            new("Hydroptosis", [31301], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("Hydrorythmos", [31296, 31297], BozjaRuleKind.Artillery),
            new("Hydrostasis", [31291, 31292, 31293, 31294, 32698], BozjaRuleKind.Artillery),
            new("Petrai", [31304, 31305], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 25, Territory: 1118);
}
