using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

// Source 0/1 classification is retained for the solver. Sampled publication
// outlines also supply rasterization candidates, which require exact Contains.
internal sealed class KnaveLungeGeometry(KnaveLungeTemplate template, float y) : GeometryShape(template.Center with { Y = y })
{
    private readonly RectangleGeometry exterior = new(template.Center with { Y = y }, 0, 64, 64);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
        => exterior.Contains(point, epsilon) && template.Distance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var cuts = new List<double> { 0, 1 };
        // Every branch transition is a line: ray t=0/60, wall endpoints,
        // or a projected impact rectangle edge. Partition before classifying.
        foreach (var (a, b) in template.Knockback.Walls)
        {
            var line = b - a;
            var d = template.Knockback.Direction;
            var denominator = d.X * line.Z - d.Z * line.X;
            if (denominator == 0)
            {
                Cut(p => (p.X - a.X) * line.Z - (p.Z - a.Z) * line.X);
                Cut(p => (p.X - a.X) * line.X + (p.Z - a.Z) * line.Z);
                Cut(p => (p.X - b.X) * line.X + (p.Z - b.Z) * line.Z);
                continue;
            }
            double Time(Vector3 p) => -(((double)p.X - a.X) * line.Z - ((double)p.Z - a.Z) * line.X) / denominator;
            double Along(Vector3 p) => (p.X + Time(p) * d.X - a.X) * line.X + (p.Z + Time(p) * d.Z - a.Z) * line.Z;
            Cut(Time);
            Cut(p => Time(p) - 60);
            Cut(Along);
            Cut(p => Along(p) - (line.X * line.X + line.Z * line.Z));
            if (template.ImpactOrigin is { } origin)
            {
                var direction = KnaveLunge.ToDirection(template.ImpactRotation);
                double Forward(Vector3 p) => (p.X + Time(p) * d.X - origin.X) * direction.X
                    + (p.Z + Time(p) * d.Z - origin.Z) * direction.Z;
                double Side(Vector3 p) => (p.X + Time(p) * d.X - origin.X) * direction.Z
                    - (p.Z + Time(p) * d.Z - origin.Z) * direction.X;
                Cut(Forward);
                Cut(p => Forward(p) - 61);
                Cut(p => Side(p) - 10);
                Cut(p => Side(p) + 10);
            }
        }
        Cut(p => p.X - Position.X - 32);
        Cut(p => p.X - Position.X + 32);
        Cut(p => p.Z - Position.Z - 32);
        Cut(p => p.Z - Position.Z + 32);
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5)) return true;
        return false;

        bool At(double t) => Contains(new((float)(start.X + ((double)end.X - start.X) * t), start.Y,
            (float)(start.Z + ((double)end.Z - start.Z) * t)), epsilon);
        void Cut(Func<Vector3, double> value)
        {
            var left = value(start);
            var right = value(end);
            var t = -left / (right - left);
            if (t > 0 && t < 1) cuts.Add(t);
        }
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= BuildContours();

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours()
    {
        const int WIDTH = 129;
        var safe = new bool[WIDTH * WIDTH];
        for (var z = 0; z < WIDTH; ++z)
            for (var x = 0; x < WIDTH; ++x)
                safe[z * WIDTH + x] = template.Distance(Position.X + (x - 64) * .5f, Position.Z + (z - 64) * .5f) > 0;
        var holes = GeometryGridSampler.Trace(safe, WIDTH, int.MaxValue, 1,
            (x, z) => new(Position.X + (x - 64 - .5f) * .5f, Position.Y, Position.Z + (z - 64 - .5f) * .5f));
        const double SCALE = 1048576;
        Path64 Path(IEnumerable<Vector3> points) => new(points.Select(p =>
            new Point64((p.X - Position.X) * SCALE, (p.Z - Position.Z) * SCALE)));
        var clipper = new Clipper64();
        clipper.AddSubject([Path(exterior.GetContours().Single())]);
        clipper.AddClip(new Paths64(holes.SelectMany(h => h.GetContours()).Select(Path)));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Knave knockback complement contour failed.");
        return result.Select(path => (IReadOnlyList<Vector3>)path.Select(p =>
            new Vector3(Position.X + (float)(p.X / SCALE), Position.Y, Position.Z + (float)(p.Y / SCALE))).ToArray()).ToArray();
    }
}
