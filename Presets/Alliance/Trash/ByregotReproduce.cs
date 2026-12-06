using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ByregotReproduce
{
    internal List<BozjaExaflare> Lines { get; } = [];
    internal IReadOnlyList<BozjaAoe> Aoes => published;
    internal int NumCasts { get; private set; }
    private readonly List<BozjaAoe> published = [];
    private long serial;
    private int version, lastVersion, lastCount;

    internal void Start(uint action, BozjaActor actor, BozjaRule rule, DateTime activation)
    {
        if (action is not (29037 or 28749)) return;
        var fast = action == 29037;
        Lines.Add(new(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0, activation),
            new(-8.5f, 0, 0), 6, fast ? 5 : 2, fast ? .6f : 1.4f));
    }

    internal void Effect(uint action, ulong source, Vector3 position, DateTime now, Action<string> report)
    {
        if (action is not (29037 or 28749 or 29038 or 28750)) return;
        ++NumCasts;
        for (var i = 0; i < Lines.Count; ++i)
        {
            var line = Lines[i];
            if (!(MathF.Abs(line.Cast.Origin.X - position.X) <= 1 && MathF.Abs(line.Cast.Origin.Z - position.Z) <= 1)) continue;
            line.Cast = line.Cast with { Origin = (position with { Y = 0 }) + line.Advance, Activation = now.AddSeconds(line.Interval) };
            if (--line.Left == 0) Lines.RemoveAt(i);
            ++version;
            return;
        }
        report($"Failed to find entry for {source:X}");
    }

    internal void Update(DateTime now)
    {
        if (lastCount == Lines.Count && lastVersion == version) return;
        published.Clear();
        BozjaExaflarePublication.Publish(Lines, now, published, ref serial);
        lastCount = Lines.Count;
        lastVersion = version;
    }

    internal void Clear()
    {
        Lines.Clear();
        published.Clear();
        NumCasts = version = lastVersion = lastCount = 0;
        serial = 0;
    }
}
