using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using SwordModule = BossMod.Dawntrail.Foray.ForkedTowerMagic.Normal.FTMN2SwordDancer.SwordDancer;

internal static partial class BozjaRegression
{
    private static void RunForkedNormalSword(Action<string, Action> run)
    {
        run("ForkedNormalSword source SwordDance markers FIFO hidden fourth and fallback", ForkedNormalSwordDance);
        run("ForkedNormalSword source ThrownSwords dynamic display and full navigation", ForkedNormalSwordThrown);
        run("ForkedNormalSword source Cycloswords model snapshots and actual initial Risky", ForkedNormalSwordCycles);
        run("ForkedNormalSword source Turn eight arcs arrival strict timeout and replacement", ForkedNormalSwordTurn);
        run("ForkedNormalSword source state IDs and delayed ordinary activation", ForkedNormalSwordStates);
        run("ForkedNormalSword integrated constructor before Pull phase rebuild and snapshots", ForkedNormalSwordLifecycle);
        run("ForkedNormalSword integrated spear actual Effect order independent goal and danger", ForkedNormalSwordSpear);
        run("ForkedNormalSword source projected movement circle ray edges", ForkedNormalSwordMarkers);
        run("ForkedNormalSword integrated pending constructor completed cast history", ForkedNormalSwordPending);
        run("ForkedNormalSword integrated repending constructor completed cast history", ForkedNormalSwordRepending);
        run("ForkedNormalSword integrated SpinRing unmatched Finish and threshold sort", ForkedNormalSwordGrouped);
    }

    private static GenericAOEs ForkedSwordComponent(BossModule module, string name)
        => (GenericAOEs)Activator.CreateInstance(typeof(BossModule).Assembly.GetType(
            "BossMod.Dawntrail.Foray.ForkedTowerMagic.Normal.FTMN2SwordDancer." + name, true)!,
            BYREGOT_FLAGS, null, [module], null)!;

    private static void ForkedSwordNavigation(GenericAOEs source, IEnumerable<SuperiorFlightAoe> actual, CastrumFixture f)
    {
        var hints = new AIHints();
        source.AddAIHints(0, f.Viewer, default, hints);
        var native = actual.ToArray();
        Check(hints.ForbiddenZones.Count == native.Length, "ForkedNormalSword separate navigation count");
        for (var i = 0; i < native.Length; ++i)
        {
            var n = native[i];
            var zone = new BozjaZone("", "", n.Activation, n.Shape, n.Origin, n.Rotation);
            Check(hints.ForbiddenZones[i].Item2 == n.Activation, "ForkedNormalSword navigation activation");
            for (var x = -35f; x < 35; x += 1.371f)
                for (var z = -35f; z < 35; z += 1.713f)
                {
                    var p = n.Origin + new Vector3(x, 0, z);
                    var expected = hints.ForbiddenZones[i].Item1.Distance(new(p.X, p.Z));
                    Check(MathF.Abs(expected - zone.Distance(p.X, p.Z)) < .0001f,
                        "ForkedNormalSword raw navigation source SDF");
                }
        }
    }

    private static ActorCastInfo ForkedSwordSpell(uint action, Vector3 location, float rotation = .47f)
        => new() { Action = new(ActionType.Spell, action), TotalTime = 3,
            Location = location, Rotation = new(rotation) };

