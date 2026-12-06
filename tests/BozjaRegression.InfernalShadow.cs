using System.Numerics;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunInfernalShadow(Action<string, Action> run)
    {
        run("InfernalShadow source standard parameters cold casts locked geometry Finish", InfernalStandard);
        run("InfernalShadow source SpreadingFire Finish order duplicates axis tolerance and overdue", InfernalConcentric);
        run("InfernalShadow source cleave sorted equal clocks cross caster FIFO hidden promotion", InfernalCleaves);
        run("InfernalShadow source CrimsonStreak quantized origin raw direction all Risky", InfernalCharges);
        run("InfernalShadow source Eruption2 strict one second groups equal clock sorting", InfernalEruptions);
        run("InfernalShadow source Hellfire float delay Effect and QTE hints Hp one", InfernalQte);
        run("InfernalShadow source overlapping queues unrelated Finish and cached enemy order", InfernalOverlap);
    }

    private static CastrumFixture InfernalFixture(bool combat = true)
        => new(combat, alliance: InfernalShadowCatalog.Definition) { ContentFinderOverride = 959 };

    private static void InfernalStart(CastrumFixture f, double at, uint action, ulong actor = 20,
        float total = 5, Vector3? point = null)
    {
        f.Change(actor, a => a with { Cast = f.Spell(action, at, total, point) });
        f.Frame(at);
    }

    private static void InfernalFinish(CastrumFixture f, double at, ulong actor = 20)
    {
        f.Change(actor, a => a with { Cast = null });
        f.Frame(at);
    }

    private static void InfernalStandard()
    {
        foreach (var action in new uint[] { 35044, 35054, 36051, 34792, 35048, 35038, 36050, 35088, 35090, 36052 })
            foreach (var cold in new[] { false, true })
            {
                using var f = InfernalFixture(!cold);
                InfernalStart(f, 0, action, point: new(8.7f, 0, 2.3f));
                if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                f.Change(20, a => a with { Position = new(-4.3f, 0, 9.1f), Rotation = -1 });
                f.Frame(2);
                f.Frame(10);
                f.Effect(10.1, action);
                InfernalFinish(f, 10.2);
            }
    }

    private static void InfernalConcentric()
    {
        using var f = InfernalFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center)); f.Frame(.1);
        InfernalStart(f, 1, 36247);
        InfernalStart(f, 1.1, 36247, 30);
        f.Effect(2, 36247);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "SpreadingFire") == 2, "Infernal rings Effect does not advance");
        InfernalFinish(f, 3);
        InfernalStart(f, 4, 36249);
        InfernalFinish(f, 5);
        InfernalStart(f, 6, 36248, point: new(1, 0, 1));
        InfernalFinish(f, 7);
        InfernalStart(f, 8, 36249);
        InfernalFinish(f, 9);
        InfernalStart(f, 10, 36250);
        InfernalFinish(f, 11);
        f.Frame(40);
        InfernalFinish(f, 41, 30);
        for (var i = 1; i < 4; ++i)
        {
            InfernalStart(f, 42 + i * 2, (uint)(36247 + i));
            InfernalFinish(f, 43 + i * 2);
        }
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "SpreadingFire"), "Infernal duplicate ring sequences finish independently");
    }

    private static void InfernalCleaves()
    {
        using var f = InfernalFixture(); f.Frame(0);
        for (var i = 0; i < 20; ++i)
        {
            var id = (ulong)(30 + i);
            f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, new(i, 0, 0)));
            InfernalStart(f, 1, i % 2 == 0 ? 35084u : 35086u, id, point: new(i, 0, 0));
        }
        f.Change(30, a => a with { Position = new(-15, 0, -15), Rotation = -2 }); f.Frame(2);
        for (var i = 0; i < 20; ++i) InfernalFinish(f, 3 + i, (ulong)(49 - i));
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "FireRampageCleave"), "Infernal sorted cleave Finish removes FIFO across casters");
    }

    private static void InfernalCharges()
    {
        using var f = InfernalFixture(); f.Frame(0);
        f.Change(20, a => a with { Position = new(.12345f, 0, -2.34567f) }); f.Frame(.1);
        InfernalStart(f, 1, 35060, point: new(12.345f, 0, 8.765f));
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, new(-3, 0, 5)));
        InfernalStart(f, 2, 35060, 30, point: new(8, 0, 4));
        Check(f.Native.Visible().Where(a => a.Cast.Rule.Component == "CrimsonStreak").All(a => a.Risky),
            "Infernal all queued charge AOEs remain Risky");
        f.Change(20, a => a with { Position = new(15, 0, 15) }); f.Frame(3);
        InfernalFinish(f, 4, 30);
        InfernalFinish(f, 5);
        InfernalStart(f, 6, 35903);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "CrimsonStreak"), "Infernal unconsumed 35903 preserved");
    }

    private static void InfernalEruptions()
    {
        foreach (var gap in new[] { .999f, 1f, 1.001f })
        {
            using var f = InfernalFixture(); f.Frame(0);
            InfernalStart(f, 1, 36257);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
            InfernalStart(f, 1, 36260, 30, 5 + gap, new(10, 0, 0));
            f.Frame(20);
            InfernalFinish(f, 21, 30);
            InfernalFinish(f, 22);
        }
        using var equal = InfernalFixture(); equal.Frame(0);
        for (var i = 0; i < 20; ++i)
        {
            equal.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, equal.Center));
            InfernalStart(equal, 1, new uint[] { 36257, 36260, 36263 }[i % 3], (ulong)(30 + i), point: new(i, 0, 0));
        }
        for (var i = 0; i < 20; ++i) InfernalFinish(equal, 2 + i, (ulong)(30 + i));
    }

    private static void InfernalQte()
    {
        using var f = InfernalFixture(); f.Frame(0);
        InfernalStart(f, 1, 35080);
        var at = f.Native.InfernalHellfire;
        InfernalFinish(f, 2); f.Frame(20);
        Check(f.Native.InfernalHellfire == at, "Infernal delayed raidwide survives Finish and overdue");
        f.Effect(21, 35082);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1EB947, new(2, 0, 3)) with { Targetable = false });
        f.Frame(22);
        InfernalStart(f, 23, 35064);
        f.Change(40, a => a with { Targetable = true }); f.Frame(24);
        f.Change(40, a => a with { Targetable = false }); f.Frame(25);
        f.Actors.RemoveAll(a => a.Id == 40); f.Frame(26);
        f.Actors.Add(Cll1Fixture.Actor(41, 0x1EB947, new(3, 0, 4)) with { Targetable = false }); f.Frame(27);
        for (var i = 0; i < 4; ++i)
        {
            InfernalStart(f, 28 + i * 4, 35046);
            InfernalFinish(f, 29 + i * 4);
            InfernalStart(f, 30 + i * 4, 36130);
            InfernalFinish(f, 31 + i * 4);
        }
        f.Change(1, a => a with { Hp = 1 }); f.Frame(50);
        Check(f.Native.Completed, "Infernal HP exactly one completes");
    }

    private static void InfernalOverlap()
    {
        using var f = InfernalFixture(); f.Frame(0);
        foreach (var id in new ulong[] { 30, 31, 32, 33 }) f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, f.Center));
        InfernalStart(f, 1, 35060);
        InfernalStart(f, 2, 35084, 30);
        InfernalStart(f, 3, 36257, 31);
        InfernalStart(f, 4, 36050, 32);
        InfernalStart(f, 5, 36247, 33);
        InfernalFinish(f, 6, 32);
        InfernalFinish(f, 7, 33);
        InfernalFinish(f, 8, 30);
        InfernalFinish(f, 9, 20);
        InfernalFinish(f, 10, 31);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1EB947, new(1, 0, 0)) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(41, 0x1EB947, new(2, 0, 0)) with { Targetable = false });
        f.Frame(11);
        InfernalStart(f, 12, 35064);
        f.Actors.RemoveAll(a => a.Id == 40);
        f.Actors.Add(Cll1Fixture.Actor(42, 0x1EB947, new(3, 0, 0)) with { Targetable = true });
        f.Frame(13);
        Check(f.Native.InfernalDefendClive?.Actor.Id == 41, "Infernal cached Enemies appends new actor after surviving first");
        f.Actors.RemoveAll(a => a.Id == 41); f.Frame(14);
        Check(f.Native.InfernalDefendClive?.Actor.Id == 42, "Infernal destroyed first enemy promotes next original reference");
    }
}
