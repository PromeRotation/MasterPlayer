using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record JeunoInvertedPolygonTemplate(
    ClipperPolygon Polygon,
    Vector3 Center,
    float SampleRadius) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new JeunoInvertedPolygonGeometry(this, position.Y);

    internal bool Contains(float x, float z)
        => !Polygon.Contains(x - Center.X, z - Center.Z);

    internal float Distance(float x, float z)
    {
        var lx = x - Center.X;
        var lz = z - Center.Z;
        if (!Polygon.Contains(lx, lz))
            return 0f;
        var cellX = (int)MathF.Floor(x * .2f);
        var cellZ = (int)MathF.Floor(z * .2f);
        var minDistSq = float.MaxValue;
        for (var i = 0; i < Polygon.Parts.Length; ++i)
        {
            var part = Polygon.Parts[i];
            minDistSq = MathF.Min(minDistSq, MinEdgeDistSq(part.Exterior, x, z, Center, cellX, cellZ));
            for (var j = 0; j < part.Holes.Length; ++j)
                minDistSq = MathF.Min(minDistSq, MinEdgeDistSq(part.Holes[j], x, z, Center, cellX, cellZ));
        }
        return MathF.Sqrt(minDistSq);

        static float MinEdgeDistSq(Vector2[] ring, float px, float pz, Vector3 center, int cellX, int cellZ)
        {
            if (ring.Length == 0)
                return float.MaxValue;
            var best = float.MaxValue;
            var prev = ring[^1];
            for (var k = 0; k < ring.Length; ++k)
            {
                var curr = ring[k];
                var ax = center.X + prev.X;
                var az = center.Z + prev.Y;
                var dx = curr.X - prev.X;
                var dz = curr.Y - prev.Y;
                prev = curr;
                var bx = ax + dx;
                var bz = az + dz;
                if (cellX < (int)MathF.Floor(MathF.Min(ax, bx) * .2f) || cellX > (int)MathF.Floor(MathF.Max(ax, bx) * .2f)
                    || cellZ < (int)MathF.Floor(MathF.Min(az, bz) * .2f) || cellZ > (int)MathF.Floor(MathF.Max(az, bz) * .2f))
                    continue;
                var t = Math.Clamp(((px - ax) * dx + (pz - az) * dz) * (1f / (dx * dx + dz * dz + 1e-8f)), 0f, 1f);
                var rx = px - (ax + t * dx);
                var rz = pz - (az + t * dz);
                best = MathF.Min(best, rx * rx + rz * rz);
            }
            return best;
        }
    }
}
