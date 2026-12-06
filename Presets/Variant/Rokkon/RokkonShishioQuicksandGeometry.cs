using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Preserve the inverted donut predicate when its dangerous interior fills the
// arena. The grid sampler deliberately drops mostly-filled complements.
internal sealed class RokkonShishioQuicksandGeometry(BozjaZone zone, Vector3 center, float radius) : GeometryShape(center)
{
    private const double SCALE = 1048576;
    private readonly CircleGeometry exterior = new(center, MathF.Sqrt(2) * radius + 1);
    private DonutTemplate Donut() => zone.Shape is MerchantSwordInvertedTemplate { Shape: DonutTemplate donut }
        ? donut : throw new InvalidOperationException("Expected MerchantSwordInvertedTemplate wrapping DonutTemplate.");
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => exterior.Contains(point, epsilon) && zone.Distance(point.X, point.Z) <= epsilon;

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
    {
        var donut = Donut();
        var clipper = new Clipper64();
        clipper.AddSubject([Circle(Position, exterior.Radius)]);
        var outer = Circle(zone.Origin, donut.OuterRadius);
        var inner = Circle(zone.Origin, donut.InnerRadius);
        inner.Reverse();
        clipper.AddClip([outer, inner]);
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Shishio quicksand complement contours failed.");
        return result.Select(p => (IReadOnlyList<Vector3>)p.Select(v =>
            new Vector3(Position.X + (float)(v.X / SCALE), Position.Y, Position.Z + (float)(v.Y / SCALE))).ToArray()).ToArray();

        Path64 Circle(Vector3 p, float r) => new(new CircleGeometry(p, r).GetContours(segments).Single()
            .Select(v => new Point64((v.X - Position.X) * SCALE, (v.Z - Position.Z) * SCALE)));
    }

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 1e-5f)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var length = dx * dx + dz * dz;
        if (length == 0) return false;
        var donut = Donut();
        var cuts = new List<double> { 0, 1 };
        Add(Position, exterior.Radius + epsilon);
        Add(zone.Origin, donut.InnerRadius + epsilon);
        Add(zone.Origin, Math.Max(0, donut.OuterRadius - epsilon));
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) / 2)) return true;
        return false;

        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
        void Add(Vector3 p, double r)
        {
            var x = (double)start.X - p.X;
            var z = (double)start.Z - p.Z;
            var b = x * dx + z * dz;
            var discriminant = b * b - length * (x * x + z * z - r * r);
            if (discriminant < 0) return;
            var root = Math.Sqrt(discriminant);
            foreach (var t in new[] { (-b - root) / length, (-b + root) / length })
                if (t is > 0 and < 1) cuts.Add(t);
        }
    }
}
