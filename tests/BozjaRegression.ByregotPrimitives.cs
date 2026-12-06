using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

internal static partial class BozjaRegression
{
    private static void RunByregotPrimitives(Action<string, Action> run)
    {
        run("Byregot source arena warnings identity independent center and Map clocks", ByregotArenaEvents);
        run("Byregot MP adaptation warning captured world center independent owners and query history", ByregotWarningIsolation);
        run("Byregot source hammer cells all row states pending clock Finish Effect and reset distinction", ByregotCellsEvents);
        run("Byregot source hammer union exact automatic centers contours world ULP and fill", ByregotCellsBoundaries);
        run("Byregot source Spire future outside predicate nearest ties first caster and persistent safespot", ByregotSpireEvents);
        run("Byregot source Glow physical59 Primary lookup four locked cones actual Effect and reset", ByregotStrikeEvents);
        run("Byregot source Reproduce fast slow float intervals shared cache first caster Effect and diagnostics", ByregotReproduceEvents);
    }

    private const string BYREGOT_SOURCE = "BossMod.Endwalker.Alliance.A11Byregot.";
    private const BindingFlags BYREGOT_FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static BossModule ByregotSourceModule(CastrumFixture f)
        => (BossModule)Activator.CreateInstance(typeof(BossModule).Assembly.GetType(BYREGOT_SOURCE + "A11Byregot", true)!,
            [f.Session.World, f.Session.World.Actors.Find(1)!])!;

    private static GenericAOEs ByregotSourceComponent(BossModule module, string name, bool activate = false)
    {
        var type = typeof(BossModule).Assembly.GetType(BYREGOT_SOURCE + name, true)!;
        if (activate)
        {
            typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(module, null);
            return (GenericAOEs)typeof(BossModule).GetMethod("FindComponent")!.MakeGenericMethod(type).Invoke(module, null)!;
        }
        return (GenericAOEs)Activator.CreateInstance(type, BYREGOT_FLAGS, null, [module], null)!;
    }

    private static void CompareByregotArena(BossModule module, ByregotArena native, bool corners = false)
    {
        Check(module.Arena.Center.ToVec3() == native.Center && module.Arena.Bounds.Radius == native.Radius,
            "Byregot independent arena center/radius");
        for (var x = -40f; x < 41; x += .913f)
            for (var z = 668f; z < 732; z += .937f)
                Check(module.Arena.InBounds(new(x, z)) == native.Geometry.Contains(new(x, 0, z), 0),
                    $"Byregot exact current bounds {x:R},{z:R}");
        if (!corners || module.Arena.Bounds is not ArenaBoundsCustom custom) return;
        foreach (var p in custom.Polygon.Parts.SelectMany(part => part.Vertices))
        {
            var world = p + module.Arena.Center.ToWDir();
            foreach (var x in new[] { MathF.BitDecrement(world.X), world.X, MathF.BitIncrement(world.X) })
                foreach (var z in new[] { MathF.BitDecrement(world.Z), world.Z, MathF.BitIncrement(world.Z) })
                    Check(module.Arena.InBounds(new(x, z)) == native.Geometry.Contains(new(x, 0, z), 0),
                        $"Byregot custom world ULP {x:R},{z:R}");
        }
        Check(native.Geometry is AllianceArenaGeometry { FillPolygons.Count: > 0 }, "Byregot custom union has finite fill");
    }

