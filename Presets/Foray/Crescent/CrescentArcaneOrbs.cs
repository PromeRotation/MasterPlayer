using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentArcaneOrbs
{
    private readonly List<SuperiorFlightAoe> pending = [];
    internal int NumCasts { get; private set; }
    internal int Count => pending.Count;
    internal IEnumerable<SuperiorFlightAoe> Visible => pending.Skip(NumCasts).Take(32);
    internal void Add(Vector3 location, DateTime now)
        => pending.Add(new(new CircleTemplate(6), location with { Y = 0 }, 0, now.AddSeconds(8.2d)));
    internal void Reset()
    {
        pending.Clear();
        NumCasts = 0;
    }
    internal void Effect()
    {
        // Empty-list effects still advance the cursor; only exactly 48 resets.
        if (++NumCasts == 48) Reset();
    }
}
