using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunAgrias(Action<string, Action> run)
    {
        foreach (var rule in AgriasCatalog.Definition.Rules)
            run("Agrias source standard cold duplicate raw clock watched Finish " + rule.Component,
                () => AllianceStandard(AgriasCatalog.Definition, rule, rule.Actions.Single()));
        run("Agrias source four actual WIP components client and exact circle clamp", AgriasManifest);
        run("Agrias source original duplicate Spread target cross caster Finish dead and no prediction", AgriasSpread);
        run("Agrias source ordinary locked shape Effect unmatched Finish no TTL and cold Pet", AgriasLock);
        run("Agrias source default HP0 Director and distance fresh load lifecycle", AgriasLifecycle);
    }

    private static CastrumFixture AgriasFixture(bool combat = true) => new(combat: combat, alliance: AgriasCatalog.Definition);

    private static void AgriasManifest()
    {
        using var f = AgriasFixture(); f.Frame(0);
        Check(f.Source!.Components.Count() == 4 && f.Native.ActiveRules.Count() == 4, "Agrias four actual components in source order");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(7916)?.Singular.ToString() == f.Native.Definition.Name
            && Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(636)?.TerritoryType.RowId == 826, "Agrias true client metadata");
        foreach (var id in AgriasCatalog.Definition.Rules.SelectMany(r => r.Actions))
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(id) != null && new ActionID(ActionType.Spell, id).CastTimeExtra() == 0, "Agrias client consumed AID extra0");
        for (var i = 0; i < 1000; ++i)
        {
            var offset = new WDir(-40 + i * .137f, -39 + i * .0731f);
            var point = f.Center + offset.ToVec3();
            Check(f.Source.Arena.Bounds.ClampToBounds(new WPos(point.X, point.Z) - f.Source.Arena.Center).ToVec3() + f.Center == f.Native.RidoranaMarkerPoint(point),
                "Agrias exact source circle clamp multiply then reciprocal");
            Check(f.Source.Arena.InBounds(new(point.X, point.Z)) == f.Native.Arena.Contains(point, 0), "Agrias source circle strict bounds");
        }
    }

    private static void AgriasSpread()
    {
        using var f = AgriasFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(14437, 1, target: 101) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(14437, 1, target: 101) }); f.Frame(1);
        var rule = f.Native.ActiveRules.Single(r => r.Kind == BozjaRuleKind.Spread);
        var original = f.Native.Casts.First(c => c.Rule == rule).Target;
        Check(f.Native.Casts.Count(c => c.Rule == rule) == 2 && f.Native.OrbonnePriorityPlayers(f.NativeViewer).Count() == 1
            && f.Native.DamageForHost(f.NativeViewer).Length == 0, "Agrias duplicates original Danger with no prediction");
        f.Change(101, a => a with { Dead = true }); f.Frame(2);
        Check(!f.Native.Spreads(rule).Any() && f.Native.Casts.Count(c => c.Rule == rule) == 2, "Agrias Dead hides preserves raw targets");
        f.Change(101, a => a with { Dead = false }); f.Frame(3);
        f.Actors.RemoveAll(a => a.Id == 101); f.Frame(4);
        f.Actors.Add(Cll1Fixture.Actor(101, 0, f.Center + Vector3.UnitX * 20) with { Kind = 1, SubKind = 4 }); f.Frame(5);
        Check(!f.Native.OrbonnePriorityPlayers(f.NativeViewer).Any()
            && f.Native.Casts.Where(c => c.Rule == rule).All(c => ReferenceEquals(c.Target, original)), "Agrias replacement does not inherit old target");
        var source = f.Source!.Components.OfType<SpreadFromCastTargets>().Single();
        var spell = new ActorCastInfo { Action = new(ActionType.Spell, 14437), TargetID = 101 };
        source.OnCastFinished(f.Viewer, spell); f.Native.Finish(f.NativeViewer, f.Spell(14437, target: 101)); f.Compare();
        Check(f.Native.Casts.Count(c => c.Rule == rule) == 1, "Agrias cross caster Finish removes first original TargetID only");
        source.OnCastFinished(f.Viewer, spell); f.Native.Finish(f.NativeViewer, f.Spell(14437, target: 101)); f.Compare();
        Check(!f.Native.Casts.Any(c => c.Rule == rule), "Agrias second target Finish consumes remaining");
    }

    private static void AgriasLock()
    {
        using var f = AgriasFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(14419, 0) });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center) with { Kind = 2, SubKind = 2, Cast = f.Spell(14427, 0) }); f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        var cast = f.Native.Visible().Single().Cast;
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 10, Rotation = 1.7f }); f.Frame(2);
        f.Effect(3, 14419);
        f.Frame(1000);
        Check(f.Native.Visible().Single().Cast.Origin == cast.Origin && f.Native.Visible().Single().Cast.Rotation == cast.Rotation,
            "Agrias simple AOE retains Start lock no Effect TTL consume and no Pet cold replay");
        var source = f.Source!.Components.OfType<GenericAOEs>().Single(c => c.GetType().Name == "NorthswainsStrikeEphemeralKnight");
        source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, 999) });
        f.Native.Finish(f.NativeViewer, f.Spell(999)); f.Compare();
        Check(f.Native.Visible().Count() == 1, "Agrias unmatched Finish preserves original AOE");
        f.Change(20, a => a with { Cast = null }); f.Frame(1001);
        Check(!f.Native.Visible().Any(), "Agrias actual ordinary Finish consumes lock");
    }

    private static void AgriasLifecycle()
    {
        using var f = AgriasFixture(); f.Frame(0);
        f.Change(1, a => a with { Hp = 0 }); f.Frame(1);
        Check(f.Native.Completed && !f.Native.Active && !f.Native.HasAgriasDrawing, "Agrias default HP0 completion");
        using var wipe = AgriasFixture(); wipe.Frame(0);
        wipe.Frame(1, packet: new MechanicEventDirectorUpdate(0, 0x40000005, 0, 0, 0, 0), native: () => wipe.Region.Director(0x40000005));
        Check(!wipe.Native.Active && !wipe.Native.Visible().Any(), "Agrias Director unload");
        using var far = AgriasFixture(false); far.Frame(0);
        far.Change(100, a => a with { Position = far.Center + Vector3.UnitX * 600 }); far.Frame(1);
        Check(far.Native.Primary == null, "Agrias precombat distance unload");
        far.Change(100, a => a with { Position = far.Center }); far.Frame(2);
        Check(far.Native.HasAgriasDrawing, "Agrias return fresh construction drawing");
    }
}
