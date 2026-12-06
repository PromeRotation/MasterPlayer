using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class AllianceNoxCatalog
{
    internal static readonly BozjaDefinition Scathach = new("A34Scathach", "斯卡哈", 0x194F, 0,
        new(0, 0, -50), new CircleGeometry(new(0, 0, -50), 30),
        [
            new("ThirtyThorns4", [7470], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("ThirtySouls", [7474], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("ThirtyArrows2", [7472], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(8, 35.5f)),
            new("ThirtyArrows1", [7471], BozjaRuleKind.Aoe, new CircleTemplate(8)),
            new("TheDragonsVoice", [3344], BozjaRuleKind.Aoe, new CircleTemplate(30)),
            new("Shadespin2", [7456], BozjaRuleKind.Aoe, new FanTemplate(30, MathF.PI / 2)),
            new("Shadesmite1", [7453], BozjaRuleKind.Aoe, new CircleTemplate(15)),
            new("Shadesmite2", [7636], BozjaRuleKind.Aoe, new CircleTemplate(3)),
            new("Shadesmite3", [7637], BozjaRuleKind.Aoe, new CircleTemplate(3)),
            new("Nox", [7458, 7457], BozjaRuleKind.ArtChase, new CircleTemplate(10), Chase: new(197, 5.5f, 1.6d)),
            new("MarrowDrain1", [3342], BozjaRuleKind.Aoe, new FanTemplate(10.44f, 120 * (MathF.PI / 180))),
            new("MarrowDrain2", [3340], BozjaRuleKind.Aoe, new FanTemplate(10.44f, 120 * (MathF.PI / 180))),
            new("Pitfall", [7377], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("FullSwing", [7378], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("BigHug", [7631], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(3, 5.25f)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 30, Territory: 627);

    internal static readonly BozjaDefinition DiabolosHollow = new("A36DiabolosHollow", "虚空迪亚波罗斯", 0x1908, 0,
        new(-350, 0, -445), new CircleGeometry(new(-350, 0, -445), 35),
        [
            new("Shadethrust", [7194], BozjaRuleKind.Aoe, RayRectangleTemplate.Symmetric(5, 43)),
            new("HollowCamisado", [7193], BozjaRuleKind.Tankbuster, GlobalHint: true),
            new("HollowNightmare", [7200], BozjaRuleKind.CastGaze),
            new("HollowOmen1", [7202], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("HollowOmen2", [7203], BozjaRuleKind.Raidwide, GlobalHint: true),
            new("Blindside", [7208], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8),
            // The source uses a float literal here; retain its promoted double.
            new("Nox", [7196, 7195], BozjaRuleKind.ArtChase, new CircleTemplate(10), Chase: new(197, 5.5f, 1.6f)),
            new("HollowNight", [7197], BozjaRuleKind.Stack, new CircleTemplate(8), MinStackSize: 8),
            new("HollowNightGaze", [7197], BozjaRuleKind.CastGaze),
            new("ParticleBeam2", [7205], BozjaRuleKind.Tower, new CircleTemplate(5)),
            new("ParticleBeam4", [7207], BozjaRuleKind.Tower, new CircleTemplate(5)),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 35, Territory: 627);

    internal static readonly BozjaDefinition[] Definitions = [Scathach, DiabolosHollow];
}
