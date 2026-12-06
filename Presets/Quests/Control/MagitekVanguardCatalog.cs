using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class MagitekVanguardCatalog
{
    // Resolved source arena: .tmp/magitek-vanguard-20261202/arena.json.
    internal static readonly Vector3 Center = new(-463.465f, 0, -206.01999f);
    internal const float RADIUS = 24.770004f;
    internal static readonly IGeometryShape Arena = new AllianceArenaGeometry(Center,
    [
        [new Vector2(2.3349915f, -22.730011f), new Vector2(5.61499f, -5.880005f),
            new Vector2(24.095001f, 22.559982f), new Vector2(-15.285004f, 24.769989f),
            new Vector2(-24.095001f, 17.939987f), new Vector2(-23.934998f, -24.770004f)],
    ], null);
    internal static readonly BozjaDefinition Definition = new("MagitekVanguard", "击破新型魔导兵器·试验型重火力魔导先锋",
        0x1A52, 0, Center, Arena,
    [
        new("CermetPile", [8117], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(6, 42.1f)),
        new("Firebomb", [8495], BozjaRuleKind.Aoe, new CircleTemplate(4)),
        new("AugmentedSuffering", [8492], BozjaRuleKind.Aoe, new CircleTemplate(6.5f)),
        new("OpenFire", [8121], BozjaRuleKind.Aoe, new CircleTemplate(6)),
        new("AugmentedUprising", [8493], BozjaRuleKind.Aoe, new FanTemplate(8.5f, 2f * (60f * (MathF.PI / 180f)))),
        new("MagitekTurret", [8122], BozjaRuleKind.Artillery, new CircleTemplate(6)),
        new("MagitekSelfDetonate", [9169], BozjaRuleKind.Artillery),
    ], PullRadius: float.PositiveInfinity, SampleRadius: RADIUS, Territory: 670);
}
