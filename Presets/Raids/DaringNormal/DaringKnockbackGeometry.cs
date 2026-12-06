using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class DaringKnockbackGeometry(DaringKnockbackTemplate template, float y) : GeometryShape(template.Center with { Y = y })
{
    private readonly RectangleGeometry exterior = new(template.Center with { Y = y }, 0, 120, 120);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => exterior.Contains(point, epsilon) && template.Distance(point.X, point.Z) <= epsilon;
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= BuildContours();

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours()
    {
        const double SCALE = 1048576;
        Path64 Path(IEnumerable<Vector3> pts) => new(pts.Select(p =>
            new Point64((p.X - Position.X) * SCALE, (p.Z - Position.Z) * SCALE)));
        var safeSquare = new RectangleGeometry(template.Center - template.Displacement, 0,
            template.HalfWidth * 2f, template.HalfWidth * 2f);
        var clipper = new Clipper64 { PreserveCollinear = false };
        var safePoly = new Paths64 { Path(safeSquare.GetContours().Single()) };
        if (template.Origins.Length != 0)
        {
            clipper.AddSubject(safePoly);
            clipper.AddClip(new Paths64(template.Origins.Select(o =>
                Path(new CircleGeometry(o - template.Displacement, template.DangerRadius).GetContours(32).Single()))));
            var safeAfterCircles = new Paths64();
            if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, safeAfterCircles))
                throw new InvalidOperationException("Daring knockback safe difference failed.");
            safePoly = safeAfterCircles;
            clipper.Clear();
        }
        clipper.AddSubject([Path(exterior.GetContours().Single())]);
        clipper.AddClip(safePoly);
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Daring knockback complement contours failed.");
        return result.Select(p => (IReadOnlyList<Vector3>)p.Select(v =>
            new Vector3(Position.X + (float)(v.X / SCALE), y, Position.Z + (float)(v.Y / SCALE))).ToArray()).ToArray();
    }
}
