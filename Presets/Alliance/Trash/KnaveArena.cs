using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class KnaveArena
{
    private const float SCALE = 1048576f;
    private const float INV_SCALE = 1f / SCALE;
    internal static readonly Vector3 Center = new(-800, 0, -724.40625f);
    internal List<Vector3> Squares { get; } = [];
    internal IGeometryShape Geometry { get; private set; } = new RectangleGeometry(Center, 0, 60, 60);
    internal float Radius { get; private set; } = 30;
    internal DateTime LastUpdate { get; private set; }

    internal void Clear()
    {
        Squares.Clear();
        Geometry = new RectangleGeometry(Center, 0, 60, 60);
        Radius = 30;
        LastUpdate = default;
    }

    internal void Animation(uint oid, uint state, DateTime now)
    {
        if (oid != 0x1EA1A1) return;
        if (state == 0x00010002)
        {
            var difference = new Clipper64 { PreserveCollinear = false };
            difference.AddSubject([Path(Center, 30.5f)]);
            difference.AddClip(new Paths64(Squares.Select(p => Path(p, 4))));
            var result = new Paths64();
            if (!difference.Execute(ClipType.Difference, FillRule.NonZero, result))
                throw new InvalidOperationException("Knave arena square subtraction failed.");
            // The source converts its boolean result back to binary32 before
            // submitting the round offset. Retain that intermediate rounding.
            var offset = new ClipperOffset { ArcTolerance = 10000d };
            offset.AddPaths(new Paths64(result.Select(RoundTrip)), JoinType.Round, EndType.Polygon);
            var inset = new Paths64();
            offset.Execute(-.5f * SCALE, inset);
            var union = new Clipper64();
            union.AddSubject(inset);
            var final = new Paths64();
            if (!union.Execute(ClipType.Union, FillRule.NonZero, final))
                throw new InvalidOperationException("Knave arena inset union failed.");
            var world = final.Select(p => p.Select(v => new Vector2(v.X * INV_SCALE, v.Y * INV_SCALE)).ToArray()).ToArray();
            var vertices = world.SelectMany(p => p).ToArray();
            var min = new Vector2(vertices.Min(p => p.X), vertices.Min(p => p.Y));
            var max = new Vector2(vertices.Max(p => p.X), vertices.Max(p => p.Y));
            var autoCenter = (min + max) * .5f;
            Radius = Math.Max(Math.Max(Math.Abs(max.X - autoCenter.X), Math.Abs(min.X - autoCenter.X)),
                Math.Max(Math.Abs(max.Y - autoCenter.Y), Math.Abs(min.Y - autoCenter.Y)));
            // Bounds change without assigning MiniArena.Center, including an
            // asymmetric cut's automatic local origin.
            var local = world.Select(p => p.Select(v => v - autoCenter).ToArray()).ToArray();
            Geometry = new AllianceArenaGeometry(Center, local, DungeonPolygonFill.Create(local));
            LastUpdate = now;
        }
        else if (state == 0x00040008 && now > LastUpdate.AddSeconds(1d))
        {
            Geometry = new RectangleGeometry(Center, 0, 60, 60);
            Radius = 30;
        }
    }

    internal static Vector3[] SquareContour(Vector3 position, Vector3 center)
    {
        var offset = position - center;
        return [new Vector3(4, 0, -4) + offset, new Vector3(-4, 0, -4) + offset,
            new Vector3(-4, 0, 4) + offset, new Vector3(4, 0, 4) + offset];
    }

    private static Path64 Path(Vector3 center, float half)
        => new(new[] { new Vector2(half, -half), new Vector2(-half, -half),
            new Vector2(-half, half), new Vector2(half, half) }
            .Select(v => new Point64((v.X + center.X) * SCALE, (v.Y + center.Z) * SCALE)));

    private static Path64 RoundTrip(Path64 path)
        => new(path.Select(p => new Point64((p.X * INV_SCALE) * SCALE, (p.Y * INV_SCALE) * SCALE)));
}
