using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class AlthykRiftNavigationGeometry : GeometryShape
{
    private readonly AlthykRiftTemplate rift;
    private readonly RectangleGeometry exterior;
    private readonly IReadOnlyList<IReadOnlyList<Vector3>> contours;

    internal AlthykRiftNavigationGeometry(AlthykRiftTemplate rift, Vector3 center, float radius) : base(center)
    {
        this.rift = rift;
        exterior = new(center, 0, 2 * radius + 2, 2 * radius + 2);
        var original = rift.Resolve(center, 0, null).GetContours();
        if (!rift.Inverted) contours = original;
        else
        {
            const double SCALE = 1048576;
            var clipper = new Clipper64();
            clipper.AddSubject(new Paths64(exterior.GetContours().Select(Path)));
            clipper.AddClip(new Paths64(original.Select(Path)));
            var result = new Paths64();
            if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
                throw new InvalidOperationException("Althyk inverted rift navigation contours failed.");
            contours = result.Select(p => (IReadOnlyList<Vector3>)p.Select(v =>
                new Vector3(center.X + (float)(v.X / SCALE), center.Y, center.Z + (float)(v.Y / SCALE))).ToArray()).ToArray();
            Path64 Path(IReadOnlyList<Vector3> points)
                => new(points.Select(p => new Point64((p.X - center.X) * SCALE, (p.Z - center.Z) * SCALE)));
        }
    }

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => exterior.Contains(point, epsilon) && rift.Distance(point.X, point.Z) <= epsilon;
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => contours;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 1e-5f)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var cuts = new List<double> { 0, 1 };
        foreach (var contour in contours)
            for (var i = 0; i < contour.Count; ++i)
            {
                var a = contour[i];
                var b = contour[(i + 1) % contour.Count];
                var ex = (double)b.X - a.X;
                var ez = (double)b.Z - a.Z;
                var denominator = dx * ez - dz * ex;
                if (denominator == 0) continue;
                var ax = (double)a.X - start.X;
                var az = (double)a.Z - start.Z;
                var t = (ax * ez - az * ex) / denominator;
                var u = (ax * dz - az * dx) / denominator;
                if (t is > 0 and < 1 && u is >= 0 and <= 1) cuts.Add(t);
            }
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5)) return true;
        return false;
        bool At(double t)
            => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
    }
}
