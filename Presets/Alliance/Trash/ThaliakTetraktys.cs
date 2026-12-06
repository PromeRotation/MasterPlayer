using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ThaliakTetraktys
{
    private static readonly ThaliakTriConeTemplate small = new(16);
    private static readonly ThaliakTriConeTemplate large = new(32);
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int NumCasts { get; private set; }

    internal void Map(byte index, uint state, DateTime now)
    {
        if (state != 0x00020001) return;
        void Add(float x, float z, float degrees, bool big = false)
            => Aoes.Add(new(big ? large : small, DungeonEncounter.QuantizedDungeonPosition(new(x, 0, z)),
                degrees * MathConstants.DegToRad, now.AddSeconds(3.8d)));
        switch (index)
        {
            case 5: Add(-945, 948.5f, -.003f); Add(-937, 934.644f, -.003f); Add(-945, 921, -.003f); break;
            case 6: Add(-937, 962.356f, 179.995f); Add(-961, 948.5f, -.003f); Add(-953, 934.644f, -.003f); break;
            case 7: Add(-929, 948.5f, -.003f); Add(-953, 962.356f, -180); Add(-945, 948.5f, -180); break;
            case 0xE: Add(-945, 921, -.003f, true); break;
            case 0xF: Add(-953, 934.644f, -.003f, true); break;
            case 0x10: Add(-937, 934.644f, -.003f, true); break;
        }
    }

    internal void Effect(uint action)
    {
        if (action is not (35018 or 35019)) return;
        ++NumCasts;
        if (Aoes.Count > 0) Aoes.RemoveAt(0);
    }
}
