using System.Numerics;
using System.Reflection;
using BossMod;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Dungeons;

internal static partial class BozjaRegression
{
    private static void RunFalseIdolArena(Action<string, Action> run)
    {
        run("FalseIdol source ArenaChanges bounds identity Map center history FIFO warnings holes and tower pairs", FalseIdolArenaEvents);
        run("FalseIdol source ArenaChanges twenty edge polygon float contour world ULP and exact fill", FalseIdolArenaPolygons);
    }

    private static void CompareFalseIdolArena(BossModule module, FalseIdolArena native)
    {
        Check(module.Arena.Center.ToVec3() == native.Center && module.Arena.Bounds.Radius == native.Bounds.Radius,
            "FalseIdol independent current center and automatic bound radius");
        for (var x = -728f; x < -671; x += .597f)
            for (var z = -728f; z < -671; z += .613f)
                Check(module.Arena.InBounds(new(x, z)) == native.Geometry.Contains(new(x, 0, z), 0),
                    $"FalseIdol exact current arena membership {x:R},{z:R}");
        if (module.Arena.Bounds is not ArenaBoundsCustom custom) return;
        foreach (var part in custom.Polygon.Parts)
            foreach (var p in part.Vertices)
            {
                var world = p + module.Arena.Center.ToWDir();
                foreach (var x in new[] { MathF.BitDecrement(world.X), world.X, MathF.BitIncrement(world.X) })
                    foreach (var z in new[] { MathF.BitDecrement(world.Z), world.Z, MathF.BitIncrement(world.Z) })
                        Check(module.Arena.InBounds(new(x, z)) == native.Geometry.Contains(new(x, 0, z), 0),
                            $"FalseIdol custom world boundary ULP {x:R},{z:R}");
            }
        Check(native.Geometry is AllianceArenaGeometry { FillPolygons.Count: > 0 },
            "FalseIdol finite triangulation retains holes");
    }

    private static void FalseIdolArenaEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = FalseIdolInterferenceSource(f, "ArenaChanges");
        using (module)
        {
            var native = new FalseIdolArena();
            CompareFalseIdolArena(module, native);
            var p2 = (ArenaBounds)module.GetType().GetField("ArenaP2", BindingFlags.Static | BindingFlags.Public)!.GetValue(null)!;
            module.Arena.Bounds = p2; native.EnterPhaseTwo();
            void Map(uint state, byte index = 1)
            {
                source.OnMapEffect(index, state); native.Map(index, state, f.Session.World.CurrentTime);
                CompareFalseIdolArena(module, native);
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            }
            void Start(uint action, WPos position)
            {
                var cast = new ActorCastInfo { Action = new(ActionType.Spell, action), Location = position.ToVec3() };
                source.OnCastStarted(f.Viewer, cast); native.Start(action, position.ToVec3(), module.CastFinishAt(cast));
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            }
            void Finish(uint action, WPos caster)
            {
                f.Viewer.PosRot = new(caster.X, 0, caster.Z, .731f);
                source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, action) });
                native.Finish(action, caster.ToVec3());
                CompareFalseIdolArena(module, native);
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            }
            Start(23565, new(-700.137f, -700.277f)); Start(23537, new(-713.221f, -712.433f));
            Map(0x02000100, 2); Map(0x02000100); Map(0x00800001); Map(0x00800001);
            Map(0x80004000); Map(0x20001000);
            var shifted = native.Center;
            Map(0x02000100); Map(0x00800001);
            Finish(23540, new(-700, -700));
            Check(native.Center == shifted, "FalseIdol Towerfall restores bounds without assigning center");
            Map(0x08000001);
            Start(23565, new(-700, -700)); Start(23537, new(-713, -710));
            Finish(23537, new(-713.123f, -710.789f));
            Check(native.FirstTower != null, "FalseIdol first tower retained raw polygon");
            Finish(23537, new(-687.234f, -690.456f));
            Check(native.FirstTower == null, "FalseIdol second tower resets array after building two-hole bounds");
            // This custom bound is geometrically a square with holes, but it
            // must take the non-ArenaP2 branch of the next map operation.
            Map(0x02000100);
            Check(ReferenceEquals(native.Bounds, FalseIdolArena.CombinedBounds), "FalseIdol map branches on instance identity");
            Finish(23537, new(-700, -700)); Finish(23540, new(-700, -700));
            Check(native.FirstTower != null, "FalseIdol Towerfall does not clear pending first tower");
            Map(0xDEADBEEF); Map(0x08000001);
            native.Clear(); Check(native.FirstTower == null && native.Aoes.Count == 0, "FalseIdol arena owner reset");
        }
    }

    private static void FalseIdolArenaPolygons()
    {
        foreach (var radius in new[] { 6f, 7.5f })
            foreach (var center in new[] { new Vector3(-700, 0, -700), new Vector3(-713.123f, 0, -710.789f) })
            {
                var source = new Polygon(new(center.X, center.Z), radius, 20);
                var expected = source.Contour(default).Select(p => p.ToVec3()).ToArray();
                Check(expected.SequenceEqual(FalseIdolArenaBounds.Polygon(center, radius, Vector3.Zero)),
                    "FalseIdol source independent raw twenty-edge contour");
                var bounds = new ArenaBoundsCustom([new Square(new(-700, -700), 25)], [source]);
                var native = new FalseIdolArenaBounds([expected]);
                Check(native.AutoCenter == bounds.Center.ToVec3() && native.Radius == bounds.Radius, "FalseIdol exact custom automatic center");
                var geometry = native.Resolve(new(-700, 0, -700));
                for (var x = -727f; x < -673; x += .237f)
                    for (var z = -727f; z < -673; z += .271f)
                        Check(bounds.Contains(new(x + 700, z + 700)) == geometry.Contains(new(x, 0, z), 0),
                            "FalseIdol exact dynamic hole membership");
            }
    }
}
