using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentFoliosSectors
{
    private sealed class Sector(int kind, GeometryTemplate shape, float rotation, DateTime activation, ulong caster)
    {
        internal readonly int Kind = kind;
        internal readonly float Rotation = rotation;
        internal readonly DateTime Activation = activation;
        internal readonly HashSet<ulong> Casters = [caster];
        internal SuperiorFlightAoe? View;
        internal readonly GeometryTemplate Shape = shape;
    }

    private readonly List<Sector> pending = [];
    private readonly HashSet<uint> seen = [];
    internal int NumCasts { get; private set; }
    internal bool HasPending => pending.Count != 0;

    internal static (int Kind, GeometryTemplate Shape)? Config(uint action) => action switch
    {
        0xB8D0 or 0xC57E => (0, new FanTemplate(25, 120f * (MathF.PI / 180f))),
        0xB8CD or 0xC57B or 0xB8D4 => (1, new FanTemplate(25, MathF.PI)),
        0xB8D1 or 0xC57F => (2, new FanTemplate(25, 120f * (MathF.PI / 180f))),
        0xB8CE or 0xC57C or 0xB8D5 => (3, new FanTemplate(25, MathF.PI)),
        0xB8CF or 0xC57D => (4, new FanTemplate(25, 120f * (MathF.PI / 180f))),
        0xB8CC or 0xC57A => (4, new FanTemplate(25, MathF.PI)),
        0xB8D2 or 0xC580 => (5, new FanTemplate(25, 120f * (MathF.PI / 180f))),
        0xC2D7 or 0xC581 => (6, new FanTemplate(25, MathF.PI)),
        _ => null,
    };

    internal void Start(BozjaActor actor, DateTime activation, DateTime now)
    {
        var cast = actor.Cast!;
        if (Config(cast.ActionId) is not { } config || cast.EffectSeen) return;
        Update(now);
        if (activation <= now) return;
        var rotation = cast.Rotation ?? 0;
        var existing = pending.FirstOrDefault(p => p.Kind == config.Kind
            && Math.Abs((p.Activation - activation).TotalSeconds) <= .25d
            && Math.Abs(NormalizeAngle(p.Rotation - rotation)) <= MathF.PI / 180f);
        if (existing != null)
        {
            existing.Casters.Add(actor.Actor.Id);
            return;
        }
        pending.Add(new(config.Kind, config.Shape, rotation, activation, actor.Actor.Id));
        pending.Sort((a, b) => a.Activation.CompareTo(b.Activation));
    }

    internal void Effect(ulong actor, uint sequence)
    {
        if (sequence != 0 && !seen.Add(sequence)) return;
        Remove(actor);
        ++NumCasts;
    }

    internal void Remove(ulong actor)
    {
        for (var i = pending.Count - 1; i >= 0; --i)
            if (pending[i].Casters.Remove(actor) && pending[i].Casters.Count == 0) pending.RemoveAt(i);
    }

    internal void Update(DateTime now) => pending.RemoveAll(p => now > p.Activation.AddSeconds(2d));

    internal IEnumerable<SuperiorFlightAoe> Visible(Vector3 center, int level, int correction, DateTime now)
    {
        Update(now);
        var unknown = level <= 0 || correction == 0;
        foreach (var sector in pending)
        {
            if (!unknown && Safe(level + correction, sector.Kind)) continue;
            yield return sector.View ??= new(sector.Shape, center, sector.Rotation, sector.Activation);
        }
    }

    internal static int Correction(BozjaActor actor)
    {
        for (var i = 0; i < 5; ++i)
            if (actor.Statuses.Any(s => s?.Id == 0x1396 + i)) return i + 1;
        return 0;
    }

    private static bool Safe(int value, int kind) => kind switch
    {
        0 or 1 => value % 3 != 0,
        2 or 3 => value % 4 != 0,
        4 => value % 5 != 0,
        _ => !Prime(value),
    };

    private static bool Prime(int value)
    {
        if (value < 2) return false;
        for (var divisor = 2; divisor * divisor <= value; ++divisor)
            if (value % divisor == 0) return false;
        return true;
    }

    private static float NormalizeAngle(float radians)
    {
        while (radians > MathF.PI) radians -= 2 * MathF.PI;
        while (radians < -MathF.PI) radians += 2 * MathF.PI;
        return radians;
    }
}
