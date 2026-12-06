using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Dungeons;

internal static partial class BozjaRegression
{
    private static void RunRhalgrDestroyerPrimitives(Action<string, Action> run)
    {
        run("Rhalgr Destroyer source Hand last Start any matching Finish replaces single shared list and increments", RhalgrDestroyerHandEvents);
        run("Rhalgr Destroyer source Shards east west append repeated casts quantization first spatial Effect and independent count", RhalgrDestroyerShardsEvents);
        run("Rhalgr Destroyer source Shards point one boundary world adjacent float Effect first deletion", RhalgrDestroyerShardUlp);
        run("Rhalgr Destroyer source Shock Created snapshot ordinary Finish ID first Effect count exactly7 and Destroy reset", RhalgrDestroyerShockEvents);
        run("Rhalgr Destroyer source resolved hand arena Contains world ULP and exact safe wall radial movement", RhalgrDestroyerArenaAndMovement);
        run("Rhalgr Destroyer source Beacon dynamic dead untargetable orb channels raw SDF persistent MaxValue", RhalgrDestroyerBeaconNavigation);
        run("Rhalgr Destroyer source Beacon finite degenerate channel ignores NaN child and underflow has no movement", RhalgrDestroyerDegenerateBeacon);
    }

    private static (BossModule Module, GenericAOEs Component) RhalgrDestroyerSource(CastrumFixture f, string component)
    {
        var moduleType = typeof(BossModule).Assembly.GetType("BossMod.Endwalker.Alliance.A12Rhalgr.A12Rhalgr", true)!;
        var module = (BossModule)Activator.CreateInstance(moduleType, [f.Session.World, f.Session.World.Actors.Find(1)!])!;
        var type = moduleType.Assembly.GetType(moduleType.Namespace + "." + component, true)!;
        return (module, (GenericAOEs)Activator.CreateInstance(type, BYREGOT_FLAGS, null, [module], null)!);
    }

    private static void RhalgrDestroyerHandEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = RhalgrDestroyerSource(f, "HandOfTheDestroyer");
        using (module)
        {
            var native = new RhalgrDestroyerHand();
            foreach (var action in new uint[] { 28847, 28848, 999, 28847 })
            {
                f.Change(20, a => a with { Cast = f.Spell(action, 1, point: new(-20.031f, 0, 250.731f)) with { Rotation = -.731f } });
                f.Frame(1, compare: false);
                var actor = f.Session.World.Actors.Find(20)!;
                source.OnCastStarted(actor, actor.CastInfo!);
                native.Start(action, actor.CastInfo!.LocXZ.ToVec3(), actor.CastInfo.Rotation.Rad, module.CastFinishAt(actor.CastInfo));
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            }
            var first = f.Session.World.Actors.Find(1)!;
            var cast = f.Session.World.Actors.Find(20)!.CastInfo!;
            source.OnCastFinished(first, cast); native.Finish(cast.Action.ID);
            Check(source.NumCasts == 1 && native.NumCasts == 1 && native.Aoes.Count == 0,
                "Rhalgr Hand different source Finish consumes shared warning");
            source.OnCastFinished(first, cast); native.Finish(cast.Action.ID);
            Check(source.NumCasts == native.NumCasts && native.NumCasts == 2, "Rhalgr Hand unmatched repeated Finish still counts");
        }
    }

    private static void RhalgrDestroyerShardsEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = RhalgrDestroyerSource(f, "BrokenShards");
        using (module)
        {
            var native = new RhalgrDestroyerShards();
            foreach (var action in new uint[] { 29147, 29152, 29147 })
            {
                f.Change(20, a => a with { Cast = f.Spell(action) }); f.Frame(0, compare: false);
                var actor = f.Session.World.Actors.Find(20)!;
                source.OnCastStarted(actor, actor.CastInfo!); native.Start(action, module.CastFinishAt(actor.CastInfo!));
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            }
            Check(native.Aoes.Count == 27, "Rhalgr Shards repeated visual casts append without dedup");
            foreach (var point in new[] { new Vector3(100, 0, 100), native.Aoes[0].Origin, native.Aoes[9].Origin,
                native.Aoes[0].Origin + new Vector3(.099f, 0, .099f) })
            {
                f.Change(20, a => a with { Position = point }); f.Frame(0, compare: false);
                var actor = f.Session.World.Actors.Find(20)!;
                source.OnEventCast(actor, new(new(ActionType.Spell, 29149), 0, 0, 0, default, 0, 0, default));
                native.Effect(29149, actor.Position.ToVec3());
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
                Check(source.NumCasts == native.NumCasts, "Rhalgr Shards unmatched actual Effect still counts");
            }
        }
    }

    private static void RhalgrDestroyerShockEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = RhalgrDestroyerSource(f, "RhalgrBeaconShock");
        using (module)
        {
            var native = new RhalgrDestroyerShock();
            void Compare()
            {
                CompareFalseIdolVisible(source, native.Entries.Select(e => e.Aoe).ToArray(), f.Viewer);
                Check(source.NumCasts == native.NumCasts, "Rhalgr Shock real watched Effect count");
            }
            f.Actors.Add(Cll1Fixture.Actor(70, 0x38D9, new(-20.031f, 0, 290.731f))); f.Frame(1, compare: false);
            var orb = f.Session.World.Actors.Find(70)!;
            void Created()
            {
                source.OnActorCreated(orb); native.Created(70, 0x38D9, orb.Position.ToVec3(), f.Session.World.CurrentTime); Compare();
            }
            Created(); Created();
            f.Change(70, a => a with { Position = a.Position + Vector3.UnitX * 9, Cast = f.Spell(28851, 1) });
            f.Frame(2, compare: false);
            Compare();
            Check(native.Entries.Count == 2 && native.Entries[0].Aoe.Origin != orb.Position.ToVec3(),
                "Rhalgr Shock keeps Created snapshot after movement");
            source.OnCastFinished(orb, orb.CastInfo!); native.Finish(70, 28851); Compare();
            Check(native.Entries.Count == 1 && native.NumCasts == 0, "Rhalgr Shock ordinary Finish consumes first same-ID only");
            for (var i = 0; i < 7; ++i)
            {
                source.OnEventCast(orb, new(new(ActionType.Spell, 28851), 0, 0, 0, default, 0, 0, default));
                native.Effect(28851); Compare();
            }
            Created(); Check(native.Entries.Count == 1, "Rhalgr Shock exactly seven blocks Created");
            source.OnEventCast(orb, new(new(ActionType.Spell, 28851), 0, 0, 0, default, 0, 0, default));
            native.Effect(28851); Created();
            Check(native.Entries.Count == 2, "Rhalgr Shock eight reopens Created per inequality source");
            source.OnActorDestroyed(orb); native.Destroyed(0x38D9); Compare();
            Check(native.NumCasts == 0 && native.Entries.Count == 2, "Rhalgr Shock Destroy resets count without deleting warnings");
        }
    }

    private static void RhalgrDestroyerShardUlp()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, _) = RhalgrDestroyerSource(f, "BrokenShards");
        using (module)
        {
            var actor = f.Session.World.Actors.Find(20)!;
            foreach (var action in new uint[] { 29147, 29152 })
                foreach (var sign in new[] { -1f, 1f })
                    foreach (var axis in new[] { 0, 1 })
                        foreach (var adjacent in new[] { -1, 0, 1 })
                        {
                            var source = (GenericAOEs)CreateComponent(module);
                            var native = new RhalgrDestroyerShards();
                            var cast = new ActorCastInfo { Action = new(ActionType.Spell, action) };
                            source.OnCastStarted(actor, cast); native.Start(action, module.CastFinishAt(cast));
                            var point = native.Aoes[0].Origin;
                            var boundary = (axis == 0 ? point.X : point.Z) + sign * .1f;
                            var value = adjacent < 0 ? MathF.BitDecrement(boundary)
                                : adjacent > 0 ? MathF.BitIncrement(boundary) : boundary;
                            var current = axis == 0 ? point with { X = value } : point with { Z = value };
                            actor.PosRot = new(current, 0);
                            source.OnEventCast(actor, new(new(ActionType.Spell, 29149), 0, 0, 0, default, 0, 0, default));
                            native.Effect(29149, current);
                            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
                            Check(source.NumCasts == native.NumCasts && native.NumCasts == 1, "Rhalgr Shards boundary Effect always counts");
                        }
        }

        static BossComponent CreateComponent(BossModule module)
            => (BossComponent)Activator.CreateInstance(module.GetType().Assembly.GetType(module.GetType().Namespace + ".BrokenShards", true)!,
                BYREGOT_FLAGS, null, [module], null)!;
    }

    private static void RhalgrDestroyerArenaAndMovement()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, _) = RhalgrDestroyerSource(f, "RhalgrBeaconShock");
        using (module)
        {
            var nativeArena = (AllianceArenaGeometry)RhalgrDestroyerArena.Normal(0);
            Check(module.Arena.Center.ToVec3() == nativeArena.Position, "Rhalgr resolved automatic center");
            foreach (var contour in nativeArena.GetContours())
                foreach (var p in contour)
                    foreach (var x in new[] { MathF.BitDecrement(p.X), p.X, MathF.BitIncrement(p.X) })
                        foreach (var z in new[] { MathF.BitDecrement(p.Z), p.Z, MathF.BitIncrement(p.Z) })
                            Check(module.Arena.InBounds(new(x, z)) == nativeArena.Contains(new(x, 0, z), 0),
                                $"Rhalgr exact world vertex ULP {x:R},{z:R}");
            var type = module.GetType().Assembly.GetType(module.GetType().Namespace + ".RhalgrBeaconKnockback", true)!;
            var source = (GenericKnockback)Activator.CreateInstance(type, BYREGOT_FLAGS, null, [module], null)!;
            foreach (var origin in new[] { new Vector3(-1, 0, 268.5f), new Vector3(-40, 0, 268) })
            {
                var cast = new ActorCastInfo { Action = new(ActionType.Spell, 28856), Location = origin };
                source.OnCastStarted(f.Viewer, cast);
                var native = new RhalgrDestroyerBeacon(origin, module.CastFinishAt(cast));
                foreach (var radius in new[] { .1f, .5f, 2f })
                    for (var x = -52f; x <= 9; x += 1.97f)
                        for (var z = 236f; z < 306; z += 2.13f)
                        {
                            var p = new Vector3(x, 0, z);
                            Check(module.Arena.InBounds(new(x, z)) == nativeArena.Contains(p, 0), "Rhalgr palm and finger gaps");
                            f.Viewer.PosRot = new(p, 0); f.Viewer.HitboxRadius = radius;
                            var expected = source.CalculateMovements(0, f.Viewer);
                            var actual = native.Landing(p, radius, nativeArena.Raycast);
                            Check(expected.Count == (actual == null ? 0 : 1)
                                && (actual == null || expected[0].to.ToVec3() == actual),
                                $"Rhalgr exact radial wall landing {p} R{radius}: source {expected.FirstOrDefault().to} native {actual}");
                        }
                f.Viewer.PosRot = new(origin, 0);
                Check(source.CalculateMovements(0, f.Viewer).Count == 0
                    && native.Landing(origin, .5f, nativeArena.Raycast) == null, "Rhalgr zero radial origin");
            }
        }
    }

    private static void RhalgrDestroyerBeaconNavigation()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, _) = RhalgrDestroyerSource(f, "RhalgrBeaconShock");
        using (module)
        {
            var type = module.GetType().Assembly.GetType(module.GetType().Namespace + ".RhalgrBeaconKnockback", true)!;
            var source = (GenericKnockback)Activator.CreateInstance(type, BYREGOT_FLAGS, null, [module], null)!;
            var clock = 0d;
            foreach (var zOrigin in new[] { 268.5f, MathF.BitDecrement(268.5f), MathF.BitIncrement(268.5f), 268f })
            {
                var origin = new Vector3(-1, 0, zOrigin);
                var cast = new ActorCastInfo { Action = new(ActionType.Spell, 28856), Location = origin };
                source.OnCastStarted(f.Viewer, cast);
                var native = new RhalgrDestroyerBeacon(origin, module.CastFinishAt(cast));
                void Compare(int ends)
                {
                    var hints = new AIHints(); source.AddAIHints(0, f.Viewer, default, hints);
                    var template = native.Navigation(module.Enemies(0x38D9).Select(a => a.Position.ToVec3()).ToArray());
                    Check(template.Ends.Length == ends && hints.ForbiddenZones.Count == 1
                        && hints.ForbiddenZones[0].Item2 == DateTime.MaxValue, "Rhalgr channel list and permanent AI clock");
                    var sdf = hints.ForbiddenZones[0].Item1;
                    var geometry = template.Resolve(module.Arena.Center.ToVec3(), 0, null);
                    Check(geometry.GetContours().Count > 0, "Rhalgr exact complement contours published");
                    for (var x = -54f; x < 10; x += .713f)
                        for (var z = 235f; z < 307; z += .731f)
                        {
                            var expected = sdf.Distance(new(x, z));
                            Check(expected == template.Distance(x, z) && sdf.Contains(new(x, z)) == geometry.Contains(new(x, 0, z), 0),
                                $"Rhalgr raw inverted channels {x:R},{z:R}: {expected:R}/{template.Distance(x, z):R}");
                        }
                    foreach (var end in template.Ends)
                    {
                        var middle = (origin + end) * .5f;
                        Check(!geometry.Contains(middle, 0) && !geometry.IntersectsSegment(middle, middle + new Vector3(.001f, 0, 0), 0),
                            "Rhalgr narrow safe path survives geometry conversion");
                    }
                }
                Compare(2); // prime lazy source enemy list before Created
                var first = zOrigin == 268.5f ? new Vector3(6.3f, 0, 295.7f) : new Vector3(-27, 0, 305.7f);
                f.Actors.Add(Cll1Fixture.Actor(70, 0x38D9, (origin + first) * .5f) with { Dead = true, Targetable = false });
                f.Frame(++clock, compare: false); Compare(1);
                Check(native.Navigation(module.Enemies(0x38D9).Select(a => a.Position.ToVec3()).ToArray()).Ends[0] != first,
                    "Rhalgr dead untargetable orb blocks first channel without Shock cast");
                f.Change(70, a => a with { Position = new(100, 0, 100) }); f.Frame(++clock, compare: false); Compare(1);
                Check(native.Navigation(module.Enemies(0x38D9).Select(a => a.Position.ToVec3()).ToArray()).Ends[0] == first,
                    "Rhalgr current orb movement immediately selects first channel");
                source.OnCastFinished(f.Viewer, cast); Compare(1);
                source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 28856), 0, 0, 0, default, 0, 0, default)); Compare(1);
                f.Actors.RemoveAll(a => a.Id == 70); f.Frame(++clock, compare: false); Compare(2);
            }
        }
    }

    private static void RhalgrDestroyerDegenerateBeacon()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, _) = RhalgrDestroyerSource(f, "RhalgrBeaconShock");
        using (module)
        {
            var type = module.GetType().Assembly.GetType(module.GetType().Namespace + ".RhalgrBeaconKnockback", true)!;
            var source = (GenericKnockback)Activator.CreateInstance(type, BYREGOT_FLAGS, null, [module], null)!;
            var origin = new Vector3(-27, 0, 305.7f);
            source.OnCastStarted(f.Viewer, new ActorCastInfo { Action = new(ActionType.Spell, 28856), Location = origin });
            var template = new RhalgrDestroyerBeacon(origin, START).Navigation([]);
            var ai = new AIHints(); source.AddAIHints(0, f.Viewer, default, ai);
            var sdf = ai.ForbiddenZones.Single().Item1;
            var geometry = template.Resolve(module.Arena.Center.ToVec3(), 0, null);
            Check(geometry.GetContours().Count > 0, "Rhalgr degenerate contour excludes NaN path only");
            foreach (var p in new[] { origin, new Vector3(-30, 0, 300), new Vector3(-35, 0, 302), new Vector3(-10, 0, 270) })
                Check(sdf.Distance(new(p.X, p.Z)) == template.Distance(p.X, p.Z)
                    && sdf.Contains(new(p.X, p.Z)) == geometry.Contains(p, 0),
                    "Rhalgr SDIntersection ignores degenerate first child without discarding second");
            origin = new(0, 0, 268.5f);
            var tiny = new Vector3(float.Epsilon, 0, origin.Z);
            source.OnCastStarted(f.Viewer, new ActorCastInfo { Action = new(ActionType.Spell, 28856), Location = origin });
            f.Viewer.PosRot = new(tiny, 0);
            Check(source.CalculateMovements(0, f.Viewer).Count == 0
                && new RhalgrDestroyerBeacon(origin, START).Landing(tiny, .5f, (_, _) => 1) == null,
                "Rhalgr finite nonzero underflow direction matches source zero normalized vector");
        }
    }
}
