using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

// The original fixed-direction projection is a boolean complement. Preserve its
// point and segment predicate even when the forbidden area covers most of the arena.
internal sealed class SilkieWashGeometry(SilkieWashTemplate template, float y) : GeometryShape(template.Center with { Y = y })
{
    private readonly RectangleGeometry exterior = new(template.Center with { Y = y }, 0, 64, 64);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => exterior.Contains(point, epsilon) && template.Distance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 1e-5f)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var cuts = new List<double> { 0, 1 };
        Cut(start.X - Position.X, end.X - start.X, 32);
        Cut(start.Z - Position.Z, end.Z - start.Z, 32);
        Cut(start.X + template.Displacement.X - Position.X, end.X - start.X, 19);
        Cut(start.Z + template.Displacement.Z - Position.Z, end.Z - start.Z, 19);
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (Contains(Vector3.Lerp(start, end, (float)cuts[i]), epsilon)
                || Contains(Vector3.Lerp(start, end, (float)((cuts[i - 1] + cuts[i]) * .5)), epsilon)) return true;
        return false;

        void Cut(double a, double velocity, double extent)
        {
            if (velocity == 0) return;
            foreach (var t in new[] { (-extent - a) / velocity, (extent - a) / velocity })
                if (t is > 0 and < 1) cuts.Add(t);
        }
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
    {
        const double SCALE = 1048576;
        Path64 Path(IGeometryShape shape) => new(shape.GetContours().Single()
            .Select(p => new Point64((p.X - Position.X) * SCALE, (p.Z - Position.Z) * SCALE)));
        var clipper = new Clipper64();
        clipper.AddSubject([Path(exterior)]);
        clipper.AddClip([Path(new RectangleGeometry(Position - template.Displacement, 0, 38, 38))]);
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Silkie WashOut complement contours failed.");
        return result.Select(p => (IReadOnlyList<Vector3>)p.Select(v => new Vector3(
            Position.X + (float)(v.X / SCALE), Position.Y, Position.Z + (float)(v.Y / SCALE))).ToArray()).ToArray();
    }
}
