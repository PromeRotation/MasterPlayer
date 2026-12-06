using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentFireIceTraps
{
    internal List<SuperiorFlightAoe> Neutral { get; } = [];
    internal List<SuperiorFlightAoe> Fire { get; } = [];
    internal List<SuperiorFlightAoe> Ice { get; } = [];
    internal List<(Vector3 Position, bool IsFire)> Jesters { get; } = [];
    internal ulong FireMask { get; private set; }
    internal ulong IceMask { get; private set; }
    internal DateTime Activation { get; private set; }
    internal int NumCasts { get; private set; }
    private bool first = true;
    private static readonly GeometryTemplate small = new CircleTemplate(8);
    private static readonly GeometryTemplate big = new CircleTemplate(38);

    internal void Status(BozjaActor actor, ReplayStatus status, bool gain, int slot, DateTime now)
    {
        if (status.Id == 2193 && gain && actor.Actor.Oid == 0x46B6)
        {
            var fire = status.Param == 0x344;
            if (first) Add(DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), now.AddSeconds(10d), fire);
            Jesters.Add((actor.Actor.Position with { Y = 0 }, fire));
        }
        if (status.Id is not (4211 or 4212)) return;
        if (slot is >= 0 and < 64)
        {
            var mask = 1UL << slot;
            if (status.Id == 4211) FireMask = gain ? FireMask | mask : FireMask & ~mask;
            else IceMask = gain ? IceMask | mask : IceMask & ~mask;
        }
        if (gain) Activation = status.ExpiresAt;
    }

    private void Add(Vector3 position, DateTime activation, bool isFire)
    {
        Ice.Add(new(small, position, 0, activation));
        Fire.Add(new(small, position, 0, activation));
        Neutral.Add(new(small, position, 0, activation));
        (isFire ? Fire : Ice).Add(new(big, position, 0, activation));
    }

    internal void Start(BozjaActor actor)
    {
        var cast = actor.Cast!;
        if (cast.ActionId != 41254) return;
        var index = Jesters.FindIndex(j => MathF.Abs(j.Position.X - actor.Actor.Position.X) <= 1
            && MathF.Abs(j.Position.Z - actor.Actor.Position.Z) <= 1);
        if (index < 0) return;
        var entry = Jesters[index] with { Position = cast.Location with { Y = 0 } };
        Jesters[index] = entry;
        if (++NumCasts > 4) Add(entry.Position, Activation, entry.IsFire);
    }

    internal void Finish(uint action)
    {
        if (action is not (41250 or 41251)) return;
        Neutral.Clear();
        Fire.Clear();
        Ice.Clear();
        Jesters.Clear();
        NumCasts = 0;
        first = false;
    }

    internal IEnumerable<SuperiorFlightAoe> Visible(int slot)
    {
        var bit = slot is >= 0 and < 64 ? 1UL << slot : 0;
        return (FireMask & bit) != 0 ? Fire : (IceMask & bit) != 0 ? Ice : Neutral;
    }
}
