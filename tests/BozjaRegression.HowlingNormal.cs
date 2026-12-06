using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunHowlingNormal(Action<string, Action> run)
    {
        run("HowlingNormal source standard casts cold finish and parameters", HowlingStandard);
        run("HowlingNormal source grouped six sorting max visibility and risky colors", HowlingGroups);
        run("HowlingNormal source arena shrink duplicate pillars third fourth and restore", HowlingArena);
        run("HowlingNormal source cone overwrite locked center direction and watched Finish", HowlingCone);
        run("HowlingNormal source Towerfall first three hidden FIFO cross caster Finish", HowlingFalls);
        run("HowlingNormal source Tremors icons actor reference empty effects fifth clear", HowlingTremors);
        run("HowlingNormal source rectangular shared tank roles dynamic original references", HowlingTank);
    }

    private static CastrumFixture HowlingFixture(bool combat = true)
        => new(combat, alliance: HowlingNormalCatalog.Definition) { ContentFinderOverride = 1025 };
    private static void HowlingMap(CastrumFixture f, double at, byte index, uint state)
        => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));
    private static void HowlingIcon(CastrumFixture f, double at, ulong actor)
        => f.Frame(at, packet: new MechanicEventIcon(316, 102, actor), native: () => f.Region.Icon(actor, 316, 102));

    private static void HowlingStandard()
    {
        foreach (var rule in HowlingNormalCatalog.Definition.Rules.Where(r => r.Kind != BozjaRuleKind.Artillery))
            foreach (var aid in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = HowlingFixture(!cold);
                    BomberStart(f, 0, aid, point: new(105, 0, 98));
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = new(95, 0, 103), Rotation = -1 }); f.Frame(2);
                    f.Effect(3, aid); f.Frame(20); BomberFinish(f, 21);
                }
    }

    private static void HowlingGroups()
    {
        foreach (var action in new uint[] { 43388, 41861 })
        {
            using var f = HowlingFixture(); f.Frame(0);
            for (var i = 0; i < 7; ++i)
            {
                var id = (ulong)(30 + i);
                f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, f.Center));
                BomberStart(f, 1 + i, action, id, total: 20 - i * 2);
            }
            for (var i = 0; i < 7; ++i) BomberFinish(f, 20 + i, (ulong)(30 + i));
        }
    }

    private static void HowlingArena()
    {
        foreach (var indices in new byte[][] { [8, 11, 14], [14, 19, 23], [10, 16, 25] }
            .Concat(Enumerable.Range(8, 18).Select(i => new[] { (byte)i, (byte)i, (byte)i })))
        {
            using var f = HowlingFixture(); f.Frame(0);
            void CompareArena()
            {
                Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, "Howling exact recentered arena");
                for (var x = 82f; x <= 118; x += .29f)
                    for (var z = 82f; z <= 118; z += .31f)
                        Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                            $"Howling source arena at {x:R},{z:R}");
                foreach (var contour in f.Native.Arena.GetContours())
                    foreach (var point in contour)
                        foreach (var offset in new Vector3[] { Vector3.Zero, new(.00001f, 0, 0), new(-.00001f, 0, 0),
                            new(0, 0, .00001f), new(0, 0, -.00001f) })
                        {
                            var sample = point + offset;
                            Check(f.Source.Arena.InBounds(new(sample.X, sample.Z)) == f.Native.Arena.Contains(sample, 0),
                                $"Howling exact polygon and hole vertex boundary {sample}");
                        }
            }
            CompareArena();
            HowlingMap(f, 1, 0, 0x200010);
            f.Frame(20); HowlingMap(f, 21, 0, 0x20001); CompareArena();
            for (var i = 0; i < 3; ++i) { HowlingMap(f, 22 + i, indices[i], 0x20001); CompareArena(); }
            var third = f.Native.Arena;
            HowlingMap(f, 26, 9, 0x20001); CompareArena();
            Check(ReferenceEquals(third, f.Native.Arena), "Howling fourth pillar does not rebuild bounds");
            HowlingMap(f, 27, 8, 0x200004); CompareArena();
            HowlingMap(f, 28, 0, 0x200010);
            HowlingMap(f, 29, 0, 0x20001);
            HowlingMap(f, 30, 8, 0x200004); CompareArena();
        }
        using var shifted = HowlingFixture(); shifted.Frame(0);
        for (var i = 0; i < 3; ++i) HowlingMap(shifted, i + 1, 8, 0x20001);
        var retainedCenter = shifted.Native.Center;
        Check(retainedCenter != new Vector3(100, 0, 100), "Howling repeated north pillar shifts source bounds center");
        HowlingMap(shifted, 4, 0, 0x20001);
        HowlingMap(shifted, 5, 8, 0x200004);
        Check(shifted.Native.Center == retainedCenter, "Howling direct shrink and guarded restore retain old center");
        for (var x = 82f; x <= 118; x += .11f)
            for (var z = 82f; z <= 118; z += .13f)
                Check(shifted.Source!.Arena.InBounds(new(x, z)) == shifted.Native.Arena.Contains(new(x, 0, z), 0),
                    $"Howling shifted EndArena at {x:R},{z:R}");
    }

    private static void HowlingCone()
    {
        using var f = HowlingFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
        BomberStart(f, 1, 43383, point: new(110, 0, 98));
        BomberFinish(f, 2);
        f.Effect(3, 43386);
        HowlingMap(f, 4, 8, 0x20001); HowlingMap(f, 5, 11, 0x20001); HowlingMap(f, 6, 14, 0x20001);
        BomberStart(f, 7, 41841, 30, point: new(91, 0, 108)); BomberFinish(f, 8, 30);
        f.Frame(30);
        BomberStart(f, 31, 43386); BomberFinish(f, 32);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "WolvesReignCone"), "Howling watched cone Finish clears latest prediction");
    }

    private static void HowlingFalls()
    {
        using var f = HowlingFixture(); f.Frame(0);
        for (var i = 0; i < 6; ++i)
        {
            var actor = (ulong)(30 + i);
            f.Actors.Add(Cll1Fixture.Actor(actor, 0x233C, f.Center + Vector3.UnitX * i));
            BomberStart(f, 1 + i, 43317, actor);
        }
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "Towerfall") == 3, "Howling only three Towerfall predictions visible");
        for (var i = 0; i < 6; ++i) BomberFinish(f, 10 + i, (ulong)(30 + i));
        f.Effect(16, 43315);
        for (var i = 0; i < 6; ++i) { BomberStart(f, 17 + i * 2, 43315); BomberFinish(f, 18 + i * 2); }
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "Towerfall"), "Howling cross caster Finish drains hidden FIFO");
    }

    private static void HowlingTremors()
    {
        using var f = HowlingFixture(); f.Frame(0);
        f.Effect(1, 42211); f.Effect(2, 42211);
        HowlingIcon(f, 3, 100); HowlingIcon(f, 4, 101); HowlingIcon(f, 5, 100);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitZ * 4 }); f.Frame(6);
        f.Effect(7, 42211); f.Effect(8, 42211); f.Effect(9, 42211);
        Check(!f.Native.Casts.Any(c => c.Rule.Component == "TrackingTremors"), "Howling fifth Effect includes empty queue casts and clears all icons");
        HowlingIcon(f, 10, 102);
        for (var i = 0; i < 5; ++i) f.Effect(11 + i, 42211);
    }

    private static void HowlingTank()
    {
        using var f = HowlingFixture();
        f.Change(100, a => a with { ClassJob = 19, Position = f.Center });
        f.Change(101, a => a with { ClassJob = 21, Position = f.Center + Vector3.UnitZ * 5 });
        f.Change(102, a => a with { ClassJob = 24, Position = f.Center + Vector3.UnitX * 10 }); f.Frame(0);
        BomberStart(f, 1, 41869);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 5 });
        f.Change(20, a => a with { Position = f.Center - Vector3.UnitZ * 4 }); f.Frame(2);
        f.Effect(3, 41869); BomberFinish(f, 4);
        BomberStart(f, 5, 41869, target: 999); BomberFinish(f, 6);
    }
}
