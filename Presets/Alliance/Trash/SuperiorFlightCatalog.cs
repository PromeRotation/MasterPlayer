using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class SuperiorFlightCatalog
{
    internal static readonly BozjaDefinition Definition = new("A22SuperiorFlightUnits", "724P：强化型飞行装置[A-lpha]", 0x2E10, 0,
        SuperiorFlightArena.Ground(0).Position, SuperiorFlightArena.Ground(0),
        [
            new("ShieldProtocol", [], BozjaRuleKind.SuperiorFlight),
            new("IncendiaryBombing", [20409], BozjaRuleKind.SuperiorFlight),
            new("IncendiaryBombingBait", [20409], BozjaRuleKind.SuperiorFlight, new CircleTemplate(8)),
            new("StandardSurfaceMissile", [20401, 20402], BozjaRuleKind.Aoe, new CircleTemplate(10), GroupedFinish: true, MaxDangerColor: 3),
            new("LethalRevolution", [20403], BozjaRuleKind.Aoe, new CircleTemplate(15)),
            new("GuidedMissile", [20408], BozjaRuleKind.Aoe, new CircleTemplate(4)),
            new("SurfaceMissileHighOrderExplosiveBlastCircle", [20410, 20416], BozjaRuleKind.Aoe, new CircleTemplate(6), GroupedFinish: true),
            new("HighOrderExplosiveBlastCross", [20416, 20417], BozjaRuleKind.SuperiorFlight),
            new("AntiPersonnelMissile", [20411], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("PrecisionGuidedMissile", [20421], BozjaRuleKind.CircleBait, new CircleTemplate(6)),
            new("ManeuverHighPoweredLaser", [20406, 20405], BozjaRuleKind.SuperiorFlight, RayRectangleTemplate.Symmetric(14, 80)),
            new("ManeuverMissileCommand", [20413, 20414], BozjaRuleKind.SuperiorFlight),
            new("SharpTurn", [20393, 21777, 21779, 20394, 21778, 21780, 20589, 20590], BozjaRuleKind.SuperiorFlight),
            new("SlidingSwipe", [20396, 21775, 20397, 21774, 20591, 20592], BozjaRuleKind.SuperiorFlight),
            new("IncendiaryBarrage", [20399], BozjaRuleKind.SuperiorFlight),
        ], PullRadius: float.PositiveInfinity, SampleRadius: SuperiorFlightArena.GroundRadius, Territory: 917);
}
