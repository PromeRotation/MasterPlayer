using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record RhalgrDestroyerBeaconTemplate(Vector3 Origin, Vector3[] Ends) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;

    internal float Distance(float x, float z)
    {
        var result = float.MinValue;
        foreach (var end in Ends)
        {
            var delta = end - Origin;
            var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            var direction = delta * (1f / length);
            var px = x - Origin.X;
            var pz = z - Origin.Z;
            var along = px * direction.X + pz * direction.Z;
            var side = px * direction.Z + pz * -direction.X;
            var front = along - length;
            var back = -along;
            var left = side - .5f;
            var right = -side - .5f;
            var parallel = front > back ? front : back;
            var orthogonal = left > right ? left : right;
            var distance = parallel > orthogonal ? -parallel : -orthogonal;
            // SDIntersection ignores a NaN child, including a zero-length
            // From->To rectangle; the other channel must remain effective.
            if (distance > result) result = distance;
        }
        return result;
    }

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new RhalgrDestroyerBeaconGeometry(this, position);
}
