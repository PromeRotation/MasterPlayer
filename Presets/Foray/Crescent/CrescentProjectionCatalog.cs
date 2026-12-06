using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentProjectionCatalog
{
    private static readonly Vector3 companyCenter = DungeonEncounter.QuantizedDungeonPosition(new(680, 0, -280));
    private static readonly Vector3 moltCenter = DungeonEncounter.QuantizedDungeonPosition(new(-570, 0, -160));
    private static readonly GeometryTemplate cone = new FanTemplate(40, 2f * (30f * (MathF.PI / 180f)));
    internal static readonly BozjaDefinition[] Definitions =
    [
        new("CE109CompanyOfStone", "石制骑士团", 0x471E, 40, companyCenter, new CircleGeometry(companyCenter, 20),
        [
            new("LineOfFireSpiritSlingCageOfFire", [41817, 41818, 41825, 41834], BozjaRuleKind.Artillery),
            new("KnuckleCrusher", [41819], BozjaRuleKind.Artillery),
            new("KnuckleDown", [41820, 41821], BozjaRuleKind.Artillery, Hint: "Raidwide x4"),
            new("SpinningSiege", [41822, 41823, 41824], BozjaRuleKind.Artillery),
            new("Moatmaker", [41827], BozjaRuleKind.Aoe, new CircleTemplate(9)),
            new("BlastKnuckles", [41826], BozjaRuleKind.Artillery),
            new("DualfistFlurry", [41828], BozjaRuleKind.Artillery, new CircleTemplate(6)),
            new("BarefistedDeath", [41830], BozjaRuleKind.TimedCastHint, Hint: "Enrage!"),
        ], PullRadius: 25, SampleRadius: 20, Territory: 1252),
        new("CE110FlameOfDusk", "昏暗妖魂——鬼火苗", 0x46D1, 47, moltCenter, new CircleGeometry(moltCenter, 20),
        [
            new("MoltKB", [41397], BozjaRuleKind.Artillery),
            new("MoltAOEs", [41377, 41374, 41379, 42034, 42032, 42035, 42033], BozjaRuleKind.Artillery),
            new("DreadDive", [41380], BozjaRuleKind.DelayedTankbuster),
            new("Lamplight", [41381, 41744], BozjaRuleKind.Artillery),
        ], PullRadius: 25, SampleRadius: 20, Territory: 1252),
        new("CE111SharkAttack", "传说中的鲨鱼——尼姆瓣齿鲨", 0x4704, 41,
            CrescentProjectionArenas.SharkCenter, CrescentProjectionArenas.Shark,
        [
            new("TidalGuillotine", [41723, 41722], BozjaRuleKind.Artillery),
            new("OpenWaterInside", [41686, 41687], BozjaRuleKind.Artillery),
            new("OpenWaterOutside", [41686, 41687], BozjaRuleKind.Artillery),
            new("PelagicCleaverHydrocleave", [43149, 41970], BozjaRuleKind.Aoe,
                new FanTemplate(50, 2f * (30f * (MathF.PI / 180f))), GroupedFinish: true, MaxDangerColor: 1),
            new("MarineMayhem", [41689, 41691], BozjaRuleKind.Artillery),
        ], PullRadius: 20, SampleRadius: CrescentProjectionArenas.SharkRadius, Territory: 1252),
        new("CE112EternalWatch", "城塞守卫——复原狮像", 0x46CC, 46,
            CrescentProjectionArenas.WatchCenter, CrescentProjectionArenas.Watch,
        [
            new("AncientStoneAncientAeroIIISlow", [41292, 41293], BozjaRuleKind.Aoe, cone,
                GroupedFinish: true, MaxDangerColor: 2, MaxCasts: 4),
            new("AncientHoly", [41284], BozjaRuleKind.Aoe, new CircleTemplate(26)),
            new("RadiantWave", [41279, 41345], BozjaRuleKind.Artillery),
            new("Scratch", [41301], BozjaRuleKind.DelayedTankbuster),
            new("HolyBlaze", [41297], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5, 60)),
            new("WindStoneLightSurge", [41287, 41292, 41289, 41293, 41284, 41295, 41296, 41294], BozjaRuleKind.Artillery),
            new("AncientStoneAncientAeroIIIFast", [41287, 41289], BozjaRuleKind.Aoe, cone, GroupedFinish: true),
        ], PullRadius: 25, SampleRadius: CrescentProjectionArenas.WatchRadius, Territory: 1252),
    ];
}
