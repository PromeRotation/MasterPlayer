using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class TyrantNormalCatalog
{
    internal static readonly BozjaDefinition Definition = new("TyrantNormal", "重量级3·霸王", 0x4AE8, 0,
        new(100, 0, 100), new RectangleGeometry(new(100, 0, 100), 0, 40, 40),
        [
            new("CrownOfArcadia", [46006], BozjaRuleKind.Artillery),
            new("Smashdown1", [46013], BozjaRuleKind.Aoe, new DonutTemplate(5, 60)),
            new("Smashdown2", [46011], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("Smashdown3", [46015], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40, 5)),
            new("VoidStardust", [46024], BozjaRuleKind.Artillery),
            new("Cometite", [46026], BozjaRuleKind.Aoe, new CircleTemplate(4)),
            new("AssaultEvolved1", [46032], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40, 5)),
            new("AssaultEvolved2", [46031], BozjaRuleKind.Aoe, new DonutTemplate(5, 60)),
            new("AssaultEvolved3", [46030], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("DanceOfDomination", [46033], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Explosion1", [46035], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 60)),
            new("Explosion2", [46035], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 60)),
            new("Explosion3", [46035], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 60)),
            new("RawSteelTankBuster", [], BozjaRuleKind.Artillery),
            new("RawSteelSpreads", [], BozjaRuleKind.Artillery),
            new("Charybdistopia", [46039], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Maelstrom", [], BozjaRuleKind.Artillery),
            new("PowerfulGust", [46041], BozjaRuleKind.Artillery),
            new("OneAndOnly", [46043], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("CosmicKiss", [46046], BozjaRuleKind.Tower, new CircleTemplate(4), TowerMinSoakers: 1, TowerMaxSoakers: 1),
            new("MassiveMeteor", [], BozjaRuleKind.Artillery),
            new("ForegoneFatality", [], BozjaRuleKind.Artillery),
            new("DoubleTyrannhilation", [46053], BozjaRuleKind.Artillery),
            new("HiddenTyrannhilation", [46215], BozjaRuleKind.Artillery),
            new("Flatliner", [46056, 46006], BozjaRuleKind.Artillery),
            new("FlatlinerKnockUp", [47759], BozjaRuleKind.Artillery),
            new("MajesticMeteor", [46058], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("MajesticMeteorain", [46059], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 60)),
            new("FireAndFury1", [46073], BozjaRuleKind.Aoe, new FanTemplate(60, 90 * (MathF.PI / 180f))),
            new("FireAndFury2", [46072], BozjaRuleKind.Aoe, new FanTemplate(60, 90 * (MathF.PI / 180f))),
            new("MammothMeteor", [46060], BozjaRuleKind.Aoe, new CircleTemplate(22)),
            new("ExplosionTower", [46061], BozjaRuleKind.Artillery),
            new("ExplosionKnockUp", [], BozjaRuleKind.Artillery),
            new("ArcadionAvalanche", [46069, 46006], BozjaRuleKind.Artillery),
            new("ArcadionAvalancheToss", [46070], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(40, 40)),
            new("HeartbreakKick", [46079, 46057], BozjaRuleKind.Artillery),
            new("GreatWallOfFire", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1324);
}
