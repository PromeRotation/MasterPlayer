using System.Numerics;
using System.Text.Json;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunQuestControlBatch(Action<string, Action> run)
    {
        run("Quest control batch source exact arena export and two raw queue contracts", QuestControlRawContracts);
        foreach (var definition in QuestControlCatalog.Definitions)
        {
            run($"Quest control batch source {definition.Key} standard instances and exact arena",
                () => QuestControlStandard(definition));
            run($"Quest control batch source {definition.Key} cold component activation order",
                () => QuestControlCold(definition));
        }
        run("Quest control batch source Hunter integrated delay bolt line Effect counters and conditional fetters", QuestControlHunter);
        run("Quest control batch source Andromalius independent shield Finish Effect targets and Party64 towers", QuestControlAndromalius);
        run("Quest control batch source Scarmiglione shield typed state shrink and conditional dead fetters", QuestControlScarmiglione);
        run("Quest control batch source Terminus phase HP zero cold P2 and raw autoattack cleaves", QuestControlTerminus);
        run("Quest control batch source Hunter source-filtered Rush tethers original targets and expiry", QuestControlHunterRush);
        run("Quest control batch source Terminus P2 new immunity table after old Party slot exchange", QuestControlTerminusImmunity);
    }

    private static string QuestControlSourceType(string key) => key switch
    {
        "AHunterTrue" => "BossMod.Dawntrail.Quest.Role.AHunterTrue.AHunterTrue",
        "Andromalius" => "BossMod.Endwalker.Quest.MSQ.AnUnforeseenBargain.P2Andromalius.Andromalius",
        "ScarmiglioneP2" => "BossMod.Endwalker.Quest.MSQ.WhereEverythingBegins.P2.ScarmiglioneP2",
        "TerminusVanquisher" => "BossMod.Endwalker.Quest.MSQ.AsTheHeavensBurn.P3TerminusVanquisher.TerminusVanquisher",
        _ => throw new InvalidOperationException(key),
    };

    private static CastrumFixture QuestControlFixture(BozjaDefinition definition, bool combat = true)
    {
        var cfc = definition.PrimaryOid switch { 0x41FE => 997, 0x3D76 => 910, 0x39B7 => 874, 0x35EE => 804, _ => 0 };
        var f = new CastrumFixture(combat, alliance: definition) { ContentFinderOverride = (ushort)cfc };
        for (var i = 0; i < 8; ++i)
            f.Change((ulong)(100 + i), a => a with { HitboxRadius = .5f });
        if (definition.Key == "TerminusVanquisher")
            f.Actors.Add(Cll1Fixture.Actor(2, 0x35EF, f.Center + Vector3.UnitZ * 3) with { TargetId = 100 });
        return f;
    }

    private static void QuestControlStandard(BozjaDefinition definition)
    {
        using var f = QuestControlFixture(definition);
        f.Frame(0);
        Check(f.Source != null, "Quest control source module selected " + definition.Key);
        Check(f.Source!.Components.Count() == f.Native.ActiveRules.Count(), "Quest control actual active component count");
        var bounds = f.Source.Arena.Bounds;
        for (var x = -22f; x < 22; x += .731f)
            for (var z = -22f; z < 22; z += .837f)
                Check(bounds.Contains(new(x + f.Center.X - f.Source.Arena.Center.X, z + f.Center.Z - f.Source.Arena.Center.Z))
                    == f.Native.Arena.Contains(f.Center + new Vector3(x, 0, z), 0), definition.Key + " exact source polygon");
        var time = .1;
        foreach (var phase in definition.Key == "TerminusVanquisher" ? new[] { 0, 1 } : new[] { 0 })
        {
            if (phase == 1)
            {
                f.Change(1, a => a with { Hp = 0 });
                f.Frame(time);
                time += .1;
            }
            foreach (var rule in f.Native.ActiveRules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Stack
                or BozjaRuleKind.Spread or BozjaRuleKind.Raidwide or BozjaRuleKind.Tower or BozjaRuleKind.AllianceKnockback).ToArray())
                foreach (var action in rule.Actions)
                {
                    f.Change(20, a => a with { Cast = f.Spell(action, time, point: f.Center + new Vector3(2.137f, 0, 3.271f)) });
                    f.Frame(time);
                    time += .1;
                    f.Effect(time, action);
                    time += .1;
                    f.Change(20, a => a with { Cast = null });
                    f.Frame(time);
                    time += .1;
                }
        }
    }

    private static void QuestControlCold(BozjaDefinition definition)
    {
        using var f = QuestControlFixture(definition, false);
        if (definition.Key == "Andromalius")
            f.Actors.Add(Cll1Fixture.Actor(30, 0x1EB87A, f.Center + Vector3.UnitZ * 2));
        if (definition.PrimaryOid == 0x39B7)
            f.Actors.Add(Cll1Fixture.Actor(30, 0x1EB762, f.Center + Vector3.UnitZ * 2));
        var action = definition.Key switch { "AHunterTrue" => 37081u, "Andromalius" => 31808u,
            "TerminusVanquisher" => 27014u, _ => 30026u };
        f.Change(20, a => a with { Cast = f.Spell(action, 0) });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true });
        f.Frame(.5);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Quest control cold activation retains current cast");
    }

    private static void QuestControlHunter()
    {
        using var f = QuestControlFixture(QuestControlCatalog.Definitions[0]);
        f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(37081) }); f.Frame(.1);
        f.Change(20, a => a with { Cast = null }); f.Frame(.2);
        Check(f.Native.ControlRaidwide != default, "Hunter visual ordinary Finish retains delayed damage");
        f.Effect(.3, 37082);
        f.Frame(.4, packet: new MasterPlayer.MechanicRuntime.MechanicEventActionEffect(20, 1, 37054, 100, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 37054, 100));
        f.Frame(.5, packet: new MasterPlayer.MechanicRuntime.MechanicEventActionEffect(20, 1, 37088, 0, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 37088));
        f.Effect(.6, 37088);
        Check(f.Native.HunterLineCasts == 1, "Empty line resolve increments counter");
        f.Frame(.7, packet: new MasterPlayer.MechanicRuntime.MechanicEventActionEffect(20, 1, 37054, 101, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 37054, 101));
        QuestControlPlayerPriorities(f);
        f.Effect(.8, 37088);
        Check(f.Native.HunterLineCasts == 1 && f.Native.SeekerLines.Count == 0, "Line consumes FIFO without resetting accumulated empty counter");
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4204, f.Center));
        f.Change(20, a => a with { Cast = f.Spell(37071, 1) }); f.Frame(1);
        f.Change(31, a => a with { Dead = true }); f.Frame(1.1);
        f.Actors.Add(Cll1Fixture.Actor(32, 0x4204, f.Center)); f.Frame(1.2);
        Check(!f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "FallingDusk"), "Only first lazy shackle enables Hunter falling dusk");
        f.Change(20, a => a with { Cast = null }); f.Frame(1.3);
    }

    private static void QuestControlAndromalius()
    {
        using var f = QuestControlFixture(QuestControlCatalog.Definitions[1]);
        f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1EB87A, f.Center + Vector3.UnitZ * 2));
        f.Frame(.1);
        Check(f.Native.ControlShield != null && f.Native.ControlRaidwide == START.AddSeconds(.1 + 5.1d), "Andromalius independent Created clocks");
        f.Change(20, a => a with { Cast = f.Spell(31823, .2) }); f.Frame(.2);
        f.Effect(.3, 31823);
        Check(f.Native.ControlShield != null && f.Native.ControlRaidwide == default, "Effect clears damage only");
        f.Change(20, a => a with { Cast = null }); f.Frame(.4);
        Check(f.Native.ControlShield == null, "Finish independently clears shield");
        f.Actors.Add(Cll1Fixture.Actor(31, 0x3D80, f.Center) with
            { Statuses = [new(2056, 0, 0, START.AddSeconds(60))] });
        f.Change(20, a => a with { TargetId = 31 }); f.Frame(.5);
        Check(f.Native.TargetPriority(f.Actors.Single(a => a.Id == 20)) == 5, "ProtectZero current status priority");
        QuestControlPriorities(f);
        f.Change(20, a => a with { TargetId = 0, Cast = f.Spell(32857, .6) }); f.Frame(.6);
        Check(f.Native.TargetPriority(f.Actors.Single(a => a.Id == 20)) == 5, "Decay current cast priority");
        QuestControlPriorities(f);
        f.Change(20, a => a with { Cast = null }); f.Frame(.7);
        f.Actors.Add(Cll1Fixture.Actor(300, 0x3D80, f.Center));
        f.Party.Add(new(63, "", 300));
        f.Change(20, a => a with { Cast = f.Spell(33010, .8) }); f.Frame(.8);
        Check(f.Native.NumInside(f.Native.Towers.Single()) == 1, "Tower current high-slot friendly NPC");
        f.Change(300, a => a with { Dead = true }); f.Frame(.9);
        Check(f.Native.NumInside(f.Native.Towers.Single()) == 0, "Tower ignores dead current member");
        f.Party.RemoveAll(p => p.EntityId == 300); f.Frame(1);
    }

    private static void QuestControlScarmiglione()
    {
        using var f = QuestControlFixture(QuestControlCatalog.Definitions[2]);
        f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1EB762, f.Center + Vector3.UnitZ));
        f.Frame(.1);
        f.Frame(.2, packet: new MasterPlayer.MechanicRuntime.MechanicEventEObjSetState(30, 3), native: () => f.Region.EState(30, 3));
        Check(f.Native.ControlShield != null, "Unmatched object state retains shield");
        f.Frame(.3, packet: new MasterPlayer.MechanicRuntime.MechanicEventEObjSetState(30, 4), native: () => f.Region.EState(30, 4));
        Check(f.Native.ControlShield == null, "Typed object state clears shield");
        f.Change(20, a => a with { Cast = f.Spell(30026, .4) }); f.Frame(.4);
        f.Change(20, a => a with { Cast = null }); f.Frame(.5);
        Check(f.Native.ControlArenaWarning != null && f.Native.ControlRaidwide != default, "Arena warning and delayed damage survive Finish");
        f.Frame(.6, packet: new MasterPlayer.MechanicRuntime.MechanicEventMapEffect(1, 0x20001), native: () => f.Region.MapEffect(1, 0x20001));
        f.Effect(.7, 30027);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x39BB, f.Center));
        f.Change(20, a => a with { Cast = f.Spell(30044, .8) }); f.Frame(.8);
        f.Change(31, a => a with { Dead = true }); f.Frame(.9);
        Check(f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "BlightedSwathe"), "Any dead shackle enables Scarmiglione cleave");
        f.Change(20, a => a with { Cast = null }); f.Frame(1);
    }

    private static void QuestControlTerminus()
    {
        using var f = QuestControlFixture(QuestControlCatalog.Definitions[3]);
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(0);
        f.Change(1, a => a with { Cast = f.Spell(100, .1, target: 100) with { IsSpell = false } }); f.Frame(.1);
        f.Change(1, a => a with { Cast = null }); f.Frame(.2);
        f.Change(20, a => a with { Cast = f.Spell(27041, .3) }); f.Frame(.3);
        Check(f.Native.Visible().Count() == 0, "P2 casts ignored before phase change");
        f.Change(1, a => a with { Hp = 0 }); f.Frame(.4);
        Check(f.Native.ControlPhase == 1 && f.Native.Visible().Count() == 1, "P2 activation cold-replays current helper cast");
        f.Change(2, a => a with { Hp = 0 }); f.Frame(.5);
        Check(f.Native.Active, "P2 HP zero alone does not end phase");
        f.Change(2, a => a with { Dead = true }); f.Frame(.6);
        Check(f.Native.Completed, "P2 dead ends phase");
    }

    private static void QuestControlPriorities(CastrumFixture f)
    {
        var hints = new AIHints();
        foreach (var actor in f.Session.World.Actors)
            hints.PotentialTargets.Add(new(actor, 0, false) { Priority = 2 });
        f.Source!.CalculateAIHints(0, f.Viewer, default, hints);
        foreach (var enemy in hints.PotentialTargets)
            Check(enemy.Priority == (f.Native.TargetPriority(f.Actors.Single(a => a.Id == enemy.Actor.InstanceID)) ?? 2),
                "Quest control source target priority " + enemy.Actor.InstanceID);
    }

    private static void QuestControlPlayerPriorities(CastrumFixture f)
    {
        foreach (var member in f.Party.Where(p => p.EntityId != 100))
        {
            var actor = f.Session.World.Actors.Find(member.EntityId)!;
            uint customColor = 0;
            var priority = f.Source!.Components.Select(c => c.CalcPriority(0, f.Viewer, member.Slot, actor, ref customColor)).Max();
            var native = f.Native.QuestControlPriorityPlayers(f.NativeViewer).Where(p => p.Slot == member.Slot).ToArray();
            Check(native.Length == (priority is BossComponent.PlayerPriority.Danger or BossComponent.PlayerPriority.Interesting ? 1 : 0)
                && (native.Length == 0 || native[0].Danger == (priority == BossComponent.PlayerPriority.Danger)),
                "Quest control source aggregate player priority " + member.Slot);
        }
    }
    private static void QuestControlHunterRush()
    {
        using var f = QuestControlFixture(QuestControlCatalog.Definitions[0]);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4200, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x41FF, f.Center));
        f.Frame(0);
        f.Frame(.1, packet: new MasterPlayer.MechanicRuntime.MechanicEventTether(31, 57, 100),
            native: () => f.Region.Tether(31, 57, 100));
        Check(f.Native.SteelBaits.Count == 0, "Hunter Rush filters original source through Dzo lazy list");
        f.Frame(.2, packet: new MasterPlayer.MechanicRuntime.MechanicEventTether(30, 57, 100),
            native: () => f.Region.Tether(30, 57, 100));
        Check(f.Native.SteelBaits.Count == 1 && f.Native.SteelBaits[0].Activation == START.AddSeconds(.2 + 8.3d),
            "Hunter Rush own parameter delay");
        f.Frame(.3, packet: new MasterPlayer.MechanicRuntime.MechanicEventTether(30, 17, 100),
            native: () => f.Region.Tether(30, 17, 100));
        Check(f.Native.SteelBaits.Count == 1 && f.Native.SteelBaits[0].Activation == START.AddSeconds(.2 + 8.3d),
            "Hunter Rush color change reuses original timer");
        f.Change(30, a => a with { Tethers = [new(17, 100)] });
        f.Frame(10);
        Check(f.Native.SteelDelays.Count == 0 && f.Native.SteelBaits.Count == 1, "Expired delay does not delete bait");
        f.Frame(10.1, packet: new MasterPlayer.MechanicRuntime.MechanicEventActionEffect(20, 1, 37057, 100, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 37057, 100));
        Check(f.Native.SteelBaits.Count == 0 && f.Native.NumSteelCasts == 1, "Both Rush effects consume MainTarget by original contract");
    }

    private static void QuestControlTerminusImmunity()
    {
        using var f = QuestControlFixture(QuestControlCatalog.Definitions[3]);
        f.Frame(0);
        f.Change(100, a => a with { Statuses = [new(160, 0, 100, START.AddSeconds(100))] });
        f.Frame(.1);
        f.Party[0] = new(0, "", 101);
        f.Party[1] = new(1, "", 100);
        f.Frame(.2);
        f.Change(20, a => a with { Cast = f.Spell(27030, .3) });
        f.Change(1, a => a with { Hp = 0 });
        f.Frame(.3);
        var sourceKb = f.Source!.Components.OfType<SimpleKnockbacks>().Single();
        var sourceMoves = sourceKb.CalculateMovements(0, f.Session.World.Actors.Find(101)!);
        var nativeMoves = f.Native.AllianceSimpleMovements(f.Native.Actors[101],
            f.Native.ActiveRules.Single(r => r.Component == "ForcefulImpactKB")).ToArray();
        Check(sourceMoves.Count == 1 && nativeMoves.Length == 1 && sourceMoves[0].to.ToVec3() == nativeMoves[0].To,
            "P2 does not inherit old slot zero occupant immunity");
        f.Change(100, a => a with { Statuses = [] });
        f.Frame(.4);
        Check(f.Native.AllianceSimpleMovements(f.NativeViewer,
            f.Native.ActiveRules.Single(r => r.Component == "ForcefulImpactKB")).Count() == 1,
            "P2 fresh immunity expires old slot cache after explicit status loss");
    }

    private static void QuestControlRawContracts()
    {
        using var f = AegisOracleFixture();
        f.Frame(0);
        var assembly = typeof(BossModule).Assembly;
        foreach (var key in new[] { "AHunterTrue", "Andromalius", "ScarmiglioneP2", "TerminusVanquisher" })
        {
            var type = assembly.GetType(QuestControlSourceType(key), true)!;
            using var module = (BossModule)Activator.CreateInstance(type, [f.Session.World, f.Session.World.Actors.Find(1)!])!;
            Check(module.Arena.Bounds is ArenaBoundsCustom, "Quest control source exact polygon " + key);
            Export(key, module.Arena.Bounds);
            if (key == "ScarmiglioneP2")
                Export(key + "Shrunk", (ArenaBounds)type.GetField("DefaultBounds")!.GetValue(null)!);
            if (key == "Andromalius")
            {
                var source = (GenericAOEs)Activator.CreateInstance(assembly.GetType(type.Namespace + ".StraightSpindle", true)!,
                    BYREGOT_FLAGS, null, [module], null)!;
                var native = new AndromaliusStraightSpindle();
                var ids = new ulong[] { 20, 1, 20, 1, 20, 1, 20 };
                for (var i = 0; i < ids.Length; ++i)
                {
                    var action = i % 3 == 0 ? 31808u : i % 3 == 1 ? 31809u : 33174u;
                    var cast = new ActorCastInfo { Action = new(ActionType.Spell, action), TotalTime = 12 - i,
                        Location = new(1.137f + i, 777, -239.271f), Rotation = new(.713f) };
                    source.OnCastStarted(f.Session.World.Actors.Find(ids[i])!, cast);
                    native.Start(ids[i], action, cast.Location, cast.Rotation.Rad, START.AddSeconds((12 - i) + .3f));
                    CompareHeavyFlightAoes(source, native.Visible.ToArray(), f);
                    Check(native.Count == i + 1, "Spindle raw hidden list retains every caster ID");
                }
                foreach (var id in ids.Append(20UL))
                {
                    source.OnCastFinished(f.Session.World.Actors.Find(id)!, new() { Action = new(ActionType.Spell, 31808) });
                    native.Finish(id, 31808);
                    CompareHeavyFlightAoes(source, native.Visible.ToArray(), f);
                }
            }
            if (key == "AHunterTrue")
            {
                var source = (GenericAOEs)Activator.CreateInstance(assembly.GetType(type.Namespace + ".DawnlitBolt", true)!,
                    BYREGOT_FLAGS, null, [module], null)!;
                var native = new HunterDawnlitBolt();
                foreach (var x in new[] { 0f, 1f, 1.001f, 7f })
                {
                    var cast = new ActorCastInfo { Action = new(ActionType.Spell, 37051), TotalTime = 3,
                        Location = new(x, 777, -239.271f) };
                    source.OnCastStarted(f.Viewer, cast);
                    native.Start(37051, cast.Location, START.AddSeconds(3f + .3f));
                    CompareHeavyFlightAoes(source, native.Aoes, f);
                }
                foreach (var x in new[] { 1f, -2f, .001f, 7f, 0f })
                {
                    var position = new WPos(x, -239.271f);
                    source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 37052), 0, 0, 0, position.ToVec3(), 0, 0, default));
                    native.Effect(37052, position.ToVec3());
                    CompareHeavyFlightAoes(source, native.Aoes, f);
                }
            }
        }

        static void Export(string key, ArenaBounds bounds)
        {
            var custom = (ArenaBoundsCustom)bounds;
            Check(custom.Polygon.Parts.Count != 0 && bounds.Radius > 0, "Resolved source arena nonempty " + key);
            if (Environment.GetEnvironmentVariable("QUEST_CONTROL_ARENA_EXPORT") is not { } output) return;
            Directory.CreateDirectory(output);
            var parts = custom.Polygon.Parts.Select(p => p.Vertices.Select(v => new[] { v.X, v.Z }).ToArray()).ToArray();
            File.WriteAllText(Path.Combine(output, key + ".json"), JsonSerializer.Serialize(new
                { Center = new[] { custom.Center.X, custom.Center.Z }, bounds.Radius, Parts = parts }));
        }
    }
}
