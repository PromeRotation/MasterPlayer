using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class QuestZenosCatalog
{
    internal static readonly BozjaDefinition Definition = new("ZenosP2", "英雄挽歌·芝诺斯第二阶段",
        0x268C, 0, new(233, 0, -93.25f), new CircleGeometry(new(233, 0, -93.25f), 20),
    [
        new("FloodOfDarkness", [14808], BozjaRuleKind.Aoe, new CircleTemplate(6)),
        new("VeinSplitter", [14839], BozjaRuleKind.Aoe, new CircleTemplate(10)),
        new("LightlessSpark", [14838], BozjaRuleKind.Aoe, new FanTemplate(40, MathF.PI / 2)),
        new("LightlessSpark2", [14824], BozjaRuleKind.Aoe, new FanTemplate(40, MathF.PI / 2)),
        new("SwellUnbound", [14813], BozjaRuleKind.Aoe, new DonutTemplate(8, 20)),
        new("Swell", [14812], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 8),
        new("ArtOfTheSword1", [14819], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 40)),
        new("ArtOfTheSword2", [14818], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 40)),
        new("ArtOfTheSword3", [14820], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 40)),
        new("ArtOfTheStorm", [14814], BozjaRuleKind.Aoe, new CircleTemplate(8)),
        new("EntropicFlame", [14833], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8, 50)),
        new("DarkAether", [], BozjaRuleKind.Pheromones, new BozjaCapsuleTemplate(1.5f, 3), EnemyOid: 0x2694),
        new("StormUnbound", [14815, 14816], BozjaRuleKind.Exaflare, new CircleTemplate(5)),
        new("Adds", [], BozjaRuleKind.Artillery),
    ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 830);
}
