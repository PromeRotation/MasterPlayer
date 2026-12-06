using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ThunderGodCatalog
{
    internal static readonly Vector3 Center = new(-600, 0, -600);
    internal static readonly BozjaDefinition Definition = new("A33ThunderGod", "雷神西德", 0x25D7, 0,
        Center, ThunderGodArena.Ground(0),
        [new("HallowedBolt", [14182, 14183], BozjaRuleKind.Earthbreaker)],
        PullRadius: float.PositiveInfinity, SampleRadius: ThunderGodArena.GroundRadius, Territory: 826);
}
