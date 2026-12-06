using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunMustadio(Action<string, Action> run)
    {
        foreach (var rule in MustadioCatalog.Definition.Rules.Where(r => r.Actions.Length > 0))
            foreach (var action in rule.Actions)
                run($"Mustadio source standard cold hot watched Finish {rule.Component}/{action}", () => MustadioStandard(rule, action));
        run("Mustadio source eight WIP components client rotated arena exact boundary and clamp", MustadioManifest);
        run("Mustadio source LegShot raw event object lifecycle ordered lazy lists obstacle SDF", MustadioVoidzone);
        run("Mustadio source original Spread Finish target ID Danger and no prediction", MustadioSpread);
        run("Mustadio source hidden caster ordinary unmatched Finish and no TTL", MustadioHidden);
        run("Mustadio source cold type filters hot targetless tankbuster party63", MustadioCold);
        run("Mustadio source default HP0 Director and distance lifecycle", MustadioLifecycle);
        run("Mustadio source duplicate Spread targets cross caster first Finish and dead retained", MustadioSpreadDuplicates);
    }

    private static CastrumFixture MustadioFixture(bool combat = true)
        => new(combat: combat, alliance: MustadioCatalog.Definition);

    private static void MustadioStandard(BozjaRule rule, uint action)
    {
        using var f = MustadioFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(action, .1, .01f) }); f.Frame(.1);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.2);
        f.Change(20, a => a with { Position = f.Center + new Vector3(.37f, 0, 2.71f), Rotation = 2.3f }); f.Frame(10);
        f.Change(20, a => a with { Cast = null }); f.Frame(11);
        Check(!f.Native.Casts.Any(c => c.Rule == rule), "Mustadio ordinary watched Finish");
        f.Change(20, a => a with { Cast = f.Spell(action, 12) }); f.Frame(12);
        f.Change(20, a => a with { Cast = null }); f.Frame(13);
    }

    private static void MustadioManifest()
    {
        using var f = MustadioFixture(); f.Frame(0);
        Check(f.Source!.Components.Count() == 8 && f.Native.ActiveRules.Count() == 8, "Mustadio eight actual WIP components only");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(7915)?.Singular.ToString() == f.Native.Definition.Name
            && Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(636)?.TerritoryType.RowId == 826, "Mustadio true client name and CFC");
        foreach (var id in MustadioCatalog.Definition.Rules.SelectMany(r => r.Actions))
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(id) != null && new ActionID(ActionType.Spell, id).CastTimeExtra() == 0, "Mustadio seven consumed client rows");
        for (var x = 555f; x < 645; x += .337f)
            for (var z = 245f; z < 335; z += .371f)
                Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0), "Mustadio rotated source square");
        var sourceBounds = f.Source.Arena.Bounds;
        for (var i = 0; i < 200; ++i)
        {
            var point = new WPos(550 + i * .713f, 240 + i * .317f);
            Check(sourceBounds.ClampToBounds(point - f.Source.Arena.Center).ToVec3() + f.Center == f.Native.MustadioMarkerPoint(point.ToVec3()),
                "Mustadio exact source float clamp");
        }
        var direction = new Angle(MustadioCatalog.ROTATION).ToDirection();
        foreach (var sign in new[] { -1, 1 })
        for (var i = -30; i <= 30; ++i)
        {
            foreach (var edge in new[] {
                f.Center + (direction * (sign * 30) + direction.OrthoL() * i).ToVec3(),
                f.Center + (direction * i + direction.OrthoL() * (sign * 30)).ToVec3() })
                foreach (var x in new[] { MathF.BitDecrement(edge.X), edge.X, MathF.BitIncrement(edge.X) })
                    foreach (var z in new[] { MathF.BitDecrement(edge.Z), edge.Z, MathF.BitIncrement(edge.Z) })
                        Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                            $"Mustadio four world edges corners adjacent floats {x:R}/{z:R}");
        }
    }

    private static void MustadioVoidzone()
    {
        using var f = MustadioFixture();
        f.Actors.Add(Cll1Fixture.Actor(50, 0x1EAA60, f.Center + new Vector3(.371f, 0, .713f)) with { Kind = 7, SubKind = 0, Rotation = 1.1f, Dead = true, Targetable = false });
        f.Frame(0);
        void CheckObstacles()
        {
            var source = (Voidzone)f.Source!.Components.Single(c => c.GetType().Name == "LegShot");
            var ai = new AIHints(); source.AddAIHints(0, f.Viewer, default, ai);
            var nav = f.Native.Navigation(f.NativeViewer).Where(z => z.Component == "LegShot").ToArray();
            Check(ai.TemporaryObstacles.Count == nav.Length && nav.All(z => z.Obstacle), "Mustadio true obstacles only");
            for (var i = 0; i < nav.Length; ++i)
                for (var x = f.Center.X - 5; x <= f.Center.X + 5; x += .317f)
                    for (var z = f.Center.Z - 5; z <= f.Center.Z + 5; z += .371f)
                        Check(ai.TemporaryObstacles[i].Distance(new(x, z)) == nav[i].Distance(x, z), "Mustadio obstacle exact SDF and source order");
        }
        CheckObstacles();
        Check(f.Native.Visible().Single().Cast.Origin.X == f.Center.X + .371f, "Mustadio LegShot retains raw position");
        f.Actors.Add(Cll1Fixture.Actor(51, 0x1EAA60, f.Center + Vector3.UnitX * 2) with { Kind = 7, SubKind = 0 });
        f.Frame(1); CheckObstacles();
        f.Change(50, a => a with { EventState = 7 }); f.Frame(100);
        Check(f.Native.Visible().Count() == 1, "Mustadio only EventState7 filtered, no TTL");
        f.Change(50, a => a with { EventState = 8 }); f.Frame(101);
        Check(f.Native.Visible().Select(a => a.Cast.Source.Actor.Id).SequenceEqual(new ulong[] { 50, 51 }), "Mustadio state8 reappears original order");
        f.Actors.RemoveAll(a => a.Id == 50); f.Frame(102);
        f.Actors.Add(Cll1Fixture.Actor(52, 0x1EAA60, f.Center) with { Kind = 7, SubKind = 0 }); f.Frame(103);
        Check(f.Native.Visible().Select(a => a.Cast.Source.Actor.Id).SequenceEqual(new ulong[] { 51, 52 }), "Mustadio lazy Created append independent dictionary slot reuse");
        CheckObstacles();
    }

    private static void MustadioSpread()
    {
        using var f = MustadioFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(14147, 1, target: 101) }); f.Frame(1);
        var rule = f.Native.ActiveRules.Single(r => r.Component == "BallisticSpread");
        var target = f.Native.Spreads(rule).Single().Target;
        Check(f.Native.OrbonnePriorityPlayers(f.NativeViewer).Single().Actor == target
            && f.Native.DamageForHost(f.NativeViewer).Length == 0, "Mustadio source Danger target and no invented raidwide prediction");
        f.Actors.RemoveAll(a => a.Id == 101); f.Frame(2);
        f.Actors.Add(Cll1Fixture.Actor(101, 0, f.Center + Vector3.UnitX * 20) with { Kind = 1, SubKind = 4 }); f.Frame(3);
        Check(f.Native.OrbonnePriorityPlayers(f.NativeViewer).Count() == 0 && ReferenceEquals(target, f.Native.Spreads(rule).Single().Target),
            "Mustadio old original target not new current same ID");
        f.Change(20, a => a with { Cast = null }); f.Frame(4);
        Check(!f.Native.Spreads(rule).Any(), "Mustadio Finish targetID removes old original");
    }

    private static void MustadioSpreadDuplicates()
    {
        using var f = MustadioFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(14147, 1, target: 101) });
        f.Change(20, a => a with { Cast = f.Spell(14147, 1, target: 101) }); f.Frame(1);
        var rule = f.Native.ActiveRules.Single(r => r.Component == "BallisticSpread");
        Check(f.Native.Casts.Count(c => c.Rule == rule) == 2, "Mustadio duplicate original targets retained");
        f.Change(101, a => a with { Dead = true }); f.Frame(2);
        Check(f.Native.Casts.Count(c => c.Rule == rule) == 2 && !f.Native.Spreads(rule).Any()
            && !f.Native.OrbonnePriorityPlayers(f.NativeViewer).Any(), "Mustadio Dead hides output but never consumes raw targets");
        f.Change(101, a => a with { Dead = false }); f.Frame(3);
        Check(f.Native.OrbonnePriorityPlayers(f.NativeViewer).Count() == 1, "Mustadio repeated targets one current player priority");
        var source = f.Source!.Components.OfType<SpreadFromCastTargets>().Single();
        var spell = new ActorCastInfo { Action = new(ActionType.Spell, 14147), TargetID = 101 };
        source.OnCastFinished(f.Viewer, spell);
        f.Native.Finish(f.NativeViewer, f.Spell(14147, target: 101)); f.Compare();
        Check(f.Native.Casts.Count(c => c.Rule == rule) == 1, "Mustadio other caster Finish removes only first targetID");
        source.OnCastFinished(f.Viewer, spell);
        f.Native.Finish(f.NativeViewer, f.Spell(14147, target: 101)); f.Compare();
        Check(!f.Native.Casts.Any(c => c.Rule == rule), "Mustadio second cross caster Finish consumes remaining duplicate");
    }

    private static void MustadioHidden()
    {
        using var f = MustadioFixture(); f.Frame(0);
        for (var i = 0; i < 8; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center) with { Cast = f.Spell(14145, 1) });
        f.Frame(1); f.Frame(1000);
        var rule = f.Native.ActiveRules.Single(r => r.Component == "SatelliteBeam");
        Check(f.Native.Visible().Count(a => a.Cast.Rule == rule) == 8, "Mustadio ordinary SimpleAOEs shows all including eighth");
        var source = f.Source!.Components.OfType<GenericAOEs>().Single(c => c.GetType().Name == "SatelliteBeam");
        var caster = f.Session.World.Actors.Find(37)!;
        source.OnCastFinished(caster, new() { Action = new(ActionType.Spell, 999) });
        f.Native.Finish(f.Native.Actors[37], f.Spell(999)); f.Compare();
        Check(f.Native.Casts.Count(c => c.Rule == rule) == 8, "Mustadio unmatched ordinary Finish retains list");
        f.Change(37, a => a with { Cast = null }); f.Frame(1001);
        Check(f.Native.Casts.Count(c => c.Rule == rule) == 7, "Mustadio matching watched Finish consumes eighth caster");
    }

    private static void MustadioCold()
    {
        using var f = MustadioFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(14143, 0) with { IsSpell = false } });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center) with { Kind = 2, SubKind = 2, Cast = f.Spell(14142) });
        f.Actors.Add(Cll1Fixture.Actor(163, 0, f.Center) with { Kind = 1, SubKind = 4 });
        f.Party.Add(new(63, "", 163)); f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(!f.Native.Visible().Any(), "Mustadio cold ability and Pet casts not replayed");
        f.Change(20, a => a with { TargetId = 163, Cast = f.Spell(14137, 2, target: 20) }); f.Frame(2);
        Check(f.Native.DamageForHost(f.NativeViewer).Single().Mask == 1UL << 63, "Mustadio live self-target CastInfo fallback target current Party63");
        f.Change(20, a => a with { TargetId = 101 }); f.Frame(3);
        Check(f.Native.DamageForHost(f.NativeViewer).Single().Mask == 2, "Mustadio target current not locked delayable");
    }

    private static void MustadioLifecycle()
    {
        using var f = MustadioFixture(); f.Frame(0);
        f.Change(1, a => a with { Hp = 0 }); f.Frame(1);
        Check(f.Native.Completed && !f.Native.Active, "Mustadio default HP0 completion");
        using var wipe = MustadioFixture(); wipe.Frame(0);
        wipe.Actors.Add(Cll1Fixture.Actor(50, 0x1EAA60, wipe.Center)); wipe.Frame(1);
        wipe.Frame(2, packet: new MechanicEventDirectorUpdate(0, 0x40000005, 0, 0, 0, 0), native: () => wipe.Region.Director(0x40000005));
        Check(!wipe.Native.Active && !wipe.Native.Visible().Any(), "Mustadio Director unload");
        using var far = MustadioFixture(false); far.Frame(0);
        far.Change(100, a => a with { Position = far.Center + Vector3.UnitX * 600 }); far.Frame(1);
        Check(far.Native.Primary == null, "Mustadio precombat distance unload");
        far.Change(100, a => a with { Position = far.Center }); far.Frame(2);
        Check(far.Native.HasMustadioDrawing, "Mustadio return fresh construction drawing");
    }
}
