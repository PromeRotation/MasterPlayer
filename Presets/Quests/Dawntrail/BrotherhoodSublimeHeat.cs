using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class BrotherhoodSublimeHeat
{
    private static readonly CircleTemplate shape = new(10);
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal IEnumerable<SuperiorFlightAoe> Visible() => Aoes.Take(6);

    internal void Effect(uint action, Vector3 sourcePosition, DateTime now)
    {
        if (action == 37206) Aoes.Add(new(shape, sourcePosition with { Y = 0 }, 0, now.AddSeconds(7.5d)));
    }

    internal void Finish(uint action)
    {
        if (action == 37176 && Aoes.Count != 0) Aoes.RemoveAt(0);
    }
}
