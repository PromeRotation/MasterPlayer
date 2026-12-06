using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunEngels(Action<string, Action> run)
    {
        var definition = EngelsCatalog.Definition;
        run("Engels source manifest client duplicate activation replacement final order lifecycle", () =>
        {
            Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(9147)?.Singular.ToString() == definition.Name,
                "Engels actual client name");
            AlliancePilotManifest(definition);
        });
        foreach (var rule in definition.Rules.Where(r => r.Kind is not (BozjaRuleKind.EngelsArena or BozjaRuleKind.ArtChase)))
            run($"Engels source {rule.Component} hot cold original duplicate watched Finish", () =>
                AllianceStandard(definition, rule, rule.Actions.Single()));
        run("Engels source DiffuseLaser replacement single raw NPC diagnostic", () =>
            AlliancePilotDamage(definition, definition.Rules.Single(r => r.Component == "DiffuseLaser")));
        run("Engels source transition default clock safe display ordinary hint inverse navigation Map only", EngelsTransition);
        run("Engels source transition cold Spell no Map history subsequent same bounds fixed old spot", EngelsColdTransition);
        run("Engels source chase four actual Effects separate simple AOE raw clock mask navigation", EngelsChase);
        run("Engels source chase original dead destroyed Update threshold four not five", EngelsChaseGeneration);
        run("Engels source chase cold Icon loss old Party and Player Effect rejection", EngelsColdChase);
        run("Engels source spread and chase highest priority original Actor high slot", EngelsPriority);
    }

    private static void EngelsMap(CastrumFixture f, double at, byte index = 0x0B, uint state = 0x20001)
        => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));

    private static void EngelsTransition()
    {
        using var f = new CastrumFixture(alliance: EngelsCatalog.Definition); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(18245, 1) }); f.Frame(1);
        var aoe = f.Native.Visible(f.NativeViewer).Single();
        Check(aoe.Cast.Activation == default && aoe.Cast.Origin == EngelsCatalog.TransitionSpot
            && aoe.Risky && aoe.SafeColor && !aoe.Danger, "Engels transition raw default clock safe square");
        var zone = f.Native.NavigationForHost(f.NativeViewer).Single();
        Check(zone.Activation == default && !zone.Goal, "Engels default clock persistent forbidden complement");
        var source = f.Source!.Components.OfType<GenericAOEs>().First().ActiveAOEs(0, f.Viewer)[0];
        var distance = source.Shape.Distance(source.Origin, source.Rotation);
        var geometries = f.Native.ConvertNavigation(zone, f.Center, 30).ToArray();
        Check(geometries.Length == 1, "Engels source complement remains one persistent solver area without internal exit-only seams");
        for (var x = 870f; x <= 930; x += .731f)
            for (var z = 640f; z <= 700; z += .917f)
            {
                var point = new Vector3(x, 0, z);
                Check(zone.Distance(x, z) == distance.Distance(new(x, z)), "Engels independent source inverse rect distance");
                Check(geometries.Any(g => g.Contains(point, 0)) == (distance.Distance(new(x, z)) <= 0),
                    "Engels exact navigation union source classification");
            }
        var edgeGeometries = f.Native.ConvertNavigation(zone, EngelsCatalog.TransitionSpot, 30).ToArray();
        Check(edgeGeometries.Length == 1, "Engels one complement also retains complete hole within conversion domain");
        foreach (var x in new[] { 895f, 905f })
            foreach (var z in new[] { 692f, 697f, 702f })
                foreach (var px in new[] { MathF.BitDecrement(x), x, MathF.BitIncrement(x) })
                    foreach (var pz in new[] { MathF.BitDecrement(z), z, MathF.BitIncrement(z) })
                        Check(edgeGeometries.Any(g => g.Contains(new(px, 0, pz), 0)) == (distance.Distance(new(px, pz)) <= 0),
                            "Engels world ULP square corners classification");
        var whole = edgeGeometries.Single();
        Check(!whole.IntersectsSegment(new(899, 0, 696), new(901, 0, 698), 0)
            && whole.IntersectsSegment(new(894, 0, 697), new(906, 0, 697), 0)
            && whole.IntersectsSegment(new(895, 0, 697), new(900, 0, 697), 0)
            && !whole.IntersectsSegment(new(800, 0, 697), new(810, 0, 697), 0)
            && whole.IntersectsSegment(new(800, 0, 697), new(1000, 0, 697), 0),
            "Engels single complement segment safe hole wall tangency exterior clipping and crossing");
        f.Change(100, a => a with { Position = EngelsCatalog.TransitionSpot }); f.Frame(2);
        Check(f.Native.Hints(f.NativeViewer).Single().Text == "GTFO from aoe!",
            "Engels retains source WIP ordinary square hint despite safe display and inverse AI");
        f.Change(20, a => a with { Cast = null }); f.Frame(3); f.Frame(1000);
        Check(f.Native.Visible().Count() == 1, "Engels Finish cancel timeout never consume transition");
        EngelsMap(f, 1001, state: 0x10001); EngelsMap(f, 1002, index: 0x0A);
        Check(f.Native.Visible().Count() == 1, "Engels unrelated Map cannot consume transition");
        EngelsMap(f, 1003);
        Check(!f.Native.Visible().Any() && f.Native.Center == EngelsCatalog.SecondCenter, "Engels exact Map clears and moves center");
        f.Change(20, a => a with { Cast = f.Spell(18245, 1004) }); f.Frame(1004);
        Check(f.Native.Visible().Single().Cast.Origin == EngelsCatalog.TransitionSpot,
            "Engels unchanged StartingBounds reference accepts later Start at fixed old point");
        var repeated = f.Native.NavigationForHost(f.NativeViewer).Single();
        Check(f.Native.ConvertNavigation(repeated, f.Native.Center, 30)
            .Any(g => g.Contains(f.Native.Center, 0)), "Engels later old safe spot leaves entire current arena forbidden");
    }

    private static void EngelsColdTransition()
    {
        using var f = new CastrumFixture(false, alliance: EngelsCatalog.Definition);
        EngelsMap(f, 0);
        Check(f.Native.Center == f.Center, "Engels inactive component does not recover Map history");
        f.Change(20, a => a with { Cast = f.Spell(18245, 1) }); f.Frame(1);
        Check(!f.Native.Visible().Any(), "Engels inactive casts have no outputs");
        f.Change(1, a => a with { InCombat = true }); f.Frame(2);
        Check(f.Native.Visible().Single().Cast.Activation == default, "Engels cold Spell replay retains default clock");
        var source = f.Source!.Components.Single(c => c.GetType().Name == "DemolishStructureArenaChange");
        source.OnCastStarted(f.Session.World.Actors.Find(20)!, f.Session.World.Actors.Find(20)!.CastInfo!);
        f.Native.Start(f.Native.Actors[20]); f.Compare();
        Check(f.Native.Visible().Count() == 1, "Engels repeated Start replaces unique transition");
        f.Actors.RemoveAll(a => a.Id == 20); f.Frame(3);
        Check(f.Native.Visible().Count() == 1, "Engels caster destruction leaves transition");
        EngelsMap(f, 4);
    }

    private static void EngelsChase()
    {
        using var f = new CastrumFixture(alliance: EngelsCatalog.Definition); f.Frame(0);
        NoxIcon(f, 1, 100, 107); NoxIcon(f, 1.1, 100, 107);
        f.Change(20, a => a with { Cast = f.Spell(18230, 2, total: .01f, target: 101) }); f.Frame(2);
        Check(f.Native.ArtChasers.Single().Remaining == 4 && f.Native.ArtChaseTargets.Count == 1
            && f.Native.ArtChaseTargetsMask == 1UL << 7 && f.Native.Visible().Count() == 2,
            "Engels separate ordinary R6 and chase R6 with target mask and four casts");
        var chase = f.Native.NavigationForHost(f.NativeViewer).Single(z => z.Component == "GuidedMissile");
        var predicted = f.Native.ArtChasers.Single().Predicted();
        var (sin, cos) = Math.SinCos(f.NativeViewer.Actor.Rotation);
        Check(((MasterPlayer.Spatial.SafeZone.CircleTemplate)chase.Shape!).Radius == 11.5f
            && chase.Origin == predicted - 6 * new Vector3((float)sin, 0, (float)cos),
            $"Engels own chase radius11.5 backwards6 actual={chase.Origin} predicted={predicted} radius={chase.Shape}");
        f.Change(20, a => a with { Cast = null }); f.Frame(3);
        Check(f.Native.Visible().Count() == 1 && f.Native.ArtChasers.Single().Remaining == 4,
            "Engels ordinary watched Finish clears only simple circle");
        f.Frame(1000);
        for (var i = 0; i < 4; ++i)
        {
            f.Effect(1001 + i, i == 0 ? 18230u : 18231u);
            if (i == 0)
                Check(f.Native.ArtChasers.Single().Activation == START.AddSeconds(1002)
                    && f.Native.ArtChasers.Single().Remaining == 3, "Engels first Effect included in four exact interval1d");
        }
        Check(f.Native.ArtChasers.Count == 0 && f.Native.ArtChaseTargets.Count == 0 && f.Native.ArtChaseCount == 0,
            "Engels fourth Effect clears chasers and leftover Targets count");
    }

    private static void EngelsChaseGeneration()
    {
        using var f = new CastrumFixture(alliance: EngelsCatalog.Definition); f.Frame(0);
        NoxIcon(f, 1, 101, 101);
        f.Change(20, a => a with { Cast = f.Spell(18230, 2) }); f.Frame(2);
        var old = f.Actors.Single(a => a.Id == 101);
        f.Actors.Remove(old); f.Frame(3); f.Actors.Add(old); f.Frame(4);
        Check(f.Native.ArtChasers.Single().Remaining == 4 && f.Native.ArtChasers[0].Target.Destroyed,
            "Engels unhit original survives destruction at four remaining");
        NoxHit(f, 5, target: 101);
        Check(f.Native.ArtChasers.Count == 0 && f.Native.ArtChaseCount == 1,
            "Engels first actual hit then Update removes original destroyed target without empty reset");
        NoxHit(f, 6);
        Check(f.Native.ArtChaseCount == 0, "Engels subsequent empty Effect resets");
    }

    private static void EngelsColdChase()
    {
        using var f = new CastrumFixture(false, alliance: EngelsCatalog.Definition); f.Frame(0);
        NoxIcon(f, 1, 100, 100);
        f.Change(20, a => a with { Cast = f.Spell(18230, 2) });
        f.Change(1, a => a with { InCombat = true }); f.Frame(2);
        Check(f.Native.ArtChasers.Count == 0 && f.Native.Visible().Count() == 1,
            "Engels cold historical Icon absent but independent ordinary circle recovered");
        NoxIcon(f, 3, 100, 100);
        f.Party[0] = new(0, "", 101); f.Party[1] = new(1, "", 100);
        f.Change(20, a => a with { Cast = f.Spell(18230, 4, total: .01f, point: f.NativeViewer.Actor.Position) });
        f.Frame(4);
        Check(f.Native.ArtChaseTargetsMask == 0 && f.Native.ArtChasers.Single().Activation ==
            START.AddSeconds(4).AddSeconds(.01f + .3f), "Engels Start observes old Party and short raw clock");
        NoxHit(f, 5, source: 100);
        Check(f.Native.ArtChasers.Single().Remaining == 4, "Engels Player Effect cannot consume chase");
    }

    private static void EngelsPriority()
    {
        using var f = new CastrumFixture(alliance: EngelsCatalog.Definition); f.Frame(0);
        f.Party.Add(new(63, "", 300));
        f.Actors.Add(Cll1Fixture.Actor(300, 0, f.Center) with { Kind = 1, SubKind = 4 }); f.Frame(.1);
        NoxIcon(f, 1, 300, 300);
        f.Change(20, a => a with { Cast = f.Spell(18230, 2, target: 300) }); f.Frame(2);
        Check(f.Native.ArtChaseTargetsMask == 0 && !f.Native.EngelsPriorityPlayers(f.NativeViewer).Single().Danger,
            "Engels high slot original chase is Interesting");
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(18260, 3, target: 300) }); f.Frame(3);
        Check(f.Native.EngelsPriorityPlayers(f.NativeViewer).Single().Danger, "Engels spread Danger overrides chase Interesting");
        uint color = 0;
        var spread = f.Source!.Components.OfType<SpreadFromCastTargets>().Single();
        Check(spread.CalcPriority(0, f.Viewer, 63, f.Session.World.Actors.Find(300)!, ref color) == BossComponent.PlayerPriority.Danger,
            "Engels source independent spread priority");
        f.Change(300, a => a with { Targetable = false }); f.Frame(4);
        Check(!f.Native.EngelsPriorityPlayers(f.NativeViewer).Any(), "Engels untargetable priority omitted");
    }
}
