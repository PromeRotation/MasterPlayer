using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record FalseIdolKnockback(Vector3 Origin, DateTime Activation, (Vector3 A, Vector3 B)[] Walls)
{
    internal Vector3? Landing(Vector3 start, float hitbox, Func<Vector3, Vector3, float> arenaRay)
    {
        var from = start with { Y = 0 };
        var direction = Normalize(from - Origin);
        if (direction == default) return null;
        var distance = 35f;
        if (Walls.Length != 0)
        {
            var nearest = float.MaxValue;
            foreach (var (a, b) in Walls)
            {
                var t = KnaveLunge.RaySegment(from, direction, a, b);
                if (t < nearest && t <= 35f) nearest = t;
            }
            var radius = hitbox < .499f ? .5f : hitbox;
            distance = nearest < float.MaxValue
                ? Math.Min(distance, nearest - Math.Clamp(radius - .499f, .5f - .499f, radius - .499f))
                : Math.Min(distance, arenaRay(from, direction) + (.5f - .499f));
        }
        return from + distance * direction;
    }

    internal static Vector3 Normalize(Vector3 delta)
    {
        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        if (!(length > 0)) return default;
        var reciprocal = 1f / length;
        return new(delta.X * reciprocal, 0, delta.Z * reciprocal);
    }
}
