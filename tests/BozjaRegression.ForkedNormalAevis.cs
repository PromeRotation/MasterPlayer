using System.Numerics;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Spatial.SafeZone;

internal static partial class BozjaRegression
{
    private static void RunForkedNormalAevis(Action<string, Action> run)
    {
        run("ForkedNormalAevis source eleven shapes location targeting and head Pull", ForkedNormalAevisShapes);
        run("ForkedNormalAevis source orb creation snapshots selectors tempest and lifecycle", ForkedNormalAevisOrbs);
        run("ForkedNormalAevis source cold actor order and status slots", ForkedNormalAevisCold);
        run("ForkedNormalAevis source central knockback immunity and curse override landing", ForkedNormalAevisKnockbacks);
        run("ForkedNormalAevis projected curse source boolean ULP and segment geometry", ForkedNormalAevisProjection);
        run("ForkedNormalAevis source high party slot storm immunity", ForkedNormalAevisHighSlot);
        run("ForkedNormalAevis projected marker source ray and boundary cases", ForkedNormalAevisMarkers);
    }

    private static CastrumFixture ForkedNormalAevisFixture(bool combat = true)
        => new(combat, alliance: ForkedNormalAevisCatalog.Definition) { ContentFinderOverride = 1093 };

    private static void ForkedNormalAevisShapes()
    {
        using var f = ForkedNormalAevisFixture(false);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4C12, f.Center) with { InCombat = true });
        f.Frame(0);
        Check(f.Native.Active, "ForkedNormalAevis either head can Pull while primary idle");
        var at = 1d;
        foreach (var action in f.Native.Definition.Rules[0].Actions)
        {
            f.Change(20, a => a with { Cast = f.Spell(action, at, point: f.Center + Vector3.UnitZ * 8) });
            f.Frame(at);
            f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 5, Rotation = 2 });
            f.Frame(at + .1);
            f.Change(20, a => a with { Cast = null });
            f.Frame(at + .2);
            at += 1;
        }
        f.Change(1, a => a with { Dead = true });
        f.Frame(at);
        Check(f.Native.Completed && f.Source == null, "ForkedNormalAevis primary ordinary phase completion");
    }

    private static void ForkedNormalAevisOrbs()
    {
        using var f = ForkedNormalAevisFixture();
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4C16, f.Center + Vector3.UnitX * 4));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4C16, f.Center + Vector3.UnitX * 22));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x4C17, f.Center + Vector3.UnitZ * 4));
        f.Frame(0);
        f.Change(30, a => a with { Position = f.Center + Vector3.UnitZ * 30 });
        f.Change(20, a => a with { Cast = f.Spell(50697, 1, point: f.Center) });
        f.Frame(1);
        var orbs = f.Native.Visible(f.NativeViewer).Where(a => a.Cast.Rule.Component == "OrbExplosions").ToArray();
        Check(orbs.Length == 1 && orbs[0].Cast.Origin == f.Center + Vector3.UnitX * 4,
            "ForkedNormalAevis orb uses original Created position and attribute within15");
        f.Change(30, a => a with { Dead = true });
        f.Change(20, a => a with { Cast = null });
        f.Frame(2);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "OrbExplosions") == 1,
            "ForkedNormalAevis displayed orb survives death and early Finish");
        f.Change(20, a => a with { Cast = f.Spell(47735, 3) });
        f.Frame(3);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "OrbExplosions") == 3,
            "ForkedNormalAevis tempest consumes all remaining attributes");
        f.Change(20, a => a with { Cast = null });
        f.Frame(11);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "OrbExplosions"),
            "ForkedNormalAevis Finish activation cleanup and strict TTL");
    }

    private static void ForkedNormalAevisCold()
    {
        using var f = ForkedNormalAevisFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(50697, point: f.Center) });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4C16, f.Center));
        f.Change(100, a => a with { Statuses =
        [
            new(5403, 0, 0, START.AddSeconds(13)) { SlotIndex = 1 },
            new(5404, 0, 0, START.AddSeconds(13)) { SlotIndex = 59 },
        ] });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true });
        f.Frame(1);
        Check(f.Native.ForkedNormalAevisMovements(f.NativeViewer, f.Native.Definition.Rules[3]).Single().To.X > f.Center.X,
            "ForkedNormalAevis last real status slot chooses west +X");
        f.Change(100, a => a with { Statuses = [] });
        f.Frame(2);
        Check(!f.Native.ForkedNormalAevisMovements(f.NativeViewer, f.Native.Definition.Rules[3]).Any(),
            "ForkedNormalAevis StatusLose clears by actor");
    }

    private static void ForkedNormalAevisKnockbacks()
    {
        using var f = ForkedNormalAevisFixture();
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 10, Statuses =
        [
            new(1209, 0, 100, START.AddSeconds(20)) { SlotIndex = 1 },
            new(5403, 0, 0, START.AddSeconds(5)) { SlotIndex = 59 },
        ] });
        f.Change(20, a => a with { Cast = f.Spell(48243) });
        f.Frame(0);
        Check(!f.Native.ForkedNormalAevisMovements(f.NativeViewer, f.Native.Definition.Rules[2]).Any()
            && f.Native.ForkedNormalAevisMovements(f.NativeViewer, f.Native.Definition.Rules[3]).Count() == 1,
            "ForkedNormalAevis role immunity affects storm but source override ignores it for curse");
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center) with
            { Cast = f.Spell(50703, point: f.Center - Vector3.UnitX * 10) });
        f.Frame(.2);
        f.Change(100, a => a with { Statuses = [new(5404, 0, 0, START) { SlotIndex = 59, ZeroRemainingTime = true }] });
        f.Frame(.3);
        f.Change(20, a => a with { Cast = null });
        f.Frame(.4);
        // A truncated packet must be sampled continuously; a later fresh snapshot
        // after a long gap is a new status observation in the real feed contract.
        for (var at = 1d; at <= 14; ++at) f.Frame(at);
        f.Frame(14.3);
        Check(f.Native.ForkedNormalAevisMovements(f.NativeViewer, f.Native.Definition.Rules[3]).Any(),
            "ForkedNormalAevis fallback13 curse retained at exact activation+1");
        f.Frame(14.301);
        Check(!f.Native.ForkedNormalAevisMovements(f.NativeViewer, f.Native.Definition.Rules[3]).Any(),
            "ForkedNormalAevis fallback13 curse expires strictly after activation+1");
    }

    private static void ForkedNormalAevisProjection()
    {
        var center = new Vector3(-900, 0, 700);
        foreach (var sign in new[] { -1, 1 })
        {
            var displacement = new Vector3(sign * 20, 0, 0);
            var source = new BossMod.SDKnockbackInAABBSquareFixedDirectionPlusMixedAOEs(
                new(center.X, center.Z), new(displacement.X, displacement.Z), 19.5f,
                [new(new BossMod.AOEShapeCircle(5), new(center.X, center.Z))], 1);
            var template = new ForkedCurseLandingTemplate(center, displacement,
                [new(new CircleTemplate(5), center, 0, START)]);
            var geometry = template.Resolve(center, 0, null);
            var xs = new List<float> { center.X - displacement.X };
            foreach (var offset in new[] { -19.5f, -5, 5, 19.5f })
            {
                var edge = center.X - displacement.X + offset;
                xs.AddRange([MathF.BitDecrement(edge), edge, MathF.BitIncrement(edge)]);
            }
            xs.AddRange(Enumerable.Range(-80, 161).Select(i => center.X + i * .731f));
            foreach (var x in xs)
                for (var z = center.Z - 34; z < center.Z + 34; z += .713f)
                {
                    var expected = source.Distance(new(x, z));
                    Check(expected == template.SourceDistance(x, z)
                        && (expected == 0) == geometry.Contains(new(x, 0, z), 0),
                        "ForkedNormalAevis curse raw source boolean and published geometry");
                }
            var origin = center - displacement;
            Check(geometry.IntersectsSegment(origin - Vector3.UnitX * 10, origin + Vector3.UnitX * 10, 0),
                "ForkedNormalAevis projected segment crosses landing AOE with safe endpoints");
            Check(!geometry.IntersectsSegment(origin + new Vector3(-10, 0, 10), origin + new Vector3(10, 0, 10), 0),
                "ForkedNormalAevis projected safe segment remains inside square and outside AOE");
            var donut = new ForkedCurseLandingTemplate(center, displacement,
                [new(new DonutTemplate(5, 60), center, 0, START)]).Resolve(center, 0, null);
            Check(!donut.IntersectsSegment(origin, origin + Vector3.UnitX * 5, 0),
                "ForkedNormalAevis source donut inner boundary stays safe for a complete segment");
            var beyond = origin + Vector3.UnitX * 5;
            beyond.X = MathF.BitIncrement(beyond.X);
            Check(donut.IntersectsSegment(origin, beyond, 0),
                "ForkedNormalAevis representable segment outside donut hole is blocked");
        }
    }

    private static void ForkedNormalAevisHighSlot()
    {
        using var f = ForkedNormalAevisFixture();
        f.Party.RemoveAll(p => p.EntityId is 100 or 101);
        f.Party.Add(new(0, "", 101));
        f.Party.Add(new(63, "", 100));
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 10,
            Statuses = [new(1209, 0, 100, START.AddSeconds(20)) { SlotIndex = 59 }] });
        f.Change(20, a => a with { Cast = f.Spell(48243) });
        f.Frame(0);
        Check(f.Native.Party.Any(p => p.Slot == 63 && p.EntityId == 100)
            && !f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "StormsBreathKnockback"),
            "ForkedNormalAevis slot63 retained and immunity suppresses storm");
        f.Change(100, a => a with { Statuses = [] });
        f.Frame(.1);
        Check(f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "StormsBreathKnockback"),
            "ForkedNormalAevis high-slot StatusLose restores storm projection");
    }

    private static void ForkedNormalAevisMarkers()
    {
        using var f = ForkedNormalAevisFixture();
        f.Frame(0);
        foreach (var x in new[] { -25f, -20, -15, 0, 15, 20, 25 })
            foreach (var z in new[] { -20f, 0, 20 })
                foreach (var delta in new[] { new Vector3(20, 0, 0), new(-20, 0, 0), new(0, 0, 20), new(14, 0, 14), Vector3.Zero })
                {
                    var from = f.Center + new Vector3(x, 0, z);
                    var to = from + delta;
                    Vector3? expected = null;
                    if (f.Source!.Arena.InBounds(new(to.X, to.Z))) expected = to;
                    else
                    {
                        var direction = new BossMod.WDir(delta.X, delta.Z);
                        var length = direction.Length();
                        if (length != 0)
                        {
                            direction /= length;
                            var hit = f.Source.Arena.IntersectRayBounds(new(from.X, from.Z), direction);
                            if (hit <= length)
                                expected = new Vector3(from.X + hit * direction.X, 0, from.Z + hit * direction.Z);
                        }
                    }
                    Check(expected == f.Native.ForkedNormalAevisProjectedMarker(from, to),
                        "ForkedNormalAevis marker uses source from-to ray square clamp including axis-parallel wall origins");
                }
    }
}
