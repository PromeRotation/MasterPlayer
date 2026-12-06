using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Spatial.SafeZoneReborn.Solver;
using System.Reflection;

internal static partial class BozjaRegression
{
    private static void RunKnave(Action<string, Action> run)
    {
        foreach (var rule in KnaveCatalog.Definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide
            or BozjaRuleKind.CircleBait or BozjaRuleKind.Spread))
            foreach (var action in rule.Actions)
                run($"Knave source full standard cold hot Finish {rule.Component}/{action}", () => KnaveStandard(rule, action));
        run("Knave source full ten components default lifecycle HP0 and reset", KnaveLifecycle);
        run("Knave source full energy original reference Created Destroy Effect no death TTL", KnaveEnergy);
        run("Knave source full box animation Lunge frozen walls raw clock clear", KnaveFullLunge);
        run("Knave source full Barrage hidden seventh ordinary versus grouped unrelated Finish", KnaveHiddenQueue);
        run("Knave source full Impact opposite prefix hidden raw used by Lunge", KnaveImpactPrefix);
        run("Knave source full immunity real slot59 cold and strict expiration", KnaveImmunity);
        run("Knave source full Lunge exact boolean geometry points segments full complement", KnaveGeometry);
        run("Knave source full Party64 Beta dead source global Alpha target Finish identities", KnavePartyBaits);
        run("Knave source full Lunge safe block source sink order hidden raw obstruction", KnaveSafeBlockDrawing);
        run("Knave source full cold Created Spell component order and Player Pet filtering", KnaveColdInputs);
        run("Knave source full priority original target Danger overrides Interesting", KnavePriority);
        run("Knave source full RasterizedMap precise safe quarter cell ignores approximate contour", KnaveRasterizedCell);
    }

    private static CastrumFixture KnaveFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat: combat, alliance: KnaveCatalog.Definition);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1EA1A1, f.Center));
        f.Frame(0);
        return f;
    }

    private static void KnaveRawCompare(CastrumFixture f)
    {
        var component = f.Source!.Components.Single(c => c.GetType().Name == "ArenaChanges");
        var squares = (List<Square>)component.GetType().GetField("Squares")!.GetValue(component)!;
        Check(squares.Select(s => s.Center.ToVec3()).SequenceEqual(f.Native.KnaveArena.Squares), "Knave raw Squares order");
        var source = f.Source.Components.OfType<GenericKnockback>().Single();
        var raw = source.ActiveKnockbacks(0, f.Viewer);
        var native = f.Native.KnaveLunge;
        Check(raw.Length == (native == null ? 0 : 1), "Knave raw Lunge lifecycle");
        if (native == null) return;
        Check(raw[0].Activation == native.Activation && raw[0].Origin.ToVec3() == native.Origin
            && raw[0].Direction.Rad == native.Rotation
            && raw[0].SafeWalls.Select(w => (w.Vertex1.ToVec3(), w.Vertex2.ToVec3())).SequenceEqual(native.Walls),
            "Knave exact raw clock origin direction wall order");
        var expected = source.CalculateMovements(0, f.Viewer);
        var actual = f.Native.KnaveMovements(f.NativeViewer).ToArray();
        Check(expected.Count == actual.Length, "Knave immunity movement count");
        for (var i = 0; i < actual.Length; ++i)
            Check(expected[i].from.ToVec3() == actual[i].From && expected[i].to.ToVec3() == actual[i].To,
                "Knave exact actual movement including arena fallback");
    }

    private static void KnaveStandard(BozjaRule rule, uint action)
    {
        using var f = KnaveFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(action, .1, .01f, f.Center + new Vector3(1.137f, 0, .271f)) });
        f.Frame(.1);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.15);
        f.Frame(.2);
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        Check(!f.Native.Casts.Any(c => c.Rule == rule), "Knave current watched Finish consumes");
        if (action == 24240) Check(f.Native.KnaveArena.Squares.Count == 1, "Knave Box Finish retains Squares");
    }

    private static void KnaveLifecycle()
    {
        using var f = KnaveFixture();
        Check(f.Source!.Components.Count() == 10 && f.Native.ActiveRules.Count() == 10, "Knave ten actual components");
        f.Change(20, a => a with { Cast = f.Spell(24240, .1) }); f.Frame(.1);
        f.Frame(.2, packet: new MechanicEventDirectorUpdate(0, 0x40000005, 0, 0, 0, 0), native: () => f.Region.Director(0x40000005));
        Check(!f.Native.Active && f.Native.KnaveArena.Squares.Count == 0, "Knave wipe releases components");
        f.Change(20, a => a with { Cast = null });
        using var complete = KnaveFixture();
        complete.Change(1, a => a with { Hp = 0 }); complete.Frame(.5);
        Check(complete.Native.Completed && !complete.Native.Active, "Knave default HP0 completion");
    }

    private static void KnaveEnergy()
    {
        using var f = KnaveFixture();
        f.Actors.Add(Cll1Fixture.Actor(50, 0x322E, f.Center + Vector3.UnitX));
        f.Frame(.1);
        var original = f.Native.HeavyEnergy.Single();
        f.Change(50, a => a with { Dead = true, Targetable = false, Position = f.Center + new Vector3(3, 0, 4), Rotation = .91f }); f.Frame(20);
        Check(ReferenceEquals(original, f.Native.HeavyEnergy.Single()), "Knave Energy retains original dead untargetable no TTL");
        f.Effect(20.1, 24244, 20);
        Check(f.Native.HeavyEnergy.Count == 1, "Knave unrelated original caster does not consume");
        f.Effect(20.2, 24244, 50);
        Check(f.Native.HeavyEnergy.Count == 0, "Knave Burst consumes original source");
        f.Actors.RemoveAll(a => a.Id == 50); f.Frame(20.3);
        f.Actors.Add(Cll1Fixture.Actor(50, 0x322E, f.Center)); f.Frame(20.4);
        Check(!ReferenceEquals(original, f.Native.HeavyEnergy.Single()), "Knave recreated ID separate original");
        f.Actors.RemoveAll(a => a.Id == 50); f.Frame(20.5);
        Check(f.Native.HeavyEnergy.Count == 0, "Knave Destroy removes original");
    }

    private static void KnaveBox(CastrumFixture f, Vector3 position, double at)
    {
        f.Change(20, a => a with { Position = position, Cast = f.Spell(24240, at, .1f, position) }); f.Frame(at);
        f.Change(20, a => a with { Cast = null }); f.Frame(at + .01);
    }

    private static void KnaveFullLunge()
    {
        using var f = KnaveFixture();
        KnaveBox(f, f.Center + Vector3.UnitZ * 15, .1);
        f.Frame(.2, packet: new MechanicEventEObjAnimation(40, 1, 2), native: () => f.Region.EAnim(40, 0x00010002));
        f.Change(20, a => a with { Cast = f.Spell(24241, .3, 8, f.Center + Vector3.UnitX) with { Rotation = 0 } }); f.Frame(.3);
        Check(f.Native.KnaveArena.Squares.Count == 0 && f.Native.KnaveLunge!.Walls.Length == 1, "Knave actual Start consumes Squares freezes walls");
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 20 }); f.Frame(.4);
        f.Effect(.5, 24241);
        Check(f.Native.KnaveLunge != null, "Knave Effect is independent of Finish");
        f.Change(20, a => a with { Cast = null }); f.Frame(.6);
        Check(f.Native.KnaveLunge == null, "Knave actual Finish clears Lunge");
    }

    private static void KnaveHiddenQueue()
    {
        using var f = KnaveFixture();
        for (var i = 0; i < 7; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(50 + i), 0x233C, f.Center) with { Cast = f.Spell(24236, .1, 10) });
        f.Frame(.1);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "MagicBarrage") == 6, "Knave seventh is hidden");
        f.Change(56, a => a with { Cast = null }); f.Frame(.2);
        Check(f.Native.Casts.Count(c => c.Rule.Component == "MagicBarrage") == 6, "Knave hidden seventh ordinary Finish consumed");
        f.Native.Finish(f.Native.Actors[50], f.Spell(999));
        Check(f.Native.Casts.Count(c => c.Rule.Component == "MagicBarrage") == 6, "Knave Barrage ignores unrelated Finish");
    }

    private static void KnaveImpactPrefix()
    {
        using var f = KnaveFixture();
        for (var i = 0; i < 3; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(50 + i), 0x233C, f.Center) with
                { Cast = f.Spell(24774, .1, 10) with { Rotation = i == 2 ? MathF.PI : 0 } });
        f.Frame(.1);
        Check(f.Native.KnaveImpacts.Count() == 3 && f.Native.Visible().Count(a => a.Cast.Rule.Component == "ColossalImpact") == 2, "Knave raw suffix retained hidden");
        f.Change(50, a => a with { Cast = null }); f.Frame(.2);
        Check(f.Native.KnaveImpacts.Count() == 2, "Knave grouped caster ID first consumption");
        f.Change(51, a => a with { Cast = null }); f.Frame(.3);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "ColossalImpact") == 1, "Knave hidden promotion");
    }

    private static void KnaveImmunity()
    {
        using var f = KnaveFixture(false);
        f.Change(100, a => a with { Statuses = [new ReplayStatus(160, 0, 100, START.AddSeconds(10)) { SlotIndex = 59 }] });
        f.Change(20, a => a with { Cast = f.Spell(24241, .1, 5) });
        f.Frame(.1);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.2);
        Check(!f.Native.KnaveMovements(f.NativeViewer).Any() && !f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "Lunge"), "Knave cold real slot59 immunity");
        // Shortening an existing status does not emit Gain. Exercise equality
        // through a genuinely new cold status at the same binary32 clock.
        using var equal = new CastrumFixture(alliance: KnaveCatalog.Definition);
        equal.Change(100, a => a with { Statuses = [new ReplayStatus(160, 0, 100, START.AddSeconds(5f + .3f)) { SlotIndex = 59 }] });
        equal.Change(20, a => a with { Cast = equal.Spell(24241, 0, 5) });
        equal.Frame(0);
        Check(equal.Native.KnaveMovements(equal.NativeViewer).Count() == 1, "Knave immune expiration equal activation is not immune");
    }

    private static void KnaveGeometry()
    {
        var center = KnaveArena.Center;
        var kb = new KnaveLunge(center, 0, START, [center + Vector3.UnitZ * 20], center);
        var template = new KnaveLungeTemplate(kb, center, null, 0);
        var geometry = template.Resolve(center, 0, null);
        var random = new Random(314);
        for (var i = 0; i < 4096; ++i)
        {
            var point = center + new Vector3((float)(random.NextDouble() * 60 - 30), 0, (float)(random.NextDouble() * 60 - 30));
            Check(geometry.Contains(point, 0) == (kb.Distance(point) == 0), "Knave geometry exact source boolean classification");
        }
        Check(geometry.GetContours().Count > 0 && geometry.Contains(center + Vector3.UnitX * 20, 0), "Knave giant complement remains published");
        Check(geometry.IntersectsSegment(center - Vector3.UnitX * 20, center + Vector3.UnitX * 20, 0), "Knave segment through danger");
        Check(!geometry.IntersectsSegment(center, center + Vector3.UnitZ * 2, 0), "Knave safe segment remains safe");
    }

    private static void KnavePartyBaits()
    {
        using var f = KnaveFixture();
        foreach (var slot in new[] { 8, 23, 24, 63 })
        {
            var id = (ulong)(100 + slot);
            f.Actors.Add(Cll1Fixture.Actor(id, 0, f.Center) with { Kind = 1, SubKind = 4 });
            f.Party.Add(new(slot, "", id));
        }
        f.Frame(.05);
        f.Change(20, a => a with { Cast = f.Spell(24243, .1, 5, target: 163) }); f.Frame(.1);
        Check(f.Native.Damage(f.NativeViewer).Single().Mask == 1UL << 63
            && f.Native.Damage(f.NativeViewer).Single().Type == "Tankbuster", "Knave Beta high-slot identity and type");
        f.Change(20, a => a with { Dead = true }); f.Frame(.2);
        Check(f.Native.GlobalHints().Contains("Tankbuster cleave") && !f.Native.Damage(f.NativeViewer).Any(),
            "Knave raw dead source keeps global but no active bait damage");
        f.Change(20, a => a with { Dead = false, Cast = null }); f.Frame(.3);
        f.Change(20, a => a with { Cast = f.Spell(24235, .4, 5, target: 123) }); f.Frame(.4);
        Check(!f.Native.Damage(f.NativeViewer).Any(), "Knave Alpha no invented prediction");
        var component = f.Source!.Components.Single(c => c.GetType().Name == "MagicArtilleryAlpha");
        component.OnCastFinished(f.Session.World.Actors.Find(20)!, new ActorCastInfo { Action = new(ActionType.Spell, 24235), TargetID = 108 });
        f.Native.Finish(f.Native.Actors[20], f.Spell(24235, target: 108));
        f.Compare();
        Check(f.Native.Casts.Count(c => c.Rule.Component == "MagicArtilleryAlpha") == 1, "Knave Alpha unrelated target Finish retained");
    }

    private static void KnaveSafeBlockDrawing()
    {
        using var f = KnaveFixture();
        KnaveBox(f, f.Center + new Vector3(-10, 0, 14), .1);
        KnaveBox(f, f.Center + new Vector3(10, 0, 14), .2);
        f.Actors.Add(Cll1Fixture.Actor(50, 0x233C, f.Center) with
            { Cast = f.Spell(24774, .3, 10, f.Center - Vector3.UnitZ * 20) with { Rotation = 0 } });
        f.Actors.Add(Cll1Fixture.Actor(51, 0x233C, f.Center) with
            { Cast = f.Spell(24775, .3, 10, f.Center + new Vector3(0, 0, 30)) with { Rotation = MathF.PI } });
        f.Change(20, a => a with { Cast = f.Spell(24241, .3, 5) with { Rotation = 0 } }); f.Frame(.3);
        var source = f.Source!.Components.OfType<GenericKnockback>().Single();
        var sink = new MechanicDrawSink(new());
        using (MechanicDrawSink.Install(sink)) source.DrawArenaBackground(0, f.Viewer);
        var rects = sink.Commands.OfType<MechanicDrawZoneRect>().ToArray();
        var native = f.Native.KnaveSafeBlocks(f.NativeViewer).ToArray();
        Check(rects.Select(r => r.Origin.ToVec3()).SequenceEqual(native), "Knave source sink safe wall midpoint order all raw blocked");
        Check(rects.All(r => r.LenFront == 4 && r.LenBack == 4 && r.HalfWidth == 4 && r.Color == Colors.SafeFromAOE),
            "Knave safe square source exact shape and color");
        var expected = source.ActiveKnockbacks(0, f.Viewer)[0];
        var nativeKb = f.Native.KnaveLunge!;
        var wall = expected.SafeWalls[0];
        var atSixty = wall.Vertex1 - 60f * expected.Direction.ToDirection();
        // Isolate a single source wall through the native wall snapshot.
        var onlyWall = new KnaveLunge(f.Center, 0, START, [f.Center + new Vector3(-10, 0, 14)], f.Center);
        Check(onlyWall.Distance(atSixty.ToVec3()) == 0, "Knave native exact sixty boundary forbids");
        Check(nativeKb.Walls.Length == 2, "Knave both raw walls retained");
    }

    private static void KnaveColdInputs()
    {
        using var f = KnaveFixture(false);
        f.Actors.Add(Cll1Fixture.Actor(50, 0x322E, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(51, 0x322E, f.Center) with { Kind = 1, SubKind = 4 });
        f.Actors.Add(Cll1Fixture.Actor(52, 0x322E, f.Center) with { SubKind = 2 });
        f.Change(20, a => a with { Cast = f.Spell(24240, .1, 5, f.Center + Vector3.UnitX * 12) });
        f.Actors.Add(Cll1Fixture.Actor(53, 0x233C, f.Center) with { Cast = f.Spell(24241, .1, 5) with { Rotation = 0 } });
        f.Frame(.1);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.2);
        Check(f.Native.HeavyEnergy.Count == 1 && f.Native.HeavyEnergy[0].Actor.Id == 50,
            "Knave cold Created filters Player Pet");
        Check(f.Native.KnaveLunge!.Walls.Length == 1 && f.Native.KnaveArena.Squares.Count == 0,
            "Knave cold per-component Box precedes Lunge");
    }

    private static void KnavePriority()
    {
        using var f = KnaveFixture();
        f.Change(20, a => a with { Cast = f.Spell(24243, .1, 5, target: 101) }); f.Frame(.1);
        ComparePriority();
        Check(!f.Native.KnavePriorityPlayers(f.NativeViewer).Single().Danger, "Knave Beta Interesting");
        f.Actors.Add(Cll1Fixture.Actor(50, 0x233C, f.Center) with { Cast = f.Spell(24235, .2, 5, target: 101) }); f.Frame(.2);
        ComparePriority();
        Check(f.Native.KnavePriorityPlayers(f.NativeViewer).Single().Danger, "Knave Alpha Danger wins over Beta");
        Check(!f.Native.KnavePriorityPlayers(f.Native.Actors[101]).Any(), "Knave viewer marker excluded");
        f.Change(101, a => a with { Targetable = false }); f.Frame(.3);
        Check(!f.Native.KnavePriorityPlayers(f.NativeViewer).Any(), "Knave untargetable marker omitted");
        f.Change(101, a => a with { Targetable = true, Dead = true }); f.Frame(.4);
        Check(!f.Native.KnavePriorityPlayers(f.NativeViewer).Any(), "Knave dead marker omitted");
        f.Actors.RemoveAll(a => a.Id == 101); f.Frame(.5);
        f.Actors.Add(Cll1Fixture.Actor(101, 0, f.Center) with { Kind = 1, SubKind = 4 }); f.Frame(.6);
        ComparePriority();
        Check(!f.Native.KnavePriorityPlayers(f.NativeViewer).Any(), "Knave replacement does not inherit original target");

        void ComparePriority()
        {
            var target = f.Session.World.Actors.Find(101)!;
            var priorities = f.Source!.Components.Select(c =>
            {
                uint color = 0;
                return c.CalcPriority(0, f.Viewer, 1, target, ref color);
            }).ToArray();
            var danger = priorities.Contains(BossComponent.PlayerPriority.Danger);
            var interesting = priorities.Contains(BossComponent.PlayerPriority.Interesting);
            var markers = f.Native.KnavePriorityPlayers(f.NativeViewer).ToArray();
            Check(markers.Length == (danger || interesting ? 1 : 0)
                && (markers.Length == 0 || markers[0].Danger == danger), "Knave source CalcPriority exact target identity");
        }
    }

    private static void KnaveRasterizedCell()
    {
        var center = KnaveArena.Center;
        var kb = new KnaveLunge(center, 0, START, [center + new Vector3(4.3f, 0, 19.8f)], center);
        var geometry = new KnaveLungeTemplate(kb, center, null, 0).Resolve(center, 0, null);
        var corner = center + new Vector3(8, 0, 15);
        var vertices = geometry.GetContours().SelectMany(c => c).Where(p =>
            p.X >= corner.X && p.X <= corner.X + .25f && p.Z >= corner.Z && p.Z <= corner.Z + .25f).ToArray();
        Check(vertices.Length > 0 && vertices.All(p => !geometry.Contains(p)), "Knave approximate contour vertex inside truly safe cell");
        var snapshot = new SafeZoneSnapshot(1, START, new RectangleGeometry(center, 0, 64, 64), [], [], []);
        var map = RasterizedMap.Build(snapshot, center, new SolveOptions { GridResolution = .25f, ArenaSafetyMargin = 0 }, START);
        var cell = map.WorldToCell(corner + new Vector3(.125f, 0, .125f));
        Check(map.CellCenter(cell.Col, cell.Row) == corner + new Vector3(.125f, 0, .125f), "Knave exact real quarter-grid alignment");
        var method = typeof(RasterizedMap).GetMethod("CellIntersectsGeometry", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Check(!(bool)method.Invoke(map, [geometry, cell.Col, cell.Row])!, "Knave real RasterizedMap safe cell polluted by approximate outline");
        var dangerCell = map.WorldToCell(center + Vector3.UnitX * 20);
        Check((bool)method.Invoke(map, [geometry, dangerCell.Col, dangerCell.Row])!, "Knave real RasterizedMap keeps actual danger");
        var tiny = new PolygonRegionGeometry(center,
            [[new(.03125f, .03125f), new(.09375f, .03125f), new(.03125f, .09375f)]], [], []);
        var tinyCell = map.WorldToCell(center + new Vector3(.125f, 0, .125f));
        Check(!tiny.Contains(map.CellCenter(tinyCell.Col, tinyCell.Row))
            && (bool)method.Invoke(map, [tiny, tinyCell.Col, tinyCell.Row])!,
            "Knave RasterizedMap retains contour fallback for a real tiny island wholly inside a cell");
    }
}
