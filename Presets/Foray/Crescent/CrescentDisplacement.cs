using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// The five native consumers retain their own lifecycle and event semantics.
internal sealed record CrescentDisplacement(Vector3 Origin, float Distance, DateTime Activation,
    GeometryTemplate Shape, float Rotation, ulong Actor, int Kind = 0);
