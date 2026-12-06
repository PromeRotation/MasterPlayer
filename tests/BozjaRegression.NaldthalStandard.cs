using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;
using static BossMod.BossComponent;

internal static partial class BozjaRegression
{
    private static void RunNaldthalStandard(Action<string, Action> run)
    {
        run("Naldthal source finite stacks capacities 8 and 24 independent Finish counters reset dead raw targets", NaldthalFiniteStacks);
        run("Naldthal source standard grouped and ordinary Finish hidden prefix frozen activation", NaldthalStandardAoes);
        run("Naldthal source SoulVessel original module list reset insertion removal nonNPC and priority zero", NaldthalSoulVessels);
    }

    private static CastrumFixture NaldthalFixture(bool combat = true) => new(combat, alliance: NaldthalCatalog.Definition);

    private static void NaldthalFiniteStacks()
    {
        using var f = NaldthalFixture();
        // A ninth member at high slot distinguishes eight-player and
        // twenty-four-player capacity without changing either source rule.
        f.Actors.Add(Cll1Fixture.Actor(163, 0, f.Center) with { Kind = 1, SubKind = 4 });
        f.Party.Add(new(63, "", 163));
        foreach (var member in f.Party) f.Change(member.EntityId, a => a with { Position = f.Center });
        f.Frame(0, compare: false);
        var trialRule = NaldthalCatalog.Definition.Rules.Single(r => r.Component == "HeavensTrialStack");
        var magmaticRule = NaldthalCatalog.Definition.Rules.Single(r => r.Component == "MagmaticSpell");
        var trial = (CastStackSpread)f.Source!.Components.Single(c => c.GetType().Name == trialRule.Component);
        var magmatic = (CastStackSpread)f.Source.Components.Single(c => c.GetType().Name == magmaticRule.Component);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Change(20, a => a with { Cast = f.Spell(28959, 1) });
        f.Change(21, a => a with { Cast = f.Spell(28973, 1) });
        f.Frame(1, compare: false);

        void Compare(CastStackSpread source, BozjaRule rule)
        {
            Check(source.Stacks.Select(s => (s.Target.InstanceID, s.Activation))
                .SequenceEqual(f.Native.Casts.Where(c => c.Rule == rule).Select(c => (c.Target!.Actor.Id, c.Activation))),
                "Naldthal exact raw per-component stack list");
            Check(source.NumFinishedStacks == f.Native.FinishedStacks(rule), "Naldthal independent finished stack count");
            foreach (var member in f.Party)
            {
                var viewer = f.Native.Actors[member.EntityId];
                var original = f.Session.World.Actors.Find(member.EntityId)!;
                var hints = new TextHints(); source.AddHints(member.Slot, original, hints);
                Check(hints.SequenceEqual(f.Native.StackHints(viewer, rule).Select(h => (h.Text, h.Risky))),
                    "Naldthal capacity exact risky and satisfied hints");
                var ai = new AIHints(); source.AddAIHints(member.Slot, original, default, ai);
                var zones = f.Native.Navigation(viewer).Where(z => z.Component == rule.Component).ToArray();
                Check(ai.ForbiddenZones.Count == zones.Length && ai.PredictedDamage.Count == 0,
                    "Naldthal finite stacks exact navigation count and no invented damage");
                for (var i = 0; i < zones.Length; ++i)
                {
                    Check(ai.ForbiddenZones[i].Item2 == zones[i].Activation, "Naldthal finite stack raw clock");
                    for (var x = f.Center.X - 10; x < f.Center.X + 10; x += .713f)
                        for (var z = f.Center.Z - 10; z < f.Center.Z + 10; z += .731f)
                            Check(ai.ForbiddenZones[i].Item1.Distance(new(x, z)) == zones[i].Distance(x, z),
                                "Naldthal finite stack exact raw complement and buddy SDF");
                }
                foreach (var stack in f.Native.Stacks(rule))
                {
                    var expected = source.Stacks.Single(s => s.Target.InstanceID == stack.Target!.Actor.Id);
                    var safe = ReferenceEquals(stack.Target, viewer) || (expected.IsInside(original)
                        ? expected.NumInside(f.Source) <= expected.MaxSize : expected.NumInside(f.Source) < expected.MaxSize)
                        && !source.IsStackTarget(original);
                    Check(safe == f.Native.StackSafe(stack, viewer), "Naldthal finite stack source foreground color");
                }
            }
        }
        void CompareBoth() { Compare(trial, trialRule); Compare(magmatic, magmaticRule); }
        CompareBoth();
        Check(f.Native.StackHints(f.NativeViewer, trialRule).Single().Risky
            && !f.Native.StackHints(f.NativeViewer, magmaticRule).Single().Risky,
            "Naldthal nine living members overfill eight but satisfy twenty-four");
        for (var slot = 8; slot < 24; ++slot)
        {
            var id = (ulong)(200 + slot);
            f.Actors.Add(Cll1Fixture.Actor(id, 0, f.Center) with { Kind = 1, SubKind = 4 });
            f.Party.Add(new(slot, "", id));
        }
        f.Frame(1.5, compare: false); CompareBoth();
        Check(f.Native.StackHints(f.NativeViewer, magmaticRule).Single().Risky,
            "Naldthal twenty-five living members overfill Magmatic maximum");
        f.Change(163, a => a with { Dead = true }); f.Frame(2, compare: false); CompareBoth();
        Check(!f.Native.StackHints(f.NativeViewer, magmaticRule).Single().Risky,
            "Naldthal exactly twenty-four living members satisfy Magmatic maximum");
        f.Change(100, a => a with { Dead = true }); f.Frame(3, compare: false); CompareBoth();
        Check(trial.Active && magmatic.Active && f.Native.Stacks(trialRule).Length == 0
            && f.Native.Casts.Count(c => c.Rule == trialRule) == 1, "Naldthal dead target keeps raw active stack");
        f.Change(100, a => a with { Dead = false }); f.Frame(4, compare: false); CompareBoth();

        void Finish(uint action, ulong target)
        {
            var spell = NaldthalSpell(action); spell.TargetID = target;
            trial.OnCastFinished(f.Session.World.Actors.Find(21)!, spell); magmatic.OnCastFinished(f.Session.World.Actors.Find(21)!, spell);
            f.Native.Finish(f.Native.Actors[21], f.Spell(action, target: target));
            CompareBoth();
        }
        Finish(28973, 999); Finish(28973, 100); Finish(28973, 100);
        Check(f.Native.FinishedStacks(magmaticRule) == 1 && f.Native.FinishedStacks(trialRule) == 0,
            "Naldthal same target different AID cross-source Finish only consumes matching component once");
        Finish(28959, 100);
        f.Native.ResetNaldthal("HeavensTrialStack");
        Check(f.Native.FinishedStacks(trialRule) == 0 && f.Native.FinishedStacks(magmaticRule) == 1,
            "Naldthal resetting Trial does not reset Magmatic completion");
        f.Native.Clear();
        Check(f.Native.FinishedStacks(magmaticRule) == 0, "Naldthal full module clear removes per-rule counts");
    }

