using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using NaldthalModule = BossMod.Endwalker.Alliance.A14Naldthal.A14Naldthal;

internal static partial class BozjaRegression
{
    private static void RunNaldthalArena(Action<string, Action> run)
    {
        run("Naldthal source resolved 180 edge arena exact triangles world vertices and adjacent float boundaries", NaldthalArenaEvents);
    }

    private static void NaldthalArenaEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var arena = (AllianceArenaGeometry)NaldthalArena.Normal(0);
        Check(module.Arena.Center.ToVec3() == arena.Position && module.Arena.Bounds.Radius == NaldthalArena.NormalRadius,
            "Naldthal resolved polygon center and radius");
        Check(arena.GetContours().Count == 1 && arena.GetContours()[0].Count == 180,
            "Naldthal polygon retains all source vertices");
        foreach (var contour in arena.GetContours())
            foreach (var p in contour)
                foreach (var x in new[] { MathF.BitDecrement(p.X), p.X, MathF.BitIncrement(p.X) })
                    foreach (var z in new[] { MathF.BitDecrement(p.Z), p.Z, MathF.BitIncrement(p.Z) })
                        Check(module.Arena.InBounds(new(x, z)) == arena.Contains(new(x, 0, z), 0),
                            $"Naldthal arena first differing world vertex ULP ({x:R},{z:R})");
        for (var x = 719f; x < 781; x += .137f)
            for (var z = -781f; z < -719; z += .173f)
                Check(module.Arena.InBounds(new(x, z)) == arena.Contains(new(x, 0, z), 0),
                    "Naldthal arena resolved triangle containment");
    }
}
