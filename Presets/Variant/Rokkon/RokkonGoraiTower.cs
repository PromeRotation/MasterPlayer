using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record RokkonGoraiTower(long Generation, Vector3 Position, DateTime Activation, int Min = 1, int Max = 1)
{
    internal bool Inside(Vector3 point)
    {
        var x = point.X - Position.X;
        var z = point.Z - Position.Z;
        return x * x + z * z <= 16;
    }
}
