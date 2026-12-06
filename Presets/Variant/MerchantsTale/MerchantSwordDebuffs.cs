namespace MasterPlayer.Mechanics.Bozja;

internal sealed class MerchantSwordDebuffs
{
    internal readonly uint[] Malefic = new uint[8];
    internal readonly uint[] Magnet = new uint[8];
    internal ulong Floating;
    private static readonly float[] CARDINALS =
        [-90.004f * (MathF.PI / 180f), -.003f * (MathF.PI / 180f), MathF.PI, 89.999f * (MathF.PI / 180f)];

    internal void Status(int slot, uint id, bool gain)
    {
        // These two source arrays deliberately throw on a non-party slot.
        // Floating instead follows BitMask's guarded 64-bit indexing.
        if (id is >= 4773 and <= 4784) Malefic[slot] = gain ? id : 0;
        else if (id is 4821 or 4822) Magnet[slot] = gain ? id : 0;
        else if (id == 4837 && (uint)slot < 64)
        {
            if (gain) Floating |= 1UL << slot;
            else Floating &= ~(1UL << slot);
        }
    }

    internal float[] Angles(int slot, bool unsafeSide = false)
    {
        if ((uint)slot >= 8) return [];
        var indices = Malefic[slot] switch
        {
            4773 => new[] { 3 },
            4774 => [0],
            4775 => [3, 0],
            4776 => [1],
            4777 => [1, 3],
            4778 => [1, 0],
            4780 => [2],
            4781 => [2, 3],
            4782 => [2, 0],
            4784 => [2, 1],
            _ => [],
        };
        return indices.Select(i => CARDINALS[unsafeSide ? i switch { 0 => 3, 3 => 0, 1 => 2, _ => 1 } : i]).ToArray();
    }

    internal float? UnyieldingAngle(int slot, bool northSouth)
    {
        if ((uint)slot >= 8) return null;
        var index = Malefic[slot] switch
        {
            4777 => northSouth ? 0 : 2,
            4781 => northSouth ? 0 : 1,
            4778 => northSouth ? 3 : 2,
            4782 => northSouth ? 3 : 1,
            _ => -1,
        };
        return index < 0 ? null : CARDINALS[index];
    }

    internal void Clear()
    {
        Array.Clear(Malefic);
        Array.Clear(Magnet);
        Floating = 0;
    }
}
