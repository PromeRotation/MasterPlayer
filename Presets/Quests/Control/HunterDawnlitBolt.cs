using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class HunterDawnlitBolt
{
    private static readonly CircleTemplate circle = new(6);
    internal List<SuperiorFlightAoe> Aoes { get; } = [];

    internal void Start(uint action, Vector3 location, DateTime activation)
    {
        if (action == 37051) Aoes.Add(new(circle, location with { Y = 0 }, 0, activation));
    }

    internal void Effect(uint action, Vector3 position)
    {
        if (action != 37052) return;
        var index = Aoes.FindIndex(a => Math.Abs(a.Origin.X - position.X) <= 1f
            && Math.Abs(a.Origin.Z - position.Z) <= 1f);
        if (index >= 0) Aoes.RemoveAt(index);
    }
}
