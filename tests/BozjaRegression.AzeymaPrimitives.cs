using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunAzeymaPrimitives(Action<string, Action> run)
    {
        run("Azeyma source SolarFlair Created snapshots closest unadjusted strict range reset mask and first Effect", AzeymaFlairEvents);
        run("Azeyma source SolarFlair 65 Created entries preserve unbounded list and bounded adjusted mask", AzeymaFlairHighIndex);
        run("Azeyma source RadiantRhythm ten entries four prefix sticky colours both patterns first queue and counters", AzeymaRhythmEvents);
        run("Azeyma source RadiantRhythm strict inner Check uses existing BozjaCast adapter separate planning edge", AzeymaRhythmInnerEdge);
        run("Azeyma source DancingFlame exact cardinal angles Map duplicates six threshold cast actor pose and clocks", AzeymaDancingEvents);
        run("Azeyma source RadiantFlourish ordinary Finish shared correction clock original pair queue and clear", AzeymaFlourishEvents);
        run("Azeyma source RadiantFlourish single Finish ninth teleport consumes newly appended second item", AzeymaFlourishSingle);
        run("Azeyma MP adaptation missing Flourish Finish history reports without fabricated circles", AzeymaFlourishMissingHistory);
        run("Azeyma source resolved normal triangle cutout arenas world ULP independent center warning raw distance Map", AzeymaArenaEvents);
    }

    private static (BossModule Module, GenericAOEs Component) AzeymaSource(CastrumFixture f, string component)
    {
        var moduleType = typeof(BossModule).Assembly.GetType("BossMod.Endwalker.Alliance.A13Azeyma.A13Azeyma", true)!;
        var module = (BossModule)Activator.CreateInstance(moduleType, [f.Session.World, f.Session.World.Actors.Find(1)!])!;
        var type = moduleType.Assembly.GetType(moduleType.Namespace + "." + component, true)!;
        return (module, (GenericAOEs)Activator.CreateInstance(type, BYREGOT_FLAGS, null, [module], null)!);
    }

    private static void AzeymaFlairEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = AzeymaSource(f, "SolarFlair");
        using (module)
        {
            var native = new AzeymaSolarFlair();
            var errors = new List<string>();
            var at = 0d;
            ulong createdId = 70;
            void Compare()
            {
                var points = (List<WPos>)source.GetType().GetField("_sunstorms", BYREGOT_FLAGS)!.GetValue(source)!;
                var adjusted = (BitMask)source.GetType().GetField("_adjusted", BYREGOT_FLAGS)!.GetValue(source)!;
                Check(points.Select(p => p.ToVec3()).SequenceEqual(native.Sunstorms)
                    && adjusted.Raw == native.Adjusted && source.NumCasts == native.NumCasts,
                    $"Azeyma raw SolarFlair state at={at:R} source={string.Join(';', points)} native={string.Join(';', native.Sunstorms)} "
                        + $"mask={adjusted.Raw}/{native.Adjusted} casts={source.NumCasts}/{native.NumCasts} oid={f.Viewer.OID:X}");
                CompareFalseIdolVisible(source, native.Visible(), f.Viewer);
            }
            void Created(uint oid, Vector3 point)
            {
                var id = createdId++;
                f.Actors.Add(Cll1Fixture.Actor(id, oid, point));
                f.Frame(at += .1, compare: false);
                var actor = f.Session.World.Actors.Find(id)!;
                Check(actor.OID == oid, "Azeyma Created fixture publishes real NPC OID");
                source.OnActorCreated(actor); native.Created(oid, actor.Position.ToVec3()); Compare();
            }
            void Effect(uint action, Vector3 caster, Vector3 target)
            {
                f.Change(20, a => a with { Position = caster });
                f.Frame(at += .1, compare: false);
                var actor = f.Session.World.Actors.Find(20)!;
                source.OnEventCast(actor, new(new(ActionType.Spell, action), 0, 0, 0, target, 0, 0, default));
                native.Effect(action, actor.Position.ToVec3(), target, errors.Add); Compare();
            }
            var origin = new Vector3(-750, 0, -750);
            Created(0x38D3, origin);
            Created(0x38D4, origin);
            Created(0x38D4, origin + Vector3.UnitX * 2);
            Created(0x38D4, origin + Vector3.UnitX * 2);
            Effect(29461, default, origin + Vector3.UnitX);
            Check(native.Adjusted == 1 && native.Sunstorms[0] == origin - Vector3.UnitX * 18,
                "Azeyma equal-distance teleport selects first original list entry");
            Effect(29461, default, origin + Vector3.UnitX);
            Check(native.Adjusted == 3, "Azeyma skips already adjusted entry without global sorting");
            Effect(28804, origin + Vector3.UnitX * 20, default);
            Check(native.Sunstorms.Count == 2 && native.Adjusted == 0, "Azeyma one actual Flair resets entire adjusted mask");
            Effect(28804, origin + Vector3.UnitX * 20, default);
            Check(errors.Count == 1 && native.NumCasts == 2, "Azeyma unmatched Flair counts without deleting another circle");
            Effect(29461, default, origin + new Vector3(100, 0, 100));
            Check(errors.Count == 2, "Azeyma distant teleport records diagnostic without inventing movement");
            Effect(29461, default, native.Sunstorms[0]);
            Check(native.Sunstorms[0] == origin - Vector3.UnitX * 18,
                "Azeyma zero displacement uses source normalized zero");
            native.Clear();
            Check(native.Sunstorms.Count == 0 && native.Adjusted == 0 && native.NumCasts == 0, "Azeyma Flair owner clear");
        }
    }

    private static void AzeymaRhythmEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        foreach (var z in new[] { -750.9f, -749.9f })
        {
            var (module, source) = AzeymaSource(f, "RadiantRhythm");
            using (module)
            {
                var native = new AzeymaRadiantRhythm();
                void Compare()
                {
                    CompareFalseIdolVisible(source, native.Visible(), f.Viewer);
                    var all = (List<GenericAOEs.AOEInstance>)source.GetType().GetField("_aoes", BYREGOT_FLAGS)!.GetValue(source)!;
                    Check(all.Count == native.Aoes.Count && source.NumCasts == native.NumCasts, "Azeyma Rhythm full queue and count");
                    for (var i = 0; i < all.Count; ++i)
                        Check(all[i].Origin.ToVec3() == native.Aoes[i].Origin && all[i].Rotation.Rad == native.Aoes[i].Rotation
                            && all[i].Activation == native.Aoes[i].Activation
                            && all[i].Color == (native.Aoes[i].Danger ? Colors.Danger : 0), "Azeyma hidden rhythm entry " + i);
                }
                var cast = new ActorCastInfo { Action = new(ActionType.Spell, 28814), Location = new(-750, 0, z), TotalTime = 4.5f };
                source.OnCastStarted(f.Viewer, cast);
                native.Start(28814, cast.Location, module.Arena.Center.ToVec3(), module.CastFinishAt(cast)); Compare();
                source.OnCastStarted(f.Viewer, cast);
                native.Start(28814, cast.Location, module.Arena.Center.ToVec3(), module.CastFinishAt(cast)); Compare();
                Check(native.Aoes.Count == 10 && native.Visible().Length == 4, "Azeyma first charge queues five opposite pairs once");
                for (var i = 0; i < 12; ++i)
                {
                    source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 28819), 0, 0, 0, default, 0, 0, default));
                    native.Effect(28819); Compare();
                }
                Check(native.NumCasts == 12, "Azeyma empty rhythm still counts true watched Effects");
                source.OnCastStarted(f.Viewer, cast);
                native.Start(28814, cast.Location, module.Arena.Center.ToVec3(), module.CastFinishAt(cast)); Compare();
                source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 28817), 0, 0, 0, default, 0, 0, default));
                native.Effect(28817); Compare();
                native.Clear(); Check(native.NumCasts == 0 && native.Aoes.Count == 0, "Azeyma Rhythm ResetComp clear");
            }
        }
    }

    private static void AzeymaFlairHighIndex()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = AzeymaSource(f, "SolarFlair");
        using (module)
        {
            var native = new AzeymaSolarFlair();
            for (ulong i = 0; i < 65; ++i)
                f.Actors.Add(Cll1Fixture.Actor(1000 + i, 0x38D4, new(-750f + (i == 64 ? 0 : 100 + i), 0, -750)));
            f.Frame(.1, compare: false);
            for (ulong i = 0; i < 65; ++i)
            {
                var actor = f.Session.World.Actors.Find(1000 + i)!;
                source.OnActorCreated(actor); native.Created(actor.OID, actor.Position.ToVec3());
            }
            var errors = new List<string>();
            var target = new Vector3(-750, 0, -750);
            for (var i = 0; i < 2; ++i)
            {
                source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 29461), 0, 0, 0, target, 0, 0, default));
                native.Effect(29461, default, target, errors.Add);
                var adjusted = (BitMask)source.GetType().GetField("_adjusted", BYREGOT_FLAGS)!.GetValue(source)!;
                Check(native.Sunstorms.Count == 65 && native.Adjusted == 0 && adjusted.Raw == 0 && errors.Count == 0,
                    "Azeyma source index64 remains selectable without bit0 alias or list truncation");
                CompareFalseIdolVisible(source, native.Visible(), f.Viewer);
            }
        }
    }

    private static void AzeymaRhythmInnerEdge()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = AzeymaSource(f, "RadiantRhythm");
        using (module)
        {
            var native = new AzeymaRadiantRhythm();
            var spell = new ActorCastInfo { Action = new(ActionType.Spell, 28814), Location = new(-750, 0, -750) };
            source.OnCastStarted(f.Viewer, spell);
            native.Start(28814, spell.Location, module.Arena.Center.ToVec3(), module.CastFinishAt(spell));
            var a = native.Visible()[0];
            var expected = source.ActiveAOEs(0, f.Viewer)[0];
            var cast = new BozjaCast(1, new("RadiantRhythm", [28814], BozjaRuleKind.Artillery, a.Shape),
                f.Native.Actors[20], a.Origin, a.Rotation, a.Activation);
            var point = a.Origin + new Vector3(-12, 0, 16);
            Check(!expected.Check(new(point.X, point.Z)) && !cast.Contains(point)
                && a.Shape.Resolve(a.Origin, a.Rotation, null).Contains(point, 0),
                "Azeyma source text Check excludes exact inner ring while finite display contour contains it");
            var ai = expected.Shape.Distance(expected.Origin, expected.Rotation);
            var zone = new BozjaZone("", "", a.Activation, a.Shape, a.Origin, a.Rotation);
            Check(ai.Distance(new(point.X, point.Z)) == zone.Distance(point.X, point.Z),
                "Azeyma planning preserves source SDF inner edge separately from text Check");
        }
    }

    private static void AzeymaFlourishEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = AzeymaSource(f, "RadiantFlourish");
        using (module)
        {
            var native = new AzeymaRadiantFlourish();
            var errors = new List<string>();
            void Compare()
            {
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
                Check((int)source.GetType().GetField("teleportcounter", BYREGOT_FLAGS)!.GetValue(source)! == native.Teleports,
                    "Azeyma Flourish actual teleport counter");
            }
            void Finish(uint action, Vector3 point, double at)
            {
                f.Session.BeginFrame(START.AddSeconds(at));
                var cast = new ActorCastInfo { Action = new(ActionType.Spell, action), Location = point };
                source.OnCastFinished(f.Viewer, cast);
                native.Finish(action, point, f.Session.World.CurrentTime); Compare();
            }
            Finish(29374, new(-720.173f, 3, -749.731f), .137);
            Finish(29374, new(-779.817f, 7, -750.913f), .731);
            Finish(29374, new(-760.713f, 0, -740.671f), 1.137);
            for (var i = 0; i < 18; ++i)
            {
                source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 28818), 0, 0, 0, default, 0, 0, default));
                native.Effect(28818, errors.Add); Compare();
            }
            Check(native.Aoes.Count == 3 && native.Teleports == 0 && errors.Count == 0,
                "Azeyma Flourish correction preserves extra queued entries and resets every ninth teleport");
            Finish(28820, default, 30);
            Check(native.Aoes.Count == 0 && native.Teleports == 0, "Azeyma real Flourish Finish clears full queue and count");
        }
    }

    private static void AzeymaFlourishMissingHistory()
    {
        var native = new AzeymaRadiantFlourish();
        var errors = new List<string>();
        for (var i = 0; i < 9; ++i) native.Effect(28818, errors.Add);
        Check(native.Aoes.Count == 0 && native.Teleports == 0 && errors.Count == 1,
            "MP reports absent Finish history instead of source index exception or invented circles");
        native.Clear();
        Check(native.Aoes.Count == 0 && native.Teleports == 0, "MP missing-history owner clear");
    }

    private static void AzeymaFlourishSingle()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = AzeymaSource(f, "RadiantFlourish");
        using (module)
        {
            var native = new AzeymaRadiantFlourish();
            var errors = new List<string>();
            var cast = new ActorCastInfo { Action = new(ActionType.Spell, 29374), Location = new(-720.173f, 0, -749.731f) };
            source.OnCastFinished(f.Viewer, cast);
            native.Finish(29374, cast.Location, f.Session.World.CurrentTime);
            for (var i = 0; i < 18; ++i)
            {
                source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 28818), 0, 0, 0, default, 0, 0, default));
                native.Effect(28818, errors.Add);
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            }
            Check(native.Aoes.Count == 1 && errors.Count == 0 && native.Teleports == 0,
                "Azeyma one prior Finish remains one twice-rotated entry per correction");
        }
    }

    private static void AzeymaDancingEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = AzeymaSource(f, "DancingFlame");
        using (module)
        {
            var native = new AzeymaDancingFlame();
            void Compare()
            {
                Check(source.NumCasts == native.NumCasts, "Azeyma Dancing watched counter");
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            }
            void Map(byte index, uint state)
            {
                source.OnMapEffect(index, state); native.Map(index, state, f.Session.World.CurrentTime); Compare();
            }
            void Start(float rotation)
            {
                f.Change(100, a => a with { Position = new(-760.173f, 0, -750.731f), Rotation = rotation });
                f.Frame((f.Native.Now - START).TotalSeconds + .1, compare: false);
                var cast = new ActorCastInfo { Action = new(ActionType.Spell, 28810), Rotation = new(-.471f), TotalTime = 12 };
                source.OnCastStarted(f.Viewer, cast);
                native.Start(28810, f.Viewer.Position.ToVec3(), f.Viewer.Rotation.Rad, cast.Rotation.Rad, module.CastFinishAt(cast)); Compare();
            }
            Map(0x1A, 0x00020001);
            Map(0x1B, 0x00020001);
            Start(.713f);
            Check(native.Aoes.Count == 5, "Azeyma first diagonal retains four warning arms");
            Start(-.173f);
            Check(native.Aoes.Count == 2, "Azeyma exact six threshold removes first four");
            Map(0x1B, 0x00020001);
            Map(0x1B, 0x00020001);
            Check(native.Aoes.Count == 10, "Azeyma repeated Maps append without invented dedup");
            Start(2.137f);
            Check(native.Aoes.Count == 11, "Azeyma greater than six never triggers exact-six removal");
            foreach (var action in new uint[] { 28812, 28811, 28811 })
            {
                source.OnEventCast(f.Viewer, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
                native.Effect(action); Compare();
            }
            Map(0x1B, 0x00080004);
            Check(native.Aoes.Count == 0 && native.NumCasts == 2, "Azeyma map clears geometry without resetting actual Effect count");
            native.Clear(); Check(native.NumCasts == 0, "Azeyma Dancing ResetComp clears count");
        }
    }

    private static void AzeymaArenaEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = AzeymaSource(f, "ArenaChanges");
        using (module)
        {
            var native = new AzeymaArena();
            void Compare()
            {
                Check(module.Arena.Center.ToVec3() == native.Center && module.Arena.Bounds.Radius == native.Radius,
                    "Azeyma source resolved bounds center is independent of fixed warning center");
                for (var x = -787f; x < -712; x += .713f)
                    for (var z = -787f; z < -712; z += .731f)
                        Check(module.Arena.InBounds(new(x, z)) == native.Geometry.Contains(new(x, 0, z), 0),
                            $"Azeyma source resolved arena membership {x:R},{z:R}");
                foreach (var p in ((ArenaBoundsCustom)module.Arena.Bounds).Polygon.Parts.SelectMany(part => part.Vertices))
                {
                    var world = p + module.Arena.Center.ToWDir();
                    foreach (var x in new[] { MathF.BitDecrement(world.X), world.X, MathF.BitIncrement(world.X) })
                        foreach (var z in new[] { MathF.BitDecrement(world.Z), world.Z, MathF.BitIncrement(world.Z) })
                            Check(module.Arena.InBounds(new(x, z)) == native.Geometry.Contains(new(x, 0, z), 0),
                                "Azeyma source resolved arena world ULP");
                }
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
                var warnings = source.ActiveAOEs(0, f.Viewer).ToArray();
                if (warnings.Length == 0) return;
                var expected = warnings[0].Shape.Distance(warnings[0].Origin, warnings[0].Rotation);
                var actual = native.Aoes[0];
                var zone = new BozjaZone("", "", actual.Activation, actual.Shape, actual.Origin, actual.Rotation);
                Check(expected.Distance(new(-745, -745)) == 1.6395263671875f
                    && zone.Distance(-745, -745) == expected.Distance(new(-745, -745)),
                    "Azeyma sloped hole retains local delta before world translation");
                for (var x = -786f; x < -714; x += 1.713f)
                    for (var z = -786f; z < -714; z += 1.731f)
                        Check(expected.Distance(new(x, z)) == zone.Distance(x, z),
                            $"Azeyma polygon warning raw spatial distance {x:R},{z:R} expected={expected.Distance(new(x, z)):R} actual={zone.Distance(x, z):R}");
            }
            Compare();
            var at = 0d;
            foreach (var (index, state) in new[] { (0x1B, 0x00020001u), (0x1C, 0x00020001u),
                (0x1C, 0x00080004u), (0x1C, 0x00200010u), (0x1C, 0x00020001u), (0x1C, 0x00080004u) })
            {
                f.Session.BeginFrame(START.AddSeconds(at += .731));
                source.OnMapEffect((byte)index, state); native.Map((byte)index, state, f.Session.World.CurrentTime); Compare();
            }
            Check(native.Aoes.Count == 1 && native.Aoes[0].Origin == AzeymaArena.NormalCenter,
                "Azeyma normal restoration retains existing warning at fixed NormalCenter");
            native.Clear(); Check(native.Aoes.Count == 0 && native.Radius == 29.5f, "Azeyma arena owner reset");
        }
    }
}
