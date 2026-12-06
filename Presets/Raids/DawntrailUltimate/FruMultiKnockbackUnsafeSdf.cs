using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record FruMultiKnockbackUnsafeSdf(
    Vector3 Center, IGeometryShape Arena,
    (Vector3 Origin, float Distance, DateTime Act, GeometryTemplate? Shape, float Rotation, FruKbKind Kind, bool IgnoreImmunes)[] Sources) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var pos = new Vector3(x, Center.Y, z);
        var from = pos;
        foreach (var s in Sources)
        {
            if (s.Shape != null && !s.Shape.Resolve(s.Origin, s.Rotation, null).Contains(from, 0f)) continue;
            Vector3 dir;
            if (s.Kind == FruKbKind.AwayFromOrigin)
            {
                var dx = from.X - s.Origin.X;
                var dz = from.Z - s.Origin.Z;
                var len = MathF.Sqrt(dx * dx + dz * dz);
                if (len <= 1e-5f) continue;
                dir = new(dx / len, 0f, dz / len);
            }
            else if (s.Kind == FruKbKind.DirForward)
                dir = new(MathF.Sin(s.Rotation), 0f, MathF.Cos(s.Rotation));
            else if (s.Kind == FruKbKind.DirLeft)
            {
                var (sin, cos) = MathF.SinCos(s.Rotation);
                dir = new((float)cos, 0f, -(float)sin);
            }
            else
            {
                var (sin, cos) = MathF.SinCos(s.Rotation);
                dir = new(-(float)cos, 0f, (float)sin);
            }
            from += s.Distance * dir;
        }
        return !Arena.Contains(from, 0f) ? 1f : 0f;
    }
}
