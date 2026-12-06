using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record MokoUnionTemplate(BozjaZone[] Parts) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float Distance(float x, float z)
    {
        var distance = float.MaxValue;
        foreach (var part in Parts)
        {
            var next = part.Distance(x, z);
            if (next < distance) distance = next;
        }
        return distance;
    }
    internal IEnumerable<IGeometryShape> Convert(Vector3 center, float radius)
        => Parts.SelectMany(p => p.Convert(center, radius));
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => throw new InvalidOperationException("Moko source union is converted per child for host navigation.");
}
