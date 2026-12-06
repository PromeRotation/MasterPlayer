using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class LakshmiExtremeCatalog
{
    internal static readonly BozjaDefinition Definition = new("LakshmiExtreme", "吉祥天女歼殛战", 0x1C8E, 0,
        new(0, 0, 0), new CircleGeometry(new(0, 0, 0), 20),
        [
            new("InnerDemonsGaze", [9613], BozjaRuleKind.CastGaze),
            new("InnerDemonsAOE", [9613], BozjaRuleKind.Aoe, new CircleTemplate(7)),
            new("ThePallOfLight", [8540], BozjaRuleKind.Stack, new CircleTemplate(7), MinStackSize: 8, MaxStackSize: 8),
            new("DivineDenial", [8521], BozjaRuleKind.Raidwide, GlobalHint: true),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 20, Territory: 720);
}
