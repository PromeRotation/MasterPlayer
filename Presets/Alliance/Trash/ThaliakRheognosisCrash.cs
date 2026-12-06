using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ThaliakRheognosisCrash
{
    internal List<BozjaExaflare> Lines { get; } = [];
    internal List<BozjaAoe> Aoes { get; } = [];
    internal List<string> Diagnostics { get; } = [];
    internal int NumCasts { get; private set; }
    private int version;
    private int lastVersion;
    private int lastCount;

    internal void Map(byte index, uint state, BozjaCast cast, Vector3 center, DateTime now, ref long serial)
    {
        if (index > 1 || state is not (0x01000001 or 0x02000001)) return;
        var west = index == 0;
        var south = west == (state == 0x01000001);
        var start = center + new Vector3(west ? -24 : 24, 0, south ? 12 : -12);
        var rotation = (west ? 90f : -90f) * (MathF.PI / 180f);
        var (sin, cos) = Math.SinCos(rotation);
        Lines.Add(new(cast with { Generation = ++serial, Origin = start, Rotation = rotation, Activation = now.AddSeconds(4d) },
            10f * new Vector3((float)sin, 0, (float)cos), 5, 5, .2d));
    }

    internal void Effect(uint action, ulong source, Vector3 position, DateTime now)
    {
        if (action != 35016) return;
        ++NumCasts;
        var index = Lines.FindIndex(l => MathF.Abs(l.Cast.Origin.X - position.X) <= 1f
            && MathF.Abs(l.Cast.Origin.Z - position.Z) <= 1f);
        if (index < 0)
        {
            Diagnostics.Add($"Failed to find entry for {source:X}");
            return;
        }
        var line = Lines[index];
        line.Cast = line.Cast with { Origin = (position with { Y = 0 }) + line.Advance, Activation = now.AddSeconds(.2d) };
        --line.Left;
        ++version;
        if (line.Left == 0) Lines.RemoveAt(index);
    }

    internal void Update(DateTime now, ref long serial)
    {
        if (lastCount == Lines.Count && lastVersion == version) return;
        Aoes.Clear();
        BozjaExaflarePublication.Publish(Lines, now, Aoes, ref serial);
        // Both future and imminent entries use source Colors.AOE.
        for (var i = 0; i < Aoes.Count; ++i) Aoes[i] = Aoes[i] with { Danger = false };
        lastCount = Lines.Count;
        lastVersion = version;
    }
}
