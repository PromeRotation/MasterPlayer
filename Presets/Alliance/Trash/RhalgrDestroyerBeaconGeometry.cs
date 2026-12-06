using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

// Preserve the union of the narrow safe channels without sampling it away.
internal sealed class RhalgrDestroyerBeaconGeometry(RhalgrDestroyerBeaconTemplate template, Vector3 center) : GeometryShape(center)
{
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
        foreach (var target in template.Ends)
        {
            var delta = target - template.Origin;
            var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            if (!(length > 0f)) continue;
            var direction = delta * (1f / length);
            double Along(Vector3 p) => ((double)p.X - template.Origin.X) * direction.X
                + ((double)p.Z - template.Origin.Z) * direction.Z;
            double Side(Vector3 p) => ((double)p.X - template.Origin.X) * direction.Z
                - ((double)p.Z - template.Origin.Z) * direction.X;
            Cut(Along); Cut(p => Along(p) - length);
            Cut(p => Side(p) - .5); Cut(p => Side(p) + .5);
        }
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
        const double SCALE = 1048576;
        Path64 Path(IEnumerable<Vector3> points) => new(points.Select(p =>
            new Point64((p.X - Position.X) * SCALE, (p.Z - Position.Z) * SCALE)));
        var safe = new Paths64();
        foreach (var end in template.Ends)
        {
            var delta = end - template.Origin;
            var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            if (!(length > 0f)) continue;
            var direction = delta * (1f / length);
            var normal = new Vector3(direction.Z, 0, -direction.X) * .5f;
            safe.Add(Path([template.Origin - normal, end - normal, end + normal, template.Origin + normal]));
        }
        var clipper = new Clipper64();
        clipper.AddSubject([Path(exterior.GetContours().Single())]);
        clipper.AddClip(safe);
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Rhalgr beacon safe-channel contours failed.");
        return result.Select(path => (IReadOnlyList<Vector3>)path.Select(p =>
            new Vector3(Position.X + (float)(p.X / SCALE), Position.Y, Position.Z + (float)(p.Y / SCALE))).ToArray()).ToArray();
    }
}
