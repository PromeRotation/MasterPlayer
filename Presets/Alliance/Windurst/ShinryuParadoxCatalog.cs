using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ShinryuParadoxCatalog
{
    internal static readonly BozjaDefinition Definition = new("A35ShinryuParadox", "温达斯：第三巡行4·神龙", 0x4D92, 0,
        new(820, 0, -820), new RectangleGeometry(new(820, 0, -820), 0f, 60f, 40f),
        [
            new("CosmicBreath", [49107], BozjaRuleKind.Artillery),
            new("CosmicTail", [49110], BozjaRuleKind.Artillery),
            new("AtomicTail", [49130], BozjaRuleKind.Artillery),
            new("AtomicTailArena", [], BozjaRuleKind.Artillery),
            new("TwilightNebula", [49113], BozjaRuleKind.Artillery),
            new("StarflareTimeGroups", [49126, 49127], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(10f, 60f)),
            new("VortexStayMove", [], BozjaRuleKind.Artillery),
            new("VortexLook", [], BozjaRuleKind.Artillery),
            new("VortexNoLook", [], BozjaRuleKind.Artillery),
            new("UpDownCounter", [49107, 49110], BozjaRuleKind.Artillery),
            new("DarkNova", [], BozjaRuleKind.Artillery),
            new("CelestialTrail", [49140], BozjaRuleKind.Tower, new CircleTemplate(2f), TowerMinSoakers: 1, TowerMaxSoakers: 10),
            new("EmptyProclamation", [49179], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Swordscross1", [49153, 49154], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30f, 60f)),
            new("Swordscross2", [49155, 49156], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(36f, 70f)),
            new("TwinBlaze1", [49159], BozjaRuleKind.Aoe, new PtDonutSectorTemplate(20f, 60f, 90f * (MathF.PI / 180f))),
            new("TwinBlaze2", [49160], BozjaRuleKind.Aoe, new FanTemplate(35f, 90f * (MathF.PI / 180f))),
            new("CataclysmicBlade", [49162], BozjaRuleKind.Aoe, new FanTemplate(60f, 45f * (MathF.PI / 180f))),
            new("Burst", [49171], BozjaRuleKind.Artillery),
            new("CosmicFlame", [49168], BozjaRuleKind.Artillery),
            new("AtomicRay", [], BozjaRuleKind.Artillery),
            new("GyreCharge", [49128], BozjaRuleKind.Artillery),
            new("AtomicRayCast", [49165], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(15f, 60f)),
            new("SuperNova", [], BozjaRuleKind.Artillery),
            new("StarflareTimeGroupsP2", [49175, 49176], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(10f, 60f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 1368);
}
