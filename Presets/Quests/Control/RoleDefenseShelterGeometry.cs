using System.Numerics;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Only the two role-defense cone/ring complements use this geometry. Boundary
// cuts retain the safe annular sector's hole when checking an entire segment.
internal sealed class RoleDefenseShelterGeometry(RoleDefenseShelterTemplate shelter, Vector3 center) : GeometryShape(center)
{
    private readonly CircleGeometry exterior = new(center, shelter.Radius + 1);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon)
        => exterior.Contains(point, epsilon) && shelter.Distance(point.X, point.Z) <= epsilon;
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => [exterior.GetContours(segments)[0], .. shelter.Interior.Shape!.Resolve(
            shelter.Interior.Origin with { Y = Position.Y }, shelter.Interior.Rotation, null).GetContours(segments)];

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var zone = shelter.Interior;
        var sector = zone.Shape as PtDonutSectorTemplate;
        var fan = zone.Shape as FanTemplate;
        if (sector == null && fan == null) throw new InvalidOperationException("Unsupported role-defense shelter.");
        var outer = sector?.Outer ?? fan!.Radius;
        var half = (sector?.Angle ?? fan!.AngleRadians) * .5f;
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var length = dx * dx + dz * dz;
        if (length == 0) return false;
        var x = (double)start.X - zone.Origin.X;
        var z = (double)start.Z - zone.Origin.Z;
        var cuts = new List<double> { 0, 1 };
        Circle(Position, shelter.Radius + 1 + epsilon);
        Circle(zone.Origin, Math.Max(0, outer - epsilon));
        if (sector != null) Circle(zone.Origin, Math.Max(0, sector.Inner + epsilon));
        var a90 = 90f * (MathF.PI / 180f);
        Plane(zone.Rotation + half + a90);
        Plane(zone.Rotation - half - a90);
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5)) return true;
        return false;

        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
        void Add(double t) { if (t > 0 && t < 1) cuts.Add(t); }
        void Circle(Vector3 origin, double radius)
        {
            var ox = (double)start.X - origin.X;
            var oz = (double)start.Z - origin.Z;
            var b = ox * dx + oz * dz;
            // Contains follows the source's float distance arithmetic. Even a
            // negative double discriminant can touch that float boundary.
            Add(-b / length);
            var discriminant = b * b - length * (ox * ox + oz * oz - radius * radius);
            if (discriminant < 0) return;
            var root = Math.Sqrt(discriminant);
            Add((-b - root) / length);
            Add((-b + root) / length);
        }
        void Plane(float angle)
        {
            var (sin, cos) = Math.SinCos(angle);
            var nx = (float)sin;
            var nz = (float)cos;
            var denominator = dx * nx + dz * nz;
            if (denominator != 0) Add((-epsilon - x * nx - z * nz) / denominator);
        }
    }
}
