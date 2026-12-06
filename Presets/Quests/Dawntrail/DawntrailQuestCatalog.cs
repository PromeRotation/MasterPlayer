using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class DawntrailQuestCatalog
{
    internal static readonly BozjaDefinition[] Definitions =
    [
        new("TheFeatOfBrotherhood", "古鲁加加的幻影", 0x4206, 0, new(353.5f, 0, 596.4f),
            new RectangleGeometry(new(353.5f, 0, 596.4f), -77.5f * (MathF.PI / 180f), 39.5f, 39.5f),
        [
            new("DualPyresSteelfoldStrike", [37310, 37311, 37179, 37180, 37183], BozjaRuleKind.Artillery),
            new("RoaringStarRect", [], BozjaRuleKind.Artillery),
            new("RoaringStar", [39305], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("CoiledStrike", [37188], BozjaRuleKind.Aoe, new FanTemplate(30, 2f * (75f * (MathF.PI / 180f)))),
            new("SublimeHeat", [], BozjaRuleKind.Artillery),
            new("Burn", [39299], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5, 46), MaxCasts: 8),
            new("FallenStar", [37205], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("FirstLight", [39298], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("LayOfTheSun", [37207, 40065], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8),
            new("InnerWake", [37201], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("OuterWake", [37203], BozjaRuleKind.Aoe, new DonutTemplate(6, 40)),
            new("NobleTrail", [37218], BozjaRuleKind.Artillery),
            new("BattleBreaker", [37192], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("HeartOfTural", [37195], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(40, 20)),
            new("HeartOfTuralRaidwides", [37195], BozjaRuleKind.Raidwide, Hint: "Raidwides x7", GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 19.75f, Territory: 1212),
        new("Gwyddrud", "格威德鲁特", 0x4349, 0, DawntrailQuestArenas.GwyddrudCenter, DawntrailQuestArenas.Gwyddrud,
        [
            new("CracklingHowl", [38212], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("UntamedCurrentRaidwide", [38232], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("UntamedCurrentAOEs", [38233, 19718, 19999, 38234, 19719, 19720, 19721, 19727, 19728, 19179],
                BozjaRuleKind.Aoe, new CircleTemplate(5), GroupedFinish: true),
            new("UntamedCurrentSpread", [19181], BozjaRuleKind.Spread, new CircleTemplate(5)),
            new("UntamedCurrentStack", [19276], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 5, MaxStackSize: 5),
            new("RoaringBolt", [38231], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("RoaringBoltKB", [38230], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 12, KnockbackStopAtWall: true),
            new("RollingThunder", [38224], BozjaRuleKind.Aoe, new FanTemplate(20, 2f * (22.5f * (MathF.PI / 180f))), MaxCasts: 6, MaxDangerColor: 2),
            new("VioletVoltage", [38220], BozjaRuleKind.Artillery),
            new("Gnaw", [38222], BozjaRuleKind.Tankbuster, GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: DawntrailQuestArenas.GwyddrudRadius, Territory: 1213),
        new("Tturuhhetso", "首领短吻鳄", 0x4638, 0, DawntrailQuestArenas.TturuhhetsoCenter, DawntrailQuestArenas.Tturuhhetso,
        [
            new("CandescentRayLineStack", [40572], BozjaRuleKind.SeekerLine, RayRectangleTemplate.Symmetric(8, 50)),
            new("CandescentRayTB", [40571], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(8, 50)),
            new("FlameBlast", [], BozjaRuleKind.Artillery),
            new("Ensnare", [40566], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("TriceraSnare", [], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("PrimordialRoar1", [41271], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("PrimordialRoar2", [40584], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("OrbCollecting", [], BozjaRuleKind.Artillery),
            new("Firestorm", [40576], BozjaRuleKind.Aoe, new CircleTemplate(10), GroupedFinish: true, ExpectedNumCasters: 10),
            new("SearingSwell", [40579], BozjaRuleKind.Aoe, new FanTemplate(40, 2f * (22.5f * (MathF.PI / 180f)))),
        ], PullRadius: float.PositiveInfinity, SampleRadius: DawntrailQuestArenas.TturuhhetsoRadius, Territory: 1244),
        new("VengeanceOfTheViper", "伊可·索可·休玛玖恩", 0x42A7, 0, DawntrailQuestArenas.VengeanceOfTheViperCenter, DawntrailQuestArenas.VengeanceOfTheViper,
        [
            new("BitingScratch", [38721, 39552], BozjaRuleKind.Aoe, new FanTemplate(40, 2f * (45f * (MathF.PI / 180f))), GroupedFinish: true),
            new("Razorwind", [38736], BozjaRuleKind.Stack, new CircleTemplate(7), MinStackSize: 2, MaxStackSize: 2),
            new("Explosion", [38745], BozjaRuleKind.Aoe, new CircleTemplate(15)),
            new("BrutalStroke", [38735], BozjaRuleKind.Aoe, new CircleTemplate(25)),
            new("SwoopingFrenzy1", [38714], BozjaRuleKind.Aoe, new CircleTemplate(15)),
            new("SwoopingFrenzy2", [38728, 38730], BozjaRuleKind.Artillery),
            new("CatchingChaos", [38733], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Galeripper", [38732], BozjaRuleKind.Aoe, new FanTemplate(60, 2f * (45f * (MathF.PI / 180f)))),
            new("FrigidPulse", [38717], BozjaRuleKind.Aoe, new DonutTemplate(12, 60)),
            new("FervidImpact", [38715], BozjaRuleKind.Aoe, new CircleTemplate(12)),
            new("StormkissedFlames", [38795], BozjaRuleKind.Artillery),
            new("FirestormCycle", [38794], BozjaRuleKind.Artillery),
            new("FervidPulse", [38723, 38724, 38725], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: DawntrailQuestArenas.VengeanceOfTheViperRadius, Territory: 1236),
    ];

}
