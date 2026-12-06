using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ForkedSwordspear
{
    private readonly List<(ulong Actor, Vector3 Origin, DateTime Activation)> casters = [];
    private readonly List<Vector3> order = [];
    private int resolved;
    internal IReadOnlyList<(ulong Actor, Vector3 Origin, DateTime Activation)> Casters => casters;

    internal void Start(ulong actor, uint action, Vector3 position, DateTime activation)
    {
        if (action == 49599) casters.Add((actor, position, activation));
    }

    internal void Finish(ulong actor, uint action)
    {
        if (action != 49599) return;
        var index = casters.FindIndex(c => c.Actor == actor);
        if (index < 0) return;
        casters.RemoveAt(index);
        ++resolved;
    }

    internal void Effect(uint action, Vector3 location)
    {
        if (action is 49596 or 49597) order.Add(location with { Y = 0 });
    }

    internal (Vector3 Center, float Rotation, DateTime Activation)? Guide(Vector3 center)
    {
        if (order.Count < 2) return null;
        var from = order[Math.Min(resolved, order.Count - 1)];
        Vector3 delta;
        if (resolved >= order.Count - 1)
        {
            if (casters.Count == 0) return null;
            delta = center - from;
            if (delta == default) return null;
        }
        else delta = order[resolved + 1] - from;
        return (from, MathF.Atan2(delta.X, delta.Z),
            resolved > 0 || casters.Count == 0 ? default : casters[0].Activation);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> Movements(Vector3 from)
    {
        foreach (var caster in casters)
        {
            var delta = from - caster.Origin;
            var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            if (length != 0) yield return (from, from + 24 * (delta * (1 / length)));
        }
    }
}
