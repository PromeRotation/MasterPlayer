using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentMageCatalog
{
    internal static readonly BozjaDefinition Definition = new("CE210AcceptNoImitators", "拟态使魔——变形法师",
        0x4C77, 63, new(500, 0, -310), new CircleGeometry(new(500, 0, -310), 25),
    [
        new("LethalBoundary", [], BozjaRuleKind.Artillery),
        new("MorphingMageAOEs", [0xBCD5, 0xBCD9, 0xBCDB, 0xBCDC, 0xBCDD, 0xBE16, 0xBE17, 0xC5F5,
            0xBCE2, 0xBCE5, 0xBCE7, 0xBCE8, 0xC64F, 0xBCE9, 0xBCEA, 0xBCEE], BozjaRuleKind.Artillery),
        new("MadeMagic", [0xBCEC], BozjaRuleKind.Artillery),
        new("BlackenedRain", [0xBCCF], BozjaRuleKind.Raidwide, GlobalHint: true),
        new("DarkDealing", [0xBCD1], BozjaRuleKind.DelayedTankbuster),
        new("HellwardBound", [0xBCD7, 0xBCD8], BozjaRuleKind.Artillery),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 25, Territory: 1346);

    internal static GeometryTemplate? ShapeFor(uint action) => action switch
    {
        0xBCD5 => new CircleTemplate(15),
        0xBCD9 => new CircleTemplate(6),
        0xBCDB or 0xBCDC or 0xBCDD or 0xBE16 or 0xBE17 or 0xC5F5 =>
            new FanTemplate(60, 2f * (30f * (MathF.PI / 180f))),
        0xBCE2 => new DonutTemplate(10, 30),
        0xBCE5 or 0xBCE7 => new FanTemplate(60, 2f * (45f * (MathF.PI / 180f))),
        0xBCE8 or 0xC64F => new CircleTemplate(8),
        0xBCE9 => new DonutTemplate(10, 20),
        0xBCEA => new DonutTemplate(16, 30),
        0xBCEE => new DungeonCrossTemplate(60, 8),
        _ => null,
    };
}
