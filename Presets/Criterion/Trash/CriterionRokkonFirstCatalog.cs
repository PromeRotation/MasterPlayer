using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CriterionRokkonFirstCatalog
{
    internal static readonly BozjaDefinition[] Definitions = [Create(false), Create(true)];
    internal static uint[] Trash(bool savage) => savage
        ? [0x3FA2, 0x3F9C, 0x3F9B, 0x3F9A, 0x3F9D]
        : [0x3FA0, 0x3F96, 0x3F95, 0x3F94, 0x3F97];

    private static BozjaDefinition Create(bool savage)
    {
        var prefix = savage ? "S" : "N";
        var offset = savage ? 18u : 0u;
        var center = new Vector3(0, 0, -5);
        // Exact resolved source contour, in source relative coordinates.
        var arena = new AllianceArenaGeometry(center,
        [
            new(4.5f, -24.5f), new(4.5f, -14.5f), new(19.5f, -14.5f), new(19.5f, 24.5f),
            new(-19.5f, 24.5f), new(-19.5f, -14.5f), new(-4.5f, -14.5f), new(-4.5f, -24.5f),
        ]);
        BozjaRule Aoe(string name, uint action, GeometryTemplate shape)
            => new(prefix + name, [action + offset], BozjaRuleKind.Aoe, shape);
        return new("C020" + prefix + "Trash1",
            (savage ? "零式异闻六根山" : "异闻六根山") + "·第一组杂兵",
            savage ? 0x3FA2u : 0x3FA0u, 0, center, arena,
            [
                Aoe("Tornado", 34395, new CircleTemplate(6)),
                Aoe("ScytheTail", 34394, new CircleTemplate(10)),
                new(prefix + "Twister", [34392 + offset], BozjaRuleKind.Stack, new CircleTemplate(8), MinStackSize: 4, MaxStackSize: 4),
                new(prefix + "Crosswind", [34393 + offset], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 25),
                Aoe("BloodyCaress", 34391, new FanTemplate(12, 2 * (60f * (MathF.PI / 180f)))),
                Aoe("DisciplesOfLevin", 34390, new CircleTemplate(10)),
                new(prefix + "BarrelingSmash", [34387 + offset], BozjaRuleKind.Rush, RayRectangleTemplate.Symmetric(7, 1)),
                new(prefix + "Howl", [34388 + offset], BozjaRuleKind.Raidwide, GlobalHint: true),
                Aoe("MasterOfLevin", 34389, new DonutTemplate(5, 30)),
                new(prefix + "RightSwipe", [savage ? 34440u : 34437u], BozjaRuleKind.Aoe, new FanTemplate(60, MathF.PI)),
                new(prefix + "LeftSwipe", [savage ? 34441u : 34438u], BozjaRuleKind.Aoe, new FanTemplate(60, MathF.PI)),
            ], PullRadius: float.PositiveInfinity, SampleRadius: 24.5f, Territory: savage ? 1156u : 1155u);
    }
}
