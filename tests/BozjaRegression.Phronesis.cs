using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunPhronesis(Action<string, Action> run)
    {
        run("Phronesis source nine components ordinary hot cold casts and dynamic Cerigg", PhronesisStandard);
        run("Phronesis source dynamic nearest globe LOS hollow obstacle and no invented safezone", PhronesisGlobe);
        run("Phronesis source duplicate original globe generations death destroyed and player absence", PhronesisBallHistory);
        run("Phronesis source chains actual high slots cold hot untether and original partners", PhronesisChains);
        run("Phronesis source cold zero-target tether ID replays globe without hot event", PhronesisColdZeroTarget);
    }

    private static void PhronesisColdZeroTarget()
    {
        using var f = PhronesisFixture(false);
        f.Change(20, a => a with { Tethers = [new(6, 0)] });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true });
        f.Frame(1);
        PhronesisGlobeState(f);
        Check(f.Native.PhronesisBalls.Count == 1, "Cold ID6 with target0 still replays OnTethered");
    }

    private static CastrumFixture PhronesisFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: PhronesisCatalog.Definition) { ContentFinderOverride = 675 };
        for (var i = 0; i < 8; ++i) f.Change((ulong)(100 + i), a => a with { HitboxRadius = .5f });
        f.Actors.Add(Cll1Fixture.Actor(2, 0x29C3, f.Center + Vector3.UnitZ * 4));
        return f;
    }

    private static void PhronesisStandard()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = PhronesisFixture(!cold);
            f.Change(20, a => a with { Cast = f.Spell(17039, target: 101) }); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Source!.Components.Count() == 9, "Phronesis all nine source components");
            f.Change(2, a => a with { Position = f.Center + Vector3.UnitZ * 8 }); f.Frame(.2);
            f.Change(20, a => a with { Cast = null }); f.Frame(.3);
            var at = 1d;
            foreach (var rule in PhronesisCatalog.Definition.Rules.Where(r => r.Actions.Length != 0))
            {
                foreach (var action in rule.Actions)
                {
                    f.Change(20, a => a with { Cast = f.Spell(action, at, target: 101,
                        point: f.Center + new Vector3(3.137f, 0, 4.271f)) }); f.Frame(at);
                    f.Change(101, a => a with { Position = f.Center + Vector3.UnitX * 2 });
                    f.Change(20, a => a with { Position = f.Center + Vector3.UnitZ, Rotation = 1.2f }); f.Frame(at + .1);
                    f.Change(20, a => a with { Cast = null }); f.Frame(at + .2);
                    at += 1;
                }
            }
            f.Change(1, a => a with { Dead = true }); f.Frame(at);
            Check(f.Native.Completed, "Phronesis source trivial phase ends on Primary death");
        }
    }

    private static void PhronesisTetherEvent(CastrumFixture f, double at, ulong source, uint id, ulong target)
    {
        f.Frame(at, packet: new MechanicEventTether(source, id, target), native: () => f.Region.Tether(source, id, target));
    }

    private static void PhronesisGlobeState(CastrumFixture f)
    {
        var source = (GenericLineOfSightAOE)f.Source!.Components.Single(c => c.GetType().Name == "LightningGlobe");
        var balls = (List<Actor>)source.GetType().GetField("Balls", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source)!;
        Check(balls.Select(a => (a.InstanceID, a.Position.ToVec3(), a.IsDead, a.IsDestroyed))
            .SequenceEqual(f.Native.PhronesisBalls.Select(a => (a.Actor.Id, a.Actor.Position with { Y = 0 }, a.Actor.Dead, a.Destroyed))),
            "Phronesis ordered duplicate original ball generations");
        Check(source.Origin?.ToVec3() == f.Native.PhronesisOrigin, "Phronesis nearest original globe origin");
    }

    private static void PhronesisGlobe()
    {
        using var f = PhronesisFixture();
        f.Actors.Add(Cll1Fixture.Actor(30, 0x29C6, f.Center + Vector3.UnitZ * 4)
            with { HitboxRadius = 2.25f, Rotation = .37f, Dead = true, EventState = 7 });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x29C6, f.Center - Vector3.UnitX * 4)
            with { HitboxRadius = .75f });
        f.Frame(0);
        Check(f.Native.Navigation(f.NativeViewer).Count(z => z.Obstacle) == 2
            && f.Native.PhronesisSight == null, "Hollows include dead EState7 without inventing a ball");
        PhronesisTetherEvent(f, 1, 20, 6, 100); PhronesisGlobeState(f);
        f.Change(20, a => a with { Position = f.Center - Vector3.UnitZ * 8 }); f.Frame(2);
        f.Change(30, a => a with { Position = f.Center + new Vector3(2.137f, 0, 3.271f), HitboxRadius = 1.25f }); f.Frame(3);
        f.Change(31, a => a with { Position = f.Center - Vector3.UnitX * 8 }); f.Frame(4);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center + Vector3.UnitX * 10) with { HitboxRadius = 15 });
        f.Frame(5);
        PhronesisTetherEvent(f, 6, 21, 6, 101); PhronesisGlobeState(f);
        Check(f.Native.PhronesisOrigin == f.Native.Actors[21].Actor.Position, "Nearest uses distance to hitbox");
        // Party slot 0 selects the globe; the current viewer only selects hints.
        f.Party[0] = new(0, "", 101); f.Party[1] = new(1, "", 100); f.Frame(7); PhronesisGlobeState(f);
        f.Actors.RemoveAll(a => a.Id is 30 or 31); f.Frame(8);
        Check(f.Native.PhronesisSight == null && f.Native.Hints(f.NativeViewer).Any(h => h.Text.Contains("Pull lightning")),
            "No hollow means no safezone, but source custom hint remains");
    }

    private static void PhronesisBallHistory()
    {
        using var f = PhronesisFixture(false);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x29C6, f.Center + Vector3.UnitZ * 5) with { HitboxRadius = 2 });
        f.Change(20, a => a with { Tethers = [new(6, 100)] }); f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1); PhronesisGlobeState(f);
        PhronesisTetherEvent(f, 2, 20, 6, 100); PhronesisGlobeState(f);
        Check(f.Native.PhronesisBalls.Count == 2, "Actual equal tether event appends again");
        f.Change(20, a => a with { Tethers = [] }); f.Frame(3); PhronesisGlobeState(f);
        f.Actors.RemoveAll(a => a.Id == 20); f.Frame(4); PhronesisGlobeState(f);
        f.Actors.Add(Cll1Fixture.Actor(20, 0x233C, f.Center - Vector3.UnitX * 9) with { Tethers = [new(6, 101)] });
        f.Frame(5); PhronesisGlobeState(f);
        Check(f.Native.PhronesisBalls.Count == 3, "Destroyed originals coexist with new generation");
        f.Change(20, a => a with { Dead = true }); f.Frame(6); PhronesisGlobeState(f);
        f.Party[0] = new(8, "", 100); f.Frame(7); PhronesisGlobeState(f);
        f.Party[0] = new(0, "", 100); f.Frame(8); PhronesisGlobeState(f);
    }

    private static void PhronesisChains()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = PhronesisFixture(!cold);
            f.Party.RemoveAll(p => p.EntityId == 101);
            f.Party.Add(new(63, "", 101));
            f.Change(100, a => a with { Tethers = [new(1, 101)] }); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
            Check(f.Native.SeekerPartner(f.NativeViewer)?.Actor.Id == 101, "Chains cold and hot original high-slot partner");
            Check(f.Native.QuestControlPriorityPlayers(f.NativeViewer).Any(p => p.Slot == 63 && p.Danger),
                "Phronesis chain source Danger marker at actual slot63");
            f.Change(101, a => a with { Position = f.Center + Vector3.UnitZ * 18 }); f.Frame(2);
            f.Party.RemoveAll(p => p.Slot == 63); f.Party.Add(new(1, "", 101)); f.Frame(3);
            Check(f.Native.SeekerPartner(f.Native.Actors[101]) == null, "Partner storage remains at original slot");
            f.Actors.RemoveAll(a => a.Id == 101); f.Frame(4);
            Check(f.Native.SeekerPartner(f.NativeViewer) is { Destroyed: true }, "Incoming partner reference survives target removal");
            f.Actors.Add(Cll1Fixture.Actor(101, 0, f.Center) with { Kind = 1, SubKind = 4 }); f.Frame(5);
            Check(f.Native.SeekerPartner(f.NativeViewer) is { Destroyed: true }, "Same ID creation does not rebind partner");
            f.Change(100, a => a with { Tethers = [] }); f.Frame(6);
            Check(f.Native.SeekerPartner(f.NativeViewer) == null, "Source Untether clears own current party slot");
        }
    }
}
