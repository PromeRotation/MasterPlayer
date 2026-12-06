namespace MasterPlayer.Mechanics.Bozja;

internal sealed record BozjaTetherParameters(uint Good, uint Bad, double Delay, float MinimumDistance, float HalfWidth, uint EnemyOid = 0)
{
    internal static readonly BozjaTetherParameters Cavalry = new(1, 57, 5d, 15, 2);
}
