using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunImmaculateWarrior(Action<string, Action> run)
    {
        run("ImmaculateWarrior source all twelve components hot cold ordinary casts", ImmaculateStandard);
        run("ImmaculateWarrior source icon original targets third creation strict timeout", ImmaculateBaits);
        run("ImmaculateWarrior source fire cast event ground predictions and no TTL", ImmaculateVoidzone);
        run("ImmaculateWarrior source cold creation counts and Andreia phase completion", ImmaculateLifecycle);
        run("ImmaculateWarrior source pet icon interesting priority and viewpoint targeting", ImmaculatePriority);
    }

    private static CastrumFixture ImmaculateFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: ImmaculateWarriorCatalog.Definition)
        {
            ContentFinderOverride = 674,
        };
        for (var i = 0; i < 8; ++i) f.Change((ulong)(100 + i), a => a with { HitboxRadius = .5f });
        f.Actors.Add(Cll1Fixture.Actor(2, 0x29E0, f.Center + Vector3.UnitZ * 2));
        return f;
    }

    private static void ImmaculateStandard()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = ImmaculateFixture(!cold);
            f.Change(20, a => a with { Cast = f.Spell(17088, point: f.Center + Vector3.UnitZ * 7) });
            f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Source != null && f.Native.Active && f.Source.Components.Count() == 12,
                "Immaculate twelve actual source components");
            f.Change(20, a => a with { Cast = null }); f.Frame(.2);
            var at = 1d;
            foreach (var rule in ImmaculateWarriorCatalog.Definition.Rules.Where(r => r.Actions.Length != 0))
            {
                foreach (var action in rule.Actions)
                {
                    f.Change(20, a => a with
                    {
                        Cast = f.Spell(action, at, target: 101, point: f.Center + new Vector3(3.137f, 0, 4.271f)),
                    });
                    f.Frame(at);
                    f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 2, Rotation = 1.2f });
                    f.Change(101, a => a with { Position = f.Center + new Vector3(-1, 0, 3) });
                    f.Frame(at + .1);
                    f.Effect(at + .2, action);
                    f.Frame(at + 20);
                    f.Change(20, a => a with { Cast = null }); f.Frame(at + 20.1);
                    at += 21;
                }
            }
            f.Change(1, a => a with { Hp = 0, Dead = true }); f.Frame(at);
            Check(f.Native.Active, "Primary HP0 and death do not end Andreia phase");
            f.Change(2, a => a with { Dead = true }); f.Frame(at + .1);
            Check(f.Native.Completed, "Andreia death ends phase");
        }
    }

    private static void ImmaculateBaitState(CastrumFixture f)
    {
        var source = (GenericBaitAway)f.Source!.Components.Single(c => c.GetType().Name == "SanctifiedFireII");
        var timeout = (DateTime)source.GetType().GetField("Timeout", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source)!;
        var native = f.Native.Casts.Where(c => c.Rule.Component == "SanctifiedFireII").ToArray();
        Check(source.NumCasts == f.Native.ImmaculateFireCount && timeout == f.Native.ImmaculateFireTimeout,
            "Immaculate raw creation count and exact timeout");
        Check(source.CurrentBaits.Select(b => (b.Source.InstanceID, b.Target.InstanceID, b.Target.Position.ToVec3(), b.Target.IsDead, b.Target.IsDestroyed, b.Activation))
            .SequenceEqual(native.Select(b => (b.Source.Actor.Id, b.Target!.Actor.Id, b.Target.Actor.Position with { Y = 0 },
                b.Target.Actor.Dead, b.Target.Destroyed, b.Activation))), "Immaculate ordered original target generations");
    }

    private static void ImmaculateIcon(CastrumFixture f, double at, ulong actor, ulong target)
    {
        f.Frame(at, packet: new MechanicEventIcon(23, target, actor), native: () => f.Region.Icon(actor, 23, target));
        ImmaculateBaitState(f);
    }

    private static void ImmaculateBaits()
    {
        using var f = ImmaculateFixture();
        f.Frame(0);
        ImmaculateIcon(f, 1, 100, 101);
        ImmaculateIcon(f, 2, 100, 999);
        f.Change(101, a => a with { Dead = true }); f.Frame(3); ImmaculateBaitState(f);
        f.Effect(4, 17188); ImmaculateBaitState(f);
        f.Actors.RemoveAll(a => a.Id == 101); f.Frame(5); ImmaculateBaitState(f);
        f.Actors.Add(Cll1Fixture.Actor(101, 0, f.Center + Vector3.UnitX * 15) with { Kind = 1, SubKind = 4 });
        f.Frame(6); ImmaculateBaitState(f);
        f.Frame(12); ImmaculateBaitState(f);
        Check(f.Native.Casts.Count(c => c.Rule.Component == "SanctifiedFireII") == 2, "Timeout equality preserves both baits");
        f.Frame(12.001); ImmaculateBaitState(f);
        Check(f.Native.Casts.All(c => c.Rule.Component != "SanctifiedFireII"), "Timeout strictly later clears baits");
        ImmaculateIcon(f, 13, 100, 100);
        for (var i = 0; i < 6; ++i)
        {
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x29E5, f.Center + Vector3.UnitZ * i) with { EventState = 7, Dead = true });
            f.Frame(14 + i); ImmaculateBaitState(f);
            Check(f.Native.ImmaculateFireCount == (i + 1) % 3, "Every third Created resets including dead EState7");
        }
    }

    private static void ImmaculateVoidzone()
    {
        using var f = ImmaculateFixture();
        f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(17188, 1, target: 101) }); f.Frame(1);
        f.Change(101, a => a with { Position = f.Center + Vector3.UnitZ * 3 }); f.Frame(2);
        void Effect(double at, ulong target, Vector3 point)
            => f.Frame(at, packet: new MechanicEventActionEffect(20, 1, 17188, target, 0, point, 0, 0, 0, []),
                native: () => f.Region.Effect(20, 17188, target, point));
        Effect(3, 101, f.Center + Vector3.UnitX * 12);
        Effect(3.1, 999, f.Center + Vector3.UnitZ * 3);
        f.Change(20, a => a with { Cast = null }); f.Frame(4);
        Check(f.Native.ImmaculateFire.EventCount == 2 && f.Native.ImmaculateFire.CastCount == 0, "Effect freezes two positions independently of Finish");
        f.Frame(100);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x29E5, f.Center + Vector3.UnitZ * 3) with { Dead = true });
        f.Frame(101);
        Check(f.Native.ImmaculateFire.EventCount == 1, "One ground consumes one first event only");
        f.Frame(102);
        Check(f.Native.ImmaculateFire.EventCount == 0, "Same ground consumes next event next Update");
        f.Change(30, a => a with { EventState = 7 }); f.Frame(103);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(104);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x29E5, f.Center + new Vector3(7.137f, 0, 8.271f)));
        f.Frame(105);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "FireVoidzone") == 1,
            "Ground same ID recreation uses current original actor only");
    }

    private static void ImmaculateLifecycle()
    {
        using (var f = ImmaculateFixture(false))
        {
            for (var i = 0; i < 5; ++i) f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x29E5, f.Center));
            f.Frame(0);
            f.Change(1, a => a with { InCombat = true }); f.Frame(1);
            ImmaculateBaitState(f);
            Check(f.Native.ImmaculateFireCount == 2, "Cold Created callbacks count five grounds without inventing icons");
            f.Actors.RemoveAll(a => a.Id == 2); f.Frame(2);
            Check(f.Native.Completed, "Empty Andreia list ends phase");
        }
        using (var f = ImmaculateFixture())
        {
            f.Actors.RemoveAll(a => a.Id == 2);
            f.Frame(0);
            Check(f.Native.Completed, "Initial empty All is true");
        }
    }

    private static void ImmaculatePriority()
    {
        using var f = ImmaculateFixture();
        f.Actors.Add(Cll1Fixture.Actor(50, 0x29E3, f.Center) with { SubKind = 2 });
        f.Frame(0);
        ImmaculateIcon(f, 1, 50, 101);
        var component = (GenericBaitAway)f.Source!.Components.Single(c => c.GetType().Name == "SanctifiedFireII");
        var target = f.Session.World.Actors.Find(101)!;
        uint color = 0;
        Check(component.CalcPriority(0, f.Viewer, 1, target, ref color) == BossComponent.PlayerPriority.Interesting
            && f.Native.QuestControlPriorityPlayers(f.NativeViewer).Any(p => p.Actor.Actor.Id == 101 && !p.Danger),
            "Pet source icon retains source interesting target marker");
        f.Change(20, a => a with { TargetId = 101 }); f.Frame(2);
        var method = f.Source.GetType().GetMethod("CalculateModuleAIHints", BindingFlags.Instance | BindingFlags.NonPublic)!;
        foreach (var viewerId in new ulong[] { 100, 101 })
        {
            var viewer = f.Session.World.Actors.Find(viewerId)!;
            var enemy = f.Session.World.Actors.Find(20)!;
            var ai = new AIHints();
            ai.PotentialTargets.Add(new(enemy, 0, false));
            method.Invoke(f.Source, [f.Source.Raid.FindSlot(viewerId), viewer, default(PartyRolesConfig.Assignment), ai]);
            Check(ai.PotentialTargets[0].Priority == f.Native.ImmaculateTargetPriority(f.Native.Actors[viewerId], f.Native.Actors[20].Actor),
                "Immaculate priority follows current viewpoint " + viewerId);
        }
    }
}
