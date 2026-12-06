using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class MerchantDaryaCatalog
{
    internal static readonly BozjaDefinition Definition = new("V13DaryaTheSeamaid", "商客奇谭·人鱼达莉娅", 0x4A8F, 0,
        new(375, 0, 530), new RectangleGeometry(new(375, 0, 530), 0, 40, 40),
        [
            new("PiercingPlunge", [45803], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("EchoedSerenade", [45772, 45773, 45774, 45775], BozjaRuleKind.CastCounter),
            new("SurgingCurrent", [47052], BozjaRuleKind.Aoe, new FanTemplate(60, MathF.PI)),
            new("Hydrofall", [45777], BozjaRuleKind.CastCounter),
            new("SunkenTreasure", [45779], BozjaRuleKind.CastCounter),
            new("AquaBall", [45800, 45787], BozjaRuleKind.Aoe, new CircleTemplate(5), GroupedFinish: true),
            new("NearFarTide", [45794, 45795, 45797, 45798], BozjaRuleKind.CastCounter),
            new("CeaselessCurrent", [45789, 45790], BozjaRuleKind.CastCounter),
            new("Hydrocannon", [45802], BozjaRuleKind.SeekerIconBait, RayRectangleTemplate.Symmetric(6, 70)),
            new("BigWave", [45786, 45787], BozjaRuleKind.CastCounter),
            new("AlluringOrder", [], BozjaRuleKind.CastCounter),
            new("AquaSpear", [45784], BozjaRuleKind.CastCounter),
            new("SirenSphere", [], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1315);
}
