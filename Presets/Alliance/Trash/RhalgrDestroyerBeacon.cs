using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class RhalgrDestroyerBeacon(Vector3 origin, DateTime activation)
{
    private const float APPROX_HITBOX = .499f;
    private const float INTERSECTION_ERROR = .5f - APPROX_HITBOX;
    internal Vector3 Origin { get; } = origin with { Y = 0 };
    internal DateTime Activation { get; } = activation;
    internal static readonly (Vector3 A, Vector3 B)[] Walls =
    [
        (new(9.09f, 0, 293.91f), new(3.31f, 0, 297.2f)),
        (new(-6.23f, 0, 304.72f), new(-13.9f, 0, 303.98f)),
        (new(-22.35f, 0, 306.16f), new(-31.3f, 0, 304.94f)),
        (new(-40.96f, 0, 300.2f), new(-49.39f, 0, 296.73f)),
    ];

    // IgnoreImmunes is part of this component's source contract.
    internal Vector3? Landing(Vector3 start, float hitbox, Func<Vector3, Vector3, float> arenaRay)
    {
        var from = start with { Y = 0 };
        var delta = from - Origin;
        if (delta == Vector3.Zero) return null;
        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        if (!(length > 0f)) return null;
        var direction = delta * (1f / length);
        var distance = Math.Min(50f, arenaRay(from, direction) + INTERSECTION_ERROR);
        var nearest = float.MaxValue;
        foreach (var (a, b) in Walls)
        {
            var t = KnaveLunge.RaySegment(from, direction, a, b);
            if (t < nearest && t <= 50f) nearest = t;
        }
        var radius = hitbox < APPROX_HITBOX ? .5f : hitbox;
        distance = nearest < float.MaxValue
            ? Math.Min(distance, nearest - Math.Clamp(radius - APPROX_HITBOX, INTERSECTION_ERROR, radius - APPROX_HITBOX))
            : Math.Min(distance, arenaRay(from, direction) + INTERSECTION_ERROR);
        return from + distance * direction;
    }

    internal RhalgrDestroyerBeaconTemplate Navigation(IReadOnlyList<Vector3> orbs)
    {
        var first = Origin.Z == 268.5f ? new Vector3(6.3f, 0, 295.7f) : new Vector3(-27, 0, 305.7f);
        var second = Origin.Z == 268.5f ? new Vector3(-10, 0, 304.2f) : new Vector3(-45, 0, 298.7f);
        if (orbs.Count == 0) return new(Origin, [first, second]);
        var delta = first - Origin;
        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        var direction = delta * (1f / length);
        var normal = new Vector3(direction.Z, 0, -direction.X);
        var blocked = orbs.Any(p =>
        {
            var offset = p - Origin;
            var along = offset.X * direction.X + offset.Z * direction.Z;
            var side = offset.X * normal.X + offset.Z * normal.Z;
            return along >= 0 && along <= length && Math.Abs(side) <= 5f;
        });
        return new(Origin, [blocked ? second : first]);
    }
}
