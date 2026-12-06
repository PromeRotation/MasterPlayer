using System.Collections;
using System.Numerics;
using System.Runtime.CompilerServices;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using NophicaModuleType = BossMod.Endwalker.Alliance.A21Nophica.A21Nophica;

internal static partial class BozjaRegression
{
    private static CastrumFixture NophicaFixture(bool combat = true) => new(combat, alliance: NophicaCatalog.Definition);

    private static BossComponent ActivateNophicaSource(CastrumFixture f, string name)
    {
        var type = typeof(NophicaModuleType).Assembly.GetType(typeof(NophicaModuleType).Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ActivateNophica(name);
        return f.Source!.Components.Single(c => c.GetType().Name == name);
    }

    private static void CompareNophicaTimeline(CastrumFixture f)
    {
        var e = MechanicTimeline.Capture(f.Source!)!;
        var a = f.Native.NophicaTimeline!.Capture()!;
        Check(e.PhaseIndex == a.PhaseIndex && e.PhaseName == a.PhaseName && e.ElapsedInState == a.ElapsedInState
            && e.Entries.Select(x => (x.StateId, x.Name, x.ExpectedEnd, (int)x.Hints))
                .SequenceEqual(a.Entries.Select(x => (x.StateId, x.Name, x.ExpectedEnd, (int)x.Hints))),
            $"Nophica first timeline difference {f.Source!.StateMachine.ActiveState?.ID:X}/{f.Native.NophicaTimeline.StateId:X}");
    }

    private static void NophicaTimelineMetadata()
    {
        using var f = NophicaFixture(); f.Frame(0);
        var states = new List<StateMachine.State>();
        for (var s = f.Source!.StateMachine.Phases[0].InitialState; s != null; s = s.NextStates?.SingleOrDefault()) states.Add(s);
        var steps = ((IEnumerable)typeof(BozjaDelubrumTimeline).GetField("steps", BYREGOT_FLAGS)!
            .GetValue(f.Native.NophicaTimeline)!).Cast<ITuple>().ToArray();
        Check(states.Count == steps.Length, $"Nophica state count {states.Count}/{steps.Length}");
        for (var i = 0; i < states.Count; ++i)
        {
            var hints = (int)(MasterPlayer.Scripting.ScriptTimelineHint)steps[i][8]!;
            if (i + 1 < steps.Length && (uint)steps[i][0]! >> 16 == (uint)steps[i + 1][0]! >> 16) hints |= 1;
            Check(states[i].ID == (uint)steps[i][0]! && states[i].Duration == (float)steps[i][1]!
                && states[i].Name == (string)steps[i][2]! && (int)states[i].EndHint == hints,
                $"Nophica first metadata difference {states[i].ID:X} source={states[i].Duration}/{states[i].Name}/{states[i].EndHint} native={steps[i][1]}/{steps[i][2]}/{hints}");
        }
        CompareNophicaTimeline(f);
        double time = 0;
        for (var guard = 0; guard < 250 && f.Native.NophicaTimeline!.StateId != 0xFF0000; ++guard)
        {
            var state = f.Source.StateMachine.ActiveState!;
            time += 200;
            f.Change(1, a => a with { Cast = state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart)
                ? f.Spell(999, time) with { IsSpell = false } : null });
            f.Frame(time); CompareNophicaTimeline(f);
        }
        Check(f.Native.NophicaTimeline!.StateId == 0xFF0000, "Nophica exact permanent TODO tail");
        f.Change(1, a => a with { Dead = true }); f.Frame(time + 1);
        Check(f.Native.Completed && !f.Native.Active && f.Native.NophicaTimeline == null && !f.Native.ActiveRules.Any(),
            "Nophica completion releases component ownership");
    }

