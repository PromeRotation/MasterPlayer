using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Seventeen source components; model and actual-DLL acceptance is recorded
// in docs/reference/NativeAllianceTrash.spec.md.
internal static class NaldthalCatalog
{
    internal static readonly BozjaDefinition Definition = new("A14Naldthal", "纳尔札尔", 0x3903, 0,
        NaldthalArena.Normal(0).Position, NaldthalArena.Normal(0),
        [
            NaldthalTrialCones.Rule,
            new("HeavensTrialStack", [28959], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8, MaxStackSize: 8),
            new("GoldenTenet", [28955], BozjaRuleKind.Artillery),
            new("StygianTenet", [28957], BozjaRuleKind.CircleBait, new CircleTemplate(3)),
            new("HeatAboveFlamesBelow", [29607, 29609], BozjaRuleKind.Artillery),
            new("FarFlungFire", [29611, 29643, 29723, 29612, 29613], BozjaRuleKind.Artillery),
            new("DeepestPit", [29610, 29642, 29644, 29639, 29640], BozjaRuleKind.Artillery),
            new("OnceAboveEverBelow", [29634, 29637, 29635, 29638], BozjaRuleKind.Artillery, new CircleTemplate(6)),
            new("HellOfFire", [29368, 29370], BozjaRuleKind.Aoe, new FanTemplate(60, 2 * (90f * (MathF.PI / 180f))), GroupedFinish: true),
            new("WaywardSoul", [28944], BozjaRuleKind.Aoe, new CircleTemplate(18), MaxCasts: 3),
            new("FortuneFluxOrder", [28945, 28946, 29577, 29578, 29721, 29722, 29744, 29746, 29747, 29745, 29749, 29748], BozjaRuleKind.Artillery),
            new("FortuneFluxAOE", [], BozjaRuleKind.Artillery),
            new("FortuneFluxKnockback", [], BozjaRuleKind.Artillery),
            new("TippedScales", [29576, 29561], BozjaRuleKind.Artillery),
            new("Twingaze", [28970], BozjaRuleKind.Aoe, new FanTemplate(60, 2 * (15f * (MathF.PI / 180f)))),
            new("MagmaticSpell", [28973], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8, MaxStackSize: 24),
            new("SoulVessel", [], BozjaRuleKind.Artillery, EnemyOid: 0x38A1),
        ], PullRadius: float.PositiveInfinity, SampleRadius: NaldthalArena.NormalRadius, Territory: 1054);
}
