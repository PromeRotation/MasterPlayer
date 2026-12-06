using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class AlexanderA32Catalog
{
    internal static readonly BozjaDefinition Definition = new("A32Alexander", "风之第三巡行3·亚历山大", 0x4D5C, 0,
        new(0, 0, 360), new RectangleGeometry(new(0, 0, 360), 0, 50, 50),
        [
            new("BanishgaIV", [50161], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("DivineArrowCone", [], BozjaRuleKind.Artillery),
            new("DivineArrowCircles", [50134, 50131, 50135, 50132, 50136, 50133], BozjaRuleKind.Artillery, MaxCasts: 1),
            new("DivineArrowLines", [50137, 50138], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 60f), GroupedFinish: true, MaxCasts: 6, ExpectedNumCasters: 6),
            new("BanishgaIVSpread", [50163], BozjaRuleKind.Spread, new CircleTemplate(6f)),
            new("HolyII", [50165], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("ImpartialRuling", [50146, 50147], BozjaRuleKind.Aoe, new FanTemplate(60f, MathF.PI), GroupedFinish: true, MaxCasts: 1, ExpectedNumCasters: 1),
            new("RadiantSacrament", [], BozjaRuleKind.Artillery),
            new("DivineSpear", [50143], BozjaRuleKind.Aoe, new ThaliakTriConeTemplate(25f, 45f * (MathF.PI / 180f))),
            new("MegaHoly", [], BozjaRuleKind.Artillery),
            new("Activate", [50219], BozjaRuleKind.Aoe, new CircleTemplate(3f)),
            new("PerfectDefense", [], BozjaRuleKind.Artillery),
            new("HolyFlame", [50150], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("Shock", [50152], BozjaRuleKind.Aoe, new CircleTemplate(7f)),
            new("CircuitShock", [50169], BozjaRuleKind.Aoe, new DonutTemplate(7f, 18f)),
            new("DivineJudgment", [50153], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Electrify", [], BozjaRuleKind.Artillery),
            new("DivineBolt", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 25, Territory: 1368);
}
