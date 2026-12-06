using System.Collections;
using System.Numerics;
using System.Runtime.CompilerServices;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunRhalgrDestroyer(Action<string, Action> run)
    {
        run("Rhalgr Destroyer source integrated ten components timeline metadata all overdue resets permanent tail", DestroyerTimelineMetadata);
        run("Rhalgr Destroyer source integrated all hot cold ordinary casts original targets and first4 Bronze", DestroyerIntegratedCasts);
        run("Rhalgr Destroyer source integrated Hand cross source Finish Shards independent count Shock destroy sequencing", DestroyerIntegratedQueues);
        run("Rhalgr Destroyer source integrated Beacon cold status59 ignored immunity current lazy dead orb and ordinary Finish", DestroyerIntegratedBeacon);
        run("Rhalgr Destroyer source integrated Bolt party63 original target replacement and no invented raidwide", DestroyerIntegratedBolt);
        run("Rhalgr Destroyer source integrated real event timeline full chain reset order Shock retained without overdue", DestroyerNormalTimeline);
        run("Rhalgr Destroyer source integrated same caster replacements cold dead orb Pet and nonSpell filtering", DestroyerInputBoundaries);
        run("Rhalgr Destroyer source integrated highest player priority invariant under component Reset order", DestroyerPriorityOrder);
    }

    private static CastrumFixture DestroyerFixture(bool combat = true) => new(combat, alliance: RhalgrDestroyerCatalog.Definition);

    private static void CompareDestroyerTimeline(CastrumFixture f)
    {
        var expected = MechanicTimeline.Capture(f.Source!)!;
        var actual = f.Native.DestroyerTimeline!.Capture()!;
        Check(expected.PhaseName == actual.PhaseName && expected.ElapsedInState == actual.ElapsedInState
            && expected.Entries.Select(s => (s.StateId, s.Name, s.ExpectedEnd, (int)s.Hints))
                .SequenceEqual(actual.Entries.Select(s => (s.StateId, s.Name, s.ExpectedEnd, (int)s.Hints))),
            $"Rhalgr exact timeline at {f.Native.DestroyerTimeline.StateId:X}");
    }

    private static void DestroyerTimelineMetadata()
    {
        using var f = DestroyerFixture(); f.Frame(0);
        var source = new List<StateMachine.State>();
        for (var state = f.Source!.StateMachine.Phases[0].InitialState; state != null; state = state.NextStates?.SingleOrDefault()) source.Add(state);
        var steps = ((IEnumerable)typeof(BozjaDelubrumTimeline).GetField("steps", BYREGOT_FLAGS)!
            .GetValue(f.Native.DestroyerTimeline)!).Cast<ITuple>().ToArray();
        Check(source.Count == steps.Length && f.Native.ActiveRules.Count() == 10, "Rhalgr all actual states and components");
        for (var i = 0; i < steps.Length; ++i)
        {
            var hints = (int)(MasterPlayer.Scripting.ScriptTimelineHint)steps[i][8]!;
            if (i + 1 < steps.Length && (uint)steps[i][0]! >> 16 == (uint)steps[i + 1][0]! >> 16) hints |= 1;
            Check(source[i].ID == (uint)steps[i][0]! && source[i].Duration == (float)steps[i][1]!
                && source[i].Name == (string)steps[i][2]! && (int)source[i].EndHint == hints,
                $"Rhalgr state metadata {source[i].ID:X}");
        }
        for (var i = 0; i < 250 && f.Native.DestroyerTimeline!.StateId != 0xFF0000; ++i)
        {
            var state = f.Source.StateMachine.ActiveState!;
            var at = (f.Native.Now - START).TotalSeconds + 100;
            f.Change(1, a => a with { Cast = state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart)
                ? f.Spell(999, at) with { IsSpell = false } : null });
            f.Frame(at); CompareDestroyerTimeline(f);
        }
        Check(f.Native.DestroyerTimeline!.StateId == 0xFF0000, "Rhalgr complete permanent tail");
        f.Frame(100000); CompareDestroyerTimeline(f);
        f.Change(1, a => a with { Hp = 0 }); f.Frame(100001, compare: false);
        Check(!f.Native.Active && f.Native.DestroyerTimeline == null && !f.Native.ActiveRules.Any(), "Rhalgr death clears components and timeline");
    }

    private static void DestroyerIntegratedCasts()
    {
        foreach (var action in new uint[] { 28852, 28847, 28848, 28854, 29147, 29152, 28858, 29460, 28856, 28851, 28857, 28859 })
        {
            using var f = DestroyerFixture(false);
            f.Change(20, a => a with { Cast = f.Spell(action) with { TargetId = 100, Rotation = .731f } });
            f.Frame(0); Check(!f.Native.Active, "Rhalgr no pre-pull output");
            f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
            f.Frame(.2, packet: new MechanicEventActionEffect(20, 1, action, 100, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(20, action, 100));
            f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        }
        using var many = DestroyerFixture(); many.Frame(0);
        for (var i = 0; i < 6; ++i)
            many.Actors.Add(Cll1Fixture.Actor((ulong)(300 + i), 0x233C, many.Center)
                with { Cast = many.Spell(28857) with { Rotation = .1f * i } });
        many.Frame(.1);
        Check(many.Native.Visible(many.NativeViewer).Count(a => a.Cast.Rule.Component == "BronzeLightning") == 4
            && many.Native.DestroyerCasters("BronzeLightning") == 6, "Rhalgr first4 display retains hidden casters");
        many.Change(305, a => a with { Cast = null }); many.Frame(.2);
        Check(many.Native.DestroyerCasters("BronzeLightning") == 5, "Rhalgr hidden ordinary Finish consumes caster");
    }

    private static void DestroyerIntegratedQueues()
    {
        using var f = DestroyerFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(28847) }); f.Frame(.1);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center + Vector3.UnitX) with { Cast = f.Spell(28848) }); f.Frame(.2);
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        Check(f.Native.DestroyerHand.Aoes.Count == 0 && f.Native.DestroyerHand.NumCasts == 1, "Rhalgr other source Finish clears last Start");
        f.Change(21, a => a with { Cast = null }); f.Frame(.4);
        f.Change(20, a => a with { Cast = f.Spell(29147) }); f.Frame(.5);
        f.Change(21, a => a with { Cast = f.Spell(29152) }); f.Frame(.6);
        f.Frame(.7, packet: new MechanicEventActionEffect(20, 1, 29149, 0, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 29149));
        Check(f.Native.DestroyerShards.Aoes.Count == 18 && f.Native.DestroyerShards.NumCasts == 1,
            "Rhalgr unmatched spatial Effect counts without removing warning");
        f.Actors.Add(Cll1Fixture.Actor(70, 0x38D9, f.Center)); f.Frame(.8);
        f.Change(70, a => a with { Position = f.Center + Vector3.UnitZ * 5, Cast = f.Spell(28851, .9) }); f.Frame(.9);
        f.Frame(1, packet: new MechanicEventActionEffect(70, 1, 28851, 0, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(70, 28851));
        f.Actors.RemoveAll(a => a.Id == 70); f.Frame(1.1);
        Check(f.Native.DestroyerShock.NumCasts == 0 && f.Native.DestroyerShock.Entries.Count == 0,
            "Rhalgr real Destroy first Finish consumes ID then Destroy resets counter");
        f.Actors.Add(Cll1Fixture.Actor(71, 0x38D9, f.Center)); f.Frame(1.2);
        f.Actors.RemoveAll(a => a.Id == 71); f.Frame(1.3);
        Check(f.Native.DestroyerShock.Entries.Count == 1, "Rhalgr no-cast Destroy retains Created warning");
    }

    private static void DestroyerIntegratedBeacon()
    {
        using var f = DestroyerFixture(false);
        f.Change(100, a => a with { Statuses = [new(1209, 0, 100, START.AddSeconds(30)) { SlotIndex = 59 }] });
        f.Change(20, a => a with { Cast = f.Spell(28856, point: new(-1, 0, 268.5f)) });
        f.Frame(0); f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
        Check(f.Native.DestroyerMovements(f.NativeViewer).Count() == 1, "Rhalgr ignores cold physical59 immunity");
        Check(((RhalgrDestroyerBeaconTemplate)f.Native.Navigation(f.NativeViewer).Single(z => z.Component == "RhalgrBeaconKnockback").Shape!).Ends.Length == 2,
            "Rhalgr empty lazy enemy list permits both channels");
        f.Actors.Add(Cll1Fixture.Actor(70, 0x38D9, new(2, 0, 280)) with { Dead = true, Targetable = false });
        f.Frame(.2);
        var zone = f.Native.Navigation(f.NativeViewer).Single(z => z.Component == "RhalgrBeaconKnockback");
        Check(zone.Activation == DateTime.MaxValue && ((RhalgrDestroyerBeaconTemplate)zone.Shape!).Ends.Length == 1,
            "Rhalgr current dead untargetable orb alters navigation immediately");
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        Check(f.Native.DestroyerBeacon != null, "Rhalgr ordinary Finish never clears knockback");
        f.Frame(.4, packet: new MechanicEventActionEffect(20, 1, 28856, 0, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 28856));
        Check(f.Native.DestroyerCount("RhalgrBeaconKnockback") == 1 && f.Native.DestroyerBeacon != null, "Rhalgr Effect only counts");
        var type = f.Source!.Components.Single(c => c.GetType().Name == "RhalgrBeaconKnockback").GetType();
        typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ResetDestroyer("RhalgrBeaconKnockback"); f.Compare();
        Check(f.Native.DestroyerBeacon == null && f.Native.ActiveRules.Last().Component == "RhalgrBeaconKnockback", "Rhalgr reset fresh tail component");
    }

    private static void DestroyerIntegratedBolt()
    {
        using var f = DestroyerFixture();
        f.Actors.Add(Cll1Fixture.Actor(163, 0, f.Center) with { Kind = 1, SubKind = 4 });
        f.Party.Add(new(63, "", 163));
        f.Change(20, a => a with { Cast = f.Spell(28852, target: 163) }); f.Frame(0);
        Check(f.Native.DamageForHost(f.NativeViewer).Single() is { Mask: 1UL << 63, Type: "Tankbuster" },
            "Rhalgr slot63 original bait tankbuster prediction");
        var target = f.Native.Casts.Single(c => c.Rule.Component == "DestructiveBolt").Target!;
        f.Actors.RemoveAll(a => a.Id == 163); f.Frame(.1);
        f.Actors.Add(Cll1Fixture.Actor(163, 0, f.Center + Vector3.UnitZ * 8) with { Kind = 1, SubKind = 4 }); f.Frame(.2);
        Check(ReferenceEquals(f.Native.Casts.Single(c => c.Rule.Component == "DestructiveBolt").Target, target),
            "Rhalgr same-ID replacement never retargets original bait");
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        f.Change(1, a => a with { Cast = f.Spell(28837) }); f.Frame(.4);
        Check(!f.Native.DamageForHost(f.NativeViewer).Any(), "Rhalgr timeline Raidwide alone never creates prediction");
    }

    private static void DestroyerInputBoundaries()
    {
        using var f = DestroyerFixture(false);
        f.Actors.Add(Cll1Fixture.Actor(70, 0x38D9, f.Center + new Vector3(0, 27, 0)) with { Dead = true, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(71, 0x38D9, f.Center) with { Kind = 2, SubKind = 2 });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(f.Native.DestroyerShock.Entries.Count == 1
            && f.Native.DestroyerShock.Entries[0].Aoe.Origin.Y == 0
            && f.Native.DestroyerShock.Entries[0].Aoe.Activation == START.AddSeconds(1).AddSeconds(12.7d),
            "Rhalgr cold existing dead untargetable orb installs once at pull clock and Pet is filtered");
        var original = f.Native.DestroyerShock.Entries[0].Aoe.Origin;
        foreach (var (action, time) in new[] { (28847u, 1.1), (28848u, 1.2), (999u, 1.3), (28847u, 1.4) })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, time) }); f.Frame(time);
        }
        Check(f.Native.DestroyerHand.NumCasts == 2 && f.Native.DestroyerHand.Aoes.Count == 1,
            "Rhalgr real same-caster replace Finishes old matching casts before next Start");
        f.Actors.Add(Cll1Fixture.Actor(72, 0x233C, f.Center) with { Kind = 2, SubKind = 2, Cast = f.Spell(28848, 1.5) });
        f.Actors.Add(Cll1Fixture.Actor(73, 0x233C, f.Center) with { Cast = f.Spell(28848, 1.5) with { IsSpell = false } });
        f.Frame(1.5);
        Check(f.Native.DestroyerHand.NumCasts == 2, "Rhalgr Pet and nonSpell never enter Hand lifecycle");
        f.Frame(1.6, packet: new MechanicEventActionEffect(72, 2, 28851, 0, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(72, 28851));
        Check(f.Native.DestroyerShock.NumCasts == 0, "Rhalgr Pet nonSpell Effect never consumes watched count");
        f.Change(70, a => a with { Position = f.Center + Vector3.UnitX * 5 }); f.Frame(1.7);
        Check(f.Native.DestroyerShock.Entries[0].Aoe.Origin == original
            && f.Native.DestroyerShock.Entries[0].Aoe.Origin != f.Native.Actors[70].Actor.Position,
            "Rhalgr cold dead orb keeps quantized Created point after movement");
    }

    private static void DestroyerPriorityOrder()
    {
        using var f = DestroyerFixture(); f.Frame(0);
        void Reset(string name)
        {
            var type = f.Source!.Components.Single(c => c.GetType().Name == name).GetType();
            typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
            typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
            f.Native.ResetDestroyer(name);
        }
        f.Change(20, a => a with { Cast = f.Spell(28852, target: 101) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(28858, target: 101) });
        f.Frame(.1);
        foreach (var name in new[] { "DestructiveBolt", "LightningStorm", "DestructiveBolt" })
        {
            Reset(name); f.Compare();
            var actual = f.Native.ActiveRules.SelectMany(r => f.Native.DestroyerPriorityPlayers(f.NativeViewer, r)).ToArray();
            uint color = 0;
            var priority = f.Source!.Components.Aggregate(BossComponent.PlayerPriority.Irrelevant, (current, component) =>
            {
                var next = component.CalcPriority(0, f.Viewer, 1, f.Source.WorldState.Actors.Find(101)!, ref color);
                return next > current ? next : current;
            });
            Check(priority == BossComponent.PlayerPriority.Danger && actual is [{ Slot: 1, Danger: true }],
                "Rhalgr one highest-priority red marker regardless reset component insertion order");
        }
    }

    private static void DestroyerNormalTimeline()
    {
        using var f = DestroyerFixture(); f.Frame(0);
        var clock = 0d;
        double Next() => clock += .03125;
        void Cast(ulong actor, uint action)
        {
            var at = Next();
            f.Change(actor, a => a with { Cast = action == 0 ? null : f.Spell(action, at) });
            f.Frame(at); CompareDestroyerTimeline(f);
        }
        void Effect(uint action)
        {
            var at = Next();
            f.Frame(at, packet: new MechanicEventActionEffect(20, 1, action, 0, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(20, action));
            CompareDestroyerTimeline(f);
        }
        for (var i = 0; i < 260 && f.Native.DestroyerTimeline!.StateId != 0xFF0000; ++i)
        {
            var state = f.Source!.StateMachine.ActiveState!;
            var group = state.ID >> 16;
            var low = state.ID & 0xFFFF;
            if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
            {
                var action = group switch
                {
                    0 or 0x14 or 0x24 => 28837u,
                    1 or 4 => low == 0 ? 28839u : 28840u,
                    2 => 28838u,
                    3 => 28842u,
                    5 => 28836u,
                    6 or 7 or 0x13 or 0x23 => low == 0 ? 28839u : low == 0x10 ? 28838u : 28844u,
                    0x10 or 0x20 => low == 0 ? 28843u : 28836u,
                    0x11 or 0x21 => low == 0 ? 28839u : low == 0x10 ? 28838u : 28840u,
                    0x12 or 0x22 => low == 0 ? 28845u : 28842u,
                    _ => throw new InvalidOperationException($"Rhalgr unhandled Start {state.ID:X}"),
                };
                Cast(1, action);
            }
            else if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd)) Cast(1, 0);
            else if (state.Name == "Side cleave") { Cast(20, 28847); Cast(20, 0); }
            else if (state.Name == "Tankbusters") Effect(28852);
            else if (group == 2 && low == 0x10) Cast(20, 28854);
            else if (state.Name == "Proximity") { Effect(28854); Cast(20, 0); }
            else if (state.Name == "AOEs") for (var n = 0; n < 9; ++n) Effect(29149);
            else if (state.Name == "Spreads") { Cast(20, 28858); Cast(20, 0); }
            else if (state.Name == "Knockback") Effect(28856);
            else if (state.Name == "AOE") Effect(29460);
            else if (state.Name == "Lightning orbs") Effect(28851);
            else if (state.Name == "Cones 1") Effect(28857);
            else if (state.Name == "Cones 2") for (var n = 0; n < 4; ++n) Effect(28857);
            else throw new InvalidOperationException($"Rhalgr unhandled condition {state.ID:X}/{state.Name}");
        }
        Check(f.Native.DestroyerTimeline!.StateId == 0xFF0000 && f.Native.DestroyerTimeline.Diagnostics.Count == 0,
            "Rhalgr full real event chain without overdue");
        Check(f.Native.DestroyerShock.NumCasts == 1, "Rhalgr second Hell condition retains first Shock counter without Reset");
        Check(f.Source!.Components.Select(c => c.GetType().Name).SequenceEqual(f.Native.ActiveRules.Select(r => r.Component)),
            "Rhalgr final source component order after every Reset");
    }
}