    private static void NophicaStandardEvents(string name)
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = NophicaFixture(); f.Frame(0);
            var rule = NophicaCatalog.Definition.Rules.Single(r => r.Component == name);
            if (!cold) ActivateNophicaSource(f, name);
            f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], .1, target: 100, point: f.Center + Vector3.UnitX * 2) });
            f.Frame(.1);
            if (cold) { ActivateNophicaSource(f, name); f.Tick(.1); }
            f.Compare();
            f.Effect(.2, rule.Actions[0]);
            Check(f.Native.Casts.Any(c => c.Rule == rule), "Nophica Effect cannot replace ordinary Finish");
            f.Change(20, a => a with { Cast = null }); f.Frame(.3);
            Check(!f.Native.Casts.Any(c => c.Rule == rule), "Nophica ordinary Finish clears actual component");
        }
        if (name != "ReapersGale") return;
        using var many = NophicaFixture(); many.Frame(0); ActivateNophicaSource(many, name);
        for (var i = 0; i < 11; ++i)
            many.Actors.Add(Cll1Fixture.Actor((ulong)(300 + i), 0x233C, many.Center + Vector3.UnitX * i)
                with { Cast = many.Spell(31758, .1) });
        many.Frame(.1);
        Check(many.Native.Casts.Count(c => c.Rule.Component == name) == 11
            && many.Native.Visible(many.NativeViewer).Count(a => a.Cast.Rule.Component == name) == 9,
            "Nophica Reapers max9 affects visible prefix only");
        many.Change(300, a => a with { Cast = null }); many.Frame(.2);
        Check(many.Native.Visible(many.NativeViewer).Count(a => a.Cast.Rule.Component == name) == 9
            && many.Native.Casts.Count(c => c.Rule.Component == name) == 10, "Nophica Reapers hidden entry promotion on ordinary Finish");
    }

    private static void NophicaIntegratedMatrons()
    {
        using var f = NophicaFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(300, 0x1EB843, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(301, 0x1EB845, f.Center + Vector3.UnitX * 3));
        f.Actors.Add(Cll1Fixture.Actor(302, 0x1EB845, f.Center - Vector3.UnitX * 3));
        f.Actors.Add(Cll1Fixture.Actor(303, 0x1EB846, f.Center + Vector3.UnitZ * 3));
        f.Frame(.1);
        ActivateNophicaSource(f, "MatronsBreath"); f.Tick(.1);
        Check(f.Native.NophicaBreath!.Flowers.Single().Origin == f.Native.Actors[301].Actor.Position,
            "Nophica cold flower before safe succeeds from full World scan");
        var locked = f.Native.NophicaBreath.Flowers[0];
        f.Actors.RemoveAll(a => a.Id == 301); f.Frame(.2);
        f.Actors.Add(Cll1Fixture.Actor(304, 0x1EB843, f.Center)); f.Frame(.3);
        Check(f.Native.NophicaBreath.Flowers[0] == locked
            && f.Native.NophicaBreath.Flowers[1].Origin == f.Native.Actors[302].Actor.Position,
            "Nophica lazy safe list removes destroyed first, preserves pending locked origin");
        f.Effect(.4, 31777); f.Effect(.5, 31776); f.Effect(.6, 31777);
        Check(f.Native.NophicaCount("MatronsBreath") == 3, "Nophica empty color Effect still counts");
        f.Native.DeactivateNophica("MatronsBreath");
        var sourceType = f.Source!.Components.Single(c => c.GetType().Name == "MatronsBreath").GetType();
        typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(sourceType).Invoke(f.Source, null);
        ActivateNophicaSource(f, "MatronsBreath"); f.Tick(.6);
        Check(f.Native.NophicaCount("MatronsBreath") == 0 && f.Native.NophicaBreath!.Flowers.Count == 2,
            "Nophica reactivation new component cold replay with persistent safe list");
    }

    private static void NophicaIntegratedFloral()
    {
        using var f = NophicaFixture(); f.Frame(0);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 25,
            Statuses = [new(3540, 777, 1, START.AddSeconds(8)) { SlotIndex = 59 }] });
        f.Frame(.1);
        ActivateNophicaSource(f, "FloralHaze"); f.Tick(.1);
        void Compare()
        {
            var source = f.Source!.Components.OfType<GenericForcedMarch>().Single();
            var expected = source.ForcedMovements(f.Viewer);
            var actual = f.Native.NophicaMovements(f.NativeViewer).ToArray();
            Check(expected.Select(x => (x.from.ToVec3(), x.to.ToVec3(), x.dir.Rad))
                .SequenceEqual(actual), "Nophica real status59 projection endpoints");
            var sink = new MechanicDrawSink(new());
            using (MechanicDrawSink.Install(sink)) source.DrawArenaForeground(0, f.Viewer);
            var markers = sink.Commands.OfType<MechanicDrawActorMarker>().ToArray();
            var projected = actual.Select(m => NophicaFloralHaze.Project(m, f.Native.Center, f.Native.SampleRadius))
                .Where(m => m.HasValue).Select(m => m!.Value).ToArray();
            Check(markers.Length == projected.Length, "Nophica projected marker count");
            for (var i = 0; i < markers.Length; ++i)
                Check(Vector3.Distance(markers[i].Position.ToVec3(), projected[i].Position) < .00001f
                    && markers[i].Rotation.Rad == projected[i].Direction && markers[i].InsideBounds == projected[i].Inside,
                    $"Nophica first source projected marker difference {i}");
            Check(f.Native.Navigation(f.NativeViewer).All(z => z.Component != "FloralHaze"),
                "Nophica no forced march automatic zone");
        }
        Compare();
        f.Frame(.2, packet: new MechanicEventMapEffect(0x39, 0x00020001), native: () => f.Region.MapEffect(0x39, 0x00020001)); Compare();
        foreach (var (point, rotation) in new[] { (f.Center, .713f),
            (f.Center + new Vector3(23, 0, 9), -.42f), (f.Center + new Vector3(40, 0, 0), 0f) })
        {
            f.Change(100, a => a with { Position = point, Rotation = rotation }); f.Frame(.21); Compare();
        }
        f.Change(100, a => a with { Statuses = [] }); f.Frame(.3); Compare();
        Check(!f.Native.NophicaMovements(f.NativeViewer).Any(), "Nophica physical slot59 Lose removes first pending direction");
    }

    private static void NophicaRetirement()
    {
        using var f = NophicaFixture(); f.Frame(0);
        void Retire(string name)
        {
            var type = typeof(NophicaModuleType).Assembly.GetType(typeof(NophicaModuleType).Namespace + "." + name, true)!;
            typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
            f.Native.DeactivateNophica(name);
        }
        ActivateNophicaSource(f, "SowingCircle");
        f.Change(20, a => a with { Cast = f.Spell(31764, .1) }); f.Frame(.1);
        Check(f.Native.NophicaSowing.Lines.Count == 1, "Nophica source reference exists before retirement");
        Retire("SowingCircle");
        Check(f.Native.NophicaSowing.Lines.Count == 0, "Nophica retirement releases original caster immediately");
        ActivateNophicaSource(f, "FloralHaze");
        f.Change(100, a => a with { Statuses = [new(3538, 0, 1, START.AddSeconds(8))] }); f.Frame(.2);
        Retire("FloralHaze");
        Check(f.Native.NophicaFloral.State.Count == 0, "Nophica retirement releases March actor state");
        ActivateNophicaSource(f, "MatronsBreath");
        Retire("MatronsBreath");
        Check(f.Native.NophicaBreath == null, "Nophica retirement releases old flowers");
    }

    private static void NophicaColdActorTypes()
    {
        using var f = NophicaFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(300, 0x1EB843, f.Center) with { Kind = 1, SubKind = 4 });
        f.Actors.Add(Cll1Fixture.Actor(301, 0x1EB845, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(302, 0x233C, f.Center) with { Kind = 2, SubKind = 2,
            Statuses = [new(3538, 999, 1, START.AddSeconds(8)) { SlotIndex = 59 }] });
        f.Frame(.1);
        ActivateNophicaSource(f, "MatronsBreath");
        ActivateNophicaSource(f, "FloralHaze"); f.Tick(.1);
        Check(f.Native.NophicaBreath!.Flowers.Count == 0 && f.Native.NophicaFloral.State[302].Pending.Count == 1,
            "Nophica cold Created excludes player but status includes Pet");
        f.Change(302, a => a with { Statuses = [] }); f.Frame(.2);
        var source = f.Source!.Components.OfType<GenericForcedMarch>().Single();
        Check(source.State[302].PendingMoves.Count == 1 && f.Native.NophicaFloral.State[302].Pending.Count == 1,
            "Nophica hot Pet status Lose suppressed without undoing cold replay");
    }

    private static void NophicaBaitIdentity()
    {
        using var f = NophicaFixture(); f.Frame(0);
        var source = (BaitAwayCast)ActivateNophicaSource(f, "HeavensEarth");
        f.Change(20, a => a with { Cast = f.Spell(31779, .1, target: 100) }); f.Frame(.1);
        var actor = f.Session.World.Actors.Find(20)!;
        var spell = actor.CastInfo!;
        source.OnCastStarted(actor, spell); f.Native.Start(f.Native.Actors[20]); f.Compare();
        Check(source.CurrentBaits.Count == 2 && f.Native.Casts.Count(c => c.Rule.Component == "HeavensEarth") == 2,
            "Nophica original duplicate Start retained");
        f.Effect(.2, 31779);
        Check(source.NumCasts == f.Native.NophicaCount("HeavensEarth") && source.CurrentBaits.Count == 2,
            "Nophica Heavens Effect counter without consumption");
        var finish = spell.Clone(); finish.TargetID = 999;
        source.OnCastFinished(actor, finish); f.Native.Finish(f.Native.Actors[20], f.Native.Actors[20].Cast! with { TargetId = 999 });
        f.Compare();
        Check(source.CurrentBaits.Count == 1 && f.Native.Casts.Count(c => c.Rule.Component == "HeavensEarth") == 1,
            "Nophica Finish source first deletion ignores target and does not increment");
        var original = f.Native.Casts.Single(c => c.Rule.Component == "HeavensEarth").Target!;
        var snapshot = f.Actors.Single(a => a.Id == 100);
        f.Actors.RemoveAll(a => a.Id == 100); f.Frame(.3, compare: false);
        f.Actors.Add(snapshot); f.Frame(.4);
        Check(original.Destroyed && !ReferenceEquals(original, f.NativeViewer)
            && f.Native.CircleBaitViews(f.NativeViewer, NophicaCatalog.Definition.Rules.Single(r => r.Component == "HeavensEarth")).Single().Outline
            && !f.Native.NophicaPriorityPlayers(f.NativeViewer).Any(),
            "Nophica drawing uses target ID while AI and priority retain original reference");
        f.Change(20, a => a with { Dead = true }); f.Frame(.5);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(31779, .6, target: 101) });
        f.Frame(.6);
        var damage = f.Native.DamageForHost(f.NativeViewer).Single();
        Check(damage.Mask == 2 && damage.Activation == f.Native.Casts.First(c => c.Rule.Component == "HeavensEarth").Activation
            && damage.Type == "Raidwide", "Nophica live target mask with original raw dead head activation and source Raidwide tag");
    }

    private static void NophicaNormalTimeline()
    {
        using var f = NophicaFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Frame(0);
        double time = 0;
        double Next() => time += .05;
        void Compare() { f.Compare(); CompareNophicaTimeline(f); }
        void Cast(ulong id, uint action)
        {
            var at = Next();
            f.Change(id, a => a with { Cast = action == 0 ? null : f.Spell(action, at, target: 100) });
            f.Frame(at); Compare();
        }
        void Effect(uint action) { f.Effect(Next(), action); Compare(); }
        for (var guard = 0; guard < 250 && f.Native.NophicaTimeline!.StateId != 0xFF0000; ++guard)
        {
            var s = f.Source!.StateMachine.ActiveState!; var group = s.ID >> 16; var low = s.ID & 0xFFFF;
            if (s.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
            {
                var action = group switch
                {
                    0 or 5 or 0xA or 0xB => 31780u,
                    1 => low == 0 ? 31752u : low is 0x10 or 0x20 ? 32792u : 31773u,
                    2 => 31755u,
                    3 => low == 0 ? 31752u : low == 0x10 ? 32235u : low is 0x20 or 0x30 ? 32794u : 31774u,
                    4 or 7 => 31775u,
                    6 or 0xC => low switch { 0 => 31752u, 0x10 => 32235u, 0x20 => 31769u,
                        0x40 => 31756u, 0x60 or 0x120 => 32792u, 0x100 => 31761u, _ => 31773u },
                    8 => 31766u,
                    9 => 31778u,
                    _ => throw new InvalidOperationException($"Unknown Nophica Start {s.ID:X}"),
                };
                Cast(1, action);
            }
            else if (s.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd))
            {
                if (f.Native.NophicaHas("SummerShade")) Cast(20, 31759);
                if (f.Native.NophicaHas("HeavensEarth")) Cast(20, 31779);
                Cast(1, 0);
                if (group == 2 || group is 6 or 0xC && low == 0x41) Cast(20, 31758);
            }
            else if (s.Name == "In/out")
            {
                Effect(31759); Cast(20, 0);
            }
            else if (s.Name == "Criss-cross 1")
            {
                if (!f.Native.Casts.Any(c => c.Rule.Component == "ReapersGale")) Cast(20, 31758);
                Effect(31758);
            }
            else if (s.Name is "Criss-cross 2" or "Puddles + Criss-cross 2") Cast(20, 0);
            else if (group is 4 or 7) Effect(31776);
            else if (group is 6 or 0xC && low == 0x30) Cast(21, 31772);
            else if (group is 6 or 0xC && low == 0x110)
            {
                Cast(20, 31764); Cast(20, 0);
            }
            else throw new InvalidOperationException($"Unknown Nophica condition {s.ID:X}/{s.Name}");
        }
        Check(f.Native.NophicaTimeline!.StateId == 0xFF0000 && f.Native.NophicaTimeline.Diagnostics.Count == 0
            && f.Native.ActiveRules.Select(r => r.Component).SequenceEqual(new[] { "ArenaBounds" }),
            $"Nophica complete normal chain reaches TODO tail without overdue state={f.Native.NophicaTimeline.StateId:X} diagnostics={string.Join(";", f.Native.NophicaTimeline.Diagnostics)}");
    }
}
