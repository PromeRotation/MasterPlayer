using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record TturuhhetsoOrbTemplate(Vector3[] Centers) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float Distance(float x, float z)
    {
        var maximum = float.MinValue;
        foreach (var p in Centers)
        {
            var dx = x - p.X;
            var dz = z - p.Z;
            var alongAxis = dx * 0f + dz * 1f;
            var sideAxis = dx * 1f - dz * 0f;
            var front = alongAxis - .5f;
            var back = -alongAxis - .5f;
            var left = sideAxis - .5f;
            var right = -sideAxis - .5f;
            var along = front > back ? front : back;
            var side = left > right ? left : right;
            var distance = -(along > side ? along : side);
            if (distance > maximum) maximum = distance;
        }
        return maximum;
    }

    internal IEnumerable<IGeometryShape> Goals(float y)
        => Centers.Select(p => (IGeometryShape)new RectangleGeometry(p with { Y = y }, 0, 1, 1));

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => throw new InvalidOperationException("Orb collection uses the union of its rectangle goals.");
}
