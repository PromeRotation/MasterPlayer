using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class EndwalkerUltimateCatalog
{

    internal const uint TOPTerritory = 1122u;
    internal const uint TOPPrimaryOid = 0x3D5Cu;

    internal const uint DSW1Territory = 968u;
    internal const uint DSW1PrimaryOid = 0x3139u;
    internal const uint DSW2PrimaryOid = 0x313Cu;

    internal static readonly Vector3 TOPCenter = new(100f, 0f, 100f);
    internal static readonly IGeometryShape TOPArena20 = new CircleGeometry(TOPCenter, 20f);

    internal static readonly Vector3 DSW1Center = new(100f, 0f, 100f);
    internal static readonly IGeometryShape DSW1ArenaSquare22 = new RectangleTemplate(44f, 44f).Resolve(DSW1Center, 0f, null);
    internal static readonly ClipperPolygon DSW2ArenaPoly48 = StormbloodUltimateCatalog.BuildRegularPolygon(new(100f, 100f), 21f, 48);
    internal static readonly IGeometryShape DSW2ArenaCircle21 = DSW2ArenaPoly48.ToArenaGeometry(DSW1Center);

    // DSW1 shapes (verified against Upstream Endwalker/Ultimate/DSW1)
    internal static readonly GeometryTemplate Dsw1Donut6_70 = new DonutTemplate(6f, 70f);
    internal static readonly GeometryTemplate Dsw1Circle3 = new CircleTemplate(3f);
    internal static readonly GeometryTemplate Dsw1Circle5 = new CircleTemplate(5f);
    internal static readonly GeometryTemplate Dsw1Circle6 = new CircleTemplate(6f);
    internal static readonly GeometryTemplate Dsw1Circle9 = new CircleTemplate(9f);
    internal static readonly GeometryTemplate Dsw1Circle10 = new CircleTemplate(10f);
    internal static readonly GeometryTemplate Dsw1ShieldBashRect = RayRectangleTemplate.Symmetric(8f, 80f);
    internal static readonly GeometryTemplate Dsw1BladedanceCone = new FanTemplate(16f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate Dsw1SlashLaserRect = RayRectangleTemplate.Symmetric(8f, 70f);
    internal static readonly GeometryTemplate Dsw1SlashCone = new FanTemplate(40f, 120f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate Dsw1BrightwingCone = new FanTemplate(18f, 30f * MathConstants.DegToRad);

    // DSW2 shapes (verified against Upstream Endwalker/Ultimate/DSW2)
    internal static readonly GeometryTemplate Dsw2Circle2 = new CircleTemplate(2f);
    internal static readonly GeometryTemplate Dsw2Circle4 = new CircleTemplate(4f);
    internal static readonly GeometryTemplate Dsw2Circle7 = new CircleTemplate(7f);
    internal static readonly GeometryTemplate Dsw2Circle8 = new CircleTemplate(8f);
    internal static readonly GeometryTemplate Dsw2Circle15 = new CircleTemplate(15f);
    internal static readonly GeometryTemplate Dsw2Circle20 = new CircleTemplate(20f);
    internal static readonly GeometryTemplate Dsw2Circle24 = new CircleTemplate(24f);
    internal static readonly GeometryTemplate Dsw2Donut8_40 = new DonutTemplate(8f, 40f);
    internal static readonly GeometryTemplate Dsw2Donut8_50 = new DonutTemplate(8f, 50f);
    internal static readonly GeometryTemplate Dsw2Donut15_30 = new DonutTemplate(15f, 30f);
    internal static readonly GeometryTemplate Dsw2Donut20_35 = new DonutTemplate(20f, 35f);
    internal static readonly GeometryTemplate Dsw2Donut24_30 = new DonutTemplate(24f, 30f);
    internal static readonly GeometryTemplate Dsw2MercyCone = new FanTemplate(50f, 30f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate Dsw2MightCone = new FanTemplate(50f, 60f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate Dsw2DrachenlanceCone = new FanTemplate(13f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate Dsw2WyrmsbreathBaitCone = new FanTemplate(100f, 20f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate Dsw2SpiralThrustRect = RayRectangleTemplate.Symmetric(16f, 52f);
    internal static readonly GeometryTemplate Dsw2GeirskogulRect = RayRectangleTemplate.Symmetric(8f, 62f);
    internal static readonly GeometryTemplate Dsw2TwistingDiveRect = RayRectangleTemplate.Symmetric(10f, 60f);
    internal static readonly GeometryTemplate Dsw2Cauterize5Rect = RayRectangleTemplate.Symmetric(20f, 48f);
    internal static readonly GeometryTemplate Dsw2Spear5Rect = RayRectangleTemplate.Symmetric(10f, 50f);
    internal static readonly GeometryTemplate Dsw2SpiralPierceRect = RayRectangleTemplate.Symmetric(16f, 50f);
    internal static readonly GeometryTemplate Dsw2HallowedWingsRect = RayRectangleTemplate.Symmetric(22f, 50f);
    internal static readonly GeometryTemplate Dsw2Cauterize6Rect = RayRectangleTemplate.Symmetric(22f, 80f);
    internal static readonly GeometryTemplate Dsw2HotWingRect = RayRectangleTemplate.Symmetric(21f, 50f);
    internal static readonly GeometryTemplate Dsw2HotTailRect = RayRectangleTemplate.Symmetric(16f, 50f);
    internal static readonly GeometryTemplate Dsw2FlameBlastCross = new DungeonCrossTemplate(44f, 3f);

    // TOP shapes (verified against Upstream Endwalker/Ultimate/TOP)
    internal static readonly GeometryTemplate TopDonut10_40 = new DonutTemplate(10f, 40f);
    internal static readonly GeometryTemplate TopCircle3 = new CircleTemplate(3f);
    internal static readonly GeometryTemplate TopCircle5 = new CircleTemplate(5f);
    internal static readonly GeometryTemplate TopCircle6 = new CircleTemplate(6f);
    internal static readonly GeometryTemplate TopCircle7 = new CircleTemplate(7f);
    internal static readonly GeometryTemplate TopCircle8 = new CircleTemplate(8f);
    internal static readonly GeometryTemplate TopCircle10 = new CircleTemplate(10f);
    internal static readonly GeometryTemplate TopCircle11 = new CircleTemplate(11f);
    internal static readonly GeometryTemplate TopCircle15 = new CircleTemplate(15f);
    internal static readonly GeometryTemplate TopCircle20 = new CircleTemplate(20f);
    internal static readonly GeometryTemplate TopDonut6_12 = new DonutTemplate(6f, 12f);
    internal static readonly GeometryTemplate TopDonut12_18 = new DonutTemplate(12f, 18f);
    internal static readonly GeometryTemplate TopDonut18_24 = new DonutTemplate(18f, 24f);
    internal static readonly GeometryTemplate[] TopWaveRepeaterShapes =
        [TopCircle6, TopDonut6_12, TopDonut12_18, TopDonut18_24];

    internal static readonly GeometryTemplate TopSideRect = new ThaleiaBackRectTemplate(40f, 40f, -4f);
    internal static readonly GeometryTemplate TopCross100x5 = new DungeonCrossTemplate(100f, 5f);
    internal static readonly GeometryTemplate TopRearLaserRect = new ThaleiaBackRectTemplate(6f, 25f, 25f);
    internal static readonly GeometryTemplate TopOpticalLaserRect = RayRectangleTemplate.Symmetric(16f, 100f);
    internal static readonly GeometryTemplate TopFlameThrowerCone = new FanTemplate(65f, 60f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TopDiffuseCone = new FanTemplate(60f, 120f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TopWaveCannon50x6Rect = RayRectangleTemplate.Symmetric(6f, 50f);
    internal static readonly GeometryTemplate TopBladedanceCone = new FanTemplate(100f, 90f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TopSagittariusRect = RayRectangleTemplate.Symmetric(10f, 100f);
    internal static readonly GeometryTemplate TopMonitorCone = new FanTemplate(40f, 180f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TopP4Rect100x6 = RayRectangleTemplate.Symmetric(6f, 100f);
    internal static readonly GeometryTemplate TopDeltaHyperPulseRect = RayRectangleTemplate.Symmetric(8f, 100f);
    internal static readonly GeometryTemplate TopDeltaMonitorRect = RayRectangleTemplate.Symmetric(100f, 50f);
    internal static readonly GeometryTemplate TopSwivelCone = new FanTemplate(60f, 210f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TopSigmaHyperPulseRect = RayRectangleTemplate.Symmetric(6f, 100f);
    internal static readonly GeometryTemplate TopSigmaWaveCannonCone = new FanTemplate(100f, 45f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TopOmegaDiffuseCone = new FanTemplate(100f, 120f * MathConstants.DegToRad);
    internal static readonly GeometryTemplate TopCosmoArrowFirstRect = RayRectangleTemplate.Symmetric(10f, 40f);
    internal static readonly GeometryTemplate TopCosmoArrowRestRect = RayRectangleTemplate.Symmetric(5f, 100f);
    internal static readonly GeometryTemplate TopP6WaveCannonRect = RayRectangleTemplate.Symmetric(8f, 100f);

    // Verified against CN sqpack Action.ExtraCastTime100ms (CFC 788).
    internal static float Dsw1ExtraCastTime(uint aid) => aid switch
    {
        25302u => 1.0f, // HyperdimensionalSlash (Cast100ms=50, ExtraCastTime100ms=10)
        25310u => 0.5f, // Heavensflame (Cast100ms=70, ExtraCastTime100ms=5)
        _ => 0f,
    };

    // Verified against CN sqpack Action.ExtraCastTime100ms (CFC 788).
    internal static float Dsw2ExtraCastTime(uint aid) => aid switch
    {
        25310u => 0.5f, // Heavensflame (Cast100ms=70, ExtraCastTime100ms=5)
        25536u => 0.8f, // BroadSwingRL (Cast100ms=30, ExtraCastTime100ms=8)
        25537u => 0.8f, // BroadSwingLR (Cast100ms=30, ExtraCastTime100ms=8)
        25546u => 0.7f, // AscalonsMercyRevealed (Cast100ms=33, ExtraCastTime100ms=7)
        25548u => 0.3f, // LightningStorm (Cast100ms=57, ExtraCastTime100ms=3)
        25550u => 1.3f, // DragonsRage (Cast100ms=47, ExtraCastTime100ms=13)
        25552u => 1.0f, // DragonsGaze (Cast100ms=40, ExtraCastTime100ms=10)
        25557u => 1.7f, // HeavyImpact (Cast100ms=43, ExtraCastTime100ms=17)
        25563u => 1.0f, // DimensionalCollapse (Cast100ms=80, ExtraCastTime100ms=10)
        25566u => 2.8f, // Conviction1 (Cast100ms=82, ExtraCastTime100ms=28)
        25572u => 0.5f, // AltarFlare (Cast100ms=35, ExtraCastTime100ms=5)
        25574u => 0.5f, // HiemalStorm (Cast100ms=70, ExtraCastTime100ms=5)
        26379u => 0.6f, // Drachenlance (Cast100ms=29, ExtraCastTime100ms=6)
        26381u => 0.7f, // DiveFromGrace (Cast100ms=50, ExtraCastTime100ms=7)
        26819u => 0.7f, // MirageDive (Cast100ms=30, ExtraCastTime100ms=7)
        27541u => 0.7f, // WingsOfSalvation (Cast100ms=53, ExtraCastTime100ms=7)
        27939u => 1.0f, // HallowedWingsLN (Cast100ms=75, ExtraCastTime100ms=10)
        27940u => 1.0f, // HallowedWingsLF (Cast100ms=75, ExtraCastTime100ms=10)
        27942u => 1.0f, // HallowedWingsRN (Cast100ms=75, ExtraCastTime100ms=10)
        27943u => 1.0f, // HallowedWingsRF (Cast100ms=75, ExtraCastTime100ms=10)
        27947u => 1.0f, // HotWing (Cast100ms=55, ExtraCastTime100ms=10)
        27949u => 1.0f, // HotTail (Cast100ms=55, ExtraCastTime100ms=10)
        27954u => 0.7f, // DreadWyrmsbreathNormal (Cast100ms=63, ExtraCastTime100ms=7)
        27955u => 0.7f, // DreadWyrmsbreathGlow (Cast100ms=63, ExtraCastTime100ms=7)
        27956u => 0.7f, // GreatWyrmsbreathNormal (Cast100ms=63, ExtraCastTime100ms=7)
        27957u => 0.7f, // GreatWyrmsbreathGlow (Cast100ms=63, ExtraCastTime100ms=7)
        27973u => 1.4f, // WrothFlames (Cast100ms=25, ExtraCastTime100ms=14)
        28051u => 0.7f, // AkhMornsEdge (Cast100ms=60, ExtraCastTime100ms=7)
        28057u => 1.0f, // GigaflaresEdge (Cast100ms=80, ExtraCastTime100ms=10)
        28059u => 0.9f, // ExaflaresEdge (Cast100ms=60, ExtraCastTime100ms=9)
        28206u => 0.7f, // MornAfahsEdge (Cast100ms=100, ExtraCastTime100ms=7)
        28590u => 0.5f, // HeavensStake (Cast100ms=70, ExtraCastTime100ms=5)
        28650u => 2.8f, // Conviction3 (Cast100ms=82, ExtraCastTime100ms=28)
        29563u => 2.8f, // Conviction2 (Cast100ms=92, ExtraCastTime100ms=28)
        _ => 0f,
    };

    // Verified against CN sqpack Action.ExtraCastTime100ms (CFC 908).
    internal static float ExtraCastTime(uint aid) => aid switch
    {
        31599u => 1.0f, // LatentDefect (Cast100ms=90, ExtraCastTime100ms=10)
        31654u => 2.4f, // CosmoDive (Cast100ms=56, ExtraCastTime100ms=24)
        31648u => 14.4f, // RunMi (Cast100ms=160, ExtraCastTime100ms=144)
        _ => 0f,
    };

    internal static readonly BozjaDefinition TOP = new(
        "TOP",
        "阿尔法欧米茄",
        TOPPrimaryOid,
        0,
        TOPCenter,
        TOPArena20,
        [
            new("P1ProgramLoop", [], BozjaRuleKind.Artillery),
            new("P1Pantokrator", [], BozjaRuleKind.Artillery),
            new("P1BallisticImpact", [31500u], BozjaRuleKind.Aoe, TopCircle5),
            new("P1FlameThrower", [31501u, 32368u], BozjaRuleKind.Artillery),
            new("P1DiffuseWaveCannonKyrios", [], BozjaRuleKind.Artillery),
            new("P1WaveCannonKyrios", [], BozjaRuleKind.Artillery),
            new("P2Invincibility", [], BozjaRuleKind.Artillery),
            new("P2PacketFilter", [], BozjaRuleKind.Artillery),
            new("SolarRayM", [32362u], BozjaRuleKind.Artillery),
            new("SolarRayF", [32363u], BozjaRuleKind.Artillery),
            new("P2PartySynergy", [], BozjaRuleKind.Artillery),
            new("P2PartySynergyDoubleAOEs", [], BozjaRuleKind.Artillery),
            new("P2PartySynergyOptimizedFire", [], BozjaRuleKind.Artillery),
            new("P2PartySynergyOpticalLaser", [], BozjaRuleKind.Artillery),
            new("P2PartySynergyDischarger", [], BozjaRuleKind.Artillery),
            new("P2PartySynergyEfficientBladework", [], BozjaRuleKind.Artillery),
            new("P2PartySynergySpotlight", [], BozjaRuleKind.Artillery),
            new("P2OptimizedPassageOfArms", [], BozjaRuleKind.Artillery),
            new("P2OptimizedBladedance", [], BozjaRuleKind.Artillery),
            new("P2OptimizedSagittariusArrow", [31539u], BozjaRuleKind.Aoe, TopSagittariusRect),
            new("P2BeyondDefense", [32369u, 31527u], BozjaRuleKind.Artillery),
            new("P2CosmoMemory", [], BozjaRuleKind.Artillery),
            new("P3SniperCannon", [], BozjaRuleKind.Artillery),
            new("P3WaveRepeater", [31567u], BozjaRuleKind.Artillery),
            new("P3ColossalBlow", [], BozjaRuleKind.Artillery),
            new("P3IntermissionVoidzone", [], BozjaRuleKind.Artillery),
            new("P3HelloWorld", [31583u, 31584u], BozjaRuleKind.Artillery),
            new("P3OversampledWaveCannon", [31595u, 31596u], BozjaRuleKind.Artillery),
            new("P3OversampledWaveCannonSpread", [31595u, 31596u], BozjaRuleKind.Artillery),
            new("P4WaveCannonProtean", [31617u], BozjaRuleKind.Artillery),
            new("P4WaveCannonStack", [], BozjaRuleKind.Artillery),
            new("P4WaveCannonProteanAOE", [31616u], BozjaRuleKind.Aoe, TopP4Rect100x6),
            new("P4BlueScreen", [], BozjaRuleKind.Artillery),
            new("P5SolarRay", [33196u, 33197u], BozjaRuleKind.Artillery),
            new("P5DeltaOpticalLaser", [], BozjaRuleKind.Artillery),
            new("P5Delta", [31482u, 31638u, 31639u, 31636u, 31637u], BozjaRuleKind.Artillery),
            new("P5DeltaExplosion", [31482u], BozjaRuleKind.Aoe, TopCircle3),
            new("P5DeltaHyperPulse", [31600u], BozjaRuleKind.Artillery),
            new("P5DeltaOversampledWaveCannon", [31638u, 31639u], BozjaRuleKind.Artillery),
            new("P5DeltaSwivelCannon", [31636u, 31637u], BozjaRuleKind.Artillery),
            new("P5NearDistantWorld", [], BozjaRuleKind.Artillery),
            new("P5Sigma", [], BozjaRuleKind.Artillery),
            new("P5SigmaWaveCannon", [31603u], BozjaRuleKind.Artillery),
            new("P5SigmaHyperPulse", [], BozjaRuleKind.Artillery),
            new("P5SigmaTowers", [], BozjaRuleKind.Artillery),
            new("P5SigmaRearLasers", [], BozjaRuleKind.Artillery),
            new("P5SigmaDoubleAOEs", [], BozjaRuleKind.Artillery),
            new("P5SigmaNearDistantWorld", [], BozjaRuleKind.Artillery),
            new("P5OmegaNearDistantWorld", [], BozjaRuleKind.Artillery),
            new("P5OmegaDoubleAOEs", [], BozjaRuleKind.Artillery),
            new("P5OmegaDiffuseWaveCannon", [31643u, 31644u], BozjaRuleKind.Artillery),
            new("P5OmegaOversampledWaveCannon", [31638u, 31639u], BozjaRuleKind.Artillery),
            new("P5OmegaBlaster", [], BozjaRuleKind.Artillery),
            new("P5BlindFaith", [32626u], BozjaRuleKind.Artillery),
            new("P6FlashGale", [], BozjaRuleKind.Artillery),
            new("P6CosmoArrow", [31651u], BozjaRuleKind.Artillery),
            new("P6CosmoDive", [31654u], BozjaRuleKind.Artillery),
            new("P6WaveCannonExaflare", [31661u], BozjaRuleKind.Artillery),
            new("P6WaveCannonPuddle", [31663u], BozjaRuleKind.Aoe, TopCircle6),
            new("P6WaveCannonProteans", [31657u], BozjaRuleKind.Artillery),
            new("P6WaveCannonWildCharge", [31657u], BozjaRuleKind.Artillery),
            new("P6CosmoMeteorPuddles", [31666u], BozjaRuleKind.Aoe, TopCircle10),
            new("P6CosmoMeteorSpread", [], BozjaRuleKind.Artillery),
            new("P6CosmoMeteorAddComet", [], BozjaRuleKind.Artillery),
            new("P6CosmoMeteorAddMeteor", [], BozjaRuleKind.Artillery),
            new("P6CosmoMeteorFlares", [], BozjaRuleKind.Artillery),
        ],
        Territory: TOPTerritory,
        PullRadius: 20f,
        SampleRadius: 20f);

    internal static readonly BozjaDefinition DSW1 = new(
        "DSW1",
        "龙威骑神托尔丹",
        DSW1PrimaryOid,
        0,
        DSW1Center,
        DSW1ArenaSquare22,
        [
            new("EmptyDimension", [25306u], BozjaRuleKind.Aoe, Dsw1Donut6_70),
            new("FullDimension", [25307u], BozjaRuleKind.Aoe, Dsw1Circle6),
            new("HoliestHallowing", [25296u], BozjaRuleKind.Artillery),
            new("HolyShieldBash", [25297u], BozjaRuleKind.Artillery),
            new("HolyBladedance", [25299u], BozjaRuleKind.Artillery),
            new("Heavensblaze", [25309u], BozjaRuleKind.Artillery),
            new("HyperdimensionalSlash", [], BozjaRuleKind.Artillery),
            new("ShiningBladeKnockback", [25308u], BozjaRuleKind.Artillery),
            new("ShiningBladeFlares", [25295u], BozjaRuleKind.Artillery),
            new("ShiningBladeExecution", [], BozjaRuleKind.Artillery),
            new("HeavensflameAOE", [], BozjaRuleKind.Artillery),
            new("HeavensflameKnockback", [25308u], BozjaRuleKind.Artillery),
            new("PureOfHeartBrightwing", [], BozjaRuleKind.Artillery),
            new("PureOfHeartSkyblindBait", [], BozjaRuleKind.Artillery),
            new("PureOfHeartSkyblind", [25370u], BozjaRuleKind.Aoe, Dsw1Circle3),
        ],
        SquarePull: true,
        Territory: DSW1Territory,
        PullRadius: 22f,
        SampleRadius: 22f);

    internal static readonly BozjaDefinition DSW2 = new(
        "DSW2",
        "龙威骑神托尔丹",
        DSW2PrimaryOid,
        0,
        DSW1Center,
        DSW2ArenaCircle21,
        [
            new("P2AscalonsMercyConcealed", [25545u], BozjaRuleKind.Aoe, Dsw2MercyCone),
            new("AscalonMight", [], BozjaRuleKind.Artillery),
            new("P2StrengthOfTheWard1LightningStorm", [], BozjaRuleKind.Artillery),
            new("P2StrengthOfTheWard1SpiralThrust", [25556u], BozjaRuleKind.Artillery),
            new("P2StrengthOfTheWard1HeavyImpact", [25558u, 25559u, 25560u, 25561u, 25562u], BozjaRuleKind.Artillery),
            new("P2StrengthOfTheWard2SpreadStack", [], BozjaRuleKind.Artillery),
            new("P2StrengthOfTheWard2Voidzones", [25564u], BozjaRuleKind.Aoe, Dsw1Circle9),
            new("P2StrengthOfTheWard2Charges", [25297u], BozjaRuleKind.Artillery),
            new("P2StrengthOfTheWard2Towers", [25567u], BozjaRuleKind.Artillery),
            new("P2SanctityOfTheWard1Gaze", [25552u, 25553u], BozjaRuleKind.Artillery),
            new("P2SanctityOfTheWard1Sever", [], BozjaRuleKind.Artillery),
            new("P2SanctityOfTheWard1Flares", [25295u, 25570u], BozjaRuleKind.Artillery),
            new("P2SanctityOfTheWard1Hints", [], BozjaRuleKind.Artillery),
            new("P2SanctityOfTheWard2HeavensStakeCircles", [28591u], BozjaRuleKind.Aoe, Dsw2Circle7),
            new("P2SanctityOfTheWard2HeavensStakeDonut", [28592u], BozjaRuleKind.Aoe, Dsw2Donut15_30),
            new("P2SanctityOfTheWard2HiemalStorm", [], BozjaRuleKind.Artillery),
            new("P2SanctityOfTheWard2Towers1", [29564u], BozjaRuleKind.Artillery),
            new("P2SanctityOfTheWard2VoidzoneFire", [], BozjaRuleKind.Artillery),
            new("P2SanctityOfTheWard2VoidzoneIce", [], BozjaRuleKind.Artillery),
            new("P2SanctityOfTheWard2Towers2", [28651u], BozjaRuleKind.Artillery),
            new("P2SanctityOfTheWard2Knockback", [25308u], BozjaRuleKind.Artillery),
            new("P2UltimateEnd", [], BozjaRuleKind.Artillery),
            new("P2Discomposed", [], BozjaRuleKind.Artillery),
            new("P2BroadSwing", [25536u, 25537u, 25538u], BozjaRuleKind.Artillery),
            new("P3DiveFromGrace", [26385u], BozjaRuleKind.Artillery),
            new("P3Geirskogul", [26378u], BozjaRuleKind.Artillery),
            new("P3GnashAndLash", [26386u, 26387u], BozjaRuleKind.Artillery),
            new("P3Drachenlance", [26380u], BozjaRuleKind.Aoe, Dsw2DrachenlanceCone),
            new("P3DarkdragonDiveCounter", [26391u, 26392u, 26393u, 26394u], BozjaRuleKind.Artillery),
            new("P3SoulTether", [], BozjaRuleKind.Artillery),
            new("P4Resentment", [], BozjaRuleKind.Artillery),
            new("P4Hatebound", [], BozjaRuleKind.Artillery),
            new("P4MirageDive", [], BozjaRuleKind.Artillery),
            new("P4IntermissionBrightwing", [], BozjaRuleKind.Artillery),
            new("P4IntermissionSkyblindBait", [], BozjaRuleKind.Artillery),
            new("P4IntermissionSkyblind", [25370u], BozjaRuleKind.Aoe, Dsw1Circle3),
            new("P4Haurchefant", [], BozjaRuleKind.Artillery),
            new("P5Surrender", [], BozjaRuleKind.Artillery),
            new("P5WrathOfTheHeavensSkywardLeap", [], BozjaRuleKind.Artillery),
            new("P5WrathOfTheHeavensSpiralPierce", [], BozjaRuleKind.Artillery),
            new("P5TwistingDive", [27531u], BozjaRuleKind.Aoe, Dsw2TwistingDiveRect),
            new("P5WrathOfTheHeavensChainLightning", [], BozjaRuleKind.Artillery),
            new("P5WrathOfTheHeavensEmptyDimension", [25306u], BozjaRuleKind.Artillery),
            new("P5WrathOfTheHeavensCauterizeBait", [], BozjaRuleKind.Artillery),
            new("P5WrathOfTheHeavensTwister", [], BozjaRuleKind.Artillery),
            new("P5WrathOfTheHeavensAscalonsMercyRevealed", [25546u], BozjaRuleKind.Artillery),
            new("P5Cauterize", [27533u, 27534u], BozjaRuleKind.Aoe, Dsw2Cauterize5Rect),
            new("P5WrathOfTheHeavensAltarFlare", [25573u], BozjaRuleKind.Aoe, Dsw2Circle8),
            new("P5WrathOfTheHeavensLiquidHeaven", [27537u], BozjaRuleKind.Artillery),
            new("P5DeathOfTheHeavensHeavyImpact", [25558u, 25559u, 25560u, 25561u, 25562u], BozjaRuleKind.Artillery),
            new("P5DeathOfTheHeavensGaze", [25552u, 25553u], BozjaRuleKind.Artillery),
            new("P5DeathOfTheHeavensDooms", [], BozjaRuleKind.Artillery),
            new("P5SpearOfTheFury", [27539u], BozjaRuleKind.Aoe, Dsw2Spear5Rect),
            new("P5DeathOfTheHeavensLightningStorm", [], BozjaRuleKind.Artillery),
            new("P5DeathOfTheHeavensHeavensflame", [25308u, 27542u], BozjaRuleKind.Artillery),
            new("P5DeathOfTheHeavensMeteorCircle", [], BozjaRuleKind.Artillery),
            new("P6HPCheck", [], BozjaRuleKind.Artillery),
            new("P6Wyrmsbreath1", [27954u, 27955u, 27956u, 27957u], BozjaRuleKind.Artillery),
            new("P6Wyrmsbreath2", [27954u, 27955u, 27956u, 27957u], BozjaRuleKind.Artillery),
            new("P6WyrmsbreathTankbusterShared", [], BozjaRuleKind.Artillery),
            new("P6WyrmsbreathTankbusterSolo", [], BozjaRuleKind.Artillery),
            new("P6WyrmsbreathCone", [], BozjaRuleKind.Artillery),
            new("P6SwirlingBlizzard", [27960u], BozjaRuleKind.Aoe, Dsw2Donut20_35),
            new("P6MortalVow", [], BozjaRuleKind.Artillery),
            new("P6AkhAfah", [27971u], BozjaRuleKind.Artillery),
            new("P6HallowedWings", [27939u, 27940u, 27942u, 27943u], BozjaRuleKind.Artillery),
            new("P6CauterizeN", [27966u], BozjaRuleKind.Artillery),
            new("P6HallowedPlume1", [27939u, 27940u, 27942u, 27943u], BozjaRuleKind.Artillery),
            new("P6HallowedPlume2", [27939u, 27940u, 27942u, 27943u], BozjaRuleKind.Artillery),
            new("P6HotWingTail", [27948u, 27950u], BozjaRuleKind.Artillery),
            new("P7PhaseChange", [], BozjaRuleKind.Artillery),
            new("P6WrothFlames", [27967u, 26409u], BozjaRuleKind.Artillery),
            new("P6AkhMorn", [27974u], BozjaRuleKind.Artillery),
            new("P6AkhMornVoidzone", [], BozjaRuleKind.Artillery),
            new("P6SpreadingEntangledFlames", [], BozjaRuleKind.Artillery),
            new("P6TouchdownCauterize", [27966u, 27967u], BozjaRuleKind.Artillery),
            new("P6TouchdownPyretic", [], BozjaRuleKind.Artillery),
            new("P6Touchdown", [], BozjaRuleKind.Artillery),
            new("P6Enrage", [27937u], BozjaRuleKind.Artillery),
            new("P7Shockwave", [], BozjaRuleKind.Artillery),
            new("P7AlternativeEnd", [], BozjaRuleKind.Artillery),
            new("P7ExaflaresEdge", [28060u], BozjaRuleKind.Artillery),
            new("P7FlamesIceOfAscalon", [], BozjaRuleKind.Artillery),
            new("P7Trinity", [], BozjaRuleKind.Artillery),
            new("P7AkhMornsEdge", [29452u, 29453u, 29454u], BozjaRuleKind.Artillery),
            new("P7GigaflaresEdge", [28058u, 28114u, 28115u], BozjaRuleKind.Artillery),
            new("P7MornAfahsEdge", [29455u, 29456u, 29457u], BozjaRuleKind.Artillery),
        ],
        Territory: DSW1Territory,
        PullRadius: 21f,
        SampleRadius: 21f);
}
