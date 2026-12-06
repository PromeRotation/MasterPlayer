using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class UltimaOmegaCatalog
{
    internal static readonly BozjaDefinition Definition = new("A22UltimaOmega", "桑多利亚：第二巡行2·阿尔蒂玛与欧米茄", 0x4919, 0,
        new(800, 0, 800), new RectangleGeometry(new(800, 0, 800), 0f, 40f, 47f),
        [
            new("IonEffluxCitadelBusterHyperPulseChemicalBomb", [44331, 44315, 44335, 44303], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Antimatter", [44305], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("OmegaBlaster", [44329, 44330], BozjaRuleKind.Artillery),
            new("EnergyRay", [44338], BozjaRuleKind.Artillery),
            new("CitadelSiege", [44312], BozjaRuleKind.Artillery),
            new("CitadelSiegeHint", [], BozjaRuleKind.Artillery),
            new("MultiMissileBig", [45036], BozjaRuleKind.Aoe, new CircleTemplate(10f), RiskyWithSecondsLeft: 2.5d),
            new("MultiMissileSmall", [45037], BozjaRuleKind.Aoe, new CircleTemplate(6f), RiskyWithSecondsLeft: 1.5d),
            new("Crash", [44295], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(24f, 40f)),
            new("TractorBeam", [45190], BozjaRuleKind.Artillery),
            new("AntiPersonnelMissile", [45192], BozjaRuleKind.Spread, new CircleTemplate(6f)),
            new("SurfaceMissile", [45174], BozjaRuleKind.Artillery),
            new("ChemicalBombHyperPulse", [44303, 44335], BozjaRuleKind.Aoe, new CircleTemplate(25f), MaxCasts: 2, MaxDangerColor: 1),
            new("GuidedMissile", [44324], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("TrajectoryProjection", [44323, 44324], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 23.5f, Territory: 1304);
}
