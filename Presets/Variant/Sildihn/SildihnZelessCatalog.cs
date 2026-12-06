using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class SildihnZelessCatalog
{
    internal static readonly BozjaDefinition Definition = new("V14ZelessGah", "希拉狄哈水道·鬼阴火 泽雷斯·夏", 0x39A9, 0,
        new(289, 0, -105), new RectangleGeometry(new(289, 0, -105), 0, 49, 59),
        [
            new("ArenaChange", [29870], BozjaRuleKind.CastCounter),
            new("ArcaneFont", [29839, 29861], BozjaRuleKind.CastCounter),
            new("InfernGale", [29859], BozjaRuleKind.CastCounter),
            new("InfernWellAOE", [29866], BozjaRuleKind.CastCounter),
            new("InfernWellPull", [29864], BozjaRuleKind.CastCounter),
            new("TrespassersPyre", [], BozjaRuleKind.CastCounter),
            new("BallOfFire", [29839, 29861, 29858, 29863], BozjaRuleKind.CastCounter),
            new("PureFire", [29856], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("CastShadow", [29851, 29853], BozjaRuleKind.Aoe, new FanTemplate(50, MathF.PI / 6),
                GroupedFinish: true, MaxCasts: 6, ExpectedNumCasters: 12),
            new("FiresteelFracture", [29868], BozjaRuleKind.CastCounter),
            new("ShowOfStrength", [29870], BozjaRuleKind.Raidwide, GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 29.5f, Territory: 1069);
}
