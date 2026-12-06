using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ForkedBloodSanguineRecluseCatalog
{
    internal static readonly BozjaDefinition Definition = new("FTB0SanguineRecluse", "力之隐者",
        0x482E, 0, default, new CircleGeometry(default, 30),
    [
        new("TartareanFlame", [43263], BozjaRuleKind.Aoe, new DonutTemplate(8, 40)),
        new("TartareanThunder", [43264], BozjaRuleKind.Aoe, new CircleTemplate(20)),
        new("Doom", [], BozjaRuleKind.CastCounter),
        new("Cryptcall", [43264, 43265], BozjaRuleKind.CastCounter, new FanTemplate(35, 2f * MathF.PI / 3)),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 1252);
}
