using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record ThaleiaCircleKnockbackTemplate(
    Vector3 Center,
    Vector3 Origin,
    float DistanceValue,
    float ArenaRadius,
    float SampleRadius,
    float? DirectionCenterAngle = null,
    float? ToleranceAngle = null,
    Vector3[]? Aoes = null,
    float AoeRadius = 0f) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new ThaleiaCircleKnockbackGeometry(this, position.Y);

    internal bool Contains(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var lenSq = dx * dx + dz * dz;
        var px = x;
        var pz = z;
        if (lenSq > 0f)
        {
            var inv = DistanceValue / MathF.Sqrt(lenSq);
            px += dx * inv;
            pz += dz * inv;
        }
        var cx = px - Center.X;
        var cz = pz - Center.Z;
        if (cx * cx + cz * cz > ArenaRadius * ArenaRadius)
            return true;
        if (DirectionCenterAngle is { } dirAngle && ToleranceAngle is { } tolAngle)
        {
            // Match SDCone(Origin, 100f, dirAngle, tolAngle).Contains(projected)
            var rx = px - Origin.X;
            var rz = pz - Origin.Z;
            var distOrigin = MathF.Sqrt(rx * rx + rz * rz);
            var distOuter = distOrigin - 100f;
            var coneFactor = tolAngle > MathF.PI * .5f ? -1f : 1f;
            var (ls, lc) = MathF.SinCos(dirAngle + tolAngle);
            var (rs, rc) = MathF.SinCos(dirAngle - tolAngle);
            // OrthoL(s, c) = (c, -s), OrthoR(s, c) = (-c, s)
            var nlX = coneFactor * lc;
            var nlZ = coneFactor * -ls;
            var nrX = coneFactor * -rc;
            var nrZ = coneFactor * rs;
            var dLeft = rx * nlX + rz * nlZ;
            var dRight = rx * nrX + rz * nrZ;
            var maxSide = dLeft > dRight ? dLeft : dRight;
            var coneDist = distOuter > coneFactor * maxSide ? distOuter : coneFactor * maxSide;
            if (coneDist > 0f)
                return true;
        }
        if (Aoes is { Length: > 0 })
        {
            var rSq = AoeRadius * AoeRadius;
            for (var i = 0; i < Aoes.Length; ++i)
            {
                var ax = px - Aoes[i].X;
                var az = pz - Aoes[i].Z;
                if (ax * ax + az * az <= rSq)
                    return true;
            }
        }
        return false;
    }

    internal float Distance(float x, float z) => Contains(x, z) ? 0f : 1f;
}
