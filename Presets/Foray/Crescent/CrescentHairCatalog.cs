using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentHairCatalog
{
    internal static readonly BozjaDefinition Definition = new("CE211DoubledTrouble", "魔女复制体——卡洛菲斯提莉二重身", 0x4BB8, 50,
        new(-215, 0, -65), new CircleGeometry(new(-215, 0, -65), 20),
    [
        new("GarroteTargets", [0xB7E1, 0xB7E0, 0xB7E6, 0xB7E2], BozjaRuleKind.Artillery),
        new("CalofisteriAOEs", [0xB7DE, 0xB7E0, 0xB7E6, 0xB7E1, 0xB7E4, 0xB7E5], BozjaRuleKind.Artillery),
        new("DualCuts", [0xC603, 0xC604], BozjaRuleKind.Artillery),
        new("DashingCuts", [0xBF9C, 0xBF9D, 0xB7DA], BozjaRuleKind.Artillery),
        new("MaliciousWeavePulls", [0xB7E0, 0xB7E6], BozjaRuleKind.Artillery),
        new("HairShearsPulls", [0xB7E5, 0xB9EF], BozjaRuleKind.Artillery),
        new("AuraBurst", [0xB7E7], BozjaRuleKind.Raidwide, GlobalHint: true),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1346);

    internal static GeometryTemplate? ShapeFor(uint action) => action switch
    {
        0xB7DE or 0xB7E0 or 0xB7E6 or 0xB7E1 => new CircleTemplate(6),
        0xB7E4 => new CircleTemplate(10),
        0xB7E5 => new DungeonCrossTemplate(60, 2),
        0xC603 or 0xC604 => new FanTemplate(60, MathF.PI),
        _ => null,
    };
}
