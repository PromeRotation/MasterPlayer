using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class RokkonYozakuraCatalog
{
    internal static readonly BozjaDefinition Definition = new("V21Yozakura", "六根山·花遁之夜樱", 0x3EDB, 0,
        new(47, 0, 93), new RectangleGeometry(new(47, 0, 93), 0, 45, 45),
        [
            new("ArenaChange", [33705], BozjaRuleKind.CastCounter),
            new("RootArrangement", [33701, 33702], BozjaRuleKind.ArtChase, new CircleTemplate(4),
                Chase: new(197, 4, 1, 4)),
            new("AccursedSeedling", [], BozjaRuleKind.CastCounter),
            new("Witherwind", [], BozjaRuleKind.CastCounter),
            new("WindblossomWhirl", [33679, 33680, 34544], BozjaRuleKind.CastCounter),
            new("LevinblossomStrike", [33682], BozjaRuleKind.Aoe, new CircleTemplate(3)),
            new("Mudrain", [33674], BozjaRuleKind.CastCounter),
            new("DriftingPetals", [33683], BozjaRuleKind.CastCounter),
            new("Icebloom", [33676], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("Shadowflight", [33664], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 10)),
            new("MudPie", [33678], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 60)),
            new("FireblossomFlare", [33696], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("ArtOfTheFluff", [33693, 33694], BozjaRuleKind.CastGaze),
            new("LevinblossomLance", [33687, 33688, 33689, 33690], BozjaRuleKind.CastCounter),
            new("TatamiGaeshi", [33686], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 40)),
            new("GloryNeverlasting", [33705], BozjaRuleKind.CastCounter),
            new("KugeRantsuiOkaRanman", [33706, 33646], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SealOfRiotousBloom", [33653, 33654], BozjaRuleKind.CastCounter),
            new("SeasonsOfTheFleeting", [33667, 33668, 33669, 33670, 33671, 33672], BozjaRuleKind.CastCounter),
            new("ArtOfTheFireblossom", [33640], BozjaRuleKind.Aoe, new CircleTemplate(9)),
            new("ArtOfTheWindblossom", [33641], BozjaRuleKind.Aoe, new DonutTemplate(5, 60)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 22.5f, Territory: 1137);
}
