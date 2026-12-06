using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunBomberNormal(Action<string, Action> run)
    {
        run("BomberNormal source standard grouped casts cold locks and strict eight stack", BomberStandard);
        run("BomberNormal source shared tank roles original target missing target and caster Finish", BomberTank);
        run("BomberNormal source towers duplicate maps knockback immunity and diagnostic actions", BomberTowers);
        run("BomberNormal source concentric Finish wrong order duplicates and axis match", BomberConcentric);
        run("BomberNormal source FireSpin four starts four Finish future first cached overdue", BomberSpin);
        run("BomberNormal source LitFuse status slots sorted eight fury tower Risky and FIFO", BomberFuses);
        run("BomberNormal source Lariat four starts hidden FIFO offsets unrelated Finish", BomberLariat);
        run("BomberNormal source overlapping concentric events preserve overdue spin cache", BomberOverlap);
    }

    private static CastrumFixture BomberFixture(bool combat = true)
        => new(combat, alliance: BomberNormalCatalog.Definition) { ContentFinderOverride = 989 };

    private static void BomberStart(CastrumFixture f, double at, uint action, ulong actor = 20,
        float total = 5, Vector3? point = null, ulong target = 100)
    {
        f.Change(actor, a => a with { Cast = f.Spell(action, at, total, point, target) });
        f.Frame(at);
    }

    private static void BomberFinish(CastrumFixture f, double at, ulong actor = 20)
    {
        f.Change(actor, a => a with { Cast = null }); f.Frame(at);
    }

    private static void BomberMap(CastrumFixture f, double at)
        => f.Frame(at, packet: new MechanicEventMapEffect(1, 0x20004),
            native: () => f.Region.MapEffect(1, 0x20004));

    private static void BomberStandard()
    {
        foreach (var action in new uint[] { 37846, 39638, 39639, 38541, 37929, 37813 })
            foreach (var cold in new[] { false, true })
            {
                using var f = BomberFixture(!cold);
                BomberStart(f, 0, action, point: new(104, 0, 97));
                if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                f.Change(20, a => a with { Position = new(95, 0, 105), Rotation = -1 }); f.Frame(2);
                f.Effect(3, action);
                f.Frame(20);
                BomberFinish(f, 21);
            }
    }

    private static void BomberTank()
    {
        using var f = BomberFixture();
        f.Change(100, a => a with { ClassJob = 19, Position = f.Center });
        f.Change(101, a => a with { ClassJob = 21, Position = f.Center + Vector3.UnitX });
        f.Change(102, a => a with { ClassJob = 24, Position = f.Center + Vector3.UnitZ * 10 });
        f.Frame(0);
        BomberStart(f, 1, 37845);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitZ * 4 }); f.Frame(2);
        f.Effect(3, 37845);
        Check(f.Native.BomberTankArea != null, "Bomber shared tank Effect retains source and target");
        BomberFinish(f, 4);
        BomberStart(f, 5, 37845, target: 999);
        Check(f.Native.BomberTankArea == null, "Bomber unresolved target retains damage but has no area");
        BomberFinish(f, 6);
        f.Change(100, a => a with { ClassJob = 24 }); f.Frame(7);
        BomberStart(f, 8, 37845, target: 101);
        f.Change(101, a => a with { Position = f.Center - Vector3.UnitX * 4 }); f.Frame(9);
        BomberFinish(f, 10);
    }

    private static void BomberTowers()
    {
        using var f = BomberFixture(); f.Frame(0);
        BomberMap(f, 1);
        f.Change(100, a => a with { Position = new(107, 0, 94) }); f.Frame(2);
        void CompareMovement()
        {
            var component = (GenericKnockback)f.Source!.Components.Single(c => c.GetType().Name == "BarbarousBarrageKnockback");
            var expected = component.CalculateMovements(0, f.Viewer);
            var actual = f.Native.BomberMovements(f.NativeViewer).ToArray();
            Check(expected.Select(p => (p.from.ToVec3(), p.to.ToVec3())).SequenceEqual(actual),
                "Bomber exact tower knockback origins ordered affected shape and endpoints");
            var ai = new AIHints();
            component.AddAIHints(0, f.Viewer, default, ai);
            Check(ai.ActionsToExecute.Entries.Count == (f.Native.BomberImmunityIntent(f.NativeViewer) ? 2 : 0),
                "Bomber two source immunity actions represented only as diagnostic intent");
        }
        CompareMovement(); f.Frame(6.1); CompareMovement();
        f.Change(100, a => a with { Statuses = [new(1209, 0, 100, START.AddSeconds(100)) { SlotIndex = 59 }] });
        f.Frame(7); CompareMovement();
        BomberMap(f, 8); CompareMovement();
        Check(f.Native.Towers.Length == 8, "Bomber repeated map appends four towers");
        f.Effect(9, 37811); CompareMovement();
        Check(f.Native.Towers.Length == 0, "Bomber explosion clears every tower");
    }

    private static void BomberConcentric()
    {
        using var f = BomberFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
        BomberStart(f, 1, 37837);
        BomberStart(f, 2, 37837, 30);
        f.Effect(3, 37837);
        BomberFinish(f, 4);
        BomberStart(f, 5, 37839); BomberFinish(f, 6);
        BomberStart(f, 7, 37838, point: new(101, 0, 101)); BomberFinish(f, 8);
        BomberStart(f, 9, 37839); BomberFinish(f, 10);
        BomberFinish(f, 11, 30);
        BomberStart(f, 12, 37838); BomberFinish(f, 13);
        BomberStart(f, 14, 37839); BomberFinish(f, 15);
    }

    private static void BomberSpin()
    {
        foreach (var start in new uint[] { 37840, 37841, 39746, 39747 })
        {
            using var f = BomberFixture(); f.Frame(0);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
            BomberStart(f, 1, start);
            f.Frame(20);
            f.Effect(21, 39768);
            BomberFinish(f, 22);
            for (var i = 0; i < 8; ++i)
            {
                BomberStart(f, 23 + i * 2, new uint[] { 39768, 39769, 39770, 39771 }[i % 4], 30);
                BomberFinish(f, 24 + i * 2, 30);
            }
            Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "FireSpin"), "Bomber eight helper Finish removes spin");
        }
    }

    private static void BomberFuses()
    {
        using var f = BomberFixture(false);
        for (var i = 0; i < 8; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x42C3, new(90 + i * 2, 0, 100)) with
            {
                Statuses = [new(i < 4 ? 4016u : 4015u, 0, 1, START.AddSeconds(50)) { SlotIndex = 59 }],
            });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        BomberStart(f, 2, 37814);
        BomberMap(f, 3);
        Check(f.Native.Visible().Where(a => a.Cast.Rule.Component == "LitFuse").All(a => !a.Risky),
            "Bomber eight fuses with towers are displayed but non Risky");
        f.Effect(4, 37811);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "LitFuse" && a.Risky) == 4,
            "Bomber tower removal promotes first four fuses Risky");
        BomberStart(f, 5, 38541); BomberFinish(f, 6);
        f.Actors.Add(Cll1Fixture.Actor(50, 0x233C, f.Center));
        for (var i = 0; i < 8; ++i)
        {
            BomberStart(f, 7 + i * 2, i % 2 == 0 ? 37816u : 37817u, 50);
            BomberFinish(f, 8 + i * 2, 50);
        }
    }

    private static void BomberLariat()
    {
        foreach (var action in new uint[] { 39644, 39645, 39646, 39647 })
        {
            using var f = BomberFixture(); f.Frame(0);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
            BomberStart(f, 1, action);
            f.Change(20, a => a with { Position = new(110, 0, 110), Rotation = -1 }); f.Frame(2);
            BomberFinish(f, 3);
            BomberStart(f, 4, 38541, 30); BomberFinish(f, 5, 30);
            BomberStart(f, 6, 39652, 30); BomberFinish(f, 7, 30);
            BomberStart(f, 8, 39655, 30); BomberFinish(f, 9, 30);
            Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "LariatCombo"), "Bomber helper Finish consumes two locked lariats");
        }
    }

    private static void BomberOverlap()
    {
        using var f = BomberFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
        BomberStart(f, 1, 37840);
        f.Frame(20);
        var cached = f.Native.Visible().Where(a => a.Cast.Rule.Component == "FireSpin").Select(a => a.Cast.Activation).ToArray();
        BomberStart(f, 21, 37837, 30);
        BomberFinish(f, 22, 30);
        Check(cached.SequenceEqual(f.Native.Visible().Where(a => a.Cast.Rule.Component == "FireSpin").Select(a => a.Cast.Activation)),
            "Bomber concentric Start and Finish cannot invalidate rotating AOE cache");
    }
}
