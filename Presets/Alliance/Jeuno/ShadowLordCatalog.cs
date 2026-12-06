using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ShadowLordCatalog
{
    internal static readonly BozjaDefinition Definition = new("A14ShadowLord", "朱诺：第一巡行4·暗之王", 0x4657, 0,
        new(150f, 0f, 800f), BozjaEncounter.ShadowLordDefaultArena,
        [
            new("UmbraSmash", [40797, 40798, 40799, 40800, 40788, 40801], BozjaRuleKind.Artillery),
            new("Implosion", [40774, 40775, 40776, 40777], BozjaRuleKind.Artillery),
            new("GigaSlash", [40766, 40767, 42020, 42021, 42022, 42023, 40768, 40769, 40770, 40771, 42024, 42025, 42027, 42028, 42029, 42030], BozjaRuleKind.Artillery),
            new("DamningStrikes", [40792, 41110, 41111], BozjaRuleKind.Artillery),
            new("CthonicFury", [40778, 40779], BozjaRuleKind.Artillery),
            new("BurningCourtMoatKeepBattlements", [40780, 40781, 40782, 40783], BozjaRuleKind.Artillery),
            new("DarkNebula", [41532, 40785], BozjaRuleKind.Artillery),
            new("EchoesOfAgony", [41899], BozjaRuleKind.Artillery),
            new("BindingSigil", [41513, 41514], BozjaRuleKind.Artillery),
            new("UnbridledRage", [], BozjaRuleKind.Artillery),
            new("DoomArc", [40806], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("DarkNova", [41335], BozjaRuleKind.Spread, new CircleTemplate(6f)),
            new("Teleport", [40810], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 30f, Territory: 1248);
}
