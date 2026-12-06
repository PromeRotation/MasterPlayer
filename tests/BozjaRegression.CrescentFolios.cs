using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunCrescentFolios(Action<string, Action> run)
    {
        run("Crescent Folios source ordinary ink rows custom navigation and thunder competing deadline", CrescentFoliosBasic);
        run("Crescent Folios source cover prediction expiry and horizontal batch replacement", CrescentFoliosWriting);
        run("Crescent Folios source knowledge all mappings per player correction grouped caster sequence", CrescentFoliosKnowledge);
        run("Crescent Folios source five book wave selected tower visible set and strict expiry", CrescentFoliosBooks);
        run("Crescent Folios source raw pending AI survives overdue first row and distant nonblot", CrescentFoliosPendingRisk);
    }

    private static void CrescentFoliosPendingRisk()
    {
        using var f = CrescentCEFixture(CrescentFoliosCatalog.Definition);
        f.Frame(0);
        for (var i = 0; i < 3; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center) with
            {
                Cast = f.Spell(0xB8C5, .1, 5 + i * 2, f.Center + Vector3.UnitX * (i * 10)),
            });
        f.Frame(.1);
        // Deliberately retain the first cast after activation: the source AI reads
        // raw pending values, while the visible third row remains non-risky.
        f.Frame(5.5);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x233C, f.Center) with { Cast = f.Spell(0xB8DD, 5.5, 10) });
        f.Frame(5.6);
        f.Frame(7.5);
    }

    private static void CrescentFoliosBasic()
    {
        using var f = CrescentCEFixture(CrescentFoliosCatalog.Definition);
        f.Frame(0);
        var time = .1d;
        foreach (var action in new uint[] { 0xB8C5, 0xB8C9, 0xB8CB, 0xB8DD, 0xC154, 0xB8E0 })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, time, total: 2) }); f.Frame(time);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
        }
        var start = time += .1d;
        for (var i = 0; i < 9; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center + Vector3.UnitX * i) with
            {
                Cast = f.Spell(0xB8C5, start, 5 + 2.026f * (i / 3), f.Center + new Vector3(i % 3 * 10, 0, i / 3 * 10)),
            });
        f.Actors.Add(Cll1Fixture.Actor(50, 0x233C, f.Center) with { Cast = f.Spell(0xB8DC, start, 8) });
        f.Frame(start);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "BasicAOEs" && a.Risky) == 6,
            "Folios full blot exposes first two rows risky");
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "ThunderII" && a.Risky),
            "Folios thunder competes with earlier basic activation");
        for (var row = 0; row < 3; ++row)
        {
            for (var i = 0; i < 3; ++i)
            {
                var id = (ulong)(30 + row * 3 + i);
                f.Change(id, a => a with { Cast = null });
            }
            f.Frame(start + 5.4 + row * 2.026);
        }
        f.Frame(start + 12);
    }

    private static void CrescentFoliosWriting()
    {
        using var f = CrescentCEFixture(CrescentFoliosCatalog.Definition);
        f.Frame(0);
        f.Change(1, a => a with { Cast = f.Spell(0xB8C6, .1) }); f.Frame(.1);
        f.Change(1, a => a with { Position = f.Center + Vector3.UnitX * 3, Cast = null }); f.Frame(.2);
        Check(f.Native.Visible().Any(a => a.Cast.Rule.Component == "CoverToCoverSequence"),
            "Folios early first Finish predicts opposite half");
        f.Frame(5.4); f.Frame(5.4001);
        f.Change(20, a => a with { Cast = f.Spell(0xB8C7, 6, 1) }); f.Frame(6);
        f.Change(20, a => a with { Dead = true }); f.Frame(6.1);
        f.Change(20, a => a with { Dead = false, Cast = null }); f.Frame(6.2);
        var start = 7d;
        for (var i = 0; i < 4; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center + new Vector3(i * 6, 0, -30)) with
            {
                Cast = f.Spell(0xB8CA, start, 5, f.Center + new Vector3(i * 6 + .013f, 0, 30)),
            });
        f.Frame(start);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "HorizontalRule") == 4, "Folios all same-batch helpers retained");
        foreach (var id in new ulong[] { 30, 31, 32, 33 })
            f.Change(id, a => a with { Cast = f.Spell(0xB8CA, 7.2, 7, f.Center + new Vector3(30, 0, 1)) });
        f.Frame(7.2);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "HorizontalRule") == 4, "Folios new activation replaces complete old batch");
        f.Frame(7.3, packet: new MechanicEventActionEffect(30, 1, 0xB8CA, 0, 0, default, 5, 0, 0, []),
            native: () => f.Region.Effect(30, 0xB8CA, globalSequence: 5));
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "HorizontalRule") == 4, "Folios early old event cannot remove future lane");
        f.Frame(14.3, packet: new MechanicEventActionEffect(30, 1, 0xB8CA, 0, 0, default, 5, 0, 0, []),
            native: () => f.Region.Effect(30, 0xB8CA, globalSequence: 5));
        f.Frame(14.4, packet: new MechanicEventActionEffect(30, 1, 0xB8CA, 0, 0, default, 6, 0, 0, []),
            native: () => f.Region.Effect(30, 0xB8CA, globalSequence: 6));
        Check(((GenericAOEs)f.Source!.Components.Single(c => c.GetType().Name == "HorizontalRule")).NumCasts
            == f.Native.CrescentWriting.NumCasts, "Folios horizontal permanent global sequence count");
        f.Frame(16.5);
    }

    private static void CrescentFoliosKnowledge()
    {
        using var f = CrescentCEFixture(CrescentFoliosCatalog.Definition);
        f.Frame(0);
        var time = .1d;
        foreach (var action in CrescentFoliosCatalog.Definition.Rules.Single(r => r.Component == "KnowledgeSectors").Actions)
        {
            f.Change(20, a => a with { Cast = f.Spell(action, time, 10) }); f.Frame(time);
            foreach (var (level, correction) in new (byte?, int)[] { (null, 0), (20, 0), (20, 1), (22, 1), (23, 1), (24, 1), (29, 2), (39, 5) })
            {
                f.Change(100, a => a with { ForayLevel = level,
                    Statuses = correction == 0 ? [] : [new((uint)(0x1395 + correction), 0, 100, START.AddSeconds(1000)) { SlotIndex = 59 }] });
                f.Frame(time += .01d);
            }
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .01d);
        }
        f.Change(20, a => a with { Cast = f.Spell(0xB8D0, time, 5) });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4BD5, f.Center) with { Cast = f.Spell(0xC57E, time, 5) });
        f.Frame(time);
        f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
        Check(f.Native.CrescentKnowledge.HasPending, "Folios grouped alias keeps other caster");
        f.Frame(time += .1d, packet: new MechanicEventActionEffect(30, 1, 0xC57E, 0, 0, default, 1, 0, 0, []),
            native: () => f.Region.Effect(30, 0xC57E, globalSequence: 1));
        Check(!f.Native.CrescentKnowledge.HasPending, "Folios last caster effect clears grouped alias");
    }

    private static void CrescentFoliosBooks()
    {
        using var f = CrescentCEFixture(CrescentFoliosCatalog.Definition);
        f.Frame(0);
        var source = (GenericTowers)f.Source!.Components.Single(c => c.GetType().Name == "BookDropTower");
        source.GetType().GetField("_rng", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(source, new Random(517));
        typeof(BozjaEncounter).GetField("crescentBookRandom", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(f.Native, new Random(517));
        for (var i = 0; i < 5; ++i)
        {
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x4BD8, f.Center + Vector3.UnitX * (i * 3)) with
                { Cast = f.Spell(0xB8DA, .1, 8, f.Center + Vector3.UnitX * (i * 3)) });
            f.Frame(.1);
            Check(f.Native.TowerViews(f.NativeViewer).Count(t => t.Outline) == i + 1, "Folios all book towers visible before selection");
        }
        Check(source.Towers.Count == 1 && f.Native.Towers.Length == 1
            && source.Towers[0].ActorID == f.Native.Towers[0].Source.Actor.Id, "Folios same sampled tower for identical RNG input");
        var position = f.Native.Towers[0].Origin;
        f.Change(100, a => a with { Position = position }); f.Frame(.2);
        f.Change(101, a => a with { Position = position }); f.Frame(.3);
        f.Change(102, a => a with { Position = position }); f.Frame(.4);
        f.Frame(10.4); f.Frame(10.4001);
        Check(f.Native.Towers.Length == 0 && !f.Native.TowerViews(f.NativeViewer).Any(), "Folios book strict post-activation expiry");
    }
}
