using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class SildihnSilkieCatalog
{
    internal static readonly BozjaDefinition Definition = new("V12Silkie", "希拉狄哈水道·羽衣精", 0x39EF, 0,
        new(-335, 0, -155), new RectangleGeometry(new(-335, 0, -155), 0, 59, 59),
        [
            new("ArenaChange", [30508], BozjaRuleKind.CastCounter),
            new("DustBluster", [30532], BozjaRuleKind.CastCounter),
            new("WashOut", [30534], BozjaRuleKind.CastCounter),
            new("SilkenPuff", [], BozjaRuleKind.CastCounter),
            new("BracingDuster", [30521, 30524, 30528], BozjaRuleKind.Aoe, new DonutTemplate(5, 60), GroupedFinish: true),
            new("ChillingDuster", [30520, 30523, 30527], BozjaRuleKind.Aoe, new DungeonCrossTemplate(60, 5), GroupedFinish: true),
            new("SlipperySoap", [30522], BozjaRuleKind.Charge, RayRectangleTemplate.Symmetric(10, 40)),
            new("SpotRemover", [30531], BozjaRuleKind.CastCounter),
            new("SqueakyCleanConeSmall", [30511, 30512, 30514, 30515], BozjaRuleKind.Aoe, new FanTemplate(60, MathF.PI / 2), GroupedFinish: true),
            new("SqueakyCleanConeBig", [30513, 30516], BozjaRuleKind.Aoe, new FanTemplate(60, 225 * (MathF.PI / 180)), GroupedFinish: true),
            new("PuffAndTumble", [30540, 30656], BozjaRuleKind.CastCounter),
            new("CarpetBeater", [30507], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("EasternEwers", [30536, 30537], BozjaRuleKind.CastCounter),
            new("TotalWashDustBluster", [30508, 30532], BozjaRuleKind.Raidwide, GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 29.5f, Territory: 1069);
}
