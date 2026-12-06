using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunCrescentDisplacements(Action<string, Action> run)
    {
        foreach (var definition in CrescentDisplacementCatalog.Definitions)
            run($"Crescent CE displacement source {definition.Key} complete event stream",
                () => CrescentDisplacementStream(definition));
        run("Crescent CE displacement source Ruby old batches eight limit and strict expiry", CrescentRubyHistory);
        run("Crescent CE displacement source live emitters ID reuse and strict immunity clock", CrescentEmitterHistory);
        run("Crescent CE displacement projected geometry source points and segments", CrescentDisplacementEdges);
    }

    private static void CrescentDisplacementCompareMovement(CastrumFixture f, GenericKnockback source)
    {
        var rule = f.Native.ActiveRules.Single(r => r.Component == source.GetType().Name);
        var expected = source.CalculateMovements(0, f.Viewer);
        var actual = f.Native.CrescentDisplacementMovements(f.NativeViewer, rule).ToArray();
        Check(expected.Count == actual.Length, $"{f.Native.Definition.Key}/{rule.Component} movement count at {f.Native.Now:O}: {expected.Count}/{actual.Length}");
        for (var i = 0; i < actual.Length; ++i)
            Check(expected[i].from.ToVec3() == actual[i].From && expected[i].to.ToVec3() == actual[i].To,
                $"{rule.Component} exact endpoint {i}: {expected[i].to}/{actual[i].To}");
    }

    private static void DisplacementEffect(CastrumFixture f, double at, uint action, ushort rotation = 32768)
        => f.Frame(at, packet: new MechanicEventActionEffect(20, 1, action, 0, 0, default, (uint)(at * 1000), 0, rotation, []),
            native: () => f.Region.Effect(20, action, globalSequence: (uint)(at * 1000), rotationInt: rotation));

    private static void CrescentDisplacementStream(BozjaDefinition definition)
    {
        using var f = CrescentCEFixture(definition);
        f.Frame(0);
        var validated = definition.Rules.Single(r => r.Component is "AlgolAOEs" or "TopazRay" or "KidnapperAOEs");
        f.Actors.Add(Cll1Fixture.Actor(40, 0x233C, f.Center) with { Cast = f.Spell(validated.Actions[0], .01, total: 2) });
        f.Actors.Add(Cll1Fixture.Actor(41, 0x233C, f.Center) with { Cast = f.Spell(validated.Actions[^1], .01, total: 6) });
        f.Frame(.01);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule == validated && a.Risky) == 2,
            "All validated waves remain risky despite activation difference greater than .25s");
        f.Actors.RemoveAll(a => a.Id is 40 or 41); f.Frame(.02);
        var time = .1d;
        foreach (var rule in definition.Rules.Where(r => r.Kind == BozjaRuleKind.Raidwide))
            foreach (var action in rule.Actions)
            {
                f.Change(20, a => a with { Cast = f.Spell(action, time) }); f.Frame(time);
                f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
                time += .1d;
            }
        foreach (var action in definition.Rules.Where(r => r.Component is "AlgolAOEs" or "TopazRay" or "KidnapperAOEs")
            .SelectMany(r => r.Actions))
        {
            f.Change(20, a => a with { Cast = f.Spell(action, time, total: 2, point: f.Center + new Vector3(7.3f, 0, -2.1f)) });
            f.Frame(time);
            DisplacementEffect(f, time += .1d, action);
            f.Frame(time += 2.3d);
            DisplacementEffect(f, time += .01d, action);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .01d);
            f.Frame(time += 2.1d);
        }
        if (f.Native.IsGluttonousCursefiend)
        {
            f.Change(100, a => a with { Position = f.Center + new Vector3(2, 0, 9) });
            f.Change(20, a => a with { Cast = f.Spell(0xBBE8, time, total: 2) }); f.Frame(time);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
            f.Change(20, a => a with { Cast = f.Spell(0xBBF1, time, total: 2) }); f.Frame(time += .1d);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
            foreach (var rotation in new ushort[] { 32000, 29500, 27000, 24500 })
                DisplacementEffect(f, time += .2d, 0xBBF2, rotation);
            DisplacementEffect(f, time += .1d, 0xBBF3);
            f.Frame(time += .75d);
            f.Frame(time += .0001d);
            Check(f.Native.CrescentAlgol.Spinning == null, "Algol strict expiration clears spin");
        }
        if (f.Native.IsRebelliousFamiliar)
        {
            foreach (var first in new uint[] { 0xBCA6, 0xBCA7 })
            {
                f.Change(20, a => a with { Cast = f.Spell(first, time, total: 2) }); f.Frame(time);
                f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
                f.Frame(time += 2.2d); DisplacementEffect(f, time += .01d, first);
                f.Frame(time += 2d); DisplacementEffect(f, time += .01d, first == 0xBCA6 ? 0xBCA8u : 0xBCA9u);
            }
            f.Change(100, a => a with { Position = f.Center + Vector3.UnitZ * 3 });
            f.Change(20, a => a with { Position = f.Center - Vector3.UnitZ * 15,
                Cast = f.Spell(0xBCA1, time, total: 2) with { Rotation = 0 } }); f.Frame(time);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center + Vector3.UnitZ * 15) with
                { Cast = f.Spell(0xBCA0, time + .1d, total: 2, point: f.Center + Vector3.UnitZ * 15) });
            f.Frame(time += .1d);
            f.Frame(time += 1d);
            DisplacementEffect(f, time += .1d, 0x4C163);
            Check(f.Native.CrescentGemstone.Asides.Count == 0 && f.Native.CrescentGemstone.Circles.Count == 1,
                "Aside effect preserves second circular source");
            DisplacementEffect(f, time += .1d, 0x4C162);
        }
        if (f.Native.IsIslandKidnapper)
        {
            f.Actors.Add(Cll1Fixture.Actor(30, 0x4BE3, f.Center + Vector3.UnitZ * 16) with
                { Cast = f.Spell(0xB953, time, total: 3) });
            f.Actors.Add(Cll1Fixture.Actor(31, 0x4BE2, f.Center + Vector3.UnitX * 6));
            f.Frame(time);
            f.Change(30, a => a with { Position = a.Position + Vector3.UnitX * 4 }); f.Frame(time += .1d);
            f.Change(20, a => a with { Cast = f.Spell(0xBC7A, time, total: 2) }); f.Frame(time += .1d);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
            DisplacementEffect(f, time += .2d, 0xB950);
        }
        f.Actors.RemoveAll(a => a.Id == 20); f.Frame(time + .2d);
    }

    private static void CrescentRubyHistory()
    {
        using var f = CrescentCEFixture(CrescentDisplacementCatalog.Definitions[1]);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4C50, f.Center + new Vector3(-5, 0, -2)));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EC045, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x1EC046, f.Center));
        f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(0xBC98, .1) }); f.Frame(.1);
        f.Frame(.2, packet: new MechanicEventPlayActionTimeline(30, 0x2489),
            native: () => f.Region.PlayActionTimeline(30, 0x2489));
        for (var i = 1; i < 3; ++i)
        {
            f.Change(20, a => a with { Cast = null }); f.Frame(i);
            f.Change(20, a => a with { Cast = f.Spell(0xBC98, i + .1) }); f.Frame(i + .1);
        }
        f.Frame(16, packet: new MechanicEventEObjAnimation(31, 0, 2),
            native: () => f.Region.EAnim(31, 2));
        Check(f.Native.CrescentRuby.Visible.Any(), "Ruby empty recent batches scan older nonempty without renewed age gate");
        f.Frame(31);
        Check(f.Native.CrescentRuby.Visible.Any(), "Ruby equal timeout retains cells");
        f.Frame(31.0001);
        Check(!f.Native.CrescentRuby.Visible.Any(), "Ruby strict timeout clears cells");
        foreach (var (state, index) in new uint[] { 0x20, 0x200, 20, 200 }.Select((state, index) => (state, index)))
            f.Frame(32 + index / 10d, packet: new MechanicEventEObjAnimation(32, 0, (ushort)state),
                native: () => f.Region.EAnim(32, state));
        for (var i = 0; i < 9; ++i)
        {
            f.Change(20, a => a with { Cast = null }); f.Frame(33 + i);
            f.Change(20, a => a with { Cast = f.Spell(0xBC98, 33.1 + i) }); f.Frame(33.1 + i);
        }
        f.Frame(42, packet: new MechanicEventEObjAnimation(31, 0, 2), native: () => f.Region.EAnim(31, 2));
        Check(!f.Native.CrescentRuby.Visible.Any(), "Ruby eight-batch limit retires old nonempty token history");
    }

    private static void CrescentEmitterHistory()
    {
        using var f = CrescentCEFixture(CrescentDisplacementCatalog.Definitions[2], false);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4BE3, f.Center + Vector3.UnitX * 16) with
            { Cast = f.Spell(0xB953, 0) });
        f.Change(100, a => a with { Statuses = [new(160, 0, 100, START.AddSeconds(20)) { SlotIndex = 59 }] });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
        var clock = f.Native.CrescentKidnapper.BloomClocks[30];
        var emitter = f.Actors.Single(a => a.Id == 30);
        f.Actors.Remove(emitter); f.Frame(.2);
        f.Actors.Add(emitter with { Cast = null }); f.Frame(.3);
        Check(f.Native.CrescentKidnapper.BloomClocks[30] == clock, "WindBloom clock survives ID reuse");
        f.Change(20, a => a with { Cast = f.Spell(0xBC7A, .4, total: 2) }); f.Frame(.4);
        f.Change(100, a => a with { Statuses = [] }); f.Frame(.5);
        f.Change(30, a => a with { Dead = true }); f.Frame(.6);
        f.Change(30, a => a with { Dead = false }); f.Frame(.7);
    }
}
