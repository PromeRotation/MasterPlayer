using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CompoundTransferAoe(GeometryTemplate shape, Vector3 origin, float rotation, DateTime activation)
{
    internal GeometryTemplate Shape { get; } = shape;
    // GenericTowers caches both distances at construction; EnergyCompression
    // subsequently moves Position without rebuilding those caches.
    internal Vector3 InitialOrigin { get; } = origin;
    internal Vector3 Origin { get; set; } = origin;
    internal float Rotation { get; set; } = rotation;
    internal DateTime Activation { get; set; } = activation;
}
