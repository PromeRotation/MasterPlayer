using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// The source's line-stack union accepts exactly one inverted rectangle.
// Keep that forbidden complement as one area instead of independent goals.
internal sealed class SuperiorFlightLineGeometry(BozjaSeekerStackTemplate lines, Vector3 center, float radius) : GeometryShape(center)
{
    private const double SCALE = 1048576;
    private readonly CircleGeometry exterior = new(center, radius + 1);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
        => exterior.Contains(point, epsilon) && lines.Distance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var cuts = new List<double> { 0, 1 };
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var length = dx * dx + dz * dz;
        if (length == 0) return false;
        var ox = (double)start.X - Position.X;
        var oz = (double)start.Z - Position.Z;
        var b = ox * dx + oz * dz;
        var r = radius + 1 + epsilon;
        var discriminant = b * b - length * (ox * ox + oz * oz - r * r);
        if (discriminant >= 0)
        {
            var root = Math.Sqrt(discriminant);
            Add((-b - root) / length);
            Add((-b + root) / length);
        }
        foreach (var line in lines.Lines)
        {
            var shape = (RayRectangleTemplate)line.Shape;
            var (sinD, cosD) = Math.SinCos(line.Rotation);
            var sin = (float)sinD; var cos = (float)cosD;
            var x = start.X - line.Origin.X;
            var z = start.Z - line.Origin.Z;
            var along = x * sin + z * cos;
            var side = x * cos - z * sin;
            var alongDelta = dx * sin + dz * cos;
            var sideDelta = dx * cos - dz * sin;
            foreach (var tolerance in new[] { -epsilon, epsilon })
            {
                Cross(along, alongDelta, -tolerance);
                Cross(along, alongDelta, shape.Length + tolerance);
                Cross(side, sideDelta, shape.MinLocalX - tolerance);
                Cross(side, sideDelta, shape.MaxLocalX + tolerance);
            }
        }
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5)) return true;
        return false;

        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
        void Cross(float value, double delta, float boundary)
        {
            if (delta != 0) Add((boundary - value) / delta);
        }
        void Add(double t)
        {
            if (t > 0 && t < 1) cuts.Add(t);
        }
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => segments == 64 ? contours ??= BuildContours(segments) : BuildContours(segments);

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours(int segments)
    {
        var candidates = new Paths64();
        foreach (var line in lines.Lines)
        {
            var shape = (RayRectangleTemplate)line.Shape;
            var (sinD, cosD) = Math.SinCos(line.Rotation);
            var forward = new Vector3((float)sinD, 0, (float)cosD);
            var side = new Vector3((float)cosD, 0, -(float)sinD);
            candidates.Add(Path([
                line.Origin + side * shape.MinLocalX,
                line.Origin + side * shape.MaxLocalX,
                line.Origin + side * shape.MaxLocalX + forward * shape.Length,
                line.Origin + side * shape.MinLocalX + forward * shape.Length,
            ]));
        }
        var safe = new Paths64();
        for (var i = 0; i < candidates.Count; ++i)
        {
            var clip = new Clipper64();
            clip.AddSubject([candidates[i]]);
            clip.AddClip(new Paths64(candidates.Where((_, j) => i != j)));
            var unique = new Paths64();
            if (!clip.Execute(ClipType.Difference, FillRule.NonZero, unique))
                throw new InvalidOperationException("Superior flight line candidate contours failed.");
            safe.AddRange(unique);
        }
        var outside = new Clipper64();
        outside.AddSubject([Path(exterior.GetContours(segments).Single())]);
        outside.AddClip(safe);
        var result = new Paths64();
        if (!outside.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Superior flight line complement contours failed.");
        return result.Select(path => (IReadOnlyList<Vector3>)path.Select(p =>
            new Vector3(Position.X + (float)(p.X / SCALE), Position.Y, Position.Z + (float)(p.Y / SCALE))).ToArray()).ToArray();

        Path64 Path(IEnumerable<Vector3> points) => new(points.Select(p =>
            new Point64((p.X - Position.X) * SCALE, (p.Z - Position.Z) * SCALE)));
    }
}
