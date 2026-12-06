using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class MustadioCatalog
{
    internal static readonly Vector3 Center = new(600, 0, 290);
    internal const float ROTATION = 45f * (MathF.PI / 180f);
    internal static readonly BozjaDefinition Definition = new("A31Mustadio", "机工士姆斯塔迪奥", 0x25B7, 0,
        Center, new RectangleGeometry(Center, ROTATION, 60, 60),
        [
            new("EnergyBurst", [14139], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("ArmShot", [14137], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("LegShot", [], BozjaRuleKind.Artillery, new CircleTemplate(3)),
            new("LeftHandgonne", [14143], BozjaRuleKind.Aoe, new FanTemplate(30, 210f * (MathF.PI / 180f))),
            new("RightHandgonne", [14142], BozjaRuleKind.Aoe, new FanTemplate(30, 210f * (MathF.PI / 180f))),
            new("SatelliteBeam", [14145], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30, 30)),
            new("Compress", [14144], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(15, 100)),
            new("BallisticSpread", [14147], BozjaRuleKind.Spread, new CircleTemplate(6)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 826);
}
