using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record MerchantSwordInvertedTemplate(GeometryTemplate Shape, Vector3 Origin, float Rotation) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float Distance(float x, float z) => -new BozjaZone("", "", default, Shape, Origin, Rotation).Distance(x, z);
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => throw new InvalidOperationException("Swordmaster inverted rectangle uses forbidden navigation conversion.");
}
