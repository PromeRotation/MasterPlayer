using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class DawntrailBurningSun
{
    private static readonly CircleTemplate small = new(4);
    private static readonly CircleTemplate large = new(6);
    internal List<SuperiorFlightAoe> Aoes { get; } = [];

    internal void Start(uint action, Vector3 location, DateTime activation)
    {
        if (action is 36409 or 36410)
            Aoes.Add(new(action == 36409 ? small : large, location with { Y = 0 }, 0, activation));
    }

    internal IReadOnlyList<SuperiorFlightAoe> Visible()
    {
        if (Aoes.Count > 9)
            for (var i = 0; i < 9; ++i) Aoes[i].Danger = true;
        return Aoes;
    }

    internal void Effect(uint action)
    {
        if (Aoes.Count != 0 && action is 36411 or 36412) Aoes.RemoveAt(0);
    }
}
