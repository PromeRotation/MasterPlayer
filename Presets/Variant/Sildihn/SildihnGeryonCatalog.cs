using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class SildihnGeryonCatalog
{
    internal static readonly uint[] Actions =
        [29896, 29897, 29898, 29899, 29900, 29901, 29902, 29903, 29904, 29905, 29906, 29908, 29909, 29910, 29911, 29912, 29913, 29914];
    internal static readonly BozjaDefinition Definition = new("V11Geryon", "希拉狄哈水道·征服者 革律翁", 0x398B, 0,
        new(0, 0, 0), new RectangleGeometry(default, 0, 39, 39),
        [
            new("ArenaChanges", [29903], BozjaRuleKind.CastCounter),
            new("Explosion", Actions, BozjaRuleKind.CastCounter),
            new("Gigantomill", [29897, 29898, 29899], BozjaRuleKind.CastCounter),
            new("SubterraneanShudderColossalLaunch", [29896, 29906], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("ColossalStrike", [29903], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("ColossalCharge", [29900, 29901], BozjaRuleKind.Charge, RayRectangleTemplate.Symmetric(14, 40)),
            new("ColossalSlam", [29904], BozjaRuleKind.CastCounter),
            new("ColossalSwing", [29905], BozjaRuleKind.Aoe, new FanTemplate(60, MathF.PI)),
            new("RunawaySludge", [29910], BozjaRuleKind.CastCounter),
            new("Shockwave", [29902], BozjaRuleKind.CastCounter),
            new("Intake", [29913], BozjaRuleKind.CastCounter),
            new("RollingBoulder", [29914], BozjaRuleKind.CastCounter),
            new("SuddenlySewage", [29912], BozjaRuleKind.CastCounter),
            new("RunawayRunoff", [29911], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: 1069);
}
