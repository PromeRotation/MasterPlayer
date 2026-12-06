using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunGladiator(Action<string, Action> run)
    {
        run("Gladiator standard source actions delayed damage and cold activation", GladiatorOrdinary);
        run("Gladiator rings all radii risk windows suppression and extra AI", GladiatorRings);
        run("Gladiator Rush mutable first risk sticky color hidden second FIFO", GladiatorRush);
        run("Gladiator updraft exact strict clock getter inversion rebuild and arbitrary destruction", GladiatorUpdraft);
        run("Gladiator LOS conditional Start rejected Finish first blocker frozen snapshot", GladiatorSight);
        run("Gladiator Silver actor ID first match late cache future ordering", GladiatorSilver);
        run("Gladiator wind all grounds State7 dead and prediction consumption", GladiatorWind);
        run("Gladiator circle rectangle and LOS complement actual host geometry", GladiatorGeometry);
    }

    private static CastrumFixture GladiatorFixture(bool combat = true)
        => new(combat, alliance: SildihnGladiatorCatalog.Definition) { ContentFinderOverride = 868 };

    private static void GladiatorOrdinary()
    {
        using var f = GladiatorFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(30290) });
        f.Frame(0); f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
        f.Change(20, a => a with { Cast = null }); f.Frame(.2);
        var at = 1d;
        foreach (var action in new uint[] { 30281, 30285, 30278, 30284, 30294, 30282, 30290, 30288, 30295 })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, at, point: f.Center + Vector3.UnitX * 3) });
            f.Frame(at++); f.Change(20, a => a with { Cast = null }); f.Frame(at++);
        }
        Check(f.Native.DelayedHits.Count == 1, "Gladiator MightySmite persists after Finish");
        f.Frame(at++, packet: new MechanicEventActionEffect(20, 1, 30295, 999, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 30295, 999));
        Check(f.Native.DelayedHits.Count == 1, "Gladiator unmatched target effect preserves delayed hit");
        f.Frame(at++, packet: new MechanicEventActionEffect(20, 1, 30295, 100, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 30295, 100));
        Check(f.Native.DelayedHits.Count == 0, "Gladiator exact target effect consumes delayed hit");
    }

    private static void GladiatorRings()
    {
        using var f = GladiatorFixture(); f.Frame(0);
        var at = 1d;
        for (uint ring = 0; ring < 3; ++ring)
        {
            f.Change(20, a => a with { Cast = f.Spell(30271 + ring, at, 10) }); f.Frame(at++);
            f.Tick(at += 4); f.Tick(at += 3);
            f.Change(1, a => a with { Cast = f.Spell(30281, at) }); f.Frame(at++);
            Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component.StartsWith("RingOfMight")), "Gladiator Sundered hides ring views");
            Check(f.Native.Navigation(f.NativeViewer).Any(z => z.Component.StartsWith("RingOfMight")), "Gladiator ring extra AI survives suppression");
            f.Change(20, a => a with { Cast = null }); f.Frame(at++);
            f.Change(1, a => a with { Cast = null }); f.Frame(at++);
            f.Change(20, a => a with { Cast = f.Spell(30274 + ring, at) }); f.Frame(at++);
            f.Change(20, a => a with { Cast = null }); f.Frame(at++);
        }
    }

    private static void GladiatorRush()
    {
        using var f = GladiatorFixture();
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
        f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(30270, 1, 12) }); f.Frame(1);
        f.Change(30, a => a with { Cast = f.Spell(30269, 2, 8) }); f.Frame(2);
        f.Frame(6);
        var before = f.Native.Visible().First(a => a.Cast.Rule.Component == "RushOfMight");
        Check(before.Danger && before.Risky, "Gladiator Rush sorted first danger and time risk");
        f.Change(1, a => a with { Cast = f.Spell(30278, 7) }); f.Frame(7);
        var hidden = f.Native.Visible().Where(a => a.Cast.Rule.Component == "RushOfMight").ToArray();
        Check(hidden.Length == 1 && hidden[0].Danger, "Gladiator Rush danger color remains after Rack hides second");
        f.Change(20, a => a with { Cast = null }); f.Frame(8); // wrong source for first entry still consumes queue0
        f.Change(1, a => a with { Cast = null }); f.Frame(9);
        f.Change(30, a => a with { Cast = null }); f.Frame(10);
    }

    private static void GladiatorUpdraft()
    {
        using var f = GladiatorFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(30283, 1, 12) }); f.Frame(1);
        f.Change(20, a => a with { Cast = f.Spell(30285, 2, point: f.Center + Vector3.UnitX * 7) }); f.Frame(2);
        f.Change(20, a => a with { Cast = null }); f.Frame(3);
        f.Change(20, a => a with { Cast = f.Spell(30283, 4, 12) }); f.Frame(4);
        var component = f.Source!.Components.Single(c => c.GetType().Name == "BitingWindUpdraftVoidzone");
        var activation = (DateTime)component.GetType().GetField("activation", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(component)!;
        var at = (activation - START).TotalSeconds;
        f.Tick(at); f.Tick(at + .0001);
        Check(f.Native.Visible().Single(a => a.Cast.Rule.Component == "BitingWindUpdraftVoidzone").SafeColor, "Gladiator updraft strict past switches safe color");
        f.Change(20, a => a with { Cast = f.Spell(30283, at + 1, 12) }); f.Frame(at + 1);
        Check(f.Native.Visible().Single(a => a.Cast.Rule.Component == "BitingWindUpdraftVoidzone").SafeColor, "Gladiator new future clock does not unflip getter state");
        f.Change(20, a => a with { Cast = f.Spell(30285, at + 2) }); f.Frame(at + 2);
        f.Change(20, a => a with { Cast = null }); f.Frame(at + 3);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x39A2, f.Center)); f.Frame(at + 4);
        f.Actors.RemoveAll(a => a.Id == 40); f.Frame(at + 5);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "BitingWindUpdraftVoidzone"), "Gladiator any updraft destroyed disables persistent zone");
    }

    private static void GladiatorSight()
    {
        using var f = GladiatorFixture();
        f.Actors.Add(Cll1Fixture.Actor(40, 0x39A3, f.Center + Vector3.UnitZ * 7) with { HitboxRadius = 1.8f, AnimationState2 = 1 });
        f.Actors.Add(Cll1Fixture.Actor(41, 0x39A3, f.Center + new Vector3(5, 0, 8)) with { HitboxRadius = 2, Dead = true });
        f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(30283, 1, 12) }); f.Frame(1);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "ShatteringSteelMeteor"), "Gladiator no updraft rejects LOS Start");
        f.Change(20, a => a with { Cast = null }); f.Frame(2);
        f.Actors.Add(Cll1Fixture.Actor(50, 0x39A2, f.Center) with { Dead = true }); f.Frame(3);
        f.Change(20, a => a with { Cast = f.Spell(30283, 4, 12) }); f.Frame(4);
        f.Change(41, a => a with { Position = f.Center - Vector3.UnitX * 10, AnimationState2 = 1 }); f.Frame(5);
        f.Change(40, a => a with { AnimationState2 = 0 }); f.Frame(6);
        f.Change(1, a => a with { Cast = f.Spell(30283, 7, 4, point: f.Center + Vector3.UnitX * 2) }); f.Frame(7);
        f.Change(20, a => a with { Cast = null }); f.Frame(8);
        f.Actors.RemoveAll(a => a.Id == 50); f.Frame(9);
        f.Change(20, a => a with { Cast = f.Spell(30283, 10) }); f.Frame(10); // rejected start, accepted finish
        f.Change(20, a => a with { Cast = null }); f.Frame(11);
        f.Change(1, a => a with { Cast = null }); f.Frame(12);
    }

    private static void GladiatorSilver()
    {
        using var f = GladiatorFixture();
        f.Actors.Add(Cll1Fixture.Actor(30, 0x39A0, f.Center)); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(30291, 1) }); f.Frame(1);
        f.Change(30, a => a with { Cast = f.Spell(30292, 2) }); f.Frame(2);
        f.Change(20, a => a with { Cast = null }); f.Change(30, a => a with { Cast = null }); f.Frame(3);
        f.Tick(30); f.Effect(31, 30293, 1); // no matching actor ID, no version
        for (var i = 0; i < 5; ++i) { f.Effect(32 + 2 * i, 30293, 30); f.Effect(33 + 2 * i, 30293, 20); }
    }

    private static void GladiatorWind()
    {
        using var f = GladiatorFixture();
        f.Actors.Add(Cll1Fixture.Actor(40, 0x3AEC, f.Center + Vector3.UnitX * 5) with { Dead = true, EventState = 7 });
        f.Frame(0);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "BitingWindSmall") == 1, "Gladiator State7 dead ground remains active");
        f.Change(20, a => a with { Cast = f.Spell(31222, 1) }); f.Frame(1);
        f.Change(100, a => a with { Position = f.Center - Vector3.UnitZ * 7 }); f.Frame(2);
        f.Frame(3, packet: new MechanicEventActionEffect(20, 1, 31222, 100, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 31222, 100));
        f.Change(20, a => a with { Cast = null }); f.Frame(4);
        f.Actors.Add(Cll1Fixture.Actor(41, 0x3AEC, f.Center - Vector3.UnitZ * 7) with { EventState = 7 }); f.Frame(5);
        f.Actors.RemoveAll(a => a.Oid == 0x3AEC); f.Frame(6);
    }

    private static void GladiatorGeometry()
    {
        using var f = GladiatorFixture(); f.Frame(0);
        foreach (var interior in new MasterPlayer.Spatial.SafeZone.GeometryTemplate[]
            { new MasterPlayer.Spatial.SafeZone.CircleTemplate(6), new MasterPlayer.Spatial.SafeZone.RectangleTemplate(80, 4) })
        {
            var zone = new BozjaZone("", "", default, new MerchantSwordInvertedTemplate(interior, f.Center, .47f), f.Center, 0);
            var shape = f.Native.ConvertNavigation(zone, f.Center, 19.5f).Single();
            for (var x = f.Center.X - 19; x < f.Center.X + 19; x += .713f)
                for (var z = f.Center.Z - 19; z < f.Center.Z + 19; z += .917f)
                    Check(shape.Contains(new(x, 0, z), 0) == (zone.Distance(x, z) <= 0), "Gladiator inverted actual host predicate");
            Check(shape.GetContours().Count != 0, "Gladiator large forbidden complement retained");
        }
    }
}
