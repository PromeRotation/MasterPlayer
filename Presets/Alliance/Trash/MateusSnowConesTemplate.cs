using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record MateusSnowConesTemplate(BozjaZone[] Cones) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;

    internal float Distance(float x, float z)
    {
        var minimum = float.MaxValue;
        foreach (var cone in Cones)
        {
            var distance = cone.Distance(x, z);
            if (distance < minimum) minimum = distance;
        }
        return minimum;
    }

    internal IEnumerable<IGeometryShape> Convert(Vector3 center, float radius)
        => GeometryGridSampler.Sample(center, radius, Distance);

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => throw new InvalidOperationException("Mateus snow cones require finite navigation conversion.");
}
