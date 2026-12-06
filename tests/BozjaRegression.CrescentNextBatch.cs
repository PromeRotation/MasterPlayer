using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunCrescentNextBatch(Action<string, Action> run)
    {
        foreach (var definition in CrescentNextCatalog.Definitions)
            run($"Crescent CE next source {definition.Key} complete ordinary and custom stream",
                () => CrescentNextStream(definition));
        run("Crescent CE next source cold status slots and first second trap rounds", CrescentNextColdTraps);
        run("Crescent CE next source moving original frame vectors helper timeout retirement and goals", CrescentNextMovement);
        run("Crescent CE next source distinct sequence dedup lifetimes and opposite promotion", CrescentNextQueues);
        run("Crescent CE next source resurrection clears corpse events and module action isolation", CrescentNextResurrection);
    }

    private static void CrescentNextStream(BozjaDefinition definition)
    {
        using var f = CrescentCEFixture(definition);
        f.Frame(0);
        var time = .1d;
        foreach (var rule in definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide
            or BozjaRuleKind.Tankbuster or BozjaRuleKind.DelayedTankbuster or BozjaRuleKind.Charge))
            foreach (var action in rule.Actions)
            {
                f.Change(20, a => a with { Cast = f.Spell(action, time, target: 101,
                    point: f.Center + new Vector3(8.731f, 0, -9.119f)) });
                f.Frame(time);
                f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
                time += .1d;
            }
        if (f.Native.IsScourgeOfMind)
        {
            f.Actors.Add(Cll1Fixture.Actor(30, 0x46B6, f.Center + Vector3.UnitX * 3) with
            { Statuses = [new(2193, 0x344, 30, START.AddSeconds(100)) { SlotIndex = 59 }] });
            f.Frame(time);
            f.Change(100, a => a with { Statuses = [new(4211, 0, 100, START.AddSeconds(40)) { SlotIndex = 59 }] });
            f.Frame(time += .1d);
            f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 3, Cast = f.Spell(41254, time, point: f.Center) });
            f.Frame(time += .1d);
            f.Change(20, a => a with { Cast = f.Spell(41250, time) }); f.Frame(time += .1d);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
        }
        if (f.Native.IsOnTheHunt)
        {
            f.Actors.Add(Cll1Fixture.Actor(30, 0x46DE, f.Center + new Vector3(9, 0, -6)) with
            { Rotation = .713f, Statuses = [new(2193, 0, 30, START.AddSeconds(90)) { SlotIndex = 59 }] });
            f.Frame(time);
            foreach (var offset in new[] { new Vector3(16, 0, -1), new Vector3(-16, 0, 1), new Vector3(15, 0, 0) })
            {
                f.Change(30, a => a with { Position = new Vector3(636, 0, -54) + offset,
                    Statuses = [new(2193, (ushort)(offset.X + 100), 30, START.AddSeconds(90)) { SlotIndex = 59 }] });
                f.Frame(time += .1d);
                f.Frame(time += .1d, packet: new MechanicEventTether(20, 312, 30),
                    native: () => f.Region.Tether(20, 312, 30));
            }
            f.Effect(time += .1d, 41402);
            Check(f.Native.CrescentHunt.Rays.Count == 0 && f.Native.CrescentHunt.Pulses.Count == 4, "CE114 independent lists");
            f.Effect(time += .1d, 41403);
            f.Change(20, a => a with { Cast = f.Spell(41412, time) }); f.Frame(time);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
            f.Effect(time += .1d, 41414);
        }
        if (f.Native.IsFamiliarTactics)
        {
            foreach (var action in new uint[] { 47534, 47535, 47537, 47538, 47540, 47543 })
            {
                f.Change(20, a => a with { Cast = f.Spell(action, time, total: 5, point: f.Center + new Vector3(-8.17f, 0, 3.19f)) });
                f.Frame(time);
                f.Frame(time += 5.3d);
                NextEffect(f, time += .01d, 20, action, 300 + action);
                NextEffect(f, time += .01d, 20, action, 300 + action);
                f.Change(20, a => a with { Cast = null }); f.Frame(time += .01d);
                time += 2d; f.Frame(time);
            }
            for (var i = 0; i < 5; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(40 + i), 0x233C, f.Center + Vector3.UnitX * (i * 4 - 8)) with
                { Cast = f.Spell(47543, time, total: 5 + i * 2.4f) });
            f.Frame(time);
            Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "BladePatterns") == 4,
                "CE201 four visible impact circles");
            f.Frame(time += 7.4d);
            NextEffect(f, time += .01d, 40, 47543, 501);
            f.Frame(time += 12d);
        }
        if (f.Native.IsAlabasterGuardian || f.Native.IsWhatGoesAround)
        {
            foreach (var action in definition.Rules.Where(r => r.Component is "AlabasterAOEs" or "WhatGoesAroundAOEs").Single().Actions)
            {
                f.Change(20, a => a with { Cast = f.Spell(action, time, point: f.Center + Vector3.UnitZ * 7.3f) });
                f.Frame(time);
                NextEffect(f, time += .1d, 20, action, 100 + action); // early Effect cannot remove a future wave
                f.Frame(time += 5.3d);
                NextEffect(f, time += .01d, 20, action, 200 + action);
                NextEffect(f, time += .01d, 20, action, 200 + action);
                f.Change(20, a => a with { Cast = null }); f.Frame(time += .01d);
                f.Frame(time += 2.1d);
            }
            if (f.Native.IsAlabasterGuardian)
            {
                foreach (var action in new uint[] { 0xB83E, 0xB83F })
                {
                    f.Change(20, a => a with { Cast = f.Spell(action, time) }); f.Frame(time);
                    f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
                    f.Frame(time += 5.2d);
                    NextEffect(f, time += .01d, 20, action, 700 + action);
                    f.Frame(time += 2.2d);
                    NextEffect(f, time += .01d, 20, action == 0xB83E ? 0xB841u : 0xB840u, 800 + action);
                }
                f.Actors.Add(Cll1Fixture.Actor(90, 0x4BBF, f.Center)); f.Frame(time += .1d);
                Check(f.Native.TargetPriority(f.Actors.Single(a => a.Id == 90)) == 1, "CE204 adds priority1");
            }
        }
    }

    private static void NextEffect(CastrumFixture f, double at, ulong caster, uint action, uint sequence)
        => f.Frame(at, packet: new MechanicEventActionEffect(caster, 1, action, 0, 0, default, sequence, 0, 0, []),
            native: () => f.Region.Effect(caster, action, globalSequence: sequence));

    private static void CrescentNextColdTraps()
    {
        using var f = CrescentCEFixture(CrescentNextCatalog.Definitions[0], false);
        f.Change(100, a => a with { Statuses =
            [new(4211, 0, 100, START.AddSeconds(50)) { SlotIndex = 59 }, new(4212, 0, 100, START.AddSeconds(60)) { SlotIndex = 0 }] });
        for (var i = 0; i < 4; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x46B6, f.Center + Vector3.UnitX * (i * 3)) with
            { Statuses = [new(2193, (ushort)(i % 2 == 0 ? 0x344 : 0x345), (ulong)(30 + i), START.AddSeconds(90)) { SlotIndex = 59 }] });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.1d);
        Check(f.Native.CrescentTraps.Fire.Count == 6 && f.Native.CrescentTraps.Visible(0) == f.Native.CrescentTraps.Fire,
            "CE113 cold real slot59 and simultaneous element fire priority");
        f.Change(20, a => a with { Cast = f.Spell(41250, .2) }); f.Frame(.2);
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        for (var i = 0; i < 4; ++i)
            f.Change((ulong)(30 + i), a => a with { Statuses = [a.Statuses[0] with { Param = (ushort)(a.Statuses[0].Param + 1) }] });
        f.Frame(.4);
        Check(f.Native.CrescentTraps.Neutral.Count == 0, "CE113 second-round statuses register jesters without early traps");
        var time = .5d;
        for (var i = 0; i < 8; ++i)
        {
            var jester = f.Native.CrescentTraps.Jesters[i % 4].Position;
            f.Change(20, a => a with { Position = jester, Cast = f.Spell(41254, time, point: jester + Vector3.UnitZ) });
            f.Frame(time);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .01d);
            time += .1d;
        }
        Check(f.Native.CrescentTraps.Neutral.Count == 4 && f.Native.CrescentTraps.NumCasts == 8,
            "CE113 only fifth and later charge starts generate second round");
        f.Change(100, a => a with { Statuses = [a.Statuses[0]] }); f.Frame(time);
        Check(f.Native.CrescentTraps.IceMask == 0 && f.Native.CrescentTraps.FireMask == 1, "CE113 independent current slot Lose");
    }

    private static void CrescentNextMovement()
    {
        using var f = CrescentCEFixture(CrescentNextCatalog.Definitions[2]);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4BDA, f.Center + new Vector3(1.173f, 0, 2.319f)));
        f.Frame(0);
        f.Change(30, a => a with { Position = a.Position + new Vector3(.137f, 0, -.319f) }); f.Frame(.1);
        Check(f.Native.Navigation(f.NativeViewer).Count(z => z.Shape is CrescentBladeCapsuleTemplate) == 1,
            "CE201 actual frame produces original vector capsule");
        f.Tick(.2);
        Check(!f.Native.Navigation(f.NativeViewer).Any(z => z.Shape is CrescentBladeCapsuleTemplate), "CE201 no-input tick movement resets");
        NextEffect(f, .3, 30, 47531, 1);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "UnbowedSpirit"), "CE201 live blade immediately retired");
        NextEffect(f, .4, 20, 47539, 2);
        f.Frame(2.4);
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "UnbowedSpirit"), "CE201 helper equal timeout retains");
        f.Frame(2.4001);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "UnbowedSpirit"), "CE201 helper strict timeout clears");
        f.Change(30, a => a with { Dead = true }); f.Frame(2.5);
        f.Change(30, a => a with { Dead = false }); f.Frame(2.6);
        Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "UnbowedSpirit"), "CE201 death clears resolved ID");
        var original = f.Actors.Single(a => a.Id == 30);
        f.Actors.Remove(original); f.Frame(2.7);
        f.Actors.Add(original); f.Frame(2.8);
        f.Change(30, a => a with { Position = a.Position + new Vector3(.319f, 0, .173f) }); f.Frame(2.9);
    }

    private static void CrescentNextQueues()
    {
        foreach (var definition in CrescentNextCatalog.Definitions.Skip(2))
        {
            using var f = CrescentCEFixture(definition);
            f.Frame(0);
            var first = f.Native.IsFamiliarTactics ? 47534u : f.Native.IsAlabasterGuardian ? 0xB835u : 0xB847u;
            f.Change(20, a => a with { Cast = f.Spell(first, .1, total: 2) }); f.Frame(.1);
            f.Change(20, a => a with { Cast = f.Spell(first, .2, total: 6) }); f.Frame(.2);
            f.Frame(6.5);
            NextEffect(f, 6.51, 20, first, 9901);
            f.Change(20, a => a with { Cast = null }); f.Frame(6.52);
            f.Frame(9);
            f.Change(20, a => a with { Cast = f.Spell(first, 9, total: 2) }); f.Frame(9);
            NextEffect(f, 11.31, 20, first, 9901);
            Check(f.Native.IsFamiliarTactics ? f.Native.CrescentPatterns.NumCasts == 1 : f.Native.CrescentValidated.NumCasts == 2,
                definition.Key + " permanent sequence versus tuple2s expiry");
            f.Actors.RemoveAll(a => a.Id == 20); f.Frame(11.4);
        }
    }

    private static void CrescentNextResurrection()
    {
        using (var f = CrescentCEFixture(CrescentNextCatalog.Definitions[2]))
        {
            f.Actors.Add(Cll1Fixture.Actor(30, 0x4BDA, f.Center));
            f.Frame(0);
            f.Change(30, a => a with { Dead = true }); f.Frame(.1);
            NextEffect(f, .2, 30, 47531, 701);
            f.Change(20, a => a with { Dead = true }); f.Frame(.3);
            f.Change(20, a => a with { Cast = f.Spell(47534, .4) }); f.Frame(.4);
            Check(f.Native.CrescentPatterns.Pending.Count != 0, "CE201 corpse cast is observable before resurrection");
            f.Change(30, a => a with { Dead = false });
            f.Change(20, a => a with { Dead = false }); f.Frame(.5);
            Check(f.Native.CrescentPatterns.Pending.Count == 0, "CE201 resurrection clears corpse pending");
            Check(f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "UnbowedSpirit"),
                "CE201 resurrection clears corpse Effect retirement");
        }
        foreach (var definition in CrescentNextCatalog.Definitions.Skip(3))
        {
            using var f = CrescentCEFixture(definition);
            f.Frame(0);
            var ownAction = f.Native.IsAlabasterGuardian ? 0xB835u : 0xB847u;
            var otherAction = f.Native.IsAlabasterGuardian ? 0xB847u : 0xB835u;
            NextEffect(f, .1, 20, otherAction, 801);
            Check(f.Native.CrescentValidated.NumCasts == 0, definition.Key + " rejects other module validated Effect");
            f.Change(20, a => a with { Dead = true }); f.Frame(.2);
            f.Change(20, a => a with { Cast = f.Spell(ownAction, .3) }); f.Frame(.3);
            Check(f.Native.CrescentValidated.Pending.Count != 0, definition.Key + " corpse pending exists");
            f.Change(20, a => a with { Dead = false }); f.Frame(.4);
            Check(f.Native.CrescentValidated.Pending.Count == 0, definition.Key + " resurrection clears pending");
            NextEffect(f, .5, 20, ownAction, 802);
            f.Change(20, a => a with { Dead = true, Cast = null }); f.Frame(.6);
            f.Change(20, a => a with { Dead = false, Cast = f.Spell(ownAction, .7) }); f.Frame(.7);
            Check(f.Native.CrescentValidated.Pending.Count != 0, definition.Key + " death transition clears Effect tombstone");
        }
    }

    private static void CrescentNextCompareGoals(CastrumFixture f, AIHints source)
    {
        var native = f.Native.Navigation(f.NativeViewer).Where(z => z.Shape is CrescentPreferenceTemplate).ToArray();
        Check(source.GoalZones.Count == native.Length, "CE next independent source goal count");
        for (var i = 0; i < native.Length; ++i)
        {
            var shape = (CrescentPreferenceTemplate)native[i].Shape!;
            var host = shape.Resolve(f.Center, 0, null);
            for (var x = f.Center.X - 32; x < f.Center.X + 32; x += 1.371f)
                for (var z = f.Center.Z - 32; z < f.Center.Z + 32; z += 1.793f)
                {
                    var expected = source.GoalZones[i](new(x, z));
                    var value = shape.Check(new(x, 0, z)) ? native[i].GoalPriority : 0;
                    Check(expected == value && host.Contains(new(x, 0, z), 0) == (expected > 0),
                        $"CE next goal{i} source={expected} native={value} at {x}/{z}");
                }
        }
        var combined = f.Native.NavigationForHost(f.NativeViewer).Where(z => z.Goal).ToArray();
        for (var x = f.Center.X - 29; x < f.Center.X + 29; x += 2.371f)
            for (var z = f.Center.Z - 29; z < f.Center.Z + 29; z += 2.793f)
            {
                var expected = source.GoalZones.Sum(goal => goal(new(x, z)));
                var actual = combined.Where(g => ((CrescentPreferenceTemplate)g.Shape!).Check(new(x, 0, z)))
                    .Select(g => g.GoalPriority).DefaultIfEmpty().Max();
                Check(expected == actual, $"CE201 source additive goal scores survive host max priority at {x}/{z}: {expected}/{actual}");
            }
    }
}
