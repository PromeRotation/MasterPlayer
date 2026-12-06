using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunGorai(Action<string, Action> run)
    {
        run("Gorai ordinary hot cold delayed raidwide and ordered components", GoraiOrdinary);
        run("Gorai flame split rotation quantization append and actual clear", GoraiFlames);
        run("Gorai thunder first two creations status history and cold replay", GoraiThunder);
        run("Gorai rotating and concentric cached queue finish mismatches", GoraiSequences);
        run("Gorai arena octagon duplicate retained maps and boundary oracle", GoraiArena);
        run("Gorai towers queued min max purgation AI replacement and damage", GoraiTowers);
        run("Gorai icon tankbuster original targets death and module priority", GoraiBaits);
        run("Gorai original enemy lists destroyed replacement append order", GoraiEnemyOrder);
    }

    private static CastrumFixture GoraiFixture(bool combat = true)
        => new(combat, alliance: RokkonGoraiCatalog.Definition) { ContentFinderOverride = 945 };

    private static void GoraiOrdinary()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = GoraiFixture(!cold);
            f.Change(20, a => a with { Cast = f.Spell(34048) }); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Source != null, "Gorai CFC945 module loaded");
            f.Change(20, a => a with { Cast = null }); f.Frame(1);
            f.Frame(30);
            Check(f.Native.Damage(f.NativeViewer).Any(), "Gorai delayed raidwide has no TTL or Finish clear");
            f.Effect(31, 34049);
            var at = 32d;
            foreach (var action in new uint[] { 34030, 34039, 34041, 34045, 34021 })
            {
                f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at);
                f.Change(20, a => a with { Cast = null }); f.Frame(at + .1); ++at;
            }
            f.Effect(40, 34513);
            Check(!f.Native.Damage(f.NativeViewer).Any(), "Gorai Biwa rest adds no speculative counter");
        }
    }

    private static void GoraiFlames()
    {
        using var f = GoraiFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1EB893, f.Center + new Vector3(2.123f, 0, -8.345f)) with { Rotation = .731f, Kind = 7 });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EB894, f.Center + new Vector3(-4.345f, 0, 9.123f)) with { Rotation = -.318f, Kind = 7 });
        f.Frame(1);
        f.Change(20, a => a with { Cast = f.Spell(34008, 2) }); f.Frame(2);
        f.Change(20, a => a with { Cast = null }); f.Frame(3);
        f.Change(30, a => a with { Position = a.Position + Vector3.UnitX, Dead = true });
        f.Change(20, a => a with { Cast = f.Spell(34009, 4) }); f.Frame(4);
        f.Change(20, a => a with { Cast = null }); f.Frame(5);
        f.Actors.RemoveAll(a => a.Id is 30 or 31); f.Frame(6);
        f.Frame(50);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "FlameAndSulphur") == 5, "Gorai snapshots append survive destroyed and time");
        f.Effect(51, 34013);
    }

    private static void GoraiThunder()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = GoraiFixture(!cold); f.Frame(0);
            for (var i = 0; i < 3; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x3F60, f.Center + new Vector3(i * 7.123f, 0, 3.231f)));
            f.Change(30, a => a with { Statuses = [new ReplayStatus(2970, 99, 20, START.AddSeconds(100))] });
            f.Frame(1);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(2); }
            f.Change(30, a => a with { Statuses = [] }); f.Frame(3);
            f.Change(31, a => a with { Statuses = [new ReplayStatus(2970, 1, 20, START.AddSeconds(100))] }); f.Frame(4);
            f.Effect(5, 34036);
            f.Actors.RemoveAll(a => a.Id is 30 or 31); f.Frame(6);
            f.Actors.Add(Cll1Fixture.Actor(33, 0x3F60, f.Center)); f.Frame(7);
            Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "Thundercall"), "Gorai effect preserves creation counter");
            f.Change(32, a => a with { Statuses = [new ReplayStatus(2970, 0, 20, START.AddSeconds(100))] }); f.Frame(8);
            f.Frame(100); f.Effect(101, 34037);
        }
    }

    private static void GoraiSequences()
    {
        using var f = GoraiFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(34043, 1) }); f.Frame(1);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(34042, 2) }); f.Frame(2);
        f.Frame(50);
        f.Change(20, a => a with { Cast = null }); f.Frame(51);
        f.Change(21, a => a with { Cast = null }); f.Frame(52);
        for (var i = 0; i < 10; ++i)
        {
            var at = 53 + i * 2d;
            f.Change(20, a => a with { Cast = f.Spell(34044, at, point: f.Center + Vector3.UnitX * 100) }); f.Frame(at);
            f.Change(20, a => a with { Cast = null }); f.Frame(at + .1);
        }
        f.Change(20, a => a with { Cast = f.Spell(34026, 80) }); f.Frame(80);
        f.Change(20, a => a with { Cast = null }); f.Frame(81);
        f.Change(20, a => a with { Cast = f.Spell(34028, 82, point: f.Center + Vector3.UnitX * 10) }); f.Frame(82);
        f.Change(20, a => a with { Cast = null }); f.Frame(83);
        f.Frame(100);
        foreach (var (action, at) in new[] { (34027u, 101d), (34028u, 103d) })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at);
            f.Change(20, a => a with { Cast = null }); f.Frame(at + .1);
        }
    }

    private static void GoraiMap(CastrumFixture f, byte index, uint state, double at)
        => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Native.MapEffect(index, state));

    private static void GoraiArena()
    {
        using var f = GoraiFixture(); f.Frame(0);
        var at = 1d;
        foreach (var (index, state) in new (byte, uint)[]
        {
            (0x3D, 0x20001), (0x3D, 0x200010), (0x3D, 0x200010), (0x3E, 0x200010),
            (0x3F, 0x200010), (0x40, 0x200010), (0x16, 0x20001), (0x3D, 0),
            (0x3D, 0), (0x3E, 0), (0x3F, 0), (0x40, 0),
        })
        {
            GoraiMap(f, index, state, at++);
            for (var x = 720f; x <= 762; x += .337f)
                for (var z = -211f; z <= -169; z += .371f)
                    Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                        $"Gorai arena source boolean topology {index:X}/{state:X}/{x:R}/{z:R}");
        }
    }

    private static void GoraiTowers()
    {
        using var f = GoraiFixture(); f.Frame(0);
        for (var i = 0; i < 8; ++i) GoraiMap(f, (byte)(0x1F + i), 0x20001, 1 + i);
        var expected = f.Source!.Components.OfType<GenericTowers>().Single().Towers;
        Check(expected.Select(t => (t.Position.ToVec3(), t.MinSoakers, t.MaxSoakers, t.Activation))
            .SequenceEqual(f.Native.GoraiTowers.Select(t => (t.Position, t.Min, t.Max, t.Activation))), "Gorai ordered tower min max clocks");
        f.Change(100, a => a with { Position = f.Native.GoraiTowers[0].Position }); f.Frame(10);
        f.Change(101, a => a with { Position = f.Native.GoraiTowers[0].Position }); f.Frame(11);
        for (var i = 0; i < 9; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center)
                with { Cast = f.Spell(i % 2 == 0 ? 34023u : 34024u, 12, total: 8 - i * .3f) });
        f.Frame(12);
        f.Change(100, a => a with { Position = f.Center }); f.Frame(13);
        Check(!f.Native.Damage(f.NativeViewer).Any(), "Gorai special center AI replaces tower prediction");
        f.Change(100, a => a with { Position = f.Native.GoraiTowers[0].Position }); f.Frame(14);
        for (var i = 0; i < 9; ++i) f.Change((ulong)(30 + i), a => a with { Cast = null });
        f.Frame(15);
        f.Effect(16, 34019);
        Check(f.Native.GoraiTowers.Count == 8, "Gorai BurstFail retains towers");
        for (var i = 0; i < 9; ++i) f.Effect(17 + i, 34018);
    }

    private static void GoraiBaits()
    {
        using var f = GoraiFixture(); f.Frame(0);
        for (var i = 0; i < 2; ++i)
            f.Frame(1 + i, packet: new MechanicEventIcon(344, (ulong)(100 + i), 100),
                native: () => f.Native.Icon(100, 344, (ulong)(100 + i)));
        f.Change(100, a => a with { Position = f.Center }); f.Frame(3);
        f.Change(20, a => a with { Cast = f.Spell(34047, 4) }); f.Frame(4);
        f.Change(20, a => a with { Cast = null }); f.Frame(5);
        f.Effect(6, 34047);
        f.Change(101, a => a with { Dead = true }); f.Frame(7);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3F5D, f.Center));
        f.Frame(8);
        Check(f.Native.TargetPriority(f.Actors.Single(a => a.Id == 30)) == 1
            && f.Native.TargetPriority(f.Actors.Single(a => a.Id == 1)) == 0, "Gorai white baboon target priority");
        Check(f.Native.GoraiDrawEnemies().Select(a => a.Actor.Id).SequenceEqual(new ulong[] { 1, 30 }), "Gorai only primary and baboon drawing");
    }

    private static void GoraiEnemyOrder()
    {
        using var f = GoraiFixture(); f.Frame(0);
        foreach (var (id, oid) in new (ulong, uint)[] { (30, 0x3F60), (31, 0x3F60), (40, 0x1EB893), (41, 0x1EB893), (50, 0x3F5D), (51, 0x3F5D) })
            f.Actors.Add(Cll1Fixture.Actor(id, oid, f.Center + Vector3.UnitX * (id % 7)) with { Rotation = .731f });
        f.Change(30, a => a with { Statuses = [new ReplayStatus(2970, 0, 20, START.AddSeconds(100))] });
        f.Change(20, a => a with { Cast = f.Spell(34009, 1) }); f.Frame(1);
        _ = f.Source!.Enemies(0x3F5D);
        _ = f.Native.GoraiDrawEnemies().ToArray();
        f.Change(20, a => a with { Cast = null }); f.Frame(2);
        f.Actors.RemoveAll(a => a.Id is 30 or 40 or 50); f.Frame(3);
        foreach (var (id, oid) in new (ulong, uint)[] { (32, 0x3F60), (42, 0x1EB893), (52, 0x3F5D) })
            f.Actors.Add(Cll1Fixture.Actor(id, oid, f.Center + Vector3.UnitX * (id % 7)) with { Rotation = -.318f });
        f.Frame(4);
        f.Change(31, a => a with { Statuses = [new ReplayStatus(2970, 0, 20, START.AddSeconds(100))] });
        f.Change(20, a => a with { Cast = f.Spell(34009, 5) }); f.Frame(5);
        Check(f.Native.GoraiDrawEnemies().Skip(1).Select(a => a.Actor.Id)
            .SequenceEqual(f.Source.Enemies(0x3F5D).Select(a => a.InstanceID)), "Gorai cached module enemy append order");
    }
}
