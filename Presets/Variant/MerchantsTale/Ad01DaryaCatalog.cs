using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class Ad01DaryaCatalog
{
    internal static readonly BozjaDefinition Definition = new("Ad012DaryaTheSeamaid", "深读商客奇谭·人鱼达莉娅", 0x4A94, 0,
        new(375, 0, 530), new RectangleGeometry(new(375, 0, 530), 0, 40, 40),
        [
            new("PiercingPlunge", [45837], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SurgingCurrent", [45827], BozjaRuleKind.Aoe, new FanTemplate(60, MathF.PI / 2)),
            new("AquaBall", [45835], BozjaRuleKind.Aoe, new CircleTemplate(5)),
            new("Hydrocannon", [45836], BozjaRuleKind.SeekerIconBait, RayRectangleTemplate.Symmetric(6, 70)),
            new("CeaselessCurrent", [45824, 45825], BozjaRuleKind.CastCounter),
            new("Hydrofall", [45810], BozjaRuleKind.CastCounter),
            new("NearFarTide", [45829, 45830, 45832, 45833], BozjaRuleKind.CastCounter),
            new("EchoedSerenade", [45773, 45805, 45806, 45807, 45808], BozjaRuleKind.CastCounter),
            new("SunkenTreasure", [45813, 45814], BozjaRuleKind.CastCounter),
            new("Hydrobullet", [45816], BozjaRuleKind.CastCounter),
            new("SeaShackles", [], BozjaRuleKind.CastCounter),
            new("AquaSpear", [45818], BozjaRuleKind.CastCounter),
            new("TidalWave", [45820, 45818], BozjaRuleKind.CastCounter),
            new("HydrobulletSpread", [45811], BozjaRuleKind.CastCounter),
            new("TidalSpout", [47089, 45811], BozjaRuleKind.CastCounter),
            new("AlluringOrder", [], BozjaRuleKind.CastCounter),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: Ad01PariCatalog.TerritoryId);
}
