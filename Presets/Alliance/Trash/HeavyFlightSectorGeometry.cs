using System.Numerics;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

// Keep source SDF half planes for planning. The existing PT outline is only
// the finite contour representation; Check and SDF have different inner edges.
internal sealed class HeavyFlightSectorGeometry(BozjaZone zone, float y) : GeometryShape(zone.Origin with { Y = y })
{
    private readonly PtDonutSectorTemplate sector = (PtDonutSectorTemplate)zone.Shape!;
    private readonly IGeometryShape outline = zone.Shape!.Resolve(zone.Origin with { Y = y }, zone.Rotation, null);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => outline.GetBounds();
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => outline.GetContours(segments);
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
        => zone.Distance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var length = dx * dx + dz * dz;
        if (length == 0) return false;
        var x = (double)start.X - Position.X;
        var z = (double)start.Z - Position.Z;
        var cuts = new List<double> { 0, 1 };
        Circle(sector.Outer + epsilon);
        Circle(Math.Max(0, sector.Inner - epsilon));
        var half = sector.Angle * .5f;
        var a90 = 90f * (MathF.PI / 180f);
        var factor = half > MathF.PI * .5f ? -1f : 1f;
        Plane(zone.Rotation + half + a90);
        Plane(zone.Rotation - half - a90);
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5)) return true;
        return false;

        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
        void Add(double t) { if (t > 0 && t < 1) cuts.Add(t); }
        void Circle(double radius)
        {
            var b = x * dx + z * dz;
            var discriminant = b * b - length * (x * x + z * z - radius * radius);
            if (discriminant < 0) return;
            var root = Math.Sqrt(discriminant);
            Add((-b - root) / length);
            Add((-b + root) / length);
        }
        void Plane(float angle)
        {
            var (sin, cos) = Math.SinCos(angle);
            var nx = factor * (float)sin;
            var nz = factor * (float)cos;
            var denominator = dx * nx + dz * nz;
            if (denominator != 0) Add((epsilon / factor - x * nx - z * nz) / denominator);
        }
    }
}
