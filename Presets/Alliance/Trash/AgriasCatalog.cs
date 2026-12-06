using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class AgriasCatalog
{
    internal static readonly Vector3 Center = new(600, 0, -54);
    internal static readonly BozjaDefinition Definition = new("A32Agrias", "圣骑士阿格莉亚丝", 0x261F, 0,
        Center, new CircleGeometry(Center, 30),
        [
            new("DivineLight", [14439], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("NorthswainsStrikeEphemeralKnight", [14419], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 60)),
            new("CleansingFlameSpread", [14437], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("HallowedBoltAOE", [14427], BozjaRuleKind.Aoe, new CircleTemplate(15)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 826);
}
