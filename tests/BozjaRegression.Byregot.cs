using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunByregot(Action<string, Action> run)
    {
        run("Byregot source integrated ten components exact complete timeline metadata and permanent tail", ByregotTimelineEvents);
        run("Byregot source integrated cold casts current map absent ordinary grouped Finish and Effect ownership", ByregotIntegratedCasts);
        run("Byregot source integrated ResetComp append order current NPC spell immune and dependency instances", ByregotResetEvents);
        run("Byregot source integrated Spire goal weight ten raw source sink and Map arena callbacks", ByregotIntegratedSpire);
        run("Byregot source integrated Ward original references dynamic cone dead target retain Finish no Effect", ByregotWardEvents);
        run("Byregot source integrated simultaneous cold Jump Reproduce unique publication and owner reset", ByregotConcurrentEvents);
        run("Byregot source integrated complete normal two hammer rounds actual Effects Map and early conditions", ByregotNormalTimeline);
        run("Byregot source integrated physical59 cold Pet immunity hot Lose filtered then Reset cold clears", ByregotColdImmunity);
        run("Byregot source integrated Ward slot63 current party damage and original source clock", ByregotHighParty);
    }

    private static CastrumFixture ByregotFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: ByregotCatalog.Definition);
        return f;
    }

    private static void CompareByregotTimeline(CastrumFixture f)
    {
        var e = MechanicTimeline.Capture(f.Source!)!;
        var a = f.Native.ByregotTimeline!.Capture()!;
        Check(e.PhaseIndex == a.PhaseIndex && e.PhaseName == a.PhaseName && e.ElapsedInState == a.ElapsedInState
            && e.Entries.Select(s => (s.StateId, s.Name, s.ExpectedEnd, (int)s.Hints))
                .SequenceEqual(a.Entries.Select(s => (s.StateId, s.Name, s.ExpectedEnd, (int)s.Hints))),
            "Byregot exact timeline state entries and end hints");
    }

    private static void ByregotTimelineEvents()
    {
        using var f = ByregotFixture(); f.Frame(0);
        Check(f.Source!.Components.Count == 10 && f.Native.ActiveRules.Count() == 10, "Byregot ten actual components");
        var source = new List<StateMachine.State>();
        for (var s = f.Source.StateMachine.Phases[0].InitialState; s != null; s = s.NextStates?.SingleOrDefault()) source.Add(s);
        var steps = ((IEnumerable)typeof(BozjaDelubrumTimeline).GetField("steps", BYREGOT_FLAGS)!
            .GetValue(f.Native.ByregotTimeline)!).Cast<ITuple>().ToArray();
        Check(source.Count == steps.Length, "Byregot complete source state count");
        for (var i = 0; i < steps.Length; ++i)
        {
            var hints = (int)(MasterPlayer.Scripting.ScriptTimelineHint)steps[i][8]!;
            if (i + 1 < steps.Length && (uint)steps[i][0]! >> 16 == (uint)steps[i + 1][0]! >> 16) hints |= 1;
            Check(source[i].ID == (uint)steps[i][0]! && source[i].Duration == (float)steps[i][1]!
                && source[i].Name == (string)steps[i][2]! && (int)source[i].EndHint == hints, $"Byregot state metadata {i}");
        }
        CompareByregotTimeline(f);
        var seen = new HashSet<uint>();
        for (var i = 0; i < 200 && f.Native.ByregotTimeline!.StateId != 0xFF0000; ++i)
        {
            var state = f.Source.StateMachine.ActiveState!;
            seen.Add(state.ID);
            var at = (f.Native.Now - START).TotalSeconds + 100;
            var any = state.ID is 0x110000 or 0x210000;
            if (any)
            {
                f.Change(1, a => a with { Cast = f.Spell(29433, at) });
                f.Frame(at); CompareByregotTimeline(f);
                Check(f.Native.ByregotTimeline!.StateId == state.ID, "Byregot Any ignores BuilderBuild even overdue");
                at += 100;
            }
            f.Change(1, a => a with { Cast = state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart)
                ? f.Spell(any ? 29274u : 999u, at) with { IsSpell = false } : null });
            f.Frame(at); CompareByregotTimeline(f);
        }
        Check(f.Native.ByregotTimeline!.StateId == 0xFF0000 && seen.Contains(0x210000), "Byregot full two hammer rounds reach permanent tail");
        f.Frame(100000); CompareByregotTimeline(f);
        Check(f.Native.ByregotTimeline!.StateId == 0xFF0000 && f.Native.ActiveRules.Count() == 10,
            "Byregot no invented final timeout or component cleanup");
        f.Change(1, a => a with { Hp = 0 }); f.Frame(100001, compare: false);
        Check(!f.Native.Active && f.Native.ByregotTimeline == null && f.Native.ByregotCells == null
            && f.Native.ByregotSpire == null && f.Native.DahuBaits.Count == 0, "Byregot death phase releases original component state");
    }

    private static void ByregotIntegratedCasts()
    {
        foreach (var action in new uint[] { 29274, 29031, 29029, 29044, 29042, 29040, 29037, 28749 })
        {
            using var f = ByregotFixture(false);
            f.Change(20, a => a with { Cast = f.Spell(action) });
            f.Frame(0); Check(!f.Native.Active, "Byregot pre-pull cast not activated");
            f.Change(1, a => a with { InCombat = true }); f.Frame(1);
            f.Frame(100);
            var published = f.Native.Visible(f.NativeViewer).Select(a => (a.Cast.Generation, a.Cast.Activation)).ToArray();
            Check(published.SequenceEqual(f.Native.Visible(f.NativeViewer).Select(a => (a.Cast.Generation, a.Cast.Activation))),
                "Byregot repeated read preserves identities and clocks");
            f.Change(20, a => a with { Cast = null }); f.Frame(101);
            f.Frame(102, packet: new MechanicEventActionEffect(20, 1, action, 0, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(20, action));
        }
    }

    private static void ByregotResetEvents()
    {
        using var f = ByregotFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(29042, 1) }); f.Frame(1);
        var rule = f.Native.Definition.Rules.Single(r => r.Component == "HammersLevinforge");
        f.Native.ResetByregot(rule.Component);
        typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(f.Source!.Components.Single(c => c.GetType().Name == rule.Component).GetType()).Invoke(f.Source, null);
        ByregotSourceComponent(f.Source, rule.Component, true);
        f.Compare();
        Check(f.Native.ActiveRules.Last() == rule && f.Native.Casts.Count(c => c.Rule == rule) == 1,
            "Byregot reset replays current NPC cast once at appended component position");
        var oldCells = f.Native.ByregotCells;
        f.Native.ResetByregot("HammersCells");
        f.Native.ResetByregot("HammersSpire");
        Check(!ReferenceEquals(oldCells, f.Native.ByregotCells)
            && f.Native.ActiveRules.TakeLast(2).Select(r => r.Component).SequenceEqual(new[] { "HammersCells", "HammersSpire" }),
            "Byregot cells then dependent Spire are new instances at the tail");
        f.Native.Director(0x40000005);
        Check(f.Native.ByregotCells == null && f.Native.ByregotSpire == null && !f.Native.ActiveRules.Any(),
            "Byregot Director releases component instances and order");
    }

    private static void ByregotIntegratedSpire()
    {
        using var f = ByregotFixture(); f.Frame(0);
        for (byte index = 7; index < 12; ++index)
        {
            var copy = index;
            var at = index / 10d;
            f.Frame(at, packet: new MechanicEventMapEffect(copy, 0x00020001), native: () => f.Region.MapEffect(copy, 0x00020001));
        }
        f.Change(20, a => a with { Cast = f.Spell(29040, 2, point: new(-20, 0, 675)) with { Rotation = 0 } });
        f.Frame(2);
        Check(f.Native.ByregotSpire!.Safespot != null, "Byregot integrated Spire has future safe tile");
        var zone = f.Native.Navigation(f.NativeViewer).Single(z => z.Goal);
        Check(zone.GoalPriority == 10 && zone.Shape is MasterPlayer.Spatial.SafeZone.RectangleTemplate { Width: 10, Length: 10 },
            "Byregot publishes exact weighted Spire goal");
        var component = f.Source!.Components.Single(c => c.GetType().Name == "HammersSpire");
        var ai = new AIHints(); component.AddAIHints(0, f.Viewer, default, ai);
        for (var x = -30f; x < 31; x += .731f)
            for (var z = 670f; z < 731; z += .913f)
                Check(ai.GoalZones.Sum(g => g(new(x, z))) == f.Native.ByregotSpire.GoalScore(new(x, 0, z)),
                    "Byregot source and native integrated weighted goal score");
        f.Frame(3, packet: new MechanicEventMapEffect(0x4F, 0x00080004), native: () => f.Region.MapEffect(0x4F, 0x00080004));
        Check(f.Native.ByregotSpire.Safespot == null && !f.Native.Navigation(f.NativeViewer).Any(z => z.Goal),
            "Byregot Map withdraws goal with restored source arena");
    }

    private static void ByregotWardEvents()
    {
        using var f = ByregotFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(29045, 1, target: 100) }); f.Frame(1);
        var original = f.Native.DahuBaits.Single().Target;
        f.Change(100, a => a with { Dead = true, Position = f.Center + new Vector3(4, 0, -8) }); f.Frame(2);
        Check(f.Native.DahuBaits.Count == 1 && ReferenceEquals(f.Native.DahuBaits[0].Target, original),
            "Byregot ordinary bait retains dead original target");
        f.Frame(3, packet: new MechanicEventActionEffect(20, 1, 29045, 100, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 29045, 100));
        Check(f.Native.DahuBaits.Count == 1, "Byregot Effect counts without consuming ordinary bait");
        f.Change(100, a => a with { Dead = false }); f.Frame(4);
        Check(f.Native.DamageForHost(f.NativeViewer).Single().Type == "Raidwide", "Byregot Ward source Raidwide damage type");
        f.Change(20, a => a with { Cast = null }); f.Frame(5);
        Check(f.Native.DahuBaits.Count == 0, "Byregot watched ordinary Finish consumes first original source");
    }

    private static void ByregotConcurrentEvents()
    {
        using var f = ByregotFixture();
        f.Change(1, a => a with { Cast = f.Spell(29274) });
        f.Change(20, a => a with { Cast = f.Spell(29037) });
        f.Frame(0);
        var aoes = f.Native.Visible(f.NativeViewer).ToArray();
        Check(aoes.Length == 6 && aoes.Select(a => a.Cast.Generation).Distinct().Count() == 6,
            "Byregot main and Reproduce queues have six distinct public preview identities");
        Check(aoes.Count(a => a.Cast.Rule.Component == "ByregotStrikeJump") == 1
            && aoes.Count(a => a.Cast.Rule.Component == "Reproduce") == 5, "Byregot both cold components published");
        f.Native.Clear();
        Check(f.Native.ByregotReproduce.Lines.Count == 0 && f.Native.ByregotReproduce.Aoes.Count == 0
            && f.Native.ByregotSpire == null && f.Native.ByregotCells == null && f.Native.DahuBaits.Count == 0,
            "Byregot owner clear releases independent queues and references");
    }

    private static void ByregotNormalTimeline()
    {
        using var f = ByregotFixture(); f.Frame(0);
        double Next() => (f.Native.Now - START).TotalSeconds + .1;
        void Cast(ulong id, uint action)
        {
            var at = Next();
            f.Change(id, a => a with { Cast = action == 0 ? null : f.Spell(action, at) });
            f.Frame(at); CompareByregotTimeline(f);
        }
        void Effect(uint action)
        {
            var at = Next();
            f.Frame(at, packet: new MechanicEventActionEffect(20, 1, action, 0, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(20, action));
            CompareByregotTimeline(f);
        }
        void Map(byte index, uint state)
        {
            f.Frame(Next(), packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));
            CompareByregotTimeline(f);
        }
        for (var i = 0; i < 150 && f.Native.ByregotTimeline!.StateId != 0xFF0000; ++i)
        {
            var state = f.Source!.StateMachine.ActiveState!;
            if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
            {
                var action = state.ID switch
                {
                    0 or 0x120000 or 0x220000 => 29046u,
                    0x10000 or 0x110000 or 0x210000 => 29274u,
                    0x20000 or 0x140000 or 0x230000 => 29045u,
                    0x30000 => 29433u,
                    0x30010 => 29031u,
                    0x130000 or 0x240000 => 29035u,
                    _ => throw new InvalidOperationException($"Unhandled source cast state {state.ID:X}"),
                };
                if (action == 29433)
                    f.Change(1, a => a with { Statuses = [new(2056, 0, 1, START.AddSeconds(100)) { SlotIndex = 59 }] });
                Cast(1, action);
            }
            else if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd))
            {
                var action = f.Actors.Single(a => a.Id == 1).Cast!.ActionId;
                Cast(1, 0);
                if (action == 29046) Map(0, 0x00020001);
                if (action is 29274 or 29031) Cast(20, 29029);
            }
            else switch (state.ID)
            {
                case 0x10002: case 0x30021: case 0x110002: case 0x210002:
                    Effect(29029); Cast(20, 0); break;
                case 0x20002: case 0x140002: case 0x230002: Effect(29045); break;
                case 0x30020: Effect(29032); break;
                case 0x100000: case 0x200000: Cast(20, 29044); break;
                case 0x100001: case 0x200001: Effect(29044); Cast(20, 0); break;
                case 0x100100: case 0x100210: case 0x200110: case 0x200210:
                case 0x100300: case 0x200300: Map(7, 0x00020001); break;
                case 0x100110: case 0x100220: case 0x200120: case 0x200220:
                case 0x100320: case 0x200320: Map(0x1A, 0xDEADBEEF); break;
                case 0x100200: case 0x200100: case 0x200200: Cast(20, 29042); break;
                case 0x100221: case 0x200121: case 0x200221: Effect(29042); Cast(20, 0); break;
                case 0x100310: case 0x200310: Cast(20, 29040); break;
                case 0x100321: case 0x200321: Effect(29040); Cast(20, 0); break;
                case 0x100400: case 0x200400: Map(0x4F, 0x00080004); break;
                case 0x130010: case 0x240010: Cast(20, 29037); break;
                case 0x130020: case 0x240020: Effect(29037); Cast(20, 0); break;
                case 0x130030: case 0x240030:
                    while (f.Native.ByregotReproduce.Lines.Count != 0)
                    {
                        var point = f.Native.ByregotReproduce.Lines[0].Cast.Origin;
                        f.Change(20, a => a with { Position = point });
                        Effect(29038);
                    }
                    break;
                default: throw new InvalidOperationException($"Unhandled source condition state {state.ID:X}");
            }
        }
        Check(f.Native.ByregotTimeline!.StateId == 0xFF0000
            && f.Native.ByregotTimeline.Diagnostics.Count == 0 && f.Native.ByregotDiagnostics.Count == 0,
            "Byregot real events reach complete permanent tail with zero overdue or unexpected diagnostics");
    }

    private static void ByregotColdImmunity()
    {
        using var f = ByregotFixture(false);
        f.Change(100, a => a with { Kind = 2, SubKind = 2,
            Statuses = [new(1209, 0, 100, START.AddSeconds(100)) { SlotIndex = 59 }] });
        f.Change(20, a => a with { Cast = f.Spell(29029) });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
        var rule = f.Native.Definition.Rules.Single(r => r.Component == "ByregotStrikeKnockback");
        Check(f.Viewer.Statuses[59].ID == 1209
            && !f.Native.AllianceSimpleMovements(f.NativeViewer, rule).Any()
            && !f.Native.Navigation(f.NativeViewer).Any(z => z.Component == rule.Component),
            "Byregot cold physical59 Pet status suppresses movement and first-source AI");
        f.Change(100, a => a with { Statuses = [] }); f.Frame(.2);
        Check(!f.Native.AllianceSimpleMovements(f.NativeViewer, rule).Any(), "Byregot hot Pet Lose remains filtered");
        var type = f.Source!.Components.Single(c => c.GetType().Name == rule.Component).GetType();
        typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ResetByregot(rule.Component);
        f.Compare();
        Check(f.Native.AllianceSimpleMovements(f.NativeViewer, rule).Count() == 1
            && f.Native.Navigation(f.NativeViewer).Count(z => z.Component == rule.Component) == 1,
            "Byregot replacement immunity array starts empty and current NPC cast is replayed once");
    }

    private static void ByregotHighParty()
    {
        using var f = ByregotFixture();
        f.Actors.Add(Cll1Fixture.Actor(163, 0, f.Center + Vector3.UnitZ * 15) with { Kind = 1, SubKind = 4 });
        f.Party.Add(new(63, "", 163));
        f.Change(20, a => a with { Cast = f.Spell(29045, target: 163) });
        f.Frame(0);
        var damage = f.Native.DamageForHost(f.NativeViewer).Single();
        Check(damage.Mask == 1UL << 63 && damage.Type == "Raidwide"
            && f.Source!.Raid.FindSlot(163) == 63 && f.Native.Party.Any(p => p.Slot == 63),
            "Byregot explicit source and native party63 damage identity");
        f.Frame(50);
        Check(f.Native.DamageForHost(f.NativeViewer).Single().Activation == damage.Activation,
            "Byregot Ward retains original activation after current NPC clock caps");
        f.Party.RemoveAll(p => p.Slot == 63); f.Frame(51);
        Check(f.Native.DamageForHost(f.NativeViewer).Length == 0
            && f.Native.DahuBaits.Single().Target.Actor.Id == 163, "Byregot party departure withdraws prediction but retains original bait");
    }
}
