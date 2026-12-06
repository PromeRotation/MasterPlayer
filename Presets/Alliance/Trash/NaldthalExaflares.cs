using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NaldthalExaflares
{
    internal List<BozjaExaflare> Lines { get; } = [];
    internal List<BozjaAoe> Aoes { get; } = [];
    internal List<string> Diagnostics { get; } = [];
    internal int NumCasts { get; private set; }
    private int version;
    private int lastVersion;
    private int lastCount;

    internal void Start(BozjaCast cast, Vector3 casterPosition, Vector3 center, ref long serial)
    {
        if (cast.Action is not (29634 or 29637)) return;
        var (sin, cos) = Math.SinCos(cast.Rotation);
        var direction = new Vector3((float)sin, 0, (float)cos);
        var offset = casterPosition - center;
        var outer = offset.X * offset.X + offset.Z * offset.Z > 500f;
        var forwardGeneration = ++serial;
        var backwardGeneration = ++serial;
        AddLine(direction, forwardGeneration);
        AddLine(-direction, backwardGeneration);

        void AddLine(Vector3 ray, long generation)
        {
            var halfB = offset.X * ray.X + offset.Z * ray.Z;
            var halfDSq = halfB * halfB - (offset.X * offset.X + offset.Z * offset.Z) + 34.98f * 34.98f;
            var t = halfDSq < 0 ? float.MaxValue : -halfB + MathF.Sqrt(halfDSq);
            if (!(t >= 0)) t = float.MaxValue;
            // The integer cast precedes division in the source, including its
            // zero/negative counts for unusual inputs. Do not clamp or dedup.
            var left = outer ? 1 : (int)t / 6;
            Lines.Add(new(cast with { Generation = generation, Origin = casterPosition with { Y = 0 }, Rotation = 0 }, 6f * ray, left, 5, 1.5d));
        }
    }

    internal void Effect(uint action, Vector3 casterPosition, float casterRotation, DateTime now)
    {
        if (action is not (29634 or 29637 or 29635 or 29638)) return;
        var (sin, cos) = Math.SinCos(casterRotation);
        var direction = new Vector3((float)sin, 0, (float)cos);
        Advance(direction);
        if (action is 29634 or 29637) Advance(-direction);
        ++NumCasts;

        void Advance(Vector3 ray)
        {
            var index = Lines.FindIndex(l => Math.Abs(l.Cast.Origin.X - casterPosition.X) <= 1f
                && Math.Abs(l.Cast.Origin.Z - casterPosition.Z) <= 1f
                && l.Advance.X * ray.X + l.Advance.Z * ray.Z > 5f);
            if (index < 0)
            {
                Diagnostics.Add($"Failed to find entry at {casterPosition} / {ray}");
                return;
            }
            var line = Lines[index];
            line.Cast = line.Cast with { Origin = (casterPosition with { Y = 0 }) + line.Advance, Activation = now.AddSeconds(1.5d) };
            --line.Left;
            ++version;
            if (line.Left == 0) Lines.RemoveAt(index);
        }
    }

    internal void Update(DateTime now, ref long serial)
    {
        if (lastCount == Lines.Count && lastVersion == version) return;
        Aoes.Clear();
        BozjaExaflarePublication.Publish(Lines, now, Aoes, ref serial);
        lastCount = Lines.Count;
        lastVersion = version;
    }

    internal void Clear()
    {
        Lines.Clear();
        Aoes.Clear();
        Diagnostics.Clear();
        NumCasts = version = lastVersion = lastCount = 0;
    }
}
