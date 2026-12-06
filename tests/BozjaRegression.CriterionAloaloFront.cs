using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Quests;

internal static partial class BozjaRegression
{
    private static void RunCriterionAloaloFront(Action<string, Action> run)
    {
        foreach (var definition in CriterionAloaloFrontCatalog.Definitions)
        {
            run($"Criterion Aloalo front {definition.Key} complete timeline standard cross-pack and Twister",
                () => CriterionFrontChain(definition));
            run($"Criterion Aloalo front {definition.Key} original candidate priority and identity",
                () => CriterionFrontTargets(definition));
            if (!definition.Key.EndsWith("Ray"))
                run($"Criterion Aloalo front {definition.Key} bubble reset hidden FIFO Finish original caster",
                    () => CriterionFrontBubble(definition));
        }
    }

    private static void CriterionFrontFrame(CastrumFixture f, double at)
    {
        f.Frame(at);
        CriterionAloaloTimelineCompare(f);
        var twister = f.Source!.Components.OfType<Adds>().Single();
        Check(twister.Actors.Select(a => (a.InstanceID, a.Position.ToVec3(), a.IsDead, a.IsTargetable))
            .SequenceEqual(f.Native.CriterionTwisters.Select(a =>
                (a.Actor.Id, a.Actor.Position with { Y = 0 }, a.Actor.Dead, a.Actor.Targetable))),
            "Criterion Twister raw cache keeps dead untargetable actors and removes destroyed actors");
    }

    private static void CriterionFrontChain(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        var savage = definition.Territory == 1180;
        var kiwakin = definition.Key.EndsWith("Kiwakin");
        var snipper = definition.Key.EndsWith("Snipper");
        f.Actors.Add(Cll1Fixture.Actor(30, 0x40CE, f.Center + Vector3.UnitX * 5) with { Dead = true, Targetable = false });
        CriterionFrontFrame(f, 0);
        Check(f.Native.ActiveRules.Count() == 4 && !f.Native.Navigation(f.NativeViewer).Any(),
            "Criterion Twister is display only, never inferred helper danger");
        void Cast(double at, uint action, ulong caster = 1)
        {
            f.Change(caster, a => a with { Cast = f.Spell(action, at, target: 100) });
            CriterionFrontFrame(f, at);
        }
        void Finish(double at, ulong caster = 1)
        {
            f.Change(caster, a => a with { Cast = null });
            CriterionFrontFrame(f, at);
        }
        if (kiwakin)
        {
            foreach (var start in new[] { 1d, 15d })
            {
                Cast(start, savage ? 35783u : 35950u);
                Check(f.Native.CriterionLeadCount == 0 && f.Native.ActiveRules.Last().Component == "LeadHook",
                    "Criterion LeadHook activates fresh counter without damage prediction");
                Finish(start + .1);
                for (var i = 0; i < 3 && start == 1; ++i)
                {
                    f.Frame(start + .2 + i * .01, packet: new MechanicEventActionEffect(20, 1, 35938, 0, 0, default, 77, 0, 0, []),
                        native: () => f.Region.Effect(20, 35938, globalSequence: 77));
                    CriterionAloaloTimelineCompare(f);
                }
                if (start == 15)
                {
                    CriterionFrontFrame(f, 16.201);
                    CriterionFrontFrame(f, 18.302);
                    CriterionFrontFrame(f, 20.403);
                }
                Check(!f.Native.ActiveRules.Any(r => r.Component == "LeadHook"), "Criterion third duplicate-sequence hit exits counter");
                if (start == 1)
                {
                    Cast(2, savage ? 35784u : 35939u); Finish(3);
                    Cast(4, savage ? 35785u : 35768u); Finish(5);
                    Cast(6, savage ? 35788u : 35940u, 20); Finish(7, 20);
                }
            }
        }
        else if (snipper)
        {
            for (var i = 0; i < 2; ++i)
            {
                var at = 1d + i * 8;
                Cast(at, savage ? 35788u : 35940u); Finish(at + 1);
                Cast(at + 2, savage ? 35786u : 35769u); Finish(at + 3);
                Cast(at + 4, savage ? 35787u : 35770u); Finish(at + 5);
            }
            Cast(16, savage ? 35785u : 35768u, 20); Finish(17, 20);
        }
        else
        {
            Cast(1, savage ? 35915u : 35773u); Finish(2);
            Cast(3, savage ? 35790u : 35775u); Finish(4);
            Cast(5, savage ? 35789u : 35774u); Finish(6);
            Check(f.Native.CriterionAloaloTimeline!.Diagnostics.Count == 1,
                "Criterion Ray preserves source Expulsion expectation for actual Whorl cast");
        }
        CriterionFrontFrame(f, 100);
        Check(f.Native.CriterionAloaloTimeline!.StateId == 0xFF0000, "Criterion permanent terminal state");
        f.Actors.RemoveAll(a => a.Id == 30);
        CriterionFrontFrame(f, 101);
        Check(!f.Native.CriterionTwisters.Any(), "Criterion Destroy removes Twister draw cache");
        f.Change(1, a => a with { Hp = 0 }); f.Frame(102);
        Check(!f.Native.Active && !f.Native.ActiveRules.Any() && f.Native.CriterionAloaloTimeline == null,
            "Criterion front primary phase completion clears persistent and counter components");
    }

