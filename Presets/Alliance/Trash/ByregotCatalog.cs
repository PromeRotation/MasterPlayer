using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ByregotCatalog
{
    internal static readonly BozjaDefinition Definition = new("A11Byregot", "比尔格", 0x390B, 0,
        ByregotArena.OriginalCenter, new RectangleTemplate(49, 49).Resolve(ByregotArena.OriginalCenter, 0, null),
        [
            new("ArenaChanges", [29046], BozjaRuleKind.Artillery),
            new("ByregotWard", [29045], BozjaRuleKind.DahuBait, new FanTemplate(10, MathF.PI / 2)),
            new("ByregotStrikeJump", [29274, 29031], BozjaRuleKind.Aoe, new CircleTemplate(8), GroupedFinish: true),
            new("ByregotStrikeKnockback", [29029], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 18),
            new("ByregotStrikeCone", [29029, 29032], BozjaRuleKind.Artillery),
            new("DestroySideTiles", [29044], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 50)),
            new("HammersCells", [29044], BozjaRuleKind.Artillery),
            new("HammersLevinforge", [29042], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 50)),
            new("HammersSpire", [29040], BozjaRuleKind.Artillery),
            new("Reproduce", [29037, 28749, 29038, 28750], BozjaRuleKind.Artillery, new CircleTemplate(7)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 24.5f, Territory: 1054);
}
