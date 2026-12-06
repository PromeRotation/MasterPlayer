using System.Numerics;
using System.Collections;
using System.Reflection;
using System.Text.Json;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using VanguardSource = BossMod.Stormblood.Quest.MSQ.BestServedWithColdSteel.MagitekVanguardIPrototype;

internal static partial class BozjaRegression
{
    private static void RunMagitekVanguard(Action<string, Action> run)
    {
        run("MagitekVanguard source resolved arena export", VanguardArenaExport);
        run("MagitekVanguard source five ordinary instances exact arena and native timeline metadata", VanguardStandard);
        run("MagitekVanguard source strict HP transitions component entry cold replay and terminal state", VanguardHpTimeline);
        run("MagitekVanguard source per-state overdue boundaries and Start Effect counter", VanguardOverdue);
        run("MagitekVanguard source original duplicate mines movement projection effect destroy and no TTL", VanguardMines);
        run("MagitekVanguard source old target generations and viewpoint enemy priorities", VanguardGenerations);
    }

    private static void VanguardArenaExport()
    {
        Initialize();
        var arena = VanguardSource.arena;
        Check(arena.Polygon.Parts.Count > 0, "Vanguard resolved arena is nonempty");
        if (Environment.GetEnvironmentVariable("VANGUARD_ARENA_EXPORT") is not { } path) return;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, JsonSerializer.Serialize(new
        {
            Center = new[] { arena.Center.X, arena.Center.Z }, arena.Radius,
            Parts = arena.Polygon.Parts.Select(p => p.Vertices.Select(v => new[] { v.X, v.Z }).ToArray()).ToArray(),
        }));
    }

    private static CastrumFixture VanguardFixture(bool combat = true, uint hp = 1000)
    {
        var f = new CastrumFixture(combat, alliance: MagitekVanguardCatalog.Definition) { ContentFinderOverride = 463 };
        f.Change(1, a => a with { Hp = hp, MaxHp = 1000 });
        return f;
    }

    private static void VanguardTimelineCheck(CastrumFixture f)
    {
        var source = MechanicTimeline.Capture(f.Source!)!;
        var native = f.Native.VanguardTimeline!.Capture()!;
        Check(source.PhaseName == native.PhaseName && source.PhaseIndex == native.PhaseIndex
            && source.ElapsedInState == native.ElapsedInState
            && f.Source!.StateMachine.ActiveState!.ID == f.Native.VanguardTimeline.StateId, "Vanguard exact state and clock");
        Check(source.Entries.Select(e => (e.StateId, e.Name, e.ExpectedEnd, (int)e.Hints))
            .SequenceEqual(native.Entries.Select(e => (e.StateId, e.Name, e.ExpectedEnd, (int)e.Hints))),
            "Vanguard all remaining state metadata");
        var state = f.Source!.StateMachine.ActiveState;
        foreach (var entry in native.Entries)
        {
            Check(state != null && state.ID == entry.StateId && state.Comment == entry.Comment, "Vanguard raw source state comments");
            state = state!.NextStates?.FirstOrDefault();
        }
    }

    private static void VanguardFrame(CastrumFixture f, double at)
    {
        f.Frame(at);
        if (f.Native.Active) VanguardTimelineCheck(f);
    }

    private static void VanguardStandard()
    {
        using var f = VanguardFixture();
        VanguardFrame(f, 0);
        var bounds = f.Source!.Arena.Bounds;
        for (var x = -30f; x < 30; x += .731f)
            for (var z = -30f; z < 30; z += .837f)
                Check(bounds.Contains(new(x, z)) == f.Native.Arena.Contains(f.Center + new Vector3(x, 0, z), 0),
                    "Vanguard resolved six-vertex arena");
        var at = 1d;
        foreach (var rule in MagitekVanguardCatalog.Definition.Rules.Take(5))
        {
            f.Change(20, a => a with { Cast = f.Spell(rule.Actions.Single(), at,
                point: f.Center + new Vector3(2.137f, 0, 3.271f)) });
            VanguardFrame(f, at);
            f.Change(20, a => a with { Position = f.Center + Vector3.UnitZ * 4, Rotation = 1.2f });
            VanguardFrame(f, at + .1);
            f.Change(20, a => a with { Cast = null }); VanguardFrame(f, at + .2);
            at += 1;
        }
        f.Change(1, a => a with { Hp = 0 }); f.Frame(10);
        Check(f.Native.Completed && !f.Native.Active && !f.Native.ActiveRules.Any() && f.Native.VanguardTimeline == null,
            "DeathPhase HP0 clears components and timeline");
    }

    private static void VanguardHpTimeline()
    {
        using var f = VanguardFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(8495), Tethers = [new(54, 100)] }); f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); VanguardFrame(f, 1);
        Check(f.Native.ActiveRules.Count() == 5 && f.Native.VanguardMines.Count == 0, "Initial five only cold cast replayed");
        var thresholds = new[] { (900u, 0u, 2u), (750u, 2u, 4u), (650u, 4u, 6u), (550u, 6u, 8u), (400u, 8u, 10u) };
        var at = 2d;
        foreach (var (hp, same, next) in thresholds)
        {
            f.Change(1, a => a with { Hp = hp }); VanguardFrame(f, at);
            Check(f.Native.VanguardTimeline!.StateId == same, "HP equality does not advance");
            f.Change(1, a => a with { Hp = hp - 1 }); VanguardFrame(f, at + .1);
            Check(f.Native.VanguardTimeline!.StateId == next, "Strict lower HP advances");
            if (next == 4) Check(f.Native.VanguardMines.Count == 1 && f.Native.ActiveRules.Count() == 6,
                "Turret activates upon entering wait for .65 and replays existing tether");
            if (next == 8) Check(f.Native.ActiveRules.Count() == 7, "Counter activates upon entering wait for .4");
            at += 1;
        }
        f.Change(1, a => a with { Cast = f.Spell(9169, 7, total: 60) }); VanguardFrame(f, 7);
        Check(f.Native.VanguardSelfDetonates == 1 && f.Native.VanguardTimeline!.StateId == 12, "Start increments counter and advances immediately");
        f.Change(1, a => a with { Cast = null }); VanguardFrame(f, 8);
        VanguardFrame(f, 1000);
        Check(f.Native.Active && f.Native.VanguardTimeline!.StateId == 12 && f.Native.ActiveRules.Count() == 7,
            "Terminal CastEnd with no Next remains after Finish and beyond expected duration");
        using var cold = VanguardFixture(hp: 399);
        cold.Change(1, a => a with { Cast = cold.Spell(9169, total: 60) });
        VanguardFrame(cold, 0);
        Check(cold.Native.VanguardSelfDetonates == 1 && cold.Native.VanguardTimeline!.StateId == 12,
            "Cold counter activation replays current cast exactly once");
    }

    private static void VanguardOverdue()
    {
        using var f = VanguardFixture();
        VanguardFrame(f, 0);
        foreach (var (at, state) in new[] { (301d, 2u), (602d, 4u), (903d, 6u), (1204d, 8u), (1505d, 10u), (1524d, 12u) })
        {
            VanguardFrame(f, at - .001);
            Check(f.Native.VanguardTimeline!.StateId == state - 2, "Per-state overdue just before exact boundary");
            VanguardFrame(f, at);
            Check(f.Native.VanguardTimeline!.StateId == state, "Per-state overdue exact boundary");
        }
        Check(f.Native.VanguardTimeline!.Diagnostics.Count == 6, "All six overdue diagnostics retained");
        using var g = VanguardFixture(hp: 399);
        VanguardFrame(g, 0);
        g.Effect(.1, 9169);
        VanguardTimelineCheck(g);
        Check(g.Native.VanguardSelfDetonates == 1 && g.Native.VanguardTimeline!.StateId == 12,
            "Inherited CastCounter Effect independently advances condition");
    }

    private static void VanguardTether(CastrumFixture f, double at, ulong source, ulong target = 100)
        => f.Frame(at, packet: new MechanicEventTether(source, 54, target),
            native: () => f.Region.Tether(source, 54, target));

    private static void VanguardMineState(CastrumFixture f)
    {
        var component = f.Source!.Components.Single(c => c.GetType().Name == "MagitekTurret");
        object Read(object value, string name) => value.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)!.GetValue(value)!;
        var mines = ((IEnumerable)Read(component, "Mines")).Cast<object>().ToArray();
        Check(mines.Length == f.Native.VanguardMines.Count, "Vanguard raw duplicate mine count");
        for (var i = 0; i < mines.Length; ++i)
        {
            var source = (Actor)Read(mines[i], "source"); var target = (Actor)Read(mines[i], "target");
            var native = f.Native.VanguardMines[i];
            Check(source.InstanceID == native.Source.Actor.Id && source.Position.ToVec3() == native.Source.Actor.Position with { Y = 0 }
                && source.IsDead == native.Source.Actor.Dead && source.IsDestroyed == native.Source.Destroyed
                && target.InstanceID == native.Target.Actor.Id && target.Position.ToVec3() == native.Target.Actor.Position with { Y = 0 }
                && target.IsDead == native.Target.Actor.Dead && target.IsDestroyed == native.Target.Destroyed
                && (DateTime)Read(mines[i], "tethered") == native.Tethered, "Vanguard ordered original mine source target clock");
        }
    }

    private static void VanguardMines()
    {
        using var f = VanguardFixture(hp: 749);
        VanguardFrame(f, 0);
        VanguardTether(f, 1, 20); VanguardTether(f, 2, 20); VanguardMineState(f);
        foreach (var at in new[] { 3d, 4d, 5d, 8d, 12d, 13d, 100d })
        {
            f.Change(20, a => a with { Position = f.Center + new Vector3(1.137f, 0, 2.271f), Tethers = [] });
            var point = at is 4d or 5d ? f.Center + new Vector3(41.137f, 0, 3.271f) : f.Center + new Vector3(2.137f, 0, 3.271f);
            f.Change(100, a => a with { Position = point });
            VanguardFrame(f, at); VanguardMineState(f);
        }
        f.Change(20, a => a with { Dead = true }); VanguardFrame(f, 101); VanguardMineState(f);
        f.Effect(102, 8122); VanguardMineState(f);
        Check(f.Native.VanguardMines.Count == 1, "Effect deletes only first duplicate source");
        f.Actors.RemoveAll(a => a.Id == 20); VanguardFrame(f, 103); VanguardMineState(f);
        Check(f.Native.VanguardMines.Count == 0, "Source Destroyed deletes next first original");
    }

    private static void VanguardGenerations()
    {
        using var f = VanguardFixture(hp: 749);
        VanguardFrame(f, 0);
        VanguardTether(f, 1, 20, 101); VanguardTether(f, 2, 20, 100); VanguardTether(f, 3, 20, 101);
        f.Actors.RemoveAll(a => a.Id == 101); VanguardFrame(f, 4); VanguardMineState(f);
        f.Actors.Add(Cll1Fixture.Actor(101, 0, f.Center) with { Kind = 1, SubKind = 4 }); VanguardFrame(f, 5); VanguardMineState(f);
        f.Actors.RemoveAll(a => a.Id == 20); VanguardFrame(f, 6); VanguardMineState(f);
        Check(f.Native.VanguardMines.Count == 2 && f.Native.VanguardMines.All(m => m.Source.Destroyed),
            "Destroyed deletes only one source match; retained duplicate generations remain");
        f.Actors.Add(Cll1Fixture.Actor(20, 0x233C, f.Center) with { TargetId = 101 });
        VanguardFrame(f, 7);
        foreach (var viewer in new ulong[] { 100, 101 })
        {
            var pc = f.Session.World.Actors.Find(viewer)!;
            var ai = new AIHints();
            foreach (var enemy in f.Session.World.Actors.Where(a => a.OID != 0)) ai.PotentialTargets.Add(new(enemy, 0, false));
            f.Source!.GetType().GetMethod("CalculateModuleAIHints", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(f.Source, [f.Source.Raid.FindSlot(viewer), pc, default(PartyRolesConfig.Assignment), ai]);
            foreach (var enemy in ai.PotentialTargets)
                Check(enemy.Priority == f.Native.VanguardTargetPriority(f.Native.Actors[viewer], f.Native.Actors[enemy.Actor.InstanceID].Actor),
                    "Vanguard source target priority by current viewpoint");
        }
    }
}
