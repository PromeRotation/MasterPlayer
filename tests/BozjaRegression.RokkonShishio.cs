using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunShishio(Action<string, Action> run)
    {
        run("Shishio ordinary hot cold grouped AOEs charges and danger colors", ShishioOrdinary);
        run("Shishio arena contraction exact clipped circle and square reset", ShishioArena);
        run("Shishio focused quicksand status clock cache restore and sprint intent", ShishioFocus);
        run("Shishio Reisho hints stay active while display and AI gate at twenty", ShishioGhosts);
        run("Shishio Rokujo original clouds reverse chain snapshots and FIFO", ShishioClouds);
        run("Shishio icon original targets effect queue and dead target", ShishioBaits);
    }

    private static CastrumFixture ShishioFixture(bool combat = true)
        => new(combat, alliance: RokkonShishioCatalog.Definition) { ContentFinderOverride = 945 };

    private static void ShishioMap(CastrumFixture f, byte index, uint state, double at)
        => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Native.MapEffect(index, state));

    private static void ShishioOrdinary()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = ShishioFixture(!cold);
            f.Change(20, a => a with { Cast = f.Spell(33751) }); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            f.Change(20, a => a with { Cast = null }); f.Frame(1);
            var at = 2d;
            foreach (var action in RokkonShishioCatalog.Definition.Rules
                .Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Charge or BozjaRuleKind.Raidwide)
                .SelectMany(r => r.Actions))
            {
                f.Change(20, a => a with { Cast = f.Spell(action, at, point: f.Center + new Vector3(7.13f, 0, -12.43f)) }); f.Frame(at);
                f.Change(20, a => a with { Cast = null }); f.Frame(at + .1); ++at;
            }
        }
        using var groups = ShishioFixture(); groups.Frame(0);
        for (var i = 0; i < 9; ++i)
            groups.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, groups.Center)
                with { Cast = groups.Spell(i % 2 == 0 ? 33763u : 33764u, 1, total: 10 - i * .1f) });
        groups.Frame(1);
        for (var i = 0; i < 9; ++i) groups.Change((ulong)(30 + i), a => a with { Cast = null });
        groups.Frame(2);
    }

    private static void ShishioArena()
    {
        using var f = ShishioFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(33751, 1) }); f.Frame(1);
        f.Change(20, a => a with { Cast = null }); f.Frame(2);
        ShishioMap(f, 0x64, 0x20001, 3);
        Check(f.Native.SampleRadius == 19.5f, "Shishio circle is clipped at half19.5");
        for (var x = -61f; x < -19; x += .137f)
            for (var z = -321f; z < -279; z += .151f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0), "Shishio source circle boolean boundary");
        ShishioMap(f, 0x64, 0x80004, 4);
        Check(f.Native.SampleRadius == 20, "Shishio square reset");
    }

    private static void ShishioFocus()
    {
        using var f = ShishioFixture(); f.Frame(0);
        var at = 1d;
        foreach (var index in new byte[] { 0x65, 0x66, 0x67, 0x68 })
        {
            ShishioMap(f, index, 0x20001, at++);
            f.Change(100, a => a with { Statuses = [new ReplayStatus(567, 1, 20, START.AddSeconds(at + 10))] });
            f.Frame(at++);
            f.Change(20, a => a with { Cast = f.Spell(33772, at) }); f.Frame(at++);
            var zone = f.Native.Navigation(f.NativeViewer).Single(z => z.Component == "FocusedTremorYokiUzu");
            var shape = f.Native.ConvertNavigation(zone, f.Center, f.Native.SampleRadius).Single();
            for (var x = -20f; x <= 20; x += 1.3f)
                for (var z = -20f; z <= 20; z += 1.7f)
                {
                    var point = f.Center + new Vector3(x, 0, z);
                    Check(shape.Contains(point, 0) == (zone.Distance(point.X, point.Z) <= 0), "Shishio host quicksand exact predicate");
                }
            Check(shape.IntersectsSegment(f.Center - Vector3.UnitX * 25, f.Center + Vector3.UnitX * 25, 0),
                "Shishio quicksand crossing segment");
            Check(shape.GetContours().Count != 0, "Shishio complement contours retained");
            var ai = new AIHints();
            f.Source!.Components.Single(c => c.GetType().Name == "FocusedTremorYokiUzu")
                .AddAIHints(0, f.Viewer, default, ai);
            Check((ai.ActionsToExecute.Entries.Count != 0) == f.Native.ShishioSprintIntent(f.NativeViewer), "Shishio Sprint intent only");
            f.Change(20, a => a with { Cast = null }); f.Frame(at++);
            ShishioMap(f, index, 0x80004, at++);
        }
        ShishioMap(f, 0x65, 0x20001, at++);
        ShishioMap(f, 0x01, 0x20001, at++);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "FocusedTremorYokiUzu"), "Shishio unrelated active map clears focused view");
    }

    private static void ShishioGhosts()
    {
        using var f = ShishioFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3F47, f.Center + new Vector3(.23f, 0, 5.18f)) with { Rotation = .71f });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x3F42, f.Center + new Vector3(7.13f, 0, -2.34f)) with { Rotation = -.48f });
        f.Frame(1);
        Check(!f.Native.ShishioGhostOutput, "Shishio ghost initial display/AI hidden");
        f.Change(20, a => a with { Cast = f.Spell(34604, 2) }); f.Frame(2);
        f.Change(20, a => a with { Cast = null }); f.Frame(3);
        f.Change(30, a => a with { Dead = true, Position = f.Center }); f.Frame(4);
        for (var i = 0; i < 21; ++i)
        {
            f.Effect(5 + i, 33778);
            Check(f.Native.ShishioGhostOutput == (i != 19), "Shishio exact equality20 gate");
        }
        f.Effect(27, 33780);
        Check(!f.Native.ShishioGhostOutput, "Shishio Vortex resets gate");
        f.Actors.RemoveAll(a => a.Id == 31); f.Frame(28);
        Check(f.Native.Visible().Any(a => a.Cast.Rule.Component == "Levinburst"), "Shishio created burst snapshot survives original destroyed");
        f.Effect(29, 33767);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(30);
    }

    private static void ShishioClouds()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = ShishioFixture(!cold); f.Frame(0);
            Vector3[] offsets = [new(0, 0, 4), new(3, 0, -4), new(8, 0, -8), new(12, 0, -8),
                new(16, 0, -8), new(20, 0, -8), new(27, 0, -8), new(-30, 0, -30)];
            for (var i = 0; i < offsets.Length; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x3F41, f.Center + offsets[i]));
            f.Change(20, a => a with { Cast = f.Spell(33757, 1) }); f.Frame(1);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(2); }
            f.Change(20, a => a with { Cast = null }); f.Frame(3);
            f.Change(20, a => a with { Cast = f.Spell(34726, 4) }); f.Frame(4);
            f.Change(20, a => a with { Cast = null }); f.Frame(5);
            f.Actors.RemoveAll(a => a.Id == 37); f.Frame(6);
            f.Actors.Add(Cll1Fixture.Actor(38, 0x3F41, f.Center)); f.Frame(7);
            f.Frame(8, packet: new MechanicEventActionEffect(38, 1, 33754, 1, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(38, 33754, 1));
            f.Change(20, a => a with { Cast = f.Spell(34725, 9) }); f.Frame(9);
            f.Change(20, a => a with { Cast = null }); f.Frame(10);
            f.Frame(100);
            for (var i = 0; i < 12; ++i)
            {
                var at = 101 + 2 * i;
                f.Change(20, a => a with { Cast = f.Spell((uint)(33758 + i % 3), at) }); f.Frame(at);
                f.Change(20, a => a with { Cast = null }); f.Frame(at + .1);
            }
        }
    }

    private static void ShishioBaits()
    {
        using var f = ShishioFixture(); f.Frame(0);
        for (var i = 0; i < 2; ++i)
            f.Frame(1 + i, packet: new MechanicEventIcon(471, (ulong)(100 + i), 100),
                native: () => f.Native.Icon(100, 471, (ulong)(100 + i)));
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitZ * 5 }); f.Frame(3);
        f.Change(20, a => a with { Cast = f.Spell(33782, 4) }); f.Frame(4);
        f.Change(20, a => a with { Cast = null }); f.Frame(5);
        f.Effect(6, 33782);
        f.Change(101, a => a with { Dead = true }); f.Frame(7);
    }
}
