using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class Duel5MeneniusCatalog
{
    private static readonly Vector3 Center = new(-810f, 0f, 520f);

    internal static readonly BozjaDefinition Definition = new("Duel5Menenius", "第四军团军政官——梅内纽斯", 0x31C4, 23,
        Center, new RectangleGeometry(Center, 0f, 40f, 40f),
        [
            new("SpiralScourge", [23900], BozjaRuleKind.Tankbuster, Hint: "Use Manawall, Excellence, or Invuln.", GlobalHint: true),
            new("CallousCrossfire", [23901], BozjaRuleKind.Tankbuster, Hint: "Use Light Curtain / Reflect.", GlobalHint: true),
            new("ReactiveMunition", [], BozjaRuleKind.Artillery),
            new("SenseWeakness", [23893], BozjaRuleKind.Artillery),
            new("MagitekImpetus", [], BozjaRuleKind.Artillery),
            new("ProactiveMunition", [23897, 23898], BozjaRuleKind.Artillery, new CircleTemplate(6f), Chase: new(197, 6f, 1d, 5)),
            new("BlueHiddenMines", [], BozjaRuleKind.Artillery),
            new("RedHiddenMines", [23892], BozjaRuleKind.Artillery),
            new("SmallGigaTempest", [23877], BozjaRuleKind.Artillery),
            new("LargeGigaTempest", [23876], BozjaRuleKind.Artillery),
            new("GunberdShot", [23884, 23883, 23886, 23885], BozjaRuleKind.Artillery),
            new("RuinationCross", [23880], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40f, 4f)),
            new("RuinationExaflare", [23881], BozjaRuleKind.Artillery),
        ], PullRadius: 20f, SampleRadius: 20f, SquarePull: true, Territory: BozjaCatalog.ZADNOR_TERRITORY);
}
