using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ViperConcentric(bool startsOutside)
{
    private readonly List<(Vector3 Origin, DateTime Activation, int Stage)> sequences = [];
    private static readonly CircleTemplate circle = new(12);
    private static readonly DonutTemplate donut = new(12, 60);
    private int lastCount;
    private int lastVersion;
    internal int NumCasts { get; private set; }
    internal List<SuperiorFlightAoe> Aoes { get; } = [];

    internal void Start(uint action, Vector3 location, DateTime activation)
    {
        if (action == (startsOutside ? 38795u : 38794u))
            sequences.Add((location with { Y = 0 }, activation, 0));
    }

    internal void Finish(uint action, Vector3 location, DateTime now)
    {
        if (sequences.Count == 0) return;
        var order = action == (startsOutside ? 38795u : 38794u) ? 0
            : action == (startsOutside ? 38719u : 38720u) ? 1 : -1;
        if (order < 0) return;
        ++NumCasts;
        var i = sequences.FindIndex(s => s.Stage == order
            && Math.Abs(s.Origin.X - location.X) <= 1f && Math.Abs(s.Origin.Z - location.Z) <= 1f);
        if (i < 0) return;
        var s = sequences[i];
        if (s.Stage == 1) sequences.RemoveAt(i);
        else sequences[i] = (s.Origin, now.AddSeconds(2.4d), 1);
    }

    internal void Update()
    {
        if (lastCount == sequences.Count && lastVersion == NumCasts) return;
        lastCount = sequences.Count;
        lastVersion = NumCasts;
        Aoes.Clear();
        foreach (var s in sequences)
        {
            GeometryTemplate shape = (s.Stage == 0) == startsOutside ? donut : circle;
            Aoes.Add(new(shape, s.Origin, 0, s.Activation));
        }
    }
}
