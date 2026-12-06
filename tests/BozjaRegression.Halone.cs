using System.Collections;
using System.Numerics;
using System.Runtime.CompilerServices;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunHalone(Action<string, Action> run)
    {
        run("Halone source both phase metadata overdue conditions persistent tail and death", HaloneTimelineMetadata);
        run("Halone source Doom three clocks cross action first caster Finish dynamic Raid64 and nonparty viewer", HaloneDoomEvents);
        run("Halone source all simple counters bait stacks spread cold ordinary Finish versus Effect", HaloneStandardEvents);
        run("Halone source cold custom original actor order Octagons Map lifecycle and module add generations", HaloneCustomEvents);
        run("Halone source complete normal two phase event chain early conditions cold windows and component order", HaloneNormalTimeline);
        run("Halone source interrupted phase exits pending custom cast before adds and late history does not reactivate", HaloneInterruptedPhase);
        run("Halone source merged priorities original generations high slot NPC targets and custom marker clamp", HalonePriorityEvents);
    }

    private static CastrumFixture HaloneFixture(bool combat = true)
        => new(combat, alliance: HaloneCatalog.Definition) { ContentFinderOverride = 911 };

    private static BossComponent ActivateHaloneSource(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ActivateHalone(name);
        return f.Source.Components.Single(c => c.GetType().Name == name);
    }

    private static void CompareHaloneTimeline(CastrumFixture f)
    {
        var expected = MechanicTimeline.Capture(f.Source!)!;
        var actual = f.Native.HaloneTimeline!.Capture()!;
        Check(expected.PhaseIndex == actual.PhaseIndex && expected.PhaseName == actual.PhaseName
            && expected.ElapsedInState == actual.ElapsedInState
            && expected.Entries.Select(e => (e.StateId, e.Name, e.ExpectedEnd, (int)e.Hints))
                .SequenceEqual(actual.Entries.Select(e => (e.StateId, e.Name, e.ExpectedEnd, (int)e.Hints))),
            $"Halone first timeline difference {f.Native.HaloneTimeline.StateId:X}");
    }

    private static void HaloneTimelineMetadata()
    {
        using var f = HaloneFixture(); f.Frame(0);
        for (var phase = 0; phase < 2; ++phase)
        {
            if (phase == 1)
            {
                f.Change(1, a => a with { Cast = null, Targetable = false }); f.Frame(1);
                Check(f.Native.Active && !f.Native.Completed && f.Native.HalonePhase == 1, "Halone disappearance enters adds without completion");
            }
            var states = new List<StateMachine.State>();
            for (var s = f.Source!.StateMachine.Phases[phase].InitialState; s != null; s = s.NextStates?.SingleOrDefault()) states.Add(s);
            var steps = ((IEnumerable)typeof(BozjaDelubrumTimeline).GetField("steps", BYREGOT_FLAGS)!
                .GetValue(f.Native.HaloneTimeline)!).Cast<ITuple>().ToArray();
            Check(states.Count == steps.Length, "Halone complete source phase state count");
            for (var i = 0; i < states.Count; ++i)
            {
                var hints = (int)(MasterPlayer.Scripting.ScriptTimelineHint)steps[i][8]!;
                if (i + 1 < steps.Length && (uint)steps[i][0]! >> 16 == (uint)steps[i + 1][0]! >> 16) hints |= 1;
                Check(states[i].ID == (uint)steps[i][0]! && states[i].Duration == (float)steps[i][1]!
                    && states[i].Name == (string)steps[i][2]! && (int)states[i].EndHint == hints,
                    $"Halone metadata first difference phase {phase} state {states[i].ID:X}");
            }
            CompareHaloneTimeline(f);
        }
        double at = 1;
        for (var guard = 0; guard < 250 && f.Native.HaloneTimeline!.StateId != 0x01FF0000; ++guard)
        {
            var state = f.Source!.StateMachine.ActiveState!;
            at += 200;
            f.Change(1, a => a with
            {
                Targetable = state.ID == 0x01000300 || a.Targetable,
                Cast = state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart)
                    ? f.Spell(999, at) with { IsSpell = false } : null,
            });
            f.Frame(at); CompareHaloneTimeline(f);
        }
        Check(f.Native.HaloneTimeline!.StateId == 0x01FF0000, "Halone reaches phase two permanent TODO tail");
        f.Frame(at + 1000); CompareHaloneTimeline(f);
        f.Change(1, a => a with { Dead = true }); f.Frame(at + 1001);
        Check(!f.Native.Active && f.Native.Completed && f.Native.HaloneTimeline == null && !f.Native.ActiveRules.Any(),
            "Halone death releases all dynamic components");
    }

    private static void HaloneDoomEvents()
    {
        using var f = HaloneFixture(); f.Frame(0);
        var source = (GenericTowers)ActivateHaloneSource(f, "DoomSpear");
        f.Change(20, a => a with { Cast = f.Spell(32945, .1, 9) }); f.Frame(.1);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(32943, .2, 3, f.Center + Vector3.UnitX * 18) });
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233C, f.Center) with { Cast = f.Spell(32944, .2, 6, f.Center - Vector3.UnitX * 18) });
        f.Frame(.2);
        void Compare()
        {
            f.Compare();
            var towers = f.Native.Towers;
            Check(source.Towers.Count == towers.Length && source.NumCasts == f.Native.HaloneCount("DoomSpear"),
                "Halone raw tower count and ordinary Finish counter");
            for (var i = 0; i < towers.Length; ++i)
                Check(source.Towers[i].ActorID == towers[i].Source.Actor.Id
                    && source.Towers[i].Position.ToVec3() == towers[i].Origin && source.Towers[i].Activation == towers[i].Activation
                    && source.Towers[i].NumInside(f.Source!) == f.Native.NumInside(towers[i]),
                    "Halone ordered tower clocks and dynamic current party count");
            if (towers.Length == 0) return;
            foreach (var zone in f.Native.Navigation(f.NativeViewer).Where(z => z.Component == "DoomSpear"))
                Check(zone.Activation == towers[0].Activation, "All tower navigation uses the first raw tower clock");
            Check(f.Native.DamageForHost(f.NativeViewer).Single().Activation == towers[0].Activation,
                "Tower joint damage uses the first raw clock");
        }
        Compare();
        foreach (var slot in new[] { 8, 23, 24, 63 })
        {
            var id = (ulong)(1000 + slot);
            f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, f.Center)); // allied NPCs count too
            f.Party.Add(new(slot, "", id));
        }
        f.Actors.Add(Cll1Fixture.Actor(2000, 0, f.Center) with { Kind = 1 });
        f.Frame(.3); Compare();
        Check(f.Native.NumInside(f.Native.Towers[0]) == 4, "Party64 NPCs count and nonparty OID0 does not");
        f.Change(1063, a => a with { Dead = true }); f.Party.RemoveAll(p => p.Slot == 24);
        f.Frame(.4); Compare();
        Check(f.Native.NumInside(f.Native.Towers[0]) == 2, "Death and leaving party update the tower immediately");
        var nonparty = f.Native.Actors[2000];
        var hints = new BossComponent.TextHints();
        source.AddHints(-1, f.Session.World.Actors.Find(2000)!, hints);
        Check(hints.SequenceEqual(f.Native.Hints(nonparty).Select(h => (h.Text, h.Risky))),
            "Empty ForbiddenSoakers permits a nonparty viewer");
        f.Effect(.5, 32945); Compare();
        Check(source.NumCasts == 0 && f.Native.Towers.Length == 3, "Doom Effect does not consume or count");
        var finish = NaldthalSpell(32943);
        source.OnCastFinished(f.Session.World.Actors.Find(20)!, finish);
        f.Native.Finish(f.Native.Actors[20], f.Spell(32943)); Compare();
        Check(f.Native.Towers.Select(t => t.Source.Actor.Id).SequenceEqual(new ulong[] { 21, 22 }),
            "Cross action Finish consumes caster first entry");
        source.OnCastFinished(f.Source!.PrimaryActor, finish);
        f.Native.Finish(f.Native.Primary!, f.Spell(32943)); Compare();
        Check(f.Native.HaloneCount("DoomSpear") == 2 && f.Native.Towers.Length == 2, "Unknown caster recognized Finish still counts");
    }

    private static void HaloneStandardEvents()
    {
        foreach (var name in new[] { "RainOfSpearsFirst", "RainOfSpearsRest", "FurysAegis", "WrathOfHalone", "Niphas", "IceDart", "IceRondel", "SpearsThree" })
        {
            using var f = HaloneFixture(); f.Frame(0);
            var rule = HaloneCatalog.Definition.Rules.Single(r => r.Component == name);
            f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], .1, 5.137f) }); f.Frame(.1);
            var source = ActivateHaloneSource(f, name); f.Compare();
            f.Effect(.2, rule.Actions[0]);
            if (rule.Kind is BozjaRuleKind.Stack or BozjaRuleKind.Spread or BozjaRuleKind.CircleBait)
                Check(f.Native.Casts.Count == 1, "Targeted ordinary Finish component ignores Effect for list consumption");
            f.Change(20, a => a with { Cast = null }); f.Frame(.3);
            Check(!f.Native.Casts.Any(), "Halone ordinary Finish consumes standard live cast");
            f.Effect(.4, rule.Actions[^1]);
            if (source is CastCounter counter && rule.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.CastCounter or BozjaRuleKind.CircleBait)
                Check(counter.NumCasts == f.Native.HaloneCount(name), "Halone real Effect count and ordinary Finish remain independent");
            ActivateHaloneSource(f, name); f.Compare();
            Check(f.Native.HaloneCount(name) == 0, "Halone component reconstruction resets counters");
        }
    }

    private static void HaloneCustomEvents()
    {
        foreach (var item in new (string Name, uint Action)[] { ("Tetrapagos", 32070u), ("ThousandfoldThrust", 32087u), ("WillOfTheFury", 32094u) })
        {
            using var f = HaloneFixture(); f.Frame(0);
            f.Change(20, a => a with { Cast = f.Spell(item.Action, .1, 5.137f) }); f.Frame(.1);
            ActivateHaloneSource(f, item.Name); f.Compare();
            f.Change(20, a => a with { Cast = null }); f.Frame(.2);
            f.Effect(.3, item.Action); f.Frame(.4);
            ActivateHaloneSource(f, item.Name); f.Compare();
            Check(!f.Native.Visible().Any(), "Custom component reconstruction does not replay retired cast history");
        }
        using var map = HaloneFixture(); map.Frame(0);
        ActivateHaloneSource(map, "Octagons");
        void Map(byte index, uint state, double at)
            => map.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => map.Region.MapEffect(index, state));
        Map(7, 0x00100008, .1); Map(7, 0x00020001, .2); Map(6, 0x00200004, .3);
        ActivateHaloneSource(map, "GlacialSpearSmall");
        map.Actors.Add(Cll1Fixture.Actor(71, 0x3DAE, map.Center)); map.Frame(.4);
        var first = map.Native.HaloneAdds(0x3DAE).Single();
        ActivateHaloneSource(map, "GlacialSpearSmall"); map.Compare();
        Check(ReferenceEquals(first, map.Native.HaloneAdds(0x3DAE).Single()), "Module lazy adds survive component recreation");
        var actor = map.Actors.Single(a => a.Id == 71); map.Actors.RemoveAll(a => a.Id == 71); map.Frame(.5);
        map.Actors.Add(actor); map.Frame(.6);
        Check(!ReferenceEquals(first, map.Native.HaloneAdds(0x3DAE).Single()), "Add destruction and replacement update original module list");
    }

    private static void HaloneInterruptedPhase()
    {
        using var f = HaloneFixture(); f.Frame(0);
        f.Change(1, a => a with { Cast = f.Spell(32121, .1) }); f.Frame(.1);
        f.Change(1, a => a with { Cast = null }); f.Frame(.2);
        f.Effect(.3, 32122); f.Effect(.4, 32123); f.Effect(.5, 32123);
        f.Change(1, a => a with { Cast = f.Spell(32069, .6) }); f.Frame(.6);
        f.Change(20, a => a with { Cast = f.Spell(32070, .7) }); f.Frame(.7);
        Check(f.Native.HaloneHas("Tetrapagos") && f.Native.Visible().Any(), "Interrupted phase begins with real active prediction");
        f.Change(1, a => a with { Targetable = false }); f.Frame(.8); CompareHaloneTimeline(f);
        Check(f.Native.HalonePhase == 1 && f.Native.Active && !f.Native.Completed
            && f.Native.ActiveRules.Select(r => r.Component).SequenceEqual(new[] { "GlacialSpearSmall", "Octagons" })
            && !f.Native.Visible().Any(), "Abrupt P1 unselectable retires all P1 components before P2");
        f.Change(20, a => a with { Cast = null }); f.Frame(.9);
        f.Effect(1, 32078);
        Check(!f.Native.HaloneHas("Tetrapagos"), "Late P1 Finish or Effect does not revive components");
    }

    private static void HalonePriorityEvents()
    {
        using var f = HaloneFixture(); f.Frame(0);
        ActivateHaloneSource(f, "SpearsThree");
        ActivateHaloneSource(f, "IceRondel");
        ActivateHaloneSource(f, "IceDart");
        f.Actors.Add(Cll1Fixture.Actor(1063, 0x233C, f.Center));
        f.Party.Add(new(63, "", 1063));
        f.Change(20, a => a with { Cast = f.Spell(32120, .1, target: 1063) }); f.Frame(.1);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(32103, .2, target: 101) });
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233C, f.Center) with { Cast = f.Spell(32102, .2, target: 1063) }); f.Frame(.2);
        void ComparePriority()
        {
            foreach (var member in f.Party.Where(p => p.EntityId != 100))
            {
                var actor = f.Session.World.Actors.Find(member.EntityId)!;
                var expected = BossComponent.PlayerPriority.Irrelevant;
                uint color = 0;
                foreach (var component in f.Source!.Components)
                {
                    var candidate = component.CalcPriority(0, f.Viewer, member.Slot, actor, ref color);
                    if (candidate > expected) expected = candidate;
                }
                var actual = f.Native.HalonePriorityPlayers(f.NativeViewer).FirstOrDefault(p => p.Slot == member.Slot);
                // MP's ordinary party renderer supplies Normal players; this
                // mechanism overlay adds only source Interesting/Danger markers.
                Check(actual.Actor == null ? expected < BossComponent.PlayerPriority.Interesting
                    : expected == (actual.Danger ? BossComponent.PlayerPriority.Danger : BossComponent.PlayerPriority.Interesting),
                    $"Halone merged priority slot {member.Slot} t={(f.Native.Now - START).TotalSeconds}: source={expected} native={actual.Actor?.Actor.Id}/{actual.Danger}");
            }
        }
        ComparePriority();
        Check(f.Native.HalonePriorityPlayers(f.NativeViewer).Select(p => (p.Slot, p.Danger))
            .SequenceEqual(new[] { (1, false), (63, true) }), "Halone slot order and Danger override Interesting");
        var original = f.Actors.Single(a => a.Id == 1063);
        f.Actors.RemoveAll(a => a.Id == 1063); f.Frame(.3);
        f.Actors.Add(original); f.Frame(.4); ComparePriority();
        Check(f.Native.HalonePriorityPlayers(f.NativeViewer).All(p => p.Slot != 63),
            "Same ID new generation does not inherit source target priority");
        ActivateHaloneSource(f, "GlacialSpearSmall");
        f.Actors.Add(Cll1Fixture.Actor(71, 0x3DAE, f.Center)); f.Frame(.5);
        Check(f.Native.TargetPriority(f.Actors.Single(a => a.Id == 71)) == 0
            && f.Native.TargetPriority(f.Actors.Single(a => a.Id == 20)) == null,
            "Halone only active matching adds override priority");
        ActivateHaloneSource(f, "Octagons");
        f.Frame(.6, packet: new MechanicEventMapEffect(7, 0x00020001), native: () => f.Region.MapEffect(7, 0x00020001));
        for (var x = -34f; x < 34; x += 4.137f)
            for (var z = -34f; z < 34; z += 4.713f)
            {
                var point = f.Center + new Vector3(x, 0, z);
                var expected = f.Source!.Arena.InBounds(new(point.X, point.Z)) ? point
                    : f.Source.Arena.ClampToBounds(new(point.X, point.Z)).ToVec3();
                Check(f.Native.HaloneMarkerPoint(point) == expected, "Halone custom marker clamp follows current generated arena");
            }
    }

    private static void HaloneNormalTimeline()
    {
        using var f = HaloneFixture(); f.Frame(0);
        foreach (var id in new ulong[] { 21, 22, 23 }) f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, f.Center));
        double time = 0;
        double Next() => time += .1;
        void Compare() { f.Compare(); CompareHaloneTimeline(f); }
        void Cast(ulong id, uint action)
        {
            var at = Next();
            f.Change(id, a => a with { Cast = action == 0 ? null : f.Spell(action, at) });
            f.Frame(at); Compare();
        }
        void Effect(uint action) { f.Effect(Next(), action); Compare(); }
        void Finish(uint action)
        {
            Cast(20, action); Cast(20, 0);
        }
        for (var guard = 0; guard < 300 && f.Native.HaloneTimeline!.StateId != 0x01FF0000; ++guard)
        {
            var state = f.Source!.StateMachine.ActiveState!;
            var phase = state.ID >> 24; var group = (state.ID >> 16) & 0xFF; var low = state.ID & 0xFFFF;
            var rain = phase == 0 ? group == 0 : group is 5 or 10;
            var tet = phase == 0 ? group is 1 or 2 : group == 3;
            var doom = phase == 0 ? group == 3 : group == 4;
            var spears = phase == 0 ? group == 4 : group == 7;
            var thrust = phase == 0 && group is 5 or 6;
            var lochos = phase == 0 ? group == 7 : group is 1 or 8;
            var will = phase == 0 ? group == 8 : group is 2 or 9;
            if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
            {
                var action = rain ? 32121u : tet ? phase == 0 ? 32069u : 32089u : doom ? 32941u
                    : spears ? 32119u : thrust ? 32082u : lochos ? low == 0 ? 32090u : 32082u
                    : will ? low == 0 ? 32093u : 32099u : group == 6 ? low == 0 ? 32101u : 32069u
                    : throw new InvalidOperationException($"Unhandled Halone cast {state.ID:X}");
                Cast(1, action);
            }
            else if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd))
            {
                if (tet || phase == 1 && group == 6)
                {
                    foreach (var pair in new[] { (21UL, 32070u), (22UL, 32071u), (23UL, 32072u) }) Cast(pair.Item1, pair.Item2);
                    Cast(20, 32073);
                    if (phase == 1 && tet) Cast(21, 32087); // still casting at Thrust cold activation
                }
                if (will && low == 0x40) { Cast(22, 32100); Cast(22, 0); Effect(32100); }
                Cast(1, 0);
            }
            else if (rain) Effect(low == 0x10 ? 32122u : 32123u);
            else if (tet && low is >= 0x10 and <= 0x13 || phase == 1 && group == 6 && low is >= 0x40 and <= 0x43) Finish(32078);
            else if (tet || thrust || lochos && low is 0x20 or 0x30 && phase == 1)
            {
                if (f.Native.HaloneHas("ThousandfoldThrust")) Effect(32088);
                else throw new InvalidOperationException($"Missing Halone Thrust {state.ID:X}");
                if (lochos && low == 0x30)
                {
                    for (var i = 0; i < 5; ++i) Effect(32088);
                    Check(f.Native.HaloneTimeline!.StateId == state.ID && f.Native.HaloneHas("ThousandfoldThrust"),
                        "Lochos combo retains Thrust past its fifth hit until Lochos resolves");
                    for (var i = 0; i < 9; ++i) Effect(32091);
                }
            }
            else if (doom) Finish(32943);
            else if (spears) Effect(32120);
            else if (lochos)
            {
                if (low == 0x40) { Cast(20, 32102); Cast(20, 0); }
                else for (var i = 0; i < 9; ++i) Effect(32091);
            }
            else if (will)
            {
                if (low == 0x10) Cast(20, 32094);
                else if (low is >= 0x30 and <= 0x33) Finish(32094 + low - 0x30);
                else if (low == 0x41) Effect(32100);
                else Finish(32098);
            }
            else if (phase == 0 && group == 9)
            {
                f.Change(1, a => a with { Targetable = false }); f.Frame(Next()); Compare();
            }
            else if (phase == 1 && group == 0)
            {
                if (low is 0x10 or 0x20)
                {
                    f.Actors.Add(Cll1Fixture.Actor(low == 0x10 ? 71UL : 72UL, low == 0x10 ? 0x3DAEu : 0x3DAFu, f.Center));
                    f.Frame(Next()); Compare();
                }
                else if (low == 0x100)
                {
                    Cast(20, 32102); Cast(21, 32105); Cast(21, 0); Cast(20, 0);
                    foreach (var id in new ulong[] { 71, 72 }) f.Change(id, a => a with { Dead = true });
                    f.Frame(Next()); Compare();
                }
                else if (low == 0x300) { f.Change(1, a => a with { Targetable = true }); f.Frame(Next()); Compare(); }
                else Effect(low == 0x200 ? 32111u : 32112u);
            }
            else if (phase == 1 && group == 6 && low == 0x20)
            {
                Cast(20, 32102);
                f.Change(100, a => a with { Dead = true }); f.Frame(Next()); Compare();
                Check(f.Native.HaloneTimeline!.StateId == state.ID && f.Native.HaloneCasters("IceDart") > 0,
                    "Chalaza dead spread target without Finish still blocks its active condition");
                Cast(20, 0);
                f.Change(100, a => a with { Dead = false }); f.Frame(Next()); Compare();
            }
            else throw new InvalidOperationException($"Unhandled Halone condition {state.ID:X}");
        }
        Check(f.Native.HaloneTimeline!.StateId == 0x01FF0000 && f.Native.HaloneTimeline.Diagnostics.Count == 0
            && !f.Native.ActiveRules.Any(), "Halone full normal source event chain without overdue reaches permanent tail");
    }
}