    private static void ByregotArenaEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = ByregotSourceModule(f);
        var source = ByregotSourceComponent(module, "ArenaChanges");
        var native = new ByregotArena();
        void Compare()
        {
            CompareByregotArena(module, native);
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        }
        void Map(byte index, uint state, double at)
        {
            f.Session.BeginFrame(START.AddSeconds(at));
            source.OnMapEffect(index, state); native.Map(index, state, f.Session.World.CurrentTime);
            Compare();
        }
        void Start(uint action)
        {
            var cast = new ActorCastInfo { Action = new(ActionType.Spell, action), TotalTime = 5 };
            source.OnCastStarted(f.Viewer, cast); native.Start(action, module.CastFinishAt(cast));
            Compare();
        }
        Compare(); Start(29046); Start(29045);
        Map(0, 0x00020001, 1); Start(29046);
        Check(native.Aoes.Count == 0, "Byregot Ordeal outside exact starting Bounds has no warning");
        Map(0, 0x00080004, 2); Start(29046);
        var warning = native.Aoes.Single();
        Map(0, 0xDEADBEEF, 3);
        Check(ReferenceEquals(native.Aoes.Single(), warning), "Byregot unknown map retains original warning");
        // Both source and native row union shift the Arena.Center. Restoring
        // Bounds alone must retain it until the dedicated 0x4F callback.
        var rows = new[] { -1, 0, 0, 0, 0 };
        var rectangles = Enumerable.Range(0, 5).Select(i => new BossMod.Rectangle(new(rows[i] * 10, 680 + 10 * i), 15, 5)).ToArray();
        var bounds = new ArenaBoundsCustom(rectangles);
        module.Arena.Bounds = bounds; module.Arena.Center = bounds.Center;
        native.ShiftRows(rows); Compare();
        Map(0, 0x00080004, 4); Start(29046);
        Check(native.Center.X == -5, "Byregot starting Bounds restore retains shifted center");
        Map(0x4F, 0x00080004, 5);
        Check(native.Center == ByregotArena.OriginalCenter && native.Aoes.Single().Activation == START.AddSeconds(15.6d),
            "Byregot 4F restores explicit center and exact 10.6d clock");
        native.Clear(); Check(native.Aoes.Count == 0 && native.StartingBounds, "Byregot arena owner reset");
    }

    private static void ByregotWarningIsolation()
    {
        var shifted = new ByregotArena();
        shifted.ShiftRows([-1, 0, 0, 0, 0]);
        shifted.Map(0, 0x00080004, START);
        shifted.Start(29046, START.AddSeconds(5));
        var warning = shifted.Aoes.Single();
        var shape = (ByregotWarningTemplate)warning.Shape;
        Check(warning.Origin == new Vector3(-5, 0, 700)
            && shape.Resolve(warning.Origin, 0, null).Contains(new(19.5f, 0, 700), 0)
            && !shape.Resolve(warning.Origin, 0, null).Contains(new(24.5f, 0, 700), 0),
            "MP captured shifted warning remains deterministic without source static cache");
        var distance = shape.Distance(19.5f, 700);
        var other = new ByregotArena();
        other.Start(29046, START.AddSeconds(7));
        var otherShape = (ByregotWarningTemplate)other.Aoes.Single().Shape;
        Check(otherShape.Resolve(default, 0, null).Contains(new(24.5f, 0, 700), 0)
            && !otherShape.Resolve(default, 0, null).Contains(new(19.5f, 0, 700), 0),
            "second MP owner uses its own captured warning rather than first owner polygon");
        shifted.ShiftRows([1, 0, 0, 0, 0]);
        Check(ReferenceEquals(warning, shifted.Aoes.Single()) && shape.Distance(19.5f, 700) == distance
            && shape.Resolve(shifted.Center, 0, null).Contains(new(19.5f, 0, 700), 0),
            "later row movement preserves old warning world geometry and distance");
        shifted.Clear();
        Check(other.Aoes.Count == 1 && otherShape.Distance(24.5f, 700) == 0,
            "clearing first owner preserves second warning");
    }

    private static void ByregotCellsEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = ByregotSourceModule(f);
        var source = ByregotSourceComponent(module, "HammersCells");
        var arena = new ByregotArena(); var native = new ByregotHammerCells(arena);
        object Field(string name) => source.GetType().GetField(name, BYREGOT_FLAGS)!.GetValue(source)!;
        void Compare()
        {
            Check((bool)Field("Active") == native.Active && (bool)Field("MovementPending") == native.MovementPending
                && ((int[])Field("LineOffset")).SequenceEqual(native.LineOffset)
                && ((int[])Field("LineMovement")).SequenceEqual(native.LineMovement)
                && source.NumCasts == native.NumCasts, "Byregot raw cells state");
            CompareByregotArena(module, arena);
            CompareFalseIdolVisible(source, native.Visible().ToArray(), f.Viewer);
        }
        var cast = new ActorCastInfo { Action = new(ActionType.Spell, 29044) };
        source.OnCastStarted(f.Viewer, cast); native.Start(29044); Compare();
        Check(native.Active, "Byregot cells activate at Start");
        source.OnCastFinished(f.Viewer, cast); native.Finish(29044); Compare();
        Check(native.NumCasts == 0 && arena.Radius == 25, "Byregot Finish changes bounds without counting Effect");
        var at = 0d;
        foreach (var state in new[] { 0x00020001u, 0x08000400u, 0x00800040u, 0x80004000u })
            for (byte index = 7; index <= 11; ++index)
            {
                f.Session.BeginFrame(START.AddSeconds(at += .731d));
                source.OnMapEffect(index, state); native.Map(index, state, f.Session.World.CurrentTime); Compare();
            }
        source.OnMapEffect(7, 0xDEADBEEF); native.Map(7, 0xDEADBEEF, START); Compare();
        source.OnMapEffect(0x1A, 0xDEADBEEF); native.Map(0x1A, 0xDEADBEEF, START); Compare();
        Check(!native.MovementPending, "Byregot 1A applies every row regardless of state value");
        source.OnMapEffect(7, 0x08000400); native.Map(7, 0x08000400, START); Compare();
        source.OnMapEffect(0x4F, 0x00080004); native.Map(0x4F, 0x00080004, START); Compare();
        Check(native.MovementPending && !native.Active, "Byregot 4F deliberately retains pending and clock");
        source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 29044), 0, 0, 0, default, 0, 0, default));
        native.Effect(29044); Compare();
        native.Clear();
        Check(!native.Active && !native.MovementPending && native.NumCasts == 0
            && native.LineOffset.All(i => i == 0) && !native.Visible().Any(), "Byregot component reset clears cells");
    }

    private static void ByregotCellsBoundaries()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = ByregotSourceModule(f);
        var source = ByregotSourceComponent(module, "HammersCells");
        var arena = new ByregotArena(); var native = new ByregotHammerCells(arena);
        foreach (var pattern in new[]
        {
            new[] { 0, 0, 0, 0, 0 }, new[] { -1, 0, 0, 0, 0 }, new[] { 0, 0, 0, 0, 1 },
            new[] { -1, 1, -1, 1, -1 }, new[] { 1, 1, 1, 1, 1 }, new[] { -1, -1, -1, -1, -1 },
        })
        {
            var offsets = (int[])source.GetType().GetField("LineOffset", BYREGOT_FLAGS)!.GetValue(source)!;
            pattern.CopyTo(offsets, 0); pattern.CopyTo(native.LineOffset, 0);
            source.OnMapEffect(0x1A, 0); native.Map(0x1A, 0, START);
            CompareByregotArena(module, arena, true);
        }
    }

    private static void ByregotSpireEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = ByregotSourceModule(f);
        var sourceCells = ByregotSourceComponent(module, "HammersCells", true);
        var source = ByregotSourceComponent(module, "HammersSpire");
        var arena = new ByregotArena(); var cells = new ByregotHammerCells(arena); var native = new ByregotSpire(cells);
        var caster = f.Session.World.Actors.Find(1)!;
        caster.PosRot = new(0, 0, 700, 0);
        WPos? Safespot() => (WPos?)source.GetType().GetField("_safespot", BYREGOT_FLAGS)!.GetValue(source);
        void Compare()
        {
            Check(Safespot()?.ToVec3() == native.Safespot && source.NumCasts == native.NumCasts,
                "Byregot Spire exact original nearest slot tie order");
            Check(((SimpleAOEs)source).Casters.Count == native.Casters.Count, "Byregot Spire raw first-caster list");
            CompareFalseIdolVisible(source, native.Visible(), f.Viewer);
            var hints = new BossComponent.GlobalHints(); source.AddGlobalHints(hints);
            Check((hints.Count != 0) == native.Safespot.HasValue, "Byregot Spire prepare hint retained");
            var ai = new AIHints(); source.AddAIHints(0, f.Viewer, default, ai);
            Check(ai.GoalZones.Count == (native.Safespot.HasValue ? 1 : 0), "Byregot Spire source weighted goal count");
            for (var x = -27f; x < 28; x += .731f)
                for (var z = 673f; z < 728; z += .913f)
                    Check(ai.GoalZones.Sum(g => g(new(x, z))) == native.GoalScore(new(x, 0, z)),
                        "Byregot Spire source rectangle weight ten");
            if (native.Safespot is { } spot)
                foreach (var dx in new[] { -5f, 5f })
                    foreach (var x in new[] { MathF.BitDecrement(spot.X + dx), spot.X + dx, MathF.BitIncrement(spot.X + dx) })
                        Check(ai.GoalZones.Sum(g => g(new(x, spot.Z))) == native.GoalScore(new(x, 0, spot.Z)),
                            "Byregot Spire weighted goal exact world ULP");
        }
        void Start(uint action, WPos location, float rotation, Actor actor)
        {
            var cast = new ActorCastInfo { Action = new(ActionType.Spell, action), Location = location.ToVec3(), Rotation = new(rotation) };
            source.OnCastStarted(actor, cast);
            native.Start(actor.InstanceID, action, location.ToVec3(), rotation, module.CastFinishAt(cast), caster.Position.ToVec3());
            Compare();
        }
        foreach (var index in Enumerable.Range(7, 5))
        {
            sourceCells.OnMapEffect((byte)index, 0x00020001); cells.Map((byte)index, 0x00020001, START);
        }
        Start(29040, new(-20, 675), 0, caster);
        Check(native.Safespot == new Vector3(20, 0, 700) && native.Visible().Count == 0,
            "Byregot future inside current outside predicate selects nearest east edge");
        Start(29040, new(0, 700), MathF.PI, f.Viewer);
        Start(29040, new(20, 700), MathF.PI / 2, caster);
        var finish = new ActorCastInfo { Action = new(ActionType.Spell, 29040) };
        source.OnCastFinished(caster, finish); native.Finish(caster.InstanceID, 29040); Compare();
        Check(native.Casters.Count == 2 && native.Safespot != null, "Byregot Finish removes first same caster only and retains safespot");
        source.OnMapEffect(0xFF, 0xDEADBEEF); native.Map(); Compare();
        Check(native.Safespot == null && native.Visible().Count == 2, "Byregot any Map clears safespot and reveals original casts");
        source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 29040), 0, 0, 0, default, 0, 0, default));
        native.Effect(29040); Compare();
        native.Clear(); Check(native.Casters.Count == 0 && native.Safespot == null && native.NumCasts == 0,
            "Byregot Spire component reset releases persistent private state");
    }

    private static void ByregotStrikeEvents()
    {
        using var f = AegisOracleFixture();
        f.Change(1, a => a with { Position = ByregotArena.OriginalCenter });
        f.Frame(0);
        using var module = ByregotSourceModule(f);
        var source = ByregotSourceComponent(module, "ByregotStrikeCone");
        var native = new ByregotStrikeCones();
        void Start(uint action, float rotation, Actor caster)
        {
            var cast = new ActorCastInfo { Action = new(ActionType.Spell, action),
                Location = new(-3.137f, 7, 701.789f), Rotation = new(rotation) };
            source.OnCastStarted(caster, cast);
            native.Start(action, module.PrimaryActor.FindStatus(2056) != null, cast.Location, rotation, module.CastFinishAt(cast));
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        }
        Start(29029, .731f, f.Viewer);
        Check(native.Aoes.Count == 0, "Byregot non-glowing Primary does not create cones");
        f.Change(100, a => a with { Statuses = [new ReplayStatus(2056, 0x017F, 100, START.AddSeconds(100)) { SlotIndex = 59 }] });
        f.Frame(1, compare: false); Start(29029, .731f, f.Viewer);
        Check(native.Aoes.Count == 0, "Byregot glowing caster cannot replace Primary status");
        f.Change(1, a => a with { Statuses = [new ReplayStatus(2056, 0x017F, 1, START.AddSeconds(100)) { SlotIndex = 59 }] });
        f.Frame(2, compare: false);
        Check(module.PrimaryActor.Statuses[59].ID == 2056, "Byregot Glow installed in true physical slot59");
        Start(29029, .731f, f.Viewer); Start(29029, -.417f, f.Viewer); Start(29032, 0, f.Viewer);
        Check(native.Aoes.Count == 8, "Byregot repeated KB Start appends four locked cones each");
        source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, 29029) });
        CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        Check(native.Aoes.Count == 8, "Byregot ordinary Finish cannot clear Effect-owned cones");
        foreach (var action in new uint[] { 29029, 29032, 29032 })
        {
            source.OnEventCast(f.Viewer, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
            native.Effect(action);
            Check(source.NumCasts == native.NumCasts, "Byregot cone Effect counter includes empty table");
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        }
        native.Clear(); Check(native.Aoes.Count == 0 && native.NumCasts == 0, "Byregot cone component reset");
    }

    private static void ByregotReproduceEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = ByregotSourceModule(f);
        var source = (Exaflare)ByregotSourceComponent(module, "Reproduce");
        var native = new ByregotReproduce();
        var rule = new BozjaRule("Reproduce", [29037, 28749, 29038, 28750], BozjaRuleKind.Exaflare, new CircleTemplate(7));
        var caster = f.Session.World.Actors.Find(1)!;
        var actor = f.Native.Actors[1];
        var diagnostics = new List<string>();
        void Compare()
        {
            Check(source.NumCasts == native.NumCasts && source.Lines.Count == native.Lines.Count,
                "Byregot Reproduce first Effect count even when unmatched");
            for (var i = 0; i < source.Lines.Count; ++i)
            {
                var e = source.Lines[i]; var a = native.Lines[i];
                Check(e.Next.ToVec3() == a.Cast.Origin && e.NextExplosion == a.Cast.Activation
                    && e.TimeToMove == a.Interval && e.Advance.ToVec3() == a.Advance
                    && e.ExplosionsLeft == a.Left && e.MaxShownExplosions == a.MaxShown,
                    "Byregot Reproduce independent source raw line fields " + i);
            }
            var expected = source.ActiveAOEs(0, f.Viewer).ToArray();
            Check(expected.Length == native.Aoes.Count, "Byregot Reproduce exact published count");
            for (var i = 0; i < expected.Length; ++i)
            {
                var e = expected[i]; var a = native.Aoes[i];
                Check(e.Origin.ToVec3() == a.Cast.Origin && e.Rotation.Rad == a.Cast.Rotation
                    && e.Activation == a.Cast.Activation && e.Risky == a.Risky
                    && e.Color == (a.Danger ? Colors.Danger : Colors.AOE),
                    $"Byregot Reproduce published field {i}");
                var geometry = a.Cast.Shape.Resolve(a.Cast.Origin, a.Cast.Rotation, null);
                for (var x = a.Cast.Origin.X - 8; x < a.Cast.Origin.X + 8; x += .731f)
                    for (var z = a.Cast.Origin.Z - 8; z < a.Cast.Origin.Z + 8; z += .913f)
                        Check(e.Check(new(x, z)) == geometry.Contains(new(x, 0, z), 0),
                            "Byregot Reproduce exact circle membership");
            }
        }
        void Update(double at)
        {
            f.Session.BeginFrame(START.AddSeconds(at));
            source.Update(); native.Update(f.Session.World.CurrentTime);
            Compare();
        }
        void Start(uint action, Vector3 position)
        {
            caster.PosRot = new(position, .731f);
            actor.Actor = actor.Actor with { Position = position, Rotation = .731f };
            var cast = new ActorCastInfo { Action = new(ActionType.Spell, action),
                Location = new(-900, 7, -900), Rotation = new(-.417f) };
            source.OnCastStarted(caster, cast); native.Start(action, actor, rule, module.CastFinishAt(cast));
            Compare();
        }
        void Effect(uint action, Vector3 position, double at)
        {
            f.Session.BeginFrame(START.AddSeconds(at));
            caster.PosRot = new(position, 1.731f);
            source.OnEventCast(caster, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
            native.Effect(action, caster.InstanceID, position, f.Session.World.CurrentTime, diagnostics.Add);
            Compare();
        }
        Start(29037, new(20.137f, 3, 700.789f));
        Start(28749, new(20.137f, -3, 700.789f));
        Start(29038, new(40, 0, 700));
        Update(1);
        Check(native.Lines.Count == 2 && native.Aoes.Count == 7
            && native.Lines[0].Interval == (double).6f && native.Lines[1].Interval == (double)1.4f,
            "Byregot six hits with fast five slow two previews retain float promoted intervals");
        var cached = native.Aoes.Select(a => a.Cast.Activation).ToArray();
        Update(50);
        Check(cached.SequenceEqual(native.Aoes.Select(a => a.Cast.Activation)), "Byregot no event does not refresh expired cached clocks");
        Effect(29038, new(21.137f, 99, 701.789f), 51);
        Check(native.Lines[0].Left == 5 && native.Lines[1].Left == 6, "Byregot per-axis inclusive one matching consumes first line only");
        Update(51);
        source.OnCastFinished(caster, new() { Action = new(ActionType.Spell, 29037) });
        Compare();
        Effect(28750, new(999, 0, 999), 52);
        Check(diagnostics.Count == 1 && diagnostics[0] == $"Failed to find entry for {caster.InstanceID:X}",
            "Byregot unmatched real caster position preserves diagnostic");
        var at = 53d;
        while (native.Lines.Count != 0)
        {
            var position = native.Lines[0].Cast.Origin;
            var action = native.NumCasts % 2 == 0 ? 29037u : 28750u;
            Effect(action, position, at);
            Update(at++);
        }
        Effect(28749, ByregotArena.OriginalCenter, at);
        Update(at);
        Check(native.Aoes.Count == 0 && diagnostics.Count == 2 && native.NumCasts == 14,
            "Byregot empty Effect increments and reports after all twelve matched hits");
        native.Clear();
        Check(native.NumCasts == 0 && native.Lines.Count == 0 && native.Aoes.Count == 0, "Byregot Reproduce reset drops lines cache and version");
    }
}
