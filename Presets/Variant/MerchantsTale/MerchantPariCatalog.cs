using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class MerchantPariCatalog
{
    internal static readonly BozjaDefinition Definition = new("V12PariOfPlenty", "商客奇谭·火仙女佩莉", 0x4A68, 0,
        new(-760, 0, -805), new RectangleGeometry(new(-760, 0, -805), 0, 40, 40),
        [
            new("HeatBurst", [45515], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("CarpetRide", [45424, 45446], BozjaRuleKind.CastCounter),
            new("LeftRightFireflight", [45919, 45460, 45918, 45459], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(4, 40), GroupedFinish: true),
            new("WheelOfFireflight", [45919, 45460, 45918, 45459, 45455, 45456, 45457, 45458], BozjaRuleKind.CastCounter),
            new("BurningBleam", [45498, 46809], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40, 5), GroupedFinish: true),
            new("GaleForce", [45513, 45514], BozjaRuleKind.CastCounter),
            new("PredatorySwoop", [45510], BozjaRuleKind.Aoe, new CircleTemplate(12)),
            new("TranscendentFlight", [45512], BozjaRuleKind.Aoe, new CircleTemplate(12)),
            new("StrongWind", [46755, 45509], BozjaRuleKind.CastCounter),
            new("ThievesWeaves", [45502, 45504, 45506, 45547], BozjaRuleKind.CastCounter),
            new("SpurningFlames", [45480], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("ImpassionedSparks", [45486], BozjaRuleKind.Aoe, new CircleTemplate(8), MaxCasts: 4),
            new("ScouringScorn", [45489], BozjaRuleKind.Raidwide, GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1315);
}
