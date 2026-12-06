using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunMoko(Action<string, Action> run)
    {
        run("Moko ordinary paths grouped casts arena and explosion risk", MokoOrdinary);
        run("Moko Giri status order cache queue and Finish FIFO", MokoGiri);
        run("Moko Giri cold multiple casters preserve Start before status slots", MokoColdGiri);
        run("Moko spearmen timeline effect original snapshot and cached forecasts", MokoSpears);
        run("Moko Upwell branching first cast finish offsets and cached deadline", MokoUpwell);
        run("Moko Spiritflames original references duplicates and union order", MokoFlames);
        run("Moko YamaKagura directional movement unsafe landing and AI override", MokoKnockback);
    }
    private static CastrumFixture MokoFixture(int path = 0, bool combat = true)
        => new(combat, alliance: RokkonMokoCatalog.Definitions[path]) { ContentFinderOverride = 945 };
    private static void MokoTimeline(CastrumFixture f, double at, ulong actor, ushort id)
        => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actor, id), native: () => f.Region.PlayActionTimeline(actor, id));

    private static void MokoOrdinary()
    {
        for (var path = 0; path < 2; ++path)
        {
            using var f = MokoFixture(path, false); f.Frame(0);
            f.Change(20, a => a with { Cast = f.Spell(34221) }); f.Frame(.1);
            f.Change(1, a => a with { InCombat = true }); f.Frame(.2);
            f.Change(20, a => a with { Cast = null }); f.Frame(1);
            f.Frame(2, packet: new MechanicEventMapEffect(0x5B, 0x20001), native: () => f.Native.MapEffect(0x5B, 0x20001));
            var at = 3d;
            foreach (var rule in RokkonMokoCatalog.Definitions[path].Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide))
                foreach (var action in rule.Actions)
                {
                    f.Change(20, a => a with { Cast = f.Spell(action, at, point: f.Center + new Vector3(3.12f, 0, -7.43f)) }); f.Frame(at);
                    f.Change(20, a => a with { Cast = null }); f.Frame(at + .1); ++at;
                }
            for (var i = 0; i < 4; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center) with { Cast = f.Spell(34203, at) with { Rotation = i < 2 ? .3f : .7f } });
            f.Frame(at++);
            f.Change(30, a => a with { Cast = null }); f.Frame(at++);
            f.Change(31, a => a with { Cast = null }); f.Frame(at++);
        }
    }
    private static void MokoGiri()
    {
        foreach (var statusFirst in new[] { false, true })
        {
            using var f = MokoFixture(); f.Frame(0);
            var at = 1d;
            foreach (var param in new ushort[] { 0x248, 0x24A, 0x249, 0x24B })
            {
                void Status(ushort value) => f.Change(20, a => a with
                    { Statuses = [new ReplayStatus(2970, value, 1, START.AddSeconds(100))] });
                if (statusFirst) { Status(param); f.Frame(at++); }
                f.Change(20, a => a with { Cast = f.Spell(34187, at) with { Rotation = .32f } }); f.Frame(at++);
                Status(param); f.Frame(at++);
                Status((ushort)(param == 0x248 ? 0x24A : 0x248)); f.Frame(at++);
                f.Change(20, a => a with { Cast = null }); f.Frame(at++);
                f.Change(20, a => a with { Cast = f.Spell(34191, at) }); f.Frame(at++);
                f.Change(20, a => a with { Cast = null, Statuses = [] }); f.Frame(at++);
            }
        }
    }
    private static void MokoSpears()
    {
        using var f = MokoFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3F82, f.Center + new Vector3(2.14f, 0, 3.27f)) with { Rotation = .7f });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x3F83, f.Center + new Vector3(-2.4f, 0, -3.3f)) with { Rotation = -.8f });
        f.Frame(.5);
        MokoTimeline(f, 1, 30, 0x25E9); MokoTimeline(f, 1.1, 31, 0x25E9);
        foreach (var zone in f.Native.Navigation(f.NativeViewer).Where(z => z.Component.StartsWith("SpearmanOrders")))
        {
            var shape = f.Native.ConvertNavigation(zone, f.Center, f.Native.SampleRadius).Single();
            foreach (var back in new[] { -.47f, -.315f, -.1f, 0, 2.99f, 3.01f })
            {
                var point = zone.Origin + Vector3.UnitZ * back;
                Check(shape.Contains(point, 0) == (zone.Distance(point.X, point.Z) <= 0),
                    "Moko host spear preserves sub-cell rear edge");
            }
        }
        f.Frame(10); f.Frame(20);
        for (var i = 0; i < 19; ++i)
        {
            var oid = i % 2 == 0 ? 0x3F82u : 0x3F83u;
            var actor = oid == 0x3F82 ? 30UL : 31UL;
            var component = oid == 0x3F82 ? "SpearmanOrdersFast" : "SpearmanOrdersSlow";
            var lines = ((Exaflare)f.Source!.Components.Single(c => c.GetType().Name == component)).Lines;
            if (lines.Count == 0) continue;
            var position = lines[0].Next;
            f.Change(actor, a => a with { Position = position.ToVec3() }); f.Frame(21 + 2 * i);
            f.Frame(21.1 + 2 * i, packet: new MechanicEventActionEffect(actor, 1, oid == 0x3F82 ? 34199u : 34514u, 1, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(actor, oid == 0x3F82 ? 34199u : 34514u, 1));
        }
    }
    private static void MokoColdGiri()
    {
        using var f = MokoFixture(combat: false);
        f.Change(20, a => a with { Cast = f.Spell(34187, 0, point: f.Center + Vector3.UnitX * 8),
            Statuses = [new ReplayStatus(2970, 0x249, 1, START.AddSeconds(30))] });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with
        {
            Cast = f.Spell(34188, 0, total: 8, point: f.Center - Vector3.UnitX * 7) with { Rotation = 1.2f },
            Statuses = [new ReplayStatus(2970, 0x24A, 1, START.AddSeconds(30))],
        });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        f.Change(20, a => a with { Cast = null }); f.Frame(2);
        f.Change(21, a => a with { Cast = null }); f.Frame(3);
    }
    private static void MokoUpwell()
    {
        using var f = MokoFixture(); f.Frame(0);
        var at = 1d;
        foreach (var z in new[] { 530f, 540f, 550f, 539.7f })
        {
            f.Change(20, a => a with { Position = new(-700, 0, z), Cast = f.Spell(34207, at) with { Rotation = .4f } }); f.Frame(at++);
            f.Change(20, a => a with { Cast = null }); f.Frame(at++);
        }
        f.Frame(40);
        var lines = ((Exaflare)f.Source!.Components.Single(c => c.GetType().Name == "UpwellRest")).Lines;
        for (var i = 0; i < 8 && lines.Count != 0; ++i)
        {
            var position = lines[0].Next.ToVec3();
            var angle = lines[0].Rotation;
            f.Change(20, a => a with { Position = position, Rotation = angle.Rad, Cast = f.Spell(34208, 41 + 2*i) });
            f.Frame(41 + 2*i);
            f.Change(20, a => a with { Cast = null }); f.Frame(42 + 2*i);
        }
    }
    private static void MokoFlames()
    {
        using var f = MokoFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3F87, f.Center + Vector3.UnitZ) with { Rotation = .7f }); f.Frame(.5);
        MokoTimeline(f, 1, 30, 0x1E46); MokoTimeline(f, 2, 30, 0x1E46);
        f.Change(30, a => a with { Position = f.Center + Vector3.UnitX * 4, Rotation = -.3f, Dead = true }); f.Frame(3);
        MokoTimeline(f, 4, 30, 0x1E3C);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(5);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3F87, f.Center - Vector3.UnitZ * 2)); f.Frame(6);
        MokoTimeline(f, 7, 30, 0x1E3C);
        MokoTimeline(f, 8, 30, 0x1E46);
    }
    private static void MokoKnockback()
    {
        using var f = MokoFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(34210, 1) }); f.Frame(1);
        foreach (var z in new[] { -10f, 0, 6.99f, 7.01f, 25f, 41f })
        {
            f.Change(100, a => a with { Position = f.Center + new Vector3(1, 0, z) }); f.Frame(2 + (z + 10) / 100);
        }
        f.Change(100, a => a with { Position = f.Center, Statuses = [new ReplayStatus(1209, 0, 100, START.AddSeconds(20))] });
        f.Frame(3);
        Check(!f.Native.MokoMovements(f.NativeViewer).Any(), "Moko immune movement filtered");
        Check(f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "YamaKagura"), "Moko immune custom AI retained");
        f.Change(20, a => a with { Cast = null }); f.Frame(4);
    }
}
