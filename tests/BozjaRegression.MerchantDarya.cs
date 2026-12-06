using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunMerchantDarya(Action<string, Action> run)
    {
        run("MerchantDarya ordinary actions hot cold constructor and HP0", DaryaStandardTest);
        run("MerchantDarya VFX exact cohorts original actors destruction FIFO NPC clock", DaryaEchoesTest);
        run("MerchantDarya Hydrofall Created AquaSpear destroyed Treasure animation and tides", DaryaAoesTest);
        run("MerchantDarya Exaflare rounding orientation Effect imminent only navigation", DaryaExaTest);
        run("MerchantDarya BigWave raw SDF balls clocks immune raw hint and geometry", DaryaWaveTest);
        run("MerchantDarya march duration status slots and SirenSphere channels Icon bait", DaryaMarchTest);
        run("MerchantDarya cold status march and immunity projected square marker", DaryaColdTest);
    }

    private static CastrumFixture DaryaFixture(bool combat = true)
        => new(combat, alliance: MerchantDaryaCatalog.Definition) { ContentFinderOverride = 1066 };

    private static void DaryaStandardTest()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = DaryaFixture(!cold); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Source != null, "Darya real CFC source module loaded");
            var at = 1d;
            foreach (var action in new uint[] { 45803, 47052, 45800, 45787 })
            {
                f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at);
                f.Change(20, a => a with { Cast = null }); f.Frame(at + .1);
                at += 1;
            }
            f.Change(1, a => a with { Hp = 0 }); f.Frame(at);
            Check(f.Native.Completed, "Darya HP0 trivial completion");
        }
    }

    private static void DaryaEchoesTest()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = DaryaFixture(!cold);
            PariAdd(f, 30, 0x4A90, f.Center + Vector3.UnitX * 5);
            PariAdd(f, 31, 0x4A90, f.Center - Vector3.UnitX * 5);
            PariAdd(f, 32, 0x4A91, f.Center);
            f.Change(1, a => a with { Cast = f.Spell(45772, 0, total: 6.5f) }); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            void Vfx(double at, uint id) => f.Frame(at, packet: new MechanicEventVfx(id, 0, 1),
                native: () => f.Region.TargetVfx(1, id));
            Vfx(1, 2741); Vfx(2, 2742);
            var visible = f.Native.Visible(f.NativeViewer).ToArray();
            Check(visible.Length == 2 && Math.Abs((visible[0].Cast.Activation - START).TotalSeconds - 10.6) < .000001,
                $"Darya NPC clock uses source +.3 without client extra.5: {visible[0].Cast.Activation:O}");
            f.Change(30, a => a with { Position = f.Center + Vector3.UnitZ * 7, Rotation = .8f }); f.Frame(3);
            Vfx(4, 2741);
            f.Actors.RemoveAll(a => a.Id == 30); f.Frame(5);
            PariAdd(f, 30, 0x4A90, f.Center + Vector3.UnitZ * 9); f.Frame(6);
            Vfx(7, 2741);
            for (var i = 0; i < 6; ++i)
            {
                f.Change(20, a => a with { Cast = f.Spell(i % 2 == 0 ? 45774u : 45775u, 8 + i) }); f.Frame(8 + i);
                f.Change(20, a => a with { Cast = null }); f.Frame(8.1 + i);
            }
            Check(!f.Native.Visible(f.NativeViewer).Any(), "Darya VFX queued cohorts preserve AOE after actor destruction");
        }
    }

    private static void DaryaAoesTest()
    {
        using var f = DaryaFixture(); f.Frame(0);
        PariAdd(f, 30, 0x1EBF1B, f.Center + Vector3.UnitX * 4);
        PariAdd(f, 31, 0x1EBF1C, f.Center - Vector3.UnitX * 8);
        PariAdd(f, 32, 0x1EBF1E, f.Center); f.Frame(1);
        f.Change(20, a => a with { Cast = f.Spell(45784, 2) }); f.Frame(2);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(3);
        f.Frame(4, packet: new MechanicEventEObjAnimation(31, 0x0010, 0x0020), native: () => f.Region.EAnim(31, 0x00100020));
        f.Change(20, a => a with { Cast = f.Spell(45794, 5) }); f.Frame(5);
        f.Effect(6, 45795); f.Effect(7, 45798);
        f.Actors.RemoveAll(a => a.Id == 32); f.Frame(8);
        f.Change(20, a => a with { Cast = f.Spell(45777, 9) }); f.Frame(9);
        f.Change(20, a => a with { Cast = null }); f.Frame(10);
        f.Change(20, a => a with { Cast = f.Spell(45779, 11) }); f.Frame(11);
        f.Change(20, a => a with { Cast = null }); f.Frame(12);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "Darya independent source end conditions clear correct lists");
    }

    private static void DaryaExaTest()
    {
        using var f = DaryaFixture(); f.Frame(0);
        f.Change(20, a => a with { Rotation = .4673f, Cast = f.Spell(45789, 1) with { Rotation = .8f } }); f.Frame(1);
        f.Tick(2);
        for (var i = 0; i < 5; ++i)
        {
            var first = f.Native.Visible(f.NativeViewer).First(a => a.Cast.Rule.Component == "CeaselessCurrent" && a.Danger);
            f.Change(20, a => a with { Position = first.Cast.Origin });
            f.Effect(3 + i, i == 0 ? 45789u : 45790u);
        }
        Check(!f.Native.Visible(f.NativeViewer).Any(), "Darya five actual Effects consume rounded Exaflare");
    }

    private static void DaryaWaveTest()
    {
        using var f = DaryaFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(45786, 1) with { Rotation = .3f } }); f.Frame(1);
        PariAdd(f, 30, 0x233C, f.Center + Vector3.UnitZ * 15);
        f.Change(30, a => a with { Cast = f.Spell(45787, 2) }); f.Frame(2);
        var native = f.Native.Navigation(f.NativeViewer).Single(z => z.Component == "BigWave");
        var geometry = native.Shape!.Resolve(f.Center, 0, null);
        Check(geometry.GetContours().Count > 0, "Darya BigWave converted contour includes mostly dangerous region");
        for (var x = f.Center.X - 20; x <= f.Center.X + 20; x += 1.27f)
            for (var z = f.Center.Z - 20; z <= f.Center.Z + 20; z += 1.39f)
                Check(geometry.Contains(new(x, 0, z), 0) == (native.Distance(x, z) == 0),
                    "Darya converted wave geometry exact raw boolean SDF");
        var direction = 36 * new Vector3((float)Math.Sin(.3f), 0, (float)Math.Cos(.3f));
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitZ * 15 - direction,
            Statuses = [new ReplayStatus(1209, 0, 100, START.AddSeconds(50)) { SlotIndex = 59 }] }); f.Frame(2.5);
        var hints = new BossComponent.TextHints();
        foreach (var component in f.Source!.Components) component.AddHints(0, f.Viewer, hints);
        Check(hints.Select(h => h.Item1).SequenceEqual(f.Native.Hints(f.NativeViewer).Select(h => h.Text))
            && hints.Any(h => h.Item1 == "About to be knocked into danger!"),
            "Darya raw landing warning persists under knockback immunity");
        f.Change(30, a => a with { Cast = null }); f.Frame(3);
        f.Change(20, a => a with { Cast = null }); f.Frame(4);
        Check(!f.Native.Navigation(f.NativeViewer).Any(), "Darya wave Finish cleanup");
    }

    private static void DaryaMarchTest()
    {
        using var f = DaryaFixture(); f.Frame(0);
        f.Change(100, a => a with { Statuses = [new ReplayStatus(2161, 0, 1, START.AddSeconds(20)) { SlotIndex = 5 }] }); f.Frame(1);
        var source = f.Source!.Components.OfType<GenericForcedMarch>().Single().ForcedMovements(f.Viewer);
        var rule = f.Native.ActiveRules.Single(r => r.Component == "AlluringOrder");
        var native = f.Native.DaryaMovements(f.NativeViewer, rule).ToArray();
        Check(source.Count == native.Length && source[0].to.ToVec3() == native[0].To,
            "Darya actual forward march 3s and no eight-second activation cutoff");
        PariAdd(f, 30, 0x4A93, f.Center + Vector3.UnitX * 7); f.Frame(2);
        f.Change(30, a => a with { Dead = true }); f.Frame(3);
        f.Frame(4, packet: new MechanicEventIcon(471, 100, 100), native: () => f.Region.Icon(100, 471, 100));
        f.Effect(5, 45802);
        f.Change(100, a => a with { Statuses = [] }); f.Frame(6);
    }

    private static void DaryaColdTest()
    {
        using var f = DaryaFixture(false);
        f.Change(100, a => a with { Statuses =
            [new ReplayStatus(2161, 0, 1, START.AddSeconds(20)) { SlotIndex = 5 },
             new ReplayStatus(1209, 0, 100, START.AddSeconds(50)) { SlotIndex = 59 }] });
        f.Change(20, a => a with { Cast = f.Spell(45786, 0) with { Rotation = 0 } }); f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        var march = f.Native.ActiveRules.Single(r => r.Component == "AlluringOrder");
        var wave = f.Native.ActiveRules.Single(r => r.Component == "BigWave");
        var expected = f.Source!.Components.OfType<GenericForcedMarch>().Single().ForcedMovements(f.Viewer);
        var actual = f.Native.DaryaMovements(f.NativeViewer, march).ToArray();
        Check(expected.Count == 1 && actual.Length == 1 && expected[0].to.ToVec3() == actual[0].To,
            "Darya cold AlluringOrder Created Start Status ordering preserved");
        Check(!f.Native.DaryaMovements(f.NativeViewer, wave).Any(), "Darya cold immune suppresses only actual movement");
        Check(f.Native.ForkedNormalAevisProjectedMarker(f.Center, f.Center + Vector3.UnitZ * 36) == f.Center + Vector3.UnitZ * 20,
            "Darya square projection reuses exact 20y source ray marker with unshortened line");
    }
}
