using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class FalseIdolLighterNote
{
    internal List<(BozjaActor Actor, bool NorthSouth)> BaitCasters { get; } = [];
    internal List<(BozjaActor Actor, bool NorthSouth)> ExaflareCasters { get; } = [];
    internal List<FalseIdolExaflareLine> Lines { get; } = [];
    internal IReadOnlyList<SuperiorFlightAoe> Aoes { get; private set; } = [];
    internal ulong Targets { get; private set; }
    internal DateTime BaitActivation { get; private set; }
    private DateTime exaflareActivation;
    private bool readyToRemove;
    private int version, lastVersion, lastCount;
    private static readonly CircleTemplate shape = new(6);

    internal void Created(BozjaActor actor, DateTime now)
    {
        if (actor.Actor.Oid is 0x318E or 0x318F)
        {
            BaitCasters.Add((actor, actor.Actor.Oid == 0x318F));
            BaitActivation = now.AddSeconds(4.9d);
        }
    }

    internal void Icon(uint icon, int targetSlot)
    {
        if (icon == 1 && targetSlot is >= 0 and < 64) Targets |= 1UL << targetSlot;
    }

    internal void Model(BozjaActor actor, byte first, DateTime now)
    {
        if (first != 1 || actor.Actor.Oid is not (0x318E or 0x318F)) return;
        readyToRemove = true;
        Targets = 0;
        ExaflareCasters.Add((actor, actor.Actor.Oid == 0x318F));
        exaflareActivation = now.AddSeconds(3d);
    }

    internal void Update(DateTime now, Func<BozjaActor, bool> stationary, Vector3? arenaCenter = null)
    {
        if (readyToRemove)
            for (var i = BaitCasters.Count - 1; i >= 0; --i)
                if (stationary(BaitCasters[i].Actor))
                {
                    BaitCasters.RemoveAt(i);
                    if (BaitCasters.Count == 0) readyToRemove = false;
                }
        // The source skips even its cached AOE refresh while any original
        // pending caster still moves, including Y-only and rotation-only input.
        for (var i = ExaflareCasters.Count - 1; i >= 0; --i)
            if (!stationary(ExaflareCasters[i].Actor)) return;
        for (var i = ExaflareCasters.Count - 1; i >= 0; --i)
        {
            var (actor, northSouth) = ExaflareCasters[i];
            var position = Planar(actor.Actor.Position);
            for (var j = 0; j < 2; ++j)
            {
                var direction = Direction(northSouth, j);
                Lines.Add(new(position + (j == 0 ? 0 : 6f) * direction, 6f * direction,
                    j == 0 ? exaflareActivation.AddSeconds(1.1d) : exaflareActivation,
                    Count(position, direction, j, arenaCenter ?? FalseIdolArena.OriginalCenter)));
            }
            ExaflareCasters.RemoveAt(i);
        }
        if (lastCount == Lines.Count && lastVersion == version) return;
        var result = new List<SuperiorFlightAoe>();
        foreach (var line in Lines)
        {
            var position = line.Next;
            var time = line.Activation > now ? line.Activation : now;
            for (var j = 1; j < Math.Min(line.Left, 9); ++j)
            {
                position += line.Advance;
                time = time.AddSeconds(1.1d);
                result.Add(new(shape, DungeonEncounter.QuantizedDungeonPosition(position), 0, time));
            }
        }
        foreach (var line in Lines)
        {
            // Exaflare.ImminentAOEs retains the default tuple for a zero-count
            // line. Keep that finite source boundary without expanding it.
            var position = line.Left == 0 ? Vector3.Zero : DungeonEncounter.QuantizedDungeonPosition(line.Next);
            var time = line.Left == 0 ? default : line.Activation;
            result.Add(new(shape, position, 0, time) { Danger = true });
        }
        Aoes = result;
        lastCount = Lines.Count;
        lastVersion = version;
    }

    internal IEnumerable<Vector3> BaitOutlines(Vector3? arenaCenter = null, float clipRadius = 27)
    {
        foreach (var (actor, northSouth) in BaitCasters)
        {
            var position = Planar(actor.Actor.Position);
            for (var j = 0; j < 2; ++j)
            {
                var direction = Direction(northSouth, j);
                var center = arenaCenter ?? FalseIdolArena.OriginalCenter;
                var count = Count(position, direction, j, center);
                if (count <= 0) continue;
                // Search the actual rounded source expression. Inverting the
                // continuous line drops visible duplicate circles when int to
                // float and multiplication round several adjacent k alike.
                var half = clipRadius + 6f;
                var axis = northSouth ? position.Z : position.X;
                var axisCenter = northSouth ? center.Z : center.X;
                var across = northSouth ? position.X - center.X : position.Z - center.Z;
                if (MathF.Abs(across) > half) continue;
                var sign = j == 0 ? 1f : -1f;
                float Along(int k) => (axis + k * 6f * sign) * sign;
                var low = (axisCenter - half * sign) * sign;
                var high = (axisCenter + half * sign) * sign;
                int LowerBound(float bound, bool inclusive)
                {
                    var left = 0;
                    var right = count;
                    while (left < right)
                    {
                        var mid = left + (right - left) / 2;
                        if (inclusive ? Along(mid) >= bound : Along(mid) > bound) right = mid;
                        else left = mid + 1;
                    }
                    return left;
                }
                var first = LowerBound(low, true);
                var end = LowerBound(high, false);
                for (var k = first; k < end; ++k)
                    yield return position + k * (j == 0 && k == 0 ? 0 : 6f) * direction;
            }
        }
    }

    internal void Effect(uint action, Vector3 position, DateTime now)
    {
        if (action is not (23513 or 23514)) return;
        foreach (var line in Lines)
            if (MathF.Abs(line.Next.X - position.X) <= .05f && MathF.Abs(line.Next.Z - position.Z) <= .05f)
            {
                line.Next = Planar(position) + line.Advance;
                line.Activation = now.AddSeconds(1.1d);
                --line.Left;
                ++version;
                if (line.Left == 0) Lines.Remove(line);
                break;
            }
    }

    private static Vector3 Planar(Vector3 position) => new(position.X, 0, position.Z);
    private static Vector3 Direction(bool northSouth, int index)
        => northSouth ? new(0, 0, index == 0 ? 1 : -1) : new(index == 0 ? 1 : -1, 0, 0);

    private static int Count(Vector3 position, Vector3 direction, int index, Vector3 center)
    {
        var distance = (int)RayAabb(position.X - center.X, position.Z - center.Z, direction.X, direction.Z);
        return distance / 6 + (index == 0 ? 1 : 0);
    }

    // Preserve the source comparison order for boundary parallel rays,
    // signed zero and NaN; MathF.Min/Max have different NaN behavior.
    internal static float RayAabb(float x, float z, float dx, float dz)
    {
        var invX = 1f / dx;
        var invZ = 1f / dz;
        var min = -float.Epsilon;
        var max = float.MaxValue;
        var x1 = (-27f - x) * invX;
        var x2 = (27f - x) * invX;
        var z1 = (-27f - z) * invZ;
        var z2 = (27f - z) * invZ;
        static float Min(float a, float b) => a < b ? a : b;
        static float Max(float a, float b) => a > b ? a : b;
        min = Min(Max(x1, min), Max(x2, min));
        max = Max(Min(x1, max), Min(x2, max));
        min = Min(Max(z1, min), Max(z2, min));
        max = Max(Min(z1, max), Min(z2, max));
        if (min > max) return float.MaxValue;
        if (min >= 0) return min;
        return max >= 0 ? max : float.MaxValue;
    }

    internal void Clear()
    {
        BaitCasters.Clear();
        ExaflareCasters.Clear();
        Lines.Clear();
        Aoes = [];
        Targets = 0;
        BaitActivation = exaflareActivation = default;
        readyToRemove = false;
        version = lastVersion = lastCount = 0;
    }
}
