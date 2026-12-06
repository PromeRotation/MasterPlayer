using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class MightiestNeedleGun
{
    private readonly List<SuperiorFlightAoe> pending = [];

    internal IReadOnlyList<SuperiorFlightAoe> Visible
    {
        get
        {
            if (pending.Count != 0) pending[0].Risky = true;
            return pending;
        }
    }

    internal void Start(uint action, Vector3 location, float rotation, DateTime activation)
    {
        var halfAngle = action switch
        {
            38619 or 38711 => 135f,
            38618 or 38712 => 45f,
            _ => 0,
        };
        if (halfAngle == 0) return;
        pending.Add(new(new FanTemplate(40, 2f * (halfAngle * (MathF.PI / 180f))),
            location with { Y = 0 }, rotation, activation, false) { Danger = pending.Count == 0 });
        // Only the second insertion can swap. Query promotes Risky in place;
        // neither promotion nor swapping reassigns the sticky color.
        if (pending.Count == 2 && pending[0].Activation > pending[1].Activation)
            (pending[0], pending[1]) = (pending[1], pending[0]);
    }

    internal void Finish(uint action)
    {
        if (pending.Count != 0 && action is 38619 or 38711 or 38618 or 38712)
            pending.RemoveAt(0);
    }
}
