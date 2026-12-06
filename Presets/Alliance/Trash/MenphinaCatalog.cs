using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Native component windows follow the source event state chain.
internal static class MenphinaCatalog
{
    internal static readonly BozjaDefinition Definition = new("A24Menphina", "梅茵菲娜", 0x3D70, 0,
        new(800, 0, 750), new CircleGeometry(new(800, 0, 750), 25),
        [
            new("BlueMoon", [31740], BozjaRuleKind.CastCounter),
            new("FirstBlush", [31676], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(25, 80)),
            new("SilverMirror", [31734], BozjaRuleKind.Aoe, new CircleTemplate(7)),
            new("Moonset", [31690], BozjaRuleKind.Aoe, new CircleTemplate(12)),
            new("LoversBridgeShort", [31677], BozjaRuleKind.Aoe, new CircleTemplate(19)),
            new("LoversBridgeLong", [31678], BozjaRuleKind.Aoe, new CircleTemplate(19)),
            new("CeremonialPillar", [], BozjaRuleKind.Artillery, EnemyOid: 0x3E79),
            new("AncientBlizzard", [32870], BozjaRuleKind.Aoe, new FanTemplate(45, 45f * (MathF.PI / 180f))),
            new("KeenMoonbeam", [31732], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("RiseOfTheTwinMoons", [32868], BozjaRuleKind.CastCounter),
            new("CrateringChill", [31727], BozjaRuleKind.Aoe, new CircleTemplate(20)),
            new("MoonsetRays", [33018], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 4),
            new("MidnightFrostWaxingClaw", [31693, 31694, 31697, 31698, 31709, 31710, 31722, 31723, 31712, 31713], BozjaRuleKind.Artillery),
            new("WinterHalo", [31687, 31711, 31724], BozjaRuleKind.Artillery),
            new("LunarKiss", [31737], BozjaRuleKind.SeekerIconBait, RayRectangleTemplate.Symmetric(6, 60)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 25, Territory: 1118);
}
