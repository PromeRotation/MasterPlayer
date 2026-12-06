using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class PhronesisCatalog
{
    internal static readonly BozjaDefinition Definition = new("Phronesis", "终于又能见到你了·智德",
        0x29C5, 0, new(-256, 0, -284), new CircleGeometry(new(-256, 0, -284), 20),
        [
            new("SanctifiedFireIII", [17036], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("SanctifiedBlizzardIII", [17045], BozjaRuleKind.Aoe, new FanTemplate(40.5f, 2f * (22.5f * (MathF.PI / 180f)))),
            new("Hollow", [], BozjaRuleKind.Artillery, new CircleTemplate(4)),
            new("HollowTether", [], BozjaRuleKind.SeekerChains),
            new("SanctifiedFireIV", [17038], BozjaRuleKind.Spread, new CircleTemplate(10)),
            new("SanctifiedFlare", [17039], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 1),
            new("LightningGlobe", [], BozjaRuleKind.Artillery),
            new("SanctifiedBlizzardII", [17044], BozjaRuleKind.Aoe, new CircleTemplate(5)),
            new("SanctifiedBlizzardIV", [17047], BozjaRuleKind.Aoe, new DonutTemplate(5, 20)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 872);
}
