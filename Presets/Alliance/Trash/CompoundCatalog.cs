using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CompoundCatalog
{
    internal static readonly Vector3 Center = new(200, 0, -700);
    internal static readonly BozjaDefinition Definition = new("A24TheCompound2P", "融合的人偶群", 0x2EC4, 0,
        Center, new RectangleGeometry(Center, 0, 60, 60),
        [
            new("MechanicalLaceration", [20920], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("MechanicalDissection", [20915], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(11, 85)),
            new("MechanicalDecapitation", [20916], BozjaRuleKind.Aoe, new DonutTemplate(8, 43)),
            new("MechanicalContusionAOE", [20919], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("MechanicalContusionSpread", [20918], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("IncongruousSpin", [20914], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(150, 80)),
            new("MechanicalLacerationPhaseChange", [21461], BozjaRuleKind.CompoundKnockback),
            new("CentrifugalSlice", [20912], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("PrimeBladeCircle", [21535], BozjaRuleKind.Aoe, new CircleTemplate(20)),
            new("PrimeBladeRect", [21536], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20, 85)),
            new("PrimeBladeDonut", [21537], BozjaRuleKind.Aoe, new DonutTemplate(8, 43)),
            new("RelentlessSpiral", [20906], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("PrimeBladeTransfer", [20888, 20889, 20890], BozjaRuleKind.CompoundTransfer),
            new("RelentlessSpiralTransfer", [20939], BozjaRuleKind.CompoundTransfer),
            new("ThreePartsDisdainStack", [20891], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 24),
            new("ThreePartsDisdainKnockback", [20891, 20892, 20893], BozjaRuleKind.CompoundKnockback),
            new("R012LaserAOE", [20911], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("R012LaserSpread", [20910], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("R012LaserTB", [20909], BozjaRuleKind.CircleBait, new CircleTemplate(6)),
            new("R011Laser", [20901, 21531], BozjaRuleKind.CompoundTransfer),
            new("EnergyCompression", [20903], BozjaRuleKind.Tower, new CircleTemplate(5)),
            new("FourPartsResolveCircle", [20895], BozjaRuleKind.CircleBait, new CircleTemplate(6)),
            new("FourPartsResolveRect", [20896], BozjaRuleKind.SeekerIconBait, RayRectangleTemplate.Symmetric(12, 85)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 917);
}
