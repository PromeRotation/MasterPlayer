using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentHuntPredictions
{
    internal List<SuperiorFlightAoe> Rays { get; } = [];
    internal List<SuperiorFlightAoe> Pulses { get; } = [];
    private static readonly Vector3 arenaCenter = new(636, 0, -54);
    private static readonly GeometryTemplate ray = RayRectangleTemplate.Symmetric(12, 28);
    private static readonly GeometryTemplate pulse = new CircleTemplate(13);

    internal void Tether(BozjaActor? target, Vector3 center, DateTime now)
    {
        if (target == null) return;
        var delta = target.Actor.Position - arenaCenter;
        Rays.Add(new(ray, center, MathF.Atan2(delta.X, delta.Z) + 200f * (MathF.PI / 180f), now.AddSeconds(5.2d)));
    }

    internal void Status(BozjaActor actor, DateTime now)
    {
        var delta = actor.Actor.Position - arenaCenter;
        var angle = (delta.X * delta.X + delta.Z * delta.Z < 225 ? 280f : 150f) * (MathF.PI / 180f);
        var (facingX, facingZ) = Math.SinCos(actor.Actor.Rotation);
        if (-delta.Z * (float)facingX + delta.X * (float)facingZ > 0) angle = -angle;
        var (sin, cos) = Math.SinCos(angle);
        var position = arenaCenter + new Vector3(delta.X * (float)cos + delta.Z * (float)sin, 0,
            delta.Z * (float)cos - delta.X * (float)sin);
        Pulses.Add(new(pulse, position, 0, now.AddSeconds(5.2d)));
    }

    internal void Effect(uint action)
    {
        if (action == 41402) Rays.Clear();
        if (action == 41403) Pulses.Clear();
    }
}
