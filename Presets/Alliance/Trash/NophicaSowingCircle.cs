using System.Numerics;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NophicaSowingCircle
{
    internal List<BozjaExaflare> Lines { get; } = [];
    internal List<BozjaAoe> Aoes { get; } = [];
    internal List<string> Diagnostics { get; } = [];
    internal int NumCasts { get; private set; }
    private int version;
    private int lastVersion;
    private int lastCount;

    internal void Start(BozjaCast cast, ReplayCast spell, float actorRotation, DateTime activation)
    {
        if (spell.ActionId != 31764) return;
        var (sin, cos) = Math.SinCos(actorRotation);
        Lines.Add(new(cast with { Origin = spell.Location with { Y = 0 }, Rotation = 0, Activation = activation },
            5f * new Vector3((float)sin, 0, (float)cos), 10, 2, 1d));
    }

    internal void Finish(ulong source, ReplayCast spell, DateTime now)
    {
        if (spell.ActionId is not (31764 or 31765)) return;
        ++NumCasts;
        var position = spell.Location;
        var index = Lines.FindIndex(line => MathF.Abs(line.Cast.Origin.X - position.X) <= 1f
            && MathF.Abs(line.Cast.Origin.Z - position.Z) <= 1f);
        if (index < 0)
        {
            Diagnostics.Add($"Failed to find entry for {source:X}");
            return;
        }
        var line = Lines[index];
        line.Cast = line.Cast with { Origin = (position with { Y = 0 }) + line.Advance, Activation = now.AddSeconds(1d) };
        --line.Left;
        ++version;
        if (line.Left == 0) Lines.RemoveAt(index);
    }

    internal void Update(DateTime now, ref long serial)
    {
        if (lastCount == Lines.Count && lastVersion == version) return;
        Aoes.Clear();
        BozjaExaflarePublication.Publish(Lines, now, Aoes, ref serial);
        lastCount = Lines.Count;
        lastVersion = version;
    }
}
