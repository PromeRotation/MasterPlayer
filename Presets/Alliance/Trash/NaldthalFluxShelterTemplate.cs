using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record NaldthalFluxShelterTemplate(Vector3 Origin, float Direction) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    private readonly BozjaZone cone = new("", "", default, new FanTemplate(5, 2 * (45f * (MathF.PI / 180f))), Origin, Direction);

    internal float Distance(float x, float z) => -cone.Distance(x, z);

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new NaldthalFluxShelterGeometry(this, position);

    internal IGeometryShape Safe(float height)
        => cone.Shape!.Resolve(Origin with { Y = height }, Direction, null);
}
