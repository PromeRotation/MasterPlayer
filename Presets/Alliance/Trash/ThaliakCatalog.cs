using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ThaliakCatalog
{
    internal static readonly BozjaDefinition Definition = new("A31Thaliak", "沙利亚克", 0x404C, 0,
        ThaliakBorder.NORMAL_CENTER, new RectangleGeometry(ThaliakBorder.NORMAL_CENTER, 0, 48, 48),
        [
            new("Katarraktes", [35034], BozjaRuleKind.CastCounter),
            new("Thlipsis", [35033], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8),
            new("Hydroptosis", [35029], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("Rhyton", [35031], BozjaRuleKind.SeekerIconBait, RayRectangleTemplate.Symmetric(6, 70)),
            new("Bank", [35026, 35027, 35884, 35885], BozjaRuleKind.Aoe, new FanTemplate(60, MathF.PI), GroupedFinish: true),
            new("RheognosisKnockback", [35012, 35013, 35015], BozjaRuleKind.Artillery),
            new("RheognosisCrash", [35016], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(24, 10)),
            new("TetraktysBorder", [], BozjaRuleKind.Artillery),
            new("Tetraktys", [35018, 35019], BozjaRuleKind.Artillery),
            new("TetraktuosKosmosCounter", [35022], BozjaRuleKind.CastCounter),
            new("TetraktuosKosmos", [35022], BozjaRuleKind.Artillery),
            new("Hieroglyphika", [35024], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 24, Territory: 1178);
}
