using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class HaloneWillOfTheFury
{
    private static readonly GeometryTemplate[] shapes =
    [
        new DonutTemplate(24, 30), new DonutTemplate(18, 24),
        new DonutTemplate(12, 18), new DonutTemplate(6, 12), new CircleTemplate(6),
    ];
    internal List<(Vector3 Origin, int Stage, DateTime Activation)> Sequences { get; } = [];
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int NumCasts { get; private set; }
    private int lastCount;
    private int lastVersion;

    internal void Start(uint action, Vector3 location, DateTime activation)
    {
        if (action == 32094) Sequences.Add((location with { Y = 0 }, 0, activation));
    }

    internal void Finish(uint action, Vector3 location, DateTime now)
    {
        if (Sequences.Count == 0 || action is < 32094 or > 32098) return;
        var stage = (int)action - 32094;
        // ConcentricAOEs counts a recognized order before looking for a match.
        ++NumCasts;
        var index = Sequences.FindIndex(s => s.Stage == stage
            && MathF.Abs(s.Origin.X - location.X) <= 1f && MathF.Abs(s.Origin.Z - location.Z) <= 1f);
        if (index < 0) return;
        if (stage == 4) Sequences.RemoveAt(index);
        else Sequences[index] = (Sequences[index].Origin, stage + 1, now.AddSeconds(2d));
    }

    internal void Update()
    {
        // The source publishes the new stage only during component Update.
        if (lastCount == Sequences.Count && lastVersion == NumCasts) return;
        lastCount = Sequences.Count;
        lastVersion = NumCasts;
        Aoes.Clear();
        foreach (var sequence in Sequences)
            Aoes.Add(new(shapes[sequence.Stage], sequence.Origin, 0, sequence.Activation));
    }

    internal void Clear()
    {
        Sequences.Clear();
        Aoes.Clear();
        NumCasts = lastCount = lastVersion = 0;
    }
}
