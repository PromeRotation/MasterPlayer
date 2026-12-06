using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentCompany
{
    internal CrescentLockedAoeQueue Rects { get; } = new(1d);
    internal CrescentLockedAoeQueue Crushers { get; } = new(double.PositiveInfinity);
    internal List<(Vector3 Origin, float Rotation, float Increment, DateTime Activation, int Left)> Sequences { get; } = [];
    internal List<SuperiorFlightAoe> Rotations { get; } = [];
    internal List<BozjaExaflare> Lines { get; } = [];
    internal List<SuperiorFlightAoe> Exaflares { get; } = [];
    internal Vector3 CrusherMidpoint { get; private set; }
    internal Vector3 SiegeMidpoint { get; private set; }
    internal int CrusherCasts { get; private set; }
    internal int SiegeCasts { get; private set; }
    internal (Vector3 Origin, DateTime Activation)? Knockback { get; private set; }
    private int rotationVersion;
    private int publishedVersion = -1;
    private int publishedCount = -1;
    private static readonly GeometryTemplate cross = new DungeonCrossTemplate(60, 3);

    internal void Start(BozjaActor caster, BozjaRule rule, Vector3 center, DateTime now, float remaining, ref long serial)
    {
        var cast = caster.Cast!;
        var action = cast.ActionId;
        var position = cast.Location with { Y = 0 };
        var rotation = cast.Rotation ?? 0;
        var activation = now.AddSeconds(remaining);
        if (action is 41817 or 41818 or 41825 or 41834)
        {
            Rects.Add(caster.Actor.Id, RayRectangleTemplate.Symmetric(8, 60), position, rotation, activation);
            if (Rects.Pending.Count >= 99) Rects.SortByActivation();
        }
        if (action == 41819)
        {
            Crushers.Add(caster.Actor.Id, new CircleTemplate(15), position, rotation, activation);
            if (Crushers.Pending.Count == 3)
            {
                var dir = Crushers.Pending[1].Aoe.Origin - center;
                var other = Crushers.Pending[2].Aoe.Origin - center;
                var cw = -dir.Z * other.X + dir.X * other.Z > 0;
                var angle = (cw ? 1f : -1f) * (55f * (MathF.PI / 180f));
                var (sin, cos) = Math.SinCos(angle);
                var midpoint = new Vector3(dir.X * (float)cos + dir.Z * (float)sin, 0,
                    dir.Z * (float)cos - dir.X * (float)sin) + center;
                CrusherMidpoint = midpoint + 6f * Normalized(midpoint - center);
            }
        }
        if (action == 41826) Knockback = (position, now.AddSeconds(remaining + 1d));
        if (action == 41828)
        {
            var (sin, cos) = Math.SinCos(caster.Actor.Rotation);
            Lines.Add(new(new(++serial, rule, caster,
                    new(MathF.Round(position.X * 2) * .5f, 0, MathF.Round(position.Z * 2) * .5f), 0, activation),
                7f * new Vector3((float)sin, 0, (float)cos), 6, 3, 1d));
        }
        if (action is not (41822 or 41823)) return;
        Sequences.Add((position, rotation, (action == 41822 ? -9f : 9f) * (MathF.PI / 180f), activation, 6));
        if (Sequences.Count != 4) return;
        Sequences.Sort((a, b) => MathF.Atan2(a.Origin.Z - center.Z, a.Origin.X - center.X)
            .CompareTo(MathF.Atan2(b.Origin.Z - center.Z, b.Origin.X - center.X)));
        var a9 = 9f * (MathF.PI / 180f);
        for (var i = 0; i < 4; ++i)
        {
            var a = Sequences[i];
            var b = Sequences[(i + 1) & 3];
            if (a.Increment == -a9 && b.Increment == a9)
            {
                SiegeMidpoint = new((a.Origin.X + b.Origin.X) * .5f, 0, (a.Origin.Z + b.Origin.Z) * .5f);
                break;
            }
        }
    }

    internal void Finish(uint action, ulong caster, Vector3 location, float rotation, Vector3 center, DateTime now)
    {
        if (action == 41819) Crushers.Finish(caster);
        if (action is not (41822 or 41823 or 41824)) return;
        var index = Sequences.FindIndex(s => Near(s.Origin, location) && AngleNear(s.Rotation, rotation));
        if (index >= 0)
        {
            ++SiegeCasts;
            ++rotationVersion;
            var s = Sequences[index];
            if (--s.Left == 0) Sequences.RemoveAt(index);
            else Sequences[index] = s with { Rotation = s.Rotation + s.Increment, Activation = now.AddSeconds(1.7d) };
        }
        if ((SiegeCasts & 3) == 0) SiegeMidpoint -= 3f * Normalized(SiegeMidpoint - center);
    }

    internal void Effect(uint action, Vector3 caster, Vector3 target, DateTime now)
    {
        if (action == 41819) ++CrusherCasts;
        if (action == 41891) Knockback = null;
        if (action is not (41828 or 43152)) return;
        var position = action == 41828 ? target : caster;
        var index = Lines.FindIndex(l => Near(l.Cast.Origin, position));
        if (index < 0) return;
        var line = Lines[index];
        line.Cast = line.Cast with { Origin = position + line.Advance, Activation = now.AddSeconds(1d) };
        if (--line.Left == 0) Lines.RemoveAt(index);
        ++lineVersion;
    }

    internal void Update(DateTime now, ref long serial)
    {
        if (publishedLineVersion != lineVersion || publishedLineCount != Lines.Count)
        {
            PublishLines(now, ref serial);
            publishedLineVersion = lineVersion;
            publishedLineCount = Lines.Count;
        }
        if (publishedVersion == rotationVersion && publishedCount == Sequences.Count) return;
        publishedVersion = rotationVersion;
        publishedCount = Sequences.Count;
        Rotations.Clear();
        foreach (var s in Sequences)
        {
            if (s.Left > 1)
                Rotations.Add(new(cross, s.Origin, s.Rotation + s.Increment,
                    (s.Activation > now ? s.Activation : now).AddSeconds(1.7d)));
            if (s.Left != 0) Rotations.Add(new(cross, s.Origin, s.Rotation, s.Activation) { Danger = s.Left > 1 });
        }
    }

    internal IEnumerable<SuperiorFlightAoe> VisibleCrushers
    {
        get
        {
            for (var i = 0; i < Math.Min(3, Crushers.Pending.Count); ++i)
                Crushers.Pending[i].Aoe.Danger = Crushers.Pending.Count > 1 && i == 0;
            return Crushers.Visible.Take(3);
        }
    }

    private int lineVersion;
    private int publishedLineVersion;
    private int publishedLineCount;

    private void PublishLines(DateTime now, ref long serial)
    {
        Exaflares.Clear();
        var published = new List<BozjaAoe>();
        BozjaExaflarePublication.Publish(Lines, now, published, ref serial);
        foreach (var aoe in published)
            Exaflares.Add(new(new CircleTemplate(6), aoe.Cast.Origin, aoe.Cast.Rotation, aoe.Cast.Activation)
                { Danger = aoe.Danger });
    }

    private static Vector3 Normalized(Vector3 delta)
    {
        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        return length > 0 ? delta * (1f / length) : default;
    }
    private static bool Near(Vector3 a, Vector3 b)
        => MathF.Abs(a.X - b.X) <= 1 && MathF.Abs(a.Z - b.Z) <= 1;
    private static bool AngleNear(float a, float b)
    {
        var delta = a - b;
        while (delta > MathF.PI) delta -= MathF.Tau;
        while (delta < -MathF.PI) delta += MathF.Tau;
        return MathF.Abs(delta) <= .05f;
    }
}
