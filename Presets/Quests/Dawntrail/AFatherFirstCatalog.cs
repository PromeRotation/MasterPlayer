using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class AFatherFirstCatalog
{
    internal const string SCRIPT_ID = "masterplayer.quest.afatherfirst";
    internal static readonly Vector3 Center = new(0, 0, 49);
    internal static readonly BozjaDefinition Definition = new("AFatherFirst", "古鲁加加", 0x4176, 0,
        Center, new RectangleGeometry(Center, 0, 29.1f, 39),
        [
            new("DualBlowsSteeledStrike", [35421, 35422, 35423, 35424, 36390, 36392], BozjaRuleKind.Artillery),
            new("FancyBladeworkBattleBreaker", [36413, 36414], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("GloryBlaze", [36417], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 40)),
            new("CoiledStrike", [36407], BozjaRuleKind.Aoe, new FanTemplate(30, 2f * (75f * (MathF.PI / 180f)))),
            new("MorningStars", [39135, 38819], BozjaRuleKind.Aoe, new CircleTemplate(4), GroupedFinish: true),
            new("FireVoidzone", [], BozjaRuleKind.Artillery, new CircleTemplate(6), EnemyOid: 0x1E8D9B),
            new("BurningSun", [36409, 36410], BozjaRuleKind.Artillery),
            new("TheThrill1", [38817], BozjaRuleKind.Tower, new CircleTemplate(3)),
            new("TheThrill2", [36420], BozjaRuleKind.Tower, new CircleTemplate(3)),
            new("BrawlEnder", [36397], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.5f, Territory: 1210);
}
