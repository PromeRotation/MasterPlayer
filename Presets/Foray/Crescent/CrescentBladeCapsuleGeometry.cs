using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentBladeCapsuleGeometry(CrescentBladeCapsuleTemplate capsule, float height) : GeometryShape(capsule.Origin with { Y = height })
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override bool Contains(Vector3 point, float epsilon = 0) => capsule.Distance(point.X, point.Z) <= epsilon;
    public override GeometryBounds GetBounds()
        => GeometryBounds.FromPoints([
            Position - new Vector3(4.5f, 0, 4.5f), Position + new Vector3(4.5f, 0, 4.5f),
            Position + new Vector3(capsule.Direction.X * 8 - 4.5f, 0, capsule.Direction.Y * 8 - 4.5f),
            Position + new Vector3(capsule.Direction.X * 8 + 4.5f, 0, capsule.Direction.Y * 8 + 4.5f)]);

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 0)
    {
        // On each projection interval the squared distance is quadratic.
        // Evaluate its endpoints and minimum using the original float SDF.
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var p = (start.X - (double)Position.X) * capsule.Direction.X + (start.Z - (double)Position.Z) * capsule.Direction.Y;
        var d = dx * capsule.Direction.X + dz * capsule.Direction.Y;
        var breaks = new List<double> { 0, 1 };
        if (d != 0)
            foreach (var t in new[] { -p / d, (8 - p) / d })
                if (t > 0 && t < 1) breaks.Add(t);
        breaks.Sort();
        for (var i = 1; i < breaks.Count; ++i)
        {
            var a = breaks[i - 1];
            var b = breaks[i];
            var projection = p + d * ((a + b) * .5d);
            var slope = projection is > 0 and < 8 ? d : 0;
            var offset = projection <= 0 ? 0 : projection >= 8 ? 8 : p;
            var ux = start.X - (double)Position.X - offset * capsule.Direction.X;
            var uz = start.Z - (double)Position.Z - offset * capsule.Direction.Y;
            var vx = dx - slope * capsule.Direction.X;
            var vz = dz - slope * capsule.Direction.Y;
            var norm = vx * vx + vz * vz;
            var t = norm == 0 ? a : Math.Clamp(-(ux * vx + uz * vz) / norm, a, b);
            if (Hit(a) || Hit(t) || Hit(b)) return true;
        }
        return false;
        bool Hit(double t) => capsule.Distance((float)(start.X + dx * t), (float)(start.Z + dz * t)) <= epsilon;
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => new BozjaCapsuleTemplate(4.5f, 8).Resolve(Position,
            MathF.Atan2(capsule.Direction.X, capsule.Direction.Y), null).GetContours(segments);
}
