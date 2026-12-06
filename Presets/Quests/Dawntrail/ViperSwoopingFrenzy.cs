using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ViperSwoopingFrenzy
{
    private static readonly CircleTemplate shape = new(15);
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal IEnumerable<SuperiorFlightAoe> Visible() => Aoes.Take(3);

    internal void Start(uint action, Vector3 location, DateTime activation)
    {
        location.Y = 0;
        // WPos.AlmostEqual compares each axis independently, including its boundary.
        if (action == 38728 || action == 38730 && !Aoes.Any(a =>
            Math.Abs(a.Origin.X - location.X) <= 1f && Math.Abs(a.Origin.Z - location.Z) <= 1f))
            Aoes.Add(new(shape, location, 0, activation));
    }

    internal void Effect(uint action)
    {
        if (action is 38728 or 38729 && Aoes.Count != 0) Aoes.RemoveAt(0);
    }
}
