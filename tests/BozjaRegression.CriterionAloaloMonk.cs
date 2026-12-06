using System.Numerics;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunCriterionAloaloMonk(Action<string, Action> run)
    {
        foreach (var definition in CriterionAloaloMonkCatalog.Definitions)
        {
            run($"Criterion Aloalo Monk {definition.Key} complete timeline and display-only targeted knockback",
                () => CriterionMonkChain(definition));
            run($"Criterion Aloalo Monk {definition.Key} original actor replacement target immunity and Finish",
                () => CriterionMonkHistory(definition));
            run($"Criterion Aloalo Monk {definition.Key} cold current cast activation",
                () => CriterionMonkCold(definition));
        }
    }

    private static void CriterionMonkFrame(CastrumFixture f, double at)
    {
        CriterionFrontFrame(f, at);
        var source = f.Source!.Components.OfType<GenericKnockback>().Single();
        CrescentDisplacementCompareMovement(f, source);
        Check(!f.Native.Navigation(f.NativeViewer).Any() && !f.Native.Visible().Any()
            && !f.Native.DamageForHost(f.NativeViewer).Any(),
            "Criterion Hydroshot remains source display/hint only, no inferred navigation or damage prediction");
    }

    private static void CriterionMonkChain(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        var savage = definition.Territory == 1180;
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 15 });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x40CE, f.Center));
        CriterionMonkFrame(f, 0);
        for (var i = 0; i < 3; ++i)
        {
            var at = 1d + i * 2;
            f.Change(1, a => a with { Cast = f.Spell(savage ? 35793u : 35941u, at, target: 100) });
            CriterionMonkFrame(f, at);
            Check(f.Native.CrescentDisplacementDrawing(f.NativeViewer, f.Native.ActiveRules.First()).Count() == 1,
                "Criterion Hydroshot target sees projected displacement");
            f.Change(1, a => a with { Cast = null });
            CriterionMonkFrame(f, at + 1);
        }
        f.Change(1, a => a with { Cast = f.Spell(savage ? 35919u : 35771u, 7, target: 100) });
        CriterionMonkFrame(f, 7);
        f.Change(1, a => a with { Cast = null }); CriterionMonkFrame(f, 8);
        CriterionMonkFrame(f, 100);
        Check(f.Native.CriterionAloaloTimeline!.StateId == 0xFF0000, "Criterion Monk terminal state persists");
        f.Change(1, a => a with { Hp = 0 }); f.Frame(101);
        Check(!f.Native.Active && !f.Native.ActiveRules.Any(), "Criterion Monk primary HP0 clears phase");
    }

    private static void CriterionMonkHistory(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 15 });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center - Vector3.UnitX * 2));
        CriterionMonkFrame(f, 0);
        f.Change(20, a => a with { Cast = f.Spell(35941, 1, target: 100) }); CriterionMonkFrame(f, 1);
        f.Change(21, a => a with { Cast = f.Spell(35793, 2, target: 101) }); CriterionMonkFrame(f, 2);
        Check(!f.Native.CrescentDisplacementMovements(f.NativeViewer, f.Native.ActiveRules.First()).Any(),
            "Criterion latest caster replaces original even when it targets another player");
        f.Change(21, a => a with { Cast = a.Cast! with { TargetId = 100 }, Position = f.Center + Vector3.UnitZ * 3 });
        CriterionMonkFrame(f, 2.1);
        f.Effect(2.15, 35941);
        f.Change(20, a => a with { Cast = null }); CriterionMonkFrame(f, 2.2);
        var activation = f.Source!.Components.OfType<GenericKnockback>().Single().ActiveKnockbacks(0, f.Viewer)[0].Activation;
        f.Change(100, a => a with { Statuses = [new(160, 0, 100, activation.AddMilliseconds(1)) { SlotIndex = 59 }] });
        CriterionMonkFrame(f, 2.3);
        Check(!f.Native.CrescentDisplacementMovements(f.NativeViewer, f.Native.ActiveRules.First()).Any(),
            "Criterion strict immunity expiry after activation suppresses projection");
        f.Change(100, a => a with { Statuses = [] }); CriterionMonkFrame(f, 2.35);
        // Frame DTO rounds remaining status time to float; exact equality is
        // covered by the shared immunity contract rather than this serialization.
        f.Change(100, a => a with { Statuses = [new(160, 0, 100, activation.AddMilliseconds(-1)) { SlotIndex = 59 }] });
        CriterionMonkFrame(f, 2.4);
        Check(f.Native.CrescentDisplacementMovements(f.NativeViewer, f.Native.ActiveRules.First()).Count() == 1,
            "Criterion immunity ending before activation restores displacement");
        f.Change(21, a => a with { Cast = f.Spell(35771, 3, target: 100) });
        CriterionMonkFrame(f, 3);
        Check(!f.Native.CrescentDisplacementMovements(f.NativeViewer, f.Native.ActiveRules.First()).Any(),
            "Criterion old caster Finish clears cache before unrelated new cast");
        f.Change(21, a => a with { Cast = f.Spell(35941, 4, target: 100) }); CriterionMonkFrame(f, 4);
        f.Change(21, a => a with { Dead = true }); CriterionMonkFrame(f, 4.1);
        f.Actors.RemoveAll(a => a.Id == 21); CriterionMonkFrame(f, 4.2);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(35793, 5, target: 100) });
        CriterionMonkFrame(f, 5);
        CriterionMonkFrame(f, 50);
        Check(f.Native.CrescentDisplacementMovements(f.NativeViewer, f.Native.ActiveRules.First()).Count() == 1,
            "Criterion Hydroshot retains current cast after expected finish without TTL");
        f.Change(100, a => a with { Position = f.Center }); CriterionMonkFrame(f, 51);
        Check(!f.Native.CrescentDisplacementMovements(f.NativeViewer, f.Native.ActiveRules.First()).Any(),
            "Criterion Hydroshot coincident origin has no displacement direction");
        f.Change(21, a => a with { Cast = null }); CriterionMonkFrame(f, 52);
        f.Change(21, a => a with { Cast = f.Spell(35941, 53, target: 100) }); CriterionMonkFrame(f, 53);
        f.Change(21, a => a with { Cast = a.Cast! with { IsSpell = false } }); CriterionMonkFrame(f, 54);
        Check(!f.Native.CrescentDisplacementMovements(f.NativeViewer, f.Native.ActiveRules.First()).Any(),
            "Criterion Spell-to-Ability replacement dispatches old Finish but no new watched Start");
    }

    private static void CriterionMonkCold(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        f.Change(1, a => a with { InCombat = false, Cast = f.Spell(35941, 0, target: 100) });
        f.Change(20, a => a with { Cast = f.Spell(35793, 0, target: 101) });
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 15,
            Statuses = [new(160, 0, 100, START.AddSeconds(20)) { SlotIndex = 59 }] });
        f.Frame(0);
        Check(!f.Native.Active, "Criterion Monk cold load waits for primary combat");
        f.Change(1, a => a with { InCombat = true }); CriterionMonkFrame(f, .5);
        Check(!f.Native.CrescentDisplacementMovements(f.NativeViewer, f.Native.ActiveRules.First()).Any(),
            "Criterion Monk cold actor iteration retains last Hydroshot caster targeting other player");
        f.Change(20, a => a with { Cast = a.Cast! with { TargetId = 100 } }); CriterionMonkFrame(f, .6);
        Check(!f.Native.CrescentDisplacementMovements(f.NativeViewer, f.Native.ActiveRules.First()).Any(),
            "Criterion Monk cold slot59 immunity suppresses personal projection");
        f.Change(100, a => a with { Statuses = [] }); CriterionMonkFrame(f, .7);
        Check(f.Native.CrescentDisplacementMovements(f.NativeViewer, f.Native.ActiveRules.First()).Count() == 1,
            "Criterion Monk activation replays current Hydroshot once");
        f.Change(20, a => a with { Cast = null }); CriterionMonkFrame(f, 1);
    }
}
