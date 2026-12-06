using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunHeavyFlight(Action<string, Action> run)
    {
        run("HeavyFlight source full eleven components client arena hole and default lifecycle", HeavyFlightManifest);
        foreach (var rule in HeavyFlightCatalog.Definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide))
            run("HeavyFlight source standard cold raw clock Finish " + rule.Component, () => HeavyFlightStandard(rule));
        run("HeavyFlight source real animation Lower Upper full module FIFO counters", HeavyFlightFullLasers);
        run("HeavyFlight source real Start Impact Finish stays actual Effects FIFO", HeavyFlightFullImpact);
        run("HeavyFlight source Energy real Timeline duplicates destruction old Actor and same ID replacement", HeavyFlightEnergy);
        run("HeavyFlight source ChemicalBurn real 3 minimum 1 maximum dynamic Party64 counts and permissions", HeavyFlightTowers);
        run("HeavyFlight source icons independent FIFO fallback raw damage and original Actor identity", HeavyFlightBaits);
        run("HeavyFlight source cold activation no Timeline icon animation history and complete Clear", HeavyFlightCold);
        run("HeavyFlight source sector ULP Check versus SDF exact host geometry and crossing segments", HeavyFlightSectorEdges);
        run("HeavyFlight source Pet Timeline icon animation accepted but Spell Effect excluded", HeavyFlightPetEvents);
        run("HeavyFlight source same ID viewer new generation keeps ID drawing and original-reference AI split", HeavyFlightViewerGeneration);
    }

    private static CastrumFixture HeavyFlightFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat: combat, alliance: HeavyFlightCatalog.Definition);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1EA1A1, f.Center + new Vector3(20, 0, 2)));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EB055, f.Center + new Vector3(10.137f, 0, .271f)));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x2E6C, f.Center + new Vector3(14, 0, -7)));
        return f;
    }

    private static void HeavyFlightManifest()
    {
        using var f = HeavyFlightFixture(); f.Frame(0);
        Check(f.Source!.Components.Count() == 11 && f.Native.ActiveRules.Count() == 11, "HeavyFlight actual eleven components");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(9650)?.Singular.ToString() == f.Native.Definition.Name, "HeavyFlight client name");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(736)?.TerritoryType.RowId == 917, "HeavyFlight client CFC territory");
        Check(f.Native.Arena.GetContours().Count() == 2 && ((AllianceArenaGeometry)f.Native.Arena).FillPolygons!.Count == 384, "HeavyFlight actual donut contours and triangles");
        for (var x = 169f; x < 232; x += .371f)
            for (var z = -131f; z < -69; z += .417f)
                Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0), "HeavyFlight resolved arena exact classification");
        f.Change(1, a => a with { Hp = 0 }); f.Frame(1);
        Check(!f.Native.Active && f.Native.Completed, "HeavyFlight source default HP zero completes");
    }

    private static void HeavyFlightStandard(BozjaRule rule)
    {
        using var f = HeavyFlightFixture(combat: false);
        f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], total: .01f) }); f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.07);
        f.Frame(.2);
        f.Change(20, a => a with { Cast = null }); f.Frame(.4);
        Check(!f.Native.Casts.Any(c => c.Rule == rule), "HeavyFlight standard actual Finish consumes");
    }

    private static void HeavyFlightAnim(CastrumFixture f, double at, ulong id, uint state)
        => f.Frame(at, packet: new MechanicEventEObjAnimation(id, (ushort)(state >> 16), (ushort)state),
            native: () => f.Region.EAnim(id, state));

    private static void HeavyFlightFullLasers()
    {
        using var f = HeavyFlightFixture(); f.Frame(0);
        for (var i = 0; i < 17; ++i) f.Effect(.01 * i, 20470);
        HeavyFlightAnim(f, .2, 30, 0x00100020);
        var upperEvents = 0;
        foreach (var angle in new[] { .1f, 2.2f, -2.2f, 1.1f })
        {
            f.Change(30, a => a with { Position = f.Center + new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle)) * 20 });
            HeavyFlightAnim(f, .3, 30, 0x00800100);
            if (++upperEvents == 3)
                Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "UpperLaser" && a.Risky) == 4,
                    "HeavyFlight source first three-item query leaves later sorted hidden wave risky");
        }
        f.Effect(.4, 20470);
        Check(f.Native.HeavyFlight.Lower.Count == 0, "HeavyFlight empty counter poisons then clears new Lower");
        for (var i = 0; i < 60; ++i) f.Effect(.5 + .01 * i, i % 2 == 0 ? 20471u : 20617u);
        Check(f.Native.HeavyFlight.Upper.Count == 0 && f.Native.HeavyFlight.UpperCasts == 0, "HeavyFlight actual upper FIFO all four waves");
    }

    private static void HeavyFlightFullImpact()
    {
        using var f = HeavyFlightFixture(); f.Frame(0);
        for (var i = 0; i < 3; ++i)
        {
            f.Change(20, a => a with { Cast = f.Spell(20479, i, .01f, f.Center + new Vector3(i + 10, 0, i)) }); f.Frame(i);
            f.Change(20, a => a with { Cast = null }); f.Frame(i + .1);
        }
        Check(f.Native.HeavyFlight.Impacts.Count == 4, "HeavyFlight Finish retains third appended donut");
        for (var i = 0; i < 4; ++i) f.Effect(4 + i, i % 2 == 0 ? 20478u : 20480u);
    }

    private static void HeavyFlightTimeline(CastrumFixture f, double at, ulong actor, ushort id)
        => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actor, id),
            native: () => f.Region.PlayActionTimeline(actor, id));

    private static void HeavyFlightEnergy()
    {
        using var f = HeavyFlightFixture(); f.Frame(0);
        Check(f.Native.HeavyEnergy.Count == 0, "HeavyFlight Created does not invent Timeline");
        HeavyFlightTimeline(f, .1, 32, 0x11D2);
        HeavyFlightTimeline(f, .2, 32, 0x11D2);
        Check(f.Native.HeavyEnergy.Count == 2 && f.Native.Visible().Where(a => a.Cast.Rule.Component == "Energy")
            .Select(a => a.Cast.Generation).Distinct().Count() == 2, "HeavyFlight duplicate Timeline retains two distinct previews");
        f.Change(32, a => a with { Position = a.Position + Vector3.UnitZ, Rotation = -.71f, Dead = true }); f.Frame(.3);
        HeavyFlightTimeline(f, .4, 32, 0x11E7);
        var old = f.Native.HeavyEnergy.Single();
        f.Actors.RemoveAll(a => a.Id == 32); f.Frame(.5);
        Check(old.Destroyed && f.Native.HeavyEnergy.Count == 1, "HeavyFlight Destroyed does not remove Timeline list");
        f.Actors.Add(Cll1Fixture.Actor(32, 0x2E6C, f.Center + Vector3.UnitX * 17)); f.Frame(.6);
        f.Effect(.7, 20474, 32);
        Check(ReferenceEquals(f.Native.HeavyEnergy.Single(), old), "HeavyFlight new same ID Effect cannot consume old reference");
        HeavyFlightTimeline(f, .8, 32, 0x11D2); f.Effect(.9, 20474, 32);
        Check(ReferenceEquals(f.Native.HeavyEnergy.Single(), old), "HeavyFlight current reference removed independently");
    }

    private static void HeavyFlightTowers()
    {
        using var f = HeavyFlightFixture(); f.Frame(0);
        HeavyFlightAnim(f, .1, 31, 0x00010002);
        var tower = f.Native.Towers.Single();
        var source = (GenericTowers)f.Source!.Components.Single(c => c.GetType().Name == "ChemicalBurn");
        Check(source.Towers[0].MinSoakers == 3 && source.Towers[0].MaxSoakers == 1, "HeavyFlight real contradictory source thresholds");
        var center = tower.Origin;
        f.Actors.Add(Cll1Fixture.Actor(200, 0, center)); // Non-party OID0 must not count.
        var tick = 0;
        foreach (var count in new[] { 0, 1, 2, 3, 1, 0 })
        {
            for (var i = 0; i < 8; ++i)
                f.Change((ulong)(100 + i), a => a with { Position = center + Vector3.UnitX * (i < count ? 0 : 12), Dead = false });
            f.Frame(1 + ++tick * .01);
            Check(f.Native.NumInside(tower) == count, "HeavyFlight dynamic count excludes non-party OID0");
            var view = f.Native.TowerViews(f.NativeViewer).Single();
            Check(view.Safe == (count <= 1) && view.Outline, "HeavyFlight source foreground max threshold");
            if (count == 1)
                Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Too few soakers in the tower!")
                    && !f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "ChemicalBurn"), "HeavyFlight min3 max1 single no invented join/avoid");
        }
        foreach (var slot in new[] { 8, 23, 24, 63 })
        {
            f.Party.Add(new(slot, "", 200)); f.Frame(2 + slot * .001);
            Check(f.Native.NumInside(tower) == f.Party.Count(p => p.EntityId == 200), "HeavyFlight all explicit slots count dynamically");
        }
        f.Change(200, a => a with { Dead = true }); f.Frame(3);
        Check(f.Native.NumInside(tower) == 0, "HeavyFlight dead high-slot soaker excluded");
        f.Change(200, a => a with { Dead = false, Kind = 2, SubKind = 1 }); f.Frame(3.1);
        Check(f.Native.NumInside(tower) == 4, "HeavyFlight party NPC counts per source slot");
        HeavyFlightAnim(f, 3.2, 31, 0x00010002);
        f.Effect(4, 20469); Check(f.Native.Towers.Length == 2, "HeavyFlight failure action does not clear");
        f.Change(20, a => a with { Cast = f.Spell(20468, 4, .1f) }); f.Frame(4.1);
        f.Change(20, a => a with { Cast = null }); f.Frame(4.2);
        Check(f.Native.Towers.Length == 2, "HeavyFlight ordinary Finish does not consume towers");
        f.Effect(30, 20468); Check(f.Native.Towers.Length == 0, "HeavyFlight real Effect clears all towers beyond overdue");
    }

    private static void HeavyFlightIcon(CastrumFixture f, double at, uint icon, ulong actor, ulong target)
        => f.Frame(at, packet: new MechanicEventIcon(icon, target, actor),
            native: () => f.Region.Icon(actor, icon, target));

    private static void HeavyFlightBaits()
    {
        using var f = HeavyFlightFixture(); f.Frame(0);
        HeavyFlightIcon(f, .1, 230, 100, 101);
        HeavyFlightIcon(f, .2, 172, 101, 100);
        HeavyFlightIcon(f, .3, 230, 102, 999);
        Check(f.Native.SeekerBaits.Select(b => b.Target.Actor.Id).SequenceEqual(new ulong[] { 101, 100, 102 }), "HeavyFlight targetID then callback actor fallback");
        var damage = f.Native.DamageForHost(f.NativeViewer);
        Check(damage.Any(d => d.Type == "Tankbuster") && damage.Any(d => d.Type == "Raidwide"), "HeavyFlight voltage default Raidwide retained");
        var old = f.Native.SeekerBaits[0].Target;
        f.Actors.RemoveAll(a => a.Id == 101); f.Frame(.4);
        f.Actors.Add(Cll1Fixture.Actor(101, 0, f.Center + Vector3.UnitZ * 12) with { Kind = 1, SubKind = 4 }); f.Frame(.5);
        Check(old.Destroyed && !ReferenceEquals(f.Native.Actors[101], old), "HeavyFlight original bait survives destroyed target generation");
        f.Effect(.6, 20484, 20);
        Check(f.Native.SeekerBaits.Count == 2, "HeavyFlight voltage independent FIFO");
        f.Effect(.7, 20482, 32);
        Check(f.Native.SeekerBaits.Single().Target.Actor.Id == 102, "HeavyFlight any NPC source consumes matching component FIFO");
        f.Change(102, a => a with { Dead = true }); f.Frame(.8);
        Check(f.Native.SeekerBaits.Count == 0, "HeavyFlight Update permanently removes Dead targets");
    }

    private static void HeavyFlightCold()
    {
        using var f = HeavyFlightFixture(combat: false); f.Frame(0);
        HeavyFlightTimeline(f, .1, 32, 0x11D2);
        HeavyFlightAnim(f, .2, 30, 0x00800100);
        HeavyFlightIcon(f, .3, 230, 100, 101);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(f.Native.HeavyEnergy.Count + f.Native.SeekerBaits.Count + f.Native.HeavyFlight.Upper.Count == 0,
            "HeavyFlight no cold invented Timeline animation icon history");
        HeavyFlightTimeline(f, 2, 32, 0x11D2); HeavyFlightAnim(f, 2.1, 30, 0x00100020);
        f.Native.Clear();
        Check(f.Native.HeavyEnergy.Count + f.Native.SeekerBaits.Count + f.Native.HeavyFlight.Lower.Count == 0
            && f.Native.HeavyFlight.LowerCasts == 0, "HeavyFlight complete Clear releases state");
    }

    private static void HeavyFlightSectorEdges()
    {
        using var f = HeavyFlightFixture(); f.Frame(0);
        var rule = HeavyFlightCatalog.Definition.Rules.Single(r => r.Component == "UpperLaser");
        foreach (var rotation in new[] { 0f, MathF.PI / 3, -2 * MathF.PI / 3, MathF.PI })
        foreach (var inner in new[] { 14f, 21f })
        {
            var outer = inner == 14 ? 23f : 30f;
            var template = new PtDonutSectorTemplate(inner, outer, 60f * (MathF.PI / 180f));
            var source = new AOEShapeDonutSector(inner, outer, 30f.Degrees());
            var zone = new BozjaZone("edge", rule.Component, START, template, f.Center, rotation);
            var geometry = f.Native.ConvertNavigation(zone, f.Center, 29.5f).Single();
            var cast = new BozjaCast(1, rule, f.Native.Primary!, f.Center, rotation, START) { ShapeOverride = template };
            foreach (var angle in new[] { rotation, rotation - 30f * (MathF.PI / 180f), rotation + 30f * (MathF.PI / 180f) })
            foreach (var radius in new[] { 0f, inner, outer, inner - .001f, inner + .001f, outer - .001f, outer + .001f })
            {
                var (sin, cos) = Math.SinCos(angle);
                var basis = f.Center + new Vector3((float)sin * radius, 0, (float)cos * radius);
                foreach (var x in new[] { MathF.BitDecrement(basis.X), basis.X, MathF.BitIncrement(basis.X) })
                foreach (var z in new[] { MathF.BitDecrement(basis.Z), basis.Z, MathF.BitIncrement(basis.Z) })
                {
                    var point = new Vector3(x, 0, z);
                    var expected = source.Distance(new(f.Center.X, f.Center.Z), new(rotation)).Distance(new(x, z));
                    Check(expected == zone.Distance(x, z), "HeavyFlight ring source raw SDF exact world ULP");
                    Check(source.Check(new(x, z), new(f.Center.X, f.Center.Z), new(rotation)) == cast.Contains(point),
                        "HeavyFlight source Check strict inner boundary separate from AI");
                    Check(geometry.Contains(point, 0) == (expected <= 0), "HeavyFlight published geometry exact SDF boundary");
                }
            }
            var front = new Vector3(MathF.Sin(rotation), 0, MathF.Cos(rotation));
            Check(geometry.IntersectsSegment(f.Center, f.Center + front * 40, 0), "HeavyFlight radial crossing intersects sector despite safe endpoints");
            Check(!geometry.IntersectsSegment(f.Center - front * 40, f.Center, 0), "HeavyFlight rear segment remains safe");
        }
    }

    private static void HeavyFlightPetEvents()
    {
        using var f = HeavyFlightFixture();
        f.Change(32, a => a with { SubKind = 2 });
        f.Change(30, a => a with { SubKind = 2 });
        f.Change(31, a => a with { SubKind = 2 });
        f.Frame(0);
        HeavyFlightTimeline(f, .2, 32, 0x11D2);
        HeavyFlightAnim(f, .3, 30, 0x00100020);
        HeavyFlightAnim(f, .4, 31, 0x00010002);
        HeavyFlightIcon(f, .5, 230, 32, 100);
        Check(f.Native.HeavyEnergy.Count == 1 && f.Native.HeavyFlight.Lower.Count == 1
            && f.Native.Towers.Length == 1 && f.Native.SeekerBaits.Count == 1, "HeavyFlight source no Pet filter on Timeline EAnim Icon");
        f.Effect(.6, 20474, 32); f.Effect(.7, 20468, 31); f.Effect(.8, 20482, 32);
        Check(f.Native.HeavyEnergy.Count == 1 && f.Native.Towers.Length == 1 && f.Native.SeekerBaits.Count == 1,
            "HeavyFlight source Pet actual Effects do not consume queues");
        HeavyFlightTimeline(f, .9, 32, 0x11E7);
        Check(f.Native.HeavyEnergy.Count == 0, "HeavyFlight Pet Timeline end consumes same original");
    }

    private static void HeavyFlightViewerGeneration()
    {
        using var f = HeavyFlightFixture(); f.Frame(0);
        HeavyFlightIcon(f, .1, 230, 101, 100);
        var original = f.NativeViewer;
        f.Actors.RemoveAll(a => a.Id == 100); f.Frame(.2, compare: false);
        f.Actors.Add(Cll1Fixture.Actor(100, 0, f.Center + new Vector3(12, 0, 8)) with { Kind = 1, SubKind = 4 }); f.Frame(.3);
        Check(original.Destroyed && ReferenceEquals(f.Native.SeekerBaits.Single().Target, original),
            "HeavyFlight old target not rebound to new viewer");
        var rule = f.Native.SeekerBaits.Single().Rule;
        var zones = f.Native.Navigation(f.NativeViewer).Where(z => z.Component == rule.Component).ToArray();
        Check(zones.Length == 1 && zones[0].Shape is MasterPlayer.Spatial.SafeZone.RayRectangleTemplate,
            "HeavyFlight same ID viewer treated as other by original-reference AI");
        Check(!f.Native.HeavyFlightPriorityPlayers(f.NativeViewer).Any(),
            "HeavyFlight same ID new viewer not Interesting old target");
    }
}
