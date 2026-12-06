using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class HoneyNormalCatalog
{
    internal static readonly BozjaDefinition Definition = new("HoneyNormal", "轻量级2·蜂蜂小甜心", 0x422A, 0,
        new(100, 0, 100), new CircleGeometry(new(100, 0, 100), 20),
        [
            new("CallMeHoney", [37220], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SweetheartsN", [], BozjaRuleKind.Artillery),
            new("TemptingTwist", [39738, 39740], BozjaRuleKind.Aoe, new DonutTemplate(7, 30), GroupedFinish: true),
            new("HoneyBeeline", [39737, 39739], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(14, 60), GroupedFinish: true),
            new("HoneyedBreeze", [37224], BozjaRuleKind.SeekerIconBait, new FanTemplate(40, 2 * (15 * (MathF.PI / 180)))),
            new("HoneyBLive", [37234], BozjaRuleKind.Artillery),
            new("Heartsore", [37242], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("Heartsick", [39821], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 4, MaxStackSize: 4),
            new("Fracture", [37240], BozjaRuleKind.Tower, new CircleTemplate(4)),
            new("Loveseeker", [39617], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("BlowKiss", [37235], BozjaRuleKind.Aoe, new FanTemplate(40, 2 * (60 * (MathF.PI / 180)))),
            new("HoneyBFinale", [37243], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("DropOfVenom", [37232], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8, MaxStackSize: 8),
            new("SplashOfVenom", [37231], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("Splinter", [37230], BozjaRuleKind.Artillery),
            new("BlindingLove1", [39525], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8, 50), MaxDangerColor: 2),
            new("BlindingLove2", [39526], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8, 50)),
            new("HeartStruck1", [37237], BozjaRuleKind.Aoe, new CircleTemplate(4)),
            new("HeartStruck2", [37238], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("HeartStruck3", [37239], BozjaRuleKind.Aoe, new CircleTemplate(10), MaxCasts: 8),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1227);
}
