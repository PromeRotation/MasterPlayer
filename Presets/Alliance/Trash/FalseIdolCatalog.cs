using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class FalseIdolCatalog
{
    internal static readonly BozjaDefinition Definition = new("A35FalseIdol", "伪造的神明", 0x318D, 0,
        FalseIdolArena.OriginalCenter, FalseIdolArena.PhaseOneBounds.Resolve(FalseIdolArena.OriginalCenter),
        [
            new("MagicalInterference", [23509], BozjaRuleKind.Artillery),
            new("LighterNoteBait", [], BozjaRuleKind.Artillery),
            new("LighterNoteExaflare", [23513, 23514], BozjaRuleKind.Artillery),
            new("MadeMagic", [23510, 23511], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30, 50), GroupedFinish: true),
            new("ScreamingScoreEminence", [23517, 23541, 24021], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("ScatteredMagic", [23519], BozjaRuleKind.Aoe, new CircleTemplate(4)),
            new("DarkerNote", [23516], BozjaRuleKind.CircleBait, new CircleTemplate(6)),
            new("ArenaChanges", [23565, 23537, 23540], BozjaRuleKind.Artillery),
            new("Distortion", [23531, 23532], BozjaRuleKind.Artillery),
            new("UnevenFooting", [23522], BozjaRuleKind.Artillery),
            new("Crash", [23525], BozjaRuleKind.Artillery),
            new("HeavyArms1", [23535], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(100, 44)),
            new("HeavyArms2", [23533], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(12, 100)),
            new("ShockwaveKB", [23538], BozjaRuleKind.Artillery),
            new("Towerfall", [23538, 23539, 23540], BozjaRuleKind.Artillery),
            new("Energy", [23528], BozjaRuleKind.Artillery, new BozjaCapsuleTemplate(1, 3)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 24.5f, Territory: 966);
}
