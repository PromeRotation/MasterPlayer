using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using NophicaModule = BossMod.Endwalker.Alliance.A21Nophica.A21Nophica;
using static BossMod.BossComponent;

internal static partial class BozjaRegression
{
    private static void RunNophicaPrimitives(Action<string, Action> run)
    {
        run("Nophica source full timeline metadata conditions overdue and death", NophicaTimelineMetadata);
        run("Nophica source complete normal event chain component windows without overdue", NophicaNormalTimeline);
        run("Nophica source integrated cold Matrons full scan lazy lists retained across windows and first destroyed", NophicaIntegratedMatrons);
        run("Nophica source integrated Floral real slot59 cold statuses same ID retention current arena no AI", NophicaIntegratedFloral);
        run("Nophica source retirement releases Sowing caster Floral state and old flowers", NophicaRetirement);
        run("Nophica source integrated Heavens original target ID versus reference duplicate Start first Finish raw dead head damage", NophicaBaitIdentity);
        run("Nophica source integrated cold Pet statuses hot Pet suppression and Created actor type filter", NophicaColdActorTypes);
        foreach (var name in new[] { "SummerShade", "SpringFlowers", "ReapersGale", "Landwaker", "Furrow", "HeavensEarth" })
            run($"Nophica source integrated {name} hot cold raw clock ordinary Finish and Effect", () => NophicaStandardEvents(name));
        run("Nophica source Arena warning shrink restore retained and cold map", NophicaArenaEvents);
        run("Nophica source Matrons cold full world safe scan FIFO locked points empty count and hot missing safe", NophicaMatronsEvents);
        foreach (var rotation in new[] { 0f, .731f, -2.31f })
            run($"Nophica source Sowing actor rotation {rotation} raw XZ first match Finish not Effect cached clocks drain", () => NophicaSowingEvents(rotation));
        run("Nophica source Floral directions duplicate Gain first Lose Forced counter exact eight second horizon and ID retention", NophicaFloralEvents);
    }

    private static BossComponent NophicaComponent(BossModule module, string name)
        => (BossComponent)Activator.CreateInstance(typeof(NophicaModule).Assembly.GetType(typeof(NophicaModule).Namespace + "." + name, true)!,
            BYREGOT_FLAGS, null, [module], null)!;

