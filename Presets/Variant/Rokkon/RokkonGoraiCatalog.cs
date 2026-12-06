using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class RokkonGoraiCatalog
{
    internal static readonly BozjaDefinition Definition = new("V23Gorai", "六根山·铁鼠豪雷", 0x3F5C, 0,
        new(741, 0, -190), new RectangleGeometry(new(741, 0, -190), 0, 40, 40),
        [
            new("ArenaChange", [34048], BozjaRuleKind.CastCounter),
            new("PureShock", [34030], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("HumbleHammer", [34039], BozjaRuleKind.Aoe, new CircleTemplate(3)),
            new("Thundercall", [34036, 34037], BozjaRuleKind.CastCounter),
            new("WorldlyPursuit", [34042, 34043, 34044], BozjaRuleKind.CastCounter),
            new("FightingSpirits", [34041], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("BiwaBreaker", [34045], BozjaRuleKind.Raidwide, Hint: "Raidwide x5", GlobalHint: true),
            new("ImpurePurgation", [34023, 34024], BozjaRuleKind.Aoe,
                new FanTemplate(60, 45f * (MathF.PI / 180)), GroupedFinish: true, MaxCasts: 4, ExpectedNumCasters: 8),
            new("StringSnap", [34026, 34027, 34028], BozjaRuleKind.CastCounter),
            new("SpikeOfFlameAOE", [34021], BozjaRuleKind.Aoe, new CircleTemplate(5)),
            new("FlameAndSulphur", [34008, 34009, 34010, 34011, 34013, 34014], BozjaRuleKind.CastCounter),
            new("TorchingTorment", [34047], BozjaRuleKind.CircleBait, new CircleTemplate(6)),
            new("MalformedPrayer", [34018], BozjaRuleKind.CastCounter),
            new("Unenlightenment", [34048, 34049], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1137);
}
