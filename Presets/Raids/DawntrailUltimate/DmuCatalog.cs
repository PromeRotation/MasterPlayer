using System.Numerics;
using MasterPlayer.Mechanics.Shared;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class DmuCatalog
{
    internal const uint Territory = 1363u;
    internal const uint CfcId = 1094u;
    internal const uint PrimaryOid = 0x4C30u;

    internal static readonly Vector3 Center = DawntrailUltimateCatalog.FRUCenter;
    internal static readonly IGeometryShape ArenaCircle20 = new CircleGeometry(Center, 20f);

    // Verified against CN sqpack Action.ExtraCastTime100ms (CFC 1094, all 183 AIDs in DMUEnums).
    internal static float ExtraCastTime(uint aid) => aid switch
    {
        47869u or 47870u => 0.8f, // LongitudinalImplosion / LatitudinalImplosion
        47852u or 47853u => 1.0f, // LookUponMeAndDespair / LookUponMeAndDespair2
        50066u or 50067u or 50081u or 50082u => 0.5f, // FloodOfNaught*
        47936u => 1.0f, // UltimaRepeaterCast
        49471u => 1.2f, // ChaoticFlood
        47952u => 0.8f, // MaddeningOrchestra
        49742u or 49743u => 0.7f, // CatastrophicChoiceQuake / CatastrophicChoiceTornado
        _ => 0f,
    };

    // Shared DMU shapes (verified against Upstream Dawntrail/Ultimate/DMU)
    internal static readonly GeometryTemplate Circle1 = new CircleTemplate(1f);
    internal static readonly GeometryTemplate Circle2 = new CircleTemplate(2f);
    internal static readonly GeometryTemplate Circle3 = new CircleTemplate(3f);
    internal static readonly GeometryTemplate Circle4 = new CircleTemplate(4f);
    internal static readonly GeometryTemplate Circle5 = new CircleTemplate(5f);
    internal static readonly GeometryTemplate Circle6 = new CircleTemplate(6f);
    internal static readonly GeometryTemplate Circle7 = new CircleTemplate(7f);
    internal static readonly GeometryTemplate Circle8 = new CircleTemplate(8f);
    internal static readonly GeometryTemplate Circle10 = new CircleTemplate(10f);
    internal static readonly GeometryTemplate Circle13 = new CircleTemplate(13f);
    internal static readonly GeometryTemplate Circle14_5 = new CircleTemplate(14.5f); // ThunderIII 11 + R3.5
    internal static readonly GeometryTemplate Circle15 = new CircleTemplate(15f);
    internal static readonly GeometryTemplate Circle25 = new CircleTemplate(25f);
    internal static readonly GeometryTemplate Donut4_10 = new DonutTemplate(4f, 10f);
    internal static readonly GeometryTemplate Donut6_40 = new DonutTemplate(6f, 40f);
    internal static readonly GeometryTemplate Donut10_40 = new DonutTemplate(10f, 40f);
    internal static readonly GeometryTemplate Cone30_90 = new FanTemplate(30f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate Cone40_90 = new FanTemplate(40f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate Cone25_180 = new FanTemplate(25f, 180f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate Cone100_45 = new FanTemplate(100f, 45f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate Cone100_60 = new FanTemplate(100f, 60f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate Cone100_180 = new FanTemplate(100f, 180f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate Rect20x10Centered = new RectangleTemplate(10f, 40f);
    internal static readonly GeometryTemplate Rect40x10 = RayRectangleTemplate.Symmetric(10f, 40f);
    internal static readonly GeometryTemplate Rect40x40 = RayRectangleTemplate.Symmetric(40f, 40f);
    internal static readonly GeometryTemplate Rect40x20 = RayRectangleTemplate.Symmetric(20f, 40f);
    internal static readonly GeometryTemplate Rect47x2 = RayRectangleTemplate.Symmetric(2f, 47f);
    internal static readonly GeometryTemplate Rect47x21 = RayRectangleTemplate.Symmetric(21f, 47f);
    internal static readonly GeometryTemplate Rect47x42 = RayRectangleTemplate.Symmetric(42f, 47f);
    internal static readonly GeometryTemplate Rect48x4 = RayRectangleTemplate.Symmetric(4f, 48f);
    internal static readonly GeometryTemplate Rect60x80 = RayRectangleTemplate.Symmetric(80f, 60f);
    internal static readonly GeometryTemplate Rect80x40 = RayRectangleTemplate.Symmetric(40f, 80f);
    internal static readonly GeometryTemplate Rect100x6 = RayRectangleTemplate.Symmetric(6f, 100f);
    internal static readonly GeometryTemplate Rect100x16 = RayRectangleTemplate.Symmetric(16f, 100f);
    internal static readonly GeometryTemplate Rect125x6 = RayRectangleTemplate.Symmetric(6f, 125f);

    internal static readonly BozjaDefinition DMU = new(
        "DMU",
        "妖星乱舞绝境战",
        PrimaryOid,
        0,
        Center,
        ArenaCircle20,
        [
            // Phase 1
            new("RevoltingRuinIII", [50179u, 50401u], BozjaRuleKind.Artillery),
            new("GravenImage", [47785u], BozjaRuleKind.Artillery),
            new("BlizzardSafeSpots", [47774u, 47768u], BozjaRuleKind.Artillery, Cone40_90),
            new("StackSpreadOrbs", [47779u, 47778u], BozjaRuleKind.Artillery),
            new("WaveCannon", [47784u], BozjaRuleKind.Artillery, Rect100x6),
            new("WaveCannonTowers", [47786u], BozjaRuleKind.Artillery, Circle4),
            new("DoubleTroubleTrapStacks", [], BozjaRuleKind.Artillery),
            new("DoubleTroubleTrapKnockback", [47783u], BozjaRuleKind.Artillery),
            new("LightningSafeSpots", [47775u, 47776u, 47777u], BozjaRuleKind.Artillery, Rect40x10),
            new("LightOfJudgment", [50722u], BozjaRuleKind.Artillery),
            new("HyperDrive", [50722u, 49739u], BozjaRuleKind.Artillery),
            new("Gravitas", [47788u, 47792u], BozjaRuleKind.Artillery),
            new("GravitasPuddles", [], BozjaRuleKind.Artillery, Circle5),
            new("GravitationalWave", [47793u, 47794u], BozjaRuleKind.Artillery, Rect40x40),
            new("TeleTrouncing", [47802u], BozjaRuleKind.Artillery),
            new("GravenImage3", [47798u], BozjaRuleKind.Artillery),
            new("Gaze", [47796u, 47795u], BozjaRuleKind.Artillery),

            // Phase 2
            new("UltimateEmbrace", [49740u], BozjaRuleKind.Artillery),
            new("Forsaken", [47804u], BozjaRuleKind.Artillery),
            new("ForsakenShapes", [47806u], BozjaRuleKind.Artillery),
            new("PathOfLight", [47806u], BozjaRuleKind.Artillery, Circle4),
            new("ForsakenBaitsSpreadStacks", [], BozjaRuleKind.Artillery),
            new("ForsakenBaitsBossClones", [47826u, 47827u, 47830u, 47831u, 47832u, 47833u], BozjaRuleKind.Artillery),
            new("ForsakenBaitsCone", [47810u], BozjaRuleKind.Artillery),
            new("ForsakenSolverSet1", [], BozjaRuleKind.Artillery),
            new("ForsakenSolverSet2", [], BozjaRuleKind.Artillery),
            new("AllThingsEnding", [47826u, 47827u, 47830u, 47831u, 47832u, 47833u, 47836u, 47837u], BozjaRuleKind.Artillery),
            new("AllThingsEndingCasts", [47837u, 47836u], BozjaRuleKind.Artillery, Cone100_180),
            new("LightOfJudgmentP2", [47805u], BozjaRuleKind.Artillery),
            new("Trine", [47839u], BozjaRuleKind.Artillery, Circle6),
            new("WingsOfDestructionLeftRight", [47821u, 47822u], BozjaRuleKind.Artillery, Rect80x40),
            new("WingsOfDestructionTB", [50311u, 47823u], BozjaRuleKind.Artillery),

            // Phase 3
            new("AeroIIIAssault", [50167u], BozjaRuleKind.Artillery),
            new("TheDecisiveBattle", [49890u, 49891u], BozjaRuleKind.Artillery),
            new("BowelsOfAgony", [47858u], BozjaRuleKind.Artillery),
            new("Crystals", [], BozjaRuleKind.Artillery),
            new("ThunderIII", [47890u], BozjaRuleKind.Artillery, Circle15),
            new("FireCrystal", [47860u, 47859u], BozjaRuleKind.Artillery),
            new("WaterCrystal", [47861u, 47862u], BozjaRuleKind.Artillery),
            new("ThunderIIITB", [47881u, 47884u], BozjaRuleKind.Artillery),
            new("LongitudinalLatitudinalImplosion", [47869u, 47870u, 47871u], BozjaRuleKind.Artillery),
            new("UmbraSmash", [47872u], BozjaRuleKind.Artillery),
            new("UltimaBlaster", [47843u], BozjaRuleKind.Artillery),
            new("UltimaBlasterLimitCut", [47844u], BozjaRuleKind.Artillery),
            new("HeadTailWind", [47891u], BozjaRuleKind.Artillery),
            new("Cyclone", [47864u], BozjaRuleKind.Artillery),
            new("EarthquakeRaidwide", [50545u, 50546u, 47866u], BozjaRuleKind.Artillery),
            new("KefkaMax", [47845u, 47846u, 47847u], BozjaRuleKind.Artillery),
            new("SlapHappy", [47846u, 47847u, 47848u, 47849u], BozjaRuleKind.Artillery),
            new("SlapHappyBaits", [47846u, 47847u, 47850u, 47851u], BozjaRuleKind.Artillery),
            new("BlackHole", [47868u], BozjaRuleKind.Artillery),
            new("BlackHoleActors", [], BozjaRuleKind.Artillery),
            new("DamningEdict", [47873u], BozjaRuleKind.Artillery, Rect60x80),
            new("LookUponMeAndDespairAOE", [47854u], BozjaRuleKind.Artillery, Rect100x16),
            new("WhiteHole", [48486u], BozjaRuleKind.Artillery),
            new("P3Blizzard", [47885u], BozjaRuleKind.Artillery, Circle6),
            new("P3BlizzardBaits", [47885u], BozjaRuleKind.Artillery, Circle6),
            new("KnockDown", [47874u, 47875u], BozjaRuleKind.Artillery),
            new("StompAMole", [47856u], BozjaRuleKind.Artillery, Circle5),
            new("BigBang", [47878u], BozjaRuleKind.Artillery, Circle6),
            new("P3BlizzardMove", [47889u], BozjaRuleKind.Artillery),
            new("P3Enrage", [50718u, 50719u], BozjaRuleKind.Artillery),

            // Phase 4
            new("GrandCrossOrder", [47892u], BozjaRuleKind.Artillery),
            new("TsunamiInfernoOrder", [47905u, 47904u], BozjaRuleKind.Artillery),
            new("GrandCrossRaidwide", [47892u], BozjaRuleKind.Artillery),
            new("TsunamiRaidwide", [47905u], BozjaRuleKind.Artillery),
            new("InfernoRaidwide", [47904u], BozjaRuleKind.Artillery),
            new("AntiLight", [50066u, 50067u, 50081u, 50082u, 50068u, 50069u], BozjaRuleKind.Artillery, Rect47x42),
            new("EdgeOfDeath", [50070u], BozjaRuleKind.Artillery, Rect47x2),
            new("ForkedWater", [47896u, 47899u], BozjaRuleKind.Artillery),
            new("AccelerationBomb", [], BozjaRuleKind.Artillery),
            new("CursedShriek", [47894u], BozjaRuleKind.Artillery),
            new("KefkaOrder", [47780u], BozjaRuleKind.Artillery),
            new("Inferno", [47907u], BozjaRuleKind.Artillery),
            new("InfernoBaits", [47906u], BozjaRuleKind.Artillery),
            new("UltimaUpsurge", [49738u], BozjaRuleKind.Artillery),
            new("Tsunami", [47908u], BozjaRuleKind.Artillery),
            new("TsunamiBaits", [47909u], BozjaRuleKind.Artillery),
            new("P4LightningSafeSpots", [47775u, 47776u, 47777u], BozjaRuleKind.Artillery, Rect40x10),

            // Phase 5
            new("UltimaRepeater", [47936u], BozjaRuleKind.Artillery),
            new("FellForces", [50771u, 50772u, 50773u], BozjaRuleKind.Artillery),
            new("ChaoticFlood", [49539u, 49769u], BozjaRuleKind.Artillery, Rect40x10),
            new("ChaoticFloodStack", [47951u], BozjaRuleKind.Artillery),
            new("MaddeningOrchestra", [47956u, 47954u], BozjaRuleKind.Artillery),
            new("ChaoticFlareTB", [47955u], BozjaRuleKind.Artillery),
            new("ChaoticHolyFlareDiffusion", [47957u, 47958u], BozjaRuleKind.Artillery),
            new("Celestriad", [47939u, 47940u, 47941u], BozjaRuleKind.Artillery),
            new("CatastrophicChoice", [49742u, 49743u, 47946u, 47947u], BozjaRuleKind.Artillery),
            new("StrayApocalypse", [47932u, 47933u], BozjaRuleKind.Artillery, Circle6),
            new("StrayEntropy", [47935u], BozjaRuleKind.Artillery),
            new("P5ForsakenBait", [47928u], BozjaRuleKind.Artillery),
            new("P5ForsakenRaidWide", [47925u], BozjaRuleKind.Artillery),
            new("P5ForsakenGround", [47927u], BozjaRuleKind.Artillery, Circle8),
            new("P5ForsakenStack", [47929u], BozjaRuleKind.Artillery),
        ],
        PullRadius: 25f, SampleRadius: 20f, Territory: Territory);
}