    private static void NophicaArenaEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NophicaModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericAOEs)NophicaComponent(module, "ArenaBounds");
        var native = new NophicaArena(module.Center.ToVec3());
        foreach (var (index, state) in new (byte, uint)[] { (0x38, 0x02000200), (0x39, 0x02000200),
            (0x39, 0x00080004), (0x39, 0x01000001), (0x39, 0x00200010), (0x39, 0x02000200),
            (0x39, 0x00400004), (0x39, 0x00020001), (0x39, 0x00800010), (0x39, 0x00400004) })
        {
            source.OnMapEffect(index, state); native.Map(index, state, module.Center.ToVec3(), f.Session.World.CurrentTime);
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            for (var x = -35f; x <= 35; x += .731f)
                Check(module.Arena.InBounds(module.Center + new WDir(x, 0)) == native.Bounds.Contains(module.Center.ToVec3() + Vector3.UnitX * x, 0),
                    "Nophica source current boundary radius after map");
        }
        native.Map(0x39, 0x02000200, module.Center.ToVec3(), f.Session.World.CurrentTime);
        Check(native.Aoes.Single().Activation == f.Session.World.CurrentTime.AddSeconds(5.8d), "Nophica warning raw double clock");
        source = (GenericAOEs)NophicaComponent(module, "ArenaBounds"); native = new(module.Center.ToVec3());
        CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
    }

    private static void NophicaMatronsEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(300, 0x1EB843, new(7, 0, -239)));
        f.Actors.Add(Cll1Fixture.Actor(301, 0x1EB845, new(3.137f, 0, -235.731f)));
        f.Actors.Add(Cll1Fixture.Actor(302, 0x1EB846, new(-7.137f, 0, -247.731f)));
        f.Frame(1, compare: false);
        using var module = new NophicaModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericAOEs)NophicaComponent(module, "MatronsBreath");
        var blue = new List<BozjaActor> { new(f.Actors.Single(a => a.Id == 301)) };
        var gold = new List<BozjaActor> { new(f.Actors.Single(a => a.Id == 302)) };
        var native = new NophicaMatronsBreath(blue, gold);
        void Created(uint oid)
        {
            var actor = f.Session.World.Actors.Find(300)!;
            var old = actor.OID; actor.OID = oid;
            source.OnActorCreated(actor);
            native.Created(new(f.Actors.Single(a => a.Id == 300) with { Oid = oid }), f.Session.World.CurrentTime);
            actor.OID = old;
            CompareFalseIdolVisible(source, native.Visible.ToArray(), f.Viewer);
        }
        Created(0x1EB843);
        var locked = native.Flowers[0];
        f.Change(301, a => a with { Position = new(20, 0, -250), Dead = true, Targetable = false }); f.Frame(2, compare: false);
        blue[0].Actor = f.Actors.Single(a => a.Id == 301);
        Created(0x1EB844); Created(0x1EB843); Created(0x1EB845);
        Check(native.Flowers.Count == 3 && native.Flowers[0] == locked && native.Flowers[2].Origin == blue[0].Actor.Position,
            "Nophica safe list retains original dead untargetable entry and flowers lock at creation");
        foreach (var action in new uint[] { 31777, 31776, 31777, 31776, 31775 })
        {
            source.OnEventCast(f.Viewer, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
            native.Effect(action); CompareFalseIdolVisible(source, native.Visible.ToArray(), f.Viewer);
            Check(source.NumCasts == native.NumCasts, "Nophica any matching color consumes first including empty queue");
        }
        using var empty = new NophicaModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        empty.Enemies(0x1EB845).Clear();
        var hot = NophicaComponent(empty, "MatronsBreath");
        var hotNative = new NophicaMatronsBreath([], []);
        var flower = f.Session.World.Actors.Find(300)!;
        bool sourceFailed = false, nativeFailed = false;
        try { hot.OnActorCreated(flower); } catch (ArgumentOutOfRangeException) { sourceFailed = true; }
        try { hotNative.Created(new(f.Actors.Single(a => a.Id == 300)), f.Session.World.CurrentTime); }
        catch (ArgumentOutOfRangeException) { nativeFailed = true; }
        Check(sourceFailed && nativeFailed, "Nophica hot flower missing real safe list fails visibly");
    }

    private static void NophicaSowingEvents(float rotation)
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NophicaModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (Exaflare)NophicaComponent(module, "SowingCircle");
        var native = new NophicaSowingCircle();
        var actor = f.Session.World.Actors.Find(20)!;
        var original = new BozjaActor(f.Actors.Single(a => a.Id == 20));
        var rule = new BozjaRule("SowingCircle", [31764, 31765], BozjaRuleKind.Exaflare, new CircleTemplate(5));
        long serial = 0;
        void Compare()
        {
            source.Update(); native.Update(f.Session.World.CurrentTime, ref serial);
            Check(source.NumCasts == native.NumCasts && source.Lines.Count == native.Lines.Count, "Nophica Sowing counters and lines");
            for (var i = 0; i < source.Lines.Count; ++i)
            {
                var e = source.Lines[i]; var a = native.Lines[i];
                Check(e.Next.ToVec3() == a.Cast.Origin && e.Advance.ToVec3() == a.Advance && e.NextExplosion == a.Cast.Activation
                    && e.ExplosionsLeft == a.Left && e.MaxShownExplosions == a.MaxShown && e.TimeToMove == a.Interval,
                    "Nophica Sowing first raw line difference " + i);
            }
            var expected = source.ActiveAOEs(0, f.Viewer).ToArray();
            Check(expected.Length == native.Aoes.Count, "Nophica Sowing future first then imminent list size");
            for (var i = 0; i < expected.Length; ++i)
            {
                var e = expected[i]; var a = native.Aoes[i];
                Check(e.Origin.ToVec3() == a.Cast.Origin && e.Rotation.Rad == a.Cast.Rotation && e.Activation == a.Cast.Activation
                    && e.Risky == a.Risky && e.Color == (a.Danger ? Colors.Danger : Colors.AOE),
                    $"Nophica Sowing first visible difference {i}: {e.Origin}/{e.Activation:O} vs {a.Cast.Origin}/{a.Cast.Activation:O}");
                Check(e.Shape is AOEShapeCircle ec && a.Cast.Shape is CircleTemplate ac && ec.Radius == ac.Radius, "Nophica Sowing radius");
            }
        }
        actor.PosRot = new(new Vector3(99, 0, 99), rotation);
        foreach (var action in new uint[] { 31765, 31764, 31764 })
        {
            var cast = NaldthalSpell(action, new(3.137f, 47, -237.731f), rotation + 1f);
            source.OnCastStarted(actor, cast);
            native.Start(new(++serial, rule, original, default, cast.Rotation.Rad, module.CastFinishAt(cast)),
                f.Spell(action, 0) with { Location = cast.Location, Rotation = cast.Rotation.Rad }, rotation, module.CastFinishAt(cast));
            Compare();
        }
        Check(native.Lines.Count == 2 && native.Lines.All(l => l.Cast.Rotation == 0), "Nophica Sowing only first Start and circle orientation zero");
        f.Frame(100, compare: false); Compare();
        source.OnEventCast(actor, new(new(ActionType.Spell, 31764), 0, 0, 0, default, 0, 0, default));
        Compare(); Check(native.NumCasts == 0, "Nophica Sowing Effects never advance or increment");
        void Finish(uint action, Vector3 location)
        {
            var cast = NaldthalSpell(action, location);
            source.OnCastFinished(f.Viewer, cast);
            native.Finish(f.Viewer.InstanceID, f.Spell(action, 0) with { Location = location }, f.Session.World.CurrentTime); Compare();
        }
        Finish(31765, native.Lines[0].Cast.Origin + new Vector3(1, 8, 1));
        Check(native.Lines[0].Left == 9 && native.Lines[1].Left == 10, "Nophica Sowing axis tolerance exact one cross caster consumes first only");
        Finish(31765, new(1000, 0, 1000));
        Check(native.Diagnostics.Count == 1, "Nophica Sowing unmatched Finish still counts and diagnoses");
        Finish(31765, native.Lines[1].Cast.Origin + new Vector3(1.001f, 0, 0));
        Check(native.Diagnostics.Count == 2 && native.Lines[1].Left == 10,
            "Nophica Sowing raw 1.001 cannot become matching 1 after publication quantization");
        var guard = 0;
        while (native.Lines.Count != 0 && ++guard < 30) Finish(31765, native.Lines[0].Cast.Origin);
        Check(guard == 19 && native.Aoes.Count == 0 && native.NumCasts == 22, "Nophica Sowing remaining nineteen explosions drain precisely at zero after one consumed and two misses");
    }

    private static void NophicaFloralEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NophicaModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericForcedMarch)NophicaComponent(module, "FloralHaze");
        var native = new NophicaFloralHaze();
        var player = f.Viewer;
        void Compare()
        {
            var expected = source.ForcedMovements(player);
            var actual = native.Movements(player.InstanceID, player.Position.ToVec3(), player.Rotation.Rad, f.Session.World.CurrentTime).ToArray();
            Check(source.NumActiveForcedMarches == native.NumActiveForcedMarches && expected.Count == actual.Length, "Nophica Floral counter and projection count");
            for (var i = 0; i < actual.Length; ++i)
                Check(expected[i].from.ToVec3() == actual[i].From && expected[i].to.ToVec3() == actual[i].To && expected[i].dir.Rad == actual[i].Direction,
                    $"Nophica Floral projection first difference {i}: {expected[i]} vs {actual[i]}");
            var hints = new TextHints(); source.AddHints(0, player, hints);
            var unsafeLast = actual.Length != 0 && actual[^1].From != actual[^1].To
                && !module.Arena.InBounds(new(actual[^1].To.X, actual[^1].To.Z));
            Check(hints.Count == (unsafeLast ? 1 : 0), "Nophica Floral only final endpoint warning");
            var ai = new AIHints(); source.AddAIHints(0, player, default, ai);
            Check(ai.ForbiddenZones.Count == 0 && ai.ForbiddenDirections.Count == 0, "Nophica Floral source never requests automatic movement or facing");
        }
        void Status(uint id, bool gain, double expiration)
        {
            var status = new ActorStatus(id, 999, START.AddSeconds(expiration), 0);
            if (gain) source.OnStatusGain(player, ref status); else source.OnStatusLose(player, ref status);
            native.Status(player.InstanceID, id, gain, status.ExpireAt); Compare();
        }
        player.PosRot = new(new Vector3(0, 0, -238), .731f);
        Status(3541, true, 8.0000001); Status(3539, true, 8); Status(3540, true, -5);
        Status(3538, true, 8); Status(3538, true, 4); Status(3538, true, 7);
        Status(3538, false, 0);
        Check(native.State[player.InstanceID].Pending.Count == 5, "Nophica Floral first matching direction Lose, no dedup or past pending expiry");
        Status(1257, true, 2); Status(3629, true, 3); Status(1257, false, 0); Status(3629, false, 0); Status(1257, false, 0);
        Check(native.NumActiveForcedMarches == -1, "Nophica shared forced end and raw counter can be negative");
        Status(3629, true, 3);
        f.Frame(1, compare: false); Compare();
        var priorId = player.InstanceID;
        f.Actors.RemoveAll(a => a.Id == priorId); f.Frame(2, compare: false);
        f.Actors.Add(Cll1Fixture.Actor(priorId, 0, new(25, 0, -238))); f.Frame(3, compare: false);
        player = f.Session.World.Actors.Find(priorId)!; Compare();
        Check(native.State.ContainsKey(priorId), "Nophica source state retained by ID across original Actor destruction");
        f.Frame(100, compare: false); Compare();
    }
}
