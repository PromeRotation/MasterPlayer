using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record GoraiBorderTemplate(Vector3 Center) : GeometryTemplate
{
    private static readonly Vector2[][] CONTOURS =
    [
        [new(23, 23), new(-23, 23), new(-23, -23), new(23, -23)],
        [new(-20, -20), new(-20, 20), new(20, 20), new(20, -20)],
    ];
    private static readonly Vector2[][] TRIANGLES = DungeonPolygonFill.Create(CONTOURS);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new PolygonRegionGeometry(Center with { Y = position.Y }, [CONTOURS[0]], [CONTOURS[1]], TRIANGLES);

    internal bool Check(Vector3 point)
    {
        var x = MathF.Abs(point.X - Center.X);
        var z = MathF.Abs(point.Z - Center.Z);
        return x <= 23 && z <= 23 && (x >= 20 || z >= 20);
    }

    internal float Distance(float x, float z)
    {
        if (Check(new(x, 0, z))) return 0;
        var squared = float.MaxValue;
        var cellX = MathF.Floor(x * .2f);
        var cellZ = MathF.Floor(z * .2f);
        foreach (var contour in CONTOURS)
            for (var i = 0; i < contour.Length; ++i)
            {
                var previous = contour[(i + contour.Length - 1) % contour.Length];
                var current = contour[i];
                var ax = Center.X + previous.X;
                var az = Center.Z + previous.Y;
                var dx = current.X - previous.X;
                var dz = current.Y - previous.Y;
                if (cellX < MathF.Floor(Math.Min(ax, ax + dx) * .2f) || cellX > MathF.Floor(Math.Max(ax, ax + dx) * .2f)
                    || cellZ < MathF.Floor(Math.Min(az, az + dz) * .2f) || cellZ > MathF.Floor(Math.Max(az, az + dz) * .2f)) continue;
                var t = Math.Clamp(((x - ax) * dx + (z - az) * dz) * (1f / (dx * dx + dz * dz + 1e-8f)), 0, 1);
                var ex = x - (ax + t * dx);
                var ez = z - (az + t * dz);
                var next = ex * ex + ez * ez;
                if (next < squared) squared = next;
            }
        return MathF.Sqrt(squared);
    }
}
