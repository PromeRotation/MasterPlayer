using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class QuestControlCatalog
{
    internal static readonly BozjaDefinition[] Definitions =
    [
        new("AHunterTrue", "诡辩长舌 五月雨", 0x41FE, 0, QuestControlArenas.AHunterTrueCenter, QuestControlArenas.AHunterTrue,
        [
            new("ScathingSunshot", [37049], BozjaRuleKind.Aoe, new FanTemplate(70, 2f * (60f * (MathF.PI / 180f)))),
            new("Foxflare", [37079], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10, 50)),
            new("NinefoldCurse", [37081, 37082], BozjaRuleKind.Artillery),
            new("NinetyNinefoldCurse", [37085], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Roar", [38785], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("SonicStorm", [37059], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("DawnlitBolt", [37051, 37052], BozjaRuleKind.Artillery),
            new("RushBait", [37056, 37057], BozjaRuleKind.ChargeTether,
                Tether: new(17, 57, 8.3d, 30, 4, 0x4200)),
            new("RushLineStack", [37054, 37088], BozjaRuleKind.SeekerLine, RayRectangleTemplate.Symmetric(8, 50)),
            new("Trample", [37077], BozjaRuleKind.Aoe, new CircleTemplate(15)),
            new("FallingDusk", [37071], BozjaRuleKind.Aoe, new CircleTemplate(15)),
            new("DancingWind", [37075], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 8, KnockbackPull: true),
            new("Fetters", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: QuestControlArenas.AHunterTrueRadius, Territory: 1216),
        new("Andromalius", "安杜马利乌士", 0x3D76, 0, QuestControlArenas.AndromaliusCenter, QuestControlArenas.Andromalius,
        [
            new("VoidEvocation", [31823], BozjaRuleKind.Artillery),
            new("StraightSpindle", [31808, 31809, 33174], BozjaRuleKind.Artillery),
            new("Dark", [31815], BozjaRuleKind.Aoe, new CircleTemplate(10)),
            new("EvilMist", [31825], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Explosion", [33010], BozjaRuleKind.Tower, new CircleTemplate(5)),
            new("Hellsnap", [31816], BozjaRuleKind.Stack, new CircleTemplate(6)),
            new("Decay", [32857], BozjaRuleKind.Artillery),
            new("Shield", [], BozjaRuleKind.Artillery, new CircleTemplate(5)),
            new("Voidblood", [33172], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("VoidSlash", [33173], BozjaRuleKind.Aoe, new FanTemplate(9.7f, 2f * (45f * (MathF.PI / 180f)))),
            new("ProtectZero", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: QuestControlArenas.AndromaliusRadius, Territory: 1120),
        new("ScarmiglioneP2", "斯卡米留尼（复生）", 0x39B7, 0, QuestControlArenas.ScarmiglioneP2Center, QuestControlArenas.ScarmiglioneP2,
        [
            new("ArenaChange", [30026], BozjaRuleKind.Artillery),
            new("CursedNoise", [30026, 30027], BozjaRuleKind.Artillery),
            new("CursedEcho", [30035], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("DeathStreak", [31242], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("DarkMist1", [30034], BozjaRuleKind.Aoe, new CircleTemplate(8), MaxRisky: 3),
            new("DarkMist2", [31259], BozjaRuleKind.Aoe, new CircleTemplate(16), MaxRisky: 7),
            new("VoidSlash", [30049], BozjaRuleKind.Aoe, new FanTemplate(30, 2f * (45f * (MathF.PI / 180f))), MaxRisky: 3, MaxDangerColor: int.MaxValue),
            new("BlightedSweep", [30052], BozjaRuleKind.Aoe, new FanTemplate(40, 2f * (90f * (MathF.PI / 180f)))),
            new("BlightedBuffet", [30032], BozjaRuleKind.Aoe, new CircleTemplate(9)),
            new("BlightedSwathe", [30044], BozjaRuleKind.Aoe, new FanTemplate(40, 2f * (90f * (MathF.PI / 180f)))),
            new("VacuumWave", [30033], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 5),
            new("VoidQuakeIII", [30046], BozjaRuleKind.Aoe, new DungeonCrossTemplate(40, 5)),
            new("RottenRampage", [30031], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("RottenRampageSpread", [30056], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("Shield", [], BozjaRuleKind.Artillery, new CircleTemplate(5)),
            new("VoidVortex", [30025], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 4, MaxStackSize: 4),
        ], PullRadius: float.PositiveInfinity, SampleRadius: QuestControlArenas.ScarmiglioneP2Radius, Territory: 1091),
        new("TerminusVanquisher", "终末的征服", 0x35EE, 0, QuestControlArenas.TerminusVanquisherCenter, QuestControlArenas.TerminusVanquisher,
        [
            new("TheBlackDeath", [27010], BozjaRuleKind.Artillery, new FanTemplate(25, 2f * (60f * (MathF.PI / 180f))), EnemyOid: 0x35EE),
            new("DeadlyImpact", [27014], BozjaRuleKind.Aoe, new CircleTemplate(10), MaxCasts: 6),
            new("BlackStar", [27012], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("ForceOfLoathing", [27031], BozjaRuleKind.Artillery, new FanTemplate(10, 2f * (60f * (MathF.PI / 180f))), EnemyOid: 0x35EF),
            new("ForcefulImpact", [26239], BozjaRuleKind.Aoe, new CircleTemplate(7)),
            new("ForcefulImpactKB", [27030], BozjaRuleKind.AllianceKnockback, KnockbackDistance: 10, KnockbackStopAtWall: true),
            new("MutableLaws1", [27041], BozjaRuleKind.Aoe, new CircleTemplate(15)),
            new("MutableLaws2", [27040], BozjaRuleKind.Aoe, new CircleTemplate(6)),
            new("AccursedTongue", [27038], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("ForcefulImpact2", [27029], BozjaRuleKind.Aoe, new CircleTemplate(7)),
            new("Shock", [27035], BozjaRuleKind.Aoe, new CircleTemplate(10), MaxCasts: 6),
            new("Depress", [27036], BozjaRuleKind.Stack, new CircleTemplate(7)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: QuestControlArenas.TerminusVanquisherRadius, Territory: 1012),
    ];
}
