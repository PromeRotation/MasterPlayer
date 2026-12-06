using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NophicaMatronsBreath(IReadOnlyList<BozjaActor> blueSafe, IReadOnlyList<BozjaActor> goldSafe)
{
    private static readonly DonutTemplate shape = new(8, 50);
    internal List<SuperiorFlightAoe> Flowers { get; } = [];
    internal int NumCasts { get; private set; }
    internal IEnumerable<SuperiorFlightAoe> Visible => Flowers.Take(1);

    internal void Created(BozjaActor actor, DateTime now)
    {
        var safe = actor.Actor.Oid switch
        {
            0x1EB843 => blueSafe[0],
            0x1EB844 => goldSafe[0],
            _ => null,
        };
        // The source requires an actual first safe Actor. An absent entry
        // deliberately fails; the encounter must expose that load failure.
        if (safe != null) Flowers.Add(new(shape, safe.Actor.Position, 0, now.AddSeconds(11.1d)));
    }

    internal void Effect(uint action)
    {
        if (action is not (31776 or 31777)) return;
        ++NumCasts;
        if (Flowers.Count != 0) Flowers.RemoveAt(0);
    }
}
