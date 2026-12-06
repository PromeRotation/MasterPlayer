using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunHeavyFlightAoes(Action<string, Action> run)
    {
        run("HeavyFlight source Lower Upper independent queues exact nine sorting sticky query promotion counters", HeavyFlightLaserQueues);
        run("HeavyFlight source Lower empty counter poison and Upper hidden unqueried Effects", HeavyFlightUnqueried);
        run("HeavyFlight source Impact third append donut FIFO sticky first raw single AddSeconds", HeavyFlightImpacts);
    }

    private static (BossModule Module, GenericAOEs Lower, GenericAOEs Upper, GenericAOEs Impact) HeavyFlightSource(CastrumFixture f)
    {
        var assembly = typeof(BossModule).Assembly;
        var type = assembly.GetType("BossMod.Shadowbringers.Alliance.A23HeavyArtilleryUnit.A23HeavyArtilleryUnit", true)!;
        var module = (BossModule)Activator.CreateInstance(type, [f.Session.World, f.Session.World.Actors.Find(30)!])!;
        var lowerType = assembly.GetType(type.Namespace + ".LowerLaser", true)!;
        module.GetType().GetMethod("ActivateComponent")!.MakeGenericMethod(lowerType).Invoke(module, null);
        var lower = (GenericAOEs)module.Components.Single();
        GenericAOEs Component(string name) => (GenericAOEs)Activator.CreateInstance(assembly.GetType(type.Namespace + "." + name, true)!,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [module], null)!;
        return (module, lower, Component("UpperLaser"), Component("ManeuverImpactCrusherRevolvingLaser"));
    }

    private static CastrumFixture HeavyFlightQueueFixture()
    {
        var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(30, 0x2E6A, new(200, 0, -100)));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EA1A1, new(210, 0, -90)));
        f.Frame(0, compare: false);
        return f;
    }

    private static void CompareHeavyFlightAoes(GenericAOEs source, IReadOnlyList<SuperiorFlightAoe> actual, CastrumFixture f, bool query = true)
    {
        var expected = query ? source.ActiveAOEs(0, f.Viewer).ToArray()
            : ((List<GenericAOEs.AOEInstance>)(source.GetType().GetField("_aoes", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(source)
                ?? source.GetType().GetField("AOEs")!.GetValue(source))!).ToArray();
        Check(expected.Length == actual.Count, "HeavyFlight exact list length including hidden query tail");
        for (var i = 0; i < expected.Length; ++i)
        {
            var e = expected[i]; var a = actual[i];
            Check(e.Origin.ToVec3() == a.Origin && e.Rotation.Rad == a.Rotation && e.Activation == a.Activation
                && e.Risky == a.Risky && (e.Color == Colors.Danger) == a.Danger, $"HeavyFlight raw identity/order/clock/color/risky item {i}");
            var cast = new BozjaCast(0, new("SourceComparison", [], BozjaRuleKind.Aoe, a.Shape),
                null!, a.Origin, a.Rotation, a.Activation);
            for (var x = -42f; x <= 42; x += 1.179f)
                for (var z = -42f; z <= 42; z += 1.271f)
                {
                    var point = a.Origin + new Vector3(x, 0, z);
                    Check(e.Shape.Check(new(point.X, point.Z), e.Origin, e.Rotation) == cast.Contains(point),
                        $"HeavyFlight source shape classifier {i}/{x}/{z}");
                }
        }
    }

    private static void HeavyFlightAnimation(CastrumFixture f, BossModule module, GenericAOEs lower, GenericAOEs upper,
        HeavyFlightAoes native, uint state, double at, float angle)
    {
        var center = module.Arena.Center.ToVec3();
        var position = center + new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle)) * 20;
        f.Change(31, a => a with { Position = position }); f.Frame(at, compare: false);
        var actor = f.Session.World.Actors.Find(31)!;
        lower.OnActorEAnim(actor, state); upper.OnActorEAnim(actor, state);
        native.Animation(actor.OID, state, actor.Position.ToVec3(), center, START.AddSeconds(at));
    }

    private static void HeavyFlightLaserQueues()
    {
        using var f = HeavyFlightQueueFixture();
        var (module, lower, upper, _) = HeavyFlightSource(f);
        using (module)
        {
            module.Arena.Center = new(200.137f, -100.271f);
            var native = new HeavyFlightAoes();
            HeavyFlightAnimation(f, module, lower, upper, native, 0x00100020, 0, .512f);
            foreach (var (at, angle) in new[] { (.1, .529f), (.2, -1.6f), (.3, 2.14f), (.4, -2.14f) })
            {
                HeavyFlightAnimation(f, module, lower, upper, native, 0x00800100, at, angle);
                CompareHeavyFlightAoes(lower, native.Lower, f);
                CompareHeavyFlightAoes(upper, native.VisibleUpper(), f);
                CompareHeavyFlightAoes(upper, native.Upper, f, query: false);
            }
            var caster = f.Session.World.Actors.Find(20)!;
            for (var i = 0; i < 18; ++i)
            {
                var action = new ActorCastEvent(new(ActionType.Spell, 20470), 0, 0, 0, default, 0, 0, default);
                lower.OnEventCast(caster, action); native.Effect(20470);
            }
            Check(native.Lower.Count == 0 && native.LowerCasts == lower.NumCasts, "HeavyFlight lower eighteenth real Effect clears independent queue");
            CompareHeavyFlightAoes(upper, native.VisibleUpper(), f);
            for (var i = 0; i < 45; ++i)
            {
                var action = (uint)(i % 2 == 0 ? 20615 : 20473);
                upper.OnEventCast(caster, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
                native.Effect(action);
                CompareHeavyFlightAoes(upper, native.VisibleUpper(), f);
                CompareHeavyFlightAoes(upper, native.Upper, f, query: false);
                Check(native.UpperCasts == upper.NumCasts, "HeavyFlight upper fifteen hit independent counter");
            }
        }
    }

    private static void HeavyFlightUnqueried()
    {
        using var f = HeavyFlightQueueFixture();
        var (module, lower, upper, _) = HeavyFlightSource(f);
        using (module)
        {
            var native = new HeavyFlightAoes();
            var caster = f.Session.World.Actors.Find(20)!;
            for (var i = 0; i < 17; ++i)
            {
                lower.OnEventCast(caster, new(new(ActionType.Spell, 20470), 0, 0, 0, default, 0, 0, default));
                native.Effect(20470);
                upper.OnEventCast(caster, new(new(ActionType.Spell, 20615), 0, 0, 0, default, 0, 0, default));
                native.Effect(20615);
            }
            HeavyFlightAnimation(f, module, lower, upper, native, 0x00100020, 1, -.512f);
            HeavyFlightAnimation(f, module, lower, upper, native, 0x00800100, 1, -.512f);
            CompareHeavyFlightAoes(upper, native.Upper, f, query: false);
            Check(native.LowerCasts == 17 && native.UpperCasts == 0, "HeavyFlight empty Lower poisons counter but empty Upper does not");
            lower.OnEventCast(caster, new(new(ActionType.Spell, 20470), 0, 0, 0, default, 0, 0, default));
            native.Effect(20470);
            for (var i = 0; i < 15; ++i)
            {
                upper.OnEventCast(caster, new(new(ActionType.Spell, 20472), 0, 0, 0, default, 0, 0, default));
                native.Effect(20472);
            }
            Check(native.Lower.Count == 0 && native.Upper.Count == 0, "HeavyFlight hidden Upper consumed without query color promotion");
            native.Clear(); Check(native.LowerCasts + native.UpperCasts == 0, "HeavyFlight lifecycle releases all counters");
        }
    }

    private static void HeavyFlightImpacts()
    {
        using var f = HeavyFlightQueueFixture();
        var (module, _, _, source) = HeavyFlightSource(f);
        using (module)
        {
            var native = new HeavyFlightAoes();
            var index = 0;
            foreach (var total in new[] { .01f, 5f, 5.2f, .31f })
            {
                var at = ++index * .1;
                f.Change(20, a => a with { Cast = f.Spell(20479, at, total, new(201.137f, 0, -100.271f)) });
                f.Frame(at, compare: false);
                var caster = f.Session.World.Actors.Find(20)!;
                source.OnCastStarted(caster, caster.CastInfo!);
                native.Start(20479, caster.CastInfo!.LocXZ.ToVec3(), START.AddSeconds(at), total + .3f);
                CompareHeavyFlightAoes(source, native.VisibleImpacts(), f);
            }
            Check(native.Impacts.Count == 5, "HeavyFlight exact third append adds only one delayed donut");
            foreach (var action in new[] { 999u, 20478u, 20480u, 20478u, 20480u, 20478u, 20480u })
            {
                source.OnEventCast(f.Session.World.Actors.Find(20)!, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
                native.Effect(action);
                CompareHeavyFlightAoes(source, native.VisibleImpacts(), f);
            }
        }
    }
}
