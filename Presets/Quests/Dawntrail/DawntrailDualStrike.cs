using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// AFatherFirst and TheFeatOfBrotherhood have the same query-mutated queue.
// Only a second cone arrival sorts the pair; cross arrivals preserve order.
internal sealed class DawntrailDualStrike(uint[] cones, uint[] crosses)
{
    private static readonly FanTemplate cone = new(30, MathF.PI);
    private static readonly DungeonCrossTemplate cross = new(30, 4);
    internal List<SuperiorFlightAoe> Aoes { get; } = [];

    internal void Start(uint action, Vector3 location, float rotation, DateTime activation)
    {
        if (cones.Contains(action))
        {
            Aoes.Add(new(cone, location with { Y = 0 }, rotation, activation, false));
            if (Aoes.Count == 2 && Aoes[0].Activation > Aoes[1].Activation)
                (Aoes[0], Aoes[1]) = (Aoes[1], Aoes[0]);
        }
        else if (crosses.Contains(action))
            Aoes.Add(new(cross, location with { Y = 0 }, rotation, activation, false));
    }

    internal IReadOnlyList<SuperiorFlightAoe> Visible()
    {
        if (Aoes.Count != 0)
        {
            Aoes[0].Risky = true;
            if (Aoes.Count > 1) Aoes[0].Danger = true;
        }
        return Aoes;
    }

    internal void Finish(uint action)
    {
        if (Aoes.Count != 0 && (cones.Contains(action) || crosses.Contains(action))) Aoes.RemoveAt(0);
    }
}
