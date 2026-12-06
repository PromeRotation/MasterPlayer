using System.Numerics;

namespace MasterPlayer.Mechanics.Fates;

internal sealed class CrescentFateWaveLine(CrescentFateCast cast, Vector3 advance)
{
    internal CrescentFateCast Cast = cast;
    internal readonly Vector3 Advance = advance;
    internal int Left = 4;
}
