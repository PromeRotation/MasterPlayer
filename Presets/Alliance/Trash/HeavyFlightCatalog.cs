using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class HeavyFlightCatalog
{
    internal static readonly BozjaDefinition Definition = new("A23HeavyArtilleryUnit", "905P：装备重型陆战装置", 0x2E6A, 0,
        HeavyFlightArena.Ground(0).Position, HeavyFlightArena.Ground(0),
        [
            new("ManeuverVoltArray", [20486], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("LowerLaser", [20470], BozjaRuleKind.Artillery),
            new("UpperLaser", [20615, 20616, 20617, 20471, 20472, 20473], BozjaRuleKind.Artillery),
            new("EnergyBombardment", [20476], BozjaRuleKind.Aoe, new CircleTemplate(4)),
            new("ManeuverHighPoweredLaser", [20482], BozjaRuleKind.SeekerIconBait, RayRectangleTemplate.Symmetric(8, 60)),
            new("UnconventionalVoltage", [20484], BozjaRuleKind.SeekerIconBait, new FanTemplate(60, 2 * (15f * (MathF.PI / 180f)))),
            new("ManeuverImpactCrusherRevolvingLaser", [20479, 20478, 20480], BozjaRuleKind.Artillery),
            new("R010Laser", [20464], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(12, 60)),
            new("Energy", [20474], BozjaRuleKind.Artillery, new BozjaCapsuleTemplate(1, 3)),
            // The third positional argument is MinSoakers. Source leaves MaxSoakers at its default 1.
            new("ChemicalBurn", [20468], BozjaRuleKind.Tower, new CircleTemplate(3), TowerMinSoakers: 3),
            new("R030Hammer", [20465], BozjaRuleKind.Aoe, new CircleTemplate(18)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: HeavyFlightArena.GroundRadius, Territory: 917);
}
