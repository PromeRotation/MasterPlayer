using System.Numerics;
using BossMod;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunCriterionTrash(Action<string, Action> run)
    {
        foreach (var definition in CriterionTrashCatalog.Definitions)
        {
            run($"Criterion trash source {definition.Key} manifest arena pack lifecycle", () => CriterionManifest(definition));
            run($"Criterion trash source {definition.Key} standard parameters events hints damage", () => CriterionStandard(definition));
            if (definition.Key.EndsWith("Trash2") && definition.Key.StartsWith("C020"))
                run($"Criterion trash source {definition.Key} blade mixed actions FIFO duplicates cold original locks", () => CriterionBlade(definition));
        }
    }

    private static void CriterionPack(CastrumFixture f, BozjaDefinition definition, bool combat)
    {
        foreach (var oid in CriterionTrashCatalog.Trash(definition.Key).Where(oid => oid != definition.PrimaryOid))
            f.Actors.Add(Cll1Fixture.Actor(200 + oid, oid, f.Center) with { InCombat = combat });
    }

    private static void CriterionManifest(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(false, alliance: definition);
        CriterionPack(f, definition, false);
        f.Frame(0);
        if (definition.Key == "C010STrash2")
        {
            f.Change(1, a => a with { InCombat = true });
            f.Frame(.5);
            Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null,
                "Criterion source savage second pack excludes living combat primary");
        }
        Check(f.Source != null && !f.Native.Active, "Criterion module loaded without pulling");
        var cfc = CriterionTrashCatalog.Cfc(definition.Key);
        Check(Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(cfc)?.TerritoryType.RowId == definition.Territory,
            "Criterion actual client CFC territory");
        var pack = CriterionTrashCatalog.Trash(definition.Key);
        var pull = f.Actors.First(a => a.Id != 1 && pack.Contains(a.Oid));
        f.Change(1, a => a with { Targetable = false });
        f.Change(pull.Id, a => a with { InCombat = true });
        f.Frame(1);
        Check(f.Native.Active && f.Source!.Components.Select(c => c.GetType().Name)
            .SequenceEqual(definition.Rules.Select(r => r.Component)), "Criterion exact active component order and add pull");
        foreach (var action in definition.Rules.SelectMany(r => r.Actions))
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(action) != null
                && new ActionID(ActionType.Spell, action).CastTimeExtra() == 0, "Criterion actual action and extra " + action);
        for (var x = f.Center.X - 85; x <= f.Center.X + 85; x += .691f)
            for (var z = f.Center.Z - 65; z <= f.Center.Z + 65; z += .853f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                    $"Criterion exact boundary {definition.Key} {x}/{z}");
        if (f.Source!.Arena.Bounds is ArenaBoundsCustom custom)
            foreach (var part in custom.Polygon.Parts)
                foreach (var v in part.Vertices)
                {
                    var p = custom.Center + v;
                    foreach (var x in new[] { MathF.BitDecrement(p.X), p.X, MathF.BitIncrement(p.X) })
                        foreach (var z in new[] { MathF.BitDecrement(p.Z), p.Z, MathF.BitIncrement(p.Z) })
                            Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                                $"Criterion corner adjacent floats {definition.Key} {x}/{z}");
                }
        foreach (var offset in new[] { new Vector3(100, 0, 80), new(-100, 0, -80),
            new Vector3(3.125f, 0, 12.375f), new(21.5f, 0, -41.25f), new(-2.125f, 0, 3.375f) })
        {
            var point = f.Center + offset;
            var expected = f.Source!.Arena.InBounds(new(point.X, point.Z)) ? point
                : f.Source.Arena.ClampToBounds(new(point.X, point.Z)).ToVec3();
            Check(Vector3.Distance(expected, f.Native.CriterionTrashMarkerPoint(point)) < .0001f,
                "Criterion source enemy marker clamp " + definition.Key);
        }
        if (definition.Key != "C010STrash2")
            f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(2);
        Check(f.Native.Active, "Criterion primary death does not finish living pack");
        foreach (var actor in f.Actors.Where(a => pack.Contains(a.Oid)).ToArray())
            f.Change(actor.Id, a => a with { Hp = 0 });
        f.Frame(3);
        Check(f.Native.Active, "Criterion HP zero is insufficient for AllDeadOrDestroyed");
        foreach (var actor in f.Actors.Where(a => pack.Contains(a.Oid)).ToArray())
            f.Change(actor.Id, a => a with { Dead = true });
        f.Frame(4);
        Check(!f.Native.Active, "Criterion exact whole-pack completion");
    }

    private static void CriterionStandard(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        CriterionPack(f, definition, true);
        f.Frame(0);
        var at = 1d;
        foreach (var rule in definition.Rules.Where(r => r.Component != "BladeOfTheTengu"))
        {
            var action = rule.Actions.Single();
            f.Change(20, a => a with { TargetId = 101, Cast = f.Spell(action, at, point: f.Center + new Vector3(2.125f, 0, -3.375f),
                target: rule.Component.EndsWith("Huton") ? 20UL : 100UL) });
            f.Frame(at);
            Check(rule.Kind == BozjaRuleKind.Rush ? f.Native.Rushes.Count == 1
                : f.Native.Casts.Any(c => c.Rule == rule) || rule.Kind == BozjaRuleKind.CastGaze,
                "Criterion standard source start is represented");
            f.Change(20, a => a with { Position = f.Center + new Vector3(7.25f, 0, 4.5f) });
            f.Frame(at + 1);
            f.Change(20, a => a with { Cast = null });
            f.Frame(at + 2);
            Check(!f.Native.Casts.Any(c => c.Rule == rule) && f.Native.Rushes.Count == 0,
                "Criterion watched Finish clears standard component");
            at += 3;
        }
    }

    private static void CriterionBlade(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(false, alliance: definition);
        CriterionPack(f, definition, false);
        f.Change(20, a => a with { Cast = f.Spell(34397, 0, point: f.Center + new Vector3(3.125f, 0, 2.375f)) });
        f.Frame(0);
        f.Change(f.Actors.First(a => CriterionTrashCatalog.Trash(definition.Key).Contains(a.Oid)).Id,
            a => a with { InCombat = true });
        f.Frame(1);
        Check(f.Native.Visible().Count() == 2 && f.Native.Visible().All(a => a.Risky), "Criterion cold blade retains both risky cuts");
        f.Change(20, a => a with { Cast = null, Position = f.Center + Vector3.UnitX * 12, Dead = true });
        f.Frame(2);
        f.Actors.RemoveAll(a => a.Id == 20); f.Frame(3);
        Check(f.Native.Visible().Count() == 2, "Criterion blade Finish death Destroy preserve locked queue");
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        var at = 4d;
        foreach (var action in new uint[] { 34396, 34398, 34414, 34415, 34416 })
        {
            f.Change(21, a => a with { Cast = f.Spell(action, at, point: f.Center - Vector3.UnitX * (float)at) });
            f.Frame(at);
            f.Change(21, a => a with { Cast = null }); f.Frame(at + .1);
            at += 1;
        }
        Check(f.Native.Visible().Count() == 12, "Criterion blade mixed difficulty starts append without sorting");
        f.Frame(60);
        Check(f.Native.Visible().Count() == 12, "Criterion blade has no invented TTL");
        for (var i = 0; i < 12; ++i)
        {
            var action = i % 2 == 0 ? 34399u : 34417u;
            f.Frame(61 + i * .01, packet: new MechanicEventActionEffect(1, 1, action, 0, 0, default, 77, 0, 0, []),
                native: () => f.Region.Effect(1, action, globalSequence: 77));
            Check(f.Native.Visible().Count() == 11 - i, "Criterion cross-caster duplicate sequence consumes one FIFO item");
        }
        f.Effect(62, 34399, 1);
    }
}
