using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ViperFervidPulse
{
    private readonly List<(Vector3 Origin, float Rotation, float Increment, DateTime Activation, int Remaining)> sequences = [];
    private static readonly DungeonCrossTemplate shape = new(50, 7);
    private const double INTERVAL = 2.9f;
    private int lastCount;
    private int lastVersion;
    internal int NumCasts { get; private set; }
    internal List<SuperiorFlightAoe> Aoes { get; } = [];

    internal void Start(uint action, Vector3 location, float rotation, DateTime activation)
    {
        if (action is 38723 or 38724 or 38725)
            sequences.Add((location with { Y = 0 }, rotation,
                (action == 38725 ? 22.5f : -22.5f) * (MathF.PI / 180f), activation, 5));
    }

    internal void Effect(uint action, DateTime now)
    {
        if (action is not (38723 or 38724 or 38725 or 38726)) return;
        ++NumCasts;
        if (sequences.Count == 0) return;
        var s = sequences[0];
        if (s.Remaining == 1) sequences.RemoveAt(0);
        else sequences[0] = (s.Origin, s.Rotation + s.Increment, s.Increment, now.AddSeconds(INTERVAL), s.Remaining - 1);
    }

    internal void Update(DateTime now)
    {
        if (lastCount == sequences.Count && lastVersion == NumCasts) return;
        lastCount = sequences.Count;
        lastVersion = NumCasts;
        Aoes.Clear();
        foreach (var s in sequences)
        {
            if (s.Remaining > 1)
                Aoes.Add(new(shape, s.Origin, s.Rotation + s.Increment,
                    (s.Activation > now ? s.Activation : now).AddSeconds(INTERVAL)));
            Aoes.Add(new(shape, s.Origin, s.Rotation, s.Activation) { Danger = s.Remaining > 1 });
        }
    }
}
