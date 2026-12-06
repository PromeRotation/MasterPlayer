using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class FalseIdolExaflareLine(Vector3 next, Vector3 advance, DateTime activation, int left)
{
    internal Vector3 Next = next;
    internal readonly Vector3 Advance = advance;
    internal DateTime Activation = activation;
    internal int Left = left;
}