    private static void ForkedNormalSwordDance()
    {
        using var f = AegisOracleFixture();
        for (var i = 0; i < 4; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x1EC033, new(600 + i * 2, 0, 704 + i))
                with { Rotation = .37f * i });
        f.Frame(0);
        using var module = new SwordModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = ForkedSwordComponent(module, "SwordDance");
        var native = new ForkedSwordDance();
        var center = module.Center.ToVec3();
        var caster = f.Session.World.Actors.Find(20)!;
        void Compare()
        {
            source.Update();
            native.Update(center);
            CompareHeavyFlightAoes(source, native.Displayed, f);
            ForkedSwordNavigation(source, native.Navigation, f);
            var hints = new AIHints();
            source.AddAIHints(0, f.Viewer, default, hints);
            Check(hints.GoalZones.Count == (native.FirstActive ? 1 : 0), "ForkedNormalSword first guide lifecycle");
        }
        void Start(uint action)
        {
            var spell = ForkedSwordSpell(action, caster.Position.ToVec3());
            source.OnCastStarted(caster, spell);
            native.Start(action, caster.Position.ToVec3(), spell.Rotation.Rad, START.AddSeconds(3.3f));
            Compare();
        }
        void Finish()
        {
            source.OnCastFinished(caster, ForkedSwordSpell(49614, default));
            native.Finish(49614);
            Compare();
        }
        Start(49609);
        for (var i = 0; i < 3; ++i)
        {
            var marker = f.Session.World.Actors.Find((ulong)(30 + i))!;
            source.OnActorEAnim(marker, 0x00010002);
            native.Animation(marker.InstanceID, marker.OID, marker.Position.ToVec3(), marker.Rotation.Rad, 0x00010002, START, center);
            Compare();
        }
        Start(49609); // Partial marker collection deliberately survives a new cast.
        var fourth = f.Session.World.Actors.Find(33)!;
        source.OnActorEAnim(fourth, 0x00010002);
        native.Animation(33, fourth.OID, fourth.Position.ToVec3(), fourth.Rotation.Rad, 0x00010002, START, center);
        Compare();
        Check(native.Displayed.Count == 3 && native.Navigation.Count == 3, "ForkedNormalSword first three marker slashes");
        Start(49614); // Marker mode suppresses dynamic duplication.
        for (var i = 0; i < 5; ++i) Finish();
        Start(49609);
        for (var i = 0; i < 4; ++i) Start(49614);
        Check(native.Displayed.Count == 4 && native.Navigation.Count == 5,
            "ForkedNormalSword fallback first plus three displayed but all four navigation");
        for (var i = 0; i < 5; ++i) Finish();
    }

    private static void ForkedNormalSwordThrown()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new SwordModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = ForkedSwordComponent(module, "ThrownSwords");
        var native = new ForkedThrownSwords();
        var caster = f.Session.World.Actors.Find(20)!;
        foreach (var action in new uint[] { 50525, 50526, 50525 })
        {
            var loc = caster.Position.ToVec3() + new Vector3(action == 50525 ? 11.5f : -21.5f, 0, 0);
            var spell = ForkedSwordSpell(action, loc);
            source.OnCastStarted(caster, spell);
            native.Start(caster.InstanceID, action, caster.Position.ToVec3(), loc, START.AddSeconds(3.3f));
            CompareHeavyFlightAoes(source, native.Displayed.ToArray(), f);
            ForkedSwordNavigation(source, native.Navigation, f);
        }
        source.OnCastFinished(caster, ForkedSwordSpell(50526, default));
        native.Finish(caster.InstanceID, 50526);
        CompareHeavyFlightAoes(source, native.Displayed.ToArray(), f);
    }

    private static void ForkedNormalSwordCycles()
    {
        using var f = AegisOracleFixture();
        foreach (var model in new byte[] { 4, 5, 7, 31, 33 })
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + model), 0x4D79, new(600 + model, 0, 704))
                with { ModelState = model });
        f.Frame(0);
        using var module = new SwordModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = ForkedSwordComponent(module, "CycloswordsPreview");
        var native = new ForkedCycloswords();
        var caster = f.Session.World.Actors.Find(20)!;
        var spell = ForkedSwordSpell(49586, default);
        source.OnCastStarted(caster, spell);
        native.Start(caster.InstanceID, 49586, f.Actors.Where(a => a.Oid == 0x4D79)
            .Select(a => (a.Id, a.Position, a.ModelState)));
        CompareHeavyFlightAoes(source, native.Displayed.ToArray(), f);
        Check(native.Displayed.All(a => a.Risky), "ForkedNormalSword source initial Risky differs from comments");
        source.OnCastFinished(caster, spell); native.Finish(caster.InstanceID, 49586);
        CompareHeavyFlightAoes(source, native.Displayed.ToArray(), f);
        foreach (var (actor, action) in new[] { (34UL, 49589u), (35UL, 49590u), (37UL, 49592u), (61UL, 49593u) })
        {
            var sword = f.Session.World.Actors.Find(actor)!;
            source.OnCastStarted(sword, ForkedSwordSpell(action, default)); native.Start(actor, action, []);
            source.OnCastFinished(sword, ForkedSwordSpell(action, default)); native.Finish(actor, action);
            CompareHeavyFlightAoes(source, native.Displayed.ToArray(), f);
        }
    }

    private static void ForkedNormalSwordTurn()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4D77, new(600, 0, 725.5f)));
        f.Frame(0);
        using var module = new SwordModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = ForkedSwordComponent(module, "Turn");
        var native = new ForkedSwordTurn();
        var sword = f.Session.World.Actors.Find(30)!;
        var loc = new Vector3(621.5f, 0, 704);
        (ulong, Vector3, bool)[] Swords() => [(30, sword.Position.ToVec3(), sword.IsDeadOrDestroyed)];
        foreach (var action in new uint[] { 49563,49565,49566,49568,49569,49571,49572,49574 })
        {
            var spell = ForkedSwordSpell(action, loc);
            source.OnCastStarted(sword, spell);
            native.Start(30, action, sword.Position.ToVec3(), loc, START.AddSeconds(3.3f), module.Center.ToVec3());
            CompareHeavyFlightAoes(source, native.Displayed.ToArray(), f);
            source.OnCastFinished(sword, spell); native.Resolve(30, action, START, Swords());
            CompareHeavyFlightAoes(source, native.Displayed.ToArray(), f);
        }
        f.Frame(6.3, compare: false);
        source.Update(); native.Update(START.AddSeconds(6.3), Swords());
        CompareHeavyFlightAoes(source, native.Displayed.ToArray(), f);
        Check(native.Displayed.Count() == 1, "ForkedNormalSword strict timeout preserves exactly CastEnd+3");
        f.Frame(6.301, compare: false);
        source.Update(); native.Update(START.AddSeconds(6.301), Swords());
        CompareHeavyFlightAoes(source, native.Displayed.ToArray(), f);
        Check(!native.Displayed.Any(), "ForkedNormalSword strict timeout after CastEnd+3");
        f.Frame(7, compare: false);
        var again = ForkedSwordSpell(49563, loc);
        source.OnCastStarted(sword, again);
        native.Start(30, 49563, sword.Position.ToVec3(), loc, START.AddSeconds(7).AddSeconds(3.3f), module.Center.ToVec3());
        foreach (var action in new uint[] { 999, 49563, 49563 })
        {
            source.OnEventCast(sword, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
            native.Effect(30, action, START.AddSeconds(7), Swords());
            Check(source.NumCasts == native.NumCasts, "ForkedNormalSword Turn counts matching effects only including duplicates");
        }
        f.Change(30, a => a with { Position = loc + Vector3.UnitX, Dead = true });
        f.Frame(7.1, compare: false);
        source.Update(); native.Update(START.AddSeconds(7.1), Swords());
        CompareHeavyFlightAoes(source, native.Displayed.ToArray(), f);
        Check(native.Displayed.Count() == 1, "ForkedNormalSword dead sword does not count as arrival");
        f.Change(30, a => a with { Dead = false });
        f.Frame(7.2, compare: false);
        source.Update(); native.Update(START.AddSeconds(7.2), Swords());
        CompareHeavyFlightAoes(source, native.Displayed.ToArray(), f);
        Check(!native.Displayed.Any(), "ForkedNormalSword living sword at exactly one yalm resolves");
    }

    private static void ForkedNormalSwordStates()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new SwordModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var p1 = module.StateMachine.Phases[1].InitialState;
        var ids = new HashSet<uint>();
        void Visit(StateMachine.State state)
        {
            if (!ids.Add(state.ID)) return;
            foreach (var next in state.NextStates ?? []) Visit(next);
        }
        Visit(p1);
        Check(ids.Max() == 0x111 && !ids.Any(id => id > 0x260),
            "ForkedNormalSword actual p1 IDs make source p2 transition unreachable");
        Check(module.Components.Select(c => c.GetType().Name).SequenceEqual(new[] { "CycloswordsPreview", "ThrownSwords" }),
            "ForkedNormalSword only Keep components exist before Pull");
    }

    private static CastrumFixture ForkedNormalSwordFixture(bool combat = true)
    {
        var fixture = new CastrumFixture(combat, alliance: ForkedNormalSwordCatalog.Definition) { ContentFinderOverride = 1093 };
        for (var i = 0; i < 8; ++i) fixture.Change((ulong)(100 + i), a => a with { HitboxRadius = .5f });
        return fixture;
    }

    private static void ForkedNormalSwordLifecycle()
    {
        using var f = ForkedNormalSwordFixture(false);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4D79, f.Center + Vector3.UnitX * 11.5f) with { ModelState = 5 });
        f.Change(20, a => a with { Cast = f.Spell(50525, point: f.Center + Vector3.UnitZ * 11.5f) });
        f.Frame(0);
        Check(f.Native.Visible(f.NativeViewer).Count() == 1 && !f.Native.Active,
            "ForkedNormalSword constructor cold thrown output before Pull");
        f.Change(20, a => a with { Cast = f.Spell(49586, .2) });
        f.Frame(.2);
        f.Change(1, a => a with { InCombat = true, Cast = f.Spell(49617, .5) });
        f.Frame(.5);
        Check(f.Native.ActiveRules.Count() == 13, "ForkedNormalSword p0 ordinary components on first CastEnd enter");
        f.Change(20, a => a with { Cast = f.Spell(49563, 1, point: f.Center + Vector3.UnitZ * 20) });
        f.Frame(1);
        f.Change(1, a => a with { Cast = null });
        f.Frame(1.2);
        Check(f.Native.ActiveRules.Count() == 2 && f.Native.Visible(f.NativeViewer).Any(),
            "ForkedNormalSword p0 exit resets ordinary but retains both Keep lists");
        f.Change(1, a => a with { Cast = f.Spell(49559, 1.5) });
        f.Frame(1.5);
        Check(f.Native.ActiveRules.Count() == 13, "ForkedNormalSword p1 actual cast rebuilds eleven components");
        foreach (var action in new uint[] { 49585,49589,49590,49592,49593,49595,49616 })
        {
            var at = (f.Native.Now - START).TotalSeconds + .2;
            f.Change(20, a => a with { Cast = f.Spell(action, at, point: f.Center + Vector3.UnitZ * 3) });
            f.Frame(at);
        }
        f.Change(1, a => a with { Dead = true });
        f.Frame(4);
        Check(f.Native.Completed && !f.Native.Visible(f.NativeViewer).Any(), "ForkedNormalSword actual death completion");
    }

    private static void ForkedNormalSwordSpear()
    {
        using var f = ForkedNormalSwordFixture();
        f.Change(1, a => a with { Cast = f.Spell(49617) });
        f.Frame(0);
        var positions = new[] { f.Center + Vector3.UnitZ * 18, f.Center - Vector3.UnitX * 18,
            f.Center - Vector3.UnitZ * 18, f.Center + Vector3.UnitX * 18 };
        for (var i = 0; i < positions.Length; ++i)
        {
            var action = i == 0 ? 49596u : 49597u;
            var position = positions[i];
            f.Frame(.1 + i * .1, packet: new MasterPlayer.MechanicRuntime.MechanicEventActionEffect(
                1, 1, action, 0, 0, position, 0, 0, 0, []),
                native: () => f.Region.Effect(1, action, position: position));
            ForkedNormalSwordGoals(f);
        }
        f.Change(20, a => a with { Position = positions[0], Cast = f.Spell(49599, 1) });
        f.Frame(1);
        ForkedNormalSwordGoals(f);
        for (var i = 0; i < 4; ++i)
        {
            var at = 1.5 + i;
            f.Change(20, a => a with { Cast = null });
            f.Frame(at);
            ForkedNormalSwordGoals(f);
            if (i == 3) break;
            f.Change(20, a => a with { Position = positions[i + 1], Cast = f.Spell(49599, at + .2) });
            f.Frame(at + .2);
            ForkedNormalSwordGoals(f);
        }
    }

    private static void ForkedNormalSwordGoals(CastrumFixture f)
    {
        var ai = new AIHints();
        foreach (var component in f.Source!.Components) component.AddAIHints(0, f.Viewer, default, ai);
        foreach (var forbidden in f.Native.Navigation(f.NativeViewer).Where(z => z.Join != null && !z.Goal))
        {
            var converted = f.Native.ConvertNavigation(forbidden, f.Center, 23.7f).ToArray();
            Check(converted.Length == 1, "ForkedNormalSword exact circle-exterior host conversion");
            foreach (var delta in new[] { Vector3.Zero, Vector3.UnitX * 5.9f, Vector3.UnitX * 6.1f })
            {
                var point = forbidden.Origin + delta;
                if (!f.Native.Arena.Contains(point, 0)) continue;
                Check(converted[0].Contains(point, 0) == (forbidden.Distance(point.X, point.Z) <= 0),
                    "ForkedNormalSword host converted forbidden circle agrees with raw source distance");
            }
        }
        var zone = f.Native.Navigation(f.NativeViewer).Single(z => z.Goal);
        var shape = (MasterPlayer.Spatial.Geometry.IGoalPriorityGeometry)zone.Shape!.Resolve(default, 0, null);
        for (var x = f.Center.X - 24; x < f.Center.X + 24; x += 1.317f)
            for (var z = f.Center.Z - 24; z < f.Center.Z + 24; z += 1.731f)
                Check(MathF.Abs(ai.GoalZones.Sum(g => g(new(x, z))) - shape.PriorityAt(new(x, 0, z))) < .00001f,
                    "ForkedNormalSword weighted goals exact additive source score");
    }

    private static void ForkedNormalSwordMarkers()
    {
        using var f = ForkedNormalSwordFixture(false);
        f.Frame(0);
        foreach (var offset in new[] { Vector3.Zero, new Vector3(23.7f, 0, 0), new Vector3(-30, 0, 0), new Vector3(3, 0, 7) })
            foreach (var delta in new[] { Vector3.Zero, new Vector3(24, 0, 0), new Vector3(0, 0, -24), new Vector3(21, 0, 9) })
            {
                var from = f.Center + offset;
                var to = from + delta;
                Vector3? expected = null;
                if (f.Source!.Arena.InBounds(new(to.X, to.Z))) expected = to;
                else if (delta != default)
                {
                    var direction = new WDir(delta.X, delta.Z).Normalized();
                    var distance = f.Source.Arena.IntersectRayBounds(new(from.X, from.Z), direction);
                    if (distance <= new WDir(delta.X, delta.Z).Length())
                        expected = from + distance * new Vector3(direction.X, 0, direction.Z);
                }
                Check(expected == f.Native.ForkedSwordProjectedMarker(from, to),
                    "ForkedNormalSword source ray-projected circle marker");
            }
    }

    private static void ForkedNormalSwordPending()
    {
        using var f = ForkedNormalSwordFixture(false);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 1000 });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4D79, f.Center + Vector3.UnitX * 11.5f) with { ModelState = 7 });
        f.Frame(0);
        Check(f.Native.Primary == null && f.Native.ForkedSwordConstructions.Count == 1,
            "ForkedNormalSword constructs Keep components while module pending out of range");
        f.Change(20, a => a with { Cast = f.Spell(49586, .1) });
        f.Frame(.1);
        f.Change(20, a => a with { Cast = null });
        f.Frame(.2);
        f.Change(30, a => a with { Position = f.Center - Vector3.UnitX * 20, ModelState = 33 });
        f.Frame(.3);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 10 });
        f.Frame(1);
        var source = f.Source!.Components.OfType<GenericAOEs>().Single(c => c.GetType().Name == "CycloswordsPreview");
        var actual = f.Native.Visible(f.NativeViewer).Single(a => a.Cast.Rule.Component == "CycloswordsPreview");
        var expected = source.ActiveAOEs(0, f.Viewer).ToArray().Single();
        Check(expected.Origin.ToVec3() == actual.Cast.Origin && expected.Risky == actual.Risky
            && actual.Cast.Origin == f.Center + Vector3.UnitX * 11.5f,
            "ForkedNormalSword loads pending completed-cast history with original shape position");
    }

    private static void ForkedNormalSwordRepending()
    {
        using var f = ForkedNormalSwordFixture(false);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4D79, f.Center + Vector3.UnitX * 11.5f) with { ModelState = 7 });
        f.Frame(0);
        Check(f.Native.Primary != null, "ForkedNormalSword loaded before range unload");
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 1000 });
        f.Frame(.1);
        Check(f.Native.Primary == null && f.Native.ForkedSwordConstructions.Count == 1,
            "ForkedNormalSword range unload immediately reconstructs pending Keep components");
        f.Change(20, a => a with { Cast = f.Spell(49586, .2) });
        f.Frame(.2);
        f.Change(20, a => a with { Cast = null });
        f.Frame(.3);
        f.Change(30, a => a with { Position = f.Center - Vector3.UnitX * 20, ModelState = 33 });
        f.Frame(.4);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 10 });
        f.Frame(1);
        var source = f.Source!.Components.OfType<GenericAOEs>().Single(c => c.GetType().Name == "CycloswordsPreview");
        var actual = f.Native.Visible(f.NativeViewer).Single(a => a.Cast.Rule.Component == "CycloswordsPreview");
        var expected = source.ActiveAOEs(0, f.Viewer).ToArray().Single();
        Check(expected.Origin.ToVec3() == actual.Cast.Origin && expected.Risky == actual.Risky
            && actual.Cast.Origin == f.Center + Vector3.UnitX * 11.5f,
            "ForkedNormalSword repending preserves completed-cast snapshot before reload");
    }

    private static void ForkedNormalSwordGrouped()
    {
        using var f = ForkedNormalSwordFixture();
        f.Change(1, a => a with { Cast = f.Spell(49617) });
        f.Frame(0);
        var source = f.Source!.Components.OfType<GenericAOEs>().Single(c => c.GetType().Name == "SpinRing");
        var caster = f.Session.World.Actors.Find(20)!;
        var nativeCaster = f.Native.Actors[20];
        for (var i = 0; i < 100; ++i)
        {
            var duration = 3 + i % 7;
            var spell = ForkedSwordSpell(49589, f.Center + Vector3.UnitX * i);
            spell.TotalTime = duration;
            source.OnCastStarted(caster, spell);
            nativeCaster.Cast = nativeCaster.RawCast = f.Spell(49589, total: duration, point: spell.Location);
            nativeCaster.RawElapsed = 0;
            f.Native.ForkedSwordStart(nativeCaster);
        }
        f.Compare();
        source.OnCastFinished(caster, ForkedSwordSpell(999, default));
        f.Native.Finish(nativeCaster, f.Spell(999));
        f.Compare();
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "SpinRing") == 99,
            "ForkedNormalSword grouped arbitrary Finish removes first caster even unmatched AID");
    }
}
