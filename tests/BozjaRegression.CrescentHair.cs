using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunCrescentHair(Action<string, Action> run)
    {
        run("Crescent Hair source validated dual cut score and first-only risk", CrescentHairCuts);
        run("Crescent Hair source real target count urgent priorities and cleanup", CrescentHairTargets);
        run("Crescent Hair source pulls clocks duplicate any Finish immunity and event direction", CrescentHairPulls);
    }

    private static void CrescentHairCuts()
    {
        using var f = CrescentCEFixture(CrescentHairCatalog.Definition);
        f.Frame(0);
        var time = .1d;
        foreach (var action in CrescentHairCatalog.Definition.Rules.Single(r => r.Component == "CalofisteriAOEs").Actions)
        {
            f.Change(20, a => a with { Cast = f.Spell(action, time, total: 2) }); f.Frame(time);
            DisplacementEffect(f, time += 2.3d, action);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
        }
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
        f.Change(20, a => a with { Cast = f.Spell(0xC603, time, total: 2) with { Rotation = .713f } });
        f.Change(30, a => a with { Cast = f.Spell(0xC604, time, total: 4) with { Rotation = .713f + MathF.PI } });
        f.Frame(time);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "DualCuts" && a.Risky) == 1,
            "Only first unresolved dual cut is risky");
        DisplacementEffect(f, time += 2.3d, 0xC603);
        f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(time += .1d);
        f.Change(20, a => a with { Cast = f.Spell(0xB7E7, time, total: 2) }); f.Frame(time);
    }

    private static void CrescentHairTargets()
    {
        using var f = CrescentCEFixture(CrescentHairCatalog.Definition);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4BB9, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4BBA, f.Center));
        f.Frame(0);
        void Compare()
        {
            var ai = new AIHints();
            foreach (var id in new ulong[] { 30, 31 })
                ai.PotentialTargets.Add(new(f.Session.World.Actors.Find(id)!, 0, false));
            f.Source!.Components.Single(c => c.GetType().Name == "GarroteTargets").AddAIHints(0, f.Viewer, default, ai);
            foreach (var enemy in ai.PotentialTargets)
                Check(enemy.Priority == f.Native.TargetPriority(f.Native.Actors[enemy.Actor.InstanceID].Actor),
                    "Hair forced target priority matches source Targets.Count");
        }
        void Effect(double at, int count, ulong main = 0)
        {
            var targets = Enumerable.Range(0, count).Select(i => new MechanicActionEffectTarget((ulong)(900 + i), [])).ToArray();
            f.Frame(at, packet: new MechanicEventActionEffect(30, 1, 0xB7E0, main, 0, default, 100, 0, 0, targets),
                native: () => f.Region.Effect(30, 0xB7E0, main, globalSequence: 100, targetCount: count));
            Compare();
        }
        Compare();
        Effect(.1, 1);
        Effect(.2, 0, 100);
        Effect(.3, 2);
        f.Change(30, a => a with { Cast = f.Spell(0xB7E1, .4, total: 2) }); f.Frame(.4); Compare();
        f.Change(30, a => a with { Cast = null }); f.Frame(.5); Compare();
        Effect(.6, 1);
        f.Change(30, a => a with { Dead = true }); f.Frame(.7); Compare();
        f.Change(30, a => a with { Dead = false }); f.Frame(.8); Compare();
    }

    private static void CrescentHairPulls()
    {
        using var f = CrescentCEFixture(CrescentHairCatalog.Definition);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 3 });
        f.Frame(0);
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 15,
            Cast = f.Spell(0xB7E0, .1, total: 2, point: f.Center + Vector3.UnitX * 2) });
        f.Frame(.1);
        var source = f.Source!.Components.Single(c => c.GetType().Name == "MaliciousWeavePulls");
        var original = f.Session.World.Actors.Find(20)!;
        source.OnCastStarted(original, original.CastInfo!);
        f.Native.CrescentHairPulls.Start(f.Native.Actors[20], f.Native.Activation(f.Native.Actors[20]),
            f.Native.Activation(f.Native.Actors[20], 1.1d));
        f.Frame(.2);
        DisplacementEffect(f, .25, 0xB7E0);
        Check(((BossMod.Components.GenericKnockback)source).NumCasts == f.Native.CrescentHairPulls.WeaveNumCasts,
            "Weave real events retain source counter without removing forecast");
        f.Change(100, a => a with { Statuses = [new ReplayStatus(160, 0, 100, START.AddSeconds(100)) { SlotIndex = 59 }] });
        f.Frame(.3);
        f.Change(100, a => a with { Statuses = [] }); f.Frame(.4);
        f.Change(20, a => a with { Cast = f.Spell(0xB7DD, .5, total: 2) }); f.Frame(.5);
        Check(f.Native.CrescentHairPulls.Weaves.Count == 1, "Unwatched Finish removes only first duplicate weave");
        f.Change(20, a => a with { Cast = null }); f.Frame(.6);
        Check(f.Native.CrescentHairPulls.Weaves.Count == 0, "Second unwatched Finish releases remaining weave");
        f.Change(20, a => a with { Position = f.Center, Cast = f.Spell(0xB7E5, 1, total: 2) with { Rotation = 0 } });
        f.Frame(1);
        f.Change(20, a => a with { Cast = null, Dead = true }); f.Frame(1.1);
        Check(f.Native.CrescentHairPulls.Shears.Count == 1, "Hair shears retain pull through Finish and death");
        f.Change(20, a => a with { Dead = false }); f.Frame(1.2);
        DisplacementEffect(f, 1.3, 0xB9EF, 32768);
        Check(f.Native.CrescentHairPulls.Shears.Count == 0, "Hair shears matching Effect packet direction consumes pull");
        f.Frame(1.4, packet: new MechanicEventActionEffect(20, 1, 0xB9EF, 0, 0, default, 1300, 0, 32768, []),
            native: () => f.Region.Effect(20, 0xB9EF, globalSequence: 1300, rotationInt: 32768));
        DisplacementEffect(f, 1.5, 0xB9EF, 32768);
        Check(((BossMod.Components.GenericKnockback)f.Source.Components.Single(c => c.GetType().Name == "HairShearsPulls")).NumCasts
            == f.Native.CrescentHairPulls.ShearNumCasts && f.Native.CrescentHairPulls.ShearNumCasts == 2,
            "Shears count unmatched event while retaining permanent sequence deduplication");
        f.Change(20, a => a with { Cast = f.Spell(0xB7E5, 2, total: 2) with { Rotation = 0 } }); f.Frame(2);
        f.Actors.RemoveAll(a => a.Id == 20); f.Frame(2.1);
        Check(f.Native.CrescentHairPulls.Shears.Count == 0, "Hair shears original Actor destruction clears pull");
    }
}
