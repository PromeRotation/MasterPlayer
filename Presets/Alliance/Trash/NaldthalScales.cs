using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NaldthalScales
{
    internal List<(BozjaActor Actor, int Weight)> Weights { get; } = [];
    internal DateTime Activation { get; private set; }
    internal int NumCasts { get; private set; }
    private static readonly RayRectangleTemplate shape = RayRectangleTemplate.Symmetric(100, 50);

    internal void Gain(BozjaActor actor, uint status, uint extra)
    {
        if (status != 3558) return;
        var weight = extra switch { 0x1BD => 1, 0x1BC => 8, 0x1BB => 12, _ => 0 };
        if (weight != 0) Weights.Add((actor, weight));
    }

    internal void Start(uint action, DateTime activation)
    {
        if (action == 29576) Activation = activation;
    }

    internal void Effect(uint action)
    {
        if (action == 29561) ++NumCasts;
        if (action == 29576) Weights.Clear();
    }

    internal (int West, int East) Total(Vector3 center)
    {
        var west = 0;
        var east = 0;
        foreach (var (actor, weight) in Weights)
        {
            var delta = actor.Actor.Position - center;
            if (delta.X >= 0 && delta.X <= 50f && Math.Abs(delta.Z) <= 50f) east += weight;
            else west += weight;
        }
        return (west, east);
    }

    internal (SuperiorFlightAoe Aoe, bool SafeColor)? Visible(Vector3 center)
    {
        if (Weights.Count == 0) return null;
        var (west, east) = Total(center);
        return Math.Abs(west - east) < 3 ? null
            : (new SuperiorFlightAoe(shape, center, west > east ? MathF.PI / 2f : -MathF.PI / 2f, Activation, false), true);
    }

    internal string? Hint(Vector3 center)
    {
        if (Weights.Count == 0) return null;
        var (west, east) = Total(center);
        return Math.Abs(west - east) < 3
            ? $"Suggestion: Stay! (Total weight west: {west}, total weight east: {east})"
            : $"Suggestion: Move {(west > east ? "east" : "west")} (Total weight west: {west}, total weight east: {east})";
    }

    // Navigation is a separate, one-yalm-offset 30x60 safe rectangle.
    // Display remains the unshifted 50x100 half-arena with Risky=false.
    internal float? NavigationDistance(Vector3 center, Vector3 point)
    {
        if (Visible(center) == null) return null;
        var (west, east) = Total(center);
        var direction = west > east ? 1f : -1f;
        var along = (point.X - (center.X + direction)) * direction;
        var side = (point.Z - center.Z) * -direction;
        var front = along - 30f;
        var back = -along;
        var left = side - 30f;
        var right = -side - 30f;
        var parallel = front > back ? front : back;
        var orthogonal = left > right ? left : right;
        return parallel > orthogonal ? -parallel : -orthogonal;
    }

    internal void Clear()
    {
        Weights.Clear();
        Activation = default;
        NumCasts = 0;
    }
}
