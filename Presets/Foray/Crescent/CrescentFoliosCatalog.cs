using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentFoliosCatalog
{
    internal static readonly BozjaDefinition Definition = new("CE214ForbiddenFolios", "禁书化形——古术魔典",
        0x4BD3, 52, new(659, 0, 659), new CircleGeometry(new(659, 0, 659), 24),
    [
        new("BasicAOEs", [0xB8C5, 0xB8C9, 0xB8CB, 0xB8DD], BozjaRuleKind.Artillery),
        new("CoverToCoverSequence", [0xB8C6, 0xB8C7], BozjaRuleKind.Artillery),
        new("ThunderII", [0xB8DC], BozjaRuleKind.Artillery),
        new("HorizontalRule", [0xB8CA], BozjaRuleKind.Artillery),
        new("KnowledgeSectors", [0xB8D0, 0xC57E, 0xB8CD, 0xC57B, 0xB8D4, 0xB8D1, 0xC57F,
            0xB8CE, 0xC57C, 0xB8D5, 0xB8CF, 0xC57D, 0xB8CC, 0xC57A, 0xB8D2, 0xC580, 0xC2D7, 0xC581], BozjaRuleKind.Artillery),
        new("UnboundInk", [0xC154], BozjaRuleKind.Aoe, new CircleTemplate(9)),
        new("BookDropTower", [0xB8DA], BozjaRuleKind.Tower, new CircleTemplate(3), TowerMinSoakers: 1, TowerMaxSoakers: 2),
        new("Marginalia", [0xB8E0], BozjaRuleKind.Raidwide, GlobalHint: true),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 24, Territory: 1346);

    internal static GeometryTemplate? BasicShape(uint action) => action switch
    {
        0xB8C5 => new CircleTemplate(15),
        0xB8C9 => new DungeonCrossTemplate(25, 5),
        0xB8CB => new CircleTemplate(4),
        0xB8DD => new FanTemplate(60, 45f * (MathF.PI / 180f)),
        _ => null,
    };
}
