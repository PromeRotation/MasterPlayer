using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class SbExSdfGeometry(GeometryTemplate template, ISbExDistanceTemplate sdf, Vector3 center)
    : GeometryShape(center)
{
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;
    private readonly CircleGeometry exterior = new(center, MathF.Sqrt(2f) * 50f + 1f);
    private readonly GeometryTemplate templateRef = template;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => exterior.Contains(point, epsilon) && sdf.Distance(point.X, point.Z) <= epsilon;
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= BuildContours();

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours()
    {
        const float Step = 0.5f;
        const int Half = 100;
        const int Width = 2 * Half + 1;
        var safe = new bool[Width * Width];
        for (var z = 0; z < Width; ++z)
            for (var x = 0; x < Width; ++x)
                safe[z * Width + x] = sdf.Distance(Position.X + (x - Half) * Step,
                    Position.Z + (z - Half) * Step) > 0f;
        var holes = GeometryGridSampler.Trace(safe, Width, int.MaxValue, 1,
            (x, z) => new(Position.X + (x - Half - 0.5f) * Step, Position.Y,
                Position.Z + (z - Half - 0.5f) * Step));
        const double Scale = 1048576d;
        Path64 Path(IEnumerable<Vector3> points) => new(points.Select(p =>
            new Point64((p.X - Position.X) * Scale, (p.Z - Position.Z) * Scale)));
        var clipper = new Clipper64();
        clipper.AddSubject([Path(exterior.GetContours().Single())]);
        clipper.AddClip(new Paths64(holes.SelectMany(h => h.GetContours()).Select(Path)));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException($"StormbloodExtreme complement contours failed for {templateRef}.");
        return result.Select(p => (IReadOnlyList<Vector3>)p.Select(v =>
            new Vector3(Position.X + (float)(v.X / Scale), Position.Y,
                Position.Z + (float)(v.Y / Scale))).ToArray()).ToArray();
    }
}
