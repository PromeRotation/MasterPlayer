using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class RoleDefenseCatalog
{
    internal static readonly BozjaDefinition[] Definitions =
    [
        Dreams("DreamsOfANewDayP1", "侠义不再 莱奥菲娜（前半）", 0x4481),
        Dreams("DreamsOfANewDayP2", "侠义不再 莱奥菲娜（后半）", 0x44A1),
        new("TheMightiestShield", "外厉内荏 沙尔托菲特", 0x43C7, 0,
            RoleDefenseArenas.TheMightiestShieldCenter, RoleDefenseArenas.TheMightiestShield,
        [
            new("Fractures", [], BozjaRuleKind.Artillery),
            new("RuthlessBombardment1", [38613], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("Bombardment", [38612, 38600], BozjaRuleKind.Aoe, new CircleTemplate(4), GroupedFinish: true),
            new("RagingArtillery", [38742], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("MagitekCannon", [39006], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("NeedleGunOilShower", [38619, 38711, 38618, 38712], BozjaRuleKind.Artillery),
            new("HeavySurfaceMissiles", [38607, 38608, 38609, 38610], BozjaRuleKind.Aoe,
                new CircleTemplate(14), GroupedFinish: true, MaxCasts: 2, ExpectedNumCasters: 8),
            new("MagitekMissile", [], BozjaRuleKind.Artillery),
            new("SteelhogsRevenge", [38625], BozjaRuleKind.Aoe, new CircleTemplate(12)),
            new("HomingLaser", [38622, 38624], BozjaRuleKind.SeekerIconBait, RayRectangleTemplate.Symmetric(8, 42)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: RoleDefenseArenas.TheMightiestShieldRadius, Territory: 1217),
    ];

    private static BozjaDefinition Dreams(string key, string name, uint oid) => new(key, name, oid, 0,
        RoleDefenseArenas.DreamsOfANewDayP1Center, RoleDefenseArenas.DreamsOfANewDayP1,
    [
        new("Bladestorm", [39044], BozjaRuleKind.Aoe, new FanTemplate(20, 2f * (45f * (MathF.PI / 180f)))),
        new("KeenTempest", [39035], BozjaRuleKind.Aoe, new CircleTemplate(8), GroupedFinish: true),
        new("AethericBurst", [39047, 39049], BozjaRuleKind.Artillery),
        new("AetherialExposure", [39041], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 3, MaxStackSize: 3),
        new("Conviction", [39037], BozjaRuleKind.Tower, new CircleTemplate(4)),
        new("AetherialRay", [39040], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(4, 40), MaxCasts: 10),
        new("Aethershot", [39042], BozjaRuleKind.Spread, new CircleTemplate(5)),
        new("BloodyTrinity", [39032], BozjaRuleKind.DelayedTankbuster),
        new("PoisonDaggers", [39045], BozjaRuleKind.Interrupt, Hint: "Interrupt!"),
        new("CradleOfTheSleepless", [38329, 39050], BozjaRuleKind.Artillery),
        new("Daggerflight", [39052, 39053], BozjaRuleKind.Artillery),
    ], PullRadius: float.PositiveInfinity, SampleRadius: RoleDefenseArenas.DreamsOfANewDayP1Radius, Territory: 1214);
}
