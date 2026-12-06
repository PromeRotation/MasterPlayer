using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class FaithboundKirinCatalog
{
    internal static readonly BozjaDefinition Definition = new("A21FaithboundKirin", "桑多利亚：第二巡行1·信仰之麒麟", 0x493C, 0,
        new(-850, 0, 780), BozjaEncounter.KirinDefaultArena,
        [
            new("ArenaChanges", [], BozjaRuleKind.Artillery),
            new("Punishment", [44491], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("CrimsonRiddle", [45044, 45045], BozjaRuleKind.Aoe, new FanTemplate(30f, MathF.PI)),
            new("StonegaIII1", [43287], BozjaRuleKind.Spread, new CircleTemplate(6f)),
            new("StonegaIII2", [45178], BozjaRuleKind.Spread, new CircleTemplate(6f)),
            new("StonegaIVShatteringStomp", [44490, 44420], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("QuakeSmall", [43288], BozjaRuleKind.Aoe, new CircleTemplate(6f)),
            new("QuakeBig", [45180], BozjaRuleKind.Aoe, new CircleTemplate(10f)),
            new("EastwindWheel", [44416, 44417], BozjaRuleKind.Artillery),
            new("SynchronizedStrikeSmite", [44438, 44443, 44444, 44449, 44454, 44459, 44460, 44464], BozjaRuleKind.Artillery),
            new("Wringer", [44434, 44439, 44445, 44450, 44455, 44461], BozjaRuleKind.Artillery),
            new("StrikingSmiting", [44435, 44436, 44441, 44442, 44446, 44447, 44451, 44452, 44457, 44458, 44462, 44463], BozjaRuleKind.Artillery),
            new("DeadlyHold", [], BozjaRuleKind.Tower, new CircleTemplate(3f), TowerMinSoakers: 1, TowerMaxSoakers: 1),
            new("Bury", [], BozjaRuleKind.Artillery),
            new("Shockwave", [], BozjaRuleKind.Artillery),
            new("KirinCaptivator", [44478, 44477], BozjaRuleKind.TimedCastHint, Hint: "Enrage!"),
            new("WallArenaChange", [44495], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(16f, 5f)),
            new("GloamingGleam", [44431], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(12f, 50f)),
            new("RazorFang", [44432], BozjaRuleKind.Aoe, new CircleTemplate(20f)),
            new("VermilionFlight", [44795], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(20f, 60f)),
            new("ArmOfPurgatory", [44794], BozjaRuleKind.Aoe, new CircleTemplate(15f)),
            new("MoontideFont", [44421, 44422], BozjaRuleKind.Artillery),
            new("MidwinterMarchNorthernCurrent", [44337, 44424], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 29.5f, Territory: 1304);
}
