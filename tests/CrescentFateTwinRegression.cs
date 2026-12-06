using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.Fates;
using MasterPlayer.Spatial.SafeZone;
using static BossMod.Components.GenericAOEs;

internal static partial class CrescentFateVariantRegression
{
    private static void RunTwinFates(Action<string, Action> run)
    {
        run("Crescent TwinFates ordinary components source parameters and four cone limit hot cold", TwinStandard);
        run("Crescent TwinFates four two stage concentric source matching cached query and no timeout", TwinConcentric);
        run("Crescent TwinFates GoldenGuardian FIFO inverted gaze source eyes forbidden directions", TwinGaze);
        run("Crescent TwinFates RoughWaters tentacle sticky FIFO dynamic primary navigation only goal", TwinTentacles);
        run("Crescent TwinFates RoughWaters Tideline fixed positions nine stage sticky hidden queues", TwinTideline);
    }

    private static void TwinStandard()
    {
        foreach (var name in new[] { "GoldenGuardian", "RoughWaters" })
            foreach (var rule in CrescentFateCatalog.Definitions.Single(d => d.Name == name).Rules
                .Where(r => r.Kind is CrescentFateRuleKind.Aoe or CrescentFateRuleKind.Raidwide))
                foreach (var cold in new[] { false, true })
                {
                    using var f = new Fixture(name, !cold);
                    f.Cast(rule.Actions[0]);
                    if (cold) f.Activate();
                    f.Compare("standard first");
                    Check(f.Model.Definition.Rules.Select(r => r.Component).SequenceEqual(
                        f.Module.Components.Select(c => c.GetType().Name)), "Twin FATE source activation order");
                    f.Cast(rule.Actions[0], 3, 4);
                    f.Compare("standard second");
                    f.Effect(rule.Actions[0]); f.Compare("effect retains ordinary");
                    f.End(); f.Advance(20); f.Compare("no timeout");
                    f.End(3); f.Compare("ordinary Finish");
                }
        using var cones = new Fixture("GoldenGuardian");
        for (ulong id = 10; id < 16; ++id)
        {
            cones.Add(cones.Value(2) with { Id = id });
            cones.Cast(41803, id);
            cones.Compare("cone " + id);
        }
        Check(cones.Native("FlamingEpigraph").Length == 4
            && cones.Native("FlamingEpigraph").Count(c => c.Danger) == 2, "Guardian max4 danger2");
        for (ulong id = 10; id < 16; ++id) { cones.End(id); cones.Compare("cone promotion " + id); }
    }

    private static void TwinConcentric()
    {
        foreach (var name in new[] { "GoldenGuardian", "RoughWaters" })
            foreach (var rule in CrescentFateCatalog.Definitions.Single(d => d.Name == name).Rules
                .Where(r => r.Kind == CrescentFateRuleKind.TwoConcentric))
                foreach (var cold in new[] { false, true })
                {
                    using var f = new Fixture(name, !cold);
                    f.Cast(rule.Actions[0]);
                    if (cold) f.Activate();
                    f.Cast(rule.Actions[0], 3);
                    f.Compare("two overlapping original sequences");
                    var origin = f.Value(2).Cast!.Location;
                    f.FinishAs(rule.Actions[1], 1, origin); f.Update(); f.Compare("wrong order");
                    f.FinishAs(rule.Actions[0], 1, origin + new Vector3(1.001f, 0, 0));
                    f.Update(); f.Compare("outside epsilon");
                    var before = f.Native(rule.Component);
                    f.FinishAs(rule.Actions[0], 1, origin + new Vector3(1, 0, 1));
                    Check(f.Native(rule.Component).SequenceEqual(before), "Twin cache changed without Update");
                    f.Update(); f.Compare("first per-axis inclusive matched");
                    Check(f.Native(rule.Component)[0].Activation == f.Now.AddSeconds(2d), "Twin next now+2");
                    f.Advance(30); f.Compare("no timeout");
                    f.FinishAs(rule.Actions[1], 1, origin); f.Update(); f.Compare("one sequence removed");
                    f.End(); f.End(3); f.Compare("real Finish only advances matching order");
                }
    }

