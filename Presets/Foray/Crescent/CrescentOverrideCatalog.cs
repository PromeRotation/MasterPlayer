using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentOverrideCatalog
{
    private static readonly Vector3 noiseCenter = DungeonEncounter.QuantizedDungeonPosition(new(461, 0, -363));
    internal static readonly BozjaDefinition[] Definitions =
    [
        new("CE104NoiseComplaint", "厌鸟巨兽——进化加鲁拉", 0x469E, 44,
            noiseCenter, new CircleGeometry(noiseCenter, 23),
        [
            new("LightningCrossingMammothBoltEpicenterShock", [41186, 41187, 41184], BozjaRuleKind.Artillery),
            new("Heave", [43262, 41180], BozjaRuleKind.Aoe,
                new FanTemplate(60, 2f * (60f * (MathF.PI / 180f))), GroupedFinish: true),
            new("Squash", [41189], BozjaRuleKind.DelayedTankbuster),
            new("AgitatedGroan", [41188, 41190], BozjaRuleKind.Artillery),
            new("RushingRumbleRampage", [41179], BozjaRuleKind.Artillery),
        ], PullRadius: 23, SampleRadius: 23, Territory: 1252),
        new("CE105CrawlingDeath", "潜影撕裂者——死亡爪", 0x46C4, 36,
            new(681, 0, 534), new RectangleGeometry(new(681, 0, 534), 0, 42, 42),
        [
            new("Clawmarks", [41309, 41310, 41311, 41315, 41316, 41317], BozjaRuleKind.Artillery),
            new("ClawingShadow", [], BozjaRuleKind.Artillery),
            new("Crosshatch", [41324, 41331, 41323, 41330], BozjaRuleKind.Artillery),
            new("TheGripOfPoison", [41333, 41334], BozjaRuleKind.Artillery, Hint: "Raidwide + bleed"),
            new("DirtyNails", [41332], BozjaRuleKind.Tankbuster, GlobalHint: true),
        ], PullRadius: 21, SampleRadius: 21, SquarePull: true, Territory: 1252),
        new("CE107Unbridled", "愤怒的人造人——新月狂战士", 0x4703, 35,
            CrescentOverrideArena.Center, CrescentOverrideArena.Starting,
        [
            new("ArenaChange", [30788], BozjaRuleKind.Artillery),
            new("BoilOverChanneledHeightenedRage", [30789, 30791, 37815], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("WhiteHotRage", [37800], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("HeatedOutburst", [37804], BozjaRuleKind.Aoe, new CircleTemplate(13),
                GroupedFinish: true, RiskyWithSecondsLeft: 4d),
            new("ScathingSweep", [42691], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(60, 60)),
            new("HoppingMad", [37323, 30872, 30873, 37041], BozjaRuleKind.Artillery),
        ], PullRadius: 30, SampleRadius: 29.5f, Territory: 1252),
    ];
}
