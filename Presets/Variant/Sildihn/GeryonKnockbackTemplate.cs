using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Source boolean shape distances deliberately return dangerous=0, safe=1.
// Intake uses the first matching strip; its AI projection does not stop at walls.
internal sealed record GeryonKnockbackTemplate(string Component, Vector3 Center, Vector3 Origin,
    Vector3[] Targets, BozjaCast[] Strips) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new GeryonKnockbackGeometry(new("", Component, default, this, Center, 0), position, 40);

    internal static Vector3 Normalized(Vector3 direction)
    {
        var length = MathF.Sqrt(direction.X * direction.X + direction.Z * direction.Z);
        if (!(length > 0)) return default;
        var inverse = 1f / length;
        return new(direction.X * inverse, 0, direction.Z * inverse);
    }

    internal static bool InRect(Vector3 point, Vector3 origin, Vector3 direction, float front, float halfWidth)
    {
        var offset = point - origin;
        var along = offset.X * direction.X + offset.Z * direction.Z;
        var across = offset.X * direction.Z - offset.Z * direction.X;
        return along >= 0 && along <= front && MathF.Abs(across) <= halfWidth;
    }

    internal float Distance(float x, float z)
    {
        var p = new Vector3(x, 0, z);
        if (Component == "Intake")
        {
            foreach (var strip in Strips)
            {
                var (sin, cos) = Math.SinCos(strip.Rotation);
                if (!InRect(p, strip.Origin, new((float)sin, 0, (float)cos), 40, 5)) continue;
                var to = p + 25 * Normalized(strip.Origin - p);
                return Targets.Any(t => InCircle(to, t, 6)) ? 1 : 0;
            }
            return 0;
        }
        if (Component == "Shockwave")
        {
            var to = p + new Vector3(p.X > Center.X ? 15 : -15, 0, 0);
            if (!(MathF.Abs(to.X - Center.X) <= 19 && MathF.Abs(to.Z - Center.Z) <= 19)) return 0;
            return Targets.Any(t => InCircle(to, t, 10)) ? 0 : 1;
        }
        var projected = p + 18 * Normalized(p - Origin);
        return InCircle(projected, Targets[0], 7) ? 1 : 0;
    }

    private static bool InCircle(Vector3 p, Vector3 center, float radius)
    {
        var d = p - center;
        return d.X * d.X + d.Z * d.Z <= radius * radius;
    }
}
