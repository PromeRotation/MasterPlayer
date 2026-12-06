using System.Numerics;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class EndwalkerExtremeCatalog
{
    internal static readonly Vector3 ArenaCenter = new(100f, 0f, 100f);

    internal static readonly ClipperPolygon ZodiarkPoly;
    internal static readonly IGeometryShape ZodiarkArena;
    internal static readonly ClipperPolygon HydaelynPoly;
    internal static readonly IGeometryShape HydaelynArena;
    internal static readonly ClipperPolygon EndsingerPoly;
    internal static readonly IGeometryShape EndsingerArena;
    internal static readonly ClipperPolygon BarbaricciaPoly;
    internal static readonly IGeometryShape BarbaricciaArena;
    internal static readonly ClipperPolygon RubicantePoly;
    internal static readonly IGeometryShape RubicanteArena;
    internal static readonly ClipperPolygon GolbezPoly;
    internal static readonly IGeometryShape GolbezArena;
    internal static readonly ClipperPolygon ZeromusPoly;
    internal static readonly IGeometryShape ZeromusArena;

    internal static readonly BozjaDefinition Ex1Zodiark;
    internal static readonly BozjaDefinition Ex2Hydaelyn;
    internal static readonly BozjaDefinition Ex3Endsinger;
    internal static readonly BozjaDefinition Ex4Barbariccia;
    internal static readonly BozjaDefinition Ex5Rubicante;
    internal static readonly BozjaDefinition Ex6Golbez;
    internal static readonly BozjaDefinition Ex7Zeromus;
    internal static readonly BozjaDefinition[] Definitions;

    static EndwalkerExtremeCatalog()
    {
        ZodiarkPoly = ClipperPolygon.Difference(
            [[new(80f, 80f), new(120f, 80f), new(120f, 120f), new(80f, 120f)]], [],
            out _, out _, out _, out _);
        ZodiarkArena = ZodiarkPoly.ToArenaGeometry(ArenaCenter);

        HydaelynPoly = ClipperPolygon.Difference([PolygonVertices(new(100f, 100f), 20f, 48)], [],
            out _, out _, out _, out _);
        HydaelynArena = HydaelynPoly.ToArenaGeometry(ArenaCenter);

        EndsingerPoly = ClipperPolygon.Difference([PolygonVertices(new(100f, 100f), 20f, 48)], [],
            out _, out _, out _, out _);
        EndsingerArena = EndsingerPoly.ToArenaGeometry(ArenaCenter);

        Ex1Zodiark = new("Ex1Zodiark", "佐迪亚克暝暗歼灭战", 0x324Du, 0,
            ArenaCenter, ZodiarkArena,
        [
            new("Apomnemoneumata", [28027u], BozjaRuleKind.Artillery),
            new("Phlegethon", [26602u], BozjaRuleKind.Aoe, new CircleTemplate(5f)),
            new("Styx", [], BozjaRuleKind.Artillery),
            new("Adikia", [25513u, 26610u], BozjaRuleKind.Artillery, new CircleTemplate(21f)),
            new("Algedon", [26606u], BozjaRuleKind.Artillery, RayRectangleTemplate.Symmetric(30f, 60f)),
            new("Ania", [27491u], BozjaRuleKind.Artillery),
            new("AstralEclipse", [], BozjaRuleKind.Artillery),
            new("Exoterikos", [26596u, 26597u, 26598u], BozjaRuleKind.Artillery),
            new("Paradeigma", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 993);

        Ex2Hydaelyn = new("Ex2Hydaelyn", "海德林晖光歼灭战", 0x34EDu, 0,
            ArenaCenter, HydaelynArena,
        [
            new("HerosSundering", [26047u], BozjaRuleKind.Artillery, new FanTemplate(40f, 90f * MathConstants.DegToRad)),
            new("Aureole", [26256u, 28436u, 27794u, 28434u], BozjaRuleKind.Aoe, new FanTemplate(40f, 150f * MathConstants.DegToRad)),
            new("MousaScorn", [26048u], BozjaRuleKind.Artillery, new CircleTemplate(4f)),
            new("PureCrystal", [26045u], BozjaRuleKind.Artillery),
            new("Exodus", [26155u], BozjaRuleKind.Artillery),
            new("Crystallize", [], BozjaRuleKind.Artillery),
            new("Echoes", [], BozjaRuleKind.Artillery),
            new("InfralateralArc", [], BozjaRuleKind.Artillery),
            new("IntermissionAdds", [], BozjaRuleKind.Artillery),
            new("Lightwave1", [], BozjaRuleKind.Artillery),
            new("Lightwave2", [], BozjaRuleKind.Artillery),
            new("Lightwave3", [], BozjaRuleKind.Artillery),
            new("ParhelicCircle", [26031u], BozjaRuleKind.Artillery),
            new("Parhelion", [26034u], BozjaRuleKind.Artillery),
            new("ShiningSaber", [], BozjaRuleKind.Artillery),
            new("Spectrum", [], BozjaRuleKind.Artillery),
            new("WeaponTracker", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 996);

        Ex3Endsinger = new("Ex3Endsinger", "终极之战", 0x38BFu, 0,
            ArenaCenter, EndsingerArena,
        [
            new("Elegeia", [28663u], BozjaRuleKind.Artillery),
            new("Telomania", [29381u], BozjaRuleKind.Artillery),
            new("UltimateFate", [28722u], BozjaRuleKind.Artillery),
            new("Hubris", [28717u], BozjaRuleKind.Artillery),
            new("Eironeia", [28720u], BozjaRuleKind.Artillery),
            new("DespairUnforgotten", [], BozjaRuleKind.Artillery),
            new("Elenchos", [28706u, 28705u], BozjaRuleKind.Artillery),
            new("Endsong", [], BozjaRuleKind.Artillery),
            new("Planets", [28668u], BozjaRuleKind.Artillery),
            new("TwinsongAporrhoia", [28678u, 28680u, 28681u, 28682u, 28689u], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 998);

        BarbaricciaPoly = ClipperPolygon.Difference([PolygonVertices(new(100f, 100f), 20f, 48)], [],
            out _, out _, out _, out _);
        BarbaricciaArena = BarbaricciaPoly.ToArenaGeometry(ArenaCenter);

        RubicantePoly = ClipperPolygon.Difference([PolygonVertices(new(100f, 100f), 20f, 64)], [],
            out _, out _, out _, out _);
        RubicanteArena = RubicantePoly.ToArenaGeometry(ArenaCenter);

        GolbezPoly = ClipperPolygon.Difference(
            [[new(85f, 85f), new(115f, 85f), new(115f, 115f), new(85f, 115f)]], [],
            out _, out _, out _, out _);
        GolbezArena = GolbezPoly.ToArenaGeometry(ArenaCenter);

        ZeromusPoly = ClipperPolygon.Difference(
            [[new(80f, 80f), new(120f, 80f), new(120f, 120f), new(80f, 120f)]], [],
            out _, out _, out _, out _);
        ZeromusArena = ZeromusPoly.ToArenaGeometry(ArenaCenter);

        Ex4Barbariccia = new("Ex4Barbariccia", "巴尔巴莉希娅歼殛战", 0x39CEu, 0,
            ArenaCenter, BarbaricciaArena,
        [
            new("StiffBreeze", [], BozjaRuleKind.Artillery),
            new("VoidAeroTankbuster", [30065u], BozjaRuleKind.Artillery),
            new("RagingStorm", [], BozjaRuleKind.Artillery),
            new("SavageBarbery", [30068u, 30069u, 30074u, 30075u], BozjaRuleKind.Artillery),
            new("HairRaid", [30077u, 30079u], BozjaRuleKind.Artillery),
            new("HairSprayDeadlyTwist", [30118u, 30119u], BozjaRuleKind.Artillery),
            new("Tangle", [30123u], BozjaRuleKind.Artillery),
            new("HairFlayUpbraid", [29715u, 30120u], BozjaRuleKind.Artillery),
            new("SecretBreezeCones", [29717u], BozjaRuleKind.Artillery),
            new("SecretBreezeProteans", [], BozjaRuleKind.Artillery),
            new("CurlingIron", [], BozjaRuleKind.Artillery),
            new("Catabasis", [], BozjaRuleKind.Artillery),
            new("BrutalRush", [30085u], BozjaRuleKind.Artillery),
            new("WarningGale", [30087u], BozjaRuleKind.Artillery),
            new("WindingGale", [29830u], BozjaRuleKind.Artillery),
            new("BoulderBreak", [29571u], BozjaRuleKind.Artillery),
            new("WindingGaleCharge", [30089u], BozjaRuleKind.Artillery),
            new("Boulder", [30109u], BozjaRuleKind.Artillery),
            new("BrittleBoulder", [30110u], BozjaRuleKind.Artillery),
            new("TornadoChainInner", [30092u], BozjaRuleKind.Artillery),
            new("TornadoChainOuter", [30093u], BozjaRuleKind.Artillery),
            new("KnuckleDrum", [], BozjaRuleKind.Artillery),
            new("KnuckleDrumLast", [], BozjaRuleKind.Artillery),
            new("BlowAwayRaidwide", [], BozjaRuleKind.Artillery),
            new("BlowAwayPuddle", [30102u], BozjaRuleKind.Artillery),
            new("ImpactAOE", [30112u], BozjaRuleKind.Artillery),
            new("ImpactKnockback", [30113u], BozjaRuleKind.Artillery),
            new("BoldBoulderTrample", [30107u, 30114u], BozjaRuleKind.Artillery),
            new("BlusteryRuler", [30096u], BozjaRuleKind.Artillery),
            new("DryBlowsRaidwide", [], BozjaRuleKind.Artillery),
            new("DryBlowsPuddle", [30100u], BozjaRuleKind.Artillery),
            new("IronOut", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 1072);

        Ex5Rubicante = new("Ex5Rubicante", "卢比坎特歼殛战", 0x3D8Cu, 0,
            ArenaCenter, RubicanteArena,
        [
            new("ShatteringHeatBoss", [32045u], BozjaRuleKind.Artillery),
            new("OrdealOfPurgation", [31983u, 31984u, 33001u], BozjaRuleKind.Artillery),
            new("ArchInferno", [31993u], BozjaRuleKind.Artillery),
            new("InfernoDevilFirst", [31995u], BozjaRuleKind.Artillery),
            new("InfernoDevilRest", [31996u], BozjaRuleKind.Artillery),
            new("SpikeOfFlame", [32002u], BozjaRuleKind.Artillery),
            new("FourfoldFlame", [32003u], BozjaRuleKind.Artillery),
            new("TwinfoldFlame", [32004u], BozjaRuleKind.Artillery),
            new("Conflagration", [31997u], BozjaRuleKind.Artillery),
            new("RadialFlagration", [], BozjaRuleKind.Artillery),
            new("GreaterFlamesent", [], BozjaRuleKind.Artillery),
            new("FlamesentNS", [], BozjaRuleKind.Artillery),
            new("FlamesentSS", [], BozjaRuleKind.Artillery),
            new("FlamesentNC", [], BozjaRuleKind.Artillery),
            new("GhastlyTorch", [], BozjaRuleKind.Artillery),
            new("ShatteringHeatAdd", [], BozjaRuleKind.Artillery),
            new("GhastlyWind", [], BozjaRuleKind.Artillery),
            new("GhastlyFlame", [32013u], BozjaRuleKind.Artillery),
            new("BlazingRapture", [], BozjaRuleKind.Artillery),
            new("Welts", [], BozjaRuleKind.Artillery),
            new("Flamerake", [32025u, 32027u, 32028u, 32030u, 32029u, 32031u], BozjaRuleKind.Artillery),
            new("InfernoSpread", [32016u], BozjaRuleKind.Artillery),
            new("ScaldingSignal", [32036u], BozjaRuleKind.Artillery),
            new("ScaldingRing", [32037u], BozjaRuleKind.Artillery),
            new("ScaldingFleetFirst", [], BozjaRuleKind.Artillery),
            new("SweepingImmolation", [32032u, 32033u], BozjaRuleKind.Artillery),
            new("PartialTotalImmolation", [32034u, 32035u], BozjaRuleKind.Artillery),
            new("ScaldingFleetSecond", [32039u], BozjaRuleKind.Artillery),
            new("Dualfire", [], BozjaRuleKind.Artillery),
            new("FlamespireClaw", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 1096);

        Ex6Golbez = new("Ex6Golbez", "高贝扎歼殛战", 0x3F57u, 0,
            ArenaCenter, GolbezArena,
        [
            new("Terrastorm", [33894u], BozjaRuleKind.Artillery),
            new("LingeringSpark", [33898u], BozjaRuleKind.Artillery),
            new("PhasesOfTheBladeFront", [34523u], BozjaRuleKind.Artillery),
            new("PhasesOfTheBladeBack", [34546u], BozjaRuleKind.Artillery),
            new("GaleSphere", [33880u, 33881u, 33882u, 33883u], BozjaRuleKind.Artillery),
            new("ArcticAssault", [33889u], BozjaRuleKind.Artillery),
            new("VoidBlizzard", [33890u], BozjaRuleKind.Artillery),
            new("VoidAero", [33884u], BozjaRuleKind.Artillery),
            new("VoidTornado", [33885u], BozjaRuleKind.Artillery),
            new("VoidMeteor", [], BozjaRuleKind.Artillery),
            new("BlackFang", [], BozjaRuleKind.Artillery),
            new("AzdajasShadow", [33912u, 33913u], BozjaRuleKind.Artillery),
            new("FlamesOfEventide", [], BozjaRuleKind.Artillery),
            new("PhasesOfTheShadowFront", [34535u], BozjaRuleKind.Artillery),
            new("PhasesOfTheShadowBack", [34543u], BozjaRuleKind.Artillery),
            new("RisingBeacon", [34540u], BozjaRuleKind.Artillery),
            new("RisingRing", [34541u], BozjaRuleKind.Artillery),
            new("BurningShade", [33940u], BozjaRuleKind.Artillery),
            new("ImmolatingShade", [33942u], BozjaRuleKind.Artillery),
            new("DragonsDescent", [], BozjaRuleKind.Artillery),
            new("DoubleMeteor", [], BozjaRuleKind.Artillery),
            new("Explosion", [33949u, 33950u], BozjaRuleKind.Artillery),
            new("Cauterize", [], BozjaRuleKind.Artillery),
            new("VoidStardust", [33958u, 33960u], BozjaRuleKind.Artillery),
            new("AbyssalQuasar", [33963u], BozjaRuleKind.Artillery),
            new("EventideFallTriad", [33925u, 33920u], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 15f, Territory: 1141);

        Ex7Zeromus = new("Ex7Zeromus", "泽罗姆斯歼殛战", 0x40ADu, 0,
            ArenaCenter, ZeromusArena,
        [
            new("AbyssalEchoes", [35650u], BozjaRuleKind.Artillery),
            new("SableThread", [], BozjaRuleKind.Artillery),
            new("DarkMatter", [], BozjaRuleKind.Artillery),
            new("ForkedLightningDarkBeckons", [], BozjaRuleKind.Artillery),
            new("VisceralWhirl", [35652u, 35653u, 35655u, 35656u], BozjaRuleKind.Artillery),
            new("MiasmicBlast", [35657u], BozjaRuleKind.Artillery),
            new("VoidBio", [], BozjaRuleKind.Artillery),
            new("BondsOfDarkness", [], BozjaRuleKind.Artillery),
            new("DarkDivides", [], BozjaRuleKind.Artillery),
            new("FlareTowers", [35680u], BozjaRuleKind.Artillery),
            new("FlareScald", [], BozjaRuleKind.Artillery),
            new("ProminenceSpine", [35683u], BozjaRuleKind.Artillery),
            new("SparklingBrandingFlare", [35684u, 35685u], BozjaRuleKind.Artillery),
            new("Nox", [36138u], BozjaRuleKind.Artillery),
            new("BigBangPuddle", [35662u], BozjaRuleKind.Artillery),
            new("BigBangSpread", [35806u], BozjaRuleKind.Artillery),
            new("BigCrunchPuddle", [36145u], BozjaRuleKind.Artillery),
            new("BigCrunchSpread", [36146u], BozjaRuleKind.Artillery),
            new("MeteorImpactProximity", [35676u], BozjaRuleKind.Artillery),
            new("MeteorImpactCharge", [], BozjaRuleKind.Artillery),
            new("MeteorImpactExplosion", [36148u], BozjaRuleKind.Artillery),
            new("BlackHole", [], BozjaRuleKind.Artillery),
            new("FracturedEventide", [35646u], BozjaRuleKind.Artillery),
            new("NostalgiaDimensionalSurge", [35710u], BozjaRuleKind.Artillery),
            new("Nostalgia", [], BozjaRuleKind.Artillery),
            new("FlowOfTheAbyssDimensionalSurge", [35714u], BozjaRuleKind.Artillery),
            new("FlowOfTheAbyssSpreadStack", [35702u, 35703u], BozjaRuleKind.Artillery),
            new("FlowOfTheAbyssAkhRhai", [], BozjaRuleKind.Artillery),
            new("ChasmicNails", [35705u, 35706u, 35707u, 35708u, 35709u], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20f, Territory: 1169);

        Definitions =
        [
            Ex1Zodiark,
            Ex2Hydaelyn,
            Ex3Endsinger,
            Ex4Barbariccia,
            Ex5Rubicante,
            Ex6Golbez,
            Ex7Zeromus,
        ];
    }

    private static Vector2[] PolygonVertices(Vector2 center, float radius, int edges)
    {
        var angleInc = (MathF.PI * 2f) / edges;
        var verts = new Vector2[edges];
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = ((float, float))Math.SinCos(i * angleInc);
            verts[i] = new(center.X + radius * sin, center.Y + radius * cos);
        }
        return verts;
    }
}
