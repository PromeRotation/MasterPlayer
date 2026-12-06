using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class BlackCatNormalCatalog
{
    internal static readonly BozjaDefinition Definition = new("BlackCatNormal", "轻量级1·黑猫", 0x429C, 0,
        new(100, 0, 100), new RectangleGeometry(new(100, 0, 100), 0, 40, 40),
        [
            new("ArenaChanges", [], BozjaRuleKind.Artillery),
            new("ElevateAndEviscerate", [37655], BozjaRuleKind.Artillery),
            new("ElevateAndEviscerateHint", [], BozjaRuleKind.Artillery),
            new("ElevateAndEviscerateImpact", [37655], BozjaRuleKind.Artillery),
            new("BloodyScratch", [37696], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Mouser", [37653, 39275], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(10, 10)),
            new("OneTwoPaw", [37642, 37643, 37645, 37646, 37663, 37664, 37665, 37666], BozjaRuleKind.Artillery,
                new FanTemplate(60, MathF.PI)),
            new("BlackCatCrossing", [37649, 37650], BozjaRuleKind.Artillery,
                new FanTemplate(60, 45f * (MathF.PI / 180f))),
            new("BiscuitMaker", [37706], BozjaRuleKind.Tankbuster, GlobalHint: true, Hint: "Tankbuster"),
            new("Clawful", [37693], BozjaRuleKind.Stack, new CircleTemplate(5), MinStackSize: 8, MaxStackSize: 8),
            new("Shockwave", [37662], BozjaRuleKind.Artillery),
            new("PredaceousPounce", [37682, 37684, 37686, 37688, 37690, 39630, 37683, 37685, 37687, 37689, 37691, 39631],
                BozjaRuleKind.Artillery),
            new("GrimalkinGale", [37695], BozjaRuleKind.Spread, new CircleTemplate(5)),
            new("Overshadow", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1225);
}
