using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class SuperiorFlightAoe(GeometryTemplate shape, Vector3 origin, float rotation, DateTime activation, bool risky = true)
{
    internal GeometryTemplate Shape { get; } = shape;
    internal Vector3 Origin { get; } = origin;
    internal float Rotation { get; } = rotation;
    internal DateTime Activation { get; } = activation;
    internal bool Risky { get; set; } = risky;
    internal bool Danger { get; set; }
}
