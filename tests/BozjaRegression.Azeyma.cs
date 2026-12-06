using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunAzeyma(Action<string, Action> run)
    {
        run("Azeyma source integrated fourteen components complete timeline exact metadata resets and permanent tail", AzeymaTimelineEvents);
        run("Azeyma source integrated cold ordinary casts charge raw delta circle bait and first14 Sunbeam", AzeymaIntegratedCasts);
        run("Azeyma source integrated current Created snapshots Maps and actual Effects independent queues", AzeymaIntegratedQueues);
        run("Azeyma source integrated Wildfire first successful movement raw first AI and three inverted rectangles", AzeymaWildfireEvents);
        run("Azeyma source integrated Wildfire cold physical59 Pet immunity hot Lose and first AI skips second", AzeymaImmunityEvents);
        run("Azeyma source integrated Warmth original refs party63 tankbuster prediction dead first clock and real Finish", AzeymaWarmthEvents);
        run("Azeyma source integrated full real event timeline early conditions all resets without overdue", AzeymaNormalTimeline);
        run("Azeyma source integrated two sources shared SolarFans AID ordinary Finish independent Flourish and charge", AzeymaTwoSourceFinish);
        run("Azeyma source integrated Warmth target replacement retains original Actor and priority reference", AzeymaWarmthGeneration);
    }

    private static CastrumFixture AzeymaFixture(bool combat = true)
        => new(combat, alliance: AzeymaCatalog.Definition);

    private static void CompareAzeymaTimeline(CastrumFixture f)
    {
        var expected = MechanicTimeline.Capture(f.Source!)!;
        var actual = f.Native.AzeymaTimeline!.Capture()!;
        Check(expected.PhaseIndex == actual.PhaseIndex && expected.PhaseName == actual.PhaseName
            && expected.ElapsedInState == actual.ElapsedInState
            && expected.Entries.Select(s => (s.StateId, s.Name, s.ExpectedEnd, (int)s.Hints))
                .SequenceEqual(actual.Entries.Select(s => (s.StateId, s.Name, s.ExpectedEnd, (int)s.Hints))),
            $"Azeyma exact timeline at {f.Native.AzeymaTimeline.StateId:X}");
    }

    private static void AzeymaTimelineEvents()
    {
        using var f = AzeymaFixture(); f.Frame(0);
        var source = new List<StateMachine.State>();
        for (var s = f.Source!.StateMachine.Phases[0].InitialState; s != null; s = s.NextStates?.SingleOrDefault()) source.Add(s);
        var steps = ((IEnumerable)typeof(BozjaDelubrumTimeline).GetField("steps", BYREGOT_FLAGS)!
            .GetValue(f.Native.AzeymaTimeline)!).Cast<ITuple>().ToArray();
        Check(source.Count == steps.Length && f.Native.ActiveRules.Count() == 14, "Azeyma all source states and actual components");
        for (var i = 0; i < steps.Length; ++i)
        {
            var hints = (int)(MasterPlayer.Scripting.ScriptTimelineHint)steps[i][8]!;
            if (i + 1 < steps.Length && (uint)steps[i][0]! >> 16 == (uint)steps[i + 1][0]! >> 16) hints |= 1;
            Check(source[i].ID == (uint)steps[i][0]! && source[i].Duration == (float)steps[i][1]!
                && source[i].Name == (string)steps[i][2]! && (int)source[i].EndHint == hints,
                $"Azeyma state metadata index={i} id={source[i].ID:X} hints={(int)source[i].EndHint}/{hints}");
        }
        CompareAzeymaTimeline(f);
        for (var i = 0; i < 250 && f.Native.AzeymaTimeline!.StateId != 0x0FF0000F; ++i)
        {
            var state = f.Source.StateMachine.ActiveState!;
            var at = (f.Native.Now - START).TotalSeconds + 100;
            f.Change(1, a => a with { Cast = state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart)
                ? f.Spell(999, at) with { IsSpell = false } : null });
            f.Frame(at); CompareAzeymaTimeline(f);
        }
        Check(f.Native.AzeymaTimeline!.StateId == 0x0FF0000F, "Azeyma exact hexadecimal terminal ID");
        f.Frame(100000); CompareAzeymaTimeline(f);
        f.Change(1, a => a with { Hp = 0 }); f.Frame(100001, compare: false);
        Check(!f.Native.Active && f.Native.AzeymaTimeline == null && !f.Native.ActiveRules.Any(),
            "Azeyma death releases timeline components and histories");
    }

    private static void AzeymaIntegratedCasts()
    {
        foreach (var action in new uint[] { 28831, 28802, 28803, 29374, 28814, 28828, 29166, 28810, 28827, 28823, 28825 })
        {
            using var f = AzeymaFixture(false);
            f.Change(20, a => a with { Position = f.Center + new Vector3(.013f, 0, .021f),
                Cast = f.Spell(action) with { TargetId = 100, Rotation = .731f } });
            f.Frame(0); Check(!f.Native.Active, "Azeyma no pre-pull components");
            f.Change(1, a => a with { InCombat = true }); f.Frame(1);
            f.Frame(100);
            f.Change(20, a => a with { Cast = null }); f.Frame(101);
            f.Frame(102, packet: new MechanicEventActionEffect(20, 1, action, 100, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(20, action, 100));
        }
        using var many = AzeymaFixture(); many.Frame(0);
        for (var i = 0; i < 16; ++i)
            many.Actors.Add(Cll1Fixture.Actor((ulong)(300 + i), 0x233C, many.Center) with { Cast = many.Spell(28823) });
        many.Frame(1);
        Check(many.Native.Visible(many.NativeViewer).Count(a => a.Cast.Rule.Component == "Sunbeam") == 14,
            "Azeyma Sunbeam first fourteen visible without truncating caster list");
    }

    private static void AzeymaIntegratedQueues()
    {
        using var f = AzeymaFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(70, 0x38D4, f.Center + Vector3.UnitX));
        f.Frame(1);
        f.Frame(2, packet: new MechanicEventMapEffect(0x1B, 0x00020001),
            native: () => f.Region.MapEffect(0x1B, 0x00020001));
        f.Frame(3, packet: new MechanicEventMapEffect(0x1C, 0x00020001),
            native: () => f.Region.MapEffect(0x1C, 0x00020001));
        f.Change(20, a => a with { Cast = f.Spell(29374, 4) }); f.Frame(4);
        f.Change(20, a => a with { Cast = null }); f.Frame(5);
        Check(f.Native.AzeymaFlourish.Aoes.Count == 1 && f.Native.AzeymaFlair.Sunstorms.Count == 1,
            "Azeyma ordinary Finish Flourish and original Created independent state");
        f.Frame(6, packet: new MechanicEventMapEffect(0x1C, 0x00200010),
            native: () => f.Region.MapEffect(0x1C, 0x00200010));
        var old = f.Native.AzeymaDancing;
        var type = f.Source!.Components.Single(c => c.GetType().Name == "DancingFlame").GetType();
        typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ResetAzeyma("DancingFlame"); f.Compare();
        Check(!ReferenceEquals(old, f.Native.AzeymaDancing) && f.Native.AzeymaDancing.Aoes.Count == 0
            && f.Native.ActiveRules.Last().Component == "DancingFlame",
            "Azeyma reset creates new tail instance with no historical Map");
    }

    private static void AzeymaWildfireEvents()
    {
        foreach (var x in new[] { -777.9f, -726.8f, -750f })
        {
            using var f = AzeymaFixture(); f.Frame(0);
            f.Change(20, a => a with { Position = new(x, 0, -750),
                Cast = f.Spell(28827, 1) with { Location = new(x, 0, -750), Rotation = .731f } });
            f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with
                { Cast = f.Spell(28827, 1) with { Rotation = -1.231f } });
            f.Frame(1);
            var rule = f.Native.ActiveRules.Single(r => r.Component == "WildfireWard");
            var source = (BossMod.Components.GenericKnockback)f.Source!.Components.Single(c => c.GetType().Name == rule.Component);
            var moves = source.CalculateMovements(0, f.Viewer);
            var actual = f.Native.AllianceSimpleMovements(f.NativeViewer, rule).ToArray();
            Check(moves.Count == 1 && actual.Length == 1
                && moves[0].from.ToVec3() == actual[0].From && moves[0].to.ToVec3() == actual[0].To,
                "Azeyma first successful Wildfire movement retains original direction arithmetic");
            AIHints hints = new(); source.AddAIHints(0, f.Viewer, default, hints);
            var expected = hints.ForbiddenZones.Single();
            var zone = f.Native.NavigationForHost(f.NativeViewer).Single(z => z.Component == rule.Component);
            for (var px = -780f; px < -720; px += .713f)
                for (var pz = -780f; pz < -720; pz += .731f)
                    Check(expected.shapeDistance.Distance(new(px, pz)) == zone.Distance(px, pz),
                        "Azeyma three source SDInvertedRect raw distances");
        }
    }

    private static void AzeymaImmunityEvents()
    {
        using var f = AzeymaFixture(false);
        f.Change(100, a => a with { Kind = 2, SubKind = 2,
            Statuses = [new(1209, 0, 100, START.AddSeconds(8)) { SlotIndex = 59 }] });
        f.Change(20, a => a with { Cast = f.Spell(28827) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(28827, total: 10) });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
        var rule = f.Native.ActiveRules.Single(r => r.Component == "WildfireWard");
        Check(f.Viewer.Statuses[59].ID == 1209
            && f.Native.AllianceSimpleMovements(f.NativeViewer, rule).Single().Cast.Source.Actor.Id == 21
            && !f.Native.Navigation(f.NativeViewer).Any(z => z.Component == rule.Component),
            "Azeyma movement skips immune first to second but AI only raw first caster");
        var type = f.Source!.Components.Single(c => c.GetType().Name == rule.Component).GetType();
        void Reset()
        {
            typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
            typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
            f.Native.ResetAzeyma(rule.Component); f.Compare();
        }
        Reset(); f.Frame(.15);
        Check(f.Native.Casts.Count(c => c.Rule == rule) == 2
            && f.Native.AllianceSimpleMovements(f.NativeViewer, rule).Single().Cast.Source.Actor.Id == 21
            && !f.Native.Navigation(f.NativeViewer).Any(z => z.Component == rule.Component),
            "Azeyma reset reinstalls unchanged cold physical59 immunity and each current NPC cast exactly once");
        f.Change(100, a => a with { Statuses = [] }); f.Frame(.2);
        Check(!f.Native.Navigation(f.NativeViewer).Any(z => z.Component == rule.Component), "Azeyma hot Pet Lose stays filtered");
        Reset();
        Check(f.Native.AllianceSimpleMovements(f.NativeViewer, rule).Single().Cast.Source.Actor.Id == 20
            && f.Native.Navigation(f.NativeViewer).Count(z => z.Component == rule.Component) == 1,
            "Azeyma recreated immunity starts empty with two current casts and one AI region");
    }

    private static void AzeymaTwoSourceFinish()
    {
        using var f = AzeymaFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(29374, .1) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center + Vector3.UnitX * 4)
            with { Cast = f.Spell(29374, .1, point: f.Center + Vector3.UnitZ * 10) });
        f.Frame(.1);
        f.Frame(.2, packet: new MechanicEventActionEffect(20, 1, 29374, 0, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 29374));
        Check(f.Native.AzeymaFlourish.Aoes.Count == 0 && f.Native.AzeymaCasters("SolarFans") == 2,
            "Azeyma shared AID Effect leaves both consumers unchanged");
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        Check(f.Native.AzeymaFlourish.Aoes.Count == 1 && f.Native.AzeymaCasters("SolarFans") == 1
            && f.Native.Casts.Single(c => c.Rule.Component == "SolarFans").Source.Actor.Id == 21,
            "Azeyma one source Finish appends circle and consumes only its charge");
        f.Change(21, a => a with { Cast = null }); f.Frame(.4);
        Check(f.Native.AzeymaFlourish.Aoes.Count == 2 && f.Native.AzeymaCasters("SolarFans") == 0,
            "Azeyma second source Finish independently appends second Flourish");
    }

    private static void AzeymaWarmthGeneration()
    {
        using var f = AzeymaFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(28831, .1, target: 101) }); f.Frame(.1);
        var source = (BossMod.Components.GenericBaitAway)f.Source!.Components.Single(c => c.GetType().Name == "WardensWarmth");
        var oldSourceTarget = source.CurrentBaits.Single().Target;
        var rule = f.Native.ActiveRules.Single(r => r.Component == "WardensWarmth");
        var oldTarget = f.Native.Casts.Single(c => c.Rule == rule).Target!;
        var position = oldTarget.Actor.Position;
        f.Actors.RemoveAll(a => a.Id == 101); f.Frame(.2);
        f.Actors.Add(Cll1Fixture.Actor(101, 0, f.Center - Vector3.UnitZ * 12) with { Kind = 1, SubKind = 4 });
        f.Frame(.3);
        var replacement = f.Native.Actors[101];
        Check(ReferenceEquals(source.CurrentBaits.Single().Target, oldSourceTarget)
            && !ReferenceEquals(f.Source.WorldState.Actors.Find(101), oldSourceTarget)
            && ReferenceEquals(f.Native.Casts.Single(c => c.Rule == rule).Target, oldTarget)
            && !ReferenceEquals(oldTarget, replacement)
            && f.Native.CircleBaitViews(f.NativeViewer, rule).Single().Cast.Origin == position,
            "Azeyma stale bait never retargets same-ID replacement position");
        uint color = 0;
        Check(source.CalcPriority(0, f.Viewer, 1, f.Source.WorldState.Actors.Find(101)!, ref color)
            == BossComponent.PlayerPriority.Irrelevant && !f.Native.AzeymaInterestingPlayers(f.NativeViewer, rule).Any(),
            "Azeyma priority compares original target reference despite matching entity ID");
    }

    private static void AzeymaWarmthEvents()
    {
        using var f = AzeymaFixture();
        f.Actors.Add(Cll1Fixture.Actor(163, 0, f.Center + Vector3.UnitZ * 10) with { Kind = 1, SubKind = 4 });
        f.Party.Add(new(63, "", 163));
        f.Change(20, a => a with { Cast = f.Spell(28831, target: 163) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(28831, total: 10) });
        f.Frame(0);
        var damage = f.Native.DamageForHost(f.NativeViewer).Single();
        Check(damage.Mask == ((1UL << 63) | 1) && damage.Type == "Tankbuster"
            && f.Source!.Raid.FindSlot(163) == 63, "Azeyma 64-bit current slot prediction and tankbuster type");
        f.Change(20, a => a with { Dead = true }); f.Frame(.1);
        Check(f.Native.DamageForHost(f.NativeViewer).Single() is { Mask: 1 } live
            && live.Activation == damage.Activation, "Azeyma dead first source retains original raw bait clock");
        f.Frame(.2, packet: new MechanicEventActionEffect(21, 1, 28831, 100, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(21, 28831, 100));
        Check(f.Native.Casts.Count(c => c.Rule.Component == "WardensWarmth") == 2, "Azeyma Effect never consumes bait");
        f.Change(21, a => a with { Cast = null }); f.Frame(.3);
        Check(f.Native.Casts.Count(c => c.Rule.Component == "WardensWarmth") == 1
            && f.Native.DamageForHost(f.NativeViewer).Length == 0, "Azeyma ordinary watched Finish consumes first matching source only");
        Check(!f.Native.DamageForHost(f.NativeViewer).Any(d => d.Type == "Raidwide"),
            "Azeyma unactivated Prominence never invents raidwide prediction");
    }

    private static void AzeymaNormalTimeline()
    {
        using var f = AzeymaFixture(); f.Frame(0);
        var clock = 0d;
        double Next() => clock += .03125;
        void Cast(ulong actor, uint action)
        {
            var at = Next();
            f.Change(actor, a => a with { Cast = action == 0 ? null : f.Spell(action, at) });
            f.Frame(at); CompareAzeymaTimeline(f);
        }
        void Effect(uint action, ulong actor = 20)
        {
            var at = Next();
            f.Frame(at, packet: new MechanicEventActionEffect(actor, 1, action, 0, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(actor, action));
            CompareAzeymaTimeline(f);
        }
        for (var i = 0; i < 220 && f.Native.AzeymaTimeline!.StateId != 0x0FF0000F; ++i)
        {
            var state = f.Source!.StateMachine.ActiveState!;
            var group = state.ID >> 16;
            var low = state.ID & 0xFFFF;
            if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
            {
                var action = group switch
                {
                    0 => 28832u,
                    1 or 3 or 13 => low == 0 ? 28801u : 28805u,
                    2 or 5 or 14 or 19 => 28830u,
                    4 or 11 or 20 => low == 0 ? 28813u : low == 0x10 ? 28815u : 28817u,
                    6 or 12 or 17 => 28828u,
                    7 or 15 => low == 0 ? 28808u : low == 0x10 ? 28805u : 28832u,
                    8 => 28826u,
                    9 or 16 => 28821u,
                    10 or 18 => 28824u,
                    _ => throw new InvalidOperationException($"Azeyma unhandled cast state {state.ID:X}"),
                };
                Cast(1, action);
            }
            else if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd)) Cast(1, 0);
            else if (group is 1 or 3 or 13)
                for (var n = 0; n < 6; ++n) Effect(28804);
            else if (group is 4 or 11 or 20)
                for (var n = 0; n < 2; ++n) Effect(28819);
            else if (group is 7 or 15)
            {
                if (low == 2) Effect(29166);
                else if (low == 0x30) Effect(28811);
                else throw new InvalidOperationException($"Azeyma unhandled Fold condition {state.ID:X}");
            }
            else if (group == 8) Effect(28827);
            else if (group is 9 or 16)
            {
                if (low == 0x10) Cast(20, 28823);
                else
                {
                    var count = low == 0x20 ? 1 : 7;
                    for (var n = 0; n < count; ++n) Effect(28823);
                    Cast(20, 0);
                }
            }
            else if (group is 10 or 18) Effect(28825);
            else throw new InvalidOperationException($"Azeyma unhandled condition {state.ID:X}");
        }
        Check(f.Native.AzeymaTimeline!.StateId == 0x0FF0000F && f.Native.AzeymaTimeline.Diagnostics.Count == 0,
            "Azeyma all real events reach permanent tail with no overdue or unexpected cast");
    }
}
