using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class WindurstKnockbackHelper
{
    private const float ApproxHitboxRadius = 0.499f;
    private const float MaxIntersectionError = 0.5f - ApproxHitboxRadius;

    internal static float RaySegment(Vector3 origin, Vector3 dir, Vector3 a, Vector3 b)
    {
        var dx = (double)b.X - a.X;
        var dz = (double)b.Z - a.Z;
        var qx = (double)a.X - origin.X;
        var qz = (double)a.Z - origin.Z;
        var denom = (double)dir.X * dz - (double)dir.Z * dx;
        if (Math.Abs(denom) <= 1e-12d)
            return float.MaxValue;
        var inv = 1d / denom;
        var t = (qx * dz - qz * dx) * inv;
        var u = (qx * dir.Z - qz * dir.X) * inv;
        return t >= 0d && u is >= 0d and <= 1d ? (float)t : float.MaxValue;
    }

    internal static (Vector3 From, Vector3 To) ResolveSafeWallMovement(
        Vector3 from,
        Vector3 dir,
        float distance,
        float hitboxRadius,
        IReadOnlyList<WindurstSafeWall> walls,
        Func<Vector3, Vector3, float> intersectArena)
    {
        var distanceToWall = float.MaxValue;
        for (var i = 0; i < walls.Count; ++i)
        {
            var wall = walls[i];
            var t = RaySegment(from, dir, wall.Vertex1, wall.Vertex2);
            if (t < distanceToWall && t <= distance)
                distanceToWall = t;
        }
        var hr = hitboxRadius < ApproxHitboxRadius ? 0.5f : hitboxRadius;
        var d = distanceToWall < float.MaxValue
            ? MathF.Min(distance, distanceToWall - Math.Clamp(hr - ApproxHitboxRadius, MaxIntersectionError, hr - ApproxHitboxRadius))
            : MathF.Min(distance, intersectArena(from, dir) + MaxIntersectionError);
        return (from, from + d * dir);
    }
}
