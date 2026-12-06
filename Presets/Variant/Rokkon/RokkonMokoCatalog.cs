using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class RokkonMokoCatalog
{
    internal static readonly BozjaDefinition[] Definitions = [Build("V22MokoOtherPaths", 0x3F81), Build("V22MokoPath2", 0x3FB3)];
    private static BozjaDefinition Build(string key, uint oid) => new(key, "六根山·怨灵猛虎", oid, 0,
        new(-700, 0, 540), new RectangleGeometry(new(-700, 0, 540), 0, 49, 49),
        [
            new("ArenaChange", [34221], BozjaRuleKind.CastCounter),
            new("Unsheathing", [34217], BozjaRuleKind.Aoe, new CircleTemplate(3)),
            new("VeilSever", [34218], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5, 40)),
            new("ScarletAuspice", [34200], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("Clearout", [34220], BozjaRuleKind.Aoe, new FanTemplate(22, MathF.PI)),
            new("Explosion", [34203], BozjaRuleKind.CastCounter),
            new("GhastlyGrasp", [34212], BozjaRuleKind.Aoe, new CircleTemplate(5)),
            new("YamaKagura", [34210], BozjaRuleKind.CastCounter),
            new("Spiritflame", [34214], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("Spiritflames", [], BozjaRuleKind.CastCounter),
            new("SpearmanOrdersFast", [34199], BozjaRuleKind.CastCounter),
            new("SpearmanOrdersSlow", [34514], BozjaRuleKind.CastCounter),
            new("KenkiReleaseMoonlessNight", [34221, 34219], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("IronRain", [34196], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("Giri", [34183,34184,34185,34186,34187,34188,34189,34190,34191,34192,34193,34194], BozjaRuleKind.CastCounter),
            new("AzureAuspice", [34204], BozjaRuleKind.Aoe, new DonutTemplate(6, 60)),
            new("BoundlessScarletAzure", [34202,34206], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 60), GroupedFinish: true),
            new("UpwellFirst", [34207], BozjaRuleKind.CastCounter),
            new("UpwellRest", [34207,34208], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 24.5f, Territory: 1137);
}
