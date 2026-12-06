using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class BruteNormalCatalog
{
    internal static readonly BozjaDefinition Definition = new("BruteNormal", "中量级3·野蛮恨心", 0x4781, 0,
        new(100, 0, 100), BruteNormalArena.DefaultAt(new(100, 0, 100)),
        [
            new("ArenaChanges", [], BozjaRuleKind.Artillery),
            new("BrutalImpactRevengeOfTheVines1NeoBombarianSpecial", [42265, 42307, 42287], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("BrutishSwingCircle2", [42270], BozjaRuleKind.Aoe, new CircleTemplate(12)),
            new("BrutishSwingDonut", [42271], BozjaRuleKind.Aoe, new DonutTemplate(9, 60)),
            new("BrutishSwingCone", [42293, 42317], BozjaRuleKind.Aoe, new FanTemplate(25, MathF.PI), GroupedFinish: true),
            new("BrutishSwingDonutSegment", [42303, 42319], BozjaRuleKind.Aoe,
                new PtDonutSectorTemplate(22, 88, MathF.PI), GroupedFinish: true),
            new("NeoBombarianSpecialKB", [42287], BozjaRuleKind.Artillery),
            new("SporeSac", [42282], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("Pollen", [42283], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("Powerslam", [42312], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("ItCameFromTheDirt", [42279], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("TheUnpotted", [42280], BozjaRuleKind.Aoe, new FanTemplate(60, 30 * (MathF.PI / 180))),
            new("CrossingCrosswinds", [43276], BozjaRuleKind.Aoe, new DungeonCrossTemplate(50, 5)),
            new("CrossingCrosswindsHint", [43276], BozjaRuleKind.Interrupt),
            new("WindingWildwinds", [43275], BozjaRuleKind.Aoe, new DonutTemplate(5, 60)),
            new("WindingWildwindsHint", [43275], BozjaRuleKind.Interrupt),
            new("Explosion", [42286], BozjaRuleKind.Aoe, new CircleTemplate(25), MaxCasts: 2, MaxDangerColor: 1),
            new("GlowerPower", [43339], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(14, 65)),
            new("ElectrogeneticForce", [42311], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("LashingLariat", [42322, 42324], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(32, 70), GroupedFinish: true),
            new("Slaminator", [42328], BozjaRuleKind.Tower, new CircleTemplate(8), TowerMinSoakers: 8, TowerMaxSoakers: 8),
            new("PulpSmash", [], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8, MaxStackSize: 8),
            new("Sporesplosion", [42309], BozjaRuleKind.Aoe, new CircleTemplate(8), MaxCasts: 12, MaxDangerColor: 6),
            new("AbominableBlink", [43154], BozjaRuleKind.Artillery),
            new("QuarrySwamp", [42285], BozjaRuleKind.Artillery),
            new("BrutalSmashTB", [42272, 42273], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1260);
}
