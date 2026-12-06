using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record AegisCannonAoe(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation);
