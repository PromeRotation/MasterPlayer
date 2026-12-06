using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class Duel4DabogCatalog
{
    private static readonly Vector3 Center = new(250f, 0f, 710f);

    internal static readonly BozjaDefinition Definition = new("Duel4Dabog", "惨无人道的强化兵——超级调整兵达波格", 0x3261, 19,
        Center, new CircleGeometry(Center, 20f),
        [
            new("RightArmBlasterFragment", [24265], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6f, 100f)),
            new("RightArmBlasterBoss", [24266], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6f, 100f)),
            new("LeftArmSlash", [24267], BozjaRuleKind.Aoe, new FanTemplate(10f, MathF.PI)),
            new("LeftArmWave", [24269], BozjaRuleKind.Aoe, new CircleTemplate(24f)),
            new("RightArmRayNormal", [24271], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("LeftArmMetalCutterAOE", [24253, 24254], BozjaRuleKind.Artillery),
            new("LeftArmMetalCutterKnockbackShort", [24251, 24261], BozjaRuleKind.Artillery),
            new("LeftArmMetalCutterKnockbackLong", [24251, 24261], BozjaRuleKind.Artillery),
            new("RightArmCometShort", [24258], BozjaRuleKind.Artillery),
            new("RightArmCometLong", [24259], BozjaRuleKind.Artillery),
            new("RightArmRayBuffed", [24273], BozjaRuleKind.Artillery),
            new("RightArmRayVoidzone", [24275], BozjaRuleKind.Artillery),
        ], PullRadius: 20f, SampleRadius: 20f, Territory: BozjaCatalog.ZADNOR_TERRITORY);
}
