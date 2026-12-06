using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class XunCatalog
{
    internal static readonly BozjaDefinition Definition = new("A34XunZiMengZi", "荀子", 0x3195, 0,
        new Vector3(800, 0, 800), XunArena.Ground(0),
        [
            new("DeployArmaments", [23554, 23557, 24696, 24697], BozjaRuleKind.Aoe,
                RayRectangleTemplate.Symmetric(18, 50), GroupedFinish: true),
            new("UniversalAssault", [23558], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Energy", [], BozjaRuleKind.Artillery, new BozjaCapsuleTemplate(1, 3)),
            new("HighPoweredLaser", [], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(4, 70)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 24.5f, Territory: 966);
}
