using System.Collections;
using System.Numerics;
using System.Runtime.CompilerServices;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static CastrumFixture AlthykFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: AlthykCatalog.Definition) { ContentFinderOverride = 911 };
        f.Actors.Add(Cll1Fixture.Actor(2, 0x3CE0, AlthykCatalog.Center + Vector3.UnitX * 3));
        return f;
    }

    private static void CompareAlthykTimeline(CastrumFixture f)
    {
        var source = MechanicTimeline.Capture(f.Source!);
        var actual = f.Native.AlthykTimeline!.Capture()!;
        Check(source.PhaseIndex == actual.PhaseIndex && source.PhaseName == actual.PhaseName
            && source.ElapsedInState == actual.ElapsedInState
            && source.Entries.Select(e => (e.StateId, e.Name, e.ExpectedEnd, (int)e.Hints))
                .SequenceEqual(actual.Entries.Select(e => (e.StateId, e.Name, e.ExpectedEnd, (int)e.Hints))),
            $"Althyk timeline first difference {f.Source!.StateMachine.ActiveState?.ID:X}/{f.Native.AlthykTimeline.StateId:X}\n"
                + string.Join("/", source.Entries.Select(e => $"{e.StateId:X}:{e.Name}:{e.Hints}")) + "\n"
                + string.Join("/", actual.Entries.Select(e => $"{e.StateId:X}:{e.Name}:{e.Hints}")));
    }

    private static void AlthykTimelineBranch(bool gaze)
    {
        using var f = AlthykFixture(); f.Frame(0); CompareAlthykTimeline(f);
        f.Change(2, a => a with { Cast = f.Spell(31288, 1, total: 4.5f) }); f.Frame(1);
        CompareAlthykTimeline(f);
        f.Change(100, a => a with { Statuses = [new(gaze ? 3385u : 3387u, 0, 2, START.AddSeconds(30))] });
        f.Change(2, a => a with { Cast = null }); f.Frame(6);
        CompareAlthykTimeline(f);
        Check(f.Native.AlthykTimeline!.StateId == (gaze ? 0x01000000u : 0x02000000u), "Althyk actual cold-selected state branch");
        var expectedStates = new List<StateMachine.State>();
        for (var state = f.Source!.StateMachine.ActiveState; state != null; state = state.NextStates?.SingleOrDefault())
            expectedStates.Add(state);
        var steps = ((IEnumerable)typeof(BozjaDelubrumTimeline).GetField("steps", BYREGOT_FLAGS)!
            .GetValue(f.Native.AlthykTimeline)!).Cast<ITuple>().Skip(3).ToArray();
        Check(expectedStates.Count == steps.Length, $"Althyk branch metadata states {expectedStates.Count}/{steps.Length}");
        for (var i = 0; i < steps.Length; ++i)
        {
            var hint = (int)(MasterPlayer.Scripting.ScriptTimelineHint)steps[i][8]!;
            if (i + 1 < steps.Length && (uint)steps[i][0]! >> 16 == (uint)steps[i + 1][0]! >> 16) hint |= 1;
            Check(expectedStates[i].ID == (uint)steps[i][0]! && expectedStates[i].Duration == (float)steps[i][1]!
                && expectedStates[i].Name == (string)steps[i][2]! && (int)expectedStates[i].EndHint == hint,
                $"Althyk branch metadata first difference {expectedStates[i].ID:X}: source={expectedStates[i].Duration}/{expectedStates[i].Name}/{expectedStates[i].EndHint}, native={steps[i][0]:X}/{steps[i][1]}/{steps[i][2]}/{hint}");
        }
        double time = 6;
        for (var guard = 0; guard < 250 && f.Native.AlthykTimeline.StateId != (gaze ? 0x01FF0000u : 0x02FF0000u); ++guard)
        {
            var state = f.Source.StateMachine.ActiveState!;
            time += 200;
            if (state.Comment.StartsWith("Cast start: "))
            {
                var action = uint.Parse(state.Comment["Cast start: ".Length..]);
                var id = action is 31288 or 31290 or 31295 or 31300 ? 2ul : 1ul;
                f.Change(id, a => a with { Cast = f.Spell(action, time) });
            }
            else if (state.Comment == "Cast end")
            {
                f.Change(1, a => a with { Cast = null }); f.Change(2, a => a with { Cast = null });
            }
            f.Frame(time); CompareAlthykTimeline(f);
        }
        Check(f.Native.AlthykTimeline.StateId == (gaze ? 0x01FF0000u : 0x02FF0000u), "Althyk both complete branch chains reach source TODO tail");
        f.Change(1, a => a with { Dead = true, Hp = 0 }); f.Frame(time + 1);
        Check(f.Native.Active, "Althyk primary death alone retains phase and second original boss");
        f.Change(2, a => a with { Hp = 0 }); f.Frame(time + 2);
        Check(f.Native.Active, "Althyk HP zero without dead does not end phase");
        f.Change(2, a => a with { Dead = true }); f.Frame(time + 3);
        Check(f.Native.Completed && !f.Native.Active && f.Native.AlthykTimeline == null, "Althyk both dead release actual phase");
    }

    private static void AlthykPrimaryGeneration()
    {
        using var f = AlthykFixture();
        f.Frame(0);
        var original = f.Native.Primary;
        var source = f.Source!;
        var sourceOriginal = source.PrimaryActor;
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(1);
        Check(f.Native.Active && original!.Destroyed, "Althyk original destroyed primary retains active Nymeia phase");
        f.Actors.Add(Cll1Fixture.Actor(1, 0x3CDF, AlthykCatalog.Center));
        f.Frame(2);
        Check(!ReferenceEquals(original, f.Native.Primary) && !ReferenceEquals(source.PrimaryActor, sourceOriginal)
            && !source.PrimaryActor.IsDestroyed, "Althyk manager rebinds same ID replacement primary");
        CompareAlthykTimeline(f);
        f.Change(2, a => a with { Dead = true });
        f.Frame(3);
        Check(source.StateMachine.ActiveState != null && f.Native.Active,
            "Althyk living replacement primary retains phase after original Nymeia dies");
        f.Change(1, a => a with { Dead = true });
        f.Frame(4);
        Check(source.StateMachine.ActiveState == null && f.Native.Completed && !f.Native.Active,
            "Althyk replacement primary and original Nymeia death finish phase");
    }
}
