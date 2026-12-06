namespace MasterPlayer.Mechanics.Fates;

internal sealed class CrescentFateWaveSet(CrescentFateWaveLine right, CrescentFateWaveLine left, ulong source)
{
    internal readonly CrescentFateWaveLine Right = right;
    internal readonly CrescentFateWaveLine Left = left;
    internal readonly ulong Source = source;
    internal bool Started;
}
