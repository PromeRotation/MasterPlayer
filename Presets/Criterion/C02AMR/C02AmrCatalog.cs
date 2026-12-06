using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class C02AmrCatalog
{
    internal const uint NORMAL_TERRITORY = 1155;
    internal const uint SAVAGE_TERRITORY = 1156;

    internal static readonly Vector3 ShishioCenter = new(0f, 0f, -100f);
    internal static readonly IGeometryShape ShishioStartingArena = new RectangleGeometry(ShishioCenter, 0f, 49f, 49f);
    internal static readonly IGeometryShape ShishioDefaultArena = new RectangleGeometry(ShishioCenter, 0f, 40f, 40f);
    internal static readonly IGeometryShape ShishioCircleArena = new CircleGeometry(ShishioCenter, 20f);

    internal static readonly Vector3 GoraiCenter = new(300f, 0f, -120f);
    internal static readonly IGeometryShape GoraiStartingArena = new RectangleGeometry(GoraiCenter, 0f, 45f, 45f);
    internal static readonly IGeometryShape GoraiDefaultArena = new RectangleGeometry(GoraiCenter, 0f, 40f, 40f);

    internal static readonly Vector3 MokoCenter = new(-200f, 0f, 0f);
    internal static readonly IGeometryShape MokoStartingArena = new RectangleGeometry(MokoCenter, 0f, 49.2f, 49.2f);
    internal static readonly IGeometryShape MokoDefaultArena = new RectangleGeometry(MokoCenter, 0f, 40f, 40f);

    internal static bool IsSavage(BozjaDefinition def) => def.Territory == SAVAGE_TERRITORY;
    internal static bool IsShishioKey(BozjaDefinition def) => def.Key is "C021NShishio" or "C021SShishio";
    internal static bool IsGoraiKey(BozjaDefinition def) => def.Key is "C022NGorai" or "C022SGorai";
    internal static bool IsMokoKey(BozjaDefinition def) => def.Key is "C023NMoko" or "C023SMoko";

    internal static float ExtraCastTime(uint action) => action switch
    {
        34095u or 34077u => 0.4f,
        34088u => 0.8f,
        34091u => 1.5f,
        34201u or 34205u => 0.6f,
        _ => 0f,
    };

    private static BozjaDefinition BuildShishio(bool savage)
    {
        uint oid = savage ? 0x3F4Du : 0x3F48u;
        var key = savage ? "C021SShishio" : "C021NShishio";
        var name = savage ? "零式异闻六根山·狮子王" : "异闻六根山·狮子王";
        var territory = savage ? SAVAGE_TERRITORY : NORMAL_TERRITORY;
        BozjaRule[] rules =
        [
            new("ArenaChange", [savage ? 33857u : 33818u, savage ? 33823u : 33784u], BozjaRuleKind.Artillery),
            new(savage ? "SSplittingCry" : "NSplittingCry", [savage ? 33858u : 33819u], BozjaRuleKind.Artillery),
            new(savage ? "SThunderVortex" : "NThunderVortex", [savage ? 33849u : 33810u], BozjaRuleKind.Aoe, new DonutTemplate(8f, 30f)),
            new("Slither", [33820u, 33859u, 33819u, 33858u], BozjaRuleKind.Artillery),
            new("RokujoRevel", [33785u, 33786u, 33824u, 33825u, 33787u, 33826u, 33790u, 33829u,
                33791u, 33792u, 33793u, 33830u, 33831u, 33832u], BozjaRuleKind.Artillery),
            new(savage ? "SLightningBolt" : "NLightningBolt", [savage ? 33834u : 33795u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("CloudToCloud", [33796u, 33797u, 33798u, 33835u, 33836u, 33837u], BozjaRuleKind.Artillery),
            new("NoblePursuit", [33799u, 33800u, 33801u, 33838u, 33839u, 33840u], BozjaRuleKind.Artillery),
            new("UnnaturalWail", [33816u, 33817u, 33855u, 33856u], BozjaRuleKind.Artillery),
            new("HauntingCrySwipes", [33803u, 33804u, 33842u, 33843u], BozjaRuleKind.Artillery),
            new("HauntingCryReisho", [33805u, 33844u], BozjaRuleKind.Artillery),
            new(savage ? "SHauntingCryVermilionAura" : "NHauntingCryVermilionAura", [savage ? 33846u : 33807u], BozjaRuleKind.Artillery),
            new(savage ? "SHauntingCryStygianAura" : "NHauntingCryStygianAura", [savage ? 33847u : 33808u], BozjaRuleKind.Artillery),
            new("EyeThunderVortex", [33811u, 33812u, 33813u, 33814u, 33850u, 33851u, 33852u, 33853u], BozjaRuleKind.Artillery),
            new("ShishioTimeline", [savage ? 33857u : 33818u, savage ? 33823u : 33784u, savage ? 33824u : 33785u,
                savage ? 33827u : 33788u, savage ? 33833u : 33794u, savage ? 33838u : 33799u,
                savage ? 33854u : 33815u, savage ? 33841u : 33802u, savage ? 33845u : 33806u,
                savage ? 33861u : 33822u], BozjaRuleKind.Artillery),
        ];
        return new(key, name, oid, 0, ShishioCenter, ShishioStartingArena, rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 24.5f, Territory: territory);
    }

    private static BozjaDefinition BuildGorai(bool savage)
    {
        uint oid = savage ? 0x3F63u : 0x3F61u;
        var key = savage ? "C022SGorai" : "C022NGorai";
        var name = savage ? "零式异闻六根山·铁鼠豪雷" : "异闻六根山·铁鼠豪雷";
        var territory = savage ? SAVAGE_TERRITORY : NORMAL_TERRITORY;
        BozjaRule[] rules =
        [
            new("ArenaChange", [34100u], BozjaRuleKind.Artillery),
            new(savage ? "SUnenlightenment" : "NUnenlightenment", [savage ? 34133u : 34101u], BozjaRuleKind.Artillery),
            new("TorchingTorment", [34098u, 34099u, 34132u], BozjaRuleKind.Artillery),
            new("SealOfScurryingSparks", [34053u, 34054u, 34105u, 34106u], BozjaRuleKind.Artillery),
            new("FlameAndSulphur", [34057u, 34058u, 34059u, 34060u, 34062u, 34063u, 34108u, 34109u, 34111u, 34112u], BozjaRuleKind.Artillery),
            new("ImpurePurgationBait", [34096u, 34130u], BozjaRuleKind.Artillery),
            new(savage ? "SImpurePurgationAOE" : "NImpurePurgationAOE", [savage ? 34131u : 34097u], BozjaRuleKind.Aoe, new FanTemplate(60f, 45f * MathConstants.DegToRad)),
            new("Thundercall", [34085u, 34123u, 34082u, 34083u, 34121u, 34122u], BozjaRuleKind.Artillery),
            new("Flintlock", [34085u, 34123u, 34087u, 34124u], BozjaRuleKind.Artillery),
            new(savage ? "SRousingReincarnation" : "NRousingReincarnation", [savage ? 34180u : 34067u], BozjaRuleKind.Artillery),
            new("MalformedPrayer1", [34073u, 34075u, 34116u, 34118u], BozjaRuleKind.Artillery),
            new("PointedPurgation", [34079u, 34120u], BozjaRuleKind.Artillery),
            new("CloudToGround", [34089u, 34090u, 34125u, 34126u], BozjaRuleKind.Artillery, new CircleTemplate(6f)),
            new(savage ? "SFightingSpirits" : "NFightingSpirits", [savage ? 34127u : 34092u], BozjaRuleKind.Artillery),
            new("WorldlyPursuitBait", [34091u, 34061u, 34110u], BozjaRuleKind.Artillery),
            new("WorldlyPursuitLast", [34061u, 34110u], BozjaRuleKind.Artillery),
            new(savage ? "SMalformedReincarnation" : "NMalformedReincarnation", [savage ? 34181u : 34069u], BozjaRuleKind.Artillery),
            new("MalformedPrayer2", [34073u, 34075u, 34116u, 34118u], BozjaRuleKind.Artillery),
            new(savage ? "SFlickeringFlame" : "NFlickeringFlame", [savage ? 34113u : 34065u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5f, 46f), MaxCasts: 8),
            new("GoraiTimeline", [34100u, 34098u, 34051u, 34056u, 34057u, 34058u, 34095u, 34080u, 34084u, 34066u,
                34072u, 34077u, 34088u, 34091u, 34068u, 34064u, 34102u], BozjaRuleKind.Artillery),
        ];
        return new(key, name, oid, 0, GoraiCenter, GoraiStartingArena, rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 22.5f, Territory: territory);
    }

    private static BozjaDefinition BuildMoko(bool savage)
    {
        uint oid = savage ? 0x3F8Eu : 0x3F89u;
        var key = savage ? "C023SMoko" : "C023NMoko";
        var name = savage ? "零式异闻六根山·怨灵猛虎" : "异闻六根山·怨灵猛虎";
        var territory = savage ? SAVAGE_TERRITORY : NORMAL_TERRITORY;
        BozjaRule[] rules =
        [
            new("ArenaChange", [savage ? 34316u : 34272u], BozjaRuleKind.Artillery),
            new(savage ? "SLateralSlice" : "NLateralSlice", [savage ? 34317u : 34275u], BozjaRuleKind.Artillery),
            new("TripleKasumiGiri", [34224u, 34225u, 34226u, 34227u, 34234u, 34235u, 34236u, 34237u,
                34228u, 34229u, 34230u, 34231u, 34238u, 34239u, 34240u, 34241u,
                34276u, 34277u, 34278u, 34279u, 34286u, 34287u, 34288u, 34289u,
                34280u, 34281u, 34282u, 34283u, 34290u, 34291u, 34292u, 34293u], BozjaRuleKind.Artillery),
            new(savage ? "SScarletAuspice" : "NScarletAuspice", [savage ? 34304u : 34257u], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new(savage ? "SBoundlessScarletFirst" : "NBoundlessScarletFirst", [savage ? 34305u : 34258u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 60f)),
            new(savage ? "SBoundlessScarletRest" : "NBoundlessScarletRest", [savage ? 34306u : 34259u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(30f, 60f), MaxCasts: 2),
            new("InvocationOfVengeance", [34268u, 34269u, 34312u, 34313u], BozjaRuleKind.Artillery),
            new("FleetingIaiGiriBait", [34243u], BozjaRuleKind.Artillery),
            new("DoubleIaiGiriBait", [34249u], BozjaRuleKind.Artillery),
            new("IaiGiriResolve", [34243u, 34248u, 34244u, 34245u, 34246u, 34294u, 34295u, 34296u,
                34250u, 34251u, 34252u, 34253u, 34297u, 34298u, 34299u, 34300u,
                34499u, 34500u, 34501u, 34502u, 34507u, 34508u, 34509u, 34510u], BozjaRuleKind.Artillery),
            new("Clearout", [], BozjaRuleKind.Artillery),
            new("AccursedEdge", [34264u, 34265u, 34266u, 34311u], BozjaRuleKind.Artillery),
            new(savage ? "SAzureAuspice" : "NAzureAuspice", [savage ? 34307u : 34260u], BozjaRuleKind.Aoe, new DonutTemplate(6f, 40f)),
            new(savage ? "SBoundlessAzure" : "NBoundlessAzure", [savage ? 34308u : 34261u], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(10f, 60f)),
            new("Upwell", [34262u, 34263u, 34309u, 34310u], BozjaRuleKind.Artillery),
            new("IronRainStorm", [34255u, 34256u, 34727u, 34728u, 34302u, 34303u, 34729u, 34730u], BozjaRuleKind.Artillery),
            new("MokoTimeline", [34272u, 34316u, 34201u, 34267u, 34242u, 34205u, 34247u, 34270u, 34314u, 34195u, 34273u], BozjaRuleKind.Artillery),
        ];
        return new(key, name, oid, 0, MokoCenter, MokoStartingArena, rules,
            PullRadius: float.PositiveInfinity, SampleRadius: 24.6f, Territory: territory);
    }

    internal static BozjaDefinition[] Definitions { get; } =
    [
        BuildShishio(false), BuildShishio(true),
        BuildGorai(false), BuildGorai(true),
        BuildMoko(false), BuildMoko(true),
    ];
}