    private static void CriterionFrontBubble(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        f.Frame(0);
        void Cast(ulong id, uint action, double at)
        {
            f.Change(id, a => a with { Cast = f.Spell(action, at, point: f.Center + new Vector3(2.125f, 0, -3.375f)) });
            f.Frame(at);
        }
        Cast(20, 35769, 1);
        Check(f.Native.Casts.Count == 2 && f.Native.Visible().Count() == 1, "Criterion bubble hidden back item and risky head");
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        Cast(21, 35786, 2);
        Check(f.Native.Casts.Count == 2, "Criterion mixed difficulty new Bubble clears entire previous queue");
        f.Change(20, a => a with { Cast = null }); f.Frame(3);
        Check(f.Native.Casts.Count == 1 && f.Native.Visible().Single().Cast.Shape is MasterPlayer.Spatial.SafeZone.FanTemplate { Radius: 6 },
            "Criterion unrelated caster old Bubble Finish consumes current head");
        f.Effect(4, 35787);
        Check(f.Native.Casts.Count == 1, "Criterion Bubble effects do not consume");
        f.Change(21, a => a with { Cast = null }); f.Frame(5);
        Check(f.Native.Casts.Count == 0, "Criterion other Bubble Finish consumes remaining back item");
        Cast(20, 35787, 6);
        Check(!f.Native.Casts.Any(), "Criterion CrabDribble start does not invent queue");
        f.Change(20, a => a with { Cast = null }); f.Frame(7);
        Cast(20, 35769, 8);
        f.Actors.RemoveAll(a => a.Id == 20); f.Frame(9);
        f.Frame(100);
        Check(f.Native.Casts.Count == 1 && f.Native.Visible().Count() == 1,
            "Criterion Destroy dispatches the original cast Finish once and retains the promoted tail without TTL");
    }

    private static void CriterionFrontTargets(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        f.Change(1, a => a with { IsEnemy = false });
        f.Change(20, a => a with { IsEnemy = false });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x40CE, f.Center + Vector3.UnitX * 12) with { IsEnemy = true, ObjectIndex = 20 });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x233C, f.Center + Vector3.UnitX * 1) with { IsEnemy = true, ObjectIndex = 22 });
        f.Frame(0);
        using var builder = new AIHintsBuilder(f.Session.World, f.Session.BossModules, f.Session.ZoneModules, null);
        void Targets(ulong expected)
        {
            var ai = new AIHints(); builder.Update(ai, 0, false);
            foreach (var candidate in ai.PotentialTargets)
            {
                if (candidate.Actor.OID == 0x40CE)
                    Check(candidate.Priority == (candidate.Actor.PendingDead ? -1 : 0), "Criterion source Adds0 override preserves Pointless");
                else Check(candidate.Priority == -3, "Criterion source non-Twister keeps passive priority");
            }
            var snapshots = f.Native.Actors.Values.Select(a => a.Actor with
                { ObjectIndex = a.CreationObjectIndex, FateId = a.CreationFateId });
            var target = QuestTargetPriority.Select(definition.Territory, snapshots, 0, f.NativeViewer.Actor.Position,
                f.Party.Select(p => p.EntityId).ToHashSet(), assignedPriority: f.Native.TargetPriority);
            Check(ai.ForcedTarget == null && target == expected,
                $"Criterion candidate expected={expected} actual={target} forced={ai.ForcedTarget?.InstanceID} active={f.Native.Active} index={f.Native.Actors.GetValueOrDefault(30UL)?.CreationObjectIndex}");
        }
        Targets(30);
        f.Change(30, a => a with { Hp = 1 }); f.Frame(1); Targets(0);
        f.Change(30, a => a with { Hp = 1000, Position = f.Center + new Vector3(12, 13, 0), ObjectIndex = 201 });
        f.Frame(2); Targets(30);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(3); Targets(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x40CE, f.Center) with { IsEnemy = true, ObjectIndex = 201 });
        f.Frame(4); Targets(0);
    }
}
