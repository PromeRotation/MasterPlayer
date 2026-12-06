using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunConstruct7(Action<string, Action> run)
    {
        // The shared alliance suite runs all eight standard components, raw
        // predictions, arena, lifecycle and lazy group-order oracles as well.
        run("Construct7 source WIP eight final components client literal geometry no invented arithmetic", Construct7Manifest);
        run("Construct7 source two Destroy lists retain duplicate originals dynamic raw target clock", Construct7Damage);
        run("Construct7 source Dispose and Compress independent watched Finish Effect no timeout", Construct7Independent);
        run("Construct7 source Accelerate duplicate originals slot63 third caster TargetID Finish", Construct7Spread);
        run("Construct7 source Director HP0 distance retirement releases all original enemy groups", Construct7Release);
    }

    private static CastrumFixture Construct7Fixture(bool combat = true)
        => new(combat, alliance: Construct7Catalog.Definition);

    private static void Construct7Manifest()
    {
        using var f = Construct7Fixture(); f.Frame(0);
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(7237)?.Singular.ToString() == Construct7Catalog.Definition.Name
            && Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(550)?.TerritoryType.RowId == 776, "Construct7 real name CFC territory");
        Check(f.Source!.Components.Count() == 8 && f.Native.ActiveRules.Count() == 8, "Construct7 actual eight WIP components only");
        var rect = f.Native.Definition.Rules.Single(r => r.Component == "Compress1");
        Check(rect.Shape!.Resolve(f.Center, 0, null).Contains(f.Center + new Vector3(0, 0, 104.5f), 0)
            && !rect.Shape.Resolve(f.Center, 0, null).Contains(f.Center + new Vector3(0, 0, MathF.BitIncrement(104.5f)), 0),
            "Construct7 implementation literal104.5 retained instead of recomputing hitbox");
        f.Effect(1, 11466); f.Effect(2, 11468); f.Effect(3, 11351);
        Check(!f.Native.Visible().Any() && f.Native.DamageForHost(f.NativeViewer).Length == 0,
            "Construct7 undeclared math effects do not fabricate mechanism output");
    }

    private static void Construct7Damage()
    {
        using var f = Construct7Fixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(11354, 1, total: 5, target: 100) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x18D6, f.Center) with { Cast = f.Spell(11377, 1, total: 7, target: 101) }); f.Frame(1);
        var source = f.Source!.Components.OfType<SingleTargetCast>().First();
        source.OnCastStarted(f.Session.World.Actors.Find(20)!, f.Session.World.Actors.Find(20)!.CastInfo!);
        f.Native.Start(f.Native.Actors[20]); f.Compare();
        Check(f.Native.DamageForHost(f.NativeViewer).Select(d => d.Mask).SequenceEqual(new ulong[] { 1, 1, 2 }),
            "Construct7 independent rule order with duplicate original caster");
        f.Change(20, a => a with { TargetId = 101, Cast = f.Spell(999, 2, total: 1, target: 20) });
        // A changed physical cast first emits the watched Finish. The remaining
        // duplicate observes the new self-target raw cast and current target.
        f.Frame(2);
        Check(f.Native.DamageForHost(f.NativeViewer).Select(d => d.Mask).SequenceEqual(new ulong[] { 2, 2 }),
            "Construct7 current original raw self-target fallback without cross-rule dedup");
        f.Frame(10);
        Check(f.Native.DamageForHost(f.NativeViewer).First().Activation == f.Native.Now.AddSeconds(1f + .3f - 1f),
            "Construct7 capped raw NPC clock preserves float add then subtract order");
    }

    private static void Construct7Independent()
    {
        using var f = Construct7Fixture(); f.Frame(0);
        var ids = new uint[] { 11359, 11497, 11356, 11357 };
        for (var i = 0; i < ids.Length; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x18D6, f.Center) with { Cast = f.Spell(ids[i], 1) });
        f.Frame(1);
        foreach (var component in f.Source!.Components)
            component.OnCastFinished(f.Session.World.Actors.Find(30)!, new() { Action = new(ActionType.Spell, 11497) });
        f.Native.Finish(f.Native.Actors[30], f.Spell(11497)); f.Compare();
        f.Effect(2, 11360); f.Effect(3, 11498); f.Frame(1000);
        Check(f.Native.Casts.Count == 4, "Construct7 Dispose2/4 Effects and unrelated watched Finish leave independent original lists");
    }

    private static void Construct7Spread()
    {
        using var f = Construct7Fixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(300, 0, f.Center + Vector3.UnitX * 40) with { Kind = 1, SubKind = 4 });
        f.Party.Add(new(63, "", 300)); f.Frame(.1);
        f.Change(20, a => a with { Cast = f.Spell(11365, 1, target: 300) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x18D6, f.Center) with { Cast = f.Spell(11365, 1, target: 300) }); f.Frame(1);
        Check(f.Native.RidoranaDangerPlayers(f.NativeViewer).Single().Slot == 63
            && f.Native.DamageForHost(f.NativeViewer).Length == 0, "Construct7 original slot63 Danger no Spread prediction");
        var old = f.Actors.Single(a => a.Id == 300); f.Actors.Remove(old); f.Frame(2); f.Actors.Add(old); f.Frame(3);
        Check(!f.Native.RidoranaDangerPlayers(f.NativeViewer).Any(), "Construct7 same ID replacement does not inherit priority");
        var component = f.Source!.Components.OfType<SpreadFromCastTargets>().Single();
        for (var remaining = 1; remaining >= 0; --remaining)
        {
            component.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, 11365), TargetID = 300 });
            f.Native.Finish(f.NativeViewer, f.Spell(11365, target: 300)); f.Compare();
            Check(f.Native.Casts.Count == remaining, "Construct7 third caster TargetID Finish consumes first original only");
        }
    }

    private static void Construct7Release()
    {
        foreach (var mode in new[] { "director", "hp0", "distance", "clear" })
        {
            using var f = Construct7Fixture(); f.Frame(0);
            f.Actors.Add(Cll1Fixture.Actor(300, 0x22A3, f.Center)); f.Frame(.1);
            Check(f.Native.RidoranaDrawEnemies().Count() == 2, "Construct7 populated lazy original enemy groups");
            if (mode == "director")
                f.Frame(1, packet: new MechanicEventDirectorUpdate(0, 0x40000005, 0, 0, 0, 0), native: () => f.Region.Director(0x40000005));
            else if (mode == "clear") f.Native.Clear();
            else
            {
                f.Change(1, a => a with { Hp = 0 });
                if (mode == "distance") f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 600 });
                f.Frame(1);
            }
            if (mode != "clear") f.Frame(2);
            Check(((System.Collections.IDictionary)typeof(BozjaEncounter).GetField("ridoranaEnemies", BindingFlags.NonPublic | BindingFlags.Instance)!
                .GetValue(f.Native)!).Count == 0, "Construct7 retired original enemy references released " + mode);
        }
    }
}
