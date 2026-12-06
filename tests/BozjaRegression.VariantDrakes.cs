using System.Numerics;
using System.Reflection;
using System.Text.Json;
using BossMod;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Replay;
using DrakesSource = BossMod.Endwalker.VariantCriterion.V1SildihnSubterrane.V10Drakes.V10Drakes;

internal static partial class BozjaRegression
{
    private static void RunVariantDrakes(Action<string, Action> run)
    {
        run("VariantDrakes source resolved arena export", VariantDrakesArenaExport);
        run("VariantDrakes source contour ordinary cold hot cone and exact global hint", VariantDrakesStandard);
        run("VariantDrakes source cached originals sequential target priority death and HP0", VariantDrakesFamily);
        run("VariantDrakes source missing relatives late arrival destruction and ID reuse", VariantDrakesGenerations);
        run("VariantDrakes native target entry preserves unassigned default priority", VariantDrakesTargetEntry);
    }

    private static void VariantDrakesTargetEntry()
    {
        var unknown = Cll1Fixture.Actor(88, 0x7777, VariantDrakesCatalog.Center) with { IsEnemy = true, ObjectIndex = 2 };
        Check(QuestTargetPriority.Select(1069, [unknown], 0, unknown.Position, assignedPriority: _ => null) == 0,
            "Drakes unassigned unknown retains source default Undesirable");
        unknown = unknown with { AggroPlayer = true };
        Check(QuestTargetPriority.Select(1069, [unknown], 0, unknown.Position, assignedPriority: _ => null) == 88,
            "Drakes unassigned engaged unknown retains source default zero");
        Check(QuestTargetPriority.Select(1069, [unknown], 0, unknown.Position, assignedPriority: _ => -3) == 0,
            "Drakes assigned undesirable is excluded by production selection");
    }

    private static void VariantDrakesArenaExport()
    {
        Initialize();
        var arena = (ArenaBoundsCustom)typeof(DrakesSource).GetField("arena", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        Check(arena.Polygon.Parts.Count > 0, "Drakes resolved source arena");
        if (Environment.GetEnvironmentVariable("DRAKES_ARENA_EXPORT") is not { } path) return;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, JsonSerializer.Serialize(new
        {
            Center = new[] { arena.Center.X, arena.Center.Z }, arena.Radius,
            Parts = arena.Polygon.Parts.Select(p => p.Vertices.Select(v => new[] { v.X, v.Z }).ToArray()).ToArray(),
        }));
    }

    private static CastrumFixture VariantDrakesFixture(bool combat = true, bool family = true)
    {
        var f = new CastrumFixture(combat, alliance: VariantDrakesCatalog.Definition) { ContentFinderOverride = 868 };
        if (family)
            for (var i = 0; i < 4; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), (uint)(0x3CD9 + i), f.Center + Vector3.UnitZ * (i + 1)));
        return f;
    }

    private static void VariantDrakesState(CastrumFixture f)
    {
        var source = (DrakesSource)f.Source!;
        Actor?[] expected = [source.DrakeMother, source.DrakeBrother, source.DrakeSister, source.Drakeling];
        BozjaActor?[] actual = [f.Native.DrakeMother, f.Native.DrakeBrother, f.Native.DrakeSister, f.Native.Drakeling];
        for (var i = 0; i < 4; ++i)
            Check(expected[i]?.InstanceID == actual[i]?.Actor.Id && expected[i]?.IsDestroyed == actual[i]?.Destroyed
                && expected[i]?.IsDead == actual[i]?.Actor.Dead, "Drakes original cached generation " + i);
        var ai = new AIHints();
        foreach (var enemy in f.Session.World.Actors.Where(a => a.OID != 0)) ai.PotentialTargets.Add(new(enemy, 0, false));
        typeof(DrakesSource).GetMethod("CalculateModuleAIHints", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(source, [0, f.Viewer, default(PartyRolesConfig.Assignment), ai]);
        foreach (var enemy in ai.PotentialTargets)
            Check(enemy.Priority == (f.Native.TargetPriority(f.Native.Actors[enemy.Actor.InstanceID].Actor) ?? 0),
                "Drakes source target priority " + enemy.Actor.InstanceID);
    }

    private static void VariantDrakesStandard()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = VariantDrakesFixture(!cold);
            f.Change(20, a => a with { Cast = f.Spell(30678) }); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            VariantDrakesState(f);
            var bounds = f.Source!.Arena.Bounds;
            for (var x = -20f; x < 20; x += .731f)
                for (var z = -20f; z < 20; z += .837f)
                    Check(bounds.Contains(new(x, z)) == f.Native.Arena.Contains(f.Center + new Vector3(x, 0, z), 0),
                        "Drakes resolved 97-vertex contour");
            f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 4, Rotation = 1.3f }); f.Frame(.2);
            f.Change(20, a => a with { Cast = null }); f.Frame(.3);
            Check(f.Native.GlobalHints().Single() == "Order: Fater -> mother -> brother -> sister -> drakeling",
                "Drakes exact source global hint remains between casts");
        }
    }

    private static void VariantDrakesFamily()
    {
        using var f = VariantDrakesFixture();
        f.Frame(0); VariantDrakesState(f);
        f.Change(1, a => a with { Hp = 0, Dead = false }); f.Frame(1); VariantDrakesState(f);
        Check(f.Native.Active && f.Native.TargetPriority(f.Native.Actors[30].Actor) == -3,
            "Drakes HP0 alone does not release mother or end phase");
        ulong[] order = [1, 30, 31, 32, 33];
        for (var i = 0; i < order.Length; ++i)
        {
            f.Change(order[i], a => a with { Dead = true }); f.Frame(2 + i);
            if (f.Native.Active) VariantDrakesState(f);
            Check(f.Native.Active == (i < 4), "Drakes all five original actors determine completion");
        }
    }

    private static void VariantDrakesGenerations()
    {
        using (var f = VariantDrakesFixture(family: false))
        {
            f.Actors.Add(Cll1Fixture.Actor(31, 0x3CDA, f.Center));
            f.Frame(0); VariantDrakesState(f);
            Check(f.Native.TargetPriority(f.Native.Actors[31].Actor) == 1,
                "Drakes missing direct predecessor allows brother while father lives");
        }
        using (var f = VariantDrakesFixture(family: false))
        {
            f.Frame(0); VariantDrakesState(f);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x3CD9, f.Center)); f.Frame(1); VariantDrakesState(f);
            f.Actors.RemoveAll(a => a.Id == 30); f.Frame(2); VariantDrakesState(f);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x3CD9, f.Center)); f.Frame(3); VariantDrakesState(f);
            Check(f.Native.DrakeMother!.Destroyed && f.Native.DrakeMother != f.Native.Actors[30],
                "Drakes destroyed original cache does not bind replacement with same ID");
            f.Change(1, a => a with { Dead = true }); f.Frame(4);
            Check(f.Native.Completed, "Drakes cached destroyed mother counts dead while replacement stays alive");
        }
        using (var f = VariantDrakesFixture(family: false))
        {
            f.Frame(0);
            f.Change(1, a => a with { Dead = true });
            f.Actors.Add(Cll1Fixture.Actor(30, 0x3CD9, f.Center));
            f.Frame(1);
            Check(f.Native.Completed && f.Native.DrakeMother == null,
                "Drakes state completion precedes same-frame late relative discovery");
        }
    }
}
