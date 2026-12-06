using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class FalseIdolDistortion
{
    internal List<BozjaEye> Eyes { get; } = [];
    private long serial;

    internal void Animation(uint oid, uint state, Vector3 position, DateTime now)
    {
        if (state == 0x00010002 && oid is 0x1EB16A or 0x1EB16B)
            Eyes.Add(new(++serial, DungeonEncounter.QuantizedDungeonPosition(position), now.AddSeconds(8.1d), oid == 0x1EB16B));
    }

    internal void Effect(uint action)
    {
        if (Eyes.Count != 0 && action is 23531 or 23532) Eyes.RemoveAt(0);
    }

    internal static bool Danger(BozjaEye eye, ReplayActorState viewer)
    {
        var x = eye.Position.X - viewer.Position.X;
        var z = eye.Position.Z - viewer.Position.Z;
        var length = MathF.Sqrt(x * x + z * z);
        if (length > 0)
        {
            var reciprocal = 1f / length;
            x *= reciprocal;
            z *= reciprocal;
        }
        else
        {
            x = z = 0;
        }
        var (sin, cos) = Math.SinCos(viewer.Rotation + eye.Forward);
        return ((float)sin * x + (float)cos * z >= 0) != eye.Inverted;
    }

    internal BozjaHint? Hint(ReplayActorState viewer)
        => Eyes.FirstOrDefault() is { } eye && Danger(eye, viewer)
            ? new(eye.Inverted ? "Face the eye!" : "Turn away from gaze!") : null;

    internal (float Center, float HalfWidth, DateTime Activation)? Direction(ReplayActorState viewer)
    {
        if (Eyes.FirstOrDefault() is not { } eye) return null;
        var delta = eye.Inverted ? viewer.Position - eye.Position : eye.Position - viewer.Position;
        return (MathF.Atan2(delta.X, delta.Z) - eye.Forward, 90f * (MathF.PI / 180f), eye.Activation);
    }

    internal void Clear() => Eyes.Clear();
}
