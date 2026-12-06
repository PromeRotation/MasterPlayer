using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class WindurstInvertedConeGeometry(WindurstInvertedConeTemplate template, float y)
    : GeometryShape(template.Origin with { Y = y })
{
    private readonly CircleGeometry exterior = new(template.Origin with { Y = y }, template.Radius + 30f);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => exterior.Contains(point, epsilon) && template.Distance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 1e-5f)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon))
            return true;
        var samples = new List<double> { 0d, 1d };
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var ox = (double)start.X - template.Origin.X;
        var oz = (double)start.Z - template.Origin.Z;
        AddCircleCuts(template.Radius);
        AddCircleCuts(exterior.Radius + epsilon);
        AddRayCut(template.Rotation + template.HalfAngleRadians);
        AddRayCut(template.Rotation - template.HalfAngleRadians);
        samples.Sort();
        for (var i = 1; i < samples.Count; ++i)
        {
            var mid = (samples[i - 1] + samples[i]) * .5d;
            if (At(samples[i]) || At(mid))
                return true;
        }
        return false;

        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);

        void AddCircleCuts(double r)
        {
            foreach (var t in CompoundKnockbackGeometry.Roots([ox * ox + oz * oz - r * r, 2d * (ox * dx + oz * dz), dx * dx + dz * dz]))
                if (t is > 0d and < 1d)
                    samples.Add(t);
        }

        void AddRayCut(float angle)
        {
            var (sin, cos) = Math.SinCos(angle);
            var denom = dx * cos - dz * sin;
            if (Math.Abs(denom) <= 1e-12d)
                return;
            var t = (ox * cos - oz * sin) / (-denom);
            if (t is > 0d and < 1d)
                samples.Add(t);
        }
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
    {
        if (contours != null)
            return contours;
        const double scale = 1048576d;
        var clipper = new Clipper64();
        clipper.AddSubject(new Paths64(exterior.GetContours(segments).Select(Path)));
        var fan = new FanGeometry(template.Origin with { Y = Position.Y }, template.Rotation, template.Radius, template.HalfAngleRadians * 2f);
        clipper.AddClip(new Paths64(fan.GetContours(segments).Select(Path)));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Windurst inverted cone contours failed.");
        contours = result.Select(p => (IReadOnlyList<Vector3>)p.Select(v =>
            new Vector3(Position.X + (float)(v.X / scale), Position.Y, Position.Z + (float)(v.Y / scale))).ToArray()).ToArray();
        return contours;

        Path64 Path(IReadOnlyList<Vector3> points) => new(points.Select(p => new Point64((p.X - Position.X) * scale, (p.Z - Position.Z) * scale)));
    }
}
