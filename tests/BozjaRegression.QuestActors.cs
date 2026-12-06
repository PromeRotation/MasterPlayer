using System.Collections;
using System.Numerics;
using System.Reflection;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunQuestActors(Action<string, Action> run)
    {
        foreach (var definition in QuestActorCatalog.Definitions)
        {
            run($"Quest actor cache source {definition.Key} standard hot cold locked geometry Finish",
                () => QuestActorStandard(definition));
        }
        run("Quest actor cache source Soroban duplicate tether original generations and independent shield", QuestSorobanCaches);
        run("Quest actor cache source Soroban cold cast before tether and no EState replay", QuestSorobanCold);
        run("Quest actor cache source Soroban hot new actor tether before cast existing actor reverse", QuestSorobanHot);
        run("Quest actor cache source Sophrosyne enemy classification and arena clamp", QuestSophrosyneMarkers);
    }

    private static CastrumFixture QuestActorFixture(BozjaDefinition definition, bool combat = true)
        => new(combat, alliance: definition) { ContentFinderOverride = definition.Key == "Soroban" ? (ushort)551 : (ushort)679 };

    private static void QuestActorStandard(BozjaDefinition definition)
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = QuestActorFixture(definition, !cold);
            f.Change(20, a => a with { Cast = f.Spell(definition.Rules[0].Actions[0], 0, point: f.Center + new Vector3(7, 0, 9)) });
            f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Source != null && f.Native.Active, "Quest actor actual source and active native");
            f.Change(20, a => a with { Position = f.Center + new Vector3(-3, 0, 2), Rotation = 1.1f });
            f.Frame(.2);
            f.Change(20, a => a with { Cast = null }); f.Frame(.3);
            var at = 1d;
            foreach (var rule in definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Spread))
            {
                f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], at) }); f.Frame(at);
                f.Frame(at + 20);
                f.Effect(at + 20.1, rule.Actions[0]);
                f.Change(20, a => a with { Cast = null }); f.Frame(at + 20.2);
                at += 21;
            }
            f.Change(1, a => a with { Hp = 0 }); f.Frame(at);
            Check(f.Native.Completed, "Quest default HP zero phase completion");
        }
    }

    private static void QuestSorobanState(CastrumFixture f)
    {
        object? Field(object component, string field)
            => component.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(component);
        var component = f.Source!.Components.Single(c => c.GetType().Name == "ExplosiveTataru");
        var balls = ((IEnumerable)Field(component, "Balls")!).Cast<Actor>().ToArray();
        Check(balls.Select(a => (a.InstanceID, a.Position.ToVec3(), a.IsDestroyed, a.IsDead))
            .SequenceEqual(f.Native.SorobanBalls.Select(a => (a.Actor.Id, a.Actor.Position with { Y = 0 }, a.Destroyed, a.Actor.Dead))),
            "Soroban original ordered duplicate Balls and generations");
        void Cached(Actor? expected, BozjaActor? actual)
        {
            Check((expected == null) == (actual == null), "Soroban cached actor presence");
            if (expected != null && actual != null)
                Check(expected.InstanceID == actual.Actor.Id && expected.Position.ToVec3() == actual.Actor.Position with { Y = 0 }
                    && expected.IsDestroyed == actual.Destroyed && expected.IsDead == actual.Actor.Dead,
                    "Soroban cached original actor position destruction");
        }
        Cached((Actor?)Field(component, "Tataru"), f.Native.SorobanTataru);
        Cached((Actor?)Field(f.Source.Components.Single(c => c.GetType().Name == "ShieldHint"), "Shield"), f.Native.SorobanShield);
    }

    private static void QuestSorobanCaches()
    {
        using var f = QuestActorFixture(QuestActorCatalog.Definitions[1]);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1EA9C7, f.Center));
        f.Frame(0);
        void Tether(double at, ulong target)
        {
            f.Frame(at, packet: new MechanicEventTether(20, 3, target),
                native: () => f.Region.Tether(20, 3, target));
            QuestSorobanState(f);
        }
        Tether(.1, 999);
        Check(f.Native.SorobanTataru == null, "Missing tether target retries later");
        Tether(.2, 100);
        Tether(.3, 101);
        Check(f.Native.SorobanBalls.Count == 3 && f.Native.SorobanTataru!.Actor.Id == 100, "Duplicate explicit tethers append and first nonnull target sticks");
        f.Change(100, a => a with { Position = f.Center });
        f.Frame(.4); QuestSorobanState(f);
        f.Frame(.5, packet: new MechanicEventEObjSetState(30, 2), native: () => f.Region.EState(30, 2));
        QuestSorobanState(f);
        f.Change(1, a => a with { Cast = f.Spell(11513, .6, .01f) with { IsSpell = false } });
        f.Frame(.6); QuestSorobanState(f);
        f.Change(30, a => a with { Position = f.Center + Vector3.UnitZ * 5, Dead = true });
        f.Frame(.7); QuestSorobanState(f);
        f.Frame(.8, packet: new MechanicEventEObjSetState(30, 1), native: () => f.Region.EState(30, 1));
        f.Change(1, a => a with { Cast = null }); f.Frame(.9); QuestSorobanState(f);
        f.Change(20, a => a with { Cast = f.Spell(11706, 1) }); f.Frame(1); QuestSorobanState(f);
        Check(f.Native.SorobanBalls.Count == 2, "SpiritBurst Start removes only first original reference");
        f.Effect(1.1, 11706); QuestSorobanState(f);
        f.Change(20, a => a with { Cast = null }); f.Frame(1.2); QuestSorobanState(f);
        f.Actors.RemoveAll(a => a.Id == 100 || a.Id == 30 || a.Id == 20);
        f.Frame(1.3, compare: false); QuestSorobanState(f);
        f.Actors.Add(Cll1Fixture.Actor(100, 0, f.Center + Vector3.UnitX * 12) with { Kind = 1, SubKind = 4 });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1EA9C7, f.Center + Vector3.UnitZ * 15));
        f.Actors.Add(Cll1Fixture.Actor(20, 0x233C, f.Center) with { Cast = f.Spell(11706, 1.4) });
        f.Frame(1.4); QuestSorobanState(f);
        Check(f.Native.SorobanBalls.Count == 2 && f.Native.SorobanTataru!.Destroyed && f.Native.SorobanShield!.Destroyed,
            "Replacement actors never replace original caches");
        f.Effect(1.5, 11513); QuestSorobanState(f);
        Check(f.Native.SorobanShield == null, "GreatFlood Effect independently clears shield");
    }

    private static void QuestSorobanCold()
    {
        using var f = QuestActorFixture(QuestActorCatalog.Definitions[1], false);
        f.Change(20, a => a with { Cast = f.Spell(11706), Tethers = [new(3, 100)] });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1EA9C7, f.Center) with { EventState = 2 });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
        QuestSorobanState(f);
        Check(f.Native.SorobanBalls.Count == 1 && f.Native.SorobanTataru != null && f.Native.SorobanShield == null,
            "Cold actor Start before Tether and no typed EState replay");
        f.Change(20, a => a with { Cast = null, Tethers = [] }); f.Frame(.2); QuestSorobanState(f);
        f.Change(20, a => a with { Cast = f.Spell(11706, .3) }); f.Frame(.3); QuestSorobanState(f);
        Check(f.Native.SorobanTataru == null, "Final original ball Start clears target");
    }

    private static void QuestSorobanHot()
    {
        using var f = QuestActorFixture(QuestActorCatalog.Definitions[1]);
        f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x23C2, f.Center) with
            { Cast = f.Spell(11706, .1), Tethers = [new(3, 100)] });
        f.Frame(.1); QuestSorobanState(f);
        Check(f.Native.SorobanBalls.Count == 0 && f.Native.SorobanTataru == null,
            "Hot new actor Tether before Start leaves no ball");
        f.Change(20, a => a with { Cast = f.Spell(11706, .2), Tethers = [new(3, 100)] });
        f.Frame(.2); QuestSorobanState(f);
        Check(f.Native.SorobanBalls.Count == 1 && f.Native.SorobanTataru != null,
            "Hot existing actor Start before Tether retains ball");
    }

    private static void QuestSophrosyneMarkers()
    {
        using var f = QuestActorFixture(QuestActorCatalog.Definitions[0]);
        f.Actors.Add(Cll1Fixture.Actor(30, 0xFFFF, f.Center) with { Kind = 3, Hostile = true });
        f.Actors.Add(Cll1Fixture.Actor(31, 0xFFFF, f.Center) with { IsEnemy = false, Hostile = false });
        f.Frame(0);
        var expected = f.Session.World.Actors.Where(a => !a.IsAlly).Select(a => a.InstanceID);
        Check(expected.SequenceEqual(f.Native.QuestControlDrawEnemies().Select(e => e.Actor.Actor.Id)), "Sophrosyne exact source IsAlly selection");
        foreach (var point in new[] { f.Center, f.Center + new Vector3(50, 0, 30), f.Center + Vector3.UnitX * 20 })
        {
            var source = f.Source!.Arena.Center + f.Source.Arena.Bounds.ClampToBounds(new(point.X - f.Center.X, point.Z - f.Center.Z));
            var actual = f.Native.QuestControlMarkerPoint(point);
            Check(Vector3.DistanceSquared(source.ToVec3(), actual) < 1e-9f, "Sophrosyne source marker clamp");
        }
    }
}
