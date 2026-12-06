using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

// Navigation follows the source SDTri half-planes. Rounded display vertices
// alone do not preserve its predicate at adjacent world-coordinate floats.
internal sealed class ThaliakTriangleNavigationGeometry : GeometryShape
{
    private readonly (Vector2 Origin, Vector2 Normal)[] planes;
    private readonly IGeometryShape display;

    internal ThaliakTriangleNavigationGeometry(ThaliakTriConeTemplate template, Vector3 origin, float rotation)
        : base(origin, rotation)
    {
        planes = template.Planes(origin, rotation);
        display = template.Resolve(origin, rotation, null);
    }

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => display.GetBounds();
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => display.GetContours(segments);

    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        var d1 = Distance(planes[0], point);
        var d2 = Distance(planes[1], point);
        var d3 = Distance(planes[2], point);
        var max = d1 > d2 ? d1 : d2;
        return (max > d3 ? max : d3) <= epsilon;
    }

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var lengthSquared = dx * dx + dz * dz;
        // SDTri rounds world subtraction and each dot product to binary32.
        // A rounded vertex can therefore touch a segment which misses the
        // corresponding real-valued intersection by less than one world ULP.
        foreach (var plane in planes)
        {
            var t = lengthSquared == 0 ? 0 : Math.Clamp(
                ((plane.Origin.X - (double)start.X) * dx + (plane.Origin.Y - (double)start.Z) * dz) / lengthSquared, 0, 1);
            if (At(t)) return true;
        }
        double enter = 0;
        double leave = 1;
        var outsideParallel = false;
        foreach (var plane in planes)
        {
            var distance = ((double)start.X - plane.Origin.X) * plane.Normal.X
                + ((double)start.Z - plane.Origin.Y) * plane.Normal.Y - epsilon;
            var delta = ((double)end.X - start.X) * plane.Normal.X + ((double)end.Z - start.Z) * plane.Normal.Y;
            if (delta == 0)
            {
                if (distance > 0) outsideParallel = true;
                continue;
            }
            var t = -distance / delta;
            if (t is >= 0 and <= 1 && At(t)) return true;
            if (delta < 0) enter = Math.Max(enter, t);
            else leave = Math.Min(leave, t);
        }
        return !outsideParallel && enter <= leave;

        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
    }

    private static float Distance((Vector2 Origin, Vector2 Normal) plane, Vector3 point)
        => plane.Normal.X * (point.X - plane.Origin.X) + plane.Normal.Y * (point.Z - plane.Origin.Y);
}