    private static void NaldthalStandardAoes()
    {
        foreach (var action in new[] { 29368u, 29370u, 28944u, 28970u })
        {
            using var f = NaldthalFixture(false); f.Frame(0, compare: false);
            var rule = NaldthalCatalog.Definition.Rules.Single(r => r.Actions.Contains(action));
            f.Change(20, a => a with { Cast = f.Spell(action, total: 5.2f) }); f.Frame(.5, compare: false);
            f.Change(1, a => a with { InCombat = true }); f.Frame(.7, compare: false);
            var source = (GenericAOEs)f.Source!.Components.Single(c => c.GetType().Name == rule.Component);
            void Compare()
            {
                var expected = source.ActiveAOEs(0, f.Viewer).ToArray();
                var actual = f.Native.Visible(f.NativeViewer).Where(a => a.Cast.Rule == rule).ToArray();
                Check(expected.Length == actual.Length, "Naldthal standard active AOE prefix");
                for (var i = 0; i < actual.Length; ++i)
                {
                    Check(expected[i].Origin.ToVec3() == actual[i].Cast.Origin && expected[i].Rotation.Rad == actual[i].Cast.Rotation
                        && expected[i].Activation == actual[i].Cast.Activation && expected[i].Risky == actual[i].Risky,
                        "Naldthal standard raw NPC clock frozen pose and risk");
                    for (var x = f.Center.X - 40; x < f.Center.X + 40; x += 1.713f)
                        for (var z = f.Center.Z - 40; z < f.Center.Z + 40; z += 1.731f)
                            Check(expected[i].Check(new(x, z)) == actual[i].Cast.Contains(new(x, 0, z)),
                                "Naldthal standard raw geometry");
                }
            }
            var frozenActivation = source.ActiveAOEs(0, f.Viewer).ToArray().Single().Activation;
            Compare(); f.Frame(100, compare: false); Compare();
            Check(f.Native.Casts.Single().Activation == frozenActivation,
                "Naldthal SimpleAOEs keeps activation captured at cold Start");
            // SimpleAOEGroups consumes any ordinary Finish by source ID.
            var finishAction = rule.GroupedFinish ? 999u : action;
            var spell = NaldthalSpell(finishAction);
            source.OnCastFinished(f.Session.World.Actors.Find(20)!, spell);
            f.Native.Finish(f.Native.Actors[20], f.Spell(finishAction));
            Compare();
            Check(!f.Native.Casts.Any(c => c.Rule == rule), "Naldthal grouped or watched ordinary Finish");
            if (action != 28944) continue;
            for (var i = 0; i < 5; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center)
                    with { Cast = f.Spell(28944, 101, total: 30) });
            f.Frame(101, compare: false); Compare();
            Check(f.Native.Casts.Count(c => c.Rule == rule) == 5 && f.Native.Visible().Count(a => a.Cast.Rule == rule) == 3,
                "Naldthal WaywardSoul retains hidden fourth and fifth");
            f.Change(34, a => a with { Cast = null }); f.Frame(102, compare: false); Compare();
            f.Change(30, a => a with { Cast = null }); f.Frame(103, compare: false); Compare();
            Check(f.Native.Visible().Where(a => a.Cast.Rule == rule).Select(a => a.Cast.Source.Actor.Id).SequenceEqual([31UL, 32UL, 33UL]),
                "Naldthal WaywardSoul original hidden promotion order");
        }
    }

    private static void NaldthalSoulVessels()
    {
        using var f = NaldthalFixture(); f.Frame(0, compare: false);
        var source = (Adds)f.Source!.Components.Single(c => c.GetType().Name == "SoulVessel");
        void Compare()
        {
            Check(source.Actors.Select(a => a.InstanceID).SequenceEqual(f.Native.NaldthalVessels.Select(a => a.Actor.Id)),
                "Naldthal SoulVessel exact module cache order");
            Check(source.ActiveActors.Select(a => a.InstanceID).SequenceEqual(f.Native.NaldthalActiveVessels.Select(a => a.Actor.Id)),
                "Naldthal SoulVessel targetable and living active list");
        }
        f.Actors.Add(Cll1Fixture.Actor(70, 0x38A1, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(71, 0x38A1, f.Center) with { Kind = 1, SubKind = 4 });
        f.Frame(1, compare: false); Compare();
        var list = f.Native.NaldthalVessels;
        f.Native.ResetNaldthal("SoulVessel");
        Check(ReferenceEquals(list, f.Native.NaldthalVessels), "Naldthal SoulVessel Reset preserves module cache reference");
        f.Change(70, a => a with { Dead = true }); f.Change(71, a => a with { Targetable = false });
        f.Frame(2, compare: false); Compare();
        Check(!f.Native.NaldthalActiveVessels.Any() && f.Native.NaldthalVessels.Count == 2,
            "Naldthal SoulMeasure active empty does not require destruction");
        f.Actors.RemoveAll(a => a.Id == 70); f.Frame(3, compare: false); Compare();
        f.Actors.Add(Cll1Fixture.Actor(70, 0x38A1, f.Center)); f.Frame(4, compare: false); Compare();
        Check(f.Native.NaldthalVessels.Select(a => a.Actor.Id).SequenceEqual([71UL, 70UL]),
            "Naldthal SoulVessel same ID replacement appends new original after surviving actor");
        Check(f.Native.TargetPriority(f.Actors.Single(a => a.Id == 70)) == 0
            && f.Native.TargetPriority(f.Actors.Single(a => a.Id == 1)) == null,
            "Naldthal SoulVessel priority overrides only matching OID to zero");
        var vessel = f.Actors.Single(a => a.Id == 70) with { Kind = 2, IsEnemy = true, ObjectIndex = 4 };
        var passive = f.Actors.Single(a => a.Id == 1) with
            { Kind = 2, IsEnemy = true, ObjectIndex = 2, InCombat = false, AggroPlayer = false };
        ulong Select(ulong current, params MasterPlayer.Replay.ReplayActorState[] actors)
            => MasterPlayer.Mechanics.Quests.QuestTargetPriority.Select(1054, actors, current, f.Center,
                assignedPriority: f.Native.TargetPriority);
        Check(Select(0, passive, vessel) == 70, "Naldthal actual selector retains unmatched passive base priority");
        Check(Select(1, passive with { AggroPlayer = true }, vessel) == 1,
            "Naldthal equal zero priority retains current boss");
        Check(Select(0, passive, vessel with { Hp = 1 }) == 0,
            "Naldthal PendingDead vessel resists Adds setter");
        Check(MasterPlayer.Mechanics.Quests.QuestTargetPriority.Select(1054, [vessel], 0, f.Center) == 0,
            "Naldthal territory target selection requires native module callback");
    }
}
