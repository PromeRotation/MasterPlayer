using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Hunts;

internal sealed record HuntStackJoinTemplate(Vector3[] Centers, float Radius) : GeometryTemplate, IDangerInflatableTemplate
{
    public GeometryTemplate Inflate(float margin) => this with { Radius = MathF.Max(0, Radius - margin) };

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new HuntStackJoinGeometry(Centers, Radius);
}
