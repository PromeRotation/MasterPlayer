using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class InfernalShadowCatalog
{
    internal static readonly BozjaDefinition Definition = new("InfernalShadow", "炎影伊弗利特", 0x3FE4, 0,
        default, new CircleGeometry(default, 20),
        [
            new("VulcanBurst", [35044], BozjaRuleKind.Raidwide, GlobalHint: true, Hint: "Time your dodge correctly"),
            new("Pyrosault", [35054], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("Incinerate", [36051], BozjaRuleKind.Spread, new CircleTemplate(5)),
            new("SpreadingFire", [36247, 36248, 36249, 36250], BozjaRuleKind.Artillery),
            new("SmolderingClaw", [34792], BozjaRuleKind.Aoe, new FanTemplate(40, 150 * (MathF.PI / 180))),
            new("TailStrike", [35048], BozjaRuleKind.Aoe, new FanTemplate(40, 150 * (MathF.PI / 180))),
            new("CrimsonRush", [35038], BozjaRuleKind.Charge, RayRectangleTemplate.Symmetric(20, 1)),
            new("Fireball", [36050], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("CrimsonStreak", [35060], BozjaRuleKind.Artillery),
            new("Hellfire", [35080], BozjaRuleKind.Artillery),
            new("FireRampageCleave", [35084, 35086], BozjaRuleKind.Artillery),
            new("FieryRampageCircle", [35088], BozjaRuleKind.Aoe, new CircleTemplate(16)),
            new("FieryRampageRaidwide", [35090], BozjaRuleKind.Raidwide, GlobalHint: true, Hint: "Time your dodge correctly"),
            new("Eruption", [36052], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("Eruption2", [36257, 36260, 36263], BozjaRuleKind.Artillery),
            new("BurningStrike", [35064], BozjaRuleKind.Artillery),
            new("SearingStomp", [35046, 36130], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1166);
}
