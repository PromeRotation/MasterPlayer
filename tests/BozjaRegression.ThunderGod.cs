using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

internal static partial class BozjaRegression
{
    private static void RunThunderGod(Action<string, Action> run)
    {
        run("ThunderGod source one WIP component client real two contour arena explicit center and clamp", ThunderGodManifest);
        run("ThunderGod source two stages ordinary Finish not Effect no TTL and raw clocks", ThunderGodStages);
        run("ThunderGod source duplicate first axis matching unmatched counter negative order and Update cache", ThunderGodMatching);
        run("ThunderGod source cold second stage Pet and Ability never invent sequence", ThunderGodCold);
        run("ThunderGod source lazy Knight drawing original list Created Destroyed order and exact clamp", ThunderGodEnemies);
        run("ThunderGod source default HP0 Director distance Clear releases lazy lists", ThunderGodLifecycle);
    }

    private static CastrumFixture ThunderGodFixture(bool combat = true) => new(combat: combat, alliance: ThunderGodCatalog.Definition);

    private static void ThunderGodManifest()
    {
        using var f = ThunderGodFixture(); f.Frame(0);
        Check(f.Source!.Components.Count() == 1 && f.Source.Components.Single() is ConcentricAOEs
            && f.Native.ActiveRules.Single().Component == "HallowedBolt", "ThunderGod one actual WIP component only");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(7899)?.Singular.ToString() == f.Native.Definition.Name
            && Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(636)?.TerritoryType.RowId == 826, "ThunderGod true client metadata");
        foreach (var action in new uint[] { 14182, 14183 })
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(action) != null && new ActionID(ActionType.Spell, action).CastTimeExtra() == 0,
                "ThunderGod consumed client AID extra0");
        Check(f.Native.Center == new Vector3(-600, 0, -600) && ((ArenaBoundsCustom)f.Source.Arena.Bounds).Center.Z == -599.95f,
            "ThunderGod explicit module center differs from automatic Bounds center");
        Check(f.Native.Arena.GetContours().Count() == 2 && !f.Native.Arena.Contains(f.Center, 0), "ThunderGod actual arena central hole");
        for (var x = -637f; x < -563; x += .371f)
            for (var z = -637f; z < -563; z += .337f)
                Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0), "ThunderGod true polygon source bounds");
        for (var i = 0; i < 1000; ++i)
        {
            var point = new Vector3(-645 + i * .0917f, 0, -641 + i * .113f);
            var expected = f.Source.Arena.InBounds(new(point.X, point.Z)) ? point
                : f.Source.Arena.ClampToBounds(new(point.X, point.Z)).ToVec3();
            var actual = ((AllianceArenaGeometry)f.Native.Arena).MarkerPoint(point);
            Check(expected == actual, $"ThunderGod exact original Actor bounds/clamp point={point} expected={expected} actual={actual}");
        }
    }

    private static void ThunderGodStages()
    {
        using var f = ThunderGodFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(14182, 1), Rotation = 1.7f }); f.Frame(1);
        Check(f.Native.Visible().Single().Cast.Shape is MasterPlayer.Spatial.SafeZone.CircleTemplate { Radius: 15 }
            && f.Native.Visible().Single().Cast.Rotation == 0, "ThunderGod first circle default zero rotation");
        var firstClock = f.Native.Visible().Single().Cast.Activation;
        f.Effect(2, 14182); f.Frame(1000);
        Check(f.Native.NumEarthCasts == 0 && f.Native.Visible().Single().Cast.Activation == firstClock, "ThunderGod Effect TTL do not advance");
        f.Change(20, a => a with { Cast = null }); f.Frame(1001);
        Check(f.Native.Visible().Single().Cast.Shape is MasterPlayer.Spatial.SafeZone.DonutTemplate { InnerRadius: 15, OuterRadius: 30 }
            && f.Native.Visible().Single().Cast.Activation == f.Native.Now.AddSeconds(2d)
            && f.Native.NumEarthCasts == 1, "ThunderGod ordinary Finish advances with current clock plus2");
        f.Change(20, a => a with { Cast = f.Spell(14183, 1002) }); f.Frame(1002);
        Check(f.Native.Visible().Count() == 1, "ThunderGod second stage Start never appends");
        f.Change(20, a => a with { Cast = null }); f.Frame(1003);
        Check(!f.Native.Visible().Any() && f.Native.NumEarthCasts == 2, "ThunderGod second Finish deletes at stage1");
    }

    private static void ThunderGodMatching()
    {
        using var f = ThunderGodFixture(); f.Frame(0);
        var source = f.Source!.Components.OfType<ConcentricAOEs>().Single();
        void Finish(uint action, Vector3? point = null)
        {
            var location = point ?? f.Center;
            source.OnCastFinished(f.Session.World.Actors.Find(20)!, new ActorCastInfo
            {
                Action = new(ActionType.Spell, action), Location = location, Rotation = new(2.3f),
            });
            f.Native.Finish(f.Native.Actors[20], f.Spell(action) with { Location = location, Rotation = 2.3f });
            Check(source.NumCasts == f.Native.NumEarthCasts, "ThunderGod exact event counter before Update");
        }
        void Publish()
        {
            source.Update(); f.Native.Update(f.Native.Now); f.Compare();
        }
        Finish(14183); Check(source.NumCasts == 0, "ThunderGod module outer empty guard");
        f.Change(20, a => a with { Cast = f.Spell(14182, 1) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(14182, 1) }); f.Frame(1);
        Finish(999); Check(source.NumCasts == 0, "ThunderGod negative order no count");
        Finish(14183); Check(source.NumCasts == 1 && source.Sequences.All(s => s.NumCastsDone == 0), "ThunderGod unmatched stage increments version");
        Finish(14182, f.Center with { X = MathF.BitIncrement(f.Center.X + 1) });
        Check(source.NumCasts == 2 && source.Sequences.All(s => s.NumCastsDone == 0), "ThunderGod just outside axis1 no match increments version");
        Finish(14182, f.Center + new Vector3(1, 0, 1));
        Check(source.Sequences.Select(s => s.NumCastsDone).SequenceEqual(new[] { 1, 0 })
            && f.Native.Visible().All(a => a.Cast.Shape is MasterPlayer.Spatial.SafeZone.CircleTemplate),
            "ThunderGod diagonal axis1 matches first while published cache remains before Update");
        Publish();
        Check(f.Native.Visible().First().Cast.Shape is MasterPlayer.Spatial.SafeZone.DonutTemplate
            && f.Native.Visible().Last().Cast.Shape is MasterPlayer.Spatial.SafeZone.CircleTemplate,
            "ThunderGod same Count changed NumCasts rebuilds ordered stages");
        Finish(14182); Publish();
        Check(source.Sequences.All(s => s.NumCastsDone == 1), "ThunderGod next first stage matches remaining duplicate");
        Finish(14183); Publish(); Check(f.Native.Visible().Count() == 1, "ThunderGod first second-stage Finish consumes one");
        Finish(14183); Publish(); Check(!f.Native.Visible().Any(), "ThunderGod second second-stage Finish consumes final");
        var count = source.NumCasts;
        Finish(14182); Publish(); Check(source.NumCasts == count, "ThunderGod empty after consume ignores Finish");
    }

    private static void ThunderGodCold()
    {
        using var f = ThunderGodFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(14183, 0) });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center) with { Kind = 2, SubKind = 2, Cast = f.Spell(14182, 0) });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x233C, f.Center) with { Cast = f.Spell(14182, 0) with { IsSpell = false } }); f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(!f.Native.Visible().Any(), "ThunderGod cold second stage Pet Ability no invented first");
        f.Change(20, a => a with { Cast = null }); f.Frame(2);
        Check(f.Native.NumEarthCasts == 0, "ThunderGod empty ordinary second Finish no counter");
        f.Change(20, a => a with { Cast = f.Spell(14182, 3) }); f.Frame(3);
        Check(f.Native.Visible().Count() == 1, "ThunderGod hot actual first Start appends");
    }

    private static void ThunderGodEnemies()
    {
        using var f = ThunderGodFixture(false); f.Frame(0);
        void CompareEnemies()
        {
            var source = new[] { f.Source!.PrimaryActor }.Concat(f.Source.Enemies(0x25D8))
                .Where(a => !a.IsDestroyed && !a.IsDead && a.IsTargetable).ToArray();
            var actual = f.Native.ThunderGodDrawEnemies().ToArray();
            Check(source.Select(a => a.InstanceID).SequenceEqual(actual.Select(a => a.Actor.Id)), "ThunderGod lazy original enemies exact order");
            foreach (var actor in actual)
            {
                var point = actor.Actor.Position;
                var expected = f.Source.Arena.InBounds(new(point.X, point.Z)) ? point
                    : f.Source.Arena.ClampToBounds(new(point.X, point.Z)).ToVec3();
                Check(expected == ((AllianceArenaGeometry)f.Native.Arena).MarkerPoint(point), "ThunderGod enemy original Actor bounds/clamp");
            }
        }
        CompareEnemies();
        f.Actors.Add(Cll1Fixture.Actor(50, 0x25D8, f.Center + new Vector3(.137f, 0, .193f)) with { Kind = 7, SubKind = 0 });
        f.Actors.Add(Cll1Fixture.Actor(51, 0x25D8, f.Center + Vector3.UnitX * 25)); f.Frame(1); CompareEnemies();
        f.Actors.RemoveAll(a => a.Id == 50); f.Frame(2);
        f.Actors.Add(Cll1Fixture.Actor(52, 0x25D8, f.Center + Vector3.UnitX * 26)); f.Frame(3); CompareEnemies();
        Check(f.Native.ThunderGodDrawEnemies().Select(a => a.Actor.Id).SequenceEqual(new ulong[] { 1, 51, 52 }), "ThunderGod Created order independent dictionary reuse");
        f.Change(51, a => a with { Dead = true }); f.Change(52, a => a with { Targetable = false }); f.Frame(4); CompareEnemies();
        Check(f.Native.ThunderGodDrawEnemies().Count() == 1, "ThunderGod draw filter Dead Untargetable only at output");
    }

    private static void ThunderGodLifecycle()
    {
        void Released(BozjaEncounter model)
        {
            foreach (var name in new[] { "ridoranaEnemies", "earthSequences", "earthPublished" })
            {
                var collection = (System.Collections.ICollection)typeof(BozjaEncounter).GetField(name,
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(model)!;
                Check(collection.Count == 0, "ThunderGod releases private references " + name);
            }
        }
        using var f = ThunderGodFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(14182, .1) }); f.Frame(.1);
        _ = f.Native.ThunderGodDrawEnemies().ToArray();
        f.Change(1, a => a with { Hp = 0 }); f.Frame(1);
        Check(f.Native.Completed && !f.Native.Active && !f.Native.ThunderGodDrawEnemies().Any(), "ThunderGod HP0 completion");
        Released(f.Native);
        using var wipe = ThunderGodFixture(); wipe.Frame(0);
        wipe.Change(20, a => a with { Cast = wipe.Spell(14182, .1) }); wipe.Frame(.1);
        _ = wipe.Native.ThunderGodDrawEnemies().ToArray();
        wipe.Frame(1, packet: new MasterPlayer.MechanicRuntime.MechanicEventDirectorUpdate(0, 0x40000005, 0, 0, 0, 0),
            native: () => wipe.Region.Director(0x40000005));
        Check(!wipe.Native.Active && !wipe.Native.Visible().Any(), "ThunderGod Director clears");
        Released(wipe.Native);
        using var far = ThunderGodFixture(false); far.Frame(0);
        _ = far.Native.ThunderGodDrawEnemies().ToArray();
        far.Change(100, a => a with { Position = far.Center + Vector3.UnitX * 600 }); far.Frame(1);
        Check(far.Native.Primary == null && !far.Native.HasThunderGodDrawing, "ThunderGod precombat distance unload");
        Released(far.Native);
        far.Change(100, a => a with { Position = far.Center }); far.Frame(2);
        Check(far.Native.HasThunderGodDrawing, "ThunderGod fresh return");
        far.Region.Clear(); Check(!far.Native.ThunderGodDrawEnemies().Any(), "ThunderGod explicit Clear");
        Released(far.Native);
    }
}
