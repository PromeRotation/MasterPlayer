using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunSilkie(Action<string, Action> run)
    {
        run("Silkie ordinary source parameters cold activation and square border replacement", SilkieOrdinary);
        run("Silkie puff timeline original references duplicate cotton cache three clocks", SilkiePuffs);
        run("Silkie water predictions source targets event spawn and original grounds", SilkieWater);
        run("Silkie Dust Wash first source immunity old grounds and exact sequential movement", SilkieKnockbacks);
        run("Silkie EasternEwers actual Effect clamp repeated endpoint version cache", SilkieEwers);
        run("Silkie PuffAndTumble Finish Loc first match actor direction and cached clocks", SilkieTumbles);
        run("Silkie square knockback complements exact host point segment and full contours", SilkieGeometry);
    }

    private static CastrumFixture SilkieFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: SildihnSilkieCatalog.Definition) { ContentFinderOverride = 868 };
        foreach (var actor in f.Actors.Where(a => a.Id >= 100).ToArray())
            f.Change(actor.Id, a => a with { HitboxRadius = .5f });
        return f;
    }

    private static void SilkieTimeline(CastrumFixture f, double at, ulong id, ushort timeline = 0x11D1)
        => f.Frame(at, packet: new MechanicEventPlayActionTimeline(id, timeline),
            native: () => f.Native.PlayActionTimeline(id, timeline));

    private static void SilkieOrdinary()
    {
        using var f = SilkieFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(30520) });
        f.Frame(0); f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
        f.Change(20, a => a with { Cast = null }); f.Frame(.2);
        var at = 1d;
        foreach (var action in new uint[] { 30521, 30524, 30528, 30520, 30523, 30527, 30522, 30511, 30512, 30514, 30515, 30513, 30516, 30507, 30508 })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, at, point: f.Center + new Vector3(8, 0, -11)) });
            f.Frame(at++);
            if (action == 30508)
            {
                f.Change(1, a => a with { Cast = f.Spell(action, at) }); f.Frame(at++);
                Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "ArenaChange") == 1, "Silkie border overwrite");
                f.Frame(at++, packet: new MechanicEventMapEffect(4, 0x20001), native: () => f.Native.MapEffect(4, 0x20001));
            }
            f.Change(20, a => a with { Cast = null }); f.Change(1, a => a with { Cast = null }); f.Frame(at++);
        }
        f.Change(20, a => a with { Cast = f.Spell(30508, at) }); f.Frame(at++);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "ArenaChange"), "Silkie reduced arena stays reduced");
        f.Change(20, a => a with { Cast = null }); f.Frame(at++);
        foreach (var rule in SildihnSilkieCatalog.Definition.Rules.Where(r => r.Kind == BozjaRuleKind.Aoe))
        {
            Check(rule.GroupedFinish && rule.ExpectedNumCasters == 99, "Silkie reused grouped cast contract parameters");
            f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], at) }); f.Frame(at++);
            var caster = f.Session.World.Actors.Find(20)!;
            var different = caster.CastInfo!.Clone();
            different.Action = new(ActionType.Spell, 1);
            f.Source!.Components.Single(c => c.GetType().Name == rule.Component).OnCastFinished(caster, different);
            f.Native.Finish(f.Native.Actors[20], f.Native.Actors[20].Cast! with { ActionId = 1 });
            f.Compare();
            Check(!f.Native.Visible().Any(a => a.Cast.Rule == rule), "Silkie unknown Finish removes first matching grouped caster");
            f.Change(20, a => a with { Cast = null }); f.Frame(at++);
        }
    }

    private static void SilkiePuffs()
    {
        using var f = SilkieFixture();
        f.Actors.Add(Cll1Fixture.Actor(30, 0x39F0, f.Center + new Vector3(5, 0, 4)) with { Rotation = .7f });
        f.Frame(0);
        SilkieTimeline(f, 1, 30); // no cotton: clear rather than append
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1EB76E, f.Center) with { EventState = 7, Dead = true });
        f.Frame(2); SilkieTimeline(f, 3, 30); SilkieTimeline(f, 4, 30);
        f.Change(30, a => a with { Position = f.Center + new Vector3(-6.13f, 0, 9.71f), Rotation = -1.2f, Dead = true });
        f.Frame(5); f.Actors.RemoveAll(a => a.Id == 30); f.Frame(6);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "SilkenPuff") == 2, "Silkie destroyed puff references retained twice");
        f.Actors.Add(Cll1Fixture.Actor(30, 0x39F0, f.Center - Vector3.UnitX * 15)); f.Frame(7);
        SilkieTimeline(f, 8, 30, 1);
        f.Actors.RemoveAll(a => a.Id == 40); f.Frame(9); SilkieTimeline(f, 10, 30);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "SilkenPuff"), "Silkie last cotton removed clears all puffs");
    }

    private static void SilkieWater()
    {
        using var f = SilkieFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(30531, 1, target: 101) }); f.Frame(1);
        f.Change(101, a => a with { Position = f.Center + new Vector3(8.141f, 0, -9.171f) }); f.Frame(2);
        f.Effect(3, 30531);
        f.Change(20, a => a with { Cast = null }); f.Frame(4);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1E9230, f.Center) with { EventState = 7 }); f.Frame(5);
        f.Change(40, a => a with { EventState = 0 }); f.Frame(6);
        f.Change(40, a => a with { Position = f.Center + Vector3.UnitX * .17f, Dead = true }); f.Frame(7);
        f.Actors.RemoveAll(a => a.Id == 40); f.Frame(8);
    }

    private static void SilkieKnockbacks()
    {
        using var f = SilkieFixture();
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1E9230, f.Center + new Vector3(12, 0, 8)) with { EventState = 7, Dead = true });
        f.Frame(0);
        var at = 1d;
        foreach (var action in new uint[] { 30532, 30534 })
        {
            var waterId = f.Actors.First(a => a.Oid == 0x1E9230).Id;
            f.Change(20, a => a with { Cast = f.Spell(action, at, point: f.Center - Vector3.UnitX * 4) }); f.Frame(at++);
            f.Change(1, a => a with { Cast = f.Spell(action, at, point: f.Center + Vector3.UnitZ * 6) }); f.Frame(at++);
            f.Change(waterId, a => a with { Position = f.Center - Vector3.UnitX * 3 }); f.Frame(at++); // unclamped Asin NaN is ignored by the union
            f.Change(waterId, a => a with { Position = f.Center + new Vector3(-9, 0, 11), EventState = 7 }); f.Frame(at++);
            foreach (var p in new[] { f.Center, f.Center + Vector3.UnitX * 19, f.Center - Vector3.UnitZ * 7 })
            {
                f.Change(100, a => a with { Position = p }); f.Frame(at++);
            }
            f.Change(100, a => a with { Statuses = [new ReplayStatus(1209, 0, 100, START.AddSeconds(at + 50))] }); f.Frame(at++);
            f.Change(100, a => a with { Statuses = [] }); f.Frame(at++);
            f.Change(20, a => a with { Cast = null }); f.Frame(at++);
            f.Actors.RemoveAll(a => a.Id == waterId); f.Frame(at++);
            f.Actors.Add(Cll1Fixture.Actor(waterId + 1, 0x1E9230, f.Center + new Vector3(14, 0, -7))); f.Frame(at++);
            f.Change(1, a => a with { Cast = null }); f.Frame(at++);
        }
    }

    private static void SilkieEwers()
    {
        using var f = SilkieFixture(); f.Frame(0);
        f.Change(20, a => a with { Position = f.Center + new Vector3(2.171f, 0, -8.123f), Cast = f.Spell(30536, 1) }); f.Frame(1);
        f.Change(20, a => a with { Cast = null }); f.Frame(2);
        f.Tick(30); // no version change: source forecast remains cached
        var source = (Exaflare)f.Source!.Components.Single(c => c.GetType().Name == "EasternEwers");
        var at = 31d;
        f.Change(20, a => a with { Position = source.Lines[0].Next.ToVec3() + Vector3.UnitX * .2f }); f.Frame(at++);
        f.Effect(at++, 30537);
        Check(source.Lines[0].ExplosionsLeft == 14, "Silkie Ewer nonmatching effect preserves forecast");
        while (source.Lines.Count != 0)
        {
            var p = source.Lines[0].Next.ToVec3();
            f.Change(20, a => a with { Position = p }); f.Frame(at++);
            f.Effect(at++, 30537);
        }
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "EasternEwers"), "Silkie Ewers fourteen effects finish");
    }

    private static void SilkieTumbles()
    {
        using var f = SilkieFixture(); f.Frame(0);
        f.Change(20, a => a with { Position = f.Center, Rotation = .83f, Cast = f.Spell(30540, 1, point: f.Center) with { Rotation = -1.2f } });
        f.Frame(1); f.Effect(1.1, 30540); // effects do not advance this component
        f.Tick(30);
        var source = (Exaflare)f.Source!.Components.Single(c => c.GetType().Name == "PuffAndTumble");
        f.Change(20, a => a with { Cast = null }); f.Frame(31); // first Finish matches spell.Loc
        var at = 32d;
        while (source.Lines.Count != 0)
        {
            var p = source.Lines[0].Next.ToVec3();
            f.Change(20, a => a with { Position = f.Center, Cast = f.Spell(30656, at, point: p) });
            f.Frame(at++);
            f.Change(20, a => a with { Cast = null }); f.Frame(at++);
        }
    }

    private static void SilkieGeometry()
    {
        var center = SildihnSilkieCatalog.Definition.Center;
        foreach (var fixedDirection in new[] { false, true })
        {
            var displacement = new Vector3(0, 0, 35);
            var origin = center + new Vector3(3, 0, -2);
            var zone = new BozjaZone("", "", default, fixedDirection ? new SilkieWashTemplate(center, displacement)
                : new CompoundKnockbackTemplate(center, origin, 16, 19), center, 0);
            var shape = zone.Convert(center, 29.5f).Single();
            ShapeDistance source = fixedDirection ? new SDKnockbackInAABBSquareFixedDirection(new(center.X, center.Z), new(0, 35), 19)
                : new SDKnockbackInAABBSquareAwayFromOrigin(new(center.X, center.Z), new(origin.X, origin.Z), 16, 19);
            foreach (var p in new[] { origin, center, new Vector3(float.NaN, 0, center.Z), new Vector3(float.PositiveInfinity, 0, center.Z) })
                Check(zone.Distance(p.X, p.Z) == source.Distance(new(p.X, p.Z)), "Silkie square zero and nonfinite source inputs");
            for (var x = center.X - 29; x < center.X + 29; x += .731f)
                for (var z = center.Z - 29; z < center.Z + 29; z += .917f)
                {
                    Check(zone.Distance(x, z) == source.Distance(new(x, z)), "Silkie square raw predicate");
                    Check(shape.Contains(new(x, 0, z), 0) == source.Contains(new(x, z)), "Silkie square exact geometry");
                }
            Check(shape.GetContours().Count != 0, "Silkie complement contours retained above 65 percent coverage");
            for (var i = -18; i < 18; ++i)
            {
                var start = center + new Vector3(-29, 0, i);
                var end = center + new Vector3(29, 0, -i);
                var sampled = Enumerable.Range(0, 2001).Any(j =>
                {
                    var p = Vector3.Lerp(start, end, j / 2000f);
                    return source.Contains(new(p.X, p.Z));
                });
                Check(shape.IntersectsSegment(start, end, 0) == sampled, "Silkie square analytic segment");
            }
        }
    }
}
