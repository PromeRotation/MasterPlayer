using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class TturuhhetsoOrbGeometry(TturuhhetsoOrbTemplate template, Vector3 center) : GeometryShape(center)
{
    private const double SCALE = 1048576;
    private readonly RectangleGeometry exterior = new(center, 0, 200, 200);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
        => exterior.Contains(point, epsilon) && template.Distance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var cuts = new List<double> { 0, 1 };
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        Cut(start.X, dx, Position.X - 100 - epsilon);
        Cut(start.X, dx, Position.X + 100 + epsilon);
        Cut(start.Z, dz, Position.Z - 100 - epsilon);
        Cut(start.Z, dz, Position.Z + 100 + epsilon);
        foreach (var p in template.Centers)
        {
            Cut(start.X, dx, p.X - .5f + epsilon);
            Cut(start.X, dx, p.X + .5f - epsilon);
            Cut(start.Z, dz, p.Z - .5f + epsilon);
            Cut(start.Z, dz, p.Z + .5f - epsilon);
        }
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5)) return true;
        return false;

        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
        void Cut(double origin, double delta, double bound)
        {
            if (delta == 0) return;
            var t = (bound - origin) / delta;
            if (t > 0 && t < 1) cuts.Add(t);
        }
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= BuildContours();

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours()
    {
        var clipper = new Clipper64();
        clipper.AddSubject([Path(exterior.GetContours()[0])]);
        clipper.AddClip(new Paths64(template.Goals(Position.Y).Select(g => Path(g.GetContours()[0]))));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Orb collection complement contour failed.");
        return result.Select(path => (IReadOnlyList<Vector3>)path.Select(p =>
            new Vector3(Position.X + (float)(p.X / SCALE), Position.Y, Position.Z + (float)(p.Y / SCALE))).ToArray()).ToArray();

        Path64 Path(IReadOnlyList<Vector3> points) => new(points.Select(p =>
            new Point64((p.X - Position.X) * SCALE, (p.Z - Position.Z) * SCALE)));
    }
}
