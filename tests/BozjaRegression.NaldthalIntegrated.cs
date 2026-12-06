using System.Collections;
using System.Numerics;
using System.Runtime.CompilerServices;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunNaldthalIntegrated(Action<string, Action> run)
    {
        run("Naldthal source integrated seventeen components complete timeline metadata overdue targetability and permanent tail", NaldthalTimelineMetadata);
        run("Naldthal source integrated custom cold and hot input all output surfaces real Effect ordinary Finish", NaldthalIntegratedInputs);
        run("Naldthal source exact charge complement overlap zero axes contours segments and Scales rectangle", NaldthalChargeGeometry);
        run("Naldthal source hot new Flux actor tether before cast distinct cold replay order", NaldthalHotFluxCreation);
        run("Naldthal source complete real event timeline early conditions original resets and both Flux lengths", NaldthalNormalTimeline);
        run("Naldthal source real status slots hot immunity threshold cold reset and Pet weight replay", NaldthalStatusInputs);
    }

    private static void CompareNaldthalTimeline(CastrumFixture f)
    {
        var source = MechanicTimeline.Capture(f.Source!)!;
        var actual = f.Native.NaldthalTimeline!.Capture()!;
        Check(source.PhaseIndex == actual.PhaseIndex && source.PhaseName == actual.PhaseName
            && source.ElapsedInState == actual.ElapsedInState
            && source.Entries.Select(s => (s.StateId, s.Name, s.ExpectedEnd, (int)s.Hints))
                .SequenceEqual(actual.Entries.Select(s => (s.StateId, s.Name, s.ExpectedEnd, (int)s.Hints))),
            $"Naldthal exact full timeline state {f.Native.NaldthalTimeline.StateId:X}");
    }

    private static void NaldthalTimelineMetadata()
    {
        using var f = NaldthalFixture(); f.Frame(0);
        var states = new List<StateMachine.State>();
        for (var state = f.Source!.StateMachine.Phases[0].InitialState; state != null; state = state.NextStates?.SingleOrDefault()) states.Add(state);
        var steps = ((IEnumerable)typeof(BozjaDelubrumTimeline).GetField("steps", BYREGOT_FLAGS)!
            .GetValue(f.Native.NaldthalTimeline)!).Cast<ITuple>().ToArray();
        Check(states.Count == steps.Length && f.Native.ActiveRules.Count() == 17, "Naldthal full source state and component count");
        for (var i = 0; i < steps.Length; ++i)
        {
            var hints = (int)(MasterPlayer.Scripting.ScriptTimelineHint)steps[i][8]!;
            if (i + 1 < steps.Length && (uint)steps[i][0]! >> 16 == (uint)steps[i + 1][0]! >> 16) hints |= 1;
            Check(states[i].ID == (uint)steps[i][0]! && states[i].Duration == (float)steps[i][1]!
                && states[i].Name == (string)steps[i][2]! && (int)states[i].EndHint == hints,
                $"Naldthal source state metadata {i}/{states[i].ID:X} hints={(int)states[i].EndHint}/{hints}");
        }
        CompareNaldthalTimeline(f);
        for (var i = 0; i < 250 && f.Native.NaldthalTimeline!.StateId != 0xFF0000; ++i)
        {
            var state = f.Source.StateMachine.ActiveState!;
            var at = (f.Native.Now - START).TotalSeconds + 200;
            if (state.ID is 0xE0010 or 0xE0120)
                f.Change(1, a => a with { Targetable = state.ID == 0xE0120 });
            f.Change(1, a => a with { Cast = state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart)
                ? f.Spell(999, at) with { IsSpell = false } : null });
            f.Frame(at); CompareNaldthalTimeline(f);
        }
        Check(f.Native.NaldthalTimeline!.StateId == 0xFF0000, "Naldthal overdue path reaches exact permanent tail");
        f.Frame(100000); CompareNaldthalTimeline(f);
        f.Change(1, a => a with { Hp = 0 }); f.Frame(100001, compare: false);
        Check(!f.Native.Active && f.Native.NaldthalTimeline == null && !f.Native.ActiveRules.Any(),
            "Naldthal death clears current Exit resets and final components");
    }

    private static void NaldthalIntegratedInputs()
    {
        using var f = NaldthalFixture(false); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(29607) });
        f.Frame(.5);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.7);
        Check(f.Native.Visible().Count() == 1, "Naldthal cold activation materializes real Heat");
        f.Change(20, a => a with { Cast = null }); f.Frame(1);
        f.Effect(1.1, 29607);
        f.Frame(1.2, packet: new MechanicEventIcon(340, 101, 100), native: () => f.Region.Icon(100, 340, 101));
        f.Change(20, a => a with { Cast = f.Spell(29610, 2) }); f.Frame(2);
        f.Change(20, a => a with { Cast = null }); f.Frame(2.1);
        f.Change(20, a => a with { Cast = f.Spell(29639, 3, point: f.Center + Vector3.UnitX * 5) }); f.Frame(3);
        f.Change(20, a => a with { Cast = null }); f.Frame(4);
        f.Change(20, a => a with { Cast = f.Spell(28955, 5) }); f.Frame(5);
        f.Effect(5.1, 28955);
        f.Change(20, a => a with { Cast = null }); f.Frame(5.2);
        f.Change(20, a => a with { Cast = f.Spell(28957, 6) }); f.Frame(6);
        f.Effect(6.1, 28957);
        f.Change(20, a => a with { Cast = null }); f.Frame(6.2);
        f.Frame(7, packet: new MechanicEventActionEffect(20, 1, 29645, 101, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 29645, 101));
        f.Effect(7.1, 28960);
        f.Change(20, a => a with { Cast = f.Spell(29611, 8) }); f.Frame(8);
        f.Frame(8.1, packet: new MechanicEventActionEffect(20, 1, 29612, 101, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 29612, 101));
        f.Effect(8.2, 29613);
        f.Change(20, a => a with { Cast = null }); f.Frame(8.3);
        f.Change(20, a => a with { Cast = f.Spell(29634, 9) }); f.Frame(9);
        f.Effect(9.1, 29634);
        f.Change(20, a => a with { Cast = null }); f.Frame(9.2);
        Check(f.Native.NaldthalExaflares.Lines.Count == 2, "Naldthal real Exaflare Start action reaches both original lines");
    }

    private static void NaldthalChargeGeometry()
    {
        var center = new Vector3(750, 0, -750);
        var a = new NaldthalChargeLine(center, Vector3.UnitZ, 3);
        var b = new NaldthalChargeLine(center + Vector3.UnitX * 3, Vector3.UnitZ, 3);
        foreach (var lines in new[] { new[] { a }, new[] { a, a }, new[] { a, b }, new[] { a, a, a },
            new[] { new NaldthalChargeLine(center, Vector3.Zero, 3) }, new[] { a, new NaldthalChargeLine(center, Vector3.Zero, 3) } })
        {
            var shape = new NaldthalChargeNavigationTemplate(lines);
            var geometry = shape.Resolve(center, 0, null);
            Check(geometry.GetContours().Count > 0, "Naldthal exact charge finite complement contours");
            foreach (var epsilon in new[] { 0f, 1e-5f, .3f })
                for (var x = center.X - 8; x < center.X + 8; x += .713f)
                    for (var z = center.Z - 5; z < center.Z + 45; z += .731f)
                        Check(geometry.Contains(new(x, 0, z), epsilon) == (shape.Distance(x, z) <= epsilon),
                            "Naldthal charge complement direct raw predicate with epsilon");
        }
        var overlap = new NaldthalChargeNavigationTemplate([a, b]).Resolve(center, 0, null);
        var from = center + new Vector3(-2, 0, 20);
        var to = center + new Vector3(5, 0, 20);
        Check(!overlap.Contains(from, 0) && !overlap.Contains(to, 0) && overlap.Contains(center + new Vector3(1, 0, 20), 0)
            && overlap.IntersectsSegment(from, to, 0) && overlap.IntersectsSegment(to, from, 0),
            "Naldthal charge safe endpoints cannot cross overlap danger");
        var single = new NaldthalChargeNavigationTemplate([a]).Resolve(center, 0, null);
        Check(!single.IntersectsSegment(center + new Vector3(0, 0, 5), center + new Vector3(0, 0, 35), 0)
            && single.IntersectsSegment(center + new Vector3(0, 0, -200), center + new Vector3(0, 0, 200), 0),
            "Naldthal charge convex safe interior and clipped exterior segment");
        var scales = new NaldthalScales();
        var weighted = new BozjaActor(Cll1Fixture.Actor(70, 0x38A1, center - Vector3.UnitX * 5));
        scales.Gain(weighted, 3558, 0x1BB);
        var template = new NaldthalChargeNavigationTemplate([new(center + Vector3.UnitX, Vector3.UnitX, 30, 30)]);
        for (var x = center.X - 35; x < center.X + 35; x += .713f)
            for (var z = center.Z - 35; z < center.Z + 35; z += .731f)
                Check(template.Distance(x, z) == scales.NavigationDistance(center, new(x, 0, z)),
                    "Naldthal Scales reused rectangle family preserves exact offset raw SDF");
    }

    private static void NaldthalHotFluxCreation()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = NaldthalFixture(!cold); f.Frame(0);
            f.Change(1, a => a with { Cast = f.Spell(28946, 1) });
            if (!cold) f.Frame(1);
            f.Actors.Add(Cll1Fixture.Actor(70, 0x38A0, f.Center + Vector3.UnitX * 10) with
            {
                Tethers = [new(12, 1)],
                Cast = f.Spell(29746, 1.1, point: f.Center + Vector3.UnitX * 10),
            });
            if (cold) f.Change(1, a => a with { InCombat = true });
            f.Frame(1.1);
            var entry = f.Native.NaldthalOrder.Mechanics.Single();
            if (cold)
                Check(entry.Activation == f.Native.Now.AddSeconds(100)
                    && f.Native.NaldthalOrder.Diagnostics.Count == 1,
                    "Naldthal cold component preserves Cast before Tether missing index diagnostic and default clock");
            else
                Check(entry.Activation == f.Source!.CastFinishAt(f.Session.World.Actors.Find(70)!.CastInfo)
                    && f.Native.NaldthalOrder.Diagnostics.Count == 0,
                    "Naldthal hot new actor Tether creates entry before helper Cast corrects its clock");
        }
    }

    private static void NaldthalNormalTimeline()
    {
        using var f = NaldthalFixture(); f.Frame(0);
        var time = 0d;
        double Next() => time += .03125;
        void Compare()
        {
            CompareNaldthalTimeline(f);
            var source = (BossMod.Components.GenericKnockback)f.Source!.Components
                .Single(c => c.GetType().Name == "FortuneFluxKnockback");
            Check(source.CalculateMovements(0, f.Viewer).Select(m => (m.from.ToVec3(), m.to.ToVec3()))
                .SequenceEqual(f.Native.NaldthalMovements(f.NativeViewer)),
                "Naldthal integrated sequential Flux movements");
        }
        void Cast(ulong actor, uint action, Vector3? point = null)
        {
            var at = Next();
            f.Change(actor, a => a with { Cast = action == 0 ? null : f.Spell(action, at, point: point),
                Rotation = action is 29634 or 29637 ? .47f : a.Rotation });
            f.Frame(at); Compare();
        }
        void Effect(uint action, ulong actor = 20, ulong target = 0)
        {
            f.Frame(Next(), packet: new MechanicEventActionEffect(actor, 1, action, target, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(actor, action, target));
            Compare();
        }
        void Exaflares()
        {
            Cast(1, 0);
            for (var i = 0; i < 4; ++i)
            {
                var id = (ulong)(30 + i);
                if (!f.Actors.Any(a => a.Id == id)) f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, f.Center));
                f.Change(id, a => a with { Position = f.Center, Rotation = .47f });
                Cast(id, 29634);
            }
            for (var i = 0; i < 4; ++i)
            {
                Effect(29634, (ulong)(30 + i));
                Cast((ulong)(30 + i), 0);
            }
            var guard = 0;
            while (f.Native.NaldthalExaflares.Lines.Count > 0 && ++guard < 60)
            {
                var line = ((BossMod.Components.Exaflare)f.Source!.Components.Single(c => c.GetType().Name == "OnceAboveEverBelow")).Lines[0];
                f.Change(30, a => a with { Position = line.Next.ToVec3(), Rotation = Angle.FromDirection(line.Advance).Rad });
                Effect(29635, 30);
            }
            Check(guard < 60 && f.Native.NaldthalExaflares.NumCasts > 30
                && f.Native.NaldthalExaflares.Diagnostics.Count == 0,
                "Naldthal actual first and rest events drain all duplicated lines beyond thirty");
        }
        for (var guard = 0; guard < 250 && f.Native.NaldthalTimeline!.StateId != 0xFF0000; ++guard)
        {
            var state = f.Source!.StateMachine.ActiveState!;
            var group = state.ID >> 16;
            var low = state.ID & 0xFFFF;
            if (state.ID is 0x10001 or 0x30001 or 0x130001)
            {
                Cast(20, 29607); Cast(1, 0); Cast(20, 0); Effect(29607);
            }
            else if (state.ID is 0x80002 or 0x110002) Exaflares();
            else if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
            {
                var action = group switch
                {
                    0 or 2 or 6 or 0x10 or 0x12 or 0x18 => 28904u,
                    1 or 3 => 29605u,
                    4 => 28958u,
                    5 => 28954u,
                    7 => low == 0 ? 29611u : 28904u,
                    8 or 0x11 => low == 0 ? 29632u : 28956u,
                    9 or 0xB or 0x14 => 29367u,
                    0xA => 28942u,
                    0xC or 0xD => low == 0 ? 28945u : low == 0x10 ? 29578u : low == 0x20 ? 29721u : 28947u,
                    0xE => low == 0 ? 28962u : 28965u,
                    0x13 => low == 0 ? 29643u : 28954u,
                    0x15 => low == 0 ? 28942u : 29369u,
                    0x16 => 28956u,
                    0x17 => 28961u,
                    _ => throw new InvalidOperationException($"Unhandled Naldthal cast {state.ID:X}"),
                };
                Cast(1, action);
                if (group == 4)
                {
                    Cast(20, 28959);
                    Effect(29645, target: 101);
                }
                if (group is 0xC or 0xD && low is 0 or 0x10 or 0x20)
                {
                    var id = (ulong)(80 + (group - 0xC) * 3 + low / 16);
                    f.Actors.Add(Cll1Fixture.Actor(id, 0x38A0, f.Center + Vector3.UnitX * (10 + low))
                        with { Tethers = [new(12, 1)] });
                    f.Frame(Next()); Compare();
                }
            }
            else if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd)) Cast(1, 0);
            else if (group == 4)
            {
                if (low == 2) Cast(20, 0);
                else Effect(28960);
            }
            else if (group == 5) Effect(28955);
            else if (group is 7 or 0x13) Effect(29613);
            else if (group is 9 or 0xB or 0x14 || group == 0x15 && low == 0x102) Effect(29368);
            else if (group is 0xA or 0x15)
            {
                if (low == 0x10) Cast(20, 28944);
                else if (low == 0x20) Effect(28944);
                else Cast(20, 0);
            }
            else if (group is 0xC or 0xD)
            {
                var action = low switch { 0x110 => 29744u, 0x120 => 29745u, _ => 29749u };
                Cast(20, action, f.Native.NaldthalOrder.Mechanics[(int)((low - 0x110) / 16)].Origin);
                Cast(20, 0);
            }
            else if (group == 0xE)
            {
                if (low is 0x10 or 0x120)
                {
                    f.Change(1, a => a with { Targetable = low == 0x120 });
                    f.Frame(Next()); Compare();
                }
                else if (low == 0x20)
                {
                    f.Actors.Add(Cll1Fixture.Actor(70, 0x38A1, f.Center - Vector3.UnitX * 10));
                    f.Frame(Next()); Compare();
                }
                else if (low == 0x30)
                {
                    f.Change(70, a => a with { Targetable = false });
                    f.Frame(Next()); Compare();
                }
                else Effect(29561);
            }
            else if (group == 0x16) Effect(28957);
            else throw new InvalidOperationException($"Unhandled Naldthal condition {state.ID:X}");
        }
        Check(f.Native.NaldthalTimeline!.StateId == 0xFF0000 && f.Native.NaldthalTimeline.Diagnostics.Count == 0,
            "Naldthal all real events reach permanent tail without overdue or unexpected casts");
    }

    private static void NaldthalStatusInputs()
    {
        using var f = NaldthalFixture(); f.Frame(0);
        f.Change(100, a => a with { Statuses = [new(1209, 0, 100, START.AddSeconds(5)) { SlotIndex = 59 },
            new(3558, 0x1BD, 100, START.AddSeconds(50)) { SlotIndex = 58 }] });
        f.Actors.Add(Cll1Fixture.Actor(70, 0x38A0, f.Center) with { Kind = 2, SubKind = 2,
            Statuses = [new(3558, 0x1BC, 70, START.AddSeconds(50)) { SlotIndex = 59 }] });
        f.Frame(.1);
        Check(f.Native.NaldthalScales.Weights.Count == 1, "Naldthal hot Pet status excluded while real slot58 player weight dispatches");
        f.Change(1, a => a with { Cast = f.Spell(28945, .2) }); f.Frame(.2);
        f.Actors.Add(Cll1Fixture.Actor(71, 0x38A0, f.Center) with { Tethers = [new(12, 1)],
            Cast = f.Spell(29744, 1, total: 3.9f) });
        f.Frame(1);
        Check(f.Native.NaldthalMovements(f.NativeViewer).Any(), "Naldthal original immunity expiry precedes corrected KB activation");
        f.Change(100, a => a with { Statuses = a.Statuses.Select(s => s.Id == 1209 ? s with { ExpiresAt = START.AddSeconds(5.5) } : s).ToArray() });
        f.Frame(1.1);
        Check(f.Native.NaldthalMovements(f.NativeViewer).Any(), "Naldthal half-second physical extension does not dispatch a hot Gain");
        void Reset(string component)
        {
            var type = f.Source!.Components.Single(c => c.GetType().Name == component).GetType();
            typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
            typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
            f.Native.ResetNaldthal(component);
            f.Compare();
        }
        Reset("FortuneFluxKnockback");
        Check(!f.Native.NaldthalMovements(f.NativeViewer).Any(), "Naldthal cold KB Reset reads current physical immunity clock");
        Reset("TippedScales");
        Check(f.Native.NaldthalScales.Weights.Select(w => w.Weight).SequenceEqual([1, 8]),
            "Naldthal cold weight Reset replays player and Pet real slot59");
        f.Change(100, a => a with { Statuses = [] }); f.Frame(1.2);
        Check(f.Native.NaldthalScales.Weights.Count == 2 && f.Native.NaldthalMovements(f.NativeViewer).Any(),
            "Naldthal hot Lose clears immunity classification but preserves historical weights");
    }
}
