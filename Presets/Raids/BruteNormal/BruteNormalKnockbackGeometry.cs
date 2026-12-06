using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class BruteNormalKnockbackGeometry(BruteNormalKnockbackTemplate template, Vector3 center) : GeometryShape(center)
{
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;
    private readonly CircleGeometry exterior = new(center, MathF.Sqrt(2) * 70 + 1);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => exterior.Contains(point, epsilon) && template.Distance(point.X, point.Z) <= epsilon;
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= BuildContours();

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours()
    {
        const float STEP = .5f;
        const int HALF = 140;
        const int WIDTH = 2 * HALF + 1;
        var safe = new bool[WIDTH * WIDTH];
        for (var z = 0; z < WIDTH; ++z)
            for (var x = 0; x < WIDTH; ++x)
                safe[z * WIDTH + x] = template.Distance(Position.X + (x - HALF) * STEP,
                    Position.Z + (z - HALF) * STEP) > 0;
        var holes = GeometryGridSampler.Trace(safe, WIDTH, int.MaxValue, 1,
            (x, z) => new(Position.X + (x - HALF - .5f) * STEP, Position.Y,
                Position.Z + (z - HALF - .5f) * STEP));
        const double SCALE = 1048576;
        Path64 Path(IEnumerable<Vector3> points) => new(points.Select(p =>
            new Point64((p.X - Position.X) * SCALE, (p.Z - Position.Z) * SCALE)));
        var clipper = new Clipper64();
        clipper.AddSubject([Path(exterior.GetContours().Single())]);
        clipper.AddClip(new Paths64(holes.SelectMany(h => h.GetContours()).Select(Path)));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Brute knockback complement contours failed.");
        return result.Select(p => (IReadOnlyList<Vector3>)p.Select(v =>
            new Vector3(Position.X + (float)(v.X / SCALE), Position.Y,
                Position.Z + (float)(v.Y / SCALE))).ToArray()).ToArray();
    }
}
