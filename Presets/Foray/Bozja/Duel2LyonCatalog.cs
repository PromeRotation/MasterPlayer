using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class Duel2LyonCatalog
{
    private static readonly Vector3 Center = new(211f, 0f, 380f);

    internal static readonly BozjaDefinition Definition = new("Duel2Lyon", "百兽之王——兽王莱昂", 0x2E8D, 8,
        Center, BozjaEncounter.Duel2LyonStartingArena,
        [
            new("ArenaChange", [20800], BozjaRuleKind.Artillery),
            new("Enaero", [20800], BozjaRuleKind.Artillery),
            new("HeartOfNature", [20797, 20798, 20799], BozjaRuleKind.Artillery),
            new("TasteOfBlood", [20815], BozjaRuleKind.Aoe, new FanTemplate(40f, MathF.PI)),
            new("TasteOfBloodHint", [20815], BozjaRuleKind.CastHint, Hint: "Go behind Lyon!"),
            new("RavenousGale", [20802], BozjaRuleKind.Artillery),
            new("WindsPeakKB", [20811], BozjaRuleKind.Artillery),
            new("WindsPeak", [20811], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("SplittingRage", [20814], BozjaRuleKind.Artillery),
            new("TheKingsNotice", [20810], BozjaRuleKind.CastGaze),
            new("TwinAgonies", [20816], BozjaRuleKind.Tankbuster, Hint: "Use Manawall or tank mitigations", GlobalHint: true),
            new("NaturesBlood", [20795], BozjaRuleKind.Artillery),
            new("SpitefulFlameCircleVoidzone", [20808], BozjaRuleKind.Artillery),
            new("SpitefulFlameRect", [20809], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(4f, 80f)),
            new("DynasticFlame", [], BozjaRuleKind.Artillery),
            new("SkyrendingStrike", [20804], BozjaRuleKind.TimedCastHint, Hint: "Enrage!"),
        ], PullRadius: 25f, SampleRadius: 24.5f, Territory: BozjaCatalog.TERRITORY);
}
