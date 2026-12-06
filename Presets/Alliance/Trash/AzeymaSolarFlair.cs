using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class AzeymaSolarFlair
{
    internal List<Vector3> Sunstorms { get; } = [];
    internal int NumCasts { get; set; }
    internal ulong Adjusted { get; private set; }
    private static readonly CircleTemplate shape = new(15);

    internal SuperiorFlightAoe[] Visible()
        => Sunstorms.Select(p => new SuperiorFlightAoe(shape, DungeonEncounter.QuantizedDungeonPosition(p), 0, default)).ToArray();

    internal void Created(uint oid, Vector3 position)
    {
        if (oid == 0x38D4) Sunstorms.Add(position with { Y = 0 });
    }

    internal void Effect(uint action, Vector3 caster, Vector3 target, Action<string> report)
    {
        if (action == 29461 && Sunstorms.Count != 0)
        {
            var closest = -1;
            var minimum = float.MaxValue;
            for (var i = 0; i < Sunstorms.Count; ++i)
            {
                if (i < 64 && (Adjusted & (1UL << i)) != 0) continue;
                var delta = Sunstorms[i] - target;
                var distance = delta.X * delta.X + delta.Z * delta.Z;
                if (distance < minimum) { minimum = distance; closest = i; }
            }
            if (closest < 0) return;
            var point = Sunstorms[closest];
            if (minimum < 50)
            {
                var delta = point - target;
                var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                var direction = Vector3.Zero;
                if (length > 0)
                {
                    var inverse = 1f / length;
                    direction = new(delta.X * inverse, 0, delta.Z * inverse);
                }
                Sunstorms[closest] = point + 18f * direction;
                if (closest < 64) Adjusted |= 1UL << closest;
            }
            else report($"Unexpected teleport location: {target}, closest sunstorm at {point}");
        }
        else if (action == 28804)
        {
            ++NumCasts;
            Adjusted = 0;
            for (var i = 0; i < Sunstorms.Count; ++i)
                if (Math.Abs(Sunstorms[i].X - caster.X) <= 1 && Math.Abs(Sunstorms[i].Z - caster.Z) <= 1)
                {
                    Sunstorms.RemoveAt(i);
                    return;
                }
            report($"Unexpected solar flair position {caster}");
        }
    }

    internal void Clear()
    {
        Sunstorms.Clear();
        NumCasts = 0;
        Adjusted = 0;
    }
}
