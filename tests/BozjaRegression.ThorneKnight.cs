using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.MechanicRuntime;

internal static partial class BozjaRegression
{
    private static void RunThorneKnight(Action<string, Action> run)
    {
        run("ThorneKnight source eight components rotated square and ordinary casts", ThorneStandard);
        run("ThorneKnight source map four indices interleaved three contiguous removals and shared counter", ThorneSpring);
        run("ThorneKnight source delayable tankbuster survives Finish and uses original slot", ThorneTankbuster);
        run("ThorneKnight source SignalFlare six visible three danger and hidden promotion", ThorneSignal);
        run("ThorneKnight source unknown map index exception and missing effect rotation diagnostic", ThorneInvalidInput);
    }

    private static CastrumFixture ThorneFixture(bool combat = true)
        => new(combat, alliance: ThorneKnightCatalog.Definition) { ContentFinderOverride = 868 };

    private static void ThorneStandard()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = ThorneFixture(!cold);
            f.Change(20, a => a with { Cast = f.Spell(28921) }); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Source!.Components.Select(c => c.GetType().Name)
                .SequenceEqual(ThorneKnightCatalog.Definition.Rules.Select(r => r.Component)), "Thorne eight exact components");
            Check(Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(868)?.TerritoryType.RowId == 1069,
                "Thorne client CFC territory");
            for (var x = -26f; x < 26; x += .731f)
                for (var z = -26f; z < 26; z += .827f)
                    Check(f.Source.Arena.InBounds(new(f.Center.X + x, f.Center.Z + z))
                        == f.Native.Arena.Contains(f.Center + new Vector3(x, 0, z), 0), "Thorne rotated square");
            var at = 1d;
            foreach (var action in new uint[] { 28921, 28928, 28923, 28925, 28922, 28929, 28908, 28907 })
            {
                Check(new ActionID(ActionType.Spell, action).CastTimeExtra() == 0, "Thorne action extra " + action);
                f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at);
                f.Change(20, a => a with { Rotation = 1.2f, Position = f.Center + Vector3.UnitZ * 3 }); f.Frame(at + .1);
                f.Change(20, a => a with { Cast = null }); f.Frame(at + .2);
                at += 1;
            }
            f.Change(1, a => a with { Dead = true }); f.Frame(20);
            Check(f.Native.Completed, "Thorne primary trivial phase completion");
        }
    }

    private static void ThorneSpring()
    {
        using var f = ThorneFixture();
        f.Frame(0);
        void Map(double at, byte index, uint state = 0x00020001)
            => f.Frame(at, packet: new MechanicEventMapEffect(index, state),
                native: () => f.Native.MapEffect(index, state));
        void Puppet(double at, ushort raw)
            => f.Frame(at, packet: new MechanicEventActionEffect(20, 1, 28966, 0, 0, default, 0, 0, raw, []),
                native: () => f.Native.Effect(20, 28966, rotationInt: raw));
        Map(1, 0); Puppet(2, 40000); Map(3, 1); Puppet(4, 20000); Puppet(5, 60000);
        for (var i = 0; i < 3; ++i) f.Effect(6 + i, 28919);
        Check(f.Native.ThorneSpringCasts == 3
            && f.Native.Casts.Count(c => c.Rule.Component == "SpringToLife") == 6,
            "Thorne cannon removes three contiguous entries from first puppet even across map tags");
        for (var i = 0; i < 3; ++i) f.Effect(9 + i, 28920);
        Check(f.Native.ThorneSpringCasts == 0
            && f.Native.Casts.Count(c => c.Rule.Component == "SpringToLife") == 3,
            "Thorne artillery shares cannon count and resets only at six");
        Map(12, 2); Map(13, 3);
        Map(14, 0, 0);
        f.Frame(50);
        Check(f.Native.Casts.Count(c => c.Rule.Component == "SpringToLife") == 9,
            "Thorne no TTL and unrelated map state ignored");
    }

    private static void ThorneTankbuster()
    {
        using var f = ThorneFixture();
        f.Change(20, a => a with { Cast = f.Spell(28906, target: 101) }); f.Frame(0);
        f.Change(20, a => a with { Cast = null }); f.Frame(1);
        Check(f.Native.DelayedHits.Count == 1 && f.Native.GlobalHints().Contains("Tankbuster"),
            "Thorne delayable target survives cancel Finish");
        f.Party.RemoveAll(p => p.EntityId == 101);
        f.Party.Add(new(6, "", 101)); f.Frame(2);
        var ai = new AIHints();
        f.Source!.Components.OfType<SingleTargetInstant>().Single().AddAIHints(0, f.Viewer, default, ai);
        Check(ai.PredictedDamage.Single().Players.Raw == 2
            && f.Native.Damage(f.NativeViewer).Single().Mask == 2, "Thorne target captured slot does not follow reassignment");
        f.Frame(3, packet: new MechanicEventActionEffect(20, 1, 28906, 101, 0, default, 0, 0, 0, []),
            native: () => f.Native.Effect(20, 28906, 101));
        Check(f.Native.DelayedHits.Count == 0, "Thorne actual effect target removes first retained target");
    }

    private static void ThorneSignal()
    {
        using var f = ThorneFixture();
        for (var i = 0; i < 7; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center)
                with { Cast = f.Spell(28923, total: 9 - i) });
        f.Frame(0);
        var visible = f.Native.Visible(f.NativeViewer).ToArray();
        Check(visible.Length == 6 && visible.Count(a => a.Danger) == 3,
            "Thorne SignalFlare first six visible first three danger without sorting");
        f.Change(30, a => a with { Cast = null }); f.Frame(1);
        Check(f.Native.Visible(f.NativeViewer).Last().Cast.Source.Actor.Id == 36, "Thorne hidden seventh promoted");
    }

    private static void ThorneInvalidInput()
    {
        using var f = ThorneFixture();
        f.Frame(0);
        var component = f.Source!.Components.Single(c => c.GetType().Name == "SpringToLife");
        var sourceFailed = false;
        var nativeFailed = false;
        try { component.OnMapEffect(4, 0x00020001); }
        catch (NullReferenceException) { sourceFailed = true; }
        try { f.Native.MapEffect(4, 0x00020001); }
        catch (NullReferenceException) { nativeFailed = true; }
        Check(sourceFailed && nativeFailed, "Thorne unknown matching map index preserves source failure");
        f.Native.Effect(20, 28966);
        Check(f.Native.ThorneInputError != null && !f.Native.Casts.Any(c => c.Rule.Component == "SpringToLife"),
            "Thorne missing packet rotation is diagnosed without guessed rectangle");
        f.Frame(1, packet: new MechanicEventActionEffect(20, 1, 28966, 0, 0, default, 0, 0, 40000, []),
            native: () => f.Native.Effect(20, 28966, rotationInt: 40000));
        f.Effect(2, 28919); f.Effect(3, 28919);
        sourceFailed = nativeFailed = false;
        try { component.OnEventCast(f.Session.World.Actors.Find(20)!,
            new ActorCastEvent(new(ActionType.Spell, 28919), 0, 0, 0, default, 0, 0, default)); }
        catch (ArgumentException) { sourceFailed = true; }
        try { f.Native.Effect(20, 28919); }
        catch (ArgumentException) { nativeFailed = true; }
        Check(sourceFailed && nativeFailed && ((CastCounter)component).NumCasts == 3
            && f.Native.ThorneSpringCasts == 3 && f.Native.Casts.Count(c => c.Rule.Component == "SpringToLife") == 1,
            "Thorne short batch raises source exception after counter advance without partial removal");
    }
}
