using System.Numerics;
using System.Reflection;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunCrescentWeb(Action<string, Action> run)
    {
        run("Crescent Web source cones six wave prefix risk boundary raidwides and adds", CrescentWebOrdinary);
        run("Crescent Web source cast chain landing checkpoints rolling actual repeated rounds death destroy", CrescentWebFunnel);
        run("Crescent Web source tether original actors reverse replacement unfiltered untether", CrescentWebTethers);
        run("Crescent Web source zero length consumes window event seen and daughter priority", CrescentWebEdges);
    }

    private static void CrescentWebOrdinary()
    {
        using var f = CrescentCEFixture(CrescentWebCatalog.Definition);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4DFB, f.Center));
        f.Frame(0);
        var time = .1d;
        foreach (var action in new uint[] { 0xC4C8, 0xC4C9, 0xC4BE, 0xC4C7 })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, time, total: 2) }); f.Frame(time);
            f.Change(20, a => a with { Position = a.Position + Vector3.UnitZ }); f.Frame(time += .2d);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
        }
        var start = time += .1d;
        foreach (var (id, action, total) in new (ulong, uint, float)[]
        {
            (21, 0xC4CB, 5), (22, 0xC4CB, 5), (23, 0xC4CC, 7),
            (24, 0xC4CC, 7), (25, 0xC4CD, 9), (26, 0xC4CD, 9), (27, 0xC4CD, 9),
        })
            f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, f.Center + Vector3.UnitX * (id % 2 == 0 ? 5 : -5))
                with { Cast = f.Spell(action, start, total) });
        f.Frame(start);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "BedrockUplift") == 6,
            "Web Bedrock limits six visible while retaining seventh pending");
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "BedrockUplift" && a.Risky) == 2,
            "Web Bedrock only earliest two overlapping waves risky");
        foreach (var id in new ulong[] { 21, 22, 23, 24, 25, 26, 27 })
        {
            var action = f.Actors.Single(a => a.Id == id).Cast!.ActionId;
            f.Frame(time += 1, packet: new MechanicEventActionEffect(id, 1, action, 0, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(id, action));
            f.Change(id, a => a with { Cast = null }); f.Frame(time += .1d);
        }
    }

    private static void CrescentWebFunnel()
    {
        foreach (var explicitChain in new[] { false, true })
        {
            using var f = CrescentCEFixture(CrescentWebCatalog.Definition);
            for (var i = 0; i < 6; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x4DFB, f.Center + new Vector3(i - 3, 0, 5 + i)));
            f.Frame(0);
            void Effect(double at, uint action, ulong source = 1, ulong target = 0)
                => f.Frame(at, packet: new MechanicEventActionEffect(source, 1, action, target, 0, default, 77, 0, 0, []),
                    native: () => f.Region.Effect(source, action, target, globalSequence: 77));
            if (explicitChain)
            {
                Effect(.01, 0xC4C1, target: 32);
                Effect(.02, 0xC4C2, 32, 30);
                Effect(.03, 0xC4C2, 30, 35);
                Effect(.04, 0xC4C2, 31, 33);
                Effect(.05, 0xC4C2, 31, 34);
                Effect(.06, 0xC4C2, 32, 30); // retained chain order
            }
            var time = .1d;
            for (var round = 0; round < 2; ++round)
            {
                var start = time;
                f.Change(1, a => a with { Cast = f.Spell(0xC4C3, start) }); f.Frame(start);
                f.Frame(start + .4999);
                // Cross successive discrete checkpoints; all actors keep moving.
                foreach (var distance in new[] { 2f, 5f, 10f, 15f })
                {
                    for (var i = 0; i < 6; ++i)
                    {
                        var index = i;
                        f.Change((ulong)(30 + i), a => a with
                        {
                            Position = f.Center + new Vector3(index - 3 + distance, 0, 5 + index + distance * .317f),
                        });
                    }
                    f.Frame(time = start + .5 + distance * .05d);
                }
                f.Frame(start + 1.9999);
                f.Frame(start + 2);
                Check(f.Native.Visible().Any(a => a.Cast.Rule.Component == "ArachnidFunnelPath"),
                    "Web path appears at display delay with predicted landings");
                f.Frame(start + 2.3); // stationary precision
                f.Change(30, a => a with { Position = f.Center + Vector3.UnitX * 25 });
                f.Frame(start + 2.4); // ring precision
                f.Change(1, a => a with { Cast = null }); f.Frame(start + 2.5); // finish settles without rolling
                Effect(start + 2.6, 0xC4C3);
                Effect(start + 2.7, 0xC4C3); // duplicate still observed, no window advance
                Effect(start + 2.8, 0xC5F8, 20);
                Effect(start + 2.9, 0xC4C4);
                Effect(start + 3, 0xC4C4); // identical sequence still advances fallback window
                f.Change(31, a => a with { Dead = true }); f.Frame(start + 3.1);
                Check(f.Native.Visible().Any(a => a.Cast.Rule.Component == "ArachnidFunnelPath"),
                    "Daughter death does not cancel source path");
                f.Change(31, a => a with { Dead = false }); f.Frame(start + 3.2);
                f.Frame(start + 40); // no invented TTL
                Effect(start + 40.1, 0xC5F8, 20);
                time = start + 41;
            }
            f.Actors.RemoveAll(a => a.Id == 32); f.Frame(time);
            Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "ArachnidFunnelPath"),
                "Daughter destruction cancels active path");
        }
    }

    private static void CrescentWebTethers()
    {
        using var f = CrescentCEFixture(CrescentWebCatalog.Definition);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4DFB, f.Center + Vector3.UnitX * 5));
        f.Frame(0);
        void CompareLinks()
        {
            var source = f.Source!.Components.Single(c => c.GetType().Name == "ArachnidWeb");
            var links = ((IEnumerable<(Actor Source, Actor Target)>)source.GetType()
                .GetField("_links", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(source)!).ToArray();
            Check(links.Select(p => (p.Source.InstanceID, p.Target.InstanceID, p.Source.Position.ToVec3(), p.Target.Position.ToVec3(),
                p.Source.IsDeadOrDestroyed, p.Target.IsDeadOrDestroyed)).SequenceEqual(
                f.Native.CrescentWebLinks.Select(p => (p.Source.Actor.Id, p.Target.Actor.Id, p.Source.Actor.Position with { Y = 0 },
                    p.Target.Actor.Position with { Y = 0 }, p.Source.Destroyed || p.Source.Actor.Dead, p.Target.Destroyed || p.Target.Actor.Dead))),
                "Web retained original link actors and endpoint order");
            var seen = (HashSet<ulong>)source.GetType().GetField("_seenSources", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(source)!;
            Check(seen.SetEquals(f.Native.CrescentWebSeenSources), "Web source seen set");
            Check(f.Native.CrescentWebLines().Count() == links.Count(p => !p.Source.IsDeadOrDestroyed && !p.Target.IsDeadOrDestroyed),
                "Web display only live endpoints");
        }
        f.Change(1, a => a with { Tethers = [new(0x1A4, 30)] }); f.Frame(.1); CompareLinks();
        f.Change(30, a => a with { Tethers = [new(0x198, 1)] }); f.Frame(.2); CompareLinks();
        f.Change(30, a => a with { Position = f.Center + Vector3.UnitZ * 7, Dead = true }); f.Frame(.3); CompareLinks();
        f.Change(30, a => a with { Dead = false }); f.Frame(.4); CompareLinks();
        f.Change(30, a => a with { Tethers = [] }); f.Frame(.5); CompareLinks();
        f.Change(30, a => a with { Tethers = [new(0x777, 1)] }); f.Frame(.6); CompareLinks();
        f.Change(1, a => a with { Tethers = [] }); f.Frame(.7); CompareLinks();
        f.Change(30, a => a with { Tethers = [new(0x198, 1)] }); f.Frame(.8); CompareLinks();
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(.9); CompareLinks();
    }

    private static void CrescentWebEdges()
    {
        using var f = CrescentCEFixture(CrescentWebCatalog.Definition);
        for (var i = 0; i < 4; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x4DFB, f.Center + Vector3.UnitX * i * 3));
        f.Frame(0);
        var ai = new AIHints();
        foreach (var id in new ulong[] { 1, 30, 31, 32, 33 })
            ai.PotentialTargets.Add(new(f.Session.World.Actors.Find(id)!, 0, false));
        f.Source!.Components.Single(c => c.GetType().Name == "Daughters").AddAIHints(0, f.Viewer, default, ai);
        foreach (var enemy in ai.PotentialTargets)
            Check(enemy.Priority == f.Native.TargetPriority(f.Native.Actors[enemy.Actor.InstanceID].Actor),
                "Web exact daughter target priority");
        // The legacy feed DTO has no EventHappened field. Exercise this input
        // directly on both components instead of silently losing it in the oracle.
        f.Source.Components.Single(c => c.GetType().Name == "ArachnidFunnelPath")
            .OnCastStarted(f.Session.World.Actors.Find(1)!, new ActorCastInfo
            {
                Action = new(ActionType.Spell, 0xC4C3), EventHappened = true, TotalTime = 5,
            });
        var caster = f.Native.Actors[1];
        caster.Cast = f.Spell(0xC4C3, .1) with { EffectSeen = true };
        f.Native.CrescentWebPath.Start(caster, f.Native.Actors.Values.Where(a => a.Actor.Oid == 0x4DFB),
            f.Native.Actors, START.AddSeconds(.1), caster.Cast.FinishAt);
        caster.Cast = null;
        f.Frame(2.2);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "ArachnidFunnelPath"),
            "Web already-seen cast never starts prediction");
        f.Change(1, a => a with { Cast = f.Spell(0xC4C3, 2.4) }); f.Frame(2.4);
        f.Change(1, a => a with { Cast = null }); f.Frame(2.5);
        f.Frame(4.4);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "ArachnidFunnelPath") == 2,
            "Web zero first segment consumes one of three displayed slots");
        f.Change(30, a => a with { Position = f.Center + Vector3.UnitZ * 25 }); f.Frame(4.5);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "ArachnidFunnelPath") == 2,
            "Web actual precision no longer follows daughter motion");
        var generations = f.Native.Visible().Select(a => a.Cast.Generation).ToArray();
        _ = f.Native.NavigationForHost(f.NativeViewer).ToArray();
        Check(generations.SequenceEqual(f.Native.Visible().Select(a => a.Cast.Generation)),
            "Web unchanged geometry keeps publication identities across drawing and navigation");
        for (var i = 0; i < 8; ++i)
            f.Frame(4.6 + i * .1d,
                packet: new MechanicEventActionEffect(20, 1, 0xC5F8, 0, 0, default, 77, 0, 0, []),
                native: () => f.Region.Effect(20, 0xC5F8, globalSequence: 77));
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "ArachnidFunnelPath"),
            "Web repeated aftershock drains complete window and caps at landing count");
    }
}
