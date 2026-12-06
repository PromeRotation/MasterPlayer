using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Quests;

internal static partial class BozjaRegression
{
    private static void RunAwaern(Action<string, Action> run)
    {
        run("Awaern source exact six component manifest rectangle and trivial lifecycle",
            () => AlliancePilotManifest(AwaernCatalog.Definition));
        foreach (var rule in AwaernCatalog.Definition.Rules.Where(r => r.Actions.Length != 0))
            run($"Awaern source {rule.Component} shared hot cold duplicate Finish contract",
                () => AllianceStandard(AwaernCatalog.Definition, rule, rule.Actions.Single()));
        run("Awaern source Adds zero priority default preservation dynamic actors and duplicate drawing", AwaernAdds);
        run("Awaern source explicit high Party slot raidwide mask", AwaernHighParty);
        run("Awaern source AuroralWind high-slot Danger player marker", AwaernSpreadMarker);
    }

    private static void AwaernSpreadMarker()
    {
        using var f = new CastrumFixture(alliance: AwaernCatalog.Definition);
        f.Party.RemoveAll(p => p.EntityId == 101);
        f.Party.Add(new(63, "", 101));
        f.Change(20, a => a with { Cast = f.Spell(50502, target: 101) }); f.Frame(0);
        var component = f.Source!.Components.OfType<CastStackSpread>().Single();
        uint color = 0;
        Check(component.CalcPriority(0, f.Viewer, 63, f.Session.World.Actors.Find(101)!, ref color)
            == BossComponent.PlayerPriority.Danger
            && f.Native.AwaernPriorityPlayers(f.NativeViewer).Select(p => p.Slot).SequenceEqual(new[] { 63 }),
            "Awaern spread target preserves source Danger marker on original high-slot player");
        f.Change(101, a => a with { Dead = true }); f.Frame(1);
        Check(!f.Native.AwaernPriorityPlayers(f.NativeViewer).Any(), "Awaern dead spread player hidden by party rendering");
    }

    private static void AwaernHighParty()
    {
        using var f = new CastrumFixture(alliance: AwaernCatalog.Definition);
        f.Party.RemoveAll(p => p.EntityId == 107);
        f.Party.Add(new(63, "", 107));
        f.Change(20, a => a with { Cast = f.Spell(50486) });
        f.Frame(0, compare: false);
        var sourceAi = new AIHints();
        foreach (var component in f.Source!.Components) component.AddAIHints(0, f.Viewer, default, sourceAi);
        Console.WriteLine($"INFO Awaern high source={string.Join(",", sourceAi.PredictedDamage.Select(d => $"{d.Players.Raw:X16}/{d.Activation:O}"))} "
            + $"native={string.Join(",", f.Native.DamageForHost(f.NativeViewer).Select(d => $"{d.Mask:X16}/{d.Activation:O}"))}");
        f.Compare();
        Check(f.Native.DamageForHost(f.NativeViewer).Single().Mask == (127UL | 1UL << 63),
            "Awaern explicit recorded slot 63 retains original raidwide mask");
    }

    private static void AwaernAdds()
    {
        using var f = new CastrumFixture(false, alliance: AwaernCatalog.Definition);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4DB7, f.Center + Vector3.UnitX * 40));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4DB7, f.Center) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(32, 0x4DB7, f.Center) with { Dead = true });
        f.Frame(0);
        Check(f.Native.AwaernDrawEnemies().Select(a => a.Actor.Id).SequenceEqual(new ulong[] { 1, 30 }),
            "Awaern pre-pull DrawEnemies without inactive Adds layer");
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(f.Native.AwaernDrawEnemies().Select(a => a.Actor.Id).SequenceEqual(new ulong[] { 30, 1, 30 }),
            "Awaern active Adds foreground then module enemies duplicates the same current actor");
        var source = f.Source!.Components.OfType<Adds>().Single();
        var ai = new AIHints();
        foreach (var enemy in f.Session.World.Actors.Where(a => a.OID != 0))
            ai.PotentialTargets.Add(new(enemy, -3, false));
        source.AddAIHints(0, f.Viewer, default, ai);
        foreach (var enemy in ai.PotentialTargets)
            Check(enemy.Priority == (f.Native.TargetPriority(f.Native.Actors[enemy.Actor.InstanceID].Actor) ?? -3)
                && !enemy.ForbidDOTs, "Awaern Adds writes zero and preserves other target defaults");
        var add = f.Native.Actors[30].Actor with { IsEnemy = true, ObjectIndex = 60 };
        var unknown = add with { Id = 90, Oid = 0x7777, Position = f.Center, ObjectIndex = 62 };
        Check(QuestTargetPriority.Select(1368, [unknown, add], 0, f.Center,
            assignedPriority: f.Native.TargetPriority) == 30, "Awaern zero-priority add beats unassigned unknown");
        Check(QuestTargetPriority.Select(1368, [unknown], 0, f.Center,
            assignedPriority: f.Native.TargetPriority) == 0, "Awaern unknown retains source default undesirable");
        Check(f.Native.QuestControlMarkerPoint(add.Position) == f.Center + Vector3.UnitX * 30,
            "Awaern outside enemy marker clamps to rectangle");
        var original = f.Native.Actors[30];
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(2);
        Check(source.Actors.All(a => a.InstanceID != 30)
            && !f.Native.AwaernDrawEnemies().Any(a => a.Actor.Id == 30), "Awaern destroyed add leaves dynamic list");
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4DB7, f.Center)); f.Frame(3);
        Check(source.Actors.Count(a => a.InstanceID == 30) == 1
            && !ReferenceEquals(original, f.Native.Actors[30])
            && f.Native.AwaernDrawEnemies().Count(a => a.Actor.Id == 30) == 2,
            "Awaern replacement generation appears in both drawing passes");
    }
}
