using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class DrsPart2Catalog
{

    // --- DRS4 QueensGuard ---
    internal static readonly Vector3 Drs4StartingCenter = DelubrumArenas.GuardStarting(0f).Position;
    internal static readonly IGeometryShape Drs4StartingArena = DelubrumArenas.GuardStarting(0f);
    internal static readonly Vector3 Drs4DefaultCenter = DelubrumArenas.GuardDefault(0f).Position;
    internal static readonly IGeometryShape Drs4DefaultArena = DelubrumArenas.GuardDefault(0f);

    // --- DRS6 TrinityAvowed ---
    internal static readonly Vector3 Drs6Center = new(-272f, 0f, -82f);
    internal static readonly IGeometryShape Drs6StartingArena = new RectangleGeometry(Drs6Center, 0f, 59f, 59f);
    internal static readonly IGeometryShape Drs6DefaultArena = new RectangleGeometry(Drs6Center, 0f, 50f, 50f);
    internal static readonly Vector3 Drs6EastRemovedCenter = new(-292f, 0f, -82f);
    internal static readonly Vector3 Drs6WestRemovedCenter = new(-252f, 0f, -82f);
    internal static readonly IGeometryShape Drs6EastRemovedArena = new RectangleGeometry(Drs6EastRemovedCenter, 0f, 10f, 50f);
    internal static readonly IGeometryShape Drs6WestRemovedArena = new RectangleGeometry(Drs6WestRemovedCenter, 0f, 10f, 50f);
    internal static readonly GeometryTemplate Drs6ArenaChange1Template;

    // --- DRS8 Queen ---
    internal static readonly Vector3 Drs8Center = new(-272f, 0f, -415f);
    internal static readonly IGeometryShape Drs8StartingArena = new RectangleGeometry(Drs8Center, 0f, 59f, 59f);
    internal static readonly IGeometryShape Drs8DefaultArena = DelubrumArenas.QueenDefault(0f);
    internal static readonly IGeometryShape Drs8SquareArena = new RectangleGeometry(Drs8Center, 0f, 50f, 50f);

    static DrsPart2Catalog()
    {
        var outerSquare = new Vector2[]
        {
            new(30f, -30f), new(-30f, -30f), new(-30f, 30f), new(30f, 30f),
        };
        var innerSquare = new Vector2[]
        {
            new(25f, -25f), new(-25f, -25f), new(-25f, 25f), new(25f, 25f),
        };
        Drs6ArenaChange1Template = new JeunoClipperPolygonTemplate(
            JeunoClipperHelper.BuildFromRelative([outerSquare], [innerSquare]),
            Drs6Center);
    }

    internal static readonly BozjaDefinition Drs4 = new("DRS4QueensGuard", "女王骑士", 0x30C3, 0,
        Drs4StartingCenter, Drs4StartingArena,
    [
        new("ArenaChange", [], BozjaRuleKind.Artillery, new DonutTemplate(25f, 30f)),
        new("SpellforgeSteelstingHint", [], BozjaRuleKind.Artillery),
        new("OptimalOffensiveSword", [22553], BozjaRuleKind.Artillery),
        new("OptimalOffensiveShield", [22554], BozjaRuleKind.Artillery),
        new("OptimalOffensiveShieldKnockback", [22555], BozjaRuleKind.Artillery),
        new("UnluckyLot", [22556, 22557], BozjaRuleKind.Artillery, new CircleTemplate(20f)),
        new("AboveBoard", [22566, 23405, 22568, 23479], BozjaRuleKind.Artillery, new CircleTemplate(10f)),
        new("WindsOfWeight", [22572, 22571], BozjaRuleKind.Artillery, new CircleTemplate(20f)),
        new("OptimalPlaySword", [22550], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
        new("OptimalPlayShield", [22551], BozjaRuleKind.Aoe, new DonutTemplate(5f, 60f)),
        new("OptimalPlayCone", [22552], BozjaRuleKind.Aoe, new FanTemplate(60f, 270f * MathConstants.DegToRad)),
        new("GreatBallOfFire", [22589, 22590], BozjaRuleKind.Artillery),
        new("QueensShotUnseen", [22604], BozjaRuleKind.Artillery),
        new("TurretsTourUnseen", [22606], BozjaRuleKind.Artillery),
        new("FieryPortent", [22591], BozjaRuleKind.CastCounter),
        new("IcyPortent", [22592], BozjaRuleKind.CastCounter),
        new("PawnOff", [22585], BozjaRuleKind.Aoe, new CircleTemplate(20f)),
        new("TurretsTour", [22598, 22599, 22600, 22601], BozjaRuleKind.Artillery),
        new("CoatOfArms", [22559, 22560], BozjaRuleKind.Artillery),
        new("Fracture", [23445], BozjaRuleKind.CastCounter),
    ], PullRadius: float.MaxValue, SampleRadius: DelubrumArenas.GuardStartingRadius, Territory: 937);

    internal static readonly BozjaDefinition Drs6 = new("DRS6TrinityAvowed", "誓约之三位一体", 0x30DC, 0,
        Drs6Center, Drs6StartingArena,
    [
        new("ArenaChanges", [22863], BozjaRuleKind.Artillery, Drs6ArenaChange1Template),
        new("AllegiantArsenal", [22917, 22918, 22919], BozjaRuleKind.Artillery),
        new("WrathOfBozja", [22862], BozjaRuleKind.Artillery, new FanTemplate(60f, 90f * MathConstants.DegToRad)),
        new("WrathOfBozjaBow", [23477], BozjaRuleKind.Artillery, new FanTemplate(60f, 90f * MathConstants.DegToRad)),
        new("FlamesOfBozja1", [22841], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(50f, 45f)),
        new("FlamesOfBozja2", [22841], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(50f, 45f)),
        new("QuickMarchBow1", [], BozjaRuleKind.Artillery),
        new("QuickMarchBow2", [], BozjaRuleKind.Artillery),
        new("QuickMarchStaff1", [], BozjaRuleKind.Artillery),
        new("ShimmeringShot1", [22842, 22843, 22844, 22845, 22846, 22847, 22848, 22849], BozjaRuleKind.Artillery, new RectangleTemplate(10f, 10f)),
        new("ShimmeringShot2", [22842, 22843, 22844, 22845, 22846, 22847, 22848, 22849], BozjaRuleKind.Artillery, new RectangleTemplate(10f, 10f)),
        new("ElementalImpact", [22825, 22827], BozjaRuleKind.Artillery, new CircleTemplate(20f)),
        new("FreedomOfBozja1", [], BozjaRuleKind.Artillery, new CircleTemplate(22f)),
        new("FreedomOfBozja2", [], BozjaRuleKind.Artillery, new CircleTemplate(22f)),
        new("BladeOfEntropy", [22850, 22851, 22854, 22855, 22870, 22871, 22874, 22875], BozjaRuleKind.Artillery, new RectangleTemplate(10f, 10f)),
        new("GleamingArrow", [22861], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 60f)),
    ], PullRadius: float.MaxValue, SampleRadius: 29.5f, Territory: 937);

    internal static readonly BozjaDefinition Drs8 = new("DRS8Queen", "女王", 0x3114, 0,
        Drs8Center, Drs8StartingArena,
    [
        new("ArenaChange", [23415], BozjaRuleKind.Artillery, new DonutTemplate(25f, 43f)),
        new("QueensWill", [23015, 23016, 23017, 23018], BozjaRuleKind.Artillery, new DungeonCrossTemplate(60f, 5f)),
        new("QueensEdict", [23015, 23016, 23017, 23018], BozjaRuleKind.Artillery, new DungeonCrossTemplate(60f, 5f)),
        new("NorthswainsGlow", [23028], BozjaRuleKind.Aoe, new CircleTemplate(20f)),
        new("CleansingSlashSecond", [23480], BozjaRuleKind.CastCounter),
        new("GodsSaveTheQueen", [21487], BozjaRuleKind.CastCounter),
        new("MaelstromsBolt", [21486], BozjaRuleKind.CastCounter),
        new("WindsOfWeight", [23057, 23056], BozjaRuleKind.Artillery, new CircleTemplate(20f)),
        new("QueensShot", [23085], BozjaRuleKind.Artillery),
        new("TurretsTourUnseen", [23087], BozjaRuleKind.Artillery),
        new("OptimalOffensive", [23043], BozjaRuleKind.Artillery),
        new("OptimalOffensiveKnockback", [23044], BozjaRuleKind.Artillery),
        new("UnluckyLotAetherialSphere", [23045, 23046], BozjaRuleKind.Artillery, new CircleTemplate(20f)),
        new("JudgmentBlade", [23428, 23429], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30f, 70f)),
        new("PawnOff", [23069], BozjaRuleKind.Aoe, new CircleTemplate(20f)),
        new("OptimalPlaySword", [23039], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
        new("OptimalPlayShield", [23040], BozjaRuleKind.Aoe, new DonutTemplate(5f, 60f)),
        new("OptimalPlayCone", [23041], BozjaRuleKind.Aoe, new FanTemplate(60f, 270f * MathConstants.DegToRad)),
        new("TurretsTour", [23080, 23081, 23082], BozjaRuleKind.Artillery),
        new("HeavensWrathAOE", [23031], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 60f), MaxCasts: 1),
        new("HeavensWrathKnockback", [23031], BozjaRuleKind.Artillery),
        new("FieryIcyPortent", [23073, 23074], BozjaRuleKind.Artillery),
        new("AboveBoard", [23433, 23053, 23478], BozjaRuleKind.Artillery, new CircleTemplate(10f)),
    ], PullRadius: float.MaxValue, SampleRadius: 29.5f, Territory: 937);

    internal static readonly BozjaDefinition[] Definitions = [Drs4, Drs6, Drs8];
}
