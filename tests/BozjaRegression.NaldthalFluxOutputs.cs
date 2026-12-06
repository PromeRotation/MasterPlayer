using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using NaldthalModule = BossMod.Endwalker.Alliance.A14Naldthal.A14Naldthal;

internal static partial class BozjaRegression
{
    private static void RunNaldthalFluxOutputs(Action<string, Action> run)
    {
        foreach (var pattern in new[] { "AKA", "KAK", "KKK", "AAA" })
            run($"Naldthal source Flux outputs {pattern} original Order ordered remaining AOEs knockbacks raw AI and sequential movement",
                () => NaldthalFluxOutputs(pattern));
        run("Naldthal source Flux consumers capture missing and old Order until source reset sequence", NaldthalFluxOrderReference);
        run("Naldthal source Flux shelter raw boundaries default epsilon convex segments and finite exterior clipping", NaldthalFluxShelterBoundaries);
    }

    private static void NaldthalFluxOutputs(string pattern)
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var sourceOrder = NaldthalComponent(module, "FortuneFluxOrder");
        module.Components.Add(sourceOrder);
        var sourceAoes = (GenericAOEs)NaldthalComponent(module, "FortuneFluxAOE");
        var sourceKnockback = (GenericKnockback)NaldthalComponent(module, "FortuneFluxKnockback");
        var order = new NaldthalFortuneFlux();
        var nativeAoes = new NaldthalFluxAoes(order);
        var nativeKnockback = new NaldthalFluxKnockback(order);
        var sourceActor = f.Session.World.Actors.Find(20)!;
        var actor = new BozjaActor(f.Actors.Single(a => a.Id == 20));
        DateTime immuneExpire = default;
        void Compare()
        {
            CompareFalseIdolVisible(sourceAoes, nativeAoes.Visible().ToArray(), f.Viewer);
            var expected = sourceKnockback.ActiveKnockbacks(0, f.Viewer).ToArray();
            var actual = nativeKnockback.Active().ToArray();
            Check(expected.Select(k => (k.Origin.ToVec3(), k.Distance, k.Activation)).SequenceEqual(actual),
                "Naldthal Flux all remaining knockbacks keep order and raw clock");
            Check(expected.All(k => !k.IgnoreImmunes && k.Kind == GenericKnockback.Kind.AwayFromOrigin
                && k.Shape == null && k.SafeWalls.Length == 0 && k.ActorID == 0 && k.Direction.Rad == 0),
                "Naldthal Flux radial thirty no invented walls or actor");
            var ai = new AIHints(); sourceKnockback.AddAIHints(0, f.Viewer, default, ai);
            var zones = nativeKnockback.Navigation(t => immuneExpire > t).ToArray();
            Check(ai.ForbiddenZones.Count == zones.Length, "Naldthal Flux first nonimmune knockback only navigation");
            for (var i = 0; i < zones.Length; ++i)
            {
                var expectedZone = ai.ForbiddenZones[i];
                var actualZone = zones[i];
                Check(expectedZone.Item2 == actualZone.Activation, "Naldthal Flux shelter clock and AOE avoidance plus one second");
                for (var x = 719f; x < 786; x += 1.137f)
                    for (var z = -781f; z < -714; z += 1.731f)
                    {
                        var left = expectedZone.Item1.Distance(new(x, z));
                        var right = actualZone.Distance(x, z);
                        Check(left == right || float.IsNaN(left) && float.IsNaN(right),
                            $"Naldthal Flux first differing SDF zone={i} point=({x},{z}) expected={left:R} actual={right:R}");
                    }
                if (actualZone.Shape is NaldthalFluxShelterTemplate shelter)
                {
                    var shapes = actualZone.Convert(new(750, 0, -750), 29).ToArray();
                    Check(shapes.Length == 1 && shapes[0].GetContours().Count == 2, "Naldthal Flux exact shelter keeps small safe hole");
                    for (var x = 742f; x < 758; x += .713f)
                        for (var z = -758f; z < -742; z += .731f)
                            Check(shapes[0].Contains(new(x, 0, z), 0) == (shelter.Distance(x, z) <= 0),
                                "Naldthal Flux actual danger geometry follows raw inverted predicate");
                }
                else if (actualZone.Shape is MasterPlayer.Spatial.SafeZone.FanTemplate { AngleRadians: float.NaN })
                    Check(!actualZone.Convert(new(750, 0, -750), 29).Any(), "Naldthal Flux unclamped Asin NaN has no invented navigation cone");
            }
            foreach (var point in new[] { new Vector3(750, 0, -750), new Vector3(750.137f, 0, -750.731f),
                new Vector3(750, 0, -729) })
            {
                f.Viewer.PosRot = new(point, 0);
                Check(sourceKnockback.CalculateMovements(0, f.Viewer).Select(m => (m.from.ToVec3(), m.to.ToVec3()))
                    .SequenceEqual(nativeKnockback.Movements(point, t => immuneExpire > t)),
                    "Naldthal Flux all sequential radial landings include source-origin skip");
            }
        }
        void Immune(DateTime expiry)
        {
            immuneExpire = expiry;
            var status = new ActorStatus(160, 0, expiry, f.Viewer.InstanceID);
            sourceKnockback.OnStatusGain(f.Viewer, ref status);
            Compare();
        }
        for (var i = 0; i < pattern.Length; ++i)
        {
            // The first two coincide, deliberately exercising unclamped
            // Asin(+infinity); the third is more than twenty yalms away.
            var position = i < 2 ? new Vector3(750, 0, -750) : new Vector3(773.137f, 0, -750.731f);
            var rotation = .731f + i;
            sourceActor.PosRot = new(position, rotation);
            actor.Actor = actor.Actor with { Position = position, Rotation = rotation };
            var action = pattern[i] == 'A' ? 28946u : 28945u;
            sourceOrder.OnTethered(sourceActor, new(12, 999)); order.Tether(actor, 12, START);
            sourceOrder.OnCastStarted(sourceActor, NaldthalSpell(action));
            order.Start(action, default, default, START);
            Compare();
        }
        // Only helpers correct the placeholder clock; they do not change order.
        for (var i = 0; i < pattern.Length; ++i)
        {
            var actions = pattern[i] == 'A' ? new uint[] { 29746, 29745, 29748 } : [29744, 29747, 29749];
            var spell = NaldthalSpell(actions[i], order.Mechanics[i].Origin);
            spell.TotalTime = 10.5f + i * 2;
            sourceOrder.OnCastStarted(sourceActor, spell);
            order.Start(actions[i], spell.LocXZ.ToVec3(), module.CastFinishAt(spell), START);
            Compare();
        }
        Immune(START.AddSeconds(11)); // Skip earlier KB, consider later one.
        Immune(START.AddSeconds(10.5)); // Exact equality is not immune.
        Immune(START.AddSeconds(1000));
        immuneExpire = default;
        var gone = new ActorStatus(160, 0, START.AddSeconds(1000), f.Viewer.InstanceID);
        sourceKnockback.OnStatusLose(f.Viewer, ref gone); Compare();
        for (var i = 0; i < 5; ++i)
        {
            sourceOrder.OnCastFinished(sourceActor, NaldthalSpell(29749)); order.Finish(29749); Compare();
        }
        Check(!nativeAoes.Visible().Any() && !nativeKnockback.Active().Any(),
            "Naldthal Flux completion can exceed list with no residual output");
    }

    private static void NaldthalFluxOrderReference()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var missingAoes = (GenericAOEs)NaldthalComponent(module, "FortuneFluxAOE");
        var missingKb = (GenericKnockback)NaldthalComponent(module, "FortuneFluxKnockback");
        var nativeMissingAoes = new NaldthalFluxAoes(null);
        var nativeMissingKb = new NaldthalFluxKnockback(null);
        var oldSource = NaldthalComponent(module, "FortuneFluxOrder");
        module.Components.Add(oldSource);
        var oldNative = new NaldthalFortuneFlux();
        var sourceAoes = (GenericAOEs)NaldthalComponent(module, "FortuneFluxAOE");
        var sourceKb = (GenericKnockback)NaldthalComponent(module, "FortuneFluxKnockback");
        var aoes = new NaldthalFluxAoes(oldNative);
        var kb = new NaldthalFluxKnockback(oldNative);
        var sourceActor = f.Session.World.Actors.Find(20)!;
        var actor = new BozjaActor(f.Actors.Single(a => a.Id == 20));
        foreach (var action in new uint[] { 28946, 28945 })
        {
            oldSource.OnTethered(sourceActor, new(12, 999)); oldNative.Tether(actor, 12, START);
            oldSource.OnCastStarted(sourceActor, NaldthalSpell(action)); oldNative.Start(action, default, default, START);
        }
        module.Components.Remove(oldSource);
        var newSource = NaldthalComponent(module, "FortuneFluxOrder"); module.Components.Add(newSource);
        var newNative = new NaldthalFortuneFlux();
        Check(missingAoes.ActiveAOEs(0, f.Viewer).Length == 0 && missingKb.ActiveKnockbacks(0, f.Viewer).Length == 0
            && !nativeMissingAoes.Visible().Any() && !nativeMissingKb.Active().Any(),
            "Naldthal Flux consumers constructed before Order never find later producer");
        CompareFalseIdolVisible(sourceAoes, aoes.Visible().ToArray(), f.Viewer);
        Check(sourceKb.ActiveKnockbacks(0, f.Viewer).Length == 1 && kb.Active().Count() == 1,
            "Naldthal Flux replacing Order does not rebind old consumer");
        var freshAoes = (GenericAOEs)NaldthalComponent(module, "FortuneFluxAOE");
        var freshKb = (GenericKnockback)NaldthalComponent(module, "FortuneFluxKnockback");
        Check(freshAoes.ActiveAOEs(0, f.Viewer).Length == 0 && freshKb.ActiveKnockbacks(0, f.Viewer).Length == 0
            && !new NaldthalFluxAoes(newNative).Visible().Any() && !new NaldthalFluxKnockback(newNative).Active().Any(),
            "Naldthal Flux source Order AOE KB reset sequence captures fresh producer");
    }

    private static void NaldthalFluxShelterBoundaries()
    {
        var center = new Vector3(750, 0, -750);
        var template = new NaldthalFluxShelterTemplate(center, 0);
        var geometry = template.Resolve(center, 0, null);
        var expected = new SDInvertedCone(new(750, -750), 5, default, 45f.Degrees());
        foreach (var point in new[] { center, center + new Vector3(0, 0, 5),
            center + new Vector3(2, 0, 2), center + new Vector3(-2, 0, 2), center + new Vector3(0, 0, -1) })
            foreach (var x in new[] { point.X, MathF.BitDecrement(point.X), MathF.BitIncrement(point.X) })
                foreach (var z in new[] { point.Z, MathF.BitDecrement(point.Z), MathF.BitIncrement(point.Z) })
                {
                    var raw = expected.Distance(new(x, z));
                    Check(raw == template.Distance(x, z), "Naldthal Flux shelter world radial edge and arc ULP raw");
                    Check(geometry.Contains(new(x, 0, z), 0) == (raw <= 0)
                        && geometry.Contains(new(x, 0, z)) == (raw <= MasterPlayer.Spatial.Geometry.GeometryHelper.DefaultEpsilon),
                        "Naldthal Flux shelter zero and default epsilon predicates");
                }
        Check(!geometry.IntersectsSegment(center + new Vector3(0, 0, 1), center + new Vector3(1, 0, 3))
            && geometry.IntersectsSegment(center + new Vector3(0, 0, 1), center + new Vector3(0, 0, 6))
            && geometry.IntersectsSegment(center + new Vector3(-10, 0, 2), center + new Vector3(10, 0, 2)),
            "Naldthal Flux shelter safe segment danger exit and danger crossing safe hole");
        Check(!geometry.IntersectsSegment(center + new Vector3(199, 0, -1), center + new Vector3(201, 0, 1))
            && geometry.IntersectsSegment(center + new Vector3(199, 0, 0), center),
            "Naldthal Flux shelter exterior clips entry and excludes outside segment");
        var outside = new NaldthalFluxShelterTemplate(new(200, 0, 0), 0).Resolve(Vector3.Zero, 0, null);
        Check(!outside.IntersectsSegment(new(199, 0, -1), new(201, 0, 1)),
            "Naldthal Flux shelter outside-hole contour cannot create danger beyond exterior");
        var order = new NaldthalFortuneFlux();
        order.Mechanics.Add((center, NaldthalFluxMechanic.Knockback, START, 0));
        foreach (var distance in new[] { 0f, 19f, 20f, 21f })
        {
            order.Mechanics.RemoveAll(m => m.Mechanic == NaldthalFluxMechanic.AOE);
            order.Mechanics.Add((center + new Vector3(distance, 0, 0), NaldthalFluxMechanic.AOE, START, 0));
            var zone = new NaldthalFluxKnockback(order).Navigation(_ => false).Last();
            var source = new SDCone(new(750, -750), 100, new(-MathF.PI / 2), Angle.Asin(20f / distance));
            for (var x = 740f; x <= 760; x += 1.137f)
                for (var z = -760f; z <= -740; z += 1.731f)
                {
                    var left = source.Distance(new(x, z));
                    var right = zone.Distance(x, z);
                    Check(left == right || float.IsNaN(left) && float.IsNaN(right),
                        "Naldthal Flux finite under20 exact20 over20 raw avoidance");
                }
            Check(zone.Convert(center, 29).Any() == (distance >= 20),
                "Naldthal Flux NaN versus half-disc actual conversion");
        }
    }
}
