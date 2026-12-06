using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class AlZahbiCatalog
{
    internal static readonly Vector3 Center = new(721, 0, 720);
    internal static readonly uint[] EnemyOids =
    [
        0x4DA4, 0x4DB5, 0x4DA3, 0x4DB4, 0x4DA5, 0x4DA7,
        0x4DA6, 0x4DA9, 0x4DA8, 0x4DAA, 0x4DAB,
    ];
    internal static readonly BozjaDefinition Definition = new("A31AlZahbi", "温达斯：第三巡行·白门杂兵",
        0x4DA6, 0, Center, new RectangleGeometry(Center, 0, 50, 40),
    [
        new("AlZahbiTrash", [], BozjaRuleKind.Adds),
        new("Earthshatter", [50085], BozjaRuleKind.Aoe, new CircleTemplate(8)),
        new("TranscendentShot", [50086], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5, 60), MaxCasts: 4),
        new("LeapingCleave", [50481], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 22),
        new("FeralLunge", [50482], BozjaRuleKind.Aoe, new CircleTemplate(10)),
        new("WhirlingSlash", [50659], BozjaRuleKind.Aoe, new CircleTemplate(6)),
        new("Perdition", [50094], BozjaRuleKind.Aoe, new CircleTemplate(9)),
        new("Tourbillion", [50091], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(50, 40)),
        new("PinningShot", [50090], BozjaRuleKind.CircleBait, new CircleTemplate(13)),
        new("FulminationKhalkeos", [50092], BozjaRuleKind.Raidwide, GlobalHint: true),
        new("DanceToDust", [50096, 50097], BozjaRuleKind.Artillery, new CircleTemplate(7)),
        new("ShadowSlash", [50098, 50099], BozjaRuleKind.Aoe,
            new FanTemplate(60, MathF.PI), GroupedFinish: true),
        new("BellowingGrunt", [50103], BozjaRuleKind.Raidwide, GlobalHint: true),
        new("Disregard", [50100], BozjaRuleKind.Raidwide, GlobalHint: true),
        new("DisregardRect", [50101], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 55)),
        new("Petrifaction", [50102], BozjaRuleKind.CastGaze),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 25, Territory: 1368);
}
