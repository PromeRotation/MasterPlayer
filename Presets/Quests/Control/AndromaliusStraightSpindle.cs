using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class AndromaliusStraightSpindle
{
    private static readonly RayRectangleTemplate shape = RayRectangleTemplate.Symmetric(5, 51.08f);
    private readonly List<(ulong Caster, SuperiorFlightAoe Aoe)> pending = [];
    internal IEnumerable<SuperiorFlightAoe> Visible => pending.Take(3).Select(p => p.Aoe);
    internal int Count => pending.Count;

    internal void Start(ulong caster, uint action, Vector3 location, float rotation, DateTime activation)
    {
        if (action is not (31808 or 31809 or 33174)) return;
        pending.Add((caster, new(shape, location with { Y = 0 }, rotation, activation)));
        // Six is the source's publication boundary. Subsequent starts preserve
        // insertion order until consumption brings the count to six again.
        if (pending.Count == 6)
            pending.Sort((a, b) => a.Aoe.Activation.CompareTo(b.Aoe.Activation));
    }

    internal void Finish(ulong caster, uint action)
    {
        if (action is not (31808 or 31809 or 33174)) return;
        var index = pending.FindIndex(p => p.Caster == caster);
        if (index >= 0) pending.RemoveAt(index);
    }
}
