using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunCriterionAloalo(Action<string, Action> run)
    {
        foreach (var definition in CriterionAloaloCatalog.Definitions)
        {
            run($"Criterion Aloalo source {definition.Key} actual timeline component gating parameters",
                () => CriterionAloaloChain(definition));
            run($"Criterion Aloalo source {definition.Key} cold unexpected primary phase cleanup",
                () => CriterionAloaloCold(definition));
        }
    }

    private static void CriterionAloaloTimelineCompare(CastrumFixture f)
    {
        var source = MechanicTimeline.Capture(f.Source!)!;
        var native = f.Native.CriterionAloaloTimeline!.Capture()!;
        Check(source.PhaseIndex == native.PhaseIndex && source.PhaseName == native.PhaseName
            && source.ElapsedInState == native.ElapsedInState
            && f.Source!.StateMachine.ActiveState!.ID == f.Native.CriterionAloaloTimeline.StateId,
            "Criterion Aloalo source timeline state clock and phase");
        Check(source.Entries.Select(e => (e.StateId, e.Name, e.ExpectedEnd, (int)e.Hints))
            .SequenceEqual(native.Entries.Select(e => (e.StateId, e.Name, e.ExpectedEnd, (int)e.Hints))),
            "Criterion Aloalo source timeline all remaining metadata");
    }

    private static void CriterionAloaloChain(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        var isle = definition.Key.EndsWith("Islekeeper");
        var savage = definition.Territory == 1180;
        var first = savage ? 35794u : 35916u;
        if (isle) first = savage ? 35897u : 35918u;
        void Frame(double at)
        {
            try { f.Frame(at); }
            catch (InvalidOperationException ex)
            {
                throw new InvalidOperationException($"Criterion {definition.Key} t={at} "
                    + "source party=" + string.Join(";", f.Source!.Raid.WithSlot().Select(p => $"{p.Item1}:{p.Item2.InstanceID}:{p.Item2.Position}"))
                    + " native party=" + string.Join(";", f.Native.Party.Select(p => $"{p.Slot}:{p.EntityId}:{f.Native.Actors[p.EntityId].Actor.Position}"))
                    + " nav=" + string.Join(";", f.Native.Navigation(f.NativeViewer).Select(z => $"{z.Component}:{z.Origin}")), ex);
            }
            CriterionAloaloTimelineCompare(f);
            foreach (var zone in f.Native.NavigationForHost(f.NativeViewer).Where(z => z.Join != null))
            {
                var shapes = f.Native.ConvertNavigation(zone, f.Center, definition.SampleRadius).ToArray();
                Check(shapes.Length != 0, "Criterion join constraint survives production geometry conversion");
                for (var x = -30f; x <= 30; x += 3.75f)
                    for (var z = -30f; z <= 30; z += 3.75f)
                    {
                        var point = f.Center + new Vector3(x, 0, z);
                        Check(shapes.Any(s => s.Contains(point, 0)) == (zone.Distance(point.X, point.Z) <= 0),
                            "Criterion source complement preserved through full square including corners");
                    }
            }
        }
        void Cast(double at, uint action, ulong target = 100)
        {
            f.Change(1, a => a with { Cast = f.Spell(action, at, target: target) });
            Frame(at);
        }
        void Finish(double at)
        {
            f.Change(1, a => a with { Cast = null });
            Frame(at);
        }
        for (var i = 0; i < 4; ++i)
            f.Change((ulong)(100 + i), a => a with { Position = f.Center + Vector3.UnitX * i });
        Frame(0);
        var cfc = savage ? 980u : 979u;
        Check(Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(cfc)?.TerritoryType.RowId == definition.Territory,
            "Criterion Aloalo client CFC and territory");
        foreach (var action in definition.Rules.SelectMany(r => r.Actions).Append(first))
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(action) != null
                && new ActionID(ActionType.Spell, action).CastTimeExtra() == 0,
                "Criterion Aloalo actual action and cast extra");
        foreach (var x in new[] { -31f, -30, 0, 30, 31 })
            foreach (var z in new[] { -31f, -30, 0, 30, 31 })
                Check(f.Source!.Arena.InBounds(new(f.Center.X + x, f.Center.Z + z))
                    == f.Native.Arena.Contains(f.Center + new Vector3(x, 0, z), 0), "Criterion Aloalo square boundary");
        f.Change(20, a => a with { Cast = f.Spell(definition.Rules[0].Actions[0], .1) });
        Frame(.1);
        Check(!f.Native.ActiveRules.Any() && !f.Native.Visible().Any(), "Criterion off-phase matching casts stay inactive");
        f.Change(20, a => a with { Cast = null });
        Cast(1, first);
        Check(!f.Native.DamageForHost(f.NativeViewer).Any() && !f.Native.GlobalHints().Any(),
            "Criterion source timeline raidwide does not invent component predictions or global hints");
        Finish(1.1);
        if (!isle)
        {
            Frame(5.999);
            Check(f.Native.CriterionAloaloTimeline!.StateId == 1, "Criterion early interrupt waits state-entry five seconds");
            Frame(6);
        }
        var at = isle ? 2d : 6.1d;
        Cast(at, definition.Rules[0].Actions[0]);
        Check(f.Native.ActiveRules.Single() == definition.Rules[0] && f.Native.Casts.Count == 1,
            "Criterion enter CastEnd replays current primary cast exactly once");
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 8 });
        Frame(at + .2);
        Finish(at + 1);
        Check(!f.Native.ActiveRules.Any() && !f.Native.Casts.Any(), "Criterion cast exit deactivates target component");
        Cast(at + 2, definition.Rules[1].Actions[0]);
        Check(f.Native.ActiveRules.Single() == definition.Rules[1], "Criterion only current second component");
        f.Change(1, a => a with { Position = f.Center + new Vector3(2.125f, 0, -3.375f), Rotation = -.7f });
        Frame(at + 2.2);
        Finish(at + 3);
        if (isle)
        {
            Cast(at + 4, first); Finish(at + 5);
            Cast(at + 6, savage ? 35914u : 35887u); Finish(at + 7);
        }
        Frame(100);
        Check(!f.Native.ActiveRules.Any() && !f.Native.Casts.Any()
            && f.Native.CriterionAloaloTimeline!.StateId == (isle ? 0x40001u : 0xFF0000u),
            "Criterion terminal state persists without invented timeout or loop");
    }

    private static void CriterionAloaloCold(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(false, alliance: definition);
        var spell = definition.Rules[0].Actions[0];
        f.Change(1, a => a with { Cast = f.Spell(spell, 0), InCombat = true });
        f.Frame(0);
        CriterionAloaloTimelineCompare(f);
        Check(f.Native.CriterionAloaloTimeline!.StateId == 1 && !f.Native.ActiveRules.Any()
            && f.Native.CriterionAloaloTimeline.Diagnostics.Count == 1,
            "Criterion cold unexpected action advances source CastStart without guessing later state");
        f.Frame(10);
        Check(f.Native.CriterionAloaloTimeline.StateId == 1,
            "Criterion actual cast disappearance required despite elapsed duration");
        f.Change(1, a => a with { Cast = null }); f.Frame(11);
        CriterionAloaloTimelineCompare(f);
        f.Change(1, a => a with { Cast = f.Spell(spell, 12) }); f.Frame(12);
        CriterionAloaloTimelineCompare(f);
        Check(f.Native.ActiveRules.Count() == 1, "Criterion later actual state enables cast component");
        f.Change(1, a => a with { Hp = 0 }); f.Frame(13);
        Check(!f.Native.Active && f.Native.Completed && f.Native.CriterionAloaloTimeline == null
            && !f.Native.ActiveRules.Any() && !f.Native.Casts.Any(), "Criterion original primary HP0 clears current component and timeline");
    }
}
