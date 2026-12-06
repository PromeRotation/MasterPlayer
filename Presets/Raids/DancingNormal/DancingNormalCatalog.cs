using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class DancingNormalCatalog
{
    internal static readonly uint[] TwistStarts =
        [42704, 42701, 42699, 42702, 42197, 42700, 42703, 42198, 42719, 42720, 42716, 42718, 42201, 42717, 42721, 42202];
    internal static readonly BozjaDefinition Definition = new("DancingNormal", "中量级1·热舞绿光", 0x47B6, 0,
        new(100, 0, 100), new RectangleGeometry(new(100, 0, 100), 0, 40, 40),
        [
            new("DoTheHustle", [42697, 42698], BozjaRuleKind.Aoe, new FanTemplate(50, 2 * (90 * (MathF.PI / 180))), GroupedFinish: true),
            new("Spotlight", [], BozjaRuleKind.Artillery),
            new("Moonburn", [42784, 42783], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(15, 40), GroupedFinish: true),
            new("DeepCut", [42695], BozjaRuleKind.SeekerIconBait, new FanTemplate(60, 2 * (22.5f * (MathF.PI / 180)))),
            new("FullBeat", [42751], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8, MaxStackSize: 8),
            new("CelebrateGoodTimesDiscoInfernalLetsPose", [42696, 42745, 42777, 42778], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("EighthBeats", [42755], BozjaRuleKind.Spread, new CircleTemplate(5)),
            new("FunkyFloor", [], BozjaRuleKind.Artillery),
            new("LetsDance", [], BozjaRuleKind.Artillery),
            new("RideTheWaves", [], BozjaRuleKind.Artillery),
            new("TwoFourSnapTwist", TwistStarts, BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 1256);
}
