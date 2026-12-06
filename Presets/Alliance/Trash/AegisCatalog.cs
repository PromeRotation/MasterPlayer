using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class AegisCatalog
{
    internal static readonly BozjaDefinition Definition = new("A21AegisUnit", "813P：装备据点防卫装置", 0x2EA2, 0,
        AegisArena.Ground(0).Position, AegisArena.Ground(0),
        [
            new("ManeuverDiffusionCannon", [20633], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SurfaceLaserAOE", [20625, 20626], BozjaRuleKind.AegisCannon, new CircleTemplate(4)),
            new("SurfaceLaserSpread", [20625], BozjaRuleKind.Spread, new CircleTemplate(4)),
            new("BeamCannons", [20595, 20596], BozjaRuleKind.AegisCannon),
            new("ColliderCannons", [20603, 20604, 20605, 20606], BozjaRuleKind.AegisCannon),
            new("RefractionCannons", [20607, 20608, 20609], BozjaRuleKind.AegisCannon),
            new("AntiPersonnelLaser", [20624], BozjaRuleKind.CircleBait, new CircleTemplate(3)),
            new("FlightPath", [20620], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 60)),
            new("HighPoweredLaser", [20627], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8),
            new("ManeuverSaturationBombing", [20631], BozjaRuleKind.TimedCastHint, Hint: "Enrage!"),
            new("LifesLastSong", [21427], BozjaRuleKind.Aoe, new FanTemplate(30, 2 * (50f * (MathF.PI / 180f))), MaxCasts: 3),
        ], PullRadius: float.PositiveInfinity, SampleRadius: AegisArena.GroundRadius, Territory: 917);
}
