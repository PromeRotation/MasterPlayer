using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunCriterionRokkonFirst(Action<string, Action> run)
    {
        foreach (var definition in CriterionRokkonFirstCatalog.Definitions)
        {
            run($"Criterion Rokkon first {definition.Key} client arena pack lifecycle", () => CriterionManifest(definition));
            run($"Criterion Rokkon first {definition.Key} source parameters and outputs", () => CriterionRokkonOutputs(definition));
            run($"Criterion Rokkon first {definition.Key} natural phase and complete timeline", () => CriterionRokkonChain(definition));
            run($"Criterion Rokkon first {definition.Key} original cached actors", () => CriterionRokkonCache(definition));
            run($"Criterion Rokkon first {definition.Key} retained module phase zero and component carryover",
                () => CriterionRokkonRetained(definition));
            run($"Criterion Rokkon first {definition.Key} dead player cold pull and immunity",
                () => CriterionRokkonCold(definition));
        }
    }

    private static void CriterionRokkonFrame(CastrumFixture f, double at)
    {
        f.Frame(at);
        var source = MechanicTimeline.Capture(f.Source!)!;
        var timeline = f.Native.CriterionRokkonTimeline!;
        var native = timeline.Capture()!;
        Check(source.PhaseIndex == native.PhaseIndex && source.PhaseName == native.PhaseName
            && source.ElapsedInState == native.ElapsedInState
            && f.Source!.StateMachine.ActiveState!.ID == timeline.StateId,
            $"Rokkon state clock phase t={at}: source={f.Source!.StateMachine.ActiveState!.ID:X} native={timeline.StateId:X}");
        Check(source.Entries.Select(e => (e.StateId, e.Name, e.ExpectedEnd, (int)e.Hints))
            .SequenceEqual(native.Entries.Select(e => (e.StateId, e.Name, e.ExpectedEnd, (int)e.Hints))),
            "Rokkon exact remaining timeline metadata");
    }

    private static void CriterionRokkonOutputs(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        CriterionPack(f, definition, true);
        CriterionRokkonFrame(f, 0);
        var at = 1d;
        foreach (var rule in definition.Rules)
        {
            f.Change(20, a => a with { Cast = f.Spell(rule.Actions.Single(), at, target: 100,
                point: f.Center + new Vector3(2.125f, 0, -3.375f)) });
            CriterionRokkonFrame(f, at);
            Check(rule.Kind == BozjaRuleKind.Rush ? f.Native.Rushes.Count == 1 : f.Native.Casts.Any(c => c.Rule == rule),
                "Rokkon watched start represented " + rule.Component);
            f.Change(20, a => a with { Position = f.Center + new Vector3(7.25f, 0, 4.5f) });
            CriterionRokkonFrame(f, at + .2);
            if (rule.Kind == BozjaRuleKind.Rush)
            {
                var view = BozjaEncounter.RushView(f.Native.Rushes.Single());
                Check(view.Shape is MasterPlayer.Spatial.SafeZone.RayRectangleTemplate rectangle
                    && rectangle.MaxLocalX - rectangle.MinLocalX == 7, "Rokkon charge full width seven");
            }
            f.Change(20, a => a with { Cast = null });
            CriterionRokkonFrame(f, at + .4);
            Check(!f.Native.Casts.Any(c => c.Rule == rule) && f.Native.Rushes.Count == 0,
                "Rokkon matching Finish clears original state");
            at += 1;
        }
    }

    private static void CriterionRokkonChain(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        CriterionPack(f, definition, true);
        CriterionRokkonFrame(f, 0);
        Check(f.Native.CriterionRokkonPhase == 1, "Rokkon initial null module cache skips phase zero as source");
        var fuko = f.Native.CriterionRokkonFuko!.Actor.Id;
        var raiko = f.Native.CriterionRokkonRaiko!.Actor.Id;
        var offset = definition.Territory == 1156 ? 18u : 0u;
        for (var i = 0; i < 8; ++i)
        {
            var at = 1d + i * 3;
            var kind = i % 3;
            var action = (kind == 0 ? 34394u : kind == 1 ? 34392u : 34393u) + offset;
            if (kind == 2)
            {
                f.Change(fuko, a => a with { Cast = f.Spell(action, at) });
                CriterionRokkonFrame(f, at);
                Check(f.Native.CriterionRokkonTimeline!.StateId == 0x1000000u + (uint)i * 0x10000,
                    "Rokkon correct Fuko Crosswind does not satisfy source Raiko accessor");
                f.Change(fuko, a => a with { Cast = null }); CriterionRokkonFrame(f, at + .1);
            }
            var caster = kind == 2 ? raiko : fuko;
            f.Change(caster, a => a with { Cast = f.Spell(kind == 2 ? 34390u + offset : action, at + .2) });
            CriterionRokkonFrame(f, at + .2);
            f.Change(caster, a => a with { Cast = null }); CriterionRokkonFrame(f, at + 1);
        }
        CriterionRokkonFrame(f, 100);
        Check(f.Native.CriterionRokkonTimeline!.StateId == 0x1FF0000
            && f.Native.CriterionRokkonTimeline.Diagnostics.Count == 2,
            "Rokkon terminal state and two unexpected Raiko Crosswind diagnostics");
        f.Change(1, a => a with { Hp = 0, Dead = true });
        CriterionRokkonFrame(f, 101);
        Check(f.Native.Active && f.Native.ActiveRules.Count() == 11, "Rokkon primary death preserves surviving pack and components");
    }

    private static void CriterionRokkonCache(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        f.Frame(0);
        Check(f.Native.CriterionRokkonPhase == 1 && f.Native.CriterionRokkonRaiko == null,
            "Rokkon absent Raiko immediately selects phase one");
        CriterionPack(f, definition, true);
        CriterionRokkonFrame(f, 1);
        var original = f.Native.CriterionRokkonRaiko!;
        var id = original.Actor.Id;
        f.Change(id, a => a with { Dead = true }); CriterionRokkonFrame(f, 2);
        f.Actors.RemoveAll(a => a.Id == id); CriterionRokkonFrame(f, 3);
        f.Actors.Add(Cll1Fixture.Actor(id, original.Actor.Oid, f.Center));
        CriterionRokkonFrame(f, 4);
        Check(ReferenceEquals(original, f.Native.CriterionRokkonRaiko)
            && original.Destroyed && !ReferenceEquals(original, f.Native.Actors[id]),
            "Rokkon module cache retains original destroyed actor after same-ID respawn");
    }

    private static void CriterionRokkonRetained(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(false, alliance: definition);
        CriterionPack(f, definition, false);
        f.Frame(0);
        var savage = definition.Territory == 1156;
        var raiko = f.Actors.Single(a => a.Oid == (savage ? 0x3F9Au : 0x3F94u)).Id;
        var fuko = f.Actors.Single(a => a.Oid == (savage ? 0x3F9Cu : 0x3F96u)).Id;
        // A fresh module normally skips Raiko. Seed the source's retained module
        // fields explicitly to cover this otherwise inaccessible state chain.
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance
            | System.Reflection.BindingFlags.NonPublic;
        var sourceType = f.Source!.GetType().BaseType!;
        sourceType.GetField("_raiko", flags)!.SetValue(f.Source, f.Session.World.Actors.Find(raiko));
        sourceType.GetField("_fuko", flags)!.SetValue(f.Source, f.Session.World.Actors.Find(fuko));
        typeof(BozjaEncounter).GetProperty("CriterionRokkonRaiko", flags)!.SetValue(f.Native, f.Native.Actors[raiko]);
        typeof(BozjaEncounter).GetProperty("CriterionRokkonFuko", flags)!.SetValue(f.Native, f.Native.Actors[fuko]);
        f.Change(raiko, a => a with { InCombat = true });
        CriterionRokkonFrame(f, 1);
        Check(f.Native.CriterionRokkonPhase == 0, "Rokkon seeded original module fields keep Raiko phase");
        var actions = new uint[] { 34390, 34387, 34388, 34389, 34387, 34388 };
        var offset = savage ? 18u : 0u;
        for (var i = 0; i < actions.Length; ++i)
        {
            var at = 2d + i * 2;
            f.Change(raiko, a => a with { Cast = f.Spell(actions[i] + offset, at) });
            CriterionRokkonFrame(f, at);
            f.Change(raiko, a => a with { Cast = null }); CriterionRokkonFrame(f, at + 1);
        }
        Check(f.Native.CriterionRokkonTimeline!.StateId == 0xFF0000, "Rokkon full Raiko chain reaches terminal state");
        f.Change(20, a => a with { Cast = f.Spell(34387 + offset, 20) });
        CriterionRokkonFrame(f, 20);
        var rush = f.Native.Rushes.Single();
        f.Change(raiko, a => a with { Dead = true }); CriterionRokkonFrame(f, 21);
        Check(f.Native.CriterionRokkonPhase == 1 && ReferenceEquals(rush, f.Native.Rushes.Single()),
            "Rokkon KeepOnPhaseChange preserves exact original component state");
        f.Change(20, a => a with { Cast = null }); CriterionRokkonFrame(f, 22);
    }

    private static void CriterionRokkonCold(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        CriterionPack(f, definition, true);
        var action = definition.Territory == 1156 ? 34411u : 34393u;
        f.Change(100, a => a with { Dead = true,
            Statuses = [new(160, 0, 100, START.AddSeconds(20)) { SlotIndex = 59 }] });
        f.Change(20, a => a with { Cast = f.Spell(action, 0) });
        f.Frame(0);
        Check(!f.Native.Active, "Rokkon dead party player prevents pull");
        f.Change(100, a => a with { Dead = false }); CriterionRokkonFrame(f, 1);
        var rule = definition.Rules.Single(r => r.Kind == BozjaRuleKind.AllianceKnockback);
        Check(!f.Native.AllianceSimpleMovements(f.NativeViewer, rule).Any()
            && !f.Native.Navigation(f.NativeViewer).Any(), "Rokkon cold immunity and display-only Crosswind");
        f.Change(100, a => a with { Statuses = [] }); CriterionRokkonFrame(f, 2);
        Check(f.Native.AllianceSimpleMovements(f.NativeViewer, rule).Count() == 1
            && !f.Native.Navigation(f.NativeViewer).Any(), "Rokkon immunity loss restores only projected displacement");
    }
}