    private static void TwinEyeCompare(Fixture f, string label)
    {
        var component = (GenericGaze)f.Module.Components.Single(c => c.GetType().Name == "ErosiveEye");
        var expected = component.ActiveEyes(0, f.Actor(100)).ToArray();
        var actual = f.Model.VisibleGazes();
        Check(expected.Length == actual.Length, label + " active FIFO eye count");
        for (var i = 0; i < actual.Length; ++i)
        {
            var e = expected[i]; var a = actual[i];
            Check(e.Position.X == a.Origin.X && e.Position.Z == a.Origin.Z
                && e.Activation == a.Activation && e.Inverted == a.InvertedGaze
                && e.Range == a.Rule.GazeRange, label + " eye fields");
        }
        foreach (var position in new[] { new Vector3(100, 0, 100), new Vector3(103.125f, 0, 97.25f),
            new Vector3(180, 0, 180) })
        {
            f.Actor(100).PosRot = new(position, .2f);
            var player = f.Value(100) with { Position = position, Rotation = .2f };
            var hints = new AIHints();
            component.AddAIHints(0, f.Actor(100), default, hints);
            var native = f.Model.Gazes(player).Select(c => (Cast: c, Direction: f.Model.GazeDirection(c, player))).ToArray();
            Check(hints.ForbiddenDirections.Count == native.Length, label + " range inclusive");
            for (var i = 0; i < native.Length; ++i)
                Check(hints.ForbiddenDirections[i].Item1.Rad == native[i].Direction.Direction
                    && hints.ForbiddenDirections[i].Item2.Rad == native[i].Direction.HalfAngle
                    && hints.ForbiddenDirections[i].Item3 == native[i].Cast.Activation,
                    label + " forbidden direction/halfangle/activation");
        }
        f.Actor(100).PosRot = new(f.Value(100).Position, f.Value(100).Rotation);
    }

    private static void TwinGaze()
    {
        foreach (var cold in new[] { false, true })
            foreach (var first in new uint[] { 41792, 41793, 41794, 41795 })
            {
                using var f = new Fixture("GoldenGuardian", !cold);
                f.Cast(first, total: 8);
                if (cold) f.Activate();
                f.Cast(first is 41794 or 41795 ? 41792u : 41794u, 3, 1);
                TwinEyeCompare(f, "insertion order before earlier second");
                Check(f.Model.VisibleGazes().Single().Action == first, "Gaze incorrectly sorted by clock");
                f.Effect(first); TwinEyeCompare(f, "effect retains eyes");
                f.FinishAs(999, 1, default); TwinEyeCompare(f, "unrelated Finish");
                f.Advance(40); TwinEyeCompare(f, "no timeout");
                f.FinishAs(41795, 1, default); TwinEyeCompare(f, "cross source FIFO Finish");
                f.FinishAs(41792, 1, default); TwinEyeCompare(f, "second FIFO Finish");
            }
    }

