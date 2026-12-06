using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal readonly record struct CompoundKnockback(Vector3 Origin, float Distance, DateTime Activation, float? Direction = null);
