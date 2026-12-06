using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Dungeons;

internal static class SirensongCatalog
{
    internal const uint TERRITORY = 1142;
    internal static bool Owns(uint oid) => oid is 0x1AFB or 0x1AFC or 0x1AFE;
    internal static DungeonDefinition[] Create() =>
    [
        new(0x1AFB, "Lugat", p => SirensongArenas.Lugat(p.Y),
        [
            new(8022, 0x1AFB, "AmorphousApplause", new FanTemplate(24.5f, MathF.PI)),
            new(8023, 0x1AFB, "Hydroball", null, "四人分摊"),
            new(8024, 0x1AFB, "SeaSwallowsAll", null, "全屏伤害"),
            new(8025, 0x1AFB, "Overtow", null, "全屏伤害"),
            new(8026, 0x1AFB, "ConcussiveOscillation", new CircleTemplate(7)),
            new(8027, 0x18D6, "ConcussiveOscillation", new CircleTemplate(8)),
        ], [872]),
        new(0x1AFC, "The Governor", p => SirensongArenas.Governor(p.Y),
        [
            new(8030, 0x1AFC, "ShadowFlow", null),
            new(8032, 0x1AFC, "EnterNight", null, "抗击退或远离首领拉断连线"),
            new(8033, 0x1AFC, "ShadowSplit", null),
        ], [872, 8031, 8034, 8029, 8028]),
        new(0x1AFE, "Lorelei", p => SirensongArenas.Lorelei(p.Y),
        [
            new(8041, 0x1AFE, "VirginTears", null),
            new(8037, 0x1AFE, "MorbidAdvance", null, "强制前进：准备面向安全落点"),
            new(8038, 0x1AFE, "MorbidRetreat", null, "强制后退：准备背向安全落点"),
            new(8039, 0x1AFE, "SomberMelody", null, "全屏伤害"),
            new(8040, 0x1AFE, "VoidWaterIII", new CircleTemplate(8)),
        ], [8035, 8036]),
    ];
}
