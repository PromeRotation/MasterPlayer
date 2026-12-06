using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunMerchantsTale(Action<string, Action> run)
    {
        run("MerchantsTale three modules actual activation ordinary actions and dual arenas", MerchantsStandard);
        run("MerchantsTale Genie Voyage four routes original position status clear no TTL", MerchantsVoyage);
        run("MerchantsTale Genie Exaflare actual Effect five explosions cached future clock", MerchantsExa);
        run("MerchantsTale grouped expected thresholds hidden promotion and DryTyphoon center", MerchantsGroups);
        run("MerchantsTale Rukhkh timeline growth seed creation and Sonic lock", MerchantsRukhkh);
        run("MerchantsTale Rukhkh fixed falling rows persistent counter second cycle", MerchantsRocks);
        run("MerchantsTale Dandan Devour cold status two rays and distinct Effect", MerchantsDevour);
        run("MerchantsTale Dandan concentric overlaps mismatch cached time", MerchantsRings);
        run("MerchantsTale Dandan bubbles flags separate capsule navigation obstacle", MerchantsBubblesTest);
        run("MerchantsTale Dandan tentacle original Actor generation and icon cache", MerchantsTentaclesTest);
        run("MerchantsTale source ray negative intersection and personal hint contracts", MerchantsReviewEdges);
    }

    private static CastrumFixture MerchantsFixture(int index, bool combat = true)
        => new(combat, alliance: MerchantsTaleCatalog.Definitions[index]) { ContentFinderOverride = 1066 };

    private static void MerchantsStandard()
    {
        for (var index = 0; index < 3; ++index)
            foreach (var cold in new[] { false, true })
            {
                using var f = MerchantsFixture(index, !cold);
                f.Frame(0);
                if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
                Check(f.Source != null, "MerchantsTale source module loaded under real CFC1066");
                var at = 1d;
                foreach (var rule in f.Native.Definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster or BozjaRuleKind.CircleBait))
                    foreach (var action in rule.Actions)
                    {
                        Check(new ActionID(ActionType.Spell, action).CastTimeExtra() == 0, "MerchantsTale consumed action extra0");
                        f.Change(20, a => a with { Cast = f.Spell(action, at, target: 101) }); f.Frame(at);
                        f.Change(20, a => a with { Cast = null }); f.Frame(at + .1);
                        at += 1;
                    }
                f.Change(1, a => a with { Hp = 0 }); f.Frame(at);
                Check(f.Native.Completed, "MerchantsTale trivial phase HP0 completion");
            }
        for (var index = 0; index < 2; ++index)
        {
            using var f = MerchantsFixture(index);
            var center = index == 0 ? new Vector3(-750, 0, -415) : new Vector3(-635, 0, -415);
            foreach (var actor in f.Actors.ToArray()) f.Change(actor.Id, a => a with { Position = center });
            f.Frame(0);
            Check(f.Native.Center == center, "MerchantsTale primary constructor selects alternate arena");
        }
    }

    private static void MerchantsVoyage()
    {
        foreach (var north in new[] { false, true })
            foreach (var shortNorth in new[] { false, true })
            {
                using var f = MerchantsFixture(0);
                f.Actors.Add(Cll1Fixture.Actor(30, 0x1EBF6C, f.Center) with { Kind = 7 });
                f.Actors.Add(Cll1Fixture.Actor(31, 0x486A, f.Center + Vector3.UnitZ * (north ? -5 : 5)));
                for (var i = 0; i < 3; ++i)
                    f.Actors.Add(Cll1Fixture.Actor((ulong)(40 + i), 0x4869, f.Center + Vector3.UnitZ * (i - 1) * 10)
                        with { Rotation = .7f });
                f.Frame(0);
                var state = shortNorth ? 0x10002u : 0x400020u;
                f.Frame(.1, packet: new MechanicEventEObjAnimation(30, (ushort)(state >> 16), (ushort)state),
                    native: () => f.Region.EAnim(30, state));
                f.Change(31, a => a with { Tethers = [new ReplayTether(86, 1)] }); f.Frame(.2);
                for (var i = 0; i < 3; ++i)
                    f.Change((ulong)(40 + i), a => a with { Cast = f.Spell(47042, 1, point: f.Center + Vector3.UnitX * 80) });
                f.Frame(1);
                Check(f.Native.Visible(f.NativeViewer).Count() == 4, "MerchantsTale Voyage one full north/south one crossover and middle");
                for (var i = 0; i < 3; ++i) f.Change((ulong)(40 + i), a => a with { Cast = null, Position = f.Center, Rotation = 2 });
                f.Frame(2);
                f.Frame(30);
                Check(f.Native.Visible(f.NativeViewer).Count() == 4, "MerchantsTale Voyage Finish movement and TTL preserve locked shapes");
                f.Change(100, a => a with { Statuses = [new ReplayStatus(2056, 0, 0, START.AddSeconds(40))] }); f.Frame(31);
                f.Change(100, a => a with { Statuses = [] }); f.Frame(32);
                Check(!f.Native.Visible(f.NativeViewer).Any(), "MerchantsTale Voyage arbitrary player StatusLose clears all");
            }
    }

    private static void MerchantsExa()
    {
        using var f = MerchantsFixture(0);
        f.Change(20, a => a with { Rotation = .2f, Cast = f.Spell(44261) with { Rotation = 2.2f } });
        f.Frame(0);
        var before = f.Native.Visible(f.NativeViewer).ToArray();
        f.Frame(20);
        Check(f.Native.Visible(f.NativeViewer).SequenceEqual(before), "MerchantsTale Exaflare no pure time cache refresh");
        for (var i = 0; i < 5; ++i)
        {
            var line = f.Source!.Components.OfType<SimpleExaflare>().Single().Lines.Single();
            f.Change(20, a => a with { Position = line.Next.ToVec3(), Cast = null });
            f.Effect(21 + i, i == 0 ? 44261u : 44265u);
        }
        Check(!f.Native.Visible(f.NativeViewer).Any(), "MerchantsTale Exaflare five actual Effects remove line");
    }

    private static void MerchantsGroups()
    {
        foreach (var item in new[] { (0, 44254u, 8, 4), (0, 44771u, 4, 2), (1, 46957u, 10, 9) })
        {
            using var f = MerchantsFixture(item.Item1);
            f.Frame(0);
            for (var i = 0; i < item.Item3; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center)
                    with { Cast = f.Spell(item.Item2, 1, total: (float)(12 - i * .5)) });
            f.Frame(1);
            Check(f.Native.Visible(f.NativeViewer).Count() == item.Item4, "MerchantsTale grouped visible cap after expected sorting threshold");
            f.Change(30, a => a with { Cast = null }); f.Frame(2);
            if (item.Item1 == 1)
                Check(f.Native.Navigation(f.NativeViewer).Any(z => z.Key == "merchants/dry/center"),
                    "MerchantsTale DryTyphoon adds separate center donut beyond four active casters");
        }
    }

    private static void MerchantsRukhkh()
    {
        using var f = MerchantsFixture(1);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4AD6, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4AD9, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x4ADA, f.Center + Vector3.UnitX * 10));
        f.Frame(0);
        for (var i = 0; i < 2; ++i)
            f.Frame(.1 + i * .1, packet: new MechanicEventPlayActionTimeline(30, 0x11D1),
                native: () => f.Region.PlayActionTimeline(30, 0x11D1));
        f.Frame(.3, packet: new MechanicEventActionEffect(20, 1, 45959, 30, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 45959, 30));
        f.Frame(.4, packet: new MechanicEventPlayActionTimeline(31, 0x1E46),
            native: () => f.Region.PlayActionTimeline(31, 0x1E46));
        f.Change(20, a => a with { Cast = f.Spell(47234, 1) }); f.Frame(1);
        f.Actors.RemoveAll(a => a.Id == 32); f.Frame(2);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "WindborneSeeds") == 1,
            "MerchantsTale seeds Created snapshot survives actor removal");
        var at = 3d;
        foreach (var action in new uint[] { 45749, 45758, 45762 })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at);
            f.Change(20, a => a with { Cast = null }); f.Frame(at + .1);
            ++at;
        }
        f.Effect(6, 45755);
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitZ * 12, Cast = f.Spell(45761, 7) }); f.Frame(7);
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 5 }); f.Frame(7.1);
        f.Change(20, a => a with { Cast = null }); f.Frame(8);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "MerchantsTale Rukhkh custom Finish cleanup");
    }

    private static void MerchantsRocks()
    {
        using var f = MerchantsFixture(1); f.Frame(0);
        f.Frame(1, packet: new MechanicEventMapEffect(2, 0x20001), native: () => f.Region.MapEffect(2, 0x20001));
        for (var i = 0; i < 11; ++i) f.Effect(2 + i * .1, 45759);
        Check(f.Native.Visible(f.NativeViewer).Single().Cast.Origin == new Vector3(25, 0, -533),
            "MerchantsTale falling rows remain fixed world coordinates");
        f.Effect(4, 45759);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "MerchantsTale twelfth falling Effect clears");
        f.Frame(5, packet: new MechanicEventMapEffect(3, 0x20001), native: () => f.Region.MapEffect(3, 0x20001));
        f.Effect(6, 45759);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "MerchantsTale second cycle retains cumulative falling counter");
    }

    private static void MerchantsDevour()
    {
        foreach (var backwards in new[] { false, true })
            foreach (var cold in new[] { false, true })
            {
                using var f = MerchantsFixture(2, !cold);
                f.Change(1, a => a with { Rotation = .31f, Position = f.Center + Vector3.UnitX * 6,
                    Statuses = [new ReplayStatus(2195, (ushort)(backwards ? 0x3F8 : 0x3F9), 0, START.AddSeconds(30))] });
                if (cold) f.Change(1, a => a with { Cast = f.Spell(45589) });
                f.Frame(0);
                if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
                else { f.Change(1, a => a with { Cast = f.Spell(45589, 1) }); f.Frame(1); }
                Check(f.Native.Visible(f.NativeViewer).Count() == 2, "MerchantsTale Devour two locked ray-circle rectangles");
                f.Change(1, a => a with { Cast = null }); f.Frame(2);
                f.Effect(3, 45599);
                Check(f.Native.Visible(f.NativeViewer).Count() == 2, "MerchantsTale wrong Devour Effect does not consume");
                f.Effect(4, 45600); f.Effect(5, 45600); f.Effect(6, 45600);
                Check(!f.Native.Visible(f.NativeViewer).Any(), "MerchantsTale repeated valid Effect consumes FIFO head only");
            }
    }

    private static void MerchantsRings()
    {
        using var f = MerchantsFixture(2);
        f.Change(20, a => a with { Cast = f.Spell(48044) }); f.Frame(0);
        f.Change(20, a => a with { Cast = null }); f.Frame(1);
        var before = f.Native.Visible(f.NativeViewer).ToArray(); f.Frame(20);
        Check(f.Native.Visible(f.NativeViewer).SequenceEqual(before), "MerchantsTale concentric time cache");
        var at = 21d;
        foreach (var action in new uint[] { 48047,48045,48046,48047 })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at);
            f.Change(20, a => a with { Cast = null }); f.Frame(at + 1);
            at += 2;
        }
        Check(!f.Native.Visible(f.NativeViewer).Any(), "MerchantsTale four ring source stages finish");
    }

    private static void MerchantsBubblesTest()
    {
        using var f = MerchantsFixture(2);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4AD1, f.Center) with { RenderFlags = 0, Rotation = .3f });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4AD1, f.Center) with { RenderFlags = 1 });
        f.Actors.Add(Cll1Fixture.Actor(32, 0x4AD1, f.Center) with { RenderFlags = 0, EventState = 7 });
        f.Frame(0);
        Check(f.Native.Visible(f.NativeViewer).Count() == 1 && f.Native.Navigation(f.NativeViewer).Count() == 5,
            "MerchantsTale bubbles display capsule separate from four timed dangers and obstacle");
        f.Change(30, a => a with { Dead = true, Targetable = false, Position = f.Center + Vector3.UnitX * 3 }); f.Frame(1);
        Check(f.Native.Visible(f.NativeViewer).Count() == 1, "MerchantsTale bubble visibility ignores death targetability");
        f.Change(30, a => a with { RenderFlags = 1 }); f.Frame(2);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "MerchantsTale bubble render flag removes all channels");
    }

    private static void MerchantsTentaclesTest()
    {
        using var f = MerchantsFixture(2);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4B96, f.Center + Vector3.UnitX * 5) with { Rotation = .4f });
        f.Frame(0);
        f.Frame(1, packet: new MechanicEventIcon(599, 20, 20), native: () => f.Region.Icon(20, 599, 20));
        f.Change(30, a => a with { Position = f.Center + Vector3.UnitZ * 5, Rotation = 1 }); f.Frame(2);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(3);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4B96, f.Center - Vector3.UnitX * 7));
        f.Frame(4, packet: new MechanicEventIcon(599, 20, 20), native: () => f.Region.Icon(20, 599, 20));
        Check(f.Native.Visible(f.NativeViewer).Single().Cast.Origin == f.Center + Vector3.UnitZ * 5,
            "MerchantsTale tentacle cache holds original Actor across destroy same ID recreate and duplicate icon");
        f.Change(20, a => a with { Cast = f.Spell(45607, 5) }); f.Frame(5);
        f.Change(20, a => a with { Cast = f.Spell(45608, 6) }); f.Frame(6);
        f.Change(20, a => a with { Cast = null }); f.Frame(7);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "MerchantsTale tentacle Finish clears original actor cache");
    }

    private static void MerchantsReviewEdges()
    {
        foreach (var origin in new[] { Vector3.Zero, Vector3.UnitX * 30, Vector3.UnitX * 40, Vector3.UnitZ * -40 })
            foreach (var direction in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ })
            {
                var expected = Intersect.RayCircle(new WDir(origin.X, origin.Z), new WDir(direction.X, direction.Z), 30);
                Check(BozjaEncounter.MerchantsRayCircle(origin, direction, default) == expected,
                    "MerchantsTale source ray far root negative and no-intersection branches");
            }
        foreach (var index in new[] { 0, 2 })
        {
            using var f = MerchantsFixture(index);
            if (index == 0)
            {
                f.Change(20, a => a with { Cast = f.Spell(44261) });
                f.Change(100, a => a with { Position = f.Actors.Single(a => a.Id == 20).Position });
            }
            else
            {
                f.Actors.Add(Cll1Fixture.Actor(30, 0x4AD1, f.Center) with { RenderFlags = 0 });
                f.Change(100, a => a with { Position = f.Center });
            }
            f.Frame(0);
            var hints = new BossComponent.TextHints();
            foreach (var component in f.Source!.Components) component.AddHints(0, f.Viewer, hints);
            Check(hints.Select(h => h.Item1).SequenceEqual(f.Native.Hints(f.NativeViewer).Select(h => h.Text)),
                "MerchantsTale instance personal exaflare and voidzone hint text");
        }
    }
}
