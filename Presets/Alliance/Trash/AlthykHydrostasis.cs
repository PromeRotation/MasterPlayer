using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class AlthykHydrostasis
{
    private readonly List<(Vector3 Origin, DateTime Activation)> sources = [];
    internal int NumCasts { get; private set; }
    internal bool Active => sources.Count == 3 || NumCasts > 0;
    internal IReadOnlyList<(Vector3 Origin, DateTime Activation)> Sources => Active ? sources : [];

    internal void Start(uint action, Vector3 origin, DateTime finish)
    {
        if (action is 31291 or 31292 or 31293 or 32698) Add(origin, finish);
    }

    internal void Finish(uint action)
    {
        if (action is not (31291 or 31292 or 31293 or 31294 or 32698)) return;
        ++NumCasts;
        if (sources.Count > 0) sources.RemoveAt(0);
    }

    internal void Tether(uint id, Vector3 origin, DateTime now)
    {
        if (id == 219) Add(origin, now.AddSeconds(12d));
    }

    private void Add(Vector3 origin, DateTime activation)
    {
        sources.Add((origin, activation));
        sources.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
    }

    internal IEnumerable<(Vector3 From, Vector3 To, DateTime Activation)> Movements(
        Vector3 position, Func<DateTime, bool> immune)
    {
        foreach (var source in Sources)
        {
            if (immune(source.Activation)) continue;
            var delta = position - source.Origin;
            var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            if (length <= 0) continue;
            var reciprocal = 1f / length;
            var destination = position + new Vector3(delta.X * reciprocal * 28, 0, delta.Z * reciprocal * 28);
            yield return (position, destination, source.Activation);
            position = destination;
        }
    }
}
