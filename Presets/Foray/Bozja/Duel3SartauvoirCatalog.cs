using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class Duel3SartauvoirCatalog
{
    private static readonly Vector3 Center = new(-15f, 0f, 145f);

    internal static readonly BozjaDefinition Definition = new("Duel3Sartauvoir", "老练魔法师——铁胆狱火萨托瓦尔", 0x2E6E, 12,
        Center, new RectangleGeometry(Center, 0f, 36f, 36f),
        [
            new("Flashover", [20644], BozjaRuleKind.Aoe, new CircleTemplate(19f)),
            new("FlamingRain", [20648], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("TimeEruption", [20642, 20636], BozjaRuleKind.Aoe,
                RayRectangleTemplate.Symmetric(20f, 20f), GroupedFinish: true, MaxCasts: 2, ExpectedNumCasters: 4),
            new("Backdraft", [20635], BozjaRuleKind.Artillery),
            new("ThermalGust", [20656], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 44f)),
            new("Flamedive", [20638], BozjaRuleKind.Artillery),
            new("Meltdown", [], BozjaRuleKind.Artillery),
            new("SearingWind", [], BozjaRuleKind.Artillery),
            new("ThermalWave", [20652], BozjaRuleKind.Artillery),
            new("Pyrolatry", [21401], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("PillarOfFlame", [20646], BozjaRuleKind.Aoe, new CircleTemplate(8f)),
            new("BioIV", [], BozjaRuleKind.Artillery),
        ], PullRadius: 20f, SampleRadius: 18f, SquarePull: true, Territory: BozjaCatalog.TERRITORY);
}
