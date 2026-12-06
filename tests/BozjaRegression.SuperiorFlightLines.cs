using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Spatial.SafeZone;

internal static partial class BozjaRegression
{
    private static void RunSuperiorFlightLines(Action<string, Action> run)
    {
        run("SuperiorFlight line source exact dynamic hints AI masks sole retarget multiple no FIFO dead target", SuperiorFlightLineOracle);
        run("SuperiorFlight line source original same ID generations self source display versus navigation direction", SuperiorFlightLineGenerations);
        run("SuperiorFlight line exact complement overlaps duplicate lines epsilon bidirectional segments", SuperiorFlightLineComplement);
    }

    private static LineStack SuperiorFlightLineSource(CastrumFixture f)
        => (LineStack)Activator.CreateInstance(typeof(BossModule).Assembly
            .GetType("BossMod.Shadowbringers.Alliance.A22SuperiorFlightUnits.ManeuverHighPoweredLaser", true)!,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [f.Source!], null)!;

    private static BozjaRule SuperiorFlightLineRule()
        => new("ManeuverHighPoweredLaser", [20406, 20405], BozjaRuleKind.SeekerLine, RayRectangleTemplate.Symmetric(14, 80));

    private static void SuperiorFlightLineEvent(CastrumFixture f, LineStack source, SuperiorFlightLines native,
        double at, uint action, ulong casterId, ulong target)
    {
        f.Frame(at, compare: false);
        source.OnEventCast(f.Session.World.Actors.Find(casterId)!, new(new(ActionType.Spell, action), target, 0, 0, default, 0, 0, default));
        native.Effect(action, f.Native.Actors[casterId], target, f.Native.Actors.GetValueOrDefault(target), START.AddSeconds(at));
        CompareSuperiorFlightLines(f, source, native);
    }

    private static void CompareSuperiorFlightLines(CastrumFixture f, LineStack source, SuperiorFlightLines native)
    {
        Check(source.CurrentBaits.Count == native.Lines.Count && source.NumCasts == native.NumCasts,
            "SuperiorFlight line original list counter");
        for (var i = 0; i < native.Lines.Count; ++i)
        {
            var expected = source.CurrentBaits[i]; var actual = native.Lines[i];
            var view = SuperiorFlightLines.View(actual);
            Check(expected.Source.InstanceID == actual.Source.Actor.Id && expected.Target.InstanceID == actual.Target!.Actor.Id
                && expected.Activation == actual.Activation && expected.Rotation.Rad == view.Rotation
                && source.BaitOrigin(ref expected).ToVec3() == view.Origin,
                "SuperiorFlight line original source target current position exact direction and clock");
            Check(expected.Shape is AOEShapeRect { LengthFront: 80, HalfWidth: 7, LengthBack: 0 }
                && actual.Shape is RayRectangleTemplate { Length: 80, MinLocalX: -7, MaxLocalX: 7 },
                "SuperiorFlight line exact fourteen width not Seeker eight");
        }
        var hints = new BossComponent.TextHints();
        source.AddHints(0, f.Viewer, hints);
        Check(hints.Select(h => (h.Item1, h.Item2)).SequenceEqual(native.Hints(f.NativeViewer).Select(h => (h.Text, h.Risky))),
            "SuperiorFlight line text IDs versus raw navigation references");
        var ai = new AIHints(); source.AddAIHints(0, f.Viewer, default, ai);
        var members = f.Party.Select(p => f.Native.Actors.GetValueOrDefault(p.EntityId)).OfType<BozjaActor>();
        var zones = native.Navigation(f.NativeViewer, members).ToArray();
        Check(ai.ForbiddenZones.Count == zones.Length, "SuperiorFlight line ordered navigation count");
        for (var i = 0; i < zones.Length; ++i)
        {
            Check(ai.ForbiddenZones[i].Item2 == zones[i].Activation, "SuperiorFlight line first active activation");
            for (var x = f.Center.X - 90; x < f.Center.X + 90; x += 3.713f)
                for (var z = f.Center.Z - 90; z < f.Center.Z + 90; z += 4.791f)
                    Check(ai.ForbiddenZones[i].Item1.Distance(new(x, z)) == zones[i].Distance(x, z),
                        "SuperiorFlight line raw signed distance per ordered zone");
        }
        var damage = native.Damage();
        Check(ai.PredictedDamage.Count == (damage == null ? 0 : 1), "SuperiorFlight line Shared count");
        if (damage != null)
            Check(ai.PredictedDamage[0].Players.Raw == damage.Mask && ai.PredictedDamage[0].Activation == damage.Activation
                && ai.PredictedDamage[0].Type == AIHints.PredictedDamageType.Shared,
                "SuperiorFlight line all64 Shared earliest clock without invented min max count logic");
    }

