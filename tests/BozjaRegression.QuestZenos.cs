using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunQuestZenos(Action<string, Action> run)
    {
        run("Quest Zenos P2 source standard instances hot cold Finish and exact circle", QuestZenosStandard);
        run("Quest Zenos P2 source exaflare original facing first match no timeout and Effect queue", QuestZenosExaflare);
        run("Quest Zenos P2 source moving voidzone dead filter four clocks obstacle and adds", QuestZenosVoidzones);
        run("Quest Zenos P2 source Swell center shelter independent of immunity and current caster", QuestZenosSwell);
    }

    private static CastrumFixture QuestZenosFixture(bool combat = true)
        => new(combat, alliance: QuestZenosCatalog.Definition) { ContentFinderOverride = 648 };

    private static void QuestZenosStandard()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = QuestZenosFixture(!cold);
            f.Change(20, a => a with { Cast = f.Spell(14808) });
            f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Source != null && f.Native.ActiveRules.Count() == 14, "Zenos actual fourteen source components");
            f.Change(20, a => a with { Cast = null }); f.Frame(.2);
            var at = 1d;
            foreach (var rule in QuestZenosCatalog.Definition.Rules.Where(r => r.Kind == BozjaRuleKind.Aoe))
            {
                f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], at, point: f.Center + Vector3.UnitZ * 3) });
                f.Frame(at);
                f.Change(20, a => a with { Rotation = 1.4f, Position = f.Center + Vector3.UnitX * 7 });
                f.Frame(at + .1);
                f.Effect(at + .2, rule.Actions[0]);
                f.Change(20, a => a with { Cast = null }); f.Frame(at + .3);
                at += 1;
            }
            for (var x = -23f; x < 23; x += .713f)
                for (var z = -23f; z < 23; z += .819f)
                    Check(f.Source!.Arena.InBounds(new(f.Center.X + x, f.Center.Z + z))
                        == f.Native.Arena.Contains(f.Center + new Vector3(x, 0, z), 0), "Zenos exact source circular arena");
        }
    }

    private static void QuestZenosLines(CastrumFixture f)
    {
        var source = f.Source!.Components.OfType<Exaflare>().Single();
        Check(source.Lines.Count == f.Native.Exaflares.Count, "Zenos source raw line count");
        for (var i = 0; i < source.Lines.Count; ++i)
        {
            var e = source.Lines[i]; var a = f.Native.Exaflares[i];
            Check(e.Next.ToVec3() == a.Cast.Origin && e.Advance.ToVec3() == a.Advance
                && e.NextExplosion == a.Cast.Activation && e.TimeToMove == a.Interval
                && e.ExplosionsLeft == a.Left && e.MaxShownExplosions == a.MaxShown,
                "Zenos exact hidden exaflare state " + i);
        }
    }

    private static void QuestZenosExaflare()
    {
        using var f = QuestZenosFixture(false);
        f.Change(20, a => a with { Rotation = .713f, Cast = f.Spell(14815) with { Rotation = -1.1f } });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
        QuestZenosLines(f);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Actors.Single(a => a.Id == 20).Position)
            with { Rotation = .713f, Cast = f.Spell(14815, .2) });
        f.Frame(.2); QuestZenosLines(f);
        f.Change(20, a => a with { Cast = null }); f.Frame(.3); QuestZenosLines(f);
        f.Change(21, a => a with { Cast = null }); f.Frame(.4);
        f.Frame(50); QuestZenosLines(f);
        f.Change(20, a => a with { Position = f.Center + new Vector3(30, 0, 30) });
        f.Effect(50.1, 14816); QuestZenosLines(f);
        Check(f.Native.ExaflareErrors == 0, "Zenos unmatched Effect is silent source behavior");
        var at = 51d;
        while (f.Native.Exaflares.Count > 0)
        {
            var origin = f.Native.Exaflares[0].Cast.Origin;
            f.Change(20, a => a with { Position = origin + new Vector3(.9f, 0, -.9f) });
            f.Effect(at, 14816); QuestZenosLines(f);
            at += .2;
        }
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "StormUnbound"), "Zenos fourth explosion removes each original line");
    }

    private static void QuestZenosVoidzones()
    {
        using var f = QuestZenosFixture();
        f.Actors.Add(Cll1Fixture.Actor(30, 0x2694, f.Center) with { Rotation = .37f });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x2694, f.Center + Vector3.UnitZ * 3) with { Dead = true });
        foreach (var oid in new uint[] { 0x2760, 0x275F, 0x2692 })
            f.Actors.Add(Cll1Fixture.Actor(oid, oid, f.Center));
        f.Frame(0);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "DarkAether") == 1
            && f.Native.Navigation(f.NativeViewer).Count(z => z.Component == "DarkAether") == 5,
            "Zenos live moving voidzone four future capsules and obstacle");
        Check(f.Native.QuestControlDrawEnemies().Select(a => a.Actor.Actor.Oid)
            .SequenceEqual(new uint[] { 0x2760, 0x275F, 0x2692, 0x268C }), "Zenos AddsMulti source OID ordering and primary");
        f.Change(30, a => a with { Dead = true }); f.Frame(.1);
        f.Change(31, a => a with { Dead = false, Rotation = -1.1f, Position = f.Center + Vector3.UnitX * 5 }); f.Frame(.2);
        f.Actors.RemoveAll(a => a.Id == 31); f.Frame(.3);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x2694, f.Center)); f.Frame(.4);
        QuestControlPriorities(f);
    }

    private static void QuestZenosSwell()
    {
        using var f = QuestZenosFixture();
        f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(14812, .1, point: f.Center + Vector3.UnitX * 3) }); f.Frame(.1);
        var zone = f.Native.Navigation(f.NativeViewer).Single(z => z.Component == "Swell");
        Check(zone.Activation == default && zone.Join!.Single() == f.Center && zone.JoinRadius == 8,
            "Swell source override uses arena center R8 and default clock");
        f.Change(100, a => a with { Statuses = [new(1209, 0, 0, START.AddSeconds(60)) { SlotIndex = 59 }] }); f.Frame(.2);
        Check(f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "Swell"),
            "Swell custom AI persists despite knockback immunity");
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitZ * 12 }); f.Frame(.3);
        f.Change(20, a => a with { Cast = null }); f.Frame(.4);
        Check(!f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "Swell"), "Swell watched Finish clears override");
    }
}
