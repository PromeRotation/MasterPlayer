using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class ShadowbringersUltimateCatalog
{

    internal const uint TEATerritory = 887u;
    internal const uint TEAPrimaryOid = 0x2C47u;

    internal static readonly Vector3 TEACenter = new(100f, 0f, 100f);
    internal static readonly ClipperPolygon TEAArenaPoly48 = StormbloodUltimateCatalog.BuildRegularPolygon(new(100f, 100f), 20f, 48);
    internal static readonly IGeometryShape TEAArenaCircle20 = TEAArenaPoly48.ToArenaGeometry(TEACenter);

    // Verified against CN sqpack Action.ExtraCastTime100ms (all 163 TEA actions have ExtraCastTime100ms == 0).
    internal static float TeaExtraCastTime(uint _) => 0f;

    // TEA shapes (verified against Upstream Shadowbringers/Ultimate/TEA)
    internal static readonly GeometryTemplate TeaCircle1 = new CircleTemplate(1f);
    internal static readonly GeometryTemplate TeaCircle3 = new CircleTemplate(3f);
    internal static readonly GeometryTemplate TeaCircle4 = new CircleTemplate(4f);
    internal static readonly GeometryTemplate TeaCircle5 = new CircleTemplate(5f);
    internal static readonly GeometryTemplate TeaCircle6 = new CircleTemplate(6f);
    internal static readonly GeometryTemplate TeaCircle7 = new CircleTemplate(7f);
    internal static readonly GeometryTemplate TeaCircle8 = new CircleTemplate(8f);
    internal static readonly GeometryTemplate TeaCircle10 = new CircleTemplate(10f);
    internal static readonly GeometryTemplate TeaCircle21 = new CircleTemplate(21f);
    internal static readonly BozjaCapsuleTemplate TeaEmbolusCapsule4 = new(1f, 4f);
    internal static readonly BozjaCapsuleTemplate TeaEmbolusCapsule8 = new(1f, 8f);
    internal static readonly BozjaCapsuleTemplate TeaEmbolusCapsule16 = new(1f, 16f);
    internal static readonly BozjaCapsuleTemplate TeaEmbolusCapsule24 = new(1f, 24f);
    internal static readonly GeometryTemplate TeaDonut8_60 = new DonutTemplate(8f, 60f);
    internal static readonly GeometryTemplate TeaProteanCone = new FanTemplate(40f, 30f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TeaFluidSwingCone = new FanTemplate(11.5f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TeaFluidStrikeCone = new FanTemplate(11.6f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TeaSpinCrusherCone = new FanTemplate(10f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TeaAlphaSwordCone = new FanTemplate(30f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TeaFlarethrowerCone = new FanTemplate(100f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TeaDivineSpearCone = new FanTemplate(24.2f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TeaApocalypticCone = new FanTemplate(25.5f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TeaChakramRect = RayRectangleTemplate.Symmetric(6f, 76f);
    internal static readonly GeometryTemplate TeaBlastyRect = RayRectangleTemplate.Symmetric(10f, 55f);
    internal static readonly GeometryTemplate TeaCross100x8 = new DungeonCrossTemplate(100f, 8f);

    // P1LiquidHandOID=0x2C48, P1LiquidRageOID=0x2C49, P1JagdDollOID=0x2C4A, P1EmbolusOID=0x2C4B
    // P2BruteJusticeOID=0x2C4C, P2SteamChakramOID=0x2C4D, P2CruiseChaserOID=0x2C4E, P2PlasmaShieldOID=0x2C4F, P2GelidGaolOID=0x2C81
    // P3AlexanderPrimeOID=0x2C53, P3PlasmasphereOID=0x2C50, P3TrueHeartOID=0x2C52, P3JudgmentCrystalOID=0x2C54
    // P4PerfectAlexanderOID=0x2C55, P4FateProjectionOID=0x2C56
    internal static readonly BozjaDefinition TEA = new(
        "TEA",
        "完美亚历山大",
        TEAPrimaryOid,
        0,
        TEACenter,
        TEAArenaCircle20,
        [
            // Phase 1: Living Liquid
            new("P1FluidSwing", [18864u], BozjaRuleKind.Artillery, TeaFluidSwingCone),
            new("P1FluidStrike", [18871u], BozjaRuleKind.Artillery, TeaFluidStrikeCone),
            new("P1Cascade", [18470u], BozjaRuleKind.Artillery, TeaCircle7),
            new("P1Embolus", [], BozjaRuleKind.Artillery, TeaCircle1),
            new("P1HandOfPain", [18477u], BozjaRuleKind.Artillery),
            new("P1HandOfPartingPrayer", [18475u, 18476u], BozjaRuleKind.Artillery),
            new("P1ProteanWaveTornadoVisCast", [18869u], BozjaRuleKind.Aoe, TeaProteanCone),
            new("P1ProteanWaveTornadoVisBait", [], BozjaRuleKind.Artillery, TeaProteanCone),
            new("P1ProteanWaveTornadoInvis", [18870u], BozjaRuleKind.Artillery, TeaProteanCone),
            new("P1JagdDolls", [18462u], BozjaRuleKind.Artillery),
            new("P1ProteanWaveLiquid", [18466u, 18468u], BozjaRuleKind.Aoe, TeaProteanCone, GroupedFinish: true),
            new("P1ProteanWaveLiquidInvisFixed", [18467u], BozjaRuleKind.Artillery, TeaProteanCone),
            new("P1ProteanWaveLiquidInvisBaited", [18469u], BozjaRuleKind.Artillery, TeaProteanCone),
            new("P1Sluice", [18865u], BozjaRuleKind.Aoe, TeaCircle5),
            new("P1Splash", [18866u], BozjaRuleKind.Artillery),
            new("P1Drainage", [18471u], BozjaRuleKind.Artillery, TeaCircle6),
            new("P1Throttle", [], BozjaRuleKind.Artillery),

            // Phase 2: BJ + CC
            new("P2IntermissionLimitCut", [18484u, 19279u], BozjaRuleKind.Artillery),
            new("P2IntermissionHawkBlaster", [18480u], BozjaRuleKind.Artillery, TeaCircle10),
            new("P2JKick", [18516u], BozjaRuleKind.Artillery),
            new("P2Nisi", [18492u], BozjaRuleKind.Artillery),
            new("P2CompressedWaterLightning", [18496u, 18497u], BozjaRuleKind.Artillery, TeaCircle8),
            new("P2EyeOfTheChakram", [18517u], BozjaRuleKind.Artillery, TeaChakramRect),
            new("P2HawkBlasterOpticalSight", [18481u], BozjaRuleKind.Aoe, TeaCircle10),
            new("P2Photon", [18487u], BozjaRuleKind.Artillery),
            new("P2SpinCrusher", [19058u], BozjaRuleKind.Aoe, TeaSpinCrusherCone),
            new("P2Drainage", [], BozjaRuleKind.Artillery, TeaCircle8),
            new("P2EarthMissileBaited", [18510u], BozjaRuleKind.Artillery, TeaCircle5),
            new("P2EarthMissileIce", [18511u], BozjaRuleKind.Artillery, TeaCircle10),
            new("P2Enumeration", [18512u, 18511u], BozjaRuleKind.Artillery),
            new("P2HiddenMinefield", [18513u, 18514u, 18515u], BozjaRuleKind.Artillery, TeaCircle5),
            new("P2Flarethrower", [18501u, 18502u], BozjaRuleKind.Artillery, TeaFlarethrowerCone),
            new("P2CCInvincible", [], BozjaRuleKind.Artillery),
            new("P2PlasmaShield", [], BozjaRuleKind.Artillery),
            new("P2PropellerWind", [18482u], BozjaRuleKind.Artillery),
            new("P2DoubleRocketPunch", [18503u], BozjaRuleKind.Artillery, TeaCircle3),
            new("P2SuperJump", [18505u, 18506u], BozjaRuleKind.Artillery, TeaCircle10),
            new("P2ApocalypticRay", [18507u, 18508u], BozjaRuleKind.Artillery, TeaApocalypticCone),

            // Phase 3: Alexander Prime
            new("P3TemporalStasis", [18522u, 18540u], BozjaRuleKind.Artillery),
            new("P3ChasteningHeat", [19072u], BozjaRuleKind.Artillery, TeaCircle5),
            new("P3DivineSpear", [19074u], BozjaRuleKind.Artillery, TeaDivineSpearCone),
            new("P3Inception1", [18524u], BozjaRuleKind.Artillery),
            new("P3Tetrashatter", [19080u], BozjaRuleKind.Artillery, TeaCircle21),
            new("P3Inception2", [18546u, 19080u, 18540u], BozjaRuleKind.Artillery, TeaFlarethrowerCone),
            new("P3TrueHeart", [], BozjaRuleKind.Artillery),
            new("P3Inception3Sacrament", [18526u, 18527u], BozjaRuleKind.Artillery, TeaCross100x8),
            new("P3Inception3EarlyHints", [], BozjaRuleKind.Artillery),
            new("P3Inception3Debuffs", [], BozjaRuleKind.Artillery),
            new("P3Inception4Hints", [18527u], BozjaRuleKind.Artillery),
            new("P3Inception4Cleaves", [18539u], BozjaRuleKind.Artillery, TeaAlphaSwordCone),
            new("P3WormholeLimitCut", [18484u, 18883u], BozjaRuleKind.Artillery),
            new("P3WormholeRepentance", [18517u, 18537u, 18536u, 18535u], BozjaRuleKind.Artillery),
            new("P3WormholeSacrament", [18519u], BozjaRuleKind.Aoe, TeaCross100x8),
            new("P3ApocalypticRay", [18507u, 18508u], BozjaRuleKind.Artillery, TeaApocalypticCone),
            new("P3WormholeIncineratingHeat", [19025u], BozjaRuleKind.Artillery, TeaCircle5),
            new("P3WormholeEnumeration", [18512u, 19025u], BozjaRuleKind.Artillery, TeaCircle5),
            new("P3DivineJudgmentRaidwide", [18554u], BozjaRuleKind.Artillery),

            // Phase 4: Perfect Alexander
            new("P4FinalWordDebuffs", [], BozjaRuleKind.Artillery),
            new("P4FinalWordStillnessMotion", [18558u, 18559u, 19039u, 19040u, 18560u, 18561u], BozjaRuleKind.Artillery),
            new("P4OpticalSight", [18570u, 18571u, 18572u, 18573u], BozjaRuleKind.Artillery, TeaCircle6),
            new("P4OrdainedCapitalPunishment", [18578u, 18579u], BozjaRuleKind.Artillery, TeaCircle4),
            new("P4OrdainedPunishment", [18577u], BozjaRuleKind.Artillery, TeaCircle5),
            new("P4FateProjection", [], BozjaRuleKind.Artillery),
            new("P4FateCalibrationAlphaStillnessMotion", [19213u, 19214u, 18585u, 18591u, 18859u, 18860u], BozjaRuleKind.Artillery),
            new("P4FateCalibrationAlphaDebuffs", [18596u, 18598u, 18597u], BozjaRuleKind.Artillery),
            new("P4FateCalibrationAlphaSacrament", [18591u, 18569u], BozjaRuleKind.Artillery, TeaCross100x8),
            new("P4FateCalibrationBetaDebuffs", [18598u, 18594u, 18595u], BozjaRuleKind.Artillery),
            new("P4FateCalibrationBetaJJump", [18589u, 18565u], BozjaRuleKind.Artillery, TeaCircle10),
            new("P4FateCalibrationBetaOpticalSight", [18594u, 18595u, 18572u, 18573u], BozjaRuleKind.Artillery, TeaCircle6),
            new("P4FateCalibrationBetaRadiantSacrament", [18590u, 18566u], BozjaRuleKind.Artillery, TeaDonut8_60),
            new("P4AlmightyJudgment", [18575u, 18576u], BozjaRuleKind.Artillery, TeaCircle6),
            new("P4IrresistibleGrace", [18580u], BozjaRuleKind.Artillery, TeaCircle6),
            new("P4TemporalPrison", [], BozjaRuleKind.Artillery, TeaCircle4),
        ],
        PullRadius: float.MaxValue,
        SampleRadius: 20f,
        Territory: TEATerritory);
}
