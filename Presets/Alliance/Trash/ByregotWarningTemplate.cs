using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record ByregotWarningTemplate(AllianceArenaGeometry Geometry) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => Geometry.AtHeight(position.Y);

    internal float Distance(float x, float z)
    {
        if (Geometry.Contains(new(x, 0, z), 0)) return 0;
        var minimum = float.MaxValue;
        var cellX = MathF.Floor(x * .2f);
        var cellZ = MathF.Floor(z * .2f);
        foreach (var points in Geometry.RelativeContours)
        {
            for (var i = 0; i < points.Length; ++i)
            {
                var previous = points[(i + points.Length - 1) % points.Length];
                var b = points[i];
                // Source edges retain the local delta before translating their start.
                // Subtracting rounded world endpoints changes sloping-edge distances.
                var a = new Vector2(Geometry.Position.X + previous.X, Geometry.Position.Z + previous.Y);
                var dx = b.X - previous.X;
                var dz = b.Y - previous.Y;
                if (cellX < MathF.Floor(Math.Min(a.X, a.X + dx) * .2f)
                    || cellX > MathF.Floor(Math.Max(a.X, a.X + dx) * .2f)
                    || cellZ < MathF.Floor(Math.Min(a.Y, a.Y + dz) * .2f)
                    || cellZ > MathF.Floor(Math.Max(a.Y, a.Y + dz) * .2f)) continue;
                var t = Math.Clamp(((x - a.X) * dx + (z - a.Y) * dz) * (1f / (dx * dx + dz * dz + 1e-8f)), 0, 1);
                var ex = x - (a.X + t * dx);
                var ez = z - (a.Y + t * dz);
                minimum = Math.Min(minimum, ex * ex + ez * ez);
            }
        }
        return MathF.Sqrt(minimum);
    }
}
