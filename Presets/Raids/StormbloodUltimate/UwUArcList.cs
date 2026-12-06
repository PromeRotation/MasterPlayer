using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class UwUArcList(Vector3 center, float radius)
{
    private const float TwoPi = 2f * MathF.PI;
    internal Vector3 Center = center;
    internal float Radius = radius;
    internal readonly UwUDisjointSegmentList Forbidden = new();

    private static float NormalizeRad(float rad)
    {
        var v = rad;
        while (v <= -MathF.PI) v += TwoPi;
        while (v > MathF.PI) v -= TwoPi;
        return v;
    }

    internal void ForbidArc(float from, float to)
    {
        if (from < to)
        {
            Forbidden.Add(from, to);
        }
        else
        {
            Forbidden.Add(-MathF.PI, to);
            Forbidden.Add(from, MathF.PI);
        }
    }

    internal void ForbidArcByLength(float centerAngle, float halfWidth)
    {
        var min = centerAngle - halfWidth;
        if (min < -MathF.PI)
        {
            Forbidden.Add(min + TwoPi, MathF.PI);
            min = -MathF.PI;
        }
        var max = centerAngle + halfWidth;
        if (max > MathF.PI)
        {
            Forbidden.Add(-MathF.PI, max - TwoPi);
            max = MathF.PI;
        }
        Forbidden.Add(min, max);
    }

    internal void ForbidCircle(Vector3 origin, float radius)
    {
        var ox = origin.X - Center.X;
        var oz = origin.Z - Center.Z;
        var lenSq = ox * ox + oz * oz;
        var centerAngle = MathF.Atan2(ox, oz);
        var cos = (lenSq + Radius * Radius - radius * radius) / (2f * MathF.Sqrt(lenSq) * Radius);
        if (cos is <= 1f and >= -1f)
            ForbidArcByLength(centerAngle, MathF.Acos(cos));
    }

    internal void ForbidInfiniteRect(Vector3 origin, float dirAngle, float halfWidth)
    {
        var (sin, cos) = MathF.SinCos(dirAngle);
        // dir = (sin, cos), OrthoL = (cos, -sin), OrthoR = (-cos, sin) matching upstream WDir
        var o1 = new Vector3(origin.X + cos * halfWidth, 0f, origin.Z - sin * halfWidth);
        var o2 = new Vector3(origin.X - cos * halfWidth, 0f, origin.Z + sin * halfWidth);
        var i1 = IntersectLine(o1, sin, cos);
        var i2 = IntersectLine(o2, sin, cos);
        ForbidArc(i1.Item1, i2.Item1);
        ForbidArc(i2.Item2, i1.Item2);
    }

    internal IEnumerable<(float Min, float Max)> Allowed(float cushionRad)
    {
        if (Forbidden.Segments.Count == 0)
        {
            yield return (-MathF.PI, MathF.PI);
            yield break;
        }
        foreach (var (min, max) in AllowedRaw())
        {
            var minAdj = min + cushionRad;
            var maxAdj = max - cushionRad;
            if (minAdj < maxAdj)
                yield return (minAdj, maxAdj);
        }
    }

    private (float, float) IntersectLine(Vector3 origin, float dx, float dz)
    {
        var ox = origin.X - Center.X;
        var oz = origin.Z - Center.Z;
        var b = 2f * (ox * dx + oz * dz);
        var c = (ox * ox + oz * oz) - Radius * Radius;
        var d = b * b - 4f * c;
        d = d > 0f ? MathF.Sqrt(d) : 0f;
        var t1 = (-b - d) * 0.5f;
        var t2 = (-b + d) * 0.5f;
        return (MathF.Atan2(ox + dx * t1, oz + dz * t1), MathF.Atan2(ox + dx * t2, oz + dz * t2));
    }

    private IEnumerable<(float, float)> AllowedRaw()
    {
        if (Forbidden.Segments.Count == 0)
        {
            yield return (-MathF.PI, MathF.PI);
            yield break;
        }
        var last = Forbidden.Segments[^1];
        if (Forbidden.Segments[0].Min > -MathF.PI)
            yield return (last.Max - TwoPi, Forbidden.Segments[0].Min);
        for (var i = 1; i < Forbidden.Segments.Count; ++i)
            yield return (Forbidden.Segments[i - 1].Max, Forbidden.Segments[i].Min);
        if (last.Max < MathF.PI)
            yield return (last.Max, Forbidden.Segments[0].Min + TwoPi);
    }

    internal static float NormalizedAngle(float rad) => NormalizeRad(rad);

    internal (float Min, float Max) NextAllowed(float dirRad, bool ccw)
    {
        if (Forbidden.Segments.Count == 0)
            return (dirRad - MathF.PI, dirRad + MathF.PI);
        (float, float) BoundsBefore(int index)
        {
            var min = index == 0 ? Forbidden.Segments[^1].Max - TwoPi : Forbidden.Segments[index - 1].Max;
            var max = index >= Forbidden.Segments.Count ? Forbidden.Segments[0].Min + TwoPi : Forbidden.Segments[index].Min;
            return (min, max);
        }
        var forbidden = Forbidden.Intersect(dirRad, dirRad);
        if (forbidden.Count == 0)
            return BoundsBefore(forbidden.First);
        if (ccw)
        {
            var (min, max) = BoundsBefore(forbidden.First + 1);
            return forbidden.First == Forbidden.Segments.Count - 1 && min >= max && Forbidden.Segments.Count > 1 ? BoundsBefore(1) : (min, max);
        }
        var (minR, maxR) = BoundsBefore(forbidden.First);
        return forbidden.First == 0 && minR >= maxR && Forbidden.Segments.Count > 1 ? BoundsBefore(Forbidden.Segments.Count - 1) : (minR, maxR);
    }
}
