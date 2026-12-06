using System.Numerics;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunMerchantPari(Action<string, Action> run)
    {
        run("MerchantPari ordinary actions hot cold actual source activation", MerchantPariStandard);
        run("MerchantPari Carpet Untether target clock FIFO missing actor", MerchantPariCarpet);
        run("MerchantPari Wheel repeated alternate icons persistent starting side", MerchantPariWheel);
        run("MerchantPari Gale four dimensional motion original generation and clear tracking", MerchantPariGale);
        run("MerchantPari StrongWind Rest only and Weaves original actors round", MerchantPariWeaves);
        run("MerchantPari Destroy synthetic Untether before Finish and same ID generation", MerchantPariDestroyed);
    }

    private static CastrumFixture PariFixture(bool combat = true)
        => new(combat, alliance: MerchantPariCatalog.Definition) { ContentFinderOverride = 1066 };

    private static void PariAdd(CastrumFixture f, ulong id, uint oid, Vector3 position)
        => f.Actors.Add(new() { Id = id, Oid = oid, Kind = 2, SubKind = 5, Position = position, Hp = 1000, Targetable = true });

    private static void MerchantPariStandard()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = PariFixture(!cold);
            f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Source != null, "Pari actual CFC1066 source discovered");
            var at = 1d;
            foreach (var rule in f.Native.Definition.Rules.Where(r => r.Kind != BozjaRuleKind.CastCounter))
                foreach (var action in rule.Actions)
                {
                    f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at);
                    f.Change(20, a => a with { Cast = null }); f.Frame(at + .1);
                    at += 1;
                }
            f.Change(1, a => a with { Hp = 0 }); f.Frame(at);
            Check(f.Native.Completed, "Pari default trivial phase HP0");
        }
    }

    private static void MerchantPariCarpet()
    {
        using var f = PariFixture(); f.Frame(0);
        PariAdd(f, 30, 0x4A75, f.Center + Vector3.UnitZ * 8);
        PariAdd(f, 31, 0x4A75, f.Center + Vector3.UnitX * 9);
        f.Frame(.1);
        for (var i = 0; i < 3; ++i)
        {
            f.Change(30, a => a with { Tethers = [new ReplayTether(355, 31)] }); f.Frame(1 + i * 2);
            f.Change(31, a => a with { Position = f.Center + new Vector3(i * 4 + 1, 0, i * 3 + 2) });
            f.Change(30, a => a with { Tethers = [] }); f.Frame(2 + i * 2);
        }
        var aoes = f.Native.Visible(f.NativeViewer).ToArray();
        Check(aoes.Length == 4 && aoes[0].Cast.Activation == START.AddSeconds(11.25d)
            && aoes[3].Cast.Activation == START.AddSeconds(18d), "Pari first untether +9.25 and third donut +2.75");
        f.Change(20, a => a with { Cast = f.Spell(45424, 7) }); f.Frame(7);
        f.Change(20, a => a with { Cast = null }); f.Frame(8);
        f.Tick(50);
        Check(f.Native.Visible(f.NativeViewer).Count() == 3, "Pari actual Finish consumes one with no TTL");
        f.Change(30, a => a with { Tethers = [new ReplayTether(355, 999)] }); f.Frame(51);
        f.Change(30, a => a with { Tethers = [] }); f.Frame(52);
        Check(f.Native.Visible(f.NativeViewer).Count() == 3, "Pari missing Untether target skipped");
        f.Change(20, a => a with { Cast = f.Spell(45446, 53) }); f.Frame(53);
        f.Change(20, a => a with { Cast = null }); f.Frame(54);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "Pari SunCirclet clears all");
    }

    private static void MerchantPariWheel()
    {
        foreach (var left in new[] { false, true })
        {
            using var f = PariFixture(); f.Frame(0);
            f.Change(20, a => a with { Cast = f.Spell(left ? 45919u : 45918u, .1) }); f.Frame(.1);
            f.Change(20, a => a with { Cast = null }); f.Frame(.2);
            var at = 1d;
            foreach (var icon in new uint[] { 624, 624, 625, 644, 644, 645 })
            {
                f.Frame(at, packet: new MechanicEventIcon(icon, 20, 20), native: () => f.Region.Icon(20, icon, 20));
                at += 1;
            }
            Check(f.Native.Visible(f.NativeViewer).Count() == 1, "Pari only first wheel displayed");
            for (var i = 0; i < 6; ++i) f.Effect(at++, (uint)(45455 + i % 4));
            f.Frame(at++, packet: new MechanicEventIcon(645, 20, 20), native: () => f.Region.Icon(20, 645, 20));
            f.Effect(at++, 45455);
            Check(!f.Native.Visible(f.NativeViewer).Any(), "Pari wheel empties and restarts with prior left/right");
        }
    }

    private static void MerchantPariDestroyed()
    {
        using var f = PariFixture(); f.Frame(0);
        PariAdd(f, 30, 0x4A75, f.Center);
        PariAdd(f, 31, 0x4A75, f.Center + Vector3.UnitZ * 8);
        f.Change(30, a => a with { Tethers = [new ReplayTether(355, 31)] }); f.Frame(1);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(2);
        Check(f.Native.Visible(f.NativeViewer).Count() == 1, "Pari Destroy emits old Untether while target still present");
        PariAdd(f, 30, 0x4A75, f.Center + Vector3.UnitX);
        f.Change(30, a => a with { Tethers = [new ReplayTether(355, 31)], Cast = f.Spell(45424, 3) }); f.Frame(3);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(4);
        Check(f.Native.Visible(f.NativeViewer).Count() == 1, "Pari Destroy appends before synthetic Finish consumes oldest");
    }

    private static void MerchantPariGale()
    {
        using var f = PariFixture(); f.Frame(0);
        PariAdd(f, 30, 0x4A6A, f.Center + Vector3.UnitZ * 10);
        PariAdd(f, 31, 0x4A6A, f.Center + Vector3.UnitX * 12);
        PariAdd(f, 32, 0x4A88, f.Center);
        f.Frame(.1);
        f.Change(30, a => a with { Cast = f.Spell(45513, 1) });
        f.Change(31, a => a with { Cast = f.Spell(45513, 1) }); f.Frame(1);
        f.Change(32, a => a with { Cast = f.Spell(45514, 2), Rotation = .2f }); f.Frame(2);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "Pari rotation movement keeps circles hidden");
        f.Change(32, a => a with { Position = a.Position + Vector3.UnitY }); f.Frame(3);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "Pari Y motion keeps tracking");
        f.Frame(4);
        Check(f.Native.Visible(f.NativeViewer).Count() == 1, "Pari stationary bird clips only killed sprite");
        f.Change(32, a => a with { Cast = null }); f.Frame(5);
        f.Change(32, a => a with { Cast = f.Spell(45514, 6), Rotation = .3f }); f.Frame(6);
        f.Effect(7, 45513, 30);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "Pari effect clear preserves tracking transition");
        f.Change(30, a => a with { Cast = null }); f.Frame(8);
        f.Change(30, a => a with { Cast = f.Spell(45513, 9) }); f.Frame(9);
        f.Frame(10, packet: new MechanicEventPlayActionTimeline(32, 0x1E39),
            native: () => f.Region.PlayActionTimeline(32, 0x1E39));
    }

    private static void MerchantPariWeaves()
    {
        using var f = PariFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(46755, 1), Rotation = .73f }); f.Frame(1);
        f.Effect(2, 45508);
        Check(f.Native.Visible(f.NativeViewer).Count() == 4, "Pari StrongWind First does not consume");
        for (var i = 0; i < 4; ++i) f.Effect(3 + i, 45509);
        f.Change(20, a => a with { Cast = f.Spell(45502, 7) }); f.Frame(7);
        PariAdd(f, 30, 0x4A69, f.Center + Vector3.UnitX * 10);
        PariAdd(f, 31, 0x4A74, f.Center + Vector3.UnitX * 10);
        PariAdd(f, 32, 0x4A74, f.Center + new Vector3(3.5f, 0, 2.5f));
        PariAdd(f, 33, 0x4A74, f.Center - Vector3.UnitX * 10); f.Frame(8);
        f.Frame(9, packet: new MechanicEventPlayActionTimeline(30, 0x11D3),
            native: () => f.Region.PlayActionTimeline(30, 0x11D3));
        for (ulong id = 31; id <= 33; ++id)
        {
            f.Change(id, a => a with { Cast = f.Spell(45504, id - 21) }); f.Frame(id - 21);
        }
        f.Change(20, a => a with { Cast = f.Spell(45506, 13) }); f.Frame(13);
        Check(f.Native.Visible(f.NativeViewer).Count() == 2, "Pari last unmatched carpet replaces safe carpet");
        f.Actors.RemoveAll(a => a.Id == 32); f.Frame(14);
        PariAdd(f, 32, 0x4A74, f.Center); f.Frame(15);
        f.Change(31, a => a with { Position = f.Center + new Vector3(2.5f, 0, -2.5f) }); f.Frame(16);
        f.Change(20, a => a with { Cast = f.Spell(45547, 17) }); f.Frame(17);
        f.Change(20, a => a with { Cast = null }); f.Frame(18);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "Pari BurningGleamShort clears all weave state");
    }
}
