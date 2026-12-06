using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class WindurstArenaHelper
{
    internal static Vector3 Direction(float radians)
    {
        var (sin, cos) = Math.SinCos(radians);
        return new((float)sin, 0f, (float)cos);
    }

    internal static Vector2[] RotatedRectContour(Vector3 center, float halfWidth, float halfHeight, float rotation)
    {
        var (sin, cos) = Math.SinCos(rotation);
        var fx = (float)sin;
        var fz = (float)cos;
        var rx = (float)cos;
        var rz = -(float)sin;
        return
        [
            new(center.X + halfHeight * fx + halfWidth * rx, center.Z + halfHeight * fz + halfWidth * rz),
            new(center.X + halfHeight * fx - halfWidth * rx, center.Z + halfHeight * fz - halfWidth * rz),
            new(center.X - halfHeight * fx - halfWidth * rx, center.Z - halfHeight * fz - halfWidth * rz),
            new(center.X - halfHeight * fx + halfWidth * rx, center.Z - halfHeight * fz + halfWidth * rz),
        ];
    }

    internal static LocalPolygonTemplate TriConeShape(float sideLength, float halfAngleRadians)
    {
        var x = MathF.Sin(halfAngleRadians) * sideLength;
        var y = -MathF.Cos(halfAngleRadians) * sideLength;
        return new([Vector2.Zero, new(-x, y), new(x, y)]);
    }

    internal static float IntersectRectBounds(Vector3 offset, Vector3 dir, float halfWidth, float halfHeight)
    {
        var tx = float.MaxValue;
        if (dir.X > 1e-6f) tx = (halfWidth - offset.X) / dir.X;
        else if (dir.X < -1e-6f) tx = (-halfWidth - offset.X) / dir.X;
        var tz = float.MaxValue;
        if (dir.Z > 1e-6f) tz = (halfHeight - offset.Z) / dir.Z;
        else if (dir.Z < -1e-6f) tz = (-halfHeight - offset.Z) / dir.Z;
        return MathF.Min(tx, tz);
    }

    internal static float IntersectCircleBounds(Vector3 offset, Vector3 dir, float radius)
    {
        var b = 2f * (offset.X * dir.X + offset.Z * dir.Z);
        var c = offset.X * offset.X + offset.Z * offset.Z - radius * radius;
        var d = b * b - 4f * c;
        if (d < 0f) return 0f;
        var sq = MathF.Sqrt(d);
        return MathF.Max((-b + sq) * .5f, 0f);
    }
}
