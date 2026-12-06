using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentHellwardBound
{
    private readonly List<SuperiorFlightAoe> lanes = [];
    private readonly HashSet<uint> sequences = [];
    private DateTime expires;
    internal bool Active(DateTime now) => now <= expires;

    internal void Start(BozjaActor actor, BozjaActor? primary, Vector3 center, DateTime activation)
    {
        if (!ReferenceEquals(actor, primary) || (actor.Cast!.ActionId & 0xFFFF) != 0xBCD7) return;
        lanes.Clear();
        sequences.Clear();
        var p = actor.Cast.Location - center;
        var left = new Vector3(p.Z, 0, -p.X);
        Vector3[] points = [center + p, center + left, center - left, center - p];
        var first = activation.AddSeconds(2.2d);
        for (var i = 0; i < 3; ++i)
        {
            var delta = points[i + 1] - points[i];
            var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            lanes.Add(new(RayRectangleTemplate.Symmetric(10, length), points[i] with { Y = 0 },
                MathF.Atan2(delta.X, delta.Z), first.AddSeconds(i * 2.2d)) { Danger = true });
        }
        expires = first.AddSeconds(2d * 2.2d + .9d);
    }

    internal void Effect(BozjaActor actor, BozjaActor? primary, uint action, uint sequence, DateTime now)
    {
        if (!ReferenceEquals(actor, primary) || (action & 0xFFFF) != 0xBCD8 || !Active(now)
            || sequence != 0 && !sequences.Add(sequence)) return;
        if (lanes.Count != 0) lanes.RemoveAt(0);
        if (lanes.Count == 0) expires = now.AddSeconds(.9d);
    }

    internal IEnumerable<SuperiorFlightAoe> Visible(DateTime now)
    {
        if (now > expires) lanes.Clear();
        foreach (var lane in lanes)
            if (now >= lane.Activation.AddSeconds(-2d) && now <= lane.Activation.AddSeconds(.5d))
            {
                yield return lane;
                yield break;
            }
    }
}
