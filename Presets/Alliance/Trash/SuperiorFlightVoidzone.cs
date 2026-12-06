using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// The two A22 voidzones have the same source lifecycle, with independent
// parameters and lists. Cast predictions follow the original caster's current
// cast; event predictions freeze positions until a real ground actor consumes.
internal sealed class SuperiorFlightVoidzone(uint action, uint groundOid, float radius, double spawnDelay, bool includeAllGrounds = false)
{
    private readonly List<(BozjaActor Caster, DateTime At)> casts = [];
    private readonly List<SuperiorFlightAoe> events = [];
    private List<BozjaActor>? grounds;
    private readonly CircleTemplate shape = new(radius);
    internal string? Error { get; private set; }
    internal int CastCount => casts.Count;
    internal int EventCount => events.Count;
    internal int NumCasts { get; private set; }

    internal void Start(uint aid, BozjaActor caster, DateTime activation)
    {
        if (aid == action) casts.Add((caster, activation));
    }

    internal void Finish(uint aid, ulong caster)
    {
        if (aid != action) return;
        var index = casts.FindIndex(p => p.Caster.Actor.Id == caster);
        if (index >= 0) casts.RemoveAt(index);
    }

    internal void Effect(uint aid, Vector3 targetPosition, DateTime now)
    {
        if (aid != action) return;
        ++NumCasts;
        events.Add(new(shape, targetPosition, 0, now.AddSeconds(spawnDelay)));
    }

    internal void Created(BozjaActor actor)
    {
        if (actor.Actor.Oid == groundOid) grounds?.Add(actor);
    }

    internal void Destroyed(BozjaActor actor) => grounds?.Remove(actor);

    private IEnumerable<BozjaActor> Grounds(IEnumerable<BozjaActor> actors)
    {
        grounds ??= actors.Where(a => a.Actor.Oid == groundOid).ToList();
        return includeAllGrounds ? grounds : grounds.Where(a => a.Actor.EventState != 7);
    }

    internal void Update(IEnumerable<BozjaActor> actors)
    {
        if (events.Count == 0) return;
        foreach (var ground in Grounds(actors))
        {
            var index = events.FindIndex(p => BozjaEncounter.DistanceSquared(p.Origin, ground.Actor.Position) <= 4);
            if (index >= 0) events.RemoveAt(index);
        }
    }

    internal SuperiorFlightAoe[] Visible(IReadOnlyDictionary<ulong, BozjaActor> actors)
    {
        Error = null;
        var result = new List<SuperiorFlightAoe>();
        foreach (var prediction in casts)
        {
            if (prediction.Caster.RawCast is not { } cast)
            {
                // The source dereferences this original caster and throws.
                // Keep its residual state and expose the failure to the owner;
                // no timeout, replacement caster, or fallback position.
                Error = $"Voidzone {action} original caster {prediction.Caster.Actor.Id:X} has no current CastInfo";
                return [];
            }
            var target = actors.GetValueOrDefault(cast.TargetId);
            result.Add(new(shape, target?.Actor.Position ?? cast.Location, 0, prediction.At));
        }
        result.AddRange(events);
        foreach (var ground in Grounds(actors.Values))
            result.Add(new(shape, DungeonEncounter.QuantizedDungeonPosition(ground.Actor.Position), 0, default));
        return result.ToArray();
    }

    internal void Clear()
    {
        casts.Clear();
        events.Clear();
        grounds = null;
        Error = null;
        NumCasts = 0;
    }
}
