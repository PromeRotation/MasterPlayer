using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Preserve inverted areas directly: the grid sampler rejects a mostly-filled
// complement and cannot represent the safe hole.
internal sealed record RoleDefenseShelterTemplate(BozjaZone Interior, Vector3 Center, float Radius, Vector3? InterceptEnd = null) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float Distance(float x, float z)
    {
        if (InterceptEnd is not { } end) return -Interior.Distance(x, z);
        var dx = end.X - Interior.Origin.X;
        var dz = end.Z - Interior.Origin.Z;
        var length = MathF.Sqrt(dx * dx + dz * dz);
        var reciprocal = 1f / length;
        var dirX = dx * reciprocal;
        var dirZ = dz * reciprocal;
        var px = x - Interior.Origin.X;
        var pz = z - Interior.Origin.Z;
        var along = px * dirX + pz * dirZ;
        var side = px * dirZ + pz * -dirX;
        var front = along - length;
        var back = -along;
        var left = side - .5f;
        var right = -side - .5f;
        var parallel = front > back ? front : back;
        var perpendicular = left > right ? left : right;
        return -(parallel > perpendicular ? parallel : perpendicular);
    }
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => throw new InvalidOperationException("Role defense shelter must be converted as a navigation zone.");
    internal IEnumerable<IGeometryShape> Convert(float y)
    {
        if (InterceptEnd is not { } end)
            return [new RoleDefenseShelterGeometry(this, Center with { Y = y })];
        var from = Interior.Origin with { Y = y };
        end = end with { Y = y };
        var dx = end.X - from.X;
        var dz = end.Z - from.Z;
        var reciprocal = 1f / MathF.Sqrt(dx * dx + dz * dz);
        var normal = new Vector3(dz * reciprocal * .5f, 0, -dx * reciprocal * .5f);
        // Offset can pass the source. Derive both the raw SDF and the Goal's
        // vertices from the final endpoints, including a reversed short lane.
        return [new WorldPolygonGeometry([from + normal, end + normal, end - normal, from - normal])];
    }
}
