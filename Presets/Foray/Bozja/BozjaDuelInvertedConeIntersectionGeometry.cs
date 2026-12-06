using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class BozjaDuelInvertedConeIntersectionGeometry(BozjaDuelInvertedConeIntersectionTemplate template, float y)
    : GeometryShape(template.Center with { Y = y })
{
    private readonly RectangleGeometry exterior = new(template.Center with { Y = y }, 0f,
        template.SampleRadius * 2f + 20f, template.SampleRadius * 2f + 20f);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
        => template.Distance(point.X, point.Z) <= epsilon;

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
    {
        if (contours != null)
            return contours;
        const double scale = 1048576d;
        var clipper = new Clipper64();
        clipper.AddSubject(new Paths64(exterior.GetContours(segments).Select(Path)));
        for (var i = 0; i < template.Cones.Length; ++i)
        {
            var c = template.Cones[i];
            var fan = new FanGeometry(c.Origin with { Y = Position.Y }, c.Rotation, c.Radius, c.HalfAngleRadians * 2f);
            clipper.AddClip(new Paths64(fan.GetContours(segments).Select(Path)));
        }
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Bozja duel inverted cone intersection contours failed.");
        contours = result.Select(p => (IReadOnlyList<Vector3>)p.Select(v =>
            new Vector3(Position.X + (float)(v.X / scale), Position.Y, Position.Z + (float)(v.Y / scale))).ToArray()).ToArray();
        return contours;

        Path64 Path(IReadOnlyList<Vector3> points) => new(points.Select(p => new Point64((p.X - Position.X) * scale, (p.Z - Position.Z) * scale)));
    }
}
