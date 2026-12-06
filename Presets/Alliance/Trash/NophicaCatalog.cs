using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class NophicaCatalog
{
    internal static readonly Vector3 Center = new(0, 0, -238);
    internal static readonly BozjaDefinition Definition = new("A21Nophica", "诺菲卡", 0x3D81, 0,
        Center, new CircleGeometry(Center, 34),
        [
            new("ArenaBounds", [], BozjaRuleKind.Artillery),
            new("FloralHaze", [], BozjaRuleKind.Artillery),
            new("SummerShade", [31759], BozjaRuleKind.Aoe, new DonutTemplate(12, 40), GroupedFinish: true),
            new("SpringFlowers", [31760], BozjaRuleKind.Aoe, new CircleTemplate(12), GroupedFinish: true),
            new("ReapersGale", [31758], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8, 72), GroupedFinish: true, MaxCasts: 9),
            new("Landwaker", [31772], BozjaRuleKind.Aoe, new CircleTemplate(10), GroupedFinish: true),
            new("Furrow", [31766], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8),
            new("HeavensEarth", [31779], BozjaRuleKind.CircleBait, new CircleTemplate(5)),
            new("MatronsBreath", [31776, 31777], BozjaRuleKind.Artillery),
            new("SowingCircle", [31764, 31765], BozjaRuleKind.Artillery, new CircleTemplate(5)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 34, Territory: 1118);
}
