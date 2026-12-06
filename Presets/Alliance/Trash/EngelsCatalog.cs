using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class EngelsCatalog
{
    internal static readonly Vector3 TransitionSpot = new(900, 0, 697);
    internal static readonly Vector3 SecondCenter = new(900, 0, 785);
    internal static readonly BozjaDefinition Definition = new("A13MarxEngels", "昂格士", 0x2557, 0,
        new(900, 0, 670), new RectangleGeometry(new(900, 0, 670), 0, 60, 60),
        [
            new("DemolishStructureArenaChange", [18245], BozjaRuleKind.EngelsArena, new RectangleTemplate(10, 10)),
            new("PrecisionGuidedMissile2", [18260], BozjaRuleKind.Spread, new CircleTemplate(6)),
            // The source's second activation replaces the first DiffuseLaser
            // instance and appends it after GuidedMissile.
            new("LaserSight1", [18234], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20, 100)),
            new("GuidedMissile2", [18230], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("IncendiaryBombing2", [18233], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("GuidedMissile", [18230, 18231], BozjaRuleKind.ArtChase, new CircleTemplate(6), Chase: new(197, 5.5f, 1d, 4)),
            new("DiffuseLaser", [18261], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("MarxSmash1", [18216], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30, 60)),
            new("MarxSmash2", [18217], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30, 60)),
            new("MarxSmash3", [18221], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30, 60)),
            new("MarxSmash4", [18219], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(60, 30)),
            new("MarxSmash5", [18223], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(60, 35)),
            new("MarxSmash6", [18225], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20, 60)),
            new("MarxSmash7", [18226], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20, 60)),
            new("MarxCrush", [18247], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30, 15)),
            new("SurfaceMissile2", [18228], BozjaRuleKind.Aoe, new CircleTemplate(6)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 882);
}
