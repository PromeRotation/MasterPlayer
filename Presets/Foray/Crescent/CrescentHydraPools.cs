using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentHydraPools
{
    internal readonly record struct Pool(Vector3 Origin, DateTime CreatedAt, DateTime ExpiresAt);
    private readonly List<Pool> pools = [];
    private readonly HashSet<uint> sequences = [];
    internal IReadOnlyList<Pool> Pools => pools;

    internal void Effect(BozjaActor actor, uint action, uint sequence, DateTime now, IGeometryShape arena)
    {
        if (action is not (0xB851 or 0xB859) || sequence != 0 && !sequences.Add(sequence)) return;
        Prune(now);
        var origin = actor.Actor.Position with { Y = 0 };
        var index = pools.FindIndex(pool =>
        {
            var delta = pool.Origin - origin;
            return delta.X * delta.X + delta.Z * delta.Z <= .75f * .75f;
        });
        var spill = action == 0xB851;
        var expiry = now.AddSeconds(spill ? 10.5d : 1.25d);
        if (index < 0)
        {
            if (spill || actor.Actor.Oid == 0x233C && arena.Contains(origin, 0))
                pools.Add(new(origin, now, expiry));
            return;
        }
        var pool = pools[index];
        pools[index] = pool with
        {
            CreatedAt = spill ? now : pool.CreatedAt,
            ExpiresAt = !spill || expiry > pool.ExpiresAt ? expiry : pool.ExpiresAt,
        };
    }

    internal void Prune(DateTime now) => pools.RemoveAll(pool => now > pool.ExpiresAt);

    internal IEnumerable<SuperiorFlightAoe> Visible(DateTime now)
    {
        Prune(now);
        foreach (var pool in pools)
            yield return new(new CircleTemplate(MathF.Min(7.5f,
                2.5f + (float)(now - pool.CreatedAt).TotalSeconds * .55f)), pool.Origin, 0, pool.CreatedAt);
    }
}
