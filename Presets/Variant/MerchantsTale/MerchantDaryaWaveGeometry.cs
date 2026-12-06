using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class MerchantDaryaWaveGeometry(MerchantDaryaWaveTemplate template, float y) : GeometryShape(template.Center with { Y = y })
{
    private const double SCALE = 1048576;
    private readonly RectangleGeometry exterior = new(template.Center with { Y = y }, 0, 80, 80);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 0)
        => exterior.Contains(point, epsilon) && template.Check(point);

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 0)
        => Contains(start, epsilon) || Contains(end, epsilon)
            || template.Balls.Any(p => new CircleGeometry(p - template.Direction, 5).IntersectsSegment(start, end, epsilon));

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
    {
        var safe = new Clipper64();
        safe.AddSubject(Paths(new RectangleGeometry(Position - template.Direction, 0, 40, 40).GetContours(segments)));
        foreach (var ball in template.Balls)
            safe.AddClip(Paths(new CircleGeometry(ball - template.Direction with { Y = y }, 5).GetContours(segments)));
        var allowed = new Paths64();
        if (!safe.Execute(ClipType.Difference, FillRule.NonZero, allowed)) throw new InvalidOperationException("Darya wave safe contour failed.");
        var danger = new Clipper64();
        danger.AddSubject(Paths(exterior.GetContours(segments)));
        danger.AddClip(allowed);
        var result = new Paths64();
        if (!danger.Execute(ClipType.Difference, FillRule.NonZero, result)) throw new InvalidOperationException("Darya wave danger contour failed.");
        return result.Select(path => (IReadOnlyList<Vector3>)path.Select(p => new Vector3((float)(p.X / SCALE), y, (float)(p.Y / SCALE))).ToArray()).ToArray();
    }

    private static Paths64 Paths(IReadOnlyList<IReadOnlyList<Vector3>> contours)
        => new(contours.Select(c => new Path64(c.Select(p => new Point64(p.X * SCALE, p.Z * SCALE)))));
}
