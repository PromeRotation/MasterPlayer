using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ArdbertCatalog
{
    internal static readonly BozjaDefinition Definition = new("Ardbert", "褪色的记忆·阿尔博特",
        0x2F2E, 0, new(-392, 0, 780), new CircleGeometry(new(-392, 0, 780), 20),
    [
        new("LandsOfOld", [21149], BozjaRuleKind.Raidwide, GlobalHint: true),
        new("SkyHighDrive", [21140, 21141], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(8, 40)),
        new("Skydrive", [21127], BozjaRuleKind.Aoe, new CircleTemplate(5)),
        new("Overcome", [21126], BozjaRuleKind.Aoe, new FanTemplate(8, 2f * (60f * (MathF.PI / 180f))), MaxCasts: 2),
        new("AvalancheAxe1", [21145], BozjaRuleKind.Aoe, new CircleTemplate(10)),
        new("AvalancheAxe2", [21144], BozjaRuleKind.Aoe, new CircleTemplate(10)),
        new("AvalancheAxe3", [21143], BozjaRuleKind.Aoe, new CircleTemplate(10)),
        new("OvercomeAllOdds", [21130], BozjaRuleKind.Aoe, new FanTemplate(60, 2f * (15f * (MathF.PI / 180f))), MaxCasts: 1),
        new("Soulflash", [21136], BozjaRuleKind.Aoe, new CircleTemplate(4)),
        new("EtesianAxe", [21147], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 15),
        new("Soulflash2", [21137], BozjaRuleKind.Aoe, new CircleTemplate(8)),
        new("GroundbreakerExaflares", [21563, 21151], BozjaRuleKind.Artillery, new CircleTemplate(6)),
        new("GroundbreakerCone", [21153], BozjaRuleKind.Aoe, new FanTemplate(40, 2f * (45f * (MathF.PI / 180f)))),
        new("GroundbreakerDonut", [21157], BozjaRuleKind.Aoe, new DonutTemplate(5, 20)),
        new("GroundbreakerCircle", [21155], BozjaRuleKind.Aoe, new CircleTemplate(15)),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 932);
}
