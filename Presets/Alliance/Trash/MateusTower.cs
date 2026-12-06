using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record MateusTower(long Generation, Vector3 Position, float Radius, int Soakers, DateTime Activation)
{
    internal bool Inside(Vector3 position)
    {
        var x = position.X - Position.X;
        var z = position.Z - Position.Z;
        return x * x + z * z <= Radius * Radius;
    }
}
