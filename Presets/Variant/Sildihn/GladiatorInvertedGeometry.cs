using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class GladiatorInvertedGeometry(BozjaZone zone, Vector3 center, float radius) : GeometryShape(center)
{
    private readonly CircleGeometry exterior = new(center, MathF.Sqrt(2) * radius + 1);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => exterior.Contains(point, epsilon) && zone.Distance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 1e-5f)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var inverse = (MerchantSwordInvertedTemplate)zone.Shape!;
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var cuts = new List<double> { 0, 1 };
        Circle(Position, exterior.Radius + epsilon);
        if (inverse.Shape is CircleTemplate circle) Circle(inverse.Origin, circle.Radius);
        else if (inverse.Shape is RectangleTemplate rectangle)
        {
            var (sin, cos) = Math.SinCos(inverse.Rotation);
            var x = (double)start.X - inverse.Origin.X;
            var z = (double)start.Z - inverse.Origin.Z;
            Cut(x * sin + z * cos, dx * sin + dz * cos, rectangle.Length * .5f);
            Cut(x * cos - z * sin, dx * cos - dz * sin, rectangle.Width * .5f);
        }
        else if (inverse.Shape is RayRectangleTemplate ray)
        {
            var (sin, cos) = Math.SinCos(inverse.Rotation);
            var x = (double)start.X - inverse.Origin.X;
            var z = (double)start.Z - inverse.Origin.Z;
            var along0 = x * sin + z * cos;
            var dAlong = dx * sin + dz * cos;
            if (dAlong != 0)
            {
                foreach (var t in new[] { -along0 / dAlong, (ray.Length - along0) / dAlong })
                    if (t is > 0 and < 1) cuts.Add(t);
            }
            Cut(x * cos - z * sin - (ray.MinLocalX + ray.MaxLocalX) * .5d, dx * cos - dz * sin, (ray.MaxLocalX - ray.MinLocalX) * .5d);
        }
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5)) return true;
        return false;
        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
        void Cut(double a, double speed, double extent)
        {
            if (speed == 0) return;
            foreach (var t in new[] { (-extent - a) / speed, (extent - a) / speed })
                if (t is > 0 and < 1) cuts.Add(t);
        }
        void Circle(Vector3 origin, double r)
        {
            var x = (double)start.X - origin.X;
            var z = (double)start.Z - origin.Z;
            cuts.AddRange(CompoundKnockbackGeometry.Roots([x * x + z * z - r * r, 2 * (x * dx + z * dz), dx * dx + dz * dz]));
        }
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
    {
        const double SCALE = 1048576;
        var inverse = (MerchantSwordInvertedTemplate)zone.Shape!;
        var clipper = new Clipper64();
        clipper.AddSubject(new Paths64(exterior.GetContours(segments).Select(Path)));
        clipper.AddClip(new Paths64(inverse.Shape.Resolve(inverse.Origin with { Y = Position.Y }, inverse.Rotation, null)
            .GetContours(segments).Select(Path)));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Gladiator inverted area contours failed.");
        return result.Select(p => (IReadOnlyList<Vector3>)p.Select(v =>
            new Vector3(Position.X + (float)(v.X / SCALE), Position.Y, Position.Z + (float)(v.Y / SCALE))).ToArray()).ToArray();
        Path64 Path(IReadOnlyList<Vector3> points) => new(points.Select(p => new Point64((p.X - Position.X) * SCALE, (p.Z - Position.Z) * SCALE)));
    }
}
