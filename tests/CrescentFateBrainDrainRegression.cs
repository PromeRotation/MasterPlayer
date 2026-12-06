using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Fates;
using static BossMod.Components.GenericAOEs;

internal static partial class CrescentFateVariantRegression
{
    private static void RunBrainDrain(Action<string, Action> run)
    {
        run("Crescent BrainDrain source six components standard parameters hot cold", BrainDrainStandard);
        run("Crescent BrainDrain source ZombieScales six displayed two danger grouped queue promotion", BrainDrainLimits);
        run("Crescent BrainDrain source triple FIFO equal later clocks sticky color cross caster Effect no timeout", BrainDrainQueue);
    }

    private static void BrainDrainStandard()
    {
        foreach (var rule in CrescentFateCatalog.Definitions.Single(d => d.Name == "BrainDrain").Rules
            .Where(r => r.Kind != CrescentFateRuleKind.TripleFlight))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = new Fixture("BrainDrain", !cold);
                    f.Cast(action);
                    if (cold) f.Activate();
                    f.Compare("standard and component order");
                    Check(f.Model.Definition.Rules.Select(r => r.Component)
                        .SequenceEqual(f.Module.Components.Select(c => c.GetType().Name)), "BrainDrain actual six source components");
                    f.Advance(.1);
                    f.Cast(action, 3, 4); f.Compare("second source");
                    f.Effect(action, 2); f.Compare("Effect retains watched cast");
                    f.End(); f.Compare("first Finish");
                    f.Advance(20); f.Compare("capped clock no invented timeout");
                    f.End(3); f.Compare("second Finish");
                }
    }

    private static void BrainDrainLimits()
    {
        using var f = new Fixture("BrainDrain");
        for (ulong id = 10; id < 18; ++id)
        {
            f.Add(f.Value(2) with { Id = id });
            f.Cast(id % 2 == 0 ? 42000u : 42001u, id);
            f.Compare("new source " + id);
        }
        Check(f.Native("ZombieScales").Length == 6 && f.Native("ZombieScales").Count(c => c.Danger) == 2,
            "BrainDrain display cap does not remove hidden casters");
        for (ulong id = 10; id < 18; ++id)
        {
            f.End(id);
            f.Compare("promotion " + id);
        }
        Check(f.Model.Casts.Count == 0, "BrainDrain all grouped casts consumed");
    }

    private static void BrainDrainRawQueue(Fixture f)
    {
        var component = f.Module.Components.Single(c => c.GetType().Name == "TripleFlightCyclone");
        var raw = (List<AOEInstance>)component.GetType().GetField("_aoes",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(component)!;
        var native = f.Model.Casts.Where(c => c.Rule.Kind == CrescentFateRuleKind.TripleFlight).ToArray();
        Check(raw.Count == native.Length, "BrainDrain hidden queue count");
        for (var i = 0; i < raw.Count; ++i)
        {
            var e = raw[i]; var a = native[i];
            Shape(e.Shape, a.Shape!, "BrainDrain hidden " + i);
            Check(e.Origin.ToVec3() == a.Origin && e.Rotation.Rad == a.Rotation
                && e.Activation == a.Activation && e.Risky == a.Risky && e.Color == (a.Danger ? Colors.Danger : 0),
                "BrainDrain hidden sticky fields " + i);
        }
    }

    private static void BrainDrainQueue()
    {
        foreach (var action in new uint[] { 42012, 42009 })
            foreach (var cold in new[] { false, true })
            {
                using var f = new Fixture("BrainDrain", !cold);
                f.Cast(action);
                if (cold) f.Activate();
                f.Compare("first sequence"); BrainDrainRawQueue(f);
                var queue = f.Model.Casts.Where(c => c.Rule.Kind == CrescentFateRuleKind.TripleFlight).ToArray();
                Check(queue.Length == 3 && queue[1].Activation == queue[2].Activation,
                    "BrainDrain both later stages share finish plus2.1f");
                f.End(); f.Compare("Finish retains FIFO"); BrainDrainRawQueue(f);
                f.Cast(action == 42012 ? 42009u : 42012u, 3);
                f.Compare("overlapping sequence"); BrainDrainRawQueue(f);
                f.Advance(40); f.Compare("no timeout"); BrainDrainRawQueue(f);
                foreach (var effect in new uint[] { 42014, 42011, 42013, 42009, 42012, 42014 })
                {
                    f.Effect(effect, 3);
                    f.Compare("cross caster FIFO " + effect); BrainDrainRawQueue(f);
                }
                Check(f.Model.Casts.Count(c => c.Rule.Kind == CrescentFateRuleKind.TripleFlight) == 0,
                    "BrainDrain all six original stages consumed");
            }
    }
}
