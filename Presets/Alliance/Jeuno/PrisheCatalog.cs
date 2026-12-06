using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class PrisheCatalog
{
    internal static readonly BozjaDefinition Definition = new("A11Prishe", "朱诺：第一巡行1·遥远的咒缚 普利修", 0x4673, 0,
        new(800f, 0f, 400f), BozjaEncounter.PrisheDefaultArena,
        [
            new("ArenaChanges", [], BozjaRuleKind.Artillery),
            new("CrystallineThornsHint", [], BozjaRuleKind.Artillery),
            new("Banishga", [40935], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("BanishgaIV", [40954], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("BanishStorm", [], BozjaRuleKind.Artillery),
            new("Explosion", [40955], BozjaRuleKind.Artillery),
            new("KnuckleSandwich", [40939, 40940, 40941, 40942, 40943, 40944], BozjaRuleKind.Artillery),
            new("AsuranFists", [40956], BozjaRuleKind.Artillery),
            new("AuroralUppercut", [40950, 40951, 40952], BozjaRuleKind.Artillery),
            new("AuroralUppercutHint", [40950, 40951, 40952], BozjaRuleKind.Artillery),
            new("Holy", [40963], BozjaRuleKind.Spread, new CircleTemplate(6f)),
            new("NullifyingDropkick", [40957], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 35f, Territory: 1248);
}
