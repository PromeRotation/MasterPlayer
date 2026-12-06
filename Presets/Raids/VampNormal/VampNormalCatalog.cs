using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class VampNormalCatalog
{
    internal static readonly BozjaDefinition Definition = new("VampNormal", "重量级1·致命美人", 0x4ADC, 0,
        new(100, 0, 100), new RectangleGeometry(new(100, 0, 100), 0, 40, 40),
        [
            new("ArenaChanges", [45875, 45877], BozjaRuleKind.Artillery),
            new("KillerVoice", [45921], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("HalfMoon", [45910, 45911, 45906, 45907, 45912, 45913, 45908, 45909], BozjaRuleKind.Aoe,
                new FanTemplate(64, MathF.PI), GroupedFinish: true, MaxCasts: 1, ExpectedNumCasters: 2),
            new("VampStomp", [45899], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("Hardcore", [45915], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("Hardcore2", [45916], BozjaRuleKind.Spread, new CircleTemplate(15)),
            new("FlayingFry", [45923], BozjaRuleKind.Spread, new CircleTemplate(5)),
            new("CoffinFiller", [45878, 45879, 45880], BozjaRuleKind.Aoe,
                RayRectangleTemplate.Symmetric(5, 32), GroupedFinish: true, MaxCasts: 2),
            new("PenetratingPitch", [45925], BozjaRuleKind.Stack, new CircleTemplate(5),
                MinStackSize: 2, MaxStackSize: 4),
            new("BlastBeat", [45901], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("DeadWake", [45877], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20, 10)),
            new("BrutalRain", [], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 2, MaxStackSize: int.MaxValue),
            new("CrowdKill", [45886], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("PulpingPulse", [45894], BozjaRuleKind.Aoe, new CircleTemplate(5)),
            new("AetherlettingHit", [45896], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("AetherlettingCross", [45897], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40, 3)),
            new("InsatiableThirst", [45892], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Plummet", [45883], BozjaRuleKind.Tower, new CircleTemplate(3), TowerMinSoakers: 1, TowerMaxSoakers: 1),
            new("NeckBiter", [], BozjaRuleKind.Artillery, EnemyOid: 0x4AE5),
            new("CoffinMaker", [], BozjaRuleKind.Artillery, EnemyOid: 0x4AE6),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1320);
}
