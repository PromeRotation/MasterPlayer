using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class FalseIdolShockwave
{
    internal List<FalseIdolKnockback> Casts { get; } = [];
    internal List<(Vector3 A, Vector3 B)> Walls { get; } = [];
    internal int NumCasts { get; private set; }

    internal void Start(uint action, Vector3 location, Vector3 casterPosition, Vector3 center, DateTime activation)
    {
        if (action != 23538) return;
        // Knockback copies its wall array before this Start initializes walls.
        Casts.Add(new(location with { Y = 0 }, activation, Walls.ToArray()));
        if (Walls.Count != 0) return;
        NumCasts = 0;
        var contour = FalseIdolArenaBounds.Polygon(casterPosition, 7.5f, center);
        for (var i = 0; i < contour.Length; ++i)
            Walls.Add((contour[(i + contour.Length - 1) % contour.Length] + center, contour[i] + center));
    }

    internal void Finish(uint action)
    {
        if (action != 23538 || Casts.Count == 0) return;
        Casts.RemoveAt(0);
        if (Casts.Count == 0) Walls.Clear();
    }

    internal void Effect(uint action)
    {
        if (action == 23538) ++NumCasts;
    }

    internal (Vector3 Origin, Vector3 Direction)? AllowedRectangle(Vector3 center)
    {
        if (Casts.Count == 0 || NumCasts != 0) return null;
        var direction = KnaveLunge.ToDirection(-45f * (MathF.PI / 180f));
        var relative = Casts[0].Origin - center;
        var (sin, cos) = Math.SinCos(180f * (MathF.PI / 180f));
        var rotated = new Vector3(relative.X * (float)cos + relative.Z * (float)sin, 0,
            relative.Z * (float)cos - relative.X * (float)sin);
        return (rotated + center - 20f * direction, direction);
    }

    internal CompoundKnockbackTemplate? Navigation(Vector3 center)
    {
        if (Casts.Count == 0) return null;
        var rect = AllowedRectangle(center);
        return new(center, Casts[0].Origin, 35, 20, AllowedRectangleOrigin: rect?.Origin,
            AllowedRectangleDirection: rect?.Direction ?? default, AllowedRectangleLength: 40, AllowedRectangleHalfWidth: 7);
    }

    internal void Clear()
    {
        Casts.Clear();
        Walls.Clear();
        NumCasts = 0;
    }
}
