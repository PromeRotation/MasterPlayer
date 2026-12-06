using System.Numerics;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class KnaveLunge
{
    private const float APPROX_HITBOX = .499f;
    private const float INTERSECTION_ERROR = .5f - APPROX_HITBOX;
    internal Vector3 Origin { get; }
    internal float Rotation { get; }
    internal DateTime Activation { get; }
    internal (Vector3 A, Vector3 B)[] Walls { get; }
    internal Vector3 Direction { get; }

    internal KnaveLunge(Vector3 origin, float rotation, DateTime activation, IReadOnlyList<Vector3> squares, Vector3 center)
    {
        Origin = origin with { Y = 0 };
        Rotation = rotation;
        Activation = activation;
        Direction = ToDirection(rotation);
        var degrees = rotation * (180f / MathF.PI);
        var (a, b) = (int)degrees switch { -90 => (3, 0), 180 => (2, 3), 0 => (0, 1), _ => (1, 2) };
        var rounded = (MathF.Round(degrees / 90f) * 90f) * MathConstants.DegToRad;
        var dir = -.5f * ToDirection(rounded);
        var adjusted = center + dir;
        Walls = squares.Select(s =>
        {
            var contour = KnaveArena.SquareContour(s, center);
            return (contour[a] + adjusted, contour[b] + adjusted);
        }).ToArray();
    }

    internal Vector3 Landing(Vector3 start, float hitbox, Func<Vector3, Vector3, float> arenaRay)
    {
        var from = start with { Y = 0 };
        var distance = 60f;
        if (Walls.Length != 0)
        {
            var nearest = float.MaxValue;
            foreach (var (a, b) in Walls)
            {
                var t = RaySegment(from, Direction, a, b);
                if (t < nearest && t <= 60f) nearest = t;
            }
            var radius = hitbox < APPROX_HITBOX ? .5f : hitbox;
            distance = nearest < float.MaxValue
                ? Math.Min(distance, nearest - Math.Clamp(radius - APPROX_HITBOX, INTERSECTION_ERROR, radius - APPROX_HITBOX))
                : Math.Min(distance, arenaRay(from, Direction) + INTERSECTION_ERROR);
        }
        return from + distance * Direction;
    }

    // AI uses the first intersected wall in insertion order, independently of
    // the nearest-wall movement path. The boolean source SDF returns 0 or 1.
    internal float Distance(Vector3 point, Vector3? rectOrigin = null, float rectRotation = 0)
    {
        foreach (var (a, b) in Walls)
        {
            var t = RaySegment(point, Direction, a, b);
            if (t >= 60f) continue;
            if (rectOrigin is { } origin)
            {
                var p = point + t * Direction - origin;
                var dir = ToDirection(rectRotation);
                var forward = p.X * dir.X + p.Z * dir.Z;
                var side = p.X * dir.Z - p.Z * dir.X;
                if (forward >= 0 && forward <= 61f && Math.Abs(side) <= 10f) return 0;
            }
            return 1;
        }
        return 0;
    }

    internal static Vector3 ToDirection(float angle)
    {
        var (sin, cos) = Math.SinCos(angle);
        return new((float)sin, 0, (float)cos);
    }

    internal static float RaySegment(Vector3 origin, Vector3 direction, Vector3 a, Vector3 b)
    {
        var line = b - a;
        var normalX = line.Z;
        var normalZ = -line.X;
        var ddn = direction.X * normalX + direction.Z * normalZ;
        var delta = origin - a;
        var odn = delta.X * normalX + delta.Z * normalZ;
        if (ddn == 0)
        {
            if (odn != 0) return float.MaxValue;
        }
        var t = ddn == 0 ? 0 : -odn / ddn;
        if (t < 0 || t == float.MaxValue) return float.MaxValue;
        var p = origin + t * direction;
        var offset = p - a;
        var u = line.X * offset.X + line.Z * offset.Z;
        return u >= 0 && u <= line.X * line.X + line.Z * line.Z ? t : float.MaxValue;
    }
}