    private static void TwinRawQueue(Fixture f, string name)
    {
        var component = f.Module.Components.Single(c => c.GetType().Name == name);
        var raw = (List<AOEInstance>)component.GetType().GetField("_aoes", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(component)!;
        var actual = f.Model.Casts.Where(c => c.Rule.Component == name).ToArray();
        Check(raw.Count == actual.Length, name + " hidden count");
        for (var i = 0; i < actual.Length; ++i)
        {
            var e = raw[i]; var a = actual[i];
            Shape(e.Shape, a.Shape!, name);
            Check(e.Origin.X == a.Origin.X && e.Origin.Z == a.Origin.Z && e.Rotation.Rad == a.Rotation
                && e.Activation == a.Activation && e.Risky == a.Risky && e.Color == (a.Danger ? Colors.Danger : a.AoeColor ? Colors.AOE : 0),
                name + " raw queue " + i);
        }
    }

    private static void TwinTentacles()
    {
        foreach (var first in new uint[] { 41779, 41781 })
            foreach (var cold in new[] { false, true })
            {
                using var f = new Fixture("RoughWaters", !cold);
                f.Cast(first);
                if (cold) f.Activate();
                f.Compare("initial pair"); TwinRawQueue(f, "TwinTentacle");
                var source = f.Module.Components.Single(c => c.GetType().Name == "TwinTentacle");
                foreach (var position in new[] { new Vector3(100, 0, 100), new Vector3(104.125f, 0, 107.25f) })
                {
                    f.Set(1, a => a with { Position = position }); f.Actor(1).PosRot = new(position, 1);
                    f.Sync(); f.Compare("moving primary");
                    var hints = new AIHints(); source.AddAIHints(0, f.Actor(100), default, hints);
                    Check(hints.ForbiddenZones.Count == 2, "Tentacle source ordinary cone plus inverted rect");
                    var raw = hints.ForbiddenZones.Last();
                    var goals = f.Model.TentacleGoals();
                    Check(goals.Length == 1 && goals[0].Origin == position
                        && goals[0].Activation == raw.Item2, "Tentacle moving primary extra goal clock");
                    Check(MasterPlayer.MechanicHost.MechanicHintsConvert.TryConvertComplement(raw.Item1, 0, out var converted)
                        && converted.Count == 1 && converted[0].Position == goals[0].Origin
                        && converted[0].Rotation == goals[0].Rotation && converted[0].Template == goals[0].Shape,
                        "Tentacle existing bridge complement conversion");
                    var goal = goals[0];
                    for (var x = -45; x <= 45; x += 3)
                        for (var z = -45; z <= 45; z += 3)
                        {
                            var point = position + new Vector3(x + .13f, 0, z + .21f);
                            Check((raw.Item1.Distance(new(point.X, point.Z)) > 0)
                                == DungeonSourceGeometry.Contains(goal.Shape!, goal.Origin, goal.Rotation, point),
                                "Tentacle inverted rect raw predicate");
                        }
                }
                f.End(); f.Compare("Finish does not remove pair"); TwinRawQueue(f, "TwinTentacle");
                f.Cast(first, 3); f.Compare("four overlapping");
                Check(f.Model.TentacleGoals().Length == 0, "Tentacle goal only exact count2");
                foreach (var action in new uint[] { 41782, 41780, 41779, 41781 })
                {
                    f.Effect(action); f.Compare("FIFO " + action); TwinRawQueue(f, "TwinTentacle");
                }
            }
    }

    private static void TwinTideline()
    {
        foreach (var cold in new[] { false, true })
            foreach (var overlap in new[] { false, true })
            {
                using var f = new Fixture("RoughWaters", !cold);
                f.Cast(41771, location: new(161.25f, 0, 676.125f));
                if (cold) f.Activate();
                f.Compare("fixed origin 9"); TwinRawQueue(f, "Tideline");
                Check(f.Native("Tideline").Length == 3 && f.Native("Tideline").Count(c => c.Risky) == 1,
                    "Tideline nine shows three risk1");
                if (overlap) { f.Cast(41771, 3); f.Compare("18 overlapping"); TwinRawQueue(f, "Tideline"); }
                f.Advance(40); f.Compare("no TTL");
                var count = overlap ? 18 : 9;
                for (var i = 0; i < count; ++i)
                {
                    f.FinishAs(i % 2 == 0 ? 41772u : 41771u, 1, default);
                    f.Compare("cross caster Finish " + i); TwinRawQueue(f, "Tideline");
                }
                Check(f.Native("Tideline").Length == 0, "Tideline FIFO fully consumed");
            }
    }
}
