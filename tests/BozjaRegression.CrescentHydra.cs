using System.Numerics;
using System.Collections;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunCrescentHydra(Action<string, Action> run)
    {
        run("Crescent Hydra source all validated actions and gaze locked lead", CrescentHydraOrdinary);
        run("Crescent Hydra source six demonstrations authoritative correction repeat Effect and expiry", CrescentHydraSequence);
        run("Crescent Hydra source poison permanent sequence position refresh and strict expiry", CrescentHydraPoison);
    }

    private static void CrescentHydraOrdinary()
    {
        using var f = CrescentCEFixture(CrescentHydraCatalog.Definition);
        f.Frame(0);
        var time = .1d;
        foreach (var action in CrescentHydraCatalog.Definition.Rules.Single(r => r.Component == "HydraAOEs").Actions)
        {
            f.Change(20, a => a with { Cast = f.Spell(action, time, total: 2, point: f.Center + Vector3.UnitZ * 7) });
            f.Frame(time);
            DisplacementEffect(f, time += 2.3d, action);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
        }
        f.Change(20, a => a with { Cast = f.Spell(0xB869, time, total: 2) }); f.Frame(time);
        f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
        f.Change(20, a => a with { Cast = f.Spell(0xB857, time, total: 3, point: f.Center - Vector3.UnitZ * 12) });
        f.Frame(time);
        var gaze = f.Source!.Components.OfType<GenericGaze>().Single();
        var eyes = gaze.ActiveEyes(0, f.Viewer).ToArray();
        Check(eyes.Select(e => (e.Position.ToVec3(), e.Activation, e.ActorID))
            .SequenceEqual(f.Native.Eyes.Select(e => (e.Position, e.Activation, e.SourceId))),
            "Hydra exact locked gaze caster position and NPC finish minus float .75 lead");
        var locked = f.Native.Eyes.Single();
        f.Change(20, a => a with { Position = a.Position + Vector3.UnitZ * 3 }); f.Frame(time += .1d);
        Check(f.Native.Eyes.Single().Position == locked.Position, "Hydra gaze does not follow moved caster");
        f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
        Check(f.Native.Eyes.Count == 0, "Hydra watched Finish removes eye");
        // The legacy source feed DTO has no EventHappened field. Exercise this
        // source callback directly instead of claiming the adapter conveyed it.
        gaze.OnCastStarted(f.Session.World.Actors.Find(20)!, new ActorCastInfo
            { Action = new(ActionType.Spell, 0xB857), TotalTime = 5, EventHappened = true });
        f.Native.Actors[20].Cast = f.Spell(0xB857, time) with { EffectSeen = true };
        f.Native.Start(f.Native.Actors[20]);
        Check(f.Native.Eyes.Count == 0 && gaze.ActiveEyes(0, f.Viewer).Length == 0,
            "Hydra cold already-resolved gaze does not add eye");
    }

    private static void CrescentHydraSequence()
    {
        using var f = CrescentCEFixture(CrescentHydraCatalog.Definition);
        f.Frame(0);
        // The helper starts before the visual in the same recording window.
        var angles = new[] { 0f, -30f * (MathF.PI / 180f), 30f * (MathF.PI / 180f), -MathF.PI, MathF.PI, 1.8f };
        f.Change(20, a => a with { Cast = f.Spell(0xB86C, .1) with { Rotation = angles[0] } }); f.Frame(.1);
        f.Change(1, a => a with { Cast = f.Spell(0xB86D, .2) }); f.Frame(.2);
        for (var i = 1; i < 6; ++i)
        {
            f.Change(20, a => a with { Cast = null }); f.Frame(i);
            f.Change(20, a => a with { Cast = f.Spell(0xB86C, i + .1) with { Rotation = angles[i] } });
            f.Frame(i + .1);
        }
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "MultipleBreathsSequence"),
            "Demonstrations never become dangerous previews");
        f.Change(1, a => a with { Rotation = -.2f }); f.Frame(5.2);
        DisplacementEffect(f, 5.3, 0xB86D);
        Check(f.Native.CrescentHydraBreaths.Steps.Count == 6
            && f.Native.CrescentHydraBreaths.Steps.All(s => s.Actor == 0),
            "Six predictions start with ActorID zero");
        var first = f.Native.CrescentHydraBreaths.Steps[0].Activation;
        f.Change(1, a => a with { Rotation = 0 }); f.Frame(5.35);
        DisplacementEffect(f, 5.4, 0xB86D);
        Check(f.Native.CrescentHydraBreaths.Steps[0].Activation > first, "Repeated visual Effect reanchors learned sequence");
        var component = f.Source!.Components.Single(c => c.GetType().Name == "MultipleBreathsSequence");
        var sourceSteps = ((IEnumerable)component.GetType().GetField("_steps", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(component)!).Cast<object>().ToArray();
        Check(sourceSteps.Select(s => ((uint)s.GetType().GetField("ActionID")!.GetValue(s)!,
                ((Angle)s.GetType().GetField("Rotation")!.GetValue(s)!).Rad,
                (DateTime)s.GetType().GetField("Activation")!.GetValue(s)!,
                (ulong)s.GetType().GetField("ActorID")!.GetValue(s)!))
            .SequenceEqual(f.Native.CrescentHydraBreaths.Steps.Select(s => (s.Action, s.Rotation, s.Activation, s.Actor))),
            "Hydra source exact classification including +/-30 degrees and both pi endpoints");
        f.Change(20, a => a with { Cast = f.Spell(0xC5F3, 5.5, total: .5f) with { Rotation = 1.2f, EffectSeen = true } });
        f.Frame(5.5);
        Check(f.Native.CrescentHydraBreaths.Steps.Any(s => s.Actor == 20 && s.Rotation == 1.2f),
            "Authoritative short cast corrects prediction even EffectSeen");
        DisplacementEffect(f, 5.6, 0xC5F2);
        DisplacementEffect(f, 5.7, 0xC5F1);
        f.Actors.RemoveAll(a => a.Id == 20); f.Frame(5.8);
        Check(f.Native.CrescentHydraBreaths.Steps.Count == 4, "Destroyed helper does not clear source sequence");
        f.Frame(30);
        Check(f.Native.CrescentHydraBreaths.Steps.Count == 0, "Strict step expiry eventually retires all predictions");
    }

    private static void CrescentHydraPoison()
    {
        using var f = CrescentCEFixture(CrescentHydraCatalog.Definition);
        f.Frame(0);
        void Effect(double at, uint action, uint sequence)
            => f.Frame(at, packet: new MechanicEventActionEffect(20, 1, action, 0, 0,
                f.Center - Vector3.UnitX * 15, sequence, 0, 0, []),
                native: () => f.Region.Effect(20, action, globalSequence: sequence, position: f.Center - Vector3.UnitX * 15));
        Effect(.1, 0xB851, 50);
        var origin = f.Native.CrescentHydraPools.Pools.Single().Origin;
        Check(origin != f.Center - Vector3.UnitX * 15, "Poison pool uses caster position rather than EffectPosition");
        Effect(.2, 0xB859, 50);
        Check(f.Native.CrescentHydraPools.Pools.Single().ExpiresAt == START.AddSeconds(.1).AddSeconds(10.5d),
            "Poison permanent global sequence is shared across action IDs");
        Effect(.3, 0xB859, 51);
        Check(f.Native.CrescentHydraPools.Pools.Single().ExpiresAt == START.AddSeconds(.3).AddSeconds(1.25d),
            "Tick shortens initial predicted lifetime");
        f.Change(20, a => a with { Position = a.Position + Vector3.UnitX * .75f }); f.Frame(.4);
        Effect(.5, 0xB851, 0);
        Check(f.Native.CrescentHydraPools.Pools.Count == 1
            && f.Native.CrescentHydraPools.Pools[0].Origin == origin
            && f.Native.CrescentHydraPools.Pools[0].CreatedAt == START.AddSeconds(.5),
            "Inclusive .75 position match preserves origin and resets growth clock");
        f.Actors.RemoveAll(a => a.Id == 20); f.Frame(.6);
        Check(f.Native.CrescentHydraPools.Pools.Count == 1, "Actor destruction does not delete position pool");
        f.Frame(11);
        Check(f.Native.CrescentHydraPools.Pools.Count == 1, "Pool exact expiry retained");
        f.Frame(11.0001);
        Check(f.Native.CrescentHydraPools.Pools.Count == 0, "Pool strict expiry removed");
        f.Actors.Add(Cll1Fixture.Actor(20, 0x233C, f.Center)); f.Frame(12);
        Effect(12.1, 0xB859, 0);
        Check(f.Native.CrescentHydraPools.Pools.Count == 1, "Live in-arena tick restores missed spill");
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 30 }); f.Frame(12.2);
        Effect(12.3, 0xB859, 0);
        Check(f.Native.CrescentHydraPools.Pools.Count == 1, "Out-of-arena tick cannot create new pool");
    }
}