    private static void SuperiorFlightLineOracle()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center)); f.Frame(0, compare: false);
        var source = SuperiorFlightLineSource(f); var native = new SuperiorFlightLines(SuperiorFlightLineRule());
        void Event(double at, uint action, ulong caster, ulong target) => SuperiorFlightLineEvent(f, source, native, at, action, caster, target);
        Event(0, 20406, 20, 999);
        Event(1, 20406, 20, 100); Event(1.2, 20406, 21, 101);
        Event(2, 20405, 20, 999);
        Check(native.Lines.Count == 2, "SuperiorFlight multiple unresolved resolve target does not pop first");
        f.Change(100, a => a with { Dead = true }); f.Frame(3, compare: false);
        CompareSuperiorFlightLines(f, source, native);
        Check(native.Active().Length == 2, "SuperiorFlight AllowDeadTargets retains dead line target");
        f.Change(20, a => a with { Dead = true }); f.Frame(4, compare: false);
        CompareSuperiorFlightLines(f, source, native);
        Check(native.Active().Length == 1 && native.Lines.Count == 2, "SuperiorFlight dead source hides without deleting line");
        f.Change(20, a => a with { Dead = false }); f.Change(100, a => a with { Dead = false }); f.Frame(5, compare: false);
        Event(6, 20405, 20, 101);
        Event(7, 20405, 21, 102);
        Check(native.Lines.Count == 0 && native.NumCasts == 2, "SuperiorFlight sole resolve target fallback replaces then consumes one");
        Event(8, 20406, 20, 100);
        source.OnCastFinished(f.Session.World.Actors.Find(20)!, new ActorCastInfo { Action = new(ActionType.Spell, 20405) });
        f.Frame(1000, compare: false); CompareSuperiorFlightLines(f, source, native);
        Check(native.Lines.Count == 1, "SuperiorFlight ordinary Finish and elapsed prediction do not consume marker line");
        native.Clear(); Check(native.Lines.Count == 0 && native.NumCasts == 0, "SuperiorFlight line new lifecycle clears semantic state");
    }

    private static void SuperiorFlightLineGenerations()
    {
        using var f = AegisOracleFixture(); f.Frame(0, compare: false);
        var source = SuperiorFlightLineSource(f); var native = new SuperiorFlightLines(SuperiorFlightLineRule());
        SuperiorFlightLineEvent(f, source, native, 0, 20406, 20, 100);
        var original = f.NativeViewer;
        f.Actors.RemoveAll(a => a.Id == 100); f.Frame(1, compare: false);
        f.Actors.Add(Cll1Fixture.Actor(100, 0, f.Center + System.Numerics.Vector3.UnitZ * 20) with { Kind = 1, SubKind = 4 });
        f.Frame(2, compare: false);
        CompareSuperiorFlightLines(f, source, native);
        Check(original.Destroyed && ReferenceEquals(native.Lines.Single().Target, original), "SuperiorFlight replacement viewer ID gets text ownership but not old target reference");
        SuperiorFlightLineEvent(f, source, native, 3, 20405, 20, 100);
        f.Change(20, a => a with { Rotation = .7f }); f.Frame(4, compare: false);
        SuperiorFlightLineEvent(f, source, native, 4, 20406, 20, 20);
        Check(SuperiorFlightLines.View(native.Lines.Single()).Rotation == .7f
            && SuperiorFlightLines.View(native.Lines.Single(), navigation: true).Rotation == 0,
            "SuperiorFlight source equals target draw uses actor facing while AI computes zero delta direction");
    }

    private static void SuperiorFlightLineComplement()
    {
        using var f = AegisOracleFixture(); f.Frame(0, compare: false);
        var rule = SuperiorFlightLineRule();
        var first = new BozjaCast(1, rule, f.Native.Actors[20], default, 0, START);
        var second = first with { Generation = 2, Origin = new(10, 0, 0) };
        foreach (var lines in new[] { new[] { first }, new[] { first, second }, new[] { first, first } })
        {
            var raw = new BozjaSeekerStackTemplate(lines);
            var geometry = new SuperiorFlightLineGeometry(raw, new(0, 0, 40), 100);
            for (var x = -15f; x <= 25; x += .773f)
                for (var z = -5f; z <= 85; z += 1.237f)
                    Check(geometry.Contains(new(x, 0, z), 0) == (raw.Distance(x, z) <= 0), "SuperiorFlight converted forbidden complement follows raw SDF");
            Check(geometry.GetContours().Count > 0, "SuperiorFlight complement has real contours");
        }
        var overlap = new SuperiorFlightLineGeometry(new([first, second]), new(0, 0, 40), 100);
        var left = new System.Numerics.Vector3(0, 0, 40);
        var right = new System.Numerics.Vector3(10, 0, 40);
        Check(!overlap.Contains(left) && !overlap.Contains(right) && overlap.Contains(new(5, 0, 40)),
            "SuperiorFlight one line safe each side intersection dangerous");
        Check(overlap.IntersectsSegment(left, right) && overlap.IntersectsSegment(right, left), "SuperiorFlight crossing overlap cannot tunnel in either direction");
        var duplicate = new SuperiorFlightLineGeometry(new([first, first]), new(0, 0, 40), 100);
        Check(duplicate.Contains(left) && duplicate.IntersectsSegment(left, left), "SuperiorFlight duplicate lines have no invented safe hole");
        const float EPS = .001f;
        Check(overlap.Contains(new(3 + EPS / 2, 0, 40), EPS)
            && overlap.IntersectsSegment(new(3 - 2 * EPS, 0, 30), new(3 + EPS / 2, 0, 50), EPS),
            "SuperiorFlight overlap epsilon boundary remains forbidden");
    }
}
