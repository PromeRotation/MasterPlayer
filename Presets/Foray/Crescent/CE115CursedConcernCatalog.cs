using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CE115CursedConcernCatalog
{
    private static readonly Vector3 Center = DungeonEncounter.QuantizedDungeonPosition(new(72f, 0, -545f));

    internal static readonly BozjaDefinition Definition = new("CE115CursedConcern", "贩卖诅咒的商贩——金钱龟",
        0x46E7, 0, Center, new CircleGeometry(Center, 25),
    [
        new("Earthquake", [41528, 41529], BozjaRuleKind.CastCounter),
        new("Waterspout", [41527], BozjaRuleKind.CastCounter, new CircleTemplate(12), MaxCasts: 8),
        new("HoardWealth", [43372], BozjaRuleKind.CastCounter, new FanTemplate(40, MathF.PI / 3), MaxCasts: 3),
        new("CostOfLiving", [41522], BozjaRuleKind.CastCounter),
        new("BuyersRemorseECFreeze", [], BozjaRuleKind.CastCounter),
        new("BuyersRemorseForcedMarch", [], BozjaRuleKind.CastCounter),
        new("WhatreYouBuying", [41515, 43452, 41516], BozjaRuleKind.CastCounter),
    ], PullRadius: 30, SampleRadius: 25, Territory: 1252);
}
