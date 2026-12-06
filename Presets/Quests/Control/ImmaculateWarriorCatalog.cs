using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ImmaculateWarriorCatalog
{
    internal static readonly BozjaDefinition Definition = new("ImmaculateWarrior", "不朽的搭档·无罪战士",
        0x29E1, 0, new(-247, 0, 688.5f), new CircleGeometry(new(-247, 0, 688.5f), 19.5f),
        [
            new("Overcome", [17088], BozjaRuleKind.Aoe, new FanTemplate(8.5f, 2f * (60f * (MathF.PI / 180f)))),
            new("SanctifiedFireII", [], BozjaRuleKind.CircleBait, new CircleTemplate(5)),
            new("FireVoidzone", [17188], BozjaRuleKind.Artillery, new CircleTemplate(5)),
            new("MythrilCycloneDonut", [17207], BozjaRuleKind.Aoe, new DonutTemplate(8, 20)),
            new("MythrilCycloneKB", [17087], BozjaRuleKind.AllianceKnockback,
                KnockbackDistance: 18, KnockbackStopAtWall: true),
            new("SanctifiedMeltdown", [17323], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("UncloudedAscension", [17335], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("ThePathOfLight", [17230], BozjaRuleKind.Aoe, new CircleTemplate(15)),
            new("InquisitorsBlade", [17095], BozjaRuleKind.Aoe, new FanTemplate(40, MathF.PI)),
            new("RainOfLight", [17082], BozjaRuleKind.Aoe, new CircleTemplate(4)),
            new("ArrowOfFortitude", [17211], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8, 30)),
            new("BodkinVolley", [17189], BozjaRuleKind.Stack, new CircleTemplate(5), MinStackSize: 1),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: 871);
}
